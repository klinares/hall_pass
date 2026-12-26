using UnityEngine;

namespace WorldTour.World.Bake22.Bench
{
    /// <summary>
    /// POL35: while she holds to pour, the jug stays tipped over the bowl (it used to spring back beside it between amounts) and a thin stream runs from its lip
    /// into the bowl. One round column (the bowl's water mesh, drawn out): one draw call while it shows. Reduced motion: as before. Off: <see cref="On"/> = false.
    /// </summary>
    public static class PourStream
    {
        public static bool On = true;
        public const float Width = 0.024f, Linger = 0.12f, ShowAt = 0.8f;
        /// <summary>Where the stream starts: just under and outside the jug's lip, in its mesh's own space (BakeFoodShapes, "jug"), so its end does not show above the rim.</summary>
        public static readonly Vector3 JugLip = new Vector3(-0.066f, 0.186f, 0f);

        /// <summary>Is anything running into the bowl: she is holding, the pour has not stopped itself at the line, and the bowl has room.</summary>
        public static bool Flows(float holding, bool waiting, int amount, int tool, int capacity) { return holding > 0f && !waiting && amount + tool <= capacity; }

        /// <summary>From the lip down to the heap (or the bowl's floor): where the stream's bottom is and how long it is.</summary>
        public static void Span(Vector3 lip, float surface, out Vector3 bottom, out float length)
        {
            length = Mathf.Max(0.02f, lip.y - surface);
            bottom = new Vector3(lip.x, lip.y - length, lip.z);
        }
    }
}
