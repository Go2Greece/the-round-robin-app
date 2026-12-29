/* Template: state-timeline
   A watcher at the top, the things it watches as rows beneath it, and for each row a timeline
   of events, a band showing when it was out of service, and a bar for the clock that decides
   the change. For a lesson whose subject is a thing's state over time rather than an exchange
   between parties.

   It is called state-timeline and not monitor-state on purpose. Named for the health monitor
   it was first drawn for, it would have been one lesson pretending to be a template; named for
   its shape it also draws a certificate approaching expiry, a persistence record ageing out, an
   HA pair failing over, a BGP peer flapping, a DHCP lease and an idle connection timing out.
   The test a new template has to pass is whether you can say what it draws without naming the
   technology. Every word the viewer reads is therefore content, not code: the state labels and
   the clock's name come from the lesson.

   It exists because sequence-ladder could not draw it. A ladder shows who said what to whom;
   it has no notion of a party's state, so "marked down" had to be drawn as an arrow to the
   member, which says something that does not happen. Here a member has a state, and the thing
   that changes is the member.

   Everything it draws comes from the insight document's "content" object. Drawn on a 378 x 420
   stage that is scaled to the width of the screen. */
(function () {
  'use strict';
  var RR = window.RR;
  var W = 378, H = 420;
  var UP = '#1f9d55', HAIR = '#dfe3ec', NAVY = '#252959', MUTE = '#6b7488';

  function clamp(v) { return v < 0 ? 0 : v > 1 ? 1 : v; }

  RR.templates['state-timeline'] = {
    mount: function (frame, c) {
      var DOWN = getComputedStyle(document.documentElement).getPropertyValue('--accent').trim() || '#C8401A';

      var members = c.members;
      var stage = document.createElement('div');
      stage.className = 'stage st-stage';
      stage.style.width = W + 'px';
      stage.style.height = H + 'px';

      /* Rows are inset from the stage so nothing sits against the container's edge, and the
         timeline starts clear of the longest member name. */
      var PAD = 16;
      var ROW_X = PAD, ROW_W = W - PAD * 2;
      var TL_X = ROW_X + 100, TL_W = ROW_W - 100 - 10;
      var TOP = 58;

      /* Three members at 84px fill the stage; four need to be tighter to leave room for the
         axis and the caption, so the row height is computed rather than fixed. */
      var AXIS_Y = 316;
      var rowH = Math.min(84, (AXIS_Y - TOP - 8) / members.length);

      function at(sec) { return TL_X + (sec / c.duration) * TL_W; }

      /* The words on screen belong to the lesson. UP and DOWN suit a pool member; a
         certificate lesson says VALID and EXPIRED, and a lease says ACTIVE and RELEASED. */
      var labels = c.labels || {};
      var labelOn = labels.on || 'UP';
      var labelOff = labels.off || 'DOWN';
      var clockName = labels.clock || 'timeout';

      var el = {};
      function add(cls, parent) {
        var d = document.createElement('div');
        d.className = cls;
        (parent || stage).appendChild(d);
        return d;
      }

      /* ---- the monitor doing the asking ------------------------------------------------ */
      var mon = add('st-monitor');
      mon.style.cssText += 'left:' + ROW_X + 'px;top:14px;width:' + ROW_W + 'px;';
      var monName = add('st-monitor-name', mon);
      monName.textContent = c.monitor.name;
      if (c.monitor.note) { add('st-monitor-note', mon).textContent = c.monitor.note; }

      /* ---- one row per member ---------------------------------------------------------- */
      members.forEach(function (m, i) {
        var y = TOP + i * rowH;
        var row = add('st-row');
        row.style.cssText += 'left:' + ROW_X + 'px;top:' + y + 'px;width:' + ROW_W + 'px;height:' + (rowH - 8) + 'px;';
        el['row' + i] = row;

        el['dot' + i] = add('st-dot', row);
        el['name' + i] = add('st-name', row);
        el['name' + i].textContent = m.name;
        if (m.address) { add('st-addr', row).textContent = m.address; }
        el['state' + i] = add('st-state', row);

        /* The band is drawn before the ticks so the ticks stay readable over it. */
        el['band' + i] = add('st-band', row);
        el['bandlab' + i] = add('st-bandlab', row);

        add('st-lane', row);

        /* A tick per probe: solid and green for a reply, hollow and red for silence. Each is
           positioned once here and only its opacity changes as the animation runs, so nothing
           is laid out on every frame. */
        el['ticks' + i] = m.probes.map(function (p) {
          var t = add('st-tick' + (p.ok ? '' : ' st-tick-miss'), row);
          t.style.left = (at(p.at) - ROW_X - 2) + 'px';
          return t;
        });

        add('st-clocklab', row).textContent = clockName;
        el['track' + i] = add('st-track', row);
        el['track' + i].style.cssText += 'left:' + (TL_X - ROW_X + 32) + 'px;width:' + (TL_W - 32) + 'px;';
        el['fill' + i] = add('st-fill', el['track' + i]);
      });

      /* ---- time axis ------------------------------------------------------------------- */
      var axis = add('st-axis');
      axis.style.cssText += 'left:' + TL_X + 'px;top:' + AXIS_Y + 'px;width:' + TL_W + 'px;';
      var ticks = 4;
      for (var k = 0; k <= ticks; k++) {
        var sec = Math.round(c.duration * k / ticks);
        var lab = add('st-axislab', stage);
        lab.style.left = (at(sec) - 14) + 'px';
        lab.style.top = (AXIS_Y + 4) + 'px';
        lab.textContent = sec + 's';
      }

      el.cap = add('st-cap');

      frame.innerHTML = '';
      frame.appendChild(stage);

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

      /* Where a member's state is at a given second. A member is down inside any of its down
         windows; a window with no "to" has not ended by the time the lesson does. */
      function isDown(m, t) {
        return (m.down || []).some(function (d) {
          return t >= d.from && (d.to == null || t < d.to);
        });
      }

      /* The clock: time since the last reply, as a fraction of the timeout. It is the whole
         point of this template, so it is computed from the probes rather than authored. */
      function clock(m, t) {
        var last = null;
        m.probes.forEach(function (p) { if (p.ok && p.at <= t) last = p.at; });
        if (last === null) return 0;
        return clamp((t - last) / (c.clockSeconds || 16));
      }

      /* When this member last failed to answer, or -1. */
      function lastMiss(m, t) {
        var last = -1;
        m.probes.forEach(function (p) { if (!p.ok && p.at <= t) last = p.at; });
        return last;
      }

      function render(t) {
        members.forEach(function (m, i) {
          var down = isDown(m, t);
          var colour = down ? DOWN : UP;

          el['dot' + i].style.background = colour;
          el['state' + i].textContent = down ? labelOff : labelOn;
          el['state' + i].style.color = colour;
          el['row' + i].style.borderColor = down ? DOWN : HAIR;

          /* The band grows with the clock rather than appearing whole, so the viewer sees how
             long the member has been out, not just that it was. */
          var win = (m.down || []).filter(function (d) { return t >= d.from; })[0];
          var band = el['band' + i], lab = el['bandlab' + i];
          if (win) {
            var end = Math.min(t, win.to == null ? c.duration : win.to);
            /* .13, not 1: the band is a wash the ticks stay readable over. Setting it to 1
               here overrode the CSS and painted a solid block across the probes. */
            band.style.opacity = 0.13;
            band.style.left = (at(win.from) - ROW_X) + 'px';
            band.style.width = Math.max(0, at(end) - at(win.from)) + 'px';
            band.style.background = DOWN;
            lab.style.opacity = (t - win.from) > 1 ? 1 : 0;
            lab.style.left = (at(win.from) - ROW_X) + 'px';
            lab.style.color = DOWN;
            lab.textContent = win.label || 'no new connections';
          } else {
            band.style.opacity = 0;
            lab.style.opacity = 0;
          }

          m.probes.forEach(function (p, j) {
            el['ticks' + i][j].style.opacity = t >= p.at ? 1 : 0;
          });

          /* The bar is the clock, and its colour is the warning. It only turns red once the
             member has actually missed a probe, so a healthy member at the far end of its
             interval stays green instead of looking like it is about to fail. */
          var f = clock(m, t);
          var missing = m.probes.some(function (p) { return !p.ok && p.at <= t; }) &&
                        !m.probes.some(function (p) { return p.ok && p.at <= t && p.at > lastMiss(m, t); });
          el['fill' + i].style.width = (f * 100) + '%';
          el['fill' + i].style.background = (down || missing) ? DOWN : UP;
        });

        if (showCaptions) {
          var text = '', part = 0;
          c.captions.forEach(function (cap) { if (t >= cap.at) text = cap.text; });
          (c.parts || []).forEach(function (p, i) { if (t >= p) part = i + 1; });
          var total = (c.parts || []).length;
          el.cap.innerHTML = total > 1
            ? '<b>Part ' + part + ' of ' + total + '.</b> ' + text
            : text;
        }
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
