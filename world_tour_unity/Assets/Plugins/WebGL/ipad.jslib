// Stage 21 (IPAD2): what the page can tell about the device, and the tiny heap read-out.
mergeInto(LibraryManager.library, {
  // 1 when this looks like an iPad (or another touch-first tablet): an iPad user agent, a Mac user agent with more than one touch point (iPadOS asks for desktop sites),
  // or a coarse primary pointer. 0 otherwise. Desktop browsers answer 0.
  WT_IpadHint: function () {
    try {
      var n = navigator, ua = n.userAgent || '', mt = n.maxTouchPoints || 0;
      if (/iPad/.test(ua)) return 1;
      if (/Macintosh/.test(ua) && mt > 1) return 1;
      if (window.matchMedia && window.matchMedia('(pointer: coarse)').matches) return 1;
      return 0;
    } catch (e) { return 0; }
  },
  // Stage 21 (IPAD3): what the page knows about its own box, in CSS pixels. what: 0 inner width, 1 inner height, 2..5 safe-area inset top, right, bottom, left (env(safe-area-inset-*), 0 when the page is not drawn edge to edge).
  WT_ViewInfo: function (what) {
    try {
      if (what === 0) return Math.round(window.innerWidth || 0);
      if (what === 1) return Math.round(window.innerHeight || 0);
      var side = ["top", "right", "bottom", "left"][what - 2];
      if (!side) return 0;
      var d = window.__wtInsetProbe;
      if (!d) { d = document.createElement("div"); d.setAttribute("aria-hidden", "true"); d.style.cssText = "position:fixed;left:0;top:0;width:0;height:0;visibility:hidden;pointer-events:none;"; document.body.appendChild(d); window.__wtInsetProbe = d; }
      d.style.paddingTop = "env(safe-area-inset-" + side + ", 0px)";
      return Math.round(parseFloat(getComputedStyle(d).paddingTop) || 0);
    } catch (e) { return 0; }
  },
  // heapbar=on (iPad profile only): a small figure in a corner, the wasm heap in MB and the peak, updated twice a second. Digits only, no words.
  WT_HeapBarShow: function () {
    try {
      if (window.__wtHeapBar) return 1;
      var d = document.createElement('div');
      d.id = 'wt-heapbar';
      d.setAttribute('aria-hidden', 'true');
      d.style.cssText = 'position:fixed;left:4px;bottom:4px;z-index:2147483000;font:11px/1.2 monospace;color:#fff;background:rgba(0,0,0,.45);padding:1px 4px;border-radius:3px;pointer-events:none;';
      document.body.appendChild(d);
      var peak = 0;
      window.__wtHeapBar = setInterval(function () {
        try {
          var mb = Math.round(HEAPU8.length / 1048576);
          if (mb > peak) peak = mb;
          d.textContent = mb + ' / ' + peak;
          window.__wtHeapMB = mb; window.__wtHeapPeakMB = peak;
        } catch (e) {}
      }, 500);
      return 1;
    } catch (e) { return 0; }
  }
});
