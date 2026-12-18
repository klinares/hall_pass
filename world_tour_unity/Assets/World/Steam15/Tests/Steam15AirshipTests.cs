using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using WorldTour.Core.Data;
using WorldTour.Core.Maths.Gen;
using WorldTour.Core.Progress;

namespace WorldTour.World.Steam15.Tests
{
    /// <summary>
    /// Stage 15D box 4 (STEAM15M4): the Airship Run in edit mode. The map arithmetic is the C# twin of check15m4.py (every answer of the data file is recomputed from its calc); the flight path is pure geometry (a closed loop clear of the roofs, 8 tokens a steady autopilot collects, the steering stays within its lanes);
    /// the shared rules (ActRules) with the airship's token coins inside the day cap; the data holds only [bracket] placeholders; the board builds, shows a question's own map and frees its meshes; the switch is off by default.
    /// </summary>
    public class Steam15AirshipTests
    {
        static string DataPath { get { return Path.Combine(Application.dataPath, "World/Steam15/Data/steam15_airship.json"); } }
        static ActData Load() { return Steam15AirshipMath.Parse(File.ReadAllText(DataPath)); }
        static SaveBlob Fresh() { return SaveBlob.Defaults("2030-01-01"); }
        static ActQuestion Q(string json, int level = 1)
        {
            JsonValue v; StrictJsonException e; Assert.IsTrue(StrictJson.TryParse(json, out v, out e), "json");
            return new ActQuestion { id = "t", kind = "t", calc = v, level = level };
        }

        [TearDown] public void Reset() { Steam15AirshipSwitch.Use(false); Steam15ActKit.Clear(); Steam15GearMeshes.Clear(); }

        [Test] public void Switch_IsOffByDefault_AndTheTickIsEmptyWhileItIsOff()
        {
            Assert.IsFalse(Steam15AirshipSwitch.On); Assert.AreEqual("not yet: ", Steam15Airship.TickText());
            Steam15AirshipSwitch.Use(true); Assert.IsTrue(Steam15AirshipSwitch.On); Steam15AirshipSwitch.Use(false); Assert.IsFalse(Steam15AirshipSwitch.On);
        }

        [Test] public void Compute_EveryOp_GivesTheRightAnswer()
        {
            Assert.AreEqual("e", Steam15AirshipMath.Compute(Q("{\"op\":\"dir_to\",\"from\":[2,4],\"to\":[7,4]}")));
            Assert.AreEqual("ne", Steam15AirshipMath.Compute(Q("{\"op\":\"dir_to\",\"from\":[1,2],\"to\":[5,6]}")));
            Assert.AreEqual("sw", Steam15AirshipMath.Compute(Q("{\"op\":\"dir_back\",\"from\":[3,3],\"to\":[8,8]}")));
            Assert.AreEqual("w", Steam15AirshipMath.Compute(Q("{\"op\":\"turn\",\"facing\":\"n\",\"turn\":\"left\"}")));
            Assert.AreEqual("e", Steam15AirshipMath.Compute(Q("{\"op\":\"turn\",\"facing\":\"n\",\"turn\":\"right\"}")));
            Assert.AreEqual("s", Steam15AirshipMath.Compute(Q("{\"op\":\"turn\",\"facing\":\"n\",\"turn\":\"around\"}")));
            string marks = "[[\"red\",2,3],[\"blue\",6,5]]";
            Assert.AreEqual("(6, 5)", Steam15AirshipMath.Compute(Q("{\"op\":\"coord_of\",\"marks\":" + marks + ",\"color\":\"blue\"}")));
            Assert.AreEqual("red", Steam15AirshipMath.Compute(Q("{\"op\":\"at_coord\",\"marks\":" + marks + ",\"at\":[2,3]}")));
            Assert.AreEqual("(6, 8)", Steam15AirshipMath.Compute(Q("{\"op\":\"coord_move\",\"start\":[2,3],\"east\":4,\"north\":5}")));
            Assert.AreEqual("6", Steam15AirshipMath.Compute(Q("{\"op\":\"coord_dist\",\"a\":[2,3],\"b\":[2,9]}")));
            Assert.AreEqual("30", Steam15AirshipMath.Compute(Q("{\"op\":\"scale_mul\",\"per\":10,\"squares\":\"3\"}")));
            Assert.AreEqual("50", Steam15AirshipMath.Compute(Q("{\"op\":\"scale_mul\",\"per\":20,\"squares\":\"2 1/2\"}", 3)));
            Assert.AreEqual("3", Steam15AirshipMath.Compute(Q("{\"op\":\"scale_div\",\"per\":20,\"miles\":60}")));
            Assert.AreEqual("5", Steam15AirshipMath.Compute(Q("{\"op\":\"route_len\",\"route\":[[1,1],[4,1],[4,3]]}")));
            Assert.AreEqual("220", Steam15AirshipMath.Compute(Q("{\"op\":\"route_miles\",\"per\":20,\"route\":[[1,2],[5,2],[5,6],[8,6]]}")));
            Assert.AreEqual("r_b", Steam15AirshipMath.Compute(Q("{\"op\":\"route_short\",\"routes\":[[[1,1],[1,6],[6,6],[6,4]],[[1,1],[6,1],[6,4]]]}")));
        }

        [Test] public void Compute_RefusesWhatNoChildCouldDo()
        {
            Assert.Throws<System.FormatException>(() => Steam15AirshipMath.Compute(Q("{\"op\":\"dir_to\",\"from\":[1,1],\"to\":[4,2]}")), "not a straight or diagonal line");
            Assert.Throws<System.FormatException>(() => Steam15AirshipMath.Compute(Q("{\"op\":\"coord_move\",\"start\":[8,8],\"east\":4,\"north\":1}")), "off the chart");
            Assert.Throws<System.FormatException>(() => Steam15AirshipMath.Compute(Q("{\"op\":\"coord_dist\",\"a\":[1,1],\"b\":[2,3]}")), "not on one line");
            Assert.Throws<System.FormatException>(() => Steam15AirshipMath.Compute(Q("{\"op\":\"scale_mul\",\"per\":20,\"squares\":\"2 1/2\"}", 2)), "a fraction below level 3");
            Assert.Throws<System.FormatException>(() => Steam15AirshipMath.Compute(Q("{\"op\":\"scale_div\",\"per\":20,\"miles\":50}")), "squares not whole");
            Assert.Throws<System.FormatException>(() => Steam15AirshipMath.Compute(Q("{\"op\":\"route_len\",\"route\":[[1,1],[3,3]]}")), "a leg not straight");
            Assert.Throws<System.FormatException>(() => Steam15AirshipMath.Compute(Q("{\"op\":\"route_short\",\"routes\":[[[1,1],[3,1]],[[1,1],[1,3],[3,3]]]}")), "routes with different ends");
            Assert.Throws<System.FormatException>(() => Steam15AirshipMath.Compute(Q("{\"op\":\"coord_of\",\"marks\":[[\"red\",2,3],[\"blue\",2,3]],\"color\":\"red\"}")), "two markers on one point");
            Assert.Throws<System.FormatException>(() => Steam15AirshipMath.Compute(Q("{\"op\":\"nonsense\"}")));
        }

        [Test] public void Data_ReadsWithNoProblem_25Questions_FourKinds()
        {
            ActData d = Load(); Assert.AreEqual(0, d.Problems.Count, string.Join("; ", d.Problems)); Assert.AreEqual(25, d.Questions.Count);
            var kinds = new HashSet<string>(); foreach (ActQuestion q in d.Questions) kinds.Add(q.kind);
            CollectionAssert.AreEquivalent(new[] { "compass", "coords", "scale", "route" }, kinds);
            Assert.AreEqual(5, d.RoundJobs); Assert.AreEqual(4, d.TokenCoinMax); Assert.AreEqual(30, d.PassCoins); Assert.AreEqual(50, d.DayCoinCap);
        }

        [Test] public void Data_NoChildReadString_IsABracketPlaceholder_TheAdviserReadWording()
        {
            ActData d = Load();
            foreach (ActQuestion q in d.Questions) foreach (string s in new[] { q.text, q.hint1, q.hint2 }) Assert.IsTrue(s.Length > 0 && s.IndexOf('[') < 0 && s.IndexOf(']') < 0, q.id + ": " + s);
            foreach (var kv in d.Ui) Assert.IsTrue(kv.Value.Length > 0 && kv.Value.IndexOf('[') < 0 && kv.Value.IndexOf(']') < 0, "ui." + kv.Key + ": " + kv.Value);
            foreach (var kv in d.Words) Assert.IsTrue(kv.Value.Length > 0 && kv.Value.IndexOf('[') < 0 && kv.Value.IndexOf(']') < 0, "words." + kv.Key + ": " + kv.Value);
            StringAssert.DoesNotContain("[", d.U("name")); StringAssert.DoesNotContain("[", d.U("pass_line", 30)); StringAssert.DoesNotContain("[", d.U("flight_tokens", 3, 8));
        }

        [Test] public void MakeRound_FiveJobsInTheSetOrder_NoRepeat_SameForTheSameSeed()
        {
            ActData d = Load(); List<ActQuestion> r = ActRules.MakeRound(d, Steam15AirshipMath.Sequence, 2, 5, new List<string>());
            Assert.AreEqual(5, r.Count);
            for (int i = 0; i < 5; i++) Assert.AreEqual(Steam15AirshipMath.Sequence[i], r[i].kind);
            List<ActQuestion> again = ActRules.MakeRound(d, Steam15AirshipMath.Sequence, 2, 5, new List<string>());
            for (int i = 0; i < 5; i++) Assert.AreEqual(r[i].id, again[i].id, "same seed, same round");
            var ids = new HashSet<string>(); foreach (ActQuestion q in r) Assert.IsTrue(ids.Add(q.id), "no repeats in a round");
        }

        [Test] public void Marks_AndRoutes_ComeFromTheQuestionItself()
        {
            List<ChartMark> m = Steam15AirshipMath.Marks(Q("{\"op\":\"coord_of\",\"marks\":[[\"red\",2,3],[\"blue\",6,5]],\"color\":\"blue\"}"));
            Assert.AreEqual(2, m.Count); Assert.AreEqual("blue", m[1].Color); Assert.AreEqual(6f, m[1].X); Assert.AreEqual(5f, m[1].Y);
            Assert.AreEqual(1, Steam15AirshipMath.Marks(Q("{\"op\":\"coord_move\",\"start\":[2,3],\"east\":4,\"north\":5}")).Count);
            List<ChartMark> s = Steam15AirshipMath.Marks(Q("{\"op\":\"scale_mul\",\"per\":10,\"squares\":\"3\"}")); Assert.AreEqual(3f, s[1].X - s[0].X, 1e-4f);
            Assert.AreEqual(1, Steam15AirshipMath.Routes(Q("{\"op\":\"route_len\",\"route\":[[1,1],[4,1],[4,3]]}")).Count);
            Assert.AreEqual(2, Steam15AirshipMath.Routes(Q("{\"op\":\"route_short\",\"routes\":[[[1,1],[1,6],[6,6],[6,4]],[[1,1],[6,1],[6,4]]]}")).Count);
            Assert.AreEqual(0, Steam15AirshipMath.Routes(null).Count);
        }

        [Test] public void Coins_TheTokenCoinsAndAnswersAndBonusStayUnder50ADay_AndARoundPaysAtMost29()
        {
            int round = 5 * 2 + 4 + 15; Assert.AreEqual(29, round);
            SaveBlob b = Fresh(); var st = new ActState(); long c0 = b.Fans.Coins;
            Assert.AreEqual(29, ActRules.Finish(b, st, "2030-01-02", 10, 4, 3)); Assert.AreEqual(21, ActRules.Finish(b, st, "2030-01-02", 10, 4, 3), "cut at the day cap of 50"); Assert.AreEqual(0, ActRules.Finish(b, st, "2030-01-02", 10, 4, 3));
            Assert.AreEqual(50, st.DayCoins); Assert.AreEqual(c0 + 50, b.Fans.Coins); Assert.LessOrEqual(st.DayCoins, ActRules.DayCoinCap);
            Assert.AreEqual(0, ActRules.Finish(b, st, "2030-01-02", 10, 4, 3), "a fourth round pays stars only");
            Assert.AreEqual(2, System.Math.Min(5 / 2, 4)); Assert.AreEqual(4, System.Math.Min(8 / 2, 4));
        }

        [Test] public void Save_NothingPlayed_WritesNoKey()
        {
            SaveBlob b = Fresh(); string before = SaveJson.ToText(b); ActSave.Write(b, ActRules.AirshipKey, new ActState()); Assert.AreEqual(before, SaveJson.ToText(b));
            var st = new ActState(); ActRules.Finish(b, st, "2030-01-02", 4, 0, 1); ActSave.Write(b, ActRules.AirshipKey, st); StringAssert.Contains("airship15", SaveJson.ToText(b));
            Assert.AreEqual(st.DayCoins, ActSave.Read(SaveJson.Load(SaveJson.ToText(b), "2030-01-01").Blob, ActRules.AirshipKey).DayCoins);
        }

        // ------------------------------------------------------------------ the flight

        [Test] public void Path_IsAClosedLoop_ClearOfTheRoofs_AndAboutOneHundredAndNinetyMetres()
        {
            float L = Steam15AirshipPath.Length; Assert.Greater(L, 150f); Assert.Less(L, 260f);
            Vector3 a, fa, b, fb; Steam15AirshipPath.At(0f, out a, out fa); Steam15AirshipPath.At(L, out b, out fb); Assert.AreEqual(0f, Vector3.Distance(a, b), 0.05f, "closed");
            Assert.AreEqual(Steam15AirshipPath.Control[0].x, a.x, 0.01f);
            float lo = 1000f; for (float s = 0f; s < L; s += 1f) { Vector3 p, f; Steam15AirshipPath.At(s, out p, out f); lo = Mathf.Min(lo, p.y); Assert.AreEqual(1f, f.magnitude, 1e-3f); }
            Assert.GreaterOrEqual(lo, 8f, "never below the dock deck's mooring height");
        }

        [Test] public void Tokens_AreInOrderAlongTheLoop_InThreeLanes_AndTheAutopilotCollectsAllEightInBothModes()
        {
            Assert.AreEqual(8, Steam15AirshipPath.TokenAt.Length); Assert.AreEqual(8, Steam15AirshipPath.TokenLane.Length);
            for (int i = 1; i < 8; i++) Assert.Greater(Steam15AirshipPath.TokenAt[i], Steam15AirshipPath.TokenAt[i - 1]);
            for (int i = 1; i < 8; i++) Assert.GreaterOrEqual(Steam15AirshipPath.TokenS(i) - Steam15AirshipPath.TokenS(i - 1), 12f, "enough room to change lane (6 m a second)");
            foreach (bool calm in new[] { false, true })
            {
                float speed = Steam15AirshipPath.Length / (calm ? 50f : 40f), s = 0f, lat = 0f; var got = new bool[8]; int n = 0;
                while (s < Steam15AirshipPath.Length) { s += speed * 0.02f; lat = Steam15AirshipPath.Steer(lat, Steam15AirshipPath.AutoTarget(s, got), 0.02f); for (int i = 0; i < 8; i++) if (!got[i] && Steam15AirshipPath.Hit(s, lat, i, calm)) { got[i] = true; n++; } }
                Assert.AreEqual(8, n, calm ? "calm" : "timed");
            }
        }

        [Test] public void Steering_StaysInsideItsLanes_AndStandingStillCollectsSomeButNotAll()
        {
            float lat = 0f; for (int i = 0; i < 200; i++) lat = Steam15AirshipPath.SteerKey(lat, 1f, 0.05f); Assert.AreEqual(Steam15AirshipPath.MaxLateral, lat, 1e-4f);
            for (int i = 0; i < 200; i++) lat = Steam15AirshipPath.SteerKey(lat, -1f, 0.05f); Assert.AreEqual(-Steam15AirshipPath.MaxLateral, lat, 1e-4f);
            Assert.AreEqual(0.3f, Steam15AirshipPath.Steer(0f, 5f, 0.05f), 1e-4f);
            float speed = Steam15AirshipPath.Length / 40f, s = 0f; var got = new bool[8]; int n = 0;
            while (s < Steam15AirshipPath.Length) { s += speed * 0.02f; for (int i = 0; i < 8; i++) if (!got[i] && Steam15AirshipPath.Hit(s, 0f, i, false)) { got[i] = true; n++; } }
            Assert.Greater(n, 0); Assert.Less(n, 8, "standing in the middle collects only the middle lane: no fail state, but steering matters");
        }

        [Test] public void Hit_CalmIsWiderThanTimed()
        {
            float s = Steam15AirshipPath.TokenS(2), lat = Steam15AirshipPath.TokenLat(2);
            Assert.IsTrue(Steam15AirshipPath.Hit(s + 1.5f, lat, 2, true)); Assert.IsFalse(Steam15AirshipPath.Hit(s + 1.5f, lat, 2, false));
            Assert.IsTrue(Steam15AirshipPath.Hit(s, lat + 1.5f, 2, true)); Assert.IsFalse(Steam15AirshipPath.Hit(s, lat + 1.5f, 2, false));
        }

        // ------------------------------------------------------------------ the board and the airship

        [Test] public void World_BuildsInEditMode_ShowsAQuestionsOwnMap_AndFreesItsMeshes()
        {
            var parent = new GameObject("t").transform;
            try
            {
                Steam15AirshipWorld w = Steam15AirshipWorld.Build(parent, null, null); Assert.IsNotNull(w);
                Assert.AreEqual(8, w.Tokens.Count); Assert.IsNotNull(w.Ship); Assert.IsNotNull(w.Propeller); Assert.IsNotNull(w.Flight);
                foreach (Transform t in w.Tokens) Assert.IsFalse(t.gameObject.activeSelf, "tokens appear only in flight");
                Assert.AreEqual(0, w.ShownMarks);
                w.ShowQuestion(Q("{\"op\":\"coord_of\",\"marks\":[[\"red\",2,3],[\"blue\",6,5],[\"green\",8,1]],\"color\":\"blue\"}")); Assert.AreEqual(3, w.ShownMarks); Assert.AreEqual(0, w.ShownBars);
                w.ShowQuestion(Q("{\"op\":\"route_short\",\"routes\":[[[1,1],[1,6],[6,6],[6,4]],[[1,1],[6,1],[6,4]]]}")); Assert.AreEqual(0, w.ShownMarks); Assert.AreEqual(5, w.ShownBars);
                w.ShowQuestion(null); Assert.AreEqual(0, w.ShownBars);
                Assert.AreEqual(w.BoardPos.x, Steam15AirshipWorld.BoardSpots[0].x, 1e-4f);
                Vector3 p0; Vector3 f; p0 = Steam15AirshipPath.Ship(0f, 0f, out f); Assert.AreEqual(0f, Vector3.Distance(p0, w.Ship.position), 1e-3f, "moored at the start of the loop");
                w.FreeMeshes();
            }
            finally { Object.DestroyImmediate(parent.gameObject); }
        }

        [Test] public void Gridlocal_PutsGridPointsOnTheBoard_ZeroAtTheBottomLeft_TenAtTheTopRight()
        {
            Vector3 a = Steam15AirshipWorld.GridLocal(0f, 0f, 0f), b = Steam15AirshipWorld.GridLocal(10f, 10f, 0f);
            Assert.AreEqual(2f, b.x - a.x, 1e-4f); Assert.AreEqual(2f, b.y - a.y, 1e-4f); Assert.Less(a.x, b.x); Assert.Less(a.y, b.y);
            Assert.AreEqual(Steam15AirshipWorld.GridLocal(5f, 5f, 0f).x, (a.x + b.x) * 0.5f, 1e-4f);
        }
    }
}
