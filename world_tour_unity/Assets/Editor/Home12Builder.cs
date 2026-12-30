// Phase 12.4 (HOMEROOM): her home in the new animated-film look, as a NEW scene beside the old one:
//   Assets/World/Scenes/Home12.unity   (+ Assets/World/Scenes/Home12/ lightmaps)
// The old Home.unity and InteriorHomeBuilder are never opened or changed. Which one a build holds is the switch in BuildWebWorld (Home12Default, "off" for this
// stage; -home12 off|on|both|hub for one build); at run time Home12.SceneOf picks the scene and HomeStock looks for Resources/Furn12 pieces first.
//
//   Unity.exe -batchmode -projectPath world_tour_unity -buildTarget WebGL -executeMethod Home12Builder.CreateAll [-noBake] [-thenPreview] [-previewOut <dir>]
//   Unity.exe -batchmode -projectPath world_tour_unity -buildTarget WebGL -executeMethod Home12Builder.Preview [-previewOut <dir>]    (editor stills: day, night, empty)
//
// THE GAMEPLAY CONTRACT IS THE OLD HOME'S, to the centimetre (HomeGame, HomeRules and every test run unchanged): four rooms Space_0 (her room), Space_1 (den),
// Space_2 (studio), Space_3 (garden) each with a HomeSpace, a 24 x 24 grid of 0.5 m cells over x and z from -6 to 6 (inner faces of the back wall z = 6 and the side walls
// x = +-6, nothing on the south side), PlayerSpawn (0,0,-3), PlaceInfo (placeId coffee, interior home), DoorOut (room 0, mat at 0,0,-5, 3 x 1.5 m), PutAwayBox
// (4.25,0,-5.25), Door_W / Door_E (HomeDoor, at x = +-5.9, z = 0), the writing desk and NotebookDesk_Spot (room 0: 3.75,0,5.5 and 3.75,0,4.0), HomeStock (the old
// pieces as the fallback), the Player (live Star prefab), Riff (the live dog) and the follow camera (offset 0,6.2,-9.8, tilt 9, lead 0.4, clear radius 0.9, fov 44).
// What changes is everything you see: PBR floors and walls (shared Art12 CC0 sets, tinted per room), wallpaper, wainscot with raised panels, skirting, chair rail and a
// stepped cornice, tall windows with frames, panes, sills and curtains that look out on a yard, trees and the neighbours' houses, a street door frame with an open
// door and a lantern at her way out, six-panel room doors, a chest with brass bands, a writing desk, a pendant light; the garden has a boarded fence, posts, flower
// beds and a stepping-stone path. Light: baked ambient with ambient occlusion in lightmaps (four rooms baked side by side, 60 m apart; Home12Space slides each to the
// origin at run time), light probes and one baked reflection probe, a real-time sun with soft shadows, and Home12Light (day, evening and night from the game's
// clock, one real-time lamp per room). Everything new lives under Assets/World/Art12/Home/Room.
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
using WorldTour.Core.Meta;
using WorldTour.World;
using WorldTour.World.Gameplay;
using RMB = Slice12Kit.RMB;

public static partial class Home12Builder
{
    public const string ScenePath = "Assets/World/Scenes/Home12.unity";
    public const string Root = "Assets/World/Art12/Home/Room";
    const string MatDir = Root + "/Materials", MeshDir = Root + "/Meshes", SetDir = Root + "/Settings";
    const string InteriorTexDir = "Assets/World/Art12/Interiors/Textures";
    const string PipelinePath = "Assets/World/Settings/UniversalRP_3D.asset";
    const float H = 4.0f;            // wall height (the old room's was 4.0; the garden fence 2.4)
    const float Spacing = 60f;       // rooms are baked this far apart on x, Home12Space slides them to the origin at run time

    static string Arg(string name)
    {
        var a = Environment.GetCommandLineArgs();
        for (int i = 0; i < a.Length - 1; i++) if (a[i] == name) return a[i + 1];
        return null;
    }
    static bool Flag(string name) { return Environment.GetCommandLineArgs().Contains(name); }
    static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }
    static Vector2 V2(float x, float y) { return new Vector2(x, y); }
    static readonly List<string> s_Log = new List<string>();

    // ================================================================ entry points

    public static void CreateAll() { Run("Home12Builder.CreateAll", () => { Prepare(); Build(!Flag("-noBake")); FinishMeshes(); if (Flag("-thenPreview")) Stills(); }); }
    public static void Preview() { Run("Home12Builder.Preview", Stills); }

    /// <summary>Runs a step with the 3D pipeline active, then puts QualitySettings and GraphicsSettings back byte for byte (as Interior12Builder does).</summary>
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

    static void Folder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        Folder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }

    // ================================================================ materials (all under Art12/Home/Room, prefix h12_; textures are the shared Art12 CC0 sets)

    static Texture2D Tex(string name)
    {
        foreach (string dir in new[] { Slice12Kit.TexDir, InteriorTexDir })
            foreach (string ext in new[] { ".png", ".jpg" })
            {
                var t = AssetDatabase.LoadAssetAtPath<Texture2D>(dir + "/" + name + ext);
                if (t != null) return t;
            }
        throw new Exception("missing texture " + name);
    }

    static Material NewMat(string name)
    {
        string path = MatDir + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
        else m.shader = Shader.Find("Universal Render Pipeline/Lit");
        m.shaderKeywords = new string[0];
        m.name = name;
        return m;
    }

    static void Emission(Material m, Color? e)
    {
        if (e.HasValue)
        {
            m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", e.Value);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;   // URP keeps _EMISSION only with an emissive GI flag (EmissionGuard)
        }
        else
        {
            m.DisableKeyword("_EMISSION"); m.SetColor("_EmissionColor", Color.black);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
        }
    }

    /// <summary>A textured PBR material (albedo, normal, mask: R metallic, G AO, A smoothness), <paramref name="tile"/> metres a texture.</summary>
    static Material Pbr(string name, string tex, Color tint, float tile, float normalScale = 1f, float smooth = 1f, string albedo = null, string normalTex = null)
    {
        var m = NewMat(name);
        m.SetFloat("_WorkflowMode", 1f);
        m.SetTexture("_BaseMap", Tex(albedo ?? tex + "_albedo"));
        m.SetColor("_BaseColor", tint);
        m.SetTextureScale("_BaseMap", new Vector2(1f / tile, 1f / tile));
        m.SetTexture("_BumpMap", Tex((normalTex ?? tex) + "_normal")); m.SetFloat("_BumpScale", normalScale); m.EnableKeyword("_NORMALMAP");
        var mask = Tex((normalTex ?? tex) + "_mask");
        m.SetTexture("_MetallicGlossMap", mask); m.SetFloat("_SmoothnessTextureChannel", 0f); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", 0f);
        m.EnableKeyword("_METALLICSPECGLOSSMAP");
        m.SetTexture("_OcclusionMap", mask); m.SetFloat("_OcclusionStrength", 1f); m.EnableKeyword("_OCCLUSIONMAP");
        Emission(m, null);
        m.SetFloat("_Surface", 0f); m.SetFloat("_ZWrite", 1f); m.renderQueue = -1; m.SetOverrideTag("RenderType", "Opaque");
        m.enableInstancing = true;
        EditorUtility.SetDirty(m);
        return m;
    }

    /// <summary>A plain material: paint, lacquer, metal, glass, glowing bulbs.</summary>
    static Material Paint(string name, string hex, float smooth, float metal = 0f, Color? emission = null, float alpha = 1f)
    {
        var m = NewMat(name);
        m.SetFloat("_WorkflowMode", 1f);
        Color c = Slice12Kit.Hex(hex); c.a = alpha;
        m.SetColor("_BaseColor", c);
        m.SetTexture("_BaseMap", null);
        m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", metal);
        Emission(m, emission);
        if (alpha < 1f)
        {
            m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f); m.SetFloat("_BlendModePreserveSpecular", 1f);
            m.SetFloat("_SrcBlend", (float)BlendMode.One); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One); m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.EnableKeyword("_ALPHAPREMULTIPLY_ON");
            m.renderQueue = (int)RenderQueue.Transparent; m.SetOverrideTag("RenderType", "Transparent");
            m.SetShaderPassEnabled("ShadowCaster", false);
        }
        else
        {
            m.SetFloat("_Surface", 0f); m.SetFloat("_ZWrite", 1f);
            m.SetFloat("_SrcBlend", (float)BlendMode.One); m.SetFloat("_DstBlend", (float)BlendMode.Zero);
            m.renderQueue = -1; m.SetOverrideTag("RenderType", "Opaque"); m.SetShaderPassEnabled("ShadowCaster", true);
        }
        m.enableInstancing = true;
        EditorUtility.SetDirty(m);
        return m;
    }

    sealed class Mats
    {
        public Material paintWhite, brass, iron, glass, bulb, windowGlow, terracotta, soil, leafA, leafB, leafC, trunk, coir, rubber, paper, cream,
            grassOut, paving, roof, stoneStep, fenceWood, bloomPink, bloomYellow, bloomWhite, bloomBlue, doorLeaf, chestWood, deskWood;
        public Material[] plasterOut;   // house walls
        public Material[] fabric;
        public Material F(int i) { return fabric[((i % fabric.Length) + fabric.Length) % fabric.Length]; }
    }
    static Mats M;

    sealed class Theme
    {
        public string Name;
        public Material Floor, Walls, BackWall, Wain, Trim, Door, DoorSign, Shade;
        public Color WallTint, FloorTint;
        public float[] Windows = new float[0];   // x of each back-wall window
        public bool Garden;
        public string DoorHex;
    }
    static readonly string[] DoorText = { "ROOM", "DEN", "STUDIO", "GARDEN" };
    static readonly string[] DoorHex = { "#f98bb0", "#8fe3c4", "#a8a9fc", "#8fd36a" };

    static void Prepare()
    {
        foreach (var d in new[] { MatDir, MeshDir, SetDir }) Folder(d);
        var m = new Mats();
        m.paintWhite = Paint("h12_paint_white", "#f7f1e6", 0.38f);
        m.cream = Paint("h12_cream", "#f2e6d2", 0.3f);
        m.brass = Paint("h12_brass", "#c9a259", 0.72f, 0.9f);
        m.iron = Paint("h12_iron", "#2f2c2b", 0.45f, 0.6f);
        m.glass = Paint("h12_glass", "#d6ecf4", 0.95f, 0f, null, 0.2f);
        m.bulb = Paint("h12_bulb", "#fff1d2", 0.5f, 0f, new Color(0.9f, 0.7f, 0.45f));
        m.windowGlow = Paint("h12_view_window", "#2a3a4c", 0.5f, 0f, new Color(0.05f, 0.07f, 0.1f));
        m.terracotta = Paint("h12_terracotta", "#c56d4c", 0.25f);
        m.soil = Paint("h12_soil", "#4a3626", 0.1f);
        m.leafA = Paint("h12_leaf_a", Rooms37.Leaf("#5c9a49", "#2f6b3f"), 0.35f);
        m.leafB = Paint("h12_leaf_b", Rooms37.Leaf("#8cbd5c", "#5d9350"), 0.35f);
        m.leafC = Paint("h12_leaf_c", "#3f7d46", 0.35f);
        m.trunk = Pbr("h12_trunk", "wood", Slice12Kit.Hex("#7a5034"), 1.5f, 0.8f, 0.5f);
        m.coir = Pbr("h12_coir", "linen", Slice12Kit.Hex("#9b7448"), 0.4f, 1.4f, 0.3f);
        m.rubber = Paint("h12_door_mat_edge", "#2f3a63", 0.2f);
        m.paper = Paint("h12_paper", "#fbf6ea", 0.2f);
        m.grassOut = Pbr("h12_yard_grass", "grass", Slice12Kit.Hex("#bfe08d"), 3f, 0.7f, 0.4f);
        m.paving = Pbr("h12_porch_paving", "paving", Slice12Kit.Hex("#e8e0d4"), 2f, 0.8f, 0.6f);
        m.roof = Pbr("h12_view_roof", "shingle", Slice12Kit.Hex("#b5694f"), 2f, 0.8f, 0.4f);
        m.stoneStep = Pbr("h12_stone", "plaster2", Slice12Kit.Hex("#d9d3c8"), 1.2f, 0.4f, 0.9f);
        m.fenceWood = Pbr("h12_fence", "siding", Slice12Kit.Hex("#f4e6cf"), 1.5f, 0.8f, 0.4f);
        m.chestWood = Pbr("h12_chest_wood", "wood", Slice12Kit.Hex("#c98a52"), 1.2f, 0.8f, 0.7f);
        m.deskWood = Pbr("h12_desk_wood", "wood", Slice12Kit.Hex("#dba878"), 1.2f, 0.8f, 0.8f);
        m.bloomPink = Paint("h12_bloom_pink", "#ef6f9d", 0.4f);
        m.bloomYellow = Paint("h12_bloom_yellow", "#f7c948", 0.4f);
        m.bloomWhite = Paint("h12_bloom_white", "#fffaf0", 0.4f);
        m.bloomBlue = Paint("h12_bloom_blue", "#8c9cf2", 0.4f);
        string[] house = { "#f3d7b5", "#cfe3ea", "#f0c9c3", "#dfe7c4" };
        m.plasterOut = new Material[house.Length];
        for (int i = 0; i < house.Length; i++) m.plasterOut[i] = Pbr("h12_view_house_" + i, "plaster", Slice12Kit.Hex(house[i]), 2.5f, 0.5f, 0.4f);
        string[] fab = { "#e98aa8", "#f3b6c6", "#8fd3b6", "#f2c84b", "#b8a2e0", "#6c9fd8", "#ef7d62", "#efe4d0" };
        m.fabric = new Material[fab.Length];
        for (int i = 0; i < fab.Length; i++) m.fabric[i] = Pbr("h12_fabric_" + i, "linen", Slice12Kit.Hex(fab[i]), 0.5f, 0.9f, 0.4f);
        M = m;
    }

    static Theme ThemeOf(int room)
    {
        var t = new Theme { Name = HomeRules.RoomNames[room], DoorHex = DoorHex[room] };
        switch (room)
        {
            case 0:   // her room: blush wallpaper stripes, pale boards, rose panels
                t.WallTint = Slice12Kit.Hex("#fff3ec"); t.FloorTint = Slice12Kit.Hex("#f0d2a8");
                t.Walls = Pbr("h12_wall_room", "plaster", t.WallTint, 1.6f, 0.4f, 0.5f, "i12_stripe_albedo"); t.BackWall = t.Walls;
                t.Floor = Pbr("h12_floor_room", "wood", t.FloorTint, 1.6f, 0.8f, 1.1f);
                t.Wain = Paint("h12_wain_room", "#f3b6c6", 0.4f); t.Trim = M.paintWhite; t.Shade = M.F(1);
                t.Windows = new[] { -4.2f, 0f, 3.75f };
                break;
            case 1:   // den: mint plaster, deep boards, teal panels
                t.WallTint = Slice12Kit.Hex("#d6f1e8"); t.FloorTint = Slice12Kit.Hex("#b07a4d");
                t.Walls = Pbr("h12_wall_den", "plaster", t.WallTint, 2.5f, 0.5f, 0.5f); t.BackWall = t.Walls;
                t.Floor = Pbr("h12_floor_den", "wood", t.FloorTint, 1.8f, 0.9f, 1f);
                t.Wain = Paint("h12_wain_den", "#7cc4a8", 0.4f); t.Trim = M.paintWhite; t.Shade = M.F(2);
                t.Windows = new[] { -3.2f, 3.2f };
                break;
            case 2:   // studio: lilac plaster side walls, a brick back wall, a dark floor
                t.WallTint = Slice12Kit.Hex("#e4e1fb"); t.FloorTint = Slice12Kit.Hex("#8f879f");
                t.Walls = Pbr("h12_wall_studio", "plaster2", t.WallTint, 2.5f, 0.5f, 0.5f);
                t.BackWall = Pbr("h12_brick_studio", "brick_mix", Slice12Kit.Hex("#f1e6ee"), 2.2f, 1f, 0.8f);
                t.Floor = Pbr("h12_floor_studio", "wood", t.FloorTint, 1.8f, 0.9f, 1f);
                t.Wain = Paint("h12_wain_studio", "#8a85c9", 0.4f); t.Trim = Paint("h12_trim_studio", "#2d2a33", 0.4f); t.Shade = M.iron;
                t.Windows = new[] { -2.6f, 2.6f };
                break;
            default:  // garden
                t.Garden = true;
                t.WallTint = Slice12Kit.Hex("#f4e6cf"); t.FloorTint = Slice12Kit.Hex("#9ed16f");
                t.Walls = M.fenceWood; t.BackWall = M.fenceWood;
                t.Floor = Pbr("h12_floor_garden", "grass", t.FloorTint, 2.2f, 0.9f, 0.35f);
                t.Wain = M.fenceWood; t.Trim = M.paintWhite; t.Shade = M.F(2);
                break;
        }
        return t;
    }

    // ================================================================ the kit: meshes merged per (group, material)

    sealed class Kit
    {
        public int Index;
        public Transform Space;
        public readonly List<Light> Lamps = new List<Light>();
        public readonly List<Renderer> Bulbs = new List<Renderer>(), Windows = new List<Renderer>(), Walls = new List<Renderer>(), Floors = new List<Renderer>();
        readonly Dictionary<string, Transform> _g = new Dictionary<string, Transform>();
        sealed class Batch { public RMB M = new RMB(); public Material Mat; public bool Lm, Probes; public ShadowCastingMode Mode; public Transform Parent; public string Group; }
        readonly Dictionary<string, Batch> _b = new Dictionary<string, Batch>();
        public int Vertices;
        public Transform Grp(string name)
        {
            Transform t;
            if (!_g.TryGetValue(name, out t)) { t = new GameObject(name).transform; t.SetParent(Space, false); _g[name] = t; }
            return t;
        }
        /// <summary>The mesh builder for (group, material). <paramref name="lm"/> = lightmapped (own UV2); otherwise lit by the probes (or by the ambient only when <paramref name="probes"/> is false).</summary>
        public RMB R(Material mat, string group, bool lm = false, ShadowCastingMode mode = ShadowCastingMode.On, bool probes = true)
        {
            string key = group + "_" + mat.name + (mode == ShadowCastingMode.Off ? "_ns" : "") + (lm ? "_lm" : "") + (probes ? "" : "_np");
            if (!_b.TryGetValue(key, out var b)) _b[key] = b = new Batch { Mat = mat, Lm = lm, Mode = mode, Parent = Grp(group), Probes = probes, Group = group };
            if (b.M.VertexCount == 0 && group.StartsWith("View"))
            {
                // the camera may fade a mesh under 80 m wide that is taller than 1 m and in its way: two specks far under the ground stretch every far group past that, so the yard and the houses are never candidates
                b.M.Box(V(-46f, -0.6f, 30f), V(0.02f, 0.02f, 0.02f), 0f, 0, 0, null);
                b.M.Box(V(46f, -0.6f, 30f), V(0.02f, 0.02f, 0.02f), 0f, 0, 0, null);
            }
            return b.M;
        }
        public readonly Dictionary<string, MeshRenderer> Made = new Dictionary<string, MeshRenderer>();
        public void Flush()
        {
            foreach (var kv in _b)
            {
                var b = kv.Value;
                if (b.M.VertexCount == 0) continue;
                Vertices += b.M.VertexCount;
                string name = "h12_" + Index + "_" + kv.Key;
                var mesh = b.M.SaveTo(MeshDir, name, b.Lm);
                var g = Slice12Kit.Object3D(name, b.Parent, mesh, new[] { b.Mat }, b.Lm, b.Mode != ShadowCastingMode.Off);
                var r = g.GetComponent<MeshRenderer>();
                r.shadowCastingMode = b.Mode;
                if (!b.Probes) r.lightProbeUsage = LightProbeUsage.Off;
                if (b.Mat.renderQueue >= (int)RenderQueue.Transparent) { r.shadowCastingMode = ShadowCastingMode.Off; GameObjectUtility.SetStaticEditorFlags(g, StaticEditorFlags.ReflectionProbeStatic); }
                Made[kv.Key] = r;
            }
            _b.Clear();
        }
    }

    static void Box(RMB r, Vector3 c, Vector3 s, float rad = 0.015f, Quaternion? rot = null, int seg = 1) { r.Box(c, s, rad, 0, rad <= 0.0005f ? 0 : seg, rot); }

    static readonly Vector2[] s_Sphere = SphereProfile(6);
    static Vector2[] SphereProfile(int rings)
    {
        var p = new Vector2[rings + 1];
        for (int i = 0; i <= rings; i++) { float a = -Mathf.PI / 2f + Mathf.PI * i / rings; p[i] = new Vector2(Mathf.Cos(a) * 0.5f, Mathf.Sin(a) * 0.5f); }
        p[0].x = 0f; p[rings].x = 0f;
        return p;
    }
    static void Ball(RMB r, Vector3 c, Vector3 size, Quaternion? rot = null, int seg = 12)
    {
        r.Lathe(Matrix4x4.TRS(c, rot ?? Quaternion.identity, size), seg <= 8 ? SphereProfile(4) : s_Sphere, seg);
    }
    static void Cyl(RMB r, Vector3 at, float radius, float h, int seg = 16, Quaternion? rot = null)
    {
        var prof = new[] { V2(0, 0), V2(radius, 0), V2(radius, 0), V2(radius, h), V2(radius, h), V2(0, h) };
        r.Lathe(Matrix4x4.TRS(at, rot ?? Quaternion.identity, Vector3.one), prof, seg);
    }
    static void Lathe(RMB r, Vector3 at, Vector2[] prof, int seg = 16, Quaternion? rot = null)
    {
        r.Lathe(Matrix4x4.TRS(at, rot ?? Quaternion.identity, Vector3.one), prof, seg);
    }
    /// <summary>A cylinder lying along x (length <paramref name="len"/>, radius <paramref name="rz"/> in z) flattened to <paramref name="ry"/> in y: a vault.</summary>
    static void Barrel(RMB r, Vector3 c, float len, float rz, float ry)
    {
        var prof = new[] { V2(0, -len * 0.5f), V2(1f, -len * 0.5f), V2(1f, -len * 0.5f), V2(1f, len * 0.5f), V2(1f, len * 0.5f), V2(0, len * 0.5f) };
        r.Lathe(Matrix4x4.TRS(c, Quaternion.Euler(0, 0, 90f), new Vector3(ry, 1f, rz)), prof, 18);
    }
    static void Curtain(RMB r, Vector3 a, Vector3 b, float drop, float depth, float folds)
    {
        int nu = Mathf.Max(8, Mathf.CeilToInt(Vector3.Distance(a, b) * 12f)), nv = 5;
        var grid = new Vector3[nu, nv];
        Vector3 along = b - a, side = Vector3.Cross(Vector3.up, along.normalized);
        for (int i = 0; i < nu; i++)
            for (int j = 0; j < nv; j++)
            {
                float u = i / (float)(nu - 1), v = j / (float)(nv - 1);
                grid[i, j] = a + along * u + Vector3.down * drop * v + side * (Mathf.Sin(u * folds * Mathf.PI * 2f) * depth * (0.7f + 0.3f * v));
            }
        r.SheetArc(grid, 0.014f, 0, 2f, 2f);
    }

    // ================================================================ one room

    const float In = 6.0f, Out = 6.4f, Sill = 1.45f, Head = 3.3f, WinW = 1.7f;

    static void Shell(Kit k, Theme t)
    {
        float h = t.Garden ? 2.4f : H;
        // the floor reaches under the walls (12.8 m square, top at y = 0 like the old room)
        if (WorldTour.World.Furn40.Floors && !t.Garden) t.Floor = Floor40(t.Floor.name, t.FloorTint);   // FURN40
        var floor = k.R(t.Floor, "Floor", true);
        Box(floor, V(0, -0.06f, 0), V(12.8f, 0.12f, 12.8f), 0f);
        // the back wall, with an opening for each window; the two side walls
        var back = k.R(t.BackWall, "WallB", true);
        float x0 = -Out;
        foreach (float wx in t.Windows.OrderBy(v => v))
        {
            float a = wx - WinW * 0.5f, b = wx + WinW * 0.5f;
            if (a > x0) Box(back, V((x0 + a) * 0.5f, h * 0.5f, (In + Out) * 0.5f), V(a - x0, h, Out - In), 0f);
            Box(back, V(wx, Sill * 0.5f, (In + Out) * 0.5f), V(WinW, Sill, Out - In), 0f);
            Box(back, V(wx, (Head + h) * 0.5f, (In + Out) * 0.5f), V(WinW, h - Head, Out - In), 0f);
            x0 = b;
        }
        if (x0 < Out) Box(back, V((x0 + Out) * 0.5f, h * 0.5f, (In + Out) * 0.5f), V(Out - x0, h, Out - In), 0f);
        Box(k.R(t.Walls, "WallW", true), V(-(In + Out) * 0.5f, h * 0.5f, 0), V(Out - In, h, 12.8f), 0f);
        Box(k.R(t.Walls, "WallE", true), V((In + Out) * 0.5f, h * 0.5f, 0), V(Out - In, h, 12.8f), 0f);

        if (t.Garden) { GardenFence(k, t); return; }

        // wainscot with raised panels, a chair rail, skirting, a stepped cornice: per wall, so each wall is its own small mesh (the camera fades only what is in the way)
        foreach (int wall in new[] { 0, 1, 2 })   // 0 back, 1 west, 2 east
        {
            string g = wall == 0 ? "WallB" : wall == 1 ? "WallW" : "WallE";
            var wain = k.R(t.Wain, g, true); var trim = k.R(t.Trim, g, true);
            Vector3 n = wall == 0 ? V(0, 0, -1) : wall == 1 ? V(1, 0, 0) : V(-1, 0, 0);       // into the room
            Vector3 along = wall == 0 ? V(1, 0, 0) : V(0, 0, 1);
            Vector3 face = wall == 0 ? V(0, 0, In) : wall == 1 ? V(-In, 0, 0) : V(In, 0, 0);
            Vector3 sz(float len, float hh, float dd) { return wall == 0 ? V(len, hh, dd) : V(dd, hh, len); }
            Box(wain, face + n * 0.02f + V(0, 0.55f, 0), sz(12f, 1.1f, 0.04f), 0f);
            for (float s = -5.4f; s <= 5.41f; s += 1.2f)
            {
                Box(wain, face + along * s + n * 0.05f + V(0, 0.58f, 0), sz(0.9f, 0.62f, 0.03f), 0.01f);
            }
            Box(trim, face + n * 0.045f + V(0, 1.13f, 0), sz(12f, 0.06f, 0.08f), 0.02f);          // chair rail
            Box(trim, face + n * 0.035f + V(0, 0.07f, 0), sz(12f, 0.14f, 0.06f), 0.01f);          // skirting
            Box(trim, face + n * 0.1f + V(0, h - 0.1f, 0), sz(12f, 0.2f, 0.2f), 0.05f, null, 2);  // cornice
            Box(trim, face + n * 0.1f + V(0, h - 0.25f, 0), sz(12f, 0.06f, 0.12f), 0.02f);
        }
        // the front kerb (the room has no south wall: she and the camera look in over it)
        Box(k.R(t.Trim, "FrontKerb", true), V(0, 0.05f, -6.1f), V(12.8f, 0.1f, 0.2f), 0.03f, null, 2);
        if (WorldTour.World.Furn40.Walls) Mouldings40(k, t.Trim, t.Windows, t.Name != "studio");   // FURN40
        Windows(k, t);
    }

    static void Windows(Kit k, Theme t)
    {
        foreach (float wx in t.Windows)
        {
            float zc = In + 0.02f, midY = (Sill + Head) * 0.5f, hh = Head - Sill;
            var fr = k.R(t.Trim, "WallB", true);
            Box(fr, V(wx, Sill - 0.04f, In - 0.02f), V(WinW + 0.3f, 0.09f, 0.22f), 0.02f);                    // sill
            Box(fr, V(wx, Head + 0.05f, In - 0.01f), V(WinW + 0.24f, 0.1f, 0.14f), 0.025f);                    // head
            foreach (float s in new[] { -1f, 1f }) Box(fr, V(wx + s * (WinW * 0.5f + 0.06f), midY, In - 0.01f), V(0.12f, hh + 0.1f, 0.14f), 0.025f);
            Box(fr, V(wx, midY, zc + 0.12f), V(0.05f, hh, 0.05f), 0.015f);                                      // mullions
            Box(fr, V(wx, Sill + hh * 0.62f, zc + 0.12f), V(WinW, 0.05f, 0.05f), 0.015f);
            Box(k.R(M.glass, "WallB", false, ShadowCastingMode.Off), V(wx, midY, In + 0.2f), V(WinW, hh, 0.02f), 0f);
            // curtains: a rod, two soft drapes tied back, a valance
            Box(k.R(M.brass, "WallB"), V(wx, Head + 0.3f, In - 0.2f), V(WinW + 1.1f, 0.03f, 0.03f), 0.012f);
            Material cur = t.Name == "studio" ? M.F(4) : t.Name == "den" ? M.F(7) : M.F(0);
            var cr = k.R(cur, "WallB");
            foreach (float s in new[] { -1f, 1f })
            {
                Vector3 top = V(wx + s * (WinW * 0.5f + 0.45f), Head + 0.27f, In - 0.22f);
                Curtain(cr, top + V(-0.28f, 0, 0), top + V(0.28f, 0, 0), Head + 0.27f - 0.12f, 0.07f, 3f);
                Box(k.R(M.brass, "WallB"), top + V(s * -0.28f, -1.25f, -0.06f), V(0.1f, 0.03f, 0.03f), 0.012f);   // tie-back hook
            }
            Box(cr, V(wx, Head + 0.2f, In - 0.2f), V(WinW + 1.0f, 0.2f, 0.08f), 0.04f, null, 2);
            // a window sill pot of herbs
            Cyl(k.R(M.terracotta, "WallB"), V(wx - 0.4f, Sill + 0.02f, In - 0.1f), 0.07f, 0.12f, 12);
            if (Rooms37.Plants) Rooms37Build.Leaves(k.R(M.leafA, "WallB"), k.R(M.leafB, "WallB"), k.R(M.trunk, "WallB"), V(wx - 0.4f, Sill + 0.13f, In - 0.12f), 0.55f, 3, false);   // ROOMS37
            else Ball(k.R(M.leafA, "WallB"), V(wx - 0.4f, Sill + 0.22f, In - 0.1f), V(0.2f, 0.18f, 0.2f), null, 8);
        }
    }

    static void GardenFence(Kit k, Theme t)
    {
        // boards face the room on the three sides, with a post every 2 m, a cap rail and a stepping-stone path from the way in
        var post = k.R(M.paintWhite, "WallB", true);
        var cap = k.R(M.paintWhite, "WallB", true);
        for (int i = -6; i <= 6; i += 2) Box(post, V(i, 1.25f, In - 0.02f), V(0.16f, 2.5f, 0.12f), 0.03f);
        Box(cap, V(0, 2.46f, In + 0.1f), V(12.8f, 0.07f, 0.34f), 0.03f);
        Box(k.R(M.paintWhite, "WallW", true), V(-In + 0.1f, 2.46f, 0), V(0.34f, 0.07f, 12.8f), 0.03f);
        Box(k.R(M.paintWhite, "WallE", true), V(In - 0.1f, 2.46f, 0), V(0.34f, 0.07f, 12.8f), 0.03f);
        for (int i = -6; i <= 6; i += 2)
        {
            Box(k.R(M.paintWhite, "WallW", true), V(-In + 0.02f, 1.25f, i), V(0.12f, 2.5f, 0.16f), 0.03f);
            Box(k.R(M.paintWhite, "WallE", true), V(In - 0.02f, 1.25f, i), V(0.12f, 2.5f, 0.16f), 0.03f);
        }
        Box(k.R(t.Trim, "FrontKerb", true), V(0, 0.05f, -6.1f), V(12.8f, 0.1f, 0.2f), 0.03f, null, 2);
        // flower beds along the fence foot: a low brick edge, soil and clusters of blooms and leaves
        var rnd = new System.Random(31);
        foreach (var bed in new[] { (-4.4f, 3.2f), (0.4f, 2.6f), (4.2f, 3.0f) })
        {
            Box(k.R(M.stoneStep, "Beds", true), V(bed.Item1, 0.1f, In - 0.45f), V(bed.Item2, 0.2f, 0.7f), 0.05f, null, 2);
            Box(k.R(M.soil, "Beds", true), V(bed.Item1, 0.19f, In - 0.45f), V(bed.Item2 - 0.12f, 0.04f, 0.58f), 0.01f);
            int n = Mathf.RoundToInt(bed.Item2 * 5);
            for (int i = 0; i < n; i++)
            {
                float bx = bed.Item1 + (float)(rnd.NextDouble() - 0.5) * (bed.Item2 - 0.3f), bz = In - 0.45f + (float)(rnd.NextDouble() - 0.5) * 0.4f;
                float hgt = 0.25f + (float)rnd.NextDouble() * 0.28f;
                Ball(k.R(M.leafA, "Beds", true), V(bx, 0.3f, bz), V(0.2f, 0.18f, 0.2f), null, 8);
                Cyl(k.R(M.leafC, "Beds"), V(bx, 0.2f, bz), 0.008f, hgt, 5);
                Material bl = i % 4 == 0 ? M.bloomPink : i % 4 == 1 ? M.bloomYellow : i % 4 == 2 ? M.bloomWhite : M.bloomBlue;
                Ball(k.R(bl, "Beds"), V(bx, 0.2f + hgt, bz), V(0.1f, 0.07f, 0.1f), null, 8);
            }
        }
        // the path: round stepping stones from the front to the middle
        for (int i = 0; i < 6; i++) Cyl(k.R(M.stoneStep, "Path", true), V(-0.35f + (i % 2) * 0.7f, 0f, -5.2f + i * 1.15f), 0.34f, 0.025f, 18);
        // a hedge in front of the fence at the back, just a soft green mass between the beds
        Ball(k.R(M.leafC, "Beds"), V(-1.3f, 0.45f, In - 0.5f), V(1.1f, 0.9f, 0.7f), null, 10);
        Ball(k.R(M.leafC, "Beds"), V(2.4f, 0.45f, In - 0.5f), V(1.1f, 0.9f, 0.7f), null, 10);
    }

    /// <summary>The way out of her room: a doorway frame at the front, the door standing open, a lantern, a stone step; the coir mat inside (DoorOut, 3 x 1.5 m).</summary>
    static void StreetDoor(Kit k, Theme t)
    {
        var door = k.Grp("DoorOut"); door.localPosition = V(0, 0, -5.0f);
        var mat = k.R(M.rubber, "DoorOut");
        if (WorldTour.World.Furn40.HomeRoom) StreetMat40(k);   // FURN40
        else {
        Box(mat, V(0, 0.018f, 0), V(3.0f, 0.036f, 1.5f), 0.015f);
        Box(k.R(M.coir, "DoorOut"), V(0, 0.03f, 0), V(2.7f, 0.036f, 1.2f), 0.012f);
        }
        var text = ShopSign.Text(door, "OUT", V(0, 0.06f, 0), new Vector2(1.4f, 0.55f), Slice12Kit.Hex("#f7efe0"));
        Rooms37Build.Lettering(text, new Vector2(1.4f, 0.55f));   // ROOMS37
        text.transform.localRotation = Quaternion.Euler(90f, 0, 0);
        // the frame stands just outside the kerb (z -6.15 to -6.3): two posts and NO lintel (nothing may cross the line from the camera to her at the mat), an open leaf, a lantern and the step
        var fr = k.R(M.paintWhite, "StreetDoor");
        foreach (float s in new[] { -1f, 1f }) Box(fr, V(s * 1.15f, 1.3f, -6.25f), V(0.2f, 2.6f, 0.22f), 0.04f, null, 2);
        Box(k.R(M.stoneStep, "StreetDoor"), V(0, 0.06f, -6.45f), V(3.0f, 0.14f, 0.5f), 0.04f, null, 2);
        var leaf = k.R(DoorLeafMat(), "StreetDoor");
        var rot = Quaternion.Euler(0f, -68f, 0f);
        Vector3 hinge = V(-1.05f, 0, -6.28f);
        Box(leaf, hinge + rot * V(0.5f, 1.2f, 0), V(1.0f, 2.4f, 0.07f), 0.03f, rot, 2);
        for (int j = 0; j < 2; j++) Box(leaf, hinge + rot * V(0.5f, 0.6f + j * 1.0f, -0.045f), V(0.7f, 0.8f, 0.03f), 0.02f, rot);
        Ball(k.R(M.brass, "StreetDoor"), hinge + rot * V(0.9f, 1.15f, -0.07f), V(0.08f, 0.08f, 0.08f), null, 8);
        // the lantern on the right post
        Box(k.R(M.iron, "StreetDoor"), V(1.15f, 2.15f, -6.4f), V(0.03f, 0.03f, 0.2f), 0.008f);
        Box(k.R(M.iron, "StreetDoor"), V(1.15f, 1.95f, -6.52f), V(0.16f, 0.04f, 0.16f), 0.01f);
        Box(k.R(M.iron, "StreetDoor"), V(1.15f, 2.2f, -6.52f), V(0.18f, 0.04f, 0.18f), 0.01f);
        Ball(k.R(M.bulb, "StreetDoorGlow", false, ShadowCastingMode.Off), V(1.15f, 2.07f, -6.52f), V(0.12f, 0.18f, 0.12f), null, 8);
        // a pot of flowers on each side of the step, outside
        foreach (float s in new[] { -1f, 1f })
        {
            Lathe(k.R(M.terracotta, "StreetDoor"), V(s * 1.7f, 0, -6.5f), new[] { V2(0, 0), V2(0.16f, 0), V2(0.2f, 0.4f), V2(0.22f, 0.42f), V2(0.2f, 0.42f), V2(0, 0.38f) }, 14);
            for (int i = 0; i < 5; i++)
            {
                float a = i * 72f * Mathf.Deg2Rad;
                Ball(k.R(M.leafA, "StreetDoor"), V(s * 1.7f + Mathf.Cos(a) * 0.1f, 0.6f, -6.5f + Mathf.Sin(a) * 0.1f), V(0.22f, 0.2f, 0.22f), null, 8);
                Ball(k.R(i % 2 == 0 ? M.bloomPink : M.bloomYellow, "StreetDoor"), V(s * 1.7f + Mathf.Cos(a) * 0.12f, 0.78f, -6.5f + Mathf.Sin(a) * 0.12f), V(0.1f, 0.08f, 0.1f), null, 8);
            }
        }
    }

    static Material DoorLeafMat() { return M.doorLeaf ?? (M.doorLeaf = Paint("h12_street_door", "#4f8f8a", 0.7f)); }

    /// <summary>A room door in the west or east wall (Door_W / Door_E with a HomeDoor): frame, six raised panels, brass knob, a mat in front and a sign over it.</summary>
    static void RoomDoor(Kit k, Theme t, int room, bool east)
    {
        int target = HomeRules.DoorTarget(room, east);
        if (target < 0) return;
        float sg = east ? 1f : -1f;
        string name = east ? "Door_E" : "Door_W";
        var d = k.Grp(name);
        d.localPosition = V(5.9f * sg, 0, 0);
        var hd = d.gameObject.AddComponent<HomeDoor>(); hd.target = target; hd.east = east;
        var leafMat = Paint("h12_door_" + target, DoorHex[target], 0.65f);
        var leaf = k.R(leafMat, name); var frame = k.R(M.paintWhite, name); var brass = k.R(M.brass, name);
        // the door stands against the wall: local x is toward the room for the west door, so every x is multiplied by -sg (into the room = -sg)
        float into = -sg;
        Box(frame, V(0.0f, 1.25f, 0), V(0.14f, 2.5f, 2.0f), 0.02f);
        Box(frame, V(0.02f * into, 2.4f, 0), V(0.18f, 0.16f, 2.14f), 0.04f, null, 2);
        Box(frame, V(0.02f * into, 1.1f, 0.98f), V(0.18f, 2.3f, 0.14f), 0.04f, null, 2);
        Box(frame, V(0.02f * into, 1.1f, -0.98f), V(0.18f, 2.3f, 0.14f), 0.04f, null, 2);
        Box(leaf, V(0.07f * into, 1.1f, 0), V(0.1f, 2.2f, 1.76f), 0.04f, null, 2);
        for (int i = 0; i < 2; i++) for (int j = 0; j < 3; j++)
            Box(leaf, V(0.14f * into, 0.4f + j * 0.65f, -0.4f + i * 0.8f), V(0.04f, j == 1 ? 0.5f : 0.55f, 0.6f), 0.02f);
        Box(brass, V(0.14f * into, 1.1f, 0.62f), V(0.05f, 0.2f, 0.07f), 0.02f);
        Ball(brass, V(0.2f * into, 1.1f, 0.62f), V(0.1f, 0.1f, 0.1f), null, 10);
        // a mat in front, and a sign over the door that reads from the room
        if (WorldTour.World.Furn40.HomeRoom) DoorMat40(k, name, into);   // FURN40
        else {
        Box(k.R(M.F(5), name), V(0.8f * into, 0.02f, 0), V(1.0f, 0.04f, 1.6f), 0.02f);
        Box(k.R(M.paintWhite, name), V(0.8f * into, 0.045f, 0), V(0.7f, 0.01f, 1.3f), 0f);
        }
        Box(k.R(M.brass, name), V(0.1f * into, 2.78f, 0), V(0.1f, 0.62f, 2.34f), 0.03f, null, 2);
        Box(k.R(leafMat, name), V(0.15f * into, 2.78f, 0), V(0.08f, 0.52f, 2.2f), 0.03f, null, 2);
        var text = ShopSign.Text(d, DoorText[target], V(0.22f * into, 2.78f, 0), new Vector2(2.0f, 0.4f), Slice12Kit.Hex("#2b2350"), east ? 90f : -90f);
        Rooms37Build.Lettering(text, new Vector2(2.0f, 0.4f));   // ROOMS37
    }

    /// <summary>The put-away box: a chest by the front wall (PutAwayBox, 4.25,0,-5.25): oak body, domed lid, brass bands and corners, a lock plate and a little star.</summary>
    static void Chest(Kit k)
    {
        var box = k.Grp("PutAwayBox"); box.localPosition = V(4.25f, 0, -5.25f);
        var wood = k.R(M.chestWood, "PutAwayBox"); var brass = k.R(M.brass, "PutAwayBox");
        Box(wood, V(0, 0.33f, 0), V(1.3f, 0.66f, 0.9f), 0.05f, null, 3);
        Barrel(wood, V(0, 0.66f, 0), 1.3f, 0.45f, 0.26f);   // the domed lid: a cylinder along x, flattened to a vault, its lower half inside the body
        foreach (float x in new[] { -0.45f, 0.45f })
        {
            Box(brass, V(x, 0.33f, 0), V(0.1f, 0.7f, 0.94f), 0.02f, null, 2);
            Barrel(brass, V(x, 0.66f, 0), 0.1f, 0.465f, 0.275f);
        }
        Box(brass, V(0, 0.6f, -0.47f), V(0.2f, 0.24f, 0.05f), 0.03f, null, 2);
        Ball(k.R(M.iron, "PutAwayBox"), V(0, 0.58f, -0.5f), V(0.05f, 0.07f, 0.04f), null, 8);
        foreach (float sx in new[] { -0.64f, 0.64f }) foreach (float sz in new[] { -0.44f, 0.44f }) Ball(brass, V(sx, 0.05f, sz), V(0.1f, 0.1f, 0.1f), null, 8);
        Ball(k.R(M.F(0), "PutAwayBox"), V(0.2f, 1.03f, 0), V(0.22f, 0.2f, 0.22f), null, 10);
    }

    /// <summary>11C: her writing desk against the back wall of room 0 (cells x 18-20, z 21-23), a stool, an open notebook and a pencil pot; she stands at NotebookDesk_Spot.</summary>
    static void Desk(Kit k, Theme t)
    {
        var desk = k.Grp("WritingDesk"); desk.localPosition = V(3.75f, 0, 5.5f);
        if (WorldTour.World.Furn40.HomeRoom) Desk40(k);   // FURN40
        else {
        var wood = k.R(M.deskWood, "WritingDesk");
        Box(wood, V(0, 0.76f, 0), V(1.4f, 0.06f, 0.7f), 0.025f, null, 2);
        Box(wood, V(0, 0.62f, 0.3f), V(1.3f, 0.2f, 0.04f), 0.015f);
        foreach (float sx in new[] { -0.64f, 0.64f }) foreach (float sz in new[] { -0.28f, 0.28f }) Box(wood, V(sx, 0.37f, sz), V(0.06f, 0.74f, 0.06f), 0.02f);
        Box(wood, V(0.4f, 0.6f, -0.34f), V(0.5f, 0.2f, 0.03f), 0.012f);
        Ball(k.R(M.brass, "WritingDesk"), V(0.4f, 0.6f, -0.37f), V(0.05f, 0.05f, 0.04f), null, 8);
        Box(k.R(M.F(0), "WritingDesk"), V(0, 0.8f, -0.05f), V(0.74f, 0.03f, 0.5f), 0.015f);
        Box(k.R(M.paper, "WritingDesk"), V(-0.17f, 0.82f, -0.05f), V(0.33f, 0.02f, 0.44f), 0.008f, Quaternion.Euler(0, 6f, 0));
        Box(k.R(M.paper, "WritingDesk"), V(0.17f, 0.82f, -0.05f), V(0.33f, 0.02f, 0.44f), 0.008f, Quaternion.Euler(0, -6f, 0));
        Cyl(k.R(M.F(5), "WritingDesk"), V(-0.55f, 0.79f, 0.2f), 0.05f, 0.1f, 12);
        for (int i = 0; i < 3; i++) Cyl(k.R(i == 0 ? M.bloomPink : i == 1 ? M.bloomYellow : M.bloomBlue, "WritingDesk"), V(-0.55f + (i - 1) * 0.02f, 0.88f, 0.2f), 0.008f, 0.1f, 5, Quaternion.Euler(0, 0, (i - 1) * 12f));
        // stool
        Cyl(k.R(M.F(3), "WritingDesk"), V(0, 0.4f, -0.75f), 0.21f, 0.06f, 18);
        Cyl(wood, V(0, 0.38f, -0.75f), 0.18f, 0.04f, 14);
        foreach (float a in new[] { 45f, 135f, 225f, 315f }) Box(wood, V(0.13f * Mathf.Cos(a * Mathf.Deg2Rad), 0.19f, -0.75f + 0.13f * Mathf.Sin(a * Mathf.Deg2Rad)), V(0.04f, 0.38f, 0.04f), 0.015f, Quaternion.Euler(Mathf.Sin(a * Mathf.Deg2Rad) * 8f, 0, -Mathf.Cos(a * Mathf.Deg2Rad) * 8f));
        }
        var spot = new GameObject("NotebookDesk_Spot").transform; spot.SetParent(k.Space, false); spot.localPosition = V(3.75f, 0, 4.0f);
    }

    static void Pendant(Kit k, Theme t, float x, float z, float y)
    {
        var g = k.Grp("Pendant");
        Box(k.R(M.iron, "Pendant"), V(x, (H + y + 0.3f) * 0.5f, z), V(0.014f, H - y - 0.3f, 0.014f), 0f);
        Lathe(k.R(t.Shade, "Pendant"), V(x, y, z), new[] { V2(0.3f, 0f), V2(0.3f, 0f), V2(0.27f, 0.05f), V2(0.12f, 0.26f), V2(0.05f, 0.3f), V2(0.05f, 0.34f), V2(0f, 0.34f) }, 20);
        Ball(k.R(M.bulb, "PendantBulb", false, ShadowCastingMode.Off), V(x, y + 0.04f, z), V(0.14f, 0.16f, 0.14f), null, 10);
        // the baked warm light into the lightmaps, and the one real-time lamp that comes on at night
        var b = new GameObject("PendantBaked"); b.transform.SetParent(k.Space, false); b.transform.localPosition = V(x, y - 0.1f, z);
        var bl = b.AddComponent<Light>(); bl.type = LightType.Point; bl.color = new Color(1f, 0.82f, 0.6f); bl.intensity = 1.1f; bl.range = 9f;
        bl.lightmapBakeType = LightmapBakeType.Baked; bl.shadows = LightShadows.Soft; bl.shadowRadius = 0.2f; bl.bounceIntensity = 1f;
        var l = new GameObject("PendantLamp"); l.transform.SetParent(k.Space, false); l.transform.localPosition = V(x, y - 0.12f, z);
        var rl = l.AddComponent<Light>(); rl.type = LightType.Point; rl.color = new Color(1f, 0.8f, 0.55f); rl.intensity = 0f; rl.range = 10f;
        rl.lightmapBakeType = LightmapBakeType.Realtime; rl.shadows = LightShadows.None; rl.enabled = false;
        k.Lamps.Add(rl);
    }

    // ---- POL35: a garden outside the walls, where decorating's wide view saw bare grass. Only batches View already has (same material, group and flags):
    // no added renderer. Its own random numbers, so nothing of View moves. All low (under 1.1 m) and outside |x| 7.5, so nothing stands between the camera and her.
    static void Garden35(Kit k)
    {
        const ShadowCastingMode Off = ShadowCastingMode.Off;
        var rnd = new System.Random(35 + k.Index);
        Func<float, float, float> R = (a, b) => a + (float)rnd.NextDouble() * (b - a);
        Material[] leaves = { M.leafA, M.leafB, M.leafC };
        int blooms = Mathf.Min(5, M.plasterOut.Length);   // the five houses use these: no new batch
        foreach (float s in new[] { -1f, 1f })
        {
            Box(k.R(M.paving, "ViewPorch", false, ShadowCastingMode.On, false), V(s * 8.4f, -0.1f, 1f), V(1.1f, 0.1f, 14f), 0f);
            var white = k.R(M.paintWhite, "View", false, Off, false);
            foreach (float y in new[] { 0.22f, 0.55f }) Box(white, V(s * 10.3f, y, 1f), V(0.05f, 0.09f, 14f), 0f);
            for (float z = -6f; z <= 8f; z += 0.6f) Box(white, V(s * 10.3f, 0.3f, z), V(0.06f, 0.75f, 0.12f), 0f);
            for (int i = 0; i < 6; i++)
            {
                float z = -5f + i * 2.4f + R(-0.5f, 0.5f), x = s * R(9.4f, 9.8f);
                for (int j = 0; j < 3; j++)
                    Ball(k.R(leaves[(i + j) % 3], "ViewTrees", false, Off, false), V(x + R(-0.3f, 0.3f), R(0.15f, 0.35f), z + R(-0.4f, 0.4f)), V(R(0.55f, 0.9f), R(0.4f, 0.65f), R(0.55f, 0.9f)), null, 6);
                var bloom = k.R(M.plasterOut[(i % blooms + k.Index) % M.plasterOut.Length], "View", false, Off, false);
                for (int j = 0; j < 3; j++) Ball(bloom, V(x - s * R(0.4f, 0.7f), 0.02f, z + R(-0.7f, 0.7f)), V(0.16f, 0.14f, 0.16f), null, 6);
            }
            for (int i = 0; i < 8; i++)
                Ball(k.R(leaves[2], "ViewTrees", false, Off, false), V(s * R(11f, 16f), -0.12f, R(-6f, 8f)), V(R(0.4f, 0.8f), 0.18f, R(0.4f, 0.8f)), null, 6);
        }
        for (float x = -14.6f; x <= 14.6f; x += 0.85f)   // the hedge behind the wall was one smooth tube
            Ball(k.R(leaves[x < 0f ? 0 : 1], "ViewTrees", false, Off, false), V(x, R(0.72f, 0.84f), 7.4f + R(-0.12f, 0.12f)), V(R(0.8f, 1.1f), R(0.45f, 0.65f), R(0.85f, 1.05f)), null, 6);
    }

    // ---- what she sees through the windows: a yard, trees and the neighbours' houses, lit by the sun and the ambient light only

    static void View(Kit k, Theme t)
    {
        const ShadowCastingMode Off = ShadowCastingMode.Off;
        if (Pol35Build.HomeView) Garden35(k);   // POL35
        // the ground: grass round the house, a paved porch in front (the camera sees both)
        Box(k.R(M.grassOut, "View", false, ShadowCastingMode.On, false), V(0, -0.17f, 8f), V(120f, 0.1f, 80f), 0f);
        Box(k.R(M.paving, "ViewPorch", false, ShadowCastingMode.On, false), V(0, -0.1f, -16f), V(60f, 0.1f, 20f), 0f);
        var rnd = new System.Random(5 + k.Index);
        float[] hx = { -17f, -8.5f, 0f, 8.5f, 17f };
        for (int i = 0; i < hx.Length; i++)
        {
            float w = 7f + (float)rnd.NextDouble() * 1.5f, d = 6f, hh = 6.2f + (float)rnd.NextDouble() * 2f, zc = 13.6f + (i % 2) * 0.8f;
            var wall = k.R(M.plasterOut[(i + k.Index) % M.plasterOut.Length], "View", false, Off, false);
            Box(wall, V(hx[i], hh * 0.5f - 0.1f, zc), V(w, hh, d), 0.12f, null, 2);
            var roof = k.R(M.roof, "View", false, Off, false);
            foreach (float s in new[] { -1f, 1f })
                Box(roof, V(hx[i], hh + 0.9f, zc + s * 1.65f), V(w + 0.6f, 0.2f, 3.8f), 0.06f, Quaternion.Euler(s * 38f, 0, 0), 2);
            Box(wall, V(hx[i] + w * 0.28f, hh + 1.5f, zc), V(0.7f, 1.6f, 0.7f), 0.05f);
            // two storeys of windows and a door on the face toward the room
            for (int r = 0; r < 2; r++) for (int c = 0; c < 3; c++)
            {
                float wxx = hx[i] + (c - 1) * (w * 0.3f), wy = 1.9f + r * 2.4f;
                Box(k.R(M.paintWhite, "View", false, Off, false), V(wxx, wy, zc - d * 0.5f - 0.02f), V(1.0f, 1.3f, 0.12f), 0.03f);
                Box(k.R(M.windowGlow, "ViewWindows", false, Off, false), V(wxx, wy, zc - d * 0.5f - 0.1f), V(0.8f, 1.1f, 0.05f), 0.01f);
            }
        }
        // trees between the wall and the houses (trunk, a crown of overlapping balls)
        float[] tx = { -13f, -7.5f, -2.5f, 3.8f, 9f, 14.5f, -20f, 21f };
        for (int i = 0; i < tx.Length; i++)
        {
            float z = 8.6f + (float)rnd.NextDouble() * 1.5f, th = 3.2f + (float)rnd.NextDouble() * 1.6f;
            Cyl(k.R(M.trunk, "ViewTrees", false, Off, false), V(tx[i], 0, z), 0.16f, th, 8);
            for (int j = 0; j < 7; j++)
            {
                float a = (float)rnd.NextDouble() * Mathf.PI * 2f, r = (float)rnd.NextDouble() * 0.9f, s = 1.5f + (float)rnd.NextDouble() * 0.9f;
                Material lm = j % 3 == 0 ? M.leafB : j % 3 == 1 ? M.leafA : M.leafC;
                Ball(k.R(lm, "ViewTrees", false, Off, false), V(tx[i] + Mathf.Cos(a) * r, th + 0.5f + (float)rnd.NextDouble() * 1.4f, z + Mathf.Sin(a) * r), V(s, s * 0.85f, s), null, 8);
            }
        }
        // a low hedge and a fence line close behind the wall, and trees on both sides
        Box(k.R(M.leafC, "ViewTrees", false, Off, false), V(0, 0.4f, 7.4f), V(30f, 0.8f, 0.9f), 0.35f, null, 3);
        foreach (float sx in new[] { -1f, 1f })
            for (int i = 0; i < 3; i++)
            {
                float x = sx * (11f + i * 4.5f), z = -1f + i * 5f;
                Cyl(k.R(M.trunk, "ViewTrees", false, Off, false), V(x, 0, z), 0.18f, 3.4f, 8);
                for (int j = 0; j < 5; j++)
                {
                    float a = (float)rnd.NextDouble() * Mathf.PI * 2f, r = (float)rnd.NextDouble() * 0.9f, s = 1.8f + (float)rnd.NextDouble() * 0.8f;
                    Ball(k.R(j % 2 == 0 ? M.leafA : M.leafB, "ViewTrees", false, Off, false), V(x + Mathf.Cos(a) * r, 3.9f + (float)rnd.NextDouble(), z + Mathf.Sin(a) * r), V(s, s * 0.85f, s), null, 8);
                }
            }
    }

    // ================================================================ the scene

    static void Build(bool bake)
    {
        s_Log.Clear();
        var t0 = DateTime.Now;
        Directory.CreateDirectory("Assets/World/Scenes/Home12");
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var world = new GameObject("World").transform;
        var rooms = new GameObject("Rooms").transform; rooms.SetParent(world, false);
        var kits = new List<Kit>();
        int verts = 0;
        for (int i = 0; i < HomeRules.RoomCount; i++)
        {
            var sp = new GameObject("Space_" + i);
            sp.transform.SetParent(rooms, false);
            sp.transform.position = V(i * Spacing, 0, 0);   // baked here, slid to the origin by Home12Space at run time
            sp.AddComponent<HomeSpace>().index = i;
            sp.AddComponent<Home12Space>().index = i;
            var k = new Kit { Index = i, Space = sp.transform };
            Theme t = ThemeOf(i);
            Shell(k, t);
            View(k, t);
            RoomDoor(k, t, i, false);
            RoomDoor(k, t, i, true);
            Chest(k);
            if (i == 0) { StreetDoor(k, t); Desk(k, t); }
            if (!t.Garden) Pendant(k, t, 0f, -1.5f, 3.3f);
            k.Flush();
            var near37 = new List<Renderer>();   // ROOMS37: the fourth side
            if (t.Garden) Rooms37Build.NearFence(sp.transform, MeshDir, "h12_" + i + "_nw37", -6.2f, -In, In, M.fenceWood, M.paintWhite);
            else near37 = Rooms37Build.NearWall(new Rooms37Build.Spec
            {
                Parent = sp.transform, Prefix = "h12_" + i + "_nw37", MeshDir = MeshDir, FaceZ = -6.2f, XMin = -In, XMax = In, Height = H, FarZ = In, CeilingSlab = true,
                Slab = Paint("h12_ceiling37", "#e9ddca", 0.05f, 0f, new Color(0.16f, 0.14f, 0.12f)),   // BUILD37: a light ceiling in every room (the trim is navy in the den)
                DoorWidth = 2.1f, DoorHeight = 2.6f, DoorLeaf = i != 0, WindowX = new[] { -3.6f, 3.6f }, WindowWidth = 2.4f, Sill = 1.2f, Head = 3.2f,
                Wall = t.Walls, Wain = t.Wain, Trim = t.Trim, Door = t.Wain, Glass = Paint("h12_day37", "#cfe6f7", 0.1f, 0f, new Color(0.45f, 0.55f, 0.65f)), Brass = M.brass, Beam = M.paintWhite,
                Art = M.F(2 + i), Art2 = M.F(5 + i), Pot = M.terracotta, LeafA = M.leafA, LeafB = M.leafB, Wood = M.trunk,
            });
            // paintable surfaces: the floor and the three walls (the renderers HomePaint colours with a property block)
            var pf = k.Made.Where(kv => kv.Key.StartsWith("Floor_")).Select(kv => (Renderer)kv.Value).ToArray();
            var pw = k.Made.Where(kv => (kv.Key.StartsWith("WallB_") || kv.Key.StartsWith("WallW_") || kv.Key.StartsWith("WallE_")) && IsMat(kv.Value, t.Walls, t.BackWall)).Select(kv => (Renderer)kv.Value).ToArray();
            if (pf.Length > 0) { var hp = pf[0].gameObject.AddComponent<HomePaint>(); hp.wall = false; hp.own = t.FloorTint; hp.targets = pf; }
            pw = pw.Concat(near37).ToArray();   // ROOMS37: her wall colour goes on the fourth wall too
            if (pw.Length > 0) { var hp = pw[0].gameObject.AddComponent<HomePaint>(); hp.wall = true; hp.own = t.WallTint; hp.targets = pw; }
            foreach (var kv in k.Made)
            {
                if (kv.Key.Contains("PendantBulb") || kv.Key.Contains("StreetDoorGlow")) k.Bulbs.Add(kv.Value);
                if (kv.Key.Contains("ViewWindows")) k.Windows.Add(kv.Value);
            }
            kits.Add(k);
            verts += k.Vertices;
        }
        Contract(kits);
        Lighting(kits);
        SaveScene(scene, ScenePath);
        if (bake)
        {
            Lightmapping.lightingSettings = Settings();
            if (!Lightmapping.Bake()) throw new Exception("Home12 bake failed");
            SaveScene(scene, ScenePath);
        }
        int renderers = UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;
        Debug.Log("WT_HOME12_BUILD vertices=" + verts + " renderers=" + renderers + " lightmaps=" + LightmapSettings.lightmaps.Length
            + " lmsize=" + (LightmapSettings.lightmaps.Length > 0 && LightmapSettings.lightmaps[0].lightmapColor != null ? LightmapSettings.lightmaps[0].lightmapColor.width : 0)
            + " seconds=" + (DateTime.Now - t0).TotalSeconds.ToString("0") + " " + string.Join(" ", s_Log));
    }

    static bool IsMat(MeshRenderer r, params Material[] mats) { return mats.Contains(r.sharedMaterial); }

    static void SaveScene(Scene scene, string path)
    {
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene, path)) throw new Exception("could not save " + path);
        if (File.ReadAllText(path).Contains("--- !u!115 ")) Debug.Log("WT_HOME12_NOTE " + path + " holds MonoBehaviours (HomeSpace, HomeDoor, Home12Light ...): expected, they are in named assemblies");
    }

    static Mesh s_BlobMesh;
    static void Blob(Transform parent, float size)
    {
        if (s_BlobMesh == null) { var q = new RMB(); q.Quad(Vector3.zero, 1f); s_BlobMesh = q.SaveTo(MeshDir, "h12_blob_quad", false); }
        var mat = AssetDatabase.LoadAssetAtPath<Material>(Slice12Kit.MatDir + "/s12_contact_shadow.mat");
        if (mat == null) return;
        var g = new GameObject("ContactShadow12"); g.transform.SetParent(parent, false);
        g.transform.localPosition = V(0, 0.012f, 0); g.transform.localScale = V(size, 1f, size);
        g.AddComponent<MeshFilter>().sharedMesh = s_BlobMesh;
        var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat;
        r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off;
    }

    /// <summary>The old home's gameplay objects, at the same places and with the same numbers (see the header).</summary>
    static void Contract(List<Kit> kits)
    {
        var spawn = new GameObject("PlayerSpawn"); spawn.transform.position = V(0, 0, -3.0f);
        var info = new GameObject("PlaceInfo").AddComponent<WorldPlace>();
        info.placeId = "coffee"; info.interior = "home";

        var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.66f, 0.82f, 0.97f);
        cam.fieldOfView = 44f; cam.nearClipPlane = 0.5f; cam.farClipPlane = 150f;
        camGo.AddComponent<AudioListener>();
        var data = camGo.GetComponent<UniversalAdditionalCameraData>(); if (data == null) data = camGo.AddComponent<UniversalAdditionalCameraData>();
        data.renderPostProcessing = true; data.renderShadows = true; data.antialiasing = AntialiasingMode.None;
        var vol = new GameObject("Post Volume").AddComponent<Volume>();
        vol.isGlobal = true; vol.priority = 10f; vol.sharedProfile = Profile();

        var player = new GameObject("Player").transform;
        player.position = spawn.transform.position;
        var star = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(WorldArtBuilder.StarPrefab), player);
        star.transform.localPosition = Vector3.zero;
        var pc = player.gameObject.AddComponent<PlayerController>();
        pc.cam = cam; pc.animator = star.GetComponent<Animator>(); pc.bounds = 5.8f;
        var click = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        click.name = "ClickMarker";
        UnityEngine.Object.DestroyImmediate(click.GetComponent<Collider>());
        click.transform.position = V(0, 0.03f, 0); click.transform.localScale = V(0.7f, 0.02f, 0.7f);
        var cmr = click.GetComponent<MeshRenderer>();
        cmr.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(WorldArtBuilder.MatDir + "/click_marker.mat");
        cmr.shadowCastingMode = ShadowCastingMode.Off;
        click.SetActive(false);
        pc.marker = click.transform;
        Blob(player, 0.8f);

        var dogGo = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(WorldArtBuilder.RiffPrefab));
        dogGo.name = "Riff";
        dogGo.transform.position = V(-1.4f, 0, -4.0f);
        dogGo.GetComponent<DogFollower>().target = player;
        Blob(dogGo.transform, 0.9f);

        var follow = camGo.AddComponent<FollowCamera>();
        follow.target = player; follow.offset = V(0, 6.2f, -9.8f); follow.tiltUp = 9f; follow.lead = 0.4f; follow.clearRadius = 0.9f;
        cam.transform.position = player.position + follow.offset;
        cam.transform.rotation = Quaternion.LookRotation(-follow.offset, Vector3.up);

        var st = new GameObject("SpikeStatus").AddComponent<SpikeStatus>();
        st.player = player; st.dog = dogGo.transform;

        // the stock: the OLD home's 55 prefabs stay the fallback (HomeStock tries Resources/Furn12 first while the switch is on), the ghost materials and the plate
        var go = new GameObject("HomeStock");
        var stock = go.AddComponent<HomeStock>();
        var list = new List<HomePrefab>();
        foreach (HomePiece p in HomeCatalogue.All)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(InteriorHomeBuilder.PieceDir + "/" + p.Id.Replace(':', '_') + ".prefab");
            if (prefab != null) list.Add(new HomePrefab { id = p.Id, prefab = prefab });
            else Debug.LogWarning("[home12] no old piece prefab for " + p.Id);
        }
        stock.pieces = list.ToArray();
        stock.ok = AssetDatabase.LoadAssetAtPath<Material>(WorldArtBuilder.MatDir + "/home_ghost_ok.mat");
        stock.bad = AssetDatabase.LoadAssetAtPath<Material>(WorldArtBuilder.MatDir + "/home_ghost_bad.mat");
        stock.pick = AssetDatabase.LoadAssetAtPath<Material>(WorldArtBuilder.MatDir + "/home_ghost_pick.mat");
        var plate = GameObject.CreatePrimitive(PrimitiveType.Cube);
        plate.name = "HomePlate"; plate.transform.SetParent(go.transform, false);
        UnityEngine.Object.DestroyImmediate(plate.GetComponent<Collider>());
        plate.transform.localPosition = V(0, 0.09f, 0); plate.transform.localScale = V(1, 0.03f, 1);
        plate.GetComponent<MeshRenderer>().sharedMaterial = stock.ok;
        plate.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        plate.SetActive(false);
        stock.plate = plate;

        // the time of day
        var sun = new GameObject("Sun");
        sun.transform.rotation = Quaternion.Euler(50f, -26f, 0f);
        var l = sun.AddComponent<Light>();
        l.type = LightType.Directional; l.color = new Color(1f, 0.9f, 0.76f); l.intensity = 1.45f;
        l.shadows = LightShadows.Soft; l.shadowStrength = 0.85f; l.shadowBias = 0.05f; l.shadowNormalBias = 0.4f;
        l.lightmapBakeType = LightmapBakeType.Realtime;   // the sun is not baked: the light on the walls is real, the baked part is ambient and the lamp
        var ld = sun.GetComponent<UniversalAdditionalLightData>(); if (ld == null) ld = sun.AddComponent<UniversalAdditionalLightData>();
        ld.softShadowQuality = SoftShadowQuality.High;
        RenderSettings.sun = l;
        var hl = new GameObject("Home12Light").AddComponent<Home12Light>();
        hl.sun = l; hl.volume = vol; hl.cam = cam;
        hl.lamps = kits.SelectMany(k => k.Lamps).ToArray();
        hl.bulbs = kits.SelectMany(k => k.Bulbs).ToArray();
        hl.windows = kits.SelectMany(k => k.Windows).ToArray();
    }

    static VolumeProfile s_Profile;
    static VolumeProfile Profile()
    {
        if (s_Profile != null) return s_Profile;
        string path = SetDir + "/Home12_Post.asset";
        AssetDatabase.DeleteAsset(path);
        var p = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(p, path);
        var tone = p.Add<Tonemapping>(); tone.mode.Override(TonemappingMode.ACES);
        var bloom = p.Add<Bloom>(); bloom.threshold.Override(0.95f); bloom.intensity.Override(0.4f); bloom.scatter.Override(0.68f); bloom.tint.Override(new Color(1f, 0.9f, 0.8f)); bloom.highQualityFiltering.Override(false);
        var grade = p.Add<ColorAdjustments>(); grade.postExposure.Override(0.15f); grade.contrast.Override(8f); grade.saturation.Override(8f);
        var wb = p.Add<WhiteBalance>(); wb.temperature.Override(6f); wb.tint.Override(3f);
        var smh = p.Add<ShadowsMidtonesHighlights>(); smh.shadows.Override(new Vector4(0.92f, 0.94f, 1.06f, 0f)); smh.highlights.Override(new Vector4(1.06f, 1.0f, 0.92f, 0f));
        var vig = p.Add<Vignette>(); vig.intensity.Override(0.16f); vig.smoothness.Override(0.45f);
        foreach (var c in p.components) AssetDatabase.AddObjectToAsset(c, p);
        EditorUtility.SetDirty(p);
        s_Profile = p;
        return p;
    }

    static void Lighting(List<Kit> kits)
    {
        RenderSettings.skybox = null;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        // what is baked: the sky, the room's own bounce and the pendant (the sun is real-time); Home12Light changes the ambient colours at run time for the yard and the probes
        RenderSettings.ambientSkyColor = Slice12Kit.Hex("#c7d9f2"); RenderSettings.ambientEquatorColor = Slice12Kit.Hex("#f5e6d4"); RenderSettings.ambientGroundColor = Slice12Kit.Hex("#8a7864");
        RenderSettings.ambientIntensity = 1.35f;
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox; RenderSettings.defaultReflectionResolution = 64;
        RenderSettings.fog = false;
        // light probes for the characters and the pieces (1.5 m grid at three heights, in room 0, which is where every room ends up) and one baked reflection probe
        var root = new GameObject("Lights12").transform;
        var pts = new List<Vector3>();
        for (float x = -6f; x <= 6.01f; x += 1.5f) for (float z = -6f; z <= 6.01f; z += 1.5f) foreach (float y in new[] { 0.4f, 1.4f, 2.8f }) pts.Add(V(x, y, z));
        var lpg = new GameObject("LightProbes").AddComponent<LightProbeGroup>(); lpg.transform.SetParent(root, false);
        lpg.probePositions = pts.ToArray();
        var rp = new GameObject("ReflectionProbe").AddComponent<ReflectionProbe>(); rp.transform.SetParent(root, false);
        rp.transform.position = V(0, 2.0f, 0f);
        rp.mode = ReflectionProbeMode.Baked; rp.size = V(13.4f, 4.6f, 13.6f); rp.resolution = 128; rp.hdr = true; rp.boxProjection = false; rp.importance = 1;
        s_Log.Add("probes=" + pts.Count);
    }

    static LightingSettings Settings()
    {
        string path = SetDir + "/Home12.lighting";
        var s = AssetDatabase.LoadAssetAtPath<LightingSettings>(path);
        if (s == null) { s = new LightingSettings { name = "Home12" }; AssetDatabase.CreateAsset(s, path); }
        s.bakedGI = true; s.realtimeGI = false;
        s.mixedBakeMode = MixedLightingMode.IndirectOnly;
        s.lightmapper = Arg("-cpuBake") != null ? LightingSettings.Lightmapper.ProgressiveCPU : LightingSettings.Lightmapper.ProgressiveGPU;
        s.lightmapResolution = float.Parse(Arg("-lmRes") ?? "8", System.Globalization.CultureInfo.InvariantCulture);
        s.lightmapPadding = 4; s.lightmapMaxSize = 1024;
        s.directionalityMode = LightmapsMode.NonDirectional;
        s.lightmapCompression = LightmapCompression.NormalQuality;
        s.ao = true; s.aoMaxDistance = 1.4f; s.aoExponentIndirect = 1.5f; s.aoExponentDirect = 0f;
        s.maxBounces = 3;
        s.directSampleCount = 32; s.indirectSampleCount = int.Parse(Arg("-lmSamples") ?? "256"); s.environmentSampleCount = 256;
        s.filteringMode = LightingSettings.FilterMode.Auto;
        EditorUtility.SetDirty(s);
        return s;
    }

    /// <summary>Every saved room mesh non-readable (the player frees the CPU copy) and compressed in the build. After the bake.</summary>
    static void FinishMeshes()
    {
        int n = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:Mesh", new[] { MeshDir }))
        {
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(AssetDatabase.GUIDToAssetPath(guid));
            if (mesh == null) continue;
            var so = new SerializedObject(mesh);
            so.FindProperty("m_IsReadable").boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();
            MeshUtility.SetMeshCompression(mesh, ModelImporterMeshCompression.Medium);
            EditorUtility.SetDirty(mesh);
            n++;
        }
        AssetDatabase.SaveAssets();
        Debug.Log("WT_HOME12_MESHES nonreadable=" + n);
    }

    // ================================================================ editor stills (framing checks only; the review shots come from the WebGL build)

    static void Stills()
    {
        string outDir = Arg("-previewOut") ?? "Temp/home12";
        Directory.CreateDirectory(outDir);
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var cam = Camera.main;
        if (cam == null) return;
        var f = cam.GetComponent<FollowCamera>();
        var light = UnityEngine.Object.FindFirstObjectByType<Home12Light>();
        var spaces = UnityEngine.Object.FindObjectsByType<Home12Space>(FindObjectsInactive.Include, FindObjectsSortMode.None).OrderBy(s => s.index).ToArray();
        int w = 1280, h = 720;
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 2 };
        foreach (var sp in spaces) sp.transform.position = Vector3.zero;
        foreach (var (name, night) in new[] { ("day", 0f), ("night", 1f) })
        {
            light.Set(night, true);
            foreach (var sp in spaces)
            {
                foreach (var o in spaces) o.gameObject.SetActive(o == sp);
                Vector3 target = V(0, 0, -3f);
                cam.transform.position = target + f.offset;
                cam.transform.rotation = Quaternion.LookRotation(target + V(0, f.tiltUp * 0.1f, 0) - cam.transform.position, Vector3.up);
                cam.targetTexture = rt; cam.Render();
                RenderTexture.active = rt;
                var t = new Texture2D(w, h, TextureFormat.RGB24, false);
                t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply();
                File.WriteAllBytes(Path.Combine(outDir, "home12_" + sp.index + "_" + name + ".png"), t.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(t);
                RenderTexture.active = null; cam.targetTexture = null;
            }
        }
    }
}
