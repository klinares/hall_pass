using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;

namespace WorldTour.World
{
    /// <summary>
    /// The 12.6 "one scene AssetBundle per place" loader, written for one place now and meant to be reused for every place (DECISIONS "## 12.6 plan"). Nothing here knows the steampunk world.
    /// Layout next to the game's index.html: <c>Bundles/places.json</c> = {"places":[{"id":"steam15","file":"steam15_&lt;hash&gt;.bundle","hash":"&lt;hash128&gt;","scene":"Assets/..."}]}.
    /// <see cref="Enter"/>: loads the index once, downloads the bundle (hash in the file name, so Unity's cache is safe), then loads the scene (Single) from it.
    /// <see cref="Leave"/>: call it AFTER the next scene has replaced the place's: Unload(false), then Resources.UnloadUnusedAssets and a GC (the memory rule).
    /// URLs are absolute, built from Application.absoluteURL (a relative URL fails in WebGL player builds).
    /// </summary>
    public static class PlaceBundles
    {
        [Serializable] public sealed class Entry { public string id, file, hash, scene, needs; }
        [Serializable] sealed class Index { public Entry[] places; }

        /// <summary>12.6 step 1 (SPEED126): the index the build embeds in the player (Resources/Bundles126.txt, written only by a build with the switch on and removed after it). With it <see cref="Has"/> works from the first frame, with no request at all (so a build with the switch off makes none either).
        /// <c>needs</c> on an entry = comma-separated ids of bundles to download first (the shared bundle).</summary>
        public const string EmbeddedName = "Bundles126";
        static Dictionary<string, Entry> _index;
        static bool _embeddedTried, _fileLoaded;
        static readonly Dictionary<string, AssetBundle> _loaded = new Dictionary<string, AssetBundle>();
        public static string LastError { get; private set; } = "";
        /// <summary>Box 1b loader options (all default off = box 1 behaviour). TransitionFirst: leave the old place through an empty scene and free memory BEFORE the download.
        /// UnloadAfterScene: Unload(false) of the scene bundle as soon as its scene is loaded (its file buffer goes). IndexName: which index file to read.</summary>
        public static bool TransitionFirst, UnloadAfterScene;
        /// <summary>15D (STEAM15J): the town switch of Brasswick (people, dogs, ten floor stickers), set by Steam15TownSwitch. Off: Brasswick has no stickers of its own (no pill count, no book page).</summary>
        public static bool Steam15Town;
        public static string IndexName = "places.json";
        public static float LastDownloadSeconds { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { _index = null; _embeddedTried = false; _fileLoaded = false; _loaded.Clear(); LastError = ""; TransitionFirst = false; UnloadAfterScene = false; Steam15Town = false; IndexName = "places.json"; }

        public static string BaseUrl
        {
            get
            {
                string u = Application.absoluteURL;
                if (string.IsNullOrEmpty(u)) return "Bundles/";
                return new Uri(new Uri(u), "Bundles/").ToString();
            }
        }

        /// <summary>True when the index has been read and names the place. (The scene-checks the switches make, like Application.CanStreamedLevelBeLoaded, ask this too.)</summary>
        public static bool Has(string id) { Embedded(); return _index != null && !string.IsNullOrEmpty(id) && _index.ContainsKey(id); }
        /// <summary>The check the travel code uses in place of Application.CanStreamedLevelBeLoaded: in the player's scene list, or in a bundle this build carries.</summary>
        public static bool Can(string scene) { return Application.CanStreamedLevelBeLoaded(scene) || Has(scene); }
        /// <summary>True when this build carries bundles at all (the embedded index exists).</summary>
        public static bool Any { get { Embedded(); return _index != null && _index.Count > 0; } }

        static void Embedded()
        {
            if (_embeddedTried) return;
            _embeddedTried = true;
            if (Application.isEditor) return;
            var ta = Resources.Load<TextAsset>(EmbeddedName);
            if (ta == null) return;
            Merge(ta.text);
            Resources.UnloadAsset(ta);
        }

        static void Merge(string json)
        {
            var idx = JsonUtility.FromJson<Index>(json);
            if (_index == null) _index = new Dictionary<string, Entry>();
            if (idx != null && idx.places != null) foreach (var e in idx.places) _index[e.id] = e;
        }
        public static bool IsLoaded(string id) { return _loaded.ContainsKey(id); }

        public static IEnumerator LoadIndex()
        {
            Embedded();
            if (_fileLoaded) yield break;
            using (var req = UnityWebRequest.Get(BaseUrl + IndexName))
            {
                req.timeout = 30;   // CR2
                yield return req.SendWebRequest();
                if (req.result != UnityWebRequest.Result.Success) { LastError = "index: " + req.error; yield break; }
                Merge(req.downloadHandler.text);
                _fileLoaded = true;
            }
            if (IpadProfile.On && IndexName == "places.json")
            {
                // Stage 21: an optional second index for the iPad profile (places_ipad.json): bundles built for the texture formats iOS has (ETC2) replace the desktop ones. A site without it keeps places.json.
                using (var req2 = UnityWebRequest.Get(BaseUrl + "places_ipad.json"))
                {
                    req2.timeout = 30;   // CR2
                    yield return req2.SendWebRequest();
                    if (req2.result == UnityWebRequest.Result.Success) Merge(req2.downloadHandler.text);
                }
            }
        }

        static IEnumerator Download(Entry e)
        {
            if (_loaded.ContainsKey(e.id)) yield break;
            float t0 = Time.realtimeSinceStartup;
            string url = BaseUrl + e.file;
            if (BundleFile.Wanted(e.id))
            {   // HEAP1: the file stays out of the wasm heap; on any failure the old download below runs
                AssetBundle fromFile = null;
                yield return BundleFile.Load(e.id, e.file, url, b => fromFile = b);
                if (BundleFile.Stalled) { LastError = "bundle: stalled"; yield break; }   // CR2: the retry card, not a second wait
                if (fromFile != null) { _loaded[e.id] = fromFile; LastDownloadSeconds += Time.realtimeSinceStartup - t0; yield break; }
            }
            UnityWebRequest req = !string.IsNullOrEmpty(e.hash) ? UnityWebRequestAssetBundle.GetAssetBundle(url, Hash128.Parse(e.hash), 0u) : UnityWebRequestAssetBundle.GetAssetBundle(url);
            using (req)
            {
                var op = req.SendWebRequest();
                var watch = new StallWatch();   // CR2
                while (!op.isDone)
                {
                    float p = req.downloadProgress;
                    if (p < 1f && watch.Stalled(req.downloadedBytes + (double)Mathf.Max(0f, p), Time.unscaledDeltaTime)) req.Abort();
                    yield return null;
                }
                if (req.result != UnityWebRequest.Result.Success) { LastError = "bundle: " + req.error; yield break; }
                _loaded[e.id] = DownloadHandlerAssetBundle.GetContent(req);
            }
            LastDownloadSeconds += Time.realtimeSinceStartup - t0;
        }

        /// <summary>Unload(false) of the place's bundle and the bundles it needs (what the scene loaded stays, it is the objects' own data). No frees: the caller's Resources.UnloadUnusedAssets does that. Safe to call twice.</summary>
        public static void Release(string id)
        {
            Entry e;
            AssetBundle b;
            if (_index != null && _index.TryGetValue(id, out e) && !string.IsNullOrEmpty(e.needs))
                foreach (string n in e.needs.Split(',')) if (_loaded.TryGetValue(n.Trim(), out b)) { _loaded.Remove(n.Trim()); if (b != null) b.Unload(false); }
            if (_loaded.TryGetValue(id, out b)) { _loaded.Remove(id); if (b != null) b.Unload(false); }
            BundleFile.Drop(id);   // HEAP1
        }

        /// <summary>Downloads the place's bundle (once) and loads its scene as the only scene. Sets <see cref="LastError"/> and stops on any failure.</summary>
        public static IEnumerator Enter(string id)
        {
            LastError = "";
            if (!Has(id)) yield return LoadIndex();   // an embedded entry needs no index file
            if (_index == null) yield break;
            if (TransitionFirst) yield return ToTransition();
            Entry e;
            if (!_index.TryGetValue(id, out e)) { LastError = "no such place: " + id; yield break; }
            LastDownloadSeconds = 0f;
            if (!string.IsNullOrEmpty(e.needs))
                foreach (string n in e.needs.Split(','))
                {
                    Entry ne;
                    if (!_index.TryGetValue(n.Trim(), out ne)) { LastError = "no such place: " + n; yield break; }
                    yield return Download(ne);
                    if (LastError.Length > 0) yield break;
                }
            yield return Download(e);
            if (LastError.Length > 0) yield break;
            var b = _loaded[id];
            string scene = !string.IsNullOrEmpty(e.scene) ? e.scene : b.GetAllScenePaths()[0];
            AsyncOperation op = SceneManager.LoadSceneAsync(scene, LoadSceneMode.Single);
            if (op == null) { LastError = "scene: " + scene; yield break; }
            yield return op;
            if (UnloadAfterScene) Release(id);
        }

        /// <summary>Box 2: the first half of <see cref="Enter"/> for a caller that loads the scene itself (the game's door): index, the optional transition, the download. Leaves the bundle held;
        /// returns the scene path through <paramref name="scenePath"/> (a one-element array). Call <see cref="Leave"/> once the scene is up.</summary>
        public static IEnumerator Fetch(string id, string[] scenePath)
        {
            LastError = "";
            if (!Has(id)) yield return LoadIndex();   // an embedded entry needs no index file
            if (_index == null) yield break;
            if (TransitionFirst) yield return ToTransition();
            Entry e;
            if (!_index.TryGetValue(id, out e)) { LastError = "no such place: " + id; yield break; }
            LastDownloadSeconds = 0f;
            if (!string.IsNullOrEmpty(e.needs))
                foreach (string n in e.needs.Split(','))
                {
                    Entry ne;
                    if (!_index.TryGetValue(n.Trim(), out ne)) { LastError = "no such place: " + n; yield break; }
                    yield return Download(ne);
                    if (LastError.Length > 0) yield break;
                }
            yield return Download(e);
            if (LastError.Length > 0) yield break;
            scenePath[0] = !string.IsNullOrEmpty(e.scene) ? e.scene : _loaded[id].GetAllScenePaths()[0];
        }

        /// <summary>Makes a new empty scene the active one, unloads every other scene (the place she is leaving), then frees what nothing uses: the heap is low before the next download starts.
        /// No scene in the build list is needed. DontDestroyOnLoad objects stay.</summary>
        public static IEnumerator ToTransition()
        {
            var t = SceneManager.CreateScene("PlaceTransition");
            SceneManager.SetActiveScene(t);
            var ops = new List<AsyncOperation>();
            for (int i = 0; i < SceneManager.sceneCount; i++) { var s = SceneManager.GetSceneAt(i); if (s != t && s.isLoaded) { var o = SceneManager.UnloadSceneAsync(s); if (o != null) ops.Add(o); } }
            foreach (var o in ops) yield return o;
            yield return Resources.UnloadUnusedAssets();
            GC.Collect();
            yield return null;
        }

        /// <summary>After another scene has replaced the place's: frees the bundle's data and everything that nothing uses any more.</summary>
        public static IEnumerator Leave(string id)
        {
            Release(id);
            yield return Resources.UnloadUnusedAssets();
            GC.Collect();
        }
    }
}
