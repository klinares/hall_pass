using System.Collections.Generic;
using UnityEngine;

namespace WorldTour.World
{
    /// <summary>FURN40: the few shapes the furniture is made of, as plain vertex lists (no scene objects, so the tests can read them).
    /// Lofted outlines (slabs, rugs, arched panels, scalloped discs), superellipsoid cushions and swept tubes. Front faces as Unity's lathe in Slice12Kit.</summary>
    public static class Furn40Geo
    {
        public sealed class Part
        {
            public readonly List<Vector3> P = new List<Vector3>(), N = new List<Vector3>();
            public readonly List<int> T = new List<int>();
            public int Vert(Vector3 p, Vector3 n) { P.Add(p); N.Add(n); return P.Count - 1; }
            public void Tri(int a, int b, int c) { T.Add(a); T.Add(b); T.Add(c); }
        }

        public struct Edge { public Vector2 P, N; }

        // ---- outlines in the XZ plane, the angle increasing from +x toward +z

        /// <summary>A rectangle w by d with four corner radii (+x+z, -x+z, -x-z, +x-z), pulled in by <paramref name="inset"/> on every side.</summary>
        public static Edge[] RoundRect(float w, float d, float r0, float r1, float r2, float r3, float inset, int seg)
        {
            var o = new Edge[4 * (seg + 1)];
            float[] r = { r0, r1, r2, r3 };
            float hx = w * 0.5f - inset, hz = d * 0.5f - inset, max = Mathf.Max(0.0005f, Mathf.Min(hx, hz));
            for (int c = 0; c < 4; c++)
            {
                float rr = Mathf.Clamp(r[c] - inset, 0.0005f, max);
                float sx = c == 0 || c == 3 ? 1f : -1f, sz = c < 2 ? 1f : -1f;
                var mid = new Vector2(sx * (hx - rr), sz * (hz - rr));
                for (int i = 0; i <= seg; i++)
                {
                    float a = (c * 90f + 90f * i / seg) * Mathf.Deg2Rad;
                    var n = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                    o[c * (seg + 1) + i] = new Edge { P = mid + n * rr, N = n };
                }
            }
            return o;
        }

        public static Edge[] RoundRect(float w, float d, float r, float inset, int seg) { return RoundRect(w, d, r, r, r, r, inset, seg); }

        /// <summary>A round (or oval) outline with <paramref name="lobes"/> soft scallops of depth <paramref name="amp"/>.</summary>
        public static Edge[] Round(float rx, float rz, int n, int lobes, float amp, float inset)
        {
            var p = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                float a = 2f * Mathf.PI * i / n;
                float k = lobes > 0 ? amp * (Mathf.Pow(Mathf.Abs(Mathf.Sin(a * lobes * 0.5f)), 0.6f) - 1f) : 0f;
                p[i] = new Vector2(Mathf.Cos(a) * Mathf.Max(0.001f, rx + k - inset), Mathf.Sin(a) * Mathf.Max(0.001f, rz + k - inset));
            }
            return Closed(p);
        }

        /// <summary>A star with <paramref name="points"/> soft points (the first toward +z).</summary>
        public static Edge[] Star(float outer, float inner, int points, int perPoint, float inset)
        {
            int n = points * perPoint, half = perPoint / 2;
            var p = new Vector2[n];
            float o = Mathf.Max(0.002f, outer - inset * 1.6f), q = Mathf.Max(0.001f, inner - inset);
            // straight sides from each point to the hollow beside it, then the corners rounded a little
            for (int i = 0; i < points * 2; i++)
            {
                float a0 = Mathf.PI * 0.5f + Mathf.PI * i / points, a1 = Mathf.PI * 0.5f + Mathf.PI * (i + 1) / points;
                float r0 = (i & 1) == 0 ? o : q, r1 = (i & 1) == 0 ? q : o;
                var from = new Vector2(Mathf.Cos(a0) * r0, Mathf.Sin(a0) * r0); var to = new Vector2(Mathf.Cos(a1) * r1, Mathf.Sin(a1) * r1);
                for (int j = 0; j < half; j++) p[i * half + j] = from + (to - from) * ((float)j / half);
            }
            for (int pass = 0; pass < 2; pass++)
            {
                var s = new Vector2[n];
                for (int i = 0; i < n; i++) s[i] = p[i] * 0.5f + (p[(i + n - 1) % n] + p[(i + 1) % n]) * 0.25f;
                p = s;
            }
            return Closed(p);
        }

        /// <summary>A point of the beanbag: angle a round it (0 is +x, a quarter turn is its back, +z) and v from the floor (0) to the middle of the top (1).</summary>
        public static Vector3 BeanbagPoint(float r, float h, float a, float v)
        {
            float back = Mathf.Max(0f, Mathf.Sin(a));
            float crease = 1f - 0.035f * Mathf.Pow(Mathf.Abs(Mathf.Cos(a * 3f)), 8f) * Mathf.Sin(Mathf.PI * Mathf.Clamp01(v));
            float rr, y;
            if (v < 0.55f)
            {
                float t = v / 0.55f;                                          // the full lower body
                rr = r * (0.7f + 0.3f * Mathf.Sin(t * Mathf.PI * 0.62f)) * (t < 0.05f ? 0.95f : 1f);
                y = h * 0.6f * t * t * 0.5f + h * 0.6f * t * 0.5f;
            }
            else
            {
                float t = (v - 0.55f) / 0.45f, c = Mathf.Cos(t * Mathf.PI * 0.5f);   // the top: a hollow to sit in, the back pushed up
                float rim = r * (0.7f + 0.3f * Mathf.Sin(Mathf.PI * 0.62f));
                rr = rim * Mathf.Pow(Mathf.Max(0f, c), 0.75f);
                float up = Mathf.Sin(t * Mathf.PI);                           // nothing at the middle, so the top closes to one point
                y = h * 0.6f + h * 0.13f * up + h * 0.4f * back * back * up * (1f - 0.4f * t) - h * 0.08f * t * t;
            }
            return new Vector3(Mathf.Cos(a) * rr * crease, y, Mathf.Sin(a) * rr * crease);
        }

        public static Part Beanbag(float r, float h, int nu, int nv)
        {
            var part = new Part();
            for (int j = 0; j <= nv; j++)
                for (int i = 0; i < nu; i++)
                {
                    float a = 2f * Mathf.PI * i / nu, v = (float)j / nv;
                    float va = Mathf.Clamp(v, 0.02f, 0.97f);
                    Vector3 du = BeanbagPoint(r, h, a + 0.02f, va) - BeanbagPoint(r, h, a - 0.02f, va), dv = BeanbagPoint(r, h, a, va + 0.015f) - BeanbagPoint(r, h, a, va - 0.015f);
                    Vector3 n = j == nv ? Vector3.up : Vector3.Cross(dv, du).normalized;
                    part.Vert(BeanbagPoint(r, h, a, v), n);
                }
            for (int j = 0; j < nv; j++)
                for (int i = 0; i < nu; i++)
                {
                    int a = j * nu + i, b = j * nu + (i + 1) % nu, c = a + nu, d = b + nu;
                    part.Tri(a, c, b);
                    if (j < nv - 1) part.Tri(b, c, d);
                }
            return part;
        }

        static Edge[] Closed(Vector2[] p)
        {
            int n = p.Length; var o = new Edge[n];
            for (int i = 0; i < n; i++)
            {
                Vector2 t = p[(i + 1) % n] - p[(i + n - 1) % n];
                o[i] = new Edge { P = p[i], N = new Vector2(t.y, -t.x).normalized };
            }
            return o;
        }

        // ---- lofting

        /// <summary>The side profile (inset, height) of a slab <paramref name="h"/> high with its top and bottom edges rounded by <paramref name="b"/>.</summary>
        public static Vector2[] Bevel(float h, float b)
        {
            b = Mathf.Clamp(b, 0.0005f, h * 0.49f);
            const float c = 0.293f;
            return new[] { new Vector2(b, 0), new Vector2(b * c, b * c), new Vector2(0, b), new Vector2(0, h - b), new Vector2(b * c, h - b * c), new Vector2(b, h) };
        }

        public delegate Edge[] Outline(float inset);

        /// <summary>Sweeps an outline up a profile of (inset, height) and closes both ends. The outline must be star shaped about its middle.</summary>
        public static Part Loft(Outline outline, Vector2[] prof, bool capBottom = true, bool capTop = true)
        {
            var part = new Part();
            int m = prof.Length, n = 0;
            for (int j = 0; j < m; j++)
            {
                Edge[] e = outline(prof[j].x);
                n = e.Length;
                Vector2 prev = j > 0 ? prof[j - 1] : prof[j], next = j < m - 1 ? prof[j + 1] : prof[j];
                Vector2 t = new Vector2(prev.x - next.x, next.y - prev.y);   // (outward, up)
                var q = new Vector2(t.y, -t.x).normalized;
                if (j == 0 && capBottom) q = (q + new Vector2(0, -1f)).normalized;
                if (j == m - 1 && capTop) q = new Vector2(0, 1f);
                for (int i = 0; i < n; i++) part.Vert(new Vector3(e[i].P.x, prof[j].y, e[i].P.y), new Vector3(e[i].N.x * q.x, q.y, e[i].N.y * q.x).normalized);
            }
            for (int j = 0; j < m - 1; j++)
                for (int i = 0; i < n; i++)
                {
                    int a = j * n + i, b = j * n + (i + 1) % n, c = a + n, d = b + n;
                    part.Tri(a, c, b); part.Tri(b, c, d);
                }
            for (int end = 0; end < 2; end++)
            {
                if (end == 0 ? !capBottom : !capTop) continue;
                int j = end == 0 ? 0 : m - 1;
                Vector3 nn = end == 0 ? Vector3.down : Vector3.up;
                Vector3 mid = Vector3.zero;
                for (int i = 0; i < n; i++) mid += part.P[j * n + i];
                int centre = part.Vert(mid / n, nn), first = part.P.Count;
                for (int i = 0; i < n; i++) part.Vert(part.P[j * n + i], nn);
                for (int i = 0; i < n; i++)
                {
                    int a = first + i, b = first + (i + 1) % n;
                    if (end == 0) part.Tri(centre, a, b); else part.Tri(centre, b, a);
                }
            }
            return part;
        }

        // ---- cushions

        /// <summary>A superellipsoid of the full size <paramref name="size"/>: eh, ev near 0.2 = a box with soft edges, 1 = an ellipsoid.</summary>
        public static Part Soft(Vector3 size, float eh, float ev, int nu, int nv)
        {
            var part = new Part();
            Vector3 h = size * 0.5f;
            for (int j = 0; j <= nv; j++)
            {
                float v = -Mathf.PI / 2f + Mathf.PI * j / nv, cv = Mathf.Cos(v), sv = Mathf.Sin(v);
                for (int i = 0; i < nu; i++)
                {
                    float u = 2f * Mathf.PI * (i + 0.5f) / nu, cu = Mathf.Cos(u), su = Mathf.Sin(u);
                    var p = new Vector3(h.x * Pw(cv, ev) * Pw(cu, eh), h.y * Pw(sv, ev), h.z * Pw(cv, ev) * Pw(su, eh));
                    var nn = new Vector3(Pw(cv, 2f - ev) * Pw(cu, 2f - eh) / h.x, Pw(sv, 2f - ev) / h.y, Pw(cv, 2f - ev) * Pw(su, 2f - eh) / h.z);
                    part.Vert(p, nn.sqrMagnitude > 1e-12f ? nn.normalized : (sv > 0 ? Vector3.up : Vector3.down));
                }
            }
            for (int j = 0; j < nv; j++)
                for (int i = 0; i < nu; i++)
                {
                    int a = j * nu + i, b = j * nu + (i + 1) % nu, c = a + nu, d = b + nu;
                    if (j > 0) part.Tri(a, c, b);
                    if (j < nv - 1) part.Tri(b, c, d);
                }
            return part;
        }

        static float Pw(float x, float e) { float a = Mathf.Abs(x); return a < 1e-5f ? 0f : Mathf.Sign(x) * Mathf.Pow(a, e); }

        // ---- tubes

        /// <summary>A round bar through <paramref name="pts"/>, its radius going from r0 to r1, with domed ends.</summary>
        public static Part Tube(IList<Vector3> pts, float r0, float r1, int sides)
        {
            var part = new Part();
            var path = new List<Vector3>(); var rad = new List<float>(); var tan = new List<Vector3>();
            int n = pts.Count;
            Vector3 t0 = (pts[1] - pts[0]).normalized, t1 = (pts[n - 1] - pts[n - 2]).normalized;
            path.Add(pts[0] - t0 * (r0 * 0.6f)); rad.Add(0f); tan.Add(t0);
            path.Add(pts[0] - t0 * (r0 * 0.35f)); rad.Add(r0 * 0.75f); tan.Add(t0);
            for (int i = 0; i < n; i++)
            {
                Vector3 t = ((i < n - 1 ? (pts[i + 1] - pts[i]).normalized : Vector3.zero) + (i > 0 ? (pts[i] - pts[i - 1]).normalized : Vector3.zero)).normalized;
                path.Add(pts[i]); rad.Add(Mathf.Lerp(r0, r1, i / (n - 1f))); tan.Add(t);
            }
            path.Add(pts[n - 1] + t1 * (r1 * 0.35f)); rad.Add(r1 * 0.75f); tan.Add(t1);
            path.Add(pts[n - 1] + t1 * (r1 * 0.6f)); rad.Add(0f); tan.Add(t1);
            Vector3 u = Vector3.Cross(Mathf.Abs(tan[0].y) < 0.9f ? Vector3.up : Vector3.right, tan[0]).normalized;
            int m = path.Count;
            for (int j = 0; j < m; j++)
            {
                u = (u - tan[j] * Vector3.Dot(u, tan[j])).normalized;
                Vector3 v = Vector3.Cross(u, tan[j]);
                for (int i = 0; i < sides; i++)
                {
                    float a = 2f * Mathf.PI * i / sides;
                    Vector3 nn = u * Mathf.Cos(a) + v * Mathf.Sin(a);
                    Vector3 end = j == 0 || j == 1 ? -tan[j] : (j >= m - 2 ? tan[j] : Vector3.zero);
                    float k = j == 0 || j == m - 1 ? 1f : (j == 1 || j == m - 2 ? 0.55f : 0f);
                    part.Vert(path[j] + nn * rad[j], Vector3.Lerp(nn, end, k).normalized);
                }
            }
            for (int j = 0; j < m - 1; j++)
                for (int i = 0; i < sides; i++)
                {
                    int a = j * sides + i, b = j * sides + (i + 1) % sides, c = a + sides, d = b + sides;
                    if (j > 0) part.Tri(a, c, b);
                    if (j < m - 2) part.Tri(b, c, d);
                }
            return part;
        }

        /// <summary>Points on a smooth curve through the control points (Catmull-Rom).</summary>
        public static List<Vector3> Curve(IList<Vector3> c, int perSpan)
        {
            var o = new List<Vector3>();
            for (int i = 0; i < c.Count - 1; i++)
            {
                Vector3 p0 = c[Mathf.Max(0, i - 1)], p1 = c[i], p2 = c[i + 1], p3 = c[Mathf.Min(c.Count - 1, i + 2)];
                for (int s = 0; s < perSpan; s++)
                {
                    float t = s / (float)perSpan, t2 = t * t, t3 = t2 * t;
                    o.Add(0.5f * (2f * p1 + (p2 - p0) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (3f * p1 - p0 - 3f * p2 + p3) * t3));
                }
            }
            o.Add(c[c.Count - 1]);
            return o;
        }
    }
}
