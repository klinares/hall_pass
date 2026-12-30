using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Profiling;
using UnityEngine.SceneManagement;
using WorldTour.Core.Tour;
using WorldTour.Game.Ui;
using WorldTour.World.Gameplay;

namespace WorldTour.World.Rest20
{
    /// <summary>
    /// REST20B: the way into the cafe, behind the switch. On every hub load it builds a lot at the WEST end of the shop row (the mirror of the writing studio's lot at the east end) at run time: nothing is saved into Hub12.unity.
    /// In range of the door a tag says "The Encore Cafe" and E (or a click on the door) takes her in through the same door the steampunk place uses: Natalia, Bellatrix and the camera ride over the hub's unloading, the hub goes out through an
    /// empty transition scene, the scene bundle "rest20" comes down, and the room is loaded from it. The room (Rest20Room) leaves by the same door as every shop: LeaveInterior.
    /// Test hook (only with ?wt_test): SendMessage('Rest20','Go', 'enter'|'pos'|'tp:x,z'|'where'|room commands). Log lines R20_*.
    /// </summary>
    [DefaultExecutionOrder(32000)]
    public sealed class Rest20Host : MonoBehaviour
    {
        /// <summary>TEXT1: the cafe's name on the sign, the door tag and the travel card (the advisor accepted it in CONTENT_20).</summary>
        public const string CafeName = "The Encore Cafe";
        /// <summary>ART-L: the hub cafe's sign was turned 180 degrees and read in mirror writing from the street. Off: false.</summary>
        public static bool CafeSignReadable = true;
        public const string ObjectName = "Rest20", PlaceId = "rest20", LotName = "Rest20_Lot";
        public const float Range = 2.6f;
        public static Rest20Host Instance { get; private set; }
        /// <summary>The room registers here so the test hook can reach it.</summary>
        public static Func<string, bool> RoomHook;
        string _scenePath = "";
        readonly List<GameObject> _carried = new List<GameObject>();
        bool _inPlace, _busy, _test, _bound;
        WorldGame _game; WorldUi _ui;
        Transform _lot; Vector3 _stand; int _lotScene = -1;
        bool _pending;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Instance = null; RoomHook = null; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (Instance != null || !Rest20Switch.On) return;
            if (FindFirstObjectByType<PlayerController>() == null) return;
            var go = new GameObject(ObjectName);
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<Rest20Host>();
            Instance._test = (Application.absoluteURL ?? "").IndexOf("wt_test", StringComparison.OrdinalIgnoreCase) >= 0;
            SceneManager.sceneLoaded += Instance.OnSceneLoaded;
            Debug.Log("R20_HOST ready");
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
            if (cmd == null || !_test) return;
            if (cmd == "enter") { if (!_busy) StartCoroutine(Enter()); }
            else if (cmd == "pos") LogPos();
            else if (cmd == "where") Debug.Log("R20_WHERE inPlace=" + _inPlace + " busy=" + _busy + " lot=" + (_lot != null) + " stand=" + _stand.x.ToString("F1", CultureInfo.InvariantCulture) + ":" + _stand.z.ToString("F1", CultureInfo.InvariantCulture) + " scene=" + SceneManager.GetActiveScene().name);
            else if (cmd.StartsWith("tp:")) { var v = Xz(cmd.Substring(3)); var g = WorldGame.Instance; if (g != null && g.Player != null) { g.Player.Place(new Vector3(v.x, 0, v.y)); LogPos(); } }
            else if (cmd.StartsWith("walkto:")) { var v = Xz(cmd.Substring(7)); var g = WorldGame.Instance; if (g != null && g.Player != null) g.Player.WalkTo(new Vector3(v.x, 0, v.y)); }
            else if (RoomHook != null) RoomHook(cmd);
        }

        static float P(string s) { return float.Parse(s, CultureInfo.InvariantCulture); }
        static Vector2 Xz(string s) { var f = s.Split(','); return new Vector2(P(f[0]), P(f[1])); }

        void LogPos()
        {
            var g = WorldGame.Instance; if (g == null || g.Player == null) { Debug.Log("R20_POS none"); return; }
            var p = g.Player.transform.position; var d = g.Dog != null ? g.Dog.transform.position : Vector3.zero;
            Debug.Log("R20_POS " + p.x.ToString("F2", CultureInfo.InvariantCulture) + " " + p.y.ToString("F2", CultureInfo.InvariantCulture) + " " + p.z.ToString("F2", CultureInfo.InvariantCulture) + " dog " + d.x.ToString("F2", CultureInfo.InvariantCulture) + " " + d.y.ToString("F2", CultureInfo.InvariantCulture) + " " + d.z.ToString("F2", CultureInfo.InvariantCulture) + " scene=" + SceneManager.GetActiveScene().name + " place=" + (_game != null ? _game.PlaceId : ""));
        }

        public static void LogMem(string tag)
        {
            Debug.Log("R20_MEM " + tag + " total=" + (Profiler.GetTotalAllocatedMemoryLong() >> 20) + " reserved=" + (Profiler.GetTotalReservedMemoryLong() >> 20) + " mono=" + (Profiler.GetMonoUsedSizeLong() >> 20));
        }

        // ---------------------------------------------------------------- the lot and its door (hub only)

        bool TryBind()
        {
            if (_bound) return true;
            if (WorldGame.Instance == null) return false;
            _ui = FindFirstObjectByType<WorldUi>();
            if (_ui == null || _ui.Stack == null) return false;
            _game = WorldGame.Instance; _bound = true;
            var prev = WorldInput.ClickUsed;
            WorldInput.ClickUsed = p => OnClick(p) || (prev != null && prev(p));
            return true;
        }

        void Update()
        {
            if (_inPlace && SceneManager.GetActiveScene().path != _scenePath && SceneManager.GetActiveScene().name != "PlaceTransition") { _inPlace = false; StartCoroutine(AfterLeave()); }
            if (!TryBind()) return;
            _game = WorldGame.Instance; if (_game == null) return;
            bool hub = HubRules.IsHub(_game.PlaceId) && !_inPlace && !_busy;
            if (!hub) { if (_lot == null && _bound) _ui.SetPin("r20_door", "", Vector2.zero, false); if (_game.PlaceId != HubRules.Id) { _lot = null; _lotScene = -1; _ui.SetPin("r20_door", "", Vector2.zero, false); } return; }
            int h = SceneManager.GetActiveScene().handle;
            if (_lot == null || _lotScene != h) { BuildLot(); _lotScene = h; }
            if (_lot == null || _game.Player == null || !_game.IsFree) { _ui.SetPin("r20_door", "", Vector2.zero, false); return; }
            Vector3 p = _game.Player.transform.position;
            float d = Flat(p, _stand);
            Camera cam = _game.Cam;
            if (cam != null)
            {
                Vector3 sp = cam.WorldToScreenPoint(_lot.position + new Vector3(0, 2.2f, 21.5f));
                bool near = d <= Range;
                bool show = near && sp.z > 0f && sp.x > 140f && sp.x < Screen.width - 140f && sp.y > 60f && sp.y < Screen.height - 110f;
                if (near) WorldInput.OfferE("r20door", d, "go in", new Vector2(sp.x, sp.y), false);
                _ui.SetPin("r20_door", WorldInput.EText("r20door", CafeName), sp, show);
            }
            Keyboard k = Keyboard.current;
            if (d <= Range && k != null && k.eKey.wasPressedThisFrame && WorldInput.EWins("r20door")) { _pending = false; Begin(); return; }
            if (_pending)
            {
                if (d <= Range - 0.2f) { _pending = false; Begin(); }
                else if (!_game.Player.HasTarget) { _pending = false; if (d <= Range + 1.5f) Begin(); }
            }
        }

        static float Flat(Vector3 a, Vector3 b) { a.y = 0f; b.y = 0f; return Vector3.Distance(a, b); }

        bool OnClick(Vector2 screen)
        {
            if (_lot == null || _game == null || !_game.IsFree || _game.Cam == null || _busy || _inPlace) return false;
            Vector3 a = _game.Cam.WorldToScreenPoint(_lot.position + new Vector3(0, 1.4f, 21.5f));
            if (a.z <= 0f || Vector2.Distance(screen, a) > Screen.height * 0.12f) return false;
            if (WorldInput.PersonNearer(screen, Vector2.Distance(screen, a))) return false;   // BUILD39: someone walking past the door
            if (Flat(_game.Player.transform.position, _stand) <= Range - 0.2f) { Begin(); return true; }
            _pending = true; _game.Player.WalkTo(_stand);
            return true;
        }

        void BuildLot()
        {
            var old = GameObject.Find(LotName); if (old != null) Destroy(old);
            Material mat = Rest20Switch.LotMaterial;
            if (mat == null) { Debug.Log("R20_LOT none (no material)"); return; }
            // the front line: the writing studio's spot is 1.1 m in front of it; the cafe is the mirror image at the west end (x = -31.7)
            float x = -31.7f, front = 21.5f;
            GameObject spot = GameObject.Find("Lot_WritingStudio_Spot");
            if (spot != null) { front = spot.transform.position.z + 1.1f; x = -spot.transform.position.x; }
            var root = new GameObject(LotName).transform; root.position = new Vector3(x, 0, front);
            _lot = root;
            var pb = new MaterialPropertyBlock();
            Color wall = new Color(1f, 0.93f, 0.82f), trim = new Color(0.78f, 0.30f, 0.26f), wood = new Color(0.55f, 0.34f, 0.20f), glass = new Color(0.62f, 0.80f, 0.90f), cream = Color.white;
            Box(root, "Body", new Vector3(0, 2.5f, 3.5f), new Vector3(7.4f, 5f, 7f), mat, wall, pb);
            Box(root, "Parapet", new Vector3(0, 5.3f, 0.1f), new Vector3(7.6f, 0.6f, 0.4f), mat, cream, pb);
            Box(root, "Stripe", new Vector3(0, 4.92f, -0.12f), new Vector3(7.6f, 0.16f, 0.08f), mat, trim, pb);
            Box(root, "DoorFrame", new Vector3(0, 1.35f, -0.08f), new Vector3(1.9f, 2.7f, 0.12f), mat, cream, pb);
            Box(root, "Door", new Vector3(0, 1.25f, -0.16f), new Vector3(1.5f, 2.5f, 0.1f), mat, wood, pb);
            foreach (float sd in new[] { -2.5f, 2.5f }) { Box(root, "Window", new Vector3(sd, 1.75f, -0.1f), new Vector3(1.6f, 1.7f, 0.08f), mat, glass, pb); Box(root, "Sill", new Vector3(sd, 0.85f, -0.2f), new Vector3(1.8f, 0.1f, 0.3f), mat, cream, pb); }
            for (int i = 0; i < 8; i++) Box(root, "Awning", new Vector3(-2.8f + 0.8f * i, 3.5f, -0.75f), new Vector3(0.8f, 0.07f, 1.5f), mat, i % 2 == 0 ? trim : cream, pb, -18f);
            Box(root, "SignPanel", new Vector3(0, 4.45f, -0.3f), new Vector3(5.6f, 1.0f, 0.2f), mat, cream, pb);
            Box(root, "SignEdge", new Vector3(0, 4.45f, -0.22f), new Vector3(5.8f, 1.15f, 0.12f), mat, trim, pb);
            foreach (float sd in new[] { -1f, 1f }) Box(root, "Planter", new Vector3(sd * 3.2f, 0.3f, -0.55f), new Vector3(1.0f, 0.6f, 0.6f), mat, wood, pb);
            var sign = new GameObject("Text_Cafe"); sign.transform.SetParent(root, false); sign.transform.localPosition = new Vector3(0, 4.45f, -0.42f);
            var tmp = sign.AddComponent<TextMeshPro>();
            TMP_FontAsset font = Theme.Font(FontRole.Display); if (font != null) tmp.font = font;
            tmp.text = CafeName; tmp.fontSize = 4f; tmp.enableAutoSizing = true; tmp.fontSizeMin = 1f; tmp.fontSizeMax = 6f;
            tmp.alignment = TextAlignmentOptions.Center; tmp.color = new Color32(0x3a, 0x1c, 0x18, 255); tmp.rectTransform.sizeDelta = new Vector2(5.2f, 0.9f); tmp.textWrappingMode = TextWrappingModes.NoWrap;
            sign.transform.localRotation = Quaternion.Euler(0, CafeSignReadable ? 0 : 180, 0);   // ART-L: TMP reads from -z, the street (as the studio and dog club signs do)
            LotTrim.Add(root, mat, 2.5f, 1.75f, new Vector2(1.6f, 1.7f), -0.14f, 2.5f, 1.5f, -0.21f, 3.2f, 0.6f);   // ART-L
            _stand = new Vector3(x, 0, front - 1.9f);
            Debug.Log("R20_LOT at=" + x.ToString("F1", CultureInfo.InvariantCulture) + ":" + front.ToString("F1", CultureInfo.InvariantCulture) + " stand=" + _stand.x.ToString("F1", CultureInfo.InvariantCulture) + ":" + _stand.z.ToString("F1", CultureInfo.InvariantCulture));
        }

        static void Box(Transform root, string name, Vector3 local, Vector3 size, Material mat, Color tint, MaterialPropertyBlock pb, float tiltX = 0f)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube); go.name = name;
            var col = go.GetComponent<Collider>(); if (col != null) Destroy(col);
            go.transform.SetParent(root, false); go.transform.localPosition = local; go.transform.localRotation = Quaternion.Euler(tiltX, 0, 0); go.transform.localScale = size;
            var r = go.GetComponent<Renderer>(); r.sharedMaterial = mat;
            pb.Clear(); pb.SetColor("_BaseColor", tint); pb.SetColor("_Color", tint); r.SetPropertyBlock(pb);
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
                new DialogButton { Label = "Try again", OnClick = Begin },
                new DialogButton { Label = "Stay here", Ghost = true, OnClick = () => game.EndCard() }
            };
            ui.OpenDialog(CafeName, "The cafe could not open just now.", "Try again in a moment.", b, null);
        }

        IEnumerator Enter()
        {
            _busy = true;
            var game = WorldGame.Instance;
            if (game == null || game.Player == null) { Debug.Log("R20_FAIL no game"); _busy = false; yield break; }
            float t0 = Time.realtimeSinceStartup;
            Debug.Log("R20_LOADER_START");
            LogMem("before");
            Vector3 here = game.Player.transform.position;
            Carry(game.Player.gameObject); if (game.Dog != null) Carry(game.Dog.gameObject); if (game.Cam != null) Carry(game.Cam.gameObject);
            if (game.Player.marker != null) Carry(game.Player.marker.gameObject);
            var spike = FindFirstObjectByType<SpikeStatus>(); if (spike != null) Carry(spike.gameObject);
            game.BeginCard();
            var ui = FindFirstObjectByType<WorldUi>();
            if (ui != null) { ui.SetPin("r20_door", "", Vector2.zero, false); ui.FadeTo(0.82f, 0.2f); ui.ShowTravel(CafeName, "Opening the doors", "loading"); }
            var path = new string[1];
            var fetch = PlaceBundles.Fetch(PlaceId, path);
            float w0 = Time.realtimeSinceStartup;
            while (fetch.MoveNext())
            {
                if (ui == null) ui = FindFirstObjectByType<WorldUi>();
                if (ui != null) ui.TravelProgress(Mathf.Repeat((Time.realtimeSinceStartup - w0) / 3f, 1f));
                yield return fetch.Current;
            }
            if (PlaceBundles.LastError.Length > 0)
            {
                Debug.Log("R20_FAIL " + PlaceBundles.LastError);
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
            Debug.Log("R20_BUNDLE_DOWNLOADED sec=" + PlaceBundles.LastDownloadSeconds.ToString("F2", CultureInfo.InvariantCulture));
            LogMem("downloaded");
            _scenePath = path[0];
            game.GoThroughDoor(_scenePath, here);
            float guard = Time.realtimeSinceStartup + 90f;
            while (Time.realtimeSinceStartup < guard && !(SceneManager.GetActiveScene().path == _scenePath && game.IsFree && game.PlaceId.Length > 0 && WorldGame.Instance.Player != null && FindFirstObjectByType<Rest20Room>() != null)) yield return null;
            yield return null; yield return null;
            Debug.Log("R20_READY sec=" + (Time.realtimeSinceStartup - t0).ToString("F2", CultureInfo.InvariantCulture));
            if (PlaceBundles.UnloadAfterScene) yield return PlaceBundles.Leave(PlaceId);
            LogMem("in");
            _inPlace = true; _busy = false;
            LogPos();
        }

        IEnumerator AfterLeave()
        {
            yield return PlaceBundles.Leave(PlaceId);
            var game = WorldGame.Instance;
            float guard = Time.realtimeSinceStartup + 60f;
            while (Time.realtimeSinceStartup < guard && !(game != null && game.IsFree)) yield return null;
            yield return null;
            LogMem("left");
            Debug.Log("R20_LEFT scene=" + SceneManager.GetActiveScene().name);
        }
    }
}
