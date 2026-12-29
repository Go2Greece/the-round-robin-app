// The lesson editor: tabs, the slug, the paragraph list, the JSON tools and the live preview.
// Plain script, no framework, to match the rest of the site.
(function () {
    'use strict';

    var form = document.getElementById('lesson-form');
    if (!form) return;

    // ---------------------------------------------------------------- tabs

    var tabButtons = Array.prototype.slice.call(document.querySelectorAll('.tabbtn'));
    var panes = Array.prototype.slice.call(document.querySelectorAll('.tabpane'));
    var currentTab = document.getElementById('current-tab');

    function openTab(id) {
        tabButtons.forEach(function (b) {
            var on = b.getAttribute('data-tab') === id;
            b.classList.toggle('on', on);
            b.setAttribute('aria-selected', on ? 'true' : 'false');
        });
        panes.forEach(function (p) {
            p.hidden = p.getAttribute('data-pane') !== id;
        });
        if (currentTab) currentTab.value = id;
        if (id === 'preview') refreshPreview();
    }

    tabButtons.forEach(function (b) {
        b.addEventListener('click', function () { openTab(b.getAttribute('data-tab')); });
    });
    openTab(currentTab ? currentTab.value : 'general');

    // ------------------------------------------------------- slug and label

    var title = document.getElementById('title-input');
    var slug = document.getElementById('slug-input');
    var vendor = document.querySelector('select[name="Vendor"]');

    // Only while the slug is untouched and the lesson is new: changing a published
    // lesson's slug would orphan it in the app.
    var slugIsOurs = slug && !slug.value;
    if (slug) slug.addEventListener('input', function () { slugIsOurs = false; });

    /* Vendor and title to a slug. The same two steps the API does, in the same order, so the box
       shows what will be stored: fold accents away first, then keep ASCII letters and digits.

       The folding matters. Stripping instead of folding turned "Cafe\u0301 networking" into
       "caf-networking", losing a letter that was meant to be read, and the API meanwhile kept the
       accented letter outright - so the two disagreed on any title that was not plain English. */
    function makeSlug() {
        if (!slugIsOurs || !slug || !title) return;
        var parts = [];
        if (vendor && vendor.value) parts.push(vendor.value);
        parts.push(title.value);
        var text = parts.join(' ');
        // NFD splits an accented letter into its base plus a combining mark; the mark then goes.
        if (text.normalize) text = text.normalize('NFD').replace(/[\u0300-\u036f]/g, '');
        slug.value = text.toLowerCase()
            .replace(/[^a-z0-9]+/g, '-').replace(/^-+|-+$/g, '').slice(0, 80);
    }
    if (title) title.addEventListener('input', makeSlug);
    if (vendor) vendor.addEventListener('change', makeSlug);

    /* A slug always starts with its vendor. The API enforces this on every write, so a slug typed
       by hand is tidied here to show what will actually be stored rather than letting the box and
       the database disagree. On blur, not on every keystroke: correcting someone mid-word is
       maddening. */
    function enforcePrefix() {
        if (!slug || !slug.value) return;
        var v = vendor && vendor.value ? vendor.value : '';
        var text = slug.value;
        if (text.normalize) text = text.normalize('NFD').replace(/[\u0300-\u036f]/g, '');
        text = text.toLowerCase().replace(/[^a-z0-9]+/g, '-').replace(/^-+|-+$/g, '');
        if (v && text !== v && text.indexOf(v + '-') !== 0) text = v + '-' + text;
        slug.value = text.slice(0, 80);
    }
    if (slug) slug.addEventListener('blur', enforcePrefix);
    if (vendor) vendor.addEventListener('change', function () { if (!slugIsOurs) enforcePrefix(); });

    var seconds = document.querySelector('input[name="DurationSeconds"]');
    var durationLabel = document.getElementById('duration-label');
    function showDuration() {
        if (!seconds || !durationLabel) return;
        var n = parseInt(seconds.value, 10);
        durationLabel.textContent = n > 0 ? 'Shows as "' + n + ' sec"' : '';
    }
    if (seconds) seconds.addEventListener('input', showDuration);
    showDuration();

    var templateSelect = document.getElementById('template-select');
    var templateSummary = document.getElementById('template-summary');
    function showTemplate() {
        if (!templateSelect || !templateSummary) return;
        var opt = templateSelect.selectedOptions[0];
        templateSummary.textContent = opt ? (opt.title || '') : '';
    }
    if (templateSelect) templateSelect.addEventListener('change', showTemplate);
    showTemplate();

    // ------------------------------------------------------- the paragraphs

    var list = document.getElementById('paragraphs');

    function renumber() {
        if (!list) return;
        Array.prototype.forEach.call(list.children, function (row, i) {
            var n = row.querySelector('.paras-n');
            if (n) n.textContent = String(i + 1);
        });
    }

    if (list) {
        list.addEventListener('click', function (e) {
            var row = e.target.closest('.paras-row');
            if (!row) return;

            if (e.target.hasAttribute('data-remove')) {
                if (list.children.length > 1) row.remove();
                else row.querySelector('textarea').value = '';
                renumber(); dirty = true; return;
            }

            var move = e.target.getAttribute('data-move');
            if (move === 'up' && row.previousElementSibling) {
                list.insertBefore(row, row.previousElementSibling);
                renumber(); dirty = true;
            }
            if (move === 'down' && row.nextElementSibling) {
                list.insertBefore(row.nextElementSibling, row);
                renumber(); dirty = true;
            }
        });

        var add = document.getElementById('add-paragraph');
        if (add) add.addEventListener('click', function () {
            var row = list.children[0].cloneNode(true);
            row.querySelector('textarea').value = '';
            list.appendChild(row);
            renumber();
            row.querySelector('textarea').focus();
            dirty = true;
        });
    }

    // --------------------------------------------------------- the JSON tab

    var json = document.getElementById('content-json');
    var report = document.getElementById('json-report');

    function say(kind, headline, lines) {
        if (!report) return;
        report.hidden = false;
        report.className = 'json-report ' + kind;
        report.textContent = '';
        var b = document.createElement('b');
        b.textContent = headline;
        report.appendChild(b);
        if (lines && lines.length) {
            var ul = document.createElement('ul');
            lines.forEach(function (line) {
                var li = document.createElement('li');
                li.className = 'mono';
                li.textContent = line;
                ul.appendChild(li);
            });
            report.appendChild(ul);
        }
    }

    function parsed() {
        if (!json || !json.value.trim()) return { empty: true };
        try { return { value: JSON.parse(json.value) }; }
        catch (e) { return { error: e.message }; }
    }

    var format = document.getElementById('json-format');
    if (format) format.addEventListener('click', function () {
        var p = parsed();
        if (p.empty) { say('warn', 'There is nothing to format yet.'); return; }
        if (p.error) { say('bad', 'That will not parse, so it cannot be formatted.', [p.error]); return; }
        json.value = JSON.stringify(p.value, null, 2);
        say('ok', 'Formatted.');
        dirty = true;
    });

    var copy = document.getElementById('json-copy');
    if (copy) copy.addEventListener('click', function () {
        if (!json.value) { say('warn', 'There is nothing to copy yet.'); return; }
        navigator.clipboard.writeText(json.value).then(
            function () { say('ok', 'Copied to the clipboard.'); },
            function () { json.select(); say('warn', 'Could not reach the clipboard; the JSON is selected instead.'); });
    });

    // Validation runs on the server, against the renderer's own rules, so the answer
    // here is the same answer submission would give.
    var validate = document.getElementById('json-validate');
    if (validate) validate.addEventListener('click', function () {
        var p = parsed();
        if (p.empty) { say('warn', 'There is no animation content to check.'); return; }
        if (p.error) { say('bad', 'The JSON will not parse.', [p.error]); return; }

        var template = templateSelect ? templateSelect.value : '';
        if (!template) { say('warn', 'Choose an animation template first, on the General tab.'); return; }

        say('wait', 'Checking\u2026');
        validate.disabled = true;

        fetch('/admin/lessons/validate', {
            method: 'POST',
            headers: {
                'Content-Type': 'application/json',
                'RequestVerificationToken': (form.querySelector('input[name="__RequestVerificationToken"]') || {}).value || ''
            },
            body: JSON.stringify({ template: template, content: p.value })
        })
            .then(function (r) { return r.json(); })
            .then(function (d) {
                if (d.valid) say('ok', 'This content is valid for ' + template + '.');
                else say('bad', d.problems.length + ' problem' + (d.problems.length === 1 ? '' : 's') + ' to fix:',
                    d.problems.map(function (x) { return x.path + ' \u2014 ' + x.message; }));
            })
            .catch(function (e) { say('bad', 'The check could not be run.', [String(e)]); })
            .finally(function () { validate.disabled = false; });
    });

    // ------------------------------------------------------------ the preview

    var frame = document.getElementById('preview-frame');
    var status = document.getElementById('pv-status');
    var seek = document.getElementById('pv-seek');
    var elapsed = document.getElementById('pv-elapsed');
    var total = document.getElementById('pv-total');
    var frameReady = false;
    var duration = 0;
    var scrubbing = false;

    function clock(t) {
        var m = Math.floor(t / 60), s = Math.floor(t % 60);
        return m + ':' + (s < 10 ? '0' : '') + s;
    }

    function paragraphs() {
        return Array.prototype.map.call(
            document.querySelectorAll('#paragraphs textarea'), function (t) { return t.value; })
            .filter(function (x) { return x && x.trim(); });
    }

    function refreshPreview() {
        if (!frame || !frameReady) return;

        var p = parsed();
        if (p.error) {
            if (status) status.textContent = 'The animation JSON will not parse, so there is nothing to play. ' +
                'Fix it on the Animation tab.';
            frame.contentWindow.postMessage({ rrShow: { template: '', content: null } }, '*');
            return;
        }

        var label = document.querySelector('select[name="Vendor"]');
        frame.contentWindow.postMessage({
            rrShow: {
                template: templateSelect ? templateSelect.value : '',
                content: p.empty ? null : p.value,
                body: paragraphs(),
                title: title ? title.value : '',
                further: {
                    label: (document.querySelector('input[name="FurtherLabel"]') || {}).value || '',
                    url: (document.querySelector('input[name="FurtherUrl"]') || {}).value || ''
                },
                meta: {
                    vendor: label && label.selectedOptions[0] ? label.selectedOptions[0].textContent.trim() : '',
                    product: (document.querySelector('input[name="Product"]') || {}).value || '',
                    duration: seconds && seconds.value ? seconds.value + ' sec' : ''
                }
            }
        }, '*');
    }

    window.addEventListener('message', function (e) {
        var m = e.data;
        if (!m || !m.rrPreview) return;

        if (m.rrPreview === 'loaded') { frameReady = true; refreshPreview(); }

        if (m.rrPreview === 'ready') {
            duration = m.duration || 0;
            if (total) total.textContent = clock(duration);
            if (seek) seek.max = String(duration);
            if (status) status.textContent = 'Playing the app\u2019s own renderer. Unsaved changes are included.';
        }

        if (m.rrPreview === 'idle' && status) status.textContent = '';

        if (m.rrPreview === 'error' && status) {
            status.textContent = 'The renderer could not draw this: ' + (m.message || 'unknown fault') +
                '. Run Validate on the Animation tab.';
        }

        if (m.rrPreview === 'time' && !scrubbing) {
            if (seek) seek.value = String(m.t);
            if (elapsed) elapsed.textContent = clock(m.t);
        }
    });

    function command(name, extra) {
        if (frame && frame.contentWindow)
            frame.contentWindow.postMessage(Object.assign({ rrCommand: name }, extra || {}), '*');
    }

    var play = document.getElementById('pv-play');
    var pause = document.getElementById('pv-pause');
    var restart = document.getElementById('pv-restart');
    var reload = document.getElementById('preview-refresh');
    if (play) play.addEventListener('click', function () { command('play'); });
    if (pause) pause.addEventListener('click', function () { command('pause'); });
    if (restart) restart.addEventListener('click', function () { command('restart'); });
    if (reload) reload.addEventListener('click', refreshPreview);

    if (seek) {
        seek.addEventListener('pointerdown', function () { scrubbing = true; });
        seek.addEventListener('pointerup', function () { scrubbing = false; });
        seek.addEventListener('input', function () {
            if (elapsed) elapsed.textContent = clock(parseFloat(seek.value));
            command('seek', { to: parseFloat(seek.value) });
        });
    }

    // -------------------------------------------------- unsaved-work warning

    var dirty = false;
    form.addEventListener('input', function () { dirty = true; });
    form.addEventListener('submit', function () { dirty = false; });

    // A workflow button saves nothing, so warn before leaving with unsaved edits.
    document.querySelectorAll('.workflow button[type="submit"]').forEach(function (b) {
        b.addEventListener('click', function (e) {
            var ask = b.getAttribute('data-confirm');
            var move = b.getAttribute('data-move');

            if (move === 'request-changes') {
                var what = window.prompt('What needs changing? The generator reads this, so be specific.');
                if (!what || !what.trim()) { e.preventDefault(); return; }
                var hidden = document.getElementById('revision-value');
                if (hidden) hidden.value = what.trim();
            }

            if (move === 'schedule') {
                var when = document.getElementById('publish-date');
                if (!when || !when.value) {
                    window.alert('Set a publication date on the Publishing tab before scheduling.');
                    openTab('publishing');
                    e.preventDefault();
                    return;
                }
                var value = document.getElementById('schedule-date-value');
                if (value) value.value = when.value;
            }

            if (dirty && !window.confirm('This lesson has unsaved changes, which this action will not save. Continue anyway?')) {
                e.preventDefault(); return;
            }
            if (ask && !window.confirm(ask)) { e.preventDefault(); return; }
            dirty = false;
        });
    });

    window.addEventListener('beforeunload', function (e) {
        if (!dirty) return;
        e.preventDefault();
        e.returnValue = '';
    });
})();

/* ---------------------------------------------------------------------------
   Narration anchors.

   A row is a pair of numbers, posted as two same-named lists that the form
   binder pairs by position. Adding and removing rows is done here rather than
   with a round trip, so typing a set of times is one continuous job.
   --------------------------------------------------------------------------- */
(function () {
  'use strict';
  var table = document.getElementById('anchor-table');
  var add = document.getElementById('anchor-add');
  if (!table || !add) return;
  var body = table.tBodies[0];

  function row(audio, animation) {
    var tr = document.createElement('tr');
    tr.innerHTML =
      '<td><input name="AnchorAudio" type="number" step="0.01" min="0" value="' + audio + '" /></td>' +
      '<td><input name="AnchorAnimation" type="number" step="0.01" min="0" value="' + animation + '" /></td>' +
      '<td class="shrink"><button type="button" class="btn btn-small btn-quiet anchor-remove">Remove</button></td>';
    return tr;
  }

  add.addEventListener('click', function () {
    body.appendChild(row(0, 0));
    body.lastElementChild.querySelector('input').focus();
  });

  // The last row is emptied rather than removed, so the table never collapses to
  // nothing and leave the administrator with no way to start again.
  body.addEventListener('click', function (e) {
    var b = e.target.closest('.anchor-remove');
    if (!b) return;
    var tr = b.closest('tr');
    if (body.rows.length > 1) tr.remove();
    else tr.querySelectorAll('input').forEach(function (i) { i.value = 0; });
  });
})();
