// Phase 12.3 (V12C): the festival's stage, props and lights, backdrop, ground fill and people. Part of Festival12Builder.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using WorldTour.World;
using WorldTour.World.Art12;
using WorldTour.World.Places;
using static Slice12Kit;
using static V12C;

public static partial class Festival12Builder
{
    // ---------- the stage ----------

    static void TrussBeam(Group g, Vector3 a, Vector3 b, Vector3 up, float width)
    {
        Vector3 top = up * width / 2f, bot = -up * width / 2f;
        Rod(g[mSteel], a + top, b + top, 0.09f); Rod(g[mSteel], a + bot, b + bot, 0.09f);
        int n = Mathf.Max(2, Mathf.RoundToInt((b - a).magnitude / width));
        for (int i = 0; i < n; i++)
        {
            var p0 = Vector3.Lerp(a, b, i / (float)n); var p1 = Vector3.Lerp(a, b, (i + 1) / (float)n);
            if (i % 2 == 0) Rod(g[mSteel], p0 + bot, p1 + top, 0.05f); else Rod(g[mSteel], p0 + top, p1 + bot, 0.05f);
        }
    }

    static void StageBuild(Transform t)
    {
        const float cx = -8.6f, cz = 10.6f, h = 0.55f, hw = 4.6f, hd = 2.6f;
        var g = new Group("stage", t, true, 0.7f);
        var gc = new Group("stagecloth", t, false);
        float front = cz - hd;
        // deck: planks across, a dark frame under, a coral lip, a teal skirt with scallops
        g[cBlack].Box(V(cx, (h - 0.07f) / 2f, cz), V(2 * hw - 0.1f, h - 0.07f, 2 * hd - 0.1f), 0f, 0, 0);
        for (int i = 0; i < 17; i++) g[mDeck].Box(V(cx, h - 0.035f, front + 0.16f + i * 0.31f), V(2 * hw, 0.07f, 0.29f), 0.012f, 0, 1);
        g[pCoral].Box(V(cx, h - 0.04f, front - 0.04f), V(2 * hw + 0.1f, 0.12f, 0.12f), 0.04f, 0, 1);
        int nx = 40;
        var skirt = new Vector3[nx, 2];
        for (int i = 0; i < nx; i++)
        {
            float x = Mathf.Lerp(cx - hw, cx + hw, i / (nx - 1f));
            float sc = 0.1f * (1f - Mathf.Abs(Mathf.Sin(Mathf.PI * (x - cx + hw) / 0.92f)));
            skirt[i, 0] = V(x, h - 0.08f, front - 0.1f); skirt[i, 1] = V(x, 0.14f + sc, front - 0.12f);
        }
        gc[mStageFabric].SheetArc(skirt, 0.025f, 0, 1f / 3.2f, 1f / 3.2f);
        // the ramp from the south (the HeightZone's 0.8 m): planks on a slope with cheeks
        float rl = 0.8f, len = Mathf.Sqrt(rl * rl + h * h), ang = Mathf.Atan2(h, rl) * Mathf.Rad2Deg;
        g[mDeck].Box(V(cx, h / 2f - 0.04f, front - rl / 2f), V(2 * hw, 0.09f, len), 0.02f, 0, 1, Quaternion.Euler(-ang, 0, 0));
        foreach (float s in new[] { -1f, 1f }) g[pCoral].Box(V(cx + s * (hw + 0.03f), h / 2f - 0.06f, front - rl / 2f), V(0.08f, 0.12f, len), 0.03f, 0, 1, Quaternion.Euler(-ang, 0, 0));
        // back wall: teal fabric on a frame with a big sun, a rim and rays
        float bz = 13.5f;
        g[mStageFabric].Box(V(cx, 3.6f, bz), V(9.6f, 6.6f, 0.2f), 0.04f, 0, 1);
        foreach (float s in new[] { -1f, 1f }) g[mWoodWarm].Box(V(cx + s * 4.9f, 3.6f, bz - 0.05f), V(0.24f, 6.8f, 0.3f), 0.05f, 0, 1);
        Vector3 sc0 = V(cx, 3.7f, bz - 0.14f);
        var disc = Matrix4x4.TRS(sc0, Quaternion.Euler(-90, 0, 0), Vector3.one);
        g[mGlowSun].Lathe(disc, new[] { V2(1.45f, 0), V2(0, 0) }, 36);
        g[pPink].Lathe(At(disc, V(0, -0.02f, 0)), new[] { V2(1.85f, 0), V2(0, 0) }, 36);
        for (int i = 0; i < 20; i++)
        {
            float a = i * 18f * Mathf.Deg2Rad;
            Rod(g[mGlowRay], sc0 + V(Mathf.Cos(a) * 2.05f, Mathf.Sin(a) * 2.05f, -0.06f), sc0 + V(Mathf.Cos(a) * (i % 2 == 0 ? 3.2f : 2.7f), Mathf.Sin(a) * (i % 2 == 0 ? 3.2f : 2.7f), -0.06f), 0.15f, 0);
        }
        // truss: front header, towers, side and back headers, a striped cloth roof with a valance
        float fz = 7.9f, bz2 = 13.1f, top = 6.4f;
        TrussBeam(g, V(cx - 4.8f, top, fz), V(cx + 4.8f, top, fz), Vector3.up, 0.6f);
        TrussBeam(g, V(cx - 4.8f, h, fz), V(cx - 4.8f, top, fz), Vector3.forward, 0.5f);
        TrussBeam(g, V(cx + 4.8f, h, fz), V(cx + 4.8f, top, fz), Vector3.forward, 0.5f);
        TrussBeam(g, V(cx - 4.8f, top, fz), V(cx - 4.8f, top, bz2), Vector3.up, 0.5f);
        TrussBeam(g, V(cx + 4.8f, top, fz), V(cx + 4.8f, top, bz2), Vector3.up, 0.5f);
        TrussBeam(g, V(cx - 4.8f, top, bz2), V(cx + 4.8f, top, bz2), Vector3.up, 0.5f);
        foreach (float s in new[] { -1f, 1f }) Bx(g[mSteel], TR(V(cx + s * 4.8f, 0, fz)), V(0, h + 0.03f, 0), V(0.9f, 0.06f, 0.9f), 0.03f, 1);
        for (int i = 0; i < 10; i++)
        {
            float x0 = cx - 4.9f + i * 0.98f, x1 = x0 + 0.98f;
            var grid = new Vector3[2, 3];
            for (int j = 0; j < 3; j++) { float v = j / 2f; for (int k = 0; k < 2; k++) grid[k, j] = V(k == 0 ? x0 : x1, Mathf.Lerp(top + 0.4f, top + 0.12f, v) + 0.06f * Mathf.Sin(Mathf.PI * v), Mathf.Lerp(fz - 0.45f, bz2 + 0.2f, v)); }
            gc[i % 2 == 0 ? kCoral : kCream].Sheet(grid, 0.03f, 0, 1f, 1f);
            var val = new Vector3[2, 2];
            val[0, 0] = V(x0, top + 0.4f, fz - 0.45f); val[1, 0] = V(x1, top + 0.4f, fz - 0.45f);
            val[0, 1] = V(x0, top - 0.05f, fz - 0.5f); val[1, 1] = V(x1, top - 0.05f, fz - 0.5f);
            gc[i % 2 == 0 ? kCoral : kCream].Sheet(val, 0.025f, 0, 1f, 1f);
        }
        // pennant poles at the towers
        foreach (float s in new[] { -1f, 1f })
        {
            Vector3 b = V(cx + s * 4.8f, top + 0.3f, fz - 0.2f);
            Rod(g[mSteel], b, b + V(0, 2.2f, 0), 0.08f);
            for (int i = 0; i < 3; i++)
            {
                var pm = Matrix4x4.TRS(b + V(0, 2.0f - i * 0.5f, 0), Quaternion.Euler(0, s > 0 ? 90 : -90, 0), Vector3.one);
                gc[new[] { kCoral, kYellow, kTeal }[i]].Extrude(pm, new[] { V2(0, 0), V2(0, -0.4f), V2(1.5f, -0.2f) }, 0.02f);
            }
        }
        // speaker stacks, monitors, mic, a drum kit, an amp and a keyboard
        foreach (float sx in new[] { cx - 3.7f, cx + 3.7f })
        {
            var sm = TR(V(sx, h, fz + 0.9f));
            Bx(g[cBlack], sm, V(0, 0.95f, 0), V(1.1f, 1.9f, 0.9f), 0.07f, 2);
            foreach (float wy in new[] { 0.55f, 1.35f })
            {
                var wm = Matrix4x4.TRS(P3(sm, V(0, wy, -0.46f)), Quaternion.Euler(-90, 0, 0), Vector3.one);
                g[pNavy].Lathe(wm, new[] { V2(0.34f, 0.0f), V2(0.3f, 0.02f), V2(0.14f, -0.08f), V2(0, -0.1f) }, 16);
                g[pYellow].Lathe(wm, Torus(0.34f, 0.025f, 6), 16);
            }
            Blk(sx, fz + 0.9f, 0.7f);
        }
        foreach (float mx in new[] { -2.4f, 0.4f, 3.2f })
            BxR(g[cBlack], TR(V(cx + mx, h, front + 0.55f)), V(0, 0.2f, 0), V(-28f, 0, 0), V(0.8f, 0.34f, 0.5f), 0.05f, 1);
        var mic = TR(V(cx + 0.7f, h, 9.0f));
        g[cBlack].Lathe(mic.MultiplyPoint3x4(Vector3.zero), new[] { V2(0, 0), V2(0.2f, 0), V2(0.2f, 0.03f), V2(0.03f, 0.05f), V2(0.03f, 1.5f), V2(0, 1.5f) }, 10);
        g[mSteel].Ball(P3(mic, V(0, 1.58f, -0.04f)), V(0.14f, 0.18f, 0.14f), 8);
        Vector3 dk = V(cx + 2.4f, h, 12.1f);
        g[pCoral].Lathe(dk + V(0, 0.45f, 0), new[] { V2(0.0f, -0.3f), V2(0.42f, -0.3f), V2(0.45f, -0.1f), V2(0.45f, 0.1f), V2(0.42f, 0.3f), V2(0, 0.3f) }, 16);
        g[cWhite].Lathe(dk + V(-0.55f, 0.85f, -0.1f), Cyl(0.2f, 0.18f), 14);
        g[cWhite].Lathe(dk + V(0.55f, 0.85f, -0.1f), Cyl(0.22f, 0.2f), 14);
        g[mBrass].Lathe(dk + V(-0.9f, 1.25f, 0.2f), new[] { V2(0.28f, 0), V2(0, 0.04f) }, 16);
        g[mBrass].Lathe(dk + V(0.95f, 1.2f, 0.2f), new[] { V2(0.3f, 0), V2(0, 0.04f) }, 16);
        Rod(g[mSteel], dk + V(-0.9f, 0, 0.2f), dk + V(-0.9f, 1.25f, 0.2f), 0.03f); Rod(g[mSteel], dk + V(0.95f, 0, 0.2f), dk + V(0.95f, 1.2f, 0.2f), 0.03f);
        g[cRed].Lathe(dk + V(0, 0, -0.9f), new[] { V2(0, 0.45f), V2(0.18f, 0.45f), V2(0.18f, 0.4f), V2(0, 0.4f) }, 12);
        var amp = TR(V(cx - 3.3f, h, 12.4f), 12f);
        Bx(g[cBlack], amp, V(0, 0.5f, 0), V(0.9f, 1.0f, 0.5f), 0.04f, 1);
        Bx(g[pYellow], amp, V(0, 0.5f, -0.26f), V(0.7f, 0.7f, 0.02f), 0.01f, 0);
        Bx(g[pCoral], TR(V(cx + 3.6f, h, 10.5f)), V(0, 0.8f, 0), V(1.2f, 0.06f, 0.4f), 0.02f, 1);
        Rod(g[mSteel], V(cx + 3.2f, h, 10.5f), V(cx + 3.2f, h + 0.78f, 10.3f), 0.04f); Rod(g[mSteel], V(cx + 4.0f, h, 10.5f), V(cx + 4.0f, h + 0.78f, 10.3f), 0.04f);
        // spot housings on the header (the live Spot0..5 beams stay, only the old housing and lens were removed); built in each spot's own frame (beam along +z)
        var stageKeep = FindRoot("World") != null ? FindRoot("World").Find("StageGameplay") : null;
        if (stageKeep != null)
            foreach (Transform sp in stageKeep)
            {
                if (!sp.name.StartsWith("Spot")) continue;
                var hg = new Group("spot_" + sp.name, sp, false);
                var zm = Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(90, 0, 0), Vector3.one);   // a lathe's y axis along the spot's z
                hg[cBlack].Lathe(zm, new[] { V2(0, 0), V2(0.17f, 0), V2(0.17f, 0), V2(0.21f, 0.4f), V2(0.21f, 0.4f), V2(0.19f, 0.46f), V2(0.19f, 0.46f), V2(0, 0.46f) }, 12);
                hg[mGlowBulb].Lathe(At(zm, V(0, 0.47f, 0)), new[] { V2(0.17f, 0), V2(0, 0) }, 12);
                hg[mSteel].Lathe(At(zm, V(0, -0.05f, 0)), new[] { V2(0.07f, 0), V2(0.07f, 0.1f), V2(0, 0.1f) }, 8);
                hg.Flush();
            }
        // garlands along the header
        StringLights(g, V(cx - 4.8f, top - 0.25f, fz - 0.55f), V(cx, top - 0.25f, fz - 0.55f), 0.5f, mGlowBulb, cBlack, 0.55f);
        StringLights(g, V(cx, top - 0.25f, fz - 0.55f), V(cx + 4.8f, top - 0.25f, fz - 0.55f), 0.5f, mGlowBulb, cBlack, 0.55f);
        // flight cases at the stage's west side, a generator, and the backstage trailer
        for (int i = 0; i < 3; i++) Bx(g[cBlack], TR(V(-14.6f, 0, 9.4f + i * 1.1f), 6f * i), V(0, 0.4f + (i % 2) * 0.8f, 0), V(0.9f, 0.8f, 0.9f), 0.05f, 1);
        Bx(g[pOrange], TR(V(-14.8f, 0, 13.4f)), V(0, 0.5f, 0), V(1.4f, 1.0f, 0.8f), 0.06f, 1);
        Trailer(g, V(-13.0f, 0, 17.4f), -8f);
        Mark(V(cx, 0, cz), 6.4f);
        g.Flush(); gc.Flush();
    }

    static void Trailer(Group g, Vector3 p, float yaw)
    {
        var m = TR(p, yaw);
        Bx(g[pCream], m, V(0, 1.5f, 0), V(6.2f, 2.5f, 2.5f), 0.3f, 2);
        Bx(g[pTeal], m, V(0, 0.8f, -1.26f), V(6.22f, 0.3f, 0.04f), 0.01f, 1);
        for (int i = 0; i < 3; i++) Bx(g[mGlassWin], m, V(-1.8f + i * 1.8f, 1.8f, -1.27f), V(1.0f, 0.7f, 0.04f), 0.05f, 1);
        Bx(g[pCoral], m, V(2.9f, 1.1f, -1.27f), V(0.8f, 1.7f, 0.05f), 0.04f, 1);
        Bx(g[mWoodWarm], m, V(2.9f, 0.15f, -1.7f), V(1.0f, 0.3f, 0.7f), 0.03f, 1);
        foreach (float x in new[] { -1.8f, 1.8f })
            foreach (float s in new[] { -1f, 1f })
            {
                var wm = Matrix4x4.TRS(P3(m, V(x, 0.42f, s * 1.3f)), Quaternion.Euler(0, 0, 0) * Quaternion.Euler(90, yaw, 0), Vector3.one);
                g[cTyre].Lathe(wm, Torus(0.3f, 0.11f, 8), 16);
            }
        Rod(g[mSteel], P3(m, V(-3.1f, 0.5f, 0)), P3(m, V(-4.6f, 0.45f, 0)), 0.1f);
    }

    // ---------- props, string lights, bunting ----------

    static void PropsAndLights(Group gp, Group gc)
    {
        var lanternGlow = Glow("fe_lantern", "#fff0c8", new Color(4.2f, 2.8f, 1.2f), 0.5f);
        // festoon poles either side of the boardwalk, strings between them and across, bunting above
        float[] pz = { -8.5f, -2.0f, 4.5f };
        foreach (float z in pz)
            foreach (float s in new[] { -1f, 1f })
            {
                Vector3 pp = V(s * 3.0f, 0, z);
                gp[mWoodWarm].Lathe(pp, new[] { V2(0, 0), V2(0.15f, 0), V2(0.15f, 0), V2(0.09f, 0.4f), V2(0.07f, 4.3f), V2(0.1f, 4.4f), V2(0, 4.5f) }, 10);
                gp[mIron].Lathe(pp + V(0, 4.3f, 0), new[] { V2(0.1f, 0), V2(0.14f, 0.1f), V2(0, 0.1f) }, 10);
                Blk(pp.x, pp.z, 0.25f); Mark(pp, 0.5f);
            }
        for (int i = 0; i < pz.Length - 1; i++)
            foreach (float s in new[] { -1f, 1f })
                StringLights(gp, V(s * 3.0f, 4.25f, pz[i]), V(s * 3.0f, 4.25f, pz[i + 1]), 0.5f, mGlowBulb, cBlack);
        foreach (float z in pz) StringLights(gp, V(-3.0f, 4.25f, z), V(3.0f, 4.25f, z), 0.7f, mGlowBulb, cBlack);
        StringLights(gp, V(-3.0f, 4.25f, -2.0f), V(-10.8f, 3.4f, -6.2f), 1.2f, mGlowBulb, cBlack, 0.7f);
        StringLights(gp, V(3.0f, 4.25f, -2.0f), V(6.5f, 4.4f, -1.4f), 0.7f, mGlowBulb, cBlack, 0.7f);
        StringLights(gp, V(6.5f, 4.4f, -1.4f), V(11.8f, 4.4f, -1.4f), 0.8f, mGlowBulb, cBlack, 0.7f);
        StringLights(gp, V(-3.0f, 4.25f, 4.5f), V(-7.5f, 5.6f, 7.7f), 1.0f, mGlowBulb, cBlack, 0.7f);
        Bunting(gc, V(-3.0f, 3.8f, -8.5f), V(3.0f, 3.8f, -8.5f), 0.5f, cBlack, bunting);
        Bunting(gc, V(-3.0f, 3.8f, 4.5f), V(3.0f, 3.8f, 4.5f), 0.5f, cBlack, bunting);
        Bunting(gc, V(-6.6f, 3.3f, -6.4f), V(-3.4f, 5.4f, -4f), 0.5f, cBlack, bunting);
        Bunting(gc, V(3.4f, 5.4f, -4f), V(4.2f, 3.3f, -7.2f), 0.4f, cBlack, bunting);
        Bunting(gc, V(-13.2f, 6.2f, 7.7f), V(-4.0f, 6.2f, 7.7f), 0.7f, cBlack, bunting);
        Bunting(gc, V(5f, 3.9f, 6.8f), V(12.0f, 3.9f, 2.6f), 0.7f, cBlack, bunting);
        // street lamps (lit lanterns)
        foreach (var lp in new[] { V(-2.6f, 0, 1.2f), V(4.6f, 0, -13.2f), V(-4.4f, 0, -13.0f), V(13.0f, 0, 9.0f), V(-13.2f, 0, -1.0f) })
        {
            var lg = new Group("lamp", s_Props, false);   // VEN12D: each lamp post is an object of its own (Fade12_, probe-lit), so it fades when it stands between the lens and her
            Lamp(lg, lp, lanternGlow);
            lg.FlushAs(Solo("Lamp"));
            if (lp.x != -2.6f) Blk(lp.x, lp.z, 0.3f);
        }
        // hay: four round bales on their old spots (their blockers stay), a few square ones to sit on
        foreach (var hb in new[] { V(-3.4f, 0, 3.0f), V(-3.2f, 0, 5.4f), V(-13.2f, 0, 7.0f), V(2.8f, 0, 8.0f) })
        {
            var hm = Matrix4x4.TRS(hb + V(0, 0.55f, 0), Quaternion.Euler(0, 20f * hb.x, 90f), Vector3.one);
            gp[mHay].Lathe(hm, new[] { V2(0.46f, -0.44f), V2(0.55f, -0.34f), V2(0.57f, 0f), V2(0.55f, 0.34f), V2(0.46f, 0.44f) }, 16);
            gp[mHayEnd].Lathe(hm, new[] { V2(0.46f, 0.44f), V2(0, 0.44f) }, 16);
            gp[mHayEnd].Lathe(hm, new[] { V2(0, -0.44f), V2(0.46f, -0.44f) }, 16);
            foreach (float y in new[] { -0.2f, 0.2f }) gp[cBrown].Lathe(hm, Torus(0.575f, 0.012f, 4).Select(q => V2(q.x, q.y + y)).ToArray(), 16);
            Mark(hb, 0.9f);
        }
        foreach (var (hp, yaw, n) in new[] { (V(-11.8f, 0, 11.6f), 10f, 3), (V(13.0f, 0, 7.2f), -30f, 2), (V(-12.4f, 0, -0.6f), 80f, 2), (V(1.6f, 0, 12.8f), 0f, 2), (V(13.4f, 0, -4.8f), 60f, 2) })
        {
            var m = TR(hp, yaw);
            for (int i = 0; i < n; i++) Bx(gp[mHay], m, V(i * 0.95f, 0.23f, 0), V(0.9f, 0.46f, 0.46f), 0.05f, 1);
            if (n >= 3) Bx(gp[mHay], m, V(0.95f, 0.69f, 0), V(0.9f, 0.46f, 0.46f), 0.05f, 1);
            for (int i = 0; i < n; i++) Mark(P3(m, V(i * 0.95f, 0, 0)), 0.6f);
            Blk(hp.x, hp.z, 0.65f);
        }
        // picnic blankets on the lawn
        Blanket(gp, V(3.4f, 0, 2.6f), 20f, kRed, kCream);
        Blanket(gp, V(9.0f, 0, 11.4f), -10f, kTeal, kYellow);
        Blanket(gp, V(-4.4f, 0, 14.4f), 35f, kPink, kCream);
        Blanket(gp, V(-12.0f, 0, 14.2f), -20f, kLilac, kCream);
        // benches, bins, pots, flower beds
        foreach (var (bp, yaw) in new[] { (V(-3.4f, 0, -2.2f), 90f), (V(3.6f, 0, 4.0f), -90f), (V(-5.0f, 0, 13.0f), 180f), (V(6.2f, 0, 13.0f), 180f), (V(-13.0f, 0, -12.0f), 0f), (V(7.0f, 0, -12.6f), 0f) })
        {
            if (!Ok(bp, 1.1f)) continue;
            Bench(gp, bp, yaw); Blk(bp.x, bp.z, 0.7f);
        }
        foreach (var bp in new[] { V(2.6f, 0, -9.4f), V(-3.0f, 0, 1.8f), V(14.0f, 0, -7.4f), V(5.4f, 0, 2.6f) }) { Bin(gp, bp); Blk(bp.x, bp.z, 0.4f); }
        foreach (var pp in new[] { V(-2.2f, 0, -13.7f), V(1.9f, 0, -13.9f), V(-2.6f, 0, 0.6f), V(2.6f, 0, 0.6f), V(-2.4f, 0, 3.6f), V(2.4f, 0, 3.6f) }) { Pot(gp, pp, 1.3f); Blk(pp.x, pp.z, 0.4f); }
        foreach (var (fp, w, d, yaw) in new[] { (V(-5.6f, 0, -12.6f), 2.6f, 1.0f, 0f), (V(5.8f, 0, -12.8f), 2.6f, 1.0f, 0f), (V(-8.4f, 0, -13.2f), 2.4f, 0.9f, 0f), (V(9.0f, 0, -13.4f), 2.4f, 0.9f, 0f), (V(-3.4f, 0, -0.6f), 2.2f, 1.0f, 0f), (V(3.6f, 0, 0.2f), 2.2f, 1.0f, 0f),
                                               (V(-7.0f, 0, -2.2f), 2.6f, 1.1f, 15f), (V(14.0f, 0, 12.0f), 2.4f, 1.0f, 90f), (V(-14.0f, 0, 6.0f), 2.4f, 1.0f, 90f) })
        {
            if (!Ok(fp, Mathf.Max(w, d) * 0.55f)) continue;
            FlowerBed(gp, fp, w, d, yaw);
            Blk(fp.x, fp.z, 0.8f);
        }
    }

    static void Blanket(Group g, Vector3 p, float yaw, Material a, Material b)
    {
        var m = TR(p, yaw);
        Bx(g[a], m, V(0, 0.02f, 0), V(2.0f, 0.03f, 1.6f), 0.012f, 1);
        for (int i = 0; i < 4; i++) Bx(g[b], m, V(-0.75f + i * 0.5f, 0.04f, 0), V(0.14f, 0.015f, 1.6f), 0.005f, 0);
        g[mWoodWarm].Lathe(P3(m, V(0.4f, 0.03f, 0.2f)), new[] { V2(0, 0), V2(0.24f, 0), V2(0.28f, 0.2f), V2(0, 0.2f) }, 12);
        g[cWhite].Lathe(P3(m, V(-0.4f, 0.04f, -0.2f)), Cyl(0.14f, 0.02f), 10);
        g[cRed].Ball(P3(m, V(-0.4f, 0.09f, -0.2f)), V(0.09f, 0.08f, 0.09f), 6);
        Mark(p, 1.3f);
    }

    // ---------- the backdrop: village, church, wheel, big top, hills, fences, trees ----------

    static void Cottage(Group g, Vector3 p, float yaw, float w, float d, int floors, Material wall, Material roof, Material trim)
    {
        var m = TR(p, yaw);
        float eave = 2.7f * floors + 0.2f, pitch = LR(34f, 42f), half = d / 2f, over = 0.5f, tp = Mathf.Tan(pitch * Mathf.Deg2Rad), rise = half * tp, ridge = eave + rise;
        float L = (half + over) / Mathf.Cos(pitch * Mathf.Deg2Rad);
        Bx(g[wall], m, V(0, eave / 2f, 0), V(w, eave, d), 0.05f, 0);
        Vector3 e0 = V(0, eave - over * tp, -half - over), e1 = V(0, eave - over * tp, half + over), r0 = V(0, ridge, 0);
        BxR(g[roof], m, (e0 + r0) / 2f + V(0, 0.09f, 0), V(-pitch, 0, 0), V(w + 2f * over, 0.18f, L), 0.03f, 0);
        BxR(g[roof], m, (e1 + r0) / 2f + V(0, 0.09f, 0), V(-pitch, 180, 0), V(w + 2f * over, 0.18f, L), 0.03f, 0);
        Bx(g[trim], m, V(0, ridge + 0.1f, 0), V(w + 2f * over, 0.16f, 0.22f), 0.05f, 0);
        var tri = new[] { V2(-half, eave), V2(half, eave), V2(0, ridge) };
        foreach (float gx in new[] { -w / 2f + 0.1f, w / 2f - 0.1f }) g[wall].Extrude(At(m, V(gx, 0, 0), V(0, 90, 0)), tri, 0.2f);
        for (int f = 0; f < floors; f++)
            foreach (float wx in new[] { -w * 0.28f, w * 0.28f })
            {
                float y = 1.5f + f * 2.7f;
                Bx(g[trim], m, V(wx, y, -d / 2f - 0.04f), V(1.0f, 1.3f, 0.1f), 0.02f, 0);
                Bx(g[mGlassWin], m, V(wx, y, -d / 2f - 0.1f), V(0.8f, 1.1f, 0.04f), 0f, 0);
                Bx(g[trim], m, V(wx, y - 0.7f, -d / 2f - 0.14f), V(1.15f, 0.08f, 0.2f), 0.02f, 0);
            }
        Bx(g[mWoodDark], m, V(0, 1.05f, -d / 2f - 0.06f), V(1.0f, 2.1f, 0.1f), 0.02f, 0);
        Bx(g[trim], m, V(0, 2.2f, -d / 2f - 0.1f), V(1.3f, 0.12f, 0.2f), 0.03f, 0);
        if (LRI(0, 2) == 0) { Bx(g[brickRed], m, V(w * 0.3f, ridge - 0.1f, 0.2f), V(0.7f, 1.6f, 0.7f), 0.03f, 0); Bx(g[trim], m, V(w * 0.3f, ridge + 0.78f, 0.2f), V(0.86f, 0.14f, 0.86f), 0.03f, 0); }
    }

    static void Backdrop(Transform t)
    {
        var bd = Node("Backdrop12", t);
        var g = new Group("village", bd, true, 0.25f) { shadows = true };
        var far = new Group("far", bd, false) { shadows = false };
        Material[] walls = { wallCream, wallPeach, wallMint, wallYellow, wallBlue, wallLilac, wallPink, brickTan, brickRed };
        Material[] roofs = { mShingleRed, mShingleBrown, mShingleGrey, mShingleTan };
        int wi = 0;
        // two lanes of cottages west and east of the field, a row behind the stage
        for (int i = 0; i < 9; i++)
        {
            foreach (float s in new[] { -1f, 1f })
            {
                float x = s * (31f + (i % 3) * 3.2f), z = -16f + i * 8.5f + (s > 0 ? 3f : 0f);
                Cottage(g, V(x, 0, z), s > 0 ? 90f : -90f, LR(8f, 11f), LR(7f, 9f), 1 + LRI(0, 2), walls[wi++ % walls.Length], roofs[LRI(0, roofs.Length)], mTrimWhite);
            }
        }
        for (int i = 0; i < 7; i++)
            Cottage(g, V(-34f + i * 11.5f, 0, 44f + (i % 2) * 5f), 0f, LR(9f, 12f), LR(7f, 9f), 1 + LRI(0, 3), walls[wi++ % walls.Length], roofs[LRI(0, roofs.Length)], mTrimWhite);
        // the church: a stone tower with a clock and a slate spire, a nave with a pitched roof
        Vector3 ch = V(-27f, 0, 36f);
        var cm = TR(ch, 0f);
        Bx(g[mStone], cm, V(0, 7f, 0), V(5f, 14f, 5f), 0.08f, 1);
        Bx(g[mStone], cm, V(0, 14.1f, 0), V(5.6f, 0.4f, 5.6f), 0.06f, 1);
        g[mShingleGrey].Lathe(P3(cm, V(0, 14.3f, 0)), new[] { V2(0, 0), V2(3.5f, 0), V2(3.5f, 0), V2(0, 9f) }, 4);
        foreach (float yaw2 in new[] { 0f, 90f, 180f, 270f })
        {
            var fm = cm * Matrix4x4.TRS(V(0, 0, 0), Quaternion.Euler(0, yaw2, 0), Vector3.one);
            g[E("t12_clock_face")].Lathe(fm * Matrix4x4.TRS(V(0, 11.2f, 2.52f), Quaternion.Euler(90, 0, 0), Vector3.one), new[] { V2(1.1f, 0), V2(0, 0) }, 20);
            Bx(g[mGlassWin], fm, V(0, 8.3f, 2.52f), V(0.9f, 1.8f, 0.1f), 0.02f, 0);
        }
        Cottage(g, ch + V(0, 0, -9f), 0f, 7f, 11f, 2, wallCream, mShingleGrey, mTrimWhite);
        g[mBrass].Ball(P3(cm, V(0, 23.5f, 0)), V(0.4f, 0.4f, 0.4f), 8);
        g.Flush();
        // the ferris wheel behind the stage (turns), the big top to the east
        Wheel(bd, V(-1.5f, 0, 27f), 8.4f);
        BigTop(bd, V(10.5f, 0, 21f));
        // hills melting into the haze, with houses and trees
        var hg = new Group("hills", bd, false) { shadows = false };
        Hill(hg, V(-24f, -8f, 62f), V(90f, 36f, 36f), hillGrass);
        Hill(hg, V(30f, -10f, 70f), V(100f, 40f, 38f), hillGrass2);
        Hill(hg, V(0f, -12f, 90f), V(130f, 46f, 40f), hillGrass);
        Hill(hg, V(-80f, -4f, 20f), V(40f, 14f, 90f), hillGrass2);
        Hill(hg, V(84f, -4f, 24f), V(40f, 14f, 90f), hillGrass);
        for (int i = 0; i < 26; i++)
        {
            float x = LR(-60f, 60f), z = LR(54f, 80f);
            float y = HillTop(x, z);
            if (y < 2f) continue;
            Cottage(far, V(x, y - 0.8f, z), LR(-20f, 20f), LR(6f, 9f), LR(5f, 7f), 1, E("t12_hill_wall_blue"), hillRoofA, mTrimWhite);
        }
        for (int i = 0; i < 60; i++)
        {
            float x = LR(-70f, 70f), z = LR(52f, 90f);
            float y = HillTop(x, z);
            if (y < 1f) continue;
            FarTree(far, V(x, y - 0.5f, z), LR(1.4f, 2.2f), E("t12_hill_leaf_a"), E("t12_hill_leaf_b"), E("t12_hill_leaf_c"));
        }
        hg.Flush(); far.Flush();
        // the field's edge: a post-and-rail fence with bunting flags, a hedge behind it and tall trees behind that
        var eg = new Group("edge", bd, true, 0.4f);
        var ec = new Group("edgecloth", bd, false);
        foreach (float s in new[] { -1f, 1f })
        {
            Fence(eg, V(s * 14.3f, 0, -15f), V(s * 14.3f, 0, 18f));
            Hedge(eg, V(s * 15.3f, 0, -15f), V(s * 15.3f, 0, 18f), 1.6f, 1.1f);
            Bunting(ec, V(s * 14.3f, 1.4f, -14f), V(s * 14.3f, 1.4f, 0f), 0.35f, cBlack, bunting, 0.3f, 0.36f);
            Bunting(ec, V(s * 14.3f, 1.4f, 0f), V(s * 14.3f, 1.4f, 14f), 0.35f, cBlack, bunting, 0.3f, 0.36f);
        }
        foreach (float xs in new[] { -1f, 1f })
        {
            Fence(eg, V(xs * 3.6f, 0, -15f), V(xs * 14.3f, 0, -15f));
            Hedge(eg, V(xs * 3.6f, 0, -16.2f), V(xs * 16f, 0, -16.2f), 1.6f, 1.1f);
        }
        // the back: a hedge line and a low stone wall with the stage's trailer in front
        Hedge(eg, V(-16f, 0, 19.6f), V(16f, 0, 19.6f), 1.8f, 1.2f);
        eg.Flush(); ec.Flush();
        // trees: a ring of full trees round the field (each its own fadeable object), then more behind
        var spots = new List<(Vector3 p, float s)>();
        for (int i = 0; i < 7; i++) { spots.Add((V(-19f - (i % 2) * 2.4f, 0, -12f + i * 4.6f), 1.2f + (i % 3) * 0.1f)); spots.Add((V(19.5f + (i % 2) * 2.2f, 0, -10f + i * 4.6f), 1.2f + (i % 3) * 0.1f)); }
        for (int i = 0; i < 6; i++) spots.Add((V(-17f + i * 6.8f, 0, 22.5f + (i % 2) * 2.4f), 1.4f));
        spots.Add((V(-6f, 0, -17.5f), 1.1f)); spots.Add((V(6f, 0, -17.5f), 1.1f)); spots.Add((V(-12f, 0, -18f), 1.2f)); spots.Add((V(12f, 0, -18f), 1.2f));
        foreach (var sp in spots) Tree(bd, sp.p, sp.s, 12, true);
    }

    static float HillTop(float x, float z)
    {
        // matches the three back hills' ellipsoids (centre, half-extents): the highest surface under (x, z)
        float best = -10f;
        foreach (var (c, e) in new[] { (V(-24f, -8f, 62f), V(45f, 18f, 18f)), (V(30f, -10f, 70f), V(50f, 20f, 19f)), (V(0f, -12f, 90f), V(65f, 23f, 20f)) })
        {
            float nx = (x - c.x) / e.x, nz = (z - c.z) / e.z, k = 1f - nx * nx - nz * nz;
            if (k > 0f) best = Mathf.Max(best, c.y + e.y * Mathf.Sqrt(k));
        }
        return best;
    }

    static void Hill(Group g, Vector3 c, Vector3 size, Material m)
    {
        g[m].Ball(c, size, 24);
    }

    static void Fence(Group g, Vector3 a, Vector3 b)
    {
        Vector3 d = b - a; float len = d.magnitude; Vector3 dir = d / len;
        int n = Mathf.RoundToInt(len / 2.2f);
        for (int i = 0; i <= n; i++) { Vector3 p = a + dir * (len * i / n); Rod(g[mWoodWarm], p, p + V(0, 1.25f, 0), 0.12f, 1); }
        foreach (float y in new[] { 0.45f, 0.95f }) Rod(g[mWoodWarm], a + V(0, y, 0), b + V(0, y, 0), 0.07f, 1);
    }

}
