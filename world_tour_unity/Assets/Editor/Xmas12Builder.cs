// Stage 12X.1 (XMASART): builds the Christmas town overlay, the additive scene Assets/World/Season/Christmas/Hub12_Xmas.unity (root Xmas12Root, component
// Xmas12Overlay). Editor only. One batch method: Xmas12Builder.BuildAll (-executeMethod, with a GPU; no bake: the overlay has no lightmaps of its own, it is lit
// by the hub's light probes and its sun, and its lights are emissive). Hub12 and Town12_Preview are only READ (opened additively, never saved): positions of
// doors, lamps, benches, awnings and trees come from the scene itself, so nothing here moves if the town is rebuilt.
// Everything is our own geometry built in code (rounded boxes and lathes from Slice12Kit.RMB, plus a few hand-made meshes); the only outside things are the
// town's own textures (Art12/Textures, already in ASSETS.md) and the sign font (Lilita One, OFL, already in ASSETS.md).
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using WorldTour.World;

public static class Xmas12Builder
{
    public const string Dir = "Assets/World/Season/Christmas", MatDir = Dir + "/Materials", MeshDir = Dir + "/Meshes", FadeDir = Dir + "/Fade", ScenePath = Dir + "/Hub12_Xmas.unity",
        BankPath = Dir + "/Xmas12FadeBank.asset", HubPath = "Assets/World/Scenes/Hub12.unity";
    const string PipelinePath = "Assets/World/Settings/UniversalRP_3D.asset";
    const string FontPath = "Assets/World/Art12/Town12/Fonts/LilitaOne SDF.asset", SignMatPath = "Assets/World/Art12/Town12/t12_sign_bold.mat";
    const float Kerb = 0.15f, RowZ = 21.5f;

    public static void BuildAll() { Run("Xmas12Builder.BuildAll", Build); }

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
            Debug.Log("XMAS12 " + label + ": done");
        }
        catch (Exception e) { Debug.LogError("XMAS12 " + label + " failed: " + e); code = 1; }
        finally
        {
            QualitySettings.renderPipeline = oldQ; QualitySettings.antiAliasing = oldAA; GraphicsSettings.defaultRenderPipeline = oldG;
            File.WriteAllBytes(quality, qb); File.WriteAllBytes(graphics, gb);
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

    // ---------- small helpers ----------
    static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }
    static Vector2 V2(float x, float y) { return new Vector2(x, y); }
    static System.Random s_Rng = new System.Random(1225);
    static float Rn(float a, float b) { return a + (float)s_Rng.NextDouble() * (b - a); }
    static float Hash(float x, float z) { float s = Mathf.Sin(x * 12.9898f + z * 78.233f) * 43758.5453f; return s - Mathf.Floor(s); }
    static float Nz(Vector3 p) { return 0.25f * (Mathf.Sin(p.x * 3.1f + p.z * 2.3f) + Mathf.Sin(p.z * 4.7f - p.x * 1.9f + p.y * 3f)); }
    static Vector2[] Cyl(float r, float h, float y0 = 0f) { return new[] { V2(0, y0), V2(r, y0), V2(r, y0), V2(r, y0 + h), V2(r, y0 + h), V2(0, y0 + h) }; }
    static Vector2[] Torus(float R, float a, int n = 8) { var l = new List<Vector2>(); for (int i = 0; i <= n; i++) { float t = i * Mathf.PI * 2f / n; l.Add(V2(R + a * Mathf.Cos(t), a * Mathf.Sin(t))); } return l.ToArray(); }

    static void Rod(Slice12Kit.RMB r, Vector3 a, Vector3 b, float th, float rad = 0f)
    {
        Vector3 d = b - a; float len = d.magnitude; if (len < 1e-4f) return;
        r.Box(Matrix4x4.TRS((a + b) * 0.5f, Quaternion.LookRotation(d / len, Mathf.Abs(d.y / len) > 0.95f ? Vector3.forward : Vector3.up), Vector3.one), V(th, th, len + th * 0.5f), rad, 0, rad > 0f ? 1 : 0);
    }

    /// <summary>Hand-made triangles (flat or smooth), for fronds, stars and the snow skins.</summary>
    sealed class RawMB
    {
        public readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); public readonly List<Vector2> uv = new List<Vector2>(); public readonly List<int> t = new List<int>();
        public int Count { get { return v.Count; } }
        public void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 away)
        {
            Vector3 fn = Vector3.Cross(b - a, c - a); if (fn.sqrMagnitude < 1e-14f) return; fn.Normalize();
            if (Vector3.Dot(fn, (a + b + c) / 3f - away) < 0f) { var s = b; b = c; c = s; fn = -fn; }
            int i = v.Count; v.Add(a); v.Add(b); v.Add(c); n.Add(fn); n.Add(fn); n.Add(fn);
            uv.Add(V2(a.x * 0.5f, a.z * 0.5f)); uv.Add(V2(b.x * 0.5f, b.z * 0.5f)); uv.Add(V2(c.x * 0.5f, c.z * 0.5f)); t.Add(i); t.Add(i + 1); t.Add(i + 2);
        }
        public void TriN(Vector3 a, Vector3 b, Vector3 c, Vector3 na, Vector3 nb, Vector3 nc)
        {
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), na + nb + nc) < 0f) { var s = b; b = c; c = s; s = nb; nb = nc; nc = s; }
            int i = v.Count; v.Add(a); v.Add(b); v.Add(c); n.Add(na); n.Add(nb); n.Add(nc);
            uv.Add(V2(a.x * 0.5f, a.z * 0.5f)); uv.Add(V2(b.x * 0.5f, b.z * 0.5f)); uv.Add(V2(c.x * 0.5f, c.z * 0.5f)); t.Add(i); t.Add(i + 1); t.Add(i + 2);
        }
        public int Add(Vector3 p, Vector3 nrm) { v.Add(p); n.Add(nrm); uv.Add(V2(p.x * 0.5f, p.z * 0.5f)); return v.Count - 1; }
        public void Idx(int a, int b, int c) { t.Add(a); t.Add(b); t.Add(c); }
        public Mesh Build(string name)
        {
            var m = new Mesh { name = name };
            if (v.Count > 65000) m.indexFormat = IndexFormat.UInt32;
            m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(t, 0);
            m.RecalculateBounds(); m.RecalculateTangents();
            return m;
        }
    }

    /// <summary>A set of meshes, one per material, that becomes ONE object with ONE renderer (a sub-mesh per material), saved under Christmas/Meshes.</summary>
    sealed class Bld
    {
        readonly Dictionary<Material, Slice12Kit.RMB> _r = new Dictionary<Material, Slice12Kit.RMB>();
        readonly Dictionary<Material, RawMB> _w = new Dictionary<Material, RawMB>();
        readonly List<Material> _order = new List<Material>();
        public Slice12Kit.RMB this[Material m] { get { if (!_r.TryGetValue(m, out var r)) { r = new Slice12Kit.RMB(); _r[m] = r; if (!_order.Contains(m)) _order.Add(m); } return r; } }
        public RawMB Raw(Material m) { if (!_w.TryGetValue(m, out var r)) { r = new RawMB(); _w[m] = r; if (!_order.Contains(m)) _order.Add(m); } return r; }
        public int Verts { get { int k = 0; foreach (var r in _r.Values) k += r.VertexCount; foreach (var w in _w.Values) k += w.Count; return k; } }
        public GameObject Make(string objName, Transform parent, bool shadows)
        {
            var mats = new List<Material>(); var parts = new List<Mesh>();
            foreach (var m in _order)
            {
                if (_r.TryGetValue(m, out var b) && b.VertexCount > 0) { mats.Add(m); parts.Add(b.Build(objName + "_a" + mats.Count, false)); }
                if (_w.TryGetValue(m, out var w) && w.Count > 0) { mats.Add(m); parts.Add(w.Build(objName + "_b" + mats.Count)); }
            }
            if (parts.Count == 0) return null;
            var mesh = new Mesh { name = "xm_" + objName };
            int vc = 0; foreach (var p in parts) vc += p.vertexCount;
            if (vc > 65000) mesh.indexFormat = IndexFormat.UInt32;
            var ci = new CombineInstance[parts.Count];
            for (int i = 0; i < parts.Count; i++) ci[i] = new CombineInstance { mesh = parts[i], transform = Matrix4x4.identity };
            mesh.CombineMeshes(ci, false, false, false);
            foreach (var p in parts) UnityEngine.Object.DestroyImmediate(p);
            mesh.RecalculateBounds();
            var saved = Slice12Kit.SaveMeshTo(mesh, MeshDir, mesh.name);
            var go = new GameObject(objName);
            if (parent != null) go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = saved;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterials = mats.ToArray();
            mr.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            mr.receiveShadows = true;
            mr.lightProbeUsage = LightProbeUsage.BlendProbes;
            s_Verts += vc; s_Renderers++;
            return go;
        }
    }
    static int s_Verts, s_Renderers;

    // ---------- materials ----------
    static Material NewMat(string name, string shader)
    {
        string path = MatDir + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find(shader)); AssetDatabase.CreateAsset(m, path); }
        else m.shader = Shader.Find(shader);
        m.shaderKeywords = new string[0];
        return m;
    }

    static void SetEmission(Material m, Color? e)
    {
        if (e.HasValue) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", e.Value); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive; }
        else { m.DisableKeyword("_EMISSION"); m.SetColor("_EmissionColor", Color.black); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack; }
    }

    static Material Plain(string name, string hex, float smooth, float metal = 0f, Color? emission = null)
    {
        var m = NewMat(name, "Universal Render Pipeline/Lit");
        m.SetFloat("_WorkflowMode", 1f);
        m.SetColor("_BaseColor", Slice12Kit.Hex(hex)); m.SetTexture("_BaseMap", null);
        m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", metal);
        m.SetFloat("_Surface", 0f); m.SetFloat("_ZWrite", 1f); m.SetFloat("_SrcBlend", (float)BlendMode.One); m.SetFloat("_DstBlend", (float)BlendMode.Zero);
        m.renderQueue = -1; m.SetOverrideTag("RenderType", "Opaque"); m.SetShaderPassEnabled("ShadowCaster", true);
        SetEmission(m, emission);
        m.enableInstancing = true;
        EditorUtility.SetDirty(m);
        return m;
    }

    /// <summary>A textured material from the town's own textures (albedo + normal + mask), tinted: snowy grass, snowy roofs.</summary>
    static Material Snowy(string name, string tex, string hex, float tile, float normalScale, float smooth, bool albedo = false)
    {
        var m = NewMat(name, "Universal Render Pipeline/Lit");
        m.SetFloat("_WorkflowMode", 1f);
        m.SetTexture("_BaseMap", albedo ? Slice12Kit.Tex(tex + "_albedo") : null); m.SetColor("_BaseColor", Slice12Kit.Hex(hex));
        m.SetTextureScale("_BaseMap", new Vector2(1f / tile, 1f / tile));
        m.SetTexture("_BumpMap", Slice12Kit.Tex(tex + "_normal")); m.SetFloat("_BumpScale", normalScale); m.EnableKeyword("_NORMALMAP");
        var mask = Slice12Kit.Tex(tex + "_mask");
        m.SetTexture("_MetallicGlossMap", mask); m.SetFloat("_SmoothnessTextureChannel", 0f); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", 0f); m.EnableKeyword("_METALLICSPECGLOSSMAP");
        m.SetTexture("_OcclusionMap", mask); m.SetFloat("_OcclusionStrength", 0.6f); m.EnableKeyword("_OCCLUSIONMAP");
        SetEmission(m, null);
        m.enableInstancing = true;
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material FastOf(Material src)
    {
        Folder(MatDir + "/Fast");
        string path = MatDir + "/Fast/" + src.name + "_fast.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(src); AssetDatabase.CreateAsset(m, path); } else m.CopyPropertiesFromMaterial(src);
        m.name = src.name + "_fast"; m.shaderKeywords = src.shaderKeywords;
        m.SetTexture("_BumpMap", null); m.DisableKeyword("_NORMALMAP"); m.SetTexture("_MetallicGlossMap", null); m.DisableKeyword("_METALLICSPECGLOSSMAP");
        m.SetTexture("_OcclusionMap", null); m.DisableKeyword("_OCCLUSIONMAP"); m.SetFloat("_Smoothness", 0.2f);
        m.SetFloat("_SpecularHighlights", 0f); m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF"); m.SetFloat("_EnvironmentReflections", 0f); m.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
        m.globalIlluminationFlags = src.globalIlluminationFlags;
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material mSnow, mTreeDark, mTreeMid, mTreeLight, mTreeFrost, mTrunk, mRed, mGold, mSilver, mBlue, mPurple, mGreenWrap, mWhiteWrap, mWreath, mGarland, mBerry, mCandle, mIronD,
        mBanner, mWoodW, mCoal, mCarrot, mStarGlow, mFlame, mLightA, mLightB, mLightC, mWarm, mWarm2, mFelt, mCocoaWood, mIceEdge, mBrownCloth, mGlowGold;

    static void MakeMaterials()
    {
        Folder(MatDir);
        mSnow = Plain("xm_snow", "#f6f9ff", 0.42f);
        mTreeDark = Plain("xm_tree_dark", "#1b4f35", 0.28f); mTreeMid = Plain("xm_tree_mid", "#28663f", 0.28f); mTreeLight = Plain("xm_tree_light", "#3c8453", 0.3f);
        mTreeFrost = Plain("xm_tree_frost", "#d4e6de", 0.4f);
        mTrunk = Plain("xm_trunk", "#5b402c", 0.25f);
        mRed = Plain("xm_red", "#c3252c", 0.62f); mGold = Plain("xm_gold", "#e4b13a", 0.9f, 0.75f); mSilver = Plain("xm_silver", "#cfd7e1", 0.92f, 0.8f);
        mBlue = Plain("xm_blue", "#2c62c6", 0.75f, 0.35f); mPurple = Plain("xm_purple", "#7a49c0", 0.7f, 0.3f);
        mGreenWrap = Plain("xm_wrap_green", "#2e9159", 0.55f); mWhiteWrap = Plain("xm_wrap_white", "#f5f1ea", 0.5f);
        mWreath = Plain("xm_wreath", "#1f6b3c", 0.25f); mGarland = Plain("xm_garland", "#246d3d", 0.25f); mBerry = Plain("xm_berry", "#d8222b", 0.7f);
        mCandle = Plain("xm_candle", "#f6efe0", 0.5f); mIronD = Plain("xm_iron", "#26292e", 0.6f, 0.2f);
        mBanner = Plain("xm_banner", "#b4222b", 0.4f); mWoodW = Plain("xm_wood", "#8b5b3a", 0.3f);
        mCoal = Plain("xm_coal", "#202226", 0.4f); mCarrot = Plain("xm_carrot", "#f08a2a", 0.4f);
        mFelt = Plain("xm_felt", "#b21f27", 0.2f); mCocoaWood = Plain("xm_cocoa_wood", "#7a4b2e", 0.3f); mBrownCloth = Plain("xm_brown", "#6a4733", 0.25f);
        mIceEdge = Plain("xm_ice_edge", "#e6f3fa", 0.8f);
        // lights: three tree groups (twinkle) and two string groups (steady glow); the colour here is the full-night glow, Xmas12Twinkle dims it by day
        mStarGlow = Plain("xm_star", "#ffe39a", 0.6f, 0f, new Color(5f, 3.8f, 1.4f));
        mFlame = Plain("xm_flame", "#ffd27a", 0.4f, 0f, new Color(8f, 4.8f, 1.4f));
        mLightA = Plain("xm_light_a", "#ffe2a8", 0.5f, 0f, LightA);
        mLightB = Plain("xm_light_b", "#ff7068", 0.5f, 0f, LightB);
        mLightC = Plain("xm_light_c", "#a8e6ff", 0.5f, 0f, LightC);
        mBaubleRed = Plain("xm_bauble_red", "#d3202b", 0.85f, 0.25f); mBaubleGold = Plain("xm_bauble_gold", "#f0b92e", 0.85f, 0.35f);
        mBaubleSilver = Plain("xm_bauble_silver", "#e3eaf2", 0.88f, 0.35f); mBaubleBlue = Plain("xm_bauble_blue", "#2766dc", 0.85f, 0.25f);
        mBeadGold = Plain("xm_bead_gold", "#f2c14e", 0.8f, 0.3f); mBeadSilver = Plain("xm_bead_silver", "#eef2f8", 0.8f, 0.3f);
        mHalo = NewMat("xm_halo", "Universal Render Pipeline/Unlit");
        mHalo.SetFloat("_Surface", 1f); mHalo.SetFloat("_Blend", 2f); mHalo.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); mHalo.SetFloat("_DstBlend", (float)BlendMode.One);
        mHalo.SetFloat("_ZWrite", 0f); mHalo.SetFloat("_Cull", 2f); mHalo.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); mHalo.renderQueue = 3000; mHalo.SetOverrideTag("RenderType", "Transparent");
        mHalo.SetColor("_BaseColor", new Color(1f, 0.78f, 0.42f, 0.05f)); mHalo.SetTexture("_BaseMap", null); mHalo.SetShaderPassEnabled("ShadowCaster", false);
        EditorUtility.SetDirty(mHalo); s_HaloMats = new[] { mHalo };
        mWarm = Plain("xm_bulb", "#fff0cc", 0.5f, 0f, new Color(5.0f, 3.4f, 1.5f));
        mWarm2 = Plain("xm_bulb_red", "#ffd0a8", 0.5f, 0f, new Color(5.5f, 2.2f, 0.9f));
        mGlowGold = mGold;
    }

    static string[] s_Dummy;

    // =====================================================================================================================================================
    // THE BIG TREE (plaza, the middle of the round brick floor)
    // =====================================================================================================================================================
    static readonly Vector3 TreeC = new Vector3(27f, 0f, 1.5f);
    static readonly (float yB, float yT, float rB)[] Tiers = { (0.86f, 2.45f, 2.3f), (1.86f, 3.41f, 1.98f), (2.84f, 4.32f, 1.67f), (3.73f, 5.13f, 1.35f), (4.52f, 5.78f, 1.04f), (5.26f, 6.37f, 0.74f), (5.93f, 6.85f, 0.43f) };
    const float TopY = 6.85f;   // 12X.1 polish: the tree (with its star) fits the play camera's frame from about 10 m
    static readonly int[] TierLobes = { 11, 10, 9, 8, 7, 6, 5 };
    static readonly float[] TierPh = { 0.4f, 1.9f, 3.1f, 0.9f, 2.4f, 4.0f, 1.2f };

    static float EnvR(float y)
    {
        float r = 0.15f;
        foreach (var t in Tiers) if (y >= t.yB && y <= t.yT + 0.3f) r = Mathf.Max(r, t.rB * (1f - (y - t.yB) / (t.yT - t.yB + 0.5f)));
        return r;
    }

    static Material PaperOf(int i) { Material[] p = { mRed, mGreenWrap, mBlue, mWhiteWrap, mPurple, mSilver }; return p[((i % p.Length) + p.Length) % p.Length]; }

    // ---- 12X.1 polish (XMASTREE): the tree's tiers are smooth, scalloped domes (a drooping rim of rounded lobes, a rounded lip, a tent underneath), not flat fronds ----
    sealed class TierDef { public float yB, yT, rB, droop, ph; public int lobes; }
    static TierDef[] s_T;
    static void MakeTiers()
    {
        var l = new List<TierDef>();
        for (int i = 0; i < Tiers.Length; i++) l.Add(new TierDef { yB = Tiers[i].yB, yT = Tiers[i].yT, rB = Tiers[i].rB, lobes = TierLobes[i], ph = TierPh[i], droop = 0.30f - i * 0.02f });
        for (int i = 0; i < Tiers.Length; i++)   // the upper frill of each tier: a smaller, lighter ruffle that sits on the tier
        {
            float h = Tiers[i].yT - Tiers[i].yB;
            l.Add(new TierDef { yB = Tiers[i].yB + 0.64f * h, yT = Tiers[i].yT + 0.22f, rB = Tiers[i].rB * 0.7f, lobes = TierLobes[i] + 3, ph = TierPh[i] + 1.3f, droop = 0.15f });
        }
        s_T = l.ToArray();
    }

    static Vector3 TierP(TierDef T, float a, float t, float rs = 1f)
    {
        float lobe = Mathf.Pow(0.5f + 0.5f * Mathf.Cos(T.lobes * a + T.ph), 1.5f);
        float rimR = T.rB * (0.9f + 0.15f * lobe) * rs, rimY = T.yB - 0.05f - T.droop * lobe;
        float y = T.yT - (T.yT - rimY) * (0.6f * t + 0.4f * t * t * t) + 0.05f * Mathf.Sin(a * T.lobes * 2f + T.ph) * t;
        float r = rimR * Mathf.Pow(t, 0.92f);
        return TreeC + V(Mathf.Sin(a) * r, y, Mathf.Cos(a) * r);
    }

    static Vector3 TierN(TierDef T, float a, float t)
    {
        float da = 0.012f, dt = 0.02f; float t0 = Mathf.Clamp01(t - dt), t1 = Mathf.Clamp01(t + dt);
        Vector3 dA = TierP(T, a + da, t) - TierP(T, a - da, t), dT = TierP(T, a, t1) - TierP(T, a, t0);
        Vector3 n = Vector3.Cross(dT, dA).normalized;
        return n.y < -0.2f ? -n : n;
    }

    static void TierMesh(RawMB rb, TierDef T)
    {
        int cols = Mathf.Max(48, T.lobes * 6);
        float[] rt = { 0f, 0.1f, 0.22f, 0.36f, 0.5f, 0.64f, 0.77f, 0.88f, 0.96f, 1f }, ru = { 0.08f, 0.22f, 0.45f, 0.72f, 1f };
        int nr = rt.Length + ru.Length;
        var P = new Vector3[nr, cols];
        for (int j = 0; j < cols; j++)
        {
            float a = j * Mathf.PI * 2f / cols;
            Vector3 rim = TierP(T, a, 1f), rad = V(rim.x - TreeC.x, 0f, rim.z - TreeC.z);
            for (int i = 0; i < nr; i++)
            {
                if (i < rt.Length) P[i, j] = TierP(T, a, rt[i]);
                else { float u = ru[i - rt.Length]; Vector3 q = TreeC + rad * (1f - 0.82f * u); q.y = rim.y + 0.07f + 0.4f * u; P[i, j] = q; }
            }
        }
        var id = new int[nr, cols];
        for (int j = 0; j < cols; j++) for (int i = 0; i < nr; i++)
        {
            Vector3 dc = P[i, (j + 1) % cols] - P[i, (j + cols - 1) % cols];
            Vector3 dr = P[Mathf.Min(i + 1, nr - 1), j] - P[Mathf.Max(i - 1, 0), j];
            Vector3 n = i == 0 ? Vector3.up : Vector3.Cross(dr, dc).normalized;
            if (i > 0 && Vector3.Dot(n, P[i, j] - (TreeC + V(0, T.yB + 0.5f, 0))) < 0f && i < rt.Length) n = -n;
            if (i >= rt.Length && n.y > 0.3f) n = -n;
            id[i, j] = rb.Add(P[i, j], n);
        }
        for (int j = 0; j < cols; j++) for (int i = 0; i + 1 < nr; i++)
        {
            int j2 = (j + 1) % cols;
            int a = id[i, j], b = id[i, j2], c = id[i + 1, j2], d = id[i + 1, j];
            AddTri(rb, a, b, c); if (i > 0) AddTri(rb, a, c, d);
        }
    }

    /// <summary>A soft frosting of snow on the outer half of a layer: a thin lumpy skin (smooth normals) that is thick where the noise is high and tapers to a rounded edge, heavier on the lobe tips.</summary>
    static void SnowBand(RawMB rb, TierDef T, int salt)
    {
        int cols = Mathf.Max(48, T.lobes * 6), rows = 9; float t0 = 0.42f;
        var id = new int[rows, cols]; var th = new float[rows, cols]; var ok = new bool[rows, cols];
        for (int j = 0; j < cols; j++)
        {
            float a = j * Mathf.PI * 2f / cols;
            float lobe = 0.5f + 0.5f * Mathf.Cos(T.lobes * a + T.ph);
            for (int i = 0; i < rows; i++)
            {
                float t = Mathf.Lerp(t0, 1f, i / (float)(rows - 1));
                float n = 0.5f + 1.1f * Nz(V(Mathf.Sin(a) * 2f + salt, t * 3f, Mathf.Cos(a) * 2f));
                float m = (0.35f + 0.65f * lobe) * (0.35f + 0.9f * t) + (n - 0.5f) * 0.55f - 0.8f;
                if (m <= 0f) continue;
                th[i, j] = Mathf.Clamp01(m / 0.3f); ok[i, j] = true;
            }
        }
        for (int j = 0; j < cols; j++) for (int i = 0; i < rows; i++)
        {
            if (!ok[i, j]) continue;
            float a = j * Mathf.PI * 2f / cols, t = Mathf.Lerp(t0, 1f, i / (float)(rows - 1));
            Vector3 n = TierN(T, a, t); float r = Mathf.Sqrt(th[i, j]);
            id[i, j] = rb.Add(TierP(T, a, t) + n * (0.015f + 0.075f * r), n);
        }
        for (int j = 0; j < cols; j++) for (int i = 0; i + 1 < rows; i++)
        {
            int j2 = (j + 1) % cols;
            if (!(ok[i, j] && ok[i, j2] && ok[i + 1, j2] && ok[i + 1, j])) continue;
            AddTri(rb, id[i, j], id[i, j2], id[i + 1, j2]); AddTri(rb, id[i, j], id[i + 1, j2], id[i + 1, j]);
        }
    }

    static void AddTri(RawMB rb, int a, int b, int c)
    {
        Vector3 fn = Vector3.Cross(rb.v[b] - rb.v[a], rb.v[c] - rb.v[a]); Vector3 an = rb.n[a] + rb.n[b] + rb.n[c];
        if (fn.sqrMagnitude < 1e-12f) return;
        if (Vector3.Dot(fn, an) >= 0f) rb.Idx(a, b, c); else rb.Idx(a, c, b);
    }

    /// <summary>The radius of the tree's outer surface at a height and a bearing (the widest tier there).</summary>
    static float SurfR(float a, float y)
    {
        float best = 0.2f;
        for (int ti = 0; ti < Tiers.Length; ti++)
        {
            TierDef T = s_T[ti]; Vector3 prev = TierP(T, a, 0f);
            if (y > prev.y) continue;
            for (int k = 1; k <= 18; k++)
            {
                Vector3 p = TierP(T, a, k / 18f);
                if (p.y <= y) { float f = Mathf.InverseLerp(prev.y, p.y, y); float r0 = new Vector2(prev.x - TreeC.x, prev.z - TreeC.z).magnitude, r1 = new Vector2(p.x - TreeC.x, p.z - TreeC.z).magnitude; best = Mathf.Max(best, Mathf.Lerp(r0, r1, f)); break; }
                prev = p;
            }
        }
        return best;
    }

    static int SecOf(float y) { return y < 1.7f ? 0 : y < 2.7f ? 1 : y < 3.7f ? 2 : y < 4.6f ? 3 : y < 5.5f ? 4 : 5; }
    static Material mBaubleRed, mBaubleGold, mBaubleSilver, mBaubleBlue, mBeadGold, mBeadSilver, mHalo;
    static Material[] s_HaloMats;

    static GameObject BuildTree(Transform root, List<Xmas12Twinkle.Light> lights)
    {
        var tree = new GameObject("XmasTree").transform; tree.SetParent(root, false);
        Vector3 C = TreeC;
        var rnd = new System.Random(2512);
        float Rd(float a, float b) { return a + (float)rnd.NextDouble() * (b - a); }
        MakeTiers();

        // body: trunk, the felt skirt with trim, the dark core, and 14 smooth scalloped layers (7 tiers and their frills) in four greens; snow on the lobe tips
        var body = new Bld();
        body[mTrunk].Lathe(C, Cyl(0.3f, 1.4f), 10);
        body[mFelt].Lathe(C, new[] { V2(0, 0.12f), V2(2.2f, 0.12f), V2(2.7f, 0.09f), V2(2.84f, 0.05f), V2(2.8f, 0f) }, 36);
        body[mWhiteWrap].Lathe(C + V(0, 0.1f, 0), Torus(2.74f, 0.05f, 6), 36);
        body[mBeadGold].Lathe(C + V(0, 0.14f, 0), Torus(2.3f, 0.025f, 6), 36);
        var core = new List<Vector2> { V2(0, 0.8f) };
        for (float y = 0.9f; y <= TopY - 0.35f; y += 0.4f) core.Add(V2(EnvR(y) * 0.6f, y));
        core.Add(V2(0, TopY - 0.05f));
        body[mTreeDark].Lathe(C, core.ToArray(), 14);
        Material[] mainMat = { mTreeDark, mTreeMid, mTreeMid, mTreeLight, mTreeMid, mTreeLight, mTreeLight };
        for (int ti = 0; ti < s_T.Length; ti++)
        {
            Material m = ti < 7 ? mainMat[ti] : (ti % 2 == 0 ? mTreeLight : mTreeMid);
            TierMesh(body.Raw(m), s_T[ti]);
        }
        for (int ti = 0; ti < s_T.Length; ti++) SnowBand(body.Raw(mSnow), s_T[ti], ti);   // snow on the upper tips of every layer: a rounded frosting with a ragged edge
        var bodyGo = body.Make("Fade12_XmasTree_Body", tree, true);

        // ornaments: six sections by height, each ONE object "XmasTree_Section_n" holding ONE renderer (baubles, beads, bulbs)
        var sb = new Bld[6]; for (int i = 0; i < 6; i++) sb[i] = new Bld();
        Material[] bauble = { mBaubleRed, mBaubleGold, mBaubleSilver, mBaubleBlue };
        Material[] bulb = { mLightA, mLightA, mLightB, mLightA, mLightC, mLightB };
        int[] cb = { 14, 14, 12, 11, 10, 9, 5 }; int nBaub = 0, nBulb = 0, nBead = 0; int[] perSec = new int[6];
        int bi = 0;
        for (int ti = 0; ti < 7; ti++)
        {
            var T = s_T[ti];
            for (int i = 0; i < cb[ti]; i++)
            {
                float a = (i + Rd(-0.3f, 0.3f)) / cb[ti] * Mathf.PI * 2f; bool rim = i % 3 != 2;
                if (rim) { int kk = Mathf.RoundToInt((a * T.lobes + T.ph) / (Mathf.PI * 2f)); a = (Mathf.PI * 2f * kk - T.ph) / T.lobes; }
                float t = rim ? 1f : Rd(0.74f, 0.9f);
                Vector3 p = TierP(T, a, t), n = TierN(T, a, t);
                float sz = Mathf.Lerp(0.4f, 0.27f, ti / 6f) * Rd(0.92f, 1.08f);
                Vector3 pos = rim ? p + V(0, -0.1f - sz * 0.35f, 0) + V(Mathf.Sin(a), 0, Mathf.Cos(a)) * 0.05f : p + n * (sz * 0.42f);
                Material bm = bauble[bi++ % 4];
                int sec = Mathf.Min(ti, 5);
                sb[sec][bm].Ball(pos, V(sz, sz * 1.05f, sz), 10);
                sb[sec][mBeadGold].Box(Matrix4x4.Translate(pos + V(0, sz * 0.55f, 0)), V(sz * 0.3f, sz * 0.18f, sz * 0.3f), 0f, 0, 0);
                if (rim) Rod(sb[sec][mBeadGold], p + V(0, 0.01f, 0), pos + V(0, sz * 0.5f, 0), 0.012f);
                nBaub++; perSec[sec]++;
            }
            // a string of warm bulbs along the rim and a second one up the tier
            float circ = Mathf.PI * 2f * T.rB; int nl = Mathf.Max(10, Mathf.RoundToInt(circ / 0.36f));
            for (int i = 0; i < nl; i++)
            {
                float a = (i + 0.5f) / nl * Mathf.PI * 2f; Vector3 p = TierP(T, a, 0.97f), n = TierN(T, a, 0.97f);
                sb[Mathf.Min(ti, 5)][bulb[(i + ti) % 6]].Ball(p + n * 0.07f + V(0, -0.04f, 0), Vector3.one * 0.18f, 6); nBulb++;
            }
            if (ti < 5)
            {
                int n2 = Mathf.Max(8, Mathf.RoundToInt(circ * 0.6f / 0.42f));
                for (int i = 0; i < n2; i++)
                {
                    float a = (i + 0.2f * ti) / n2 * Mathf.PI * 2f + 0.5f; float t = 0.58f + 0.05f * Mathf.Sin(a * 3f); Vector3 p = TierP(T, a, t), n = TierN(T, a, t);
                    sb[Mathf.Min(ti, 5)][bulb[(i * 2 + ti) % 6]].Ball(p + n * 0.07f, Vector3.one * 0.17f, 6); nBulb++;
                }
            }
        }
        // one long spiral of gold and silver beads from the skirt to the star (follows the widest surface at each height)
        {
            float yA = 1.1f, yZ = TopY - 0.3f; int steps = 330; float turns = 4.6f;
            for (int i = 0; i <= steps; i++)
            {
                float u = i / (float)steps, y = Mathf.Lerp(yA, yZ, u), a = u * turns * Mathf.PI * 2f;
                float r = SurfR(a, y) + 0.1f;
                Vector3 p = C + V(Mathf.Sin(a) * r, y, Mathf.Cos(a) * r);
                sb[SecOf(y)][(i % 3 == 0) ? mBeadSilver : mBeadGold].Ball(p, Vector3.one * (i % 3 == 0 ? 0.1f : 0.12f), 5); nBead++;
            }
        }
        // the star: ten points, thick and bright, a red bow under it
        {
            var rb = sb[5].Raw(mStarGlow);
            Vector3 sc = C + V(0, TopY + 0.5f, 0);
            var ring = new Vector3[10];
            for (int i = 0; i < 10; i++) { float a = Mathf.PI * 2f * i / 10f; float rr = i % 2 == 0 ? 0.78f : 0.34f; ring[i] = V(Mathf.Sin(a) * rr, Mathf.Cos(a) * rr, 0); }
            for (int i = 0; i < 10; i++)
            {
                Vector3 p0 = sc + ring[i], p1 = sc + ring[(i + 1) % 10], fr = sc + V(0, 0, -0.2f), bk = sc + V(0, 0, 0.2f);
                rb.Tri(fr, p0, p1, sc); rb.Tri(bk, p1, p0, sc);
            }
            sb[5][mRed].Ball(C + V(0, TopY - 0.12f, 0), V(0.5f, 0.28f, 0.28f), 8);
        }
        for (int s = 0; s < 6; s++)
        {
            var sec = new GameObject("XmasTree_Section_" + (s + 1)).transform; sec.SetParent(tree, false); sec.localPosition = Vector3.zero;
            sb[s].Make("Fade12_XmasTree_S" + (s + 1), sec, false);
        }
        // a soft glow round the star: nested, faint, additive shells (they follow the night amount through Xmas12Twinkle, base colour)
        {
            var hb = new Bld(); float[] rad = { 0.55f, 0.7f, 0.9f, 1.15f, 1.45f, 1.85f, 2.35f };
            for (int i = 0; i < rad.Length; i++) hb[mHalo].Ball(C + V(0, TopY + 0.5f, 0), Vector3.one * (rad[i] * 2f), 12);
            hb.Make("XmasTree_Halo", tree, false);
        }
        Debug.Log("XMAS12 tree: baubles=" + nBaub + " bulbs=" + nBulb + " beads=" + nBead + " baublesPerSection=" + string.Join(",", perSec));

        // presents under the skirt (they stand on the felt: nothing taller than 0.7 m, the rim hangs at 0.5 to 0.8 m)
        var pr = new Bld();
        int np = 24;
        for (int i = 0; i < np; i++)
        {
            float a = i / (float)np * Mathf.PI * 2f + Rd(-0.12f, 0.12f), r = (i % 2 == 0) ? Rd(1.0f, 1.6f) : Rd(1.7f, 2.3f);
            float w = Rd(0.4f, 0.8f), h = Rd(0.3f, 0.62f), d = Rd(0.4f, 0.72f), yaw = Rd(0f, 180f);
            Vector3 p = C + V(Mathf.Sin(a) * r, 0.12f + h / 2f, Mathf.Cos(a) * r);
            var m = Matrix4x4.TRS(p, Quaternion.Euler(0, yaw, 0), Vector3.one);
            Material paper = PaperOf(i * 7 + 2), ribbon = (i % 3 == 0) ? mGold : (paper == mRed ? mGold : mRed);
            pr[paper].Box(m, V(w, h, d), 0.02f, 0, 1);
            pr[ribbon].Box(m * Matrix4x4.Translate(V(0, 0.005f, 0)), V(w * 0.16f, h + 0.012f, d + 0.012f), 0f, 0, 0);
            pr[ribbon].Box(m * Matrix4x4.Translate(V(0, 0.005f, 0)), V(w + 0.012f, h + 0.012f, d * 0.16f), 0f, 0, 0);
            Vector3 top = m.MultiplyPoint3x4(V(0, h / 2f + 0.03f, 0));
            pr[ribbon].Ball(top + V(0.08f, 0, 0), V(0.16f, 0.1f, 0.11f), 6); pr[ribbon].Ball(top - V(0.08f, 0, 0), V(0.16f, 0.1f, 0.11f), 6);
        }
        pr.Make("Fade12_XmasTree_Presents", tree, true);

        // a solid trunk for her to walk round (an Obstacle circle: the skirt reaches 2.45 m)
        var blk = new GameObject("XmasTree_Block"); blk.transform.SetParent(tree, false); blk.transform.position = C; blk.AddComponent<Obstacle>().radius = 2.5f;

        lights.Add(new Xmas12Twinkle.Light { material = mLightA, color = LightA, speed = 1.7f, phase = 0f, depth = 0.5f });
        lights.Add(new Xmas12Twinkle.Light { material = mLightB, color = LightB, speed = 2.3f, phase = 2.1f, depth = 0.55f });
        lights.Add(new Xmas12Twinkle.Light { material = mLightC, color = LightC, speed = 1.3f, phase = 4.2f, depth = 0.55f });
        lights.Add(new Xmas12Twinkle.Light { material = mStarGlow, color = StarGlow, speed = 0.9f, phase = 1f, depth = 0.15f });
        for (int i = 0; i < s_HaloMats.Length; i++) lights.Add(new Xmas12Twinkle.Light { material = s_HaloMats[i], color = new Color(1f, 0.78f, 0.42f, 0.05f), speed = 0.9f, phase = 1f, depth = 0.2f, baseColor = true });
        return tree.gameObject;
    }
    static readonly Color LightA = new Color(4.0f, 2.8f, 1.1f), LightB = new Color(4.2f, 0.8f, 0.6f), LightC = new Color(1.0f, 2.3f, 4.2f), StarGlow = new Color(4.2f, 3.2f, 1.2f);

    // =====================================================================================================================================================
    // DECORATIONS: wreaths, garlands, bows, light strings, candles, awning trims
    // =====================================================================================================================================================
    static void Bow(Bld g, Vector3 p, float s, Vector3 front)
    {
        Vector3 right = Vector3.Cross(Vector3.up, front).normalized; if (right.sqrMagnitude < 0.01f) right = Vector3.right;
        g[mRed].Ball(p + right * (0.09f * s) + V(0, 0.02f * s, 0), V(0.16f * s, 0.11f * s, 0.07f * s), 6);
        g[mRed].Ball(p - right * (0.09f * s) + V(0, 0.02f * s, 0), V(0.16f * s, 0.11f * s, 0.07f * s), 6);
        g[mRed].Ball(p + front * (0.02f * s), Vector3.one * (0.07f * s), 6);
        Rod(g[mRed], p + front * (0.01f * s), p + right * (0.07f * s) + V(0, -0.2f * s, 0) + front * (0.03f * s), 0.035f * s);
        Rod(g[mRed], p + front * (0.01f * s), p - right * (0.07f * s) + V(0, -0.17f * s, 0) + front * (0.03f * s), 0.035f * s);
    }

    /// <summary>A wreath: a green ring, red berries, a red bow at the bottom; q turns the ring so its axis (local y) points where the wreath faces.</summary>
    static void Wreath(Bld g, Vector3 c, Quaternion q, float R, int salt)
    {
        g[mWreath].Lathe(Matrix4x4.TRS(c, q, Vector3.one), Torus(R, R * 0.26f, 6), 14);
        Vector3 front = q * Vector3.up;
        for (int i = 0; i < 7; i++)
        {
            float t = (i * 0.9f + salt * 0.37f) % (Mathf.PI * 2f);
            g[mBerry].Ball(c + q * V(Mathf.Cos(t) * R, R * 0.2f, Mathf.Sin(t) * R), Vector3.one * (R * 0.2f), 5);
        }
        Bow(g, c + V(0, -R * 0.95f, 0) + front * (R * 0.22f), R * 2.3f, front);
    }

    /// <summary>A garland swag between two points (green rods, sagging), with warm bulbs along it (into the lights builder) and an optional bow at each end.</summary>
    static void Swag(Bld g, Bld lights, Vector3 a, Vector3 b, float sag, float th, Vector3 front, bool bows)
    {
        float len = Vector3.Distance(a, b);
        int n = Mathf.Max(3, Mathf.CeilToInt(len / 0.3f));
        Vector3 prev = a;
        for (int i = 1; i <= n; i++)
        {
            float u = i / (float)n;
            Vector3 p = Vector3.Lerp(a, b, u) - V(0, sag * 4f * u * (1f - u), 0);
            Rod(g[mGarland], prev, p, th);
            if (i % 2 == 0) g[mGarland].Ball(p + V(0, 0.02f, 0) - front * 0.02f, V(th * 1.5f, th * 1.1f, th * 1.5f), 5);
            if (i % 5 == 0) g[mBerry].Ball(p + front * (th * 0.6f) + V(0, -th * 0.2f, 0), Vector3.one * (th * 0.55f), 5);
            prev = p;
        }
        if (lights != null)
        {
            int nb = Mathf.Max(2, Mathf.RoundToInt(len / 0.5f));
            for (int i = 1; i < nb; i++)
            {
                float u = i / (float)nb;
                Vector3 p = Vector3.Lerp(a, b, u) - V(0, sag * 4f * u * (1f - u) + th * 0.9f, 0) + front * (th * 0.5f);
                lights[(i % 2 == 0) ? mWarm : mWarm2].Ball(p, Vector3.one * 0.1f, 6);
            }
        }
        if (bows) { Bow(g, a + front * (th * 0.4f), 1.5f, front); Bow(g, b + front * (th * 0.4f), 1.5f, front); }
    }

    struct Shop
    {
        public string name; public float xc, w, gf, doorX; public (float x0, float x1, float top, float depth, float drop)[] awn; public bool std;
        public Shop(string n, float xc, float w, float gf, float doorX, bool std, params (float, float, float, float, float)[] awn) { name = n; this.xc = xc; this.w = w; this.gf = gf; this.doorX = doorX; this.std = std; this.awn = awn; }
    }

    static readonly Shop[] Shops =
    {
        new Shop("Boutique", -33.5f, 9f, 4.2f, 2.6f, true, (-4f, 4f, 4.05f, 1.7f, 0.85f)),
        new Shop("Furniture", -24f, 10f, 4.2f, -3.2f, true, (-4.5f, 4.5f, 4.05f, 1.6f, 0.8f)),
        new Shop("Music", -14.75f, 8.5f, 4.0f, 0f, true, (-3.75f, -1f, 3.85f, 1.3f, 0.7f), (1f, 3.75f, 3.85f, 1.3f, 0.7f)),
        new Shop("Bakery", -6f, 9f, 4.0f, 2.8f, true, (-4f, 1.8f, 3.85f, 1.4f, 0.8f), (2f, 4f, 3.85f, 1.4f, 0.8f)),
        new Shop("PetShop", 2.75f, 8.5f, 4.0f, -2.4f, true, (-3.75f, 3.75f, 3.85f, 1.5f, 0.8f)),
        new Shop("ScienceLab", 12f, 10f, 4.2f, 3.0f, true, (-4.5f, 4.5f, 4.05f, 1.5f, 0.8f)),
        new Shop("Writing", 36.5f, 11f, 4.2f, -3.4f, true, (-5f, 5f, 4.05f, 1.8f, 0.9f)),
    };

    static void ShopDecor(Transform root, Shop s, List<GameObject> strings)
    {
        var g = new Bld(); var lt = new Bld();
        float wx = s.xc + s.doorX;
        // the door wreath (facing the street, -z), over the glass panel of the door
        Wreath(g, V(wx, Kerb + 1.62f, RowZ + 0.17f), Quaternion.Euler(-90f, 0f, 0f), 0.31f, s.name.Length);
        // a swag along the top of the fascia, in three scallops, bows at the joints
        float x0 = s.xc - s.w / 2f + 0.3f, x1 = s.xc + s.w / 2f - 0.3f; int scallops = s.w > 9.5f ? 4 : 3;
        for (int i = 0; i < scallops; i++)
        {
            float a = Mathf.Lerp(x0, x1, i / (float)scallops), b = Mathf.Lerp(x0, x1, (i + 1) / (float)scallops);
            Swag(g, lt, V(a, Kerb + s.gf + 0.36f, RowZ - 0.27f), V(b, Kerb + s.gf + 0.36f, RowZ - 0.27f), 0.34f, 0.15f, V(0, 0, -1), true);
        }
        // red and green awning trim along each awning's lower edge, in short alternating pieces
        foreach (var aw in s.awn)
        {
            float y = Kerb + aw.top - aw.drop - 0.32f - 0.05f, z = RowZ - aw.depth - 0.035f;
            float len = aw.x1 - aw.x0; int n = Mathf.Max(4, Mathf.RoundToInt(len / 0.34f));
            for (int i = 0; i < n; i++)
            {
                float xa = s.xc + Mathf.Lerp(aw.x0, aw.x1, i / (float)n), xb = s.xc + Mathf.Lerp(aw.x0, aw.x1, (i + 1) / (float)n);
                g[i % 2 == 0 ? mRed : mGarland].Box(Matrix4x4.Translate(V((xa + xb) / 2f, y, z)), V(xb - xa - 0.01f, 0.1f, 0.05f), 0f, 0, 0);
            }
            g[mRed].Box(Matrix4x4.Translate(V(s.xc + (aw.x0 + aw.x1) / 2f, Kerb + aw.top - aw.drop + 0.02f, RowZ - aw.depth - 0.03f)), V(len, 0.05f, 0.05f), 0f, 0, 0);
        }
        // window sills: candles with holly, and a few small trees, in the shop windows
        if (s.std)
        {
            float left = s.xc - s.w / 2f + 0.6f, right = s.xc + s.w / 2f - 0.6f, dl = wx - 0.73f, dr = wx + 0.73f;
            int k = 0;
            foreach (var (a, b) in new[] { (left, dl), (dr, right) })
            {
                if (b - a < 0.6f) continue;
                int n = Mathf.Max(1, Mathf.RoundToInt((b - a) / 1.3f));
                for (int i = 0; i < n; i++, k++)
                {
                    float x = Mathf.Lerp(a, b, (i + 0.5f) / n);
                    Vector3 p = V(x, Kerb + 0.835f, RowZ + 0.02f);
                    if (k % 2 == 0)
                    {
                        g[mCandle].Lathe(p, Cyl(0.04f, 0.22f), 8);
                        lt[mFlame].Ball(p + V(0, 0.26f, 0), V(0.055f, 0.1f, 0.055f), 6);
                        g[mWreath].Ball(p + V(0.05f, 0.04f, -0.02f), V(0.14f, 0.07f, 0.12f), 6); g[mWreath].Ball(p + V(-0.05f, 0.04f, -0.03f), V(0.14f, 0.07f, 0.12f), 6);
                        g[mBerry].Ball(p + V(0.02f, 0.08f, -0.06f), Vector3.one * 0.04f, 5);
                        g[mCandle].Lathe(p + V(0.22f, 0, 0), Cyl(0.03f, 0.15f), 8); lt[mFlame].Ball(p + V(0.22f, 0.19f, 0), V(0.045f, 0.08f, 0.045f), 6);
                    }
                    else
                    {   // a little tree with a star and lights
                        g[mTreeMid].Lathe(p, new[] { V2(0, 0), V2(0.2f, 0.06f), V2(0.05f, 0.24f), V2(0.15f, 0.26f), V2(0.03f, 0.46f), V2(0.1f, 0.48f), V2(0, 0.66f) }, 8);
                        lt[mStarGlow].Ball(p + V(0, 0.68f, 0), Vector3.one * 0.07f, 6);
                        lt[mLightB].Ball(p + V(0.08f, 0.14f, -0.07f), Vector3.one * 0.045f, 5); lt[mLightA].Ball(p + V(-0.06f, 0.3f, -0.05f), Vector3.one * 0.045f, 5); lt[mLightC].Ball(p + V(0.05f, 0.42f, -0.04f), Vector3.one * 0.04f, 5);
                    }
                }
            }
        }
        g.Make("Xmas_" + s.name, root, false);
        var sg = lt.Make("StringXmas_" + s.name, root, false); if (sg != null) strings.Add(sg);
    }

    static void LibraryDecor(Transform root)
    {
        var g = new Bld(); var lt = new Bld();
        Wreath(g, V(24f, Kerb + 3.4f, RowZ + 1.42f), Quaternion.Euler(-90f, 0f, 0f), 0.5f, 3);
        for (int i = 0; i < 3; i++)
        {
            float a = 24f + (-3.3f + i * 2.2f), b = 24f + (-3.3f + (i + 1) * 2.2f);
            Swag(g, lt, V(a + 0.35f, Kerb + 6.0f, RowZ - 0.1f), V(b - 0.35f, Kerb + 6.0f, RowZ - 0.1f), 0.42f, 0.17f, V(0, 0, -1), true);
        }
        // small wreaths on the cheek-wall lamps' posts
        foreach (float sx in new[] { -1f, 1f }) { Vector3 lp = V(24f + sx * 5.6f, Kerb + 1.5f, RowZ - 2.3f); g[mWreath].Lathe(Matrix4x4.TRS(lp + V(0, 0.2f, 0), Quaternion.Euler(0, 0, 0), Vector3.one), Torus(0.16f, 0.045f, 5), 10); Bow(g, lp + V(0, 0.45f, -0.0f), 1.4f, V(0, 0, -1)); }
        g.Make("Xmas_Library", root, false);
        lt.Make("StringXmas_Library", root, false);
    }

    static void HomeDecor(Transform root)
    {
        var g = new Bld(); var lt = new Bld();
        Wreath(g, V(-42.2f, Kerb + 1.55f, RowZ + 2.5f - 0.16f), Quaternion.Euler(-90f, 0f, 0f), 0.29f, 5);
        float zb = RowZ + 2.5f - 2.05f - 0.13f;
        Swag(g, lt, V(-44f + 0.35f, Kerb + 2.98f, zb), V(-44f + 2.8f, Kerb + 2.98f, zb), 0.32f, 0.14f, V(0, 0, -1), true);
        Swag(g, lt, V(-44f + 3.0f, Kerb + 2.98f, zb), V(-44f + 5.7f, Kerb + 2.98f, zb), 0.32f, 0.14f, V(0, 0, -1), true);
        // her picket fence gets a garland and a few bows too
        Swag(g, lt, V(-44f - 5.7f, Kerb + 0.95f, RowZ + 0.4f - 0.06f), V(-44f + 0.8f, Kerb + 0.95f, RowZ + 0.4f - 0.06f), 0.22f, 0.11f, V(0, 0, -1), true);
        // a small tree in the front garden, with lights
        Vector3 tp = V(-44f - 3.2f, 0f, RowZ + 1.4f);
        g[mTreeMid].Lathe(tp, new[] { V2(0, 0.1f), V2(0.7f, 0.18f), V2(0.2f, 0.9f), V2(0.55f, 0.95f), V2(0.12f, 1.55f), V2(0.38f, 1.6f), V2(0, 2.3f) }, 10);
        lt[mStarGlow].Ball(tp + V(0, 2.35f, 0), Vector3.one * 0.15f, 6);
        for (int i = 0; i < 9; i++) { float a = i * 2.4f, y = 0.5f + i * 0.17f; lt[i % 3 == 0 ? mLightB : i % 3 == 1 ? mLightA : mLightC].Ball(tp + V(Mathf.Sin(a) * (0.55f - i * 0.04f), y, Mathf.Cos(a) * (0.55f - i * 0.04f) - 0.1f), Vector3.one * 0.07f, 5); }
        g.Make("Xmas_Home", root, false);
        lt.Make("StringXmas_Home", root, false);
    }

    // =====================================================================================================================================================
    // SNOW SKINS: a thin white layer on the upward faces of what the hub already has (ledges, sills, awnings, steps, lamp tops, bench seats, planters, hedges,
    // tree crowns, the bus roof, the gazebo roof). The source meshes are only read; the skin is its own mesh with its own (white) material.
    // =====================================================================================================================================================
    static int Skin(RawMB rb, Mesh src, Matrix4x4 l2w, Func<int, bool> sub, float minNy, float lift, float minY, float lump, float cover = 1f, Func<Vector3, RawMB> chunk = null)
    {
        var vs = src.vertices; var ns = src.normals; bool hasN = ns != null && ns.Length == vs.Length;
        var wp = new Vector3[vs.Length]; var wn = new Vector3[vs.Length];
        for (int i = 0; i < vs.Length; i++) { wp[i] = l2w.MultiplyPoint3x4(vs[i]); wn[i] = hasN ? l2w.MultiplyVector(ns[i]).normalized : Vector3.up; }
        var map = new Dictionary<long, int>();
        int added = 0; Vector3 up = V(0, 1, 0);
        for (int s = 0; s < src.subMeshCount; s++)
        {
            if (sub != null && !sub(s)) continue;
            var tr = src.GetTriangles(s);
            for (int i = 0; i + 2 < tr.Length; i += 3)
            {
                int a = tr[i], b = tr[i + 1], c = tr[i + 2];
                Vector3 p0 = wp[a], p1 = wp[b], p2 = wp[c];
                Vector3 fn = Vector3.Cross(p1 - p0, p2 - p0); float area = fn.magnitude * 0.5f; if (area < 2e-5f) continue; fn /= (2f * area);
                Vector3 an = hasN ? (wn[a] + wn[b] + wn[c]).normalized : fn;
                if (Vector3.Dot(fn, an) < 0f) fn = -fn;
                if (an.y < minNy || fn.y < minNy * 0.6f) continue;
                if (Mathf.Max(p0.y, Mathf.Max(p1.y, p2.y)) < minY) continue;
                if (cover < 1f && Hash((p0.x + p1.x + p2.x) * 3.3f, (p0.z + p1.z + p2.z) * 3.3f) > cover) continue;
                RawMB target = chunk != null ? chunk((p0 + p1 + p2) / 3f) : rb;
                int ti = target.GetHashCode();
                int[] id = new int[3]; int[] src3 = { a, b, c };
                for (int k = 0; k < 3; k++)
                {
                    long key = ((long)ti << 32) ^ (long)src3[k];
                    if (!map.TryGetValue(key, out id[k]))
                    {
                        Vector3 nrm = hasN ? wn[src3[k]] : fn;
                        Vector3 q = wp[src3[k]] + nrm * (lift * (1f + lump * Nz(wp[src3[k]]))) + up * (lift * 0.35f);
                        id[k] = target.Add(q, (nrm + up * 0.55f).normalized);
                        map[key] = id[k];
                    }
                }
                // keep the source winding (outward), flipped when the source's own face normal opposes the vertex normals
                if (Vector3.Dot(Vector3.Cross(p1 - p0, p2 - p0), an) >= 0f) target.Idx(id[0], id[1], id[2]); else target.Idx(id[0], id[2], id[1]);
                added++;
            }
        }
        return added;
    }

    static readonly HashSet<string> SkinStatic = new HashSet<string> { "t12_trim_white", "t12_trim_cream", "t12_stone", "t12_wood_white", "t12_awn_redwhite", "t12_awn_mintwhite", "t12_awn_tealwhite", "t12_awn_yellowwhite",
        "t12_awn_bluewhite", "t12_awn_peachwhite", "t12_awn_red", "t12_awn_teal", "t12_red", "t12_green", "t12_blue", "t12_yellow", "t12_pink", "t12_orange", "t12_wood_navy" };

    static Mesh MeshOf(Renderer r) { var mf = r.GetComponent<MeshFilter>(); return mf != null ? mf.sharedMesh : null; }

    static void StaticSkins(Transform root, List<Renderer> hubRend)
    {
        var chunks = new Dictionary<Vector2Int, RawMB>();
        int tris = 0, srcs = 0;
        foreach (var r in hubRend)
        {
            if (r is SkinnedMeshRenderer || r.name.StartsWith("Fade12_") || r.name.StartsWith("Text_") || r.sharedMaterials.Length == 0) continue;
            var mats = r.sharedMaterials; bool any = false;
            foreach (var m in mats) if (m != null && SkinStatic.Contains(m.name)) any = true;
            if (!any) continue;
            var mesh = MeshOf(r); if (mesh == null) continue;
            if (r.bounds.min.y > 14f) continue;
            int n = Skin(null, mesh, r.transform.localToWorldMatrix, s => s < mats.Length && mats[s] != null && SkinStatic.Contains(mats[s].name), 0.7f, 0.035f, 0.12f, 0.35f, 1f,
                p => { var key = new Vector2Int(Mathf.FloorToInt(p.x / 30f), Mathf.FloorToInt(p.z / 30f)); if (!chunks.TryGetValue(key, out var c)) chunks[key] = c = new RawMB(); return c; });
            if (n > 0) { srcs++; tris += n; }
        }
        var holder = new GameObject("Xmas12Snow").transform; holder.SetParent(root, false);
        int verts = 0;
        foreach (var kv in chunks)
        {
            var b = new Bld(); var rw = b.Raw(mSnow);
            rw.v.AddRange(kv.Value.v); rw.n.AddRange(kv.Value.n); rw.uv.AddRange(kv.Value.uv); rw.t.AddRange(kv.Value.t); verts += rw.Count;
            b.Make("SnowCaps_" + kv.Key.x + "_" + kv.Key.y, holder, false);
        }
        Debug.Log("XMAS12 static snow: sources=" + srcs + " triangles=" + tris + " verts=" + verts + " chunks=" + chunks.Count);
    }

    // =====================================================================================================================================================
    // 12X.1 polish (XMASTREE): ROUNDED SNOW. The old skin copied the source triangles (spiky on the low-poly hedges and tree crowns). DomeSnow instead reads the prop's
    // upward faces as a height field on a small grid and lays one smooth lumpy blanket over it: thick in the middle, tapering to a rounded lip that overhangs the edge.
    // =====================================================================================================================================================
    sealed class HField
    {
        public float x0, z0, cell; public int nx, nz; public float[,] h, ny; public bool[,] hit;
        public HField(Bounds b, float cell0, int maxCells = 3200)
        {
            cell = cell0; float area = (b.size.x + 0.01f) * (b.size.z + 0.01f); if (area / (cell * cell) > maxCells) cell = Mathf.Sqrt(area / maxCells);
            x0 = b.min.x - cell; z0 = b.min.z - cell; nx = Mathf.CeilToInt(b.size.x / cell) + 3; nz = Mathf.CeilToInt(b.size.z / cell) + 3;
            h = new float[nx, nz]; ny = new float[nx, nz]; hit = new bool[nx, nz];
        }
        public Vector3 Center(int i, int j) { return V(x0 + (i + 0.5f) * cell, h[i, j], z0 + (j + 0.5f) * cell); }
        /// <summary>Rasterises a triangle's upward face into the cells whose centres it covers (the highest wins).</summary>
        public void Tri(Vector3 a, Vector3 b, Vector3 c, float faceNy)
        {
            float minx = Mathf.Min(a.x, Mathf.Min(b.x, c.x)), maxx = Mathf.Max(a.x, Mathf.Max(b.x, c.x)), minz = Mathf.Min(a.z, Mathf.Min(b.z, c.z)), maxz = Mathf.Max(a.z, Mathf.Max(b.z, c.z));
            int i0 = Mathf.Max(0, Mathf.FloorToInt((minx - x0) / cell - 0.5f)), i1 = Mathf.Min(nx - 1, Mathf.CeilToInt((maxx - x0) / cell - 0.5f));
            int j0 = Mathf.Max(0, Mathf.FloorToInt((minz - z0) / cell - 0.5f)), j1 = Mathf.Min(nz - 1, Mathf.CeilToInt((maxz - z0) / cell - 0.5f));
            float d = (b.z - c.z) * (a.x - c.x) + (c.x - b.x) * (a.z - c.z); if (Mathf.Abs(d) < 1e-9f) return;
            for (int i = i0; i <= i1; i++) for (int j = j0; j <= j1; j++)
            {
                float px = x0 + (i + 0.5f) * cell, pz = z0 + (j + 0.5f) * cell;
                float l1 = ((b.z - c.z) * (px - c.x) + (c.x - b.x) * (pz - c.z)) / d, l2 = ((c.z - a.z) * (px - c.x) + (a.x - c.x) * (pz - c.z)) / d, l3 = 1f - l1 - l2;
                const float e = -0.02f;
                if (l1 < e || l2 < e || l3 < e) continue;
                float y = l1 * a.y + l2 * b.y + l3 * c.y;
                if (!hit[i, j] || y > h[i, j]) { hit[i, j] = true; h[i, j] = y; ny[i, j] = faceNy; }
            }
        }
    }

    /// <summary>Collects a mesh's upward faces (world space) into a height field. Returns false when nothing is up there.</summary>
    static bool Rasterise(HField f, Mesh src, Matrix4x4 l2w, float minNy, float minY, Func<int, bool> sub)
    {
        var vs = src.vertices; var ns = src.normals; bool hasN = ns != null && ns.Length == vs.Length; bool any = false;
        var wp = new Vector3[vs.Length]; var wn = new Vector3[vs.Length];
        for (int i = 0; i < vs.Length; i++) { wp[i] = l2w.MultiplyPoint3x4(vs[i]); wn[i] = hasN ? l2w.MultiplyVector(ns[i]).normalized : Vector3.up; }
        for (int s = 0; s < src.subMeshCount; s++)
        {
            if (sub != null && !sub(s)) continue;
            var tr = src.GetTriangles(s);
            for (int i = 0; i + 2 < tr.Length; i += 3)
            {
                Vector3 p0 = wp[tr[i]], p1 = wp[tr[i + 1]], p2 = wp[tr[i + 2]];
                Vector3 fn = Vector3.Cross(p1 - p0, p2 - p0); if (fn.sqrMagnitude < 1e-12f) continue; fn.Normalize();
                Vector3 an = hasN ? (wn[tr[i]] + wn[tr[i + 1]] + wn[tr[i + 2]]).normalized : fn;
                if (Vector3.Dot(fn, an) < 0f) fn = -fn;
                if (fn.y < minNy || an.y < minNy * 0.7f) continue;
                if (Mathf.Max(p0.y, Mathf.Max(p1.y, p2.y)) < minY) continue;
                f.Tri(p0, p1, p2, fn.y); any = true;
            }
        }
        return any;
    }

    /// <summary>Lays a smooth snow blanket over a height field (thick and lumpy in the middle, a rounded overhanging lip at the edge). Returns the triangle count.</summary>
    static int Blanket(RawMB rb, HField f, float thick, float lump, float minNy, float maxAbove = 0f, float flatMin = 0f, float cover = 1f, int blur = 2)
    {
        int nx = f.nx, nz = f.nz;
        if (flatMin > 0f || cover < 1f)
        {
            // GFX19E: snow lies only on the flat-ish upper faces, in coherent patches, so the steep flanks and the gaps between patches show the leaves; then lone specks go
            for (int i = 0; i < nx; i++) for (int j = 0; j < nz; j++)
            {
                if (!f.hit[i, j]) continue;
                Vector3 c = f.Center(i, j); float u = Nz(V(c.x * 2.3f, c.y * 1.3f, c.z * 2.3f)) + 0.5f;
                if (f.ny[i, j] < flatMin || u > cover) f.hit[i, j] = false;
            }
            for (int pass = 0; pass < 2; pass++)   // majority filter: smooths the patch outlines (no jagged single-cell teeth)
            {
                var kill = new List<Vector2Int>();
                for (int i = 1; i < nx - 1; i++) for (int j = 1; j < nz - 1; j++)
                {
                    int cnt = 0; for (int di = -1; di <= 1; di++) for (int dj = -1; dj <= 1; dj++) if (f.hit[i + di, j + dj]) cnt++;
                    if (f.hit[i, j] && cnt < 4) kill.Add(new Vector2Int(i, j));
                }
                foreach (var k in kill) f.hit[k.x, k.y] = false;
                kill.Clear();
                for (int i = 1; i < nx - 1; i++) for (int j = 1; j < nz - 1; j++)
                    if (f.hit[i, j] && ((f.hit[i - 1, j] ? 1 : 0) + (f.hit[i + 1, j] ? 1 : 0) + (f.hit[i, j - 1] ? 1 : 0) + (f.hit[i, j + 1] ? 1 : 0)) < 2) kill.Add(new Vector2Int(i, j));
                foreach (var k in kill) f.hit[k.x, k.y] = false;
            }
        }
        if (maxAbove > 0f)   // no spikes: nothing higher than a little above the low surface
        {
            var hs0 = new List<float>(); for (int i = 0; i < nx; i++) for (int j = 0; j < nz; j++) if (f.hit[i, j]) hs0.Add(f.h[i, j]);
            if (hs0.Count > 0) { hs0.Sort(); float cap = hs0[hs0.Count / 4] + maxAbove; for (int i = 0; i < nx; i++) for (int j = 0; j < nz; j++) if (f.hit[i, j] && f.h[i, j] > cap) f.h[i, j] = cap; }
        }
        for (int pass = 0; pass < blur; pass++)   // soft blur passes over the hit cells
        {
            var nh = (float[,])f.h.Clone();
            for (int i = 1; i < nx - 1; i++) for (int j = 1; j < nz - 1; j++)
            {
                if (!f.hit[i, j]) continue; float sum = 0f; int c = 0;
                for (int di = -1; di <= 1; di++) for (int dj = -1; dj <= 1; dj++) if (f.hit[i + di, j + dj]) { sum += f.h[i + di, j + dj]; c++; }
                nh[i, j] = sum / c;
            }
            f.h = nh;
        }
        // close single-cell holes
        for (int i = 1; i < nx - 1; i++) for (int j = 1; j < nz - 1; j++)
        {
            if (f.hit[i, j]) continue;
            int c = 0; float hs = 0f; for (int di = -1; di <= 1; di++) for (int dj = -1; dj <= 1; dj++) if ((di != 0 || dj != 0) && f.hit[i + di, j + dj]) { c++; hs += f.h[i + di, j + dj]; }
            if (c >= 6) { f.hit[i, j] = true; f.h[i, j] = hs / c; f.ny[i, j] = 0.7f; }
        }
        // distance (in cells) from the edge, 1 at the border
        var d = new int[nx, nz]; var q = new Queue<Vector2Int>();
        for (int i = 0; i < nx; i++) for (int j = 0; j < nz; j++)
        {
            if (!f.hit[i, j]) continue;
            bool edge = i == 0 || j == 0 || i == nx - 1 || j == nz - 1 || !f.hit[i - 1, j] || !f.hit[i + 1, j] || !f.hit[i, j - 1] || !f.hit[i, j + 1];
            if (edge) { d[i, j] = 1; q.Enqueue(new Vector2Int(i, j)); }
        }
        while (q.Count > 0)
        {
            var p = q.Dequeue();
            foreach (var o in new[] { new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1) })
            {
                int a = p.x + o.x, b = p.y + o.y; if (a < 0 || b < 0 || a >= nx || b >= nz || !f.hit[a, b] || d[a, b] != 0) continue;
                d[a, b] = d[p.x, p.y] + 1; q.Enqueue(new Vector2Int(a, b));
            }
        }
        var vy = new float[nx, nz]; var has = new bool[nx, nz]; var vx = new float[nx, nz]; var vz = new float[nx, nz];
        for (int i = 0; i < nx; i++) for (int j = 0; j < nz; j++)
        {
            if (!f.hit[i, j]) continue;
            Vector3 c = f.Center(i, j);
            float k = Mathf.Clamp01((d[i, j] - 0.7f) / 3.0f); float round = Mathf.Sin(k * Mathf.PI * 0.5f);
            float slope = Mathf.InverseLerp(minNy, minNy + 0.3f, f.ny[i, j]);
            float t = thick * round * slope * (1f + lump * 2f * Nz(V(c.x * 1.7f, 0, c.z * 1.7f)));
            vy[i, j] = c.y + Mathf.Max(0.02f + 0.02f * round, t); has[i, j] = true; vx[i, j] = c.x; vz[i, j] = c.z;
        }
        // the lip: a ring of cells just outside the edge, a little below the snow's top, so the rim rolls over and hangs
        var ring = new List<Vector2Int>();
        for (int i = 1; i < nx - 1; i++) for (int j = 1; j < nz - 1; j++)
        {
            if (has[i, j]) continue;
            float hs = 0f, ts = 0f; int c = 0;
            for (int di = -1; di <= 1; di++) for (int dj = -1; dj <= 1; dj++) if ((di != 0 || dj != 0) && f.hit[i + di, j + dj]) { c++; hs += f.h[i + di, j + dj]; ts += vy[i + di, j + dj]; }
            if (c == 0) continue;
            float cx = f.x0 + (i + 0.5f) * f.cell, cz = f.z0 + (j + 0.5f) * f.cell;
            vy[i, j] = hs / c - 0.045f - 0.03f * Hash(cx * 3f, cz * 3f); vx[i, j] = cx; vz[i, j] = cz; ring.Add(new Vector2Int(i, j));
        }
        foreach (var r in ring) has[r.x, r.y] = true;
        var id = new int[nx, nz];
        for (int i = 0; i < nx; i++) for (int j = 0; j < nz; j++)
        {
            if (!has[i, j]) continue;
            float yl = vy[i > 0 && has[i - 1, j] ? i - 1 : i, j], yr = vy[i < nx - 1 && has[i + 1, j] ? i + 1 : i, j], yd = vy[i, j > 0 && has[i, j - 1] ? j - 1 : j], yu = vy[i, j < nz - 1 && has[i, j + 1] ? j + 1 : j];
            float sx = ((i > 0 && has[i - 1, j]) ? 1 : 0) + ((i < nx - 1 && has[i + 1, j]) ? 1 : 0), sz = ((j > 0 && has[i, j - 1]) ? 1 : 0) + ((j < nz - 1 && has[i, j + 1]) ? 1 : 0);
            Vector3 n = V(-(yr - yl) / (Mathf.Max(1f, sx) * f.cell), 1f, -(yu - yd) / (Mathf.Max(1f, sz) * f.cell)).normalized;
            id[i, j] = rb.Add(V(vx[i, j], vy[i, j], vz[i, j]), n);
        }
        int tris = 0;
        for (int i = 0; i + 1 < nx; i++) for (int j = 0; j + 1 < nz; j++)
        {
            if (!(has[i, j] && has[i + 1, j] && has[i, j + 1] && has[i + 1, j + 1])) continue;
            rb.Idx(id[i, j], id[i, j + 1], id[i + 1, j + 1]); rb.Idx(id[i, j], id[i + 1, j + 1], id[i + 1, j]); tris += 2;
        }
        return tris;
    }

    static int DomeSnow(RawMB rb, Mesh src, Matrix4x4 l2w, Bounds wb, float cell, float thick, float minNy, float lump, float minY, float maxAbove = 0f, float flatMin = 0f, float cover = 1f, int blur = 2)
    {
        var f = new HField(wb, cell);
        if (!Rasterise(f, src, l2w, minNy, minY, null)) return 0;
        return Blanket(rb, f, thick, lump, minNy, maxAbove, flatMin, cover, blur);
    }

    // =====================================================================================================================================================
    // 12X.1 polish (XMASTREE): SNOW BANKS. Low, rounded, lumpy banks hugging the road side of the street kerbs and the outer edge of the park's gravel paths. A bank is a
    // height field over the cells that lie a hand's breadth outside a walk surface (never on it), with gaps at the crossings. No collider, never taller than 0.3 m.
    // =====================================================================================================================================================
    static void Banks(Transform root, List<Renderer> hubRend)
    {
        const float cell = 0.2f; float x0 = -66f, z0 = -30f; int nx = Mathf.CeilToInt(132f / cell), nz = Mathf.CeilToInt(64f / cell);
        // walk surfaces: the gravel path, the sidewalks and the brick pavers, painted from the hub's own meshes
        var walk = new bool[nx, nz];
        var pathOnly = new bool[nx, nz];
        foreach (var r in hubRend)
        {
            if (r is SkinnedMeshRenderer || r.name.StartsWith("Text_")) continue;
            var mats = r.sharedMaterials; var mesh = MeshOf(r); if (mesh == null) continue;
            bool path = false, other = false;
            foreach (var m in mats) if (m != null) { if (m.name == "t12_path") path = true; else if (m.name == "t12_sidewalk" || m.name == "t12_curb") other = true; }
            if (!path && !other) continue;
            Bounds bb = r.bounds; if (bb.max.x < x0 || bb.min.x > x0 + 132f || bb.max.z < z0 || bb.min.z > z0 + 64f) continue;
            var l2w = r.transform.localToWorldMatrix;
            var vs = mesh.vertices;
            for (int s = 0; s < mesh.subMeshCount && s < mats.Length; s++)
            {
                if (mats[s] == null) continue; bool isPath = mats[s].name == "t12_path", isOther = mats[s].name == "t12_sidewalk" || mats[s].name == "t12_curb";
                if (!isPath && !isOther) continue;
                var tr = mesh.GetTriangles(s);
                for (int i = 0; i + 2 < tr.Length; i += 3)
                {
                    Vector3 a = l2w.MultiplyPoint3x4(vs[tr[i]]), b = l2w.MultiplyPoint3x4(vs[tr[i + 1]]), c = l2w.MultiplyPoint3x4(vs[tr[i + 2]]);
                    PaintTri(walk, nx, nz, x0, z0, cell, a, b, c);
                    if (isPath) PaintTri(pathOnly, nx, nz, x0, z0, cell, a, b, c);
                }
            }
        }
        // the road: the street's carriageway between the kerbs (z 9.3 to 15.9), the plaza east of x -6 handled by the sidewalk/pavers above
        var road = new bool[nx, nz];
        for (int i = 0; i < nx; i++) for (int j = 0; j < nz; j++) { float x = x0 + (i + 0.5f) * cell, z = z0 + (j + 0.5f) * cell; if (z > 9.0f && z < 16.0f && x > -64f && x < 64f) road[i, j] = true; }
        // distance (cells) from the nearest walk-surface cell, by two sweeps (chamfer)
        var dist = new float[nx, nz];
        for (int i = 0; i < nx; i++) for (int j = 0; j < nz; j++) dist[i, j] = walk[i, j] ? 0f : 999f;
        Chamfer(dist, nx, nz);
        // GFX19F: the walk raster is a staircase, so its distance field is too: smooth it (3 box passes, near field only) so the bank's outline follows a gentle curve
        for (int pass = 0; pass < 3; pass++)
        {
            var sm = new float[nx, nz];
            for (int i = 1; i < nx - 1; i++) for (int j = 1; j < nz - 1; j++)
            {
                float v = dist[i, j]; if (v > 8f) { sm[i, j] = v; continue; }
                float sum = 0f; for (int di = -1; di <= 1; di++) for (int dj = -1; dj <= 1; dj++) sum += Mathf.Min(dist[i + di, j + dj], 9f);
                sm[i, j] = walk[i, j] ? 0f : Mathf.Max(0.5f, sum / 9f);
            }
            for (int i = 1; i < nx - 1; i++) for (int j = 1; j < nz - 1; j++) dist[i, j] = sm[i, j] == 0f && !walk[i, j] ? dist[i, j] : sm[i, j];
        }
        var bf = new float[nx, nz];   // bank height per cell
        int cells = 0;
        for (int i = 0; i < nx; i++) for (int j = 0; j < nz; j++)
        {
            float x = x0 + (i + 0.5f) * cell, z = z0 + (j + 0.5f) * cell; float d = dist[i, j] * cell;
            if (walk[i, j] || d > 0.95f) continue;
            float cxd = Mathf.Min(Mathf.Abs(x + 26f), Mathf.Min(Mathf.Abs(x - 2f), Mathf.Abs(x - 30f))) - 2.7f;   // the brick crossings stay clear: a soft taper, not a cut
            if (cxd <= 0f) continue; float cxf = Mathf.Clamp01(cxd / 0.9f); cxf = cxf * cxf * (3f - 2f * cxf);
            bool inRoad = road[i, j] && x < ParkBankX1; bool inPark = x > -50f && x < -5f && z > -26f && z < 6.5f && IsNearPath(pathOnly, i, j, nx, nz, 5);
            if (!inRoad && !inPark) continue;
            float edgeF = 1f; if (inRoad) { float ez = Mathf.Max(9.9f - z, z - 15.3f); if (ez <= 0f) continue; edgeF = Mathf.Clamp01(ez / 0.25f); edgeF = edgeF * edgeF * (3f - 2f * edgeF); }   // the carriageway's edges only, tapering inward
            // gaps: a bank is 2 to 6 m long, then a gap of 1 to 2 m (crossings, doors, drives)
            float along = inRoad ? x : (x * 0.7f + z * 0.7f);
            float seg = 5.2f; float u = Mathf.Repeat(along + 100f * Hash(Mathf.Floor(along / seg), 1f), seg) / seg;
            float gap = Mathf.Clamp01(Mathf.InverseLerp(0.0f, 0.12f, u)) * Mathf.Clamp01(Mathf.InverseLerp(1.0f, 0.82f, u));
            float prof = Mathf.Sin(Mathf.Clamp01((d - 0.1f) / 0.6f) * Mathf.PI);
            float hh = 0.26f * Mathf.Pow(Mathf.Max(0f, prof), 0.7f) * gap * (0.7f + 0.5f * (0.5f + Nz(V(x * 1.3f, 0, z * 1.3f)) * 2f)) * cxf * edgeF;
            if (hh < 0.004f) continue;
            bf[i, j] = Mathf.Min(0.3f, hh); cells++;
        }
        // GFX19F: soften the edges. Two passes of a 3x3 binomial blur round the height field so the outline is a smooth curve, not the 0.2 m grid; walk cells stay clear.
        for (int pass = 0; pass < 3; pass++)
        {
            var tmp = new float[nx, nz];
            for (int i = 1; i < nx - 1; i++) for (int j = 1; j < nz - 1; j++)
            {
                float sum = 4f * bf[i, j] + 2f * (bf[i - 1, j] + bf[i + 1, j] + bf[i, j - 1] + bf[i, j + 1]) + bf[i - 1, j - 1] + bf[i + 1, j - 1] + bf[i - 1, j + 1] + bf[i + 1, j + 1];
                tmp[i, j] = sum / 16f;
            }
            for (int i = 0; i < nx; i++) for (int j = 0; j < nz; j++) bf[i, j] = (walk[i, j] || tmp[i, j] < 0.006f) ? 0f : tmp[i, j];
        }
        // mesh: a vertex at every cell with a bank (and its zero-height neighbours), smooth normals
        var holder = new GameObject("Xmas12Banks").transform; holder.SetParent(root, false);
        var chunks = new Dictionary<Vector2Int, RawMB>(); var chunkIds = new Dictionary<Vector2Int, int[,]>();
        int verts = 0;
        const int CH = 150;   // cells per chunk side (30 m)
        for (int ci = 0; ci * CH < nx; ci++) for (int cj = 0; cj * CH < nz; cj++)
        {
            var rb = new RawMB(); var id = new Dictionary<long, int>(); int made = 0;
            int ia = ci * CH, ib = Mathf.Min(nx - 1, ia + CH), ja = cj * CH, jb = Mathf.Min(nz - 1, ja + CH);
            Func<int, int, bool> on = (i, j) => i >= 0 && j >= 0 && i < nx && j < nz && (bf[i, j] > 0f);
            Func<int, int, bool> near = (i, j) => { for (int di = -1; di <= 1; di++) for (int dj = -1; dj <= 1; dj++) if (on(i + di, j + dj)) return true; return false; };
            Func<int, int, int> V0 = (i, j) =>
            {
                long key = ((long)i << 24) ^ j; if (id.TryGetValue(key, out int v)) return v;
                float yl = on(i - 1, j) ? bf[i - 1, j] : 0f, yr = on(i + 1, j) ? bf[i + 1, j] : 0f, yd = on(i, j - 1) ? bf[i, j - 1] : 0f, yu = on(i, j + 1) ? bf[i, j + 1] : 0f;
                Vector3 n = V(-(yr - yl) / (2f * cell), 1f, -(yu - yd) / (2f * cell)).normalized;
                float x = x0 + (i + 0.5f) * cell, z = z0 + (j + 0.5f) * cell;
                float y = on(i, j) ? bf[i, j] * 1.12f : 0.0f;   // GFX19F: the rim sinks a hair below the cobbles, so the snow meets the ground along a smooth line
                v = rb.Add(V(x, 0.006f + y + (on(i, j) ? -0.014f : -0.03f), z), n); id[key] = v; made++; return v;
            };
            for (int i = ia; i < ib; i++) for (int j = ja; j < jb; j++)
            {
                if (!(on(i, j) || on(i + 1, j) || on(i, j + 1) || on(i + 1, j + 1))) continue;
                int a = V0(i, j), b = V0(i, j + 1), c = V0(i + 1, j + 1), d = V0(i + 1, j);
                rb.Idx(a, b, c); rb.Idx(a, c, d);
            }
            if (rb.Count == 0) continue;
            var bld = new Bld(); var rw = bld.Raw(mSnow); rw.v.AddRange(rb.v); rw.n.AddRange(rb.n); rw.uv.AddRange(rb.uv); rw.t.AddRange(rb.t); verts += rb.Count;
            bld.Make("SnowBank_" + ci + "_" + cj, holder, false);
        }
        Debug.Log("XMAS12 banks: cells=" + cells + " verts=" + verts);
    }
    const float ParkBankX1 = 64f;

    static void Chamfer(float[,] d, int nx, int nz)
    {
        const float a = 1f, b = 1.4142f;
        for (int i = 0; i < nx; i++) for (int j = 0; j < nz; j++)
        {
            float v = d[i, j];
            if (i > 0) v = Mathf.Min(v, d[i - 1, j] + a); if (j > 0) v = Mathf.Min(v, d[i, j - 1] + a);
            if (i > 0 && j > 0) v = Mathf.Min(v, d[i - 1, j - 1] + b); if (i > 0 && j < nz - 1) v = Mathf.Min(v, d[i - 1, j + 1] + b);
            d[i, j] = v;
        }
        for (int i = nx - 1; i >= 0; i--) for (int j = nz - 1; j >= 0; j--)
        {
            float v = d[i, j];
            if (i < nx - 1) v = Mathf.Min(v, d[i + 1, j] + a); if (j < nz - 1) v = Mathf.Min(v, d[i, j + 1] + a);
            if (i < nx - 1 && j < nz - 1) v = Mathf.Min(v, d[i + 1, j + 1] + b); if (i < nx - 1 && j > 0) v = Mathf.Min(v, d[i + 1, j - 1] + b);
            d[i, j] = v;
        }
    }

    static bool IsNearPath(bool[,] p, int i, int j, int nx, int nz, int r)
    {
        for (int di = -r; di <= r; di++) for (int dj = -r; dj <= r; dj++) { int a = i + di, b = j + dj; if (a >= 0 && b >= 0 && a < nx && b < nz && p[a, b]) return true; }
        return false;
    }

    static void PaintTri(bool[,] grid, int nx, int nz, float x0, float z0, float cell, Vector3 a, Vector3 b, Vector3 c)
    {
        float minx = Mathf.Min(a.x, Mathf.Min(b.x, c.x)), maxx = Mathf.Max(a.x, Mathf.Max(b.x, c.x)), minz = Mathf.Min(a.z, Mathf.Min(b.z, c.z)), maxz = Mathf.Max(a.z, Mathf.Max(b.z, c.z));
        int i0 = Mathf.Max(0, Mathf.FloorToInt((minx - x0) / cell - 0.5f)), i1 = Mathf.Min(nx - 1, Mathf.CeilToInt((maxx - x0) / cell - 0.5f));
        int j0 = Mathf.Max(0, Mathf.FloorToInt((minz - z0) / cell - 0.5f)), j1 = Mathf.Min(nz - 1, Mathf.CeilToInt((maxz - z0) / cell - 0.5f));
        float d = (b.z - c.z) * (a.x - c.x) + (c.x - b.x) * (a.z - c.z); if (Mathf.Abs(d) < 1e-9f) return;
        for (int i = i0; i <= i1; i++) for (int j = j0; j <= j1; j++)
        {
            float px = x0 + (i + 0.5f) * cell, pz = z0 + (j + 0.5f) * cell;
            float l1 = ((b.z - c.z) * (px - c.x) + (c.x - b.x) * (pz - c.z)) / d, l2 = ((c.z - a.z) * (px - c.x) + (a.x - c.x) * (pz - c.z)) / d, l3 = 1f - l1 - l2;
            if (l1 >= -0.01f && l2 >= -0.01f && l3 >= -0.01f) grid[i, j] = true;
        }
    }

    // snow caps (and the decorations that belong to them) on the props the camera fades: one object each, named Fade12_Xmas_<name>, so it fades with its prop
    static readonly Dictionary<string, int> s_Cat = new Dictionary<string, int>();
    static void FadeProps(Transform root, List<Renderer> hubRend, List<Material> fadeMats)
    {
        var holder = new GameObject("Xmas12Props").transform; holder.SetParent(root, false);
        int made = 0; int tris = 0;
        foreach (var r in hubRend)
        {
            string n = r.name;
            if (r is SkinnedMeshRenderer || !n.StartsWith("Fade12_")) continue;
            var mesh = MeshOf(r); if (mesh == null) continue;
            var mats = r.sharedMaterials; var m2w = r.transform.localToWorldMatrix; Bounds bd = r.bounds;
            var b = new Bld(); var rb = b.Raw(mSnow); int added = 0;
            Func<int, bool> trimOnly = s => s < mats.Length && mats[s] != null && SkinStatic.Contains(mats[s].name);
            if (n.StartsWith("Fade12_Lamp_"))
            {
                added += Skin(rb, mesh, m2w, null, 0.3f, 0.03f, 0.5f, 0.3f);
                // the post wound with garland, a red bow under the lantern
                float x = bd.center.x, z = bd.center.z, y0 = bd.min.y + 0.95f;
                Vector3 prev = Vector3.zero; bool has = false;
                int steps = 18;
                for (int i = 0; i <= steps; i++)
                {
                    float u = i / (float)steps, a = u * 2.2f * Mathf.PI * 2f, y = y0 + u * 2.25f;
                    Vector3 p = V(x + Mathf.Sin(a) * 0.14f, y, z + Mathf.Cos(a) * 0.14f);
                    if (has) Rod(b[mGarland], prev, p, 0.11f);
                    prev = p; has = true;
                }
                Bow(b, V(x, y0 + 2.36f, z - 0.15f), 1.5f, V(0, 0, -1)); Bow(b, V(x, y0 + 2.36f, z + 0.15f), 1.5f, V(0, 0, 1));
                for (int i = 0; i < 4; i++) { float a = i * 1.7f; b[mBerry].Ball(V(x + Mathf.Sin(a) * 0.17f, y0 + 0.6f + i * 0.5f, z + Mathf.Cos(a) * 0.17f), Vector3.one * 0.07f, 5); }
            }
            else if (n.StartsWith("Fade12_Bench_")) added += Skin(rb, mesh, m2w, null, 0.55f, 0.025f, 0.2f, 0.25f);
            else if (n.StartsWith("Fade12_Planter_")) added += DomeSnow(rb, mesh, m2w, bd, 0.16f, 0.17f, 0.4f, 0.25f, 0.2f, 0.12f);
            else if (n.StartsWith("Fade12_Hedge_")) added += DomeSnow(rb, mesh, m2w, bd, 0.17f, 0.18f, 0.3f, 0.5f, 0.3f, 0f, 0.6f, 0.75f, 2);
            else if (n.StartsWith("Fade12_Tree_")) added += DomeSnow(rb, mesh, m2w, bd, 0.18f, 0.3f, 0.25f, 0.6f, 1.0f, 0f, 0.55f, 0.82f, 3);
            else if (n == "Fade12_Gazebo") added += Skin(rb, mesh, m2w, null, 0.4f, 0.045f, 0.2f, 0.3f);
            else if (n == "Fade12_Bus") added += Skin(rb, mesh, m2w, null, 0.6f, 0.035f, 2.0f, 0.2f);
            else if (n.StartsWith("Fade12_House") || n.StartsWith("Fade12_West") || n.StartsWith("Fade12_East")) added += Skin(rb, mesh, m2w, trimOnly, 0.7f, 0.035f, 0.5f, 0.3f);
            if (n == "Fade12_Gazebo") GazeboDecor(b, new Vector3(-39f, 0f, 1f));
            if (n == "Fade12_Bus") BusDecor(b, V(26f, 0f, 12.8f));
            if (b.Verts == 0) continue;
            var go = b.Make("Fade12_Xmas_" + n.Substring(7), holder, false);
            if (go != null) { made++; tris += added; string cat = n.Substring(7, Mathf.Min(n.Length - 7, n.IndexOf('_', 7) > 0 ? n.IndexOf('_', 7) - 7 : n.Length - 7)); s_Cat[cat] = (s_Cat.TryGetValue(cat, out var cv) ? cv : 0) + b.Verts; foreach (var m in go.GetComponent<MeshRenderer>().sharedMaterials) if (!fadeMats.Contains(m)) fadeMats.Add(m); }
        }
        Debug.Log("XMAS12 fade props: objects=" + made + " skinTriangles=" + tris + " vertsByKind=" + string.Join(",", s_Cat.Select(kv => kv.Key + ":" + kv.Value)));
    }

    static void GazeboDecor(Bld b, Vector3 c)
    {
        for (int i = 0; i < 8; i++)
        {
            float a = (i * 45f + 22.5f) * Mathf.Deg2Rad, a2 = ((i + 1) * 45f + 22.5f) * Mathf.Deg2Rad;
            Vector3 p = c + V(Mathf.Sin(a) * 3.0f, 0.46f + 2.58f, Mathf.Cos(a) * 3.0f), q = c + V(Mathf.Sin(a2) * 3.0f, 0.46f + 2.58f, Mathf.Cos(a2) * 3.0f);
            Vector3 outward = ((p + q) * 0.5f - c); outward.y = 0; outward.Normalize();
            Swag(b, b, p + outward * 0.08f, q + outward * 0.08f, 0.5f, 0.17f, outward, true);
        }
        // a big wreath over the open front (south)
        Wreath(b, c + V(0, 3.05f, -3.12f), Quaternion.Euler(-90f, 0f, 0f), 0.55f, 7);
    }

    static void BusDecor(Bld b, Vector3 p)
    {
        // a wreath on the grille: the bus faces +x, the front at x = 31.25; headlamps at z +/- 0.9, bumper at y 0.55
        Wreath(b, V(p.x + 5.3f, 1.02f, p.z), Quaternion.Euler(0f, 0f, -90f), 0.4f, 11);
    }

    // =====================================================================================================================================================
    // TEXT (the banner)
    // =====================================================================================================================================================
    static GameObject Text(Transform parent, string text, Vector3 pos, float yaw, Vector2 size, Color ink)
    {
        var go = new GameObject("Text_" + text); go.transform.SetParent(parent, false); go.transform.position = pos; go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        var t = go.AddComponent<TMPro.TextMeshPro>();
        t.font = AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>(FontPath);
        t.fontSharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(SignMatPath);
        t.text = text; t.color = ink; t.alignment = TMPro.TextAlignmentOptions.Center; t.textWrappingMode = TMPro.TextWrappingModes.NoWrap; t.overflowMode = TMPro.TextOverflowModes.Overflow;
        t.rectTransform.sizeDelta = size; t.enableAutoSizing = false; t.characterSpacing = 4f; t.raycastTarget = false;
        t.fontSize = Mathf.Min(size.x / Mathf.Max(1, text.Length) / 0.55f, size.y * 1.2f) * 10f;
        for (int i = 0; i < 5; i++)
        {
            t.ForceMeshUpdate();
            float pw = t.preferredWidth, ph = t.preferredHeight; if (pw <= 0f || ph <= 0f) break;
            float k = Mathf.Min(size.x / pw, size.y * 1.3f / ph);
            if (Mathf.Abs(k - 1f) < 0.02f) break;
            t.fontSize *= Mathf.Clamp(k, 0.6f, 1.6f);
        }
        return go;
    }

    // =====================================================================================================================================================
    // THE PARK AND THE MARKET: pond skaters, snowmen, the cocoa stall, the sledding slope, market restock
    // =====================================================================================================================================================
    static Material mCookie, mSkin, mSled;
    static Matrix4x4 Frame(Vector3 p, float yaw) { return Matrix4x4.TRS(p, Quaternion.Euler(0, yaw, 0), Vector3.one); }
    static float YawFacing(Vector3 d) { return Mathf.Atan2(-d.x, -d.z) * Mathf.Rad2Deg; }

    /// <summary>A person in a coat, scarf and woolly hat (feet at the origin, facing +z, 1.7 m).</summary>
    static GameObject Figure(string name, Transform parent, Material coat, Material hat, Material scarf, bool sled)
    {
        var g = new Bld();
        g[mCoal].Box(Matrix4x4.Translate(V(-0.09f, 0.4f, 0)), V(0.13f, 0.8f, 0.16f), 0.02f, 0, 1);
        g[mCoal].Box(Matrix4x4.Translate(V(0.09f, 0.4f, 0)), V(0.13f, 0.8f, 0.16f), 0.02f, 0, 1);
        g[coat].Lathe(Vector3.zero, new[] { V2(0.27f, 0.7f), V2(0.27f, 0.7f), V2(0.25f, 1.1f), V2(0.19f, 1.38f), V2(0.1f, 1.46f), V2(0f, 1.47f) }, 10);
        Rod(g[coat], V(-0.22f, 1.36f, 0), V(-0.3f, 0.92f, 0.08f), 0.11f); Rod(g[coat], V(0.22f, 1.36f, 0), V(0.3f, 0.92f, 0.08f), 0.11f);
        g[mSkin].Ball(V(0, 1.6f, 0), Vector3.one * 0.25f, 8);
        g[scarf].Lathe(V(0, 1.45f, 0), Torus(0.15f, 0.05f, 6), 10);
        g[scarf].Box(Matrix4x4.Translate(V(0.1f, 1.28f, 0.14f)), V(0.09f, 0.3f, 0.04f), 0.01f, 0, 1);
        g[hat].Lathe(Vector3.zero, new[] { V2(0.0f, 1.64f), V2(0.14f, 1.64f), V2(0.13f, 1.72f), V2(0.08f, 1.82f), V2(0.0f, 1.85f) }, 10);
        g[mWhiteWrap].Ball(V(0, 1.88f, 0), Vector3.one * 0.1f, 6);
        if (sled) { g[mSled].Box(Matrix4x4.Translate(V(0, 0.05f, 0.1f)), V(0.5f, 0.05f, 1.1f), 0.015f, 0, 1); g[mIronD].Box(Matrix4x4.Translate(V(-0.2f, 0.015f, 0.1f)), V(0.03f, 0.03f, 1.15f), 0f, 0, 0); g[mIronD].Box(Matrix4x4.Translate(V(0.2f, 0.015f, 0.1f)), V(0.03f, 0.03f, 1.15f), 0f, 0, 0); }
        return g.Make(name, parent, true);
    }

    static GameObject Snowman(Transform parent, string name, Vector3 p, float yaw, float scale, bool solid)
    {
        var g = new Bld(); var M = Frame(Vector3.zero, yaw);
        g[mSnow].Ball(V(0, 0.45f, 0) * scale, Vector3.one * (0.95f * scale), 12);
        g[mSnow].Ball(V(0, 1.12f, 0) * scale, Vector3.one * (0.72f * scale), 12);
        g[mSnow].Ball(V(0, 1.65f, 0) * scale, Vector3.one * (0.52f * scale), 12);
        foreach (float sx in new[] { -0.1f, 0.1f }) g[mCoal].Ball(V(sx, 1.72f, 0.21f) * scale, Vector3.one * (0.06f * scale), 6);
        for (int i = 0; i < 4; i++) g[mCoal].Ball(V(0, 0.82f + i * 0.17f, 0.3f - 0.015f * i * i) * scale, Vector3.one * (0.06f * scale), 6);
        for (int i = 0; i < 5; i++) { float a = (-0.5f + i * 0.25f) * 1.4f; g[mCoal].Ball(V(Mathf.Sin(a) * 0.12f, 1.58f - Mathf.Cos(a) * 0.04f, 0.2f) * scale, Vector3.one * (0.035f * scale), 5); }
        Rod(g[mCarrot], V(0, 1.66f, 0.22f) * scale, V(0, 1.64f, 0.5f) * scale, 0.07f * scale);
        g[mRed].Lathe(V(0, 1.4f, 0) * scale, Torus(0.24f * scale, 0.07f * scale, 6), 12);
        g[mRed].Box(Matrix4x4.Translate(V(0.2f, 1.2f, 0.16f) * scale), V(0.1f, 0.4f, 0.05f) * scale, 0.01f, 0, 1);
        g[mCoal].Lathe(V(0, 1.88f, 0) * scale, new[] { V2(0, 0), V2(0.3f * scale, 0), V2(0.3f * scale, 0.02f * scale), V2(0.17f * scale, 0.03f * scale), V2(0.17f * scale, 0.3f * scale), V2(0, 0.3f * scale) }, 12);
        g[mRed].Lathe(V(0, 1.9f, 0) * scale, Torus(0.17f * scale, 0.02f * scale, 5), 12);
        Rod(g[mTrunk], V(-0.3f, 1.15f, 0) * scale, V(-0.85f, 1.55f, 0.05f) * scale, 0.05f * scale); Rod(g[mTrunk], V(0.3f, 1.15f, 0) * scale, V(0.85f, 1.5f, 0.05f) * scale, 0.05f * scale);
        g[mSnow].Lathe(V(0, 0, 0), new[] { V2(0, 0.02f), V2(0.6f * scale, 0.02f), V2(0.5f * scale, 0.1f), V2(0, 0.14f) }, 12);
        var go = g.Make(name, parent, true); go.transform.position = p; go.transform.rotation = Quaternion.Euler(0, yaw, 0);
        // Make() built the vertices around the origin; the object stands where it is placed
        if (solid) { var b = new GameObject(name + "_Block"); b.transform.SetParent(parent, false); b.transform.position = p; b.AddComponent<Obstacle>().radius = 0.75f * scale; }
        return go;
    }

    static void CocoaStall(Transform parent, Vector3 p, float yaw, List<Xmas12Twinkle.Light> lights)
    {
        var g = new Bld(); var M = Frame(p, yaw);
        Vector3 W(float x, float y, float z) { return M.MultiplyPoint3x4(V(x, y, z)); }
        Vector3 fr = M.MultiplyVector(V(0, 0, -1));
        void B(Material m, Vector3 c, Vector3 s, float rot = 0f) { g[m].Box(M * Matrix4x4.Translate(c) * Matrix4x4.Rotate(Quaternion.Euler(0, 0, rot)), s, 0.015f, 0, 1); }
        B(mCocoaWood, V(0, 1.1f, 0.85f), V(2.8f, 2.2f, 0.1f));
        B(mCocoaWood, V(-1.4f, 1.1f, 0.1f), V(0.1f, 2.2f, 1.6f)); B(mCocoaWood, V(1.4f, 1.1f, 0.1f), V(0.1f, 2.2f, 1.6f));
        B(mWoodW, V(0, 0.5f, -0.65f), V(2.9f, 1.0f, 0.1f)); B(mCocoaWood, V(0, 1.02f, -0.5f), V(3.0f, 0.07f, 0.55f));
        B(mRed, V(0, 2.25f, -0.82f), V(3.3f, 0.22f, 0.07f)); B(mCandle, V(0, 2.25f, -0.86f), V(3.3f, 0.05f, 0.04f));
        B(mRed, V(-0.95f, 2.6f, 0.05f), V(1.9f, 0.09f, 2.4f), 14f); B(mRed, V(0.95f, 2.6f, 0.05f), V(1.9f, 0.09f, 2.4f), -14f);
        B(mSnow, V(-0.95f, 2.69f, 0.05f), V(1.95f, 0.16f, 2.45f), 14f); B(mSnow, V(0.95f, 2.69f, 0.05f), V(1.95f, 0.16f, 2.45f), -14f);
        B(mSnow, V(0, 2.82f, 0.05f), V(0.3f, 0.12f, 2.45f));
        B(mSnow, V(0, 1.075f, -0.5f), V(2.95f, 0.07f, 0.5f));
        // the pot, the mugs and a plate of marshmallows
        g[mSilver].Lathe(W(-0.7f, 1.06f, -0.45f), new[] { V2(0, 0), V2(0.2f, 0), V2(0.2f, 0.34f), V2(0.17f, 0.36f), V2(0, 0.36f) }, 12);
        g[mCoal].Lathe(W(-0.7f, 1.42f, -0.45f), new[] { V2(0, 0), V2(0.1f, 0), V2(0, 0.08f) }, 8);
        for (int i = 0; i < 6; i++) g[(i % 2 == 0) ? mWhiteWrap : mRed].Lathe(W(0.1f + i * 0.2f, 1.06f, -0.5f + (i % 2) * 0.12f), new[] { V2(0, 0), V2(0.055f, 0), V2(0.055f, 0.1f), V2(0.045f, 0.1f), V2(0, 0.02f) }, 8);
        for (int i = 0; i < 5; i++) g[mWhiteWrap].Ball(W(-0.2f + i * 0.08f, 1.12f, -0.2f), Vector3.one * 0.07f, 5);
        // garlands, lantern bulbs and a wreath on the front
        Swag(g, g, W(-1.55f, 2.2f, -0.9f), W(1.55f, 2.2f, -0.9f), 0.35f, 0.07f, fr, true);
        Wreath(g, W(0, 0.55f, -0.74f), Quaternion.FromToRotation(Vector3.up, fr), 0.28f, 3);
        foreach (float sx in new[] { -1.3f, 1.3f }) { Rod(g[mIronD], W(sx, 2.2f, -0.8f), W(sx, 2.0f, -0.8f), 0.02f); g[mFlame].Ball(W(sx, 1.93f, -0.8f), Vector3.one * 0.14f, 6); }
        var go = g.Make("Fade12_Xmas_Cocoa", parent, true);
        Text(parent, "Hot Cocoa", W(0, 2.25f, -0.9f), yaw, new Vector2(2.6f, 0.2f), new Color(1f, 0.95f, 0.78f));
        var b = new GameObject("Xmas12_Cocoa_Block"); b.transform.SetParent(parent, false); b.transform.position = p; b.AddComponent<Obstacle>().radius = 1.6f;
    }

    /// <summary>A snow mound for the sledding slope: a smooth height field (shared vertices), steep on the near side. Returns the height function too.</summary>
    static readonly Vector3 SledC = new Vector3(-42.8f, 0f, -19f);
    static float SledH(float x, float z)
    {
        float dx = x - SledC.x, dz = z - SledC.z;
        float u = (dx * 0.8f + dz * 0.6f), v = (-dx * 0.6f + dz * 0.8f);   // u runs down the slope (toward the pond)
        float e = Mathf.Sqrt((u + 1.2f) * (u + 1.2f) / (4.6f * 4.6f) + v * v / (3.4f * 3.4f));
        float t = Mathf.Clamp01(1f - e); return 2.5f * t * t * (3f - 2f * t);
    }

    static GameObject SledHill(Transform parent)
    {
        var g = new Bld(); var rb = g.Raw(mSnow);
        int N = 22; float x0 = SledC.x - 5.4f, z0 = SledC.z - 5.4f, st = 10.8f / N; var id = new int[N + 1, N + 1];
        for (int i = 0; i <= N; i++) for (int j = 0; j <= N; j++)
        {
            float x = x0 + i * st, z = z0 + j * st, y = SledH(x, z);
            float hx = (SledH(x + 0.2f, z) - SledH(x - 0.2f, z)) / 0.4f, hz = (SledH(x, z + 0.2f) - SledH(x, z - 0.2f)) / 0.4f;
            id[i, j] = rb.Add(V(x, y + (y > 0.01f ? Nz(V(x, 0, z)) * 0.05f : 0f), z), V(-hx, 1f, -hz).normalized);
        }
        for (int i = 0; i < N; i++) for (int j = 0; j < N; j++)
        {
            float m = SledH(x0 + (i + 0.5f) * st, z0 + (j + 0.5f) * st); if (m < 0.002f && SledH(x0 + i * st, z0 + j * st) < 0.002f && SledH(x0 + (i + 1) * st, z0 + (j + 1) * st) < 0.002f) continue;
            rb.Idx(id[i, j], id[i, j + 1], id[i + 1, j + 1]); rb.Idx(id[i, j], id[i + 1, j + 1], id[i + 1, j]);
        }
        // a few tracks: dark runner lines down the slope, and a fence of little pine stakes at the top
        var go = g.Make("Fade12_Xmas_SledHill", parent, false);
        var b = new GameObject("Xmas12_SledHill_Block"); b.transform.SetParent(parent, false); b.transform.position = SledC; b.AddComponent<Obstacle>().radius = 3.0f;
        return go;
    }

    static void Mover(GameObject go, Vector3[] pts, float speed, float phase, float bob = 0f, float[] legs = null)
    {
        var m = go.AddComponent<Xmas12Mover>(); m.pts = pts; m.speed = speed; m.phase = phase; m.bob = bob; m.legSpeed = legs ?? new float[0];
        go.transform.position = pts[0];
    }

    static void ParkDecor(Transform root)
    {
        var park = new GameObject("Xmas12Park").transform; park.SetParent(root, false);
        mCookie = Plain("xm_cookie", "#c98f4e", 0.35f); mSkin = Plain("xm_skin", "#e8b896", 0.3f); mSled = Plain("xm_sled", "#d63a2f", 0.5f);
        var coats = new[] { mRed, mBlue, mGreenWrap, mPurple, mFelt, mBrownCloth };
        var hats = new[] { mWhiteWrap, mRed, mGold, mBlue, mGreenWrap, mWhiteWrap };
        var scarves = new[] { mGreenWrap, mWhiteWrap, mRed, mGold, mWhiteWrap, mBlue };
        // skaters on loops of the frozen pond (kidney: the big ellipse and the narrow arm)
        var pc = V(-32.5f, 0.09f, -15f);
        var loops = new[] { (pc, 4.4f, 2.9f, 1), (pc + V(0.4f, 0, 0.2f), 3.2f, 2.0f, -1), (pc, 2.0f, 1.2f, 1), (V(-25.6f, 0.09f, -13.2f), 2.5f, 1.15f, 1), (pc + V(-0.5f, 0, -0.3f), 4.7f, 3.2f, -1), (V(-25.6f, 0.09f, -13.2f), 1.7f, 0.8f, -1) };
        var skaterGo = new GameObject[6]; var skaterSrc = new GameObject[4];
        for (int i = 0; i < 6; i++)
        {
            if (i < 4) skaterSrc[i] = Figure("Fade12_Xmas_Skater_" + (i + 1), park, coats[i], hats[i], scarves[i], false);
            var go = i < 4 ? skaterSrc[i] : UnityEngine.Object.Instantiate(skaterSrc[i - 4], park); go.name = "Fade12_Xmas_Skater_" + (i + 1);
            foreach (var m0 in go.GetComponents<Xmas12Mover>()) { if (i >= 4) UnityEngine.Object.DestroyImmediate(m0); }
            var L = loops[i]; var pts = new Vector3[40];
            for (int k = 0; k < 40; k++) { float a = L.Item4 * k * Mathf.PI * 2f / 40f; pts[k] = L.Item1 + V(Mathf.Cos(a) * L.Item2, 0, Mathf.Sin(a) * L.Item3); }
            Mover(go, pts, 2.0f + (i % 3) * 0.7f, i * 0.17f, 0f); go.transform.rotation = Quaternion.identity; skaterGo[i] = go;
        }
        // snowmen: one for the scenery, one on the lawn she can walk up to
        Snowman(park, "Fade12_Xmas_Snowman_Scenery", V(-41f, 0, -8f), 20f, 1.1f, true);
        Snowman(park, "Fade12_Xmas_Snowman_Walk", V(-18.5f, 0, -1.2f), -30f, 1f, true);
        // the cocoa stall: east of the pond, facing the fountain's path
        Vector3 cp = V(-28.5f, 0, -4.5f), toF = V(-22f, 0, -6f) - cp;
        var lights = new List<Xmas12Twinkle.Light>();
        CocoaStall(park, cp, YawFacing(new Vector3(0.3f, 0, -1f).normalized), lights);
        // the sledding slope with kids walking up and sliding down
        SledHill(park);
        var kidSrc = new GameObject[3];
        for (int i = 0; i < 3; i++)
        {
            kidSrc[i] = Figure("Fade12_Xmas_Kid_" + (i + 1), park, coats[(i + 3) % 6], hats[(i + 1) % 6], scarves[(i + 2) % 6], true);
            kidSrc[i].transform.localScale = Vector3.one * 0.68f;
            float lat = (i - 1) * 1.7f;
            Vector3 down = V(0.8f, 0, 0.6f), side = V(-0.6f, 0, 0.8f), top = SledC + down * -2.9f + side * lat, bot = SledC + down * 4.6f + side * lat;
            var pts = new List<Vector3>(); var legs = new List<float>();
            for (int k = 0; k <= 10; k++) { var q = Vector3.Lerp(bot, top, k / 10f); q.y = SledH(q.x, q.z) + 0.02f; pts.Add(q); }
            for (int k = 1; k < 10; k++) { var q = Vector3.Lerp(top, bot, k / 10f); q.y = SledH(q.x, q.z) + 0.02f; pts.Add(q); }
            Mover(kidSrc[i], pts.ToArray(), 1.1f, i * 0.31f, 0f, null);
            kidSrc[i].GetComponent<Xmas12Mover>().slideFrom = 11; kidSrc[i].GetComponent<Xmas12Mover>().slideSpeed = 5.5f;
        }
    }

    static void MarketDecor(Transform root)
    {
        var g = new Bld();
        var ball = new[] { mRed, mGold, mBlue, mSilver, mGreenWrap, mPurple };
        var mit = new[] { mRed, mGreenWrap, mBlue, mPurple, mWhiteWrap };
        var C = new[] { V(10.2f, 0, -16.9f), V(11.7f, 0, -11.8f), V(13.7f, 0, -7.1f), V(16.5f, 0, -3.0f) };
        var Y = new[] { 101.6f, 109.6f, 118.6f, 128.4f };
        for (int s = 0; s < 4; s++)
        {
            var M = Frame(C[s], Y[s]); Vector3 W(float x, float y, float z) { return M.MultiplyPoint3x4(V(x, y, z)); }
            Vector3 fr = M.MultiplyVector(V(0, 0, -1));
            g[mWoodW].Box(M * Matrix4x4.Translate(V(0, 1.55f, 0.58f)), V(2.7f, 0.05f, 0.36f), 0.01f, 0, 1);
            for (int i = 0; i < 9; i++) g[ball[(i + s) % 6]].Ball(W(-1.1f + i * 0.275f, 1.65f, 0.58f + (i % 2) * 0.05f), Vector3.one * 0.15f, 7);
            for (int i = 0; i < 3; i++) { g[mCookie].Lathe(W(0.95f, 1.58f + i * 0.035f, 0.58f), new[] { V2(0, 0), V2(0.11f, 0), V2(0.11f, 0.03f), V2(0, 0.03f) }, 10); g[mWhiteWrap].Ball(W(0.95f, 1.64f + i * 0.035f, 0.58f), Vector3.one * 0.04f, 4); }
            for (int i = 0; i < 3; i++) g[mCookie].Lathe(W(-0.95f + i * 0.05f, 1.58f, 0.7f - i * 0.1f), new[] { V2(0, 0), V2(0.06f, 0), V2(0.06f, 0.02f), V2(0, 0.02f) }, 8);
            Rod(g[mCandle], W(-1.3f, 2.2f, -0.9f), W(1.3f, 2.2f, -0.9f), 0.015f);
            for (int i = 0; i < 7; i++)
            {
                float x = -1.1f + i * 0.37f; var mm = mit[(i + s) % 5];
                g[mm].Box(M * Matrix4x4.Translate(V(x, 2.0f, -0.9f)), V(0.11f, 0.2f, 0.04f), 0.03f, 0, 1);
                g[mm].Ball(W(x + 0.07f, 2.0f, -0.9f), Vector3.one * 0.07f, 5); g[mWhiteWrap].Box(M * Matrix4x4.Translate(V(x, 2.11f, -0.9f)), V(0.115f, 0.05f, 0.045f), 0f, 0, 0);
            }
            Swag(g, g, W(-1.6f, 2.32f, -1.3f), W(1.6f, 2.32f, -1.3f), 0.3f, 0.06f, fr, true);
        }
        g.Make("Xmas_MarketGoods", root, false);
    }

    // =====================================================================================================================================================
    // THE BUILD
    // =====================================================================================================================================================
    // =====================================================================================================================================================
    // 12X gremlins (GREMART): the tree hook and the hiding spots
    // =====================================================================================================================================================
    static void TreeHook(GameObject tree)
    {
        var tl = tree.AddComponent<Xmas12TreeLights>();
        tl.sections = new Transform[Xmas12TreeLights.Sections];
        for (int i = 0; i < tl.sections.Length; i++) tl.sections[i] = tree.transform.Find("XmasTree_Section_" + (i + 1));
        var halo = tree.transform.Find("XmasTree_Halo"); if (halo != null) tl.halo = halo.gameObject;
        Debug.Log("WT_GREM12_TREEHOOK sections=" + tl.sections.Count(s => s != null) + " halo=" + (halo != null ? 1 : 0));
    }

    // nominal hiding places; each is moved to the nearest cell of Hub12's walk raster that is open (>= 0.9 m from anything solid) so she can walk up to it
    static readonly (string what, float x, float z)[] SpotWish =
    {
        ("behind the cocoa stall", -28.0f, -2.5f),
        ("by the snowman", -39.6f, -9.4f),
        ("by the gazebo steps", -35.9f, -3.0f),
        ("behind a market stall", 13.9f, -12.6f),
        ("by the frozen pond", -31.0f, -20.2f),
        ("near the sled mound", -45.0f, -16.0f),
    };

    static void GremlinSpots(Transform root, Scene hub)
    {
        Hub12Walk walk = null;
        foreach (var go in hub.GetRootGameObjects()) { walk = go.GetComponentInChildren<Hub12Walk>(true); if (walk != null) break; }
        byte[] b = walk != null && walk.data != null ? walk.data.bytes : null;
        float Dist(float x, float z)
        {
            if (b == null) return 9f;
            int i = Mathf.FloorToInt((x - walk.x0) / walk.cell), j = Mathf.FloorToInt((z - walk.z0) / walk.cell);
            if (i < 0 || j < 0 || i >= walk.width || j >= walk.height) return 0f;
            return b[i + j * walk.width] * 0.01f;
        }
        float Ground(float x, float z)
        {
            if (b == null) return 0f;
            int i = Mathf.Clamp(Mathf.FloorToInt((x - walk.x0) / walk.cell), 0, walk.width - 1), j = Mathf.Clamp(Mathf.FloorToInt((z - walk.z0) / walk.cell), 0, walk.height - 1);
            return b[walk.width * walk.height + i + j * walk.width] * 0.01f - 0.5f;
        }
        var holder = new GameObject("Xmas12GremlinSpots").transform; holder.SetParent(root, false);
        var report = new List<string>();
        for (int n = 0; n < SpotWish.Length; n++)
        {
            var w = SpotWish[n]; Vector2 best = new Vector2(w.x, w.z); float bd = float.MaxValue;
            for (float dz = -4f; dz <= 4f; dz += 0.25f)
                for (float dx = -4f; dx <= 4f; dx += 0.25f)
                {
                    float x = w.x + dx, z = w.z + dz;
                    if (Dist(x, z) < 0.9f) continue;
                    float d = dx * dx + dz * dz; if (d < bd) { bd = d; best = new Vector2(x, z); }
                }
            if (bd == float.MaxValue) Debug.LogWarning("XMAS12 gremlin spot " + (n + 1) + " (" + w.what + "): no open cell within 4 m, left at the wish");
            var m = new GameObject("Xmas12_GremlinSpot_" + (n + 1)).transform; m.SetParent(holder, false);
            m.position = new Vector3(best.x, Ground(best.x, best.y), best.y);
            Vector3 toTree = TreeC - m.position; toTree.y = 0f; m.rotation = Quaternion.LookRotation(toTree.normalized, Vector3.up);
            report.Add((n + 1) + "=" + best.x.ToString("F1") + "," + best.y.ToString("F1") + " (" + w.what + ", moved " + Mathf.Sqrt(bd == float.MaxValue ? 0f : bd).ToString("F1") + " m, clear " + Dist(best.x, best.y).ToString("F1") + " m)");
        }
        Debug.Log("WT_GREM12_SPOTS " + string.Join("; ", report));
    }

    /// <summary>12X.2 (XMASHOME): the marker Xmas12_GiftSpot where the free present stands, at the edge of the big tree's skirt on the south side (clear of the gremlin spots), moved to the nearest open cell of the hub's walk raster.</summary>
    static void GiftSpot(Transform root, Scene hub)
    {
        Hub12Walk walk = null;
        foreach (var go in hub.GetRootGameObjects()) { walk = go.GetComponentInChildren<Hub12Walk>(true); if (walk != null) break; }
        byte[] b = walk != null && walk.data != null ? walk.data.bytes : null;
        float Dist(float x, float z)
        {
            if (b == null) return 9f;
            int i = Mathf.FloorToInt((x - walk.x0) / walk.cell), j = Mathf.FloorToInt((z - walk.z0) / walk.cell);
            if (i < 0 || j < 0 || i >= walk.width || j >= walk.height) return 0f;
            return b[i + j * walk.width] * 0.01f;
        }
        float Ground(float x, float z)
        {
            if (b == null) return 0f;
            int i = Mathf.Clamp(Mathf.FloorToInt((x - walk.x0) / walk.cell), 0, walk.width - 1), j = Mathf.Clamp(Mathf.FloorToInt((z - walk.z0) / walk.cell), 0, walk.height - 1);
            return b[walk.width * walk.height + i + j * walk.width] * 0.01f - 0.5f;
        }
        Vector2 wish = new Vector2(TreeC.x, TreeC.z - 3.25f), best = wish; float bd = float.MaxValue;
        for (float dz = -3f; dz <= 3f; dz += 0.25f)
            for (float dx = -3f; dx <= 3f; dx += 0.25f)
            {
                float x = wish.x + dx, z = wish.y + dz;
                if (Dist(x, z) < 0.9f) continue;
                if (Vector2.Distance(new Vector2(x, z), new Vector2(TreeC.x, TreeC.z)) < 3.0f) continue;   // never inside the tree's solid ring (2.5 m) and its skirt (2.45 m)
                float d = dx * dx + dz * dz; if (d < bd) { bd = d; best = new Vector2(x, z); }
            }
        if (bd == float.MaxValue) Debug.LogWarning("XMAS12 gift spot: no open cell within 3 m of the south edge of the tree, left at the wish");
        var m = new GameObject("Xmas12_GiftSpot").transform; m.SetParent(root, false);
        m.position = new Vector3(best.x, Ground(best.x, best.y), best.y);
        Vector3 toTree = TreeC - m.position; toTree.y = 0f; m.rotation = Quaternion.LookRotation(toTree.normalized, Vector3.up);
        Debug.Log("WT_XMAS12_GIFTSPOT at=" + best.x.ToString("F1") + "," + best.y.ToString("F1") + " clear=" + Dist(best.x, best.y).ToString("F1") + " fromTree=" + Vector2.Distance(best, new Vector2(TreeC.x, TreeC.z)).ToString("F1"));
    }

    static void Build()
    {
        Folder(MatDir); Folder(MeshDir); Folder(FadeDir);
        s_Verts = 0; s_Renderers = 0; s_Rng = new System.Random(1225);
        MakeMaterials();
        AssetDatabase.SaveAssets();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var hub = EditorSceneManager.OpenScene(HubPath, OpenSceneMode.Additive);   // read only: never saved
        SceneManager.SetActiveScene(scene);
        var hubRend = new List<Renderer>();
        foreach (var go in hub.GetRootGameObjects()) hubRend.AddRange(go.GetComponentsInChildren<Renderer>(true));
        var byName = new Dictionary<string, Material>();
        foreach (var r in hubRend) foreach (var m in r.sharedMaterials) if (m != null && !byName.ContainsKey(m.name)) byName[m.name] = m;

        var rootGo = new GameObject("Xmas12Root"); var root = rootGo.transform;
        var overlay = rootGo.AddComponent<Xmas12Overlay>(); var twinkle = rootGo.AddComponent<Xmas12Twinkle>();
        var lights = new List<Xmas12Twinkle.Light>();
        var fadeMats = new List<Material>();

        // ---- 1) snowy materials and the swaps ----
        var snowPark = Snowy("xm_snow_grass", "grass", "#eef3fa", 2.0f, 1.2f, 0.38f);
        var snowHill = Snowy("xm_snow_hill", "grass", "#e1eaf3", 3.0f, 0.8f, 0.35f);
        var snowBed = Snowy("xm_snow_bed", "leaves", "#e6eef6", 1.2f, 1.0f, 0.35f);
        var snowSand = Snowy("xm_snow_sand", "sand", "#f2f6fb", 2.5f, 1.0f, 0.35f);
        var snowRoof = Snowy("xm_snow_roof", "shingle", "#eef3fa", 2.2f, 1.1f, 0.4f);
        var snowRoofB = Snowy("xm_snow_roof_b", "shingle", "#dde6f0", 2.2f, 1.1f, 0.4f);
        var snowPath = Snowy("xm_snow_path", "sand", "#cfd8e3", 1.4f, 1.3f, 0.42f);
        var snowFlat = Plain("xm_snow_flat", "#f4f8fd", 0.4f);
        var ice = Plain("xm_ice", "#b9e0ef", 0.96f, 0.05f);
        var frostHedge = Snowy("xm_frost_hedge", "leaves", "#a6c8b2", 1.0f, 1.2f, 0.4f, true);
        var snowFlower = Plain("xm_snow_flower", "#eef4fb", 0.4f);
        var frostHill = Snowy("xm_frost_hill", "leaves", "#d3e3db", 1.6f, 0.8f, 0.4f, true);
        var frostCypress = Snowy("xm_frost_cypress", "leaves", "#8cb0a2", 1.6f, 0.8f, 0.4f, true);
        Material winter = null;
        if (byName.TryGetValue("t12_tree", out var treeSrc))
        {
            winter = NewMat("xm_tree_winter", treeSrc.shader.name);
            winter.CopyPropertiesFromMaterial(treeSrc); winter.shaderKeywords = treeSrc.shaderKeywords;
            winter.SetColor("_BaseColor", new Color(0.78f, 0.9f, 0.88f, 1f)); winter.enableInstancing = true;
            EditorUtility.SetDirty(winter);
        }
        var sw = new List<Xmas12Overlay.Swap>();
        void AddSwap(Material snow, Material fast, params string[] from)
        {
            foreach (var n in from) if (byName.TryGetValue(n, out var m) && m != snow) sw.Add(new Xmas12Overlay.Swap { from = m, snowPretty = snow, snowFast = fast ?? snow });
            fadeMats.Add(snow); if (fast != null) fadeMats.Add(fast);
        }
        AddSwap(snowPark, FastOf(snowPark), "t12_grass", "t12_grass_stripe");
        AddSwap(snowHill, FastOf(snowHill), "t12_grass_hill", "t12_field_a", "t12_field_b", "t12_field_c");
        AddSwap(snowBed, FastOf(snowBed), "t12_bed_soil");
        AddSwap(snowSand, FastOf(snowSand), "t12_sand", "t12_dirt");
        AddSwap(snowRoof, FastOf(snowRoof), "t12_shingle_red", "t12_shingle_brown", "t12_shingle_grey", "t12_shingle_tan", "t12_shingle_brown_l", "t12_shingle_grey_l", "t12_hill_roof_red", "t12_hill_roof_terra", "t12_hill_roof_tan");
        AddSwap(snowRoofB, FastOf(snowRoofB), "t12_shingle_green", "t12_shingle_green_l", "t12_hill_roof_slate", "t12_hill_roof_sand", "t12_hill_roof_dusk");
        AddSwap(snowPath, FastOf(snowPath), "t12_path");
        AddSwap(snowFlat, null, "t12_roof_flat");
        AddSwap(ice, null, "t12_water");
        AddSwap(frostHedge, FastOf(frostHedge), "t12_hedge", "t12_hedge_hill");
        AddSwap(frostHedge, FastOf(frostHedge), "t12_flower_yellow", "t12_flower_blue", "t12_flower_purple", "t12_flower_pink", "t12_flower_orange", "t12_flower_white");
        AddSwap(frostHill, FastOf(frostHill), "t12_hill_leaf_a", "t12_hill_leaf_b", "t12_hill_leaf_c", "t12_hill_leaf_warm", "t12_hill_blossom");
        AddSwap(frostCypress, FastOf(frostCypress), "t12_hill_cypress");
        if (winter != null) AddSwap(winter, FastOf(winter), "t12_tree");
        overlay.swaps = sw.ToArray();

        // ---- 2) hide list: the summer bloom beds (poinsettia red stays) ----
        var hide = new SortedSet<string>();
        foreach (var r in hubRend)
            if (!r.name.StartsWith("Fade12_") && r.name.Contains("_flower_") && !r.name.EndsWith("_flower_red")) hide.Add(r.name);
        overlay.hideInSeason = hide.ToArray();

        // ---- 3) the tree, the shops, the library, her home ----
        var treeGo = BuildTree(root, lights);
        TreeHook(treeGo);   // 12X gremlins (GREMART): Xmas12TreeLights on the tree
        var decor = new GameObject("Xmas12Decor").transform; decor.SetParent(root, false);
        var strings = new List<GameObject>();
        foreach (var s in Shops) ShopDecor(decor, s, strings);
        LibraryDecor(decor); HomeDecor(decor);

        // ---- 4) the street: garlands and lights between the lamps, across the street, and the banner on two masts ----
        var lamps = new List<Vector3>();
        foreach (var r in hubRend) if (r.name.StartsWith("Fade12_Lamp_")) lamps.Add(r.bounds.center);
        var kb = new Bld();
        var north = lamps.Where(l => Mathf.Abs(l.z - 16.9f) < 0.6f).OrderBy(l => l.x).ToList();
        var south = lamps.Where(l => Mathf.Abs(l.z - 8.4f) < 0.6f).OrderBy(l => l.x).ToList();
        for (int i = 0; i + 1 < north.Count; i++) if (north[i + 1].x - north[i].x < 13f) Swag(kb, kb, V(north[i].x, 3.35f, 16.72f), V(north[i + 1].x, 3.35f, 16.72f), 0.8f, 0.12f, V(0, 0, -1), false);
        for (int i = 0; i + 1 < south.Count; i++) if (south[i + 1].x - south[i].x < 9f) Swag(kb, kb, V(south[i].x, 3.35f, 8.55f), V(south[i + 1].x, 3.35f, 8.55f), 0.6f, 0.12f, V(0, 0, -1), false);
        foreach (var (xn, xs) in new[] { (-48f, -46f), (-36f, -38f), (-24f, -22f), (-12f, -14f) }) Swag(kb, kb, V(xn, 3.6f, 16.7f), V(xs, 3.6f, 8.6f), 0.9f, 0.13f, V(0, 0, -1), true);
        kb.Make("StringXmas_Street", decor, false);

        var bn = new Bld();
        foreach (float x in new[] { -12f, 0f })
        {
            Rod(bn[mIronD], V(x, 4.4f, 16.9f), V(x, 7.7f, 16.9f), 0.11f);
            bn[mGold].Ball(V(x, 7.85f, 16.9f), Vector3.one * 0.26f, 8);
        }
        {
            float cx = -6f, y = 6.4f, zc = 16.84f;
            bn[mBanner].Box(Matrix4x4.Translate(V(cx, y, zc)), V(11.2f, 1.35f, 0.07f), 0.03f, 0, 1);
            bn[mGold].Box(Matrix4x4.Translate(V(cx, y + 0.66f, zc - 0.02f)), V(11.3f, 0.07f, 0.1f), 0f, 0, 0);
            bn[mGold].Box(Matrix4x4.Translate(V(cx, y - 0.66f, zc - 0.02f)), V(11.3f, 0.07f, 0.1f), 0f, 0, 0);
            foreach (float sx in new[] { -5.6f, 5.6f }) bn[mGold].Box(Matrix4x4.Translate(V(cx + sx, y, zc - 0.02f)), V(0.07f, 1.35f, 0.1f), 0f, 0, 0);
            foreach (float sx in new[] { -12f, 0f }) { Rod(bn[mGold], V(sx, 7.6f, 16.9f), V(cx + (sx < cx ? -5.6f : 5.6f), y + 0.67f, zc), 0.03f); }
            Swag(bn, bn, V(cx - 5.5f, y + 0.74f, zc - 0.08f), V(cx + 5.5f, y + 0.74f, zc - 0.08f), 0.5f, 0.14f, V(0, 0, -1), true);
            Text(decor, "Merry Christmas", V(cx, y, zc - 0.05f), 0f, new Vector2(10.4f, 1.0f), new Color(1f, 0.95f, 0.78f));
        }
        bn.Make("Xmas_Banner", decor, false);

        // ---- 5) snow on what the hub already has (static chunks; and one object per fadeable prop) ----
        StaticSkins(root, hubRend);
        Banks(root, hubRend);
        FadeProps(root, hubRend, fadeMats);
        foreach (var go in root.GetComponentsInChildren<MeshRenderer>(true))
            if (go.name.StartsWith("Fade12_")) foreach (var m in go.sharedMaterials) if (m != null && !fadeMats.Contains(m)) fadeMats.Add(m);

        ParkDecor(root); MarketDecor(decor);

        // ---- 5b) the townspeople in winter clothes (XMASPEOPLE's prefab, when it exists) ----
        var peoplePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/World/Season/Christmas/People/Xmas12People.prefab");
        if (peoplePrefab != null) { var pi = (GameObject)PrefabUtility.InstantiatePrefab(peoplePrefab); pi.transform.SetParent(root, false); }

        // ---- 6) markers other workers read ----
        var car = new GameObject("Xmas12Carolers"); car.transform.SetParent(root, false); car.transform.position = new Vector3(-39f, 0f, 1f);
        GremlinSpots(root, hub);   // 12X gremlins (GREMART): Xmas12_GremlinSpot_1..6
        GiftSpot(root, hub);   // 12X.2 (XMASHOME): Xmas12_GiftSpot, where Xmas12Gift stands the present

        // ---- 7) lights, the fade bank, the overlay ----
        lights.Add(new Xmas12Twinkle.Light { material = mWarm, color = new Color(5.0f, 3.4f, 1.5f), speed = 0.6f, phase = 0f, depth = 0.4f, steady = true });
        lights.Add(new Xmas12Twinkle.Light { material = mWarm2, color = new Color(5.5f, 2.2f, 0.9f), speed = 0.6f, phase = 2f, depth = 0.4f, steady = true });
        lights.Add(new Xmas12Twinkle.Light { material = mFlame, color = new Color(8f, 4.8f, 1.4f), speed = 5f, phase = 0.5f, depth = 0.22f });
        var skipped = new List<string>();
        var bank = FadeBankBuilder.BuildBank(fadeMats.Distinct().Where(m => m != null), FadeDir, BankPath, skipped);
        foreach (var l in lights) l.twin = bank.TwinOf(l.material);
        twinkle.lights = lights.ToArray();
        overlay.fadeBank = bank; overlay.twinkle = twinkle;
        EditorUtility.SetDirty(rootGo);

        // diagnostics for the white blob near the cafe parasols east of the tree (12X.1 polish): lights and emissive renderers in that corner
        foreach (var go in hub.GetRootGameObjects()) foreach (var L in go.GetComponentsInChildren<Light>(true))
        {
            Vector3 q = L.transform.position; if (L.type != LightType.Directional && q.x > 22f && q.x < 42f && q.z > -16f && q.z < 8f) Debug.Log("XMAS12_DIAG light " + L.name + " type=" + L.type + " pos=" + q.ToString("F1") + " range=" + L.range + " intensity=" + L.intensity + " color=" + L.color + " parent=" + (L.transform.parent != null ? L.transform.parent.name : ""));
        }
        void DiagRend(string tag, IEnumerable<Renderer> rs)
        {
            foreach (var r in rs)
            {
                Vector3 q = r.bounds.center; if (q.x < 22f || q.x > 42f || q.z < -16f || q.z > 8f) continue;
                foreach (var m in r.sharedMaterials) if (m != null && m.HasProperty("_EmissionColor") && m.IsKeywordEnabled("_EMISSION") && m.GetColor("_EmissionColor").maxColorComponent > 0.9f)
                    Debug.Log("XMAS12_DIAG " + tag + " " + r.name + " mat=" + m.name + " emission=" + m.GetColor("_EmissionColor") + " center=" + q.ToString("F1") + " size=" + r.bounds.size.ToString("F1"));
            }
        }
        DiagRend("hub", hubRend); DiagRend("overlay", root.GetComponentsInChildren<Renderer>(true));
        EditorSceneManager.CloseScene(hub, true);
        if (File.Exists(ScenePath)) Debug.Log("XMAS12 replacing the scene at " + ScenePath);
        EditorSceneManager.SaveScene(scene, ScenePath);
        Debug.Log("WT_XMAS12_BUILD verts=" + s_Verts + " renderers=" + s_Renderers + " swaps=" + sw.Count + " hidden=" + hide.Count + " bankTwins=" + bank.twins.Length + " bankSkipped=" + (skipped.Count > 0 ? string.Join(",", skipped) : "0")
            + " lights=" + lights.Count + " scene=" + ScenePath);
    }
}
