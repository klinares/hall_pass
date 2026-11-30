// Phase 12.0 (ENV12): the look slice of the coffee street, Assets/World/Scenes/Place_Coffee12.unity. NOT in the build list: a scratch build adds it
// with -worldScenes, and only ?wt_test&wt_goto=coffee12 opens it (Art12/Scripts/Slice12Goto.cs). Made from a COPY of Place_Coffee.unity, so the gameplay
// contract (spawn, crew spots, stage, exit, doors, blockers) is exactly the live street's; Place_Coffee.unity, the live builders, live materials and
// profiles are never written. Everything new is under Assets/World/Art12/ (Slice12Kit) plus the scene's own lighting folder Scenes/Place_Coffee12/.
//
//   Unity.exe -batchmode -projectPath world_tour_unity -buildTarget WebGL -executeMethod Slice12CoffeeBuilder.CreateAll      (build + bake night + bake morning; needs a GPU)
//   Unity.exe -batchmode -projectPath world_tour_unity -buildTarget WebGL -executeMethod Slice12CoffeeBuilder.CreateNoBake   (scene only)
//   Unity.exe -batchmode -projectPath world_tour_unity -buildTarget WebGL -executeMethod Slice12CoffeeBuilder.Preview -previewOut <dir>  (editor shots, morning + night)
//   Unity.exe -batchmode -nographics -projectPath world_tour_unity -buildTarget WebGL -executeMethod Slice12CoffeeBuilder.BuildScratch
//        -buildOut D:/repos/scratchbuild/web -worldScenes "<the default list>;Assets/World/Scenes/Place_Coffee12.unity"
//     (BuildScratch keeps plain lightmap variants for that one build; afterwards `git checkout ProjectSettings/GraphicsSettings.asset`)
//
// What it does (see DECISIONS "## 12.0 approach"): rounded/bevelled rebuilds of the ground, kerbs, road paint, the coffee shop shell and front, the awning,
// the neighbour buildings, lamp posts, benches and planters, with PBR materials (Poly Haven / ambientCG CC0 textures); KayKit pieces kept with smoothed
// normals; HDRI skies; baked lightmaps (two sets: morning, night), light probes and a reflection probe; a slice-only post volume (ACES); soft contact
// blobs under every character; fast-tier material twins.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using WorldTour.World;
using WorldTour.World.Art12;
using static Slice12Kit;

public static class Slice12CoffeeBuilder
{
    public const string Source = "Assets/World/Scenes/Place_Coffee.unity";
    public const string ScenePath = "Assets/World/Scenes/Place_Coffee12.unity";
    const string PipelinePath = "Assets/World/Settings/UniversalRP_3D.asset";

    static string Arg(string name)
    {
        var a = Environment.GetCommandLineArgs();
        for (int i = 0; i < a.Length - 1; i++) if (a[i] == name) return a[i + 1];
        return null;
    }

    // ---------- entry points ----------

    public static void CreateAll() { Run("Slice12CoffeeBuilder.CreateAll", () => { Build(true); if (Environment.GetCommandLineArgs().Contains("-thenPreview")) Shots(); }); }
    public static void CreateNoBake() { Run("Slice12CoffeeBuilder.CreateNoBake", () => Build(false)); }
    public static void Preview() { Run("Slice12CoffeeBuilder.Preview", Shots); }

    /// <summary>CHAR12's characters into the already built and baked slice (they are dynamic and probe-lit, so no rebake): open, Apply, save.</summary>
    public static void ApplyCharacters()
    {
        Run("Slice12CoffeeBuilder.ApplyCharacters", () =>
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            CharactersHook(scene);
            SaveScene(scene);
        });
    }

    /// <summary>
    /// Runs a step with the 3D pipeline active (the Editor's default is the 2D one), then puts the quality and graphics settings files back byte for byte.
    /// </summary>
    static void Run(string label, Action step)
    {
        int code = 0;
        string quality = "ProjectSettings/QualitySettings.asset", graphics = "ProjectSettings/GraphicsSettings.asset";
        byte[] qb = File.ReadAllBytes(quality), gb = File.ReadAllBytes(graphics);
        RenderPipelineAsset oldQ = QualitySettings.renderPipeline, oldG = GraphicsSettings.defaultRenderPipeline;
        int oldAA = QualitySettings.antiAliasing;
        try
        {
            var pipe = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(PipelinePath);
            if (pipe == null) throw new Exception("missing " + PipelinePath);
            QualitySettings.renderPipeline = pipe;
            GraphicsSettings.defaultRenderPipeline = pipe;
            step();
            AssetDatabase.SaveAssets();
            Debug.Log(label + ": done");
        }
        catch (Exception e)
        {
            Debug.LogError(label + " failed: " + e);
            code = 1;
        }
        finally
        {
            QualitySettings.renderPipeline = oldQ;
            QualitySettings.antiAliasing = oldAA;
            GraphicsSettings.defaultRenderPipeline = oldG;
            File.WriteAllBytes(quality, qb);
            File.WriteAllBytes(graphics, gb);
        }
        if (Application.isBatchMode) EditorApplication.Exit(code);
    }

    /// <summary>
    /// The scratch web build with the slice: GraphicsSettings keeps plain (non-directional) lightmap variants for this run only (today it is Custom with
    /// nothing kept, so LIGHTMAP_ON is stripped), then BuildWeb.BuildWorld with the caller's -buildOut and -worldScenes. BuildWorld exits the Editor itself,
    /// so the caller reverts ProjectSettings/GraphicsSettings.asset with git afterwards.
    /// </summary>
    public static void BuildScratch()
    {
        string outDir = Arg("-buildOut");
        if (string.IsNullOrEmpty(outDir) || !Path.GetFullPath(outDir).Replace('\\', '/').StartsWith("D:/repos/scratchbuild", StringComparison.OrdinalIgnoreCase))
        {
            Debug.LogError("BuildScratch: -buildOut must be inside D:/repos/scratchbuild");
            EditorApplication.Exit(1);
            return;
        }
        var gs = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset")[0]);
        gs.FindProperty("m_LightmapKeepPlain").boolValue = true;
        gs.ApplyModifiedPropertiesWithoutUndo();
        Debug.Log("BuildScratch: m_LightmapKeepPlain=1 for this build (revert GraphicsSettings.asset afterwards)");
        BuildWeb.BuildWorld();
    }

    // ---------- the build ----------

    static readonly List<Slice12Lighting.MatSet> s_Sets = new List<Slice12Lighting.MatSet>();
    static readonly Dictionary<Material, Slice12Lighting.MatSet> s_SetOf = new Dictionary<Material, Slice12Lighting.MatSet>();

    // materials (made in MakeMaterials)
    static Material mAsphalt, mPaving, mPaint, mKerb, mPlasterCream, mPlasterWhite, mPlasterPink, mWoodNatural, mWoodTeal, mWoodRose, mWoodMint, mWoodCream,
        mAwning, mGrass, mMetalDark, mMetalBrass, mGlassShop, mGlassWin, mGlassWinDark, mLantern, mBlob, mBench, mSkyMorning, mSkyNight;
    static Material[] mBricks;

    /// <summary>Registers a material that changes with the time or the tier; the fast twin is made here.</summary>
    static Material Reg(Material day, Material night = null, bool fastTwin = true)
    {
        if (s_SetOf.ContainsKey(day)) return day;
        var s = new Slice12Lighting.MatSet { dayPretty = day, nightPretty = night };
        if (fastTwin) { s.dayFast = FastTwin(day); if (night != null) s.nightFast = FastTwin(night); }
        s_Sets.Add(s); s_SetOf[day] = s;
        return day;
    }

    static void MakeMaterials()
    {
        s_Sets.Clear(); s_SetOf.Clear();
        mAsphalt = Reg(Pbr("s12_asphalt", "asphalt", Hex("#b9b3c2"), 3f), Pbr("s12_asphalt_wet", "asphalt", Hex("#6f6a7a"), 3f, 1f, 1f, "asphalt_wet_mask"));
        mPaving = Reg(Pbr("s12_paving", "paving", Hex("#fff0e6"), 2.4f, 0.9f), Pbr("s12_paving_wet", "paving", Hex("#c9bdb8"), 2.4f, 0.9f, 1f, "paving_wet_mask"));
        mPaint = Reg(Pbr("s12_paint", "plaster", Hex("#fffdf8"), 2f, 0.4f, 0.6f));
        mKerb = Reg(Pbr("s12_kerb", "plaster", Hex("#d9d4d8"), 1.5f, 1.2f, 0.7f));
        mPlasterCream = Reg(Pbr("s12_plaster_cream", "plaster", Hex("#fff0e2"), 2.5f));
        mPlasterWhite = Reg(Pbr("s12_plaster_white", "plaster", Hex("#fffaf6"), 2.5f));
        mPlasterPink = Reg(Pbr("s12_plaster_pink", "plaster", Hex("#f7a3bf"), 2.5f));
        mWoodNatural = Reg(Pbr("s12_wood", "wood", Hex("#e8c7a8"), 2f));
        mWoodTeal = Reg(Pbr("s12_wood_teal", "wood", Hex("#4fa69a"), 2f, 0.8f));
        mWoodRose = Reg(Pbr("s12_wood_rose", "wood", Hex("#f58fb2"), 2f, 0.8f));
        mWoodMint = Reg(Pbr("s12_wood_mint", "wood", Hex("#8fd9bf"), 2f, 0.8f));
        mWoodCream = Reg(Pbr("s12_wood_cream", "wood", Hex("#fff1df"), 2f, 0.8f));
        mBench = Reg(Pbr("s12_bench_wood", "wood", Hex("#f0b98a"), 1.5f));
        mAwning = Reg(Pbr("s12_awning", "linen", Color.white, 1f, 0.8f, 0.8f, null, "awning_stripes_albedo"));
        mMetalDark = Reg(Pbr("s12_metal_dark", "metal", Hex("#3f5a57"), 1f, 0.6f, 0.8f));
        mMetalBrass = Reg(Pbr("s12_metal_brass", "metal", Hex("#e8c27a"), 0.6f, 0.4f, 1f));
        mBricks = new[]
        {
            Reg(Pbr("s12_brick_red", "brick_red", Hex("#ffe6de"), 2f)),
            Reg(Pbr("s12_brick_rose", "brick_tan", Hex("#ffc9cf"), 2f)),
            Reg(Pbr("s12_brick_mint", "brick_tan", Hex("#c9ecd9"), 2f)),
            Reg(Pbr("s12_brick_butter", "brick_tan", Hex("#ffe6a6"), 2f)),
            Reg(Pbr("s12_brick_lilac", "brick_tan", Hex("#ddd2ff"), 2f)),
            Reg(Pbr("s12_plaster_peach", "plaster", Hex("#ffc8ad"), 2.5f)),
        };
        // glass: the shop's see-through panes; the neighbours' windows (opaque, glossy, lit at night) and a few that stay dark at night
        mGlassShop = Reg(Plain("s12_glass_shop", new Color(0.62f, 0.74f, 0.82f, 0.22f), 0.96f, 0f, null, true),
                         Plain("s12_glass_shop_night", new Color(1f, 0.82f, 0.6f, 0.3f), 0.96f, 0f, new Color(0.5f, 0.32f, 0.14f), true), false);
        mGlassWin = Reg(Plain("s12_glass_window", Hex("#2e4766"), 0.93f), Plain("s12_glass_window_lit", Hex("#ffd9a0"), 0.6f, 0f, new Color(2.1f, 1.35f, 0.62f)));
        mGlassWinDark = Reg(Plain("s12_glass_window_b", Hex("#36506f"), 0.93f), Plain("s12_glass_window_dark", Hex("#1c2438"), 0.9f));
        mLantern = Reg(Plain("s12_lantern", Hex("#fff3d6"), 0.85f, 0f, new Color(0.35f, 0.3f, 0.2f)), Plain("s12_lantern_lit", Hex("#fff0c8"), 0.5f, 0f, new Color(5.5f, 3.6f, 1.6f)));
        // the contact shadow: URP's own Unlit, transparent, a soft radial alpha (no custom shader)
        mBlob = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/s12_contact_shadow.mat");
        if (mBlob == null) { mBlob = new Material(Shader.Find("Universal Render Pipeline/Unlit")); AssetDatabase.CreateAsset(mBlob, MatDir + "/s12_contact_shadow.mat"); }
        mBlob.shader = Shader.Find("Universal Render Pipeline/Unlit");
        mBlob.shaderKeywords = new[] { "_SURFACE_TYPE_TRANSPARENT" };
        mBlob.SetTexture("_BaseMap", Tex("blob_shadow"));
        mBlob.SetColor("_BaseColor", new Color(0.12f, 0.1f, 0.2f, 0.62f));
        mBlob.SetFloat("_Surface", 1f); mBlob.SetFloat("_Blend", 0f);
        mBlob.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); mBlob.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        mBlob.SetFloat("_SrcBlendAlpha", (float)BlendMode.One); mBlob.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
        mBlob.SetFloat("_ZWrite", 0f);
        mBlob.SetOverrideTag("RenderType", "Transparent");
        mBlob.renderQueue = (int)RenderQueue.Transparent - 50;
        mBlob.SetShaderPassEnabled("ShadowCaster", false);
        EditorUtility.SetDirty(mBlob);
        // skies
        mSkyMorning = Sky("s12_sky_morning", HdriDir + "/sky_morning.hdr", 1.0f, 0f, Color.white);
        mSkyNight = Sky("s12_sky_night", HdriDir + "/sky_night.hdr", 0.7f, 0f, new Color(0.72f, 0.8f, 1f));
        mGrass = Reg(Pbr("s12_grass", "grass", Hex("#e6ffd0"), 2.5f, 0.8f, 0.6f), Pbr("s12_grass_night", "grass", Hex("#c9e6c0"), 2.5f, 0.8f, 0.8f));
    }

    static Material Sky(string name, string hdr, float exposure, float rotation, Color tint)
    {
        string path = MatDir + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        var sh = Shader.Find("Skybox/Cubemap");
        if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); }
        m.shader = sh;
        var cube = AssetDatabase.LoadAssetAtPath<Cubemap>(hdr);
        if (cube == null) throw new Exception("missing HDRI cubemap " + hdr);
        m.SetTexture("_Tex", cube);
        m.SetFloat("_Exposure", exposure);
        m.SetFloat("_Rotation", rotation);
        m.SetColor("_Tint", new Color(tint.r * 0.5f, tint.g * 0.5f, tint.b * 0.5f, 0.5f));   // Skybox/Cubemap: 0.5 grey = no tint
        EditorUtility.SetDirty(m);
        return m;
    }

    static void Build(bool bake)
    {
        Dirs();
        AssetDatabase.Refresh();
        ImportTextures();
        ResetCache();
        s_MeshNames.Clear(); s_Verts = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:Mesh", new[] { MeshDir })) AssetDatabase.DeleteAsset(AssetDatabase.GUIDToAssetPath(guid));
        MakeMaterials();
        AssetDatabase.SaveAssets();

        // a fresh copy of the live street (the live file is only read)
        if (File.Exists(ScenePath)) AssetDatabase.DeleteAsset(ScenePath);
        if (AssetDatabase.IsValidFolder("Assets/World/Scenes/Place_Coffee12")) AssetDatabase.DeleteAsset("Assets/World/Scenes/Place_Coffee12");
        if (!AssetDatabase.CopyAsset(Source, ScenePath)) throw new Exception("could not copy " + Source);
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        Transform world = Root("World");
        Transform ground = world.Find("Ground"), street = world.Find("Street"), shop = world.Find("CoffeeShop"), blds = world.Find("Buildings"),
            props = world.Find("Props"), dress = world.Find("Dressing");
        if (ground == null || street == null || shop == null || blds == null || props == null || dress == null) throw new Exception("Place_Coffee groups missing");
        var slice = new GameObject("Slice12Geometry").transform;
        slice.SetParent(world, false);

        MakeGround(ground, street, slice);
        MakeShop(shop, slice);
        MakeBuildings(blds, slice);
        MakeLamps(props, slice);
        MakeBenchesAndPlanters(props, dress, slice);
        SmoothKayKit(world);
        StaticScenery(world);
        if (Arg("-noChars") == null && !Environment.GetCommandLineArgs().Contains("-noChars")) CharactersHook(scene);
        MakeBlobs();
        var rig = MakeLighting();
        SaveScene(scene);

        if (bake)
        {
            BakeBoth(rig);
            SaveScene(scene);
        }
        Debug.Log("WT_SLICE12_BUILD verts=" + s_Verts + " materials=" + s_Sets.Count + " baked=" + bake);
    }

    static int s_Verts;

    static Transform Root(string name)
    {
        foreach (var g in SceneManager.GetActiveScene().GetRootGameObjects()) if (g.name == name) return g.transform;
        throw new Exception("no root " + name);
    }

    static void Kill(Transform parent, params string[] names)
    {
        var doomed = new List<GameObject>();
        foreach (Transform c in parent) if (names.Contains(c.name)) doomed.Add(c.gameObject);
        foreach (var g in doomed) UnityEngine.Object.DestroyImmediate(g);
    }

    static readonly HashSet<string> s_MeshNames = new HashSet<string>();

    static GameObject Put(string name, Transform parent, RMB b, Material[] mats, bool lightmapped, float lmScale = 1f, bool shadows = true)
    {
        s_Verts += b.VertexCount;
        string mn = "s12_" + (parent != null ? parent.name + "_" : "") + name;
        for (int i = 2; !s_MeshNames.Add(mn); i++) mn = "s12_" + (parent != null ? parent.name + "_" : "") + name + "_" + i;   // every mesh its own asset
        var mesh = b.Save(mn, lightmapped);
        return Object3D(name, parent, mesh, mats, lightmapped, shadows, lmScale);
    }

    // ---------- ground, road, kerbs, paint ----------

    static void MakeGround(Transform ground, Transform street, Transform slice)
    {
        Kill(ground, "Plaza", "ParkPath", "Road", "Lawn");
        Kill(street, "Dash", "Zebra", "KerbW", "KerbE");
        var g = new GameObject("Ground12").transform; g.SetParent(slice, false);

        var b = new RMB();
        b.Box(new Vector3(0, -0.075f, -6f), new Vector3(90f, 0.1f, 80f), 0f, 0, 0);       // the lawn (top at -0.025, under the paving)
        Put("Lawn", g, b, new[] { mGrass }, true, 0.15f, false);

        b = new RMB();
        b.Box(new Vector3(0, -0.05f, -4f), new Vector3(36f, 0.1f, 5.3f), 0f, 0, 0);
        Put("Road", g, b, new[] { mAsphalt }, true, 1f, false);

        b = new RMB();
        b.Box(new Vector3(0, -0.04f, 6.4f), new Vector3(36f, 0.1f, 15.3f), 0f, 0, 0);        // plaza and sidewalk, under the shop too
        b.Box(new Vector3(0, -0.04f, -10.6f), new Vector3(3.2f, 0.1f, 7.6f), 0.02f, 0, 1);   // park path
        Put("Paving", g, b, new[] { mPaving }, true, 1f, false);

        b = new RMB();
        foreach (float z in new[] { -1.4f, -6.6f })
        {
            b.Box(new Vector3(-10.1f, 0.07f, z), new Vector3(15.8f, 0.17f, 0.3f), 0.05f);
            b.Box(new Vector3(10.1f, 0.07f, z), new Vector3(15.8f, 0.17f, 0.3f), 0.05f);
            b.Box(new Vector3(0f, 0.02f, z), new Vector3(4.4f, 0.06f, 0.3f), 0.025f);            // the dropped kerb at the crossing
        }
        Put("Kerbs", g, b, new[] { mKerb }, true, 1f);

        b = new RMB();
        for (int i = 0; i < 11; i++)
        {
            float x = -18f + i * 3.6f;
            if (Mathf.Abs(x) < 3f) continue;
            b.Box(new Vector3(x, 0.004f, -4f), new Vector3(1.6f, 0.012f, 0.16f), 0.005f, 0, 1);
        }
        for (int i = 0; i < 5; i++) b.Box(new Vector3(-1.8f + i * 0.9f, 0.004f, -4f), new Vector3(0.5f, 0.012f, 4.3f), 0.005f, 0, 1);
        Put("RoadPaint", g, b, new[] { mPaint }, true, 0.5f, false);
    }

    // ---------- the coffee shop ----------

    static void MakeShop(Transform shop, Transform slice)
    {
        Kill(shop, "BackWall", "SideWallW", "SideWallE", "Roof", "Parapet", "ParapetStripe", "Front_1", "Front_2", "Front_3", "Front_4", "Door",
            "HomeFront", "HomeDoorModel", "BoutiqueFront", "BoutiqueDoorModel", "Awning", "Valance", "Floor", "ShelfBoard");
        var t = new GameObject("CoffeeShop12").transform; t.SetParent(slice, false);

        // shell
        var b = new RMB();
        b.Box(new Vector3(-5f, 2.2f, 15.2f), new Vector3(16.8f, 4.4f, 0.4f), 0.06f);
        b.Box(new Vector3(-13.2f, 2.2f, 11.7f), new Vector3(0.4f, 4.4f, 7.4f), 0.06f);
        b.Box(new Vector3(3.2f, 2.2f, 11.7f), new Vector3(0.4f, 4.4f, 7.4f), 0.06f);
        // front piers and the fascia band over the openings
        foreach (float x in new[] { -13f, -9f, -5f, -1f, 3f }) b.Box(new Vector3(x, 1.55f, 8.2f), new Vector3(0.6f, 3.1f, 0.46f), 0.06f);
        b.Box(new Vector3(-5f, 3.75f, 8.2f), new Vector3(16.8f, 1.3f, 0.46f), 0.06f);
        Put("Shell", t, b, new[] { mPlasterCream }, true, 1f);

        b = new RMB();
        b.Box(new Vector3(-5f, 4.45f, 11.6f), new Vector3(17f, 0.4f, 7.6f), 0.08f);       // roof
        b.Box(new Vector3(-5f, 4.95f, 8.05f), new Vector3(17.2f, 0.7f, 0.45f), 0.1f);      // parapet
        b.Box(new Vector3(-5f, 5.33f, 8.05f), new Vector3(17.4f, 0.1f, 0.55f), 0.04f);     // parapet cap
        Put("Roof", t, b, new[] { mPlasterWhite }, true, 0.5f);

        b = new RMB();
        b.Box(new Vector3(-5f, 4.72f, 7.8f), new Vector3(17.2f, 0.16f, 0.1f), 0.04f);
        b.Box(new Vector3(-5f, 3.18f, 7.95f), new Vector3(16.8f, 0.1f, 0.06f), 0.03f);     // a pink bead under the fascia
        Put("Trim", t, b, new[] { mPlasterPink }, true, 0.5f);

        // inside: wood floor and the shelf
        b = new RMB();
        b.Box(new Vector3(-5f, 0.03f, 11.7f), new Vector3(16f, 0.06f, 7f), 0.01f, 0, 1);
        b.Box(new Vector3(-8.8f, 2.6f, 14.85f), new Vector3(4.4f, 0.1f, 0.5f), 0.02f);
        Put("Floor", t, b, new[] { mWoodNatural }, true, 0.5f);

        // the four bays: x = -11 home door (rose), -7 a window, -3 the coffee door (teal), 1 the boutique door (mint)
        ShopBay(t, -11f, mWoodRose, true, "Home");
        ShopBay(t, -7f, mWoodTeal, false, "Window");
        ShopBay(t, -3f, mWoodTeal, true, "Coffee");
        ShopBay(t, 1f, mWoodMint, true, "Boutique");

        MakeAwning(t);
    }

    /// <summary>One 3.4 m opening between piers: a painted stall riser, frames, glass, and a door in the middle when <paramref name="door"/>.</summary>
    static void ShopBay(Transform t, float cx, Material paint, bool door, string name)
    {
        const float w = 3.4f, z = 8.2f, top = 3.1f, riser = 0.62f;
        var frame = new RMB(); var glass = new RMB();
        float left = cx - w / 2f, right = cx + w / 2f;
        frame.Box(new Vector3(cx, top - 0.05f, z), new Vector3(w, 0.1f, 0.3f), 0.03f, 0, 2);                 // head
        if (!door)
        {
            frame.Box(new Vector3(cx, riser / 2f, z), new Vector3(w, riser, 0.34f), 0.04f, 0, 2);             // riser
            frame.Box(new Vector3(cx, riser + 0.04f, z - 0.05f), new Vector3(w, 0.08f, 0.42f), 0.03f, 0, 2);   // sill
            foreach (float x in new[] { left + 0.05f, cx, right - 0.05f }) frame.Box(new Vector3(x, (riser + top) / 2f, z), new Vector3(0.1f, top - riser, 0.24f), 0.03f, 0, 2);
            frame.Box(new Vector3(cx, 2.45f, z), new Vector3(w, 0.07f, 0.2f), 0.025f, 0, 2);                    // transom bar
            glass.Box(new Vector3(cx, (riser + top) / 2f, z + 0.02f), new Vector3(w - 0.1f, top - riser, 0.02f), 0f, 0, 0);
        }
        else
        {
            const float dw = 1.3f, dh = 2.55f;
            float dl = cx - dw / 2f, dr = cx + dw / 2f;
            foreach (var (a, bb) in new[] { (left, dl - 0.06f), (dr + 0.06f, right) })
            {
                float sx = (a + bb) / 2f, sw = bb - a;
                frame.Box(new Vector3(sx, riser / 2f, z), new Vector3(sw, riser, 0.34f), 0.04f, 0, 2);
                frame.Box(new Vector3(sx, riser + 0.04f, z - 0.05f), new Vector3(sw, 0.08f, 0.42f), 0.03f, 0, 2);
                glass.Box(new Vector3(sx, (riser + top) / 2f, z + 0.02f), new Vector3(sw, top - riser, 0.02f), 0f, 0, 0);
            }
            foreach (float x in new[] { left + 0.05f, dl - 0.06f, dr + 0.06f, right - 0.05f }) frame.Box(new Vector3(x, top / 2f, z), new Vector3(0.12f, top, 0.26f), 0.03f, 0, 2);
            frame.Box(new Vector3(cx, dh + 0.05f, z), new Vector3(dw + 0.24f, 0.1f, 0.26f), 0.03f, 0, 2);       // door head
            glass.Box(new Vector3(cx, (dh + top) / 2f + 0.05f, z + 0.02f), new Vector3(dw, top - dh - 0.1f, 0.02f), 0f, 0, 0);   // fanlight
            // the leaf: stiles and rails round a glass panel, a brass knob
            float lz = z - 0.03f;
            foreach (float x in new[] { dl + 0.09f, dr - 0.09f }) frame.Box(new Vector3(x, dh / 2f, lz), new Vector3(0.18f, dh, 0.07f), 0.025f, 0, 2);
            frame.Box(new Vector3(cx, 0.3f, lz), new Vector3(dw, 0.6f, 0.07f), 0.025f, 0, 2);
            frame.Box(new Vector3(cx, dh - 0.09f, lz), new Vector3(dw, 0.18f, 0.07f), 0.025f, 0, 2);
            frame.Box(new Vector3(cx, 1.1f, lz - 0.01f), new Vector3(dw - 0.3f, 0.06f, 0.07f), 0.02f, 0, 2);
            glass.Box(new Vector3(cx, (0.6f + dh - 0.18f) / 2f, lz), new Vector3(dw - 0.3f, dh - 0.78f, 0.015f), 0f, 0, 0);
            frame.Box(new Vector3(dr - 0.26f, 1.05f, lz - 0.06f), new Vector3(0.09f, 0.09f, 0.09f), 0.045f, 1, 3);      // knob
        }
        Put("Bay_" + name, t, frame, new[] { paint, mMetalBrass, paint }, true, 0.5f);
        var gl = Put("Glass_" + name, t, glass, new[] { mGlassShop }, false, 1f, false);
        GameObjectUtility.SetStaticEditorFlags(gl, 0);   // see-through: not in the bake, so the lamps inside light the pavement
    }

    static void MakeAwning(Transform t)
    {
        // a curved striped canvas from the fascia (y 3.36, z 8.0) to the front edge (y 2.72, z 5.66), and a scalloped valance hanging from that edge
        const float x0 = -13.0f, x1 = 3.0f;
        int nu = 41, nv = 9;
        var grid = new Vector3[nu, nv];
        for (int i = 0; i < nu; i++)
            for (int j = 0; j < nv; j++)
            {
                float u = i / (nu - 1f), v = j / (nv - 1f);
                float x = Mathf.Lerp(x0, x1, u);
                grid[i, j] = new Vector3(x, 3.36f - 0.64f * v + 0.13f * Mathf.Sin(Mathf.PI * v), 8.0f - 2.34f * v);
            }
        var b = new RMB();
        b.Sheet(grid, 0.03f, 0, 1f / 6.4f, 1f / 6.4f);
        int nx = 161;
        var val = new Vector3[nx, 2];
        for (int i = 0; i < nx; i++)
        {
            float x = Mathf.Lerp(x0, x1, i / (nx - 1f));
            float scallop = 0.09f * (1f - Mathf.Abs(Mathf.Sin(Mathf.PI * (x - x0) / 0.8f)));
            val[i, 0] = new Vector3(x, 2.73f, 5.66f);
            val[i, 1] = new Vector3(x, 2.42f - scallop, 5.68f);
        }
        b.Sheet(val, 0.025f, 0, 1f / 6.4f, 1f / 6.4f);
        Put("Awning", t, b, new[] { mAwning }, true, 0.6f);
        var rod = new RMB();
        rod.Box(new Vector3(-5f, 2.74f, 5.64f), new Vector3(16.1f, 0.05f, 0.05f), 0.025f, 0, 3);
        for (int i = 0; i < 5; i++)
        {
            float x = Mathf.Lerp(x0 + 0.2f, x1 - 0.2f, i / 4f);
            Vector3 a = new Vector3(x, 3.36f, 8.0f), e = new Vector3(x, 2.74f, 5.66f);
            rod.Box(Matrix4x4.TRS((a + e) / 2f - new Vector3(0, 0.06f, 0), Quaternion.LookRotation(e - a), Vector3.one), new Vector3(0.04f, 0.04f, (e - a).magnitude), 0.02f, 0, 2);
        }
        Put("AwningFrame", t, rod, new[] { mMetalDark }, false);
    }

    // ---------- the neighbour buildings ----------

    static readonly Dictionary<string, float> KayKitHeight = new Dictionary<string, float>
    {
        { "building_A", 6.6f }, { "building_B", 6.6f }, { "building_C", 11.9f }, { "building_D", 11.9f }, { "building_E", 9.4f }, { "building_F", 9.4f },
        { "building_G", 11.9f }, { "building_H", 12.2f },
    };

    static Mesh s_Window, s_ShopWindow, s_Door;

    static void MakeBuildings(Transform blds, Transform slice)
    {
        var t = new GameObject("Buildings12").transform; t.SetParent(slice, false);
        s_Window = WindowMesh("s12_window", 1.15f, 1.6f, false);
        s_ShopWindow = WindowMesh("s12_shopwindow", 2.4f, 2.1f, true);
        s_Door = DoorMesh();
        int k = 0;
        var kids = new List<Transform>();
        foreach (Transform c in blds) kids.Add(c);
        foreach (Transform c in kids)
        {
            // the KayKit building's place, turn and height; its prefab source tells which piece it was
            var src = PrefabUtility.GetCorrespondingObjectFromSource(c.gameObject);
            string piece = src != null ? src.name : "building_C";
            float h = KayKitHeight.TryGetValue(piece, out float hh) ? hh : 9.4f;
            // the KayKit fronts face the street: north row -z, west column +x, east column -x, south row +z (PlaceCoffeeBuilder.MakeBuildings)
            float yaw = c.name.StartsWith("North") ? 180f : c.name.StartsWith("West") ? 90f : c.name.StartsWith("East") ? -90f : 0f;
            Building(t, c.name, c.position, yaw, h, k++);
            UnityEngine.Object.DestroyImmediate(c.gameObject);
        }
    }

    /// <summary>A brick building, footprint 7.6 x 7.6 m, its front (local +z) turned by <paramref name="yaw"/> toward the street.</summary>
    static void Building(Transform parent, string name, Vector3 pos, float yaw, float h, int k)
    {
        var g = new GameObject(name + "_12").transform;
        g.SetParent(parent, false);
        g.position = pos;
        g.rotation = Quaternion.Euler(0, yaw, 0);
        const float w = 7.6f, d = 7.6f, gf = 3.4f, fh = 2.9f;
        Material brick = mBricks[(k * 5 + 1) % mBricks.Length];
        var body = new RMB { World = Matrix4x4.TRS(pos, g.rotation, Vector3.one) };
        body.Box(new Vector3(0, h / 2f, 0), new Vector3(w, h, d), 0.14f, 0, 3);
        Put("Body", g, body, new[] { brick }, true, 0.35f);
        var trim = new RMB { World = Matrix4x4.TRS(pos, g.rotation, Vector3.one) };
        trim.Box(new Vector3(0, 0.3f, 0), new Vector3(w + 0.08f, 0.6f, d + 0.08f), 0.06f, 0, 2);       // plinth
        trim.Box(new Vector3(0, gf + 0.1f, 0), new Vector3(w + 0.12f, 0.2f, d + 0.12f), 0.06f, 0, 2);   // string course
        trim.Box(new Vector3(0, h + 0.05f, 0), new Vector3(w + 0.34f, 0.36f, d + 0.34f), 0.1f, 0, 3);   // cornice
        trim.Box(new Vector3(0, h + 0.3f, 0), new Vector3(w + 0.1f, 0.2f, d + 0.1f), 0.06f, 0, 2);
        Put("Trim", g, trim, new[] { k % 2 == 0 ? mPlasterWhite : mPlasterCream }, true, 0.35f);

        // the front (+z local): a shop window pair and a door on the ground floor, windows above
        float fz = d / 2f;
        int floors = Mathf.Max(1, Mathf.RoundToInt((h - gf - 0.5f) / fh));
        int across = 3;
        for (int f = 0; f < floors; f++)
            for (int i = 0; i < across; i++)
            {
                float x = ((i + 0.5f) / across - 0.5f) * (w - 1.8f);
                float y = gf + 0.35f + f * fh + 0.85f;
                bool lit = ((k * 7 + f * 3 + i) % 5) != 0;
                Inst("Window", g, s_Window, new Vector3(x, y, fz), lit ? mGlassWin : mGlassWinDark, mPlasterWhite);
            }
        Inst("ShopWindowL", g, s_ShopWindow, new Vector3(-2.2f, 1.75f, fz), mGlassWin, mWoodCream);
        Inst("ShopWindowR", g, s_ShopWindow, new Vector3(2.2f, 1.75f, fz), mGlassWin, mWoodCream);
        Inst("Door", g, s_Door, new Vector3(0, 0, fz), mGlassWinDark, mBricks.Length > 0 ? (k % 2 == 0 ? mWoodTeal : mWoodRose) : mWoodTeal);
    }

    static void Inst(string name, Transform parent, Mesh mesh, Vector3 local, Material glass, Material frame)
    {
        var g = Object3D(name, parent, mesh, new[] { frame, glass }, true, true, 0.25f);
        g.transform.localPosition = local;
    }

    /// <summary>A window for a wall whose face is at local z = 0 facing +z: a rounded frame proud of the wall, a sill, a mullion, glass set back in it.</summary>
    static Mesh WindowMesh(string name, float ww, float wh, bool shop)
    {
        var b = new RMB();
        float fw = 0.12f, depth = 0.16f;
        b.Box(new Vector3(0, wh / 2f + fw / 2f, depth / 2f - 0.02f), new Vector3(ww + 2 * fw, fw, depth), 0.035f, 0, 2);
        b.Box(new Vector3(0, -wh / 2f - fw / 2f, depth / 2f - 0.02f), new Vector3(ww + 2 * fw, fw, depth), 0.035f, 0, 2);
        b.Box(new Vector3(-ww / 2f - fw / 2f, 0, depth / 2f - 0.02f), new Vector3(fw, wh, depth), 0.035f, 0, 2);
        b.Box(new Vector3(ww / 2f + fw / 2f, 0, depth / 2f - 0.02f), new Vector3(fw, wh, depth), 0.035f, 0, 2);
        b.Box(new Vector3(0, -wh / 2f - fw - 0.04f, 0.12f), new Vector3(ww + 2 * fw + 0.16f, 0.08f, 0.26f), 0.03f, 0, 2);   // sill
        b.Box(new Vector3(0, 0, 0.05f), new Vector3(0.06f, wh, 0.06f), 0.02f, 0, 2);                                       // mullion
        if (!shop) b.Box(new Vector3(0, wh * 0.18f, 0.05f), new Vector3(ww, 0.05f, 0.06f), 0.02f, 0, 2);
        b.Box(new Vector3(0, 0, 0.015f), new Vector3(ww, wh, 0.02f), 0f, 1, 0);                                           // glass, just proud of the wall
        s_Verts += b.VertexCount;
        return b.Save(name, true);
    }

    static Mesh DoorMesh()
    {
        var b = new RMB();
        const float dw = 1.2f, dh = 2.4f;
        b.Box(new Vector3(0, dh / 2f, 0.03f), new Vector3(dw, dh, 0.08f), 0.03f, 0, 2);
        b.Box(new Vector3(0, dh + 0.08f, 0.06f), new Vector3(dw + 0.3f, 0.16f, 0.14f), 0.04f, 0, 2);
        b.Box(new Vector3(-dw / 2f - 0.08f, dh / 2f, 0.06f), new Vector3(0.14f, dh, 0.14f), 0.04f, 0, 2);
        b.Box(new Vector3(dw / 2f + 0.08f, dh / 2f, 0.06f), new Vector3(0.14f, dh, 0.14f), 0.04f, 0, 2);
        b.Box(new Vector3(0, dh * 0.68f, 0.075f), new Vector3(dw * 0.6f, dh * 0.4f, 0.01f), 0f, 1, 0);
        s_Verts += b.VertexCount;
        return b.Save("s12_door", true);
    }

    // ---------- lamp posts ----------

    static readonly List<Vector3> s_Lamps = new List<Vector3>();

    static void MakeLamps(Transform props, Transform slice)
    {
        s_Lamps.Clear();
        var t = new GameObject("Lamps12").transform; t.SetParent(slice, false);
        var post = new RMB();
        post.Box(new Vector3(0, 0.22f, 0), new Vector3(0.36f, 0.44f, 0.36f), 0.08f, 0, 3);       // foot
        post.Box(new Vector3(0, 1.9f, 0), new Vector3(0.14f, 3.2f, 0.14f), 0.07f, 0, 4);          // round pole
        post.Box(new Vector3(0, 0.52f, 0), new Vector3(0.22f, 0.2f, 0.22f), 0.1f, 0, 4);          // collar
        post.Box(new Vector3(0, 3.48f, 0), new Vector3(0.34f, 0.1f, 0.34f), 0.05f, 0, 3);         // lantern seat
        post.Box(new Vector3(0, 4.03f, 0), new Vector3(0.5f, 0.12f, 0.5f), 0.06f, 0, 3);          // lantern cap
        post.Box(new Vector3(0, 4.16f, 0), new Vector3(0.16f, 0.16f, 0.16f), 0.08f, 0, 3);        // finial
        foreach (var (x, z) in new[] { (-0.17f, -0.17f), (0.17f, -0.17f), (-0.17f, 0.17f), (0.17f, 0.17f) })
            post.Box(new Vector3(x, 3.75f, z), new Vector3(0.04f, 0.5f, 0.04f), 0.02f, 0, 2);       // lantern corners
        post.Box(new Vector3(0, 3.75f, 0), new Vector3(0.3f, 0.48f, 0.3f), 0.05f, 1, 2);          // lantern glass
        s_Verts += post.VertexCount;
        var mesh = post.Save("s12_lamppost", false);
        var kids = new List<Transform>();
        foreach (Transform c in props) if (c.name == "Streetlight") kids.Add(c);
        foreach (Transform c in kids)
        {
            Vector3 p = c.position;
            UnityEngine.Object.DestroyImmediate(c.gameObject);
            var g = Object3D("Streetlight", t, mesh, new[] { mMetalDark, mLantern }, false);
            g.transform.position = p;
            GameObjectUtility.SetStaticEditorFlags(g, StaticEditorFlags.ReflectionProbeStatic);   // not in the bake: its lantern would swallow the lamp's own baked light
            g.AddComponent<Occluder>();
            s_Lamps.Add(p + new Vector3(0, 3.72f, 0));
        }
    }

    // ---------- benches, planters, flower boxes ----------

    static void MakeBenchesAndPlanters(Transform props, Transform dress, Transform slice)
    {
        var t = new GameObject("Furniture12").transform; t.SetParent(slice, false);
        // bench: front toward +z at yaw 0 (the live KayKit bench's yaws then face the same way)
        var wood = new RMB(); var iron = new RMB();
        for (int i = 0; i < 3; i++) wood.Box(new Vector3(0, 0.46f, 0.18f - i * 0.15f), new Vector3(1.7f, 0.05f, 0.12f), 0.022f, 0, 2);
        for (int i = 0; i < 2; i++) wood.Box(new Vector3(0, 0.66f + i * 0.17f, -0.2f), new Vector3(1.7f, 0.12f, 0.045f), 0.02f, 0, 2);
        foreach (float x in new[] { -0.7f, 0.7f })
        {
            iron.Box(new Vector3(x, 0.22f, 0.12f), new Vector3(0.06f, 0.44f, 0.06f), 0.03f, 0, 3);
            iron.Box(new Vector3(x, 0.22f, -0.18f), new Vector3(0.06f, 0.44f, 0.06f), 0.03f, 0, 3);
            iron.Box(new Vector3(x, 0.43f, -0.02f), new Vector3(0.06f, 0.05f, 0.5f), 0.025f, 0, 3);
            iron.Box(new Vector3(x, 0.72f, -0.22f), new Vector3(0.05f, 0.5f, 0.05f), 0.025f, 0, 3);
            iron.Box(new Vector3(x, 0.6f, 0.02f), new Vector3(0.05f, 0.05f, 0.4f), 0.025f, 0, 3);
        }
        var bench = Combine("s12_bench", wood, iron);
        var kids = new List<Transform>();
        foreach (Transform c in props) if (c.name == "Bench" || c.name == "Planter") kids.Add(c);
        foreach (Transform c in kids)
        {
            Vector3 p = c.position; Quaternion r = c.rotation; string n = c.name; Vector3 s = c.lossyScale;
            UnityEngine.Object.DestroyImmediate(c.gameObject);
            if (n == "Bench")
            {
                var g = Object3D("Bench", t, bench, new[] { mBench, mMetalDark }, false);
                g.transform.SetPositionAndRotation(p, Quaternion.Euler(0, r.eulerAngles.y, 0));
            }
            else
            {
                var b = new RMB();
                b.Box(p, s, 0.08f, 0, 3);
                b.Box(p + new Vector3(0, s.y / 2f - 0.03f, 0), new Vector3(s.x + 0.1f, 0.08f, s.z + 0.1f), 0.035f, 0, 2);
                Put("Planter", t, b, new[] { mWoodCream }, true, 0.5f);
            }
        }
        // the flower boxes under the windows and the flower beds: rounded wood
        var boxes = new List<Transform>();
        foreach (Transform c in dress) if (c.name == "FlowerBox" || c.name == "BedEdge") boxes.Add(c);
        foreach (Transform c in boxes)
        {
            Vector3 p = c.position, s = c.lossyScale;
            var b = new RMB();
            b.Box(p, s, 0.05f, 0, 3);
            Put(c.name, t, b, new[] { c.name == "FlowerBox" ? mWoodCream : mWoodNatural }, true, 0.5f);
            UnityEngine.Object.DestroyImmediate(c.gameObject);
        }
    }

    static Mesh Combine(string name, RMB a, RMB b)
    {
        // two builders' meshes as two submeshes of one mesh (no lightmap UVs: probe-lit props)
        var ma = a.Save(name + "_a", false); var mb = b.Save(name + "_b", false);
        var m = new Mesh { name = name };
        var ci = new[] { new CombineInstance { mesh = ma, transform = Matrix4x4.identity }, new CombineInstance { mesh = mb, transform = Matrix4x4.identity } };
        m.CombineMeshes(ci, false, false);
        s_Verts += m.vertexCount;
        return SaveMesh(m, name);
    }

    // ---------- KayKit smoothing, statics ----------

    static void SmoothKayKit(Transform world)
    {
        int n = 0;
        foreach (var mf in world.GetComponentsInChildren<MeshFilter>(true))
        {
            if (mf.sharedMesh == null) continue;
            string p = AssetDatabase.GetAssetPath(mf.sharedMesh);
            if (!p.Contains("/Art/KayKit")) continue;
            mf.sharedMesh = Smooth(mf.sharedMesh);
            n++;
        }
        Debug.Log("WT_SLICE12 smoothed " + n + " KayKit renderers");
    }

    static void StaticScenery(Transform world)
    {
        foreach (var r in world.GetComponentsInChildren<MeshRenderer>(true))
        {
            var g = r.gameObject;
            if ((GameObjectUtility.GetStaticEditorFlags(g) & StaticEditorFlags.ContributeGI) != 0) continue;
            if (r.sharedMaterial != null && r.sharedMaterial.renderQueue >= 2500) continue;   // transparent: not in the bake
            Static(g, false);
        }
    }

    // ---------- CHAR12's characters ----------

    /// <summary>
    /// CHAR12 owns the slice's characters: if a static editor method Slice12Characters.Apply(Scene) exists (any assembly), it is called here, after the
    /// street is built and before the blobs and the bake, to put the new Star, Riff and crew under the scene's roots (Player, Riff, Crew_1..3).
    /// Looked up by reflection, so this builder compiles and runs with or without it.
    /// </summary>
    static void CharactersHook(Scene scene)
    {
        foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
        {
            Type type;
            try { type = asm.GetTypes().FirstOrDefault(x => x.Name == "Slice12Characters"); } catch { continue; }
            if (type == null) continue;
            var m = type.GetMethod("Apply", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static, null, new[] { typeof(Scene) }, null);
            if (m == null) { Debug.LogWarning("WT_SLICE12 Slice12Characters has no static Apply(Scene)"); return; }
            m.Invoke(null, new object[] { scene });
            Debug.Log("WT_SLICE12 characters applied by " + type.FullName + ".Apply");
            return;
        }
        Debug.Log("WT_SLICE12 no Slice12Characters yet: the live characters stay");
    }

    // ---------- contact shadows ----------

    static void MakeBlobs()
    {
        var b = new RMB(); b.Quad(Vector3.zero, 1f);
        var quad = b.Save("s12_blob_quad", false);
        void Blob(string root, float size)
        {
            GameObject owner = null;
            foreach (var g in SceneManager.GetActiveScene().GetRootGameObjects()) if (g.name == root) owner = g;
            if (owner == null) { Debug.LogWarning("WT_SLICE12 no " + root + " for a contact shadow"); return; }
            var s = new GameObject("ContactShadow12");
            s.transform.SetParent(owner.transform, false);
            s.transform.localPosition = new Vector3(0, 0.018f, 0);
            s.transform.localScale = new Vector3(size, 1f, size);
            s.AddComponent<MeshFilter>().sharedMesh = quad;
            var r = s.AddComponent<MeshRenderer>();
            r.sharedMaterial = mBlob;
            r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }
        Blob("Player", 1.15f);
        Blob("Riff", 1.3f);
        for (int i = 1; i <= 3; i++) Blob("Crew_" + i, 1.15f);
    }

    // ---------- light ----------

    sealed class Rig { public Light sun, moon; public GameObject nightLights, pools; public ReflectionProbe probe; public Volume post; public VolumeProfile pm, pn; public Slice12Lighting comp; }

    static Rig MakeLighting()
    {
        var rig = new Rig();
        foreach (var g in SceneManager.GetActiveScene().GetRootGameObjects()) if (g.name == "Sun") UnityEngine.Object.DestroyImmediate(g);
        var lights = new GameObject("Lighting12").transform;

        rig.sun = Dir("Sun12", lights, new Color(1f, 0.87f, 0.7f), 2.1f, new Vector3(34f, 52f, 0f), 0.85f);
        rig.moon = Dir("Moon12", lights, new Color(0.6f, 0.7f, 1f), 0.3f, new Vector3(42f, 205f, 0f), 0.7f);
        rig.moon.gameObject.SetActive(false);

        // night: baked point lights at every lantern, in the shop, and over the string lights (their bulbs glow too)
        rig.nightLights = new GameObject("NightLights12");
        rig.nightLights.transform.SetParent(lights, false);
        foreach (var p in s_Lamps) Point(rig.nightLights.transform, p, new Color(1f, 0.72f, 0.42f), 14f, 11f);
        foreach (float x in new[] { -9f, -5.5f, -2f, 1.2f, -11.5f }) Point(rig.nightLights.transform, new Vector3(x, 2.7f, 10.4f), new Color(1f, 0.78f, 0.52f), 7f, 10f);
        rig.nightLights.SetActive(false);

        // night pools: soft warm discs on the ground under every lantern and before the shop windows (URP Unlit, additive), shown only at night.
        // The baked lamp light is in the night lightmaps too; the discs make the pools read at a glance on the wet street, in both tiers.
        rig.pools = new GameObject("NightPools12");
        rig.pools.transform.SetParent(lights, false);
        var pool = PoolMaterial();
        var pq = new RMB(); pq.Quad(Vector3.zero, 1f);
        var poolMesh = pq.Save("s12_pool_quad", false);
        void Pool(Vector3 at, float sx, float sz, float alpha)
        {
            var g = new GameObject("Pool"); g.transform.SetParent(rig.pools.transform, false);
            g.transform.position = at; g.transform.localScale = new Vector3(sx, 1f, sz);
            g.AddComponent<MeshFilter>().sharedMesh = poolMesh;
            var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = pool;
            r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            var b2 = new MaterialPropertyBlock(); b2.SetColor("_BaseColor", new Color(1f, 0.66f, 0.36f, alpha)); r.SetPropertyBlock(b2);
        }
        foreach (var p in s_Lamps) Pool(new Vector3(p.x, 0.014f, p.z), 7.5f, 7.5f, 0.55f);
        foreach (float x in new[] { -11f, -7f, -3f, 1f }) Pool(new Vector3(x, 0.014f, 6.9f), 4.6f, 3.2f, 0.4f);
        rig.pools.SetActive(false);

        // probes: a 2 m grid over the street at three heights, none inside the shop front wall, plus the stage deck
        var lpg = new GameObject("LightProbes12").AddComponent<LightProbeGroup>();
        lpg.transform.SetParent(lights, false);
        var pts = new List<Vector3>();
        for (float x = -14f; x <= 14.01f; x += 2f)
            for (float z = -14f; z <= 14.01f; z += 2f)
            {
                if (z > 7.6f && z < 8.8f && x > -13.6f && x < 3.6f) continue;
                if (z > 15f) continue;
                foreach (float y in new[] { 0.4f, 1.4f, 2.8f }) pts.Add(new Vector3(x, y, z));
            }
        for (float x = 5f; x <= 13.01f; x += 2f) for (float z = 8f; z <= 12.01f; z += 2f) { pts.Add(new Vector3(x, 0.9f, z)); pts.Add(new Vector3(x, 1.9f, z)); }
        lpg.probePositions = pts.ToArray();

        var rp = new GameObject("ReflectionProbe12").AddComponent<ReflectionProbe>();
        rp.transform.SetParent(lights, false);
        rp.transform.position = new Vector3(0, 2.6f, 2f);
        rp.mode = ReflectionProbeMode.Baked;
        rp.size = new Vector3(44f, 16f, 40f);
        rp.resolution = 256;
        rp.hdr = true;
        rp.boxProjection = false;
        rp.importance = 1;
        rig.probe = rp;

        // post: the scene's global volume takes the slice's own profiles
        rig.pm = Profile("Slice12_Morning", false);
        rig.pn = Profile("Slice12_Night", true);
        foreach (var v in UnityEngine.Object.FindObjectsByType<Volume>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (v.isGlobal) rig.post = v;
        if (rig.post == null) { rig.post = new GameObject("Post Volume").AddComponent<Volume>(); rig.post.isGlobal = true; }
        rig.post.sharedProfile = rig.pm;

        // render settings: HDRI sky, ambient and reflections from it
        RenderSettings.skybox = mSkyMorning;
        RenderSettings.ambientMode = AmbientMode.Skybox;
        RenderSettings.ambientIntensity = 1f;
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
        RenderSettings.defaultReflectionResolution = 128;
        RenderSettings.reflectionIntensity = 1f;
        RenderSettings.fog = false;
        RenderSettings.sun = rig.sun;

        var cam = Camera.main;
        if (cam != null) { cam.clearFlags = CameraClearFlags.Skybox; cam.farClipPlane = 200f; }

        var comp = new GameObject("Slice12").AddComponent<Slice12Lighting>();
        comp.skyMorning = mSkyMorning; comp.skyNight = mSkyNight;
        comp.probe = rp; comp.sun = rig.sun; comp.moon = rig.moon;
        comp.post = rig.post; comp.postMorning = rig.pm; comp.postNight = rig.pn;
        comp.materials = s_Sets.ToArray();
        comp.onlyNight = new[] { rig.pools };
        rig.comp = comp;
        return rig;
    }

    static Light Dir(string name, Transform parent, Color c, float intensity, Vector3 euler, float shadowStrength)
    {
        var g = new GameObject(name); g.transform.SetParent(parent, false);
        g.transform.rotation = Quaternion.Euler(euler);
        var l = g.AddComponent<Light>();
        l.type = LightType.Directional;
        l.color = c; l.intensity = intensity;
        l.shadows = LightShadows.Soft; l.shadowStrength = shadowStrength;
        l.shadowBias = 0.05f; l.shadowNormalBias = 0.4f;
        l.lightmapBakeType = LightmapBakeType.Mixed;
        l.bounceIntensity = 1f;
        var data = g.GetComponent<UniversalAdditionalLightData>();
        if (data == null) data = g.AddComponent<UniversalAdditionalLightData>();
        data.softShadowQuality = SoftShadowQuality.High;
        return l;
    }

    static void Point(Transform parent, Vector3 p, Color c, float intensity, float range)
    {
        var g = new GameObject("Lamp"); g.transform.SetParent(parent, false); g.transform.position = p;
        var l = g.AddComponent<Light>();
        l.type = LightType.Point; l.color = c; l.intensity = intensity; l.range = range;
        l.lightmapBakeType = LightmapBakeType.Baked;
        l.shadows = LightShadows.Soft; l.shadowRadius = 0.12f;
        l.bounceIntensity = 1f;
    }

    static Material PoolMaterial()
    {
        string path = MatDir + "/s12_lamp_pool.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        var sh = Shader.Find("Universal Render Pipeline/Unlit");
        if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); }
        m.shader = sh;
        m.shaderKeywords = new[] { "_SURFACE_TYPE_TRANSPARENT" };
        m.SetTexture("_BaseMap", Tex("blob_shadow"));
        m.SetColor("_BaseColor", new Color(1f, 0.66f, 0.36f, 0.5f));
        m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 2f);   // additive
        m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.One);
        m.SetFloat("_SrcBlendAlpha", (float)BlendMode.Zero); m.SetFloat("_DstBlendAlpha", (float)BlendMode.One);
        m.SetFloat("_ZWrite", 0f);
        m.SetOverrideTag("RenderType", "Transparent");
        m.renderQueue = (int)RenderQueue.Transparent - 60;
        m.SetShaderPassEnabled("ShadowCaster", false);
        EditorUtility.SetDirty(m);
        return m;
    }

    static VolumeProfile Profile(string name, bool night)
    {
        string path = SetDir + "/" + name + ".asset";
        AssetDatabase.DeleteAsset(path);
        var p = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(p, path);
        var tone = p.Add<Tonemapping>(); tone.mode.Override(TonemappingMode.ACES);
        var bloom = p.Add<Bloom>();
        bloom.threshold.Override(night ? 0.85f : 1.05f); bloom.intensity.Override(night ? 0.85f : 0.3f);
        bloom.scatter.Override(night ? 0.72f : 0.6f); bloom.tint.Override(new Color(1f, 0.9f, 0.82f)); bloom.highQualityFiltering.Override(false);
        var grade = p.Add<ColorAdjustments>();
        grade.postExposure.Override(night ? 0.45f : 0.35f); grade.contrast.Override(night ? 14f : 10f); grade.saturation.Override(night ? 16f : 14f);
        var wb = p.Add<WhiteBalance>(); wb.temperature.Override(night ? -10f : 5f); wb.tint.Override(night ? 4f : 3f);
        var smh = p.Add<ShadowsMidtonesHighlights>();
        smh.shadows.Override(night ? new Vector4(0.85f, 0.9f, 1.2f, 0f) : new Vector4(0.9f, 0.92f, 1.1f, 0f));
        smh.highlights.Override(night ? new Vector4(1.08f, 1.0f, 0.92f, 0f) : new Vector4(1.05f, 1.0f, 0.94f, 0f));
        var vig = p.Add<Vignette>(); vig.intensity.Override(night ? 0.26f : 0.16f); vig.smoothness.Override(0.45f);
        foreach (var c in p.components) AssetDatabase.AddObjectToAsset(c, p);
        EditorUtility.SetDirty(p);
        return p;
    }

    // ---------- the two bakes ----------

    static LightingSettings Settings()
    {
        string path = LightDir + "/Slice12.lighting";
        var s = AssetDatabase.LoadAssetAtPath<LightingSettings>(path);
        if (s == null) { s = new LightingSettings { name = "Slice12" }; AssetDatabase.CreateAsset(s, path); }
        s.bakedGI = true; s.realtimeGI = false;
        s.mixedBakeMode = MixedLightingMode.IndirectOnly;
        s.lightmapper = Arg("-cpuBake") != null ? LightingSettings.Lightmapper.ProgressiveCPU : LightingSettings.Lightmapper.ProgressiveGPU;
        s.lightmapResolution = float.Parse(Arg("-lmRes") ?? "10", System.Globalization.CultureInfo.InvariantCulture);
        s.lightmapPadding = 4;
        s.lightmapMaxSize = 1024;
        s.directionalityMode = LightmapsMode.NonDirectional;
        s.lightmapCompression = LightmapCompression.NormalQuality;
        s.ao = true; s.aoMaxDistance = 1.2f; s.aoExponentIndirect = 1f; s.aoExponentDirect = 0f;
        s.maxBounces = 2;
        s.directSampleCount = 32; s.indirectSampleCount = int.Parse(Arg("-lmSamples") ?? "256"); s.environmentSampleCount = 256;
        s.filteringMode = LightingSettings.FilterMode.Auto;
        EditorUtility.SetDirty(s);
        return s;
    }

    static void SwapForNight(bool night)
    {
        foreach (var r in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var m = r.sharedMaterials; bool changed = false;
            for (int i = 0; i < m.Length; i++)
            {
                if (m[i] == null) continue;
                foreach (var s in s_Sets)
                {
                    if (s.nightPretty == null) continue;
                    if (night && m[i] == s.dayPretty) { m[i] = s.nightPretty; changed = true; break; }
                    if (!night && m[i] == s.nightPretty) { m[i] = s.dayPretty; changed = true; break; }
                }
            }
            if (changed) r.sharedMaterials = m;
        }
    }

    static void SetTime(Rig rig, bool night)
    {
        SwapForNight(night);
        rig.sun.gameObject.SetActive(!night);
        rig.moon.gameObject.SetActive(night);
        rig.nightLights.SetActive(night);
        rig.pools.SetActive(false);   // not in the bake (unlit, not static); the component shows them at night
        RenderSettings.sun = night ? rig.moon : rig.sun;
        RenderSettings.skybox = night ? mSkyNight : mSkyMorning;
        rig.post.sharedProfile = night ? rig.pn : rig.pm;
    }

    static void BakeBoth(Rig rig)
    {
        Lightmapping.lightingSettings = Settings();
        var t0 = DateTime.Now;
        // night first: its results are copied out, then the morning bake becomes the scene's own lighting data
        SetTime(rig, true);
        if (!Lightmapping.Bake()) throw new Exception("night bake failed");
        Debug.Log("WT_SLICE12 night bake " + (DateTime.Now - t0).TotalSeconds.ToString("0") + " s, lightmaps " + LightmapSettings.lightmaps.Length
            + " size " + (LightmapSettings.lightmaps.Length > 0 && LightmapSettings.lightmaps[0].lightmapColor != null ? LightmapSettings.lightmaps[0].lightmapColor.width : 0)
            + " settings maxSize " + Lightmapping.lightingSettings.lightmapMaxSize + " res " + Lightmapping.lightingSettings.lightmapResolution);
        var data = ScriptableObject.CreateInstance<Slice12NightData>();
        string nd = LightDir + "/Night";
        foreach (var old in AssetDatabase.FindAssets("", new[] { nd })) AssetDatabase.DeleteAsset(AssetDatabase.GUIDToAssetPath(old));
        var maps = new List<Texture2D>();
        for (int i = 0; i < LightmapSettings.lightmaps.Length; i++)
        {
            string src = AssetDatabase.GetAssetPath(LightmapSettings.lightmaps[i].lightmapColor);
            string dst = nd + "/night_lightmap_" + i + Path.GetExtension(src);
            if (!AssetDatabase.CopyAsset(src, dst)) throw new Exception("copy " + src);
            maps.Add(AssetDatabase.LoadAssetAtPath<Texture2D>(dst));
        }
        data.lightmaps = maps.ToArray();
        var lp = LightmapSettings.lightProbes;
        if (lp != null)
        {
            var sh = lp.bakedProbes;
            data.probeCount = sh.Length;
            data.probes = new float[sh.Length * 27];
            for (int i = 0; i < sh.Length; i++) Slice12Lighting.ToFloats(sh[i], data.probes, i * 27);
        }
        data.ambient = new float[27];
        Slice12Lighting.ToFloats(RenderSettings.ambientProbe, data.ambient, 0);
        string rsrc = rig.probe.bakedTexture != null ? AssetDatabase.GetAssetPath(rig.probe.bakedTexture) : null;
        Cubemap nightReflect = null;
        if (!string.IsNullOrEmpty(rsrc))
        {
            string rdst = nd + "/night_reflection" + Path.GetExtension(rsrc);
            if (AssetDatabase.CopyAsset(rsrc, rdst)) nightReflect = AssetDatabase.LoadAssetAtPath<Cubemap>(rdst);
        }
        AssetDatabase.CreateAsset(data, nd + "/Slice12NightData.asset");

        var t1 = DateTime.Now;
        SetTime(rig, false);
        if (!Lightmapping.Bake()) throw new Exception("morning bake failed");
        Debug.Log("WT_SLICE12 morning bake " + (DateTime.Now - t1).TotalSeconds.ToString("0") + " s, lightmaps " + LightmapSettings.lightmaps.Length
            + ", probes " + (LightmapSettings.lightProbes != null ? LightmapSettings.lightProbes.count : 0) + ", night probes " + data.probeCount);
        rig.comp.night = data;
        rig.comp.reflectNight = nightReflect;
        EditorUtility.SetDirty(rig.comp);
        AssetDatabase.SaveAssets();
    }

    static void SaveScene(Scene scene)
    {
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new Exception("could not save " + ScenePath);
        if (File.ReadAllText(ScenePath).Contains("--- !u!115 ")) throw new Exception(ScenePath + " has an embedded MonoScript");
    }

    // ---------- editor shots (morning and night, the follow camera's spawn view and a few more) ----------

    static void Shots()
    {
        string outDir = Arg("-previewOut") ?? "Temp/slice12";
        Directory.CreateDirectory(outDir);
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var cam = Camera.main;
        var follow = cam.GetComponent<FollowCamera>();
        var comp = UnityEngine.Object.FindFirstObjectByType<Slice12Lighting>();
        var rt = new RenderTexture(1366, 768, 24, RenderTextureFormat.ARGB32) { antiAliasing = 2 };
        var idle = WorldArtBuilder.KayClip("Idle_A");
        foreach (var a in UnityEngine.Object.FindObjectsByType<Animator>(FindObjectsSortMode.None)) if (a.avatar != null && a.avatar.isHuman) idle.SampleAnimation(a.gameObject, 0.4f);
        Vector3 off = follow != null ? follow.offset : new Vector3(0, 6.6f, -11.4f);
        Quaternion look = follow != null ? follow.FollowRotation : Quaternion.LookRotation(-off, Vector3.up);
        string only = Arg("-previewShots");
        void Shot(string name, Vector3 pos, Quaternion rot, float fov = 44f)
        {
            if (only != null && !only.Split(',').Any(n => name.StartsWith(n))) return;
            cam.transform.SetPositionAndRotation(pos, rot);
            cam.fieldOfView = fov;
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var t = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            t.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            t.Apply();
            File.WriteAllBytes(Path.Combine(outDir, name + ".png"), t.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(t);
            RenderTexture.active = null;
            cam.targetTexture = null;
        }
        var nightData = comp != null ? comp.night : null;
        foreach (bool night in new[] { false, true })
        {
            string tag = night ? "night" : "day";
            if (comp != null)
            {
                // the same switch the game does at run time
                if (night && nightData != null)
                {
                    LightmapSettings.lightmaps = nightData.lightmaps.Select(x => new LightmapData { lightmapColor = x }).ToArray();
                    if (LightmapSettings.lightProbes != null && nightData.probeCount == LightmapSettings.lightProbes.count)
                    {
                        var sh = new SphericalHarmonicsL2[nightData.probeCount];
                        for (int i = 0; i < sh.Length; i++) for (int c = 0; c < 3; c++) for (int k = 0; k < 9; k++) sh[i][c, k] = nightData.probes[i * 27 + c * 9 + k];
                        LightmapSettings.lightProbes.bakedProbes = sh;
                    }
                    var amb = new SphericalHarmonicsL2();
                    for (int c = 0; c < 3; c++) for (int k = 0; k < 9; k++) amb[c, k] = nightData.ambient[c * 9 + k];
                    RenderSettings.ambientProbe = amb;
                    if (comp.reflectNight != null && comp.probe != null) { comp.probe.bakedTexture = comp.reflectNight; RenderSettings.customReflectionTexture = comp.reflectNight; RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom; }
                }
                RenderSettings.skybox = night ? comp.skyNight : comp.skyMorning;
                if (comp.sun != null) comp.sun.gameObject.SetActive(!night);
                if (comp.moon != null) comp.moon.gameObject.SetActive(night);
                RenderSettings.sun = night ? comp.moon : comp.sun;
                if (comp.post != null) comp.post.sharedProfile = night ? comp.postNight : comp.postMorning;
                foreach (var g in comp.onlyNight) if (g != null) g.SetActive(night);
                foreach (var r in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                {
                    var m = r.sharedMaterials; bool ch = false;
                    for (int i = 0; i < m.Length; i++)
                        foreach (var s in comp.materials)
                        {
                            if (s.nightPretty == null) continue;
                            if (night && m[i] == s.dayPretty) { m[i] = s.nightPretty; ch = true; break; }
                        }
                    if (ch) r.sharedMaterials = m;
                }
            }
            Shot("s12_" + tag + "_spawn", new Vector3(0, 0, -7.6f) + off, look);
            Shot("s12_" + tag + "_shop", new Vector3(-6, 0, 3) + off, look);
            Shot("s12_" + tag + "_plaza", new Vector3(0, 0, 2) + off, look);
            Shot("s12_" + tag + "_stage", new Vector3(9, 0, 5.5f) + off, look);
            Shot("s12_" + tag + "_overview", new Vector3(0, 30, -34), Quaternion.Euler(33, 0, 0), 40f);
            Shot("s12_" + tag + "_low", new Vector3(-3, 1.6f, -2.5f), Quaternion.Euler(4, 10, 0), 50f);
        }
    }
}
