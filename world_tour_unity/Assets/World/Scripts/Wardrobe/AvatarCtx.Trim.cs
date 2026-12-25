using System.Collections.Generic;
using UnityEngine;

namespace WorldTour.World.Wardrobe
{
    /// <summary>
    /// POL33: the colour and fabric caches above never let a material go, so a long session in the wardrobe editor adds one for every new colour (and a
    /// material and a tile texture for every new colour and pattern). Past a cap, the ones no renderer wears are destroyed. Off: <see cref="Trim"/> = false.
    /// </summary>
    public sealed partial class AvatarCtx
    {
        public static bool Trim = true;
        public const int MatsCap = 96, MatsKeep = 80, FabricsCap = 20, FabricsKeep = 16;
        /// <summary>Test only (WorldGame.TestMem("trimhard")): every outfit change drops everything nothing wears.</summary>
        public static bool Hard;
        public static int Dropped { get; private set; }
        public static int Trims { get; private set; }
        public static int TrimMaxUs { get; private set; }

        public static int MatCount { get { return Mats.Count; } }
        public static int FabricCount { get { return Fabrics.Count; } }

        /// <summary>For the memory test (WorldGame.TestMem): the cache numbers, the trims so far with the longest one, and the renderers that lost a material or a cloth tile.</summary>
        public static string CacheReport()
        {
            return " avmats=" + Mats.Count + " avfabrics=" + Fabrics.Count + " avfaces=" + Faces.Count + " avdropped=" + Dropped
                + " avtrims=" + Trims + " avtrimus=" + TrimMaxUs + " avbad=" + Broken();
        }

        /// <summary>Renderers in the scene with an empty (destroyed) material slot on one of her parts, or a patterned cloth without its tile. 0 is right.</summary>
        static int Broken()
        {
            int bad = 0;
            var list = new List<Material>();
            foreach (Renderer r in Resources.FindObjectsOfTypeAll<Renderer>())
            {
                if (!r.gameObject.scene.IsValid()) continue;
                r.GetSharedMaterials(list);
                bool part = InFrame(r.transform);
                foreach (Material m in list)
                    if (m == null ? part : m.name.StartsWith("avf_") && m.GetTexture("_BaseMap") == null) { bad++; break; }
            }
            return bad;
        }

        // her parts hang on the "Model" child of a Star anchor (StarWardrobe.FrameOf)
        static bool InFrame(Transform t)
        {
            for (Transform p = t.parent; p != null; p = p.parent)
                if (p.name == "Model" && p.parent != null && p.parent.name.StartsWith("Star")) return true;
            return false;
        }

        /// <summary>Call only when every part just made is on its renderer (the end of StarWardrobe.Apply).</summary>
        public static void TrimCaches()
        {
            int matsCap = Hard ? 0 : MatsCap, matsKeep = Hard ? 0 : MatsKeep, fabCap = Hard ? 0 : FabricsCap, fabKeep = Hard ? 0 : FabricsKeep;
            if (!Trim || (Mats.Count <= matsCap && Fabrics.Count <= fabCap)) return;
            var watch = System.Diagnostics.Stopwatch.StartNew();
            var worn = new HashSet<Material>();
            var list = new List<Material>();
            foreach (Renderer r in Resources.FindObjectsOfTypeAll<Renderer>())
            {
                r.GetSharedMaterials(list);
                foreach (Material m in list) if (m != null) worn.Add(m);
            }
            if (Mats.Count > matsCap) Drop(Mats, matsKeep, worn, false);
            if (Fabrics.Count > fabCap) Drop(Fabrics, fabKeep, worn, true);
            Trims++;
            TrimMaxUs = Mathf.Max(TrimMaxUs, (int)(watch.Elapsed.TotalMilliseconds * 1000.0));
        }

        static void Drop<TKey>(Dictionary<TKey, Material> cache, int keep, HashSet<Material> worn, bool ownsTile)
        {
            var gone = new List<TKey>();
            int left = cache.Count;
            foreach (var kv in cache)
            {
                if (left <= keep) break;
                if (kv.Value != null && worn.Contains(kv.Value)) continue;
                gone.Add(kv.Key); left--;
            }
            foreach (TKey k in gone)
            {
                Material m = cache[k];
                cache.Remove(k);
                if (m == null) continue;
                if (ownsTile && m.HasProperty("_BaseMap")) Free(m.GetTexture("_BaseMap"));
                Free(m);
                Dropped++;
            }
        }

        static void Free(Object o)
        {
            if (o == null) return;
            if (Application.isPlaying) Object.Destroy(o); else Object.DestroyImmediate(o);
        }
    }
}
