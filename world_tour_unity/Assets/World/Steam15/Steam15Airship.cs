using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using WorldTour.Core.Progress;
using WorldTour.Core.Shows;
using WorldTour.Game.Util;
using WorldTour.World.Gameplay;

namespace WorldTour.World.Steam15
{
    /// <summary>
    /// STEAM15M4 (Stage 15D box 4): THE AIRSHIP RUN SWITCH, shaped like <see cref="Steam15GearSwitch"/> and <see cref="Steam15DispatchSwitch"/>. The activity (the chart board on the dock, the airship, its flight and questions, the noticeboard's third tick) exists only while this is on: the build says so
    /// (BuildWeb.Steam15AirshipDefault, or -steam15airship on|off for one build: the <see cref="Steam15Set"/> carries it and the data file) or, for tests, the page has wt_test and steam15airship=on in its URL. Default off: the place is then exactly as it was.
    /// </summary>
    public static class Steam15AirshipSwitch
    {
        static int s_State;   // 0 unknown, 1 off, 2 on
        static TextAsset s_Data;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { s_State = 0; s_Data = null; }

        public static bool On { get { if (s_State == 0) s_State = Compute() ? 2 : 1; return s_State == 2; } }
        public static void Use(bool on) { s_State = on ? 2 : 1; }

        public static TextAsset Data
        {
            get
            {
                if (s_Data == null) foreach (Steam15Set s in Resources.FindObjectsOfTypeAll<Steam15Set>()) if (s != null && s.airshipData != null) { s_Data = s.airshipData; break; }
                return s_Data;
            }
        }

        static bool Compute()
        {
            if (Application.isEditor) return false;
            foreach (Steam15Set s in Resources.FindObjectsOfTypeAll<Steam15Set>()) if (s != null && s.airship) return true;
            string u = Application.absoluteURL ?? "";
            return u.IndexOf("wt_test", StringComparison.OrdinalIgnoreCase) >= 0 && u.IndexOf("steam15airship=on", StringComparison.OrdinalIgnoreCase) >= 0;
        }
    }

    /// <summary>
    /// STEAM15M4 (Stage 15D box 4): the AIRSHIP RUN, an activity at the dock of Brasswick (3 to 5 minutes, calm mode, coins at the end, no fail state). At the chart board E opens a round: the airship flies a short loop over the city on rails (she steers left and right to collect brass tokens, 8 along the loop), then 5 chart jobs
    /// (compass directions, grid coordinates, map scale, reading a route) pick the way home; the board shows each question's own map. The flow, the cards, the coins (2 / 1 / 0, star bonus 5/10/15, 3 paid rounds a day, at most 50 a day (ACT2), here with up to 4 token coins counted inside the same cap) and the optional save key (<c>airship15</c>)
    /// are the shared <see cref="Steam15ActBase"/>. The Brasswick day pass (30 coins, once a day, outside the caps) is paid when the gear works, the dispatcher and the airship are all done the same day, whichever is last (this class looks for it, as it also holds the pass day in its save key).
    /// Every word a child reads is a [bracket] placeholder in the data until CONTENT_15 part 4 is accepted. Test hook: "airship:..." (see <see cref="Command"/>).
    /// </summary>
    public sealed class Steam15Airship : Steam15ActBase
    {
        public static Steam15Airship Instance { get; private set; }
        public const string Key = "s15_airship";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetInstance() { Instance = null; }

        public static void Create() { if (Instance != null) return; Instance = Make<Steam15Airship>("Steam15Airship"); }

        /// <summary>The noticeboard's line for the airship run: a tick when a round was finished today.</summary>
        public static string TickText() { return TickFor(Steam15AirshipSwitch.On, ActRules.AirshipKey); }

        /// <summary>ACT2: the noticeboard card's last line: the "Brasswick day pass" words once the pass was earned today, else nothing. Only the Airship Run can ever show it (it needs all three activities done).</summary>
        public static string PassLine()
        {
            var t = Instance; if (t == null || !Steam15AirshipSwitch.On || t.Data == null || Blob == null) return "";
            return ActSave.Read(Blob, ActRules.AirshipKey).Pass == t.Today ? t.Data.U("board_pass", ActRules.PassCoins) : "";
        }

        protected override string Tag { get { return "S15A"; } }
        protected override string Prefix { get { return "airship"; } }
        protected override string SaveKey { get { return ActRules.AirshipKey; } }
        protected override string EKey { get { return Key; } }
        protected override string TickName { get { return "Tick2"; } }
        protected override string[] Sequence { get { return Steam15AirshipMath.Sequence; } }
        protected override TextAsset DataAsset { get { return Steam15AirshipSwitch.Data; } }
        protected override ActData ParseData(string text) { return Steam15AirshipMath.Parse(text); }
        protected override Vector3 TriggerPos { get { return _world != null ? _world.BoardPos : Vector3.zero; } }

        Steam15AirshipWorld _world;
        int _tokens, _flights; bool _auto; float _warp = 1f, _nextPass;

        protected override bool BuildWorld(Transform root, Material plain, Steam15Place place) { _world = Steam15AirshipWorld.Build(root, plain, place); return _world != null; }

        protected override string ReadyInfo() { return " loop=" + F(Steam15AirshipPath.Length) + " tokens=" + Steam15AirshipPath.TokenAt.Length; }

        protected override void IdleLook(bool done) { if (_world != null) _world.ShowQuestion(null); }

        protected override void RoundStarted() { _tokens = 0; }

        /// <summary>ART-G: the chart, square-on from the west (its front), north up, numbers included.</summary>
        protected override bool FrameView(out Steam15Frame.View view)
        {
            view = default(Steam15Frame.View);
            if (!Steam15Frame.Airship || _world == null || _world.Board == null) return false;
            view = new Steam15Frame.View(_world.Board.TransformPoint(0f, 2.0f, 0f), -_world.Board.forward, 1.46f, 1.42f, 8f);
            return true;
        }

        /// <summary>The flight comes first: the dialog mode of the start card stays on (she is at the board, the game is paused for her), the airship leaves its mooring and the card for the first chart job follows the landing.</summary>
        protected override void BeforeJobs(Action start)
        {
            CardOpenedByActivity();
            _flights++;
            _world.Flight.Auto = _auto; _world.Flight.Warp = _warp; _world.Flight.SetHint(Data.U("flight_hint"));
            WorldTour.Game.Audio.Snd.Loop("brass.propeller", true);
            _world.Flight.Begin(Calm, (n, total) => Data.U("flight_tokens", n, total), n =>
            {
                _tokens = n;
                Card(Data.U("name"), Data.U("flight_done", n), JobWord(), new List<Btn> { new Btn(Data.U("ok"), start) });
            });
        }

        string JobWord() { return Data.U("job", 1, Steam15AirshipMath.Sequence.Length); }

        protected override void JobShown(ActQuestion q, int index) { _asked = q; _world.ShowQuestion(q); }
        ActQuestion _asked;
        protected override void JobRight(int index, int total) { _world.ShowQuestion(_asked, true); }   // ART-G: what was asked for may now be drawn

        protected override void RoundFinished(int stars, bool pays) { _world.ShowQuestion(null); }

        /// <summary>One coin for every two tokens, at most the data's token_coin_max (4); it is counted into the day cap with the answers, like the cafe's extras.</summary>
        protected override int ExtraCoins { get { return Mathf.Min(_tokens / 2, Data != null ? Data.TokenCoinMax : 4); } }

        protected override int AfterFinish(SaveBlob blob, ActState st, string today) { return ActRules.ClaimPass(blob, st, today); }

        protected override string ExtraState() { return " tokens=" + _tokens + " flights=" + _flights + " flying=" + (_world != null && _world.Flight.Flying ? 1 : 0) + " lat=" + F(_world != null ? _world.Flight.Lat : 0f) + " s=" + F(_world != null ? _world.Flight.S : 0f) + " marks=" + (_world != null ? _world.ShownMarks : 0) + " bars=" + (_world != null ? _world.ShownBars : 0) + " auto=" + (_auto ? 1 : 0); }

        float _nextSticker; bool _stickerKnown, _stickerOn;

        /// <summary>ACT2: the "Brasswick day pass" sticker on the noticeboard: a gold badge (own meshes plus one small text) that stays on the board for the day the pass was earned and goes away the next day.</summary>
        void UpdateSticker()
        {
            if (Time.unscaledTime < _nextSticker) return;
            _nextSticker = Time.unscaledTime + 2f;
            var board = GameObject.Find("Noticeboard"); if (board == null || Blob == null || Data == null) return;
            bool on = ActSave.Read(Blob, SaveKey).Pass == Today;
            Transform have = board.transform.Find("PassSticker");
            if (_stickerKnown && on == _stickerOn && (have != null) == on) return;
            _stickerKnown = true; _stickerOn = on;
            if (!on) { if (have != null) UnityEngine.Object.Destroy(have.gameObject); return; }
            if (have != null) return;
            var s = new GameObject("PassSticker").transform; s.SetParent(board.transform, false);
            s.localPosition = Steam15Town.PassTagAt; s.localRotation = Quaternion.Euler(0f, 0f, 11f);   // ARTC: clear of the third row
            Steam15ActKit k = new Steam15ActKit(Set != null ? Set.plain : null);
            var rim = k.Rod(s, "Rim", Vector3.zero, new Vector3(0.46f, 0.01f, 0.46f) * Steam15Town.PassTagScale, new Color(0.62f, 0.42f, 0.10f)); rim.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var disc = k.Rod(s, "Disc", new Vector3(0f, 0f, -0.006f), new Vector3(0.42f, 0.01f, 0.42f) * Steam15Town.PassTagScale, Steam15ActKit.Gold); disc.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var t = new GameObject("PassText"); t.transform.SetParent(s, false); t.transform.localPosition = new Vector3(0f, 0f, -0.015f); t.transform.localRotation = Quaternion.identity;
            var tmp = t.AddComponent<TMPro.TextMeshPro>(); tmp.text = Data.U("pass_sticker"); tmp.enableAutoSizing = true; tmp.fontSizeMin = 0.3f; tmp.fontSizeMax = 1.6f;
            tmp.alignment = TMPro.TextAlignmentOptions.Center; tmp.color = new Color32(0x3b, 0x28, 0x18, 255); tmp.rectTransform.sizeDelta = new Vector2(0.34f, 0.3f) * Steam15Town.PassTagScale;
            Log("STICKER on=1");
        }

        protected override void Update()
        {
            base.Update();
            UpdateSticker();
            if (!Ready || Game == null || InRound || !Game.IsFree || Time.unscaledTime < _nextPass) return;
            _nextPass = Time.unscaledTime + 2f;
            var blob = Blob; if (blob == null) return;
            ActState st = ActSave.Read(blob, SaveKey);
            int bonus = ActRules.ClaimPass(blob, st, Today);
            if (bonus <= 0) return;
            ActSave.Write(blob, SaveKey, st); SaveNow();
            Log("PASS bonus=" + bonus + " coins=" + blob.Fans.Coins);
            Card(Data.U("name"), Data.U("pass_line", bonus), "", new List<Btn> { new Btn(Data.U("ok"), null) });
        }

        protected override bool ExtraCommand(string verb)
        {
            if (verb == "fakepass") { var blob = Blob; if (blob != null) { ActState st = ActSave.Read(blob, SaveKey); st.Pass = Today; ActSave.Write(blob, SaveKey, st); _nextSticker = 0f; Log("FAKEPASS day=" + Today + " (test only: the sticker and the board line, no coins)"); } return true; }
            if (verb == "passstate") { var blob = Blob; Log("PASSSTATE pass=" + (blob != null ? ActSave.Read(blob, SaveKey).Pass : "") + " sticker=" + (GameObject.Find("Noticeboard") != null && GameObject.Find("Noticeboard").transform.Find("PassSticker") != null ? 1 : 0) + " line=" + PassLine().Length); return true; }
            if (verb == "auto") { _auto = !_auto; Log("AUTO " + (_auto ? 1 : 0)); return true; }
            if (verb.StartsWith("warp:", StringComparison.Ordinal)) { float w; if (float.TryParse(verb.Substring(5), NumberStyles.Float, CultureInfo.InvariantCulture, out w)) _warp = Mathf.Clamp(w, 0.5f, 20f); Log("WARP " + F(_warp)); return true; }
            if (verb.StartsWith("steer:", StringComparison.Ordinal)) { int d; if (int.TryParse(verb.Substring(6), out d)) _world.Flight.InjectSteer(d); Log("STEER " + d); return true; }
            if (verb == "flight") { Log("FLIGHT flying=" + (_world.Flight.Flying ? 1 : 0) + " s=" + F(_world.Flight.S) + " lat=" + F(_world.Flight.Lat) + " tokens=" + _world.Flight.Tokens + " ship=" + F(_world.Ship.position.x) + "," + F(_world.Ship.position.y) + "," + F(_world.Ship.position.z)); return true; }
            return false;
        }

        Transform Ship { get { return _world.Ship; } }

        /// <summary>wt_test only (through Steam15Host.Go "airship:..."): near, state, day:YYYY-MM-DD, level:N, close, board (see the base), auto (toggle the autopilot for the next flight), warp:N (flight time runs N times faster), steer:-1|0|1 (hold left, none, right), flight (log the flight).</summary>
        public static void Command(string cmd)
        {
            var t = Instance; if (t == null) { Debug.Log("S15A_CMD none " + cmd); return; }
            t.RunCommand(cmd);
        }
    }
}
