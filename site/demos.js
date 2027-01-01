/* The interactive examples. Each one works alone, sends nothing, and can be on a page more than once. */
(function () {
  'use strict';
  var html = document.documentElement, ar = html.lang === 'ar', calm = matchMedia('(prefers-reduced-motion: reduce)').matches, files = {};
  var T = function (en, arabic) { return ar ? arabic : en; };
  function el(tag, props) { var e = document.createElement(tag); Object.keys(props || {}).forEach(function (k) { if (k in e) e[k] = props[k]; else e.setAttribute(k, props[k]); }); for (var i = 2; i < arguments.length; i++) e.append(arguments[i]); return e; }
  function parts(box) { var p = {}; box.querySelectorAll('[data-id]').forEach(function (e) { p[e.dataset.id] = e; }); return p; }
  function load(url) { return files[url] = files[url] || fetch(url).then(function (r) { return r.json(); }); }
  // One of several buttons is on. The arrow keys move, as with radio buttons.
  function radio(list, items, show) {
    var buttons = items.map(function (x, i) {
      var b = el('button', { type: 'button', role: 'radio' }, x); list.append(b); b.addEventListener('click', function () { pick(i); });
      b.addEventListener('keydown', function (e) { var s = { ArrowDown: 1, ArrowRight: ar ? -1 : 1, ArrowUp: -1, ArrowLeft: ar ? 1 : -1 }[e.key]; if (s) { e.preventDefault(); var n = (i + s + items.length) % items.length; pick(n); buttons[n].focus(); } }); return b;
    });
    function pick(i) { buttons.forEach(function (b, k) { b.setAttribute('aria-checked', k === i); b.tabIndex = k === i ? 0 : -1; }); show(i); }
    return pick;
  }

  var demos = {
    // Tokens are bars on a timeline, requests are dots.
    token: function (box) {
      var p = parts(box), sim = box.querySelector('.sim'), c = p.line.getContext('2d'), SPAN = 22;
      var life = 8, time = 0, auto = true, busy = false, visible = true, last = null, nextAuto = 2, count = 0, out = false, wait = 0;
      var tokens = [], events = [], later = [], started = Date.now() - 13000;
      function stamp() { return new Date(started + time * 1000).toTimeString().slice(0, 8); }
      function write(text, status, kind) { p.log.append(el('div', {}, el('span', { className: 't', textContent: stamp() + '  ' }), text + ' → ', el('span', { className: kind, textContent: status }))); while (p.log.children.length > 6) p.log.firstChild.remove(); }
      function event(kind, shift) { events.push({ at: time + (shift || 0), kind: kind }); }
      function issue() { count++; tokens.push({ from: time, to: time + life, n: count }); }
      function current() { return tokens[tokens.length - 1]; }
      function after(s, f) { later.push({ at: time + s, run: f }); }
      function ok(n) { for (var i = 0; i < n; i++) { event('ok', i * .32); write('GET /products', '200', 'g'); } }
      function signIn() { out = false; issue(); event('new'); write('POST /auth/login', '200', 'b'); }
      function send(n) {
        if (out) { signIn(); return; } if (busy) { wait += n; return; }
        if (time < current().to) { ok(n); return; }
        busy = true; for (var i = 0; i < n; i++) { event('bad', i * .32); write('GET /products', '401', 'r'); }
        after(1.1, function () {
          if (p.refuse.checked) { event('bad'); write('POST /auth/refresh', '401', 'r'); out = true; busy = false; wait = 0; nextAuto = time + 4; return; }
          issue(); event('new'); write('POST /auth/refresh', '200', 'b');
          after(.7, function () { ok(n + wait); busy = false; wait = 0; });
        });
      }
      var colors = {};
      function readColors() { var s = getComputedStyle(html); ['--ink', '--line', '--ok', '--bad', '--new', '--raised'].forEach(function (k) { colors[k] = s.getPropertyValue(k).trim(); }); }
      function bar(x, y, w) { c.beginPath(); if (c.roundRect) c.roundRect(x, y, Math.max(w, 2), 24, 6); else c.rect(x, y, Math.max(w, 2), 24); c.fill(); }
      function draw() {
        var ratio = window.devicePixelRatio || 1, w = p.line.clientWidth, h = 112; if (!w) return;
        if (p.line.width !== Math.round(w * ratio)) { p.line.width = Math.round(w * ratio); p.line.height = h * ratio; }
        c.setTransform(ratio, 0, 0, ratio, 0, 0); c.clearRect(0, 0, w, h);
        var now = w * .62, scale = w / SPAN, x = function (t) { return now + (t - time) * scale; };
        c.strokeStyle = colors['--line']; c.lineWidth = 1; for (var s = Math.ceil(time - now / scale); s < time + (w - now) / scale; s++) { c.beginPath(); c.moveTo(x(s), s % 5 ? 104 : 99); c.lineTo(x(s), 110); c.stroke(); }
        tokens.forEach(function (t) {
          var a = x(t.from), b = x(t.to), y = t.n % 2 ? 14 : 44; if (b < -10) return;
          c.globalAlpha = .2; c.fillStyle = colors['--ok']; bar(a, y, b - a); c.save(); c.beginPath(); c.rect(a, y, Math.max(0, Math.min(b, now) - a), 24); c.clip(); c.globalAlpha = .4; bar(a, y, b - a); c.restore(); c.globalAlpha = 1;
          c.fillStyle = colors['--ink']; c.font = '500 12px "JetBrains Mono", Consolas, monospace'; c.direction = 'ltr'; c.textAlign = 'left'; if (b - a > 74) c.fillText('token ' + t.n, Math.min(Math.max(a, 0) + 9, b - 66), y + 16);
        });
        c.strokeStyle = colors['--ink']; c.lineWidth = 2; c.beginPath(); c.moveTo(now, 4); c.lineTo(now, 110); c.stroke();
        events.forEach(function (e) { c.beginPath(); c.arc(x(e.at), 86, 6, 0, 7); c.fillStyle = colors[e.kind === 'ok' ? '--ok' : e.kind === 'bad' ? '--bad' : '--new']; c.fill(); c.strokeStyle = colors['--raised']; c.stroke(); });
      }
      var shown = '';
      function label() { var left = Math.ceil(current().to - time), text = out ? sim.dataset.out : left > 0 ? sim.dataset.left + ' 0:' + (left < 10 ? '0' : '') + left : sim.dataset.over; if (text !== shown) { shown = text; p.state.textContent = text; p.state.setAttribute('aria-live', left > 0 && !out ? 'off' : 'polite'); p.state.parentNode.classList.toggle('over', out || left <= 0); } }
      function step(dt) {
        time += dt; later.filter(function (l) { return l.at <= time; }).forEach(function (l) { l.run(); }); later = later.filter(function (l) { return l.at > time; });
        if (auto && time >= nextAuto) { send(1); nextAuto = time + 3; }
        events = events.filter(function (e) { return e.at > time - SPAN; }); tokens = tokens.filter(function (t, i) { return i === tokens.length - 1 || t.to > time - SPAN; }); label();
      }
      function frame(t) { if (last !== null) step(Math.min((t - last) / 1000, .1)); last = t; draw(); if (visible) requestAnimationFrame(frame); else last = null; }
      p.send.addEventListener('click', function () { send(1); }); p.three.addEventListener('click', function () { send(3); });
      p.expire.addEventListener('click', function () { if (time < current().to) current().to = time; label(); });
      p.life.addEventListener('input', function () { life = +this.value; p.value.textContent = life + ' s'; }); // for new tokens, as in the tool
      function name() { p.auto.textContent = auto ? sim.dataset.pause : sim.dataset.play; }
      p.auto.addEventListener('click', function () { auto = !auto; nextAuto = time + .5; name(); });
      document.addEventListener('themechange', readColors); matchMedia('(prefers-color-scheme: dark)').addEventListener('change', readColors);
      readColors(); signIn(); for (var i = 0; i < 130; i++) step(.1); // some history, not an empty timeline
      auto = !calm; name();
      if (calm) { setInterval(function () { step(1); draw(); }, 1000); draw(); } // moves once a second only
      else { new IntersectionObserver(function (e) { var was = visible; visible = e[0].isIntersecting; if (visible && !was) requestAnimationFrame(frame); }).observe(box); requestAnimationFrame(frame); }
    },

    // The rules of Shape, Singular and NameClasses in flutter_auth_gen/src/Features.cs, for plain models.
    model: function (box) {
      var p = parts(box), text = box.querySelector('.fine[data-bad]').dataset, code = p.out.firstChild, shown = 'entity', result = null;
      var DATA = ['data', 'result', 'results', 'items', 'payload', 'response', 'content', 'records', 'rows', 'list', 'docs'], TYPE = { string: 'String', int: 'int', double: 'double', bool: 'bool', date: 'DateTime', map: 'Map<String, dynamic>', list: 'List<dynamic>', any: 'Object' };
      var READ = { string: 'readString', int: 'readInt', double: 'readDouble', bool: 'readBool', date: 'readDateTime', map: 'readMap', list: 'readList' };
      var META = 'success status message msg code statuscode error errors meta links pagination paging total count size page pages limit offset perpage pagesize currentpage lastpage totalpages totalcount totalitems nextcursor cursor next previous prev hasmore hasnext timestamp path ok'.split(' ');
      var norm = function (k) { return k.replace(/[^A-Za-z0-9]/g, '').toLowerCase(); }, pascal = function (s) { return s.charAt(0).toUpperCase() + s.slice(1); };
      function words(k) { return k.replace(/([a-z0-9])([A-Z])/g, '$1_$2').split(/[^A-Za-z0-9]+/).filter(Boolean); }
      function camel(k) { var w = words(k), n = w.length ? w[0].toLowerCase() + w.slice(1).map(function (x) { return pascal(x.toLowerCase()); }).join('') : 'field'; if (/^\d/.test(n)) n = 'field' + n; return /^(class|default|is|in|new|return|switch|key|int|double|bool|num|state|for|if|this|var|with|enum|final|const)$/.test(n) ? n + 'Value' : n; }
      function singular(w) { var l = w.toLowerCase(), odd = [['children', 'child'], ['people', 'person'], ['statuses', 'status'], ['movies', 'movie'], ['news', 'news'], ['series', 'series']]; for (var i = 0; i < odd.length; i++) if (l.endsWith(odd[i][0])) return w.slice(0, w.length - odd[i][0].length + 1) + odd[i][1].slice(1); if (/ies$/.test(l) && l.length > 4) return w.slice(0, -3) + 'y'; if (/(ss|x|ch|sh)es$/.test(l)) return w.slice(0, -2); return /[^sui]s$/.test(l) || l === 'menus' ? w.slice(0, -1) : w; }
      function kind(v) { return typeof v === 'boolean' ? 'bool' : typeof v === 'number' ? Number.isInteger(v) ? 'int' : 'double' : Array.isArray(v) ? 'list' : typeof v === 'object' ? 'map' : 'string'; }
      var DATE = /^\d{4}-\d\d-\d\d([T ]\d\d:\d\d(:\d\d(\.\d+)?)?(Z|[+-]\d\d:?\d\d)?)?$/;
      function shape(list) {
        var a = list.filter(function (x) { return x !== null && x !== undefined; }); if (!a.length) return { kind: 'string', unknown: true }; var kinds = a.map(kind).filter(function (k, i, l) { return l.indexOf(k) === i; });
        if (kinds.length === 1 && kinds[0] === 'map') { var keys = [], used = []; a.forEach(function (m) { Object.keys(m).forEach(function (k) { if (keys.indexOf(k) < 0) keys.push(k); }); }); var f = keys.map(function (k) { var s = shape(a.filter(function (m) { return k in m; }).map(function (m) { return m[k]; })), n = camel(k), r = n; for (var i = 2; used.indexOf(r) >= 0; i++) r = n + i; used.push(r); s.key = k; s.name = r; return s; }); return { kind: f.length ? 'object' : 'map', fields: f }; }
        if (kinds.length === 1 && kinds[0] === 'list') { var item = shape([].concat.apply([], a)); if (item.kind === 'object') { item.kind = 'objects'; return item; } return /^(string|int|double|bool|date)$/.test(item.kind) && !item.unknown ? { kind: 'values', item: item.kind } : { kind: 'list' }; }
        if (kinds.indexOf('map') >= 0 || kinds.indexOf('list') >= 0) return { kind: 'any' }; if (kinds.every(function (k) { return k === 'int' || k === 'double'; })) return { kind: kinds.indexOf('double') >= 0 ? 'double' : 'int' };
        return { kind: kinds.length > 1 ? 'string' : kinds[0] === 'string' && a.every(function (x) { return DATE.test(x); }) ? 'date' : kinds[0] };
      }
      function place(v) { var path = []; while (path.length < 4) { if (!v || typeof v !== 'object' || Array.isArray(v) || Object.keys(v).some(function (k) { return /^(id|uuid)$/.test(norm(k)); })) break; var inner = Object.keys(v).filter(function (k) { return v[k] && typeof v[k] === 'object'; }), next = DATA.map(function (d) { return inner.find(function (k) { return norm(k) === d; }); }).find(Boolean); if (!next) { var own = Object.keys(v).filter(function (k) { return META.indexOf(norm(k)) < 0 && DATA.indexOf(norm(k)) < 0; }); if (own.length === 1 && inner.indexOf(own[0]) >= 0) next = own[0]; } if (!next) break; path.push(next); v = v[next]; } return [path, v]; }
      function name(s, n, used) { while (used.indexOf(n) >= 0) n += 'Item'; used.push(n); s.cls = n; s.fields.filter(isClass).forEach(function (f) { var part = pascal(camel(f.kind === 'objects' ? singular(f.key) : f.key)); name(f, part.indexOf(n) === 0 && part.length > n.length ? part : n + part, used); }); }
      function isClass(f) { return f.kind === 'object' || f.kind === 'objects'; } function many(f) { return f.kind === 'objects' || f.kind === 'values'; }
      function type(f) { return f.kind === 'object' ? f.cls + '?' : f.kind === 'objects' ? 'List<' + f.cls + '>' : f.kind === 'values' ? 'List<' + TYPE[f.item] + '>' : TYPE[f.kind] + '?'; }
      function read(f) { var j = "json['" + f.key.replace(/\\/g, '\\\\').replace(/'/g, "\\'").replace(/\$/g, '\\$') + "']"; return f.kind === 'object' ? 'readObject(' + j + ', ' + f.cls + 'Model.fromJson)' : f.kind === 'objects' ? 'readObjects(' + j + ', ' + f.cls + 'Model.fromJson)' : f.kind === 'values' ? 'readValues(' + j + ', ' + READ[f.item] + ')' : f.kind === 'any' ? j : READ[f.kind] + '(' + j + ')'; }
      function call(start, list, end) { var one = start + list.join(', ') + end; return one.length <= 78 ? one : start + '\n    ' + list.join(',\n    ') + ',\n  ' + end; } // as dart format does
      function entity(s) { return 'class ' + s.cls + ' {\n  ' + call('const ' + s.cls + '({', s.fields.map(function (f) { return 'this.' + f.name + (many(f) ? ' = const []' : ''); }), '});') + '\n\n' + s.fields.map(function (f) { return '  final ' + type(f) + ' ' + f.name + ';'; }).join('\n') + '\n}'; }
      function model(s) { return 'class ' + s.cls + 'Model extends ' + s.cls + ' {\n  ' + call('const ' + s.cls + 'Model({', s.fields.map(function (f) { return 'super.' + f.name; }), '});') + '\n\n' + factory(s) + '\n}'; }
      function factory(s) { var start = '  factory ' + s.cls + 'Model.fromJson(Map<String, dynamic> json) =>', name = s.cls + 'Model(', wide = (start + ' ' + name).length > 80, pad = wide ? '      ' : '  '; return start + (wide ? '\n' + pad : ' ') + name + '\n' + s.fields.map(function (f) { return pad + '  ' + f.name + ': ' + read(f) + ','; }).join('\n') + '\n' + pad + ');'; }
      function whole(s, f) { return [f(s)].concat(s.fields.filter(isClass).map(function (x) { return whole(x, f); })).join('\n\n'); }
      function paint(source) { code.textContent = ''; source.split(/('(?:[^'\\]|\\.)*'|\b(?:class|const|final|super|this|extends|factory)\b|\b[A-Z]\w*\b)/).forEach(function (t, i) { code.append(i % 2 ? el('span', { className: t[0] === "'" ? 's' : /^[A-Z]/.test(t) ? 't' : 'w', textContent: t }) : t); }); }
      function show() { if (result) paint(whole(result, shown === 'entity' ? entity : model)); }
      function run() {
        var v; try { v = JSON.parse(p.json.value); } catch (e) { p.note.textContent = text.bad; return; }
        var at = place(v), s = shape([at[1]]); if (!isClass(s)) { p.note.textContent = text.empty; return; }
        name(s, pascal(camel(singular(p.name.value.trim() || 'item'))), []); result = s; p.note.textContent = text.place + ' \u2068' + (at[0].length ? at[0].join('.') : text.whole) + '\u2069'; show();
      }
      p.json.value = '{\n  "data": [\n    {\n      "id": 1,\n      "title": "Phone",\n      "price": 10.5,\n      "in_stock": true,\n      "made_at": "2026-01-15",\n      "tags": ["blue"],\n      "category": { "id": 4, "name": "Office" }\n    }\n  ],\n  "total": 1\n}';
      var pick = makeTabs(box.querySelector('[role=tablist]'), function (t) { shown = t.dataset.tab; show(); }); p.json.addEventListener('input', run); p.name.addEventListener('input', run); run(); pick(box.querySelector('[role=tab]')); addCopy(box.querySelector('.code'));
    },

    // What each ready scenario of the server does, as in flutter_auth_gen/src/Scenario.cs, with an app of the generator.
    scenario: function (box) {
      var p = parts(box), G = 'GET /products', R = 'POST /auth/refresh', timer;
      var ok = [G, '200', 'ok'], end = [G, '401', 'bad'], fresh = [R, '200', 'new'];
      var list = [
        ['token_expires', T('The token expires', 'ينتهي التوكن'), [end, fresh, ok], T('Refresh, send the request again, and let nobody notice.', 'يجدّد التوكن ويعيد الطلب دون أن يشعر أحد.')],
        ['refresh_fails', T('The refresh fails', 'يفشل التجديد'), [end, [R, '401', 'bad'], T('Session ends, sign-in page', 'تنتهي الجلسة، صفحة الدخول')], T('Go back to the sign-in page, once and without a loop.', 'يعود إلى صفحة الدخول مرة واحدة دون دوران.')],
        ['parallel', T('Parallel requests', 'طلبات متزامنة'), [[G, '401', 'bad'], ['GET /orders', '401', 'bad'], ['GET /me', '401', 'bad'], T('Three requests wait for one refresh', 'ثلاثة طلبات تنتظر تجديدًا واحدًا'), fresh, ok, ['GET /orders', '200', 'ok'], ['GET /me', '200', 'ok']], T('Send one refresh only. The server log counts them.', 'يرسل تجديدًا واحدًا فقط. يعدّها سجل السيرفر.')],
        ['timeout', T('Timeout', 'انتهاء المهلة'), [T('The server waits for a minute, then closes', 'ينتظر السيرفر دقيقة ثم يغلق'), [G, '—', 'bad']], T('Show an error, and stay usable while waiting.', 'يعرض خطأ، ويبقى قابلًا للاستخدام أثناء الانتظار.')],
        ['disconnect', T('Lost connection', 'انقطاع الاتصال'), [[G, '—', 'bad'], [G, '—', 'bad'], ok], T('Show an error and offer another try.', 'يعرض خطأ ويتيح المحاولة من جديد.')],
        ['flaky', T('Unstable server', 'سيرفر غير مستقر'), [[G, '503', 'bad'], [G, '503', 'bad'], T('Three seconds later', 'بعد ثلاث ثوانٍ'), ok], T('Recover when the server does.', 'يتعافى حين يتعافى السيرفر.')],
        ['refresh_offline', T('Offline during the refresh', 'انقطاع أثناء التجديد'), [end, [R, '—', 'bad'], T('Session stays', 'تبقى الجلسة')], T('Keep the user signed in: a lost network is not a refusal.', 'يبقي المستخدم في حسابه، فانقطاع الشبكة ليس رفضًا.')]
      ];
      function play(i) {
        clearTimeout(timer); var s = list[i], rows = []; p.steps.textContent = ''; p.should.textContent = s[3]; p.command.textContent = 'authserver jwt_refresh --scenario ' + s[0]; p.again.onclick = function () { play(i); };
        s[2].forEach(function (x) {
          if (typeof x === 'string') { rows.push(el('li', { className: 'remark_' }, el('span', { className: 'note_', style: 'grid-column:1/-1', dir: html.dir, textContent: x }))); return; }
          rows.push(el('li', { className: 'go ' + (x[0] === R ? 'new' : '') }, el('b', { textContent: 'App' }), el('i', { textContent: x[0] }), el('b', { textContent: 'Server' })));
          rows.push(el('li', { className: 'back ' + x[2] }, el('b'), el('i', { textContent: x[1] === '—' ? T('no answer', 'لا رد') : x[1] }), el('b')));
        });
        rows.forEach(function (r) { p.steps.append(r); }); var n = 0; (function next() { if (n < rows.length) { rows[n++].classList.add('shown'); if (calm) next(); else timer = setTimeout(next, 330); } })();
      }
      var pick = radio(p.list, list.map(function (s) { return s[1]; }), play), seen = new IntersectionObserver(function (e) { if (e[0].isIntersecting) { seen.disconnect(); pick(0); } }); pick(0); clearTimeout(timer); seen.observe(box);
    },

    builder: function (box) {
      var p = parts(box), K = ['jwt_refresh', 'jwt', 'permanent', 'oauth2', 'otp', 'session', 'api_key', 'basic'], goals = [
        [T('Start a test server', 'تشغيل سيرفر تجريبي'), [['kind', T('Kind of sign-in', 'نوع الدخول'), K], ['scenario', T('Scenario', 'السيناريو'), ['', 'token_expires', 'refresh_fails', 'parallel', 'timeout', 'disconnect', 'flaky', 'refresh_offline']], ['requests', T('Save the requests', 'حفظ الطلبات'), false], ['lan', T('Other devices may connect', 'السماح للأجهزة الأخرى'), false]], function (v) { return 'authserver ' + v.kind + (v.scenario ? ' --scenario ' + v.scenario : '') + (v.requests ? ' --requests requests.jsonl' : '') + (v.lan ? ' --lan' : ''); }, T('Runs until Ctrl+C. The kinds without a refresh refuse scenarios that need one.', 'يعمل حتى Ctrl+C. الأنواع التي بلا تجديد ترفض السيناريوهات التي تحتاجه.')],
        [T('Make an app in a workspace', 'إنشاء تطبيق في مساحة عمل'), [['name', T('Name', 'الاسم'), 'my_shop'], ['state', T('State', 'إدارة الحالة'), ['cubit', 'bloc', 'riverpod']], ['models', T('Models', 'المودلز'), ['plain', 'json_serializable', 'freezed']], ['language', T('Language', 'اللغة'), ['en', 'ar']], ['offline', T('Works offline', 'يعمل دون اتصال'), false], ['ios', T('Also iOS', 'مع iOS'), false]], function (v, w) { return w + ' app ' + (v.name || 'my_shop') + (v.state !== 'cubit' ? ' --state ' + v.state : '') + (v.models !== 'plain' ? ' --models ' + v.models : '') + (v.offline ? ' --offline' : '') + (v.ios ? ' --platforms android,ios' : '') + ' --language ' + v.language; }, T('Run it in the folder of the workspace, after "contract" and "server".', 'شغّله في مجلد مساحة العمل بعد contract وserver.')],
        [T('Check a project', 'فحص مشروع'), [['folder', T('Folder', 'المجلد'), 'my_shop'], ['problems', T('Only problems', 'المشاكل فقط'), true], ['json', T('As JSON', 'بصيغة JSON'), false], ['offline', T('Without the internet', 'دون إنترنت'), false]], function (v) { return 'projectdoctor ' + (v.folder || 'my_shop') + (v.problems ? ' --problems' : '') + (v.json ? ' --json' : '') + (v.offline ? ' --offline' : ''); }, T('Changes nothing. Exit code 3 means that something is incompatible or missing.', 'لا يغيّر شيئًا. رمز الخروج 3 يعني وجود شيء غير متوافق أو ناقص.')],
        [T('Compare with the real backend', 'مقارنة السيرفر الحقيقي'), [['file', T('Contract', 'العقد'), 'shop-api.yaml'], ['url', T('Address', 'العنوان'), 'https://api.example.com'], ['token', T('Variable with the token', 'المتغير الذي فيه التوكن'), 'SHOP_TOKEN']], function (v) { return 'apicontract check ' + (v.file || 'shop-api.yaml') + ' --url ' + (v.url || 'https://api.example.com') + (v.token ? ' --token-env ' + v.token : ''); }, T('Sends only GET requests. The token is read from the variable and never shown.', 'يرسل طلبات GET فقط. يُقرأ التوكن من المتغير ولا يُعرض.')],
        [T('Install Android packages', 'تثبيت حزم Android'), [['platform', T('Platform', 'المنصة'), ['36', '35', '34']], ['tools', T('Also Platform-Tools', 'مع Platform-Tools'), true]], function (v) { return 'androidsdk install "platforms;android-' + v.platform + '"' + (v.tools ? ' platform-tools' : ''); }, T('Shows the license and asks before it installs.', 'يعرض الترخيص ويسأل قبل التثبيت.')]
      ];
      function draw() {
        var g = goals[p.goal.value], v = {}; p.fields.textContent = ''; p.about.textContent = g[3];
        function write() { p.out.textContent = g[2](v, p.system.value === 'win' ? 'workspace' : 'flutter-workspace'); }
        g[1].forEach(function (f) {
          var e, d = f[2]; if (Array.isArray(d)) { e = el('select', { dir: 'ltr' }); d.forEach(function (o) { e.append(el('option', { value: o, textContent: o || T('none', 'بلا') })); }); v[f[0]] = d[0]; } else if (typeof d === 'boolean') { e = el('input', { type: 'checkbox', checked: d }); v[f[0]] = d; } else { e = el('input', { type: 'text', value: d, dir: 'ltr', spellcheck: false, maxLength: 80 }); v[f[0]] = d; }
          e.addEventListener('input', function () { v[f[0]] = typeof d === 'boolean' ? e.checked : e.value.replace(/[^\w.:\/\\-]/g, ''); write(); }); p.fields.append(typeof d === 'boolean' ? el('label', { className: 'check' }, e, ' ' + f[1]) : el('label', { className: 'over' }, f[1], e));
        }); write();
      }
      goals.forEach(function (g, i) { p.goal.append(el('option', { value: i, textContent: g[0] })); }); if (!/Win/.test(navigator.platform)) p.system.value = 'unix'; p.goal.addEventListener('change', draw); p.system.addEventListener('change', draw); draw();
    },

    download: function (box) {
      var p = parts(box), at = 'https://github.com/Mohammad657/flutter-dev-toolkit/releases/latest/download/', list = [
        ['Windows', 'FlutterDevToolkit-Setup.exe', T('Windows 10 or 11, 64-bit. No administrator rights.', 'ويندوز 10 أو 11 بنظام 64 بت. دون صلاحيات المدير.'), 'Get-FileHash .\\FlutterDevToolkit-Setup.exe -Algorithm SHA256', '.\\FlutterDevToolkit-Setup.exe'],
        ['Linux', 'FlutterDevToolkit-linux-x64.deb', T('Ubuntu 22.04, Debian 12 or newer, x64. Tested on GitHub only.', 'Ubuntu 22.04 أو Debian 12 أو أحدث، x64. مجرّب على GitHub فقط.'), 'sha256sum FlutterDevToolkit-linux-x64.deb', 'sudo apt install ./FlutterDevToolkit-linux-x64.deb'],
        ['macOS', 'FlutterDevToolkit-macos-arm64.pkg', T('macOS 14 or newer with Apple silicon. Tested on GitHub only.', 'macOS 14 أو أحدث بمعالج Apple. مجرّب على GitHub فقط.'), 'shasum -a 256 FlutterDevToolkit-macos-arm64.pkg', 'sudo installer -pkg FlutterDevToolkit-macos-arm64.pkg -target /']];
      radio(p.list, list.map(function (x) { return x[0]; }), function (i) {
        var x = list[i]; p.panel.textContent = ''; var code = el('div', { className: 'code', dir: 'ltr' }, el('p', { className: 'file', textContent: T('Check, then install', 'تحقق ثم ثبّت') }), el('pre', { tabIndex: 0 }, el('code', { textContent: x[3] + '\n' + x[4] }))); code.dataset.kind = 'powershell';
        p.panel.append(el('p', { textContent: x[2] }), el('p', {}, el('a', { className: 'button', href: at + x[1], dir: 'ltr', textContent: x[1] })), code, el('p', { className: 'fine' }, T('Compare the checksum with ', 'قارن البصمة مع '), el('a', { href: at + 'SHA256SUMS.txt', dir: 'ltr', textContent: 'SHA256SUMS.txt' }), '.')); addCopy(code);
      })(system());
    },

    explorer: function (box) {
      var p = parts(box), body = box.querySelector('[data-source]'), now;
      load(body.dataset.source).then(function (f) {
        var folder = ''; Object.keys(f).forEach(function (path) {
          var dir = path.replace(/[^/]*$/, ''); if (dir !== folder) { p.tree.append(el('p', { textContent: dir || '/' })); folder = dir; }
          var b = el('button', { type: 'button', textContent: path.slice(dir.length) }); b.addEventListener('click', function () { if (now) now.removeAttribute('aria-current'); now = b; b.setAttribute('aria-current', 'true'); p.path.textContent = path; p.about.textContent = f[path][html.lang]; p.out.innerHTML = f[path].html; p.out.parentNode.scrollTop = 0; }); p.tree.append(b); if (/dio_interceptor\.dart$/.test(path)) b.click();
        });
      });
    },

    layers: function (box) {
      var p = parts(box), at = 'lib/features/products/', now, body = box.querySelector('[data-source]'), list = [
        [T('Page', 'الصفحة'), 'presentation/pages/get_products_page.dart', T('Shows the state, and tells the Cubit what the user does.', 'تعرض الحالة، وتخبر الـ Cubit بما يفعله المستخدم.')], ['Cubit / Bloc / Notifier', 'presentation/cubit/get_products_cubit.dart', T('Keeps the state: loading, items, failure. Knows no JSON and no Dio.', 'يحفظ الحالة: تحميل وعناصر وخطأ. لا يعرف JSON ولا Dio.')], [T('Use case', 'حالة الاستخدام'), 'domain/usecases/get_products.dart', T('One action of the app.', 'عملية واحدة في التطبيق.')], [T('Repository contract', 'عقد الـ repository'), 'domain/repositories/products_repository.dart', T('What the feature needs, without saying how.', 'ما تحتاجه الميزة دون كيف.')],
        [T('Repository', 'الـ repository'), 'data/repositories/products_repository_impl.dart', T('Turns exceptions into a Failure, so that pages never catch.', 'يحوّل الاستثناءات إلى Failure، فلا تلتقطها الصفحات.')], [T('Data source and model', 'مصدر البيانات والمودل'), 'data/datasources/products_remote_data_source.dart', T('Sends the request and reads the JSON.', 'يرسل الطلب ويقرأ الـ JSON.')], [T('Interceptor', 'الـ Interceptor'), '/lib/core/network/dio_interceptor.dart', T('Adds the token. After a 401 it asks for a new one and sends the request again.', 'يضيف التوكن. بعد 401 يطلب توكنًا جديدًا ويعيد الطلب.')], [T('Token refresher', 'مجدّد التوكن'), '/lib/core/network/token_refresher.dart', T('Shares one refresh between all requests that wait.', 'يشارك تجديدًا واحدًا بين كل الطلبات المنتظرة.')]];
      load(body.dataset.source).then(function (f) {
        list.forEach(function (x, i) { var path = x[1][0] === '/' ? x[1].slice(1) : at + x[1], b = el('button', { type: 'button' }, x[0], el('small', { dir: 'ltr', textContent: path.split('/').pop() })); b.addEventListener('click', function () { if (now) now.removeAttribute('aria-current'); now = b; b.setAttribute('aria-current', 'true'); p.about.textContent = x[2]; p.path.textContent = path; p.out.innerHTML = f[path].html; p.out.parentNode.scrollTop = 0; }); p.list.append(el('li', {}, b)); if (!i) b.click(); });
      });
    },

    route: function (box) {
      var p = parts(box), tick = '  ✓ ', steps = [
        [T('Workspace', 'مساحة العمل'), T('One file connects everything that follows.', 'ملف واحد يربط كل ما يلي.'), 'workspace new shop\ncd shop\n\nshop\n  ✓ 1. Workspace\n  > 2. API contract   An OpenAPI, Swagger or Postman file.'],
        [T('Contract', 'العقد'), T('OpenAPI, Swagger or Postman. What is not understood is listed, not skipped in silence.', 'OpenAPI أو Swagger أو Postman. ما لا يُفهم يُذكر ولا يُتجاهل بصمت.'), 'workspace contract ../shop-api.yaml\n\n  ✓ 2. API contract   Shop   •   12 requests\n  > 3. Test server   A local server with data from the contract.'],
        [T('Test server', 'السيرفر التجريبي'), T('Lists that POST, PUT and DELETE really change, and the open connections of the contract.', 'قوائم تغيّرها طلبات POST وPUT وDELETE فعلًا، مع الاتصالات المفتوحة في العقد.'), 'workspace server\nNew: 6, kept: 0\n\n  ✓ 3. Test server   jwt  http://localhost:8002\n  > 4. Flutter app   A whole project with a feature for each part of the contract.'],
        [T('App', 'التطبيق'), T('A real Flutter project with sign-in and a feature for each part of the contract.', 'مشروع Flutter حقيقي بتسجيل دخول وميزة لكل جزء من العقد.'), 'workspace app my_shop --state riverpod --language en\n> flutter create --empty --org com.example --platforms android my_shop\n> flutter pub add dio flutter_secure_storage flutter_riverpod get_it go_router\n…\n✓ flutter analyze has no issues\n✓ The tests passed\nRequests: 11\nFiles: 88 new, 6 changed\n…\n  ✓ 4. Flutter app   my_shop'],
        [T('Doctor', 'الفحص'), T('Compares the versions in the project with this computer.', 'يقارن إصدارات المشروع بهذا الجهاز.'), 'workspace doctor\n\n  ✓ 5. Project Doctor   Nothing stops the build.'],
        [T('Tests', 'الاختبار'), T('The app itself signs in to the test server and reads every list.', 'يدخل التطبيق نفسه إلى السيرفر التجريبي ويقرأ كل قائمة.'), 'workspace test\n> flutter analyze\nNo issues found! (ran in 6.3s)\n> flutter test\n> flutter test test/backend_test.dart --dart-define=API_BASE_URL=http://127.0.0.1:8002/\n[server] POST /auth/login -> 200\n[server] GET /orders -> 200\n[server] GET /products -> 200\n\n  ✓ 6. Tests   Analyze and tests passed, and the app understands its test server.'],
        [T('Real backend', 'السيرفر الحقيقي'), T('Only GET is sent. The switch is refused while a difference can break the app.', 'تُرسل طلبات GET فقط. يُرفض التبديل ما دام فرق قد يكسر التطبيق.'), 'workspace backend http://localhost:8002 --token-env SHOP_TOKEN\nok  GET /orders   200\nok  GET /products   200\nok  GET /products/{id}   200\nok  GET /orders/{id}/invoice   200\n-   POST /orders   Not sent, because it may change data\n…\n  ✓ 7. Real backend   Answers that fit the contract: 4, not tried: 8\n\nworkspace switch\nlib/core/config/environment.dart\n  - 7:   prod(\'https://api.example.com/\');\n  + 7:   prod(\'http://localhost:8002/\');\nNothing has changed. Add --yes to write it.']];
      steps.forEach(function (s) { p.stops.append(el('li', { role: 'presentation' }, el('button', { type: 'button', role: 'tab', textContent: s[0] }))); });
      var tabs = Array.from(p.stops.querySelectorAll('button')), pick = makeTabs(p.stops, function (t) {
        var i = tabs.indexOf(t), s = steps[i]; tabs.forEach(function (b, k) { b.parentNode.classList.toggle('past', k < i); }); p.title.textContent = i + 1 + '. ' + s[0]; p.about.textContent = s[1]; p.panel.setAttribute('aria-label', s[0]);
        p.out.textContent = ''; s[2].split(/(^workspace .*$|^cd .*$|^  ✓.*$|^ok .*$|^✓.*$|^  \+ .*$|^  - .*$)/m).forEach(function (x, k) { p.out.append(k % 2 ? el('span', { className: /^workspace|^cd/.test(x) ? 'w' : /^  -/.test(x) ? 'del' : 'ins', textContent: x }) : x); });
      }); pick(tabs[0]);
    }
  };

  function system() { var n = navigator.userAgent; return /Mac OS X/.test(n) && !/iPhone|iPad/.test(n) ? 2 : /Linux/.test(n) && !/Android/.test(n) ? 1 : 0; }
  // The button at the top names the system of the reader.
  document.querySelectorAll('[data-download]').forEach(function (a) { if (/Android|iPhone|iPad/.test(navigator.userAgent) || /Mac/.test(navigator.userAgent) && navigator.maxTouchPoints > 1) { a.textContent = T('See the downloads', 'ملفات التنزيل'); return; } var i = system(); a.textContent = T('Download for ', 'تنزيل لـ ') + ['Windows', 'Linux', 'macOS'][i]; a.href = 'https://github.com/Mohammad657/flutter-dev-toolkit/releases/latest/download/' + ['FlutterDevToolkit-Setup.exe', 'FlutterDevToolkit-linux-x64.deb', 'FlutterDevToolkit-macos-arm64.pkg'][i]; });
  document.querySelectorAll('[data-demo]').forEach(function (box) { demos[box.dataset.demo](box); });
})();
