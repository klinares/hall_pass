using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;
using WorldTour.Game;
using WorldTour.Game.Audio;
using WorldTour.Game.Ui;
using WorldTour.World.Art12;
using WorldTour.World.Characters12;
using WorldTour.World.Gameplay;

namespace WorldTour.World.Dogs125
{
    /// <summary>
    /// Stage 12.5 (DOGS): the dogs in the neighborhood, from <c>StreamingAssets/dogs125.json</c>, spawned at run time (the Hub12 scene is not touched). Only made when the switch is on
    /// (<see cref="Dogs125Switch"/>); with it off none of this runs and the file is never read. A second after she arrives, one dog a frame (like the townspeople) is made: on a lead beside a walker on the
    /// main street, four off lead in the park's dog run with a ball, one asleep outside the bakery, one in a bike basket, a puppy in the pet shop window. They wag and look up when she comes near. E or a click pets
    /// one (a happy dance, hearts, the owner's line on a card); petting every dog gives a sticker once. Bellatrix greets a dog she meets (sniff, play bow, wag). Dogs are never battle targets: the battle view steps any
    /// of them in the circle aside like the townspeople (each dog has an Animator, which is how that view finds characters). Log lines: WT_DOGS125 spawned=n area=a, pet, line, sticker, greet; test lines WT_DOGS125_TARGETS and _WHERE.
    /// Test hook (only with ?wt_test): SendMessage('WorldGame','TestDogs125','where'|'pet:&lt;n&gt;'|'tp:&lt;n&gt;'|'visit'|'sheet'|'unsheet'|'reset').
    /// </summary>
    public sealed class Dogs125Host : MonoBehaviour
    {
        public const string ObjectName = "Dogs125";
        public const float PetRange = 2.2f, PendingRange = 1.9f;

        public static Dogs125Host Instance { get; private set; }
        public static Dogs125Data Data { get; private set; }
        public static Dogs125State State { get; private set; } = new Dogs125State();
        public static Transform PlayerT { get; private set; }
        public static string AreaNow { get; private set; } = "";
        public static int Spawned { get { return Instance != null ? Instance._dogs.Count : 0; } }

        readonly List<Dogs125Dog> _dogs = new List<Dogs125Dog>();
        readonly Dictionary<string, Dog125Model> _models = new Dictionary<string, Dog125Model>();
        readonly List<Dogs125Dog> _sheet = new List<Dogs125Dog>();
        readonly List<Heart> _hearts = new List<Heart>();
        readonly List<string> _ids = new List<string>();
        Dogs125Run _run;
        WorldGame _game;
        WorldUi _ui;
        Transform _root;
        Material _mat;
        Build12 _build;
        bool _bound, _setupRunning, _dataTried, _busy;
        float _nextTargets;
        Dogs125Dog _pending, _greetDog;
        Transform _greetAnchor;
        float _greetEnd, _greetNext, _nextGreetDbg;
        Transform _savedTarget; float _savedFollow;
        Dogs125Bow _bow;

        struct Heart { public Transform T; public float Start; public Vector3 From; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Instance = null; Data = null; State = new Dogs125State(); PlayerT = null; AreaNow = ""; Dogs125Props.Forget(); }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (Instance != null) return;
            if (UnityEngine.Object.FindFirstObjectByType<PlayerController>() == null) return;   // only the 3D world
            if (!Dogs125Switch.On)
            {
                if ((Application.absoluteURL ?? "").IndexOf("wt_test", StringComparison.OrdinalIgnoreCase) >= 0) Debug.Log("WT_DOGS125 off reason=switch");
                return;
            }
            var go = new GameObject(ObjectName);
            DontDestroyOnLoad(go);
            go.AddComponent<Dogs125Host>();
        }

        void Awake() { Instance = this; Dogs125Bridge.TestHook = TestCommand; }
        void OnEnable() { SceneManager.sceneLoaded += OnLoaded; }
        void OnDisable() { SceneManager.sceneLoaded -= OnLoaded; }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (Dogs125Bridge.TestHook == (Func<string, bool>)TestCommand) Dogs125Bridge.TestHook = null;
        }

        static bool TestMode { get { return WorldGame.TestMode; } }
        static string F(float v) { return v.ToString("0.0", CultureInfo.InvariantCulture); }
        static float Flat(Vector3 a, Vector3 b) { a.y = 0f; b.y = 0f; return Vector3.Distance(a, b); }

        // ---------------------------------------------------------------- data and scenes

        IEnumerator Start()
        {
            yield return LoadData();
            Scene active = SceneManager.GetActiveScene();
            if (active.IsValid() && active.isLoaded && !_setupRunning) StartCoroutine(SetupWhenReady(active));
        }

        IEnumerator LoadData()
        {
            if (_dataTried) yield break;
            _dataTried = true;
            string url = Application.streamingAssetsPath.TrimEnd('/') + "/" + Dogs125Data.FileName;
            if (url.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || url.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) url += "?v=" + DateTime.UtcNow.Ticks;
            else if (!url.Contains("://")) url = "file://" + url;
            string text = null;
            using (UnityWebRequest req = UnityWebRequest.Get(url))
            {
                yield return req.SendWebRequest();
                if (req.result == UnityWebRequest.Result.Success) text = req.downloadHandler.text;
            }
            SetData(text);
        }

        /// <summary>Reads the data text (null or bad = no dogs and a log line) and the save's petted list.</summary>
        public static void SetData(string text)
        {
            var problems = new List<string>();
            Data = Dogs125Data.Parse(text, problems);
            foreach (string p in problems) Debug.LogWarning("[dogs125] " + p);
            Debug.Log("WT_DOGS125 data dogs=" + Data.dogs.Count + " problems=" + problems.Count);
            ReloadState();
        }

        static void ReloadState()
        {
            if (Boot.Store != null && Boot.Store.Blob != null) State = Dogs125Save.Read(Boot.Store.Blob);
        }

        void OnLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Single) return;
            Forget();
            if (!_setupRunning) StartCoroutine(SetupWhenReady(scene));
        }

        void Forget()
        {
            ClearAll();
            AreaNow = ""; PlayerT = null; _bound = false; _ui = null;
        }

        void ClearAll()
        {
            if (_greetDog != null) EndGreet();
            if (_root != null) Destroy(_root.gameObject);
            _root = null; _run = null; _pending = null; _busy = false;
            _dogs.Clear(); _sheet.Clear(); _hearts.Clear(); _ids.Clear();
            foreach (Dog125Model m in _models.Values) if (m.Mesh != null) Destroy(m.Mesh);
            _models.Clear();
            if (_ui != null) _ui.SetPin("dogs125_near", "", Vector2.zero, false);
        }

        IEnumerator SetupWhenReady(Scene scene)
        {
            _setupRunning = true;
            float waited = 0f;
            while (waited < 25f && !(Data != null && WorldGame.Instance != null && WorldGame.Instance.Player != null && WorldGame.Instance.Player.gameObject.scene == scene)) { waited += Time.unscaledDeltaTime; yield return null; }
            _setupRunning = false;
            if (Data == null || WorldGame.Instance == null || WorldGame.Instance.Player == null || !scene.IsValid() || !scene.isLoaded || SceneManager.GetActiveScene() != scene) yield break;
            // the first second after arrival is left alone (no frame over 100 ms): the people wake first
            float t = 0f;
            while (t < 1.2f) { t += Time.unscaledDeltaTime; yield return null; }
            if (SceneManager.GetActiveScene() != scene) yield break;
            _setupRunning = true;
            yield return Apply(scene);
            _setupRunning = false;
        }

        bool TryBind()
        {
            if (_bound) return true;
            if (WorldGame.Instance == null) return false;
            _ui = UnityEngine.Object.FindFirstObjectByType<WorldUi>();
            if (_ui == null) return false;
            _game = WorldGame.Instance;
            PlayerT = _game.Player != null ? _game.Player.transform : null;
            _bound = true;
            var prev = WorldInput.ClickUsed;
            WorldInput.ClickUsed = p => OnClick(p) || (prev != null && prev(p));
            return true;
        }

        static bool IsHub(Scene scene, WorldGame g)
        {
            return g != null && !g.InInterior && g.PlaceId == "hub" && (scene.name ?? "").StartsWith("Hub12", StringComparison.Ordinal);
        }

        // ---------------------------------------------------------------- spawning

        IEnumerator Apply(Scene scene)
        {
            if (!TryBind()) yield break;
            ClearAll();
            ReloadState();
            State.NewVisit();
            string area = IsHub(scene, _game) ? "hub" : "";
            AreaNow = area;
            if (area.Length == 0) { Debug.Log("WT_DOGS125 spawned=0 area=" + (string.IsNullOrEmpty(_game.PlaceId) ? "none" : _game.PlaceId)); yield break; }
            Material mat = Char12Live.Set != null ? Char12Live.Set.material : null;
            if (mat == null) { Debug.LogWarning("[dogs125] no character material in this build: no dogs"); Debug.Log("WT_DOGS125 spawned=0 area=hub"); yield break; }
            _mat = mat;
            var r = new GameObject("Dogs125Root");
            SceneManager.MoveGameObjectToScene(r, scene);
            _root = r.transform;
            _build = new Build12(7000, 36000);
            foreach (Dog125Entry e in Data.dogs) _ids.Add(e.id);
            HideOldRunDogs(scene);
            int leadsWanted = 0; foreach (Dog125Entry en in Data.dogs) if (en.place != "run" && en.place != "bakery" && en.place != "basket" && en.place != "window") leadsWanted++;
            List<Town12Walker> owners = PickOwners(leadsWanted);
            Town12Walker rider = PickRider();
            Hub12Walk walk = UnityEngine.Object.FindFirstObjectByType<Hub12Walk>();
            int nextOwner = 0, runIndex = 0;
            foreach (Dog125Entry e in Data.dogs)
            {
                if (_root == null || SceneManager.GetActiveScene() != scene) yield break;
                DogLook l = Dogs125Looks.Get(e.look);
                if (l == null) { Debug.LogWarning("[dogs125] unknown look " + e.look + " for " + e.id); continue; }
                Dog125Model m;
                if (!_models.TryGetValue(l.Id, out m)) { m = Dogs125Mesh.Build(_build, l); _models[l.Id] = m; }
                var go = new GameObject("Dog_" + e.id);
                go.transform.SetParent(_root, false);
                var d = go.AddComponent<Dogs125Dog>();
                Dogs125Dog.Role role = e.place == "run" ? Dogs125Dog.Role.Run : e.place == "bakery" ? Dogs125Dog.Role.Sleep : e.place == "basket" ? Dogs125Dog.Role.Basket : e.place == "window" ? Dogs125Dog.Role.Window : Dogs125Dog.Role.Lead;
                bool placed = false;
                d.Setup(e, m, mat, role);
                switch (role)
                {
                    case Dogs125Dog.Role.Lead:
                        if (nextOwner < owners.Count)
                        {
                            Town12Walker w = owners[nextOwner++];
                            if (WorldTour.World.LiteLevel.On && WorldTour.World.LiteLevel.Pin != null) WorldTour.World.LiteLevel.Pin(w.gameObject);   // Lite hides every second walker: the owner of a lead dog stays shown (another walker is hidden instead)
                            d.Owner = w.transform; d.OwnerWalker = w;
                            go.transform.position = w.transform.position + w.transform.right * 0.85f;
                            go.transform.rotation = w.transform.rotation;
                            placed = true;
                        }
                        break;
                    case Dogs125Dog.Role.Run:
                        if (_run == null) _run = MakeRun(walk);
                        d.Park = _run; _run.Dogs.Add(d);
                        go.transform.position = _run.RandomPoint();
                        go.transform.rotation = Quaternion.Euler(0f, runIndex++ * 97f, 0f);
                        placed = true;
                        break;
                    case Dogs125Dog.Role.Sleep:
                    {
                        Vector3 spot = BakerySpot(walk);
                        d.Home = spot; go.transform.position = spot;
                        go.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
                        placed = true;
                        break;
                    }
                    case Dogs125Dog.Role.Basket:
                        if (rider != null)
                        {
                            go.transform.SetParent(rider.transform, false);
                            go.transform.localPosition = new Vector3(0f, 0.9f, 0.62f);
                            go.transform.localRotation = Quaternion.identity;
                            go.transform.localScale = Vector3.one;
                            MakeBasket(rider.transform);
                            placed = true;
                        }
                        break;
                    case Dogs125Dog.Role.Window:
                    {
                        Vector3 spot = WindowSpot();
                        d.Home = spot; go.transform.position = spot;
                        go.transform.rotation = Quaternion.Euler(0f, 180f, 0f);   // looks out at the street
                        MakeCushion(spot);
                        placed = true;
                        break;
                    }
                }
                if (!placed) { Destroy(go); Debug.Log("WT_DOGS125 skip id=" + e.id + " place=" + e.place + " (no anchor)"); continue; }
                _dogs.Add(d);
                yield return null;   // one dog a frame
            }
            if (_run != null) MakeBall();
            _build = null;
            Debug.Log("WT_DOGS125 spawned=" + _dogs.Count + " area=" + area + " run=" + (_run != null ? _run.Dogs.Count : 0) + " owners=" + owners.Count + " rider=" + (rider != null ? 1 : 0) + " petted=" + State.Petted.Count);
        }

        /// <summary>The walkers (people on foot, not riders) whose whole path lies on the main street or its sidewalks: the owners the lead dogs walk with.</summary>
        static List<Town12Walker> PickOwners(int wanted)
        {
            var list = new List<Town12Walker>();
            foreach (Town12Walker w in UnityEngine.Object.FindObjectsByType<Town12Walker>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (w == null || w.path == null || w.path.Length < 2 || w.GetComponent<Town12Pose>() != null) continue;
                if (WorldTour.World.LiteLevel.On && !w.gameObject.activeInHierarchy) continue;   // Lite hides every second walker: no dog on a hidden owner
                Char12Body body = w.GetComponentInChildren<Char12Body>(true);
                if (body == null || body.kind != Char12Body.Kind.Human) continue;
                float len = 0f; bool onStreet = true;
                for (int i = 0; i < w.path.Length; i++)
                {
                    if (i > 0) len += Vector3.Distance(w.path[i - 1], w.path[i]);
                    if (w.path[i].z < 9.0f || w.path[i].z > 22.5f) onStreet = false;
                }
                if (onStreet && len > 12f && w.speed <= 1.5f) list.Add(w);
            }
            list.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            if (WorldTour.World.LiteLevel.On && list.Count < wanted)
            {
                // Lite hides every second walker, so fewer than the lead dogs need are left on the street. Take the shown walkers whose path keeps closest to the street
                // (no hidden walker is brought back: Lite draws no more people than before).
                var extra = new List<KeyValuePair<float, Town12Walker>>();
                foreach (Town12Walker w in UnityEngine.Object.FindObjectsByType<Town12Walker>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                {
                    if (w == null || list.Contains(w) || w.path == null || w.path.Length < 2 || w.GetComponent<Town12Pose>() != null || !w.gameObject.activeInHierarchy || w.speed > 1.5f) continue;
                    Char12Body body = w.GetComponentInChildren<Char12Body>(true);
                    if (body == null || body.kind != Char12Body.Kind.Human) continue;
                    float len = 0f, off = 0f;
                    for (int i = 0; i < w.path.Length; i++)
                    {
                        if (i > 0) len += Vector3.Distance(w.path[i - 1], w.path[i]);
                        off = Mathf.Max(off, Mathf.Max(9.0f - w.path[i].z, w.path[i].z - 22.5f, 0f));
                    }
                    if (len > 12f) extra.Add(new KeyValuePair<float, Town12Walker>(off, w));
                }
                extra.Sort((a, b) => a.Key != b.Key ? a.Key.CompareTo(b.Key) : string.CompareOrdinal(a.Value.name, b.Value.name));
                for (int i = 0; i < extra.Count && list.Count < wanted; i++) list.Add(extra[i].Value);
            }
            return list;
        }

        /// <summary>A rider whose bike has a basket (the curved street's, a back-and-forth path), else any rider.</summary>
        static Town12Walker PickRider()
        {
            Town12Walker any = null;
            foreach (Town12Walker w in UnityEngine.Object.FindObjectsByType<Town12Walker>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                Town12Pose p = w != null ? w.GetComponent<Town12Pose>() : null;
                if (p == null || p.mode != Town12Pose.Mode.Ride) continue;
                if (!w.loop) return w;
                if (any == null) any = w;
            }
            return any;
        }

        // The two dark dogs already in the run look like Bellatrix, who must stay the only shepherd-looking dog: hide them at run time while the new dogs are in town.
        static void HideOldRunDogs(Scene scene)
        {
            int n = 0;
            foreach (GameObject g in scene.GetRootGameObjects())
                foreach (Transform t in g.GetComponentsInChildren<Transform>(true))
                    if (t.name.StartsWith("RunDog") && t.gameObject.activeSelf) { t.gameObject.SetActive(false); n++; }
            Debug.Log("WT_DOGS125 hid_old_run_dogs=" + n);
        }

        Dogs125Run MakeRun(Hub12Walk walk)
        {
            var run = new Dogs125Run { Center = new Vector2(-16.4f, -18.3f), GroundY = walk != null ? walk.Ground(new Vector3(-16.4f, 0f, -18.3f)) : 0.06f };
            // open ground only: shrink until the ring of points on the ellipse is clear of the fence and the gate
            for (int attempt = 0; attempt < 6; attempt++)
            {
                int blocked = 0;
                for (int i = 0; i < 24; i++)
                {
                    float a = i / 24f * Mathf.PI * 2f;
                    Vector3 p = new Vector3(run.Center.x + Mathf.Cos(a) * run.Radius.x, 0f, run.Center.y + Mathf.Sin(a) * run.Radius.y);
                    if (Obstacle.IsBlocked(p, 0.2f)) blocked++;
                }
                if (blocked <= 1) break;
                run.Radius *= 0.85f;
            }
            Debug.Log("WT_DOGS125 run center=" + F(run.Center.x) + ":" + F(run.Center.y) + " radius=" + F(run.Radius.x) + ":" + F(run.Radius.y) + " y=" + F(run.GroundY));
            return run;
        }

        void MakeBall()
        {
            var g = new GameObject("DogBall");
            g.transform.SetParent(_root, false);
            g.AddComponent<MeshFilter>().sharedMesh = Dogs125Props.Ball;
            var mr = g.AddComponent<MeshRenderer>();
            mr.sharedMaterial = _mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _run.Ball = g.transform;
            g.transform.position = new Vector3(_run.Center.x, _run.GroundY + 0.07f, _run.Center.y);
        }

        void MakeBasket(Transform rider)
        {
            var g = new GameObject("DogBasket");
            g.transform.SetParent(rider, false);
            g.transform.localPosition = new Vector3(0f, 0.8f, 0.62f);
            g.AddComponent<MeshFilter>().sharedMesh = Dogs125Props.Basket;
            var mr = g.AddComponent<MeshRenderer>();
            mr.sharedMaterial = _mat;
        }

        void MakeCushion(Vector3 at)
        {
            var g = new GameObject("DogCushion");
            g.transform.SetParent(_root, false);
            g.transform.position = at;
            g.AddComponent<MeshFilter>().sharedMesh = Dogs125Props.Cushion;
            var mr = g.AddComponent<MeshRenderer>();
            mr.sharedMaterial = _mat;
        }

        static bool TryBounds(string group, out Bounds b)
        {
            b = new Bounds(); bool any = false;
            GameObject g = GameObject.Find(group);
            if (g == null) return false;
            foreach (Renderer r in g.GetComponentsInChildren<Renderer>(true)) { if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); }
            return any;
        }

        /// <summary>A clear spot on the sidewalk by the bakery's door, in front of the shop (the shop row's fronts are at z 21.5).</summary>
        static Vector3 BakerySpot(Hub12Walk walk)
        {
            Bounds b; float cx = -7.5f;
            if (TryBounds("Bakery", out b)) cx = b.center.x;
            Vector3 best = new Vector3(cx + 1.6f, 0f, 19.9f);
            float[] dx = { 1.6f, -1.6f, 2.4f, -2.4f, 0.8f, -0.8f, 3.2f };
            float[] zz = { 19.9f, 19.3f, 20.4f };
            bool found = false;
            foreach (float z in zz)
            {
                foreach (float x in dx)
                {
                    Vector3 p = new Vector3(cx + x, 0f, z);
                    if (!Obstacle.IsBlocked(p, 0.35f)) { best = p; found = true; break; }
                }
                if (found) break;
            }
            best.y = walk != null ? walk.Ground(best) : 0.15f;
            Debug.Log("WT_DOGS125 bakery cx=" + F(cx) + " spot=" + F(best.x) + ":" + F(best.z) + " clear=" + (found ? 1 : 0));
            return best;
        }

        static Vector3 WindowSpot()
        {
            Bounds b; float cx = 3.0f, z = 21.0f, y = 0.9f;
            if (TryBounds("PetShop_glass_window_b", out b)) { cx = b.center.x; z = b.max.z + 0.45f; y = b.min.y + 0.03f; }   // the big ground-floor shop window (the small one is an upstairs pane)
            else if (TryBounds("PetShop_glass_window", out b)) { cx = b.center.x; z = b.center.z + 0.45f; y = b.min.y + 0.05f; }
            else if (TryBounds("PetShop", out b)) { cx = b.center.x; }
            Debug.Log("WT_DOGS125 window x=" + F(cx) + " y=" + F(y) + " z=" + F(z));
            return new Vector3(cx, y, z);
        }

        // ---------------------------------------------------------------- every frame

        void Update()
        {
            if (!TryBind()) return;
            if (PlayerT == null && _game.Player != null) PlayerT = _game.Player.transform;
            if (_run != null) _run.Tick(Time.deltaTime);
            // lead dogs wake and sleep with their owner (the people are woken one a frame by Town12People)
            foreach (Dogs125Dog d in _dogs)
                if (d != null && d.Kind == Dogs125Dog.Role.Lead && d.Owner != null) { bool on = d.Owner.gameObject.activeInHierarchy; if (d.gameObject.activeSelf != on) d.gameObject.SetActive(on); }
            UpdateHearts();
            UpdateGreet();
            if (TestMode && Time.unscaledTime >= _nextTargets) { _nextTargets = Time.unscaledTime + 0.4f; try { LogTargets(); } catch (System.Exception) { Debug.Log("WT_TARGETS_SKIP dogs125"); } }
            if (_ui == null || _game.Player == null || !_game.IsFree || _busy || _dogs.Count == 0)
            {
                if (_ui != null && !_busy) _ui.SetPin("dogs125_near", "", Vector2.zero, false);
                return;
            }
            Vector3 p = _game.Player.transform.position;
            Dogs125Dog nearest = null; float best = float.MaxValue; int nKeep37 = 0;
            foreach (Dogs125Dog d in _dogs)
            {
                if (d == null || !d.gameObject.activeInHierarchy || d.Hidden) continue;
                float dd = Flat(p, d.transform.position);
                if (dd < best) { best = dd; nearest = d; }
                if (dd < Cam37Keep.InteractRange && nKeep37 < DogKeys37.Length && d.Model != null) { float hk = d.Model.Look.H; Cam37Keep.OfferBody(DogKeys37[nKeep37++], d.transform.position + Vector3.up * hk * 0.3f, d.transform.position + Vector3.up * (hk + 0.35f)); }   // CAM37
            }
            // a lead dog's owner waits while she is by it (the walker is paused, its Speed set to 0)
            foreach (Dogs125Dog d in _dogs) if (d != null && d.Kind == Dogs125Dog.Role.Lead) HoldOwner(d, d == nearest && best < 3.2f);
            Camera cam = _game.Cam;
            Vector2 anchor = Vector2.zero;
            if (nearest == null || cam == null || best > PetRange + 0.8f) { _ui.SetPin("dogs125_near", "", Vector2.zero, false); }
            else
            {
                Vector3 sp = cam.WorldToScreenPoint(nearest.transform.position + Vector3.up * (nearest.Model.Look.H + 0.35f));
                anchor = sp;
                bool show = best <= PetRange && sp.z > 0f && sp.x > 100f && sp.x < Screen.width - 100f && sp.y > 60f && sp.y < Screen.height - 110f;
                _ui.SetPin("dogs125_near", WorldInput.EText("dog", nearest.Entry.name), sp, show);   // 12.5 part 3: "E: pet <name>" only while E would pet this dog
            }
            if (nearest != null && best <= PetRange) WorldInput.OfferE("dog", best, "pet " + nearest.Entry.name, anchor, false);
            UpdatePipLane(p);
            Keyboard kb = Keyboard.current;
            if (nearest != null && best <= PetRange && kb != null && kb.eKey.wasPressedThisFrame && WorldInput.EWins("dog")) { Pet(nearest); return; }   // 12.5 part 3: the one E arbiter
            if (_pending != null)
            {
                if (!_pending.gameObject.activeInHierarchy) _pending = null;
                else
                {
                    float dp = Flat(p, _pending.transform.position);
                    if (dp <= PendingRange) { Dogs125Dog g = _pending; _pending = null; Pet(g); return; }
                    if (!_game.Player.HasTarget)
                    {
                        Dogs125Dog g = _pending; _pending = null;
                        if (dp <= PendingRange + 1.5f) Pet(g);
                        else if (dp <= 14f) { _pending = g; _game.Player.WalkTo(ApproachPoint(g)); }
                    }
                }
            }
        }

        /// <summary>12.5 part 3 (the Pip click): a keep-out lane from her to the dog she is facing within talk range. A townsperson resting on a path end inside the lane walks on
        /// (WorldInput.InLane), so nobody parks between her and the dog she is about to pet or click. Cleared when she faces no dog.</summary>
        void UpdatePipLane(Vector3 p)
        {
            Dogs125Dog face = null; float fd = float.MaxValue;
            if (_game.Player != null)
            {
                Vector3 fwd = _game.Player.transform.forward; fwd.y = 0f; fwd.Normalize();
                foreach (Dogs125Dog d in _dogs)
                {
                    if (d == null || !d.gameObject.activeInHierarchy || d.Hidden) continue;
                    Vector3 to = d.transform.position - p; to.y = 0f;
                    float dd = to.magnitude;
                    if (dd > PetRange + 1.0f || dd < 0.05f || Vector3.Dot(fwd, to / dd) < 0.5f) continue;
                    if (dd < fd) { fd = dd; face = d; }
                }
            }
            if (face != null) WorldInput.SetLane(p, face.transform.position, 1.0f); else WorldInput.ClearLane();
        }

        Vector3 ApproachPoint(Dogs125Dog d)
        {
            Vector3 from = _game.Player.transform.position, to = d.transform.position;
            Vector3 dir = from - to; dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f) dir = Vector3.back;
            return to + dir.normalized * 1.3f;
        }

        void HoldOwner(Dogs125Dog d, bool hold)
        {
            Town12Walker w = d.OwnerWalker;
            if (w == null) return;
            if (hold && w.enabled)
            {
                w.enabled = false;
                if (w.animator != null) w.animator.SetFloat("Speed", 0f);
            }
            else if (!hold && !w.enabled && !_busy && !HiddenByBattle(w)) w.enabled = true;
        }

        /// <summary>The battle view disables walkers it has stepped aside and hides their renderers; those are left alone here.</summary>
        static bool HiddenByBattle(Town12Walker w)
        {
            foreach (Renderer r in w.GetComponentsInChildren<Renderer>(false)) if (r != null && !r.enabled) return true;
            return false;
        }

        static readonly string[] DogKeys37 = { "dog37a", "dog37b", "dog37c", "dog37d" };
        bool OnClick(Vector2 screen)
        {
            if (_dogs.Count == 0 || _game == null || !_game.IsFree || _game.Cam == null || _game.Player == null || _busy) return false;
            Camera cam = _game.Cam;
            Dogs125Dog hit = null; float best = Screen.height * 0.07f;
            foreach (Dogs125Dog d in _dogs)
            {
                if (d == null || !d.gameObject.activeInHierarchy || d.Hidden) continue;
                float h = d.Model.Look.H;
                Vector3 a = cam.WorldToScreenPoint(d.transform.position + Vector3.up * h * 0.3f), b = cam.WorldToScreenPoint(d.transform.position + Vector3.up * h * 0.8f);
                if (a.z <= 0f) continue;
                float dist = Mathf.Min(Vector2.Distance(screen, a), Vector2.Distance(screen, b));
                if (dist < best) { best = dist; hit = d; }
            }
            if (hit == null) return false;
            if (WorldInput.PersonNearer(screen, best)) return false;   // BUILD39: a townsperson nearer the tap than the dog is theirs
            if (WorldInput.NearestClickOf(screen, "dog") < best) return false;   // 12.5 part 2: a nearer hidden sticker takes the click (Waffles naps under hub sticker 2)
            if (Flat(_game.Player.transform.position, hit.transform.position) <= PendingRange) { Pet(hit); return true; }
            _pending = hit;
            _game.Player.WalkTo(ApproachPoint(hit));
            return true;
        }

        // ---------------------------------------------------------------- petting

        void Pet(Dogs125Dog d)
        {
            if (d == null || Data == null || _busy) return;
            PetOutcome o = Dogs125Rules.Pet(State, d.Entry.id, _ids);
            if (o == PetOutcome.Unknown) return;
            _pending = null;
            if (_game.Player != null) { _game.Player.StopWalking(); _game.Player.Face(d.transform.position); }
            d.Pet(o == PetOutcome.Already ? 1.2f : 3.2f);
            SpawnHearts(d, o == PetOutcome.Already ? 1 : 4);
            WorldTour.Game.Audio.Snd.PetDog();
            Sfx.Play(SfxId.Pop);
            bool all = false; string giftLine = "";
            if (o == PetOutcome.First && Boot.Store != null && Boot.Store.Blob != null)
            {
                Dogs125Save.Write(Boot.Store.Blob, State);
                if (Dogs125Rules.TakeSticker(State, _ids))
                {
                    string gift = Dogs125Save.GiveSticker(Boot.Store.Blob, Data);
                    Dogs125Save.Write(Boot.Store.Blob, State);
                    all = true;
                    if (Data.coins > 0) CoinChip.Notify(Data.coins);
                    giftLine = gift.Length > 0 ? "  " + (string.IsNullOrEmpty(Data.giftName) ? "a gift" : "the " + Data.giftName) + " is in your box" : "";
                    Debug.Log("WT_DOGS125 sticker coins=" + Data.coins + " gift=" + gift);
                }
                _game.FlushWorld();
            }
            Debug.Log("WT_DOGS125 pet id=" + d.Entry.id + " outcome=" + o + " count=" + Dogs125Rules.Count(State, _ids) + " of " + _ids.Count + " breed=" + d.Entry.breed);
            if (o == PetOutcome.Already) return;
            StartCoroutine(TalkAfter(d, all, giftLine));
        }

        IEnumerator TalkAfter(Dogs125Dog d, bool all, string giftLine)
        {
            _busy = true;
            float t = 0f;
            while (t < 0.9f) { t += Time.unscaledDeltaTime; yield return null; }
            while (_game != null && !_game.IsFree && t < 4f) { t += Time.unscaledDeltaTime; yield return null; }   // a card may be closing
            if (_game == null || _ui == null || d == null) { _busy = false; yield break; }
            _game.BeginCard();
            string sub = all ? "you met every dog: a sticker!  +" + Data.coins + " coins" + giftLine : d.Entry.breed + "  -  " + Dogs125Rules.Count(State, _ids) + " of " + _ids.Count + " dogs";
            Vector2? head = null;
            if (_game.Cam != null) { Vector3 s = _game.Cam.WorldToScreenPoint(d.transform.position + Vector3.up * (d.Model.Look.H + 0.3f)); if (s.z > 0f) head = new Vector2(s.x, s.y); }
            var buttons = new List<DialogButton> { new DialogButton { Label = "bye", OnClick = EndTalk, OnEscape = EndTalk } };
            _ui.OpenDialog(d.Entry.name, d.Entry.line, sub, buttons, head);
            Debug.Log("WT_DOGS125 line id=" + d.Entry.id + " text=" + d.Entry.line);
        }

        void EndTalk()
        {
            _busy = false;
            if (_game != null) _game.EndCard();
        }

        void SpawnHearts(Dogs125Dog d, int n)
        {
            if (_root == null) return;
            for (int i = 0; i < n; i++) StartCoroutine(OneHeart(d, i * 0.28f));
        }

        IEnumerator OneHeart(Dogs125Dog d, float delay)
        {
            float t = 0f;
            while (t < delay) { t += Time.deltaTime; yield return null; }
            if (d == null || _root == null) yield break;
            var g = new GameObject("DogHeart");
            g.transform.SetParent(_root, false);
            g.AddComponent<MeshFilter>().sharedMesh = Dogs125Props.Heart;
            var mr = g.AddComponent<MeshRenderer>();
            mr.sharedMaterial = _mat; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false;
            Vector3 from = d.transform.position + Vector3.up * (d.Model.Look.H + 0.35f) + new Vector3(UnityEngine.Random.Range(-0.12f, 0.12f), 0f, UnityEngine.Random.Range(-0.12f, 0.12f));
            g.transform.position = from; g.transform.localScale = Vector3.zero;
            _hearts.Add(new Heart { T = g.transform, Start = Time.time, From = from });
        }

        void UpdateHearts()
        {
            Camera cam = _game != null ? _game.Cam : null;
            for (int i = _hearts.Count - 1; i >= 0; i--)
            {
                Heart h = _hearts[i];
                if (h.T == null) { _hearts.RemoveAt(i); continue; }
                float k = (Time.time - h.Start) / 1.5f;
                if (k >= 1f) { Destroy(h.T.gameObject); _hearts.RemoveAt(i); continue; }
                h.T.position = h.From + Vector3.up * (0.9f * k) + new Vector3(Mathf.Sin(k * 7f) * 0.06f, 0f, 0f);
                float sc = k < 0.15f ? k / 0.15f * 1.5f : (k > 0.75f ? Mathf.Lerp(1.5f, 0f, (k - 0.75f) / 0.25f) : 1.5f);
                h.T.localScale = Vector3.one * sc * 1.4f;
                if (cam != null) h.T.rotation = Quaternion.LookRotation(cam.transform.forward, Vector3.up);
            }
        }

        // ---------------------------------------------------------------- Bellatrix greets a dog

        void UpdateGreet()
        {
            if (_game == null || _game.Dog == null || _game.Player == null) return;
            DogFollower bel = _game.Dog;
            if (_greetDog != null)
            {
                if (Time.time >= _greetEnd || !_greetDog.gameObject.activeInHierarchy) { EndGreet(); return; }
                // the greeting spot: beside the other dog, on the side she came from
                Vector3 to = bel.transform.position - _greetDog.transform.position; to.y = 0f;
                if (to.sqrMagnitude > 0.01f) _greetAnchor.position = _greetDog.transform.position + to.normalized * (0.55f + _greetDog.Model.Look.H * 0.4f);
                float k = Time.time - (_greetEnd - 6f);
                if (_bow != null) _bow.Amount = k < 1.8f ? Mathf.Clamp01(k / 1.8f) * 0.35f : (k < 4.8f ? 1f : 0.4f);
                return;
            }
            if (TestMode && Time.unscaledTime >= _nextGreetDbg)
            {
                _nextGreetDbg = Time.unscaledTime + 1.5f;
                Dogs125Dog nd = null; float nb = 1e9f;
                foreach (Dogs125Dog d in _dogs) { if (d == null || !d.gameObject.activeInHierarchy) continue; float q = Flat(bel.transform.position, d.transform.position); if (q < nb) { nb = q; nd = d; } }
                Debug.Log("WT_DOGS125_GREETDBG free=" + (_game.IsFree ? 1 : 0) + " wait=" + F(_greetNext - Time.time) + " busy=" + (_busy ? 1 : 0) + " bel=" + F(bel.transform.position.x) + ":" + F(bel.transform.position.z) + " near=" + (nd != null ? nd.Entry.id + "/" + nd.Kind + "/" + F(nb) + "/hid=" + (nd.Hidden ? 1 : 0) : "none") + " player=" + F(_game.Player.transform.position.x) + ":" + F(_game.Player.transform.position.z));
            }
            if (!_game.IsFree || Time.time < _greetNext || _busy) return;
            Dogs125Dog best = null; float bd = 3.0f;
            foreach (Dogs125Dog d in _dogs)
            {
                if (d == null || !d.gameObject.activeInHierarchy || d.Hidden || d.Kind == Dogs125Dog.Role.Basket || d.Kind == Dogs125Dog.Role.Window || d.Kind == Dogs125Dog.Role.Sleep) continue;
                float dd = Flat(bel.transform.position, d.transform.position);
                if (dd < bd && Flat(_game.Player.transform.position, d.transform.position) < 6f) { bd = dd; best = d; }
            }
            if (best != null) BeginGreet(best);
        }

        void BeginGreet(Dogs125Dog d)
        {
            DogFollower bel = _game.Dog;
            _greetDog = d; _greetEnd = Time.time + 6f; _greetNext = Time.time + 40f;
            _savedTarget = bel.target; _savedFollow = bel.followDistance;
            if (_greetAnchor == null) { var a = new GameObject("DogGreetSpot").transform; a.SetParent(_root != null ? _root : transform, false); _greetAnchor = a; }
            _greetAnchor.position = d.transform.position + (bel.transform.position - d.transform.position).normalized * 0.7f;
            bel.target = _greetAnchor; bel.followDistance = 0.1f;
            if (_bow == null) { _bow = bel.GetComponent<Dogs125Bow>(); if (_bow == null) _bow = bel.gameObject.AddComponent<Dogs125Bow>(); }
            _bow.Amount = 0f;
            d.Greet(6f);
            Debug.Log("WT_DOGS125 greet id=" + d.Entry.id);
        }

        void EndGreet()
        {
            if (_game != null && _game.Dog != null && _savedTarget != null) { _game.Dog.target = _savedTarget; _game.Dog.followDistance = _savedFollow; }
            if (_bow != null) _bow.Amount = 0f;
            _greetDog = null;
        }

        // ---------------------------------------------------------------- tests

        void LogTargets()
        {
            Camera cam = _game != null ? _game.Cam : null;
            if (cam == null) return;
            var sb = new StringBuilder("WT_DOGS125_TARGETS area=" + AreaNow);
            for (int i = 0; i < _dogs.Count; i++)
            {
                Dogs125Dog d = _dogs[i];
                if (d == null) continue;
                Vector3 s = cam.WorldToScreenPoint(d.transform.position + Vector3.up * d.Model.Look.H * 0.55f);
                sb.Append(' ').Append(i + 1).Append('=').Append(Mathf.RoundToInt(s.x).ToString(CultureInfo.InvariantCulture)).Append(':').Append(Mathf.RoundToInt(Screen.height - s.y).ToString(CultureInfo.InvariantCulture)).Append(':').Append(s.z > 0f && d.gameObject.activeInHierarchy && !d.Hidden ? "on" : "off");
            }
            Debug.Log(sb.ToString());
        }

        bool TestCommand(string cmd)
        {
            cmd = (cmd ?? "").Trim();
            if (cmd == "where")
            {
                var sb = new StringBuilder("WT_DOGS125_WHERE area=" + AreaNow + " n=" + _dogs.Count + " petted=" + Dogs125Rules.Count(State, _ids) + "/" + _ids.Count + " sticker=" + (State.StickerGiven ? 1 : 0));
                Vector3 pp = _game != null && _game.Player != null ? _game.Player.transform.position : Vector3.zero;
                sb.Append(" player=").Append(F(pp.x)).Append(':').Append(F(pp.z));
                for (int i = 0; i < _dogs.Count; i++)
                {
                    Dogs125Dog d = _dogs[i];
                    if (d == null) continue;
                    Vector3 q = d.transform.position;
                    sb.Append(" | ").Append(i + 1).Append(' ').Append(d.Entry.id).Append(' ').Append(d.Entry.breed.Replace(' ', '_')).Append(' ').Append(d.Kind).Append(' ').Append(F(q.x)).Append(':').Append(F(q.z)).Append(" vis=").Append(d.gameObject.activeInHierarchy && !d.Hidden ? 1 : 0).Append(" petted=").Append(State.Petted.Contains(d.Entry.id) ? 1 : 0);
                }
                Debug.Log(sb.ToString());
                return true;
            }
            if (cmd == "reset")
            {
                State.Reset();
                if (Boot.Store != null && Boot.Store.Blob != null) Dogs125Save.Write(Boot.Store.Blob, State);
                Debug.Log("WT_DOGS125 reset");
                return true;
            }
            if (cmd == "visit") { State.NewVisit(); Debug.Log("WT_DOGS125 visit"); return true; }
            if (cmd.StartsWith("pet:", StringComparison.Ordinal) || cmd.StartsWith("tp:", StringComparison.Ordinal))
            {
                int n;
                if (!int.TryParse(cmd.Substring(cmd.IndexOf(':') + 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out n) || n < 1 || n > _dogs.Count || _dogs[n - 1] == null) { Debug.Log("WT_DOGS125_TEST none " + cmd); return false; }
                Dogs125Dog d = _dogs[n - 1];
                if (_game != null && _game.Player != null)
                {
                    Vector3 side = Vector3.Cross(Vector3.up, d.transform.forward).normalized;
                    Vector3 spot = d.Kind == Dogs125Dog.Role.Window ? d.transform.position + new Vector3(-1.1f, 0f, -1.3f) : d.transform.position + new Vector3(-1.0f, 0f, -1.25f);   // the window puppy: straight in front of the glass, where a click reaches it   // south-west of it: the camera looks north in the hub, so the dog is not hidden behind her
                    if (Obstacle.IsBlocked(spot, 0.3f)) spot = d.transform.position - Vector3.forward * 1.3f;
                    if (Obstacle.IsBlocked(spot, 0.3f)) spot = d.transform.position + side * 1.3f;
                    spot.y = 0f;
                    _game.Player.Place(spot); _game.Player.Face(d.transform.position);
                    if (_game.Dog != null && _greetDog == null) { Vector3 bp = spot + new Vector3(-0.7f, 0f, -0.4f); bp.y = _game.Dog.transform.position.y; if (Obstacle.IsBlocked(bp, 0.3f)) bp = spot; _game.Dog.transform.position = bp; }   // test only: Bellatrix comes along with the teleport (a long walk would leave her far behind)
                }
                if (cmd.StartsWith("pet:", StringComparison.Ordinal)) Pet(d);
                else Debug.Log("WT_DOGS125_TP id=" + d.Entry.id + " at=" + F(d.transform.position.x) + ":" + F(d.transform.position.z));
                return true;
            }
            if (cmd.StartsWith("place:", StringComparison.Ordinal))   // test only (PROOF125): place:<n>:<x>:<z> pins dog n at x,z. The run's Clamp is bypassed (Park = null, so the dog stays put) so a battle can start with a dog 3 m from a gremlin spot.
            {
                string[] a = cmd.Split(':');
                int n; float px, pz;
                if (!TestMode || a.Length != 4 || !int.TryParse(a[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out n) || n < 1 || n > _dogs.Count || _dogs[n - 1] == null
                    || !float.TryParse(a[2], NumberStyles.Float, CultureInfo.InvariantCulture, out px) || !float.TryParse(a[3], NumberStyles.Float, CultureInfo.InvariantCulture, out pz)) { Debug.Log("WT_DOGS125_TEST none " + cmd); return false; }
                Dogs125Dog d = _dogs[n - 1];
                d.Park = null;
                d.transform.position = new Vector3(px, d.transform.position.y, pz);
                Debug.Log("WT_DOGS125_PLACE id=" + d.Entry.id + " at=" + F(px) + ":" + F(pz));
                return true;
            }
            if (cmd == "gather")   // test: every dog that is free to roam (the park run dogs) stands around her, so a battle starts with dogs in the circle
            {
                if (_game == null || _game.Player == null) return false;
                int k = 0;
                foreach (Dogs125Dog d in _dogs)
                {
                    if (d == null || d.Kind != Dogs125Dog.Role.Run) continue;
                    Vector3 q = _game.Player.transform.position + new Vector3(Mathf.Cos(k * 1.6f) * 1.8f, 0f, Mathf.Sin(k * 1.6f) * 1.8f - 0.5f);
                    q.y = _game.Player.transform.position.y; d.transform.position = q; k++;
                }
                Debug.Log("WT_DOGS125 gather n=" + k);
                return true;
            }
            if (cmd == "greetnow") { _greetNext = 0f; return true; }   // test: lets a greeting start now (the 40 s pause off)
            if (cmd == "sheet") { MakeSheet(); return true; }
            if (cmd == "unsheet") { foreach (Dogs125Dog d in _sheet) if (d != null) Destroy(d.gameObject); _sheet.Clear(); return true; }
            return false;
        }

        /// <summary>Shots: one of every look in a row in front of her (a copy of each, standing, wagging).</summary>
        void MakeSheet()
        {
            if (_mat == null || _game == null || _game.Player == null) { Debug.Log("WT_DOGS125_SHEET no material"); return; }
            foreach (Dogs125Dog d in _sheet) if (d != null) Destroy(d.gameObject);
            _sheet.Clear();
            var b = new Build12(7000, 36000);
            Vector3 c = _game.Player.transform.position + Vector3.back * 1.3f;
            int n = Dogs125Looks.All.Count;
            for (int i = 0; i < n; i++)
            {
                DogLook l = Dogs125Looks.All[i];
                Dog125Model m;
                if (!_models.TryGetValue(l.Id, out m)) { m = Dogs125Mesh.Build(b, l); _models[l.Id] = m; }
                var go = new GameObject("Sheet_" + l.Id);
                go.transform.SetParent(_root != null ? _root : transform, false);
                var d = go.AddComponent<Dogs125Dog>();
                d.Setup(new Dog125Entry { id = "sheet_" + l.Id, name = l.Id, breed = l.Id, look = l.Id, place = "run", line = "" }, m, _mat, Dogs125Dog.Role.Run);
                go.transform.position = c + new Vector3((i - (n - 1) * 0.5f) * 0.52f, 0f, (i % 2) * 0.35f);
                go.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                _sheet.Add(d);
            }
            Debug.Log("WT_DOGS125_SHEET n=" + n);
        }
    }
}
