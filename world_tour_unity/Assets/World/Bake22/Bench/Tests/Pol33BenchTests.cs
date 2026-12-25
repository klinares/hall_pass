using NUnit.Framework;
using UnityEngine;

namespace WorldTour.World.Bake22.Bench.Tests
{
    /// <summary>POL33: the jug clears the heap while it pours; the oven shows the tray's count.</summary>
    public class Pol33BenchTests
    {
        [TearDown] public void TearDown() { OvenTray.Reset(); }

        static StepSpec S(StepKind kind, string id, int count) { return new StepSpec { Kind = kind, RecipeId = id, Count = count }; }

        [Test] public void PouringJug_LipStaysAboveTheHeap()
        {
            // the jug's lip in its own space (jug mesh scaled to 0.34 by 0.32), tipped 55 degrees as the measuring step does; the heap's top is 0.26
            float cos = Mathf.Cos(55f * Mathf.Deg2Rad), sin = Mathf.Sin(55f * Mathf.Deg2Rad), lipY = -0.143f * sin + 0.32f * cos;
            Assert.Greater(PourPose.At(true, 0.3f, false, 1f).y + lipY, 0.29f);
            Assert.Less(Vector3.Distance(new Vector3(0.3f, 0f, 0.02f), PourPose.At(true, 0.3f, false, 0f)), 1e-4f);
            // the scoop's cup moves as before
            Assert.Less(Vector3.Distance(new Vector3(0.14f, 0.1f, 0.02f), PourPose.At(false, 0.3f, false, 1f)), 1e-4f);
        }

        [Test] public void OvenCount_IsWhatWasShapedOrCut()
        {
            OvenTray.Note(S(StepKind.Measure, "croissant", 1)); OvenTray.Note(S(StepKind.Cut, "croissant", 8)); OvenTray.Note(S(StepKind.Shape, "croissant", 8)); OvenTray.Note(S(StepKind.Bake, "croissant", 1));
            Assert.AreEqual(8, OvenTray.Count("croissant"));
            OvenTray.Note(S(StepKind.Measure, "macaron", 1)); OvenTray.Note(S(StepKind.Shape, "macaron", 8));
            Assert.AreEqual(4, OvenTray.Count("macaron"));
            OvenTray.Note(S(StepKind.Measure, "dog_biscuit", 1)); OvenTray.Note(S(StepKind.Cut, "dog_biscuit", 16));
            Assert.AreEqual(OvenTray.Max, OvenTray.Count("dog_biscuit"));
            OvenTray.Note(S(StepKind.Measure, "strawberry_tart", 1)); OvenTray.Note(S(StepKind.Bake, "strawberry_tart", 1));
            Assert.AreEqual(1, OvenTray.Count("strawberry_tart"));
            Assert.AreEqual(1, OvenTray.Count("baguette"));
        }

        [Test] public void OvenPieces_DoNotOverlapAndStayOnTheTray()
        {
            foreach (Vector2 size in new[] { new Vector2(0.6f, 0.12f), new Vector2(0.3f, 0.18f), new Vector2(0.2f, 0.14f), new Vector2(0.36f, 0.17f) })
                for (int n = 2; n <= OvenTray.Max; n++)
                {
                    int cols, rows;
                    float s = OvenTray.Grid(n, size.x, size.y, out cols, out rows);
                    Assert.GreaterOrEqual(cols * rows, n);
                    Assert.LessOrEqual(size.x * s, OvenTray.Wide / cols + 1e-4f);
                    Assert.LessOrEqual(size.y * s, OvenTray.Deep / rows + 1e-4f);
                    for (int i = 0; i < n; i++)
                    {
                        Vector3 p = OvenTray.Cell(i, n, cols, rows);
                        Assert.LessOrEqual(Mathf.Abs(p.x) + size.x * s * 0.5f, OvenTray.Wide * 0.5f + 1e-4f);
                        Assert.LessOrEqual(Mathf.Abs(p.z) + size.y * s * 0.5f, OvenTray.Deep * 0.5f + 1e-4f);
                    }
                }
        }
    }
}
