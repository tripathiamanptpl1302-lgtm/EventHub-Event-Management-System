$(function () {
    'use strict';

    var $root = $('#ticket-editor');
    if (!$root.length) return;

    var esc = EP.escapeHtml;
    var eventId = $root.data('event-id');
    var maxRegistrations = Number($root.data('max'));
    var tickets = [];
    var dirty = false;

    EP.api('GET', '/api/events/' + eventId + '/ticket-categories')
        .done(function (data) {
            tickets = data;
            render();
            $('#builder-loading').addClass('d-none');
            $('#builder-body').removeClass('d-none');
        })
        .fail(function (xhr) {
            $('#builder-loading').addClass('d-none');
            $('#builder-error').removeClass('d-none').text(EP.errorMessage(xhr));
        });

    window.addEventListener('beforeunload', function (e) {
        if (dirty) { e.preventDefault(); e.returnValue = ''; }
    });

    EP.sortable('#tickets-list', '.ticket-row', function () { return tickets; }, function () {
        dirty = true;
        render();
    });

    function render() {
        var $list = $('#tickets-list');
        if (!tickets.length) {
            $list.html('<div class="empty-state text-muted py-4">No ticket categories. Add at least one.</div>');
        } else {
            $list.html(tickets.map(row).join(''));
        }
        updateTotal();
    }

    function row(t, i) {
        var sold = t.sold || 0;
        var last = tickets.length - 1;
        return '<div class="ticket-row border rounded p-3 mb-3" data-index="' + i + '">' +
            '<div class="row g-2 align-items-end">' +
            '<div class="col-md-4"><label class="form-label small mb-1">Name</label>' +
            '<input class="form-control" data-prop="name" value="' + esc(t.name) + '" maxlength="100" placeholder="e.g. Student Pass"></div>' +
            '<div class="col-md-5"><label class="form-label small mb-1">Description (optional)</label>' +
            '<input class="form-control" data-prop="description" value="' + esc(t.description || '') + '" maxlength="300" placeholder="Who is this ticket for?"></div>' +
            '<div class="col-md-3"><label class="form-label small mb-1">Seats</label>' +
            '<input type="number" class="form-control" data-prop="quantity" value="' + esc(t.quantity) + '" min="' + Math.max(1, sold) + '" max="100000"></div>' +
            '</div>' +
            '<div class="d-flex justify-content-between align-items-center mt-2">' +
            '<span class="small text-muted"><span class="drag-handle" title="Drag to reorder" aria-hidden="true"><i class="bi bi-grip-vertical"></i></span> ' + sold + ' registered' + (sold > 0 ? ' · cannot remove or go below ' + sold : '') + '</span>' +
            '<div class="btn-group btn-group-sm">' +
            '<button type="button" class="btn btn-outline-secondary" data-action="up"' + (i === 0 ? ' disabled' : '') + ' aria-label="Move up"><i class="bi bi-arrow-up"></i></button>' +
            '<button type="button" class="btn btn-outline-secondary" data-action="down"' + (i === last ? ' disabled' : '') + ' aria-label="Move down"><i class="bi bi-arrow-down"></i></button>' +
            '<button type="button" class="btn btn-outline-danger" data-action="remove"' + (sold > 0 ? ' disabled title="Has registrations"' : '') + ' aria-label="Remove"><i class="bi bi-trash"></i></button>' +
            '</div></div></div>';
    }

    function updateTotal() {
        var total = tickets.reduce(function (sum, t) { return sum + (Number(t.quantity) || 0); }, 0);
        $('#ticket-total').text(total).toggleClass('text-warning', total > maxRegistrations);
    }

    $('#btn-add-ticket').on('click', function () {
        tickets.push({ ticketCategoryId: 0, name: '', description: '', quantity: Math.max(1, maxRegistrations), sold: 0 });
        dirty = true;
        render();
        $('#tickets-list [data-prop="name"]').last().trigger('focus');
    });

    $('#tickets-list').on('input', '[data-prop]', function () {
        var t = tickets[Number($(this).closest('.ticket-row').data('index'))];
        var prop = $(this).data('prop');
        t[prop] = prop === 'quantity' ? Number(this.value) : this.value;
        dirty = true;
        updateTotal();
    });

    $('#tickets-list').on('click', '[data-action]', function () {
        var index = Number($(this).closest('.ticket-row').data('index'));
        switch ($(this).data('action')) {
            case 'up': EP.moveItem(tickets, index, -1); break;
            case 'down': EP.moveItem(tickets, index, 1); break;
            case 'remove': tickets.splice(index, 1); break;
        }
        dirty = true;
        render();
    });

    function validateLocally() {
        if (!tickets.length) return 'Add at least one ticket category.';
        var names = {};
        for (var i = 0; i < tickets.length; i++) {
            var t = tickets[i];
            var name = $.trim(t.name).toLowerCase();
            if (!name) return 'Ticket ' + (i + 1) + ' needs a name.';
            if (names[name]) return 'Ticket names must be unique.';
            names[name] = true;
            if (!(t.quantity >= 1)) return '"' + t.name + '" needs at least 1 seat.';
            if (t.quantity < (t.sold || 0)) return '"' + t.name + '" already has ' + t.sold + ' registrations.';
        }
        return null;
    }

    function save($button) {
        var error = validateLocally();
        if (error) {
            EP.toast(error, 'error');
            return $.Deferred().reject().promise();
        }

        EP.setBusy($button, true);
        return EP.api('PUT', '/api/events/' + eventId + '/ticket-categories', tickets)
            .done(function (saved) {
                tickets = saved;
                dirty = false;
                render();
                EP.toast('Ticket categories saved.');
            })
            .fail(function (xhr) { EP.toast(EP.errorMessage(xhr), 'error'); })
            .always(function () { EP.setBusy($button, false); });
    }

    $('#btn-save').on('click', function () { save($(this)); });
    $('#btn-save-next').on('click', function () {
        save($(this)).done(function () { window.location.href = $root.data('next-url'); });
    });
});
