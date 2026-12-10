$(function () {
    'use strict';

    var $root = $('#event-root');
    var slug = $root.data('slug');
    var previewId = $root.data('preview-event-id');
    var isPreview = !!previewId;

    var request = isPreview
        ? EP.api('GET', '/api/events/' + previewId + '/landing/preview')
        : EP.api('GET', '/api/public/events/' + encodeURIComponent(slug));

    request
        .done(function (data) {
            document.title = data.event.title + (isPreview ? ' (preview)' : '') + ' · EventHub';
            EPLanding.render($root, data, { preview: isPreview });
        })
        .fail(function (xhr) {
            var notFound = xhr.status === 404;
            $root.html(
                '<div class="container py-5"><div class="empty-state py-5">' +
                '<i class="bi ' + (notFound ? 'bi-calendar-x' : 'bi-wifi-off') + ' display-5 text-muted"></i>' +
                '<h1 class="h4 mt-3">' + (notFound ? 'Event not found' : 'Could not load this event') + '</h1>' +
                '<p class="text-muted">' + EP.escapeHtml(notFound
                    ? 'This event does not exist or is not published.'
                    : EP.errorMessage(xhr)) + '</p>' +
                '</div></div>');
        });
});
