// Stage 12.5 (STREETB): the four streets. Club "Neon Alley" (evening), theater "Marquee Row" (dusk), arena "Gate Plaza" (night), festival "Market Lane" (golden hour).
using System.Collections.Generic;
using UnityEngine;
using static V12B;

public static partial class Street125B
{
    static Material Col(M m, string key, string hex, float smooth = 0.5f) { return Flat(m.p + "_c_" + key, Hex(hex), smooth); }
    static Material Lit(M m, string key, string hex, float strength) { return Glow(m.p + "_g_" + key, hex, strength, 0.5f); }

    /// <summary>The wardrobe stall's counter and rack at x, z (the second store front); the caller adds its roof and sign.</summary>
    static void Counter(M m, Grp g, float x, float z, Material top, Material front)
    {
        g.Box(front, new Vector3(x, 0.45f, z), new Vector3(2.4f, 0.9f, 0.9f), 0.05f);
        g.Box(top, new Vector3(x, 0.93f, z), new Vector3(2.6f, 0.08f, 1.05f), 0.03f);
        BlockLine(x - 0.9f, z, x + 0.9f, z, 0.55f);
    }

    static void ClothRack(M m, Grp g, Vector3 at, float w, Material[] cloth)
    {
        foreach (float sx in new[] { -1f, 1f }) g.Cyl(m.metal, at + new Vector3(sx * w / 2f, 0.85f, 0f), 0.025f, 1.7f, 8, 0.004f);
        g.Rod(m.metal, at + new Vector3(-w / 2f, 1.65f, 0f), at + new Vector3(w / 2f, 1.65f, 0f), 0.02f, 6);
        int n = Mathf.Max(3, Mathf.RoundToInt(w / 0.28f));
        for (int i = 0; i < n; i++)
        {
            float x = Mathf.Lerp(-w / 2f + 0.18f, w / 2f - 0.18f, i / (float)(n - 1));
            g.Box(cloth[i % cloth.Length], at + new Vector3(x, 1.2f, 0f), new Vector3(0.24f, 0.8f, 0.07f), 0.03f);
        }
    }

    // ====================================================================== CLUB: Neon Alley, evening

    static void BuildClub()
    {
        var c = new Pal
        {
            roadTex = "asphalt", roadMask = "asphalt_wet_mask", roadSmooth = 1f, walkTex = "paving", wallTex = "brick_tan",
            far = "#241d38", road = "#2a2340", walk = "#6a6286", walkS = "#5a5278", kerb = "#8a7fa8", paint = "#d8d0e0", wall = "#5a4478", wall2 = "#5a2e58",
            trim = "#8a7ab0", wood = "#6a4e80", metal = "#9a98b8", metalDark = "#4a4668", brass = "#e8c25a", roof = "#2c2644", tank = "#5a3a58",
        };
        var m = Mk("sbc", c);
        m.facades = Facades("sbc", new[]
        {
            new[] { "#4a3a78", "#8a7ab8", "#20203a", "#ffb36b", "0.34", "0.08" }, new[] { "#3a3062", "#7a6ab0", "#1c1c38", "#ff9ae0", "0.26" },
            new[] { "#5a4a80", "#a090c8", "#24243e", "#a8f0ff", "0.30", "0.06" }, new[] { "#3e3470", "#8070b0", "#1e1e3a", "#ffc07a", "0.36" },
        });
        Ground(m);
        var body = G(m, "Shops"); var up = G(m, "ShopsUpper", 0.3f);
        Wall(m, body, up, -23f, -15f, 11f, m.facades[3]);
        Shop(m, body, up, new ShopDef { word = "NOODLES", cx = -12.25f, w = 5.5f, neon = "#ff6a3a", window = "#ffd29a", awning = "#d8542c", glow = new Color(1f, 0.42f, 0.23f), facade = m.facades[0] });
        var guitarBody = new[] { Col(m, "gt1", "#d84a3a", 0.6f), Col(m, "gt2", "#e8c25a", 0.6f), Col(m, "gt3", "#3a8ed8", 0.6f) };
        Shop(m, body, up, new ShopDef
        {
            word = "GEAR", cx = -6.75f, w = 5.5f, neon = "#38e8ff", window = "#a8f0ff", awning = "#2aa6c0", glow = new Color(0.22f, 0.91f, 1f), facade = m.facades[2], doorSide = -1,
            windowGoods = (g, x0, x1) => { for (int i = 0; i < 3; i++) Guitar(g, guitarBody[i], m.wood, new Vector3(Mathf.Lerp(x0, x1, (i + 0.5f) / 3f), 1.35f, ZFront + 0.25f), 0f, i == 1 ? 8f : -6f); },
        });
        Wall(m, body, up, -4f, 6f, 11f, m.facades[1], m.wall2);
        Shop(m, body, up, new ShopDef { word = "SNACKS", cx = 9.25f, w = 6.5f, neon = "#ff4adf", window = "#ffb0f0", awning = "#c0309e", glow = new Color(1f, 0.29f, 0.87f), facade = m.facades[3] });
        Wall(m, body, up, 12.5f, 23f, 11f, m.facades[0]);
        body.Flush(); up.Flush();

        // the mural wall: colour panels and gig posters
        var mural = G(m, "Mural", 0.3f);
        string[] pcol = { "#ff4adf", "#38e8ff", "#ffd23a", "#7a5aff", "#ff6a3a", "#5aff9a", "#ff4a6a" };
        for (int i = 0; i < 7; i++)
        {
            var pm = Lit(m, "mural" + i, pcol[i], 0.5f);
            mural.Box(pm, new Vector3(-3.3f + i * 1.3f, 2.0f + (i % 3) * 0.35f, ZFront - 0.04f), new Vector3(1.05f, 1.2f + (i % 2) * 0.8f, 0.05f), 0.02f);
        }
        var pap = new[] { Col(m, "pp1", "#ffe08a"), Col(m, "pp2", "#9ae8ff"), Col(m, "pp3", "#ff9ad0"), Col(m, "pp4", "#c8ff9a"), Col(m, "pp5", "#ffffff") };
        for (int i = 0; i < 5; i++) Poster(mural, m.metalDark, pap[i], new Vector3(-2.6f + i * 1.95f, 3.6f, ZFront - 0.12f), 0.8f, 1.1f);
        mural.Flush();

        // the OPEN MIC board at the east end and the street lights
        var boardM = PbrT("sbc_board_mic", "wood", "#150f28", 2f, 0.6f, 0.6f);
        var neonM = Glow("sbc_neon_mic", "#ffd23a", 2.8f, 0.4f);
        var sg = G(m, "Street");
        sg.Box(boardM, new Vector3(17.8f, 4.6f, ZFront - 0.3f), new Vector3(5.2f, 1.5f, 0.2f), 0.06f);
        sg.Box(neonM, new Vector3(17.8f, 5.4f, ZFront - 0.42f), new Vector3(5.1f, 0.06f, 0.04f), 0.01f);
        sg.Box(neonM, new Vector3(17.8f, 3.8f, ZFront - 0.42f), new Vector3(5.1f, 0.06f, 0.04f), 0.01f);
        SignText(s_Hero, "OPEN MIC", new Vector3(17.8f, 4.6f, ZFront - 0.45f), 0f, new Vector2(4.4f, 1.0f), Hex("#ffd23a"));
        float[] lx = { -13f, -9.8f, 5f, 13.5f, 21.5f };
        foreach (float x in lx) { LampPost(sg, m, x, 2.0f); L(new Vector3(x, 3.9f, 2.0f), new Color(1f, 0.8f, 0.6f), 7f, 8f); }
        var pts = new List<Vector3>();
        StringBulbs(sg, m.wire, m.bulb, new Vector3(-13f, 4.3f, 2.0f), new Vector3(-9.8f, 4.3f, 2.0f), 0.35f, 0.7f, 0.07f, pts);
        StringBulbs(sg, m.wire, m.bulb, new Vector3(5f, 4.3f, 2.0f), new Vector3(13.5f, 4.3f, 2.0f), 0.6f, 0.7f, 0.07f, pts);
        StringBulbs(sg, m.wire, m.bulb, new Vector3(13.5f, 4.3f, 2.0f), new Vector3(21.5f, 4.3f, 2.0f), 0.6f, 0.7f, 0.07f, pts);
        for (int i = 0; i < pts.Count; i += 6) L(pts[i], new Color(1f, 0.5f, 0.9f), 2f, 4f);
        Bench(sg, m.wood, m.metalDark, new Vector3(-2.4f, 0f, 4.05f), 0f); Block(-2.4f, 4.05f, 0.55f);
        // parked cars along the south kerb
        var taxi = PbrT("sbc_taxi", "plaster", "#e0a82a", 3f, 0.3f, 1f); var sedan = PbrT("sbc_sedan", "plaster", "#5a62a8", 3f, 0.3f, 1f); var taxiSign = Flat("sbc_taxi_sign", Hex("#fff0b0"), 0.5f, 0f, new Color(2.2f, 1.8f, 0.8f));
        Car(sg, taxi, m.carGlass, m.tyre, m.metal, m.carHead, m.carTail, new Vector3(-4f, 0f, -3.3f), 90f, 4.1f, 1.8f, true, taxiSign); BlockLine(-5.4f, -3.3f, -2.6f, -3.3f, 0.9f);
        Car(sg, sedan, m.carGlass, m.tyre, m.metal, m.carHead, m.carTail, new Vector3(14f, 0f, -3.3f), 270f); BlockLine(12.6f, -3.3f, 15.4f, -3.3f, 0.9f);
        // low brick wall and planters along the far kerb
        sg.Span(m.wall, -34f, 34f, 0f, 1.0f, -9.9f, -9.5f, 0.04f);
        sg.Flush();

        // the second store front: BAND MERCH (opens the wardrobe)
        var st = G(m, "Merch");
        var tshirt = new[] { Col(m, "ts1", "#ff4adf"), Col(m, "ts2", "#38e8ff"), Col(m, "ts3", "#ffd23a"), Col(m, "ts4", "#7a5aff") };
        Counter(m, st, 1.5f, 3.4f, m.wood, Col(m, "mfront", "#3a2a5a"));
        for (int i = 0; i < 4; i++) st.Box(tshirt[i], new Vector3(0.7f + i * 0.5f, 1.0f, 3.3f), new Vector3(0.36f, 0.06f, 0.34f), 0.02f);
        ClothRack(m, st, new Vector3(1.5f, 0f, 4.25f), 2.2f, tshirt);
        Umbrella(st, Fabric("sbc_umb", "#ff4adf", 0.5f), m.metal, new Vector3(1.5f, 0f, 3.5f), 2.5f, 1.75f);
        st.Box(PbrT("sbc_board_merch", "wood", "#150f28", 2f, 0.6f, 0.6f), new Vector3(1.5f, 2.15f, 2.75f), new Vector3(1.7f, 0.5f, 0.08f), 0.03f);
        st.Flush();
        SignText(s_Hero, "MERCH", new Vector3(1.5f, 2.15f, 2.7f), 0f, new Vector2(1.5f, 0.4f), Hex("#38e8ff"));
        StallSpot(1.5f, 3.4f, "BAND MERCH");
        L(new Vector3(1.5f, 2.6f, 2.8f), new Color(1f, 0.5f, 0.9f), 5f, 5f);

        // the busker's corner: a low platform, a mic, an amp, a guitar case
        var bk = G(m, "Busker");
        bk.Box(m.wood, new Vector3(19f, 0.11f, 3.7f), new Vector3(3.0f, 0.22f, 1.6f), 0.04f);
        bk.Cyl(m.metalDark, new Vector3(18.5f, 0.82f, 3.7f), 0.02f, 1.2f, 8, 0.005f); bk.Ball(m.metal, new Vector3(18.5f, 1.45f, 3.7f), new Vector3(0.09f, 0.09f, 0.09f), 8);
        bk.Box(m.metalDark, new Vector3(20.1f, 0.62f, 4.1f), new Vector3(0.7f, 0.8f, 0.4f), 0.05f); bk.Box(Col(m, "grille", "#8a7ab0"), new Vector3(20.1f, 0.62f, 3.88f), new Vector3(0.5f, 0.6f, 0.03f), 0.02f);
        bk.Box(Col(m, "case", "#2a2038"), new Vector3(19.6f, 0.32f, 3.2f), new Vector3(0.8f, 0.18f, 0.32f), 0.04f);
        bk.Box(Lit(m, "buskerstripe", "#ff4adf", 1.4f), new Vector3(19f, 0.235f, 2.88f), new Vector3(3.0f, 0.03f, 0.04f), 0.005f);
        bk.Flush();
        BlockLine(18.0f, 3.7f, 20.0f, 3.7f, 0.8f);
        L(new Vector3(19f, 2.6f, 3.0f), new Color(1f, 0.35f, 0.8f), 5f, 5f);

        Crew(-5.8f, 2.5f, 180f); Crew(17.0f, 2.6f, 180f);
        var ends = G(m, "Ends");
        Ends(m, ends, Glow("sbc_neon_end", "#ff4adf", 1.4f), "NEON ALLEY", "#38e8ff");
        ends.Flush();
        Towers(m, m.facades, 11, 15f, 24f, 16f, 34f);
        L(new Vector3(-23f, 3f, -1.2f), new Color(1f, 0.4f, 0.8f), 8f, 9f);
    }

    // ====================================================================== THEATER: Marquee Row, dusk

    static void BuildTheater()
    {
        var c = new Pal
        {
            roadTex = "asphalt", walkTex = "cobble", walkTile = 2.2f, wallTex = "brick_red",
            far = "#2f2640", road = "#3a3046", walk = "#8a7a8e", walkS = "#7a6a80", kerb = "#a090a8", paint = "#e0d4cc", wall = "#7a3040", wall2 = "#5a2a48",
            trim = "#d8b878", wood = "#6a4a3a", metal = "#c8a860", metalDark = "#2a2438", brass = "#e8b447", roof = "#3a2c44", tank = "#5a3a48",
            window = "#ffe0a0", windowEmit = new Color(1.3f, 0.95f, 0.5f), lamp = "#ffcf90", lampEmit = new Color(3.4f, 2.4f, 1.3f), bulb = "#ffe6a0", bulbEmit = new Color(3.2f, 2.5f, 1.2f),
        };
        var m = Mk("sbt", c);
        m.facades = Facades("sbt", new[]
        {
            new[] { "#7a3a50", "#e0c080", "#241c30", "#ffc878", "0.34", "0.08" }, new[] { "#6a3a5a", "#d8b878", "#201a2c", "#ffb868", "0.30" },
            new[] { "#8a4a48", "#e8c890", "#241c30", "#ffd088", "0.32", "0.06" },
        });
        Ground(m);
        var body = G(m, "Shops"); var up = G(m, "ShopsUpper", 0.3f);
        var velvet = PbrT("sbt_velvet", "linen", "#a01d40", 1f, 0.8f, 0.5f);
        var gold = m.brass;
        Wall(m, body, up, -23f, -15f, 11f, m.facades[1]);
        Shop(m, body, up, new ShopDef { word = "STAGE DOOR", cx = -12.25f, w = 5.5f, neon = "#ffd27a", window = "#ffe0a0", awning = "#a01d40", glow = new Color(1f, 0.8f, 0.45f), facade = m.facades[0] });
        var dress = new[] { Col(m, "dr1", "#d83a6a"), Col(m, "dr2", "#3a8ed8"), Col(m, "dr3", "#e8c25a") };
        var skin = Col(m, "skin", "#e8c8a8", 0.4f);
        Shop(m, body, up, new ShopDef
        {
            word = "COSTUMES", cx = -6.25f, w = 6.5f, neon = "#ff7ab8", window = "#ffd0e8", awning = "#7a2a8e", glow = new Color(1f, 0.48f, 0.72f), facade = m.facades[2], doorSide = 1,
            windowGoods = (g, x0, x1) => { for (int i = 0; i < 3; i++) Mannequin(g, dress[i], skin, m.metal, new Vector3(Mathf.Lerp(x0, x1, (i + 0.5f) / 3f), 0.62f, ZFront + 0.2f)); },
        });
        // the poster wall with gold-framed posters and a ticket kiosk
        Wall(m, body, up, -3f, 6f, 11f, m.facades[0], m.wall2);
        var pw = G(m, "Posters", 0.3f);
        var pap = new[] { Col(m, "pp1", "#f0d8a0"), Col(m, "pp2", "#a8d8f0"), Col(m, "pp3", "#f0a8c0") };
        for (int i = 0; i < 3; i++)
        {
            Poster(pw, gold, pap[i], new Vector3(-1.5f + i * 3.0f, 2.4f, ZFront - 0.12f), 1.5f, 2.2f);
            pw.Box(Col(m, "pstripe" + i, i == 0 ? "#a01d40" : i == 1 ? "#2a5aa0" : "#7a2a8e"), new Vector3(-1.5f + i * 3.0f, 2.0f, ZFront - 0.17f), new Vector3(1.2f, 0.7f, 0.02f), 0.005f);
            pw.Ball(gold, new Vector3(-1.5f + i * 3.0f, 2.9f, ZFront - 0.18f), new Vector3(0.5f, 0.5f, 0.04f), 10);
        }
        pw.Flush();
        Shop(m, body, up, new ShopDef { word = "CAFE", cx = 9.25f, w = 6.5f, neon = "#ffb36b", window = "#ffe6b0", awning = "#2a8e7a", glow = new Color(1f, 0.7f, 0.42f), facade = m.facades[1] });
        // the palace side wall with niches and the title plate
        Wall(m, body, up, 12.5f, 23f, 11f, m.facades[2], m.wall2);
        body.Flush(); up.Flush();
        var nw = G(m, "Niches", 0.3f);
        var nicheLit = Glow("sbt_niche", "#ffd890", 1.6f, 0.5f);
        for (int i = 0; i < 4; i++)
        {
            float x = 14.2f + i * 2.4f;
            nw.Box(gold, new Vector3(x, 2.2f, ZFront - 0.08f), new Vector3(1.3f, 2.9f, 0.1f), 0.04f);
            nw.Box(nicheLit, new Vector3(x, 2.2f, ZFront - 0.15f), new Vector3(1.05f, 2.6f, 0.04f), 0.01f);
            nw.Ball(m.brass, new Vector3(x, 0.9f, ZFront - 0.25f), new Vector3(0.3f, 0.5f, 0.3f), 8);
        }
        nw.Box(PbrT("sbt_plate", "wood", "#2a1420", 2f, 0.4f, 0.5f), new Vector3(18.2f, 5.0f, ZFront - 0.2f), new Vector3(8.2f, 1.3f, 0.2f), 0.06f);
        nw.Flush();
        SignText(s_Hero, "THE PALACE", new Vector3(18.2f, 5.0f, ZFront - 0.35f), 0f, new Vector2(7.2f, 0.9f), Hex("#ffd27a"));

        var sg = G(m, "Street");
        float[] lx = { -13f, -3.2f, 6f, 13f, 21f };
        foreach (float x in lx) { LampPost(sg, m, x, 2.0f); L(new Vector3(x, 3.9f, 2.0f), new Color(1f, 0.78f, 0.5f), 7f, 8f); }
        var pts = new List<Vector3>();
        StringBulbs(sg, m.wire, m.bulb, new Vector3(13f, 4.3f, 2.0f), new Vector3(21f, 4.3f, 2.0f), 0.5f, 0.6f, 0.07f, pts);
        StringBulbs(sg, m.wire, m.bulb, new Vector3(-13f, 4.3f, 2.0f), new Vector3(-3.2f, 4.3f, 2.0f), 0.8f, 0.6f, 0.07f, pts);
        for (int i = 0; i < pts.Count; i += 7) L(pts[i], new Color(1f, 0.8f, 0.5f), 2f, 4f);
        // walk-of-fame stars
        var starPoly = new Vector2[10];
        for (int i = 0; i < 10; i++) { float a = Mathf.PI / 2f + i * Mathf.PI / 5f, r = (i % 2 == 0) ? 0.36f : 0.15f; starPoly[i] = new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r); }
        for (int i = 0; i < 7; i++) { float x = -9f + i * 4.2f; if (Mathf.Abs(x - 1.5f) < 2f) continue; sg.Extrude(gold, Matrix4x4.TRS(new Vector3(x, 0.02f, 3.7f), Quaternion.Euler(90f, 0f, 0f), Vector3.one), starPoly, 0.03f); }
        // ticket kiosk
        sg.Box(m.wall2, new Vector3(-1.2f, 1.1f, 3.6f), new Vector3(1.6f, 2.2f, 1.3f), 0.1f);
        sg.Box(Glow("sbt_kiosk_win", "#ffe0a0", 1.4f, 0.8f), new Vector3(-1.2f, 1.4f, 2.93f), new Vector3(1.0f, 0.7f, 0.05f), 0.01f);
        sg.Box(gold, new Vector3(-1.2f, 2.35f, 3.6f), new Vector3(1.9f, 0.25f, 1.6f), 0.08f);
        sg.Box(m.trim, new Vector3(-1.2f, 0.95f, 2.9f), new Vector3(1.2f, 0.07f, 0.3f), 0.02f);
        BlockLine(-1.7f, 3.6f, -0.7f, 3.6f, 0.75f);
        SignText(s_Hero, "TICKETS", new Vector3(-1.2f, 2.35f, 2.78f), 0f, new Vector2(1.6f, 0.3f), Hex("#3a1420"));
        // bistro tables outside the cafe
        var bt = PbrT("sbt_bistro_top", "wood", "#d8b878", 1f, 0.8f, 0.6f); var bs = PbrT("sbt_bistro_seat", "linen", "#2a8e7a", 1f, 0.8f, 0.5f);
        foreach (float x in new[] { 8.0f, 10.8f }) { Bistro(sg, bt, m.metalDark, bs, new Vector3(x, 0f, 3.1f), 0f); Block(x, 3.1f, 0.85f); }
        // a classic car and a bench
        var car = PbrT("sbt_car", "plaster", "#8a1f3a", 3f, 0.3f, 1f);
        Car(sg, car, m.carGlass, m.tyre, gold, m.carHead, m.carTail, new Vector3(-5.0f, 0f, -3.3f), 90f, 4.4f, 1.85f); BlockLine(-6.5f, -3.3f, -3.5f, -3.3f, 0.9f);
        Car(sg, PbrT("sbt_car2", "plaster", "#2a5a8a", 3f, 0.3f, 1f), m.carGlass, m.tyre, gold, m.carHead, m.carTail, new Vector3(15f, 0f, -3.3f), 270f); BlockLine(13.6f, -3.3f, 16.4f, -3.3f, 0.9f);
        sg.Span(m.wall, -34f, 34f, 0f, 1.0f, -9.9f, -9.5f, 0.04f);
        sg.Flush();

        // the second store front: the costume rack
        var st = G(m, "CostumeRack");
        Counter(m, st, 3.4f, 3.4f, gold, velvet);
        ClothRack(m, st, new Vector3(3.4f, 0f, 4.3f), 2.2f, new[] { Col(m, "k1", "#d83a6a"), Col(m, "k2", "#3a8ed8"), Col(m, "k3", "#e8c25a"), Col(m, "k4", "#7a2a8e") });
        st.Box(Col(m, "mirrorframe", "#e8b447", 0.9f), new Vector3(2.3f, 1.2f, 4.3f), new Vector3(0.1f, 2.2f, 0.7f), 0.03f);
        st.Box(Flat("sbt_mirror", Hex("#bcd8f0"), 0.95f, 0.3f), new Vector3(2.3f, 1.2f, 3.94f), new Vector3(0.05f, 1.9f, 0.5f), 0.01f);
        Umbrella(st, velvet, m.metal, new Vector3(3.4f, 0f, 3.5f), 2.5f, 1.75f);
        st.Flush();
        StallSpot(3.4f, 3.4f, "COSTUME RACK");
        L(new Vector3(3.4f, 2.6f, 2.8f), new Color(1f, 0.8f, 0.5f), 5f, 5f);

        Crew(-12.0f, 2.7f, 180f); Crew(14.6f, 2.4f, 180f);
        var ends = G(m, "Ends");
        Ends(m, ends, velvet, "MARQUEE ROW", "#ffd27a");
        ends.Flush();
        Towers(m, m.facades, 7, 15f, 24f, 15f, 30f);
        var bw = G(m, "Landmark", 0.1f, false); var bt2 = G(m, "LandmarkTrim", 0.1f, false);
        Church(bw, bt2, new Vector3(-8f, 0f, 24f), 0f, m.wall2, m.roof, m.trim, gold, m.glassLit);
        bw.Flush(); bt2.Flush();
    }

    // ====================================================================== ARENA: Gate Plaza, night

    static void BuildArena()
    {
        var c = new Pal
        {
            roadTex = "asphalt", roadSmooth = 1f, walkTex = "paving", wallTex = "plaster2",
            far = "#12142e", road = "#1e2038", walk = "#34385a", walkS = "#2c3050", kerb = "#5a6090", paint = "#c8d0f0", wall = "#2e3260", wall2 = "#3a2a6a",
            trim = "#6a70a8", wood = "#4a4a78", metal = "#9aa0c8", metalDark = "#2a2c4a", brass = "#ffd23a", roof = "#1c1e38", tank = "#3a3a68",
            window = "#bfe8ff", windowEmit = new Color(0.9f, 1.2f, 1.5f), lamp = "#e8f0ff", lampEmit = new Color(3.4f, 3.6f, 4.2f), bulb = "#a8f0ff", bulbEmit = new Color(1.4f, 3.0f, 3.4f),
        };
        var m = Mk("sba", c);
        m.facades = Facades("sba", new[]
        {
            new[] { "#2e3a78", "#7a88c8", "#14183a", "#a8f0ff", "0.30", "0.04" }, new[] { "#3a2e72", "#8a78c0", "#16143a", "#ff9ae0", "0.26" },
            new[] { "#24306a", "#6a78b8", "#121634", "#ffe08a", "0.28" },
        });
        Ground(m);
        var body = G(m, "Shops"); var up = G(m, "ShopsUpper", 0.3f);
        var cyan = Glow("sba_led_cyan", "#38e8ff", 2.6f, 0.5f); var pink = Glow("sba_led_pink", "#ff4adf", 2.6f, 0.5f); var gold = Glow("sba_led_gold", "#ffd23a", 2.4f, 0.5f);
        Wall(m, body, up, -23f, -15f, 12f, m.facades[0]);
        Shop(m, body, up, new ShopDef { word = "TICKETS", cx = -12f, w = 6f, neon = "#38e8ff", window = "#bfe8ff", awning = "#2a6ac0", glow = new Color(0.22f, 0.91f, 1f), facade = m.facades[0], top = 12f });
        var tub = new[] { Col(m, "tub1", "#d8342a"), Col(m, "tub2", "#f0f0f0") };
        Shop(m, body, up, new ShopDef
        {
            word = "POPCORN", cx = -6f, w = 6f, neon = "#ffd23a", window = "#ffe9a8", awning = "#d8342a", glow = new Color(1f, 0.82f, 0.23f), facade = m.facades[2], top = 12f, doorSide = -1,
            windowGoods = (g, x0, x1) => { for (int i = 0; i < 5; i++) { g.Cyl(tub[i % 2], new Vector3(Mathf.Lerp(x0, x1, i / 4f), 1.3f, ZFront + 0.22f), 0.16f, 0.4f, 12, 0.02f); g.Ball(Col(m, "corn", "#fff0b0"), new Vector3(Mathf.Lerp(x0, x1, i / 4f), 1.55f, ZFront + 0.22f), new Vector3(0.3f, 0.2f, 0.3f), 8); } },
        });
        // the LED wall
        Wall(m, body, up, -3f, 8f, 12f, m.facades[1], m.wall2);
        var led = G(m, "LedWall", 0.3f);
        string[] cols = { "#ff4adf", "#38e8ff", "#ffd23a", "#7a5aff", "#ff6a3a", "#5aff9a" };
        led.Box(m.metalDark, new Vector3(2.5f, 3.4f, ZFront - 0.06f), new Vector3(9.6f, 4.6f, 0.12f), 0.04f);
        var rng = new System.Random(5);
        for (int ix = 0; ix < 16; ix++)
            for (int iy = 0; iy < 6; iy++)
            {
                int k = (ix * 3 + iy * 5 + rng.Next(3)) % cols.Length;
                led.Box(Lit(m, "led" + k, cols[k], 1.6f), new Vector3(-1.9f + ix * 0.56f, 1.55f + iy * 0.68f, ZFront - 0.15f), new Vector3(0.5f, 0.6f, 0.05f), 0.01f);
            }
        led.Flush();
        Shop(m, body, up, new ShopDef { word = "GATE 7", cx = 11f, w = 6f, neon = "#ff4adf", window = "#ffb0f0", awning = "#7a2ac0", glow = new Color(1f, 0.29f, 0.87f), facade = m.facades[1], top = 12f, doorSide = 0,
            windowGoods = (g, x0, x1) => { for (int i = 0; i < 3; i++) g.Box(pink, new Vector3(Mathf.Lerp(x0, x1, i / 2f), 1.4f, ZFront + 0.22f), new Vector3(0.9f, 1.4f, 0.1f), 0.02f); } });
        Wall(m, body, up, 14f, 23f, 12f, m.facades[0]);
        body.Flush(); up.Flush();
        // banners on the east wall
        var bn = G(m, "Banners", 0.3f);
        string[] bc = { "#d8342a", "#2a6ac0", "#ffd23a", "#5ad88a" };
        for (int i = 0; i < 4; i++)
        {
            float x = 15.4f + i * 2.1f;
            bn.Box(Fabric("sba_ban" + i, bc[i], 0.5f), new Vector3(x, 3.6f, ZFront - 0.1f), new Vector3(1.1f, 3.4f, 0.04f), 0.01f);
            bn.Box(Col(m, "banstripe" + i, "#ffffff"), new Vector3(x, 3.4f, ZFront - 0.14f), new Vector3(0.7f, 0.5f, 0.02f), 0.005f);
            bn.Rod(m.metal, new Vector3(x - 0.6f, 5.35f, ZFront - 0.1f), new Vector3(x + 0.6f, 5.35f, ZFront - 0.1f), 0.03f, 6);
        }
        bn.Flush();
        // LED lines along the kerbs and queue posts
        var sg = G(m, "Street");
        foreach (float z in new[] { ZWalkN - 0.35f, ZWalkS + 0.35f }) sg.Span(cyan, -34f, 34f, -0.03f, 0.0f, z - 0.04f, z + 0.04f, 0f);
        for (int i = 0; i < 9; i++) sg.Box(pink, new Vector3(-20f + i * 5f, -0.02f, -1.2f), new Vector3(1.4f, 0.02f, 0.18f), 0f);
        for (int i = 0; i < 5; i++) { float x = -14.5f + i * 1.6f; sg.Cyl(m.metal, new Vector3(x, 0.45f, 3.5f), 0.04f, 0.9f, 8, 0.01f); sg.Ball(gold, new Vector3(x, 0.92f, 3.5f), new Vector3(0.12f, 0.12f, 0.12f), 8); if (i > 0) sg.Rod(Col(m, "rope", "#d8342a"), new Vector3(x - 1.6f, 0.82f, 3.5f), new Vector3(x, 0.82f, 3.5f), 0.02f, 6); }
        BlockLine(-14.5f, 3.5f, -8.1f, 3.5f, 0.2f);
        // floodlight poles
        foreach (float x in new[] { -13.5f, 5f, 21f })
        {
            Lamp(sg, m.metalDark, m.globe, new Vector3(x, 0, 2.0f), 7.2f); Block(x, 2.0f, 0.3f);
            sg.Box(m.metalDark, new Vector3(x, 7.7f, 2.0f), new Vector3(2.6f, 0.15f, 0.3f), 0.04f);
            for (int i = 0; i < 4; i++) sg.Box(m.globe, new Vector3(x - 0.95f + i * 0.63f, 7.55f, 1.8f), new Vector3(0.4f, 0.24f, 0.22f), 0.04f);
            L(new Vector3(x, 6f, 2.0f), new Color(0.75f, 0.85f, 1f), 9f, 11f);
        }
        // barrier line, low and broken every few metres
        for (int i = 0; i < 7; i++) { float x0 = -21f + i * 6.2f; sg.Box(Lit(m, "bar" + (i % 3), cols[i % cols.Length], 1.2f), new Vector3(x0 + 2.2f, 0.55f, -5.15f), new Vector3(4.4f, 0.8f, 0.14f), 0.03f); }
        sg.Flush();

        // the second store front: TEAM STORE (opens the wardrobe)
        var st = G(m, "TeamStore");
        var jer = new[] { Col(m, "j1", "#d8342a"), Col(m, "j2", "#2a6ac0"), Col(m, "j3", "#ffd23a"), Col(m, "j4", "#5ad88a") };
        Counter(m, st, 1.8f, 3.4f, m.metal, Col(m, "sfront", "#24306a"));
        ClothRack(m, st, new Vector3(1.8f, 0f, 4.3f), 2.2f, jer);
        st.Box(Col(m, "foam", "#ff4adf", 0.4f), new Vector3(0.9f, 1.25f, 3.3f), new Vector3(0.12f, 0.5f, 0.12f), 0.05f);
        st.Box(Col(m, "foam", "#ff4adf", 0.4f), new Vector3(0.9f, 1.55f, 3.3f), new Vector3(0.1f, 0.3f, 0.1f), 0.04f);
        st.Box(PbrT("sba_board_store", "wood", "#14183a", 2f, 0.6f, 0.6f), new Vector3(1.8f, 2.55f, 2.8f), new Vector3(2.4f, 0.6f, 0.08f), 0.03f);
        st.Box(cyan, new Vector3(1.8f, 2.9f, 2.76f), new Vector3(2.3f, 0.05f, 0.03f), 0.01f);
        foreach (float sx in new[] { -1.15f, 1.15f }) st.Cyl(m.metalDark, new Vector3(1.8f + sx, 1.3f, 2.85f), 0.04f, 2.6f, 8, 0.01f);
        st.Flush();
        SignText(s_Hero, "TEAM STORE", new Vector3(1.8f, 2.55f, 2.74f), 0f, new Vector2(2.1f, 0.42f), Hex("#38e8ff"));
        StallSpot(1.8f, 3.4f, "TEAM STORE");
        L(new Vector3(1.8f, 2.7f, 2.9f), new Color(0.5f, 0.9f, 1f), 5f, 5f);

        Crew(-6.6f, 2.4f, 180f); Crew(12.2f, 2.4f, 180f);
        var ends = G(m, "Ends");
        Ends(m, ends, pink, "GATE PLAZA", "#ffd23a");
        ends.Flush();
        L(new Vector3(2.5f, 3.4f, 3.6f), new Color(1f, 0.6f, 0.95f), 14f, 12f);
        L(new Vector3(-20.5f, 3.4f, -1.2f), new Color(0.4f, 0.9f, 1f), 8f, 9f);
        // the arena itself: floodlight towers and a lit ribbon on a tall wall behind the row
        var tw = G(m, "ArenaWall", 0.1f, false);
        tw.Box(m.wall, new Vector3(0f, 12f, 21f), new Vector3(70f, 24f, 8f), 0.2f);
        tw.Box(gold, new Vector3(0f, 15f, 16.9f), new Vector3(66f, 0.4f, 0.2f), 0.03f);
        tw.Box(cyan, new Vector3(0f, 17f, 16.9f), new Vector3(66f, 0.25f, 0.2f), 0.03f);
        for (int i = 0; i < 40; i++) tw.Box(m.glassLit, new Vector3(-32f + i * 1.65f, 20f, 16.88f), new Vector3(0.9f, 2.2f, 0.1f), 0.02f);
        foreach (float x in new[] { -26f, 26f }) { tw.Box(m.metalDark, new Vector3(x, 14f, 17f), new Vector3(0.9f, 28f, 0.9f), 0.05f); for (int i = 0; i < 6; i++) tw.Box(m.globe, new Vector3(x - 1.2f + (i % 3) * 1.2f, 28.6f + (i / 3) * 0.6f, 16.6f), new Vector3(0.9f, 0.5f, 0.3f), 0.05f); }
        tw.Flush();
        Towers(m, m.facades, 19, 25f, 32f, 20f, 36f);
    }

    // ====================================================================== FESTIVAL: Market Lane, golden hour

    static void GableRoof(Grp g, Material roof, float x0, float x1, float eaveY, float zFront, float depth, float rise)
    {
        float half = depth / 2f, slope = Mathf.Atan2(rise, half) * Mathf.Rad2Deg, len = Mathf.Sqrt(half * half + rise * rise) + 0.5f;
        float cx = (x0 + x1) / 2f, w = x1 - x0 + 0.6f;
        g.BoxE(roof, new Vector3(cx, eaveY + rise / 2f, zFront + half / 2f - 0.15f), new Vector3(w, 0.14f, len), new Vector3(-slope, 0, 0), 0.04f);
        g.BoxE(roof, new Vector3(cx, eaveY + rise / 2f, zFront + half + half / 2f + 0.15f), new Vector3(w, 0.14f, len), new Vector3(slope, 0, 0), 0.04f);
        g.Box(roof, new Vector3(cx, eaveY + rise + 0.05f, zFront + half), new Vector3(w, 0.16f, 0.3f), 0.05f);
    }

    static void BuildFestival()
    {
        var c = new Pal
        {
            farTex = "grass", roadTex = "asphalt", roadTile = 2.6f, roadSmooth = 0.5f, walkTex = "paving", walkTile = 2f, walkSmooth = 0.5f, wallTex = "siding",
            far = "#6a9a3a", road = "#8a847a", walk = "#b4aa98", walkS = "#a49a88", kerb = "#c8c0b0", paint = "#f0e8d0", wall = "#d8b88a", wall2 = "#c88a6a",
            trim = "#f4e8cc", wood = "#8a6238", metal = "#8a8a98", metalDark = "#4a4048", brass = "#e0b050", roof = "#8a4a3a", tank = "#7a5a48",
            window = "#fff0c0", windowEmit = new Color(0.5f, 0.42f, 0.25f), lamp = "#ffe6a8", lampEmit = new Color(2.6f, 2.0f, 1.0f), bulb = "#ffe6a0", bulbEmit = new Color(2.4f, 1.9f, 0.9f),
        };
        var m = Mk("sbf", c);
        m.facades = Facades("sbf", new[]
        {
            new[] { "#d8b88a", "#f4e8cc", "#6a7a8a", "#ffe6a0", "0.14" }, new[] { "#c88a6a", "#f4e8cc", "#6a7a8a", "#ffe6a0", "0.12" }, new[] { "#a8b88a", "#f4e8cc", "#6a7a8a", "#ffe6a0", "0.12" },
        });
        Ground(m, false);
        var body = G(m, "Shops"); var up = G(m, "ShopsUpper", 0.3f);
        var red = Fabric("sbf_red", "#d8452f", 0.5f); var cream = Fabric("sbf_cream", "#f4e8cc", 0.5f); var teal = Fabric("sbf_teal", "#2a9a8a", 0.5f); var yellow = Fabric("sbf_yel", "#f0c040", 0.5f);
        var shingle = PbrT("sbf_shingle", "shingle", "#9a4a3a", 2f, 1f, 0.4f);
        Wall(m, body, up, -23f, -15f, 7.4f, m.facades[0]);
        Shop(m, body, up, new ShopDef { word = "BAKERY", cx = -12f, w = 6f, neon = "#ffb040", window = "#fff0c0", awning = "#d8452f", glow = new Color(1f, 0.69f, 0.25f), facade = m.facades[1], top = 7.4f });
        Wall(m, body, up, -9f, -2f, 3.6f, m.facades[2]);          // behind the dress-up tent: a plain back wall
        Wall(m, body, up, -2f, 6f, 7.4f, m.facades[0]);
        Shop(m, body, up, new ShopDef { word = "PIE", cx = 9.25f, w = 6.5f, neon = "#ff9a3a", window = "#fff0c0", awning = "#2a9a8a", glow = new Color(1f, 0.6f, 0.23f), facade = m.facades[2], top = 7.4f });
        Wall(m, body, up, 12.5f, 23f, 7.4f, m.facades[1]);
        body.Flush(); up.Flush();
        var roofs = G(m, "Roofs", 0.3f);
        GableRoof(roofs, shingle, -23f, -15f, 7.7f, ZFront, 6f, 2.2f);
        GableRoof(roofs, shingle, -15f, -9f, 7.7f, ZFront, 6f, 2.2f);
        GableRoof(roofs, shingle, -2f, 6f, 7.7f, ZFront, 6f, 2.2f);
        GableRoof(roofs, shingle, 6f, 12.5f, 7.7f, ZFront, 6f, 2.2f);
        GableRoof(roofs, shingle, 12.5f, 23f, 7.7f, ZFront, 6f, 2.2f);
        roofs.Flush();

        // the dress-up tent (the second store front): posts, a striped roof, racks and a sign
        var tent = G(m, "DressUpTent", 0.3f);
        for (int ix = 0; ix < 2; ix++) for (int iz = 0; iz < 2; iz++) tent.Cyl(m.wood, new Vector3(-8.7f + ix * 6.4f, 1.6f, 2.4f + iz * 2.6f), 0.07f, 3.2f, 8, 0.01f);
        for (int i = 0; i < 13; i++)
        {
            float x = -9.0f + (i + 0.5f) * 0.5f; Material mat = i % 2 == 0 ? red : cream;
            tent.BoxE(mat, new Vector3(x, 3.55f, 3.0f), new Vector3(0.5f, 0.06f, 1.7f), new Vector3(24f, 0, 0), 0.01f);
            tent.BoxE(mat, new Vector3(x, 3.55f, 4.6f), new Vector3(0.5f, 0.06f, 1.7f), new Vector3(-24f, 0, 0), 0.01f);
            tent.Box(mat, new Vector3(x, 3.0f, 2.3f), new Vector3(0.5f, 0.3f, 0.04f), 0.005f);   // the valance
        }
        tent.Box(m.wood, new Vector3(-5.5f, 3.95f, 3.8f), new Vector3(6.6f, 0.1f, 0.14f), 0.03f);
        ClothRack(m, tent, new Vector3(-7.4f, 0f, 4.4f), 1.8f, new[] { Col(m, "d1", "#d83a6a"), Col(m, "d2", "#3a8ed8"), Col(m, "d3", "#f0c040") });
        ClothRack(m, tent, new Vector3(-3.6f, 0f, 4.4f), 1.8f, new[] { Col(m, "d4", "#5ad88a"), Col(m, "d5", "#a05ad8"), Col(m, "d6", "#ff8a3a") });
        Counter(m, tent, -5.5f, 3.3f, m.wood, Col(m, "tfront", "#7a4a2a"));
        tent.Box(Col(m, "hat1", "#d83a6a"), new Vector3(-6.0f, 1.07f, 3.3f), new Vector3(0.3f, 0.2f, 0.3f), 0.08f);
        tent.Box(Col(m, "hat2", "#3a8ed8"), new Vector3(-5.2f, 1.07f, 3.3f), new Vector3(0.3f, 0.2f, 0.3f), 0.08f);
        tent.Box(PbrT("sbf_board_tent", "wood", "#4a2a18", 2f, 0.6f, 0.6f), new Vector3(-5.5f, 3.2f, 2.28f), new Vector3(3.0f, 0.55f, 0.08f), 0.03f);
        tent.Flush();
        SignText(s_Hero, "DRESS-UP", new Vector3(-5.5f, 3.2f, 2.22f), 0f, new Vector2(2.6f, 0.4f), Hex("#fff0c0"));
        StallSpot(-5.5f, 3.3f, "DRESS-UP TENT");
        L(new Vector3(-5.5f, 3.0f, 3.2f), new Color(1f, 0.8f, 0.5f), 5f, 6f);

        // three market stalls in front of the cottage row, a hedge and flower beds
        var mk = G(m, "Stalls", 0.3f);
        var goods = new[] { new[] { "#f0b020", "#e8a010" }, new[] { "#ff6a8a", "#ffc23a" }, new[] { "#d83a2a", "#7ac04a" } };
        for (int s = 0; s < 3; s++)
        {
            float x = 0.0f + s * 2.4f;
            Counter(m, mk, x, 3.6f, m.wood, Col(m, "sf" + s, s == 1 ? "#6a8a4a" : "#8a5a3a"));
            for (int i = 0; i < 5; i++) mk.Ball(Col(m, "goods" + s + i % 2, goods[s][i % 2]), new Vector3(x - 0.8f + i * 0.4f, 1.12f, 3.6f), new Vector3(0.22f, 0.22f, 0.22f), 8);
            Umbrella(mk, s % 2 == 0 ? red : yellow, m.wood, new Vector3(x, 0f, 3.8f), 2.3f, 1.4f);
        }
        mk.Flush();
        var sg = G(m, "Street");
        sg.Span(PbrT("sbf_hedge", "leaves", "#3a7a2a", 1.5f, 0.8f, 0.2f), -23f, -15f, 0f, 1.1f, 4.45f, 4.95f, 0.15f);
        sg.Span(PbrT("sbf_hedge", "leaves", "#3a7a2a", 1.5f, 0.8f, 0.2f), 12.5f, 23f, 0f, 1.1f, 4.45f, 4.95f, 0.15f);
        // festoon poles with bunting, and trees
        var flags = new[] { red, cream, teal, yellow };
        float[] px = { -13.5f, -1.2f, 6.2f, 14f, 21f };
        foreach (float x in px) { sg.Cyl(m.wood, new Vector3(x, 2.4f, 2.0f), 0.08f, 4.8f, 8, 0.01f); sg.Ball(m.globe, new Vector3(x, 4.95f, 2.0f), new Vector3(0.3f, 0.34f, 0.3f), 10); Block(x, 2.0f, 0.3f); L(new Vector3(x, 4.4f, 2.0f), new Color(1f, 0.8f, 0.5f), 4f, 7f); }
        for (int i = 0; i < px.Length - 1; i++) Bunting(sg, flags, m.wire, new Vector3(px[i], 4.8f, 2.0f), new Vector3(px[i + 1], 4.8f, 2.0f), 0.55f);
        Bunting(sg, flags, m.wire, new Vector3(-1.2f, 4.8f, 2.0f), new Vector3(-1.2f, 4.2f, 4.9f), 0.2f);
        Bunting(sg, flags, m.wire, new Vector3(14f, 4.8f, 2.0f), new Vector3(14f, 4.2f, 4.9f), 0.2f);
        var leaves = new[] { PbrT("sbf_leaf1", "leaves", "#4a9a30", 1.5f, 0.8f, 0.2f), PbrT("sbf_leaf2", "leaves", "#5aa83a", 1.5f, 0.8f, 0.2f), PbrT("sbf_leaf3", "leaves", "#3a8a2a", 1.5f, 0.8f, 0.2f) };
        foreach (var t in new[] { new Vector3(-18.6f, 0f, 3.9f), new Vector3(15.4f, 0f, 3.9f), new Vector3(21.6f, 0f, 3.2f) }) { Tree(sg, m.wood, leaves, t, 5.4f, 2.4f, (int)(t.x * 7)); Block(t.x, t.z, 0.4f); }
        // hay bales and a picnic blanket
        var hay = Col(m, "hay", "#d8b45a", 0.2f);
        foreach (var h in new[] { new Vector3(16.6f, 0f, 3.2f), new Vector3(17.9f, 0f, 3.5f) }) { sg.Cyl(hay, h + new Vector3(0, 0.4f, 0), 0.45f, 0.8f, 14, 0.06f, new Vector3(90, 20, 0)); Block(h.x, h.z, 0.55f); }
        sg.Box(Fabric("sbf_blanket", "#d8452f", 0.5f), new Vector3(17.2f, 0.025f, 1.2f), new Vector3(2.2f, 0.03f, 1.6f), 0.01f);
        sg.Box(Fabric("sbf_blanket2", "#f4e8cc", 0.5f), new Vector3(17.2f, 0.045f, 1.2f), new Vector3(1.2f, 0.02f, 0.9f), 0.01f);
        var sgBench = G(m, "Benches"); Bench(sgBench, m.wood, m.metalDark, new Vector3(-9.8f, 0f, 3.95f), 0f); Block(-9.8f, 3.95f, 0.55f);
        sgBench.Flush();
        sg.Flush();
        // flower beds and a low fence on the far side
        var fl = G(m, "Beds", 0.3f);
        var bloom = new[] { Col(m, "fl1", "#ff6a8a"), Col(m, "fl2", "#ffd23a"), Col(m, "fl3", "#ffffff"), Col(m, "fl4", "#a05ad8") };
        for (int s = 0; s < 6; s++)
        {
            float x = -18f + s * 8.2f;
            fl.Box(m.soil, new Vector3(x, 0.15f, -9.0f), new Vector3(3.0f, 0.3f, 1.0f), 0.08f);
            for (int i = 0; i < 6; i++) fl.Ball(bloom[(i + s) % 4], new Vector3(x - 1.2f + i * 0.48f, 0.42f, -9.0f), new Vector3(0.3f, 0.26f, 0.3f), 8);
        }
        fl.Span(m.wood, -34f, 34f, 0.3f, 0.4f, -9.8f, -9.7f, 0.01f);
        fl.Flush();

        var ends = G(m, "Ends");
        Ends(m, ends, Fabric("sbf_endbeam", "#d8452f", 0.5f), "MARKET LANE", "#fff0c0");
        ends.Flush();
        Crew(-0.4f, 2.4f, 180f); Crew(9.0f, 2.2f, 180f);

        // the far side: hills, trees, the ferris wheel
        var far = G(m, "FarSide", 0.1f, false);
        var hill = PbrT("sbf_hill", "grass", "#6aa03a", 6f, 0.6f, 0.15f);
        far.Ball(hill, new Vector3(-24f, 0f, 34f), new Vector3(46f, 20f, 26f), 18);
        far.Ball(PbrT("sbf_hill2", "grass", "#78a84a", 6f, 0.6f, 0.15f), new Vector3(26f, -2f, 38f), new Vector3(54f, 24f, 28f), 18);
        far.Ball(PbrT("sbf_hill3", "grass", "#5a9a3a", 6f, 0.6f, 0.15f), new Vector3(2f, -4f, 52f), new Vector3(90f, 30f, 30f), 18);
        var rng = new System.Random(3);
        for (int i = 0; i < 22; i++) Tree(far, m.wood, leaves, new Vector3(-34f + i * 3.3f + (float)rng.NextDouble() * 2f, 0f, 16.5f + (float)rng.NextDouble() * 6f), 6f + (float)rng.NextDouble() * 3f, 3.4f, 30 + i);
        Vector3 axle = new Vector3(14f, 10.5f, 27f);
        const int N = 24; float R = 9f;
        for (int i = 0; i < N; i++)
        {
            float a0 = i * Mathf.PI * 2f / N, a1 = (i + 1) * Mathf.PI * 2f / N;
            far.Rod(m.metal, axle + new Vector3(Mathf.Cos(a0) * R, Mathf.Sin(a0) * R, 0), axle + new Vector3(Mathf.Cos(a1) * R, Mathf.Sin(a1) * R, 0), 0.1f, 6);
            if (i % 2 == 0) far.Rod(m.metal, axle, axle + new Vector3(Mathf.Cos(a0) * R, Mathf.Sin(a0) * R, 0), 0.05f, 5);
            if (i % 2 == 0) far.Box(i % 4 == 0 ? red : teal, axle + new Vector3(Mathf.Cos(a0) * R, Mathf.Sin(a0) * R - 0.7f, 0), new Vector3(1.2f, 1.0f, 1.0f), 0.2f);
        }
        far.Rod(m.metalDark, new Vector3(14f - 4f, 0f, 27f), axle, 0.2f, 6); far.Rod(m.metalDark, new Vector3(14f + 4f, 0f, 27f), axle, 0.2f, 6);
        far.Flush();
    }
}
