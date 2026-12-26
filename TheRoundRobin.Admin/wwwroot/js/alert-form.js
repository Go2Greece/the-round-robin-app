/* The alert editor: vendor targeting, repeating detail rows, the preview, and the confirmation
   before anything reaches subscribers. Everything is built with textContent, never innerHTML with
   values from the form, so a title with angle brackets stays text. */
(function () {
    'use strict';

    var form = document.getElementById('alert-form');
    if (!form) return;

    var all = document.getElementById('AllVendors');
    var grid = document.getElementById('vendor-grid');
    var boxes = function () { return Array.prototype.slice.call(grid.querySelectorAll('.vendor-box')); };
    var line = document.getElementById('audience-line');
    var type = document.getElementById('Type');
    var sevField = document.getElementById('severity-field');
    var sevSelect = sevField.querySelector('select');
    var sevWarning = document.getElementById('sev-warning');
    var action = document.getElementById('Action');

    /* ---- target audience ---------------------------------------------------------- */

    function names() {
        return boxes().filter(function (b) { return b.checked; })
                      .map(function (b) { return b.parentNode.querySelector('span').textContent; });
    }

    function describeAudience() {
        if (all.checked) return 'Every subscriber, whatever vendors they follow.';
        var picked = names();
        if (!picked.length) return 'No audience yet: tick All vendors, or choose at least one vendor.';
        if (picked.length === 1) return 'Subscribers who follow ' + picked[0] + '.';
        return 'Subscribers who follow ' + picked.slice(0, -1).join(', ') + ' or ' + picked[picked.length - 1] +
               '. Anyone following more than one of those still receives it once.';
    }

    function syncAudience() {
        boxes().forEach(function (b) {
            b.disabled = all.checked;
            if (all.checked) b.checked = false;
        });
        grid.classList.toggle('off', all.checked);
        line.textContent = describeAudience();
    }

    all.addEventListener('change', syncAudience);
    grid.addEventListener('change', syncAudience);

    /* ---- type and severity -------------------------------------------------------- */

    function syncType() {
        var security = type.value === 'Security';
        sevField.hidden = !security;
        var plain = sevSelect.value === 'Low' || sevSelect.value === 'Informational';
        sevWarning.hidden = !(security && plain);
    }

    type.addEventListener('change', syncType);
    sevSelect.addEventListener('change', syncType);

    /* ---- repeating rows ----------------------------------------------------------- */

    function renumber(host, field) {
        Array.prototype.slice.call(host.children).forEach(function (row, i) {
            row.querySelectorAll('[name]').forEach(function (input) {
                input.name = input.name.replace(/^(Facts|Sections)\[\d+\]/, field + '[' + i + ']');
            });
        });
    }

    function wireDrop(host, field) {
        host.addEventListener('click', function (e) {
            if (!e.target.classList.contains('drop')) return;
            if (host.children.length > 1) e.target.closest('.repeat').remove();
            else host.querySelectorAll('input[type=text], input:not([type]), textarea').forEach(function (i) { i.value = ''; });
            renumber(host, field);
        });
    }

    var facts = document.getElementById('facts');
    var sections = document.getElementById('sections');
    wireDrop(facts, 'Facts');
    wireDrop(sections, 'Sections');

    document.getElementById('add-fact').addEventListener('click', function () {
        var row = facts.children[0].cloneNode(true);
        row.querySelectorAll('input').forEach(function (i) {
            if (i.type === 'checkbox') i.checked = false; else i.value = '';
        });
        facts.appendChild(row);
        renumber(facts, 'Facts');
    });

    document.getElementById('add-section').addEventListener('click', function () {
        var row = sections.children[0].cloneNode(true);
        row.querySelectorAll('input, textarea').forEach(function (i) { i.value = ''; });
        sections.appendChild(row);
        renumber(sections, 'Sections');
    });

    /* ---- preview ------------------------------------------------------------------ */

    var previewDialog = document.getElementById('preview-dialog');
    var previewBody = document.getElementById('preview-body');

    function el(tag, cls, text) {
        var n = document.createElement(tag);
        if (cls) n.className = cls;
        if (text !== undefined && text !== null) n.textContent = text;
        return n;
    }

    function val(name) {
        var n = form.querySelector('[name="' + name + '"]');
        return n ? n.value.trim() : '';
    }

    function buildPreview() {
        previewBody.textContent = '';

        var security = type.value === 'Security';

        var meta = el('div', 'p-meta');
        meta.appendChild(el('span', 'p-cat ' + (security ? 'sec' : 'news'), security ? 'SECURITY' : 'NEWS'));
        meta.appendChild(el('span', 'p-dot', '·'));
        meta.appendChild(el('span', 'p-org', val('Organisation') || '[organisation]'));
        if (security && sevSelect.value) {
            meta.appendChild(el('span', 'sev sev-' + sevSelect.value.toLowerCase(), sevSelect.value.toUpperCase()));
        }
        previewBody.appendChild(meta);

        previewBody.appendChild(el('h3', 'p-title', val('Title') || '[title]'));

        var published = val('DetailPublished');
        if (!published) {
            var raw = val('PublishedAt');
            published = raw ? raw.replace('T', ', ') + ' UTC' : 'Not dated yet';
        }
        previewBody.appendChild(el('div', 'p-date', published));

        if (security && sevSelect.value) {
            var sevRow = el('div', 'p-fact');
            sevRow.appendChild(el('div', 'p-l', 'Severity'));
            var sevVal = el('div', 'p-v');
            sevVal.appendChild(el('span', 'sev sev-' + sevSelect.value.toLowerCase(), sevSelect.value.toUpperCase()));
            sevRow.appendChild(sevVal);
            previewBody.appendChild(sevRow);
        }

        facts.querySelectorAll('.repeat').forEach(function (row) {
            var label = row.querySelector('[name$=".Label"]').value.trim();
            var value = row.querySelector('[name$=".Value"]').value.trim();
            if (!label && !value) return;
            var mono = row.querySelector('[type=checkbox]').checked;
            var f = el('div', 'p-fact');
            f.appendChild(el('div', 'p-l', label));
            f.appendChild(el('div', 'p-v' + (mono ? ' mono' : ''), value));
            previewBody.appendChild(f);
        });

        var body = el('div', 'p-body');
        var wrote = false;
        sections.querySelectorAll('.repeat').forEach(function (row) {
            var title = row.querySelector('[name$=".Title"]').value.trim();
            if (!title) return;
            wrote = true;
            body.appendChild(el('h4', null, title));

            var steps = row.querySelector('[name$=".StepsText"]').value
                .split('\n').map(function (s) { return s.trim(); }).filter(Boolean);

            if (steps.length) {
                var ol = el('ol');
                steps.forEach(function (s) { ol.appendChild(el('li', null, s)); });
                body.appendChild(ol);
            } else {
                body.appendChild(el('p', null, row.querySelector('[name$=".Text"]').value.trim()));
            }
        });

        if (!wrote) {
            body.appendChild(el('h4', null, 'Summary'));
            body.appendChild(el('p', null, val('Summary') || '[summary]'));
        }

        var sources = val('SourcesText').split('\n').map(function (s) { return s.trim(); }).filter(Boolean);
        if (sources.length) {
            body.appendChild(el('h4', null, 'Authoritative sources'));
            sources.forEach(function (s) { body.appendChild(el('div', 'p-src', s)); });
        }
        previewBody.appendChild(body);

        previewBody.appendChild(el('p', 'p-aud', describeAudience()));
    }

    document.getElementById('preview-btn').addEventListener('click', function () {
        buildPreview();
        previewDialog.showModal();
    });
    document.getElementById('preview-close').addEventListener('click', function () { previewDialog.close(); });

    /* ---- confirmation before publishing or withdrawing ----------------------------- */

    var confirmDialog = document.getElementById('confirm-dialog');
    var confirmTitle = document.getElementById('confirm-title');
    var confirmBody = document.getElementById('confirm-body');
    var pending = null;
    var saving = false;

    function needsConfirming(what) { return what === 'publish' || what === 'withdraw'; }

    function describeConfirmation(what) {
        if (what === 'withdraw') {
            return 'It will stop appearing for subscribers straight away. Anyone who already read it keeps it in their history.';
        }
        var push = document.getElementById('SendPush').checked;
        return 'Audience: ' + describeAudience() + ' ' +
               (push
                 ? 'A push notification is requested, but nothing is delivered yet: there is no device registry.'
                 : 'No push notification will be requested.');
    }

    form.querySelectorAll('button[type=submit][data-action]').forEach(function (button) {
        button.addEventListener('click', function (e) {
            var what = button.dataset.action;
            action.value = what;

            if (!needsConfirming(what)) { saving = true; return; }

            e.preventDefault();
            pending = what;
            confirmTitle.textContent = what === 'withdraw'
                ? 'Withdraw this alert?'
                : 'Publish this alert now?';
            confirmBody.textContent = describeConfirmation(what);
            confirmDialog.showModal();
        });
    });

    document.getElementById('confirm-no').addEventListener('click', function () {
        pending = null;
        confirmDialog.close();
    });

    document.getElementById('confirm-yes').addEventListener('click', function () {
        if (!pending) return;
        action.value = pending;
        saving = true;
        confirmDialog.close();
        form.submit();
    });

    /* ---- unsaved changes ----------------------------------------------------------- */

    function snapshot() {
        return Array.prototype.slice.call(form.querySelectorAll('input, textarea, select'))
            .map(function (f) { return f.type === 'checkbox' ? (f.checked ? '1' : '0') : f.value; })
            .join('\u0000');
    }

    var start = snapshot();

    form.addEventListener('submit', function () { saving = true; });

    window.addEventListener('beforeunload', function (e) {
        if (saving || snapshot() === start) return;
        e.preventDefault();
        e.returnValue = '';
    });

    document.getElementById('cancel').addEventListener('click', function (e) {
        if (snapshot() !== start && !window.confirm('Leave without saving? Your changes will be lost.')) {
            e.preventDefault();
            return;
        }
        saving = true;
    });

    /* ---- first paint ---------------------------------------------------------------- */

    try {
        document.getElementById('local-tz').textContent =
            Intl.DateTimeFormat().resolvedOptions().timeZone || 'unknown';
    } catch (err) { /* older engines: leave the dash */ }

    syncAudience();
    syncType();
})();
