namespace WorldTour.World.Park39
{
    /// <summary>
    /// PARK39: better shapes for the town square and the park. They act only when the editor step Park39Dress runs over the saved town scenes;
    /// each part has its own switch (false = that part gets the town builder's own meshes back at the next run). Nothing here runs in the game.
    /// </summary>
    public static class Park39
    {
        /// <summary>Street, park, plaza and far trees: trunks with roots and limbs, soft full crowns, a softer leaf texture.</summary>
        public static bool Trees = true;
        /// <summary>Ball bushes, hedges and pot plants become leafy mounds, clipped hedges and stone pots.</summary>
        public static bool Shrubs = true;
        /// <summary>Flower beds and planters: flowers with petals, panelled planter boxes.</summary>
        public static bool Beds = true;
        /// <summary>Rippled water, falling sheets in the fountain, curved reeds, flat-topped stones.</summary>
        public static bool Water = true;
        /// <summary>Lamps, benches, bins and bollards with proper profiles.</summary>
        public static bool Furniture = true;
        /// <summary>Railing posts with plinths, copings and finials.</summary>
        public static bool Stonework = true;
        /// <summary>Large calm flagstones on the square, darker setts on the road, kerb stones, a brick border round the arrival square.</summary>
        public static bool Paving = true;
        /// <summary>Grass tufts along the park's path edging, and clumps and daisy drifts on the open lawns.</summary>
        public static bool Tufts = false;
        /// <summary>The Christmas snow on the reshaped trees, hedges and planters is made again to fit them (off: the old snow is kept, and floats).</summary>
        public static bool Snow = true;
        /// <summary>Shop fronts with depth: pilasters, stall risers, cornices, awning sides, dressed windows, plaques, lanterns, tubs, sills, corner stones, chimneys.</summary>
        public static bool Fronts = true;
        /// <summary>Soft shade where walls and furniture meet the ground (not drawn in Lite, so not on the iPad's default level).</summary>
        public static bool Shade = true;
        /// <summary>Windows on the bare ends of the south houses, chimneys, and a belt of trees and two ridges behind them.</summary>
        public static bool Horizon = true;
    }
}
