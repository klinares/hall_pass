using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using WorldTour.Core.Tour;
using WorldTour.Game;
using WorldTour.World.Characters12;
using WorldTour.World.Gameplay;

namespace WorldTour.World.Bake22
{
    /// <summary>
    /// BAKE22: the way into the bakery, behind the switch. The building is the one already on the main street (Town12Builder.Bakery(-6): Shell's door at local x +2.8, the leaf 0.3 m behind the front line z 21.5);
    /// nothing is saved into Hub12.unity. In reach of the door a tag shows and E (by key, the touch button or a click/tap on the door) takes her in: Natalia, Bellatrix and the camera ride over, the bundle "bake22" comes
    /// down and the room is loaded from it (the cafe's way, Rest20Host). Her newest pastries stand in the street window (<see cref="BakeWindow"/>).
    /// Test hook (only with ?wt_test): SendMessage('Bake22','Go', 'enter'|'pos'|'tp:x,z'|'walkto:x,z'|'where'|room commands). Log lines B22_*.
    /// </summary>
    [DefaultExecutionOrder(32000)]
    public sealed class Bake22Host : MonoBehaviour
    {
        public const string ObjectName = "Bake22", PlaceId = "bake22";
        public const float Range = 1.9f;
        /// <summary>The bakery's place on the street (Town12Builder): its middle, the door's offset, the front line.</summary>
        public const float BuildingX = -6f, DoorOffset = 2.8f, FrontZ = 21.5f, Kerb = 0.15f;
        /// <summary>Where she stands at the door: 1 m in front, a little to the right, where the neighborhood's walk mask is open.</summary>
        public static Vector3 StandAt(float doorX) { return new Vector3(doorX + 0.2f, 0f, FrontZ - 0.95f); }

        public static Bake22Host Instance { get; private set; }
        /// <summary>The room registers here so the test hook can reach it.</summary>
        public static Func<string, bool> RoomHook;
        public BakeData Data { get; private set; }

        string _scenePath = "";
        readonly List<GameObject> _carried = new List<GameObject>();
        bool _inPlace, _busy, _test, _bound, _pending;
        WorldGame _game; WorldUi _ui;
        float _doorX = BuildingX + DoorOffset;
        int _hubScene = -1;
        GameObject _window;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Instance = null; RoomHook = null; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (Instance != null || !Bake22Switch.On || Bake22Switch.Set == null) return;
            if (FindFirstObjectByType<PlayerController>() == null) return;
            var go = new GameObject(ObjectName);
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<Bake22Host>();
            Instance._test = (Application.absoluteURL ?? "").IndexOf("wt_test", StringComparison.OrdinalIgnoreCase) >= 0;
            Instance.Data = BakeData.Parse(Bake22Switch.Set.data != null ? Bake22Switch.Set.data.text : "");
            foreach (string p in Instance.Data.Problems) Debug.Log("B22_DATA_PROBLEM " + p);
            SceneManager.sceneLoaded += Instance.OnSceneLoaded;
            Debug.Log("B22_HOST ready recipes=" + Instance.Data.Recipes.Count + " words=" + Instance.Data.Words.Count + " lines=" + Instance.Data.Lines.Count + " text=" + (BakeText.Approved ? 1 : 0));
        }

        string Title { get { return Data.Name.Length > 0 ? BakeText.Show(Data.Name) : Data.Line("door.go"); } }

        void OnSceneLoaded(Scene s, LoadSceneMode m)
        {
            if (m != LoadSceneMode.Single || s.path == _scenePath || s.name == "PlaceTransition") return;
            if (_carried.Count == 0) return;
            foreach (var g in _carried) if (g != null) Destroy(g);   // the hub brings its own Natalia, Bellatrix and camera
            _carried.Clear();
        }

        public void Go(string cmd)
        {
            if (cmd == null || !_test) return;
            if (cmd == "enter") { if (!_busy) StartCoroutine(Enter()); }
            else if (cmd == "pos") LogPos();
            else if (cmd == "where") Debug.Log("B22_WHERE inPlace=" + _inPlace + " busy=" + _busy + " door=" + F(_doorX) + ":" + F(FrontZ) + " stand=" + F(StandAt(_doorX).x) + ":" + F(StandAt(_doorX).z) + " window=" + (_window != null ? _window.transform.childCount : 0) + " scene=" + SceneManager.GetActiveScene().name);
            else if (cmd == "doorat") { var g = WorldGame.Instance; if (g != null && g.Cam != null) { var sp = g.Cam.WorldToScreenPoint(DoorPoint(1.3f)); Debug.Log("B22_DOOR_SCREEN " + F(sp.x) + " " + F(Screen.height - sp.y) + " " + Screen.width + " " + Screen.height); } }
            else if (cmd.StartsWith("tp:")) { var v = Xz(cmd.Substring(3)); var g = WorldGame.Instance; if (g != null && g.Player != null) { g.Player.Place(new Vector3(v.x, 0, v.y)); LogPos(); } }
            else if (cmd.StartsWith("walkto:")) { var v = Xz(cmd.Substring(7)); var g = WorldGame.Instance; if (g != null && g.Player != null) g.Player.WalkTo(new Vector3(v.x, 0, v.y)); }
            else if (RoomHook != null) RoomHook(cmd);
        }

        static string F(float v) { return v.ToString("F2", CultureInfo.InvariantCulture); }
        static Vector2 Xz(string s) { var f = s.Split(','); return new Vector2(float.Parse(f[0], CultureInfo.InvariantCulture), float.Parse(f[1], CultureInfo.InvariantCulture)); }

        void LogPos()
        {
            var g = WorldGame.Instance; if (g == null || g.Player == null) { Debug.Log("B22_POS none"); return; }
            var p = g.Player.transform.position; var d = g.Dog != null ? g.Dog.transform.position : Vector3.zero;
            Debug.Log("B22_POS " + F(p.x) + " " + F(p.y) + " " + F(p.z) + " dog " + F(d.x) + " " + F(d.y) + " " + F(d.z) + " scene=" + SceneManager.GetActiveScene().name + " free=" + (g.IsFree ? 1 : 0));
        }

        // ---------------------------------------------------------------- the door (hub only)

        Vector3 DoorPoint(float up) { return new Vector3(_doorX, Kerb + up, FrontZ); }

        bool TryBind()
        {
            if (_bound) return true;
            if (WorldGame.Instance == null) return false;
            _ui = FindFirstObjectByType<WorldUi>();
            if (_ui == null || _ui.Stack == null) return false;
            _game = WorldGame.Instance; _bound = true;
            var prev = WorldInput.ClickUsed;
            WorldInput.ClickUsed = p => OnClick(p) || (prev != null && prev(p));
            WorldInput.SetClickProbe("bakery", ClickDistance);
            return true;
        }

        bool AtHub { get { return _game != null && !_inPlace && !_busy && !_game.InInterior && HubRules.IsHub(_game.PlaceId) && HubScene(); } }

        // a scene's name is a new string at every call: asked once per scene
        int _askedScene; bool _askedHub;
        bool HubScene()
        {
            Scene s = SceneManager.GetActiveScene();
            if (s.handle != _askedScene) { _askedScene = s.handle; _askedHub = s.name.StartsWith("Hub12", StringComparison.Ordinal); }
            return _askedHub;
        }
        string _doorVerb, _doorTitle;

        void Pin(bool show, Vector2 at)
        {
            if (_ui != null) _ui.SetPin("b22_door", show ? WorldInput.EText("bakery", _doorTitle) : "", at, show);
        }

        void Update()
        {
            if (_inPlace && SceneManager.GetActiveScene().path != _scenePath && SceneManager.GetActiveScene().name != "PlaceTransition") { _inPlace = false; StartCoroutine(AfterLeave()); }
            if (!TryBind()) return;
            _game = WorldGame.Instance; if (_game == null) return;
            if (!AtHub) { Pin(false, Vector2.zero); _pending = false; return; }
            Scene s = SceneManager.GetActiveScene();
            if (_hubScene != s.handle) { _hubScene = s.handle; FindDoor(); BuildWindow(); }
            if (_game.Player == null || !_game.IsFree) { Pin(false, Vector2.zero); return; }
            float d = Flat(_game.Player.transform.position, StandAt(_doorX));
            Camera cam = _game.Cam;
            if (cam != null)
            {
                Vector3 sp = cam.WorldToScreenPoint(DoorPoint(2.6f));
                bool near = d <= Range;
                if (_doorVerb == null) { _doorVerb = Data.Line("door.go"); _doorTitle = Title; }
                if (near) WorldInput.OfferE("bakery", d, _doorVerb, new Vector2(sp.x, sp.y), false);
                Pin(near && sp.z > 0f && sp.x > 100f && sp.x < Screen.width - 100f && sp.y > 60f && sp.y < Screen.height - 60f, sp);
            }
            Keyboard k = Keyboard.current;
            if (d <= Range && k != null && k.eKey.wasPressedThisFrame && WorldInput.EWins("bakery")) { _pending = false; Begin(); return; }
            if (_pending)
            {
                if (d <= Range - 0.4f) { _pending = false; Begin(); }
                else if (!_game.Player.HasTarget) { _pending = false; if (d <= Range + 0.8f) Begin(); }
            }
        }

        static float Flat(Vector3 a, Vector3 b) { a.y = 0f; b.y = 0f; return Vector3.Distance(a, b); }

        /// <summary>How far (screen pixels) a click is from the door's middle, or MaxValue when it is not on the door.</summary>
        float ClickDistance(Vector2 screen)
        {
            if (!AtHub || _game.Cam == null) return float.MaxValue;
            Vector3 a = _game.Cam.WorldToScreenPoint(DoorPoint(1.3f)), top = _game.Cam.WorldToScreenPoint(DoorPoint(2.6f));
            if (a.z <= 0f) return float.MaxValue;
            float d = Vector2.Distance(screen, a);
            return d <= Mathf.Clamp(Mathf.Abs(top.y - a.y) * 1.1f, 30f, Screen.height * 0.14f) ? d : float.MaxValue;
        }

        bool OnClick(Vector2 screen)
        {
            if (!AtHub || !_game.IsFree || _game.Player == null) return false;
            float d = ClickDistance(screen);
            if (d == float.MaxValue || WorldInput.NearestClickOf(screen, "bakery") < d || WorldInput.PersonNearer(screen, d)) return false;   // BUILD39: someone walking past the bakery
            if (Flat(_game.Player.transform.position, StandAt(_doorX)) <= Range - 0.4f) { Begin(); return true; }
            _pending = true; _game.Player.WalkTo(StandAt(_doorX));
            return true;
        }

        void FindDoor()
        {
            _doorX = BuildingX + DoorOffset;
            GameObject g = GameObject.Find("Bakery");
            if (g != null)
            {
                Bounds b = new Bounds(); bool any = false;
                foreach (Renderer r in g.GetComponentsInChildren<Renderer>(true)) { if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); }
                if (any && Mathf.Abs(b.center.x - BuildingX) > 0.6f) _doorX = b.center.x + DoorOffset;   // the row was moved by a later build
            }
            Debug.Log("B22_DOOR x=" + F(_doorX) + " z=" + F(FrontZ) + " stand=" + F(StandAt(_doorX).x) + ":" + F(StandAt(_doorX).z) + " building=" + (g != null ? 1 : 0));
        }

        void BuildWindow()
        {
            if (_window != null) Destroy(_window);
            var st = BakeSave.Read(Boot.Store != null ? Boot.Store.Blob : null);
            _window = BakeWindow.Build(st, _doorX - DoorOffset, Bake22Switch.Set.plain, SceneManager.GetActiveScene());
        }

        // ---------------------------------------------------------------- in and out

        void Carry(GameObject g)
        {
            if (g == null || _carried.Contains(g)) return;
            if (g.transform.parent != null) g.transform.SetParent(null, true);
            DontDestroyOnLoad(g); _carried.Add(g);
        }

        void Begin() { if (!_busy && !_inPlace) StartCoroutine(Enter()); }

        void OfferRetry(WorldGame game)
        {
            var ui = FindFirstObjectByType<WorldUi>(); if (game == null || ui == null) return;
            game.BeginCard();
            var b = new List<DialogButton>
            {
                new DialogButton { Label = Data.Line("btn.retry"), OnClick = () => { game.EndCard(); Begin(); } },
                new DialogButton { Label = Data.Line("btn.stay_here"), Ghost = true, OnClick = () => game.EndCard() }
            };
            ui.OpenDialog(Title, Data.Line("door.fail"), "", b, null);
            if (WorldGame.TestMode) Debug.Log("WT_WORLD_BUTTONS " + ui.ButtonCentres());
        }

        IEnumerator Enter()
        {
            _busy = true;
            var game = WorldGame.Instance;
            if (game == null || game.Player == null) { Debug.Log("B22_FAIL no game"); _busy = false; yield break; }
            float t0 = Time.realtimeSinceStartup;
            Debug.Log("B22_LOADER_START");
            Pin(false, Vector2.zero);
            Vector3 here = game.Player.transform.position;
            Carry(game.Player.gameObject); if (game.Dog != null) Carry(game.Dog.gameObject); if (game.Cam != null) Carry(game.Cam.gameObject);
            if (game.Player.marker != null) Carry(game.Player.marker.gameObject);
            var spike = FindFirstObjectByType<SpikeStatus>(); if (spike != null) Carry(spike.gameObject);
            game.BeginCard();
            var ui = FindFirstObjectByType<WorldUi>();
            if (ui != null) { ui.FadeTo(0.82f, 0.2f); ui.ShowTravel(Title, Data.Line("door.loading"), ""); }
            var path = new string[1];
            var fetch = PlaceBundles.Fetch(PlaceId, path);
            float w0 = Time.realtimeSinceStartup;
            while (fetch.MoveNext())
            {
                if (ui == null) ui = FindFirstObjectByType<WorldUi>();
                if (ui != null) ui.TravelProgress(Mathf.Repeat((Time.realtimeSinceStartup - w0) / 3f, 1f));
                yield return fetch.Current;
            }
            if (PlaceBundles.LastError.Length > 0 || string.IsNullOrEmpty(path[0]))
            {
                Debug.Log("B22_FAIL " + PlaceBundles.LastError);
                PlaceBundles.Release(PlaceId);
                if (SceneManager.GetActiveScene().name == "PlaceTransition")
                {
                    game.GoThroughDoor(WorldPlace.HubScene, here);
                    float back = Time.realtimeSinceStartup + 60f;
                    yield return null;
                    while (Time.realtimeSinceStartup < back && !(WorldGame.Instance != null && WorldGame.Instance.IsFree)) yield return null;
                    game = WorldGame.Instance;
                }
                else game.EndCard();
                ui = FindFirstObjectByType<WorldUi>();
                if (ui != null) { ui.HideTravel(); ui.CloseDialog(); ui.FadeTo(0f, 0.2f); }
                _busy = false;
                OfferRetry(game);
                yield break;
            }
            if (ui != null) { ui.HideTravel(); ui.CloseDialog(); }
            Debug.Log("B22_BUNDLE_DOWNLOADED sec=" + F(PlaceBundles.LastDownloadSeconds));
            _scenePath = path[0];
            game.GoThroughDoor(_scenePath, here);
            float guard = Time.realtimeSinceStartup + 90f;
            GameObject cover = null; bool covered = false;
            while (Time.realtimeSinceStartup < guard && !(SceneManager.GetActiveScene().path == _scenePath && game.IsFree && game.Player != null))
            {
                // the room is in and the door's fade still black: our own black sheet takes over until the bench's materials are drawn
                if (!covered && SceneManager.GetActiveScene().path == _scenePath) { covered = true; cover = BakeWarm.Cover(); }
                yield return null;
            }
            yield return null; yield return null;
            if (PlaceBundles.UnloadAfterScene) yield return PlaceBundles.Leave(PlaceId);
            _inPlace = true; _busy = false;
            var room = FindFirstObjectByType<BakeRoom>();
            if (room == null && SceneManager.GetActiveScene().path == _scenePath) room = new GameObject("BakeRoom").AddComponent<BakeRoom>();
            if (room != null) room.Init(Data, Bake22Switch.Set);
            yield return BakeWarm.Run(game.Cam, FindFirstObjectByType<BakeBenchPlace>());
            if (cover != null) Destroy(cover);
            Debug.Log("B22_READY sec=" + F(Time.realtimeSinceStartup - t0) + " room=" + (room != null ? 1 : 0));
            LogPos();
        }

        IEnumerator AfterLeave()
        {
            yield return PlaceBundles.Leave(PlaceId);
            var game = WorldGame.Instance;
            float guard = Time.realtimeSinceStartup + 60f;
            while (Time.realtimeSinceStartup < guard && !(game != null && game.IsFree)) yield return null;
            yield return null;
            Char12Queue.ReleaseBuffers();
            Debug.Log("B22_LEFT scene=" + SceneManager.GetActiveScene().name);
        }
    }
}
