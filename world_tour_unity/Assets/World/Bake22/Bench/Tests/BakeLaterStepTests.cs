using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace WorldTour.World.Bake22.Bench.Tests
{
    /// <summary>BAKES31: each new step on a bench: taps alone finish it once, and a cancel half way leaves nothing behind.</summary>
    public class BakeLaterStepTests
    {
        GameObject _root;
        BakeBenchPlace _place;
        IBakeMeshes _was;
        RenderTexture _rt;
        static readonly string[] Lines = { "step.stir", "step.shape.eclair", "step.shape.macaron", "step.shape.madeleine", "step.deco.filling", "step.deco.chocolate", "step.deco.sugar" };

        [SetUp] public void SetUp()
        {
            _was = BakeWire.Meshes; BakeWire.Meshes = new StandInMeshes();
            _root = new GameObject("Bake22TestRoom");
            _place = _root.AddComponent<BakeBenchPlace>();
            var cam = new GameObject("cam").AddComponent<Camera>(); cam.transform.SetParent(_root.transform);
            cam.transform.SetPositionAndRotation(new Vector3(0f, 1.4f, -1f), Quaternion.Euler(55f, 0f, 0f));
            _rt = new RenderTexture(1194, 834, 16); cam.targetTexture = _rt;
            _place.cam = cam;
            var bench = new GameObject("bench").transform; bench.SetParent(_root.transform, false); _place.bench = bench;
            BenchRig.ScreenOverride = new Vector2(1194f, 834f);
            BakeSession.Reset(); LaterSteps.Piped = null;
        }

        [TearDown] public void TearDown()
        {
            BenchRig.ScreenOverride = Vector2.zero; BakeWire.Meshes = _was;
            _place.cam.targetTexture = null; Object.DestroyImmediate(_rt); Object.DestroyImmediate(_root);
        }

        static int Benches()
        {
            int n = 0;
            foreach (var go in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (go.name == "Bake22Bench") n++;
            return n;
        }

        static StepSpec Spec(string line) { return new StepSpec { Kind = StepKind.Decorate, RecipeId = "eclair", Count = 4, LineId = line, HintId = "h" }; }

        void Tap(IBakeStep step, Vector3 screen)
        {
            step.Tick(0.05f, new BakePointer { Down = true, Pressed = true, Screen = screen });
            step.Tick(0.05f, new BakePointer { Released = true, Screen = screen });
        }
        Vector3 Bench(float x, float z) { return _place.cam.WorldToScreenPoint(new Vector3(x, 0.06f, z)); }

        /// <summary>Taps over the whole work area, again and again, and on the Done button.</summary>
        [Test] public void EveryNewStep_FinishesByTapsAlone_Once()
        {
            foreach (string line in Lines)
            {
                var got = new List<StepResult>();
                var step = LaterSteps.Make(Spec(line));
                step.Begin(_place, Spec(line), id => id, got.Add);
                for (int round = 0; round < 6 && got.Count == 0; round++)
                {
                    // piping: a tap on a piped one takes it back, so each lane is tapped only until it has its eclair
                    var pipe = step as PipeStep;
                    if (pipe != null)
                        for (int i = 0; i < pipe.Model.Pieces; i++)
                            for (int k = 0; k < 4 && pipe.Model.Length[i] <= 0f; k++) Tap(step, Bench(Lanes.X(i, pipe.Model.Pieces), 0f));
                    for (float z = -0.15f; z <= 0.18f && got.Count == 0 && pipe == null; z += 0.15f)
                        for (float x = -0.65f; x <= 0.66f && got.Count == 0; x += 0.05f) Tap(step, Bench(x, z));
                    for (int i = 0; i < 40; i++) step.Tick(0.05f, default(BakePointer));
                    // the Done button of the piping (and of the sugar), bottom right
                    if (got.Count == 0) Tap(step, new Vector3(1194f * 0.5f + 220f, 70f, 0f));
                    for (int i = 0; i < 40; i++) step.Tick(0.05f, default(BakePointer));
                }
                Assert.AreEqual(1, got.Count, line);
                Assert.GreaterOrEqual(got[0].Quality, 1, line);
                Assert.AreEqual(0, Benches(), line);
            }
        }

        [Test] public void EveryNewStep_DragHintCancel_LeavesNothing()
        {
            foreach (string line in Lines)
            {
                int done = 0;
                var step = LaterSteps.Make(Spec(line));
                step.Begin(_place, Spec(line), id => id, r => done++);
                step.Tick(0.03f, new BakePointer { Down = true, Pressed = true, Screen = Bench(-0.2f, -0.1f) });
                step.Tick(0.03f, new BakePointer { Down = true, Screen = Bench(0.1f, 0.1f) });
                step.Hint();
                ((BenchStep)step).Abort();
                for (int i = 0; i < 200; i++) step.Tick(0.03f, default(BakePointer));
                Assert.AreEqual(1, Benches(), line);
                step.Cancel(); step.Cancel();
                Assert.AreEqual(0, Benches(), line);
                Assert.AreEqual(0, done, line);
            }
        }
    }
}
