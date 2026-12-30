// Stage 12.4 (FURNA): the home furniture of the categories seating, tables, beds, lamps, rugs and shelves (28 pieces) in the polished animated-film look.
// Same ids, same footprint (W x D cells of 0.5 m, height near H) and layer as today's pieces (HomeCatalogue.All), so every save's placements stay valid.
//
//   Unity.exe -batchmode -projectPath world_tour_unity -buildTarget WebGL -executeMethod Furn12BuilderA.CreateAll [-thenPreview] [-previewOut <dir>]
//   Unity.exe -batchmode -projectPath world_tour_unity -buildTarget WebGL -executeMethod Furn12BuilderA.Preview  [-previewOut <dir>]   (editor stills, needs the GPU)
//
// Output (all new, nothing existing is changed):
//   Assets/World/Art12/Home/Furniture/Resources/Furn12/furn12_<key>.prefab   (HomeStock.PrefabOf finds it by Resources.Load("Furn12/furn12_" + key))
//   Assets/World/Art12/Home/Furniture/A/Meshes/*.asset, A/Materials/f12a_*.mat   (materials reuse the project's CC0 wood and linen sets: no new texture file)
// A piece has its pivot at the middle of its footprint on the floor, faces south (-z) at rotation 0, and its back (headboard, bookcase back) is at +z, as today's.
// Meshes are our own: rounded boxes, lathes and balls from Slice12Kit.RMB, one mesh per piece with one submesh per material, smooth normals, bevels on every edge.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using WorldTour.Core.Meta;
using WorldTour.World.Art12.HomeFurnA;
using RMB = Slice12Kit.RMB;

public static partial class Furn12BuilderA
{
    public const string Root = "Assets/World/Art12/Home/Furniture";
    public const string ResDir = Root + "/Resources/Furn12", ADir = Root + "/A", MatDir = ADir + "/Materials", MeshDir = ADir + "/Meshes";
    const string OldDir = "Assets/World/Prefabs/Home";
    const string PipelinePath = "Assets/World/Settings/UniversalRP_3D.asset";
    const string PostPath = "Assets/World/Art12/Interiors/Settings/Interior12_Post.asset";

    /// <summary>The categories this worker owns.</summary>
    public static readonly string[] Categories = { HomeCatalogue.Seating, HomeCatalogue.Tables, HomeCatalogue.Beds, HomeCatalogue.Lamps, HomeCatalogue.Rugs, HomeCatalogue.Shelves };

    public static List<HomePiece> Mine()
    {
        return HomeCatalogue.All.Where(p => Categories.Contains(p.Category)).ToList();
    }

    static string KeyOf(HomePiece p) { return p.Id.Substring(5); }

    // ================================================================ entry points

    public static void CreateAll() { Run("Furn12BuilderA.CreateAll", () => { BuildAll(); if (Flag("-thenPreview")) Stills(); }); }
    public static void Preview() { Run("Furn12BuilderA.Preview", Stills); }

    static string Arg(string name)
    {
        var a = Environment.GetCommandLineArgs();
        for (int i = 0; i < a.Length - 1; i++) if (a[i] == name) return a[i + 1];
        return null;
    }
    static bool Flag(string name) { return Environment.GetCommandLineArgs().Contains(name); }

    /// <summary>Runs a step with the 3D pipeline active, then puts QualitySettings and GraphicsSettings back byte for byte.</summary>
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
        catch (Exception e) { Debug.LogError(label + " failed: " + e); code = 1; }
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

    // ================================================================ materials (prefix f12a_, shared by all the pieces)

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

    static void SetEmission(Material m, Color? e)
    {
        if (e.HasValue)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", e.Value);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;   // URP drops _EMISSION without an emissive GI flag (EmissionGuard)
        }
        else
        {
            m.DisableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", Color.black);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
        }
    }

    /// <summary>A PBR material from one of the project's CC0 texture sets (wood, linen): albedo tinted, normal map, smoothness and occlusion from the mask. tile = metres one texture covers.</summary>
    static Material Pbr(string name, string tex, string hex, float tile, float normalScale, float smooth, Color? emission = null, float boost = 1f, bool flat = false)
    {
        var m = NewMat(name);
        m.SetFloat("_WorkflowMode", 1f);
        m.SetTexture("_BaseMap", flat ? null : Slice12Kit.Tex(tex + "_albedo"));   // flat: the set's weave relief and occlusion, the exact colour (its albedo has a grey-blue cast)
        Color tint = Slice12Kit.Hex(hex);
        tint = new Color(Mathf.Min(1f, tint.r * boost), Mathf.Min(1f, tint.g * boost), Mathf.Min(1f, tint.b * boost), 1f);
        m.SetColor("_BaseColor", tint);
        m.SetTextureScale("_BaseMap", new Vector2(1f / tile, 1f / tile));
        m.SetTexture("_BumpMap", Slice12Kit.Tex(tex + "_normal"));
        m.SetFloat("_BumpScale", normalScale);
        m.EnableKeyword("_NORMALMAP");
        var mask = Slice12Kit.Tex(tex + "_mask");
        m.SetTexture("_MetallicGlossMap", mask);
        m.SetFloat("_SmoothnessTextureChannel", 0f);
        m.SetFloat("_Smoothness", smooth);
        m.SetFloat("_Metallic", 0f);
        m.EnableKeyword("_METALLICSPECGLOSSMAP");
        m.SetTexture("_OcclusionMap", mask);
        m.SetFloat("_OcclusionStrength", 1f);
        m.EnableKeyword("_OCCLUSIONMAP");
        SetEmission(m, emission);
        m.enableInstancing = true;
        EditorUtility.SetDirty(m);
        return m;
    }

    /// <summary>Paint, ceramic, metal, glass, glowing shades (no texture).</summary>
    static Material Plain(string name, string hex, float smooth, float metal = 0f, Color? emission = null, bool glass = false)
    {
        var m = NewMat(name);
        Color c = Slice12Kit.Hex(hex);
        if (glass) c.a = 0.22f;
        m.SetFloat("_WorkflowMode", 1f);
        m.SetColor("_BaseColor", c);
        m.SetTexture("_BaseMap", null);
        m.SetFloat("_Smoothness", smooth);
        m.SetFloat("_Metallic", metal);
        SetEmission(m, emission);
        if (glass)
        {
            m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f); m.SetFloat("_BlendModePreserveSpecular", 1f);
            m.SetFloat("_SrcBlend", (float)BlendMode.One); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One); m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.EnableKeyword("_ALPHAPREMULTIPLY_ON");
            m.renderQueue = (int)RenderQueue.Transparent;
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetShaderPassEnabled("ShadowCaster", false);
        }
        else
        {
            m.SetFloat("_Surface", 0f); m.SetFloat("_ZWrite", 1f);
            m.SetFloat("_SrcBlend", (float)BlendMode.One); m.SetFloat("_DstBlend", (float)BlendMode.Zero);
            m.renderQueue = -1;
            m.SetOverrideTag("RenderType", "Opaque");
            m.SetShaderPassEnabled("ShadowCaster", true);
        }
        m.enableInstancing = true;
        EditorUtility.SetDirty(m);
        return m;
    }

    static class M
    {
        public static Material oak, walnut, pale, white;
        public static Material linen, teal, tealLt, coral, rose, mustard, cream, pink, mint, lilac, sky, navy, sage, plum;
        public static Material brass, chrome, iron, ceramicTeal, ceramicCream, ceramicCoral;
        public static Material shade, opal, starGlow, glass;
        public static Material[] book;
        public static Material[] jam;
    }

    static void MakeMaterials()
    {
        M.oak = Pbr("f12a_oak", "wood", "#d9a672", 1.4f, 0.6f, 0.85f);
        M.walnut = Pbr("f12a_walnut", "wood", "#7d5538", 1.4f, 0.6f, 0.8f);
        M.pale = Pbr("f12a_pale_wood", "wood", "#f0dcc0", 1.4f, 0.5f, 0.8f);
        M.white = Pbr("f12a_white_wood", "wood", "#f6efe6", 1.4f, 0.4f, 0.9f);
        string[] fh = { "#5fa8a2", "#79bdb6", "#e98d74", "#e0708f", "#e8b44a", "#fff1dc", "#f3a3c0", "#8fd9c0", "#a9a6f0", "#82c2ec", "#2c4190", "#9bc29a", "#8a4a6a" };
        string[] fn = { "teal", "teal_lt", "coral", "rose", "mustard", "cream", "pink", "mint", "lilac", "sky", "navy", "sage", "plum" };
        var f = new Material[fh.Length];
        for (int i = 0; i < fh.Length; i++) f[i] = Pbr("f12a_fab_" + fn[i], "linen", fh[i], 0.25f, 1.5f, 0.4f, null, 1f, true);
        M.teal = f[0]; M.tealLt = f[1]; M.coral = f[2]; M.rose = f[3]; M.mustard = f[4]; M.cream = f[5]; M.pink = f[6]; M.mint = f[7]; M.lilac = f[8]; M.sky = f[9]; M.navy = f[10]; M.sage = f[11]; M.plum = f[12];
        M.linen = Pbr("f12a_fab_white", "linen", "#fffaf2", 0.25f, 1.5f, 0.4f, null, 1f, true);
        M.brass = Plain("f12a_brass", "#dcb260", 0.72f, 1f);
        M.chrome = Plain("f12a_chrome", "#d8dce6", 0.85f, 1f);
        M.iron = Plain("f12a_iron", "#34313a", 0.5f, 0.7f);
        M.ceramicTeal = Plain("f12a_ceramic_teal", "#5fb6b0", 0.88f);
        M.ceramicCream = Plain("f12a_ceramic_cream", "#fbf3e6", 0.88f);
        M.ceramicCoral = Plain("f12a_ceramic_coral", "#ef8f7a", 0.88f);
        M.shade = Pbr("f12a_shade", "linen", "#fff0d4", 0.3f, 0.7f, 0.3f, new Color(1.05f, 0.72f, 0.34f), 1f, true);
        M.opal = Plain("f12a_opal", "#fff6e4", 0.9f, 0f, new Color(1.2f, 0.9f, 0.5f));
        M.starGlow = Plain("f12a_star_glow", "#ffe48a", 0.6f, 0f, new Color(1.7f, 1.25f, 0.3f));
        M.glass = Plain("f12a_glass", "#e8f6f4", 0.95f, 0f, null, true);
        string[] bh = { "#d9534f", "#3f7fbf", "#f0c24b", "#4aa57a", "#8e6bc7", "#f08a5d", "#2f4858", "#c8d6a5" };
        M.book = new Material[bh.Length];
        for (int i = 0; i < bh.Length; i++) M.book[i] = Plain("f12a_book_" + i, bh[i], 0.45f);
        string[] jh = { "#c0394f", "#e8a43a", "#e9d9a8", "#6aa84f" };
        M.jam = new Material[jh.Length];
        for (int i = 0; i < jh.Length; i++) M.jam[i] = Plain("f12a_jar_" + i, jh[i], 0.7f);
    }

    // ================================================================ the piece under construction

    sealed class Pc
    {
        public string Key;
        public readonly RMB B = new RMB();
        public readonly List<Material> Mats = new List<Material>();
        public int S(Material m) { int i = Mats.IndexOf(m); if (i < 0) { Mats.Add(m); i = Mats.Count - 1; } return i; }
    }
    static Pc P;

    static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }
    static Vector2 V2(float x, float y) { return new Vector2(x, y); }

    /// <summary>A rounded box: centre, size, bevel radius, segments in the bevel (2 = smooth enough at this camera), euler rotation.</summary>
    static void Bx(Material m, Vector3 c, Vector3 s, float r = 0.012f, int seg = 2, float rx = 0f, float ry = 0f, float rz = 0f)
    {
        P.B.Box(Matrix4x4.TRS(c, Quaternion.Euler(rx, ry, rz), Vector3.one), s, r, P.S(m), seg);
    }

    /// <summary>A soft, stuffed box (cushion, pillow, mattress): the bevel is most of the thickness.</summary>
    static void Pil(Material m, Vector3 c, Vector3 s, float rx = 0f, float ry = 0f, float rz = 0f, int seg = 3)
    {
        float r = Mathf.Min(s.x, Mathf.Min(s.y, s.z)) * 0.5f * 0.86f;
        Bx(m, c, s, r, seg, rx, ry, rz);
    }

    static void Lt(Material m, Vector3 at, Vector2[] prof, int seg = 16) { P.B.Lathe(at, prof, seg, P.S(m)); }
    static void LtM(Material m, Matrix4x4 mat, Vector2[] prof, int seg = 16) { P.B.Lathe(mat, prof, seg, P.S(m)); }

    /// <summary>A round post with a small bevel at both ends, bottom at <paramref name="b"/>.</summary>
    static void Cy(Material m, Vector3 b, float r, float h, int seg = 14, float bev = 0.006f)
    {
        bev = Mathf.Min(bev, r * 0.8f, h * 0.45f);
        Lt(m, b, new[] { V2(0, 0), V2(r - bev, 0), V2(r, bev), V2(r, h - bev), V2(r - bev, h), V2(0, h) }, seg);
    }

    /// <summary>A rod from a to b with the radius r1 at a and r2 at b (legs, poles), rounded at the ends.</summary>
    static void Rod(Material m, Vector3 a, Vector3 b, float r1, float r2, int seg = 10)
    {
        Vector3 d = b - a; float h = d.magnitude;
        if (h < 1e-4f) return;
        float bv = Mathf.Min(0.006f, Mathf.Min(r1, r2) * 0.6f);
        var prof = new[] { V2(0, 0), V2(r1 - bv, 0), V2(r1, bv), V2(r2, h - bv), V2(r2 - bv, h), V2(0, h) };
        LtM(m, Matrix4x4.TRS(a, Quaternion.FromToRotation(Vector3.up, d / h), Vector3.one), prof, seg);
    }

    static void Ball(Material m, Vector3 at, Vector3 diameter, int seg = 14) { P.B.Ball(at, diameter, seg, P.S(m)); }

    /// <summary>A flat disc (cushion top, table top) with a rounded edge.</summary>
    static void Disc(Material m, Vector3 c, float r, float th, int seg = 24, float bev = 0.012f)
    {
        bev = Mathf.Min(bev, th * 0.5f, r * 0.5f);
        Lt(m, c - V(0, th * 0.5f, 0), new[] { V2(0, 0), V2(r - bev, 0), V2(r, bev), V2(r, th - bev), V2(r - bev, th), V2(0, th) }, seg);
    }

    /// <summary>A ring (torus) of radius R and tube radius t at height y.</summary>
    static void Ring(Material m, Vector3 c, float R, float t, int seg = 24, int tube = 6)
    {
        var prof = new Vector2[tube + 1];
        for (int i = 0; i <= tube; i++) { float a = 2f * Mathf.PI * i / tube; prof[i] = V2(R + Mathf.Cos(a) * t, Mathf.Sin(a) * t); }
        Lt(m, c, prof, seg);
    }

    /// <summary>A horizontal bolster along x with rounded ends.</summary>
    static void Bolster(Material m, Vector3 c, float r, float len, int seg = 14)
    {
        float h = len * 0.5f;
        var prof = new[] { V2(0, -h), V2(r * 0.7f, -h), V2(r * 0.95f, -h + r * 0.18f), V2(r, -h + r * 0.4f), V2(r, h - r * 0.4f), V2(r * 0.95f, h - r * 0.18f), V2(r * 0.7f, h), V2(0, h) };
        LtM(m, Matrix4x4.TRS(c, Quaternion.Euler(0, 0, 90f), Vector3.one), prof, seg);
    }

    // ================================================================ the 28 pieces

    static void BuildPiece(HomePiece p)
    {
        float W = p.W * 0.5f, D = p.D * 0.5f;
        switch (KeyOf(p))
        {
            case "sofa": Sofa(); break;
            case "armchair": Armchair(); break;
            case "chair": Chair(); break;
            case "bench": Bench(); break;
            case "beanbag": Beanbag(); break;
            case "stool": Stool(); break;
            case "table_low": TableLow(); break;
            case "table_round": TableRound(); break;
            case "desk": Desk(); break;
            case "table_dining": TableDining(); break;
            case "table_side": TableSide(); break;
            case "bed_single": Bed(W, D, 0.82f, M.oak, M.pink, 1, 0); break;
            case "bed_day": Bed(W, D, 0.72f, M.walnut, M.mint, 0, 1); break;
            case "bed_big": Bed(W, D, 0.95f, M.walnut, M.lilac, 2, 2); break;
            case "bed_bunk": Bunk(W, D); break;
            case "lamp_floor": LampFloor(); break;
            case "lamp_table": LampTable(); break;
            case "lamp_globe": LampGlobe(); break;
            case "lamp_star": LampStar(); break;
            case "rug_round": RugRound(W); break;
            case "rug_big": RugBig(W, D); break;
            case "rug_star": RugStar(W); break;
            case "rug_runner": RugRunner(W, D); break;
            case "shelf_books": ShelfBooks(); break;
            case "shelf_cubby": ShelfCubby(); break;
            case "shelf_guitar": ShelfGuitar(); break;
            case "shelf_crates": ShelfCrates(); break;
            case "shelf_jars": ShelfJars(); break;
            default: throw new Exception("no design for " + p.Id);
        }
    }

    // ---------------- seating

    static void Sofa()
    {
        if (WorldTour.World.Furn40.HomePieces) { Sofa40(); return; }   // FURN40
        Bx(M.teal, V(0, 0.27f, 0.02f), V(1.94f, 0.22f, 0.9f), 0.05f);
        foreach (float sx in new[] { -1f, 1f }) Bx(M.teal, V(sx * 0.86f, 0.42f, 0f), V(0.22f, 0.52f, 0.96f), 0.09f, 3);
        Bx(M.teal, V(0, 0.56f, 0.4f), V(1.94f, 0.66f, 0.2f), 0.09f, 3);
        foreach (float sx in new[] { -1f, 1f })
        {
            Pil(M.tealLt, V(sx * 0.405f, 0.43f, -0.08f), V(0.79f, 0.16f, 0.68f));
            Pil(M.tealLt, V(sx * 0.405f, 0.69f, 0.22f), V(0.78f, 0.4f, 0.16f), 9f);
        }
        Pil(M.mustard, V(-0.62f, 0.64f, 0.02f), V(0.32f, 0.3f, 0.1f), -14f, 24f, 8f);
        Pil(M.coral, V(0.64f, 0.62f, 0.04f), V(0.28f, 0.28f, 0.1f), -10f, -20f, -6f);
        foreach (float sx in new[] { -1f, 1f }) foreach (float sz in new[] { -1f, 1f }) Rod(M.oak, V(sx * 0.84f, 0f, sz * 0.38f), V(sx * 0.84f, 0.17f, sz * 0.38f), 0.03f, 0.04f, 10);
    }

    static void Armchair()
    {
        if (WorldTour.World.Furn40.HomePieces) { Armchair40(); return; }   // FURN40
        Bx(M.coral, V(0, 0.27f, 0.02f), V(0.92f, 0.22f, 0.88f), 0.05f);
        foreach (float sx in new[] { -1f, 1f }) Bx(M.coral, V(sx * 0.39f, 0.42f, 0f), V(0.18f, 0.5f, 0.92f), 0.08f, 3);
        Bx(M.coral, V(0, 0.56f, 0.38f), V(0.92f, 0.66f, 0.2f), 0.09f, 3);
        Pil(M.cream, V(0, 0.43f, -0.07f), V(0.56f, 0.16f, 0.66f));
        Pil(M.cream, V(0, 0.69f, 0.22f), V(0.54f, 0.4f, 0.15f), 9f);
        Pil(M.mustard, V(0.14f, 0.6f, 0.06f), V(0.26f, 0.26f, 0.09f), -14f, -22f, 6f);
        foreach (float sx in new[] { -1f, 1f }) foreach (float sz in new[] { -1f, 1f }) Rod(M.oak, V(sx * 0.37f, 0f, sz * 0.36f), V(sx * 0.37f, 0.17f, sz * 0.36f), 0.028f, 0.038f, 10);
    }

    static void Chair()
    {
        if (WorldTour.World.Furn40.HomePieces) { Chair40(); return; }   // FURN40
        foreach (float sx in new[] { -1f, 1f })
        {
            Rod(M.oak, V(sx * 0.18f, 0f, -0.18f), V(sx * 0.18f, 0.46f, -0.18f), 0.014f, 0.019f);
            Rod(M.oak, V(sx * 0.18f, 0f, 0.18f), V(sx * 0.18f, 0.95f, 0.18f), 0.014f, 0.02f);
            Bx(M.oak, V(sx * 0.18f, 0.2f, 0f), V(0.018f, 0.018f, 0.34f), 0.006f, 1);
        }
        Bx(M.oak, V(0, 0.2f, -0.18f), V(0.34f, 0.018f, 0.018f), 0.006f, 1);
        Bx(M.oak, V(0, 0.2f, 0.18f), V(0.34f, 0.018f, 0.018f), 0.006f, 1);
        Bx(M.oak, V(0, 0.46f, 0f), V(0.42f, 0.035f, 0.42f), 0.014f);
        Pil(M.mustard, V(0, 0.5f, -0.005f), V(0.38f, 0.06f, 0.38f), 0, 0, 0, 2);
        Bx(M.oak, V(0, 0.87f, 0.185f), V(0.37f, 0.11f, 0.026f), 0.012f);
        Bx(M.oak, V(0, 0.64f, 0.185f), V(0.37f, 0.035f, 0.024f), 0.01f, 1);
        foreach (float x in new[] { -0.09f, 0f, 0.09f }) Bx(M.oak, V(x, 0.76f, 0.185f), V(0.03f, 0.14f, 0.02f), 0.008f, 1);
    }

    static void Bench()
    {
        if (WorldTour.World.Furn40.HomePieces) { Bench40(); return; }   // FURN40
        foreach (float z in new[] { -0.14f, 0f, 0.14f }) Bx(M.oak, V(0, 0.44f, z), V(1.46f, 0.035f, 0.125f), 0.012f);
        foreach (float sx in new[] { -1f, 1f })
        {
            Bx(M.iron, V(sx * 0.64f, 0.21f, -0.17f), V(0.035f, 0.42f, 0.035f), 0.008f, 1);
            Bx(M.iron, V(sx * 0.64f, 0.43f, 0.2f), V(0.035f, 0.86f, 0.035f), 0.008f, 1);
            Bx(M.iron, V(sx * 0.64f, 0.4f, 0.02f), V(0.03f, 0.03f, 0.4f), 0.008f, 1);
            Bx(M.iron, V(sx * 0.64f, 0.15f, 0.02f), V(0.03f, 0.03f, 0.4f), 0.008f, 1);
        }
        Bx(M.oak, V(0, 0.63f, 0.225f), V(1.46f, 0.1f, 0.026f), 0.01f);
        Bx(M.oak, V(0, 0.77f, 0.225f), V(1.46f, 0.1f, 0.026f), 0.01f);
        Pil(M.mint, V(0, 0.5f, -0.04f), V(1.18f, 0.07f, 0.34f), 0, 0, 0, 2);
        Pil(M.mustard, V(-0.42f, 0.62f, 0.12f), V(0.3f, 0.24f, 0.08f), -14f, 8f, 0, 2);
    }

    static void Beanbag()
    {
        if (WorldTour.World.Furn40.HomePieces) { Beanbag40(); return; }   // FURN40
        int a = P.B.VertexCount;
        Ball(M.rose, V(0, 0.285f, 0), V(0.96f, 0.56f, 0.96f), 22);
        P.B.Lumps(a, 0.014f, 9f, 3.1f);
        int b = P.B.VertexCount;
        Ball(M.rose, V(0.06f, 0.445f, 0.09f), V(0.62f, 0.34f, 0.56f), 16);
        P.B.Lumps(b, 0.012f, 11f, 1.7f);
        Ring(M.pink, V(0, 0.275f, 0), 0.482f, 0.011f, 28, 5);
        Ball(M.pink, V(-0.05f, 0.515f, -0.1f), V(0.22f, 0.07f, 0.22f), 10);
    }

    static void Stool()
    {
        if (WorldTour.World.Furn40.HomePieces) { Stool40(); return; }   // FURN40
        Lt(M.mustard, V(0, 0.5f, 0), new[] { V2(0, 0), V2(0.19f, 0), V2(0.215f, 0.015f), V2(0.215f, 0.045f), V2(0.19f, 0.07f), V2(0.1f, 0.079f), V2(0, 0.08f) }, 20);
        Cy(M.oak, V(0, 0.46f, 0), 0.19f, 0.04f, 20);
        for (int i = 0; i < 4; i++)
        {
            float a = (45f + i * 90f) * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
            Rod(M.oak, V(0.2f * c, 0f, 0.2f * s), V(0.13f * c, 0.47f, 0.13f * s), 0.016f, 0.02f);
        }
        Ring(M.oak, V(0, 0.2f, 0), 0.165f, 0.011f, 24, 5);
    }

    // ---------------- tables

    static void TableLow()
    {
        if (WorldTour.World.Furn40.HomePieces) { TableLow40(); return; }   // FURN40
        Bx(M.oak, V(0, 0.455f, 0), V(1.46f, 0.05f, 0.96f), 0.02f);
        Bx(M.pale, V(0, 0.16f, 0), V(1.3f, 0.025f, 0.8f), 0.01f, 1);
        foreach (float sx in new[] { -1f, 1f }) foreach (float sz in new[] { -1f, 1f })
            Rod(M.walnut, V(sx * 0.66f, 0f, sz * 0.4f), V(sx * 0.64f, 0.43f, sz * 0.39f), 0.02f, 0.03f);
        Bx(M.book[1], V(-0.35f, 0.19f, 0.05f), V(0.28f, 0.035f, 0.2f), 0.004f, 1, 0, 14f);
        Bx(M.book[2], V(-0.35f, 0.22f, 0.05f), V(0.24f, 0.03f, 0.17f), 0.004f, 1, 0, -8f);
        Ball(M.ceramicCoral, V(0.45f, 0.255f, 0f), V(0.2f, 0.2f, 0.2f), 12);
    }

    static void TableRound()
    {
        if (WorldTour.World.Furn40.HomePieces) { TableRound40(); return; }   // FURN40
        Lt(M.oak, V(0, 0.84f, 0), new[] { V2(0, 0), V2(0.455f, 0), V2(0.48f, 0.013f), V2(0.48f, 0.037f), V2(0.455f, 0.05f), V2(0, 0.05f) }, 32);
        Cy(M.walnut, V(0, 0.8f, 0), 0.2f, 0.045f, 20);
        Lt(M.walnut, V(0, 0, 0), new[] { V2(0, 0), V2(0.3f, 0), V2(0.31f, 0.012f), V2(0.3f, 0.026f), V2(0.2f, 0.05f), V2(0.07f, 0.09f), V2(0.055f, 0.2f), V2(0.07f, 0.45f), V2(0.085f, 0.68f), V2(0.13f, 0.79f), V2(0, 0.8f) }, 22);
        Ring(M.brass, V(0, 0.46f, 0), 0.07f, 0.012f, 18, 5);
    }

    static void Desk()
    {
        if (WorldTour.World.Furn40.HomePieces) { Desk40(); return; }   // FURN40
        Bx(M.oak, V(0, 0.745f, 0), V(1.96f, 0.045f, 0.96f), 0.016f);
        Bx(M.oak, V(-0.7f, 0.375f, 0f), V(0.5f, 0.72f, 0.88f), 0.016f);
        for (int i = 0; i < 3; i++)
        {
            float y = 0.13f + i * 0.23f;
            Bx(M.pale, V(-0.7f, y + 0.05f, -0.452f), V(0.44f, 0.2f, 0.022f), 0.008f, 1);
            Bx(M.brass, V(-0.7f, y + 0.07f, -0.477f), V(0.14f, 0.02f, 0.02f), 0.008f, 1);
        }
        Bx(M.oak, V(0.93f, 0.375f, 0f), V(0.04f, 0.72f, 0.86f), 0.014f);
        Bx(M.oak, V(0.2f, 0.46f, 0.4f), V(1.4f, 0.5f, 0.024f), 0.01f, 1);
        Bx(M.book[1], V(0.5f, 0.78f, -0.12f), V(0.3f, 0.025f, 0.22f), 0.004f, 1, 0, 12f);
        Bx(M.cream, V(0.5f, 0.795f, -0.12f), V(0.27f, 0.01f, 0.2f), 0.002f, 0, 0, 12f);
        Cy(M.ceramicTeal, V(0.82f, 0.77f, 0.22f), 0.045f, 0.1f, 14, 0.008f);
        Rod(M.book[0], V(0.81f, 0.86f, 0.22f), V(0.79f, 1.0f, 0.23f), 0.006f, 0.006f, 6);
        Rod(M.book[2], V(0.83f, 0.86f, 0.22f), V(0.86f, 0.99f, 0.21f), 0.006f, 0.006f, 6);
    }

    static void TableDining()
    {
        if (WorldTour.World.Furn40.HomePieces) { TableDining40(); return; }   // FURN40
        Bx(M.oak, V(0, 0.775f, 0), V(1.96f, 0.05f, 1.46f), 0.02f);
        Bx(M.walnut, V(0, 0.715f, 0), V(1.76f, 0.07f, 1.26f), 0.012f, 1);
        foreach (float sx in new[] { -1f, 1f }) foreach (float sz in new[] { -1f, 1f })
            Lt(M.walnut, V(sx * 0.84f, 0f, sz * 0.6f), new[] { V2(0, 0), V2(0.028f, 0), V2(0.03f, 0.02f), V2(0.04f, 0.1f), V2(0.026f, 0.3f), V2(0.03f, 0.5f), V2(0.04f, 0.62f), V2(0.05f, 0.75f), V2(0, 0.75f) }, 12);
        Bx(M.cream, V(0, 0.803f, 0), V(0.36f, 0.006f, 1.4f), 0.003f, 1);
        Lt(M.ceramicCream, V(0, 0.806f, 0.1f), new[] { V2(0, 0), V2(0.07f, 0), V2(0.1f, 0.025f), V2(0.17f, 0.075f), V2(0.175f, 0.08f), V2(0.16f, 0.08f), V2(0.09f, 0.045f), V2(0, 0.035f) }, 18);
        Ball(M.coral, V(-0.04f, 0.9f, 0.1f), V(0.12f, 0.12f, 0.12f), 10);
        Ball(M.mustard, V(0.05f, 0.9f, 0.14f), V(0.12f, 0.12f, 0.12f), 10);
        Ball(M.sage, V(0.0f, 0.92f, 0.07f), V(0.12f, 0.12f, 0.12f), 10);
    }

    static void TableSide()
    {
        if (WorldTour.World.Furn40.HomePieces) { TableSide40(); return; }   // FURN40
        Lt(M.oak, V(0, 0.52f, 0), new[] { V2(0, 0), V2(0.2f, 0), V2(0.22f, 0.012f), V2(0.22f, 0.028f), V2(0.2f, 0.04f), V2(0, 0.04f) }, 24);
        for (int i = 0; i < 3; i++)
        {
            float a = (90f + i * 120f) * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
            Rod(M.brass, V(0.18f * c, 0f, 0.18f * s), V(0.1f * c, 0.52f, 0.1f * s), 0.011f, 0.014f, 8);
        }
        Disc(M.oak, V(0, 0.2f, 0), 0.15f, 0.02f, 20, 0.008f);
        Ring(M.brass, V(0, 0.5f, 0), 0.115f, 0.009f, 18, 5);
    }

    // ---------------- beds (head at +z)

    /// <summary>style 0 cosy single (arched headboard panel, footboard), 1 day bed (back and one arm, bolsters), 2 big bed (tall headboard, four pillows).</summary>
    static void Bed(float W, float D, float H, Material frame, Material blanket, int pillows, int style)
    {
        if (WorldTour.World.Furn40.HomePieces) { Bed40(W, D, H, frame, blanket, pillows, style); return; }   // FURN40
        Bx(frame, V(0, 0.22f, 0), V(W - 0.04f, 0.16f, D - 0.04f), 0.03f);
        foreach (float sx in new[] { -1f, 1f }) foreach (float sz in new[] { -1f, 1f })
            Rod(frame, V(sx * (W / 2f - 0.12f), 0f, sz * (D / 2f - 0.12f)), V(sx * (W / 2f - 0.12f), 0.15f, sz * (D / 2f - 0.12f)), 0.032f, 0.042f);
        Pil(M.cream, V(0, 0.4f, -0.04f), V(W - 0.14f, 0.2f, D - 0.18f), 0, 0, 0, 3);
        float L = D * 0.62f, zFoot = -D / 2f + 0.09f, zTop = zFoot + L;
        Pil(blanket, V(0, 0.5f, zFoot + L / 2f), V(W - 0.1f, 0.13f, L));
        Pil(M.cream, V(0, 0.565f, zTop - 0.1f), V(W - 0.11f, 0.06f, 0.22f), 0, 0, 0, 2);
        // headboard
        float hy0 = 0.12f;
        Bx(frame, V(0, (hy0 + H) / 2f, D / 2f - 0.04f), V(W - 0.04f, H - hy0, 0.07f), 0.035f, 3);
        Bx(style == 1 ? M.pale : M.pale, V(0, (hy0 + H) / 2f + 0.02f, D / 2f - 0.085f), V(W - 0.3f, (H - hy0) * 0.6f, 0.02f), 0.012f, 2);
        if (style != 1) Bx(frame, V(0, 0.34f, -D / 2f + 0.04f), V(W - 0.04f, 0.28f, 0.05f), 0.022f, 2);
        if (style == 1)
        {
            Bx(frame, V(-W / 2f + 0.05f, 0.5f, 0f), V(0.06f, 0.55f, D - 0.04f), 0.025f);
            Bolster(M.cream, V(0.1f, 0.64f, D / 2f - 0.2f), 0.1f, W * 0.55f);
            Bolster(M.sky, V(0.1f, 0.62f, -D / 2f + 0.22f), 0.08f, W * 0.55f);
            return;
        }
        float py = 0.585f, pz = D / 2f - 0.3f;
        if (pillows == 1) Pil(M.linen, V(0, py, pz), V(0.82f, 0.14f, 0.38f), -12f);
        else
        {
            Pil(M.linen, V(-W * 0.2f, py, pz), V(0.68f, 0.15f, 0.4f), -12f, 4f);
            Pil(M.linen, V(W * 0.2f, py, pz), V(0.68f, 0.15f, 0.4f), -12f, -4f);
            Pil(M.rose, V(-W * 0.2f, py + 0.12f, pz - 0.16f), V(0.38f, 0.12f, 0.3f), -22f, 10f);
            Pil(M.mustard, V(W * 0.2f, py + 0.12f, pz - 0.16f), V(0.32f, 0.12f, 0.28f), -22f, -12f);
        }
    }

    static void Bunk(float W, float D)
    {
        if (WorldTour.World.Furn40.HomePieces) { Bunk40(W, D); return; }   // FURN40
        float px = W / 2f - 0.05f, pz = D / 2f - 0.05f;
        foreach (float sx in new[] { -1f, 1f }) foreach (float sz in new[] { -1f, 1f })
            Bx(M.oak, V(sx * px, 0.95f, sz * pz), V(0.07f, 1.9f, 0.07f), 0.03f, 2);
        // lower bunk
        Bx(M.oak, V(0, 0.28f, 0), V(W - 0.1f, 0.07f, D - 0.1f), 0.02f);
        Pil(M.cream, V(0, 0.38f, 0), V(W - 0.2f, 0.16f, D - 0.2f), 0, 0, 0, 3);
        Pil(M.sky, V(0, 0.46f, -0.3f), V(W - 0.22f, 0.1f, 1.7f), 0, 0, 0, 3);
        Pil(M.linen, V(0, 0.52f, D / 2f - 0.3f), V(0.7f, 0.12f, 0.36f), -12f, 0, 0, 3);
        // upper bunk
        Bx(M.oak, V(0, 1.25f, 0), V(W - 0.1f, 0.07f, D - 0.1f), 0.02f);
        Pil(M.cream, V(0, 1.35f, 0), V(W - 0.2f, 0.16f, D - 0.2f), 0, 0, 0, 3);
        Pil(M.coral, V(0, 1.43f, -0.3f), V(W - 0.22f, 0.1f, 1.7f), 0, 0, 0, 3);
        Pil(M.linen, V(0, 1.49f, D / 2f - 0.3f), V(0.7f, 0.12f, 0.36f), -12f, 0, 0, 3);
        Bx(M.oak, V(0, 1.68f, D / 2f - 0.05f), V(W - 0.1f, 0.3f, 0.04f), 0.015f);
        Bx(M.oak, V(0, 1.6f, -D / 2f + 0.05f), V(W - 0.1f, 0.24f, 0.04f), 0.015f);
        foreach (float sx in new[] { -1f, 1f })
        {
            Bx(M.oak, V(sx * px, 1.6f, 0f), V(0.04f, 0.1f, D - 0.1f), 0.015f, 1);
            if (sx < 0) Bx(M.oak, V(sx * px, 1.72f, 0f), V(0.04f, 0.1f, D - 0.1f), 0.015f, 1);
        }
        // ladder on the front, east side
        foreach (float x in new[] { 0.55f, 0.85f }) Bx(M.walnut, V(x, 0.66f, -D / 2f + 0.03f), V(0.04f, 1.32f, 0.04f), 0.014f, 1);
        for (int i = 0; i < 5; i++) Bx(M.walnut, V(0.7f, 0.25f + i * 0.25f, -D / 2f + 0.03f), V(0.3f, 0.035f, 0.04f), 0.014f, 1);
    }

    // ---------------- lamps (emissive shade, a real light that Furn12LampGlow keeps to three in the room)

    // The shipped pipeline (UniversalRP_3D) renders no additional real-time lights, so a point light would do nothing: each lamp glows instead
    // (an emissive shade for the bloom, a soft additive halo around the shade that faces the home camera, and a warm pool of light on the floor).
    static void MakeLight(Vector3 at, float haloSize, float poolSize)
    {
        lampAt = at; lampHalo = haloSize; lampPool = poolSize; lampOn = true;
    }
    static Vector3 lampAt; static float lampHalo, lampPool; static bool lampOn;

    static void LampFloor()
    {
        if (WorldTour.World.Furn40.HomePieces) { LampFloor40(); return; }   // FURN40
        Lt(M.iron, V(0, 0, 0), new[] { V2(0, 0), V2(0.15f, 0), V2(0.17f, 0.012f), V2(0.17f, 0.024f), V2(0.1f, 0.045f), V2(0.025f, 0.065f), V2(0, 0.065f) }, 22);
        Cy(M.brass, V(0, 0.05f, 0), 0.012f, 1.4f, 10, 0.003f);
        Ring(M.brass, V(0, 0.8f, 0), 0.012f, 0.016f, 12, 5);
        Lt(M.shade, V(0, 1.44f, 0), new[] { V2(0, 0), V2(0.205f, 0), V2(0.21f, 0.01f), V2(0.157f, 0.33f), V2(0.15f, 0.34f), V2(0, 0.34f) }, 24);
        Ring(M.brass, V(0, 1.44f, 0), 0.208f, 0.005f, 24, 4);
        Cy(M.brass, V(0, 1.78f, 0), 0.012f, 0.02f, 8, 0.004f);
        MakeLight(V(0, 1.6f, -0.02f), 0.95f, 2.6f);
    }

    static void LampTable()
    {
        if (WorldTour.World.Furn40.HomePieces) { LampTable40(); return; }   // FURN40
        Lt(M.ceramicTeal, V(0, 0, 0), new[] { V2(0, 0), V2(0.1f, 0), V2(0.115f, 0.02f), V2(0.13f, 0.08f), V2(0.12f, 0.16f), V2(0.07f, 0.25f), V2(0.04f, 0.29f), V2(0.03f, 0.31f), V2(0, 0.31f) }, 22);
        Cy(M.brass, V(0, 0.3f, 0), 0.012f, 0.05f, 8, 0.003f);
        Lt(M.shade, V(0, 0.31f, 0), new[] { V2(0, 0), V2(0.195f, 0), V2(0.2f, 0.008f), V2(0.15f, 0.24f), V2(0.145f, 0.25f), V2(0, 0.25f) }, 24);
        Cy(M.brass, V(0, 0.56f, 0), 0.012f, 0.025f, 8, 0.004f);
        MakeLight(V(0, 0.44f, -0.02f), 0.7f, 1.7f);
    }

    static void LampGlobe()
    {
        for (int i = 0; i < 3; i++)
        {
            float a = (90f + i * 120f) * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
            Rod(M.walnut, V(0.21f * c, 0f, 0.21f * s), V(0.045f * c, 0.95f, 0.045f * s), 0.016f, 0.02f);
        }
        Cy(M.brass, V(0, 0.88f, 0), 0.06f, 0.06f, 14, 0.008f);
        Lt(M.brass, V(0, 0.94f, 0), new[] { V2(0, 0), V2(0.075f, 0), V2(0.1f, 0.04f), V2(0.092f, 0.052f), V2(0.07f, 0.03f), V2(0, 0.02f) }, 18);
        Ball(M.opal, V(0, 1.17f, 0), V(0.4f, 0.4f, 0.4f), 22);
        MakeLight(V(0, 1.17f, -0.02f), 0.95f, 2.6f);
    }

    static void LampStar()
    {
        Lt(M.iron, V(0, 0, 0), new[] { V2(0, 0), V2(0.15f, 0), V2(0.17f, 0.012f), V2(0.17f, 0.024f), V2(0.1f, 0.045f), V2(0.025f, 0.065f), V2(0, 0.065f) }, 22);
        Cy(M.brass, V(0, 0.05f, 0), 0.012f, 1.12f, 10, 0.003f);
        Vector3 c = V(0, 1.3f, 0);
        Ball(M.starGlow, c, V(0.24f, 0.24f, 0.15f), 16);
        var arm = new[] { V2(0, 0), V2(0.085f, 0), V2(0.08f, 0.03f), V2(0.045f, 0.1f), V2(0.018f, 0.17f), V2(0.006f, 0.2f), V2(0, 0.205f) };
        for (int k = 0; k < 5; k++) LtM(M.starGlow, Matrix4x4.TRS(c, Quaternion.Euler(0, 0, k * 72f), Vector3.one), arm, 12);
        MakeLight(V(0, 1.3f, -0.14f), 1.0f, 2.4f);
    }

    // ---------------- rugs (flat: 0.03 to 0.056 m thick, layered like tufted pattern)

    static Vector2[] RugDisc(float r, float top, float bev = 0.008f)
    {
        return new[] { V2(0, 0), V2(r - bev, 0), V2(r, bev * 0.6f), V2(r, top - bev), V2(r - bev, top), V2(0, top) };
    }

    static void RugRound(float W)
    {
        if (WorldTour.World.Furn40.HomePieces) { RugRound40(W); return; }   // FURN40
        float R = W / 2f - 0.02f;
        Lt(M.rose, V(0, 0, 0), RugDisc(R, 0.03f), 56);
        Lt(M.cream, V(0, 0, 0), RugDisc(R * 0.78f, 0.034f), 48);
        Lt(M.rose, V(0, 0, 0), RugDisc(R * 0.58f, 0.038f), 40);
        Lt(M.cream, V(0, 0, 0), RugDisc(R * 0.38f, 0.042f), 32);
        Lt(M.rose, V(0, 0, 0), RugDisc(R * 0.15f, 0.046f), 24);
    }

    static void RugBig(float W, float D)
    {
        if (WorldTour.World.Furn40.HomePieces) { RugBig40(W, D); return; }   // FURN40
        float lx = W - 0.04f, lz = D - 0.04f;
        Bx(M.navy, V(0, 0.015f, 0), V(lx - 0.1f, 0.03f, lz), 0.012f);
        Bx(M.sky, V(0, 0.02f, 0), V(lx - 0.5f, 0.036f, lz - 0.5f), 0.01f, 1);
        float ix = lx - 0.9f, iz = lz - 0.9f;
        Bx(M.cream, V(0, 0.02f, iz / 2f), V(ix, 0.04f, 0.04f), 0.01f, 1);
        Bx(M.cream, V(0, 0.02f, -iz / 2f), V(ix, 0.04f, 0.04f), 0.01f, 1);
        Bx(M.cream, V(ix / 2f, 0.02f, 0), V(0.04f, 0.04f, iz), 0.01f, 1);
        Bx(M.cream, V(-ix / 2f, 0.02f, 0), V(0.04f, 0.04f, iz), 0.01f, 1);
        var sq = Matrix4x4.TRS(V(0, 0, 0), Quaternion.identity, V(1f, 1f, 0.62f));
        LtM(M.cream, sq, RugDisc(0.75f, 0.046f), 36);
        LtM(M.navy, sq, RugDisc(0.55f, 0.05f), 32);
        LtM(M.mustard, sq, RugDisc(0.3f, 0.054f), 24);
        for (int i = 0; i < 16; i++)   // fringe at both short ends
        {
            float z = -lz / 2f + 0.08f + i * (lz - 0.16f) / 15f;
            foreach (float s in new[] { -1f, 1f }) Bx(M.cream, V(s * (lx / 2f - 0.025f), 0.007f, z), V(0.1f, 0.014f, 0.022f), 0f, 0);
        }
    }

    /// <summary>Flat star: ten convex wedges laid on the floor (point toward +z), thickness 0.012.</summary>
    static void FlatStar(Material m, float y, float outer, float inner)
    {
        var mat = Matrix4x4.TRS(V(0, y, 0), Quaternion.Euler(-90f, 0f, 0f), Vector3.one);
        for (int k = 0; k < 10; k++)
        {
            float a0 = (-90f + k * 36f) * Mathf.Deg2Rad, a1 = (-90f + (k + 1) * 36f) * Mathf.Deg2Rad;
            float r0 = k % 2 == 0 ? outer : inner, r1 = k % 2 == 0 ? inner : outer;
            Vector2[] tri = { V2(0, 0), V2(Mathf.Cos(a0) * r0, Mathf.Sin(a0) * r0), V2(Mathf.Cos(a1) * r1, Mathf.Sin(a1) * r1) };
            P.B.Extrude(mat, tri, 0.012f, P.S(m));
        }
    }

    static void RugStar(float W)
    {
        if (WorldTour.World.Furn40.HomePieces) { RugStar40(W); return; }   // FURN40
        float R = W / 2f - 0.02f;
        Lt(M.lilac, V(0, 0, 0), RugDisc(R, 0.03f), 56);
        Lt(M.cream, V(0, 0, 0), new[] { V2(R * 0.86f, 0), V2(R * 0.9f, 0), V2(R * 0.9f, 0.034f), V2(R * 0.86f, 0.034f) }, 56);
        FlatStar(M.mustard, 0.036f, R * 0.74f, R * 0.32f);
        FlatStar(M.cream, 0.0445f, R * 0.4f, R * 0.17f);
        Lt(M.mustard, V(0, 0, 0), RugDisc(R * 0.05f, 0.052f, 0.004f), 16);
    }

    static void RugRunner(float W, float D)
    {
        if (WorldTour.World.Furn40.HomePieces) { RugRunner40(W, D); return; }   // FURN40
        float lx = W - 0.14f, lz = D - 0.04f;
        Bx(M.mint, V(0, 0.014f, 0), V(lx, 0.028f, lz), 0.012f);
        for (int i = -2; i <= 2; i++)
        {
            Bx(M.cream, V(i * 0.62f, 0.016f, 0), V(0.14f, 0.032f, lz - 0.1f), 0.008f, 1);
            if (i < 2) Bx(M.coral, V(i * 0.62f + 0.31f, 0.016f, 0), V(0.05f, 0.031f, lz - 0.1f), 0.006f, 1);
        }
        Bx(M.navy, V(0, 0.016f, lz / 2f - 0.05f), V(lx - 0.1f, 0.031f, 0.025f), 0.006f, 1);
        Bx(M.navy, V(0, 0.016f, -lz / 2f + 0.05f), V(lx - 0.1f, 0.031f, 0.025f), 0.006f, 1);
        for (int i = 0; i < 12; i++)
        {
            float z = -lz / 2f + 0.06f + i * (lz - 0.12f) / 11f;
            foreach (float s in new[] { -1f, 1f }) Bx(M.cream, V(s * (lx / 2f + 0.02f), 0.007f, z), V(0.1f, 0.014f, 0.022f), 0f, 0);
        }
    }

    // ---------------- shelves (back at +z)

    static void ShelfBooks()
    {
        if (WorldTour.World.Furn40.HomePieces) { ShelfBooks40(); return; }   // FURN40
        var rnd = new System.Random(7);
        foreach (float sx in new[] { -1f, 1f }) Bx(M.walnut, V(sx * 0.98f, 1.0f, 0f), V(0.04f, 2.0f, 0.46f), 0.012f, 1);
        Bx(M.oak, V(0, 1.98f, 0f), V(2.0f, 0.04f, 0.48f), 0.016f);
        Bx(M.walnut, V(0, 0.05f, -0.01f), V(1.94f, 0.1f, 0.44f), 0.012f, 1);
        Bx(M.walnut, V(0, 1.0f, 0.22f), V(1.94f, 1.98f, 0.02f), 0f, 0);
        float[] boards = { 0.585f, 1.055f, 1.515f };
        foreach (float y in boards) Bx(M.oak, V(0, y - 0.015f, 0f), V(1.94f, 0.03f, 0.44f), 0.01f, 1);
        float[] bottoms = { 0.1f, 0.6f, 1.07f, 1.53f };
        float[] limit = { 0.92f, 0.3f, 0.92f, -0.35f };
        for (int row = 0; row < 4; row++)
        {
            float x = -0.9f, y0 = bottoms[row];
            int lean = row == 1 ? 12 : (row == 2 ? 16 : -1);
            for (int i = 0; i < 40 && x < limit[row]; i++)
            {
                float w = 0.03f + (float)rnd.NextDouble() * 0.035f, h = 0.27f + (float)rnd.NextDouble() * 0.13f, d = 0.22f + (float)rnd.NextDouble() * 0.06f;
                Material bm = M.book[rnd.Next(M.book.Length)];
                if (i == lean)
                {
                    float ang = 16f, sa = Mathf.Sin(ang * Mathf.Deg2Rad), ca = Mathf.Cos(ang * Mathf.Deg2Rad);
                    Bx(bm, V(x + h * 0.5f * sa + w * 0.5f, y0 + h * 0.5f * ca + 0.01f, 0.0f), V(w, h, d), 0f, 0, 0, 0, -ang);
                    x += h * sa + w + 0.02f;
                    continue;
                }
                Bx(bm, V(x + w * 0.5f, y0 + h * 0.5f, 0.0f), V(w, h, d), 0f, 0);
                x += w + 0.004f + (rnd.NextDouble() < 0.15 ? 0.03f : 0f);
            }
            if (row == 1)
            {
                Bx(M.book[3], V(0.55f, y0 + 0.02f, 0f), V(0.34f, 0.04f, 0.24f), 0f, 0, 0, 5f);
                Bx(M.book[1], V(0.55f, y0 + 0.055f, 0f), V(0.3f, 0.03f, 0.22f), 0f, 0, 0, -8f);
                Bx(M.book[5], V(0.55f, y0 + 0.085f, 0f), V(0.26f, 0.03f, 0.2f), 0f, 0, 0, 10f);
                Ball(M.coral, V(0.82f, y0 + 0.1f, 0f), V(0.18f, 0.2f, 0.18f), 12);
            }
            if (row == 3)
            {
                Bx(M.book[3], V(0.3f, y0 + 0.02f, 0f), V(0.3f, 0.04f, 0.22f), 0f, 0, 0, 6f);
                Bx(M.book[1], V(0.3f, y0 + 0.055f, 0f), V(0.26f, 0.03f, 0.2f), 0f, 0, 0, -9f);
                Ball(M.ceramicTeal, V(0.62f, y0 + 0.11f, 0f), V(0.2f, 0.22f, 0.2f), 12);
                Bx(M.iron, V(-0.28f, y0 + 0.1f, 0f), V(0.012f, 0.2f, 0.16f), 0f, 0);
            }
        }
    }

    static void ShelfCubby()
    {
        if (WorldTour.World.Furn40.HomePieces) { ShelfCubby40(); return; }   // FURN40
        float legH = 0.1f;
        foreach (float sx in new[] { -1f, 1f }) foreach (float sz in new[] { -1f, 1f })
            Rod(M.oak, V(sx * 0.42f, 0f, sz * 0.18f), V(sx * 0.42f, legH + 0.01f, sz * 0.18f), 0.016f, 0.022f, 8);
        foreach (float sx in new[] { -1f, 1f }) Bx(M.pale, V(sx * 0.485f, (legH + 1.2f) / 2f, 0f), V(0.03f, 1.2f - legH, 0.46f), 0.01f, 1);
        Bx(M.pale, V(0, (legH + 1.2f) / 2f, 0f), V(0.03f, 1.2f - legH, 0.46f), 0.01f, 1);
        foreach (float y in new[] { legH + 0.015f, 0.5f, 0.9f, 1.185f }) Bx(M.pale, V(0, y, 0f), V(1.0f, 0.03f, 0.46f), 0.01f, 1);
        Bx(M.mint, V(0, 0.65f, 0.22f), V(0.96f, 1.1f, 0.016f), 0f, 0);
        Pil(M.coral, V(-0.25f, 0.325f, -0.02f), V(0.4f, 0.24f, 0.34f), 0, 0, 0, 2);
        Bx(M.cream, V(-0.25f, 0.455f, -0.02f), V(0.36f, 0.02f, 0.3f), 0.006f, 1);
        Ball(M.rose, V(0.2f, 0.615f, 0f), V(0.2f, 0.2f, 0.2f), 12);
        Pil(M.mustard, V(-0.25f, 1.025f, -0.02f), V(0.4f, 0.22f, 0.34f), 0, 0, 0, 2);
        Bx(M.book[1], V(-0.25f, 0.535f, 0f), V(0.3f, 0.04f, 0.22f), 0f, 0, 0, 8f);
        Bx(M.book[4], V(0.2f, 1.025f, 0f), V(0.04f, 0.22f, 0.22f), 0f, 0);
        Bx(M.book[0], V(0.25f, 1.015f, 0f), V(0.04f, 0.2f, 0.2f), 0f, 0);
        Bx(M.book[6], V(0.3f, 1.005f, 0f), V(0.04f, 0.18f, 0.2f), 0f, 0);
    }

    static void ShelfGuitar()
    {
        // stand: two feet, a rear post with a neck yoke, two arms that cradle the body
        foreach (float sx in new[] { -1f, 1f })
        {
            Bx(M.iron, V(sx * 0.27f, 0.02f, 0.04f), V(0.045f, 0.035f, 0.4f), 0.012f, 1);
            Bx(M.iron, V(sx * 0.2f, 0.18f, -0.09f), V(0.025f, 0.34f, 0.025f), 0.008f, 1, 0, 0, sx * 8f);
            Bx(M.walnut, V(sx * 0.2f, 0.355f, -0.09f), V(0.04f, 0.03f, 0.06f), 0.01f, 1);
        }
        Bx(M.iron, V(0, 0.02f, 0.18f), V(0.6f, 0.035f, 0.04f), 0.012f, 1);
        Rod(M.iron, V(0, 0.03f, 0.18f), V(0, 0.92f, 0.13f), 0.014f, 0.012f, 8);
        Bx(M.walnut, V(0, 0.91f, 0.11f), V(0.2f, 0.035f, 0.05f), 0.014f, 2);
        // the guitar, leaning back 4 degrees (g = its own frame, origin on the floor line of the stand)
        var g = Matrix4x4.TRS(V(0, 0.1f, 0f), Quaternion.Euler(4f, 0f, 0f), Vector3.one);
        Material body = M.oak, face = M.pale;
        Matrix4x4 Disk(float y, float z) { return g * Matrix4x4.TRS(V(0, y, z), Quaternion.Euler(90f, 0, 0), Vector3.one); }
        P.B.Lathe(Disk(0.2f, 0f), new[] { V2(0, -0.045f), V2(0.18f, -0.045f), V2(0.2f, -0.03f), V2(0.2f, 0.03f), V2(0.18f, 0.045f), V2(0, 0.045f) }, 24, P.S(body));
        P.B.Lathe(Disk(0.2f, 0f), new[] { V2(0, -0.0465f), V2(0.17f, -0.0465f), V2(0.18f, -0.0445f), V2(0.18f, -0.04f), V2(0, -0.04f) }, 24, P.S(face));
        P.B.Lathe(Disk(0.48f, 0f), new[] { V2(0, -0.045f), V2(0.14f, -0.045f), V2(0.155f, -0.03f), V2(0.155f, 0.03f), V2(0.14f, 0.045f), V2(0, 0.045f) }, 22, P.S(body));
        P.B.Lathe(Disk(0.48f, 0f), new[] { V2(0, -0.0465f), V2(0.13f, -0.0465f), V2(0.14f, -0.0445f), V2(0.14f, -0.04f), V2(0, -0.04f) }, 22, P.S(face));
        P.B.Box(g * Matrix4x4.Translate(V(0, 0.34f, 0)), V(0.2f, 0.2f, 0.09f), 0.04f, P.S(body), 2);
        P.B.Lathe(Disk(0.42f, -0.0475f), new[] { V2(0, -0.004f), V2(0.065f, -0.004f), V2(0.065f, 0.004f), V2(0, 0.004f) }, 20, P.S(M.iron));
        P.B.Box(g * Matrix4x4.Translate(V(0, 0.14f, -0.0475f)), V(0.14f, 0.02f, 0.012f), 0.005f, P.S(M.walnut), 1);
        P.B.Box(g * Matrix4x4.Translate(V(0, 0.84f, 0f)), V(0.05f, 0.62f, 0.03f), 0.012f, P.S(M.walnut), 1);
        P.B.Box(g * Matrix4x4.Translate(V(0, 0.84f, -0.017f)), V(0.036f, 0.62f, 0.006f), 0.002f, P.S(M.iron), 0);
        P.B.Box(g * Matrix4x4.Translate(V(0, 1.2f, 0.006f)), V(0.085f, 0.15f, 0.025f), 0.014f, P.S(M.walnut), 2);
        foreach (float sx in new[] { -1f, 1f }) for (int i = 0; i < 3; i++) P.B.Box(g * Matrix4x4.Translate(V(sx * 0.052f, 1.16f + i * 0.045f, 0.006f)), V(0.03f, 0.014f, 0.014f), 0.004f, P.S(M.chrome), 1);
    }
    static Vector3 V3(float x, float y, float z) { return new Vector3(x, y, z); }

    static void ShelfCrates()
    {
        float[] yaw = { 6f, -7f, 5f };
        Material[] tone = { M.oak, M.pale, M.oak };
        for (int c = 0; c < 3; c++)
        {
            float y0 = c * 0.3f, hh = 0.3f;
            var m = Matrix4x4.TRS(V(0, y0, 0), Quaternion.Euler(0, yaw[c], 0), Vector3.one);
            Material w = tone[c];
            foreach (float sx in new[] { -1f, 1f }) foreach (float sz in new[] { -1f, 1f })
                P.B.Box(m * Matrix4x4.Translate(V(sx * 0.2f, hh / 2f, sz * 0.2f)), V(0.045f, hh, 0.045f), 0.004f, P.S(M.walnut), 1);
            for (int s = 0; s < 3; s++)
            {
                float y = 0.05f + s * 0.1f;
                foreach (float sz in new[] { -1f, 1f }) P.B.Box(m * Matrix4x4.Translate(V(0, y, sz * 0.2f)), V(0.4f, 0.085f, 0.02f), 0.004f, P.S(w), 1);
                foreach (float sx in new[] { -1f, 1f }) P.B.Box(m * Matrix4x4.Translate(V(sx * 0.2f, y, 0)), V(0.02f, 0.085f, 0.4f), 0.004f, P.S(w), 1);
            }
            P.B.Box(m * Matrix4x4.Translate(V(0, 0.015f, 0)), V(0.38f, 0.02f, 0.38f), 0.003f, P.S(M.walnut), 0);
        }
        // oranges in the top crate
        foreach (var o in new[] { V(-0.08f, 0.88f, -0.06f), V(0.09f, 0.88f, -0.04f), V(0.0f, 0.88f, 0.1f) }) Ball(M.mustard, o, V(0.14f, 0.14f, 0.14f), 10);
    }

    static void ShelfJars()
    {
        if (WorldTour.World.Furn40.HomePieces) { ShelfJars40(); return; }   // FURN40
        foreach (float sx in new[] { -1f, 1f }) foreach (float sz in new[] { -1f, 1f })
            Bx(M.oak, V(sx * 0.73f, 0.8f, sz * 0.2f), V(0.04f, 1.6f, 0.04f), 0.012f, 1);
        float[] ys = { 0.04f, 0.56f, 1.08f, 1.58f };
        foreach (float y in ys) Bx(M.oak, V(0, y, 0f), V(1.5f, 0.035f, 0.46f), 0.012f, 1);
        Bx(M.pale, V(0, 0.82f, 0.225f), V(1.42f, 1.5f, 0.012f), 0f, 0);
        int k = 0;
        for (int row = 0; row < 3; row++)
        {
            float y = ys[row] + 0.0175f;
            for (int i = 0; i < 3; i++)
            {
                bool big = (i + row) % 2 == 0;
                float x = -0.5f + i * 0.5f + (row == 1 ? 0.06f : 0f);
                Jar(V(x, y, 0.0f), big, k++);
            }
        }
    }

    static void Jar(Vector3 at, bool big, int k)
    {
        float h = big ? 0.3f : 0.2f, r = big ? 0.085f : 0.07f;
        float fill = h * (0.45f + 0.12f * (k % 3));
        Lt(M.jam[k % 4], at, new[] { V2(0, 0.006f), V2(r - 0.012f, 0.006f), V2(r - 0.004f, 0.014f), V2(r - 0.004f, fill - 0.01f), V2(r - 0.012f, fill), V2(0, fill) }, 12);
        Lt(M.glass, at, new[] { V2(0, 0), V2(r - 0.01f, 0), V2(r, 0.01f), V2(r, h - 0.06f), V2(r * 0.8f, h - 0.035f), V2(r * 0.66f, h - 0.02f), V2(r * 0.66f, h), V2(0, h) }, 12);
        Cy(M.brass, at + V(0, h - 0.005f, 0), r * 0.72f, 0.03f, 12, 0.006f);
    }

    // ================================================================ prefabs

    static Mesh s_Blob, s_Quad;
    /// <summary>The home camera looks down about 26 degrees (offset 0,6.2,-9.8, tilt 9): a quad tilted by this much faces it.</summary>
    const float HomeCameraPitch = 26f;

    static Mesh MakeFacingQuad()
    {
        var m = new Mesh { name = "f12a_halo_quad" };
        m.vertices = new[] { V(-0.5f, -0.5f, 0), V(-0.5f, 0.5f, 0), V(0.5f, 0.5f, 0), V(0.5f, -0.5f, 0) };
        m.normals = new[] { V(0, 0, -1f), V(0, 0, -1f), V(0, 0, -1f), V(0, 0, -1f) };
        m.uv = new[] { V2(0, 0), V2(0, 1), V2(1, 1), V2(1, 0) };
        m.triangles = new[] { 0, 1, 2, 0, 2, 3 };
        m.RecalculateBounds();
        return Slice12Kit.SaveMeshTo(m, MeshDir, "f12a_halo_quad");
    }

    static MeshRenderer GlowRenderer(GameObject g, Mesh mesh, Material mat)
    {
        g.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat;
        r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off;
        return r;
    }

    /// <summary>A 64 x 64 soft round falloff made in code (white, the alpha is the glow): the halo and the floor pool of the lamps.</summary>
    static Texture2D GlowTexture()
    {
        Folder(ADir + "/Textures");
        string path = ADir + "/Textures/f12a_glow.png";
        if (!File.Exists(path))
        {
            var t = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++)
            {
                float dx = (x + 0.5f) / 32f - 1f, dy = (y + 0.5f) / 32f - 1f, r = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(1f - r); a = a * a * (3f - 2f * a); a *= a;
                t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
            File.WriteAllBytes(path, t.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(path);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.alphaIsTransparency = true; imp.mipmapEnabled = false; imp.wrapMode = TextureWrapMode.Clamp; imp.textureCompression = TextureImporterCompression.Compressed;
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static Material MakeGlowMaterials(bool halo)
    {
        string path = MatDir + "/" + (halo ? "f12a_halo" : "f12a_pool") + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Unlit")); AssetDatabase.CreateAsset(m, path); }
        else m.shader = Shader.Find("Universal Render Pipeline/Unlit");
        m.shaderKeywords = new string[0];
        m.SetTexture("_BaseMap", GlowTexture());
        m.SetColor("_BaseColor", halo ? new Color(1f, 0.8f, 0.46f, 0.5f) : new Color(1f, 0.74f, 0.4f, 0.3f));
        m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 2f);
        m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.One);
        m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One); m.SetFloat("_DstBlendAlpha", (float)BlendMode.One);
        m.SetFloat("_ZWrite", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = (int)RenderQueue.Transparent;
        m.SetOverrideTag("RenderType", "Transparent");
        m.SetShaderPassEnabled("ShadowCaster", false);
        EditorUtility.SetDirty(m);
        return m;
    }

    static GameObject Finish(HomePiece p)
    {
        string key = KeyOf(p);
        Mesh mesh = P.B.SaveTo(MeshDir, "f12a_" + key, false);
        var root = new GameObject("furn12_" + key);
        var mg = new GameObject("Mesh"); mg.transform.SetParent(root.transform, false);
        mg.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mr = mg.AddComponent<MeshRenderer>();
        mr.sharedMaterials = P.Mats.ToArray();
        mr.shadowCastingMode = ShadowCastingMode.On;
        mr.receiveShadows = true;
        mr.lightProbeUsage = LightProbeUsage.BlendProbes;
        if (p.Layer == HomeLayer.Floor)
        {
            if (s_Blob == null) { var q = new RMB(); q.Quad(Vector3.zero, 1f); s_Blob = q.SaveTo(MeshDir, "f12a_blob_quad", false); }
            var mat = AssetDatabase.LoadAssetAtPath<Material>(Slice12Kit.MatDir + "/s12_contact_shadow.mat");
            if (mat != null)
            {
                var g = new GameObject("ContactShadow12"); g.transform.SetParent(root.transform, false);
                g.transform.localPosition = V(0, 0.006f, 0);
                g.transform.localScale = V(p.W * 0.5f, 1f, p.D * 0.5f);
                g.AddComponent<MeshFilter>().sharedMesh = s_Blob;
                var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat;
                r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            }
        }
        if (lampOn)
        {
            if (s_Quad == null) s_Quad = MakeFacingQuad();
            Material halo = MakeGlowMaterials(true), pool = MakeGlowMaterials(false);
            var hg = new GameObject("Glow12"); hg.transform.SetParent(root.transform, false);
            hg.transform.localPosition = lampAt;
            hg.transform.localRotation = Quaternion.Euler(HomeCameraPitch, 0f, 0f);   // faces the home camera
            hg.transform.localScale = V(lampHalo, lampHalo, 1f);
            var hr = GlowRenderer(hg, s_Quad, halo);
            var pg = new GameObject("Pool12"); pg.transform.SetParent(root.transform, false);
            pg.transform.localPosition = V(0, 0.06f, 0);
            pg.transform.localScale = V(lampPool, 1f, lampPool);
            if (s_Blob == null) { var bq = new RMB(); bq.Quad(Vector3.zero, 1f); s_Blob = bq.SaveTo(MeshDir, "f12a_blob_quad", false); }
            var pr = GlowRenderer(pg, s_Blob, pool);
            var comp = root.AddComponent<Furn12LampGlow>();
            comp.body = mr; comp.glow = new Renderer[] { hr, pr };
            lampOn = false;
        }
        return root;
    }

    public static readonly Dictionary<string, int> Verts = new Dictionary<string, int>();

    static void BuildAll()
    {
        Folder(ResDir); Folder(MatDir); Folder(MeshDir);
        MakeMaterials();
        AssetDatabase.SaveAssets();
        var report = new List<string>();
        foreach (HomePiece p in Mine())
        {
            P = new Pc { Key = KeyOf(p) };
            lampOn = false;
            try
            {
                BuildPiece(p);
                var root = Finish(p);
                string path = ResDir + "/furn12_" + KeyOf(p) + ".prefab";
                PrefabUtility.SaveAsPrefabAsset(root, path);
                UnityEngine.Object.DestroyImmediate(root);
                var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(MeshDir + "/f12a_" + KeyOf(p) + ".asset");
                report.Add(KeyOf(p) + "=" + mesh.vertexCount);
            }
            catch (Exception e) { Debug.LogError("furn12 " + p.Id + ": " + e); report.Add(KeyOf(p) + "=FAILED"); }
        }
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("WT_FURN12A built " + string.Join(" ", report));
    }

    // ================================================================ stills: each new piece beside its old one, at the home camera

    static void Stills()
    {
        string outDir = Arg("-previewOut") ?? "Temp/furn12a";
        Directory.CreateDirectory(outDir);
        var pieces = Mine();
        // pack the pieces into sheets: old left, new right, in a row
        var sheets = new List<List<HomePiece>>(); var cur = new List<HomePiece>(); float used = 0f;
        foreach (HomePiece p in pieces)
        {
            float pw = Mathf.Max(p.W, p.D) * 0.5f;   // rotated pieces never need more than the long side
            float need = 2f * (p.W * 0.5f) + 0.5f + 0.7f;
            if (cur.Count > 0 && used + need > 21f) { sheets.Add(cur); cur = new List<HomePiece>(); used = 0f; }
            cur.Add(p); used += need;
        }
        if (cur.Count > 0) sheets.Add(cur);
        for (int s = 0; s < sheets.Count; s++)
            Shoot(sheets[s], Path.Combine(outDir, "124_furnA_sheet_" + (s + 1) + ".png"), false, 1f);
        var lamps = pieces.Where(p => p.Category == HomeCatalogue.Lamps).ToList();
        Shoot(lamps, Path.Combine(outDir, "124_furnA_lamps_night.png"), true, 0.55f);
        // close-ups
        var closeKeys = new[] { "sofa", "bed_big", "shelf_books", "lamp_table", "rug_star", "shelf_jars" };
        var closeScale = new[] { 0.34f, 0.55f, 0.5f, 0.17f, 0.5f, 0.33f };
        for (int ci = 0; ci < closeKeys.Length; ci++)
        {
            var cp = pieces.First(q => KeyOf(q) == closeKeys[ci]);
            Shoot(new List<HomePiece> { cp }, Path.Combine(outDir, "124_furnA_close_" + closeKeys[ci] + ".png"), closeKeys[ci] == "lamp_table", closeScale[ci], true);
        }
        File.WriteAllText(Path.Combine(outDir, "124_furnA_sheets.txt"), string.Join("\n", sheets.Select((l, i) => "sheet_" + (i + 1) + ": " + string.Join(", ", l.Select(KeyOf)) + " (old left, new right)")));
    }

    static void Shoot(List<HomePiece> list, string file, bool night, float distScale, bool newOnly = false)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var floorMat = Pbr("f12a_prev_floor", "wood", night ? "#9a7a5c" : "#e0b890", 0.05f, 0.8f, 0.8f);
        var floor = GameObject.CreatePrimitive(PrimitiveType.Quad);
        floor.transform.rotation = Quaternion.Euler(90f, 0, 0); floor.transform.localScale = V(40f, 40f, 1f);
        floor.GetComponent<MeshRenderer>().sharedMaterial = floorMat;
        UnityEngine.Object.DestroyImmediate(floor.GetComponent<Collider>());
        var wall = GameObject.CreatePrimitive(PrimitiveType.Quad);
        wall.transform.position = V(0, 2f, 6.5f); wall.transform.localScale = V(40f, 8f, 1f);
        wall.GetComponent<MeshRenderer>().sharedMaterial = Plain("f12a_prev_wall", night ? "#b98f96" : "#f1d7d9", 0.1f);
        UnityEngine.Object.DestroyImmediate(wall.GetComponent<Collider>());
        var sun = new GameObject("Sun").AddComponent<Light>();
        sun.type = LightType.Directional; sun.color = new Color(1f, 0.93f, 0.82f); sun.intensity = night ? 0.15f : 1.25f; sun.shadows = LightShadows.Soft; sun.shadowStrength = 0.8f;
        sun.transform.rotation = Quaternion.Euler(52f, -26f, 0);
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = night ? new Color(0.18f, 0.17f, 0.3f) : new Color(0.95f, 0.92f, 0.98f);
        RenderSettings.ambientEquatorColor = night ? new Color(0.17f, 0.15f, 0.22f) : new Color(1f, 0.93f, 0.9f);
        RenderSettings.ambientGroundColor = night ? new Color(0.1f, 0.09f, 0.12f) : new Color(0.72f, 0.64f, 0.68f);
        RenderSettings.ambientIntensity = 1f;

        // layout
        var items = new List<(GameObject go, float w)>();
        float total = 0f;
        var cols = new List<(HomePiece p, float w)>();
        foreach (HomePiece p in list) { float w = p.W * 0.5f; cols.Add((p, w)); total += (newOnly ? w : 2f * w + 0.5f) + 0.7f; }
        float x = -total / 2f + 0.35f;
        foreach (var c in cols)
        {
            HomePiece p = c.p;
            if (!newOnly)
            {
                var old = AssetDatabase.LoadAssetAtPath<GameObject>(OldDir + "/furn_" + KeyOf(p) + ".prefab");
                if (old != null) { var o = (GameObject)PrefabUtility.InstantiatePrefab(old); o.transform.position = V(x + c.w / 2f, 0, 0); }
                x += c.w + 0.5f;
            }
            var nw = AssetDatabase.LoadAssetAtPath<GameObject>(ResDir + "/furn12_" + KeyOf(p) + ".prefab");
            if (nw != null) { var n = (GameObject)PrefabUtility.InstantiatePrefab(nw); n.transform.position = V(x + c.w / 2f, 0, 0); }
            x += c.w + 0.7f;
        }
        // the camera: the home's FollowCamera pose (offset 0,6.2,-9.8, tilt 9, fov 44), pulled in by distScale
        var cg = new GameObject("Cam");
        var cam = cg.AddComponent<Camera>();
        cam.fieldOfView = 44f; cam.nearClipPlane = 0.3f; cam.farClipPlane = 80f; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.93f, 0.85f, 0.88f);
        float fit = Mathf.Max(1f, total / 15.5f);
        Vector3 target = V(0, newOnly ? 0.45f : 0.3f, 0);
        cg.transform.position = target + V(0, 6.2f, -9.8f) * (distScale * (newOnly ? 1f : fit));
        cg.transform.rotation = Quaternion.LookRotation(target - cg.transform.position, Vector3.up);
        var data = cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
        data.renderPostProcessing = true; data.renderShadows = true; data.antialiasing = AntialiasingMode.None;
        var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(PostPath);
        if (profile != null) { var vol = new GameObject("Post").AddComponent<Volume>(); vol.isGlobal = true; vol.sharedProfile = profile; }
        int w2 = 1280, h2 = 720;
        var rt = new RenderTexture(w2, h2, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
        cam.targetTexture = rt; cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(w2, h2, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w2, h2), 0, 0); tex.Apply();
        File.WriteAllBytes(file, tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
        RenderTexture.active = null; cam.targetTexture = null; rt.Release();
    }
}
