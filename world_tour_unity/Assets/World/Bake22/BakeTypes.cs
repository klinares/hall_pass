// BAKE22 contract, written by the in-house adviser 2026-12-24. All four packages compile against this file. Do not change it: ask the adviser.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace WorldTour.World.Bake22
{
    /// <summary>What her hands do. One finger or the left mouse button is always enough.</summary>
    public enum StepKind { Measure, Knead, Fold, Cut, Shape, Bake, Decorate }

    /// <summary>One step of a recipe, already scaled for the order. Built by the rules, played by the bench.</summary>
    [Serializable]
    public sealed class StepSpec
    {
        public StepKind Kind;
        public string RecipeId = "", Ingredient = "", Unit = "";
        /// <summary>Measure: the target amount as a fraction (3/4 cup = 3, 4) and the tool's size as a fraction (1/4 cup = 1, 4).</summary>
        public int TargetNum = 1, TargetDen = 1, ToolNum = 1, ToolDen = 1;
        /// <summary>Fold: folds to make. Cut: equal pieces. Shape: pieces to shape. Decorate: least number of toppings (0 = free).</summary>
        public int Count = 1;
        /// <summary>Bake: real seconds from pale to golden, and how long golden lasts.</summary>
        public float BakeSeconds = 12f, GoldenSeconds = 6f;
        /// <summary>Id of the approved line shown above the bench, and of its hint (bakery.json "lines"). Never literal text.</summary>
        public string LineId = "", HintId = "";
        public bool Calm;
    }

    public struct StepResult
    {
        /// <summary>1 = done, 2 = good, 3 = lovely. There is no 0: nothing can be ruined.</summary>
        public int Quality;
        public bool FirstTry, Hinted;
        /// <summary>Decorate only: the look she made, as saved and shown in the case and the street window. At most 400 characters.</summary>
        public string Look;
    }

    /// <summary>Played by the bench package. The room calls Begin, then Tick every frame until done is called once.</summary>
    public interface IBakeStep
    {
        void Begin(BakeBenchPlace place, StepSpec spec, Func<string, string> line, Action<StepResult> done);
        void Tick(float dt, BakePointer pointer);
        void Hint();
        void Cancel();
    }

    /// <summary>One pointer for mouse and finger, filled by the room from the game's own input classes.</summary>
    public struct BakePointer { public bool Down, Pressed, Released; public Vector2 Screen; }

    /// <summary>Made by the room package: every food mesh, built in code. Bake 0 = raw, 1 = golden. Same arguments, same mesh.</summary>
    public interface IBakeMeshes
    {
        GameObject Pastry(string recipeId, string look, float bake, Transform parent);
        void SetBake(GameObject pastry, float bake);
        Mesh DoughBall(); Mesh DoughSheet(float width, float depth, int layers); Mesh Triangle(); Mesh Tool(string id); Mesh Topping(string id);
    }

    public static class BakeWire
    {
        public static Func<StepKind, IBakeStep> MakeStep;
        public static IBakeMeshes Meshes;
    }
}
