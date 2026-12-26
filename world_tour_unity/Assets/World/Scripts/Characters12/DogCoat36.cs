using UnityEngine;

namespace WorldTour.World.Characters12
{
    /// <summary>POL36: Bellatrix from behind, on a night street, was one black shape. Her black is lifted a little (still black) and the soft edge light on her fur is
    /// stronger, so her back, legs and tail show against the dark. Vertex colours of the same mesh: no new draws, nothing per frame. On = false: as before.</summary>
    public static class DogCoat36
    {
        public static bool On = true;
        public static readonly Color Lifted = new Color(0.092f, 0.083f, 0.094f);
        public const float LiftedRim = 0.56f, OldRim = 0.5f;

        public static Color Colour { get { return On ? Lifted : Dog12.Coat; } }
        public static float Rim { get { return On ? LiftedRim : OldRim; } }
    }
}
