using System.Collections.Generic;
using UnityEngine;
using WorldTour.World.Wardrobe;

namespace WorldTour.World.Characters12
{
    /// <summary>
    /// Phase 12.0: the head and the face of a person. The head is an ellipsoid with a softer, narrower jaw; every feature (eyes with two catch-lights and a lash line, brows,
    /// nose, mouth, freckles) is a small shape laid on its surface, and blush is painted into the head's vertex colours. The eight catalogue faces are shapes:
    /// smile, bigsmile, wink, freckles, happy, cheeky, blush, starry. Open eyes write a "Blink" delta that closes them onto the lash line.
    /// </summary>
    public static partial class Face12   // PEOPLE38: the new features are in Face38.cs
    {
        static readonly List<Ring> s_R = new List<Ring>(128);
        static Color Hex(string h) { Color c; ColorUtility.TryParseHtmlString(h, out c); return c; }

        // ---------------------------------------------------------------- the head's surface

        /// <summary>The head's half width at height uy (-1 chin .. 1 crown) over its widest: a narrower lower face and chin (12.1: the jaw is the body's, a film face is longer than the 12.0 round one), a soft cheek.</summary>
        public static float JawX(Human12.Rig rig, float uy) { float d = Mathf.Max(0f, -uy); return 1f - rig.Jaw * d * Mathf.Sqrt(d) + 0.03f * Mathf.Exp(-(uy + 0.28f) * (uy + 0.28f) / 0.03f)
            + (People38.Face ? 0.022f * Mathf.Exp(-(uy + 0.36f) * (uy + 0.36f) / 0.025f) + 0.11f * Kit12.Smooth(0.45f, 0.95f, d) : 0f); }   // PEOPLE38: a cheek and a round chin
        public static float JawZ(Human12.Rig rig, float uy) { float d = Mathf.Max(0f, -uy); return 1f - 0.07f * d - 0.08f * rig.Jaw * d * d; }

        /// <summary>The point of the head's surface in front at model x, y (and its normal), <paramref name="lift"/> out along the normal.</summary>
        public static Vector3 Surf(Human12.Rig rig, float x, float y, float lift, out Vector3 n)
        {
            Vector3 p = Raw(rig, x, y);
            const float h = 0.004f;
            Vector3 px = Raw(rig, x + h, y) - Raw(rig, x - h, y), py = Raw(rig, x, y + h) - Raw(rig, x, y - h);
            n = Vector3.Cross(py, px).normalized;
            if (n.z < 0f) n = -n;
            return p + n * lift;
        }

        static Vector3 Raw(Human12.Rig rig, float x, float y)
        {
            Vector3 c = rig.HeadC, r = rig.HeadR;
            float uy = Mathf.Clamp((y - c.y) / r.y, -0.999f, 0.999f);
            float k = Mathf.Sqrt(1f - uy * uy);
            float rs = r.x * k * JawX(rig, uy), ru = r.z * k * JawZ(rig, uy);
            float u = Mathf.Clamp((x - c.x) / Mathf.Max(rs, 1e-4f), -0.999f, 0.999f);
            return new Vector3(x, y, c.z + ru * Mathf.Sqrt(1f - u * u));
        }

        /// <summary>The head's own rings (bottom pole to top pole), also used by the hair and hats so they follow the same shape.</summary>
        public static void HeadRings(List<Ring> rings, Human12.Rig rig, float scale, Mat12 m, int n, out float[] uyOf)
        {
            uyOf = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)(n - 1);
                float phi = Mathf.Lerp(-Mathf.PI * 0.5f, Mathf.PI * 0.5f, t);
                float uy = Mathf.Sin(phi), k = (i == 0 || i == n - 1) ? 0f : Mathf.Cos(phi);
                uyOf[i] = uy;
                rings.Add(new Ring
                {
                    C = rig.HeadC + Vector3.up * (rig.HeadR.y * uy * scale), S = Vector3.right, U = Vector3.forward,
                    Rs = rig.HeadR.x * k * JawX(rig, uy) * scale, Ru = rig.HeadR.z * k * JawZ(rig, uy) * scale, E = 1f, T = t, M = m,
                });
            }
        }

        // ---------------------------------------------------------------- the build

        public static void Head(Build12 b, Human12.Rig rig, Color skin, Color hair, string face)
        {
            int head = rig.Head;
            // 12.1: every measure of the 12.0 face (made on a round 0.41 x 0.385 head) scales with this body's head; the eyes by its eye size too
            float kx = rig.HeadR.x / 0.41f, ky = rig.HeadR.y / 0.385f, f = kx * rig.EyeScale;
            float iry = 0.071f * f;
            // the head, blush painted in (softer on adults)
            float blush = (face == "blush" ? 0.62f : (face == "cheeky" || face == "happy" ? 0.4f : 0.3f)) * (rig.Adult ? 0.55f : 1f);
            float blushW = (face == "blush" ? 0.105f : 0.085f) * kx;
            Color blushC = Color.Lerp(skin, Hex("#ff6b7d"), 0.85f);
            float eyeY = rig.HeadC.y - 0.03f * ky, eyeX = 0.148f * kx + (rig.EyeScale - 1f) * 0.018f;
            s_R.Clear();
            float[] uy;
            HeadRings(s_R, rig, 1f, Mat12.Skin(skin), 36, out uy);
            int from = Kit12.Sweep(b, s_R, 52);
            for (int i = from; i < b.Count; i++)
            {
                Vector3 p = b.P[i];
                if (p.z < rig.HeadC.z) continue;
                float w = 0f;
                for (int s = -1; s <= 1; s += 2)
                {
                    float dx = (p.x - s * 0.235f * kx) / blushW, dy = (p.y - (eyeY - 0.11f * ky)) / (blushW * 0.62f);
                    w = Mathf.Max(w, Mathf.Exp(-(dx * dx + dy * dy)));
                }
                if (w > 0.01f) b.SetColor(i, Color.Lerp(skin, blushC, w * blush));
            }
            // ears
            for (int s = -1; s <= 1; s += 2)
            {
                s_R.Clear();
                Kit12.Ellipsoid(s_R, rig.HeadC + new Vector3(s * (rig.HeadR.x - 0.02f * kx), -0.05f * ky, -0.03f * kx), Vector3.up, Vector3.forward, 0.085f * ky, 0.06f * kx, 0.04f * kx, Mat12.Skin(AvatarColors.Shade(skin, 0.03f)), 10);
                Kit12.Sweep(b, s_R, 14);
            }
            if (People38.Face) { Features38(b, rig, skin, hair, face, eyeX, eyeY, f, blushC); b.Rigid(from, head); return; }   // PEOPLE38
            // nose: a small soft bump (a touch longer on adults)
            Vector3 nn;
            float noseY = eyeY - (rig.Adult ? 0.125f : 0.105f) * ky;
            Vector3 np = Surf(rig, 0f, noseY, 0.004f * kx, out nn);
            s_R.Clear();
            Kit12.Ellipsoid(s_R, np, nn, Vector3.right, 0.028f * kx, 0.032f * kx, (rig.Adult ? 0.034f : 0.026f) * kx, Mat12.Skin(Color.Lerp(AvatarColors.Shade(skin, 0.04f), blushC, 0.15f)), 9);
            Kit12.Sweep(b, s_R, 14);

            // eyes
            bool happy = face == "happy";
            for (int s = -1; s <= 1; s += 2)
            {
                float ex = s * eyeX;
                bool closed = happy || (face == "wink" && s > 0);
                if (closed) ClosedEye(b, rig, ex, eyeY, happy, f);
                else OpenEye(b, rig, ex, eyeY, face == "starry", f, !rig.Male);
                // brows: soft arcs, a touch higher on the cheeky face's raised side (thicker on men)
                float lift = face == "cheeky" && s > 0 ? 0.018f * kx : 0f;
                Brow(b, rig, ex, eyeY + iry * 1.04f + 0.046f * kx + lift, s, AvatarColors.Shade(hair, 0.28f), kx * (rig.Male ? 1.35f : 1f), kx * (0.9f + 0.1f * rig.EyeScale));
            }
            // mouth
            float my = rig.HeadC.y - 0.215f * ky;
            Color lip = rig.Adult && !rig.Male ? Hex("#a3424f") : Hex("#7c3036");
            if (face == "bigsmile" || face == "happy") OpenMouth(b, rig, my + 0.006f * ky, (happy ? 0.1f : 0.112f) * kx, (happy ? 0.046f : 0.056f) * kx);
            else
            {
                float wdt = (face == "blush" ? 0.044f : 0.052f) * kx;
                float c = 0.014f * kx, d = 0.004f * kx, e = 0.01f * kx;
                Stroke(b, rig, new[] { new Vector2(-wdt, my + c), new Vector2(-wdt * 0.5f, my - d), new Vector2(0f, my - e), new Vector2(wdt * 0.5f, my - d), new Vector2(wdt, my + c) }, 0.0105f * kx * (rig.Adult && !rig.Male ? 1.3f : 1f), 0.004f * kx, Mat12.Skin(lip), 16);
                if (face == "cheeky")
                    Disc(b, rig, 0.018f * kx, my - 0.016f * kx, 0.017f * kx, 0.02f * kx, 0.0045f * kx, 0.006f * kx, Mat12.Gloss(Hex("#ec7a8c"), 0.5f), 4, 14, null);
            }
            if (face == "freckles")
            {
                Color fc = Color.Lerp(AvatarColors.Shade(skin, 0.3f), Hex("#a0623c"), 0.5f);
                float[] fx = { 0.2f, 0.235f, 0.27f, 0.215f, 0.255f, 0.19f };
                float[] fy = { -0.085f, -0.07f, -0.09f, -0.11f, -0.118f, -0.1f };
                for (int s = -1; s <= 1; s += 2)
                    for (int k = 0; k < fx.Length; k++) Disc(b, rig, s * fx[k] * kx, eyeY + fy[k] * ky, 0.0075f * kx, 0.0075f * kx, 0.003f * kx, 0f, Mat12.Skin(fc), 2, 8, null);
            }
            b.Rigid(from, head);
        }

        // ---------------------------------------------------------------- features

        /// <summary>A rounded disc on the face: centre (x, y), radii, lift off the skin, dome height. <paramref name="radius"/> (if any) shapes the edge by angle (stars).</summary>
        public static int Disc(Build12 b, Human12.Rig rig, float x, float y, float rx, float ry, float lift, float dome, Mat12 m, int rings, int segs, System.Func<float, float> radius, System.Func<float, float, Color32?> color = null)
        {
            int start = b.Count;
            int cols = segs + 1;
            for (int i = 0; i <= rings; i++)
            {
                float f = i / (float)rings;
                for (int j = 0; j <= segs; j++)
                {
                    float a = j / (float)segs * Mathf.PI * 2f;
                    float k = radius != null ? radius(a) : 1f;
                    float lx = Mathf.Cos(a) * f * k, ly = Mathf.Sin(a) * f * k;
                    Vector3 n;
                    Vector3 p = Surf(rig, x + lx * rx, y + ly * ry, lift + dome * (1f - f * f), out n);
                    Mat12 mm = m;
                    if (color != null) { Color32? c = color(lx, ly); if (c.HasValue) mm.C = c.Value; }
                    // tilt the normal with the dome's slope so the eye catches light like a lens
                    Vector3 tilt = new Vector3(lx, ly, 0f) * (dome > 0f ? dome * 9f : 0f);
                    b.Add(p, (n + tilt).normalized, mm, new Vector2(lx * rx, ly * ry));
                }
            }
            for (int i = 0; i < rings; i++)
                for (int j = 0; j < segs; j++)
                {
                    int v00 = start + i * cols + j, v01 = v00 + 1, v10 = v00 + cols, v11 = v10 + 1;
                    Vector3 o = Vector3.forward;
                    b.TriFacing(v00, v10, v11, o);
                    b.TriFacing(v00, v11, v01, o);
                }
            return start;
        }

        /// <summary>A soft stroke along points on the face (brows, mouths, lash lines, closed eyes): <paramref name="w"/> wide in the middle, tapering to round ends.</summary>
        public static int Stroke(Build12 b, Human12.Rig rig, Vector2[] pts, float w, float lift, Mat12 m, int n, float taper = 0.35f)
        {
            int start = b.Count;
            const int across = 4;
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n;
                float f = t * (pts.Length - 1);
                int k = Mathf.Min((int)f, pts.Length - 2);
                float u = f - k;
                Vector2 p0 = k > 0 ? pts[k - 1] : pts[0] * 2f - pts[1];
                Vector2 p3 = k + 2 < pts.Length ? pts[k + 2] : pts[pts.Length - 1] * 2f - pts[pts.Length - 2];
                Vector2 c = CR(p0, pts[k], pts[k + 1], p3, u);
                Vector2 c2 = CR(p0, pts[k], pts[k + 1], p3, Mathf.Min(1f, u + 0.02f)) - CR(p0, pts[k], pts[k + 1], p3, Mathf.Max(0f, u - 0.02f));
                Vector2 nrm = new Vector2(-c2.y, c2.x).normalized;
                float ww = w * 0.5f * Mathf.Lerp(taper, 1f, Mathf.Sin(t * Mathf.PI));
                for (int j = 0; j <= across; j++)
                {
                    float s = j / (float)across * 2f - 1f;
                    Vector3 sn;
                    Vector3 p = Surf(rig, c.x + nrm.x * ww * s, c.y + nrm.y * ww * s, lift + 0.003f * (1f - s * s), out sn);
                    Vector3 tilt = new Vector3(nrm.x, nrm.y, 0f) * (s * 0.35f);
                    b.Add(p, (sn + tilt).normalized, m, new Vector2(s * ww, t));
                }
            }
            int cols = across + 1;
            for (int i = 0; i < n; i++)
                for (int j = 0; j < across; j++)
                {
                    int v00 = start + i * cols + j, v01 = v00 + 1, v10 = v00 + cols, v11 = v10 + 1;
                    b.TriFacing(v00, v10, v11, Vector3.forward);
                    b.TriFacing(v00, v11, v01, Vector3.forward);
                }
            return start;
        }

        static Vector2 CR(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, float t)
        {
            float t2 = t * t, t3 = t2 * t;
            return 0.5f * ((2f * p1) + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
        }

        /// <summary>An open eye: dark iris with a warm lower crescent and a pupil, two catch-lights (up and to the same side on both eyes), an upper lash line. All of it writes a blink delta.
        /// 12.1: <paramref name="f"/> scales the 12.0 eye (iris 0.054 x 0.071); <paramref name="flick"/> gives the lash line its outer flick.</summary>
        static void OpenEye(Build12 b, Human12.Rig rig, float ex, float ey, bool starry, float f, bool flick)
        {
            float IrisRx = 0.054f * f, IrisRy = 0.071f * f;
            Color iris = Hex("#2a1a12"), warm = Hex("#8c5a32"), pupil = Hex("#0a0706");
            int from = b.Count;
            Disc(b, rig, ex, ey, IrisRx, IrisRy, 0.004f * f, 0.011f * f, Mat12.Gloss(iris, 0.9f), 7, 28, null, (lx, ly) =>
            {
                float f = Mathf.Sqrt(lx * lx + ly * ly);
                Color c = iris;
                c = Color.Lerp(c, warm, Kit12.Smooth(-0.05f, -0.75f, ly) * Kit12.Smooth(0.3f, 0.75f, f) * 0.85f);
                c = Color.Lerp(c, pupil, 1f - Kit12.Smooth(0.32f, 0.46f, f));
                return (Color32)c;
            });
            Mat12 white = Mat12.Glow(Color.white);
            if (starry)
                Disc(b, rig, ex + 0.012f * f, ey + 0.018f * f, 0.032f * f, 0.032f * f, 0.0168f * f, 0f, white, 3, 40, a => 0.45f + 0.55f * Mathf.Pow(Mathf.Abs(Mathf.Cos(a * 2.5f)), 3f));
            else
                Disc(b, rig, ex + 0.019f * f, ey + 0.026f * f, 0.017f * f, 0.019f * f, 0.0165f * f, 0.001f * f, white, 3, 16, null);
            Disc(b, rig, ex - 0.018f * f, ey - 0.03f * f, 0.0075f * f, 0.0075f * f, 0.0145f * f, 0.001f * f, white, 2, 10, null);
            // the upper lash line, a little thicker at the outer corner with a small flick
            float sgn = Mathf.Sign(ex);
            var lash = new Vector2[6];
            for (int i = 0; i < 5; i++)
            {
                float a = Mathf.Lerp(Mathf.PI * (sgn > 0 ? 0.93f : 0.07f), Mathf.PI * (sgn > 0 ? 0.12f : 0.88f), i / 4f);
                lash[i] = new Vector2(ex + Mathf.Cos(a) * IrisRx * 1.08f, ey + Mathf.Sin(a) * IrisRy * 1.04f);
            }
            lash[5] = lash[4] + (flick ? new Vector2(sgn * 0.02f, 0.008f) * f : new Vector2(sgn * 0.006f, -0.002f) * f);
            Stroke(b, rig, lash, 0.012f * f, 0.008f * f, Mat12.Gloss(Hex("#1b120e"), 0.5f), 18, 0.55f);
            // blink: everything of this eye closes onto a line a quarter of the way down
            float yc = ey - IrisRy * 0.25f;
            for (int i = from; i < b.Count; i++)
            {
                Vector3 p = b.P[i];
                float dy = p.y - ey;
                float ty = yc + dy * 0.08f;
                Vector3 n;
                Vector3 q = Surf(rig, p.x, ty, 0f, out n);
                float lift = Vector3.Dot(p - Raw(rig, p.x, p.y), n);
                b.Blink[i] = (q + n * lift) - p;
            }
            b.HasBlink = true;
        }

        /// <summary>A closed eye: a soft arc (a happy upturned arc on the happy face, a gently curved line for the wink).</summary>
        static void ClosedEye(Build12 b, Human12.Rig rig, float ex, float ey, bool happy, float f)
        {
            float w = 0.052f * f, k = f;
            Vector2[] pts = happy
                ? new[] { new Vector2(ex - w, ey - 0.012f * k), new Vector2(ex - w * 0.5f, ey + 0.012f * k), new Vector2(ex, ey + 0.02f * k), new Vector2(ex + w * 0.5f, ey + 0.012f * k), new Vector2(ex + w, ey - 0.012f * k) }
                : new[] { new Vector2(ex - w, ey + 0.002f * k), new Vector2(ex - w * 0.5f, ey - 0.012f * k), new Vector2(ex, ey - 0.016f * k), new Vector2(ex + w * 0.5f, ey - 0.012f * k), new Vector2(ex + w, ey + 0.002f * k) };
            Stroke(b, rig, pts, 0.014f * k, 0.006f * k, Mat12.Gloss(Hex("#1b120e"), 0.5f), 18);
        }

        /// <summary>A soft brow arc; <paramref name="th"/> scales its thickness and lift, <paramref name="len"/> its length (12.1).</summary>
        static void Brow(Build12 b, Human12.Rig rig, float ex, float y, int s, Color c, float th, float len)
        {
            float w = 0.05f * len, k = len;
            // inner end (toward the nose) a touch lower than the arch, outer end lower still
            Vector2[] pts = { new Vector2(ex - s * w, y - 0.008f * k), new Vector2(ex - s * w * 0.3f, y + 0.008f * k), new Vector2(ex + s * w * 0.4f, y + 0.007f * k), new Vector2(ex + s * w, y - 0.012f * k) };
            Stroke(b, rig, pts, 0.014f * th, 0.006f * th, Mat12.Hair(c), 14, 0.4f);
        }

        /// <summary>An open smile: a "D" of dark mouth with a pink tongue at the bottom and a soft upper lip line.</summary>
        static void OpenMouth(Build12 b, Human12.Rig rig, float y, float w, float h)
        {
            Color inside = Hex("#5a1f26"), tongue = Hex("#e77b8a");
            Disc(b, rig, 0f, y, w * 0.5f, h, 0.003f * w / 0.11f, 0f, Mat12.Gloss(inside, 0.55f), 5, 30, null, (lx, ly) => ly < -0.45f && Mathf.Abs(lx) < 0.6f ? (Color32?)tongue : null);
            // flatten the top half into a straight lip: move the disc's upper vertices down
            int n = 6 * 31;
            int start = b.Count - n;
            for (int i = start; i < b.Count; i++)
            {
                Vector3 p = b.P[i];
                if (p.y > y)
                {
                    Vector3 nn;
                    Vector3 q = Surf(rig, p.x, y + (p.y - y) * 0.12f, 0.003f * w / 0.11f, out nn);
                    b.P[i] = q;
                }
            }
        }
    }
}
