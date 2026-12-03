// Phase 12.3 (V12B): Place_Club12.unity, "the fuzz, downtown, evening" in the new look. A COPY of the live Place_Club.unity (contract, crew spots, stage, exit, blockers, queue and the Star
// stay as they are). The street and the club floor are rebuilt (wet PBR asphalt, paving, kerbs, drains, a checker floor), the three shopfronts and every tower of the skyline are real
// buildings with lit windows, the neon signs are lettering on boards (TextMeshPro, Lilita One) with their glow halos, cars and street lamps are rounded models; the rest of the old scene
// (club walls, stage, queue, props) is converted (V12B.Conv). Night light: the moonrise HDRI, a cool Mixed moon, every neon, lamp and string light baked, probes, one reflection probe.
//
//   Unity.exe -batchmode -projectPath world_tour_unity -buildTarget WebGL -executeMethod PlaceClub12Builder.CreateAll [-thenPreview -previewOut <dir>]
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using WorldTour.World;
using static V12B;

public static class PlaceClub12Builder
{
    public const string Source = "Assets/World/Scenes/Place_Club.unity";
    public const string ScenePath = "Assets/World/Scenes/Place_Club12.unity";
    const string Place = "club";

    public static void CreateAll() { Run("PlaceClub12Builder.CreateAll", () => { Build(true); if (Flag("-thenPreview")) Shots12(); }); }
    public static void CreateNoBake() { Run("PlaceClub12Builder.CreateNoBake", () => { Build(false); if (Flag("-thenPreview")) Shots12(); }); }
    public static void Preview() { Run("PlaceClub12Builder.Preview", Shots12); }

    static Transform RootOf(string name)
    {
        foreach (var g in SceneManager.GetActiveScene().GetRootGameObjects()) if (g.name == name) return g.transform;
        throw new Exception("no root " + name);
    }

    static void Kill(Transform parent, Func<Transform, bool> pred)
    {
        if (parent == null) return;
        var doomed = new List<GameObject>();
        foreach (Transform c in parent) if (pred(c)) doomed.Add(c.gameObject);
        foreach (var g in doomed) UnityEngine.Object.DestroyImmediate(g);
    }

    static readonly List<(Vector3 p, Color c, float i, float r)> s_Lights = new List<(Vector3, Color, float, float)>();
    static void L(Vector3 p, Color c, float intensity, float range) { s_Lights.Add((p, c, intensity, range)); }

    static void Build(bool bake)
    {
        ResetMaterials(); s_Lights.Clear();
        if (File.Exists(ScenePath)) AssetDatabase.DeleteAsset(ScenePath);
        if (AssetDatabase.IsValidFolder("Assets/World/Scenes/Place_Club12")) AssetDatabase.DeleteAsset("Assets/World/Scenes/Place_Club12");
        if (!AssetDatabase.CopyAsset(Source, ScenePath)) throw new Exception("could not copy " + Source);
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        Transform world = RootOf("World");
        var hero = new GameObject("Club12").transform;

        // ---- what the old look had that is rebuilt here ----
        Kill(world.Find("Ground"), c => c.name != "Glow");                    // the neon reflections on the road (additive decals) stay
        Kill(world.Find("Shops"), c => true);
        Kill(world.Find("Skyline"), c => true);
        var club = world.Find("Club");
        Kill(club, c => c.name == "SignPlate" || c.name.StartsWith("Text_") || c.name == "FrontKerb");
        var street = world.Find("Props") != null ? world.Find("Props").Find("Street") : null;
        Kill(street, c => c.name == "LampGlow");
        var live = street != null ? street.Find("LiveSign") : null;
        Kill(live, c => c.name.StartsWith("Text_"));
        var takenAway = TakeAway(world, "Streetlight", "Taxi", "Sedan", "Bench");
        foreach (var t in world.GetComponentsInChildren<Transform>(true).Where(x => x.name == "StringWire" || x.name == "StringBulbs").ToList()) UnityEngine.Object.DestroyImmediate(t.gameObject);
        var bushes = TakeAway(world, "Bush");
        V12Pol.KayProps(world, hero, Place);   // 12.3 polish (POLB): the KayKit dumpster, bin, hydrant and crates in the new look

        // ---- materials ----
        var m = new Mats();

        // ---- the ground, the shops, the club floor, the street furniture, the skyline ----
        MakeGround(hero, m);
        MakeShops(hero, m);
        MakeClubDetail(hero, m);
        MakeStreet(hero, m, takenAway, bushes);
        MakeSkyline(hero, m);
        MakeWestEnd(hero, m);

        // ---- the rest: converted ----
        var conv = new Conv(Place, hero);
        conv.Options("Club", true, 0.5f);
        conv.Options("Stage", true, 0.5f);
        conv.Options("Queue", true, 0.4f);
        conv.Options("Props", true, 0.4f);
        conv.Run(world);
        int smooth = SmoothKayKit(world);
        Debug.Log("WT_V12B club converted merged=" + conv.Merged + " inplace=" + conv.InPlace + " swapped=" + conv.Swapped + " left=" + conv.Left + " smoothed=" + smooth + " verts=" + Verts);
        Blobs(BlobMaterial());

        // ---- night light ----
        var cube = HdriCube(Slice12Kit.HdriDir + "/sky_night.hdr");
        var sky = Sky("v12_sky_club", cube, float.Parse(Arg("-skyExp") ?? "0.85", System.Globalization.CultureInfo.InvariantCulture), 40f, new Color(0.78f, 0.72f, 1f));
        var post = Profile("Club12", 0.3f, 14f, 20f, -6f, 10f, new Vector4(0.8f, 0.78f, 1.25f, 0f), new Vector4(1.1f, 0.95f, 1.1f, 0f), 0.8f, 0.9f, 0.3f, new Color(1f, 0.95f, 1f));
        var rig = MakeLighting(new Color(0.6f, 0.62f, 1f), 1.5f, new Vector3(44f, 40f, 0f), 0.75f, sky, new Color(0.16f, 0.1f, 0.28f), 40f, 240f, post,
            new Bounds(new Vector3(0, 0, 0.5f), new Vector3(28f, 4f, 29f)), new Vector3(0, 3f, 1f), new Vector3(36f, 14f, 36f));
        var lg = new GameObject("BakedLamps12").transform; lg.SetParent(rig.lights, false);
        foreach (var l in s_Lights) Point(lg, l.p, l.c, l.i, l.r);
        // 12.3 polish (POLB): the new tour sign at the exit, and the town's fade rule (only Fade12_ objects fade, with twins; the skyline no longer vanishes)
        V12Pol.TourSign(Place);
        V12Pol.FadeModel(scene, Place, Sets);

        SaveScene(scene, ScenePath);
        if (bake) Bake(rig, Place, scene, ScenePath);
        SaveScene(scene, ScenePath);
        FinishMeshes();   // after the bake and the save: changing a mesh asset before the save would drop the baked lightmap indices of the scene (the town's order too)
        Debug.Log("WT_V12B club build verts=" + Verts + " materials=" + Sets.Count + " lamps=" + s_Lights.Count + " baked=" + bake);
    }

    sealed class Mats
    {
        public Material asphaltFar = PbrT("cb_asphalt_far", "asphalt", "#241d38", 3f, 1f, 0.6f);
        public Material asphalt = PbrT("cb_asphalt_wet", "asphalt", "#2a2340", 3f, 1f, 1f, "asphalt_wet_mask");
        public Material paving = PbrT("cb_paving", "paving", "#6a6286", 2.4f, 0.9f, 0.75f);
        public Material kerb = PbrT("cb_kerb", "ashlar", "#8a7fa8", 1.2f, 1.2f, 0.6f);
        public Material paint = PbrT("cb_paint", "plaster", "#d8d0e0", 2f, 0.4f, 0.6f);
        public Material metalDark = PbrT("cb_metal_dark", "metal", "#4a4668", 1f, 0.5f, 0.8f);
        public Material roofMetal = PbrT("cb_roof_metal", "metal", "#6a6488", 1f, 0.5f, 0.6f);
        public Material metalLight = PbrT("cb_metal_light", "metal", "#9a98b8", 1f, 0.5f, 0.85f);
        public Material brass = PbrT("cb_brass", "metal", "#e8c25a", 0.6f, 0.4f, 1f);
        public Material brick = PbrT("cb_brick_shop", "brick_tan", "#5a4478", 2f, 1f, 0.6f);
        public Material brickPlum = PbrT("cb_brick_plum", "brick_red", "#5a2e58", 2f, 1f, 0.6f);
        public Material plaster = PbrT("cb_plaster", "plaster2", "#4a4068", 3f, 0.8f, 0.5f);
        public Material trim = PbrT("cb_trim", "plaster", "#8a7ab0", 2f, 0.6f, 0.5f);
        public Material wood = PbrT("cb_wood", "wood", "#6a4e80", 2f, 1f, 0.7f);
        public Material floorDark = PbrT("cb_floor_dark", "ashlar", "#16122a", 1.6f, 0.3f, 1f);
        public Material floorLight = PbrT("cb_floor_light", "ashlar", "#2e2650", 1.6f, 0.3f, 1f);
        public Material carpet = Fabric("cb_carpet", "#a81f3a", 0.5f);
        public Material roofTar = PbrT("cb_roof", "ashlar", "#2c2644", 3f, 0.6f, 0.3f);
        public Material tank = PbrT("cb_tank", "plaster2", "#5a3a58", 2f, 0.6f, 0.4f);
        public Material glassLit = Flat("cb_glass_lit", Hex("#fff0d0"), 0.9f, 0f, new Color(1.2f, 0.9f, 0.55f));
        public Material beacon = Flat("cb_beacon", Hex("#ff4a6a"), 0.3f, 0f, new Color(4f, 0.35f, 0.5f));
        public Material tyre = Flat("cb_tyre", Hex("#17151f"), 0.3f);
        public Material carGlass = Flat("cb_car_glass", Hex("#5a6aa0"), 0.9f);
        public Material carHead = Flat("cb_car_head", Hex("#fff6dc"), 0.6f, 0f, new Color(2.4f, 2.1f, 1.4f));
        public Material carTail = Flat("cb_car_tail", Hex("#ff3040"), 0.5f, 0f, new Color(2.2f, 0.25f, 0.3f));
        public Material taxiBody = PbrT("cb_taxi", "plaster", "#e0a82a", 3f, 0.3f, 1f);
        public Material sedanBody = PbrT("cb_sedan", "plaster", "#5a62a8", 3f, 0.3f, 1f);
        public Material taxiSign = Flat("cb_taxi_sign", Hex("#fff0b0"), 0.5f, 0f, new Color(2.2f, 1.8f, 0.8f));
        public Material lampGlobe = Flat("cb_globe", Hex("#ffd9a8"), 0.5f, 0f, new Color(3.6f, 2.6f, 1.6f));
        public Material bulb = Flat("cb_bulb", Hex("#ffd9f8"), 0.5f, 0f, new Color(3.0f, 1.4f, 2.8f));
        public Material wire = Pbr("cb_wire", "metal", "#3a3450", 1f, 0.5f, 0.4f);
        public Material[] facades =
        {
            FacadeMat("cb_f1", "#4a3a78", "#8a7ab8", "#20203a", "#ffb36b", 0.34f, 21, 1.5f, 0.08f),
            FacadeMat("cb_f2", "#3a3062", "#7a6ab0", "#1c1c38", "#ff9ae0", 0.26f, 23, 1.5f),
            FacadeMat("cb_f3", "#5a4a80", "#a090c8", "#24243e", "#a8f0ff", 0.30f, 25, 1.5f, 0.06f),
            FacadeMat("cb_f4", "#3e3470", "#8070b0", "#1e1e3a", "#ffc07a", 0.36f, 27, 1.6f),
            FacadeMat("cb_f5", "#4a2e5e", "#9a7ab0", "#201c34", "#ff8ad0", 0.24f, 29, 1.5f, 0.1f),
        };
    }

    // ---------- ground ----------

    static void MakeGround(Transform hero, Mats m)
    {
        var g = new Grp(Place, "Ground", hero) { Lm = 0.3f };
        g.Box(m.asphaltFar, new Vector3(0, -0.5f, 0), new Vector3(300f, 0.9f, 300f), 0f);                         // the whole block, top at -0.05
        g.Span(m.paving, -70f, 70f, -0.3f, 0.0f, -13.8f, -7.3f, 0.02f);                                           // south sidewalk
        g.Span(m.paving, -70f, 70f, -0.3f, 0.0f, -2.8f, 4.2f, 0.02f);                                              // north sidewalk
        g.Span(m.asphalt, -70f, 70f, -0.3f, -0.03f, -7.3f, -2.7f, 0f);                                             // the road
        // kerbs along both sides, dropped at the crossing
        foreach (float z in new[] { -2.8f, -7.2f })
        {
            g.Span(m.kerb, -70f, -2.4f, -0.05f, 0.1f, z - 0.15f, z + 0.15f, 0.04f);
            g.Span(m.kerb, 2.4f, 70f, -0.05f, 0.1f, z - 0.15f, z + 0.15f, 0.04f);
            g.Span(m.kerb, -2.4f, 2.4f, -0.05f, 0.015f, z - 0.15f, z + 0.15f, 0.01f);
        }
        // road paint: dashes and the zebra
        for (int i = 0; i < 20; i++) { float x = -36f + i * 3.6f; if (Mathf.Abs(x) < 3f) continue; g.Box(m.paint, new Vector3(x, -0.02f, -5.0f), new Vector3(1.6f, 0.02f, 0.16f), 0f); }
        for (int i = 0; i < 5; i++) g.Box(m.paint, new Vector3(-1.8f + i * 0.9f, -0.02f, -5.0f), new Vector3(0.5f, 0.02f, 4.2f), 0f);
        // drains and manholes
        foreach (float x in new[] { -11f, -4.5f, 5.5f, 12f })
        {
            g.Box(m.metalDark, new Vector3(x, 0.005f, -3.05f), new Vector3(0.6f, 0.03f, 0.22f), 0.01f);
            g.Box(m.metalDark, new Vector3(x + 0.3f, 0.005f, -6.95f), new Vector3(0.6f, 0.03f, 0.22f), 0.01f);
        }
        foreach (var p in new[] { new Vector3(-6.5f, 0f, -4.4f), new Vector3(6.5f, 0f, -5.6f), new Vector3(-9f, 0f, -10f), new Vector3(9.5f, 0f, 1.4f) })
        {
            g.Cyl(m.metalDark, p + Vector3.up * -0.015f, 0.46f, 0.05f, 22, 0.01f);
            g.Cyl(m.metalLight, p + Vector3.up * -0.012f, 0.34f, 0.05f, 22, 0.01f);
        }
        // paving bands: a darker course along each kerb, tree-pit-like plates at the planters
        g.Span(m.kerb, -70f, 70f, -0.01f, 0.012f, -7.0f, -6.8f, 0f);
        g.Span(m.kerb, -70f, 70f, -0.01f, 0.012f, -2.6f, -2.4f, 0f);
        g.Flush();
    }

    // ---------- the three shopfronts ----------

    static void MakeShops(Transform hero, Mats m)
    {
        var body = new Grp(Place, "Shops", hero) { Lm = 0.4f };
        var up = new Grp(Place, "ShopsUpper", hero) { Lightmapped = true, Lm = 0.3f };
        var defs = new[]
        {
            (cx: -11.8f, word: "PIZZA", neon: "#ff6a3a", glow: new Color(1f, 0.42f, 0.23f), window: "#ffd29a", face: 0, awning: "#d8542c"),
            (cx: -7.0f, word: "OPEN", neon: "#38e8ff", glow: new Color(0.22f, 0.91f, 1f), window: "#a8f0ff", face: 2, awning: "#2aa6c0"),
            (cx: -2.2f, word: "ARCADE", neon: "#ff4adf", glow: new Color(1f, 0.29f, 0.87f), window: "#ffb0f0", face: 4, awning: "#c0309e"),
        };
        float z0 = 3.6f; var rng = new System.Random(5);
        foreach (var s in defs)
        {
            float w = 4.6f, cx = s.cx;
            var neonMat = Glow("cb_neon_" + s.word.ToLower(), s.neon, 2.8f, 0.4f);
            var winMat = Glow("cb_win_" + s.word.ToLower(), s.window, 1.5f, 0.9f);
            var awn = Fabric("cb_awn_" + s.word.ToLower(), s.awning, 0.45f);
            var boardMat = PbrT("cb_board_" + s.word.ToLower(), "wood", "#150f28", 2f, 0.6f, 0.6f);
            // ground floor: brick piers either side, a plaster stall riser, a recessed window and a door
            body.Span(m.brick, cx - w / 2f, cx + w / 2f, 0f, 3.6f, z0 + 0.35f, z0 + 6f, 0.04f);                       // the wall behind everything
            body.Span(m.brick, cx - w / 2f, cx - w / 2f + 0.5f, 0f, 3.6f, z0 - 0.08f, z0 + 0.4f, 0.05f);             // pier left
            body.Span(m.brick, cx + w / 2f - 0.5f, cx + w / 2f, 0f, 3.6f, z0 - 0.08f, z0 + 0.4f, 0.05f);             // pier right
            body.Span(m.plaster, cx - w / 2f + 0.5f, cx - 0.1f, 0f, 0.62f, z0 - 0.04f, z0 + 0.4f, 0.04f);           // stall riser under the window
            body.Span(m.plaster, cx - w / 2f, cx + w / 2f, 3.25f, 3.6f, z0 - 0.1f, z0 + 0.4f, 0.05f);                 // lintel course
            // the window: a frame, a lit pane set back, a mullion and a transom
            float wx0 = cx - w / 2f + 0.55f, wx1 = cx - 0.15f, wy0 = 0.62f, wy1 = 3.15f;
            body.Span(winMat, wx0, wx1, wy0, wy1, z0 + 0.32f, z0 + 0.36f, 0f);
            body.Span(m.wood, wx0 - 0.08f, wx1 + 0.08f, wy1, wy1 + 0.1f, z0 - 0.02f, z0 + 0.36f, 0.02f);
            body.Span(m.wood, wx0 - 0.08f, wx1 + 0.08f, wy0 - 0.08f, wy0, z0 - 0.06f, z0 + 0.36f, 0.02f);
            body.Span(m.wood, wx0 - 0.08f, wx0, wy0, wy1, z0 - 0.02f, z0 + 0.36f, 0.02f);
            body.Span(m.wood, wx1, wx1 + 0.08f, wy0, wy1, z0 - 0.02f, z0 + 0.36f, 0.02f);
            body.Span(m.wood, (wx0 + wx1) / 2f - 0.04f, (wx0 + wx1) / 2f + 0.04f, wy0, wy1, z0, z0 + 0.34f, 0.02f);
            body.Span(m.wood, wx0, wx1, 2.45f, 2.51f, z0, z0 + 0.34f, 0.02f);
            // a counter shelf and a few things inside, so the lit window is not a flat panel
            body.Span(m.wood, wx0 + 0.1f, wx1 - 0.1f, 1.0f, 1.06f, z0 + 0.1f, z0 + 0.32f, 0.02f);
            for (int i = 0; i < 5; i++) body.Box(i % 2 == 0 ? m.brass : m.metalLight, new Vector3(Mathf.Lerp(wx0 + 0.3f, wx1 - 0.3f, i / 4f), 1.2f, z0 + 0.22f), new Vector3(0.22f, 0.3f, 0.2f), 0.05f);
            // the door
            float dx = cx + 1.55f;
            body.Span(m.wood, dx - 0.62f, dx + 0.62f, 0f, 2.5f, z0 - 0.04f, z0 + 0.4f, 0.03f);                        // frame
            body.Span(m.metalDark, dx - 0.5f, dx + 0.5f, 0.02f, 2.4f, z0 + 0.04f, z0 + 0.12f, 0.04f);               // leaf
            body.Span(winMat, dx - 0.34f, dx + 0.34f, 1.05f, 2.25f, z0 + 0.0f, z0 + 0.06f, 0f);                         // glass
            body.Ball(m.brass, new Vector3(dx + 0.38f, 1.1f, z0 - 0.03f), new Vector3(0.09f, 0.09f, 0.09f), 8);
            body.Span(m.kerb, dx - 0.7f, dx + 0.7f, 0f, 0.1f, z0 - 0.42f, z0 - 0.04f, 0.03f);                           // the step
            // awning with a neon edge
            Awning(body, awn, m.metalDark, new Vector3(cx, 3.3f, z0 - 0.08f), 180f, w - 0.2f, 1.45f, 0.45f);
            body.Span(neonMat, cx - w / 2f + 0.1f, cx + w / 2f - 0.1f, 2.82f, 2.88f, z0 - 1.55f, z0 - 1.5f, 0.02f);
            // sign board over it, on brackets, with the word in neon
            body.Box(boardMat, new Vector3(cx, 4.2f, z0 - 0.3f), new Vector3(3.6f, 1.0f, 0.2f), 0.05f);
            body.Box(neonMat, new Vector3(cx, 4.2f, z0 - 0.42f), new Vector3(3.5f, 0.06f, 0.04f), 0.01f);
            foreach (float bx in new[] { cx - 1.5f, cx + 1.5f }) body.Rod(m.metalDark, new Vector3(bx, 4.7f, z0 - 0.4f), new Vector3(bx, 4.7f, z0 + 0.05f), 0.03f, 6);
            SignText(hero, s.word, new Vector3(cx, 4.2f, z0 - 0.45f), 0f, new Vector2(3.0f, 0.78f), Hex(s.neon));
            // upper floors: the facade box with lit windows and a cornice, with a few window boxes
            var fac = m.facades[s.face];
            float top = 11.6f;
            up.Span(fac, cx - w / 2f, cx + w / 2f, 3.6f, top, z0 - 0.0f, z0 + 6f, 0.05f);
            up.Box(m.trim, new Vector3(cx, 3.7f, z0 - 0.1f), new Vector3(w + 0.1f, 0.22f, 0.5f), 0.07f);
            up.Box(m.trim, new Vector3(cx, top + 0.2f, z0 + 2.9f), new Vector3(w + 0.5f, 0.4f, 6.5f), 0.12f);
            up.Box(m.roofTar, new Vector3(cx, top + 0.45f, z0 + 3f), new Vector3(w - 0.3f, 0.12f, 5.6f), 0.03f);
            foreach (float bx in new[] { cx - 1.1f, cx + 1.1f }) { up.Box(m.metalDark, new Vector3(bx, 6.4f, z0 - 0.2f), new Vector3(0.9f, 0.22f, 0.3f), 0.04f); }
            // light inside the window and under the awning
            L(new Vector3(cx - 0.9f, 1.8f, z0 + 0.6f), Hex(s.window), 5f, 7f);
            L(new Vector3(cx, 2.6f, z0 - 1.0f), s.glow, 8f, 9f);
            L(new Vector3(cx, 4.2f, z0 - 1.2f), s.glow, 9f, 9f);
        }
        // the party wall between the shops and the club (so the cutaway has a west edge): brick with piers
        body.Span(m.brickPlum, 0.4f, 0.8f, 0f, 8.2f, z0, 14.2f, 0.05f);
        body.Span(m.trim, 0.3f, 0.9f, 8.2f, 8.5f, z0, 14.2f, 0.06f);
        // a plaster plinth round the shops' fronts
        body.Span(m.kerb, -14.1f, 0.4f, 0f, 0.14f, z0 - 0.1f, z0 + 0.0f, 0.03f);
        // roof clutter: an air unit and a vent on each shop roof
        foreach (var d in defs)
        {
            up.Box(m.metalLight, new Vector3(d.cx + 0.8f, 12.15f, z0 + 3.6f), new Vector3(1.8f, 1.0f, 1.4f), 0.07f);
            up.Cyl(m.metalDark, new Vector3(d.cx - 1.0f, 12.2f, z0 + 2.2f), 0.3f, 1.0f, 12, 0.04f);
        }
        body.Flush(); up.Flush();
    }

    // ---------- the club ----------

    static void MakeClubDetail(Transform hero, Mats m)
    {
        var g = new Grp(Place, "ClubFloor", hero) { Lm = 0.5f };
        const float x0 = 1.0f, x1 = 14.4f, z0 = 3.7f, z1 = 14.1f;
        g.Span(m.floorDark, x0, x1, -0.05f, 0.03f, z0, z1, 0.01f);
        float s = 0.9f;
        int nx = Mathf.FloorToInt((x1 - x0) / s), nz = Mathf.FloorToInt((z1 - z0) / s);
        for (int i = 0; i < nx; i++)
            for (int j = 0; j < nz; j++)
                if ((i + j) % 2 == 0) g.Box(m.floorLight, new Vector3(x0 + (i + 0.5f) * s + 0.0f, 0.032f, z0 + (j + 0.5f) * s), new Vector3(s - 0.03f, 0.012f, s - 0.03f), 0f);
        g.Box(m.carpet, new Vector3(2.2f, 0.05f, 1.8f), new Vector3(1.8f, 0.04f, 5.4f), 0.015f);           // the red carpet from the pavement in
        g.Flush();

        // pilasters and a skirting on the club's brick walls, a gantry beam over the stage
        var d = new Grp(Place, "ClubDetail", hero) { Lm = 0.4f };
        foreach (float x in new[] { 3.2f, 6.8f, 10.4f, 13.8f })
        {
            d.Box(m.trim, new Vector3(x, 3.5f, 13.95f), new Vector3(0.5f, 7f, 0.4f), 0.06f);
            d.Box(m.trim, new Vector3(x, 7.1f, 13.95f), new Vector3(0.7f, 0.25f, 0.55f), 0.07f);
            d.Box(m.trim, new Vector3(x, 0.2f, 13.95f), new Vector3(0.7f, 0.4f, 0.5f), 0.06f);
        }
        foreach (float z in new[] { 6.4f, 9.6f, 12.4f })
        {
            d.Box(m.trim, new Vector3(14.25f, 3.5f, z), new Vector3(0.4f, 7f, 0.5f), 0.06f);
            d.Box(m.trim, new Vector3(14.25f, 0.2f, z), new Vector3(0.5f, 0.4f, 0.7f), 0.06f);
        }
        d.Span(m.trim, 1.0f, 14.45f, 0f, 0.3f, 14.0f, 14.35f, 0.05f);
        d.Span(m.trim, 14.1f, 14.45f, 0f, 0.3f, z0, 14.1f, 0.05f);
        d.Flush();
        // the sign: THE FUZZ across the back wall, on a dark plate
        var plate = new Grp(Place, "FuzzSign", hero) { Lm = 0.3f };
        var plateMat = PbrT("cb_plate", "wood", "#120d22", 2f, 0.4f, 0.5f);
        plate.Box(plateMat, new Vector3(10.6f, 4.25f, 13.95f), new Vector3(5.2f, 2.8f, 0.16f), 0.07f);
        plate.Box(Glow("cb_neon_fuzz", "#ff4adf", 2.8f), new Vector3(10.6f, 5.7f, 13.84f), new Vector3(5.0f, 0.06f, 0.04f), 0.01f);
        plate.Box(Glow("cb_neon_fuzz", "#ff4adf", 2.8f), new Vector3(10.6f, 2.8f, 13.84f), new Vector3(5.0f, 0.06f, 0.04f), 0.01f);
        plate.Flush();
        SignText(hero, "FUZZ", new Vector3(10.6f, 3.65f, 13.84f), 0f, new Vector2(4.4f, 1.5f), Hex("#ff4adf"));
        SignText(hero, "THE", new Vector3(10.6f, 4.95f, 13.84f), 0f, new Vector2(1.6f, 0.7f), Hex("#38e8ff"));
        L(new Vector3(10.6f, 4.2f, 12.8f), Hex("#ff4adf"), 9f, 9f);
        L(new Vector3(3f, 2.2f, 13.2f), Hex("#38e8ff"), 6f, 8f);
        L(new Vector3(12.4f, 2.2f, 13.2f), Hex("#ff4adf"), 6f, 8f);
        foreach (float x in new[] { 3.5f, 8f, 12.5f }) L(new Vector3(x, 1.0f, 13.5f), Hex("#ff4adf"), 4f, 6f);
        foreach (float x in new[] { 4f, 6.5f, 9f, 11.5f }) L(new Vector3(x, 5.2f, 9.6f), x < 8f ? Hex("#38e8ff") : Hex("#ff6ae0"), 4.5f, 8f);
        L(new Vector3(3.6f, 4.0f, 7.2f), Hex("#d8dcff"), 3f, 7f);
        L(new Vector3(7.8f, 1.2f, 6.5f), Hex("#a070ff"), 3f, 8f);
    }

    // ---------- the street ----------

    static void MakeStreet(Transform hero, Mats m, List<(string name, Vector3 pos, float yaw, float scale)> taken, List<(string name, Vector3 pos, float yaw, float scale)> bushes)
    {
        // street lamps (each its own group: they fade as one when the camera looks through them), cars and benches at the old poses
        int lampN = 0;
        foreach (var t in taken)
        {
            if (t.name == "Streetlight")
            {
                var g = new Grp(Place, "Fade12_Lamp_" + (++lampN).ToString("00"), hero) { Lightmapped = false };   // 12.3 polish (POLB): fades (Fade12_ + bank twins) instead of popping
                Lamp(g, m.metalDark, m.lampGlobe, new Vector3(t.pos.x, 0, t.pos.z), 3.9f, 0.82f, 90f);
                g.Flush();
                g.Root.gameObject.AddComponent<Occluder>();
                L(new Vector3(t.pos.x + 0.8f, 3.6f, t.pos.z), new Color(1f, 0.76f, 0.5f), 10f, 11f);
            }
            else if (t.name == "Taxi" || t.name == "Sedan")
            {
                var g = new Grp(Place, "Fade12_" + t.name, hero) { Lightmapped = false };   // probe-lit so its fade twin's shader is the one the camera warms up
                bool taxi = t.name == "Taxi";
                Car(g, taxi ? m.taxiBody : m.sedanBody, m.carGlass, m.tyre, m.metalLight, m.carHead, m.carTail, t.pos, t.yaw, 4.1f, 1.8f, taxi, m.taxiSign);
                g.Flush();
            }
            else if (t.name == "Bench")
            {
                var g = new Grp(Place, "Bench", hero) { Lm = 0.3f };
                Bench(g, m.wood, m.metalDark, t.pos, t.yaw + 90f, 1.8f);
                g.Flush();
            }
        }
        // string lights across the street from lamp to lamp (round bulbs now), with baked pink lights under them
        var sg = new Grp(Place, "Strings", hero) { Lightmapped = false, Shadows = false };
        float[] xs = { -12.3f, -4.2f, 4.3f, 12.3f };
        for (int i = 0; i < 3; i++) StringBulbs(sg, m.wire, m.bulb, new Vector3(xs[i], 3.5f, -2.0f), new Vector3(xs[i + 1], 3.5f, -2.0f), 0.9f, 0.7f, 0.07f, null);
        sg.Flush();
        foreach (float x in new[] { -8.2f, 0.05f, 8.4f }) L(new Vector3(x, 3.2f, -2.0f), Hex("#ff7ae0"), 4f, 6f);

        // the planters' shrubs (the old bushes), street trees in pits with grates, and bins along the south sidewalk
        var tg = new Grp(Place, "StreetGreen", hero) { Lm = 0.4f };
        var rng = new System.Random(17);
        var leaves = new[] { PbrT("cb_leaf_a", "leaves", "#3e8a6a", 2.4f, 0.7f, 0.45f), PbrT("cb_leaf_b", "leaves", "#2f6a5a", 2.4f, 0.7f, 0.45f), PbrT("cb_leaf_c", "leaves", "#5aa07a", 2.4f, 0.7f, 0.45f) };
        var flowers = new[] { Flat("cb_flower_pink", Hex("#ff6ae0"), 0.3f, 0f, new Color(0.6f, 0.2f, 0.5f)), Flat("cb_flower_cyan", Hex("#68e8ff"), 0.3f, 0f, new Color(0.2f, 0.5f, 0.6f)) };
        foreach (var b in bushes) Shrub(tg, leaves, b.pos, 1.0f, rng, flowers);
        var blocks = GameObject.Find("Blockers") != null ? GameObject.Find("Blockers").transform : null;
        var trunk = PbrT("cb_trunk", "wood", "#4a3a44", 1.2f, 1.3f, 0.5f);
        foreach (var p in new[] { new Vector3(-8.6f, 0, -9.6f), new Vector3(8.0f, 0, -9.6f) })
        {
            tg.Box(m.kerb, p + Vector3.up * 0.01f, new Vector3(1.3f, 0.04f, 1.3f), 0.01f);                         // tree pit plate
            for (int i = 0; i < 4; i++) tg.Box(m.metalDark, p + new Vector3(-0.45f + i * 0.3f, 0.035f, 0), new Vector3(0.08f, 0.02f, 1.1f), 0.005f);
            tg.Cyl(trunk, p + Vector3.up * 0.35f, 0.08f, 0.7f, 10, 0.02f);
            Shrub(tg, leaves, p + Vector3.up * 0.65f, 1.0f, rng, flowers);
            PlaceKit.Block(blocks, p.x, p.z, 0.4f);
        }
        // low planter beds along the south edge, with shrubs and flowers
        foreach (var p in new[] { new Vector3(-9.0f, 0, -13.0f), new Vector3(-4.8f, 0, -13.0f), new Vector3(4.8f, 0, -13.0f), new Vector3(9.0f, 0, -13.0f) })
        {
            Planter(tg, m.kerb, m.roofMetal, p, 3.0f, 0.8f, 0.5f);
            Shrub(tg, leaves, p + Vector3.up * 0.4f, 1.2f, rng, flowers);
            PlaceKit.BlockLine(blocks, new Vector2(p.x - 1.0f, p.z), new Vector2(p.x + 1.0f, p.z), 0.5f, 1.0f);
        }
        foreach (var p in new[] { new Vector3(-3.2f, 0, -8.4f), new Vector3(3.4f, 0, -8.5f), new Vector3(-11.4f, 0, -11.0f), new Vector3(11.0f, 0, -13.1f) })
        {
            tg.Cyl(m.metalDark, p + Vector3.up * 0.4f, 0.26f, 0.8f, 12, 0.04f);
            tg.Cyl(m.metalLight, p + Vector3.up * 0.82f, 0.28f, 0.05f, 12, 0.02f);
            PlaceKit.Block(blocks, p.x, p.z, 0.32f);
        }
        tg.Flush();
    }

    // ---------- the west end (12.3 polish, POLB) ----------

    static readonly float[] s_WestX = new float[6];

    /// <summary>
    /// Where the street meets the west row of towers (x about -16 to -17.5) the frame showed a blank ground and a plain tower wall. Now: a corner shop on the ground floor
    /// of the tower north of the road (lit window, door, awning, a NOODLES neon board), a lit lobby with a canopy on the tower across the road's end, a sidewalk and kerb
    /// where the road stops, bollards, and a brick wall with a gate and a lamp closing the gap between the tower and the pizza shop.
    /// </summary>
    static void MakeWestEnd(Transform hero, Mats m)
    {
        var g = new Grp(Place, "WestEnd", hero) { Lm = 0.4f };
        float fN = s_WestX[2] + 4f, fS = s_WestX[1] + 4f;        // the east faces of the towers at z 3.4 (north of the road) and z -5.8 (across its end)
        var neon = Glow("cb_neon_noodles", "#ffd24a", 2.8f, 0.4f);
        var win = Glow("cb_win_noodles", "#ffe0a0", 1.5f, 0.9f);
        var lobby = Glow("cb_win_lobby", "#c8e8ff", 1.2f, 0.9f);
        var awn = Fabric("cb_awn_noodles", "#d8a62a", 0.45f);
        var boardMat = PbrT("cb_board_noodles", "wood", "#150f28", 2f, 0.6f, 0.6f);
        // the corner shop, facing +x, its front from z 0.0 to 6.0
        float x = fN;
        g.Span(m.brick, x - 0.05f, x + 0.35f, 0f, 3.6f, -0.2f, 0.4f, 0.05f);                 // piers
        g.Span(m.brick, x - 0.05f, x + 0.35f, 0f, 3.6f, 5.6f, 6.2f, 0.05f);
        g.Span(m.plaster, x - 0.05f, x + 0.3f, 3.25f, 3.6f, -0.2f, 6.2f, 0.05f);             // lintel
        g.Span(m.plaster, x - 0.05f, x + 0.3f, 0f, 0.62f, 0.4f, 3.6f, 0.04f);                // stall riser
        g.Span(win, x + 0.02f, x + 0.06f, 0.62f, 3.1f, 0.45f, 3.55f, 0f);                    // the lit window
        foreach (float z in new[] { 0.4f, 1.95f, 3.55f }) g.Span(m.wood, x + 0.02f, x + 0.3f, 0.62f, 3.15f, z - 0.05f, z + 0.05f, 0.02f);
        g.Span(m.wood, x + 0.02f, x + 0.32f, 0.54f, 0.64f, 0.4f, 3.6f, 0.02f);
        g.Span(m.wood, x + 0.08f, x + 0.3f, 1.0f, 1.06f, 0.5f, 3.5f, 0.02f);                 // a counter inside the glass
        for (int i = 0; i < 4; i++) g.Box(i % 2 == 0 ? m.brass : m.metalLight, new Vector3(x + 0.18f, 1.2f, 0.9f + i * 0.75f), new Vector3(0.2f, 0.3f, 0.24f), 0.05f);
        g.Span(m.wood, x - 0.03f, x + 0.32f, 0f, 2.5f, 3.75f, 5.45f, 0.03f);                  // door frame, leaf, glass, knob, step
        g.Span(m.metalDark, x + 0.04f, x + 0.36f, 0.02f, 2.4f, 3.9f, 5.3f, 0.04f);
        g.Span(win, x + 0.35f, x + 0.39f, 1.05f, 2.25f, 4.2f, 5.0f, 0f);
        g.Span(m.kerb, x - 0.05f, x + 0.62f, 0f, 0.1f, 3.7f, 5.5f, 0.03f);
        Awning(g, awn, m.metalDark, new Vector3(x + 0.08f, 3.3f, 3.0f), 90f, 6.0f, 1.45f, 0.45f);
        g.Box(boardMat, new Vector3(x + 0.3f, 4.2f, 3.0f), new Vector3(0.2f, 1.0f, 3.6f), 0.05f);
        g.Box(neon, new Vector3(x + 0.42f, 4.2f, 3.0f), new Vector3(0.04f, 0.06f, 3.5f), 0.01f);
        SignText(hero, "NOODLES", new Vector3(x + 0.45f, 4.2f, 3.0f), 270f, new Vector2(3.0f, 0.78f), Hex("#ffd24a"));
        L(new Vector3(x + 1.0f, 1.8f, 2.0f), Hex("#ffe0a0"), 5f, 7f);
        L(new Vector3(x + 1.6f, 2.6f, 3.0f), new Color(1f, 0.8f, 0.3f), 8f, 9f);
        // the gap between that tower and the pizza shop: a brick wall with a gate, a coping and a lamp over the gate
        if (x < -14.3f)
        {
            g.Span(m.brickPlum, x, -14.1f, 0f, 3.4f, 6.3f, 6.7f, 0.05f);
            g.Span(m.trim, x - 0.05f, -14.05f, 3.4f, 3.6f, 6.2f, 6.8f, 0.05f);
            float gx = (x - 14.1f) / 2f;
            g.Span(m.metalDark, gx - 0.6f, gx + 0.6f, 0.05f, 2.4f, 6.25f, 6.3f, 0.01f);
            for (int i = 0; i < 7; i++) g.Box(m.metalDark, new Vector3(gx - 0.5f + i * 0.167f, 1.25f, 6.22f), new Vector3(0.04f, 2.3f, 0.04f), 0.01f);
            g.Ball(m.lampGlobe, new Vector3(gx, 3.0f, 6.1f), new Vector3(0.3f, 0.34f, 0.3f), 10);
            L(new Vector3(gx, 2.8f, 5.6f), new Color(1f, 0.76f, 0.5f), 4f, 6f);
        }
        // across the road's end: a sidewalk and a kerb under the tower, two bollards, a lit lobby with a canopy
        float sx = fS;
        g.Span(m.paving, sx, sx + 2.2f, -0.3f, 0.0f, -7.3f, -2.8f, 0.02f);
        g.Span(m.kerb, sx + 2.1f, sx + 2.4f, -0.05f, 0.1f, -7.3f, -2.8f, 0.04f);
        foreach (float z in new[] { -6.4f, -3.7f }) { g.Cyl(m.metalDark, new Vector3(sx + 1.9f, 0.45f, z), 0.1f, 0.9f, 10, 0.02f); g.Ball(m.brass, new Vector3(sx + 1.9f, 0.93f, z), new Vector3(0.2f, 0.18f, 0.2f), 8); }
        g.Span(m.trim, sx - 0.05f, sx + 0.3f, 0f, 3.2f, -6.6f, -6.2f, 0.05f);
        g.Span(m.trim, sx - 0.05f, sx + 0.3f, 0f, 3.2f, -3.9f, -3.5f, 0.05f);
        g.Span(lobby, sx + 0.02f, sx + 0.06f, 0.1f, 2.9f, -6.2f, -3.9f, 0f);
        g.Span(m.metalDark, sx + 0.04f, sx + 0.12f, 0.1f, 2.9f, -5.1f, -5.0f, 0.01f);
        g.Box(m.metalDark, new Vector3(sx + 0.8f, 3.3f, -5.05f), new Vector3(1.6f, 0.14f, 3.4f), 0.04f);          // canopy
        g.Box(neon, new Vector3(sx + 1.6f, 3.3f, -5.05f), new Vector3(0.04f, 0.06f, 3.3f), 0.01f);
        L(new Vector3(sx + 1.2f, 2.5f, -5.05f), Hex("#c8e8ff"), 5f, 7f);
        g.Flush();
    }

    // ---------- the skyline ----------

    static void MakeSkyline(Transform hero, Mats m)
    {
        var near = new Grp(Place, "SkylineNear", hero) { Lightmapped = false, Shadows = true };
        var nearT = new Grp(Place, "SkylineNearTrim", hero) { Lightmapped = false, Shadows = true };
        var far = new Grp(Place, "SkylineFar", hero) { Lightmapped = false, Shadows = false };
        var farT = new Grp(Place, "SkylineFarTrim", hero) { Lightmapped = false, Shadows = false };
        var rng = new System.Random(8);
        float b0 = -0.2f;
        var neonPink = Glow("cb_roof_neon_pink", "#ff4adf", 3f); var neonCyan = Glow("cb_roof_neon_cyan", "#38e8ff", 3f);
        // behind the club and the shops
        for (int i = 0; i < 9; i++)
        {
            float x = -34f + i * 8.4f, z = 21f + (float)rng.NextDouble() * 4f, top = 12f + (float)rng.NextDouble() * 12f;
            Tower(near, nearT, new Vector3(x, b0, z), 8f, top, 8f, m.facades[(i * 3) % m.facades.Length], m.trim, m.roofTar, m.roofMetal, m.tank, m.beacon, rng, true, 0f, 0.05f);
            if (i % 3 == 1) { nearT.Box(i % 2 == 0 ? neonPink : neonCyan, new Vector3(x, top + 1.6f, z - 3.6f), new Vector3(5f, 0.35f, 0.18f), 0.05f); L(new Vector3(x, top + 1.2f, z - 5f), i % 2 == 0 ? Hex("#ff4adf") : Hex("#38e8ff"), 8f, 12f); }
        }
        // both sides of the street
        for (int i = 0; i < 6; i++)
        {
            float z = -15f + i * 9.2f, top = 9f + (float)rng.NextDouble() * 12f;
            float wx = -20f - (float)rng.NextDouble() * 1.5f; s_WestX[i] = wx;   // (the same draw as before, kept for the west end's shopfronts)
            Tower(near, nearT, new Vector3(wx, b0, z), 8f, top, 8f, m.facades[(i * 2) % m.facades.Length], m.trim, m.roofTar, m.roofMetal, m.tank, m.beacon, rng, true, 90f, 0.05f);
            Tower(near, nearT, new Vector3(20f + (float)rng.NextDouble() * 1.5f, b0, z), 8f, 9f + (float)rng.NextDouble() * 12f, 8f, m.facades[(i * 2 + 1) % m.facades.Length], m.trim, m.roofTar, m.roofMetal, m.tank, m.beacon, rng, true, 270f, 0.05f);
        }
        // the far towers in the haze, with an occasional lit sign
        for (int i = 0; i < 14; i++)
        {
            float x = -90f + i * 13.5f + ((float)rng.NextDouble() - 0.5f) * 4f, z = 52f + (float)rng.NextDouble() * 26f, top = 20f + (float)rng.NextDouble() * 40f;
            Tower(far, farT, new Vector3(x, b0, z), 12f, top, 12f, m.facades[rng.Next(m.facades.Length)], m.trim, m.roofTar, m.roofMetal, m.tank, m.beacon, rng, i % 2 == 0, 0f, 0f);
            if (i % 4 == 2) farT.Box(i % 8 == 2 ? neonPink : neonCyan, new Vector3(x, top - 3f, z - 6.2f), new Vector3(5f, 1.4f, 0.2f), 0f);
        }
        for (int i = 0; i < 5; i++) Tower(far, farT, new Vector3(-34f + i * 17f, b0, -36f), 12f, 12f + (float)rng.NextDouble() * 12f, 12f, m.facades[rng.Next(m.facades.Length)], m.trim, m.roofTar, m.roofMetal, m.tank, m.beacon, rng, false, 180f, 0f);
        for (int i = 0; i < 4; i++)
        {
            Tower(far, farT, new Vector3(-58f - (float)rng.NextDouble() * 8f, b0, -20f + i * 28f), 14f, 24f + (float)rng.NextDouble() * 24f, 14f, m.facades[rng.Next(m.facades.Length)], m.trim, m.roofTar, m.roofMetal, m.tank, m.beacon, rng, true, 90f, 0f);
            Tower(far, farT, new Vector3(58f + (float)rng.NextDouble() * 8f, b0, -20f + i * 28f), 14f, 24f + (float)rng.NextDouble() * 24f, 14f, m.facades[rng.Next(m.facades.Length)], m.trim, m.roofTar, m.roofMetal, m.tank, m.beacon, rng, true, 270f, 0f);
        }
        foreach (var g in new[] { near, nearT, far, farT }) g.Flush();
    }

    // ---------- editor stills ----------

    static void Shots12()
    {
        string outDir = Arg("-previewOut") ?? "Temp/v12b_club";
        Shots(ScenePath, "club", outDir,
            new[] { ("spawn", new Vector3(0, 0, -8.6f)), ("shops", new Vector3(-6f, 0, 0f)), ("club", new Vector3(7.8f, 0, 5.6f)), ("exit", new Vector3(10f, 0, -9f)) },
            new[] { ("overview", new Vector3(0, 30, -34), new Vector3(33, 0, 0), 40f), ("street", new Vector3(-3, 1.6f, -9f), new Vector3(4, 10, 0), 55f) });
    }
}
