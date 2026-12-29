namespace WorldTour.World.Characters12
{
    /// <summary>
    /// PEOPLE38: the switches for the new shapes of the girl, the townspeople and Bellatrix. Each part is drawn into the same single mesh as before (no new draws,
    /// no property blocks, the save and the colours are untouched). Off = that part is built as before. Set them before a body is built.
    /// </summary>
    public static class People38
    {
        public static bool Body = true;     // shoulders, arms, waist, legs, hands, shoes
        public static bool Face = true;     // eyes with whites and lids, brows, nose, mouth
        public static bool Hair = true;     // clumps, strands, a parting, loose ends
        public static bool Cloth = true;    // folds, seams, hems and soft shading in the creases
        public static bool Dog = true;      // Bellatrix's shape and coat
        public static bool Motion = true;   // more arm swing and a breathing idle

        public static void All(bool on) { Body = Face = Hair = Cloth = Dog = Motion = on; }

        /// <summary>The walk keeps at least this much of the clip's forward and back arm swing (the prefabs carry 0.55).</summary>
        public const float ArmSwing = 0.85f, ArmLimit = 0.55f;
    }
}
