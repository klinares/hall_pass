// Phase 12.2 (INT12): the four walk-in shops in the new animated-film look, as NEW scenes beside the live ones:
//   Assets/World/Scenes/Interior12_Boutique.unity, Interior12_Furniture.unity, Interior12_Music.unity, Interior12_Pets.unity
// The live interiors (InteriorBoutiqueBuilder, InteriorShopBuilder) are never opened or changed. Which ones a build holds is the switch in BuildWebWorld
// (Interior12Default, it follows the hub switch; -int12 off|on|both for one build); at run time Interior12.SceneOf picks the scene.
//
//   Unity.exe -batchmode -projectPath world_tour_unity -buildTarget WebGL -executeMethod Interior12Builder.CreateAll [-shops boutique,music] [-noBake]
//   Unity.exe -batchmode -projectPath world_tour_unity -buildTarget WebGL -executeMethod Interior12Builder.Preview [-previewOut <dir>]   (editor stills)
//
// THE GAMEPLAY CONTRACT IS THE LIVE ONE, at the same places (so the shop code and the browser tests need no change): PlayerSpawn (0,0,-3), PlaceInfo
// (WorldPlace placeId "coffee", interior = the shop id), DoorOut (the mat at 0,0,-5), Shopkeeper (6,0,-2.6) behind the counter, Mirror + Stand,
// Preview + Stand, Rack_<key> + Stand for every rack of ShopRules, HomeStock (the home pieces the display shows), the Player with the live Star and
// PlayerController (bounds 5.8), Riff (the live dog), the follow camera (offset 0,6,-9.6, tilt 9, fov 44) and every blocker of the live room.
// What changes is everything you see: a real room (PBR floors, plaster, wallpaper or brick walls, wainscot, cornice, a ceiling with pendant lights,
// clerestory windows with daylight, a shop window bay at the front with its displays), new-look racks and goods, shop-specific dressing, a CHAR12
// shopkeeper (Crew12_*/Folk12_* through CHAR12d's queue: the prefabs are saved queued + shareMesh), warm baked light with AO (the sun comes in through
// the front and the windows; a shadow-only roof, fascia and window bars keep the rest of the room in soft indirect light), light probes, one baked
// reflection probe per room. Everything new lives under Assets/World/Art12/Interiors (materials, meshes, generated textures, settings).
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

public static partial class Interior12Builder
{
    public const string Root = "Assets/World/Art12/Interiors";
    const string MatDir = Root + "/Materials", MeshDir = Root + "/Meshes", TexDir = Root + "/Textures", SetDir = Root + "/Settings";
    const string CharDir = "Assets/World/Art12/Characters/Prefabs";
    const string PipelinePath = "Assets/World/Settings/UniversalRP_3D.asset";
    public static readonly string[] Ids = { ShopRules.Boutique, ShopRules.Furniture, ShopRules.Music, ShopRules.Pets };
    /// <summary>"boutique" -> Assets/World/Scenes/Interior12_Boutique.unity (the live scene's name with Interior12_ for Interior_).</summary>
    public static string ScenePathOf(string id) { return "Assets/World/Scenes/" + Interior12.NewPrefix + char.ToUpperInvariant(id[0]) + id.Substring(1) + ".unity"; }

    const float H = 4.45f;          // wall height (the live room's was 4.2)
    const float WallIn = 6.5f;      // inner faces of the back and side walls

    static string Arg(string name)
    {
        var a = Environment.GetCommandLineArgs();
        for (int i = 0; i < a.Length - 1; i++) if (a[i] == name) return a[i + 1];
        return null;
    }
    static bool Flag(string name) { return Environment.GetCommandLineArgs().Contains(name); }
    static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }
    static Quaternion Yaw(float y) { return Quaternion.Euler(0f, y, 0f); }
    static readonly Quaternion FaceEast = Quaternion.Euler(0f, -90f, 0f);   // an item whose front is local -z, on the west wall, facing into the room (+x)
    static readonly Quaternion FaceWest = Quaternion.Euler(0f, 90f, 0f);    // on the east wall, facing -x
    static readonly List<string> s_Log = new List<string>();

    // ================================================================ entry points

    public static void CreateAll() { Run("Interior12Builder.CreateAll", () => { Prepare(); foreach (string id in Chosen()) Build(id, !Flag("-noBake")); FinishMeshes(); if (Flag("-thenPreview")) Stills(); }); }
    public static void Preview() { Run("Interior12Builder.Preview", Stills); }

    static IEnumerable<string> Chosen()
    {
        string only = Arg("-shops");
        return string.IsNullOrEmpty(only) ? Ids : Ids.Where(i => only.Split(',').Contains(i));
    }

    /// <summary>Runs a step with the 3D pipeline active, then puts QualitySettings and GraphicsSettings back byte for byte (as Hub12Wiring and Town12Builder do).</summary>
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

    // ================================================================ materials and textures (all under Art12/Interiors, prefix i12_)

    static Texture2D Tex(string name)
    {
        foreach (string dir in new[] { TexDir, Slice12Kit.TexDir })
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

    /// <summary>A textured PBR material (albedo, normal, mask: R metallic, G AO, A smoothness), <paramref name="tile"/> metres a texture (the meshes carry metre UVs).</summary>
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

    /// <summary>A plain (untextured) material: paint, lacquer, metal, glass, glowing bulbs.</summary>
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

    /// <summary>The shared materials of all four rooms (made once per run).</summary>
    sealed class Mats
    {
        public Material wood, woodDark, woodPale, paintWhite, ceiling, brass, chrome, iron, mirror, glass, water, terracotta, soil, leafA, leafB,
            display, bulb, daylight, black, grille, shadow, stone, coir, hairDark, hairBrown, hairBlonde, hairRed, paper, ceramic, gold;
        public Material[] fabric;   // pink, rose, mint, yellow, lilac, blue, coral, cream, navy, green, teal, brown
        public Material[] lacquer;  // guitar and toy colours
        public Material F(int i) { return fabric[((i % fabric.Length) + fabric.Length) % fabric.Length]; }
        public Material L(int i) { return lacquer[((i % lacquer.Length) + lacquer.Length) % lacquer.Length]; }
    }
    static Mats M;

    static void Prepare()
    {
        foreach (var d in new[] { MatDir, MeshDir, TexDir, SetDir }) Folder(d);
        MakeTextures();
        var m = new Mats();
        m.wood = Pbr("i12_wood", "wood", Slice12Kit.Hex("#c99a6b"), 2f, 0.8f, 0.9f);
        m.woodDark = Pbr("i12_wood_dark", "wood", Slice12Kit.Hex("#7a5034"), 2f, 0.8f, 0.9f);
        m.woodPale = Pbr("i12_wood_pale", "wood", Slice12Kit.Hex("#efdcc2"), 2f, 0.7f, 0.9f);
        m.paintWhite = Paint("i12_paint_white", "#f5efe4", 0.35f);
        m.ceiling = Pbr("i12_ceiling", "plaster", Slice12Kit.Hex("#f4ede2"), 3f, 0.5f, 0.6f);
        m.brass = Paint("i12_brass", "#c9a259", 0.72f, 0.9f);
        m.gold = Paint("i12_gold", "#d9b45a", 0.8f, 1f);
        m.chrome = Paint("i12_chrome", "#d9dde3", 0.88f, 1f);
        m.iron = Paint("i12_iron", "#2f2c2b", 0.45f, 0.6f);
        m.mirror = Paint("i12_mirror_glass", "#b9cad6", 0.94f, 0.35f);
        m.glass = Paint("i12_glass", "#d6ecf4", 0.95f, 0f, null, 0.22f);
        m.water = Paint("i12_water", "#4aa2c4", 0.95f, 0f, null, 0.42f);
        m.terracotta = Paint("i12_terracotta", "#c56d4c", 0.25f);
        m.soil = Paint("i12_soil", "#4a3626", 0.1f);
        m.leafA = Paint("i12_leaf_a", Rooms37.Leaf("#5c9a49", "#2f6b3f"), 0.35f);
        m.leafB = Paint("i12_leaf_b", Rooms37.Leaf("#8cbd5c", "#56904a"), 0.35f);
        m.display = Paint("i12_display_form", "#efe4d8", 0.55f);
        m.ceramic = Paint("i12_ceramic_cat", "#e9a463", 0.62f);
        m.bulb = Paint("i12_bulb", "#fff1d2", 0.5f, 0f, new Color(2.4f, 1.9f, 1.25f));
        m.daylight = Paint("i12_daylight", "#fff3df", 0.1f, 0f, new Color(1.9f, 1.65f, 1.25f));
        m.black = Paint("i12_black", "#1f1e23", 0.4f);
        m.grille = Pbr("i12_grille", "linen", Slice12Kit.Hex("#38363c"), 0.3f, 1.2f, 0.3f);
        m.shadow = Paint("i12_shadow_only", "#808080", 0f);
        m.stone = Pbr("i12_stone_top", "plaster2", Slice12Kit.Hex("#ebe6dd"), 1.5f, 0.4f, 1.4f);
        m.coir = Pbr("i12_coir", "linen", Slice12Kit.Hex("#9b7448"), 0.4f, 1.4f, 0.3f);
        m.paper = Paint("i12_paper", "#f7f1e6", 0.2f);
        m.hairDark = Paint("i12_hair_dark", "#2b1d17", 0.45f);
        m.hairBrown = Paint("i12_hair_brown", "#6b4226", 0.45f);
        m.hairBlonde = Paint("i12_hair_blonde", "#e0b868", 0.45f);
        m.hairRed = Paint("i12_hair_red", "#b5502e", 0.45f);
        string[] fab = { "#e98aa8", "#f3b6c6", "#8fd3b6", "#f2c84b", "#b8a2e0", "#6c9fd8", "#ef7d62", "#efe4d0", "#2f3a63", "#6fa86a", "#3c8f93", "#8a6448" };
        string[] fabN = { "pink", "rose", "mint", "yellow", "lilac", "blue", "coral", "cream", "navy", "green", "teal", "brown" };
        m.fabric = new Material[fab.Length];
        for (int i = 0; i < fab.Length; i++) m.fabric[i] = Pbr("i12_fabric_" + fabN[i], "linen", Slice12Kit.Hex(fab[i]), 0.5f, 0.9f, 0.4f);
        string[] lac = { "#d6413f", "#e98a3a", "#3f6fc9", "#f1e6cf", "#222226", "#7fd1b8", "#b44bb0", "#f2c84b" };
        m.lacquer = new Material[lac.Length];
        for (int i = 0; i < lac.Length; i++) m.lacquer[i] = Paint("i12_lacquer_" + i, lac[i], 0.82f);
        M = m;
    }

    /// <summary>Two textures made in code (no download): a checker tile floor (albedo, normal, mask) and a striped wallpaper albedo (on plaster's normal and mask).</summary>
    static void MakeTextures()
    {
        const int N = 512;
        var rnd = new System.Random(12);
        // tile: 4 x 4 tiles of 128 px with a 5 px grout, cream and terracotta in a checker, each tile a little different
        var alb = new Color[N * N]; var hgt = new float[N * N]; var mask = new Color[N * N];
        Color A = Slice12Kit.Hex("#efe5d1"), B = Slice12Kit.Hex("#c97b5c"), grout = Slice12Kit.Hex("#b5aa98");
        var jit = new float[16];
        for (int i = 0; i < 16; i++) jit[i] = (float)(rnd.NextDouble() * 0.08 - 0.04);
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                int tx = x / 128, ty = y / 128, lx = x % 128, ly = y % 128;
                int edge = Mathf.Min(Mathf.Min(lx, 127 - lx), Mathf.Min(ly, 127 - ly));
                float noise = (float)(rnd.NextDouble() * 0.03);
                bool g = edge < 3;
                Color c = g ? grout : ((tx + ty) % 2 == 0 ? A : B) * (1f + jit[ty * 4 + tx]);
                c = c * (1f - noise); c.a = 1f;
                alb[y * N + x] = c;
                hgt[y * N + x] = g ? 0f : Mathf.Clamp01((edge - 2) / 5f);
                mask[y * N + x] = new Color(0f, g ? 0.55f : 1f, 0f, g ? 0.15f : 0.72f - noise * 3f);
            }
        var nrm = new Color[N * N];
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float dx = hgt[y * N + (x + 1) % N] - hgt[y * N + (x + N - 1) % N];
                float dy = hgt[((y + 1) % N) * N + x] - hgt[((y + N - 1) % N) * N + x];
                Vector3 n = new Vector3(-dx * 1.6f, -dy * 1.6f, 1f).normalized;
                nrm[y * N + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
            }
        WritePng("i12_tile_albedo", alb, N);
        WritePng("i12_tile_normal", nrm, N);
        WritePng("i12_tile_mask", mask, N);
        // wallpaper: 8 vertical stripes, cream and blush, with a thin gold pinstripe between
        var st = new Color[N * N];
        Color s1 = Slice12Kit.Hex("#f7ebe4"), s2 = Slice12Kit.Hex("#f0cdd3"), pin = Slice12Kit.Hex("#d8b46a");
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                int lx = x % 64;
                Color c = lx < 2 || lx > 61 ? pin : (x / 64) % 2 == 0 ? s1 : s2;
                float noise = (float)(rnd.NextDouble() * 0.025);
                c *= 1f - noise; c.a = 1f;
                st[y * N + x] = c;
            }
        WritePng("i12_stripe_albedo", st, N);
        AssetDatabase.Refresh();
        foreach (string n in new[] { "i12_tile_albedo", "i12_tile_normal", "i12_tile_mask", "i12_stripe_albedo" }) ImportTex(TexDir + "/" + n + ".png");
    }

    static void WritePng(string name, Color[] px, int n)
    {
        var t = new Texture2D(n, n, TextureFormat.RGBA32, false, true);
        t.SetPixels(px); t.Apply();
        File.WriteAllBytes(TexDir + "/" + name + ".png", t.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(t);
    }

    /// <summary>The town's import settings (Town12Builder / Slice12Kit 12.2): 512, crunched DXT, normals DXT5nm q85, masks linear q70, albedo q60.</summary>
    static void ImportTex(string p)
    {
        var ti = AssetImporter.GetAtPath(p) as TextureImporter;
        if (ti == null) return;
        string n = Path.GetFileNameWithoutExtension(p);
        bool normal = n.EndsWith("_normal"), mask = n.EndsWith("_mask");
        ti.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        ti.sRGBTexture = !(normal || mask);
        ti.alphaSource = mask ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
        ti.mipmapEnabled = true; ti.wrapMode = TextureWrapMode.Repeat; ti.anisoLevel = 4;
        ti.maxTextureSize = 512; ti.textureCompression = TextureImporterCompression.Compressed; ti.crunchedCompression = false;
        ti.SetPlatformTextureSettings(new TextureImporterPlatformSettings
        {
            name = "WebGL", overridden = true, maxTextureSize = 512,
            format = normal || mask ? TextureImporterFormat.DXT5Crunched : TextureImporterFormat.DXT1Crunched,
            compressionQuality = normal ? 85 : mask ? 70 : 60, textureCompression = TextureImporterCompression.Compressed,
        });
        ti.SaveAndReimport();
    }

    // ================================================================ the kit: meshes merged per group and material

    sealed class Kit
    {
        public string Id;
        public Transform Room, Racks, Props, Blocks, Lights;
        public readonly List<Vector3> Bulbs = new List<Vector3>();
        sealed class Batch { public RMB M = new RMB(); public Material Mat; public bool Lm; public ShadowCastingMode Mode; public Transform Parent; }
        readonly Dictionary<string, Batch> _b = new Dictionary<string, Batch>();
        /// <summary>The mesh builder for (group, material): <paramref name="lm"/> = lightmapped (own UV2), else lit by the probes.</summary>
        public RMB R(Material mat, bool lm = false, Transform parent = null, ShadowCastingMode mode = ShadowCastingMode.On)
        {
            parent = parent ?? (lm ? Room : Props);
            string key = parent.name + "_" + mat.name + (mode == ShadowCastingMode.ShadowsOnly ? "_so" : mode == ShadowCastingMode.Off ? "_ns" : "") + (lm ? "_lm" : "");
            if (!_b.TryGetValue(key, out var b)) _b[key] = b = new Batch { Mat = mat, Lm = lm, Mode = mode, Parent = parent };
            return b.M;
        }
        public int Vertices;
        public void Flush()
        {
            foreach (var kv in _b)
            {
                var b = kv.Value;
                if (b.M.VertexCount == 0) continue;
                Vertices += b.M.VertexCount;
                string name = "i12_" + Id + "_" + kv.Key;
                var mesh = b.M.SaveTo(MeshDir, name, b.Lm);
                var g = Slice12Kit.Object3D(name, b.Parent, mesh, new[] { b.Mat }, b.Lm, b.Mode != ShadowCastingMode.Off);
                var r = g.GetComponent<MeshRenderer>();
                r.shadowCastingMode = b.Mode;
                if (b.Mat.renderQueue >= (int)RenderQueue.Transparent) { r.shadowCastingMode = ShadowCastingMode.Off; GameObjectUtility.SetStaticEditorFlags(g, StaticEditorFlags.ReflectionProbeStatic); }
            }
            _b.Clear();
        }
    }

    // ---- shape helpers (all in world metres; "front" of an item is its local -z)

    static void Box(RMB r, Vector3 c, Vector3 s, float rad = 0.015f, Quaternion? rot = null, int seg = 1) { r.Box(c, s, rad, 0, rad <= 0.0005f ? 0 : seg, rot); }

    /// <summary>A box placed in an item's frame: <paramref name="o"/> = the item's origin and turn, <paramref name="c"/> local centre.</summary>
    static void LBox(RMB r, Matrix4x4 o, Vector3 c, Vector3 s, float rad = 0.015f, Quaternion? rot = null, int seg = 1)
    {
        Vector3 w = o.MultiplyPoint3x4(c);
        Quaternion q = o.rotation * (rot ?? Quaternion.identity);
        r.Box(w, s, rad, 0, rad <= 0.0005f ? 0 : seg, q);
    }

    static readonly Vector2[] s_Sphere = SphereProfile(6);
    static Vector2[] SphereProfile(int rings)
    {
        var p = new Vector2[rings + 1];
        for (int i = 0; i <= rings; i++) { float a = -Mathf.PI / 2f + Mathf.PI * i / rings; p[i] = new Vector2(Mathf.Cos(a) * 0.5f, Mathf.Sin(a) * 0.5f); }
        p[0].x = 0f; p[rings].x = 0f;
        return p;
    }

    /// <summary>An ellipsoid of diameters <paramref name="size"/>, optionally turned.</summary>
    static void Ball(RMB r, Vector3 c, Vector3 size, Quaternion? rot = null, int seg = 12)
    {
        r.Lathe(Matrix4x4.TRS(c, rot ?? Quaternion.identity, size), seg <= 8 ? SphereProfile(4) : s_Sphere, seg);
    }

    /// <summary>A closed cylinder standing on <paramref name="at"/> (or turned by <paramref name="rot"/>).</summary>
    static void Cyl(RMB r, Vector3 at, float radius, float h, int seg = 16, Quaternion? rot = null)
    {
        var prof = new[] { V2(0, 0), V2(radius, 0), V2(radius, 0), V2(radius, h), V2(radius, h), V2(0, h) };
        r.Lathe(Matrix4x4.TRS(at, rot ?? Quaternion.identity, Vector3.one), prof, seg);
    }

    static void Lathe(RMB r, Vector3 at, Vector2[] prof, int seg = 16, Quaternion? rot = null, Vector3? scale = null)
    {
        r.Lathe(Matrix4x4.TRS(at, rot ?? Quaternion.identity, scale ?? Vector3.one), prof, seg);
    }

    /// <summary>A torus round the local y axis (turned by <paramref name="rot"/>): ring radius <paramref name="R"/>, tube radius <paramref name="t"/>.</summary>
    static void Ring(RMB r, Vector3 c, Quaternion rot, float R, float t, int seg = 18, int tube = 6)
    {
        var prof = new Vector2[tube + 1];
        for (int i = 0; i <= tube; i++) { float a = -Mathf.PI + 2f * Mathf.PI * i / tube; prof[i] = new Vector2(R + Mathf.Cos(a) * t, Mathf.Sin(a) * t); }
        r.Lathe(Matrix4x4.TRS(c, rot, Vector3.one), prof, seg);
    }

    static Vector2 V2(float x, float y) { return new Vector2(x, y); }

    /// <summary>A hanging cloth (curtain, backdrop) along a line from a to b at the top, falling <paramref name="drop"/> metres, with soft folds.</summary>
    static void Curtain(RMB r, Vector3 a, Vector3 b, float drop, float depth, float folds)
    {
        int nu = Mathf.Max(8, Mathf.CeilToInt(Vector3.Distance(a, b) * 10f)), nv = 5;
        var grid = new Vector3[nu, nv];
        Vector3 along = (b - a), side = Vector3.Cross(Vector3.up, along.normalized);
        for (int i = 0; i < nu; i++)
            for (int j = 0; j < nv; j++)
            {
                float u = i / (float)(nu - 1), v = j / (float)(nv - 1);
                grid[i, j] = a + along * u + Vector3.down * drop * v + side * (Mathf.Sin(u * folds * Mathf.PI * 2f) * depth * (0.7f + 0.3f * v));
            }
        r.SheetArc(grid, 0.012f, 0, 2f, 2f);
    }

    // ---- reusable props

    /// <summary>A potted plant: a pot, soil and a crown of overlapping leaf balls in two greens (normals bent so the crown shades as one mass).</summary>
    static void Plant(Kit k, Vector3 at, float size, int seed = 0, bool tall = false)
    {
        if (Rooms37.Plants) Plant37.Front(at, ref size, ref tall);   // ROOMS37
        var rnd = new System.Random(seed + 7);
        float pr = 0.18f * size, ph = 0.32f * size;
        Lathe(k.R(M.terracotta), at, new[] { V2(0, 0), V2(pr * 0.78f, 0), V2(pr * 0.78f, 0), V2(pr, ph * 0.9f), V2(pr * 1.08f, ph * 0.92f), V2(pr * 1.08f, ph), V2(pr * 0.95f, ph), V2(0, ph * 0.94f) }, 16);
        if (Rooms37.Plants) { Rooms37Build.Leaves(k.R(M.leafA), k.R(M.leafB), k.R(M.woodDark), at + V(0, ph * 0.94f, 0), size, seed, tall); return; }   // ROOMS37
        var leaves = k.R(M.leafA); var light = k.R(M.leafB);
        Vector3 c = at + V(0, ph + (tall ? 0.55f : 0.28f) * size, 0);
        int from = leaves.VertexCount, from2 = light.VertexCount;
        int n = tall ? 14 : 9;
        for (int i = 0; i < n; i++)
        {
            float a = (float)rnd.NextDouble() * Mathf.PI * 2f, rr = (float)rnd.NextDouble() * 0.22f * size;
            float y = (float)(rnd.NextDouble() - 0.4) * (tall ? 0.9f : 0.35f) * size;
            float s = (0.2f + (float)rnd.NextDouble() * 0.14f) * size;
            Ball(i % 3 == 0 ? light : leaves, c + V(Mathf.Cos(a) * rr, y, Mathf.Sin(a) * rr), V(s, s * 0.85f, s), null, 8);
        }
        leaves.BendNormals(from, c, 0.5f); light.BendNormals(from2, c, 0.5f);
        if (tall) Cyl(k.R(M.woodDark), at + V(0, ph, 0), 0.015f * size, 0.6f * size, 6);
    }

    /// <summary>A framed picture on a wall: frame, a pale mat and a picture of a few coloured shapes (front faces local -z).</summary>
    static void Frame(Kit k, Vector3 c, Quaternion face, float w, float h, int seed, Material frame = null)
    {
        var o = Matrix4x4.TRS(c, face, Vector3.one);
        LBox(k.R(frame ?? M.woodDark), o, V(0, 0, 0), V(w, h, 0.05f), 0.012f);
        LBox(k.R(M.paper), o, V(0, 0, -0.028f), V(w - 0.1f, h - 0.1f, 0.01f), 0f);
        LBox(k.R(M.F(seed)), o, V(0, -h * 0.08f, -0.036f), V(w * 0.62f, h * 0.5f, 0.01f), 0f);
        LBox(k.R(M.F(seed + 3)), o, V(w * 0.12f, h * 0.14f, -0.042f), V(w * 0.3f, h * 0.3f, 0.01f), 0f);
        LBox(k.R(M.F(seed + 6)), o, V(-w * 0.16f, -h * 0.22f, -0.046f), V(w * 0.26f, h * 0.16f, 0.01f), 0f);
    }

    /// <summary>A pendant lamp hanging from the ceiling to <paramref name="y"/>: cord, shade, glowing bulb; a baked point light under it.</summary>
    static void Pendant(Kit k, float x, float z, float y, Material shade, float range = 6.5f, float intensity = 2.2f)
    {
        Box(k.R(M.iron), V(x, (H + y + 0.3f) * 0.5f, z), V(0.014f, H - y - 0.3f, 0.014f), 0f);
        if (WorldTour.World.Furn40.Lamps) Pendant40(k, x, z, y, shade);   // FURN40
        else Lathe(k.R(shade), V(x, y, z), new[] { V2(0.3f, 0f), V2(0.3f, 0f), V2(0.27f, 0.05f), V2(0.12f, 0.26f), V2(0.05f, 0.3f), V2(0.05f, 0.34f), V2(0f, 0.34f) }, 20);
        Ball(k.R(M.bulb, false, null, ShadowCastingMode.Off), V(x, y + 0.04f, z), V(0.13f, 0.15f, 0.13f), null, 10);
        BakedPoint(k, V(x, y - 0.12f, z), new Color(1f, 0.8f, 0.58f), intensity, range);
    }

    static void BakedPoint(Kit k, Vector3 p, Color c, float intensity, float range)
    {
        var g = new GameObject("Lamp"); g.transform.SetParent(k.Lights, false); g.transform.position = p;
        var l = g.AddComponent<Light>();
        l.type = LightType.Point; l.color = c; l.intensity = intensity; l.range = range;
        l.lightmapBakeType = LightmapBakeType.Baked; l.shadows = LightShadows.Soft; l.shadowRadius = 0.15f; l.bounceIntensity = 1f;
        k.Bulbs.Add(p);
    }

    /// <summary>A brass wall sconce (back plate, arm, small shade, bulb) facing local -z, with a soft baked light.</summary>
    static void Sconce(Kit k, Vector3 c, Quaternion face)
    {
        var o = Matrix4x4.TRS(c, face, Vector3.one);
        LBox(k.R(M.brass), o, V(0, 0, 0.02f), V(0.12f, 0.2f, 0.03f), 0.01f);
        LBox(k.R(M.brass), o, V(0, 0.04f, -0.1f), V(0.03f, 0.03f, 0.2f), 0.01f);
        Lathe(k.R(M.F(7)), o.MultiplyPoint3x4(V(0, 0.06f, -0.2f)), new[] { V2(0.1f, 0f), V2(0.1f, 0f), V2(0.07f, 0.16f), V2(0.07f, 0.16f), V2(0f, 0.16f) }, 14);
        Ball(k.R(M.bulb, false, null, ShadowCastingMode.Off), o.MultiplyPoint3x4(V(0, 0.08f, -0.2f)), V(0.07f, 0.08f, 0.07f), null, 8);
        BakedPoint(k, o.MultiplyPoint3x4(V(0, 0.05f, -0.3f)), new Color(1f, 0.82f, 0.6f), 0.9f, 3.5f);
    }

    /// <summary>A wall shelf unit: back board, shelves, side cheeks (front faces local -z, origin on the floor at its centre front).</summary>
    static void ShelfUnit(Kit k, Vector3 at, Quaternion face, float w, float h, float d, int shelves, Material wood, Material back = null)
    {
        if (WorldTour.World.Furn40.Shelves) { Shelf40(k, at, face, w, h, d, shelves, wood, back); return; }   // FURN40
        var o = Matrix4x4.TRS(at, face, Vector3.one);
        LBox(k.R(back ?? wood, true), o, V(0, h * 0.5f, d - 0.02f), V(w, h, 0.04f), 0.01f);
        foreach (float sx in new[] { -1f, 1f }) LBox(k.R(wood, true), o, V(sx * (w * 0.5f - 0.025f), h * 0.5f, d * 0.5f), V(0.05f, h, d), 0.012f);
        for (int i = 0; i < shelves; i++)
        {
            float y = 0.12f + i * (h - 0.2f) / Mathf.Max(1, shelves - 1);
            LBox(k.R(wood, true), o, V(0, y, d * 0.5f), V(w - 0.06f, 0.04f, d), 0.01f);
        }
    }

    // ================================================================ the room shell (every shop)

    sealed class Theme
    {
        public string Id, Sign, Keeper, PanelHex, Bg, MirrorRoom;
        public Material Floor, Walls, BackWall, Wainscot, Trim, Panel, Shade;
        public float MirrorX = -1.8f;
        public bool Mirror = true;
        public Vector2[] Pendants;
    }

    static Theme ThemeOf(string id)
    {
        var t = new Theme { Id = id, Sign = ShopRules.ById(id).Sign };
        switch (id)
        {
            case ShopRules.Boutique:
                t.Keeper = "Folk12_Mom"; t.Bg = "#3b2a2c"; t.MirrorX = 0.2f;
                t.Floor = Pbr("i12_floor_boutique", "wood", Slice12Kit.Hex("#ead2b4"), 1.6f, 0.8f, 1.1f);
                t.Walls = Pbr("i12_wall_boutique", "plaster", Color.white, 1.6f, 0.4f, 0.5f, "i12_stripe_albedo");
                t.BackWall = t.Walls;
                t.Wainscot = Paint("i12_wainscot_boutique", "#f2cfd7", 0.4f);
                t.Trim = M.paintWhite;
                t.Panel = Paint("i12_signpanel_boutique", "#9fe0c8", 0.4f);
                t.Shade = M.gold;
                t.Pendants = new[] { V2(-2.8f, -1.2f), V2(2.8f, -1.2f), V2(-2.8f, 2.6f), V2(2.8f, 2.6f) };
                break;
            case ShopRules.Furniture:
                t.Keeper = "Folk12_Dad"; t.Bg = "#33302a"; t.Mirror = false;
                t.Floor = Pbr("i12_floor_furniture", "wood", Slice12Kit.Hex(Rooms37.C("#c48d5c", Rooms37.FloorFurniture)), 2f, 0.9f, 1f);
                t.Walls = Pbr("i12_wall_furniture", "plaster", Slice12Kit.Hex(Rooms37.C("#efe2cc", Rooms37.WallFurniture)), 2.5f, 0.5f, 0.5f);
                t.BackWall = Pbr("i12_brick_furniture", "brick_tan", Slice12Kit.Hex("#f2e4d4"), 2.2f, 1f, 0.8f);
                t.Wainscot = Paint("i12_wainscot_furniture", "#a8bf9f", 0.35f);
                t.Trim = M.paintWhite;
                t.Panel = Paint("i12_signpanel_furniture", "#e9c46a", 0.4f);
                t.Shade = M.F(7);
                t.Pendants = new[] { V2(-2.6f, -1.6f), V2(2.6f, -1.6f), V2(-3.0f, 2.6f), V2(3.0f, 2.6f) };
                break;
            case ShopRules.Music:
                t.Keeper = "Crew12_Orange"; t.Bg = "#241d24";
                t.Floor = Pbr("i12_floor_music", "wood", Slice12Kit.Hex(Rooms37.C("#93613d", Rooms37.FloorMusic)), 2f, 0.9f, 1.1f);
                t.Walls = Pbr("i12_wall_music", "brick_red", Slice12Kit.Hex("#f4dccd"), 2.2f, 1f, 0.8f);
                t.BackWall = t.Walls;
                t.Wainscot = Rooms37.Colours ? Paint("i12_wainscot_music37", Rooms37.WainMusic, 0.4f) : Pbr("i12_wainscot_music", "wood", Slice12Kit.Hex("#5a3a2a"), 2f, 0.8f, 0.9f);
                t.Trim = Paint("i12_trim_music", "#2d2a33", 0.4f);
                t.Panel = Paint("i12_signpanel_music", "#e8648c", 0.4f);
                t.Shade = M.iron;
                t.Pendants = new[] { V2(-2.8f, -1.2f), V2(1.0f, -1.6f), V2(Pol35Build.MusicLampX, 2.6f) };   // BUILD35
                break;
            default:
                t.Keeper = "Folk12_Grandma"; t.Bg = "#26332e";
                t.Floor = Pbr("i12_floor_pets", "i12_tile", Rooms37.Colours ? Slice12Kit.Hex(Rooms37.FloorPets) : Color.white, 1.6f, 1f, 1f);
                t.Walls = Pbr("i12_wall_pets", "plaster", Slice12Kit.Hex(Rooms37.C("#d2ecdf", Rooms37.WallPets)), 2.5f, 0.5f, 0.5f);
                t.BackWall = t.Walls;
                t.Wainscot = Paint("i12_wainscot_pets", "#f3b48c", 0.35f);
                t.Trim = M.paintWhite;
                t.Panel = Paint("i12_signpanel_pets", "#ffbb9a", 0.4f);
                t.Shade = M.lacquer[5];
                t.Pendants = new[] { V2(-2.8f, -1.2f), V2(2.8f, -1.6f), V2(-3.0f, 2.6f), V2(Pol35Build.PetsPendantX, 2.8f) };   // POL35
                break;
        }
        return t;
    }

    static Theme s_Theme40;   // FURN40
    static void Shell(Kit k, Theme t)
    {
        // floor, the walls (back and east solid, west with three clerestory windows), wainscot with raised panels, skirting, cornice, ceiling
        s_Theme40 = t;
        if (WorldTour.World.Furn40.Floors) t.Floor = Floor40(t.Id);   // FURN40
        if (WorldTour.World.Furn40.Walls && (t.Id == ShopRules.Furniture || t.Id == ShopRules.Pets)) { bool same = t.BackWall == t.Walls; t.Walls = Wall40(t.Id == ShopRules.Pets ? 1 : 0, t.Id); if (same) t.BackWall = t.Walls; }   // FURN40
        Box(k.R(t.Floor, true), V(0, -0.06f, 0.1f), V(13.4f, 0.12f, 13.6f), 0f);
        Box(k.R(t.BackWall, true), V(0, H * 0.5f, WallIn + 0.15f), V(13.6f, H, 0.3f), 0f);
        Box(k.R(t.Walls, true), V(WallIn + 0.15f, H * 0.5f, 0.1f), V(0.3f, H, 13.6f), 0f);
        float[] winZ = { -3.8f, -0.4f, 3.0f }; const float winW = 1.5f, sill = 2.75f, head = 4.0f;
        var west = k.R(t.Walls, true);
        Box(west, V(-WallIn - 0.15f, sill * 0.5f, 0.1f), V(0.3f, sill, 13.6f), 0f);
        Box(west, V(-WallIn - 0.15f, (head + H) * 0.5f, 0.1f), V(0.3f, H - head, 13.6f), 0f);
        float z0 = -6.6f;
        foreach (float wz in winZ.Concat(new[] { 6.8f }))
        {
            float z1 = wz < 6f ? wz - winW * 0.5f : 6.8f;
            if (z1 > z0) Box(west, V(-WallIn - 0.15f, (sill + head) * 0.5f, (z0 + z1) * 0.5f), V(0.3f, head - sill, z1 - z0), 0f);
            z0 = wz + winW * 0.5f;
        }
        foreach (float wz in winZ)
        {
            // frame, sill, a cross bar, and the bright daylight just outside (it lights the bake, casts nothing)
            var fr = k.R(t.Trim);
            Box(fr, V(-WallIn + 0.02f, sill - 0.04f, wz), V(0.16f, 0.08f, winW + 0.2f), 0.015f);
            Box(fr, V(-WallIn + 0.0f, head + 0.04f, wz), V(0.12f, 0.08f, winW + 0.2f), 0.015f);
            foreach (float s in new[] { -1f, 1f }) Box(fr, V(-WallIn + 0.0f, (sill + head) * 0.5f, wz + s * (winW * 0.5f + 0.04f)), V(0.12f, head - sill + 0.08f, 0.08f), 0.015f);
            Box(fr, V(-WallIn - 0.12f, (sill + head) * 0.5f, wz), V(0.04f, head - sill, 0.05f), 0.01f);
            Box(fr, V(-WallIn - 0.12f, sill + (head - sill) * 0.62f, wz), V(0.04f, 0.05f, winW), 0.01f);
            Box(k.R(M.glass), V(-WallIn - 0.15f, (sill + head) * 0.5f, wz), V(0.01f, head - sill, winW), 0f);
            Box(k.R(M.daylight, false, k.Room, ShadowCastingMode.Off), V(-WallIn - 0.9f, (sill + head) * 0.5f, wz), V(0.02f, head - sill + 0.6f, winW + 0.8f), 0f);
        }
        var wain = k.R(t.Wainscot, true); var trim = k.R(t.Trim, true);
        // back wall and east wall wainscot (the west wall too, below the windows)
        Box(wain, V(0, 0.55f, WallIn - 0.02f), V(13f, 1.1f, 0.04f), 0f);
        Box(wain, V(WallIn - 0.02f, 0.55f, 0.1f), V(0.04f, 1.1f, 13f), 0f);
        Box(wain, V(-WallIn + 0.02f, 0.55f, 0.1f), V(0.04f, 1.1f, 13f), 0f);
        for (float x = -6f; x <= 6.01f; x += 1.2f) Box(wain, V(x, 0.58f, WallIn - 0.05f), V(0.9f, 0.62f, 0.03f), 0.01f);
        for (float z = -5.8f; z <= 6.01f; z += 1.2f) { Box(wain, V(WallIn - 0.05f, 0.58f, z), V(0.03f, 0.62f, 0.9f), 0.01f); Box(wain, V(-WallIn + 0.05f, 0.58f, z), V(0.03f, 0.62f, 0.9f), 0.01f); }
        Box(trim, V(0, 1.13f, WallIn - 0.05f), V(13f, 0.06f, 0.08f), 0.02f);
        Box(trim, V(WallIn - 0.05f, 1.13f, 0.1f), V(0.08f, 0.06f, 13f), 0.02f);
        Box(trim, V(-WallIn + 0.05f, 1.13f, 0.1f), V(0.08f, 0.06f, 13f), 0.02f);
        Box(trim, V(0, 0.07f, WallIn - 0.04f), V(13f, 0.14f, 0.06f), 0.01f);
        Box(trim, V(WallIn - 0.04f, 0.07f, 0.1f), V(0.06f, 0.14f, 13f), 0.01f);
        Box(trim, V(-WallIn + 0.04f, 0.07f, 0.1f), V(0.06f, 0.14f, 13f), 0.01f);
        // cornice: a stepped moulding round the top
        foreach (var (c, s) in new[] { (V(0, H - 0.1f, WallIn - 0.1f), V(13f, 0.2f, 0.2f)), (V(WallIn - 0.1f, H - 0.1f, 0.1f), V(0.2f, 0.2f, 13f)), (V(-WallIn + 0.1f, H - 0.1f, 0.1f), V(0.2f, 0.2f, 13f)) })
        {
            Box(trim, c, s, 0.05f, null, 2);
            Box(trim, c + V(0, -0.15f, 0), V(s.x > 1f ? s.x : 0.12f, 0.06f, s.z > 1f ? s.z : 0.12f), 0.02f);
        }
        // the ceiling: one quad facing down (the camera above never sees it; it closes the room for the bake and the close-ups)
        CeilingQuad(k, t);
        // what keeps the room in indirect light: a roof, a fascia over the shop window and its bars, all shadow-only (invisible to the camera above)
        var so = k.R(M.shadow, false, k.Room, ShadowCastingMode.ShadowsOnly);
        Box(so, V(0, H + 0.2f, 0.1f), V(14.2f, 0.4f, 14f), 0f);
        Box(so, V(0, H - 0.35f, -6.65f), V(13.6f, 0.7f, 0.3f), 0f);
        Box(so, V(0, 3.0f, -6.62f), V(13.4f, 0.08f, 0.08f), 0f);
        foreach (float x in new[] { -5.0f, -3.4f, -1.8f, 1.8f, 3.4f, 5.0f }) Box(so, V(x, 2.0f, -6.62f), V(0.1f, 3.6f, 0.1f), 0f);
        // the shop front from inside: corner piers, the window bay ledges either side of the doorway with their back boards
        foreach (float s in new[] { -1f, 1f })
        {
            if (!Rooms37.NoFrame) Box(k.R(t.Trim, true), V(s * 6.45f, H * 0.5f, -6.5f), V(0.5f, H, 0.5f), 0.04f, null, 2);
            float cx = s * 4.1f;
            Box(k.R(M.woodDark, true), V(cx, 0.38f, -6.3f), V(4.4f, 0.76f, 0.75f), 0.03f, null, 2);
            Box(k.R(M.woodPale, true), V(cx, 0.78f, -6.3f), V(4.5f, 0.05f, 0.82f), 0.02f);
            Box(k.R(t.Trim, true), V(cx, 0.74f, -5.9f), V(4.5f, 0.06f, 0.05f), 0.015f);
        }
        // the sign high on the back wall: a panel in a frame, the shop's name in the sign font
        float sx = Pol35Build.SignX(t.Id, t.MirrorX > 0f ? 0.2f : 0f), sw = t.Id == ShopRules.Boutique ? 4.2f : 5.0f;   // POL35
        Box(k.R(t.Panel, true), V(sx, 3.55f, 6.4f), V(sw, 0.95f, 0.16f), 0.04f, null, 2);
        Box(k.R(M.gold), V(sx, 3.55f, 6.44f), V(sw + 0.16f, 1.1f, 0.1f), 0.03f, null, 2);
        var text = ShopSign.Text(k.Racks, t.Sign, V(sx, 3.55f, 6.4f - 0.08f - 0.03f), new Vector2(sw - 0.5f, 0.68f), Slice12Kit.Hex("#2b2350"));
        var bold = AssetDatabase.LoadAssetAtPath<Material>("Assets/World/Art12/Town12/t12_sign_bold.mat");
        if (bold != null) text.GetComponent<TMPro.TextMeshPro>().fontSharedMaterial = bold;
        Rooms37Build.Lettering(text, new Vector2(sw - 0.5f, 0.68f));   // ROOMS37
        foreach (var p in t.Pendants) Pendant(k, p.x, p.y, 3.25f, t.Shade);
    }

    static void CeilingQuad(Kit k, Theme t)
    {
        float y = H - 0.002f, x0 = -6.5f, x1 = 6.5f, za = -6.6f, zb = 6.5f;
        var mesh = new Mesh { name = "i12_" + k.Id + "_ceiling" };
        mesh.vertices = new[] { V(x0, y, za), V(x1, y, za), V(x0, y, zb), V(x1, y, zb) };
        mesh.normals = new[] { Vector3.down, Vector3.down, Vector3.down, Vector3.down };
        mesh.uv = new[] { new Vector2(x0, za), new Vector2(x1, za), new Vector2(x0, zb), new Vector2(x1, zb) };
        mesh.uv2 = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
        mesh.triangles = new[] { 0, 1, 2, 2, 1, 3 };
        mesh.RecalculateBounds(); mesh.RecalculateTangents();
        var saved = Slice12Kit.SaveMeshTo(mesh, MeshDir, mesh.name);
        var g = Slice12Kit.Object3D("Ceiling", k.Room, saved, new[] { M.ceiling }, true, false, 0.5f);
        g.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
    }

    /// <summary>The counter at the right front (where the live one stands), a till, a lamp, a plant and a few things on it, and its blocker line.</summary>
    static void Counter(Kit k, Theme t)
    {
        if (WorldTour.World.Furn40.Counters) Counter40(k, t);   // FURN40
        else {
        Box(k.R(t.Wainscot, true), V(4.9f, 0.5f, -2.45f), V(0.75f, 1.0f, 3.5f), 0.04f, null, 2);
        if (Rooms37.Furniture) Rooms37Build.CounterFront(k.R(t.Trim), k.R(M.brass), 4.53f, -4.1f, -0.75f);   // ROOMS37
        else for (float z = -3.9f; z <= -1.0f; z += 0.72f) Box(k.R(t.Trim), V(4.51f, 0.5f, z + 0.36f), V(0.03f, 0.7f, 0.56f), 0.01f);
        Box(k.R(M.stone, true), V(4.85f, 1.03f, -2.45f), V(0.95f, 0.06f, 3.7f), 0.02f, null, 2);
        }
        Box(k.R(M.black), V(4.95f, 1.18f, -2.0f), V(0.42f, 0.24f, 0.4f), 0.04f, null, 2);
        Box(k.R(M.black), V(4.8f, 1.4f, -2.0f), V(0.05f, 0.24f, 0.36f), 0.02f, Quaternion.Euler(0, 0, -18f));
        Box(k.R(M.lacquer[5]), V(4.776f, 1.4f, -2.0f), V(0.01f, 0.19f, 0.3f), 0f, Quaternion.Euler(0, 0, -18f));
        Plant(k, V(4.95f, 1.06f, -3.9f), 0.9f, 3);
        if (WorldTour.World.Furn40.Lamps) CounterLamp40(k, t);   // FURN40
        else {
        Lathe(k.R(M.brass), V(5.0f, 1.06f, -0.95f), new[] { V2(0.08f, 0f), V2(0.08f, 0f), V2(0.02f, 0.05f), V2(0.015f, 0.4f), V2(0f, 0.4f) }, 10);
        Lathe(k.R(t.Shade == M.iron ? M.F(7) : t.Shade), V(5.0f, 1.42f, -0.95f), new[] { V2(0.16f, 0f), V2(0.16f, 0f), V2(0.1f, 0.16f), V2(0.1f, 0.16f), V2(0f, 0.16f) }, 14);
        }
        Ball(k.R(M.bulb, false, null, ShadowCastingMode.Off), V(5.0f, 1.47f, -0.95f), V(0.08f, 0.08f, 0.08f), null, 8);
        BakedPoint(k, V(4.8f, 1.6f, -1.0f), new Color(1f, 0.8f, 0.55f), 0.8f, 3.5f);
        // paper bags under the till end
        for (int i = 0; i < 3; i++) Box(k.R(M.F(i * 4 + 1)), V(4.85f, 1.18f + 0.0f, -2.75f - i * 0.22f), V(0.3f, 0.24f, 0.16f), 0.01f, Yaw(8f * i));
        PlaceKit.BlockLine(k.Blocks, new Vector2(4.9f, -0.7f), new Vector2(4.9f, -4.0f), 0.55f);
        // a wall shelf over it with boxes and jars, and a round clock
        if (WorldTour.World.Furn40.Shelves) WallShelf40(k);   // FURN40
        else {
        Box(k.R(M.woodDark, true), V(6.32f, 2.55f, -2.45f), V(0.32f, 0.05f, 3.2f), 0.015f);
        }
        var rnd = new System.Random(k.Id.Length);
        for (float z = -3.9f; z <= -1.1f; z += 0.42f)
        {
            float hh = 0.16f + (float)rnd.NextDouble() * 0.16f;
            if (rnd.Next(3) == 0) Cyl(k.R(M.glass), V(6.32f, 2.58f, z), 0.08f, hh, 12);
            else Box(k.R(M.F(rnd.Next(12))), V(6.32f, 2.58f + hh * 0.5f, z), V(0.24f, hh, 0.3f), 0.015f);
        }
        Cyl(k.R(M.paper), V(6.46f, 3.25f, -2.45f), 0.3f, 0.05f, 24, Quaternion.Euler(0, 0, 90f));
        Ring(k.R(M.brass), V(6.43f, 3.25f, -2.45f), Quaternion.Euler(0, 0, 90f), 0.31f, 0.025f, 24, 6);
        Box(k.R(M.black), V(6.4f, 3.29f, -2.45f), V(0.01f, 0.16f, 0.02f), 0f);
        Box(k.R(M.black), V(6.4f, 3.25f, -2.40f), V(0.01f, 0.02f, 0.12f), 0f);
    }

    /// <summary>The shopkeeper: the live "Shopkeeper" holder at (6, -2.6) with a CHAR12 person (queued, shared mesh) and the talk marker, and the live blocker.</summary>
    static void Keeper(Kit k, Theme t)
    {
        var keeper = new GameObject("Shopkeeper").transform;
        keeper.SetParent(k.Props, false);
        keeper.position = V(6.0f, 0, -2.6f);
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(CharDir + "/" + t.Keeper + ".prefab");
        if (src == null) throw new Exception("no CHAR12 prefab " + t.Keeper);
        var fig = (GameObject)PrefabUtility.InstantiatePrefab(src, keeper);
        fig.transform.localPosition = Vector3.zero;
        fig.transform.localRotation = Quaternion.Euler(0, 270f, 0);   // facing west, into the shop
        var mk = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(WorldArtBuilder.MarkerPrefab), keeper);
        mk.transform.localPosition = V(0, 3.65f, 0);
        Blob(keeper, 0.75f);
        PlaceKit.Block(k.Blocks, 6.0f, -2.6f, 0.45f);
    }

    static Mesh s_BlobMesh;
    static void Blob(Transform parent, float size)
    {
        if (s_BlobMesh == null) { var q = new RMB(); q.Quad(Vector3.zero, 1f); s_BlobMesh = q.SaveTo(MeshDir, "i12_blob_quad", false); }
        var mat = AssetDatabase.LoadAssetAtPath<Material>(Slice12Kit.MatDir + "/s12_contact_shadow.mat");
        if (mat == null) return;
        var g = new GameObject("ContactShadow12"); g.transform.SetParent(parent, false);
        g.transform.localPosition = V(0, 0.012f, 0); g.transform.localScale = V(size, 1f, size);
        g.AddComponent<MeshFilter>().sharedMesh = s_BlobMesh;
        var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat;
        r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off;
    }

    /// <summary>The mat at the front ("DoorOut", 0,0,-5, 3 x 1.5 m as the live one): coir with a border and OUT in the sign font, flat on it.</summary>
    static void Mat(Kit k)
    {
        var door = new GameObject("DoorOut"); door.transform.position = V(0, 0, -5.0f);
        if (WorldTour.World.Furn40.Rugs) Mat40(k);   // FURN40
        else {
        Box(k.R(M.F(8)), V(0, 0.018f, -5.0f), V(3.0f, 0.036f, 1.5f), 0.015f);
        Box(k.R(M.coir), V(0, 0.03f, -5.0f), V(2.7f, 0.036f, 1.2f), 0.012f);
        }
        var t = ShopSign.Text(door.transform, "OUT", V(0, 0.06f, 0), new Vector2(1.4f, 0.55f), Slice12Kit.Hex("#f7efe0"));
        t.transform.localRotation = Quaternion.Euler(90f, 0, 0);
        Rooms37Build.Lettering(t, new Vector2(1.4f, 0.55f));   // ROOMS37
    }

    /// <summary>The mirror on the back wall (the live "Mirror" at x, z 6.3, its Stand at z 3.4): a gold frame with a crest, real reflecting glass, a round try-on rug.</summary>
    static void Mirror(Kit k, float x, float w = 2.4f, float h = 3.1f)
    {
        var mirror = new GameObject("Mirror"); mirror.transform.SetParent(k.Racks, false); mirror.transform.position = V(x, 0, 6.3f);
        var stand = new GameObject("Stand"); stand.transform.SetParent(mirror.transform, false); stand.transform.position = V(x, 0, 3.4f);
        float cy = 0.15f + h * 0.5f;
        Box(k.R(M.mirror), V(x, cy, 6.43f), V(w - 0.2f, h - 0.2f, 0.02f), 0f);
        var shine = k.R(M.paper, false, null, ShadowCastingMode.Off);
        Box(shine, V(x - w * 0.22f, cy + 0.2f, 6.415f), V(0.16f, h * 0.55f, 0.005f), 0f, Quaternion.Euler(0, 0, 18f));
        Box(shine, V(x - w * 0.08f, cy + 0.05f, 6.415f), V(0.06f, h * 0.4f, 0.005f), 0f, Quaternion.Euler(0, 0, 18f));
        var g = k.R(M.gold);
        foreach (float s in new[] { -1f, 1f })
        {
            Box(g, V(x + s * (w * 0.5f - 0.06f), cy, 6.4f), V(0.14f, h, 0.1f), 0.04f, null, 2);
            Box(g, V(x, cy + s * (h * 0.5f - 0.06f), 6.4f), V(w, 0.14f, 0.1f), 0.04f, null, 2);
        }
        Ball(g, V(x, cy + h * 0.5f + 0.1f, 6.4f), V(0.5f, 0.3f, 0.12f), null, 12);
        Ball(g, V(x, cy + h * 0.5f + 0.27f, 6.4f), V(0.16f, 0.16f, 0.12f), null, 10);
        if (WorldTour.World.Furn40.Rugs) RoundRug40(k, M.F(3), M.F(7), V(x, 0, 3.4f), 0.8f, 0.016f);   // FURN40
        else {
        Cyl(k.R(M.F(3)), V(x, 0.005f, 3.4f), 0.75f, 0.02f, 28);
        Ring(k.R(M.F(7)), V(x, 0.02f, 3.4f), Quaternion.identity, 0.75f, 0.03f, 28, 6);
        }
        Sconce(k, V(x - w * 0.5f - 0.45f, 2.3f, 6.45f), Quaternion.identity);
        Sconce(k, V(x + w * 0.5f + 0.45f, 2.3f, 6.45f), Quaternion.identity);
        PlaceKit.BlockLine(k.Blocks, new Vector2(x - 1.3f, 6.0f), new Vector2(x + 1.3f, 6.0f), 0.3f);
    }

    static Transform RackEmpty(Kit k, string key, Vector3 at, Vector3 stand)
    {
        var r = new GameObject("Rack_" + key).transform; r.SetParent(k.Racks, false); r.position = at;
        var s = new GameObject("Stand").transform; s.SetParent(r, false); s.position = stand;
        return r;
    }

    /// <summary>The round display stand ("Preview" at its top, its "Stand" beside it), as the live one but in wood and brass.</summary>
    static void PreviewStand(Kit k, Vector3 at)
    {
        if (WorldTour.World.Furn40.Layout) Stand40(k, at);   // FURN40
        else {
        Lathe(k.R(M.woodDark, true), at, new[] { V2(0, 0), V2(1.2f, 0), V2(1.2f, 0), V2(1.2f, 0.16f), V2(1.15f, 0.2f), V2(1.15f, 0.2f), V2(0, 0.2f) }, 40);
        Ring(k.R(M.brass), at + V(0, 0.2f, 0), Quaternion.identity, 1.13f, 0.025f, 40, 6);
        Cyl(k.R(M.F(1)), at + V(0, 0.2f, 0), 1.08f, 0.02f, 40);
        }
        var prev = new GameObject("Preview"); prev.transform.position = at + V(0, 0.24f, 0);
        var s = new GameObject("Stand"); s.transform.SetParent(prev.transform, false); s.transform.position = at + V(-2.0f, 0, -0.6f);
        PlaceKit.Block(k.Blocks, at.x, at.z, 1.25f);
    }

    static void HomeStockOf(params string[] cats)
    {
        var hs = new GameObject("HomeStock").AddComponent<HomeStock>();
        var list = new List<HomePrefab>();
        foreach (string c in cats)
            foreach (HomePiece p in HomeCatalogue.InCategory(c))
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(InteriorHomeBuilder.PieceDir + "/" + p.Id.Replace(':', '_') + ".prefab");
                if (prefab != null) list.Add(new HomePrefab { id = p.Id, prefab = prefab });
                else Debug.LogWarning("[int12] no home piece prefab for " + p.Id);
            }
        hs.pieces = list.ToArray();
    }

    // ================================================================ the four shops

    static void Build(string id, bool bake)
    {
        s_Log.Clear();
        var t0 = DateTime.Now;
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var k = new Kit { Id = id };
        var world = new GameObject("World").transform;
        k.Room = Child("Room", world); k.Racks = Child("Racks", world); k.Props = Child("Props", world); k.Blocks = Child("Blockers", world); k.Lights = Child("Lights12", world);
        Theme t = ThemeOf(id);
        Shell(k, t);
        Counter(k, t);
        Mat(k);
        if (t.Mirror) Mirror(k, t.MirrorX, id == ShopRules.Boutique ? 2.4f : 2.2f, id == ShopRules.Boutique ? 3.2f : 2.9f);
        switch (id)
        {
            case ShopRules.Boutique: Boutique(k); break;
            case ShopRules.Furniture: Furniture(k); break;
            case ShopRules.Music: Music(k); break;
            default: Pets(k); break;
        }
        k.Flush();
        Keeper(k, t);
        Contract(k, t);
        Lighting(k, t);
        Rooms37Build.NearWall(new Rooms37Build.Spec   // ROOMS37: the fourth wall and the beams
        {
            Parent = world, Prefix = "i12_nw37_" + id, MeshDir = MeshDir, FaceZ = -6.6f, XMin = -WallIn, XMax = WallIn, Height = H, FarZ = WallIn,
            WindowX = new[] { -3.9f, 3.9f }, WindowWidth = 3.4f, Sill = 1.0f, Head = 3.2f, Wall = t.Walls, Wain = t.Wainscot, Trim = t.Trim, Door = t.Wainscot,
            Glass = M.daylight, Brass = M.brass, Beam = M.woodDark, Art = M.F(3), Art2 = M.F(10), Pot = M.terracotta, LeafA = M.leafA, LeafB = M.leafB, Wood = M.woodDark,
        });
        string path = ScenePathOf(id);
        SaveScene(scene, path);
        if (bake)
        {
            Lightmapping.lightingSettings = Settings();
            if (!Lightmapping.Bake()) throw new Exception(id + " bake failed");
            SaveScene(scene, path);
        }
        int renderers = UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;
        Debug.Log("WT_INT12 shop=" + id + " vertices=" + k.Vertices + " renderers=" + renderers + " lights=" + k.Bulbs.Count
            + " lightmaps=" + LightmapSettings.lightmaps.Length + " lmsize=" + (LightmapSettings.lightmaps.Length > 0 && LightmapSettings.lightmaps[0].lightmapColor != null ? LightmapSettings.lightmaps[0].lightmapColor.width : 0)
            + " seconds=" + (DateTime.Now - t0).TotalSeconds.ToString("0") + " " + string.Join(" ", s_Log));
    }

    static Transform Child(string name, Transform parent) { var g = new GameObject(name).transform; g.SetParent(parent, false); return g; }

    static void SaveScene(Scene scene, string path)
    {
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene, path)) throw new Exception("could not save " + path);
        if (File.ReadAllText(path).Contains("--- !u!115 ")) throw new Exception(path + " has an embedded MonoScript");
    }

    // ---------------------------------------------------------------- boutique

    static void Boutique(Kit k)
    {
        // back wall, left to right: hats, hair, (mirror), glasses, bags: positions and blockers as the live room
        RackEmpty(k, AvatarCatalogue.Hat, V(-4.9f, 0, 6.2f), V(-4.9f, 0, 4.4f));
        ShelfUnit(k, V(-4.9f, 0, 6.0f), Quaternion.identity, 2.3f, 2.6f, 0.45f, 4, M.woodPale);
        for (int s = 0; s < 3; s++)
            for (int i = 0; i < 4; i++)
            {
                Vector3 p = V(-5.75f + i * 0.56f, 0.12f + (s + 1) * 0.8f + 0.02f, 6.2f);
                var m = M.F(i * 3 + s * 5 + 1);
                if ((i + s) % 2 == 0) Lathe(k.R(m), p, new[] { V2(0, 0), V2(0.22f, 0), V2(0.22f, 0.012f), V2(0.12f, 0.02f), V2(0.11f, 0.14f), V2(0.07f, 0.17f), V2(0f, 0.17f) }, 18);
                else Lathe(k.R(m), p, new[] { V2(0, 0), V2(0.15f, 0), V2(0.16f, 0.03f), V2(0.15f, 0.12f), V2(0.1f, 0.19f), V2(0f, 0.2f) }, 18);
                Ring(k.R(M.F(i + s + 7)), p + V(0, 0.04f, 0), Quaternion.identity, (i + s) % 2 == 0 ? 0.115f : 0.155f, 0.012f, 18, 4);
            }
        PlaceKit.BlockLine(k.Blocks, new Vector2(-6.0f, 6.0f), new Vector2(-3.8f, 6.0f), 0.3f);

        RackEmpty(k, AvatarCatalogue.Hair, V(-2.55f, 0, 6.2f), V(-2.55f, 0, 4.4f));
        if (WorldTour.World.Furn40.Shelves) Display40(k, V(-2.55f, 0.45f, 6.25f), 2.3f, 0.9f, 0.45f, 3);   // FURN40
        else {
        Box(k.R(M.paintWhite, true), V(-2.55f, 0.45f, 6.25f), V(2.3f, 0.9f, 0.45f), 0.03f, null, 2);
        }
        for (int i = 0; i < 3; i++) Box(k.R(M.gold), V(-3.25f + i * 0.7f, 0.65f, 6.02f), V(0.16f, 0.03f, 0.03f), 0.01f);
        Box(k.R(M.woodPale, true), V(-2.55f, 1.7f, 6.4f), V(2.3f, 0.04f, 0.3f), 0.01f);
        Material[] hair = { M.hairDark, M.hairBlonde, M.hairRed, M.hairBrown };
        for (int i = 0; i < 4; i++)
        {
            float x = -3.4f + i * 0.57f; Vector3 b = V(x, 0.9f, 6.2f);
            Lathe(k.R(M.display), b, new[] { V2(0, 0), V2(0.09f, 0), V2(0.09f, 0.02f), V2(0.05f, 0.05f), V2(0.045f, 0.22f), V2(0f, 0.22f) }, 12);
            Ball(k.R(M.display), b + V(0, 0.36f, 0), V(0.26f, 0.32f, 0.27f), null, 12);
            var hm = k.R(hair[i]);
            Ball(hm, b + V(0, 0.4f, 0.02f), V(0.3f, 0.3f, 0.3f), null, 12);
            if (i % 2 == 0) Ball(hm, b + V(0, 0.22f, 0.08f), V(0.24f, 0.4f, 0.16f), null, 10);
            else Ball(hm, b + V(0, 0.58f, 0.03f), V(0.14f, 0.13f, 0.14f), null, 10);
        }
        Frame(k, V(-2.55f, 2.35f, 6.46f), Quaternion.identity, 0.9f, 0.7f, 1, M.gold);
        PlaceKit.BlockLine(k.Blocks, new Vector2(-3.8f, 6.0f), new Vector2(-1.3f, 6.0f), 0.3f);

        RackEmpty(k, AvatarCatalogue.Glasses, V(3.0f, 0, 6.2f), V(3.0f, 0, 4.4f));
        if (WorldTour.World.Furn40.Shelves) Display40(k, V(3.0f, 0.42f, 6.2f), 2.2f, 0.84f, 0.55f, 3);   // FURN40
        else {
        Box(k.R(M.paintWhite, true), V(3.0f, 0.42f, 6.2f), V(2.2f, 0.84f, 0.55f), 0.03f, null, 2);
        }
        Box(k.R(M.glass), V(3.0f, 1.25f, 6.2f), V(2.1f, 0.8f, 0.5f), 0f);
        Box(k.R(M.woodPale), V(3.0f, 1.66f, 6.2f), V(2.2f, 0.04f, 0.55f), 0.01f);
        foreach (float y in new[] { 0.86f, 1.22f })
            for (int i = 0; i < 5; i++)
            {
                Vector3 p = V(2.25f + i * 0.38f, y + 0.07f, 6.1f);
                var gm = k.R(M.L(i + (y > 1f ? 3 : 0)));
                Ring(gm, p + V(-0.06f, 0, 0), Quaternion.Euler(90f, 0, 0), 0.05f, 0.008f, 14, 4);
                Ring(gm, p + V(0.06f, 0, 0), Quaternion.Euler(90f, 0, 0), 0.05f, 0.008f, 14, 4);
                Box(gm, p, V(0.03f, 0.012f, 0.012f), 0f);
            }
        Frame(k, V(3.0f, 2.4f, 6.46f), Quaternion.identity, 0.9f, 0.7f, 4, M.gold);
        PlaceKit.BlockLine(k.Blocks, new Vector2(1.8f, 6.0f), new Vector2(4.2f, 6.0f), 0.3f);

        RackEmpty(k, AvatarCatalogue.Bag, V(5.15f, 0, 6.2f), V(5.15f, 0, 4.4f));
        Cyl(k.R(M.brass), V(4.2f, 2.3f, 6.25f), 0.02f, 1.9f, 8, Quaternion.Euler(0, 0, -90f));
        for (int i = 0; i < 4; i++)
        {
            float x = 4.5f + i * 0.45f; var bm = k.R(M.F(new[] { 3, 10, 6, 4 }[i]));
            Box(bm, V(x, 1.75f, 6.25f), V(0.36f, 0.32f, 0.14f), 0.05f, null, 2);
            Ring(bm, V(x, 2.0f, 6.25f), Quaternion.Euler(90f, 0, 0), 0.14f, 0.012f, 16, 4);
        }
        if (WorldTour.World.Furn40.Showroom) Pouffe40(k, V(5.15f, 0.25f, 5.95f), 1.5f, 0.5f, 0.6f, M.F(1));   // FURN40
        else {
        Box(k.R(M.F(1), true), V(5.15f, 0.25f, 5.95f), V(1.5f, 0.5f, 0.6f), 0.12f, null, 2);
        }
        for (int i = 0; i < 3; i++) Box(k.R(M.F(i * 2 + 5)), V(4.7f + i * 0.45f, 0.65f, 6.0f), V(0.34f, 0.3f, 0.16f), 0.05f, Yaw(-8f + i * 9f), 2);
        PlaceKit.BlockLine(k.Blocks, new Vector2(4.2f, 6.0f), new Vector2(6.0f, 6.0f), 0.3f);

        // left wall: tops on a chrome rail, bottoms folded on shelves
        RackEmpty(k, AvatarCatalogue.Top, V(-5.7f, 0, 3.2f), V(-3.9f, 0, 3.2f));
        foreach (float z in new[] { 1.65f, 4.75f }) { Cyl(k.R(M.chrome), V(-5.7f, 0, z), 0.03f, 1.95f, 10); Box(k.R(M.chrome), V(-5.7f, 0.02f, z), V(0.6f, 0.04f, 0.08f), 0.01f); }
        Cyl(k.R(M.chrome), V(-5.7f, 1.95f, 1.65f), 0.025f, 3.1f, 10, Quaternion.Euler(90f, 0, 0));
        for (int i = 0; i < 10; i++)
        {
            float z = 1.85f + i * 0.3f; var m = k.R(M.F(i * 5 + 2));
            Box(m, V(-5.7f, 1.52f, z), V(0.46f, 0.66f, 0.06f), 0.03f, Yaw(90f), 2);
            Box(m, V(-5.7f, 1.7f, z), V(0.68f, 0.16f, 0.05f), 0.03f, Yaw(90f), 2);
            Ring(k.R(M.chrome), V(-5.7f, 1.9f, z), Quaternion.Euler(0, 0, 0), 0.03f, 0.006f, 8, 3);
        }
        PlaceKit.BlockLine(k.Blocks, new Vector2(-5.9f, 1.8f), new Vector2(-5.9f, 4.6f), 0.35f);

        RackEmpty(k, AvatarCatalogue.Bottom, V(-5.9f, 0, -0.2f), V(-3.9f, 0, -0.2f));
        ShelfUnit(k, V(-6.1f, 0, -0.2f), FaceEast, 3.0f, 2.3f, 0.6f, 4, M.woodPale);
        var rnd = new System.Random(5);
        for (int s = 0; s < 3; s++)
            for (int i = 0; i < 4; i++)
            {
                float z = -1.25f + i * 0.7f, y = 0.16f + s * 0.7f;
                int n = 2 + rnd.Next(3);
                for (int q = 0; q < n; q++) Box(k.R(M.F(s * 5 + i * 3 + 1)), V(-6.0f, y + 0.04f + q * 0.075f, z), V(0.42f, 0.07f, 0.52f), 0.025f, Yaw(rnd.Next(-6, 6)), 1);
            }
        PlaceKit.BlockLine(k.Blocks, new Vector2(-6.0f, -1.8f), new Vector2(-6.0f, 1.4f), 0.35f);

        // right wall: shoes on slanted shelves, then a rail of dresses
        RackEmpty(k, AvatarCatalogue.Shoes, V(5.9f, 0, 3.2f), V(3.9f, 0, 3.2f));
        ShelfUnit(k, V(6.1f, 0, 3.2f), FaceWest, 3.0f, 2.3f, 0.55f, 4, M.woodPale);
        for (int s = 0; s < 3; s++)
            for (int i = 0; i < 4; i++)
            {
                float z = 2.05f + i * 0.72f, y = 0.16f + (s + 1) * 0.7f - 0.68f;
                var m = k.R(M.L(s * 3 + i));
                foreach (float dz in new[] { -0.08f, 0.08f })
                {
                    Box(k.R(M.paper), V(6.0f, y + 0.03f, z + dz), V(0.3f, 0.035f, 0.11f), 0.015f);
                    Box(m, V(6.03f, y + 0.09f, z + dz), V(0.24f, 0.1f, 0.1f), 0.04f, null, 2);
                    Box(m, V(5.92f, y + 0.07f, z + dz), V(0.12f, 0.06f, 0.1f), 0.03f, null, 1);
                }
            }
        PlaceKit.BlockLine(k.Blocks, new Vector2(6.0f, 1.8f), new Vector2(6.0f, 4.6f), 0.35f);
        Cyl(k.R(M.brass), V(5.95f, 1.85f, -0.45f), 0.022f, 2.0f, 8, Quaternion.Euler(90f, 0, 0));
        foreach (float z in new[] { -0.45f, 1.55f }) Cyl(k.R(M.brass), V(5.95f, 0, z), 0.025f, 1.85f, 8);
        for (int i = 0; i < 6; i++) Dress(k, V(5.95f, 1.83f, -0.25f + i * 0.32f), Yaw(90f), M.F(new[] { 0, 3, 4, 2, 6, 1 }[i]));
        PlaceKit.BlockLine(k.Blocks, new Vector2(6.0f, -0.3f), new Vector2(6.0f, 1.5f), 0.35f);

        // front left: two fitting rooms with curtains (one drawn, one open with a stool and a mirror inside)
        var part = k.R(M.paintWhite, true);
        if (WorldTour.World.Furn40.Layout) Fitting40(k, s_Theme40);   // FURN40
        else {
        foreach (float z in new[] { -6.0f, -4.2f, -2.4f }) Box(part, V(-5.45f, 1.3f, z), V(2.1f, 2.6f, 0.08f), 0.02f);
        }
        Box(k.R(M.F(1), true), V(-4.42f, 2.68f, -4.2f), V(0.1f, 0.3f, 3.7f), 0.03f);
        Box(k.R(M.gold), V(-4.36f, 2.68f, -4.2f), V(0.03f, 0.2f, 3.5f), 0.01f);
        Cyl(k.R(M.brass), V(-4.45f, 2.5f, -5.95f), 0.018f, 3.5f, 8, Quaternion.Euler(-90f, 0, 0));
        Curtain(k.R(M.F(0)), V(-4.45f, 2.48f, -5.95f), V(-4.45f, 2.48f, -4.3f), 2.4f, 0.05f, 6f);
        Curtain(k.R(M.F(0)), V(-4.45f, 2.48f, -4.1f), V(-4.45f, 2.48f, -3.55f), 2.4f, 0.06f, 3f);
        Lathe(k.R(M.F(3)), V(-5.6f, 0, -3.3f), new[] { V2(0, 0), V2(0.2f, 0), V2(0.2f, 0.42f), V2(0.18f, 0.46f), V2(0f, 0.46f) }, 16);
        Box(k.R(M.mirror), V(-6.42f, 1.3f, -3.3f), V(0.02f, 1.6f, 0.6f), 0f);
        Box(k.R(M.gold), V(-6.44f, 1.3f, -3.3f), V(0.03f, 1.7f, 0.7f), 0.01f);
        PlaceKit.BlockLine(k.Blocks, new Vector2(-5.5f, -5.6f), new Vector2(-5.5f, -2.6f), 0.95f);
        // a round dress rack by the fitting rooms
        Vector3 rr = V(-2.7f, 0, -4.4f);
        Lathe(k.R(M.chrome), rr, new[] { V2(0, 0), V2(0.32f, 0), V2(0.3f, 0.04f), V2(0.03f, 0.06f), V2(0.03f, 1.55f), V2(0f, 1.55f) }, 16);
        Ring(k.R(M.chrome), rr + V(0, 1.5f, 0), Quaternion.identity, 0.5f, 0.018f, 28, 4);
        for (int i = 0; i < 8; i++) { float a = i * 45f; Dress(k, rr + Quaternion.Euler(0, a, 0) * V(0, 1.49f, -0.5f), Quaternion.Euler(0, a + 90f, 0), M.F(i * 5 + 1)); }
        PlaceKit.Block(k.Blocks, rr.x, rr.z, 0.75f);
        // the shop window: mannequins in dresses on both ledges, hat boxes, a plant
        foreach (var (x, f) in new[] { (-5.4f, 2), (-4.2f, 0), (-3.0f, 4), (2.7f, 6), (3.9f, 3) }) Mannequin(k, V(x, 0.8f, -6.3f), M.F(f));
        for (int i = 0; i < 3; i++) Lathe(k.R(M.F(i * 3 + 1)), V(5.3f + (i == 2 ? 0.1f : 0f), 0.8f + i * 0.0f + (i == 2 ? 0.3f : 0f), -6.3f + (i == 1 ? 0.35f : 0f)), new[] { V2(0, 0), V2(0.2f, 0), V2(0.2f, 0.28f), V2(0.21f, 0.3f), V2(0f, 0.3f) }, 18);
        Plant(k, V(6.0f, 0.8f, -6.2f), 1.4f, 11, true);
        // middle: a big rug with a border; corners: tall plants; upper walls: fashion prints
        if (WorldTour.World.Furn40.Rugs) Rug40(k, M.F(7), M.F(1), 0.1f, 0.4f, 6.4f, 4.6f);   // FURN40
        else {
        Box(k.R(M.F(7), true), V(0.1f, 0.012f, 0.4f), V(6.4f, 0.024f, 4.6f), 0.01f);
        Box(k.R(M.F(1), true), V(0.1f, 0.016f, 0.4f), V(5.8f, 0.024f, 4.0f), 0.01f);
        }
        Plant(k, V(4.2f, 0, -5.1f), 1.6f, 4, true); PlaceKit.Block(k.Blocks, 4.2f, -5.1f, 0.4f);
        Frame(k, V(-4.7f, 3.4f, 6.46f), Quaternion.identity, 1.0f, 0.75f, 2, M.gold);
        Frame(k, V(4.9f, 3.4f, 6.46f), Quaternion.identity, 1.0f, 0.75f, 5, M.gold);
        Frame(k, V(6.44f, 3.2f, 1.0f), FaceWest, 1.1f, 0.8f, 8, M.gold);
        Frame(k, V(6.44f, 3.2f, 3.6f), FaceWest, 0.8f, 1.0f, 3, M.gold);
        Sconce(k, V(6.45f, 2.6f, -4.9f), FaceWest);
        if (WorldTour.World.Furn40.Layout || WorldTour.World.Furn40.Walls) BoutiqueRoom40(k, s_Theme40);   // FURN40
    }

    /// <summary>A dress on a hanger: a fitted bodice and a flared skirt (a lathe flattened front to back), hanging from <paramref name="top"/>.</summary>
    static void Dress(Kit k, Vector3 top, Quaternion face, Material m)
    {
        var prof = new[] { V2(0, 0), V2(0.27f, 0), V2(0.27f, 0.02f), V2(0.2f, 0.34f), V2(0.12f, 0.6f), V2(0.11f, 0.68f), V2(0.14f, 0.84f), V2(0.13f, 0.93f), V2(0.05f, 0.98f), V2(0f, 0.98f) };
        Lathe(k.R(m), top + V(0, -1.12f, 0), prof, 14, face, V(1f, 1f, 0.45f));
        Ring(k.R(M.chrome), top + V(0, -0.06f, 0), face * Quaternion.Euler(90f, 0, 0), 0.03f, 0.006f, 8, 3);
        Box(k.R(M.woodPale), top + V(0, -0.13f, 0), V(0.36f, 0.025f, 0.02f), 0.008f, face);
    }

    static void Mannequin(Kit k, Vector3 at, Material dress)
    {
        if (WorldTour.World.Furn40.Layout) { Mannequin40(k, at, dress); return; }   // FURN40
        Cyl(k.R(M.iron), at, 0.18f, 0.02f, 16);
        Cyl(k.R(M.brass), at, 0.015f, 0.75f, 6);
        var prof = new[] { V2(0, 0), V2(0.32f, 0), V2(0.32f, 0.02f), V2(0.22f, 0.38f), V2(0.13f, 0.66f), V2(0.12f, 0.74f), V2(0.16f, 0.9f), V2(0.15f, 1.0f), V2(0.06f, 1.05f), V2(0f, 1.05f) };
        Lathe(k.R(dress), at + V(0, 0.45f, 0), prof, 18, null, V(1f, 1f, 0.7f));
        Cyl(k.R(M.display), at + V(0, 1.48f, 0), 0.045f, 0.1f, 10);
        Ball(k.R(M.display), at + V(0, 1.66f, 0), V(0.2f, 0.25f, 0.21f), null, 12);
    }

    // ---------------------------------------------------------------- furniture store

    static void Furniture(Kit k)
    {
        // the back row: five room vignettes (wall colour, a picture, a plinth with its rug and a piece), positions and stands as the live displays
        string[] walls = { "#c9dbe8", "#f2d3d8", "#e8dcb8", "#cfe3c6", "#ddd2ec" };
        var keys = new[] { HomeCatalogue.Seating, HomeCatalogue.Beds, HomeCatalogue.Shelves, HomeCatalogue.Tables, HomeCatalogue.Lamps };
        if (WorldTour.World.Furn40.Layout) Showroom40(k, s_Theme40, keys);   // FURN40
        else for (int i = 0; i < 5; i++)
        {
            float x = -4.8f + i * 2.4f;
            Plinth(k, keys[i], V(x, 0, 5.0f), V(x, 0, 3.3f), new Vector2(2.0f, 1.3f), i * 2 + 1);
            var wall = Paint("i12_vignette_" + i, walls[i], 0.3f);
            if (WorldTour.World.Furn40.Showroom) Vignette40(k, wall, x);   // FURN40
            else {
            Box(k.R(wall, true), V(x, 1.45f, 6.44f), V(2.25f, 2.9f, 0.06f), 0.01f);
            Box(k.R(M.paintWhite, true), V(x, 2.94f, 6.42f), V(2.3f, 0.08f, 0.1f), 0.02f);
            }
            if (i != 2) Frame(k, V(x, 2.35f, 6.4f), Quaternion.identity, 0.8f, 0.6f, i * 3 + 2, M.woodDark);
        }
        Sofa(k, V(-4.8f, 0.17f, 5.05f), Quaternion.identity, M.F(10), 1.8f);
        Bed(k, V(-2.4f, 0.17f, 5.0f));
        Bookcase(k, V(0f, 0.17f, 5.45f));
        if (WorldTour.World.Furn40.Showroom) RoundTable40(k, V(2.4f, 0.17f, 5.0f));   // FURN40
        else Lathe(k.R(M.wood), V(2.4f, 0.17f, 5.0f), new[] { V2(0.18f, 0), V2(0.18f, 0), V2(0.05f, 0.08f), V2(0.05f, 0.68f), V2(0.45f, 0.7f), V2(0.45f, 0.75f), V2(0f, 0.76f) }, 24);
        foreach (float s in new[] { -1f, 1f }) Chair(k, V(2.4f + s * 0.72f, 0.17f, 5.0f), Yaw(s > 0 ? -90f : 90f), M.wood, M.F(3));
        Lathe(k.R(M.ceramic), V(2.4f, 0.93f, 5.0f), new[] { V2(0, 0), V2(0.06f, 0), V2(0.08f, 0.1f), V2(0.04f, 0.2f), V2(0.05f, 0.24f), V2(0f, 0.24f) }, 12);
        FloorLamp(k, V(4.25f, 0.17f, 5.2f), M.F(7));
        if (WorldTour.World.Furn40.Showroom) Cabinet40(k, V(5.1f, 0.47f, 5.0f), 0.62f, 0.6f, 0.5f, 1);   // FURN40
        else Box(k.R(M.wood), V(5.1f, 0.47f, 5.0f), V(0.6f, 0.6f, 0.5f), 0.03f, null, 2);
        TableLamp(k, V(5.1f, 0.77f, 5.0f), M.F(3));
        // the left side: plants, rugs (and one hanging), posters on the wall
        Plinth(k, HomeCatalogue.Plants, V(-5.3f, 0, 2.0f), V(-3.6f, 0, 2.0f), new Vector2(1.3f, 1.8f), 9);
        Plant(k, V(-5.4f, 0.17f, 2.5f), 1.6f, 1, true); Plant(k, V(-5.2f, 0.17f, 1.5f), 1.1f, 2); Plant(k, V(-4.9f, 0.17f, 2.1f), 0.8f, 3);
        Plinth(k, HomeCatalogue.Rugs, V(-5.3f, 0, -0.6f), V(-3.6f, 0, -0.6f), new Vector2(1.3f, 1.8f), 7);
        for (int i = 0; i < 4; i++) Box(k.R(M.F(i * 3 + 4)), V(-5.3f, 0.2f + i * 0.05f, -0.6f), V(1.1f, 0.05f, 1.5f - i * 0.12f), 0.02f, Yaw(i * 4f));
        Cyl(k.R(M.F(6)), V(-5.8f, 0.17f, -1.25f), 0.12f, 1.4f, 14);
        Cyl(k.R(M.F(2)), V(-5.55f, 0.17f, -1.3f), 0.1f, 1.2f, 14);
        Box(k.R(M.F(8), true), V(-6.44f, 1.7f, -0.6f), V(0.03f, 1.6f, 1.2f), 0.01f);
        Box(k.R(M.F(3)), V(-6.42f, 1.7f, -0.6f), V(0.03f, 1.3f, 0.9f), 0.01f);
        Box(k.R(M.F(7)), V(-6.41f, 1.7f, -0.6f), V(0.03f, 0.7f, 0.5f), 0.01f);
        RackEmpty(k, HomeCatalogue.Posters, V(-6.3f, 0, -3.2f), V(-4.2f, 0, -3.2f));
        Frame(k, V(-6.44f, 1.75f, -3.9f), FaceEast, 0.6f, 0.85f, 1);
        Frame(k, V(-6.44f, 1.95f, -3.15f), FaceEast, 0.55f, 0.7f, 6, M.gold);
        Frame(k, V(-6.44f, 1.6f, -2.45f), FaceEast, 0.6f, 0.8f, 9, M.paintWhite);
        PlaceKit.BlockLine(k.Blocks, new Vector2(-6.0f, -4.0f), new Vector2(-6.0f, -2.4f), 0.3f);
        // the right side: decor and the dog's things
        Plinth(k, HomeCatalogue.Decor, V(5.3f, 0, 2.4f), V(3.6f, 0, 2.4f), new Vector2(1.3f, 1.6f), 5);
        Lathe(k.R(M.wood), V(5.3f, 0.17f, 2.8f), new[] { V2(0.12f, 0), V2(0.12f, 0), V2(0.02f, 0.05f), V2(0.02f, 0.3f), V2(0f, 0.3f) }, 12);
        Ball(k.R(M.F(5)), V(5.3f, 0.62f, 2.8f), V(0.38f, 0.38f, 0.38f), null, 16);
        Ring(k.R(M.brass), V(5.3f, 0.62f, 2.8f), Quaternion.Euler(0, 0, 23f), 0.21f, 0.012f, 20, 4);
        Lathe(k.R(M.gold), V(5.3f, 0.17f, 2.0f), new[] { V2(0, 0), V2(0.1f, 0), V2(0.1f, 0.06f), V2(0.03f, 0.1f), V2(0.03f, 0.22f), V2(0.12f, 0.36f), V2(0.1f, 0.4f), V2(0f, 0.3f) }, 14);
        Lathe(k.R(M.lacquer[5]), V(5.55f, 0.17f, 2.35f), new[] { V2(0, 0), V2(0.08f, 0), V2(0.12f, 0.18f), V2(0.05f, 0.34f), V2(0.07f, 0.38f), V2(0f, 0.38f) }, 14);
        Plinth(k, HomeCatalogue.Riff, V(5.3f, 0, 0.5f), V(3.6f, 0, 0.5f), new Vector2(1.3f, 1.4f), 11);
        DogHouse(k, V(5.35f, 0.17f, 0.5f), FaceWest, 0.9f);
        // the turning stand, the entrance rug, the shop window (an armchair corner, a sideboard), plants, clocks
        PreviewStand(k, V(0f, 0, 1.1f));
        if (WorldTour.World.Furn40.Rugs) Rug40(k, M.F(8), M.F(3), 0f, -2.6f, 5.0f, 2.6f);   // FURN40
        else {
        Box(k.R(M.F(8), true), V(0f, 0.012f, -2.6f), V(5.0f, 0.024f, 2.6f), 0.01f);
        Box(k.R(M.F(3), true), V(0f, 0.016f, -2.6f), V(4.6f, 0.024f, 2.2f), 0.01f);
        }
        Chair(k, V(-4.6f, 0.8f, -6.3f), Yaw(200f), M.woodDark, M.F(6), true);
        Lathe(k.R(M.wood), V(-3.6f, 0.8f, -6.3f), new[] { V2(0.1f, 0), V2(0.1f, 0), V2(0.03f, 0.04f), V2(0.03f, 0.5f), V2(0.25f, 0.52f), V2(0.25f, 0.56f), V2(0f, 0.56f) }, 18);
        TableLamp(k, V(-3.6f, 1.36f, -6.3f), M.F(7));
        Plant(k, V(-5.8f, 0.8f, -6.2f), 1.1f, 8, true);
        if (WorldTour.World.Furn40.Showroom) Cabinet40(k, V(3.9f, 1.15f, -6.3f), 2.0f, 0.7f, 0.5f, 3);   // FURN40
        else {
        Box(k.R(M.wood), V(3.9f, 1.15f, -6.3f), V(2.0f, 0.7f, 0.5f), 0.03f, null, 2);
        for (int i = 0; i < 3; i++) Box(k.R(M.woodDark), V(3.25f + i * 0.65f, 1.15f, -6.04f), V(0.58f, 0.6f, 0.02f), 0.01f);
        }
        Lathe(k.R(M.ceramic), V(3.4f, 1.5f, -6.3f), new[] { V2(0, 0), V2(0.08f, 0), V2(0.12f, 0.16f), V2(0.05f, 0.32f), V2(0.07f, 0.36f), V2(0f, 0.36f) }, 14);
        Plant(k, V(4.5f, 1.5f, -6.3f), 0.8f, 9);
        Plant(k, V(4.3f, 0, -5.2f), 1.5f, 10, true); PlaceKit.Block(k.Blocks, 4.3f, -5.2f, 0.4f);
        for (int i = 0; i < 3; i++)
        {
            float z = -3.6f + i * 1.1f, r = 0.22f + (i % 2) * 0.08f;
            Cyl(k.R(M.paper), V(6.46f, 3.3f, z), r, 0.04f, 20, Quaternion.Euler(0, 0, 90f));
            Ring(k.R(i == 1 ? M.brass : M.woodDark), V(6.43f, 3.3f, z), Quaternion.Euler(0, 0, 90f), r, 0.025f, 20, 5);
        }
        Sconce(k, V(-6.45f, 2.3f, 1.3f), FaceEast);
        if (WorldTour.World.Furn40.Layout || WorldTour.World.Furn40.Walls) FurnitureRoom40(k, s_Theme40);   // FURN40
        HomeStockOf(HomeCatalogue.Seating, HomeCatalogue.Tables, HomeCatalogue.Beds, HomeCatalogue.Lamps, HomeCatalogue.Plants,
            HomeCatalogue.Rugs, HomeCatalogue.Posters, HomeCatalogue.Shelves, HomeCatalogue.Riff, HomeCatalogue.Decor);
    }

    /// <summary>A display: a low wooden plinth with a brass rim and a rug on top, its Rack_ empty and stand, and the live blocker.</summary>
    static void Plinth(Kit k, string key, Vector3 at, Vector3 stand, Vector2 size, int rug)
    {
        RackEmpty(k, key, at, stand);
        if (WorldTour.World.Furn40.Layout && s_Theme40.Id == ShopRules.Furniture) { PlaceKit.Block(k.Blocks, at.x, at.z, Mathf.Max(size.x, size.y) * 0.5f + 0.1f); return; }   // FURN40
        if (WorldTour.World.Furn40.Showroom) { Plinth40(k, at, size, rug); PlaceKit.Block(k.Blocks, at.x, at.z, Mathf.Max(size.x, size.y) * 0.5f + 0.1f); return; }   // FURN40
        Box(k.R(M.woodDark, true), at + V(0, 0.07f, 0), V(size.x + 0.12f, 0.14f, size.y + 0.12f), 0.03f, null, 2);
        Box(k.R(M.brass), at + V(0, 0.145f, 0), V(size.x + 0.14f, 0.012f, size.y + 0.14f), 0f);
        Box(k.R(M.F(rug)), at + V(0, 0.16f, 0), V(size.x - 0.1f, 0.02f, size.y - 0.1f), 0.008f);
        PlaceKit.Block(k.Blocks, at.x, at.z, Mathf.Max(size.x, size.y) * 0.5f + 0.1f);
    }

    static void Sofa(Kit k, Vector3 at, Quaternion face, Material fab, float w)
    {
        if (WorldTour.World.Furn40.Showroom) { Sofa40(k, at, face, fab, w); return; }   // FURN40
        var o = Matrix4x4.TRS(at, face, Vector3.one);
        var f = k.R(fab);
        LBox(f, o, V(0, 0.25f, 0), V(w, 0.26f, 0.85f), 0.07f, null, 2);
        LBox(f, o, V(0, 0.62f, 0.32f), V(w, 0.55f, 0.22f), 0.09f, null, 2);
        foreach (float s in new[] { -1f, 1f }) LBox(f, o, V(s * (w * 0.5f - 0.08f), 0.42f, 0), V(0.18f, 0.42f, 0.85f), 0.08f, null, 2);
        for (int i = 0; i < 2; i++) LBox(f, o, V(-w * 0.22f + i * w * 0.44f, 0.44f, -0.05f), V(w * 0.4f, 0.14f, 0.66f), 0.06f, null, 2);
        LBox(k.R(M.F(3)), o, V(-w * 0.3f, 0.62f, 0.12f), V(0.34f, 0.3f, 0.12f), 0.06f, Quaternion.Euler(0, 0, 12f), 2);
        LBox(k.R(M.F(7)), o, V(w * 0.3f, 0.62f, 0.12f), V(0.34f, 0.3f, 0.12f), 0.06f, Quaternion.Euler(0, 0, -10f), 2);
        foreach (float sx in new[] { -1f, 1f }) foreach (float sz in new[] { -1f, 1f }) LBox(k.R(M.woodDark), o, V(sx * (w * 0.5f - 0.1f), 0.06f, sz * 0.32f), V(0.06f, 0.12f, 0.06f), 0.015f);
    }

    static void Bed(Kit k, Vector3 at)
    {
        if (WorldTour.World.Furn40.Showroom) { Bed40(k, at); return; }   // FURN40
        LBox(k.R(M.wood), Matrix4x4.Translate(at), V(0, 0.16f, 0), V(1.85f, 0.22f, 1.15f), 0.03f, null, 2);
        Box(k.R(M.wood), at + V(-0.95f, 0.55f, 0), V(0.08f, 1.0f, 1.2f), 0.03f, null, 2);
        Box(k.R(M.paintWhite), at + V(0.02f, 0.34f, 0), V(1.75f, 0.16f, 1.08f), 0.06f, null, 2);
        Box(k.R(M.F(1)), at + V(0.25f, 0.43f, 0), V(1.3f, 0.07f, 1.14f), 0.035f, null, 2);
        foreach (float z in new[] { -0.26f, 0.26f }) Box(k.R(M.F(7)), at + V(-0.66f, 0.5f, z), V(0.32f, 0.14f, 0.46f), 0.07f, null, 2);
        Box(k.R(M.F(4)), at + V(0.55f, 0.48f, 0), V(0.5f, 0.04f, 1.16f), 0.02f);
    }

    static void Bookcase(Kit k, Vector3 at)
    {
        ShelfUnit(k, at + V(0, 0, -0.4f), Quaternion.identity, 1.7f, 2.0f, 0.4f, 5, M.wood);
        var rnd = new System.Random(3);
        for (int s = 0; s < 4; s++)
        {
            float y = at.y + 0.14f + s * 0.45f;
            float x = at.x - 0.75f;
            while (x < at.x + 0.7f)
            {
                float w = 0.04f + (float)rnd.NextDouble() * 0.05f, h = 0.22f + (float)rnd.NextDouble() * 0.14f;
                if (rnd.Next(7) == 0) { Plant(k, V(x + 0.1f, y, at.z - 0.2f), 0.5f, s + 20); x += 0.25f; continue; }
                Box(k.R(M.F(rnd.Next(12))), V(x + w * 0.5f, y + h * 0.5f, at.z - 0.22f), V(w, h, 0.25f), 0.006f);
                x += w + 0.005f;
            }
        }
    }

    static void Chair(Kit k, Vector3 at, Quaternion face, Material wood, Material seat, bool arm = false)
    {
        if (WorldTour.World.Furn40.Showroom) { Chair40(k, at, face, wood, seat, arm); return; }   // FURN40
        var o = Matrix4x4.TRS(at, face, Vector3.one);
        foreach (float sx in new[] { -1f, 1f }) foreach (float sz in new[] { -1f, 1f }) LBox(k.R(wood), o, V(sx * 0.2f, 0.22f, sz * 0.2f), V(0.045f, 0.44f, 0.045f), 0.012f);
        LBox(k.R(seat), o, V(0, 0.47f, 0), V(arm ? 0.62f : 0.48f, 0.1f, 0.48f), 0.04f, null, 2);
        LBox(k.R(arm ? seat : wood), o, V(0, 0.8f, 0.22f), V(arm ? 0.62f : 0.46f, arm ? 0.6f : 0.5f, 0.07f), 0.03f, null, 2);
        if (arm) foreach (float sx in new[] { -1f, 1f }) LBox(k.R(seat), o, V(sx * 0.3f, 0.64f, 0), V(0.1f, 0.25f, 0.48f), 0.04f, null, 2);
    }

    static void FloorLamp(Kit k, Vector3 at, Material shade)
    {
        if (WorldTour.World.Furn40.Showroom) { FloorLamp40(k, at, shade); BakedPoint(k, at + V(0, 1.35f, 0), new Color(1f, 0.82f, 0.58f), 1.0f, 3.5f); return; }   // FURN40
        Cyl(k.R(M.brass), at, 0.16f, 0.03f, 16);
        Cyl(k.R(M.brass), at, 0.015f, 1.5f, 6);
        Lathe(k.R(shade), at + V(0, 1.42f, 0), new[] { V2(0.26f, 0), V2(0.26f, 0), V2(0.18f, 0.3f), V2(0.18f, 0.3f), V2(0f, 0.3f) }, 18);
        Ball(k.R(M.bulb, false, null, ShadowCastingMode.Off), at + V(0, 1.5f, 0), V(0.1f, 0.1f, 0.1f), null, 8);
        BakedPoint(k, at + V(0, 1.35f, 0), new Color(1f, 0.82f, 0.58f), 1.0f, 3.5f);
    }

    static void TableLamp(Kit k, Vector3 at, Material shade)
    {
        if (WorldTour.World.Furn40.Showroom) { TableLamp40(k, at, shade); BakedPoint(k, at + V(0, 0.25f, 0), new Color(1f, 0.82f, 0.58f), 0.6f, 2.5f); return; }   // FURN40
        Lathe(k.R(M.ceramic), at, new[] { V2(0, 0), V2(0.07f, 0), V2(0.1f, 0.12f), V2(0.03f, 0.24f), V2(0f, 0.24f) }, 12);
        Lathe(k.R(shade), at + V(0, 0.24f, 0), new[] { V2(0.17f, 0), V2(0.17f, 0), V2(0.11f, 0.2f), V2(0.11f, 0.2f), V2(0f, 0.2f) }, 16);
        BakedPoint(k, at + V(0, 0.25f, 0), new Color(1f, 0.82f, 0.58f), 0.6f, 2.5f);
    }

    static void DogHouse(Kit k, Vector3 at, Quaternion face, float s)
    {
        if (WorldTour.World.Furn40.Layout) { DogHouse40(k, at, face, s); return; }   // FURN40
        var o = Matrix4x4.TRS(at, face, Vector3.one * s);
        LBox(k.R(M.lacquer[0]), o, V(0, 0.35f, 0), V(0.9f, 0.7f, 0.9f), 0.03f, null, 2);
        LBox(k.R(M.black), o, V(0, 0.27f, -0.452f), V(0.36f, 0.46f, 0.01f), 0.01f);
        foreach (float sx in new[] { -1f, 1f })
            LBox(k.R(M.woodDark), o, V(sx * 0.27f, 0.88f, 0), V(0.68f, 0.06f, 1.05f), 0.02f, Quaternion.Euler(0, 0, sx * -38f), 1);
        LBox(k.R(M.lacquer[3]), o, V(0, 0.79f, -0.44f), V(0.62f, 0.2f, 0.02f), 0.005f);
    }

    // ---------------------------------------------------------------- music shop

    static void Music(Kit k)
    {
        // the guitar wall (left): a dark slat wall, two rows of hanging guitars, three more on floor stands, amps under them
        RackEmpty(k, AvatarCatalogue.Guitar, V(-5.6f, 0, 2.2f), V(-3.6f, 0, 2.2f));
        Box(k.R(M.woodDark, true), V(-6.44f, 1.6f, 2.2f), V(0.04f, 2.1f, 4.2f), 0.01f);
        for (float y = 0.65f; y < 2.62f; y += 0.16f) Box(k.R(M.black, true), V(-6.41f, y, 2.2f), V(0.02f, 0.02f, 4.1f), 0f);
        for (int i = 0; i < 6; i++) Guitar(k, V(-6.28f, 1.75f, 0.55f + i * 0.66f), FaceEast, M.L(i), i % 3);
        for (int i = 0; i < 3; i++)
        {
            Vector3 p = V(-5.85f, 0, 0.9f + i * 1.3f);
            Box(k.R(M.black), p + V(0, 0.15f, 0), V(0.3f, 0.04f, 0.3f), 0.01f);
            Box(k.R(M.black), p + V(0.06f, 0.4f, 0), V(0.03f, 0.6f, 0.03f), 0.01f);
            Guitar(k, p + V(0.02f, 0.62f, 0), Quaternion.Euler(0, -90f, -10f), M.L(i + 4), (i + 1) % 3);
        }
        PlaceKit.BlockLine(k.Blocks, new Vector2(-6.0f, 0.4f), new Vector2(-6.0f, 4.0f), 0.45f);
        // amps and a speaker cabinet along the back left (the live speaker's blocker), a stool, a framed record
        Amp(k, V(-4.8f, 0, 5.7f), Quaternion.identity, 0.9f, 1.15f);
        Amp(k, V(-5.8f, 0, 5.85f), Quaternion.identity, 0.55f, 0.6f);
        Amp(k, V(-5.8f, 0.6f, 5.85f), Quaternion.identity, 0.55f, 0.45f);
        Amp(k, V(-3.75f, 0, 5.85f), Quaternion.identity, 0.6f, 0.5f);
        PlaceKit.Block(k.Blocks, -4.8f, 5.4f, 0.5f);
        Frame(k, V(-4.8f, 2.4f, 6.46f), Quaternion.identity, 0.7f, 0.7f, 8, M.black);
        Frame(k, V(-5.85f, 2.75f, 6.46f), Quaternion.identity, 0.5f, 0.6f, 2, M.brass);
        // the small stage (right back) with its curtain, truss, lights, mic, amps; the live Rack_stage and blockers
        RackEmpty(k, "stage", V(3.6f, 0, 4.9f), V(3.6f, 0, 3.0f));
        if (WorldTour.World.Furn40.Layout) Stage40(k);   // FURN40
        else {
        Box(k.R(M.woodDark, true), V(3.6f, 0.15f, 5.2f), V(4.4f, 0.3f, 2.4f), 0.03f, null, 2);
        Box(k.R(M.brass), V(3.6f, 0.29f, 4.0f), V(4.4f, 0.03f, 0.05f), 0.01f);
        }
        var velvet = Pbr("i12_velvet", "linen", Slice12Kit.Hex("#8c2234"), 0.4f, 1.1f, 0.5f);
        Curtain(k.R(velvet), V(1.35f, 3.6f, 6.35f), V(5.85f, 3.6f, 6.35f), 3.3f, 0.07f, 9f);
        var truss = k.R(M.iron);
        foreach (float x in new[] { 1.6f, 5.6f }) Box(truss, V(x, 1.95f, 4.3f), V(0.12f, 3.3f, 0.12f), 0.02f);
        Box(truss, V(3.6f, 3.55f, 4.3f), V(4.2f, 0.12f, 0.12f), 0.02f);
        for (int i = 0; i < 4; i++)
        {
            Vector3 c = V(2.1f + i * 1.0f, 3.33f, 4.3f);
            Lathe(k.R(M.black), c, new[] { V2(0f, 0f), V2(0.13f, 0f), V2(0.13f, 0f), V2(0.12f, 0.05f), V2(0.07f, 0.28f), V2(0.07f, 0.28f), V2(0f, 0.28f) }, 14, Quaternion.Euler(-35f + i * 5f, 0, 0));
            Cyl(k.R(M.L(new[] { 7, 6, 2, 0 }[i]), false, null, ShadowCastingMode.Off), c + V(0, -0.02f, -0.02f), 0.11f, 0.01f, 14, Quaternion.Euler(-35f + i * 5f, 0, 0));
        }
        Ball(k.R(M.chrome), V(3.6f, 3.05f, 5.3f), V(0.42f, 0.42f, 0.42f), null, 16);
        Box(k.R(M.iron), V(3.6f, 3.5f, 5.3f), V(0.012f, 0.6f, 0.012f), 0f);
        Box(k.R(M.black), V(3.6f, 0.36f, 5.9f), V(3.4f, 0.12f, 0.2f), 0.02f);   // light bar along the back of the stage
        for (int i = 0; i < 6; i++) Ball(k.R(M.L(i + 1), false, null, ShadowCastingMode.Off), V(2.1f + i * 0.6f, 0.42f, 5.82f), V(0.09f, 0.09f, 0.04f), null, 8);
        Cyl(k.R(M.chrome), V(3.0f, 0.3f, 4.7f), 0.012f, 1.3f, 6);
        Cyl(k.R(M.iron), V(3.0f, 0.3f, 4.7f), 0.14f, 0.02f, 14);
        Ball(k.R(M.black), V(3.0f, 1.65f, 4.66f), V(0.07f, 0.11f, 0.07f), Quaternion.Euler(-30f, 0, 0), 10);
        Amp(k, V(4.9f, 0.3f, 5.6f), Quaternion.Euler(0, -20f, 0), 0.6f, 0.55f);
        Amp(k, V(2.2f, 0.3f, 5.7f), Quaternion.Euler(0, 15f, 0), 0.55f, 0.5f);
        PlaceKit.BlockLine(k.Blocks, new Vector2(1.4f, 4.8f), new Vector2(5.8f, 4.8f), 0.7f);
        // a drum kit at the front left on its own rug (the live drums' blocker)
        Drums(k, V(-4.2f, 0, -3.6f));
        PlaceKit.Block(k.Blocks, -4.2f, -3.6f, 0.9f);
        // an upright piano on the right wall, posters and framed records over it and over the counter
        Box(k.R(M.black, true), V(6.15f, 0.65f, 0.6f), V(0.6f, 1.3f, 1.5f), 0.04f, null, 2);
        Box(k.R(M.paintWhite), V(5.8f, 0.78f, 0.6f), V(0.22f, 0.04f, 1.36f), 0.01f);
        for (int i = 0; i < 14; i++) if (i % 7 != 2 && i % 7 != 6) Box(k.R(M.black), V(5.76f, 0.81f, 0.0f + i * 0.095f), V(0.13f, 0.03f, 0.05f), 0f);
        Box(k.R(M.black), V(6.05f, 0.22f, 0.6f), V(0.4f, 0.44f, 1.4f), 0.02f);
        Lathe(k.R(M.F(9)), V(5.4f, 0, 0.6f), new[] { V2(0, 0), V2(0.18f, 0), V2(0.18f, 0.48f), V2(0.16f, 0.52f), V2(0f, 0.52f) }, 14);
        PlaceKit.BlockLine(k.Blocks, new Vector2(5.95f, -0.2f), new Vector2(5.95f, 1.4f), 0.45f);
        Frame(k, V(6.44f, 2.2f, 0.6f), FaceWest, 1.2f, 0.8f, 0, M.black);
        for (int i = 0; i < 3; i++)
        {
            Vector3 c = V(6.44f, 2.4f, 2.0f + i * 0.85f);
            Box(k.R(M.black), c, V(0.03f, 0.62f, 0.62f), 0.01f);
            Cyl(k.R(M.black), c + V(-0.03f, 0, 0), 0.26f, 0.012f, 24, Quaternion.Euler(0, 0, 90f));
            Cyl(k.R(M.L(i * 2 + 1)), c + V(-0.045f, 0, 0), 0.09f, 0.006f, 16, Quaternion.Euler(0, 0, 90f));
        }
        Frame(k, V(6.44f, 3.3f, 1.4f), FaceWest, 1.3f, 0.9f, 3, M.brass);
        // the shop window: crates of records on the left ledge, an amp, a guitar and a plant on the right
        for (int c = 0; c < 3; c++)
        {
            Vector3 p = V(-5.6f + c * 1.15f, 0.8f, -6.3f);
            Box(k.R(M.wood), p + V(0, 0.18f, 0), V(0.9f, 0.36f, 0.45f), 0.02f, null, 1);
            for (int r = 0; r < 9; r++) Box(k.R(r % 3 == 0 ? M.F(r + c) : M.black), p + V(-0.38f + r * 0.095f, 0.33f, 0), V(0.012f, 0.32f, 0.32f), 0f, Quaternion.Euler(0, 0, -12f));
        }
        Amp(k, V(2.8f, 0.8f, -6.25f), Yaw(180f), 0.7f, 0.6f);
        Box(k.R(M.black), V(4.1f, 0.95f, -6.3f), V(0.3f, 0.04f, 0.3f), 0.01f);
        Guitar(k, V(4.1f, 1.45f, -6.3f), Quaternion.Euler(0, 180f, -8f), M.L(1), 0);
        Plant(k, V(5.5f, 0.8f, -6.25f), 1.2f, 6, true);
        // the turning stand, a rug in the middle, a bench, a tall plant by the counter
        PreviewStand(k, V(2.6f, 0, 1.0f));
        if (WorldTour.World.Furn40.Rugs) Rug40(k, M.F(8), M.F(6), -1.2f, 0f, 3.6f, 5.0f);   // FURN40
        else {
        Box(k.R(M.F(8), true), V(-1.2f, 0.012f, 0.0f), V(3.6f, 0.024f, 5.0f), 0.01f);
        Box(k.R(M.F(6), true), V(-1.2f, 0.016f, 0.0f), V(3.2f, 0.024f, 4.6f), 0.01f);
        }
        Plant(k, V(4.3f, 0, -5.1f), 1.5f, 12, true); PlaceKit.Block(k.Blocks, 4.3f, -5.1f, 0.4f);
        Sconce(k, V(-6.45f, 2.6f, -2.0f), FaceEast);
        if (WorldTour.World.Furn40.Layout || WorldTour.World.Furn40.Walls) MusicRoom40(k, s_Theme40);   // FURN40
        HomeStockOf(HomeCatalogue.Stage);
    }

    /// <summary>A guitar in the shop's own shapes (0 round body, 1 small parlour, 2 double cut), front local -z, <paramref name="at"/> the body's middle.</summary>
    static void Guitar(Kit k, Vector3 at, Quaternion face, Material body, int shape)
    {
        var o = Matrix4x4.TRS(at, face, Vector3.one);
        var b = k.R(body);
        float sz = shape == 1 ? 0.85f : 1f;
        Ball(b, o.MultiplyPoint3x4(V(0, -0.12f * sz, 0)), V(0.4f * sz, 0.4f * sz, 0.09f), face, 16);
        Ball(b, o.MultiplyPoint3x4(V(0, 0.14f * sz, 0)), V(0.3f * sz, 0.3f * sz, 0.09f), face, 16);
        if (shape == 2) { Ball(b, o.MultiplyPoint3x4(V(-0.1f, 0.24f, 0)), V(0.12f, 0.2f, 0.08f), face, 10); Ball(b, o.MultiplyPoint3x4(V(0.1f, 0.24f, 0)), V(0.12f, 0.2f, 0.08f), face, 10); }
        Cyl(k.R(M.black), o.MultiplyPoint3x4(V(0, 0.02f, -0.045f)), 0.06f, 0.004f, 14, face * Quaternion.Euler(-90f, 0, 0));
        LBox(k.R(M.woodDark), o, V(0, 0.52f, -0.015f), V(0.05f, 0.62f, 0.03f), 0.01f);
        LBox(k.R(M.woodDark), o, V(0, 0.9f, -0.01f), V(0.08f, 0.16f, 0.03f), 0.015f);
        LBox(k.R(M.black), o, V(0, -0.2f, -0.046f), V(0.1f, 0.025f, 0.01f), 0.004f);
        for (int s = 0; s < 3; s++) LBox(k.R(M.chrome), o, V(0, 0.93f - s * 0.05f, -0.03f), V(0.12f, 0.012f, 0.012f), 0f);
    }

    static void Amp(Kit k, Vector3 at, Quaternion face, float w, float h)
    {
        var o = Matrix4x4.TRS(at, face, Vector3.one);
        LBox(k.R(M.black), o, V(0, h * 0.5f, 0), V(w, h, 0.38f), 0.03f, null, 2);
        LBox(k.R(M.grille), o, V(0, h * 0.44f, -0.192f), V(w - 0.08f, h * 0.68f, 0.01f), 0f);
        LBox(k.R(M.brass), o, V(0, h - 0.07f, -0.192f), V(w - 0.08f, 0.05f, 0.01f), 0f);
        for (int i = 0; i < 4; i++) LBox(k.R(M.chrome), o, V(-w * 0.3f + i * w * 0.2f, h - 0.07f, -0.2f), V(0.03f, 0.03f, 0.02f), 0.01f);
    }

    static void Drums(Kit k, Vector3 at)
    {
        if (WorldTour.World.Furn40.Layout) { Drums40(k, at); return; }   // FURN40
        Cyl(k.R(M.F(8), true), at + V(0, 0, 0), 1.05f, 0.02f, 32);
        Cyl(k.R(M.lacquer[0]), at + V(0, 0.3f, -0.2f), 0.28f, 0.42f, 20, Quaternion.Euler(90f, 0, 0));
        Cyl(k.R(M.paintWhite), at + V(0, 0.3f, -0.21f), 0.26f, 0.01f, 20, Quaternion.Euler(90f, 0, 0));
        foreach (var (p, r) in new[] { (V(-0.25f, 0.72f, 0.1f), 0.13f), (V(0.25f, 0.72f, 0.1f), 0.14f), (V(0.55f, 0.42f, -0.2f), 0.18f) }) { Cyl(k.R(M.lacquer[0]), at + p, r, 0.16f, 16); Cyl(k.R(M.paintWhite), at + p + V(0, 0.16f, 0), r, 0.005f, 16); }
        Cyl(k.R(M.chrome), at + V(-0.55f, 0, -0.2f), 0.015f, 0.6f, 6); Cyl(k.R(M.paintWhite), at + V(-0.55f, 0.5f, -0.2f), 0.17f, 0.12f, 16);
        foreach (var p in new[] { V(-0.7f, 0, 0.3f), V(0.75f, 0, 0.35f) })
        {
            Cyl(k.R(M.chrome), at + p, 0.012f, 1.0f, 6);
            Lathe(k.R(M.brass), at + p + V(0, 1.0f, 0), new[] { V2(0f, 0f), V2(0.24f, 0.02f), V2(0.24f, 0.02f), V2(0f, 0.035f) }, 20);
        }
        Lathe(k.R(M.black), at + V(0, 0, -0.65f), new[] { V2(0, 0), V2(0.14f, 0), V2(0.03f, 0.05f), V2(0.03f, 0.45f), V2(0.17f, 0.46f), V2(0.17f, 0.52f), V2(0f, 0.53f) }, 14);
    }

    // ---------------------------------------------------------------- pet shop

    static void Pets(Kit k)
    {
        // collars on hooks (left): a pegboard with two rows of brass hooks, collars, bandanas and leads
        RackEmpty(k, AvatarCatalogue.Dog, V(-5.7f, 0, 2.2f), V(-3.6f, 0, 2.2f));
        Box(k.R(M.paintWhite, true), V(-6.44f, 1.6f, 2.2f), V(0.04f, 2.0f, 3.6f), 0.01f);
        for (float y = 0.75f; y < 2.55f; y += 0.18f) for (float z = 0.55f; z < 3.9f; z += 0.18f) Box(k.R(M.F(7)), V(-6.415f, y, z), V(0.01f, 0.03f, 0.03f), 0f);
        for (int row = 0; row < 2; row++)
            for (int i = 0; i < 5; i++)
            {
                float z = 0.8f + i * 0.7f, y = 2.15f - row * 0.85f;
                Box(k.R(M.brass), V(-6.3f, y + 0.08f, z), V(0.22f, 0.025f, 0.025f), 0.008f);
                var m = k.R(M.L(i + row * 3));
                if ((i + row) % 3 != 2)
                {
                    Ring(m, V(-6.2f, y - 0.06f, z), Quaternion.Euler(0, 0, 90f), 0.13f, 0.02f, 18, 4);
                    Ring(k.R(M.brass), V(-6.2f, y - 0.2f, z), Quaternion.Euler(0, 0, 90f), 0.025f, 0.006f, 8, 3);
                    if (i % 2 == 0) Box(m, V(-6.22f, y - 0.45f, z + 0.08f), V(0.02f, 0.6f, 0.025f), 0.005f);
                }
                else
                {
                    Bandana(k.R(M.F(i + row * 4)), V(-6.25f, y - 0.12f, z));
                }
            }
        PlaceKit.BlockLine(k.Blocks, new Vector2(-6.0f, 0.6f), new Vector2(-6.0f, 3.8f), 0.4f);
        // the dog beds display (back right, the live riffhome display): round beds, a basket bed, bowls, a dog house, toys
        Plinth(k, "riffhome", V(3.6f, 0, 4.9f), V(3.6f, 0, 3.1f), new Vector2(3.6f, 1.6f), 7);
        DogBed(k, V(2.3f, 0.17f, 4.9f), 0.5f, M.F(4), M.F(7));
        DogBed(k, V(3.35f, 0.17f, 5.05f), 0.38f, M.F(10), M.F(3));
        Box(k.R(M.F(5)), V(3.4f, 0.27f, 4.45f), V(0.7f, 0.2f, 0.45f), 0.08f, Yaw(-8f), 2);
        DogHouse(k, V(4.75f, 0.17f, 5.05f), Quaternion.identity, 0.95f);
        for (int i = 0; i < 3; i++) Lathe(k.R(M.L(i * 2 + 1)), V(2.0f + i * 0.35f, 0.17f, 4.35f), new[] { V2(0, 0), V2(0.1f, 0), V2(0.14f, 0.08f), V2(0.12f, 0.08f), V2(0.09f, 0.03f), V2(0f, 0.03f) }, 16);
        for (int i = 0; i < 4; i++) Ball(k.R(M.L(i + 2)), V(4.1f + i * 0.2f, 0.23f, 4.3f + (i % 2) * 0.12f), V(0.1f, 0.1f, 0.1f), null, 10);
        Frame(k, V(2.4f, 2.4f, 6.46f), Quaternion.identity, 0.7f, 0.85f, 3);
        Frame(k, V(3.6f, 2.55f, 6.46f), Quaternion.identity, 0.6f, 0.6f, 7, M.brass);
        Frame(k, V(4.8f, 2.4f, 6.46f), Quaternion.identity, 0.7f, 0.85f, 10);
        // the fish tank on its cabinet (back left, the live tank's blocker)
        Vector3 tk = V(-4.4f, 0, 5.75f);
        if (WorldTour.World.Furn40.Showroom) Cabinet40(k, tk + V(0, 0.4f, 0), 1.7f, 0.8f, 0.65f, 2, true);   // FURN40
        else {
        Box(k.R(M.wood, true), tk + V(0, 0.4f, 0), V(1.7f, 0.8f, 0.65f), 0.03f, null, 2);
        for (int i = 0; i < 2; i++) Box(k.R(M.woodDark), tk + V(-0.4f + i * 0.8f, 0.4f, -0.33f), V(0.74f, 0.66f, 0.02f), 0.01f);
        }
        Box(k.R(M.F(7)), tk + V(0, 0.86f, 0), V(1.56f, 0.06f, 0.55f), 0.01f);
        Box(k.R(M.water), tk + V(0, 1.22f, 0), V(1.5f, 0.66f, 0.5f), 0f);
        Box(k.R(M.glass), tk + V(0, 1.25f, 0), V(1.58f, 0.74f, 0.58f), 0f);
        Box(k.R(M.black), tk + V(0, 1.64f, 0), V(1.62f, 0.06f, 0.62f), 0.01f);
        var rnd = new System.Random(9);
        for (int i = 0; i < 7; i++) { float x = -0.65f + i * 0.21f; Ball(k.R(i % 2 == 0 ? M.leafA : M.leafB), tk + V(x, 1.1f + (float)rnd.NextDouble() * 0.1f, 0.12f - (i % 3) * 0.1f), V(0.06f, 0.42f + (float)rnd.NextDouble() * 0.15f, 0.06f), Quaternion.Euler(0, 0, (float)rnd.NextDouble() * 20f - 10f), 8); }
        for (int i = 0; i < 6; i++) { var fp = tk + V(-0.55f + i * 0.22f, 1.15f + (i % 3) * 0.13f, -0.05f + (i % 2) * 0.1f); Ball(k.R(M.L(i % 2 == 0 ? 1 : 7)), fp, V(0.09f, 0.05f, 0.03f), null, 8); Ball(k.R(M.L(i % 2 == 0 ? 1 : 7)), fp + V(0.055f, 0, 0), V(0.03f, 0.045f, 0.01f), null, 6); }
        for (int i = 0; i < 9; i++) Ball(k.R(M.F(i % 2 == 0 ? 7 : 11)), tk + V(-0.65f + i * 0.16f, 0.92f, -0.1f + (i % 3) * 0.1f), V(0.12f, 0.05f, 0.1f), null, 8);
        BakedPoint(k, tk + V(0, 1.5f, 0), new Color(0.75f, 0.92f, 1f), 0.7f, 2.5f);
        PlaceKit.Block(k.Blocks, tk.x, 5.6f, 0.8f);
        Frame(k, V(-4.4f, 2.45f, 6.46f), Quaternion.identity, 0.9f, 0.6f, 5);
        // shelves of food and treats on the right wall, between the hooks and the counter
        ShelfUnit(k, V(6.1f, 0, 0.55f), FaceWest, 2.0f, 2.3f, 0.5f, 4, M.wood);
        for (int s = 0; s < 3; s++)
            for (int i = 0; i < 5; i++)
            {
                float z = -0.25f + i * 0.4f, y = 0.16f + s * 0.7f;
                if (s == 1) { Lathe(k.R(M.glass), V(6.05f, y, z), new[] { V2(0, 0), V2(0.11f, 0), V2(0.11f, 0.24f), V2(0.07f, 0.28f), V2(0.07f, 0.3f), V2(0f, 0.3f) }, 14); for (int q = 0; q < 4; q++) Ball(k.R(M.L(i + q)), V(6.05f + (q % 2) * 0.05f - 0.025f, y + 0.06f + q * 0.04f, z + (q / 2) * 0.05f - 0.025f), V(0.06f, 0.05f, 0.06f), null, 6); Lathe(k.R(M.L(i + 2)), V(6.05f, y + 0.3f, z), new[] { V2(0, 0), V2(0.085f, 0), V2(0.085f, 0.04f), V2(0f, 0.05f) }, 12); }
                else Box(k.R(M.F(i * 3 + s * 2 + 2)), V(6.08f, y + 0.22f, z), V(0.26f, 0.42f, 0.3f), 0.05f, Yaw(4f * (i % 3) - 4f), 2);
            }
        PlaceKit.BlockLine(k.Blocks, new Vector2(6.0f, -0.4f), new Vector2(6.0f, 1.5f), 0.35f);
        // the sleeping cat statue on its pedestal (front right, the live cactus's place) and a cat tree (front left, the other cactus)
        Box(k.R(M.paintWhite, true), V(4.3f, 0.4f, -5.1f), V(0.6f, 0.8f, 0.6f), 0.04f, null, 2);
        SleepingCat(k, V(4.3f, 0.8f, -5.1f), Yaw(-30f), 1f, M.ceramic);
        PlaceKit.Block(k.Blocks, 4.3f, -5.1f, 0.45f);
        float catH = Rooms37.NoFrame ? 0.55f : 1f;   // ROOMS37: it stood between the lens and her
        Vector3 ct = V(-2.0f, 0, -5.0f);
        Box(k.R(M.F(7), true), ct + V(0, 0.04f, 0), V(0.8f, 0.08f, 0.8f), 0.03f, null, 2);
        foreach (var p in new[] { V(-0.2f, 0, -0.15f), V(0.22f, 0, 0.18f) }) Cyl(k.R(M.coir), ct + p, 0.08f, 1.55f * catH, 12);
        Box(k.R(M.F(7)), ct + V(-0.1f, 0.85f * catH, -0.05f), V(0.6f, 0.06f, 0.55f), 0.03f, null, 2);
        Box(k.R(M.F(7)), ct + V(0.15f, 1.6f * catH, 0.15f), V(0.55f, 0.06f, 0.5f), 0.03f, null, 2);
        Ball(k.R(M.L(7)), ct + V(-0.2f, 0.75f * catH, 0.2f), V(0.08f, 0.08f, 0.08f), null, 8);
        Box(k.R(M.iron), ct + V(-0.2f, 0.82f * catH, 0.2f), V(0.005f, 0.06f, 0.005f), 0f);
        SleepingCat(k, ct + V(0.15f, 1.6f * catH + 0.03f, 0.15f), Yaw(60f), 0.7f, M.F(11));
        PlaceKit.Block(k.Blocks, ct.x, ct.z, 0.5f);
        // the round rug, the shop window (plush toys, baskets, a cat bed and a big paw print), a tall plant, the turning stand
        if (WorldTour.World.Furn40.Rugs) RoundRug40(k, M.F(3), M.F(7), V(-1.0f, 0, -0.6f), 1.55f, 0.012f, true);   // FURN40
        else {
        Cyl(k.R(M.F(3), true), V(-1.0f, 0, -0.6f), 1.5f, 0.02f, 40);
        Ring(k.R(M.F(7)), V(-1.0f, 0.02f, -0.6f), Quaternion.identity, 1.45f, 0.04f, 40, 6);
        }
        if (!WorldTour.World.Furn40.Floors) Paw(k, V(-1.0f, 0.03f, -0.6f), M.F(7), 0.8f);   // FURN40
        for (int i = 0; i < 3; i++) Lathe(k.R(M.coir), V(-5.6f + i * 0.8f, 0.8f, -6.25f), new[] { V2(0, 0), V2(0.2f, 0), V2(0.24f, 0.22f), V2(0.22f, 0.22f), V2(0f, 0.05f) }, 16);
        for (int i = 0; i < 3; i++) Ball(k.R(M.F(i * 4 + 1)), V(-5.6f + i * 0.8f, 1.12f, -6.25f), V(0.26f, 0.26f, 0.26f), null, 12);
        DogBed(k, V(-2.85f, 0.8f, -6.3f), 0.32f, M.F(0), M.F(7));
        SleepingCat(k, V(-2.85f, 0.88f, -6.3f), Yaw(120f), 0.6f, M.F(7));
        Plant(k, V(2.6f, 0.8f, -6.25f), 1.1f, 13, true);
        DogBed(k, V(3.8f, 0.8f, -6.3f), 0.4f, M.F(2), M.F(7));
        Ball(k.R(M.L(2)), V(5.2f, 0.92f, -6.2f), V(0.24f, 0.24f, 0.24f), null, 12);
        Ball(k.R(M.L(7)), V(5.6f, 0.88f, -6.35f), V(0.16f, 0.16f, 0.16f), null, 12);
        Plant(k, V(6.0f, 0, -4.2f), 1.4f, 14, true);
        PreviewStand(k, V(2.6f, 0, 1.0f));
        Frame(k, V(-6.44f, 2.5f, -1.9f), FaceEast, 0.8f, 0.6f, 9);
        Sconce(k, V(-6.45f, 2.3f, -5.1f), FaceEast);
        if (WorldTour.World.Furn40.Layout || WorldTour.World.Furn40.Walls) PetsRoom40(k, s_Theme40);   // FURN40
        HomeStockOf(HomeCatalogue.Riff);
    }

    /// <summary>A bandana: a soft triangle hanging from a hook (seen from the room, on the left wall).</summary>
    static void Bandana(RMB m, Vector3 top)
    {
        Box(m, top, V(0.03f, 0.08f, 0.34f), 0.01f);
        Box(m, top + V(0, -0.12f, 0), V(0.03f, 0.2f, 0.22f), 0.03f, Quaternion.Euler(45f, 0, 0));
    }

    static void DogBed(Kit k, Vector3 at, float r0, Material rim, Material cushion)
    {
        Ring(k.R(rim), at + V(0, r0 * 0.22f, 0), Quaternion.identity, r0 * 0.78f, r0 * 0.24f, 24, 8);
        Cyl(k.R(cushion), at, r0 * 0.72f, r0 * 0.26f, 24);
    }

    /// <summary>A curled sleeping cat (a statue on the pet shop's pedestal): body, tucked head with ears, a tail wrapped round.</summary>
    static void SleepingCat(Kit k, Vector3 at, Quaternion face, float s, Material m)
    {
        var o = Matrix4x4.TRS(at, face, Vector3.one * s);
        var b = k.R(m);
        Ball(b, o.MultiplyPoint3x4(V(0, 0.1f, 0)), V(0.42f, 0.2f, 0.32f) * s, face, 16);
        Ball(b, o.MultiplyPoint3x4(V(0.13f, 0.15f, -0.1f)), V(0.17f, 0.15f, 0.16f) * s, face, 14);
        foreach (float ez in new[] { -0.05f, 0.05f })
            Lathe(b, o.MultiplyPoint3x4(V(0.15f, 0.2f, -0.1f + ez)), new[] { V2(0.03f * s, 0), V2(0.03f * s, 0), V2(0f, 0.06f * s) }, 4, face * Quaternion.Euler(0, 0, -20f));
        for (int i = 0; i < 7; i++)
        {
            float a = Mathf.Lerp(200f, 340f, i / 6f) * Mathf.Deg2Rad;
            Ball(b, o.MultiplyPoint3x4(V(Mathf.Cos(a) * 0.2f, 0.04f, Mathf.Sin(a) * -0.16f)), V(0.07f, 0.06f, 0.07f) * s, face, 8);
        }
        foreach (float ez in new[] { -0.035f, 0.035f }) Box(k.R(M.black), o.MultiplyPoint3x4(V(0.2f, 0.16f, -0.16f + ez)), V(0.004f, 0.004f, 0.03f) * s, 0f, face);
    }

    static void Paw(Kit k, Vector3 c, Material m, float s)
    {
        Ball(k.R(m), c, V(0.5f, 0.01f, 0.42f) * s, null, 16);
        for (int i = 0; i < 4; i++) { float a = (-50f + i * 33f) * Mathf.Deg2Rad; Ball(k.R(m), c + V(Mathf.Sin(a) * 0.42f, 0, Mathf.Cos(a) * 0.38f) * s, V(0.18f, 0.01f, 0.2f) * s, null, 12); }
    }

    // ================================================================ the gameplay contract, the camera and the light

    static void Contract(Kit k, Theme t)
    {
        var spawn = new GameObject("PlayerSpawn"); spawn.transform.position = V(0, 0, -3.0f);
        var info = new GameObject("PlaceInfo").AddComponent<WorldPlace>();
        info.placeId = "coffee"; info.interior = t.Id;

        var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Slice12Kit.Hex(t.Bg);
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
        follow.target = player; follow.offset = V(0, 6.0f, -9.6f); follow.tiltUp = 9f; follow.lead = 1.0f; follow.clearRadius = 0.9f;
        follow.fadeOccluders = false;   // the room's pieces are merged per material: fading one would take a whole group away
        cam.transform.position = player.position + follow.offset;
        cam.transform.rotation = Quaternion.LookRotation(-follow.offset, Vector3.up);

        var st = new GameObject("SpikeStatus").AddComponent<SpikeStatus>();
        st.player = player; st.dog = dogGo.transform;
    }

    static VolumeProfile s_Profile;
    static VolumeProfile Profile()
    {
        if (s_Profile != null) return s_Profile;
        string path = SetDir + "/Interior12_Post.asset";
        AssetDatabase.DeleteAsset(path);
        var p = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(p, path);
        var tone = p.Add<Tonemapping>(); tone.mode.Override(TonemappingMode.ACES);
        var bloom = p.Add<Bloom>(); bloom.threshold.Override(0.95f); bloom.intensity.Override(0.45f); bloom.scatter.Override(0.68f); bloom.tint.Override(new Color(1f, 0.9f, 0.8f)); bloom.highQualityFiltering.Override(false);
        var grade = p.Add<ColorAdjustments>(); grade.postExposure.Override(0.55f); grade.contrast.Override(8f); grade.saturation.Override(8f);
        var wb = p.Add<WhiteBalance>(); wb.temperature.Override(14f); wb.tint.Override(3f);
        var smh = p.Add<ShadowsMidtonesHighlights>(); smh.shadows.Override(new Vector4(0.9f, 0.92f, 1.08f, 0f)); smh.highlights.Override(new Vector4(1.08f, 1.0f, 0.9f, 0f));
        var vig = p.Add<Vignette>(); vig.intensity.Override(0.18f); vig.smoothness.Override(0.45f);
        foreach (var c in p.components) AssetDatabase.AddObjectToAsset(c, p);
        EditorUtility.SetDirty(p);
        s_Profile = p;
        return p;
    }

    static void Lighting(Kit k, Theme t)
    {
        // a warm late-afternoon sun from the street side, low enough to come in through the shop window and the side windows (mixed: its bounce is baked)
        var sun = new GameObject("Sun"); sun.transform.SetParent(k.Lights, false);
        sun.transform.rotation = Quaternion.Euler(30f, 32f, 0f);
        var l = sun.AddComponent<Light>();
        l.type = LightType.Directional; l.color = new Color(1f, 0.8f, 0.58f); l.intensity = 2.4f;
        l.shadows = LightShadows.Soft; l.shadowStrength = 0.9f; l.shadowBias = 0.05f; l.shadowNormalBias = 0.4f;
        l.lightmapBakeType = LightmapBakeType.Mixed; l.bounceIntensity = 1.3f;
        var ld = sun.GetComponent<UniversalAdditionalLightData>(); if (ld == null) ld = sun.AddComponent<UniversalAdditionalLightData>();
        ld.softShadowQuality = SoftShadowQuality.High;
        RenderSettings.sun = l;
        RenderSettings.skybox = null;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = Slice12Kit.Hex("#c9d6e6"); RenderSettings.ambientEquatorColor = Slice12Kit.Hex("#e9d6bf"); RenderSettings.ambientGroundColor = Slice12Kit.Hex("#8a7360");
        RenderSettings.ambientIntensity = 1.3f;
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox; RenderSettings.defaultReflectionResolution = 64;
        RenderSettings.fog = false;
        // light probes for the characters (1.5 m grid at three heights) and one baked reflection probe for the room
        var pts = new List<Vector3>();
        for (float x = -6f; x <= 6.01f; x += 1.5f) for (float z = -6f; z <= 6.01f; z += 1.5f) foreach (float y in new[] { 0.4f, 1.4f, 2.8f }) pts.Add(V(x, y, z));
        var lpg = new GameObject("LightProbes").AddComponent<LightProbeGroup>(); lpg.transform.SetParent(k.Lights, false);
        lpg.probePositions = pts.ToArray();
        var rp = new GameObject("ReflectionProbe").AddComponent<ReflectionProbe>(); rp.transform.SetParent(k.Lights, false);
        rp.transform.position = V(0, 2.0f, 0.1f);
        rp.mode = ReflectionProbeMode.Baked; rp.size = V(13.4f, 4.6f, 13.6f); rp.resolution = 128; rp.hdr = true; rp.boxProjection = false; rp.importance = 1;
        s_Log.Add("probes=" + pts.Count);
        if (t.Mirror) BakedPoint(k, V(t.MirrorX, 2.3f, 1.6f), new Color(1f, 0.88f, 0.74f), 1.6f, 5.5f);
        BakedPoint(k, V(0f, 2.6f, -1.8f), new Color(1f, 0.88f, 0.74f), 1.4f, 6f);
    }

    static LightingSettings Settings()
    {
        string path = SetDir + "/Interior12.lighting";
        var s = AssetDatabase.LoadAssetAtPath<LightingSettings>(path);
        if (s == null) { s = new LightingSettings { name = "Interior12" }; AssetDatabase.CreateAsset(s, path); }
        s.bakedGI = true; s.realtimeGI = false;
        s.mixedBakeMode = MixedLightingMode.IndirectOnly;
        s.lightmapper = Arg("-cpuBake") != null ? LightingSettings.Lightmapper.ProgressiveCPU : LightingSettings.Lightmapper.ProgressiveGPU;
        s.lightmapResolution = float.Parse(Arg("-lmRes") ?? "10", System.Globalization.CultureInfo.InvariantCulture);
        s.lightmapPadding = 4; s.lightmapMaxSize = 1024;
        s.directionalityMode = LightmapsMode.NonDirectional;
        s.lightmapCompression = LightmapCompression.NormalQuality;
        s.ao = true; s.aoMaxDistance = 1.2f; s.aoExponentIndirect = 1.6f; s.aoExponentDirect = 0f;
        s.maxBounces = 3;
        s.directSampleCount = 32; s.indirectSampleCount = int.Parse(Arg("-lmSamples") ?? "256"); s.environmentSampleCount = 256;
        s.filteringMode = LightingSettings.FilterMode.Auto;
        EditorUtility.SetDirty(s);
        return s;
    }

    /// <summary>Every saved interior mesh non-readable (the player frees the CPU copy) and compressed in the build (as TOWN12b's town meshes). After the bakes.</summary>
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
        Debug.Log("WT_INT12_MESHES nonreadable=" + n);
    }

    // ================================================================ editor stills (framing checks only; the review shots come from the WebGL build)

    static void Stills()
    {
        string outDir = Arg("-previewOut") ?? "Temp/int12";
        Directory.CreateDirectory(outDir);
        foreach (string id in Chosen())
        {
            EditorSceneManager.OpenScene(ScenePathOf(id), OpenSceneMode.Single);
            var cam = Camera.main;
            if (cam == null) continue;
            var f = cam.GetComponent<FollowCamera>();
            int w = 1280, h = 720;
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 2 };
            var poses = new (string n, Vector3 target)[] { ("spawn", V(0, 0, -3f)), ("back", V(0, 0, 2.5f)) };
            foreach (var p in poses)
            {
                cam.transform.position = p.target + f.offset;
                cam.transform.rotation = Quaternion.LookRotation(p.target + V(0, f.tiltUp * 0.1f, 0) - cam.transform.position, Vector3.up);
                cam.targetTexture = rt; cam.Render();
                RenderTexture.active = rt;
                var t = new Texture2D(w, h, TextureFormat.RGB24, false);
                t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply();
                File.WriteAllBytes(Path.Combine(outDir, "int12_" + id + "_" + p.n + ".png"), t.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(t);
                RenderTexture.active = null; cam.targetTexture = null;
            }
        }
    }
}
