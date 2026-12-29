/* The Round Robin: content source.
   On start the app asks the API for its content. If the API answers, the bundled sample data is replaced
   with what came back (shaped the same way, so the screens and templates do not change).
   If it does not answer, the app carries on with the bundled sample data. */
(function () {
  'use strict';
  var RR = window.RR;

  /* 10.0.2.2 is the Android emulator's route to the PC it runs on, where the API listens on port 5080.
     For a real phone or for Cloudflare, this one address is what changes. */
  RR.config = {
    apiBase: 'https://rr-api.graham-mattingley.workers.dev',
    // Eight seconds was fine against an API already running on a PC. The deployed API runs in
    // a container that sleeps, and waking one takes longer than that, so the first open of the
    // day timed out and the app fell back to its bundled sample - looking exactly like a broken
    // app rather than a cold one. Twenty-five is long enough to wake it and still short enough
    // that a genuinely unreachable API does not hang the start.
    timeoutMs: 25000,

    // Where a lesson's own page lives on the website. Only the base is configured: the rest of
    // the address is the lesson's slug, so there is no second copy of it anywhere to disagree.
    webBase: 'https://rr-web.graham-mattingley.workers.dev'
  };

  RR.source = { kind: 'sample', note: 'Checking the API\u2026' };

  var DAYS = ['Sunday', 'Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday'];
  var MONTHS = ['January', 'February', 'March', 'April', 'May', 'June', 'July', 'August', 'September', 'October', 'November', 'December'];
  function two(n) { return (n < 10 ? '0' : '') + n; }
  function sameDay(a, b) { return a.getUTCFullYear() === b.getUTCFullYear() && a.getUTCMonth() === b.getUTCMonth() && a.getUTCDate() === b.getUTCDate(); }
  function shortDate(d) { return DAYS[d.getUTCDay()].slice(0, 3) + ' ' + d.getUTCDate() + ' ' + MONTHS[d.getUTCMonth()].slice(0, 3) + ' ' + d.getUTCFullYear(); }
  function longDay(d) { return DAYS[d.getUTCDay()] + ', ' + d.getUTCDate() + ' ' + MONTHS[d.getUTCMonth()]; }
  function alertDay(d, now) { return sameDay(d, now) ? 'Today, ' + DAYS[d.getUTCDay()] + ' ' + d.getUTCDate() + ' ' + MONTHS[d.getUTCMonth()] : longDay(d); }

  function get(path) {
    var ctrl = typeof AbortController === 'function' ? new AbortController() : null;
    var timer = setTimeout(function () { if (ctrl) ctrl.abort(); }, RR.config.timeoutMs);
    return fetch(RR.config.apiBase + path, ctrl ? { signal: ctrl.signal } : {}).then(function (r) {
      clearTimeout(timer);
      if (!r.ok) throw new Error(path + ' returned ' + r.status);
      return r.json();
    }, function (e) {
      clearTimeout(timer);
      throw new Error(e && e.name === 'AbortError' ? 'no answer from ' + RR.config.apiBase + ' within ' + (RR.config.timeoutMs / 1000) + ' seconds' : 'could not reach ' + RR.config.apiBase);
    });
  }

  /* A lesson arrives with the template that draws it, so the renderer is installed here, from the
     same response, moments before the view mounts it.

     The first attempt had the app download every template at start-up and keep them in
     localStorage. That is the right shape for five templates and quite wrong for fifty: half a
     megabyte and fifty requests on a cold start, to serve a reader who opens one lesson a day and
     needs exactly one of them. A lesson cannot be drawn without its template and a template is
     useless without a lesson, so they travel together and nothing is cached that is not used. */
  function installTemplate(t) {
    if (!t || !t.name || !t.renderer) return false;
    try {
      if (t.css) {
        var id = 'rr-tpl-' + t.name;
        var style = document.getElementById(id);
        if (!style) { style = document.createElement('style'); style.id = id; document.head.appendChild(style); }
        style.textContent = t.css;
      }
      var script = document.createElement('script');
      script.textContent = t.renderer;
      document.head.appendChild(script);
      return !!RR.templates[t.name];
    } catch (e) {
      // A template that will not run must not take the app down. The lesson shows its text instead.
      return false;
    }
  }

  function insightDoc(x) {
    return {
      _id: x.slug, vendorId: x.vendor, vendor: x.vendorLabel || x.vendor, product: x.product,
      date: shortDate(new Date(x.publishDate)), durationLabel: x.durationLabel || (x.durationSeconds + ' sec'),
      title: x.title, template: x.template, content: x.content, body: x.body || [], further: x.further || null,

      // The lesson's own page on the website, and the slug that addresses it. views.js draws
      // that link only when BOTH are present, and this rebuild kept neither: the slug went in
      // as _id and nowhere else, and publishToWeb was simply absent. So ticking the box in the
      // Admin stored the flag, the API sent it, and the app silently dropped it - the second
      // field lost to this list after narration, and the same fault exactly.
      slug: x.slug, publishToWeb: x.publishToWeb === true,

      // The recording, and the pairs that tie it to the diagram. This list is what the app
      // keeps of a lesson, so a field left out of it does not exist as far as the app is
      // concerned - however faithfully the API sends it. narration was missing, so a lesson
      // with a voice arrived complete and was rebuilt without one: the player was handed null,
      // never made an audio element, and never asked for the file. Nothing failed and nothing
      // was logged. It was silent in both senses.
      narration: x.narration || null
    };
  }

  function apply(vendors, heads, alerts, alertDocs) {
    var now = new Date(), s = RR.state;

    RR.data.account.vendorCatalogue = vendors.map(function (v) { return { id: v.slug, name: v.name, label: v.label || v.name }; });

    /* Only the headings are fetched now. Each entry names its lesson, and the lesson itself is
       fetched when it is opened. */
    var insights = {};

    /* The newest insight for each vendor is its Today insight; everything older is History. */
    var today = {}, library = [];
    vendors.forEach(function (v) { today[v.slug] = { empty: true }; });
    heads.forEach(function (h) {
      var d = new Date(h.publishDate);
      var isToday = !!(today[h.vendor] && today[h.vendor].empty);
      var meta = {
        vendor: h.vendorLabel || h.vendor, product: h.product, date: shortDate(d),
        durationLabel: h.durationLabel || (h.durationSeconds + ' sec'), title: h.title
      };
      if (isToday) { meta.insightId = h.slug; today[h.vendor] = meta; }
      library.push({
        _id: h.slug, day: longDay(d), vendorId: h.vendor, vendor: meta.vendor, product: h.product,
        title: h.title, durationLabel: meta.durationLabel,
        insightId: h.slug, today: isToday
      });
    });

    var details = {};
    alertDocs.forEach(function (a) { if (a) details[a.slug] = a.detail; });
    var alertList = alerts.map(function (a) {
      var d = new Date(a.publishedAt);
      var out = { _id: a.slug, category: a.type, organisation: a.organisation, title: a.title, summary: a.summary,
        day: alertDay(d, now), time: two(d.getUTCHours()) + ':' + two(d.getUTCMinutes()) };
      if (a.severity) out.severity = a.severity;
      if (details[a.slug]) out.detail = details[a.slug];
      return out;
    });

    RR.data.insights = insights;
    RR.data.today = today;
    RR.data.library = library;
    RR.data.alerts = alertList;

    /* Saved and read marks in the sample build pointed at sample items; start clean against real content. */
    s.saved = {};
    s.readAlerts = {};
    var ids = RR.data.account.vendorCatalogue.map(function (v) { return v.id; });
    s.vendors = s.vendors.filter(function (id) { return ids.indexOf(id) >= 0; });

    RR.source = { kind: 'live', note: heads.length + ' insights and ' + alertList.length + ' alerts from ' + RR.config.apiBase };
  }

  /* One request per lesson, at most once, started the first time a view asks for one it has not
     got. The view draws its heading straight away and the animation when this lands. */
  var pending = {}, failed = {};

  RR.remote = {
    /* What a view calls. Returns the lesson if it is already here, null while it is coming, and
       null with a reason once it has failed. */
    lesson: function (slug) {
      if (!slug) return null;
      if (RR.data.insights[slug]) return RR.data.insights[slug];
      if (RR.source.kind !== 'live' || typeof fetch !== 'function') return null;
      if (pending[slug] || failed[slug]) return null;
      pending[slug] = true;
      get('/api/insights/' + encodeURIComponent(slug)).then(function (x) {
        delete pending[slug];
        installTemplate(x.templateDoc);
        if (RR.templates[x.template]) RR.data.insights[slug] = insightDoc(x);
        else failed[slug] = 'This lesson needs a template this version cannot draw.';
        if (RR.redraw) RR.redraw();
      }, function (e) {
        delete pending[slug];
        failed[slug] = e && e.message ? e.message : 'The lesson could not be fetched.';
        if (RR.redraw) RR.redraw();
      });
      return null;
    },

    /* Why a lesson is not on screen: 'loading', a message, or null when it is simply not wanted. */
    lessonState: function (slug) {
      if (!slug || RR.data.insights[slug]) return null;
      if (pending[slug]) return 'loading';
      return failed[slug] || (RR.source.kind === 'live' ? 'loading' : null);
    },

    load: function () {
      if (typeof fetch !== 'function') { RR.source.note = 'This browser cannot call the API.'; return Promise.reject(new Error('no fetch')); }
      var vendors, heads, alerts;
      // Headings, vendors and alerts only. A lesson's animation and teaching text, and the
      // template that draws it, are fetched when that lesson is opened and not before.
      return Promise.all([get('/api/vendors'), get('/api/insights?limit=200'), get('/api/alerts')]).then(function (r) {
        vendors = r[0]; heads = r[1]; alerts = r[2];
        if (!vendors.length) throw new Error('the API answered but has no vendors');
        return Promise.all(alerts.filter(function (a) { return a.hasDetail; }).map(function (a) {
          return get('/api/alerts/' + encodeURIComponent(a.slug)).catch(function () { return null; });
        }));
      }).then(function (alertDocs) {
        pending = {}; failed = {};
        apply(vendors, heads, alerts, alertDocs);
      }).catch(function (e) {
        RR.source = { kind: 'sample', note: 'Bundled sample data: ' + (e && e.message ? e.message : 'the API was not reached') + '.' };
        throw e;
      });
    }
  };
})();
