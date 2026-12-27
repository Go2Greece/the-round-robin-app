/* A fifth template, inserted straight into rr_templates with nothing rebuilt and nothing
   redeployed. This was written to prove the change works, and it does: the running API picked it
   up within its 30-second cache window, the MCP offered its schema and rules, content validated
   against rules no C# had ever seen, and it rendered.

   It is kept here as the example of how a template is added, and deliberately NOT in
   seed-templates.js: whether The Round Robin actually wants a fifth template is Graham's call, not
   a side effect of running the seed. It draws a layered stack - packet anatomy, a protocol stack,
   header layers - which is a shape none of the four could do.

   To add it:   mongosh "<connection string>" database/examples/add-template-layer-stack.js
   To remove:   db.rr_templates.deleteOne({ name: 'layer-stack' })  */
const renderer = `
(function () {
  'use strict';
  var RR = window.RR;
  var W = 378, H = 400;
  RR.templates['layer-stack'] = {
    mount: function (frame, c) {
      var accent = getComputedStyle(document.documentElement).getPropertyValue('--accent').trim() || '#C8401A';
      var stage = document.createElement('div');
      stage.className = 'stage';
      stage.style.width = W + 'px'; stage.style.height = H + 'px';
      var n = c.layers.length, h = Math.min(46, (300 - (n - 1) * 6) / n);
      var html = '';
      c.layers.forEach(function (L, i) {
        html += '<div class="ly-row" data-k="l' + i + '" style="left:14px;right:14px;top:' +
          (14 + i * (h + 6)) + 'px;height:' + h + 'px"><b>' + RR.esc(L.name) + '</b>' +
          (L.note ? '<span>' + RR.esc(L.note) + '</span>' : '') + '</div>';
      });
      html += '<div class="cf-cap cf-cap-panel" data-k="cap"><p class="caption"><b></b> <span></span></p></div>';
      stage.innerHTML = html;
      frame.appendChild(stage);
      var el = {};
      Array.prototype.forEach.call(stage.querySelectorAll('[data-k]'), function (q) { el[q.getAttribute('data-k')] = q; });
      var capB = el.cap.querySelector('b'), capS = el.cap.querySelector('span');
      function fit() { var k = frame.clientWidth / W; if (k <= 0) return;
        stage.style.transform = 'scale(' + k + ')'; frame.style.height = Math.round(H * k) + 'px'; }
      fit(); window.addEventListener('resize', fit);
      function render(t) {
        c.layers.forEach(function (L, i) {
          var on = t >= L.at && (L.until == null || t < L.until);
          var box = el['l' + i];
          box.style.opacity = t >= L.at - 0.6 ? 1 : 0.15;
          box.style.borderColor = on ? accent : '#dce0f2';
          box.style.background = on ? '#fcf4e4' : '#f3f4fb';
        });
        var cap = c.captions[0];
        for (var j = 0; j < c.captions.length; j++) if (t >= c.captions[j].at) cap = c.captions[j];
        var part = 1;
        for (var k = 0; k < c.parts.length; k++) if (t >= c.parts[k]) part = k + 1;
        capS.textContent = cap.text;
        capB.textContent = 'Part ' + part + ' of ' + c.parts.length + '.';
      }
      return { duration: c.duration, render: render,
               setCaptions: function (on) { el.cap.style.opacity = on ? 1 : 0; },
               destroy: function () { window.removeEventListener('resize', fit); } };
    }
  };
})();
`;
const css = `
.ly-row{position:absolute;box-sizing:border-box;display:flex;flex-direction:column;justify-content:center;
  align-items:center;gap:2px;border:1.5px solid #dce0f2;border-radius:8px;background:#f3f4fb;
  transition:opacity .2s}
.ly-row b{font-size:12px;line-height:15px;font-weight:700;color:#252959}
.ly-row span{font-family:"Fira Mono",monospace;font-size:9.5px;line-height:12px;color:#4c5569}
`;
db.rr_templates.updateOne({ name: 'layer-stack' }, { $set: {
  name: 'layer-stack', version: 1,
  summary: 'A stack of layers lit one at a time, for packet anatomy or a protocol stack.',
  renderer, css, status: 'published', updatedAt: new Date(),
  schema: {
    "$schema": "https://json-schema.org/draft/2020-12/schema",
    title: 'layer-stack', type: 'object',
    required: ['duration', 'layers', 'captions', 'parts'],
    properties: {
      duration: { type: 'number', exclusiveMinimum: 0 },
      layers: { type: 'array', minItems: 2, maxItems: 7, items: {
        type: 'object', required: ['name', 'at'],
        properties: { name: { type: 'string' }, note: { type: 'string' },
                      at: { type: 'number', minimum: 0 }, until: { type: 'number', minimum: 0 } } } },
      captions: { type: 'array', minItems: 1, items: { type: 'object', required: ['at', 'text'],
        properties: { at: { type: 'number', minimum: 0 }, text: { type: 'string' } } } },
      parts: { type: 'array', minItems: 1, items: { type: 'number', minimum: 0 } }
    }
  },
  rules: [
    { kind: 'ascending', path: 'layers[].at', strict: false, message: 'Layers light in order, so their times must not go backwards.' },
    { kind: 'range', path: 'layers[].at', min: 0, maxPath: 'duration', message: 'Every time must be between 0 and content.duration.' },
    { kind: 'ascending', path: 'captions[].at', strict: true, message: 'captions must be ascending.' },
    { kind: 'startsAt', path: 'captions[].at', value: 0, message: 'The first caption must be at 0.' },
    { kind: 'startsAt', path: 'parts[]', value: 0, message: 'parts must start at 0.' }
  ]
} }, { upsert: true });
print('layer-stack upserted. rr_templates now holds ' + db.rr_templates.countDocuments({}));
