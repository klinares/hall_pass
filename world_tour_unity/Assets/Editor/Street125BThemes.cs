// Stage 12.5 (STREETB): the four streets' geometry. Shared pieces first (materials of a palette, ground, a generic shopfront, props), then one builder per street:
// club (Neon Alley, evening), theater (Marquee Row, dusk), arena (Gate Plaza, night), festival (Market Lane, golden hour). Everything is the V12B kit's rounded geometry
// merged per material; fronts face -z (the camera), the shops stand on the north side, the south side stays low (nothing taller than 2 m between her and the lens).
using System;
using System.Collections.Generic;
using UnityEngine;
using static V12B;

public static partial class Street125B
{
    // ---------------------------------------------------------------- a palette -> the materials every street needs

    sealed class Pal
    {
        public string farTex = null, roadTex = "asphalt", walkTex = "paving", wallTex = "brick_tan", roadMask = null;
        public float roadTile = 3f, roadSmooth = 0.8f, walkTile = 2.4f, walkSmooth = 0.75f;
        public string far, road, walk, walkS, kerb, paint, wall, wall2, trim, wood, metal, metalDark, brass, roof, tank;
        public string window = "#fff0d0"; public Color windowEmit = new Color(1.2f, 0.9f, 0.55f);
        public string lamp = "#ffd9a8"; public Color lampEmit = new Color(3.6f, 2.6f, 1.6f);
        public string bulb = "#ffd9f8"; public Color bulbEmit = new Color(3.0f, 1.4f, 2.8f);
    }

    sealed class M
    {
        public string p;
        public Material far, road, walkN, walkS, kerb, paint, wall, wall2, trim, wood, metal, metalDark, brass, roof, tank;
        public Material glassLit, globe, bulb, wire, tyre, carGlass, carHead, carTail, soil, beacon;
        public Material[] facades;
    }

    static M Mk(string p, Pal c)
    {
        var m = new M { p = p };
        m.far = PbrT(p + "_far", c.farTex ?? c.roadTex, c.far, 3f, 1f, 0.5f);
        m.road = PbrT(p + "_road", c.roadTex, c.road, c.roadTile, 1f, c.roadSmooth, c.roadMask);
        m.walkN = PbrT(p + "_walk", c.walkTex, c.walk, c.walkTile, 0.9f, c.walkSmooth);
        m.walkS = PbrT(p + "_walks", c.walkTex, c.walkS ?? c.walk, c.walkTile, 0.9f, c.walkSmooth);
        m.kerb = PbrT(p + "_kerb", "ashlar", c.kerb, 1.2f, 1.2f, 0.6f);
        m.paint = PbrT(p + "_paint", "plaster", c.paint, 2f, 0.4f, 0.6f);
        m.wall = PbrT(p + "_wall", c.wallTex, c.wall, 2f, 1f, 0.6f);
        m.wall2 = PbrT(p + "_wall2", c.wallTex == "brick_tan" ? "brick_red" : c.wallTex, c.wall2 ?? c.wall, 2f, 1f, 0.6f);
        m.trim = PbrT(p + "_trim", "plaster", c.trim, 2f, 0.6f, 0.5f);
        m.wood = PbrT(p + "_wood", "wood", c.wood, 2f, 1f, 0.7f);
        m.metal = PbrT(p + "_metal", "metal", c.metal, 1f, 0.5f, 0.85f);
        m.metalDark = PbrT(p + "_metal_dark", "metal", c.metalDark, 1f, 0.5f, 0.8f);
        m.brass = PbrT(p + "_brass", "metal", c.brass, 0.6f, 0.4f, 1f);
        m.roof = PbrT(p + "_roof", "ashlar", c.roof, 3f, 0.6f, 0.3f);
        m.tank = PbrT(p + "_tank", "plaster2", c.tank, 2f, 0.6f, 0.4f);
        m.glassLit = Flat(p + "_glass_lit", Hex(c.window), 0.9f, 0f, c.windowEmit);
        m.globe = Flat(p + "_globe", Hex(c.lamp), 0.5f, 0f, c.lampEmit);
        m.bulb = Flat(p + "_bulb", Hex(c.bulb), 0.5f, 0f, c.bulbEmit);
        m.wire = Pbr(p + "_wire", "metal", "#3a3450", 1f, 0.5f, 0.4f);
        m.tyre = Flat(p + "_tyre", Hex("#17151f"), 0.3f);
        m.carGlass = Flat(p + "_car_glass", Hex("#5a6aa0"), 0.9f);
        m.carHead = Flat(p + "_car_head", Hex("#fff6dc"), 0.6f, 0f, new Color(2.4f, 2.1f, 1.4f));
        m.carTail = Flat(p + "_car_tail", Hex("#ff3040"), 0.5f, 0f, new Color(2.2f, 0.25f, 0.3f));
        m.soil = Flat(p + "_soil", Hex("#2e2218"), 0.2f);
        m.beacon = Flat(p + "_beacon", Hex("#ff4a6a"), 0.3f, 0f, new Color(4f, 0.35f, 0.5f));
        return m;
    }

    // ---------------------------------------------------------------- ground (the same bands in every street)

    static void Ground(M m, bool kerbs = true, float roadTop = -0.03f)
    {
        var far = new Grp(PlaceOf(Id(m)), "Far", s_Hero) { Lightmapped = false, Shadows = false };
        far.Box(m.far, new Vector3(0, -0.5f, 0), new Vector3(180f, 0.9f, 140f), 0f);   // top at -0.05
        far.Flush();
        var g = new Grp(PlaceOf(Id(m)), "Ground", s_Hero) { Lm = 0.4f };
        g.Span(m.walkN, -34f, 34f, -0.3f, 0.0f, ZWalkN, 12f, 0.02f);          // north sidewalk (and the strip in front of the shops)
        g.Span(m.road, -34f, 34f, -0.3f, roadTop, ZWalkS, ZWalkN, 0f);         // the road
        g.Span(m.walkS, -34f, 34f, -0.3f, 0.0f, -9.6f, ZWalkS, 0.02f);         // south sidewalk
        if (kerbs)
            foreach (float z in new[] { ZWalkN, ZWalkS })
            {
                g.Span(m.kerb, -34f, -3.4f, -0.05f, 0.1f, z - 0.15f, z + 0.15f, 0.04f);
                g.Span(m.kerb, 3.4f, 34f, -0.05f, 0.1f, z - 0.15f, z + 0.15f, 0.04f);
                g.Span(m.kerb, -3.4f, 3.4f, -0.05f, 0.015f, z - 0.15f, z + 0.15f, 0.01f);   // dropped at the crossing
            }
        // the crossing and the dashes of the road
        for (int i = 0; i < 5; i++) g.Box(m.paint, new Vector3(-1.8f + i * 0.9f, -0.02f, (ZWalkN + ZWalkS) / 2f), new Vector3(0.5f, 0.02f, ZWalkN - ZWalkS - 0.6f), 0f);
        for (int i = 0; i < 24; i++) { float x = -33f + i * 2.9f; if (Mathf.Abs(x) < 4.4f || (x > -21f && x < -15f)) continue; g.Box(m.paint, new Vector3(x, -0.02f, (ZWalkN + ZWalkS) / 2f), new Vector3(1.5f, 0.02f, 0.14f), 0f); }
        // drains and manholes
        foreach (float x in new[] { -11f, -6.5f, 8f, 14f })
        {
            g.Box(m.metalDark, new Vector3(x, 0.005f, ZWalkN - 0.35f), new Vector3(0.6f, 0.03f, 0.22f), 0.01f);
            g.Box(m.metalDark, new Vector3(x + 0.4f, 0.005f, ZWalkS + 0.35f), new Vector3(0.6f, 0.03f, 0.22f), 0.01f);
        }
        foreach (var p in new[] { new Vector3(-9f, 0f, -1.6f), new Vector3(10f, 0f, -2.2f) })
        {
            g.Cyl(m.metalDark, p + Vector3.up * -0.015f, 0.46f, 0.05f, 22, 0.01f);
            g.Cyl(m.metal, p + Vector3.up * -0.012f, 0.34f, 0.05f, 22, 0.01f);
        }
        g.Flush();
    }

    static string Id(M m) { return m.p == "sbc" ? "club" : m.p == "sbt" ? "theater" : m.p == "sba" ? "arena" : "festival"; }
    static Grp G(M m, string name, float lm = 0.4f, bool lightmapped = true) { return new Grp(PlaceOf(Id(m)), name, s_Hero) { Lm = lm, Lightmapped = lightmapped }; }

    // ---------------------------------------------------------------- a generic shopfront

    sealed class ShopDef
    {
        public string word; public float cx, w; public string neon, window, awning; public Color glow;
        public Material facade, wall, trimM;
        public int doorSide = 1;          // 1 = door on the east half, -1 = west, 0 = none
        public float top = 11.2f;
        public Action<Grp, float, float> windowGoods;   // fills the window: (group, x0, x1)
    }

    static void Shop(M m, Grp body, Grp up, ShopDef s)
    {
        float cx = s.cx, w = s.w, z0 = ZFront;
        string key = s.word.ToLower().Replace(' ', '_');
        var neonMat = Glow(m.p + "_neon_" + key, s.neon, 2.8f, 0.4f);
        var winMat = Glow(m.p + "_win_" + key, s.window, 1.5f, 0.9f);
        var awn = Fabric(m.p + "_awn_" + key, s.awning, 0.45f);
        var boardMat = PbrT(m.p + "_board_" + key, "wood", "#150f28", 2f, 0.6f, 0.6f);
        Material wallM = s.wall ?? m.wall;
        body.Span(wallM, cx - w / 2f, cx + w / 2f, 0f, 3.6f, z0 + 0.35f, z0 + 6f, 0.04f);
        body.Span(wallM, cx - w / 2f, cx - w / 2f + 0.5f, 0f, 3.6f, z0 - 0.08f, z0 + 0.4f, 0.05f);
        body.Span(wallM, cx + w / 2f - 0.5f, cx + w / 2f, 0f, 3.6f, z0 - 0.08f, z0 + 0.4f, 0.05f);
        body.Span(m.trim, cx - w / 2f + 0.5f, cx + w / 2f - 0.5f, 0f, 0.62f, z0 - 0.04f, z0 + 0.4f, 0.04f);
        body.Span(m.trim, cx - w / 2f, cx + w / 2f, 3.25f, 3.6f, z0 - 0.1f, z0 + 0.4f, 0.05f);
        bool door = s.doorSide != 0 && w > 4f;
        float dx = door ? cx + s.doorSide * (w / 2f - 1.25f) : 0f;
        float wx0 = s.doorSide >= 0 ? cx - w / 2f + 0.55f : (door ? dx + 0.9f : cx - w / 2f + 0.55f);
        float wx1 = s.doorSide >= 0 ? (door ? dx - 0.9f : cx + w / 2f - 0.55f) : cx + w / 2f - 0.55f;
        const float wy0 = 0.62f, wy1 = 3.15f;
        body.Span(winMat, wx0, wx1, wy0, wy1, z0 + 0.32f, z0 + 0.36f, 0f);
        body.Span(m.wood, wx0 - 0.08f, wx1 + 0.08f, wy1, wy1 + 0.1f, z0 - 0.02f, z0 + 0.36f, 0.02f);
        body.Span(m.wood, wx0 - 0.08f, wx1 + 0.08f, wy0 - 0.08f, wy0, z0 - 0.06f, z0 + 0.36f, 0.02f);
        body.Span(m.wood, wx0 - 0.08f, wx0, wy0, wy1, z0 - 0.02f, z0 + 0.36f, 0.02f);
        body.Span(m.wood, wx1, wx1 + 0.08f, wy0, wy1, z0 - 0.02f, z0 + 0.36f, 0.02f);
        body.Span(m.wood, (wx0 + wx1) / 2f - 0.04f, (wx0 + wx1) / 2f + 0.04f, wy0, wy1, z0, z0 + 0.34f, 0.02f);
        body.Span(m.wood, wx0, wx1, 2.45f, 2.51f, z0, z0 + 0.34f, 0.02f);
        body.Span(m.wood, wx0 + 0.1f, wx1 - 0.1f, 1.0f, 1.06f, z0 + 0.1f, z0 + 0.32f, 0.02f);
        if (s.windowGoods != null) s.windowGoods(body, wx0 + 0.25f, wx1 - 0.25f);
        else for (int i = 0; i < 5; i++) body.Box(i % 2 == 0 ? m.brass : m.metal, new Vector3(Mathf.Lerp(wx0 + 0.3f, wx1 - 0.3f, i / 4f), 1.2f, z0 + 0.22f), new Vector3(0.22f, 0.3f, 0.2f), 0.05f);
        if (door)
        {
            body.Span(m.wood, dx - 0.62f, dx + 0.62f, 0f, 2.5f, z0 - 0.04f, z0 + 0.4f, 0.03f);
            body.Span(m.metalDark, dx - 0.5f, dx + 0.5f, 0.02f, 2.4f, z0 + 0.04f, z0 + 0.12f, 0.04f);
            body.Span(winMat, dx - 0.34f, dx + 0.34f, 1.05f, 2.25f, z0 + 0.0f, z0 + 0.06f, 0f);
            body.Ball(m.brass, new Vector3(dx + 0.38f, 1.1f, z0 - 0.03f), new Vector3(0.09f, 0.09f, 0.09f), 8);
            body.Span(m.kerb, dx - 0.7f, dx + 0.7f, 0f, 0.1f, z0 - 0.42f, z0 - 0.04f, 0.03f);
        }
        Awning(body, awn, m.metalDark, new Vector3(cx, 3.3f, z0 - 0.08f), 180f, w - 0.2f, 1.45f, 0.45f);
        body.Span(neonMat, cx - w / 2f + 0.1f, cx + w / 2f - 0.1f, 2.82f, 2.88f, z0 - 1.55f, z0 - 1.5f, 0.02f);
        float bw = Mathf.Min(3.8f, w - 1f);
        body.Box(boardMat, new Vector3(cx, 4.2f, z0 - 0.3f), new Vector3(bw, 1.0f, 0.2f), 0.05f);
        body.Box(neonMat, new Vector3(cx, 4.2f, z0 - 0.42f), new Vector3(bw - 0.1f, 0.06f, 0.04f), 0.01f);
        foreach (float bx in new[] { cx - bw / 2f + 0.3f, cx + bw / 2f - 0.3f }) body.Rod(m.metalDark, new Vector3(bx, 4.7f, z0 - 0.4f), new Vector3(bx, 4.7f, z0 + 0.05f), 0.03f, 6);
        SignText(s_Hero, s.word, new Vector3(cx, 4.2f, z0 - 0.45f), 0f, new Vector2(bw - 0.6f, 0.78f), Hex(s.neon));
        float top = s.top;
        Material fac = s.facade ?? m.facades[0];
        up.Span(fac, cx - w / 2f, cx + w / 2f, 3.6f, top, z0 - 0.0f, z0 + 6f, 0.05f);
        up.Box(s.trimM ?? m.trim, new Vector3(cx, 3.7f, z0 - 0.1f), new Vector3(w + 0.1f, 0.22f, 0.5f), 0.07f);
        up.Box(s.trimM ?? m.trim, new Vector3(cx, top + 0.2f, z0 + 2.9f), new Vector3(w + 0.5f, 0.4f, 6.5f), 0.12f);
        up.Box(m.roof, new Vector3(cx, top + 0.45f, z0 + 3f), new Vector3(w - 0.3f, 0.12f, 5.6f), 0.03f);
        up.Box(m.metal, new Vector3(cx + w * 0.2f, top + 1.0f, z0 + 3.6f), new Vector3(1.8f, 1.0f, 1.4f), 0.07f);
        up.Cyl(m.metalDark, new Vector3(cx - w * 0.2f, top + 1.0f, z0 + 2.2f), 0.3f, 1.0f, 12, 0.04f);
        foreach (float bx in new[] { cx - w * 0.22f, cx + w * 0.22f }) up.Box(m.metalDark, new Vector3(bx, 6.4f, z0 - 0.2f), new Vector3(0.9f, 0.22f, 0.3f), 0.04f);
        Color wc = Hex(s.window);
        L(new Vector3(cx - w * 0.2f, 1.8f, z0 + 0.6f), wc, 5f, 7f);
        L(new Vector3(cx, 2.6f, z0 - 1.0f), s.glow, 8f, 9f);
        L(new Vector3(cx, 4.2f, z0 - 1.2f), s.glow, 9f, 9f);
    }

    /// <summary>A building filling a gap with no shop in it: a plain wall (optionally with pilasters) the full depth, a cornice and a roof.</summary>
    static void Wall(M m, Grp body, Grp up, float x0, float x1, float top, Material fac, Material wallM = null)
    {
        float z0 = ZFront, cx = (x0 + x1) / 2f, w = x1 - x0;
        body.Span(wallM ?? m.wall, x0, x1, 0f, 3.6f, z0 + 0.1f, z0 + 6f, 0.04f);
        body.Span(m.trim, x0, x1, 0f, 0.3f, z0 - 0.06f, z0 + 0.1f, 0.03f);
        up.Span(fac, x0, x1, 3.6f, top, z0, z0 + 6f, 0.05f);
        up.Box(m.trim, new Vector3(cx, 3.7f, z0 - 0.1f), new Vector3(w + 0.1f, 0.22f, 0.5f), 0.07f);
        up.Box(m.trim, new Vector3(cx, top + 0.2f, z0 + 2.9f), new Vector3(w + 0.5f, 0.4f, 6.5f), 0.12f);
        up.Box(m.roof, new Vector3(cx, top + 0.45f, z0 + 3f), new Vector3(w - 0.3f, 0.12f, 5.6f), 0.03f);
    }

    // ---------------------------------------------------------------- small props

    static void Umbrella(Grp g, Material cloth, Material pole, Vector3 at, float h, float r)
    {
        g.Cyl(pole, at + Vector3.up * (h / 2f), 0.035f, h, 8, 0.005f);
        g.Lathe(cloth, at + Vector3.up * h, new[] { new Vector2(0.02f, 0.28f), new Vector2(r * 0.4f, 0.22f), new Vector2(r * 0.8f, 0.1f), new Vector2(r, -0.02f), new Vector2(r * 0.96f, -0.06f), new Vector2(0f, -0.04f) }, 16);
    }

    static void Mannequin(Grp g, Material dress, Material skin, Material pole, Vector3 at, float yaw = 0f)
    {
        g.Cyl(pole, at + Vector3.up * 0.02f, 0.2f, 0.04f, 14, 0.01f);
        g.Cyl(pole, at + Vector3.up * 0.55f, 0.025f, 1.05f, 8, 0f);
        g.Lathe(dress, at + Vector3.up * 0.55f, new[] { new Vector2(0.01f, 0f), new Vector2(0.24f, 0.02f), new Vector2(0.17f, 0.35f), new Vector2(0.11f, 0.5f), new Vector2(0.15f, 0.62f), new Vector2(0.01f, 0.66f) }, 14);
        g.Ball(skin, at + Vector3.up * 1.36f, new Vector3(0.17f, 0.22f, 0.17f), 10);
        g.Cyl(skin, at + Vector3.up * 1.24f, 0.04f, 0.1f, 8, 0f);
    }

    static void Guitar(Grp g, Material body, Material neck, Vector3 at, float yaw, float tilt = 0f)
    {
        Quaternion q = Quaternion.Euler(0, yaw, tilt);
        g.Ball(body, at + q * new Vector3(0, 0, 0), new Vector3(0.32f, 0.38f, 0.1f), 10, new Vector3(0, yaw, tilt));
        g.Ball(body, at + q * new Vector3(0, 0.26f, 0), new Vector3(0.24f, 0.28f, 0.1f), 10, new Vector3(0, yaw, tilt));
        g.Box(neck, Matrix4x4.TRS(at + q * new Vector3(0, 0.78f, 0), q, Vector3.one), new Vector3(0.06f, 0.72f, 0.035f), 0.01f);
        g.Box(neck, Matrix4x4.TRS(at + q * new Vector3(0, 1.2f, 0), q, Vector3.one), new Vector3(0.1f, 0.16f, 0.04f), 0.015f);
    }

    static void Tree(Grp g, Material trunk, Material[] leaves, Vector3 at, float h, float r, int seed)
    {
        var rng = new System.Random(seed);
        g.Cyl(trunk, at + Vector3.up * (h * 0.3f), 0.12f, h * 0.6f, 8, 0.02f);
        for (int i = 0; i < 5; i++)
        {
            Vector3 o = new Vector3(((float)rng.NextDouble() - 0.5f) * r * 0.9f, h * 0.62f + (float)rng.NextDouble() * r * 0.9f, ((float)rng.NextDouble() - 0.5f) * r * 0.9f);
            float s = r * (0.9f + (float)rng.NextDouble() * 0.5f);
            g.Ball(leaves[i % leaves.Length], at + o, new Vector3(s, s * 0.85f, s), 10);
        }
    }

    static void Bunting(Grp g, Material[] flags, Material wire, Vector3 a, Vector3 b, float sag, float spacing = 0.55f)
    {
        float len = Vector3.Distance(a, b);
        int n = Mathf.Max(2, Mathf.RoundToInt(len / spacing));
        Vector3 prev = a;
        for (int i = 1; i <= n; i++)
        {
            float t = i / (float)n;
            Vector3 p = Vector3.Lerp(a, b, t); p.y -= Mathf.Sin(t * Mathf.PI) * sag;
            g.Rod(wire, prev, p, 0.012f, 4);
            if (i < n) g.BoxE(flags[i % flags.Length], p + Vector3.down * 0.16f, new Vector3(0.24f, 0.3f, 0.015f), new Vector3(0, 0, 45f), 0.004f);
            prev = p;
        }
    }

    static void LampPost(Grp g, M m, float x, float z, float h = 3.9f)
    {
        Lamp(g, m.metalDark, m.globe, new Vector3(x, 0, z), h);
        Block(x, z, 0.3f);
    }

    static void Poster(Grp g, Material frame, Material paper, Vector3 c, float w, float h)
    {
        g.Box(frame, c, new Vector3(w + 0.14f, h + 0.14f, 0.06f), 0.02f);
        g.Box(paper, c + new Vector3(0, 0, -0.04f), new Vector3(w, h, 0.03f), 0.005f);
    }

    /// <summary>The cross street at the east end and the lane mouth at the west end (the gate's hint): a wall closing the east end, two pillars and a beam at the west.</summary>
    static void Ends(M m, Grp g, Material beamMat, string beamText, string hex)
    {
        g.Span(m.wall, 23.2f, 26f, 0f, 9f, -9.6f, 14f, 0.05f);
        g.Span(m.trim, 22.9f, 26.2f, 8.6f, 9.1f, -9.6f, 14f, 0.08f);
        foreach (float z in new[] { -4.9f, 2.4f })
        {
            g.Box(m.trim, new Vector3(-23.2f, 2.4f, z), new Vector3(0.9f, 4.8f, 0.9f), 0.08f);
            g.Box(m.trim, new Vector3(-23.2f, 0.18f, z), new Vector3(1.2f, 0.36f, 1.2f), 0.06f);
        }
        g.Box(beamMat, new Vector3(-23.2f, 4.7f, -1.25f), new Vector3(0.9f, 0.7f, 8.0f), 0.1f);
        g.Span(m.wall, -26f, -23.6f, 0f, 9f, -9.6f, -5.4f, 0.05f);
        g.Span(m.wall, -26f, -23.6f, 0f, 9f, 2.8f, 14f, 0.05f);
        g.Span(m.wall, -26f, -23.6f, 5.0f, 9f, -5.4f, 2.8f, 0.05f);
        SignText(s_Hero, beamText, new Vector3(-22.7f, 4.7f, -1.25f), 270f, new Vector2(6.6f, 0.5f), Hex(hex));
    }

    // ---------------------------------------------------------------- facade materials of a palette

    static Material[] Facades(string p, string[][] sets)
    {
        var l = new List<Material>();
        for (int i = 0; i < sets.Length; i++)
        {
            var s = sets[i];
            l.Add(FacadeMat(p + "_f" + (i + 1), s[0], s[1], s[2], s[3], float.Parse(s[4], System.Globalization.CultureInfo.InvariantCulture), 21 + i * 2, 1.5f, s.Length > 5 ? float.Parse(s[5], System.Globalization.CultureInfo.InvariantCulture) : 0f));
        }
        return l.ToArray();
    }

    /// <summary>The towers beyond the shop row (not lightmapped, probe-lit, fog melts them): five to eight of them, far enough that the camera sees only their lit windows.</summary>
    static void Towers(M m, Material[] facades, int seed, float zMin, float zMax, float hMin, float hMax, bool crown = true)
    {
        var walls = G(m, "TowerWalls", 0.1f, false); var trims = G(m, "TowerTrims", 0.1f, false);
        var rng = new System.Random(seed);
        float x = -34f;
        int i = 0;
        while (x < 36f)
        {
            float w = 7f + (float)rng.NextDouble() * 6f, h = hMin + (float)rng.NextDouble() * (hMax - hMin), d = 9f;
            float z = zMin + (float)rng.NextDouble() * (zMax - zMin);
            Tower(walls, trims, new Vector3(x + w / 2f, 0f, z + d / 2f), w, h, d, facades[i % facades.Length], m.trim, m.roof, m.metal, m.tank, m.beacon, rng, crown, 0f, 0.1f);
            x += w + 0.4f + (float)rng.NextDouble() * 1.2f; i++;
        }
        walls.Flush(); trims.Flush();
    }
}
