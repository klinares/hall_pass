using System.Collections.Generic;
using UnityEngine;

namespace WorldTour.World
{
    /// <summary>
    /// Stage 18 (LITECORE): what the code below the graphics assembly needs to know about the Lite level, and the one hook the crowd and the town read (the way they read
    /// GfxQuality.ParticleScale): <see cref="On"/> and <see cref="CrowdScale"/>. GfxQuality sets <see cref="On"/>. Ambient walkers register here so GfxLite can show every second one only.
    /// </summary>
    public static class LiteLevel
    {
        /// <summary>True while the Lite graphics level is in effect.</summary>
        public static bool On;

        /// <summary>1 normally, 0.5 in Lite (0.35 on the iPad profile): far crowd figures and ambient walkers are halved.</summary>
        public static float CrowdScale { get { return On ? (IpadProfile.On ? IpadProfile.CrowdFraction : 0.5f) : 1f; } }

        /// <summary>Ambient walkers (Town12Walker holders), registered when they wake.</summary>
        public static readonly List<GameObject> Walkers = new List<GameObject>();

        /// <summary>
        /// Set by GfxLite while Lite is on: keeps one ambient walker shown for good (a lead dog's owner). A walker the thinning had hidden is shown again and another
        /// unpinned walker is hidden in its place, so the number of figures does not change. Null when Lite is off.
        /// </summary>
        public static System.Func<GameObject, bool> Pin;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { On = false; Walkers.Clear(); Pin = null; }
    }
}
