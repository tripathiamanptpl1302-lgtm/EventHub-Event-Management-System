$(function () {
    'use strict';

    var $root = $('#landing-builder');
    if (!$root.length) return;

    var esc = EP.escapeHtml;
    var eventId = $root.data('event-id');
    var state = null;
    var dirty = false;

    var SECTION_TITLES = {
        About: 'About the Event', Schedule: 'Event Schedule', Speakers: 'Speakers & Guests', Sponsors: 'Sponsors',
        Venue: 'Venue Details', FAQs: 'FAQs', Contact: 'Contact Information', Gallery: 'Gallery', Custom: 'More Information'
    };

    var ITEM_SCHEMAS = {
        Schedule: { noun: 'session', fields: [
            { key: 'time', label: 'Time', placeholder: '10:00 AM' },
            { key: 'title', label: 'Title', placeholder: 'Opening keynote' },
            { key: 'description', label: 'Description', type: 'textarea' }] },
        Speakers: { noun: 'speaker', fields: [
            { key: 'name', label: 'Name' },
            { key: 'role', label: 'Role / company' },
            { key: 'bio', label: 'Short bio', type: 'textarea' },
            { key: 'photoUrl', label: 'Photo', type: 'image' }] },
        Sponsors: { noun: 'sponsor', fields: [
            { key: 'name', label: 'Name' },
            { key: 'website', label: 'Website', placeholder: 'https://' },
            { key: 'logoUrl', label: 'Logo', type: 'image' }] },
        FAQs: { noun: 'question', fields: [
            { key: 'question', label: 'Question' },
            { key: 'answer', label: 'Answer', type: 'textarea' }] }
    };

    var TEXT_HINTS = {
        About: 'Leave empty to use the event description.',
        Venue: 'Extra details like parking or directions. Venue name and address come from event details.',
        Contact: 'Extra notes. Organizer name, email and phone come from event details.',
        Custom: 'Any extra information.'
    };

    EP.api('GET', '/api/events/' + eventId + '/landing')
        .done(function (landing) {
            state = landing;
            state.highlights = state.highlights || [];
            state.sections = (state.sections || []).map(normalizeSection);
            fillDesignInputs();
            renderHighlights();
            renderBanner();
            renderSections();
            $('#builder-loading').addClass('d-none');
            $('#builder-body').removeClass('d-none');
        })
        .fail(function (xhr) {
            $('#builder-loading').addClass('d-none');
            $('#builder-error').removeClass('d-none').text(EP.errorMessage(xhr));
        });

    function normalizeSection(s) {
        s.content = s.content && typeof s.content === 'object' ? s.content : {};
        if (ITEM_SCHEMAS[s.sectionType] && !Array.isArray(s.content.items)) s.content.items = [];
        if (s.sectionType === 'Gallery' && !Array.isArray(s.content.images)) s.content.images = [];
        return s;
    }

    function markDirty() { dirty = true; }

    window.addEventListener('beforeunload', function (e) {
        if (dirty) { e.preventDefault(); e.returnValue = ''; }
    });

    function fillDesignInputs() {
        $('input[name="templateKey"][value="' + (state.templateKey === 'modern' ? 'modern' : 'classic') + '"]').prop('checked', true);
        $('#fontFamily').val(state.fontFamily);
        $('#primaryColor').val(state.primaryColor);
        $('#backgroundColor').val(state.backgroundColor);
        $('#textColor').val(state.textColor);
        $('#heroHeading').val(state.heroHeading || '');
        $('#heroSubheading').val(state.heroSubheading || '');
    }

    $('input[name="templateKey"]').on('change', function () { state.templateKey = this.value; markDirty(); });
    $('#fontFamily').on('change', function () { state.fontFamily = this.value; markDirty(); });
    $('#primaryColor, #backgroundColor, #textColor').on('input', function () { state[this.id] = this.value; markDirty(); });
    $('#heroHeading, #heroSubheading').on('input', function () { state[this.id] = this.value; markDirty(); });

    function renderBanner() {
        var url = EP.safeUrl(state.bannerUrl);
        $('#banner-preview').html(url
            ? '<img src="' + esc(url) + '" class="img-fluid rounded mb-1" alt="Banner">' +
              '<button type="button" class="btn btn-sm btn-link text-danger p-0" id="btn-remove-banner">Remove banner</button>'
            : '');
    }

    $('#bannerFile').on('change', function () {
        var file = this.files[0];
        var input = this;
        if (!file) return;
        EP.uploadImage(file)
            .done(function (url) { state.bannerUrl = url; markDirty(); renderBanner(); })
            .fail(function (xhr) { EP.toast(EP.errorMessage(xhr), 'error'); })
            .always(function () { input.value = ''; });
    });

    $(document).on('click', '#btn-remove-banner', function () {
        state.bannerUrl = null;
        markDirty();
        renderBanner();
    });

    function renderHighlights() {
        var $list = $('#highlights-list').empty();
        state.highlights.forEach(function (h, i) {
            $list.append(
                '<li class="list-group-item d-flex justify-content-between align-items-center py-1 small">' +
                '<span>' + esc(h) + '</span>' +
                '<button type="button" class="btn btn-sm btn-link text-danger p-0" data-remove-highlight="' + i + '" aria-label="Remove"><i class="bi bi-x-lg"></i></button></li>');
        });
    }

    function addHighlight() {
        var value = $.trim($('#highlight-input').val());
        if (!value) return;
        if (state.highlights.length >= 10) { EP.toast('You can add up to 10 highlights.', 'error'); return; }
        state.highlights.push(value);
        $('#highlight-input').val('');
        markDirty();
        renderHighlights();
    }

    $('#btn-add-highlight').on('click', addHighlight);
    $('#highlight-input').on('keydown', function (e) { if (e.key === 'Enter') { e.preventDefault(); addHighlight(); } });
    $('#highlights-list').on('click', '[data-remove-highlight]', function () {
        state.highlights.splice(Number($(this).data('remove-highlight')), 1);
        markDirty();
        renderHighlights();
    });

    EP.sortable('#sections-list', '.builder-section', function () { return state.sections; }, function () {
        markDirty();
        renderSections();
    });

    function renderSections() {
        var $list = $('#sections-list').empty();
        if (!state.sections.length) {
            $list.html('<div class="empty-state text-muted py-4">No sections yet. Use <strong>Add section</strong> to add one.</div>');
            return;
        }
        state.sections.forEach(function (s, i) { $list.append(sectionCard(s, i)); });
    }

    function sectionCard(s, i) {
        var last = state.sections.length - 1;
        var open = s._open !== false;

        return '<div class="builder-section card mb-3' + (s.isVisible ? '' : ' is-hidden') + '" data-index="' + i + '">' +
            '<div class="card-header d-flex flex-wrap align-items-center gap-2 bg-white">' +
            '<span class="drag-handle" title="Drag to reorder" aria-hidden="true"><i class="bi bi-grip-vertical"></i></span>' +
            '<span class="badge text-bg-light border">' + esc(s.sectionType) + '</span>' +
            '<input class="form-control form-control-sm fw-semibold flex-grow-1" style="min-width:160px" data-bind="title" value="' + esc(s.title) + '" maxlength="150" aria-label="Section title">' +
            '<div class="btn-group btn-group-sm" role="group">' +
            '<button type="button" class="btn btn-outline-secondary" data-action="up"' + (i === 0 ? ' disabled' : '') + ' title="Move up"><i class="bi bi-arrow-up"></i></button>' +
            '<button type="button" class="btn btn-outline-secondary" data-action="down"' + (i === last ? ' disabled' : '') + ' title="Move down"><i class="bi bi-arrow-down"></i></button>' +
            '<button type="button" class="btn btn-outline-secondary" data-action="toggle" title="' + (s.isVisible ? 'Hide' : 'Show') + ' on page"><i class="bi ' + (s.isVisible ? 'bi-eye' : 'bi-eye-slash') + '"></i></button>' +
            '<button type="button" class="btn btn-outline-danger" data-action="remove" title="Remove section"><i class="bi bi-trash"></i></button>' +
            '</div>' +
            '<button type="button" class="btn btn-sm btn-link text-secondary" data-action="collapse" aria-label="Expand or collapse"><i class="bi ' + (open ? 'bi-chevron-up' : 'bi-chevron-down') + '"></i></button>' +
            '</div>' +
            (open ? '<div class="card-body">' + sectionEditor(s) + '</div>' : '') +
            '</div>';
    }

    function sectionEditor(s) {
        var c = s.content;
        var html = '';

        if (TEXT_HINTS[s.sectionType] !== undefined) {
            html += '<label class="form-label small fw-semibold">Text</label>' +
                '<textarea class="form-control" rows="4" data-bind="content.text">' + esc(c.text || '') + '</textarea>' +
                '<div class="form-text">' + esc(TEXT_HINTS[s.sectionType]) + '</div>';
            if (s.sectionType === 'Venue') {
                html += '<label class="form-label small fw-semibold mt-2">Google Maps link</label>' +
                    '<input class="form-control" data-bind="content.mapUrl" value="' + esc(c.mapUrl || '') + '" placeholder="https://maps.google.com/...">';
            }
        }

        if (ITEM_SCHEMAS[s.sectionType]) html += itemsEditor(s);

        if (s.sectionType === 'Gallery') {
            html += '<div class="row g-2 mb-2">' + c.images.map(function (url, j) {
                return '<div class="col-4 col-md-3 position-relative">' +
                    '<img src="' + esc(EP.safeUrl(url)) + '" class="builder-gallery-img" alt="">' +
                    '<button type="button" class="btn btn-sm btn-danger builder-gallery-remove" data-action="gallery-remove" data-item="' + j + '" aria-label="Remove image"><i class="bi bi-x"></i></button></div>';
            }).join('') + '</div>' +
                '<input type="file" class="form-control form-control-sm" accept="image/png,image/jpeg,image/gif,image/webp" multiple data-gallery-upload>' +
                '<div class="form-text">Max 2 MB per image.</div>';
        }

        return html;
    }

    function itemsEditor(s) {
        var schema = ITEM_SCHEMAS[s.sectionType];
        var list = s.content.items;
        var html = list.length ? '' : '<p class="text-muted small">No ' + schema.noun + 's yet.</p>';

        html += list.map(function (item, j) {
            return '<div class="builder-item border rounded p-2 mb-2">' +
                '<div class="row g-2">' + schema.fields.map(function (f) {
                    return '<div class="' + (f.type === 'textarea' ? 'col-12' : 'col-md-6') + '">' + itemInput(f, item, j) + '</div>';
                }).join('') + '</div>' +
                '<div class="d-flex justify-content-end gap-1 mt-2">' +
                '<button type="button" class="btn btn-sm btn-outline-secondary" data-action="item-up" data-item="' + j + '"' + (j === 0 ? ' disabled' : '') + ' aria-label="Move up"><i class="bi bi-arrow-up"></i></button>' +
                '<button type="button" class="btn btn-sm btn-outline-secondary" data-action="item-down" data-item="' + j + '"' + (j === list.length - 1 ? ' disabled' : '') + ' aria-label="Move down"><i class="bi bi-arrow-down"></i></button>' +
                '<button type="button" class="btn btn-sm btn-outline-danger" data-action="item-remove" data-item="' + j + '">Remove</button>' +
                '</div></div>';
        }).join('');

        return html + '<button type="button" class="btn btn-sm btn-outline-primary" data-action="item-add"><i class="bi bi-plus"></i> Add ' + schema.noun + '</button>';
    }

    function itemInput(f, item, j) {
        var bind = 'content.items.' + j + '.' + f.key;
        var value = item[f.key] || '';
        var label = '<label class="form-label small mb-1">' + esc(f.label) + '</label>';

        if (f.type === 'textarea') {
            return label + '<textarea class="form-control form-control-sm" rows="2" data-bind="' + bind + '">' + esc(value) + '</textarea>';
        }
        if (f.type === 'image') {
            var url = EP.safeUrl(value);
            return label + '<div class="d-flex gap-2 align-items-center">' +
                (url ? '<img src="' + esc(url) + '" class="builder-thumb" alt="">' : '') +
                '<input type="file" class="form-control form-control-sm" accept="image/png,image/jpeg,image/gif,image/webp" data-upload="' + bind + '">' +
                (url ? '<button type="button" class="btn btn-sm btn-link text-danger" data-action="clear" data-target="' + bind + '">Remove</button>' : '') +
                '</div>';
        }
        return label + '<input class="form-control form-control-sm" data-bind="' + bind + '" value="' + esc(value) + '" placeholder="' + esc(f.placeholder || '') + '">';
    }

    function setPath(obj, path, value) {
        var parts = path.split('.');
        var target = obj;
        for (var i = 0; i < parts.length - 1; i++) target = target[parts[i]];
        target[parts[parts.length - 1]] = value;
    }

    function sectionOf(el) {
        return state.sections[Number($(el).closest('.builder-section').data('index'))];
    }

    $('#sections-list').on('input', '[data-bind]', function () {
        setPath(sectionOf(this), $(this).data('bind'), this.value);
        markDirty();
    });

    $('#sections-list').on('click', '[data-action]', function () {
        var $btn = $(this);
        var index = Number($btn.closest('.builder-section').data('index'));
        var section = state.sections[index];
        var item = Number($btn.data('item'));

        switch ($btn.data('action')) {
            case 'up': EP.moveItem(state.sections, index, -1); break;
            case 'down': EP.moveItem(state.sections, index, 1); break;
            case 'toggle': section.isVisible = !section.isVisible; break;
            case 'collapse': section._open = section._open === false; break;
            case 'remove':
                if (!window.confirm('Remove the "' + section.title + '" section?')) return;
                state.sections.splice(index, 1);
                break;
            case 'item-add':
                var blank = {};
                ITEM_SCHEMAS[section.sectionType].fields.forEach(function (f) { blank[f.key] = ''; });
                section.content.items.push(blank);
                break;
            case 'item-remove': section.content.items.splice(item, 1); break;
            case 'item-up': EP.moveItem(section.content.items, item, -1); break;
            case 'item-down': EP.moveItem(section.content.items, item, 1); break;
            case 'clear': setPath(section, $btn.data('target'), ''); break;
            case 'gallery-remove': section.content.images.splice(item, 1); break;
        }

        markDirty();
        renderSections();
    });

    $('#sections-list').on('change', '[data-upload]', function () {
        var input = this;
        var section = sectionOf(input);
        var path = $(input).data('upload');
        if (!input.files[0]) return;

        $(input).prop('disabled', true);
        EP.uploadImage(input.files[0])
            .done(function (url) { setPath(section, path, url); markDirty(); renderSections(); })
            .fail(function (xhr) { EP.toast(EP.errorMessage(xhr), 'error'); $(input).prop('disabled', false).val(''); });
    });

    $('#sections-list').on('change', '[data-gallery-upload]', function () {
        var input = this;
        var section = sectionOf(input);
        var files = Array.prototype.slice.call(input.files);
        $(input).prop('disabled', true);

        function next() {
            var file = files.shift();
            if (!file) { markDirty(); renderSections(); return; }
            EP.uploadImage(file)
                .done(function (url) { section.content.images.push(url); })
                .fail(function (xhr) { EP.toast(EP.errorMessage(xhr), 'error'); })
                .always(next);
        }
        next();
    });

    $('[data-add-section]').on('click', function () {
        var type = $(this).data('add-section');
        state.sections.push(normalizeSection({ sectionType: type, title: SECTION_TITLES[type], isVisible: true, content: {} }));
        markDirty();
        renderSections();
        $('#sections-list .builder-section').last()[0].scrollIntoView({ behavior: 'smooth', block: 'center' });
    });

    function buildPayload() {
        return {
            eventId: eventId,
            templateKey: state.templateKey,
            heroHeading: state.heroHeading || null,
            heroSubheading: state.heroSubheading || null,
            bannerUrl: state.bannerUrl || null,
            highlights: state.highlights,
            primaryColor: state.primaryColor,
            backgroundColor: state.backgroundColor,
            textColor: state.textColor,
            fontFamily: state.fontFamily,
            sections: state.sections.map(function (s) {
                return { sectionType: s.sectionType, title: s.title, isVisible: s.isVisible, content: s.content };
            })
        };
    }

    function save($button) {
        if (state.sections.some(function (s) { return !$.trim(s.title); })) {
            EP.toast('Every section needs a title.', 'error');
            return $.Deferred().reject().promise();
        }

        EP.setBusy($button, true);
        return EP.api('PUT', '/api/events/' + eventId + '/landing', buildPayload())
            .done(function () { dirty = false; EP.toast('Landing page saved.'); })
            .fail(function (xhr) { EP.toast(EP.errorMessage(xhr), 'error'); })
            .always(function () { EP.setBusy($button, false); });
    }

    $('#btn-save').on('click', function () { save($(this)); });
    $('#btn-save-next').on('click', function () {
        save($(this)).done(function () { window.location.href = $root.data('next-url'); });
    });

    var previewData = null;
    $('#btn-preview').on('click', function () {
        var $button = $(this);
        var show = function () {
            var data = $.extend({}, previewData, { landing: buildPayload() });
            EPLanding.render($('#preview-root'), data, { preview: true });
            bootstrap.Modal.getOrCreateInstance('#preview-modal').show();
        };

        if (previewData) { show(); return; }

        EP.setBusy($button, true, 'Loading...');
        EP.api('GET', '/api/events/' + eventId + '/landing/preview')
            .done(function (data) { previewData = data; show(); })
            .fail(function (xhr) { EP.toast(EP.errorMessage(xhr), 'error'); })
            .always(function () { EP.setBusy($button, false); });
    });

    $('[data-preview-width]').on('click', function () {
        $('[data-preview-width]').removeClass('active');
        $(this).addClass('active');
        $('#preview-frame').css('max-width', $(this).data('preview-width'));
    });
});
