// Phase 12.3 (V12B): the kit the rooftop, the club and the theater in the new look are built with. Editor only. Everything it writes lives under
// Assets/World/Art12/Venues/ (materials v12_*, meshes, post profiles, lighting settings) plus each scene's own lighting folder; no live material,
// profile, scene or builder is touched. It reuses Slice12Kit (rounded boxes, the CC0 PBR texture sets of Art12/Textures, fast twins) and Slice12Lighting.MatSet.
//
//   V12B.Run(label, step)                 runs a step with the 3D pipeline active and puts the quality/graphics settings files back byte for byte
//   V12B.Pbr / Flat / Fabric              materials (registered for the fast tier's twins)
//   V12B.Grp                              a group of rounded geometry merged by material into ONE mesh (lightmapped or probe-lit)
//   V12B.Convert                          turns the old primitive-built scene into the new look: merges what can be merged, converts the rest in place
//   V12B.Lighting / Bake / Shots          the sun, the HDRI sky, fog, probes, baked lamps, post, one bake, editor stills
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
using RMB = Slice12Kit.RMB;

public static partial class V12B
{
    public const string VDir = "Assets/World/Art12/Venues";
    public const string MatDir = VDir + "/Materials", MeshDir = VDir + "/Meshes", SetDir = VDir + "/Settings";

    public static string Arg(string name)
    {
        var a = Environment.GetCommandLineArgs();
        for (int i = 0; i < a.Length - 1; i++) if (a[i] == name) return a[i + 1];
        return null;
    }
    public static bool Flag(string name) { return Environment.GetCommandLineArgs().Contains(name); }
    public static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }
    public static Color Hex(string h) { return Slice12Kit.Hex(h); }

    static void Folder(string d)
    {
        if (AssetDatabase.IsValidFolder(d)) return;
        string parent = Path.GetDirectoryName(d).Replace('\\', '/');
        Folder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(d));
    }

    // ---------- running a step ----------

    /// <summary>Runs a step with the 3D pipeline active (the Editor's default is the 2D one), then puts the quality and graphics settings files back byte for byte.</summary>
    public static void Run(string label, Action step)
    {
        int code = 0;
        string quality = "ProjectSettings/QualitySettings.asset", graphics = "ProjectSettings/GraphicsSettings.asset";
        byte[] qb = File.ReadAllBytes(quality), gb = File.ReadAllBytes(graphics);
        RenderPipelineAsset oldQ = QualitySettings.renderPipeline, oldG = UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline;
        int oldAA = QualitySettings.antiAliasing;
        try
        {
            var pipe = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>("Assets/World/Settings/UniversalRP_3D.asset");
            if (pipe == null) throw new Exception("missing UniversalRP_3D.asset");
            QualitySettings.renderPipeline = pipe;
            UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline = pipe;
            foreach (var d in new[] { VDir, MatDir, MatDir + "/Fast", MeshDir, SetDir }) Folder(d);
            Slice12Kit.Dirs();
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
            UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline = oldG;
            File.WriteAllBytes(quality, qb);
            File.WriteAllBytes(graphics, gb);
        }
        if (Application.isBatchMode) EditorApplication.Exit(code);
    }

    // ---------- materials ----------

    public static readonly List<Slice12Lighting.MatSet> Sets = new List<Slice12Lighting.MatSet>();
    static readonly HashSet<Material> s_Reg = new HashSet<Material>();
    static readonly Dictionary<string, Color> s_Avg = new Dictionary<string, Color>();

    public static void ResetMaterials() { Sets.Clear(); s_Reg.Clear(); s_Old.Clear(); s_Units.Clear(); s_MeshNames.Clear(); Verts = 0; }
    public static int Verts;

    public static Material Reg(Material m)
    {
        if (!s_Reg.Add(m)) return m;
        Sets.Add(new Slice12Lighting.MatSet { dayPretty = m, dayFast = Fast(m) });
        return m;
    }

    static Material NewMat(string path, string shader)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find(shader)); AssetDatabase.CreateAsset(m, path); }
        else m.shader = Shader.Find(shader);
        m.shaderKeywords = new string[0];
        return m;
    }

    static void SetEmission(Material m, Color? emission)
    {
        if (emission.HasValue)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", emission.Value);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;   // not None: URP drops _EMISSION without an emissive GI flag (EmissionGuard)
        }
        else
        {
            m.DisableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", Color.black);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
        }
    }

    /// <summary>The fast tier's twin: the same albedo and tint, no normal map, no mask, no reflections, no specular highlights (Slice12Kit.FastTwin, into this kit's folder).</summary>
    public static Material Fast(Material src)
    {
        string path = MatDir + "/Fast/" + src.name + "_fast.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(src); AssetDatabase.CreateAsset(m, path); }
        else m.CopyPropertiesFromMaterial(src);
        m.name = src.name + "_fast";
        m.shaderKeywords = src.shaderKeywords;
        m.SetTexture("_BumpMap", null); m.DisableKeyword("_NORMALMAP");
        m.SetTexture("_MetallicGlossMap", null); m.DisableKeyword("_METALLICSPECGLOSSMAP");
        m.SetTexture("_OcclusionMap", null); m.DisableKeyword("_OCCLUSIONMAP");
        m.SetFloat("_Smoothness", Mathf.Min(0.25f, src.GetFloat("_Smoothness")));
        m.SetFloat("_SpecularHighlights", 0f); m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
        m.SetFloat("_EnvironmentReflections", 0f); m.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
        m.globalIlluminationFlags = src.globalIlluminationFlags;
        m.renderQueue = src.renderQueue;
        EditorUtility.SetDirty(m);
        return m;
    }

    /// <summary>A PBR material: Art12/Textures/&lt;tex&gt;_albedo, _normal, _mask; <paramref name="tile"/> = metres one texture covers.</summary>
    public static Material Pbr(string name, string tex, Color tint, float tile, float nrm = 1f, float smooth = 1f, string albedo = null, Color? emission = null, bool twoSided = false, string maskName = null)
    {
        var m = NewMat(MatDir + "/v12_" + name + ".mat", "Universal Render Pipeline/Lit");
        m.SetFloat("_WorkflowMode", 1f);
        m.SetTexture("_BaseMap", Slice12Kit.Tex(albedo ?? tex + "_albedo"));
        m.SetColor("_BaseColor", tint);
        m.SetTextureScale("_BaseMap", new Vector2(1f / tile, 1f / tile));
        m.SetTexture("_BumpMap", Slice12Kit.Tex(tex + "_normal"));
        m.SetFloat("_BumpScale", nrm);
        m.EnableKeyword("_NORMALMAP");
        var mask = Slice12Kit.Tex(maskName ?? tex + "_mask");
        m.SetTexture("_MetallicGlossMap", mask);
        m.SetFloat("_SmoothnessTextureChannel", 0f);
        m.SetFloat("_Smoothness", smooth);
        m.SetFloat("_Metallic", 0f);
        m.EnableKeyword("_METALLICSPECGLOSSMAP");
        m.SetTexture("_OcclusionMap", mask);
        m.SetFloat("_OcclusionStrength", 1f);
        m.EnableKeyword("_OCCLUSIONMAP");
        m.SetFloat("_Cull", twoSided ? 0f : 2f);
        SetEmission(m, emission);
        m.enableInstancing = true;
        EditorUtility.SetDirty(m);
        return Reg(m);
    }
    /// <summary>A PBR material whose tint is worked out so the set's average colour lands on <paramref name="targetHex"/> (the way the old colours are matched).</summary>
    public static Material PbrT(string name, string tex, string targetHex, float tile, float nrm = 1f, float smooth = 1f, string mask = null, bool twoSided = false)
    {
        Color t = Hex(targetHex), avg = AvgAlbedo(tex);
        Color tint = new Color(Mathf.Clamp(t.r / Mathf.Max(0.06f, avg.r), 0.02f, 1.6f), Mathf.Clamp(t.g / Mathf.Max(0.06f, avg.g), 0.02f, 1.6f), Mathf.Clamp(t.b / Mathf.Max(0.06f, avg.b), 0.02f, 1.6f));
        return Pbr(name, tex, tint, tile, nrm, smooth, null, null, twoSided, mask);
    }

    public static Material Pbr(string name, string tex, string hex, float tile, float nrm = 1f, float smooth = 1f) { return Pbr(name, tex, Hex(hex), tile, nrm, smooth); }
    public static Material Fabric(string name, string hex, float smooth = 0.6f, bool twoSided = false) { return Pbr(name, "linen", Hex(hex), 1f, 0.8f, smooth, null, null, twoSided); }

    /// <summary>A plain (untextured) Lit material: glass, paint, bulbs, neon.</summary>
    public static Material Flat(string name, Color c, float smooth = 0.35f, float metal = 0f, Color? emission = null, bool transparent = false)
    {
        var m = NewMat(MatDir + "/v12_" + name + ".mat", "Universal Render Pipeline/Lit");
        m.SetFloat("_WorkflowMode", 1f);
        m.SetColor("_BaseColor", c);
        m.SetTexture("_BaseMap", null);
        m.SetFloat("_Smoothness", smooth);
        m.SetFloat("_Metallic", metal);
        SetEmission(m, emission);
        if (transparent)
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
        return Reg(m);
    }
    public static Material Flat(string name, string hex, float smooth = 0.35f, float metal = 0f, Color? emission = null, bool transparent = false) { return Flat(name, Hex(hex), smooth, metal, emission, transparent); }
    public static Material Glow(string name, string hex, float strength, float smooth = 0.4f)
    {
        Color c = Hex(hex);
        return Flat(name, c, smooth, 0f, new Color(c.r * strength, c.g * strength, c.b * strength));
    }

    /// <summary>A Lit material on a generated/plain texture (no normal map): checker floors, lit-window towers.</summary>
    public static Material Tex(string name, Texture2D albedo, Color tint, float tile, float smooth = 0.3f, Texture2D emissionMap = null, Color? emission = null)
    {
        var m = NewMat(MatDir + "/v12_" + name + ".mat", "Universal Render Pipeline/Lit");
        m.SetFloat("_WorkflowMode", 1f);
        m.SetTexture("_BaseMap", albedo); m.SetColor("_BaseColor", tint);
        m.SetTextureScale("_BaseMap", new Vector2(1f / tile, 1f / tile));
        m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", 0f);
        SetEmission(m, emissionMap != null ? (emission ?? Color.white) : (Color?)null);
        if (emissionMap != null) m.SetTexture("_EmissionMap", emissionMap);
        m.enableInstancing = true;
        EditorUtility.SetDirty(m);
        return Reg(m);
    }

    static Color AvgAlbedo(string tex)
    {
        if (s_Avg.TryGetValue(tex, out var c)) return c;
        c = new Color(0.5f, 0.5f, 0.5f);
        foreach (string ext in new[] { ".jpg", ".png" })
        {
            string p = Slice12Kit.TexDir + "/" + tex + "_albedo" + ext;
            if (!File.Exists(p)) continue;
            var t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (ImageConversion.LoadImage(t, File.ReadAllBytes(p)))
            {
                var px = t.GetPixels32(); double r = 0, g = 0, b = 0; int n = 0;
                for (int i = 0; i < px.Length; i += 37) { r += px[i].r; g += px[i].g; b += px[i].b; n++; }
                if (n > 0) c = new Color((float)(r / n / 255.0), (float)(g / n / 255.0), (float)(b / n / 255.0));
            }
            UnityEngine.Object.DestroyImmediate(t);
            break;
        }
        // the sRGB average of a texture is what the eye sees; the shader multiplies in linear, close enough for a tint
        s_Avg[tex] = c;
        return c;
    }

    // ---------- old material -> new material ----------

    static readonly Dictionary<Material, Material> s_Old = new Dictionary<Material, Material>();

    struct Kind { public string tex; public float tile, nrm, smooth; public bool metal; }

    static Kind KindOf(string n)
    {
        bool Has(params string[] ks) { foreach (var k in ks) if (n.Contains(k)) return true; return false; }
        if (Has("asphalt", "_road")) return new Kind { tex = "asphalt", tile = 3f, nrm = 1f, smooth = 1f };
        if (Has("cobble")) return new Kind { tex = "cobble", tile = 2.2f, nrm = 1f, smooth = 0.8f };
        if (Has("walk", "paving", "sidewalk", "plaza")) return new Kind { tex = "paving", tile = 2.4f, nrm = 0.9f, smooth = 0.8f };
        if (Has("concrete", "kerb", "curb", "plinth", "cap")) return new Kind { tex = "ashlar", tile = 2.4f, nrm = 1f, smooth = 0.6f };
        if (Has("brick")) return new Kind { tex = "brick_tan", tile = 2f, nrm = 1f, smooth = 0.8f };
        if (Has("carpet", "runner", "rug", "velvet", "curtain", "pelmet", "drape", "cloth", "canopy", "awning", "banner", "seat", "cushion", "pouf", "topiary", "cyc", "poster", "board_", "panel"))
            return new Kind { tex = "linen", tile = 1f, nrm = 0.8f, smooth = 0.8f };
        if (Has("steel", "truss", "metal", "pole", "rod", "cab", "amp", "speaker", "chrome", "gold", "brass", "rail", "post", "housing", "mirror", "antenna", "stage_pink", "wheel", "stool", "tank", "chain", "bar_", "frame", "crest", "ring"))
            return new Kind { tex = "metal", tile = 1f, nrm = 0.5f, smooth = 0.9f, metal = true };
        if (Has("plank", "deck", "wood", "table", "bench", "counter", "door", "shell", "bar"))
            return new Kind { tex = "wood", tile = 2f, nrm = 1f, smooth = 0.7f };
        return new Kind { tex = "plaster2", tile = 3f, nrm = 0.8f, smooth = 0.8f };
    }

    public static bool IsEmissive(Material m)
    {
        return m != null && m.HasProperty("_EmissionColor") && m.IsKeywordEnabled("_EMISSION") && m.GetColor("_EmissionColor").maxColorComponent > 0.05f;
    }

    /// <summary>The new-look twin of an old (flat colour or pattern texture) material: emissive ones stay emissive; others become a CC0 PBR set tinted to the old colour.</summary>
    public static Material MapOld(Material old, bool twoSided = false)
    {
        if (old == null) return null;
        if (s_Old.TryGetValue(old, out var done)) return done;
        string n = old.name.ToLowerInvariant();
        Color baseC = old.HasProperty("_BaseColor") ? old.GetColor("_BaseColor") : Color.white;
        float sm = old.HasProperty("_Smoothness") ? old.GetFloat("_Smoothness") : 0.3f;
        Material res;
        if (old.shader == null || old.shader.name != "Universal Render Pipeline/Lit") res = old;                      // particles, unlit decals, tree sway: not touched
        else if (IsEmissive(old) && old.GetColor("_EmissionColor").maxColorComponent > 0.9f)
        {
            Color em = old.GetColor("_EmissionColor");
            Texture bt = old.GetTexture("_BaseMap");
            res = Flat("e_" + old.name, baseC, Mathf.Clamp(sm, 0.2f, 0.6f), 0f, em);
            if (old.GetTexture("_EmissionMap") != null || bt != null) res = old;   // generated emissive-window towers and the like keep their own look
        }
        else if (old.GetFloat("_Surface") > 0.5f) res = Flat("t_" + old.name, baseC, Mathf.Clamp(sm, 0.5f, 0.95f), 0f, null, true);
        else
        {
            Kind k = KindOf(n);
            Color tex = Color.white;
            var bt = old.GetTexture("_BaseMap") as Texture2D;
            if (bt != null)
            {
                string p = AssetDatabase.GetAssetPath(bt);
                if (!string.IsNullOrEmpty(p) && File.Exists(p))
                {
                    var t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                    if (ImageConversion.LoadImage(t, File.ReadAllBytes(p)))
                    {
                        var px = t.GetPixels32(); double r = 0, g = 0, b = 0; int c2 = 0;
                        for (int i = 0; i < px.Length; i += 11) { r += px[i].r; g += px[i].g; b += px[i].b; c2++; }
                        if (c2 > 0) tex = new Color((float)(r / c2 / 255.0), (float)(g / c2 / 255.0), (float)(b / c2 / 255.0));
                    }
                    UnityEngine.Object.DestroyImmediate(t);
                }
            }
            Color target = new Color(baseC.r * tex.r, baseC.g * tex.g, baseC.b * tex.b);
            Color avg = AvgAlbedo(k.tex);
            // the old colours are painted; the PBR sets carry their own light and dark, so the tint only has to move the average
            Color tint = new Color(Mathf.Clamp(target.r / Mathf.Max(0.06f, avg.r), 0.02f, 1.5f), Mathf.Clamp(target.g / Mathf.Max(0.06f, avg.g), 0.02f, 1.5f), Mathf.Clamp(target.b / Mathf.Max(0.06f, avg.b), 0.02f, 1.5f));
            float smooth = k.metal ? 0.9f : Mathf.Clamp(sm * 3f, 0.35f, 1f) * k.smooth;
            Color? soft = IsEmissive(old) && !k.metal ? old.GetColor("_EmissionColor") : (Color?)null;
            res = Pbr("o_" + old.name, k.tex, tint, k.tile, k.nrm, smooth, null, soft, twoSided || n.Contains("curtain") || n.Contains("pelmet") || n.Contains("drape"));
            if (k.metal) { res.SetFloat("_Metallic", 0.55f); EditorUtility.SetDirty(res); }
        }
        s_Old[old] = res;
        return res;
    }

    // ---------- meshes and groups ----------

    static readonly HashSet<string> s_MeshNames = new HashSet<string>();

    public static GameObject Put(string place, string name, Transform parent, RMB b, Material[] mats, bool lightmapped, float lmScale = 1f, bool shadows = true)
    {
        Verts += b.VertexCount;
        string mn = "v12_" + place + "_" + name;
        for (int i = 2; !s_MeshNames.Add(mn); i++) mn = "v12_" + place + "_" + name + "_" + i;
        string path = MeshDir + "/" + mn + ".asset";
        var mesh = b.Build(mn, lightmapped);
        var old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (old != null) { EditorUtility.CopySerialized(mesh, old); mesh = old; EditorUtility.SetDirty(old); }
        else AssetDatabase.CreateAsset(mesh, path);
        return Slice12Kit.Object3D(name, parent, mesh, mats, lightmapped, shadows, lmScale);
    }

    /// <summary>Rounded geometry for one place group: boxes, cylinders and balls added in WORLD coordinates, merged per material into ONE mesh (one renderer, one lightmap UV set).</summary>
    public sealed class Grp
    {
        public readonly string Place, Name;
        public bool Lightmapped = true, Shadows = true;
        public float Lm = 0.5f;
        public Transform Root;
        readonly RMB _b = new RMB();
        readonly List<Material> _mats = new List<Material>();
        public Grp(string place, string name, Transform parent) { Place = place; Name = name; Root = new GameObject(name).transform; if (parent != null) Root.SetParent(parent, false); }
        int S(Material m) { int i = _mats.IndexOf(m); if (i < 0) { _mats.Add(m); i = _mats.Count - 1; } return i; }
        public int Count { get { return _b.VertexCount; } }

        public void Box(Material m, Vector3 c, Vector3 size, float r = 0.03f, float yaw = 0f)
        {
            Box(m, Matrix4x4.TRS(c, Quaternion.Euler(0, yaw, 0), Vector3.one), size, r);
        }
        public void Box(Material m, Matrix4x4 xf, Vector3 size, float r = 0.03f)
        {
            float mn = Mathf.Min(size.x, Mathf.Min(size.y, size.z));
            r = Mathf.Min(r, mn * 0.3f);
            int seg = r < 0.012f ? 0 : (r < 0.12f ? 1 : 2);
            if (seg == 0) r = 0f;
            _b.Box(xf, size, r, S(m), seg);
        }
        public void BoxE(Material m, Vector3 c, Vector3 size, Vector3 euler, float r = 0.03f) { Box(m, Matrix4x4.TRS(c, Quaternion.Euler(euler), Vector3.one), size, r); }
        /// <summary>A box between the faces x0..x1, y0..y1, z0..z1.</summary>
        public void Span(Material m, float x0, float x1, float y0, float y1, float z0, float z1, float r = 0.03f)
        {
            Box(m, new Vector3((x0 + x1) / 2f, (y0 + y1) / 2f, (z0 + z1) / 2f), new Vector3(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0), Mathf.Abs(z1 - z0)), r);
        }
        /// <summary>A cylinder along local Y (rotated by <paramref name="euler"/>), bevelled rims.</summary>
        public void Cyl(Material m, Vector3 c, float radius, float height, int seg = 16, float bevel = 0.02f, Vector3? euler = null, float zScale = 1f)
        {
            float hh = height / 2f, bv = Mathf.Min(bevel, radius * 0.4f, hh * 0.45f);
            Vector2[] prof;
            if (bv < 0.006f) prof = new[] { new Vector2(0, -hh), new Vector2(radius, -hh), new Vector2(radius, hh), new Vector2(0, hh) };
            else
            {
                var l = new List<Vector2> { new Vector2(0, -hh), new Vector2(radius - bv, -hh) };
                for (int i = 1; i <= 2; i++) { float a = i / 2f * Mathf.PI / 2f; l.Add(new Vector2(radius - bv + Mathf.Sin(a) * bv, -hh + bv - Mathf.Cos(a) * bv)); }
                for (int i = 1; i <= 2; i++) { float a = i / 2f * Mathf.PI / 2f; l.Add(new Vector2(radius - bv + Mathf.Cos(a) * bv, hh - bv + Mathf.Sin(a) * bv)); }
                l.Add(new Vector2(radius - bv, hh)); l.Add(new Vector2(0, hh));
                prof = l.ToArray();
            }
            _b.Lathe(Matrix4x4.TRS(c, Quaternion.Euler(euler ?? Vector3.zero), new Vector3(1f, 1f, zScale)), prof, seg, S(m));
        }
        public void Ball(Material m, Vector3 c, Vector3 size, int seg = 14, Vector3? euler = null)
        {
            int rings = Mathf.Max(4, seg / 2);
            var prof = new Vector2[rings + 1];
            for (int i = 0; i <= rings; i++) { float a = -Mathf.PI / 2f + Mathf.PI * i / rings; prof[i] = new Vector2(Mathf.Cos(a) * 0.5f, Mathf.Sin(a) * 0.5f); }
            prof[0].x = 0f; prof[rings].x = 0f;
            _b.Lathe(Matrix4x4.TRS(c, Quaternion.Euler(euler ?? Vector3.zero), size), prof, seg, S(m));
        }
        /// <summary>A lathe profile (x = radius, y = height) around local Y at <paramref name="at"/>: vases, columns, lamp heads, bases.</summary>
        public void Lathe(Material m, Vector3 at, Vector2[] prof, int seg = 18, Vector3? euler = null, Vector3? scale = null)
        {
            _b.Lathe(Matrix4x4.TRS(at, Quaternion.Euler(euler ?? Vector3.zero), scale ?? Vector3.one), prof, seg, S(m));
        }
        public void Extrude(Material m, Matrix4x4 xf, Vector2[] poly, float depth) { _b.Extrude(xf, poly, depth, S(m)); }
        public void Strip(Material m, IList<Vector3> pts, float width, float yTop, float height = 0f, bool closed = false) { _b.Strip(pts, width, yTop, height, S(m), closed); }
        /// <summary>A rod between two points.</summary>
        public void Rod(Material m, Vector3 a, Vector3 b, float radius, int seg = 8)
        {
            Vector3 d = b - a; float len = d.magnitude;
            if (len < 1e-4f) return;
            Cyl(m, (a + b) / 2f, radius, len, seg, 0f, Quaternion.FromToRotation(Vector3.up, d / len).eulerAngles);
        }
        public RMB Raw { get { return _b; } }
        public int Sub(Material m) { return S(m); }

        public GameObject Flush()
        {
            if (_b.VertexCount == 0 || _mats.Count == 0) { UnityEngine.Object.DestroyImmediate(Root.gameObject); return null; }
            var g = Put(Place, Name, Root, _b, _mats.ToArray(), Lightmapped, Lm, Shadows);
            g.name = Name + "_mesh";
            return g;
        }
    }

    // ---------- the generic converter ----------

    public sealed class Conv
    {
        public readonly string Place;
        public int Merged, InPlace, Swapped, Left;
        public readonly List<string> Report = new List<string>();
        readonly Dictionary<string, Grp> _grps = new Dictionary<string, Grp>();
        readonly Dictionary<string, (bool lm, float scale)> _opts = new Dictionary<string, (bool, float)>();
        public Transform Out;
        public Conv(string place, Transform output) { Place = place; Out = output; }
        public void Options(string group, bool lightmapped, float lmScale) { _opts[group] = (lightmapped, lmScale); }
        readonly HashSet<string> _solo = new HashSet<string>();
        /// <summary>12.3 polish (POLB): the group's parts become objects of their own the follow camera can fade one by one ("Fade12_&lt;group&gt;_&lt;part&gt;", probe-lit):
        /// a sub-group (a booth, a cart) is one part, loose primitives are gathered by the 2.5 m cell they stand in.</summary>
        public void Solo(string group) { _solo.Add(group); }
        readonly List<string> _soloParts = new List<string>();
        /// <summary>VEN12D (close-camera clutter): every renderer whose name starts with one of the prefixes (a column, its base and its cap) becomes a Fade12_ object of its own, by the 2.5 m cell it stands in, wherever it sits.</summary>
        public void SoloParts(params string[] prefixes) { _soloParts.AddRange(prefixes); }
        string SoloName(Transform t, Transform world, string group)
        {
            Transform c = t, top = null;
            while (c.parent != null && c.parent != world) { top = c; c = c.parent; }
            // c is the group root under world; top is its child the renderer sits under (or the renderer itself)
            if (top != null && top != t && top.childCount > 0) return "Fade12_" + group + "_" + top.name + "_" + top.GetSiblingIndex();
            Vector3 p = t.position;
            return "Fade12_" + group + "_" + Mathf.RoundToInt(p.x / 2.5f) + "_" + Mathf.RoundToInt(p.z / 2.5f);
        }

        static bool Builtin(Mesh m) { return m != null && (m.name == "Cube" || m.name == "Cylinder" || m.name == "Sphere" || m.name == "Plane" || m.name == "Capsule"); }

        Grp G(string group, bool shadows)
        {
            string key = group + (shadows ? "" : "_ns");
            if (_grps.TryGetValue(key, out var g)) return g;
            _opts.TryGetValue(group, out var o);
            g = new Grp(Place, group + (group.StartsWith("Fade12_") ? "" : "12") + (shadows ? "" : "_ns"), Out) { Lightmapped = !_opts.ContainsKey(group) || o.lm, Lm = _opts.ContainsKey(group) ? o.scale : 0.5f, Shadows = shadows };
            _grps[key] = g;
            return g;
        }

        /// <summary>Walks every renderer under <paramref name="world"/>. Builtin primitives with no components above them are merged into a group per top-level child; primitives under a
        /// scripted object (spinning, glowing, fading) keep their GameObject with a rounded shared mesh; custom meshes keep theirs and take the new material; KayKit pieces are left to the caller.</summary>
        public void Run(Transform world, Func<Transform, bool> skipTree = null)
        {
            var all = world.GetComponentsInChildren<MeshRenderer>(true);
            var doomed = new List<GameObject>();
            foreach (var r in all)
            {
                if (r == null) continue;
                if (skipTree != null && skipTree(r.transform)) continue;
                if (r.GetComponent<ParticleSystem>() != null) continue;
                var mf = r.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) continue;
                // KayKit and other prefab instances (the FBX props): handled by the caller
                if (PrefabUtility.IsPartOfPrefabInstance(r.gameObject)) { Left++; continue; }
                var mats = r.sharedMaterials;
                if (mats.Length != 1 || mats[0] == null) { Left++; continue; }
                Material old = mats[0];
                bool lit = old.shader != null && old.shader.name == "Universal Render Pipeline/Lit";
                Mesh mesh = mf.sharedMesh;
                bool box = mesh.name.StartsWith("tb_");
                bool prim = Builtin(mesh) || box;
                string group = GroupOf(r.transform, world);
                if (_soloParts.Count > 0 && _soloParts.Exists(p => r.name.StartsWith(p, StringComparison.Ordinal))) { Vector3 sp = r.transform.position; group = "Fade12_Part_" + Mathf.RoundToInt(sp.x / 2.5f) + "_" + Mathf.RoundToInt(sp.z / 2.5f); if (!_opts.ContainsKey(group)) _opts[group] = (false, 0.3f); }
                else if (_solo.Contains(group)) { group = SoloName(r.transform, world, group); if (!_opts.ContainsKey(group)) _opts[group] = (false, 0.3f); }
                if (!lit) { Left++; continue; }
                bool scripted = HasScript(r.transform, world);
                if (!prim)
                {
                    // custom meshes (string lights, seats, curtains, bulbs): the same mesh with the new material
                    var nm = MapOld(old);
                    if (nm != old) { r.sharedMaterial = nm; Swapped++; }
                    continue;
                }
                if (scripted)
                {
                    InPlaceMesh(r, mf, old);
                    InPlace++;
                    continue;
                }
                var m = MapOld(old);
                bool shadows = r.shadowCastingMode != ShadowCastingMode.Off;
                var grp = G(group, shadows);
                Transform t = r.transform;
                Vector3 s = t.lossyScale;
                if (box)
                {
                    Bounds bb = mesh.bounds;
                    Matrix4x4 xf = Matrix4x4.TRS(t.TransformPoint(bb.center), t.rotation, Vector3.one);
                    grp.Box(m, xf, Vector3.Scale(bb.size, s), BevelFor(Vector3.Scale(bb.size, s)));
                }
                else if (mesh.name == "Cube")
                {
                    var xf = Matrix4x4.TRS(t.position, t.rotation, Vector3.one);
                    grp.Box(m, xf, s, BevelFor(s));
                }
                else if (mesh.name == "Cylinder" || mesh.name == "Capsule")
                {
                    float rad = 0.5f * Mathf.Max(s.x, s.z);
                    int seg = rad < 0.15f ? 10 : rad < 1f ? 16 : 24;
                    grp.Cyl(m, t.position, rad, mesh.name == "Capsule" ? s.y * 2f : s.y * 2f, seg, Mathf.Min(0.03f, rad * 0.3f), t.rotation.eulerAngles, Mathf.Max(0.05f, s.z / Mathf.Max(0.001f, s.x)));
                }
                else if (mesh.name == "Sphere")
                {
                    grp.Ball(m, t.position, s, Mathf.Max(s.x, s.y, s.z) < 0.3f ? 10 : 16, t.rotation.eulerAngles);
                }
                else if (mesh.name == "Plane")
                {
                    var xf = Matrix4x4.TRS(t.position - t.up * 0.03f, t.rotation, Vector3.one);
                    grp.Box(m, xf, new Vector3(10f * s.x, 0.06f, 10f * s.z), 0f);
                }
                Merged++;
                doomed.Add(r.gameObject);
            }
            foreach (var g in doomed) if (g != null) UnityEngine.Object.DestroyImmediate(g);
            foreach (var g in _grps.Values) g.Flush();
            // old empty containers (a group whose children all moved) stay; they hold no renderers
        }

        static float BevelFor(Vector3 size)
        {
            float mn = Mathf.Min(size.x, Mathf.Min(size.y, size.z));
            if (mn < 0.05f) return 0f;
            return Mathf.Min(0.05f, mn * 0.22f);
        }

        static string GroupOf(Transform t, Transform world)
        {
            var c = t;
            while (c.parent != null && c.parent != world) c = c.parent;
            return c.parent == world ? c.name : "World";
        }

        static bool HasScript(Transform t, Transform world)
        {
            for (var c = t; c != null && c != world; c = c.parent)
                foreach (var comp in c.GetComponents<Component>())
                    if (comp != null && !(comp is Transform) && !(comp is MeshFilter) && !(comp is MeshRenderer)) return true;
            return false;
        }

        static void InPlaceMesh(MeshRenderer r, MeshFilter mf, Material old)
        {
            var nm = MapOld(old);
            string n = mf.sharedMesh.name;
            if (n == "Cube") mf.sharedMesh = Unit("box");
            else if (n == "Cylinder") mf.sharedMesh = Unit("cyl");
            else if (n == "Sphere") mf.sharedMesh = Unit("ball");
            r.sharedMaterial = nm;
        }
    }

    static readonly Dictionary<string, Mesh> s_Units = new Dictionary<string, Mesh>();

    /// <summary>The three shared unit meshes (box 1 m, cylinder 1 x 2 m like Unity's, ball 1 m): rounded and smooth, scaled by their GameObject.</summary>
    public static Mesh Unit(string kind)
    {
        if (s_Units.TryGetValue(kind, out var m) && m != null) return m;
        string path = MeshDir + "/v12_unit_" + kind + ".asset";
        var b = new RMB();
        if (kind == "box") b.Box(Vector3.zero, Vector3.one, 0.07f, 0, 2);
        else if (kind == "cyl")
        {
            var prof = new List<Vector2> { new Vector2(0, -1), new Vector2(0.44f, -1), new Vector2(0.5f, -0.96f), new Vector2(0.5f, 0.96f), new Vector2(0.44f, 1), new Vector2(0, 1) };
            b.Lathe(Matrix4x4.identity, prof.ToArray(), 16, 0);
        }
        else
        {
            var prof = new Vector2[9];
            for (int i = 0; i <= 8; i++) { float a = -Mathf.PI / 2f + Mathf.PI * i / 8f; prof[i] = new Vector2(Mathf.Cos(a) * 0.5f, Mathf.Sin(a) * 0.5f); }
            prof[0].x = 0f; prof[8].x = 0f;
            b.Lathe(Matrix4x4.identity, prof, 16, 0);
        }
        var mesh = b.Build("v12_unit_" + kind, false);
        var old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (old != null) { EditorUtility.CopySerialized(mesh, old); mesh = old; } else AssetDatabase.CreateAsset(mesh, path);
        s_Units[kind] = mesh;
        return mesh;
    }

    // ---------- KayKit pieces that stay ----------

    /// <summary>Trees and bushes of the KayKit forest keep their model with angle-weighted smooth normals (Slice12Kit.Smooth, the listed pieces only).</summary>
    public static int SmoothKayKit(Transform world)
    {
        int n = 0;
        foreach (var mf in world.GetComponentsInChildren<MeshFilter>(true))
        {
            if (mf.sharedMesh == null || !PrefabUtility.IsPartOfPrefabInstance(mf.gameObject)) continue;
            var sm = Slice12Kit.Smooth(mf.sharedMesh);
            if (sm != mf.sharedMesh) { mf.sharedMesh = sm; n++; }
        }
        return n;
    }

    // ---------- small parts shared by the three places ----------

    /// <summary>A window for a wall whose face is at local z = 0 facing +z: a rounded frame proud of the wall, a sill, a mullion, glass set back in it.</summary>
    public static Mesh WindowMesh(string name, float ww, float wh, bool shop)
    {
        string path = MeshDir + "/" + name + ".asset";
        var b = new RMB();
        float fw = 0.12f, depth = 0.16f;
        b.Box(new Vector3(0, wh / 2f + fw / 2f, depth / 2f - 0.02f), new Vector3(ww + 2 * fw, fw, depth), 0.035f, 0, 2);
        b.Box(new Vector3(0, -wh / 2f - fw / 2f, depth / 2f - 0.02f), new Vector3(ww + 2 * fw, fw, depth), 0.035f, 0, 2);
        b.Box(new Vector3(-ww / 2f - fw / 2f, 0, depth / 2f - 0.02f), new Vector3(fw, wh, depth), 0.035f, 0, 2);
        b.Box(new Vector3(ww / 2f + fw / 2f, 0, depth / 2f - 0.02f), new Vector3(fw, wh, depth), 0.035f, 0, 2);
        b.Box(new Vector3(0, -wh / 2f - fw - 0.04f, 0.12f), new Vector3(ww + 2 * fw + 0.16f, 0.08f, 0.26f), 0.03f, 0, 2);
        b.Box(new Vector3(0, 0, 0.05f), new Vector3(0.06f, wh, 0.06f), 0.02f, 0, 2);
        if (!shop) b.Box(new Vector3(0, wh * 0.18f, 0.05f), new Vector3(ww, 0.05f, 0.06f), 0.02f, 0, 2);
        b.Box(new Vector3(0, 0, 0.015f), new Vector3(ww, wh, 0.02f), 0f, 1, 0);
        Verts += b.VertexCount;
        return Save(b, name, true);
    }

    public static Mesh Save(RMB b, string name, bool lightmapUV)
    {
        string path = MeshDir + "/" + name + ".asset";
        var mesh = b.Build(name, lightmapUV);
        var old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (old != null) { EditorUtility.CopySerialized(mesh, old); EditorUtility.SetDirty(old); return old; }
        AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }

    /// <summary>An instance of a shared mesh (frame material 0, glass material 1), lightmapped, at a local position of <paramref name="parent"/>, facing along local +z of the parent turned by <paramref name="yaw"/>.</summary>
    public static GameObject Inst(string name, Transform parent, Mesh mesh, Vector3 pos, float yaw, Material frame, Material glass, float lmScale = 0.25f, bool lightmapped = true)
    {
        var g = Slice12Kit.Object3D(name, parent, mesh, new[] { frame, glass }, lightmapped, true, lmScale);
        g.transform.position = pos; g.transform.rotation = Quaternion.Euler(0, yaw, 0);
        return g;
    }

    /// <summary>Sign lettering (TextMeshPro, Lilita One, the town's bold sign material) at a world position and yaw, facing -z by default. The position goes in before the RectTransform exists.</summary>
    public static GameObject SignText(Transform parent, string text, Vector3 worldPos, float yaw, Vector2 size, Color ink)
    {
        Vector3 local = parent.InverseTransformPoint(worldPos);
        var go = ShopSign.Text(parent, text, local, size, ink, yaw);
        var rt = go.GetComponent<RectTransform>();
        rt.localPosition = local; rt.anchoredPosition3D = local; rt.localRotation = Quaternion.Euler(0f, yaw, 0f);
        var tmp = go.GetComponent<TMPro.TextMeshPro>();
        if (tmp != null)
        {
            var font = AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>("Assets/World/Art12/Town12/Fonts/LilitaOne SDF.asset");
            var mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/World/Art12/Town12/t12_sign_bold.mat");
            if (font != null)
            {
                tmp.font = font; tmp.fontStyle = TMPro.FontStyles.Normal;
                if (mat != null) tmp.fontSharedMaterial = mat;
                tmp.characterSpacing = 0f;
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
        }
        return go;
    }

    // ---------- sky, light, post, probes, bake ----------

    public static Material Sky(string name, Cubemap cube, float exposure, float rotation, Color tint)
    {
        string path = MatDir + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        var sh = Shader.Find("Skybox/Cubemap");
        if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); }
        m.shader = sh;
        m.SetTexture("_Tex", cube);
        m.SetFloat("_Exposure", exposure);
        m.SetFloat("_Rotation", rotation);
        m.SetColor("_Tint", new Color(tint.r * 0.5f, tint.g * 0.5f, tint.b * 0.5f, 0.5f));
        EditorUtility.SetDirty(m);
        return m;
    }

    public static Cubemap HdriCube(string file)
    {
        var c = AssetDatabase.LoadAssetAtPath<Cubemap>(file);
        if (c == null) throw new Exception("missing HDRI cubemap " + file);
        return c;
    }

    public static Light Dir(string name, Transform parent, Color c, float intensity, Vector3 euler, float shadowStrength)
    {
        var g = new GameObject(name); g.transform.SetParent(parent, false);
        g.transform.rotation = Quaternion.Euler(euler);
        var l = g.AddComponent<Light>();
        l.type = LightType.Directional; l.color = c; l.intensity = intensity;
        l.shadows = LightShadows.Soft; l.shadowStrength = shadowStrength;
        l.shadowBias = 0.05f; l.shadowNormalBias = 0.4f;
        l.lightmapBakeType = LightmapBakeType.Mixed;
        l.bounceIntensity = 1f;
        var data = g.GetComponent<UniversalAdditionalLightData>();
        if (data == null) data = g.AddComponent<UniversalAdditionalLightData>();
        data.softShadowQuality = SoftShadowQuality.High;
        return l;
    }

    public static Light Point(Transform parent, Vector3 p, Color c, float intensity, float range, string name = "Lamp")
    {
        var g = new GameObject(name); g.transform.SetParent(parent, false); g.transform.position = p;
        var l = g.AddComponent<Light>();
        l.type = LightType.Point; l.color = c; l.intensity = intensity; l.range = range;
        l.lightmapBakeType = LightmapBakeType.Baked;
        l.shadows = LightShadows.Soft; l.shadowRadius = 0.12f;
        l.bounceIntensity = 1f;
        return l;
    }

    public static Light Spot(Transform parent, Vector3 p, Vector3 euler, Color c, float intensity, float range, float angle, string name = "Spot")
    {
        var g = new GameObject(name); g.transform.SetParent(parent, false); g.transform.position = p; g.transform.rotation = Quaternion.Euler(euler);
        var l = g.AddComponent<Light>();
        l.type = LightType.Spot; l.color = c; l.intensity = intensity; l.range = range; l.spotAngle = angle; l.innerSpotAngle = angle * 0.6f;
        l.lightmapBakeType = LightmapBakeType.Baked;
        l.shadows = LightShadows.Soft; l.shadowRadius = 0.1f;
        l.bounceIntensity = 1f;
        return l;
    }

    public static VolumeProfile Profile(string name, float exposure, float contrast, float sat, float wbTemp, float wbTint, Vector4 shadows, Vector4 highlights, float bloomThr, float bloomInt, float vignette, Color? filter = null)
    {
        string path = SetDir + "/" + name + ".asset";
        AssetDatabase.DeleteAsset(path);
        var p = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(p, path);
        var tone = p.Add<Tonemapping>(); tone.mode.Override(TonemappingMode.ACES);
        var bloom = p.Add<Bloom>();
        bloom.threshold.Override(bloomThr); bloom.intensity.Override(bloomInt); bloom.scatter.Override(0.68f);
        bloom.tint.Override(new Color(1f, 0.9f, 0.84f)); bloom.highQualityFiltering.Override(false);
        var grade = p.Add<ColorAdjustments>();
        grade.postExposure.Override(exposure); grade.contrast.Override(contrast); grade.saturation.Override(sat);
        if (filter.HasValue) grade.colorFilter.Override(filter.Value);
        var wb = p.Add<WhiteBalance>(); wb.temperature.Override(wbTemp); wb.tint.Override(wbTint);
        var smh = p.Add<ShadowsMidtonesHighlights>();
        smh.shadows.Override(shadows); smh.highlights.Override(highlights);
        var vig = p.Add<Vignette>(); vig.intensity.Override(vignette); vig.smoothness.Override(0.45f);
        foreach (var c in p.components) AssetDatabase.AddObjectToAsset(c, p);
        EditorUtility.SetDirty(p);
        return p;
    }

    public sealed class Rig { public Light sun; public ReflectionProbe probe; public Volume post; public Transform lights; public V12bLighting comp; }

    /// <summary>The scene's lighting for one time of day: removes the old "Sun", adds the Mixed sun, the HDRI sky (ambient and reflections from it), linear fog, a light probe grid, one
    /// reflection probe and the scene's post volume (its profile swapped for the new one).</summary>
    public static Rig MakeLighting(Color sunColor, float sunIntensity, Vector3 sunEuler, float shadowStrength, Material sky, Color fog, float fogStart, float fogEnd,
        VolumeProfile profile, Bounds probeArea, Vector3 reflectAt, Vector3 reflectSize)
    {
        var rig = new Rig();
        foreach (var g in SceneManager.GetActiveScene().GetRootGameObjects()) if (g.name == "Sun") UnityEngine.Object.DestroyImmediate(g);
        rig.lights = new GameObject("Lighting12").transform;
        rig.sun = Dir("Sun12", rig.lights, sunColor, sunIntensity, sunEuler, shadowStrength);

        var lpg = new GameObject("LightProbes12").AddComponent<LightProbeGroup>();
        lpg.transform.SetParent(rig.lights, false);
        var pts = new List<Vector3>();
        for (float x = probeArea.min.x; x <= probeArea.max.x + 0.01f; x += 2f)
            for (float z = probeArea.min.z; z <= probeArea.max.z + 0.01f; z += 2f)
                foreach (float y in new[] { 0.4f, 1.4f, 2.8f }) pts.Add(new Vector3(x, y, z));
        lpg.probePositions = pts.ToArray();

        var rp = new GameObject("ReflectionProbe12").AddComponent<ReflectionProbe>();
        rp.transform.SetParent(rig.lights, false);
        rp.transform.position = reflectAt;
        rp.mode = ReflectionProbeMode.Baked; rp.size = reflectSize; rp.resolution = 128; rp.hdr = true; rp.boxProjection = false; rp.importance = 1;
        rig.probe = rp;

        foreach (var v in UnityEngine.Object.FindObjectsByType<Volume>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (v.isGlobal) rig.post = v;
        if (rig.post == null) { rig.post = new GameObject("Post Volume").AddComponent<Volume>(); rig.post.isGlobal = true; }
        rig.post.sharedProfile = profile;

        RenderSettings.skybox = sky;
        RenderSettings.ambientMode = AmbientMode.Skybox;
        RenderSettings.ambientIntensity = 1f;
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
        RenderSettings.defaultReflectionResolution = 128;
        RenderSettings.reflectionIntensity = 1f;
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogColor = fog; RenderSettings.fogStartDistance = fogStart; RenderSettings.fogEndDistance = fogEnd;
        RenderSettings.sun = rig.sun;
        var cam = Camera.main;
        if (cam != null) { cam.clearFlags = CameraClearFlags.Skybox; cam.farClipPlane = 260f; }

        var comp = new GameObject("Venue12").AddComponent<V12bLighting>();
        comp.probe = rp; comp.sun = rig.sun; comp.materials = Sets.ToArray();
        rig.comp = comp;
        return rig;
    }

    public static LightingSettings Settings(string place, float texelsPerMetre = 6f, int maxSize = 1024)
    {
        string path = SetDir + "/" + place + ".lighting";
        var s = AssetDatabase.LoadAssetAtPath<LightingSettings>(path);
        if (s == null) { s = new LightingSettings { name = place }; AssetDatabase.CreateAsset(s, path); }
        s.bakedGI = true; s.realtimeGI = false;
        s.mixedBakeMode = MixedLightingMode.IndirectOnly;
        s.lightmapper = Arg("-cpuBake") != null ? LightingSettings.Lightmapper.ProgressiveCPU : LightingSettings.Lightmapper.ProgressiveGPU;
        s.lightmapResolution = float.Parse(Arg("-lmRes") ?? texelsPerMetre.ToString(System.Globalization.CultureInfo.InvariantCulture), System.Globalization.CultureInfo.InvariantCulture);
        s.lightmapPadding = 4;
        s.lightmapMaxSize = maxSize;
        s.directionalityMode = LightmapsMode.NonDirectional;
        s.lightmapCompression = LightmapCompression.NormalQuality;
        s.ao = true; s.aoMaxDistance = 1.6f; s.aoExponentIndirect = 1.4f; s.aoExponentDirect = 0f;
        s.maxBounces = 3;
        s.directSampleCount = 32; s.indirectSampleCount = int.Parse(Arg("-lmSamples") ?? "256"); s.environmentSampleCount = 256;
        s.filteringMode = LightingSettings.FilterMode.Auto;
        EditorUtility.SetDirty(s);
        return s;
    }

    public static void Bake(Rig rig, string place, Scene scene, string scenePath)
    {
        Lightmapping.lightingSettings = Settings(place);
        var t0 = DateTime.Now;
        // the scene must be saved before a bake (the lighting data lands beside it)
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, scenePath);
        if (!Lightmapping.Bake()) throw new Exception("bake failed");
        Debug.Log("WT_V12B " + place + " bake " + (DateTime.Now - t0).TotalSeconds.ToString("0") + " s, lightmaps " + LightmapSettings.lightmaps.Length
            + ", probes " + (LightmapSettings.lightProbes != null ? LightmapSettings.lightProbes.count : 0));
    }


    /// <summary>
    /// The meshes of this kit (Art12/Venues/Meshes) the way the town's are: non-readable, mesh compression (Low for the wide ones, Medium for the rest), tangents dropped on a mesh
    /// that no renderer draws with a normal-mapped material (the plain, lit-window and emissive ones). Run after the bake, in the open scene. Logs WT_V12B_MESHES.
    /// </summary>
    public static void FinishMeshes()
    {
        var needTangents = new HashSet<Mesh>();
        var seen = new HashSet<Mesh>();
        foreach (var r in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var mf = r.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) continue;
            seen.Add(mf.sharedMesh);
            foreach (var m in r.sharedMaterials) if (m != null && m.HasProperty("_BumpMap") && m.GetTexture("_BumpMap") != null) needTangents.Add(mf.sharedMesh);
        }
        int n = 0, low = 0, plain = 0; long bytes = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:Mesh", new[] { MeshDir }))
        {
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(AssetDatabase.GUIDToAssetPath(guid));
            if (mesh == null) continue;
            if (!mesh.isReadable) continue;   // 12.3 polish (POLB): already finished (another venue's, or not rebuilt): re-compressing it again only drifts its numbers
            if (seen.Contains(mesh) && !needTangents.Contains(mesh) && mesh.tangents.Length > 0) { mesh.tangents = null; plain++; }
            var so = new SerializedObject(mesh);
            so.FindProperty("m_IsReadable").boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();
            bool wide = mesh.bounds.size.x > 60f || mesh.bounds.size.z > 60f;
            MeshUtility.SetMeshCompression(mesh, wide ? ModelImporterMeshCompression.Low : ModelImporterMeshCompression.Medium);
            if (wide) low++;
            EditorUtility.SetDirty(mesh);
            bytes += UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(mesh);
            n++;
        }
        AssetDatabase.SaveAssets();
        Debug.Log("WT_V12B_MESHES nonreadable=" + n + " compressed_low=" + low + " compressed_medium=" + (n - low) + " tangents_dropped=" + plain + " runtime_mb=" + (bytes / 1048576f).ToString("0.0"));
    }

    public static void SaveScene(Scene scene, string path)
    {
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene, path)) throw new Exception("could not save " + path);
        if (File.ReadAllText(path).Contains("--- !u!115 ")) throw new Exception(path + " has an embedded MonoScript");
    }

    // ---------- contact shadows ----------

    public static void Blobs(Material blob)
    {
        var b = new RMB(); b.Quad(Vector3.zero, 1f);
        var quad = Save(b, "v12_blob_quad", false);
        void Blob(string root, float size)
        {
            GameObject owner = null;
            foreach (var g in SceneManager.GetActiveScene().GetRootGameObjects()) if (g.name == root) owner = g;
            if (owner == null) return;
            var s = new GameObject("ContactShadow12");
            s.transform.SetParent(owner.transform, false);
            s.transform.localPosition = new Vector3(0, 0.018f, 0);
            s.transform.localScale = new Vector3(size, 1f, size);
            s.AddComponent<MeshFilter>().sharedMesh = quad;
            var r = s.AddComponent<MeshRenderer>();
            r.sharedMaterial = blob;
            r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }
        Blob("Player", 1.15f); Blob("Riff", 1.3f);
        for (int i = 1; i <= 3; i++) Blob("Crew_" + i, 1.15f);
    }

    public static Material BlobMaterial() { return AssetDatabase.LoadAssetAtPath<Material>(Slice12Kit.MatDir + "/s12_contact_shadow.mat"); }

    // ---------- editor stills ----------

    public static void Shots(string scenePath, string tag, string outDir, (string name, Vector3 target)[] views, (string name, Vector3 pos, Vector3 euler, float fov)[] free)
    {
        Directory.CreateDirectory(outDir);
        EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        var cam = Camera.main;
        var follow = cam.GetComponent<FollowCamera>();
        int w = int.Parse(Arg("-previewW") ?? "1280"), h = w * 9 / 16;
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 2 };
        var idle = WorldArtBuilder.KayClip("Idle_A");
        foreach (var a in UnityEngine.Object.FindObjectsByType<Animator>(FindObjectsSortMode.None)) if (a.avatar != null && a.avatar.isHuman) idle.SampleAnimation(a.gameObject, 0.4f);
        Vector3 off = follow != null ? follow.offset : new Vector3(0, 6.6f, -11.4f);
        Quaternion look = follow != null ? follow.FollowRotation : Quaternion.LookRotation(-off, Vector3.up);
        string only = Arg("-previewShots");
        void Shot(string name, Vector3 pos, Quaternion rot, float fov)
        {
            if (only != null && !only.Split(',').Any(n => name.StartsWith(n))) return;
            cam.transform.SetPositionAndRotation(pos, rot);
            cam.fieldOfView = fov; cam.targetTexture = rt; cam.Render();
            RenderTexture.active = rt;
            var t = new Texture2D(w, h, TextureFormat.RGB24, false);
            t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply();
            File.WriteAllBytes(Path.Combine(outDir, "v12_" + tag + "_" + name + ".png"), t.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(t);
            RenderTexture.active = null; cam.targetTexture = null;
        }
        float fovGame = follow != null && cam.fieldOfView > 1f ? cam.fieldOfView : 44f;
        foreach (var v in views) Shot(v.name, v.target + off, look, fovGame);
        foreach (var f in free) Shot(f.name, f.pos, Quaternion.Euler(f.euler), f.fov);
    }

    /// <summary>The scratch web build with this venue: GraphicsSettings keeps plain lightmaps (already set in the project; also set here for safety).</summary>
    public static void BuildScratch()
    {
        string outDir = Arg("-buildOut");
        if (string.IsNullOrEmpty(outDir) || !Path.GetFullPath(outDir).Replace('\\', '/').StartsWith("D:/repos/scratchbuild", StringComparison.OrdinalIgnoreCase))
        {
            Debug.LogError("BuildScratch: -buildOut must be inside D:/repos/scratchbuild");
            EditorApplication.Exit(1);
            return;
        }
        BuildWeb.BuildWorld();
    }
}
