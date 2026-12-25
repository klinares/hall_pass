using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using WorldTour.Core.Progress;
using WorldTour.Game;
using WorldTour.Game.Ui;
using WorldTour.Game.Util;
using WorldTour.World.Gameplay;

namespace WorldTour.World.Steam15
{
    /// <summary>
    /// STEAM15M3: the shared behaviour of the Station Dispatcher and the Airship Run (the Gear Works of box 2 has the same flow in its own class and is not touched): a spot in Brasswick with an E prompt, a start card (calm, timed, not now), a round of question cards
    /// (3 or 4 choices, a wrong one goes away, two hints), a card after each right answer (with a way to leave), the end card with stars and coins, one optional save key, the noticeboard's tick, a test hook. The activity (a subclass) supplies its world, its data and what happens on a right answer.
    /// Log lines carry the activity's tag (S15D_ for the dispatcher, S15A_ for the airship): READY, START_CARD, ROUND_START, JOB, Q, ANSWER, HINT, DONE, LATER, TICK, STATE.
    /// </summary>
    public abstract class Steam15ActBase : MonoBehaviour
    {
        const float Reach = 2.5f;
        static readonly Dictionary<string, int> s_Seed = new Dictionary<string, int>();
        static readonly Dictionary<string, HashSet<string>> s_Last = new Dictionary<string, HashSet<string>>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { s_Seed.Clear(); s_Last.Clear(); }

        protected abstract string Tag { get; }
        protected abstract string Prefix { get; }
        protected abstract string SaveKey { get; }
        protected abstract string EKey { get; }
        protected abstract string TickName { get; }
        protected abstract string[] Sequence { get; }
        protected abstract TextAsset DataAsset { get; }
        protected abstract ActData ParseData(string text);
        protected abstract bool BuildWorld(Transform root, Material plain, Steam15Place place);
        protected abstract Vector3 TriggerPos { get; }

        protected virtual void IdleLook(bool doneToday) { }
        protected virtual void RoundStarted() { }
        protected virtual void JobShown(ActQuestion q, int index) { }
        protected virtual void JobRight(int index, int total) { }
        protected virtual void RoundFinished(int stars, bool pays) { }
        protected virtual void BeforeJobs(Action start) { start(); }
        protected virtual int ExtraCoins { get { return 0; } }
        protected virtual string ExtraState() { return ""; }
        protected virtual string ReadyInfo() { return ""; }
        protected virtual bool ExtraCommand(string verb) { return false; }
        protected virtual int AfterFinish(SaveBlob blob, ActState st, string today) { return 0; }
        protected virtual void Leaving() { }
        /// <summary>ART-G: the board the camera frames while a round's card is up (none = the camera stays).</summary>
        protected virtual bool FrameView(out Steam15Frame.View view) { view = default(Steam15Frame.View); return false; }

        protected WorldGame Game; protected WorldUi Ui; protected Steam15Place Place; protected Steam15Set Set;
        protected ActData Data; protected Transform Root;
        protected bool Ready, InRound, Calm;
        protected int Job = -1, Answers, FirstTry, Hinted, AnswerCoinsSum;
        protected string DayOverride = "";
        int _levelOverride;
        bool _tickKnown, _tickDone, _opened;
        string _pinKey = "";
        float _nextTick, _roundStart;
        List<ActQuestion> _round;

        protected static SaveBlob Blob { get { return Boot.Store != null ? Boot.Store.Blob : null; } }
        protected static bool Test { get { return WorldGame.TestMode; } }
        protected static string F(float v) { return v.ToString("F1", CultureInfo.InvariantCulture); }
        protected string Today { get { return DayOverride.Length > 0 ? DayOverride : LocalClock.TodayIso(); } }
        protected int Level { get { return _levelOverride > 0 ? _levelOverride : ActRules.LevelOf(Blob); } }
        protected void Log(string s) { Debug.Log(Tag + "_" + s); }
        protected bool DoneToday { get { return ActRules.DoneToday(Blob, SaveKey, Today); } }
        public bool IsReady { get { return Ready; } }

        /// <summary>The noticeboard's text for this activity: a tick when a round was finished today.</summary>
        public static string TickFor(bool on, string key) { return on && ActRules.DoneToday(Blob, key, LocalClock.TodayIso()) ? "done today: " : "not yet: "; }   // ACT2: a prefix of the board line

        protected static T Make<T>(string name) where T : Steam15ActBase
        {
            var go = new GameObject(name);
            SceneManager.MoveGameObjectToScene(go, SceneManager.GetActiveScene());
            return go.AddComponent<T>();
        }

        IEnumerator Start()
        {
            float w = 0f;
            while (w < 40f)
            {
                Game = WorldGame.Instance; Place = FindFirstObjectByType<Steam15Place>(); Ui = FindFirstObjectByType<WorldUi>();
                if (Game != null && Game.Player != null && Place != null && Place.mask != null && Place.mask.Length > 0 && Ui != null) break;
                w += Time.unscaledDeltaTime; yield return null;
            }
            if (Game == null || Place == null || Ui == null) { Log("READY none (no game or place)"); yield break; }
            foreach (Steam15Set s in Resources.FindObjectsOfTypeAll<Steam15Set>()) { Set = s; break; }
            TextAsset ta = DataAsset;
            Data = ParseData(ta != null ? ta.text : "");
            foreach (string p in Data.Problems) Debug.Log(Tag + "_DATA_PROBLEM " + p);
            if (Data.Questions.Count < Sequence.Length) { Log("READY none (questions=" + Data.Questions.Count + ")"); yield break; }
            Root = new GameObject(name + "Root").transform;
            SceneManager.MoveGameObjectToScene(Root.gameObject, gameObject.scene);
            if (!BuildWorld(Root, Set != null ? Set.plain : null, Place)) { Log("READY none (no standable spot)"); yield break; }
            IdleLook(DoneToday);
            Ready = true;
            Log("READY questions=" + Data.Questions.Count + " problems=" + Data.Problems.Count + " spot=" + F(TriggerPos.x) + "," + F(TriggerPos.z) + " lite=" + (LiteLevel.On ? 1 : 0) + ReadyInfo());
        }

        void OnDestroy()
        {
            if (Ui != null && _pinKey.Length > 0) Ui.SetPin(_pinKey, "", Vector2.zero, false);
            Leaving();
            Steam15GearMeshes.Clear();   // the meshes belong to no scene: none leaks from visit to visit (the cache is shared with the Gear Works, which rebuilds what it needs)
        }

        void UpdateTick()
        {
            if (Time.unscaledTime < _nextTick) return;
            _nextTick = Time.unscaledTime + 2f;
            var board = GameObject.Find("Noticeboard"); if (board == null) return;
            int idx = TickName[TickName.Length - 1] - '0'; bool done = DoneToday;
            bool has = board.transform.Find("DoneMark" + idx) != null;
            if (_tickKnown && done == _tickDone && has == done) return;
            Steam15GearMeshes.BoardMark(board.transform, idx, done, Set != null ? Set.plain : null);   // ACT2: the town joins its board boxes into one mesh, so a done activity gets its own green mark
            _tickKnown = true; _tickDone = done;
            Log("TICK done=" + (done ? 1 : 0));
        }

        protected virtual void Update()
        {
            if (!Ready || Game == null || Game.Player == null || Game.Cam == null || Ui == null) return;
            UpdateTick();
            Vector3 pp = Game.Player.transform.position, lp = TriggerPos; pp.y = 0f; lp.y = 0f;
            float d = Vector3.Distance(pp, lp);
            string verb = Data.U("verb");
            if (d > Reach + 2.5f) { if (_pinKey.Length > 0) { Ui.SetPin(_pinKey, "", Vector2.zero, false); _pinKey = ""; } return; }
            if (!Game.IsFree) return;
            Vector3 sp = Game.Cam.WorldToScreenPoint(TriggerPos + Vector3.up * 1.9f);
            bool show = sp.z > 0f && sp.x > 100f && sp.x < Screen.width - 100f && sp.y > 60f && sp.y < Screen.height - 110f;
            bool inReach = d <= Reach;
            if (inReach) WorldInput.OfferE(EKey, d, verb, new Vector2(sp.x, sp.y), false);
            Ui.SetPin(EKey, inReach ? WorldInput.EText(EKey, verb) : verb, sp, show);
            _pinKey = EKey;
            var kb = Keyboard.current;
            if (inReach && kb != null && kb.eKey.wasPressedThisFrame && WorldInput.EWins(EKey)) OpenStart();
        }

        // ------------------------------------------------------------------ the cards (the cafe's pattern, as in the Gear Works)

        protected struct Btn { public string Label; public Action Act; public bool Ghost; public Btn(string l, Action a, bool g = false) { Label = l; Act = a; Ghost = g; } }

        protected void Card(string who, string line, string sub, List<Btn> bs)
        {
            Game.BeginCard();
            var l = new List<DialogButton>();
            foreach (Btn b in bs)
            {
                Btn cap = b;
                l.Add(new DialogButton { Label = Ui12.Sentence(cap.Label), Ghost = cap.Ghost, OnClick = () => { _opened = false; if (cap.Act != null) cap.Act(); if (!_opened) Game.EndCard(); } });
            }
            _opened = true;
            Ui.CardLow = true;   // ART-A: the card sits in the lower third, so the chart or board it asks about stays in view
            Ui.OpenDialog(Ui12.Sentence(who), Ui12.Question(line), Ui12.Question(sub), l, null, false, bs.Count >= 4 ? 780f : 0f, 0, true);   // ACT2: fit = no text runs under the buttons
            Steam15Frame.View view;
            if (InRound && FrameView(out view)) Steam15Frame.Show(view, Ui, Game);   // ART-G
            if (Test) Debug.Log("WT_WORLD_BUTTONS " + Ui.ButtonCentres());
        }

        /// <summary>For an activity phase that keeps the game out of free mode without a card (the airship's flight): the base will not call EndCard for it.</summary>
        protected void CardOpenedByActivity() { _opened = true; }

        void OpenStart()
        {
            if (Game == null || Ui == null || !Game.IsFree || InRound || !Ready) return;
            Game.Player.StopWalking(); Game.Player.Face(TriggerPos);
            ActState st = ActSave.Read(Blob, SaveKey);
            bool pays = ActRules.PaysToday(st, Today);
            string sub = Data.U("start_sub") + "\n" + (pays ? Data.U("pays_today", st.Day == Today ? st.DayRounds : 0, ActRules.CoinRoundsPerDay, st.Stars) : Data.U("no_coins"));
            Card(Data.U("name"), Data.U("start_line"), sub, new List<Btn>
            {
                new Btn(Data.U("calm"), () => BeginRound(true)),
                new Btn(Data.U("timed"), () => BeginRound(false)),
                new Btn(Data.U("notnow"), null, true)
            });
            Log("START_CARD");
        }

        void BeginRound(bool calm)
        {
            ActState st = ActSave.Read(Blob, SaveKey); st.Calm = calm; ActSave.Write(Blob, SaveKey, st); SaveNow();
            Calm = calm; Answers = FirstTry = Hinted = AnswerCoinsSum = 0; Job = -1;
            int seed; if (!s_Seed.TryGetValue(Tag, out seed)) seed = SessionSeed.Start; seed++; s_Seed[Tag] = seed;
            HashSet<string> last; if (!s_Last.TryGetValue(Tag, out last)) { last = new HashSet<string>(); s_Last[Tag] = last; }
            _round = ActRules.MakeRound(Data, Sequence, Level, seed + st.Rounds * 7, last);
            last.Clear(); foreach (ActQuestion q in _round) last.Add(q.id);
            InRound = true; _roundStart = Time.realtimeSinceStartup;
            RoundStarted();
            Steam15Frame.Cancel();   // ART-G: whatever comes first (the airship's flight) starts from the follow camera
            Log("ROUND_START calm=" + (calm ? 1 : 0) + " level=" + Level + " jobs=" + _round.Count + " pays=" + (ActRules.PaysToday(st, Today) ? 1 : 0));
            BeforeJobs(NextJob);
        }

        protected string Clock()
        {
            int s = Mathf.Max(0, (int)(Time.realtimeSinceStartup - _roundStart));
            return (s / 60).ToString(CultureInfo.InvariantCulture) + ":" + (s % 60).ToString("00", CultureInfo.InvariantCulture);
        }

        string JobLine() { return Data.U("job", Job + 1, _round.Count) + (Calm ? "" : "  " + Clock()); }

        void NextJob()
        {
            Job++;
            if (_round == null || Job >= _round.Count) { FinishRound(); return; }
            ActQuestion q = _round[Job];
            Log("JOB n=" + (Job + 1) + " id=" + q.id + " kind=" + q.kind + " level=" + q.level);
            JobShown(q, Job);
            int seed; s_Seed.TryGetValue(Tag, out seed);
            Ask(q, AnswerOrder.Seed(q.id, seed + Job * 31 + ActSave.Read(Blob, SaveKey).Rounds * 131, 100 + Job * 13 + (seed % 7)), (ft, h) =>   // ART-H
            {
                Answers++; if (ft) FirstTry++; if (h) Hinted++;
                AnswerCoinsSum += ActRules.AnswerCoins(ft, h);
                JobRight(Job, _round.Count);
                Log("ANSWER ok=1 first=" + (ft ? 1 : 0) + " hinted=" + (h ? 1 : 0) + " pending=" + AnswerCoinsSum + " done=" + (Job + 1));
                if (Job + 1 >= _round.Count) { NextJob(); return; }
                CardKeys.StayOnEscape();   // CR1: Escape on "good" was "later", which drops the round's coins
                TapHold.Hold(Ui12.Sentence(Data.U("later")), Time.unscaledTime);   // CR2
                Card(Data.U("name"), Data.U("good"), JobLine(), new List<Btn> { new Btn(Data.U("ok"), NextJob), new Btn(Data.U("later"), LeaveRound, true) });
            });
        }

        void Ask(ActQuestion q, int shuffleSeed, Action<bool, bool> done)
        {
            bool wrong = false; int hintLevel = 0; string right = q.answerValue;
            List<string> order = ActRules.Shuffled(q, shuffleSeed);
            var removed = new HashSet<string>();
            string hintText = "", note = "";
            Action show = null;
            show = () =>
            {
                var bs = new List<Btn>();
                foreach (string o in order)
                {
                    string cap = o;
                    if (removed.Contains(cap)) continue;
                    bs.Add(new Btn(Data.Label(q, cap), () =>
                    {
                        if (ActNum.Same(cap, right)) { if (Ui != null) Ui.Cheer(true); done(!wrong && hintLevel == 0, !wrong && hintLevel > 0); }   // ART-A: a small pop and confetti
                        else { if (Ui != null) Ui.Cheer(false); wrong = true; removed.Add(cap); note = "\n" + Data.U("try_again"); Log("ANSWER ok=0"); show(); }
                    }));
                }
                if (hintLevel < 2) bs.Add(new Btn(hintLevel == 0 ? Data.U("hint") : Data.U("hint_more"), () =>
                {
                    hintLevel++; hintText = "\n" + (hintLevel == 1 ? q.hint1 : q.hint2); note = ""; Log("HINT n=" + hintLevel); show();
                }, true));
                CardKeys.StayOnEscape();   // CR1
                Card(Data.U("name"), q.text, JobLine() + hintText + note, bs);
                if (Test)
                {
                    int idx = order.IndexOf(right); string lab = Ui12.Sentence(Data.Label(q, right));
                    Log("Q id=" + q.id + " right=" + CountBefore(order, removed, idx) + " label=" + lab.Replace(' ', '_') + " n=" + (order.Count - removed.Count));
                }
            };
            show();
        }

        static int CountBefore(List<string> order, HashSet<string> removed, int idx)
        {
            int n = 0; for (int i = 0; i < idx; i++) if (!removed.Contains(order[i])) n++;
            return n;
        }

        void LeaveRound()
        {
            InRound = false; _round = null;
            Log("LATER answers=" + Answers);
            IdleLook(DoneToday);
        }

        void FinishRound()
        {
            SaveBlob blob = Blob; ActState st = ActSave.Read(blob, SaveKey); string today = Today;
            bool pays = ActRules.PaysToday(st, today);
            int stars = ActRules.StarsFor(Answers, FirstTry, Hinted);
            int extra = ExtraCoins;
            int paid = ActRules.Finish(blob, st, today, AnswerCoinsSum, extra, stars);
            int bonus = AfterFinish(blob, st, today);
            st.Calm = Calm; ActSave.Write(blob, SaveKey, st); SaveNow();
            InRound = false;
            RoundFinished(stars, pays);
            WorldTour.Game.Audio.Snd.After("job.done", 0.7f);
            string time = Data.U("done_time", Clock());
            Log("DONE stars=" + stars + " paid=" + paid + " answers=" + Answers + " first=" + FirstTry + " hinted=" + Hinted + " pays=" + (pays ? 1 : 0) + " dayRounds=" + st.DayRounds + " dayCoins=" + st.DayCoins + " extra=" + extra + " pass=" + bonus + " coins=" + (blob != null ? blob.Fans.Coins : 0));
            string sub = Data.U("done_stars", stars) + "\n" + (pays ? Data.U("done_coins", paid) : Data.U("no_coins")) + (Calm ? "" : "\n" + time) + (bonus > 0 ? "\n" + Data.U("pass_line", bonus) : "");
            _nextTick = 0f; UpdateTick();
            Card(Data.U("name"), Data.U("done_line"), sub, new List<Btn> { new Btn(Data.U("ok"), () => IdleLook(DoneToday)) });
        }

        protected static void SaveNow()
        {
            if (Boot.Store != null) Boot.Store.Save();
            var g = WorldGame.Instance; if (g != null) g.FlushWorld();
        }

        // ------------------------------------------------------------------ test hook (wt_test; through Steam15Host.Go "<prefix>:...")

        /// <summary>"near" puts her 1.6 m east of the spot, "state" logs the state, "day:YYYY-MM-DD" sets today's date for the cap, "level:N" sets the level, "close" closes the card, "board" puts her at the noticeboard; the activity adds its own through <see cref="ExtraCommand"/>.</summary>
        protected void RunCommand(string cmd)
        {
            var g = WorldGame.Instance; string verb = cmd.Length > Prefix.Length + 1 ? cmd.Substring(Prefix.Length + 1) : "";
            if (!Ready || g == null || g.Player == null) { Log("CMD none " + cmd); return; }
            if (verb == "near") { Vector3 p = TriggerPos + new Vector3(1.6f, 0f, 0f); p.y = 0f; g.Player.Place(p); Log("NEAR " + F(p.x) + " " + F(p.z)); return; }
            if (verb == "state")
            {
                ActState st = ActSave.Read(Blob, SaveKey);
                Log("STATE ready=1 round=" + (InRound ? 1 : 0) + " job=" + (Job + 1) + " free=" + (g.IsFree ? 1 : 0) + " coins=" + (Blob != null ? Blob.Fans.Coins : 0) + " day=" + st.Day + " dayRounds=" + st.DayRounds + " dayCoins=" + st.DayCoins + " stars=" + st.Stars + " rounds=" + st.Rounds + " pass=" + (st.Pass.Length > 0 ? 1 : 0) + " tick=" + (DoneToday ? 1 : 0) + " level=" + Level + ExtraState());
                return;
            }
            if (verb.StartsWith("day:", StringComparison.Ordinal)) { DayOverride = verb.Substring(4); Log("DAY " + DayOverride); IdleLook(DoneToday); _nextTick = 0f; return; }
            if (verb.StartsWith("level:", StringComparison.Ordinal)) { int n; if (int.TryParse(verb.Substring(6), out n)) _levelOverride = Mathf.Clamp(n, 0, 3); Log("LEVEL " + _levelOverride); return; }
            if (verb == "close") { if (Ui != null) Ui.CloseDialog(); g.EndCard(); return; }
            if (verb == "board")
            {
                var b = GameObject.Find("Noticeboard"); if (b == null) { Log("CMD no board"); return; }
                Vector3 p = b.transform.position + b.transform.rotation * new Vector3(0f, 0f, -1.8f); p.y = 0f; g.Player.Place(p); Log("NEAR board " + F(p.x) + " " + F(p.z)); return;
            }
            if (ExtraCommand(verb)) return;
            Log("CMD unknown " + cmd);
        }
    }
}
