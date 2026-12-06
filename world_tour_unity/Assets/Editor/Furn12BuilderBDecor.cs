// Stage 12.4 (FURNB): decor (9) and stage lights (5).
using System;
using System.Collections.Generic;
using UnityEngine;

public static partial class Furn12BuilderB
{
    static void Rod(Pc p, Material m, Vector3 a, Vector3 b, float r, int seg = 6) { p.Tube(m, new[] { a, b }, t => r, seg, 2, 0, 0f, false, false); }

    static void Tripod(Pc p, Material m, Vector3 top, float foot, float r, float yaw0 = 90f)
    {
        for (int i = 0; i < 3; i++)
        {
            float a = (yaw0 + i * 120f) * Mathf.Deg2Rad;
            Rod(p, m, top, V(top.x + Mathf.Cos(a) * foot, r + 0.002f, top.z + Mathf.Sin(a) * foot), r, 5);
        }
    }

    static void RegisterDecor()
    {
        Make["jar_big"] = JarBig; Make["jar_small"] = JarSmall; Make["menu"] = ChalkBoard; Make["globe"] = Globe; Make["trophy"] = Trophy;
        Make["speaker"] = Speaker; Make["keys"] = Keys88; Make["drums"] = Drums; Make["tank"] = Tank;
    }

    static void JarBig(Pc p)
    {
        p.ContactSize = V2(0.52f, 0.52f);
        var r = new System.Random(5);
        var placed = new List<Vector3>();
        for (int tries = 0; tries < 900 && placed.Count < 44; tries++)
        {
            float a = Rn(r, 0f, 6.283f), d = Mathf.Sqrt(Rn(r, 0f, 1f)) * 0.135f, y = Rn(r, 0.045f, 0.5f);
            Vector3 c = V(Mathf.Cos(a) * d, y, Mathf.Sin(a) * d);
            bool ok = true;
            foreach (var q in placed) if ((q - c).sqrMagnitude < 0.058f * 0.058f) { ok = false; break; }
            if (ok) placed.Add(c);
        }
        for (int i = 0; i < placed.Count; i++) p.Ball(mCandy[(i * 7 + (int)(placed[i].y * 100f)) % 6], placed[i], 0.062f, 6);
        p.Lathe(mGlass, Vector3.zero, new[] { V2(0, 0.0f), V2(0.15f, 0.0f), V2(0.185f, 0.03f), V2(0.2f, 0.12f), V2(0.2f, 0.55f), V2(0.185f, 0.68f), V2(0.13f, 0.76f), V2(0.12f, 0.84f), V2(0.135f, 0.86f), V2(0.135f, 0.885f), V2(0.115f, 0.885f) }, 28);
        p.Lathe(mWood, Vector3.zero, new[] { V2(0, 0.86f), V2(0.118f, 0.86f), V2(0.13f, 0.89f), V2(0.13f, 0.935f), V2(0.1f, 0.945f), V2(0, 0.95f) }, 22);
        p.Ball(mLacquerHot, V(0, 0.965f, 0), 0.075f, 10);
        p.Torus(mLacquerHot, Matrix4x4.Translate(V(0, 0.79f, 0)), 0.128f, 0.011f, 22, 6);
        p.Box(mPaperCream, V(0, 0.31f, -0.2f), V(0.17f, 0.13f, 0.012f), 0.005f, 1);
        p.Ball(mLacquerHot, V(0, 0.31f, -0.21f), 0.05f, 8);
    }

    static void JarSmall(Pc p)
    {
        p.ContactSize = V2(0.5f, 0.5f);
        var r = new System.Random(8);
        var placed = new List<Vector3>();
        for (int tries = 0; tries < 900 && placed.Count < 21; tries++)
        {
            float a = Rn(r, 0f, 6.283f), d = Mathf.Sqrt(Rn(r, 0f, 1f)) * 0.095f, y = Rn(r, 0.045f, 0.36f);
            Vector3 c = V(Mathf.Cos(a) * d, y, Mathf.Sin(a) * d);
            bool ok = true;
            foreach (var q in placed) if ((q - c).sqrMagnitude < 0.072f * 0.072f) { ok = false; break; }
            if (ok) placed.Add(c);
        }
        for (int i = 0; i < placed.Count; i++) p.Ball(mMarble[i % 5], placed[i], 0.07f, 8);
        p.Lathe(mGlass, Vector3.zero, new[] { V2(0, 0), V2(0.12f, 0), V2(0.15f, 0.03f), V2(0.16f, 0.34f), V2(0.15f, 0.4f), V2(0.11f, 0.45f), V2(0.105f, 0.5f), V2(0.115f, 0.51f), V2(0.115f, 0.525f), V2(0.1f, 0.525f) }, 26);
        p.Lathe(mCeramicMint, Vector3.zero, new[] { V2(0, 0.505f), V2(0.115f, 0.505f), V2(0.127f, 0.53f), V2(0.115f, 0.565f), V2(0.05f, 0.58f), V2(0, 0.582f) }, 22);
        p.Ball(mLacquerHot, V(0, 0.61f, 0), 0.075f, 10);
    }

    static void ChalkBoard(Pc p)
    {
        p.ContactSize = V2(0.5f, 0.42f);
        const float len = 1.2f, wd = 0.46f, th = 0.04f, lean = 7.9f;
        Matrix4x4 F = Matrix4x4.TRS(V(0, 0.62f, -0.08f), Quaternion.Euler(lean, 0, 0), Vector3.one);
        Matrix4x4 Bk = Matrix4x4.TRS(V(0, 0.62f, 0.08f), Quaternion.Euler(-lean, 0, 0), Vector3.one);
        p.Box(mWood, F * Matrix4x4.Translate(V(0, len / 2f - 0.03f, 0)), V(wd, 0.06f, th), 0.016f, 2);
        p.Box(mWood, F * Matrix4x4.Translate(V(0, -len / 2f + 0.03f, 0)), V(wd, 0.06f, th), 0.016f, 2);
        p.Box(mWood, F * Matrix4x4.Translate(V(-wd / 2f + 0.03f, 0, 0)), V(0.06f, len - 0.1f, th), 0.016f, 2);
        p.Box(mWood, F * Matrix4x4.Translate(V(wd / 2f - 0.03f, 0, 0)), V(0.06f, len - 0.1f, th), 0.016f, 2);
        p.Box(mInk, F * Matrix4x4.Translate(V(0, 0, 0.012f)), V(wd - 0.1f, len - 0.1f, 0.01f), 0.003f, 1);
        p.FaceM(mChalk, F, V(0, 0, -0.0215f), wd - 0.12f, len - 0.12f);
        p.Box(mWood, F * Matrix4x4.Translate(V(0, -len / 2f + 0.05f, -0.045f)), V(0.4f, 0.025f, 0.07f), 0.01f, 2);
        p.Box(mWhitePlastic, F * Matrix4x4.Translate(V(-0.08f, -len / 2f + 0.07f, -0.05f)), V(0.05f, 0.012f, 0.012f), 0.005f, 1);
        p.Box(mLacquerHot, F * Matrix4x4.Translate(V(0.0f, -len / 2f + 0.07f, -0.055f)), V(0.045f, 0.012f, 0.012f), 0.005f, 1);
        p.Box(mWoodDark, Bk, V(wd, len, 0.03f), 0.014f, 2);
        p.Box(mWoodDark, Bk * Matrix4x4.Translate(V(0, 0, -0.02f)), V(wd - 0.08f, len - 0.08f, 0.012f), 0.005f, 1);
        p.Cyl(mBrass, V(wd / 2f, 0.62f + len / 2f * Mathf.Cos(lean * Mathf.Deg2Rad) + 0.005f, 0f), 0.016f, wd, 10, 0.004f, Quaternion.Euler(0, 0, 90f));
    }

    static void Globe(Pc p)
    {
        p.ContactSize = V2(0.5f, 0.5f);
        p.Lathe(mWoodDark, Vector3.zero, new[] { V2(0, 0), V2(0.17f, 0), V2(0.185f, 0.016f), V2(0.17f, 0.04f), V2(0.07f, 0.065f), V2(0.04f, 0.13f), V2(0.034f, 0.45f), V2(0.05f, 0.47f), V2(0, 0.47f) }, 24);
        Vector3 c = V(0, 0.72f, 0);
        const float tilt = 23.5f;
        Vector3 axis = V(-Mathf.Sin(tilt * Mathf.Deg2Rad), Mathf.Cos(tilt * Mathf.Deg2Rad), 0f);
        int s = p.B.VertexCount;
        p.BallR(mGlobe, c, Quaternion.Euler(0, 0, tilt), V(0.42f, 0.42f, 0.42f), 28);
        p.B.FitUV(s, new Rect(0, 0, 1, 1));
        p.Torus(mBrass, Matrix4x4.TRS(c, Quaternion.Euler(90f, 0, 0), Vector3.one), 0.232f, 0.009f, 36, 8);
        Rod(p, mBrass, c - axis * 0.245f, c + axis * 0.245f, 0.007f, 8);
        p.Ball(mBrass, c + axis * 0.245f, 0.03f, 8);
        p.Ball(mBrass, c - V(0, 0.232f, 0), 0.05f, 8);
        p.Cyl(mBrass, V(0, 0.05f, 0), 0.05f, 0.018f, 14, 0.006f);
    }

    static void Trophy(Pc p)
    {
        p.ContactSize = V2(0.46f, 0.46f);
        p.Box(mWoodDark, V(0, 0.027f, 0), V(0.3f, 0.054f, 0.3f), 0.014f, 2);
        p.Box(mBrass, V(0, 0.072f, 0), V(0.2f, 0.036f, 0.2f), 0.012f, 2);
        p.Box(mGold, V(0, 0.028f, -0.152f), V(0.13f, 0.03f, 0.01f), 0.004f, 1);
        float y0 = 0.09f, k = 1.3f;
        var cup = new[] { V2(0, 0), V2(0.075f, 0), V2(0.08f, 0.02f * k), V2(0.04f, 0.045f * k), V2(0.026f, 0.09f * k), V2(0.042f, 0.115f * k), V2(0.03f, 0.14f * k), V2(0.036f, 0.17f * k), V2(0.08f, 0.2f * k),
            V2(0.13f, 0.27f * k), V2(0.155f, 0.37f * k), V2(0.158f, 0.5f * k), V2(0.15f, 0.52f * k), V2(0.135f, 0.52f * k), V2(0.128f, 0.5f * k), V2(0.0f, 0.38f * k) };
        
        p.Lathe(mGold, V(0, y0, 0), cup, 28);
        foreach (float sx in new[] { -1f, 1f })
            p.Tube(mGold, new[] { V(sx * 0.14f, y0 + 0.4f * k, 0), V(sx * 0.215f, y0 + 0.43f * k, 0), V(sx * 0.23f, y0 + 0.34f * k, 0), V(sx * 0.15f, y0 + 0.2f * k, 0) }, t => 0.015f, 8, 4, 0, 0f, true, false);
        p.Ball(mGold, V(0, y0 + 0.31f * k, -0.14f), 0.03f, 8);
    }

    static void Speaker(Pc p)
    {
        p.ContactSize = V2(0.52f, 0.5f);
        foreach (float sx in new[] { -1f, 1f })
            foreach (float sz in new[] { -1f, 1f }) p.Cyl(mRubber, V(sx * 0.16f, 0, sz * 0.14f), 0.035f, 0.04f, 10, 0.012f);
        p.Box(mNavy, V(0, 0.58f, 0), V(0.42f, 1.08f, 0.38f), 0.045f, 3);
        p.Box(mWood, V(0, 1.135f, 0), V(0.44f, 0.03f, 0.4f), 0.014f, 2);
        p.Box(mGrille, V(0, 0.58f, -0.192f), V(0.36f, 0.98f, 0.012f), 0.006f, 1);
        Matrix4x4 W = Matrix4x4.TRS(V(0, 0.38f, -0.2f), Quaternion.Euler(-90f, 0, 0), Vector3.one);
        p.Torus(mBlack, W, 0.118f, 0.014f, 28, 6);
        p.Torus(mChrome, W * Matrix4x4.Translate(V(0, 0.008f, 0)), 0.134f, 0.006f, 28, 6);
        p.Lathe(mInk, W, new[] { V2(0.112f, 0.0f), V2(0.07f, -0.03f), V2(0.0f, -0.036f) }, 26);
        p.Lathe(mSteel, W, new[] { V2(0.045f, -0.028f), V2(0.03f, -0.012f), V2(0, -0.006f) }, 20);
        Matrix4x4 T = Matrix4x4.TRS(V(0, 0.9f, -0.2f), Quaternion.Euler(-90f, 0, 0), Vector3.one);
        p.Torus(mChrome, T, 0.052f, 0.009f, 22, 6);
        p.Lathe(mGold, T, new[] { V2(0.046f, 0.0f), V2(0.03f, 0.01f), V2(0, 0.014f) }, 18);
        p.Ball(mNeon[4], V(0.13f, 0.1f, -0.198f), 0.025f, 8);
        p.Ball(mGold, V(-0.12f, 0.1f, -0.198f), 0.025f, 8);
    }

    static void Keys88(Pc p)
    {
        p.ContactSize = V2(1.5f, 0.5f);
        foreach (float sx in new[] { -0.5f, 0.5f })
        {
            Rod(p, mChrome, V(sx, 0.01f, -0.14f), V(sx, 0.74f, 0.14f), 0.015f, 6);
            Rod(p, mChrome, V(sx, 0.01f, 0.14f), V(sx, 0.74f, -0.14f), 0.015f, 6);
            p.Box(mRubber, V(sx, 0.012f, 0), V(0.05f, 0.024f, 0.38f), 0.01f, 1);
        }
        p.Box(mChrome, V(0, 0.74f, -0.1f), V(1.2f, 0.022f, 0.03f), 0.01f, 1);
        p.Box(mChrome, V(0, 0.74f, 0.1f), V(1.2f, 0.022f, 0.03f), 0.01f, 1);
        p.Box(mBlack, V(0, 0.81f, 0), V(1.38f, 0.07f, 0.42f), 0.022f, 2);
        p.Box(mInk, V(0, 0.848f, -0.12f), V(1.24f, 0.02f, 0.2f), 0.005f, 1);
        p.Face(mKeysTop, V(-0.6f, 0.866f, -0.215f), V(0.6f, 0.866f, -0.215f), V(0.6f, 0.866f, -0.03f), V(-0.6f, 0.866f, -0.03f), Vector3.up);
        for (int i = 0; i < 28; i++)
        {
            int o = i % 7;
            if (o == 2 || o == 6) continue;
            float x = -0.6f + (i + 1) * (1.2f / 29f);
            p.Box(mBlack, V(x, 0.874f, -0.085f), V(0.0235f, 0.02f, 0.105f), 0.0f, 0);
        }
        p.Box(mInk, V(0, 0.885f, 0.13f), V(1.36f, 0.09f, 0.15f), 0.016f, 2);
        for (int i = 0; i < 8; i++) p.Cyl(mChrome, V(-0.58f + i * 0.075f, 0.93f, 0.15f), 0.018f, 0.02f, 8, 0.005f);
        p.Box(mNeon[1], V(0.3f, 0.932f, 0.14f), V(0.24f, 0.01f, 0.08f), 0.003f, 1);
        for (int i = 0; i < 4; i++) p.Box(mNeon[(i * 2) % 6], V(0.52f + i * 0.045f, 0.932f, 0.12f), V(0.025f, 0.01f, 0.025f), 0.004f, 1);
        p.Box(mNeon[0], V(0.2f, 0.932f, 0.185f), V(0.05f, 0.01f, 0.012f), 0.003f, 1);
    }

    // ---------------------------------------------------------------- drum kit

    static void Cymbal(Pc p, Material m, Vector3 at, Quaternion rot, float r)
    {
        float k = r / 0.2f;
        var prof = new[] { V2(0, 0.040f * k), V2(0.04f * k, 0.036f * k), V2(0.05f * k, 0.015f * k), V2(r, -0.005f * k), V2(r + 0.004f, 0f), V2(r, 0f), V2(0.05f * k, 0.02f * k), V2(0.042f * k, 0.042f * k), V2(0, 0.047f * k) };
        p.Lathe(m, Matrix4x4.TRS(at, rot, Vector3.one), prof, 26);
    }

    static void DrumShell(Pc p, Matrix4x4 M, float r, float depth, Material shell, Material hoop, bool bottomHoop)
    {
        p.Lathe(shell, M, new[] { V2(r * 0.985f, 0), V2(r, 0.008f), V2(r, depth - 0.008f), V2(r * 0.985f, depth) }, 24);
        p.Lathe(mWhitePlastic, M, new[] { V2(r * 0.97f, depth + 0.003f), V2(r * 0.6f, depth + 0.009f), V2(0, depth + 0.013f) }, 24);
        p.Torus(hoop, M * Matrix4x4.Translate(V(0, depth, 0)), r + 0.004f, 0.008f, 24, 6);
        if (bottomHoop) p.Torus(hoop, M, r + 0.004f, 0.008f, 24, 6);
    }

    static void Drums(Pc p)
    {
        p.ContactSize = V2(1.6f, 1.6f);
        // kick drum, its head facing the front (-z)
        Matrix4x4 K = Matrix4x4.TRS(V(0, 0.29f, 0.3f), Quaternion.Euler(-90f, 0, 0), Vector3.one);
        DrumShell(p, K, 0.28f, 0.38f, mLacquerHot, mChrome, true);
        p.Torus(mLacquerHot, K * Matrix4x4.Translate(V(0, 0.385f, 0)), 0.19f, 0.01f, 24, 6);
        foreach (float sx in new[] { -1f, 1f })
        {
            Rod(p, mChrome, V(sx * 0.2f, 0.18f, -0.02f), V(sx * 0.3f, 0.0f, -0.22f), 0.01f, 5);
            Rod(p, mChrome, V(sx * 0.17f, 0.56f, 0.2f), V(sx * 0.17f, 0.64f, 0.2f), 0.012f, 6);
        }
        p.Box(mChrome, V(0, 0.02f, -0.24f), V(0.09f, 0.012f, 0.16f), 0.005f, 1);
        Rod(p, mChrome, V(0, 0.03f, -0.19f), V(0, 0.3f, -0.1f), 0.007f, 5);
        p.Ball(mBlack, V(0, 0.3f, -0.1f), 0.04f, 8);
        // two rack toms and a floor tom
        foreach (float sx in new[] { -1f, 1f })
            DrumShell(p, Matrix4x4.TRS(V(sx * 0.17f, 0.62f, 0.2f), Quaternion.Euler(-28f, 0, 0), Vector3.one), 0.125f, 0.2f, mLacquerHot, mChrome, true);
        Vector3 ft = V(0.5f, 0.4f, 0.12f);
        DrumShell(p, Matrix4x4.TRS(ft, Quaternion.identity, Vector3.one), 0.175f, 0.32f, mLacquerHot, mChrome, true);
        for (int i = 0; i < 3; i++)
        {
            float a = (i * 120f + 30f) * Mathf.Deg2Rad;
            Rod(p, mChrome, ft + V(Mathf.Cos(a) * 0.17f, 0.12f, Mathf.Sin(a) * 0.17f), V(ft.x + Mathf.Cos(a) * 0.2f, 0.0f, ft.z + Mathf.Sin(a) * 0.2f), 0.009f, 5);
        }
        // snare on its stand
        Vector3 sn = V(-0.4f, 0.6f, -0.2f);
        DrumShell(p, Matrix4x4.TRS(sn, Quaternion.Euler(-6f, 0, 0), Vector3.one), 0.15f, 0.12f, mChrome, mChrome, true);
        Rod(p, mChrome, V(sn.x, 0.0f, sn.z), V(sn.x, sn.y - 0.01f, sn.z), 0.012f, 6);
        Tripod(p, mChrome, V(sn.x, 0.4f, sn.z), 0.2f, 0.008f, 30f);
        // hi-hat
        Vector3 hh = V(-0.52f, 0.86f, 0.18f);
        Cymbal(p, mBrass, hh, Quaternion.Euler(180f, 0, 0) * Quaternion.Euler(0, 0, 0), 0.15f);
        Cymbal(p, mBrass, hh + V(0, 0.03f, 0), Quaternion.identity, 0.15f);
        Rod(p, mChrome, V(hh.x, 0, hh.z), V(hh.x, hh.y - 0.01f, hh.z), 0.011f, 6);
        Tripod(p, mChrome, V(hh.x, 0.4f, hh.z), 0.17f, 0.008f, 150f);
        // crash on a boom stand
        Vector3 cr = V(0.38f, 1.08f, 0.38f);
        Cymbal(p, mGold, cr, Quaternion.Euler(10f, 0, -9f), 0.2f);
        Rod(p, mChrome, V(cr.x, 0, cr.z + 0.08f), V(cr.x, 0.95f, cr.z + 0.08f), 0.012f, 6);
        Rod(p, mChrome, V(cr.x, 0.95f, cr.z + 0.08f), V(cr.x, cr.y - 0.015f, cr.z), 0.008f, 5);
        Tripod(p, mChrome, V(cr.x, 0.5f, cr.z + 0.08f), 0.2f, 0.008f, 20f);
        // throne
        p.Cyl(mRubber, V(0, 0.42f, -0.5f), 0.17f, 0.07f, 22, 0.025f);
        Rod(p, mChrome, V(0, 0.0f, -0.5f), V(0, 0.43f, -0.5f), 0.02f, 6);
        Tripod(p, mChrome, V(0, 0.3f, -0.5f), 0.22f, 0.012f, 90f);
    }

    static void Fish(Pc p, Material body, Material fin, Vector3 c, float yaw, float s)
    {
        Quaternion rot = Quaternion.Euler(0, yaw, 0);
        p.BallR(body, c, rot, V(0.14f * s, 0.075f * s, 0.055f * s), 10);
        Vector3 tail = rot * V(-1, 0, 0), nz = rot * V(0, 0, -1);
        p.Leaf(fin, c + tail * 0.05f * s, tail, nz, 0.085f * s, 0.1f * s, 0f, 0f, 3, 3, 0.5f);
        p.Leaf(fin, c + V(0, 0.03f * s, 0), rot * V(-0.35f, 1f, 0f).normalized, nz, 0.055f * s, 0.06f * s, 0.1f, 0f, 3, 3, 0.5f);
        p.Ball(mWhitePlastic, c + rot * V(0.045f * s, 0.012f * s, -0.02f * s), 0.024f * s, 6);
        p.Ball(mInk, c + rot * V(0.05f * s, 0.012f * s, -0.027f * s), 0.013f * s, 6);
    }

    static void Tank(Pc p)
    {
        p.ContactSize = V2(1.56f, 0.6f);
        p.Box(mWoodDark, V(0, 0.26f, 0), V(1.44f, 0.52f, 0.44f), 0.02f, 2);
        foreach (float sx in new[] { -1f, 1f })
        {
            p.Box(mWood, V(sx * 0.36f, 0.26f, -0.222f), V(0.62f, 0.4f, 0.012f), 0.012f, 1);
            p.Ball(mBrass, V(sx * 0.06f, 0.26f, -0.236f), 0.03f, 8);
        }
        p.Box(mBlack, V(0, 0.5325f, 0), V(1.42f, 0.025f, 0.42f), 0.008f, 1);
        p.Box(mSand, V(0, 0.562f, 0), V(1.36f, 0.04f, 0.34f), 0.012f, 1);
        // rocks, coral, a little castle, seaweed
        int s0 = p.B.VertexCount;
        p.Ball(mStone, V(-0.42f, 0.62f, 0.06f), V(0.2f, 0.14f, 0.15f), 10);
        p.Ball(mStone, V(-0.27f, 0.6f, -0.03f), V(0.12f, 0.09f, 0.1f), 8);
        p.Ball(mStone, V(0.52f, 0.62f, 0.04f), V(0.18f, 0.15f, 0.14f), 10);
        p.B.Lumps(s0, 0.012f, 20f, 3f);
        p.Box(mCeramicCream, V(0.22f, 0.63f, 0.06f), V(0.13f, 0.1f, 0.11f), 0.01f, 1);
        p.Cyl(mCeramicCream, V(0.31f, 0.58f, 0.06f), 0.04f, 0.17f, 12, 0.006f);
        p.Lathe(mLacquerHot, V(0.31f, 0.75f, 0.06f), new[] { V2(0.05f, 0), V2(0.0f, 0.075f) }, 12);
        p.Box(mInk, V(0.22f, 0.61f, 0.0f), V(0.04f, 0.06f, 0.01f), 0.004f, 1);
        p.Tube(mLacquerHot, new[] { V(0.0f, 0.57f, 0.1f), V(0.0f, 0.7f, 0.1f), V(0.03f, 0.82f, 0.1f) }, t => Mathf.Lerp(0.02f, 0.01f, t), 8, 4, 0, 0f, true, false);
        p.Tube(mLacquerHot, new[] { V(0.0f, 0.68f, 0.1f), V(-0.04f, 0.74f, 0.1f), V(-0.08f, 0.8f, 0.1f) }, t => Mathf.Lerp(0.014f, 0.008f, t), 8, 4, 0, 0f, true, false);
        float[] wx = { -0.58f, -0.12f, 0.66f };
        for (int g = 0; g < 3; g++)
            for (int k = 0; k < 4; k++)
            {
                float lean = (k - 1.5f) * 0.22f;
                p.Leaf(k % 2 == 0 ? mLeafA : mLeafD, V(wx[g] + k * 0.015f, 0.575f, 0.1f + (k % 2) * 0.03f), V(lean, 1f, 0f), V(0, 0, -1f), 0.3f + 0.05f * (k % 3), 0.05f, 0.25f, 0f, 3, 6);
            }
        Fish(p, mPetalCoral, mPetalYellow, V(-0.3f, 0.88f, -0.05f), 0f, 1f);
        Fish(p, mLacquerSky, mCeramicSky, V(0.35f, 0.98f, 0.0f), 180f, 1f);
        Fish(p, mLacquerSun, mPetalCoral, V(0.1f, 0.78f, -0.08f), 12f, 0.85f);
        Fish(p, mLacquerHot, mPetalPink, V(-0.55f, 1.0f, 0.02f), 168f, 0.9f);
        for (int i = 0; i < 6; i++) p.Ball(mGlass, V(-0.18f + (i % 2) * 0.02f, 0.66f + i * 0.07f, -0.06f), 0.022f + 0.004f * i, 6);
        p.Box(mWater, V(0, 0.81f, 0), V(1.36f, 0.5f, 0.34f), 0.012f, 1);
        p.Box(mGlass, V(0, 0.81f, 0), V(1.4f, 0.53f, 0.38f), 0.01f, 1);
        p.Box(mWhitePlastic, V(0, 1.098f, 0), V(1.44f, 0.045f, 0.43f), 0.016f, 2);
        p.Box(mLens[1], V(0, 1.098f, -0.216f), V(1.22f, 0.014f, 0.006f), 0.003f, 1);
        p.Box(mChrome, V(0.5f, 1.126f, 0.0f), V(0.12f, 0.012f, 0.05f), 0.005f, 1);
    }

    // ================================================================ stage lights

    static void RegisterStage()
    {
        Make["spot_light"] = SpotLight; Make["light_bar"] = LightBar; Make["mirror_ball"] = MirrorBall; Make["light_tree"] = LightTree; Make["neon_star"] = NeonStar;
    }

    /// <summary>A stage can (PAR): axis along the local y of M, back at 0, glowing lens at the front.</summary>
    static void Can(Pc p, Matrix4x4 M, float r, float len, Material lens)
    {
        p.Lathe(mBlack, M, new[] { V2(0, 0), V2(r * 0.8f, 0), V2(r, len * 0.12f), V2(r, len * 0.72f), V2(r * 1.12f, len * 0.8f), V2(r * 1.12f, len), V2(r * 1.03f, len) }, 22);
        p.Lathe(mBlack, M, new[] { V2(r * 1.03f, len), V2(r * 1.0f, len * 0.95f), V2(r * 0.92f, len * 0.9f) }, 22);
        p.Lathe(lens, M, new[] { V2(r * 0.96f, len * 0.955f), V2(r * 0.5f, len * 0.995f), V2(0, len * 1.005f) }, 22);
        p.Torus(mBlack, M * Matrix4x4.Translate(V(0, len * 0.3f, 0)), r + 0.003f, 0.007f, 22, 5);
        p.Torus(mBlack, M * Matrix4x4.Translate(V(0, len * 0.46f, 0)), r + 0.003f, 0.007f, 22, 5);
    }

    static void SpotLight(Pc p)
    {
        p.ContactSize = V2(0.5f, 0.5f);
        Rod(p, mChrome, V(0, 0.03f, 0), V(0, 0.95f, 0), 0.026f, 8);
        Rod(p, mSteel, V(0, 0.95f, 0), V(0, 1.26f, 0), 0.018f, 8);
        p.Cyl(mBlack, V(0, 0.93f, 0), 0.04f, 0.05f, 10, 0.01f);
        Tripod(p, mChrome, V(0, 0.8f, 0), 0.21f, 0.013f, 90f);
        p.Box(mBlack, V(0, 1.27f, 0), V(0.36f, 0.035f, 0.06f), 0.012f, 2);
        foreach (float sx in new[] { -1f, 1f }) p.Box(mBlack, V(sx * 0.17f, 1.38f, 0), V(0.035f, 0.24f, 0.06f), 0.012f, 2);
        Vector3 fwd = V(0, -0.17f, -0.98f).normalized;
        Quaternion rot = Quaternion.FromToRotation(Vector3.up, fwd);
        Vector3 cen = V(0, 1.4f, 0);
        float r = 0.115f, len = 0.27f;
        Matrix4x4 M = Matrix4x4.TRS(cen - fwd * (len * 0.5f), rot, Vector3.one);
        Can(p, M, r, len, mLens[0]);
        foreach (float sx in new[] { -1f, 1f })
            p.Box(mBlack, M * Matrix4x4.TRS(V(sx * (r * 1.4f), len + 0.04f, 0), Quaternion.Euler(0, 0, -sx * 24f), Vector3.one), V(0.008f, 0.13f, 0.2f), 0.003f, 1);
        p.Cyl(mChrome, V(-0.17f, 1.38f, 0), 0.02f, 0.014f, 8, 0.004f, Quaternion.Euler(0, 0, 90f));
        p.Tube(mRubber, new[] { V(0, 1.33f, 0.17f), V(0.1f, 0.9f, 0.16f), V(0.19f, 0.25f, 0.12f), V(0.2f, 0.016f, -0.05f), V(0.17f, 0.016f, -0.2f) }, t => 0.008f, 6, 4, 0, 0f, true, false);
    }

    static void LightBar(Pc p)
    {
        p.ContactSize = V2(1.5f, 0.4f);
        foreach (float sx in new[] { -0.58f, 0.58f })
        {
            p.Cyl(mBlack, V(sx, 0, 0), 0.16f, 0.035f, 22, 0.012f);
            Rod(p, mChrome, V(sx, 0.03f, 0), V(sx, 1.9f, 0), 0.022f, 8);
            p.Box(mBlack, V(sx, 1.9f, 0), V(0.07f, 0.1f, 0.1f), 0.015f, 2);
        }
        float x0 = -0.66f, x1 = 0.66f, yc = 1.94f, hh = 0.05f;
        foreach (float yy in new[] { -hh, hh })
            foreach (float zz in new[] { -hh, hh })
                Rod(p, mChrome, V(x0, yc + yy, zz), V(x1, yc + yy, zz), 0.011f, 6);
        int n = 13;
        foreach (float zz in new[] { -hh, hh })
            for (int i = 0; i < n; i++)
            {
                float xa = Mathf.Lerp(x0, x1, i / (float)n), xb = Mathf.Lerp(x0, x1, (i + 1) / (float)n);
                bool up = i % 2 == 0;
                Rod(p, mSteel, V(xa, yc + (up ? -hh : hh), zz), V(xb, yc + (up ? hh : -hh), zz), 0.006f, 5);
            }
        foreach (float sx in new[] { x0, x1 }) p.Box(mChrome, V(sx, yc, 0), V(0.014f, 0.13f, 0.13f), 0.005f, 1);
        float[] cx = { -0.45f, -0.15f, 0.15f, 0.45f };
        Vector3 fwd = V(0, -0.55f, -0.83f).normalized;
        Quaternion rot = Quaternion.FromToRotation(Vector3.up, fwd);
        for (int i = 0; i < 4; i++)
        {
            p.Box(mBlack, V(cx[i], 1.86f, -0.03f), V(0.12f, 0.022f, 0.035f), 0.008f, 1);
            Matrix4x4 M = Matrix4x4.TRS(V(cx[i], 1.76f, -0.05f) - fwd * 0.08f, rot, Vector3.one);
            Can(p, M, 0.07f, 0.17f, mLens[i]);
        }
    }

    static void MirrorBall(Pc p)
    {
        p.ContactSize = V2(0.5f, 0.5f);
        p.Lathe(mBlack, V(0, 0, 0.08f), new[] { V2(0, 0), V2(0.16f, 0), V2(0.16f, 0.05f), V2(0.05f, 0.1f), V2(0.025f, 0.14f), V2(0, 0.14f) }, 24);
        Rod(p, mChrome, V(0, 0.12f, 0.08f), V(0, 1.95f, 0.08f), 0.021f, 8);
        p.Tube(mChrome, new[] { V(0, 1.9f, 0.08f), V(0, 2.17f, 0.08f), V(0, 2.19f, 0.04f), V(0, 2.14f, 0.0f) }, t => 0.017f, 8, 4, 0, 0f, true, false);
        p.Cyl(mBlack, V(0, 2.02f, 0), 0.06f, 0.1f, 14, 0.012f);
        Vector3 c = V(0, 1.8f, 0);
        const float R = 0.2f;
        p.Ball(mInk, c, R * 1.9f, 14);
        int SL = 16, ST = 8;
        for (int i = 0; i < SL; i++)
            for (int j = 0; j < ST; j++)
            {
                float lo0 = i * 2f * Mathf.PI / SL, lo1 = (i + 1) * 2f * Mathf.PI / SL, la0 = -Mathf.PI / 2f + j * Mathf.PI / ST, la1 = -Mathf.PI / 2f + (j + 1) * Mathf.PI / ST;
                Func<float, float, Vector3> D = (lo, la) => V(Mathf.Cos(la) * Mathf.Cos(lo), Mathf.Sin(la), Mathf.Cos(la) * Mathf.Sin(lo));
                Vector3 d00 = D(lo0, la0), d10 = D(lo1, la0), d11 = D(lo1, la1), d01 = D(lo0, la1);
                Vector3 cd = (d00 + d10 + d11 + d01).normalized, cc = cd * R;
                Func<Vector3, Vector3> sh = d => c + Vector3.Lerp(d * R, cc, 0.08f) + cd * 0.003f;
                float h = Hash(i, j);
                p.Face(h < 0.34f ? mMirrorA : h < 0.67f ? mMirrorB : mMirrorC, sh(d00), sh(d10), sh(d11), sh(d01), cd);
            }
        Vector2[] rh = { V2(-0.06f, 0), V2(0, -0.012f), V2(0.06f, 0), V2(0, 0.012f) };
        Vector2[] rv = { V2(-0.012f, 0), V2(0, -0.06f), V2(0.012f, 0), V2(0, 0.06f) };
        Vector3[] gp = { V(-0.19f, 1.97f, -0.12f), V(0.2f, 1.72f, -0.12f), V(0.1f, 2.02f, -0.2f), V(-0.18f, 1.62f, -0.15f), V(0.18f, 1.93f, 0.05f) };
        for (int i = 0; i < gp.Length; i++)
        {
            var M = Matrix4x4.TRS(gp[i], Quaternion.Euler(0, 0, i * 12f), Vector3.one * (0.7f + 0.15f * i));
            p.Extrude(mNeon[2], M, rh, 0.004f);
            p.Extrude(mNeon[2], M, rv, 0.004f);
        }
    }

    static void LightTree(Pc p)
    {
        p.ContactSize = V2(1.0f, 1.0f);
        p.Lathe(mBlack, Vector3.zero, new[] { V2(0, 0), V2(0.3f, 0), V2(0.31f, 0.03f), V2(0.28f, 0.055f), V2(0.06f, 0.09f), V2(0.03f, 0.15f), V2(0, 0.15f) }, 28);
        p.Torus(mChrome, Matrix4x4.Translate(V(0, 0.045f, 0)), 0.3f, 0.01f, 28, 6);
        Rod(p, mChrome, V(0, 0.1f, 0), V(0, 2.22f, 0), 0.03f, 10);
        p.Ball(mGold, V(0, 2.3f, 0), 0.1f, 10);
        float[] hs = { 1.25f, 1.5f, 1.75f, 1.4f, 1.65f, 1.9f };
        for (int i = 0; i < 6; i++)
        {
            float a = (i * 60f + 15f) * Mathf.Deg2Rad;
            Vector3 dir = V(Mathf.Cos(a), 0, Mathf.Sin(a));
            Vector3 b = V(0, hs[i] - 0.1f, 0), e = dir * 0.36f + V(0, hs[i] + 0.08f, 0);
            p.Tube(mChrome, new[] { b, Vector3.Lerp(b, e, 0.5f) + V(0, -0.02f, 0), e }, t => 0.013f, 7, 4, 0, 0f, true, false);
            p.Cyl(mBlack, e + V(0, -0.02f, 0), 0.04f, 0.06f, 10, 0.01f);
            p.Ball(mNeon[i], e + V(0, 0.09f, 0), 0.2f, 12);
        }
    }

    static void NeonStar(Pc p)
    {
        const float zb = 0.25f, cy = 1.64f, zt = 0.178f;
        p.Box(mNavy, V(0, 1.62f, zb - 0.02f), V(1.3f, 1.2f, 0.04f), 0.03f, 2);
        var ctrl = new List<Vector3>();
        float R = 0.46f, r = 0.2f;
        var verts = new Vector2[10];
        for (int k = 0; k < 10; k++)
        {
            float a = (90f + k * 36f) * Mathf.Deg2Rad, rr = k % 2 == 0 ? R : r;
            verts[k] = V2(Mathf.Cos(a) * rr, Mathf.Sin(a) * rr);
        }
        for (int k = 0; k < 10; k++)
        {
            Vector2 prev = verts[(k + 9) % 10], cur = verts[k], next = verts[(k + 1) % 10];
            Vector2 a = Vector2.Lerp(cur, prev, 0.14f), b = Vector2.Lerp(cur, next, 0.14f);
            ctrl.Add(V(a.x, cy + a.y, zt)); ctrl.Add(V(b.x, cy + b.y, zt));
        }
        p.Tube(mNeon[0], ctrl, t => 0.024f, 8, 3, 0, 0f, false, false, true, V(0, 0, 1f));
        var core = new List<Vector3>();
        foreach (var c in ctrl) core.Add(V(c.x, c.y, zt - 0.014f));
        p.Tube(mNeonCore, core, t => 0.011f, 6, 3, 0, 0f, false, false, true, V(0, 0, 1f));
        for (int k = 1; k < 10; k += 2) p.Ball(mChrome, V(verts[k].x, cy + verts[k].y, zt + 0.018f), 0.04f, 8);
    }
}
