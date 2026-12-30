// FURN40 round 2: the rooms themselves. Groups of things with a clear middle instead of a row along the walls, staged corners in the furniture shop,
// mouldings and goods on the long walls, and the parts round 1 left (stage, drums, dog house, stands, fitting rooms, dress forms). Racks, stands, the
// keeper, the door, the mirror and the turning stands stay where they are; every new blocker is listed in CHECKLIST.md. Everything goes into materials
// the room already draws.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using WorldTour.World;
using WorldTour.Core.Meta;
using S = Furn40Shapes;
using Geo = WorldTour.World.Furn40Geo;

public static partial class Interior12Builder
{
    static void Turn40(Kit k, Material m, Vector3 at, int seg, params Vector2[] prof) { Q(k, m).Turned(at, prof, seg); }

    /// <summary>A thin picture-frame moulding on a wall: <paramref name="c"/> its middle, w along the wall, h high, facing as <paramref name="face"/> (front -z).</summary>
    static void Mould40(Kit k, Material m, Vector3 c, Quaternion face, float w, float h, float t = 0.05f)
    {
        var p = Q(k, m, Matrix4x4.TRS(c, face, Vector3.one), m != M.brass && m != M.gold);
        foreach (float s in new[] { -1f, 1f })
        {
            p.Box(V(0, s * (h - t) * 0.5f, 0), V(w, t, 0.035f), 0f);
            p.Box(V(s * (w - t) * 0.5f, 0, 0), V(t, h - t * 2f, 0.035f), 0f);
        }
    }

    /// <summary>A row of mouldings along a side wall (west = -1, east = +1) between z0 and z1.</summary>
    static void SideMoulds40(Kit k, Material m, float side, float z0, float z1, int n, float y0, float y1)
    {
        float each = (z1 - z0) / n;
        for (int i = 0; i < n; i++) Mould40(k, m, V(side * 6.475f, (y0 + y1) * 0.5f, z0 + each * (i + 0.5f)), side > 0 ? FaceWest : FaceEast, each - 0.22f, y1 - y0);
    }

    static void PlateShelf40(Kit k, Material wood, Vector3 c, Quaternion face, float w, params Material[] things)
    {
        var o = Matrix4x4.TRS(c, face, Vector3.one);
        var p = Q(k, wood, o);
        p.Slab(V(0, 0, -0.13f), w, 0.05f, 0.26f, 0.08f, 0.018f, 3);
        foreach (float s in new[] { -1f, 1f }) p.Box(V(s * (w * 0.5f - 0.16f), -0.09f, -0.04f), V(0.05f, 0.14f, 0.08f), 0.015f);
        for (int i = 0; i < things.Length; i++)
        {
            float x = -w * 0.5f + w * (i + 0.5f) / things.Length;
            var q = Q(k, things[i], o);
            if (i % 3 == 0) q.Turned(V(x, 0.025f, -0.13f), new[] { V2(0, 0), V2(0.06f, 0), V2(0.09f, 0.09f), V2(0.045f, 0.19f), V2(0.055f, 0.23f), V2(0, 0.23f) }, 12);
            else if (i % 3 == 1) { q.Box(V(x - 0.04f, 0.14f, -0.13f), V(0.07f, 0.23f, 0.17f), 0.008f); q.Box(V(x + 0.04f, 0.12f, -0.13f), V(0.06f, 0.19f, 0.17f), 0.008f); }
            else q.Turned(V(x, 0.025f, -0.13f), new[] { V2(0, 0), V2(0.11f, 0), V2(0.12f, 0.1f), V2(0.125f, 0.12f), V2(0, 0.13f) }, 14);
        }
    }

    // ---------------------------------------------------------------- the furniture shop: three staged rooms on one long step

    static void Showroom40(Kit k, Theme t, string[] keys)
    {
        for (int i = 0; i < 5; i++)
        {
            float x = -4.8f + i * 2.4f;
            RackEmpty(k, keys[i], V(x, 0, 5.0f), V(x, 0, 3.3f));
            PlaceKit.Block(k.Blocks, x, 5.0f, 1.1f);
        }
        // one low step along the back in the floor's own boards (the rugs under each room are in the floor picture), with a rounded wooden nose
        Box(k.R(t.Floor, true), V(0, 0.084f, 5.32f), V(12.7f, 0.17f, 2.2f), 0.02f);
        Box(k.R(M.woodDark, true), V(0, 0.083f, 4.2f), V(12.74f, 0.178f, 0.09f), 0.035f);
        string[] paint = { "#86a9bb", "#dfa3ab", "", "#9fb887" };
        var rooms = new[] { (-6.35f, -3.65f, 0), (-3.55f, 1.15f, 1), (1.25f, 6.35f, 3) };
        foreach (var (x0, x1, pi) in rooms)
        {
            var wall = Paint("i12_vignette_" + pi, paint[pi], 0.25f);
            float cx = (x0 + x1) * 0.5f, w = x1 - x0;
            Q(k, wall, true).Panel(V(cx, 1.33f, 6.38f), w - 0.06f, 2.5f, 0.08f, 0.3f, 0.02f, 0.02f, 6);
            Box(k.R(M.paintWhite, true), V(cx, 2.6f, 6.37f), V(w - 0.55f, 0.07f, 0.13f), 0.025f);
            Box(k.R(M.paintWhite, true), V(cx, 0.22f, 6.33f), V(w - 0.1f, 0.14f, 0.05f), 0.012f);
        }
        foreach (float x in new[] { -3.6f, 1.2f })
        {
            // the half walls between the rooms
            Box(k.R(M.paintWhite, true), V(x, 0.83f, 5.95f), V(0.11f, 1.37f, 0.85f), 0.045f);
            Box(k.R(M.woodDark, true), V(x, 1.55f, 5.95f), V(0.17f, 0.08f, 0.92f), 0.035f);
            Turn40(k, M.ceramic, V(x, 1.59f, 5.75f), 12, V2(0, 0), V2(0.05f, 0), V2(0.1f, 0.08f), V2(0.045f, 0.19f), V2(0.06f, 0.23f), V2(0, 0.23f));
        }
        // the living room
        Frame(k, V(-5.45f, 1.95f, 6.31f), Quaternion.identity, 0.62f, 0.8f, 2, M.woodDark);
        Frame(k, V(-4.62f, 2.05f, 6.31f), Quaternion.identity, 0.8f, 0.6f, 5, M.woodDark);
        var low = Matrix4x4.Translate(V(-4.85f, 0.145f, 4.5f));
        var tw = Q(k, M.woodDark, low);
        tw.Slab(V(0, 0.29f, 0), 0.95f, 0.06f, 0.42f, 0.2f, 0.025f, 5);
        foreach (float sx in new[] { -1f, 1f }) foreach (float sz in new[] { -1f, 1f }) tw.Leg(V(sx * 0.37f, 0, sz * 0.13f), V(sx * 0.32f, 0.27f, sz * 0.11f), 0.016f, 0.03f, 7);
        Turn40(k, M.ceramic, V(-4.7f, 0.465f, 4.5f), 14, V2(0, 0), V2(0.05f, 0), V2(0.09f, 0.06f), V2(0.04f, 0.14f), V2(0.05f, 0.17f), V2(0, 0.17f));
        Box(k.R(M.F(6)), V(-5.05f, 0.49f, 4.5f), V(0.26f, 0.05f, 0.2f), 0.012f, Yaw(12f));
        Plant(k, V(-6.0f, 0.145f, 5.75f), 1.35f, 21, true);
        // the bedroom
        Frame(k, V(-2.4f, 2.0f, 6.31f), Quaternion.identity, 1.0f, 0.66f, 7, M.paintWhite);
        Sconce(k, V(-3.25f, 1.85f, 6.3f), Quaternion.identity);
        Cabinet40(k, V(-1.05f, 0.425f, 5.85f), 0.55f, 0.56f, 0.45f, 1);
        TableLamp(k, V(-1.05f, 0.705f, 5.85f), M.F(1));
        PlateShelf40(k, M.woodDark, V(0.0f, 2.3f, 6.33f), Quaternion.identity, 1.3f, M.F(1), M.F(4), M.ceramic, M.F(2));
        // the dining room
        PlateShelf40(k, M.woodDark, V(2.4f, 1.72f, 6.33f), Quaternion.identity, 1.5f, M.ceramic, M.F(2), M.F(7), M.ceramic);
        foreach (var (x, f) in new[] { (1.95f, 6), (2.4f, 3), (2.85f, 6) })
        {
            Q(k, M.paper).Turned(V(x, 2.25f, 6.32f), new[] { V2(0, 0), V2(0.17f, 0) }, 3);
            Cyl(k.R(M.paper), V(x, 2.25f, 6.33f), 0.17f, 0.03f, 18, Quaternion.Euler(-90f, 0, 0));
            Cyl(k.R(M.F(f)), V(x, 2.25f, 6.295f), 0.1f, 0.012f, 18, Quaternion.Euler(-90f, 0, 0));
        }
        Frame(k, V(4.2f, 2.0f, 6.31f), Quaternion.identity, 0.7f, 0.86f, 4, M.woodDark);
        Frame(k, V(5.45f, 1.9f, 6.31f), Quaternion.identity, 0.62f, 0.62f, 9, M.woodDark);
        Pendant40(k, 2.4f, 5.0f, 2.3f, t.Shade);
        Box(k.R(M.iron), V(2.4f, (H + 2.6f) * 0.5f, 5.0f), V(0.014f, H - 2.6f, 0.014f), 0f);
        Ball(k.R(M.bulb, false, null, ShadowCastingMode.Off), V(2.4f, 2.33f, 5.0f), V(0.11f, 0.12f, 0.11f), null, 8);
        Plant(k, V(6.0f, 0.145f, 5.8f), 1.2f, 22, true);
    }

    static void LowTable40(Kit k, Vector3 at, float w, float d)
    {
        var o = Matrix4x4.Translate(at);
        var wood = Q(k, M.wood, o);
        wood.Slab(V(0, 0.36f, 0), w, 0.055f, d, Mathf.Min(w, d) * 0.48f, 0.022f, 5);
        foreach (float sx in new[] { -1f, 1f }) foreach (float sz in new[] { -1f, 1f }) wood.Leg(V(sx * w * 0.34f, 0, sz * d * 0.34f), V(sx * w * 0.28f, 0.34f, sz * d * 0.28f), 0.016f, 0.03f, 7);
        Q(k, M.ceramic, o).Turned(V(0.05f, 0.388f, 0), new[] { V2(0, 0), V2(0.05f, 0), V2(0.085f, 0.06f), V2(0.035f, 0.13f), V2(0.048f, 0.16f), V2(0, 0.16f) }, 12);
    }

    /// <summary>A long low step along a side wall in the floor's boards, in place of two little display trays.</summary>
    static void SideStep40(Kit k, Theme t, float x, float z0, float z1, float w)
    {
        float cz = (z0 + z1) * 0.5f, d = z1 - z0, inner = x < 0 ? x + w * 0.5f : x - w * 0.5f;
        Box(k.R(t.Floor, true), V(x, 0.084f, cz), V(w, 0.17f, d), 0.02f);
        Box(k.R(M.woodDark, true), V(inner, 0.083f, cz), V(0.09f, 0.178f, d + 0.04f), 0.035f);
        foreach (float z in new[] { z0, z1 }) Box(k.R(M.woodDark, true), V(x, 0.083f, z), V(w, 0.178f, 0.09f), 0.035f);
    }

    /// <summary>The furniture shop's two small groups either side of the turning stand, and mouldings on its long side walls.</summary>
    static void FurnitureRoom40(Kit k, Theme t)
    {
        if (Furn40.Layout)
        {
            // left: a sofa with a low table before it and a tall lamp behind
            Vector3 c = V(-2.75f, 0, -1.65f);
            var face = Yaw(-30f);
            Sofa40(k, c + V(-0.12f, 0, 0.2f), face, M.F(10), 1.45f);
            LowTable40(k, c + face * V(0.1f, 0, -0.55f), 0.66f, 0.38f);
            FloorLamp(k, c + V(0.55f, 0, 0.72f), M.F(7));
            PlaceKit.Block(k.Blocks, c.x, c.z, 0.75f);
            // right: two armchairs toward each other round a table, a tall plant behind
            c = V(2.75f, 0, -1.65f);
            Chair(k, c + V(0.45f, 0, 0.02f), Yaw(62f), M.woodDark, M.F(6), true);
            Chair(k, c + V(-0.3f, 0, 0.42f), Yaw(-20f), M.woodDark, M.F(3), true);
            LowTable40(k, c + V(-0.12f, 0, -0.32f), 0.55f, 0.42f);
            Plant(k, c + V(0.6f, 0, 0.7f), 1.15f, 31, true);
            PlaceKit.Block(k.Blocks, c.x, c.z, 0.75f);
        }
        if (Furn40.Layout)
        {
            SideStep40(k, t, -5.46f, -1.75f, 3.1f, 1.8f); SideStep40(k, t, 5.33f, -0.3f, 3.35f, 1.5f);
            // she keeps off the step between two displays, where the old trays left floor
            PlaceKit.BlockLine(k.Blocks, new Vector2(-5.3f, -0.6f), new Vector2(-5.3f, 2.0f), 0.65f);
            PlaceKit.BlockLine(k.Blocks, new Vector2(5.3f, 0.5f), new Vector2(5.3f, 2.4f), 0.55f);
        }
        if (Furn40.Walls)
        {
            SideMoulds40(k, t.Trim, -1f, -5.8f, -0.2f, 3, 1.35f, 2.55f);
            SideMoulds40(k, t.Trim, -1f, 3.4f, 6.2f, 2, 1.35f, 2.55f);
            SideMoulds40(k, t.Trim, 1f, -0.4f, 6.2f, 4, 1.35f, 2.75f);
            PlateShelf40(k, M.woodDark, V(6.45f, 2.05f, 1.45f), FaceWest, 1.4f, M.F(5), M.F(2), M.ceramic, M.F(3));
            PlateShelf40(k, M.woodDark, V(6.45f, 2.05f, 4.0f), FaceWest, 1.4f, M.ceramic, M.F(1), M.F(7), M.F(2));
        }
    }

    // ---------------------------------------------------------------- the boutique

    static void BoutiqueRoom40(Kit k, Theme t)
    {
        if (Furn40.Layout)
        {
            // a round two-tier table of hats, folded things and a bag
            Vector3 c = V(2.4f, 0, -1.35f);
            Turn40(k, M.woodPale, c, 28, V2(0, 0), V2(0.34f, 0), V2(0.34f, 0.04f), V2(0.09f, 0.1f), V2(0.08f, 0.62f), V2(0.62f, 0.66f), V2(0.65f, 0.7f), V2(0.62f, 0.74f), V2(0, 0.74f));
            Turn40(k, M.woodPale, c + V(0, 0.74f, 0), 20, V2(0, 0), V2(0.035f, 0), V2(0.035f, 0.3f), V2(0.3f, 0.32f), V2(0.31f, 0.35f), V2(0.29f, 0.37f), V2(0, 0.37f));
            Hat40(k, c + V(0, 1.11f, 0), M.F(0), M.F(7));
            Hat40(k, c + V(-0.42f, 0.74f, -0.12f), M.F(3), M.F(10));
            Hat40(k, c + V(0.2f, 0.74f, 0.42f), M.F(2), M.F(1));
            for (int i = 0; i < 4; i++) Q(k, M.F(new[] { 4, 2, 0, 3 }[i])).Box(c + V(0.34f, 0.775f + i * 0.062f, -0.3f), V(0.34f, 0.058f, 0.26f), 0.028f, 2, 0, 18f - i * 4f);
            Bag40(k, c + V(-0.12f, 0.74f, -0.44f), M.F(6));
            Bag40(k, c + V(0.46f, 0.74f, 0.14f), M.F(10));
            PlaceKit.Block(k.Blocks, c.x, c.z, 0.7f);
            // a round tufted seat with flowers in the middle
            Vector3 o = V(-2.3f, 0, 0.55f);
            Turn40(k, M.woodPale, o, 28, V2(0, 0), V2(0.62f, 0), V2(0.62f, 0.09f), V2(0, 0.09f));
            Turn40(k, M.F(0), o + V(0, 0.09f, 0), 32, V2(0, 0), V2(0.6f, 0), V2(0.67f, 0.08f), V2(0.68f, 0.2f), V2(0.64f, 0.3f), V2(0.52f, 0.34f), V2(0, 0.34f));
            Turn40(k, M.F(0), o + V(0, 0.43f, 0), 24, V2(0.27f, 0), V2(0.25f, 0.3f), V2(0.2f, 0.4f), V2(0.1f, 0.43f), V2(0, 0.43f));
            for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4f; Ball(k.R(M.gold), o + V(Mathf.Cos(a) * 0.272f, 0.62f, Mathf.Sin(a) * 0.272f), V(0.045f, 0.045f, 0.045f), null, 8); }
            Plant(k, o + V(0, 0.86f, 0), 1.0f, 33);
            PlaceKit.Block(k.Blocks, o.x, o.z, 0.72f);
            Vector3 q = V(-2.25f, 0, -2.0f);
            Turn40(k, M.woodPale, q, 28, V2(0, 0), V2(0.56f, 0), V2(0.58f, 0.06f), V2(0.55f, 0.1f), V2(0, 0.1f));
            Mannequin40(k, q + V(-0.22f, 0.1f, 0.12f), M.F(4));
            Mannequin40(k, q + V(0.24f, 0.1f, -0.14f), M.F(2));
            PlaceKit.Block(k.Blocks, q.x, q.z, 0.65f);
        }
        if (Furn40.Walls)
        {
            // pale pilasters between the back wall's departments, with an arched rail from one to the next
            float[] px = { -6.34f, -3.72f, -1.36f, 1.76f, 4.1f, 6.34f };
            foreach (float x in px)
            {
                Box(k.R(M.paintWhite, true), V(x, 1.45f, 6.42f), V(0.15f, 2.9f, 0.13f), 0.05f, null, 2);
                Box(k.R(M.paintWhite, true), V(x, 0.11f, 6.4f), V(0.24f, 0.22f, 0.19f), 0.04f, null, 2);
                Box(k.R(M.gold), V(x, 2.9f, 6.4f), V(0.24f, 0.09f, 0.19f), 0f);
                Ball(k.R(M.gold), V(x, 3.04f, 6.4f), V(0.15f, 0.17f, 0.13f), null, 8);
            }
            foreach (var (a, b) in new[] { (-6.34f, -3.72f), (-3.72f, -1.36f), (1.76f, 4.1f), (4.1f, 6.34f) })
            {
                var pts = new List<Vector3>();
                for (int i = 0; i <= 14; i++) { float u = i / 14f; pts.Add(V(Mathf.Lerp(a, b, u), 2.62f + Mathf.Sin(u * Mathf.PI) * 0.3f, 6.38f)); }
                Q(k, M.paintWhite, true).Tube(0.045f, 0.045f, 8, pts.ToArray());
            }
            SideMoulds40(k, M.paintWhite, 1f, -5.8f, -0.8f, 3, 1.4f, 3.9f);
            SideMoulds40(k, M.paintWhite, 1f, -0.6f, 6.2f, 3, 2.5f, 3.95f);
            SideMoulds40(k, M.paintWhite, -1f, -2.0f, 1.4f, 2, 1.35f, 2.55f);
            // a shelf of hat boxes over the dress rail and two framed groups in the big empty panels
            Box(k.R(M.woodPale, true), V(6.3f, 2.28f, 0.55f), V(0.38f, 0.05f, 2.1f), 0.015f);
            for (int i = 0; i < 4; i++) HatBox40(k, V(6.3f, 2.305f, -0.25f + i * 0.53f), 0.2f - (i % 2) * 0.03f, M.F(new[] { 0, 2, 3, 4 }[i]));
            foreach (var (z, y, w, h, s) in new[] { (-4.95f, 2.85f, 0.7f, 0.9f, 1), (-3.3f, 2.55f, 0.62f, 0.62f, 6), (-3.3f, 3.35f, 0.62f, 0.62f, 4), (-1.65f, 2.85f, 0.7f, 0.9f, 9) })
                Frame(k, V(6.44f, y, z), FaceWest, w, h, s, M.gold);
        }
    }

    static void Hat40(Kit k, Vector3 at, Material felt, Material band)
    {
        Turn40(k, felt, at, 18, V2(0, 0), V2(0.2f, 0), V2(0.21f, 0.012f), V2(0.19f, 0.022f), V2(0.11f, 0.03f), V2(0.105f, 0.12f), V2(0.085f, 0.16f), V2(0, 0.17f));
        Turn40(k, band, at + V(0, 0.032f, 0), 18, V2(0.114f, 0), V2(0.112f, 0.04f));
    }

    static void Bag40(Kit k, Vector3 at, Material m)
    {
        Q(k, m).Soft(at + V(0, 0.11f, 0), V(0.3f, 0.22f, 0.13f), 0.3f, 0.45f, 0, 0, 0, 16, 6);
        Q(k, M.gold).Bent(0.011f, 5, 4, at + V(-0.09f, 0.2f, 0), at + V(-0.05f, 0.31f, 0), at + V(0.05f, 0.31f, 0), at + V(0.09f, 0.2f, 0));
    }

    static void HatBox40(Kit k, Vector3 at, float r, Material m)
    {
        Turn40(k, m, at, 18, V2(0, 0), V2(r, 0), V2(r, r * 1.1f), V2(0, r * 1.1f));
        Turn40(k, M.paintWhite, at + V(0, r * 1.1f, 0), 18, V2(r * 0.6f, 0), V2(r * 1.07f, 0.001f), V2(r * 1.07f, 0.05f), V2(r * 0.6f, 0.065f), V2(0, 0.065f));
    }

    /// <summary>The two fitting rooms: rose partitions with panels and rounded tops on white posts, a framed glass and a dress on the side she sees first.</summary>
    static void Fitting40(Kit k, Theme t)
    {
        foreach (float z in new[] { -6.0f, -4.2f, -2.4f })
        {
            Q(k, t.Wainscot, true).Panel(V(-5.48f, 1.33f, z), 1.98f, 2.5f, 0.09f, 0.34f, 0.03f, 0.02f, 8);
            foreach (float face in new[] { -0.055f, 0.055f })
            {
                Mould40(k, M.paintWhite, V(-5.48f, 0.55f, z + face), Quaternion.identity, 1.6f, 0.75f);
                Mould40(k, M.paintWhite, V(-5.48f, 1.73f, z + face), Quaternion.identity, 1.6f, 1.35f);
            }
            Box(k.R(M.paintWhite, true), V(-4.45f, 1.36f, z), V(0.14f, 2.72f, 0.14f), 0.05f, null, 2);
            Ball(k.R(M.gold), V(-4.45f, 2.8f, z), V(0.17f, 0.19f, 0.17f), null, 12);
        }
        // the first thing on the left when she comes in: a tall framed glass, a hook with a dress on a hanger
        Box(k.R(M.mirror), V(-5.78f, 1.45f, -6.07f), V(0.6f, 1.55f, 0.015f), 0f);
        Mould40(k, M.gold, V(-5.78f, 1.45f, -6.09f), Quaternion.identity, 0.74f, 1.69f, 0.08f);
        Ball(k.R(M.gold), V(-5.78f, 2.36f, -6.09f), V(0.22f, 0.14f, 0.07f), null, 10);
        Ball(k.R(M.gold), V(-4.98f, 1.86f, -6.1f), V(0.07f, 0.07f, 0.09f), null, 8);
        Dress(k, V(-4.98f, 1.86f, -6.17f), Quaternion.identity, M.F(2));
    }

    /// <summary>A dress form on a turned wooden stand: a shaped body in the dress, a flared skirt with soft pleats, a brass knob for a neck.</summary>
    static void Mannequin40(Kit k, Vector3 at, Material dress)
    {
        var wood = Q(k, M.woodPale);
        for (int i = 0; i < 3; i++)
        {
            float a = i * 2.0944f + 0.5f;
            wood.Bent(0.018f, 6, 4, at + V(Mathf.Cos(a) * 0.2f, 0.018f, Mathf.Sin(a) * 0.2f), at + V(Mathf.Cos(a) * 0.09f, 0.07f, Mathf.Sin(a) * 0.09f), at + V(0, 0.17f, 0));
        }
        wood.Tube(0.018f, 0.018f, 8, at + V(0, 0.14f, 0), at + V(0, 0.55f, 0));
        float[] y = { 0.45f, 0.6f, 0.78f, 0.93f, 1.02f }, r = { 0.3f, 0.25f, 0.17f, 0.11f, 0.1f }, amp = { 0.09f, 0.08f, 0.05f, 0.01f, 0f };
        var part = new Geo.Part(); const int n = 48;
        for (int j = 0; j < y.Length; j++)
        {
            Geo.Edge[] e = Geo.Round(r[j], r[j] * 0.85f, n, 8, amp[j], 0f);
            for (int i = 0; i < e.Length; i++) part.Vert(V(e[i].P.x, y[j], e[i].P.y), V(e[i].N.x, 0.3f, e[i].N.y).normalized);
        }
        int m = part.P.Count / y.Length;
        for (int j = 0; j + 1 < y.Length; j++)
            for (int i = 0; i < m; i++)
            {
                int a = j * m + i, b = j * m + (i + 1) % m, c = a + m, d = b + m;
                part.Tri(a, c, b); part.Tri(b, c, d);
            }
        Q(k, dress).Add(part, Matrix4x4.Translate(at));
        Turn40(k, dress, at + V(0, 1.02f, 0), 20, V2(0.1f, 0), V2(0.13f, 0.14f), V2(0.165f, 0.27f), V2(0.14f, 0.36f), V2(0.06f, 0.42f), V2(0, 0.43f));
        Turn40(k, M.gold, at + V(0, 0.99f, 0), 20, V2(0.106f, 0), V2(0.112f, 0.03f), V2(0.108f, 0.06f));
        Turn40(k, M.display, at + V(0, 1.43f, 0), 14, V2(0.052f, 0), V2(0.042f, 0.08f), V2(0, 0.085f));
        Turn40(k, M.gold, at + V(0, 1.51f, 0), 12, V2(0.048f, 0), V2(0.05f, 0.018f), V2(0.018f, 0.035f), V2(0.035f, 0.065f), V2(0.022f, 0.095f), V2(0, 0.1f));
    }

    // ---------------------------------------------------------------- the turning stands (furniture, music, pets)

    static void Stand40(Kit k, Vector3 at)
    {
        Turn40(k, M.woodDark, at, 44, V2(0, 0), V2(1.21f, 0), V2(1.23f, 0.03f), V2(1.21f, 0.06f), V2(1.15f, 0.075f), V2(1.12f, 0.1f), V2(1.14f, 0.15f), V2(1.19f, 0.17f), V2(1.19f, 0.195f), V2(1.16f, 0.21f), V2(0, 0.21f));
        Ring(k.R(M.brass), at + V(0, 0.212f, 0), Quaternion.identity, 1.1f, 0.022f, 44, 6);
        Cyl(k.R(M.F(1)), at + V(0, 0.2f, 0), 1.02f, 0.02f, 44);
        for (int i = 0; i < 14; i++)
        {
            float a = i * Mathf.PI * 2f / 14f;
            Ball(k.R(M.bulb, false, null, ShadowCastingMode.Off), at + V(Mathf.Cos(a) * 1.165f, 0.11f, Mathf.Sin(a) * 1.165f), V(0.06f, 0.06f, 0.06f), null, 8);
        }
    }

    // ---------------------------------------------------------------- the music shop

    static void Stage40(Kit k)
    {
        var o = Matrix4x4.Translate(V(3.6f, 0, 5.2f));
        var deck = Q(k, M.woodDark, o, true);
        deck.Add(Geo.Loft(i => Geo.RoundRect(4.5f, 2.42f, 0.08f, 0.08f, 1.0f, 1.0f, i, 10), Geo.Bevel(0.27f, 0.035f)), Matrix4x4.identity);
        Q(k, M.woodPale, o, true).Add(Geo.Loft(i => Geo.RoundRect(4.26f, 2.2f, 0.06f, 0.06f, 0.9f, 0.9f, i, 10), Geo.Bevel(0.035f, 0.012f)), Matrix4x4.Translate(V(0, 0.265f, 0)));
        var trim = Geo.RoundRect(4.5f, 2.42f, 0.08f, 0.08f, 1.0f, 1.0f, 0f, 10);
        var line = new List<Vector3>();
        foreach (var e in trim) if (e.P.y < 0.2f) line.Add(V(e.P.x, 0.235f, e.P.y));
        line.Sort((a, b) => Mathf.Atan2(a.z - 0.6f, a.x).CompareTo(Mathf.Atan2(b.z - 0.6f, b.x)));
        Q(k, M.brass, o).Tube(0.028f, 0.028f, 8, line.ToArray());
        foreach (float x in new[] { -1.35f, -0.45f, 0.45f, 1.35f })
        {
            Q(k, M.black, o).Turned(V(x, 0.3f, -1.04f), new[] { V2(0, 0), V2(0.11f, 0), V2(0.085f, 0.075f), V2(0, 0.08f) }, 12);
            Ball(k.R(M.bulb, false, null, ShadowCastingMode.Off), V(3.6f + x, 0.355f, 4.19f), V(0.1f, 0.07f, 0.06f), null, 8);
        }
        // stars on the velvet
        foreach (var (x, y, s) in new[] { (2.0f, 2.45f, 0.2f), (2.75f, 2.9f, 0.13f), (3.6f, 2.35f, 0.3f), (4.5f, 2.85f, 0.14f), (5.2f, 2.4f, 0.21f), (4.3f, 1.7f, 0.11f), (2.7f, 1.65f, 0.1f) })
            Q(k, M.brass).Add(Geo.Loft(i => Geo.Star(s, s * 0.45f, 5, 4, i), Geo.Bevel(0.05f, 0.015f)), Matrix4x4.TRS(V(x, y, 6.22f), Quaternion.Euler(-90f, 0, 0), Vector3.one));
    }

    static void Drum40(Kit k, Vector3 c, float r, float h, Quaternion turn)
    {
        var o = Matrix4x4.TRS(c, turn, Vector3.one);
        Q(k, M.lacquer[0], o).Turned(V(0, -h * 0.5f, 0), new[] { V2(0, 0), V2(r, 0), V2(r, h), V2(0, h) }, 22);
        foreach (float s in new[] { -1f, 1f })
        {
            Q(k, M.paintWhite, o).Turned(V(0, s * h * 0.5f - 0.006f, 0), new[] { V2(0, s > 0 ? 0 : 0.012f), V2(r * 0.93f, s > 0 ? 0 : 0.012f), V2(r * 0.93f, s > 0 ? 0.012f : 0), V2(0, s > 0 ? 0.012f : 0) }, 22);
            Ring(k.R(M.chrome), c + turn * V(0, s * h * 0.5f, 0), turn, r, 0.018f, 24, 6);
        }
    }

    static void Drums40(Kit k, Vector3 at)
    {
        var face = Quaternion.Euler(90f, 0, 0);
        Drum40(k, at + V(0, 0.34f, -0.05f), 0.32f, 0.38f, face);
        Cyl(k.R(M.lacquer[7]), at + V(0, 0.34f, -0.255f), 0.1f, 0.006f, 18, Quaternion.Euler(-90f, 0, 0));
        Drum40(k, at + V(-0.23f, 0.8f, 0.02f), 0.14f, 0.16f, Quaternion.Euler(-18f, 0, 8f));
        Drum40(k, at + V(0.23f, 0.8f, 0.02f), 0.15f, 0.17f, Quaternion.Euler(-18f, 0, -8f));
        Drum40(k, at + V(0.6f, 0.46f, -0.1f), 0.2f, 0.34f, Quaternion.identity);
        Drum40(k, at + V(-0.55f, 0.6f, -0.2f), 0.18f, 0.13f, Quaternion.identity);
        var chrome = Q(k, M.chrome);
        foreach (var p in new[] { V(0.6f, 0, -0.1f), V(-0.55f, 0, -0.2f) })
            for (int i = 0; i < 3; i++) { float a = i * 2.0944f; chrome.Tube(0.012f, 0.012f, 6, at + p + V(Mathf.Cos(a) * 0.17f, 0, Mathf.Sin(a) * 0.17f), at + p + V(Mathf.Cos(a) * 0.08f, 0.36f, Mathf.Sin(a) * 0.08f)); }
        foreach (var (p, h, r) in new[] { (V(-0.72f, 0, 0.3f), 1.12f, 0.27f), (V(0.78f, 0, 0.33f), 1.2f, 0.3f) })
        {
            chrome.Tube(0.014f, 0.01f, 6, at + p + V(0, 0.2f, 0), at + p + V(0, h, 0));
            for (int i = 0; i < 3; i++) { float a = i * 2.0944f + 0.4f; chrome.Tube(0.011f, 0.011f, 6, at + p + V(Mathf.Cos(a) * 0.22f, 0.012f, Mathf.Sin(a) * 0.22f), at + p + V(0, 0.26f, 0)); }
            Q(k, M.brass, Matrix4x4.TRS(at + p + V(0, h, 0), Quaternion.Euler(-8f, 0, p.x > 0 ? 7f : -7f), Vector3.one)).Turned(Vector3.zero, new[] { V2(0, 0.012f), V2(r, 0), V2(r, 0.008f), V2(0.07f, 0.03f), V2(0.04f, 0.055f), V2(0, 0.06f) }, 26);
        }
        // her stool
        Turn40(k, M.black, at + V(0, 0, 0.45f), 20, V2(0, 0), V2(0.15f, 0), V2(0.03f, 0.05f), V2(0.025f, 0.45f), V2(0.19f, 0.47f), V2(0.2f, 0.53f), V2(0.17f, 0.56f), V2(0, 0.56f));
    }

    static void MusicRoom40(Kit k, Theme t)
    {
        if (Furn40.Layout)
        {
            // two bins of records back to back with a small speaker on top: the middle of the right half
            Vector3 c = V(2.6f, 0, -1.9f);
            var wood = Q(k, M.woodDark, Matrix4x4.Translate(c));
            foreach (float sx in new[] { -0.5f, 0.5f })
            {
                wood.Box(V(sx, 0.31f, 0), V(0.86f, 0.08f, 0.7f), 0.02f);
                foreach (float s in new[] { -1f, 1f })
                {
                    wood.Box(V(sx, 0.45f, s * 0.33f), V(0.86f, 0.24f, 0.045f), 0.02f);
                    wood.Box(V(sx + s * 0.41f, 0.48f, 0), V(0.045f, 0.3f, 0.66f), 0.02f);
                    foreach (float z in new[] { -1f, 1f }) wood.Leg(V(sx + s * 0.37f, 0, z * 0.3f), V(sx + s * 0.34f, 0.3f, z * 0.27f), 0.018f, 0.033f, 7);
                }
                for (int i = 0; i < 9; i++)
                    Box(k.R(i % 2 == 0 ? M.L(i + (sx > 0 ? 2 : 0)) : M.black), c + V(sx - 0.33f + i * 0.082f, 0.52f + (i % 3) * 0.012f, 0), V(0.022f, 0.36f, 0.55f), 0.006f, Quaternion.Euler(0, 0, -11f));
            }
            PlaceKit.Block(k.Blocks, c.x, c.z, 0.8f);
            Plant(k, c + V(0.05f, 0, 0.55f), 1.2f, 41, true);
            // the listening corner: two round seats and a low table with a record player, a tall lamp behind
            Vector3 o = V(-2.6f, 0, -0.1f);
            foreach (var (p, m) in new[] { (V(-0.55f, 0, -0.05f), 6), (V(0.5f, 0, -0.3f), 2) })
            {
                Turn40(k, M.F(m), o + p, 20, V2(0, 0.04f), V2(0.27f, 0.04f), V2(0.33f, 0.14f), V2(0.33f, 0.28f), V2(0.27f, 0.4f), V2(0, 0.43f));
                Turn40(k, M.woodDark, o + p, 16, V2(0, 0), V2(0.24f, 0), V2(0.24f, 0.04f));
            }
            Vector3 tt = o + V(0.02f, 0, 0.22f);
            Turn40(k, M.woodDark, tt, 24, V2(0, 0), V2(0.22f, 0), V2(0.22f, 0.03f), V2(0.05f, 0.07f), V2(0.05f, 0.4f), V2(0.4f, 0.43f), V2(0.42f, 0.47f), V2(0.4f, 0.5f), V2(0, 0.5f));
            Box(k.R(M.lacquer[3]), tt + V(0, 0.545f, 0), V(0.42f, 0.09f, 0.34f), 0.025f);
            Cyl(k.R(M.black), tt + V(-0.04f, 0.59f, 0), 0.14f, 0.012f, 22);
            Cyl(k.R(M.lacquer[0]), tt + V(-0.04f, 0.602f, 0), 0.045f, 0.004f, 14);
            FloorLamp(k, o + V(-0.15f, 0, 0.72f), M.F(3));
            PlaceKit.Block(k.Blocks, o.x, o.z, 0.85f);
        }
        if (Furn40.Walls)
        {
            SideMoulds40(k, t.Trim, -1f, -5.8f, -0.4f, 3, 1.35f, 2.55f);
            // framed records over the low panels, shelves of records and boxes
            foreach (var (z, f) in new[] { (-4.9f, 1), (-3.1f, 5), (-1.3f, 2) })
            {
                Vector3 c = V(-6.44f, 1.95f, z);
                Box(k.R(M.black), c, V(0.03f, 0.66f, 0.66f), 0.012f);
                Cyl(k.R(M.black), c + V(0.02f, 0, 0), 0.27f, 0.012f, 26, Quaternion.Euler(0, 0, -90f));
                Cyl(k.R(M.L(f)), c + V(0.034f, 0, 0), 0.1f, 0.006f, 18, Quaternion.Euler(0, 0, -90f));
                Mould40(k, M.brass, c + V(0.02f, 0, 0), FaceEast, 0.7f, 0.7f, 0.04f);
            }
            PlateShelf40(k, M.woodDark, V(0.3f, 2.0f, 6.45f), Quaternion.identity, 1.5f, M.L(1), M.L(2), M.L(5), M.black);
            PlateShelf40(k, M.woodDark, V(0.3f, 1.45f, 6.45f), Quaternion.identity, 1.5f, M.L(6), M.L(7), M.black, M.L(0));
            Frame(k, V(-3.2f, 2.45f, 6.46f), Quaternion.identity, 0.6f, 0.8f, 4, M.black);
        }
    }

    // ---------------------------------------------------------------- the pet shop

    /// <summary>A dog house with rounded walls, an arched door, a two-sided shingled roof and a bone over the door; s as before.</summary>
    static void DogHouse40(Kit k, Vector3 at, Quaternion face, float s)
    {
        var o = Matrix4x4.TRS(at, face, Vector3.one * s);
        var red = Q(k, M.lacquer[0], o);
        red.Slab(V(0, 0.33f, 0), 0.92f, 0.66f, 0.9f, 0.09f, 0.035f, 4);
        var gable = Geo.Loft(i => Geo.RoundRect(0.66f, 0.66f, 0.05f, i, 3), Geo.Bevel(0.86f, 0.02f));
        red.Add(gable, Matrix4x4.TRS(V(0, 0.64f, -0.43f), Quaternion.Euler(0, 0, 45f), Vector3.one) * Matrix4x4.Rotate(Quaternion.Euler(90f, 0, 0)));
        var white = Q(k, M.lacquer[3], o);
        var arch = new List<Vector3> { V(-0.22f, 0.02f, -0.46f) };
        for (int i = 0; i <= 10; i++) { float a = Mathf.PI - Mathf.PI * i / 10f; arch.Add(V(Mathf.Cos(a) * 0.22f, 0.34f + Mathf.Sin(a) * 0.22f, -0.46f)); }
        arch.Add(V(0.22f, 0.02f, -0.46f));
        white.Tube(0.035f, 0.035f, 7, arch.ToArray());
        Q(k, M.black, o).Panel(V(0, 0.29f, -0.453f), 0.4f, 0.54f, 0.012f, 0.2f, 0.01f, 0.003f, 10);
        var roof = Q(k, M.woodDark, o);
        foreach (float side in new[] { -1f, 1f })
        {
            var slope = Quaternion.Euler(0, 0, side * -45f);
            for (int i = 0; i < 4; i++)
            {
                float d = 0.08f + i * 0.175f;
                Vector3 p = V(side * d * 0.7071f, 1.17f - d * 0.7071f, 0) + slope * V(0, 0.01f + i * 0.006f, 0);
                roof.Box(p, V(0.2f, 0.05f, 1.06f), 0.022f, 2, 0, 0, side * -45f);
            }
        }
        roof.Tube(0.05f, 0.05f, 8, V(0, 1.19f, -0.54f), V(0, 1.19f, 0.54f));
        white.Tube(0.028f, 0.028f, 6, V(-0.11f, 0.74f, -0.475f), V(0.11f, 0.74f, -0.475f));
        foreach (float x in new[] { -0.11f, 0.11f }) foreach (float y in new[] { -0.032f, 0.032f }) white.Ball(V(x, 0.74f + y, -0.475f), V(0.075f, 0.07f, 0.05f), 8);
    }

    static void PetsRoom40(Kit k, Theme t)
    {
        if (Furn40.Layout)
        {
            // the basket corner: a big basket bed with a sleeping cat, a scratching post and two balls
            Vector3 c = V(-3.9f, 0, -0.4f);
            DogBed(k, c + V(-0.15f, 0, -0.1f), 0.55f, M.coir, M.F(0));
            SleepingCat(k, c + V(-0.15f, 0.14f, -0.1f), Yaw(30f), 0.85f, M.F(11));
            Turn40(k, M.F(7), c + V(0.55f, 0, 0.35f), 18, V2(0, 0), V2(0.25f, 0), V2(0.26f, 0.05f), V2(0.23f, 0.08f), V2(0, 0.08f));
            Turn40(k, M.coir, c + V(0.55f, 0.08f, 0.35f), 14, V2(0.08f, 0), V2(0.08f, 1.04f), V2(0, 1.04f));
            Turn40(k, M.F(0), c + V(0.55f, 0.55f, 0.35f), 18, V2(0.07f, 0), V2(0.3f, 0.01f), V2(0.31f, 0.06f), V2(0.07f, 0.07f));
            SleepingCat(k, c + V(0.55f, 1.2f, 0.35f), Yaw(-40f), 0.6f, M.ceramic);
            DogBed(k, c + V(0.2f, 0, -0.55f), 0.36f, M.F(2), M.F(7));
            Plant(k, c + V(-0.5f, 0, 0.55f), 1.15f, 42, true);
            Turn40(k, M.F(7), c + V(0.55f, 1.12f, 0.35f), 18, V2(0, 0), V2(0.19f, 0), V2(0.2f, 0.04f), V2(0.17f, 0.08f), V2(0, 0.08f));
            Ball(k.R(M.L(2)), c + V(0.5f, 0.09f, -0.45f), V(0.18f, 0.18f, 0.18f), null, 12);
            Ball(k.R(M.L(7)), c + V(-0.6f, 0.07f, 0.6f), V(0.14f, 0.14f, 0.14f), null, 10);
            PlaceKit.Block(k.Blocks, c.x, c.z, 0.75f);
            // the treats table: bags of food, bowls
            Vector3 d = V(2.7f, 0, -2.0f);
            Turn40(k, M.wood, d, 28, V2(0, 0), V2(0.3f, 0), V2(0.3f, 0.04f), V2(0.07f, 0.1f), V2(0.07f, 0.5f), V2(0.56f, 0.53f), V2(0.59f, 0.565f), V2(0.56f, 0.6f), V2(0, 0.6f));
            foreach (var (p, m, yaw) in new[] { (V(-0.2f, 0, 0.12f), 3, -12f), (V(0.18f, 0, 0.18f), 0, 9f), (V(0.02f, 0, -0.06f), 2, 4f) })
            {
                Q(k, M.F(m)).Soft(d + p + V(0, 0.79f, 0), V(0.3f, 0.4f, 0.18f), 0.22f, 0.3f, 0, yaw, 0, 18, 6);
                Box(k.R(M.paper), d + p + Yaw(yaw) * V(0, 0.76f, -0.095f), V(0.19f, 0.13f, 0.008f), 0f, Yaw(yaw));
            }
            for (int i = 0; i < 3; i++)
                Turn40(k, M.L(i * 2 + 1), d + V(-0.3f + i * 0.3f, 0.6f, -0.33f), 16, V2(0, 0), V2(0.08f, 0), V2(0.12f, 0.07f), V2(0.1f, 0.07f), V2(0.07f, 0.025f), V2(0, 0.025f));
            // a taller tier in the middle and sacks leaning on the foot
            Turn40(k, M.wood, d + V(0, 0.6f, 0.02f), 18, V2(0.035f, 0), V2(0.035f, 0.5f), V2(0.27f, 0.52f), V2(0.28f, 0.555f), V2(0.26f, 0.58f), V2(0, 0.58f));
            foreach (var (x, m) in new[] { (-0.12f, 1), (0.12f, 6) }) Q(k, M.F(m)).Soft(d + V(x, 1.32f, 0.02f), V(0.2f, 0.28f, 0.14f), 0.22f, 0.3f, 0, x * 60f, 0, 18, 6);
            Q(k, M.F(3)).Soft(d + V(0.55f, 0.27f, 0.28f), V(0.36f, 0.54f, 0.26f), 0.25f, 0.35f, 0, -20f, -6f, 18, 6);
            Q(k, M.F(5)).Soft(d + V(-0.55f, 0.21f, 0.3f), V(0.32f, 0.42f, 0.24f), 0.25f, 0.35f, 0, 25f, 7f, 18, 6);
            PlaceKit.Block(k.Blocks, d.x, d.z, 0.8f);
        }
        if (Furn40.Walls)
        {
            SideMoulds40(k, t.Trim, -1f, -5.8f, -0.2f, 3, 1.35f, 2.55f);
            SideMoulds40(k, t.Trim, 1f, 4.3f, 6.2f, 1, 1.35f, 2.75f);
            PlateShelf40(k, M.wood, V(0.55f, 2.0f, 6.45f), Quaternion.identity, 1.7f, M.F(0), M.ceramic, M.L(2), M.F(3));
            PlateShelf40(k, M.wood, V(0.55f, 1.4f, 6.45f), Quaternion.identity, 1.7f, M.L(7), M.F(10), M.F(6), M.L(5));
        }
    }
}
