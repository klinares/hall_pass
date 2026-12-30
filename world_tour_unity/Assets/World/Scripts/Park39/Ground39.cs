using System.Collections.Generic;
using UnityEngine;

namespace WorldTour.World.Park39
{
    /// <summary>The ground: stone inlays that divide the bare cobbled square and mark where she arrives, and clumps of grass and daisies on the open lawns.</summary>
    public static class Ground39
    {
        public const float Lift = 0.012f;

        static void Ring(Part39 m, Vector3 c, float r0, float r1, int n)
        {
            int first = m.P.Count;
            for (int j = 0; j < n; j++)
            {
                Vector3 d = G39.Yaw(Vector3.right, j * 360f / n);
                m.Vert(c + d * r0, Vector3.up); m.Vert(c + d * r1, Vector3.up);
            }
            for (int j = 0; j < n; j++)
            {
                int a = first + 2 * j, b = first + 2 * ((j + 1) % n);
                m.Tri(a, a + 1, b + 1); m.Tri(a, b + 1, b);
            }
        }



        // ---------- lawns ----------

        /// <summary>Whether a spot is open grass: not on a path, sand or earth (any other flat of the park's ground), not by their edging, not in water.</summary>
        static bool OpenLawn(Vector3 p, List<Part39> ground)
        {
            if (Plants39.InWater(p.x, p.z)) return false;
            foreach (var g in ground)
            {
                if (g.Material == "t12_grass" || g.Material == "t12_grass_stripe") continue;
                if (g.Material == "t12_curb") { foreach (var v in g.P) if ((v.x - p.x) * (v.x - p.x) + (v.z - p.z) * (v.z - p.z) < 0.5f) return false; continue; }
                for (int i = 0; i + 2 < g.T.Count; i += 3)
                {
                    Vector3 a = g.P[g.T[i]], b = g.P[g.T[i + 1]], c = g.P[g.T[i + 2]];
                    float d1 = (p.x - b.x) * (a.z - b.z) - (a.x - b.x) * (p.z - b.z), d2 = (p.x - c.x) * (b.z - c.z) - (b.x - c.x) * (p.z - c.z), d3 = (p.x - a.x) * (c.z - a.z) - (c.x - a.x) * (p.z - a.z);
                    bool neg = d1 < 0 || d2 < 0 || d3 < 0, pos = d1 > 0 || d2 > 0 || d3 > 0;
                    if (!(neg && pos) && Mathf.Abs(d1) + Mathf.Abs(d2) + Mathf.Abs(d3) > 1e-4f) return false;
                }
            }
            return true;
        }

        /// <summary>Spots for drifts on the lawns: a coarse grid, jittered, two in five kept, so calm grass stays between.</summary>
        /// <summary>Road kerbs as separate stones with a raised, rounded top (the two long edges of the street); the crossings stay flush.</summary>
        public static void Kerbs(Part39 m)
        {
            foreach (float z in new[] { 8.84f, 16.16f })
                for (float x = -46f; x < 46f; x += 1.1f)
                {
                    bool gap = false;
                    foreach (float c in new[] { -26f, 2f, 30f }) if (x + 1.06f > c - 2.2f && x < c + 2.2f) gap = true;
                    if (!gap) G39.Box(m, G39.V(x + 0.53f, 0.09f, z), G39.V(1.05f, 0.18f, 0.36f), 0f, 0.07f);
                }
        }

        /// <summary>A brick border round the arrival square: along the park fence and along the kerb.</summary>
        public static void Border(Part39 m)
        {
            Flat(m, -5.78f, -26f, -5.38f, 8.6f); Flat(m, -5.38f, 8.2f, -0.4f, 8.6f);
        }
        static void Flat(Part39 m, float x0, float z0, float x1, float z1)
        {
            int a = m.Vert(G39.V(x0, 0.008f, z0), Vector3.up), b = m.Vert(G39.V(x1, 0.008f, z0), Vector3.up),
                c = m.Vert(G39.V(x1, 0.008f, z1), Vector3.up), d = m.Vert(G39.V(x0, 0.008f, z1), Vector3.up);
            m.Quad(a, b, c, d);
        }

        public static List<Vector3> Drifts(List<Part39> ground, int salt, float share)
        {
            var list = new List<Vector3>();
            for (float x = -46.5f; x <= -7f; x += 2.7f)
                for (float z = -22.5f; z <= 5f; z += 2.7f)
                {
                    if (G39.H(x, z, salt) > share) continue;
                    Vector3 p = G39.V(x + (G39.H(x, z, salt + 1) - 0.5f) * 1.8f, 0.02f, z + (G39.H(x, z, salt + 2) - 0.5f) * 1.8f);
                    if (OpenLawn(p, ground)) list.Add(p);
                }
            return list;
        }

        public static void Clumps(Part39 m, List<Part39> ground)
        {
            foreach (var at in Drifts(ground, 41, 0.55f))
                for (int k = 0; k < 4; k++)
                {
                    Vector3 foot = at + G39.V((G39.H(at.x, at.z, 50 + k) - 0.5f) * 0.9f, 0, (G39.H(at.x, at.z, 60 + k) - 0.5f) * 0.9f);
                    float big = 0.09f + 0.1f * G39.H(foot.x, foot.z, 44);
                    for (int i = 0; i < 4; i++)
                    {
                        float a = i * 90f + G39.H(foot.x, foot.z, 45) * 90f;
                        Vector3 root = foot + G39.Yaw(G39.V(0.05f, 0, 0), a), wide = G39.Yaw(Vector3.forward, a) * 0.035f;
                        Vector3 tip = root + G39.Yaw(G39.V(big * 0.7f, big, 0), a);
                        int x = m.Vert(root - wide, Vector3.up), y = m.Vert(root + wide, Vector3.up), z = m.Vert(tip, Vector3.up);
                        m.T.AddRange(new[] { x, z, y, x, y, z });
                    }
                }
        }

        public static void Daisies(Part39 m, List<Part39> ground)
        {
            foreach (var at in Drifts(ground, 71, 0.3f))
                for (int k = 0; k < 7; k++)
                {
                    Vector3 c = at + G39.V((G39.H(at.x, at.z, 80 + k) - 0.5f) * 1.3f, 0.02f + 0.03f * G39.H(k, at.x, 3), (G39.H(at.x, at.z, 90 + k) - 0.5f) * 1.3f);
                    float r = 0.05f + 0.025f * G39.H(c.x, c.z, 72);
                    int mid = m.Vert(c + Vector3.up * 0.01f, Vector3.up), first = m.P.Count;
                    for (int j = 0; j < 10; j++) m.Vert(c + G39.Yaw(Vector3.right, j * 36f) * (j % 2 == 0 ? r : r * 0.45f), Vector3.up);
                    for (int j = 0; j < 10; j++) m.Tri(mid, first + j, first + (j + 1) % 10);
                }
        }
    }
}
