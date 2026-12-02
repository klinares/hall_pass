// Phase 12.3 (V12C): the festival's built things (arch, stalls, tents, trucks, stage, maypole). Part of Festival12Builder.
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
    // ---------- the welcome arch ----------

    static void Gate(Transform t)
    {
        var g = new Group("gate", t, false);
        const float z = -4f;
        var m0 = TR(V(0, 0, z));
        foreach (float s in new[] { -1f, 1f })
        {
            float x = s * 3.4f;
            Bx(g[mStone], m0, V(x, 0.2f, 0), V(1.1f, 0.4f, 1.1f), 0.05f, 2);
            Bx(g[mStone], m0, V(x, 0.46f, 0), V(0.84f, 0.12f, 0.84f), 0.04f, 2);
            for (int i = 0; i < 6; i++)
                g[i % 2 == 0 ? pCoral : pCream].Lathe(V(x, 0.52f + i * 0.85f, z), new[] { V2(0, 0), V2(0.36f, 0), V2(0.36f, 0), V2(0.36f, 0.85f), V2(0.36f, 0.85f), V2(0, 0.85f) }, 16);
            float top = 0.52f + 6 * 0.85f;
            g[mStone].Lathe(V(x, top, z), new[] { V2(0.36f, 0), V2(0.52f, 0.14f), V2(0.52f, 0.14f), V2(0.52f, 0.3f), V2(0.52f, 0.3f), V2(0.4f, 0.36f), V2(0.4f, 0.36f), V2(0, 0.36f) }, 16);
            g[mBrass].Ball(V(x, top + 0.62f, z), V(0.5f, 0.5f, 0.5f), 12);
            // the banner pole beside it with a swallow-tail pennant and a sun
            float bx = s * 4.9f;
            g[mWoodWarm].Lathe(V(bx, 0, z + 0.1f), new[] { V2(0, 0), V2(0.16f, 0), V2(0.16f, 0), V2(0.09f, 0.3f), V2(0.07f, 5.4f), V2(0.1f, 5.45f), V2(0, 5.5f) }, 10);
            Rod(g[mBrass], V(bx - 0.75f, 5.1f, z + 0.1f), V(bx + 0.75f, 5.1f, z + 0.1f), 0.06f);
            var pm = Matrix4x4.TRS(V(bx, 5.05f, z + 0.1f), Quaternion.identity, Vector3.one);
            g[kTeal].Extrude(pm, new[] { V2(-0.7f, 0), V2(0.7f, 0), V2(0.7f, -2.5f), V2(0f, -1.95f), V2(-0.7f, -2.5f) }, 0.045f);
            var sm = Matrix4x4.TRS(V(bx, 4.0f, z + 0.1f - 0.04f), Quaternion.Euler(-90, 0, 0), Vector3.one);
            g[mGlowSun].Lathe(sm, new[] { V2(0.42f, 0), V2(0, 0) }, 20);
            for (int i = 0; i < 12; i++)
            {
                float a = i * 30f * Mathf.Deg2Rad;
                Rod(g[mGlowRay], V(bx + Mathf.Cos(a) * 0.52f, 4.0f + Mathf.Sin(a) * 0.52f, z + 0.04f), V(bx + Mathf.Cos(a) * 0.68f, 4.0f + Mathf.Sin(a) * 0.68f, z + 0.04f), 0.07f, 0);
            }
            Mark(V(bx, 0, z), 0.6f); Mark(V(x, 0, z), 0.7f);
        }
        // the arch between the posts: a teal iron curve with bulbs, and a gold sun hanging from the middle
        var curve = Bez(V(-3.4f, 6.35f, z), V(-2.4f, 8.6f, z), V(2.4f, 8.6f, z), V(3.4f, 6.35f, z), 18);
        for (int i = 0; i + 1 < curve.Count; i++) Rod(g[pTeal], curve[i], curve[i + 1], 0.2f);
        for (int i = 0; i < curve.Count; i += 1) { g[mGlowBulb].Ball(curve[i] + V(0, 0.18f, -0.06f), V(0.16f, 0.2f, 0.16f), 6); Bulbs.Add(curve[i]); }
        var mid = curve[curve.Count / 2];
        Rod(g[mBrass], mid, mid + V(0, -0.5f, 0), 0.06f);
        var med = Matrix4x4.TRS(mid + V(0, -1.55f, -0.1f), Quaternion.Euler(-90, 0, 0), Vector3.one);
        g[mBrass].Lathe(med, new[] { V2(1.1f, 0), V2(0, 0) }, 28);
        g[mGlowSun].Lathe(At(med, V(0, 0.02f, 0)), new[] { V2(0.92f, 0), V2(0, 0) }, 28);
        for (int i = 0; i < 16; i++)
        {
            float a = i * 22.5f * Mathf.Deg2Rad;
            Vector3 c0 = mid + V(0, -1.55f, 0);
            Rod(g[mGlowRay], c0 + V(Mathf.Cos(a) * 1.25f, Mathf.Sin(a) * 1.25f, -0.08f), c0 + V(Mathf.Cos(a) * 1.75f, Mathf.Sin(a) * 1.75f, -0.08f), 0.11f, 0);
        }
        // a stone kerb strip across the boardwalk at the arch
        Bx(g[mCurb], m0, V(0, 0.045f, 0), V(3.2f, 0.09f, 0.3f), 0.03f, 1);
        g.FlushAs(Solo("Gate"));
    }

    // ---------- stalls ----------

    static readonly List<(Vector3 p, float yaw, string who)> s_Stalls = new List<(Vector3, float, string)>();

    static void MakeStalls(Transform t)
    {
        s_Stalls.Clear();
        // the lemonade stall and the sweet stall keep their live places (and blockers); the rest stand round the field's edge on the side of the cow-path
        Stall(t, V(-6.6f, 0, -6.4f), 0f, aYellowWhite, pYellow, 0, "Folk12_Grandma");
        Stall(t, V(4.2f, 0, -7.2f), 0f, aRedWhite, pPink, 1, "Folk12_Grandpa");
        Stall(t, V(-16.2f, 0, -8.6f), -90f, aTealWhite, pTeal, 2, "Folk12_Dad");
        Stall(t, V(-16.2f, 0, -2.4f), -90f, aPeachWhite, pOrange, 3, "Folk12_Mom");
        Stall(t, V(16.2f, 0, -9.2f), 90f, aBlueWhite, pLilac, 4, "Folk12_Mom");
        Stall(t, V(16.2f, 0, 5.8f), 90f, aMintWhite, pTeal, 0, "Folk12_Grandpa");
        Stall(t, V(-15.8f, 0, 15.5f), -90f, aRedWhite, pCoral, 1, "Folk12_Dad");
        Stall(t, V(16.0f, 0, 12.6f), 90f, aYellowWhite, pCoral, 2, "Folk12_Grandma");
    }

    static void Stall(Transform t, Vector3 p, float yaw, Material canopy, Material paint, int kind, string keeper)
    {
        var g = new Group("stall", t, false);
        var m = TR(p, yaw);
        s_Stalls.Add((p, yaw, keeper));
        foreach (var (x, z) in new[] { (-1.5f, -1.05f), (1.5f, -1.05f), (-1.5f, 0.95f), (1.5f, 0.95f) }) Rod(g[mWoodWarm], V3(m, x, 0, z), V3(m, x, 2.55f, z), 0.1f);
        Bx(g[paint], m, V(0, 0.5f, -0.62f), V(3.0f, 1.0f, 0.7f), 0.05f);
        for (int i = 0; i < 3; i++) Bx(g[pCream], m, V(-1.0f + i * 1.0f, 0.5f, -0.975f), V(0.8f, 0.6f, 0.04f), 0.02f, 1);
        Bx(g[mBoards], m, V(0, 1.045f, -0.62f), V(3.2f, 0.07f, 0.95f), 0.03f);
        Bx(g[mWoodWarm], m, V(0, 1.4f, 0.97f), V(3.0f, 2.8f, 0.06f), 0.02f);
        foreach (float y in new[] { 1.55f, 2.05f }) Bx(g[mWoodWarm], m, V(0, y, 0.78f), V(2.9f, 0.06f, 0.36f), 0.02f);
        // the pitched canopy (cloth with stripes running down the slope) and a scalloped valance
        var grid = new Vector3[9, 6];
        for (int i = 0; i < 9; i++)
            for (int j = 0; j < 6; j++)
            {
                float u = i / 8f, v = j / 5f;
                grid[i, j] = V3(m, Mathf.Lerp(-1.75f, 1.75f, u), Mathf.Lerp(3.05f, 2.5f, v) + 0.1f * Mathf.Sin(Mathf.PI * v), Mathf.Lerp(1.15f, -1.5f, v));
            }
        g[canopy].SheetArc(grid, 0.03f, 0, 1f / 3.2f, 1f / 3.2f);
        var val = new Vector3[17, 2];
        for (int i = 0; i < 17; i++)
        {
            float x = Mathf.Lerp(-1.75f, 1.75f, i / 16f);
            float sc = 0.1f * (1f - Mathf.Abs(Mathf.Sin(Mathf.PI * (x + 1.75f) / 0.875f)));
            val[i, 0] = V3(m, x, 2.5f, -1.5f); val[i, 1] = V3(m, x, 2.12f - sc, -1.53f);
        }
        g[canopy].SheetArc(val, 0.025f, 0, 1f / 3.2f, 1f / 3.2f);
        Rod(g[mWoodWarm], V3(m, -1.75f, 2.5f, -1.5f), V3(m, 1.75f, 2.5f, -1.5f), 0.06f);
        // a hanging lantern string under the front edge
        for (int i = 0; i < 4; i++) { Vector3 b = V3(m, -1.2f + i * 0.8f, 2.28f, -1.28f); g[mGlowBulb].Ball(b, V(0.13f, 0.17f, 0.13f), 6); Bulbs.Add(b); }
        // goods
        switch (kind)
        {
            case 0:   // lemonade: jugs, a crate of lemons, a giant lemon on top
                for (int i = 0; i < 3; i++) g[pCream].Lathe(V3(m, -1.0f + i * 0.5f, 1.08f, -0.55f), new[] { V2(0, 0), V2(0.12f, 0), V2(0.15f, 0.3f), V2(0.1f, 0.38f), V2(0.07f, 0.44f), V2(0.07f, 0.5f), V2(0, 0.5f) }, 10);
                Bx(g[mWoodWarm], m, V(0.9f, 1.18f, -0.55f), V(0.8f, 0.18f, 0.6f), 0.02f);
                for (int i = 0; i < 9; i++) g[mLemon].Ball(V3(m, 0.9f + Rnd(-0.28f, 0.28f), 1.34f + Rnd(0, 0.07f), -0.55f + Rnd(-0.2f, 0.2f)), Vector3.one * 0.17f, 6);
                g[mLemon].Ball(V3(m, 0, 3.35f, -0.3f), V(0.9f, 0.7f, 0.7f), 10);
                g[mLeaf1].Ball(V3(m, 0.38f, 3.55f, -0.3f), V(0.3f, 0.12f, 0.2f), 6);
                break;
            case 1:   // sweets: tall jars, cupcakes, candy floss on a stand
                for (int i = 0; i < 4; i++)
                {
                    g[i % 2 == 0 ? cPink : cYellow].Lathe(V3(m, -1.1f + i * 0.45f, 1.08f, -0.55f), new[] { V2(0, 0), V2(0.13f, 0), V2(0.13f, 0.42f), V2(0.1f, 0.46f), V2(0.1f, 0.5f), V2(0, 0.5f) }, 10);
                    g[cWhite].Lathe(V3(m, -1.1f + i * 0.45f, 1.58f, -0.55f), Cyl(0.11f, 0.05f), 10);
                }
                for (int i = 0; i < 5; i++)
                {
                    Vector3 c = V3(m, 0.35f + i * 0.24f, 1.08f, -0.5f);
                    g[mWoodWarm].Lathe(c, new[] { V2(0.07f, 0), V2(0.09f, 0.1f), V2(0, 0.1f) }, 8);
                    g[i % 2 == 0 ? cPink : kCream].Ball(c + V(0, 0.15f, 0), V(0.15f, 0.12f, 0.15f), 8);
                }
                g[cWhite].Lathe(V3(m, 1.2f, 1.08f, -0.7f), Cyl(0.03f, 0.55f), 6);
                g[cPink].Ball(V3(m, 1.2f, 1.78f, -0.7f), V(0.4f, 0.34f, 0.4f), 8);
                break;
            case 2:   // bakery: loaves and baguettes in baskets
                for (int i = 0; i < 3; i++)
                {
                    g[mWoodWarm].Lathe(V3(m, -1.0f + i * 0.9f, 1.08f, -0.55f), new[] { V2(0, 0), V2(0.28f, 0), V2(0.34f, 0.18f), V2(0, 0.18f) }, 12);
                    for (int k = 0; k < 4; k++) g[mWoodDark].Ball(V3(m, -1.0f + i * 0.9f + Rnd(-0.18f, 0.18f), 1.3f, -0.55f + Rnd(-0.14f, 0.14f)), V(0.3f, 0.16f, 0.2f), 7);
                }
                for (int i = 0; i < 4; i++) Rod(g[mWoodDark], V3(m, 0.6f + i * 0.1f, 1.8f, 0.78f), V3(m, 0.75f + i * 0.1f, 2.4f, 0.78f), 0.09f);
                break;
            case 3:   // flowers: buckets of blooms
                for (int i = 0; i < 4; i++)
                {
                    Vector3 c = V3(m, -1.1f + i * 0.75f, 1.08f, -0.55f);
                    g[cTeal].Lathe(c, new[] { V2(0, 0), V2(0.2f, 0), V2(0.26f, 0.38f), V2(0.26f, 0.4f), V2(0.2f, 0.4f), V2(0, 0.3f) }, 12);
                    g[mLeaf2].Ball(c + V(0, 0.42f, 0), V(0.5f, 0.3f, 0.5f), 7);
                    Drift(g, c + V(0, 0.48f, 0), 0.25f, 14, Flowers[(i * 2 + 1) % Flowers.Length], i % 3 == 2);
                }
                break;
            default:  // fruit: crates of apples and oranges
                for (int i = 0; i < 3; i++)
                {
                    Vector3 c = V3(m, -1.0f + i * 1.0f, 1.08f, -0.55f);
                    Bx(g[mWoodWarm], m, V(-1.0f + i * 1.0f, 1.18f, -0.55f), V(0.8f, 0.18f, 0.6f), 0.02f);
                    Material fr = i == 0 ? cRed : i == 1 ? cOrange : cGreen;
                    for (int k = 0; k < 9; k++) g[fr].Ball(c + V(Rnd(-0.28f, 0.28f), 0.34f + Rnd(0, 0.06f), Rnd(-0.2f, 0.2f)), Vector3.one * 0.17f, 6);
                }
                break;
        }
        // crates beside the stall and a hanging sign board
        Bx(g[mWoodWarm], m, V(-1.95f, 0.25f, 0.2f), V(0.6f, 0.5f, 0.5f), 0.03f);
        Bx(g[mWoodWarm], m, V(-1.95f, 0.7f, 0.2f), V(0.5f, 0.4f, 0.45f), 0.03f);
        Bx(g[paint], m, V(0, 2.3f, 1.0f), V(1.4f, 0.4f, 0.05f), 0.02f, 1);
        Mark(p, 2.0f);
        g.FlushAs(Solo("Stall"));
    }

    // ---------- tents ----------

    static void MakeTents(Transform t)
    {
        Tent(t, V(-10.8f, 0, -6.2f), 3.6f, 3.0f, 5.2f, aRedWhite, kCream, 0f);
        Tent(t, V(-8.0f, 0, -10.8f), 3.4f, 3.0f, 4.8f, aTealWhite, kCream, 0f);
        Tent(t, V(8.2f, 0, 6.8f), 3.8f, 3.2f, 5.4f, aYellowWhite, kCream, 0f);
        Tent(t, V(12.0f, 0, 2.6f), 3.2f, 2.8f, 4.9f, aPeachWhite, kCream, 0f);
    }

    static void Tent(Transform t, Vector3 p, float w, float d, float roofH, Material roof, Material wall, float yaw)
    {
        var g = new Group("tent", t, false);
        var m = TR(p, yaw);
        float hw = w / 2f, hd = d / 2f, wallH = 2.3f, ov = 0.25f;
        foreach (var (x, z) in new[] { (-hw, -hd), (hw, -hd), (-hw, hd), (hw, hd) }) Rod(g[mWoodWarm], V3(m, x, 0, z), V3(m, x, wallH + 0.1f, z), 0.1f);
        Rod(g[mWoodWarm], V3(m, 0, 0, 0), V3(m, 0, roofH + 0.35f, 0), 0.08f);
        // walls: back and sides in plain cloth (cream), the front open
        Bx(g[wall], m, V(0, wallH / 2f, hd), V(w, wallH, 0.05f), 0.01f, 0);
        Bx(g[wall], m, V(-hw, wallH / 2f, 0), V(0.05f, wallH, d), 0.01f, 0);
        Bx(g[wall], m, V(hw, wallH / 2f, 0), V(0.05f, wallH, d), 0.01f, 0);
        // the striped pyramid roof: four sheets from the eaves to the peak
        Vector3[] c = { V(-hw - ov, wallH, -hd - ov), V(hw + ov, wallH, -hd - ov), V(hw + ov, wallH, hd + ov), V(-hw - ov, wallH, hd + ov) };
        Vector3 apex = V(0, roofH, 0);
        for (int e = 0; e < 4; e++)
        {
            Vector3 s0 = c[e], s1 = c[(e + 1) % 4];
            var grid = new Vector3[9, 5];
            for (int i = 0; i < 9; i++)
                for (int j = 0; j < 5; j++)
                {
                    float u = i / 8f, v = j / 4f;
                    Vector3 edge = Vector3.Lerp(s0, s1, u);
                    Vector3 q = Vector3.Lerp(edge, apex, v);
                    q.y += 0.14f * Mathf.Sin(Mathf.PI * v) * (1f - v) ;   // a little belly in the cloth
                    grid[i, j] = P3(m, q);
                }
            g[roof].SheetArc(grid, 0.03f, 0, 1f / 3.2f, 1f / 3.2f);
            var val = new Vector3[17, 2];
            for (int i = 0; i < 17; i++)
            {
                float u = i / 16f;
                Vector3 top = Vector3.Lerp(s0, s1, u);
                float sc = 0.09f * (1f - Mathf.Abs(Mathf.Sin(Mathf.PI * u * (Vector3.Distance(s0, s1) / 0.8f))));
                Vector3 outward = (top - V(0, top.y, 0)).normalized;
                val[i, 0] = P3(m, top); val[i, 1] = P3(m, top + V(0, -0.34f - sc, 0));
            }
            g[roof].SheetArc(val, 0.025f, 0, 1f / 3.2f, 1f / 3.2f);
        }
        g[mBrass].Ball(P3(m, V(0, roofH + 0.55f, 0)), V(0.3f, 0.3f, 0.3f), 10);
        Rod(g[mBrass], P3(m, V(0, roofH, 0)), P3(m, V(0, roofH + 0.4f, 0)), 0.05f);
        // the front drapes tied back with a ribbon
        foreach (float s in new[] { -1f, 1f })
        {
            Bx(g[wall], m, V(s * (hw - 0.14f), wallH * 0.5f, -hd), V(0.28f, wallH * 0.92f, 0.12f), 0.05f, 2);
            Bx(g[roof == aRedWhite ? kRed : kTeal], m, V(s * (hw - 0.14f), 1.0f, -hd - 0.07f), V(0.32f, 0.07f, 0.16f), 0.03f, 1);
        }
        // inside: a trestle table with a cloth and goods, a lantern
        Bx(g[mWoodWarm], m, V(0, 0.45f, hd - 0.75f), V(w - 0.7f, 0.9f, 0.7f), 0.03f);
        Bx(g[roof == aRedWhite ? kRed : kCream], m, V(0, 0.9f, hd - 0.75f), V(w - 0.6f, 0.04f, 0.82f), 0.02f, 1);
        for (int i = 0; i < 5; i++) g[i % 2 == 0 ? cPink : cYellow].Ball(P3(m, V(-w / 2f + 0.7f + i * ((w - 1.4f) / 4f), 1.05f, hd - 0.75f)), Vector3.one * 0.26f, 8);
        Vector3 lan = P3(m, V(0, wallH - 0.4f, 0)); g[mGlowBulb].Ball(lan, V(0.25f, 0.32f, 0.25f), 8); Bulbs.Add(lan);
        Mark(p, Mathf.Max(w, d) * 0.62f);
        g.FlushAs(Solo("Tent"));
    }

    // ---------- food trucks ----------

    static void MakeTrucks(Transform t)
    {
        Truck(t, V(4.8f, 0, -1.4f), pCoral, aYellowWhite, pYellow, true);
        Truck(t, V(10.2f, 0, -1.4f), pTeal, aTealWhite, pPink, false);
        // the shuttle that waits by the way out: a smooth little van
        Shuttle(t, V(11.2f, 0, -13.0f), 90f);
    }

    static void Truck(Transform t, Vector3 p, Material body, Material awning, Material accent, bool burger)
    {
        var g = new Group("truck", t, false);
        var m = TR(p);
        Bx(g[body], m, V(-0.55f, 1.6f, 0), V(3.7f, 2.3f, 2.2f), 0.26f, 2);                          // box
        Bx(g[body], m, V(1.95f, 1.1f, 0), V(1.4f, 1.55f, 2.1f), 0.22f, 2);                           // cab
        BxR(g[mGlassWin], m, V(2.55f, 1.55f, 0), V(0, 0, -14f), V(0.08f, 0.8f, 1.7f), 0.03f, 1);       // windscreen
        Bx(g[accent], m, V(-0.55f, 0.75f, -1.12f), V(3.72f, 0.28f, 0.04f), 0.01f, 1);                // stripe
        Bx(g[accent], m, V(-0.55f, 0.75f, 1.12f), V(3.72f, 0.28f, 0.04f), 0.01f, 1);
        Bx(g[mSteel], m, V(2.68f, 0.5f, 0), V(0.2f, 0.26f, 2.1f), 0.08f, 2);
        Bx(g[mSteel], m, V(-2.42f, 0.5f, 0), V(0.14f, 0.24f, 2.1f), 0.06f, 2);
        foreach (float z in new[] { -0.7f, 0.7f }) g[cWhite].Ball(P3(m, V(2.68f, 0.95f, z)), V(0.22f, 0.22f, 0.22f), 8);
        foreach (float wx in new[] { -1.3f, 1.85f })
            foreach (float wz in new[] { -1.12f, 1.12f })
            {
                Vector3 c = P3(m, V(wx, 0.42f, wz));
                var wm = Matrix4x4.TRS(c, Quaternion.Euler(90, 0, 0), Vector3.one);
                g[cTyre].Lathe(wm, Torus(0.31f, 0.11f, 8), 18);
                g[mSteel].Lathe(wm, new[] { V2(0, 0.1f), V2(0.2f, 0.1f), V2(0.2f, 0.1f), V2(0.2f, -0.1f), V2(0, -0.1f) }, 10);
                Bx(g[cBlack], m, V(wx, 0.62f, wz * 1.0f), V(0.9f, 0.5f, 0.16f), 0.05f, 1);          // wheel arch shadow
            }
        // the serving hatch on the camera side: a glowing opening, a counter shelf, a striped awning
        Bx(g[mGlowBulb], m, V(-0.55f, 1.9f, -1.115f), V(2.3f, 0.95f, 0.05f), 0.04f, 1);
        Bx(g[mBoards], m, V(-0.55f, 1.4f, -1.4f), V(2.5f, 0.07f, 0.6f), 0.03f);
        Bx(g[pCream], m, V(-0.55f, 1.35f, -1.12f), V(2.5f, 0.14f, 0.06f), 0.02f, 1);
        var grid = new Vector3[9, 5];
        for (int i = 0; i < 9; i++)
            for (int j = 0; j < 5; j++)
            {
                float u = i / 8f, v = j / 4f;
                grid[i, j] = V3(m, Mathf.Lerp(-1.95f, 0.85f, u), Mathf.Lerp(2.62f, 2.3f, v) + 0.08f * Mathf.Sin(Mathf.PI * v), Mathf.Lerp(-1.05f, -2.05f, v));
            }
        g[awning].SheetArc(grid, 0.03f, 0, 1f / 3.2f, 1f / 3.2f);
        var val = new Vector3[15, 2];
        for (int i = 0; i < 15; i++)
        {
            float x = Mathf.Lerp(-1.95f, 0.85f, i / 14f);
            float sc = 0.09f * (1f - Mathf.Abs(Mathf.Sin(Mathf.PI * (x + 1.95f) / 0.7f)));
            val[i, 0] = V3(m, x, 2.3f, -2.05f); val[i, 1] = V3(m, x, 1.98f - sc, -2.08f);
        }
        g[awning].SheetArc(val, 0.025f, 0, 1f / 3.2f, 1f / 3.2f);
        foreach (float x in new[] { -1.95f, 0.85f }) Rod(g[mWoodWarm], V3(m, x, 2.3f, -2.05f), V3(m, x, 1.3f, -2.1f), 0.05f);
        // the menu board
        Bx(g[cBlack], m, V(1.0f, 1.9f, -1.14f), V(0.7f, 0.9f, 0.05f), 0.03f, 1);
        for (int i = 0; i < 3; i++) Bx(g[i == 0 ? pYellow : cWhite], m, V(1.0f, 2.15f - i * 0.25f, -1.18f), V(0.5f - i * 0.08f, 0.07f, 0.03f), 0.01f, 0);
        // roof sign
        if (burger)
        {
            Vector3 b = P3(m, V(-0.55f, 2.75f, 0));
            g[mWoodDark].Lathe(b, new[] { V2(0, 0), V2(0.66f, 0), V2(0.7f, 0.1f), V2(0.7f, 0.25f), V2(0.62f, 0.34f), V2(0, 0.34f) }, 18);
            g[mLeaf1].Lathe(b + V(0, 0.34f, 0), new[] { V2(0, 0), V2(0.74f, 0), V2(0.78f, 0.06f), V2(0.7f, 0.12f), V2(0, 0.12f) }, 18);
            g[cBrown].Lathe(b + V(0, 0.46f, 0), new[] { V2(0, 0), V2(0.68f, 0), V2(0.7f, 0.12f), V2(0, 0.14f) }, 18);
            g[pOrange].Lathe(b + V(0, 0.6f, 0), new[] { V2(0, 0), V2(0.72f, 0), V2(0.74f, 0.18f), V2(0.56f, 0.5f), V2(0.2f, 0.66f), V2(0, 0.68f) }, 18);
            for (int i = 0; i < 8; i++) g[cWhite].Ball(b + V(Mathf.Cos(i * 0.8f) * 0.32f, 1.2f, Mathf.Sin(i * 0.8f) * 0.32f), V(0.07f, 0.04f, 0.04f), 4);
        }
        else
        {
            Vector3 b = P3(m, V(-0.55f, 2.75f, 0));
            g[mWoodWarm].Lathe(b, new[] { V2(0, 0.0f), V2(0.5f, 1.0f), V2(0.5f, 1.0f), V2(0, 1.0f) }, 8);   // waffle cone, point down
            var cone = new[] { V2(0.5f, 1.0f), V2(0, 0f) };
            g[mWoodWarm].Lathe(b + V(0, 0.02f, 0), new[] { V2(0, 0), V2(0.5f, 1.0f), V2(0, 1.0f) }, 14);
            g[cPink].Ball(b + V(0, 1.15f, 0), V(1.1f, 0.9f, 1.1f), 12);
            g[pLilac].Ball(b + V(0, 1.75f, 0), V(0.85f, 0.72f, 0.85f), 12);
            g[cRed].Ball(b + V(0.0f, 2.2f, 0), V(0.24f, 0.24f, 0.24f), 8);
        }
        foreach (float z in new[] { -0.9f, 0.9f }) Rod(g[mSteel], V3(m, -1.6f, 2.75f, z), V3(m, 0.5f, 2.75f, z), 0.05f);
        BlockLineNoop();
        Mark(p + V(0, 0, 0), 2.7f);
        g.FlushAs(Solo("Truck"));
    }

    static void BlockLineNoop() { }

    static void Shuttle(Transform t, Vector3 p, float yaw)
    {
        var g = new Group("shuttle", t, false);
        var m = TR(p, yaw);
        Bx(g[pTeal], m, V(0, 0.8f, 0), V(1.9f, 0.9f, 4.4f), 0.28f, 2);
        Bx(g[pTeal], m, V(0, 1.45f, -0.2f), V(1.75f, 0.7f, 2.8f), 0.3f, 2);
        Bx(g[mGlassWin], m, V(0, 1.5f, -0.2f), V(1.78f, 0.45f, 2.6f), 0.18f, 2);
        Bx(g[pYellow], m, V(0, 0.95f, 0), V(1.93f, 0.12f, 4.42f), 0.04f, 1);
        foreach (float wz in new[] { -1.4f, 1.4f })
            foreach (float s in new[] { -1f, 1f })
            {
                var wm = Matrix4x4.TRS(P3(m, V(s * 0.95f, 0.32f, wz)), Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(0, 0, 90), Vector3.one);
                g[cTyre].Lathe(wm, Torus(0.24f, 0.09f, 8), 14);
            }
        g[mGlowBulb].Ball(P3(m, V(-0.55f, 0.7f, 2.2f)), V(0.2f, 0.2f, 0.12f), 6); g[mGlowBulb].Ball(P3(m, V(0.55f, 0.7f, 2.2f)), V(0.2f, 0.2f, 0.12f), 6);
        Mark(p, 2.4f);
        g.FlushAs(Solo("Shuttle"));
    }

    // ---------- the maypole ----------

    static readonly Vector3 MayPos = V(-0.2f, 0, 9.4f);

    static void Maypole(Transform t)
    {
        var g = new Group("maypole", t, false);
        Vector3 p = MayPos;
        g[mStone].Lathe(p, new[] { V2(0, 0), V2(0.95f, 0), V2(0.95f, 0.2f), V2(0.6f, 0.34f), V2(0.5f, 0.5f), V2(0, 0.5f) }, 20);
        for (int i = 0; i < 12; i++) g[i % 2 == 0 ? pCoral : pCream].Lathe(p + V(0, 0.5f + i * 0.5f, 0), new[] { V2(0, 0), V2(0.12f, 0), V2(0.12f, 0), V2(0.12f, 0.5f), V2(0.12f, 0.5f), V2(0, 0.5f) }, 10);
        float top = 6.6f;
        g[mBrass].Lathe(p + V(0, top, 0), new[] { V2(0.15f, 0), V2(0.5f, 0.1f), V2(0.5f, 0.1f), V2(0.5f, 0.2f), V2(0.5f, 0.2f), V2(0.14f, 0.3f), V2(0, 0.3f) }, 14);
        g[mGlowSun].Ball(p + V(0, top + 0.55f, 0), V(0.5f, 0.5f, 0.5f), 10);
        Material[] rib = { kCoral, kYellow, kTeal, kLilac, kOrange, kPink };
        for (int i = 0; i < 12; i++)
        {
            float a = i * 30f * Mathf.Deg2Rad;
            Vector3 d = V(Mathf.Cos(a), 0, Mathf.Sin(a));
            var grid = new Vector3[2, 7];
            for (int j = 0; j < 7; j++)
            {
                float v = j / 6f;
                Vector3 q = p + d * Mathf.Lerp(0.3f, 2.6f, v * (2f - v) * 0.5f + v * 0.5f) + V(0, Mathf.Lerp(top + 0.1f, 2.4f, v) + 0.2f * Mathf.Sin(v * Mathf.PI * 2f), 0) + Quaternion.Euler(0, 90, 0) * d * (0.35f * Mathf.Sin(v * 3f + i));
                Vector3 side = Vector3.Cross(Vector3.up, d) * 0.07f;
                grid[0, j] = q - side; grid[1, j] = q + side;
            }
            g[rib[i % rib.Length]].Sheet(grid, 0.012f, 0, 1f, 1f);
        }
        Blk(p.x, p.z, 0.75f);
        Mark(p, 2.4f);
        g.FlushAs(Solo("Maypole"));
    }
}
