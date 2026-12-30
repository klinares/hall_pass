using System;
using System.Collections.Generic;
using UnityEngine;

namespace WorldTour.World.Park39
{
    /// <summary>One sub-mesh: its material's name and its own vertices. Plain managed data, so the offline pictures and the tests use the same code as the editor step.</summary>
    public sealed class Part39
    {
        public string Material;
        public readonly List<Vector3> P = new List<Vector3>(), N = new List<Vector3>();
        public readonly List<Vector2> UV = new List<Vector2>();
        public readonly List<int> T = new List<int>();
        /// <summary>Lightmap coordinates; empty unless the object is lightmapped.</summary>
        public readonly List<Vector2> UV2 = new List<Vector2>();
        public Part39(string material) { Material = material; }
        public int Triangles { get { return T.Count / 3; } }

        public int Vert(Vector3 p, Vector3 n, Vector2 uv) { P.Add(p); N.Add(n); UV.Add(uv); return P.Count - 1; }
        public int Vert(Vector3 p, Vector3 n) { return Vert(p, n, Planar(p, n)); }
        public static Vector2 Planar(Vector3 p, Vector3 n)
        {
            float ax = Mathf.Abs(n.x), ay = Mathf.Abs(n.y), az = Mathf.Abs(n.z);
            if (ay >= ax && ay >= az) return new Vector2(p.x, p.z);
            if (ax >= az) return new Vector2(n.x > 0 ? -p.z : p.z, p.y);
            return new Vector2(n.z > 0 ? p.x : -p.x, p.y);
        }
        /// <summary>A triangle wound so its front is where the vertex normals point.</summary>
        public void Tri(int a, int b, int c)
        {
            Vector3 face = Vector3.Cross(P[b] - P[a], P[c] - P[a]);
            if (Vector3.Dot(face, N[a] + N[b] + N[c]) < 0f) { T.Add(a); T.Add(c); T.Add(b); }
            else { T.Add(a); T.Add(b); T.Add(c); }
        }
        public void Quad(int a, int b, int c, int d) { Tri(a, b, c); Tri(a, c, d); }
        /// <summary>A flat-shaded triangle facing away from <paramref name="inside"/>.</summary>
        public void Flat(Vector3 a, Vector3 b, Vector3 c, Vector3 inside)
        {
            Vector3 n = Vector3.Cross(b - a, c - a); if (n.sqrMagnitude < 1e-14f) return;
            n.Normalize(); if (Vector3.Dot(n, (a + b + c) / 3f - inside) < 0f) n = -n;
            Tri(Vert(a, n), Vert(b, n), Vert(c, n));
        }

        public void Add(Part39 o, Vector3 at, float yaw, float scale)
        {
            int k = P.Count;
            for (int i = 0; i < o.P.Count; i++) { P.Add(at + G39.Yaw(o.P[i] * scale, yaw)); N.Add(G39.Yaw(o.N[i], yaw)); UV.Add(o.UV[i]); }
            foreach (int t in o.T) T.Add(k + t);
            UV2.AddRange(o.UV2);
        }
    }

    public static class G39
    {
        public static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }
        public static Vector3 Yaw(Vector3 v, float deg)
        {
            float a = deg * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
            return new Vector3(c * v.x + s * v.z, v.y, -s * v.x + c * v.z);
        }
        /// <summary>A repeatable number 0..1 from a place and a salt (no shared random state: moving one thing moves nothing else).</summary>
        public static float H(float x, float z, int salt)
        {
            unchecked
            {
                uint h = (uint)(Mathf.RoundToInt(x * 37f) * 73856093) ^ (uint)(Mathf.RoundToInt(z * 37f) * 19349663) ^ (uint)(salt * 83492791);
                h ^= h >> 13; h *= 0x5bd1e995u; h ^= h >> 15;
                return (h & 0xffffff) / 16777215f;
            }
        }
        /// <summary>Smooth noise -1..1.</summary>
        public static float Noise(Vector3 p)
        {
            return (Mathf.Sin(p.x * 1.7f + p.y * 0.9f + 1.3f) * Mathf.Sin(p.z * 1.9f - p.x * 0.6f) + Mathf.Sin(p.y * 2.3f + p.z * 1.1f + 4.1f) * Mathf.Sin(p.x * 2.9f + 2f)
                + 0.5f * Mathf.Sin(p.x * 4.3f - p.y * 3.1f + p.z * 3.7f)) / 2.1f;
        }

        // ---------- icospheres ----------

        static readonly Vector3[][] s_V = new Vector3[3][];
        static readonly int[][] s_T = new int[3][];
        public static void Ico(int level, out Vector3[] v, out int[] t)
        {
            if (s_V[level] == null)
            {
                float g = (1f + Mathf.Sqrt(5f)) / 2f;
                var vs = new List<Vector3> { V(-1, g, 0), V(1, g, 0), V(-1, -g, 0), V(1, -g, 0), V(0, -1, g), V(0, 1, g), V(0, -1, -g), V(0, 1, -g), V(g, 0, -1), V(g, 0, 1), V(-g, 0, -1), V(-g, 0, 1) };
                for (int i = 0; i < vs.Count; i++) vs[i] = vs[i].normalized;
                var ts = new List<int> { 0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8, 3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1 };
                for (int l = 0; l < level; l++)
                {
                    var mid = new Dictionary<long, int>(); var nt = new List<int>();
                    int M(int a, int b)
                    {
                        long k = a < b ? (long)a * 100000 + b : (long)b * 100000 + a;
                        if (!mid.TryGetValue(k, out int i)) { i = vs.Count; vs.Add(((vs[a] + vs[b]) * 0.5f).normalized); mid[k] = i; }
                        return i;
                    }
                    for (int i = 0; i < ts.Count; i += 3)
                    {
                        int a = ts[i], b = ts[i + 1], c = ts[i + 2], ab = M(a, b), bc = M(b, c), ca = M(c, a);
                        nt.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
                    }
                    ts = nt;
                }
                s_V[level] = vs.ToArray(); s_T[level] = ts.ToArray();
            }
            v = s_V[level]; t = s_T[level];
        }

        // ---------- lathes and tubes ----------

        /// <summary>A surface of revolution about the y axis at <paramref name="at"/>: profile points (radius, height), bottom to top. Hard edges where the profile turns sharply.</summary>
        public static void Lathe(Part39 m, Vector3 at, float[] prof, int sides, float twist = 0f)
        {
            int n = prof.Length / 2;
            for (int k = 0; k + 1 < n; k++)
            {
                float r0 = prof[2 * k], y0 = prof[2 * k + 1], r1 = prof[2 * k + 2], y1 = prof[2 * k + 3];
                Vector2 d = new Vector2(r1 - r0, y1 - y0); if (d.sqrMagnitude < 1e-10f) continue; d.Normalize();
                int first = m.P.Count;
                for (int j = 0; j <= sides; j++)
                {
                    float a = (j / (float)sides) * Mathf.PI * 2f + twist, c = Mathf.Cos(a), s = Mathf.Sin(a);
                    Vector3 nn = V(c * d.y, -d.x, s * d.y);
                    if (sides <= 6) { float fa = (Mathf.Floor(j - 0.001f) + 0.5f) / sides * Mathf.PI * 2f + twist; nn = V(Mathf.Cos(fa) * d.y, -d.x, Mathf.Sin(fa) * d.y); }
                    m.Vert(at + V(c * r0, y0, s * r0), nn, new Vector2(a * 0.5f, y0));
                    m.Vert(at + V(c * r1, y1, s * r1), nn, new Vector2(a * 0.5f, y1));
                }
                for (int j = 0; j < sides; j++)
                {
                    int i = first + 2 * j;
                    if (r0 > 1e-4f) m.Tri(i, i + 2, i + 1);
                    if (r1 > 1e-4f) m.Tri(i + 1, i + 2, i + 3);
                }
            }
        }
        /// <summary>A tapering tube through points.</summary>
        public static void Tube(Part39 m, Vector3[] path, float r0, float r1, int sides, Rect uv)
        {
            int first = m.P.Count;
            for (int k = 0; k < path.Length; k++)
            {
                Vector3 dir = (path[Mathf.Min(k + 1, path.Length - 1)] - path[Mathf.Max(k - 1, 0)]).normalized;
                Vector3 u = Vector3.Cross(dir, Mathf.Abs(dir.y) > 0.9f ? Vector3.forward : Vector3.up).normalized, w = Vector3.Cross(dir, u);
                float r = Mathf.Lerp(r0, r1, k / (float)(path.Length - 1));
                for (int j = 0; j <= sides; j++)
                {
                    float a = j / (float)sides * Mathf.PI * 2f;
                    Vector3 n = u * Mathf.Cos(a) + w * Mathf.Sin(a);
                    m.Vert(path[k] + n * r, n, new Vector2(uv.x + uv.width * j / sides, uv.y + uv.height * k / (path.Length - 1f)));
                }
            }
            int row = sides + 1;
            for (int k = 0; k + 1 < path.Length; k++)
                for (int j = 0; j < sides; j++) { int i = first + k * row + j; m.Tri(i, i + 1, i + row); m.Tri(i + 1, i + row + 1, i + row); }
        }
        /// <summary>A box with chamfered vertical and top edges, sharp normals.</summary>
        public static void Box(Part39 m, Vector3 c, Vector3 size, float yaw, float ch = 0.012f)
        {
            Vector3 h = size * 0.5f; ch = Mathf.Min(ch, Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * 0.6f);
            Vector3[] Ring(float y, float inset)
            {
                float x = h.x - inset, z = h.z - inset;
                var r = new[] { V(-x + ch, y, -z), V(x - ch, y, -z), V(x, y, -z + ch), V(x, y, z - ch), V(x - ch, y, z), V(-x + ch, y, z), V(-x, y, z - ch), V(-x, y, -z + ch) };
                for (int i = 0; i < 8; i++) r[i] = c + Yaw(r[i], yaw);
                return r;
            }
            var rings = new[] { Ring(-h.y, 0f), Ring(h.y - ch, 0f), Ring(h.y, ch) };
            for (int k = 0; k < 2; k++)
                for (int i = 0; i < 8; i++)
                {
                    int j = (i + 1) % 8;
                    m.Flat(rings[k][i], rings[k][j], rings[k + 1][j], c);
                    m.Flat(rings[k][i], rings[k + 1][j], rings[k + 1][i], c);
                }
            for (int i = 1; i < 7; i++) m.Flat(rings[2][0], rings[2][i], rings[2][i + 1], c);
        }

        // ---------- connected pieces of an old mesh ----------

        public struct Comp { public int Count; public Vector3 Min, Max, Centroid; public List<int> Verts; public Vector3 Center { get { return (Min + Max) * 0.5f; } } public Vector3 Size { get { return Max - Min; } } }

        public static List<Comp> Components(Part39 p)
        {
            var key = new Dictionary<(int, int, int), int>(); var id = new int[p.P.Count];
            for (int i = 0; i < p.P.Count; i++)
            {
                var k = (Mathf.RoundToInt(p.P[i].x * 500f), Mathf.RoundToInt(p.P[i].y * 500f), Mathf.RoundToInt(p.P[i].z * 500f));
                if (!key.TryGetValue(k, out int v)) key[k] = v = key.Count;
                id[i] = v;
            }
            var par = new int[key.Count]; for (int i = 0; i < par.Length; i++) par[i] = i;
            int F(int a) { while (par[a] != a) { par[a] = par[par[a]]; a = par[a]; } return a; }
            for (int i = 0; i + 2 < p.T.Count; i += 3)
            {
                int a = F(id[p.T[i]]), b = F(id[p.T[i + 1]]), c = F(id[p.T[i + 2]]);
                par[b] = a; par[F(c)] = a;
            }
            var index = new Dictionary<int, int>(); var list = new List<Comp>(); var tris = new List<int>();
            var seen = new bool[p.P.Count];
            for (int i = 0; i + 2 < p.T.Count; i += 3)
            {
                int r = F(id[p.T[i]]);
                if (!index.TryGetValue(r, out int n)) { n = list.Count; index[r] = n; list.Add(new Comp { Min = p.P[p.T[i]], Max = p.P[p.T[i]], Verts = new List<int>() }); }
                var c = list[n]; c.Count++;
                for (int j = 0; j < 3; j++)
                {
                    int v = p.T[i + j]; if (seen[v]) continue; seen[v] = true;
                    c.Verts.Add(v); c.Min = Vector3.Min(c.Min, p.P[v]); c.Max = Vector3.Max(c.Max, p.P[v]);
                }
                list[n] = c;
            }
            for (int n = 0; n < list.Count; n++)
            {
                var c = list[n]; Vector3 s = Vector3.zero; foreach (int v in c.Verts) s += p.P[v]; c.Centroid = s / Mathf.Max(1, c.Verts.Count); list[n] = c;
            }
            return list;
        }
    }
}
