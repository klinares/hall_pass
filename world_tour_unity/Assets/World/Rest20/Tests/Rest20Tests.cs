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

        [Test] public void File_ReadsWithNoProblem_AndHasTheRealWords()
        {
            // TEXT1: the advisor accepted CONTENT_20 (110); the real text is in, no [bracket] placeholder is left, American words
            Rest20Data d = Load();
            Assert.AreEqual(0, d.Problems.Count, string.Join("; ", d.Problems));
            Assert.AreEqual(12, d.dishes.Count); Assert.AreEqual(41, d.questions.Count); Assert.AreEqual("The Encore Cafe", d.cafeName);
            foreach (Dish x in d.dishes) { Assert.IsFalse(x.name.Contains("["), x.name); Assert.IsFalse(x.order.Contains("[")); foreach (Ing i in x.ingredients) Assert.IsFalse(i.name.Contains("["), i.name); }
            foreach (Question q in d.questions)
            {
                Assert.IsFalse(q.text.Contains("[") || q.text.Length < 10, q.id);
                if (q.kind != "scale") Assert.IsFalse(string.IsNullOrEmpty(q.hint), q.id + " has a hint");   // the scale question in the game is made from the card, with its hint from Rest20Questions.Times (CONTENT_20: hints for measure, till and clock)
                foreach (string w in new[] { "millilitre", "litre", "cosy", "jug", "spring onion", " note" }) Assert.IsFalse(q.text.Contains(w), q.id + " " + w);
            }
            Assert.IsTrue(d.DishById("noodle_soup").ingredients.Exists(i => i.name == "green onion"));
        }

        [Test] public void EqualForms_AreTheSameAnswer()
        {
            // TEXT1 (advisor 110): 1 1/2, 3/2 and 1.5; $4.5 and 4.50
            Assert.IsTrue(Rest20Questions.Same("1 1/2", "3/2")); Assert.IsTrue(Rest20Questions.Same("3/2", "1.5")); Assert.IsTrue(Rest20Questions.Same("1 1/2 cups", "1.5 cups"));
            Assert.IsTrue(Rest20Questions.Same("$4.5", "4.50")); Assert.IsTrue(Rest20Questions.Same("4.50", "$4.50")); Assert.IsTrue(Rest20Questions.Same("12:05 PM", "12:05 pm"));
            Assert.IsTrue(Rest20Questions.Same("12:10 pm|12:25 pm", "12:10 PM|12:25 pm")); Assert.IsFalse(Rest20Questions.Same("12:10 pm|12:25 pm", "12:25 pm|12:10 pm"));
            Assert.IsFalse(Rest20Questions.Same("1/2", "1 1/2")); Assert.IsFalse(Rest20Questions.Same("4.05", "4.50")); Assert.IsFalse(Rest20Questions.Same("2 hours", "2 hours 45 minutes"));
            Assert.IsTrue(Rest20Questions.Same("Kitchen scale", "kitchen  scale")); Assert.IsFalse(Rest20Questions.Same("kitchen scale", "measuring cups"));
        }

        [Test] public void Plurals_OnCardsAndButtons()
        {
            Assert.AreEqual("2 cups", Rest20Questions.Amount(Fr.Parse("2"), "cup")); Assert.AreEqual("1 cup", Rest20Questions.Amount(Fr.Parse("1"), "cup"));
            Assert.AreEqual("1 1/2 cups", Rest20Questions.Amount(Fr.Parse("1 1/2"), "cup")); Assert.AreEqual("1/2 cup", Rest20Questions.Amount(Fr.Parse("1/2"), "cup"));
            Assert.AreEqual("500 milliliters", Rest20Questions.Amount(Fr.Parse("500"), "ml")); Assert.AreEqual("1 tablespoon", Rest20Questions.Amount(Fr.Parse("1"), "tbsp"));
            Assert.AreEqual("1 egg", Rest20Questions.Amount(Fr.Parse("1"), "count", "eggs")); Assert.AreEqual("2 eggs", Rest20Questions.Amount(Fr.Parse("2"), "count", "egg"));
            Assert.AreEqual("3 tortillas", Rest20Questions.Amount(Fr.Parse("3"), "count", "tortillas"));
        }

        [Test] public void Options_NeverShowTwoEqualValues()
        {
            Rest20Data d = Load();
            foreach (Question q in d.questions)
            {
                string right = Rest20Questions.Compute(d, q);
                List<string> o = Rest20Questions.Options(d, q, right, 3);
                for (int i = 0; i < o.Count; i++) for (int j = i + 1; j < o.Count; j++) Assert.IsFalse(Rest20Questions.Same(o[i], o[j]), q.id + ": " + o[i] + " = " + o[j]);
            }
        }

        [Test] public void Countable_NeverScaledToAFraction()
        {
            // TEXT1 (advisor 110): no 1 1/2 eggs or tortillas, for any table the room can seat (1 to 6 guests) and any start
            Rest20Data d = Load(); int counted = 0;
            foreach (Dish x in d.dishes) for (int g = 1; g <= 6; g++) for (int st = 0; st < 4; st++)
            {
                Fr v; Ing i = Rest20Rules.PickIng(x, g, st, out v);
                if (i == null) continue;
                if (i.unit == "count") { counted++; Assert.IsTrue(v.IsWhole, x.id + " " + i.name + " for " + g + ": " + v.Mixed()); }
            }
            Assert.Greater(counted, 0);
            Assert.IsNull(Rest20Rules.PickIng(new Dish { id = "t", ingredients = new List<Ing> { new Ing { name = "eggs", unit = "count", amount = Fr.Of(1) } } }, 3, 0, out _));
        }

        [Test] public void TwoBoxClock_HasLabelsBreadAndEggs()
        {
            Rest20Data d = Load(); Question q = d.questions.Find(x => x.id == "rest.clock.008");
            Assert.IsNotNull(q); CollectionAssert.AreEqual(new[] { "bread", "eggs" }, q.labels); Assert.AreEqual("12:10 pm|12:25 pm", Rest20Questions.Compute(d, q));
        }

        [Test] public void Till_HasItsOwnSwitch_OnByDefault()
        {
            Rest20Data d = Load(); Assert.IsTrue(d.tillOn);
            SaveBlob b = SaveBlob.Defaults("2026-12-12");
            foreach (Customer c in Rest20Rules.MakeShift(d, b, 1)) Assert.IsNotNull(c.Till);
            d.tillOn = false;
            foreach (Customer c in Rest20Rules.MakeShift(d, b, 1)) Assert.IsNull(c.Till);
            string off = File.ReadAllText(Path.Combine(Dir, "restaurant_scratch.json")).Replace("\"till_questions\": \"on\"", "\"till_questions\": \"off\"");
            Assert.IsFalse(Rest20Data.Parse(off).tillOn);
        }

        [Test] public void Coins_AFullDayIsAtMostAbout150()
        {
            // TEXT1 (advisor 110, decision 3): 3 paid shifts, every answer first try, 3 stars
            SaveBlob b = SaveBlob.Defaults("2026-12-12"); var st = new Rest20State(); long before = b.Fans.Coins; int ans = 14;
            int shift = ans * Rest20Rules.AnswerCoins(true, false);
            for (int i = 0; i < 4; i++) Rest20Rules.Finish(b, st, "2026-12-12", shift, 3);
            Assert.LessOrEqual(b.Fans.Coins - before, 150); Assert.Greater(b.Fans.Coins - before, 100);
            Assert.AreEqual(2, Rest20Rules.AnswerCoins(true, false)); Assert.AreEqual(1, Rest20Rules.AnswerCoins(false, true)); Assert.AreEqual(0, Rest20Rules.AnswerCoins(false, false));
            var st2 = new Rest20State(); SaveBlob b2 = SaveBlob.Defaults("2026-12-12"); long b2c = b2.Fans.Coins;
            for (int i = 0; i < 3; i++) Rest20Rules.Finish(b2, st2, "2026-12-12", 500, 3);
            Assert.AreEqual(Rest20Rules.DayCoinCap, b2.Fans.Coins - b2c, "the day never pays more than the cap");
        }

        [Test] public void LeaveConfirm_IsTheAdvisorsLine()
        {
            Assert.AreEqual("coins are paid at the end of the shift. leave anyway?", Rest20Room.LeaveLine);
            Assert.AreEqual("Coins are paid at the end of the shift. Leave anyway?", WorldTour.Game.Ui.Ui12.Sentence(Rest20Room.LeaveLine));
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
                    if (q.kind == "clock" && q.calc["op"].String == "elapsed") Assert.IsFalse(o.Exists(x => x.Length < 3 && char.IsDigit(x[0])), q.id + " filler buttons");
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
