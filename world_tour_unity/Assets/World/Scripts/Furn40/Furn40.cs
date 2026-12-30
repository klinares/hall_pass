namespace WorldTour.World
{
    /// <summary>FURN40: the switches of the new furniture shapes (each false = before). All act when a room or the home pieces are built again.</summary>
    public static class Furn40
    {
        public static bool HomePieces = true;  // her furniture (Furn12BuilderA): seats, tables, beds, lamps, rugs, shelves
        public static bool Showroom = true;    // the furniture shop's displays, with arched back panels
        public static bool Counters = true;    // shop counters with rounded ends, flutes, a thick top and a brass rail
        public static bool Shelves = true;     // shop wall shelves with shaped sides and a crown
        public static bool Rugs = true;        // shop rugs and mats with round corners and woven bands
        public static bool Lamps = true;       // shop pendants and counter lamps with open shades
        public static bool HomeRoom = true;    // her writing desk, stool and mats

        public static bool Floors = true;       // shop and home floors: boards, herringbone or tiles, darker at the walls, the shop's rugs painted in
        public static bool Walls = true;        // mouldings, wallpaper in two shops, goods and framed groups on long walls
        public static bool Layout = true;       // the shops composed in groups (with a few new blockers), staged corners, shaped stage, dog house, fitting rooms

        public static void All(bool on) { HomePieces = Showroom = Counters = Shelves = Rugs = Lamps = HomeRoom = Floors = Walls = Layout = on; }
    }
}
