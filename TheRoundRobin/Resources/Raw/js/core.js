/* The Round Robin: shared core. Namespace, icons, in-memory state and the playback control. */
(function () {
  'use strict';
  var RR = window.RR = {
    data: { insights: {}, today: {}, library: [], alerts: [], account: {}, legal: {} },
    templates: {},
    views: {}
  };

  RR.esc = function (s) {
    return String(s == null ? '' : s).replace(/[&<>"]/g, function (c) {
      return { '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' }[c];
    });
  };
  /* Body text may mark code with `backticks`. */
  RR.rich = function (s) {
    return RR.esc(s).replace(/`([^`]+)`/g, '<code>$1</code>');
  };

  var S = 'fill="none" stroke="currentColor" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"';
  function svg(size, sw, body, extra) {
    return '<svg width="' + size + '" height="' + size + '" viewBox="0 0 24 24" ' + S + ' stroke-width="' + sw + '"' + (extra || '') + '>' + body + '</svg>';
  }
  var BM = '<path d="M6.5 3.5h11v17L12 16.5 6.5 20.5Z"></path>';
  RR.icon = {
    logo: '<svg width="26" height="26" viewBox="0 0 32 32" role="img" aria-label="The Round Robin logo" style="display:block;flex:none">' +
      '<path d="M3 19 L10 16 L11 22 Z" fill="#4a3d36"></path><ellipse cx="16" cy="17" rx="10" ry="9" fill="#6e5b4e"></ellipse>' +
      '<ellipse cx="17" cy="21.5" rx="7" ry="4.5" fill="#f1ece6"></ellipse>' +
      '<path d="M17 9.5 C22.5 8.5 26 12 26 16 C26 20.5 22.5 23.5 18.5 22.5 C15.5 21.5 14 18.5 14 15.5 C14 12.5 15 10.2 17 9.5 Z" fill="#e2552b"></path>' +
      '<circle cx="21.2" cy="13.2" r="1.3" fill="#1b1e33"></circle><path d="M25.6 13.6 L30 15 L25.6 16.6 Z" fill="#252959"></path>' +
      '<path d="M15 25.5 V29.5 M19 25.5 V29.5" stroke="#252959" stroke-width="1.4" stroke-linecap="round" fill="none"></path></svg>',
    bell: svg(22, 1.7, '<path d="M6 9a6 6 0 0 1 12 0c0 6 2.5 7.5 2.5 7.5h-17S6 15 6 9Z"></path><path d="M10 20a2.2 2.2 0 0 0 4 0"></path>'),
    bellOn: svg(22, 1.7, '<path d="M6 9a6 6 0 0 1 12 0c0 6 2.5 7.5 2.5 7.5h-17S6 15 6 9Z" fill="currentColor"></path><path d="M10 20a2.2 2.2 0 0 0 4 0"></path>'),
    back: svg(22, 1.8, '<path d="M14.5 5.5 8 12l6.5 6.5"></path>'),
    chevron: '<svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="#8a93b2" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true" style="flex:none"><path d="M9 5l7 7-7 7"></path></svg>',
    ext: '<svg width="15" height="15" viewBox="0 0 24 24" fill="none" stroke="#6b7391" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true" style="flex:none"><path d="M9 5h10v10M19 5 6 18"></path></svg>',
    bookmark: function (on, size) {
      return '<svg width="' + (size || 20) + '" height="' + (size || 20) + '" viewBox="0 0 24 24" fill="' + (on ? 'currentColor' : 'none') + '" stroke="currentColor" stroke-width="1.7" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">' + BM + '</svg>';
    },
    search: svg(18, 1.8, '<circle cx="11" cy="11" r="6.5"></circle><path d="M16 16l4.5 4.5"></path>', ' style="flex:none"'),
    searchBig: '<svg width="28" height="28" viewBox="0 0 24 24" fill="none" stroke="#6b7391" stroke-width="1.6" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><circle cx="11" cy="11" r="6.5"></circle><path d="M16 16l4.5 4.5"></path></svg>',
    bookmarkBig: '<svg width="28" height="28" viewBox="0 0 24 24" fill="none" stroke="#6b7391" stroke-width="1.6" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">' + BM + '</svg>',
    play: '<svg width="22" height="22" viewBox="0 0 24 24" aria-hidden="true"><path d="M8 5.5v13l10.5-6.5Z" fill="currentColor"></path></svg>',
    pause: '<svg width="22" height="22" viewBox="0 0 24 24" aria-hidden="true"><path d="M7.5 5.5h3v13h-3ZM13.5 5.5h3v13h-3Z" fill="currentColor"></path></svg>',
    replay: svg(22, 1.8, '<path d="M5 12a7 7 0 1 0 2.2-5.1"></path><path d="M5 4.5v4h4"></path>'),
    restart: svg(20, 1.7, '<path d="M5 12a7 7 0 1 0 2.2-5.1"></path><path d="M5 4.5v4h4"></path>'),
    sound: svg(22, 1.6, '<path d="M4 9.5h3.5L12 6v12l-4.5-3.5H4Z"></path><path d="M15.5 9a4 4 0 0 1 0 6M18 6.5a7.5 7.5 0 0 1 0 11"></path>'),
    soundOff: svg(22, 1.6, '<path d="M4 9.5h3.5L12 6v12l-4.5-3.5H4Z"></path><path d="M16 9.5l5 5M21 9.5l-5 5"></path>'),
    cc: svg(22, 1.6, '<rect x="3" y="5.5" width="18" height="13" rx="2.5"></rect><path d="M10.5 10.5a2 2 0 1 0 0 3M17 10.5a2 2 0 1 0 0 3"></path>'),
    shield: '<svg width="13" height="13" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true" style="flex:none"><path d="M12 3 5 6v5.5c0 4.5 3 7.8 7 9.500 4-1.700 7-5 7-9.500V6Z"></path></svg>',
    tick: '<svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="#252959" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M5 12.5l4.5 4.500L19 7.500"></path></svg>',
    tickSmall: '<svg width="12" height="12" viewBox="0 0 24 24" fill="none" stroke="#252959" stroke-width="3.5" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M5 12.5l4.5 4.500L19 7.500"></path></svg>',
    ok: '<svg width="28" height="28" viewBox="0 0 24 24" fill="none" stroke="#3d9a39" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><circle cx="12" cy="12" r="9"></circle><path d="M7.5 12.5l3 3 6-6.500"></path></svg>',
    navToday: svg(22, 1.7, '<rect x="4" y="5" width="16" height="15" rx="2.5"></rect><path d="M4 10h16M8.5 3v4M15.5 3v4"></path><circle cx="12" cy="15" r="1.4" fill="currentColor"></circle>'),
    navHistory: svg(22, 1.7, '<circle cx="12" cy="12" r="8.5"></circle><path d="M12 7.5V12l3 2"></path>'),
    navSaved: svg(22, 1.7, BM),
    navProfile: svg(22, 1.7, '<circle cx="12" cy="8.5" r="4"></circle><path d="M4.5 20.5c1-4 4-5.500 7.500-5.500s6.500 1.500 7.500 5.500"></path>')
  };

  /* In-memory state for this sample build. Nothing is saved between launches. */
  RR.state = {
    signedIn: false,
    sub: { status: 'none' },            /* none | trial | active */
    vendors: ['f5', 'netscaler', 'cloudflare'],
    saved: {},
    readAlerts: {},
    todayVendor: null,
    listVendor: 'all',
    query: '',
    alertTab: 'all',
    onboarding: null,
    vendorDraft: null,
    vendorsSaved: false,
    prefs: { days: [true, true, true, true, true, false, false], hour: 8, notify: true, format: 'video', narration: true, stickyDiagram: false }
  };

  RR.money = function (n) { return '\u20ac' + n.toFixed(2); };
  RR.vendorById = function (id) {
    var list = RR.data.account.vendorCatalogue || [];
    for (var i = 0; i < list.length; i++) if (list[i].id === id) return list[i];
    return null;
  };
  RR.price = function (count) {
    var p = RR.data.account.pricing;
    var extra = Math.max(0, count - p.includedVendors);
    return { extra: extra, extraCost: extra * p.additionalVendor, total: p.standard + extra * p.additionalVendor };
  };

  function clock(s) { s = Math.floor(s); return Math.floor(s / 60) + ':' + (s % 60 < 10 ? '0' : '') + (s % 60); }

  /* Playback control shared by every insight template.
     opts: duration (seconds), onTime(t), onCaptions(bool), autoplay (bool),
           muted (bool, from the Narration preference), onMute(bool) */
  RR.Player = function (opts) {
    var self = this;
    this.duration = opts.duration;
    this.t = 0;
    this.playing = false;
    this.captions = true;
    this.opts = opts;
    var el = this.el = document.createElement('div');
    el.className = 'player';
    el.innerHTML =
      '<button class="pp" aria-label="Play"></button>' +
      '<div class="seek" role="slider" tabindex="0" aria-label="Playback position" aria-valuemin="0" aria-valuemax="' + Math.round(opts.duration) + '">' +
      '<div class="track"></div><div class="fill"></div><div class="knob"></div></div>' +
      '<div class="time"></div>' +
      '<button class="sm rs" aria-label="Restart">' + RR.icon.restart + '</button>' +
      '<button class="sm snd" aria-label="Narration"></button>' +
      '<button class="sm ccb" aria-label="Captions" aria-pressed="true">' + RR.icon.cc + '</button>';
    this.pp = el.querySelector('.pp');
    this.seek = el.querySelector('.seek');
    this.fill = el.querySelector('.fill');
    this.knob = el.querySelector('.knob');
    this.time = el.querySelector('.time');
    this.ccb = el.querySelector('.ccb');
    this.snd = el.querySelector('.snd');
    this.muted = !!opts.muted;
    function paintSound() {
      self.snd.innerHTML = self.muted ? RR.icon.soundOff : RR.icon.sound;
      self.snd.classList.toggle('off', self.muted);
      self.snd.setAttribute('aria-pressed', String(!self.muted));
      self.snd.setAttribute('aria-label', self.muted ? 'Narration off' : 'Narration on');
    }
    paintSound();
    this.snd.addEventListener('click', function () {
      self.muted = !self.muted;
      paintSound();
      if (opts.onMute) opts.onMute(self.muted);
    });

    this.pp.addEventListener('click', function () {
      if (self.t >= self.duration) { self.t = 0; self.playing = true; }
      else self.playing = !self.playing;
      self.last = null;
      self.paint();
    });
    el.querySelector('.rs').addEventListener('click', function () { self.t = 0; self.playing = true; self.last = null; self.paint(); });
    this.ccb.addEventListener('click', function () {
      self.captions = !self.captions;
      self.ccb.classList.toggle('off', !self.captions);
      self.ccb.setAttribute('aria-pressed', String(self.captions));
      if (opts.onCaptions) opts.onCaptions(self.captions);
    });
    function seekTo(e) {
      var r = self.seek.getBoundingClientRect();
      if (r.width <= 0) return;
      var f = (e.clientX - r.left) / r.width;
      self.t = Math.max(0, Math.min(1, f)) * self.duration;
      if (self.audio) { try { self.audio.currentTime = self.t; } catch (x) { /* not seekable yet */ } }
      self.paint();
    }
    this.seek.addEventListener('pointerdown', function (e) {
      try { self.seek.setPointerCapture(e.pointerId); } catch (x) { /* older web views */ }
      seekTo(e);
    });
    this.seek.addEventListener('pointermove', function (e) { if (e.buttons & 1) seekTo(e); });
    this.seek.addEventListener('keydown', function (e) {
      if (e.key === 'ArrowRight') { self.t = Math.min(self.duration, self.t + 5); self.paint(); e.preventDefault(); }
      if (e.key === 'ArrowLeft') { self.t = Math.max(0, self.t - 5); self.paint(); e.preventDefault(); }
    });

    var reduce = false;
    try { reduce = window.matchMedia('(prefers-reduced-motion: reduce)').matches; } catch (x) { /* ignore */ }
    this.playing = opts.autoplay !== false && !reduce;

    // ---- narration -----------------------------------------------------------------------
    // Two clocks. The recording runs at the speed a person talks; the animation runs on the
    // timings the content describes, where a 16 second timeout really is 16 seconds. They are
    // not the same clock and neither can be stretched to fit the other: speeding the voice up
    // makes it sound wrong, and stretching the animation makes the numbers it teaches a lie.
    //
    // So the two are pinned together at named moments - anchors - and the time between them is
    // mapped straight across. The voice is what plays; the diagram follows it. Dwell on a point
    // for an extra four seconds and the animation waits with you, because the next anchor has
    // not arrived.
    //
    // Anchors are [{ audio: seconds-into-the-recording, animation: seconds-into-the-diagram }].
    // With none, or with no recording, this whole section is skipped and the player runs on its
    // own clock exactly as it always did.
    this.anchors = null;
    this.audio = null;
    if (opts.narration && opts.narration.url) {
      var given = (opts.narration.anchors || []).slice().sort(function (a, b) { return a.audio - b.audio; });
      // The start is pinned so a recording never maps off the front of the diagram - but pinned
      // to where the FIRST anchor says the diagram is, not to zero. Everything before that
      // anchor is the introduction: the narrator talks, the diagram holds still. Pinning it to
      // zero instead made the picture creep from the first frame up to the first anchor while
      // the introduction played, which is the one thing an introduction must not do.
      if (!given.length) given.unshift({ audio: 0, animation: 0 });
      else if (given[0].audio > 0) given.unshift({ audio: 0, animation: given[0].animation });
      this.anchors = given;

      this.audio = new Audio();
      this.audio.preload = 'auto';
      this.audio.src = opts.narration.url;
      this.narrationFailed = false;

      this.audio.addEventListener('error', function () {
        // A recording that will not load must not take the lesson with it: drop back to the
        // player's own clock rather than show a diagram that never moves.
        self.narrationFailed = true;
        self.anchors = null;
        self.audio = null;
        self.duration = opts.duration;
        if (opts.onNarration) opts.onNarration('failed');
      });
      this.audio.addEventListener('loadedmetadata', function () {
        if (isFinite(self.audio.duration) && self.audio.duration > 0) self.duration = self.audio.duration;
        if (opts.onNarration) opts.onNarration('ready');
        self.paint();
      });
      this.audio.addEventListener('ended', function () { self.playing = false; self.paint(); });
    }

    // Where the diagram should be, for a given moment in the recording. Straight-line between
    // the two anchors it falls between; beyond the last one it carries on at that same rate, so
    // a recording that runs past its last anchor does not freeze the picture.
    this.toAnimation = function (audioT) {
      var a = self.anchors;
      if (!a || !a.length) return audioT;
      if (audioT <= a[0].audio) return a[0].animation;
      for (var i = 1; i < a.length; i++) {
        if (audioT <= a[i].audio) {
          var span = a[i].audio - a[i - 1].audio;
          var f = span > 0 ? (audioT - a[i - 1].audio) / span : 1;
          return a[i - 1].animation + f * (a[i].animation - a[i - 1].animation);
        }
      }
      var last = a[a.length - 1];
      return Math.min(opts.duration, last.animation + (audioT - last.audio));
    };

    // The way back, for the scrub bar: drag to a moment in the diagram and the voice moves there.
    this.toAudio = function (animT) {
      var a = self.anchors;
      if (!a || !a.length) return animT;
      if (animT <= a[0].animation) return a[0].audio;
      for (var i = 1; i < a.length; i++) {
        if (animT <= a[i].animation) {
          var span = a[i].animation - a[i - 1].animation;
          var f = span > 0 ? (animT - a[i - 1].animation) / span : 1;
          return a[i - 1].audio + f * (a[i].audio - a[i - 1].audio);
        }
      }
      var last = a[a.length - 1];
      return last.audio + (animT - last.animation);
    };

    this.step = function (now) {
      if (self.dead) return;
      if (self.audio) {
        // The recording is the clock. Nothing is counted here; it is read.
        self.t = self.audio.currentTime;
        if (self.playing && self.audio.paused) { try { self.audio.play(); } catch (x) { /* ignore */ } }
        if (!self.playing && !self.audio.paused) self.audio.pause();
        self.paint();
      } else if (self.playing && self.last != null) {
        self.t += Math.min(0.1, (now - self.last) / 1000);
        if (self.t >= self.duration) { self.t = self.duration; self.playing = false; }
        self.paint();
      }
      self.last = now;
      self.raf = window.requestAnimationFrame(self.step);
    };

    // ---- stop talking to a closed phone --------------------------------------------------
    // step() is the only thing that ever pauses the recording, and it runs on
    // requestAnimationFrame, which the system stops firing the moment the view is hidden. So
    // closing the phone froze the diagram and left the voice running, and coming back jumped
    // the diagram to wherever the voice had got to, because the recording is the clock.
    //
    // Hidden means paused, and it stays paused: somebody who shut their phone did not ask to be
    // talked at again when they open it. The button shows play, so one tap carries on.
    function pauseForAbsence() {
      if (self.dead || !self.playing) return;
      self.playing = false;
      if (self.audio && !self.audio.paused) { try { self.audio.pause(); } catch (x) { /* ignore */ } }
      self.last = null;
      self.paint();
    }

    this.onVisibility = function () { if (document.hidden) pauseForAbsence(); };
    this.onAway = pauseForAbsence;

    document.addEventListener('visibilitychange', this.onVisibility);
    window.addEventListener('pagehide', this.onAway);

    // Losing the window to another window counts as away too - but only where this is the whole
    // window. In the Admin's preview the app runs in an iframe, and clicking the editor beside it
    // blurs that frame; pausing the preview every time the author touched the form would make the
    // tool useless. On the phone there is no frame, so this applies.
    this.framed = false;
    try { this.framed = window.top !== window.self; } catch (x) { this.framed = true; }
    if (!this.framed) window.addEventListener('blur', this.onAway);

    this.paint();
    this.raf = window.requestAnimationFrame(this.step);
  };
  RR.Player.prototype.paint = function () {
    var ended = this.t >= this.duration;
    var state = this.playing ? 'pause' : (ended ? 'replay' : 'play');
    if (state !== this.shown) {
      this.shown = state;
      this.pp.innerHTML = RR.icon[state];
      this.pp.setAttribute('aria-label', state === 'pause' ? 'Pause' : (state === 'replay' ? 'Restart' : 'Play'));
    }
    var pct = (this.t / this.duration * 100).toFixed(2) + '%';
    this.fill.style.width = pct;
    this.knob.style.left = pct;
    var text = clock(this.t) + ' / ' + clock(this.duration);
    if (text !== this.timeText) {
      this.timeText = text;
      this.time.textContent = text;
      this.seek.setAttribute('aria-valuenow', String(Math.floor(this.t)));
      this.seek.setAttribute('aria-valuetext', text);
    }
    // The diagram is told where the diagram should be, which is not where the recording is.
    this.opts.onTime(this.anchors ? this.toAnimation(this.t) : this.t);
  };
  RR.Player.prototype.destroy = function () {
    this.dead = true;
    if (this.raf) window.cancelAnimationFrame(this.raf);
    // These outlive the view they belong to, so a lesson opened and closed all day would leave a
    // listener per lesson, each holding a dead player.
    if (this.onVisibility) document.removeEventListener('visibilitychange', this.onVisibility);
    if (this.onAway) {
      window.removeEventListener('pagehide', this.onAway);
      if (!this.framed) window.removeEventListener('blur', this.onAway);
    }
    // Stop the voice with the view, or it carries on talking over the next lesson.
    if (this.audio) { try { this.audio.pause(); this.audio.src = ''; } catch (x) { /* ignore */ } this.audio = null; }
  };
})();
