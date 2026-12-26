namespace WorldTour.World
{
    /// <summary>
    /// POL35: the numbers the editor builders use for four look fixes, kept here so edit-mode tests can read them. These act only when a scene is REBUILT;
    /// each has its own switch (false = the scene as before at the next rebuild). Nothing here runs in the game.
    /// </summary>
    public static class Pol35Build
    {
        /// <summary>Pet shop and music shop: the sign is no longer behind a lamp or the stage curtain (Interior12Builder).</summary>
        public static bool SignsClear = true;
        /// <summary>Home: paths, picket fences, shrubs, flowers and a lumpy hedge outside the walls (Home12Builder). Existing materials only: no added draw calls.</summary>
        public static bool HomeView = true;
        /// <summary>Dog club: tree crowns behind the ring's hedge instead of a bare sky band (Dog16Dress). Existing material: no added draw calls.</summary>
        public static bool ClubTrees = true;
        /// <summary>Town: two white bands on each bollard (Town12Builder). One more draw call for each bollard on screen. Left out in BUILD35: a full town rebuild for little gain.</summary>
        public static bool BollardBands = false;

        /// <summary>The music stage's curtain begins here (Interior12Builder, Music).</summary>
        public const float CurtainX = 1.35f, SignWidth = 5.0f;
        /// <summary>The middle of a shop's sign; <paramref name="was"/> is where the builder had it.</summary>
        public static float SignX(string shopId, float was) { return SignsClear && shopId == "music" ? -1.2f : was; }
        /// <summary>The pet shop's lamp that hung in front of its sign.</summary>
        public static float PetsPendantX { get { return SignsClear ? 3.3f : 0.6f; } }

        /// <summary>The music shop's left lamp: the moved sign put it in front of the M for someone standing far left.</summary>
        public static float MusicLampX { get { return SignsClear ? -4.3f : -3.2f; } }

        public const float BandLow = 0.62f, BandHigh = 0.72f, CapLow = 0.855f, CapHigh = 0.895f;
    }
}
