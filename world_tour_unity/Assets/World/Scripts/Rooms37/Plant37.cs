using System.Collections.Generic;
using UnityEngine;

namespace WorldTour.World
{
    /// <summary>ROOMS37: the shape of a potted plant in real leaves (the builders turn each leaf into a two-sided strip). Three kinds: a broad-leaved one for tall
    /// plants, upright blades and arching fronds for small ones. No Unity objects, so tests can run it.</summary>
    public static class Plant37
    {
        public struct Leaf { public Vector3[,] Grid; public bool Light; }   // Grid[3 across, 4 along]
        public struct Stem { public Vector3 A, B; }

        /// <summary>A plant on the floor near the open front stands between the lens and her: it is made low.</summary>
        public static void Front(Vector3 at, ref float size, ref bool tall)
        {
            if (at.z > -3.5f) return;
            tall = false;
            size = Mathf.Min(size, at.y > 0.5f ? 0.7f : 1.0f);
        }

        /// <param name="soil">the top of the pot</param>
        public static List<Leaf> Layout(Vector3 soil, float size, int seed, bool tall, List<Stem> stems)
        {
            var rnd = new System.Random(seed * 31 + 37);
            System.Func<float, float, float> R = (a, b) => a + (float)rnd.NextDouble() * (b - a);
            var made = new List<Leaf>();
            if (tall)
            {
                // three stems with broad leaves set round them
                for (int s = 0; s < 3; s++)
                {
                    float a = s * 2.1f + R(0f, 0.8f), h = (0.62f + s * 0.17f) * size;
                    Vector3 top = soil + new Vector3(Mathf.Cos(a) * 0.09f * size, h, Mathf.Sin(a) * 0.09f * size);
                    stems.Add(new Stem { A = soil, B = top });
                    for (int i = 0; i < 6; i++)
                    {
                        float t = 0.3f + 0.7f * i / 5f, b = a + i * 2.4f;
                        Vector3 from = Vector3.Lerp(soil, top, t);
                        Vector3 dir = new Vector3(Mathf.Cos(b), i == 5 ? 1.4f : R(0.25f, 0.6f), Mathf.Sin(b)).normalized;
                        made.Add(Blade(from, dir, R(0.26f, 0.34f) * size, 0.17f * size, R(0.3f, 0.55f), (i + s) % 3 == 0));
                    }
                }
            }
            else if ((seed & 1) == 0)
            {
                // upright blades
                for (int i = 0; i < 11; i++)
                {
                    float a = i * 2.4f, r = R(0.01f, 0.09f) * size;
                    Vector3 from = soil + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
                    Vector3 dir = new Vector3(Mathf.Cos(a) * 0.22f, 1f, Mathf.Sin(a) * 0.22f).normalized;
                    made.Add(Blade(from, dir, R(0.34f, 0.56f) * size, R(0.08f, 0.11f) * size, 0.06f, i % 3 == 0));
                }
            }
            else
            {
                // arching fronds
                for (int i = 0; i < 16; i++)
                {
                    float a = i * 2.4f;
                    Vector3 dir = new Vector3(Mathf.Cos(a), R(0.5f, 1.7f), Mathf.Sin(a)).normalized;
                    made.Add(Blade(soil, dir, R(0.3f, 0.46f) * size, 0.1f * size, R(0.7f, 1.0f), i % 4 == 0));
                }
            }
            return made;
        }

        /// <summary>A pointed leaf from <paramref name="from"/> along <paramref name="dir"/>, drooping by <paramref name="droop"/> (share of its length), folded along its rib.</summary>
        static Leaf Blade(Vector3 from, Vector3 dir, float len, float width, float droop, bool light)
        {
            Vector3 side = Vector3.Cross(Vector3.up, dir);
            side = side.sqrMagnitude < 1e-4f ? Vector3.right : side.normalized;
            var g = new Vector3[3, 4];
            float[] wide = { 0.18f, 1f, 0.75f, 0.06f };
            for (int j = 0; j < 4; j++)
            {
                float v = j / 3f;
                Vector3 mid = from + dir * (len * v) + Vector3.down * (droop * len * v * v);
                float w = width * 0.5f * wide[j];
                g[0, j] = mid - side * w + Vector3.up * (w * 0.35f);
                g[1, j] = mid;
                g[2, j] = mid + side * w + Vector3.up * (w * 0.35f);
            }
            return new Leaf { Grid = g, Light = light };
        }
    }
}
