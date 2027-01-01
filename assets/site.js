/* The parts that every page has: theme, menu, copy buttons, tabs, table of contents and search. Pages can be read without it. */
(function () {
  'use strict';
  var html = document.documentElement, body = document.body, ar = html.lang === 'ar';
  var $ = function (id) { return document.getElementById(id); }, all = function (s, from) { return Array.from((from || document).querySelectorAll(s)); };

  // Theme: as the system, light, dark.
  var theme = $('theme');
  function named() { theme.setAttribute('aria-label', theme.dataset[html.dataset.theme || 'system']); theme.title = theme.getAttribute('aria-label'); }
  theme.addEventListener('click', function () {
    var next = { '': 'light', light: 'dark', dark: '' }[html.dataset.theme || ''];
    if (next) html.dataset.theme = next; else delete html.dataset.theme;
    try { localStorage.setItem('theme', next || 'system'); } catch (e) { /* the choice lasts for this page */ }
    named(); document.dispatchEvent(new Event('themechange'));
  });
  named();

  // The language link keeps the place on the page when both languages have it.
  var other = document.querySelector('.other'), otherPage = other.getAttribute('href');
  function keep() { other.setAttribute('href', otherPage + (/^#[\w-]+$/.test(location.hash) ? location.hash : '')); }
  addEventListener('hashchange', keep); keep();

  // Menu on small screens: the links at the top and the pages of the documentation.
  var menu = $('menu'), drawer = $('drawer');
  function open(on) {
    if (on && !drawer.firstChild) { drawer.append(document.querySelector('.top .main').cloneNode(true)); var side = $('side'); if (side) { var copy = side.cloneNode(true); copy.removeAttribute('id'); copy.style.cssText = 'position:static;max-height:none;padding:0'; drawer.append(copy); } }
    drawer.hidden = !on; menu.setAttribute('aria-expanded', on); body.style.overflow = on ? 'hidden' : ''; $('main').inert = on;
    if (on) { var here = drawer.querySelector('[aria-current]') || drawer.querySelector('a'); here.focus(); }
  }
  menu.addEventListener('click', function () { open(drawer.hidden); });
  drawer.addEventListener('click', function (e) { if (e.target.closest('a')) open(false); });
  matchMedia('(min-width: 981px)').addEventListener('change', function () { open(false); });

  // Copy buttons.
  window.addCopy = function (box) {
    var pre = box.querySelector('pre'); if (!pre || box.querySelector('.copy')) return;
    var b = document.createElement('button'), name = ar ? 'نسخ' : 'Copy'; b.type = 'button'; b.className = 'copy'; b.textContent = name; b.lang = html.lang;
    b.addEventListener('click', function () {
      navigator.clipboard.writeText(box.querySelector('pre').textContent).then(function () { b.textContent = ar ? 'نُسخ' : 'Copied'; }, function () { b.textContent = ar ? 'لم يُنسخ' : 'Not copied'; });
      setTimeout(function () { b.textContent = name; }, 1600);
    });
    box.append(b);
  };
  all('.code').forEach(function (box) { if (box.dataset.kind !== 'text' && !box.querySelector('.tabs')) addCopy(box); });

  // Tabs, also with the arrow keys. show(tab) is told which one was chosen.
  window.makeTabs = function (list, show) {
    var tabs = all('[role=tab]', list);
    function pick(t) { tabs.forEach(function (x) { x.setAttribute('aria-selected', x === t); x.tabIndex = x === t ? 0 : -1; }); show(t); }
    tabs.forEach(function (t, i) {
      t.addEventListener('click', function () { pick(t); });
      t.addEventListener('keydown', function (e) {
        var flip = getComputedStyle(list).direction === 'rtl' ? -1 : 1, step = { ArrowRight: flip, ArrowLeft: -flip, Home: -i, End: tabs.length - 1 - i }[e.key];
        if (step === undefined) return; e.preventDefault(); var n = tabs[(i + step + tabs.length) % tabs.length]; pick(n); n.focus();
      });
    });
    return pick;
  };
  all('[data-tabs]').forEach(function (box) { makeTabs(box.querySelector('[role=tablist]'), function (t) { all('[role=tabpanel]', box).forEach(function (p) { p.hidden = p.id !== t.getAttribute('aria-controls'); }); }); });

  // A screenshot opens larger on demand, in the theme that is shown.
  var zoom;
  all('.shot').forEach(function (shot) {
    var b = document.createElement('button'); b.type = 'button'; b.className = 'enlarge'; b.textContent = ar ? 'تكبير' : 'Enlarge';
    b.addEventListener('click', function () {
      if (!zoom) { zoom = document.createElement('dialog'); zoom.className = 'zoom'; zoom.innerHTML = '<button type="button"></button><img alt="">'; zoom.firstChild.textContent = ar ? 'إغلاق' : 'Close'; zoom.firstChild.onclick = function () { zoom.close(); }; zoom.addEventListener('click', function (e) { if (e.target === zoom) zoom.close(); }); body.append(zoom); }
      var seen = all('img', shot).filter(function (i) { return getComputedStyle(i).display !== 'none'; })[0]; zoom.lastChild.src = seen.src; zoom.lastChild.alt = seen.alt; zoom.setAttribute('aria-label', seen.alt); zoom.showModal();
    });
    shot.append(b);
  });

  // The heading that is being read.
  var links = all('.toc a'), heads = links.map(function (a) { return $(decodeURIComponent(a.hash.slice(1))); });
  if (links.length && 'IntersectionObserver' in window) {
    var mark = function () { var now = 0; heads.forEach(function (h, i) { if (h && h.getBoundingClientRect().top < 130) now = i; }); links.forEach(function (a, i) { if (i === now) a.setAttribute('aria-current', 'true'); else a.removeAttribute('aria-current'); }); };
    var waiting = false; addEventListener('scroll', function () { if (!waiting) { waiting = true; requestAnimationFrame(function () { waiting = false; mark(); }); } }, { passive: true }); mark();
  }
  var side = $('side'), here = side && side.querySelector('[aria-current]'); if (here && here.offsetTop > side.clientHeight - 80) side.scrollTop = here.offsetTop - side.clientHeight / 2;

  // Search in the browser. The list of words is loaded at the first use.
  var box = $('search-box'), input = $('search-query'), list = $('search-results'), found = $('search-found'), words, chosen = -1;
  // Marks and forms of letters that people leave out in Arabic do not count.
  function simple(s) { return s.toLowerCase().replace(/[\u064B-\u0652\u0640\u200E\u200F]/g, '').replace(/[أإآ]/g, 'ا').replace(/ة/g, 'ه').replace(/ى/g, 'ي'); }
  function start() { if (box.open) return; open(false); box.showModal(); input.select(); found.textContent = box.dataset.hint; if (!words) fetch(box.dataset.index).then(function (r) { return r.json(); }).then(function (w) { words = w.map(function (x) { return { to: x[0], page: x[1], head: x[2], text: x[3], p: simple(x[1]), h: simple(x[2]), t: simple(x[3]) }; }); look(); }); }
  function look() {
    var asked = simple(input.value).split(/\s+/).filter(Boolean); list.textContent = ''; chosen = -1; input.setAttribute('aria-expanded', 'false'); input.removeAttribute('aria-activedescendant');
    if (!asked.length || !words) { found.textContent = box.dataset.hint; return; }
    var hits = words.map(function (w) {
      var score = 0;
      for (var i = 0; i < asked.length; i++) { var q = asked[i], s = 0, at; if (w.h === q) s += 60; if ((at = w.h.indexOf(q)) >= 0) s += at === 0 || /\W/.test(w.h[at - 1]) ? 30 : 12; if (w.p.indexOf(q) >= 0) s += 9; if ((at = w.t.indexOf(q)) >= 0) s += 5 + Math.min(4, w.t.split(q).length - 1); if (!s) return null; score += s; }
      return { w: w, score: score - (w.to.indexOf('changelog') >= 0 ? 15 : 0) };
    }).filter(Boolean).sort(function (a, b) { return b.score - a.score; });
    found.textContent = hits.length ? hits.length + ' ' + box.dataset.count : box.dataset.none + ' "' + input.value.trim() + '"';
    hits.slice(0, 14).forEach(function (h, i) {
      var li = document.createElement('li'), a = document.createElement('a'), strong = document.createElement('strong'), small = document.createElement('small'), from = Math.max(0, h.w.t.indexOf(asked[0]) - 50);
      li.id = 'hit' + i; li.setAttribute('role', 'option'); li.setAttribute('aria-selected', 'false'); a.href = body.dataset.home + h.w.to; a.tabIndex = -1;
      strong.textContent = h.w.head === h.w.page ? h.w.page : h.w.page + ' › ' + h.w.head; light(small, (from ? '… ' : '') + h.w.text.substr(from, 150), asked); a.append(strong, small); li.append(a); list.append(li);
    });
    if (hits.length) { input.setAttribute('aria-expanded', 'true'); choose(0); }
  }
  function light(el, text, asked) { // the found words stand out
    var low = text.toLowerCase(), at = 0; while (at < text.length) { var next = -1, len = 0; asked.forEach(function (q) { var i = low.indexOf(q, at); if (i >= 0 && (next < 0 || i < next)) { next = i; len = q.length; } }); if (next < 0) break; el.append(text.slice(at, next)); var m = document.createElement('mark'); m.textContent = text.substr(next, len); el.append(m); at = next + len; } el.append(text.slice(at));
  }
  function choose(i) { var items = list.children; if (!items.length) return; if (chosen >= 0) items[chosen].setAttribute('aria-selected', 'false'); chosen = (i + items.length) % items.length; items[chosen].setAttribute('aria-selected', 'true'); items[chosen].scrollIntoView({ block: 'nearest' }); input.setAttribute('aria-activedescendant', items[chosen].id); }
  $('find').addEventListener('click', start); input.addEventListener('input', look);
  input.addEventListener('keydown', function (e) { if (e.key === 'ArrowDown') { e.preventDefault(); choose(chosen + 1); } else if (e.key === 'ArrowUp') { e.preventDefault(); choose(chosen - 1); } else if (e.key === 'Enter') { e.preventDefault(); if (chosen >= 0) list.children[chosen].firstChild.click(); } });
  list.addEventListener('mousemove', function (e) { var li = e.target.closest('li'); if (li) { var i = Array.from(list.children).indexOf(li); if (i !== chosen) choose(i); } });
  list.addEventListener('click', function (e) { if (e.target.closest('a')) box.close(); });
  box.addEventListener('click', function (e) { if (e.target === box) box.close(); });
  addEventListener('keydown', function (e) {
    var typing = /^(INPUT|TEXTAREA|SELECT)$/.test(document.activeElement.tagName);
    if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 'k' || e.key === '/' && !typing && !e.ctrlKey && !e.metaKey && !e.altKey) { e.preventDefault(); start(); }
    else if (e.key === 'Escape' && !drawer.hidden) { open(false); menu.focus(); }
  });
})();
