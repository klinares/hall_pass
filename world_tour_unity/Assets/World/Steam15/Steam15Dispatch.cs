using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using WorldTour.Game.Util;
using WorldTour.World.Gameplay;

namespace WorldTour.World.Steam15
{
    /// <summary>
    /// STEAM15M3 (Stage 15D box 3): THE STATION DISPATCHER SWITCH, shaped like <see cref="Steam15GearSwitch"/>. The activity (the desk on the station platform, its clock, board and questions, the noticeboard's second tick) exists only while this is on: the build says so
    /// (BuildWeb.Steam15DispatchDefault, or -steam15dispatch on|off for one build: the <see cref="Steam15Set"/> carries it and carries the data file) or, for tests, the page has wt_test and steam15dispatch=on in its URL. Default off: the place is then exactly as it was.
    /// </summary>
    public static class Steam15DispatchSwitch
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
                if (s_Data == null) foreach (Steam15Set s in Resources.FindObjectsOfTypeAll<Steam15Set>()) if (s != null && s.dispatchData != null) { s_Data = s.dispatchData; break; }
                return s_Data;
            }
        }

        static bool Compute()
        {
            if (Application.isEditor) return false;
            foreach (Steam15Set s in Resources.FindObjectsOfTypeAll<Steam15Set>()) if (s != null && s.dispatch) return true;
            string u = Application.absoluteURL ?? "";
            return u.IndexOf("wt_test", StringComparison.OrdinalIgnoreCase) >= 0 && u.IndexOf("steam15dispatch=on", StringComparison.OrdinalIgnoreCase) >= 0;
        }
    }

    /// <summary>
    /// STEAM15M3 (Stage 15D box 3): the STATION DISPATCHER, an activity on the central platform of Brasswick's station hall (3 to 5 minutes, calm mode, coins at the end, no fail state). At the dispatcher's desk E opens a round of 6 jobs: reading the clock (add and elapsed time),
    /// reading the departures board, distance = speed x time, and which platform is free. A right answer sends a train: the locomotive puffs out steam, the clock and the lamps show the question's own times. The flow, the cards, the coins (2 / 1 / 0, star bonus 5/10/15, 3 paid rounds a day, cap 90)
    /// and the optional save key (<c>dispatch15</c>) are the shared <see cref="Steam15ActBase"/>. Every word a child reads comes from the data file as a [bracket] placeholder until CONTENT_15 part 3 is accepted. Test hook: "dispatch:..." (see <see cref="Command"/>).
    /// </summary>
    public sealed class Steam15Dispatch : Steam15ActBase
    {
        public static Steam15Dispatch Instance { get; private set; }
        public const string Key = "s15_dispatch";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetInstance() { Instance = null; }

        public static void Create() { if (Instance != null) return; Instance = Make<Steam15Dispatch>("Steam15Dispatch"); }

        /// <summary>The noticeboard's line for the dispatcher: a tick when a round was finished today.</summary>
        public static string TickText() { return TickFor(Steam15DispatchSwitch.On, ActRules.DispatchKey); }

        protected override string Tag { get { return "S15D"; } }
        protected override string Prefix { get { return "dispatch"; } }
        protected override string SaveKey { get { return ActRules.DispatchKey; } }
        protected override string EKey { get { return Key; } }
        protected override string TickName { get { return "Tick1"; } }
        protected override string[] Sequence { get { return Steam15DispatchMath.Sequence; } }
        protected override TextAsset DataAsset { get { return Steam15DispatchSwitch.Data; } }
        protected override ActData ParseData(string text) { return Steam15DispatchMath.Parse(text); }
        protected override Vector3 TriggerPos { get { return _world != null ? _world.DeskPos : Vector3.zero; } }

        Steam15DispatchWorld _world;
        int _sent;

        protected override bool BuildWorld(Transform root, Material plain, Steam15Place place) { _world = Steam15DispatchWorld.Build(root, plain, place); return _world != null; }

        protected override string ReadyInfo() { return " clock=" + _world.ClockMinutes + " chimney=" + F(_world.ChimneyPos.x) + "," + F(_world.ChimneyPos.y) + "," + F(_world.ChimneyPos.z); }

        /// <summary>When no round is on, the clock shows the real time of day and every platform lamp is green.</summary>
        protected override void IdleLook(bool done)
        {
            if (_world == null) return;
            DateTime n = DateTime.Now; _world.SetClock(n.Hour * 60 + n.Minute); _world.SetLamps(null, 4);
        }

        protected override void RoundStarted() { _sent = 0; }

        /// <summary>ART-G: the departures board and the station clock together, square-on from the side she stands on.</summary>
        protected override bool FrameView(out Steam15Frame.View view)
        {
            view = default(Steam15Frame.View);
            if (!Steam15Frame.Dispatch || _world == null || _world.Desk == null) return false;
            view = new Steam15Frame.View(_world.Desk.TransformPoint(0f, 2.04f, 0f), -_world.Desk.forward, 2.15f, 1.0f, 7f);
            return true;
        }

        protected override void JobShown(ActQuestion q, int index)
        {
            int m = Steam15DispatchMath.ShownMinutes(q); if (m >= 0) _world.SetClock(m);
            List<int> busy = Steam15DispatchMath.BusyAt(q);
            int platforms = 4; if (q.calc != null && q.calc["platforms"] != null) platforms = Mathf.Clamp(q.calc["platforms"].Int, 2, 4);
            _world.SetLamps(q.kind == "platform" ? busy : null, q.kind == "platform" ? platforms : 4);
            _asked = q;
            if (NeutralLamps && q.kind == "platform") _world.SetWaiting(platforms);   // ART-G: red and green lamps are the answer, so they come after it
        }

        protected override void JobRight(int index, int total)
        {
            _sent++; _world.Depart();
            if (NeutralLamps && _asked != null && _asked.kind == "platform")
            {
                var pc = _asked.calc != null ? _asked.calc["platforms"] : null;
                _world.SetLamps(Steam15DispatchMath.BusyAt(_asked), pc != null ? Mathf.Clamp((int)pc.Number, 2, 4) : 4);
            }
        }
        /// <summary>ART-G switch: a platform question's lamps stay one colour until she has answered. False = red and green with the question, as before.</summary>
        public static bool NeutralLamps = true;
        ActQuestion _asked;

        // BUILD25: when the 6th job is a platform question the round ends at once, so its red and green lamps stay on under the done card (OK sets every lamp green again, IdleLook)
        protected override void RoundFinished(int stars, bool pays) { if (!(NeutralLamps && _asked != null && _asked.kind == "platform")) _world.SetLamps(null, 4); }

        protected override string ExtraState() { return " sent=" + _sent + " clock=" + (_world != null ? _world.ClockMinutes : -1) + " puffs=" + (_world != null ? _world.Puffs.Fired : 0) + " lamps=" + Lamps(); }

        string Lamps() { var sb = new System.Text.StringBuilder(); for (int i = 0; i < 4; i++) sb.Append(_world.LampBusy(i) ? 'r' : 'g'); return sb.ToString(); }

        protected override bool ExtraCommand(string verb)
        {
            if (verb == "puff") { _world.Depart(); Log("PUFF fired=" + _world.Puffs.Fired + " visible=" + _world.Puffs.VisibleCount); return true; }
            if (verb == "puffs") { Log("PUFFS fired=" + _world.Puffs.Fired + " visible=" + _world.Puffs.VisibleCount + " active=" + (_world.Puffs.Active ? 1 : 0)); return true; }
            return false;
        }

        /// <summary>wt_test only (through Steam15Host.Go "dispatch:..."): near, state, day:YYYY-MM-DD, level:N, close, board (see the base), puff (send a train), puffs (log the puffs).</summary>
        public static void Command(string cmd)
        {
            var t = Instance; if (t == null) { Debug.Log("S15D_CMD none " + cmd); return; }
            t.RunCommand(cmd);
        }
    }
}
