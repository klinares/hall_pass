using System.Collections.Generic;
using UnityEngine;

namespace WorldTour.World.Characters12
{
    /// <summary>One ring of a sweep: centre, side and up axes, the two radii, the superellipse exponent (1 round, below 1 boxier), what it is made of, and where it sits along the path (0..1).</summary>
    public struct Ring
    {
        public Vector3 C, S, U;
        public float Rs, Ru, E, T;
        public Mat12 M;
        /// <summary>Phase 12.1: the ring faces inward (the inside of a skirt or a hem turned up inside), so an open garment has two sides.</summary>
        public bool In;
    }

    /// <summary>
    /// Phase 12.0: the one shape every new-look character is made of. A sweep is a list of rings; consecutive rings are joined into a smooth tube whose normals come from the
    /// ring grid (so there is never a seam or a facet), rings of radius 0 close it like a rounded cap. Radii can be changed per ring and per angle (hair, hoods), and the
    /// material per ring (sleeves, hems) or per vertex (soles, inner ears). Cloth coordinates are model units around and along, for the detail map and the patterns.
    /// </summary>
    public static class Kit12
    {
        public delegate float RadiusFn(int ring, float a, float cos, float sin);
        public delegate void PaintFn(int ring, float a, Vector3 p, ref Mat12 m);

        static float Pow(float c, float e) { return e == 1f ? c : Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), e); }

        /// <summary>Emits the sweep. Returns the index of its first vertex. Each ring is <paramref name="around"/> + 1 vertices (the last repeats the first, for the cloth coordinates).</summary>
        public static int Sweep(Build12 b, List<Ring> rings, int around, RadiusFn rad = null, PaintFn paint = null)
        {
            int start = b.Count, cols = around + 1, nr = rings.Count;
            float v = 0f;
            for (int r = 0; r < nr; r++)
            {
                Ring g = rings[r];
                if (r > 0) { float dc = (g.C - rings[r - 1].C).magnitude, dr = ((g.Rs + g.Ru) - (rings[r - 1].Rs + rings[r - 1].Ru)) * 0.5f; v += Mathf.Sqrt(dc * dc + dr * dr); }
                float perim = 2f * Mathf.PI * Mathf.Sqrt((g.Rs * g.Rs + g.Ru * g.Ru) * 0.5f);
                for (int j = 0; j <= around; j++)
                {
                    float a = j / (float)around, th = a * 2f * Mathf.PI;
                    float c = Mathf.Cos(th), s = Mathf.Sin(th);
                    float k = rad != null ? rad(r, a, c, s) : 1f;
                    Vector3 p = g.C + g.S * (g.Rs * Pow(c, g.E) * k) + g.U * (g.Ru * Pow(s, g.E) * k);
                    Mat12 m = g.M;
                    if (paint != null) paint(r, a, p, ref m);
                    b.Add(p, Vector3.up, m, new Vector2((a - 0.25f) * perim, v));   // u is 0 down the front (no shear there on flared shapes)
                }
            }
            // normals from the grid (angle wraps, so the repeated column gets the same normal as the first)
            for (int r = 0; r < nr; r++)
            {
                int rp = Mathf.Min(r + 1, nr - 1), rm = Mathf.Max(r - 1, 0);
                Ring g = rings[r];
                for (int j = 0; j <= around; j++)
                {
                    int jj = j == around ? 0 : j;
                    int jp = (jj + 1) % around, jm = (jj - 1 + around) % around;
                    Vector3 p = b.P[start + r * cols + jj];
                    Vector3 dA = b.P[start + r * cols + jp] - b.P[start + r * cols + jm];
                    Vector3 dT = b.P[start + rp * cols + jj] - b.P[start + rm * cols + jj];
                    Vector3 n = Vector3.Cross(dT, dA);
                    Vector3 o = p - g.C;
                    if (o.sqrMagnitude < 1e-10f || n.sqrMagnitude < 1e-14f)
                    {
                        // a cap's pole: outward along the path
                        Vector3 inner = r == 0 ? rings[Mathf.Min(1, nr - 1)].C : rings[nr - 2 >= 0 ? nr - 2 : 0].C;
                        if (r != 0 && r != nr - 1) inner = rings[rm].C;
                        Vector3 d = g.C - inner;
                        if (d.sqrMagnitude < 1e-12f) d = r == 0 ? -(rings[Mathf.Min(r + 2, nr - 1)].C - g.C) : g.C - rings[Mathf.Max(r - 2, 0)].C;
                        if (n.sqrMagnitude < 1e-14f) n = d;
                        else if (Vector3.Dot(n, d) < 0f) n = -n;
                    }
                    else if (Vector3.Dot(n, o) < 0f) n = -n;
                    if (g.In) n = -n;
                    b.N[start + r * cols + j] = n.sqrMagnitude > 1e-20f ? n.normalized : Vector3.up;
                }
            }
            for (int r = 0; r + 1 < nr; r++)
                for (int j = 0; j < around; j++)
                {
                    int v00 = start + r * cols + j, v01 = v00 + 1, v10 = v00 + cols, v11 = v10 + 1;
                    Vector3 o = b.N[v00] + b.N[v11];
                    b.TriFacing(v00, v10, v11, o);
                    b.TriFacing(v00, v11, v01, o);
                }
            return start;
        }

        /// <summary>
        /// A free grid of <paramref name="rows"/> x (<paramref name="cols"/> + 1) points (the last column repeats the first) with smooth normals from finite differences, the
        /// columns wrapping. Normals face away from <paramref name="center"/>. Used where the rows do not lie in planes (a hair shell whose edge follows the hairline).
        /// </summary>
        public static int Grid(Build12 b, int rows, int cols, Vector3[] p, Mat12[] m, Vector2[] uv, Vector3 center)
        {
            int start = b.Count, w = cols + 1;
            for (int r = 0; r < rows; r++)
                for (int j = 0; j <= cols; j++) b.Add(p[r * w + j], Vector3.up, m[r * w + j], uv[r * w + j]);
            for (int r = 0; r < rows; r++)
            {
                int rp = Mathf.Min(r + 1, rows - 1), rm = Mathf.Max(r - 1, 0);
                for (int j = 0; j <= cols; j++)
                {
                    int jj = j == cols ? 0 : j, jp = (jj + 1) % cols, jm = (jj - 1 + cols) % cols;
                    Vector3 dA = p[r * w + jp] - p[r * w + jm], dT = p[rp * w + jj] - p[rm * w + jj];
                    Vector3 n = Vector3.Cross(dT, dA);
                    Vector3 o = p[r * w + jj] - center;
                    if (n.sqrMagnitude < 1e-14f) n = o;
                    if (Vector3.Dot(n, o) < 0f) n = -n;
                    b.N[start + r * w + j] = n.sqrMagnitude > 1e-20f ? n.normalized : Vector3.up;
                }
            }
            for (int r = 0; r + 1 < rows; r++)
                for (int j = 0; j < cols; j++)
                {
                    int v00 = start + r * w + j, v01 = v00 + 1, v10 = v00 + w, v11 = v10 + 1;
                    Vector3 o = b.N[v00] + b.N[v11];
                    b.TriFacing(v00, v10, v11, o);
                    b.TriFacing(v00, v11, v01, o);
                }
            return start;
        }

        // ---------------------------------------------------------------- ring makers

        public delegate Vector2 Prof(float t);

        static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            float t2 = t * t, t3 = t2 * t;
            return 0.5f * ((2f * p1) + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
        }

        /// <summary>A point on the smooth curve through <paramref name="pts"/> at <paramref name="t"/> (0..1, by segment).</summary>
        public static Vector3 Curve(Vector3[] pts, float t)
        {
            int n = pts.Length;
            if (n == 1) return pts[0];
            if (n == 2) return Vector3.Lerp(pts[0], pts[1], t);
            float f = Mathf.Clamp01(t) * (n - 1);
            int i = Mathf.Min((int)f, n - 2);
            float u = f - i;
            Vector3 p0 = i > 0 ? pts[i - 1] : pts[0] * 2f - pts[1];
            Vector3 p3 = i + 2 < n ? pts[i + 2] : pts[n - 1] * 2f - pts[n - 2];
            return CatmullRom(p0, pts[i], pts[i + 1], p3, u);
        }

        static readonly List<float> s_Ts = new List<float>(64);

        /// <summary>
        /// Rings along a smooth path through <paramref name="pts"/>: <paramref name="n"/> rings evenly in t, plus a pair of coincident rings at each split t (a crisp edge where the
        /// material or radius steps: a sleeve end, a hem), plus rounded caps (quarter circles of the end radius) when asked. <paramref name="sideHint"/> is the first ring's side axis.
        /// </summary>
        public static void Path(List<Ring> rings, Vector3[] pts, int n, Vector3 sideHint, Prof prof, Mat12 m, bool capStart, bool capEnd, float e = 1f, float[] splits = null, int capRings = 5)
        {
            s_Ts.Clear();
            for (int i = 0; i < n; i++) s_Ts.Add(i / (float)(n - 1));
            if (splits != null) foreach (float s in splits) { s_Ts.Add(s - 0.0005f); s_Ts.Add(s + 0.0005f); }
            s_Ts.Sort();
            int first = rings.Count;
            Vector3 side = sideHint;
            Vector3 prevDir = Vector3.zero;
            for (int i = 0; i < s_Ts.Count; i++)
            {
                float t = Mathf.Clamp01(s_Ts[i]);
                Vector3 c = Curve(pts, t);
                Vector3 dir = (Curve(pts, Mathf.Min(1f, t + 0.01f)) - Curve(pts, Mathf.Max(0f, t - 0.01f))).normalized;
                side = (side - dir * Vector3.Dot(side, dir));
                if (side.sqrMagnitude < 1e-8f) side = Vector3.Cross(dir, Vector3.forward);
                side.Normalize();
                Vector3 up = Vector3.Cross(side, dir);
                Vector2 r = prof(t);
                rings.Add(new Ring { C = c, S = side, U = up, Rs = r.x, Ru = r.y, E = e, T = t, M = m });
                prevDir = dir;
            }
            if (capStart) Cap(rings, first, true, capRings);
            if (capEnd) Cap(rings, rings.Count - 1, false, capRings);
        }

        /// <summary>Adds a rounded cap before (start) or after (end) ring <paramref name="at"/>.</summary>
        public static void Cap(List<Ring> rings, int at, bool start, int k)
        {
            Ring g = rings[at];
            Ring nb = rings[start ? at + 1 : at - 1];
            Vector3 dir = (g.C - nb.C).normalized;   // outward
            float depth = Mathf.Min(g.Rs, g.Ru);
            for (int i = 1; i <= k; i++)
            {
                float phi = i / (float)k * Mathf.PI * 0.5f;
                Ring c = g;
                c.C = g.C + dir * depth * Mathf.Sin(phi);
                c.Rs = g.Rs * Mathf.Cos(phi); c.Ru = g.Ru * Mathf.Cos(phi);
                if (i == k) { c.Rs = 0f; c.Ru = 0f; }
                if (start) rings.Insert(at, c); else rings.Add(c);
            }
        }

        /// <summary>An ellipsoid as rings along <paramref name="axis"/> (its radius along that axis <paramref name="ra"/>), side radius <paramref name="rs"/> along <paramref name="side"/>, up radius <paramref name="ru"/>.</summary>
        public static void Ellipsoid(List<Ring> rings, Vector3 c, Vector3 axis, Vector3 side, float ra, float rs, float ru, Mat12 m, int n, float e = 1f)
        {
            axis.Normalize();
            side = (side - axis * Vector3.Dot(side, axis)).normalized;
            Vector3 up = Vector3.Cross(side, axis);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)(n - 1);
                float phi = Mathf.Lerp(-Mathf.PI * 0.5f, Mathf.PI * 0.5f, t);
                float k = Mathf.Cos(phi);
                if (i == 0 || i == n - 1) k = 0f;
                rings.Add(new Ring { C = c + axis * (ra * Mathf.Sin(phi)), S = side, U = up, Rs = rs * k, Ru = ru * k, E = e, T = t, M = m });
            }
        }

        /// <summary>A ring (torus) round <paramref name="axis"/> through <paramref name="c"/>: radii of the loop, thickness of the tube.</summary>
        public static int Torus(Build12 b, List<Ring> tmp, Vector3 c, Vector3 axis, Vector3 side, float rx, float rz, float tube, float tubeUp, Mat12 m, int segs = 32, int around = 10)
        {
            tmp.Clear();
            axis.Normalize();
            side = (side - axis * Vector3.Dot(side, axis)).normalized;
            Vector3 fwd = Vector3.Cross(side, axis);
            for (int i = 0; i <= segs; i++)
            {
                float th = i / (float)segs * 2f * Mathf.PI;
                Vector3 radial = side * Mathf.Cos(th) + fwd * Mathf.Sin(th);
                Vector3 p = c + side * (rx * Mathf.Cos(th)) + fwd * (rz * Mathf.Sin(th));
                tmp.Add(new Ring { C = p, S = radial, U = axis, Rs = tube, Ru = tubeUp, E = 1f, T = i / (float)segs, M = m });
            }
            return Sweep(b, tmp, around);
        }

        /// <summary>A smooth keyframed curve: values <paramref name="v"/> at times <paramref name="t"/> (sorted), eased between keys.</summary>
        public static float Key(float[] t, float[] v, float x)
        {
            if (x <= t[0]) return v[0];
            for (int i = 1; i < t.Length; i++)
                if (x <= t[i])
                {
                    float u = (x - t[i - 1]) / Mathf.Max(1e-5f, t[i] - t[i - 1]);
                    u = u * u * (3f - 2f * u);
                    return Mathf.Lerp(v[i - 1], v[i], u);
                }
            return v[v.Length - 1];
        }

        public static float Smooth(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3f - 2f * t); }
    }
}
