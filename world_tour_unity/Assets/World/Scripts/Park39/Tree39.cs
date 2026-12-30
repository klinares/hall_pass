using System.Collections.Generic;
using UnityEngine;

namespace WorldTour.World.Park39
{
    /// <summary>
    /// The town's trees: three shapes (broad, upright, spreading) in the town atlas material, a warm and a cool green each. A trunk with a root flare,
    /// limbs seen into the crown, and a crown of overlapping soft leaf masses with small leaves along the outline. All at size 1 with the foot at the origin.
    /// </summary>
    public static class Tree39
    {
        public const string Material = "t12_tree";
        /// <summary>The crown never leaves this: the town builder's trees reached about 3.5 across and 9.6 up, and the shop signs were placed to show past them.</summary>
        public const float MaxRadius = 3.6f, MaxHeight = 11.0f, MinCrown = 3.3f;
        /// <summary>The shapes are drawn a little tall; stood at this size they are about the height of the trees they replace.</summary>
        public const float Fit = 0.86f;
        const int TLight = 0, TMid = 2, TDark = 4, TBark = 6;

        public static Rect Tile(int i)
        {
            const float pad = 8f / 512f;
            return new Rect((i % 2) * 0.5f + pad, (i / 2) * 0.25f + pad, 0.5f - 2f * pad, 0.25f - 2f * pad);
        }

        public struct Clump { public Vector3 C; public float R, H; public Clump(float x, float y, float z, float r, float h) { C = new Vector3(x, y, z); R = r; H = h; } }

        /// <summary>The overlapping leaf masses of each crown: broad and domed, tall and oval, wide and spreading.</summary>
        public static readonly Clump[][] Kinds =
        {
            new[] { new Clump(0f,6.7f,0f,2.15f,1.8f), new Clump(1.85f,6.1f,0.35f,1.35f,1.15f), new Clump(0.45f,5.8f,1.85f,1.3f,1.1f), new Clump(-1.7f,6.2f,0.95f,1.4f,1.2f),
                    new Clump(-1.3f,5.8f,-1.45f,1.3f,1.1f), new Clump(0.95f,6.3f,-1.65f,1.35f,1.15f), new Clump(1.0f,7.8f,0.5f,1.35f,1.15f), new Clump(-0.95f,7.7f,0.25f,1.35f,1.15f),
                    new Clump(0.1f,7.8f,-1.05f,1.25f,1.05f), new Clump(0.1f,8.7f,0.1f,1.2f,0.95f) },
            new[] { new Clump(0f,6.2f,0f,1.85f,1.7f), new Clump(0.1f,7.9f,0.05f,1.6f,1.55f), new Clump(0f,9.2f,0f,1.0f,0.95f), new Clump(1.2f,5.6f,0.35f,1.15f,1.05f),
                    new Clump(-0.95f,5.4f,0.85f,1.15f,1.05f), new Clump(-0.75f,5.7f,-1.1f,1.15f,1.05f), new Clump(1.05f,7.2f,-0.7f,1.1f,1.05f), new Clump(-1.15f,7.3f,0.1f,1.1f,1.05f),
                    new Clump(0.35f,7.1f,1.1f,1.1f,1.05f), new Clump(0.5f,8.6f,0.35f,0.95f,0.9f) },
            new[] { new Clump(0f,6.7f,0f,2.0f,1.5f), new Clump(2.15f,6.0f,0.2f,1.35f,0.95f), new Clump(1.05f,5.8f,1.9f,1.25f,0.95f), new Clump(-1.25f,6.1f,1.75f,1.3f,1.0f),
                    new Clump(-2.15f,6.0f,-0.3f,1.35f,0.95f), new Clump(-0.9f,5.9f,-1.9f,1.3f,0.95f), new Clump(1.3f,6.2f,-1.7f,1.3f,1.0f), new Clump(0.9f,7.6f,0.55f,1.35f,1.05f),
                    new Clump(-1.0f,7.55f,0.1f,1.35f,1.05f), new Clump(0.05f,7.75f,-1.0f,1.2f,0.95f) },
        };

        public static Part39 Build(int kind, int cool)
        {
            var m = new Part39(Material);
            Rect bark = Tile(TBark);
            Vector3 crown = Crown(Kinds[kind]);
            // trunk: a root flare, a slight bend, thinning into the crown
            float bend = kind == 2 ? 0.24f : 0.14f;
            G39.Tube(m, new[] { G39.V(0, 0, 0), G39.V(0, 0.28f, 0), G39.V(0.02f, 0.8f, 0) }, 0.5f, 0.3f, 10, bark);
            G39.Tube(m, new[] { G39.V(0.02f, 0.8f, 0), G39.V(bend * 0.6f, 2.2f, 0.02f), G39.V(bend, 3.6f, 0), G39.V(bend * 0.5f, 5.0f, -0.05f), G39.V(0, 7.0f, 0) },
                0.3f, 0.09f, 10, bark);
            for (int i = 0; i < 4; i++)   // surface roots
            {
                float a = i * 92f + 20f;
                G39.Tube(m, new[] { G39.Yaw(G39.V(0.2f, 0.34f, 0), a), G39.Yaw(G39.V(0.48f, 0.1f, 0.03f), a), G39.Yaw(G39.V(0.72f, 0.0f, 0.08f), a) }, 0.16f, 0.04f, 5, bark);
            }
            int limbs = 0;
            foreach (var c in Kinds[kind])
            {
                if (Mathf.Abs(c.C.x) + Mathf.Abs(c.C.z) < 1.2f || c.C.y > 6.9f) continue;
                float from = 3.0f + 0.35f * (limbs++ % 4);
                Vector3 a = G39.V(bend * 0.8f, from, 0), b = c.C + G39.V(0, -c.H * 0.25f, 0), mid = Vector3.Lerp(a, b, 0.5f) + G39.V(0, 0.35f, 0);
                G39.Tube(m, new[] { a, mid, b }, 0.17f, 0.05f, 6, bark);
            }
            for (int k = 0; k < Kinds[kind].Length; k++) Mass(m, Kinds[kind], k, crown, cool, kind * 31 + k, Kinds[kind][k].R > 1.25f ? 2 : 1, 46);
            return m;
        }

        public static Vector3 Crown(Clump[] all)
        {
            var sum = Vector3.zero; float n = 0; foreach (var c in all) { sum += c.C * (c.R * c.R); n += c.R * c.R; }
            return sum / n + Vector3.down * 0.5f;
        }

        /// <summary>Where a point of the crown samples the atlas: light at the top, darker underneath, with the leaf texture running through.</summary>
        static Vector2 Shade(Vector3 p, Vector3 n, float crownY, int cool)
        {
            float t = Mathf.Clamp01(0.42f - 0.14f * n.y - 0.12f * (p.y - crownY));
            float Fold(float x) { x = x - 2f * Mathf.Floor(x * 0.5f); return x > 1f ? 2f - x : x; }
            return new Vector2((cool == 0 ? 0.08f : 0.58f) + 0.3f * Fold(p.x * 0.33f + p.z * 0.14f),
                0.04f + 0.57f * t + 0.12f * Fold(p.z * 0.75f - p.x * 0.18f + p.y * 0.35f));
        }

        static bool Buried(Vector3 p, Clump[] all, int self)
        {
            for (int i = 0; i < all.Length; i++)
            {
                if (i == self) continue;
                Vector3 d = p - all[i].C; float a = d.x / all[i].R, b = d.y / all[i].H, c = d.z / all[i].R;
                if (a * a + b * b + c * c < 0.86f) return true;
            }
            return false;
        }

        /// <summary>One soft leaf mass. Its normals lean outward from the middle of the whole crown, so light rolls over the crown as one body;
        /// small leaves break the outline only where the mass is on the outside.</summary>
        static void Mass(Part39 m, Clump[] all, int k, Vector3 crown, int cool, int seed, int level, int leaves)
        {
            var c = all[k];
            G39.Ico(level, out var iv, out var it);
            int first = m.P.Count;
            for (int i = 0; i < iv.Length; i++)
            {
                Vector3 d = iv[i];
                float lump = 1f + 0.085f * G39.Noise(d * 2.6f + G39.V(seed * 1.7f, seed * 0.9f, seed * 2.1f)) + 0.04f * G39.Noise(d * 5.5f + G39.V(seed, 0, -seed));
                float h = d.y < 0f ? c.H * 0.72f : c.H;
                Vector3 p = c.C + G39.V(d.x * c.R * lump, d.y * h * lump, d.z * c.R * lump);
                Vector3 n = Soft(p, d, c, crown);
                m.Vert(p, n, Shade(p, n, crown.y, cool));
            }
            for (int t = 0; t < it.Length; t += 3) m.Tri(first + it[t], first + it[t + 1], first + it[t + 2]);
            for (int i = 0; i < leaves; i++)
            {
                float y = 0.95f - 1.75f * (i + 0.5f) / leaves, rad = Mathf.Sqrt(1f - y * y), a = i * 2.39996f + seed;
                Vector3 d = G39.V(Mathf.Cos(a) * rad, y, Mathf.Sin(a) * rad);
                float h = d.y < 0f ? c.H * 0.72f : c.H;
                Vector3 at = c.C + G39.V(d.x * c.R, d.y * h, d.z * c.R) * 1.01f;
                if (Buried(at, all, k)) continue;
                Vector3 n = Soft(at, d, c, crown);
                Vector3 side = Vector3.Cross(d, Vector3.up).normalized; if (side.sqrMagnitude < 0.1f) side = Vector3.right;
                Vector3 up = Vector3.Cross(side, d).normalized;
                float spin = (G39.H(i, seed, 7) * 2f - 1f) * 3.14f;
                Vector3 along = ((side * Mathf.Cos(spin) + up * Mathf.Sin(spin)) + d * 0.42f).normalized;
                Vector3 across = Vector3.Cross(d, along).normalized;
                Leaf(m, at, along, across, n, 0.24f + 0.12f * G39.H(i, seed, 11), Shade(at, n, crown.y, cool));
            }
        }

        static Vector3 Soft(Vector3 p, Vector3 d, Clump c, Vector3 crown)
        {
            Vector3 own = G39.V(d.x / c.R, d.y / c.H, d.z / c.R).normalized, all = (p - crown).normalized;
            return (own * 0.5f + all * 0.5f + Vector3.up * 0.12f).normalized;
        }

        /// <summary>A small rounded leaf, seen from both sides, shaded like the mass it grows from.</summary>
        static void Leaf(Part39 m, Vector3 at, Vector3 along, Vector3 across, Vector3 n, float len, Vector2 uv)
        {
            Vector3 w = across * len * 0.27f;
            int a = m.Vert(at - along * len * 0.2f, n, uv), b = m.Vert(at + along * len * 0.2f + w, n, uv), c = m.Vert(at + along * len * 0.62f + w * 0.8f, n, uv),
                d = m.Vert(at + along * len * 0.95f, n, uv), e = m.Vert(at + along * len * 0.62f - w * 0.8f, n, uv), f = m.Vert(at + along * len * 0.2f - w, n, uv);
            m.T.AddRange(new[] { a, b, c, a, c, d, a, d, e, a, e, f, a, c, b, a, d, c, a, e, d, a, f, e });
        }

        /// <summary>A distant tree: the same soft shading on a few plain masses.</summary>
        public static void Far(Part39 m, Clump[] all, int cool)
        {
            Vector3 crown = Crown(all);
            for (int k = 0; k < all.Length; k++) Mass(m, all, k, crown, cool, 7 + k, 1, 8);
        }

        /// <summary>Christmas: a rounded pad of snow lying on the top of each clump (the season's snow material).</summary>
        public static Part39 Snow(int kind, string material)
        {
            var m = new Part39(material);
            int k = 0;
            for (int i = 0; i < Kinds[kind].Length; i++, k++)
            {
                var c = Kinds[kind][i];
                if (!Buried(c.C + Vector3.up * c.H * 0.95f, Kinds[kind], i)) Cap(m, c.C, c.R * 1.04f, c.H, kind * 31 + k);
            }
            return m;
        }

        public static void Cap(Part39 m, Vector3 c, float rx, float h, int seed, float rz = -1f)
        {
            if (rz < 0f) rz = rx;
            const int N = 14, Rings = 4;
            int first = m.P.Count;
            for (int k = 0; k <= Rings; k++)
            {
                float u = k / (float)Rings;   // 0 the rim, 1 the top
                for (int j = 0; j < N; j++)
                {
                    float a = j / (float)N * Mathf.PI * 2f;
                    float wob = G39.Noise(G39.V(Mathf.Cos(a) * 2f + seed, seed * 0.7f, Mathf.Sin(a) * 2f));
                    float lat = Mathf.Lerp((46f + 26f * wob) * Mathf.Deg2Rad, Mathf.PI * 0.5f, u);
                    Vector3 d = G39.V(Mathf.Cos(lat) * Mathf.Cos(a), Mathf.Sin(lat), Mathf.Cos(lat) * Mathf.Sin(a));
                    float puff = k == 0 ? 1.03f : 1.09f + 0.03f * wob;
                    Vector3 p = c + G39.V(d.x * rx * puff, d.y * h * puff, d.z * rz * puff);
                    m.Vert(p, G39.V(d.x / rx, d.y / h, d.z / rz).normalized);
                }
            }
            for (int k = 0; k < Rings; k++)
                for (int j = 0; j < N; j++)
                {
                    int a = first + k * N + j, b = first + k * N + (j + 1) % N;
                    if (k + 1 < Rings) m.Quad(a, b, b + N, a + N); else m.Tri(a, b, a + N);
                }
        }
    }
}
