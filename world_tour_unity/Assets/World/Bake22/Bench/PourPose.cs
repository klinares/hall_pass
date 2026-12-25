using UnityEngine;

namespace WorldTour.World.Bake22.Bench
{
    /// <summary>
    /// POL33: where the measuring jug is while it pours. Tilted, it used to reach down into the heap in the bowl, which then hid most of it; now it is lifted
    /// so its lip stays above the heap. The cup (a scoop) moves as before. Off: <see cref="On"/> = false.
    /// </summary>
    public static class PourPose
    {
        public static bool On = true;
        public const float Lift = 0.26f, Back = 0.08f;

        /// <param name="x">the jug's place at rest</param>
        /// <param name="dip">1 just after a pour, falling to 0</param>
        public static Vector3 At(bool pour, float x, bool still, float dip)
        {
            bool high = On && pour && !still;
            return new Vector3(x - (still ? 0f : dip * (high ? Back : 0.16f)), dip * (high ? Lift : 0.1f), 0.02f);
        }
    }
}
