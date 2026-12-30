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
using WorldTour.Core.Progress;
using WorldTour.Game.Ui;
using WorldTour.World.Dogs125;
using WorldTour.World.Gameplay;

namespace WorldTour.World.Dog16
{
    /// <summary>
    /// DOG16A: the way into the dog club, behind the switch. On every hub load it builds a small clubhouse booth on the sidewalk in front of the shop row, just east of the pet shop (the row has no free lot there), at run time: nothing is saved into Hub12.unity.
    /// In range of the door a tag says "dog club" and E (or a click on the door) takes her in through the same door the steampunk place uses: Natalia, Bellatrix and the camera ride over the hub's unloading, the hub goes out through an
    /// empty transition scene, the scene bundle "dog16" comes down, and the room is loaded from it. The room (Dog16Room) leaves by the same door as every shop: LeaveInterior.
    /// Test hook (only with ?wt_test): SendMessage('Dog16','Go', 'enter'|'pos'|'tp:x,z'|'where'|room commands). Log lines D16_*.
    /// </summary>
    [DefaultExecutionOrder(32000)]
    public sealed class Dog16Host : MonoBehaviour
    {
        /// <summary>The words on the club's sign, door tag and cards. Plain words until the owner gives other ones (advisor, 12-16: "dog club", no brackets, everywhere it shows).</summary>
        public const string ClubSign = "dog club";

        public const string ObjectName = "Dog16", PlaceId = "dog16", LotName = "Dog16_Lot";
        public const float Range = 2.6f;
        public static Dog16Host Instance { get; private set; }
        /// <summary>The room registers here so the test hook can reach it.</summary>
        public static Func<string, bool> RoomHook;
        string _scenePath = "";
        readonly List<GameObject> _carried = new List<GameObject>();
        bool _inPlace, _busy, _test, _bound;
        WorldGame _game; WorldUi _ui;
        Transform _lot; Vector3 _stand; int _lotScene = -1; Renderer _signRend;   // POLISH1: the sign panel, so the door tag keeps off its letters
        bool _pending;
        // DOG16B: meeting the town dogs (the breed book's cards)
        public const float MeetRange = 2.4f;
        float _nextMeet, _nextDogs, _toastEnd; Dogs125Dog[] _townDogs = new Dogs125Dog[0];
        static SaveBlob Blob { get { return WorldTour.Game.Boot.Store != null ? WorldTour.Game.Boot.Store.Blob : null; } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Instance = null; RoomHook = null; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (Instance != null || !Dog16Switch.On) return;
            if (FindFirstObjectByType<PlayerController>() == null) return;
            var go = new GameObject(ObjectName);
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<Dog16Host>();
            Instance._test = (Application.absoluteURL ?? "").IndexOf("wt_test", StringComparison.OrdinalIgnoreCase) >= 0;
            SceneManager.sceneLoaded += Instance.OnSceneLoaded;
            Debug.Log("D16_HOST ready");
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
            else if (cmd == "met") { var st = Dog16Save.Read(Blob); Debug.Log("D16_METLIST n=" + st.Met.Count + " ids=" + string.Join(",", st.Met)); }
            else if (cmd == "meetnow") { _nextMeet = 0f; _nextDogs = 0f; }
            else if (cmd == "where") Debug.Log("D16_WHERE inPlace=" + _inPlace + " busy=" + _busy + " lot=" + (_lot != null) + " stand=" + _stand.x.ToString("F1", CultureInfo.InvariantCulture) + ":" + _stand.z.ToString("F1", CultureInfo.InvariantCulture) + " scene=" + SceneManager.GetActiveScene().name);
            else if (cmd.StartsWith("tp:")) { var v = Xz(cmd.Substring(3)); var g = WorldGame.Instance; if (g != null && g.Player != null) { g.Player.Place(new Vector3(v.x, 0, v.y)); LogPos(); } }
            else if (cmd.StartsWith("walkto:")) { var v = Xz(cmd.Substring(7)); var g = WorldGame.Instance; if (g != null && g.Player != null) g.Player.WalkTo(new Vector3(v.x, 0, v.y)); }
            else if (RoomHook != null) RoomHook(cmd);
        }

        static float P(string s) { return float.Parse(s, CultureInfo.InvariantCulture); }
        static Vector2 Xz(string s) { var f = s.Split(','); return new Vector2(P(f[0]), P(f[1])); }

        void LogPos()
        {
            var g = WorldGame.Instance; if (g == null || g.Player == null) { Debug.Log("D16_POS none"); return; }
            var p = g.Player.transform.position; var d = g.Dog != null ? g.Dog.transform.position : Vector3.zero;
            Debug.Log("D16_POS " + p.x.ToString("F2", CultureInfo.InvariantCulture) + " " + p.y.ToString("F2", CultureInfo.InvariantCulture) + " " + p.z.ToString("F2", CultureInfo.InvariantCulture) + " dog " + d.x.ToString("F2", CultureInfo.InvariantCulture) + " " + d.y.ToString("F2", CultureInfo.InvariantCulture) + " " + d.z.ToString("F2", CultureInfo.InvariantCulture) + " scene=" + SceneManager.GetActiveScene().name + " place=" + (_game != null ? _game.PlaceId : ""));
        }

        public static void LogMem(string tag)
        {
            Debug.Log("D16_MEM " + tag + " total=" + (Profiler.GetTotalAllocatedMemoryLong() >> 20) + " reserved=" + (Profiler.GetTotalReservedMemoryLong() >> 20) + " mono=" + (Profiler.GetMonoUsedSizeLong() >> 20));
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
            MeetUpdate();
            bool hub = HubRules.IsHub(_game.PlaceId) && !_inPlace && !_busy;
            if (!hub) { if (_lot == null && _bound) _ui.SetPin("d16_door", "", Vector2.zero, false); if (_game.PlaceId != HubRules.Id) { _lot = null; _lotScene = -1; _ui.SetPin("d16_door", "", Vector2.zero, false); } return; }
            int h = SceneManager.GetActiveScene().handle;
            if (_lot == null || _lotScene != h) { BuildLot(); _lotScene = h; }
            if (_lot == null || _game.Player == null || !_game.IsFree) { _ui.SetPin("d16_door", "", Vector2.zero, false); return; }
            Vector3 p = _game.Player.transform.position;
            float d = Flat(p, _stand);
            Camera cam = _game.Cam;
            if (cam != null)
            {
                Vector3 sp = cam.WorldToScreenPoint(_lot.position + new Vector3(0, 2.6f, 0f));
                bool near = d <= Range;
                bool show = near && sp.z > 0f && sp.x > 140f && sp.x < Screen.width - 140f && sp.y > 60f && sp.y < Screen.height - 110f;
                if (near) WorldInput.OfferE("d16door", d, "go in", new Vector2(sp.x, sp.y), false);
                if (_signRend == null) { Transform se = _lot.Find("SignEdge"); if (se != null) _signRend = se.GetComponent<Renderer>(); }
                if (_signRend != null) _ui.KeepClear("d16_sign", cam, _signRend.bounds);   // POLISH1
                _ui.SetPin("d16_door", WorldInput.EText("d16door", ClubSign), sp, show);
            }
            Keyboard k = Keyboard.current;
            if (d <= Range && k != null && k.eKey.wasPressedThisFrame && WorldInput.EWins("d16door")) { _pending = false; Begin(); return; }
            if (_pending)
            {
                if (d <= Range - 0.2f) { _pending = false; Begin(); }
                else if (!_game.Player.HasTarget) { _pending = false; if (d <= Range + 1.5f) Begin(); }
            }
        }

        static float Flat(Vector3 a, Vector3 b) { a.y = 0f; b.y = 0f; return Vector3.Distance(a, b); }

        // ---------------------------------------------------------------- DOG16B: meeting a town dog adds its card to the breed book

        /// <summary>Talking to a dog (petting it, which Dogs125 remembers in its petted list) or walking close by it (within <see cref="MeetRange"/>) adds its card once. Only when the town dogs exist (the Dogs125 switch is on); nothing here runs in the club.</summary>
        void MeetUpdate()
        {
            if (_toastEnd > 0f && Time.unscaledTime >= _toastEnd) { _toastEnd = 0f; if (_ui != null) _ui.SetPin("d16_met", "", Vector2.zero, false); }
            if (_inPlace || Time.unscaledTime < _nextMeet || _game == null || _game.Player == null) return;
            _nextMeet = Time.unscaledTime + 0.35f;
            if (Dogs125Host.Instance == null) return;
            if (Time.unscaledTime >= _nextDogs) { _nextDogs = Time.unscaledTime + 2f; _townDogs = FindObjectsByType<Dogs125Dog>(FindObjectsSortMode.None); }
            Vector3 p = _game.Player.transform.position;
            foreach (Dogs125Dog d in _townDogs)
            {
                if (d == null || d.Entry == null || d.Hidden || !d.gameObject.activeInHierarchy) continue;
                if (Flat(p, d.transform.position) <= MeetRange) Meet(d.Entry.id, d.Entry.name);
            }
            if (Dogs125Host.State != null && Dogs125Host.State.Petted.Count > 0) foreach (string id in new List<string>(Dogs125Host.State.Petted)) Meet(id, ShownName(id));
        }

        /// <summary>DOG2: the name a child reads in the new-card toast: the town dog's own name, never the internal id (the petted list holds ids only).</summary>
        string ShownName(string id)
        {
            if (_townDogs != null) foreach (Dogs125Dog d in _townDogs) if (d != null && d.Entry != null && d.Entry.id == id && !string.IsNullOrEmpty(d.Entry.name)) return d.Entry.name;
            return string.IsNullOrEmpty(id) ? id : char.ToUpperInvariant(id[0]) + id.Substring(1);
        }

        /// <summary>ART-G switch: only the town's own dogs (those in dogs125.json) have a breed card. Brasswick's street dogs have none and were announced as "New breed card: dog".</summary>
        public static bool TownDogsOnly = true;
        /// <summary>ART-H switch: the club's name sits a little higher and smaller, so the Christmas garland in front of the booth no longer crosses its letters. false = as before.</summary>
        public static bool SignClearOfGarland = true;
        public const float SignTextY = 2.83f, SignTextMax = 3.4f, SignTextYBefore = 2.75f, SignTextMaxBefore = 4f;

        void Meet(string id, string name)
        {
            if (TownDogsOnly && (Dogs125Host.Data == null || Dogs125Host.Data.ById(id) == null)) return;
            var st = Dog16Save.Read(Blob);
            if (!Dog16Breeds.Meet(st, id)) return;
            Dog16Save.Write(Blob, st);
            if (WorldTour.Game.Boot.Store != null) WorldTour.Game.Boot.Store.Save();
            Debug.Log("D16_MET id=" + id + " total=" + st.Met.Count);
            if (_ui != null) { _ui.SetPin("d16_met", "New breed card: " + name, new Vector2(Screen.width * 0.5f, Screen.height - 130f), true); _toastEnd = Time.unscaledTime + 3.5f; }
        }

        bool OnClick(Vector2 screen)
        {
            if (_lot == null || _game == null || !_game.IsFree || _game.Cam == null || _busy || _inPlace) return false;
            Vector3 a = _game.Cam.WorldToScreenPoint(_lot.position + new Vector3(0, 1.3f, 0f));
            if (a.z <= 0f || Vector2.Distance(screen, a) > Screen.height * 0.12f) return false;
            if (WorldInput.PersonNearer(screen, Vector2.Distance(screen, a))) return false;   // BUILD39: someone walking past the door
            if (Flat(_game.Player.transform.position, _stand) <= Range - 0.2f) { Begin(); return true; }
            _pending = true; _game.Player.WalkTo(_stand);
            return true;
        }

        void BuildLot()
        {
            var old = GameObject.Find(LotName); if (old != null) Destroy(old);
            Material mat = Dog16Switch.LotMaterial;
            if (mat == null) { Debug.Log("D16_LOT none (no material)"); return; }
            // next to the pet shop: its door is an empty named ShopDoor_pets; the booth stands 6.9 m east of it (the pet shop's east wall, the science lab's west wall), on the sidewalk, door side to the street
            float x = 7.25f, front = 18.9f;
            GameObject pets = GameObject.Find("ShopDoor_pets");
            if (pets != null) { x = pets.transform.position.x + 6.9f; front = pets.transform.position.z - 1.5f; }
            var root = new GameObject(LotName).transform; root.position = new Vector3(x, 0, front);
            _lot = root; _signRend = null;
            var pb = new MaterialPropertyBlock();
            Color wall = new Color(0.86f, 0.93f, 0.80f), trim = new Color(0.24f, 0.44f, 0.30f), wood = new Color(0.55f, 0.34f, 0.20f), glass = new Color(0.62f, 0.80f, 0.90f), cream = Color.white, gold = new Color(0.95f, 0.78f, 0.28f);
            Box(root, "Body", new Vector3(0, 1.6f, 1.0f), new Vector3(4.2f, 3.2f, 2.0f), mat, wall, pb);
            Box(root, "Roof", new Vector3(0, 3.35f, 0.9f), new Vector3(4.6f, 0.24f, 2.4f), mat, trim, pb);
            Box(root, "DoorFrame", new Vector3(0, 1.1f, -0.06f), new Vector3(1.5f, 2.2f, 0.1f), mat, cream, pb);
            Box(root, "Door", new Vector3(0, 1.05f, -0.12f), new Vector3(1.2f, 2.1f, 0.08f), mat, wood, pb);
            foreach (float sd in new[] { -1.55f, 1.55f }) Box(root, "Window", new Vector3(sd, 1.5f, -0.06f), new Vector3(0.9f, 0.9f, 0.06f), mat, glass, pb);
            Box(root, "SignPanel", new Vector3(0, 2.75f, -0.2f), new Vector3(3.2f, 0.62f, 0.14f), mat, cream, pb);
            Box(root, "SignEdge", new Vector3(0, 2.75f, -0.14f), new Vector3(3.4f, 0.78f, 0.08f), mat, trim, pb);
            Box(root, "Ribbon", new Vector3(-1.7f, 2.0f, -0.16f), new Vector3(0.22f, 0.7f, 0.05f), mat, gold, pb);
            Box(root, "Ribbon", new Vector3(1.7f, 2.0f, -0.16f), new Vector3(0.22f, 0.7f, 0.05f), mat, gold, pb);
            foreach (float sd in new[] { -1f, 1f }) Box(root, "Planter", new Vector3(sd * 1.0f, 0.25f, -0.55f), new Vector3(0.7f, 0.5f, 0.5f), mat, wood, pb);
            var sign = new GameObject("Text_Club"); sign.transform.SetParent(root, false); sign.transform.localPosition = new Vector3(0, SignClearOfGarland ? SignTextY : SignTextYBefore, -0.3f);
            var tmp = sign.AddComponent<TextMeshPro>();
            TMP_FontAsset font = Theme.Font(FontRole.Display); if (font != null) tmp.font = font;
            tmp.text = ClubSign; tmp.fontSize = 3f; tmp.enableAutoSizing = true; tmp.fontSizeMin = 1f; tmp.fontSizeMax = SignClearOfGarland ? SignTextMax : SignTextMaxBefore;
            tmp.alignment = TextAlignmentOptions.Center; tmp.color = new Color32(0x1c, 0x3a, 0x26, 255); tmp.rectTransform.sizeDelta = new Vector2(3.0f, 0.55f); tmp.textWrappingMode = TextWrappingModes.NoWrap;
            sign.transform.localRotation = Quaternion.identity;   // TMP faces away from the camera by default; the sign reads from the street
            LotTrim.Add(root, mat, 1.55f, 1.5f, new Vector2(0.9f, 0.9f), -0.09f, 2.1f, 1.2f, -0.16f, 1.0f, 0.5f);   // ART-L
            _stand = new Vector3(x, 0, front - 1.7f);
            Debug.Log("D16_LOT at=" + x.ToString("F1", CultureInfo.InvariantCulture) + ":" + front.ToString("F1", CultureInfo.InvariantCulture) + " stand=" + _stand.x.ToString("F1", CultureInfo.InvariantCulture) + ":" + _stand.z.ToString("F1", CultureInfo.InvariantCulture) + " pets=" + (pets != null ? "found" : "default"));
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
            ui.OpenDialog(ClubSign, "The club could not open just now.", "Try again in a moment.", b, null);
        }

        IEnumerator Enter()
        {
            _busy = true;
            var game = WorldGame.Instance;
            if (game == null || game.Player == null) { Debug.Log("D16_FAIL no game"); _busy = false; yield break; }
            float t0 = Time.realtimeSinceStartup;
            Debug.Log("D16_LOADER_START");
            LogMem("before");
            Vector3 here = game.Player.transform.position;
            Carry(game.Player.gameObject); if (game.Dog != null) Carry(game.Dog.gameObject); if (game.Cam != null) Carry(game.Cam.gameObject);
            if (game.Player.marker != null) Carry(game.Player.marker.gameObject);
            var spike = FindFirstObjectByType<SpikeStatus>(); if (spike != null) Carry(spike.gameObject);
            game.BeginCard();
            var ui = FindFirstObjectByType<WorldUi>();
            if (ui != null) { ui.SetPin("d16_door", "", Vector2.zero, false); ui.FadeTo(0.82f, 0.2f); ui.ShowTravel(ClubSign, "Opening the doors", "loading"); }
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
                Debug.Log("D16_FAIL " + PlaceBundles.LastError);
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
            Debug.Log("D16_BUNDLE_DOWNLOADED sec=" + PlaceBundles.LastDownloadSeconds.ToString("F2", CultureInfo.InvariantCulture));
            LogMem("downloaded");
            _scenePath = path[0];
            game.GoThroughDoor(_scenePath, here);
            float guard = Time.realtimeSinceStartup + 90f;
            while (Time.realtimeSinceStartup < guard && !(SceneManager.GetActiveScene().path == _scenePath && game.IsFree && game.PlaceId.Length > 0 && WorldGame.Instance.Player != null && FindFirstObjectByType<Dog16Room>() != null)) yield return null;
            yield return null; yield return null;
            Debug.Log("D16_READY sec=" + (Time.realtimeSinceStartup - t0).ToString("F2", CultureInfo.InvariantCulture));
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
            Debug.Log("D16_LEFT scene=" + SceneManager.GetActiveScene().name);
        }
    }
}
