/* Template: sequence-ladder
   Two to four parties across the top, a lifeline down from each, and messages that step down the
   page between them in order. For an exchange where the order of the steps is the lesson: a SAML
   login, a TLS handshake, an OAuth code flow, Kerberos.

   Everything it draws comes from the insight document's "content" object. Drawn on a 378 x 420
   stage that is scaled to the width of the screen. */
(function () {
  'use strict';
  var RR = window.RR;
  var W = 378, H = 420;
  var BLUE = '#4b61e9', HAIR = '#dce0f2', NAVY = '#252959', GREY = '#b7c1f5';
  var TOP = 62;            /* where the lifelines start, under the party boxes */
  var BOTTOM = 318;        /* where they stop, above the caption */

  function clamp(v) { return v < 0 ? 0 : v > 1 ? 1 : v; }
  function ease(f) { return f < 0.5 ? 2 * f * f : 1 - Math.pow(-2 * f + 2, 2) / 2; }

  RR.templates['sequence-ladder'] = {
    mount: function (frame, c) {
      var accent = getComputedStyle(document.documentElement).getPropertyValue('--accent').trim() || '#C8401A';
      /* Lanes are spread evenly, and a message's arrow runs between two lane centres. */
      var lanes = c.lanes;
      var stage = document.createElement('div');
      /* Four or five parties leave each one about 70px of width, where the type that suits three
         no longer fits: "a.root-servers.net" wrapped to two lines and made its box taller than
         its neighbours, so the row of parties no longer lined up. Tight mode drops the type a
         step rather than truncating the name, which is usually the part worth reading. */
      stage.className = 'stage' + (lanes.length >= 4 ? ' sq-tight' : '');
      stage.style.width = W + 'px';
      stage.style.height = H + 'px';

      var n = lanes.length;
      var pad = 10, usable = W - pad * 2, laneW = usable / n;
      var centre = lanes.map(function (_, i) { return pad + laneW * i + laneW / 2; });

      /* Rows step down the page, one per message, spaced to fill the ladder however many
         there are: four messages breathe, eight are tight but legible. */
      var m = c.messages.length;
      var span = BOTTOM - TOP - 24;
      var rowGap = m > 1 ? span / (m - 1) : 0;
      var rowY = c.messages.map(function (_, i) { return TOP + 24 + (m > 1 ? i * rowGap : span / 2); });

      var html = '';
      lanes.forEach(function (ln, i) {
        var boxW = Math.min(laneW - 6, 118);
        html += '<div class="sq-party" data-k="p' + i + '" style="left:' + (centre[i] - boxW / 2) +
          'px;top:6px;width:' + boxW + 'px"><b>' + RR.esc(ln.name) + '</b>' +
          (ln.note ? '<span>' + RR.esc(ln.note) + '</span>' : '') + '</div>' +
          '<div class="sq-life" data-k="f' + i + '" style="left:' + (centre[i] - 1) + 'px;top:' +
          TOP + 'px;height:' + (BOTTOM - TOP) + 'px"></div>';
      });

      c.messages.forEach(function (msg, i) {
        html += '<div class="sq-row" data-k="r' + i + '"><div class="sq-line" data-k="n' + i + '"></div>' +
          '<div class="sq-head" data-k="h' + i + '"></div>' +
          '<div class="sq-lab" data-k="b' + i + '"><i></i></div>' +
          '<div class="sq-dot" data-k="d' + i + '"></div></div>';
      });

      html += '<div class="sq-note" data-k="note"></div>' +
        '<div class="cf-cap caption" data-k="cap"><b></b> <span></span></div>';
      stage.innerHTML = html;
      frame.appendChild(stage);

      var el = {};
      Array.prototype.forEach.call(stage.querySelectorAll('[data-k]'), function (node) {
        el[node.getAttribute('data-k')] = node;
      });
      var capB = el.cap.querySelector('b'), capS = el.cap.querySelector('span');
      /* The label text sits in its own element so it can carry a background: a label crossing a
         dashed lifeline is hard to read without one, and backing the whole row would wipe the
         lifelines out either side of the words. */
      var labText = c.messages.map(function (_, i) { return el['b' + i].querySelector('i'); });

      var index = {};
      lanes.forEach(function (ln, i) { index[ln.id] = i; });

      /* Each message's geometry never changes, so it is worked out once rather than every frame. */
      var geo = c.messages.map(function (msg, i) {
        var a = centre[index[msg.from]], b = centre[index[msg.to]];
        var right = b > a;
        return {
          x: Math.min(a, b), w: Math.abs(b - a), y: rowY[i],
          from: a, to: b, right: right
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

      var showCaptions = true;
      var lastCaption = null;

      function render(t) {
        var fade = function (t0) { return clamp((t - t0) / 0.6); };

        /* A party lights up while it is sending or receiving. */
        var busy = {};
        c.messages.forEach(function (msg, i) {
          if (t >= msg.at && t < msg.settleAt) { busy[msg.from] = true; busy[msg.to] = true; }
        });
        lanes.forEach(function (ln, i) {
          var on = busy[ln.id];
          el['p' + i].style.opacity = fade(ln.appearAt != null ? ln.appearAt : 0);
          el['p' + i].style.borderColor = on ? BLUE : HAIR;
          el['p' + i].style.background = on ? '#eef0fe' : '#f3f4fb';
          el['f' + i].style.opacity = fade(ln.appearAt != null ? ln.appearAt : 0) * 0.9;
        });

        var noteText = '', noteY = 0, anyNote = false;

        c.messages.forEach(function (msg, i) {
          var g = geo[i];
          var line = el['n' + i], head = el['h' + i], lab = el['b' + i], dot = el['d' + i];
          var started = t >= msg.at, done = t >= msg.settleAt;
          var live = started && !done;
          var col = msg.emphasis ? accent : (done ? GREY : BLUE);

          if (!started) {
            line.style.opacity = head.style.opacity = lab.style.opacity = dot.style.opacity = 0;
            return;
          }

          /* The line draws itself from the sender towards the receiver, then stays. */
          var f = live ? ease((t - msg.at) / (msg.settleAt - msg.at)) : 1;
          var drawn = g.w * f;
          line.style.opacity = 1;
          line.style.top = g.y + 'px';
          line.style.height = '2px';
          line.style.background = col;
          line.style.left = (g.right ? g.x : g.x + g.w - drawn) + 'px';
          line.style.width = drawn.toFixed(1) + 'px';

          head.style.opacity = f > 0.92 ? 1 : 0;
          head.style.top = (g.y - 3) + 'px';
          head.style.left = (g.to + (g.right ? -7 : 1)) + 'px';
          head.style.borderLeftColor = g.right ? col : 'transparent';
          head.style.borderRightColor = g.right ? 'transparent' : col;

          /* The label is centred on the arrow and given more room than the arrow itself, because
             a short hop between two adjacent parties carries just as long a name as a long one:
             confined to its own span, "302 + SAML AuthnRequest" truncated to nothing useful. It is
             kept inside the stage so a label near an edge does not run off it. */
          var labW = Math.max(g.w, 150);
          var labX = g.x + g.w / 2 - labW / 2;
          if (labX < 4) labX = 4;
          if (labX + labW > W - 4) labX = W - 4 - labW;
          lab.style.opacity = done ? 0.55 : 1;
          lab.style.top = (g.y - 15) + 'px';
          lab.style.left = labX + 'px';
          lab.style.width = labW + 'px';
          lab.style.color = col;
          lab.style.textAlign = 'center';
          labText[i].textContent = msg.label;

          /* The travelling dot, only while the message is in flight. */
          dot.style.opacity = live ? 1 : 0;
          if (live) {
            dot.style.left = (g.from + (g.to - g.from) * f - 3).toFixed(1) + 'px';
            dot.style.top = (g.y - 2) + 'px';
            dot.style.background = col;
          }

          if (msg.note && t >= msg.at && (!msg.noteUntil || t < msg.noteUntil)) {
            noteText = msg.note; noteY = g.y + 8; anyNote = true;
          }
        });

        el.note.textContent = noteText;
        el.note.style.opacity = anyNote ? 1 : 0;
        el.note.style.top = noteY + 'px';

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
