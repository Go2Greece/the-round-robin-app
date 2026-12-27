/* The Round Robin: content source.
   On start the app asks the API for its content. If the API answers, the bundled sample data is replaced
   with what came back (shaped the same way, so the screens and templates do not change).
   If it does not answer, the app carries on with the bundled sample data. */
(function () {
  'use strict';
  var RR = window.RR;

  /* 10.0.2.2 is the Android emulator's route to the PC it runs on, where the API listens on port 5080.
     For a real phone or for Cloudflare, this one address is what changes. */
  RR.config = { apiBase: 'http://10.0.2.2:5080', timeoutMs: 4000, maxFullInsights: 40 };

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

  function insightDoc(x) {
    return {
      _id: x.slug, vendorId: x.vendor, vendor: x.vendorLabel || x.vendor, product: x.product,
      date: shortDate(new Date(x.publishDate)), durationLabel: x.durationLabel || (x.durationSeconds + ' sec'),
      title: x.title, template: x.template, content: x.content, body: x.body || [], further: x.further || null
    };
  }

  function apply(vendors, heads, fullDocs, alerts, alertDocs) {
    var now = new Date(), s = RR.state;

    RR.data.account.vendorCatalogue = vendors.map(function (v) { return { id: v.slug, name: v.name, label: v.label || v.name }; });

    var insights = {};
    fullDocs.forEach(function (x) { if (x && RR.templates[x.template]) insights[x.slug] = insightDoc(x); });

    /* The newest insight for each vendor is its Today insight; everything older is History. */
    var today = {}, library = [];
    vendors.forEach(function (v) { today[v.slug] = { empty: true }; });
    heads.forEach(function (h) {
      var d = new Date(h.publishDate);
      var isToday = !!(today[h.vendor] && today[h.vendor].empty);
      if (isToday) today[h.vendor] = insights[h.slug] ? { insightId: h.slug } :
        { vendor: h.vendorLabel || h.vendor, product: h.product, date: shortDate(d), durationLabel: h.durationLabel, title: h.title };
      library.push({
        _id: h.slug, day: longDay(d), vendorId: h.vendor, vendor: h.vendorLabel || h.vendor, product: h.product,
        title: h.title, durationLabel: h.durationLabel || (h.durationSeconds + ' sec'),
        insightId: insights[h.slug] ? h.slug : null, today: isToday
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

  RR.remote = {
    load: function () {
      if (typeof fetch !== 'function') { RR.source.note = 'This browser cannot call the API.'; return Promise.reject(new Error('no fetch')); }
      var vendors, heads, alerts, fullDocs;
      // Templates are fetched alongside the content and must land first: a lesson whose template
      // is not registered is dropped below, so downloading the content before the template it
      // needs would hide the very lessons a new template was added for.
      var templates = RR.templatesRemote ? RR.templatesRemote.refresh(get) : Promise.resolve(null);
      return templates.then(function () {
        return Promise.all([get('/api/vendors'), get('/api/insights?limit=200'), get('/api/alerts')]);
      }).then(function (r) {
        vendors = r[0]; heads = r[1]; alerts = r[2];
        if (!vendors.length) throw new Error('the API answered but has no vendors');
        return Promise.all(heads.slice(0, RR.config.maxFullInsights).map(function (h) {
          return get('/api/insights/' + encodeURIComponent(h.slug)).catch(function () { return null; });
        }));
      }).then(function (docs) {
        fullDocs = docs;
        return Promise.all(alerts.filter(function (a) { return a.hasDetail; }).map(function (a) {
          return get('/api/alerts/' + encodeURIComponent(a.slug)).catch(function () { return null; });
        }));
      }).then(function (alertDocs) {
        apply(vendors, heads, fullDocs, alerts, alertDocs);
      }).catch(function (e) {
        RR.source = { kind: 'sample', note: 'Bundled sample data: ' + (e && e.message ? e.message : 'the API was not reached') + '.' };
        throw e;
      });
    }
  };
})();
