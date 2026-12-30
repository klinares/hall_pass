using System.Collections.Generic;
using UnityEngine;

namespace WorldTour.World.Park39
{
    /// <summary>
    /// The edge of town: windows on the bare ends of the south houses and chimneys on their flat roofs, and behind them what the north side
    /// already has: a belt of round tree tops and two soft ridges. All of it goes into objects that are there (no new draw).
    /// </summary>
    public static class Horizon39
    {
        static Part39 Find(List<Part39> parts, params string[] mats)
        {
            foreach (var m in mats) foreach (var p in parts) if (p.Material == m) return p;
            return null;
        }

        /// <summary>What to add to a south house, one entry per sub-mesh material used.</summary>
        public static List<Part39> House(List<Part39> parts)
        {
            var res = new List<Part39>();
            if (parts.Count == 0) return res;
            var wall = parts[0];
            var frame = Find(parts, "t12_trim_white", "t12_trim_cream");
            var glass = Find(parts, "t12_glass_window", "t12_glass_window_b");
            if (frame == null || glass == null) return res;
            Vector3 lo = Vector3.one * 1e9f, hi = -lo; foreach (var v in wall.P) { lo = Vector3.Min(lo, v); hi = Vector3.Max(hi, v); }
            var f = new Part39(frame.Material); var g = new Part39(glass.Material); var w = new Part39(wall.Material);
            float depth = hi.z - lo.z;
            foreach (float side in new[] { -1f, 1f })
            {
                float x = side < 0 ? lo.x : hi.x;
                foreach (float y in new[] { 1.55f, 4.3f, 7f })
                {
                    if (y + 0.9f > hi.y) continue;
                    foreach (float t in new[] { 0.27f, 0.73f })
                    {
                        float z = lo.z + depth * t;
                        G39.Box(g, G39.V(x + side * 0.02f, y, z), G39.V(0.05f, 1.15f, 0.95f), 0f, 0.005f);
                        G39.Box(f, G39.V(x + side * 0.05f, y + 0.64f, z), G39.V(0.14f, 0.14f, 1.2f), 0f, 0.02f);
                        G39.Box(f, G39.V(x + side * 0.08f, y - 0.63f, z), G39.V(0.22f, 0.11f, 1.24f), 0f, 0.02f);
                        foreach (float e in new[] { -0.52f, 0f, 0.52f }) G39.Box(f, G39.V(x + side * 0.05f, y, z + e), G39.V(0.08f, 1.15f, e == 0f ? 0.05f : 0.1f), 0f, 0.005f);
                    }
                }
                // a band at each floor, carried round from the front
                for (float y = 2.9f; y < hi.y - 0.8f; y += 2.75f) G39.Box(f, G39.V(x + side * 0.05f, y, (lo.z + hi.z) / 2f), G39.V(0.14f, 0.16f, depth), 0f, 0.02f);
            }
            if (Find(parts, "t12_roof_flat") != null)
                foreach (float t in new[] { 0.24f, 0.7f })
                {
                    float x = Mathf.Lerp(lo.x, hi.x, t), z = (lo.z + hi.z) / 2f;
                    G39.Box(w, G39.V(x, hi.y + 1.1f, z), G39.V(0.7f, 1.9f, 0.7f), 0f, 0.03f);
                    G39.Box(f, G39.V(x, hi.y + 2.12f, z), G39.V(0.86f, 0.14f, 0.86f), 0f, 0.03f);
                }
            foreach (var p in new[] { f, g, w }) if (p.T.Count > 0) res.Add(p);
            return res;
        }

        /// <summary>The tree belt behind the south houses, for one of the hill trees' materials (index 0..3).</summary>
        public static Part39 Belt(int tone)
        {
            string[] mats = { "t12_hill_leaf_a", "t12_hill_leaf_b", "t12_hill_leaf_c", "t12_hill_leaf_warm" };
            var m = new Part39(mats[tone]);
            G39.Ico(1, out var iv, out var it);
            int i = 0;
            for (int row = 0; row < 2; row++)
                for (float x = -96f + row * 2.2f; x <= 96f; x += 4.4f, i++)
                {
                    if (i % 4 != tone) continue;
                    float z = -54f - row * 7f - 3.5f * G39.H(x, row, 21), r = 2.3f + 1.5f * G39.H(x, row, 22) + row * 0.5f, y = 2.4f + row * 1.6f + 1.4f * G39.H(x, row, 23);
                    foreach (var at in new[] { new Vector3(0, y, 0), new Vector3(r * 0.75f, y - r * 0.45f, 0.6f), new Vector3(-r * 0.7f, y - r * 0.55f, 0.3f) })
                    {
                        float k = at.x == 0f ? r : r * 0.72f; int first = m.P.Count;
                        foreach (var d in iv) m.Vert(G39.V(x, 0, z) + at + d * k, (d + Vector3.up * 0.35f).normalized);
                        for (int t = 0; t < it.Length; t += 3) m.Tri(first + it[t], first + it[t + 1], first + it[t + 2]);
                    }
                }
            return m;
        }

        /// <summary>Two soft ridges beyond the belt, in the hills' grass.</summary>
        public static Part39 Ridges()
        {
            var m = new Part39("t12_grass_hill");
            const int N = 60, Rows = 6;
            for (int ridge = 0; ridge < 2; ridge++)
            {
                float z0 = -76f - ridge * 42f, height = 7f + ridge * 8f, wide = 16f + ridge * 8f;
                int first = m.P.Count;
                for (int j = 0; j <= Rows; j++)
                {
                    float t = j / (float)Rows, a = t * Mathf.PI;
                    for (int i = 0; i <= N; i++)
                    {
                        float x = -180f + 360f * i / N;
                        float h = height * (0.7f + 0.22f * Mathf.Sin(x * 0.047f + ridge * 2.1f) + 0.12f * Mathf.Sin(x * 0.11f + 1.3f));
                        float y = -0.4f + h * Mathf.Sin(a), z = z0 + wide * Mathf.Cos(a);
                        m.Vert(G39.V(x, y, z), G39.V(0f, wide, h * Mathf.Cos(a)).normalized);
                    }
                }
                for (int j = 0; j < Rows; j++)
                    for (int i = 0; i < N; i++) { int v = first + j * (N + 1) + i; m.Quad(v, v + 1, v + N + 2, v + N + 1); }
            }
            return m;
        }
    }
}
