using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using WorldTour.Core.Maths.Gen;
using WorldTour.Core.Progress;
using WorldTour.World.Bake22.Bench;

namespace WorldTour.World.Bake22.Tests
{
    /// <summary>BAKES31: the four later bakes: approved words, amounts, opening, orders, judging, saves both ways, and that nothing can stick.</summary>
    public class BakeLaterTests
    {
        static readonly string[] Ids = { "eclair", "macaron", "madeleine", "dog_biscuit" };
        static BakeData Load() { return BakeData.Parse(File.ReadAllText(Path.Combine(Application.dataPath, "World/Bake22/Data/bakery.json"))); }

        static void Words(BakeData d, string id, string french, string english, params string[] lines)
        {
            BakeRecipe r = d.RecipeById(id);
            Assert.AreEqual(french, r.French); Assert.AreEqual(english, r.English);
            Assert.AreEqual(lines.Length, r.Steps.Count * 2, id);
            for (int i = 0; i < r.Steps.Count; i++)
            {
                Assert.AreEqual(lines[2 * i], d.Lines[r.Steps[i].Line], id + " step " + i);
                Assert.AreEqual(lines[2 * i + 1], d.Lines[r.Steps[i].Hint], id + " hint " + i);
            }
        }

        [Test] public void The_words_are_the_approved_ones()
        {
            BakeData d = Load();
            Words(d, "eclair", "un éclair", "chocolate eclair",
                "Press and hold to pour water, up to the line.", "Count up in tens. Slow down near the line.",
                "Drag the spoon around the bowl until it is smooth.", "Big circles, all the way around.",
                "Drag to pipe each long, straight eclair.", "Make them all about the same length.",
                "Watch the oven. When it is golden, drag it out.", "Look for a warm color, like honey.",
                "Drag along each one to spread the chocolate.", "One slow drag from end to end.");
            Words(d, "macaron", "un macaron", "almond sandwich cookie",
                "Press and hold to pour almond flour, up to the line.", "Count up in tens. Slow down near the line.",
                "Drag the spoon around the bowl until it is smooth.", "Big circles, all the way around.",
                "Press to pipe small rounds on the tray.", "Two rounds make one macaron.",
                "Watch the oven. When it is golden, drag it out.", "Look for a warm color, like honey.",
                "Press to fill them, then add the tops.", "A little filling goes in the middle.");
            Words(d, "madeleine", "une madeleine", "little shell cake",
                "Press and hold to pour flour, up to the line.", "Count up in tens. Slow down near the line.",
                "Drag the spoon around the bowl until it is smooth.", "Big circles, all the way around.",
                "Press each shell to fill it with batter.", "Fill one row, then the next.",
                "Watch the oven. When it is golden, drag it out.", "Look for a warm color, like honey.",
                "Drag to shake sugar on top, if you like.", "Some or none. You are the baker.");
            Words(d, "dog_biscuit", "un biscuit pour chien", "dog biscuit",
                "Press the flour to scoop, up to the line.", "Four quarter cups make one cup. Count as you scoop.",
                "Drag the dough away and back until it is smooth.", "Long pushes and pulls work best.",
                "Drag across the dough to cut equal biscuits.", "Look at the bottom edges. Make them match.",
                "Watch the oven. When it is golden, drag it out.", "Look for a warm color, like honey.");
            Assert.AreEqual("Flour, pumpkin and egg. A plain treat for dogs.", d.Lines["note.dog"]);
        }

        static StepSpec Measure(BakeData d, string id, int size) { return BakeRules.Steps(d.RecipeById(id), size, 1, false)[0]; }

        [Test] public void Amounts_are_the_approved_table()
        {
            BakeData d = Load();
            foreach (var a in new[] { new object[] { "eclair", 4, 120, 1, "ml", 10, 1 }, new object[] { "eclair", 8, 240, 1, "ml", 10, 1 },
                new object[] { "macaron", 4, 30, 1, "g", 10, 1 }, new object[] { "madeleine", 8, 70, 1, "g", 10, 1 }, new object[] { "dog_biscuit", 8, 1, 1, "cup", 1, 4 } })
            {
                StepSpec s = Measure(d, (string)a[0], (int)a[1]);
                Assert.AreEqual(StepKind.Measure, s.Kind);
                Assert.AreEqual((int)a[2], s.TargetNum, (string)a[0]); Assert.AreEqual((int)a[3], s.TargetDen); Assert.AreEqual((string)a[4], s.Unit);
                Assert.AreEqual((int)a[5], s.ToolNum); Assert.AreEqual((int)a[6], s.ToolDen);
            }
        }

        [Test] public void They_open_at_10_16_22_28_stars_and_each_switch_keeps_one_off()
        {
            BakeData d = Load();
            CollectionAssert.AreEqual(new[] { "eclair" }, BakeRules.Unlocks(d, 9, 10).ConvertAll(r => r.Id));
            CollectionAssert.AreEqual(new[] { "madeleine" }, BakeRules.Unlocks(d, 15, 16).ConvertAll(r => r.Id));
            CollectionAssert.AreEqual(new[] { "macaron" }, BakeRules.Unlocks(d, 21, 22).ConvertAll(r => r.Id));
            CollectionAssert.AreEqual(new[] { "dog_biscuit" }, BakeRules.Unlocks(d, 27, 28).ConvertAll(r => r.Id));
            Assert.AreEqual(7, BakeRules.OpenRecipes(d, 28).Count);
            bool was = BakeLater.Macaron;
            try
            {
                BakeLater.Macaron = false;
                Assert.AreEqual(6, BakeRules.OpenRecipes(d, 28).Count);
                Assert.IsFalse(BakeRules.Offered(d.RecipeById("macaron")));
                Assert.AreEqual(0, BakeRules.Unlocks(d, 21, 22).Count);
            }
            finally { BakeLater.Macaron = was; }
        }

        [Test] public void Dog_biscuits_are_ordered_only_by_the_customer_with_a_dog()
        {
            BakeData d = Load();
            foreach (BakeCustomer c in d.Customers)
            {
                Assert.AreEqual(BakeLater.DogOwnerId, BakeLater.Customer(d, d.RecipeById("dog_biscuit"), c).Id);
                Assert.AreSame(c, BakeLater.Customer(d, d.RecipeById("eclair"), c));
            }
            StringAssert.Contains("My dog is waiting", BakeLater.Customer(d, d.RecipeById("dog_biscuit"), d.Customers[0]).Line);
        }

        [Test] public void Every_later_bake_has_its_steps_and_the_first_three_keep_theirs()
        {
            BakeData d = Load();
            foreach (BakeRecipe r in d.Recipes)
                foreach (StepSpec s in BakeRules.Steps(r, r.Serves, 1, false))
                {
                    IBakeStep later = LaterSteps.Make(s);
                    if (!r.Later) Assert.IsNull(later, r.Id);
                    if (s.LineId == "step.stir") Assert.IsInstanceOf<StirStep>(later);
                    if (s.Kind == StepKind.Decorate && r.Later) Assert.IsNotNull(later, r.Id);
                    if (s.Kind == StepKind.Shape && r.Later) Assert.IsNotNull(later, r.Id);
                }
        }

        [Test] public void Saves_are_safe_both_ways()
        {
            // an old save, with no key: nothing later is open and no key appears
            var old = new SaveBlob();
            BakeState st = BakeSave.Read(old);
            BakeSave.Write(old, st);
            Assert.IsTrue(old.Extra == null || old.Extra.Kind != JsonKind.Object || old.Extra[BakeSave.SaveKey] == null);
            Assert.AreEqual(2, BakeRules.OpenRecipes(Load(), st.Stars).Count);
            // a save with them: the same key and fields as before (nothing new is written), so the older build reads it
            var blob = new SaveBlob(); st = new BakeState { Stars = 30, Bakes = 9 };
            string[] looks = { "1|100||kgg", "1|100||cgg", "1|100||pgg", "1|100||" };
            for (int i = 0; i < Ids.Length; i++) { BakeSave.AddMade(st, Ids[i], looks[i]); st.Unlocked.Add(Ids[i]); BakeSave.Learn(st, Ids[i] == "dog_biscuit" ? "biscuit_chien" : Ids[i]); }
            BakeSave.Write(blob, st);
            foreach (string k in blob.Extra[BakeSave.SaveKey].Keys) CollectionAssert.Contains(new[] { "v", "stars", "bakes", "day", "dayBakes", "dayCoins", "timer", "words", "unlocked", "window" }, k);
            BakeState back = BakeSave.Read(blob);
            Assert.AreEqual(4, back.Window.Count);
            // every saved piece has a shape and a look the older build knows
            foreach (BakeMade m in back.Window)
            {
                BakeFoodData plain = BakeFoodShapes.Pastry(m.Recipe, 1f, null, true);
                Assert.IsNotNull(plain, m.Recipe);
                Assert.IsTrue(BakeLook.Is(m.Look));
                BakeFoodShapes.Toppings(m.Recipe, 1f, plain, BakeFoodLookData.Parse(m.Look), true);
                Assert.LessOrEqual(plain.Triangles, BakeFoodShapes.CaseBudget * 2, m.Recipe);
            }
        }

        [Test] public void Dog_biscuit_dough_is_pumpkin_orange_and_bakes_golden_brown()
        {
            Color raw = BakeLaterShapes.Pumpkin(0f, 0.5f), baked = BakeLaterShapes.Pumpkin(1f, 0.5f);
            foreach (Color c in new[] { raw, baked }) Assert.IsTrue(c.r > c.g + 0.15f && c.g > c.b + 0.1f, c.ToString());
            Assert.Less(baked.g, raw.g);
            foreach (string id in new[] { "pumpkin_ball", "pumpkin_sheet", "pumpkin_piece", "egg" }) Assert.IsNotNull(BakeFoodShapes.Tool(id), id);
        }

        [Test] public void Extra_shapes_exist()
        {
            foreach (string id in new[] { "batter_eclair", "batter_macaron", "batter_madeleine", "water", "lump", "spoon", "mould", "piping_ring", "round_macaron", "filling_dot", "shaker" })
            {
                BakeFoodData t = BakeFoodShapes.Tool(id);
                Assert.IsNotNull(t, id); Assert.Greater(t.Triangles, 0, id); Assert.Less(t.Triangles, BakeFoodShapes.BenchBudget, id);
            }
            foreach (string id in new[] { "macaron_shells", "macaron_bottom", "macaron_top" }) Assert.IsNotNull(BakeFoodShapes.Pastry(id, 0.5f, null, false), id);
            Assert.IsNull(BakeFoodShapes.Pastry("nothing", 1f, null, false));
            Assert.IsNull(BakeFoodShapes.Tool("nothing"));
        }

        const float Dt = 1f / 30f;
        static void Drag(Gesture g, System.Action<Grip> each, Vector2 a, Vector2 b)
        {
            each(g.Feed(true, true, false, a, Dt));
            for (int i = 1; i <= 8; i++) each(g.Feed(true, false, false, Vector2.Lerp(a, b, i / 8f), Dt));
            each(g.Feed(false, false, true, b, Dt));
        }
        static void Tap(Gesture g, System.Action<Grip> each, Vector2 a) { each(g.Feed(true, true, false, a, Dt)); each(g.Feed(false, false, true, a, Dt)); }

        [Test] public void Piping_is_judged_on_equal_lengths_like_cutting()
        {
            var even = new PipeModel(4); var uneven = new PipeModel(4); var g = new Gesture();
            for (int i = 0; i < 4; i++)
            {
                float x = Lanes.X(i, 4);
                Drag(g, e => { if (e == Grip.Ended) even.Release(g); }, new Vector2(x, -0.18f), new Vector2(x + 0.02f, 0.17f + 0.01f * i));
                Drag(g, e => { if (e == Grip.Ended) uneven.Release(g); }, new Vector2(x, -0.18f), new Vector2(x, i == 0 ? -0.04f : 0.18f));
            }
            Assert.IsTrue(even.Complete && uneven.Complete);
            Assert.AreEqual(3, BenchStars.Cut(even.Worst()));
            Assert.AreEqual(1, BenchStars.Cut(uneven.Worst()));
            Tap(g, e => { if (e == Grip.Ended) uneven.Release(g); }, new Vector2(Lanes.X(0, 4), 0f));
            Assert.AreEqual(3, uneven.Count, "a tap on one takes it back");
            Drag(g, e => { if (e == Grip.Ended) uneven.Release(g); }, new Vector2(Lanes.X(0, 4), -0.18f), new Vector2(Lanes.X(0, 4), 0.18f));
            Assert.AreEqual(3, BenchStars.Cut(uneven.Worst()), "piped again, alike");
        }

        [Test] public void Taps_alone_finish_every_new_step()
        {
            var g = new Gesture();
            var stir = new StirModel();
            for (int i = 0; i < 40 && !stir.Complete; i++) Tap(g, e => stir.Feed(g, e), Vector2.zero);
            Assert.IsTrue(stir.Complete, "stir");
            foreach (int n in new[] { 4, 8 })
            {
                var pipe = new PipeModel(n);
                for (int i = 0; i < n; i++) for (int k = 0; k < 4 && pipe.Length[i] <= 0f; k++) Tap(g, e => { if (e == Grip.Ended) pipe.Release(g); }, new Vector2(Lanes.X(i, n), 0f));
                Assert.IsTrue(pipe.Complete, "pipe " + n);
                var spread = new SpreadModel(n);
                for (int i = 0; i < n; i++) for (int k = 0; k < 3 && !spread.Done(i); k++) Tap(g, e => spread.Feed(g, e), new Vector2(Lanes.X(i, n), 0f));
                Assert.IsTrue(spread.Complete, "spread " + n);
            }
            foreach (bool macaron in new[] { true, false })
            {
                var spots = new SpotsModel(macaron);
                Tap(g, e => spots.Feed(g, e), spots.At[0]);
                Assert.AreEqual(1, spots.Count, "one tap, one place");
                for (int i = 1; i < 8; i++) Tap(g, e => spots.Feed(g, e), spots.At[i]);
                Assert.IsTrue(spots.Complete, "spots");
                var lost = new SpotsModel(macaron);
                for (int i = 0; i < 20 && !lost.Complete; i++) Tap(g, e => lost.Feed(g, e), new Vector2(0f, 0.4f));
                Assert.IsTrue(lost.Complete, "taps between the places get there too");
            }
            var sandwich = new SandwichModel();
            for (int i = 0; i < 4; i++) for (int k = 0; k < 2; k++) Tap(g, e => sandwich.Feed(g, e), new Vector2(SandwichModel.X(i), 0f));
            Assert.IsTrue(sandwich.Complete);
        }

        [Test] public void Drags_finish_them_too_and_a_lost_focus_is_let_go()
        {
            var g = new Gesture();
            var stir = new StirModel();
            System.Action<Grip> feed = e => stir.Feed(g, e);
            feed(g.Feed(true, true, false, new Vector2(0.2f, 0f), Dt));
            for (int i = 1; i <= 200 && !stir.Complete; i++) feed(g.Feed(true, false, false, new Vector2(Mathf.Cos(i * 0.3f), Mathf.Sin(i * 0.3f)) * 0.2f, Dt));
            Assert.IsTrue(stir.Complete, "circles");
            g.Abort(); stir.Feed(g, Grip.Cancelled); Assert.IsFalse(stir.Holding);
            var spread = new SpreadModel(4);
            for (int i = 0; i < 4; i++) Drag(g, e => spread.Feed(g, e), new Vector2(Lanes.X(i, 4), -0.18f), new Vector2(Lanes.X(i, 4), 0.14f));
            Assert.IsTrue(spread.Complete, "one slow drag each");
            var spots = new SpotsModel(false);
            Drag(g, e => spots.Feed(g, e), spots.At[0], spots.At[3]);
            Drag(g, e => spots.Feed(g, e), spots.At[4], spots.At[7]);
            Assert.GreaterOrEqual(spots.Count, 4, "a drag fills what it passes");
        }
    }
}
