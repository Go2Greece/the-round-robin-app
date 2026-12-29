/* Template: hub-and-spokes
   One or two parties on the left, the right-hand one acting as the hub, and two to four servers
   stacked down the right, equally spaced. Timed exchanges run between the hub and each server in
   turn: a question out, an answer back, each numbered in the order it happens.

   This is the conventional shape for anything where one device does the asking and several
   independent servers answer in turn: DNS resolution from the root down, a BIG-IP monitoring its
   pool members, APM against several AAA servers. A sequence ladder can express the same events
   but reads as a wall of parallel lines; here the servers hold still and the work fans out to
   them, which is how the picture is drawn on a whiteboard.

   Everything it draws comes from the insight document's "content" object. Drawn on a 378 x 400
   stage that is scaled to the width of the screen. */
(function () {
  'use strict';
  var RR = window.RR;
  var W = 378, H = 400;
  var BLUE = '#4b61e9', HAIR = '#dce0f2', NAVY = '#252959', GREY = '#b7c1f5';

  /* The geometry is fixed rather than computed from the content, because the whole point of the
     layout is that the servers sit in a steady column while the exchanges move. */
  var SPOKE_X = 258, SPOKE_W = 110, SPOKE_H = 50;
  var TOP = 12, SPAN = 258;          /* the band the spokes are spread down */
  /* The gap between the far party and the hub has to hold a step badge, so it is a real gap and
     not a hairline: at 8px the number sat half under both boxes. The spokes are narrower than
     they first were, which buys the fan of wires its room without the stage growing. */
  var HUB_X = 108, HUB_W = 84;
  var FAR_X = 4, FAR_W = 72;

  function clamp(v) { return v < 0 ? 0 : v > 1 ? 1 : v; }
  function ease(f) { return f < 0.5 ? 2 * f * f : 1 - Math.pow(-2 * f + 2, 2) / 2; }

  RR.templates['hub-and-spokes'] = {
    mount: function (frame, c) {
      var accent = getComputedStyle(document.documentElement).getPropertyValue('--accent').trim() || '#C8401A';
      var stage = document.createElement('div');
      stage.className = 'stage';
      stage.style.width = W + 'px';
      stage.style.height = H + 'px';

      var spokes = c.spokes, sn = spokes.length;
      var spokeTop = spokes.map(function (_, i) {
        return sn > 1 ? TOP + i * ((SPAN - SPOKE_H) / (sn - 1)) : TOP + (SPAN - SPOKE_H) / 2;
      });
      var midY = TOP + SPAN / 2;

      /* The hub is the left party that does the asking. A second party, further left, is whoever
         set it off: the client that asked once and then waits. */
      var hub = c.hub, far = c.far || null;
      /* Tall enough for two wrapped lines of name over two of note WITH their descenders: at
         58px the box clipped the tail of the g in "walking", which reads as a rendering fault
         rather than a tight box. */
      var hubH = 74, farH = 52;
      var hubTop = midY - hubH / 2, farTop = midY - farH / 2;

      var node = {};
      node[hub.id] = { x: HUB_X, w: HUB_W, y: hubTop, h: hubH };
      spokes.forEach(function (s, i) {
        node[s.id] = { x: SPOKE_X, w: SPOKE_W, y: spokeTop[i], h: SPOKE_H };
      });
      if (far) node[far.id] = { x: FAR_X, w: FAR_W, y: farTop, h: farH };

      var html = '';
      if (far) {
        html += '<div class="hs-box" data-k="far" style="left:' + FAR_X + 'px;top:' + farTop +
          'px;width:' + FAR_W + 'px;height:' + farH + 'px"><b>' + RR.esc(far.name) + '</b>' +
          (far.note ? '<span>' + RR.esc(far.note) + '</span>' : '') + '</div>';
      }
      html += '<div class="hs-box hs-hub" data-k="hub" style="left:' + HUB_X + 'px;top:' + hubTop +
        'px;width:' + HUB_W + 'px;height:' + hubH + 'px"><b>' + RR.esc(hub.name) + '</b>' +
        (hub.note ? '<span>' + RR.esc(hub.note) + '</span>' : '') + '</div>';
      spokes.forEach(function (s, i) {
        html += '<div class="hs-box" data-k="s' + i + '" style="left:' + SPOKE_X + 'px;top:' +
          spokeTop[i] + 'px;width:' + SPOKE_W + 'px;height:' + SPOKE_H + 'px"><b>' +
          RR.esc(s.name) + '</b>' + (s.note ? '<span>' + RR.esc(s.note) + '</span>' : '') + '</div>';
      });
      c.messages.forEach(function (_, i) {
        html += '<div class="hs-wire" data-k="w' + i + '"></div>' +
          '<div class="hs-head" data-k="h' + i + '"></div>' +
          '<div class="hs-dot" data-k="d' + i + '"></div>' +
          '<div class="hs-step" data-k="n' + i + '"></div>';
      });
      html += '<div class="hs-lab" data-k="lab"><i></i></div>' +
        '<div class="hs-note" data-k="note"></div>' +
        '<div class="cf-cap caption" data-k="cap"><b></b> <span></span></div>';
      stage.innerHTML = html;
      frame.appendChild(stage);

      var el = {};
      Array.prototype.forEach.call(stage.querySelectorAll('[data-k]'), function (nd) {
        el[nd.getAttribute('data-k')] = nd;
      });
      var capB = el.cap.querySelector('b'), capS = el.cap.querySelector('span');
      var labText = el.lab.querySelector('i');

      /* A wire runs from the right edge of the left-hand box to the left edge of the right-hand
         one, at each box's vertical centre, so it meets both boxes rather than crossing them. */
      var geo = c.messages.map(function (m) {
        var A = node[m.from], B = node[m.to];
        var leftNode = A.x < B.x ? A : B, rightNode = A.x < B.x ? B : A;
        var x1 = leftNode.x + leftNode.w, y1 = leftNode.y + leftNode.h / 2;
        var x2 = rightNode.x, y2 = rightNode.y + rightNode.h / 2;
        var dx = x2 - x1, dy = y2 - y1;
        var rad = Math.atan2(dy, dx);
        /* The step badge is pushed off its own wire at a right angle, because sitting on the
           line the number is unreadable: the wire runs straight through the digit. The push is
           away from the middle of the diagram, so the three wires leaving the hub throw their
           badges into the empty wedges rather than all into the same one. */
        var nx = Math.sin(rad), ny = -Math.cos(rad);
        var here = (y1 + y2) / 2;
        var want = here < midY + 1 ? -1 : 1;
        if ((ny < 0 ? -1 : 1) !== want) { nx = -nx; ny = -ny; }
        /* A question and its answer share one wire, so their badges share one line and collide
           on a short hop: 1 and 8 sat on top of each other between the client and the resolver.
           The question's badge goes one side, the answer's the other, which separates every
           pair at once and reads as out-and-back rather than as two numbers in a heap. */
        if (node[m.from].x >= node[m.to].x) { nx = -nx; ny = -ny; }
        return {
          x1: x1, y1: y1, x2: x2, y2: y2,
          len: Math.sqrt(dx * dx + dy * dy),
          angle: rad * 180 / Math.PI,
          nx: nx, ny: ny,
          outward: node[m.from].x < node[m.to].x
        };
      });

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

      var showCaptions = true, lastCaption = null;

      function render(t) {
        var fade = function (t0) { return clamp((t - (t0 == null ? 0 : t0)) / 0.6); };

        var busy = {}, live = null, liveIdx = -1;
        c.messages.forEach(function (m, i) {
          if (t >= m.at && t < m.settleAt) { busy[m.from] = true; busy[m.to] = true; live = m; liveIdx = i; }
        });

        function paintBox(key, def, on) {
          var b = el[key];
          b.style.opacity = fade(def.appearAt);
          b.style.borderColor = on ? BLUE : HAIR;
          b.style.background = on ? '#eef0fe' : '#f3f4fb';
        }
        if (far) paintBox('far', far, busy[far.id]);
        paintBox('hub', hub, busy[hub.id]);
        spokes.forEach(function (s, i) { paintBox('s' + i, s, busy[s.id]); });

        c.messages.forEach(function (m, i) {
          var g = geo[i];
          var wire = el['w' + i], head = el['h' + i], dot = el['d' + i], step = el['n' + i];
          var started = t >= m.at, done = t >= m.settleAt, running = started && !done;
          var col = m.emphasis ? accent : (done ? GREY : BLUE);

          if (!started) {
            wire.style.opacity = head.style.opacity = dot.style.opacity = step.style.opacity = 0;
            return;
          }
          var f = running ? ease((t - m.at) / (m.settleAt - m.at)) : 1;

          /* One rotated strip is the wire. It always hangs off the left-hand anchor and is
             rotated about that point; growing it the other way is done by sliding it ALONG its
             own rotated axis, not by moving its left edge in page space. Moving the left edge
             was the first attempt and it sent every reply off at the wrong angle, straight
             through the box it was supposed to be leaving. */
          wire.style.opacity = done ? 0.5 : 1;
          wire.style.left = g.x1 + 'px';
          wire.style.top = (g.y1 - 1) + 'px';
          wire.style.width = (g.len * f).toFixed(1) + 'px';
          wire.style.background = col;
          wire.style.transformOrigin = '0 50%';
          wire.style.transform = g.outward
            ? 'rotate(' + g.angle + 'deg)'
            : 'rotate(' + g.angle + 'deg) translateX(' + (g.len * (1 - f)).toFixed(1) + 'px)';

          var tipX = g.outward ? g.x2 : g.x1, tipY = g.outward ? g.y2 : g.y1;
          head.style.opacity = f > 0.9 ? (done ? 0.5 : 1) : 0;
          head.style.left = (tipX - (g.outward ? 7 : 0)) + 'px';
          head.style.top = (tipY - 4) + 'px';
          head.style.borderLeftColor = g.outward ? col : 'transparent';
          head.style.borderRightColor = g.outward ? 'transparent' : col;

          dot.style.opacity = running ? 1 : 0;
          if (running) {
            var px = g.outward ? g.x1 + (g.x2 - g.x1) * f : g.x2 + (g.x1 - g.x2) * f;
            var py = g.outward ? g.y1 + (g.y2 - g.y1) * f : g.y2 + (g.y1 - g.y2) * f;
            dot.style.left = (px - 3.5) + 'px';
            dot.style.top = (py - 3.5) + 'px';
            dot.style.background = col;
          }

          /* The step number sits on the wire, a third of the way along from the sender, where it
             is clear of both boxes however steep the line. */
          if (m.step) {
            step.style.opacity = done ? 0.5 : 1;
            var at = g.outward ? 0.34 : 0.66, off = 11;
            step.style.left = (g.x1 + (g.x2 - g.x1) * at + g.nx * off - 7) + 'px';
            step.style.top = (g.y1 + (g.y2 - g.y1) * at + g.ny * off - 7) + 'px';
            step.style.borderColor = col;
            step.style.color = col;
            step.textContent = m.step;
          } else {
            step.style.opacity = 0;
          }
        });

        /* One label at a time, under the diagram, because a label on every diagonal wire would
           collide with the next. The caption carries the teaching; this names the packet. */
        if (live) {
          labText.textContent = live.label;
          el.lab.style.opacity = 1;
          el.lab.style.color = live.emphasis ? accent : NAVY;
        } else {
          el.lab.style.opacity = 0;
        }

        var noteText = '';
        c.messages.forEach(function (m) {
          if (m.note && t >= m.at && (!m.noteUntil || t < m.noteUntil)) noteText = m.note;
        });
        el.note.textContent = noteText;
        el.note.style.opacity = noteText ? 1 : 0;

        var cap = c.captions[0];
        for (var j = 0; j < c.captions.length; j++) if (t >= c.captions[j].at) cap = c.captions[j];
        var part = 1;
        for (var k = 0; k < c.parts.length; k++) if (t >= c.parts[k]) part = k + 1;
        if (cap !== lastCaption) { lastCaption = cap; capS.textContent = cap.text; }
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
