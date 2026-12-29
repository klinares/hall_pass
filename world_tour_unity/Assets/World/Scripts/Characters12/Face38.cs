using System.Collections.Generic;
using UnityEngine;

namespace WorldTour.World.Characters12
{
    /// <summary>PEOPLE38: eyes with whites, a large iris and lids, fuller brows, a nose with a tip and a shadow, lips and teeth. Same head, same catalogue faces, same blink.</summary>
    public static partial class Face12
    {
        static Color Mix38(Color a, Color b, float t) { Color c = Color.Lerp(a, b, t); c.a = 1f; return c; }

        static void Features38(Build12 b, Human12.Rig rig, Color skin, Color hair, string face, float eyeX, float eyeY, float f, Color blushC)
        {
            float kx = rig.HeadR.x / 0.41f, ky = rig.HeadR.y / 0.385f;
            Color shade = Mix38(skin, Hex("#6e2f22"), 0.3f);
            // nose: a soft ridge, a small round tip and the shadow under it
            Vector3 nn;
            float noseY = eyeY - (rig.Adult ? 0.128f : 0.108f) * ky;
            Vector3 np = Surf(rig, 0f, noseY, 0.006f * kx, out nn);
            s_R.Clear();
            Kit12.Ellipsoid(s_R, np, nn, Vector3.right, (rig.Adult ? 0.042f : 0.032f) * kx, 0.033f * kx, 0.027f * kx, Mat12.Skin(Mix38(skin, blushC, 0.1f)), 8);
            Kit12.Sweep(b, s_R, 12);
            if (rig.Adult)
            {
            Vector3 bp = Surf(rig, 0f, noseY + 0.05f * ky, -0.013f * kx, out nn);
            s_R.Clear();
            Kit12.Ellipsoid(s_R, bp, Vector3.up, Vector3.right, 0.06f * ky, 0.017f * kx, (rig.Adult ? 0.024f : 0.016f) * kx, Mat12.Skin(skin), 7);
            Kit12.Sweep(b, s_R, 10);
            }
            Stroke(b, rig, new[] { new Vector2(-0.03f * kx, noseY - 0.024f * kx), new Vector2(0f, noseY - 0.035f * kx), new Vector2(0.03f * kx, noseY - 0.024f * kx) }, 0.01f * kx, 0.002f * kx, Mat12.Skin(shade), 8);

            bool happy = face == "happy";
            for (int s = -1; s <= 1; s += 2)
            {
                float ex = s * eyeX * 1.02f;
                bool closed = happy || (face == "wink" && s > 0);
                if (closed) { ClosedEye(b, rig, ex, eyeY, happy, f * 1.2f); }
                else Eye38(b, rig, ex, eyeY, s, face == "starry", f * (rig.Adult ? 0.9f : 1f), skin, hair, !rig.Male);
                float lift = face == "cheeky" && s > 0 ? 0.024f * kx : 0f;
                Brow38(b, rig, ex, eyeY + (rig.Adult ? 0.098f : 0.116f) * f + lift, s, Mix38(hair, Hex("#1b120e"), 0.2f), kx * (rig.Male ? 1.4f : 1f), kx * (0.9f + 0.1f * rig.EyeScale), happy || face == "bigsmile");
            }

            // mouth
            float my = rig.HeadC.y - 0.218f * ky;
            Color lip = rig.Adult && !rig.Male ? Hex("#a3424f") : Mix38(skin, Hex("#8a2f3a"), 0.7f);
            Color lower = Mix38(skin, Hex("#e0616f"), rig.Male ? 0.25f : 0.45f);
            if (face == "bigsmile" || face == "happy")
            {
                float w = (happy ? 0.112f : 0.128f) * kx, h = (happy ? 0.052f : 0.064f) * kx;
                OpenMouth(b, rig, my + 0.012f * ky, w, h);
                Stroke(b, rig, new[] { new Vector2(-w * 0.4f, my + 0.004f * ky), new Vector2(0f, my + 0.001f * ky), new Vector2(w * 0.4f, my + 0.004f * ky) }, h * 0.3f, 0.0065f * kx, Mat12.Gloss(Hex("#fbf6ee"), 0.6f), 10, 0.55f);
                Stroke(b, rig, new[] { new Vector2(-w * 0.56f, my + 0.022f * ky), new Vector2(-w * 0.3f, my + 0.012f * ky), new Vector2(0f, my + 0.01f * ky), new Vector2(w * 0.3f, my + 0.012f * ky), new Vector2(w * 0.56f, my + 0.022f * ky) }, 0.009f * kx, 0.008f * kx, Mat12.Skin(lip), 14);
                Stroke(b, rig, new[] { new Vector2(-w * 0.28f, my + 0.012f * ky - h), new Vector2(0f, my + 0.004f * ky - h), new Vector2(w * 0.28f, my + 0.012f * ky - h) }, 0.012f * kx, 0.004f * kx, Mat12.Skin(lower), 8);
            }
            else
            {
                float wdt = (face == "blush" ? 0.054f : 0.068f) * kx;
                float c = 0.022f * kx, d = 0.004f * kx, e = 0.01f * kx;
                Stroke(b, rig, new[] { new Vector2(-wdt, my + c), new Vector2(-wdt * 0.55f, my - d), new Vector2(0f, my - e), new Vector2(wdt * 0.55f, my - d), new Vector2(wdt, my + c) }, 0.0125f * kx * (rig.Adult && !rig.Male ? 1.3f : 1f), 0.005f * kx, Mat12.Skin(lip), 18, 0.3f);
                Stroke(b, rig, new[] { new Vector2(-wdt * 0.52f, my - 0.019f * kx), new Vector2(0f, my - 0.026f * kx), new Vector2(wdt * 0.52f, my - 0.019f * kx) }, 0.015f * kx, 0.003f * kx, Mat12.Skin(lower), 10, 0.2f);
                if (face == "cheeky")
                    Disc(b, rig, 0.02f * kx, my - 0.02f * kx, 0.019f * kx, 0.022f * kx, 0.0065f * kx, 0.006f * kx, Mat12.Gloss(Hex("#ec7a8c"), 0.5f), 3, 12, null);
            }
            if (face == "freckles")
            {
                Color fc = Color.Lerp(WorldTour.World.Wardrobe.AvatarColors.Shade(skin, 0.3f), Hex("#a0623c"), 0.5f);
                float[] fx = { 0.2f, 0.235f, 0.27f, 0.215f, 0.255f, 0.19f };
                float[] fy = { -0.095f, -0.08f, -0.1f, -0.12f, -0.128f, -0.11f };
                for (int s = -1; s <= 1; s += 2)
                    for (int k = 0; k < fx.Length; k++) Disc(b, rig, s * fx[k] * kx, eyeY + fy[k] * ky, 0.0075f * kx, 0.0075f * kx, 0.003f * kx, 0f, Mat12.Skin(fc), 1, 8, null);
            }
        }

        /// <summary>The almond of an open eye: flatter on top, the outer corner a little higher.</summary>
        static Vector2 Almond38(float ex, float ey, int s, float rx, float ry, float a)
        {
            float cx = Mathf.Cos(a), sy = Mathf.Sin(a);
            float x = ex + cx * rx, out01 = cx * s;
            float y = ey + sy * ry * (sy > 0f ? 0.94f : 1f) + out01 * ry * 0.1f;
            return new Vector2(x, y);
        }

        static void Eye38(Build12 b, Human12.Rig rig, float ex, float ey, int s, bool starry, float f, Color skin, Color hair, bool flick)
        {
            float rx = 0.07f * f, ry = 0.064f * f, irx = 0.047f * f, iry = 0.057f * f;
            Color iris = Hex("#3b2214"), warm = Hex("#a06a38"), pupil = Hex("#0a0706"), white = Hex("#f7f3ee"), rimC = Hex("#22130c");
            int from = b.Count;
            // the white, shaded under the upper lid (the disc's edge is the almond)
            Disc(b, rig, ex, ey, rx, ry, 0.0045f * f, 0.004f * f, Mat12.Gloss(white, 0.6f), 4, 24,
                 a => { float sa = Mathf.Sin(a); return sa > 0f ? 0.94f : 1f; },
                 (lx, ly) => (Color32)Color.Lerp(white, Hex("#b9b2c2"), Kit12.Smooth(0.25f, 0.9f, ly) * 0.8f));
            for (int i = from; i < b.Count; i++)   // the outer corner lifts
            {
                Vector3 q = b.P[i];
                Vector3 nn;
                float lift = Vector3.Dot(q - Raw(rig, q.x, q.y), Vector3.forward);
                float ny = q.y + (q.x - ex) * s / rx * ry * 0.1f;
                b.P[i] = Surf(rig, q.x, ny, Mathf.Max(0f, lift), out nn);
            }
            // the iris and pupil, a little toward the nose and low, so the upper lid covers its top
            Disc(b, rig, ex - s * 0.004f * f, ey - 0.004f * f, irx, iry, 0.0105f * f, 0.0055f * f, Mat12.Gloss(iris, 0.9f), 5, 24, null, (lx, ly) =>
            {
                float d = Mathf.Sqrt(lx * lx + ly * ly);
                Color c = Color.Lerp(iris, warm, Kit12.Smooth(0.05f, -0.75f, ly) * Kit12.Smooth(0.3f, 0.7f, d));
                c = Color.Lerp(c, pupil, 1f - Kit12.Smooth(0.4f, 0.56f, d));
                c = Color.Lerp(c, rimC, Kit12.Smooth(0.78f, 0.96f, d));
                return (Color32)c;
            });
            Mat12 glow = Mat12.Glow(Color.white);
            float cxx = ex - s * 0.004f * f;
            if (starry)
                Disc(b, rig, cxx + 0.014f * f, ey + 0.016f * f, 0.028f * f, 0.028f * f, 0.019f * f, 0f, glow, 2, 40, a => 0.45f + 0.55f * Mathf.Pow(Mathf.Abs(Mathf.Cos(a * 2.5f)), 3f));
            else
                Disc(b, rig, cxx + 0.017f * f, ey + 0.018f * f, 0.0155f * f, 0.017f * f, 0.0188f * f, 0f, glow, 2, 12, null);
            Disc(b, rig, cxx - 0.018f * f, ey - 0.027f * f, 0.0075f * f, 0.0075f * f, 0.0175f * f, 0f, glow, 1, 8, null);
            int eyeEnd = b.Count;
            // the upper lid and lashes: a heavy line over the almond, a flick at the outer corner
            var up = new Vector2[6];
            for (int i = 0; i < 5; i++) up[i] = Almond38(ex, ey, s, rx * 1.03f, ry * 1.03f, Mathf.Lerp(s > 0 ? Mathf.PI * 0.97f : Mathf.PI * 0.03f, s > 0 ? Mathf.PI * 0.08f : Mathf.PI * 0.92f, i / 4f));
            up[5] = up[4] + (flick ? new Vector2(s * 0.026f, 0.01f) * f : new Vector2(s * 0.008f, -0.006f) * f);
            Stroke(b, rig, up, (flick ? 0.019f : 0.014f) * f, 0.0125f * f, Mat12.Gloss(Hex("#1b100c"), 0.45f), 18, 0.45f);
            // the lower lid, fine and only along the outer two thirds
            var low = new Vector2[4];
            for (int i = 0; i < 4; i++) low[i] = Almond38(ex, ey, s, rx, ry, Mathf.Lerp(s > 0 ? Mathf.PI * 1.45f : Mathf.PI * 1.55f, s > 0 ? Mathf.PI * 1.96f : Mathf.PI * 1.04f, i / 3f));
            Stroke(b, rig, low, 0.006f * f, 0.008f * f, Mat12.Skin(Mix38(skin, Hex("#4a2018"), 0.55f)), 9, 0.3f);
            // the lid's fold above
            var fold = new Vector2[4];
            for (int i = 0; i < 4; i++) fold[i] = Almond38(ex, ey, s, rx * 1.06f, ry * 1.34f, Mathf.Lerp(s > 0 ? Mathf.PI * 0.8f : Mathf.PI * 0.2f, s > 0 ? Mathf.PI * 0.22f : Mathf.PI * 0.78f, i / 3f));
            Stroke(b, rig, fold, 0.0065f * f, 0.002f * f, Mat12.Skin(Mix38(skin, Hex("#7a3428"), 0.28f)), 9, 0.2f);
            // blink: the white and iris sink under the skin, the lids come together on a line low in the eye
            float yc = ey - ry * 0.3f;
            for (int i = from; i < b.Count; i++)
            {
                Vector3 p = b.P[i];
                float dy = p.y - ey;
                float ty = yc + dy * 0.08f;
                Vector3 n;
                Vector3 q = Surf(rig, p.x, ty, 0f, out n);
                float lift = i < eyeEnd ? -0.012f * f : Vector3.Dot(p - Raw(rig, p.x, p.y), n);
                b.Blink[i] = (q + n * lift) - p;
            }
            b.HasBlink = true;
        }

        /// <summary>A brow with some weight at the inner end, arched higher when she beams.</summary>
        static void Brow38(Build12 b, Human12.Rig rig, float ex, float y, int s, Color c, float th, float len, bool raised)
        {
            float w = 0.062f * len, k = len, up = raised ? 0.008f : 0f;
            Vector2[] pts = { new Vector2(ex - s * w, y - 0.012f * k), new Vector2(ex - s * w * 0.3f, y + (0.007f + up) * k), new Vector2(ex + s * w * 0.45f, y + (0.009f + up) * k), new Vector2(ex + s * w * 1.08f, y - 0.014f * k) };
            Stroke(b, rig, pts, 0.022f * th, 0.006f * th, Mat12.Hair(c), 12, 0.3f);
        }
    }
}
