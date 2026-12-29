(function () {
  'use strict';
  var html = document.documentElement, dark = matchMedia('(prefers-color-scheme: dark)');
  document.getElementById('theme').addEventListener('click', function () {
    var now = html.dataset.theme || (dark.matches ? 'dark' : 'light'), next = now === 'dark' ? 'light' : 'dark';
    html.dataset.theme = next;
    try { localStorage.setItem('theme', next); } catch (e) { /* the choice lasts for this page */ }
  });

  // Tabs with the generated files.
  document.querySelectorAll('[role=tablist]').forEach(function (list) {
    var tabs = Array.from(list.children);
    function show(tab) {
      tabs.forEach(function (t) {
        var on = t === tab;
        t.setAttribute('aria-selected', on); t.tabIndex = on ? 0 : -1;
        document.getElementById(t.getAttribute('aria-controls')).hidden = !on;
      });
    }
    tabs.forEach(function (t, i) {
      t.addEventListener('click', function () { show(t); });
      t.addEventListener('keydown', function (e) {
        var step = e.key === 'ArrowRight' ? 1 : e.key === 'ArrowLeft' ? -1 : 0;
        if (step) { var n = tabs[(i + step + tabs.length) % tabs.length]; show(n); n.focus(); }
      });
    });
  });

  // The simulation: tokens are bars on a timeline, requests are dots.
  var box = document.getElementById('sim');
  if (!box) return;
  var $ = function (id) { return document.getElementById(id); };
  var canvas = $('sim-line'), c = canvas.getContext('2d'), log = $('sim-log'), state = $('sim-state');
  var SPAN = 22, calm = matchMedia('(prefers-reduced-motion: reduce)').matches;
  var life = 8, time = 0, auto = !calm, busy = false, visible = true, last = null, nextAuto = 2, count = 0;
  var tokens = [], events = [], later = [], started = Date.now() - 13000;

  function stamp() { return new Date(started + time * 1000).toTimeString().slice(0, 8); }
  function write(text, status, kind) {
    var line = document.createElement('div'), t = document.createElement('span'), s = document.createElement('span');
    t.className = 't'; t.textContent = stamp() + '  '; s.className = kind; s.textContent = status;
    line.append(t, text + ' → ', s); log.append(line);
    while (log.children.length > 6) log.firstChild.remove();
  }
  function event(kind) { events.push({ at: time, kind: kind }); }
  function issue() { count++; tokens.push({ from: time, to: time + life, n: count }); }
  function current() { return tokens[tokens.length - 1]; }
  function after(s, f) { later.push({ at: time + s, run: f }); }
  function ok() { event('ok'); write('GET /products', '200', 'g'); }
  function send() {
    if (busy) return;
    if (time < current().to) { ok(); return; }
    busy = true;
    event('bad'); write('GET /products', '401', 'r');
    after(.6, function () { issue(); event('new'); write('POST /auth/refresh', '200', 'b'); });
    after(1.2, function () { ok(); busy = false; });
  }

  var colors = {};
  function readColors() {
    var s = getComputedStyle(html);
    ['--ink', '--soft', '--line', '--green', '--red', '--blue', '--card'].forEach(function (k) { colors[k] = s.getPropertyValue(k).trim(); });
  }
  function draw() {
    var ratio = window.devicePixelRatio || 1, w = canvas.clientWidth, h = 112;
    if (canvas.width !== Math.round(w * ratio)) { canvas.width = Math.round(w * ratio); canvas.height = h * ratio; }
    c.setTransform(ratio, 0, 0, ratio, 0, 0); c.clearRect(0, 0, w, h);
    var now = w * .62, scale = w / SPAN, x = function (t) { return now + (t - time) * scale; };
    c.strokeStyle = colors['--line']; c.lineWidth = 1;
    for (var s = Math.ceil(time - now / scale); s < time + (w - now) / scale; s++) { c.beginPath(); c.moveTo(x(s), s % 5 ? 104 : 99); c.lineTo(x(s), 110); c.stroke(); }
    tokens.forEach(function (t) {
      var a = x(t.from), b = x(t.to), y = t.n % 2 ? 14 : 44;
      if (b < -10) return;
      c.globalAlpha = .22; c.fillStyle = colors['--green']; bar(a, y, b - a);
      c.globalAlpha = 1; var used = Math.min(b, now);
      c.save(); c.beginPath(); c.rect(a, y, Math.max(0, used - a), 24); c.clip(); c.globalAlpha = .45; bar(a, y, b - a); c.restore();
      c.fillStyle = colors['--ink']; c.font = '500 12.5px "IBM Plex Mono", monospace'; c.direction = 'ltr'; c.textAlign = 'left';
      if (b - a > 74) c.fillText('token ' + t.n, Math.max(a, 0) + 9 < b - 66 ? Math.max(a, 0) + 9 : b - 66, y + 16);
    });
    c.strokeStyle = colors['--ink']; c.lineWidth = 2; c.beginPath(); c.moveTo(now, 4); c.lineTo(now, 110); c.stroke();
    events.forEach(function (e) {
      c.beginPath(); c.arc(x(e.at), 86, 6.5, 0, 7); c.fillStyle = colors[e.kind === 'ok' ? '--green' : e.kind === 'bad' ? '--red' : '--blue']; c.fill();
      c.lineWidth = 2; c.strokeStyle = colors['--card']; c.stroke();
    });
  }
  function bar(x, y, w) { c.beginPath(); if (c.roundRect) c.roundRect(x, y, Math.max(w, 2), 24, 6); else c.rect(x, y, Math.max(w, 2), 24); c.fill(); }
  var shown = '';
  function label() {
    var left = Math.ceil(current().to - time), text = left > 0 ? box.dataset.left + ' 0:' + (left < 10 ? '0' : '') + left : box.dataset.over;
    if (text !== shown) { shown = text; state.textContent = text; state.parentNode.classList.toggle('over', left <= 0); }
  }
  function step(dt) {
    time += dt;
    later.filter(function (l) { return l.at <= time; }).forEach(function (l) { l.run(); });
    later = later.filter(function (l) { return l.at > time; });
    if (auto && time >= nextAuto) { send(); nextAuto = time + 3; }
    events = events.filter(function (e) { return e.at > time - SPAN; });
    tokens = tokens.filter(function (t, i) { return i === tokens.length - 1 || t.to > time - SPAN; });
    label();
  }
  function frame(t) {
    if (last !== null) step(Math.min((t - last) / 1000, .1));
    last = t; draw();
    if (visible) requestAnimationFrame(frame); else last = null;
  }

  $('sim-send').addEventListener('click', send);
  $('sim-expire').addEventListener('click', function () { if (time < current().to) current().to = time; label(); });
  // As in the tool: a new life is for new tokens.
  $('sim-life').addEventListener('input', function () { life = +this.value; $('sim-value').textContent = life + ' s'; });
  var button = $('sim-auto');
  function name() { button.textContent = auto ? box.dataset.pause : box.dataset.play; }
  button.addEventListener('click', function () { auto = !auto; nextAuto = time + .5; name(); });
  new MutationObserver(readColors).observe(html, { attributes: true, attributeFilter: ['data-theme'] });
  dark.addEventListener('change', readColors);

  readColors(); issue(); event('new'); write('POST /auth/login', '200', 'b');
  // Start with some history, not with an empty timeline.
  auto = true;
  for (var i = 0; i < 130; i++) step(.1);
  auto = !calm; name();
  if (calm) { setInterval(function () { step(1); draw(); }, 1000); draw(); } // moves once a second only
  else {
    new IntersectionObserver(function (e) { var was = visible; visible = e[0].isIntersecting; if (visible && !was) requestAnimationFrame(frame); }).observe(box);
    requestAnimationFrame(frame);
  }
})();
