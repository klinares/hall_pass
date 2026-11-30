/* World Tour, 11D (advisor answer 32, option 2): the notebook's writing box as a browser <textarea spellcheck> laid over the canvas, so the
   browser's own (local) dictionary underlines misspellings and offers its fixes. Only when subjects_config.json has "WRITING_HTML_BOX": true.
   Used by World/Scripts/Gameplay/NotebookScreen.cs (NotebookTextBox). The game keeps its own text box under this one, hidden, as the record:
   it reads this box's text whenever it changes and counts, autosaves and checks the caps exactly as before.
   - Keys typed here never reach the game: on focus the game is told at once (a C# callback) to stop capturing the page's keyboard, on blur
     to capture it again, and the box's own key, paste, copy and cut events stop at the box.
   - Tab and Shift+Tab are not typed: they go to the game's tab order (WT_TextBoxTakeTab).
   - The game places the box every frame over its own box (canvas pixels, top-left origin), so it follows the panel on resize and scroll.
   - On hide the box gives focus back to the canvas. No network. */
var WTWritingBox = {
  $WTBox: { el: null, ver: 0, tab: 0, cb: 0, place: '' },

  $WTBoxCanvas: function () {
    try { return (typeof Module !== 'undefined' && Module['canvas']) || document.getElementById('unity-canvas') || document.querySelector('canvas'); } catch (e) { return null; }
  },

  $WTBoxTell__deps: ['$WTBox'],
  $WTBoxTell: function (focused) {
    var f = WTBox.cb;
    if (!f) return;
    try { {{{ makeDynCall('vi', 'f') }}}(focused); } catch (e) { }
  },

  $WTBoxMake__deps: ['$WTBox', '$WTBoxTell'],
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
    t.addEventListener('focus', function () { WTBoxTell(1); });
    t.addEventListener('blur', function () { WTBoxTell(0); });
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
  WT_TextBoxPlace__deps: ['$WTBox', '$WTBoxCanvas'],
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
      t.style.height = Math.max(10, h * sy) + 'px';
      t.style.padding = (padY * sy) + 'px ' + (padX * sx) + 'px';
      t.style.fontSize = Math.max(8, fontPx * sy) + 'px';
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
  }
};
autoAddDeps(WTWritingBox, '$WTBox');
mergeInto(LibraryManager.library, WTWritingBox);
