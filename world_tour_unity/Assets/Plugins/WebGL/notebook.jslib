/* World Tour, phase 11C: "print or save as a page" for the songwriter's notebook (World/Scripts/Gameplay/NotebookPrint.cs).
   The game builds a plain, print-friendly HTML page of her pieces; this opens it as a blob page in a new tab (the grown-up prints it, or
   saves it as a PDF or a page). If the browser blocks the new tab, the page goes into a hidden frame and the print dialog opens instead.
   No network: the page has no links, images, fonts or scripts from anywhere. Returns 1 (new tab), 2 (frame) or 0 (failed). */
mergeInto(LibraryManager.library, {
  WT_NotebookPrint: function (htmlPtr) {
    try {
      var html = UTF8ToString(htmlPtr);
      var url = URL.createObjectURL(new Blob([html], { type: 'text/html;charset=utf-8' }));
      var w = null;
      try { w = window.open(url, '_blank'); } catch (e) { w = null; }
      if (w) {
        setTimeout(function () { URL.revokeObjectURL(url); }, 300000);
        console.log('WT_NOTE_PRINT_OPENED mode=page');
        return 1;
      }
      var f = document.createElement('iframe');
      f.setAttribute('title', 'notebook print');
      f.style.cssText = 'position:fixed;right:0;bottom:0;width:0;height:0;border:0;';
      f.onload = function () {
        try { f.contentWindow.focus(); f.contentWindow.print(); } catch (e) { }
        setTimeout(function () { if (f.parentNode) f.parentNode.removeChild(f); URL.revokeObjectURL(url); }, 120000);
      };
      f.src = url;
      document.body.appendChild(f);
      console.log('WT_NOTE_PRINT_OPENED mode=frame');
      return 2;
    } catch (e) { return 0; }
  }
});
