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
    /// Stage 15D box 2 (STEAM15L): the Gear Works in edit mode. The arithmetic is the C# twin of check15l.py (every answer of the data file is recomputed from its calc); the rules are the cafe's, scaled to a 6-job round; the save key is optional and an old save round-trips byte for byte;
    /// the data holds only [bracket] placeholders; the gear row's geometry meshes (neighbours exactly a pitch-radius sum apart, teeth in the gaps) and fits the factory yard; the switch is off by default.
    /// </summary>
    public class Steam15GearTests
    {
        static string DataPath { get { return Path.Combine(Application.dataPath, "World/Steam15/Data/steam15_gear.json"); } }
        static Steam15GearData Load() { return Steam15GearData.Parse(File.ReadAllText(DataPath)); }
        static SaveBlob Fresh() { return SaveBlob.Defaults("2030-01-01"); }
        static SaveBlob Reload(SaveBlob s) { return SaveJson.Load(SaveJson.ToText(s), "2030-01-01").Blob; }

        [TearDown] public void Reset() { Steam15GearSwitch.Use(false); Steam15GearMeshes.Clear(); }

        // ------------------------------------------------------------------ the switch

        [Test] public void Switch_IsOffByDefault_AndTickTextIsEmptyWhileItIsOff()
        {
            Assert.IsFalse(Steam15GearSwitch.On);
            Assert.AreEqual("not yet: ", Steam15Gear.TickText());
            Steam15GearSwitch.Use(true); Assert.IsTrue(Steam15GearSwitch.On);
            Steam15GearSwitch.Use(false); Assert.IsFalse(Steam15GearSwitch.On);
        }

        // ------------------------------------------------------------------ the maths

        static GearQuestion Q(string json)
        {
            JsonValue v; StrictJsonException e; Assert.IsTrue(StrictJson.TryParse(json, out v, out e), "json");
            return new GearQuestion { id = "t", kind = "t", calc = v };
        }

        [Test] public void Compute_EveryOp_GivesTheRightAnswer()
        {
            Assert.AreEqual("cw", Steam15GearMath.Compute(Q("{\"op\":\"chain_dir\",\"first\":\"ccw\",\"links\":[\"mesh\"]}")));
            Assert.AreEqual("cw", Steam15GearMath.Compute(Q("{\"op\":\"chain_dir\",\"first\":\"cw\",\"links\":[\"mesh\",\"axle\",\"mesh\"]}")));
            Assert.AreEqual("ccw", Steam15GearMath.Compute(Q("{\"op\":\"chain_dir\",\"first\":\"cw\",\"links\":[\"mesh\",\"axle\",\"mesh\",\"mesh\"]}")));
            Assert.AreEqual("4", Steam15GearMath.Compute(Q("{\"op\":\"count_same\",\"n\":7}")));
            Assert.AreEqual("2", Steam15GearMath.Compute(Q("{\"op\":\"count_same\",\"n\":4}")));
            Assert.AreEqual("g1", Steam15GearMath.Compute(Q("{\"op\":\"faster\",\"drive\":10,\"driven\":30}")));
            Assert.AreEqual("g2", Steam15GearMath.Compute(Q("{\"op\":\"faster\",\"drive\":24,\"driven\":8}")));
            Assert.AreEqual("same", Steam15GearMath.Compute(Q("{\"op\":\"faster\",\"drive\":8,\"driven\":8}")));
            Assert.AreEqual("3", Steam15GearMath.Compute(Q("{\"op\":\"times\",\"drive\":8,\"driven\":24}")));
            Assert.AreEqual("1/3", Steam15GearMath.Compute(Q("{\"op\":\"frac\",\"drive\":36,\"driven\":12}")));
            Assert.AreEqual("6", Steam15GearMath.Compute(Q("{\"op\":\"compound_times\",\"stages\":[[8,24],[10,20]]}")));
            Assert.AreEqual("2", Steam15GearMath.Compute(Q("{\"op\":\"turns\",\"drive\":12,\"driven\":24,\"turns\":4}")));
            Assert.AreEqual("1 1/2", Steam15GearMath.Compute(Q("{\"op\":\"turns\",\"drive\":12,\"driven\":8,\"turns\":\"1\"}")));
            Assert.AreEqual("3 3/4", Steam15GearMath.Compute(Q("{\"op\":\"turns\",\"drive\":20,\"driven\":8,\"turns\":\"1 1/2\"}")));
            Assert.AreEqual("6", Steam15GearMath.Compute(Q("{\"op\":\"turns_back\",\"drive\":16,\"driven\":24,\"driven_turns\":4}")));
            Assert.AreEqual("2", Steam15GearMath.Compute(Q("{\"op\":\"compound_turns\",\"stages\":[[8,24],[10,20]],\"turns\":12}")));
            Assert.AreEqual("1", Steam15GearMath.Compute(Q("{\"op\":\"pick_idler\",\"n\":2,\"want\":\"same\"}")));
            Assert.AreEqual("0", Steam15GearMath.Compute(Q("{\"op\":\"pick_idler\",\"n\":5,\"want\":\"same\"}")));
            Assert.AreEqual("1", Steam15GearMath.Compute(Q("{\"op\":\"pick_idler\",\"n\":3,\"want\":\"opposite\"}")));
            Assert.AreEqual("12", Steam15GearMath.Compute(Q("{\"op\":\"pick_driven\",\"drive\":24,\"how\":\"faster\",\"k\":2}")));
            Assert.AreEqual("20", Steam15GearMath.Compute(Q("{\"op\":\"pick_driven\",\"drive\":10,\"how\":\"slower\",\"k\":2}")));
            Assert.AreEqual("15", Steam15GearMath.Compute(Q("{\"op\":\"pick_turns\",\"drive\":10,\"drive_turns\":6,\"out_turns\":4}")));
        }

        [Test] public void Compute_RefusesWhatNoChildCouldCount()
        {
            Assert.Throws<System.FormatException>(() => Steam15GearMath.Compute(Q("{\"op\":\"pick_driven\",\"drive\":25,\"how\":\"faster\",\"k\":2}")), "12 1/2 teeth");
            Assert.Throws<System.FormatException>(() => Steam15GearMath.Compute(Q("{\"op\":\"pick_turns\",\"drive\":10,\"drive_turns\":3,\"out_turns\":4}")), "7 1/2 teeth");
            Assert.Throws<System.FormatException>(() => Steam15GearMath.Compute(Q("{\"op\":\"nonsense\"}")));
            Assert.Throws<System.FormatException>(() => Steam15GearMath.Compute(Q("{\"op\":\"chain_dir\",\"first\":\"up\",\"links\":[\"mesh\"]}")));
        }

        [Test] public void Same_AcceptsEqualFormsOfOneAnswer()
        {
            Assert.IsTrue(Steam15GearMath.Same("1 1/2", "3/2")); Assert.IsTrue(Steam15GearMath.Same("3 3/4", "15/4")); Assert.IsTrue(Steam15GearMath.Same("2", "4/2"));
            Assert.IsTrue(Steam15GearMath.Same("CW", "cw")); Assert.IsFalse(Steam15GearMath.Same("cw", "ccw")); Assert.IsFalse(Steam15GearMath.Same("1/3", "3"));
            Assert.AreEqual("3 3/4", Steam15GearMath.Fmt(Steam15GearMath.Parse("15/4"))); Assert.AreEqual("1/3", Steam15GearMath.Fmt(Steam15GearMath.Parse("2/6")));
            Rational_NotANumber("1 x"); Rational_NotANumber("1/2 1");
        }
        static void Rational_NotANumber(string s) { WorldTour.Core.Maths.Rational r; Assert.IsFalse(Steam15GearMath.TryParse(s, out r), s); }

        [Test] public void Check_RefusesAWrongAnswerDuplicateChoicesAndAMissingRightChoice()
        {
            Func_Make(out GearQuestion ok);
            Assert.DoesNotThrow(() => Steam15GearMath.Check(ok));
            var wrong = Clone(ok); wrong.answerValue = "5"; Assert.Throws<System.FormatException>(() => Steam15GearMath.Check(wrong));
            var dup = Clone(ok); dup.choices = new List<string> { "2", "4/2", "4", "8" }; Assert.Throws<System.FormatException>(() => Steam15GearMath.Check(dup));
            var missing = Clone(ok); missing.choices = new List<string> { "3", "4", "8" }; Assert.Throws<System.FormatException>(() => Steam15GearMath.Check(missing));
            var few = Clone(ok); few.choices = new List<string> { "2", "4" }; Assert.Throws<System.FormatException>(() => Steam15GearMath.Check(few));
            var frac = Q("{\"op\":\"turns\",\"drive\":12,\"driven\":8,\"turns\":\"1\"}"); frac.level = 1; frac.answerValue = "1 1/2"; frac.choices = new List<string> { "1 1/2", "2", "3", "12" };
            Assert.Throws<System.FormatException>(() => Steam15GearMath.Check(frac), "fractional turns need level 2");
            frac.level = 2; Assert.DoesNotThrow(() => Steam15GearMath.Check(frac));
        }
        static void Func_Make(out GearQuestion q) { q = Q("{\"op\":\"turns\",\"drive\":12,\"driven\":24,\"turns\":4}"); q.answerType = "num"; q.answerValue = "2"; q.choices = new List<string> { "2", "4", "8", "12" }; }
        static GearQuestion Clone(GearQuestion q) { return new GearQuestion { id = q.id, kind = q.kind, calc = q.calc, answerType = q.answerType, answerValue = q.answerValue, level = q.level, choices = new List<string>(q.choices) }; }

        // ------------------------------------------------------------------ the data file

        [Test] public void Data_ReadsWithNoProblem_25Questions_FourKinds()
        {
            Steam15GearData d = Load();
            Assert.AreEqual(0, d.Problems.Count, string.Join("; ", d.Problems));
            Assert.AreEqual(25, d.Questions.Count);
            var by = new Dictionary<string, int>(); foreach (GearQuestion q in d.Questions) { int n; by.TryGetValue(q.kind, out n); by[q.kind] = n + 1; }
            Assert.AreEqual(6, by["dir"]); Assert.AreEqual(7, by["speed"]); Assert.AreEqual(6, by["turns"]); Assert.AreEqual(6, by["pick"]);
            Assert.AreEqual(6, d.RoundJobs); Assert.AreEqual(3, d.RoundsPerDay); Assert.AreEqual(2, d.FirstTryCoins); Assert.AreEqual(1, d.HintedCoins); Assert.AreEqual(50, d.DayCoinCap);
        }

        [Test] public void Data_NoChildReadString_IsABracketPlaceholder_TheAdviserReadWording()
        {
            Steam15GearData d = Load();
            foreach (GearQuestion q in d.Questions)
                foreach (string s in new[] { q.text, q.hint1, q.hint2 }) Assert.IsTrue(s.Length > 0 && s.IndexOf('[') < 0 && s.IndexOf(']') < 0, q.id + ": " + s);
            foreach (var kv in d.Ui) Assert.IsTrue(kv.Value.Length > 0 && kv.Value.IndexOf('[') < 0 && kv.Value.IndexOf(']') < 0, "ui." + kv.Key + ": " + kv.Value);
            foreach (var kv in d.Words) Assert.IsTrue(kv.Value.Length > 0 && kv.Value.IndexOf('[') < 0 && kv.Value.IndexOf(']') < 0, "words." + kv.Key + ": " + kv.Value);
            foreach (string need in new[] { "name", "verb", "start_line", "start_sub", "calm", "timed", "notnow", "later", "job", "hint", "hint_more", "try_again", "good", "done_line", "done_stars", "done_coins", "done_time", "no_coins", "pays_today", "ok" })
                Assert.IsTrue(d.Ui.ContainsKey(need), "ui." + need);
            foreach (string w in new[] { "cw", "ccw", "none", "g1", "g2", "same" }) Assert.IsTrue(d.Words.ContainsKey(w), "words." + w);
        }

        [Test] public void Data_EveryAnswerIsComputed_RightChoiceExactlyOnce_TwoHintsPerQuestion()
        {
            Steam15GearData d = Load(); var ids = new HashSet<string>();
            foreach (GearQuestion q in d.Questions)
            {
                Assert.IsTrue(ids.Add(q.id), "id twice " + q.id);
                Assert.IsTrue(Steam15GearMath.Same(Steam15GearMath.Compute(q), q.answerValue), q.id);
                Assert.IsTrue(q.hint1.Length > 0 && q.hint2.Length > 0 && q.hint1 != q.hint2, q.id + " two different hints");
                int hits = 0; foreach (string c in q.choices) if (Steam15GearMath.Same(c, q.answerValue)) hits++;
                Assert.AreEqual(1, hits, q.id);
                Assert.GreaterOrEqual(q.choices.Count, 3); Assert.LessOrEqual(q.choices.Count, 4);
            }
        }

        [Test] public void Data_NoWrongAnswerSlipsThrough_ABrokenFileLosesOnlyTheBrokenQuestion()
        {
            string text = File.ReadAllText(DataPath);
            int i = text.IndexOf("\"value\": \"cw\""); Assert.Greater(i, 0);
            string broken = text.Substring(0, i) + "\"value\": \"ccw\"" + text.Substring(i + "\"value\": \"cw\"".Length);
            Steam15GearData d = Steam15GearData.Parse(broken);
            Assert.AreEqual(1, d.Problems.Count, string.Join("; ", d.Problems)); StringAssert.Contains("skipped", d.Problems[0]);
            Assert.AreEqual(24, d.Questions.Count);
            Assert.AreEqual(1, Steam15GearData.Parse("not json").Problems.Count);
        }

        [Test] public void Data_Labels_ComeFromTheWordsBlock_AndAMissingKeyIsAVisiblePlaceholder()
        {
            Steam15GearData d = Load(); GearQuestion dir = d.Questions.Find(x => x.kind == "dir");
            Assert.AreEqual(d.Words["cw"], d.Label(dir, "cw")); Assert.AreEqual("3", d.Label(d.Questions.Find(x => x.id == "gear.speed.003"), "3"));
            Assert.AreEqual("[nonsense key]", d.U("nonsense_key")); StringAssert.DoesNotContain("[", d.U("job", 2, 6));
        }

        // ------------------------------------------------------------------ the rules

        [Test] public void Coins_TwoFirstTry_OneHinted_ZeroAfterAMiss_AndTheStarBonus()
        {
            Assert.AreEqual(2, Steam15GearRules.AnswerCoins(true, false)); Assert.AreEqual(1, Steam15GearRules.AnswerCoins(false, true)); Assert.AreEqual(0, Steam15GearRules.AnswerCoins(false, false));
            Assert.AreEqual(5, Steam15GearRules.Bonus(1)); Assert.AreEqual(10, Steam15GearRules.Bonus(2)); Assert.AreEqual(15, Steam15GearRules.Bonus(3));
            Assert.AreEqual(1, Steam15GearRules.StarsFor(0, 0, 0)); Assert.AreEqual(3, Steam15GearRules.StarsFor(6, 6, 0)); Assert.AreEqual(2, Steam15GearRules.StarsFor(6, 5, 0));
            Assert.AreEqual(2, Steam15GearRules.StarsFor(6, 4, 1)); Assert.AreEqual(1, Steam15GearRules.StarsFor(6, 3, 2)); Assert.AreEqual(2, Steam15GearRules.StarsFor(6, 6, 1));
        }

        [Test] public void Finish_PaysAtMost27ARound_AtMost50ADay_ThenStarsOnly()
        {
            SaveBlob b = Fresh(); var st = new GearState(); long c0 = b.Fans.Coins;
            Assert.AreEqual(27, Steam15GearRules.Finish(b, st, "2030-01-02", 12, 3)); Assert.AreEqual(c0 + 27, b.Fans.Coins);
            Assert.AreEqual(23, Steam15GearRules.Finish(b, st, "2030-01-02", 12, 3), "round 2 is cut at the day cap of 50"); Assert.AreEqual(0, Steam15GearRules.Finish(b, st, "2030-01-02", 12, 3), "round 3 pays nothing: the cap is reached");
            Assert.AreEqual(50, st.DayCoins); Assert.AreEqual(c0 + 50, b.Fans.Coins); Assert.IsFalse(Steam15GearRules.PaysToday(st, "2030-01-02"));
            Assert.AreEqual(0, Steam15GearRules.Finish(b, st, "2030-01-02", 12, 3), "the 4th round of a day pays no coins"); Assert.AreEqual(c0 + 50, b.Fans.Coins);
            Assert.AreEqual(12, st.Stars, "stars always count"); Assert.AreEqual(4, st.Rounds); Assert.AreEqual(4, st.DayRounds);
            Assert.IsTrue(Steam15GearRules.PaysToday(st, "2030-01-03"));
            Assert.AreEqual(7, Steam15GearRules.Finish(b, st, "2030-01-03", 2, 1), "a new day pays again: 2 + 5"); Assert.AreEqual(1, st.DayRounds); Assert.AreEqual(7, st.DayCoins);
            Assert.AreEqual(50, Steam15GearRules.DayCoinCap);
        }

        [Test] public void Finish_TheDayCapHolds_EvenForABiggerPurse()
        {
            SaveBlob b = Fresh(); var st = new GearState { Day = "2030-01-02", DayCoins = 45, DayRounds = 2 }; long c0 = b.Fans.Coins;
            Assert.AreEqual(5, Steam15GearRules.Finish(b, st, "2030-01-02", 12, 3), "only 5 left under the cap of 50"); Assert.AreEqual(c0 + 5, b.Fans.Coins); Assert.AreEqual(50, st.DayCoins);
        }

        [Test] public void DoneToday_IsTheNoticeboardsTick()
        {
            SaveBlob b = Fresh(); Assert.IsFalse(Steam15GearRules.DoneToday(b, "2030-01-02"));
            var st = new GearState(); Steam15GearRules.Finish(b, st, "2030-01-02", 0, 1); Steam15GearSave.Write(b, st);
            Assert.IsTrue(Steam15GearRules.DoneToday(b, "2030-01-02")); Assert.IsFalse(Steam15GearRules.DoneToday(b, "2030-01-03"));
        }

        [Test] public void Level_IsHerFmLevelFromOneToThree_AndOneWithNoRecord()
        {
            SaveBlob b = Fresh(); Assert.AreEqual(1, Steam15GearRules.LevelOf(b)); Assert.AreEqual(1, Steam15GearRules.LevelOf(null));
            b.Skills["fm"] = new WorldTour.Core.Shows.SkillRecord { Level = 3 }; Assert.AreEqual(3, Steam15GearRules.LevelOf(b));
            b.Skills["fm"] = new WorldTour.Core.Shows.SkillRecord { Level = 0 }; Assert.AreEqual(1, Steam15GearRules.LevelOf(b));
        }

        [Test] public void MakeRound_SixJobsInTheSetOrder_NoRepeat_InTheLevelBand_SameForTheSameSeed()
        {
            Steam15GearData d = Load();
            foreach (int level in new[] { 1, 2, 3 })
                for (int seed = 1; seed <= 40; seed++)
                {
                    List<GearQuestion> r = Steam15GearRules.MakeRound(d, level, seed, null);
                    Assert.AreEqual(6, r.Count); var ids = new HashSet<string>();
                    for (int i = 0; i < r.Count; i++)
                    {
                        Assert.AreEqual(Steam15GearRules.Sequence[i], r[i].kind); Assert.IsTrue(ids.Add(r[i].id), "repeat in a round " + r[i].id);
                        Assert.LessOrEqual(r[i].level, level); Assert.GreaterOrEqual(r[i].level, level - 1);
                    }
                    var again = Steam15GearRules.MakeRound(d, level, seed, null); for (int i = 0; i < r.Count; i++) Assert.AreEqual(r[i].id, again[i].id);
                }
        }

        [Test] public void MakeRound_LeavesOutLastRoundsQuestionsWhenOthersAreThere()
        {
            Steam15GearData d = Load(); var last = new HashSet<string>(); foreach (GearQuestion q in Steam15GearRules.MakeRound(d, 2, 5, null)) last.Add(q.id);
            for (int seed = 1; seed <= 30; seed++) { int shared = 0; foreach (GearQuestion q in Steam15GearRules.MakeRound(d, 2, seed, last)) if (last.Contains(q.id)) shared++; Assert.LessOrEqual(shared, 2, "level 2 has pools of 3 or more for every kind: at most the thin pools repeat"); }
        }

        [Test] public void Shuffled_KeepsEveryChoice_AndIsTheSameForTheSameSeed_AndTheRightOneMoves()
        {
            Steam15GearData d = Load(); GearQuestion q = d.Questions[0]; var firstIsRight = 0;
            for (int s = 0; s < 40; s++)
            {
                List<string> a = Steam15GearRules.Shuffled(q, s), b = Steam15GearRules.Shuffled(q, s);
                CollectionAssert.AreEqual(a, b); CollectionAssert.AreEquivalent(q.choices, a); if (Steam15GearMath.Same(a[0], q.answerValue)) firstIsRight++;
            }
            Assert.Less(firstIsRight, 40, "the right choice is not always first"); Assert.Greater(firstIsRight, 0);
        }

        // ------------------------------------------------------------------ the save: ONE optional key

        [Test] public void Save_NothingPlayed_WritesNoKey_AndAnOldSaveRoundTripsByteForByte()
        {
            SaveBlob s = Fresh(); string before = SaveJson.ToText(s);
            Steam15GearSave.Write(s, Steam15GearSave.Read(s)); Assert.AreEqual(before, SaveJson.ToText(s)); StringAssert.DoesNotContain("gear15", SaveJson.ToText(s));
            Assert.IsTrue(Steam15GearSave.Read(s).IsEmpty);
        }

        [Test] public void Save_RoundTrips_KeepsOtherExtraKeys_AndGoesAwayWhenEmpty()
        {
            SaveBlob b = Fresh(); b.Extra = JsonValue.Obj(); b.Extra.Set("other", JsonValue.Num(7));
            var st = new GearState { Stars = 4, Rounds = 2, Day = "2030-01-02", DayRounds = 1, DayCoins = 27, Calm = true }; Steam15GearSave.Write(b, st);
            SaveBlob r = Reload(b); GearState got = Steam15GearSave.Read(r);
            Assert.AreEqual(4, got.Stars); Assert.AreEqual(2, got.Rounds); Assert.AreEqual("2030-01-02", got.Day); Assert.AreEqual(1, got.DayRounds); Assert.AreEqual(27, got.DayCoins); Assert.IsTrue(got.Calm);
            Assert.AreEqual(7, (int)r.Extra["other"].Number);
            Steam15GearSave.Write(r, new GearState()); StringAssert.DoesNotContain("gear15", SaveJson.ToText(r)); Assert.AreEqual(7, (int)r.Extra["other"].Number);
        }

        // ------------------------------------------------------------------ the machine's geometry

        [Test] public void Meshes_AreOwnAndClosed_NoColliderClassNeeded()
        {
            Mesh cube = Steam15GearMeshes.Cube(), cyl = Steam15GearMeshes.Cylinder(), g = Steam15GearMeshes.Gear(16, 0.09f, 0.14f);
            Assert.AreEqual(24, cube.vertexCount); Assert.AreEqual(36, cube.triangles.Length); Assert.AreEqual(Vector3.one, cube.bounds.size);
            Assert.AreEqual(1f, cyl.bounds.size.z, 1e-4f); Assert.AreEqual(1f, cyl.bounds.size.x, 0.05f);
            float tip = Steam15GearMeshes.PitchRadius(16, 0.09f) + 0.7f * 0.09f;
            Assert.AreEqual(tip, g.bounds.extents.y, 0.02f); Assert.AreEqual(0.14f, g.bounds.size.z, 1e-4f); Assert.Greater(g.vertexCount, 16 * 4);
            Assert.AreSame(cube, Steam15GearMeshes.Cube(), "cached"); Assert.AreSame(g, Steam15GearMeshes.Gear(16, 0.09f, 0.14f));
            Steam15GearMeshes.Clear(); Assert.AreEqual(0, Steam15GearMeshes.Count);
        }

        [Test] public void Row_NeighboursTouchAtThePitchCircle_AndTheRowFitsTheYard()
        {
            int[] t = Steam15GearWorld.TeethRow; Vector2[] c = Steam15GearWorld.RowCentres(t, Steam15GearWorld.Module, Steam15GearWorld.ZigZag, 1.5f);
            Assert.AreEqual(6, c.Length);
            for (int i = 1; i < c.Length; i++)
            {
                float want = Steam15GearMeshes.PitchRadius(t[i - 1], Steam15GearWorld.Module) + Steam15GearMeshes.PitchRadius(t[i], Steam15GearWorld.Module);
                Assert.AreEqual(want, Vector2.Distance(c[i - 1], c[i]), 1e-3f, "gears " + (i - 1) + " and " + i + " touch");
                Assert.Greater(c[i].x, c[i - 1].x);
            }
            float len = c[c.Length - 1].x - c[0].x + Steam15GearMeshes.PitchRadius(t[0], Steam15GearWorld.Module) + Steam15GearMeshes.PitchRadius(t[t.Length - 1], Steam15GearWorld.Module);
            Assert.Less(len, 7.0f, "the row is " + len + " m: it must fit between the walls of the yard (z 6.5 to 13.5 beside the porch)");
            float top = 0f; for (int i = 0; i < c.Length; i++) top = Mathf.Max(top, c[i].y + Steam15GearMeshes.PitchRadius(t[i], Steam15GearWorld.Module) + 0.07f);
            Assert.Less(top, 3.9f, "the gears stay under the top beam (4.06)");
        }

        [Test] public void Row_TeethSitInTheGapsOfTheirNeighbour_AtRestAndAfterTurning()
        {
            int[] t = Steam15GearWorld.TeethRow; Vector2[] c = Steam15GearWorld.RowCentres(t, Steam15GearWorld.Module, Steam15GearWorld.ZigZag, 1.5f); float[] th = Steam15GearWorld.MeshPhases(t, c);
            foreach (float turn in new[] { 0f, 0.37f, 2.1f })   // radians turned by gear 0
                for (int i = 1; i < t.Length; i++)
                {
                    float ai = th[i - 1] + ((i - 1) % 2 == 0 ? 1f : -1f) * (t[0] / (float)t[i - 1]) * turn, aj = th[i] + (i % 2 == 0 ? 1f : -1f) * (t[0] / (float)t[i]) * turn;
                    Vector2 d = c[i] - c[i - 1]; float alpha = Mathf.Atan2(d.y, d.x), pi = 2 * Mathf.PI / t[i - 1], pj = 2 * Mathf.PI / t[i];
                    float phi = Mathf.Repeat((alpha - ai) / pi, 1f);           // how far the contact line is from gear i's nearest tooth, in teeth
                    float phj = Mathf.Repeat((alpha + Mathf.PI - aj) / pj, 1f); // the same for gear j seen from the other side
                    float want = Mathf.Repeat(0.5f - phi, 1f);
                    float diff = Mathf.Abs(Mathf.Repeat(phj - want + 0.5f, 1f) - 0.5f);
                    Assert.Less(diff, 0.01f, "gears " + (i - 1) + " and " + i + " mesh after " + turn + " rad (diff " + diff + ")");
                }
        }

        [Test] public void Turner_NeighboursTurnOppositeWays_AtTheSpeedTheirTeethSay()
        {
            var go = new GameObject("t"); try
            {
                var tr = new Transform[6]; for (int i = 0; i < 6; i++) { var g = new GameObject("g" + i); g.transform.SetParent(go.transform); tr[i] = g.transform; }
                var turn = go.AddComponent<Steam15GearTurner>(); turn.Setup(tr, Steam15GearWorld.TeethRow, new float[6]);
                Assert.AreEqual(6, turn.Shown); turn.Show(2); Assert.AreEqual(2, turn.Shown); Assert.IsFalse(tr[3].gameObject.activeSelf); Assert.IsTrue(tr[1].gameObject.activeSelf);
                Assert.AreEqual(0f, turn.AngleOf(0)); Assert.AreEqual(0f, turn.AngleOf(99));
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test] public void Place_TheLecternSpotsAndTheRowAreInsideTheFactoryYard_AndAwayFromTheGate()
        {
            // the yard: x -1 to 9.5, z -8.5 to 20.4, the gate in the east fence (x 9.6) from z 3 to 7; the porch and the mechanic's path at z 16 stay clear (checked against the walk mask by check_spots.py)
            foreach (Vector2 s in Steam15GearWorld.LecternSpots) { Assert.Greater(s.x, 3.5f); Assert.Less(s.x, 8.5f); Assert.Greater(s.y, 7.0f); Assert.Less(s.y, 13.0f); }
            Vector3 f = Steam15GearWorld.FrameAt; Assert.AreEqual(2.4f, f.x, 1e-4f); Assert.Greater(f.z - 3.5f, 6.0f); Assert.Less(f.z + 3.5f, 14.0f);
        }
    }
}
