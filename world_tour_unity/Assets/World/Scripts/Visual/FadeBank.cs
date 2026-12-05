using System.Collections.Generic;
using UnityEngine;

namespace WorldTour.World
{
    /// <summary>
    /// Which transparent twin to draw for each opaque material (made in the Editor by the FadeBankBuilder, kept in Resources so the web build keeps the
    /// shader variants of the twins). A fading prop swaps to its twins for the length of the fade, so the fade needs no shader that is not already in the build.
    /// </summary>
    public sealed class FadeBank : ScriptableObject
    {
        public const string ResourcePath = "FadeBank";
        public Material[] sources = new Material[0];
        public Material[] twins = new Material[0];

        Dictionary<Material, Material> _map;
        static FadeBank s_Loaded;
        static bool s_Tried;

        public static FadeBank Load()
        {
            if (!s_Tried) { s_Tried = true; s_Loaded = Resources.Load<FadeBank>(ResourcePath); }
            return s_Loaded;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { s_Loaded = null; s_Tried = false; Extra = null; }

        /// <summary>12 (CAM12FIX): a second bank asked when this one has no twin (the wardrobe trunk's, carried by the Cam12 set; null with Cam12 off, so nothing changes there).</summary>
        public static FadeBank Extra;

        /// <summary>The transparent twin of a material, or null when it has none.</summary>
        public Material TwinOf(Material m)
        {
            Material t = Own(m);
            if (t == null && Extra != null && Extra != this) t = Extra.Own(m);
            return t;
        }

        /// <summary>12X.1 (XMASART): adds another bank's pairs (the Christmas overlay's own materials and their twins) to this one at run time; the same sources are not added twice.</summary>
        public int AddFrom(FadeBank other)
        {
            if (other == null || other == this) return 0;
            var s = new List<Material>(sources); var t = new List<Material>(twins);
            var have = new HashSet<Material>(s);
            int n = 0;
            for (int i = 0; i < other.sources.Length && i < other.twins.Length; i++)
                if (other.sources[i] != null && other.twins[i] != null && have.Add(other.sources[i])) { s.Add(other.sources[i]); t.Add(other.twins[i]); n++; }
            if (n > 0) { sources = s.ToArray(); twins = t.ToArray(); _map = null; }
            return n;
        }

        /// <summary>12X.1 (XMASART): takes the pairs added by <see cref="AddFrom"/> out again (the overlay unloads with the hub).</summary>
        public void RemoveFrom(FadeBank other)
        {
            if (other == null || other == this) return;
            var drop = new HashSet<Material>(other.sources);
            var s = new List<Material>(); var t = new List<Material>();
            for (int i = 0; i < sources.Length && i < twins.Length; i++) if (!drop.Contains(sources[i])) { s.Add(sources[i]); t.Add(twins[i]); }
            if (s.Count != sources.Length) { sources = s.ToArray(); twins = t.ToArray(); _map = null; }
        }

        Material Own(Material m)
        {
            if (m == null) return null;
            if (_map == null)
            {
                _map = new Dictionary<Material, Material>();
                for (int i = 0; i < sources.Length && i < twins.Length; i++) if (sources[i] != null && twins[i] != null) _map[sources[i]] = twins[i];
            }
            Material t; return _map.TryGetValue(m, out t) ? t : null;
        }
    }
}
