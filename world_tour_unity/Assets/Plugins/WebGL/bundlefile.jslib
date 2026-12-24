// HEAP1: a place bundle is fetched by the page into the engine's in-memory file system (outside the wasm heap) and opened with LoadFromFile.
// The bytes are kept in the browser's Cache storage under their hashed file name, so a second visit does not download them again.
mergeInto(LibraryManager.library, {
  $WTBundle: { state: {}, urls: {}, pending: {}, got: {}, xhr: {}, turn: {} },

  WT_BundleFetch__deps: ['$WTBundle', '$FS'],
  WT_BundleFetch: function (urlPtr, namePtr) {
    var url = UTF8ToString(urlPtr), name = UTF8ToString(namePtr), box = 'wt-bundles-v1';
    WTBundle.state[name] = 0;
    WTBundle.urls[name] = url;
    WTBundle.got[name] = 0;
    var turn = WTBundle.turn[name] = (WTBundle.turn[name] || 0) + 1;   // CR2: a dropped fetch that ends late must not speak for the next one

    function store(cache, response) {   // best effort: a full or refused Cache storage only means a download next time
      var stem = name.slice(0, name.lastIndexOf('_') + 1);
      cache.keys().then(function (keys) {
        keys.forEach(function (k) {
          var last = k.url.slice(k.url.lastIndexOf('/') + 1);
          if (stem && last.indexOf(stem) === 0 && last !== name) cache.delete(k);
        });
      }).then(function () { return cache.put(url, response); }).catch(function () {});
    }
    function fromNet(cache) {
      // CR2: XMLHttpRequest, not fetch: it says how many bytes have come, and it can be stopped
      return new Promise(function (done, fail) {
        if (WTBundle.turn[name] !== turn) { fail(new Error('dropped')); return; }
        var x = new XMLHttpRequest();
        x.open('GET', url);
        x.responseType = 'arraybuffer';
        x.onprogress = function (e) { if (WTBundle.turn[name] === turn) WTBundle.got[name] = e.loaded; };
        x.onload = function () { if (x.status >= 200 && x.status < 300 && x.response) done(x.response); else fail(new Error('http ' + x.status)); };
        x.onerror = x.onabort = function () { fail(new Error('network')); };
        WTBundle.xhr[name] = x;
        x.send();
      }).then(function (buffer) {
          // BUILD24: the cache is written after the bundle has been opened and dropped, not beside the load (beside it, the first open was slower in WebKit)
          if (cache) WTBundle.pending[name] = function () { store(cache, new Response(buffer)); };
          return buffer;
      });
    }
    var open = (typeof caches !== 'undefined' && caches.open) ? caches.open(box).catch(function () { return null; }) : Promise.resolve(null);
    open.then(function (cache) {
      if (!cache) return fromNet(null);
      return cache.match(url).then(function (hit) { return hit ? hit.arrayBuffer() : fromNet(cache); }, function () { return fromNet(cache); });
    }).then(function (buffer) {
      if (WTBundle.turn[name] !== turn) return;
      try { FS.unlink('/tmp/' + name); } catch (e) {}
      FS.createDataFile('/tmp', name, new Uint8Array(buffer), true, false, true);   // canOwn: the file system keeps this array, no second copy
      WTBundle.state[name] = 1;
    }).catch(function () { if (WTBundle.turn[name] === turn) WTBundle.state[name] = -1; });
  },

  WT_BundleGot__deps: ['$WTBundle'],
  WT_BundleGot: function (namePtr) { return WTBundle.got[UTF8ToString(namePtr)] || 0; },

  WT_BundleState__deps: ['$WTBundle'],
  WT_BundleState: function (namePtr) {
    var s = WTBundle.state[UTF8ToString(namePtr)];
    return s === undefined ? -1 : s;
  },

  // forget = 1: the file did not open, so the cached copy goes too
  WT_BundleDrop__deps: ['$WTBundle', '$FS'],
  WT_BundleDrop: function (namePtr, forget) {
    var name = UTF8ToString(namePtr), url = WTBundle.urls[name];
    var x = WTBundle.xhr[name];
    if (x && WTBundle.state[name] === 0) { WTBundle.turn[name]++; try { x.abort(); } catch (e) {} }   // CR2: stop a download that is still running
    else if (WTBundle.state[name] === 0) WTBundle.turn[name]++;
    delete WTBundle.xhr[name];
    delete WTBundle.got[name];
    try { FS.unlink('/tmp/' + name); } catch (e) {}
    if (forget && url && typeof caches !== 'undefined') caches.open('wt-bundles-v1').then(function (c) { return c.delete(url); }).catch(function () {});
    var write = WTBundle.pending[name];
    if (write && !forget) setTimeout(write, 2000);
    delete WTBundle.pending[name];
    delete WTBundle.state[name];
    delete WTBundle.urls[name];
  }
});
