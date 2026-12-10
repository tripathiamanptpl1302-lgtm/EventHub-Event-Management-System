(function (window, $) {
    'use strict';

    var esc = EP.escapeHtml;
    var FONTS = ['Inter', 'Poppins', 'Roboto', 'Montserrat', 'Lora', 'Playfair Display'];
    var DEFAULTS = { templateKey: 'classic', primaryColor: '#4f46e5', backgroundColor: '#ffffff', textColor: '#1f2937', fontFamily: 'Inter' };
    var EMAIL_RE = /^[^@\s]+@[^@\s]+\.[^@\s]+$/;
    var PHONE_RE = /^\+?[0-9][0-9\s-]{6,18}$/;
    var TEXT_TYPES = ['ShortText', 'LongText', 'Email', 'Phone'];
    var uid = 0;

    function color(value, fallback) {
        return /^#[0-9a-f]{6}$/i.test(value || '') ? value : fallback;
    }

    function text(value) {
        return esc(value).replace(/\n/g, '<br>');
    }

    function loadFont(name) {
        if (FONTS.indexOf(name) === -1 || name === 'Inter') return;
        var id = 'lp-font-' + name.replace(/\s/g, '-');
        if (document.getElementById(id)) return;
        var link = document.createElement('link');
        link.id = id;
        link.rel = 'stylesheet';
        link.href = 'https://fonts.googleapis.com/css2?family=' + name.replace(/ /g, '+') + ':wght@400;600;700&display=swap';
        document.head.appendChild(link);
    }

    function items(content) {
        return content && Array.isArray(content.items) ? content.items : [];
    }

    function render($container, data, options) {
        options = options || {};
        var ev = data.event;
        var L = $.extend({}, DEFAULTS, data.landing || {});
        var font = FONTS.indexOf(L.fontFamily) === -1 ? 'Inter' : L.fontFamily;
        var template = L.templateKey === 'modern' ? 'modern' : 'classic';
        loadFont(font);

        var style = '--lp-primary:' + color(L.primaryColor, DEFAULTS.primaryColor) +
            ';--lp-bg:' + color(L.backgroundColor, DEFAULTS.backgroundColor) +
            ';--lp-text:' + color(L.textColor, DEFAULTS.textColor) +
            ";--lp-font:'" + font + "', system-ui, sans-serif;";

        var sections = (L.sections || []).filter(function (s) { return s.isVisible; });
        var sectionsHtml = sections.map(function (s) { return renderSection(s, ev, options); }).join('');
        var mainCol = template === 'modern' ? 'col-lg-7' : 'col-lg-10 mx-auto';
        var sideCol = template === 'modern' ? 'col-lg-5' : 'col-lg-8 mx-auto';

        var html =
            '<div class="lp lp-' + template + '" style="' + esc(style) + '">' +
            renderHero(ev, L, data.registration) +
            renderHighlights(L.highlights) +
            '<div class="lp-body container"><div class="row g-4">' +
            '<div class="' + mainCol + '">' + sectionsHtml + renderPhotos(data.images) + renderVideo(ev.promoVideoUrl) + '</div>' +
            '<div class="' + sideCol + '"><div class="lp-sticky">' + renderRegistration(data, options) + '</div></div>' +
            '</div></div>' +
            '<footer class="lp-footer">Organized by ' + esc(ev.organizationName || ev.organizerName) + ' &middot; Powered by EventHub</footer>' +
            '</div>';

        $container.html(html);
        bindForm($container.find('.lp-form'), data, options);
    }

    function renderHero(ev, L, registration) {
        var banner = EP.safeUrl(L.bannerUrl || ev.bannerUrl);
        var logo = EP.safeUrl(ev.logoUrl);
        var where = ev.mode === 'Online' ? 'Online event' : [ev.venueName, ev.city].filter(Boolean).join(', ');
        var cancelled = ev.status === 'Cancelled' ? '<span class="badge bg-danger mb-2">This event has been cancelled</span>' : '';
        var cta = registration && registration.isOpen ? '<a href="#lp-register" class="btn lp-btn btn-lg mt-3">Register now</a>' : '';

        return '<header class="lp-hero' + (banner ? ' has-banner' : '') + '">' +
            (banner ? '<img class="lp-hero-img" src="' + esc(banner) + '" alt="">' : '') +
            '<div class="lp-hero-content container">' +
            (logo ? '<img class="lp-logo" src="' + esc(logo) + '" alt="">' : '') +
            cancelled +
            (ev.categoryName ? '<div class="lp-category">' + esc(ev.categoryName) + '</div>' : '') +
            '<h1 class="lp-title">' + esc(L.heroHeading || ev.title) + '</h1>' +
            (L.heroSubheading ? '<p class="lp-subtitle">' + esc(L.heroSubheading) + '</p>' : '') +
            '<div class="lp-meta">' +
            '<span><i class="bi bi-calendar3"></i> ' + esc(EP.formatDate(ev.eventDate)) + '</span>' +
            '<span><i class="bi bi-clock"></i> ' + esc(EP.formatTime(ev.startTime)) + ' – ' + esc(EP.formatTime(ev.endTime)) + '</span>' +
            '<span><i class="bi ' + (ev.mode === 'Online' ? 'bi-camera-video' : 'bi-geo-alt') + '"></i> ' + esc(where) + '</span>' +
            '</div>' + cta +
            '</div></header>';
    }

    function renderHighlights(list) {
        list = (list || []).filter(Boolean);
        if (!list.length) return '';
        return '<div class="lp-highlights container"><div class="row g-3 justify-content-center">' +
            list.map(function (h) {
                return '<div class="col-sm-6 col-lg-4"><div class="lp-highlight"><i class="bi bi-stars"></i> ' + esc(h) + '</div></div>';
            }).join('') + '</div></div>';
    }

    function renderSection(s, ev, options) {
        var c = s.content || {};
        var body = '';

        switch (s.sectionType) {
            case 'About':
                var about = c.text || ev.description;
                body = about ? '<p>' + text(about) + '</p>' : '';
                break;

            case 'Custom':
                body = c.text ? '<p>' + text(c.text) + '</p>' : '';
                break;

            case 'Schedule':
                body = items(c).length ? '<ul class="lp-timeline">' + items(c).map(function (i) {
                    return '<li><div class="lp-time">' + esc(i.time) + '</div><div><strong>' + esc(i.title) + '</strong>' +
                        (i.description ? '<div class="lp-muted">' + text(i.description) + '</div>' : '') + '</div></li>';
                }).join('') + '</ul>' : '';
                break;

            case 'Speakers':
                body = items(c).length ? '<div class="row g-3">' + items(c).map(function (p) {
                    var photo = EP.safeUrl(p.photoUrl);
                    var initials = String(p.name || '?').split(' ').map(function (w) { return w.charAt(0); }).join('').substring(0, 2);
                    return '<div class="col-sm-6 col-md-4"><div class="lp-card text-center">' +
                        (photo ? '<img class="lp-avatar" src="' + esc(photo) + '" alt="">' : '<div class="lp-avatar lp-avatar-initials">' + esc(initials) + '</div>') +
                        '<div class="fw-semibold mt-2">' + esc(p.name) + '</div>' +
                        (p.role ? '<div class="lp-muted small">' + esc(p.role) + '</div>' : '') +
                        (p.bio ? '<p class="small mt-2 mb-0">' + text(p.bio) + '</p>' : '') +
                        '</div></div>';
                }).join('') + '</div>' : '';
                break;

            case 'Sponsors':
                body = items(c).length ? '<div class="lp-sponsors">' + items(c).map(function (sp) {
                    var logo = EP.safeUrl(sp.logoUrl);
                    var site = EP.safeUrl(sp.website);
                    var inner = logo ? '<img src="' + esc(logo) + '" alt="' + esc(sp.name) + '">' : '<span>' + esc(sp.name) + '</span>';
                    return site
                        ? '<a class="lp-sponsor" href="' + esc(site) + '" target="_blank" rel="noopener nofollow">' + inner + '</a>'
                        : '<div class="lp-sponsor">' + inner + '</div>';
                }).join('') + '</div>' : '';
                break;

            case 'Venue':
                var map = EP.safeUrl(c.mapUrl);
                if (ev.mode === 'Online') {
                    body = '<p><i class="bi bi-camera-video"></i> This is an online event. The joining link is shared after registration.</p>';
                } else {
                    body = '<p class="mb-1"><strong>' + esc(ev.venueName) + '</strong></p>' +
                        '<p class="lp-muted">' + esc([ev.venueAddress, ev.city].filter(Boolean).join(', ')) + '</p>';
                }
                body += (c.text ? '<p>' + text(c.text) + '</p>' : '') +
                    (map ? '<a class="btn btn-sm lp-btn-outline" href="' + esc(map) + '" target="_blank" rel="noopener"><i class="bi bi-map"></i> Open in Maps</a>' : '');
                break;

            case 'FAQs':
                body = items(c).length ? items(c).map(function (f) {
                    return '<details class="lp-faq"><summary>' + esc(f.question) + '</summary><p>' + text(f.answer) + '</p></details>';
                }).join('') : '';
                break;

            case 'Contact':
                body = '<ul class="list-unstyled mb-2">' +
                    '<li><i class="bi bi-person"></i> ' + esc(ev.organizerName) + '</li>' +
                    (ev.contactEmail ? '<li><i class="bi bi-envelope"></i> <a href="mailto:' + esc(ev.contactEmail) + '">' + esc(ev.contactEmail) + '</a></li>' : '') +
                    (ev.contactPhone ? '<li><i class="bi bi-telephone"></i> <a href="tel:' + esc(ev.contactPhone) + '">' + esc(ev.contactPhone) + '</a></li>' : '') +
                    '</ul>' + (c.text ? '<p>' + text(c.text) + '</p>' : '');
                break;

            case 'Gallery':
                var images = (c.images || []).map(EP.safeUrl).filter(Boolean);
                body = images.length ? '<div class="row g-2">' + images.map(function (src) {
                    return '<div class="col-6 col-md-4"><img class="lp-gallery-img" src="' + esc(src) + '" alt="" loading="lazy"></div>';
                }).join('') + '</div>' : '';
                break;
        }

        if (!body) {
            if (!options.preview) return '';
            body = '<p class="lp-muted fst-italic">This section is empty and will be hidden on the live page.</p>';
        }

        return '<section class="lp-section"><h2 class="lp-section-title">' + esc(s.title) + '</h2>' + body + '</section>';
    }

    function renderPhotos(images) {
        var urls = (images || []).map(function (i) { return EP.safeUrl(i.imageUrl); }).filter(Boolean);
        if (!urls.length) return '';
        return '<section class="lp-section"><h2 class="lp-section-title">Photos</h2><div class="row g-2">' +
            urls.map(function (src) {
                return '<div class="col-6 col-md-4"><a href="' + esc(src) + '" target="_blank" rel="noopener">' +
                    '<img class="lp-gallery-img" src="' + esc(src) + '" alt="" loading="lazy"></a></div>';
            }).join('') + '</div></section>';
    }

    function renderVideo(url) {
        url = EP.safeUrl(url);
        if (!url) return '';
        var match = url.match(/(?:youtube\.com\/watch\?v=|youtu\.be\/|youtube\.com\/embed\/)([\w-]{6,20})/);
        var inner = match
            ? '<div class="ratio ratio-16x9"><iframe src="https://www.youtube-nocookie.com/embed/' + match[1] + '" title="Promo video" allowfullscreen loading="lazy"></iframe></div>'
            : '<a class="btn lp-btn-outline" href="' + esc(url) + '" target="_blank" rel="noopener"><i class="bi bi-play-circle"></i> Watch the promo video</a>';
        return '<section class="lp-section"><h2 class="lp-section-title">Watch</h2>' + inner + '</section>';
    }

    function renderRegistration(data, options) {
        var reg = data.registration || {};
        var categories = data.ticketCategories || [];

        if (!reg.isOpen && !options.preview) {
            return '<section class="lp-section lp-register" id="lp-register"><h2 class="lp-section-title">Registration</h2>' +
                '<div class="lp-closed"><i class="bi bi-lock"></i> ' + esc(reg.message) + '</div></section>';
        }

        var notice = options.preview
            ? '<div class="alert alert-warning small py-2">Preview: ' + esc(reg.isOpen ? 'submitting will not save anything.' : reg.message) + '</div>'
            : '';

        return '<section class="lp-section lp-register" id="lp-register">' +
            '<h2 class="lp-section-title">Register</h2>' + notice +
            '<p class="lp-seats"><i class="bi bi-people"></i> ' + esc(reg.isOpen ? reg.message : reg.seatsRemaining + ' seats available') + '</p>' +
            '<form class="lp-form" novalidate>' +
            '<div class="mb-3"><label class="form-label">Ticket category <span class="text-danger">*</span></label>' +
            '<div class="lp-tickets">' + categories.map(ticketOption).join('') + '</div>' +
            '<div class="invalid-feedback d-block" data-error-for="ticketCategoryId"></div></div>' +
            renderFields(data.formFields) +
            '<div class="alert alert-danger d-none lp-form-error" role="alert"></div>' +
            '<button type="submit" class="btn lp-btn btn-lg w-100">Complete registration</button>' +
            '</form></section>';
    }

    function ticketOption(c) {
        var soldOut = c.remaining <= 0;
        return '<label class="lp-ticket' + (soldOut ? ' is-disabled' : '') + '">' +
            '<input type="radio" name="ticketCategoryId" value="' + c.ticketCategoryId + '"' + (soldOut ? ' disabled' : '') + '>' +
            '<span class="lp-ticket-body"><strong>' + esc(c.name) + '</strong>' +
            (c.description ? '<small>' + esc(c.description) + '</small>' : '') + '</span>' +
            '<span class="lp-ticket-seats">' + (soldOut ? 'Sold out' : c.remaining + ' left') + '</span></label>';
    }

    function renderFields(fields) {
        return (fields || []).map(renderField).join('');
    }

    function renderField(f) {
        var id = 'lpf' + (++uid);
        var options = f.options || [];
        var placeholder = f.placeholder ? ' placeholder="' + esc(f.placeholder) + '"' : '';
        var required = f.isRequired ? ' <span class="text-danger">*</span>' : '';
        var isGroup = f.fieldType === 'Radio' || f.fieldType === 'Checkbox';
        var input;

        switch (f.fieldType) {
            case 'LongText':
                input = '<textarea class="form-control" id="' + id + '" rows="3"' + placeholder + '></textarea>';
                break;
            case 'Email':
                input = '<input type="email" class="form-control" id="' + id + '"' + placeholder + '>';
                break;
            case 'Phone':
                input = '<input type="tel" class="form-control" id="' + id + '"' + placeholder + '>';
                break;
            case 'Number':
                input = '<input type="number" step="any" class="form-control" id="' + id + '"' + placeholder +
                    (f.minValue !== null && f.minValue !== undefined ? ' min="' + esc(f.minValue) + '"' : '') +
                    (f.maxValue !== null && f.maxValue !== undefined ? ' max="' + esc(f.maxValue) + '"' : '') + '>';
                break;
            case 'Date':
                input = '<input type="date" class="form-control" id="' + id + '">';
                break;
            case 'Dropdown':
                input = '<select class="form-select" id="' + id + '"><option value="">' + esc(f.placeholder || 'Select an option') + '</option>' +
                    options.map(function (o) { return '<option>' + esc(o) + '</option>'; }).join('') + '</select>';
                break;
            case 'Radio':
            case 'Checkbox':
                var type = f.fieldType === 'Radio' ? 'radio' : 'checkbox';
                input = options.map(function (o, i) {
                    return '<div class="form-check"><input class="form-check-input" type="' + type + '" name="' + id + '" id="' + id + '_' + i + '" value="' + esc(o) + '">' +
                        '<label class="form-check-label" for="' + id + '_' + i + '">' + esc(o) + '</label></div>';
                }).join('');
                break;
            case 'File':

                input = '<input type="file" class="form-control" id="' + id + '" data-file-input accept=".pdf,.jpg,.jpeg,.png,.doc,.docx">' +
                    '<input type="hidden" data-file-key value="">' +
                    '<div class="form-text" data-file-status>PDF, Word or image, max 5 MB.</div>';
                break;
            default:
                input = '<input type="text" class="form-control" id="' + id + '"' + placeholder + (f.maxLength ? ' maxlength="' + esc(f.maxLength) + '"' : '') + '>';
        }

        return '<div class="mb-3 lp-field" data-field-id="' + esc(f.formFieldId) + '" data-type="' + esc(f.fieldType) + '">' +
            '<label class="form-label"' + (isGroup ? '' : ' for="' + id + '"') + '>' + esc(f.label) + required + '</label>' +
            input + '<div class="invalid-feedback d-block" data-error></div></div>';
    }

    function readValue($field) {
        var type = $field.attr('data-type');
        if (type === 'Radio') return $field.find('input:checked').val() || '';
        if (type === 'Checkbox') return $field.find('input:checked').map(function () { return this.value; }).get().join('; ');
        if (type === 'File') return $field.find('[data-file-key]').val() || '';
        return String($field.find('input, textarea, select').first().val() || '').trim();
    }

    function validateValue(f, value) {
        if (!value) return f.isRequired ? f.label + ' is required.' : null;

        switch (f.fieldType) {
            case 'Email':
                if (!EMAIL_RE.test(value)) return f.label + ' must be a valid email address.';
                break;
            case 'Phone':
                if (!PHONE_RE.test(value)) return f.label + ' must be a valid phone number.';
                break;
            case 'Number':
                var n = Number(value);
                if (isNaN(n)) return f.label + ' must be a number.';
                if (f.minValue !== null && f.minValue !== undefined && n < f.minValue) return f.label + ' must be at least ' + f.minValue + '.';
                if (f.maxValue !== null && f.maxValue !== undefined && n > f.maxValue) return f.label + ' must be at most ' + f.maxValue + '.';
                return null;
            case 'Date':
                return /^\d{4}-\d{2}-\d{2}$/.test(value) ? null : f.label + ' must be a valid date.';
            case 'Dropdown':
            case 'Radio':
            case 'Checkbox':
            case 'File':
                return null;
        }

        if (TEXT_TYPES.indexOf(f.fieldType) !== -1) {
            var max = f.maxLength || (f.fieldType === 'LongText' ? 2000 : 200);
            if (f.minLength && value.length < f.minLength) return f.label + ' must be at least ' + f.minLength + ' characters.';
            if (value.length > max) return f.label + ' must be at most ' + max + ' characters.';
        }
        return null;
    }

    function clearErrors($form) {
        $form.find('[data-error], [data-error-for]').text('');
        $form.find('.is-invalid').removeClass('is-invalid');
        $form.find('.lp-form-error').addClass('d-none').text('');
    }

    function showFieldError($field, message) {
        $field.find('[data-error]').text(message);
        $field.find('.form-control, .form-select').addClass('is-invalid');
    }

    function validateForm($form, fields, requireTicket) {
        clearErrors($form);
        var byId = {};
        (fields || []).forEach(function (f) { byId[String(f.formFieldId)] = f; });

        var valid = true;
        var answers = [];
        var ticket = $form.find('input[name="ticketCategoryId"]:checked').val();

        if (requireTicket && !ticket) {
            $form.find('[data-error-for="ticketCategoryId"]').text('Please choose a ticket category.');
            valid = false;
        }

        $form.find('.lp-field').each(function (index) {
            var $field = $(this);

            var f = byId[$field.attr('data-field-id')] && $field.attr('data-field-id') !== '0' ? byId[$field.attr('data-field-id')] : fields[index];
            if (!f) return;
            var value = readValue($field);
            var error = validateValue(f, value);
            if (error) {
                showFieldError($field, error);
                valid = false;
            }
            answers.push({ formFieldId: f.formFieldId, value: value });
        });

        if (!valid) {
            var $first = $form.find('.is-invalid, [data-error]:not(:empty), [data-error-for]:not(:empty)').first();
            var target = $first.closest('.lp-field, .mb-3')[0];
            if (target) target.scrollIntoView({ behavior: 'smooth', block: 'center' });
        }

        return { valid: valid, answers: answers, ticketCategoryId: ticket ? Number(ticket) : null };
    }

    function bindForm($form, data, options) {
        if (!$form.length) return;
        var uploading = 0;

        $form.on('change', '[data-file-input]', function () {
            var $field = $(this).closest('.lp-field');
            var $key = $field.find('[data-file-key]');
            var $status = $field.find('[data-file-status]');
            var $submit = $form.find('[type="submit"]');
            var file = this.files && this.files[0];
            $key.val('');
            $field.find('[data-error]').text('');
            $(this).removeClass('is-invalid');
            if (!file) return;

            if (options.preview) {
                $key.val('preview');
                $status.text('Preview: the file is not uploaded.');
                return;
            }
            if (file.size > 5 * 1024 * 1024) {
                showFieldError($field, 'The file is larger than 5 MB.');
                this.value = '';
                return;
            }

            uploading++;
            $submit.prop('disabled', true);
            $status.text('Uploading ' + file.name + '...');

            EP.uploadFile('/event/' + encodeURIComponent(data.event.slug) + '/upload', file)
                .done(function (response) {
                    $key.val(response.key);
                    $status.html('<i class="bi bi-check-circle text-success"></i> ' + esc(response.fileName) + ' uploaded.');
                })
                .fail(function (xhr) {
                    $status.text('PDF, Word or image, max 5 MB.');
                    showFieldError($field, xhr.status === 429 ? 'Too many uploads. Please wait a minute and try again.' : EP.errorMessage(xhr));
                })
                .always(function () {
                    uploading--;
                    if (!uploading) $submit.prop('disabled', false);
                });
        });

        $form.on('submit', function (e) {
            e.preventDefault();
            if (uploading) return;
            var result = validateForm($form, data.formFields, true);
            if (!result.valid) return;

            if (options.preview) {
                EP.toast('Looks good! This is only a preview, nothing was saved.', 'info');
                return;
            }

            var slug = data.event.slug;
            var $button = $form.find('[type="submit"]');
            EP.setBusy($button, true, 'Registering...');

            EP.api('POST', '/api/public/events/' + encodeURIComponent(slug) + '/registrations', {
                ticketCategoryId: result.ticketCategoryId,
                answers: result.answers
            }).done(function (response) {
                window.location.href = '/event/' + encodeURIComponent(slug) + '/registered/' + encodeURIComponent(response.registrationCode);
            }).fail(function (xhr) {
                EP.setBusy($button, false);
                var r = xhr.responseJSON || {};
                if (r.fieldErrors) {
                    Object.keys(r.fieldErrors).forEach(function (key) {
                        if (key === 'ticketCategoryId') {
                            $form.find('[data-error-for="ticketCategoryId"]').text(r.fieldErrors[key]);
                        } else {
                            showFieldError($form.find('.lp-field[data-field-id="' + CSS.escape(key) + '"]'), r.fieldErrors[key]);
                        }
                    });
                }
                $form.find('.lp-form-error').removeClass('d-none').text(EP.errorMessage(xhr));
            });
        });
    }

    window.EPLanding = {
        render: render,
        renderFields: renderFields,
        validateForm: validateForm
    };
})(window, jQuery);
