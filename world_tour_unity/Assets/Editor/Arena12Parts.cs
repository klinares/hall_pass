// Phase 12.3 (V12C): the arena's stage, rig, props, entrance and people. Part of Arena12Builder.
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

public static partial class Arena12Builder
{
    static void Truss(Group g, Vector3 a, Vector3 b, Vector3 up, float width)
    {
        Vector3 top = up * width / 2f, bot = -up * width / 2f;
        Rod(g[mSteel], a + top, b + top, 0.1f); Rod(g[mSteel], a + bot, b + bot, 0.1f);
        int n = Mathf.Max(2, Mathf.RoundToInt((b - a).magnitude / width));
        for (int i = 0; i < n; i++)
        {
            var p0 = Vector3.Lerp(a, b, i / (float)n); var p1 = Vector3.Lerp(a, b, (i + 1) / (float)n);
            if (i % 2 == 0) Rod(g[mSteel], p0 + bot, p1 + top, 0.055f); else Rod(g[mSteel], p0 + top, p1 + bot, 0.055f);
        }
    }

    static GameObject StarObj(string name, Transform parent, Vector3 pos, Vector3 euler, Vector3 scale, Material m)
    {
        var star = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/World/Prefabs/Meshes/MarkerStar.asset");
        var go = new GameObject(name); go.transform.SetParent(parent, false);
        go.transform.position = pos; go.transform.rotation = Quaternion.Euler(euler); go.transform.localScale = scale;
        go.AddComponent<MeshFilter>().sharedMesh = star;
        var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off;
        GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.ContributeGI | StaticEditorFlags.ReflectionProbeStatic);
        return go;
    }

    /// <summary>New housings (and glowing lenses) on the live Spot/Sweep roots: built in the root's frame, the beam runs along +z.</summary>
    static void Housings(string prefix, Material[] lens, float size)
    {
        int i = 0;
        foreach (Transform sp in s_Keep12)
        {
            if (!sp.name.StartsWith(prefix)) continue;
            var hg = new Group("lamp_" + sp.name, sp, false) { shadows = true };
            var zm = Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(90, 0, 0), Vector3.one * size);
            hg[cBlack].Lathe(zm, new[] { V2(0, 0), V2(0.17f, 0), V2(0.17f, 0), V2(0.22f, 0.4f), V2(0.22f, 0.4f), V2(0.19f, 0.47f), V2(0.19f, 0.47f), V2(0, 0.47f) }, 14);
            hg[lens[i % lens.Length]].Lathe(At(zm, V(0, 0.48f, 0)), new[] { V2(0.17f, 0), V2(0, 0) }, 14);
            hg[mSteel].Lathe(At(zm, V(0, -0.06f, 0)), new[] { V2(0.08f, 0), V2(0.08f, 0.1f), V2(0, 0.1f) }, 8);
            hg.Flush();
            i++;
        }
    }

    // ---------- the stage ----------

    static void Stage(Transform t)
    {
        const float cx = 0f, cz = 11.2f, h = 0.7f, hw = 8f, hd = 2.4f, sz = 14.2f;
        var g = new Group("stage", t, true, 0.6f);
        var gl = new Group("stageglow", t, true, 0.4f) { shadows = false };
        float front = cz - hd;
        var deckM = C("ar_deck", "#14163c", 0.8f);
        g[mPanelDark].Box(V(cx, (h - 0.06f) / 2f, cz), V(2 * hw - 0.1f, h - 0.06f, 2 * hd - 0.1f), 0f, 0, 0);
        g[deckM].Box(V(cx, h - 0.03f, cz), V(2 * hw, 0.06f, 2 * hd), 0.015f, 0, 1);
        for (float x = -hw + 2f; x < hw; x += 2f) g[mPanelDark].Box(V(x, h + 0.001f, cz), V(0.02f, 0.004f, 2 * hd), 0f, 0, 0);
        gl[gPink].Box(V(cx, h - 0.04f, front - 0.04f), V(2 * hw + 0.08f, 0.12f, 0.1f), 0.04f, 0, 1);
        gl[gCyan].Box(V(cx, h + 0.02f, front + 0.07f), V(2 * hw - 0.4f, 0.03f, 0.14f), 0.01f, 0, 1);
        foreach (float s in new[] { -1f, 1f }) gl[gCyan].Box(V(s * (hw - 0.2f), h + 0.02f, cz), V(0.14f, 0.03f, 2 * hd - 0.4f), 0.01f, 0, 1);
        g[cBlack].Box(V(cx, 0.28f, front - 0.06f), V(2 * hw, 0.5f, 0.06f), 0.02f, 0, 1);
        float rl = 0.8f, len = Mathf.Sqrt(rl * rl + h * h), ang = Mathf.Atan2(h, rl) * Mathf.Rad2Deg;
        g[deckM].Box(V(cx, h / 2f - 0.05f, front - rl / 2f), V(2 * hw, 0.1f, len), 0.02f, 0, 1, Quaternion.Euler(-ang, 0, 0));
        foreach (float s in new[] { -1f, 1f }) gl[gPink].Box(V(s * (hw + 0.03f), h / 2f - 0.06f, front - rl / 2f), V(0.08f, 0.1f, len), 0.03f, 0, 1, Quaternion.Euler(-ang, 0, 0));
        StarObj("DeckStar12", t, V(0, h + 0.014f, 10.0f), V(90, 0, 0), V(2.0f, 2.0f, 0.02f), gPink);
        // the LED wall: black back, steel frame, the screen with rings, a pulsing gold star and bars; two angled side screens
        g[cBlack].Box(V(0, 5.0f, sz + 0.25f), V(20f, 10.5f, 0.3f), 0.04f, 0, 1);
        g[mSteel].Box(V(0, 5.6f, sz - 0.05f), V(12.8f, 7.2f, 0.3f), 0.05f, 0, 1);
        gl[gScreen].Box(V(0, 5.6f, sz - 0.24f), V(12.0f, 6.4f, 0.1f), 0.02f, 0, 1);
        for (int i = 0; i < 4; i++)
        {
            float r = 5.0f - i * 1.1f;
            var rm = Matrix4x4.TRS(V(0, 5.6f, sz - 0.31f - i * 0.006f), Quaternion.Euler(-90, 0, 0), Vector3.one);
            gl[i % 2 == 0 ? gPink : gLilac].Lathe(rm, new[] { V2(r, 0), V2(r - 0.26f, 0) }, 44);
        }
        for (int i = 0; i < 20; i++)
        {
            float bh = 0.3f + 0.25f * Mathf.Abs(Mathf.Sin(i * 1.7f)) * 2.2f;
            gl[gCyan].Box(V(-5.5f + i * 0.58f, 2.5f + bh / 2f, sz - 0.34f), V(0.4f, bh, 0.06f), 0.015f, 0, 1);
        }
        var sstar = StarObj("ScreenStar12", t, V(0, 5.6f, sz - 0.4f), V(0, 180, 0), V(3.4f, 3.4f, 0.1f), gGold);
        var pulse = sstar.AddComponent<PlaceMotion>(); pulse.kind = PlaceMotion.Kind.Pulse; pulse.speed = 2.4f; pulse.amplitude = 6f;
        foreach (float s in new[] { -1f, 1f })
        {
            var sm = Matrix4x4.TRS(V(s * 10.2f, 5.0f, sz - 0.9f), Quaternion.Euler(0, s * -22f, 0), Vector3.one);
            Bx(g[mSteel], sm, V(0, 0, 0), V(4.2f, 7.4f, 0.3f), 0.05f, 1);
            Bx(gl[gScreen], sm, V(0, 0, -0.17f), V(3.8f, 7.0f, 0.1f), 0.02f, 1);
            for (int i = 0; i < 5; i++) Bx(gl[i % 2 == 0 ? gPink : gCyan], sm, V(0, -2.8f + i * 1.4f, -0.23f), V(3.0f - (i % 2) * 0.8f, 0.3f, 0.05f), 0.02f, 1);
        }
        // front truss with towers, the side trusses back to the wall
        float fz = 8.2f, top = 7.6f;
        Truss(g, V(-9.2f, top, fz), V(9.2f, top, fz), Vector3.up, 0.7f);
        Truss(g, V(-9.2f, h, fz), V(-9.2f, top, fz), Vector3.forward, 0.6f);
        Truss(g, V(9.2f, h, fz), V(9.2f, top, fz), Vector3.forward, 0.6f);
        Truss(g, V(-9.2f, top, fz), V(-9.2f, top, 13.8f), Vector3.up, 0.5f);
        Truss(g, V(9.2f, top, fz), V(9.2f, top, 13.8f), Vector3.up, 0.5f);
        foreach (float s in new[] { -1f, 1f }) Bx(g[mSteel], TR(V(s * 9.2f, 0, fz)), V(0, h + 0.03f, 0), V(1.1f, 0.06f, 1.1f), 0.03f, 1);
        // line arrays on each side and subs on the deck
        foreach (float sx in new[] { -10.4f, 10.4f })
        {
            for (int k = 0; k < 6; k++)
            {
                var am = TR(V(sx, 6.8f - k * 0.62f, 9.0f), (k - 2.5f) * 1.2f * Mathf.Sign(sx));
                Bx(g[cBlack], am, V(0, 0, 0), V(1.0f, 0.55f, 0.8f), 0.05f, 1);
                Bx(gl[gCyan], am, V(0, 0, -0.41f), V(0.9f, 0.07f, 0.03f), 0.01f, 0);
                Bx(g[mPanelDark], am, V(0, 0.0f, -0.405f), V(0.9f, 0.4f, 0.02f), 0.01f, 0);
            }
            Bx(g[mSteel], TR(V(sx, 8.1f, 9.0f)), V(0, 0, 0), V(1.2f, 0.2f, 1.0f), 0.04f, 1);
            Rod(g[mSteel], V(sx - 0.4f, 8.2f, 9.0f), V(sx - 0.4f, 12.5f, 9.0f), 0.05f); Rod(g[mSteel], V(sx + 0.4f, 8.2f, 9.0f), V(sx + 0.4f, 12.5f, 9.0f), 0.05f);
            var sub = TR(V(sx * 0.82f, h, 9.0f));
            Bx(g[cBlack], sub, V(0, 0.95f * 1.1f, 0), V(1.21f, 2.09f, 0.99f), 0.07f, 2);
            foreach (float wy in new[] { 0.55f, 1.35f })
            {
                var wm = Matrix4x4.TRS(P3(sub, V(0, wy * 1.1f, -0.52f)), Quaternion.Euler(-90, 0, 0), Vector3.one);
                g[mPanelDark].Lathe(wm, new[] { V2(0.36f, 0), V2(0.3f, 0.02f), V2(0.14f, -0.08f), V2(0, -0.1f) }, 16);
                gl[gLilac].Lathe(wm, Torus(0.37f, 0.025f, 6), 16);
            }
        }
        // mic stand, a drum riser with a kit, amp stacks and keyboards
        var mic = TR(V(0.9f, h, 9.8f));
        g[cBlack].Lathe(mic.MultiplyPoint3x4(Vector3.zero), new[] { V2(0, 0), V2(0.2f, 0), V2(0.2f, 0.03f), V2(0.03f, 0.05f), V2(0.03f, 1.5f), V2(0, 1.5f) }, 10);
        gl[gWhite].Ball(P3(mic, V(0, 1.58f, -0.04f)), V(0.14f, 0.18f, 0.14f), 8);
        Bx(g[mPanelDark], TR(V(0, h, 12.4f)), V(0, 0.18f, 0), V(4.4f, 0.36f, 2.4f), 0.04f, 1);
        gl[gPink].Box(V(0, h + 0.1f, 11.18f), V(4.2f, 0.04f, 0.04f), 0.01f, 0, 1);
        Vector3 dk = V(0, h + 0.36f, 12.5f);
        g[cBlack].Lathe(dk + V(0, 0.45f, 0), new[] { V2(0.0f, -0.3f), V2(0.42f, -0.3f), V2(0.46f, -0.1f), V2(0.46f, 0.1f), V2(0.42f, 0.3f), V2(0, 0.3f) }, 18);
        g[cWhite].Lathe(dk + V(-0.55f, 0.85f, -0.1f), Cyl(0.2f, 0.18f), 14); g[cWhite].Lathe(dk + V(0.55f, 0.85f, -0.1f), Cyl(0.22f, 0.2f), 14);
        g[mBrass].Lathe(dk + V(-0.95f, 1.25f, 0.2f), new[] { V2(0.3f, 0), V2(0, 0.04f) }, 16); g[mBrass].Lathe(dk + V(1.0f, 1.2f, 0.2f), new[] { V2(0.32f, 0), V2(0, 0.04f) }, 16);
        foreach (float ax in new[] { -4.6f, 4.6f })
            for (int k = 0; k < 2; k++) { Bx(g[cBlack], TR(V(ax, h, 12.6f)), V(0, 0.5f + k * 1.02f, 0), V(1.0f, 1.0f, 0.55f), 0.05f, 1); Bx(gl[gLilac], TR(V(ax, h, 12.6f)), V(0, 0.5f + k * 1.02f, -0.28f), V(0.7f, 0.1f, 0.02f), 0.01f, 0); }
        Housings("Spot", new[] { gPink, gCyan, gGold, gCyan, gPink, gGold }, 1.1f);
        g.Flush(); gl.Flush();
    }

    // ---------- the rig: moving heads on a truss, the spinning video cube ----------

    static void Rig(Transform t)
    {
        var g = new Group("rig", t, true, 0.5f);
        var gl = new Group("rigglow", t, false) { shadows = false };
        Truss(g, V(-11.5f, 10.6f, 12.7f), V(11.5f, 10.6f, 12.7f), Vector3.up, 0.8f);
        Truss(g, V(-11.5f, 0.7f, 12.7f), V(-11.5f, 10.6f, 12.7f), Vector3.forward, 0.7f);
        Truss(g, V(11.5f, 0.7f, 12.7f), V(11.5f, 10.6f, 12.7f), Vector3.forward, 0.7f);
        Truss(g, V(-11.5f, 10.6f, 12.7f), V(-11.5f, 10.6f, 6.0f), Vector3.up, 0.6f);
        Truss(g, V(11.5f, 10.6f, 12.7f), V(11.5f, 10.6f, 6.0f), Vector3.up, 0.6f);
        Truss(g, V(-11.5f, 10.6f, 6.0f), V(11.5f, 10.6f, 6.0f), Vector3.up, 0.6f);
        // lit bars on the lower truss
        for (float x = -10.5f; x <= 10.6f; x += 1.0f) gl[gWhite].Box(V(x, 10.0f, 6.0f), V(0.5f, 0.08f, 0.08f), 0.02f, 0, 1);
        var colors = new[] { gPink, gCyan, gGold, gLilac };
        Housings("Sweep", colors, 1.5f);
        Dynamic(s_Keep12);
        g.Flush(); gl.Flush();
        // the hanging video cube: four glowing faces; it turns slowly
        var cube = new GameObject("VideoCube12").transform; cube.SetParent(t, false); cube.position = V(0, 9.6f, 6.0f);
        var cm = cube.gameObject.AddComponent<PlaceMotion>(); cm.kind = PlaceMotion.Kind.Spin; cm.axis = Vector3.up; cm.speed = 8f;
        var cg = new Group("cube", cube, false) { shadows = false };
        cg[cBlack].Box(V(0, 0, 0), V(4.6f, 2.6f, 4.6f), 0.1f, 0, 1);
        for (int f = 0; f < 4; f++)
        {
            var fm = Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(0, f * 90f, 0), Vector3.one);
            Bx(cg[gScreen], fm, V(0, 0, -2.32f), V(4.2f, 2.2f, 0.06f), 0.02f, 0);
            var rm = fm * Matrix4x4.TRS(V(0, 0, -2.37f), Quaternion.Euler(-90, 0, 0), Vector3.one);
            cg[f % 2 == 0 ? gPink : gCyan].Lathe(rm, new[] { V2(0.85f, 0), V2(0.65f, 0) }, 24);
            Bx(cg[gGold], fm, V(0, -0.9f, -2.38f), V(3.4f, 0.14f, 0.03f), 0.01f, 0);
        }
        cg.Flush();
        Dynamic(cube);
        var wires = new Group("cubewires", t, false) { shadows = false };
        foreach (var o in new[] { V(-1.8f, 0, -1.8f), V(1.8f, 0, -1.8f), V(-1.8f, 0, 1.8f), V(1.8f, 0, 1.8f) })
            Rod(wires[mSteel], V(o.x, 10.9f, 6f + o.z), V(o.x * 1.6f, 24f, 6f + o.z * 1.6f), 0.04f);
        wires.Flush();
    }

    // ---------- front of house, merch, catering, cases, cables, rings, the camera dolly, barriers ----------

    static void Props(Transform t, Group gp)
    {
        // the front-of-house tower in the middle (its blocker line stays)
        {
            var g = new Group("foh", t, true, 0.6f);
            var m = TR(V(0, 0, -2.0f));
            Bx(g[cBlack], m, V(0, 0.5f, 0), V(3.4f, 1.0f, 1.4f), 0.07f, 2);
            BxR(g[mSteel], m, V(0, 1.07f, -0.1f), V(-12f, 0, 0), V(3.2f, 0.1f, 1.1f), 0.04f, 1);
            for (int i = 0; i < 12; i++) BxR(g[i % 3 == 0 ? gPink : gCyan], m, V(-1.4f + i * 0.255f, 1.14f, -0.1f), V(-12f, 0, 0), V(0.07f, 0.04f, 0.5f), 0.01f, 0);
            for (int i = 0; i < 3; i++) BxR(g[i == 1 ? gGold : gLilac], m, V(-1.0f + i * 1.0f, 1.65f, 0.45f), V(-10f, 0, 0), V(0.8f, 0.5f, 0.05f), 0.02f, 1);
            foreach (float sx in new[] { -1.7f, 1.7f }) Rod(g[mSteel], P3(m, V(sx, 0, -0.7f)), P3(m, V(sx, 3.2f, -0.7f)), 0.1f);
            Bx(g[cBlack], m, V(0, 3.25f, 0), V(3.8f, 0.12f, 1.9f), 0.04f, 1);
            Bx(g[gPink], m, V(0, 3.2f, -0.96f), V(3.8f, 0.1f, 0.05f), 0.02f, 1);
            g.FlushAs(Solo("FOH"));
            Mark(V(0, 0, -2f), 2.4f);
        }
        // merch: a counter, a rack of tees, a glowing star sign
        {
            var g = new Group("merch", t, true, 0.6f);
            var m = TR(V(7.0f, 0, -6.2f));
            Bx(g[mConcreteDark], m, V(0, 0.55f, 0), V(2.6f, 1.1f, 0.9f), 0.05f, 1);
            Bx(g[mSteel], m, V(0, 1.14f, 0), V(2.7f, 0.07f, 1.0f), 0.03f, 1);
            foreach (float sx in new[] { -1.25f, 1.25f }) Rod(g[mSteel], P3(m, V(sx, 0, 0.4f)), P3(m, V(sx, 3.0f, 0.4f)), 0.07f);
            Rod(g[mSteel], P3(m, V(-1.25f, 2.1f, 0.4f)), P3(m, V(1.25f, 2.1f, 0.4f)), 0.05f);
            for (int i = 0; i < 6; i++) Bx(g[i % 2 == 0 ? gPink : gCyan], m, V(-1.05f + i * 0.42f, 1.8f, 0.4f), V(0.34f, 0.5f, 0.05f), 0.04f, 1);
            for (int i = 0; i < 5; i++) Bx(g[i % 2 == 0 ? clothes[0] : clothes[1]], m, V(-1.0f + i * 0.5f, 1.2f, 0.05f), V(0.36f, 0.05f, 0.4f), 0.02f, 1);
            Bx(g[cBlack], m, V(0, 3.2f, 0.4f), V(2.8f, 0.9f, 0.1f), 0.04f, 1);
            g.FlushAs(Solo("Merch"));
            StarObj("MerchStar12", t, V(7.0f, 3.2f, -5.8f), V(0, 180, 0), V(0.8f, 0.8f, 0.08f), gGold);
            Mark(V(7f, 0, -6.2f), 1.8f);
        }
        // catering table with a cloth, glowing lamps and urns
        {
            var m = TR(V(10.6f, 0, 6.2f));
            Bx(gp[cBlack], m, V(0, 0.55f, 0), V(1.0f, 1.1f, 3.0f), 0.05f, 1);
            Bx(gp[cWhite], m, V(0, 1.12f, 0), V(1.1f, 0.05f, 3.1f), 0.02f, 1);
            for (int i = 0; i < 4; i++) gp[i % 2 == 0 ? gPink : gCyan].Ball(P3(m, V(0, 1.3f, -1.1f + i * 0.75f)), V(0.26f, 0.26f, 0.26f), 8);
            gp[mSteel].Lathe(P3(m, V(0, 1.14f, 0.5f)), new[] { V2(0, 0), V2(0.16f, 0), V2(0.16f, 0.4f), V2(0.1f, 0.46f), V2(0, 0.46f) }, 12);
            Mark(V(10.6f, 0, 6.2f), 1.6f);
        }
        // flight cases along the west side
        for (int i = 0; i < 4; i++)
        {
            var m = TR(V(-12.4f, 0, -9f + (i / 2) * 1.2f), 4f * i);
            float y = 0.4f + (i % 2) * 0.8f;
            Bx(gp[mPanelDark], m, V(0, y, 0), V(1.0f, 0.8f, 1.0f), 0.05f, 1);
            Bx(gp[i % 2 == 0 ? gPink : gCyan], m, V(0.51f, y, 0), V(0.02f, 0.76f, 0.9f), 0.01f, 0);
            foreach (var (cx, cz) in new[] { (-0.48f, -0.48f), (0.48f, -0.48f), (-0.48f, 0.48f), (0.48f, 0.48f) }) gp[mSteel].Ball(P3(m, V(cx, y + 0.4f, cz)), V(0.12f, 0.12f, 0.12f), 4);
        }
        Mark(V(-12.4f, 0, -8.4f), 1.6f);
        // cable runs with yellow ramps, and taped spike marks
        Vector3[][] runs =
        {
            new[] { V(-11.4f, 0.04f, -8.6f), V(-9.6f, 0.04f, -7.6f), V(-7.6f, 0.04f, -7.9f), V(-5.6f, 0.04f, -9.4f), V(-4.7f, 0.04f, -11.4f), V(-4.9f, 0.04f, -13.0f) },
            new[] { V(-11.4f, 0.04f, -8.2f), V(-9.5f, 0.04f, -7.2f), V(-7.5f, 0.04f, -7.5f), V(-5.2f, 0.04f, -9.0f), V(-4.2f, 0.04f, -11.0f), V(-4.3f, 0.04f, -13.0f) },
            new[] { V(11.6f, 0.04f, -7.0f), V(9.4f, 0.04f, -8.6f), V(7.4f, 0.04f, -10.2f), V(5.6f, 0.04f, -10.4f), V(4.4f, 0.04f, -12.0f), V(4.6f, 0.04f, -13.0f) },
        };
        foreach (var run in runs) for (int i = 0; i + 1 < run.Length; i++) Rod(gp[mRubber], run[i], run[i + 1], 0.07f, 1);
        var tape = C("ar_tape", "#d9c24a", 0.3f);
        foreach (var at in new[] { V(-5.6f, 0.06f, -9.4f), V(-8.0f, 0.06f, -7.8f), V(5.7f, 0.06f, -10.4f) })
            Bx(gp[tape], TR(at, at.x < 0f ? 35f : -20f), V(0, 0, 0), V(0.55f, 0.06f, 0.3f), 0.025f, 1);
        foreach (var at in new[] { V(-7.2f, 0.03f, -11f), V(-11.6f, 0.03f, -4.0f), V(4.6f, 0.03f, -7.6f), V(9.4f, 0.03f, -12.2f), V(-6.2f, 0.03f, -4.4f) })
        {
            var gm = at.x < -8f || at.z > -6f ? gPink : gCyan;
            Bx(gp[gm], TR(at, 45f), V(0, 0, 0), V(0.4f, 0.012f, 0.05f), 0.005f, 0); Bx(gp[gm], TR(at, -45f), V(0, 0, 0), V(0.4f, 0.012f, 0.05f), 0.005f, 0);
        }
        foreach (var at in new[] { V(9.8f, 0.03f, -2.4f), V(-9.8f, 0.03f, -4.2f) })
        {
            gp[mRubber].Lathe(at + V(0, 0.002f, 0), Disc(1.42f, 0f), 28);
            gp[gLilac].Lathe(at, new[] { V2(1.5f, 0), V2(1.42f, 0) }, 28);
        }
        // the camera dolly on two rails
        {
            var m = TR(V(-8.3f, 0, -10.0f), 10f);
            foreach (float rx in new[] { -0.45f, 0.45f }) Bx(gp[mSteel], m, V(rx, 0.05f, 0), V(0.06f, 0.07f, 5.2f), 0.02f, 1);
            for (int i = 0; i < 9; i++) Bx(gp[cBlack], m, V(0, 0.025f, -2.4f + i * 0.6f), V(1.1f, 0.05f, 0.1f), 0.01f, 0);
            Bx(gp[mSteel], m, V(0, 0.28f, 0.4f), V(1.0f, 0.18f, 1.1f), 0.05f, 1);
            foreach (float wx in new[] { -0.45f, 0.45f }) foreach (float wz in new[] { -0.05f, 0.85f })
                gp[cBlack].Lathe(Matrix4x4.TRS(P3(m, V(wx, 0.14f, wz)), Quaternion.Euler(0, 10, 90), Vector3.one), Torus(0.14f, 0.05f, 6), 10);
            Rod(gp[mSteel], P3(m, V(0, 0.3f, 0.4f)), P3(m, V(0, 1.5f, 0.4f)), 0.08f);
            Bx(gp[cBlack], m, V(0, 1.68f, 0.4f), V(0.38f, 0.32f, 0.62f), 0.06f, 1);
            gp[mPanelDark].Lathe(Matrix4x4.TRS(P3(m, V(0, 1.68f, 0.78f)), Quaternion.Euler(90, 10, 0), Vector3.one), Cyl(0.11f, 0.14f), 10);
            gp[gRed].Ball(P3(m, V(0.1f, 1.88f, 0.28f)), V(0.06f, 0.06f, 0.06f), 6);
            Mark(V(-8.3f, 0, -10f), 3f);
        }
        // uplights round the crowd box
        for (int i = 0; i < 8; i++) foreach (float sx in new[] { -7.2f, 7.2f }) gp[gLilac].Lathe(V(sx, 0.02f, 2.6f + i * 0.9f), new[] { V2(0, 0), V2(0.15f, 0), V2(0.15f, 0.1f), V2(0.07f, 0.16f), V2(0, 0.16f) }, 8);
        // light towers either side of the floor (tall, so they fade when they stand between her and the lens)
        foreach (float sx in new[] { -13.0f, 13.0f })
        {
            var g = new Group("tower", t, true, 0.5f);
            Vector3 b = V(sx, 0, 3.2f);
            foreach (var o in new[] { V(-0.5f, 0, -0.5f), V(0.5f, 0, -0.5f), V(0, 0, 0.6f) }) Rod(g[mSteel], b + o, b + V(o.x * 0.3f, 6f, o.z * 0.3f), 0.08f);
            Bx(g[cBlack], TR(b + V(0, 6.2f, 0)), V(0, 0, 0), V(1.8f, 0.7f, 0.5f), 0.05f, 1);
            for (int i = 0; i < 4; i++) g[gWhite].Ball(b + V(-0.6f + i * 0.4f, 6.2f, -0.3f), V(0.28f, 0.28f, 0.1f), 6);
            g.FlushAs(Solo("Tower"));
            Blk(sx, 3.2f, 0.55f); Mark(b, 1.2f);
        }
        // crowd barriers and sponsor boards along both edges of the floor (outside the walk)
        foreach (float s in new[] { -1f, 1f })
        {
            float bx = s * 14.2f;
            for (float z = -13.5f; z < 22f; z += 1.2f) Rod(gp[mSteel], V(bx, 0f, z), V(bx, 1.1f, z), 0.05f);
            Rod(gp[mSteel], V(bx, 1.1f, -13.5f), V(bx, 1.1f, 22f), 0.07f); Rod(gp[mSteel], V(bx, 0.55f, -13.5f), V(bx, 0.55f, 22f), 0.05f);
            int k = 0;
            for (float z = -12.8f; z < 21f; z += 3.2f, k++)
            {
                Bx(gp[cBlack], TR(V(bx + s * 0.35f, 0, z)), V(0, 0.55f, 0), V(0.12f, 1.0f, 3.0f), 0.04f, 1);
                Bx(gp[new[] { gPink, gCyan, gGold, gLilac }[k % 4]], TR(V(bx + s * 0.28f, 0, z)), V(0, 0.55f, 0), V(0.04f, 0.7f, 2.7f), 0.02f, 1);
            }
        }
    }


    // ---------- VEN12D (brighter places): the floor has things on it ----------
    // A sound-desk island, camera platforms, a pit barrier in front of the floor fans, cable ramps, and soft spot pools that drift over the floor. Everything stands
    // off the keep zones, the walk lines between them (spawn, crew, stage, exit) and the runway; only the solid pieces (barrier, island, platforms) get blockers.
    static Material PoolMat(string name, Color c)
    {
        var dot = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/World/Textures/soft_dot.png");
        string path = MatDir + "/v12c_" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")); AssetDatabase.CreateAsset(m, path); }
        m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 2f);
        m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.One);
        m.SetFloat("_ZWrite", 0f); m.SetFloat("_Cull", 0f);
        m.SetOverrideTag("RenderType", "Transparent"); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        m.SetTexture("_BaseMap", dot); m.SetColor("_BaseColor", c);
        EditorUtility.SetDirty(m);
        return m;
    }

    static void FloorLife(Transform t, Group gp)
    {
        var tape = C("ar_tape", "#d9c24a", 0.3f);
        var rails = new Group("pitbarrier", t, true, 0.6f);
        // the pit barrier in front of the floor fans: two runs either side of the middle lane (2.9 to 6.0 m), steel rails on posts with a sponsor board
        foreach (float s in new[] { -1f, 1f })
        {
            float x0 = s * 2.9f, x1 = s * 6.0f, z = -0.9f;
            int posts = 4;
            for (int i = 0; i < posts; i++)
            {
                float x = Mathf.Lerp(x0, x1, i / (posts - 1f));
                Rod(rails[mSteel], V(x, 0f, z), V(x, 1.1f, z), 0.06f);
                Blk(x, z, 0.32f);
            }
            Rod(rails[mSteel], V(x0, 1.1f, z), V(x1, 1.1f, z), 0.07f); Rod(rails[mSteel], V(x0, 0.55f, z), V(x1, 0.55f, z), 0.05f);
            Blk((x0 * 2f + x1) / 3f, z, 0.32f); Blk((x0 + x1 * 2f) / 3f, z, 0.32f);
            Bx(rails[cBlack], TR(V((x0 + x1) / 2f, 0, z - 0.1f)), V(0, 0.5f, 0), V(Mathf.Abs(x1 - x0), 0.8f, 0.08f), 0.03f, 1);
            Bx(rails[s < 0 ? gCyan : gPink], TR(V((x0 + x1) / 2f, 0, z - 0.15f)), V(0, 0.5f, 0), V(Mathf.Abs(x1 - x0) - 0.3f, 0.5f, 0.03f), 0.02f, 1);
            Mark(V((x0 + x1) / 2f, 0, z), 1.8f);
        }
        rails.FlushAs(Solo("PitBarrier"));
        // two camera platforms at the east and west edges: a riser with steps, a tripod camera, a spotlight on a stand
        foreach (float s in new[] { -1f, 1f })
        {
            var g = new Group("campf", t, true, 0.6f);
            Vector3 c = V(s * 12.2f, 0, s < 0 ? -2.4f : -3.0f);
            var m = TR(c, s < 0 ? 90f : -90f);
            Bx(g[mPanelDark], m, V(0, 0.45f, 0), V(2.6f, 0.9f, 2.0f), 0.05f, 1);
            Bx(g[mRubber], m, V(0, 0.92f, 0), V(2.7f, 0.05f, 2.1f), 0.02f, 1);
            Bx(g[mPanelDark], m, V(-1.75f, 0.2f, 0), V(0.9f, 0.4f, 1.4f), 0.04f, 1);
            Bx(g[s < 0 ? gCyan : gPink], m, V(1.31f, 0.8f, 0), V(0.03f, 0.05f, 2.0f), 0.01f, 0);
            foreach (float lz in new[] { -0.15f, 0.15f }) Rod(g[mSteel], P3(m, V(0.2f, 0.95f, lz * 2f)), P3(m, V(0.2f, 1.7f, lz * 0.3f)), 0.03f);
            Bx(g[cBlack], m, V(0.2f, 1.78f, 0), V(0.5f, 0.34f, 0.3f), 0.05f, 1);
            g[gRed].Ball(P3(m, V(0.2f, 1.98f, 0.1f)), V(0.06f, 0.06f, 0.06f), 6);
            Rod(g[mSteel], P3(m, V(-0.7f, 0.95f, 0.7f)), P3(m, V(-0.7f, 2.0f, 0.7f)), 0.05f);
            Bx(g[cBlack], m, V(-0.7f, 2.1f, 0.7f), V(0.4f, 0.3f, 0.3f), 0.05f, 1);
            g[gWhite].Ball(P3(m, V(-0.7f, 2.1f, 0.52f)), V(0.22f, 0.22f, 0.08f), 6);
            g.FlushAs(Solo("CamPlatform"));
            Blk(c.x, c.z - 0.6f, 0.75f); Blk(c.x, c.z + 0.6f, 0.75f); Mark(c, 2.2f);
        }
        // the sound-desk island at the west side: a long desk with mixing boards, two stools, a canopy on four poles (the canopy fades with the rest of the island)
        {
            var g = new Group("island", t, true, 0.6f);
            Vector3 c = V(-8.4f, 0, -3.6f);
            var m = TR(c, 20f);
            g[mRubber].Lathe(c + V(0, 0.02f, 0), Disc(2.0f, 0f), 28);
            g[gLilac].Lathe(c + V(0, 0.022f, 0), new[] { V2(2.08f, 0), V2(2.0f, 0) }, 28);
            Bx(g[cBlack], m, V(0, 0.5f, 0.2f), V(2.6f, 1.0f, 0.9f), 0.05f, 1);
            BxR(g[mSteel], m, V(0, 1.03f, 0.1f), V(-10f, 0, 0), V(2.5f, 0.07f, 0.8f), 0.03f, 1);
            for (int i = 0; i < 9; i++) BxR(g[i % 3 == 0 ? gPink : gCyan], m, V(-1.0f + i * 0.25f, 1.08f, 0.1f), V(-10f, 0, 0), V(0.06f, 0.04f, 0.5f), 0.01f, 0);
            BxR(g[gScreen], m, V(0.5f, 1.35f, 0.42f), V(-70f, 0, 0), V(0.9f, 0.55f, 0.04f), 0.02f, 1);
            foreach (float sx in new[] { -0.6f, 0.6f }) { g[cBlack].Lathe(P3(m, V(sx, 0, -0.8f)), new[] { V2(0, 0), V2(0.2f, 0), V2(0.2f, 0), V2(0.2f, 0.5f), V2(0, 0.5f) }, 10); g[gPink].Lathe(P3(m, V(sx, 0.5f, -0.8f)), new[] { V2(0.2f, 0), V2(0, 0) }, 10); }
            foreach (float sx in new[] { -1.4f, 1.4f }) foreach (float sz in new[] { -0.9f, 0.9f }) Rod(g[mSteel], P3(m, V(sx, 0, sz)), P3(m, V(sx, 2.6f, sz)), 0.06f);
            Bx(g[gCyan], m, V(0, 2.62f, 0), V(3.0f, 0.06f, 2.0f), 0.02f, 1);
            Bx(g[cBlack], m, V(0, 2.7f, 0), V(3.0f, 0.06f, 2.0f), 0.02f, 1);
            g.FlushAs(Solo("SoundIsland"));
            Blk(c.x - 0.85f, c.z - 0.2f, 0.65f); Blk(c.x + 0.85f, c.z + 0.2f, 0.65f); Mark(c, 2.4f);
        }
        // cable runs with yellow ramps over them (flat, walk over them, no blockers): from the front-of-house desk toward the stage, and across the floor
        void Ramp(Vector3 at, Vector3 dir)
        {
            var m = TR(at, Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg);
            Bx(gp[tape], m, V(0, 0.045f, 0), V(0.46f, 0.05f, 0.55f), 0.02f, 1);
            foreach (float sx in new[] { -1f, 1f }) BxR(gp[tape], m, V(sx * 0.37f, 0.02f, 0), V(0, 0, -sx * 16f), V(0.34f, 0.035f, 0.55f), 0.012f, 1);
            Bx(gp[mRubber], m, V(0, 0.073f, 0), V(0.1f, 0.005f, 0.56f), 0.002f, 0);
        }
        void Cable(params Vector3[] pts)
        {
            for (int i = 0; i + 1 < pts.Length; i++)
            {
                Rod(gp[mRubber], pts[i], pts[i + 1], 0.06f, 1);
                Vector3 d = (pts[i + 1] - pts[i]); float len = d.magnitude; d /= len;
                for (float u = 1.6f; u < len - 0.8f; u += 3.4f) Ramp(pts[i] + d * u, d);
            }
        }
        foreach (float s in new[] { -1f, 1f })
        {
            Cable(V(s * 2.5f, 0.03f, -1.9f), V(s * 2.5f, 0.03f, 7.6f));
            Cable(V(s * 2.65f, 0.03f, -1.9f), V(s * 2.65f, 0.03f, 7.6f));
        }
        Cable(V(-12.8f, 0.03f, -5.4f), V(-9.6f, 0.03f, -4.6f), V(-6.6f, 0.03f, -6.4f));
        Cable(V(12.4f, 0.03f, -4.4f), V(9.2f, 0.03f, -3.4f));
        Cable(V(-4.4f, 0.03f, -12.6f), V(-1.2f, 0.03f, -8.0f), V(1.0f, 0.03f, -5.6f));
        Cable(V(4.4f, 0.03f, -12.6f), V(3.2f, 0.03f, -6.4f), V(2.5f, 0.03f, -1.9f));
        // gear islands near the tunnel mouth: stacked flight cases, a cable reel and a trolley (their blockers sit clear of the walk lines to the crew and the exit)
        foreach (var (c, yaw) in new[] { (V(4.8f, 0, -8.8f), -15f), (V(-10.4f, 0, -6.9f), 25f) })
        {
            var g = new Group("gear", t, true, 0.6f);
            var m = TR(c, yaw);
            Bx(g[mPanelDark], m, V(-0.55f, 0.4f, 0), V(1.0f, 0.8f, 0.8f), 0.05f, 1);
            Bx(g[mPanelDark], m, V(0.6f, 0.4f, 0.1f), V(1.0f, 0.8f, 0.8f), 0.05f, 1);
            Bx(g[mPanelDark], m, V(-0.4f, 1.2f, 0.05f), V(0.9f, 0.8f, 0.7f), 0.05f, 1);
            Bx(g[gPink], m, V(-0.55f, 0.4f, 0.41f), V(0.9f, 0.7f, 0.02f), 0.01f, 0);
            Bx(g[gCyan], m, V(0.6f, 0.4f, 0.51f), V(0.9f, 0.7f, 0.02f), 0.01f, 0);
            foreach (var (cx, cy, cz) in new[] { (-0.98f, 0.04f, -0.34f), (0.1f, 0.04f, -0.34f), (-0.98f, 1.56f, -0.28f), (0.12f, 1.56f, -0.28f) }) g[mSteel].Ball(P3(m, V(cx, cy + 0.0f, cz)), V(0.1f, 0.1f, 0.1f), 4);
            g[cBlack].Lathe(Matrix4x4.TRS(P3(m, V(0.9f, 0.5f, -0.9f)), Quaternion.Euler(90, 0, 0), Vector3.one), Cyl(0.42f, 0.16f, -0.08f), 14);
            foreach (float wx in new[] { 0.5f, 1.3f }) g[cBlack].Lathe(Matrix4x4.TRS(P3(m, V(wx, 0.1f, -0.9f)), Quaternion.Euler(0, 0, 90), Vector3.one), Cyl(0.1f, 0.05f), 8);
            g.FlushAs(Solo("GearIsland"));
            Blk(c.x - 0.5f, c.z, 0.6f); Blk(c.x + 0.6f, c.z, 0.6f); Mark(c, 1.9f);
        }
        // soft spot pools drifting over the floor: a swinging arm turns slowly, the pool rides on its end (the walkers' lane and the runway stay lit by them in turn)
        {
            var pools = Node("SpotPools12", t);
            var pm = new[] { PoolMat("ar_pool_pink", new Color(1.6f, 0.45f, 1.0f, 0.55f)), PoolMat("ar_pool_cyan", new Color(0.35f, 1.5f, 1.9f, 0.5f)), PoolMat("ar_pool_gold", new Color(2.0f, 1.5f, 0.5f, 0.5f)) };
            var quad = new RMB(); quad.Quad(Vector3.zero, 1f);
            var qmesh = quad.SaveTo(MeshOut, "v12ar_pool_quad", false);
            var spec = new[] { (V(-6.5f, 0.03f, -7.5f), 4.6f, 0.45f, 40f, 0), (V(6.5f, 0.03f, -8.2f), 4.2f, 0.37f, 35f, 1), (V(-5.5f, 0.03f, 0.6f), 3.6f, 0.52f, 50f, 2), (V(7.5f, 0.03f, 1.5f), 3.8f, 0.41f, 45f, 0), (V(0f, 0.03f, 7.4f), 5.0f, 0.33f, 55f, 1) };
            int pi = 0;
            foreach (var (pos, off, sp, amp, mi) in spec)
            {
                var arm = Node("PoolArm_" + (++pi), pools); arm.position = pos; arm.rotation = Quaternion.Euler(0, pi * 70f, 0);
                var pool = new GameObject("Pool"); pool.transform.SetParent(arm, false);
                pool.transform.localPosition = V(off, 0, 0); pool.transform.localScale = Vector3.one * 3.4f;
                pool.AddComponent<MeshFilter>().sharedMesh = qmesh;
                var r = pool.AddComponent<MeshRenderer>(); r.sharedMaterial = pm[mi];
                r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off;
                var mo = arm.gameObject.AddComponent<PlaceMotion>(); mo.kind = PlaceMotion.Kind.Sweep; mo.axis = Vector3.up; mo.speed = sp; mo.amplitude = amp; mo.phase = pi * 1.3f;
            }
            Debug.Log("WT_ARENA12_POOLS arms=" + pi);
        }
    }

    // ---------- the entrance: turnstiles, booths, the marquee over the tunnel mouth, the way out ----------

    static void Entrance(Transform t, Group gp)
    {
        var g = new Group("entrance", t, true, 0.5f);
        var gl = new Group("entranceglow", t, true, 0.4f) { shadows = false };
        // concourse floor and the wall with the tunnel portal
        g[mConcreteDark].Box(V(0, -0.04f, -20f), V(44f, 0.08f, 14f), 0.02f, 0, 1);
        for (float x = -18f; x <= 18.1f; x += 3f) g[mConcrete].Box(V(x, 0.0f, -20f), V(0.04f, 0.01f, 14f), 0f, 0, 0);
        g[mConcrete].Box(V(-13.5f, 5.5f, -26f), V(17f, 11f, 1.2f), 0.06f, 0, 1);
        g[mConcrete].Box(V(13.5f, 5.5f, -26f), V(17f, 11f, 1.2f), 0.06f, 0, 1);
        g[mConcrete].Box(V(0, 8.0f, -26f), V(10f, 6f, 1.2f), 0.06f, 0, 1);
        g[cBlack].Box(V(0, 2.5f, -26.3f), V(5.6f, 5f, 0.4f), 0.05f, 0, 1);   // the tunnel mouth, dark inside
        for (int i = 0; i < 24; i++) { float a = Mathf.PI * i / 23f; gl[gCyan].Box(V(Mathf.Cos(a) * 3.1f, 5.0f + Mathf.Sin(a) * 1.4f, -25.3f), V(0.18f, 0.18f, 0.12f), 0.04f, 0, 1); }
        foreach (float s in new[] { -1f, 1f }) { gl[gCyan].Box(V(s * 3.1f, 2.5f, -25.35f), V(0.18f, 5f, 0.12f), 0.04f, 0, 1); }
        gl[gPink].Box(V(0, 9.6f, -25.3f), V(9f, 1.4f, 0.2f), 0.06f, 0, 1);
        gl[gLed].Box(V(0, 9.6f, -25.2f), V(8.6f, 1.1f, 0.05f), 0.03f, 0, 1);
        foreach (float s in new[] { -1f, 1f }) for (float y = 3f; y < 10f; y += 2.2f) gl[gLilac].Box(V(s * 13f, y, -25.3f), V(10f, 0.12f, 0.08f), 0.03f, 0, 1);
        // turnstiles across the middle, with a glowing reader each
        for (int i = 0; i < 6; i++)
        {
            float x = -7.5f + i * 3.0f;
            var m = TR(V(x, 0, -17f));
            Bx(g[mSteel], m, V(0, 0.55f, 0), V(0.5f, 1.1f, 1.2f), 0.08f, 2);
            Bx(g[cBlack], m, V(0, 1.12f, 0), V(0.52f, 0.06f, 1.22f), 0.03f, 1);
            Bx(gl[i % 2 == 0 ? gCyan : gPink], m, V(0, 1.0f, -0.62f), V(0.3f, 0.12f, 0.03f), 0.01f, 0);
            for (int k = 0; k < 3; k++) Rod(g[mSteel], P3(m, V(0.28f, 0.95f, 0)), P3(m, V(0.28f + 0.6f * Mathf.Cos(k * 2.09f), 0.95f + 0.0f, 0.6f * Mathf.Sin(k * 2.09f))), 0.04f);
            Mark(V(x, 0, -17f), 1.1f);
        }
        // ticket booths with lit windows
        foreach (float s in new[] { -1f, 1f })
        {
            var m = TR(V(s * 12f, 0, -17f));
            // 12 (CAM12): each booth is its own Fade12_ object (with its lit window and sign strip), so the follow camera fades the one between the lens and her
            var gb = new Group("Fade12_TicketBooth_" + (s < 0 ? "W" : "E"), t, true, 0.5f);
            Bx(gb[mConcrete], m, V(0, 1.25f, 0), V(2.6f, 2.5f, 2.0f), 0.08f, 2);
            Bx(gb[gWarm], m, V(0, 1.55f, -1.02f), V(1.9f, 0.8f, 0.04f), 0.03f, 1);
            Bx(gb[mSteel], m, V(0, 2.6f, -0.2f), V(3.2f, 0.12f, 2.4f), 0.04f, 1);
            Bx(gb[s < 0 ? gPink : gCyan], m, V(0, 2.5f, -1.42f), V(3.2f, 0.08f, 0.05f), 0.02f, 1);
            gb.Flush();
            Mark(V(s * 12f, 0, -17f), 2f);
        }
        // queue posts and belts either side of the turnstiles
        for (int row = 0; row < 3; row++)
            foreach (float s in new[] { -1f, 1f })
            {
                float z = -19f - row * 1.4f;
                for (int i = 0; i < 4; i++)
                {
                    Vector3 p = V(s * (3.5f + i * 1.2f), 0, z);
                    gp[mSteel].Lathe(p, new[] { V2(0, 0), V2(0.2f, 0), V2(0.2f, 0.03f), V2(0.04f, 0.06f), V2(0.04f, 0.95f), V2(0.07f, 0.98f), V2(0, 0.98f) }, 8);
                    if (i > 0) Rod(gp[gRed], p + V(0, 0.85f, 0), p + V(-s * 1.2f, 0.85f, 0), 0.03f);
                }
            }
        // street lamps and banners on the concourse
        foreach (var lp in new[] { V(-16f, 0, -14.5f), V(16f, 0, -14.5f), V(-16f, 0, -22f), V(16f, 0, -22f) })
        {
            gp[mIron].Lathe(lp, new[] { V2(0, 0), V2(0.2f, 0), V2(0.2f, 0), V2(0.08f, 0.5f), V2(0.07f, 5.2f), V2(0, 5.3f) }, 10);
            Rod(gp[mIron], lp + V(0, 5.2f, 0), lp + V(-Mathf.Sign(lp.x) * 0.8f, 5.45f, 0), 0.07f);
            gl[gWarm].Ball(lp + V(-Mathf.Sign(lp.x) * 0.9f, 5.35f, 0), V(0.4f, 0.28f, 0.4f), 8);
        }
        g.Flush(); gl.Flush();
        // the way out: a lit doorway behind the exit ring, the ring painted on the floor and a signpost (its pin stays at +1.7, 3.5, 0.3)
        var eg = new Group("exit", t, true, 0.5f);
        var el = new Group("exitglow", t, true, 0.4f) { shadows = false };
        var ga = new Group("Fade12_ExitGate", t, true, 0.5f);   // 12 (CAM12): the doorway hid her at the exit ring from the closer camera; it fades, the ring and the signpost do not
        foreach (float sx in new[] { 9.9f, 13.1f }) { Bx(ga[mSteel], TR(V(sx, 0, -12.9f)), V(0, 1.75f, 0), V(0.3f, 3.5f, 0.4f), 0.06f, 1); Bx(ga[gCyan], TR(V(sx, 0, -12.9f)), V(0, 1.75f, -0.21f), V(0.1f, 3.3f, 0.03f), 0.01f, 0); }
        Bx(ga[mSteel], TR(V(11.5f, 0, -12.9f)), V(0, 3.5f, 0), V(3.5f, 0.3f, 0.4f), 0.06f, 1);
        Bx(ga[gCyan], TR(V(11.5f, 0, -12.9f)), V(0, 3.5f, -0.21f), V(3.3f, 0.1f, 0.03f), 0.01f, 0);
        Bx(ga[cBlack], TR(V(11.5f, 0, -13.0f)), V(0, 1.7f, 0), V(2.8f, 3.4f, 0.1f), 0.02f, 0);
        ga.Flush();
        Vector3 e = V(11.5f, 0, -10.5f);
        el[gCyan].Lathe(e + V(0, 0.03f, 0), new[] { V2(1.22f, 0), V2(1.0f, 0) }, 40);
        eg[mRubber].Lathe(e + V(0, 0.028f, 0), Disc(1.0f, 0f), 40);
        var em = TR(e);
        Bx(el[gWhite], em, V(-0.35f, 0.05f, 0f), V(0.7f, 0.03f, 0.22f), 0.012f, 1);
        BxR(el[gWhite], em, V(0.18f, 0.05f, 0.14f), V(0, -35, 0), V(0.55f, 0.03f, 0.2f), 0.01f, 1);
        BxR(el[gWhite], em, V(0.18f, 0.05f, -0.14f), V(0, 35, 0), V(0.55f, 0.03f, 0.2f), 0.01f, 1);
        Vector3 sp = e + V(1.7f, 0, 0.3f);
        eg[mSteel].Lathe(sp, new[] { V2(0, 0), V2(0.2f, 0), V2(0.2f, 0), V2(0.1f, 0.4f), V2(0.07f, 0.6f), V2(0.07f, 2.4f), V2(0.1f, 2.5f), V2(0, 2.5f) }, 10);
        var bm = TR(sp + V(0, 2.65f, 0));
        Bx(eg[mSteel], bm, V(0, 0, 0), V(1.64f, 0.94f, 0.12f), 0.05f, 2);
        Bx(el[gPink], bm, V(0, 0, -0.04f), V(1.5f, 0.8f, 0.06f), 0.04f, 2);
        Bx(eg[cWhite], bm, V(-0.08f, 0, -0.085f), V(0.7f, 0.12f, 0.02f), 0.01f, 1);
        BxR(eg[cWhite], bm, V(0.34f, 0.12f, -0.085f), V(0, 0, -40f), V(0.38f, 0.1f, 0.02f), 0.01f, 1);
        BxR(eg[cWhite], bm, V(0.34f, -0.12f, -0.085f), V(0, 0, 40f), V(0.38f, 0.1f, 0.02f), 0.01f, 1);
        Mark(e, 2.4f); Mark(sp, 0.5f);
        eg.Flush(); el.Flush();
    }

    // ---------- people: stage hands, merch and catering staff, entrance staff ----------

    static Mesh s_BlobQuad;

    static void PeopleBuild(Transform t)
    {
        var root = Node("People12", t);
        var blobMat = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/s12_contact_shadow.mat");
        if (s_BlobQuad == null) { var q = new RMB(); q.Quad(Vector3.zero, 1f); s_BlobQuad = q.SaveTo(MeshOut, "v12ar_blob_quad", false); }
        int count = 0;
        void Stand(string who, Vector3 p, float yaw, bool block)
        {
            var holder = Node("Staff_" + (++count), root);
            holder.position = p; holder.rotation = Quaternion.Euler(0, yaw, 0);
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(Person(who), holder);
            inst.transform.localPosition = Vector3.zero; inst.transform.localRotation = Quaternion.identity;
            if (blobMat != null)
            {
                var s = new GameObject("ContactShadow12"); s.transform.SetParent(holder, false);
                s.transform.localPosition = V(0, 0.02f, 0); s.transform.localScale = V(1.1f, 1f, 1.1f);
                s.AddComponent<MeshFilter>().sharedMesh = s_BlobQuad;
                var r = s.AddComponent<MeshRenderer>(); r.sharedMaterial = blobMat;
                r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            }
            holder.gameObject.AddComponent<Town12Chatter>();
            holder.gameObject.SetActive(false);
            if (block) Blk(p.x, p.z, 0.4f);
        }
        Stand("Crew12_Orange", V(7.0f, 0, -6.95f), 0f, false);        // behind the merch counter (blocked by its own line)
        Stand("Folk12_Mom", V(10.6f, 0, 7.5f), 90f, true);
        Stand("Crew12_Yellow", V(10.0f, 0, 4.6f), 90f, true);
        Stand("Crew12_Mint", V(-2.6f, 0, -13.0f), 0f, true);           // a steward at the tunnel mouth
        Stand("Crew12_Orange", V(2.8f, 0, -13.2f), 0f, true);
        for (int i = 0; i < 4; i++) Stand(new[] { "Folk12_Dad", "Folk12_Kid", "Folk12_Grandma", "Folk12_Boy" }[i], V(-5.2f + i * 0.9f, 0, -20.3f - (i % 2) * 0.5f), 0f + i * 8f, false);
        for (int i = 0; i < 3; i++) Stand(new[] { "Folk12_Mom", "Folk12_Grandpa", "Crew12_Mint" }[i], V(4.6f + i * 1.0f, 0, -20.8f), -10f, false);
        Stand("Crew12_Yellow", V(-9.5f, 0, -16.0f), 90f, false); Stand("Crew12_Orange", V(9.5f, 0, -16.0f), -90f, false);
        // VEN12D: a band of floor fans in front of the stage, behind the pit barrier, one lane left clear in the middle for the walk to the stage (no blockers: they are not in the way)
        {
            string[] who = { "Folk12_Kid", "Folk12_Mom", "Folk12_Boy", "Folk12_Dad", "Folk12_Grandma", "Folk12_Kid", "Crew12_Mint", "Folk12_Grandpa", "Folk12_Boy", "Folk12_Mom", "Crew12_Yellow", "Folk12_Dad", "Folk12_Kid", "Crew12_Orange" };
            int k = 0;
            foreach (float s in new[] { -1f, 1f })
                for (int i = 0; i < 7; i++)
                {
                    int row = i % 2; float x = s * (3.35f + (i / 2) * 0.95f + row * 0.45f), z = 0.15f + row * 0.85f;
                    if (Mathf.Abs(x) > 6.2f) x = s * (6.0f - row * 0.5f);
                    Stand(who[k++ % who.Length], V(x, 0, z), 0f + s * (4f + i * 3f), false);
                }
        }
        var wake = Node("PeopleWake12", t).gameObject.AddComponent<Town12People>();
        wake.root = root;
        Debug.Log("WT_ARENA12_PEOPLE holders=" + count);
    }
}
