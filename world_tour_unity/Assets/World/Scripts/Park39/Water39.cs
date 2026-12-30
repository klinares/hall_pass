using System.Collections.Generic;
using UnityEngine;

namespace WorldTour.World.Park39
{
    /// <summary>The pond and fountain: rippled surfaces, falling threads with foam where they land, cattails and flat-topped stones.</summary>
    public static class Water39
    {
        public static Part39 Surface(Part39 old)
        {
            var m = new Part39(old.Material);
            foreach (var c in G39.Components(old))
            {
                Vector3 mid = c.Center; float rx = c.Size.x * 0.5f, rz = c.Size.z * 0.5f;
                if (c.Size.y > 0.05f || rx < 0.5f) { Plants39.Keep(m, old, c); continue; }
                const int N = 36, K = 7;
                float wave = mid.y > 0.3f ? 9f : 4.5f;   // rings are closer in the fountain's bowls
                int centre = m.Vert(mid, Vector3.up), first = m.P.Count;
                for (int k = 1; k <= K; k++)
                    for (int j = 0; j < N; j++)
                    {
                        float a = j / (float)N * Mathf.PI * 2f, u = k / (float)K, ca = Mathf.Cos(a), sa = Mathf.Sin(a);
                        Vector3 p = mid + G39.V(ca * rx * u, 0, sa * rz * u);
                        float d = new Vector2(ca * rx * u, sa * rz * u).magnitude;
                        float slope = k == K ? 0f : 0.13f * Mathf.Cos(d * wave + G39.Noise(p) * 1.6f);
                        Vector3 n = G39.V(ca * slope + 0.05f * G39.Noise(p * 1.9f), 1f, sa * slope + 0.05f * G39.Noise(p * 2.7f + Vector3.one)).normalized;
                        m.Vert(p, n);
                    }
                for (int j = 0; j < N; j++) m.Tri(centre, first + j, first + (j + 1) % N);
                for (int k = 0; k + 1 < K; k++)
                    for (int j = 0; j < N; j++) m.Quad(first + k * N + j, first + k * N + (j + 1) % N, first + (k + 1) * N + (j + 1) % N, first + (k + 1) * N + j);
            }
            return m;
        }

        /// <summary>The fountain's falling water, on the builder's own curve (from the upper lip at 1.28 m out and 1.7 up, down into the basin at 0.5).</summary>
        public static Part39 Falls(Part39 old)
        {
            if (old.P.Count == 0) return null;
            Vector3 lo = old.P[0], hi = old.P[0]; foreach (var p in old.P) { lo = Vector3.Min(lo, p); hi = Vector3.Max(hi, p); }
            if (hi.x - lo.x > 5f || hi.z - lo.z > 5f) return null;   // not the one fountain
            Vector3 c = G39.V((lo.x + hi.x) * 0.5f, 0f, (lo.z + hi.z) * 0.5f);
            var m = new Part39(old.Material);
            for (int i = 0; i < 24; i++) Thread(m, c, i * 15f, 1.27f, 0.34f, 1.69f, 1.19f, i % 2 == 0 ? 0.016f : 0.01f, i % 2 == 0 ? 1f : 0.93f);
            for (int i = 0; i < 10; i++) Thread(m, c, i * 36f + 11f, 0.6f, 0.26f, 2.4f, 0.74f, 0.012f, 1f);
            // foam where it lands, and a bubbling crown at the top
            G39.Ico(0, out var iv, out var it);
            void Blob(Vector3 at, float r, float h)
            {
                int first = m.P.Count;
                foreach (var d in iv) m.Vert(at + G39.V(d.x * r, d.y * h, d.z * r), (d + Vector3.up * 0.8f).normalized);
                for (int t = 0; t < it.Length; t += 3) m.Tri(first + it[t], first + it[t + 1], first + it[t + 2]);
            }
            for (int i = 0; i < 44; i++)
            {
                float a = i * 8.18f, j = G39.H(i, 3, 1);
                Blob(c + G39.Yaw(G39.V(1.52f + 0.2f * j, 0.505f, 0), a), 0.075f + 0.07f * G39.H(i, 4, 2), 0.025f + 0.025f * j);
            }
            for (int i = 0; i < 18; i++) Blob(c + G39.Yaw(G39.V(0.82f + 0.12f * G39.H(i, 5, 1), 1.665f, 0), i * 20f), 0.07f, 0.03f);
            Blob(c + G39.V(0, 3.14f, 0), 0.13f, 0.17f);
            return m;
        }

        static void Thread(Part39 m, Vector3 c, float deg, float r0, float reach, float y0, float drop, float half, float far)
        {
            Vector3 o = G39.Yaw(Vector3.forward, deg), side = G39.Yaw(Vector3.right, deg);
            int first = m.P.Count;
            const int K = 6;
            for (int k = 0; k <= K; k++)
            {
                float u = k / (float)K;
                Vector3 p = c + o * (r0 + reach * far * u) + Vector3.up * (y0 - drop * u * u);
                Vector3 n = (o * (0.6f + 2f * u) + Vector3.up).normalized;
                float w = half * (1f + 0.5f * u) * (k == K ? 0.6f : 1f);
                m.Vert(p - side * w, n); m.Vert(p + side * w, n);
            }
            for (int k = 0; k < K; k++)
            {
                int i = first + 2 * k;
                m.T.AddRange(new[] { i, i + 1, i + 2, i + 1, i + 3, i + 2, i, i + 2, i + 1, i + 1, i + 2, i + 3 });
            }
        }

        public static Part39 Cattails(Part39 old)
        {
            var m = new Part39(old.Material);
            foreach (var c in G39.Components(old))
            {
                if (c.Size.y > 0.35f || c.Size.x > 0.15f) { Plants39.Keep(m, old, c); continue; }
                G39.Lathe(m, G39.V(c.Center.x, c.Min.y, c.Center.z), new[] { 0.008f, 0f, 0.042f, 0.035f, 0.042f, 0.19f, 0.008f, 0.23f, 0.006f, 0.33f }, 8);
            }
            return m;
        }

        public static Part39 Stones(Part39 old)
        {
            var m = new Part39(old.Material);
            G39.Ico(1, out var iv, out var it);
            foreach (var c in G39.Components(old))
            {
                Vector3 mid = c.Center, s = c.Size;
                if (s.x > 1.4f || s.z > 1.4f) { Plants39.Keep(m, old, c); continue; }
                float seed = G39.H(mid.x, mid.z, 31) * 30f, top = 0.42f + 0.3f * G39.H(mid.x, mid.z, 32), big = 0.9f + 0.4f * G39.H(mid.x, mid.z, 33);
                var p = new Vector3[iv.Length];
                for (int i = 0; i < iv.Length; i++)
                {
                    Vector3 d = iv[i];
                    float lump = big * (1f + 0.3f * G39.Noise(d * 1.8f + G39.V(seed, seed * 0.6f, seed * 1.4f)));
                    p[i] = mid + G39.V(d.x * s.x * 0.52f * lump, Mathf.Clamp(d.y * lump, -1f, top) * s.y * 0.66f, d.z * s.z * 0.52f * lump);
                }
                for (int t = 0; t < it.Length; t += 3) m.Flat(p[it[t]], p[it[t + 1]], p[it[t + 2]], mid);
            }
            return m;
        }
    }
}
