using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;
using WorldTour.Core.Meta;
using WorldTour.Core.Progress;
using WorldTour.Game;
using WorldTour.Game.Audio;
using WorldTour.Game.Prefs;
using WorldTour.World.Wardrobe;

namespace WorldTour.World.Gameplay
{
    /// <summary>
    /// The shop kit (phase 10B.1 boutique, generalised in 11A for the furniture store, the music shop and the pet shop). Each shop is its own small scene, loaded
    /// alone as for a travel; <see cref="ShopRules"/> says which (the scene's WorldPlace names the interior: boutique, furniture, music, pets) and what is on its racks.
    /// Outside, every door to a shop is an empty "ShopDoor_" + id (and the coffee street's older "BoutiqueDoor"), see <see cref="ShopDoors"/>. Inside, by name:
    /// a shopkeeper ("Shopkeeper"), the racks ("Rack_" + rack key, each with a "Stand" child), a mirror ("Mirror", with a "Stand"; the try-on for things she wears),
    /// a display ("Preview", where a home piece is shown before she buys it) and the way out ("DoorOut", a mat at the front).
    /// Everything works by mouse (click a rack, the mirror, the shopkeeper or the mat) and by keyboard (walk up and press E; the mat and doors also open by walking onto them).
    /// A rack opens the store: cards with a name, a price and a few buttons. A thing she wears is shown on her (or riff, or in her hands) at the mirror
    /// (<see cref="AvatarPreview.TryOn"/>); a home piece stands on the display. Buying is <see cref="ShopRules.Buy"/>: coins only, saved at once, nothing ever taken away.
    /// Log lines: WT_BOUTIQUE_DOOR, WT_BOUTIQUE_OPEN, WT_BOUTIQUE_RACK, WT_BOUTIQUE_ITEM, WT_BOUTIQUE_BUY, WT_BOUTIQUE_CLOSE; test only (page URL has wt_test):
    /// WT_BOUTIQUE_TARGETS with each spot's screen position, ?wt_goto=furniture|music|pets, and SendMessage("WorldGame","TestShop","furniture:in"|"out").
    /// </summary>
    public sealed class BoutiqueGame : MonoBehaviour
    {
        public const float DoorRadius = 1.1f, SpotRange = 2.6f;
        const float CloseDistance = 4.4f, CloseHeight = 1.5f, CloseFov = 38f;
        const float PreviewDistance = 4.6f, PreviewHeight = 2.3f, PreviewFov = 40f, PreviewSize = 2.2f;

        public static BoutiqueGame Instance { get; private set; }

        sealed class Spot
        {
            public string Key, Label, Verb = "look";
            public Transform T;
            public Vector3 Stand;
            /// <summary>A door's spot just outside, where the save keeps her while she is inside.</summary>
            public Vector3 Return;
            public float Range = SpotRange, PinLift = 2.4f, ClickLift = 1.1f;
            public bool Auto, Armed = true;
            /// <summary>11A look review: a door whose painted sign already says its name gets no blue tag (the "go in" card on approach stays).</summary>
            public bool NoTag;
            public Action Act;
        }

        WorldGame _game;
        WorldUi _ui;
        readonly List<Spot> _spots = new List<Spot>();
        Spot _pending;
        string _interior = "";
        ShopInfo _shop;
        float _nextTargets;
        const int MaxTags = 4;
        readonly List<Vector3> _shown = new List<Vector3>();
        readonly List<Spot> _order = new List<Spot>();
        readonly List<string> _shownKeys = new List<string>();

        // the store
        bool _trying;
        int _rack, _item, _color, _pattern;
        string _justBought;
        Transform _mirrorStand, _preview;
        HomeStock _stock;
        GameObject _previewModel;
        string _previewId;
        enum View { None, Mirror, Display }
        View _view = View.None;
        Coroutine _cam;
        DogFollower _dog;
        float _savedFov = 44f;

        public bool IsOpen { get { return _trying; } }
        /// <summary>Inside any shop.</summary>
        public bool Inside { get { return _shop != null; } }
        public ShopInfo CurrentShop { get { return _shop; } }

        static SaveBlob Blob { get { return Boot.Store != null ? Boot.Store.Blob : null; } }

        public void Init(WorldGame game, WorldUi ui)
        {
            Instance = this;
            _game = game; _ui = ui;
            var prev = WorldInput.ClickUsed;
            WorldInput.ClickUsed = p => OnClick(p) || (prev != null && prev(p));
            if (WorldGame.TestMode) StartCoroutine(TestGoto());
        }

        void OnDestroy() { if (Instance == this) Instance = null; WorldShop.HoldGuitar = false; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Instance = null; }

        // ---------- a place loaded ----------

        /// <summary>After every scene loads (WorldGame.Bind): find this scene's doors, or the shop's racks, mirror and display, by name.</summary>
        public void PlaceLoaded(string placeId, string interior)
        {
            _interior = interior ?? "";
            _shop = _interior.Length > 0 ? ShopRules.ById(_interior) : null;
            _spots.Clear();
            _pending = null;
            _trying = false;
            _view = View.None;
            _mirrorStand = null; _preview = null; _stock = null; _previewModel = null; _previewId = null;
            WorldShop.HoldGuitar = false;
            if (_cam != null) { StopCoroutine(_cam); _cam = null; }
            if (_ui != null) _ui.CardOffset = Vector2.zero;
            if (_shop != null) FindInside();
            else if (_interior.Length == 0) FindDoors(placeId);
            Vector3 p = _game.Player != null ? _game.Player.transform.position : Vector3.zero;
            foreach (Spot s in _spots) if (s.Auto) s.Armed = Flat(p, s.T.position) > s.Range + 0.6f;   // never opens a door she arrived beside
            if (_shop != null) Debug.Log("WT_XMAS rack seasonal=" + ShopRules.SeasonalCount(_shop, Season12.Active) + " shop=" + _shop.Id);
            Debug.Log("WT_BOUTIQUE_SPOTS place=" + placeId + " interior=" + (_interior.Length > 0 ? _interior : "none") + " spots=" + _spots.Count);
        }

        static Transform Find(string name)
        {
            GameObject go = GameObject.Find(name);
            return go != null ? go.transform : null;
        }

        static Vector3 StandOf(Transform t, Vector3 fallback)
        {
            Transform s = t.Find("Stand");
            return s != null ? s.position : fallback;
        }

        void FindDoors(string placeId)
        {
            foreach (ShopInfo shop in ShopRules.All)
            {
                List<Transform> doors = ShopDoors.Find(shop.Id, shop.Id == ShopRules.Boutique ? "BoutiqueDoor" : null, placeId);
                for (int i = 0; i < doors.Count; i++)
                {
                    Transform door = doors[i];
                    ShopInfo s = shop;
                    Vector3 back = ShopDoors.ReturnSpot(door, new Vector3(0.4f, 0f, -1.6f));
                    _spots.Add(new Spot
                    {
                        Key = shop.Id + "_door" + (i > 0 ? i.ToString(CultureInfo.InvariantCulture) : ""), Label = shop.Name, Verb = "go in", T = door, Stand = door.position, Return = back,
                        Range = DoorRadius, Auto = true, PinLift = 3.3f, ClickLift = 1.2f, NoTag = true, Act = () => AskEnter(s, back),
                    });
                }
            }
        }

        void FindInside()
        {
            Transform mat = Find("DoorOut");
            if (mat != null)   // 11A: the "exit" tag sits on the mat, not up in the middle of the room
                _spots.Add(new Spot { Key = "door_out", Label = ShopRules.Exit, Verb = "go out", T = mat, Stand = mat.position, Range = 1.3f, Auto = true, PinLift = 0.45f, ClickLift = 0.2f, Act = AskLeave });
            Transform keeper = Find("Shopkeeper");
            if (keeper != null)
            {
                // 12.2 (FIX12): in the new shops (Interior12_*) the tag hangs lower, between the shopkeeper's head and the talk bubble over them (at 2.9 m it covered the bubble)
                float lift = keeper.gameObject.scene.name.StartsWith("Interior12_", StringComparison.Ordinal) ? 2.2f : 2.9f;
                _spots.Add(new Spot { Key = "shopkeeper", Label = BoutiqueRules.Shopkeeper, Verb = "talk", T = keeper, Stand = keeper.position + new Vector3(-0.5f, 0f, -1.8f), Range = 2.8f, PinLift = lift, ClickLift = 1.0f, Act = Talk });
            }
            Transform mirror = Find("Mirror");
            if (mirror != null)
            {
                _mirrorStand = mirror.Find("Stand");
                _spots.Add(new Spot { Key = "mirror", Label = BoutiqueRules.Mirror, Verb = "try on", T = mirror, Stand = StandOf(mirror, mirror.position + new Vector3(0f, 0f, -2.0f)), Range = 3.4f, PinLift = 2.7f, ClickLift = 1.3f, Act = () => OpenRack(MirrorRack()) });
            }
            _preview = Find("Preview");
            _stock = UnityEngine.Object.FindFirstObjectByType<HomeStock>();
            for (int i = 0; i < Racks.Count; i++)
            {
                ShopRack r = Racks[i];
                Transform rack = Find("Rack_" + r.Key);
                if (rack == null) continue;
                int idx = i;
                _spots.Add(new Spot { Key = "rack_" + r.Key, Label = r.Label, Verb = "look", T = rack, Stand = StandOf(rack, rack.position + new Vector3(0f, 0f, -1.7f)), PinLift = 2.3f, ClickLift = 1.0f, Act = () => OpenRack(idx) });
            }
        }

        /// <summary>The rack the mirror opens: the one she was on if it is a thing to wear, else the first such rack.</summary>
        int MirrorRack()
        {
            if (_rack < Racks.Count && Racks[_rack].Kind == GoodKind.Wear) return _rack;
            for (int i = 0; i < Racks.Count; i++) if (Racks[i].Kind == GoodKind.Wear) return i;
            return 0;
        }

        // ---------- near a door, a rack, the mirror ----------

        static float Flat(Vector3 a, Vector3 b) { a.y = 0; b.y = 0; return Vector3.Distance(a, b); }

        void Update()
        {
            if (_game == null || _spots.Count == 0) return;
            Camera cam = _game.Cam;
            if (WorldGame.TestMode && cam != null && Time.unscaledTime >= _nextTargets)
            {
                _nextTargets = Time.unscaledTime + 0.4f;
                try { LogTargets(cam); } catch (System.Exception) { Debug.Log("WT_TARGETS_SKIP boutique"); }
            }
            if (_previewModel != null && !GameSettings.ReducedMotion) _previewModel.transform.Rotate(0f, 30f * Time.unscaledDeltaTime, 0f, Space.World);
            if (!_game.IsFree || _trying || _game.Player == null) return;
            Vector3 p = _game.Player.transform.position;
            Keyboard k = Keyboard.current;
            bool eKey = k != null && k.eKey.wasPressedThisFrame;
            Spot nearest = null; float best = float.MaxValue;
            _shown.Clear(); _shownKeys.Clear();
            _order.Clear(); _order.AddRange(_spots);
            _order.Sort((a, b) => Flat(p, a.T.position).CompareTo(Flat(p, b.T.position)));
            foreach (Spot s in _order)
            {
                float d = Flat(p, s.T.position);
                bool near = d <= s.Range;
                if (near && d < best) { best = d; nearest = s; }
                if (cam != null)
                {
                    // only the nearest few name tags, and never two that would touch: nothing overlaps and nothing is cut off at the edge
                    Vector3 sp = cam.WorldToScreenPoint(s.T.position + Vector3.up * s.PinLift);
                    string text = near ? s.Label + " (press E)" : s.Label;
                    float w = Mathf.Clamp(40f + 14.5f * text.Length, 150f, 360f);
                    bool onScreen = sp.z > 0f && sp.x > w * 0.5f + 20f && sp.x < Screen.width - w * 0.5f - 20f && sp.y > 60f && sp.y < Screen.height - 110f;
                    bool show = onScreen && !s.NoTag && _shown.Count < MaxTags;
                    if (show)
                        foreach (Vector3 o in _shown)
                            if (Mathf.Abs(o.x - sp.x) < (o.z + w) * 0.5f + 12f && Mathf.Abs(o.y - sp.y) < 64f) { show = false; break; }
                    if (show) _shown.Add(new Vector3(sp.x, sp.y, w));
                    _ui.SetPin("b_" + s.Key, text, sp, show);
                    if (show) _shownKeys.Add(s.Key);
                }
                if (s.Auto)
                {
                    if (s.Armed && d < s.Range * 0.85f) { s.Armed = false; s.Act(); return; }
                    if (!s.Armed && d > s.Range + 1.2f) s.Armed = true;
                }
            }
            if (eKey && nearest != null) { _pending = null; nearest.Act(); return; }
            if (_pending != null)
            {
                float dp = Flat(p, _pending.T.position);
                if (dp <= _pending.Range - 0.2f) { Spot s = _pending; _pending = null; s.Act(); }
                else if (!_game.Player.HasTarget)
                {
                    // she has walked to the spot's stand and stopped: that is "there", even if the stand is a little farther than the key range (the mirror)
                    Spot s = _pending; _pending = null;
                    if (dp <= s.Range + 1.5f) s.Act();
                }
            }
        }

        bool OnClick(Vector2 screen)
        {
            if (_spots.Count == 0 || _trying || _game == null || !_game.IsFree || _game.Cam == null) return false;
            Camera cam = _game.Cam;
            Spot hit = null; float best = Screen.height * 0.09f;
            foreach (Spot s in _spots)
            {
                Vector3 a = cam.WorldToScreenPoint(s.T.position + Vector3.up * s.ClickLift), b = cam.WorldToScreenPoint(s.T.position + Vector3.up * s.PinLift);
                if (a.z <= 0f) continue;
                float d = Mathf.Min(Vector2.Distance(screen, a), Vector2.Distance(screen, b));
                if (d < best) { best = d; hit = s; }
            }
            if (hit == null) return false;
            Vector3 p = _game.Player.transform.position;
            if (Flat(p, hit.T.position) <= hit.Range - 0.2f) { hit.Act(); return true; }
            _pending = hit;
            _game.Player.WalkTo(hit.Stand);
            return true;
        }

        void LogTargets(Camera cam)
        {
            var sb = new System.Text.StringBuilder("WT_BOUTIQUE_TARGETS");
            foreach (Spot s in _spots)
            {
                Vector3 a = cam.WorldToScreenPoint(s.T.position + Vector3.up * s.ClickLift);
                sb.Append(' ').Append(s.Key).Append('=').Append(Mathf.RoundToInt(a.x).ToString(CultureInfo.InvariantCulture)).Append(':')
                  .Append(Mathf.RoundToInt(Screen.height - a.y).ToString(CultureInfo.InvariantCulture))
                  .Append(";d=").Append(Flat(_game.Player.transform.position, s.T.position).ToString("0.0", CultureInfo.InvariantCulture));
            }
            sb.Append(" tags=").Append(string.Join(",", _shownKeys));   // the name tags on screen (test only)
            Debug.Log(sb.ToString());
        }

        // ---------- the doors ----------

        void AskEnter(ShopInfo shop, Vector3 back)
        {
            _game.BeginCard();
            Debug.Log("WT_BOUTIQUE_DOOR ask=enter shop=" + shop.Id);
            string scene = Interior12.SceneOf(shop.Scene);   // 12.2 (INT12): the new-look interior when the build has it (the live name otherwise)
            bool open = Application.CanStreamedLevelBeLoaded(scene);
            var buttons = new List<DialogButton>();
            if (open) buttons.Add(new DialogButton { Label = BoutiqueRules.DoorGoIn, OnClick = () => _game.GoThroughDoor(scene, back) });
            buttons.Add(new DialogButton { Label = BoutiqueRules.DoorStay, Ghost = true, OnClick = _game.EndCard });
            _ui.OpenDialog(shop.Name, open ? shop.DoorLine : "closed today. come back soon!", null, buttons, null);
        }

        void AskLeave()
        {
            _game.BeginCard();
            Debug.Log("WT_BOUTIQUE_DOOR ask=leave");
            var buttons = new List<DialogButton>
            {
                new DialogButton { Label = BoutiqueRules.LeaveGo, OnClick = () => ShopDoors.Leave(_game) },
                new DialogButton { Label = BoutiqueRules.LeaveStay, Ghost = true, OnClick = _game.EndCard },
            };
            _ui.OpenDialog("the street", ShopRules.LeaveLine, null, buttons, null);
        }

        void Talk()
        {
            _game.BeginCard();
            Spot keeper = _spots.Find(s => s.Key == "shopkeeper");
            if (keeper != null) _game.Player.Face(keeper.T.position);
            var buttons = new List<DialogButton>
            {
                new DialogButton { Label = BoutiqueRules.Look, OnClick = () => OpenRack(_rack) },
                new DialogButton { Label = "bye", Ghost = true, OnClick = _game.EndCard },
            };
            _ui.OpenDialog(BoutiqueRules.Shopkeeper, SeasonLines.ForShop(_shop.Id) ?? _shop.Welcome, _shop.WelcomeLooking, buttons, null);   // 12X.1: the season's line while the season is on
        }

        // ---------- the store: a rack, then its goods ----------

        ShopRack Rack { get { return Racks[_rack]; } }

        /// <summary>12X.2: this shop's racks now (the boutique gains the scarves and mittens rack while the season is on).</summary>
        string _colorFor;

        IReadOnlyList<ShopRack> Racks { get { return ShopRules.RacksFor(_shop, Season12.Active); } }

        void OpenRack(int rackIndex)
        {
            if (Blob == null || _shop == null || Racks.Count == 0) return;
            _rack = Mathf.Clamp(rackIndex, 0, Racks.Count - 1);
            if (!_trying) StartTrying();
            ShowRack();
        }

        /// <summary>Test only (WorldGame.TestBoutique): opens a rack, steps through <paramref name="steps"/> items and colors as a player's clicks would, and closes the store.</summary>
        public void TestBrowse(int steps) { if (Blob != null && !_trying && _shop != null) StartCoroutine(BrowseRoutine(steps)); }

        bool _heapLog;

        IEnumerator BrowseRoutine(int steps)
        {
            _heapLog = true;
            Heap("open");
            OpenRack(0);
            Heap("rack");
            OpenItems();
            Heap("items");
            for (int i = 0; i < steps; i++)
            {
                yield return new WaitForSecondsRealtime(0.2f);   // one click at a time, as a player does, so the garbage collector gets its frames
                _item++; _color = (_color + 1) % AvatarCatalogue.PaletteHex.Count; ShowItem(); Heap("step" + i);
            }
            yield return new WaitForSecondsRealtime(0.2f);
            Finish();
            Heap("closed");
            _heapLog = false;
        }

        static void Heap(string tag) { Debug.Log("WT_BROWSE_HEAP " + tag + " monoUsed=" + (UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong() >> 20) + " monoHeap=" + (UnityEngine.Profiling.Profiler.GetMonoHeapSizeLong() >> 20) + " t=" + Mathf.RoundToInt(Time.realtimeSinceStartup * 1000f)); }

        void StartTrying()
        {
            _trying = true;
            _pending = null;
            _view = View.None;
            _game.BeginCard();
            _ui.CardOffset = new Vector2(190f, -40f);   // the card sits right of the mirror or the display, so what she tries stays in sight
            if (_game.Cam != null) _savedFov = _game.Cam.fieldOfView;
            Debug.Log("WT_BOUTIQUE_OPEN shop=" + _shop.Id + " coins=" + CoinRules.Coins(Blob));
        }

        void StopTrying()
        {
            if (!_trying) return;
            _trying = false;
            AvatarPreview.TryOn(null);   // the saved look again
            WorldShop.HoldGuitar = false;
            ClearPreview();
            _ui.CardOffset = Vector2.zero;
            Debug.Log("WT_BOUTIQUE_CLOSE coins=" + CoinRules.Coins(Blob));
            if (_cam != null) StopCoroutine(_cam);
            _view = View.None;
            _cam = StartCoroutine(ReturnView());
        }

        /// <summary>Moves the camera to the mirror (things she wears) or the display (home pieces) when the rack's kind asks for the other one.</summary>
        void ViewFor(ShopRack r)
        {
            View want = r.Kind == GoodKind.Home && _preview != null ? View.Display : View.Mirror;
            if (want == _view) return;
            _view = want;
            if (_cam != null) StopCoroutine(_cam);
            _cam = StartCoroutine(want == View.Display ? DisplayView() : MirrorView());
        }

        /// <summary>The camera comes in on her at the mirror, her a little left of the middle so the cards have the rest of the screen.</summary>
        IEnumerator MirrorView()
        {
            Camera cam = _game.Cam;
            FollowCamera follow = _game.Follow;
            if (cam == null || _game.Player == null) yield break;
            if (follow != null) follow.frozen = true;
            Vector3 stand = _mirrorStand != null ? _mirrorStand.position : _game.Player.transform.position;
            stand.y = 0f;
            _game.Player.Place(stand);
            _game.Player.transform.rotation = Quaternion.LookRotation(Vector3.back, Vector3.up);
            _dog = _game.Dog;
            if (_dog != null)
            {
                // riff sits beside her (on the viewer's right) instead of walking in front of the lens
                Vector3 dp; Quaternion dr;
                WorldShop.DogPose(stand, Vector3.back, 0f, out dp, out dr);
                _dog.enabled = false;
                _dog.transform.SetPositionAndRotation(dp, dr);
            }
            Vector3 pos = stand + Vector3.back * CloseDistance + Vector3.up * CloseHeight;
            Quaternion rot = Quaternion.LookRotation((stand + Vector3.right * 1.7f + Vector3.up * 0.95f) - pos, Vector3.up);
            yield return Glide(cam, pos, rot, CloseFov);
        }

        /// <summary>The camera looks at the display, the piece a little left of the middle, she stands beside it.</summary>
        IEnumerator DisplayView()
        {
            Camera cam = _game.Cam;
            FollowCamera follow = _game.Follow;
            if (cam == null || _game.Player == null || _preview == null) yield break;
            if (follow != null) follow.frozen = true;
            Vector3 c = _preview.position; c.y = 0f;
            Vector3 stand = StandOf(_preview, c + new Vector3(-1.6f, 0f, -1.0f)); stand.y = 0f;
            _game.Player.Place(stand);
            _game.Player.Face(c);
            Vector3 pos = c + Vector3.back * PreviewDistance + Vector3.up * PreviewHeight;
            Quaternion rot = Quaternion.LookRotation((c + Vector3.right * 1.7f + Vector3.up * 0.8f) - pos, Vector3.up);
            yield return Glide(cam, pos, rot, PreviewFov);
        }

        IEnumerator Glide(Camera cam, Vector3 pos, Quaternion rot, float fov)
        {
            Vector3 p0 = cam.transform.position; Quaternion r0 = cam.transform.rotation; float f0 = cam.fieldOfView;
            float dur = GameSettings.ReducedMotion ? 0.01f : 0.55f, t = 0f;
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                float e = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / dur));
                cam.transform.position = Vector3.Lerp(p0, pos, e);
                cam.transform.rotation = Quaternion.Slerp(r0, rot, e);
                cam.fieldOfView = Mathf.Lerp(f0, fov, e);
                yield return null;
            }
            cam.transform.position = pos; cam.transform.rotation = rot; cam.fieldOfView = fov;
            _cam = null;
        }

        IEnumerator ReturnView()
        {
            Camera cam = _game.Cam;
            FollowCamera follow = _game.Follow;
            if (cam != null && follow != null)
            {
                Vector3 from = cam.transform.position; Quaternion rotFrom = cam.transform.rotation; float fovFrom = cam.fieldOfView;
                float dur = GameSettings.ReducedMotion ? 0.01f : 0.5f, t = 0f;
                while (t < dur)
                {
                    t += Time.unscaledDeltaTime;
                    float e = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / dur));
                    cam.transform.position = Vector3.Lerp(from, follow.FollowPosition, e);
                    cam.transform.rotation = Quaternion.Slerp(rotFrom, follow.FollowRotation, e);
                    cam.fieldOfView = Mathf.Lerp(fovFrom, _savedFov, e);
                    yield return null;
                }
                cam.fieldOfView = _savedFov;
            }
            if (follow != null) { follow.ResetVelocity(); follow.frozen = false; }
            if (_dog != null) { _dog.enabled = true; _dog = null; }
            _cam = null;
        }

        // ---------- the display: a home piece on the stand ----------

        void ShowPreview(ShopGood g)
        {
            if (_preview == null || _stock == null) return;
            if (_previewId == g.Id && _previewModel != null) return;
            ClearPreview();
            GameObject prefab = _stock.PrefabOf(g.Id);
            if (prefab == null) return;
            _previewModel = Instantiate(prefab, _preview.position, Quaternion.identity);
            _previewModel.name = "PreviewPiece";
            _previewId = g.Id;
            // big pieces shrink to fit the display; a poster (it hangs toward +z on a wall) stands on the display facing the camera
            if (g.Piece != null && g.Piece.Layer == HomeLayer.Wall) _previewModel.transform.position += new Vector3(0f, -1.0f, 0f);
            Bounds b = new Bounds(_previewModel.transform.position, Vector3.zero);
            bool first = true;
            foreach (Renderer r in _previewModel.GetComponentsInChildren<Renderer>()) { if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds); }
            float big = Mathf.Max(b.size.x, b.size.y, b.size.z);
            if (big > PreviewSize)
            {
                float k = PreviewSize / big;
                _previewModel.transform.localScale *= k;
                _previewModel.transform.position = _preview.position + (_previewModel.transform.position - _preview.position) * k;
            }
        }

        void ClearPreview()
        {
            if (_previewModel != null) Destroy(_previewModel);
            _previewModel = null; _previewId = null;
        }

        // ---------- the cards ----------

        /// <summary>A rack's card: which rack, what she has, and the way into its goods.</summary>
        void ShowRack()
        {
            SaveBlob s = Blob;
            ShopRack r = Rack;
            AvatarPreview.TryOn(null);
            WorldShop.HoldGuitar = r.Kind == GoodKind.Wear && r.Source == AvatarCatalogue.Guitar;
            ClearPreview();
            ViewFor(r);
            string owned = r.Kind == GoodKind.Wear ? BoutiqueRules.Owned(s, r.Source, Season12.Active) + " yours" : OwnedHome(s, r);
            Debug.Log("WT_BOUTIQUE_RACK slot=" + r.Key + " shop=" + _shop.Id + " owned=" + owned);
            var buttons = new List<DialogButton>
            {
                new DialogButton { Label = BoutiqueRules.Look, OnClick = OpenItems },
            };
            if (Racks.Count > 1)
                buttons.Add(new DialogButton { Label = BoutiqueRules.OtherRack, Ghost = true, Closes = false, OnClick = () => { _rack = (_rack + 1) % Racks.Count; ShowRack(); } });
            buttons.Add(new DialogButton { Label = BoutiqueRules.Done, Ghost = true, OnClick = Finish });
            _ui.OpenDialog(r.Label, ShopRules.RackLine(r), BoutiqueRules.Wallet(CoinRules.Coins(s)) + " - " + owned, buttons, null, true, 640f);
        }

        static string OwnedHome(SaveBlob s, ShopRack r)
        {
            int n = 0;
            foreach (HomePiece p in HomeCatalogue.InCategory(r.Source)) n += HomeRules.Count(s, p.Id);
            return ShopRules.AtHome(n);
        }

        void OpenItems()
        {
            SaveBlob s = Blob;
            ShopRack r = Rack;
            List<ShopGood> goods = ShopRules.Goods(r, Season12.Active);
            _item = 0; _color = 0; _pattern = 0; _colorFor = null;
            if (r.Kind == GoodKind.Wear)
            {
                AvatarPick worn = AvatarRules.Look(s).Get(r.Source);
                _item = Mathf.Max(0, goods.FindIndex(g => worn != null && g.Id == worn.Id));
                _color = worn != null ? worn.Color : 0;
                _pattern = worn != null ? worn.Pattern : 0;
            }
            ShowItem();
        }

        /// <summary>One good: its name, its price or "yours", shown on her at the mirror or on the display. Buttons: buy or wear, previous, next, color, pattern, back.</summary>
        void ShowItem()
        {
            SaveBlob s = Blob;
            ShopRack r = Rack;
            List<ShopGood> goods = ShopRules.Goods(r, Season12.Active);
            if (goods.Count == 0) { ShowRack(); return; }
            _item = (_item % goods.Count + goods.Count) % goods.Count;
            ShopGood g = goods[_item];
            if (g.Kind == GoodKind.Wear && g.Item != null && g.Item.DefaultColor >= 0 && g.Id != _colorFor)   // 12X.2: a seasonal item is first shown in its festive colour (hers, if she wears it)
            {
                AvatarPick w0 = AvatarRules.Look(s).Get(r.Source);
                _color = w0 != null && w0.Id == g.Id ? w0.Color : g.Item.DefaultColor;
            }
            _colorFor = g.Id;
            ItemState st = ShopRules.StateOf(s, g);
            var buttons = new List<DialogButton>();
            string sub;
            bool wear = g.Kind == GoodKind.Wear;
            AvatarPick shown = null;
            if (wear)
            {
                string slot = r.Source;
                AvatarPick worn = AvatarRules.Look(s).Get(slot);
                shown = new AvatarPick(g.Id, AvatarCatalogue.TakesColor(slot) ? _color : 0, AvatarCatalogue.ItemTakesPattern(g.Id) ? _pattern : 0);
                if (_heapLog) Heap("beforeTryOn");
                AvatarPreview.TryOn(BoutiqueRules.TryLook(s, g.Item, shown.Color, shown.Pattern));
                if (_heapLog) Heap("afterTryOn");
                if (st == ItemState.Wearing && !shown.Same(worn)) st = ItemState.Yours;   // her item in another color: she can still put that on
            }
            else ShowPreview(g);
            Debug.Log("WT_BOUTIQUE_ITEM id=" + g.Id + " state=" + st + " price=" + g.Price + " color=" + (shown != null ? shown.Color : 0) + " pattern=" + (shown != null ? shown.Pattern : 0) + " coins=" + CoinRules.Coins(s));

            switch (st)
            {
                case ItemState.CanBuy:
                    buttons.Add(new DialogButton { Label = BoutiqueRules.BuyLabel(g.Price), Closes = false, OnClick = () => Buy(g) });
                    break;
                case ItemState.TooMuch:
                    buttons.Add(new DialogButton { Label = BoutiqueRules.NeedLabel(g.Price - CoinRules.Coins(s)), Closes = false, OnClick = () => { } });
                    break;
                case ItemState.Yours:
                    if (wear) buttons.Add(new DialogButton { Label = BoutiqueRules.WearIt, Closes = false, OnClick = () => WearIt(g) });
                    break;
                default:
                    buttons.Add(new DialogButton { Label = BoutiqueRules.OnNow, Closes = false, OnClick = () => { } });
                    break;
            }
            buttons.Add(new DialogButton { Label = BoutiqueRules.Before, Ghost = true, Closes = false, OnClick = () => { _item--; _justBought = null; ShowItem(); } });
            buttons.Add(new DialogButton { Label = BoutiqueRules.Next, Ghost = true, Closes = false, OnClick = () => { _item++; _justBought = null; ShowItem(); } });
            bool none = AvatarCatalogue.Key(g.Id) == "none";
            if (wear && AvatarCatalogue.TakesColor(r.Source) && !none)
                buttons.Add(new DialogButton { Label = BoutiqueRules.Colour, Ghost = true, Closes = false, OnClick = () => { _color = (_color + 1) % AvatarCatalogue.PaletteHex.Count; ShowItem(); } });
            if (wear && AvatarCatalogue.ItemTakesPattern(g.Id))
                buttons.Add(new DialogButton { Label = "pattern", Ghost = true, Closes = false, OnClick = () => { _pattern = (_pattern + 1) % AvatarCatalogue.PatternNames.Count; ShowItem(); } });
            buttons.Add(new DialogButton { Label = BoutiqueRules.Back, Ghost = true, OnClick = () => { _justBought = null; ShowRack(); } });

            switch (st)
            {
                case ItemState.CanBuy: sub = BoutiqueRules.Price(g.Price); break;
                case ItemState.TooMuch: sub = BoutiqueRules.Price(g.Price) + " - " + BoutiqueRules.Wallet(CoinRules.Coins(s)); break;
                case ItemState.Yours: sub = "yours"; break;
                default: sub = "yours - on now"; break;
            }
            if (!wear)
            {
                int n = ShopRules.HomeCount(s, g);
                if (n > 0 && st != ItemState.Yours) sub += " - " + ShopRules.AtHome(n);
                else if (n > 0) sub = ShopRules.AtHome(n);
                if (_justBought == g.Id) sub = ShopRules.BoughtHome;
            }
            else if (!none && AvatarCatalogue.TakesColor(r.Source))
            {
                string pat = AvatarCatalogue.ItemTakesPattern(g.Id) && shown.Pattern > 0 ? " " + AvatarCatalogue.PatternNames[shown.Pattern] : "";
                sub += " - " + AvatarCatalogue.PaletteNames[shown.Color] + pat;
            }
            _ui.OpenDialog(r.Label, g.Name, sub, buttons, null, true, 820f);
            if (_heapLog) Heap("afterDialog");
        }

        void Buy(ShopGood g)
        {
            if (!TapGuard.Once("buy:" + g.Id, Time.unscaledTime)) return;   // CR1: a double tap bought two
            SaveBlob s = Blob;
            BuyResult res = ShopRules.Buy(s, g.Id, _color, _pattern);
            Debug.Log("WT_BOUTIQUE_BUY id=" + g.Id + " result=" + res + " kind=" + g.Kind + " coins=" + CoinRules.Coins(s) + " fans=" + s.Fans.Lifetime + "/" + s.Fans.Balance
                + (g.Kind == GoodKind.Home ? " home=" + HomeRules.Count(s, g.Id) : ""));
            if (res.Ok)
            {
                if (Boot.Store != null) Boot.Store.Save();   // saved at once, as every purchase is
                if (!WorldTour.Game.Audio.Snd.BuyWithoutGuitar || !WorldTour.Game.Audio.Snd.Play("shop.buy")) Sfx.Play(SfxId.Strum);
                _justBought = g.Kind == GoodKind.Home ? g.Id : null;
            }
            ShowItem();
        }

        void WearIt(ShopGood g)
        {
            SaveBlob s = Blob;
            bool ok = BoutiqueRules.WearOwned(s, g.Id, _color, _pattern);
            Debug.Log("WT_BOUTIQUE_WEAR id=" + g.Id + " ok=" + ok);
            if (ok) WorldTour.Game.Audio.Snd.Play("cloth");
            if (ok && Boot.Store != null) Boot.Store.Save();
            ShowItem();
        }

        void Finish()
        {
            _justBought = null;
            StopTrying();
            _game.EndCard();
        }

        // ---------- the browser test ----------

        /// <summary>Test only: ?wt_goto=furniture|music|pets opens the page inside that shop (until the hub has their doors).</summary>
        IEnumerator TestGoto()
        {
            string go = QueryParam("wt_goto");
            string asked = go;
            go = Interior12.TestGoto(go);   // 12.2 (INT12): boutique12|furniture12|music12|pets12 choose the new-look interiors for this session
            bool twelve = asked != go;
            ShopInfo shop = go != null ? ShopRules.ById(go) : null;
            if (shop == null || (shop.Id == ShopRules.Boutique && !twelve) || !Application.CanStreamedLevelBeLoaded(Interior12.SceneOf(shop.Scene))) yield break;
            while (_game == null || !_game.IsFree) yield return null;
            Debug.Log("WT_WORLD_GOTO place=" + shop.Id + (twelve ? " scene=" + Interior12.SceneOf(shop.Scene) : ""));
            _game.GoThroughDoor(Interior12.SceneOf(shop.Scene), null);
        }

        /// <summary>Test only (SendMessage("WorldGame","TestShop", ..)): "&lt;id&gt;:in" goes into a shop, "out" leaves it, "rack:&lt;key&gt;" opens a rack.</summary>
        public void TestShop(string cmd)
        {
            if (!WorldGame.TestMode || _game == null || string.IsNullOrEmpty(cmd)) return;
            if (cmd.EndsWith(":in"))
            {
                ShopInfo shop = ShopRules.ById(cmd.Substring(0, cmd.Length - 3));
                if (shop != null && _game.IsFree && Application.CanStreamedLevelBeLoaded(Interior12.SceneOf(shop.Scene))) _game.GoThroughDoor(Interior12.SceneOf(shop.Scene), null);
            }
            else if (cmd == "out" && _shop != null && _game.IsFree) ShopDoors.Leave(_game);
            else if (cmd.StartsWith("rack:") && _shop != null && _game.IsFree)
            {
                int i = new List<ShopRack>(Racks).FindIndex(r => r.Key == cmd.Substring(5));
                if (i >= 0) OpenRack(i);
            }
        }

        static string QueryParam(string name)
        {
            string url = Application.absoluteURL ?? "";
            int q = url.IndexOf('?');
            if (q < 0) return null;
            foreach (string part in url.Substring(q + 1).Split('&'))
            {
                int eq = part.IndexOf('=');
                if (eq > 0 && string.Equals(part.Substring(0, eq), name, StringComparison.OrdinalIgnoreCase)) return Uri.UnescapeDataString(part.Substring(eq + 1));
            }
            return null;
        }
    }
}
