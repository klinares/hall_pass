// Phase 12.3 (V12B): Place_Theater12.unity, "the old movie palace, dusk" in the new look. A COPY of the live Place_Theater.unity (contract, crew spots, stage, exit, blockers and the Star stay
// as they are). The plaza, the hall floor and the street edge are rebuilt (cobbles, kerbs, a road, a carpet), the seats, the audience, the chandeliers, the marquee bulbs, the footlights, the
// string lights and the popcorn are rounded models (no gems), the palace title is lettering (TextMeshPro), the city around is real buildings with shopfronts and lit windows; the rest of the old
// scene (palace front, hall walls, balconies, proscenium, stage, props) is converted (V12B.Conv). Dusk light: the golden HDRI, a low warm Mixed sun through the open front, every
// sconce, chandelier, footlight, marquee bulb and lamp baked, probes, one reflection probe.
//
//   Unity.exe -batchmode -projectPath world_tour_unity -buildTarget WebGL -executeMethod PlaceTheater12Builder.CreateAll [-thenPreview -previewOut <dir>]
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

public static class PlaceTheater12Builder
{
    public const string Source = "Assets/World/Scenes/Place_Theater.unity";
    public const string ScenePath = "Assets/World/Scenes/Place_Theater12.unity";
    const string Place = "theater";

    public static void CreateAll() { Run("PlaceTheater12Builder.CreateAll", () => { Build(true); if (Flag("-thenPreview")) Shots12(); }); }
    public static void CreateNoBake() { Run("PlaceTheater12Builder.CreateNoBake", () => { Build(false); if (Flag("-thenPreview")) Shots12(); }); }
    public static void Preview() { Run("PlaceTheater12Builder.Preview", Shots12); }

    static Transform RootOf(string name)
    {
        foreach (var g in SceneManager.GetActiveScene().GetRootGameObjects()) if (g.name == name) return g.transform;
        throw new Exception("no root " + name);
    }

    static void KillNamed(Transform world, params string[] names)
    {
        var doomed = world.GetComponentsInChildren<Transform>(true).Where(t => t != world && Array.IndexOf(names, t.name) >= 0).Select(t => t.gameObject).ToList();
        foreach (var g in doomed) if (g != null) UnityEngine.Object.DestroyImmediate(g);
    }

    static readonly List<(Vector3 p, Color c, float i, float r)> s_Lights = new List<(Vector3, Color, float, float)>();
    static void L(Vector3 p, Color c, float intensity, float range) { s_Lights.Add((p, c, intensity, range)); }
    static readonly Color Warm = new Color(1f, 0.72f, 0.42f);

    static void Build(bool bake)
    {
        ResetMaterials(); s_Lights.Clear();
        if (File.Exists(ScenePath)) AssetDatabase.DeleteAsset(ScenePath);
        if (AssetDatabase.IsValidFolder("Assets/World/Scenes/Place_Theater12")) AssetDatabase.DeleteAsset("Assets/World/Scenes/Place_Theater12");
        if (!AssetDatabase.CopyAsset(Source, ScenePath)) throw new Exception("could not copy " + Source);
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        Transform world = RootOf("World");
        var hero = new GameObject("Theater12").transform;

        // the old carpet texture (a gold-diamond pattern) is kept as the carpet's albedo
        Texture2D carpetTex = null;
        var hc = world.Find("Ground") != null ? world.Find("Ground").Find("HallCarpet") : null;
        if (hc != null) carpetTex = hc.GetComponent<MeshRenderer>().sharedMaterial.GetTexture("_BaseMap") as Texture2D;

        // ---- what the old look had that is rebuilt here ----
        if (world.Find("Ground") != null) ClearChildren(world.Find("Ground"));
        if (world.Find("Skyline") != null) ClearChildren(world.Find("Skyline"));
        KillNamed(world, "StringWire", "StringBulbs", "MarqueeBulbs", "Footlights", "PelmetTassels", "Tassel", "Popcorn", "Bulbs", "Crystals", "Seats", "SeatBacks", "Chandelier",
            "Text_MOONLIGHT", "Text_REVUE", "Text_TONIGHT", "Text_ONE NIGHT ONLY");
        KillNamed(world, "TH_Seated_Clothes0", "TH_Seated_Clothes1", "TH_Seated_Clothes2", "TH_Seated_Clothes3", "TH_Seated_Clothes4", "TH_Seated_Clothes5", "TH_Seated_Clothes6",
            "TH_Seated_Heads0", "TH_Seated_Heads1", "TH_Seated_Heads2", "TH_Seated_Heads3", "TH_Balcony_Clothes0", "TH_Balcony_Clothes1", "TH_Balcony_Clothes2", "TH_Balcony_Clothes3", "TH_Balcony_Clothes4",
            "TH_Balcony_Heads0", "TH_Balcony_Heads1", "TH_Balcony_Heads2", "TH_Balcony_Heads3");
        foreach (var t in world.GetComponentsInChildren<Transform>(true).Where(x => x.name.StartsWith("Text_ONE")).ToList()) UnityEngine.Object.DestroyImmediate(t.gameObject);
        var taken = TakeAway(world, "Sedan");
        var trees = TakeAway(world, "TubTree");

        var m = new Mats();
        MakeGround(hero, m, carpetTex);
        MakePlazaDetail(hero, m, taken, trees, world);
        MakePalaceDetail(hero, m);
        MakeHallDetail(hero, m);
        MakeStageDetail(hero, m);
        MakeBackWall(hero, m);
        MakeCity(hero, m);

        var conv = new Conv(Place, hero);
        // 12.3 polish (POLB): the town's fade rule here too. The palace front fades as one piece when she is behind it (as it vanished before, now smoothly and also
        // when she stands right behind its wall, by the exit), and the plaza's booth, cart, posters, urns and rope posts each fade on their own.
        var front = world.Find("PalaceFront");
        if (front != null) front.name = "Fade12_PalaceFront";
        conv.Solo("Plaza");
        conv.SoloParts("Column");   // VEN12D: the foyer and canopy columns (cream shafts, gold bases and caps) fade one by one when one stands between the lens and her
        conv.Options("Fade12_PalaceFront", false, 0.3f);
        conv.Options("Hall", true, 0.6f);
        conv.Options("Stage", true, 0.6f);
        conv.Run(world);
        int smooth = SmoothKayKit(world);
        Debug.Log("WT_V12B theater converted merged=" + conv.Merged + " inplace=" + conv.InPlace + " swapped=" + conv.Swapped + " left=" + conv.Left + " smoothed=" + smooth + " verts=" + Verts);
        Blobs(BlobMaterial());

        // ---- dusk light ----
        var cube = AssetDatabase.LoadAssetAtPath<Material>("Assets/World/Art12/Materials/t12_sky_sunset.mat").GetTexture("_Tex") as Cubemap;
        var sky = Sky("v12_sky_theater", cube, float.Parse(Arg("-skyExp") ?? "0.8", System.Globalization.CultureInfo.InvariantCulture), float.Parse(Arg("-skyRot") ?? "200", System.Globalization.CultureInfo.InvariantCulture), new Color(0.95f, 0.88f, 1f));
        var post = Profile("Theater12", -0.1f, 14f, 14f, 10f, 6f, new Vector4(0.8f, 0.8f, 1.15f, 0f), new Vector4(1.12f, 0.98f, 0.84f, 0f), 0.9f, 0.7f, 0.3f, new Color(1f, 0.96f, 0.98f));
        var rig = MakeLighting(new Color(1f, 0.6f, 0.36f), 1.9f, new Vector3(22f, 12f, 0f), 0.85f, sky, new Color(0.69f, 0.41f, 0.54f), 50f, 260f, post,
            new Bounds(new Vector3(0, 0, 1f), new Vector3(29f, 4f, 30f)), new Vector3(0, 4f, 1f), new Vector3(40f, 16f, 40f));
        var lg = new GameObject("BakedLamps12").transform; lg.SetParent(rig.lights, false);
        foreach (var l in s_Lights) Point(lg, l.p, l.c, l.i, l.r);
        // 12.3 polish (POLB): the new tour sign at the exit, and the town's fade rule (only Fade12_ objects fade, with twins)
        V12Pol.TourSign(Place);
        V12Pol.FadeModel(scene, Place, Sets, 32f, 24f);   // the palace front is 30 m wide: it may fade (it is the only Fade12_ object that wide)

        SaveScene(scene, ScenePath);
        if (bake) Bake(rig, Place, scene, ScenePath);
        SaveScene(scene, ScenePath);
        FinishMeshes();   // after the bake and the save: changing a mesh asset before the save would drop the baked lightmap indices of the scene (the town's order too)
        Debug.Log("WT_V12B theater build verts=" + Verts + " materials=" + Sets.Count + " lamps=" + s_Lights.Count + " baked=" + bake);
    }

    sealed class Mats
    {
        public Material asphaltFar = PbrT("th_asphalt_far", "asphalt", "#2f2640", 3f, 1f, 0.5f);
        public Material cobble = PbrT("th_cobble", "cobble", "#8a7a8e", 2.2f, 1f, 0.7f);
        public Material road = PbrT("th_road", "asphalt", "#3a3046", 3f, 1f, 0.8f);
        public Material kerb = PbrT("th_kerb", "ashlar", "#a090a8", 1.2f, 1.2f, 0.6f);
        public Material paint = PbrT("th_paint", "plaster", "#e0d4cc", 2f, 0.4f, 0.6f);
        public Material gold = PbrT("th_gold", "metal", "#e8b447", 0.7f, 0.4f, 0.95f);
        public Material metalDark = PbrT("th_metal_dark", "metal", "#2a2438", 1f, 0.5f, 0.8f);
        public Material red = PbrT("th_red_vel", "linen", "#a01d40", 1f, 0.8f, 0.5f);
        public Material redDeep = PbrT("th_red_deep", "linen", "#5d0f2c", 1f, 0.8f, 0.5f);
        public Material seatRed = Fabric("th_seat", "#b3243f", 0.55f);
        public Material seatBack = Fabric("th_seat_back", "#8d1a3a", 0.55f);
        public Material runner = Fabric("th_runner", "#b8183f", 0.5f);
        public Material plum = PbrT("th_plum", "plaster2", "#3a1d4a", 3f, 0.8f, 0.5f);
        public Material cream = PbrT("th_cream", "plaster", "#f4e6c8", 2f, 0.6f, 0.5f);
        public Material wood = PbrT("th_wood", "wood", "#7a4a2c", 2f, 1f, 0.8f);
        public Material woodLight = PbrT("th_wood_light", "wood", "#b9824f", 2f, 1f, 0.7f);
        public Material brickDusk = PbrT("th_brick", "brick_tan", "#8a6070", 2f, 1f, 0.6f);
        public Material plasterDusk = PbrT("th_plaster", "plaster2", "#9a7488", 3f, 0.8f, 0.5f);
        public Material trim = PbrT("th_trim", "plaster", "#e8d4c0", 2f, 0.6f, 0.5f);
        public Material roofTar = PbrT("th_roof", "ashlar", "#4a3a54", 3f, 0.6f, 0.3f);
        public Material tank = PbrT("th_tank", "plaster2", "#7a4a52", 2f, 0.6f, 0.4f);
        public Material beacon = Flat("th_beacon", Hex("#ff4a4a"), 0.3f, 0f, new Color(4f, 0.35f, 0.3f));
        public Material bulb = Flat("th_bulb", Hex("#fff0c8"), 0.5f, 0f, new Color(3.6f, 2.5f, 1.2f));
        public Material bulbSmall = Flat("th_bulb_s", Hex("#fff0c8"), 0.5f, 0f, new Color(3.1f, 2.1f, 0.95f));
        public Material crystal = Flat("th_crystal", Hex("#fff8ee"), 0.95f, 0f, new Color(0.9f, 0.85f, 0.75f));
        public Material footlight = Flat("th_footlight", Hex("#ffb46a"), 0.4f, 0f, new Color(3.4f, 1.8f, 0.7f));
        public Material popcorn = Flat("th_popcorn", Hex("#fff1b8"), 0.3f, 0f, new Color(0.5f, 0.42f, 0.2f));
        public Material glassLit = Flat("th_glass_lit", Hex("#ffcf8a"), 0.9f, 0f, new Color(1.5f, 0.95f, 0.45f));
        public Material tyre = Flat("th_tyre", Hex("#1a1620"), 0.3f);
        public Material carGlass = Flat("th_car_glass", Hex("#2a3050"), 0.95f);
        public Material carHead = Flat("th_car_head", Hex("#fff6dc"), 0.6f, 0f, new Color(2.2f, 1.9f, 1.3f));
        public Material carTail = Flat("th_car_tail", Hex("#ff3040"), 0.5f, 0f, new Color(2.0f, 0.22f, 0.28f));
        public Material sedan = PbrT("th_sedan", "plaster", "#7a3a52", 3f, 0.3f, 1f);
        public Material wire = Pbr("th_wire", "metal", "#2a2230", 1f, 0.5f, 0.4f);
        public Material skin0 = Flat("th_skin0", Hex("#f2c6a0"), 0.3f), skin1 = Flat("th_skin1", Hex("#d89c74"), 0.3f), skin2 = Flat("th_skin2", Hex("#a8704c"), 0.3f), skin3 = Flat("th_skin3", Hex("#6e4630"), 0.3f);
        public Material[] hair = { Flat("th_hair0", Hex("#2a1a14"), 0.4f), Flat("th_hair1", Hex("#6a4028"), 0.4f), Flat("th_hair2", Hex("#c89a52"), 0.4f), Flat("th_hair3", Hex("#8a8a92"), 0.4f), Flat("th_hair4", Hex("#14101a"), 0.4f) };
        public Material[] cloth =
        {
            Fabric("th_cl0", "#f98bb0", 0.4f), Fabric("th_cl1", "#a8a9fc", 0.4f), Fabric("th_cl2", "#ffd23a", 0.4f), Fabric("th_cl3", "#7fd0b8", 0.4f),
            Fabric("th_cl4", "#f4e6c8", 0.4f), Fabric("th_cl5", "#ff8a5b", 0.4f), Fabric("th_cl6", "#4a62d8", 0.4f),
        };
        public Material[] leaves = { PbrT("th_leaf_a", "leaves", "#5a9a50", 1.4f, 1.4f, 0.45f), PbrT("th_leaf_b", "leaves", "#3e7a3e", 1.4f, 1.4f, 0.45f), PbrT("th_leaf_c", "leaves", "#7ab058", 1.4f, 1.4f, 0.45f) };
        public Material[] facades =
        {
            FacadeMat("th_f1", "#684058", "#d8b8c0", "#2a2848", "#ffc070", 0.30f, 41, 1.3f, 0.1f),
            FacadeMat("th_f2", "#846070", "#f0dcd8", "#303858", "#ffb860", 0.26f, 43, 1.25f),
            FacadeMat("th_f3", "#58486e", "#b4aacc", "#262848", "#ffc880", 0.34f, 45, 1.35f),
            FacadeMat("th_f4", "#8e6a5c", "#fff0dc", "#343c5c", "#ffa850", 0.22f, 47, 1.2f),
            FacadeMat("th_f5", "#4c3850", "#c0a0b8", "#24223e", "#ff9a48", 0.30f, 49, 1.3f),
        };
    }

    // ---------- ground ----------

    static void MakeGround(Transform hero, Mats m, Texture2D carpetTex)
    {
        var g = new Grp(Place, "Ground", hero) { Lm = 0.35f };
        g.Box(m.asphaltFar, new Vector3(0, -0.5f, 0), new Vector3(300f, 0.9f, 300f), 0f);              // everything, top at -0.05
        g.Span(m.cobble, -48f, 48f, -0.3f, 0.0f, -16.6f, -7.0f, 0.02f);                                // the plaza and the street's cobbles
        g.Span(m.kerb, -48f, 48f, -0.3f, 0.12f, -17.0f, -16.6f, 0.04f);
        g.Span(m.road, -60f, 60f, -0.3f, -0.04f, -26.0f, -17.0f, 0f);                                  // the road along the south edge
        g.Span(m.kerb, -60f, 60f, -0.3f, 0.12f, -26.4f, -26.0f, 0.04f);
        for (int i = 0; i < 30; i++) { float x = -52f + i * 3.6f; g.Box(m.paint, new Vector3(x, -0.03f, -21.5f), new Vector3(1.6f, 0.02f, 0.16f), 0f); }
        // the hall's floor: dark wood with the diamond carpet over it, a gold border
        g.Span(m.wood, -14.5f, 14.5f, -0.1f, 0.02f, -7.0f, 15.7f, 0.01f);
        var carpet = carpetTex != null ? Tex("th_carpet", carpetTex, Color.white, 3.0f, 0.35f) : m.runner;
        g.Span(carpet, -14.3f, 14.3f, 0.0f, 0.045f, -6.9f, 15.6f, 0.01f);
        foreach (float x in new[] { -14.3f, 14.3f }) g.Span(m.gold, x - 0.1f, x + 0.1f, 0.0f, 0.06f, -6.9f, 15.6f, 0.01f);
        // the red runner out front with gold edges
        g.Box(m.runner, new Vector3(0, 0.03f, -10.4f), new Vector3(3.4f, 0.05f, 7.4f), 0.02f);
        foreach (float x in new[] { -1.72f, 1.72f }) g.Box(m.gold, new Vector3(x, 0.045f, -10.4f), new Vector3(0.07f, 0.05f, 7.4f), 0.015f);
        // two paving medallions of concentric stone rings in the plaza, and gold walk-of-fame stars beside the runner
        foreach (float sx in new[] { -1f, 1f })
        {
            var c = new Vector3(sx * 6.8f, 0f, -11.8f);
            g.Cyl(m.kerb, c + Vector3.up * 0.010f, 2.5f, 0.03f, 44, 0f);
            g.Cyl(m.road, c + Vector3.up * 0.016f, 2.2f, 0.03f, 44, 0f);
            g.Cyl(m.kerb, c + Vector3.up * 0.022f, 1.75f, 0.03f, 44, 0f);
            g.Cyl(m.gold, c + Vector3.up * 0.028f, 1.45f, 0.03f, 44, 0f);
            g.Cyl(m.redDeep, c + Vector3.up * 0.034f, 1.35f, 0.03f, 44, 0f);
        }
        // street furniture on the cobbles: drains and manholes
        foreach (var p in new[] { new Vector3(-9f, 0, -15.6f), new Vector3(7f, 0, -15.8f), new Vector3(-3.5f, 0, -18.4f), new Vector3(10f, 0, -23.5f) })
        {
            g.Cyl(m.metalDark, p + Vector3.up * -0.01f, 0.46f, 0.05f, 22, 0.01f);
            g.Cyl(m.kerb, p + Vector3.up * -0.005f, 0.34f, 0.05f, 22, 0.01f);
        }
        g.Flush();
        // walk-of-fame stars
        var starMesh = AssetDatabase.LoadAssetAtPath<Mesh>(WorldArtBuilder.MeshDir + "/MarkerStar.asset");
        if (starMesh != null)
        {
            var sg = new GameObject("WalkOfFame12").transform; sg.SetParent(hero, false);
            int k = 0;
            foreach (float sx in new[] { -1f, 1f })
                foreach (float z in new[] { -12.8f, -11.2f, -9.6f, -8.2f })
                {
                    var o = Slice12Kit.Object3D("Star" + k++, sg, starMesh, new[] { m.gold }, false, false);
                    o.transform.position = new Vector3(sx * 2.75f, 0.012f, z); o.transform.rotation = Quaternion.Euler(90f, k * 23f, 0f); o.transform.localScale = new Vector3(0.75f, 0.75f, 0.03f);
                }
        }
    }

    // ---------- the plaza: lamps' strings, the popcorn, the topiary, the car, the trees in tubs ----------

    static void MakePlazaDetail(Transform hero, Mats m, List<(string name, Vector3 pos, float yaw, float scale)> taken, List<(string name, Vector3 pos, float yaw, float scale)> trees, Transform world)
    {
        var s = new Grp(Place, "Strings", hero) { Lightmapped = false, Shadows = false };
        void S(float x0, float y0, float z0, float x1, float y1, float z1, float sag) { StringBulbs(s, m.wire, m.bulbSmall, new Vector3(x0, y0, z0), new Vector3(x1, y1, z1), sag, 0.6f, 0.06f, null); }
        S(-6.4f, 4.1f, -9.6f, -2.2f, 4.5f, -7.5f, 0.7f); S(6.4f, 4.1f, -9.6f, 2.2f, 4.5f, -7.5f, 0.7f); S(-6.4f, 4.1f, -9.6f, 6.4f, 4.1f, -9.6f, 1.0f);
        S(-12.2f, 4.1f, -12.4f, -6.4f, 4.1f, -9.6f, 0.8f); S(12.2f, 4.1f, -12.4f, 6.4f, 4.1f, -9.6f, 0.8f);
        s.Flush();
        var g = new Grp(Place, "PlazaDetail", hero) { Lm = 0.4f };
        // popcorn heaped in the cart's glass case
        var rng = new System.Random(4);
        for (int i = 0; i < 46; i++)
            g.Ball(m.popcorn, new Vector3(8.4f + ((float)rng.NextDouble() - 0.5f) * 1.1f, 1.18f + (float)rng.NextDouble() * 0.3f, -8.4f + ((float)rng.NextDouble() - 0.5f) * 0.6f), new Vector3(0.13f, 0.12f, 0.13f), 6);
        // the parked car and the trees in tubs
        // 12.3 polish (POLB): the parked car and each tree in its tub are objects of their own (Fade12_, probe-lit) so the camera fades the one in front of her
        int carN = 0;
        foreach (var t in taken)
        {
            var cg = new Grp(Place, "Fade12_Car_" + (++carN).ToString("00"), hero) { Lightmapped = false };
            Car(cg, m.sedan, m.carGlass, m.tyre, m.kerb, m.carHead, m.carTail, t.pos, t.yaw, 4.1f, 1.8f);
            cg.Flush();
        }
        var rng2 = new System.Random(9);
        int treeN = 0;
        foreach (var t in trees)
        {
            var tg = new Grp(Place, "Fade12_Topiary_" + (++treeN).ToString("00"), hero) { Lightmapped = false };
            tg.Cyl(m.wood, t.pos + Vector3.up * 0.3f, 0.55f, 0.6f, 14, 0.05f);
            tg.Cyl(m.metalDark, t.pos + Vector3.up * 0.6f, 0.58f, 0.08f, 14, 0.02f);
            tg.Cyl(m.wood, t.pos + Vector3.up * 1.3f, 0.09f, 1.4f, 8, 0.02f);
            Shrub(tg, m.leaves, t.pos + Vector3.up * 1.7f, 2.6f, rng2);
            tg.Flush();
        }
        // along the kerb, beyond the walking area: bollards, benches, planters, two cars on the road
        for (int i = 0; i < 17; i++) { float x = -24f + i * 3f; if (Mathf.Abs(x) < 2.6f) continue; g.Cyl(m.metalDark, new Vector3(x, 0.4f, -16.1f), 0.1f, 0.8f, 10, 0.02f); g.Ball(m.gold, new Vector3(x, 0.83f, -16.1f), new Vector3(0.22f, 0.2f, 0.22f), 8); }
        foreach (float x in new[] { -8.5f, 8.5f }) Bench(g, m.wood, m.metalDark, new Vector3(x, 0, -15.0f), 0f, 1.8f);
        var rngP = new System.Random(23);
        // 12.3 polish (POLB, advisor 07:40 point 7): the two planters nearest the runner sat in the camera's foreground and hid the carpet's edges: moved out to x 6.2 and lowered
        foreach (float x in new[] { -4.6f, 4.6f, -13.5f, 14.0f })
        {
            bool inner = Mathf.Abs(x) < 5f;
            float px = inner ? Mathf.Sign(x) * 6.2f : x, ph = inner ? 0.36f : 0.5f, ps = inner ? 0.75f : 1.1f;
            Planter(g, m.kerb, m.metalDark, new Vector3(px, 0, -15.0f), 1.8f, 0.8f, ph); Shrub(g, m.leaves, new Vector3(px, ph - 0.05f, -15.0f), ps, rngP, null);
        }
        Car(g, m.sedan, m.carGlass, m.tyre, m.kerb, m.carHead, m.carTail, new Vector3(-10f, 0, -19.4f), 90f, 4.1f, 1.8f);
        Car(g, m.sedan, m.carGlass, m.tyre, m.kerb, m.carHead, m.carTail, new Vector3(5f, 0, -23.6f), -90f, 4.1f, 1.8f);
        // lamps' baked light
        foreach (var p in new[] { new Vector3(-6.4f, 4.15f, -9.6f), new Vector3(6.4f, 4.15f, -9.6f), new Vector3(-12.2f, 4.15f, -12.4f), new Vector3(12.2f, 4.15f, -12.4f) }) L(p, new Color(1f, 0.8f, 0.5f), 9f, 10f);
        L(new Vector3(0, 3.8f, -9.5f), Warm, 8f, 11f); L(new Vector3(-8.6f, 2.0f, -10.8f), Warm, 4f, 6f); L(new Vector3(8.4f, 2.2f, -8.4f), Warm, 4f, 6f);
        g.Flush();
    }

    // ---------- the palace front: title lettering, marquee bulbs ----------

    static void MakePalaceDetail(Transform hero, Mats m)
    {
        const float z = -7f;
        var g = new Grp(Place, "Marquee", hero) { Lightmapped = false, Shadows = false };
        void B(float x, float y, float zz, float r = 0.1f) { g.Ball(m.bulb, new Vector3(x, y, zz), new Vector3(r * 2f, r * 2.2f, r * 2f), 8); }
        for (float x = -4.75f; x <= 4.76f; x += 0.5f) { B(x, 6.95f, z - 0.98f); B(x, 4.85f, z - 0.98f); }
        for (float y = 5.2f; y <= 6.7f; y += 0.4f) { B(-4.75f, y, z - 0.98f); B(4.75f, y, z - 0.98f); }
        for (float x = -5.1f; x <= 5.11f; x += 0.55f) B(x, 4.25f, z - 3.18f, 0.11f);
        for (float zz = -0.4f; zz > -3.1f; zz -= 0.55f) { B(-5.2f, 4.25f, z + zz, 0.11f); B(5.2f, 4.25f, z + zz, 0.11f); }
        g.Flush();
        var ink = Hex("#7d1230");
        SignText(hero, "MOONLIGHT", new Vector3(-2.75f, 6.2f, z - 1.02f), 0f, new Vector2(3.5f, 0.55f), ink);
        SignText(hero, "REVUE", new Vector3(2.75f, 6.2f, z - 1.02f), 0f, new Vector2(2.4f, 0.75f), ink);
        SignText(hero, "TONIGHT", new Vector3(-2.75f, 5.55f, z - 1.02f), 0f, new Vector2(2.0f, 0.34f), ink);
        SignText(hero, "ONE NIGHT ONLY", new Vector3(2.75f, 5.45f, z - 1.02f), 0f, new Vector2(3.3f, 0.3f), ink);
        foreach (float x in new[] { -4f, -1.5f, 1.5f, 4f }) L(new Vector3(x, 5.9f, z - 1.6f), new Color(1f, 0.82f, 0.55f), 7f, 8f);
        L(new Vector3(0, 4.0f, z - 2.4f), Warm, 9f, 9f);
    }

    // ---------- the hall: seats, audience, chandeliers, footlights ----------

    static void MakeHallDetail(Transform hero, Mats m)
    {
        var g = new Grp(Place, "Seats", hero) { Lm = 0.5f };
        var people = new Grp(Place, "Audience", hero) { Lightmapped = false, Shadows = true };
        var rng = new System.Random(21);
        var spots = new List<Vector3>();
        foreach (float s in new[] { -1f, 1f })
            for (int row = 0; row < 7; row++)
            {
                float z = 1.0f + row * 1.1f;
                for (int c = 0; c < 6; c++)
                {
                    float x = s * (8.9f + c * 0.78f);
                    g.Box(m.seatRed, new Vector3(x, 0.28f, z), new Vector3(0.68f, 0.34f, 0.6f), 0.1f);
                    g.Box(m.seatBack, new Vector3(x, 0.78f, z - 0.3f), new Vector3(0.66f, 0.82f, 0.14f), 0.08f);
                    g.Box(m.metalDark, new Vector3(x - 0.34f, 0.4f, z), new Vector3(0.05f, 0.4f, 0.55f), 0.02f);
                    if (c == 5) g.Box(m.metalDark, new Vector3(x + 0.34f, 0.4f, z), new Vector3(0.05f, 0.4f, 0.55f), 0.02f);
                    if (rng.NextDouble() < 0.72) spots.Add(new Vector3(x, 0.2f, z + 0.02f));
                }
            }
        g.Flush();
        var rp = new System.Random(5);
        foreach (var p in spots) Person(people, m, p, 0f, 0.85f, 0.45f, rp);
        var bSpots = new List<(Vector3, float)>();
        for (int tier = 0; tier < 2; tier++)
        {
            float y = tier == 0 ? 4.4f : 7.5f;
            foreach (float s in new[] { -1f, 1f })
                for (int b = 0; b < 5; b++)
                {
                    float z = -3.5f + b * 3.9f;
                    for (int k = 0; k < 3; k++) bSpots.Add((new Vector3(s * 13.1f, y + 0.18f, z - 1.0f + k * 1.0f), s > 0 ? -90f : 90f));
                }
        }
        var rb = new System.Random(9);
        foreach (var b in bSpots) Person(people, m, b.Item1, b.Item2, 0.85f, 0f, rb);
        people.Flush();

        // chandeliers
        var ch = new Grp(Place, "Chandeliers", hero) { Lightmapped = false, Shadows = false };
        foreach (var at in new[] { new Vector3(0, 8.4f, -2.6f), new Vector3(0, 8.8f, 3.0f) })
        {
            ch.Rod(m.gold, at + Vector3.up * 3.2f, at + Vector3.up * 0.1f, 0.025f, 6);
            ch.Cyl(m.gold, at + Vector3.up * 0.1f, 0.2f, 0.1f, 14, 0.03f);
            ch.Cyl(m.gold, at, 0.95f, 0.07f, 28, 0.02f);
            ch.Cyl(m.gold, at + Vector3.down * 0.35f, 0.55f, 0.06f, 22, 0.02f);
            for (int i = 0; i < 6; i++) { float a = i / 6f * Mathf.PI * 2f; ch.Rod(m.gold, at + Vector3.up * 0.1f, at + new Vector3(Mathf.Cos(a) * 0.95f, 0, Mathf.Sin(a) * 0.95f), 0.02f, 5); }
            for (int i = 0; i < 12; i++) { float a = i / 12f * Mathf.PI * 2f; var p = at + new Vector3(Mathf.Cos(a) * 0.93f, 0.12f, Mathf.Sin(a) * 0.93f); ch.Cyl(m.gold, p + Vector3.down * 0.05f, 0.05f, 0.1f, 8, 0.01f); ch.Ball(m.bulb, p + Vector3.up * 0.1f, new Vector3(0.1f, 0.2f, 0.1f), 8); }
            for (int i = 0; i < 6; i++) { float a = i / 6f * Mathf.PI * 2f + 0.3f; ch.Ball(m.bulb, at + new Vector3(Mathf.Cos(a) * 0.55f, -0.25f, Mathf.Sin(a) * 0.55f), new Vector3(0.09f, 0.18f, 0.09f), 8); }
            for (int i = 0; i < 20; i++) { float a = i / 20f * Mathf.PI * 2f; ch.Lathe(m.crystal, at + new Vector3(Mathf.Cos(a) * 0.95f, -0.12f - (i % 2) * 0.1f, Mathf.Sin(a) * 0.95f), new[] { new Vector2(0, 0), new Vector2(0.05f, -0.05f), new Vector2(0.03f, -0.2f), new Vector2(0, -0.3f) }, 6); }
            ch.Lathe(m.crystal, at + Vector3.down * 0.4f, new[] { new Vector2(0, 0), new Vector2(0.14f, -0.12f), new Vector2(0.07f, -0.5f), new Vector2(0, -0.7f) }, 8);
            L(at + Vector3.down * 0.2f, new Color(1f, 0.8f, 0.52f), 14f, 15f);
        }
        ch.Flush();
        // sconce light
        for (int i = 0; i < 8; i++) { float z = -5.5f + i * 3.0f + 1.5f; foreach (float s in new[] { -1f, 1f }) L(new Vector3(s * 13.7f, 3.4f, z), Warm, 3.5f, 6.5f); }
    }

    static void Person(Grp g, Mats m, Vector3 p, float yaw, float scale, float sit, System.Random rng)
    {
        float s = scale * (0.9f + (float)rng.NextDouble() * 0.25f);
        var q = Quaternion.Euler(0, yaw, 0);
        var cloth = m.cloth[rng.Next(m.cloth.Length)];
        var skin = new[] { m.skin0, m.skin1, m.skin2, m.skin3 }[rng.Next(4)];
        var hair = m.hair[rng.Next(m.hair.Length)];
        float k = 1f - sit * 0.4f;
        g.Cyl(cloth, p + q * new Vector3(0, 0.62f * s * k, 0.02f), 0.2f * s, 0.55f * s * (1f - sit * 0.5f), 10, 0.08f * s);            // torso
        g.Ball(skin, p + q * new Vector3(0, 1.04f * s * k, 0.03f), new Vector3(0.3f * s, 0.34f * s, 0.3f * s), 10);                       // head
        g.Ball(hair, p + q * new Vector3(0, 1.1f * s * k, -0.02f), new Vector3(0.33f * s, 0.3f * s, 0.34f * s), 10);                      // hair
        g.Ball(cloth, p + q * new Vector3(-0.22f * s, 0.7f * s * k, 0.05f), new Vector3(0.12f * s, 0.3f * s, 0.12f * s), 6);              // arms
        g.Ball(cloth, p + q * new Vector3(0.22f * s, 0.7f * s * k, 0.05f), new Vector3(0.12f * s, 0.3f * s, 0.12f * s), 6);
    }

    // ---------- the stage: footlights, tassels ----------

    static void MakeStageDetail(Transform hero, Mats m)
    {
        var g = new Grp(Place, "StageDetail", hero) { Lightmapped = false, Shadows = false };
        for (float x = -6.2f; x <= 6.21f; x += 0.45f) g.Ball(m.footlight, new Vector3(x, 0.65f, 10.35f), new Vector3(0.14f, 0.15f, 0.14f), 8);
        for (int i = 0; i < 14; i++)
        {
            Vector3 at = new Vector3(-6.0f + i, 6.7f, 9.72f);
            g.Lathe(m.gold, at, new[] { new Vector2(0, 0), new Vector2(0.07f, -0.03f), new Vector2(0.04f, -0.12f), new Vector2(0, -0.2f) }, 8);
        }
        foreach (float s in new[] { -1f, 1f })
            g.Lathe(m.gold, new Vector3(s * 5.3f, 2.15f, 9.7f), new[] { new Vector2(0, 0.35f), new Vector2(0.08f, 0.3f), new Vector2(0.06f, 0.05f), new Vector2(0.1f, -0.05f), new Vector2(0, -0.15f) }, 8);
        g.Flush();
        foreach (float x in new[] { -5f, -2.5f, 0f, 2.5f, 5f }) L(new Vector3(x, 0.9f, 10.2f), new Color(1f, 0.62f, 0.3f), 4.5f, 6f);
        var lens = new[] { new Color(1f, 0.3f, 0.7f), new Color(1f, 0.85f, 0.4f), new Color(0.4f, 0.5f, 1f), new Color(1f, 0.85f, 0.4f), new Color(1f, 0.3f, 0.7f), new Color(0.4f, 0.5f, 1f) };
        for (int i = 0; i < 6; i++) L(new Vector3(-5f + i * 2f, 6.4f, 11.0f), lens[i], 7f, 9f);
        L(new Vector3(0, 3f, 14f), new Color(1f, 0.8f, 0.5f), 10f, 12f);
    }


    // ---------- the hall's back wall: gold-framed lit niches between pilasters, a cornice ----------

    static void MakeBackWall(Transform hero, Mats m)
    {
        var g = new Grp(Place, "BackWall", hero) { Lm = 0.4f };
        var niche = Flat("th_niche", Hex("#ffb870"), 0.6f, 0f, new Color(1.1f, 0.62f, 0.3f));
        var plumLight = PbrT("th_plum_light", "linen", "#5a2c6a", 1f, 0.8f, 0.5f);
        const float zf = 15.62f;
        g.Box(m.gold, new Vector3(0, 14.7f, zf), new Vector3(29.4f, 0.5f, 0.7f), 0.08f);
        g.Box(m.cream, new Vector3(0, 14.2f, zf), new Vector3(29.4f, 0.4f, 0.5f), 0.06f);
        g.Box(m.cream, new Vector3(0, 0.5f, zf), new Vector3(29.4f, 1.0f, 0.4f), 0.05f);
        for (int i = 0; i < 7; i++)
        {
            float x = -12f + i * 4f;
            g.Box(m.cream, new Vector3(x, 7.4f, zf - 0.05f), new Vector3(0.5f, 13.2f, 0.5f), 0.07f);                       // pilaster
            g.Box(m.gold, new Vector3(x, 14.0f, zf - 0.1f), new Vector3(0.8f, 0.3f, 0.7f), 0.06f);
        }
        for (int i = 0; i < 6; i++)
        {
            float x = -10f + i * 4f;
            g.Box(m.gold, new Vector3(x, 8.8f, zf - 0.02f), new Vector3(2.5f, 5.2f, 0.2f), 0.05f);
            g.Cyl(m.gold, new Vector3(x, 11.4f, zf - 0.02f), 1.25f, 0.2f, 22, 0.04f, new Vector3(90, 0, 0));
            g.Box(plumLight, new Vector3(x, 8.8f, zf - 0.1f), new Vector3(2.0f, 5.0f, 0.1f), 0.03f);
            g.Cyl(plumLight, new Vector3(x, 11.3f, zf - 0.1f), 1.0f, 0.1f, 22, 0.02f, new Vector3(90, 0, 0));
            g.Box(niche, new Vector3(x, 8.0f, zf - 0.17f), new Vector3(1.4f, 3.2f, 0.05f), 0.02f);
            g.Cyl(niche, new Vector3(x, 9.6f, zf - 0.17f), 0.7f, 0.05f, 18, 0.01f, new Vector3(90, 0, 0));
        }
        g.Flush();
        foreach (float x in new[] { -10f, -2f, 6f }) L(new Vector3(x, 8.5f, 14.4f), new Color(1f, 0.7f, 0.4f), 6f, 9f);
    }

    // ---------- the city around ----------

    static void MakeCity(Transform hero, Mats m)
    {
        var near = new Grp(Place, "CityNear", hero) { Lightmapped = true, Lm = 0.3f, Shadows = true };
        var nearT = new Grp(Place, "CityNearTrim", hero) { Lightmapped = true, Lm = 0.3f, Shadows = true };
        var far = new Grp(Place, "CityFar", hero) { Lightmapped = false, Shadows = false };
        var farT = new Grp(Place, "CityFarTrim", hero) { Lightmapped = false, Shadows = false };
        var rng = new System.Random(14);
        var awn = new[] { Fabric("th_awn_a", "#c8343a", 0.45f), Fabric("th_awn_b", "#2f9c97", 0.45f), Fabric("th_awn_c", "#e8b447", 0.45f), Fabric("th_awn_d", "#6a4aa8", 0.45f) };
        var shopGlass = Flat("th_shop_glass", Hex("#ffcf8a"), 0.9f, 0f, new Color(1.4f, 0.9f, 0.45f));
        float b0 = -0.2f;
        // the buildings flanking the plaza: shopfronts on the ground floor facing in
        int idx = 0;
        foreach (float side in new[] { -1f, 1f })
            foreach (float z in new[] { -14.5f, -8.2f })
            {
                float w = 6f, d = 9f, h = 11f + (float)rng.NextDouble() * 5f, cx = side * 21.5f;
                near.Box(m.brickDusk, new Vector3(cx, 1.9f, z), new Vector3(d, 3.8f, w), 0.05f);
                var fac = m.facades[(idx * 2 + 1) % m.facades.Length];
                near.Box(fac, new Vector3(cx, 3.8f + (h - 3.8f) / 2f, z), new Vector3(d, h - 3.8f, w), 0.05f);
                nearT.Box(m.trim, new Vector3(cx, h + 0.2f, z), new Vector3(d + 0.5f, 0.4f, w + 0.5f), 0.1f);
                nearT.Box(m.trim, new Vector3(cx, 3.85f, z), new Vector3(d + 0.2f, 0.25f, w + 0.2f), 0.07f);
                float fx = cx - side * (d / 2f);          // the plaza-facing wall
                // shop window, door, awning
                nearT.Box(shopGlass, new Vector3(fx - side * 0.02f, 1.7f, z - 0.9f), new Vector3(0.1f, 2.0f, 2.6f), 0f);
                nearT.Box(m.trim, new Vector3(fx - side * 0.08f, 2.75f, z - 0.9f), new Vector3(0.2f, 0.15f, 2.9f), 0.04f);
                nearT.Box(m.trim, new Vector3(fx - side * 0.08f, 0.6f, z - 0.9f), new Vector3(0.2f, 0.9f, 2.9f), 0.04f);
                nearT.Box(m.metalDark, new Vector3(fx - side * 0.04f, 1.2f, z + 1.7f), new Vector3(0.14f, 2.4f, 1.1f), 0.04f);
                Awning(nearT, awn[idx % awn.Length], m.metalDark, new Vector3(fx - side * 0.1f, 3.2f, z), side > 0 ? 270f : 90f, w - 0.3f, 1.4f, 0.5f);
                L(new Vector3(fx - side * 0.8f, 1.8f, z - 0.9f), Hex("#ffcf8a"), 5f, 7f);
                idx++;
            }
        // the tall city behind: north of the hall, both sides, and beyond the road
        for (int i = 0; i < 9; i++)
        {
            float x = -36f + i * 9f, z = 24f + (float)rng.NextDouble() * 6f, top = 18f + (float)rng.NextDouble() * 18f;
            Tower(far, farT, new Vector3(x, b0, z), 8.5f, top, 9f, m.facades[rng.Next(m.facades.Length)], m.trim, m.roofTar, m.metalDark, m.tank, m.beacon, rng, true, 0f, 0f);
        }
        for (int i = 0; i < 6; i++)
        {
            float z = -2f + i * 8f;
            Tower(far, farT, new Vector3(-27f - (float)rng.NextDouble() * 2f, b0, z), 9f, 16f + (float)rng.NextDouble() * 16f, 8f, m.facades[rng.Next(m.facades.Length)], m.trim, m.roofTar, m.metalDark, m.tank, m.beacon, rng, true, 90f, 0f);
            Tower(far, farT, new Vector3(27f + (float)rng.NextDouble() * 2f, b0, z), 9f, 16f + (float)rng.NextDouble() * 16f, 8f, m.facades[rng.Next(m.facades.Length)], m.trim, m.roofTar, m.metalDark, m.tank, m.beacon, rng, true, 270f, 0f);
        }
        for (int i = 0; i < 12; i++)
        {
            float x = -80f + i * 14.5f + ((float)rng.NextDouble() - 0.5f) * 4f, z = 52f + (float)rng.NextDouble() * 24f;
            Tower(far, farT, new Vector3(x, b0, z), 12f, 22f + (float)rng.NextDouble() * 34f, 12f, m.facades[rng.Next(m.facades.Length)], m.trim, m.roofTar, m.metalDark, m.tank, m.beacon, rng, i % 2 == 0, 0f, 0f);
        }
        for (int i = 0; i < 9; i++) Tower(far, farT, new Vector3(-48f + i * 12f, b0, -34f), 11f, 10f + (float)rng.NextDouble() * 12f, 11f, m.facades[rng.Next(m.facades.Length)], m.trim, m.roofTar, m.metalDark, m.tank, m.beacon, rng, false, 180f, 0f);
        for (int i = 0; i < 4; i++)
        {
            Tower(far, farT, new Vector3(-50f - (float)rng.NextDouble() * 10f, b0, -26f + i * 22f), 13f, 20f + (float)rng.NextDouble() * 20f, 13f, m.facades[rng.Next(m.facades.Length)], m.trim, m.roofTar, m.metalDark, m.tank, m.beacon, rng, true, 90f, 0f);
            Tower(far, farT, new Vector3(50f + (float)rng.NextDouble() * 10f, b0, -26f + i * 22f), 13f, 20f + (float)rng.NextDouble() * 20f, 13f, m.facades[rng.Next(m.facades.Length)], m.trim, m.roofTar, m.metalDark, m.tank, m.beacon, rng, true, 270f, 0f);
        }
        foreach (var gp in new[] { near, nearT, far, farT }) gp.Flush();
    }

    // ---------- editor stills ----------

    static void Shots12()
    {
        string outDir = Arg("-previewOut") ?? "Temp/v12b_theater";
        Shots(ScenePath, "theater", outDir,
            new[] { ("spawn", new Vector3(0, 0, -11.5f)), ("foyer", new Vector3(-4.2f, 0, -5f)), ("hall", new Vector3(0, 0, 4f)), ("stage", new Vector3(0, 0, 9f)), ("exit", new Vector3(10f, 0, -11f)) },
            new[] { ("overview", new Vector3(0, 34, -40), new Vector3(33, 0, 0), 40f), ("hallwide", new Vector3(0, 12f, -6f), new Vector3(16, 0, 0), 62f) });
    }
}
