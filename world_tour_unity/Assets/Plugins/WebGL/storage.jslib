/* World Tour save storage for the web build (Game/Save/SaveStore.cs). One localStorage key holds the
   whole save. Every call is wrapped: if storage is missing, blocked or full, it reports failure and the
   game carries on with its in-memory copy, as the web game's js/store.js does. */
mergeInto(LibraryManager.library, {
  /* CR1: two tabs. This tab remembers the save text it last read or wrote. If storage now holds something else, another tab has played since:
     this tab does not write over it, and loads again the next time she comes back to it or touches it. guard: false switches it off. */
  $WTSave: {
    guard: true, key: 'worldtour.v1', seen: null, known: false, hooked: false, gone: false,
    changed: function () {
      try { return WTSave.known && window.localStorage.getItem(WTSave.key) !== WTSave.seen; } catch (e) { return false; }
    },
    check: function () {
      if (WTSave.gone || !WTSave.guard || (typeof document !== 'undefined' && document.visibilityState === 'hidden') || !WTSave.changed()) return;
      WTSave.gone = true;
      window.location.reload();
    },
    hook: function () {
      if (WTSave.hooked || !window.addEventListener) return;
      WTSave.hooked = true;
      window.addEventListener('focus', WTSave.check);
      window.addEventListener('pointerdown', WTSave.check, true);
      window.addEventListener('keydown', WTSave.check, true);
      if (typeof document !== 'undefined' && document.addEventListener) document.addEventListener('visibilitychange', WTSave.check);
    }
  },
  /* 1 when localStorage can be written and read back, else 0 */
  WT_StorageAvailable: function () {
    try {
      var s = window.localStorage, probe = '__wt_probe';
      s.setItem(probe, '1');
      s.removeItem(probe);
      return 1;
    } catch (e) {
      // CR1: a full storage refuses the probe but still gives the save back; reading it keeps her progress on screen
      try { return window.localStorage.getItem('worldtour.v1') !== null ? 1 : 0; } catch (x) { return 0; }
    }
  },
  /* the stored text, or null when the key is missing or storage throws */
  WT_StorageGet__deps: ['$WTSave'],
  WT_StorageGet: function (keyPtr) {
    var v = null, k = UTF8ToString(keyPtr);
    try { v = window.localStorage.getItem(k); if (k === WTSave.key) { WTSave.seen = v; WTSave.known = true; WTSave.hook(); } } catch (e) { v = null; }
    if (v === null || v === undefined) return null;
    var size = lengthBytesUTF8(v) + 1;
    var buf = _malloc(size);
    stringToUTF8(v, buf, size);
    return buf;
  },
  /* 1 when written, 0 when storage refused (blocked, full) */
  WT_StorageSet__deps: ['$WTSave'],
  WT_StorageSet: function (keyPtr, valuePtr) {
    try {
      var k = UTF8ToString(keyPtr), main = k === WTSave.key;
      if (main && WTSave.guard && WTSave.changed()) return 1;   // CR1: another tab's newer save stays; this tab loads again on her next touch
      window.localStorage.setItem(k, UTF8ToString(valuePtr));
      if (main) { WTSave.seen = window.localStorage.getItem(k); WTSave.known = true; }
      return 1;
    } catch (e) { return 0; }
  },
  WT_StorageRemove: function (keyPtr) {
    try { window.localStorage.removeItem(UTF8ToString(keyPtr)); return 1; }
    catch (e) { return 0; }
  }
});
