using System.Collections.Generic;
using UnityEngine;

namespace WorldTour.World.Park39
{
    /// <summary>
    /// Adding to objects that are already there, without a new draw: what goes onto which object, and how added pieces take the light of a
    /// lightmapped object (each added piece reads one point of the object's own lightmap, from a face turned the same way, so nothing is baked again).
    /// </summary>
    public static class Lit39
    {
        /// <summary>Very small objects whose shapes move into another object of the same building (which saves their draw).</summary>
        static readonly string[][] Folds = { new[] { "brass", "yellow", "orange" }, new[] { "stone", "trim_white", "trim_cream" }, new[] { "wood", "wood_white", "brown", "wood_dark" },
            new[] { "black", "iron", "navy" }, new[] { "steel", "white", "trim_white" } };

        public static readonly string[] FoldSources = { "brass", "stone", "wood", "black", "steel" };

        /// <summary>source object -> the object that takes its shapes, for the buildings present.</summary>
        public static Dictionary<string, string> Folded(HashSet<string> names)
        {
            var res = new Dictionary<string, string>();
            if (!Park39.Fronts) return res;
            foreach (var s in Front39.Shops)
                foreach (var f in Folds)
                {
                    if (!names.Contains(s.Name + "_" + f[0])) continue;
                    for (int i = 1; i < f.Length; i++) if (names.Contains(s.Name + "_" + f[i])) { res[s.Name + "_" + f[0]] = s.Name + "_" + f[i]; break; }
                }
            return res;
        }

        /// <summary>object name -> the geometry to add to it (world space, one sub-mesh).</summary>
        public static Dictionary<string, Part39> Additions(HashSet<string> names)
        {
            var res = new Dictionary<string, Part39>();
            var folded = Folded(names);
            if (Park39.Fronts)
                foreach (var shop in Front39.Shops)
                {
                    var has = new HashSet<string>();
                    foreach (var n in names) if (n.StartsWith(shop.Name + "_") && !folded.ContainsKey(n)) has.Add(n.Substring(shop.Name.Length + 1));
                    if (has.Count == 0) continue;
                    foreach (var kv in Front39.Build(shop, has)) { string name = shop.Name + "_" + kv.Key.Substring(4); if (names.Contains(name)) res[name] = kv.Value; }
                }
            if (Park39.Paving)
            {
                if (names.Contains("Ground_curb")) { var m = new Part39("t12_curb"); Ground39.Kerbs(m); res["Ground_curb"] = m; }
                if (names.Contains("Ground_brickpave")) { var m = new Part39("t12_brickpave"); Ground39.Border(m); res["Ground_brickpave"] = m; }
            }
            if (Park39.Horizon)
            {
                string[] tones = { "a", "b", "c", "warm" };
                for (int i = 0; i < 4; i++) if (names.Contains("HillTrees_hill_leaf_" + tones[i])) res["HillTrees_hill_leaf_" + tones[i]] = Horizon39.Belt(i);
                if (names.Contains("Hill_grass_hill")) res["Hill_grass_hill"] = Horizon39.Ridges();
            }
            return res;
        }

        /// <summary>What to add to an object with several materials, by material (the south houses); empty for anything else.</summary>
        public static List<Part39> Multi(string name, List<Part39> parts)
        {
            return Park39.Horizon && name.StartsWith("Fade12_House_South_") ? Horizon39.House(parts) : new List<Part39>();
        }

        /// <summary>Appends <paramref name="extra"/> to <paramref name="target"/>. When the target has lightmap coordinates, each separate piece of
        /// the addition gets one of them: that of the nearest target vertex that faces the street or the sky as the piece mostly does.</summary>
        public static void Append(Part39 target, Part39 extra)
        {
            if (extra.T.Count == 0) return;
            bool lit = target.UV2.Count == target.P.Count && target.P.Count > 0;
            var uv2 = new Vector2[extra.P.Count];
            if (lit)
                foreach (var c in G39.Components(extra))
                {
                    Vector3 mid = (c.Min + c.Max) * 0.5f;
                    Vector3 want = c.Max.y - c.Min.y < 0.2f ? Vector3.up : Vector3.back;
                    int best = 0; float score = float.MaxValue;
                    for (int i = 0; i < target.P.Count; i++)
                    {
                        float d = (target.P[i] - mid).sqrMagnitude + (Vector3.Dot(target.N[i], want) > 0.7f ? 0f : 400f);
                        if (d < score) { score = d; best = i; }
                    }
                    foreach (int v in c.Verts) uv2[v] = target.UV2[best];
                }
            int k = target.P.Count;
            target.P.AddRange(extra.P); target.N.AddRange(extra.N); target.UV.AddRange(extra.UV);
            if (lit) target.UV2.AddRange(uv2);
            foreach (int t in extra.T) target.T.Add(k + t);
        }
    }
}
