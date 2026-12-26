// Phase 12 (TOWN12): the town preview, Assets/World/Scenes/Town12_Preview.unity, built to the owner's art target (unity_team/shots/phase12/
// 12_TARGET_town_reference.jpg, direction only) and the advisor's 20:05 sections A and B. NOT in the build list: a scratch build adds it with
// -worldScenes and only ?wt_test&wt_goto=town12 opens it (Art12/Scripts/Town12Goto.cs). It becomes the base of 12.2.
//
//   Unity.exe -batchmode -projectPath world_tour_unity -buildTarget WebGL -executeMethod Town12Builder.CreateAll [-lmRes 4] [-thenPreview -previewOut <dir>]
//   Unity.exe -batchmode -projectPath world_tour_unity -buildTarget WebGL -executeMethod Town12Builder.CreateNoBake
//   Unity.exe -batchmode -projectPath world_tour_unity -buildTarget WebGL -executeMethod Town12Builder.Preview -previewOut <dir>   (editor stills, day only)
//   scratch web build: Slice12CoffeeBuilder.BuildScratch -buildOut D:/repos/scratchbuild/... -worldScenes "<default list>;Assets/World/Scenes/Town12_Preview.unity"
//
// Everything new lives under Assets/World/Art12/ (textures and materials with a t12_ prefix next to the slice's; meshes, lighting sets and profiles under
// Art12/Town12/) plus the scene and its own lighting folder. It reuses Slice12Kit (rounded boxes, lathes, extrusions, strips, PBR materials, fast twins),
// the slice's texture sets and HDRI skies, and CHAR12's character prefabs as stand-ins (read only). No live scene, builder, material or profile is written.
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
using WorldTour.World.Art12;
using static Slice12Kit;

public static partial class Town12Builder   // 12.3 (V12A): partial, so the venue builders (Town12Builder.Venue*.cs) reuse the town kit
{
    public const string ScenePath = "Assets/World/Scenes/Town12_Preview.unity";
    const string PipelinePath = "Assets/World/Settings/UniversalRP_3D.asset";
    const string T12 = Root + "/Town12", MeshOut = T12 + "/Meshes", LightOut = T12 + "/Lighting", SetOut = T12 + "/Settings";
    const string CharDir = Root + "/Characters/Prefabs";

    static string Arg(string name)
    {
        var a = Environment.GetCommandLineArgs();
        for (int i = 0; i < a.Length - 1; i++) if (a[i] == name) return a[i + 1];
        return null;
    }
    static bool Flag(string name) { return Environment.GetCommandLineArgs().Contains(name); }

    // ---------- entry points ----------

    public static void CreateAll() { Run("Town12Builder.CreateAll", () => { Build(true); if (Flag("-thenPreview")) Shots(); }); }
    public static void CreateNoBake() { Run("Town12Builder.CreateNoBake", () => { Build(false); if (Flag("-thenPreview")) Shots(); }); }
    public static void Preview() { Run("Town12Builder.Preview", Shots); }

    /// <summary>12.2 (TOWN12c): shadow check. Logs the sun's bake output, the pipeline's shadow support and renders the street view three ways (as saved, as a mixed light, as a realtime light).</summary>
    public static void Diag() { Run("Town12Builder.Diag", DiagStep); }

    static void DiagStep()
    {
        string outDir = Arg("-previewOut") ?? "Temp/town12";
        Directory.CreateDirectory(outDir);
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        var cam = Camera.main;
        Light sun = null;
        foreach (var l in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var bo = l.bakingOutput;
            Debug.Log("WT_TOWN12_DIAG light=" + l.name + " active=" + l.gameObject.activeInHierarchy + " type=" + l.type + " bakeType=" + l.lightmapBakeType + " out.isBaked=" + bo.isBaked
                + " out.type=" + bo.lightmapBakeType + " out.mixed=" + bo.mixedLightingMode + " shadows=" + l.shadows + " strength=" + l.shadowStrength);
            if (l.name == "SunDay") sun = l;
        }
        Debug.Log("WT_TOWN12_DIAG pipeline=" + (urp != null ? urp.name : "null") + " mainShadows=" + (urp != null && urp.supportsMainLightShadows) + " dist=" + (urp != null ? urp.shadowDistance : 0)
            + " features.mixed=" + SupportedRenderingFeatures.active.mixedLightingModes + " features.bake=" + SupportedRenderingFeatures.active.lightmapBakeTypes
            + " quality.shadows=" + QualitySettings.shadows + " sun=" + (RenderSettings.sun != null ? RenderSettings.sun.name : "null") + " lightmaps=" + LightmapSettings.lightmaps.Length);
        int w = 960, h = 540;
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 2 };
        var pose = Poses.First(q => q.name == "street_day");
        void Snap(string tag)
        {
            cam.transform.SetPositionAndRotation(pose.pos, Quaternion.Euler(pose.euler));
            cam.fieldOfView = pose.fov; cam.targetTexture = rt; cam.Render(); cam.Render();
            RenderTexture.active = rt;
            var tx = new Texture2D(w, h, TextureFormat.RGB24, false);
            tx.ReadPixels(new Rect(0, 0, w, h), 0, 0); tx.Apply();
            File.WriteAllBytes(Path.Combine(outDir, "diag_" + tag + ".png"), tx.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tx);
            RenderTexture.active = null; cam.targetTexture = null;
            Debug.Log("WT_TOWN12_DIAG snap=" + tag + " features.mixed=" + SupportedRenderingFeatures.active.mixedLightingModes);
        }
        Snap("saved");
        int casters = 0, receivers = 0, all = 0; Renderer big = null; float bigSize = 0f;
        foreach (var r in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            all++; if (r.shadowCastingMode != ShadowCastingMode.Off) casters++; if (r.receiveShadows) receivers++;
            float s = r.bounds.size.magnitude; if (r.shadowCastingMode != ShadowCastingMode.Off && s > bigSize) { bigSize = s; big = r; }
        }
        Debug.Log("WT_TOWN12_DIAG renderers=" + all + " casters=" + casters + " receivers=" + receivers + " biggestCaster=" + (big != null ? big.name + " " + big.bounds.size : "none")
            + " nearOffset=" + QualitySettings.shadowNearPlaneOffset + " proj=" + QualitySettings.shadowProjection + " cascades=" + urp.shadowCascadeCount + " res=" + urp.mainLightShadowmapResolution
            + " depthBias=" + urp.shadowDepthBias + " normalBias=" + urp.shadowNormalBias + " sunLayers=" + sun.renderingLayerMask + " sunCull=" + sun.cullingMask);
        var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.transform.position = V(-30f, 1.5f, 12.4f); cube.transform.localScale = V(1f, 3f, 1f);
        Snap("cube");
        sun.shadows = LightShadows.Hard; Snap("hard"); sun.shadows = LightShadows.Soft;
        urp.shadowCascadeCount = 1; Snap("cascade1"); urp.shadowCascadeCount = 2;
        var vol = UnityEngine.Object.FindFirstObjectByType<Volume>(); if (vol != null) { vol.enabled = false; Snap("no_post"); vol.enabled = true; }
        var lpg = UnityEngine.Object.FindFirstObjectByType<LightProbeGroup>();
        var maps = LightmapSettings.lightmaps; LightmapSettings.lightmaps = new LightmapData[0]; Snap("no_lightmaps"); LightmapSettings.lightmaps = maps;
        var ld = sun.GetComponent<UniversalAdditionalLightData>();
        Debug.Log("WT_TOWN12_DIAG lightdata=" + (ld != null) + (ld != null ? " pipeSettings=" + ld.usePipelineSettings + " soft=" + ld.softShadowQuality + " layers=" + ld.renderingLayers + " shadowLayers=" + ld.shadowRenderingLayers : "")
            + " sunPos=" + sun.transform.position + " sunRot=" + sun.transform.eulerAngles + " sunScale=" + sun.transform.lossyScale + " parent=" + (sun.transform.parent != null ? sun.transform.parent.name + " " + sun.transform.parent.position + " " + sun.transform.parent.lossyScale : "none"));
    }

    /// <summary>Runs a step with the 3D pipeline active, then puts QualitySettings and GraphicsSettings back byte for byte (as the slice builder does).</summary>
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

    static void Folder(string d)
    {
        if (AssetDatabase.IsValidFolder(d)) return;
        string parent = Path.GetDirectoryName(d).Replace('\\', '/');
        Folder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(d));
    }

    // ---------- materials ----------

    static readonly List<Slice12Lighting.MatSet> s_Sets = new List<Slice12Lighting.MatSet>();
    static readonly Dictionary<Material, Slice12Lighting.MatSet> s_SetOf = new Dictionary<Material, Slice12Lighting.MatSet>();

    static Material Reg(Material day, Material night = null, bool fastTwin = true)
    {
        if (s_SetOf.ContainsKey(day)) return day;
        var s = new Slice12Lighting.MatSet { dayPretty = day, nightPretty = night };
        if (fastTwin) { s.dayFast = FastTwin(day); if (night != null) s.nightFast = FastTwin(night); }
        s_Sets.Add(s); s_SetOf[day] = s;
        return day;
    }

    static Material P(string name, string tex, string hex, float tile, float nrm = 1f, float smooth = 1f, string albedo = null)
    { return Reg(Pbr("t12_" + name, tex, Hex(hex), tile, nrm, smooth, null, albedo)); }
    static Material C(string name, string hex, float smooth = 0.35f, float metal = 0f)
    { return Reg(Plain("t12_" + name, Hex(hex), smooth, metal)); }

    // ground
    static Material mCobble, mBrickPave, mSidewalk, mCurb, mGrass, mGrassHill, mPath, mSand, mDirt, mWater, mFall, mRoad, mFieldA, mFieldB, mFieldC;
    // walls
    static Material mBrickRed, mBrickMix, mBrickOld, mBrickTan, mSidingPink, mPlasterYellow, mPlasterTan, mPlasterPale, mPlasterMint, mStone, mTrimWhite, mTrimCream,
        mPlasterPeach, mPlasterBlue, mPlasterLilac;
    // roofs
    static Material mShingleRed, mShingleBrown, mShingleGrey, mShingleTan, mShingleGreen, mRoofFlat;
    static Material mShingleGreyL, mShingleBrownL, mShingleGreenL;   // 12.3 (HILL12): lighter shingles for the fillers (back rows, outskirts, row ends)
    // wood and metal
    static Material mWood, mWoodDark, mWoodWhite, mWoodTeal, mWoodGreen, mWoodRed, mWoodNavy, mIron, mBrass, mSteel, mTrunk;
    // fabric
    static Material aRedWhite, aMintWhite, aTealWhite, aYellowWhite, aBlueWhite, aPeachWhite, aRed, aTeal, aCloth;
    // plants
    static Material mLeaf1, mLeaf2, mLeaf3, mHedge, mBedSoil, mHedgeHill, mGrassStripe;
    // 12.2 (TOWN12d): leaf cards (alpha-tested clusters of leaves, a procedural texture) in three greens, and the hill's own quieter palette
    static Material mCard1, mCard2, mCard3, mHillLeaf1, mHillLeaf2, mHillLeaf3, mHillTrunk;
    static Material mTree;   // 12.2 (TOWN12e): the town trees' one material (atlas: foliage tiles and bark)
    static Material[] mHillWalls, mHillRoofs;
    static bool s_HillLeaves;   // Tree() takes the hill palette (lighter, cooler, less saturated) while this is set
    static Material[] mFlowers;
    // glass and light
    static Material mGlassWin, mGlassWinB, mGlassShop, mInterior, mLantern, mBulb, mClock;
    // paint
    static Material cRed, cYellow, cGreen, cBlue, cPink, cWhite, cBlack, cOrange, cPurple, cBrown, cGrey, cBusPink, cTyre, cDuck, cBeak, cRock, cTeal, cMint, cSkin, cNavy, cPencil;
    static Material mBlob, mPool;
    static Material mSkyDay, mSkySunset, mSkyNight;

    static void MakeMaterials()
    {
        s_Sets.Clear(); s_SetOf.Clear();
        mCobble = P("cobble", "cobble", "#f3d9c0", 2.2f, 1f, 0.8f);
        mBrickPave = P("brickpave", "brickpave", "#ffb08a", 1.6f, 1f, 0.8f);
        mSidewalk = P("sidewalk", "ashlar", "#e6dccd", 3f, 0.9f, 0.7f);
        mCurb = P("curb", "ashlar", "#ddd6cf", 1.2f, 1.2f, 0.7f);
        mRoad = P("road", "cobble", "#d9c1ad", 2.0f, 1f, 0.8f);
        // 12.2 (TOWN12c): park grass darker and yellower; the hill warmer and less saturated, with fields in three other greens
        mGrass = Reg(Pbr("t12_grass", "grass", Hex("#b4ba66"), 2.0f, 1.3f, 0.5f));
        // 12.2 (TOWN12d): the hill lighter, cooler and less saturated (a backdrop); its fields only a shade apart, so they read as a soft patchwork
        mGrassHill = Reg(Pbr("t12_grass_hill", "grass", Hex("#cbccb0"), 3f, 0.7f, 0.4f));
        mFieldA = Reg(Pbr("t12_field_a", "grass", Hex("#d3cfb2"), 3f, 0.6f, 0.4f));   // pale straw
        mFieldB = Reg(Pbr("t12_field_b", "grass", Hex("#c2c6ac"), 3f, 0.6f, 0.4f));   // sage
        mFieldC = Reg(Pbr("t12_field_c", "grass", Hex("#d3d6bf"), 4f, 0.6f, 0.4f));   // pale mown
        mPath = Reg(Pbr("t12_path", "sand", Hex("#e6c398"), 1.4f, 1.3f, 0.45f));   // 12.2 (TOWN12c): warm gravel (park paths, hill footpaths)
        mGrassStripe = Reg(Pbr("t12_grass_stripe", "grass", Hex("#c3c374"), 2.0f, 1.2f, 0.5f));   // the lighter mown bands
        mSand = P("sand", "sand", "#fff3dc", 2.5f, 1f, 0.6f);
        mDirt = P("dirt", "sand", "#c9a27a", 2.5f, 1f, 0.5f);
        mWater = Reg(Plain("t12_water", Hex("#25505e"), 0.97f));   // 12.2 (TOWN12c): darker, so the sky's reflection reads
        mFall = Reg(Plain("t12_water_fall", Hex("#b9dcea"), 0.95f));   // BUILD32: falling water, pale and glossy

        mBrickRed = P("brick_red", "brick_red3", "#ffffff", 2f);
        mBrickMix = P("brick_mix", "brick_mix", "#ffffff", 2f);
        mBrickOld = P("brick_old", "brick_red", "#ffe3d6", 2f);
        mBrickTan = P("brick_tan", "brick_tan", "#ffe0b8", 2f);
        mSidingPink = P("siding_pink", "siding", "#f6a9bd", 2.4f, 1.2f, 0.8f);
        mPlasterYellow = P("plaster_yellow", "plaster2", "#ffd659", 3f, 0.8f);
        mPlasterTan = P("plaster_tan", "plaster2", "#e9c493", 3f, 0.8f);
        mPlasterPale = P("plaster_pale", "plaster2", "#eef2ee", 3f, 0.8f);
        mPlasterMint = P("plaster_mint", "plaster2", "#bfe8d2", 3f, 0.8f);
        mPlasterPeach = P("plaster_peach", "plaster2", "#ffc6a5", 3f, 0.8f);
        mPlasterBlue = P("plaster_blue", "plaster2", "#b9d3f0", 3f, 0.8f);
        mPlasterLilac = P("plaster_lilac", "plaster2", "#dccff5", 3f, 0.8f);
        mStone = P("stone", "ashlar", "#f2e3c6", 3.2f, 1.1f, 0.8f);
        mTrimWhite = P("trim_white", "plaster", "#fffaf2", 2f, 0.5f);
        mTrimCream = P("trim_cream", "plaster", "#fbe8cf", 2f, 0.5f);

        mShingleRed = P("shingle_red", "shingle", "#b65a44", 2.2f, 1.2f, 0.8f);
        mShingleBrown = P("shingle_brown", "shingle", "#8c5b48", 2.2f, 1.2f, 0.8f);
        mShingleGrey = P("shingle_grey", "shingle", "#7b8796", 2.2f, 1.2f, 0.8f);
        mShingleTan = P("shingle_tan", "shingle", "#c89a6a", 1.6f, 1.2f, 0.8f);
        mShingleGreen = P("shingle_green", "shingle", "#6f9a83", 2.2f, 1.2f, 0.8f);
        mShingleGreyL = P("shingle_grey_l", "shingle", "#aab5c3", 2.2f, 1.2f, 0.8f);
        mShingleBrownL = P("shingle_brown_l", "shingle", "#bb8369", 2.2f, 1.2f, 0.8f);
        mShingleGreenL = P("shingle_green_l", "shingle", "#93bba4", 2.2f, 1.2f, 0.8f);
        mRoofFlat = P("roof_flat", "ashlar", "#ece3d4", 3f, 0.5f, 0.3f);   // 12.2 (POLISH12, advisor 07:20): a light warm stone (r7 #9a979a read as dark slabs from the play camera)

        mWood = Reg(Pbr("t12_wood", "wood", Hex("#e8c7a8"), 2f));
        mWoodDark = Reg(Pbr("t12_wood_dark", "wood", Hex("#9a6a4c"), 1.5f));
        mWoodWhite = Reg(Pbr("t12_wood_white", "wood", Hex("#fffaf2"), 2f, 0.6f));
        mWoodTeal = Reg(Pbr("t12_wood_teal", "wood", Hex("#3f9e98"), 2f, 0.8f));
        mWoodGreen = Reg(Pbr("t12_wood_green", "wood", Hex("#3b7a5c"), 2f, 0.8f));
        mWoodRed = Reg(Pbr("t12_wood_red", "wood", Hex("#c0413d"), 2f, 0.8f));
        mWoodNavy = Reg(Pbr("t12_wood_navy", "wood", Hex("#3a4f7a"), 2f, 0.8f));
        mTrunk = Reg(Pbr("t12_trunk", "wood", Hex("#7a5a44"), 1.2f, 1.3f, 0.5f));
        mIron = Reg(Pbr("t12_iron", "metal", Hex("#2a2f33"), 1f, 0.5f, 0.75f));
        mBrass = Reg(Pbr("t12_brass", "metal", Hex("#e3bd72"), 0.6f, 0.4f, 1f));
        mSteel = Reg(Pbr("t12_steel", "metal", Hex("#c4c9cf"), 1f, 0.4f, 0.9f));

        Material Awn(string n, string alb) { return Reg(Pbr("t12_" + n, "linen", Color.white, 1f, 0.8f, 0.8f, null, alb)); }
        aRedWhite = Awn("awn_redwhite", "awning_redwhite_albedo");
        aMintWhite = Awn("awn_mintwhite", "awning_mintwhite_albedo");
        aTealWhite = Awn("awn_tealwhite", "awning_tealwhite_albedo");
        aYellowWhite = Awn("awn_yellowwhite", "awning_yellowwhite_albedo");
        aBlueWhite = Awn("awn_bluewhite", "awning_bluewhite_albedo");
        aPeachWhite = Awn("awn_peachwhite", "awning_peachwhite_albedo");
        aRed = Reg(Pbr("t12_awn_red", "linen", Hex("#c8343a"), 1f, 0.8f, 0.8f));
        aTeal = Reg(Pbr("t12_awn_teal", "linen", Hex("#2f9c97"), 1f, 0.8f, 0.8f));
        aCloth = Reg(Pbr("t12_cloth_white", "linen", Hex("#ffffff"), 0.8f, 0.6f, 0.6f));

        // 12.2 (TOWN12c): leaves less saturated; lit tops (c) warm yellow-green, undersides (b) darker
        mLeaf1 = P("leaf_a", "leaves", "#88b553", 1.6f, 1.6f, 0.5f);
        mLeaf2 = P("leaf_b", "leaves", "#4e8a3b", 1.6f, 1.6f, 0.5f);
        mLeaf3 = P("leaf_c", "leaves", "#b3c963", 1.6f, 1.6f, 0.5f);
        mHedge = P("hedge", "leaves", "#56903f", 1.0f, 1.8f, 0.4f);
        mBedSoil = P("bed_soil", "leaves", "#4a7a36", 1.2f, 1.5f, 0.4f);
        mHedgeHill = P("hedge_hill", "leaves", "#8a9e5a", 1.0f, 1.2f, 0.4f);   // 12.2 (TOWN12c): the hill's hedge lines, close to the grass so they read soft
        // 12.2 (TOWN12d): leaf cards; and the hill's trees, houses and roofs in pale, cool, muted tones (aerial perspective in the materials themselves)
        // 12.2 (TOWN12e): no leaf cards any more (they read as patchy "broccoli" with dark holes); the town's trees are one material, t12_tree, on a
        // procedural atlas (light, mid and dark foliage in a warm and a cool green, bark), so every tree is ONE renderer the follow camera can fade
        mTree = TreeAtlasMaterial();
        mHillLeaf1 = P("hill_leaf_a", "leaves", "#8fae74", 1.6f, 0.8f, 0.4f);
        mHillLeaf2 = P("hill_leaf_b", "leaves", "#7a9a70", 1.6f, 0.8f, 0.4f);
        mHillLeaf3 = P("hill_leaf_c", "leaves", "#a5bd80", 1.6f, 0.8f, 0.4f);
        mHillTrunk = C("hill_trunk", "#7e7064", 0.3f);   // 12.2 (TOWN12e): darker, so far trunks do not read as pale sticks
        mHillWalls = new[] { P("hill_wall_cream", "plaster2", "#eee6d8", 3f, 0.5f), P("hill_wall_blue", "plaster2", "#dfe4ea", 3f, 0.5f), P("hill_wall_peach", "plaster2", "#efdcd0", 3f, 0.5f), P("hill_wall_sage", "plaster2", "#e2e6d6", 3f, 0.5f) };
        // 12.2 (TOWN12e): roofs a little deeper than the walls, so each hill house reads as walls under a roof (still muted)
        mHillRoofs = new[] { P("hill_roof_red", "shingle", "#a97c6e", 2.2f, 0.8f, 0.6f), P("hill_roof_slate", "shingle", "#8f98a4", 2.2f, 0.8f, 0.6f), P("hill_roof_tan", "shingle", "#b0927a", 2.2f, 0.8f, 0.6f) };
        // 12.3 (HILL12): more of the hill's quiet palette: a warm green, a blue-green cypress and a pale blossom for the trees; warmer walls and lighter roofs for the villages
        mHillWarm = P("hill_leaf_warm", "leaves", "#b3b672", 1.6f, 0.8f, 0.4f);
        mHillCypress = P("hill_cypress", "leaves", "#6e866a", 1.6f, 0.8f, 0.4f);
        mHillBlossom = P("hill_blossom", "leaves", "#dcbcb9", 1.6f, 0.8f, 0.4f);
        mHillWalls2 = new[] { P("hill_wall_butter", "plaster2", "#f0e2b8", 3f, 0.5f), P("hill_wall_rose", "plaster2", "#ecd0c9", 3f, 0.5f), P("hill_wall_white", "plaster2", "#f4efe6", 3f, 0.5f) };
        mHillRoofs2 = new[] { P("hill_roof_terra", "shingle", "#c98d70", 2.2f, 0.8f, 0.6f), P("hill_roof_sand", "shingle", "#cdb08c", 2.2f, 0.8f, 0.6f), P("hill_roof_dusk", "shingle", "#a9b1bd", 2.2f, 0.8f, 0.6f) };
        mFlowers = new[]
        {
            C("flower_red", "#e8364a", 0.3f), C("flower_pink", "#ff8fc1", 0.3f), C("flower_yellow", "#ffd23f", 0.3f), C("flower_purple", "#9a5be0", 0.3f),
            C("flower_white", "#fff7f0", 0.3f), C("flower_orange", "#ff8a3d", 0.3f), C("flower_blue", "#5a8cf0", 0.3f),
        };

        mGlassWin = Reg(Plain("t12_glass_window", Hex("#2e4766"), 0.93f), Plain("t12_glass_window_lit", Hex("#ffd9a0"), 0.6f, 0f, new Color(2.0f, 1.3f, 0.6f)));
        mGlassWinB = Reg(Plain("t12_glass_window_b", Hex("#3a5675"), 0.93f), Plain("t12_glass_window_dark", Hex("#1c2438"), 0.9f));
        mGlassShop = Reg(Plain("t12_glass_shop", new Color(0.62f, 0.74f, 0.82f, 0.18f), 0.96f, 0f, null, true),
                         Plain("t12_glass_shop_night", new Color(1f, 0.85f, 0.65f, 0.22f), 0.96f, 0f, new Color(0.35f, 0.22f, 0.1f), true), false);
        mInterior = Reg(Plain("t12_interior", Hex("#f3dcc0"), 0.2f), Plain("t12_interior_lit", Hex("#ffe2b8"), 0.2f, 0f, new Color(1.4f, 0.95f, 0.55f)));
        mLantern = Reg(Plain("t12_lantern", Hex("#fff3d6"), 0.85f, 0f, new Color(0.3f, 0.26f, 0.18f)), Plain("t12_lantern_lit", Hex("#fff0c8"), 0.5f, 0f, new Color(5.5f, 3.6f, 1.6f)));
        mBulb = Reg(Plain("t12_bulb", Hex("#fff6e0"), 0.8f, 0f, new Color(0.4f, 0.34f, 0.22f)), Plain("t12_bulb_lit", Hex("#fff0c8"), 0.5f, 0f, new Color(6f, 4f, 1.8f)));
        mClock = Reg(Plain("t12_clock_face", Hex("#fffaf0"), 0.5f), Plain("t12_clock_face_lit", Hex("#fff3d0"), 0.5f, 0f, new Color(1.6f, 1.3f, 0.8f)));

        cRed = C("red", "#d8343a"); cYellow = C("yellow", "#ffc928"); cGreen = C("green", "#3a8a55", 0.55f); cBlue = C("blue", "#3f78d8");
        cPink = C("pink", "#ff9cc4"); cWhite = C("white", "#fbf8f2"); cBlack = C("black", "#24262b", 0.5f); cOrange = C("orange", "#ff8a3d");
        cPurple = C("purple", "#8a5bd8"); cBrown = C("brown", "#7b4a33"); cGrey = C("grey", "#9aa0a8", 0.5f); cBusPink = C("bus_pink", "#ff8fb1", 0.6f);
        cTyre = C("tyre", "#1f2023", 0.25f); cDuck = C("duck", "#f3efe4", 0.3f); cBeak = C("beak", "#ffa42e", 0.4f); cRock = Reg(Pbr("t12_rock", "ashlar", Hex("#b9b2a8"), 1f, 1.5f, 0.5f));
        cTeal = C("teal", "#2f9c97"); cMint = C("mint", "#8fdcbc"); cSkin = C("tan", "#e2b48a"); cNavy = C("navy", "#2c3c6c"); cPencil = C("pencil", "#ffc21a", 0.5f);

        mBlob = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/s12_contact_shadow.mat");
        mPool = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/s12_lamp_pool.mat");
        // 12 (HUB12D, advisor 12-02 point 7): the day sky is the golden-hour HDRI too (blue above, lit warm clouds, a glow low in the west where the key stands), so the sky matches the golden light on the buildings; the grey-blue morning HDRI is no longer used here
        mSkyDay = Sky("t12_sky_day", GoldenHdr, float.Parse(Arg("-skyExpDay") ?? "1.18", System.Globalization.CultureInfo.InvariantCulture), float.Parse(Arg("-skyRotDay") ?? "122", System.Globalization.CultureInfo.InvariantCulture), new Color(1f, 0.93f, 0.85f));   // 12.2 (TOWN12c): a richer blue above (the horizon haze comes from the fog)
        // 12.2 (TOWN12d): the golden set ("sunset") gets a real golden-hour sky: Poly Haven Kloppenheim 06 (Pure Sky), CC0, blue above with lit clouds and a
        // warm glow low in the west; rotated so its sun stands where the golden key light comes from
        mSkySunset = Sky("t12_sky_sunset", GoldenHdr, float.Parse(Arg("-skyExpGolden") ?? "0.95", System.Globalization.CultureInfo.InvariantCulture), float.Parse(Arg("-skyRotSunset") ?? "119", System.Globalization.CultureInfo.InvariantCulture), Color.white);
        mSkyNight = Sky("t12_sky_night", HdriDir + "/sky_night.hdr", 0.7f, 0f, new Color(0.72f, 0.8f, 1f));
    }

    /// <summary>
    /// 12.2 (TOWN12b): the town's texture import (instead of Slice12Kit.ImportTextures, whose 1024 check would undo this on every run). Albedo stays
    /// 1024 crunched DXT1; normal maps go to 512 crunched DXT5nm, quality 85 (a 2 to 3 m tile at 512 still gives about 200 texels a metre, more than
    /// the street camera shows) and masks (AO, smoothness) to 512 crunched DXT5. HDRI cubes as the kit sets them (256, RGB9E5). The textures are shared with the 12.0
    /// slice: running Slice12CoffeeBuilder puts them back to 1024 (see DECISIONS 12.2).
    /// </summary>
    static void ImportTownTextures()
    {
        int changed = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { TexDir }))
        {
            string p = AssetDatabase.GUIDToAssetPath(guid);
            var ti = AssetImporter.GetAtPath(p) as TextureImporter;
            if (ti == null) continue;
            string n = Path.GetFileNameWithoutExtension(p);
            bool normal = n.EndsWith("_normal"), mask = n.Contains("_mask"), blob = n.StartsWith("blob");
            int size = blob ? 128 : normal || mask ? 512 : 1024;
            var fmt = normal ? TextureImporterFormat.DXT5Crunched : mask || blob ? TextureImporterFormat.DXT5Crunched : TextureImporterFormat.DXT1Crunched;
            var cur = ti.GetPlatformTextureSettings("WebGL");
            if (cur.overridden && cur.maxTextureSize == size && cur.format == fmt && ti.maxTextureSize == size && ti.textureType == (normal ? TextureImporterType.NormalMap : TextureImporterType.Default)
                && ti.sRGBTexture == !(normal || mask)) continue;
            ti.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            ti.sRGBTexture = !(normal || mask);
            ti.alphaSource = mask || blob ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
            ti.alphaIsTransparency = blob;
            ti.mipmapEnabled = true;
            ti.wrapMode = blob ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
            ti.anisoLevel = blob ? 1 : 4;
            ti.maxTextureSize = size;
            ti.textureCompression = TextureImporterCompression.Compressed;
            ti.crunchedCompression = false;
            ti.SetPlatformTextureSettings(new TextureImporterPlatformSettings
            {
                name = "WebGL", overridden = true, maxTextureSize = size,
                format = fmt,
                compressionQuality = normal ? 85 : mask ? 70 : 60,
                textureCompression = TextureImporterCompression.Compressed,
            });
            ti.SaveAndReimport();
            changed++;
        }
        foreach (string guid in AssetDatabase.FindAssets("t:Texture", new[] { HdriDir, T12 + "/HDRI" }))
        {
            string p = AssetDatabase.GUIDToAssetPath(guid);
            var ti = AssetImporter.GetAtPath(p) as TextureImporter;
            if (ti == null) continue;
            if (ti.textureShape == TextureImporterShape.TextureCube && ti.GetPlatformTextureSettings("WebGL").maxTextureSize == 256) continue;
            var st = new TextureImporterSettings();
            ti.ReadTextureSettings(st);
            st.textureShape = TextureImporterShape.TextureCube; st.cubemapConvolution = TextureImporterCubemapConvolution.None;
            st.generateCubemap = TextureImporterGenerateCubemap.AutoCubemap; st.mipmapEnabled = true;
            ti.SetTextureSettings(st);
            ti.maxTextureSize = 256; ti.textureCompression = TextureImporterCompression.Compressed;
            ti.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = "WebGL", overridden = true, maxTextureSize = 256, format = TextureImporterFormat.RGB9E5, textureCompression = TextureImporterCompression.Uncompressed });
            ti.SaveAndReimport();
            changed++;
        }
        Debug.Log("WT_TOWN12_TEXTURES reimported=" + changed + " (normals and masks 512 crunched, albedo 1024 crunched)");
    }

    const string GoldenHdr = T12 + "/HDRI/sky_golden.hdr";   // 12.2 (TOWN12d): kloppenheim_06_puresky_2k.hdr (Poly Haven, CC0), see ASSETS.md

    /// <summary>
    /// 12.2 (TOWN12d): a leaf-card material: an alpha-tested (cut-out), double-sided Lit material on a procedural texture of small overlapping leaves
    /// (<see cref="LeafTextures"/>, made here in code; no outside image), with its own leafy normal map. Cards are placed round the tree crowns, facing out,
    /// so the crowns get a ragged leafy edge instead of smooth balls.
    /// </summary>
    static Material LeafCard(string name, string tint)
    {
        var (alb, nrm) = LeafTextures();
        string path = MatDir + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        var sh = Shader.Find("Universal Render Pipeline/Lit");
        if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); }
        m.shader = sh; m.shaderKeywords = new string[0];
        m.SetFloat("_WorkflowMode", 1f);
        m.SetTexture("_BaseMap", alb); m.SetTextureScale("_BaseMap", Vector2.one); m.SetColor("_BaseColor", Hex(tint));
        m.SetTexture("_BumpMap", nrm); m.SetFloat("_BumpScale", 1f); m.EnableKeyword("_NORMALMAP");
        m.SetFloat("_Smoothness", 0.25f); m.SetFloat("_Metallic", 0f);
        m.SetFloat("_AlphaClip", 1f); m.SetFloat("_Cutoff", 0.5f); m.EnableKeyword("_ALPHATEST_ON");
        m.SetFloat("_Cull", 0f);   // both sides (the normals are bent out from the crown, so both sides shade as the crown)
        m.SetFloat("_Surface", 0f); m.SetFloat("_ZWrite", 1f);
        m.renderQueue = (int)RenderQueue.AlphaTest; m.SetOverrideTag("RenderType", "TransparentCutout");
        m.SetShaderPassEnabled("ShadowCaster", true);
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack; m.SetColor("_EmissionColor", Color.black);
        m.enableInstancing = true;
        EditorUtility.SetDirty(m);
        return Reg(m, null, false);   // no fast twin: the fast tier draws the same material (a cut-out fast twin added a second set of Lit variants, about 0.6 MB)
    }

    static Texture2D s_LeafAlb, s_LeafNrm;

    /// <summary>12.2 (TOWN12d): draws the leaf-card textures once per run (256 px: about 140 small leaves in a ragged round cluster), writes them as PNG into Art12/Town12/Textures and imports them (albedo with alpha, crunched DXT5, coverage-preserving mips; a normal map).</summary>
    static (Texture2D, Texture2D) LeafTextures()
    {
        if (s_LeafAlb != null && s_LeafNrm != null) return (s_LeafAlb, s_LeafNrm);
        string dir = T12 + "/Textures"; Folder(dir);
        string pa = dir + "/t12_leafcard_albedo.png", pn = dir + "/t12_leafcard_normal.png";
        const int S = 256;
        var col = new Color[S * S]; var nrm = new Vector3[S * S]; var depth = new float[S * S];
        for (int i = 0; i < col.Length; i++) { col[i] = new Color(0.55f, 0.62f, 0.45f, 0f); nrm[i] = Vector3.forward; depth[i] = -1f; }
        var rng = new System.Random(4242);
        float R() { return (float)rng.NextDouble(); }
        for (int k = 0; k < 140; k++)
        {
            // a leaf: an almond shape, its centre in a ragged disc, pointing roughly out from the middle
            float a = R() * 6.2832f, rr = Mathf.Sqrt(R()) * 0.40f * S;
            Vector2 c = new Vector2(S * 0.5f + Mathf.Cos(a) * rr, S * 0.5f + Mathf.Sin(a) * rr);
            float ang = a + (R() - 0.5f) * 1.6f, len = (0.07f + 0.05f * R()) * S, wid = len * (0.38f + 0.12f * R());
            Vector2 dir2 = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)), side = new Vector2(-dir2.y, dir2.x);
            float shade = 0.72f + 0.28f * R(), hue = R();
            float z = R();
            int x0 = Mathf.Max(0, (int)(c.x - len)), x1 = Mathf.Min(S - 1, (int)(c.x + len)), y0 = Mathf.Max(0, (int)(c.y - len)), y1 = Mathf.Min(S - 1, (int)(c.y + len));
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    Vector2 d = new Vector2(x + 0.5f - c.x, y + 0.5f - c.y);
                    float u = Vector2.Dot(d, dir2) / len, v = Vector2.Dot(d, side) / wid;   // u -1..1 along, v across
                    float half = Mathf.Sqrt(Mathf.Max(0f, 1f - u * u));                    // almond outline
                    if (Mathf.Abs(v) > half || Mathf.Abs(u) > 1f) continue;
                    int i = y * S + x;
                    if (depth[i] > z) continue;
                    depth[i] = z;
                    float vv = half > 1e-3f ? v / half : 0f;
                    float vein = Mathf.Abs(vv) < 0.08f ? 0.88f : 1f;                        // the midrib a little darker
                    float edge = 1f - 0.18f * vv * vv;                                       // edges a little darker
                    float g = shade * vein * edge;
                    col[i] = new Color(g * (0.86f + 0.1f * hue), g, g * (0.78f + 0.08f * (1f - hue)), 1f);
                    // the leaf bulges across its width and tips down at its ends
                    Vector2 slope = side * (vv * 0.65f) + dir2 * (u * 0.25f);
                    nrm[i] = new Vector3(slope.x, slope.y, 1f).normalized;
                }
        }
        var ta = new Texture2D(S, S, TextureFormat.RGBA32, false); ta.SetPixels(col); ta.Apply();
        var nc = new Color[S * S]; for (int i = 0; i < nc.Length; i++) nc[i] = new Color(nrm[i].x * 0.5f + 0.5f, nrm[i].y * 0.5f + 0.5f, nrm[i].z * 0.5f + 0.5f, 1f);
        var tn = new Texture2D(S, S, TextureFormat.RGBA32, false); tn.SetPixels(nc); tn.Apply();
        File.WriteAllBytes(pa, ta.EncodeToPNG()); File.WriteAllBytes(pn, tn.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(ta); UnityEngine.Object.DestroyImmediate(tn);
        AssetDatabase.ImportAsset(pa, ImportAssetOptions.ForceSynchronousImport); AssetDatabase.ImportAsset(pn, ImportAssetOptions.ForceSynchronousImport);
        foreach (var (path, normal) in new[] { (pa, false), (pn, true) })
        {
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            ti.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            ti.sRGBTexture = !normal; ti.alphaSource = normal ? TextureImporterAlphaSource.None : TextureImporterAlphaSource.FromInput;
            ti.alphaIsTransparency = !normal; ti.mipmapEnabled = true; ti.wrapMode = TextureWrapMode.Clamp; ti.anisoLevel = 2;
            ti.mipMapsPreserveCoverage = !normal; ti.alphaTestReferenceValue = 0.5f;
            ti.maxTextureSize = S; ti.textureCompression = TextureImporterCompression.Compressed;
            ti.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = "WebGL", overridden = true, maxTextureSize = S, format = TextureImporterFormat.DXT5Crunched, compressionQuality = 80, textureCompression = TextureImporterCompression.Compressed });
            ti.SaveAndReimport();
        }
        s_LeafAlb = AssetDatabase.LoadAssetAtPath<Texture2D>(pa); s_LeafNrm = AssetDatabase.LoadAssetAtPath<Texture2D>(pn);
        return (s_LeafAlb, s_LeafNrm);
    }

    // ---------- 12.2 (TOWN12e): the tree atlas: one material for every town tree ----------

    // tiles (2 columns x 4 rows of a 512 px atlas, 256 x 128 each, 8 px gutters): foliage light / mid / dark in a warm (column 0) and a cool (column 1)
    // green, bark, and a deep green for the crown's core
    const int TLight = 0, TMid = 2, TDark = 4, TBark = 6, TCore = 7, AtlasPx = 512, AtlasPad = 8;
    static readonly string[] s_TreeTints = { "#b4d468", "#a2cf70", "#86c25a", "#74b75d", "#559c43", "#4a924a", "#7a5a44", "#427f3a" };

    /// <summary>The UV rectangle of atlas tile <paramref name="i"/> inside its gutter.</summary>
    static Rect TreeTile(int i)
    {
        float pad = AtlasPad / (float)AtlasPx;
        return new Rect((i % 2) * 0.5f + pad, (i / 2) * 0.25f + pad, 0.5f - 2f * pad, 0.25f - 2f * pad);
    }

    /// <summary>
    /// 12.2 (TOWN12e): the town trees' material: URP Lit with the same keywords as every other t12_ PBR material (normal map, mask, occlusion: no new
    /// shader variants), on a procedural atlas made here (<see cref="TreeAtlas"/>; no outside image). A fast twin without the normal map, as for the
    /// others. The leaf cards' cut-out material is no longer used.
    /// </summary>
    static Material TreeAtlasMaterial()
    {
        var (alb, nrm, mask) = TreeAtlas();
        var m = Pbr("t12_tree", "leaves", Color.white, 1f, 1.2f, 1f);
        m.SetTexture("_BaseMap", alb); m.SetTextureScale("_BaseMap", Vector2.one); m.SetTextureOffset("_BaseMap", Vector2.zero);
        m.SetTexture("_BumpMap", nrm); m.SetFloat("_BumpScale", 1.2f);
        m.SetTexture("_MetallicGlossMap", mask); m.SetTexture("_OcclusionMap", mask); m.SetFloat("_OcclusionStrength", 1f);
        m.SetFloat("_Smoothness", 1f);
        EditorUtility.SetDirty(m);
        return Reg(m);
    }

    /// <summary>
    /// 12.2 (TOWN12e): draws the tree atlas once per run: each foliage tile is ~70 round leaf clumps (a dome of small leaves, darker at the clump's
    /// rim) over a deep green, wrapping left to right (a ball's lathe UVs go once round the tile); the bark tile is vertical grooves. Writes albedo,
    /// a normal map and a mask (G occlusion, A smoothness) as PNG into Art12/Town12/Textures and imports them (512, 512 and 256, crunched).
    /// </summary>
    static (Texture2D, Texture2D, Texture2D) TreeAtlas()
    {
        string dir = T12 + "/Textures"; Folder(dir);
        string pa = dir + "/t12_tree_albedo.png", pn = dir + "/t12_tree_normal.png", pm = dir + "/t12_tree_mask.png";
        const int S = AtlasPx, TW = 256, TH = 128, P = TW - 2 * AtlasPad, Q = TH - 2 * AtlasPad;
        var col = new Color[S * S]; var nc = new Color[S * S]; var mc = new Color[S * S];
        var rng = new System.Random(5151);
        float R() { return (float)rng.NextDouble(); }
        for (int tile = 0; tile < 8; tile++)
        {
            Color tint = Hex(s_TreeTints[tile]);
            bool bark = tile == TBark;
            var c = new Color[P * Q]; var n = new Vector3[P * Q]; var ao = new float[P * Q];
            if (bark)
            {
                float ph1 = R() * 6f, ph2 = R() * 6f;
                for (int y = 0; y < Q; y++)
                    for (int x = 0; x < P; x++)
                    {
                        float u = x / (float)P * Mathf.PI * 2f;
                        float wob = 0.35f * Mathf.Sin(y * 0.09f + ph2);
                        float g = Mathf.Sin(u * 7f + wob + ph1) * 0.6f + Mathf.Sin(u * 17f + y * 0.03f) * 0.4f;   // grooves (whole periods: wraps)
                        float dg = Mathf.Cos(u * 7f + wob + ph1) * 0.6f * 7f + Mathf.Cos(u * 17f + y * 0.03f) * 0.4f * 17f;
                        float sh = 0.78f + 0.22f * g;
                        c[y * P + x] = new Color(tint.r * sh, tint.g * sh, tint.b * sh, 1f);
                        n[y * P + x] = new Vector3(-dg * 0.018f, 0f, 1f).normalized;
                        ao[y * P + x] = 0.75f + 0.25f * (g * 0.5f + 0.5f);
                    }
            }
            else
            {
                for (int i = 0; i < c.Length; i++) { c[i] = tint * 0.5f; c[i].a = 1f; n[i] = Vector3.forward; ao[i] = 0.6f; }
                int clumps = 75;
                for (int k = 0; k < clumps; k++)
                {
                    // clumps painted back to front (later ones lie over earlier ones): a dome, then small leaves on it
                    float cx = R() * P, cy = R() * (Q + 16f) - 8f, rc = 9f + R() * 7f;
                    float lit = 0.82f + 0.18f * R();
                    void Plot(int x, int y, Color cc, Vector3 nn, float a)
                    {
                        if (y < 0 || y >= Q) return;
                        x = ((x % P) + P) % P;
                        int i = y * P + x; c[i] = cc; n[i] = nn; ao[i] = a;
                    }
                    for (int y = (int)(cy - rc); y <= (int)(cy + rc); y++)
                        for (int x = (int)(cx - rc); x <= (int)(cx + rc); x++)
                        {
                            float dx = (x + 0.5f - cx) / rc, dy = (y + 0.5f - cy) / rc, d2 = dx * dx + dy * dy;
                            if (d2 > 1f) continue;
                            float sh = lit * (0.72f + 0.18f * (1f - d2));
                            Plot(x, y, new Color(tint.r * sh, tint.g * sh, tint.b * sh, 1f), new Vector3(dx * 0.75f, dy * 0.75f, 1f).normalized, 1f - 0.5f * d2);
                        }
                    int leaves = (int)(rc * rc * 0.22f);
                    for (int l = 0; l < leaves; l++)
                    {
                        float a = R() * 6.2832f, rr = Mathf.Sqrt(R()) * rc * 0.95f;
                        Vector2 lc = new Vector2(cx + Mathf.Cos(a) * rr, cy + Mathf.Sin(a) * rr);
                        float ang = a + (R() - 0.5f) * 2f, len = 3.2f + R() * 2.6f, wid = len * (0.42f + 0.12f * R());
                        Vector2 d = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)), side = new Vector2(-d.y, d.x);
                        float rel = rr / rc, sh0 = lit * (0.82f + 0.26f * R()) * (1f - 0.18f * rel * rel), hue = R();
                        Vector2 dome = (lc - new Vector2(cx, cy)) / rc * 0.75f;
                        for (int y = (int)(lc.y - len - 1); y <= (int)(lc.y + len + 1); y++)
                            for (int x = (int)(lc.x - len - 1); x <= (int)(lc.x + len + 1); x++)
                            {
                                Vector2 q = new Vector2(x + 0.5f - lc.x, y + 0.5f - lc.y);
                                float u = Vector2.Dot(q, d) / len, v = Vector2.Dot(q, side) / wid, half = Mathf.Sqrt(Mathf.Max(0f, 1f - u * u));
                                if (Mathf.Abs(u) > 1f || Mathf.Abs(v) > half) continue;
                                float vv = half > 1e-3f ? v / half : 0f, sh = sh0 * (1f - 0.15f * vv * vv);
                                Vector2 sl = dome + side * (vv * 0.45f) + d * (u * 0.2f);
                                Plot(x, y, new Color(tint.r * sh * (0.95f + 0.1f * hue), tint.g * sh, tint.b * sh * (1.05f - 0.1f * hue), 1f),
                                    new Vector3(sl.x, sl.y, 1f).normalized, Mathf.Clamp01(1.05f - 0.4f * rel * rel));
                            }
                    }
                }
            }
            // into the atlas, with an 8 px gutter: wrapped left and right, clamped top and bottom
            int ox = (tile % 2) * TW, oy = (tile / 2) * TH;
            for (int y = 0; y < TH; y++)
                for (int x = 0; x < TW; x++)
                {
                    int sx = (((x - AtlasPad) % P) + P) % P, sy = Mathf.Clamp(y - AtlasPad, 0, Q - 1);
                    int si = sy * P + sx, di = (oy + y) * S + ox + x;
                    col[di] = c[si];
                    Vector3 nv = n[si]; nc[di] = new Color(nv.x * 0.5f + 0.5f, nv.y * 0.5f + 0.5f, nv.z * 0.5f + 0.5f, 1f);
                    mc[di] = new Color(0f, ao[si], 0f, bark ? 0.12f : 0.3f);
                }
        }
        foreach (var (path, px) in new[] { (pa, col), (pn, nc), (pm, mc) })
        {
            var t = new Texture2D(S, S, TextureFormat.RGBA32, false); t.SetPixels(px); t.Apply();
            File.WriteAllBytes(path, t.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        }
        foreach (var (path, kind) in new[] { (pa, 0), (pn, 1), (pm, 2) })
        {
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            bool normal = kind == 1, mask = kind == 2;
            int size = mask ? 256 : S;
            ti.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            ti.sRGBTexture = kind == 0; ti.alphaSource = mask ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
            ti.alphaIsTransparency = false; ti.mipmapEnabled = true; ti.wrapMode = TextureWrapMode.Clamp; ti.anisoLevel = 2;
            ti.maxTextureSize = size; ti.textureCompression = TextureImporterCompression.Compressed;
            ti.SetPlatformTextureSettings(new TextureImporterPlatformSettings
            {
                name = "WebGL", overridden = true, maxTextureSize = size,
                format = kind == 0 ? TextureImporterFormat.DXT1Crunched : TextureImporterFormat.DXT5Crunched,
                compressionQuality = normal ? 85 : 70, textureCompression = TextureImporterCompression.Compressed,
            });
            ti.SaveAndReimport();
        }
        return (AssetDatabase.LoadAssetAtPath<Texture2D>(pa), AssetDatabase.LoadAssetAtPath<Texture2D>(pn), AssetDatabase.LoadAssetAtPath<Texture2D>(pm));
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
        m.SetColor("_Tint", new Color(tint.r * 0.5f, tint.g * 0.5f, tint.b * 0.5f, 0.5f));
        EditorUtility.SetDirty(m);
        return m;
    }

    // ---------- groups: one mesh per material per group (few draw calls, every piece rounded) ----------

    static readonly HashSet<string> s_MeshNames = new HashSet<string>();
    static readonly HashSet<string> s_NoTangents = new HashSet<string>();   // meshes whose material has no normal map: tangents dropped in FinishMeshes
    static int s_Verts, s_Renderers;

    sealed class Group
    {
        public readonly string name; public readonly Transform parent; public readonly bool lightmapped; public readonly float lmScale; public bool shadows = true;
        public string meshOut = MeshOut;   // 12.3 (V12A): the venue builders save their meshes in their own folder
        readonly Dictionary<Material, RMB> _b = new Dictionary<Material, RMB>();
        readonly List<Material> _order = new List<Material>();
        public Group(string name, Transform parent, bool lightmapped, float lmScale = 1f) { this.name = name; this.parent = parent; this.lightmapped = lightmapped; this.lmScale = lmScale; }
        public RMB this[Material m]
        {
            get
            {
                if (m == null) throw new Exception("null material in group " + name);
                if (!_b.TryGetValue(m, out var r)) { r = new RMB(); _b[m] = r; _order.Add(m); }
                return r;
            }
        }
        public void Flush()
        {
            foreach (var m in _order)
            {
                var b = _b[m];
                if (b.VertexCount == 0) continue;
                // big merged meshes are split by the vertex limit of the lightmap unwrapper (still one material each)
                string mn = "t12_" + name + "_" + m.name.Replace("t12_", "");
                for (int i = 2; !s_MeshNames.Add(mn); i++) mn = "t12_" + name + "_" + m.name.Replace("t12_", "") + "_" + i;
                s_Verts += b.VertexCount; s_Renderers++;
                var mesh = b.SaveTo(meshOut, mn, lightmapped);
                if (!m.IsKeywordEnabled("_NORMALMAP")) s_NoTangents.Add(mesh.name);
                bool transparent = m.renderQueue >= 2500;
                var g = Object3D(mn.Substring(4), parent, mesh, new[] { m }, lightmapped && !transparent, shadows && !transparent, lmScale);
                if (transparent) GameObjectUtility.SetStaticEditorFlags(g, 0);
            }
            _b.Clear(); _order.Clear();
        }

        /// <summary>
        /// 12.2 (TOWN12e): the whole group as ONE object named <paramref name="objName"/> with ONE renderer (one sub-mesh per material), so the
        /// follow camera can fade it alone (trees and houses near the walks). Transparent materials still go to objects of their own.
        /// </summary>
        public GameObject FlushAs(string objName)
        {
            var mats = new List<Material>(); var parts = new List<Mesh>(); var glass = new List<Material>();
            foreach (var m in _order)
            {
                var b = _b[m];
                if (b.VertexCount == 0) continue;
                if (m.renderQueue >= 2500) { glass.Add(m); continue; }
                mats.Add(m); parts.Add(b.Build(objName + "_" + mats.Count, false));
            }
            GameObject go = null;
            if (parts.Count > 0)
            {
                string mn = "t12_" + objName;
                for (int i = 2; !s_MeshNames.Add(mn); i++) mn = "t12_" + objName + "_" + i;
                Mesh mesh;
                if (parts.Count == 1 && !lightmapped) { mesh = parts[0]; mesh.name = mn; }
                else
                {
                    mesh = new Mesh { name = mn };
                    int vc = 0; foreach (var p in parts) vc += p.vertexCount;
                    if (vc > 65000) mesh.indexFormat = IndexFormat.UInt32;
                    var ci = new CombineInstance[parts.Count];
                    for (int i = 0; i < parts.Count; i++) ci[i] = new CombineInstance { mesh = parts[i], transform = Matrix4x4.identity };
                    mesh.CombineMeshes(ci, false, false, false);
                    foreach (var p in parts) UnityEngine.Object.DestroyImmediate(p);
                    mesh.RecalculateBounds();
                    if (lightmapped)
                    {
                        UnwrapParam.SetDefaults(out var up);
                        up.hardAngle = 70f; up.packMargin = 0.01f; up.angleError = 0.08f; up.areaError = 0.15f;
                        Unwrapping.GenerateSecondaryUVSet(mesh, up);
                    }
                }
                s_Verts += mesh.vertexCount; s_Renderers++;
                var saved = SaveMeshTo(mesh, meshOut, mn);
                if (!mats.Any(q => q.IsKeywordEnabled("_NORMALMAP"))) s_NoTangents.Add(saved.name);
                go = Object3D(objName, parent, saved, mats.ToArray(), lightmapped, shadows, lmScale);
            }
            var keep = new Dictionary<Material, RMB>(); foreach (var m in glass) keep[m] = _b[m];
            _b.Clear(); _order.Clear();
            foreach (var m in glass) { _b[m] = keep[m]; _order.Add(m); }
            if (glass.Count > 0) Flush();
            return go;
        }
    }

    static Transform Node(string name, Transform parent = null)
    {
        var g = new GameObject(name); if (parent != null) g.transform.SetParent(parent, false);
        return g.transform;
    }

    // ---------- small math ----------

    static Vector2 V2(float x, float y) { return new Vector2(x, y); }
    static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }
    static Matrix4x4 TR(Vector3 p, float yaw = 0f) { return Matrix4x4.TRS(p, Quaternion.Euler(0, yaw, 0), Vector3.one); }
    static Matrix4x4 At(Matrix4x4 m, Vector3 c) { return m * Matrix4x4.Translate(c); }
    static Matrix4x4 At(Matrix4x4 m, Vector3 c, Vector3 euler) { return m * Matrix4x4.TRS(c, Quaternion.Euler(euler), Vector3.one); }
    static int s_Seg = 1;   // bevel segments: 1 in the town, 0 for the backdrop (keeps the vertex count down)
    // 12.3 polish (POLC): a rounded box with NO bevel segments (the backdrop, s_Seg 0) kept its radius, so RMB.Box put the 8 corner normals on the
    // diagonals: every backdrop wall (the west block, the row-end fillers, the south houses, the back rows) was shaded like a cushion and took the
    // top-down texture projection (vertical streaks, a dark smear). In the town build (s_SharpFar, set by Build only) such a box is a sharp box: flat
    // faces, face normals, wall projection; same 24 vertices. The venue builders never set it, so their scenes are unchanged.
    static bool s_SharpFar;
    static void Bx(RMB r, Matrix4x4 m, Vector3 c, Vector3 size, float rad, int seg = -1) { if (seg < 0 || seg > s_Seg) seg = s_Seg; if (s_SharpFar && seg <= 0) rad = 0f; r.Box(At(m, c), size, rad, 0, rad > 0.0005f && seg > 0 ? seg : 0); }
    static void BxR(RMB r, Matrix4x4 m, Vector3 c, Vector3 euler, Vector3 size, float rad, int seg = -1) { if (seg < 0 || seg > s_Seg) seg = s_Seg; if (s_SharpFar && seg <= 0) rad = 0f; r.Box(At(m, c, euler), size, rad, 0, rad > 0.0005f && seg > 0 ? seg : 0); }
    static Vector2[] Cyl(float r, float h, float y0 = 0f) { return new[] { V2(0, y0), V2(r, y0), V2(r, y0), V2(r, y0 + h), V2(r, y0 + h), V2(0, y0 + h) }; }
    static Vector2[] Cone(float r, float h, float y0 = 0f) { return new[] { V2(0, y0), V2(r, y0), V2(r, y0), V2(0, y0 + h) }; }
    static Vector2[] Torus(float R, float a, int n = 10)
    {
        var p = new Vector2[n + 1];
        for (int i = 0; i <= n; i++) { float t = -Mathf.PI + 2f * Mathf.PI * i / n; p[i] = V2(R + a * Mathf.Cos(t), a * Mathf.Sin(t)); }
        return p;
    }
    /// <summary>A rod between two points (a rounded box with fully rounded ends), for bars, branches, frames.</summary>
    static void Rod(RMB r, Vector3 a, Vector3 b, float th, int seg = 1)
    {
        seg = 1;   // one bevel ring is round enough for bars, rods and branches
        Vector3 d = b - a; float len = d.magnitude; if (len < 1e-4f) return;
        r.Box(Matrix4x4.TRS((a + b) * 0.5f, Quaternion.LookRotation(d / len, Mathf.Abs(d.y / len) > 0.95f ? Vector3.forward : Vector3.up), Vector3.one), V(th, th, len + th), th * 0.49f, 0, seg);
    }

    static System.Random s_Rng;
    static float Rnd(float a, float b) { return a + (float)s_Rng.NextDouble() * (b - a); }
    static int RndI(int a, int b) { return s_Rng.Next(a, b); }
    // 12.2 (TOWN12c): a second generator for look-only detail (leaf clusters, flower heads, fields), so the layout generator s_Rng draws exactly as in
    // round 4 and nothing in the layout moves
    static System.Random s_Look;
    static float LR(float a, float b) { return a + (float)s_Look.NextDouble() * (b - a); }
    static int LRI(int a, int b) { return s_Look.Next(a, b); }

    // ---------- the density ledger: every placed thing marks the ground it covers; empty 4 m squares are counted and filled ----------

    static readonly List<Vector4> s_Marks = new List<Vector4>();   // x, z, radius
    static void Mark(Vector3 p, float r) { s_Marks.Add(new Vector4(p.x, p.z, r, 0)); }
    static void MarkRect(float x0, float z0, float x1, float z1) { for (float x = x0 + 1f; x < x1; x += 2f) for (float z = z0 + 1f; z < z1; z += 2f) Mark(V(x, 0, z), 1.2f); }

    // ---------- the build ----------

    // the plan (metres; x east, z north; the north row's fronts at z = 21.5, sidewalk top 0.15)
    const float RowZ = 21.5f, Kerb = 0.15f, StreetN = 16f, StreetS = 9f, ParkX0 = -48f, ParkX1 = -6f, ParkZ0 = -24f, ParkZ1 = 7f, WalkZ = -27f;

    static Transform s_Root;
    static readonly List<Vector3> s_Curve = new List<Vector3>();   // the curved street centre line
    static readonly List<Vector3> s_Lamps = new List<Vector3>();
    static readonly List<Vector3> s_Windows = new List<Vector3>();   // night light spots in shop fronts
    static readonly List<Vector3> s_Bulbs = new List<Vector3>();
    static int s_EmptyBefore, s_EmptyAfter, s_Filled;

    static void Build(bool bake)
    {
        Dirs();
        foreach (var d in new[] { T12, MeshOut, LightOut, SetOut }) Folder(d);
        AssetDatabase.Refresh();
        ImportTownTextures();
        s_MeshNames.Clear(); s_NoTangents.Clear(); s_Verts = 0; s_Renderers = 0; s_Signs = 0; s_Far = false; s_Marks.Clear(); s_Lamps.Clear(); s_Windows.Clear(); s_Bulbs.Clear();
        s_Rng = new System.Random(12);
        s_Look = new System.Random(1212);
        s_LeafAlb = null; s_LeafNrm = null; s_SoloTrees = 0; s_SoloHouses = 0; s_HillLeaves = false; s_Benches.Clear(); s_Chairs.Clear(); s_Stalls.Clear(); s_SignFont = null;
        Folder(T12 + "/HDRI");
        if (AssetDatabase.LoadAssetAtPath<Texture>(GoldenHdr) == null) throw new Exception("missing " + GoldenHdr + " (kloppenheim_06_puresky_2k.hdr, copied in with the code)");
        foreach (string guid in AssetDatabase.FindAssets("t:Mesh", new[] { MeshOut })) AssetDatabase.DeleteAsset(AssetDatabase.GUIDToAssetPath(guid));
        MakeMaterials();
        AssetDatabase.SaveAssets();

        if (File.Exists(ScenePath)) AssetDatabase.DeleteAsset(ScenePath);
        string lightFolder = ScenePath.Substring(0, ScenePath.Length - ".unity".Length);
        if (AssetDatabase.IsValidFolder(lightFolder)) AssetDatabase.DeleteAsset(lightFolder);
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        EditorSceneManager.SaveScene(scene, ScenePath);

        s_Root = Node("Town12World");
        s_SharpFar = true; s_PlanterSeg = 0; s_PropSeg.Clear(); s_PlanterFade = null; s_ShopGlass = null; s_DressFlanks = false;   // 12.3 polish (POLC)
        try {
        MakeGround();
        MakeRow();
        MakeEastBlock();
        s_Seg = 0;
        MakeBackdrop();
        MakeOutskirts();
        s_Seg = 1;
        MakePark();
        MakeStreetLife();
        MakePlaza();
        MakeForeground();
        MakeFill();
        FillEmptySquares();
        } finally { s_SharpFar = false; s_PlanterFade = null; s_ShopGlass = null; s_DressFlanks = false; }
        MakePeople();
        WideCastersOff();
        var rig = MakeLighting();
        MakeCamera(rig);
        SaveScene(scene);
        if (bake) { BakeAll(rig); SaveScene(scene); }
        OcclusionReport();
        FinishMeshes();
        Debug.Log("WT_TOWN12_BUILD verts=" + s_Verts + " renderers=" + s_Renderers + " materials=" + s_Sets.Count + " lamps=" + s_Lamps.Count + " signs=" + s_Signs
            + " empty4m_before=" + s_EmptyBefore + " filled=" + s_Filled + " empty4m_after=" + s_EmptyAfter + " baked=" + bake);
    }

    // ---------- ground ----------

    static void MakeGround()
    {
        var t = Node("Ground", s_Root);
        var g = new Group("Ground", t, true, 1f) { shadows = false };
        // the base: cobbles everywhere the town is (street, plaza), under everything else
        g[mRoad].Box(V(0, -0.05f, StreetS + (StreetN - StreetS) / 2f), V(130f, 0.1f, StreetN - StreetS), 0f, 0, 0);
        g[mCobble].Box(V(22f, -0.05f, -9.5f), V(56f, 0.1f, 37f), 0f, 0, 0);                   // the plaza (x -6 .. 50, z -28 .. 9)
        g[mCobble].Box(V(0, Kerb / 2f, 37f), V(150f, Kerb, 25f), 0f, 0, 0);                   // behind the row, under the back rows
        g[mCobble].Box(V(-56f, -0.05f, -9.5f), V(16f, 0.1f, 37f), 0f, 0, 0);                  // west of the park
        // brick gutters along both kerbs and brick bands across the street at the crossings
        foreach (float z in new[] { StreetS + 0.45f, StreetN - 0.45f })
        {
            g[mBrickPave].Box(V(0, 0.004f, z), V(130f, 0.01f, 0.7f), 0f, 0, 0);
            for (float x = -64f; x < 64f; x += 2f) Mark(V(x, 0, z), 1.2f);   // the road: brick gutters and crossings are its design; the lanes stay clear
        }
        foreach (float x in new[] { -26f, 2f, 30f })
        {
            g[mBrickPave].Box(V(x, 0.004f, (StreetN + StreetS) / 2f), V(4.2f, 0.012f, StreetN - StreetS - 1.6f), 0f, 0, 0);
            for (int i = 0; i < 6; i++) g[mTrimWhite].Box(V(x - 1.75f + i * 0.7f, 0.012f, (StreetN + StreetS) / 2f), V(0.36f, 0.012f, StreetN - StreetS - 2.2f), 0.004f, 0, 1);
        }
        // the plaza's curved bands: brick arcs round a centre in the middle of the square, cobbles between
        Vector3 c0 = V(27f, 0, 1.5f);
        for (int k = 0; k < 3; k++)
        {
            float r = 5.5f + k * 3.6f;
            var pts = new List<Vector3>();
            for (float a = -200f; a <= 20f; a += 4f)
            {
                var p = c0 + Quaternion.Euler(0, a, 0) * V(r, 0, 0);
                if (p.x < 17f || p.x > 37.4f || p.z < -9f || p.z > 8.5f || DistToCurve(p) < 4.2f) { if (pts.Count > 1) { g[k % 2 == 0 ? mBrickPave : mSidewalk].Strip(pts, 1.1f, 0.006f); } pts = new List<Vector3>(); continue; }
                pts.Add(p);
            }
            if (pts.Count > 1) g[k % 2 == 0 ? mBrickPave : mSidewalk].Strip(pts, 1.1f, 0.006f);
        }
        // a round brick medallion at the centre with a stone ring
        g[mBrickPave].Lathe(c0, new[] { V2(2.6f, 0.008f), V2(0, 0.008f) }, 32);
        g[mSidewalk].Lathe(c0, new[] { V2(3.2f, 0.01f), V2(2.6f, 0.01f) }, 32);
        // sidewalks: north (shop side), south (park side), with stone kerbs
        g[mSidewalk].Box(V(0, Kerb / 2f, (StreetN + RowZ + 3f) / 2f), V(130f, Kerb, RowZ + 3f - StreetN), 0f, 0, 0);
        g[mSidewalk].Box(V(-27f, Kerb / 2f, (ParkZ1 + StreetS) / 2f), V(46f, Kerb, StreetS - ParkZ1), 0f, 0, 0);
        var kerb = g[mCurb];
        kerb.Box(V(0, Kerb / 2f + 0.01f, StreetN + 0.15f), V(130f, Kerb + 0.02f, 0.3f), 0.04f, 0, 2);
        kerb.Box(V(-27f, Kerb / 2f + 0.01f, StreetS - 0.15f), V(46f, Kerb + 0.02f, 0.3f), 0.04f, 0, 2);
        // the curved street: cobbles with brick gutters from the foreground walk up to the main street, a raised pale sidewalk on its park side
        s_Curve.Clear();
        for (int i = 0; i <= 48; i++) s_Curve.Add(Bez(V(3f, 0, WalkZ - 1f), V(3f, 0, -12f), V(8f, 0, 1f), V(21f, 0, StreetS + 0.2f), i / 48f));
        g[mRoad].Strip(s_Curve, 7f, 0.004f);
        g[mBrickPave].Strip(Offset(s_Curve, 3.15f), 0.7f, 0.008f);
        g[mBrickPave].Strip(Offset(s_Curve, -3.15f), 0.7f, 0.008f);
        var walk = Offset(s_Curve, -5.3f).Where(q => q.z < StreetS - 0.4f).ToList();
        g[mSidewalk].Strip(walk, 3.6f, Kerb);
        g[mCurb].Strip(Offset(walk, 1.85f), 0.3f, Kerb + 0.02f, Kerb + 0.05f);
        g[mCurb].Strip(Offset(walk, -1.85f), 0.3f, Kerb + 0.02f, Kerb + 0.05f);
        var eastKerb = Offset(s_Curve, 3.65f).Where(q => q.z < StreetS - 0.4f).ToList();
        g[mCurb].Strip(eastKerb, 0.3f, 0.06f, 0.06f);
        foreach (var q in s_Curve) Mark(q, 3.4f);
        foreach (var q in walk) Mark(q, 1.8f);
        // a zebra where the curved street meets the foreground walk
        Vector3 zc = Bez(V(3f, 0, WalkZ - 1f), V(3f, 0, -12f), V(8f, 0, 1f), V(21f, 0, StreetS + 0.2f), 0.06f);
        for (int i = 0; i < 6; i++) g[mTrimWhite].Box(Matrix4x4.Translate(zc + V(-2.6f + i * 1.05f, 0.012f, 0)), V(0.5f, 0.012f, 2.6f), 0.004f, 0, 1);
        g.Flush();
        // the outer ground (beyond the town and under the hill's foot): grass, low in the bake
        var o = new Group("Outer", t, true, 0.1f) { shadows = false };
        o[mGrassHill].Box(V(0, -0.12f, 40f), V(820f, 0.1f, 500f), 0f, 0, 0);   // 12.2: wider, under the longer hill
        o.Flush();
    }

    static float DistToCurve(Vector3 p)
    {
        float d = 1e9f;
        foreach (var q in s_Curve) d = Mathf.Min(d, new Vector2(p.x - q.x, p.z - q.z).magnitude);
        return d;
    }

    static Vector3 OffsetDir(int i)
    {
        Vector3 d = s_Curve[Mathf.Min(s_Curve.Count - 1, i + 1)] - s_Curve[Mathf.Max(0, i - 1)]; d.y = 0; d.Normalize();
        return new Vector3(d.z, 0, -d.x);
    }

    static Vector3 Bez(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float u)
    {
        float v = 1f - u;
        return v * v * v * a + 3f * v * v * u * b + 3f * v * u * u * c + u * u * u * d;
    }

    static List<Vector3> Offset(List<Vector3> pts, float d)
    {
        var r = new List<Vector3>();
        for (int i = 0; i < pts.Count; i++)
        {
            Vector3 t = pts[Mathf.Min(pts.Count - 1, i + 1)] - pts[Mathf.Max(0, i - 1)]; t.y = 0; t.Normalize();
            r.Add(pts[i] + new Vector3(t.z, 0, -t.x) * d);
        }
        return r;
    }

    // ---------- building parts (front frame: origin at the front's foot, x along the street, the front face at z = 0 facing -z) ----------

    static bool s_Far;   // 12.2: the backdrop (hill houses, back rows, outer houses): windows are a pane in one frame with a sill, trees are lighter

    static void Window(Group g, Matrix4x4 bm, float x, float y, float ww, float wh, Material frame, Material glass, Material shutter = null, bool box = false, bool arch = false)
    {
        if (s_Far)
        {
            Bx(g[frame], bm, V(x, y, -0.03f), V(ww + 0.2f, wh + 0.2f, 0.06f), 0f, 0);
            Bx(g[frame], bm, V(x, y - wh / 2 - 0.14f, -0.12f), V(ww + 0.32f, 0.08f, 0.24f), 0f, 0);
            g[glass].Box(At(bm, V(x, y, -0.07f)), V(ww, wh, 0.02f), 0f, 0, 0);
            s_Windows.Add(bm.MultiplyPoint3x4(V(x, y, -0.3f)));
            return;
        }
        float fw = 0.1f;
        var f = g[frame];
        Bx(f, bm, V(x, y + wh / 2 + fw / 2, -0.06f), V(ww + 2 * fw, fw, 0.16f), 0.03f);
        Bx(f, bm, V(x, y - wh / 2 - fw / 2, -0.06f), V(ww + 2 * fw, fw, 0.16f), 0.03f);
        Bx(f, bm, V(x - ww / 2 - fw / 2, y, -0.06f), V(fw, wh, 0.16f), 0.03f);
        Bx(f, bm, V(x + ww / 2 + fw / 2, y, -0.06f), V(fw, wh, 0.16f), 0.03f);
        Bx(f, bm, V(x, y - wh / 2 - fw - 0.04f, -0.13f), V(ww + 0.34f, 0.08f, 0.28f), 0.03f);               // sill
        Bx(f, bm, V(x, y, -0.05f), V(0.05f, wh, 0.05f), 0.02f);                                             // mullion
        Bx(f, bm, V(x, y + wh * 0.2f, -0.05f), V(ww, 0.05f, 0.05f), 0.02f);                                 // transom
        if (!arch) Bx(f, bm, V(x, y + wh / 2 + fw + 0.07f, -0.1f), V(ww + 0.4f, 0.12f, 0.22f), 0.04f);       // head moulding
        g[glass].Box(At(bm, V(x, y, -0.015f)), V(ww, wh, 0.02f), 0f, 0, 0);
        s_Windows.Add(bm.MultiplyPoint3x4(V(x, y, -0.3f)));
        if (arch)
        {
            var semi = new Vector2[13];
            for (int i = 0; i <= 12; i++) { float a = Mathf.PI * i / 12f; semi[i] = V2(Mathf.Cos(a) * ww / 2f, Mathf.Sin(a) * ww / 2f); }
            g[glass].Extrude(At(bm, V(x, y + wh / 2 + fw, -0.015f)), semi, 0.02f);
            var semiF = new Vector2[13];
            for (int i = 0; i <= 12; i++) { float a = Mathf.PI * i / 12f; semiF[i] = V2(Mathf.Cos(a) * (ww / 2f + 0.16f), Mathf.Sin(a) * (ww / 2f + 0.16f)); }
            f.Extrude(At(bm, V(x, y + wh / 2 + fw, 0.0f)), semiF, 0.04f);
            Bx(f, bm, V(x, y + wh / 2 + fw + ww / 2f + 0.06f, -0.08f), V(0.22f, 0.32f, 0.16f), 0.03f);   // keystone
        }
        if (shutter != null)
            foreach (float s in new[] { -1f, 1f })
            {
                Bx(g[shutter], bm, V(x + s * (ww / 2 + fw + 0.26f), y, -0.07f), V(0.46f, wh + 0.1f, 0.05f), 0.02f);
                for (int k = 0; k < 5; k++) Bx(g[shutter], bm, V(x + s * (ww / 2 + fw + 0.26f), y - wh / 2 + (k + 0.5f) * wh / 5f, -0.1f), V(0.38f, 0.03f, 0.03f), 0.01f, 1);
            }
        if (box) FlowerBox(g, bm, V(x, y - wh / 2 - fw - 0.28f, -0.3f), ww + 0.2f);
    }

    static void FlowerBox(Group g, Matrix4x4 bm, Vector3 c, float len)
    {
        Bx(g[mWoodWhite], bm, c, V(len, 0.28f, 0.3f), 0.04f);
        Bx(g[mBedSoil], bm, c + V(0, 0.16f, 0), V(len - 0.06f, 0.1f, 0.24f), 0.04f);
        int n = Mathf.Max(3, Mathf.RoundToInt(len / 0.16f));
        for (int i = 0; i < n; i++)
        {
            Vector3 p = bm.MultiplyPoint3x4(c + V(-len / 2 + 0.08f + i * (len - 0.16f) / (n - 1), 0.22f + Rnd(0, 0.08f), Rnd(-0.08f, 0.08f)));
            Cluster(g, mFlowers[RndI(0, mFlowers.Length)], p, Vector3.one * Rnd(0.13f, 0.2f), 6);
        }
        for (int i = 0; i < n / 2; i++)
        {
            Vector3 p = bm.MultiplyPoint3x4(c + V(Rnd(-len / 2, len / 2), 0.12f, -0.16f));
            g[mLeaf2].Ball(p + V(0, -0.1f, 0), V(0.22f, 0.3f, 0.12f), 6);   // trailing leaves over the front
        }
    }

    /// <summary>A striped awning from the fascia (y top, z 0) out <paramref name="depth"/> and down <paramref name="drop"/>, with a scalloped valance and arms.</summary>
    static void Awning(Group g, Matrix4x4 bm, float x0, float x1, float top, float depth, float drop, Material cloth, bool scallop = true)
    {
        int nu = Mathf.Max(6, Mathf.RoundToInt((x1 - x0) * 3f)), nv = 8;
        var grid = new Vector3[nu, nv];
        for (int i = 0; i < nu; i++)
            for (int j = 0; j < nv; j++)
            {
                float u = i / (nu - 1f), v = j / (nv - 1f);
                grid[i, j] = bm.MultiplyPoint3x4(V(Mathf.Lerp(x0, x1, u), top - drop * v + 0.12f * Mathf.Sin(Mathf.PI * v), -depth * v));
            }
        var b = g[cloth];
        b.SheetArc(grid, 0.03f, 0, 1f / 3.2f, 1f / 3.2f);
        int nx = Mathf.Max(8, Mathf.RoundToInt((x1 - x0) * 12f));
        var val = new Vector3[nx, 2];
        for (int i = 0; i < nx; i++)
        {
            float x = Mathf.Lerp(x0, x1, i / (nx - 1f));
            float sc = scallop ? 0.1f * (1f - Mathf.Abs(Mathf.Sin(Mathf.PI * (x - x0) / 0.8f))) : 0f;
            val[i, 0] = bm.MultiplyPoint3x4(V(x, top - drop + 0.01f, -depth));
            val[i, 1] = bm.MultiplyPoint3x4(V(x, top - drop - 0.32f - sc, -depth - 0.02f));
        }
        b.SheetArc(val, 0.025f, 0, 1f / 3.2f, 1f / 3.2f);
        var iron = g[mIron];
        Rod(iron, bm.MultiplyPoint3x4(V(x0, top - drop, -depth + 0.02f)), bm.MultiplyPoint3x4(V(x1, top - drop, -depth + 0.02f)), 0.04f);
        for (int i = 0; i < 3; i++)
        {
            float x = Mathf.Lerp(x0 + 0.15f, x1 - 0.15f, i / 2f);
            Rod(iron, bm.MultiplyPoint3x4(V(x, top - 0.9f, -0.02f)), bm.MultiplyPoint3x4(V(x, top - drop - 0.02f, -depth + 0.05f)), 0.035f);
        }
    }

    /// <summary>A sign board on the fascia with lower-case lettering (ShopSign's measured TextMeshPro text).</summary>
    static void SignBoard(Group g, Transform t, Matrix4x4 bm, float x, float y, float w, float h, Material board, Material edge, string text, Color ink, float proud = 0.5f)
    {
        // 12.2 (TOWN12c): fascia boards 60% taller and a little wider (raised so they keep clear of the awnings), capitals that fill more of the board
        if (proud > 0.05f) { y += 0.18f; h *= 1.6f; w *= 1.12f; } else { y += 0.05f; h *= 1.25f; }
        // 12.2: a fascia sign stands out from the wall on iron brackets (proud), clear of the first-floor flower boxes that hid round 3's signs
        Bx(g[edge], bm, V(x, y, -0.05f - proud), V(w + 0.16f, h + 0.16f, 0.1f), 0.04f);
        Bx(g[board], bm, V(x, y, -0.1f - proud), V(w, h, 0.06f), 0.02f);
        if (proud > 0.05f)
            foreach (float bx in new[] { x - w / 2f + 0.25f, x + w / 2f - 0.25f })
                foreach (float by in new[] { y + h / 2f - 0.06f, y - h / 2f + 0.06f })
                    Rod(g[mIron], V3(bm, bx, by, -0.02f), V3(bm, bx, by, -0.02f - proud), 0.04f);
        if (string.IsNullOrEmpty(text)) return;
        Vector3 fwd = bm.MultiplyVector(Vector3.forward);
        SignText(t, text.ToUpperInvariant(), bm.MultiplyPoint3x4(V(x, y, -0.14f - proud)), Mathf.Atan2(fwd.x, fwd.z) * Mathf.Rad2Deg, new Vector2(w * 0.92f, h * 0.78f), ink);
    }

    /// <summary>
    /// 12.2 (TOWN12b): sign lettering at a WORLD position and yaw. The round-3 signs set transform.position after the TextMeshPro component had made the
    /// object a RectTransform; the saved scene kept only z (m_AnchoredPosition stayed 0, 0), so in the build every sign text sat at x 0, y 0 under the
    /// ground and the boards looked blank. Here the local position goes in before the RectTransform exists (as ShopSign does for the live signs) and the
    /// anchored position is written as well, so the scene stores x and y.
    /// </summary>
    static GameObject SignText(Transform parent, string text, Vector3 worldPos, float yaw, Vector2 size, Color ink)
    {
        Vector3 local = parent.InverseTransformPoint(worldPos);   // every node here sits at the origin, unrotated and unscaled
        var go = ShopSign.Text(parent, text, local, size, ink, yaw);
        var rt = go.GetComponent<RectTransform>();
        rt.localPosition = local;
        rt.anchoredPosition3D = local;
        rt.localRotation = Quaternion.Euler(0f, yaw, 0f);
        var tmp = go.GetComponent<TMPro.TextMeshPro>();
        if (tmp != null)
        {
            // 12.2 (TOWN12d): Lilita One (a rounded bold display face, SIL OFL 1.1, Art12/Town12/Fonts) instead of ShopSign's Courier Prime
            var font = SignFont();
            tmp.font = font; tmp.fontStyle = TMPro.FontStyles.Normal;
            tmp.fontSharedMaterial = BoldSignMaterial(font.material);
            tmp.characterSpacing = 0f;   // tighter, then grow the letters back to fill the board (ShopSign fitted them with spacing 2)
            for (int i = 0; i < 4; i++)
            {
                tmp.ForceMeshUpdate();
                float pw = tmp.preferredWidth, ph = tmp.preferredHeight;
                if (pw <= 0f || ph <= 0f) break;
                float k = Mathf.Min(size.x / pw, size.y * 1.3f / ph);
                if (Mathf.Abs(k - 1f) < 0.02f) break;
                tmp.fontSize *= Mathf.Clamp(k, 0.6f, 1.6f);
            }
        }
        s_Signs++;
        return go;
    }
    static int s_Signs;

    static TMPro.TMP_FontAsset s_SignFont;

    /// <summary>
    /// 12.2 (TOWN12d): the sign face, a static TextMeshPro SDF asset made once from Art12/Town12/Fonts/LilitaOne-Regular.ttf (SIL Open Font License 1.1, the
    /// licence beside it; see ASSETS.md) with the letters the town's signs use; reused on later runs.
    /// </summary>
    static TMPro.TMP_FontAsset SignFont()
    {
        if (s_SignFont != null) return s_SignFont;
        string ttf = T12 + "/Fonts/LilitaOne-Regular.ttf", path = T12 + "/Fonts/LilitaOne SDF.asset";
        const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789 .,'!?&-";
        var have = AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>(path);
        if (have != null && have.HasCharacters(chars)) return s_SignFont = have;
        var src = AssetDatabase.LoadAssetAtPath<Font>(ttf);
        if (src == null) throw new Exception("missing " + ttf);
        if (have != null) AssetDatabase.DeleteAsset(path);
        var fa = TMPro.TMP_FontAsset.CreateFontAsset(src, 72, 8, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 512, 512, TMPro.AtlasPopulationMode.Dynamic, false);
        if (fa == null) throw new Exception("could not make a font asset from " + ttf);
        fa.name = "LilitaOne SDF";
        fa.TryAddCharacters(chars, out string missing);
        fa.atlasPopulationMode = TMPro.AtlasPopulationMode.Static;
        AssetDatabase.CreateAsset(fa, path);
        foreach (var tex in fa.atlasTextures) { tex.name = "LilitaOne SDF Atlas"; AssetDatabase.AddObjectToAsset(tex, fa); }
        fa.material.name = "LilitaOne SDF Material"; AssetDatabase.AddObjectToAsset(fa.material, fa);
        EditorUtility.SetDirty(fa);
        AssetDatabase.SaveAssets();
        Debug.Log("WT_TOWN12_FONT made " + path + " missing=" + (string.IsNullOrEmpty(missing) ? "none" : missing));
        return s_SignFont = AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>(path);
    }

    /// <summary>12.2 (TOWN12c): the sign font's material with dilated (heavier) letter strokes, saved as an asset in Art12/Town12 (never an instance).</summary>
    static Material BoldSignMaterial(Material src)
    {
        if (src == null) return null;
        string path = T12 + "/t12_sign_bold.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(src); AssetDatabase.CreateAsset(m, path); }
        else if (m != src) { m.shader = src.shader; m.CopyPropertiesFromMaterial(src); }
        if (m.HasProperty("_FaceDilate")) m.SetFloat("_FaceDilate", 0.08f);   // 12.2 (TOWN12d): the display face is bold already
        EditorUtility.SetDirty(m);
        return m;
    }

    /// <summary>A side-gable roof (ridge along x) over x0..x1, z0..z1 (front frame), eaves at <paramref name="eave"/>; gable-end walls fill the triangles.</summary>
    static float GableX(Group g, Matrix4x4 bm, float x0, float x1, float z0, float z1, float eave, float pitchDeg, float over, Material roof, Material wall)
    {
        float p = pitchDeg * Mathf.Deg2Rad, half = (z1 - z0) / 2f, rise = half * Mathf.Tan(p), ridge = eave + rise;
        float L = (half + over) / Mathf.Cos(p), w = x1 - x0 + 2f * over, xm = (x0 + x1) / 2f;
        Vector3 e0 = V(xm, eave - over * Mathf.Tan(p), z0 - over), r0 = V(xm, ridge, z0 + half);
        BxR(g[roof], bm, (e0 + r0) / 2f + V(0, 0.08f, 0), V(-pitchDeg, 0, 0), V(w, 0.14f, L), 0.04f);
        Vector3 e1 = V(xm, eave - over * Mathf.Tan(p), z1 + over);
        BxR(g[roof], bm, (e1 + r0) / 2f + V(0, 0.08f, 0), V(-pitchDeg, 180, 0), V(w, 0.14f, L), 0.04f);
        BxR(g[mTrimWhite], bm, r0 + V(0, 0.2f, 0), V(0, 0, 0), V(w + 0.05f, 0.16f, 0.24f), 0.07f);       // ridge cap
        var tri = new[] { V2(-0f, eave), V2(-half, ridge), V2(-2f * half, eave) };
        foreach (float x in new[] { x0 + 0.15f, x1 - 0.15f })
            g[wall].Extrude(At(bm, V(x, 0, z0), V(0, 90, 0)), tri, 0.3f);
        // fascia boards along the eaves
        BxR(g[mTrimWhite], bm, e0 + V(0, -0.05f, 0), V(0, 0, 0), V(w, 0.2f, 0.06f), 0.02f);
        return ridge;
    }

    /// <summary>A front-gable roof (ridge along z, the gable facing the street) over x0..x1, z0..z1, with a trimmed gable end on the front.</summary>
    static float GableZ(Group g, Matrix4x4 bm, float x0, float x1, float z0, float z1, float eave, float pitchDeg, float over, Material roof, Material wall)
    {
        float p = pitchDeg * Mathf.Deg2Rad, half = (x1 - x0) / 2f, rise = half * Mathf.Tan(p), ridge = eave + rise, xm = (x0 + x1) / 2f;
        float L = (half + over) / Mathf.Cos(p), d = z1 - z0 + 2f * over, zm = (z0 + z1) / 2f;
        Vector3 eL = V(x0 - over, eave - over * Mathf.Tan(p), zm), eR = V(x1 + over, eave - over * Mathf.Tan(p), zm), r = V(xm, ridge, zm);
        BxR(g[roof], bm, (eL + r) / 2f + V(0, 0.08f, 0), V(0, 0, pitchDeg), V(L, 0.14f, d), 0.04f);
        BxR(g[roof], bm, (eR + r) / 2f + V(0, 0.08f, 0), V(0, 0, -pitchDeg), V(L, 0.14f, d), 0.04f);
        BxR(g[mTrimWhite], bm, r + V(0, 0.2f, 0), V(0, 0, 0), V(0.24f, 0.16f, d + 0.05f), 0.07f);
        var tri = new[] { V2(x0, eave), V2(x1, eave), V2(xm, ridge) };
        g[wall].Extrude(At(bm, V(0, 0, z0 + 0.15f)), tri, 0.3f);
        g[wall].Extrude(At(bm, V(0, 0, z1 - 0.15f)), tri, 0.3f);
        // barge boards on the front gable
        float bl = Mathf.Sqrt(half * half + rise * rise) + over;
        BxR(g[mTrimWhite], bm, V((x0 + xm) / 2f - over / 2f, (eave + ridge) / 2f + 0.05f, z0 - over + 0.02f), V(0, 0, pitchDeg), V(bl, 0.22f, 0.08f), 0.03f);
        BxR(g[mTrimWhite], bm, V((x1 + xm) / 2f + over / 2f, (eave + ridge) / 2f + 0.05f, z0 - over + 0.02f), V(0, 0, -pitchDeg), V(bl, 0.22f, 0.08f), 0.03f);
        return ridge;
    }

    static void Chimney(Group g, Matrix4x4 bm, float x, float z, float y0, float h, Material brick)
    {
        Bx(g[brick], bm, V(x, y0 + h / 2f, z), V(0.8f, h, 0.7f), 0.05f);
        Bx(g[mTrimCream], bm, V(x, y0 + h + 0.08f, z), V(0.96f, 0.16f, 0.86f), 0.04f);
        foreach (float dx in new[] { -0.18f, 0.18f }) g[cBrown].Lathe(bm.MultiplyPoint3x4(V(x + dx, y0 + h + 0.16f, z)), Cyl(0.1f, 0.32f), 10);
    }

    static void Cornice(Group g, Matrix4x4 bm, float w, float y, float d, Material trim, bool dentils = true)
    {
        Bx(g[trim], bm, V(0, y, d / 2f - 0.15f), V(w + 0.3f, 0.22f, d + 0.3f), 0.06f);
        Bx(g[trim], bm, V(0, y + 0.2f, d / 2f - 0.25f), V(w + 0.5f, 0.2f, d + 0.5f), 0.07f);
        Bx(g[trim], bm, V(0, y - 0.2f, -0.05f), V(w + 0.1f, 0.16f, 0.2f), 0.05f);
        if (!dentils) return;
        int n = Mathf.FloorToInt(w / 0.36f);
        for (int i = 0; i < n; i++) Bx(g[trim], bm, V(-w / 2f + 0.18f + i * (w - 0.36f) / Mathf.Max(1, n - 1), y - 0.04f, -0.2f), V(0.14f, 0.14f, 0.14f), 0f);
    }

    static void Balcony(Group g, Matrix4x4 bm, float x, float y, float w, Material slab)
    {
        Bx(g[slab], bm, V(x, y, -0.45f), V(w, 0.14f, 0.9f), 0.04f);
        for (int i = 0; i < 2; i++) Bx(g[slab], bm, V(x - w / 2 + 0.3f + i * (w - 0.6f), y - 0.22f, -0.3f), V(0.14f, 0.3f, 0.5f), 0.04f);   // brackets
        var iron = g[mIron];
        Rod(iron, V3(bm, x - w / 2 + 0.05f, y + 0.95f, -0.88f), V3(bm, x + w / 2 - 0.05f, y + 0.95f, -0.88f), 0.05f);
        Rod(iron, V3(bm, x - w / 2 + 0.05f, y + 0.95f, -0.88f), V3(bm, x - w / 2 + 0.05f, y + 0.95f, -0.02f), 0.05f);
        Rod(iron, V3(bm, x + w / 2 - 0.05f, y + 0.95f, -0.88f), V3(bm, x + w / 2 - 0.05f, y + 0.95f, -0.02f), 0.05f);
        int n = Mathf.FloorToInt(w / 0.14f);
        for (int i = 0; i <= n; i++) { float xx = x - w / 2 + 0.05f + i * (w - 0.1f) / n; Rod(iron, V3(bm, xx, y + 0.07f, -0.86f), V3(bm, xx, y + 0.95f, -0.86f), 0.025f, 1); }
        for (int i = 0; i < 3; i++) Cluster(g, mFlowers[RndI(0, mFlowers.Length)], V3(bm, x - w / 2 + 0.4f + i * (w - 0.8f) / 2f, y + 0.3f, -0.6f), V(0.42f, 0.36f, 0.36f), 8);
    }

    static Vector3 V3(Matrix4x4 m, float x, float y, float z) { return m.MultiplyPoint3x4(V(x, y, z)); }

    /// <summary>
    /// The shell every shop uses: a ground-floor shop front with a deep window bay (interior, display space, lit at night), a door, piers and a fascia,
    /// then the upper body; windows per floor. Returns the top of the walls.
    /// </summary>
    static float Shell(Group g, Matrix4x4 bm, float w, float d, float gf, int floors, float fh, Material wall, Material trim, Material frame, Material door,
        float doorX, Material glass = null, Material shutter = null, bool boxes = false, int across = 0, bool arched = false)
    {
        glass = glass ?? mGlassWin;
        float top = gf + floors * fh;
        Bx(g[wall], bm, V(0, gf / 2f, 2.4f + (d - 2.4f) / 2f), V(w, gf, d - 2.4f), 0.08f);
        foreach (float s in new[] { -1f, 1f }) Bx(g[wall], bm, V(s * (w / 2f - 0.3f), gf / 2f, 1.2f), V(0.6f, gf, 2.4f), 0.06f);
        if (floors > 0) Bx(g[wall], bm, V(0, gf + floors * fh / 2f, d / 2f), V(w, floors * fh, d), 0.1f, 3);
        // the fascia (the sign band), a base course and the string course
        Bx(g[trim], bm, V(0, gf - 0.4f, 0.12f), V(w - 0.1f, 0.8f, 0.3f), 0.05f);
        Bx(g[trim], bm, V(0, gf + 0.08f, -0.06f), V(w + 0.1f, 0.16f, 0.2f), 0.05f);
        Bx(g[trim], bm, V(0, 0.18f, 0.0f), V(w + 0.06f, 0.36f, 0.14f), 0.04f);
        // inside the bay: floor, back panel (lit at night), side returns
        Bx(g[mWood], bm, V(0, 0.03f, 1.2f), V(w - 1.2f, 0.06f, 2.4f), 0.01f, 1);
        Bx(g[mInterior], bm, V(0, gf / 2f, 2.37f), V(w - 1.2f, gf, 0.06f), 0f, 0);
        Bx(g[mInterior], bm, V(0, gf - 0.82f, 1.2f), V(w - 1.2f, 0.04f, 2.4f), 0f, 0);   // ceiling
        s_Windows.Add(bm.MultiplyPoint3x4(V(0, 2.0f, 1.2f)));
        // shop front: riser, mullions, glass on both sides of the door
        float dw = 1.3f, dh = 2.5f, gTop = gf - 0.85f, left = -w / 2f + 0.6f, right = w / 2f - 0.6f;
        float dl = doorX - dw / 2f - 0.08f, dr = doorX + dw / 2f + 0.08f;
        foreach (var (a, b) in new[] { (left, dl), (dr, right) })
        {
            if (b - a < 0.3f) continue;
            float cx = (a + b) / 2f, sw = b - a;
            Bx(g[frame], bm, V(cx, 0.32f, 0.2f), V(sw, 0.6f, 0.3f), 0.04f);
            Bx(g[frame], bm, V(cx, 0.64f, 0.14f), V(sw, 0.08f, 0.4f), 0.03f);
            g[s_ShopGlass ?? mGlassShop].Box(At(bm, V(cx, (0.62f + gTop) / 2f, 0.22f)), V(sw, gTop - 0.62f, 0.02f), 0f, 0, 0);
            int n = Mathf.Max(1, Mathf.RoundToInt(sw / 1.4f));
            for (int i = 0; i <= n; i++) Bx(g[frame], bm, V(a + i * sw / n, (0.62f + gTop) / 2f, 0.2f), V(0.09f, gTop - 0.62f, 0.2f), 0.03f);
            Bx(g[frame], bm, V(cx, gTop - 0.45f, 0.2f), V(sw, 0.06f, 0.16f), 0.02f);
        }
        // door: frame, leaf with a glass panel, brass knob, fanlight, step
        Bx(g[frame], bm, V(doorX, dh + 0.06f, 0.2f), V(dw + 0.3f, 0.12f, 0.26f), 0.03f);
        foreach (float s in new[] { -1f, 1f }) Bx(g[frame], bm, V(doorX + s * (dw / 2f + 0.06f), gTop / 2f, 0.2f), V(0.12f, gTop, 0.26f), 0.03f);
        g[s_ShopGlass ?? mGlassShop].Box(At(bm, V(doorX, (dh + gTop) / 2f + 0.06f, 0.22f)), V(dw, gTop - dh - 0.12f, 0.02f), 0f, 0, 0);
        Bx(g[door], bm, V(doorX, dh / 2f, 0.3f), V(dw, dh, 0.07f), 0.025f);
        g[mGlassWinB].Box(At(bm, V(doorX, dh * 0.62f, 0.26f)), V(dw - 0.36f, dh * 0.5f, 0.02f), 0f, 0, 0);
        g[mBrass].Ball(V3(bm, doorX + dw / 2f - 0.18f, 1.05f, 0.24f), Vector3.one * 0.09f, 8);
        Bx(g[mStone], bm, V(doorX, -0.02f, -0.25f), V(dw + 0.5f, 0.14f, 0.5f), 0.03f);
        // upper floors
        if (across <= 0) across = Mathf.Max(2, Mathf.FloorToInt((w - 0.8f) / 2.2f));
        for (int f = 0; f < floors; f++)
            for (int i = 0; i < across; i++)
            {
                float x = ((i + 0.5f) / across - 0.5f) * (w - 1.4f);
                float y = gf + f * fh + fh * 0.52f;
                Window(g, bm, x, y, 1.05f, fh * 0.48f, frame, (i + f) % 3 == 1 ? mGlassWinB : glass, shutter, boxes && f == 0, arched);
            }
        return top;
    }

    /// <summary>One building of the north row: a group, a front frame at (x, kerb, RowZ), marks on the ledger.</summary>
    /// <summary>12.3 polish (POLC): the shop glass Shell uses when set (the west block: an opaque pane in the building's own renderer, so it fades with the
    /// building; the see-through pane was an object of its own that stayed when the building faded, a pale sliver seen edge-on at the lane).</summary>
    static Material s_ShopGlass;

    static (Group g, Matrix4x4 bm, Transform t) Begin(string name, float x)
    {
        var t = Node(name, s_Root);   // meshes are built in world space, so the node stays at the origin
        return (new Group(name, t, true, 0.6f), TR(V(x, Kerb, RowZ)), t);
    }

    // ---------- the north row: nine fronts, each different ----------

    static void MakeRow()
    {
        Home(-44f);
        Boutique(-33.5f);
        Furniture(-24f);
        Music(-14.75f);
        Bakery(-6f);
        PetShop(2.75f);
        ScienceLab(12f);
        Library(24f);
        Writing(36.5f);
    }

    // her home: pink clapboard, a front gable over the left half, a side-gable wing with a dormer and a porch, shingle roofs, a picket garden
    static void Home(float x)
    {
        var (g, bm, t) = Begin("Home", x);
        float w = 12f, d = 9f;
        Matrix4x4 m = At(bm, V(0, 0, 2.5f));    // set back behind a small front garden
        // left block: two floors and a front gable
        Bx(g[mSidingPink], m, V(-3f, 3.0f, d / 2f), V(6f, 6.0f, d), 0.06f);
        GableZ(g, m, -6f, 0f, -0.1f, d, 6.0f, 42f, 0.45f, mShingleRed, mSidingPink);
        // right wing: one and a half floors, side gable, dormer
        Bx(g[mSidingPink], m, V(3f, 2.1f, d / 2f), V(6f, 4.2f, d), 0.06f);
        GableX(g, m, 0f, 6f, 0f, d, 4.2f, 40f, 0.45f, mShingleRed, mSidingPink);
        // dormer on the right wing's front slope
        float tp = Mathf.Tan(40f * Mathf.Deg2Rad), zf = 1.3f, yb = 4.2f + zf * tp;
        Bx(g[mSidingPink], m, V(3f, yb + 0.7f, zf + 0.9f), V(1.8f, 1.6f, 1.8f), 0.04f);
        GableZ(g, m, 2.0f, 4.0f, zf - 0.05f, zf + 1.9f, yb + 1.5f, 40f, 0.18f, mShingleRed, mSidingPink);
        Window(g, m, 3f, yb + 0.7f, 0.8f, 0.9f, mTrimWhite, mGlassWin);
        // corner boards
        foreach (float xx in new[] { -6f, 0f }) Bx(g[mTrimWhite], m, V(xx, 3.0f, -0.05f), V(0.16f, 6f, 0.16f), 0.03f);
        Bx(g[mTrimWhite], m, V(-3f, 3.0f, -0.08f), V(6.1f, 0.16f, 0.12f), 0.03f);
        // windows: left block two floors with shutters; a round attic window in the gable
        Window(g, m, -4.4f, 1.6f, 1.0f, 1.4f, mTrimWhite, mGlassWin, mWoodWhite, true);
        Window(g, m, -1.6f, 1.6f, 1.0f, 1.4f, mTrimWhite, mGlassWin, mWoodWhite, true);
        Window(g, m, -4.4f, 4.4f, 1.0f, 1.3f, mTrimWhite, mGlassWin, mWoodWhite);
        Window(g, m, -1.6f, 4.4f, 1.0f, 1.3f, mTrimWhite, mGlassWinB, mWoodWhite);
        g[mTrimWhite].Lathe(At(m, V(-3f, 6.9f, -0.04f), V(-90, 0, 0)), Cyl(0.42f, 0.1f), 18);
        g[mGlassWin].Lathe(At(m, V(-3f, 6.9f, -0.1f), V(-90, 0, 0)), Cyl(0.32f, 0.03f), 18);
        Window(g, m, 4.6f, 1.7f, 0.9f, 1.3f, mTrimWhite, mGlassWin, null, true);
        // the door and the porch
        Bx(g[mWoodNavy], m, V(1.8f, 1.2f, -0.04f), V(1.1f, 2.3f, 0.08f), 0.03f);
        Bx(g[mTrimWhite], m, V(1.8f, 2.45f, -0.06f), V(1.5f, 0.16f, 0.14f), 0.03f);
        g[mGlassWin].Box(At(m, V(1.8f, 1.65f, -0.09f)), V(0.5f, 0.6f, 0.02f), 0f, 0, 0);
        g[mBrass].Ball(V3(m, 2.2f, 1.1f, -0.1f), Vector3.one * 0.08f, 8);
        Bx(g[mWoodWhite], m, V(3f, 0.35f, -0.9f), V(6.2f, 0.18f, 2.6f), 0.04f);                       // porch deck
        for (int i = 0; i < 3; i++) Bx(g[mWoodWhite], m, V(1.8f, 0.08f + i * 0.0f, -2.4f - i * 0.32f), V(1.6f, 0.36f - i * 0.12f, 0.34f), 0.03f);
        foreach (float xx in new[] { 0.2f, 2.9f, 5.8f })
        {
            g[mWoodWhite].Lathe(V3(m, xx, 0.44f, -2.05f), new[] { V2(0, 0), V2(0.12f, 0), V2(0.12f, 0), V2(0.1f, 0.2f), V2(0.07f, 0.3f), V2(0.07f, 2.4f), V2(0.11f, 2.55f), V2(0.11f, 2.55f), V2(0, 2.55f) }, 10);
        }
        BxR(g[mShingleRed], m, V(3f, 3.25f, -1.1f), V(-18, 0, 0), V(6.6f, 0.12f, 2.6f), 0.03f);       // porch roof
        Bx(g[mTrimWhite], m, V(3f, 2.98f, -2.05f), V(6.3f, 0.2f, 0.16f), 0.03f);
        for (int i = 0; i < 14; i++) { float xx = 0.3f + i * 0.4f; if (xx > 1.0f && xx < 2.6f) continue; Bx(g[mWoodWhite], m, V(xx, 0.8f, -2.05f), V(0.06f, 0.7f, 0.06f), 0.02f, 1); }
        Bx(g[mWoodWhite], m, V(0.65f, 1.15f, -2.05f), V(0.9f, 0.07f, 0.1f), 0.02f);
        Bx(g[mWoodWhite], m, V(4.3f, 1.15f, -2.05f), V(3.2f, 0.07f, 0.1f), 0.02f);
        Chimney(g, m, -1.2f, 6.2f, 6.5f, 2.6f, mBrickOld);
        // front garden: picket fence along the sidewalk, flower beds, a path, a mailbox with a heart
        for (int i = 0; i < 28; i++)
        {
            float xx = -5.9f + i * 0.43f; if (xx > 1.0f && xx < 2.6f) continue;
            Bx(g[mWoodWhite], bm, V(xx, 0.45f, 0.4f), V(0.08f, 0.9f, 0.05f), 0.025f, 1);
        }
        Bx(g[mWoodWhite], bm, V(-2.4f, 0.7f, 0.42f), V(7f, 0.07f, 0.05f), 0.02f);
        Bx(g[mWoodWhite], bm, V(4.2f, 0.7f, 0.42f), V(3.2f, 0.07f, 0.05f), 0.02f);
        Bx(g[mPath], bm, V(1.8f, 0.02f, 1.3f), V(1.4f, 0.05f, 1.9f), 0.01f, 1);
        Bed(g, bm.MultiplyPoint3x4(V(-3f, 0, 1.4f)), 5.6f, 1.6f, 1.1f);
        Bed(g, bm.MultiplyPoint3x4(V(4.4f, 0, 1.3f)), 2.6f, 1.2f, 1.0f);
        Bx(g[mGrass], bm, V(-0.2f, 0.01f, 1.4f), V(11.6f, 0.04f, 2.0f), 0f, 0);
        Mailbox(g, bm.MultiplyPoint3x4(V(2.9f, 0, -0.3f)), 0f, cPink);
        g.Flush();
        MarkRect(x - 6f, RowZ - 1f, x + 6f, RowZ + 4f);
    }

    /// <summary>
    /// 12.2 (TOWN12c): a flower bed of many small flowers: soil, low leafy mounds, then drifts of small five-sided flower heads (some drifts are spikes, like
    /// lavender), each drift one colour. The round-4 bed's layout draws are made first (BurnBed), so everything placed after a bed stays where it was.
    /// </summary>
    static void Bed(Group g, Vector3 c, float w, float d, float density)
    {
        BurnBed(w, d, density);
        Bx(g[mBedSoil], Matrix4x4.identity, c + V(0, 0.08f, 0), V(w, 0.18f, d), 0.08f);
        int m = Mathf.Max(2, Mathf.RoundToInt(w * d * 2.2f));
        for (int i = 0; i < m; i++)
        {
            float r = LR(0.32f, 0.5f);
            Vector3 p = c + V(LR(-w / 2 + 0.25f, w / 2 - 0.25f), 0.2f, LR(-d / 2 + 0.25f, d / 2 - 0.25f));
            g[i % 3 == 0 ? mLeaf1 : mLeaf2].Ball(p, V(r * 1.6f, r * 0.75f, r * 1.6f), 6);
        }
        int drifts = Mathf.Max(2, Mathf.RoundToInt(w * d * 1.6f * Mathf.Clamp(density, 0.8f, 1.6f)));
        for (int k = 0; k < drifts; k++)
        {
            Vector3 p = c + V(LR(-w / 2 + 0.3f, w / 2 - 0.3f), 0.34f, LR(-d / 2 + 0.3f, d / 2 - 0.3f));
            Drift(g, p, LR(0.28f, 0.42f), LRI(10, 15), mFlowers[LRI(0, mFlowers.Length)], LRI(0, 5) == 0);
        }
    }

    /// <summary>The round-4 bed's draws from the layout generator, without its geometry.</summary>
    static void BurnBed(float w, float d, float density)
    {
        int n = Mathf.RoundToInt(w * d * 6f * density);
        RndI(0, mFlowers.Length);
        for (int i = 0; i < n; i++) { if (i % 7 == 0) RndI(0, mFlowers.Length); Rnd(0, 1); Rnd(0, 1); Rnd(0, 1); Rnd(0, 1); }
        for (int i = 0; i < n / 3; i++) { Rnd(0, 1); Rnd(0, 1); }
    }

    /// <summary>A small flower head: a flat four-sided cone (15 vertices).</summary>
    // 12 (HUB12D, advisor 12-04 follow-up 2): a small rounded bloom (a five-sided dome, 24 vertices) instead of a flat four-sided card; the spike a short soft bud
    static void Head(RMB r, Vector3 p, float s) { r.Lathe(p, new[] { V2(0, 0), V2(0.95f * s, 0.12f * s), V2(0.8f * s, 0.42f * s), V2(0, 0.58f * s) }, 5); }
    /// <summary>A flower spike (lavender, delphinium).</summary>
    static void Spike(RMB r, Vector3 p, float s) { r.Lathe(p, new[] { V2(0, 0), V2(0.5f * s, 0.2f * s), V2(0.42f * s, 1.0f * s), V2(0, 1.35f * s) }, 5); }

    /// <summary>A drift of one colour: <paramref name="n"/> small heads scattered round <paramref name="c"/> within <paramref name="rad"/>.</summary>
    static void Drift(Group g, Vector3 c, float rad, int n, Material col, bool spikes)
    {
        var r = g[col];
        for (int i = 0; i < n; i++)
        {
            float a = LR(0f, 2f * Mathf.PI), dd = rad * Mathf.Sqrt(LR(0f, 1f));
            Vector3 p = c + V(Mathf.Cos(a) * dd, LR(-0.02f, 0.08f) - 0.06f * dd * dd / (rad * rad), Mathf.Sin(a) * dd);
            if (spikes) Spike(r, p, LR(0.07f, 0.1f)); else Head(r, p, LR(0.055f, 0.085f));
        }
    }

    /// <summary>
    /// 12.2 (TOWN12c): what a single coloured ball was in round 4 (flower boxes, planters, pots, tree pits, balconies, shrubs): a little bunch of small
    /// heads of that colour, on a leafy cushion when it is big enough. Same arguments as the ball it replaces, so the layout draws are unchanged.
    /// </summary>
    static void Cluster(Group g, Material col, Vector3 at, Vector3 scale, int seg)
    {
        float rad = Mathf.Max(scale.x, scale.z) * 0.6f;
        int n = Mathf.Clamp(Mathf.RoundToInt(scale.x * scale.z * 70f), 4, 12);
        if (scale.x > 0.2f) g[mLeaf2].Ball(at - V(0, scale.y * 0.15f, 0), V(scale.x * 1.1f, scale.y * 0.7f, scale.z * 1.1f), 6);
        var r = g[col];
        for (int i = 0; i < n; i++)
        {
            float a = LR(0f, 2f * Mathf.PI), dd = rad * Mathf.Sqrt(LR(0f, 1f));
            Head(r, at + V(Mathf.Cos(a) * dd, scale.y * 0.25f + LR(-0.03f, 0.05f), Mathf.Sin(a) * dd), LR(0.045f, 0.07f));
        }
    }

    // boutique: red brick, red and white striped awning, dresses in the window, three floors, balcony
    static void Boutique(float x)
    {
        var (g, bm, t) = Begin("Boutique", x);
        float w = 9f, d = 10f, gf = 4.2f, fh = 3.1f;
        float top = Shell(g, bm, w, d, gf, 2, fh, mBrickRed, mTrimCream, mWoodWhite, mWoodRed, 2.6f, null, null, true);
        Cornice(g, bm, w, top + 0.1f, d, mTrimCream);
        Bx(g[mBrickRed], bm, V(0, top + 0.75f, 0.2f), V(w, 1.0f, 0.4f), 0.06f);   // parapet
        Bx(g[mTrimCream], bm, V(0, top + 1.3f, 0.2f), V(w + 0.2f, 0.12f, 0.5f), 0.04f);
        Bx(g[mRoofFlat], bm, V(0, top + 0.2f, d / 2f), V(w - 0.3f, 0.1f, d - 0.3f), 0f, 0);
        Balcony(g, bm, 0f, gf + fh + 0.1f, 3.6f, mTrimCream);
        Awning(g, bm, -w / 2f + 0.5f, w / 2f - 0.5f, gf - 0.15f, 1.7f, 0.85f, aRedWhite);
        SignBoard(g, t, bm, 0, gf + 0.55f, 4.2f, 0.62f, cWhite, mTrimCream, "boutique", Hex("#c8343a"));
        // dresses on stands in the window
        Color[] dc = { Hex("#ff6f91"), Hex("#ffd23f"), Hex("#7ad3ff") };
        Material[] dm = { cPink, cYellow, cBlue };
        for (int i = 0; i < 3; i++) Dress(g, bm.MultiplyPoint3x4(V(-3.1f + i * 1.1f, 0.66f, 1.0f)), dm[i]);
        Chimney(g, bm, 3f, d - 2f, top, 1.8f, mBrickRed);
        g.Flush();
        MarkRect(x - w / 2, RowZ - 1.8f, x + w / 2, RowZ);
    }

    static void Dress(Group g, Vector3 p, Material cloth)
    {
        g[mSteel].Lathe(p, Cyl(0.18f, 0.04f), 12);
        g[mSteel].Lathe(p, Cyl(0.025f, 1.0f), 8);
        g[cloth].Lathe(p + V(0, 0.45f, 0), new[] { V2(0, 0), V2(0.42f, 0), V2(0.42f, 0), V2(0.3f, 0.35f), V2(0.16f, 0.7f), V2(0.15f, 0.95f), V2(0.18f, 1.05f), V2(0.18f, 1.05f), V2(0, 1.05f) }, 14);
        g[cWhite].Ball(p + V(0, 1.62f, 0), V(0.2f, 0.24f, 0.2f), 10);
    }

    // furniture: tan plaster, a teal awning, a sofa and a lamp in the window, a mansard-ish roof with dormers
    static void Furniture(float x)
    {
        var (g, bm, t) = Begin("Furniture", x);
        float w = 10f, d = 10f, gf = 4.2f, fh = 3.0f;
        float top = Shell(g, bm, w, d, gf, 1, fh, mPlasterTan, mTrimWhite, mWoodTeal, mWoodTeal, -3.2f, null, mWoodTeal, true, 3);
        Cornice(g, bm, w, top + 0.1f, d, mTrimWhite);
        GableX(g, bm, -w / 2f, w / 2f, 0.2f, d - 0.2f, top + 0.35f, 38f, 0.35f, mShingleBrown, mPlasterTan);
        float tp = Mathf.Tan(38f * Mathf.Deg2Rad);
        foreach (float dx in new[] { -2.5f, 2.5f })
        {
            float zf = 1.4f, yb = top + 0.35f + (zf - 0.2f) * tp;
            Bx(g[mPlasterTan], bm, V(dx, yb + 0.55f, zf + 0.8f), V(1.6f, 1.3f, 1.6f), 0.04f);
            GableZ(g, bm, dx - 0.95f, dx + 0.95f, zf - 0.05f, zf + 1.7f, yb + 1.2f, 38f, 0.15f, mShingleBrown, mPlasterTan);
            Window(g, bm, dx, yb + 0.6f, 0.7f, 0.8f, mTrimWhite, mGlassWin);
        }
        Awning(g, bm, -w / 2f + 0.5f, w / 2f - 0.5f, gf - 0.15f, 1.6f, 0.8f, aTeal, false);
        SignBoard(g, t, bm, 0, gf + 0.55f, 5.4f, 0.6f, cTeal, mTrimWhite, "furniture", Color.white);
        // the sofa, a standing lamp and a side table in the window
        var sofa = TR(bm.MultiplyPoint3x4(V(1.2f, 0.06f, 1.2f)), 0f);
        Bx(g[cTeal], sofa, V(0, 0.32f, 0), V(2.4f, 0.36f, 0.9f), 0.12f, 3);
        Bx(g[cTeal], sofa, V(0, 0.72f, 0.34f), V(2.4f, 0.6f, 0.24f), 0.1f, 3);
        foreach (float s in new[] { -1f, 1f }) Bx(g[cTeal], sofa, V(s * 1.12f, 0.55f, 0), V(0.26f, 0.5f, 0.9f), 0.1f, 3);
        foreach (float s in new[] { -0.55f, 0.55f }) Bx(g[cYellow], sofa, V(s, 0.62f, 0.12f), V(0.4f, 0.36f, 0.14f), 0.07f, 3);
        g[mBrass].Lathe(bm.MultiplyPoint3x4(V(-0.8f, 0.06f, 1.3f)), Cyl(0.02f, 1.6f), 8);
        g[mLantern].Lathe(bm.MultiplyPoint3x4(V(-0.8f, 1.5f, 1.3f)), new[] { V2(0, 0), V2(0.28f, 0), V2(0.28f, 0), V2(0.18f, 0.32f), V2(0.18f, 0.32f), V2(0, 0.32f) }, 12);
        g.Flush();
        MarkRect(x - w / 2, RowZ - 1.7f, x + w / 2, RowZ);
    }

    // music shop: dark brick, three floors, guitars hanging over the door, a dark green front, a hanging sign
    static void Music(float x)
    {
        var (g, bm, t) = Begin("Music", x);
        float w = 8.5f, d = 10f, gf = 4.0f, fh = 3.0f;
        float top = Shell(g, bm, w, d, gf, 2, fh, mBrickMix, mTrimCream, mWoodGreen, mWoodGreen, 0f, null, null, false, 2, true);
        Cornice(g, bm, w, top + 0.1f, d, mTrimCream);
        Bx(g[mRoofFlat], bm, V(0, top + 0.2f, d / 2f), V(w - 0.3f, 0.1f, d - 0.3f), 0f, 0);
        Bx(g[mBrickMix], bm, V(0, top + 0.9f, 0.2f), V(w, 1.3f, 0.4f), 0.06f);
        Bx(g[mTrimCream], bm, V(0, top + 1.6f, 0.2f), V(w + 0.2f, 0.14f, 0.5f), 0.04f);
        Chimney(g, bm, -2.6f, d - 2.5f, top, 2.2f, mBrickMix);
        Awning(g, bm, -w / 2f + 0.5f, -1.0f, gf - 0.15f, 1.3f, 0.7f, aRedWhite);
        Awning(g, bm, 1.0f, w / 2f - 0.5f, gf - 0.15f, 1.3f, 0.7f, aRedWhite);
        SignBoard(g, t, bm, 0, gf + 0.55f, 4.4f, 0.6f, cNavy, mTrimCream, "music shop", Hex("#ffd23f"));
        // three guitars hung over the door, and two in the window
        for (int i = 0; i < 3; i++) Guitar(g, bm.MultiplyPoint3x4(V(-0.85f + i * 0.85f, 2.85f, -0.35f)), new[] { cRed, cYellow, cBlue }[i], 0.75f, 180f);
        Guitar(g, bm.MultiplyPoint3x4(V(-2.6f, 1.0f, 1.0f)), cOrange, 1f, 180f);
        Guitar(g, bm.MultiplyPoint3x4(V(2.6f, 1.0f, 1.0f)), cPurple, 1f, 180f);
        g.Flush();
        MarkRect(x - w / 2, RowZ - 1.4f, x + w / 2, RowZ);
    }

    /// <summary>A guitar standing up (or hanging): two lobes, a waist, a sound hole, a neck and a head, facing -z.</summary>
    static void Guitar(Group g, Vector3 p, Material body, float s, float yaw)
    {
        var m = Matrix4x4.TRS(p, Quaternion.Euler(0, yaw, 0), Vector3.one * s);
        g[body].Ball(m.MultiplyPoint3x4(V(0, 0.28f, 0)), V(0.5f, 0.48f, 0.14f) * s, 12);
        g[body].Ball(m.MultiplyPoint3x4(V(0, 0.62f, 0)), V(0.38f, 0.36f, 0.13f) * s, 12);
        g[cBlack].Lathe(At(m, V(0, 0.5f, 0.07f), V(90, 0, 0)), Cyl(0.07f, 0.01f), 10);
        Bx(g[mWoodDark], m, V(0, 1.05f, 0), V(0.08f, 0.62f, 0.05f), 0.02f);
        Bx(g[mWoodDark], m, V(0, 1.42f, 0), V(0.14f, 0.18f, 0.05f), 0.02f);
    }

    // the brick building with red awnings: a bakery, three floors, bay window, flower boxes
    static void Bakery(float x)
    {
        var (g, bm, t) = Begin("Bakery", x);
        float w = 9f, d = 10f, gf = 4.0f, fh = 3.0f;
        float top = Shell(g, bm, w, d, gf, 2, fh, mBrickOld, mTrimWhite, mWoodWhite, mWoodRed, 2.8f, null, mWoodRed, true, 3);
        Cornice(g, bm, w, top + 0.1f, d, mTrimWhite);
        GableX(g, bm, -w / 2f, w / 2f, 0.2f, d - 0.2f, top + 0.3f, 30f, 0.3f, mShingleGrey, mBrickOld);
        Chimney(g, bm, -3f, 5f, top + 1.5f, 2.0f, mBrickOld);
        Awning(g, bm, -w / 2f + 0.5f, 1.8f, gf - 0.15f, 1.4f, 0.8f, aRed);
        Awning(g, bm, 2.0f, w / 2f - 0.5f, gf - 0.15f, 1.4f, 0.8f, aRed);
        SignBoard(g, t, bm, -0.6f, gf + 0.55f, 3.6f, 0.6f, cWhite, mTrimWhite, "bakery", Hex("#c0413d"));
        // cakes and bread on tiered stands
        for (int i = 0; i < 3; i++)
        {
            Vector3 p = bm.MultiplyPoint3x4(V(-2.6f + i * 1.3f, 0.66f, 0.9f));
            g[mWoodWhite].Lathe(p, Cyl(0.35f, 0.5f), 12);
            g[new[] { cPink, cWhite, cOrange }[i]].Lathe(p + V(0, 0.5f, 0), Cyl(0.26f, 0.28f), 14);
            g[cRed].Ball(p + V(0, 0.84f, 0), Vector3.one * 0.08f, 8);
        }
        // 12.2 (TOWN12c, advisor 01:30): a bakery window: a shelf of loaves and a row of cupcakes beside the cake stands
        for (int s = 0; s < 2; s++)
        {
            Bx(g[mWoodWhite], bm, V(2.4f, 0.9f + s * 0.55f, 0.9f), V(2.4f, 0.05f, 0.45f), 0.01f);
            for (int i = 0; i < 5; i++)
            {
                Vector3 q = bm.MultiplyPoint3x4(V(1.5f + i * 0.45f, 0.99f + s * 0.55f, 0.9f));
                if (s == 0) g[cBrown].Ball(q, V(0.36f, 0.16f, 0.2f), 10);                                   // loaves
                else { g[cOrange].Lathe(q - V(0, 0.08f, 0), Cyl(0.08f, 0.08f), 10); g[new[] { cPink, cWhite, cYellow }[i % 3]].Ball(q + V(0, 0.02f, 0), V(0.18f, 0.12f, 0.18f), 10); }   // cupcakes
            }
        }
        for (int i = 0; i < 4; i++) g[cBrown].Ball(bm.MultiplyPoint3x4(V(-3.4f + i * 0.5f, 0.75f, 1.3f)), V(0.4f, 0.18f, 0.22f), 10);   // baguettes in a basket row
        g.Flush();
        MarkRect(x - w / 2, RowZ - 1.6f, x + w / 2, RowZ);
    }

    // pet shop: yellow plaster, two floors, a big paw sign on a round board, a curved parapet, a dog bed and a fish bowl in the window
    static void PetShop(float x)
    {
        var (g, bm, t) = Begin("PetShop", x);
        float w = 8.5f, d = 10f, gf = 4.0f, fh = 3.0f;
        float top = Shell(g, bm, w, d, gf, 1, fh, mPlasterYellow, mTrimWhite, mWoodWhite, mWoodTeal, -2.4f, null, null, true, 2);
        Cornice(g, bm, w, top + 0.1f, d, mTrimWhite, false);
        Bx(g[mRoofFlat], bm, V(0, top + 0.2f, d / 2f), V(w - 0.3f, 0.1f, d - 0.3f), 0f, 0);
        // a rounded gable parapet holding the paw sign
        var arch = new List<Vector2>();
        for (int i = 0; i <= 16; i++) { float a = Mathf.PI * i / 16f; arch.Add(V2(Mathf.Cos(a) * 2.6f, Mathf.Sin(a) * 1.6f)); }
        g[mPlasterYellow].Extrude(At(bm, V(0, top + 0.3f, 0.2f)), arch.ToArray(), 0.4f);
        Bx(g[mPlasterYellow], bm, V(0, top + 0.15f, 0.2f), V(w, 0.3f, 0.4f), 0.04f);
        Vector3 pc = bm.MultiplyPoint3x4(V(0, top + 1.2f, -0.05f));
        g[cWhite].Lathe(At(TR(pc), V(0, 0, 0), V(-90, 0, 0)), Cyl(1.1f, 0.12f), 28);
        g[cOrange].Lathe(At(TR(pc), V(0, 0, -0.01f), V(-90, 0, 0)), Torus(1.1f, 0.08f, 8), 28);
        var paw = g[cBrown];
        paw.Ball(pc + V(0, -0.22f, -0.16f), V(0.8f, 0.62f, 0.12f), 14);
        for (int i = 0; i < 4; i++) { float a = Mathf.Deg2Rad * (-50f + i * 33f); paw.Ball(pc + V(Mathf.Sin(a) * 0.58f, 0.22f + Mathf.Cos(a) * 0.2f, -0.16f), V(0.3f, 0.36f, 0.1f), 12); }
        Awning(g, bm, -w / 2f + 0.5f, w / 2f - 0.5f, gf - 0.15f, 1.5f, 0.8f, aYellowWhite);
        SignBoard(g, t, bm, 0, gf + 0.55f, 4.2f, 0.6f, cWhite, mTrimWhite, "pet shop", Hex("#7b4a33"));
        // a dog bed, a ball, a fish bowl
        Vector3 bp = bm.MultiplyPoint3x4(V(1.4f, 0.06f, 1.2f));
        g[cRed].Lathe(bp, Torus(0.45f, 0.16f, 8), 16);
        g[cTeal].Lathe(bp, Cyl(0.45f, 0.08f), 16);
        g[cYellow].Ball(bp + V(0.8f, 0.14f, -0.3f), Vector3.one * 0.26f, 10);
        g[mWoodWhite].Lathe(bm.MultiplyPoint3x4(V(-0.9f, 0.06f, 1.2f)), Cyl(0.3f, 0.8f), 12);
        g[mGlassShop].Ball(bm.MultiplyPoint3x4(V(-0.9f, 1.1f, 1.2f)), Vector3.one * 0.6f, 14);
        g[cOrange].Ball(bm.MultiplyPoint3x4(V(-0.85f, 1.1f, 1.2f)), V(0.16f, 0.1f, 0.06f), 8);
        g.Flush();
        MarkRect(x - w / 2, RowZ - 1.6f, x + w / 2, RowZ);
    }

    // science lab: pale plaster, a mint awning, ribbon windows, a telescope dome on the roof
    static void ScienceLab(float x)
    {
        var (g, bm, t) = Begin("ScienceLab", x);
        float w = 10f, d = 10f, gf = 4.2f, fh = 3.2f;
        float top = Shell(g, bm, w, d, gf, 1, fh, mPlasterPale, mPlasterMint, mWoodWhite, mWoodTeal, 3.0f, null, null, false, 4);
        Cornice(g, bm, w, top + 0.1f, d, mTrimWhite, false);
        Bx(g[mPlasterPale], bm, V(0, top + 0.6f, 0.2f), V(w, 0.8f, 0.4f), 0.06f);
        Bx(g[mRoofFlat], bm, V(0, top + 0.2f, d / 2f), V(w - 0.3f, 0.1f, d - 0.3f), 0f, 0);
        // the telescope on a round roof deck
        Vector3 c = bm.MultiplyPoint3x4(V(-1.2f, top + 0.25f, 4.5f));
        g[mPlasterMint].Lathe(c, Cyl(1.6f, 0.4f), 24);
        var tm = Matrix4x4.TRS(c + V(0, 0.4f, 0), Quaternion.Euler(0, 30f, 0), Vector3.one);
        foreach (float a in new[] { 0f, 120f, 240f })
        {
            var foot = tm.MultiplyPoint3x4(Quaternion.Euler(0, a, 0) * V(0.8f, 0, 0));
            Rod(g[mIron], foot, tm.MultiplyPoint3x4(V(0, 1.6f, 0)), 0.07f);
        }
        var tube = Matrix4x4.TRS(tm.MultiplyPoint3x4(V(0, 1.75f, 0)), Quaternion.Euler(0, 30f, 0) * Quaternion.Euler(-35f, 0, 0) * Quaternion.Euler(90f, 0, 0), Vector3.one);
        g[mSteel].Lathe(tube, new[] { V2(0, -1.3f), V2(0.18f, -1.3f), V2(0.18f, -1.3f), V2(0.24f, 0.2f), V2(0.32f, 1.4f), V2(0.32f, 1.4f), V2(0.27f, 1.4f) }, 16);
        g[cNavy].Lathe(tube, new[] { V2(0, -0.2f), V2(0.27f, -0.2f), V2(0.27f, -0.2f), V2(0.27f, 0.25f), V2(0.27f, 0.25f), V2(0, 0.25f) }, 16);
        Awning(g, bm, -w / 2f + 0.5f, w / 2f - 0.5f, gf - 0.15f, 1.5f, 0.8f, aMintWhite);
        SignBoard(g, t, bm, 0, gf + 0.55f, 5.0f, 0.62f, cWhite, mPlasterMint, "science lab", Hex("#2c3c6c"));
        SignBoard(g, t, bm, 0, top + 0.62f, 4.6f, 0.55f, cWhite, mPlasterMint, "science lab", Hex("#2c3c6c"), 0f);
        // a globe and flasks in the window
        Vector3 gp = bm.MultiplyPoint3x4(V(-2.6f, 0.66f, 1.1f));
        g[mWoodDark].Lathe(gp, Cyl(0.2f, 0.7f), 10);
        g[cBlue].Ball(gp + V(0, 1.0f, 0), Vector3.one * 0.6f, 14);
        g[cGreen].Ball(gp + V(0.12f, 1.12f, -0.2f), V(0.25f, 0.2f, 0.15f), 8);
        for (int i = 0; i < 3; i++)
        {
            Vector3 fp = bm.MultiplyPoint3x4(V(0.4f + i * 0.5f, 0.66f, 1.1f));
            g[new[] { cGreen, cPink, cBlue }[i]].Lathe(fp, new[] { V2(0, 0), V2(0.2f, 0), V2(0.2f, 0), V2(0.07f, 0.3f), V2(0.06f, 0.5f), V2(0.06f, 0.5f), V2(0, 0.5f) }, 12);
        }
        g.Flush();
        MarkRect(x - w / 2, RowZ - 1.6f, x + w / 2, RowZ);
    }

    // library: stone, arched windows, four columns, a pediment, wide steps, lamps at the steps
    static void Library(float x)
    {
        var (g, bm, t) = Begin("Library", x);
        float w = 14f, d = 12f, h1 = 5.0f, h2 = 4.4f, top = h1 + h2;
        Bx(g[mStone], bm, V(0, top / 2f, 1.6f + (d - 1.6f) / 2f), V(w, top, d - 1.6f), 0.1f, 3);
        Bx(g[mStone], bm, V(0, 0.6f, d / 2f), V(w + 0.3f, 1.2f, d + 0.3f), 0.06f);                               // plinth
        Bx(g[mStone], bm, V(0, h1 + 0.1f, 1.45f), V(w + 0.2f, 0.3f, 0.5f), 0.06f);
        // the portico: a deep porch with four columns, an entablature and a pediment
        float pz = 0.0f;
        for (int i = 0; i < 4; i++)
        {
            float cx = -3.3f + i * 2.2f;
            g[mStone].Lathe(bm.MultiplyPoint3x4(V(cx, 1.2f, pz + 0.5f)), new[] {
                V2(0, 0), V2(0.48f, 0), V2(0.48f, 0), V2(0.48f, 0.2f), V2(0.48f, 0.2f), V2(0.38f, 0.3f), V2(0.34f, 0.45f), V2(0.3f, 4.6f), V2(0.36f, 4.75f),
                V2(0.46f, 4.9f), V2(0.46f, 4.9f), V2(0.46f, 5.05f), V2(0.46f, 5.05f), V2(0, 5.05f) }, 14);
        }
        Bx(g[mStone], bm, V(0, 6.55f, pz + 0.6f), V(9.6f, 0.9f, 1.8f), 0.06f);
        Cornice(g, bm, 9.6f, 7.1f, 2.2f, mStone, true);
        g[mStone].Extrude(At(bm, V(0, 7.3f, pz + 0.55f)), new[] { V2(-5.0f, 0), V2(5.0f, 0), V2(0, 1.9f) }, 1.7f);
        BxR(g[mShingleGrey], bm, V(-2.5f, 8.3f, pz + 0.55f), V(0, 0, 20.8f), V(5.6f, 0.14f, 1.9f), 0.03f);
        BxR(g[mShingleGrey], bm, V(2.5f, 8.3f, pz + 0.55f), V(0, 0, -20.8f), V(5.6f, 0.14f, 1.9f), 0.03f);
        g[cWhite].Lathe(At(bm, V(0, 7.95f, pz - 0.32f), V(-90, 0, 0)), Cyl(0.45f, 0.06f), 20);   // a round medallion in the pediment
        // steps across the front
        for (int i = 0; i < 5; i++) Bx(g[mStone], bm, V(0, 0.12f + i * 0.24f, -2.2f + i * 0.45f), V(10.5f - i * 0.2f, 0.24f, 0.9f), 0.03f);
        // the doors and arched windows behind the columns, more on the wings
        Bx(g[mWoodDark], bm, V(0, 2.75f, 1.55f), V(1.8f, 3.0f, 0.1f), 0.03f);
        g[mGlassWin].Box(At(bm, V(0, 3.4f, 1.48f)), V(1.2f, 1.2f, 0.02f), 0f, 0, 0);
        foreach (float wx in new[] { -2.2f, 2.2f }) Window(g, At(bm, V(0, 0, 1.6f)), wx, 3.0f, 1.2f, 2.0f, mStone, mGlassWin, null, false, true);
        foreach (float wx in new[] { -5.8f, 5.8f })
        {
            Window(g, At(bm, V(0, 0, 1.6f)), wx, 3.0f, 1.3f, 2.2f, mStone, mGlassWin, null, false, true);
            Window(g, At(bm, V(0, 0, 1.6f)), wx, 6.9f, 1.3f, 1.6f, mStone, mGlassWin, null, false, true);
        }
        foreach (float wx in new[] { -2.2f, 2.2f }) Window(g, At(bm, V(0, 0, 1.6f)), wx, 6.9f, 1.0f, 1.0f, mStone, mGlassWinB, null, false, true);
        Cornice(g, At(bm, V(0, 0, 1.6f)), w, top + 0.1f, d - 1.6f, mStone, true);
        GableX(g, bm, -w / 2f + 0.4f, w / 2f - 0.4f, 1.8f, d, top + 0.4f, 24f, 0.2f, mShingleGrey, mStone);
        SignBoard(g, t, At(bm, V(0, 0, -0.32f)), 0, 6.55f, 4.2f, 0.5f, cWhite, mStone, "library", Hex("#5a4a3a"), 0f);
        // lamps on the cheek walls of the steps
        foreach (float s in new[] { -1f, 1f })
        {
            Bx(g[mStone], bm, V(s * 5.6f, 0.7f, -1.4f), V(0.8f, 1.4f, 2.6f), 0.05f);
            g[mIron].Lathe(bm.MultiplyPoint3x4(V(s * 5.6f, 1.4f, -2.3f)), Cyl(0.06f, 1.0f), 8);
            g[mLantern].Lathe(bm.MultiplyPoint3x4(V(s * 5.6f, 2.35f, -2.3f)), new[] { V2(0, 0), V2(0.16f, 0), V2(0.16f, 0), V2(0.2f, 0.3f), V2(0.2f, 0.3f), V2(0, 0.42f) }, 8);
            s_Lamps.Add(bm.MultiplyPoint3x4(V(s * 5.6f, 2.5f, -2.3f)));
        }
        Bed(g, bm.MultiplyPoint3x4(V(-6.4f, 0, -1.6f)), 1.0f, 2.4f, 1.2f);
        Bed(g, bm.MultiplyPoint3x4(V(6.4f, 0, -1.6f)), 1.0f, 2.4f, 1.2f);
        g.Flush();
        MarkRect(x - w / 2, RowZ - 2.8f, x + w / 2, RowZ);
    }

    // writing studio: brick, a red striped awning, three floors, a giant yellow pencil on the roof
    static void Writing(float x)
    {
        var (g, bm, t) = Begin("Writing", x);
        float w = 11f, d = 10f, gf = 4.2f, fh = 3.0f;
        float top = Shell(g, bm, w, d, gf, 2, fh, mBrickRed, mTrimWhite, mWoodWhite, mWoodRed, -3.4f, null, null, true, 4);
        Cornice(g, bm, w, top + 0.1f, d, mTrimWhite);
        Bx(g[mRoofFlat], bm, V(0, top + 0.2f, d / 2f), V(w - 0.3f, 0.1f, d - 0.3f), 0f, 0);
        Bx(g[mBrickRed], bm, V(0, top + 0.7f, 0.2f), V(w, 0.9f, 0.4f), 0.06f);
        Bx(g[mTrimWhite], bm, V(0, top + 1.2f, 0.2f), V(w + 0.2f, 0.12f, 0.5f), 0.04f);
        // the pencil: a hexagonal yellow body lying on two cradles, a wooden cone, a lead tip, a ferrule and a pink eraser
        var pm = Matrix4x4.TRS(bm.MultiplyPoint3x4(V(0.5f, top + 2.0f, 3.5f)), Quaternion.Euler(0, 0, 12f) * Quaternion.Euler(0, 0, -90f), Vector3.one);
        g[cPencil].Lathe(pm, new[] { V2(0, -3.6f), V2(0.55f, -3.6f), V2(0.55f, -3.6f), V2(0.55f, 3.2f), V2(0.55f, 3.2f), V2(0, 3.2f) }, 6);
        g[mWood].Lathe(pm, new[] { V2(0, 3.2f), V2(0.53f, 3.2f), V2(0.53f, 3.2f), V2(0.14f, 4.3f), V2(0.14f, 4.3f), V2(0, 4.3f) }, 12);
        g[cBlack].Lathe(pm, new[] { V2(0, 4.29f), V2(0.15f, 4.29f), V2(0.15f, 4.29f), V2(0.0f, 4.75f) }, 12);
        g[mSteel].Lathe(pm, Cyl(0.58f, 0.6f, -4.2f), 16);
        g[cPink].Lathe(pm, new[] { V2(0, -4.9f), V2(0.45f, -4.9f), V2(0.53f, -4.8f), V2(0.55f, -4.6f), V2(0.55f, -4.2f), V2(0.55f, -4.2f), V2(0, -4.2f) }, 16);
        foreach (float dx in new[] { -2.4f, 2.6f }) Bx(g[mIron], bm, V(dx, top + 0.9f, 3.5f), V(0.3f, 1.4f, 0.8f), 0.05f);
        Awning(g, bm, -w / 2f + 0.5f, w / 2f - 0.5f, gf - 0.15f, 1.8f, 0.9f, aRedWhite);
        SignBoard(g, t, bm, 0.6f, gf + 0.55f, 6.2f, 0.66f, cYellow, cRed, "writing studio", Hex("#b8282e"));
        // a giant book and pencils in the window
        var bk = TR(bm.MultiplyPoint3x4(V(-0.4f, 0.66f, 1.1f)), 15f);
        Bx(g[cNavy], bk, V(0, 0.6f, 0), V(0.9f, 1.2f, 0.2f), 0.04f);
        Bx(g[cWhite], bk, V(0.02f, 0.6f, 0), V(0.86f, 1.12f, 0.16f), 0.02f);
        for (int i = 0; i < 4; i++) { var pp = Matrix4x4.TRS(bm.MultiplyPoint3x4(V(1.6f + i * 0.35f, 0.7f, 1.1f)), Quaternion.Euler(0, 0, -10f + i * 6f), Vector3.one); g[new[] { cYellow, cRed, cBlue, cGreen }[i]].Lathe(pp, Cyl(0.06f, 1.0f), 6); }
        Chimney(g, bm, 4f, 7f, top, 1.6f, mBrickRed);
        g.Flush();
        MarkRect(x - w / 2, RowZ - 1.9f, x + w / 2, RowZ);
    }

    // ---------- the east block (frames the plaza on the right) and fillers beyond the row ----------

    static void MakeEastBlock()
    {
        // a corner building facing west onto the plaza
        var t = Node("EastBlock", s_Root);
        // 12.2 (TOWN12e): each of the three buildings is an object of its own with one renderer (Fade12_EastBlock_1..3): from the play camera they
        // stand between the lens and her when she walks the street's east end, so the follow camera fades the one in the way
        int eb = 0;
        foreach (var (z, w, floors, wall, aw) in new[] { (-20.5f, 9.8f, 2, mBrickRed, aTealWhite), (-10.6f, 9.8f, 3, mPlasterPeach, aRedWhite), (-0.8f, 9.6f, 2, mBrickTan, aTealWhite) })
        {
            var g = new Group("Fade12_EastBlock_" + (++eb), t, true, 0.6f);
            var bm = TR(V(38f, 0f, z), 90f);   // front faces -x
            float top = Shell(g, bm, w, 10f, 4.0f, floors, 3.0f, wall, mTrimWhite, mWoodWhite, mWoodNavy, 2.4f, null, null, true);
            SideDecor(g, bm, w, 10f, 4.0f, floors, 3.0f, true, true, true);   // 12.3 (HILL12): the flanks and the back are not blank when the building in front fades
            Cornice(g, bm, w, top + 0.1f, 10f, mTrimWhite);
            Bx(g[mRoofFlat], bm, V(0, top + 0.2f, 5f), V(w - 0.3f, 0.1f, 9.7f), 0f, 0);
            Awning(g, bm, -w / 2f + 0.5f, w / 2f - 0.5f, 3.85f, 1.6f, 0.8f, aw);
            EastSign(g, t, bm, eb);   // 12 (CAM12, advisor point 6): a shop sign with an emblem at street level, like the north row's
            Chimney(g, bm, -2f, 6f, top, 1.6f, wall);
            g.FlushAs("Fade12_EastBlock_" + eb);
        }
        MarkRect(38f, -26f, 48f, 4.2f);
        // fillers along the row beyond both ends (seen from the aerial views)
        s_Seg = 0;
        var fn = Node("RowFillers", s_Root);
        var f = new Group("RowFillers", fn, true, 0.4f);   // east end; 12.2 (TOWN12c): the west end is its own group, so each end stays a shadow caster
        var fw = new Group("RowFillersWest", fn, true, 0.4f);
        Material[] walls = { mPlasterBlue, mBrickTan, mPlasterLilac, mBrickMix, mPlasterPeach, mPlasterMint };
        Material[] roofs = { mShingleGreyL, mShingleRed, mShingleBrownL, mShingleGreenL };   // 12.3 (HILL12): lighter than r8's
        float xx = 42.2f;
        for (int i = 0; i < 5; i++)
        {
            float w = Rnd(7.5f, 9.5f);
            Filler(f, V(xx + w / 2f, Kerb, RowZ), 0f, w, RndI(1, 3), walls[i % walls.Length], roofs[i % roofs.Length]);
            xx += w + 0.05f;
        }
        xx = -50.2f;
        for (int i = 0; i < 5; i++)
        {
            float w = Rnd(7.5f, 9.5f);
            Filler(fw, V(xx - w / 2f, Kerb, RowZ + 1f), 0f, w, RndI(1, 3), walls[(i + 3) % walls.Length], roofs[(i + 1) % roofs.Length]);
            xx -= w + 0.05f;
        }
        f.Flush(); fw.Flush();
        s_Seg = 1;
    }

    /// <summary>
    /// 12 (CAM12): a fascia sign board for an east-block shop, with a small emblem instead of lettering (a TextMeshPro text would stay behind when the block fades):
    /// 1 flowers, 2 an ice cream cone, 3 books. Part of the building's own mesh, so it fades with it.
    /// </summary>
    static void EastSign(Group g, Transform t, Matrix4x4 bm, int n)
    {
        const float gf = 4.0f;
        Material board = n == 1 ? cWhite : n == 2 ? cTeal : cYellow;
        Material edge = n == 1 ? cRed : mTrimWhite;
        SignBoard(g, t, bm, 0f, gf + 0.55f, 3.4f, 0.6f, board, edge, "", Color.white);
        float y = gf + 0.55f + 0.18f, z = -0.74f;
        if (n == 1)
        {
            foreach (float dx in new[] { -1.0f, 0f, 1.0f })
            {
                g[cGreen].Box(At(bm, V(dx, y - 0.22f, z)), V(0.07f, 0.4f, 0.05f), 0.01f, 0, 0);
                for (int k = 0; k < 5; k++)
                {
                    float a = k * 72f * Mathf.Deg2Rad;
                    g[cPink].Ball(V3(bm, dx + Mathf.Cos(a) * 0.17f, y + 0.08f + Mathf.Sin(a) * 0.17f, z), Vector3.one * 0.2f, 8);
                }
                g[cYellow].Ball(V3(bm, dx, y + 0.08f, z - 0.04f), Vector3.one * 0.16f, 8);
            }
        }
        else if (n == 2)
        {
            foreach (float dx in new[] { -0.9f, 0.9f })
            {
                Rod(g[cOrange], V3(bm, dx, y - 0.36f, z), V3(bm, dx, y + 0.0f, z), 0.15f);
                g[cPink].Ball(V3(bm, dx, y + 0.1f, z), Vector3.one * 0.34f, 10);
                g[cWhite].Ball(V3(bm, dx, y + 0.32f, z), Vector3.one * 0.26f, 10);
            }
            g[mTrimWhite].Box(At(bm, V(0f, y, z)), V(0.9f, 0.18f, 0.05f), 0.02f, 0, 0);
        }
        else
        {
            Material[] cols = { cRed, cBlue, cGreen, cOrange, cPink };
            for (int k = 0; k < 5; k++)
                foreach (float s in new[] { -1f, 1f })
                    g[cols[k]].Box(At(bm, V(s * (0.35f + k * 0.22f), y - 0.02f, z)), V(0.17f, 0.62f - (k % 2) * 0.08f, 0.05f), 0.015f, 0, 0);
        }
    }

    /// <summary>A plainer town building (shop front, windows, a cornice or a gable): fillers at the edges, the back rows, the hill (with <paramref name="shop"/> false).</summary>
    static void Filler(Group g, Vector3 p, float yaw, float w, int floors, Material wall, Material roof, bool shop = true, float d = 9f, bool sides = false, bool rear = false)
    {
        var bm = TR(p, yaw);
        float gf = shop ? 3.8f : 3.0f, fh = 2.9f, top;
        if (shop) top = Shell(g, bm, w, d, gf, floors, fh, wall, mTrimWhite, mWoodWhite, mWoodGreen, w * 0.25f, null, null, RndI(0, 2) == 0);
        else
        {
            top = gf + floors * fh;
            Bx(g[wall], bm, V(0, top / 2f - 1.5f, d / 2f), V(w, top + 3f, d), 0.08f);   // a foundation 3 m into the ground (houses on the slope)
            for (int f = 0; f <= floors; f++) for (int i = 0; i < 2; i++) Window(g, bm, (i - 0.5f) * w * 0.5f, 1.5f + f * fh, 0.9f, 1.2f, mTrimWhite, (f + i) % 3 == 0 ? mGlassWinB : mGlassWin);
            Bx(g[mWoodNavy], bm, V(w * 0.3f, 1.1f, -0.03f), V(0.9f, 2.1f, 0.08f), 0.02f);
        }
        if (sides || rear) SideDecor(g, bm, w, d, gf, floors, fh, shop, sides, rear);   // 12.3 (HILL12)
        if (RndI(0, 2) == 0) FillerTop(g, bm, p, w, d, top, wall);
        else
        {
            float pitch = Rnd(28f, 40f);
            GableX(g, bm, -w / 2f, w / 2f, 0f, d, top, pitch, 0.35f, roof, wall);
            if (rear && !shop && w > 6.4f) { Dormer(g, bm, -w * 0.25f, d, top, pitch, roof, wall); Dormer(g, bm, w * 0.25f, d, top, pitch, roof, wall); }   // 12.3 (HILL12): the roof the camera looks over
        }
        if (RndI(0, 3) == 0) Chimney(g, bm, w * 0.3f, d * 0.6f, top, 2.2f, mBrickOld);
    }

    /// <summary>
    /// 12.2 (POLISH12, advisor 07:20: "the buildings behind the main row on the left are dark flat roofs: lighten them"): what was a filler's flat top (a
    /// cornice slab, read from the play camera as a dark grey-mauve lid) is now, by the building's place (no draw, so the layout is unchanged), either a parapet
    /// roof (the cornice, a low parapet in the wall's own material with a cream coping, a light stone deck and a small stair hut at the back) or a low
    /// pitched roof in the light tan shingle.
    /// </summary>
    static void FillerTop(Group g, Matrix4x4 bm, Vector3 p, float w, float d, float top, Material wall)
    {
        if (Mathf.Abs(Mathf.RoundToInt(p.x * 0.37f + p.z * 0.23f)) % 2 == 0)
        {
            Cornice(g, bm, w, top + 0.1f, d, mTrimWhite, false);
            float y0 = top + 0.4f, ph = 0.55f, t = 0.24f, W = w + 0.3f, D = d + 0.3f, zc = d / 2f - 0.25f;
            Bx(g[mRoofFlat], bm, V(0, y0 + 0.04f, zc), V(W - 0.1f, 0.08f, D - 0.1f), 0f, 0);
            Bx(g[wall], bm, V(0, y0 + ph / 2f, zc - D / 2f + t / 2f), V(W, ph, t), 0f, 0);
            Bx(g[wall], bm, V(0, y0 + ph / 2f, zc + D / 2f - t / 2f), V(W, ph, t), 0f, 0);
            foreach (float sx in new[] { -1f, 1f }) Bx(g[wall], bm, V(sx * (W / 2f - t / 2f), y0 + ph / 2f, zc), V(t, ph, D - 2f * t), 0f, 0);
            Bx(g[mTrimCream], bm, V(0, y0 + ph + 0.04f, zc - D / 2f + t / 2f), V(W + 0.08f, 0.08f, t + 0.08f), 0f, 0);
            Bx(g[mTrimCream], bm, V(0, y0 + ph + 0.04f, zc + D / 2f - t / 2f), V(W + 0.08f, 0.08f, t + 0.08f), 0f, 0);
            foreach (float sx in new[] { -1f, 1f }) Bx(g[mTrimCream], bm, V(sx * (W / 2f - t / 2f), y0 + ph + 0.04f, zc), V(t + 0.08f, 0.08f, D - 2f * t), 0f, 0);
            if (w > 6.5f) Bx(g[mTrimCream], bm, V(w * 0.22f, y0 + 0.8f, d * 0.72f), V(1.8f, 1.6f, 1.4f), 0f, 0);   // a stair hut toward the back
        }
        else GableX(g, bm, -w / 2f, w / 2f, 0f, d, top, 24f, 0.3f, mShingleTan, wall);
    }

    // ---------- behind: back rows, the clock tower, the hill with houses and trees ----------

    static float HillY(float x, float z)
    {
        float t = Mathf.Clamp01((z - 40f) / 90f);
        float h = 34f * t * t * (3f - 2f * t);
        float side = Mathf.Clamp01((Mathf.Abs(x) - 75f) / 60f);
        h = Mathf.Max(h, 22f * side * side * Mathf.Clamp01((z + 40f) / 60f));
        h += 2.2f * Mathf.Sin(x * 0.07f + 1.3f) * Mathf.Sin(z * 0.09f) * t;
        return h - 0.15f;
    }

    /// <summary>
    /// 12.2 (TOWN12e): a hill house: plain walls set into the slope (the body starts at the lower front corner and runs 2 m into the ground, so no wall
    /// stands out on stilts), always under a pitched roof with an overhang (ridge along the front), a door and two dark windows a floor; no trim,
    /// cornice or flat roof (round 6's houses read as floating boxes). Look generator only.
    /// </summary>
    static void HillHouse(Group g, float x, float z, float yaw, float w, float d, int floors, Material wall, Material roof)
    {
        var rot = Quaternion.Euler(0, yaw, 0);
        Vector3 l = rot * V(-w / 2f, 0, 0), r = rot * V(w / 2f, 0, 0);
        float y0 = Mathf.Min(HillY(x + l.x, z + l.z), HillY(x + r.x, z + r.z));
        var bm = TR(V(x, y0, z), yaw);
        float eave = 2.8f + floors * 2.6f, pitch = LR(34f, 42f), half = d / 2f, over = 0.45f, tp = Mathf.Tan(pitch * Mathf.Deg2Rad);
        float rise = half * tp, ridge = eave + rise, L = (half + over) / Mathf.Cos(pitch * Mathf.Deg2Rad);
        Bx(g[wall], bm, V(0, eave / 2f - 1f, half), V(w, eave + 2f, d), 0f, 0);
        Vector3 e0 = V(0, eave - over * tp, -over), e1 = V(0, eave - over * tp, d + over), r0 = V(0, ridge, half);
        BxR(g[roof], bm, (e0 + r0) / 2f + V(0, 0.09f, 0), V(-pitch, 0, 0), V(w + 2f * over, 0.18f, L), 0f, 0);
        BxR(g[roof], bm, (e1 + r0) / 2f + V(0, 0.09f, 0), V(-pitch, 180, 0), V(w + 2f * over, 0.18f, L), 0f, 0);
        var tri = new[] { V2(0f, eave), V2(-half, ridge), V2(-d, eave) };
        foreach (float gx in new[] { -w / 2f + 0.15f, w / 2f - 0.15f }) g[wall].Extrude(At(bm, V(gx, 0, 0), V(0, 90, 0)), tri, 0.3f);
        for (int f = 0; f <= floors; f++)
            foreach (float wx in new[] { -w * 0.28f, w * 0.28f })
                Bx(g[LRI(0, 3) == 0 ? mGlassWin : mGlassWinB], bm, V(wx, 1.4f + f * 2.6f, -0.03f), V(0.8f, 1.05f, 0.08f), 0f, 0);
        Bx(g[mWoodNavy], bm, V(0, 1.05f, -0.03f), V(0.95f, 2.1f, 0.08f), 0f, 0);
        if (LRI(0, 3) == 0) Bx(g[wall], bm, V(w * 0.3f, ridge - 0.2f, half + 0.8f), V(0.55f, 1.6f, 0.55f), 0f, 0);
    }

    // ---------- 12.3 (HILL12): the hill's villages, varied trees, and detail on the sides of the buildings that stay when the one in front fades ----------

    static System.Random s_HillRng;   // the new hill content has its own generator: the layout and look generators draw exactly as before
    static float HR(float a, float b) { return a + (float)s_HillRng.NextDouble() * (b - a); }
    static int HRI(int a, int b) { return s_HillRng.Next(a, b); }
    static Material mHillWarm, mHillCypress, mHillBlossom;
    static Material[] mHillWalls2, mHillRoofs2;

    /// <summary>
    /// 12.3 (HILL12, advisor 07:20: "houses with roofs and windows, grouped, more varied trees"): seven villages on the hill, each a few terraced rows of joined
    /// houses (different widths, gables along or facing the town, an L-shaped wing now and then, chimneys, lit windows, a door with a porch roof, a clipped hedge
    /// in front, a tree or a lane in the gaps), with orchards and trees behind each row and a soft screen in front. Look generator only (own RNG).
    /// </summary>
    static void HillVillages(Group hh, Group tr)
    {
        s_HillRng = new System.Random(1203);
        bool keepFar = s_Far; s_Far = true;
        var vills = new[] { (-100f, 60f, 44f, 3), (-66f, 86f, 46f, 3), (-30f, 120f, 44f, 2), (14f, 106f, 50f, 3), (52f, 80f, 48f, 3), (88f, 106f, 40f, 3), (112f, 64f, 30f, 2) };
        int houses = 0, trees = 0;
        foreach (var (cx, cz, wid, rows) in vills)
        {
            for (int r = 0; r < rows; r++)
            {
                float z = cz + r * HR(9.8f, 11.2f), x = cx - wid / 2f + HR(0f, 3f) + (r % 2) * 3f;
                while (x < cx + wid / 2f)
                {
                    if (HRI(0, 6) == 0) { x += HR(3.5f, 5.5f); HillTreeAt(tr, x - 2f, z + HR(-1f, 1f), HR(0.9f, 1.3f)); trees++; continue; }
                    float w = HR(5.5f, 8.2f), d = HR(5f, 7f), xc = x + w / 2f, zc = z + HR(-1f, 1f);
                    Material wall = HRI(0, 3) == 0 ? mHillWalls2[HRI(0, mHillWalls2.Length)] : mHillWalls[HRI(0, mHillWalls.Length)];
                    Material roof = HRI(0, 2) == 0 ? mHillRoofs2[HRI(0, mHillRoofs2.Length)] : mHillRoofs[HRI(0, mHillRoofs.Length)];
                    HillHouse2(hh, xc, zc, Mathf.Clamp(xc * 0.2f, -18f, 18f) + HR(-4f, 4f), w, d, HRI(0, 2), wall, roof, HRI(0, 4) == 0 ? 2 : HRI(0, 3) == 0 ? 1 : 0);
                    houses++;
                    x += w + HR(0.6f, 2.4f);
                }
                for (int k = 0; k < Mathf.RoundToInt(wid / 6f); k++) { HillTreeAt(tr, cx + HR(-wid / 2f, wid / 2f), z + HR(6.5f, 9.5f), HR(0.8f, 1.35f)); trees++; }
                if (r == 0)   // an orchard in rows beside the first row, and a soft screen of mixed trees in front of the village
                {
                    float ox = cx + (HRI(0, 2) == 0 ? -1f : 1f) * (wid / 2f + 6f);
                    for (int i = 0; i < 3; i++) for (int j = 0; j < 4; j++) { HillTree(tr, V(ox + i * 4.2f, Mathf.Max(0f, HillY(ox + i * 4.2f, z + j * 4f)), z + j * 4f), HR(0.7f, 0.9f), 92 + HRI(0, 8)); trees++; }
                    for (int k = 0; k < 9; k++) { HillTreeAt(tr, cx + HR(-wid / 2f - 4f, wid / 2f + 4f), z - HR(5f, 9f), HR(0.9f, 1.4f)); trees++; }
                }
            }
        }
        // wooded belts and slopes between the villages: mixed trees (conifers and cypresses too), loose clumps
        for (int i = 0; i < 520; i++)
        {
            float x = HR(-135f, 135f), z = HR(52f, 175f);
            if (Mathf.Abs(x + 14f) < 10f && z < 70f) continue;
            HillTreeAt(tr, x, z, HR(0.8f, 1.4f)); trees++;
        }
        s_Far = keepFar;
        Debug.Log("WT_TOWN12_HILL12 villages=" + vills.Length + " houses=" + houses + " trees=" + trees);
    }

    static void HillTreeAt(Group g, float x, float z, float s) { HillTree(g, V(x, Mathf.Max(0f, HillY(x, z)) - 0.15f, z), s, HRI(0, 100)); }

    /// <summary>12.3 (HILL12): a far tree of one of seven shapes by <paramref name="pick"/> (0..99): round, cypress, pine, umbrella, blossom, bush, orchard. Ball scales are diameters.</summary>
    static void HillTree(Group g, Vector3 p, float s, int pick)
    {
        Material[] leaves = { mHillLeaf1, mHillLeaf2, mHillLeaf3, mHillWarm };
        if (pick < 45)   // round: a full lumpy crown of three overlapping masses on a short trunk
        {
            Material m = leaves[HRI(0, leaves.Length)];
            g[mHillTrunk].Lathe(p, new[] { V2(0, 0), V2(0.4f * s, 0), V2(0.28f * s, 1.0f * s), V2(0.14f * s, 1.9f * s), V2(0, 1.9f * s) }, 5);
            Vector3 cc = p + V(0, 3.5f * s, 0);
            int c0 = g[m].VertexCount;
            g[m].Ball(cc, V(5.4f * s, 4.4f * s, 5.4f * s), 6);
            g[m].Lumps(c0, 0.5f * s, 1.0f / s, HR(0f, 6f));
            for (int i = 0; i < 2; i++) g[leaves[HRI(0, leaves.Length)]].Ball(cc + Quaternion.Euler(0, HR(0f, 360f), 0) * V(2.2f * s, HR(-0.4f, 0.9f) * s, 0), V(3.6f * s, 3.2f * s, 3.6f * s), 6);
        }
        else if (pick < 55)   // cypress / poplar: a slim dark spindle
        {
            float h = HR(0.8f, 1.05f);
            g[mHillCypress].Lathe(p, new[] { V2(0, 0), V2(0.8f * s, 0.2f * s), V2(1.4f * s, 2.6f * s * h), V2(1.2f * s, 5.4f * s * h), V2(0.6f * s, 7.8f * s * h), V2(0, 9.5f * s * h) }, 6);
        }
        else if (pick < 67)   // pine: two cones on a bare trunk
        {
            g[mHillTrunk].Lathe(p, Cyl(0.22f * s, 1.4f * s), 5);
            g[mHillLeaf2].Lathe(p + V(0, 1.0f * s, 0), Cone(2.5f * s, 5.2f * s), 7);
            g[mHillCypress].Lathe(p + V(0, 3.6f * s, 0), Cone(2.0f * s, 4.4f * s), 7);
        }
        else if (pick < 77)   // umbrella: a flat wide crown
        {
            g[mHillTrunk].Lathe(p, new[] { V2(0, 0), V2(0.38f * s, 0), V2(0.2f * s, 2.2f * s), V2(0, 2.6f * s) }, 5);
            g[mHillLeaf3].Ball(p + V(0, 3.4f * s, 0), V(6.6f * s, 2.4f * s, 6.6f * s), 6);
        }
        else if (pick < 86)   // blossom: a pale pink round tree
        {
            g[mHillTrunk].Lathe(p, new[] { V2(0, 0), V2(0.3f * s, 0), V2(0.14f * s, 1.6f * s), V2(0, 1.6f * s) }, 5);
            int c0 = g[mHillBlossom].VertexCount;
            g[mHillBlossom].Ball(p + V(0, 3.0f * s, 0), V(4.2f * s, 3.6f * s, 4.2f * s), 6);
            g[mHillBlossom].Lumps(c0, 0.35f * s, 1.3f / s, HR(0f, 6f));
        }
        else if (pick < 92)   // a bush
        {
            g[mHillLeaf2].Ball(p + V(0, 0.9f * s, 0), V(2.8f * s, 1.9f * s, 2.8f * s), 6);
        }
        else   // orchard: a small round tree on a short trunk, in the green or the warm green
        {
            g[mHillTrunk].Lathe(p, new[] { V2(0, 0), V2(0.2f * s, 0), V2(0.1f * s, 1.1f * s), V2(0, 1.1f * s) }, 5);
            g[pick % 2 == 0 ? mHillWarm : mHillLeaf1].Ball(p + V(0, 2.3f * s, 0), V(3.2f * s, 2.8f * s, 3.2f * s), 6);
        }
    }

    /// <summary>
    /// 12.3 (HILL12): a hill house for the villages: walls set 2.5 m into the slope under a gable (ridge along the front, or the gable facing the town, or an
    /// L with a cross gable on one end), a door with a porch roof, two or three lit windows a storey, a chimney, a clipped hedge in front. Own RNG.
    /// </summary>
    static void HillHouse2(Group g, float x, float z, float yaw, float w, float d, int floors, Material wall, Material roof, int style)
    {
        var rot = Quaternion.Euler(0, yaw, 0);
        float y0 = float.MaxValue;
        foreach (var c in new[] { V(-w / 2f, 0, 0), V(w / 2f, 0, 0), V(-w / 2f, 0, d), V(w / 2f, 0, d) }) { var q = rot * c; y0 = Mathf.Min(y0, HillY(x + q.x, z + q.z)); }
        var bm = TR(V(x, y0, z), yaw);
        float eave = 2.7f + floors * 2.5f, pitch = HR(30f, 40f), over = 0.4f;
        Bx(g[wall], bm, V(0, eave / 2f - 1.25f, d / 2f), V(w, eave + 2.5f, d), 0f, 0);
        float ridge = style == 1 ? GableZ(g, bm, -w / 2f, w / 2f, 0f, d, eave, pitch, over, roof, wall) : GableX(g, bm, -w / 2f, w / 2f, 0f, d, eave, pitch, over, roof, wall);
        if (style == 2)
        {
            float w2 = w * 0.45f, d2 = d * 0.7f, ox = (HRI(0, 2) == 0 ? -1f : 1f) * (w / 2f - w2 / 2f);
            Bx(g[wall], bm, V(ox, eave / 2f - 1.25f, -2.2f + (d2 + 2.2f) / 2f), V(w2, eave + 2.5f, d2 + 2.2f), 0f, 0);
            GableZ(g, bm, ox - w2 / 2f, ox + w2 / 2f, -2.2f, d2, eave - 0.3f, pitch, over, roof, wall);
            for (int f = 0; f <= floors; f++) Window(g, At(bm, V(0, 0, -2.2f)), ox, 1.5f + f * 2.5f, 0.9f, 1.2f, mTrimWhite, f % 2 == 0 ? mGlassWinB : mGlassWin);
        }
        int n = w > 6.6f ? 3 : 2;
        float doorX = w * (HRI(0, 2) == 0 ? -0.3f : 0.3f);
        for (int f = 0; f <= floors; f++)
            for (int i = 0; i < n; i++)
            {
                float wx = ((i + 0.5f) / n - 0.5f) * (w - 1.4f);
                if (f == 0 && Mathf.Abs(wx - doorX) < 1.3f) continue;
                Window(g, bm, wx, 1.5f + f * 2.5f, 0.85f, 1.15f, mTrimWhite, HRI(0, 3) == 0 ? mGlassWinB : mGlassWin);
            }
        Material door = HRI(0, 3) == 0 ? mWoodGreen : HRI(0, 2) == 0 ? mWoodRed : mWoodNavy;
        Bx(g[door], bm, V(doorX, 1.05f, -0.04f), V(0.95f, 2.1f, 0.1f), 0f, 0);
        Bx(g[roof], bm, V(doorX, 2.45f, -0.5f), V(1.8f, 0.12f, 1.1f), 0f, 0);
        if (HRI(0, 3) != 0) Chimney(g, bm, style == 1 ? 0.3f : (HRI(0, 2) == 0 ? -1f : 1f) * w * 0.28f, d * 0.5f, ridge - 0.7f, 1.9f, mBrickOld);
        Bx(g[mHedgeHill], bm, V(0, 0.2f, -1.7f), V(w + 1.2f, 1.4f, 0.7f), 0f, 0);
    }

    /// <summary>
    /// 12.3 (HILL12, TEST12 P2s "big blank walls"): detail on the sides and the back of a building that its neighbour hides: when the follow camera fades the building
    /// in front of her, the next one's flank (or the back of the east block, or the back of a south house) stands in half the frame. Windows in simple frames on every
    /// storey (the far-window form), a string course and a plinth, and a back door with a canopy. No random draws and no night light spots.
    /// </summary>
    static bool s_DressFlanks;   // 12.3 polish (POLC): the west block's flanks as a facade (see DressFlanks)

    static void SideDecor(Group g, Matrix4x4 bm, float w, float d, float gf, int floors, float fh, bool shop, bool flanks, bool rear)
    {
        int keepWin = s_Windows.Count; bool keepFar = s_Far; s_Far = true;
        try
        {
            if (flanks && s_DressFlanks) { DressFlanks(g, bm, w, d, gf, floors, fh, shop); flanks = false; }
            int storeys = floors + 1;
            float WY(int f) { return shop ? (f == 0 ? 1.85f : gf + (f - 1) * fh + fh * 0.52f) : 1.5f + f * fh; }
            float WH(int f) { return shop ? (f == 0 ? 1.25f : fh * 0.48f) : 1.15f; }
            if (flanks)
            {
                float z0 = shop ? 3.7f : 1.8f, z1 = d - 1.5f;
                int n = Mathf.Max(1, Mathf.FloorToInt((z1 - z0) / 2.5f) + 1);
                foreach (float sgn in new[] { -1f, 1f })
                {
                    var fm = bm * Matrix4x4.TRS(V(sgn * w / 2f, 0, 0), Quaternion.Euler(0, -90f * sgn, 0), Vector3.one);
                    for (int f = 0; f < storeys; f++)
                        for (int i = 0; i < n; i++)
                        {
                            float zz = n == 1 ? (z0 + z1) / 2f : z0 + i * (z1 - z0) / (n - 1);
                            Window(g, fm, sgn * zz, WY(f), 0.9f, WH(f), mTrimWhite, (f + i) % 3 == 1 ? mGlassWinB : mGlassWin);
                        }
                    Bx(g[mTrimWhite], bm, V(sgn * (w / 2f + 0.03f), 0.18f, d / 2f), V(0.12f, 0.36f, d), 0f, 0);
                    if (shop) Bx(g[mTrimWhite], bm, V(sgn * (w / 2f + 0.05f), gf + 0.08f, d / 2f), V(0.16f, 0.16f, d), 0f, 0);
                }
            }
            if (rear)
            {
                var fm = bm * Matrix4x4.TRS(V(0, 0, d), Quaternion.Euler(0, 180f, 0), Vector3.one);
                int n = Mathf.Max(2, Mathf.FloorToInt((w - 0.8f) / 2.4f));
                float doorX = w * 0.3f;
                for (int f = 0; f < storeys; f++)
                    for (int i = 0; i < n; i++)
                    {
                        float xx = ((i + 0.5f) / n - 0.5f) * (w - 1.4f);
                        if (f == 0 && Mathf.Abs(xx - doorX) < 1.3f) continue;
                        Window(g, fm, -xx, WY(f), 0.9f, WH(f), mTrimWhite, (f + i) % 3 == 1 ? mGlassWinB : mGlassWin);
                    }
                Bx(g[mWoodNavy], fm, V(-doorX, 1.05f, -0.04f), V(1.0f, 2.1f, 0.1f), 0f, 0);
                Bx(g[mTrimWhite], fm, V(-doorX, 2.4f, -0.45f), V(1.7f, 0.1f, 0.9f), 0f, 0);
                Bx(g[mBrass], fm, V(-doorX + 1.05f, 2.0f, -0.12f), V(0.16f, 0.22f, 0.16f), 0f, 0);
                Bx(g[mStone], fm, V(-doorX, 0.06f, -0.4f), V(1.4f, 0.12f, 0.8f), 0f, 0);
                Bx(g[mTrimWhite], bm, V(0, 0.18f, d + 0.03f), V(w, 0.36f, 0.12f), 0f, 0);
            }
        }
        finally { s_Far = keepFar; s_Windows.RemoveRange(keepWin, s_Windows.Count - keepWin); }
    }

    /// <summary>
    /// 12.3 polish (POLC, TEST12 P2 "the west-lane flank wall"): when the follow camera fades a west-block building, the next one's flank stands in half the
    /// frame. It now reads as a facade: windows in the town's near form (frame, mullion, sill, head moulding) with shutters on the upper storeys, a string
    /// course at every floor, a cornice band under the eaves, corner pilasters and a plinth in cream and a downpipe at the back corner. No random draws (the
    /// layout and look generators are untouched), no night spots, nothing deeper than 0.35 m (the lane's walk mask is unchanged).
    /// </summary>
    static void DressFlanks(Group g, Matrix4x4 bm, float w, float d, float gf, int floors, float fh, bool shop)
    {
        int storeys = floors + 1;
        float top = gf + floors * fh;
        float WY(int f) { return shop ? (f == 0 ? 1.85f : gf + (f - 1) * fh + fh * 0.52f) : 1.5f + f * fh; }
        float WH(int f) { return shop ? (f == 0 ? 1.2f : fh * 0.46f) : 1.15f; }
        float z0 = shop ? 3.9f : 1.8f, z1 = d - 1.4f;
        int n = Mathf.Max(1, Mathf.FloorToInt((z1 - z0) / 2.4f) + 1);
        foreach (float sgn in new[] { -1f, 1f })
        {
            var fm = bm * Matrix4x4.TRS(V(sgn * w / 2f, 0, 0), Quaternion.Euler(0, -90f * sgn, 0), Vector3.one);
            bool keepFar = s_Far; s_Far = false;
            for (int f = 0; f < storeys; f++)
                for (int i = 0; i < n; i++)
                {
                    float zz = n == 1 ? (z0 + z1) / 2f : z0 + i * (z1 - z0) / (n - 1);
                    Window(g, fm, sgn * zz, WY(f), 0.85f, WH(f), mTrimWhite, (f + i) % 3 == 1 ? mGlassWinB : mGlassWin, f > 0 ? mWoodGreen : null);
                }
            s_Far = keepFar;
            Bx(g[mTrimCream], bm, V(sgn * (w / 2f + 0.04f), 0.2f, d / 2f), V(0.14f, 0.4f, d), 0f, 0);                    // plinth
            for (int f = 0; f < floors; f++)                                                                               // string courses
                Bx(g[mTrimWhite], bm, V(sgn * (w / 2f + 0.05f), gf + f * fh + (f == 0 ? 0.08f : 0f), d / 2f), V(0.16f, 0.16f, d), 0f, 0);
            Bx(g[mTrimWhite], bm, V(sgn * (w / 2f + 0.06f), top - 0.16f, d / 2f), V(0.2f, 0.32f, d + 0.1f), 0f, 0);      // cornice band under the eaves
            foreach (float zc in new[] { 0.2f, d - 0.2f })
                Bx(g[mTrimCream], bm, V(sgn * (w / 2f + 0.06f), top / 2f, zc), V(0.16f, top, 0.4f), 0f, 0);              // corner pilasters
            Rod(g[mIron], V3(bm, sgn * (w / 2f + 0.16f), 0.05f, d - 0.6f), V3(bm, sgn * (w / 2f + 0.16f), top - 0.1f, d - 0.6f), 0.07f);   // downpipe
        }
    }

    /// <summary>12.3 (HILL12): a dormer on the slope that faces +z of the frame (the back of a south house, which the camera looks over): body, window, small gable.</summary>
    static void Dormer(Group g, Matrix4x4 bm, float x, float d, float top, float pitchDeg, Material roof, Material wall)
    {
        float zr = 1.1f, yb = top + zr * Mathf.Tan(pitchDeg * Mathf.Deg2Rad) - 0.15f;
        var dm = bm * Matrix4x4.TRS(V(x, 0, d - zr), Quaternion.Euler(0, 180f, 0), Vector3.one);   // local -z faces the back
        bool keepFar = s_Far; s_Far = true; int keepWin = s_Windows.Count;
        Bx(g[wall], dm, V(0, yb + 0.78f, 0.6f), V(1.5f, 1.56f, 1.2f), 0f, 0);
        Window(g, dm, 0, yb + 0.8f, 0.7f, 0.8f, mTrimWhite, mGlassWin);
        GableZ(g, dm, -0.75f, 0.75f, 0f, 1.2f, yb + 1.56f, 32f, 0.12f, roof, wall);
        s_Far = keepFar; s_Windows.RemoveRange(keepWin, s_Windows.Count - keepWin);
    }

    static int s_HedgeSeg;
    /// <summary>
    /// 12.3 (HILL12, TEST12 P2 "hedges hide her to the shoulders on the south walk"): the foreground hedge as objects of at most 6 m, each with one renderer named
    /// Fade12_Hedge_nn, so the follow camera fades the one between the lens and her. The random draws are exactly Hedge's (the layout after it does not move).
    /// </summary>
    static void HedgeFade(Transform t, Vector3 a, Vector3 b, float h, float th)
    {
        Vector3 d = b - a; float len = d.magnitude; if (len < 0.1f) return;
        int n = Mathf.RoundToInt(len / 0.9f), segs = Mathf.Max(1, Mathf.CeilToInt(len / 6f));
        var gs = new Group[segs]; var names = new string[segs];
        for (int k = 0; k < segs; k++)
        {
            names[k] = "Fade12_Hedge_" + (++s_HedgeSeg).ToString("00");
            gs[k] = new Group(names[k], t, false);
            Vector3 a0 = Vector3.Lerp(a, b, k / (float)segs), b0 = Vector3.Lerp(a, b, (k + 1) / (float)segs);
            float ext0 = k > 0 ? 0.15f : 0f, ext1 = k < segs - 1 ? 0.15f : 0f;
            float l0 = (b0 - a0).magnitude + ext0 + ext1;
            Vector3 c0 = (a0 + b0) / 2f + (d / len) * (ext1 - ext0) / 2f;
            gs[k][mHedge].Box(Matrix4x4.TRS(c0 + V(0, h / 2f, 0), Quaternion.LookRotation(d / len), Vector3.one), V(th, h, l0), Mathf.Min(th, h) * 0.35f, 0, 3);
        }
        for (int i = 0; i < n; i++)
        {
            Vector3 p = Vector3.Lerp(a, b, (i + 0.5f) / n) + V(Rnd(-0.1f, 0.1f), h - 0.05f, Rnd(-0.1f, 0.1f));
            var gg = gs[Mathf.Min(segs - 1, (int)((i + 0.5f) / n * segs))];
            gg[i % 3 == 0 ? mLeaf2 : mHedge].Ball(p, V(th * 1.05f, 0.6f, th * 1.05f) * Rnd(0.9f, 1.15f), 8);
        }
        for (float u = 0.5f; u < len; u += 1f) Mark(Vector3.Lerp(a, b, u / len), th);
        for (int k = 0; k < segs; k++) gs[k].FlushAs(names[k]);
    }

    static void MakeBackdrop()
    {
        var t = Node("Backdrop", s_Root);
        // back rows: rooftops just behind the north row
        s_Far = true;
        var b = new Group("BackRows", t, true, 0.3f) { shadows = false };   // 12.2 (TOWN12c): far and wide: no shadow casting (see MakeLighting)
        Material[] muted = { mBrickTan, mPlasterTan, mBrickOld, mPlasterPale };   // the back row stays low and quiet behind the named fronts
        Material[] walls = { mBrickRed, mPlasterBlue, mBrickTan, mPlasterPeach, mBrickMix, mPlasterLilac, mPlasterMint };
        Material[] roofs = { mShingleGreyL, mShingleRed, mShingleBrownL, mShingleGreenL };   // 12.3 (HILL12): lighter than r8's
        for (float x = -70f; x < 70f;)
        {
            float w = Rnd(8f, 11f);
            if (Mathf.Abs(x + w / 2f + 14f) > 7f)   // the clock tower's square stays open
                Filler(b, V(x + w / 2f, Kerb, 35f + Rnd(0, 3f)), 0f, w, RndI(0, 2), muted[RndI(0, muted.Length)], roofs[RndI(0, roofs.Length)], false, 8f);
            x += w + Rnd(0.5f, 3f);
        }
        b.Flush();
        s_Far = false;
        // the clock tower
        var c = new Group("ClockTower", t, true, 0.4f);
        var tm = TR(V(-14f, Kerb, 44f));
        Bx(c[mBrickOld], tm, V(0, 11f, 0), V(5f, 22f, 5f), 0.1f, 3);
        for (int i = 0; i < 4; i++) Bx(c[mStone], tm, V(0, 4f + i * 5f, 0), V(5.3f, 0.3f, 5.3f), 0.06f);
        Bx(c[mStone], tm, V(0, 0.8f, 0), V(5.6f, 1.6f, 5.6f), 0.06f);
        Bx(c[mStone], tm, V(0, 22.3f, 0), V(5.8f, 0.6f, 5.8f), 0.08f);
        for (int s = 0; s < 4; s++)
        {
            var fm = Matrix4x4.TRS(tm.MultiplyPoint3x4(V(0, 19.2f, 0)), Quaternion.Euler(0, s * 90f, 0), Vector3.one);
            c[mStone].Lathe(At(fm, V(0, 0, -2.52f), V(-90, 0, 0)), Cyl(1.55f, 0.12f), 28);
            c[mClock].Lathe(At(fm, V(0, 0, -2.6f), V(-90, 0, 0)), Cyl(1.35f, 0.06f), 28);
            BxR(c[cBlack], fm, V(0.0f, 0.45f, -2.68f), V(0, 0, 0), V(0.12f, 0.9f, 0.04f), 0.02f);
            BxR(c[cBlack], fm, V(0.38f, 0.1f, -2.68f), V(0, 0, 65f), V(0.1f, 0.85f, 0.04f), 0.02f);
            for (int k = 0; k < 12; k++) { float a = k * 30f * Mathf.Deg2Rad; Bx(c[cBlack], fm, V(Mathf.Sin(a) * 1.15f, Mathf.Cos(a) * 1.15f, -2.67f), V(0.1f, 0.1f, 0.03f), 0f); }
            Window(c, At(fm, V(0, -19.2f, -2.5f)), 0, 13.5f, 0.9f, 1.8f, mStone, mGlassWinB, null, false, true);
        }
        // belfry: corner posts and an open lantern, then a tall pyramid roof and a finial
        foreach (var (x, z) in new[] { (-2.2f, -2.2f), (2.2f, -2.2f), (-2.2f, 2.2f), (2.2f, 2.2f) }) Bx(c[mStone], tm, V(x, 24f, z), V(0.7f, 3.2f, 0.7f), 0.06f);
        Bx(c[mStone], tm, V(0, 25.8f, 0), V(5.6f, 0.5f, 5.6f), 0.06f);
        c[mBrass].Lathe(tm.MultiplyPoint3x4(V(0, 22.6f, 0)), new[] { V2(0, 0), V2(0.9f, 0), V2(0.9f, 0), V2(0.75f, 0.9f), V2(0.3f, 1.4f), V2(0.3f, 1.4f), V2(0, 1.4f) }, 14);
        c[mShingleGreen].Lathe(At(tm, V(0, 26f, 0), V(0, 45f, 0)), Cone(4.4f, 7.5f), 4);
        c[mBrass].Lathe(tm.MultiplyPoint3x4(V(0, 33.3f, 0)), new[] { V2(0, 0), V2(0.12f, 0), V2(0.12f, 0), V2(0.12f, 0.8f), V2(0.22f, 1.0f), V2(0, 1.3f) }, 8);
        c.Flush();
        // the hill: a smooth height field behind the town, grass, low in the bake
        var h = new Group("Hill", t, true, 0.08f) { shadows = false };   // 12.2 (TOWN12c): the sheet runs under the town; as a caster it shadowed the whole town
        // 12.2: the sheet now runs x -340..340 and z -60..260 (round 3 stopped at x 200: the aerial views showed its end), 6 m cells; the part under
        // the town stays below the ground
        int nx = 114, nz = 54;
        var grid = new Vector3[nx, nz];
        for (int i = 0; i < nx; i++)
            for (int j = 0; j < nz; j++)
            {
                float x = Mathf.Lerp(-340f, 340f, i / (nx - 1f)), z = Mathf.Lerp(260f, -60f, j / (nz - 1f));
                float y = HillY(x, z);
                if (y < 0.05f) y = -0.6f;
                grid[i, j] = V(x, y, z);
            }
        h[mGrassHill].Sheet(grid, 0.02f, 0, 1f / 2.5f, 1f / 2.5f);
        // 12.2 (TOWN12d): the terrace hedge lines, the hedgerows between fields, the footpaths and the garden plots drew dark stripes across the backdrop:
        // they are gone (the footpath and plot draws still go into a group that is never saved, so the layout generator draws as before)
        var nope = new Group("BurnHill", t, false);
        // 12.2 (TOWN12c): fields between the terraces in three other greens (some left in the base green), with hedgerows down the slope between them
        Material[] fields = { mFieldA, mFieldB, mFieldC, null, mFieldA, mFieldB };
        int nf = 0;
        for (int k = 0; k < 9; k++)
            for (float x = -120f; x < 118f;)
            {
                float fw = LR(16f, 32f), x1 = Mathf.Min(118f, x + fw);
                Material fm = fields[LRI(0, fields.Length)];
                int kk = k;
                float Za(float xx) { return 52f + kk * 8f + 3f * Mathf.Sin(xx * 0.05f + kk); }
                float Zb(float xx) { return 52f + (kk + 1) * 8f + 3f * Mathf.Sin(xx * 0.05f + kk + 1); }
                if (fm != null)
                {
                    var fg = new Vector3[6, 4];
                    for (int i = 0; i < 6; i++)
                        for (int j = 0; j < 4; j++)
                        {
                            float xx = Mathf.Lerp(x, x1, i / 5f), zz = Mathf.Lerp(Zb(xx), Za(xx), j / 3f);   // 12.2 (TOWN12d): edge to edge, no grass lines between
                            fg[i, j] = V(xx, HillY(xx, zz) + 0.07f, zz);
                        }
                    h[fm].Sheet(fg, 0.02f, 0, 1f / 2.5f, 1f / 2.5f);
                    nf++;
                }
                LRI(0, 3);   // (round 5's hedgerow draw, kept so the look generator draws as before)
                x = x1;
            }
        Debug.Log("WT_TOWN12_HILL fields=" + nf);
        // footpaths up the slope (pale path pieces following the ground) and garden plots with planted rows
        for (int k = 0; k < 7; k++)
        {
            float x0 = Rnd(-100f, 100f), drift = Rnd(-0.25f, 0.25f);
            var path = new List<Vector3>();
            for (float z = 46f; z < 150f; z += 3f)
            {
                float x = x0 + (z - 46f) * drift + 3f * Mathf.Sin(z * 0.08f + k);
                path.Add(V(x, HillY(x, z) + 0.06f, z));
            }
            GroundStrip(nope[mPath], path, 1.6f);
        }
        for (int i = 0; i < 40; i++)
        {
            float x = Rnd(-110f, 110f), z = Rnd(55f, 140f);
            float tilt = -Mathf.Atan2(HillY(x, z + 1f) - HillY(x, z - 1f), 2f) * Mathf.Rad2Deg;
            var plot = Matrix4x4.TRS(V(x, HillY(x, z) + 0.06f, z), Quaternion.Euler(tilt, Rnd(-15f, 15f), 0), Vector3.one);
            nope[mBedSoil].Box(plot, V(Rnd(5f, 9f), 0.12f, Rnd(3f, 6f)), 0f, 0, 0);
        }
        h.Flush();
        // houses on the hill: small, bright, gabled, facing the town
        s_Far = true;
        var hh = new Group("HillHouses", t, true, 0.12f) { shadows = false };
        var burn = new Group("Burn", t, false);   // 12.2 (TOWN12c): round 4's scattered houses and clumps are drawn into this group and never saved, so
                                                  // the layout generator draws as before and everything placed after the hill stays where it was
        for (int hc = 0; hc < 22; hc++)   // (round 4) house clusters up the hill, each a few houses round a lane
        {
            float cx = Rnd(-115f, 115f), cz = Rnd(54f, 140f);
            if (Mathf.Abs(cx + 14f) < 12f && cz < 66f) continue;
            int n = RndI(3, 6);
            for (int i = 0; i < n; i++)
            {
                float x = cx + Rnd(-11f, 11f), z = cz + Rnd(-6f, 6f);
                Filler(burn, V(x, HillY(x, z), z), Rnd(-20f, 20f) + (x > 0 ? -8f : 8f), Rnd(5f, 8f), RndI(0, 2), walls[RndI(0, walls.Length)], roofs[RndI(0, roofs.Length)], false, Rnd(5f, 7f));
            }
        }
        var tr = new Group("HillTrees", t, false) { shadows = false };
        var hhOld = new Group("BurnHillHouses", t, false);   // 12.3 (HILL12): round 7's hamlets and loose trees are drawn here and never saved (their draws stay, so the layout is unchanged)
        var trOld = new Group("BurnHillTrees", t, false);
        s_HillLeaves = true;   // 12.2 (TOWN12d): the hill's and the far flanks' trees in the hill palette
        for (int i = 0; i < 95; i++)   // (round 4) clumps of trees all over the hill: drawn into the burn group
        {
            float cx = Rnd(-130f, 130f), cz = Rnd(50f, 170f);
            for (int k = 0; k < 4; k++)
            {
                float x = cx + Rnd(-7f, 7f), z = cz + Rnd(-5f, 5f);
                Tree(burn, V(x, HillY(x, z), z), Rnd(0.6f, 1.1f), RndI(0, 4) == 0, 6);
            }
        }
        // 12.2 (TOWN12c, advisor 01:30): the hill as a quiet backdrop: seven hamlets of six to nine houses round the clock tower's flanks, each with
        // trees round it, wooded belts between them, and fewer loose clumps (built from the look generator, so the layout draws above are unchanged)
        var keep = s_Rng; s_Rng = s_Look;
        try
        {
            var hamlets = new[] { V(-100f, 0, 66f), V(-66f, 0, 98f), V(-34f, 0, 128f), V(12f, 0, 112f), V(46f, 0, 84f), V(84f, 0, 104f), V(108f, 0, 66f) };
            foreach (var hc in hamlets)
            {
                // 12.2 (TOWN12e): four to six simple houses (walls under a pitched roof, set into the slope) instead of six to nine boxes
                int n = RndI(4, 7);
                for (int i = 0; i < n; i++)
                {
                    float a = i * 2.4f + Rnd(-0.3f, 0.3f), rr = 5f + 2.2f * Mathf.Sqrt(i) + Rnd(-1f, 1f);
                    float x = hc.x + Mathf.Cos(a) * rr * 1.5f, z = hc.z + Mathf.Sin(a) * rr * 0.8f;
                    HillHouse(hhOld, x, z, Rnd(-15f, 15f) + (x > 0 ? -8f : 8f), Rnd(5f, 7.5f), Rnd(5f, 6.5f), RndI(0, 2), mHillWalls[RndI(0, mHillWalls.Length)], mHillRoofs[RndI(0, mHillRoofs.Length)]);
                }
                // 12.2 (TOWN12d): a screen of trees on the town side of every hamlet, so the houses read as a soft cluster among trees
                // 12.2 (TOWN12e): ten, a little bigger, so the houses are mostly hidden (roofs and an upper floor show)
                for (int k = 0; k < 10; k++)
                {
                    float x = hc.x + Rnd(-15f, 15f), z = hc.z - Rnd(6f, 11f);
                    Tree(trOld, V(x, HillY(x, z), z), Rnd(1.0f, 1.35f), false, 6);
                }
                for (int k = 0; k < 9; k++)   // trees round the hamlet
                {
                    float a = k * 0.7f + Rnd(0f, 0.5f), rr = Rnd(16f, 22f);
                    float x = hc.x + Mathf.Cos(a) * rr * 1.3f, z = hc.z + Mathf.Sin(a) * rr * 0.75f;
                    Tree(trOld, V(x, HillY(x, z), z), Rnd(0.8f, 1.15f), RndI(0, 4) == 0, 6);
                }
            }
            for (int i = 0; i < hamlets.Length - 1; i++)   // wooded belts between neighbouring hamlets
                for (int k = 1; k < 6; k++)
                {
                    Vector3 q = Vector3.Lerp(hamlets[i], hamlets[i + 1], k / 6f) + V(Rnd(-4f, 4f), 0, Rnd(-3f, 3f));
                    Tree(trOld, V(q.x, HillY(q.x, q.z), q.z), Rnd(0.9f, 1.2f), RndI(0, 3) == 0, 6);
                }
            for (int i = 0; i < 30; i++)   // a few loose clumps higher up
            {
                float cx = Rnd(-130f, 130f), cz = Rnd(120f, 175f);
                for (int k = 0; k < 3; k++) { float x = cx + Rnd(-6f, 6f), z = cz + Rnd(-4f, 4f); Tree(trOld, V(x, HillY(x, z), z), Rnd(0.7f, 1.1f), RndI(0, 4) == 0, 6); }
            }
        }
        finally { s_Rng = keep; }
        HillVillages(hh, tr);   // 12.3 (HILL12): grouped houses with roofs and windows, varied trees (own generator)
        hh.Flush();
        // 12.2: tree clumps on the flanks (east and west of the hill, where round 3 ended) and a tree line beyond the south row
        for (int i = 0; i < 44; i++)
        {
            float cx = (i % 2 == 0 ? 1f : -1f) * Rnd(135f, 300f), cz = Rnd(-40f, 230f);
            for (int k = 0; k < 3; k++)
            {
                float x = cx + Rnd(-8f, 8f), z = cz + Rnd(-6f, 6f);
                Tree(trOld, V(x, Mathf.Max(0f, HillY(x, z)), z), Rnd(0.8f, 1.3f), RndI(0, 3) == 0, 6);
                HillTreeAt(tr, x, z, HR(0.8f, 1.3f));
            }
        }
        for (float x = -110f; x < 130f; x += Rnd(6f, 10f)) { float zt = Rnd(-62f, -54f), st = Rnd(0.9f, 1.3f); Tree(trOld, V(x, 0f, zt), st, RndI(0, 5) == 0, 6); HillTreeAt(tr, x, zt, st); }
        s_Far = false;
        s_HillLeaves = false;
        // trees between the back rows and the hill foot
        for (float x = -66f; x < 66f; x += Rnd(5f, 9f)) Tree(tr, V(x, Kerb, 47f + Rnd(-2f, 4f)), Rnd(0.8f, 1.2f), false, 8);
        tr.Flush();
    }

    // ---------- the outskirts: a west block facing the park, a south row of houses, houses to the east, so no view ends on bare ground ----------

    static void MakeOutskirts()
    {
        var t = Node("Outskirts", s_Root);
        var g = new Group("Outskirts", t, true, 0.25f);
        var p = new Group("OutskirtsProps", t, false);
        // 12.2 (TOWN12c): the south row in four 45 m pieces (each a shadow caster of its own size), the far houses and the long walk not casting
        var gs = new[] { new Group("OutskirtsSouthA", t, true, 0.25f), new Group("OutskirtsSouthB", t, true, 0.25f), new Group("OutskirtsSouthC", t, true, 0.25f), new Group("OutskirtsSouthD", t, true, 0.25f) };
        var ps = new[] { new Group("OutskirtsSouthPropsA", t, false), new Group("OutskirtsSouthPropsB", t, false), new Group("OutskirtsSouthPropsC", t, false), new Group("OutskirtsSouthPropsD", t, false) };
        var gf = new Group("OutskirtsFar", t, true, 0.25f) { shadows = false };
        var pf = new Group("OutskirtsFarProps", t, false) { shadows = false };
        Material[] walls = { mPlasterBlue, mBrickTan, mPlasterLilac, mBrickMix, mPlasterPeach, mPlasterMint, mBrickRed, mPlasterYellow };
        Material[] roofs = { mShingleGreyL, mShingleRed, mShingleBrownL, mShingleGreenL };   // 12.3 (HILL12): lighter than r8's
        Material[] awns = { aRedWhite, aTealWhite, aBlueWhite, aPeachWhite };   // 12.2: striped (SheetArc maps the stripes along the cloth whichever way it faces)
        // west block: shops facing east across a little square onto the park railing
        // 12.2 (FIX12): each building (with its awning) is an object of its own with one renderer (Fade12_West_<nn>): she walks the lane right under the
        // awnings, so the follow camera fades the ones over her and between the lens and her (the draws are unchanged, so the layout is the same)
        float z = -27f; int k = 0;
        while (z < 7.5f)
        {
            float w = Rnd(7.5f, 9f);
            var bm = TR(V(-56f, Kerb, z + w / 2f), -90f);
            string wn = "Fade12_West_" + (k + 1).ToString("00");
            // 12.3 polish (POLC): lit by the light probes, not a lightmap: the buildings stand 5 cm apart, so each flank is a party wall the bake leaves black,
            // and when the follow camera fades the building in front that black wall filled the lane (also: a lightmapped fade twin compiles its shader the
            // first time it is drawn, V12C's festival hitch). The shop glass is opaque (it fades with the building) and the flanks get a dressed facade.
            var wg = new Group(wn, t, false);
            s_ShopGlass = mGlassWinB; s_DressFlanks = true;
            Filler(wg, V(-56f, Kerb, z + w / 2f), -90f, w, RndI(1, 3), walls[k % walls.Length], roofs[k % roofs.Length], true, 9f, true, false);   // 12.3 (HILL12): side windows
            s_ShopGlass = null; s_DressFlanks = false;
            Awning(wg, bm, -w / 2f + 0.5f, w / 2f - 0.5f, 3.65f, 1.4f, 0.75f, awns[k % awns.Length]);
            wg.FlushAs(wn);
            z += w + 0.05f; k++;
        }
        g[mSidewalk].Box(V(-57.5f, Kerb / 2f, -9.5f), V(3f, Kerb, 37f), 0f, 0, 0);
        for (float zz = -24f; zz < 7f; zz += 6f)
        {
            if (((int)((zz + 24f) / 6f)) % 2 == 0) Tree(p, V(-51.5f, 0, zz), 0.8f, false, 12, SoloTree("West")); else Lamp(p, V(-51.5f, 0, zz));
            Bench(p, V(-53.2f, 0, zz + 3f), -90f);
        }
        // south row: houses with front gardens facing the town, beyond the foreground walk
        s_Far = true;
        for (float x = -90f; x < 90f;)
        {
            float w = Rnd(6.5f, 9f);
            int k3 = Mathf.Clamp((int)((x + 90f) / 45f), 0, 3);
            // 12.2 (TOWN12e): the houses the follow camera looks over (she walks x -58..50) are objects of their own, one renderer each
            // (Fade12_House_South_<nn>), so the camera can fade the one between the lens and her on the foreground walk; the rest stay in the groups
            bool solo = x + w / 2f > -76f && x + w / 2f < 68f;
            string hn = solo ? "Fade12_House_South_" + (++s_SoloHouses).ToString("00") : null;
            var hg = solo ? new Group(hn, t, true, 0.25f) : gs[k3];
            Filler(hg, V(x + w / 2f, 0f, -42f), 180f, w, RndI(0, 2), walls[RndI(0, walls.Length)], roofs[RndI(0, roofs.Length)], false, 7f, solo, solo);   // 12.3 (HILL12): the faded-over houses get a back and sides
            if (solo) hg.FlushAs(hn);
            Tree(ps[k3], V(x + w + 1.2f, 0f, -38f), Rnd(0.7f, 1.0f), false, 8, SoloTree("South"));
            x += w + Rnd(2.5f, 4.5f);
        }
        gf[mSidewalk].Box(V(0, 0.02f, -36f), V(180f, 0.04f, 3f), 0f, 0, 0);
        // houses and trees east of the plaza block and west of the west block
        for (int i = 0; i < 26; i++)
        {
            bool east = i % 2 == 0;
            float x = east ? Rnd(64f, 110f) : Rnd(-115f, -70f), zz = Rnd(-40f, 30f);
            Filler(gf, V(x, 0f, zz), Rnd(0f, 360f), Rnd(6f, 9f), RndI(0, 3), walls[RndI(0, walls.Length)], roofs[RndI(0, roofs.Length)], false, Rnd(6f, 8f));
            Tree(pf, V(x + Rnd(-7f, 7f), 0f, zz + Rnd(5f, 7f)), Rnd(0.7f, 1.1f), false, 6);
        }
        s_Far = false;
        g.Flush(); p.Flush(); gf.Flush(); pf.Flush();
        foreach (var q in gs) q.Flush();
        foreach (var q in ps) q.Flush();
    }

    // ---------- trees, hedges, small props (all into the caller's group) ----------

    /// <summary>
    /// A large round leafy tree. 12.2 (TOWN12e): town and middle trees are built in ONE material (<see cref="mTree"/>, the atlas: bark, a deep core,
    /// light / mid / dark foliage in a warm or a cool green), and with <paramref name="solo"/> each becomes its own object of that name with one renderer
    /// (the follow camera fades it when it stands between the lens and her). The crown is fuller and even: a deep core, big overlapping masses
    /// (the layout draws of round 6's clusters, closer in and twice the size) and a few bumps on top; no leaf cards. Far trees (hill, flanks) are as
    /// before, with shorter trunks; on the hill two cones in three become leafy (look generator only, so the layout draws are unchanged).
    /// </summary>
    static void Tree(Group g, Vector3 p, float s, bool conifer, int seg = 12, string solo = null)
    {
        Material lf1 = s_HillLeaves ? mHillLeaf1 : Town12Builder.mLeaf1, lf2 = s_HillLeaves ? mHillLeaf2 : Town12Builder.mLeaf2, lf3 = s_HillLeaves ? mHillLeaf3 : Town12Builder.mLeaf3, trunk = s_HillLeaves ? mHillTrunk : Town12Builder.mTrunk;
        var mLeaf1 = lf1; var mLeaf2 = lf2; var mLeaf3 = lf3; var mTrunk = trunk;
        if (conifer && s_HillLeaves && LRI(0, 3) != 0)
        {
            // 12.2 (TOWN12e): fewer cones on the hill: a leafy far tree from the look generator (a cone drew nothing from the layout generator)
            var keep = s_Rng; s_Rng = s_Look;
            try { Tree(g, p, s, false, Mathf.Min(seg, 6)); }
            finally { s_Rng = keep; }
            return;
        }
        if (conifer)
        {
            g[mTrunk].Lathe(p, Cyl(0.2f * s, 1.4f * s), 8);
            int c0 = g[mLeaf2].VertexCount;
            g[mLeaf2].Lathe(p + V(0, 1.0f * s, 0), Cone(2.0f * s, 6.5f * s), 10);
            g[mLeaf2].Lumps(c0, 0.35f * s, 1.3f / s, LR(0f, 6f));
            return;
        }
        float th = 4.3f * s;
        Material[] leaves = { mLeaf1, mLeaf2, mLeaf3 };
        Vector3 cc = p + V(0, th + 1.9f * s, 0);
        float R = 2.6f * s;
        if (seg <= 6)
        {
            // 12.2: a far tree (hill, flanks, south edge): a six-sided tapered trunk and four overlapping masses
            // 12.2 (TOWN12e): the trunk half as tall and the crown lower, so far trees read as bushy masses, not lollipops
            float fth = th * 0.5f; Vector3 fcc = cc - V(0, th - fth, 0);
            g[mTrunk].Lathe(p, new[] { V2(0, 0), V2(0.42f * s, 0), V2(0.42f * s, 0), V2(0.18f * s, fth), V2(0, fth) }, 6);
            int[] sf = { g[mLeaf1].VertexCount, g[mLeaf2].VertexCount, g[mLeaf3].VertexCount };
            for (int i = 0; i < 4; i++)
            {
                float a = i * 137.5f + Rnd(0, 40f), rr = (i == 0 ? 0f : Rnd(1.1f, 1.8f)) * s;
                Vector3 c = fcc + Quaternion.Euler(0, a, 0) * V(rr, 0, 0) + V(0, (i == 0 ? 0.4f : Rnd(-0.5f, 0.8f)) * s, 0);
                float r = (i == 0 ? 3.4f : Rnd(2.2f, 2.8f)) * s;
                g[leaves[(i + RndI(0, 3)) % 3]].Ball(c, V(r, r * 0.9f, r), 6);
            }
            float fseed = LR(0f, 6f);
            g[mLeaf1].Lumps(sf[0], 0.45f * s, 1.1f / s, fseed); g[mLeaf2].Lumps(sf[1], 0.45f * s, 1.1f / s, fseed); g[mLeaf3].Lumps(sf[2], 0.45f * s, 1.1f / s, fseed);
            g[mLeaf1].BendNormals(sf[0], fcc, 0.5f); g[mLeaf2].BendNormals(sf[1], fcc, 0.5f); g[mLeaf3].BendNormals(sf[2], fcc, 0.5f);
            Mark(p, 1.5f * s);
            return;
        }
        // town and middle trees: one atlas material, optionally an object of their own
        Group tg = solo != null ? new Group(solo, g.parent, false) { shadows = g.shadows, meshOut = g.meshOut } : g;
        RMB rm = tg[mTree];
        int cool = LRI(0, 2);   // a warm or a cool green for this tree
        if (seg >= 12)
        {
            int t0 = rm.VertexCount;
            rm.Lathe(p, new[] { V2(0, 0), V2(0.5f * s, 0), V2(0.5f * s, 0), V2(0.34f * s, 0.6f * s), V2(0.26f * s, th * 0.6f), V2(0.18f * s, th), V2(0, th) }, 9);
            rm.FitUV(t0, TreeTile(TBark));
            for (int i = 0; i < 3; i++)   // branches up into the crown
            {
                int b0 = rm.VertexCount;
                Rod(rm, p + V(0, th * 0.65f, 0), cc + Quaternion.Euler(0, i * 120f + Rnd(0, 40f), 0) * V(R * 0.55f, Rnd(-0.4f, 0.4f) * s, 0), 0.17f * s);
                rm.FitUV(b0, TreeTile(TBark));
            }
            int shape = LRI(0, 3);   // 0 round, 1 tall oval, 2 broad and spreading
            float sxz = shape == 1 ? 0.82f : shape == 2 ? 1.2f : 1f, sy = shape == 1 ? 1.3f : shape == 2 ? 0.8f : 1f;
            Vector3 Shape(Vector3 q) { Vector3 d = q - cc; return cc + new Vector3(d.x * sxz, d.y * sy, d.z * sxz); }
            int f0 = rm.VertexCount;
            TBall(rm, cc, V(R * 1.45f * sxz, R * 1.25f * sy, R * 1.45f * sxz), 10, TCore);   // the deep core: no light through
            for (int i = 0; i < 18; i++)
            {
                // round 6's 18 clusters (the same layout draws), 0.22 R closer in and about twice the size, so they overlap into one full crown
                float y = 1f - 2f * (i + 0.5f) / 18, rad = Mathf.Sqrt(1f - y * y), a = i * 137.5f * Mathf.Deg2Rad;
                Vector3 dir = new Vector3(Mathf.Cos(a) * rad, y * 0.8f, Mathf.Sin(a) * rad);
                float r = Rnd(1.0f, 1.45f) * s, reach = Rnd(0.75f, 0.95f);
                if ((cc + dir * R * reach).y < p.y + th * 0.9f) Rnd(0, 0.4f);   // (round 6's draw, kept)
                int pick = y > 0.3f ? 2 : y < -0.3f ? 1 : RndI(0, 3);
                Vector3 c = cc + dir * R * (reach - 0.22f);
                if (c.y < p.y + th * 0.95f) c.y = p.y + th * 0.95f;
                int tile = pick == 2 ? TLight : y < -0.3f ? TDark : TMid;
                TBall(rm, Shape(c), V(r * 1.95f, r * 1.75f, r * 1.95f), 10, tile + cool);
            }
            for (int i = 0; i < 10; i++)   // bumps on the upper half, for a soft cauliflower outline
            {
                float y = 0.95f - 1.25f * (i + 0.5f) / 10f, rad = Mathf.Sqrt(Mathf.Max(0f, 1f - y * y)), a = (i * 137.5f + 70f) * Mathf.Deg2Rad;
                Vector3 dir = new Vector3(Mathf.Cos(a) * rad, y * 0.85f, Mathf.Sin(a) * rad);
                float r = LR(0.55f, 0.8f) * s;
                TBall(rm, Shape(cc + dir * R * LR(0.8f, 0.92f)), V(r * 2f, r * 1.8f, r * 2f), 8, (y > 0.3f ? TLight : TMid) + cool);
            }
            rm.Lumps(f0, 0.22f * s, 1.5f / s, LR(0f, 6f));
            rm.BendNormals(f0, cc, 0.55f);
        }
        else
        {
            int t0 = rm.VertexCount;
            rm.Lathe(p, new[] { V2(0, 0), V2(0.5f * s, 0), V2(0.5f * s, 0), V2(0.34f * s, 0.6f * s), V2(0.26f * s, th * 0.6f), V2(0.18f * s, th), V2(0, th) }, 7);
            rm.FitUV(t0, TreeTile(TBark));
            int f0 = rm.VertexCount;
            TBall(rm, cc - V(0, 0.7f * s, 0), V(5.0f * s, 3.0f * s, 5.0f * s), 8, TCore);   // a darker underside
            for (int i = 0; i < 6; i++)
            {
                float a = i * 137.5f + Rnd(0, 40f), rr = (i == 0 ? 0f : Rnd(1.0f, 1.8f)) * s, dy = i == 0 ? 0.3f : Rnd(-0.5f, 1.0f);
                Vector3 c = cc + Quaternion.Euler(0, a, 0) * V(rr, 0, 0) + V(0, dy * s, 0);
                float r = (i == 0 ? 3.2f : Rnd(2.0f, 2.6f)) * s;
                int pick = (i + RndI(0, 3)) % 3;
                TBall(rm, c, V(r, r * 0.9f, r), seg, (i == 0 ? TMid : dy > 0.4f || pick == 2 ? TLight : TMid) + cool);
            }
            for (int i = 0; i < 5; i++)
            {
                float a = (i * 72f + LR(0f, 30f)) * Mathf.Deg2Rad, r = LR(1.4f, 1.9f) * s;
                TBall(rm, cc + V(Mathf.Cos(a) * 1.3f * s, LR(0.9f, 1.5f) * s, Mathf.Sin(a) * 1.3f * s), V(r, r * 0.9f, r), seg, TLight + cool);
            }
            rm.Lumps(f0, 0.3f * s, 1.3f / s, LR(0f, 6f));
            rm.BendNormals(f0, cc, 0.5f);
        }
        if (solo != null) tg.FlushAs(solo);
        Mark(p, 1.5f * s);
    }

    static int s_SoloTrees, s_SoloHouses;
    /// <summary>12.2 (TOWN12e): the name of the next tree that is an object of its own: Fade12_Tree_&lt;area&gt;_&lt;nn&gt;.</summary>
    static string SoloTree(string area) { return "Fade12_Tree_" + area + "_" + (++s_SoloTrees).ToString("00"); }

    /// <summary>12.2 (TOWN12e): a ball whose UVs take one tile of the tree atlas.</summary>
    static void TBall(RMB r, Vector3 c, Vector3 scale, int seg, int tile)
    {
        int s0 = r.VertexCount;
        r.Ball(c, scale, seg);
        r.FitUV(s0, TreeTile(tile));
    }

    /// <summary>
    /// 12.2 (TOWN12d): <paramref name="n"/> leaf cards round a crown (centre <paramref name="cc"/>, radius <paramref name="R"/>, its shape's stretch across
    /// and up), on a Fibonacci shell just outside the leaf masses, each facing out with a random spin; lit tops take the light green, undersides the
    /// dark one. Cards below <paramref name="minY"/> (inside the trunk's reach) are skipped. Uses only the look generator.
    /// </summary>
    static void LeafCards(Group g, Vector3 cc, float R, float sxz, float sy, float minY, float s, int n)
    {
        for (int i = 0; i < n; i++)
        {
            float y = 1f - 2f * (i + 0.5f) / n, rad = Mathf.Sqrt(1f - y * y), a = (i * 137.5f + 23f) * Mathf.Deg2Rad;
            Vector3 dir = new Vector3(Mathf.Cos(a) * rad, y, Mathf.Sin(a) * rad);
            float reach = R * LR(0.92f, 1.12f);
            Vector3 c = cc + new Vector3(dir.x * reach * sxz, dir.y * reach * 0.85f * sy, dir.z * reach * sxz);
            if (c.y < minY) continue;
            Vector3 nf = (dir + new Vector3(LR(-0.3f, 0.3f), LR(-0.2f, 0.3f), LR(-0.3f, 0.3f))).normalized;
            Vector3 up = Quaternion.AngleAxis(LR(0f, 360f), nf) * (Mathf.Abs(nf.y) > 0.9f ? Vector3.forward : Vector3.up);
            float w = LR(1.3f, 1.9f) * s;
            Material m = y > 0.3f ? mCard3 : y < -0.25f ? mCard2 : (LRI(0, 3) == 0 ? mCard3 : mCard1);
            g[m].Card(c, nf, up, w, w, dir);
        }
    }

    static void TreePit(Group g, Vector3 p)
    {
        foreach (var (c, sz) in new[] { (V(0, 0, 0.7f), V(1.6f, 0.12f, 0.2f)), (V(0, 0, -0.7f), V(1.6f, 0.12f, 0.2f)), (V(0.7f, 0, 0), V(0.2f, 0.12f, 1.2f)), (V(-0.7f, 0, 0), V(0.2f, 0.12f, 1.2f)) })
            g[mCurb].Box(Matrix4x4.Translate(p + c + V(0, 0.06f, 0)), sz, 0.03f, 0, 1);
        g[mBedSoil].Box(Matrix4x4.Translate(p + V(0, 0.03f, 0)), V(1.2f, 0.06f, 1.2f), 0.02f, 0, 1);
        for (int i = 0; i < 6; i++) Cluster(g, mFlowers[RndI(0, mFlowers.Length)], p + V(Rnd(-0.45f, 0.45f), 0.14f, Rnd(-0.45f, 0.45f)), Vector3.one * 0.18f, 6);
    }

    static void Hedge(Group g, Vector3 a, Vector3 b, float h, float th)
    {
        Vector3 d = b - a; float len = d.magnitude; if (len < 0.1f) return;
        g[mHedge].Box(Matrix4x4.TRS((a + b) / 2f + V(0, h / 2f, 0), Quaternion.LookRotation(d / len), Vector3.one), V(th, h, len), Mathf.Min(th, h) * 0.35f, 0, 3);
        int n = Mathf.RoundToInt(len / 0.9f);
        for (int i = 0; i < n; i++)
        {
            Vector3 p = Vector3.Lerp(a, b, (i + 0.5f) / n) + V(Rnd(-0.1f, 0.1f), h - 0.05f, Rnd(-0.1f, 0.1f));
            g[i % 3 == 0 ? mLeaf2 : mHedge].Ball(p, V(th * 1.05f, 0.6f, th * 1.05f) * Rnd(0.9f, 1.15f), 8);
        }
        for (float u = 0.5f; u < len; u += 1f) Mark(Vector3.Lerp(a, b, u / len), th);
    }

    // 12 (HUB12D, advisor 12-04 follow-up 1): lamp posts, benches, bins and bollards in the places she walks are objects of their own with one renderer
    // (Fade12_Lamp_nn, _Bench_, _Bin_, _Bollard_) while s_PlanterFade is set, so the follow camera fades the one between the lens and her. They draw no random
    // numbers, so nothing after them moves. Bench, bin and bollard are about 1.03 m tall (the camera only fades what reaches 1 m, FollowCamera.IsCandidate).
    static readonly Dictionary<string, int> s_PropSeg = new Dictionary<string, int>();
    static string PropName(string kind)
    {
        if (s_PlanterFade == null) return null;
        int n; s_PropSeg.TryGetValue(kind, out n); s_PropSeg[kind] = ++n;
        return "Fade12_" + kind + "_" + n.ToString("00");
    }

    static void Lamp(Group g, Vector3 p)
    {
        string solo = PropName("Lamp"); var own = solo != null ? new Group(solo, s_PlanterFade, false) : null; if (own != null) g = own;
        var m = TR(p);
        g[mIron].Lathe(m, new[] { V2(0, 0), V2(0.24f, 0), V2(0.24f, 0), V2(0.22f, 0.35f), V2(0.12f, 0.5f), V2(0.1f, 0.9f), V2(0.07f, 1.0f), V2(0.07f, 3.3f), V2(0.12f, 3.4f), V2(0.12f, 3.4f), V2(0, 3.4f) }, 10);
        Bx(g[mIron], m, V(0, 3.45f, 0), V(0.34f, 0.1f, 0.34f), 0.04f);
        foreach (var (x, z) in new[] { (-0.16f, -0.16f), (0.16f, -0.16f), (-0.16f, 0.16f), (0.16f, 0.16f) }) Bx(g[mIron], m, V(x, 3.75f, z), V(0.04f, 0.5f, 0.04f), 0.015f, 1);
        g[mLantern].Box(At(m, V(0, 3.75f, 0)), V(0.28f, 0.46f, 0.28f), 0.05f, 0, 2);
        g[mIron].Lathe(At(m, V(0, 3.98f, 0), V(0, 45, 0)), Cone(0.32f, 0.3f), 4);
        g[mIron].Ball(m.MultiplyPoint3x4(V(0, 4.32f, 0)), Vector3.one * 0.12f, 8);
        s_Lamps.Add(p + V(0, 3.72f, 0));
        Mark(p, 0.8f);
        if (own != null) own.FlushAs(solo);
    }

    static void Bench(Group g, Vector3 p, float yaw)
    {
        string solo = PropName("Bench"); var own = solo != null ? new Group(solo, s_PlanterFade, false) : null; if (own != null) g = own;
        var m = TR(p, yaw);
        s_Benches.Add((p, yaw));   // 12.2 (TOWN12d): for the people who sit (MakePeople); the seat faces the bench's +z
        for (int i = 0; i < 3; i++) Bx(g[mWood], m, V(0, 0.46f, 0.18f - i * 0.15f), V(1.7f, 0.05f, 0.12f), 0.02f);
        for (int i = 0; i < 2; i++) Bx(g[mWood], m, V(0, 0.66f + i * 0.17f, -0.2f), V(1.7f, 0.12f, 0.045f), 0.02f);
        foreach (float x in new[] { -0.7f, 0.7f })
        {
            Bx(g[mIron], m, V(x, 0.22f, 0.12f), V(0.06f, 0.44f, 0.06f), 0.03f);
            Bx(g[mIron], m, V(x, 0.22f, -0.18f), V(0.06f, 0.44f, 0.06f), 0.03f);
            Bx(g[mIron], m, V(x, 0.43f, -0.02f), V(0.06f, 0.05f, 0.5f), 0.025f);
            Bx(g[mIron], m, V(x, 0.75f, -0.22f), V(0.05f, 0.56f, 0.05f), 0.025f);   // HUB12D: the back posts reach 1.03 m (the fade threshold)
            Bx(g[mIron], m, V(x, 0.6f, 0.02f), V(0.05f, 0.05f, 0.4f), 0.025f);
        }
        Mark(p, 1.1f);
        if (own != null) own.FlushAs(solo);
    }

    static void Bike(Group g, Vector3 p, float yaw, Material frame)
    {
        var m = TR(p, yaw);
        foreach (float z in new[] { -0.52f, 0.52f })
        {
            g[cTyre].Lathe(At(m, V(0, 0.34f, z), V(0, 0, 90)), Torus(0.3f, 0.035f, 8), 18);
            g[mSteel].Lathe(At(m, V(0, 0.34f, z), V(0, 0, 90)), Cyl(0.05f, 0.08f, -0.04f), 8);
        }
        var f = g[frame];
        Rod(f, V3(m, 0, 0.34f, -0.52f), V3(m, 0, 0.4f, -0.05f), 0.045f);
        Rod(f, V3(m, 0, 0.4f, -0.05f), V3(m, 0, 0.78f, -0.15f), 0.045f);
        Rod(f, V3(m, 0, 0.78f, -0.15f), V3(m, 0, 0.78f, 0.38f), 0.045f);
        Rod(f, V3(m, 0, 0.4f, -0.05f), V3(m, 0, 0.78f, 0.38f), 0.045f);
        Rod(f, V3(m, 0, 0.34f, 0.52f), V3(m, 0, 0.92f, 0.42f), 0.04f);
        Rod(f, V3(m, 0, 0.34f, -0.52f), V3(m, 0, 0.78f, -0.15f), 0.035f);
        Rod(g[cBlack], V3(m, -0.25f, 0.95f, 0.42f), V3(m, 0.25f, 0.95f, 0.42f), 0.04f);
        Bx(g[cBlack], m, V(0, 0.86f, -0.17f), V(0.14f, 0.05f, 0.26f), 0.02f);
        if (frame == cPink || frame == cMint) Bx(g[mWoodWhite], m, V(0, 0.92f, 0.62f), V(0.36f, 0.22f, 0.3f), 0.03f);   // a basket
        Mark(p, 0.8f);
    }

    static void BikeRack(Group g, Vector3 p, float yaw, int bikes)
    {
        var m = TR(p, yaw);
        for (int i = 0; i < 4; i++)
        {
            float x = -1.2f + i * 0.8f;
            Rod(g[mSteel], V3(m, x, 0, -0.3f), V3(m, x, 0.7f, -0.3f), 0.05f);
            Rod(g[mSteel], V3(m, x, 0.7f, -0.3f), V3(m, x, 0.7f, 0.3f), 0.05f);
            Rod(g[mSteel], V3(m, x, 0.7f, 0.3f), V3(m, x, 0, 0.3f), 0.05f);
        }
        Material[] cols = { cRed, cBlue, cMint, cPink, cYellow };
        for (int i = 0; i < bikes; i++) Bike(g, m.MultiplyPoint3x4(V(-0.8f + i * 0.8f, 0, 0)), yaw, cols[RndI(0, cols.Length)]);
        Mark(p, 1.6f);
    }

    static void Mailbox(Group g, Vector3 p, float yaw, Material body = null)
    {
        var m = TR(p, yaw);
        body = body ?? cBlue;
        g[cBlack].Lathe(m, Cyl(0.05f, 1.0f), 8);
        Bx(g[body], m, V(0, 1.18f, 0), V(0.42f, 0.36f, 0.62f), 0.16f, 3);
        Bx(g[cRed], m, V(0.24f, 1.32f, 0.12f), V(0.03f, 0.24f, 0.08f), 0.01f, 1);
        Mark(p, 0.6f);
    }

    static void Planter(Group g, Vector3 p, float w, float d)
    {
        // 12.3 polish (POLC, TEST12 P2 "planters cut her legs"): in the town's plaza, street, walk and fill the planter is an object of its own with one
        // renderer, Fade12_Planter_nn, so the follow camera fades the one between the lens and her (as the south hedges). Its shrub is a little taller (top
        // 1.06 m: the camera only fades what reaches above 1 m, FollowCamera.IsCandidate). The draws are exactly as before (the layout after it does not move).
        string solo = s_PlanterFade != null ? "Fade12_Planter_" + (++s_PlanterSeg).ToString("00") : null;
        var own = solo != null ? new Group(solo, s_PlanterFade, false) : null;
        var q = own ?? g;
        Bx(q[mWoodWhite], Matrix4x4.identity, p + V(0, 0.3f, 0), V(w, 0.6f, d), 0.06f);
        Bx(q[mBedSoil], Matrix4x4.identity, p + V(0, 0.62f, 0), V(w - 0.12f, 0.1f, d - 0.12f), 0.04f);
        for (int i = 0; i < Mathf.RoundToInt(w * d * 10f); i++)
            Cluster(q, mFlowers[RndI(0, mFlowers.Length)], p + V(Rnd(-w / 2 + 0.12f, w / 2 - 0.12f), 0.75f + Rnd(0, 0.15f), Rnd(-d / 2 + 0.12f, d / 2 - 0.12f)), Vector3.one * Rnd(0.15f, 0.24f), 6);
        if (own != null) q[mLeaf2].Ball(p + V(0, 0.84f, 0), V(w * 0.7f, 0.44f, d * 0.7f), 8);
        else q[mLeaf2].Ball(p + V(0, 0.78f, 0), V(w * 0.7f, 0.35f, d * 0.7f), 8);
        Mark(p, Mathf.Max(w, d) * 0.6f);
        if (own != null) own.FlushAs(solo);
    }

    static Transform s_PlanterFade;   // 12.3 polish (POLC): where Planter puts its own Fade12_Planter_nn objects (null: into the caller's group)
    static int s_PlanterSeg;

    static void Pot(Group g, Vector3 p, float s)
    {
        g[cOrange].Lathe(p, new[] { V2(0, 0), V2(0.2f * s, 0), V2(0.2f * s, 0), V2(0.28f * s, 0.45f * s), V2(0.3f * s, 0.5f * s), V2(0.3f * s, 0.5f * s), V2(0, 0.5f * s) }, 12);
        g[mLeaf1].Ball(p + V(0, 0.75f * s, 0), Vector3.one * 0.6f * s, 10);
        for (int i = 0; i < 4; i++) Cluster(g, mFlowers[RndI(0, mFlowers.Length)], p + V(Rnd(-0.2f, 0.2f) * s, Rnd(0.8f, 1.0f) * s, Rnd(-0.2f, 0.2f) * s), Vector3.one * 0.16f, 6);
        Mark(p, 0.5f);
    }

    static void Bin(Group g, Vector3 p)
    {
        string solo = PropName("Bin"); var own = solo != null ? new Group(solo, s_PlanterFade, false) : null; if (own != null) g = own;
        g[cGreen].Lathe(p, new[] { V2(0, 0), V2(0.26f, 0), V2(0.26f, 0), V2(0.3f, 0.92f), V2(0.32f, 0.97f), V2(0.32f, 0.97f), V2(0, 0.97f) }, 12);
        g[mIron].Lathe(p + V(0, 0.97f, 0), Cyl(0.33f, 0.06f), 12);   // HUB12D: 1.03 m, so it can fade
        Mark(p, 0.5f);
        if (own != null) own.FlushAs(solo);
    }

    static void Bollard(Group g, Vector3 p)
    {
        string solo = PropName("Bollard"); var own = solo != null ? new Group(solo, s_PlanterFade, false) : null; if (own != null) g = own;
        g[mIron].Lathe(p, new[] { V2(0, 0), V2(0.14f, 0), V2(0.14f, 0), V2(0.11f, 0.78f), V2(0.14f, 0.85f), V2(0.08f, 1.0f), V2(0, 1.03f) }, 10);   // HUB12D: 1.03 m, so it can fade
        if (WorldTour.World.Pol35Build.BollardBands)   // POL35: two white bands (the planters' white, which already has a fading twin)
            foreach (var (lo, hi, rad) in new[] { (WorldTour.World.Pol35Build.BandLow, WorldTour.World.Pol35Build.BandHigh, 0.128f), (WorldTour.World.Pol35Build.CapLow, WorldTour.World.Pol35Build.CapHigh, 0.149f) })
                g[mWoodWhite].Lathe(p, new[] { V2(0.09f, lo), V2(rad, lo), V2(rad, lo), V2(rad, hi), V2(rad, hi), V2(0.09f, hi) }, 10);
        Mark(p, 0.4f);
        if (own != null) own.FlushAs(solo);
    }

    static void CafeTable(Group g, Vector3 p, bool parasol)
    {
        g[mIron].Lathe(p, new[] { V2(0, 0), V2(0.3f, 0), V2(0.3f, 0), V2(0.05f, 0.08f), V2(0.04f, 0.7f), V2(0.04f, 0.7f), V2(0, 0.7f) }, 10);
        g[aCloth].Lathe(p, new[] { V2(0.5f, 0.45f), V2(0.5f, 0.45f), V2(0.47f, 0.72f), V2(0.45f, 0.75f), V2(0.45f, 0.75f), V2(0, 0.76f) }, 16);
        g[cWhite].Lathe(p + V(0.12f, 0.76f, 0), Cyl(0.05f, 0.1f), 8);
        g[cRed].Ball(p + V(-0.1f, 0.83f, 0.05f), Vector3.one * 0.08f, 6);
        for (int i = 0; i < 3; i++)
        {
            float a = i * 120f + 30f;
            // 12.2 (TOWN12d): the chair turned round: its back is now away from the table (rounds 2 to 5 had the backs toward it), and it is noted for MakePeople
            var cm = TR(p + Quaternion.Euler(0, a, 0) * V(0, 0, 0.8f), a);
            s_Chairs.Add((p + Quaternion.Euler(0, a, 0) * V(0, 0, 0.8f), a + 180f));
            Bx(g[mWoodDark], cm, V(0, 0.45f, 0), V(0.42f, 0.05f, 0.42f), 0.02f);
            Bx(g[mWoodDark], cm, V(0, 0.75f, 0.2f), V(0.42f, 0.55f, 0.04f), 0.02f);
            foreach (var (x, z) in new[] { (-0.18f, -0.18f), (0.18f, -0.18f), (-0.18f, 0.18f), (0.18f, 0.18f) }) Bx(g[mIron], cm, V(x, 0.22f, z), V(0.035f, 0.45f, 0.035f), 0.015f, 1);
        }
        if (parasol)
        {
            g[mWoodWhite].Lathe(p, Cyl(0.03f, 2.3f), 6);
            g[aRedWhite].Lathe(p + V(0, 1.9f, 0), new[] { V2(0, 0.45f), V2(1.3f, 0), V2(1.3f, 0), V2(0, 0.42f) }, 8);
        }
        Mark(p, 1.3f);
    }

    static void StringLights(Group g, Vector3 a, Vector3 b, float sag, float step = 0.6f)
    {
        float len = (b - a).magnitude; int n = Mathf.Max(2, Mathf.RoundToInt(len / step));
        Vector3 prev = a;
        for (int i = 1; i <= n; i++)
        {
            float u = i / (float)n;
            Vector3 p = Vector3.Lerp(a, b, u) - V(0, sag * 4f * u * (1f - u), 0);
            Rod(g[cBlack], prev, p, 0.015f, 1);
            if (i < n) { g[mBulb].Ball(p - V(0, 0.08f, 0), V(0.1f, 0.13f, 0.1f), 6); s_Bulbs.Add(p); }
            prev = p;
        }
    }

    static void Post(Group g, Vector3 p, float h)
    {
        string solo = PropName("Post"); var own = solo != null ? new Group(solo, s_PlanterFade, false) : null; if (own != null) g = own;   // 12 (HUB12D): the string-light posts fade
        g[mIron].Lathe(p, new[] { V2(0, 0), V2(0.1f, 0), V2(0.1f, 0), V2(0.06f, 0.2f), V2(0.05f, h), V2(0.08f, h), V2(0.08f, h), V2(0, h + 0.1f) }, 8);
        Mark(p, 0.4f);
        if (own != null) own.FlushAs(solo);
    }

    /// <summary>An iron railing from a to b on a low stone plinth: bars with spear tips, two rails, stone posts every ~6 m.</summary>
    static void Railing(Group g, Vector3 a, Vector3 b, bool plinth = true)
    {
        Vector3 d = b - a; float len = d.magnitude; if (len < 0.2f) return;
        Vector3 dir = d / len;
        float y0 = plinth ? 0.35f : 0f;
        if (plinth) g[mStone].Box(Matrix4x4.TRS((a + b) / 2f + V(0, 0.17f, 0), Quaternion.LookRotation(dir), Vector3.one), V(0.36f, 0.35f, len), 0.05f, 0, 2);
        int n = Mathf.RoundToInt(len / 0.16f);
        for (int i = 0; i <= n; i++)
        {
            Vector3 p = a + dir * (len * i / n);
            g[mIron].Box(Matrix4x4.Translate(p + V(0, y0 + 0.6f, 0)), V(0.03f, 1.2f, 0.03f), 0f, 0, 0);
            g[mIron].Box(Matrix4x4.TRS(p + V(0, y0 + 1.24f, 0), Quaternion.Euler(0, 45f, 0) * Quaternion.Euler(45f, 0, 0), Vector3.one), V(0.06f, 0.06f, 0.06f), 0f, 0, 0);
        }
        foreach (float y in new[] { y0 + 0.12f, y0 + 1.05f }) g[mIron].Box(Matrix4x4.TRS((a + b) / 2f + V(0, y, 0), Quaternion.LookRotation(dir), Vector3.one), V(0.04f, 0.05f, len), 0.015f, 0, 1);
        int posts = Mathf.Max(1, Mathf.RoundToInt(len / 6f));
        for (int i = 0; i <= posts; i++) StonePost(g, a + dir * (len * i / posts), 1.9f, false);
        for (float u = 0.5f; u < len; u += 1f) Mark(a + dir * u, 0.6f);
    }

    static void StonePost(Group g, Vector3 p, float h, bool big)
    {
        float s = big ? 0.75f : 0.45f;
        g[mStone].Box(Matrix4x4.Translate(p + V(0, h / 2f, 0)), V(s, h, s), 0.04f, 0, 2);
        g[mStone].Box(Matrix4x4.Translate(p + V(0, h + 0.07f, 0)), V(s + 0.14f, 0.14f, s + 0.14f), 0.03f, 0, 2);
        g[mStone].Ball(p + V(0, h + 0.14f + s * 0.35f, 0), Vector3.one * s * 0.7f, 10);
    }

    // ---------- the park (south-west): railings, gates, pond, bridge, gazebo, fountain, playground, dog run, beds, trees, paths ----------

    static void MakePark()
    {
        var t = Node("Park", s_Root);
        var gr = new Group("ParkGround", t, true, 0.7f) { shadows = false };
        gr[mGrass].Box(V((ParkX0 + ParkX1) / 2f, -0.02f, (ParkZ0 + ParkZ1) / 2f), V(ParkX1 - ParkX0, 0.08f, ParkZ1 - ParkZ0), 0f, 0, 0);
        // 12.2 (TOWN12c): mown stripes: lighter bands across the lawn, just above it and under every path, bed and the pond
        for (float sz = ParkZ0 + 1.5f; sz < ParkZ1 - 1f; sz += 4f)
            gr[mGrassStripe].Box(V((ParkX0 + ParkX1) / 2f, 0.025f, sz), V(ParkX1 - ParkX0 - 0.6f, 0.01f, 2f), 0f, 0, 0);
        // paths: from the north gate down to the fountain, round the fountain, to the gazebo, the bridge, the east gate, the playground
        Vector3 north = V(-24f, 0, ParkZ1), east = V(ParkX1, 0, -15f), fountain = V(-22f, 0, -6f), gazebo = V(-39f, 0, 1f);
        void PathCurve(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float w)
        {
            var pts = new List<Vector3>(); for (int i = 0; i <= 24; i++) pts.Add(Bez(a, b, c, d, i / 24f));
            gr[mPath].Strip(pts, w, 0.045f);
            gr[mCurb].Strip(Offset(pts, w / 2f + 0.06f), 0.12f, 0.07f, 0.05f);
            gr[mCurb].Strip(Offset(pts, -w / 2f - 0.06f), 0.12f, 0.07f, 0.05f);
        }
        PathCurve(north, V(-24f, 0, 3f), V(-21f, 0, 0f), fountain + V(0, 0, 3.2f), 2.6f);
        PathCurve(east, V(-10f, 0, -15f), V(-14f, 0, -9f), fountain + V(3.2f, 0, -0.6f), 2.6f);
        PathCurve(fountain + V(-3.2f, 0, 0.4f), V(-28f, 0, -3f), V(-33f, 0, -1f), gazebo + V(3.4f, 0, -0.8f), 2.2f);
        PathCurve(fountain + V(-2.4f, 0, -2.6f), V(-25f, 0, -8f), V(-26.2f, 0, -9f), V(-26.2f, 0, -9.8f), 2.0f);
        PathCurve(V(-26.2f, 0, -16.6f), V(-26.2f, 0, -20f), V(-22f, 0, -23.2f), V(-19f, 0, -23f), 1.8f);
        PathCurve(V(-19.3f, 0, -23f), V(-18.4f, 0, -23.1f), V(-17.6f, 0, -23.1f), V(-17.6f, 0, -21.4f), 1.6f);   // 12.2 (TOWN12e): on to the dog run's gate
        PathCurve(gazebo + V(0, 0, -3.6f), V(-41f, 0, -8f), V(-40f, 0, -20.5f), V(-28f, 0, -20.4f), 1.6f);
        PathCurve(fountain + V(2.6f, 0, 2f), V(-18f, 0, -2f), V(-16f, 0, -1.6f), V(-15f, 0, -1.2f), 2.0f);
        var ring = new List<Vector3>(); for (int i = 0; i < 48; i++) ring.Add(fountain + Quaternion.Euler(0, i * 7.5f, 0) * V(4.0f, 0, 0));
        gr[mPath].Strip(ring, 2.4f, 0.046f, 0f, 0, true);
        // playground sand with a timber edge, the dog run's dirt
        gr[mSand].Box(V(-15.5f, 0.03f, 2.2f), V(12f, 0.06f, 8.6f), 0.02f, 0, 1);
        gr[mDirt].Box(V(-13f, 0.03f, -16.5f), V(11f, 0.06f, 11f), 0.02f, 0, 1);
        gr.Flush();

        var g = new Group("Park", t, false);
        // railings with stone posts all round, two open gates with big posts
        Railing(g, V(ParkX0, 0, ParkZ1), V(-26.2f, 0, ParkZ1));
        Railing(g, V(-21.8f, 0, ParkZ1), V(ParkX1, 0, ParkZ1));
        Railing(g, V(ParkX1, 0, ParkZ1), V(ParkX1, 0, -12.8f));
        Railing(g, V(ParkX1, 0, -17.2f), V(ParkX1, 0, ParkZ0));
        Railing(g, V(ParkX1, 0, ParkZ0), V(ParkX0, 0, ParkZ0));
        Railing(g, V(ParkX0, 0, ParkZ0), V(ParkX0, 0, ParkZ1));
        foreach (var gp in new[] { V(-26.2f, 0, ParkZ1), V(-21.8f, 0, ParkZ1), V(ParkX1, 0, -12.8f), V(ParkX1, 0, -17.2f) }) StonePost(g, gp, 2.4f, true);
        Gate(g, V(-26.0f, 0, ParkZ1), 1.9f, -70f);
        Gate(g, V(-22.0f, 0, ParkZ1), 1.9f, 250f);
        Gate(g, V(ParkX1, 0, -13.0f), 1.9f, 200f);
        Gate(g, V(ParkX1, 0, -17.0f), 1.9f, -20f);
        // an arch sign over the north gate
        var am = TR(V(-24f, 0, ParkZ1));
        Rod(g[mIron], V3(am, -2.2f, 2.6f, 0), V3(am, -1.2f, 3.3f, 0), 0.06f);
        Rod(g[mIron], V3(am, -1.2f, 3.3f, 0), V3(am, 1.2f, 3.3f, 0), 0.06f);
        Rod(g[mIron], V3(am, 1.2f, 3.3f, 0), V3(am, 2.2f, 2.6f, 0), 0.06f);
        Bx(g[cGreen], am, V(0, 3.05f, 0), V(2.6f, 0.46f, 0.06f), 0.02f);
        SignText(t, "pond park", V(-24f, 3.05f, ParkZ1 + 0.05f), 180f, new Vector2(2.3f, 0.34f), Color.white);

        Pond(g, t);
        { var gz = new Group("Fade12_Gazebo", t, false); Gazebo(gz, gazebo); gz.FlushAs("Fade12_Gazebo"); }   // 12.2 (TOWN12e): one renderer the follow camera can fade
        Fountain(g, fountain);
        Playground(g);
        DogRun(g);
        // flower beds: rings round the fountain, beds along the railing, by the gates, by the gazebo
        for (int i = 0; i < 8; i++)
        {
            if (i % 2 == 1) continue;
            Vector3 p = fountain + Quaternion.Euler(0, i * 45f + 22f, 0) * V(6.4f, 0, 0);
            Bed(g, p, 2.6f, 1.4f, 1.4f);
        }
        foreach (var p in new[] { V(-28.5f, 0, 5.2f), V(-19.5f, 0, 5.4f), V(-8f, 0, -10.8f), V(-8f, 0, -19.4f), V(-34f, 0, 5.4f), V(-44f, 0, 1f), V(-42f, 0, -6f), V(-33f, 0, -6.5f), V(-46f, 0, -12f) })
            Bed(g, p, Rnd(2.2f, 3.4f), Rnd(1.2f, 1.8f), 1.5f);
        // shrubs along the railings and by the playground, more beds by the paths, a loop path round the pond
        foreach (var (a, b) in new[] { (V(ParkX0 + 1f, 0, -22.8f), V(-28f, 0, -22.8f)), (V(ParkX0 + 1f, 0, -20f), V(ParkX0 + 1f, 0, 4f)), (V(-21f, 0, -1.2f), V(-21f, 0, 4.4f)) })
            for (int i = 0; i <= 12; i++)
            {
                Vector3 q = Vector3.Lerp(a, b, i / 12f) + V(Rnd(-0.3f, 0.3f), 0, Rnd(-0.3f, 0.3f));
                float r = Rnd(0.6f, 1.0f);
                g[i % 3 == 0 ? mLeaf3 : mHedge].Ball(q + V(0, r * 0.6f, 0), V(r * 1.6f, r * 1.2f, r * 1.6f), 8);
                if (i % 2 == 0) Cluster(g, mFlowers[RndI(0, mFlowers.Length)], q + V(Rnd(-0.4f, 0.4f), r * 1.2f, Rnd(-0.4f, 0.4f)), Vector3.one * 0.3f, 6);
            }
        foreach (var q in new[] { V(-36f, 0, 4.5f), V(-43f, 0, -2.5f), V(-28.5f, 0, -4f), V(-14f, 0, -8f), V(-41f, 0, -21.5f), V(-20f, 0, -14f), V(-31f, 0, 0.5f) })
            Bed(g, q, Rnd(1.6f, 2.6f), Rnd(1.0f, 1.6f), 1.6f);
        // hedges inside the railing on the street side
        Hedge(g, V(ParkX0 + 0.8f, 0, ParkZ1 - 0.9f), V(-29f, 0, ParkZ1 - 0.9f), 0.9f, 0.8f);
        Hedge(g, V(-19f, 0, ParkZ1 - 0.9f), V(-8.2f, 0, ParkZ1 - 0.9f), 0.9f, 0.8f);
        // trees: big round leafy ones
        // 12.2 (TOWN12d): the tree at (-30, 3.5) moved 2.6 m west and the one at (-9.5, -3.5) made smaller, so the boutique and bakery signs show in the match view
        // 12.2 (POLISH12, advisor 07:20: the gazebo must show from the default neighbourhood camera): the big near tree at (-25, -21.5) s 1.1 and the tree at
        // (-32, -4.5) s 0.95 both stood on the line from that camera (-8, 14, -42) to the gazebo (-39, 1). The first moves 7.5 m west along the south railing
        // (s 1.0, still framing the pond's west end), the second to the west lawn by the pond path (-44, -9.5) s 0.9. Same draws, so the layout is unchanged.
        foreach (var (p, s) in new[] { (V(-45f, 0, -21f), 1.25f), (V(-45f, 0, -2f), 1.15f), (V(-32.6f, 0, 3.2f), 0.9f), (V(-44.5f, 0, 5f), 1.1f), (V(-32.5f, 0, -22f), 1.0f),
            (V(-44f, 0, -9.5f), 0.9f), (V(-9.5f, 0, -3.5f), 0.8f), (V(-18f, 0, -10f), 0.8f), (V(-40f, 0, -9f), 0.75f) })
            Tree(g, p, s, false, 12, SoloTree("Park"));
        s_PlanterFade = g.parent;   // 12 (HUB12D): benches and lamps fade
        // benches and lamps along the paths
        foreach (var (p, y) in new[] { (V(-26.2f, 0, -0.6f), 120f), (V(-17.5f, 0, -6f), -90f), (V(-22f, 0, -11.4f), 0f), (V(-30.5f, 0, -1.5f), 170f), (V(-11f, 0, -12.6f), 200f), (V(-36f, 0, -4.4f), 160f) })
            Bench(g, p, y);
        foreach (var p in new[] { V(-25.8f, 0, 4.5f), V(-17.6f, 0, -2.6f), V(-12f, 0, -14.6f), V(-27f, 0, -8f), V(-35f, 0, -0.2f), V(-26.8f, 0, -20.2f) }) Lamp(g, p);
        s_PlanterFade = null;
        g.Flush();
        MarkRect(ParkX0, ParkZ0, ParkX1, ParkZ1);
    }

    static void Gate(Group g, Vector3 hinge, float w, float yaw)
    {
        var m = TR(hinge, yaw);
        var iron = g[mIron];
        foreach (float y in new[] { 0.15f, 0.9f, 1.75f }) Rod(iron, V3(m, 0, y, 0), V3(m, w, y, 0), 0.05f);
        Rod(iron, V3(m, 0, 0.1f, 0), V3(m, 0, 1.9f, 0), 0.06f);
        Rod(iron, V3(m, w, 0.1f, 0), V3(m, w, 1.9f, 0), 0.06f);
        for (int i = 1; i < 10; i++) { float x = w * i / 10f; Rod(iron, V3(m, x, 0.15f, 0), V3(m, x, 1.75f + 0.25f * Mathf.Sin(Mathf.PI * x / w), 0), 0.03f, 1); }
        g[mBrass].Ball(V3(m, w * 0.5f, 0.9f, 0), Vector3.one * 0.16f, 8);
    }

    static void Pond(Group g, Transform t)
    {
        // a kidney pond: a large ellipse and a narrow arm, a sloped rim of stones, water, lily pads, reeds, ducks
        var parts = new[] { (V(-32.5f, 0, -15f), 5.6f, 4.1f), (V(-25.6f, 0, -13.2f), 3.4f, 2.1f) };
        foreach (var (c, rx, rz) in parts)
        {
            g[mWater].Lathe(Matrix4x4.TRS(c + V(0, 0.07f, 0), Quaternion.identity, V(rx, 1, rz)), new[] { V2(1f, 0), V2(0, 0) }, 40);
            g[mDirt].Lathe(Matrix4x4.TRS(c + V(0, 0.02f, 0), Quaternion.identity, V(rx + 0.6f, 1, rz + 0.6f)), new[] { V2(1f, 0.0f), V2(0, 0.02f) }, 40);
            int n = Mathf.RoundToInt((rx + rz) * 5f);
            // 12.2 (TOWN12c): a dressed stone rim (a low kerb round the water, open where the arm joins), under the rocks
            var rim = new List<Vector3>();
            for (int i = 0; i <= 64; i++)
            {
                float a = i * Mathf.PI * 2f / 64f;
                Vector3 q = c + V(Mathf.Cos(a) * (rx + 0.05f), 0, Mathf.Sin(a) * (rz + 0.05f));
                bool open = (rx > 5f && q.x > c.x + rx * 0.6f && Mathf.Abs(q.z + 13.2f) < 2.2f) || (rx < 5f && q.x < c.x - rx * 0.6f);
                if (open) { if (rim.Count > 1) g[mStone].Strip(rim, 0.4f, 0.14f, 0.16f); rim = new List<Vector3>(); continue; }
                rim.Add(q);
            }
            if (rim.Count > 1) g[mStone].Strip(rim, 0.4f, 0.14f, 0.16f);
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n + Rnd(-0.05f, 0.05f);
                Vector3 p = c + V(Mathf.Cos(a) * (rx + 0.15f), 0.05f, Mathf.Sin(a) * (rz + 0.15f));
                if (rx > 5f && p.x > c.x + rx * 0.6f && Mathf.Abs(p.z + 13.2f) < 2.2f) continue;   // where the arm joins
                if (rx < 5f && p.x < c.x - rx * 0.6f) continue;
                g[cRock].Ball(p, V(Rnd(0.5f, 0.9f), Rnd(0.3f, 0.5f), Rnd(0.5f, 0.8f)), 8);
            }
        }
        for (int i = 0; i < 9; i++)
        {
            Vector3 p = V(-32.5f, 0.085f, -15f) + V(Rnd(-3.8f, 3.8f), 0, Rnd(-2.6f, 2.6f));
            g[cGreen].Lathe(p, new[] { V2(0, 0), V2(0.45f, 0), V2(0.45f, 0), V2(0.45f, 0.02f), V2(0.45f, 0.02f), V2(0, 0.02f) }, 12);
            if (i % 3 == 0) g[cPink].Ball(p + V(0.1f, 0.08f, 0.1f), V(0.18f, 0.12f, 0.18f), 8);
        }
        // reeds in clumps at the ends
        foreach (var c in new[] { V(-38.4f, 0, -16f), V(-37.6f, 0, -12f), V(-29f, 0, -18.6f), V(-22.4f, 0, -12.2f), V(-34.5f, 0, -19.2f) })
            for (int i = 0; i < 14; i++)
            {
                Vector3 p = c + V(Rnd(-0.7f, 0.7f), 0, Rnd(-0.5f, 0.5f));
                float h = Rnd(0.9f, 1.6f);
                Rod(g[mLeaf2], p, p + V(Rnd(-0.15f, 0.15f), h, Rnd(-0.15f, 0.15f)), 0.04f, 1);
                if (i % 4 == 0) g[cBrown].Box(Matrix4x4.Translate(p + V(0, h * 0.85f, 0)), V(0.07f, 0.22f, 0.07f), 0.034f, 0, 2);
            }
        // ducks
        foreach (var (p, y) in new[] { (V(-34f, 0.07f, -13.5f), 30f), (V(-32.5f, 0.07f, -12.6f), 60f), (V(-31f, 0.07f, -17f), 200f), (V(-35.5f, 0.07f, -16.2f), 120f), (V(-24.8f, 0.07f, -13f), 270f), (V(-30f, 0.07f, -15f), 300f) })
            Duck(g, p, y);
        // the arched wooden bridge over the arm (along z at x -30)
        var bm = TR(V(-26.2f, 0, -13.2f));
        int seg = 12; float half = 3.2f, rise = 0.7f;
        for (int i = 0; i < seg; i++)
        {
            float z0 = -half + 2f * half * i / seg, z1 = -half + 2f * half * (i + 1) / seg;
            float y0 = rise * (1f - (z0 / half) * (z0 / half)), y1 = rise * (1f - (z1 / half) * (z1 / half));
            Vector3 a = V3(bm, 0, 0.2f + y0, z0), b = V3(bm, 0, 0.2f + y1, z1);
            g[mWood].Box(Matrix4x4.TRS((a + b) / 2f, Quaternion.LookRotation(b - a), Vector3.one), V(1.8f, 0.12f, (b - a).magnitude + 0.04f), 0.03f, 0, 2);
            foreach (float s in new[] { -0.92f, 0.92f })
            {
                Vector3 ra = a + V(s, 0.9f, 0), rb = b + V(s, 0.9f, 0);
                Rod(g[mWoodDark], ra, rb, 0.09f);
                if (i % 2 == 0) Rod(g[mWoodDark], a + V(s, 0, 0), ra, 0.1f);
                Rod(g[mWoodDark], a + V(s, 0.45f, 0), b + V(s, 0.45f, 0), 0.06f);
            }
        }
        foreach (float s in new[] { -0.92f, 0.92f }) Rod(g[mWoodDark], V3(bm, s, 0.2f, half), V3(bm, s, 1.1f, half), 0.1f);
        Mark(V(-26.2f, 0, -13.2f), 3f);
    }

    static void Duck(Group g, Vector3 p, float yaw)
    {
        var m = TR(p, yaw);
        g[cDuck].Ball(m.MultiplyPoint3x4(V(0, 0.12f, 0)), V(0.28f, 0.2f, 0.42f), 10);
        g[cGreen].Ball(m.MultiplyPoint3x4(V(0, 0.33f, 0.17f)), V(0.15f, 0.17f, 0.16f), 10);
        g[cBeak].Ball(m.MultiplyPoint3x4(V(0, 0.31f, 0.27f)), V(0.07f, 0.035f, 0.1f), 6);
        g[cDuck].Ball(m.MultiplyPoint3x4(V(0, 0.2f, -0.2f)), V(0.12f, 0.1f, 0.12f), 6);
    }

    static void Gazebo(Group g, Vector3 c)
    {
        var m = TR(c);
        g[mStone].Lathe(m, Cyl(3.4f, 0.4f), 8);
        g[mWoodWhite].Lathe(m, Cyl(3.25f, 0.46f), 8);
        for (int i = 0; i < 3; i++) Bx(g[mStone], m, V(0, 0.1f + i * 0.0f, -3.45f - i * 0.3f), V(1.6f, 0.4f - i * 0.12f, 0.36f), 0.03f);
        for (int i = 0; i < 8; i++)
        {
            float a = (i * 45f + 22.5f) * Mathf.Deg2Rad;
            Vector3 p = c + V(Mathf.Sin(a) * 3.0f, 0.46f, Mathf.Cos(a) * 3.0f);
            g[mWoodWhite].Lathe(p, new[] { V2(0, 0), V2(0.13f, 0), V2(0.13f, 0), V2(0.1f, 0.15f), V2(0.09f, 2.6f), V2(0.13f, 2.7f), V2(0.13f, 2.7f), V2(0, 2.7f) }, 8);
            float b = ((i + 1) * 45f + 22.5f) * Mathf.Deg2Rad;
            Vector3 q = c + V(Mathf.Sin(b) * 3.0f, 0.46f, Mathf.Cos(b) * 3.0f);
            Rod(g[mWoodWhite], p + V(0, 2.62f, 0), q + V(0, 2.62f, 0), 0.16f);
            if (i != 3 && i != 4)   // the front (south) opening stays clear
            {
                Rod(g[mWoodWhite], p + V(0, 0.95f, 0), q + V(0, 0.95f, 0), 0.08f);
                for (int k = 1; k < 7; k++) Rod(g[mWoodWhite], Vector3.Lerp(p, q, k / 7f) + V(0, 0.05f, 0), Vector3.Lerp(p, q, k / 7f) + V(0, 0.95f, 0), 0.04f, 1);
                // lattice valance under the eave
                Rod(g[mTrimCream], p + V(0, 2.3f, 0), q + V(0, 2.3f, 0), 0.05f);
            }
        }
        g[mShingleTan].Lathe(At(m, V(0, 3.1f, 0), V(0, 22.5f, 0)), new[] { V2(0, -0.05f), V2(3.9f, -0.05f), V2(3.9f, -0.05f), V2(3.9f, 0.1f), V2(2.2f, 1.2f), V2(0.5f, 2.2f), V2(0.12f, 2.5f), V2(0, 2.55f) }, 8);
        g[mWoodWhite].Lathe(At(m, V(0, 3.05f, 0), V(0, 22.5f, 0)), Cyl(3.95f, 0.18f, -0.08f), 8);
        g[mWoodWhite].Lathe(m.MultiplyPoint3x4(V(0, 5.6f, 0)), new[] { V2(0, 0), V2(0.18f, 0), V2(0.18f, 0), V2(0.18f, 0.3f), V2(0.05f, 0.5f), V2(0, 0.75f) }, 8);
        Mark(c, 3.8f);
    }

    static void Fountain(Group g, Vector3 c)
    {
        var m = TR(c);
        g[mStone].Lathe(m, new[] { V2(0, 0), V2(2.6f, 0), V2(2.6f, 0), V2(2.7f, 0.5f), V2(2.75f, 0.6f), V2(2.75f, 0.6f), V2(2.4f, 0.62f), V2(2.4f, 0.62f), V2(2.35f, 0.3f), V2(2.35f, 0.3f), V2(0, 0.3f) }, 32);
        g[mWater].Lathe(m, new[] { V2(2.38f, 0.5f), V2(0, 0.5f) }, 32);
        g[mStone].Lathe(m, new[] { V2(0, 0.3f), V2(0.45f, 0.3f), V2(0.45f, 0.3f), V2(0.3f, 1.0f), V2(0.25f, 1.4f), V2(0.25f, 1.4f), V2(1.2f, 1.5f), V2(1.3f, 1.7f), V2(1.3f, 1.7f), V2(1.1f, 1.72f), V2(1.1f, 1.72f), V2(0.2f, 1.6f), V2(0.2f, 1.6f), V2(0.18f, 2.2f), V2(0.6f, 2.3f), V2(0.62f, 2.45f), V2(0.62f, 2.45f), V2(0.15f, 2.45f), V2(0.15f, 2.45f), V2(0.1f, 2.9f), V2(0.16f, 3.0f), V2(0, 3.1f) }, 24);
        g[mWater].Lathe(m, new[] { V2(1.12f, 1.66f), V2(0, 1.66f) }, 24);
        // falling water: thin pale streams that leave the upper bowl's lip almost level and curve down, finer as they fall, each with a small ring where it lands
        for (int i = 0; i < 16; i++)
        {
            float a = i * 22.5f * Mathf.Deg2Rad; Vector3 o = V(Mathf.Sin(a), 0, Mathf.Cos(a));
            Vector3 last = c + o * 1.28f + V(0, 1.7f, 0);
            for (int k = 1; k <= 6; k++)
            {
                float u = k / 6f; Vector3 next = c + o * (1.28f + 0.3f * u) + V(0, 1.7f - 1.19f * u * u, 0);
                Rod(g[mFall], last, next, 0.024f - 0.0022f * k); last = next;
            }
            g[mFall].Ball(c + o * 1.58f + V(0, 0.505f, 0), V(0.15f, 0.018f, 0.15f), 8);
        }
        Mark(c, 3f);
    }

    static void Playground(Group g)
    {
        // timber edge round the sand
        var e = V(-15.5f, 0, 2.2f); float w = 12f, d = 8.6f;
        foreach (var (p, s) in new[] { (e + V(0, 0.12f, d / 2f), V(w + 0.3f, 0.24f, 0.25f)), (e + V(0, 0.12f, -d / 2f), V(w + 0.3f, 0.24f, 0.25f)), (e + V(w / 2f, 0.12f, 0), V(0.25f, 0.24f, d)), (e + V(-w / 2f, 0.12f, 0), V(0.25f, 0.24f, d)) })
            g[mWoodDark].Box(Matrix4x4.Translate(p), s, 0.05f, 0, 2);
        // swing set: an A frame each end, a top beam, two swings
        var sm = TR(V(-19f, 0.06f, 3.8f));
        foreach (float x in new[] { -2f, 2f })
        {
            Rod(g[cRed], V3(sm, x, 0, -1.1f), V3(sm, x, 2.6f, 0), 0.12f);
            Rod(g[cRed], V3(sm, x, 0, 1.1f), V3(sm, x, 2.6f, 0), 0.12f);
        }
        Rod(g[cRed], V3(sm, -2.2f, 2.6f, 0), V3(sm, 2.2f, 2.6f, 0), 0.14f);
        foreach (float x in new[] { -0.8f })   // 12.2 (TOWN12d): the other swing (x +0.8) is built with the child on it, in People, and swings
        {
            foreach (float dx in new[] { -0.25f, 0.25f }) Rod(g[mSteel], V3(sm, x + dx, 2.55f, 0), V3(sm, x + dx, 0.6f, 0), 0.025f, 1);
            Bx(g[cYellow], sm, V(x, 0.58f, 0), V(0.6f, 0.06f, 0.26f), 0.03f);
        }
        // the green slide: a ladder tower with a little roof, a curved chute
        var lm = TR(V(-11.5f, 0.06f, 3.5f));
        foreach (var (x, z) in new[] { (-0.6f, -0.6f), (0.6f, -0.6f), (-0.6f, 0.6f), (0.6f, 0.6f) }) Rod(g[cBlue], V3(lm, x, 0, z), V3(lm, x, 2.9f, z), 0.12f);
        Bx(g[mWood], lm, V(0, 1.5f, 0), V(1.4f, 0.1f, 1.4f), 0.03f);
        g[cRed].Lathe(At(lm, V(0, 2.9f, 0), V(0, 45f, 0)), Cone(1.15f, 0.8f), 4);
        for (int i = 0; i < 5; i++) Rod(g[mSteel], V3(lm, -0.6f, 0.3f * (i + 1), 0.62f), V3(lm, 0.6f, 0.3f * (i + 1), 0.62f), 0.04f);
        var pts = new Vector3[2, 14];
        for (int j = 0; j < 14; j++)
        {
            float u = j / 13f; float y = 1.55f * (1f - u) * (1f - u * 0.3f) + 0.25f * u, z = -0.7f - u * 3.2f;
            pts[0, j] = V3(lm, -0.35f, y, z); pts[1, j] = V3(lm, 0.35f, y, z);
        }
        g[cGreen].Sheet(pts, 0.06f, 0, 1f, 1f);
        for (int j = 0; j < 13; j++) foreach (float s in new[] { -0.38f, 0.38f }) Rod(g[cGreen], (s < 0 ? pts[0, j] : pts[1, j]) + V(0, 0.15f, 0), (s < 0 ? pts[0, j + 1] : pts[1, j + 1]) + V(0, 0.15f, 0), 0.07f);
        // a climbing dome and a seesaw
        var dm = TR(V(-15.5f, 0.06f, -0.2f));
        for (int i = 0; i < 8; i++) { float a = i * 45f; var q = Quaternion.Euler(0, a, 0); Vector3 prev = dm.MultiplyPoint3x4(q * V(1.3f, 0, 0)); for (int k = 1; k <= 6; k++) { float b = k * 15f * Mathf.Deg2Rad; Vector3 p = dm.MultiplyPoint3x4(q * V(Mathf.Cos(b) * 1.3f, Mathf.Sin(b) * 1.3f, 0)); Rod(g[cYellow], prev, p, 0.05f, 1); prev = p; } }
        foreach (float h in new[] { 0.45f, 0.9f }) { float r = Mathf.Sqrt(1.69f - h * h); var ringPts = new List<Vector3>(); for (int k = 0; k <= 24; k++) ringPts.Add(dm.MultiplyPoint3x4(Quaternion.Euler(0, k * 15f, 0) * V(r, h, 0))); for (int k = 0; k < 24; k++) Rod(g[cYellow], ringPts[k], ringPts[k + 1], 0.05f, 1); }
        var ss = TR(V(-20.4f, 0.06f, -0.2f), 20f);
        g[cBlue].Lathe(ss, Cone(0.35f, 0.5f), 8);
        BxR(g[cOrange], ss, V(0, 0.55f, 0), V(0, 0, 8f), V(3.2f, 0.08f, 0.32f), 0.03f);
        Mark(V(-15.5f, 0, 2.2f), 4f);
    }

    static void DogRun(Group g)
    {
        // a low wooden fence with wire panels round x -18.5 .. -7.5, z -22 .. -11, a gate, a tunnel, a water bowl, a few jumps
        float x0 = -18.5f, x1 = -7.5f, z0 = -22f, z1 = -11f;
        // 12.2 (TOWN12e): an OPEN gate in the south side's first bay (x -18.5 .. -16.67), where the park path from the bridge ends, so a dog
        // (and the girl) can walk in: no rails or wire across it, taller gate posts, the gate leaf swung open into the run
        float gx0 = x0, gx1 = x0 + 11f / 6f;
        var corners = new[] { V(x0, 0, z0), V(x1, 0, z0), V(x1, 0, z1), V(x0, 0, z1) };
        for (int s = 0; s < 4; s++)
        {
            Vector3 a = corners[s], b = corners[(s + 1) % 4];
            float len = (b - a).magnitude; int n = Mathf.RoundToInt(len / 1.8f);
            for (int i = 0; i <= n; i++) { Vector3 p = Vector3.Lerp(a, b, i / (float)n); g[mWood].Box(Matrix4x4.Translate(p + V(0, 0.6f, 0)), V(0.12f, 1.2f, 0.12f), 0.03f, 0, 2); }
            if (s == 0) a = V(gx1, 0, z0);   // the rails and wire start after the gate
            len = (b - a).magnitude;
            foreach (float y in new[] { 0.2f, 1.1f }) g[mWood].Box(Matrix4x4.TRS((a + b) / 2f + V(0, y, 0), Quaternion.LookRotation(b - a), Vector3.one), V(0.06f, 0.1f, len), 0.02f, 0, 1);
            int bars = Mathf.RoundToInt(len / 0.2f);
            for (int i = 0; i <= bars; i++) { Vector3 p = Vector3.Lerp(a, b, i / (float)bars); g[mIron].Box(Matrix4x4.Translate(p + V(0, 0.65f, 0)), V(0.02f, 0.9f, 0.02f), 0f, 0, 0); }
        }
        foreach (float gx in new[] { gx0, gx1 })
        {
            g[mWood].Box(Matrix4x4.Translate(V(gx, 0.75f, z0)), V(0.16f, 1.5f, 0.16f), 0.03f, 0, 2);
            g[mWood].Ball(V(gx, 1.56f, z0), Vector3.one * 0.18f, 8);
        }
        {
            // the leaf: a wooden frame with wire, hinged on the east post, standing open into the run (about 100 degrees)
            var lm = TR(V(gx1 - 0.1f, 0, z0 + 0.08f), 100f);
            float lw = gx1 - gx0 - 0.22f;
            foreach (float y in new[] { 0.2f, 1.1f }) Bx(g[mWood], lm, V(-lw / 2f, y, 0), V(lw, 0.1f, 0.06f), 0.02f);
            foreach (float x in new[] { -0.05f, -lw + 0.05f }) Bx(g[mWood], lm, V(x, 0.65f, 0), V(0.08f, 1.05f, 0.06f), 0.02f);
            BxR(g[mWood], lm, V(-lw / 2f, 0.65f, 0), V(0, 0, 28f), V(lw * 1.05f, 0.07f, 0.05f), 0.02f);   // a brace
            for (int i = 1; i < 8; i++) Bx(g[mIron], lm, V(-lw * i / 8f, 0.65f, 0), V(0.02f, 0.85f, 0.02f), 0f);
        }
        var tm = TR(V(-11f, 0.06f, -19f), 70f);
        g[cBlue].Lathe(At(tm, V(0, 0.5f, -1.2f), V(90, 0, 0)), new[] { V2(0.55f, 0), V2(0.55f, 2.4f) }, 16);
        g[cBlue].Lathe(At(tm, V(0, 0.5f, -1.2f), V(90, 0, 0)), new[] { V2(0.5f, 2.4f), V2(0.5f, 0) }, 16);
        foreach (var p in new[] { V(-15f, 0.06f, -14f), V(-12.5f, 0.06f, -14.5f) })
        {
            foreach (float s in new[] { -0.6f, 0.6f }) Rod(g[cWhite], p + V(s, 0, 0), p + V(s, 0.8f, 0), 0.06f);
            Rod(g[cRed], p + V(-0.6f, 0.55f, 0), p + V(0.6f, 0.55f, 0), 0.06f);
        }
        g[mSteel].Lathe(V(-17.5f, 0.06f, -12.2f), new[] { V2(0, 0), V2(0.3f, 0), V2(0.3f, 0), V2(0.34f, 0.14f), V2(0.34f, 0.14f), V2(0.28f, 0.14f), V2(0.28f, 0.14f), V2(0.25f, 0.03f) }, 14);
        g[cYellow].Ball(V(-9.5f, 0.2f, -13f), Vector3.one * 0.22f, 8);
        g[cRed].Ball(V(-16f, 0.2f, -20f), Vector3.one * 0.22f, 8);
        Bench(g, V(-8.6f, 0.06f, -16f), -90f);
        Mark(V(-13f, 0, -16.5f), 5f);
    }

    // ---------- the street: north sidewalk, south sidewalk, the bus ----------

    static void MakeStreetLife()
    {
        var t = Node("Street", s_Root);
        var g = new Group("Street", t, false);
        float zn = StreetN + 0.9f;   // the street furniture line on the north sidewalk
        s_PlanterFade = t;   // 12 (HUB12D): lamps, benches and bins fade too
        // lamps and trees in pits alternate along the north kerb
        for (float x = -60f; x <= 60f; x += 6f)
        {
            int k = Mathf.RoundToInt((x + 60f) / 6f);
            if (k % 2 == 0) Lamp(g, V(x, Kerb, zn));
            else
            {
                TreePit(g, V(x, Kerb, zn));
                Tree(g, V(x, Kerb, zn), x == -30f || x == -6f ? 0.5f : 0.62f, false, 12, SoloTree("Street"));   // 12.2 (TOWN12d): the two in front of the boutique and bakery signs smaller, crowns under the signs in the match view
            }
        }
        // benches, bike racks, mailboxes, planters, bins, sandwich boards and cafe tables under the awnings
        Bench(g, V(-30f, Kerb, zn + 0.1f), 0f); Bench(g, V(-12f, Kerb, zn + 0.1f), 0f); Bench(g, V(8.5f, Kerb, zn + 0.1f), 0f); Bench(g, V(27f, Kerb, zn + 0.1f), 0f); Bench(g, V(44f, Kerb, zn + 0.1f), 0f);
        BikeRack(g, V(-21f, Kerb, zn + 0.2f), 90f, 3); BikeRack(g, V(15f, Kerb, zn + 0.2f), 90f, 2); BikeRack(g, V(39.5f, Kerb, zn + 0.2f), 90f, 2);
        Mailbox(g, V(-36.4f, Kerb, zn + 0.1f), 0f); Mailbox(g, V(20.5f, Kerb, zn + 0.1f), 0f);
        Bin(g, V(-26.6f, Kerb, zn)); Bin(g, V(3.5f, Kerb, zn)); Bin(g, V(33f, Kerb, zn));
        foreach (float x in new[] { -38.2f, -29.2f, -19.4f, -10.8f, -1.9f, 7.2f, 16.8f, 30.5f, 41.6f }) Pot(g, V(x, Kerb, RowZ - 0.35f), 1f);
        foreach (float x in new[] { -6.5f, -4.4f }) CafeTable(g, V(x, Kerb, RowZ - 2.2f), false);
        CafeTable(g, V(-26f, Kerb, RowZ - 2.4f), false);
        SandwichBoard(g, V(-34.4f, Kerb, RowZ - 2.2f)); SandwichBoard(g, V(-16f, Kerb, RowZ - 1.9f)); SandwichBoard(g, V(14.8f, Kerb, RowZ - 2.0f)); SandwichBoard(g, V(33.8f, Kerb, RowZ - 2.3f));
        s_PlanterFade = g.parent;   // 12.3 polish (POLC): the planters fade
        Planter(g, V(-1.8f, Kerb, RowZ - 2.4f), 1.8f, 0.6f); Planter(g, V(6.8f, Kerb, RowZ - 2.1f), 1.4f, 0.6f); Planter(g, V(42.8f, Kerb, RowZ - 1.6f), 1.4f, 0.6f);
        s_PlanterFade = null;
        s_PlanterFade = g.parent;   // 12 (HUB12D): the string-light posts, lamps and benches here fade too
        // string lights across the street, lamp to lamp, near the plaza
        for (float x = -36f; x <= 36f; x += 12f)
        {
            float yb = x + 6f < ParkX1 ? Kerb : 0f;
            if ((x + 6f + 46f) % 8f != 0f || x + 6f > ParkX1) Post(g, V(x + 6f, yb, StreetS - 0.6f), 3.4f + Kerb - yb);
            StringLights(g, V(x, Kerb + 3.4f, zn), V(x + 6f, Kerb + 3.4f, StreetS - 0.6f), 0.5f);
        }
        // the south sidewalk (park side): lamps, benches facing the street, a mailbox, a bike rack
        for (float x = -46f; x <= -6f; x += 8f) Lamp(g, V(x, Kerb, StreetS - 0.6f));
        foreach (float x in new[] { -42f, -34f, -14f }) Bench(g, V(x, Kerb, StreetS - 1.3f), 0f);
        s_PlanterFade = null;
        BikeRack(g, V(-18.5f, Kerb, StreetS - 1.2f), 90f, 2);
        Mailbox(g, V(-9.5f, Kerb, StreetS - 0.9f), 0f, cRed);
        // the pink tour bus at the stop, heading east
        { var bg = new Group("Fade12_Bus", t, false); Bus(bg, V(26f, 0, 12.8f), 90f); bg.FlushAs("Fade12_Bus"); }   // 12.2 (TOWN12e): one renderer the follow camera can fade
        s_PlanterFade = g.parent;   // BUILD32: these fade too (the lamp at x 4.9, z 3.5 stood in front of her)
        for (int i = 4; i < 40; i += 7)   // lamps and benches along the curved street's park-side walk
        {
            Vector3 q = s_Curve[i] + OffsetDir(i) * -6.9f; q.y = Kerb;
            if (q.z > StreetS - 1f) continue;
            if ((i / 7) % 2 == 0) Lamp(g, q); else Bench(g, q, Mathf.Atan2(OffsetDir(i).x, OffsetDir(i).z) * Mathf.Rad2Deg);
        }
        s_PlanterFade = null;
        // a few parked bikes and a cargo bike on the road edge
        Bike(g, V(-4f, 0, StreetN - 1.1f), 80f, cYellow); Bike(g, V(30f, 0, StreetS + 1.2f), 95f, cBlue);
        g.Flush();
    }

    static void SandwichBoard(Group g, Vector3 p)
    {
        var m = TR(p, Rnd(-20f, 20f));
        BxR(g[mWoodDark], m, V(0, 0.5f, -0.18f), V(-12, 0, 0), V(0.62f, 1.0f, 0.05f), 0.02f);
        BxR(g[mWoodDark], m, V(0, 0.5f, 0.18f), V(12, 0, 0), V(0.62f, 1.0f, 0.05f), 0.02f);
        BxR(g[cBlack], m, V(0, 0.52f, -0.21f), V(-12, 0, 0), V(0.5f, 0.78f, 0.02f), 0f, 0);
        Mark(p, 0.6f);
    }

    static void Bus(Group g, Vector3 p, float yaw)
    {
        // a rounded pink tour bus with a white stripe, dark windows, a destination sign, wheels
        var m = TR(p, yaw);
        Bx(g[cBusPink], m, V(0, 1.75f, 0), V(2.5f, 2.6f, 10.5f), 0.4f, 4);
        Bx(g[cWhite], m, V(0, 1.15f, 0), V(2.54f, 0.22f, 10.3f), 0.08f, 2);
        Bx(g[cWhite], m, V(0, 3.1f, 0), V(2.3f, 0.12f, 9.6f), 0.06f, 2);
        foreach (float s in new[] { -1f, 1f })
            for (int i = 0; i < 6; i++) Bx(g[mGlassWinB], m, V(s * 1.255f, 2.25f, -3.9f + i * 1.45f), V(0.04f, 0.95f, 1.2f), 0.02f);
        Bx(g[mGlassWinB], m, V(0, 2.1f, 5.24f), V(2.1f, 1.3f, 0.04f), 0.04f);
        Bx(g[mGlassWinB], m, V(0, 2.25f, -5.24f), V(1.9f, 0.9f, 0.04f), 0.04f);
        Bx(g[cBlack], m, V(0, 2.95f, 5.24f), V(1.6f, 0.3f, 0.05f), 0.02f);
        Bx(g[mLantern], m, V(0, 2.95f, 5.27f), V(1.4f, 0.2f, 0.02f), 0f, 0);
        foreach (float s in new[] { -0.9f, 0.9f }) g[mLantern].Ball(m.MultiplyPoint3x4(V(s, 0.95f, 5.24f)), V(0.3f, 0.3f, 0.12f), 8);
        Bx(g[cGrey], m, V(0, 0.55f, 5.25f), V(2.4f, 0.3f, 0.2f), 0.08f);
        Bx(g[cGrey], m, V(0, 0.55f, -5.25f), V(2.4f, 0.3f, 0.2f), 0.08f);
        foreach (float z in new[] { -3.4f, 3.4f })
            foreach (float s in new[] { -1.1f, 1.1f })
            {
                g[cTyre].Lathe(At(m, V(s, 0.5f, z), V(0, 0, 90)), Torus(0.32f, 0.18f, 10), 18);
                g[mSteel].Lathe(At(m, V(s, 0.5f, z), V(0, 0, 90)), Cyl(0.2f, 0.36f, -0.18f), 12);
            }
        Bx(g[mGlassWinB], m, V(1.255f, 1.4f, 4.4f), V(0.05f, 2.0f, 0.9f), 0.02f);   // the door
        Mark(p, 3f); Mark(m.MultiplyPoint3x4(V(0, 0, 3.5f)), 2.5f); Mark(m.MultiplyPoint3x4(V(0, 0, -3.5f)), 2.5f);
    }

    // ---------- the plaza: market stalls, kiosk, bus shelter, cafe, string lights, trees ----------

    static void MakePlaza()
    {
        var t = Node("Plaza", s_Root);
        var g = new Group("Plaza", t, false);
        s_PlanterFade = t;   // 12.3 polish (POLC): the planters fade
        // the small square round the bus stop
        Shelter(g, V(26f, 0, 7.6f), 180f);
        Kiosk(g, V(32f, 0, 3.6f));
        PosterColumn(g, V(21.5f, 0, 5.6f));
        foreach (var (q, y) in new[] { (V(27f, 0, -2.2f), 0f), (V(30.8f, 0, 1.5f), 270f), (V(23.2f, 0, 1.5f), 90f) }) Bench(g, q, y);
        for (int i = 0; i < 6; i++) { float a = i * 60f + 30f; Planter(g, V(27f, 0, 1.5f) + Quaternion.Euler(0, a, 0) * V(4.2f, 0, 0), 1.0f, 1.0f); }
        Mailbox(g, V(29.5f, 0, 7.3f), 180f); Bin(g, V(23.5f, 0, 7.2f));
        // striped market stalls along the curved street's east side, facing it
        Material[] canopy = { aRedWhite, aYellowWhite, aTealWhite, aMintWhite };
        Material[][] goods = { new[] { cRed, cOrange, cYellow }, new[] { cGreen, cRed, cPurple }, new[] { cPink, cWhite, cYellow }, new[] { cGreen, cOrange, cBlue } };
        float[] us = { 0.28f, 0.42f, 0.56f, 0.7f };
        for (int i = 0; i < us.Length; i++)
        {
            int k = Mathf.RoundToInt(us[i] * 48f);
            Vector3 c = s_Curve[k], right = OffsetDir(k), d = new Vector3(-right.z, 0, right.x);
            float yaw = Mathf.Atan2(right.x, right.z) * Mathf.Rad2Deg;   // the stall's front (local -z) faces the street
            Stall(g, c + right * 6.2f, yaw, canopy[i], goods[i]);
            if (i % 2 == 0) BikeRack(g, c + right * 5.2f + d * 4.2f, yaw + 90f, 2);
            else Planter(g, c + right * 5.0f + d * 3.6f, 1.2f, 1.2f);
        }
        // low hedges with flowers behind the stalls, so the square stays open to the street
        for (int i = 10; i < 40; i += 6) Hedge(g, s_Curve[i] + OffsetDir(i) * 9.2f, s_Curve[i + 4] + OffsetDir(i + 4) * 9.2f, 0.8f, 0.8f);
        // the cafe in front of the east block: white cloths, parasols, string lights to the facade
        foreach (var (x, z) in new[] { (31.5f, -6f), (34.5f, -8f), (31.5f, -11f), (34.5f, -13.5f), (31.5f, -16.5f), (34.5f, -19f), (31.5f, -22f), (34.5f, -24f) })
            CafeTable(g, V(x, 0, z), ((int)(-z)) % 3 == 0);
        for (float z = -25f; z <= -4f; z += 5.25f)
        {
            Post(g, V(29.4f, 0, z), 3.5f);
            StringLights(g, V(29.4f, 3.5f, z), V(37.9f, 3.6f, z + 2.6f), 0.5f);
            if (z + 5.25f <= -4f) StringLights(g, V(29.4f, 3.5f, z), V(29.4f, 3.5f, z + 5.25f), 0.35f);
        }
        for (float z = -24f; z <= -2f; z += 7f) Planter(g, V(28.3f, 0, z + 3f), 0.9f, 2.2f);
        // between the stalls' hedges and the cafe: trees in pits, lamps, bikes, bins
        foreach (var q in new[] { V(22.5f, 0, -12f), V(24f, 0, -21f), V(20.5f, 0, -4.5f) }) { TreePit(g, q); Tree(g, q, 0.75f, false, 12, SoloTree("Plaza")); }
        foreach (var q in new[] { V(17f, 0, 6.8f), V(35f, 0, 7.4f), V(25.5f, 0, -8f), V(26.5f, 0, -16.5f), V(19f, 0, -25.5f), V(8.5f, 0, -24.6f) }) Lamp(g, q);
        BikeRack(g, V(23f, 0, -25.4f), 0f, 3);
        foreach (var q in new[] { V(26f, 0, -11f), V(21.5f, 0, -18f) }) Bin(g, q);
        s_PlanterFade = null;
        g.Flush();
    }

    static void Shelter(Group g, Vector3 p, float yaw)
    {
        var m = TR(p, yaw);
        foreach (float x in new[] { -1.8f, 1.8f }) { Rod(g[mIron], V3(m, x, 0, 0.6f), V3(m, x, 2.6f, 0.6f), 0.1f); Rod(g[mIron], V3(m, x, 0, -0.6f), V3(m, x, 2.6f, -0.6f), 0.1f); }
        BxR(g[cGreen], m, V(0, 2.7f, 0), V(-6, 0, 0), V(4.2f, 0.12f, 1.8f), 0.05f);
        g[mGlassShop].Box(At(m, V(0, 1.4f, 0.62f)), V(3.5f, 2.2f, 0.03f), 0f, 0, 0);
        Bx(g[mWood], m, V(0, 0.48f, 0.35f), V(3.2f, 0.07f, 0.4f), 0.02f);
        Bx(g[cGreen], m, V(2.05f, 2.2f, 0), V(0.06f, 0.6f, 0.9f), 0.02f);
        Bx(g[cWhite], m, V(-2.2f, 2.0f, -0.2f), V(0.05f, 0.6f, 0.6f), 0.02f);
        SignText(s_Root, "bus stop", m.MultiplyPoint3x4(V(0, 2.95f, -0.85f)), yaw, new Vector2(1.8f, 0.3f), Color.white);
        Bx(g[cGreen], m, V(0, 2.95f, -0.82f), V(2.0f, 0.4f, 0.05f), 0.02f);
        Mark(p, 2.2f);
    }

    static void Stall(Group g, Vector3 p, float yaw, Material canopy, Material[] goods)
    {
        s_Stalls.Add((p, yaw));   // 12.2 (TOWN12d): a stallholder behind every counter (MakePeople)
        var m = TR(p, yaw);
        foreach (var (x, z) in new[] { (-1.3f, -0.7f), (1.3f, -0.7f), (-1.3f, 0.7f), (1.3f, 0.7f) }) Rod(g[mWood], V3(m, x, 0, z), V3(m, x, 2.4f, z), 0.1f);
        Bx(g[mWood], m, V(0, 0.9f, -0.5f), V(2.8f, 0.08f, 0.9f), 0.03f);
        Bx(g[mWoodWhite], m, V(0, 0.45f, -0.9f), V(2.8f, 0.9f, 0.06f), 0.02f);
        // a pitched striped canopy
        var grid = new Vector3[8, 6];
        for (int i = 0; i < 8; i++) for (int j = 0; j < 6; j++) { float u = i / 7f, v = j / 5f; grid[i, j] = V3(m, Mathf.Lerp(-1.6f, 1.6f, u), 2.9f - 0.6f * v, Mathf.Lerp(0.9f, -1.3f, v)); }
        g[canopy].SheetArc(grid, 0.03f, 0, 1f / 3.2f, 1f / 3.2f);
        var val = new Vector3[16, 2];
        for (int i = 0; i < 16; i++) { float x = Mathf.Lerp(-1.6f, 1.6f, i / 15f); val[i, 0] = V3(m, x, 2.3f, -1.3f); val[i, 1] = V3(m, x, 2.0f - 0.08f * (1f - Mathf.Abs(Mathf.Sin(Mathf.PI * (x + 1.6f) / 0.8f))), -1.32f); }
        g[canopy].SheetArc(val, 0.025f, 0, 1f / 3.2f, 1f / 3.2f);
        // crates of goods
        for (int i = 0; i < 3; i++)
        {
            Vector3 c = V(-0.9f + i * 0.9f, 1.0f, -0.5f);
            Bx(g[mWood], m, c + V(0, 0.08f, 0), V(0.8f, 0.18f, 0.6f), 0.02f);
            for (int k = 0; k < 8; k++) g[goods[i]].Ball(m.MultiplyPoint3x4(c + V(Rnd(-0.3f, 0.3f), 0.26f + Rnd(0, 0.06f), Rnd(-0.22f, 0.22f))), Vector3.one * 0.16f, 6);
        }
        Bx(g[mWood], m, V(-1.8f, 0.25f, -0.3f), V(0.6f, 0.5f, 0.5f), 0.03f);
        Mark(p, 1.9f);
    }

    static void Kiosk(Group g, Vector3 p)
    {
        var m = TR(p);
        g[cGreen].Lathe(At(m, V(0, 0, 0), V(0, 22.5f, 0)), Cyl(1.3f, 2.6f), 8);
        g[mGlassWinB].Lathe(At(m, V(0, 1.2f, 0), V(0, 22.5f, 0)), Cyl(1.32f, 0.8f), 8);
        g[mWood].Lathe(At(m, V(0, 1.05f, 0), V(0, 22.5f, 0)), Cyl(1.45f, 0.08f), 8);
        g[cRed].Lathe(At(m, V(0, 2.6f, 0), V(0, 22.5f, 0)), new[] { V2(0, 0), V2(1.9f, 0), V2(1.9f, 0), V2(1.9f, 0.15f), V2(0.3f, 1.2f), V2(0, 1.35f) }, 8);
        g[mBrass].Ball(m.MultiplyPoint3x4(V(0, 4.05f, 0)), Vector3.one * 0.22f, 8);
        Bx(g[cWhite], m, V(0, 2.3f, -1.25f), V(1.4f, 0.34f, 0.05f), 0.02f);
        SignText(s_Root, "news", m.MultiplyPoint3x4(V(0, 2.3f, -1.29f)), 0f, new Vector2(1.2f, 0.26f), Hex("#c8343a"));
        Mark(p, 2f);
    }

    static void PosterColumn(Group g, Vector3 p)
    {
        g[cGreen].Lathe(p, Cyl(0.55f, 0.3f), 14);
        g[cWhite].Lathe(p + V(0, 0.3f, 0), Cyl(0.48f, 2.2f), 14);
        g[cGreen].Lathe(p + V(0, 2.5f, 0), new[] { V2(0, 0), V2(0.6f, 0), V2(0.6f, 0), V2(0.6f, 0.15f), V2(0.2f, 0.6f), V2(0, 0.7f) }, 14);
        for (int i = 0; i < 4; i++) { float a = i * 90f; var q = Quaternion.Euler(0, a, 0); Bx(g[new[] { cPink, cYellow, cBlue, cOrange }[i]], TR(p, a), V(0, 1.4f, -0.49f), V(0.5f, 0.7f, 0.02f), 0f); }
        Mark(p, 0.8f);
    }

    // ---------- foreground: the hedge and the pale walk ----------

    static void MakeForeground()
    {
        var t = Node("Foreground", s_Root);
        var gr = new Group("Walk", t, true, 0.8f) { shadows = false };
        gr[mSidewalk].Box(V(0, Kerb / 2f, WalkZ - 2.5f), V(130f, Kerb, 5f), 0f, 0, 0);
        gr[mCurb].Box(V(0, Kerb / 2f + 0.01f, WalkZ + 0.05f), V(130f, Kerb + 0.02f, 0.3f), 0.04f, 0, 2);
        gr[mGrass].Box(V(-27f, 0.02f, (WalkZ + ParkZ0) / 2f), V(46f, 0.04f, ParkZ0 - WalkZ), 0f, 0, 0);
        gr.Flush();
        var g = new Group("Hedges", t, false);
        s_HedgeSeg = 0;   // 12.3 (HILL12): the three hedge runs as Fade12_Hedge_nn pieces (HedgeFade draws exactly as Hedge did)
        HedgeFade(t, V(-50f, Kerb, WalkZ + 0.9f), V(-8f, Kerb, WalkZ + 0.9f), 1.1f, 1.0f);
        HedgeFade(t, V(8f, Kerb, WalkZ + 0.9f), V(28f, Kerb, WalkZ + 0.9f), 0.95f, 0.9f);
        HedgeFade(t, V(46f, Kerb, WalkZ + 0.9f), V(60f, Kerb, WalkZ + 0.9f), 0.95f, 0.9f);
        s_PlanterFade = t;   // 12 (HUB12D): lamps and benches fade
        foreach (float x in new[] { -40f, -28f, -16f, 8f, 20f }) Lamp(g, V(x, Kerb, WalkZ - 0.4f));
        foreach (float x in new[] { -34f, 14f, 26f }) Bench(g, V(x, Kerb, WalkZ - 0.6f), 180f);
        s_PlanterFade = null;
        Bed(g, V(-44f, 0, WalkZ + 2.2f), 6f, 1.6f, 1.2f);
        Bed(g, V(-12f, 0, WalkZ + 2.1f), 7f, 1.5f, 1.2f);
        g.Flush();
    }

    /// <summary>12.2: a hedge as one rounded strip along a path on the ground (hill terraces): a cross-section arch swept along the points.</summary>
    static void HedgeStrip(RMB r, List<Vector3> pts, float width, float height)
    {
        if (pts.Count < 2) return;
        var prof = new[] { V2(-0.5f, 0f), V2(-0.5f, 0.55f), V2(-0.36f, 0.9f), V2(0f, 1f), V2(0.36f, 0.9f), V2(0.5f, 0.55f), V2(0.5f, 0f) };
        var grid = new Vector3[pts.Count, prof.Length];
        for (int i = 0; i < pts.Count; i++)
        {
            Vector3 d = pts[Mathf.Min(pts.Count - 1, i + 1)] - pts[Mathf.Max(0, i - 1)]; d.y = 0; d.Normalize();
            Vector3 side = new Vector3(-d.z, 0, d.x);
            for (int j = 0; j < prof.Length; j++) grid[i, j] = pts[i] + side * (prof[j].x * width) + Vector3.up * (prof[j].y * height - 0.1f);
        }
        r.SheetArc(grid, 0.02f, 0, 1f / 1.6f, 1f / 1.6f);
    }

    /// <summary>12.2: a flat band following the ground (hill footpaths): one strip instead of a box every 2 m.</summary>
    static void GroundStrip(RMB r, List<Vector3> pts, float width)
    {
        if (pts.Count < 2) return;
        var grid = new Vector3[pts.Count, 2];
        for (int i = 0; i < pts.Count; i++)
        {
            Vector3 d = pts[Mathf.Min(pts.Count - 1, i + 1)] - pts[Mathf.Max(0, i - 1)]; d.y = 0; d.Normalize();
            Vector3 side = new Vector3(-d.z, 0, d.x) * (width * 0.5f);
            grid[i, 0] = pts[i] - side; grid[i, 1] = pts[i] + side;
        }
        r.SheetArc(grid, 0.04f, 0, 1f / 2.2f, 1f / 2.2f);
    }

    /// <summary>12.2: true when nothing on the ledger is within reach of <paramref name="p"/> (so the fill never sits on something already there).</summary>
    static bool Free(Vector3 p, float r)
    {
        foreach (var m in s_Marks)
        {
            float dx = m.x - p.x, dz = m.y - p.z, rr = (r + m.z) * 0.75f;
            if (dx * dx + dz * dz < rr * rr) return false;
        }
        return true;
    }

    /// <summary>
    /// 12.2 (TOWN12b): the dead space the lead named in the round-3 match view, filled with what the target shows there (no building or park moves):
    /// the pale foreground walk gets a hedge line with flowers on its outer edge, lamps in the hedge's gaps, and benches, planters, bikes, a mailbox
    /// and bins on its outer half (the inner half stays clear for the Star and the dog); the bare cobbles east of the curved street get a cafe (tables
    /// with white cloths, parasols, string lights), a mailbox, a bench, a planter, pots and a bike rack. Townspeople are added in MakePeople.
    /// </summary>
    static void MakeFill()
    {
        var t = Node("Fill12", s_Root);
        var g = new Group("Fill", t, false);
        int placed = 0, skipped = 0;
        s_PlanterFade = t;   // 12.3 polish (POLC): the planters fade
        // the walk: hedge segments between lamps on the outer edge, flowers along their town-facing side
        float hz = WalkZ - 3.9f, iz = WalkZ - 2.55f, y = Kerb;
        float[] lamps = { -55f, -40f, -25f, -10f, 6f, 21f, 36f, 51f };
        foreach (float lx in lamps) { Lamp(g, V(lx, y, hz)); placed++; }
        for (int i = 0; i < lamps.Length - 1; i++)
        {
            float a = lamps[i] + 0.9f, b = lamps[i + 1] - 0.9f;
            Hedge(g, V(a, y, hz), V(b, y, hz), 0.8f, 0.8f);
            for (float x = a + 0.3f; x < b - 0.2f; x += 0.42f)
                Cluster(g, mFlowers[RndI(0, mFlowers.Length)], V(x + Rnd(-0.1f, 0.1f), y + Rnd(0.25f, 0.7f), hz + 0.44f + Rnd(0f, 0.08f)), Vector3.one * Rnd(0.16f, 0.24f), 6);
        }
        Hedge(g, V(-62f, y, hz), V(lamps[0] - 0.9f, y, hz), 0.8f, 0.8f);
        Hedge(g, V(lamps[lamps.Length - 1] + 0.9f, y, hz), V(62f, y, hz), 0.8f, 0.8f);
        // things on the walk's outer half, about every 5 m (the 4 m rule), never in front of the Star (x -4 .. 1)
        int k = 0;
        for (float x = -57.5f; x < 58f; x += 5f, k++)
        {
            if (x > -4.5f && x < 1.5f) continue;
            var q = V(x + Rnd(-0.6f, 0.6f), y, iz);
            switch (k % 6)
            {
                case 0: Bench(g, q, 0f); break;
                case 1: Planter(g, q, 1.6f, 0.8f); break;
                case 2: BikeRack(g, q, 0f, RndI(2, 4)); break;
                case 3: Bin(g, q + V(-0.5f, 0, 0)); Pot(g, q + V(0.6f, 0, 0), 1f); break;
                case 4: Bench(g, q, 0f); Pot(g, q + V(1.3f, 0, 0), 0.9f); break;
                default: Planter(g, q, 1.2f, 0.8f); Pot(g, q + V(1.2f, 0, 0), 0.8f); break;
            }
            placed++;
        }
        Mailbox(g, V(9.2f, y, iz + 0.1f), 0f, cRed); Mailbox(g, V(-21.8f, y, iz + 0.1f), 0f);
        // the bare cobbles east of the curved street (the match view's right side): a small cafe and street things
        var items = new List<(Vector3 p, float r, System.Action<Vector3> put)>
        {
            (V(11.6f, 0, -22.4f), 1.2f, q => CafeTable(g, q, true)),
            (V(14.6f, 0, -24.6f), 1.2f, q => CafeTable(g, q, false)),
            (V(14.8f, 0, -20.4f), 1.2f, q => CafeTable(g, q, true)),
            (V(17.8f, 0, -22.6f), 1.2f, q => CafeTable(g, q, false)),
            (V(11.4f, 0, -26.0f), 1.0f, q => CafeTable(g, q, false)),
            (V(9.1f, 0, -20.0f), 0.5f, q => Mailbox(g, q, 270f)),
            (V(20.8f, 0, -21.4f), 0.9f, q => Bench(g, q, 270f)),
            (V(20.6f, 0, -24.0f), 0.8f, q => Planter(g, q, 0.9f, 1.4f)),
            (V(9.0f, 0, -17.4f), 0.5f, q => Pot(g, q, 1f)),
            (V(17.6f, 0, -16.6f), 1.2f, q => BikeRack(g, q, 0f, 3)),
            (V(16.6f, 0, -27.0f), 0.5f, q => Pot(g, q, 0.9f)),
        };
        foreach (var it in items)
        {
            if (!Free(it.p, it.r)) { skipped++; Debug.Log("WT_TOWN12_FILL skipped at " + it.p); continue; }
            it.put(it.p); placed++;
        }
        // the curved street's east kerb (the match view's right edge): planters and bollards every 3 m, where nothing stands yet
        int kerb = 0;
        for (int i = 2; i < 22; i += 2)
        {
            Vector3 q = s_Curve[i] + OffsetDir(i) * 4.5f;
            if (!Free(q, 0.6f)) continue;
            if (kerb % 2 == 0) Planter(g, q, 0.9f, 0.9f); else { Bollard(g, q + OffsetDir(i) * 0.1f); Pot(g, q + (s_Curve[i + 1] - s_Curve[i]).normalized * 0.8f, 0.8f); }
            kerb++; placed++;
        }
        // string lights over the cafe, on posts
        Post(g, V(10.0f, 0, -18.6f), 3.4f); Post(g, V(19.6f, 0, -18.9f), 3.4f); Post(g, V(10.1f, 0, -27.0f), 3.4f);
        StringLights(g, V(10.0f, 3.4f, -18.6f), V(19.6f, 3.4f, -18.9f), 0.4f);
        StringLights(g, V(10.0f, 3.4f, -18.6f), V(10.1f, 3.4f, -27.0f), 0.35f);
        s_PlanterFade = null;
        g.Flush();
        Debug.Log("WT_TOWN12_FILL placed=" + placed + " skipped=" + skipped);
    }

    // ---------- density: count the empty 4 m squares of street ground and give each one something ----------

    static bool Empty(float x0, float z0)
    {
        foreach (var m in s_Marks)
        {
            float cx = Mathf.Clamp(m.x, x0, x0 + 4f), cz = Mathf.Clamp(m.y, z0, z0 + 4f);
            float dx = m.x - cx, dz = m.y - cz;
            if (dx * dx + dz * dz < m.z * m.z) return false;
        }
        return true;
    }

    static IEnumerable<Vector2> StreetCells()
    {
        for (float x = -48f; x < 48f; x += 4f)
            for (float z = WalkZ - 5f; z < RowZ - 0.01f; z += 4f)   // 12.2: from the foreground walk's outer edge (round 3 started at its kerb)
            {
                bool park = x + 2f > ParkX0 && x + 2f < ParkX1 && z + 2f > ParkZ0 && z + 2f < ParkZ1;
                if (park) continue;
                if (x >= 38f && z < 4f) continue;   // under the east block
                yield return V2(x, z);
            }
    }

    static void FillEmptySquares()
    {
        var empties = StreetCells().Where(c => Empty(c.x, c.y)).ToList();
        s_EmptyBefore = empties.Count;
        var g = new Group("Fillers", Node("Fillers", s_Root), false);
        s_PlanterFade = g.parent;   // 12.3 polish (POLC): the planters fade
        var flat = new Group("GroundDetail", Node("GroundDetail", s_Root), true, 0.5f) { shadows = false };
        foreach (var c in empties)
        {
            Vector3 p = V(c.x + 2f + Rnd(-0.8f, 0.8f), 0, c.y + 2f + Rnd(-0.8f, 0.8f));
            bool road = p.z > StreetS + 0.6f && p.z < StreetN - 0.6f;
            bool walk = p.z > StreetN || (p.z > ParkZ1 && p.z < StreetS && p.x < ParkX1) || p.z < WalkZ;
            if (walk) p.y = Kerb;
            if (road)
            {
                // a road keeps its lanes clear: ground detail only (a manhole cover or a drain grate, a painted bike mark)
                if (s_Rng.Next(2) == 0) { flat[mIron].Lathe(p + V(0, 0.006f, 0), new[] { V2(0.42f, 0), V2(0, 0) }, 18); flat[mSteel].Lathe(p + V(0, 0.007f, 0), Torus(0.38f, 0.02f, 4), 18); }
                else { for (int i = 0; i < 4; i++) flat[mTrimWhite].Box(Matrix4x4.Translate(p + V(-0.6f + i * 0.4f, 0.008f, 0)), V(0.2f, 0.01f, 1.2f), 0.004f, 0, 1); }
                Mark(p, 2.4f);
            }
            else
            {
                switch (s_Rng.Next(5))
                {
                    case 0: Planter(g, p, 1.4f, 1.4f); break;
                    case 1: Bench(g, p, Rnd(0, 360f)); Pot(g, p + V(1.2f, 0, 0), 0.9f); break;
                    case 2: Bollard(g, p + V(-0.8f, 0, 0)); Bollard(g, p); Bollard(g, p + V(0.8f, 0, 0)); Pot(g, p + V(0, 0, 1f), 1f); break;
                    case 3: BikeRack(g, p, Rnd(0, 180f), 2); break;
                    default: Bin(g, p); Planter(g, p + V(1.3f, 0, 0), 1.0f, 1.0f); break;
                }
                Mark(p, 2.4f);
            }
            s_Filled++;
        }
        s_PlanterFade = null;
        g.Flush(); flat.Flush();
        s_EmptyAfter = StreetCells().Count(c => Empty(c.x, c.y));
        Debug.Log("WT_TOWN12_DENSITY cells=" + StreetCells().Count() + " empty_before=" + s_EmptyBefore + " filled=" + s_Filled + " empty_after=" + s_EmptyAfter);
    }

    // ---------- people: CHAR12's prefabs as stand-ins (read only), with the slice's contact shadow ----------

    // 12.2 (TOWN12d): what MakePeople seats people on and stands them behind (filled while the town is built; no layout draws)
    static readonly List<(Vector3 p, float yaw)> s_Benches = new List<(Vector3 p, float yaw)>(), s_Chairs = new List<(Vector3 p, float yaw)>(), s_Stalls = new List<(Vector3 p, float yaw)>();

    /// <summary>
    /// 12.2 (TOWN12d, advisor 01:30 item 6): busy townspeople. CHAR12's Crew12_* and Folk12_* prefabs (read only; queued and mesh-sharing bodies, woken by
    /// Town12People) with small runtime components from Art12/Scripts on their holders: <see cref="Town12Walker"/> (loops and back-and-forth walks on the
    /// park paths, the sidewalks, the plaza, the foreground walk, a jogger, a waiter, a dog walker with a dog, three cyclists), <see cref="Town12Pose"/>
    /// (sitting on benches, cafe chairs and the bus-stop bench; riding; pushing a stroller; on a swing), <see cref="Town12Swing"/> (the moving swing) and
    /// <see cref="Town12Chatter"/> (stallholders, customers, people waiting: they talk and turn). Bikes, the stroller and the swing are built here in code.
    /// Holder names: Star, Dog, RunDog_1, RunDog_2, Townsperson_1.. (as before). Every holder is saved switched off (Town12People wakes them).
    /// </summary>
    static void MakePeople()
    {
        var t = Node("People", s_Root);
        GameObject Load(string n) { return AssetDatabase.LoadAssetAtPath<GameObject>(CharDir + "/" + n + ".prefab"); }
        GameObject star = Load("Star12"), dog = Load("Riff12");
        var names = new[] { "Crew12_Mint", "Crew12_Orange", "Crew12_Yellow", "Folk12_Mom", "Folk12_Dad", "Folk12_Grandma", "Folk12_Grandpa", "Folk12_Boy", "Folk12_Kid" };
        var pre = new Dictionary<string, GameObject>();
        foreach (string n in names) { var g0 = Load(n); if (g0 != null) pre[n] = g0; }
        if (star == null || dog == null || !pre.ContainsKey("Crew12_Mint")) { Debug.LogWarning("WT_TOWN12 character prefabs missing: no people"); return; }
        GameObject Who(string n) { return pre.TryGetValue(n, out var g1) ? g1 : pre["Crew12_Mint"]; }
        var quad = new RMB(); quad.Quad(Vector3.zero, 1f);
        var blobMesh = quad.SaveTo(MeshOut, "t12_blob_quad", false);
        int count = 0, walkers = 0, sitters = 0, chatters = 0, riders = 0;
        var log = new List<string>();

        void Blob(Transform parent, float size)
        {
            if (mBlob == null) return;
            var s = new GameObject("ContactShadow12"); s.transform.SetParent(parent, false);
            s.transform.localPosition = V(0, 0.02f, 0); s.transform.localScale = V(size, 1f, size);
            s.AddComponent<MeshFilter>().sharedMesh = blobMesh;
            var r = s.AddComponent<MeshRenderer>(); r.sharedMaterial = mBlob;
            r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }
        Transform Body(GameObject prefab, Transform parent)
        {
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            inst.transform.localPosition = Vector3.zero; inst.transform.localRotation = Quaternion.identity;
            return inst.transform;
        }
        Transform Put(GameObject prefab, string name, Vector3 p, float yaw, float blob)
        {
            var holder = Node(name, t);
            holder.position = p; holder.rotation = Quaternion.Euler(0, yaw, 0);
            Body(prefab, holder);
            if (blob > 0f) Blob(holder, blob);
            return holder;
        }
        string Next() { return "Townsperson_" + (++count); }
        // a moving prop (bike, stroller, swing): built at the origin in its holder's frame, saved, parented, lit by probes, never static
        void Prop(string name, Transform parent, Action<Group> build)
        {
            var node = Node(name, parent);
            var g = new Group(name, node, false);
            build(g);
            g.Flush();
            foreach (var r in node.GetComponentsInChildren<MeshRenderer>(true)) { GameObjectUtility.SetStaticEditorFlags(r.gameObject, 0); r.receiveGI = ReceiveGI.LightProbes; }
        }
        Town12Walker Walk(string who, IList<Vector3> path, bool loop, float speed, float pause, float startAt, string what)
        {
            var h = Put(Who(who), Next(), path[0], 0f, 1.1f);
            var w = h.gameObject.AddComponent<Town12Walker>();
            w.path = path.ToArray(); w.loop = loop; w.speed = speed; w.pause = pause; w.startAt = startAt;
            Vector3 d = path[1] - path[0]; d.y = 0; if (d.sqrMagnitude > 1e-4f) h.rotation = Quaternion.LookRotation(d.normalized);
            walkers++; log.Add(h.name + ":" + what);
            return w;
        }
        Town12Pose Sit(string who, Vector3 at, float yaw, Vector3 seat, string what)
        {
            var h = Put(Who(who), Next(), at, yaw, 0.9f);
            var ps = h.gameObject.AddComponent<Town12Pose>();
            ps.mode = Town12Pose.Mode.Sit; ps.seat = seat;
            sitters++; log.Add(h.name + ":" + what);
            return ps;
        }
        void OnBench(string who, Vector3 near, float along, string what)
        {
            int best = -1; float bd = 2.5f;
            for (int i = 0; i < s_Benches.Count; i++) { float d = new Vector2(s_Benches[i].p.x - near.x, s_Benches[i].p.z - near.z).magnitude; if (d < bd) { bd = d; best = i; } }
            if (best < 0) { Debug.Log("WT_TOWN12_PEOPLE no bench near " + near); return; }
            var b = s_Benches[best];
            Sit(who, b.p + Quaternion.Euler(0, b.yaw, 0) * V(along, 0, 0), b.yaw, V(0, 0.485f, -0.02f), what);
        }
        void OnChair(string who, Vector3 near, string what)
        {
            int best = -1; float bd = 1.5f;
            for (int i = 0; i < s_Chairs.Count; i++) { float d = new Vector2(s_Chairs[i].p.x - near.x, s_Chairs[i].p.z - near.z).magnitude; if (d < bd) { bd = d; best = i; } }
            if (best < 0) { Debug.Log("WT_TOWN12_PEOPLE no cafe chair near " + near); return; }
            Sit(who, s_Chairs[best].p, s_Chairs[best].yaw, V(0, 0.475f, -0.06f), what);
        }
        void Chat(string who, Vector3 at, float yaw, string what)
        {
            var h = Put(Who(who), Next(), at, yaw, 1.1f);
            h.gameObject.AddComponent<Town12Chatter>();
            chatters++; log.Add(h.name + ":" + what);
        }
        List<Vector3> Curve(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int n, float y) { var r = new List<Vector3>(); for (int i = 0; i <= n; i++) { var q = Bez(a, b, c, d, i / (float)n); q.y = y; r.Add(q); } return r; }
        List<Vector3> Arc(Vector3 c, float rad, float a0, float a1, int n, float y) { var r = new List<Vector3>(); for (int i = 0; i <= n; i++) { float a = Mathf.Lerp(a0, a1, i / (float)n) * Mathf.Deg2Rad; r.Add(V(c.x + Mathf.Cos(a) * rad, y, c.z + Mathf.Sin(a) * rad)); } return r; }
        List<Vector3> Line(float y, params Vector2[] pts) { return pts.Select(q => V(q.x, y, q.y)).ToList(); }

        // the Star and her dog on the pale walk in the foreground (HUB12's wiring replaces these two)
        Put(star, "Star", V(-1f, Kerb, WalkZ - 1.2f), 70f, 1.1f);
        Put(dog, "Dog", V(-2.6f, Kerb, WalkZ - 0.9f), 75f, 1.3f);

        // ---- the park: round the fountain (one pushing a stroller), the north gate to the gazebo, a jogger, round the pond, the dog run, a swing
        Vector3 fountain = V(-22f, 0, -6f), gazebo = V(-39f, 0, 1f);
        const float py = 0.05f;
        var ring = Arc(fountain, 4f, 0f, 360f, 36, py); ring.RemoveAt(ring.Count - 1);
        var stroller = Walk("Folk12_Mom", ring, true, 0.85f, 0f, 3f, "stroller round the fountain");
        var push = stroller.gameObject.AddComponent<Town12Pose>();
        push.mode = Town12Pose.Mode.Push; push.gripL = V(-0.19f, 0.93f, 0.42f); push.gripR = V(0.19f, 0.93f, 0.42f); push.lean = 6f;
        Prop("Stroller", stroller.transform, g => StrollerAt(g));
        var ringBack = new List<Vector3>(ring); ringBack.Reverse();
        Walk("Folk12_Grandpa", ringBack, true, 0.75f, 0f, 12f, "round the fountain");
        var toGazebo = Curve(V(-24f, 0, ParkZ1 + 0.5f), V(-24f, 0, 3f), V(-21f, 0, 0f), fountain + V(0, 0, 3.4f), 14, py);
        toGazebo.AddRange(Arc(fountain, 3.6f, 92f, 170f, 8, py).Skip(1));
        toGazebo.AddRange(Curve(fountain + V(-3.2f, 0, 0.4f), V(-28f, 0, -3f), V(-33f, 0, -1f), gazebo + V(3.4f, 0, -0.8f), 14, py).Skip(1));
        Walk("Folk12_Dad", toGazebo, false, 1.05f, 2f, 6f, "north gate to the gazebo");
        var jog = Curve(V(ParkX1 - 0.4f, 0, -15f), V(-10f, 0, -15f), V(-14f, 0, -9f), fountain + V(3.6f, 0, -0.7f), 12, py);
        jog.AddRange(Arc(fountain, 3.7f, -11f, 170f, 18, py).Skip(1));
        jog.AddRange(Curve(fountain + V(-3.2f, 0, 0.4f), V(-28f, 0, -3f), V(-33f, 0, -1f), gazebo + V(3.4f, 0, -0.8f), 14, py).Skip(1));
        var jogger = Walk("Crew12_Mint", jog, false, 2.5f, 0.6f, 10f, "jogger, east gate to the gazebo");
        jogger.animSpeed = 4.2f; jogger.clipSpeed = 2.6f;
        Walk("Folk12_Grandma", Curve(gazebo + V(0, 0, -3.6f), V(-41f, 0, -8f), V(-40f, 0, -20.5f), V(-28f, 0, -20.4f), 16, py), false, 0.7f, 3f, 4f, "round the pond");
        // the dog run: a walker and her dog on a loop inside the fence, a second dog dashing, the owner of both on the bench
        float ry = 0.06f;
        var runLoop = Line(ry, new Vector2(-17f, -19.5f), new Vector2(-14f, -21f), new Vector2(-10.5f, -21.2f), new Vector2(-8.2f, -20.2f), new Vector2(-8.2f, -18.2f),
            new Vector2(-9.9f, -17.2f), new Vector2(-9.9f, -13.2f), new Vector2(-11.5f, -12.1f), new Vector2(-16.5f, -12.8f), new Vector2(-17.2f, -16f));
        Walk("Folk12_Boy", runLoop, true, 0.95f, 0f, 0f, "dog walker in the dog run");
        var d1 = Put(dog, "RunDog_1", runLoop[0], 0f, 1.3f).gameObject.AddComponent<Town12Walker>();
        d1.path = runLoop.ToArray(); d1.loop = true; d1.speed = 0.95f; d1.startAt = 1.4f; d1.lateral = -0.7f; d1.noseYaw = 180f; d1.animSpeed = 0f;
        var d2 = Put(dog, "RunDog_2", V(-15.8f, ry, -17.2f), 0f, 1.3f).gameObject.AddComponent<Town12Walker>();
        d2.path = new[] { V(-15.8f, ry, -17.2f), V(-12.6f, ry, -16.2f), V(-10.6f, ry, -16.6f) }; d2.loop = false; d2.speed = 2.4f; d2.pause = 1.5f; d2.noseYaw = 180f; d2.animSpeed = 0f;
        OnBench("Folk12_Grandpa", V(-8.6f, 0, -16f), 0.3f, "watching the dogs");
        // the swing: a child on the second seat, swinging; a parent watching
        {
            var h = Node(Next(), t);
            h.position = V(-19f + 0.8f, 0.06f + 2.6f, 3.8f);
            var pivot = Node("SwingPivot", h);
            var seat = Node("SwingSeat", pivot); seat.localPosition = V(0, -1.97f, 0);
            Prop("Swing", seat, g =>
            {
                foreach (float dx in new[] { -0.25f, 0.25f }) Rod(g[mSteel], V(dx, 0.03f, 0), V(dx, 1.97f, 0), 0.025f, 1);
                Bx(g[cYellow], Matrix4x4.identity, V(0, 0, 0), V(0.6f, 0.06f, 0.26f), 0.03f);
            });
            var under = Node("SeatBase", seat); under.localPosition = V(0, -0.45f, 0);
            Body(Who("Folk12_Kid"), under);
            var ps = under.gameObject.AddComponent<Town12Pose>();
            ps.mode = Town12Pose.Mode.Swing; ps.seat = V(0, 0.48f, -0.02f); ps.gripL = V(-0.24f, 0.98f, 0f); ps.gripR = V(0.24f, 0.98f, 0f);
            var sw = h.gameObject.AddComponent<Town12Swing>(); sw.pivot = pivot; sw.length = 1.97f; sw.amplitude = 26f; sw.phase = 0.2f;
            log.Add(h.name + ":on the swing");
        }
        Chat("Folk12_Mom", V(-17.2f, 0.06f, 6.3f), 235f, "watching the swing");

        // ---- benches round the town: someone on most of them
        OnBench("Folk12_Grandma", V(-22f, 0, -11.4f), -0.42f, "park bench, a pair");
        OnBench("Folk12_Grandpa", V(-22f, 0, -11.4f), 0.42f, "park bench, a pair");
        OnBench("Crew12_Yellow", V(-26.2f, 0, -0.6f), 0.2f, "park bench");
        OnBench("Folk12_Dad", V(-36f, 0, -4.4f), -0.3f, "park bench by the pond");
        OnBench("Crew12_Orange", V(-12f, Kerb, StreetN + 1f), 0.35f, "street bench");
        OnBench("Folk12_Mom", V(27f, 0, -2.2f), -0.3f, "plaza bench");
        OnBench("Folk12_Grandpa", V(-7.5f, Kerb, WalkZ - 2.55f), 0.3f, "bench on the foreground walk");
        OnBench("Crew12_Mint", V(22.5f, Kerb, WalkZ - 2.55f), -0.35f, "bench on the foreground walk");
        // waiting for the bus: one on the shelter's bench, two standing
        Sit("Folk12_Grandma", V(26f - 0.6f, 0, 7.6f - 0.35f), 0f, V(0, 0.515f, -0.03f), "waiting at the bus stop");
        Chat("Crew12_Yellow", V(24.2f, 0, 6.2f), 25f, "waiting at the bus stop");
        Chat("Folk12_Kid", V(27.7f, 0, 6.3f), -25f, "waiting at the bus stop");

        // ---- cafes: people at the tables
        OnChair("Folk12_Mom", V(30.7f, 0, -6f), "plaza cafe");
        OnChair("Crew12_Orange", V(34.9f, 0, -7.3f), "plaza cafe");
        OnChair("Folk12_Grandpa", V(31.9f, 0, -11.7f), "plaza cafe");
        OnChair("Folk12_Dad", V(10.8f, 0, -22.4f), "corner cafe");
        OnChair("Crew12_Yellow", V(15.2f, 0, -19.7f), "corner cafe");
        OnChair("Folk12_Grandma", V(-7.3f, Kerb, RowZ - 2.2f), "street cafe");
        // a waiter between the plaza cafe's tables
        Walk("Folk12_Dad", Line(0f, new Vector2(33.0f, -5f), new Vector2(33.0f, -24.5f)), false, 0.9f, 2.5f, 3f, "waiter");

        // ---- market stalls: someone behind every counter, two customers
        for (int i = 0; i < s_Stalls.Count; i++)
        {
            var st = s_Stalls[i]; var q = Quaternion.Euler(0, st.yaw, 0);
            Chat(new[] { "Folk12_Dad", "Folk12_Grandma", "Crew12_Orange", "Folk12_Mom" }[i % 4], st.p + q * V(0, 0, 0.35f), st.yaw + 180f, "stallholder");
            if (i % 2 == 0) Chat(new[] { "Folk12_Boy", "Crew12_Mint" }[(i / 2) % 2], st.p + q * V(0.4f, 0, -1.8f), st.yaw, "customer at a stall");
        }

        // ---- walking: the north sidewalk, the park-side sidewalk, the plaza, the curved street's walk, the foreground walk, the zebra
        Walk("Folk12_Dad", Line(Kerb, new Vector2(-44f, StreetN + 2f), new Vector2(-12f, StreetN + 2f)), false, 1.2f, 1f, 5f, "north sidewalk");
        Walk("Crew12_Orange", Line(Kerb, new Vector2(24f, StreetN + 2f), new Vector2(-24f, StreetN + 2f)), false, 1.0f, 1f, 18f, "north sidewalk");
        Walk("Folk12_Kid", Line(Kerb, new Vector2(2f, StreetN + 2f), new Vector2(42f, StreetN + 2f)), false, 1.25f, 1f, 9f, "north sidewalk");
        Walk("Crew12_Yellow", Line(Kerb, new Vector2(-46f, StreetS - 0.15f), new Vector2(-21.5f, StreetS - 0.15f)), false, 1.1f, 1f, 7f, "park-side sidewalk");
        Walk("Folk12_Grandma", Line(0f, new Vector2(27.3f, -24f), new Vector2(27.3f, -3f)), false, 0.9f, 1.5f, 4f, "across the plaza");
        var curveWalk = Offset(s_Curve, -4.6f).Where(q => q.z < StreetS - 0.6f).Select(q => V(q.x, Kerb, q.z)).ToList();
        Walk("Crew12_Orange", curveWalk, false, 1.1f, 1f, 12f, "the curved street's walk");
        Walk("Folk12_Grandpa", Line(Kerb, new Vector2(-52f, WalkZ - 1.4f), new Vector2(-6f, WalkZ - 1.4f)), false, 1.0f, 1.5f, 20f, "foreground walk");
        Walk("Crew12_Mint", Line(Kerb, new Vector2(50f, WalkZ - 1.4f), new Vector2(4f, WalkZ - 1.4f)), false, 1.2f, 1.5f, 8f, "foreground walk");
        Vector3 zc = Bez(V(3f, 0, WalkZ - 1f), V(3f, 0, -12f), V(8f, 0, 1f), V(21f, 0, StreetS + 0.2f), 0.06f);
        Walk("Folk12_Boy", Line(0.01f, new Vector2(zc.x - 3.4f, zc.z), new Vector2(zc.x + 3.6f, zc.z)), false, 1.1f, 3f, 2f, "across the zebra");

        // ---- cyclists: two on the main street (east in the south lane, back in the north lane, clear of the bus), one up and down the curved street
        var lane = Line(0f, new Vector2(-62f, 11.0f), new Vector2(62f, 11.0f), new Vector2(63.6f, 12.7f), new Vector2(62f, 14.45f), new Vector2(-62f, 14.45f), new Vector2(-63.6f, 12.7f));
        void Cyclist(string who, IList<Vector3> path, bool loop, float speed, float startAt, Material frame, string what)
        {
            var w = Walk(who, path, loop, speed, loop ? 0f : 1.2f, startAt, what);
            w.animSpeed = 0f;   // the legs pedal (Town12Pose), the walk clip stays off
            var ps = w.gameObject.AddComponent<Town12Pose>();
            ps.mode = Town12Pose.Mode.Ride; ps.seat = V(0, 0.885f, -0.2f); ps.gripL = V(-0.23f, 0.95f, 0.4f); ps.gripR = V(0.23f, 0.95f, 0.4f); ps.lean = 14f;
            Prop("Bike", w.transform, g => Bike(g, Vector3.zero, 0f, frame));
            var blob = w.transform.Find("ContactShadow12"); if (blob != null) blob.localScale = V(0.8f, 1f, 1.8f);
            walkers--; riders++;
        }
        Cyclist("Folk12_Dad", lane, true, 4.2f, 0f, cBlue, "cyclist, main street");
        Cyclist("Crew12_Orange", lane, true, 3.8f, 140f, cRed, "cyclist, main street");
        var curveLane = Offset(s_Curve, 1.4f).Where((q, i) => i >= 8).Select(q => V(q.x, 0f, q.z)).ToList();
        Cyclist("Crew12_Yellow", curveLane, false, 3.4f, 6f, cMint, "cyclist, curved street");

        // 12.2: the people are saved switched off and woken by Town12People (bodies queue their builds and share one mesh per look)
        for (int i = 0; i < t.childCount; i++) t.GetChild(i).gameObject.SetActive(false);
        t.gameObject.AddComponent<Town12People>().root = t;
        Debug.Log("WT_TOWN12_PEOPLE_PLAN holders=" + t.childCount + " townspeople=" + count + " walkers=" + walkers + " sitters=" + sitters + " riders=" + riders + " chatters=" + chatters
            + " benches=" + s_Benches.Count + " chairs=" + s_Chairs.Count + " stalls=" + s_Stalls.Count + " | " + string.Join(", ", log));
    }

    /// <summary>12.2 (TOWN12d): a pram built in code in its pusher's frame (the pusher at the origin facing +z): four spoked wheels, a navy body, a hood, a handle at the hands.</summary>
    static void StrollerAt(Group g)
    {
        var m = Matrix4x4.identity;
        foreach (float z in new[] { 0.55f, 1.05f })
            foreach (float x in new[] { -0.22f, 0.22f })
            {
                g[cTyre].Lathe(At(m, V(x, 0.12f, z), V(0, 0, 90)), Torus(0.1f, 0.025f, 8), 14);
                g[mSteel].Lathe(At(m, V(x, 0.12f, z), V(0, 0, 90)), Cyl(0.03f, 0.04f, -0.02f), 6);
            }
        Rod(g[mSteel], V(-0.22f, 0.12f, 0.55f), V(-0.22f, 0.12f, 1.05f), 0.02f); Rod(g[mSteel], V(0.22f, 0.12f, 0.55f), V(0.22f, 0.12f, 1.05f), 0.02f);
        Rod(g[mSteel], V(-0.2f, 0.12f, 0.6f), V(-0.17f, 0.42f, 0.7f), 0.02f); Rod(g[mSteel], V(0.2f, 0.12f, 0.6f), V(0.17f, 0.42f, 0.7f), 0.02f);
        Rod(g[mSteel], V(-0.2f, 0.12f, 1.0f), V(-0.17f, 0.42f, 0.95f), 0.02f); Rod(g[mSteel], V(0.2f, 0.12f, 1.0f), V(0.17f, 0.42f, 0.95f), 0.02f);
        Bx(g[cNavy], m, V(0, 0.55f, 0.82f), V(0.42f, 0.3f, 0.62f), 0.12f, 3);
        Bx(g[cWhite], m, V(0, 0.71f, 0.9f), V(0.36f, 0.04f, 0.42f), 0.02f);
        BxR(g[cNavy], m, V(0, 0.78f, 0.6f), V(-28f, 0, 0), V(0.44f, 0.36f, 0.3f), 0.14f, 3);
        Rod(g[mSteel], V(-0.18f, 0.6f, 0.56f), V(-0.19f, 0.93f, 0.4f), 0.022f); Rod(g[mSteel], V(0.18f, 0.6f, 0.56f), V(0.19f, 0.93f, 0.4f), 0.022f);
        Rod(g[cBlack], V(-0.21f, 0.93f, 0.4f), V(0.21f, 0.93f, 0.4f), 0.035f);
    }

    // ---------- light ----------

    /// <summary>
    /// 12.2 (TOWN12c): round 4 rendered no sun shadows at all (lamps, trees, a test cube: none, in the Editor and in the build). Turning off the casters
    /// wider than 60 m brought them back (the hill sheet, which runs under the whole town, and the other wide backdrop meshes). Those groups now cast no
    /// shadows, the south row is split into 60 m pieces, and this check turns off and logs any caster still wider than 150 m (the town groups, up to 130 m, keep casting).
    /// </summary>
    /// <summary>
    /// 12.2 (TOWN12e): how often the follow camera loses her, measured on the town itself. Every 1 m cell she can walk to (Hub12's walk mask, if it
    /// is there) is looked at from HUB12's default camera (14 m up, 18.4 degrees down, 42.1 m behind, looking north): she counts as hidden when both
    /// the line to her chest and the line to her head are blocked (the last 1.2 m ignored, as FollowCamera does). Reported twice: with nothing faded,
    /// and with every Fade12_ object faded (the follow camera's occluder fade on those only), plus what blocks her most in each case. Temporary
    /// mesh colliders, removed again; the saved scene is not touched.
    /// </summary>
    static void OcclusionReport()
    {
        const string maskPath = "Assets/World/Hub12/Hub12_walk.bytes";
        var ta = AssetDatabase.LoadAssetAtPath<TextAsset>(maskPath);
        const int W = 480, H = 272; const float X0 = -64f, Z0 = -40f, Cell = 0.25f;
        if (ta == null || ta.bytes.Length < W * H * 2) { Debug.Log("WT_TOWN12_OCCLUDE skipped (no walk mask at " + maskPath + ")"); return; }
        byte[] b = ta.bytes;
        var added = new List<MeshCollider>();
        int fadeObjects = 0;
        foreach (var mf in UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            var mr = mf.GetComponent<MeshRenderer>();
            if (mr == null || !mr.enabled || mf.sharedMesh == null || mr.shadowCastingMode == ShadowCastingMode.ShadowsOnly) continue;
            if (mf.GetComponent<Collider>() != null) continue;
            var mc = mf.gameObject.AddComponent<MeshCollider>(); mc.sharedMesh = mf.sharedMesh; added.Add(mc);
            if (mf.name.StartsWith("Fade12_", StringComparison.Ordinal)) fadeObjects++;
        }
        Physics.SyncTransforms();
        Vector3 off = V(0, 14f, -14f / Mathf.Tan(18.4f * Mathf.Deg2Rad));
        var hits = new RaycastHit[128];
        var chest = new HashSet<string>(); var head = new HashSet<string>();
        var byAll = new Dictionary<string, int>(); var byLeft = new Dictionary<string, int>();
        int pts = 0, hidAll = 0, hidLeft = 0;
        void Blockers(Vector3 from, Vector3 to, HashSet<string> into)
        {
            into.Clear();
            Vector3 d = to - from; float len = d.magnitude;
            int n = Physics.RaycastNonAlloc(from, d / len, hits, len - 1.2f, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++) into.Add(hits[i].collider.name);
        }
        bool Fade(string nm) { return nm.StartsWith("Fade12_", StringComparison.Ordinal); }
        string Kind(string nm) { if (!Fade(nm)) return nm; int u = nm.LastIndexOf('_'); return u > 7 ? nm.Substring(0, u) + "_*" : nm; }
        for (int j = 0; j < H; j += 4)
            for (int i = 0; i < W; i += 4)
            {
                int k = i + j * W;
                if (b[k] < 30) continue;   // not hers, or closer than 0.3 m to a wall
                Vector3 her = V(X0 + (i + 0.5f) * Cell, b[W * H + k] * 0.01f - 0.5f, Z0 + (j + 0.5f) * Cell);
                Vector3 cam = her + off;
                pts++;
                Blockers(cam, her + Vector3.up * 1.0f, chest);
                Blockers(cam, her + Vector3.up * 1.7f, head);
                if (chest.Count > 0 && head.Count > 0)
                {
                    hidAll++;
                    foreach (var nm in head.Union(chest).Select(Kind).Distinct()) byAll[nm] = byAll.TryGetValue(nm, out int c0) ? c0 + 1 : 1;
                }
                if (chest.Any(nm => !Fade(nm)) && head.Any(nm => !Fade(nm)))
                {
                    hidLeft++;
                    foreach (var nm in head.Union(chest).Where(nm => !Fade(nm)).Distinct()) byLeft[nm] = byLeft.TryGetValue(nm, out int c1) ? c1 + 1 : 1;
                }
            }
        foreach (var mc in added) UnityEngine.Object.DestroyImmediate(mc);
        string Top(Dictionary<string, int> m) { return string.Join(", ", m.OrderByDescending(q => q.Value).Take(14).Select(q => q.Key + " " + q.Value)); }
        Debug.Log("WT_TOWN12_OCCLUDE points=" + pts + " fade12_objects=" + fadeObjects + " solo_trees=" + s_SoloTrees + " solo_houses=" + s_SoloHouses
            + " hidden_nofade=" + hidAll + " (" + (100f * hidAll / Mathf.Max(1, pts)).ToString("0.0") + "%) hidden_fade12=" + hidLeft + " (" + (100f * hidLeft / Mathf.Max(1, pts)).ToString("0.0") + "%)");
        Debug.Log("WT_TOWN12_OCCLUDE_TOP nofade: " + Top(byAll));
        Debug.Log("WT_TOWN12_OCCLUDE_TOP fade12: " + Top(byLeft));
    }

    static void WideCastersOff()
    {
        var names = new List<string>(); var wide = new List<string>();
        int casters = 0;
        foreach (var r in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (r.shadowCastingMode == ShadowCastingMode.Off) continue;
            Vector3 sz = r.bounds.size;
            if (sz.x > 150f || sz.z > 150f) { r.shadowCastingMode = ShadowCastingMode.Off; names.Add(r.name); continue; }
            casters++;
            if (sz.x > 60f || sz.z > 60f) wide.Add(r.name + " " + sz.x.ToString("0") + "x" + sz.z.ToString("0"));
        }
        Debug.Log("WT_TOWN12_SHADOWS casters=" + casters + " over150_turned_off=" + names.Count + (names.Count > 0 ? " (" + string.Join(", ", names.Take(30)) + ")" : "")
            + " casting_60_to_150=" + wide.Count + (wide.Count > 0 ? " (" + string.Join(", ", wide.Take(40)) + ")" : ""));
    }

    sealed class Rig
    {
        public Light sun, sunset, moon; public GameObject nightLights, pools; public ReflectionProbe probe; public Volume post;
        public VolumeProfile pDay, pSunset, pNight; public Town12Lighting comp;
    }

    static Rig MakeLighting()
    {
        var rig = new Rig();
        var lights = Node("Lighting12");
        // 12.2 (TOWN12c): golden late afternoon (advisor 01:30): 24 deg up, an orange-warm key, stronger, from the west (the left of the match view, a
        // little behind so the fronts keep their warm light); shadow strength 0.95 and a lower sky fill (ambient 0.8) so the shadows read; its shadows
        // now render (the hill sheet under the town no longer casts), long and soft, filled by the blue sky so they read cooler
        rig.sun = Dir("SunDay", lights, new Color(1f, 0.7f, 0.42f), 3.2f, new Vector3(24f, 68f, 0f), 0.95f);
        // 12.2 (TOWN12d): golden hour as a BRIGHT warm late afternoon (r5 read as a brown dusk): the sun 17 deg up from the west-south-west, warm but not
        // orange, strong; shadows 0.8 so the bluish sky fill shows in them
        rig.sunset = Dir("SunSunset", lights, new Color(1f, 0.8f, 0.58f), 3.0f, new Vector3(17f, 66f, 0f), 0.8f);
        rig.moon = Dir("Moon", lights, new Color(0.6f, 0.7f, 1f), 0.32f, new Vector3(42f, 205f, 0f), 0.7f);
        rig.sunset.gameObject.SetActive(false); rig.moon.gameObject.SetActive(false);
        rig.nightLights = Node("NightLights", lights).gameObject;
        foreach (var p in s_Lamps) Point(rig.nightLights.transform, p, new Color(1f, 0.72f, 0.42f), 12f, 10f);
        foreach (var p in s_Windows.Where(w => w.z < 30f && Mathf.Abs(w.x) < 56f).Where((w, i) => i % 4 == 0)) Point(rig.nightLights.transform, p, new Color(1f, 0.78f, 0.52f), 3f, 6f);
        for (int i = 0; i < s_Bulbs.Count; i += 6) Point(rig.nightLights.transform, s_Bulbs[i], new Color(1f, 0.8f, 0.5f), 2.5f, 6f);
        rig.nightLights.SetActive(false);
        rig.pools = Node("NightPools", lights).gameObject;
        if (mPool != null)
        {
            var pq = new RMB(); pq.Quad(Vector3.zero, 1f);
            var poolMesh = pq.SaveTo(MeshOut, "t12_pool_quad", false);
            foreach (var p in s_Lamps)
            {
                var g = new GameObject("Pool"); g.transform.SetParent(rig.pools.transform, false);
                g.transform.position = V(p.x, p.y - 3.65f, p.z); g.transform.localScale = V(7f, 1f, 7f);
                g.AddComponent<MeshFilter>().sharedMesh = poolMesh;
                var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mPool;
                r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            }
        }
        rig.pools.SetActive(false);
        // light probes: a 4 m grid over the town at two heights, a coarse one up the hill side
        var lpg = Node("LightProbes", lights).gameObject.AddComponent<LightProbeGroup>();
        var pts = new List<Vector3>();
        for (float x = -58f; x <= 58.01f; x += 4f)
            for (float z = -32f; z <= 20f; z += 4f)
                foreach (float y in new[] { 0.6f, 2.4f }) pts.Add(V(x, y + (z > StreetN || z < WalkZ ? Kerb : 0f), z));
        for (float x = -40f; x <= 40.01f; x += 10f) pts.Add(V(x, 12f, 18f));
        lpg.probePositions = pts.ToArray();
        var rp = Node("ReflectionProbe", lights).gameObject.AddComponent<ReflectionProbe>();
        rp.transform.position = V(0, 3f, 0f);
        rp.mode = ReflectionProbeMode.Baked; rp.size = V(140f, 40f, 90f); rp.resolution = 128; rp.hdr = true; rp.boxProjection = false; rp.importance = 1;
        rig.probe = rp;
        rig.pDay = Profile("Town12_Day", 0);
        rig.pSunset = Profile("Town12_Sunset", 1);
        rig.pNight = Profile("Town12_Night", 2);
        rig.post = Node("Post Volume").gameObject.AddComponent<Volume>();
        rig.post.isGlobal = true; rig.post.priority = 10f; rig.post.sharedProfile = rig.pDay;
        RenderSettings.skybox = mSkyDay;
        RenderSettings.ambientMode = AmbientMode.Skybox; RenderSettings.ambientIntensity = 0.8f;
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox; RenderSettings.defaultReflectionResolution = 128; RenderSettings.reflectionIntensity = 1f;
        // 12.2 (TOWN12c): a warm haze for aerial perspective (the hill and the far rows soften and warm with distance). Linear fog: the scratch build keeps
        // its variants (lead OK, 2026-11-30); the live GraphicsSettings strips every fog variant, so going live needs that setting (lead decision).
        // 12.2 (TOWN12d): the haze starts a little nearer and is paler and cooler, so the hill sits back (lighter, cooler, less saturated with distance)
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogColor = Hex(FogDay); RenderSettings.fogStartDistance = 50f; RenderSettings.fogEndDistance = 360f;   // 12.3 (HILL12, advisor 07:20 "haze"): was 60..430
        RenderSettings.sun = rig.sun;
        var comp = Node("Town12").gameObject.AddComponent<Town12Lighting>();
        comp.probe = rp; comp.post = rig.post; comp.materials = s_Sets.ToArray();
        comp.times = new[]
        {
            new Town12Lighting.TimeSet { name = "day", sky = mSkyDay, key = rig.sun, post = rig.pDay, lit = false, fog = Hex(FogDay) },
            new Town12Lighting.TimeSet { name = "sunset", sky = mSkySunset, key = rig.sunset, post = rig.pSunset, lit = false, fog = Hex(FogGolden) },   // 12.2 (TOWN12d): daylight: lamps and windows not lit
            new Town12Lighting.TimeSet { name = "night", sky = mSkyNight, key = rig.moon, post = rig.pNight, lit = true, only = new[] { rig.pools }, fog = Hex("#1c2440") },
        };
        rig.comp = comp;
        return rig;
    }

    const string FogDay = "#e9ebe3", FogGolden = "#efdcc4";   // 12.2 (TOWN12d): day haze pale and cool; golden haze a light warm glow

    static Light Dir(string name, Transform parent, Color c, float intensity, Vector3 euler, float shadowStrength)
    {
        var g = new GameObject(name); g.transform.SetParent(parent, false);
        g.transform.rotation = Quaternion.Euler(euler);
        var l = g.AddComponent<Light>();
        l.type = LightType.Directional; l.color = c; l.intensity = intensity;
        l.shadows = LightShadows.Soft; l.shadowStrength = shadowStrength; l.shadowBias = 0.05f; l.shadowNormalBias = 0.4f;
        l.lightmapBakeType = LightmapBakeType.Mixed; l.bounceIntensity = 1f;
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
        l.lightmapBakeType = LightmapBakeType.Baked; l.shadows = LightShadows.Soft; l.shadowRadius = 0.12f; l.bounceIntensity = 1f;
    }

    static VolumeProfile Profile(string name, int kind)
    {
        string path = SetOut + "/" + name + ".asset";
        AssetDatabase.DeleteAsset(path);
        var p = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(p, path);
        bool night = kind == 2, sunset = kind == 1;
        var tone = p.Add<Tonemapping>(); tone.mode.Override(TonemappingMode.ACES);
        var bloom = p.Add<Bloom>();
        bloom.threshold.Override(night ? 0.85f : 0.92f); bloom.intensity.Override(night ? 0.85f : sunset ? 0.55f : 0.45f);
        bloom.scatter.Override(night ? 0.72f : 0.7f); bloom.tint.Override(new Color(1f, 0.9f, 0.82f)); bloom.highQualityFiltering.Override(false);
        var grade = p.Add<ColorAdjustments>();
        // 12.2 (TOWN12c): day and sunset softer (less contrast and saturation) and warmer; greens calmed and nudged toward yellow by curves
        // 12.2 (TOWN12d): golden brighter (exposure +0.55), softer contrast, white balance less orange (warm, not brown)
        grade.postExposure.Override(night ? 0.45f : sunset ? 0.55f : 0.3f); grade.contrast.Override(night ? 14f : sunset ? 5f : 8f); grade.saturation.Override(night ? 16f : sunset ? 8f : 10f);
        var wb = p.Add<WhiteBalance>(); wb.temperature.Override(night ? -10f : sunset ? 14f : 22f); wb.tint.Override(night ? 4f : sunset ? 2f : 4f);
        if (!night)
        {
            var curves = p.Add<ColorCurves>();
            curves.hueVsSat.Override(new TextureCurve(new[] { new Keyframe(0.12f, 0.5f), new Keyframe(0.24f, 0.44f), new Keyframe(0.33f, 0.4f), new Keyframe(0.45f, 0.44f), new Keyframe(0.55f, 0.5f) }, 0.5f, true, new Vector2(0f, 1f)));
            curves.hueVsHue.Override(new TextureCurve(new[] { new Keyframe(0.16f, 0.5f), new Keyframe(0.3f, 0.475f), new Keyframe(0.42f, 0.5f) }, 0.5f, true, new Vector2(0f, 1f)));
        }
        var smh = p.Add<ShadowsMidtonesHighlights>();
        smh.shadows.Override(night ? new Vector4(0.85f, 0.9f, 1.2f, 0f) : sunset ? new Vector4(0.86f, 0.95f, 1.22f, 0.08f) : new Vector4(0.84f, 0.92f, 1.2f, 0f));   // cooler, bluer shadows (golden: lifted a little)
        smh.highlights.Override(night ? new Vector4(1.08f, 1.0f, 0.92f, 0f) : new Vector4(1.12f, 1.0f, 0.84f, 0f));   // golden highlights
        var vig = p.Add<Vignette>(); vig.intensity.Override(night ? 0.26f : 0.14f); vig.smoothness.Override(0.45f);
        foreach (var c in p.components) AssetDatabase.AddObjectToAsset(c, p);
        EditorUtility.SetDirty(p);
        return p;
    }

    // ---------- the camera and its postcard views ----------

    static readonly (string name, Vector3 pos, Vector3 euler, float fov, float shadow)[] Poses =
    {
        ("match_day", V(-8f, 14f, -42f), V(18.4f, -4f, 0f), 56f, 100f),   // 12.2 (TOWN12c): lower and closer; also the default neighbourhood camera
        ("aerial_day", V(-42f, 50f, -76f), V(30f, 31f, 0f), 50f, 170f),
        ("aerial_night", V(-42f, 50f, -76f), V(30f, 31f, 0f), 50f, 170f),
        ("street_day", V(-44f, 1.7f, 12.4f), V(4f, 96f, 0f), 52f, 70f),
        ("street_sunset", V(40f, 1.65f, 17.6f), V(3f, 264f, 0f), 54f, 70f),   // 12.2 (TOWN12c): on the shop sidewalk, along the fronts
        ("park_day", V(-24.5f, 3.0f, 14.5f), V(12f, 182f, 0f), 55f, 60f),
        ("park_night", V(-24.5f, 3.0f, 14.5f), V(12f, 182f, 0f), 55f, 60f),
        ("plaza_day", V(10f, 6.5f, -31f), V(12f, 20f, 0f), 54f, 80f),
        ("star_day", V(1.26f, 1.6f, -27.38f), V(10f, 250f, 0f), 40f, 40f),   // 12.2 (POLISH12): the stand-in Star on the foreground walk, face on (her new-save hair in the town's light)
    };

    static void MakeCamera(Rig rig)
    {
        var go = new GameObject("Main Camera") { tag = "MainCamera" };
        var cam = go.AddComponent<Camera>();
        cam.fieldOfView = Poses[0].fov; cam.nearClipPlane = 0.3f; cam.farClipPlane = 900f; cam.clearFlags = CameraClearFlags.Skybox;
        go.transform.SetPositionAndRotation(Poses[0].pos, Quaternion.Euler(Poses[0].euler));
        var data = go.GetComponent<UniversalAdditionalCameraData>();
        if (data == null) data = go.AddComponent<UniversalAdditionalCameraData>();
        data.renderPostProcessing = true; data.antialiasing = AntialiasingMode.None; data.renderShadows = true;
        go.AddComponent<AudioListener>();
        Node("Town12Mem").gameObject.AddComponent<Town12Memory>();   // 12.2: logs what fills the heap (WT_TOWN12_MEM)
        var shots = Node("Town12Shots").gameObject.AddComponent<Town12Shots>();
        shots.cam = cam; shots.lighting = rig.comp;
        shots.poses = Poses.Select(p => new Town12Shots.Pose { name = p.name, pos = p.pos, euler = p.euler, fov = p.fov, shadow = p.shadow }).ToArray();
    }

    // ---------- bakes: night and sunset are copied out, then day becomes the scene's own ----------

    static LightingSettings Settings()
    {
        string path = LightOut + "/Town12.lighting";
        var s = AssetDatabase.LoadAssetAtPath<LightingSettings>(path);
        if (s == null) { s = new LightingSettings { name = "Town12" }; AssetDatabase.CreateAsset(s, path); }
        s.bakedGI = true; s.realtimeGI = false;
        s.mixedBakeMode = MixedLightingMode.IndirectOnly;
        s.lightmapper = Arg("-cpuBake") != null ? LightingSettings.Lightmapper.ProgressiveCPU : LightingSettings.Lightmapper.ProgressiveGPU;
        s.lightmapResolution = float.Parse(Arg("-lmRes") ?? "4", System.Globalization.CultureInfo.InvariantCulture);
        s.lightmapPadding = 4; s.lightmapMaxSize = 512;
        s.directionalityMode = LightmapsMode.NonDirectional;
        s.lightmapCompression = LightmapCompression.NormalQuality;
        s.ao = true; s.aoMaxDistance = 2.0f; s.aoExponentIndirect = 1.8f; s.aoExponentDirect = 0f;   // 12.2 (TOWN12c): darker corners
        s.maxBounces = 2;
        s.directSampleCount = 32; s.indirectSampleCount = int.Parse(Arg("-lmSamples") ?? "256"); s.environmentSampleCount = 256;
        s.filteringMode = LightingSettings.FilterMode.Auto;
        EditorUtility.SetDirty(s);
        return s;
    }

    static void SetTime(Rig rig, int k)
    {
        bool lit = k == 2;   // 12.2 (TOWN12d): golden is daylight
        RenderSettings.ambientIntensity = k == 1 ? 1.1f : 0.8f;   // golden: a stronger sky fill, so its long shadows stay light and bluish (copied into its set)
        foreach (var r in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var m = r.sharedMaterials; bool changed = false;
            for (int i = 0; i < m.Length; i++)
            {
                if (m[i] == null) continue;
                foreach (var s in s_Sets)
                {
                    if (s.nightPretty == null) continue;
                    if (lit && m[i] == s.dayPretty) { m[i] = s.nightPretty; changed = true; break; }
                    if (!lit && m[i] == s.nightPretty) { m[i] = s.dayPretty; changed = true; break; }
                }
            }
            if (changed) r.sharedMaterials = m;
        }
        rig.sun.gameObject.SetActive(k == 0); rig.sunset.gameObject.SetActive(k == 1); rig.moon.gameObject.SetActive(k == 2);
        rig.nightLights.SetActive(k == 2);
        rig.pools.SetActive(false);
        RenderSettings.sun = k == 0 ? rig.sun : k == 1 ? rig.sunset : rig.moon;
        RenderSettings.skybox = k == 0 ? mSkyDay : k == 1 ? mSkySunset : mSkyNight;
        rig.post.sharedProfile = k == 0 ? rig.pDay : k == 1 ? rig.pSunset : rig.pNight;
        RenderSettings.fogColor = k == 0 ? Hex(FogDay) : k == 1 ? Hex(FogGolden) : Hex("#1c2440");
    }

    static void BakeAll(Rig rig)
    {
        Lightmapping.lightingSettings = Settings();
        foreach (int k in new[] { 2, 1 })
        {
            string label = k == 2 ? "night" : "sunset";
            var t0 = DateTime.Now;
            SetTime(rig, k);
            if (!Lightmapping.Bake()) throw new Exception(label + " bake failed");
            string nd = LightOut + "/" + label;
            if (AssetDatabase.IsValidFolder(nd)) AssetDatabase.DeleteAsset(nd);
            Folder(nd);
            var data = ScriptableObject.CreateInstance<Slice12NightData>();
            var maps = new List<Texture2D>();
            for (int i = 0; i < LightmapSettings.lightmaps.Length; i++)
            {
                string src = AssetDatabase.GetAssetPath(LightmapSettings.lightmaps[i].lightmapColor);
                string dst = nd + "/" + label + "_lightmap_" + i + Path.GetExtension(src);
                if (!AssetDatabase.CopyAsset(src, dst)) throw new Exception("copy " + src);
                maps.Add(AssetDatabase.LoadAssetAtPath<Texture2D>(dst));
            }
            data.lightmaps = maps.ToArray();
            var lp = LightmapSettings.lightProbes;
            if (lp != null)
            {
                var sh = lp.bakedProbes;
                data.probeCount = sh.Length; data.probes = new float[sh.Length * 27];
                for (int i = 0; i < sh.Length; i++) Slice12Lighting.ToFloats(sh[i], data.probes, i * 27);
            }
            data.ambient = new float[27];
            Slice12Lighting.ToFloats(RenderSettings.ambientProbe, data.ambient, 0);
            string rsrc = rig.probe.bakedTexture != null ? AssetDatabase.GetAssetPath(rig.probe.bakedTexture) : null;
            Cubemap reflect = null;
            if (!string.IsNullOrEmpty(rsrc)) { string rdst = nd + "/" + label + "_reflection" + Path.GetExtension(rsrc); if (AssetDatabase.CopyAsset(rsrc, rdst)) reflect = AssetDatabase.LoadAssetAtPath<Cubemap>(rdst); }
            AssetDatabase.CreateAsset(data, nd + "/Town12_" + label + ".asset");
            rig.comp.times[k].data = data; rig.comp.times[k].reflect = reflect;
            Debug.Log("WT_TOWN12 " + label + " bake " + (DateTime.Now - t0).TotalSeconds.ToString("0") + " s, lightmaps " + LightmapSettings.lightmaps.Length
                + " size " + (LightmapSettings.lightmaps.Length > 0 && LightmapSettings.lightmaps[0].lightmapColor != null ? LightmapSettings.lightmaps[0].lightmapColor.width : 0) + ", probes " + data.probeCount);
        }
        var t1 = DateTime.Now;
        SetTime(rig, 0);
        if (!Lightmapping.Bake()) throw new Exception("day bake failed");
        Debug.Log("WT_TOWN12 day bake " + (DateTime.Now - t1).TotalSeconds.ToString("0") + " s, lightmaps " + LightmapSettings.lightmaps.Length);
        EditorUtility.SetDirty(rig.comp);
        AssetDatabase.SaveAssets();
    }

    /// <summary>
    /// 12.2 (TOWN12b): every saved town mesh becomes non-readable (no code reads them at run time, so the player frees the CPU copy once the GPU has it)
    /// and compressed in the build (quantised positions, normals and UVs: a smaller download; the player unpacks them on load). The wide ground, hill
    /// and walk meshes keep finer positions (Low), the rest Medium. Runs after the bakes, which read the meshes in the Editor.
    /// </summary>
    static void FinishMeshes()
    {
        int n = 0, low = 0, plain = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:Mesh", new[] { MeshOut }))
        {
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(AssetDatabase.GUIDToAssetPath(guid));
            if (mesh == null) continue;
            if (s_NoTangents.Contains(mesh.name) && mesh.tangents.Length > 0) { mesh.tangents = null; plain++; }
            var so = new SerializedObject(mesh);
            so.FindProperty("m_IsReadable").boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();
            bool wide = mesh.bounds.size.x > 60f || mesh.bounds.size.z > 60f;
            MeshUtility.SetMeshCompression(mesh, wide ? ModelImporterMeshCompression.Low : ModelImporterMeshCompression.Medium);
            if (wide) low++;
            EditorUtility.SetDirty(mesh);
            n++;
        }
        AssetDatabase.SaveAssets();
        Debug.Log("WT_TOWN12_MESHES nonreadable=" + n + " compressed_low=" + low + " compressed_medium=" + (n - low) + " tangents_dropped=" + plain);
    }

    static void SaveScene(Scene scene)
    {
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new Exception("could not save " + ScenePath);
        if (File.ReadAllText(ScenePath).Contains("--- !u!115 ")) throw new Exception(ScenePath + " has an embedded MonoScript");
    }

    // ---------- editor stills (framing checks only; the postcards come from the WebGL scratch build) ----------

    static void Shots()
    {
        string outDir = Arg("-previewOut") ?? "Temp/town12";
        Directory.CreateDirectory(outDir);
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var cam = Camera.main;
        var comp = UnityEngine.Object.FindFirstObjectByType<Town12Lighting>();
        int w = int.Parse(Arg("-previewW") ?? "1280"), h = w * 9 / 16;
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 2 };
        string only = Arg("-previewShots");
        // 12.3 (HILL12): extra views from the command line: -previewExtra "name:x:y:z:pitch:yaw:fov;..." (the game camera is y 6.5 and z - 15.3 of her, pitch 18, fov 45)
        var poses = new List<(string name, Vector3 pos, Vector3 euler, float fov, float shadow)>(Poses);
        string extra = Arg("-previewExtra");
        if (!string.IsNullOrEmpty(extra))
            foreach (string e in extra.Split(';'))
            {
                var f = e.Split(':'); if (f.Length < 7) continue;
                float N(int i) { return float.Parse(f[i], System.Globalization.CultureInfo.InvariantCulture); }
                poses.Add((f[0], V(N(1), N(2), N(3)), V(N(4), N(5), 0f), N(6), 100f));
            }
        foreach (var p in poses)
        {
            if (only != null && !only.Split(',').Any(n => p.name.StartsWith(n))) continue;
            if (p.name.Contains("night") || p.name.Contains("sunset")) continue;   // the editor shows the day bake only
            cam.transform.SetPositionAndRotation(p.pos, Quaternion.Euler(p.euler));
            cam.fieldOfView = p.fov; cam.targetTexture = rt; cam.Render();
            RenderTexture.active = rt;
            var t = new Texture2D(w, h, TextureFormat.RGB24, false);
            t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply();
            File.WriteAllBytes(Path.Combine(outDir, "t12_editor_" + p.name + ".png"), t.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(t);
            RenderTexture.active = null; cam.targetTexture = null;
        }
    }
}
