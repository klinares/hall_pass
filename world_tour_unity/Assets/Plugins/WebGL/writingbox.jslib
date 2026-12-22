/* World Tour, 11D (advisor answer 32, option 2): the notebook's writing box as a browser <textarea spellcheck> laid over the canvas, so the
   browser's own (local) dictionary underlines misspellings and offers its fixes. Only when subjects_config.json has "WRITING_HTML_BOX": true.
   Used by World/Scripts/Gameplay/NotebookScreen.cs (NotebookTextBox). The game keeps its own text box under this one, hidden, as the record:
   it reads this box's text whenever it changes and counts, autosaves and checks the caps exactly as before.
   - Keys typed here never reach the game: on focus the game is told at once (a C# callback) to stop capturing the page's keyboard, on blur
     to capture it again, and the box's own key, paste, copy and cut events stop at the box.
   - Tab and Shift+Tab are not typed: they go to the game's tab order (WT_TextBoxTakeTab).
   - The game places the box every frame over its own box (canvas pixels, top-left origin), so it follows the panel on resize and scroll.
   - On hide the box gives focus back to the canvas. No network.
   Stage 21 box 4 (IPAD4), touch tablets only: the same overlay also lays one-line <input> boxes (WT_Line*) over the game's typed-answer and note
   boxes, and while the on-screen keyboard covers a focused box the canvas and boxes slide up just far enough (WTBoxFit), and back afterwards. */
var WTWritingBox = {
  $WTBox: { el: null, ver: 0, tab: 0, cb: 0, place: '', h: 0, touch: false, shift: 0, lines: {}, lineCb: 0 },

  $WTBoxCanvas: function () {
    try { return (typeof Module !== 'undefined' && Module['canvas']) || document.getElementById('unity-canvas') || document.querySelector('canvas'); } catch (e) { return null; }
  },

  /* the page input or textarea of ours that has the focus, or null */
  $WTBoxActive__deps: ['$WTBox'],
  $WTBoxActive: function () {
    var a = document.activeElement;
    if (!a) return null;
    if (a === WTBox.el) return a;
    for (var id in WTBox.lines) if (WTBox.lines[id].el === a) return a;
    return null;
  },

  /* moves the canvas and every box up by shift px (0 = the page as it was) */
  $WTBoxShift__deps: ['$WTBox', '$WTBoxCanvas'],
  $WTBoxShift: function (shift) {
    var d = shift - WTBox.shift;
    if (!d) return;
    WTBox.shift = shift;
    var c = WTBoxCanvas();
    if (c) c.style.transform = shift ? 'translateY(' + (-shift) + 'px)' : '';
    var els = WTBox.el ? [WTBox.el] : [];
    for (var id in WTBox.lines) els.push(WTBox.lines[id].el);
    for (var i = 0; i < els.length; i++) if (els[i].style.top) els[i].style.top = (parseFloat(els[i].style.top) - d) + 'px';
  },

  /* iPad Safari's keyboard shrinks window.visualViewport, not the page. While it covers the focused box, slide up just enough to show the box
     (never its top out of sight), so the question above it stays on screen; the tall writing box is also shortened to what is visible. */
  $WTBoxFit__deps: ['$WTBox', '$WTBoxActive', '$WTBoxShift'],
  $WTBoxFit: function () {
    try {
      if (!WTBox.touch) return;
      var vv = window.visualViewport, t = WTBoxActive();
      var full = document.documentElement.clientHeight || window.innerHeight;
      var up = !!(vv && t && full - vv.height > 80);
      var shift = 0;
      if (up) {
        var r = t.getBoundingClientRect();
        var top = parseFloat(t.style.top) + WTBox.shift, h = t === WTBox.el ? (WTBox.h || r.height) : r.height;
        var seen = vv.offsetTop + vv.height;
        shift = Math.max(0, Math.min(top + h + 12 - seen, top - vv.offsetTop - 8));
        shift = Math.round(shift);
      }
      WTBoxShift(shift);
      if (WTBox.el && WTBox.h) {
        var tall = WTBox.h;
        if (up && t === WTBox.el) tall = Math.min(WTBox.h, Math.max(60, vv.offsetTop + vv.height - 8 - parseFloat(WTBox.el.style.top)));
        WTBox.el.style.height = tall + 'px';
      }
    } catch (e) { }
  },

  /* after a box loses the focus: if no box took it over, put the page back exactly (no slide, no scroll left behind by Safari) */
  $WTBoxRest__deps: ['$WTBox', '$WTBoxActive', '$WTBoxFit'],
  $WTBoxRest: function () {
    if (!WTBox.touch) return;
    var rest = function () {
      WTBoxFit();
      if (WTBoxActive()) return;
      try {
        window.scrollTo(0, 0);
        document.documentElement.scrollTop = 0;
        document.body.scrollTop = 0;
      } catch (e) { }
    };
    setTimeout(rest, 0);
    setTimeout(rest, 350);   /* Safari finishes folding the keyboard away after the blur */
  },

  $WTBoxTouchOn__deps: ['$WTBox', '$WTBoxFit'],
  $WTBoxTouchOn: function () {
    if (WTBox.touch) return;
    WTBox.touch = true;
    var vv = window.visualViewport;
    if (!vv) return;
    vv.addEventListener('resize', function () { WTBoxFit(); });
    vv.addEventListener('scroll', function () { WTBoxFit(); });
  },

  /* a tap or key on one of our boxes is the box's alone: the game must not also see it */
  $WTBoxKeep: function (t, names) {
    var stop = function (e) { e.stopPropagation(); };
    for (var i = 0; i < names.length; i++) t.addEventListener(names[i], stop);
  },

  $WTBoxTell__deps: ['$WTBox'],
  $WTBoxTell: function (focused) {
    var f = WTBox.cb;
    if (!f) return;
    try { {{{ makeDynCall('vi', 'f') }}}(focused); } catch (e) { }
  },

  $WTBoxMake__deps: ['$WTBox', '$WTBoxTell', '$WTBoxFit', '$WTBoxRest'],
  $WTBoxMake: function () {
    if (WTBox.el) return WTBox.el;
    var t = document.createElement('textarea');
    t.id = 'wt-writing-box';
    t.setAttribute('spellcheck', 'true');
    t.setAttribute('lang', 'en-US');
    t.setAttribute('autocomplete', 'off');
    t.setAttribute('autocapitalize', 'sentences');
    t.setAttribute('aria-label', 'your writing');
    t.tabIndex = -1;   /* only the game's own tab order (WT_TextBoxTakeTab, NotebookScreen.TabMove) moves focus into the box, never the browser's Tab */
    t.style.cssText = 'position:fixed;left:0;top:0;width:10px;height:10px;display:none;z-index:5;margin:0;padding:0;border:0;outline:none;resize:none;'
      + 'background:transparent;box-shadow:none;overflow-y:auto;overflow-x:hidden;white-space:pre-wrap;word-wrap:break-word;'
      + 'font-family:"Nunito","Segoe UI","Helvetica Neue",Arial,sans-serif;line-height:1.25;color:#2b2233;caret-color:#2b2233;';
    var stop = function (e) { e.stopPropagation(); };
    t.addEventListener('keydown', function (e) {
      e.stopPropagation();
      if ((e.key === 'Tab' || e.keyCode === 9) && !e.ctrlKey && !e.altKey && !e.metaKey) { e.preventDefault(); WTBox.tab = e.shiftKey ? -1 : 1; }
    });
    t.addEventListener('keyup', stop);
    t.addEventListener('keypress', stop);
    t.addEventListener('paste', stop);
    t.addEventListener('copy', stop);
    t.addEventListener('cut', stop);
    t.addEventListener('input', function () { WTBox.ver++; });
    t.addEventListener('focus', function () { WTBoxTell(1); WTBoxFit(); });
    t.addEventListener('blur', function () { WTBoxTell(0); WTBoxRest(); });
    document.body.appendChild(t);
    WTBox.el = t;
    /* while the box is shown, Tab on the rest of the page belongs to the game's tab order: stop the browser moving focus itself (the game still gets the key) */
    window.addEventListener('keydown', function (e) {
      if (WTBox.el && WTBox.el.style.display !== 'none' && e.target !== WTBox.el && (e.key === 'Tab' || e.keyCode === 9) && !e.ctrlKey && !e.altKey && !e.metaKey) e.preventDefault();
    }, true);
    return t;
  },

  WT_TextBoxInit__deps: ['$WTBox'],
  WT_TextBoxInit: function (cb) {
    try {
      WTBox.cb = cb;
      return (typeof document !== 'undefined' && document.body && document.createElement('textarea')) ? 1 : 0;
    } catch (e) { return 0; }
  },

  /* shows the box holding text (ink and caret colour inkCss); maxChars is the page's hard cap (the box takes no more, as the game's own box) */
  WT_TextBoxShow__deps: ['$WTBox', '$WTBoxMake'],
  WT_TextBoxShow: function (textPtr, placeholderPtr, inkPtr, maxChars) {
    try {
      var t = WTBoxMake();
      if (maxChars > 0) t.maxLength = maxChars; else t.removeAttribute('maxlength');
      var v = UTF8ToString(textPtr);
      if (t.value !== v) t.value = v;
      t.placeholder = UTF8ToString(placeholderPtr);
      var ink = UTF8ToString(inkPtr);
      if (ink) { t.style.color = ink; t.style.caretColor = ink; }
      t.style.display = 'block';
      return 1;
    } catch (e) { return 0; }
  },

  /* x, y, w, h, the inner padding and the font size in canvas pixels (the game's Screen pixels), y from the top */
  WT_TextBoxPlace__deps: ['$WTBox', '$WTBoxCanvas', '$WTBoxFit'],
  WT_TextBoxPlace: function (x, y, w, h, padX, padY, fontPx) {
    try {
      var t = WTBox.el, c = WTBoxCanvas();
      if (!t || !c || !c.width || !c.height) return;
      var r = c.getBoundingClientRect();
      var sx = r.width / c.width, sy = r.height / c.height;
      var key = [r.left, r.top, sx, sy, x, y, w, h, padX, padY, fontPx].join(',');
      if (key === WTBox.place) return;
      WTBox.place = key;
      t.style.boxSizing = 'border-box';
      t.style.left = (r.left + x * sx) + 'px';
      t.style.top = (r.top + y * sy) + 'px';
      t.style.width = Math.max(10, w * sx) + 'px';
      WTBox.h = Math.max(10, h * sy);
      t.style.height = WTBox.h + 'px';
      t.style.padding = (padY * sy) + 'px ' + (padX * sx) + 'px';
      t.style.fontSize = Math.max(WTBox.touch ? 16 : 8, fontPx * sy) + 'px';   /* under 16 px iPad Safari zooms the page */
      WTBoxFit();
    } catch (e) { }
  },

  /* IPAD4, touch only: no autocorrect (spell check stays: it only underlines), and the keyboard handling above */
  WT_TextBoxTouch__deps: ['$WTBox', '$WTBoxMake', '$WTBoxTouchOn', '$WTBoxKeep'],
  WT_TextBoxTouch: function () {
    try {
      var t = WTBoxMake();
      if (WTBox.touch && t.getAttribute('autocorrect') === 'off') return;
      WTBoxTouchOn();
      t.setAttribute('autocorrect', 'off');
      t.setAttribute('autocapitalize', 'off');
      t.style.userSelect = t.style.webkitUserSelect = 'text';
      WTBoxKeep(t, ['touchstart', 'touchmove', 'touchend', 'mousedown', 'mouseup', 'pointerdown', 'pointerup']);
    } catch (e) { }
  },

  WT_TextBoxVisible__deps: ['$WTBox'],
  WT_TextBoxVisible: function (on) {
    try {
      var t = WTBox.el;
      if (!t) return;
      if (!on && document.activeElement === t) t.blur();
      t.style.display = on ? 'block' : 'none';
    } catch (e) { }
  },

  WT_TextBoxVersion__deps: ['$WTBox'],
  WT_TextBoxVersion: function () { return WTBox.ver; },

  WT_TextBoxText__deps: ['$WTBox'],
  WT_TextBoxText: function () {
    var s = WTBox.el ? WTBox.el.value : '';
    var n = lengthBytesUTF8(s) + 1;
    var b = _malloc(n);
    stringToUTF8(s, b, n);
    return b;
  },

  /* the game changed the text (a tidy-up, or the test paste hook): keep the caret where it was, or at the end */
  WT_TextBoxSet__deps: ['$WTBox'],
  WT_TextBoxSet: function (textPtr) {
    try {
      var t = WTBox.el;
      if (!t) return;
      var v = UTF8ToString(textPtr);
      if (t.value === v) return;
      var at = t.selectionStart, end = at === t.value.length;
      t.value = v;
      var p = end ? v.length : Math.min(at, v.length);
      t.setSelectionRange(p, p);
    } catch (e) { }
  },

  /* 1 = Tab, -1 = Shift+Tab pressed in the box since the last call, 0 = none */
  WT_TextBoxTakeTab__deps: ['$WTBox'],
  WT_TextBoxTakeTab: function () { var v = WTBox.tab; WTBox.tab = 0; return v; },

  WT_TextBoxFocused__deps: ['$WTBox'],
  WT_TextBoxFocused: function () { try { return WTBox.el && document.activeElement === WTBox.el ? 1 : 0; } catch (e) { return 0; } },

  WT_TextBoxFocus__deps: ['$WTBox'],
  WT_TextBoxFocus: function (caretToEnd) {
    try {
      var t = WTBox.el;
      if (!t || t.style.display === 'none') return 0;
      try { t.focus({ preventScroll: true }); } catch (e) { t.focus(); }
      if (caretToEnd) { var n = t.value.length; t.setSelectionRange(n, n); t.scrollTop = t.scrollHeight; }
      return document.activeElement === t ? 1 : 0;
    } catch (e) { return 0; }
  },

  /* takes focus off the box and gives it to the canvas (the game's own controls then get the keys) */
  WT_TextBoxBlur__deps: ['$WTBox', '$WTBoxCanvas'],
  WT_TextBoxBlur: function () {
    try {
      var t = WTBox.el, c = WTBoxCanvas();
      if (t && document.activeElement === t) t.blur();
      if (c && c.focus) { try { c.focus({ preventScroll: true }); } catch (e) { c.focus(); } }
    } catch (e) { }
  },

  WT_TextBoxHide__deps: ['$WTBox', '$WTBoxCanvas'],
  WT_TextBoxHide: function () {
    try {
      var t = WTBox.el, c = WTBoxCanvas();
      if (!t) return;
      var had = document.activeElement === t;
      if (had) t.blur();
      t.style.display = 'none';
      WTBox.place = '';
      WTBox.tab = 0;
      if (c && c.focus && (had || document.activeElement === document.body || !document.activeElement)) { try { c.focus({ preventScroll: true }); } catch (e) { c.focus(); } }
    } catch (e) { }
  },

  /* ---------- IPAD4: one-line boxes, one <input> per game box (Game/Ui/DomLine.cs) ---------- */
  WT_LineInit__deps: ['$WTBox', '$WTBoxTouchOn'],
  WT_LineInit: function (cb) {
    try {
      if (typeof document === 'undefined' || !document.body) return 0;
      WTBox.lineCb = cb;
      WTBoxTouchOn();
      return 1;
    } catch (e) { return 0; }
  },

  WT_LineShow__deps: ['$WTBox', '$WTBoxKeep', '$WTBoxFit', '$WTBoxRest'],
  WT_LineShow: function (id, textPtr, placeholderPtr, inkPtr, centred, weight, spacingEm, maxChars) {
    try {
      var o = WTBox.lines[id];
      if (!o) {
        var t = document.createElement('input');
        o = WTBox.lines[id] = { el: t, ver: 0, enter: 0, place: '' };
        t.type = 'text';
        t.id = 'wt-line-' + id;
        t.className = 'wt-line';
        var attrs = { autocomplete: 'off', autocorrect: 'off', autocapitalize: 'off', spellcheck: 'false', enterkeyhint: 'go', lang: 'en-US' };
        for (var k in attrs) t.setAttribute(k, attrs[k]);
        t.tabIndex = -1;
        t.style.cssText = 'position:fixed;left:0;top:0;width:10px;height:10px;display:none;z-index:5;box-sizing:border-box;margin:0;padding:0;border:0;border-radius:0;outline:none;'
          + 'background:transparent;box-shadow:none;-webkit-appearance:none;appearance:none;-webkit-user-select:text;user-select:text;touch-action:manipulation;'
          + 'font-family:"Nunito","Segoe UI","Helvetica Neue",Arial,sans-serif;';
        t.addEventListener('keydown', function (e) {
          e.stopPropagation();
          if (e.isComposing) return;
          if (e.key === 'Enter' || e.keyCode === 13) { e.preventDefault(); o.enter = 1; }
          else if (e.key === 'Tab' || e.keyCode === 9) e.preventDefault();
        });
        WTBoxKeep(t, ['keyup', 'keypress', 'paste', 'copy', 'cut', 'touchstart', 'touchmove', 'touchend', 'mousedown', 'mouseup', 'pointerdown', 'pointerup']);
        var tell = function (on) { if (!WTBox.lineCb) return; var f = WTBox.lineCb; try { {{{ makeDynCall('vi', 'f') }}}(on); } catch (e) { } };
        t.addEventListener('input', function () { o.ver++; });
        t.addEventListener('focus', function () { tell(1); WTBoxFit(); });
        t.addEventListener('blur', function () { tell(0); WTBoxRest(); });
        document.body.appendChild(t);
      }
      var el = o.el;
      el.value = UTF8ToString(textPtr);
      el.placeholder = UTF8ToString(placeholderPtr);
      var ink = UTF8ToString(inkPtr);
      if (ink) { el.style.color = ink; el.style.caretColor = ink; }
      el.style.textAlign = centred ? 'center' : 'left';
      el.style.fontWeight = String(weight || 400);
      el.style.letterSpacing = spacingEm ? spacingEm + 'em' : 'normal';
      if (maxChars > 0) el.maxLength = maxChars;
    } catch (e) { }
  },

  /* x, y, w, h, the side padding and the font size in canvas pixels, y from the top */
  WT_LinePlace__deps: ['$WTBox', '$WTBoxCanvas', '$WTBoxFit'],
  WT_LinePlace: function (id, x, y, w, h, padX, fontPx) {
    try {
      var o = WTBox.lines[id], c = WTBoxCanvas();
      if (!o || !c || !c.width || !c.height) return;
      var r = c.getBoundingClientRect();
      var sx = r.width / c.width, sy = r.height / c.height;
      var key = [r.left, r.top, sx, sy, x, y, w, h, padX, fontPx].join(',');
      if (key === o.place) return;
      o.place = key;
      var s = o.el.style;
      s.left = (r.left + x * sx) + 'px';
      s.top = (r.top + y * sy) + 'px';
      s.width = Math.max(10, w * sx) + 'px';
      s.height = Math.max(10, h * sy) + 'px';
      s.padding = '0 ' + (padX * sx) + 'px';
      s.fontSize = Math.max(16, fontPx * sy) + 'px';   /* under 16 px iPad Safari zooms the page */
      if (o.hidden !== true) s.display = 'block';
      WTBoxFit();
    } catch (e) { }
  },

  WT_LineVisible__deps: ['$WTBox'],
  WT_LineVisible: function (id, on) {
    try {
      var o = WTBox.lines[id];
      if (!o) return;
      o.hidden = !on;
      if (!on && document.activeElement === o.el) o.el.blur();
      o.el.style.display = on && o.place ? 'block' : 'none';
    } catch (e) { }
  },

  WT_LineVersion__deps: ['$WTBox'],
  WT_LineVersion: function (id) { var o = WTBox.lines[id]; return o ? o.ver : 0; },

  WT_LineText__deps: ['$WTBox'],
  WT_LineText: function (id) {
    var o = WTBox.lines[id], s = o ? o.el.value : '';
    var n = lengthBytesUTF8(s) + 1;
    var b = _malloc(n);
    stringToUTF8(s, b, n);
    return b;
  },

  WT_LineSet__deps: ['$WTBox'],
  WT_LineSet: function (id, textPtr) {
    try {
      var o = WTBox.lines[id];
      if (!o) return;
      var t = o.el, v = UTF8ToString(textPtr);
      if (t.value === v) return;
      var at = t.selectionStart, end = at === t.value.length;
      t.value = v;
      if (document.activeElement === t) { var p = end ? v.length : Math.min(at, v.length); t.setSelectionRange(p, p); }
    } catch (e) { }
  },

  WT_LineTakeEnter__deps: ['$WTBox'],
  WT_LineTakeEnter: function (id) { var o = WTBox.lines[id]; if (!o) return 0; var v = o.enter; o.enter = 0; return v; },

  WT_LineFocused__deps: ['$WTBox'],
  WT_LineFocused: function (id) { var o = WTBox.lines[id]; return o && document.activeElement === o.el ? 1 : 0; },

  /* a wrong try: all of it selected so typing replaces it; only when the keyboard is already on this box */
  WT_LineSelect__deps: ['$WTBox'],
  WT_LineSelect: function (id) { try { var o = WTBox.lines[id]; if (o && document.activeElement === o.el) o.el.setSelectionRange(0, o.el.value.length); } catch (e) { } },

  WT_LineBlur__deps: ['$WTBox', '$WTBoxCanvas'],
  WT_LineBlur: function (id) {
    try {
      var o = WTBox.lines[id], c = WTBoxCanvas();
      if (!o || document.activeElement !== o.el) return;
      o.el.blur();
      if (c && c.focus) { try { c.focus({ preventScroll: true }); } catch (e) { c.focus(); } }
    } catch (e) { }
  },

  WT_LineRemove__deps: ['$WTBox', '$WTBoxCanvas', '$WTBoxRest'],
  WT_LineRemove: function (id) {
    try {
      var o = WTBox.lines[id], c = WTBoxCanvas();
      if (!o) return;
      var had = document.activeElement === o.el;
      if (had) o.el.blur();   /* first, so the game takes the keys back */
      delete WTBox.lines[id];
      if (o.el.parentNode) o.el.parentNode.removeChild(o.el);
      if (had && c && c.focus) { try { c.focus({ preventScroll: true }); } catch (e) { c.focus(); } }
      WTBoxRest();
    } catch (e) { }
  }
};
autoAddDeps(WTWritingBox, '$WTBox');
mergeInto(LibraryManager.library, WTWritingBox);
