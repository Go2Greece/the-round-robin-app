/* The Round Robin: the screens. Each view returns { html, opts, mount? }.
   opts: back (bool), bell (bool), bellOn (bool), nav (name | null | false), title (string). */
(function () {
  'use strict';
  var RR = window.RR, I = RR.icon, esc = RR.esc, V = RR.views;
  function st() { return RR.state; }

  /* ---------- small builders ---------- */
  function band(text, right, top) {
    return '<h2 class="band' + (top ? ' top' : '') + '">' + esc(text) + (right ? '<span>' + esc(right) + '</span>' : '') + '</h2>';
  }
  function kv(label, value, cls) {
    return '<div class="row ' + (cls || '') + '"><div class="l">' + label + '</div><div class="v">' + value + '</div></div>';
  }
  function go(label, value, attrs, icon) {
    return '<button class="row" ' + (attrs || '') + '><span class="l">' + esc(label) + '</span><span class="r">' +
      (value ? '<span class="v">' + esc(value) + '</span>' : '') + (icon || I.chevron) + '</span></button>';
  }
  function sw(label, key) {
    var on = st().prefs[key];
    return '<div class="row"><div class="l">' + esc(label) + '</div><button class="switch' + (on ? ' on' : '') + '" role="switch" aria-checked="' + on +
      '" aria-label="' + esc(label) + '" data-act="pref" data-key="' + key + '"><i></i></button></div>';
  }
  function tabs(items, current, act, note) {
    var h = '<nav class="tabs" aria-label="Filter">';
    items.forEach(function (it) {
      h += '<button class="tab' + (it.id === current ? ' on' : '') + '" data-act="' + act + '" data-id="' + it.id + '">' + esc(it.name) + '</button>';
    });
    return h + (note ? '<div class="tabs-note">' + esc(note) + '</div>' : '') + '</nav>';
  }
  function vendorTabs(withAll, current, act) {
    var items = withAll ? [{ id: 'all', name: 'All' }] : [];
    st().vendors.forEach(function (id) { var v = RR.vendorById(id); if (v) items.push({ id: id, name: v.name }); });
    return tabs(items, current, act);
  }
  function vendorGrid(selected) {
    var h = '<div class="vendor-grid">';
    RR.data.account.vendorCatalogue.forEach(function (v) {
      var on = selected.indexOf(v.id) >= 0;
      h += '<button class="vendor-btn' + (on ? ' on' : '') + '" aria-pressed="' + on + '" data-act="vendor-toggle" data-id="' + v.id + '"><i>' + (on ? I.tickSmall : '') + '</i>' + esc(v.name) + '</button>';
    });
    return h + '</div>';
  }
  function vendorNames(ids) {
    return ids.map(function (id) { var v = RR.vendorById(id); return v ? v.name : id; }).join(', ');
  }
  function priceRows(count, labelTotal) {
    var p = RR.data.account.pricing, pr = RR.price(count);
    return kv('Standard subscription <small>\u00b7 ' + p.includedVendors + ' vendors included</small>', RR.money(p.standard), 'sm') +
      kv('Additional vendors <small>\u00b7 ' + pr.extra + ' \u00d7 ' + RR.money(p.additionalVendor) + '</small>', RR.money(pr.extraCost), 'sm') +
      (labelTotal ? kv(labelTotal, RR.money(pr.total) + ' / month', 'sm total') : '');
  }
  function included() {
    var p = RR.data.account.pricing;
    return p.includedVendors + ' included, then ' + '\u20ac' + p.additionalVendor + '/month each';
  }

  /* ---------- insight (Today and opened from History or Saved) ---------- */
  function insightHtml(id, meta, doc) {
    var saved = !!st().saved[id];
    var long = meta.title.length > 26;
    var h = '<div class="insight"><div class="insight-meta"><div><span class="vendor">' + esc(meta.vendor) + '</span> \u00b7 ' + esc(meta.product) + ' \u00b7 ' + esc(meta.date) +
      '</div><div>' + esc(meta.durationLabel) + '</div></div>' +
      '<div class="insight-head"><h1' + (long ? ' class="long"' : '') + '>' + esc(meta.title) + '</h1>' +
      '<button class="bm' + (saved ? ' on' : '') + '" aria-label="Save this insight" aria-pressed="' + saved + '" data-act="bookmark" data-id="' + id + '">' + I.bookmark(saved, 22) + '</button></div>';
    if (doc) {
      // The control lives inside .viz, which is the element that goes full screen, so it
      // travels with the diagram instead of being left behind on the page underneath.
      h += '<div class="viz' + (st().prefs.stickyDiagram ? ' sticky' : '') + '">' +
        '<div class="fs-head"><div class="fs-kicker">' + esc(doc.vendor) +
          (doc.product ? ' \u00b7 ' + esc(doc.product) : '') + '</div>' +
          '<div class="fs-title">' + esc(doc.title) + '</div></div>' +
        '<div class="stage-frame" id="stage"></div>' +
        '<button class="fs-btn" id="fs-toggle" type="button" aria-label="Full screen">' + I.expand + '</button>' +
        '<div id="player"></div></div>';
      doc.body.forEach(function (p) { h += '<p class="body">' + RR.rich(p) + '</p>'; });
      // No target="_blank" on either of these. Android's web view does nothing at all with
      // one unless the app opts into multiple windows and handles onCreateWindow: the tap
      // registers, the link does not open, and nothing is logged. As ordinary links they
      // report a navigation, which MainPage cancels and hands to the phone's browser - so
      // they open outside the app, which is what _blank was asking for in the first place.
      if (doc.further) h += '<a class="further" href="' + esc(doc.further.url) + '">Further reading: ' + esc(doc.further.label) + ' ' + I.ext.replace('width="15" height="15"', 'width="13" height="13"') + '</a>';

      // The lesson's own page on the website, for reading it on a computer, printing it or
      // sending it on. The address is built from the slug rather than stored, so it cannot
      // point somewhere the lesson no longer is.
      if (doc.publishToWeb && doc.slug) {
        h += '<a class="further web-page" href="' + esc((RR.config && RR.config.webBase ? RR.config.webBase : '') + '/lesson/' + doc.slug) + '">Read the full page on approxee.eu ' + I.ext.replace('width="15" height="15"', 'width="13" height="13"') + '</a>';
      }
    } else {
      // The lesson's own slug, not the card's id. On Today the id is "today-<vendor>" when the
      // lesson has not arrived, so asking for a note under that key found nothing, fell through,
      // and printed the sample-build placeholder over a real failure - saying the content is not
      // in this build when it is published and the fetch simply did not get it.
      h += lessonNote(meta.insightId || id) ||
        '<div class="placeholder">Sample content for this insight is not included in the test build. Open Understanding OneConnect on the F5 tab, or virtual server precedence in History, to see the two finished templates.</div>';
    }
    return h + '</div>';
  }
  /* The lesson behind a card, fetched on first ask. Null while it is coming or if it failed;
     lessonState() says which, so the frame can tell the reader rather than sit blank. */
  function lessonFor(slug) {
    if (!slug) return null;
    if (RR.data.insights[slug]) return RR.data.insights[slug];
    return RR.remote && RR.remote.lesson ? RR.remote.lesson(slug) : null;
  }

  function lessonNote(slug) {
    var st = RR.remote && RR.remote.lessonState ? RR.remote.lessonState(slug) : null;
    if (!st) return null;
    return st === 'loading'
      ? '<div class="placeholder">Fetching this lesson\u2026</div>'
      : '<div class="placeholder">' + RR.esc(st) + '</div>';
  }

  function mountInsight(doc) {
    return function (root) {
      if (!doc) return null;
      var frame = root.querySelector('#stage');
      if (!frame || !doc.content || !RR.templates[doc.template]) return null;
      var tpl = RR.templates[doc.template].mount(frame, doc.content);
      var player = new RR.Player({
        duration: tpl.duration, onTime: tpl.render, onCaptions: tpl.setCaptions,
        muted: !st().prefs.narration,
        onMute: function (muted) { st().prefs.narration = !muted; },

        // A lesson with a recording plays to that recording: the voice becomes the clock and
        // the diagram follows it. A lesson without one is untouched, which is every lesson
        // today. A recording with no anchors still plays; it just maps straight through.
        narration: (doc.narration && doc.narration.url) ? {
          url: doc.narration.url,
          anchors: doc.narration.anchors || []
        } : null
      });
      root.querySelector('#player').appendChild(player.el);

      /* ---- full screen ---------------------------------------------------------------
         The diagram is not re-mounted and the player is not rebuilt: .viz is the element
         that goes full screen, and the stage and controls are already inside it. So the
         animation keeps running, the recording keeps playing and the position is kept.

         Size is found by measuring rather than by arithmetic. Every template draws on a
         fixed canvas and scales it to the width of its frame, so this sets the frame to
         the full width, lets the template lay out, and if the result is taller than the
         screen scales the width down by exactly the overshoot and lets it lay out again.
         Two passes, and it is right for any canvas without this code knowing its shape -
         which also means a template added to the database later needs nothing here.

         Width runs out first on a phone or a tablet held upright; height runs out first
         on anything short and wide, a phone turned sideways included. Whichever it is,
         the whole canvas is on screen and the rest is margin. Nothing scrolls and nothing
         is cropped. */
      var viz = root.querySelector('.viz');
      var btn = root.querySelector('#fs-toggle');
      var playerEl = root.querySelector('#player');
      var sizing = false;
      // The width the diagram has on the page, measured before anything moves. Full screen
      // reuses it rather than working one out.
      var headEl = root.querySelector('.fs-head');

      function fitFullScreen() {
        // The template re-fits on a window resize, and this fires one; the guard stops that
        // arriving back here as a fresh request while a fit is still in progress.
        if (sizing) return;
        sizing = true;

        // Size is measured, not calculated. The frame is given the width the screen allows,
        // the template lays itself out at that width, and if what comes back is taller than
        // the room left between the heading and the player it is scaled down by exactly the
        // overshoot and laid out again. Two passes, and it is right for any canvas without
        // this code knowing its shape - so a template added to the database later needs
        // nothing here.
        //
        // Width runs out first on a phone or a tablet held upright; height runs out first on
        // anything short and wide, a phone turned sideways included. Either way the whole
        // canvas is on screen and the rest is margin: nothing scrolls, nothing is cropped.
        // On a short screen - a phone turned sideways is about 390 tall - the heading costs
        // more than it is worth: it takes a sixth of the height and the diagram shrinks to
        // pay for it. Below that the heading goes and the picture gets the room. The lesson
        // is one tap away underneath either way.
        if (window.innerHeight < 520) { viz.classList.add('fs-short'); }
        else { viz.classList.remove('fs-short'); }

        var availW = Math.max(80, window.innerWidth);
        var availH = Math.max(80, window.innerHeight - headEl.offsetHeight - playerEl.offsetHeight - 8);

        frame.style.width = Math.floor(availW) + 'px';
        window.dispatchEvent(new Event('resize'));

        var tall = frame.offsetHeight;
        if (tall > availH && tall > 0) {
          frame.style.width = Math.max(80, Math.floor(availW * availH / tall)) + 'px';
          window.dispatchEvent(new Event('resize'));
        }
        sizing = false;
      }

      function setFull(on) {
        if (on) { viz.classList.add('fs'); } else { viz.classList.remove('fs'); }
        btn.innerHTML = on ? I.shrink : I.expand;
        btn.setAttribute('aria-label', on ? 'Close full screen' : 'Full screen');
        if (on) {
          fitFullScreen();
        } else {
          frame.style.width = '';
          window.dispatchEvent(new Event('resize'));
        }
      }

      function onToggle() { setFull(!viz.classList.contains('fs')); }
      function onResize() { if (viz.classList.contains('fs')) fitFullScreen(); }
      function onKey(e) { if (e.key === 'Escape' && viz.classList.contains('fs')) setFull(false); }

      btn.addEventListener('click', onToggle);
      window.addEventListener('resize', onResize);
      document.addEventListener('keydown', onKey);

      return function () {
        window.removeEventListener('resize', onResize);
        document.removeEventListener('keydown', onKey);
        player.destroy(); tpl.destroy();
      };
    };
  }

  V.today = function () {
    var s = st();
    if (!s.todayVendor || s.vendors.indexOf(s.todayVendor) < 0) s.todayVendor = s.vendors[0];
    var entry = RR.data.today[s.todayVendor] || {};
    var doc = lessonFor(entry.insightId);
    var id = doc ? doc._id : 'today-' + s.todayVendor;
    var meta = doc || entry;
    var html = vendorTabs(false, s.todayVendor, 'today-vendor');
    html += '<main class="main">' + (meta.title ? insightHtml(id, meta, doc) : '<div class="empty"><p>' + (entry.empty ? 'No insight has been published for this vendor yet.' : 'No vendors selected.') + '</p></div>') + '</main>';
    return { html: html, opts: { nav: 'Today' }, mount: mountInsight(doc) };
  };

  V.insight = function (id) {
    var entry = null;
    RR.data.library.forEach(function (e) { if (e._id === id) entry = e; });
    if (!entry) return V.history();
    var doc = lessonFor(entry.insightId);
    var meta = doc || { vendor: entry.vendor, product: entry.product, date: entry.day, durationLabel: entry.durationLabel, title: entry.title };
    return { html: '<main class="main">' + insightHtml(id, meta, doc) + '</main>', opts: { back: true, nav: null }, mount: mountInsight(doc) };
  };

  /* ---------- History and Saved ---------- */
  function listHtml(savedOnly) {
    var s = st(), q = s.query.trim().toLowerCase(), h = '', lastDay = null, n = 0;
    RR.data.library.forEach(function (e) {
      if (savedOnly ? !s.saved[e._id] : e.today) return;
      if (s.vendors.indexOf(e.vendorId) < 0) return;
      if (s.listVendor !== 'all' && e.vendorId !== s.listVendor) return;
      if (q && (e.title + ' ' + e.vendor + ' ' + e.product).toLowerCase().indexOf(q) < 0) return;
      if (e.day !== lastDay) { h += '<h2 class="band">' + esc(e.day) + '</h2>'; lastDay = e.day; }
      var on = !!s.saved[e._id];
      n++;
      h += '<div class="item"><button class="item-open" data-go="#/insight/' + e._id + '"><div><div class="meta"><span class="vendor">' + esc(e.vendor) + '</span> \u00b7 ' + esc(e.product) + ' \u00b7 ' + esc(e.durationLabel) +
        '</div><div class="item-title">' + esc(e.title) + '</div></div>' + I.chevron + '</button>' +
        '<button class="bm' + (on ? ' on' : '') + '" aria-label="' + (on ? 'Remove from saved: ' : 'Save: ') + esc(e.title) + '" data-act="bookmark" data-id="' + e._id + '">' + I.bookmark(on) + '</button></div>';
    });
    if (n) return h;
    if (q) return '<div class="empty">' + I.searchBig + '<p>No matching insights found.</p><button class="link" data-act="clear-search">Clear search</button></div>';
    if (savedOnly) return '<div class="empty">' + I.bookmarkBig + '<p>No saved insights yet. Bookmark any technical insight to find it here later.</p><button class="link" data-go="#/today">Go to Today</button></div>';
    return '<div class="empty"><p>No insights delivered yet.</p></div>';
  }
  function listView(savedOnly) {
    var s = st();
    if (s.listVendor !== 'all' && s.vendors.indexOf(s.listVendor) < 0) s.listVendor = 'all';
    var html = vendorTabs(true, s.listVendor, 'list-vendor') +
      '<div class="search"><label>' + I.search + '<input type="search" id="q" aria-label="Search by title or subject" placeholder="Search by title or subject" value="' + esc(s.query) + '"></label></div>' +
      '<main class="main col" id="list">' + listHtml(savedOnly) + '</main>';
    return {
      html: html, opts: { nav: savedOnly ? 'Saved' : 'History' },
      mount: function (root) {
        var input = root.querySelector('#q'), list = root.querySelector('#list');
        input.addEventListener('input', function () { s.query = input.value; list.innerHTML = listHtml(savedOnly); });
        return null;
      }
    };
  }
  V.history = function () { return listView(false); };
  V.saved = function () { return listView(true); };
  V.listHtml = listHtml;

  /* ---------- Profile ---------- */
  V.profile = function () {
    var s = st(), a = RR.data.account, p = a.pricing;
    var days = ['Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat', 'Sun'], full = ['Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday', 'Sunday'];
    var count = s.prefs.days.filter(Boolean).length;
    var hour = (s.prefs.hour < 10 ? '0' : '') + s.prefs.hour + ':00';
    var pr = RR.price(s.vendors.length);
    var h = '<main class="main">' + band('Account') + kv('Name', esc(a.profile.name)) + kv('Email', esc(a.profile.email)) + go('Edit account details', '', 'data-act="noop"');
    h += band('My vendors', Math.min(s.vendors.length, p.includedVendors) + ' of ' + p.includedVendors + ' included');
    s.vendors.forEach(function (id, i) { var v = RR.vendorById(id); h += kv(esc(v.label), i < p.includedVendors ? 'Included' : '+ ' + RR.money(p.additionalVendor)); });
    h += go('Manage vendors', '', 'data-go="#/vendors"');
    h += band('Delivery preferences') + '<div class="block"><div class="block-head"><div class="l">Working week</div><div class="v">' + count + (count === 1 ? ' day' : ' days') + '</div></div><div class="choice-grid" style="grid-template-columns:repeat(7,minmax(0,1fr))">';
    days.forEach(function (d, i) { h += '<button class="choice' + (s.prefs.days[i] ? ' on' : '') + '" aria-pressed="' + s.prefs.days[i] + '" aria-label="' + full[i] + '" data-act="day" data-id="' + i + '">' + d + '</button>'; });
    h += '</div></div>' + go('Delivery hour', hour, 'data-act="hour"') + go('Time zone', a.profile.timeZone, 'data-act="noop"') + sw('Daily notification', 'notify');
    h += band('Content preferences') + '<div class="block"><div class="l" style="font-size:15px">Presentation format</div><div class="choice-grid" role="radiogroup" aria-label="Presentation format" style="grid-template-columns:repeat(2,minmax(0,1fr))">' +
      '<button class="choice' + (s.prefs.format === 'video' ? ' on' : '') + '" role="radio" aria-checked="' + (s.prefs.format === 'video') + '" data-act="format" data-id="video">Animated video</button>' +
      '<button class="choice' + (s.prefs.format === 'interactive' ? ' on' : '') + '" role="radio" aria-checked="' + (s.prefs.format === 'interactive') + '" data-act="format" data-id="interactive">Self-paced interactive</button></div></div>' + sw('Narration', 'narration') + sw('Sticky diagram', 'stickyDiagram');
    h += band('Subscription') + kv('Monthly subscription', RR.money(pr.total) + ' per month') +
      kv('Status', s.sub.status === 'trial' ? '<b>Free trial</b> \u00b7 ends ' + esc(a.subscription.trialEnds) : '<b>Active</b> \u00b7 renews ' + esc(a.subscription.nextBillingDate)) +
      go('Manage subscription', '', 'data-go="#/manage-subscription"');
    h += band('Test build') + '<div class="block"><div class="l" style="font-size:15px">Content source</div><div class="src-note">' + (RR.source.kind === 'live' ? 'Live: ' : '') + esc(RR.source.note) + '</div></div>';
    h += band('Support') + go('Contact support', '', 'data-act="noop"') + go('Privacy policy', '', 'data-go="#/privacy"') + go('Terms and conditions', '', 'data-go="#/terms"') +
      '<button class="row signout" data-act="signout"><span class="l">Sign out</span></button></main>';
    return { html: h, opts: { nav: 'Profile' } };
  };

  V['manage-subscription'] = function () {
    var s = st(), a = RR.data.account, p = a.pricing, sub = a.subscription, pr = RR.price(s.vendors.length);
    var trial = s.sub.status === 'trial';
    var h = '<main class="main">' + band('Current subscription', '', true);
    if (trial) {
      h += kv('Status', '<b>Free trial</b>') + kv('Trial ends', esc(sub.trialEnds)) + kv('Time remaining', esc(sub.trialRemaining)) + kv('First billing date', esc(sub.trialEnds)) + kv('Price after trial', RR.money(pr.total) + ' per month');
    } else {
      h += kv('Status', '<b>Active</b>') + kv('Monthly price', RR.money(pr.total) + ' per month') + kv('Next billing date', esc(sub.nextBillingDate)) + kv('Free trial', 'Ended ' + esc(sub.trialEnded));
    }
    h += band('Subscribed vendors', Math.min(s.vendors.length, p.includedVendors) + ' of ' + p.includedVendors + ' included');
    s.vendors.forEach(function (id, i) { h += kv(esc(RR.vendorById(id).label), i < p.includedVendors ? 'Included' : '+ ' + RR.money(p.additionalVendor)); });
    h += go('Manage vendors', '', 'data-go="#/vendors"') + band('Subscription management');
    if (trial) {
      h += go('Cancel free trial', 'Google Play', 'data-act="noop"', I.ext) + go('Manage subscription', 'Google Play', 'data-act="noop"', I.ext) +
        '<p class="note">Nothing is charged during the trial. Cancel before the trial ends to avoid being charged. Cancellation is handled in Google Play.</p>';
    } else {
      h += go('Manage payment method', 'Google Play', 'data-act="noop"', I.ext) + go('Pause subscription', 'Google Play, where supported', 'data-act="noop"', I.ext) +
        go('Cancel subscription', 'Google Play', 'data-act="noop"', I.ext) + go('Restore subscription', '', 'data-act="restore"') +
        '<p class="note">Payment method, pausing and cancellation are handled in Google Play. If you cancel a paid subscription, you normally keep access until the end of the current paid billing period.</p>';
    }
    return { html: h + '</main>', opts: { back: true, nav: 'Profile', title: 'Manage subscription' } };
  };

  V.vendors = function () {
    var s = st();
    if (!s.vendorDraft) s.vendorDraft = s.vendors.slice();
    var d = s.vendorDraft, cur = s.vendors;
    var added = d.filter(function (x) { return cur.indexOf(x) < 0; }), removed = cur.filter(function (x) { return d.indexOf(x) < 0; });
    var parts = [];
    if (added.length) parts.push('Add ' + vendorNames(added));
    if (removed.length) parts.push('Remove ' + vendorNames(removed));
    var h = '<main class="main col">' + band('Available vendors', included(), true) + vendorGrid(d) +
      band('Your selection', '', true) + kv('Currently subscribed', esc(vendorNames(cur)), 'sm') + kv('Changes', '<b>' + esc(parts.length ? parts.join(' \u00b7 ') : 'No changes') + '</b>', 'sm') +
      band('Monthly subscription') + priceRows(d.length) + kv('Current monthly total', RR.money(RR.price(cur.length).total) + ' / month', 'sm') +
      kv('New monthly total', RR.money(RR.price(d.length).total) + ' / month', 'sm total') +
      '<p class="note">' + (s.vendorsSaved ? 'Your vendor selection has been updated.' : 'Changes apply from [EFFECTIVE POINT TO BE CONFIRMED]. Billing is updated through Google Play.') + '</p>' +
      '<div class="foot"><button class="cta" data-act="vendors-confirm">Confirm changes</button><button class="ghost" data-act="vendors-discard">Discard changes</button></div></main>';
    return { html: h, opts: { back: true, nav: 'Profile', title: 'Manage vendors' } };
  };

  /* ---------- Alerts ---------- */
  function alertMeta(a, right) {
    var sec = a.category === 'security';
    return '<div class="alert-meta"><div>' + (sec ? '<span class="cat sec">' + I.shield + 'SECURITY</span>' : '<span class="cat news">NEWS</span>') + '<span>\u00b7</span><span class="org' + (sec ? ' vendor' : '') + '">' + esc(a.organisation) + '</span>' +
      (a.severity && right !== false ? '<span class="sev ' + a.severity + '">' + a.severity + '</span>' : '') + '</div><div style="flex:none;gap:6px">' + (right || '') + '</div></div>';
  }
  V.alerts = function () {
    var s = st(), unread = 0, h = '', lastDay = null;
    RR.data.alerts.forEach(function (a) { if (!s.readAlerts[a._id]) unread++; });
    RR.data.alerts.forEach(function (a) {
      if (s.alertTab !== 'all' && a.category !== s.alertTab) return;
      if (a.day !== lastDay) { h += '<h2 class="band">' + esc(a.day) + '</h2>'; lastDay = a.day; }
      var isUnread = !s.readAlerts[a._id];
      h += '<button class="alert' + (isUnread ? ' is-unread' : '') + '" data-go="#/alert/' + a._id + '"><div>' + alertMeta(a, esc(a.time) + (isUnread ? '<span class="unread" role="img" aria-label="Unread"></span>' : '')) +
        '<div class="alert-title">' + esc(a.title) + '</div><div class="alert-sum">' + esc(a.summary) + '</div></div>' + I.chevron + '</button>';
    });
    var html = tabs([{ id: 'all', name: 'All' }, { id: 'security', name: 'Security' }, { id: 'news', name: 'News' }], s.alertTab, 'alert-tab', unread + ' unread') + '<main class="main">' + h + '</main>';
    return { html: html, opts: { back: true, bellOn: true, nav: null, title: 'Alerts' } };
  };
  V.alert = function (id) {
    var a = null;
    RR.data.alerts.forEach(function (x) { if (x._id === id) a = x; });
    if (!a) return V.alerts();
    st().readAlerts[id] = true;
    var d = a.detail || {
      published: a.day + ', ' + a.time, facts: [],
      sections: [{ title: 'Summary', text: a.summary }, { title: 'Technical and operational implications', text: '[SAMPLE DETAIL NOT INCLUDED IN THE TEST BUILD]' }],
      sources: ['[AUTHORITATIVE SOURCE]']
    };
    var h = '<main class="main"><div class="detail-top">' + alertMeta(a, esc(d.published)).replace('<span class="sev ' + a.severity + '">' + a.severity + '</span>', '') + '<h2>' + esc(a.title) + '</h2></div><div style="border-top:1px solid var(--hair)">';
    if (a.severity) h += '<div class="fact"><div class="l">Severity</div><div class="v"><span class="sev ' + a.severity + '">' + a.severity + '</span></div></div>';
    d.facts.forEach(function (f) { h += '<div class="fact"><div class="l">' + esc(f.label) + '</div><div class="v' + (f.mono ? ' mono' : '') + '">' + esc(f.value) + '</div></div>'; });
    h += '</div><div class="detail-body">';
    d.sections.forEach(function (sec) {
      h += '<h3>' + esc(sec.title) + '</h3>' + (sec.steps ? '<ol>' + sec.steps.map(function (x) { return '<li>' + esc(x) + '</li>'; }).join('') + '</ol>' : '<p>' + esc(sec.text) + '</p>');
    });
    h += '<h3 style="margin-bottom:2px">Authoritative sources</h3>';
    d.sources.forEach(function (x) { h += '<div class="src"><span>' + esc(x) + '</span>' + I.ext + '</div>'; });
    return { html: h + '</div></main>', opts: { back: true, bellOn: true, nav: null, title: 'Alerts' } };
  };

  /* ---------- Welcome, onboarding, documents ---------- */
  V.welcome = function () {
    var h = '<main class="main col" style="padding:28px 16px 0"><h1 class="h1">Welcome to The Round Robin</h1>' +
      '<p class="sub" style="font-size:15px;line-height:22px;margin-top:8px">One short technical insight for each of your chosen vendors, every working day, plus urgent security alerts and cybersecurity news.</p>' +
      '<button class="google" data-act="signin"><i>G</i>Continue with Google</button>' +
      '<p class="note" style="padding:14px 0 0">New here? You choose your vendors and start your free trial next. Already subscribed? You go straight to Today.</p>' +
      '<p class="note" style="padding:8px 0 0">Google handles sign-in. Subscription payments are handled separately by Google Play.</p>' +
      '<div class="foot" style="padding:0 0 6px"><div class="foot-links"><button data-go="#/privacy">Privacy policy</button><button data-go="#/terms">Terms and conditions</button></div></div></main>';
    return { html: h, opts: { bell: false, nav: false } };
  };
  V.subscribe = function () {
    var s = st(), p = RR.data.account.pricing;
    if (!s.onboarding) s.onboarding = ['f5', 'netscaler', 'cloudflare', 'aws'];
    var h = '<main class="main col"><div class="pad" style="padding-bottom:14px"><h1 class="h1">Start your ' + p.trialDays + '-day free trial</h1><div class="lead">Stay informed. Stay technically relevant.</div>' +
      '<p class="sub">Daily technical insights from your selected technology vendors, plus urgent security alerts and cybersecurity news.</p></div>' +
      band('Choose your vendors', included(), true) + vendorGrid(s.onboarding) + band('Subscription summary', '', true) + priceRows(s.onboarding.length, 'Monthly total after trial') +
      kv('Due today', '<b>' + RR.money(0) + '</b>', 'sm') + '<ul class="ticks">' +
      ['First three days free.', 'Nothing to pay today.', 'Monthly billing begins automatically after the trial.', 'Cancel before the trial ends to avoid being charged.', 'Subscription managed securely through Google Play.']
        .map(function (x) { return '<li>' + I.tick + '<span>' + x + '</span></li>'; }).join('') + '</ul>' +
      '<div class="foot"><button class="cta" data-act="start-trial">Start my ' + p.trialDays + '-day free trial</button><div class="foot-links"><button data-act="restore">Restore purchases</button><button data-go="#/terms">Subscription terms</button><button data-go="#/privacy">Privacy policy</button></div></div></main>';
    return { html: h, opts: { bell: false, nav: false } };
  };
  function doc(key) {
    return function () {
      var d = RR.data.legal[key];
      var h = '<main class="main"><div class="doc"><h1>' + esc(d.title) + '</h1><div class="ver">Effective date: ' + esc(d.effective) + ' \u00b7 Version ' + esc(d.version) + '</div><div class="draft">' + esc(d.note) + '</div>';
      d.sections.forEach(function (sec, i) {
        h += '<h2><em>' + (i + 1) + '.</em> ' + esc(sec.title) + '</h2>' + sec.paragraphs.map(function (p) { return '<p>' + esc(p) + '</p>'; }).join('');
      });
      return { html: h + '</div></main>', opts: { back: true, bell: st().signedIn && st().sub.status !== 'none', nav: false } };
    };
  }
  V.terms = doc('terms');
  V.privacy = doc('privacy');

  /* ---------- Modals ---------- */
  V.restoreModal = function (step) {
    if (step === 'done') {
      return '<div class="dialog single" role="dialog" aria-modal="true" aria-labelledby="m-title"><div class="ic">' + I.ok + '</div><h2 id="m-title">Subscription successfully restored</h2>' +
        '<p>Your subscription is active on this device.</p><button class="cta sm" data-act="restore-finish">Continue</button></div>';
    }
    return '<div class="dialog" role="dialog" aria-modal="true" aria-labelledby="m-title"><h2 id="m-title">Restore purchases</h2>' +
      '<p>Already a subscriber? Restore your subscription using the Google Play account associated with your original purchase.</p><p>No payment details are needed and you will not be charged.</p>' +
      '<button class="cta sm" data-act="restore-run">Restore subscription</button><button class="ghost" data-act="modal-close">Cancel</button></div>';
  };
  V.hourModal = function (selected) {
    var h = '<div class="dialog" role="dialog" aria-modal="true" aria-labelledby="m-title"><h2 id="m-title">Delivery hour</h2><p class="tz">Time zone: ' + esc(RR.data.account.profile.timeZone) + '</p><div class="hours" role="radiogroup" aria-label="Delivery hour">';
    for (var i = 0; i < 24; i++) h += '<button role="radio" aria-checked="' + (i === selected) + '" class="' + (i === selected ? 'on' : '') + '" data-act="hour-pick" data-id="' + i + '">' + (i < 10 ? '0' : '') + i + ':00</button>';
    return h + '</div><button class="cta sm" data-act="hour-save">Save</button><button class="ghost" data-act="modal-close">Cancel</button></div>';
  };
})();
