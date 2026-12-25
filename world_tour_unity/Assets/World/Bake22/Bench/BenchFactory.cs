using UnityEngine;

namespace WorldTour.World.Bake22.Bench
{
    /// <summary>Plugs the seven steps into the contract's <see cref="BakeWire.MakeStep"/>.</summary>
    public static class BenchFactory
    {
        /// <summary>The bench's own switch. Off: nothing is plugged in.</summary>
        public static bool On = true;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void Register()
        {
            if (On) BakeWire.MakeStep = Make;
            else if (BakeWire.MakeStep == Make) BakeWire.MakeStep = null;
        }

        public static IBakeStep Make(StepKind kind)
        {
            switch (kind)
            {
                case StepKind.Measure: return new MeasureStep();
                case StepKind.Knead: return new KneadStep();
                case StepKind.Fold: return new FoldStep();
                case StepKind.Cut: return new CutStep();
                case StepKind.Shape: return new ShapeStep();
                case StepKind.Bake: return new BakeStep();
                default: return new DecorateStep();
            }
        }
    }
}
