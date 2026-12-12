using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.SceneManagement;
using WorldTour.World.Gameplay;

namespace WorldTour.World.Steam15
{
    /// <summary>
    /// Stage 15B: the debug way into the steampunk place. Only exists when the switch is on AND the page has wt_test in its URL (not a way in for players; it is not on the tour map).
    /// Test hook: SendMessage('Steam15', 'Go', cmd). cmd = 'enter' | 'leave' | 'mem:&lt;tag&gt;' | 'pos' | 'tp:x,z' | 'walkto:x,z' | 'face:x,z' | 'refuel:&lt;id&gt;' | 'cam:x,y,z,tx,ty,tz'.
    /// 'enter' is the real thing: the game's own door (WorldGame.GoThroughDoor) into the scene from the place bundle. Natalia, Bellatrix and the camera are carried over from the hub
    /// (so no copy of their meshes is in the bundle) and the hub goes out through an empty transition scene BEFORE the download (the heap rule). Log lines S15_* are read by the tests.
    /// </summary>
    [DefaultExecutionOrder(32000)]
    public sealed class Steam15Host : MonoBehaviour
    {
        public const string ObjectName = "Steam15", PlaceId = "steam15";
        static Steam15Host _inst;
        string _scenePath = "";
        readonly List<GameObject> _carried = new List<GameObject>();
        bool _inPlace, _busy;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { _inst = null; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (_inst != null || !Steam15Switch.On) return;
            if ((Application.absoluteURL ?? "").IndexOf("wt_test", StringComparison.OrdinalIgnoreCase) < 0) return;
            var go = new GameObject(ObjectName);
            DontDestroyOnLoad(go);
            _inst = go.AddComponent<Steam15Host>();
            SceneManager.sceneLoaded += _inst.OnSceneLoaded;
            Debug.Log("S15_HOST ready");
        }

        void OnSceneLoaded(Scene s, LoadSceneMode m)
        {
            if (m != LoadSceneMode.Single || s.path == _scenePath || s.name == "PlaceTransition") return;
            if (_carried.Count == 0) return;
            foreach (var g in _carried) if (g != null) Destroy(g);   // the hub brings its own Natalia, Bellatrix and camera
            _carried.Clear();
        }

        public void Go(string cmd)
        {
            if (cmd == null) return;
            if (cmd == "enter") { if (!_busy) StartCoroutine(Enter()); }
            else if (cmd == "leave") Steam15Place.LeaveNow();
            else if (cmd.StartsWith("mem:")) LogMem(cmd.Substring(4));
            else if (cmd == "pos") LogPos();
            else if (cmd.StartsWith("shotcam:")) { var f = cmd.Substring(8).Split(','); if (f.Length >= 6) { _shotPos = new Vector3(P(f[0]), P(f[1]), P(f[2])); _shotAt = new Vector3(P(f[3]), P(f[4]), P(f[5])); _shotFov = f.Length > 6 ? P(f[6]) : 60f; _shot = true; } }
            else if (cmd == "shotcam:off") _shot = false;
            else if (cmd.StartsWith("tp:")) { var v = Xz(cmd.Substring(3)); var g = WorldGame.Instance; if (g != null && g.Player != null) { g.Player.Place(new Vector3(v.x, 0, v.y)); LogPos(); } }
            else if (cmd.StartsWith("walkto:")) { var v = Xz(cmd.Substring(7)); var g = WorldGame.Instance; if (g != null && g.Player != null) { g.Player.WalkTo(new Vector3(v.x, 0, v.y)); Debug.Log("S15_WALKTO " + v.x + "," + v.y + " reached=" + g.Player.LastPathReached); } }
            else if (cmd.StartsWith("refuel:")) { foreach (var r in FindObjectsByType<Steam15Refuel>(FindObjectsSortMode.None)) if (r.stationId == cmd.Substring(7)) { Debug.Log("S15_REFUEL_DIST " + r.stationId + " " + r.Distance().ToString("F2")); } }
            else if (cmd.StartsWith("cam:")) { var f = cmd.Substring(4).Split(','); var c = Camera.main; var gm = WorldGame.Instance; if (gm != null && gm.Follow != null) gm.Follow.frozen = true; if (c != null && f.Length == 6) { c.transform.position = new Vector3(P(f[0]), P(f[1]), P(f[2])); c.transform.LookAt(new Vector3(P(f[3]), P(f[4]), P(f[5]))); } }
        }

        static float P(string s) { return float.Parse(s, System.Globalization.CultureInfo.InvariantCulture); }
        static Vector2 Xz(string s) { var f = s.Split(','); return new Vector2(P(f[0]), P(f[1])); }

        void LogPos()
        {
            var g = WorldGame.Instance; if (g == null || g.Player == null) { Debug.Log("S15_POS none"); return; }
            var p = g.Player.transform.position; var d = g.Dog != null ? g.Dog.transform.position : Vector3.zero;
            Debug.Log("S15_POS " + p.x.ToString("F2") + " " + p.y.ToString("F2") + " " + p.z.ToString("F2") + " dog " + d.x.ToString("F2") + " " + d.y.ToString("F2") + " " + d.z.ToString("F2") + " scene=" + SceneManager.GetActiveScene().name + " place=" + g.PlaceId);
        }

        public static void LogMem(string tag)
        {
            Debug.Log("S15_MEM " + tag + " total=" + (Profiler.GetTotalAllocatedMemoryLong() >> 20) + " reserved=" + (Profiler.GetTotalReservedMemoryLong() >> 20) + " mono=" + (Profiler.GetMonoUsedSizeLong() >> 20) +
                      " gfx=" + (Profiler.GetAllocatedMemoryForGraphicsDriver() >> 20) + " unusedReserved=" + (Profiler.GetTotalUnusedReservedMemoryLong() >> 20));
        }

        void Carry(GameObject g)
        {
            if (g == null || _carried.Contains(g)) return;
            if (g.transform.parent != null) g.transform.SetParent(null, true);
            DontDestroyOnLoad(g); _carried.Add(g);
        }

        IEnumerator Enter()
        {
            _busy = true;
            var game = WorldGame.Instance;
            if (game == null || game.Player == null) { Debug.Log("S15_FAIL no game"); _busy = false; yield break; }
            float t0 = Time.realtimeSinceStartup;
            Debug.Log("S15_LOADER_START");
            LogMem("before");
            Vector3 here = game.Player.transform.position;
            // Natalia, Bellatrix and the camera ride over the hub's unloading
            string u = Application.absoluteURL ?? "";   // box 2c diagnosis (wt_test only): ?s15skip=cam,marker,spike leaves that one out of the carry
            Carry(game.Player.gameObject); if (game.Dog != null) Carry(game.Dog.gameObject); if (game.Cam != null && u.IndexOf("skipcam", StringComparison.Ordinal) < 0) Carry(game.Cam.gameObject);   // 2c: NOT carrying it leaves the place with no camera (black screen); carrying it is what makes the hub's test loggers throw NullReferenceException
            if (game.Player.marker != null && u.IndexOf("skipmarker", StringComparison.Ordinal) < 0) Carry(game.Player.marker.gameObject);
            var spike = FindFirstObjectByType<SpikeStatus>(); if (spike != null && u.IndexOf("skipspike", StringComparison.Ordinal) < 0) Carry(spike.gameObject);
            game.BeginCard();   // the game idles while no hub is there (no talk, no walk)
            var ui = FindFirstObjectByType<WorldUi>(); if (ui != null) ui.FadeTo(1f, 0.2f);
            var path = new string[1];
            yield return PlaceBundles.Fetch(PlaceId, path);
            if (PlaceBundles.LastError.Length > 0)
            {
                Debug.Log("S15_FAIL " + PlaceBundles.LastError); _busy = false;
                game.EndCard(); if (ui != null) ui.FadeTo(0f, 0.2f); yield break;
            }
            Debug.Log("S15_BUNDLE_DOWNLOADED sec=" + PlaceBundles.LastDownloadSeconds.ToString("F2"));
            LogMem("downloaded");
            _scenePath = path[0];
            game.GoThroughDoor(_scenePath, here);
            float guard = Time.realtimeSinceStartup + 90f;
            while (Time.realtimeSinceStartup < guard && !(SceneManager.GetActiveScene().path == _scenePath && game.IsFree && game.PlaceId.Length > 0 && WorldGame.Instance.Player != null && FindFirstObjectByType<Steam15Place>() != null)) yield return null;
            yield return null; yield return null;
            Debug.Log("S15_READY sec=" + (Time.realtimeSinceStartup - t0).ToString("F2"));
            if (PlaceBundles.UnloadAfterScene) yield return PlaceBundles.Leave(PlaceId);
            LogMem("in");
            _inPlace = true; _busy = false;
            Debug.Log("S15_INFO renderers=" + FindObjectsByType<Renderer>(FindObjectsSortMode.None).Length + " lods=" + FindObjectsByType<LODGroup>(FindObjectsSortMode.None).Length + " colliders=" + FindObjectsByType<Collider>(FindObjectsSortMode.None).Length);
            LogPos();
        }

        bool _shot; Vector3 _shotPos, _shotAt; float _shotFov = 60f;
        /// <summary>Box 2c test hook: a hand-set camera for the shots ("shotcam:x,y,z,tx,ty,tz[,fov]"), applied after everything else moves the game camera.</summary>
        void LateUpdate()
        {
            if (!_shot) return;
            var g = WorldGame.Instance; var c = g != null ? g.Cam : null; if (c == null) return;
            c.transform.SetPositionAndRotation(_shotPos, Quaternion.LookRotation(_shotAt - _shotPos, Vector3.up)); c.fieldOfView = _shotFov;
        }

        void Update()
        {
            if (_inPlace && SceneManager.GetActiveScene().path != _scenePath && SceneManager.GetActiveScene().name != "PlaceTransition") { _inPlace = false; StartCoroutine(AfterLeave()); }
        }

        IEnumerator AfterLeave()
        {
            yield return PlaceBundles.Leave(PlaceId);
            var game = WorldGame.Instance;
            float guard = Time.realtimeSinceStartup + 60f;
            while (Time.realtimeSinceStartup < guard && !(game != null && game.IsFree)) yield return null;
            yield return null;
            LogMem("left");
            Debug.Log("S15_LEFT scene=" + SceneManager.GetActiveScene().name);
        }
    }
}
