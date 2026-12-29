/* Template: connection-flow
   Clients on the left, a proxy in the middle, one server on the right, with timed packets and captions.
   Everything it draws comes from the insight document's "content" object. Drawn on a 378 x 380 stage
   that is scaled to the width of the screen. */
(function () {
  'use strict';
  var RR = window.RR;
  var W = 378, H = 380;
  var BLUE = '#4b61e9', HAIR = '#dce0f2', NAVY = '#252959';
  var CL0 = 98, CL1 = 148, SV0 = 232, SV1 = 280;
  /* Front ports on the appliance: the left half face the clients, the right half the pool. */
  var PORTS = 8, HALF = PORTS / 2;

  function clamp(v) { return v < 0 ? 0 : v > 1 ? 1 : v; }
  function inAny(list, t) {
    if (!list) return false;
    for (var i = 0; i < list.length; i++) if (t >= list[i][0] && t < list[i][1]) return true;
    return false;
  }

  RR.templates['connection-flow'] = {
    mount: function (frame, c) {
      var accent = getComputedStyle(document.documentElement).getPropertyValue('--accent').trim() || '#C8401A';
      var stage = document.createElement('div');
      stage.className = 'stage';
      stage.style.width = W + 'px';
      stage.style.height = H + 'px';
      var n = c.clients.length;
      var gap = n > 1 ? 200 / (n - 1) : 0;
      var tops = c.clients.map(function (_, i) { return n > 1 ? 44 + i * gap : 144; });
      var serverY = 170;
      var html = '<div class="cf-label" data-k="lc" style="left:12px;color:' + BLUE + '"></div>' +
        '<div class="cf-label" data-k="ls" style="right:12px;color:' + accent + '"></div>';
      c.clients.forEach(function (cl, i) {
        html += '<div class="cf-box" data-k="c' + i + '" style="left:12px;top:' + tops[i] + 'px;width:86px;height:52px"><b>' + RR.esc(cl.name) + '</b><span>' + RR.esc(cl.address) + '</span></div>' +
          '<div class="cf-link" data-k="l' + i + '" style="left:' + CL0 + 'px;top:' + (tops[i] + 25) + 'px;width:' + (CL1 - CL0) + 'px;height:2px"></div>';
      });
      /* The appliance. Same box, same footprint, same edges: every link and packet still meets it
         at the coordinates they always did. Only its inside changed, from an empty rectangle into
         a device with a status light, a header carrying its name, and a row of ports. The ports
         are not decoration - they are driven by the connection counts the renderer already works
         out, so the left ones light as clients connect and the right one as the server-side
         connection comes up. Nothing here names a vendor: every string comes from the lesson. */
      var ports = '';
      for (var q = 0; q < PORTS; q++) ports += '<i data-k="pt' + q + '"></i>';
      html += '<div class="cf-box cf-proxy" data-k="px" style="left:' + CL1 + 'px;top:44px;width:' + (SV0 - CL1) + 'px;height:252px">' +
        '<div class="px-head"><span class="px-led" data-k="led"></span><b>' + RR.esc(c.proxy.name) + '</b></div>' +
        '<div class="px-ports">' + ports + '</div>' +
        '<div class="px-cfg"><span class="px-vs">' + RR.esc(c.proxy.listener) + '</span>' +
        '<span class="pill" data-k="pill">' + RR.esc(c.proxy.profile) + '</span>' +
        '<span class="idle" data-k="idle"></span></div></div>' +
        '<div class="cf-link" data-k="sl" style="left:' + SV0 + 'px;top:' + (serverY - 2) + 'px;width:' + (SV1 - SV0) + 'px;height:4px"></div>' +
        '<div class="cf-box" data-k="sv" style="left:' + SV1 + 'px;top:144px;width:86px;height:52px"><b>' + RR.esc(c.server.name) + '</b><span>' + RR.esc(c.server.address) + '</span></div>' +
        '<div class="cf-note" data-k="note" style="left:' + SV1 + 'px;top:202px;width:86px"></div>' +
        '<div class="cf-pkl" data-k="pkl"></div><div class="cf-pk" data-k="pk"></div>' +
        '<div class="cf-cap cf-cap-panel" data-k="cap"><p class="caption"><b></b> <span></span></p></div>';
      stage.innerHTML = html;
      frame.appendChild(stage);
      var el = {};
      Array.prototype.forEach.call(stage.querySelectorAll('[data-k]'), function (node) { el[node.getAttribute('data-k')] = node; });
      var capB = el.cap.querySelector('b'), capS = el.cap.querySelector('span');

      function fit() {
        var k = frame.clientWidth / W;
        if (k <= 0) return;
        stage.style.transform = 'scale(' + k + ')';
        frame.style.height = Math.round(H * k) + 'px';
      }
      fit();
      window.addEventListener('resize', fit);

      /* The frame can change width without the window changing size at all: a tab being
         shown, a sticky diagram pinning, a scrollbar appearing, a late font. When that
         happened the scale stayed as it was, so the stage was drawn too wide and the
         frame's overflow:hidden cut the right-hand padding off - the boxes ended up
         against the right border with a gap still showing down the left. Watch the frame
         rather than the window. Width only, because fit() sets the height and observing
         that would have it answer its own change. */
      if (window.ResizeObserver) {
        var lastW = frame.clientWidth;
        new ResizeObserver(function () {
          if (frame.clientWidth !== lastW) { lastW = frame.clientWidth; fit(); }
        }).observe(frame);
      }

      var index = {};
      c.clients.forEach(function (cl, i) { index[cl.id] = i; });
      var showCaptions = true;
      var lastCaption = null;

      function render(t) {
        var fade = function (t0) { return clamp((t - t0) / 0.6); };
        var sum = c.summary || {};
        var sumClients = sum.clientsFrom != null && t >= sum.clientsFrom && t < sum.clientsTo;
        var sumServer = sum.serverFrom != null && t >= sum.serverFrom;
        var up = 0;
        c.clients.forEach(function (cl, i) {
          var active = (t >= cl.active[0] && t < cl.active[1]) || sumClients;
          var box = el['c' + i], link = el['l' + i];
          box.style.opacity = fade(cl.appearAt);
          box.style.borderColor = active ? BLUE : HAIR;
          box.style.background = active ? '#eef0fe' : '#f3f4fb';
          link.style.opacity = t < cl.link.startAt ? 0 : (t < cl.link.upAt ? 0.35 : 1);
          link.style.background = active ? BLUE : '#b7c1f5';
          if (t >= cl.link.upAt) up++;
        });
        var sv = c.server, px = c.proxy;
        var inUse = inAny(sv.inUse, t);
        var processing = inAny(px.processing, t);
        var hot = inUse || processing || sumServer || inAny(sv.highlight, t);
        el.px.style.opacity = fade(px.appearAt);
        el.px.style.borderColor = processing ? accent : NAVY;
        el.pill.style.background = (processing || inAny(px.profileHighlight, t)) ? '#fcf4e4' : '#eef0fe';
        el.idle.textContent = t >= px.idleFrom ? (inUse ? 'idle: 0' : 'idle: 1') : '';
        el.sv.style.opacity = fade(sv.appearAt);
        el.sv.style.borderColor = hot ? accent : HAIR;
        el.sl.style.opacity = t < sv.link.startAt ? 0 : (t < sv.link.upAt ? 0.35 : 1);
        el.sl.style.background = (inUse || sumServer) ? accent : '#e3a08c';
        el.note.textContent = inUse ? sv.noteBusy : sv.noteIdle;
        el.note.style.opacity = (t >= sv.noteFrom || inUse) ? 1 : 0;
        /* The status light tracks the work the appliance is doing, and the ports track the
           connections either side of it: both read from values already computed above, so no
           timing, highlight or packet behaviour changes. */
        el.led.style.background = processing ? accent : (up || t >= sv.link.upAt ? BLUE : '#b7c1f5');
        var serverUp = t >= sv.link.upAt ? 1 : 0;
        for (var q = 0; q < PORTS; q++) {
          var lit = q < HALF ? q < Math.min(up, HALF) : (q - HALF) < serverUp;
          var pcol = q < HALF ? BLUE : accent;
          var pt = el['pt' + q];
          pt.style.background = lit ? pcol : '#fff';
          pt.style.borderColor = lit ? pcol : '#b7c1f5';
        }

        el.lc.style.opacity = el.ls.style.opacity = fade(c.labels.showAt);
        el.lc.textContent = c.labels.client + ' \u00b7 ' + up + ' TCP';
        el.ls.textContent = c.labels.server + ' \u00b7 ' + (t >= sv.link.upAt ? 1 : 0) + ' TCP';

        var shown = false;
        for (var i = 0; i < c.packets.length; i++) {
          var p = c.packets[i];
          if (t >= p.start && t < p.end) {
            var f = (t - p.start) / (p.end - p.start);
            f = f < 0.5 ? 2 * f * f : 1 - Math.pow(-2 * f + 2, 2) / 2;
            var onServer = p.link === 'server';
            var a = onServer ? SV0 : CL0, b = onServer ? SV1 : CL1;
            var x0 = p.dir === 'in' ? a : b, x1 = p.dir === 'in' ? b : a;
            var y = onServer ? serverY : tops[index[p.link]] + 26;
            var col = onServer ? accent : BLUE;
            el.pk.style.left = (x0 + (x1 - x0) * f).toFixed(1) + 'px';
            el.pk.style.top = y + 'px';
            el.pk.style.background = col;
            el.pkl.style.left = ((a + b) / 2) + 'px';
            el.pkl.style.top = (y - 22) + 'px';
            el.pkl.style.color = col;
            el.pkl.textContent = p.label;
            shown = true;
            break;
          }
        }
        el.pk.style.opacity = el.pkl.style.opacity = shown ? 1 : 0;

        var cap = c.captions[0];
        for (var j = 0; j < c.captions.length; j++) if (t >= c.captions[j].at) cap = c.captions[j];
        var part = 1;
        for (var k = 0; k < c.parts.length; k++) if (t >= c.parts[k]) part = k + 1;
        if (cap !== lastCaption) {
          lastCaption = cap;
          capS.textContent = cap.text;
        }
        capB.textContent = 'Part ' + part + ' of ' + c.parts.length + '.';
        el.cap.style.opacity = showCaptions ? 1 : 0;
      }

      return {
        duration: c.duration,
        render: render,
        setCaptions: function (on) { showCaptions = on; el.cap.style.opacity = on ? 1 : 0; },
        destroy: function () { window.removeEventListener('resize', fit); }
      };
    }
  };
})();
