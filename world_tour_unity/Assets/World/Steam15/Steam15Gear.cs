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
    /// Stage 15D box 2 (STEAM15L): THE GEAR WORKS SWITCH, shaped like <see cref="Steam15TownSwitch"/>. The activity (the machine in the factory yard, its lectern, its questions, the noticeboard's tick) exists only while this is on: the build says so (BuildWeb.Steam15GearDefault,
    /// or -steam15gear on|off for one build: the <see cref="Steam15Set"/> carries it and carries the data file) or, for tests, the page has wt_test and steam15gear=on in its URL. Default off: the place is then exactly as it was, with no code of the activity running.
    /// </summary>
    public static class Steam15GearSwitch
    {
        static int s_State;   // 0 unknown, 1 off, 2 on
        static TextAsset s_Data;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { s_State = 0; s_Data = null; }

        public static bool On
        {
            get
            {
                if (s_State == 0) s_State = Compute() ? 2 : 1;
                return s_State == 2;
            }
        }

        /// <summary>Tests (edit mode) set it by hand.</summary>
        public static void Use(bool on) { s_State = on ? 2 : 1; }

        /// <summary>The questions file the Steam15Set carries (null when the build has none).</summary>
        public static TextAsset Data
        {
            get
            {
                if (s_Data == null) foreach (Steam15Set s in Resources.FindObjectsOfTypeAll<Steam15Set>()) if (s != null && s.gearData != null) { s_Data = s.gearData; break; }
                return s_Data;
            }
        }

        static bool Compute()
        {
            if (Application.isEditor) return false;
            foreach (Steam15Set s in Resources.FindObjectsOfTypeAll<Steam15Set>()) if (s != null && s.gear) return true;
            string u = Application.absoluteURL ?? "";
            return u.IndexOf("wt_test", StringComparison.OrdinalIgnoreCase) >= 0 && u.IndexOf("steam15gear=on", StringComparison.OrdinalIgnoreCase) >= 0;
        }
    }

    /// <summary>
    /// Stage 15D box 2 (STEAM15L): the GEAR WORKS, an activity in the factory yard of Brasswick (3 to 5 minutes, calm mode, coins at the end, no fail state). A big machine stands stopped in the yard; at its lectern E opens a round of 6 jobs. Each job is a question card
    /// with 3 or 4 choices about gears (which way a gear turns, which is faster, how many turns, which gear to fit); a right answer fits one more gear into the machine and it starts to turn; a wrong choice goes away and she tries again; two hints (the first narrows the field,
    /// the second nearly gets there). At the end the machine runs, stars and coins are paid (2 first try, 1 with a hint, star bonus 5/10/15, 3 paid rounds a day, hard cap 50 a day (ACT2)), the lamp turns green and the noticeboard's first tick fills in.
    /// Everything is built at run time (own meshes, one plain material); every word a child reads comes from the data file as a [bracket] placeholder until CONTENT_15 part 2 is approved. The save has one optional key, <c>gear15</c> (<see cref="Steam15GearSave"/>).
    /// Log lines: S15G_READY, S15G_ROUND_START, S15G_JOB, S15G_Q, S15G_ANSWER, S15G_HINT, S15G_DONE, S15G_LATER, S15G_TICK, S15G_STATE, S15G_GEARS. Test hook (wt_test, through Steam15Host.Go "gear:..."): see <see cref="Command"/>.
    /// </summary>
    public sealed class Steam15Gear : MonoBehaviour
    {
        public static Steam15Gear Instance { get; private set; }
        public const string Key = "s15_gear";
        const float Reach = 2.5f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { Instance = null; s_Seed = 0; s_Last.Clear(); }

        /// <summary>Called by the host once the place is up (only with the gear switch on): makes the activity in the place's scene.</summary>
        public static void Create()
        {
            if (Instance != null) return;
            var go = new GameObject("Steam15Gear");
            SceneManager.MoveGameObjectToScene(go, SceneManager.GetActiveScene());
            Instance = go.AddComponent<Steam15Gear>();
        }

        static SaveBlob Blob { get { return Boot.Store != null ? Boot.Store.Blob : null; } }
        static bool Test { get { return WorldGame.TestMode; } }
        static int s_Seed;
        static readonly HashSet<string> s_Last = new HashSet<string>();

        /// <summary>The noticeboard's tick box for the Gear Works ("[x]  " or "[ ]  ", put before its line): ticked when a round was finished today (used by the board's card in Steam15Town).</summary>
        public static string TickText()
        {
            return Steam15GearSwitch.On && Steam15GearRules.DoneToday(Blob, LocalClock.TodayIso()) ? "done today: " : "not yet: ";   // ACT2: a prefix of the board line ("[ ]  fix the machine ..."), as the town prints it
        }

        WorldGame _game; WorldUi _ui; Steam15Place _place; Steam15Set _set;
        Steam15GearData _data; Steam15GearWorld _world; Transform _root;
        bool _ready, _inRound, _calm, _tickKnown; bool _tickDone;
        string _pinKey = "", _dayOverride = ""; int _levelOverride;
        float _nextTick, _roundStart;
        List<GearQuestion> _round; int _job;
        int _answers, _firstTry, _hinted, _coins;
        bool _opened;

        string Today { get { return _dayOverride.Length > 0 ? _dayOverride : LocalClock.TodayIso(); } }

        IEnumerator Start()
        {
            float w = 0f;
            while (w < 40f)
            {
                _game = WorldGame.Instance; _place = FindFirstObjectByType<Steam15Place>(); _ui = FindFirstObjectByType<WorldUi>();
                if (_game != null && _game.Player != null && _place != null && _place.mask != null && _place.mask.Length > 0 && _ui != null) break;
                w += Time.unscaledDeltaTime; yield return null;
            }
            if (_game == null || _place == null || _ui == null) { Debug.Log("S15G_READY none (no game or place)"); yield break; }
            foreach (Steam15Set s in Resources.FindObjectsOfTypeAll<Steam15Set>()) { _set = s; break; }
            TextAsset ta = Steam15GearSwitch.Data;
            _data = Steam15GearData.Parse(ta != null ? ta.text : "");
            foreach (string p in _data.Problems) Debug.Log("S15G_DATA_PROBLEM " + p);
            if (_data.Questions.Count < 6) { Debug.Log("S15G_READY none (questions=" + _data.Questions.Count + ")"); yield break; }
            _root = new GameObject("Steam15GearRoot").transform;
            SceneManager.MoveGameObjectToScene(_root.gameObject, gameObject.scene);
            _world = Steam15GearWorld.Build(_root, _set != null ? _set.plain : null, _place);
            IdleLook();
            _ready = true;
            Debug.Log("S15G_READY questions=" + _data.Questions.Count + " problems=" + _data.Problems.Count + " lectern=" + F(_world.LecternPos.x) + "," + F(_world.LecternPos.z) + " row=" + F(_world.RowLength) + " lite=" + (LiteLevel.On ? 1 : 0));
        }

        static string F(float v) { return v.ToString("F1", CultureInfo.InvariantCulture); }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (_ui != null && _pinKey.Length > 0) _ui.SetPin(_pinKey, "", Vector2.zero, false);
            Steam15GearMeshes.Clear();   // the meshes belong to no scene: none leaks from visit to visit
        }

        // ------------------------------------------------------------------ the machine's look

        /// <summary>The machine when no round is on: running slowly with every gear in once a round has been finished today, otherwise stopped with three gears and a red lamp.</summary>
        void IdleLook()
        {
            if (_world == null) return;
            if (_world.Frame != null) { var show = _world.Frame.GetComponent<Steam15GearShow>(); if (show != null) show.Clear(); }   // ART-G: back to the six-gear machine
            bool done = Steam15GearRules.DoneToday(Blob, Today);
            _world.Turner.Show(done ? Steam15GearWorld.TeethRow.Length : 3);
            _world.Turner.Run(done, 10f);
            _world.SetLamp(done);
        }

        void UpdateTick()
        {
            if (Time.unscaledTime < _nextTick) return;
            _nextTick = Time.unscaledTime + 2f;
            var board = GameObject.Find("Noticeboard"); if (board == null) return;   // the board exists only with the text switch on
            bool done = Steam15GearRules.DoneToday(Blob, Today);
            bool has = board.transform.Find("DoneMark0") != null;
            if (_tickKnown && done == _tickDone && has == done) return;
            Steam15GearMeshes.BoardMark(board.transform, 0, done, _set != null ? _set.plain : null);   // ACT2: the town joins its board boxes into one mesh, so a done activity gets its own green mark
            _tickKnown = true; _tickDone = done;
            Debug.Log("S15G_TICK done=" + (done ? 1 : 0));
        }

        // ------------------------------------------------------------------ every frame

        void Update()
        {
            if (!_ready || _game == null || _game.Player == null || _game.Cam == null || _ui == null) return;
            UpdateTick();
            Vector3 pp = _game.Player.transform.position, lp = _world.LecternPos; pp.y = 0f; lp.y = 0f;
            float d = Vector3.Distance(pp, lp);
            string verb = _data.U("verb");
            if (d > Reach + 2.5f) { if (_pinKey.Length > 0) { _ui.SetPin(_pinKey, "", Vector2.zero, false); _pinKey = ""; } return; }
            if (!_game.IsFree) return;
            Vector3 sp = _game.Cam.WorldToScreenPoint(_world.LecternPos + Vector3.up * 1.9f);
            bool show = sp.z > 0f && sp.x > 100f && sp.x < Screen.width - 100f && sp.y > 60f && sp.y < Screen.height - 110f;
            bool inReach = d <= Reach;
            if (inReach) WorldInput.OfferE(Key, d, verb, new Vector2(sp.x, sp.y), false);
            _ui.SetPin(Key, inReach ? WorldInput.EText(Key, verb) : verb, sp, show);
            _pinKey = Key;
            var kb = Keyboard.current;
            if (inReach && kb != null && kb.eKey.wasPressedThisFrame && WorldInput.EWins(Key)) OpenStart();
        }

        // ------------------------------------------------------------------ the cards (the cafe's pattern)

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
            _ui.CardLow = true;   // ART-A: the card sits in the lower third, so the gear board it asks about stays in view
            _ui.OpenDialog(Ui12.Sentence(who), Ui12.Question(line), Ui12.Question(sub), l, null, false, bs.Count >= 4 ? 780f : 0f, 0, true);   // ACT2: fit = no text runs under the buttons
            if (_inRound && Steam15Frame.Gear && _world != null && _world.Frame != null)   // ART-G: the whole machine board, square-on above the card
                Steam15Frame.Show(new Steam15Frame.View(_world.Frame.TransformPoint(0f, 2.345f, 0f), _world.Frame.forward, 3.6f, 2.09f, 6.9f), _ui, _game);
            if (Test) Debug.Log("WT_WORLD_BUTTONS " + _ui.ButtonCentres());
        }

        int Level { get { return _levelOverride > 0 ? _levelOverride : Steam15GearRules.LevelOf(Blob); } }

        void OpenStart()
        {
            if (_game == null || _ui == null || !_game.IsFree || _inRound || !_ready) return;
            _game.Player.StopWalking(); _game.Player.Face(_world.LecternPos);
            GearState st = Steam15GearSave.Read(Blob);
            bool pays = Steam15GearRules.PaysToday(st, Today);
            string sub = _data.U("start_sub") + "\n" + (pays ? _data.U("pays_today", st.Day == Today ? st.DayRounds : 0, Steam15GearRules.CoinRoundsPerDay, st.Stars) : _data.U("no_coins"));
            Card(_data.U("name"), _data.U("start_line"), sub, new List<Btn>
            {
                new Btn(_data.U("calm"), () => BeginRound(true)),
                new Btn(_data.U("timed"), () => BeginRound(false)),
                new Btn(_data.U("notnow"), null, true)
            });
            Debug.Log("S15G_START_CARD");
        }

        void BeginRound(bool calm)
        {
            GearState st = Steam15GearSave.Read(Blob); st.Calm = calm; Steam15GearSave.Write(Blob, st); SaveNow();
            _calm = calm; _answers = _firstTry = _hinted = _coins = 0; _job = -1;
            if (s_Seed == 0) s_Seed = SessionSeed.Start;
            _round = Steam15GearRules.MakeRound(_data, Level, ++s_Seed + st.Rounds * 7, s_Last);
            s_Last.Clear(); foreach (GearQuestion q in _round) s_Last.Add(q.id);
            _inRound = true; _roundStart = Time.realtimeSinceStartup;
            _world.Turner.Show(0); _world.Turner.Run(false); _world.SetLamp(false);
            Debug.Log("S15G_ROUND_START calm=" + (calm ? 1 : 0) + " level=" + Level + " jobs=" + _round.Count + " pays=" + (Steam15GearRules.PaysToday(st, Today) ? 1 : 0));
            NextJob();
        }

        string Clock()
        {
            int s = Mathf.Max(0, (int)(Time.realtimeSinceStartup - _roundStart));
            return (s / 60).ToString(CultureInfo.InvariantCulture) + ":" + (s % 60).ToString("00", CultureInfo.InvariantCulture);
        }

        string JobLine() { return _data.U("job", _job + 1, _round.Count) + (_calm ? "" : "  " + Clock()); }

        void NextJob()
        {
            _job++;
            if (_round == null || _job >= _round.Count) { FinishRound(); return; }
            GearQuestion q = _round[_job];
            Debug.Log("S15G_JOB n=" + (_job + 1) + " id=" + q.id + " kind=" + q.kind + " level=" + q.level);
            Steam15GearShow.Present(_world, q, false);   // ART-G: only what the question states
            Ask(q, AnswerOrder.Seed(q.id, s_Seed + _job * 31 + Steam15GearSave.Read(Blob).Rounds * 131, 100 + _job * 13 + (s_Seed % 7)), (ft, h) =>   // ART-H
            {
                _answers++; if (ft) _firstTry++; if (h) _hinted++;
                _coins += Steam15GearRules.AnswerCoins(ft, h);
                _world.Turner.Show(_job + 1); _world.Turner.Run(true, 14f);
                WorldTour.Game.Audio.Snd.After("brass.gear", 0.4f);
                Steam15GearShow.Present(_world, q, true);   // ART-G: the true result
                Debug.Log("S15G_ANSWER ok=1 first=" + (ft ? 1 : 0) + " hinted=" + (h ? 1 : 0) + " pending=" + _coins + " installed=" + (_job + 1));
                if (_job + 1 >= _round.Count) { NextJob(); return; }
                CardKeys.StayOnEscape();   // CR1: Escape on "good" was "later", which drops the round's coins
                TapHold.Hold(Ui12.Sentence(_data.U("later")), Time.unscaledTime);   // CR2
                Card(_data.U("name"), _data.U("good"), JobLine(), new List<Btn> { new Btn(_data.U("ok"), NextJob), new Btn(_data.U("later"), LeaveRound, true) });
            });
        }

        /// <summary>One question with its choices, a hint button (two hints), a wrong choice goes away. done(firstTry, hinted): hinted means a hint was used and there was no wrong try.</summary>
        void Ask(GearQuestion q, int shuffleSeed, Action<bool, bool> done)
        {
            bool wrong = false; int hintLevel = 0; string right = q.answerValue;
            List<string> order = Steam15GearRules.Shuffled(q, shuffleSeed);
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
                    bs.Add(new Btn(_data.Label(q, cap), () =>
                    {
                        if (Steam15GearMath.Same(cap, right)) { if (_ui != null) _ui.Cheer(true); done(!wrong && hintLevel == 0, !wrong && hintLevel > 0); }
                        else { WorldTour.Game.Audio.Snd.Answer(false); wrong = true; removed.Add(cap); note = "\n" + _data.U("try_again"); Debug.Log("S15G_ANSWER ok=0"); show(); }
                    }));
                }
                if (hintLevel < 2) bs.Add(new Btn(hintLevel == 0 ? _data.U("hint") : _data.U("hint_more"), () =>
                {
                    hintLevel++; hintText = "\n" + (hintLevel == 1 ? q.hint1 : q.hint2); note = ""; Debug.Log("S15G_HINT n=" + hintLevel); show();
                }, true));
                CardKeys.StayOnEscape();   // CR1
                Card(_data.U("name"), q.text, JobLine() + hintText + note, bs);
                if (Test)
                {
                    int idx = order.IndexOf(right); string lab = Ui12.Sentence(_data.Label(q, right));
                    Debug.Log("S15G_Q id=" + q.id + " right=" + CountBefore(order, removed, idx) + " label=" + lab.Replace(' ', '_') + " n=" + (order.Count - removed.Count));
                }
            };
            show();
        }

        /// <summary>The place of the right choice among the choices still on the card (removed ones are gone), for the browser test that clicks by index.</summary>
        static int CountBefore(List<string> order, HashSet<string> removed, int idx)
        {
            int n = 0; for (int i = 0; i < idx; i++) if (!removed.Contains(order[i])) n++;
            return n;
        }

        void LeaveRound()
        {
            _inRound = false; _round = null;
            Debug.Log("S15G_LATER answers=" + _answers);
            IdleLook();
        }

        void FinishRound()
        {
            SaveBlob blob = Blob; GearState st = Steam15GearSave.Read(blob); string today = Today;
            bool pays = Steam15GearRules.PaysToday(st, today);
            int stars = Steam15GearRules.StarsFor(_answers, _firstTry, _hinted);
            int paid = Steam15GearRules.Finish(blob, st, today, _coins, stars);
            st.Calm = _calm; Steam15GearSave.Write(blob, st); SaveNow();
            _inRound = false;
            _world.Turner.Show(Steam15GearWorld.TeethRow.Length); _world.Turner.Run(true, 16f); _world.SetLamp(true);
            WorldTour.Game.Audio.Snd.After("job.done", 0.7f);
            string time = _data.U("done_time", Clock());
            Debug.Log("S15G_DONE stars=" + stars + " paid=" + paid + " answers=" + _answers + " first=" + _firstTry + " hinted=" + _hinted + " pays=" + (pays ? 1 : 0) + " dayRounds=" + st.DayRounds + " dayCoins=" + st.DayCoins + " coins=" + (blob != null ? blob.Fans.Coins : 0));
            string sub = _data.U("done_stars", stars) + "\n" + (pays ? _data.U("done_coins", paid) : _data.U("no_coins")) + (_calm ? "" : "\n" + time);
            _nextTick = 0f; UpdateTick();
            Card(_data.U("name"), _data.U("done_line"), sub, new List<Btn> { new Btn(_data.U("ok"), () => { IdleLook(); }) });
        }

        static void SaveNow()
        {
            if (Boot.Store != null) Boot.Store.Save();
            var g = WorldGame.Instance; if (g != null) g.FlushWorld();
        }

        // ------------------------------------------------------------------ test hook

        /// <summary>wt_test only (through Steam15Host.Go "gear:..."): "gear:near" puts her 1.6 m east of the lectern, "gear:state" logs the state, "gear:gears" logs the gear angles, "gear:day:YYYY-MM-DD" sets today's date for the cap, "gear:level:N" sets the level,
        /// "gear:close" closes the card, "gear:board" puts her at the noticeboard (to see the tick).</summary>
        public static void Command(string cmd)
        {
            var t = Instance; var g = WorldGame.Instance;
            if (t == null || !t._ready || g == null || g.Player == null) { Debug.Log("S15G_CMD none " + cmd); return; }
            if (cmd == "gear:near")
            {
                Vector3 p = t._world.LecternPos + new Vector3(1.6f, 0f, 0f); p.y = 0f; g.Player.Place(p);
                Debug.Log("S15G_NEAR " + F(p.x) + " " + F(p.z)); return;
            }
            if (cmd == "gear:state")
            {
                GearState st = Steam15GearSave.Read(Blob);
                Debug.Log("S15G_STATE ready=1 round=" + (t._inRound ? 1 : 0) + " job=" + (t._job + 1) + " shown=" + t._world.Turner.Shown + " running=" + (t._world.Turner.Running ? 1 : 0) + " free=" + (g.IsFree ? 1 : 0) +
                          " coins=" + (Blob != null ? Blob.Fans.Coins : 0) + " day=" + st.Day + " dayRounds=" + st.DayRounds + " dayCoins=" + st.DayCoins + " stars=" + st.Stars + " rounds=" + st.Rounds + " tick=" + (Steam15GearRules.DoneToday(Blob, t.Today) ? 1 : 0) +
                          " level=" + t.Level + " row=" + F(t._world.RowLength));
                return;
            }
            if (cmd == "gear:gears")
            {
                var sb = new System.Text.StringBuilder();
                for (int i = 0; i < Steam15GearWorld.TeethRow.Length; i++) sb.Append(t._world.Turner.AngleOf(i).ToString("F1", CultureInfo.InvariantCulture)).Append(i < Steam15GearWorld.TeethRow.Length - 1 ? "," : "");
                Debug.Log("S15G_GEARS shown=" + t._world.Turner.Shown + " running=" + (t._world.Turner.Running ? 1 : 0) + " angles=" + sb); return;
            }
            if (cmd.StartsWith("gear:day:", StringComparison.Ordinal)) { t._dayOverride = cmd.Substring(9); Debug.Log("S15G_DAY " + t._dayOverride); t.IdleLook(); t._nextTick = 0f; return; }
            if (cmd.StartsWith("gear:level:", StringComparison.Ordinal)) { int n; if (int.TryParse(cmd.Substring(11), out n)) t._levelOverride = Mathf.Clamp(n, 0, 3); Debug.Log("S15G_LEVEL " + t._levelOverride); return; }
            if (cmd == "gear:close") { if (t._ui != null) t._ui.CloseDialog(); g.EndCard(); return; }
            if (cmd == "gear:board")
            {
                var b = GameObject.Find("Noticeboard"); if (b == null) { Debug.Log("S15G_CMD no board"); return; }
                Vector3 p = b.transform.position + b.transform.rotation * new Vector3(0f, 0f, -1.8f); p.y = 0f; g.Player.Place(p); Debug.Log("S15G_NEAR board " + F(p.x) + " " + F(p.z)); return;
            }
            Debug.Log("S15G_CMD unknown " + cmd);
        }
    }
}
