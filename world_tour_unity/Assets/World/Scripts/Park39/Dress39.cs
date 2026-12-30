using System;
using System.Collections.Generic;
using UnityEngine;

namespace WorldTour.World.Park39
{
    /// <summary>
    /// What one town object becomes. <see cref="Dress"/> takes an object's sub-meshes (world space, as the town builder saved them) and returns the new ones,
    /// or null to leave it. Things that are all alike (trees, lamps, benches ...) come back as one shared shape and where to stand it, so the game carries
    /// each shape once. Plain managed code: the editor step, the tests and the offline pictures all run it.
    /// </summary>
    public static class Dress39
    {
        public sealed class Result
        {
            public List<Part39> Parts = new List<Part39>();
            public string Shared;           // null: the parts are world space and this object's own
            public Vector3 At; public float Yaw, Scale = 1f;
        }

        public static bool Skip(string name)
        {
            return name.StartsWith("Hill") || name.StartsWith("Outskirts") || name.StartsWith("BackRows") || name.StartsWith("Outer");
        }

        static bool Foliage(string mat) { return mat == "t12_leaf_a" || mat == "t12_leaf_b" || mat == "t12_leaf_c" || mat == "t12_hedge"; }

        static Part39 Copy(Part39 p) { var c = new Part39(p.Material); c.Add(p, Vector3.zero, 0f, 1f); return c; }

        /// <param name="ground">The park's ground objects (ParkGround_*): tufts grow along their edging, clumps and daisies where only grass is.</param>
        public static Result Dress(string name, List<Part39> parts, List<Part39> ground = null)
        {
            if (parts.Count == 0 || Skip(name)) return null;
            if (name.StartsWith("Fade12_Tree_")) return Park39.Trees && parts.Count == 1 && parts[0].Material == Tree39.Material ? Tree(parts[0]) : null;
            if (name.StartsWith("Fade12_Lamp_")) return Park39.Furniture ? Props39.Lamp(parts) : null;
            if (name.StartsWith("Fade12_Bench_")) return Park39.Furniture ? Props39.Bench(parts) : null;
            if (name.StartsWith("Fade12_Bin_")) return Park39.Furniture ? Props39.Bin(parts) : null;
            if (name.StartsWith("Fade12_Bollard_")) return Park39.Furniture ? Props39.Bollard(parts) : null;

            var res = new Result(); bool changed = false;
            foreach (var p in parts)
            {
                Part39 q = null;
                string m = p.Material;
                if (Foliage(m) && Park39.Shrubs) q = Plants39.Greenery(p);
                else if (m == "t12_leaf_b" && name == "Park_leaf_b" && Park39.Water) q = Plants39.Greenery(p);
                else if (m == "t12_orange" && Park39.Shrubs) q = Plants39.Pots(p);
                else if (m == "t12_bed_soil" && Park39.Beds) q = Plants39.Soil(p);
                else if (m.StartsWith("t12_flower_") && Park39.Beds) q = Plants39.Flowers(p);
                else if (m == "t12_wood_white" && name.StartsWith("Fade12_Planter_") && Park39.Beds) q = Plants39.PlanterBox(p);
                else if (m == "t12_rock" && Park39.Water) q = Water39.Stones(p);
                else if (m == "t12_brown" && name == "Park_brown" && Park39.Water) q = Water39.Cattails(p);
                else if (m == "t12_water" && name == "Park_water" && Park39.Water) q = Water39.Surface(p);
                else if (m == "t12_water_fall" && Park39.Water) q = Water39.Falls(p);
                else if (m == "t12_stone" && name == "Park_stone" && Park39.Stonework) q = Props39.Posts(p);
                Part39 extra = q ?? Copy(p);
                bool added = false;
                if (name == "Park_leaf_a" && ground != null && Park39.Tufts)
                {
                    foreach (var g in ground) if (g.Material == "t12_curb") Plants39.Tufts(extra, g);
                    Ground39.Clumps(extra, ground); added = true;
                }
                if (name == "Park_flower_white" && ground != null && Park39.Tufts) { Ground39.Daisies(extra, ground); added = true; }
                if (q != null || added) changed = true;
                res.Parts.Add(extra);
            }
            return changed ? res : null;
        }

        static Result Tree(Part39 old)
        {
            // the foot: the old trunk's base ring
            float y = float.MaxValue; foreach (var v in old.P) y = Mathf.Min(y, v.y);
            Vector3 sum = Vector3.zero; int n = 0; foreach (var v in old.P) if (v.y < y + 0.01f) { sum += v; n++; }
            Vector3 foot = sum / n;
            float rad = 0f; foreach (var v in old.P) if (v.y < y + 0.01f) rad = Mathf.Max(rad, new Vector2(v.x - foot.x, v.z - foot.z).magnitude);
            bool far = old.Triangles < 1500;
            float s = rad / (far ? 0.42f : 0.5f);
            int kind = Mathf.Min(2, (int)(G39.H(foot.x, foot.z, 1) * 3f)), cool = G39.H(foot.x, foot.z, 2) < 0.5f ? 0 : 1;
            var r = new Result { At = foot, Yaw = Mathf.Floor(G39.H(foot.x, foot.z, 3) * 8f) * 45f, Scale = s * (far ? 1f : Tree39.Fit) };
            if (far) { r.Shared = "treefar" + cool; r.Parts.Add(Plants39.FarTree(cool)); }
            else { r.Shared = "tree" + kind + cool; r.Parts.Add(Tree39.Build(kind, cool)); }
            return r;
        }

        /// <summary>The season's snow for a reshaped object: trees as shared shapes, hedges and planters made to the new shape. Null: the old snow stays.</summary>
        public static Result Snow(string name, Result dressed, string material)
        {
            if (!Park39.Snow || dressed == null) return null;
            var r = new Result { At = dressed.At, Yaw = dressed.Yaw, Scale = dressed.Scale };
            if (name.StartsWith("Fade12_Tree_"))
            {
                if (dressed.Shared.StartsWith("treefar")) { r.Shared = "snowfar"; r.Parts.Add(Plants39.FarSnow(material)); }
                else { int kind = dressed.Shared[4] - '0'; r.Shared = "snow" + kind; r.Parts.Add(Tree39.Snow(kind, material)); }
                return r;
            }
            if (name.StartsWith("Fade12_Hedge_") || name.StartsWith("Fade12_Planter_"))
            {
                var m = new Part39(material);
                foreach (var p in dressed.Parts) if (p.Material == "t12_hedge" || p.Material == "t12_leaf_b" || p.Material == "t12_leaf_a") Plants39.SnowOn(m, p);
                if (m.T.Count == 0) return null;
                r.Parts.Add(m); return r;
            }
            return null;
        }
    }
}
