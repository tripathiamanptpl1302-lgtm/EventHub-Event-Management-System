$(function () {
    'use strict';

    var $root = $('#form-builder');
    if (!$root.length) return;

    var esc = EP.escapeHtml;
    var eventId = $root.data('event-id');
    var fields = [];
    var dirty = false;

    var TYPES = [
        { value: 'ShortText', label: 'Short text' },
        { value: 'LongText', label: 'Long text' },
        { value: 'Email', label: 'Email' },
        { value: 'Phone', label: 'Phone' },
        { value: 'Number', label: 'Number' },
        { value: 'Dropdown', label: 'Dropdown' },
        { value: 'Radio', label: 'Radio buttons' },
        { value: 'Checkbox', label: 'Checkboxes' },
        { value: 'Date', label: 'Date' },
        { value: 'File', label: 'File upload' }
    ];
    var CHOICE_TYPES = ['Dropdown', 'Radio', 'Checkbox'];
    var TEXT_TYPES = ['ShortText', 'LongText', 'Email', 'Phone'];

    var PRESETS = [
        { label: 'College / University', fieldType: 'ShortText' },
        { label: 'Course / Branch', fieldType: 'ShortText' },
        { label: 'Year of Study', fieldType: 'Dropdown', options: ['1st year', '2nd year', '3rd year', '4th year', 'Graduated'] },
        { label: 'Company', fieldType: 'ShortText' },
        { label: 'Designation', fieldType: 'ShortText' },
        { label: 'Age', fieldType: 'Number', minValue: 1, maxValue: 120 },
        { label: 'Gender', fieldType: 'Radio', options: ['Male', 'Female', 'Other', 'Prefer not to say'] },
        { label: 'Address', fieldType: 'LongText' }
    ];

    function typeLabel(value) {
        var t = TYPES.filter(function (x) { return x.value === value; })[0];
        return t ? t.label : value;
    }

    var menu = '<li><h6 class="dropdown-header">Common questions</h6></li>' +
        PRESETS.map(function (p, i) { return '<li><button type="button" class="dropdown-item" data-preset="' + i + '">' + esc(p.label) + '</button></li>'; }).join('') +
        '<li><hr class="dropdown-divider"></li><li><h6 class="dropdown-header">Custom field</h6></li>' +
        TYPES.map(function (t) { return '<li><button type="button" class="dropdown-item" data-new-type="' + t.value + '">' + esc(t.label) + '</button></li>'; }).join('');
    $('#add-field-menu').html(menu);

    function newField(source) {
        var isChoice = CHOICE_TYPES.indexOf(source.fieldType) !== -1;
        return {
            formFieldId: 0,
            systemKey: null,
            label: source.label || 'New question',
            fieldType: source.fieldType,
            isRequired: false,
            placeholder: '',
            options: source.options ? source.options.slice() : (isChoice ? ['Option 1', 'Option 2'] : []),
            minLength: null, maxLength: null,
            minValue: source.minValue === undefined ? null : source.minValue,
            maxValue: source.maxValue === undefined ? null : source.maxValue
        };
    }

    $('#add-field-menu').on('click', '[data-preset]', function () {
        addField(newField(PRESETS[Number($(this).data('preset'))]));
    });
    $('#add-field-menu').on('click', '[data-new-type]', function () {
        addField(newField({ fieldType: $(this).data('new-type') }));
    });

    function addField(field) {
        if (fields.length >= 30) { EP.toast('A form can have at most 30 fields.', 'error'); return; }
        fields.push(field);
        changed(true);
        $('#fields-list .builder-field').last()[0].scrollIntoView({ behavior: 'smooth', block: 'center' });
    }

    EP.api('GET', '/api/events/' + eventId + '/form-fields')
        .done(function (data) {
            fields = data;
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

    EP.sortable('#fields-list', '.builder-field', function () { return fields; }, function () { changed(true); });

    function render() {
        $('#fields-list').html(fields.map(fieldCard).join(''));
        renderPreview();
    }

    function renderPreview() {
        $('#form-preview').html(EPLanding.renderFields(fields));
    }

    var previewTimer = null;
    function changed(rerenderList) {
        dirty = true;
        if (rerenderList) { render(); return; }
        clearTimeout(previewTimer);
        previewTimer = setTimeout(renderPreview, 250);
    }

    function fieldCard(f, i) {
        var isSystem = !!f.systemKey;
        var requiredLocked = f.systemKey === 'FullName' || f.systemKey === 'Email';
        var isChoice = CHOICE_TYPES.indexOf(f.fieldType) !== -1;
        var isText = TEXT_TYPES.indexOf(f.fieldType) !== -1;
        var last = fields.length - 1;

        var typeSelect = isSystem
            ? '<span class="badge text-bg-light border"><i class="bi bi-lock"></i> ' + esc(typeLabel(f.fieldType)) + '</span>'
            : '<select class="form-select form-select-sm" data-prop="fieldType" aria-label="Field type">' +
              TYPES.map(function (t) { return '<option value="' + t.value + '"' + (t.value === f.fieldType ? ' selected' : '') + '>' + esc(t.label) + '</option>'; }).join('') +
              '</select>';

        var html = '<div class="builder-field card border-0 shadow-sm mb-3" data-index="' + i + '"><div class="card-body">' +
            '<div class="row g-2 align-items-center">' +
            '<div class="col-md-6 d-flex align-items-center gap-2"><span class="drag-handle" title="Drag to reorder" aria-hidden="true"><i class="bi bi-grip-vertical"></i></span><input class="form-control fw-semibold" data-prop="label" value="' + esc(f.label) + '" maxlength="150"' + (isSystem ? ' disabled' : '') + ' aria-label="Question"></div>' +
            '<div class="col-md-3">' + typeSelect + '</div>' +
            '<div class="col-md-3 d-flex justify-content-md-end gap-1">' +
            '<button type="button" class="btn btn-sm btn-outline-secondary" data-action="up"' + (i === 0 ? ' disabled' : '') + ' aria-label="Move up"><i class="bi bi-arrow-up"></i></button>' +
            '<button type="button" class="btn btn-sm btn-outline-secondary" data-action="down"' + (i === last ? ' disabled' : '') + ' aria-label="Move down"><i class="bi bi-arrow-down"></i></button>' +
            (isSystem ? '' : '<button type="button" class="btn btn-sm btn-outline-danger" data-action="remove" aria-label="Remove field"><i class="bi bi-trash"></i></button>') +
            '</div></div>' +

            '<div class="row g-2 mt-1 align-items-center">' +
            '<div class="col-md-8"><input class="form-control form-control-sm" data-prop="placeholder" value="' + esc(f.placeholder || '') + '" maxlength="200" placeholder="Placeholder / hint (optional)"></div>' +
            '<div class="col-md-4"><div class="form-check form-switch">' +
            '<input class="form-check-input" type="checkbox" role="switch" id="req-' + i + '" data-prop="isRequired"' + (f.isRequired ? ' checked' : '') + (requiredLocked ? ' disabled' : '') + '>' +
            '<label class="form-check-label small" for="req-' + i + '">Required</label></div></div>' +
            '</div>';

        if (isChoice) {
            html += '<div class="mt-2"><label class="form-label small mb-1">Options (one per line)</label>' +
                '<textarea class="form-control form-control-sm" rows="3" data-prop="options">' + esc((f.options || []).join('\n')) + '</textarea></div>';
        }

        if (isText && !isSystem) {
            html += '<div class="row g-2 mt-1"><div class="col-6"><input type="number" min="0" class="form-control form-control-sm" data-prop="minLength" value="' + esc(f.minLength === null ? '' : f.minLength) + '" placeholder="Min length"></div>' +
                '<div class="col-6"><input type="number" min="1" class="form-control form-control-sm" data-prop="maxLength" value="' + esc(f.maxLength === null ? '' : f.maxLength) + '" placeholder="Max length"></div></div>';
        }

        if (f.fieldType === 'Number') {
            html += '<div class="row g-2 mt-1"><div class="col-6"><input type="number" step="any" class="form-control form-control-sm" data-prop="minValue" value="' + esc(f.minValue === null ? '' : f.minValue) + '" placeholder="Min value"></div>' +
                '<div class="col-6"><input type="number" step="any" class="form-control form-control-sm" data-prop="maxValue" value="' + esc(f.maxValue === null ? '' : f.maxValue) + '" placeholder="Max value"></div></div>';
        }

        return html + '</div></div>';
    }

    function fieldOf(el) {
        return fields[Number($(el).closest('.builder-field').data('index'))];
    }

    function numberOrNull(value) {
        return value === '' || value === null || isNaN(Number(value)) ? null : Number(value);
    }

    $('#fields-list').on('input change', '[data-prop]', function (e) {
        var f = fieldOf(this);
        var prop = $(this).data('prop');

        switch (prop) {
            case 'isRequired':
                f.isRequired = this.checked;
                break;
            case 'options':
                f.options = this.value.split('\n').map(function (o) { return o.trim(); }).filter(Boolean);
                break;
            case 'minLength': case 'maxLength': case 'minValue': case 'maxValue':
                f[prop] = numberOrNull(this.value);
                break;
            case 'fieldType':
                if (e.type !== 'change') return;
                f.fieldType = this.value;
                if (CHOICE_TYPES.indexOf(f.fieldType) !== -1 && !f.options.length) f.options = ['Option 1', 'Option 2'];
                changed(true);
                return;
            default:
                f[prop] = this.value;
        }
        changed(false);
    });

    $('#fields-list').on('click', '[data-action]', function () {
        var index = Number($(this).closest('.builder-field').data('index'));
        switch ($(this).data('action')) {
            case 'up': EP.moveItem(fields, index, -1); break;
            case 'down': EP.moveItem(fields, index, 1); break;
            case 'remove':
                if (!window.confirm('Remove "' + fields[index].label + '"? Answers already received stay in the export.')) return;
                fields.splice(index, 1);
                break;
        }
        changed(true);
    });

    $('#btn-test-validation').on('click', function () {
        var result = EPLanding.validateForm($('#form-preview'), fields, false);
        if (result.valid) EP.toast('All fields are valid.', 'info');
    });

    function validateLocally() {
        for (var i = 0; i < fields.length; i++) {
            var f = fields[i];
            if (!$.trim(f.label)) return 'Field ' + (i + 1) + ' needs a question.';
            if (CHOICE_TYPES.indexOf(f.fieldType) !== -1) {
                if (!f.options.length) return '"' + f.label + '" needs at least one option.';
                if (f.options.some(function (o) { return o.indexOf(';') !== -1; })) return 'Options of "' + f.label + '" cannot contain ";".';
            }
            if (f.minLength !== null && f.maxLength !== null && f.minLength > f.maxLength) return '"' + f.label + '": min length is greater than max length.';
            if (f.minValue !== null && f.maxValue !== null && f.minValue > f.maxValue) return '"' + f.label + '": min value is greater than max value.';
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
        return EP.api('PUT', '/api/events/' + eventId + '/form-fields', fields)
            .done(function (saved) {
                fields = saved;
                dirty = false;
                render();
                EP.toast('Registration form saved.');
            })
            .fail(function (xhr) { EP.toast(EP.errorMessage(xhr), 'error'); })
            .always(function () { EP.setBusy($button, false); });
    }

    $('#btn-save').on('click', function () { save($(this)); });
    $('#btn-save-next').on('click', function () {
        save($(this)).done(function () { window.location.href = $root.data('next-url'); });
    });
});
