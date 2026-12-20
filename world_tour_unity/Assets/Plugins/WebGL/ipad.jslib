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
