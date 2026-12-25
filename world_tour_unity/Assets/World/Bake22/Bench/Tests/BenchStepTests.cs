using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace WorldTour.World.Bake22.Bench.Tests
{
    /// <summary>Plain boxes in place of the room package's meshes.</summary>
    sealed class StandInMeshes : IBakeMeshes
    {
        public readonly List<string> Looks = new List<string>();
        public GameObject Pastry(string recipeId, string look, float bake, Transform parent)
        {
            Looks.Add(look);
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localScale = new Vector3(0.4f, 0.1f, 0.2f);
            go.transform.localPosition = new Vector3(0f, 0.05f, 0f);
            return go;
        }
        public void SetBake(GameObject pastry, float bake) { }
        public Mesh DoughBall() { return BenchRig.Box(); }
        public Mesh DoughSheet(float width, float depth, int layers) { return BenchRig.Box(); }
        public Mesh Triangle() { return BenchRig.Box(); }
        public Mesh Tool(string id) { return null; }
        public Mesh Topping(string id) { return BenchRig.Box(); }
    }

    /// <summary>Every step begins, takes a pointer, loses focus, is cancelled and leaves nothing behind.</summary>
    public class BenchStepTests
    {
        GameObject _root;
        BakeBenchPlace _place;
        IBakeMeshes _was;
        RenderTexture _rt;

        [SetUp] public void SetUp()
        {
            _was = BakeWire.Meshes; BakeWire.Meshes = new StandInMeshes();
            _root = new GameObject("Bake22TestRoom");
            _place = _root.AddComponent<BakeBenchPlace>();
            var cam = new GameObject("cam").AddComponent<Camera>(); cam.transform.SetParent(_root.transform);
            cam.transform.SetPositionAndRotation(new Vector3(0f, 1.4f, -1f), Quaternion.Euler(55f, 0f, 0f));
            _rt = new RenderTexture(1194, 834, 16); cam.targetTexture = _rt;
            _place.cam = cam;
            _place.bench = Child("bench"); _place.ovenShelf = Child("shelf"); _place.ovenDoor = Child("door");
            BenchRig.ScreenOverride = new Vector2(1194f, 834f);
            BakeSession.Reset();
        }

        Transform Child(string n) { var t = new GameObject(n).transform; t.SetParent(_root.transform, false); return t; }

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

        static StepSpec Spec(StepKind k, string recipe) { return new StepSpec { Kind = k, RecipeId = recipe, Count = 3, TargetNum = 3, TargetDen = 4, ToolDen = 4, Unit = "cup", LineId = "l", HintId = "h" }; }

        BakePointer At(float x, float z, bool down, bool pressed, bool released)
        {
            Vector3 s = _place.cam.WorldToScreenPoint(new Vector3(x, 0.05f, z));
            return new BakePointer { Down = down, Pressed = pressed, Released = released, Screen = s };
        }

        [Test] public void EveryStep_DragHintCancel_LeavesNothing_AndNeverCallsDone()
        {
            foreach (StepKind k in System.Enum.GetValues(typeof(StepKind)))
                foreach (var recipe in new[] { "baguette", "croissant", "strawberry_tart" })
                {
                    int done = 0;
                    var step = BenchFactory.Make(k);
                    step.Begin(_place, Spec(k, recipe), id => id, r => done++);
                    step.Tick(0.03f, At(-0.4f, 0f, true, true, false));
                    step.Tick(0.03f, At(0.1f, 0.1f, true, false, false));
                    step.Hint();
                    ((BenchStep)step).Abort();
                    step.Tick(0.03f, At(0.2f, 0.1f, true, false, false));   // the finger is still down after focus came back
                    for (int i = 0; i < 200; i++) step.Tick(0.03f, default(BakePointer));
                    step.Tick(0.03f, At(0f, 0.3f, true, true, false));
                    Assert.AreEqual(1, Benches());
                    step.Cancel(); step.Cancel();
                    step.Tick(0.03f, default(BakePointer));
                    Assert.AreEqual(0, Benches(), k + " " + recipe);
                    if (k != StepKind.Bake) Assert.AreEqual(0, done, k + " " + recipe);
                    Assert.AreEqual(Quaternion.identity, _place.ovenDoor.localRotation);
                }
        }

        [Test] public void Knead_CallsDoneOnce_WithStars()
        {
            var got = new List<StepResult>();
            var step = BenchFactory.Make(StepKind.Knead);
            step.Begin(_place, Spec(StepKind.Knead, "baguette"), id => id, got.Add);
            for (int i = 0; i < 80; i++)
            {
                step.Tick(0.03f, At(0f, -0.1f, true, true, false));
                step.Tick(0.03f, At(0f, 0.2f, true, false, false));
                step.Tick(0.03f, At(0f, 0.2f, false, false, true));
            }
            Assert.AreEqual(1, got.Count);
            Assert.AreEqual(3, got[0].Quality);
            Assert.AreEqual(0, Benches());
        }

        [Test] public void Fold_TellsTheThreesBeforeItFinishes_AndAPressMovesOn()
        {
            foreach (bool press in new[] { false, true })
            {
                var got = new List<StepResult>();
                var spec = Spec(StepKind.Fold, "croissant"); spec.Count = 1;
                var step = BenchFactory.Make(StepKind.Fold);
                step.Begin(_place, spec, id => id, got.Add);
                foreach (float side in new[] { -1f, 1f })
                {
                    step.Tick(0.03f, At(side * 0.45f, 0f, true, true, false));
                    step.Tick(0.03f, At(-side * 0.2f, 0f, true, false, false));
                    step.Tick(0.03f, At(-side * 0.2f, 0f, false, false, true));
                }
                for (int i = 0; i < 40; i++) step.Tick(0.03f, default(BakePointer));
                Assert.AreEqual(0, got.Count);
                if (press) step.Tick(0.03f, At(0f, 0.3f, true, true, false));
                for (int i = 0; i < (press ? 40 : 110); i++) step.Tick(0.03f, default(BakePointer));
                Assert.AreEqual(1, got.Count);
                Assert.AreEqual(0, Benches());
            }
        }

        [Test] public void Session_ANewBakeStartsClean()
        {
            BakeSession.Enter(Spec(StepKind.Shape, "baguette"));
            BakeSession.Look.AddSlash(0f, 0f);
            BakeSession.Enter(Spec(StepKind.Bake, "baguette"));
            Assert.AreEqual(1, BakeSession.Look.Slashes.Count);
            BakeSession.Enter(Spec(StepKind.Knead, "baguette"));
            Assert.AreEqual(0, BakeSession.Look.Slashes.Count);
        }

        [Test] public void Factory_PlugsInAllSeven()
        {
            BenchFactory.Register();
            foreach (StepKind k in System.Enum.GetValues(typeof(StepKind))) Assert.IsNotNull(BakeWire.MakeStep(k));
        }
    }
}
