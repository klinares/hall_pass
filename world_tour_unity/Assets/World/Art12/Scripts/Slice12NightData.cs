using UnityEngine;

namespace WorldTour.World.Art12
{
    /// <summary>
    /// Phase 12.0 (ENV12): the slice's second lighting set (night), copied out of the night bake by Slice12CoffeeBuilder: its lightmaps, the
    /// baked light probe coefficients (27 floats a probe, SphericalHarmonicsL2 order: colour channel x 9) and the ambient probe. The morning set
    /// is the scene's own lighting data.
    /// </summary>
    public sealed class Slice12NightData : ScriptableObject
    {
        public Texture2D[] lightmaps = new Texture2D[0];
        public float[] probes = new float[0];
        public float[] ambient = new float[27];
        public int probeCount;
    }
}
