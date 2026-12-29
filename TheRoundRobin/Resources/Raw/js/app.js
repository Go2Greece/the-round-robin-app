/* The Round Robin: shell, routing and actions. */
(function () {
  'use strict';
  var RR = window.RR, I = RR.icon, V = RR.views, s = RR.state;
  var app = document.getElementById('app');
  var modalRoot = document.getElementById('modal-root');
  var cleanup = null;
  var hourDraft = 8;

  (RR.data.savedAtStart || []).forEach(function (id) { s.saved[id] = true; });
  (RR.data.readAtStart || []).forEach(function (id) { s.readAlerts[id] = true; });

  function route() {
    var parts = (location.hash || '').replace(/^#\/?/, '').split('/');
    return { name: parts[0] || '', arg: parts[1] || null };
  }
  function goTo(hash) { if (location.hash === hash) render(); else location.hash = hash; }

  function header(o) {
    var unread = RR.data.alerts.some(function (a) { return !s.readAlerts[a._id]; });
    var h = '<header class="hdr' + (o.back ? ' has-back' : '') + '"><div class="hdr-left">' +
      (o.back ? '<button class="hdr-back" aria-label="Back" data-act="back">' + I.back + '</button>' : '') +
      I.logo + '<div class="wordmark">The Round <span>Robin</span></div></div>';
    if (o.bell !== false) {
      h += '<button class="bell' + (o.bellOn ? ' on' : '') + '" aria-label="Alerts" data-go="#/alerts">' + (o.bellOn ? I.bellOn : I.bell) + (unread && !o.bellOn ? '<span class="dot"></span>' : '') + '</button>';
    }
    return h + '</header>' + (o.title ? '<h1 class="page-title">' + RR.esc(o.title) + '</h1>' : '');
  }
  function nav(active) {
    var items = [['Today', 'navToday', '#/today'], ['History', 'navHistory', '#/history'], ['Saved', 'navSaved', '#/saved'], ['Profile', 'navProfile', '#/profile']];
    return '<nav class="nav" aria-label="Primary">' + items.map(function (it) {
      var on = it[0] === active;
      return '<button class="' + (on ? 'on' : '') + '"' + (on ? ' aria-current="page"' : '') + ' data-go="' + it[2] + '">' + I[it[1]] + it[0] + '</button>';
    }).join('') + '</nav>';
  }

  function render(keepScroll) {
    var r = route();
    var gated = ['today', 'history', 'saved', 'profile', 'alerts', 'alert', 'insight', 'manage-subscription', 'vendors'];
    if (!r.name || (gated.indexOf(r.name) >= 0 && s.sub.status === 'none')) {
      if (r.name !== 'welcome') { location.replace('#/welcome'); return; }
    }
    var fn = V[r.name] || V.welcome;
    var top = 0, old = app.querySelector('.main');
    if (keepScroll && old) top = old.scrollTop;
    if (cleanup) { cleanup(); cleanup = null; }
    if (r.name !== 'vendors') { s.vendorDraft = null; s.vendorsSaved = false; }
    var view = fn(r.arg);
    var o = view.opts || {};
    app.innerHTML = header(o) + view.html + (o.nav === false ? '' : nav(o.nav));
    app.insertAdjacentHTML('beforeend', '<div class="srcline ' + RR.source.kind + '" aria-hidden="true"></div>');
    if (view.mount) cleanup = view.mount(app) || null;
    var main = app.querySelector('.main');
    if (main && top) main.scrollTop = top;
  }

  function openModal(html) { modalRoot.innerHTML = '<div class="scrim">' + html + '</div>'; }
  function closeModal() { modalRoot.innerHTML = ''; }

  function toggle(list, id) {
    var i = list.indexOf(id);
    if (i >= 0) list.splice(i, 1); else list.push(id);
  }
  function inCatalogueOrder(list) {
    return RR.data.account.vendorCatalogue.map(function (v) { return v.id; }).filter(function (id) { return list.indexOf(id) >= 0; });
  }

  var actions = {
    back: function () { if (history.length > 1) history.back(); else goTo('#/today'); },
    noop: function () { /* not part of the sample build */ },
    signin: function () { s.signedIn = true; goTo(s.sub.status === 'none' ? '#/subscribe' : '#/today'); },
    signout: function () { s.signedIn = false; s.sub.status = 'none'; goTo('#/welcome'); },
    'start-trial': function () {
      if (!s.onboarding.length) return;
      s.vendors = inCatalogueOrder(s.onboarding); s.sub.status = 'trial'; s.todayVendor = null; goTo('#/today');
    },
    'vendor-toggle': function (id) {
      var r = route().name;
      if (r === 'vendors') { toggle(s.vendorDraft, id); s.vendorsSaved = false; }
      else toggle(s.onboarding, id);
      render(true);
    },
    'vendors-confirm': function () {
      if (!s.vendorDraft.length) return;
      s.vendors = inCatalogueOrder(s.vendorDraft); s.vendorDraft = s.vendors.slice(); s.vendorsSaved = true; s.todayVendor = null; render(true);
    },
    'vendors-discard': function () { s.vendorDraft = s.vendors.slice(); s.vendorsSaved = false; render(true); },
    'today-vendor': function (id) { s.todayVendor = id; render(); },
    'list-vendor': function (id) { s.listVendor = id; render(); },
    'alert-tab': function (id) { s.alertTab = id; render(); },
    'clear-search': function () { s.query = ''; render(); },
    bookmark: function (id, el) {
      s.saved[id] = !s.saved[id];
      var r = route().name;
      if (r === 'saved' || r === 'history') {
        document.getElementById('list').innerHTML = V.listHtml(r === 'saved');
      } else {
        el.classList.toggle('on', !!s.saved[id]);
        el.setAttribute('aria-pressed', String(!!s.saved[id]));
        el.innerHTML = I.bookmark(!!s.saved[id], 22);
      }
    },
    day: function (id) { s.prefs.days[+id] = !s.prefs.days[+id]; render(true); },
    pref: function (id, el) { var k = el.getAttribute('data-key'); s.prefs[k] = !s.prefs[k]; render(true); },
    format: function (id) { s.prefs.format = id; render(true); },
    hour: function () { hourDraft = s.prefs.hour; openModal(V.hourModal(hourDraft)); },
    'hour-pick': function (id) { hourDraft = +id; openModal(V.hourModal(hourDraft)); },
    'hour-save': function () { s.prefs.hour = hourDraft; closeModal(); render(true); },
    restore: function () { openModal(V.restoreModal('ask')); },
    'restore-run': function () { openModal(V.restoreModal('done')); },
    'restore-finish': function () {
      closeModal();
      if (s.sub.status === 'none') { s.signedIn = true; s.sub.status = 'active'; goTo('#/today'); } else render(true);
    },
    'modal-close': closeModal
  };

  document.addEventListener('click', function (e) {
    var el = e.target.closest ? e.target.closest('[data-act],[data-go]') : null;
    if (!el) return;
    var dest = el.getAttribute('data-go');
    if (dest) { goTo(dest); return; }
    var fn = actions[el.getAttribute('data-act')];
    if (fn) fn(el.getAttribute('data-id'), el);
  });
  window.addEventListener('hashchange', function () { closeModal(); render(); });

  /* A lesson is fetched when it is opened, so whatever drew the screen before it arrived has to
     be drawn again when it does. Deferred by a tick so a redraw can never run inside a render. */
  var redrawQueued = false;
  RR.redraw = function () {
    if (redrawQueued) return;
    redrawQueued = true;
    setTimeout(function () { redrawQueued = false; render(true); }, 0);
  };

  render();

  /* Ask the API for content. Either way, draw again so the screen and the source marker are current. */
  RR.remote.load().then(function () { render(true); }, function () { render(true); });
})();
