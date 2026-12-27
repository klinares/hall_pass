// DRESS1: the kit the two room dressings share (Rest20Dress = the cafe, Dog16Dress = the dog club). Editor only, adds scene content only: nothing in a room's code, data or tests changes.
// It is the Phase 12 interior method (Interior12Builder) reduced to what the two rooms need, kept in a file of its own because Interior12Builder's helpers are private:
//   - rooms are built of rounded-box meshes (Slice12Kit.RMB) merged per (group, material), lightmapped (UV2) for the shell and big furniture, lit by probes for small props;
//   - materials are URP Lit with the project's CC0 albedo + normal + mask sets (Art12/Textures) or plain paint; everything new lives under Assets/World/Art12/Dress1;
//   - light: a warm mixed sun (indirect baked, direct real time), baked point lamps, a probe grid, one baked reflection probe, a global post volume (the Interior12 grade);
//   - the existing grey boxes of the room are SWITCHED OFF (SetActive false, kept in the scene) and the dressing sits under ONE root, so "remove" is one step;
//   - every entry runs with the 3D pipeline active, then puts QualitySettings / GraphicsSettings back byte for byte, logs one marker line and ends in EditorApplication.Exit (finally).
// Flags (all optional): -dressBake off (no lightmap bake: lamps become small real-time points, a fallback to look at the shapes only), -cpuBake, -lmRes <texels per m, default 8>, -lmSamples <n, default 192>,
// -noPeople (no CHAR12 person), -bundleOut <dir> (for the Bundle entries).
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using RMB = Slice12Kit.RMB;

public static class Dress1
{
    public const string Root = "Assets/World/Art12/Dress1";
    public const string MatDir = Root + "/Materials", MeshDir = Root + "/Meshes", SetDir = Root + "/Settings";
    public const string PipelinePath = "Assets/World/Settings/UniversalRP_3D.asset";
    public const string CharDir = "Assets/World/Art12/Characters/Prefabs";
    const string TexA = "Assets/World/Art12/Textures", TexB = "Assets/World/Art12/Interiors/Textures";

    public static readonly List<string> Log = new List<string>();
    public static bool Baking = true;

    public static string Arg(string name)
    {
        var a = Environment.GetCommandLineArgs();
        for (int i = 0; i < a.Length - 1; i++) if (a[i] == name) return a[i + 1];
        return null;
    }
    public static bool Flag(string name) { return Environment.GetCommandLineArgs().Contains(name); }
    public static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }
    public static Vector2 V2(float x, float y) { return new Vector2(x, y); }
    public static Quaternion Yaw(float y) { return Quaternion.Euler(0f, y, 0f); }
    public static Color Hex(string h) { return Slice12Kit.Hex(h); }

    // ================================================================ the entry wrapper

    /// <summary>Runs <paramref name="step"/> (returns the stats text for the marker line) with the 3D pipeline active; always logs "<marker> ok=0|1 ..." and always ends in EditorApplication.Exit (0 = good).</summary>
    public static void Run(string marker, Func<string> step)
    {
        int code = 0; string stats = "";
        string quality = "ProjectSettings/QualitySettings.asset", graphics = "ProjectSettings/GraphicsSettings.asset";
        byte[] qb = null, gb = null;
        RenderPipelineAsset oldQ = null, oldG = null; int oldAA = 0;
        try
        {
            qb = File.ReadAllBytes(quality); gb = File.ReadAllBytes(graphics);
            oldQ = QualitySettings.renderPipeline; oldG = GraphicsSettings.defaultRenderPipeline; oldAA = QualitySettings.antiAliasing;
            var pipe = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(PipelinePath);
            if (pipe == null) throw new Exception("missing " + PipelinePath);
            QualitySettings.renderPipeline = pipe; GraphicsSettings.defaultRenderPipeline = pipe;
            Log.Clear();
            Baking = Arg("-dressBake") != "off";
            // DRESS2: a bake on the Null device (-nographics) renders the reflection probe (and the bake's albedo/emission pass) from undefined memory: the round-2 pink/blown look. Refuse it.
            Log.Add("gfx=" + SystemInfo.graphicsDeviceType);
            if (Baking && SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null && marker.IndexOf("REMOVE", StringComparison.Ordinal) < 0)
                throw new Exception("the bake needs a graphics device: run without -nographics");
            stats = step() ?? "";
            AssetDatabase.SaveAssets();
        }
        catch (Exception e)
        {
            Debug.LogError(marker + " failed: " + e);
            code = 1; stats = "error=" + e.GetType().Name;
        }
        finally
        {
            try
            {
                if (oldQ != null || oldG != null) { QualitySettings.renderPipeline = oldQ; QualitySettings.antiAliasing = oldAA; GraphicsSettings.defaultRenderPipeline = oldG; }
                if (qb != null) File.WriteAllBytes(quality, qb);
                if (gb != null) File.WriteAllBytes(graphics, gb);
            }
            catch (Exception e) { Debug.LogError(marker + " restore failed: " + e); code = 1; }
            Debug.Log(marker + " ok=" + (code == 0 ? 1 : 0) + " " + stats + " " + string.Join(" ", Log));
            if (Application.isBatchMode) EditorApplication.Exit(code);
        }
    }

    /// <summary>Calls a public static method of an Editor-asmdef builder by reflection (Assembly-CSharp-Editor cannot reference the room Editor assemblies): used for the room bundle step. Ends in Exit like Run.</summary>
    public static void RunBundle(string marker, string typeName, string method)
    {
        int code = 0; string stats = "";
        try
        {
            Type t = null;
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies()) { t = asm.GetType(typeName, false); if (t != null) break; }
            if (t == null) throw new Exception("no type " + typeName);
            var m = t.GetMethod(method, BindingFlags.Public | BindingFlags.Static);
            if (m == null) throw new Exception("no method " + method);
            m.Invoke(null, null);
            stats += "via=" + typeName + "." + method;
        }
        catch (Exception e) { Debug.LogError(marker + " failed: " + e); code = 1; stats = "error=" + e.GetType().Name; }
        finally
        {
            Debug.Log(marker + " ok=" + (code == 0 ? 1 : 0) + " " + stats);
            if (Application.isBatchMode) EditorApplication.Exit(code);
        }
    }

    public static void Folder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        Folder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }

    public static void Dirs() { foreach (var d in new[] { MatDir, MeshDir, SetDir }) Folder(d); }

    // ================================================================ materials

    public static Texture2D Tex(string name)
    {
        foreach (string dir in new[] { TexA, TexB })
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
        if (e.HasValue) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", e.Value); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive; }
        else { m.DisableKeyword("_EMISSION"); m.SetColor("_EmissionColor", Color.black); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack; }
    }

    /// <summary>Textured PBR (albedo, normal, mask R metallic G AO A smoothness); <paramref name="tile"/> = metres per texture (the meshes carry metre UVs).</summary>
    public static Material Pbr(string name, string tex, Color tint, float tile, float normalScale = 1f, float smooth = 1f)
    {
        var m = NewMat(name);
        m.SetFloat("_WorkflowMode", 1f);
        m.SetTexture("_BaseMap", Tex(tex + "_albedo")); m.SetColor("_BaseColor", tint); m.SetTextureScale("_BaseMap", new Vector2(1f / tile, 1f / tile));
        m.SetTexture("_BumpMap", Tex(tex + "_normal")); m.SetFloat("_BumpScale", normalScale); m.EnableKeyword("_NORMALMAP");
        var mask = Tex(tex + "_mask");
        m.SetTexture("_MetallicGlossMap", mask); m.SetFloat("_SmoothnessTextureChannel", 0f); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", 0f); m.EnableKeyword("_METALLICSPECGLOSSMAP");
        m.SetTexture("_OcclusionMap", mask); m.SetFloat("_OcclusionStrength", 1f); m.EnableKeyword("_OCCLUSIONMAP");
        Emission(m, null);
        m.SetFloat("_Surface", 0f); m.SetFloat("_ZWrite", 1f); m.renderQueue = -1; m.SetOverrideTag("RenderType", "Opaque");
        m.enableInstancing = true;
        EditorUtility.SetDirty(m);
        return m;
    }

    /// <summary>Plain paint, lacquer, metal, glass (alpha &lt; 1) or a glowing bulb (emission).</summary>
    public static Material Paint(string name, string hex, float smooth, float metal = 0f, Color? emission = null, float alpha = 1f)
    {
        var m = NewMat(name);
        m.SetFloat("_WorkflowMode", 1f);
        Color c = Hex(hex); c.a = alpha;
        m.SetColor("_BaseColor", c); m.SetTexture("_BaseMap", null);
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

    /// <summary>The materials both rooms share (all d1_ prefixed, made once per run).</summary>
    public sealed class Mats
    {
        public Material wood, woodDark, woodPale, paintWhite, ceiling, brass, gold, chrome, iron, steel, glass, water, terracotta, soil, leafA, leafB, bulb, daylight, black, shadow, stone, paper, ceramic, slate, backdrop, ground, copper;
        public Material[] fabric, lacquer;   // fabric: pink rose mint yellow lilac blue coral cream navy green teal brown; lacquer: red orange blue cream black mint violet yellow
        public Material F(int i) { return fabric[((i % fabric.Length) + fabric.Length) % fabric.Length]; }
        public Material L(int i) { return lacquer[((i % lacquer.Length) + lacquer.Length) % lacquer.Length]; }
    }
    public static Mats M;

    public static void Prepare()
    {
        Dirs();
        var m = new Mats();
        m.wood = Pbr("d1_wood", "wood", Hex("#c99a6b"), 2f, 0.8f, 0.9f);
        m.woodDark = Pbr("d1_wood_dark", "wood", Hex("#7a5034"), 2f, 0.8f, 0.9f);
        m.woodPale = Pbr("d1_wood_pale", "wood", Hex("#efdcc2"), 2f, 0.7f, 0.9f);
        m.paintWhite = Paint("d1_paint_white", "#f5efe4", 0.35f);
        m.ceiling = Pbr("d1_ceiling", "plaster", Hex("#f4ede2"), 3f, 0.5f, 0.6f);
        m.brass = Paint("d1_brass", "#c9a259", 0.72f, 0.9f);
        m.gold = Paint("d1_gold", "#d9b45a", 0.8f, 1f);
        m.copper = Paint("d1_copper", "#c7794a", 0.7f, 0.9f);
        m.chrome = Paint("d1_chrome", "#d9dde3", 0.88f, 1f);
        m.steel = Paint("d1_steel", "#b9c0c8", 0.6f, 0.85f);
        m.iron = Paint("d1_iron", "#2f2c2b", 0.45f, 0.6f);
        m.glass = Paint("d1_glass", "#d6ecf4", 0.95f, 0f, null, 0.22f);
        m.water = Paint("d1_water", "#4aa2c4", 0.95f, 0f, null, 0.5f);
        m.terracotta = Paint("d1_terracotta", "#c56d4c", 0.25f);
        m.soil = Paint("d1_soil", "#4a3626", 0.1f);
        m.leafA = Paint("d1_leaf_a", WorldTour.World.Rooms37.Leaf("#5c9a49", "#2f6b3f"), 0.35f);
        m.leafB = Paint("d1_leaf_b", WorldTour.World.Rooms37.Leaf("#8cbd5c", "#5d9350"), 0.35f);
        m.ceramic = Paint("d1_ceramic", "#f1e9dc", 0.7f);
        m.bulb = Paint("d1_bulb", "#fff1d2", 0.5f, 0f, new Color(2.4f, 1.9f, 1.25f));
        m.bulb.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;   // DRESS2: the lamp lights already carry the bulbs' light into the bake (no double count). CAM360H: RealtimeEmissive, not EmissiveIsBlack: with flag 4 URP's validation drops _EMISSION and the bulb stops glowing (EmissionKeywordTests); flag 1 adds nothing to the bake (no realtime GI)
        m.daylight = Paint("d1_daylight", "#fff3df", 0.1f, 0f, new Color(1.9f, 1.65f, 1.25f));
        m.black = Paint("d1_black", "#1f1e23", 0.4f);
        m.shadow = Paint("d1_shadow_only", "#808080", 0f);
        m.stone = Pbr("d1_stone_top", "plaster2", Hex("#ebe6dd"), 1.5f, 0.4f, 1.4f);
        m.paper = Paint("d1_paper", "#f7f1e6", 0.2f);
        m.slate = Paint("d1_slate", "#2d3a36", 0.25f);
        m.backdrop = Paint("d1_backdrop", "#2c2630", 0.05f);
        m.ground = Pbr("d1_ground", "cobble", Hex("#6f6258"), 3f, 0.8f, 0.5f);
        string[] fab = { "#e98aa8", "#f3b6c6", "#8fd3b6", "#f2c84b", "#b8a2e0", "#6c9fd8", "#ef7d62", "#efe4d0", "#2f3a63", "#6fa86a", "#3c8f93", "#8a6448" };
        string[] fabN = { "pink", "rose", "mint", "yellow", "lilac", "blue", "coral", "cream", "navy", "green", "teal", "brown" };
        m.fabric = new Material[fab.Length];
        for (int i = 0; i < fab.Length; i++) m.fabric[i] = Pbr("d1_fabric_" + fabN[i], "linen", Hex(fab[i]), 0.5f, 0.9f, 0.4f);
        string[] lac = { "#d6413f", "#e98a3a", "#3f6fc9", "#f1e6cf", "#222226", "#7fd1b8", "#b44bb0", "#f2c84b" };
        m.lacquer = new Material[lac.Length];
        for (int i = 0; i < lac.Length; i++) m.lacquer[i] = Paint("d1_lacquer_" + i, lac[i], 0.82f);
        M = m;
    }

    // ================================================================ the kit: meshes merged per group and material

    public sealed class Kit
    {
        public string Id;
        public Transform Dress, Room, Props, Lights, Backdrop, Prefabs;
        public readonly List<Vector3> Bulbs = new List<Vector3>();
        public int Vertices, Lamps;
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

        public void Flush()
        {
            foreach (var kv in _b)
            {
                var b = kv.Value;
                if (b.M.VertexCount == 0) continue;
                Vertices += b.M.VertexCount;
                string name = "d1_" + Id + "_" + kv.Key;
                var mesh = b.M.SaveTo(MeshDir, name, b.Lm);
                var g = Slice12Kit.Object3D(name, b.Parent, mesh, new[] { b.Mat }, b.Lm, b.Mode != ShadowCastingMode.Off);
                var r = g.GetComponent<MeshRenderer>();
                r.shadowCastingMode = b.Mode;
                if (b.Parent == Backdrop) { GameObjectUtility.SetStaticEditorFlags(g, 0); r.receiveShadows = false; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off; }
                else if (b.Mat.renderQueue >= (int)RenderQueue.Transparent) { r.shadowCastingMode = ShadowCastingMode.Off; GameObjectUtility.SetStaticEditorFlags(g, StaticEditorFlags.ReflectionProbeStatic); }
            }
            _b.Clear();
        }
    }

    public static Transform Child(string name, Transform parent) { var g = new GameObject(name).transform; g.SetParent(parent, false); return g; }

    /// <summary>Makes the one dressing root (top level, "<id>Dress") with its groups.</summary>
    public static Kit NewKit(string id, string rootName)
    {
        var k = new Kit { Id = id };
        k.Dress = new GameObject(rootName).transform;
        k.Room = Child("Room", k.Dress); k.Props = Child("Props", k.Dress); k.Lights = Child("Lights12", k.Dress); k.Backdrop = Child("Backdrop", k.Dress); k.Prefabs = Child("Prefabs", k.Dress);
        return k;
    }

    // ---- shape helpers (world metres; the "front" of an item is its local -z)

    public static void Box(RMB r, Vector3 c, Vector3 s, float rad = 0.015f, Quaternion? rot = null, int seg = 1) { r.Box(c, s, rad, 0, rad <= 0.0005f ? 0 : seg, rot); }

    public static void LBox(RMB r, Matrix4x4 o, Vector3 c, Vector3 s, float rad = 0.015f, Quaternion? rot = null, int seg = 1)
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

    public static void Ball(RMB r, Vector3 c, Vector3 size, Quaternion? rot = null, int seg = 12)
    {
        r.Lathe(Matrix4x4.TRS(c, rot ?? Quaternion.identity, size), seg <= 8 ? SphereProfile(4) : s_Sphere, seg);
    }

    public static void Cyl(RMB r, Vector3 at, float radius, float h, int seg = 16, Quaternion? rot = null)
    {
        var prof = new[] { V2(0, 0), V2(radius, 0), V2(radius, 0), V2(radius, h), V2(radius, h), V2(0, h) };
        r.Lathe(Matrix4x4.TRS(at, rot ?? Quaternion.identity, Vector3.one), prof, seg);
    }

    public static void Lathe(RMB r, Vector3 at, Vector2[] prof, int seg = 16, Quaternion? rot = null, Vector3? scale = null)
    {
        r.Lathe(Matrix4x4.TRS(at, rot ?? Quaternion.identity, scale ?? Vector3.one), prof, seg);
    }

    public static void Ring(RMB r, Vector3 c, Quaternion rot, float R, float t, int seg = 18, int tube = 6)
    {
        var prof = new Vector2[tube + 1];
        for (int i = 0; i <= tube; i++) { float a = -Mathf.PI + 2f * Mathf.PI * i / tube; prof[i] = new Vector2(R + Mathf.Cos(a) * t, Mathf.Sin(a) * t); }
        r.Lathe(Matrix4x4.TRS(c, rot, Vector3.one), prof, seg);
    }

    /// <summary>A hanging cloth along a line from a to b at the top, falling <paramref name="drop"/> metres, with soft folds.</summary>
    public static void Curtain(RMB r, Vector3 a, Vector3 b, float drop, float depth, float folds)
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

    /// <summary>A potted plant: a pot, soil and a crown of overlapping leaf balls in two greens.</summary>
    public static void Plant(Kit k, Vector3 at, float size, int seed = 0, bool tall = false)
    {
        if (WorldTour.World.Rooms37.Plants) WorldTour.World.Plant37.Front(at, ref size, ref tall);   // ROOMS37
        var rnd = new System.Random(seed + 7);
        float pr = 0.18f * size, ph = 0.32f * size;
        Lathe(k.R(M.terracotta), at, new[] { V2(0, 0), V2(pr * 0.78f, 0), V2(pr * 0.78f, 0), V2(pr, ph * 0.9f), V2(pr * 1.08f, ph * 0.92f), V2(pr * 1.08f, ph), V2(pr * 0.95f, ph), V2(0, ph * 0.94f) }, 16);
        if (WorldTour.World.Rooms37.Plants) { Rooms37Build.Leaves(k.R(M.leafA), k.R(M.leafB), k.R(M.woodDark), at + V(0, ph * 0.94f, 0), size, seed, tall); return; }   // ROOMS37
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

    /// <summary>A framed picture (no words): frame, pale mat and a few coloured shapes (front faces local -z).</summary>
    public static void Frame(Kit k, Vector3 c, Quaternion face, float w, float h, int seed, Material frame = null)
    {
        var o = Matrix4x4.TRS(c, face, Vector3.one);
        LBox(k.R(frame ?? M.woodDark), o, V(0, 0, 0), V(w, h, 0.05f), 0.012f);
        LBox(k.R(M.paper), o, V(0, 0, -0.028f), V(w - 0.1f, h - 0.1f, 0.01f), 0f);
        LBox(k.R(M.F(seed)), o, V(0, -h * 0.08f, -0.036f), V(w * 0.62f, h * 0.5f, 0.01f), 0f);
        LBox(k.R(M.F(seed + 3)), o, V(w * 0.12f, h * 0.14f, -0.042f), V(w * 0.3f, h * 0.3f, 0.01f), 0f);
        LBox(k.R(M.F(seed + 6)), o, V(-w * 0.16f, -h * 0.22f, -0.046f), V(w * 0.26f, h * 0.16f, 0.01f), 0f);
    }

    /// <summary>A lamp light: baked (lights the bake, costs nothing at run time) or, with -dressBake off, a small real-time point without shadows.</summary>
    public static void BakedPoint(Kit k, Vector3 p, Color c, float intensity, float range)
    {
        var g = new GameObject("Lamp"); g.transform.SetParent(k.Lights, false); g.transform.position = p;
        var l = g.AddComponent<Light>();
        l.type = LightType.Point; l.color = c; l.intensity = intensity; l.range = range;
        if (Baking) { l.lightmapBakeType = LightmapBakeType.Baked; l.shadows = LightShadows.Soft; l.shadowRadius = 0.15f; l.bounceIntensity = 1f; }
        else { l.lightmapBakeType = LightmapBakeType.Realtime; l.shadows = LightShadows.None; l.intensity = intensity * 0.6f; }
        k.Bulbs.Add(p); k.Lamps++;
    }

    /// <summary>A pendant lamp from the ceiling (height <paramref name="top"/>) down to <paramref name="y"/>: cord, shade, glowing bulb, a lamp light under it.</summary>
    public static void Pendant(Kit k, float top, float x, float z, float y, Material shade, float range = 6.5f, float intensity = 2.2f)
    {
        Box(k.R(M.iron), V(x, (top + y + 0.3f) * 0.5f, z), V(0.014f, top - y - 0.3f, 0.014f), 0f);
        Lathe(k.R(shade), V(x, y, z), new[] { V2(0.3f, 0f), V2(0.3f, 0f), V2(0.27f, 0.05f), V2(0.12f, 0.26f), V2(0.05f, 0.3f), V2(0.05f, 0.34f), V2(0f, 0.34f) }, 20);
        Ball(k.R(M.bulb, false, null, ShadowCastingMode.Off), V(x, y + 0.04f, z), V(0.13f, 0.15f, 0.13f), null, 10);
        BakedPoint(k, V(x, y - 0.12f, z), new Color(1f, 0.8f, 0.58f), intensity, range);
    }

    public static void Sconce(Kit k, Vector3 c, Quaternion face, Material shade = null)
    {
        var o = Matrix4x4.TRS(c, face, Vector3.one);
        LBox(k.R(M.brass), o, V(0, 0, 0.02f), V(0.12f, 0.2f, 0.03f), 0.01f);
        LBox(k.R(M.brass), o, V(0, 0.04f, -0.1f), V(0.03f, 0.03f, 0.2f), 0.01f);
        Lathe(k.R(shade ?? M.F(7)), o.MultiplyPoint3x4(V(0, 0.06f, -0.2f)), new[] { V2(0.1f, 0f), V2(0.1f, 0f), V2(0.07f, 0.16f), V2(0.07f, 0.16f), V2(0f, 0.16f) }, 14);
        Ball(k.R(M.bulb, false, null, ShadowCastingMode.Off), o.MultiplyPoint3x4(V(0, 0.08f, -0.2f)), V(0.07f, 0.08f, 0.07f), null, 8);
        BakedPoint(k, o.MultiplyPoint3x4(V(0, 0.05f, -0.3f)), new Color(1f, 0.82f, 0.6f), 0.9f, 3.5f);
    }

    /// <summary>A potted tree or bush made of leaf balls (no prefab).</summary>
    public static void Bush(Kit k, Vector3 at, float size, int seed)
    {
        var rnd = new System.Random(seed + 31);
        if (WorldTour.World.Rooms37.Plants)   // ROOMS37: two rings of fronds, one over the other
        {
            Rooms37Build.Leaves(k.R(M.leafA), k.R(M.leafB), k.R(M.woodDark), at + V(0, 0.12f * size, 0), 1.5f * size, seed * 2 + 1, false);
            Rooms37Build.Leaves(k.R(M.leafA), k.R(M.leafB), k.R(M.woodDark), at + V(0, 0.45f * size, 0), 1.2f * size, seed * 2 + 3, false);
            return;
        }
        var a = k.R(M.leafA); var b = k.R(M.leafB);
        int fa = a.VertexCount, fb = b.VertexCount;
        Vector3 c = at + V(0, 0.55f * size, 0);
        for (int i = 0; i < 12; i++)
        {
            float ang = (float)rnd.NextDouble() * Mathf.PI * 2f, rr = (float)rnd.NextDouble() * 0.5f * size, y = (float)(rnd.NextDouble() - 0.3) * 0.7f * size, s = (0.5f + (float)rnd.NextDouble() * 0.35f) * size;
            Ball(i % 3 == 0 ? b : a, c + V(Mathf.Cos(ang) * rr, y, Mathf.Sin(ang) * rr), V(s, s * 0.9f, s), null, 8);
        }
        a.BendNormals(fa, c, 0.5f); b.BendNormals(fb, c, 0.5f);
    }

    // ================================================================ prefabs and people

    /// <summary>An existing prefab (never a copy) placed in the scene as a prefab instance under <see cref="Kit.Prefabs"/>; false when the prefab is missing (logged, the room still builds).</summary>
    public static GameObject Prefab(Kit k, string path, Vector3 at, float yaw, float scale = 1f, string name = null)
    {
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (src == null) { Log.Add("missing=" + Path.GetFileNameWithoutExtension(path)); return null; }
        var g = (GameObject)PrefabUtility.InstantiatePrefab(src, k.Prefabs);
        if (name != null) g.name = name;
        g.transform.position = at; g.transform.rotation = Yaw(yaw); g.transform.localScale = Vector3.one * scale;
        foreach (var r in g.GetComponentsInChildren<MeshRenderer>(true)) Slice12Kit.Static(r.gameObject, false);
        k.Vertices += 0;
        return g;
    }

    public const string Furn = "Assets/World/Art12/Home/Furniture/Resources/Furn12/furn12_";

    /// <summary>A CHAR12 person (queued, shared mesh, as the shops' keepers) standing at <paramref name="at"/>, turned by <paramref name="yaw"/> (0 faces +z). Skipped with -noPeople or when the prefab is missing.</summary>
    public static void Person(Kit k, string prefab, Vector3 at, float yaw)
    {
        if (Flag("-noPeople")) { Log.Add("person=skipped"); return; }
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(CharDir + "/" + prefab + ".prefab");
        if (src == null) { Log.Add("missing=" + prefab); return; }
        var holder = Child(prefab + "_Holder", k.Props); holder.position = at;
        var fig = (GameObject)PrefabUtility.InstantiatePrefab(src, holder);
        fig.transform.localPosition = Vector3.zero; fig.transform.localRotation = Quaternion.Euler(0, yaw, 0);
        Blob(holder, 0.75f);
        Log.Add("person=" + prefab);
    }

    static Mesh s_BlobMesh;
    public static void Blob(Transform parent, float size)
    {
        if (s_BlobMesh == null) { var q = new RMB(); q.Quad(Vector3.zero, 1f); s_BlobMesh = q.SaveTo(MeshDir, "d1_blob_quad", false); }
        var mat = AssetDatabase.LoadAssetAtPath<Material>(Slice12Kit.MatDir + "/s12_contact_shadow.mat");
        if (mat == null) return;
        var g = new GameObject("ContactShadow12"); g.transform.SetParent(parent, false);
        g.transform.localPosition = V(0, 0.012f, 0); g.transform.localScale = V(size, 1f, size);
        g.AddComponent<MeshFilter>().sharedMesh = s_BlobMesh;
        var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat;
        r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off;
    }

    // ================================================================ the scene, the greybox, the light

    /// <summary>The names of the grey boxes a room switches off (kept in the scene; the spots, the Obstacle blocks and the room brain are never in this list).</summary>
    public static List<GameObject> SwitchOff(Transform sceneRoot, Func<string, bool> isGrey)
    {
        var off = new List<GameObject>();
        foreach (Transform t in sceneRoot)
        {
            if (!isGrey(t.name)) continue;
            if (t.GetComponent<MeshRenderer>() == null) continue;   // only plain renderers: never a spot, a block or the brain
            if (t.gameObject.activeSelf) { t.gameObject.SetActive(false); off.Add(t.gameObject); }
        }
        return off;
    }

    /// <summary>Switches back on every plain-primitive renderer under the root that the dressing had switched off (all direct children of the root that are inactive and carry a MeshRenderer).</summary>
    public static int SwitchBackOn(Transform sceneRoot)
    {
        int n = 0;
        foreach (Transform t in sceneRoot)
            if (!t.gameObject.activeSelf && t.GetComponent<MeshRenderer>() != null) { t.gameObject.SetActive(true); n++; }
        return n;
    }

    /// <summary>DRESS2: puts the open scene's lighting back to a defined state before a dressing and on Remove: no lightmaps, no LightingData, the old lighting
    /// folder deleted, and RenderSettings exactly as the room builders' grey scene has them (Unity's new-scene values plus Flat ambient 0.62/0.60/0.62).</summary>
    public static void ResetSceneLighting(string scenePath)
    {
        Lightmapping.Clear();
        Lightmapping.ClearLightingDataAsset();
        string dir = scenePath.Substring(0, scenePath.Length - ".unity".Length);   // Assets/World/Dog16/Dog16 = where Unity writes this scene's lighting
        if (AssetDatabase.IsValidFolder(dir)) { AssetDatabase.DeleteAsset(dir); Log.Add("cleared=" + Path.GetFileName(dir)); }
        RenderSettings.skybox = null;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientSkyColor = new Color(0.62f, 0.6f, 0.62f);
        RenderSettings.ambientEquatorColor = new Color(0.114f, 0.125f, 0.133f);
        RenderSettings.ambientGroundColor = new Color(0.047f, 0.043f, 0.035f);
        RenderSettings.ambientIntensity = 1f;
        RenderSettings.subtractiveShadowColor = new Color(0.42f, 0.478f, 0.627f);
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
        RenderSettings.defaultReflectionResolution = 128;
        RenderSettings.reflectionBounces = 1;
        RenderSettings.reflectionIntensity = 1f;
        RenderSettings.customReflectionTexture = null;
        RenderSettings.fog = false; RenderSettings.fogColor = new Color(0.5f, 0.5f, 0.5f); RenderSettings.fogMode = FogMode.ExponentialSquared; RenderSettings.fogDensity = 0.01f;
        RenderSettings.fogStartDistance = 0f; RenderSettings.fogEndDistance = 300f;
    }

    /// <summary>DRESS2 (Remove): the scene's two lighting references back to a new scene's: Unity's built-in default LightingData and no LightingSettings asset
    /// (the API has no setter for the built-in one, so the two saved lines are written back as the grey scene has them).</summary>
    public static void RestoreLightingRefs(string scenePath)
    {
        var lines = File.ReadAllLines(scenePath);
        int n = 0;
        for (int i = 0; i < lines.Length; i++)
        {
            if (lines[i].StartsWith("  m_LightingDataAsset: ", StringComparison.Ordinal)) { lines[i] = "  m_LightingDataAsset: {fileID: 20201, guid: 0000000000000000f000000000000000, type: 0}"; n++; }
            else if (lines[i].StartsWith("  m_LightingSettings: ", StringComparison.Ordinal)) { lines[i] = "  m_LightingSettings: {fileID: 0}"; n++; }
        }
        if (n != 2) throw new Exception("lighting refs not found in " + scenePath + " (" + n + ")");
        File.WriteAllText(scenePath, string.Join("\n", lines) + "\n");
        AssetDatabase.ImportAsset(scenePath, ImportAssetOptions.ForceUpdate);
    }

    /// <summary>The Interior12 light: a warm late-afternoon mixed sun, trilight ambient, a probe grid over the room (not with -noProbes), one reflection probe baked
    /// from the freshly baked room (needs a real graphics device); no post volume (see below).</summary>
    public static void Lighting(Kit k, Vector3 boundsMin, Vector3 boundsMax, float sunYaw, float sunIntensity, float ambient, string room)
    {
        var sun = new GameObject("Sun"); sun.transform.SetParent(k.Lights, false);
        sun.transform.rotation = Quaternion.Euler(30f, sunYaw, 0f);
        var l = sun.AddComponent<Light>();
        l.type = LightType.Directional; l.color = new Color(1f, 0.8f, 0.58f); l.intensity = sunIntensity;
        l.shadows = LightShadows.Soft; l.shadowStrength = 0.9f; l.shadowBias = 0.05f; l.shadowNormalBias = 0.4f;
        l.lightmapBakeType = Baking ? LightmapBakeType.Mixed : LightmapBakeType.Realtime; l.bounceIntensity = 1.3f;
        var ld = sun.GetComponent<UniversalAdditionalLightData>(); if (ld == null) ld = sun.AddComponent<UniversalAdditionalLightData>();
        ld.softShadowQuality = SoftShadowQuality.High;
        RenderSettings.sun = l;
        RenderSettings.skybox = null;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = Hex("#c9d6e6"); RenderSettings.ambientEquatorColor = Hex("#e9d6bf"); RenderSettings.ambientGroundColor = Hex("#8a7360");
        RenderSettings.ambientIntensity = ambient;
        // DRESS2: the environment reflection is FIXED (Custom, no cubemap = none). With Skybox mode and no skybox, the reflection that glossy things show inside
        // the probe capture came from whatever the editor still held from the scene's previous lighting: round 1 run A vs run B differed only on glossy materials.
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom; RenderSettings.customReflectionTexture = null; RenderSettings.defaultReflectionResolution = 64;
        RenderSettings.reflectionBounces = 1; RenderSettings.reflectionIntensity = 1f;
        RenderSettings.fog = false;
        var pts = new List<Vector3>();
        if (!Flag("-noProbes"))
        {
            for (float x = boundsMin.x; x <= boundsMax.x + 0.01f; x += 1.5f) for (float z = boundsMin.z; z <= boundsMax.z + 0.01f; z += 1.5f) foreach (float y in new[] { 0.4f, 1.4f, 2.8f }) pts.Add(V(x, y, z));
            var lpg = new GameObject("LightProbes").AddComponent<LightProbeGroup>(); lpg.transform.SetParent(k.Lights, false);
            lpg.probePositions = pts.ToArray();
        }
        Vector3 size = boundsMax - boundsMin, mid = (boundsMax + boundsMin) * 0.5f;
        var rp = new GameObject("ReflectionProbe").AddComponent<ReflectionProbe>(); rp.transform.SetParent(k.Lights, false);
        rp.transform.position = V(mid.x, 2.0f, mid.z);
        rp.mode = Baking ? ReflectionProbeMode.Baked : ReflectionProbeMode.Custom; rp.size = V(size.x + 0.4f, 4.6f, size.z + 0.4f); rp.resolution = 128; rp.hdr = true; rp.boxProjection = false; rp.importance = 1;
        if (!Baking) rp.enabled = false;
        // DRESS2: NO post volume. These rooms have no camera of their own; the game's follow camera renders them without post-processing (measured: post exposure
        // -0.2 / +0.25 / +0.6 gave the same pixels, no bloom, no vignette). So the look, "exposure" included, is the light rig alone: lamp, sun and ambient levels
        // here and in the room builders. The old volumes and their profiles (Dress1_Post, Dress1_PostCafe, Dress1_PostClub) are deleted.
        foreach (string pp in new[] { "Dress1_Post", "Dress1_PostCafe", "Dress1_PostClub" })
            if (AssetDatabase.LoadAssetAtPath<VolumeProfile>(SetDir + "/" + pp + ".asset") != null) { AssetDatabase.DeleteAsset(SetDir + "/" + pp + ".asset"); Log.Add("deleted=" + pp); }
        Log.Add("probes=" + pts.Count + " room=" + room);
    }

    public static LightingSettings BakeSettings()
    {
        string path = SetDir + "/Dress1.lighting";
        var s = AssetDatabase.LoadAssetAtPath<LightingSettings>(path);
        if (s == null) { s = new LightingSettings { name = "Dress1" }; AssetDatabase.CreateAsset(s, path); }
        s.bakedGI = true; s.realtimeGI = false;
        s.mixedBakeMode = MixedLightingMode.IndirectOnly;
        s.lightmapper = Arg("-cpuBake") != null || Flag("-cpuBake") ? LightingSettings.Lightmapper.ProgressiveCPU : LightingSettings.Lightmapper.ProgressiveGPU;
        s.lightmapResolution = float.Parse(Arg("-lmRes") ?? "8", System.Globalization.CultureInfo.InvariantCulture);
        s.lightmapPadding = 4; s.lightmapMaxSize = 1024;
        s.directionalityMode = LightmapsMode.NonDirectional;
        s.lightmapCompression = LightmapCompression.NormalQuality;
        s.ao = true; s.aoMaxDistance = 1.2f; s.aoExponentIndirect = 1.6f; s.aoExponentDirect = 0f;
        s.maxBounces = 3;
        s.directSampleCount = 32; s.indirectSampleCount = int.Parse(Arg("-lmSamples") ?? "192"); s.environmentSampleCount = 256;
        s.filteringMode = LightingSettings.FilterMode.Auto;
        EditorUtility.SetDirty(s);
        return s;
    }

    /// <summary>Saves the scene; checks no MonoScript got embedded (a scene bundle must not carry one).</summary>
    public static void SaveScene(Scene scene, string path)
    {
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene, path)) throw new Exception("could not save " + path);
        if (File.ReadAllText(path).Contains("--- !u!115 ")) throw new Exception(path + " has an embedded MonoScript");
    }

    public static void BakeAndSave(Scene scene, string path)
    {
        SaveScene(scene, path);
        if (Baking)
        {
            Lightmapping.lightingSettings = BakeSettings();
            if (!Lightmapping.Bake()) throw new Exception("bake failed " + path);
            // DRESS2: Lightmapping.Bake renders the reflection probe BEFORE the new LightingData/lightmaps are applied (log: "Reflection Probes started" comes
            // before "LightingDataAsset started"), so the capture depended on whatever lighting the editor held when the bake began: round 3 run A vs run B differed
            // only on glossy materials. Render it again now, from the finished room, with its own texture detached (no self-feedback), into the SAME file (same GUID,
            // so the LightingData reference stays valid).
            foreach (var rp in UnityEngine.Object.FindObjectsByType<ReflectionProbe>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (rp.mode != ReflectionProbeMode.Baked || rp.gameObject.scene != scene) continue;
                string tp = rp.bakedTexture != null ? AssetDatabase.GetAssetPath(rp.bakedTexture) : null;
                if (string.IsNullOrEmpty(tp)) throw new Exception("baked reflection probe has no texture after the bake");
                rp.bakedTexture = null;
                if (!Lightmapping.BakeReflectionProbe(rp, tp)) throw new Exception("reflection probe re-bake failed " + tp);
                AssetDatabase.ImportAsset(tp, ImportAssetOptions.ForceUpdate);
                rp.bakedTexture = AssetDatabase.LoadAssetAtPath<Texture>(tp);
                if (rp.bakedTexture == null) throw new Exception("re-baked probe texture missing " + tp);
                Log.Add("probeRebake=" + Path.GetFileName(tp));
            }
            SaveScene(scene, path);
            Log.Add("lightmaps=" + LightmapSettings.lightmaps.Length);
        }
        else Log.Add("lightmaps=0(nobake)");
    }

    /// <summary>The dressing meshes non-readable and compressed in the build (as Interior12's). Run after the bake.</summary>
    public static int FinishMeshes()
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
        return n;
    }

    /// <summary>The surround: dark warm walls and ground far outside the room, so the solid camera colour never shows (four big quads built as flat boxes, no light, no shadow).</summary>
    public static void Surround(Kit k, float xMin, float xMax, float zMin, float zMax, float far = 22f)
    {
        var r = k.R(M.backdrop, false, k.Backdrop, ShadowCastingMode.Off);
        float cx = (xMin + xMax) * 0.5f, cz = (zMin + zMax) * 0.5f, wx = xMax - xMin + far * 2f, wz = zMax - zMin + far * 2f;
        Box(r, V(cx, 12f, zMax + far), V(wx, 28f, 0.2f), 0f);
        Box(r, V(cx, 12f, zMin - far), V(wx, 28f, 0.2f), 0f);
        Box(r, V(xMin - far, 12f, cz), V(0.2f, 28f, wz), 0f);
        Box(r, V(xMax + far, 12f, cz), V(0.2f, 28f, wz), 0f);
        Box(k.R(M.ground, false, k.Backdrop, ShadowCastingMode.Off), V(cx, -0.14f, cz), V(wx, 0.1f, wz), 0f);
    }

    /// <summary>The ceiling: one quad facing down (the camera above never sees it; it closes the room for the bake).</summary>
    public static void CeilingQuad(Kit k, float y, float x0, float x1, float z0, float z1)
    {
        var mesh = new Mesh { name = "d1_" + k.Id + "_ceiling" };
        mesh.vertices = new[] { V(x0, y, z0), V(x1, y, z0), V(x0, y, z1), V(x1, y, z1) };
        mesh.normals = new[] { Vector3.down, Vector3.down, Vector3.down, Vector3.down };
        mesh.uv = new[] { V2(x0, z0), V2(x1, z0), V2(x0, z1), V2(x1, z1) };
        mesh.uv2 = new[] { V2(0, 0), V2(1, 0), V2(0, 1), V2(1, 1) };
        mesh.triangles = new[] { 0, 1, 2, 2, 1, 3 };
        mesh.RecalculateBounds(); mesh.RecalculateTangents();
        var saved = Slice12Kit.SaveMeshTo(mesh, MeshDir, mesh.name);
        var g = Slice12Kit.Object3D("Ceiling", k.Room, saved, new[] { M.ceiling }, true, false, 0.5f);
        g.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
    }

    /// <summary>A side wall (x = <paramref name="innerX"/> is its inner face, <paramref name="outDir"/> = +1 when the wall lies at larger x) with window openings along z.</summary>
    public static void SideWall(Kit k, Material wall, float innerX, float outDir, float thick, float h, float z0, float z1, float[] winZ, float w, float sill, float head)
    {
        var r = k.R(wall, true);
        float cx = innerX + outDir * thick * 0.5f;
        Box(r, V(cx, sill * 0.5f, (z0 + z1) * 0.5f), V(thick, sill, z1 - z0), 0f);
        Box(r, V(cx, (head + h) * 0.5f, (z0 + z1) * 0.5f), V(thick, h - head, z1 - z0), 0f);
        float cur = z0;
        foreach (float wz in winZ.OrderBy(v => v))
        {
            float a = wz - w * 0.5f;
            if (a > cur) Box(r, V(cx, (sill + head) * 0.5f, (cur + a) * 0.5f), V(thick, head - sill, a - cur), 0f);
            cur = wz + w * 0.5f;
        }
        if (z1 > cur) Box(r, V(cx, (sill + head) * 0.5f, (cur + z1) * 0.5f), V(thick, head - sill, z1 - cur), 0f);
    }

    /// <summary>A dining chair standing on <paramref name="at"/> at floor level, its front (the seat's open side) toward <paramref name="toward"/>; fabric cushion, oak frame, slatted back.</summary>
    public static void Chair(Kit k, Vector3 at, Vector3 toward, Material cushion)
    {
        float yaw = Mathf.Atan2(-(toward.x - at.x), -(toward.z - at.z)) * Mathf.Rad2Deg;
        var o = Matrix4x4.TRS(at, Yaw(yaw), Vector3.one);
        var oak = k.R(M.wood);
        if (WorldTour.World.Rooms37.Furniture) { Rooms37Build.Chair(oak, k.R(cushion), o); return; }   // ROOMS37
        foreach (float sx in new[] { -1f, 1f })
        {
            LBox(oak, o, V(sx * 0.18f, 0.21f, -0.18f), V(0.035f, 0.42f, 0.035f), 0.008f, null, 1);
            LBox(oak, o, V(sx * 0.18f, 0.47f, 0.18f), V(0.035f, 0.94f, 0.035f), 0.008f, null, 1);
        }
        LBox(oak, o, V(0, 0.43f, 0), V(0.42f, 0.04f, 0.42f), 0.012f);
        LBox(k.R(cushion), o, V(0, 0.48f, -0.01f), V(0.4f, 0.06f, 0.38f), 0.025f, null, 2);
        LBox(oak, o, V(0, 0.9f, 0.18f), V(0.42f, 0.07f, 0.03f), 0.012f);
        LBox(oak, o, V(0, 0.72f, 0.18f), V(0.36f, 0.05f, 0.02f), 0.008f);
        LBox(oak, o, V(0, 0.6f, 0.18f), V(0.36f, 0.04f, 0.02f), 0.008f);
    }

    /// <summary>A paw print (pad and four toes) lying flat at <paramref name="c"/>.</summary>
    public static void Paw(Kit k, Vector3 c, Material m, float s)
    {
        Ball(k.R(m), c, V(0.5f, 0.012f, 0.42f) * s, null, 16);
        for (int i = 0; i < 4; i++) { float a = (-50f + i * 33f) * Mathf.Deg2Rad; Ball(k.R(m), c + V(Mathf.Sin(a) * 0.42f, 0, Mathf.Cos(a) * 0.38f) * s, V(0.18f, 0.012f, 0.2f) * s, null, 12); }
    }

    /// <summary>A round wall clock on a wall whose normal is <paramref name="nrm"/> (+1 = faces +x, -1 = faces -x), hands at ten past ten.</summary>
    public static void WallClock(Kit k, Vector3 c, float nrm)
    {
        var q = Quaternion.Euler(0, 0, 90f);
        Cyl(k.R(M.paper), c - V(nrm * 0.03f, 0, 0), 0.3f, 0.05f, 24, q);
        Ring(k.R(M.brass), c, q, 0.31f, 0.025f, 24, 6);
        Box(k.R(M.black), c + V(nrm * 0.03f, 0.08f, -0.05f), V(0.01f, 0.18f, 0.02f), 0f, Quaternion.Euler(-30f, 0, 0));
        Box(k.R(M.black), c + V(nrm * 0.03f, 0.03f, 0.08f), V(0.01f, 0.02f, 0.2f), 0f);
    }

    /// <summary>A hanging string of warm bulbs from a to b with a sag; every other bulb gets a small lamp light.</summary>
    public static void BulbString(Kit k, Vector3 a, Vector3 b, int n, float sag, int lampEvery)
    {
        var wire = k.R(M.iron); Vector3 prev = a;
        for (int i = 1; i <= n; i++)
        {
            float t = i / (float)n;
            Vector3 p = Vector3.Lerp(a, b, t) + V(0, -Mathf.Sin(t * Mathf.PI) * sag, 0);
            Box(wire, (prev + p) * 0.5f, V(0.012f, 0.012f, Vector3.Distance(prev, p)), 0f, Quaternion.LookRotation((p - prev).normalized));
            if (i < n) { Ball(k.R(M.bulb, false, null, ShadowCastingMode.Off), p + V(0, -0.07f, 0), V(0.1f, 0.12f, 0.1f), null, 8); if (lampEvery > 0 && i % lampEvery == 0) BakedPoint(k, p + V(0, -0.2f, 0), new Color(1f, 0.78f, 0.5f), 0.7f, 3f); }
            prev = p;
        }
    }

    /// <summary>The window: frame, sill, cross bar, glass and the bright daylight just outside (it lights the bake, casts nothing). Wall on x = <paramref name="wallX"/>; <paramref name="out"/> = +1 when outside is +x.</summary>
    public static void WindowX(Kit k, float wallX, float outDir, float z, float w, float sill, float head, Material trim)
    {
        var fr = k.R(trim);
        float inx = wallX - outDir * 0.0f;
        Box(fr, V(inx - outDir * 0.02f, sill - 0.04f, z), V(0.16f, 0.08f, w + 0.2f), 0.015f);
        Box(fr, V(inx, head + 0.04f, z), V(0.12f, 0.08f, w + 0.2f), 0.015f);
        foreach (float s in new[] { -1f, 1f }) Box(fr, V(inx, (sill + head) * 0.5f, z + s * (w * 0.5f + 0.04f)), V(0.12f, head - sill + 0.08f, 0.08f), 0.015f);
        Box(fr, V(inx + outDir * 0.12f, (sill + head) * 0.5f, z), V(0.04f, head - sill, 0.05f), 0.01f);
        Box(fr, V(inx + outDir * 0.12f, sill + (head - sill) * 0.62f, z), V(0.04f, 0.05f, w), 0.01f);
        Box(k.R(M.glass), V(inx + outDir * 0.15f, (sill + head) * 0.5f, z), V(0.01f, head - sill, w), 0f);
        Box(k.R(M.daylight, false, k.Room, ShadowCastingMode.Off), V(inx + outDir * 0.9f, (sill + head) * 0.5f, z), V(0.02f, head - sill + 0.6f, w + 0.8f), 0f);
    }
}
