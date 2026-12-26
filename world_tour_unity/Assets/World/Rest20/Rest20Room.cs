using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;
using WorldTour.Core.Meta;
using WorldTour.Core.Progress;
using WorldTour.Game;
using WorldTour.Game.Ui;
using WorldTour.Game.Util;
using WorldTour.World.Gameplay;

namespace WorldTour.World.Rest20
{
    /// <summary>
    /// REST20B: the cafe room's brain (the grey-box loop). A shift is 6 customers, one after the other: a guest walks in and sits (an order bubble shows), E at the table takes the order; E at the cook spot opens the recipe card (the card is for 2;
    /// the amount for the table is computed in code from the card and the table size, four measurable choices, one tap, hint = half the coins); E at the table serves; E at the till settles the bill with a question from the file. Two extra questions
    /// per shift (a measuring one and an oven clock one). Coins are added at the END of the shift through the purse the game already has, with the 3-shifts-a-day cap (Rest20Rules.Finish). Calm mode: no timer on screen.
    /// TEXT1: the real text (the advisor accepted CONTENT_20 in the 110 answer). Words written here are lowercase and shown in sentence case (Ui12); the file's text is shown as written. Leaving by the door mid-shift asks first
    /// ("coins are paid at the end of the shift. leave anyway?", the advisor's 113 answer). Log lines R20_*; test hook through Rest20Host.RoomHook (only with ?wt_test).
    /// </summary>
    public sealed class Rest20Room : MonoBehaviour
    {
        public TextAsset restaurantJson;
        public Material patronMat;
        public Transform doorSpot, cookSpot, tillSpot, openSpot;
        public Transform[] tableStand = new Transform[6], tableSeat = new Transform[6];

        enum S { Idle, Walking, AwaitOrder, AwaitCook, AwaitServe, Eating, AwaitTill, Leaving, Done }
        S _s = S.Idle;
        Rest20Data _data; WorldGame _game; WorldUi _ui; bool _bound;
        List<Customer> _shift; int _ci = -1, _shiftLen = Rest20Rules.CustomersPerShift;
        GameObject _patron; Vector3 _patronTo; float _eatUntil, _shiftStart, _custStart;
        bool _calm, _opened, _fast, _scaleMissed;
        int _answers, _firstTry, _hinted, _coins, _tips;
        string _dayOverride;
        static int s_Seed;

        static SaveBlob Blob { get { return Boot.Store != null ? Boot.Store.Blob : null; } }
        static bool Test { get { return WorldGame.TestMode; } }
        string Today { get { return !string.IsNullOrEmpty(_dayOverride) ? _dayOverride : LocalClock.TodayIso(); } }

        void Awake()
        {
            _data = Rest20Data.Parse(restaurantJson != null ? restaurantJson.text : "");
            foreach (string p in _data.Problems) Debug.Log("R20_DATA_PROBLEM " + p);
            Debug.Log("R20_DATA dishes=" + _data.dishes.Count + " questions=" + _data.questions.Count + " problems=" + _data.Problems.Count);
            Rest20Host.RoomHook = Hook;
        }

        void OnDestroy() { if (Rest20Host.RoomHook == (Func<string, bool>)Hook) Rest20Host.RoomHook = null; if (_ui != null) { _ui.SetPin("r20_e", "", Vector2.zero, false); _ui.SetPin("r20_bubble", "", Vector2.zero, false); _ui.SetPin("r20_timer", "", Vector2.zero, false); } }

        bool TryBind()
        {
            if (_bound) return true;
            if (WorldGame.Instance == null) return false;
            _ui = FindFirstObjectByType<WorldUi>();
            if (_ui == null || _ui.Stack == null || WorldGame.Instance.Player == null) return false;
            _game = WorldGame.Instance; _bound = true;
            _game.Player.bounds = 5.7f;
            var f = _game.Follow; if (f != null) f.fadeOccluders = false;
            Debug.Log("R20_ROOM ready dishes=" + _data.dishes.Count);
            return true;
        }

        // ---------------------------------------------------------------- the cards

        struct Btn { public string Label; public Action Act; public bool Ghost; public Btn(string l, Action a, bool g = false) { Label = l; Act = a; Ghost = g; } }

        void Card(string who, string line, string sub, List<Btn> bs)
        {
            _game.BeginCard();
            var l = new List<DialogButton>();
            foreach (Btn b in bs)
            {
                Btn cap = b;
                l.Add(new DialogButton { Label = Ui12.Sentence(cap.Label), Ghost = cap.Ghost, OnClick = () => { _opened = false; if (cap.Act != null) cap.Act(); if (!_opened) _game.EndCard(); } });
            }
            _opened = true;
            _ui.CardLow = true;   // ART-A: the card sits in the lower third, so the counter it asks about stays in view
            _ui.OpenDialog(Ui12.Sentence(who), Ui12.Question(line), Ui12.Question(sub), l, null, false, bs.Count >= 4 ? 780f : 0f, 0, true);
            if (Test) Debug.Log("WT_WORLD_BUTTONS " + _ui.ButtonCentres());
        }

        string CafeName { get { return _data != null && _data.cafeName.Length > 0 ? _data.cafeName : "The Encore Cafe"; } }

        string Describe(Question q) { return Rest20Questions.Describe(_data, q); }

        /// <summary>One question with four buttons. count = false for the first box of a two-box answer: it does not count or pay, and hands its wrong/hinted on to the second box (prior).</summary>
        void Ask(string who, string line, string sub, string right, List<string> labels, string hint, Action<bool, bool> done, bool count = true, bool priorWrong = false, bool priorHint = false)
        {
            bool wrong = priorWrong, hinted = priorHint;
            string shown = sub;
            var removed = new HashSet<string>();
            Action show = null;
            show = () =>
            {
                var bs = new List<Btn>();
                foreach (string o in labels)
                {
                    string cap = o;
                    if (removed.Contains(cap)) continue;
                    bs.Add(new Btn(cap.Replace("|", " / "), () =>
                    {
                        if (Rest20Questions.Same(cap, right))   // TEXT1: equal forms are the same answer
                        {
                            _ui.Cheer(true);   // ART-A: a small pop and confetti
                            bool ft = !wrong && !hinted, h = !wrong && hinted;
                            if (!count) { Debug.Log("R20_BOX ok=1"); done(wrong, hinted); return; }
                            _answers++; if (ft) _firstTry++; if (h) _hinted++;
                            int c = Rest20Rules.AnswerCoins(ft, h); _coins += c;
                            Debug.Log("R20_ANSWER ok=1 first=" + (ft ? 1 : 0) + " hinted=" + (h ? 1 : 0) + " pending=" + _coins);
                            done(ft, h);
                        }
                        else { _ui.Cheer(false); wrong = true; removed.Add(cap); Debug.Log("R20_ANSWER ok=0"); shown = (sub.Length > 0 ? sub + "\n" : "") + "not quite. try again."; show(); }
                    }));
                }
                if (!hinted && !string.IsNullOrEmpty(hint)) bs.Add(new Btn("hint", () => { hinted = true; shown = (sub.Length > 0 ? sub + "\n" : "") + hint; show(); }, true));
                CardKeys.StayOnEscape();   // CR1
                Card(who, line, shown, bs);
                if (Test) Debug.Log("R20_Q right=" + labels.IndexOf(right) + " label=" + Ui12.Sentence(right).Replace(' ', '_').Replace("|", "_") + " n=" + labels.Count);
            };
            show();
        }

        // ---------------------------------------------------------------- the shift

        void StartCard()
        {
            var st = Rest20Save.Read(Blob);
            bool pays = Rest20Rules.PaysToday(st, Today);
            Card(CafeName, "a shift is " + Rest20Rules.CustomersPerShift + " guests. calm has no timer; timed shows a clock.", pays ? "paid shifts today: " + (st.Day == Today ? st.DayShifts : 0) + " of " + Rest20Rules.CoinShiftsPerDay + ". stars: " + st.Stars + "." : "no more coins today, but stars still count. stars: " + st.Stars + ".",
                new List<Btn> { new Btn("calm", () => BeginShift(true)), new Btn("timed", () => BeginShift(false)), new Btn("not now", null, true) });
        }

        void BeginShift(bool calm)
        {
            var st = Rest20Save.Read(Blob); st.Calm = calm; Rest20Save.Write(Blob, st); if (Boot.Store != null) Boot.Store.Save();
            _calm = calm; _answers = _firstTry = _hinted = _coins = _tips = 0;
            if (s_Seed == 0) s_Seed = SessionSeed.Start;
            _shift = Rest20Rules.MakeShift(_data, Blob, ++s_Seed + st.Shifts * 7);
            if (_shiftLen < _shift.Count) _shift.RemoveRange(_shiftLen, _shift.Count - _shiftLen);
            _ci = -1; _shiftStart = Time.realtimeSinceStartup;
            Debug.Log("R20_SHIFT_START calm=" + (calm ? 1 : 0) + " customers=" + _shift.Count + " pays=" + (Rest20Rules.PaysToday(st, Today) ? 1 : 0));
            NextCustomer();
        }

        void NextCustomer()
        {
            _ci++;
            if (_ci >= _shift.Count) { EndShift(); return; }
            Customer c = _shift[_ci];
            _custStart = Time.realtimeSinceStartup; _scaleMissed = false;
            _patron = GameObject.CreatePrimitive(PrimitiveType.Cube); _patron.name = "Patron";   // a block person: the capsule collider class is stripped from the web player
            var col = _patron.GetComponent<Collider>(); if (col != null) Destroy(col);
            _patron.transform.localScale = new Vector3(0.6f, 1.6f, 0.5f);
            var r = _patron.GetComponent<Renderer>(); if (patronMat != null) r.sharedMaterial = patronMat;
            var pb = new MaterialPropertyBlock(); Color tint = Color.HSVToRGB((_ci * 0.17f + 0.05f) % 1f, 0.55f, 0.95f); pb.SetColor("_BaseColor", tint); pb.SetColor("_Color", tint); r.SetPropertyBlock(pb);
            Vector3 d = doorSpot.position; _patron.transform.position = new Vector3(d.x, 0.9f, d.z + 0.8f);
            _patronTo = tableSeat[c.Table].position; _patronTo.y = 0.9f;
            _s = S.Walking;
            CafeGuest.Dress(_patron, _ci, gameObject.scene, tableStand[c.Table].position);   // POL34: a person, not the block
            Debug.Log("R20_CUSTOMER i=" + _ci + " table=" + c.Table + " guests=" + c.Guests + " dish=" + c.Dish.id + " ing=" + (c.Ing != null ? c.Ing.name : "") + " amount=" + c.Amount.Mixed());
        }

        void Order()
        {
            WorldTour.Game.Audio.Snd.Play("cafe.bell");
            Customer c = _shift[_ci];
            Card(c.Dish.name, c.Dish.order, "a table of " + c.Guests + (c.Guests == 1 ? " guest." : " guests."), new List<Btn> { new Btn("OK", () => { _s = S.AwaitCook; }) });
        }

        void Cook()
        {
            Customer c = _shift[_ci];
            Action scale = () =>
            {
                string right = Rest20Questions.Amount(c.Amount, c.Ing.unit, c.Ing.name);
                var opts = Rest20Questions.Options(_data, new Question { kind = "scale", calc = null }, c.Amount.Mixed(), Order(c.Dish.id + c.Ing.name, 0, 100 + _ci * 13 + (s_Seed % 7)));
                var labels = new List<string>(); foreach (string o in opts) labels.Add(Rest20Questions.Amount(Fr.Parse(o), c.Ing.unit, c.Ing.name));
                string what = c.Ing.unit == "count" ? Rest20Questions.Amount(c.Ing.amount, "count", c.Ing.name) : Rest20Questions.Amount(c.Ing.amount, c.Ing.unit) + " of " + c.Ing.name;
                string line = "the recipe card is for " + c.Dish.serves + " people and says " + what + ".";
                string ask = c.Ing.unit == "count" ? "how many " + Rest20Questions.Amount(Fr.Of(2), "count", c.Ing.name).Substring(2) : "how much " + c.Ing.name;
                string sub = "this table has " + c.Guests + (c.Guests == 1 ? " guest. " : " guests. ") + ask + " does the cook need?";
                Ask(c.Dish.name, line, sub, right, labels, Rest20Questions.Times(c.Guests, c.Dish.serves), (ft, h) => { if (!ft && !h) _scaleMissed = true; WorldTour.Game.Audio.Snd.After("cafe.oven", 0.6f); _s = S.AwaitServe; });
            };
            if (c.Extra != null) AskQ(c.Extra, (ft, h) => { c.Extra = null; scale(); });
            else scale();
        }

        /// <summary>ART-H switch: two bill questions (rest.till.001, .003) ask for a total and no price is anywhere on screen; show the menu's prices under the question. false = as before.</summary>
        public static bool ShowTillPrices = false;   // BUILD25: off until the price line is approved
        /// <summary>ART-H: the seed of one card's button order (AnswerOrder.Mixed false = the old seed).</summary>
        int Order(string id, int box, int plain) { return AnswerOrder.Seed(id, s_Seed + _ci * 31 + box * 977 + Rest20Save.Read(Blob).Shifts * 131, plain); }

        void AskQ(Question q, Action<bool, bool> done)
        {
            string right = Rest20Questions.Compute(_data, q);
            string unit = q.answer != null && q.answer["unit"] != null && q.answer["unit"].Kind == WorldTour.Core.Maths.Gen.JsonKind.String ? q.answer["unit"].String : "";
            var opts = Rest20Questions.Options(_data, q, right, Order(q.id, 1, 7 + _ci * 31 + (s_Seed % 11)));
            Func<string, string> label = o => q.kind == "till" ? "$" + o : unit.Length > 0 ? Rest20Questions.Amount(Fr.Parse(o), unit) : q.kind == "clock" && q.calc["op"].String == "elapsed_min" ? o + " minutes" : o;
            var labels = new List<string>(); foreach (string o in opts) labels.Add(label(o));
            string who = q.kind == "till" ? "till" : q.kind == "clock" ? "oven clock" : "counter";
            Action<bool, bool> fin = (ft, h) => { if (q.kind != "till" && !ft && !h) _scaleMissed = true; done(ft, h); };
            Debug.Log("R20_ASK id=" + q.id + " " + Describe(q));
            if (q.labels.Count == 2 && right.IndexOf('|') > 0)
            {
                // TEXT1 (advisor 110): clock.008 has two answer boxes, labelled bread and eggs; one answer (it pays and counts once)
                string[] r2 = right.Split('|'); string l0 = q.labels[0], l1 = q.labels[1];
                string v1 = l1.EndsWith("s") ? " start at: " : " starts at: ";   // ROOMS2: "Eggs start at", "Bread starts at"
                var o0 = Rest20Questions.Options(_data, new Question { kind = "clock", calc = q.calc }, r2[0], Order(q.id, 2, 3 + _ci * 17 + (s_Seed % 5)));
                var o1 = Rest20Questions.Options(_data, new Question { kind = "clock", calc = q.calc }, r2[1], Order(q.id, 3, 5 + _ci * 19 + (s_Seed % 5)));
                Ask(who, q.text, l0 + " starts at: ?\n" + l1 + v1 + "?", r2[0], o0, q.hint, (w0, h0) =>
                    Ask(who, q.text, l0 + " starts at: " + r2[0] + "\n" + l1 + v1 + "?", r2[1], o1, h0 ? "" : q.hint, fin, true, w0, h0), false);
                return;
            }
            Ask(who, q.text, ShowTillPrices ? Rest20Questions.PriceLine(_data, q) : "", label(right), labels, q.hint, fin);   // ART-H: a bill question that names no price gets the menu's
        }

        void Serve()
        {
            Card(_shift[_ci].Dish.name, "the food is ready. take it to the table.", "", new List<Btn> { new Btn("serve", () => { WorldTour.Game.Audio.Snd.Play("cafe.cup"); _s = S.Eating; _eatUntil = Time.realtimeSinceStartup + (_fast ? 0.2f : 1.5f); }) });
        }

        void Till()
        {
            WorldTour.Game.Audio.Snd.Play("shop.buy");
            Customer c = _shift[_ci];
            if (c.Till == null) { _tips += _scaleMissed ? 0 : 1; _s = S.Leaving; _patronTo = doorSpot.position; _patronTo.y = 0.9f; return; }
            AskQ(c.Till, (ft, h) => { _tips += _scaleMissed ? 0 : 1; _s = S.Leaving; _patronTo = doorSpot.position; _patronTo.y = 0.9f; });
        }

        void EndShift()
        {
            _s = S.Done;
            int stars = Rest20Rules.StarsFor(_answers, _firstTry, _hinted);
            var st = Rest20Save.Read(Blob);
            bool pays = Rest20Rules.PaysToday(st, Today);
            int paid = Rest20Rules.Finish(Blob, st, Today, _coins, stars);
            st.Calm = _calm; Rest20Save.Write(Blob, st);
            if (Boot.Store != null) Boot.Store.Save();
            WorldTour.Game.Audio.Snd.After("job.done", 0.7f);
            Debug.Log("R20_SHIFT_DONE answers=" + _answers + " first=" + _firstTry + " hinted=" + _hinted + " answerCoins=" + _coins + " stars=" + stars + " paid=" + paid + " pays=" + (pays ? 1 : 0) + " dayShifts=" + st.DayShifts + " dayCoins=" + st.DayCoins + " totalStars=" + st.Stars + " tips=" + _tips + " coins=" + (Blob != null ? Blob.Fans.Coins : 0));
            Card("shift done", "you earned " + paid + (paid == 1 ? " coin" : " coins") + " and " + stars + (stars == 1 ? " star." : " stars.") + " " + _tips + " of " + _answersTables() + " tables were extra happy.", pays ? "thank you for your help today!" : "no more coins today, but your stars still count.", new List<Btn> { new Btn("OK", () => { _s = S.Idle; }) });
        }

        // ---------------------------------------------------------------- every frame

        void Update()
        {
            if (!TryBind() || _game.Player == null) return;
            // the guest walks
            if (_patron != null && (_s == S.Walking || _s == S.Leaving))
            {
                float sp = _fast ? 40f : 3.2f;
                _patron.transform.position = Vector3.MoveTowards(_patron.transform.position, _patronTo, sp * Time.deltaTime);
                if ((_patron.transform.position - _patronTo).sqrMagnitude < 0.01f)
                {
                    if (_s == S.Walking) { _s = S.AwaitOrder; Debug.Log("R20_SEATED i=" + _ci); }
                    else { Destroy(_patron); _patron = null; NextCustomer(); }
                }
            }
            if (_s == S.Eating && Time.realtimeSinceStartup >= _eatUntil) _s = S.AwaitTill;
            Camera cam = _game.Cam; if (cam == null) return;
            // the order bubble and the timer (timed mode only)
            if (_patron != null && _s != S.Leaving && _s != S.Walking && !_ui.DialogOpen)
            {
                Vector3 s = cam.WorldToScreenPoint(_patron.transform.position + Vector3.up * 1.3f);
                string t = _s == S.AwaitOrder ? "ready to order (" + _shift[_ci].Guests + ")" : _s == S.AwaitCook ? "waiting for food" : _s == S.AwaitServe ? "is the food ready?" : _s == S.Eating ? "yum!" : "the bill, please";
                _ui.SetPin("r20_bubble", Ui12.Sentence(t), s, s.z > 0f);
            }
            else _ui.SetPin("r20_bubble", "", Vector2.zero, false);
            if (!_calm && _shift != null && _s != S.Idle && _s != S.Done && !_ui.DialogOpen)
            {
                float e = Time.realtimeSinceStartup - _custStart; _ui.SetPin("r20_timer", ((int)e / 60) + ":" + ((int)e % 60).ToString("00"), new Vector2(Screen.width * 0.5f, Screen.height - 70f), true);
            }
            else _ui.SetPin("r20_timer", "", Vector2.zero, false);
            if (!_game.IsFree) { _ui.SetPin("r20_e", "", Vector2.zero, false); return; }
            // the E targets
            Vector3 p = _game.Player.transform.position;
            Transform t0 = null; string verb = ""; Action act = null;
            Customer cu = _ci >= 0 && _shift != null && _ci < _shift.Count ? _shift[_ci] : null;
            switch (_s)
            {
                case S.Idle: t0 = openSpot; verb = "open"; act = StartCard; break;
                case S.AwaitOrder: t0 = tableStand[cu.Table]; verb = "take order"; act = Order; break;
                case S.AwaitCook: t0 = cookSpot; verb = "cook"; act = Cook; break;
                case S.AwaitServe: t0 = tableStand[cu.Table]; verb = "serve"; act = Serve; break;
                case S.AwaitTill: t0 = tillSpot; verb = "till"; act = Till; break;
            }
            Transform best = null; string bverb = ""; Action bact = null; float bd = 99f;
            if (t0 != null) { best = t0; bverb = verb; bact = act; bd = Flat(p, t0.position); }
            float dd = Flat(p, doorSpot.position);
            if (_s == S.Idle && dd < bd) { best = doorSpot; bverb = "leave"; bact = () => { _ui.SetPin("r20_e", "", Vector2.zero, false); _game.LeaveInterior(); }; bd = dd; }
            else if (_s != S.Idle && _s != S.Done && dd < bd) { best = doorSpot; bverb = "leave"; bact = LeaveMidShift; bd = dd; }
            if (best == null || bd > 2.4f) { _ui.SetPin("r20_e", "", Vector2.zero, false); return; }
            Vector3 sp2 = cam.WorldToScreenPoint(best.position + Vector3.up * 1.8f);
            WorldInput.OfferE("r20", bd, bverb, new Vector2(sp2.x, sp2.y), false);
            _ui.SetPin("r20_e", WorldInput.EText("r20", bverb), sp2, sp2.z > 0f);
            Keyboard k = Keyboard.current;
            if (k != null && k.eKey.wasPressedThisFrame && WorldInput.EWins("r20")) { _ui.SetPin("r20_e", "", Vector2.zero, false); bact(); }
        }

        int _answersTables() { return _shift != null ? _shift.Count : 0; }

        /// <summary>TEXT1 (advisor 113, choice 4): a gentle confirm when she leaves mid-shift. The words are the advisor's: "coins are paid at the end of the shift. leave anyway?" with yes / no. Yes leaves (the shift pays nothing); no goes on.</summary>
        public const string LeaveLine = "coins are paid at the end of the shift. leave anyway?";
        void LeaveMidShift()
        {
            S was = _s;
            Debug.Log("R20_LEAVE_ASK s=" + was);
            Card(CafeName, LeaveLine, "", new List<Btn>
            {
                new Btn("yes", () => { Debug.Log("R20_LEAVE_MIDSHIFT yes ci=" + _ci); _s = S.Idle; _shift = null; _ci = -1; if (_patron != null) { Destroy(_patron); _patron = null; } _ui.SetPin("r20_e", "", Vector2.zero, false); _game.LeaveInterior(); }),
                new Btn("no", () => { Debug.Log("R20_LEAVE_MIDSHIFT no"); _s = was; }, true)
            });
        }

        static float Flat(Vector3 a, Vector3 b) { a.y = 0; b.y = 0; return Vector3.Distance(a, b); }

        // ---------------------------------------------------------------- test hook (only with ?wt_test)

        bool Hook(string cmd)
        {
            if (!Test) return false;
            if (cmd == "state") { Debug.Log("R20_STATE s=" + _s + " ci=" + _ci + " answers=" + _answers + " coins=" + _coins + " calm=" + (_calm ? 1 : 0) + " dialog=" + (_ui != null && _ui.DialogOpen ? 1 : 0)); return true; }
            if (cmd.StartsWith("shiftlen:")) { _shiftLen = int.Parse(cmd.Substring(9), CultureInfo.InvariantCulture); return true; }
            if (cmd == "fast") { _fast = true; return true; }
            if (cmd.StartsWith("day:")) { _dayOverride = cmd.Substring(4); return true; }
            if (cmd == "save") { var st = Rest20Save.Read(Blob); Debug.Log("R20_SAVE stars=" + st.Stars + " shifts=" + st.Shifts + " day=" + st.Day + " dayShifts=" + st.DayShifts + " dayCoins=" + st.DayCoins + " calm=" + (st.Calm ? 1 : 0) + " coins=" + (Blob != null ? Blob.Fans.Coins : 0) + " hasKey=" + (Blob != null && Blob.Extra != null && Blob.Extra[Rest20Save.SaveKey] != null ? 1 : 0)); return true; }
            if (cmd == "spots") { Debug.Log("R20_SPOTS cook=" + V(cookSpot) + " till=" + V(tillSpot) + " open=" + V(openSpot) + " door=" + V(doorSpot) + " t0=" + V(tableStand[0]) + " t1=" + V(tableStand[1]) + " t2=" + V(tableStand[2]) + " t3=" + V(tableStand[3]) + " t4=" + V(tableStand[4]) + " t5=" + V(tableStand[5])); return true; }
            return false;
        }
        static string V(Transform t) { return t == null ? "null" : t.position.x.ToString("F2", CultureInfo.InvariantCulture) + ":" + t.position.z.ToString("F2", CultureInfo.InvariantCulture); }
    }
}
