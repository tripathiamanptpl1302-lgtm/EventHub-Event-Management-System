(function (window, $) {
    'use strict';

    var config = window.EP_CONFIG || {};
    var apiBase = (config.apiBase || '').replace(/\/$/, '');

    function api(method, url, data) {
        var headers = {};
        if (config.token) headers.Authorization = 'Bearer ' + config.token;

        return $.ajax({
            url: apiBase + url,
            method: method,
            contentType: 'application/json',
            dataType: 'json',
            data: data === undefined ? undefined : JSON.stringify(data),
            headers: headers
        });
    }

    function errorMessage(xhr) {
        if (!xhr) return 'Something went wrong.';
        if (xhr.status === 0) return 'Cannot reach the API at ' + apiBase + '. Start the EventPlatform.Api project and try again.';
        if (xhr.status === 401) return 'Your session has expired. Please log in again.';
        if (xhr.status === 403) return 'You are not allowed to do this.';
        if (xhr.status === 429) return 'Too many attempts. Please wait a minute and try again.';

        var r = xhr.responseJSON;
        if (r) {
            if (r.message) return r.message;
            if (r.errors) {
                return Object.keys(r.errors).map(function (k) { return r.errors[k].join(' '); }).join(' ');
            }
            if (r.title) return r.title;
        }
        return 'Something went wrong. Please try again.';
    }

    function escapeHtml(value) {
        return String(value === null || value === undefined ? '' : value).replace(/[&<>"']/g, function (c) {
            return { '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c];
        });
    }

    function safeUrl(url) {
        if (!url) return '';
        url = String(url).trim();
        if (url.indexOf('/uploads/') === 0 && url.indexOf('..') === -1) return url;
        return /^https?:\/\//i.test(url) ? url : '';
    }

    function toast(message, type) {
        var $container = $('#ep-toasts');
        if (!$container.length) {
            $container = $('<div id="ep-toasts" class="toast-container position-fixed bottom-0 end-0 p-3" style="z-index:2000"></div>').appendTo('body');
        }
        var css = type === 'error' ? 'text-bg-danger' : type === 'info' ? 'text-bg-primary' : 'text-bg-success';
        var $toast = $(
            '<div class="toast align-items-center border-0 ' + css + '" role="status" aria-live="polite">' +
            '<div class="d-flex"><div class="toast-body"></div>' +
            '<button type="button" class="btn-close btn-close-white me-2 m-auto" data-bs-dismiss="toast" aria-label="Close"></button></div></div>');
        $toast.find('.toast-body').text(message);
        $container.append($toast);
        var instance = new bootstrap.Toast($toast[0], { delay: 4000 });
        $toast.on('hidden.bs.toast', function () { $toast.remove(); });
        instance.show();
    }

    function setBusy($button, busy, text) {
        if (busy) {
            $button.data('original-html', $button.html())
                .prop('disabled', true)
                .html('<span class="spinner-border spinner-border-sm me-1" aria-hidden="true"></span>' + escapeHtml(text || 'Saving...'));
        } else {
            $button.prop('disabled', false).html($button.data('original-html'));
        }
    }

    function uploadFile(url, file) {
        var form = new FormData();
        form.append('file', file);
        return $.ajax({
            url: url,
            method: 'POST',
            data: form,
            processData: false,
            contentType: false,
            headers: { RequestVerificationToken: $('input[name="__RequestVerificationToken"]').first().val() }
        });
    }

    function uploadImage(file) {
        return uploadFile('/Uploads/Image', file).then(function (response) { return response.url; });
    }

    function sortable(listSelector, itemSelector, getArray, onMoved) {
        var el = document.querySelector(listSelector);
        if (!el || !window.Sortable) return;
        Sortable.create(el, {
            handle: '.drag-handle',
            draggable: itemSelector,
            animation: 150,
            onEnd: function (e) {
                var from = e.oldDraggableIndex !== undefined ? e.oldDraggableIndex : e.oldIndex;
                var to = e.newDraggableIndex !== undefined ? e.newDraggableIndex : e.newIndex;
                if (from === to) return;
                var arr = getArray();
                arr.splice(to, 0, arr.splice(from, 1)[0]);
                onMoved();
            }
        });
    }

    function formatDate(value) {
        if (!value) return '';
        var date = new Date(value);
        return isNaN(date) ? '' : date.toLocaleDateString('en-IN', { weekday: 'short', day: 'numeric', month: 'short', year: 'numeric' });
    }

    function formatTime(value) {
        if (!value) return '';
        var parts = String(value).split(':');
        var hours = parseInt(parts[0], 10);
        var minutes = parts[1] || '00';
        var suffix = hours >= 12 ? 'PM' : 'AM';
        hours = hours % 12 || 12;
        return hours + ':' + minutes + ' ' + suffix;
    }

    function moveItem(arr, index, direction) {
        var target = index + direction;
        if (target < 0 || target >= arr.length) return false;
        var item = arr.splice(index, 1)[0];
        arr.splice(target, 0, item);
        return true;
    }

    window.EP = {
        api: api,
        errorMessage: errorMessage,
        escapeHtml: escapeHtml,
        safeUrl: safeUrl,
        toast: toast,
        setBusy: setBusy,
        uploadFile: uploadFile,
        sortable: sortable,
        uploadImage: uploadImage,
        formatDate: formatDate,
        formatTime: formatTime,
        moveItem: moveItem
    };

    $(function () {
        $(document).on('submit', 'form[data-confirm]', function (e) {
            if (!window.confirm($(this).data('confirm'))) e.preventDefault();
        });

        $(document).on('submit', 'form', function () {
            var $form = $(this);
            if ($.fn.valid && $form.data('validator') && !$form.valid()) return;
            var $btn = $form.find('button[type="submit"][data-busy-text]');
            if ($btn.length) setBusy($btn, true, $btn.data('busy-text'));
        });

        $(document).on('click', '[data-copy]', function () {
            var value = $($(this).data('copy')).val();
            navigator.clipboard.writeText(value).then(function () { toast('Link copied to clipboard.'); });
        });
    });
})(window, jQuery);
