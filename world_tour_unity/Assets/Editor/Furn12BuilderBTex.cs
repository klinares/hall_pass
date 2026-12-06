// Stage 12.4 (FURNB): the small textures painted in code (no downloads): leaf, cactus skin, basket weave, keyboard keys, chalkboard, globe and the six posters.
// All under Assets/World/Art12/Home/Furniture/B/Textures, 256 px at most, DXT1 for WebGL (about 0.2 MB in the build together).
using System;
using System.IO;
using UnityEditor;
using UnityEngine;

public static partial class Furn12BuilderB
{
    // ---------------------------------------------------------------- 2D helpers

    static float Aa(float d, float px) { return Mathf.Clamp01(0.5f - d / px); }
    static Color Over(Color dst, Color src, float cov) { float a = Mathf.Clamp01(cov * src.a); return new Color(Mathf.Lerp(dst.r, src.r, a), Mathf.Lerp(dst.g, src.g, a), Mathf.Lerp(dst.b, src.b, a), 1f); }
    static Color Ca(string hex, float a) { Color c = H(hex); c.a = a; return c; }
    static float Sq(float v) { return v * v; }
    static float SdCircle(float x, float y, float cx, float cy, float r) { return Mathf.Sqrt(Sq(x - cx) + Sq(y - cy)) - r; }
    static float SdBox(float x, float y, float cx, float cy, float hx, float hy, float rad)
    {
        float qx = Mathf.Abs(x - cx) - hx + rad, qy = Mathf.Abs(y - cy) - hy + rad;
        return Mathf.Sqrt(Sq(Mathf.Max(qx, 0f)) + Sq(Mathf.Max(qy, 0f))) + Mathf.Min(Mathf.Max(qx, qy), 0f) - rad;
    }
    static float SdSeg(float x, float y, float ax, float ay, float bx, float by)
    {
        float pax = x - ax, pay = y - ay, bax = bx - ax, bay = by - ay;
        float h = Mathf.Clamp01((pax * bax + pay * bay) / Mathf.Max(1e-9f, bax * bax + bay * bay));
        return Mathf.Sqrt(Sq(pax - bax * h) + Sq(pay - bay * h));
    }
    static float SdEll(float x, float y, float cx, float cy, float rx, float ry)
    {
        return (Mathf.Sqrt(Sq((x - cx) / rx) + Sq((y - cy) / ry)) - 1f) * Mathf.Min(rx, ry);
    }
    static void Rot(ref float x, ref float y, float cx, float cy, float deg)
    {
        float a = deg * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a), dx = x - cx, dy = y - cy;
        x = dx * c - dy * s; y = dx * s + dy * c;
    }
    static float SdHeart(float px, float py)
    {
        px = Mathf.Abs(px);
        if (py + px > 1f) return Mathf.Sqrt(Sq(px - 0.25f) + Sq(py - 0.75f)) - Mathf.Sqrt(2f) / 4f;
        float t = 0.5f * Mathf.Max(px + py, 0f);
        float a = Sq(px) + Sq(py - 1f), b = Sq(px - t) + Sq(py - t);
        return Mathf.Sqrt(Mathf.Min(a, b)) * Mathf.Sign(px - py);
    }
    static float SdStar5(float px, float py, float r, float rf)
    {
        const float k1x = 0.809016994375f, k1y = -0.587785252292f, k2x = -k1x, k2y = k1y;
        px = Mathf.Abs(px);
        float d = k1x * px + k1y * py, m = 2f * Mathf.Max(d, 0f);
        px -= m * k1x; py -= m * k1y;
        d = k2x * px + k2y * py; m = 2f * Mathf.Max(d, 0f);
        px -= m * k2x; py -= m * k2y;
        px = Mathf.Abs(px); py -= r;
        float bax = rf * (-k1y), bay = rf * k1x - 1f;
        float h = Mathf.Clamp((px * bax + py * bay) / (bax * bax + bay * bay), 0f, r);
        float dx = px - bax * h, dy = py - bay * h;
        return Mathf.Sqrt(dx * dx + dy * dy) * Mathf.Sign(py * bax - px * bay);
    }
    static float Hash(int x, int y)
    {
        unchecked
        {
            uint h = (uint)(x * 374761393 + y * 668265263);
            h = (h ^ (h >> 13)) * 1274126177u;
            return ((h ^ (h >> 16)) & 0xFFFFFF) / (float)0x1000000;
        }
    }
    static float SmoothMin(float a, float b, float k) { float h = Mathf.Clamp01(0.5f + 0.5f * (b - a) / k); return Mathf.Lerp(b, a, h) - k * h * (1f - h); }

    // ---------------------------------------------------------------- writing

    static void PaintTex(string name, int w, int h, Func<float, float, Color> f, bool wrap, int ss = 2)
    {
        var px = new Color[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float r = 0, g = 0, b = 0;
                for (int sy = 0; sy < ss; sy++)
                    for (int sx = 0; sx < ss; sx++)
                    {
                        Color c = f((x + (sx + 0.5f) / ss) / w, (y + (sy + 0.5f) / ss) / h);
                        r += c.r; g += c.g; b += c.b;
                    }
                float k = 1f / (ss * ss);
                px[y * w + x] = new Color(r * k, g * k, b * k, 1f);
            }
        var t = new Texture2D(w, h, TextureFormat.RGBA32, false, false);
        t.SetPixels(px); t.Apply();
        string path = TexDir + "/" + name + ".png";
        File.WriteAllBytes(path, t.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(t);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        var ti = AssetImporter.GetAtPath(path) as TextureImporter;
        ti.textureType = TextureImporterType.Default; ti.sRGBTexture = true; ti.alphaSource = TextureImporterAlphaSource.None;
        ti.mipmapEnabled = true; ti.wrapMode = wrap ? TextureWrapMode.Repeat : TextureWrapMode.Clamp; ti.anisoLevel = 4;
        ti.maxTextureSize = 256; ti.textureCompression = TextureImporterCompression.Compressed; ti.crunchedCompression = false;
        ti.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = "WebGL", overridden = true, maxTextureSize = 256, format = TextureImporterFormat.DXT1, textureCompression = TextureImporterCompression.Compressed });
        ti.SaveAndReimport();
    }

    static void MakeTextures()
    {
        // leaf: u across, v along; near white (the material tints it): a bright midrib, side veins, darker edges
        PaintTex("f12b_leaf", 64, 128, (u, v) =>
        {
            float s = Mathf.Abs(u - 0.5f) * 2f;
            float val = Mathf.Lerp(0.98f, 0.8f, Mathf.Pow(s, 2.2f));
            val *= Mathf.Lerp(0.88f, 1f, v);
            float rib = Aa(Mathf.Abs(u - 0.5f) - 0.012f, 0.012f);
            float vein = Aa(Mathf.Abs(Mathf.Repeat(v - s * 0.26f, 0.14f) - 0.07f) - 0.006f, 0.012f) * (1f - s) * 0.5f;
            float w = Mathf.Clamp01(val + rib * 0.2f + vein * 0.18f);
            return new Color(w, Mathf.Clamp01(w * 1.0f), w * 0.97f, 1f);
        }, false, 1);
        // cactus skin: true green with cream spine clusters on a lattice
        PaintTex("f12b_cactus", 128, 128, (u, v) =>
        {
            Color body = Color.Lerp(H("#5f9f66"), H("#79b479"), 0.5f + 0.5f * Mathf.Sin(u * 62.8f));
            float cell = 1f / 6f;
            float ox = Mathf.Repeat(v / cell, 2f) >= 1f ? 0.5f : 0f;
            float gx = Mathf.Repeat(u / cell + ox, 1f) - 0.5f, gy = Mathf.Repeat(v / cell, 1f) - 0.5f;
            float d = Mathf.Sqrt(gx * gx + gy * gy) * cell;
            Color c = Over(body, Ca("#3f7a4e", 0.5f), Aa(d - 0.03f, 0.014f));
            c = Over(c, Ca("#fff6cf", 1f), Aa(d - 0.014f, 0.01f));
            return c;
        }, true, 1);
        // basket weave
        PaintTex("f12b_weave", 128, 128, (u, v) =>
        {
            int i = Mathf.FloorToInt(u * 8f), j = Mathf.FloorToInt(v * 8f);
            float fu = Mathf.Repeat(u * 8f, 1f), fv = Mathf.Repeat(v * 8f, 1f);
            bool horiz = ((i + j) & 1) == 0;
            float across = horiz ? fv : fu, along = horiz ? fu : fv;
            float val = 0.72f + 0.28f * Mathf.Sin(across * Mathf.PI);
            val *= 0.9f + 0.1f * Mathf.Sin(along * Mathf.PI);
            val *= 0.94f + 0.06f * Hash(i, j);
            return new Color(val, val * 0.97f, val * 0.92f, 1f);
        }, true, 1);
        // keyboard keys (front edge at the bottom): 29 white keys with fine gaps
        PaintTex("f12b_keys", 256, 64, (u, v) =>
        {
            float k = Mathf.Repeat(u * 29f, 1f);
            float gap = Aa(Mathf.Min(k, 1f - k) * (1f / 29f) - 0.0012f, 0.0016f);
            Color c = Color.Lerp(H("#fffdf7"), H("#e9e4d8"), Mathf.SmoothStep(0.4f, 1f, v) * 0.7f);
            c = Color.Lerp(c, H("#d9d3c6"), Mathf.SmoothStep(0.1f, 0f, v) * 0.5f);
            return Color.Lerp(H("#6f6a66"), c, gap);
        }, false, 1);
        PaintTex("f12b_chalk", 128, 256, PaintChalk, false, 2);
        PaintTex("f12b_globe", 256, 128, PaintGlobe, true, 2);
        PaintTex("f12b_poster_heart", 256, 192, PosterHeart, false, 2);
        PaintTex("f12b_poster_star", 256, 192, PosterStar, false, 2);
        PaintTex("f12b_poster_note", 256, 192, PosterNote, false, 2);
        PaintTex("f12b_poster_hills", 256, 192, PosterHills, false, 2);
        PaintTex("f12b_poster_guitar", 256, 192, PosterGuitar, false, 2);
        PaintTex("f12b_poster_map", 256, 192, PosterMap, false, 2);
        AssetDatabase.Refresh();
    }

    // ---------------------------------------------------------------- posters (4:3, y up, height 1)

    const float Asp = 4f / 3f, Px = 1f / 192f;

    static Color PosterHeart(float u, float v)
    {
        float x = (u - 0.5f) * Asp, y = v - 0.5f;
        Color c = Color.Lerp(H("#fcd3e1"), H("#f59bbd"), Mathf.Clamp01(0.5f - y));
        float cell = 0.11f, row = Mathf.Floor(y / cell + 100f);
        float gx = Mathf.Repeat(x / cell + 100f + (((int)row) & 1) * 0.5f, 1f) - 0.5f, gy = Mathf.Repeat(y / cell + 100f, 1f) - 0.5f;
        c = Over(c, Ca("#ffffff", 0.45f), Aa(Mathf.Sqrt(gx * gx + gy * gy) * cell - 0.016f, Px));
        float s = 0.64f;
        float ds = SdHeart((x - 0.012f) / s, (y + 0.30f + 0.02f) / s) * s;
        c = Over(c, Ca("#8a2a52", 0.30f), Aa(ds - 0.01f, 0.03f));
        float d = SdHeart(x / s, (y + 0.30f) / s) * s;
        Color hc = Color.Lerp(H("#d42e62"), H("#ff7aa0"), Mathf.Clamp01((y + 0.3f) / 0.72f));
        c = Over(c, hc, Aa(d, Px));
        c = Over(c, Ca("#9c1c48", 0.8f), Aa(Mathf.Abs(d + 0.012f) - 0.004f, Px));
        float hx = x, hy = y; Rot(ref hx, ref hy, -0.17f, 0.2f, 32f);
        c = Over(c, Ca("#ffffff", 0.75f), Aa(SdEll(hx, hy, 0f, 0f, 0.09f, 0.04f), Px));
        c = Over(c, Ca("#ffffff", 0.9f), Aa(SdHeart((x + 0.5f) / 0.12f, (y - 0.22f) / 0.12f) * 0.12f, Px));
        c = Over(c, Ca("#ffe28a", 1f), Aa(SdHeart((x - 0.52f) / 0.16f, (y + 0.28f) / 0.16f) * 0.16f, Px));
        c = Over(c, Ca("#ffffff", 0.9f), Aa(SdHeart((x + 0.46f) / 0.1f, (y + 0.3f) / 0.1f) * 0.1f, Px));
        float bd = Mathf.Abs(SdBox(x, y, 0, 0, Asp / 2f - 0.035f, 0.5f - 0.035f, 0.02f)) - 0.004f;
        return Over(c, Ca("#ffffff", 0.95f), Aa(bd, Px));
    }

    static Color PosterStar(float u, float v)
    {
        float x = (u - 0.5f) * Asp, y = v - 0.5f;
        Color c = Color.Lerp(H("#4a3a8f"), H("#1f2a5c"), Mathf.Clamp01(0.5f + y));
        int ix = Mathf.FloorToInt(x / 0.08f), iy = Mathf.FloorToInt(y / 0.08f);
        float hv = Hash(ix, iy);
        if (hv > 0.5f)
        {
            float cx = (ix + 0.2f + 0.6f * Hash(ix + 17, iy)) * 0.08f, cy = (iy + 0.2f + 0.6f * Hash(ix, iy + 31)) * 0.08f, r = 0.004f + 0.007f * Hash(ix + 5, iy + 9);
            float dx = Mathf.Abs(x - cx), dy = Mathf.Abs(y - cy);
            float tw = Mathf.Min(dx * 3f + dy, dx + dy * 3f) - r * 1.6f;
            c = Over(c, Ca("#fff4c8", 0.9f), Aa(tw, Px));
        }
        float sd = SdStar5(x, y + 0.03f, 0.34f, 0.5f);
        c = Over(c, Ca("#ffcf4a", 0.4f * Mathf.Exp(-Mathf.Max(sd, 0f) * 11f)), 1f);
        Color gc = Color.Lerp(H("#f39a1e"), H("#ffe985"), Mathf.Clamp01(0.5f + (y + 0.03f) * 1.3f));
        c = Over(c, gc, Aa(sd + 0.02f, Px));
        c = Over(c, Ca("#fff6c6", 0.65f), Aa(sd + 0.075f, 0.06f) * 0.6f);
        c = Over(c, Ca("#c97a12", 0.9f), Aa(Mathf.Abs(sd + 0.02f) - 0.005f, Px));
        return c;
    }

    static Color PosterNote(float u, float v)
    {
        float x = (u - 0.5f) * Asp, y = v - 0.5f;
        Color c = Color.Lerp(H("#a9ecd2"), H("#c9f6e4"), Mathf.Clamp01(0.5f + y));
        c = Over(c, Ca("#ffffff", 0.45f), Aa(SdCircle(x, y, 0f, 0.02f, 0.4f), Px));
        for (int i = 0; i < 5; i++) c = Over(c, Ca("#ffffff", 0.85f), Aa(Mathf.Abs(y - (-0.2f + i * 0.075f)) - 0.003f, Px));
        float[] hx = { -0.26f, 0.04f, 0.34f }, hy = { -0.13f, -0.02f, -0.1f };
        Color ink = H("#2b2a55");
        for (int i = 0; i < 3; i++)
        {
            float ex = x, ey = y; Rot(ref ex, ref ey, hx[i], hy[i], 22f);
            c = Over(c, ink, Aa(SdEll(ex, ey, 0f, 0f, 0.062f, 0.043f), Px));
            c = Over(c, ink, Aa(SdSeg(x, y, hx[i] + 0.058f, hy[i] + 0.01f, hx[i] + 0.058f, hy[i] + 0.4f) - 0.0065f, Px));
        }
        c = Over(c, ink, Aa(SdSeg(x, y, hx[0] + 0.058f, hy[0] + 0.4f, hx[1] + 0.058f, hy[1] + 0.4f) - 0.022f, Px));
        c = Over(c, ink, Aa(SdSeg(x, y, hx[1] + 0.058f, hy[1] + 0.4f, hx[2] + 0.058f, hy[2] + 0.4f) - 0.022f, Px));
        c = Over(c, Ca("#ff7aa8", 1f), Aa(SdCircle(x, y, -0.5f, 0.3f, 0.02f), Px));
        c = Over(c, Ca("#ffd23f", 1f), Aa(SdCircle(x, y, 0.52f, 0.28f, 0.025f), Px));
        c = Over(c, Ca("#ffffff", 1f), Aa(SdCircle(x, y, -0.44f, -0.33f, 0.018f), Px));
        float bd = Mathf.Abs(SdBox(x, y, 0, 0, Asp / 2f - 0.035f, 0.5f - 0.035f, 0.02f)) - 0.004f;
        return Over(c, Ca("#2b2a55", 0.7f), Aa(bd, Px));
    }

    static Color PosterHills(float u, float v)
    {
        float x = (u - 0.5f) * Asp, y = v - 0.5f;
        Color c = Color.Lerp(H("#fff0cc"), H("#82cdf4"), Mathf.Clamp01((y + 0.05f) / 0.55f));
        c = Over(c, Ca("#fff7c8", 0.55f), Aa(SdCircle(x, y, 0.3f, 0.2f, 0.17f), 0.06f));
        c = Over(c, H("#ffd23f"), Aa(SdCircle(x, y, 0.3f, 0.2f, 0.085f), Px));
        float[] cx = { -0.38f, -0.2f, 0.0f, -0.33f, 0.05f, 0.18f }, cy = { 0.3f, 0.34f, 0.3f, 0.28f, 0.39f, 0.36f }, cr = { 0.07f, 0.09f, 0.06f, 0.05f, 0.05f, 0.06f };
        for (int i = 0; i < 6; i++) c = Over(c, Ca("#ffffff", 0.95f), Aa(SdCircle(x, y, cx[i], cy[i], cr[i]), Px));
        c = Over(c, H("#a4d9a0"), Aa(y - (-0.04f + 0.07f * Mathf.Sin(x * 5f + 1f)), Px));
        float h2 = -0.15f + 0.09f * Mathf.Sin(x * 4f + 3f);
        c = Over(c, H("#60b56c"), Aa(y - h2, Px));
        float h3 = -0.29f + 0.08f * Mathf.Sin(x * 3f - 1f);
        // trees on the middle hill
        c = Over(c, H("#7b5230"), Aa(SdSeg(x, y, -0.38f, -0.08f, -0.38f, 0.02f) - 0.008f, Px) * (y < h2 + 0.12f ? 1f : 0f));
        c = Over(c, H("#2f8f4e"), Aa(SdCircle(x, y, -0.38f, 0.06f, 0.05f), Px));
        c = Over(c, H("#7b5230"), Aa(SdSeg(x, y, 0.36f, -0.1f, 0.36f, 0.0f) - 0.008f, Px));
        c = Over(c, H("#2f8f4e"), Aa(SdCircle(x, y, 0.36f, 0.05f, 0.045f), Px));
        c = Over(c, H("#3e9a59"), Aa(y - h3, Px));
        float pc = 0.08f * Mathf.Sin(y * 11f) - 0.02f;
        float pw = Mathf.Lerp(0.015f, 0.09f, Mathf.Clamp01((-y - 0.2f) / 0.3f));
        c = Over(c, H("#f3e1b0"), Aa(Mathf.Abs(x - pc) - pw, Px) * (y < h3 + 0.02f ? 1f : 0f) * (y > -0.5f ? 1f : 0f));
        float bd = Mathf.Abs(SdBox(x, y, 0, 0, Asp / 2f - 0.035f, 0.5f - 0.035f, 0.02f)) - 0.004f;
        return Over(c, Ca("#ffffff", 0.9f), Aa(bd, Px));
    }

    static Color PosterGuitar(float u, float v)
    {
        float x = (u - 0.5f) * Asp, y = v - 0.5f;
        Color c = Color.Lerp(H("#a39bf0"), H("#cbc5fb"), Mathf.Clamp01(0.5f + y));
        float ang = Mathf.Atan2(y, x);
        c = Over(c, Ca("#ffffff", 0.18f), Mathf.Sin(ang * 8f) > 0f ? 1f : 0f);
        float gx = x, gy = y; Rot(ref gx, ref gy, 0.0f, 0.0f, 32f);   // the guitar leans
        float body = SmoothMin(SdCircle(gx, gy, 0f, -0.17f, 0.2f), SdCircle(gx, gy, 0f, 0.0f, 0.145f), 0.1f);
        float neck = SdBox(gx, gy, 0f, 0.3f, 0.026f, 0.2f, 0.004f);
        float head = SdBox(gx, gy, 0f, 0.52f, 0.04f, 0.055f, 0.012f);
        // soft shadow, neck, head
        c = Over(c, Ca("#3d2f8a", 0.25f), Aa(body - 0.01f, 0.04f));
        c = Over(c, H("#5e3720"), Aa(neck, Px));
        for (int i = 0; i < 6; i++) c = Over(c, Ca("#d9d2c0", 0.9f), Aa(Mathf.Abs(gy - (0.15f + i * 0.055f)) - 0.0015f, Px) * (Mathf.Abs(gx) < 0.024f && gy < 0.48f ? 1f : 0f));
        c = Over(c, H("#3e2414"), Aa(head, Px));
        for (int i = 0; i < 3; i++) { c = Over(c, H("#f0d98a"), Aa(SdCircle(gx, gy, -0.05f, 0.5f + i * 0.02f, 0.008f), Px)); c = Over(c, H("#f0d98a"), Aa(SdCircle(gx, gy, 0.05f, 0.5f + i * 0.02f, 0.008f), Px)); }
        Color wood = Color.Lerp(H("#f2a554"), H("#d9772c"), Mathf.Clamp01(0.5f + (gx + gy * 0.4f) * 1.4f));
        c = Over(c, H("#6d3517"), Aa(body, Px));
        c = Over(c, wood, Aa(body + 0.014f, Px));
        c = Over(c, Ca("#ffffff", 0.22f), Aa(SdEll(gx, gy, -0.07f, -0.2f, 0.05f, 0.13f), 0.04f));
        c = Over(c, H("#2a1a12"), Aa(SdCircle(gx, gy, 0f, -0.08f, 0.05f), Px));
        c = Over(c, H("#e9c26b"), Aa(Mathf.Abs(SdCircle(gx, gy, 0f, -0.08f, 0.062f)) - 0.004f, Px));
        c = Over(c, H("#3e2414"), Aa(SdBox(gx, gy, 0f, -0.25f, 0.06f, 0.014f, 0.006f), Px));
        for (int i = 0; i < 6; i++) { float sx = -0.0125f + i * 0.005f; c = Over(c, Ca("#f4efe2", 0.95f), Aa(SdSeg(gx, gy, sx, 0.46f, sx, -0.25f) - 0.0013f, Px) * (gy > -0.25f ? 1f : 0f) * (SdCircle(gx, gy, 0f, -0.08f, 0.05f) > 0f || true ? 1f : 0f)); }
        float bd = Mathf.Abs(SdBox(x, y, 0, 0, Asp / 2f - 0.035f, 0.5f - 0.035f, 0.02f)) - 0.004f;
        return Over(c, Ca("#ffffff", 0.9f), Aa(bd, Px));
    }

    static Color PosterMap(float u, float v)
    {
        float x = (u - 0.5f) * Asp, y = v - 0.5f;
        Color c = Color.Lerp(H("#5cb2dc"), H("#7ccae9"), Mathf.Clamp01(0.5f + y * 0.8f));
        for (int i = -4; i <= 4; i++)
        {
            c = Over(c, Ca("#ffffff", 0.22f), Aa(Mathf.Abs(x - i * 0.15f) - 0.0015f, Px));
            c = Over(c, Ca("#ffffff", 0.22f), Aa(Mathf.Abs(y - i * 0.11f) - 0.0015f, Px));
        }
        float wob = 0.012f * Mathf.Sin(x * 41f + y * 29f) + 0.008f * Mathf.Sin(x * 17f - y * 23f);
        float[,] L = { { -0.42f, 0.12f, 0.2f, 0.15f }, { -0.3f, -0.17f, 0.09f, 0.2f }, { -0.02f, 0.18f, 0.09f, 0.13f }, { 0.04f, -0.08f, 0.1f, 0.19f },
            { 0.3f, 0.15f, 0.22f, 0.12f }, { 0.28f, 0.0f, 0.06f, 0.07f }, { 0.43f, -0.2f, 0.08f, 0.055f }, { -0.18f, 0.37f, 0.07f, 0.05f } };
        float land = 9f;
        for (int i = 0; i < L.GetLength(0); i++) land = Mathf.Min(land, SdEll(x, y, L[i, 0], L[i, 1], L[i, 2], L[i, 3]) + wob);
        c = Over(c, Ca("#fff1c0", 0.9f), Aa(land - 0.014f, Px));
        Color lc = Color.Lerp(H("#6fb869"), H("#c9c068"), Mathf.Clamp01(0.5f + 0.5f * Mathf.Sin(x * 13f + y * 9f)) * 0.55f);
        c = Over(c, lc, Aa(land + 0.0f, Px));
        // dotted route from the south-west to the east with an X at the end
        float best = 9f, along = 0f;
        Vector2 p0 = new Vector2(-0.33f, -0.1f), p1 = new Vector2(-0.05f, 0.3f), p2 = new Vector2(0.34f, 0.02f);
        for (int i = 0; i < 32; i++)
        {
            float t0 = i / 32f, t1 = (i + 1) / 32f;
            Vector2 a = Vector2.Lerp(Vector2.Lerp(p0, p1, t0), Vector2.Lerp(p1, p2, t0), t0), b = Vector2.Lerp(Vector2.Lerp(p0, p1, t1), Vector2.Lerp(p1, p2, t1), t1);
            float d = SdSeg(x, y, a.x, a.y, b.x, b.y);
            if (d < best) { best = d; along = t0; }
        }
        float dash = Mathf.Repeat(along * 26f, 1f) < 0.55f ? 1f : 0f;
        c = Over(c, H("#d93a3a"), Aa(best - 0.006f, Px) * dash);
        c = Over(c, H("#d93a3a"), Aa(Mathf.Min(SdSeg(x, y, 0.31f, 0.05f, 0.37f, -0.01f), SdSeg(x, y, 0.31f, -0.01f, 0.37f, 0.05f)) - 0.008f, Px));
        c = Over(c, H("#ffffff"), Aa(SdCircle(x, y, -0.33f, -0.1f, 0.016f), Px));
        c = Over(c, H("#d93a3a"), Aa(Mathf.Abs(SdCircle(x, y, -0.33f, -0.1f, 0.016f)) - 0.004f, Px));
        // compass rose
        float rx = Mathf.Abs(x - 0.5f), ry = Mathf.Abs(y + 0.29f);
        float star4 = (Mathf.Sqrt(rx) + Mathf.Sqrt(ry) - Mathf.Sqrt(0.075f)) * 0.07f;
        c = Over(c, Ca("#ffffff", 0.95f), Aa(star4, Px));
        c = Over(c, H("#d93a3a"), Aa(SdCircle(x, y, 0.5f, -0.29f, 0.01f), Px));
        // parchment border
        float bd = SdBox(x, y, 0, 0, Asp / 2f - 0.001f, 0.5f - 0.001f, 0.0f);
        c = Over(c, H("#f6e9c8"), Aa(-(bd + 0.045f), Px));
        c = Over(c, H("#9a6b3a"), Aa(Mathf.Abs(bd + 0.045f) - 0.0035f, Px));
        return c;
    }

    // ---------------------------------------------------------------- chalkboard (1:2) and globe (2:1)

    static Color PaintChalk(float u, float v)
    {
        float x = (u - 0.5f) * 0.5f, y = v - 0.5f, px = 1f / 256f;
        float smudge = 0.5f + 0.5f * Mathf.Sin(x * 23f + y * 9f) * Mathf.Sin(y * 17f - x * 11f);
        Color c = Color.Lerp(H("#26332f"), H("#33423d"), smudge * 0.7f);
        c = Over(c, Ca("#ffffff", 0.07f), Aa(Mathf.Abs(Mathf.Repeat(y * 6f + x * 2f, 1f) - 0.5f) - 0.3f, 0.2f) * 0.6f);
        Color ch = Ca("#f7f4ea", 0.92f);
        float cov = 0f;
        // dashed border
        float bd = Mathf.Abs(SdBox(x, y, 0, 0, 0.225f, 0.475f, 0.03f)) - 0.003f;
        cov = Mathf.Max(cov, Aa(bd, px) * (Mathf.Repeat(x * 40f + y * 40f, 1f) < 0.62f ? 1f : 0f));
        // title: pseudo-letters
        for (int i = 0; i < 7; i++)
        {
            float cx = -0.15f + i * 0.05f; int hv = (int)(Hash(i, 3) * 4f);
            float d = hv == 0 ? Mathf.Abs(SdCircle(x, y, cx, 0.36f, 0.017f)) : hv == 1 ? SdSeg(x, y, cx, 0.335f, cx, 0.395f) : hv == 2 ? Mathf.Min(SdSeg(x, y, cx - 0.015f, 0.335f, cx, 0.395f), SdSeg(x, y, cx, 0.395f, cx + 0.015f, 0.335f)) : Mathf.Abs(SdCircle(x, y, cx, 0.375f, 0.014f));
            cov = Mathf.Max(cov, Aa(d - 0.004f, px));
        }
        cov = Mathf.Max(cov, Aa(Mathf.Abs(y - (0.3f + 0.006f * Mathf.Sin(x * 70f))) - 0.0035f, px) * (Mathf.Abs(x) < 0.17f ? 1f : 0f));
        // coffee cup with steam
        cov = Mathf.Max(cov, Aa(Mathf.Abs(SdBox(x, y, -0.02f, 0.03f, 0.08f, 0.07f, 0.03f)) - 0.004f, px));
        cov = Mathf.Max(cov, Aa(Mathf.Abs(SdCircle(x, y, 0.085f, 0.04f, 0.034f)) - 0.004f, px) * (x > 0.055f ? 1f : 0f));
        cov = Mathf.Max(cov, Aa(Mathf.Abs(SdEll(x, y, -0.02f, -0.045f, 0.12f, 0.022f)) - 0.004f, px));
        for (int i = 0; i < 3; i++) cov = Mathf.Max(cov, Aa(Mathf.Abs(x - (-0.06f + i * 0.04f) - 0.012f * Mathf.Sin(y * 90f + i)) - 0.0035f, px) * (y > 0.11f && y < 0.2f ? 1f : 0f));
        // a star and a note
        cov = Mathf.Max(cov, Aa(Mathf.Abs(SdStar5(x + 0.14f, y - 0.2f + 0.03f, 0.04f, 0.5f)) - 0.003f, px));
        cov = Mathf.Max(cov, Aa(SdCircle(x, y, 0.11f, 0.2f, 0.013f), px));
        cov = Mathf.Max(cov, Aa(SdSeg(x, y, 0.123f, 0.2f, 0.123f, 0.255f) - 0.0035f, px));
        // price lines: a word-like dash run on the left, dots, a number on the right
        for (int r = 0; r < 3; r++)
        {
            float ly = -0.17f - r * 0.1f;
            for (int k = 0; k < 4; k++) { float s0 = -0.18f + k * 0.055f; cov = Mathf.Max(cov, Aa(SdSeg(x, y, s0, ly, s0 + 0.035f, ly + 0.012f * ((k + r) % 2 == 0 ? 1 : -1)) - 0.0045f, px)); }
            cov = Mathf.Max(cov, Aa(SdCircle(x, y, 0.05f + (Mathf.Repeat(x * 60f, 1f) < 0.5f ? 0f : 0f), ly, 0.0f) - 0.0f, px) * 0f);
            cov = Mathf.Max(cov, Aa(Mathf.Abs(y - ly) - 0.002f, px) * (Mathf.Repeat(x * 55f, 1f) < 0.35f && x > 0.04f && x < 0.12f ? 1f : 0f));
            cov = Mathf.Max(cov, Aa(Mathf.Abs(SdCircle(x, y, 0.165f, ly, 0.014f)) - 0.004f, px));
        }
        float grain = 0.72f + 0.28f * Hash(Mathf.FloorToInt(u * 128f), Mathf.FloorToInt(v * 256f));
        return Over(c, ch, cov * grain);
    }

    static Color PaintGlobe(float u, float v)
    {
        float lon = (u - 0.5f) * 360f, lat = (v - 0.5f) * 180f;
        Color c = Color.Lerp(H("#2f86c9"), H("#58bdea"), Mathf.Clamp01(1f - Mathf.Abs(lat) / 90f));
        float d = 99f;
        float[,] L = { { -100, 46, 36, 22 }, { -60, -14, 15, 30 }, { 18, 52, 26, 12 }, { 20, 4, 21, 31 }, { 90, 48, 48, 24 }, { 78, 22, 8, 11 }, { 134, -25, 18, 11 }, { -40, 72, 14, 9 }, { 110, 6, 14, 8 }, { -150, 62, 10, 8 } };
        float wob = 3.4f * Mathf.Sin(lon * 0.37f + lat * 0.21f) + 2.2f * Mathf.Sin(lon * 0.15f - lat * 0.41f);
        for (int i = 0; i < L.GetLength(0); i++)
            d = Mathf.Min(d, (Mathf.Sqrt(Sq((lon - L[i, 0]) / L[i, 2]) + Sq((lat - L[i, 1]) / L[i, 3])) - 1f) * Mathf.Min(L[i, 2], L[i, 3]) + wob);
        float px = 1.4f;
        Color land = Color.Lerp(H("#69b565"), H("#cdbf6a"), Mathf.Clamp01(0.5f + 0.5f * Mathf.Sin(lon * 0.09f + lat * 0.12f) + (Mathf.Abs(lat - 22f) < 8f ? 0.25f : 0f)));
        c = Over(c, Ca("#e9f6ff", 0.7f), Aa(d - 2.2f, px));
        c = Over(c, land, Aa(d, px));
        c = Over(c, Ca("#ffffff", 1f), Aa(-(lat + 76f), px));
        c = Over(c, Ca("#ffffff", 1f), Aa(lat - 80f, px));
        float gl = Mathf.Min(Mathf.Abs(Mathf.Repeat(lon + 15f, 30f) - 15f), Mathf.Abs(Mathf.Repeat(lat + 15f, 30f) - 15f));
        return Over(c, Ca("#ffffff", 0.2f), Aa(gl - 0.35f, px));
    }
}
