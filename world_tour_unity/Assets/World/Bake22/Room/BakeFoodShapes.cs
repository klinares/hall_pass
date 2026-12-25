using System;
using System.Collections.Generic;
using UnityEngine;

namespace WorldTour.World.Bake22
{
    /// <summary>
    /// BAKE22: the shapes of the food and the tools, built in code. Pure geometry (Vector3, Color, Mathf only: no engine objects), so it runs in tests and in a
    /// stand-alone checker. Colours are sRGB albedo in the vertex colour (WorldTour/Char12 reads it). Metres; a pastry's pivot is the middle of its bottom face,
    /// x = long side, z = away from her, y = up. Same arguments, same numbers.
    /// </summary>
    public sealed class BakeFoodData
    {
        public readonly List<Vector3> V = new List<Vector3>();
        public readonly List<Vector3> N = new List<Vector3>();
        public readonly List<Color> C = new List<Color>();
        public readonly List<Vector2> Surf = new List<Vector2>();   // x = smoothness, y = soft wrap light
        public readonly List<int> T = new List<int>();
        public int Triangles { get { return T.Count / 3; } }
        /// <summary>0..1: how much of the mesh shows its own colour whatever the light (Char12's glow). Raw dough has some, so the room's warm lamps do not turn it orange.</summary>
        public float Glow;

        public void Bounds(out Vector3 min, out Vector3 max)
        {
            min = new Vector3(1e9f, 1e9f, 1e9f); max = -min;
            foreach (var p in V) { min = Vector3.Min(min, p); max = Vector3.Max(max, p); }
            if (V.Count == 0) min = max = Vector3.zero;
        }

        /// <summary>Appends <paramref name="o"/>, scaled, turned about y by <paramref name="yaw"/> degrees (clockwise from above), tipped about x by <paramref name="tip"/>, then moved.</summary>
        public void Add(BakeFoodData o, Vector3 at, float scale = 1f, float yaw = 0f, float tip = 0f)
        {
            int s = V.Count;
            float cy = Mathf.Cos(yaw * Mathf.Deg2Rad), sy = Mathf.Sin(yaw * Mathf.Deg2Rad), cx = Mathf.Cos(tip * Mathf.Deg2Rad), sx = Mathf.Sin(tip * Mathf.Deg2Rad);
            for (int i = 0; i < o.V.Count; i++)
            {
                V.Add(at + Turn(o.V[i], cy, sy, cx, sx) * scale); N.Add(Turn(o.N[i], cy, sy, cx, sx));
                C.Add(o.C[i]); Surf.Add(o.Surf[i]);
            }
            foreach (int i in o.T) T.Add(s + i);
        }

        static Vector3 Turn(Vector3 p, float cy, float sy, float cx, float sx)
        {
            var q = new Vector3(p.x, p.y * cx - p.z * sx, p.y * sx + p.z * cx);
            return new Vector3(q.x * cy + q.z * sy, q.y, -q.x * sy + q.z * cy);
        }

        /// <summary>A grid of nu x nv points (u closes on itself when <paramref name="closed"/>), smooth normals, turned outward (by signed volume about its own middle).</summary>
        public void Grid(int nu, int nv, Func<int, int, Vector3> pos, Func<int, int, Color> col, float smooth, float wrap, bool closed = true, bool outward = true)
        {
            int s = V.Count, t0 = T.Count;
            Vector3 mid = Vector3.zero;
            for (int j = 0; j < nv; j++)
                for (int i = 0; i < nu; i++) { var p = pos(i, j); V.Add(p); N.Add(Vector3.zero); C.Add(col(i, j)); Surf.Add(new Vector2(smooth, wrap)); mid += p; }
            mid /= Mathf.Max(1, nu * nv);
            int iu = closed ? nu : nu - 1;
            for (int j = 0; j < nv - 1; j++)
                for (int i = 0; i < iu; i++)
                {
                    int a = s + j * nu + i, b = s + j * nu + (i + 1) % nu, c = a + nu, d = b + nu;
                    Tri(a, c, b); Tri(b, c, d);
                }
            float vol = 0f;
            for (int k = t0; k < T.Count; k += 3) vol += Vector3.Dot(V[T[k]] - mid, Vector3.Cross(V[T[k + 1]] - mid, V[T[k + 2]] - mid));
            if (outward ? vol < 0f : vol > 0f) for (int k = t0; k < T.Count; k += 3) { int tmp = T[k + 1]; T[k + 1] = T[k + 2]; T[k + 2] = tmp; }
            Smooth(s, t0);
        }

        void Tri(int a, int b, int c)
        {
            if ((V[a] - V[b]).sqrMagnitude < 1e-12f || (V[b] - V[c]).sqrMagnitude < 1e-12f || (V[a] - V[c]).sqrMagnitude < 1e-12f) return;   // poles: no slivers
            T.Add(a); T.Add(b); T.Add(c);
        }

        /// <summary>Area-weighted normals from triangle <paramref name="t0"/> on; vertices at the same place (seams, poles) share one.</summary>
        void Smooth(int s, int t0)
        {
            var sum = new Dictionary<long, Vector3>();
            for (int k = t0; k < T.Count; k += 3)
            {
                Vector3 n = Vector3.Cross(V[T[k + 1]] - V[T[k]], V[T[k + 2]] - V[T[k]]);
                for (int e = 0; e < 3; e++) { long key = Key(V[T[k + e]]); Vector3 o; sum.TryGetValue(key, out o); sum[key] = o + n; }
            }
            for (int i = s; i < V.Count; i++) { Vector3 n; sum.TryGetValue(Key(V[i]), out n); float m = n.magnitude; N[i] = m > 1e-20f ? n / m : Vector3.up; }
        }

        static long Key(Vector3 p)
        {
            long x = Mathf.RoundToInt(p.x * 20000f) & 0x1FFFFF, y = Mathf.RoundToInt(p.y * 20000f) & 0x1FFFFF, z = Mathf.RoundToInt(p.z * 20000f) & 0x1FFFFF;
            return x | (y << 21) | (z << 42);
        }

        /// <summary>Moves everything so the bottom sits on y = 0 and the x, z middle on 0.</summary>
        public void Seat()
        {
            Vector3 mn, mx; Bounds(out mn, out mx);
            var o = new Vector3((mn.x + mx.x) * 0.5f, mn.y, (mn.z + mx.z) * 0.5f);
            for (int i = 0; i < V.Count; i++) V[i] -= o;
        }

        /// <summary>The highest surface above (x, z); false when nothing is there.</summary>
        public bool Top(float x, float z, out float y)
        {
            y = -1e9f;
            for (int k = 0; k < T.Count; k += 3)
            {
                Vector3 a = V[T[k]], b = V[T[k + 1]], c = V[T[k + 2]];
                float d = (b.z - c.z) * (a.x - c.x) + (c.x - b.x) * (a.z - c.z);
                if (Mathf.Abs(d) < 1e-10f) continue;
                float l1 = ((b.z - c.z) * (x - c.x) + (c.x - b.x) * (z - c.z)) / d;
                float l2 = ((c.z - a.z) * (x - c.x) + (a.x - c.x) * (z - c.z)) / d;
                float l3 = 1f - l1 - l2;
                if (l1 < -0.001f || l2 < -0.001f || l3 < -0.001f) continue;
                float h = l1 * a.y + l2 * b.y + l3 * c.y;
                if (h > y) y = h;
            }
            return y > -1e8f;
        }
    }

    /// <summary>One topping of a Look: kind letter, place (-1..1) and the raw 0..63 pair (for its turn).</summary>
    public struct BakeFoodTopping { public char Kind; public float U, V; public int X, Z; }

    /// <summary>Reads BAKEB's Look format, version 1 (bench/LOOK_FORMAT.md). Anything else reads as a plain pastry.</summary>
    public sealed class BakeFoodLookData
    {
        public float Bake = -1f;                                       // -1 = not said: use the argument
        public readonly List<Vector2> Slashes = new List<Vector2>();   // x = P/63*2-1, y = yaw in degrees
        public readonly List<BakeFoodTopping> Toppings = new List<BakeFoodTopping>();
        const string Chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789-_";
        public const string Kinds = "cgksrmp";

        public static BakeFoodLookData Parse(string look)
        {
            var r = new BakeFoodLookData();
            if (string.IsNullOrEmpty(look) || !look.StartsWith("1|", StringComparison.Ordinal)) return r;
            var f = look.Split('|');
            int b;
            if (f.Length > 1 && int.TryParse(f[1], out b)) r.Bake = Mathf.Clamp(b, 0, 150) / 100f;
            if (f.Length > 2)
                for (int i = 0; i + 1 < f[2].Length && r.Slashes.Count < 5; i += 2)
                {
                    int p = Chars.IndexOf(f[2][i]), a = Chars.IndexOf(f[2][i + 1]);
                    if (p >= 0 && a >= 0) r.Slashes.Add(new Vector2(p / 63f * 2f - 1f, a / 63f * 180f - 90f));
                }
            if (f.Length > 3)
                for (int i = 0; i + 2 < f[3].Length && r.Toppings.Count < 60; i += 3)
                {
                    char k = f[3][i]; int x = Chars.IndexOf(f[3][i + 1]), z = Chars.IndexOf(f[3][i + 2]);
                    if (Kinds.IndexOf(k) >= 0 && x >= 0 && z >= 0) r.Toppings.Add(new BakeFoodTopping { Kind = k, X = x, Z = z, U = x / 63f * 2f - 1f, V = z / 63f * 2f - 1f });
                }
            return r;
        }

        public bool Has(char kind) { foreach (var t in Toppings) if (t.Kind == kind) return true; return false; }
    }

    public static class BakeFoodShapes
    {
        public static readonly string[] Recipes = { "baguette", "croissant", "strawberry_tart", "eclair", "macaron", "madeleine", "dog_biscuit" };
        public static readonly string[] Tools = { "bowl", "jug", "cup", "knife", "tin", "tray", "scoop", "rolling_pin", "piping_bag", "mitt" };
        public static readonly string[] ToppingIds = { "cream", "glaze", "choc", "strawberry", "raspberry", "mint", "sugar" };
        public const int CaseBudget = 1500, BenchBudget = 6000;

        static Color Rgb(int hex) { return new Color(((hex >> 16) & 255) / 255f, ((hex >> 8) & 255) / 255f, (hex & 255) / 255f, 1f); }
        static readonly float[] RampAt = { 0f, 0.35f, 0.7f, 1f, 1.3f, 1.6f, 2f };
        static readonly Color[] RampCol = { Rgb(0xF6E6BE), Rgb(0xF5DC9E), Rgb(0xEDBD66), Rgb(0xD8913A), Rgb(0xA85F22), Rgb(0x6E3A17), Rgb(0x45220D) };

        /// <summary>The crust colour: pale dough, golden at 1, deep brown beyond. <paramref name="toast"/> 0..1: edges and high points catch more heat.</summary>
        public static Color Crust(float bake, float toast)
        {
            float e = Mathf.Max(0f, bake) * (0.6f + 0.55f * Mathf.Clamp01(toast));
            for (int i = 1; i < RampAt.Length; i++)
                if (e <= RampAt[i]) return Color.Lerp(RampCol[i - 1], RampCol[i], (e - RampAt[i - 1]) / (RampAt[i] - RampAt[i - 1]));
            return RampCol[RampCol.Length - 1];
        }

        static float Rise(float bake) { return Mathf.Lerp(0.8f, 1f, Mathf.Clamp01(bake)); }
        static float Gloss(float bake) { return Mathf.Lerp(0.18f, 0.42f, Mathf.Clamp01(bake)); }   // egg wash shines once baked
        static float Ang(int i, int nu) { return 2f * Mathf.PI * i / nu; }

        /// <summary>The pastry without toppings. <paramref name="low"/> = the case and the street window.</summary>
        public static BakeFoodData Pastry(string id, float bake, IList<Vector2> slashes, bool low)
        {
            var d = new BakeFoodData();
            switch (id)
            {
                case "baguette": Baguette(d, bake, slashes, low); break;
                case "croissant": Croissant(d, bake, low); break;
                case "strawberry_tart": Tart(d, bake, low); break;
                case "eclair": Eclair(d, bake, low); break;
                case "macaron": Macaron(d, bake, low); break;
                case "madeleine": Madeleine(d, bake, low); break;
                case "dog_biscuit": Biscuit(d, bake, low); break;
                default: if (!BakeLaterShapes.Pastry(d, id, bake, low)) return null; break;   // BAKES31
            }
            d.Seat();
            d.Glow = RawGlow * Mathf.Clamp01(1f - bake / 0.7f);
            return d;
        }

        public const float RawGlow = 0.5f;

        // ---------------------------------------------------------------- croissant: a crescent of rolled bands with pointed tips

        static void Croissant(BakeFoodData d, float bake, bool low)
        {
            int nu = low ? 20 : 34, nv = low ? 33 : 81;
            float rise = Rise(bake);
            var toast = new float[nu, nv];
            var pts = new Vector3[nu, nv];
            float[] edge = { 0f, 0.25f, 0.49f, 0.71f, 1.3f };
            for (int j = 0; j < nv; j++)
            {
                float s = -1f + 2f * j / (nv - 1), a = Mathf.Abs(s);
                var c = new Vector3(s * 0.165f, 0f, -0.085f * s * s);
                var tan = new Vector3(0.165f, 0f, -0.17f * s).normalized;
                var side = new Vector3(-tan.z, 0f, tan.x);
                float taper = Mathf.Pow(Mathf.Max(0f, 1f - Mathf.Pow(a, 2.1f)), 0.8f);
                for (int i = 0; i < nu; i++)
                {
                    float th = Ang(i, nu), ct = Mathf.Cos(th), st = Mathf.Sin(th);
                    // the seams run over the top in a V, as on a rolled triangle
                    float q = a + 0.13f * Mathf.Max(0f, st) - 0.02f;
                    int band = 0; while (band < 3 && q > edge[band + 1]) band++;
                    float f = Mathf.Clamp01((q - edge[band]) / (Mathf.Min(1.05f, edge[band + 1]) - edge[band]));
                    if (band == 0) f = 0.5f + 0.5f * f;   // the middle piece is one roll, full in the centre
                    float bulge = Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Clamp(f * 0.94f + 0.03f, 0f, 1f)), 0.45f);
                    float lift = band == 0 ? 1.12f : 1f;
                    float m = (0.74f + 0.30f * bulge) * lift + 0.018f * Mathf.Sin(f * 21f) * bulge;
                    float rz = 0.060f * taper * m, ry = 0.052f * taper * m * rise;
                    float y = st * ry; if (y < 0f) y *= 0.35f;
                    pts[i, j] = c + side * (ct * rz) + Vector3.up * (y + 0.012f * taper);
                    toast[i, j] = Mathf.Clamp01(0.05f + 0.72f * bulge * Mathf.Clamp01(0.45f + st) + 0.45f * Mathf.Pow(a, 5f) + (st < -0.3f ? 0.35f : 0f));
                }
            }
            d.Grid(nu, nv, (i, j) => pts[i, j], (i, j) => Crust(bake, toast[i, j]), Gloss(bake), 0.35f);
        }

        // ---------------------------------------------------------------- baguette: a long loaf with cuts that open as it bakes

        static void Baguette(BakeFoodData d, float bake, IList<Vector2> slashes, bool low)
        {
            const float half = 0.36f, rzMax = 0.056f, ryMax = 0.047f;
            int nu = low ? 16 : 24, nv = low ? 45 : 123;
            float open = Mathf.Clamp01(bake), rise = Rise(bake);
            var cuts = new List<Vector2>();
            if (slashes != null && slashes.Count > 0) cuts.AddRange(slashes);
            else { cuts.Add(new Vector2(-0.48f, 56f)); cuts.Add(new Vector2(0f, 56f)); cuts.Add(new Vector2(0.48f, 56f)); }
            var toast = new float[nu, nv]; var crumb = new float[nu, nv]; var pts = new Vector3[nu, nv];
            for (int j = 0; j < nv; j++)
            {
                float s = -Mathf.Cos(Mathf.PI * j / (nv - 1));
                s = Mathf.Lerp(-1f + 2f * j / (nv - 1), s, 0.35f);   // a few more rings at the rounded ends
                float taper = Mathf.Pow(Mathf.Max(0f, 1f - Mathf.Pow(Mathf.Abs(s), 4f)), 0.55f);
                for (int i = 0; i < nu; i++)
                {
                    float th = Ang(i, nu), ct = Mathf.Cos(th), st = Mathf.Sin(th);
                    float wob = 1f + 0.035f * Mathf.Sin(s * 11f + th * 2f) + 0.02f * Mathf.Sin(s * 23f - th * 3f);
                    float x = s * half, z = ct * rzMax * taper * wob, y = st * ryMax * taper * wob * rise;
                    if (y < 0f) y *= 0.5f;
                    toast[i, j] = Mathf.Clamp01(0.25f + 0.45f * Mathf.Clamp01(st) + 0.4f * Mathf.Pow(Mathf.Abs(s), 6f) + 0.08f * Mathf.Sin(s * 31f + th * 5f));
                    if (st > 0.15f)
                        foreach (var cut in cuts)
                        {
                            float yaw = cut.y * Mathf.Deg2Rad, dx = x - cut.x * half, dirx = Mathf.Sin(yaw), dirz = Mathf.Cos(yaw);
                            float along = dx * dirx + z * dirz, across = dx * dirz - z * dirx;
                            float len = rzMax * 1.25f;
                            if (Mathf.Abs(along) >= len) continue;
                            float end = 1f - (along * along) / (len * len);
                            float w = Mathf.Lerp(low ? 0.013f : 0.007f, low ? 0.022f : 0.021f, open) * Mathf.Sqrt(end);
                            float a = Mathf.Abs(across);
                            if (a < w)
                            {
                                y -= (0.004f + 0.009f * open) * (1f - (a * a) / (w * w)) * end;
                                crumb[i, j] = Mathf.Clamp01((w - a) / (0.45f * w)) * 0.75f + 0.05f;
                            }
                            else if (across > 0f && a < w + 0.014f)
                            {
                                float k = 1f - (a - w) / 0.014f;
                                y += 0.007f * open * k * end; z *= 1f + 0.03f * k;
                                toast[i, j] = Mathf.Clamp01(toast[i, j] + 0.45f * k);
                            }
                        }
                    pts[i, j] = new Vector3(x, y, z);
                }
            }
            d.Grid(nu, nv, (i, j) => pts[i, j], (i, j) => crumb[i, j] > 0f ? Color.Lerp(Crust(bake, toast[i, j]), Color.Lerp(Rgb(0xFBEFC9), Crust(bake, 0f), 0.35f), Mathf.Clamp01(crumb[i, j] * 1.6f)) : Crust(bake, toast[i, j]), Gloss(bake) * 0.6f, 0.3f);
        }

        // ---------------------------------------------------------------- tart shell: fluted wall, flat floor

        static void Tart(BakeFoodData d, float bake, bool low)
        {
            int nu = low ? 36 : 72;
            float[] r = { 0f, 0.130f, 0.146f, 0.160f, 0.163f, 0.156f, 0.147f, 0.140f, 0.136f, 0f };
            float[] y = { 0f, 0f, 0.010f, 0.046f, 0.058f, 0.064f, 0.058f, 0.034f, 0.028f, 0.030f };
            float[] fl = { 0f, 0.4f, 1f, 1f, 1f, 0.8f, 0.35f, 0f, 0f, 0f };
            float[] to = { 0.5f, 0.6f, 0.4f, 0.55f, 0.9f, 1f, 0.75f, 0.35f, 0.3f, 0.15f };
            d.Grid(nu, r.Length, (i, j) =>
            {
                float a = Ang(i, nu), k = 1f + 0.075f * fl[j] * (Mathf.Abs(Mathf.Cos(a * 8f)) - 0.6f);
                return new Vector3(Mathf.Cos(a) * r[j] * k, y[j], Mathf.Sin(a) * r[j] * k);
            }, (i, j) =>
            {
                float groove = fl[j] * (1f - Mathf.Abs(Mathf.Cos(Ang(i, nu) * 8f)));
                return Crust(bake, to[j] - 0.3f * groove);
            }, 0.15f, 0.3f);
        }

        /// <summary>The cream that fills a tart shell, with a soft swirl (put at the shell's floor).</summary>
        public static BakeFoodData TartCream(bool low)
        {
            var d = new BakeFoodData();
            int nu = low ? 18 : 48, nv = low ? 5 : 9;
            d.Grid(nu, nv, (i, j) =>
            {
                float t = j / (float)(nv - 1), a = Ang(i, nu), rr = 0.137f * (1f - t);
                float wave = 0.0042f * Mathf.Sin(a * 3f + t * 16f) * Mathf.Sin(Mathf.PI * Mathf.Min(1f, t * 1.15f));
                return new Vector3(Mathf.Cos(a) * rr, 0.030f + 0.024f * Mathf.Sin(t * Mathf.PI * 0.5f) + wave, Mathf.Sin(a) * rr);
            }, (i, j) => Color.Lerp(Rgb(0xF6E3AE), Rgb(0xFFF6DC), j / (float)(nv - 1)), 0.45f, 0.5f, true, true);
            FaceUp(d);
            return d;
        }

        static void FaceUp(BakeFoodData d)
        {
            float up = 0f; foreach (var n in d.N) up += n.y;
            if (up >= 0f) return;
            for (int k = 0; k < d.T.Count; k += 3) { int t = d.T[k + 1]; d.T[k + 1] = d.T[k + 2]; d.T[k + 2] = t; }
            for (int i = 0; i < d.N.Count; i++) d.N[i] = -d.N[i];
        }

        // ---------------------------------------------------------------- eclair

        static void EclairPoint(int i, int nu, float s, float rise, float grow, out Vector3 p, float from = 0f, float to = 2f * Mathf.PI, bool closed = true)
        {
            float th = closed ? Ang(i, nu) : Mathf.Lerp(from, to, i / (float)(nu - 1));
            float taper = Mathf.Pow(Mathf.Max(0f, 1f - Mathf.Pow(Mathf.Abs(s), 5f)), 0.5f);
            float ridge = 1f + 0.05f * Mathf.Cos(th * 7f);
            float y = Mathf.Sin(th) * (0.038f * rise * ridge + grow) * taper;
            if (y < 0f) y *= 0.55f;
            p = new Vector3(s * 0.175f, y + 0.022f * rise, Mathf.Cos(th) * (0.046f * ridge + grow) * taper);
        }

        static void Eclair(BakeFoodData d, float bake, bool low)
        {
            int nu = low ? 21 : 42, nv = low ? 25 : 49;
            float rise = Rise(bake);
            d.Grid(nu, nv, (i, j) => { Vector3 p; EclairPoint(i, nu, -Mathf.Cos(Mathf.PI * j / (nv - 1)), rise, 0f, out p); return p; },
                (i, j) => Crust(bake, 0.3f + 0.45f * Mathf.Sin(Ang(i, nu)) + 0.2f * Mathf.Cos(Ang(i, nu) * 7f)), 0.2f, 0.3f);
        }

        /// <summary>The chocolate icing over an eclair's back.</summary>
        public static BakeFoodData EclairIcing(float bake, bool low)
        {
            var d = new BakeFoodData();
            int nu = low ? 9 : 17, nv = low ? 21 : 41;
            d.Grid(nu, nv, (i, j) =>
            {
                float s = -0.93f * Mathf.Cos(Mathf.PI * j / (nv - 1)), drip = 0.12f * Mathf.Sin(s * 14f) + 0.07f * Mathf.Sin(s * 31f);
                Vector3 p; EclairPoint(i, nu, s, Rise(bake), 0.0035f, out p, 0.55f - drip, Mathf.PI - 0.55f + drip, false); return p;
            }, (i, j) => Rgb(0x4A2414), 0.82f, 0.1f, false);
            FaceUp(d);
            return d;
        }

        // ---------------------------------------------------------------- macaron: two domed shells with ruffled feet

        static void Macaron(BakeFoodData d, float bake, bool low)
        {
            int nu = low ? 24 : 48;
            Color shell = bake <= 1f ? Color.Lerp(Rgb(0xFBD7DC), Rgb(0xF08CA6), Mathf.Clamp01(bake)) : Color.Lerp(Rgb(0xF08CA6), Rgb(0x9A5238), Mathf.Clamp01((bake - 1f) * 2f));
            float[] r = { 0f, 0.064f, 0.073f, 0.080f, 0.074f, 0.076f, 0.068f, 0.052f, 0.030f, 0f };
            float[] y = { 0f, 0f, 0.002f, 0.008f, 0.013f, 0.019f, 0.028f, 0.035f, 0.038f, 0.039f };
            for (int half = 0; half < 2; half++)
            {
                bool top = half == 1;
                d.Grid(nu, r.Length, (i, j) =>
                {
                    float a = Ang(i, nu), k = 1f;
                    if (j >= 2 && j <= 4) k += 0.035f * Mathf.Sin(a * 19f + j * 2.1f) + 0.02f * Mathf.Sin(a * 37f);
                    float h = y[j] * Rise(bake);
                    return new Vector3(Mathf.Cos(a) * r[j] * k, top ? 0.05f + h : 0.039f - h, Mathf.Sin(a) * r[j] * k);
                }, (i, j) => j >= 2 && j <= 4 ? Color.Lerp(shell, Color.white, 0.12f) : shell, 0.35f, 0.4f);
            }
            // the middle: a thin seam of filling
            Ring(d, 0.066f, 0.0385f, 0.0505f, Color.Lerp(shell, Rgb(0xFFF3DC), 0.5f), nu);
        }

        static void Ring(BakeFoodData d, float radius, float y0, float y1, Color c, int nu)
        {
            d.Grid(nu, 3, (i, j) => { float a = Ang(i, nu), k = j == 1 ? 1.08f : 1f; return new Vector3(Mathf.Cos(a) * radius * k, Mathf.Lerp(y0, y1, j * 0.5f), Mathf.Sin(a) * radius * k); }, (i, j) => c, 0.5f, 0.5f);
        }

        /// <summary>The fat ring of cream a filled macaron shows.</summary>
        public static BakeFoodData MacaronFilling(bool low) { var d = new BakeFoodData(); Ring(d, 0.0715f, 0.036f, 0.053f, Rgb(0xFFF0D0), low ? 24 : 48); return d; }

        // ---------------------------------------------------------------- madeleine: a shell with ribs fanning from the hinge

        static void Madeleine(BakeFoodData d, float bake, bool low)
        {
            if (MadeleineShell.On) { MadeleineShell.Build(d, bake, low); return; }   // POL33
            int nu = low ? 44 : 88, nv = low ? 9 : 14;
            Func<int, Vector2> outline = i =>
            {
                float a = Ang(i, nu), c = Mathf.Cos(a), s = Mathf.Sin(a);
                return new Vector2(c * 0.100f, s * 0.070f * (0.42f + 0.58f * Mathf.Pow(Mathf.Max(0f, 0.5f + 0.5f * c), 0.7f)));   // wide at +x, narrow at the hinge (-x)
            };
            var pos = new Vector3[nu, nv]; var to = new float[nu, nv];
            for (int j = 0; j < nv; j++)
                for (int i = 0; i < nu; i++)
                {
                    float rho = 1f - j / (float)(nv - 1);
                    Vector2 o = outline(i) * rho;
                    float fan = Mathf.Atan2(o.y, o.x + 0.118f);                     // angle seen from just behind the hinge
                    float rib = Mathf.Sqrt(Mathf.Abs(Mathf.Cos(fan * 16f)));
                    float dome = Mathf.Sqrt(Mathf.Max(0f, 1f - rho * rho * 0.93f));
                    float reach = Mathf.Clamp01((o.x + 0.095f) / 0.08f);
                    float y = 0.012f + 0.038f * dome * (0.55f + 0.45f * reach) * Rise(bake) + 0.022f * (rib - 0.7f) * reach * Mathf.Min(1f, (1f - rho) * 3f + 0.45f);
                    pos[i, j] = new Vector3(o.x, y, o.y);
                    to[i, j] = Mathf.Clamp01(0.02f + 0.80f * Mathf.Pow(rho, 4f) + 0.55f * (1f - rib) * reach);   // the grooves browner, so the shell's ribs read
                }
            var sheet = new BakeFoodData();
            sheet.Grid(nu, nv, (i, j) => pos[i, j], (i, j) => Crust(bake, to[i, j]), Gloss(bake) * 0.7f, 0.4f);
            FaceUp(sheet);
            d.Add(sheet, Vector3.zero);
            var under = new BakeFoodData();
            under.Grid(nu, 3, (i, j) => { Vector2 o = outline(i) * (j == 0 ? 1f : j == 1 ? 0.9f : 0f); return new Vector3(o.x, j == 0 ? pos[i, 0].y : 0f, o.y); }, (i, j) => Crust(bake, 0.85f), 0.1f, 0.2f);
            d.Add(under, Vector3.zero);
        }

        // ---------------------------------------------------------------- outlines with a rounded edge (dog biscuit, dough triangle, knife blade, mitt)

        /// <summary>A slab whose outline is r(angle), with a rounded rim. <paramref name="col"/>(ring 0 bottom middle .. 6 top middle, i).</summary>
        static void Slab(BakeFoodData d, int nu, Func<float, float> radius, float h, float bevel, Func<int, int, Color> col, float smooth, float wrap)
        {
            var r = new float[nu];
            for (int i = 0; i < nu; i++) r[i] = radius(Ang(i, nu));
            float[] inset = { -1f, 1f, 0f, 0f, 1f, 2.5f, -1f };
            float[] y = { 0f, 0f, 0.3f, 0.7f, 1f, 1f, 1f };
            d.Grid(nu, 7, (i, j) =>
            {
                float a = Ang(i, nu), rr = inset[j] < 0f ? 0f : Mathf.Max(0f, r[i] - inset[j] * bevel);
                return new Vector3(Mathf.Cos(a) * rr, y[j] * h, Mathf.Sin(a) * rr);
            }, (i, j) => col(j, i), smooth, wrap);
        }

        static void Biscuit(BakeFoodData d, float bake, bool low)
        {
            float h = 0.028f * Rise(bake);
            float[] to = { 0.7f, 0.9f, 1f, 0.9f, 0.7f, 0.35f, 0.25f };
            // a shaft with rounded corners, and four round knobs that stand a little proud of it
            var poly = new[] { new Vector2(-0.085f, -0.027f), new Vector2(0.085f, -0.027f), new Vector2(0.085f, 0.027f), new Vector2(-0.085f, 0.027f) };
            var bar = new BakeFoodData();
            Slab(bar, low ? 32 : 56, a => Ray(poly, a), h * 0.93f, 0.005f, (j, i) => BakeLaterShapes.Pumpkin(bake, to[j] * 0.8f), 0.1f, 0.3f);   // BAKES31
            d.Add(bar, Vector3.zero);
            for (int k = 0; k < 4; k++)
            {
                var knob = new BakeFoodData();
                Slab(knob, low ? 14 : 24, a => 0.033f, h + 0.0004f * k, 0.008f, (j, i) => BakeLaterShapes.Pumpkin(bake, to[j]), 0.1f, 0.3f);   // BAKES31
                d.Add(knob, new Vector3((k < 2 ? -1f : 1f) * 0.082f, 0f, (k % 2 == 0 ? -1f : 1f) * 0.028f));
            }
            // three pricked dots
            foreach (float x in new[] { -0.04f, 0f, 0.04f })
            {
                var dot = new BakeFoodData();
                Blob(dot, 8, 3, new Vector3(0.006f, 0.0015f, 0.006f), BakeLaterShapes.Pumpkin(bake, 1f) * 0.8f, 0.05f, 0f);   // BAKES31
                d.Add(dot, new Vector3(x, h * 0.93f, 0f));
            }
        }

        // ---------------------------------------------------------------- small round things

        /// <summary>An ellipsoid of half sizes <paramref name="r"/> about the origin.</summary>
        static void Blob(BakeFoodData d, int nu, int nv, Vector3 r, Color c, float smooth, float wrap)
        {
            d.Grid(nu, nv, (i, j) =>
            {
                float a = Ang(i, nu), b = -Mathf.PI / 2f + Mathf.PI * j / (nv - 1);
                return new Vector3(Mathf.Cos(a) * Mathf.Cos(b) * r.x, Mathf.Sin(b) * r.y, Mathf.Sin(a) * Mathf.Cos(b) * r.z);
            }, (i, j) => c, smooth, wrap);
        }

        static void Lathe(BakeFoodData d, int nu, float[] r, float[] y, Color c, float smooth, float wrap, bool outward = true)
        {
            d.Grid(nu, r.Length, (i, j) => { float a = Ang(i, nu); return new Vector3(Mathf.Cos(a) * r[j], y[j], Mathf.Sin(a) * r[j]); }, (i, j) => c, smooth, wrap, true, outward);
        }

        /// <summary>A round bar along points, radius per point.</summary>
        static void Tube(BakeFoodData d, int nu, Vector3[] p, float[] r, Color c, float smooth, float wrap)
        {
            d.Grid(nu, p.Length, (i, j) =>
            {
                Vector3 t = (p[Mathf.Min(j + 1, p.Length - 1)] - p[Mathf.Max(j - 1, 0)]).normalized;
                Vector3 s = Vector3.Cross(t, Mathf.Abs(t.y) > 0.9f ? Vector3.right : Vector3.up).normalized, u = Vector3.Cross(s, t);
                float a = Ang(i, nu);
                return p[j] + (s * Mathf.Cos(a) + u * Mathf.Sin(a)) * r[j];
            }, (i, j) => c, smooth, wrap);
        }

        static void Leaf(BakeFoodData d, Vector3 root, float yaw, float length, float width, float lift, Color c, int nv)
        {
            var one = new BakeFoodData();
            one.Grid(5, nv, (i, j) =>
            {
                // a flat lens with thickness: points round a thin ellipse whose size follows the leaf's outline
                float t = j / (float)(nv - 1), w = width * Mathf.Sin(Mathf.PI * Mathf.Pow(t, 0.8f)), a = Ang(i, 5);
                return new Vector3(Mathf.Cos(a) * w, lift * t * t + Mathf.Sin(a) * w * 0.18f, length * t);
            }, (i, j) => Color.Lerp(c * 0.85f, c, j / (float)(nv - 1)), 0.35f, 0.4f);
            d.Add(one, root, 1f, yaw);
        }

        /// <summary>The cheapest leaf: a diamond seen from both sides (4 triangles).</summary>
        static void Flat(BakeFoodData d, Vector3 root, float yaw, float length, float width, Color c)
        {
            var one = new BakeFoodData();
            Vector3[] p = { new Vector3(0, 0, 0), new Vector3(width, 0.002f, length * 0.5f), new Vector3(0, 0, length), new Vector3(-width, 0.002f, length * 0.5f) };
            for (int side = 0; side < 2; side++)
            {
                int s = one.V.Count;
                foreach (var v in p) { one.V.Add(v); one.N.Add(side == 0 ? Vector3.up : Vector3.down); one.C.Add(c); one.Surf.Add(new Vector2(0.3f, 0.3f)); }
                int[] t = side == 0 ? new[] { 0, 2, 1, 0, 3, 2 } : new[] { 0, 1, 2, 0, 2, 3 };
                foreach (int i in t) one.T.Add(s + i);
            }
            d.Add(one, root, 1f, yaw);
        }

        // ---------------------------------------------------------------- toppings: about 6 cm across, pivot at the bottom middle. detail 0 = bench, 1 = case, 2 = many of them

        public static BakeFoodData Topping(string id, int detail)
        {
            var d = new BakeFoodData();
            int q = Mathf.Clamp(detail, 0, 2);
            switch (id)
            {
                case "strawberry":
                {
                    var b = new BakeFoodData();
                    int nu = q == 0 ? 14 : q == 1 ? 10 : 6;
                    float[] r = q == 0 ? new[] { 0f, 0.016f, 0.026f, 0.030f, 0.028f, 0.022f, 0.012f, 0.004f, 0f } : q == 1 ? new[] { 0f, 0.022f, 0.030f, 0.022f, 0f } : new[] { 0f, 0.028f, 0.024f, 0f };
                    float[] y = q == 0 ? new[] { 0f, 0.002f, 0.010f, 0.022f, 0.036f, 0.050f, 0.062f, 0.068f, 0.069f } : q == 1 ? new[] { 0f, 0.008f, 0.028f, 0.054f, 0.069f } : new[] { 0f, 0.016f, 0.046f, 0.069f };
                    b.Grid(nu, r.Length, (i, j) => { float a = Ang(i, nu); return new Vector3(Mathf.Cos(a) * r[j], y[j], Mathf.Sin(a) * r[j]); },
                        (i, j) => Color.Lerp(Rgb(0xD81B2A), Rgb(0xF5394A), Mathf.Clamp01(j / (float)(r.Length - 1) * 1.2f - 0.1f)), 0.86f, 0.5f);
                    if (q == 0)
                        for (int k = 0; k < 18; k++)
                        {
                            float a = k * 2.399f, h = 0.012f + (k / 18f) * 0.046f;
                            float rr = 0.0303f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(h / 0.074f * 0.8f + 0.16f));
                            var seed = new BakeFoodData();
                            Blob(seed, 4, 3, new Vector3(0.0022f, 0.0030f, 0.0022f), Rgb(0xF6D365), 0.6f, 0f);
                            b.Add(seed, new Vector3(Mathf.Cos(a) * rr, h, Mathf.Sin(a) * rr));
                        }
                    if (q == 0) for (int k = 0; k < 5; k++) Leaf(b, new Vector3(0, 0.002f, 0), k * 72f, 0.030f, 0.011f, 0.001f, Rgb(0x4C9A35), 5);
                    else for (int k = 0; k < 3; k++) Flat(b, new Vector3(0, 0.001f, 0), k * 120f + 30f, 0.031f, 0.011f, Rgb(0x4C9A35));
                    d.Add(b, Vector3.zero, 1f, 0f, -62f);   // lies on its side, hull to the back, tip toward her
                    break;
                }
                case "cream":
                {
                    int nu = q == 0 ? 36 : q == 1 ? 18 : 10, nv = q == 0 ? 9 : q == 1 ? 6 : 4;
                    int lobes = q == 2 ? 5 : q == 1 ? 6 : 9;
                    d.Grid(nu, nv, (i, j) =>
                    {
                        float t = j / (float)(nv - 1), a = Ang(i, nu);
                        float r = 0.033f * Mathf.Pow(1f - t, 0.7f) * (t < 0.15f ? 0.88f + t * 0.8f : 1f) * (1f + 0.20f * Mathf.Cos(lobes * a + t * 9f));
                        return new Vector3(Mathf.Cos(a) * r + 0.006f * t * t, 0.048f * t, Mathf.Sin(a) * r);
                    }, (i, j) => Color.Lerp(Rgb(0xF7E8C4), Rgb(0xFFF9E8), j / (float)(nv - 1)), 0.4f, 0.6f);
                    break;
                }
                case "glaze":
                case "choc":
                {
                    Color c = id == "glaze" ? Rgb(0xF59BB8) : Rgb(0x4A2414);
                    if (id == "glaze")
                    {
                        int nu = q == 0 ? 24 : q == 1 ? 12 : 8;
                        float[] r = { 0f, 0.036f, 0.038f, 0.030f, 0f }, y = { 0f, 0f, 0.005f, 0.011f, 0.013f };
                        d.Grid(nu, 5, (i, j) => { float a = Ang(i, nu), w = 1f + 0.18f * Mathf.Sin(a * 3f + 1f) + 0.10f * Mathf.Sin(a * 5f); return new Vector3(Mathf.Cos(a) * r[j] * w, y[j], Mathf.Sin(a) * r[j] * w); }, (i, j) => c, 0.88f, 0.3f);
                    }
                    else
                    {
                        int n = q == 0 ? 25 : q == 1 ? 13 : 7;
                        var p = new Vector3[n]; var r = new float[n];
                        for (int k = 0; k < n; k++) { float t = k / (float)(n - 1); p[k] = new Vector3(-0.036f + 0.072f * t, 0.005f, 0.016f * Mathf.Sin(t * Mathf.PI * 4f)); r[k] = k == 0 || k == n - 1 ? 0f : 0.0055f; }
                        Tube(d, q == 0 ? 8 : 5, p, r, c, 0.85f, 0.2f);
                    }
                    break;
                }
                case "raspberry":
                {
                    Color c = Rgb(0xD62A5B);
                    if (q == 0)
                        for (int k = 0; k < 16; k++)
                        {
                            float a = k * 2.399f, h = 1f - (k + 0.5f) / 16f, rr = Mathf.Sqrt(Mathf.Max(0f, 1f - (h * 1.2f - 0.2f) * (h * 1.2f - 0.2f)));
                            var one = new BakeFoodData();
                            Blob(one, 6, 4, new Vector3(0.0095f, 0.0095f, 0.0095f), k % 3 == 0 ? Rgb(0xE8487A) : c, 0.75f, 0.4f);
                            d.Add(one, new Vector3(Mathf.Cos(a) * rr * 0.019f, 0.010f + h * 0.028f, Mathf.Sin(a) * rr * 0.019f));
                        }
                    else
                    {
                        var one = new BakeFoodData();
                        int nu = q == 1 ? 10 : 6, nv = q == 1 ? 6 : 4;
                        one.Grid(nu, nv, (i, j) => { float a = Ang(i, nu), b = -Mathf.PI / 2f + Mathf.PI * j / (nv - 1), k = (i + j) % 2 == 0 ? 1.12f : 0.9f; return new Vector3(Mathf.Cos(a) * Mathf.Cos(b) * 0.026f * k, Mathf.Sin(b) * 0.022f, Mathf.Sin(a) * Mathf.Cos(b) * 0.026f * k); }, (i, j) => c, 0.7f, 0.4f);
                        d.Add(one, new Vector3(0, 0.022f, 0));
                    }
                    break;
                }
                case "mint":
                {
                    Color c = Rgb(0x5BB04A);
                    Leaf(d, new Vector3(0, 0.004f, 0), 55f, 0.048f, 0.015f, 0.016f, c, q == 0 ? 8 : q == 1 ? 5 : 3);
                    Leaf(d, new Vector3(0, 0.004f, 0), -75f, 0.040f, 0.013f, 0.012f, c, q == 0 ? 8 : q == 1 ? 5 : 3);
                    break;
                }
                case "sugar":
                {
                    int n = q == 0 ? 16 : q == 1 ? 7 : 3;
                    for (int k = 0; k < n; k++)
                    {
                        float a = k * 2.399f, rr = 0.034f * Mathf.Sqrt((k + 0.5f) / n);
                        var one = new BakeFoodData();
                        Blob(one, 4, 3, new Vector3(0.0048f, 0.0042f, 0.0048f), Rgb(0xFFFDF6), 0.7f, 0.6f);
                        d.Add(one, new Vector3(Mathf.Cos(a) * rr, 0.003f, Mathf.Sin(a) * rr), 1f, k * 33f);
                    }
                    break;
                }
                default: return null;
            }
            d.Seat();
            return d;
        }

        // ---------------------------------------------------------------- the pastry's toppings, as she placed them

        public static string ToppingId(char kind)
        {
            int i = BakeFoodLookData.Kinds.IndexOf(kind);
            return i < 0 ? null : ToppingIds[i];
        }

        /// <summary>How big a topping is on a pastry of these half extents (1 = the 6 cm model).</summary>
        public static float ToppingScale(float hx, float hz) { return Mathf.Clamp(0.36f * Mathf.Min(hx, hz) / 0.06f * 1.05f, 0.45f, 1f); }

        /// <summary>Where (u, v) lands: on the surface under it, or pulled toward the nearest part of the pastry when nothing is there.</summary>
        public static Vector3 Land(BakeFoodData surface, float x, float z)
        {
            float y;
            if (surface.Top(x, z, out y)) return new Vector3(x, y, z);
            int best = 0; float bd = 1e9f;
            for (int i = 0; i < surface.V.Count; i++) { var p = surface.V[i]; float q = (p.x - x) * (p.x - x) + (p.z - z) * (p.z - z); if (q < bd) { bd = q; best = i; } }
            var n = surface.V[best];
            float nx = Mathf.Lerp(x, n.x, 0.98f), nz = Mathf.Lerp(z, n.z, 0.98f);
            return surface.Top(nx, nz, out y) ? new Vector3(nx, y, nz) : n;
        }

        /// <summary>Everything on top of <paramref name="plain"/> (same id and bake) that the look asks for: null when there is nothing.</summary>
        public static BakeFoodData Toppings(string id, float bake, BakeFoodData plain, BakeFoodLookData look, bool low)
        {
            if (look == null || look.Toppings.Count == 0 || plain == null) return null;
            var d = new BakeFoodData();
            var surface = new BakeFoodData();
            surface.Add(plain, Vector3.zero);
            // cream fills a tart, chocolate ices an eclair, cream fattens a macaron: one layer first, then what she placed
            BakeFoodData layer = null;
            if (id == "strawberry_tart" && look.Has('c')) layer = TartCream(low);
            else if (id == "eclair" && look.Has('k')) { layer = EclairIcing(bake, low); Vector3 mn, mx; BakeFoodData raw = new BakeFoodData(); Eclair(raw, bake, low); raw.Bounds(out mn, out mx); for (int i = 0; i < layer.V.Count; i++) layer.V[i] -= new Vector3((mn.x + mx.x) * 0.5f, mn.y, (mn.z + mx.z) * 0.5f); }
            else if (id == "macaron" && look.Has('c')) { layer = MacaronFilling(low); for (int i = 0; i < layer.V.Count; i++) layer.V[i] -= new Vector3(0f, 0.039f * (1f - Rise(bake)), 0f); }
            if (layer != null) { d.Add(layer, Vector3.zero); if (id != "macaron") surface.Add(layer, Vector3.zero); }

            Vector3 lo, hi; plain.Bounds(out lo, out hi);
            float hx = hi.x, hz = hi.z, scale = ToppingScale(hx, hz);
            int detail = low ? 1 : 0, budget = low ? CaseBudget : BenchBudget;
            var cache = new Dictionary<int, BakeFoodData>();
            // the finest detail whose total stays inside the budget
            for (; detail < 2; detail++)
            {
                int sum = plain.Triangles + d.Triangles;
                foreach (var t in look.Toppings) if (!Layered(id, t.Kind)) sum += Get(cache, detail, t.Kind).Triangles;
                if (sum <= budget) break;
            }
            // still over at the cheapest detail (dozens of berries in the case): the later ones are left off
            int used = plain.Triangles + d.Triangles;
            foreach (var t in look.Toppings)
            {
                if (Layered(id, t.Kind)) continue;
                var piece = Get(cache, detail, t.Kind);
                if (used + piece.Triangles > budget) continue;
                used += piece.Triangles;
                var at = Land(surface, t.U * hx, t.V * hz);
                d.Add(piece, at - new Vector3(0, 0.003f * scale, 0), scale, (t.X * 37 + t.Z * 91) % 360);
            }
            return d.V.Count == 0 ? null : d;
        }

        static bool Layered(string id, char kind) { return (id == "eclair" && kind == 'k') || (id == "macaron" && kind == 'c'); }
        static BakeFoodData Get(Dictionary<int, BakeFoodData> cache, int detail, char kind)
        {
            int key = detail * 256 + kind;
            BakeFoodData r;
            if (!cache.TryGetValue(key, out r)) cache[key] = r = Topping(ToppingId(kind), detail);
            return r;
        }

        /// <summary>A nice finished one, for the case before she has baked any and for the preview pictures.</summary>
        public static string Showcase(string id)
        {
            switch (id)
            {
                case "strawberry_tart": return "1|100||sgxsvosvXsgOsQXsQocggmjb";
                case "eclair": return "1|100||kggrQgrggrvg";
                case "macaron": return "1|100||cggrgg";
                case "madeleine": return "1|100||pWgpknpsZpjYpxk";
                default: return "1|100||";
            }
        }

        // ---------------------------------------------------------------- dough

        public static BakeFoodData DoughBall()
        {
            var d = new BakeFoodData();
            int nu = 32, nv = 17;
            d.Grid(nu, nv, (i, j) =>
            {
                float a = Ang(i, nu), b = -Mathf.PI / 2f + Mathf.PI * j / (nv - 1), lump = 1f + 0.05f * Mathf.Sin(a * 3f + b * 4f) * Mathf.Cos(b) + 0.03f * Mathf.Sin(a * 5f - b * 7f) * Mathf.Cos(b);
                float y = Mathf.Sin(b) * 0.085f * lump; if (y < 0f) y *= 0.55f;
                return new Vector3(Mathf.Cos(a) * Mathf.Cos(b) * 0.125f * lump, y, Mathf.Sin(a) * Mathf.Cos(b) * 0.115f * lump);
            }, (i, j) => Color.Lerp(Rgb(0xF5E8C8), Rgb(0xFCF4DE), j / (float)(nv - 1)), 0.2f, 0.8f);
            d.Seat();
            d.Glow = RawGlow;
            return d;
        }

        /// <summary>A soft sheet of dough: round corners, round edge; its side shows the layers (1, 3, 9, 27), dough and butter in turn. Layers 1 has one butter band
        /// (the croissant's block before it is folded); 0 is plain dough.</summary>
        public static BakeFoodData DoughSheet(float width, float depth, int layers)
        {
            var d = new BakeFoodData();
            layers = Mathf.Clamp(layers, 0, 27);
            float w = Mathf.Max(0.05f, width) * 0.5f, z = Mathf.Max(0.05f, depth) * 0.5f, corner = Mathf.Min(0.07f, Mathf.Min(w, z) * 0.45f);
            float thick = layers <= 1 ? 0.034f : layers <= 3 ? 0.040f : layers <= 9 ? 0.050f : 0.064f;
            const int per = 7;
            int nu = per * 4, per2 = layers <= 1 ? 8 : layers > 12 ? 3 : 4, rows = Mathf.Max(1, layers) * per2 + 1, nv = rows + 4;
            float soft = Mathf.Min(0.018f, Mathf.Min(w, z) * 0.2f);
            Func<int, float, Vector2> loop = (i, inset) =>
            {
                int side = i / per; float a = (side * 90f + 90f * (i % per) / (per - 1)) * Mathf.Deg2Rad;
                float cx = side == 0 || side == 3 ? w - corner : -(w - corner), cz = side < 2 ? z - corner : -(z - corner);
                return new Vector2(cx + Mathf.Cos(a) * (corner - inset), cz + Mathf.Sin(a) * (corner - inset));
            };
            d.Grid(nu, nv, (i, j) =>
            {
                if (j == 0) return new Vector3(0, 0, 0);
                if (j == nv - 1) return new Vector3(0, thick * 1.04f, 0);
                if (j == 1) { var e = loop(i, soft); return new Vector3(e.x, 0f, e.y); }
                if (j == nv - 2) { var e = loop(i, soft * 1.5f); return new Vector3(e.x, thick, e.y); }
                int r = Mathf.Min(rows - 1, j - 2);
                float t = r / (float)(rows - 1), u = 2f * t - 1f, f = (r % per2) / (float)per2;
                float bulge = layers <= 1 || r == rows - 1 || r == 0 ? 0f : Mathf.Sin(Mathf.PI * f);
                var p = loop(i, soft * 0.75f * (1f - Mathf.Sqrt(Mathf.Max(0f, 1f - u * u * 0.96f))) - 0.0045f * bulge);
                return new Vector3(p.x, thick * (0.06f + 0.88f * t), p.y);
            }, (i, j) =>
            {
                if (layers == 0 || j <= 1 || j >= nv - 2) return Rgb(0xF9EFD0);
                int r = j - 2;
                if (layers == 1) return r >= 3 && r <= 5 ? Rgb(0xFFD84A) : Rgb(0xF9EFD0);
                return (r / per2) % 2 == 0 ? Rgb(0xF6E8C2) : Rgb(0xFFDD55);
            }, 0.18f, 0.7f);
            d.Glow = RawGlow;
            return d;
        }

        /// <summary>Distance from the origin to a convex polygon (round it) along angle a.</summary>
        static float Ray(Vector2[] poly, float a)
        {
            var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            float best = 1f;
            for (int i = 0; i < poly.Length; i++)
            {
                Vector2 p = poly[i], e = poly[(i + 1) % poly.Length] - p;
                var n = new Vector2(e.y, -e.x);
                float dn = Vector2.Dot(n, dir);
                if (dn > 1e-6f) best = Mathf.Min(best, Vector2.Dot(n, p) / dn);
            }
            return best;
        }

        /// <summary>A croissant triangle: tip toward +z, base along x.</summary>
        public static BakeFoodData Triangle()
        {
            var d = new BakeFoodData();
            var poly = new[] { new Vector2(-0.095f, -0.085f), new Vector2(0.095f, -0.085f), new Vector2(0.008f, 0.17f), new Vector2(-0.008f, 0.17f) };
            Slab(d, 90, a => Ray(poly, a), 0.026f, 0.009f, (j, i) => j >= 2 && j <= 3 ? Rgb(0xFFD84A) : Rgb(0xF9EFD0), 0.18f, 0.7f);
            d.Seat();
            d.Glow = RawGlow;
            return d;
        }

        // ---------------------------------------------------------------- tools

        public static BakeFoodData Tool(string id)
        {
            var d = new BakeFoodData();
            Color steel = Rgb(0xC9CFD6), wood = Rgb(0xC08A52), dark = Rgb(0x7A5034), china = Rgb(0xF4EFE6), blue = Rgb(0x6C9FD8), red = Rgb(0xD6413F), cloth = Rgb(0xF4ECDC);
            switch (id)
            {
                case "bowl":
                    Lathe(d, 32, new[] { 0f, 0.08f, 0.14f, 0.175f, 0.185f, 0.180f, 0.170f, 0.135f, 0.075f, 0f }, new[] { 0f, 0f, 0.045f, 0.11f, 0.122f, 0.130f, 0.118f, 0.050f, 0.018f, 0.018f }, blue, 0.75f, 0.2f);
                    break;
                case "jug":
                    Lathe(d, 24, new[] { 0f, 0.062f, 0.075f, 0.072f, 0.056f, 0.062f, 0.058f, 0.052f, 0.066f, 0.064f, 0f }, new[] { 0f, 0f, 0.05f, 0.11f, 0.165f, 0.195f, 0.196f, 0.165f, 0.09f, 0.015f, 0.015f }, china, 0.8f, 0.2f);
                    Tube(d, 8, new[] { new Vector3(0.055f, 0.170f, 0), new Vector3(0.105f, 0.160f, 0), new Vector3(0.115f, 0.11f, 0), new Vector3(0.072f, 0.065f, 0) }, new[] { 0.012f, 0.011f, 0.011f, 0.012f }, china, 0.8f, 0.2f);
                    break;
                case "cup":
                    Lathe(d, 24, new[] { 0f, 0.048f, 0.060f, 0.064f, 0.058f, 0.050f, 0.040f, 0f }, new[] { 0f, 0f, 0.075f, 0.082f, 0.083f, 0.070f, 0.012f, 0.012f }, red, 0.75f, 0.2f);
                    Tube(d, 8, new[] { new Vector3(0.058f, 0.068f, 0), new Vector3(0.12f, 0.072f, 0), new Vector3(0.15f, 0.072f, 0) }, new[] { 0.011f, 0.012f, 0f }, red, 0.75f, 0.2f);
                    break;
                case "scoop":
                    Lathe(d, 24, new[] { 0f, 0.040f, 0.056f, 0.060f, 0.055f, 0.050f, 0.034f, 0f }, new[] { 0f, 0.006f, 0.045f, 0.058f, 0.058f, 0.044f, 0.014f, 0.010f }, steel, 0.8f, 0f);
                    Tube(d, 8, new[] { new Vector3(0.056f, 0.046f, 0), new Vector3(0.10f, 0.052f, 0), new Vector3(0.17f, 0.052f, 0), new Vector3(0.19f, 0.052f, 0) }, new[] { 0.008f, 0.014f, 0.014f, 0f }, wood, 0.45f, 0.2f);
                    break;
                case "tin":
                    Lathe(d, 40, new[] { 0f, 0.165f, 0.185f, 0.190f, 0.182f, 0.162f, 0f }, new[] { 0f, 0f, 0.045f, 0.050f, 0.048f, 0.006f, 0.006f }, steel, 0.65f, 0f);
                    break;
                case "tray":
                {
                    var poly = new[] { new Vector2(-0.36f, -0.20f), new Vector2(-0.33f, -0.23f), new Vector2(0.33f, -0.23f), new Vector2(0.36f, -0.20f), new Vector2(0.36f, 0.20f), new Vector2(0.33f, 0.23f), new Vector2(-0.33f, 0.23f), new Vector2(-0.36f, 0.20f) };
                    Slab(d, 72, a => Ray(poly, a), 0.018f, 0.008f, (j, i) => steel * 0.82f, 0.55f, 0f);
                    break;
                }
                case "knife":
                {
                    var poly = new[] { new Vector2(-0.10f, -0.022f), new Vector2(0.07f, -0.022f), new Vector2(0.11f, 0.012f), new Vector2(0.09f, 0.022f), new Vector2(-0.10f, 0.022f) };
                    Slab(d, 72, a => Ray(poly, a), 0.005f, 0.0015f, (j, i) => steel, 0.85f, 0f);
                    Tube(d, 8, new[] { new Vector3(-0.23f, 0.008f, 0), new Vector3(-0.21f, 0.008f, 0), new Vector3(-0.11f, 0.008f, 0), new Vector3(-0.095f, 0.008f, 0) }, new[] { 0f, 0.016f, 0.015f, 0f }, dark, 0.45f, 0.2f);
                    break;
                }
                case "rolling_pin":
                    Tube(d, 16, new[] { X(-0.31f), X(-0.30f), X(-0.25f), X(-0.215f), X(-0.21f), X(-0.205f), X(0.205f), X(0.21f), X(0.215f), X(0.25f), X(0.30f), X(0.31f) },
                        new[] { 0f, 0.020f, 0.018f, 0.016f, 0.038f, 0.045f, 0.045f, 0.038f, 0.016f, 0.018f, 0.020f, 0f }, wood, 0.5f, 0.3f);
                    break;
                case "piping_bag":
                    Tube(d, 16, new[] { X(-0.12f), X(-0.10f), X(-0.05f), X(0.04f), X(0.12f), X(0.14f), X(0.17f) }, new[] { 0f, 0.022f, 0.062f, 0.052f, 0.022f, 0.013f, 0f }, cloth, 0.25f, 0.5f);
                    Tube(d, 10, new[] { X(0.130f), X(0.165f), X(0.180f) }, new[] { 0.019f, 0.010f, 0.009f }, steel, 0.8f, 0f);
                    break;
                case "mitt":
                {
                    var poly = new[] { new Vector2(-0.10f, -0.05f), new Vector2(0.05f, -0.07f), new Vector2(0.11f, -0.045f), new Vector2(0.13f, 0f), new Vector2(0.11f, 0.05f), new Vector2(0.05f, 0.07f), new Vector2(-0.10f, 0.055f) };
                    Slab(d, 48, a => Ray(poly, a), 0.038f, 0.014f, (j, i) => red, 0.15f, 0.4f);
                    var thumb = new BakeFoodData(); Blob(thumb, 16, 9, new Vector3(0.055f, 0.017f, 0.028f), red, 0.15f, 0.4f);
                    d.Add(thumb, new Vector3(0.02f, 0.018f, 0.078f), 1f, -28f);
                    var cuff = new BakeFoodData(); Blob(cuff, 16, 9, new Vector3(0.026f, 0.023f, 0.060f), cloth, 0.15f, 0.4f);
                    d.Add(cuff, new Vector3(-0.105f, 0.020f, 0.002f));
                    break;
                }
                case "plate":
                    Lathe(d, 32, new[] { 0f, 0.19f, 0.245f, 0.285f, 0.295f, 0.245f, 0.19f, 0f }, new[] { 0f, 0f, 0.012f, 0.030f, 0.038f, 0.022f, 0.012f, 0.012f }, china, 0.8f, 0.2f);
                    d.Glow = 0.3f;
                    break;
                case "cloth":
                {
                    // folded in two, with a stripe
                    var poly = new[] { new Vector2(-0.11f, -0.075f), new Vector2(0.11f, -0.075f), new Vector2(0.11f, 0.075f), new Vector2(-0.11f, 0.075f) };
                    var under = new[] { new Vector2(-0.12f, -0.08f), new Vector2(0.11f, -0.085f), new Vector2(0.12f, 0.08f), new Vector2(-0.11f, 0.085f) };
                    Color blueCloth = Rgb(0x8FB4D9);
                    Slab(d, 48, a => Ray(under, a), 0.012f, 0.004f, (j, i) => blueCloth, 0.05f, 0.5f);
                    var top = new BakeFoodData(); Slab(top, 48, a => Ray(poly, a), 0.012f, 0.005f, (j, i) => cloth, 0.05f, 0.5f);
                    d.Add(top, new Vector3(0.008f, 0.011f, -0.004f), 1f, 4f);
                    foreach (float x in new[] { 0.05f, 0.075f })
                    {
                        var s = new BakeFoodData(); Blob(s, 8, 3, new Vector3(0.006f, 0.0015f, 0.07f), blueCloth, 0.05f, 0f);
                        d.Add(s, new Vector3(x, 0.0235f, -0.004f), 1f, 4f);
                    }
                    break;
                }
                case "butter_dish":
                {
                    Lathe(d, 28, new[] { 0f, 0.075f, 0.095f, 0.105f, 0.088f, 0f }, new[] { 0f, 0f, 0.012f, 0.026f, 0.014f, 0.014f }, blue, 0.75f, 0.2f);
                    var poly = new[] { new Vector2(-0.055f, -0.035f), new Vector2(0.055f, -0.035f), new Vector2(0.055f, 0.035f), new Vector2(-0.055f, 0.035f) };
                    var block = new BakeFoodData(); Slab(block, 40, a => Ray(poly, a), 0.042f, 0.007f, (j, i) => Rgb(0xFFE070), 0.45f, 0.5f);
                    d.Add(block, new Vector3(0f, 0.014f, 0f), 1f, 12f);
                    d.Glow = 0.2f;
                    break;
                }
                case "flour":
                    // a dusting: flat specks, thick in the middle of the patch
                    for (int k = 0; k < 46; k++)
                    {
                        float a = k * 2.399f, rr = 0.13f * Mathf.Sqrt((k + 0.5f) / 46f);
                        var one = new BakeFoodData();
                        float s = 0.004f + 0.011f * Mathf.Abs(Mathf.Sin(k * 1.7f));
                        Blob(one, 6, 3, new Vector3(s, 0.0012f, s * 0.8f), Rgb(0xFFFDF4), 0.02f, 1f);
                        d.Add(one, new Vector3(Mathf.Cos(a) * rr * 1.3f, 0.001f, Mathf.Sin(a) * rr * 0.7f), 1f, k * 41f);
                    }
                    d.Glow = 0.5f;
                    break;
                default: return BakeLaterShapes.Tool(id);   // BAKES31
            }
            d.Seat();
            return d;
        }

        static Vector3 X(float x) { return new Vector3(x, 0, 0); }
    }
}
