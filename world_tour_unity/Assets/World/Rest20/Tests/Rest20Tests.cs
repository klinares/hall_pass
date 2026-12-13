using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using WorldTour.Core.Maths.Gen;
using WorldTour.Core.Progress;

namespace WorldTour.World.Rest20.Tests
{
    /// <summary>REST20B: the cafe's rules in edit mode. The arithmetic is the C# port of check20.py; the answers of the scratch file are compared with golden20.json, which export20.py wrote only after check20.py showed 0 failures on restaurant.json.</summary>
    public class Rest20Tests
    {
        static string Dir { get { return Path.Combine(Application.dataPath, "World/Rest20/Data"); } }
        static Rest20Data Load() { return Rest20Data.Parse(File.ReadAllText(Path.Combine(Dir, "restaurant_scratch.json"))); }
        static JsonValue Golden() { JsonValue v; WorldTour.Core.Data.StrictJsonException e; Assert.IsTrue(WorldTour.Core.Data.StrictJson.TryParse(File.ReadAllText(Path.Combine(Dir, "golden20.json")), out v, out e)); return v; }

        [Test] public void Fractions_ParseAndWriteLikeTheCard()
        {
            Assert.AreEqual("1 1/2", Fr.Parse("1 1/2").Mixed()); Assert.AreEqual("3/4", Fr.Parse("3/4").Mixed()); Assert.AreEqual("2", Fr.Parse("4/2").Mixed());
            Assert.AreEqual("1", (Fr.Parse("1/3") * Fr.Of(3)).Mixed()); Assert.AreEqual("2 1/4", (Fr.Parse("3/4") * Fr.Of(3)).Mixed());
        }

        [Test] public void Measurable_RefusesWhatNoChildCouldMeasure()
        {
            Assert.IsFalse(Rest20Data.Measurable(Fr.Parse("7/12"), "cup")); Assert.IsFalse(Rest20Data.Measurable(Fr.Parse("1/8"), "cup")); Assert.IsFalse(Rest20Data.Measurable(Fr.Parse("1/3"), "tbsp"));
            Assert.IsTrue(Rest20Data.Measurable(Fr.Parse("3/4"), "cup")); Assert.IsTrue(Rest20Data.Measurable(Fr.Parse("1/3"), "cup")); Assert.IsTrue(Rest20Data.Measurable(Fr.Parse("3/2"), "tbsp")); Assert.IsFalse(Rest20Data.Measurable(Fr.Parse("3/2"), "g"));
        }

        [Test] public void File_ReadsWithNoProblem_AndHasOnlyPlaceholderWords()
        {
            Rest20Data d = Load();
            Assert.AreEqual(0, d.Problems.Count, string.Join("; ", d.Problems));
            Assert.AreEqual(12, d.dishes.Count); Assert.AreEqual(41, d.questions.Count);
            foreach (Dish x in d.dishes) { Assert.IsTrue(x.name.StartsWith("["), x.name); Assert.IsTrue(x.order.StartsWith("[")); foreach (Ing i in x.ingredients) Assert.IsTrue(i.name.StartsWith("["), i.name); }
            foreach (Question q in d.questions) Assert.AreEqual("[question]", q.text);
        }

        [Test] public void EveryAnswer_MatchesCheck20sTable()
        {
            Rest20Data d = Load(); JsonValue g = Golden();
            StringAssert.Contains("failures 0", g["check20"].String);
            JsonValue a = g["answers"]; int n = 0;
            foreach (Question q in d.questions)
            {
                Assert.IsNotNull(a[q.id], q.id);
                Assert.AreEqual(a[q.id]["answer"].String, Rest20Questions.Compute(d, q), q.id);
                Assert.AreEqual(a[q.id]["answer"].String, Rest20Questions.Stated(q), q.id + " stated");
                n++;
            }
            Assert.AreEqual(41, n);
        }

        [Test] public void EveryCard_ScaledForTwoFourAndSixGuests_StaysMeasurable()
        {
            Rest20Data d = Load();
            foreach (Dish x in d.dishes) foreach (Ing i in x.ingredients) foreach (int g in new[] { 2, 4, 6 })
                Assert.IsTrue(Rest20Data.Measurable(Rest20Questions.Scale(i, g, x.serves), i.unit), x.id + " " + i.name + " for " + g);
        }

        [Test] public void Options_AreFourDistinct_AndHoldTheRightOne()
        {
            Rest20Data d = Load();
            foreach (Question q in d.questions)
            {
                string right = Rest20Questions.Compute(d, q);
                for (int s = 0; s < 4; s++)
                {
                    List<string> o = Rest20Questions.Options(d, q, right, s);
                    Assert.AreEqual(4, o.Count, q.id); Assert.AreEqual(4, new HashSet<string>(o).Count, q.id); Assert.IsTrue(o.Contains(right), q.id);
                }
            }
        }

        [Test] public void Shift_HasSixCustomers_WithMeasurableAmounts_AndATillQuestionEach()
        {
            Rest20Data d = Load(); SaveBlob b = SaveBlob.Defaults("2026-12-12");
            for (int seed = 0; seed < 5; seed++)
            {
                List<Customer> s = Rest20Rules.MakeShift(d, b, seed);
                Assert.AreEqual(6, s.Count);
                foreach (Customer c in s) { Assert.IsNotNull(c.Ing); Assert.IsTrue(Rest20Data.Measurable(c.Amount, c.Ing.unit)); Assert.IsNotNull(c.Till); Assert.LessOrEqual(c.Guests, Rest20Rules.Seats[c.Table]); }
                Assert.IsNotNull(s[1].Extra); Assert.AreEqual("measure", s[1].Extra.kind); Assert.IsNotNull(s[3].Extra); Assert.AreEqual("clock", s[3].Extra.kind);
            }
        }

        [Test] public void Stars_AndBonus()
        {
            Assert.AreEqual(1, Rest20Rules.StarsFor(14, 4, 5)); Assert.AreEqual(2, Rest20Rules.StarsFor(14, 10, 2)); Assert.AreEqual(3, Rest20Rules.StarsFor(14, 13, 0)); Assert.AreEqual(2, Rest20Rules.StarsFor(14, 13, 1));
            Assert.AreEqual(5, Rest20Rules.Bonus(1)); Assert.AreEqual(10, Rest20Rules.Bonus(2)); Assert.AreEqual(15, Rest20Rules.Bonus(3));
        }

        [Test] public void Cap_ThreePaidShiftsADay_ThenStarsStillCount()
        {
            SaveBlob b = SaveBlob.Defaults("2026-12-12"); var st = new Rest20State();
            Assert.AreEqual(35, Rest20Rules.Finish(b, st, "2026-12-12", 20, 3)); Assert.AreEqual(35, Rest20Rules.Finish(b, st, "2026-12-12", 20, 3)); Assert.AreEqual(35, Rest20Rules.Finish(b, st, "2026-12-12", 20, 3));
            Assert.IsFalse(Rest20Rules.PaysToday(st, "2026-12-12"));
            Assert.AreEqual(0, Rest20Rules.Finish(b, st, "2026-12-12", 20, 3));
            Assert.AreEqual(105, b.Fans.Coins); Assert.AreEqual(12, st.Stars); Assert.AreEqual(4, st.Shifts); Assert.AreEqual(3, st.DayShifts);
            Assert.IsTrue(Rest20Rules.PaysToday(st, "2026-12-13"));
            Assert.AreEqual(25, Rest20Rules.Finish(b, st, "2026-12-13", 10, 3)); Assert.AreEqual(1, st.DayShifts); Assert.AreEqual(130, b.Fans.Coins);
        }

        static SaveBlob Reload(SaveBlob s) { return SaveJson.Load(SaveJson.ToText(s), "2030-01-01").Blob; }

        [Test] public void Save_EmptyState_LeavesAnOldSaveByteForByte()
        {
            string old = File.ReadAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "../Tests/Web/fixtures/old_save_v1.json")));
            SaveBlob s = SaveJson.Load(old, "2026-12-12").Blob; string before = SaveJson.ToText(s);
            Rest20Save.Write(s, new Rest20State());
            Assert.AreEqual(before, SaveJson.ToText(s)); Assert.IsTrue(Rest20Save.Read(s).IsEmpty);
            StringAssert.DoesNotContain("rest20", SaveJson.ToText(s));
        }

        [Test] public void Save_RoundTrips_AndAnEmptyStateRemovesTheKey()
        {
            SaveBlob s = SaveBlob.Defaults("2026-12-12"); string before = SaveJson.ToText(s);
            var st = new Rest20State { Stars = 7, Shifts = 3, Day = "2026-12-12", DayShifts = 2, DayCoins = 80, Calm = true, Special = "wr.short.201" };
            st.Best["fried_rice"] = 3; st.Unlocked.Add("pancakes");
            Rest20Save.Write(s, st);
            Rest20State b = Rest20Save.Read(Reload(s));
            Assert.AreEqual(7, b.Stars); Assert.AreEqual(3, b.Shifts); Assert.AreEqual("2026-12-12", b.Day); Assert.AreEqual(2, b.DayShifts); Assert.AreEqual(80, b.DayCoins); Assert.IsTrue(b.Calm); Assert.AreEqual(3, b.Best["fried_rice"]); Assert.AreEqual("pancakes", b.Unlocked[0]); Assert.AreEqual("wr.short.201", b.Special);
            Rest20Save.Write(s, new Rest20State());
            Assert.AreEqual(before, SaveJson.ToText(s));
        }

        [Test] public void Save_GarbageKey_ReadsAsDefaults()
        {
            SaveBlob s = SaveBlob.Defaults("2026-12-12");
            s.Extra = JsonValue.Obj().Set("rest20", JsonValue.Str("nonsense"));
            Assert.IsTrue(Rest20Save.Read(s).IsEmpty);
            s.Extra = JsonValue.Obj().Set("rest20", JsonValue.Obj().Set("stars", JsonValue.Str("many")).Set("best", JsonValue.Obj().Set("x", JsonValue.Num(9))));
            Rest20State st = Rest20Save.Read(s); Assert.AreEqual(0, st.Stars); Assert.AreEqual(0, st.Best.Count);
        }
    }
}
