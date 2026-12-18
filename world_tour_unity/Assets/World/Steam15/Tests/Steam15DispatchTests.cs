using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using WorldTour.Core.Data;
using WorldTour.Core.Maths;
using WorldTour.Core.Maths.Gen;
using WorldTour.Core.Progress;

namespace WorldTour.World.Steam15.Tests
{
    /// <summary>
    /// Stage 15D box 3 (STEAM15M3): the Station Dispatcher in edit mode. The arithmetic is the C# twin of check15m3.py (every answer of the data file is recomputed from its calc); the shared rules (ActRules: the cafe's, scaled to a 6-job round) and the shared save (one optional key, dispatch15);
    /// the day pass; the data holds only [bracket] placeholders; the desk stands on the platform clear of the lampposts; the clock hands and the kit's digits are right; the switch is off by default.
    /// </summary>
    public class Steam15DispatchTests
    {
        static string DataPath { get { return Path.Combine(Application.dataPath, "World/Steam15/Data/steam15_dispatch.json"); } }
        static ActData Load() { return Steam15DispatchMath.Parse(File.ReadAllText(DataPath)); }
        static SaveBlob Fresh() { return SaveBlob.Defaults("2030-01-01"); }
        static SaveBlob Reload(SaveBlob s) { return SaveJson.Load(SaveJson.ToText(s), "2030-01-01").Blob; }
        static ActQuestion Q(string json, int level = 1)
        {
            JsonValue v; StrictJsonException e; Assert.IsTrue(StrictJson.TryParse(json, out v, out e), "json");
            return new ActQuestion { id = "t", kind = "t", calc = v, level = level };
        }

        [TearDown] public void Reset() { Steam15DispatchSwitch.Use(false); Steam15ActKit.Clear(); Steam15GearMeshes.Clear(); }

        // ------------------------------------------------------------------ the switch

        [Test] public void Switch_IsOffByDefault_AndTheTickIsEmptyWhileItIsOff()
        {
            Assert.IsFalse(Steam15DispatchSwitch.On); Assert.AreEqual("not yet: ", Steam15Dispatch.TickText());
            Steam15DispatchSwitch.Use(true); Assert.IsTrue(Steam15DispatchSwitch.On); Steam15DispatchSwitch.Use(false); Assert.IsFalse(Steam15DispatchSwitch.On);
        }

        // ------------------------------------------------------------------ the numbers, times and equal forms

        [Test] public void Same_AcceptsEqualFormsOfOneAnswer_AndRefusesDifferentOnes()
        {
            Assert.IsTrue(ActNum.Same("2.5", "2 1/2")); Assert.IsTrue(ActNum.Same("2.5", "5/2")); Assert.IsTrue(ActNum.Same("3:45 pm", "3:45pm")); Assert.IsTrue(ActNum.Same("3:45 PM", "15:45"));
            Assert.IsTrue(ActNum.Same("12:05 am", "0:05")); Assert.IsTrue(ActNum.Same("(3, 5)", "(3,5)")); Assert.IsTrue(ActNum.Same("N", "n")); Assert.IsTrue(ActNum.Same("120", "120"));
            Assert.IsFalse(ActNum.Same("2.5", "2")); Assert.IsFalse(ActNum.Same("3:45 pm", "3:45 am")); Assert.IsFalse(ActNum.Same("(3, 5)", "(5, 3)")); Assert.IsFalse(ActNum.Same("1/3", "3")); Assert.IsFalse(ActNum.Same("n", "s"));
            Rational r; Assert.IsFalse(ActNum.TryRational("1 x", out r)); Assert.IsFalse(ActNum.TryRational("1/2 1", out r)); Assert.IsFalse(ActNum.TryRational("1.2345", out r)); Assert.IsFalse(ActNum.TryRational("", out r));
            Assert.IsTrue(ActNum.TryRational("0.25", out r)); Assert.AreEqual(1, r.N); Assert.AreEqual(4, r.D);
            int m; Assert.IsFalse(ActNum.TryTime("13:00 pm", out m)); Assert.IsFalse(ActNum.TryTime("9:75 am", out m)); Assert.IsFalse(ActNum.TryTime("noon", out m));
            Assert.IsTrue(ActNum.TryTime("12:00 am", out m)); Assert.AreEqual(0, m); Assert.IsTrue(ActNum.TryTime("12:30 pm", out m)); Assert.AreEqual(750, m);
            Assert.AreEqual("12:00 pm", ActNum.FmtTime(720)); Assert.AreEqual("12:05 am", ActNum.FmtTime(5)); Assert.AreEqual("1:05 pm", ActNum.FmtTime(13 * 60 + 5));
            Assert.AreEqual("(3, 5)", ActNum.FmtCoord(3, 5));
        }

        [Test] public void Compute_EveryOp_GivesTheRightAnswer()
        {
            Assert.AreEqual("3:40 pm", Steam15DispatchMath.Compute(Q("{\"op\":\"add_time\",\"start\":\"3:10 pm\",\"minutes\":30}")));
            Assert.AreEqual("1:05 pm", Steam15DispatchMath.Compute(Q("{\"op\":\"add_time\",\"start\":\"11:40 am\",\"minutes\":85}")));
            Assert.AreEqual("105", Steam15DispatchMath.Compute(Q("{\"op\":\"elapsed\",\"from\":\"9:20 am\",\"to\":\"11:05 am\"}")));
            Assert.AreEqual("155", Steam15DispatchMath.Compute(Q("{\"op\":\"elapsed\",\"from\":\"10:35 am\",\"to\":\"1:10 pm\"}")));
            Assert.AreEqual("9:30 am", Steam15DispatchMath.Compute(Q("{\"op\":\"board_next\",\"times\":[\"8:10 am\",\"8:50 am\",\"9:30 am\"],\"after\":\"8:55 am\"}")));
            Assert.AreEqual("3", Steam15DispatchMath.Compute(Q("{\"op\":\"board_count\",\"times\":[\"8:00 am\",\"8:40 am\",\"9:20 am\",\"10:00 am\",\"10:40 am\"],\"from\":\"8:30 am\",\"to\":\"10:20 am\"}")));
            Assert.AreEqual("120", Steam15DispatchMath.Compute(Q("{\"op\":\"dist\",\"mph\":\"40\",\"hours\":\"3\"}")));
            Assert.AreEqual("100", Steam15DispatchMath.Compute(Q("{\"op\":\"dist\",\"mph\":\"40\",\"hours\":\"2.5\"}", 3)));
            Assert.AreEqual("60", Steam15DispatchMath.Compute(Q("{\"op\":\"speed\",\"miles\":180,\"hours\":\"3\"}")));
            Assert.AreEqual("3", Steam15DispatchMath.Compute(Q("{\"op\":\"time_for\",\"miles\":150,\"mph\":\"50\"}")));
            Assert.AreEqual("2.5", Steam15DispatchMath.Compute(Q("{\"op\":\"time_for\",\"miles\":100,\"mph\":\"40\"}", 3)));
            Assert.AreEqual("1", Steam15DispatchMath.Compute(Q("{\"op\":\"platform_free\",\"platforms\":3,\"at\":\"9:45 am\",\"busy\":[[1,\"9:00 am\",\"9:40 am\"],[2,\"9:10 am\",\"9:50 am\"],[3,\"9:30 am\",\"10:10 am\"]]}")));
        }

        [Test] public void Compute_RefusesWhatNoChildCouldDo()
        {
            Assert.Throws<System.FormatException>(() => Steam15DispatchMath.Compute(Q("{\"op\":\"time_for\",\"miles\":100,\"mph\":\"40\"}", 2)), "a decimal below level 3");
            Assert.Throws<System.FormatException>(() => Steam15DispatchMath.Compute(Q("{\"op\":\"speed\",\"miles\":100,\"hours\":\"3\"}")), "a speed is whole");
            Assert.Throws<System.FormatException>(() => Steam15DispatchMath.Compute(Q("{\"op\":\"add_time\",\"start\":\"11:00 pm\",\"minutes\":90}")), "past midnight");
            Assert.Throws<System.FormatException>(() => Steam15DispatchMath.Compute(Q("{\"op\":\"elapsed\",\"from\":\"10:00 am\",\"to\":\"9:00 am\"}")));
            Assert.Throws<System.FormatException>(() => Steam15DispatchMath.Compute(Q("{\"op\":\"board_next\",\"times\":[\"8:10 am\",\"8:50 am\"],\"after\":\"8:50 am\"}")), "arrival equals a departure");
            Assert.Throws<System.FormatException>(() => Steam15DispatchMath.Compute(Q("{\"op\":\"board_count\",\"times\":[\"8:00 am\",\"9:00 am\"],\"from\":\"8:00 am\",\"to\":\"10:00 am\"}")), "a train at the edge");
            Assert.Throws<System.FormatException>(() => Steam15DispatchMath.Compute(Q("{\"op\":\"platform_free\",\"platforms\":2,\"at\":\"9:00 am\",\"busy\":[[1,\"8:00 am\",\"10:00 am\"],[2,\"8:00 am\",\"10:00 am\"]]}")), "no free platform");
            Assert.Throws<System.FormatException>(() => Steam15DispatchMath.Compute(Q("{\"op\":\"nonsense\"}")));
        }

        [Test] public void Check_RefusesAWrongAnswerDuplicateChoicesAndAMissingRightChoice()
        {
            ActQuestion ok = Make(); Assert.DoesNotThrow(() => Steam15DispatchMath.Check(ok));
            var wrong = Make(); wrong.answerValue = "130"; Assert.Throws<System.FormatException>(() => Steam15DispatchMath.Check(wrong));
            var dup = Make(); dup.choices = new List<string> { "120", "120.0", "100", "90" }; Assert.Throws<System.FormatException>(() => Steam15DispatchMath.Check(dup));
            var missing = Make(); missing.choices = new List<string> { "100", "90", "130" }; Assert.Throws<System.FormatException>(() => Steam15DispatchMath.Check(missing));
            var few = Make(); few.choices = new List<string> { "120", "90" }; Assert.Throws<System.FormatException>(() => Steam15DispatchMath.Check(few));
            var wtype = Make(); wtype.answerType = "time"; Assert.Throws<System.FormatException>(() => Steam15DispatchMath.Check(wtype));
        }
        static ActQuestion Make() { var q = Q("{\"op\":\"dist\",\"mph\":\"40\",\"hours\":\"3\"}"); q.answerType = "num"; q.answerValue = "120"; q.choices = new List<string> { "120", "100", "90", "43" }; return q; }

        // ------------------------------------------------------------------ the data file

        [Test] public void Data_ReadsWithNoProblem_25Questions_FourKinds()
        {
            ActData d = Load(); Assert.AreEqual(0, d.Problems.Count, string.Join("; ", d.Problems)); Assert.AreEqual(25, d.Questions.Count);
            var by = new Dictionary<string, int>(); foreach (ActQuestion q in d.Questions) { int n; by.TryGetValue(q.kind, out n); by[q.kind] = n + 1; }
            Assert.AreEqual(7, by["clock"]); Assert.AreEqual(6, by["board"]); Assert.AreEqual(7, by["dist"]); Assert.AreEqual(5, by["platform"]);
            Assert.AreEqual(6, d.RoundJobs); Assert.AreEqual(3, d.RoundsPerDay); Assert.AreEqual(2, d.FirstTryCoins); Assert.AreEqual(1, d.HintedCoins); Assert.AreEqual(50, d.DayCoinCap);
        }

        [Test] public void Data_NoChildReadString_IsABracketPlaceholder_TheAdviserReadWording()
        {
            ActData d = Load();
            foreach (ActQuestion q in d.Questions) foreach (string s in new[] { q.text, q.hint1, q.hint2 }) Assert.IsTrue(s.Length > 0 && s.IndexOf('[') < 0 && s.IndexOf(']') < 0, q.id + ": " + s);
            foreach (var kv in d.Ui) Assert.IsTrue(kv.Value.Length > 0 && kv.Value.IndexOf('[') < 0 && kv.Value.IndexOf(']') < 0, "ui." + kv.Key + ": " + kv.Value);
            foreach (string need in new[] { "name", "verb", "start_line", "start_sub", "calm", "timed", "notnow", "later", "job", "hint", "hint_more", "try_again", "good", "done_line", "done_stars", "done_coins", "done_time", "no_coins", "pays_today", "ok" })
                Assert.IsTrue(d.Ui.ContainsKey(need), "ui." + need);
        }

        [Test] public void Data_EveryAnswerIsComputed_RightChoiceExactlyOnce_TwoHintsPerQuestion()
        {
            ActData d = Load(); var ids = new HashSet<string>();
            foreach (ActQuestion q in d.Questions)
            {
                Assert.IsTrue(ids.Add(q.id), "id twice " + q.id); Assert.IsTrue(ActNum.Same(Steam15DispatchMath.Compute(q), q.answerValue), q.id);
                Assert.IsTrue(q.hint1 != q.hint2, q.id + " two different hints"); int hits = 0; foreach (string c in q.choices) if (ActNum.Same(c, q.answerValue)) hits++;
                Assert.AreEqual(1, hits, q.id); Assert.GreaterOrEqual(q.choices.Count, 3); Assert.LessOrEqual(q.choices.Count, 4);
                if (q.level < 3) Assert.IsFalse(q.answerValue.Contains("."), q.id + ": decimals only at level 3");
            }
        }

        [Test] public void Data_ABrokenQuestionLosesOnlyItself()
        {
            string text = File.ReadAllText(DataPath); int i = text.IndexOf("\"value\": \"3:40 pm\""); Assert.Greater(i, 0);
            ActData d = Steam15DispatchMath.Parse(text.Substring(0, i) + "\"value\": \"3:50 pm\"" + text.Substring(i + "\"value\": \"3:40 pm\"".Length));
            Assert.AreEqual(1, d.Problems.Count, string.Join("; ", d.Problems)); StringAssert.Contains("skipped", d.Problems[0]); Assert.AreEqual(24, d.Questions.Count);
            Assert.AreEqual(1, Steam15DispatchMath.Parse("not json").Problems.Count);
        }

        [Test] public void Data_Labels_ComeFromTheWordsBlock_AndAMissingKeyIsAVisiblePlaceholder()
        {
            ActData d = Load(); Assert.AreEqual("[nonsense key]", d.U("nonsense_key")); StringAssert.DoesNotContain("[", d.U("job", 2, 6)); Assert.AreEqual("[x]", d.Word("x"));
            Assert.AreEqual("3:40 pm", d.Label(d.Questions[0], "3:40 pm"));
        }

        // ------------------------------------------------------------------ the rules, the save, the pass

        [Test] public void Coins_TwoFirstTry_OneHinted_ZeroAfterAMiss_AndTheStarBonus()
        {
            Assert.AreEqual(2, ActRules.AnswerCoins(true, false)); Assert.AreEqual(1, ActRules.AnswerCoins(false, true)); Assert.AreEqual(0, ActRules.AnswerCoins(false, false));
            Assert.AreEqual(5, ActRules.Bonus(1)); Assert.AreEqual(10, ActRules.Bonus(2)); Assert.AreEqual(15, ActRules.Bonus(3));
            Assert.AreEqual(1, ActRules.StarsFor(0, 0, 0)); Assert.AreEqual(3, ActRules.StarsFor(6, 6, 0)); Assert.AreEqual(2, ActRules.StarsFor(6, 5, 0)); Assert.AreEqual(2, ActRules.StarsFor(6, 4, 1)); Assert.AreEqual(1, ActRules.StarsFor(6, 3, 2)); Assert.AreEqual(2, ActRules.StarsFor(6, 6, 1));
        }

        [Test] public void Finish_PaysAtMost27AndThreeRoundsADay_ThenStarsOnly_AndTheCapHolds()
        {
            SaveBlob b = Fresh(); var st = new ActState(); long c0 = b.Fans.Coins;
            Assert.AreEqual(27, ActRules.Finish(b, st, "2030-01-02", 12, 0, 3)); Assert.AreEqual(23, ActRules.Finish(b, st, "2030-01-02", 12, 0, 3), "cut at the day cap of 50"); Assert.AreEqual(0, ActRules.Finish(b, st, "2030-01-02", 12, 0, 3));
            Assert.AreEqual(50, st.DayCoins); Assert.AreEqual(c0 + 50, b.Fans.Coins); Assert.IsFalse(ActRules.PaysToday(st, "2030-01-02"));
            Assert.AreEqual(0, ActRules.Finish(b, st, "2030-01-02", 12, 0, 3)); Assert.AreEqual(c0 + 50, b.Fans.Coins); Assert.AreEqual(12, st.Stars); Assert.AreEqual(4, st.DayRounds);
            Assert.IsTrue(ActRules.PaysToday(st, "2030-01-03")); Assert.AreEqual(7, ActRules.Finish(b, st, "2030-01-03", 2, 0, 1)); Assert.AreEqual(1, st.DayRounds);
            var big = new ActState { Day = "2030-01-02", DayCoins = 45, DayRounds = 2 }; Assert.AreEqual(5, ActRules.Finish(Fresh(), big, "2030-01-02", 12, 4, 3), "only 5 left under the cap of 50"); Assert.AreEqual(50, big.DayCoins);
        }

        [Test] public void Finish_ExtraCoinsCountInTheDayCap()
        {
            SaveBlob b = Fresh(); var st = new ActState(); Assert.AreEqual(12 + 4 + 15, ActRules.Finish(b, st, "2030-01-02", 12, 4, 3), "answers + tokens + bonus");
            Assert.AreEqual(0, ActRules.Finish(b, new ActState { Day = "2030-01-02", DayRounds = 3 }, "2030-01-02", 12, 4, 3));
        }

        [Test] public void Save_NothingPlayed_WritesNoKey_AndAnOldSaveRoundTripsByteForByte()
        {
            SaveBlob s = Fresh(); string before = SaveJson.ToText(s);
            ActSave.Write(s, ActRules.DispatchKey, ActSave.Read(s, ActRules.DispatchKey)); Assert.AreEqual(before, SaveJson.ToText(s)); StringAssert.DoesNotContain("dispatch15", SaveJson.ToText(s));
        }

        [Test] public void Save_RoundTrips_KeepsOtherExtraKeys_AndGoesAwayWhenEmpty()
        {
            SaveBlob b = Fresh(); b.Extra = JsonValue.Obj(); b.Extra.Set("other", JsonValue.Num(7)); b.Extra.Set("gear15", JsonValue.Obj());
            var st = new ActState { Stars = 4, Rounds = 2, Day = "2030-01-02", DayRounds = 1, DayCoins = 27, Calm = true, Pass = "2030-01-02" }; ActSave.Write(b, ActRules.DispatchKey, st);
            SaveBlob r = Reload(b); ActState got = ActSave.Read(r, ActRules.DispatchKey);
            Assert.AreEqual(4, got.Stars); Assert.AreEqual(2, got.Rounds); Assert.AreEqual("2030-01-02", got.Day); Assert.AreEqual(1, got.DayRounds); Assert.AreEqual(27, got.DayCoins); Assert.IsTrue(got.Calm); Assert.AreEqual("2030-01-02", got.Pass);
            Assert.AreEqual(7, (int)r.Extra["other"].Number);
            ActSave.Write(r, ActRules.DispatchKey, new ActState()); StringAssert.DoesNotContain("dispatch15", SaveJson.ToText(r)); Assert.AreEqual(7, (int)r.Extra["other"].Number); Assert.IsNotNull(r.Extra["gear15"]);
        }

        [Test] public void Pass_IsPaidOnceADay_OnlyWhenAllThreeAreDone_AndItIsOutsideTheCaps()
        {
            SaveBlob b = Fresh(); const string day = "2030-01-02"; var holder = new ActState(); long c0 = b.Fans.Coins;
            ActState g = new ActState(); ActRules.Finish(b, g, day, 0, 0, 1); ActSave.Write(b, ActRules.GearKey, g);
            Assert.AreEqual(0, ActRules.ClaimPass(b, holder, day), "only the gear works is done");
            ActState d = new ActState(); ActRules.Finish(b, d, day, 0, 0, 1); ActSave.Write(b, ActRules.DispatchKey, d); Assert.AreEqual(0, ActRules.ClaimPass(b, holder, day), "two of three");
            ActState a = new ActState(); ActRules.Finish(b, a, day, 0, 0, 1); ActSave.Write(b, ActRules.AirshipKey, a);
            long before = b.Fans.Coins; Assert.AreEqual(30, ActRules.ClaimPass(b, holder, day)); Assert.AreEqual(before + 30, b.Fans.Coins); Assert.AreEqual(day, holder.Pass);
            Assert.AreEqual(0, ActRules.ClaimPass(b, holder, day), "once a day"); Assert.AreEqual(0, ActRules.ClaimPass(b, new ActState { Pass = day }, day));
            Assert.AreEqual(0, ActRules.ClaimPass(b, new ActState(), "2030-01-03"), "a new day starts again");
            Assert.AreEqual(30, ActRules.PassCoins); Assert.AreEqual(50, ActRules.DayCoinCap); Assert.AreEqual(180, ActRules.DayMax, "a full Brasswick day is at most 3 x 50 + 30");
        }

        [Test] public void Level_IsHerFmLevelFromOneToThree_AndOneWithNoRecord()
        {
            SaveBlob b = Fresh(); Assert.AreEqual(1, ActRules.LevelOf(b)); Assert.AreEqual(1, ActRules.LevelOf(null));
            b.Skills["fm"] = new WorldTour.Core.Shows.SkillRecord { Level = 3 }; Assert.AreEqual(3, ActRules.LevelOf(b));
        }

        [Test] public void MakeRound_SixJobsInTheSetOrder_NoRepeat_InTheLevelBand_SameForTheSameSeed()
        {
            ActData d = Load();
            foreach (int level in new[] { 1, 2, 3 })
                for (int seed = 1; seed <= 40; seed++)
                {
                    List<ActQuestion> r = ActRules.MakeRound(d, Steam15DispatchMath.Sequence, level, seed, null); Assert.AreEqual(6, r.Count); var ids = new HashSet<string>();
                    for (int i = 0; i < r.Count; i++) { Assert.AreEqual(Steam15DispatchMath.Sequence[i], r[i].kind); Assert.IsTrue(ids.Add(r[i].id), "repeat " + r[i].id); Assert.LessOrEqual(r[i].level, level); Assert.GreaterOrEqual(r[i].level, level - 1); }
                    var again = ActRules.MakeRound(d, Steam15DispatchMath.Sequence, level, seed, null); for (int i = 0; i < r.Count; i++) Assert.AreEqual(r[i].id, again[i].id);
                }
        }

        [Test] public void Shuffled_KeepsEveryChoice_AndTheRightOneMoves()
        {
            ActData d = Load(); ActQuestion q = d.Questions[0]; int first = 0;
            for (int s = 0; s < 40; s++) { var a = ActRules.Shuffled(q, s); CollectionAssert.AreEqual(a, ActRules.Shuffled(q, s)); CollectionAssert.AreEquivalent(q.choices, a); if (ActNum.Same(a[0], q.answerValue)) first++; }
            Assert.Less(first, 40); Assert.Greater(first, 0);
        }

        // ------------------------------------------------------------------ the desk and the clock

        [Test] public void Clock_HandsPointWhereTheTimeSays()
        {
            float h, m;
            Steam15DispatchWorld.HandAngles(3 * 60, out h, out m); Assert.AreEqual(90f, h, 1e-3f); Assert.AreEqual(0f, m, 1e-3f);
            Steam15DispatchWorld.HandAngles(12 * 60 + 30, out h, out m); Assert.AreEqual(15f, h, 1e-3f); Assert.AreEqual(180f, m, 1e-3f);
            Steam15DispatchWorld.HandAngles(15 * 60 + 45, out h, out m); Assert.AreEqual(112.5f, h, 1e-3f); Assert.AreEqual(270f, m, 1e-3f);
            Steam15DispatchWorld.HandAngles(0, out h, out m); Assert.AreEqual(0f, h, 1e-3f);
        }

        [Test] public void Question_ShowsItsOwnTimeAndPlatformsOnTheDesk()
        {
            ActData d = Load(); int shown = 0;
            foreach (ActQuestion q in d.Questions)
            {
                int m = Steam15DispatchMath.ShownMinutes(q); if (m >= 0) shown++;
                List<int> busy = Steam15DispatchMath.BusyAt(q);
                if (q.kind == "platform") { Assert.AreEqual(q.calc["platforms"].Int - 1, busy.Count, q.id + ": all but one platform is busy"); Assert.IsFalse(busy.Contains(int.Parse(q.answerValue)), q.id); }
                else Assert.AreEqual(0, busy.Count);
            }
            Assert.Greater(shown, 15, "most questions give the clock a time");
        }

        [Test] public void Digits_AreSevenSegmentBars_AndTheMeshesAreCachedAndFreed()
        {
            Assert.AreEqual(6, Steam15ActKit.DigitBars(0).Count); Assert.AreEqual(2, Steam15ActKit.DigitBars(1).Count); Assert.AreEqual(7, Steam15ActKit.DigitBars(8).Count); Assert.AreEqual(3, Steam15ActKit.DigitBars(7).Count);
            Assert.AreEqual(Steam15ActKit.DigitBars(1).Count + Steam15ActKit.DigitBars(2).Count, Steam15ActKit.NumberBars(12).Count);
            foreach (Rect r in Steam15ActKit.DigitBars(8)) { Assert.LessOrEqual(Mathf.Abs(r.x) + r.width / 2, 0.3f + 1e-4f); Assert.LessOrEqual(Mathf.Abs(r.y) + r.height / 2, 0.5f + 1e-4f); }
            Mesh n4 = Steam15ActKit.Number(4); Assert.Greater(n4.vertexCount, 0); Assert.AreSame(n4, Steam15ActKit.Number(4)); Assert.IsNotNull(Steam15ActKit.Sphere()); Assert.Greater(Steam15ActKit.Sphere().vertexCount, 50);
            Steam15ActKit.Clear(); Assert.AreEqual(0, Steam15ActKit.Count);
        }

        [Test] public void Desk_TheSpotsStandOnTheForecourtFarFromEveryFigureTheStallAndTheBoard()
        {
            // the forecourt in front of the station hall (the walk mask reaches it from the street; the hall's central platform is not reachable on foot). Figures: porter pacing z 20.5 from x 19.5 to 25 (with his cart), clerk (16.4, 20.5), outfitter (30, 17.9), stall (30, 16.6), noticeboard (34.2, 4), strollers on rings that reach z 10 at most
            foreach (Vector2 s in Steam15DispatchWorld.DeskSpots)
            {
                Assert.GreaterOrEqual(s.x, 22.5f); Assert.LessOrEqual(s.x, 25.0f); Assert.GreaterOrEqual(s.y, 13.0f); Assert.LessOrEqual(s.y, 15.0f);
                Assert.GreaterOrEqual(20.5f - s.y, 4f, "porter " + s);
                foreach (Vector2 p in new[] { new Vector2(16.4f, 20.5f), new Vector2(30f, 17.9f), new Vector2(30f, 16.6f), new Vector2(34.2f, 4f) }) Assert.Greater(Vector2.Distance(s, p), 4f, "desk spot " + s + " too near " + p);
                Assert.GreaterOrEqual(s.y - 10f, 3.5f, "strollers " + s);
            }
            Assert.AreEqual(1.2f, Steam15DispatchWorld.Reach, 1e-4f);
        }

        [Test] public void World_BuildsInEditMode_FourLamps_TwoHands_AndPuffsThatFireAndShow()
        {
            var parent = new GameObject("t").transform;
            try
            {
                Steam15DispatchWorld w = Steam15DispatchWorld.Build(parent, null, null); Assert.IsNotNull(w);
                Assert.AreEqual(4, w.LampCount); Assert.IsNotNull(w.HourHand); Assert.IsNotNull(w.MinuteHand);
                w.SetClock(3 * 60); Assert.AreEqual(180, w.ClockMinutes); w.SetClock(-60); Assert.AreEqual(23 * 60, w.ClockMinutes);
                w.SetLamps(new List<int> { 1, 3 }, 3); Assert.IsTrue(w.LampBusy(0)); Assert.IsFalse(w.LampBusy(1)); Assert.IsTrue(w.LampBusy(2)); Assert.IsFalse(w.LampBusy(3), "a dark lamp is not busy");
                Assert.AreEqual(0, w.Puffs.Fired); w.Depart(); Assert.AreEqual(1, w.Puffs.Fired); Assert.IsTrue(w.Puffs.Active); Assert.Greater(w.Puffs.VisibleCount, 0);
                w.Depart(); Assert.AreEqual(2, w.Puffs.Fired);
                Assert.AreEqual(w.DeskPos.x, Steam15DispatchWorld.DeskSpots[0].x, 1e-4f);
            }
            finally { Object.DestroyImmediate(parent.gameObject); }
        }
    }
}
