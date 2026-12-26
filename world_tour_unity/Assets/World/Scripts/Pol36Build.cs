namespace WorldTour.World
{
    /// <summary>POL36: numbers for the cafe room's builder (Rest20Dress). They act only when the room is rebuilt. CafeFront = false: as before.</summary>
    public static class Pol36Build
    {
        public static bool CafeFront = true;

        /// <summary>The bushes on the front sill: i 0 and 1 are the two on each side that stand between the camera and the room (x 2.3 and 3.7), 2 is by the corner.</summary>
        public static float BushSize(int i) { return CafeFront && i < 2 ? 0.18f : 0.32f; }

        /// <summary>The height of the little flowers that go with that bush.</summary>
        public static float FlowerY(int i) { return CafeFront && i < 2 ? 1.25f : 1.32f; }

        /// <summary>The coloured round cloth on a cafe table of radius r, as a share of r; 0 = none.</summary>
        public static float TopCloth { get { return CafeFront ? 0.62f : 0f; } }
    }
}
