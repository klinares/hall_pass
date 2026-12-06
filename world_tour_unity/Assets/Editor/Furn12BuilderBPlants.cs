// Stage 12.4 (FURNB): plants (7), posters (6) and Bellatrix's things (5).
using System;
using System.Collections.Generic;
using UnityEngine;

public static partial class Furn12BuilderB
{
    static Vector2 V2(float x, float y) { return new Vector2(x, y); }
    static float Rn(System.Random r, float a, float b) { return a + (float)r.NextDouble() * (b - a); }

    static void Basis(Vector3 axis, out Vector3 a1, out Vector3 a2)
    {
        axis.Normalize();
        Vector3 t = Mathf.Abs(axis.y) < 0.95f ? Vector3.up : Vector3.right;
        a1 = Vector3.Cross(t, axis).normalized; a2 = Vector3.Cross(axis, a1).normalized;
    }

    /// <summary>A small flower head: n cupped petals round an axis, with a centre ball.</summary>
    static void Bloom(Pc p, Material pm, Material cm, Vector3 c, Vector3 axis, float r, int n, float cup = 0.45f, float lift = 0.35f, float yaw = 0f, int nv = 3)
    {
        axis.Normalize();
        Vector3 a1, a2; Basis(axis, out a1, out a2);
        float wid = r * Mathf.Clamp(5.5f / n, 0.34f, 0.85f);
        for (int i = 0; i < n; i++)
        {
            float az = yaw + i * Mathf.PI * 2f / n;
            Vector3 dir = (a1 * Mathf.Cos(az) + a2 * Mathf.Sin(az)) * Mathf.Cos(lift) + axis * Mathf.Sin(lift);
            p.Leaf(pm, c, dir, axis, r, wid, 0.12f, cup, 3, nv, 0.6f);
        }
        p.Ball(cm, c + axis * r * 0.12f, r * 0.55f, 8);
    }

    /// <summary>Leaves lying on an ellipsoid like shingles (a bush or the crown of a tree).</summary>
    static void LeafShell(Pc p, Vector3 c, Vector3 radii, int n, float len, float wid, Material[] mats, System.Random r, float minY = -0.2f)
    {
        float inc = Mathf.PI * (3f - Mathf.Sqrt(5f));
        for (int i = 0; i < n; i++)
        {
            float yy = Mathf.Lerp(minY, 1f, (i + 0.5f) / n);
            float rr = Mathf.Sqrt(Mathf.Max(0f, 1f - yy * yy)), phi = i * inc;
            Vector3 d = new Vector3(rr * Mathf.Cos(phi), yy, rr * Mathf.Sin(phi));
            Vector3 nrm = new Vector3(d.x / radii.x, d.y / radii.y, d.z / radii.z).normalized;
            Vector3 down = Vector3.down - nrm * Vector3.Dot(Vector3.down, nrm);
            if (down.magnitude < 0.25f) down = Vector3.Cross(nrm, Vector3.right);
            Vector3 fwd = Quaternion.AngleAxis(Rn(r, -55f, 55f), nrm) * down.normalized;
            Vector3 pos = c + Vector3.Scale(d, radii) * 0.985f - fwd * len * 0.25f;
            float k = Rn(r, 0.85f, 1.15f);
            p.Leaf(mats[r.Next(mats.Length)], pos, fwd, nrm, len * k, wid * k, 0.2f, 0.25f, 3, 4);
        }
    }

    /// <summary>A round pot (lathe) with a soil top, standing on y = 0.</summary>
    static void PotLathe(Pc p, Material pot, Material soil, float rTop, float rBot, float h)
    {
        var prof = new[]
        {
            V2(0, 0), V2(rBot * 0.88f, 0), V2(rBot, 0.012f), V2(Mathf.Lerp(rBot, rTop, 0.6f), h * 0.55f), V2(rTop - 0.004f, h - 0.04f), V2(rTop + 0.014f, h - 0.026f),
            V2(rTop + 0.014f, h), V2(rTop - 0.012f, h), V2(rTop - 0.02f, h - 0.05f), V2(0, h - 0.05f),
        };
        p.Lathe(pot, Vector3.zero, prof, 24);
        p.Lathe(soil, Vector3.zero, new[] { V2(rTop - 0.02f, h - 0.05f), V2(rTop - 0.035f, h - 0.034f), V2(rTop * 0.5f, h - 0.026f), V2(0, h - 0.02f) }, 20);
    }

    static void RegisterPlants()
    {
        Make["cactus"] = Cactus; Make["cactus_small"] = CactusSmall; Make["cactus_tiny"] = CactusTiny; Make["bush"] = Bush; Make["tree"] = Tree; Make["fern"] = Fern; Make["flowers"] = Flowers;
    }

    static void Cactus(Pc p)
    {
        p.ContactSize = V2(0.52f, 0.52f);
        PotLathe(p, mTerra, mSoil, 0.2f, 0.145f, 0.24f);
        p.Tube(mCactus, new[] { V(0, 0.2f, 0), V(0.004f, 0.45f, 0.002f), V(-0.004f, 0.72f, 0f), V(0, 0.9f, 0) }, t => Mathf.Lerp(0.105f, 0.085f, t * t), 20, 5, 8, 0.07f, true, false);
        p.Tube(mCactus, new[] { V(-0.07f, 0.42f, 0), V(-0.15f, 0.46f, 0), V(-0.185f, 0.56f, 0), V(-0.185f, 0.72f, 0) }, t => Mathf.Lerp(0.05f, 0.043f, t), 14, 4, 6, 0.07f, true, false);
        p.Tube(mCactus, new[] { V(0.07f, 0.52f, 0), V(0.14f, 0.55f, 0), V(0.18f, 0.64f, 0), V(0.18f, 0.78f, 0) }, t => Mathf.Lerp(0.05f, 0.043f, t), 14, 4, 6, 0.07f, true, false);
        Bloom(p, mPetalPink, mFlowerCenter, V(0, 0.98f, 0), Vector3.up, 0.075f, 7, 0.5f, 0.45f, 0f);
        Bloom(p, mPetalCoral, mFlowerCenter, V(-0.185f, 0.8f, 0), Vector3.up, 0.04f, 5, 0.5f, 0.45f, 0.3f);
    }

    static void CactusSmall(Pc p)
    {
        p.ContactSize = V2(0.5f, 0.5f);
        PotLathe(p, mCeramicSky, mSoil, 0.16f, 0.11f, 0.16f);
        p.Tube(mCactus, new[] { V(0, 0.19f, 0), V(0, 0.29f, 0), V(0, 0.34f, 0) }, t => 0.15f * Mathf.Pow(Mathf.Sin(Mathf.PI * (0.25f + 0.5f * t)), 0.5f), 22, 5, 10, 0.09f, true, true);
        for (int i = 0; i < 5; i++)
        {
            float a = i * Mathf.PI * 2f / 5f + 0.3f;
            Bloom(p, i % 2 == 0 ? mPetalPink : mPetalYellow, mFlowerCenter, V(Mathf.Cos(a) * 0.06f, 0.455f, Mathf.Sin(a) * 0.06f), V(Mathf.Cos(a) * 0.3f, 1f, Mathf.Sin(a) * 0.3f), 0.04f, 5, 0.45f, 0.4f, a);
        }
    }

    static void CactusTiny(Pc p)
    {
        p.ContactSize = V2(0.5f, 0.5f);
        PotLathe(p, mCeramicMint, mSoil, 0.14f, 0.1f, 0.15f);
        p.BallR(mCactusPad, V(0, 0.28f, 0), Quaternion.identity, V(0.21f, 0.27f, 0.065f), 16);
        p.BallR(mCactusPad, V(-0.07f, 0.45f, 0), Quaternion.Euler(0, 0, 24), V(0.15f, 0.19f, 0.055f), 14);
        p.BallR(mCactusPad, V(0.075f, 0.43f, 0), Quaternion.Euler(0, 0, -26), V(0.14f, 0.18f, 0.055f), 14);
        p.Ball(mFruit, V(-0.095f, 0.555f, -0.012f), 0.045f, 8);
        p.Ball(mFruit, V(0.1f, 0.53f, -0.012f), 0.04f, 8);
        Bloom(p, mPetalYellow, mFlowerCenter, V(0.0f, 0.4f, -0.04f), V(0, 0.4f, -1f), 0.035f, 5, 0.4f, 0.4f);
    }

    static void Bush(Pc p)
    {
        p.ContactSize = V2(1.04f, 1.04f);
        PotLathe(p, mTerraDark, mSoil, 0.34f, 0.27f, 0.24f);
        var r = new System.Random(4);
        Vector3 c = V(0, 0.56f, 0), radii = V(0.37f, 0.33f, 0.37f);
        int s = p.B.VertexCount;
        p.Ball(mLeafC, c, V(0.7f, 0.6f, 0.7f), 14);
        p.B.Lumps(s, 0.03f, 6f, 1.7f);
        LeafShell(p, c, radii, 125, 0.18f, 0.095f, new[] { mLeafA, mLeafB, mLeafD, mLeafA }, r, -0.15f);
        // blossoms
        for (int i = 0; i < 9; i++)
        {
            float yy = Rn(r, 0.05f, 0.95f), ph = i * 2.4f + 0.5f, rr = Mathf.Sqrt(1f - yy * yy);
            Vector3 d = new Vector3(rr * Mathf.Cos(ph), yy, rr * Mathf.Sin(ph));
            Vector3 pos = c + Vector3.Scale(d, radii) * 1.02f;
            Bloom(p, i % 3 == 0 ? mPetalWhite : mPetalPink, mFlowerCenter, pos, d, 0.05f, 5, 0.5f, 0.4f, i);
        }
    }

    static void Tree(Pc p)
    {
        p.ContactSize = V2(0.95f, 0.95f);
        PotLathe(p, mTerra, mSoil, 0.36f, 0.26f, 0.42f);
        p.Tube(mBark, new[] { V(0, 0.36f, 0), V(0.025f, 0.9f, 0.01f), V(-0.03f, 1.4f, -0.02f), V(0, 1.85f, 0) }, t => 0.055f + 0.05f * (1f - t) + 0.08f * Mathf.Exp(-t * 18f), 14, 5, 0, 0f, true, false);
        p.Tube(mBark, new[] { V(-0.01f, 1.45f, 0), V(-0.2f, 1.75f, 0.04f), V(-0.3f, 2.0f, 0.08f) }, t => Mathf.Lerp(0.04f, 0.022f, t), 8, 4, 0, 0f, true, false);
        p.Tube(mBark, new[] { V(-0.01f, 1.5f, 0), V(0.2f, 1.8f, -0.05f), V(0.3f, 2.05f, -0.1f) }, t => Mathf.Lerp(0.04f, 0.022f, t), 8, 4, 0, 0f, true, false);
        var r = new System.Random(9);
        var mats = new[] { mLeafA, mLeafB, mLeafC, mLeafD };
        Vector3[] cs = { V(0, 2.25f, 0), V(-0.3f, 2.0f, 0.1f), V(0.3f, 2.05f, -0.1f), V(0.03f, 2.62f, 0.02f) };
        float[] rs = { 0.6f, 0.4f, 0.4f, 0.38f };
        for (int i = 0; i < 4; i++)
        {
            int s = p.B.VertexCount;
            p.Ball(mLeafC, cs[i], rs[i] * 2f * 0.94f, 14);
            p.B.Lumps(s, 0.035f, 5f, i * 2.3f);
            LeafShell(p, cs[i], V(rs[i], rs[i] * 0.92f, rs[i]), i == 0 ? 52 : 34, 0.2f, 0.11f, mats, r, i == 0 ? -0.6f : -0.3f);
        }
        for (int i = 0; i < 6; i++)
        {
            float a = i * 1.1f; Vector3 pos = cs[0] + V(Mathf.Cos(a) * 0.5f, -0.28f + (i % 3) * 0.2f, Mathf.Sin(a) * 0.5f - 0.1f);
            p.Ball(mFruit, pos, 0.085f, 8);
        }
    }

    static void Fern(Pc p)
    {
        p.ContactSize = V2(0.52f, 0.52f);
        PotLathe(p, mCeramicMint, mSoil, 0.17f, 0.12f, 0.25f);
        var r = new System.Random(21);
        int F = 11;
        for (int f = 0; f < F; f++)
        {
            float az = f * Mathf.PI * 2f / F + Rn(r, -0.2f, 0.2f), D = Rn(r, 0.13f, 0.19f), Hf = Rn(r, 0.22f, 0.4f);
            Vector3 rad = new Vector3(Mathf.Cos(az), 0, Mathf.Sin(az)), sideDir = new Vector3(-Mathf.Sin(az), 0, Mathf.Cos(az));
            Func<float, Vector3> C = t => V(0, 0.23f, 0) + rad * (D * t) + Vector3.up * (Hf * (2.0f * t - 1.0f * t * t));
            p.Tube(mStem, new[] { C(0), C(0.33f), C(0.66f), C(1f) }, t => 0.0065f * (1f - 0.7f * t), 5, 3, 0, 0f, true, false);
            int K = 8;
            for (int k = 0; k <= K; k++)
            {
                float t = 0.14f + 0.86f * k / K;
                Vector3 pt = C(t), tan = (C(Mathf.Min(1f, t + 0.02f)) - C(Mathf.Max(0f, t - 0.02f))).normalized;
                float ll = 0.062f * (1f - 0.6f * t) + 0.018f;
                Material m = (f + k) % 2 == 0 ? mLeafA : mLeafB;
                if (k == K) { p.Leaf(m, pt, tan, Vector3.up, ll * 1.1f, ll * 0.5f, 0.1f, 0.15f, 2, 3); continue; }
                for (int s = -1; s <= 1; s += 2)
                    p.Leaf(m, pt, (sideDir * s * 0.8f + tan * 0.6f).normalized, Vector3.up, ll, ll * 0.45f, 0.12f, 0.15f, 2, 3);
            }
        }
    }

    static void Flowers(Pc p)
    {
        p.ContactSize = V2(0.5f, 0.5f);
        PotLathe(p, mCeramicWhite, mSoil, 0.16f, 0.115f, 0.25f);
        p.Torus(mCeramicSky, Matrix4x4.Translate(V(0, 0.13f, 0)), 0.14f, 0.012f, 24, 6);
        var r = new System.Random(33);
        for (int i = 0; i < 7; i++)
        {
            float a = i * Mathf.PI * 2f / 7f + 0.4f, d0 = 0.05f, d1 = Rn(r, 0.08f, 0.15f), h1 = 0.5f + (i % 3) * 0.08f + Rn(r, 0f, 0.03f);
            if (i == 6) { d1 = 0.02f; h1 = 0.72f; }
            Vector3 b = V(Mathf.Cos(a) * d0, 0.22f, Mathf.Sin(a) * d0), top = V(Mathf.Cos(a) * d1, h1, Mathf.Sin(a) * d1);
            Vector3 mid = Vector3.Lerp(b, top, 0.55f) + V(Mathf.Cos(a + 1.2f) * 0.02f, 0, Mathf.Sin(a + 1.2f) * 0.02f);
            p.Tube(mStem, new[] { b, mid, top }, t => 0.008f, 6, 4, 0, 0f, false, false);
            Vector3 axis = (top - mid).normalized + V(0, 0.5f, 0);
            int kind = i % 3;
            if (kind == 0) Bloom(p, mPetalWhite, mLacquerSun, top, axis, 0.085f, 10, 0.1f, 0.25f, a, 3);
            else if (kind == 1) Bloom(p, mPetalPink, mFlowerCenter, top, axis, 0.08f, 6, 0.85f, 0.7f, a, 4);
            else Bloom(p, mPetalYellow, mFlowerCenter, top, axis, 0.085f, 8, 0.2f, 0.3f, a, 3);
        }
        for (int i = 0; i < 6; i++)
        {
            float a = i * Mathf.PI * 2f / 6f + 0.2f;
            p.Leaf(i % 2 == 0 ? mLeafA : mLeafB, V(Mathf.Cos(a) * 0.05f, 0.22f, Mathf.Sin(a) * 0.05f), V(Mathf.Cos(a) * 0.6f, 0.7f, Mathf.Sin(a) * 0.6f), Vector3.up, 0.22f, 0.05f, 0.35f, 0.2f, 3, 5);
        }
    }

    // ================================================================ posters

    static void RegisterPosters()
    {
        Make["poster_heart"] = p => Poster(p, mWhiteLacq, mPoster[0]);
        Make["poster_star"] = p => Poster(p, mGold, mPoster[1]);
        Make["poster_note"] = p => Poster(p, mWoodPale, mPoster[2]);
        Make["poster_hills"] = p => Poster(p, mWoodDark, mPoster[3]);
        Make["poster_guitar"] = p => Poster(p, mInk, mPoster[4]);
        Make["poster_map"] = p => Poster(p, mWood, mPoster[5]);
    }

    /// <summary>A framed print on the wall plane (z = +0.25 is the wall), 1.35 x 1.05 m, its middle 1.62 m up, the picture a 4:3 painted texture behind a cream mat.</summary>
    static void Poster(Pc p, Material frame, Material art)
    {
        const float zc = 0.25f, W = 1.35f, Hh = 1.05f, cy = 1.62f, bw = 0.075f, depth = 0.05f;
        float fz = zc - depth / 2f;
        p.Box(mPaperCream, V(0, cy, zc - 0.012f), V(W - 0.02f, Hh - 0.02f, 0.024f), 0.004f, 1);
        p.Box(frame, V(0, cy + Hh / 2f - bw / 2f, fz), V(W, bw, depth), 0.018f, 2);
        p.Box(frame, V(0, cy - Hh / 2f + bw / 2f, fz), V(W, bw, depth), 0.018f, 2);
        p.Box(frame, V(-(W / 2f - bw / 2f), cy, fz), V(bw, Hh - 2f * bw, depth), 0.018f, 2);
        p.Box(frame, V(W / 2f - bw / 2f, cy, fz), V(bw, Hh - 2f * bw, depth), 0.018f, 2);
        float iw = W - 2f * bw - 0.002f, ih = Hh - 2f * bw - 0.002f, mz = zc - 0.036f;
        p.Face(mPaperCream, V(-iw / 2f, cy - ih / 2f, mz), V(iw / 2f, cy - ih / 2f, mz), V(iw / 2f, cy + ih / 2f, mz), V(-iw / 2f, cy + ih / 2f, mz), V(0, 0, -1));
        float aw = 1.06f, ah = aw * 0.75f, az = zc - 0.038f;
        p.Face(art, V(-aw / 2f, cy - ah / 2f, az), V(aw / 2f, cy - ah / 2f, az), V(aw / 2f, cy + ah / 2f, az), V(-aw / 2f, cy + ah / 2f, az), V(0, 0, -1));
    }

    // ================================================================ Bellatrix's things

    static void RegisterRiff()
    {
        Make["riff_bed"] = RiffBed; Make["riff_cushion"] = RiffCushion; Make["riff_house"] = RiffHouse; Make["riff_bowls"] = RiffBowls; Make["riff_toys"] = RiffToys;
    }

    static void Bone(Pc p, Material m, Vector3 c, float yaw, float len, float th)
    {
        var rot = Quaternion.Euler(0, yaw, 0);
        p.Box(m, c, V(len, th, th), th * 0.45f, 2, rot);
        foreach (float sx in new[] { -1f, 1f })
            foreach (float sz in new[] { -1f, 1f })
                p.Ball(m, c + rot * V(sx * len * 0.5f, 0, sz * th * 0.5f), th * 1.15f, 8);
    }

    static void RiffBed(Pc p)
    {
        p.ContactSize = V2(1.08f, 1.08f);
        p.Torus(mFabricRose, Matrix4x4.Translate(V(0, 0.135f, 0)), 0.325f, 0.13f, 30, 12);
        p.Lathe(mFabricCream, Vector3.zero, new[] { V2(0, 0.03f), V2(0.3f, 0.03f), V2(0.33f, 0.07f), V2(0.3f, 0.11f), V2(0.15f, 0.1f), V2(0, 0.09f) }, 24);
        p.Torus(mFabricPink, Matrix4x4.Translate(V(0, 0.07f, 0)), 0.32f, 0.012f, 30, 6);
        Bone(p, mWhitePlastic, V(0.04f, 0.125f, -0.04f), 28f, 0.22f, 0.045f);
        p.Ball(mFabricPink, V(-0.1f, 0.12f, 0.06f), 0.05f, 8);
    }

    static void RiffCushion(Pc p)
    {
        p.ContactSize = V2(1.04f, 1.04f);
        const float hw = 0.42f, baseY = 0.13f;
        Func<float, float, float> th = (u, v) =>
        {
            float sx = Mathf.Abs(2f * u - 1f), sz = Mathf.Abs(2f * v - 1f);
            float g = (1f - Mathf.Pow(sx, 2.6f)) * (1f - Mathf.Pow(sz, 2.6f));
            return 0.115f * Mathf.Sqrt(Mathf.Max(0f, g));
        };
        p.Surf(mFabricYellow, 17, 17, (u, v) =>
        {
            float x = (2f * u - 1f) * hw, z = (2f * v - 1f) * hw;
            return V(x, baseY + th(u, v) - 0.04f * Mathf.Exp(-(x * x + z * z) / 0.012f), z);
        }, true, (u, v) => new Vector2(u * 0.84f / 0.5f, v * 0.84f / 0.5f));
        p.Surf(mFabricYellow, 17, 17, (u, v) => V((2f * u - 1f) * hw, baseY - th(u, v), (2f * v - 1f) * hw), false, (u, v) => new Vector2(u * 0.84f / 0.5f, v * 0.84f / 0.5f));
        var loop = new List<Vector3>();
        float q = hw + 0.003f, k = 0.1f;
        loop.Add(V(-q + k, baseY, -q)); loop.Add(V(q - k, baseY, -q)); loop.Add(V(q, baseY, -q + k)); loop.Add(V(q, baseY, q - k));
        loop.Add(V(q - k, baseY, q)); loop.Add(V(-q + k, baseY, q)); loop.Add(V(-q, baseY, q - k)); loop.Add(V(-q, baseY, -q + k));
        p.Tube(mFabricPink, loop, t => 0.014f, 8, 4, 0, 0f, false, false, true, Vector3.up);
        foreach (float sx in new[] { -1f, 1f })
            foreach (float sz in new[] { -1f, 1f })
            {
                p.Ball(mLacquerHot, V(sx * (hw + 0.02f), baseY - 0.005f, sz * (hw + 0.02f)), 0.07f, 8);
                p.Cyl(mLacquerHot, V(sx * (hw + 0.02f), baseY - 0.005f - 0.03f, sz * (hw + 0.02f)), 0.012f, 0.05f, 6, 0.004f);
            }
        p.Ball(mFabricPink, V(0, baseY + th(0.5f, 0.5f) - 0.04f + 0.012f, 0), 0.055f, 8);
    }

    static void RiffHouse(Pc p)
    {
        p.ContactSize = V2(1.5f, 1.5f);
        const float bw = 1.2f, bh = 0.78f, plinth = 0.07f;
        p.Box(mWoodDark, V(0, plinth / 2f, 0), V(1.3f, plinth, 1.3f), 0.02f, 2);
        p.Box(mSiding, V(0, plinth + bh / 2f - 0.02f, 0), V(bw, bh, bw), 0.02f, 2);
        float wallTop = plinth + bh - 0.02f, rise = 0.37f, half = 0.6f;
        // gable ends
        foreach (float sz in new[] { -1f, 1f })
            p.Extrude(mSiding, Matrix4x4.Translate(V(0, wallTop, sz * (bw / 2f - 0.05f))), new[] { V2(-half, 0), V2(half, 0), V2(0, rise) }, 0.1f);
        float alpha = Mathf.Atan2(rise, half + 0.04f) * Mathf.Rad2Deg;
        float L = (half + 0.07f) / Mathf.Cos(alpha * Mathf.Deg2Rad);
        Vector3 ridge = V(0, wallTop + rise + 0.035f, 0);
        foreach (float sx in new[] { -1f, 1f })
        {
            Vector3 cen = ridge + V(-sx * (L / 2f) * Mathf.Cos(alpha * Mathf.Deg2Rad), -(L / 2f) * Mathf.Sin(alpha * Mathf.Deg2Rad), 0);
            p.Box(mShingle, Matrix4x4.TRS(cen, Quaternion.Euler(0, 0, sx * alpha), Vector3.one), V(L, 0.05f, 1.38f), 0.02f, 2);
        }
        p.Box(mLacquerHot, ridge + V(0, 0.03f, 0), V(0.1f, 0.06f, 1.4f), 0.028f, 2);
        // arched door: a frame arch with a dark arch proud of it
        Func<float, float, Vector2[]> arch = (w, h) =>
        {
            var l = new List<Vector2>(); float r = w / 2f;
            l.Add(V2(-r, 0)); l.Add(V2(r, 0));
            for (int i = 0; i <= 8; i++) { float a = Mathf.PI * i / 8f; l.Add(V2(Mathf.Cos(a) * r, h - r + Mathf.Sin(a) * r)); }
            return l.ToArray();
        };
        Vector3 fz = V(0, plinth, -bw / 2f - 0.012f);
        p.Extrude(mLacquerHot, Matrix4x4.Translate(fz), arch(0.56f, 0.64f), 0.03f);
        p.Extrude(mInk, Matrix4x4.Translate(fz + V(0, 0, -0.012f)), arch(0.42f, 0.56f), 0.03f);
        // bone sign above the door and a round step mat
        Bone(p, mWhitePlastic, V(0, wallTop + 0.2f, -bw / 2f - 0.03f), 0f, 0.26f, 0.06f);
        p.Box(mLacquerSun, V(0, 0.012f, -0.68f), V(0.5f, 0.024f, 0.13f), 0.011f, 1);
        // little window with a flower box on the side wall
        p.Box(mWoodPale, V(-bw / 2f - 0.012f, 0.5f, 0.1f), V(0.03f, 0.26f, 0.26f), 0.012f, 1);
        p.Box(mCeramicSky, V(-bw / 2f - 0.02f, 0.5f, 0.1f), V(0.02f, 0.2f, 0.2f), 0.008f, 1);
    }

    static void RiffBowls(Pc p)
    {
        p.ContactSize = V2(0.52f, 0.36f);
        p.Box(mLacquerSky, V(0, 0.01f, 0), V(0.48f, 0.02f, 0.32f), 0.01f, 2);
        // bowl A: hot ceramic with kibble
        var bowl0 = new[] { V2(0, 0), V2(0.05f, 0), V2(0.07f, 0.015f), V2(0.105f, 0.07f), V2(0.108f, 0.09f), V2(0.098f, 0.092f), V2(0.09f, 0.07f), V2(0.05f, 0.04f), V2(0, 0.036f) };
        var bowl = new Vector2[bowl0.Length]; for (int i = 0; i < bowl0.Length; i++) bowl[i] = V2(bowl0[i].x, bowl0[i].y * 1.5f);   // taller bowls (catalogue height)
        p.Lathe(mCeramicHot, V(-0.115f, 0.02f, 0f), bowl, 22);
        int s = p.B.VertexCount;
        p.Ball(mFabricBrown, V(-0.115f, 0.09f, 0f), V(0.17f, 0.12f, 0.17f), 12);
        p.B.Lumps(s, 0.012f, 70f, 2.2f);
        // bowl B: steel with water
        p.Lathe(mChrome, V(0.115f, 0.02f, 0f), bowl, 22);
        p.Lathe(mWater, V(0.115f, 0.02f, 0f), new[] { V2(0.088f, 0.093f), V2(0.05f, 0.0935f), V2(0, 0.094f) }, 20);
        p.Torus(mLacquerHot, Matrix4x4.Translate(V(0.115f, 0.022f, 0f)), 0.088f, 0.006f, 22, 6);
    }

    static void RiffToys(Pc p)
    {
        p.ContactSize = V2(0.5f, 0.5f);
        var prof = new[] { V2(0, 0), V2(0.15f, 0), V2(0.18f, 0.02f), V2(0.2f, 0.1f), V2(0.215f, 0.2f), V2(0.205f, 0.205f), V2(0.19f, 0.19f), V2(0.17f, 0.04f), V2(0, 0.03f) };
        p.Lathe(mBasket, Vector3.zero, prof, 24);
        p.Torus(mBasket, Matrix4x4.Translate(V(0, 0.2f, 0)), 0.21f, 0.014f, 24, 6);
        // plush bear, ball, tennis ball, bone and a knotted rope
        p.Ball(mFabricBrown, V(0.02f, 0.26f, 0.06f), 0.19f, 12);
        p.Ball(mFabricBrown, V(0.02f, 0.4f, 0.04f), 0.14f, 12);
        p.Ball(mFabricBrown, V(-0.04f, 0.47f, 0.04f), 0.055f, 8);
        p.Ball(mFabricBrown, V(0.08f, 0.47f, 0.04f), 0.055f, 8);
        p.Ball(mFabricCream, V(0.02f, 0.385f, -0.03f), V(0.07f, 0.05f, 0.04f), 8);
        p.Ball(mInk, V(0.02f, 0.395f, -0.05f), 0.02f, 6);
        p.Ball(mLacquerHot, V(-0.1f, 0.27f, -0.04f), 0.15f, 12);
        p.Ball(mLacquerSun, V(0.12f, 0.25f, -0.05f), 0.12f, 12);
        Bone(p, mWhitePlastic, V(0.0f, 0.215f, -0.15f), 12f, 0.2f, 0.045f);
        p.Tube(mRope, new[] { V(-0.15f, 0.1f, -0.12f), V(-0.2f, 0.22f, -0.15f), V(-0.2f, 0.12f, -0.21f), V(-0.14f, 0.04f, -0.22f) }, t => 0.016f, 8, 4, 0, 0f, true, false);
        p.Ball(mRope, V(-0.14f, 0.04f, -0.22f), 0.05f, 8);
    }
}
