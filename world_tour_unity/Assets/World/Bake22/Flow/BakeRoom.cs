using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using WorldTour.Game;
using WorldTour.Game.Prefs;
using WorldTour.Game.Show;
using WorldTour.Game.Util;
using WorldTour.Core.Progress;
using WorldTour.World.Gameplay;

namespace WorldTour.World.Bake22
{
    /// <summary>
    /// BAKE22: the bakery room's brain. E at the bench: orders (a customer walks in and asks) or free bake; the camera goes to the bench, the steps run one after another through <see cref="BakeWire.MakeStep"/>,
    /// the pastry goes into the glass case, an order is handed over, stars and (for orders, 3 a day) coins are given. E at the case opens her notebook of French words; E at the door leaves.
    /// While at the bench the game is in its card mode (no walking, petting, map or camera turning) and <see cref="EndBench"/>, the one way out, gives everything back.
    /// Every word comes from bakery.json. Test hook through Bake22Host.RoomHook (only with ?wt_test). Log lines B22_*.
    /// </summary>
    public sealed class BakeRoom : MonoBehaviour
    {
        const float Near = 2.2f, DoorNear = 0.9f, CaseW = 0.34f, CaseD = 0.26f, WalkSpeed = 1.6f;
        /// <summary>The room's camera stands a little nearer than the street's (it showed the ground past the open front, and made the bakery small).</summary>
        public const float CameraCloser = 0.85f;
        /// <summary>How long the hand-over is looked at before the thank-you card.</summary>
        const float HandOverSeconds = 1.15f;

        enum S { Idle, Card, Customer, Bench, Case, Serving }
        S _s = S.Idle;
        BakeData _data; Bake22Set _set;
        WorldGame _game; WorldUi _ui; BakeBenchPlace _place;
        bool _bound, _opened;
        Vector3 _benchSpot, _caseSpot, _doorSpot, _counterSpot, _inSpot, _serveSpot;

        // the bake
        BakeRecipe _recipe; BakeCustomer _customer; int _size; bool _order;
        List<StepSpec> _specs; int _step; IBakeStep _runner; int _token;
        readonly List<StepResult> _results = new List<StepResult>();
        StepResult? _pendingResult;
        readonly BakePointerFeed _feed = new BakePointerFeed();
        bool _letGo, _dialogWas;
        string _look = "";

        // the bench view
        bool _atBench;
        Quaternion _camRot; float _camFov;
        Transform _camTo;
        readonly List<Renderer> _hidden = new List<Renderer>();
        GameObject _overlay;

        // the case and the customer
        readonly BakeCase<GameObject> _case = new BakeCase<GameObject>();
        GameObject _guest; Animator _guestAnim; Vector3 _guestTo; bool _guestGoing, _guestOut; float _guestHop; Action _guestThen;

        Transform _pending; Vector3 _pendingAt; Action _pendingAct;
        string _dayOverride;
        Func<Vector2, bool> _prevClick, _myClick;

        static SaveBlob Blob { get { return Boot.Store != null ? Boot.Store.Blob : null; } }
        string Today { get { return !string.IsNullOrEmpty(_dayOverride) ? _dayOverride : LocalClock.TodayIso(); } }
        BakeState State { get { return BakeSave.Read(Blob); } }
        void Put(BakeState st) { BakeSave.Write(Blob, st); if (Boot.Store != null) Boot.Store.Save(); }
        string Title { get { return _data.Name.Length > 0 ? BakeText.Show(_data.Name) : _data.Line("door.go"); } }
        static string N(int n) { return n.ToString(CultureInfo.InvariantCulture); }

        public string Line(string id) { return _data.Line(id); }

        public void Init(BakeData data, Bake22Set set)
        {
            _data = data ?? BakeData.Parse(""); _set = set;
            Bake22Host.RoomHook = Hook;
            var st = State;
            _pendingSeed = st.Window;
        }
        List<BakeMade> _pendingSeed;

        // the ring on the floor where she bakes (the game's own "walk here" marker), and the look at the hand-over
        GameObject _mark; float _markSize;
        float _serveWait; bool _serveCam; Vector3 _serveEye;

        static Transform Find(params string[] names)
        {
            foreach (string n in names) { var g = GameObject.Find(n); if (g != null) return g.transform; }
            return null;
        }

        static Vector3 Spot(Transform given, Vector3 fallback, string name)
        {
            Transform t = given != null ? given : Find(name);
            Vector3 p = t != null ? t.position : fallback; p.y = 0f; return p;
        }
        float _benchFov, _ovenFov, _caseFov;

        bool TryBind()
        {
            if (_bound) return true;
            if (_data == null || WorldGame.Instance == null || WorldGame.Instance.Player == null) return false;
            _ui = FindFirstObjectByType<WorldUi>();
            _place = FindFirstObjectByType<BakeBenchPlace>();
            if (_ui == null || _ui.Stack == null) return false;
            _game = WorldGame.Instance; _bound = true;
            BakeRoomSpots sp = BakeRoomSpots.Current != null ? BakeRoomSpots.Current : FindFirstObjectByType<BakeRoomSpots>();
            if (_place == null && sp != null) _place = sp.Place;
            if (_place == null) Debug.Log("B22_NO_PLACE the room scene has no BakeBenchPlace");
            Transform spawn = sp != null && sp.spawn != null ? sp.spawn : Find("PlayerSpawn");
            Vector3 from = spawn != null ? spawn.position : _game.Player.transform.position;
            _doorSpot = Spot(sp != null ? sp.doorSpot : null, from + new Vector3(0f, 0f, -1.1f), "DoorOut");
            _benchSpot = Spot(sp != null ? sp.benchSpot : null, from + new Vector3(0f, 0f, 2f), "BenchSpot");
            _caseSpot = Spot(sp != null ? sp.caseSpot : null, from + new Vector3(2f, 0f, 1f), "CaseSpot");
            _counterSpot = Spot(sp != null ? sp.customerSpot : null, _caseSpot + new Vector3(0f, 0f, -0.9f), "CounterSpot");
            _inSpot = Spot(null, _doorSpot + new Vector3(0.5f, 0f, 0f), "CustomerIn");
            _serveSpot = Spot(sp != null ? sp.serveSpot : null, _caseSpot, "ServeSpot");
            float reach = 3f;
            foreach (Vector3 v in new[] { _doorSpot, _benchSpot, _caseSpot }) reach = Mathf.Max(reach, Mathf.Max(Mathf.Abs(v.x), Mathf.Abs(v.z)) + 0.6f);
            _game.Player.bounds = sp != null && sp.bounds > 0f ? sp.bounds : Mathf.Min(reach, 8f);
            _benchFov = sp != null ? sp.benchFov : 0f; _ovenFov = sp != null ? sp.ovenFov : 0f; _caseFov = sp != null ? sp.caseFov : 0f;
            var f = _game.Follow; if (f != null) { f.fadeOccluders = false; f.offset *= CameraCloser; }
            if (_game.Player.marker != null)
            {
                _mark = Instantiate(_game.Player.marker.gameObject);
                _mark.name = "Bake22BenchMark";
                _mark.transform.position = new Vector3(_benchSpot.x, 0.03f, _benchSpot.z);
                _markSize = _game.Player.markerSize * 1.7f;
                _mark.SetActive(false);
            }
            _prevClick = WorldInput.ClickUsed;
            _myClick = p => OnClick(p) || (_prevClick != null && _prevClick(p));
            WorldInput.ClickUsed = _myClick;
            SeedCase();
            Debug.Log("B22_ROOM ready bench=" + V(_benchSpot) + " case=" + V(_caseSpot) + " door=" + V(_doorSpot) + " place=" + (_place != null ? 1 : 0) + " meshes=" + (BakeWire.Meshes != null ? 1 : 0) + " steps=" + (BakeWire.MakeStep != null ? 1 : 0));
            return true;
        }
        static string V(Vector3 v) { return v.x.ToString("F2", CultureInfo.InvariantCulture) + ":" + v.z.ToString("F2", CultureInfo.InvariantCulture); }

        void OnDisable() { EndServe(); EndBench(); }

        void OnDestroy()
        {
            if (Bake22Host.RoomHook == (Func<string, bool>)Hook) Bake22Host.RoomHook = null;
            if (_myClick != null && WorldInput.ClickUsed == _myClick) WorldInput.ClickUsed = _prevClick;
            if (_ui != null) _ui.SetPin("b22_e", "", Vector2.zero, false);
            if (_mark != null) Destroy(_mark);
        }

        void OnApplicationFocus(bool focused) { if (!focused) _letGo = true; }

        // ---------------------------------------------------------------- cards

        struct Btn { public string Label; public Action Act; public bool Ghost; public Btn(string l, Action a, bool g = false) { Label = l; Act = a; Ghost = g; } }

        /// <summary>A card. When its button opens no other card and starts nothing, she is free again.</summary>
        void Card(string who, string line, string sub, List<Btn> bs, bool low = false)
        {
            _game.BeginCard();
            var l = new List<DialogButton>();
            foreach (Btn b in bs)
            {
                Btn cap = b;
                l.Add(new DialogButton { Label = cap.Label, Ghost = cap.Ghost, OnClick = () => { _opened = false; if (cap.Act != null) cap.Act(); if (!_opened) Free(); } });
            }
            _opened = true;
            _ui.CardLow = low;
            _ui.OpenDialog(who, line, sub, l, null, false, bs.Count >= 3 ? 780f : 0f, bs.Count >= 4 ? 2 : 0, true);
            if (WorldGame.TestMode) Debug.Log("WT_WORLD_BUTTONS " + _ui.ButtonCentres());
        }

        /// <summary>Back to walking about.</summary>
        void Free()
        {
            EndServe();
            EndBench();
            if (_s != S.Idle) { _s = S.Idle; if (_guest != null && !_guestOut) GuestLeaves(); }
            _game.EndCard();
        }

        void StartCard()
        {
            _s = S.Card;
            var st = State;
            Card(Title, _data.Line("start.title"), _data.Line("start.orders") + "\n" + _data.Line("start.free"), new List<Btn>
            {
                new Btn(_data.Line("btn.orders"), Orders), new Btn(_data.Line("btn.free"), FreeChoice),
                new Btn(_data.Line("btn.words"), () => Notebook(0)),
                new Btn(_data.Line(st.Timer ? "btn.timer_on" : "btn.timer_off"), () => { var s = State; s.Timer = !s.Timer; Put(s); StartCard(); }, true),
                new Btn(_data.Line("btn.close"), null, true)
            });
            Debug.Log("B22_CHOOSE stars=" + st.Stars + " timer=" + (st.Timer ? 1 : 0));
        }

        void FreeChoice()
        {
            _s = S.Card;
            var st = State;
            var bs = new List<Btn>();
            var sub = new List<string>();
            foreach (BakeRecipe r in BakeOrder.ByStars(BakeRules.OpenRecipes(_data, st.Stars)))   // POL33
            {
                BakeRecipe cap = r;
                bs.Add(new Btn(BakeText.Show(r.Button.Length > 0 ? r.Button : r.French), () => StartBake(cap, cap.Serves, false)));
                sub.Add(BakeText.Show(r.French) + " = " + BakeText.Show(r.English));
            }
            foreach (BakeRecipe r in BakeOrder.ByStars(_data.Recipes))
                if (BakeRules.Offered(r) && !BakeRules.Open(r, st.Stars)) sub.Add(BakeText.Show(r.French) + ": " + _data.Line("locked.stars", "n", N(BakeRules.StarsNeeded(r.Id))));
            bs.Add(new Btn(_data.Line("btn.close"), null, true));
            _ui.CardRoomy = true;   // POL33: this card only
            Card(Title, _data.Line("start.title"), string.Join("\n", sub), bs);
        }

        void Orders()
        {
            var st = State;
            var open = BakeRules.OpenRecipes(_data, st.Stars);
            if (open.Count == 0) { Free(); return; }
            _recipe = open[st.Bakes % open.Count];
            _size = BakeRules.OrderSize(_recipe, BakeRules.LevelOf(Blob, BakeRules.SkillFor(_recipe)), st.Bakes / open.Count);
            _customer = _data.Customers.Count > 0 ? _data.Customers[st.Bakes % _data.Customers.Count] : null;
            _order = true;
            _customer = BakeLater.Customer(_data, _recipe, _customer);   // BAKES31: dog biscuits are for dogs only
            _s = S.Customer;
            _opened = true;   // she waits, in card mode, while the customer walks in
            Debug.Log("B22_ORDER recipe=" + _recipe.Id + " size=" + _size + " customer=" + (_customer != null ? _customer.Id : "none"));
            GuestArrives(st.Bakes, OrderCard);
        }

        void OrderCard()
        {
            if (_s != S.Customer) return;
            string what = _data.Line("order.want", "n", N(_size)).Replace("{thing}", _recipe.French);
            Card(Title, _customer != null ? BakeText.Show(_customer.Line) : what, _customer != null ? what + "\n" + BakeText.Show(_recipe.English) : BakeText.Show(_recipe.English),
                new List<Btn> { new Btn(_data.Line("btn.start"), () => StartBake(_recipe, _size, true)), new Btn(_data.Line("btn.close"), null, true) }, true);
        }

        const int PageWords = 4;
        void Notebook(int page)
        {
            _s = S.Card;
            var st = State;
            var rows = new List<string>();
            var known = new List<BakeWord>();
            foreach (string id in st.Words) { BakeWord w = _data.WordById(id); if (w != null) known.Add(w); }
            for (int i = page * PageWords; i < known.Count && i < (page + 1) * PageWords; i++)
                rows.Add(BakeText.Show(known[i].French) + " = " + BakeText.Show(known[i].English) + "\n" + _data.Line("note.say", "say", known[i].Say));
            var bs = new List<Btn>();
            if (known.Count > PageWords) bs.Add(new Btn(_data.Line("btn.next"), () => Notebook((page + 1) * PageWords < known.Count ? page + 1 : 0)));
            bs.Add(new Btn(_data.Line("btn.close"), null, true));
            Card(_data.Line("note.title"), known.Count == 0 ? _data.Line("note.empty") : "", string.Join("\n", rows), bs);
            Debug.Log("B22_NOTEBOOK words=" + known.Count + " page=" + page);
        }

        // ---------------------------------------------------------------- the bench

        void StartBake(BakeRecipe r, int size, bool order)
        {
            var st = State;
            _recipe = r; _size = size; _order = order;
            if (!order) _customer = null;
            _specs = BakeRules.Steps(r, size, BakeRules.LevelOf(Blob, BakeRules.SkillFor(r)), st.Timer);
            if (_specs.Count == 0 || _place == null) { Debug.Log("B22_NO_BENCH steps=" + _specs.Count + " place=" + (_place != null ? 1 : 0)); return; }
            _opened = true;   // the card's button: she stays in card mode
            _s = S.Bench; _step = 0; _results.Clear(); _look = ""; _pendingResult = null;
            EnterBench();
            Debug.Log("B22_BAKE_START recipe=" + r.Id + " size=" + size + " order=" + (order ? 1 : 0) + " steps=" + _specs.Count);
            StartStep();
        }

        void EnterBench()
        {
            _game.BeginCard();
            _ui.CloseDialog();
            _ui.SetPin("b22_e", "", Vector2.zero, false);
            _pending = null; _feed.Reset(); _feed.LetGo();   // the finger that pressed Start is not a press on the bench
            _camTo = null;
            if (_atBench) return;
            _atBench = true;
            Camera cam = _game.Cam;
            if (cam != null) { _camRot = cam.transform.rotation; _camFov = cam.fieldOfView; _place.cam = cam; }
            if (_game.Follow != null) _game.Follow.frozen = true;
            _game.Player.Place(_benchSpot);
            if (_place.bench != null) _game.Player.Face(_place.bench.position);
            _hidden.Clear();
            Hide(_game.Player.gameObject);
            if (_game.Dog != null) Hide(_game.Dog.gameObject);
        }

        void Hide(GameObject g) { foreach (Renderer r in g.GetComponentsInChildren<Renderer>(true)) if (!r.forceRenderingOff) { r.forceRenderingOff = true; _hidden.Add(r); } }

        /// <summary>The one way back from the bench: the step is stopped, her camera, her figure and her dog are given back. Safe to call at any time, any number of times.</summary>
        void EndBench()
        {
            StopStep();
            if (!_atBench) return;
            _atBench = false; _camTo = null;
            if (_overlay != null) { Destroy(_overlay); _overlay = null; }
            foreach (Renderer r in _hidden) if (r != null) r.forceRenderingOff = false;
            _hidden.Clear();
            if (_game != null)
            {
                Camera cam = _game.Cam;
                if (cam != null) { cam.transform.rotation = _camRot; cam.fieldOfView = _camFov; }
                var f = _game.Follow;
                if (f != null) { f.frozen = false; f.transform.position = f.FollowPosition; f.ResetVelocity(); }
            }
            Debug.Log("B22_BENCH_OFF");
        }

        void StopStep()
        {
            _token++; _pendingResult = null;
            var r = _runner; _runner = null;
            if (r != null) try { r.Cancel(); } catch (Exception e) { Debug.LogException(e); }
        }

        void StartStep()
        {
            StopStep();
            StepSpec spec = _specs[_step];
            int token = _token;
            Overlay(true);
            _camTo = null;
            try
            {
                _runner = BakeWire.MakeStep != null ? Bench.LaterSteps.Make(spec) ?? BakeWire.MakeStep(spec.Kind) : null;   // BAKES31
                if (_runner != null) { _runner.Begin(_place, spec, Line, r => { if (token == _token) _pendingResult = r; }); Overlay(false); }
            }
            catch (Exception e) { Debug.LogException(e); StopStep(); Overlay(true); }
            if (_runner == null && _place != null) _camTo = spec.Kind == StepKind.Bake ? _place.ovenView : _place.benchView;   // the bench moves the camera itself; with no hand step the room does
            _feed.LetGo();
            Debug.Log("B22_STEP i=" + _step + " kind=" + spec.Kind + " ing=" + spec.Ingredient + " target=" + spec.TargetNum + "/" + spec.TargetDen + " tool=" + spec.ToolNum + "/" + spec.ToolDen + " count=" + spec.Count + " bench=" + (_runner != null ? 1 : 0));
        }

        void Done(StepResult r)
        {
            _results.Add(r);
            if (!string.IsNullOrEmpty(r.Look)) _look = BakeLook.Merge(_look, r.Look);
            Debug.Log("B22_STEP_DONE i=" + _step + " q=" + r.Quality + " hinted=" + (r.Hinted ? 1 : 0));
            _step++;
            if (_step < _specs.Count) StartStep();
            else FinishBake();
        }

        /// <summary>The room's own two buttons at the bench, down the left under the coins: leave and hint; and, only when no hand step could be started, done in the middle so that she is never stuck.</summary>
        void Overlay(bool plain)
        {
            if (_overlay != null) Destroy(_overlay);
            _overlay = new GameObject("Bake22Ui", typeof(RectTransform));
            _overlay.layer = 5;
            var canvas = _overlay.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 45;
            _overlay.AddComponent<GraphicRaycaster>();
            canvas.scaleFactor = Mathf.Max(0.1f, Mathf.Min(Screen.width / 1194f, Screen.height / 834f));
            var root = (RectTransform)_overlay.transform;
            Button(root, "Leave", _data.Line("btn.leave"), new Vector2(0f, 1f), new Vector2(100f, -150f), AskLeave);
            Button(root, "Hint", _data.Line("btn.hint"), new Vector2(0f, 1f), new Vector2(100f, -245f), () => { if (_runner != null) try { _runner.Hint(); } catch (Exception e) { Debug.LogException(e); } });
            if (plain && _runner == null) Button(root, "Done", _data.Line("btn.done"), new Vector2(0.5f, 0f), new Vector2(0f, 90f), () => _pendingResult = new StepResult { Quality = 1, FirstTry = true });
        }

        void Button(RectTransform root, string name, string text, Vector2 anchor, Vector2 offset, Action act)
        {
            RectTransform box = ShowUi.Rect(name, root);
            ShowUi.Place(box, anchor, new Vector2(170f, 80f), offset);
            var b = ShowUi.Button(_ui.Assets != null ? _ui.Assets.buttonPrefab : null, box, name, text, name != "Done", act);
            ShowUi.Stretch(b.Rect);
        }

        void AskLeave()
        {
            if (_s != S.Bench || _ui.DialogOpen) return;
            Debug.Log("B22_LEAVE_ASK step=" + _step);
            _letGo = true;
            Card(Title, _data.Line("leave.ask"), "", new List<Btn>
            {
                new Btn(_data.Line("btn.leave"), () => { Debug.Log("B22_LEAVE_MIDBAKE yes step=" + _step); Free(); }, true),
                new Btn(_data.Line("btn.stay"), () => { Debug.Log("B22_LEAVE_MIDBAKE no"); _opened = true; _ui.CloseDialog(); })
            });
            _ui.FocusButton(1);   // staying is the strong button, and the one Enter presses
        }

        BakePointer ReadPointer()
        {
            bool held = false, began = false; Vector2 at = Vector2.zero;
            var ts = Touchscreen.current;
            if (ts != null && (ts.primaryTouch.press.isPressed || ts.primaryTouch.press.wasPressedThisFrame || ts.primaryTouch.press.wasReleasedThisFrame))
            {
                held = ts.primaryTouch.press.isPressed; began = ts.primaryTouch.press.wasPressedThisFrame; at = ts.primaryTouch.position.ReadValue();
            }
            else if (Mouse.current != null)
            {
                var m = Mouse.current;
                held = m.leftButton.isPressed; began = m.leftButton.wasPressedThisFrame; at = m.position.ReadValue();
            }
            return _feed.Step(held, began, at, began && OnControl(at));
        }

        static readonly List<RaycastResult> s_Hits = new List<RaycastResult>();
        static bool OnControl(Vector2 screen)
        {
            var es = EventSystem.current;
            if (es == null) return false;
            s_Hits.Clear();
            es.RaycastAll(new PointerEventData(es) { position = screen }, s_Hits);
            foreach (RaycastResult h in s_Hits)
                if (ExecuteEvents.GetEventHandler<IPointerClickHandler>(h.gameObject) != null || ExecuteEvents.GetEventHandler<IPointerDownHandler>(h.gameObject) != null) return true;
            return false;
        }

        // ---------------------------------------------------------------- the case, the stars, the customer

        BakeWord WordFor(BakeRecipe r) { foreach (BakeWord w in _data.Words) if (string.Equals(w.French, r.French, StringComparison.OrdinalIgnoreCase)) return w; return null; }

        void FinishBake()
        {
            StopStep();
            if (_overlay != null) { Destroy(_overlay); _overlay = null; }
            _s = S.Case;
            int stars = BakeRules.StarsFor(_results);
            var st = State;
            int before = st.Stars;
            bool pays = BakeRules.PaysToday(st, Today);
            int paid = BakeRules.Finish(Blob, st, Today, stars, _order);
            string look = _specs.Exists(s => s.Kind == StepKind.Bake) ? BakeLook.Golden(_look) : BakeLook.Clip(_look);
            BakeSave.AddMade(st, _recipe.Id, look);
            bool newWord = false;
            BakeWord own = WordFor(_recipe);
            if (own != null) newWord |= BakeSave.Learn(st, own.Id);
            if (_order && _customer != null) foreach (string id in _data.WordsIn(_customer.Line + " " + _customer.Thanks)) newWord |= BakeSave.Learn(st, id);
            var opened = BakeRules.Unlocks(_data, before, st.Stars);
            foreach (BakeRecipe r in opened) if (!st.Unlocked.Contains(r.Id)) st.Unlocked.Add(r.Id);
            Put(st);
            int pieces = BakeRules.Pieces(_specs);
            bool full = PutInCase(_recipe.Id, look, pieces);
            _camTo = _place.caseView;
            Debug.Log("B22_BAKE_DONE recipe=" + _recipe.Id + " order=" + (_order ? 1 : 0) + " stars=" + stars + " paid=" + paid + " total=" + st.Stars + " dayBakes=" + st.DayBakes + " dayCoins=" + st.DayCoins + " words=" + st.Words.Count + " coins=" + (Blob != null ? Blob.Fans.Coins : 0) + " pieces=" + pieces + " case=" + _case.Items.Count + " look=" + look);
            var sub = new List<string> { _data.Line("stars." + N(stars)) };
            sub.Add(!_order ? _data.Line("coins.free") : pays ? _data.Line("coins.got", "n", N(paid)) : _data.Line("coins.cap"));
            if (opened.Count > 0) sub.Add(_data.Line("unlock.new") + " " + BakeText.Show(opened[0].French));
            if (newWord) sub.Add(_data.Line("note.new"));
            if (_recipe.Note.Length > 0) sub.Add(_data.Line(_recipe.Note));
            sub.Add(_data.Line("window.new"));
            if (_order && _guest != null) sub.Add(_data.Line("serve.ask"));
            var bs = new List<Btn>();
            if (_order && _guest != null) bs.Add(new Btn(_data.Line("btn.serve"), Serve));
            else
            {
                BakeRecipe again = _recipe;
                bs.Add(new Btn(_data.Line("btn.again"), () => StartBake(again, again.Serves, false)));
                bs.Add(new Btn(_data.Line("btn.close"), null, true));
            }
            CardKeys.StayOnEscape();
            _ui.Cheer(true);
            Card(BakeText.Show(_recipe.French), _data.Line(full ? "case.full" : "case.new"), string.Join("\n", sub), bs, true);
        }

        /// <summary>Puts <paramref name="count"/> of a pastry in the case (the 12 places, filled from the first); true when an older one had to make room.</summary>
        bool PutInCase(string recipe, string look, int count)
        {
            if (_place == null || _place.caseSlots == null || _place.caseSlots.Length == 0 || BakeWire.Meshes == null) return false;
            bool full = false;
            for (int k = 0; k < count; k++)
            {
                var holder = new GameObject("Made").transform;
                holder.SetParent(_place.caseSlots[0], false);   // a case place as parent: the meshes make the small kind
                if (BakeWire.Meshes.Pastry(recipe, look, 1f, holder) == null) { Destroy(holder.gameObject); break; }
                GameObject left;
                if (_case.Add(holder.gameObject, _place.caseSlots.Length, out left)) { full = true; if (left != null) Destroy(left); }
            }
            LayCase();
            return full;
        }

        void LayCase()
        {
            for (int i = 0; i < _case.Items.Count; i++)
            {
                Transform slot = _place.caseSlots[i], made = _case.Items[i].transform;
                if (slot == null) continue;
                made.SetParent(slot, false);
                made.localPosition = Vector3.zero; made.localRotation = Quaternion.identity; made.localScale = Vector3.one;
                BakeWindow.Fit(made, slot.position, CaseW, CaseD);
            }
        }

        void SeedCase()
        {
            if (_pendingSeed == null) return;
            for (int i = _pendingSeed.Count - 1; i >= 0; i--) PutInCase(_pendingSeed[i].Recipe, _pendingSeed[i].Look, 1);
            _pendingSeed = null;
        }

        void Serve()
        {
            _opened = true;
            _s = S.Serving;
            Bench.BenchSound.Serve();
            EndBench();
            _game.BeginCard();
            _game.Player.Place(_serveSpot);
            if (_guest != null) _game.Player.Face(_guest.transform.position);
            var follow = _game.Follow; if (follow != null) { follow.transform.position = follow.FollowPosition; follow.ResetVelocity(); }
            Vector3 shown = _serveSpot + Vector3.up;
            // the order leaves the case (its pieces are the newest, so no gap stays); the customer carries one of them
            var taken = _case.Take(BakeRules.Pieces(_specs));
            for (int i = 0; i < taken.Count; i++)
            {
                if (i == 0 && _guest != null)
                {
                    shown = _guest.transform.position + _guest.transform.forward * 0.36f + Vector3.up * 1.05f;
                    if (BakeHandOver.On) shown = BakeHandOver.Give(_guest.transform, taken[i], _recipe.Id, _serveSpot, _game.Cam);   // POL31: in her customer's hands, real size
                    else OnPlate(taken[i], shown, _recipe.Id);
                }
                else Destroy(taken[i]);
            }
            _guestHop = GameSettings.ReducedMotion ? 0f : 1.2f;
            Debug.Log("B22_SERVE customer=" + (_customer != null ? _customer.Id : "none"));
            // a moment to see it: the camera comes near, then the thank-you
            _serveWait = HandOverSeconds;
            if (follow != null && _game.Cam != null)
            {
                Vector3 aim = Vector3.Lerp(shown, _serveSpot + Vector3.up * 1.2f, 0.35f); aim.y = shown.y - 0.28f;
                _serveEye = aim - _game.Cam.transform.forward * 3.1f;
                if (BakeHandOver.On && _guest != null) _serveEye = BakeHandOver.Eye(shown, _serveSpot, _game.Cam.transform.forward);   // POL31: nearer
                _serveCam = true; follow.frozen = true;
            }
        }

        /// <summary>The first of the order on a china plate in the customer's hands, tipped toward the camera.</summary>
        void OnPlate(GameObject pastry, Vector3 at, string recipe)
        {
            var tray = new GameObject("Bake22Plate").transform;
            tray.SetParent(_guest.transform, true);
            tray.position = at;
            Mesh plate = BakeWire.Meshes != null ? BakeWire.Meshes.Tool("plate") : null;
            if (plate != null)
            {
                var g = new GameObject("Plate"); g.transform.SetParent(tray, false);
                g.AddComponent<MeshFilter>().sharedMesh = plate;
                var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = BakeFoodMeshes.Food; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                g.transform.position = at - Vector3.up * 0.035f;
            }
            pastry.transform.SetParent(tray, true);
            BakeWindow.Fit(pastry.transform, at, 0.52f, 0.42f);
            bool loaf = recipe == "baguette" || recipe == "eclair";
            if (loaf) { pastry.transform.localScale = Vector3.Scale(pastry.transform.localScale, new Vector3(1f, 1.8f, 1.6f)); pastry.transform.RotateAround(at, Vector3.up, -18f); }
            Camera cam = _game.Cam;
            if (cam != null) tray.RotateAround(at, cam.transform.right, -26f);
        }

        void TickServe(float dt)
        {
            if (_serveCam && _game.Cam != null)
            {
                Transform c = _game.Cam.transform;
                c.position = Vector3.Lerp(c.position, _serveEye, GameSettings.ReducedMotion ? 1f : 1f - Mathf.Exp(-7f * dt));
            }
            if (_serveWait <= 0f) return;
            _serveWait -= dt;
            if (_serveWait > 0f) return;
            Card(Title, _customer != null ? BakeText.Show(_customer.Thanks) : "", "", new List<Btn> { new Btn(_data.Line("btn.close"), null) }, true);
            _ui.CheerSides = true; _ui.Cheer(true);   // the game's own little sparkle (none with reduced motion); POL33: beside the card, off the pastry
        }

        /// <summary>The camera goes back to following her.</summary>
        void EndServe()
        {
            _serveWait = 0f;
            if (!_serveCam) return;
            _serveCam = false;
            var f = _game != null ? _game.Follow : null;
            if (f != null) { f.frozen = false; f.transform.position = f.FollowPosition; f.ResetVelocity(); }
        }

        void GuestArrives(int pick, Action then)
        {
            GuestGone();
            var people = _set != null ? _set.people : null;
            if (people != null && people.Length > 0 && people[pick % people.Length] != null)
            {
                _guest = new GameObject("Bake22Customer");
                _guest.SetActive(false);
                _guest.transform.position = _inSpot;
                var body = Instantiate(people[pick % people.Length], _guest.transform);
                body.transform.localPosition = Vector3.zero; body.transform.localRotation = Quaternion.identity;
                _guest.SetActive(true);
                Bench.BenchSound.Arrive();
                _guestAnim = _guest.GetComponentInChildren<Animator>();
                _guestOut = false;
                _guestTo = _counterSpot; _guestGoing = true; _guestThen = then;
            }
            else { Debug.Log("B22_NO_PEOPLE"); then(); }
        }

        void GuestLeaves() { if (_guest == null) return; _guestOut = true; _guestTo = _inSpot; _guestGoing = true; _guestThen = GuestGone; _guestHop = 0f; }

        void GuestGone() { if (_guest != null) Destroy(_guest); _guest = null; _guestAnim = null; _guestGoing = false; _guestThen = null; }

        void TickGuest(float dt)
        {
            if (_guest == null) return;
            Vector3 p = _guest.transform.position;
            if (_guestGoing)
            {
                Vector3 to = _guestTo - p; to.y = 0f;
                if (to.magnitude < 0.05f)
                {
                    _guestGoing = false;
                    Walk(false);
                    Vector3 face = _serveSpot - p; face.y = 0f;
                    if (face.sqrMagnitude > 0.01f) _guest.transform.rotation = Quaternion.LookRotation(face);
                    var then = _guestThen; _guestThen = null; if (then != null) then();
                }
                else
                {
                    Walk(true);
                    _guest.transform.rotation = Quaternion.Slerp(_guest.transform.rotation, Quaternion.LookRotation(to.normalized), 1f - Mathf.Exp(-9f * dt));
                    _guest.transform.position = Vector3.MoveTowards(p, _guestTo, WalkSpeed * dt);
                }
            }
            else if (_guestHop > 0f)
            {
                _guestHop = Mathf.Max(0f, _guestHop - dt);
                _guest.transform.position = new Vector3(p.x, Mathf.Abs(Mathf.Sin(_guestHop * 8f)) * 0.12f, p.z);
            }
        }

        void Walk(bool on)
        {
            if (_guestAnim == null) _guestAnim = _guest.GetComponentInChildren<Animator>();
            if (_guestAnim != null && _guestAnim.isActiveAndEnabled) AnimSafe.Float(_guestAnim, "Speed", on ? 2f : 0f);
        }

        // ---------------------------------------------------------------- every frame

        bool OnClick(Vector2 screen)
        {
            if (!_bound || _s != S.Idle || !_game.IsFree || _game.Cam == null) return false;
            foreach (var t in Targets())
            {
                Vector3 a = _game.Cam.WorldToScreenPoint(t.At + Vector3.up * 0.9f);
                bool hit = a.z > 0f && Vector2.Distance(screen, a) <= Screen.height * 0.09f;
                if (!hit && t.Marked) { Vector3 tag = _game.Cam.WorldToScreenPoint(BenchTag); hit = tag.z > 0f && Vector2.Distance(screen, tag) <= Screen.height * 0.09f; }
                if (!hit) continue;
                if (Flat(_game.Player.transform.position, t.At) <= t.Reach - 0.3f) { t.Act(); return true; }
                _pending = transform; _pendingAt = t.At; _pendingAct = t.Act; _pendingReach = t.Reach; _game.Player.WalkTo(t.At);
                return true;
            }
            return false;
        }

        struct Target { public Vector3 At; public string Verb; public Action Act; public float Reach; public bool Marked; }
        float _pendingReach;
        /// <summary>Where the bench's own tag hangs while she is away from everything.</summary>
        Vector3 BenchTag { get { return (_place != null && _place.bench != null ? _place.bench.position : _benchSpot + Vector3.up) + Vector3.up * 0.55f; } }

        Target[] _targets;
        Target[] Targets()
        {
            return _targets ?? (_targets = new[]
            {
                new Target { At = _benchSpot, Verb = _data.Line("btn.start"), Act = StartCard, Reach = Near, Marked = true },
                new Target { At = _caseSpot, Verb = _data.Line("btn.words"), Act = () => Notebook(0), Reach = Near },
                new Target { At = _doorSpot, Verb = _data.Line("door.out"), Act = Leave, Reach = DoorNear }
            });
        }

        void Leave() { _ui.SetPin("b22_e", "", Vector2.zero, false); EndBench(); GuestGone(); Debug.Log("B22_LEAVE"); _game.LeaveInterior(); }

        void Update()
        {
            if (!TryBind() || _game.Player == null) return;
            float dt = Mathf.Min(Time.deltaTime, 0.1f);
            TickGuest(dt);
            if (_s == S.Serving) TickServe(dt);
            if (_mark != null)
            {
                bool shown = _s == S.Idle && !_atBench;
                if (_mark.activeSelf != shown) _mark.SetActive(shown);
                if (shown)
                {
                    float m = _markSize * (GameSettings.ReducedMotion ? 1f : 1f + 0.1f * Mathf.Sin(Time.time * 3f));
                    _mark.transform.localScale = new Vector3(m, 0.02f, m);
                }
            }
            bool dialog = _ui.DialogOpen;
            var k = Keyboard.current;
            if (_atBench && _camTo != null && _game.Cam != null)
            {
                Transform c = _game.Cam.transform; float e = GameSettings.ReducedMotion ? 1f : 1f - Mathf.Exp(-6f * dt);
                c.SetPositionAndRotation(Vector3.Lerp(c.position, _camTo.position, e), Quaternion.Slerp(c.rotation, _camTo.rotation, e));
            }
            if (_atBench && _game.Cam != null)
            {
                float fov = _s == S.Case ? _caseFov : _runner != null && _step < _specs.Count && _specs[_step].Kind == StepKind.Bake ? _ovenFov : _benchFov;
                if (fov > 10f) _game.Cam.fieldOfView = Mathf.Lerp(_game.Cam.fieldOfView, fov, GameSettings.ReducedMotion ? 1f : 1f - Mathf.Exp(-6f * dt));
            }
            // the game's "turn your iPad" picture is up: the bench hears nothing and nothing on it moves, the oven included (the step is not ticked)
            bool turned = TouchControls.Instance != null && TouchControls.Instance.Portrait;
            if (turned != _turned)
            {
                _turned = turned;
                if (turned && _runner is Bench.BenchStep held) held.Abort();
                if (_s == S.Bench) Debug.Log("B22_TURNED " + (turned ? 1 : 0) + " step=" + _step);
            }
            if (_s == S.Bench)
            {
                if (_overlay != null && _overlay.activeSelf == dialog) _overlay.SetActive(!dialog);
                Bench.BenchRig.Cover(dialog);
                if (turned) _feed.LetGo();
                else if (_letGo || dialog)
                {
                    if (_letGo && _runner != null) Tick(0f, _feed.LetGo());
                    else _feed.LetGo();
                    _letGo = false;
                }
                else if (_pendingResult.HasValue) { var r = _pendingResult.Value; _pendingResult = null; Done(r); }
                else if (!_dialogWas && k != null && k.escapeKey.wasPressedThisFrame) AskLeave();
                else if (_runner != null) Tick(dt, ReadPointer());
            }
            _letGo = false;
            _dialogWas = dialog;

            if (_s != S.Idle || !_game.IsFree || _game.Cam == null) { _ui.SetPin("b22_e", "", Vector2.zero, false); return; }
            Vector3 p = _game.Player.transform.position;
            if (_pending != null)
            {
                float dp = Flat(p, _pendingAt);
                if (dp <= _pendingReach - 0.6f || !_game.Player.HasTarget) { _pending = null; if (dp <= _pendingReach) { _pendingAct(); return; } }
            }
            float bd = float.MaxValue; var best = default(Target);
            foreach (var t in Targets()) { float d = Flat(p, t.At); if (d <= t.Reach && d < bd) { bd = d; best = t; } }
            if (bd == float.MaxValue)
            {
                // nothing in reach: the bench says where to go
                Vector3 tag = _game.Cam.WorldToScreenPoint(BenchTag);
                _ui.SetPin("b22_e", Targets()[0].Verb, tag, tag.z > 0f);
                return;
            }
            Vector3 sp = _game.Cam.WorldToScreenPoint(best.At + Vector3.up * 1.8f);
            WorldInput.OfferE("b22", bd, best.Verb, new Vector2(sp.x, sp.y), false);
            _ui.SetPin("b22_e", WorldInput.EText("b22", best.Verb), sp, sp.z > 0f);
            if (k != null && k.eKey.wasPressedThisFrame && WorldInput.EWins("b22")) { _pending = null; _ui.SetPin("b22_e", "", Vector2.zero, false); best.Act(); }
        }

        bool _turned;

        void Tick(float dt, BakePointer pointer)
        {
            try { _runner.Tick(dt, pointer); }
            catch (Exception e)
            {
                Debug.LogException(e); StopStep(); Overlay(true);   // the Done button, so she is never stuck
            }
        }

        static float Flat(Vector3 a, Vector3 b) { a.y = 0f; b.y = 0f; return Vector3.Distance(a, b); }

        // ---------------------------------------------------------------- test hook (only with ?wt_test)

        /// <summary>"x,z,h": a point of the bench (metres, h above its top) as page pixels of the last drawn frame.</summary>
        void LogPoint(string s)
        {
            var f = s.Split(',');
            if (_place == null || _place.bench == null || f.Length != 3) return;
            var c = CultureInfo.InvariantCulture;
            LogScreen(_place.bench.position + _place.bench.rotation * new Vector3(float.Parse(f[0], c), float.Parse(f[2], c), float.Parse(f[1], c)));
        }

        void LogScreen(Vector3 world)
        {
            if (_game.Cam == null) return;
            Vector3 sp = _game.Cam.WorldToScreenPoint(world);
            Debug.Log("B22_PROJ " + sp.x.ToString("F1", CultureInfo.InvariantCulture) + " " + (Screen.height - sp.y).ToString("F1", CultureInfo.InvariantCulture) + " " + Screen.width + " " + Screen.height);
        }

        bool Hook(string cmd)
        {
            if (!WorldGame.TestMode || !_bound) return false;
            if (cmd == "state") { Debug.Log("B22_STATE s=" + _s + " step=" + _step + " atBench=" + (_atBench ? 1 : 0) + " frozen=" + (_game.Follow != null && _game.Follow.frozen ? 1 : 0) + " free=" + (_game.IsFree ? 1 : 0) + " dialog=" + (_ui.DialogOpen ? 1 : 0) + " hidden=" + _hidden.Count + " guest=" + (_guest != null ? 1 : 0) + " case=" + _case.Items.Count + " turned=" + (_turned ? 1 : 0)); return true; }
            if (cmd == "skip") { if (_s == S.Bench) _pendingResult = new StepResult { Quality = 3, FirstTry = true }; return true; }
            if (cmd.StartsWith("proj:")) { LogPoint(cmd.Substring(5)); return true; }
            if (cmd == "oven") { if (_place != null && _place.ovenDoor != null) LogScreen(_place.ovenDoor.position + Vector3.up * 0.33f); return true; }
            if (cmd == "probe") { Debug.Log("B22_PROBE step=" + _step + " " + (_runner is Bench.BenchStep b ? b.Probe() : "none")); return true; }
            if (cmd.StartsWith("day:")) { _dayOverride = cmd.Substring(4); return true; }
            if (cmd == "spots") { Debug.Log("B22_SPOTS bench=" + V(_benchSpot) + " case=" + V(_caseSpot) + " door=" + V(_doorSpot)); return true; }
            if (cmd == "save") { var st = State; Debug.Log("B22_SAVE stars=" + st.Stars + " bakes=" + st.Bakes + " day=" + st.Day + " dayBakes=" + st.DayBakes + " dayCoins=" + st.DayCoins + " words=" + st.Words.Count + " window=" + st.Window.Count + " coins=" + (Blob != null ? Blob.Fans.Coins : 0)); return true; }
            return false;
        }
    }
}
