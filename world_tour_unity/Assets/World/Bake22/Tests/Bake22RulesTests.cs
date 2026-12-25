using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using WorldTour.Core.Maths.Gen;
using WorldTour.Core.Progress;
using WorldTour.World.Bake22.Bench;

namespace WorldTour.World.Bake22.Tests
{
    /// <summary>BAKE22: the parser, the rules, the save, the looks and the finger, on the real bakery.json.</summary>
    public class Bake22RulesTests
    {
        static BakeData Load() { return BakeData.Parse(File.ReadAllText(Path.Combine(Application.dataPath, "World/Bake22/Data/bakery.json"))); }

        [Test]
        public void The_file_reads_with_no_problems_and_three_first_recipes()
        {
            BakeData d = Load();
            Assert.IsEmpty(d.Problems, string.Join("; ", d.Problems));
            Assert.IsNotEmpty(d.Customers); Assert.IsNotEmpty(d.Words);
            Assert.AreEqual(3, d.Recipes.FindAll(r => !r.Later).Count);
            foreach (BakeRecipe r in d.Recipes)
                foreach (BakeStepData s in r.Steps) { Assert.IsTrue(d.Lines.ContainsKey(s.Line), s.Line); Assert.IsTrue(d.Lines.ContainsKey(s.Hint), s.Hint); }
        }

        [Test]
        public void A_bad_file_gives_problems_not_an_exception()
        {
            Assert.IsNotEmpty(BakeData.Parse("{").Problems);
            Assert.IsEmpty(BakeData.Parse("").Recipes);
        }

        [Test]
        public void Every_listed_size_measures_an_amount_the_tool_can_make()
        {
            BakeData d = Load();
            foreach (BakeRecipe r in d.Recipes)
                foreach (int size in r.Sizes)
                    for (int level = 1; level <= 3; level++)
                        foreach (StepSpec s in BakeRules.Steps(r, size, level, false))
                            if (s.Kind == StepKind.Measure)
                                Assert.IsTrue(BakeRules.Makeable(s.Unit, s.TargetNum, s.TargetDen, s.ToolNum, s.ToolDen), r.Id + " " + size + " " + s.TargetNum + "/" + s.TargetDen);
        }

        [Test]
        public void Every_orders_count_is_what_the_bench_makes_and_what_reaches_the_case()
        {
            BakeData d = Load();
            foreach (BakeRecipe r in d.Recipes)
                for (int level = 1; level <= 3; level++)
                    for (int pick = 0; pick < 6; pick++)
                    {
                        int n = BakeRules.OrderSize(r, level, pick);
                        string what = r.Id + " level " + level + " pick " + pick + " order of " + n;
                        List<StepSpec> steps = BakeRules.Steps(r, n, level, false);
                        int shaped = 0, cut = 0;
                        foreach (StepSpec s in steps)
                        {
                            if (s.Kind == StepKind.Shape) shaped = new ShapeModel(r.Id, s.Count).Pieces / (r.Id == "macaron" ? 2 : 1);   // two rounds make one macaron
                            if (s.Kind == StepKind.Cut) cut = new CutModel(s.Count, 1f, 1f).Pieces;
                        }
                        if (shaped > 0 && cut > 0) Assert.AreEqual(cut, shaped, what + ": cut and shaped differ");
                        Assert.AreEqual(n, shaped > 0 ? shaped : cut, what + ": the bench makes another number");
                        var shown = new BakeCase<int>(); int left;
                        for (int i = 0; i < BakeRules.Pieces(steps); i++) shown.Add(i, 12, out left);
                        Assert.AreEqual(n, shown.Items.Count, what + ": the case holds another number");
                        if (BakeRules.OneTin(r)) Assert.AreEqual(1, n, what);
                    }
            Assert.AreEqual(4, BakeRules.OrderSize(d.RecipeById("baguette"), 3, 0), "the harder orders stay for baguettes");
            Assert.AreEqual(8, BakeRules.OrderSize(d.RecipeById("croissant"), 3, 0), "and croissants");
        }

        [Test]
        public void The_case_has_no_gap_after_an_order_or_when_full()
        {
            var shown = new BakeCase<int>(); int left = 0; bool full = false;
            for (int i = 0; i < 14; i++) full = shown.Add(i, 12, out left);
            Assert.IsTrue(full); Assert.AreEqual(1, left); Assert.AreEqual(12, shown.Items.Count); Assert.AreEqual(2, shown.Items[0]);
            CollectionAssert.AreEqual(new[] { 10, 11, 12, 13 }, shown.Take(4));
            Assert.AreEqual(8, shown.Items.Count); Assert.AreEqual(9, shown.Items[7]);
            Assert.AreEqual(8, shown.Take(20).Count); Assert.IsEmpty(shown.Items);
        }

        [Test]
        public void Amounts_scale_as_exact_fractions_and_a_double_croissant_doubles()
        {
            BakeData d = Load();
            BakeRecipe c = d.RecipeById("croissant");
            StepSpec one = BakeRules.Steps(c, 4, 1, false)[0], two = BakeRules.Steps(c, 8, 1, false)[0];
            Assert.AreEqual(3, one.TargetNum); Assert.AreEqual(2, one.TargetDen);
            Assert.AreEqual(3, two.TargetNum); Assert.AreEqual(1, two.TargetDen);
            Assert.AreEqual(4, one.ToolDen);
        }

        [Test]
        public void Calm_unless_the_timer_is_on_and_level_one_has_the_longer_golden_time()
        {
            BakeRecipe r = Load().RecipeById("baguette");
            foreach (StepSpec s in BakeRules.Steps(r, 2, 1, false)) { Assert.IsTrue(s.Calm); Assert.AreEqual(8f, s.GoldenSeconds); }
            foreach (StepSpec s in BakeRules.Steps(r, 2, 2, true)) { Assert.IsFalse(s.Calm); Assert.AreEqual(6f, s.GoldenSeconds); }
        }

        static StepResult R(int q, bool hinted = false) { return new StepResult { Quality = q, Hinted = hinted }; }

        [Test]
        public void Stars_are_one_to_three()
        {
            Assert.AreEqual(3, BakeRules.StarsFor(new List<StepResult> { R(3), R(3), R(2) }));
            Assert.AreEqual(2, BakeRules.StarsFor(new List<StepResult> { R(3), R(3, true) }));
            Assert.AreEqual(2, BakeRules.StarsFor(new List<StepResult> { R(2), R(2) }));
            Assert.AreEqual(1, BakeRules.StarsFor(new List<StepResult> { R(1), R(1) }));
            Assert.AreEqual(1, BakeRules.StarsFor(new List<StepResult>()));
        }

        [Test]
        public void Three_paid_bakes_a_day_sixty_coins_and_free_bake_pays_nothing()
        {
            var blob = new SaveBlob(); var st = new BakeState();
            long coins = blob.Fans.Coins;
            Assert.AreEqual(0, BakeRules.Finish(blob, st, "2026-12-24", 3, false));
            Assert.AreEqual(20, BakeRules.Finish(blob, st, "2026-12-24", 3, true));
            Assert.AreEqual(20, BakeRules.Finish(blob, st, "2026-12-24", 3, true));
            Assert.AreEqual(20, BakeRules.Finish(blob, st, "2026-12-24", 3, true));
            Assert.AreEqual(0, BakeRules.Finish(blob, st, "2026-12-24", 3, true));
            Assert.AreEqual(0, BakeRules.Finish(blob, st, "2026-12-23", 3, true), "a clock set back pays nothing");
            Assert.AreEqual(coins + 60, blob.Fans.Coins);
            Assert.AreEqual(12, BakeRules.Finish(blob, st, "2026-12-25", 1, true));
            Assert.AreEqual(19, st.Stars); Assert.AreEqual(7, st.Bakes);
        }

        [Test]
        public void The_tart_opens_at_four_stars()
        {
            BakeData d = Load();
            Assert.AreEqual(2, BakeRules.OpenRecipes(d, 0).Count);
            Assert.AreEqual(3, BakeRules.OpenRecipes(d, 4).Count);
            Assert.AreEqual("strawberry_tart", BakeRules.Unlocks(d, 3, 6)[0].Id);
        }

        [Test]
        public void An_empty_state_adds_no_key_and_an_old_save_round_trips_byte_for_byte()
        {
            var blob = new SaveBlob();
            blob.Extra = JsonValue.Obj(); blob.Extra.Set("other", JsonValue.Num(5));
            JsonValue before = blob.Extra;
            BakeSave.Write(blob, BakeSave.Read(blob));
            Assert.AreSame(before, blob.Extra);
            Assert.IsNull(blob.Extra[BakeSave.SaveKey]);
        }

        [Test]
        public void The_state_reads_back_as_written_and_keeps_six_pastries()
        {
            var blob = new SaveBlob(); var st = new BakeState { Stars = 5, Bakes = 2, Day = "2026-12-24", DayBakes = 1, DayCoins = 16, Timer = true };
            Assert.IsTrue(BakeSave.Learn(st, "pain")); Assert.IsFalse(BakeSave.Learn(st, "pain"));
            st.Unlocked.Add("strawberry_tart");
            for (int i = 0; i < 8; i++) BakeSave.AddMade(st, "baguette", "1|" + i + "||");
            BakeSave.Write(blob, st);
            BakeState b = BakeSave.Read(blob);
            Assert.AreEqual(5, b.Stars); Assert.AreEqual(2, b.Bakes); Assert.AreEqual(16, b.DayCoins); Assert.IsTrue(b.Timer);
            CollectionAssert.AreEqual(new[] { "pain" }, b.Words); CollectionAssert.AreEqual(new[] { "strawberry_tart" }, b.Unlocked);
            Assert.AreEqual(BakeSave.WindowMax, b.Window.Count); Assert.AreEqual("1|7||", b.Window[0].Look);
        }

        [Test]
        public void Looks_join_over_the_steps_of_one_bake()
        {
            Assert.AreEqual("1|100|AB|cDE", BakeLook.Merge("1|100|AB|", "1|||cDE"));
            Assert.AreEqual("1|||cDEsFG", BakeLook.Merge("1|||cDE", "1|||sFG"));
            Assert.AreEqual("1|||cDEsFG", BakeLook.Merge("1|||cDE", "1|||cDEsFG"));
            Assert.AreEqual("1|100||", BakeLook.Golden(""));
            Assert.AreEqual("1|120||", BakeLook.Golden("1|120||"));
            Assert.AreEqual("", BakeLook.Clip("junk"));
        }

        [Test]
        public void A_tap_inside_one_frame_is_pressed_then_released_and_a_press_on_a_button_is_not_passed_on()
        {
            var f = new BakePointerFeed();
            BakePointer a = f.Step(false, true, new Vector2(1, 2), false), b = f.Step(false, false, Vector2.zero, false);
            Assert.IsTrue(a.Pressed && a.Down); Assert.IsTrue(b.Released && !b.Down); Assert.AreEqual(new Vector2(1, 2), b.Screen);
            BakePointer c = f.Step(true, true, Vector2.one, true), d = f.Step(true, false, Vector2.one, false), e = f.Step(false, false, Vector2.one, false);
            Assert.IsFalse(c.Pressed || c.Down || d.Down || e.Released);
            Assert.IsTrue(f.Step(true, true, Vector2.one, false).Pressed);
            Assert.IsTrue(f.LetGo().Released);
            Assert.IsFalse(f.Step(true, false, Vector2.one, false).Down);
        }
    }
}
