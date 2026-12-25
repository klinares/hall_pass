using NUnit.Framework;
using UnityEngine;

namespace WorldTour.World.Bake22.Bench.Tests
{
    /// <summary>The gesture and geometry rules, with no scene: sloppy paths, a lifted finger, a second finger, focus lost mid-drag.</summary>
    public class BenchRulesTests
    {
        const float Dt = 1f / 30f;

        /// <summary>A drag through the points, with a wobble, ending in a release.</summary>
        static void Drag(Gesture g, System.Action<Grip> each, Vector2 a, Vector2 b, float wobble = 0f, int steps = 10, bool release = true)
        {
            each(g.Feed(true, true, false, a, Dt));
            for (int i = 1; i <= steps; i++)
            {
                Vector2 p = Vector2.Lerp(a, b, (float)i / steps) + (i < steps ? new Vector2((i % 2 == 0 ? wobble : -wobble), (i % 3 - 1) * wobble) : Vector2.zero);
                each(g.Feed(true, false, false, p, Dt));
            }
            if (release) each(g.Feed(false, false, true, b, Dt));
        }
        static void Tap(Gesture g, System.Action<Grip> each, Vector2 a) { each(g.Feed(true, true, false, a, Dt)); each(g.Feed(false, false, true, a, Dt)); }

        [Test] public void Gesture_NeedsAFreshPress_SoAFingerAlreadyDownDoesNothing()
        {
            var g = new Gesture();
            Assert.AreEqual(Grip.None, g.Feed(true, false, false, Vector2.zero, Dt));
            Assert.IsFalse(g.Active);
        }

        [Test] public void Gesture_ASecondPressDoesNotRestart_AndAJumpIsCapped()
        {
            var g = new Gesture();
            g.Feed(true, true, false, Vector2.zero, Dt);
            Assert.AreEqual(Grip.Held, g.Feed(true, true, false, new Vector2(5f, 0f), Dt));
            Assert.AreEqual(Vector2.zero, g.Start);
            Assert.LessOrEqual(g.Travel, Gesture.MaxStep + 0.001f);
        }

        [Test] public void Gesture_ALiftedFingerWithNoReleaseEvent_Ends_AndAbortDrops()
        {
            var g = new Gesture();
            g.Feed(true, true, false, Vector2.zero, Dt);
            Assert.AreEqual(Grip.Ended, g.Feed(false, false, false, Vector2.zero, Dt));
            g.Feed(true, true, false, Vector2.zero, Dt);
            Assert.IsTrue(g.Abort());
            Assert.IsFalse(g.Abort());
            Assert.AreEqual(Grip.None, g.Feed(true, false, false, Vector2.one, Dt));
        }

        [Test] public void Fractions_AreProper()
        {
            Assert.AreEqual("0", new Frac(0, 4).Plain());
            Assert.AreEqual("1/2", new Frac(2, 4).Plain());
            Assert.AreEqual("3/4", new Frac(3, 4).Plain());
            Assert.AreEqual("1 1/4", new Frac(5, 4).Plain());
            Assert.AreEqual("250", new Frac(250, 1).Plain());
            Assert.AreEqual("<sup>3</sup>/<sub>4</sub>", new Frac(3, 4).Rich());
        }

        [Test] public void Measure_ThreeQuarterScoops_MakeThreeQuarters_AndOvershootIsFixable()
        {
            var m = new MeasureModel(3, 4, 1, 4, "cup");
            for (int i = 0; i < 3; i++) m.Hold(true, 0f);
            Assert.IsTrue(m.AtLine); Assert.AreEqual("3/4", m.Now.Plain()); Assert.AreEqual(0, m.Overshoots);
            m.Hold(true, 0f);
            Assert.IsTrue(m.Over); Assert.IsFalse(m.AtLine);
            Assert.IsTrue(m.TakeBack());
            Assert.IsTrue(m.AtLine); Assert.AreEqual(2, BenchStars.Measure(m.Overshoots));
        }

        [Test] public void Measure_HoldingAScoopStopsAtTheLine()
        {
            var m = new MeasureModel(1, 2, 1, 4, "cup");
            m.Hold(true, 0f);
            for (int i = 0; i < 200; i++) m.Hold(false, Dt);
            Assert.IsTrue(m.AtLine); Assert.AreEqual(3, BenchStars.Measure(m.Overshoots));
        }

        [Test] public void Measure_PouringStopsAtTheLineForAMoment()
        {
            var m = new MeasureModel(250, 1, 10, 1, "g");
            m.Hold(true, 0f);
            int frames = 0;
            while (!m.AtLine && frames < 400) { m.Hold(false, Dt); frames++; }
            Assert.AreEqual(250, m.Amount);
            for (int i = 0; i < 15; i++) m.Hold(false, Dt);   // half a second more
            Assert.AreEqual(250, m.Amount);
            for (int i = 0; i < 30; i++) m.Hold(false, Dt);
            Assert.IsTrue(m.Over);
            while (m.Over) m.TakeBack();
            Assert.AreEqual(250, m.Amount);
            for (int i = 0; i < 600; i++) m.Hold(false, Dt);
            Assert.LessOrEqual(m.Amount, m.Capacity);
        }

        [Test] public void Measure_AToolThatCannotReachExactlyStillFinishes()
        {
            var m = new MeasureModel(3, 4, 1, 3, "cup");
            m.Add(); m.Add();
            Assert.IsTrue(m.AtLine);
        }

        [Test] public void Knead_SloppyPushAndPullGetsSmooth_FarAwayDoesNothing_CancelLetsGo()
        {
            var k = new KneadModel(); var g = new Gesture();
            Drag(g, e => k.Feed(g, e), new Vector2(0.8f, 0.4f), new Vector2(0.4f, 0.4f));
            Assert.AreEqual(0f, k.Done);
            for (int i = 0; i < 20 && !k.Complete; i++) Drag(g, e => k.Feed(g, e), new Vector2(0f, -0.1f), new Vector2(0.05f, 0.25f), 0.03f);
            Assert.IsTrue(k.Complete); Assert.AreEqual(1f, k.Smooth);
            Drag(g, e => k.Feed(g, e), Vector2.zero, Vector2.one * 0.2f, 0f, 5, false);
            g.Abort(); k.Feed(g, Grip.Cancelled);
            Assert.IsFalse(k.Holding);
        }

        [Test] public void Knead_TapsAloneFinishInTheEnd()
        {
            var k = new KneadModel(); var g = new Gesture();
            for (int i = 0; i < 40 && !k.Complete; i++) Tap(g, e => k.Feed(g, e), Vector2.zero);
            Assert.IsTrue(k.Complete);
        }

        [Test] public void Fold_ThreeFolds_Make_27Layers()
        {
            var f = new FoldModel(3, 1.2f); var g = new Gesture();
            var seen = new System.Collections.Generic.List<int> { f.Layers };
            for (int i = 0; i < 3; i++)
            {
                Drag(g, e => f.Feed(g, e), new Vector2(-0.5f, 0.1f), new Vector2(0.05f, -0.15f), 0.04f);
                Drag(g, e => f.Feed(g, e), new Vector2(0.45f, -0.2f), new Vector2(-0.1f, 0.2f), 0.04f);
                seen.Add(f.Layers);
            }
            CollectionAssert.AreEqual(new[] { 1, 3, 9, 27 }, seen);
            Assert.IsTrue(f.Complete);
        }

        [Test] public void Fold_AShortDragSpringsBack_AndAfterTwoMissesATapFolds()
        {
            var f = new FoldModel(1, 1.2f); var g = new Gesture();
            Drag(g, e => f.Feed(g, e), new Vector2(-0.4f, 0f), new Vector2(-0.3f, 0f));
            Drag(g, e => f.Feed(g, e), new Vector2(-0.4f, 0f), new Vector2(-0.3f, 0f));
            Assert.AreEqual(0, f.Side); Assert.AreEqual(2, f.Misses); Assert.AreEqual(0f, f.Turn);
            Tap(g, e => f.Feed(g, e), new Vector2(-0.4f, 0f));
            Assert.AreEqual(1, f.Side);
        }

        [Test] public void Fold_LostFocusMidDragKeepsTheCount()
        {
            var f = new FoldModel(2, 1.2f); var g = new Gesture();
            Drag(g, e => f.Feed(g, e), new Vector2(-0.4f, 0f), new Vector2(0.2f, 0f), 0f, 8, false);
            Assert.Greater(f.Turn, 0f);
            g.Abort(); f.Feed(g, Grip.Cancelled);
            Assert.AreEqual(0f, f.Turn); Assert.AreEqual(0, f.Side); Assert.IsFalse(f.Holding);
        }

        [Test] public void Cut_SlantedSloppyLinesSnapToEqualPieces()
        {
            var c = new CutModel(4, 1.2f, 0.45f); var g = new Gesture();
            float[] xs = { -0.31f, 0.02f, 0.29f };
            foreach (float x in xs) Drag(g, e => { if (e == Grip.Ended) c.Release(g); }, new Vector2(x - 0.03f, 0.3f), new Vector2(x + 0.03f, -0.3f), 0.02f);
            Assert.IsTrue(c.Complete);
            Assert.AreEqual(0.25f, c.Cuts[0], 1e-4f); Assert.AreEqual(0.5f, c.Cuts[1], 1e-4f); Assert.AreEqual(0.75f, c.Cuts[2], 1e-4f);
            Assert.AreEqual(3, BenchStars.Cut(c.Worst()));
        }

        [Test] public void Cut_ALineAlongOrBesideTheDoughIsNotACut_UnevenStaysUneven_ATapTakesBack()
        {
            var c = new CutModel(2, 1.2f, 0.45f); var g = new Gesture();
            System.Action<Grip> rel = e => { if (e == Grip.Ended) c.Release(g); };
            Drag(g, rel, new Vector2(-0.4f, 0f), new Vector2(0.4f, 0.02f));
            Drag(g, rel, new Vector2(0f, 0.3f), new Vector2(0.01f, 0.8f));
            Drag(g, rel, new Vector2(0.9f, 0.3f), new Vector2(0.9f, -0.3f));
            Assert.AreEqual(0, c.Count);
            Drag(g, rel, new Vector2(-0.3f, 0.3f), new Vector2(-0.3f, -0.3f));
            Assert.AreEqual(1, c.Count); Assert.AreEqual(0.25f, c.Cuts[0], 1e-4f);
            Assert.AreEqual(1, BenchStars.Cut(c.Worst()));
            Tap(g, rel, new Vector2(-0.28f, 0.05f));
            Assert.AreEqual(0, c.Count); Assert.AreEqual(1, c.TakeBacks);
        }

        [Test] public void Cut_TheSameLineTwiceCountsOnce()
        {
            var c = new CutModel(4, 1.2f, 0.45f); var g = new Gesture();
            System.Action<Grip> rel = e => { if (e == Grip.Ended) c.Release(g); };
            Drag(g, rel, new Vector2(0f, 0.3f), new Vector2(0f, -0.3f));
            Drag(g, rel, new Vector2(0.01f, 0.3f), new Vector2(0.01f, -0.3f));
            Assert.AreEqual(1, c.Count);
        }

        [Test] public void Shape_RollingKeepsProgressBetweenDrags_ThenSlashes()
        {
            var s = new ShapeModel("baguette", 2); var g = new Gesture();
            System.Action<Grip> feed = e => s.Feed(g, e);
            Vector2 a = s.At[0];
            Drag(g, feed, a + new Vector2(0f, -0.2f), a + new Vector2(0.03f, 0f), 0.01f);
            float half = s.Rolled[0];
            Assert.Greater(half, 0.2f); Assert.Less(half, 1f);
            for (int p = 0; p < 2; p++)
                for (int i = 0; i < 6 && s.Rolled[p] < 1f; i++) Drag(g, feed, s.At[p] + new Vector2(0f, -0.2f), s.At[p] + new Vector2(0f, 0.2f), 0.02f);
            Assert.IsTrue(s.AllRolled); Assert.IsFalse(s.Complete);
            for (int p = 0; p < 2; p++)
                for (int i = 0; i < 3; i++) Drag(g, feed, s.At[p] + new Vector2(-0.1f, (i - 1) * 0.1f), s.At[p] + new Vector2(0.1f, (i - 1) * 0.1f + 0.04f));
            Assert.IsTrue(s.Complete);
            Assert.AreEqual(3, s.Look.Slashes.Count);
        }

        [Test] public void Shape_ATartShellIsPressedByTaps_AndCancelLetsGo()
        {
            var s = new ShapeModel("strawberry_tart", 1); var g = new Gesture();
            Drag(g, e => s.Feed(g, e), Vector2.zero, new Vector2(0.05f, 0f), 0f, 3, false);
            g.Abort(); s.Feed(g, Grip.Cancelled);
            Assert.AreEqual(-1, s.Active);
            for (int i = 0; i < 6; i++) Tap(g, e => s.Feed(g, e), new Vector2(0.1f, 0.1f));
            Assert.IsTrue(s.Complete);
        }

        [Test] public void SlashYaw_AcrossIsZero()
        {
            Assert.AreEqual(0f, ShapeModel.SlashYaw(90f), 0.001f);
            Assert.AreEqual(0f, ShapeModel.SlashYaw(-90f), 0.001f);
            Assert.AreEqual(-45f, ShapeModel.SlashYaw(45f), 0.001f);
            Assert.AreEqual(45f, ShapeModel.SlashYaw(-45f), 0.001f);
        }

        [Test] public void Bake_PaleGoldenDeep_CalmWaits_AStallDoesNotBurn()
        {
            var b = new BakeModel(12f, 6f, false);
            for (int i = 0; i < 180; i++) b.Tick(Dt);
            Assert.IsTrue(b.Pale); b.TakeOut(); float at = b.Level;
            b.Tick(5f); Assert.AreEqual(at, b.Level);
            b.BackIn();
            for (int i = 0; i < 250; i++) b.Tick(Dt);
            Assert.AreEqual(1f, b.Level, 1e-3f); Assert.AreEqual(3, BenchStars.Bake(b.Level));
            for (int i = 0; i < 2000; i++) b.Tick(Dt);
            Assert.AreEqual(BakeModel.Deep, b.Level, 1e-3f); Assert.IsTrue(b.Dark); Assert.AreEqual(2, BenchStars.Bake(b.Level));
            var calm = new BakeModel(12f, 6f, true);
            for (int i = 0; i < 3000; i++) calm.Tick(Dt);
            Assert.AreEqual(1f, calm.Level, 1e-3f);
            var stalled = new BakeModel(12f, 6f, false); stalled.Tick(600f);
            Assert.Less(stalled.Level, 0.1f);
        }

        [Test] public void Decorate_PlaceMoveRemoveUndo()
        {
            var d = new DecorateModel("1|100||", 0.3f, 0.2f, 2, 's');
            Assert.IsFalse(d.CanFinish);
            Assert.IsTrue(d.Place('s', new Vector2(0.1f, 0.05f)));
            Assert.IsTrue(d.Place('c', new Vector2(-0.1f, 0f)));
            Assert.IsFalse(d.Place('c', new Vector2(0.9f, 0f)));
            Assert.IsTrue(d.CanFinish);
            int i = d.Pick(new Vector2(0.11f, 0.06f));
            Assert.AreEqual(0, i);
            d.Drop(i, new Vector2(0.9f, 0f));
            Assert.AreEqual(1, d.Look.Toppings.Count);
            Assert.IsTrue(d.Undo());
            Assert.AreEqual(2, d.Look.Toppings.Count);
            Assert.IsTrue(d.Undo()); Assert.IsTrue(d.Undo()); Assert.IsFalse(d.Undo());
            Assert.AreEqual(0, d.Look.Toppings.Count);
            Assert.AreEqual(100, d.Look.Bake);
        }

        [Test] public void Decorate_SpreadingIsOneUndo_AndAnEarlierStepsToppingsStay()
        {
            var first = new DecorateModel("1|100||", 0.3f, 0.2f, 1, 'c');
            for (int i = 0; i <= 10; i++) first.Spread('c', new Vector2(-0.2f + 0.04f * i, 0f));
            first.EndStroke();
            int dabs = first.Mine;
            Assert.Greater(dabs, 3);
            var second = new DecorateModel(first.Look.Encode(), 0.3f, 0.2f, 2, 's');
            Assert.AreEqual(dabs, second.Locked); Assert.AreEqual(0, second.Mine);
            Assert.AreEqual(-1, second.Pick(new Vector2(-0.2f, 0f)));
            second.Drop(0, new Vector2(0.9f, 0f));
            Assert.IsFalse(second.Undo());
            second.Place('s', Vector2.zero); second.Place('s', new Vector2(0.1f, 0f));
            Assert.IsTrue(second.CanFinish);
            StringAssert.StartsWith(first.Look.Encode(), second.Look.Encode());
            Assert.IsTrue(first.Undo());
            Assert.AreEqual(0, first.Mine);
        }

        [Test] public void Look_RoundTrips_StaysShort_AndJunkIsPlain()
        {
            var l = new BenchLook { Bake = 104 };
            for (int i = 0; i < 9; i++) l.AddSlash(0.2f, 30f);
            for (int i = 0; i < 90; i++) l.AddTopping(BenchLook.Kinds[i % 7], (i % 9) / 4f - 1f, (i % 5) / 2f - 1f);
            string s = l.Encode();
            Assert.LessOrEqual(s.Length, 200);
            var back = BenchLook.Decode(s);
            Assert.AreEqual(s, back.Encode());
            Assert.AreEqual(5, back.Slashes.Count); Assert.AreEqual(60, back.Toppings.Count);
            foreach (var junk in new[] { null, "", "x", "2|1||", "1|", "1|zz|!!|c!!qqq" })
                Assert.AreEqual(0, BenchLook.Decode(junk).Toppings.Count);
            Assert.AreEqual("1|||", new BenchLook().Encode());
        }

        [Test] public void Layout_TheSameAtTwiceTheSize_AndEveryButtonIsAFinger()
        {
            Assert.AreEqual(1f, BenchLayout.Scale(1194f, 834f), 1e-4f);
            Assert.AreEqual(2f, BenchLayout.Scale(2388f, 1668f), 1e-4f);
            Assert.AreEqual(BenchLayout.ToUnits(new Vector2(597f, 100f), 1194f, 834f), BenchLayout.ToUnits(new Vector2(1194f, 200f), 2388f, 1668f));
            Assert.GreaterOrEqual(BenchLayout.Button * BenchLayout.Scale(800f, 600f), BenchLayout.MinTouch);
        }
    }
}
