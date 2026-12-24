using UnityEngine;

namespace WorldTour.World.Steam15
{
    /// <summary>
    /// ART-J: where Brasswick has no road tile (beside the yard bench, between the walks) the flat brown ground slab showed. The slabs take the road tiles' own
    /// cobble material, tiled to the same size; they stay 15 cm under the tiles. No new texture, mesh or draw call. Off: <see cref="On"/> = false.
    /// </summary>
    public static class Steam15Paving
    {
        public static bool On = true;
        /// <summary>Metres one copy of the road texture covers (the road tile is 6 x 6 m).</summary>
        public const float Tile = 6f;

        /// <summary>_BaseMap_ST for a slab's top face: repeats by size, offset so the pattern lines up with the world's 6 m grid.</summary>
        public static Vector4 Tiling(Vector3 size, Vector3 centre)
        {
            return new Vector4(size.x / Tile, size.z / Tile,
                Mathf.Repeat((centre.x - size.x * 0.5f) / Tile, 1f), Mathf.Repeat((centre.z - size.z * 0.5f) / Tile, 1f));
        }

        /// <summary>Returns how many slabs were paved (0 when there is no road material to borrow).</summary>
        public static int Apply()
        {
            var all = Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Material road = null;
            foreach (MeshRenderer r in all)
            {
                Material m = r.sharedMaterial;
                if (m != null && m.name == "Road") { road = m; break; }
            }
            if (road == null) return 0;
            int n = 0;
            var block = new MaterialPropertyBlock();
            foreach (MeshRenderer r in all)
            {
                if (r.name != "Ground" || r.sharedMaterial == null || !r.sharedMaterial.name.StartsWith("Steam15_Ground", System.StringComparison.Ordinal)) continue;
                Vector4 st = Tiling(r.bounds.size, r.bounds.center);
                r.sharedMaterial = road;
                r.GetPropertyBlock(block);
                block.SetVector("_BaseMap_ST", st);
                r.SetPropertyBlock(block);
                n++;
            }
            return n;
        }
    }
}
