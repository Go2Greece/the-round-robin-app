/* The settings page: a live preview of the thresholds, Restore defaults, and a warning before
   leaving unsaved work. The preview is drawn from the boxes rather than from what is stored, so
   the effect of a change is visible before it is committed. */
(function () {
    'use strict';

    var form = document.getElementById('settings-form');
    if (!form) return;

    var DEFAULTS = { pageSize: 20, critical: 10, warning: 50 };

    var pageSize = document.getElementById('pageSize');
    var critical = document.getElementById('critical');
    var warning = document.getElementById('warning');
    var bands = document.getElementById('bands');
    var bandError = document.getElementById('band-error');
    var restore = document.getElementById('restore');
    var restoreNote = document.getElementById('restore-note');

    var dirty = false;
    var saving = false;

    function whole(input) {
        var n = parseInt(input.value, 10);
        return isNaN(n) ? null : n;
    }

    /* ---- the preview ---------------------------------------------------------------- */

    function paint() {
        var c = whole(critical);
        var w = whole(warning);

        var problem = null;
        if (c === null || w === null) problem = 'Both thresholds need a whole number.';
        else if (c < 1) problem = 'The critical threshold is at least 1.';
        else if (w <= c) problem = 'The warning threshold has to be above the critical threshold.';

        bandError.textContent = problem || '';
        bandError.hidden = !problem;
        bands.classList.toggle('off', !!problem);
        if (problem) return;

        set('critical', c - 1 < 0 ? 0 : c - 1, 'Running low: fewer than ' + c + ' lessons queued');
        set('warning', c, 'Getting thin: fewer than ' + w + ' lessons queued');
        set('healthy', w, 'A comfortable amount of content queued');
    }

    function set(band, value, note) {
        bands.querySelector('[data-band="' + band + '"]').textContent = String(value);
        bands.querySelector('[data-note="' + band + '"]').textContent = note;
    }

    [critical, warning, pageSize].forEach(function (input) {
        input.addEventListener('input', function () { dirty = true; paint(); });
    });

    paint();

    /* ---- restore defaults ----------------------------------------------------------
       Fills the form only. Nothing is stored until Save, which is why the note says so. */

    restore.addEventListener('click', function () {
        pageSize.value = DEFAULTS.pageSize;
        critical.value = DEFAULTS.critical;
        warning.value = DEFAULTS.warning;
        dirty = true;
        restoreNote.hidden = false;
        paint();
    });

    /* ---- unsaved work --------------------------------------------------------------- */

    form.addEventListener('submit', function () { saving = true; });

    window.addEventListener('beforeunload', function (e) {
        if (!dirty || saving) return;
        e.preventDefault();
        e.returnValue = '';
    });
})();
