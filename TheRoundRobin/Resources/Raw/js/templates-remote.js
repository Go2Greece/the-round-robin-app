/* The Round Robin: templates from the API.

   This is the file that removes the app release from the loop. A template is a drawing program and
   its styling, and both now live in rr_templates rather than in this app, so a new kind of diagram
   is a new row in that collection and nothing else: no rebuild, no store submission, no wait.

   What this does, in order:
     1. Use whatever was cached on the last run, immediately, so the first paint needs no network.
     2. Ask the API for the manifest - names and versions only - and download just the templates
        whose version has moved, or that are missing.
     3. Fall back to the templates bundled in the app if there is no cache and no answer.

   The bundled ones stay in index.html deliberately. They are the floor: a phone with no signal on
   its first run still draws every lesson it already has. They are not the source of truth, and a
   bundled template is replaced the moment the API offers a newer version of it, because a template
   registers itself by name and the later registration wins. */
(function () {
  'use strict';
  var RR = window.RR;
  var KEY = 'rr.templates.v1';

  RR.templateSource = { kind: 'bundled', note: 'Templates bundled with the app.', names: [] };

  function store() {
    try { return window.localStorage; } catch (e) { return null; }
  }

  function readCache() {
    var s = store();
    if (!s) return {};
    try { return JSON.parse(s.getItem(KEY) || '{}'); } catch (e) { return {}; }
  }

  function writeCache(byName) {
    var s = store();
    if (!s) return;
    try { s.setItem(KEY, JSON.stringify(byName)); }
    catch (e) { /* A full or disabled store is not a reason to fail: the app just re-downloads. */ }
  }

  /* Installing a template is injecting its styling and running its renderer. The renderer ends by
     assigning RR.templates[name], so whichever copy runs last is the one the app draws with. */
  function install(t) {
    try {
      if (t.css) {
        var id = 'rr-tpl-css-' + t.name;
        var style = document.getElementById(id);
        if (!style) {
          style = document.createElement('style');
          style.id = id;
          document.head.appendChild(style);
        }
        style.textContent = t.css;
      }
      if (t.renderer) {
        var script = document.createElement('script');
        script.textContent = t.renderer;
        document.head.appendChild(script);
      }
      return !!RR.templates[t.name];
    } catch (e) {
      // A template that will not run must not take the app down with it. The lesson that wanted
      // it simply will not appear, which is the same as it not existing yet.
      return false;
    }
  }

  function installAll(byName) {
    var ok = [];
    Object.keys(byName).forEach(function (n) { if (install(byName[n])) ok.push(n); });
    return ok.sort();
  }

  RR.templatesRemote = {
    /* Called before anything is drawn, so a cached template is already registered by the time a
       lesson asks for it. Synchronous on purpose: this must not race the first render. */
    useCache: function () {
      var cached = readCache();
      var names = installAll(cached);
      if (names.length) {
        RR.templateSource = {
          kind: 'cached', names: names,
          note: names.length + ' template' + (names.length === 1 ? '' : 's') + ' from the last run.'
        };
      }
      return names;
    },

    /* Called with the rest of the remote load. Downloads only what has changed. */
    refresh: function (get) {
      var cached = readCache();
      return get('/api/templates?manifest=true').then(function (manifest) {
        var stale = manifest.filter(function (m) {
          var have = cached[m.name];
          return !have || have.version !== m.version;
        });
        if (!stale.length) {
          RR.templateSource = {
            kind: 'live', names: manifest.map(function (m) { return m.name; }).sort(),
            note: manifest.length + ' templates, all current.'
          };
          return RR.templateSource;
        }
        return Promise.all(stale.map(function (m) {
          return get('/api/templates/' + encodeURIComponent(m.name)).catch(function () { return null; });
        })).then(function (got) {
          var fresh = 0;
          got.forEach(function (t) {
            if (!t || !t.name) return;
            cached[t.name] = t;
            if (install(t)) fresh++;
          });
          // Anything the API no longer publishes is dropped, so a withdrawn template stops being
          // used on the next run rather than lingering in the cache for ever.
          var live = {};
          manifest.forEach(function (m) { if (cached[m.name]) live[m.name] = cached[m.name]; });
          writeCache(live);
          RR.templateSource = {
            kind: 'live', names: Object.keys(live).sort(),
            note: manifest.length + ' templates, ' + fresh + ' updated from ' + RR.config.apiBase + '.'
          };
          return RR.templateSource;
        });
      }).catch(function (e) {
        // No answer is not a failure worth stopping for: whatever was cached or bundled still draws.
        if (RR.templateSource.kind === 'bundled')
          RR.templateSource.note = 'Templates bundled with the app: ' +
            (e && e.message ? e.message : 'the API was not reached') + '.';
        return RR.templateSource;
      });
    }
  };
})();
