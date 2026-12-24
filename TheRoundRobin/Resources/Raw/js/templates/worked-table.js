/* Template: worked-table
   One example at the top, a table of candidates compared column by column, and timed steps
   that knock candidates out one at a time. All content comes from the insight document. */
(function () {
  'use strict';
  var RR = window.RR;

  RR.templates['worked-table'] = {
    mount: function (frame, c) {
      var html = '<div class="wt"><div class="wt-label">' + RR.esc(c.exampleLabel) + '</div><div class="wt-chips">';
      c.example.forEach(function (x) { html += '<div class="wt-chip"><i>' + RR.esc(x.label) + '</i><span>' + RR.esc(x.value) + '</span></div>'; });
      html += '</div><div class="wt-label grey">' + RR.esc(c.tableLabel) + '</div><div class="wt-grid head"><div></div>';
      c.columns.forEach(function (col, i) { html += '<div><em>' + (i + 1) + '</em> ' + RR.esc(col) + '</div>'; });
      html += '<div></div></div>';
      c.rows.forEach(function (r, ri) {
        html += '<div class="wt-grid r" data-r="' + ri + '"><div class="wt-name">' + RR.esc(r.name) + '</div>';
        r.cells.forEach(function (v) { html += '<div class="wt-cell">' + RR.esc(v) + '</div>'; });
        html += '<div class="wt-res"></div></div>';
      });
      html += '<div class="wt-cap caption"><b></b> <span></span></div></div>';
      frame.innerHTML = html;
      var rows = Array.prototype.map.call(frame.querySelectorAll('.wt-grid.r'), function (node) {
        return { node: node, cells: node.querySelectorAll('.wt-cell'), res: node.querySelector('.wt-res') };
      });
      var cap = frame.querySelector('.wt-cap');
      var capB = cap.querySelector('b'), capS = cap.querySelector('span');
      var last = -1, showCaptions = true;
      var total = c.steps.length - 1;

      function render(t) {
        var si = 0;
        for (var i = 0; i < c.steps.length; i++) if (t >= c.steps[i].at) si = i;
        if (si === last) return;
        last = si;
        c.rows.forEach(function (r, ri) {
          var out = r.outAt != null && r.outAt <= si;
          var match = r.outAt == null && si >= total;
          var row = rows[ri];
          row.node.classList.toggle('match', match);
          for (var k = 0; k < row.cells.length; k++) {
            row.cells[k].classList.toggle('lose', out && k === r.outAt - 1);
            row.cells[k].classList.toggle('dim', out && k > r.outAt - 1);
          }
          row.res.classList.toggle('match', match);
          row.res.textContent = match ? 'MATCH' : (out ? 'out at ' + r.outAt : '');
        });
        capB.textContent = si === 0 ? '' : 'Step ' + si + ' of ' + total + '.';
        capS.textContent = c.steps[si].caption;
      }

      return {
        duration: c.duration,
        render: render,
        setCaptions: function (on) { showCaptions = on; cap.style.visibility = on ? 'visible' : 'hidden'; },
        destroy: function () { /* nothing to release */ }
      };
    }
  };
})();
