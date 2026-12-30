using System.Collections.Generic;
using UnityEngine;

namespace WorldTour.World.Park39
{
    /// <summary>Bushes, hedges, pot plants, flower beds, planters and grass tufts, each made where the town builder had its ball, box or disc.</summary>
    public static class Plants39
    {
        public static Part39 Greenery(Part39 old)
        {
            var m = new Part39(old.Material);
            var comps = G39.Components(old);
            foreach (var c in comps)
            {
                Vector3 s = c.Size, mid = c.Center;
                if (s.x < 0.3f && s.z < 0.3f && s.y > 0.7f) { Blade(m, G39.V(c.Centroid.x, c.Min.y, c.Centroid.z), s.y, mid.x, mid.z); continue; }
                if (c.Count >= 400) { Hedge(m, old, c); continue; }
                if (Mathf.Max(s.x, s.z) < 0.47f) { Rosette(m, G39.V(mid.x, c.Min.y, mid.z), Mathf.Max(s.x, s.z), Mathf.Max(s.y, 0.16f)); continue; }
                if (c.Count == 100 && s.x > 0.45f && s.x < 0.75f && s.y > 0.45f) { Keep(m, old, c); continue; }   // a pot's ball
                if (c.Min.y > 0.4f && s.x <= 1.35f && s.z <= 1.35f && s.y <= 0.8f) { Sprigs(m, mid, s); continue; }   // a ball riding on a hedge: loose leaves instead
                Mound(m, mid, s, 12);
            }
            return m;
        }

        static float Seed(Vector3 p) { return G39.H(p.x, p.z, 5) * 40f; }

        /// <summary>A leafy shrub: a lumpy dome, flat beneath, with leaves standing out of it.</summary>
        public static void Mound(Part39 m, Vector3 c, Vector3 size, int leaves)
        {
            G39.Ico(1, out var iv, out var it);
            float seed = Seed(c);
            float rx = size.x * 0.5f, ry = size.y * 0.5f, rz = size.z * 0.5f;
            int first = m.P.Count;
            for (int i = 0; i < iv.Length; i++)
            {
                Vector3 d = iv[i];
                float lump = 0.95f + 0.2f * G39.Noise(d * 2.2f + G39.V(seed, seed * 0.3f, seed * 0.7f));
                float h = d.y < 0f ? ry * 0.75f : ry * 1.05f;
                m.Vert(c + G39.V(d.x * rx * lump, d.y * h * lump, d.z * rz * lump), (G39.V(d.x / rx, d.y / ry, d.z / rz).normalized + Vector3.up * 0.25f).normalized);
            }
            for (int t = 0; t < it.Length; t += 3) m.Tri(first + it[t], first + it[t + 1], first + it[t + 2]);
            for (int i = 0; i < leaves; i++)
            {
                float y = 0.9f - 1.15f * (i + 0.5f) / leaves, rad = Mathf.Sqrt(1f - y * y), a = i * 2.39996f + seed;
                Vector3 d = G39.V(Mathf.Cos(a) * rad, y, Mathf.Sin(a) * rad);
                Vector3 at = c + G39.V(d.x * rx, d.y * ry, d.z * rz) * 0.98f;
                Vector3 side = Vector3.Cross(d, Vector3.up).normalized; if (side.sqrMagnitude < 0.1f) side = Vector3.right;
                Vector3 along = (d * 0.7f + side * (G39.H(i, seed, 9) * 2f - 1f) * 0.8f + Vector3.up * 0.15f).normalized;
                Leaf(m, at, along, Vector3.Cross(d, along).normalized, d, Mathf.Min(0.3f, Mathf.Max(rx, rz) * 0.45f));
            }
        }

        /// <summary>A pointed two-sided leaf.</summary>
        public static void Leaf(Part39 m, Vector3 at, Vector3 along, Vector3 across, Vector3 n, float len)
        {
            n = (n + Vector3.up * 0.4f).normalized;
            int a = m.Vert(at - along * len * 0.1f, n), b = m.Vert(at + along * len * 0.45f + across * len * 0.34f + n * 0.02f, n),
                c = m.Vert(at + along * len, n), d = m.Vert(at + along * len * 0.45f - across * len * 0.34f + n * 0.02f, n);
            m.T.AddRange(new[] { a, b, c, a, c, d, a, c, b, a, d, c });
        }

        static void Rosette(Part39 m, Vector3 foot, float w, float h)
        {
            float seed = Seed(foot);
            for (int i = 0; i < 7; i++)
            {
                float a = i * 51.4f + seed * 9f, lift = i == 0 ? 1.6f : 0.35f + 0.6f * G39.H(i, seed, 2);
                Vector3 along = G39.Yaw(G39.V(1f, lift, 0f), a).normalized, across = G39.Yaw(G39.V(0, 0, 1f), a);
                Leaf(m, foot + G39.V(0, h * 0.18f, 0), along, across, Vector3.Cross(across, along), Mathf.Max(w * 0.72f, 0.17f));
            }
        }

        static void Sprigs(Part39 m, Vector3 c, Vector3 size)
        {
            float seed = Seed(c);
            for (int i = 0; i < 8; i++)
            {
                float a = i * 45f + seed * 7f;
                Vector3 along = G39.Yaw(G39.V(1f, 0.25f + 0.9f * G39.H(i, seed, 4), 0f), a).normalized, across = G39.Yaw(G39.V(0, 0, 1f), a);
                Leaf(m, c + G39.Yaw(G39.V(size.x * 0.18f, -size.y * 0.22f, 0f), a), along, across, Vector3.Cross(across, along), size.x * 0.36f);
            }
        }

        /// <summary>A pot's bush: a rounded cone in two tiers.</summary>
        static void Topiary(Part39 m, Vector3 c, Vector3 s)
        {
            Mound(m, c + G39.V(0, -s.y * 0.08f, 0), G39.V(s.x * 1.02f, s.y * 0.78f, s.z * 1.02f), 12);
            Mound(m, c + G39.V(0, s.y * 0.40f, 0), G39.V(s.x * 0.68f, s.y * 0.7f, s.z * 0.68f), 8);
        }

        /// <summary>A reed leaf: a tapering blade that bends over.</summary>
        static void Blade(Part39 m, Vector3 foot, float h, float x, float z)
        {
            float a = G39.H(x, z, 6) * 360f, lean = 0.12f + 0.3f * G39.H(x, z, 8);
            Vector3 dir = G39.Yaw(Vector3.right, a), wide = G39.Yaw(Vector3.forward, a) * 0.045f;
            int first = m.P.Count;
            for (int k = 0; k <= 3; k++)
            {
                float u = k / 3f;
                Vector3 p = foot + Vector3.up * (h * (u - 0.12f * u * u)) + dir * (lean * h * u * u);
                Vector3 n = (-dir + Vector3.up * 0.7f).normalized;
                float w = k == 3 ? 0.08f : 1f - 0.45f * u;
                m.Vert(p - wide * w, n); m.Vert(p + wide * w, n);
            }
            for (int k = 0; k < 3; k++)
            {
                int i = first + 2 * k;
                m.T.AddRange(new[] { i, i + 2, i + 1, i + 1, i + 2, i + 3, i, i + 1, i + 2, i + 1, i + 3, i + 2 });
            }
        }

        /// <summary>A clipped hedge in place of a rounded box: a shaped section with a soft top, swept along it with small swells.</summary>
        static void Hedge(Part39 m, Part39 old, G39.Comp c)
        {
            // which way it runs
            Vector3 o = c.Centroid; float xx = 0, zz = 0, xz = 0;
            foreach (int v in c.Verts) { float dx = old.P[v].x - o.x, dz = old.P[v].z - o.z; xx += dx * dx; zz += dz * dz; xz += dx * dz; }
            float ang = 0.5f * Mathf.Atan2(2f * xz, xx - zz);
            Vector3 along = G39.V(Mathf.Cos(ang), 0, Mathf.Sin(ang)), across = G39.V(-along.z, 0, along.x);
            float a0 = 1e9f, a1 = -1e9f, w0 = 1e9f, w1 = -1e9f;
            foreach (int v in c.Verts) { Vector3 d = old.P[v] - o; float a = Vector3.Dot(d, along), w = Vector3.Dot(d, across); a0 = Mathf.Min(a0, a); a1 = Mathf.Max(a1, a); w0 = Mathf.Min(w0, w); w1 = Mathf.Max(w1, w); }
            float len = a1 - a0, hw = (w1 - w0) * 0.5f, y0 = c.Min.y, h = c.Size.y;
            Vector3 centre = G39.V(o.x, y0, o.z) + along * (a0 + a1) * 0.5f + across * (w0 + w1) * 0.5f;
            float[] sw = { -0.96f, -1.08f, -0.9f, -0.45f, 0.45f, 0.9f, 1.08f, 0.96f }, sy = { 0f, 0.55f, 0.93f, 1.1f, 1.1f, 0.93f, 0.55f, 0f };
            int n = Mathf.Max(2, Mathf.RoundToInt(len / 0.42f)), P = sw.Length, first = m.P.Count;
            for (int k = 0; k <= n; k++)
            {
                float u = k / (float)n, t = -len * 0.5f + len * u;
                float end = (k == 0 || k == n) ? 0.82f : 1f;
                for (int j = 0; j < P; j++)
                {
                    float swell = 1f + 0.11f * G39.Noise(centre * 0.7f + G39.V(t * 2.6f, j * 1.3f, t)) + (G39.H(k, j, (int)(Mathf.Abs(centre.x) * 7f)) - 0.5f) * 0.1f;
                    Vector3 p = centre + along * t + across * (sw[j] * hw * swell * end) + Vector3.up * (sy[j] * h * (sy[j] > 0 ? swell * (end < 1f ? 0.9f : 1f) : 1f));
                    Vector3 nr = (across * sw[j] * (sy[j] > 1f ? 0.25f : 1f) + Vector3.up * (sy[j] - 0.45f) * 1.6f).normalized;
                    m.Vert(p, nr);
                }
            }
            for (int k = 0; k < n; k++)
                for (int j = 0; j + 1 < P; j++) { int i = first + k * P + j; m.Tri(i, i + 1, i + P); m.Tri(i + 1, i + P + 1, i + P); }
            foreach (int k in new[] { 0, n })
            {
                Vector3 nn = along * (k == 0 ? -1f : 1f);
                int b = m.P.Count;
                for (int j = 0; j < P; j++) m.Vert(m.P[first + k * P + j], nn);
                for (int j = 1; j + 1 < P; j++) m.Tri(b, b + j, b + j + 1);
            }
        }

        // ---------- pots, soil, flowers, planters ----------

        /// <summary>The bright orange pot becomes a stone pot with a foot, belly and rim.</summary>
        public static Part39 Pots(Part39 old)
        {
            var comps = G39.Components(old);
            if (comps.Count == 0) return null;
            foreach (var c in comps) if (c.Count != 144 || c.Size.x > 0.75f || c.Size.y > 0.65f) return null;   // not (only) pots: leave the whole object
            var m = new Part39("t12_stone");
            foreach (var c in comps)
            {
                float s = c.Size.x / 0.6f;
                var prof = new[] { 0.21f, 0f, 0.21f, 0.06f, 0.16f, 0.1f, 0.25f, 0.22f, 0.27f, 0.36f, 0.31f, 0.42f, 0.31f, 0.5f, 0.25f, 0.5f, 0.24f, 0.45f, 0.01f, 0.45f };
                for (int i = 0; i < prof.Length; i++) prof[i] *= s;
                G39.Lathe(m, G39.V(c.Center.x, c.Min.y, c.Center.z), prof, 12);
            }
            return m;
        }

        /// <summary>Bed soil: a low rounded mound with soft corners instead of a flat slab.</summary>
        public static Part39 Soil(Part39 old)
        {
            var m = new Part39(old.Material);
            foreach (var c in G39.Components(old))
            {
                Vector3 s = c.Size, mid = c.Center;
                if (c.Min.y > 0.4f || s.x < 0.8f || s.z < 0.8f) { Keep(m, old, c); continue; }
                const int N = 24;
                float[] rr = { 1.0f, 0.93f, 0.72f, 0.38f }, yy = { 0f, 0.8f, 1.25f, 1.5f };
                float h = Mathf.Max(0.1f, s.y);
                int first = m.P.Count;
                for (int k = 0; k < rr.Length; k++)
                    for (int j = 0; j < N; j++)
                    {
                        float a = j / (float)N * Mathf.PI * 2f, ca = Mathf.Cos(a), sa = Mathf.Sin(a);
                        float ex = Mathf.Sign(ca) * Mathf.Pow(Mathf.Abs(ca), 0.55f), ez = Mathf.Sign(sa) * Mathf.Pow(Mathf.Abs(sa), 0.55f);
                        float wob = 1f + 0.04f * G39.Noise(mid + G39.V(ca * 3f, k, sa * 3f));
                        Vector3 p = G39.V(mid.x + ex * s.x * 0.5f * rr[k] * wob, c.Min.y + h * yy[k] * wob, mid.z + ez * s.z * 0.5f * rr[k] * wob);
                        m.Vert(p, G39.V(ex * (1.4f - yy[k]) * 0.8f, 0.7f, ez * (1.4f - yy[k]) * 0.8f).normalized);
                    }
                int top = m.Vert(G39.V(mid.x, c.Min.y + h * 1.55f, mid.z), Vector3.up);
                for (int k = 0; k + 1 < rr.Length; k++)
                    for (int j = 0; j < N; j++) m.Quad(first + k * N + j, first + k * N + (j + 1) % N, first + (k + 1) * N + (j + 1) % N, first + (k + 1) * N + j);
                for (int j = 0; j < N; j++) m.Tri(first + 3 * N + j, first + 3 * N + (j + 1) % N, top);
            }
            return m;
        }

        public static void Keep(Part39 m, Part39 old, G39.Comp c)
        {
            var map = new Dictionary<int, int>(); var has = new HashSet<int>(c.Verts);
            foreach (int v in c.Verts) map[v] = m.Vert(old.P[v], old.N[v], old.UV[v]);
            for (int i = 0; i + 2 < old.T.Count; i += 3)
                if (has.Contains(old.T[i]) && has.Contains(old.T[i + 1]) && has.Contains(old.T[i + 2])) { m.T.Add(map[old.T[i]]); m.T.Add(map[old.T[i + 1]]); m.T.Add(map[old.T[i + 2]]); }
        }

        /// <summary>Flat flower discs become five cupped petals.</summary>
        public static Part39 Flowers(Part39 old)
        {
            var m = new Part39(old.Material);
            foreach (var c in G39.Components(old))
            {
                Vector3 s = c.Size, mid = c.Center;
                if (c.Count > 40 || s.x > 0.45f || s.z > 0.45f) { Keep(m, old, c); continue; }
                float r = Mathf.Max(s.x, s.z) * 0.62f, spin = G39.H(mid.x, mid.z, 4) * 72f;
                float tx = (G39.H(mid.x, mid.z, 12) - 0.5f) * 0.5f, tz = (G39.H(mid.x, mid.z, 13) - 0.5f) * 0.5f;
                Vector3 up = G39.V(tx, 1f, tz).normalized;
                int centre = m.Vert(mid + up * 0.005f, up);
                for (int i = 0; i < 5; i++)
                {
                    float a = spin + i * 72f;
                    Vector3 Rim(float deg, float k, float lift) { Vector3 d = G39.Yaw(Vector3.right, deg); d -= up * Vector3.Dot(d, up); return mid + d.normalized * (r * k) + up * (r * lift); }
                    int p = m.Vert(Rim(a - 34f, 0.82f, 0.28f), up), q = m.Vert(Rim(a, 1.12f, 0.42f), up), t = m.Vert(Rim(a + 34f, 0.82f, 0.28f), up);
                    m.Tri(centre, p, q); m.Tri(centre, q, t);
                }
            }
            return m;
        }

        /// <summary>A planter as joinery: a plinth, a recessed body, four corner posts and a capping rim round the soil.</summary>
        public static Part39 PlanterBox(Part39 old)
        {
            var comps = G39.Components(old);
            if (comps.Count != 1) return null;
            var c = comps[0]; Vector3 mid = c.Center, s = c.Size;
            float y = c.Min.y, w = s.x, d = s.z, h = s.y;
            var m = new Part39(old.Material);
            G39.Box(m, G39.V(mid.x, y + 0.045f, mid.z), G39.V(w + 0.04f, 0.09f, d + 0.04f), 0f, 0.02f);
            G39.Box(m, G39.V(mid.x, y + h * 0.5f, mid.z), G39.V(w - 0.1f, h - 0.1f, d - 0.1f), 0f);
            foreach (float x in new[] { -1f, 1f })
                foreach (float z in new[] { -1f, 1f }) G39.Box(m, G39.V(mid.x + x * (w * 0.5f - 0.045f), y + h * 0.52f, mid.z + z * (d * 0.5f - 0.045f)), G39.V(0.1f, h * 0.98f, 0.1f), 0f, 0.015f);
            foreach (float z in new[] { -1f, 1f }) G39.Box(m, G39.V(mid.x, y + h - 0.035f, mid.z + z * (d * 0.5f - 0.035f)), G39.V(w + 0.06f, 0.08f, 0.1f), 0f, 0.02f);
            foreach (float x in new[] { -1f, 1f }) G39.Box(m, G39.V(mid.x + x * (w * 0.5f - 0.035f), y + h - 0.035f, mid.z), G39.V(0.1f, 0.08f, d - 0.1f), 0f, 0.02f);
            return m;
        }

        // ---------- tufts, far trees, snow ----------

        public const int MaxTufts = 650;

        /// <summary>Grass tufts along the park paths' edging, so path and lawn no longer meet in a ruled line.</summary>
        public static void Tufts(Part39 m, Part39 curbs)
        {
            var seen = new HashSet<(int, int)>(); var spots = new List<Vector3>();
            foreach (var p in curbs.P)
            {
                var cell = (Mathf.FloorToInt(p.x / 0.42f), Mathf.FloorToInt(p.z / 0.42f));
                if (!seen.Add(cell) || G39.H(p.x, p.z, 21) > 0.72f) continue;
                if (p.y > 0.3f || InWater(p.x, p.z)) continue;
                spots.Add(p);
            }
            int step = Mathf.Max(1, Mathf.CeilToInt(spots.Count / (float)MaxTufts));
            for (int s = 0; s < spots.Count; s += step)
            {
                Vector3 p = spots[s];
                Vector3 foot = G39.V(p.x + (G39.H(p.x, p.z, 22) - 0.5f) * 0.3f, 0.02f, p.z + (G39.H(p.x, p.z, 23) - 0.5f) * 0.3f);
                float big = 0.14f + 0.16f * G39.H(p.x, p.z, 24);
                for (int i = 0; i < 5; i++)
                {
                    float a = i * 72f + G39.H(p.x, p.z, 25) * 72f;
                    Vector3 root = foot + G39.Yaw(G39.V(0.07f, 0, 0), a), wide = G39.Yaw(Vector3.forward, a) * 0.035f;
                    Vector3 tip = root + G39.Yaw(G39.V(big * 0.55f, big * (i % 2 == 0 ? 1.15f : 0.8f), 0), a);
                    Vector3 n = Vector3.up;
                    int x = m.Vert(root - wide, n), y = m.Vert(root + wide, n), z = m.Vert(tip, n);
                    m.T.AddRange(new[] { x, z, y, x, y, z });
                }
            }
        }

        /// <summary>The pond, its arm and the fountain basin (the town builder's own places), with a little margin.</summary>
        public static bool InWater(float x, float z)
        {
            bool In(float cx, float cz, float rx, float rz) { float a = (x - cx) / (rx + 0.25f), b = (z - cz) / (rz + 0.25f); return a * a + b * b < 1f; }
            return In(-32.5f, -15f, 5.6f, 4.1f) || In(-25.6f, -13.2f, 3.4f, 2.1f) || In(-22f, -6f, 2.75f, 2.75f);
        }

        public static Part39 FarTree(int cool)
        {
            var m = new Part39(Tree39.Material);
            G39.Tube(m, new[] { G39.V(0, 0, 0), G39.V(0, 1.2f, 0), G39.V(0.1f, 3.4f, 0) }, 0.42f, 0.14f, 6, Tree39.Tile(6));
            Tree39.Far(m, FarClumps, cool);
            return m;
        }
        public static readonly Tree39.Clump[] FarClumps = { new Tree39.Clump(-0.6f, 4.1f, 0.2f, 2.1f, 1.6f), new Tree39.Clump(1.1f, 4.6f, -0.4f, 1.8f, 1.45f), new Tree39.Clump(-0.1f, 5.7f, 0f, 1.7f, 1.45f) };

        public static Part39 FarSnow(string material)
        {
            var m = new Part39(material);
            int k = 0; foreach (var c in FarClumps) Tree39.Cap(m, c.C, c.R, c.H, 7 + k++);
            return m;
        }

        /// <summary>Snow on a hedge or shrub: its larger upward faces, lifted a little (single leaves stay bare).</summary>
        public static void SnowOn(Part39 m, Part39 p)
        {
            foreach (var c in G39.Components(p))
            {
                if (c.Count < 40) continue;
                var has = new HashSet<int>(c.Verts); var map = new Dictionary<int, int>();
                for (int i = 0; i + 2 < p.T.Count; i += 3)
                {
                    int a = p.T[i], b = p.T[i + 1], d = p.T[i + 2];
                    if (!has.Contains(a)) continue;
                    Vector3 face = Vector3.Cross(p.P[b] - p.P[a], p.P[d] - p.P[a]).normalized;
                    if (face.y < 0.62f) continue;
                    int V(int v)
                    {
                        if (!map.TryGetValue(v, out int o)) map[v] = o = m.Vert(p.P[v] + Vector3.up * 0.045f, (p.N[v] + Vector3.up).normalized);
                        return o;
                    }
                    int x = V(a), y = V(b), z = V(d);
                    m.T.Add(x); m.T.Add(y); m.T.Add(z);
                }
            }
        }
    }
}
