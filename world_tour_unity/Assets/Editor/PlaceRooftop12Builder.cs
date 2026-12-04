// Phase 12.3 (V12B): Place_Rooftop12.unity, the rooftop party in the new look. A COPY of the live Place_Rooftop.unity (the gameplay contract, crew spots, stage, exit, blockers and
// the Star stay exactly as they are); the old primitive-built look is converted (V12B.Convert: rounded forms, PBR materials), the lounge furniture, the water tower and the whole
// skyline are rebuilt, and the light is a baked sunset (HDRI sky, warm Mixed sun, baked lanterns and string lights, probes, one reflection probe, ACES post).
//
//   Unity.exe -batchmode -projectPath world_tour_unity -buildTarget WebGL -executeMethod PlaceRooftop12Builder.CreateAll [-thenPreview -previewOut <dir>]   (needs a GPU for the bake)
//   ... -executeMethod PlaceRooftop12Builder.CreateNoBake      (scene only)
//   ... -executeMethod PlaceRooftop12Builder.Preview -previewOut <dir>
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

public static class PlaceRooftop12Builder
{
    public const string Source = "Assets/World/Scenes/Place_Rooftop.unity";
    public const string ScenePath = "Assets/World/Scenes/Place_Rooftop12.unity";
    const string Place = "rooftop";

    public static void CreateAll() { Run("PlaceRooftop12Builder.CreateAll", () => { Build(true); if (Flag("-thenPreview")) Shots12(); }); }
    public static void CreateNoBake() { Run("PlaceRooftop12Builder.CreateNoBake", () => { Build(false); if (Flag("-thenPreview")) Shots12(); }); }
    public static void Preview() { Run("PlaceRooftop12Builder.Preview", Shots12); }

    static Transform RootOf(string name)
    {
        foreach (var g in SceneManager.GetActiveScene().GetRootGameObjects()) if (g.name == name) return g.transform;
        throw new Exception("no root " + name);
    }

    static void Build(bool bake)
    {
        ResetMaterials();
        if (File.Exists(ScenePath)) AssetDatabase.DeleteAsset(ScenePath);
        if (AssetDatabase.IsValidFolder("Assets/World/Scenes/Place_Rooftop12")) AssetDatabase.DeleteAsset("Assets/World/Scenes/Place_Rooftop12");
        if (!AssetDatabase.CopyAsset(Source, ScenePath)) throw new Exception("could not copy " + Source);
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        Transform world = RootOf("World");
        var hero = new GameObject("Rooftop12").transform;

        // ---- what the old look had that is rebuilt here ----
        foreach (var g in scene.GetRootGameObjects()) if (g.name == "SunDisc") UnityEngine.Object.DestroyImmediate(g);
        var lounge = TakeAway(world, "Couch", "Armchair", "LowTable", "Lamp", "Cactus");
        var tower = TakeAway(world, "WaterTower");
        var bushes = TakeAway(world, "PlanterBush");
        V12Pol.KayProps(world, hero, Place);   // 12.3 polish (POLB): the KayKit dumpster, bin, hydrant and crates in the new look
        foreach (var t in world.GetComponentsInChildren<Transform>(true).Where(x => x.name == "StringWire" || x.name == "StringBulbs").ToList()) UnityEngine.Object.DestroyImmediate(t.gameObject);
        var oldSky = world.Find("Skyline");
        if (oldSky != null) ClearChildren(oldSky);

        // ---- materials ----
        var wood = Pbr("rf_wood", "wood", "#c9936a", 2f, 1f, 0.7f);
        var woodDark = Pbr("rf_wood_dark", "wood", "#8a5a3c", 1.5f, 1f, 0.6f);
        var metal = Pbr("rf_metal", "metal", "#8c8f9c", 1f, 0.5f, 0.8f); metal.SetFloat("_Metallic", 0.5f);
        var roofMetal = Pbr("rf_roof_metal", "metal", "#7a6670", 1f, 0.5f, 0.6f);
        var tankMat = Pbr("rf_tank", "plaster2", "#a8644e", 2f, 0.6f, 0.4f);
        var stuccoTrim = Pbr("rf_trim", "plaster", "#f6dcc6", 2f, 0.6f, 0.5f);
        var roofTar = Pbr("rf_roof_tar", "ashlar", "#8e7a80", 3f, 0.6f, 0.3f);
        var shingle = Pbr("rf_shingle", "shingle", "#a45a48", 2.2f, 1.2f, 0.7f);
        var beacon = Flat("rf_beacon", Hex("#ff4a4a"), 0.3f, 0f, new Color(4f, 0.35f, 0.3f));
        var lampGlobe = Flat("rf_globe", Hex("#fff0c8"), 0.5f, 0f, new Color(3.4f, 2.3f, 1.0f));
        var clockLit = Flat("rf_clock_lit", Hex("#fff3d0"), 0.5f, 0f, new Color(1.8f, 1.4f, 0.8f));
        var gold = Pbr("rf_gold", "metal", "#e8c27a", 0.6f, 0.4f, 1f); gold.SetFloat("_Metallic", 0.8f);
        var street = Pbr("rf_street", "asphalt", "#6a5a66", 3f, 1f, 0.6f);
        var tyre = Flat("rf_tyre", Hex("#2a2630"), 0.3f);
        var terracotta = Pbr("rf_terracotta", "plaster2", "#c9744a", 1.5f, 0.8f, 0.5f);
        var soil = Pbr("rf_soil", "leaves", "#4a6a36", 1.2f, 1.2f, 0.3f);
        Material[] facades =
        {
            FacadeMat("rf_f1", "#9a6460", "#e0bba0", "#3a3858", "#ffb560", 0.24f, 3, 1.25f, 0.1f),
            FacadeMat("rf_f2", "#c0a090", "#f2dcc8", "#3e4668", "#ffc070", 0.22f, 5, 1.25f),
            FacadeMat("rf_f3", "#7a7490", "#b4b6cc", "#2a3050", "#ffc880", 0.30f, 7, 1.3f),
            FacadeMat("rf_f4", "#d0aa90", "#fff0dc", "#404868", "#ffb050", 0.20f, 9, 1.2f),
            FacadeMat("rf_f5", "#6a5468", "#c0a8b8", "#2e2c48", "#ffa848", 0.28f, 11, 1.3f),
        };

        // ---- the skyline ----
        MakeSkyline(hero, facades, stuccoTrim, roofTar, roofMetal, tankMat, beacon, clockLit, shingle, street, gold);

        // ---- lounge furniture and the water tower, rebuilt rounded at the old poses ----
        var lights = new List<Vector3>();
        MakeFurniture(hero, lounge, tower, wood, woodDark, metal, roofMetal, tankMat, terracotta, soil, lampGlobe, lights);
        MakeDressing(hero, world, bushes, wood, woodDark, metal, terracotta, soil, lights);
        MakeStrings(hero, lights);
        MakeHut(hero, world, lights);

        // ---- the rest of the old scene (roof, parapet, stage, props, lights): converted ----
        var conv = new Conv(Place, hero);
        conv.Options("Roof", true, 0.5f);
        conv.Options("Stage", true, 0.5f);
        conv.Options("Lounge", true, 0.5f);
        conv.Options("Props", true, 0.5f);
        conv.Options("Lights", false, 0.1f);
        conv.Run(world, t => t.IsChildOf(hero));
        int smooth = SmoothKayKit(world);
        Debug.Log("WT_V12B rooftop converted merged=" + conv.Merged + " inplace=" + conv.InPlace + " swapped=" + conv.Swapped + " left=" + conv.Left + " smoothed=" + smooth + " verts=" + Verts);

        Blobs(BlobMaterial());

        // ---- light ----
        var cube = AssetDatabase.LoadAssetAtPath<Material>("Assets/World/Art12/Materials/t12_sky_sunset.mat").GetTexture("_Tex") as Cubemap;
        var sky = Sky("v12_sky_rooftop", cube, float.Parse(Arg("-skyExp") ?? "1.0", System.Globalization.CultureInfo.InvariantCulture), float.Parse(Arg("-skyRot") ?? "119", System.Globalization.CultureInfo.InvariantCulture), new Color(1f, 0.94f, 0.92f));
        var post = Profile("Rooftop12", 0.25f, 12f, 14f, 12f, 5f, new Vector4(0.84f, 0.86f, 1.16f, 0f), new Vector4(1.12f, 0.98f, 0.86f, 0f), 0.95f, 0.5f, 0.26f, new Color(1f, 0.96f, 0.93f));
        var rig = MakeLighting(new Color(1f, 0.64f, 0.38f), 3.0f, new Vector3(15f, 62f, 0f), 0.9f, sky, new Color(1f, 0.7f, 0.56f), 60f, 330f, post,
            new Bounds(new Vector3(0, 0, 0), new Vector3(28f, 4f, 28f)), new Vector3(0, 3f, 0), new Vector3(34f, 14f, 34f));
        // baked lights at the lanterns and the string lights
        for (int i = 0; i < 7; i++) { float z = -12f + i * 4f; lights.Add(new Vector3(-14.15f, 1.5f, z)); lights.Add(new Vector3(14.15f, 1.5f, z)); }
        foreach (float x in new[] { -10f, -5f, 0f, 5f, 10f }) lights.Add(new Vector3(x, 3.5f, -3.6f));
        foreach (float x in new[] { -9f, -5f }) lights.Add(new Vector3(x, 3.5f, 2.6f));
        foreach (float x in new[] { -8f, -3f, 3f, 8f }) lights.Add(new Vector3(x, 3.5f, -11.6f));
        foreach (var p in new[] { new Vector3(3f, 4.3f, 10f), new Vector3(8f, 4.3f, 10f), new Vector3(5.5f, 4.3f, 12.5f) }) lights.Add(p);
        var lg = new GameObject("BakedLamps12").transform; lg.SetParent(rig.lights, false);
        foreach (var p in lights) Point(lg, p, new Color(1f, 0.72f, 0.42f), 3.2f, 6.5f);
        // 12.3 polish (POLB): the new tour sign at the exit, and the town's fade rule (only Fade12_ objects fade, with twins)
        V12Pol.TourSign(Place);
        V12Pol.FadeModel(scene, Place, Sets, 26f, 20f);   // VEN12D: the long string over the deck (24.8 m) may fade too

        SaveScene(scene, ScenePath);
        if (bake) Bake(rig, Place, scene, ScenePath);
        SaveScene(scene, ScenePath);
        FinishMeshes();   // after the bake and the save: changing a mesh asset before the save would drop the baked lightmap indices of the scene (the town's order too)
        Debug.Log("WT_V12B rooftop build verts=" + Verts + " materials=" + Sets.Count + " lamps=" + lights.Count + " baked=" + bake);
    }

    // ---------- furniture ----------

    static void MakeFurniture(Transform hero, List<(string name, Vector3 pos, float yaw, float scale)> lounge, List<(string name, Vector3 pos, float yaw, float scale)> tower,
        Material wood, Material woodDark, Material metal, Material roofMetal, Material tankMat, Material terracotta, Material soil, Material lampGlobe, List<Vector3> lights)
    {
        var g = new Grp(Place, "Furniture", hero) { Lm = 0.6f };
        var sofas = new[] { ("teal", "#2f9a94"), ("coral", "#ea6a4c"), ("plum", "#a0527a") };
        Material Cloth(int i) { return Fabric("rf_sofa_" + sofas[i].Item1, sofas[i].Item2, 0.5f); }
        Material Cush(int i) { Color c = Hex(sofas[i].Item2); return Fabric("rf_cushion_" + sofas[i].Item1, "#" + ColorUtility.ToHtmlStringRGB(Color.Lerp(c, Color.white, 0.18f)), 0.45f); }
        // which lounge set a piece belongs to (the three LoungeSet groups of the old builder)
        var setPos = new[] { new Vector2(-4.6f, -9.4f), new Vector2(5.2f, -3.4f), new Vector2(-5.8f, 1.2f) };
        int SetOf(Vector3 p) { int best = 0; float bd = 1e9f; for (int i = 0; i < 3; i++) { float d = Vector2.Distance(setPos[i], new Vector2(p.x, p.z)); if (d < bd) { bd = d; best = i; } } return best; }
        var table = Pbr("rf_table", "wood", "#d4a574", 1.5f, 1f, 0.6f);
        var shade = Flat("rf_lampshade", Hex("#ffe6bd"), 0.4f, 0f, new Color(1.3f, 0.95f, 0.5f));
        var cactus = Pbr("rf_cactus", "leaves", "#5f9a58", 1.2f, 1.4f, 0.5f);
        foreach (var l in lounge)
        {
            switch (l.name)
            {
                case "Couch": { int s = SetOf(l.pos); Couch(g, Cloth(s), Cush(s), woodDark, l.pos, l.yaw, 2.4f); break; }
                case "Armchair": { int s = SetOf(l.pos); Armchair(g, Cloth(s), Cush(s), woodDark, l.pos, l.yaw); break; }
                case "LowTable":
                    g.Box(table, l.pos + Vector3.up * 0.5f, new Vector3(1.3f, 0.07f, 0.8f), 0.03f, l.yaw);
                    foreach (float sx in new[] { -1f, 1f }) foreach (float sz in new[] { -1f, 1f })
                        g.Cyl(woodDark, l.pos + Quaternion.Euler(0, l.yaw, 0) * new Vector3(sx * 0.55f, 0.24f, sz * 0.3f), 0.04f, 0.48f, 8, 0.01f);
                    break;
                case "Lamp":
                    g.Cyl(metal, l.pos + Vector3.up * 0.03f, 0.22f, 0.06f, 16, 0.02f);
                    g.Cyl(metal, l.pos + Vector3.up * 0.85f, 0.03f, 1.7f, 8, 0f);
                    g.Cyl(shade, l.pos + Vector3.up * 1.72f, 0.3f, 0.4f, 18, 0.03f);
                    lights.Add(l.pos + Vector3.up * 1.7f);
                    break;
                case "Cactus":
                    g.Cyl(terracotta, l.pos + Vector3.up * 0.2f, 0.26f, 0.4f, 14, 0.04f);
                    g.Cyl(cactus, l.pos + Vector3.up * 0.8f, 0.16f, 0.9f, 12, 0.07f);
                    g.Ball(cactus, l.pos + Vector3.up * 1.25f, new Vector3(0.32f, 0.3f, 0.32f), 10);
                    g.Cyl(cactus, l.pos + new Vector3(0.22f, 0.85f, 0), 0.08f, 0.4f, 10, 0.04f);
                    g.Ball(cactus, l.pos + new Vector3(0.22f, 1.05f, 0), new Vector3(0.17f, 0.16f, 0.17f), 8);
                    break;
            }
        }
        g.Flush();

        // the water tower: four braced legs, a banded tank with a conical roof, a ladder and a small sign lamp
        foreach (var t in tower)
        {
            var wt = new Grp(Place, "Fade12_WaterTower", hero) { Lightmapped = false };   // 12.3 polish (POLB): fades (Fade12_ + bank twins), probe-lit
            Vector3 c = t.pos;
            Quaternion q = Quaternion.Euler(0, t.yaw, 0);
            Vector3 P(float x, float y, float z) { return c + q * new Vector3(x, y, z); }
            var legs = roofMetal; var band = Pbr("rf_tower_band", "metal", "#4a3a3c", 1f, 0.5f, 0.5f);
            var wood2 = Pbr("rf_tower_wood", "wood", "#b07a52", 1.2f, 1f, 0.6f);
            foreach (float sx in new[] { -1f, 1f }) foreach (float sz in new[] { -1f, 1f })
            {
                wt.Rod(legs, P(sx * 1.4f, 0f, sz * 1.4f), P(sx * 1.0f, 5.2f, sz * 1.0f), 0.11f, 8);
                wt.Cyl(legs, P(sx * 1.4f, 0.1f, sz * 1.4f), 0.22f, 0.2f, 10, 0.03f);
            }
            for (int i = 0; i < 2; i++)
            {
                float y = 1.6f + i * 1.9f, k = 1.4f - 0.4f * y / 5.2f;
                wt.Rod(legs, P(-k, y, -k), P(k, y, -k), 0.05f, 6); wt.Rod(legs, P(-k, y, k), P(k, y, k), 0.05f, 6);
                wt.Rod(legs, P(-k, y, -k), P(-k, y, k), 0.05f, 6); wt.Rod(legs, P(k, y, -k), P(k, y, k), 0.05f, 6);
                wt.Rod(legs, P(-k, y, -k), P(k, y + 1.9f, -k), 0.035f, 6); wt.Rod(legs, P(k, y, -k), P(-k, y + 1.9f, -k), 0.035f, 6);
            }
            wt.Cyl(wood2, P(0, 5.25f, 0), 1.7f, 0.18f, 22, 0.05f);                       // platform
            wt.Cyl(wood2, P(0, 7.0f, 0), 1.55f, 3.2f, 24, 0.12f);                          // staves
            for (int i = 0; i < 4; i++) wt.Cyl(band, P(0, 5.7f + i * 0.85f, 0), 1.6f, 0.07f, 24, 0.02f);
            wt.Lathe(shingle2(), P(0, 8.6f, 0), new[] { new Vector2(0, 0), new Vector2(1.85f, 0), new Vector2(1.7f, 0.1f), new Vector2(0.05f, 1.5f), new Vector2(0, 1.55f) }, 24);
            wt.Rod(legs, P(1.7f, 0, -1.9f), P(1.2f, 5.2f, -1.4f), 0.04f, 6);
            wt.Rod(legs, P(2.0f, 0, -1.6f), P(1.5f, 5.2f, -1.1f), 0.04f, 6);
            for (int i = 0; i < 10; i++) { float f = i / 9f; wt.Rod(legs, P(1.7f + 0.3f * f - 0.0f, 0.4f + f * 4.6f, -1.9f + 0.3f * f), P(2.0f - 0.3f * (1 - f) * 0f + 0f, 0.4f + f * 4.6f, -1.6f + 0.3f * f), 0.025f, 5); }
            var go = wt.Flush();
            if (go != null) go.transform.parent.gameObject.AddComponent<Occluder>();
            lights.Add(P(0, 4.0f, -2.2f));
            Material shingle2() { return Pbr("rf_tower_roof", "shingle", "#8a4a3c", 1.6f, 1.2f, 0.7f); }
        }
    }



    // ---------- the access hut (the way out) ----------

    static void MakeHut(Transform hero, Transform world, List<Vector3> lights)
    {
        var hutT = world.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "AccessHut");
        if (hutT == null) return;
        foreach (var n in new[] { "HutBody", "HutRoof", "Door", "DoorFrame", "DoorLamp", "HutWindow" })
        {
            var c = hutT.Find(n);
            if (c != null) UnityEngine.Object.DestroyImmediate(c.gameObject);
        }
        Vector3 o = hutT.position;
        var g = new Grp(Place, "Fade12_Hut", hero) { Lightmapped = false };   // 12.3 polish (POLB): the hut fades when she walks behind it to the exit (probe-lit for its fade twin)
        var siding = PbrT("rf_siding", "siding", "#f3cba6", 2.4f, 1.2f, 0.5f);
        var trim = PbrT("rf_hut_trim", "plaster", "#fff0e0", 2f, 0.6f, 0.5f);
        var roof = PbrT("rf_hut_roof", "plaster2", "#8c4a3a", 3f, 0.6f, 0.4f);
        var door = PbrT("rf_hut_door", "wood", "#5a3a52", 2f, 1f, 0.6f);
        var doorPanel = PbrT("rf_hut_panel", "wood", "#7a4e6e", 2f, 1f, 0.6f);
        var metal = PbrT("rf_hut_metal", "metal", "#8a8c9a", 1f, 0.5f, 0.8f);
        var glass = Flat("rf_hut_glass", Hex("#fff3c4"), 0.8f, 0f, new Color(2.0f, 1.6f, 0.9f));
        var lamp = Flat("rf_hut_lamp", Hex("#fff3c4"), 0.5f, 0f, new Color(2.6f, 2.1f, 1.2f));
        var shutter = PbrT("rf_hut_shutter", "wood", "#2f8f8a", 2f, 1f, 0.6f);
        var leaf = PbrT("rf_hut_leaf", "leaves", "#5a9a50", 1.4f, 1.4f, 0.45f);
        var bloom = Flat("rf_hut_bloom", Hex("#ff8fc1"), 0.3f);
        Vector3 P(float x, float y, float z) { return o + new Vector3(x, y, z); }
        g.Box(siding, P(0, 1.7f, 0), new Vector3(4.4f, 3.4f, 2.8f), 0.05f);
        g.Box(trim, P(0, 0.12f, 0), new Vector3(4.55f, 0.24f, 2.95f), 0.04f);                                  // plinth
        foreach (float sx in new[] { -1f, 1f }) foreach (float sz in new[] { -1f, 1f }) g.Box(trim, P(sx * 2.2f, 1.7f, sz * 1.4f), new Vector3(0.16f, 3.4f, 0.16f), 0.04f);   // corner boards
        g.Box(roof, P(0, 3.55f, 0), new Vector3(4.9f, 0.2f, 3.3f), 0.06f);
        g.Box(trim, P(0, 3.42f, 0), new Vector3(4.6f, 0.12f, 3.0f), 0.04f);
        g.Box(roof, P(0, 3.72f, -1.55f), new Vector3(4.9f, 0.18f, 0.12f), 0.04f);
        g.Cyl(metal, P(-1.4f, 3.95f, 0.5f), 0.28f, 0.5f, 14, 0.04f);                                            // a vent
        g.Cyl(roof, P(-1.4f, 4.25f, 0.5f), 0.36f, 0.08f, 14, 0.02f);
        // the door: frame, panelled leaf, glass, knob, step
        float dz = -1.42f;
        foreach (float sx in new[] { -1f, 1f }) g.Box(trim, P(sx * 0.86f, 1.25f, dz - 0.03f), new Vector3(0.14f, 2.5f, 0.16f), 0.04f);
        g.Box(trim, P(0, 2.55f, dz - 0.03f), new Vector3(1.9f, 0.16f, 0.18f), 0.04f);
        g.Box(door, P(0, 1.15f, dz), new Vector3(1.55f, 2.3f, 0.09f), 0.03f);
        foreach (float py in new[] { 0.5f, 1.55f }) foreach (float px in new[] { -0.36f, 0.36f }) g.Box(doorPanel, P(px, py, dz - 0.05f), new Vector3(0.58f, py < 1f ? 0.7f : 0.45f, 0.03f), 0.015f);
        g.Box(glass, P(0, 1.95f, dz - 0.06f), new Vector3(1.15f, 0.34f, 0.02f), 0f);
        g.Ball(metal, P(0.58f, 1.1f, dz - 0.1f), new Vector3(0.1f, 0.1f, 0.1f), 8);
        g.Box(trim, P(0, 0.1f, dz - 0.4f), new Vector3(2.1f, 0.2f, 0.7f), 0.04f);
        // the window with shutters and a flower box
        float wx = 1.4f;
        g.Box(trim, P(wx, 2.0f, dz - 0.03f), new Vector3(1.0f, 0.9f, 0.1f), 0.03f);
        g.Box(glass, P(wx, 2.0f, dz - 0.09f), new Vector3(0.8f, 0.7f, 0.03f), 0f);
        g.Box(trim, P(wx, 2.0f, dz - 0.11f), new Vector3(0.05f, 0.7f, 0.03f), 0.01f);
        foreach (float sx in new[] { -1f, 1f }) g.Box(shutter, P(wx + sx * 0.72f, 2.0f, dz - 0.05f), new Vector3(0.4f, 0.9f, 0.05f), 0.02f);
        g.Box(trim, P(wx, 1.5f, dz - 0.18f), new Vector3(1.1f, 0.08f, 0.26f), 0.02f);
        g.Box(roof, P(wx, 1.38f, dz - 0.2f), new Vector3(1.0f, 0.2f, 0.22f), 0.03f);
        var rng = new System.Random(3);
        Shrub(g, new[] { leaf }, P(wx, 1.45f, dz - 0.2f), 0.7f, rng, new[] { bloom });
        // a wall lamp over the door, a drain pipe
        g.Rod(metal, P(0, 2.9f, dz - 0.05f), P(0, 2.95f, dz - 0.3f), 0.025f, 6);
        g.Ball(lamp, P(0, 2.85f, dz - 0.38f), new Vector3(0.3f, 0.34f, 0.3f), 10);
        g.Cyl(metal, P(-2.05f, 1.7f, dz - 0.05f), 0.06f, 3.4f, 8, 0.01f);
        g.Flush();
        lights.Add(P(0, 2.7f, dz - 0.8f));
    }

    // ---------- the strings, the shrubs, the cabana ----------

    static void MakeStrings(Transform hero, List<Vector3> lights)
    {
        // VEN12D (close-camera clutter): every string is an object of its own (Fade12_, probe-lit), so the one over her head fades while she walks under it
        var wire = Pbr("rf_wire", "metal", "#2a2430", 1f, 0.5f, 0.4f);
        var bulb = Flat("rf_bulb", Hex("#fff0c8"), 0.6f, 0f, new Color(3.4f, 2.3f, 1.0f));
        int n = 0;
        void S(float x0, float y0, float z0, float x1, float y1, float z1, float sag)
        {
            var g = new Grp(Place, "Fade12_String_" + (++n).ToString("00"), hero) { Lightmapped = false, Shadows = false };
            StringBulbs(g, wire, bulb, new Vector3(x0, y0, z0), new Vector3(x1, y1, z1), sag, 0.75f, 0.07f, null);
            g.Flush();
        }
        S(-12.4f, 3.9f, -3.6f, 12.4f, 3.9f, -3.6f, 1.5f);
        S(-12.4f, 3.9f, 2.6f, -3f, 3.9f, 2.6f, 1.0f);
        S(-12.4f, 3.9f, -3.6f, -12.4f, 3.9f, 2.6f, 0.6f);
        S(12.4f, 3.9f, -3.6f, 12.4f, 3.9f, -11.6f, 1.0f);
        S(-12.4f, 3.9f, -3.6f, -12.4f, 3.9f, -11.6f, 1.0f);
        S(-12.4f, 3.9f, -11.6f, 12.4f, 3.9f, -11.6f, 1.4f);
        S(1.2f, 4.5f, 9.2f, 5.5f, 4.9f, 9.2f, 0.5f); S(5.5f, 4.9f, 9.2f, 9.8f, 4.5f, 9.2f, 0.5f);
        S(1.2f, 4.5f, 9.2f, 1.2f, 4.5f, 13f, 0.4f); S(9.8f, 4.5f, 9.2f, 9.8f, 4.5f, 13f, 0.4f); S(1.2f, 4.5f, 13f, 9.8f, 4.5f, 13f, 0.8f);
        // the east cabana's string
        S(11.5f, 2.7f, -0.5f, 13.7f, 2.7f, -0.5f, 0.3f);
    }

    static void MakeDressing(Transform hero, Transform world, List<(string name, Vector3 pos, float yaw, float scale)> bushes, Material wood, Material woodDark, Material metal, Material terracotta, Material soil, List<Vector3> lights)
    {
        var g = new Grp(Place, "Garden", hero) { Lm = 0.6f };
        var rng = new System.Random(31);
        var leaves = new[] { PbrT("rf_leaf_a", "leaves", "#6aa24f", 1.4f, 1.4f, 0.45f), PbrT("rf_leaf_b", "leaves", "#4e8a3b", 1.4f, 1.4f, 0.45f), PbrT("rf_leaf_c", "leaves", "#8ab85a", 1.4f, 1.4f, 0.45f) };
        var flowers = new[] { Flat("rf_flower_pink", Hex("#ff8fc1"), 0.3f), Flat("rf_flower_yellow", Hex("#ffd23f"), 0.3f), Flat("rf_flower_white", Hex("#fff7f0"), 0.3f) };
        var blocks = world.Find("Blockers");
        foreach (var b in bushes) Shrub(g, leaves, b.pos, 1.5f, rng, flowers);
        // tall potted plants along the parapet
        int potN = 0;
        foreach (var p in new[] { new Vector3(-13.1f, 0, 7.4f), new Vector3(-13.1f, 0, -7.0f), new Vector3(13.2f, 0, -1.6f), new Vector3(-1.4f, 0, 13.0f), new Vector3(13.0f, 0, 9.4f) })
        {
            var gpot = new Grp(Place, "Fade12_Potted_" + (++potN), hero) { Lm = 0.6f };   // 12 (CAM12): its own object, so the follow camera fades the plant that stands between the lens and her
            gpot.Cyl(terracotta, p + Vector3.up * 0.4f, 0.45f, 0.8f, 16, 0.06f);
            Shrub(gpot, leaves, p + Vector3.up * 0.7f, 1.9f, rng, flowers);
            gpot.Flush();
            PlaceKit.Block(blocks, p.x, p.z, 0.6f);
        }
        // the cabana on the east side: a pergola over two poufs, bistro tables beside it
        var cloth = Fabric("rf_cabana", "#f4d6b0", 0.5f);
        var pouf = Fabric("rf_pouf", "#e8704a", 0.45f);
        var pouf2 = Fabric("rf_pouf2", "#2f9a94", 0.45f);
        Pergola(g, woodDark, wood, cloth, new Vector3(12.6f, 0, 0.8f), 0f, 2.2f, 2.6f, 2.4f);
        g.Ball(pouf, new Vector3(12.0f, 0.32f, 0.5f), new Vector3(0.95f, 0.65f, 0.95f), 12);
        g.Ball(pouf2, new Vector3(13.0f, 0.32f, 1.3f), new Vector3(0.95f, 0.65f, 0.95f), 12);
        g.Box(wood, new Vector3(12.6f, 0.25f, -0.7f), new Vector3(1.1f, 0.5f, 0.5f), 0.05f);
        foreach (var p in new[] { new Vector2(11.5f, -0.5f), new Vector2(11.5f, 2.1f) }) PlaceKit.Block(blocks, p.x, p.y, 0.3f);
        PlaceKit.Block(blocks, 12.9f, 0.9f, 0.8f);
        lights.Add(new Vector3(12.6f, 2.3f, 0.8f));
        Bistro(g, wood, metal, pouf, new Vector3(12.2f, 0, 5.2f), 0f);
        PlaceKit.Block(blocks, 12.2f, 5.2f, 0.8f);
        Bistro(g, wood, metal, pouf2, new Vector3(-12.2f, 0, -8.8f), 90f);
        PlaceKit.Block(blocks, -12.2f, -8.8f, 0.8f);
        g.Flush();
    }

    // ---------- the skyline ----------

    static void MakeSkyline(Transform hero, Material[] facades, Material trim, Material roofTar, Material metal, Material tank, Material beacon, Material clockLit, Material shingle, Material street, Material gold)
    {
        var far = new Grp(Place, "SkylineFar", hero) { Lightmapped = false, Shadows = false };
        var farTrim = new Grp(Place, "SkylineFarTrim", hero) { Lightmapped = false, Shadows = false };
        var nearW = new Grp(Place, "SkylineNear", hero) { Lightmapped = false, Shadows = true };
        var nearTrim = new Grp(Place, "SkylineNearTrim", hero) { Lightmapped = false, Shadows = true };
        var rng = new System.Random(12);
        float base0 = -40f;
        // the canyon floor far below, so nothing is a void between the roofs (fog melts it)
        far.Box(street, new Vector3(0, base0 - 0.5f, 20f), new Vector3(520f, 1f, 460f), 0f);
        // the neighbouring roofs on both sides, a little lower than this one: flat roofs with parapets, tanks and boxes
        for (int i = 0; i < 8; i++)
        {
            float z = -45f + i * 15f;
            for (int s = -1; s <= 1; s += 2)
            {
                float top = -3f - (float)rng.NextDouble() * 5f;
                float w = 13f, d = 12.5f, x = s * (27.5f + (float)rng.NextDouble() * 2.5f);
                Tower(nearW, nearTrim, new Vector3(x, base0, z), w, top - base0, d, facades[(i * 2 + (s > 0 ? 1 : 0)) % facades.Length], trim, roofTar, metal, tank, beacon, rng, true, 0f, 0.05f);
            }
        }
        // the main skyline: a near row (below and around the horizon) and a far row of tall towers in the haze
        for (int i = 0; i < 11; i++)
        {
            float x = -66f + i * 13.2f + ((float)rng.NextDouble() - 0.5f) * 3f, z = 34f + (float)rng.NextDouble() * 10f;
            float top = -2f + (float)rng.NextDouble() * 13f, w = 9f + (float)rng.NextDouble() * 6f, d = 9f + (float)rng.NextDouble() * 5f;
            Tower(nearW, nearTrim, new Vector3(x, base0, z), w, top - base0, d, facades[rng.Next(facades.Length)], trim, roofTar, metal, tank, beacon, rng, true, 0f, 0.05f);
        }
        for (int i = 0; i < 17; i++)
        {
            float x = -150f + i * 18.5f + ((float)rng.NextDouble() - 0.5f) * 6f, z = 78f + (float)rng.NextDouble() * 34f;
            float top = 8f + (float)rng.NextDouble() * 30f, w = 12f + (float)rng.NextDouble() * 8f, d = 11f + (float)rng.NextDouble() * 6f;
            Tower(far, farTrim, new Vector3(x, base0, z), w, top - base0, d, facades[rng.Next(facades.Length)], trim, roofTar, metal, tank, beacon, rng, i % 2 == 0, 0f, 0f);
        }
        for (int i = 0; i < 6; i++)
        {
            float z = 20f + i * 25f;
            Tower(far, farTrim, new Vector3(-62f - (float)rng.NextDouble() * 20f, base0, z), 14f, 12f + (float)rng.NextDouble() * 26f - base0, 14f, facades[rng.Next(facades.Length)], trim, roofTar, metal, tank, beacon, rng, true, 0f, 0f);
            Tower(far, farTrim, new Vector3(62f + (float)rng.NextDouble() * 20f, base0, z), 14f, 12f + (float)rng.NextDouble() * 26f - base0, 14f, facades[rng.Next(facades.Length)], trim, roofTar, metal, tank, beacon, rng, true, 0f, 0f);
        }
        // behind the camera, so the haze has something to melt into when the view swings
        for (int i = 0; i < 8; i++) Tower(far, farTrim, new Vector3(-84f + i * 24f, base0, -66f - (float)rng.NextDouble() * 10f), 14f, 20f + (float)rng.NextDouble() * 20f - base0, 14f, facades[rng.Next(facades.Length)], trim, roofTar, metal, tank, beacon, rng, false, 180f, 0f);
        // landmarks: a church with a clock tower on the left, a stepped art-deco tower on the right
        var landW = new Grp(Place, "SkylineLandmarks", hero) { Lightmapped = false, Shadows = true };
        var landT = new Grp(Place, "SkylineLandmarksTrim", hero) { Lightmapped = false, Shadows = true };
        Church(landW, landT, new Vector3(-31f, -16f, 56f), 0f, Pbr("rf_church_wall", "ashlar", "#d8c4b0", 3f, 1f, 0.5f), shingle, Pbr("rf_church_trim", "plaster", "#f3e3cf", 2f, 0.6f, 0.5f), gold, clockLit);
        var deco = facades[1];
        float bx = 36f, bz = 62f, by = base0;
        for (int i = 0; i < 4; i++)
        {
            float w = 16f - i * 3.2f, h = (i == 0 ? 44f : 6f);
            float y0 = i == 0 ? by : by + 44f + (i - 1) * 6f;
            landW.Box(deco, new Vector3(bx, y0 + h / 2f, bz), new Vector3(w, h, w * 0.9f), 0.05f);
            landT.Box(trim, new Vector3(bx, y0 + h + 0.2f, bz), new Vector3(w + 0.8f, 0.4f, w * 0.9f + 0.8f), 0.08f);
        }
        landT.Rod(gold, new Vector3(bx, by + 44f + 18f + 0.4f, bz), new Vector3(bx, by + 44f + 18f + 8f, bz), 0.1f, 6);
        landT.Ball(beacon, new Vector3(bx, by + 44f + 18f + 8.2f, bz), new Vector3(0.5f, 0.5f, 0.5f), 8);
        foreach (var gp in new[] { far, farTrim, nearW, nearTrim, landW, landT }) gp.Flush();
    }

    // ---------- editor stills ----------

    static void Shots12()
    {
        string outDir = Arg("-previewOut") ?? "Temp/v12b_rooftop";
        Shots(ScenePath, "rooftop", outDir,
            new[] { ("spawn", new Vector3(0, 0, -8.2f)), ("lounge", new Vector3(-5.5f, 0, 0.5f)), ("stage", new Vector3(5.5f, 0, 5.7f)), ("exit", new Vector3(9f, 0, -7f)) },
            new[] { ("overview", new Vector3(0, 30, -34), new Vector3(33, 0, 0), 40f), ("skyline", new Vector3(0, 6.5f, -14f), new Vector3(2, 0, 0), 60f), ("low", new Vector3(-3, 1.6f, -9f), new Vector3(4, 10, 0), 55f) });
    }
}
