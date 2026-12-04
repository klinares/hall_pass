// Phase 12.3 (V12C): the kit the Festival and Arena builders share. Editor only. Everything it writes is new and lives under Assets/World/Art12/Venue12C/
// (meshes, lighting settings, profiles, fade banks) or Art12/Materials (v12c_ materials and their fast twins); no live scene, live builder, live material or
// profile is written. It reuses Slice12Kit (rounded boxes, lathes, extrusions, strips, PBR materials, fast twins) and the town's t12_ materials and textures.
//
//   V12C.Group      one mesh per material per group (every piece rounded), Flush() or FlushAs("Fade12_...") for one renderer the follow camera can fade
//   V12C.Rig        sun, probes, reflection probe, post volume and the Venue12Lighting component of a scene; Bake() the progressive lightmapper
//   V12C.Run        runs a step with the 3D pipeline active and puts QualitySettings / GraphicsSettings back byte for byte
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

public static class V12C
{
    /// <summary>Both venues in one Unity session (festival, then arena), each baked.</summary>
    public static void CreateBoth() { Run("V12C.CreateBoth", () => { Festival12Builder.BuildBaked(); Arena12Builder.BuildBaked(); }); }

    public const string PipelinePath = "Assets/World/Settings/UniversalRP_3D.asset";
    public const string VRoot = Root + "/Venue12C", MeshOut = VRoot + "/Meshes", LightOut = VRoot + "/Lighting", SetOut = VRoot + "/Settings", FadeOut = VRoot + "/Fade";
    public const string CharDir = Root + "/Characters/Prefabs";

    public static string Tag = "x";
    public static string Arg(string name)
    {
        var a = Environment.GetCommandLineArgs();
        for (int i = 0; i < a.Length - 1; i++) if (a[i] == name) return a[i + 1];
        return null;
    }
    public static bool Flag(string name) { return Environment.GetCommandLineArgs().Contains(name); }

    // ---------- run wrapper ----------

    public static void Run(string label, Action step)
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

    public static void Folder(string d)
    {
        if (AssetDatabase.IsValidFolder(d)) return;
        string parent = Path.GetDirectoryName(d).Replace('\\', '/');
        Folder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(d));
    }

    // ---------- state ----------

    public static readonly List<Slice12Lighting.MatSet> Sets = new List<Slice12Lighting.MatSet>();
    static readonly Dictionary<Material, Slice12Lighting.MatSet> s_SetOf = new Dictionary<Material, Slice12Lighting.MatSet>();
    static readonly HashSet<string> s_MeshNames = new HashSet<string>();
    static readonly HashSet<string> s_NoTangents = new HashSet<string>();
    public static int Verts, Renderers, SoloCount;
    public static System.Random Rng = new System.Random(1), Look = new System.Random(2);
    public static readonly List<Vector4> Marks = new List<Vector4>();      // x, z, radius: ground taken by something
    public static readonly List<Vector3> Lamps = new List<Vector3>();      // lantern heads (baked point lights)
    public static readonly List<Vector3> Bulbs = new List<Vector3>();      // string-light bulbs
    public static readonly List<(Vector3 p, float yaw)> Benches = new List<(Vector3, float)>();
    public static Transform SceneRoot;

    public static void Begin(string tag, int seed)
    {
        Tag = tag;
        Sets.Clear(); s_SetOf.Clear(); s_MeshNames.Clear(); s_NoTangents.Clear(); Marks.Clear(); Lamps.Clear(); Bulbs.Clear(); Benches.Clear();
        Verts = 0; Renderers = 0; SoloCount = 0;
        Rng = new System.Random(seed); Look = new System.Random(seed * 101 + 7);
        Dirs();
        foreach (var d in new[] { VRoot, MeshOut, LightOut, SetOut, FadeOut }) Folder(d);
        AssetDatabase.Refresh();
        string prefix = "v12" + tag + "_";
        foreach (string guid in AssetDatabase.FindAssets("t:Mesh", new[] { MeshOut }))
        {
            string p = AssetDatabase.GUIDToAssetPath(guid);
            if (Path.GetFileName(p).StartsWith(prefix)) AssetDatabase.DeleteAsset(p);
        }
    }

    public static float Rnd(float a, float b) { return a + (float)Rng.NextDouble() * (b - a); }
    public static int RndI(int a, int b) { return Rng.Next(a, b); }
    public static float LR(float a, float b) { return a + (float)Look.NextDouble() * (b - a); }
    public static int LRI(int a, int b) { return Look.Next(a, b); }

    public static void Mark(Vector3 p, float r) { Marks.Add(new Vector4(p.x, p.z, r, 0)); }
    public static bool Free(Vector3 p, float r)
    {
        foreach (var m in Marks) if (new Vector2(m.x - p.x, m.y - p.z).magnitude < m.z + r) return false;
        return true;
    }

    public static Transform Node(string name, Transform parent = null)
    {
        var g = new GameObject(name);
        if (parent != null) g.transform.SetParent(parent, false);
        return g.transform;
    }

    // ---------- small math ----------

    public static Vector2 V2(float x, float y) { return new Vector2(x, y); }
    public static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }
    public static Matrix4x4 TR(Vector3 p, float yaw = 0f) { return Matrix4x4.TRS(p, Quaternion.Euler(0, yaw, 0), Vector3.one); }
    public static Matrix4x4 At(Matrix4x4 m, Vector3 c) { return m * Matrix4x4.Translate(c); }
    public static Matrix4x4 At(Matrix4x4 m, Vector3 c, Vector3 euler) { return m * Matrix4x4.TRS(c, Quaternion.Euler(euler), Vector3.one); }
    public static Vector3 V3(Matrix4x4 m, float x, float y, float z) { return m.MultiplyPoint3x4(V(x, y, z)); }
    public static Vector3 P3(Matrix4x4 m, Vector3 p) { return m.MultiplyPoint3x4(p); }
    public static int Seg = 1;   // bevel segments (0 on far things)
    public static void Bx(RMB r, Matrix4x4 m, Vector3 c, Vector3 size, float rad, int seg = -1) { if (seg < 0 || seg > Seg) seg = Seg; r.Box(At(m, c), size, rad, 0, rad > 0.0005f && seg > 0 ? seg : 0); }
    public static void BxR(RMB r, Matrix4x4 m, Vector3 c, Vector3 euler, Vector3 size, float rad, int seg = -1) { if (seg < 0 || seg > Seg) seg = Seg; r.Box(At(m, c, euler), size, rad, 0, rad > 0.0005f && seg > 0 ? seg : 0); }
    public static Vector2[] Cyl(float r, float h, float y0 = 0f) { return new[] { V2(0, y0), V2(r, y0), V2(r, y0), V2(r, y0 + h), V2(r, y0 + h), V2(0, y0 + h) }; }
    public static Vector2[] Cone(float r, float h, float y0 = 0f) { return new[] { V2(0, y0), V2(r, y0), V2(r, y0), V2(0, y0 + h) }; }
    public static Vector2[] Disc(float r, float y) { return new[] { V2(r, y), V2(0, y) }; }   // a flat top (the profile runs outer edge to centre: normal up)
    public static Vector2[] Torus(float R, float a, int n = 10)
    {
        var p = new Vector2[n + 1];
        for (int i = 0; i <= n; i++) { float t = -Mathf.PI + 2f * Mathf.PI * i / n; p[i] = V2(R + a * Mathf.Cos(t), a * Mathf.Sin(t)); }
        return p;
    }
    /// <summary>A rod between two points (a rounded box with fully rounded ends), for bars, rails and branches.</summary>
    public static void Rod(RMB r, Vector3 a, Vector3 b, float th, int seg = 1)
    {
        seg = Mathf.Min(seg, 1);
        Vector3 d = b - a; float len = d.magnitude; if (len < 1e-4f) return;
        r.Box(Matrix4x4.TRS((a + b) * 0.5f, Quaternion.LookRotation(d / len, Mathf.Abs(d.y / len) > 0.95f ? Vector3.forward : Vector3.up), Vector3.one), V(th, th, len + th), th * 0.49f, 0, seg);
    }

    // ---------- materials ----------

    public static Material Mat(string name)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/" + name + ".mat");
        if (m == null) throw new Exception("missing material " + name);
        return m;
    }

    /// <summary>Registers a material for the fast tier: its twin is loaded when it exists (the town's materials all have one), made otherwise.</summary>
    public static Material Use(Material day, Material night = null)
    {
        if (day == null || s_SetOf.ContainsKey(day)) return day;
        var s = new Slice12Lighting.MatSet { dayPretty = day };
        s.dayFast = FastOf(day);
        s_SetOf[day] = s; Sets.Add(s);
        return day;
    }

    static Material FastOf(Material src)
    {
        var f = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/Fast/" + src.name + "_fast.mat");
        return f != null ? f : FastTwin(src);
    }

    /// <summary>An existing material by name (t12_, s12_ or one of this kit's v12c_), registered.</summary>
    public static Material E(string name) { return Use(Mat(name)); }
    public static Material P(string name, string tex, string hex, float tile, float nrm = 1f, float smooth = 1f, string albedo = null)
    { return Use(Pbr("v12c_" + name, tex, Hex(hex), tile, nrm, smooth, null, albedo)); }
    public static Material C(string name, string hex, float smooth = 0.35f, float metal = 0f) { return Use(Plain("v12c_" + name, Hex(hex), smooth, metal)); }
    public static Material Glow(string name, string hex, Color emission, float smooth = 0.4f) { return Use(Plain("v12c_" + name, Hex(hex), smooth, 0f, emission)); }
    public static Material Sky(string name, string hdr, float exposure, float rotation, Color tint)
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

    // ---------- groups: one mesh per material per group ----------

    public sealed class Group
    {
        public readonly string name; public readonly Transform parent; public readonly bool lightmapped; public readonly float lmScale; public bool shadows = true;
        readonly Dictionary<Material, RMB> _b = new Dictionary<Material, RMB>();
        readonly List<Material> _order = new List<Material>();
        public Group(string name, Transform parent, bool lightmapped, float lmScale = 1f) { this.name = name; this.parent = parent; this.lightmapped = lightmapped; this.lmScale = lmScale; }
        public RMB this[Material m]
        {
            get
            {
                if (m == null) throw new Exception("null material in group " + name);
                if (!_b.TryGetValue(m, out var r)) { r = new RMB(); _b[m] = r; _order.Add(m); Use(m); }
                return r;
            }
        }
        public bool Empty { get { foreach (var m in _order) if (_b[m].VertexCount > 0) return false; return true; } }

        /// <summary>One object per material (merged scenery: ground, walls, the stage). Transparent ones are never lightmapped.</summary>
        public void Flush()
        {
            foreach (var m in _order)
            {
                var b = _b[m];
                if (b.VertexCount == 0) continue;
                string mn = "v12" + Tag + "_" + name + "_" + m.name.Replace("t12_", "").Replace("v12c_", "");
                for (int i = 2; !s_MeshNames.Add(mn); i++) mn = "v12" + Tag + "_" + name + "_" + m.name.Replace("t12_", "").Replace("v12c_", "") + "_" + i;
                Verts += b.VertexCount; Renderers++;
                bool transparent = m.renderQueue >= 2500;
                var mesh = b.SaveTo(MeshOut, mn, lightmapped && !transparent);
                if (!m.IsKeywordEnabled("_NORMALMAP")) s_NoTangents.Add(mesh.name);
                var g = Object3D(mn.Substring(("v12" + Tag + "_").Length), parent, mesh, new[] { m }, lightmapped && !transparent, shadows && !transparent, lmScale);
                if (transparent) GameObjectUtility.SetStaticEditorFlags(g, 0);
            }
            _b.Clear(); _order.Clear();
        }

        /// <summary>The whole group as ONE object named <paramref name="objName"/> with ONE renderer (a sub-mesh per material), so the follow camera can fade it alone. Transparent materials go to objects of their own.</summary>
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
                string mn = "v12" + Tag + "_" + objName;
                for (int i = 2; !s_MeshNames.Add(mn); i++) mn = "v12" + Tag + "_" + objName + "_" + i;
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
                Verts += mesh.vertexCount; Renderers++;
                var saved = SaveMeshTo(mesh, MeshOut, mn);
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

    public static string Solo(string kind) { SoloCount++; return "Fade12_" + kind + "_" + SoloCount.ToString("00"); }

    // ---------- shared pieces ----------

    public static Material mLeaf1, mLeaf2, mLeaf3, mTree, mTrunk, mIron, mWood, mWoodDark, mWoodWhite, mBrass, mSteel, mCurb, mStone, mBedSoil, mHedge,
        mSand, mPath, mDirt, mGrass, mGrassStripe, mCobble, mCloth, mBulb, mBulbLit, mTrimWhite, mTrimCream, mGlassWin, mGlassShop, mShingleRed, mShingleBrown, mShingleGrey, mShingleTan;
    public static Material cWhite, cBlack, cRed, cYellow, cGreen, cBlue, cPink, cOrange, cPurple, cBrown, cGrey, cTyre, cTeal, cMint, cSkin;
    public static Material[] Flowers;

    /// <summary>Loads the town's shared materials (all exist) and registers them. Call after <see cref="Begin"/>.</summary>
    public static void SharedMaterials()
    {
        mLeaf1 = E("t12_leaf_a"); mLeaf2 = E("t12_leaf_b"); mLeaf3 = E("t12_leaf_c"); mTree = E("t12_tree"); mTrunk = E("t12_trunk");
        mIron = E("t12_iron"); mWood = E("t12_wood"); mWoodDark = E("t12_wood_dark"); mWoodWhite = E("t12_wood_white"); mBrass = E("t12_brass"); mSteel = E("t12_steel");
        mCurb = E("t12_curb"); mStone = E("t12_stone"); mBedSoil = E("t12_bed_soil"); mHedge = E("t12_hedge");
        mSand = E("t12_sand"); mPath = E("t12_path"); mDirt = E("t12_dirt"); mGrass = E("t12_grass"); mGrassStripe = E("t12_grass_stripe"); mCobble = E("t12_cobble");
        mCloth = E("t12_cloth_white"); mBulb = E("t12_bulb"); mBulbLit = E("t12_bulb_lit"); mTrimWhite = E("t12_trim_white"); mTrimCream = E("t12_trim_cream");
        mGlassWin = E("t12_glass_window"); mGlassShop = Mat("t12_glass_shop");
        mShingleRed = E("t12_shingle_red"); mShingleBrown = E("t12_shingle_brown"); mShingleGrey = E("t12_shingle_grey"); mShingleTan = E("t12_shingle_tan");
        cWhite = E("t12_white"); cBlack = E("t12_black"); cRed = E("t12_red"); cYellow = E("t12_yellow"); cGreen = E("t12_green"); cBlue = E("t12_blue");
        cPink = E("t12_pink"); cOrange = E("t12_orange"); cPurple = E("t12_purple"); cBrown = E("t12_brown"); cGrey = E("t12_grey"); cTyre = E("t12_tyre");
        cTeal = E("t12_teal"); cMint = E("t12_mint"); cSkin = E("t12_tan");
        Flowers = new[] { E("t12_flower_red"), E("t12_flower_pink"), E("t12_flower_yellow"), E("t12_flower_purple"), E("t12_flower_white"), E("t12_flower_orange"), E("t12_flower_blue") };
    }

    // tree atlas tiles (2 columns x 4 rows): light / mid / dark foliage in a warm (column 0) and a cool (column 1) green, bark, crown core
    public const int TLight = 0, TMid = 2, TDark = 4, TBark = 6, TCore = 7;
    public static Rect TreeTile(int i)
    {
        float pad = 8f / 512f;
        return new Rect((i % 2) * 0.5f + pad, (i / 2) * 0.25f + pad, 0.5f - 2f * pad, 0.25f - 2f * pad);
    }
    static void TBall(RMB r, Vector3 c, Vector3 scale, int seg, int tile) { int s0 = r.VertexCount; r.Ball(c, scale, seg); r.FitUV(s0, TreeTile(tile)); }

    /// <summary>A round leafy tree, the town's construction (atlas tiles, lumped leaf masses with normals bent out from the crown): trunk, branches, 18 clusters.
    /// With <paramref name="solo"/> it is an object of its own named Fade12_Tree_nn (one renderer, so the follow camera can fade it).</summary>
    public static void Tree(Transform parent, Vector3 p, float s, int seg = 12, bool solo = true, bool lit = false)
    {
        var tg = new Group("tree", parent, false) { shadows = true };
        RMB rm = tg[mTree];
        int cool = LRI(0, 2);
        float th = 4.3f * s; float R = 2.6f * s;
        Vector3 cc = p + V(0, th + 1.9f * s, 0);
        int t0 = rm.VertexCount;
        rm.Lathe(p, new[] { V2(0, 0), V2(0.5f * s, 0), V2(0.5f * s, 0), V2(0.34f * s, 0.6f * s), V2(0.26f * s, th * 0.6f), V2(0.18f * s, th), V2(0, th) }, seg >= 12 ? 9 : 7);
        rm.FitUV(t0, TreeTile(TBark));
        if (seg >= 12)
        {
            for (int i = 0; i < 3; i++)
            {
                int b0 = rm.VertexCount;
                Rod(rm, p + V(0, th * 0.65f, 0), cc + Quaternion.Euler(0, i * 120f + LR(0, 40f), 0) * V(R * 0.55f, LR(-0.4f, 0.4f) * s, 0), 0.17f * s);
                rm.FitUV(b0, TreeTile(TBark));
            }
            int shape = LRI(0, 3);
            float sxz = shape == 1 ? 0.82f : shape == 2 ? 1.2f : 1f, sy = shape == 1 ? 1.3f : shape == 2 ? 0.8f : 1f;
            Vector3 Shape(Vector3 q) { Vector3 d = q - cc; return cc + new Vector3(d.x * sxz, d.y * sy, d.z * sxz); }
            int f0 = rm.VertexCount;
            TBall(rm, cc, V(R * 1.45f * sxz, R * 1.25f * sy, R * 1.45f * sxz), 10, TCore);
            for (int i = 0; i < 18; i++)
            {
                float y = 1f - 2f * (i + 0.5f) / 18, rad = Mathf.Sqrt(1f - y * y), a = i * 137.5f * Mathf.Deg2Rad;
                Vector3 dir = new Vector3(Mathf.Cos(a) * rad, y * 0.8f, Mathf.Sin(a) * rad);
                float r = LR(1.0f, 1.45f) * s, reach = LR(0.75f, 0.95f);
                Vector3 c = cc + dir * R * (reach - 0.22f);
                if (c.y < p.y + th * 0.95f) c.y = p.y + th * 0.95f;
                int tile = y > 0.3f ? TLight : y < -0.3f ? TDark : TMid;
                TBall(rm, Shape(c), V(r * 1.95f, r * 1.75f, r * 1.95f), 10, tile + cool);
            }
            for (int i = 0; i < 10; i++)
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
            int f0 = rm.VertexCount;
            TBall(rm, cc - V(0, 0.7f * s, 0), V(5.0f * s, 3.0f * s, 5.0f * s), 8, TCore);
            for (int i = 0; i < 6; i++)
            {
                float a = i * 137.5f + LR(0, 40f), rr = (i == 0 ? 0f : LR(1.0f, 1.8f)) * s, dy = i == 0 ? 0.3f : LR(-0.5f, 1.0f);
                Vector3 c = cc + Quaternion.Euler(0, a, 0) * V(rr, 0, 0) + V(0, dy * s, 0);
                float r = (i == 0 ? 3.2f : LR(2.0f, 2.6f)) * s;
                int pick = (i + LRI(0, 3)) % 3;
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
        if (solo) tg.FlushAs(Solo("Tree")); else tg.FlushAs("Tree_" + (++SoloCount));
        Mark(p, 1.5f * s);
    }

    /// <summary>A cheap far tree (hills, backdrops): a short trunk and four overlapping masses, six segments.</summary>
    public static void FarTree(Group g, Vector3 p, float s, Material a, Material b, Material c)
    {
        float th = 4.3f * s * 0.5f;
        g[mTrunk].Lathe(p, new[] { V2(0, 0), V2(0.42f * s, 0), V2(0.42f * s, 0), V2(0.18f * s, th), V2(0, th) }, 6);
        Vector3 cc = p + V(0, th + 1.9f * s - 0.0f, 0);
        Material[] m = { a, b, c };
        int[] st = { g[a].VertexCount, g[b].VertexCount, g[c].VertexCount };
        for (int i = 0; i < 4; i++)
        {
            float ang = i * 137.5f + LR(0, 40f), rr = (i == 0 ? 0f : LR(1.1f, 1.8f)) * s;
            Vector3 cp = cc + Quaternion.Euler(0, ang, 0) * V(rr, 0, 0) + V(0, (i == 0 ? 0.4f : LR(-0.5f, 0.8f)) * s, 0);
            float r = (i == 0 ? 3.4f : LR(2.2f, 2.8f)) * s;
            g[m[(i + LRI(0, 3)) % 3]].Ball(cp, V(r, r * 0.9f, r), 6);
        }
        float seed = LR(0f, 6f);
        for (int k = 0; k < 3; k++) { g[m[k]].Lumps(st[k], 0.45f * s, 1.1f / s, seed); g[m[k]].BendNormals(st[k], cc, 0.5f); }
    }

    // ---------- flowers ----------

    // VEN12D: close-camera blooms: a small round bud-and-petal dome (6 sides) instead of the old four-sided cone, and a short rounded bud instead of the tall spike
    public static void Head(RMB r, Vector3 p, float s) { r.Lathe(p, new[] { V2(0, 0), V2(0.85f * s, 0.12f * s), V2(1.0f * s, 0.5f * s), V2(0.62f * s, 0.95f * s), V2(0, 1.1f * s) }, 6); }
    public static void Spike(RMB r, Vector3 p, float s) { r.Lathe(p, new[] { V2(0, 0), V2(0.55f * s, 0.35f * s), V2(0.5f * s, 1.0f * s), V2(0, 1.5f * s) }, 6); }
    public static void Drift(Group g, Vector3 c, float rad, int n, Material col, bool spikes)
    {
        var r = g[col];
        for (int i = 0; i < n; i++)
        {
            float a = LR(0f, 2f * Mathf.PI), dd = rad * Mathf.Sqrt(LR(0f, 1f));
            Vector3 p = c + V(Mathf.Cos(a) * dd, LR(-0.02f, 0.08f) - 0.06f * dd * dd / (rad * rad), Mathf.Sin(a) * dd);
            if (spikes) Spike(r, p, LR(0.07f, 0.1f)); else Head(r, p, LR(0.055f, 0.085f));
        }
    }
    public static void Cluster(Group g, Material col, Vector3 at, Vector3 scale, int seg)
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
    /// <summary>A rounded stone-edged flower bed of drifts of colour with leafy mounds (a kidney or oval, <paramref name="w"/> by <paramref name="d"/>).</summary>
    public static void FlowerBed(Group g, Vector3 c, float w, float d, float yaw = 0f, bool edge = true)
    {
        var m = TR(c, yaw);
        if (edge)
        {
            g[mCurb].Box(At(m, V(0, 0.07f, 0)), V(w + 0.3f, 0.14f, d + 0.3f), 0.06f, 0, 2);
        }
        g[mBedSoil].Box(At(m, V(0, 0.16f, 0)), V(w, 0.1f, d), 0.05f, 0, 2);
        int mounds = Mathf.Max(2, Mathf.RoundToInt(w * d * 0.7f));
        for (int i = 0; i < mounds; i++) g[LRI(0, 2) == 0 ? mLeaf2 : mLeaf1].Ball(P3(m, V(LR(-w / 2f + 0.2f, w / 2f - 0.2f), 0.24f, LR(-d / 2f + 0.2f, d / 2f - 0.2f))), V(LR(0.4f, 0.7f), LR(0.25f, 0.4f), LR(0.4f, 0.7f)), 7);
        int drifts = Mathf.Max(3, Mathf.RoundToInt(w * d * 0.9f));
        for (int i = 0; i < drifts; i++)
        {
            Material col = Flowers[LRI(0, Flowers.Length)];
            Vector3 q = P3(m, V(LR(-w / 2f + 0.25f, w / 2f - 0.25f), 0.26f, LR(-d / 2f + 0.25f, d / 2f - 0.25f)));
            Drift(g, q, LR(0.22f, 0.4f), LRI(10, 15), col, LRI(0, 5) == 0);
        }
        Mark(c, Mathf.Max(w, d) * 0.55f);
    }

    // ---------- street furniture ----------

    public static void Lamp(Group g, Vector3 p, Material lantern, bool record = true)
    {
        var m = TR(p);
        g[mIron].Lathe(m, new[] { V2(0, 0), V2(0.24f, 0), V2(0.24f, 0), V2(0.22f, 0.35f), V2(0.12f, 0.5f), V2(0.1f, 0.9f), V2(0.07f, 1.0f), V2(0.07f, 3.3f), V2(0.12f, 3.4f), V2(0.12f, 3.4f), V2(0, 3.4f) }, 10);
        Bx(g[mIron], m, V(0, 3.45f, 0), V(0.34f, 0.1f, 0.34f), 0.04f);
        foreach (var (x, z) in new[] { (-0.16f, -0.16f), (0.16f, -0.16f), (-0.16f, 0.16f), (0.16f, 0.16f) }) Bx(g[mIron], m, V(x, 3.75f, z), V(0.04f, 0.5f, 0.04f), 0.015f, 1);
        g[lantern].Box(At(m, V(0, 3.75f, 0)), V(0.28f, 0.46f, 0.28f), 0.05f, 0, 2);
        g[mIron].Lathe(At(m, V(0, 3.98f, 0), V(0, 45, 0)), Cone(0.32f, 0.3f), 4);
        g[mIron].Ball(P3(m, V(0, 4.32f, 0)), Vector3.one * 0.12f, 8);
        if (record) Lamps.Add(p + V(0, 3.72f, 0));
        Mark(p, 0.8f);
    }

    public static void Bench(Group g, Vector3 p, float yaw)
    {
        var m = TR(p, yaw);
        Benches.Add((p, yaw));
        for (int i = 0; i < 3; i++) Bx(g[mWood], m, V(0, 0.46f, 0.18f - i * 0.15f), V(1.7f, 0.05f, 0.12f), 0.02f);
        for (int i = 0; i < 2; i++) Bx(g[mWood], m, V(0, 0.66f + i * 0.17f, -0.2f), V(1.7f, 0.12f, 0.045f), 0.02f);
        foreach (float x in new[] { -0.7f, 0.7f })
        {
            Bx(g[mIron], m, V(x, 0.22f, 0.12f), V(0.06f, 0.44f, 0.06f), 0.03f);
            Bx(g[mIron], m, V(x, 0.22f, -0.18f), V(0.06f, 0.44f, 0.06f), 0.03f);
            Bx(g[mIron], m, V(x, 0.43f, -0.02f), V(0.06f, 0.05f, 0.5f), 0.025f);
            Bx(g[mIron], m, V(x, 0.72f, -0.22f), V(0.05f, 0.5f, 0.05f), 0.025f);
            Bx(g[mIron], m, V(x, 0.6f, 0.02f), V(0.05f, 0.05f, 0.4f), 0.025f);
        }
        Mark(p, 1.1f);
    }

    public static void Bin(Group g, Vector3 p)
    {
        g[cGreen].Lathe(p, new[] { V2(0, 0), V2(0.26f, 0), V2(0.26f, 0), V2(0.3f, 0.85f), V2(0.32f, 0.9f), V2(0.32f, 0.9f), V2(0, 0.9f) }, 12);
        g[mIron].Lathe(p + V(0, 0.9f, 0), Cyl(0.33f, 0.06f), 12);
        Mark(p, 0.5f);
    }

    public static void Pot(Group g, Vector3 p, float s)
    {
        g[cOrange].Lathe(p, new[] { V2(0, 0), V2(0.2f * s, 0), V2(0.2f * s, 0), V2(0.28f * s, 0.45f * s), V2(0.3f * s, 0.5f * s), V2(0.3f * s, 0.5f * s), V2(0, 0.5f * s) }, 12);
        g[mLeaf1].Ball(p + V(0, 0.75f * s, 0), Vector3.one * 0.6f * s, 10);
        for (int i = 0; i < 4; i++) Cluster(g, Flowers[LRI(0, Flowers.Length)], p + V(LR(-0.2f, 0.2f) * s, LR(0.8f, 1.0f) * s, LR(-0.2f, 0.2f) * s), Vector3.one * 0.16f, 6);
        Mark(p, 0.5f);
    }

    public static void Hedge(Group g, Vector3 a, Vector3 b, float h, float th)
    {
        Vector3 d = b - a; float len = d.magnitude; if (len < 0.1f) return;
        g[mHedge].Box(Matrix4x4.TRS((a + b) / 2f + V(0, h / 2f, 0), Quaternion.LookRotation(d / len), Vector3.one), V(th, h, len), Mathf.Min(th, h) * 0.35f, 0, 3);
        int n = Mathf.RoundToInt(len / 0.9f);
        for (int i = 0; i < n; i++)
        {
            Vector3 p = Vector3.Lerp(a, b, (i + 0.5f) / n) + V(LR(-0.1f, 0.1f), h - 0.05f, LR(-0.1f, 0.1f));
            g[i % 3 == 0 ? mLeaf2 : mHedge].Ball(p, V(th * 1.05f, 0.6f, th * 1.05f) * LR(0.9f, 1.15f), 8);
        }
        for (float u = 0.5f; u < len; u += 1f) Mark(Vector3.Lerp(a, b, u / len), th);
    }

    /// <summary>A line of string lights (wire as thin rods, glowing bulbs) sagging between two points.</summary>
    public static void StringLights(Group g, Vector3 a, Vector3 b, float sag, Material bulb, Material wire, float step = 0.6f)
    {
        float len = (b - a).magnitude; int n = Mathf.Max(2, Mathf.RoundToInt(len / step));
        Vector3 prev = a;
        for (int i = 1; i <= n; i++)
        {
            float u = i / (float)n;
            Vector3 p = Vector3.Lerp(a, b, u) - V(0, sag * 4f * u * (1f - u), 0);
            Rod(g[wire], prev, p, 0.015f, 1);
            if (i < n) { g[bulb].Ball(p - V(0, 0.08f, 0), V(0.1f, 0.13f, 0.1f), 6); Bulbs.Add(p); }
            prev = p;
        }
    }

    /// <summary>Bunting: small triangular flags (flat, two-sided) on a sagging cord. <paramref name="cols"/> are the flag materials in turn.</summary>
    public static void Bunting(Group g, Vector3 a, Vector3 b, float sag, Material cord, Material[] cols, float fw = 0.4f, float fh = 0.48f)
    {
        float len = (b - a).magnitude; int n = Mathf.Max(3, Mathf.RoundToInt(len / (fw * 1.25f)));
        Vector3 prev = a;
        for (int i = 1; i <= n * 2; i++)
        {
            float u = i / (n * 2f);
            Vector3 p = Vector3.Lerp(a, b, u) - V(0, sag * 4f * u * (1f - u), 0);
            Rod(g[cord], prev, p, 0.012f, 1);
            prev = p;
        }
        Vector3 along = (b - a).normalized;
        float yaw = Mathf.Atan2(along.x, along.z) * Mathf.Rad2Deg;
        for (int i = 0; i < n; i++)
        {
            float u = (i + 0.5f) / n;
            Vector3 p = Vector3.Lerp(a, b, u) - V(0, sag * 4f * u * (1f - u), 0);
            var m = Matrix4x4.TRS(p, Quaternion.Euler(0, yaw + 90f, 0), Vector3.one);   // local x runs across the cord, +y up: the flag hangs below
            var poly = new[] { V2(fw / 2f, 0), V2(0, -fh), V2(-fw / 2f, 0) };
            g[cols[i % cols.Length]].Extrude(m, new[] { V2(-fw / 2f, 0), V2(0, -fh), V2(fw / 2f, 0) }, 0.012f);
        }
    }

    // ---------- people ----------

    /// <summary>The CHAR12 prefab for a name (Crew12_Mint/Orange/Yellow, Folk12_Mom/Dad/Grandma/Grandpa/Boy/Kid), or the mint crew when missing.</summary>
    public static GameObject Person(string n)
    {
        var g = AssetDatabase.LoadAssetAtPath<GameObject>(CharDir + "/" + n + ".prefab");
        if (g == null) g = AssetDatabase.LoadAssetAtPath<GameObject>(CharDir + "/Crew12_Mint.prefab");
        return g;
    }

    /// <summary>Everything under a moving root (a wheel, a spinning cube, a sweeping head) is not static: no bake, lit by probes.</summary>
    public static void Dynamic(Transform root)
    {
        foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
        {
            GameObjectUtility.SetStaticEditorFlags(r.gameObject, 0);
            r.receiveGI = ReceiveGI.LightProbes; r.lightProbeUsage = LightProbeUsage.BlendProbes;
        }
    }


    // ---------- flat pieces: no two at one height (StabilityTests.EveryPlace_NoTwoFlatGroundPiecesShareAHeight) ----------

    static bool IsOpaqueMat(Material m) { return m != null && (!m.HasProperty("_Surface") || m.GetFloat("_Surface") < 0.5f); }

    /// <summary>The flat-facing triangles (|normal y| over 0.9, tops and undersides) of a renderer in world space.</summary>
    static List<Vector3[]> FlatTris(MeshRenderer r)
    {
        var list = new List<Vector3[]>();
        var mf = r.GetComponent<MeshFilter>();
        if (mf == null || mf.sharedMesh == null) return list;
        Vector3[] v = mf.sharedMesh.vertices; int[] t = mf.sharedMesh.triangles;
        Matrix4x4 m = r.transform.localToWorldMatrix;
        for (int i = 0; i + 2 < t.Length; i += 3)
        {
            Vector3 a = m.MultiplyPoint3x4(v[t[i]]), b = m.MultiplyPoint3x4(v[t[i + 1]]), c = m.MultiplyPoint3x4(v[t[i + 2]]);
            Vector3 n = Vector3.Cross(b - a, c - a).normalized;
            if (Mathf.Abs(n.y) > 0.9f) list.Add(new[] { a, b, c });
        }
        return list;
    }

    static bool InsideTri(Vector3[] tri, float x, float z, out float y)
    {
        float d = (tri[1].z - tri[2].z) * (tri[0].x - tri[2].x) + (tri[2].x - tri[1].x) * (tri[0].z - tri[2].z);
        y = 0f;
        if (Mathf.Abs(d) < 1e-9f) return false;
        float l1 = ((tri[1].z - tri[2].z) * (x - tri[2].x) + (tri[2].x - tri[1].x) * (z - tri[2].z)) / d;
        float l2 = ((tri[2].z - tri[0].z) * (x - tri[2].x) + (tri[0].x - tri[2].x) * (z - tri[2].z)) / d;
        float l3 = 1f - l1 - l2;
        if (l1 < 0f || l2 < 0f || l3 < 0f) return false;
        y = l1 * tri[0].y + l2 * tri[1].y + l3 * tri[2].y;
        return true;
    }

    static List<Vector3[]> Reaching(List<Vector3[]> src, float x0, float x1, float z0, float z1)
    {
        var l = new List<Vector3[]>();
        foreach (var t in src)
            if (Mathf.Max(t[0].x, t[1].x, t[2].x) >= x0 && Mathf.Min(t[0].x, t[1].x, t[2].x) <= x1 && Mathf.Max(t[0].z, t[1].z, t[2].z) >= z0 && Mathf.Min(t[0].z, t[1].z, t[2].z) <= z1) l.Add(t);
        return l;
    }

    /// <summary>The area (m2) over which two flat pieces share a height within 12 mm; <paramref name="dya"/> and <paramref name="dyb"/> lift the pieces as if they had moved.</summary>
    static float FlatOverlap(MeshRenderer ra, List<Vector3[]> ta, float dya, MeshRenderer rb, List<Vector3[]> tb, float dyb)
    {
        Bounds a = ra.bounds, b = rb.bounds;
        float x0 = Mathf.Max(a.min.x, b.min.x), x1 = Mathf.Min(a.max.x, b.max.x), z0 = Mathf.Max(a.min.z, b.min.z), z1 = Mathf.Min(a.max.z, b.max.z);
        if (x1 - x0 <= 0.05f || z1 - z0 <= 0.05f) return 0f;
        var fa = Reaching(ta, x0, x1, z0, z1); var fb = Reaching(tb, x0, x1, z0, z1);
        if (fa.Count == 0 || fb.Count == 0) return 0f;
        int bad = 0;
        for (float x = x0 + 0.025f; x < x1; x += 0.05f)
            for (float z = z0 + 0.025f; z < z1; z += 0.05f)
            {
                float ya = 0f, yb = 0f; bool ina = false, inb = false;
                foreach (var t in fa) if (InsideTri(t, x, z, out ya)) { ina = true; break; }
                if (!ina) continue;
                foreach (var t in fb) if (InsideTri(t, x, z, out yb)) { inb = true; break; }
                if (inb && Mathf.Abs((ya + dya) - (yb + dyb)) < 0.012f) bad++;
            }
        return bad * 0.0025f;
    }

    /// <summary>
    /// Flat opaque pieces (under 0.1 m tall, low, over 0.2 m across) that share a height over more than 0.2 m2 z-fight (two surfaces, or a top and an underside, at one
    /// height). The rule of the stability test is applied to the scene just built, one piece at a time: the pieces that are not ours stay, then ours go in from the
    /// biggest footprint down, each lifted by the fewest 13 mm steps that clear every piece placed before it. A piece's object moves (the mesh is not touched, so the
    /// lightmap UVs stay valid); run it before the bake.
    /// </summary>
    public static void SeparateFlat(Transform mine, params string[] stay)
    {
        var flat = new List<MeshRenderer>(); var tris = new Dictionary<MeshRenderer, List<Vector3[]>>();
        foreach (var r in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            if (!r.enabled || r.shadowCastingMode == ShadowCastingMode.ShadowsOnly) continue;
            Bounds b = r.bounds;
            if (b.size.y > 0.1f || b.min.y > 0.5f || b.size.x < 0.2f || b.size.z < 0.2f) continue;
            if (!IsOpaqueMat(r.sharedMaterial)) continue;
            var t = FlatTris(r);
            if (t.Count == 0) continue;
            flat.Add(r); tris[r] = t;
        }
        var placed = new List<MeshRenderer>(); var dy = new Dictionary<MeshRenderer, float>();
        foreach (var r in flat) if (!r.transform.IsChildOf(mine)) { placed.Add(r); dy[r] = 0f; }
        // the pieces named in <stay> (a boardwalk) keep their height and the rest give way to them; then the lowest layers first (decals on top lift, bases stay), bigger footprints first
        Func<MeshRenderer, float> top = r => tris[r].Max(t => Mathf.Max(t[0].y, t[1].y, t[2].y));
        var ours = flat.Where(r => r.transform.IsChildOf(mine)).OrderByDescending(r => stay.Any(n => r.name.Contains(n)) ? 1 : 0).ThenBy(r => Mathf.Round(top(r) * 100f)).ThenByDescending(r => r.bounds.size.x * r.bounds.size.z).ToList();
        int lifted = 0, stuck = 0; var log = new List<string>();
        float[] steps = { 0f, 0.013f, -0.013f, 0.026f, -0.026f, 0.039f, -0.039f, 0.052f, -0.052f, 0.065f };
        foreach (var p in ours)
        {
            float d = 0f; bool ok = false, any = false; string partner = null;
            float tp = top(p);
            foreach (float st in steps)
            {
                if ((st < 0f && tp + st < 0.012f) || (st > 0f && tp + st > 0.09f)) continue;   // keep it over the grass and under her shoes
                any = true; d = st; ok = true;
                foreach (var q in placed)
                    if (FlatOverlap(p, tris[p], d, q, tris[q], dy[q]) > 0.2f) { ok = false; if (st == 0f) partner = q.name + (q.transform.IsChildOf(mine) ? "" : "(live)"); break; }
                if (ok) break;
            }
            if (!ok) { stuck++; d = 0f; }
            if (d != 0f) { Vector3 pos = p.transform.position; pos.y += d; p.transform.position = pos; lifted++; log.Add(p.name + ":" + Mathf.RoundToInt(d * 1000f) + " vs " + partner); }
            dy[p] = d; placed.Add(p);
        }
        Debug.Log("WT_V12C_FLAT flat_pieces=" + flat.Count + " ours=" + ours.Count + " lifted=" + lifted + " stuck=" + stuck + " (" + string.Join(",", log) + ")");
    }

    // ---------- scene helpers ----------

    public static Transform FindRoot(string name)
    {
        foreach (var g in SceneManager.GetActiveScene().GetRootGameObjects()) if (g.name == name) return g.transform;
        return null;
    }

    public static int Kill(Transform parent, Func<Transform, bool> keep)
    {
        var doomed = new List<GameObject>();
        foreach (Transform c in parent) if (!keep(c)) doomed.Add(c.gameObject);
        foreach (var g in doomed) UnityEngine.Object.DestroyImmediate(g);
        return doomed.Count;
    }

    // ---------- lighting ----------

    public sealed class LightSpec
    {
        public Material sky; public Color sunColor; public float sunIntensity; public Vector3 sunEuler; public float shadowStrength = 0.9f;
        public float ambient = 1f; public Color fog; public float fogStart = 50f, fogEnd = 300f;
        public Bounds probeBounds; public float probeStep = 3f; public float[] probeHeights = { 0.7f, 2.4f };
        public Vector3 reflectPos, reflectSize; public bool moon;
        public List<(Vector3 p, Color c, float intensity, float range)> points = new List<(Vector3, Color, float, float)>();
        public Func<VolumeProfile> profile;
        public float shadowDistance = 38f;
    }

    public sealed class Rig { public Light sun; public ReflectionProbe probe; public Volume post; public VolumeProfile profile; public Venue12Lighting comp; }

    public static Rig MakeLighting(LightSpec s)
    {
        var rig = new Rig();
        var lights = Node("Lighting12");
        // the scene's own Sun (a root object from the live builder) becomes the key light: Mixed, soft, real-time direct light, baked bounce
        GameObject sunGo = null;
        foreach (var go in SceneManager.GetActiveScene().GetRootGameObjects()) if (go.name == "Sun") sunGo = go;
        if (sunGo == null) sunGo = new GameObject("Sun");
        sunGo.transform.SetParent(lights, false);
        sunGo.transform.rotation = Quaternion.Euler(s.sunEuler);
        var l = sunGo.GetComponent<Light>() ?? sunGo.AddComponent<Light>();
        l.type = LightType.Directional; l.color = s.sunColor; l.intensity = s.sunIntensity;
        l.shadows = LightShadows.Soft; l.shadowStrength = s.shadowStrength; l.shadowBias = 0.05f; l.shadowNormalBias = 0.4f;
        l.lightmapBakeType = LightmapBakeType.Mixed; l.bounceIntensity = 1f;
        var data = sunGo.GetComponent<UniversalAdditionalLightData>() ?? sunGo.AddComponent<UniversalAdditionalLightData>();
        data.softShadowQuality = SoftShadowQuality.High;
        rig.sun = l;
        RenderSettings.sun = l;

        if (s.points.Count > 0)
        {
            var pl = Node("BakedLights", lights);
            foreach (var q in s.points)
            {
                var g = new GameObject("BakedLight"); g.transform.SetParent(pl, false); g.transform.position = q.p;
                var pt = g.AddComponent<Light>();
                pt.type = LightType.Point; pt.color = q.c; pt.intensity = q.intensity; pt.range = q.range;
                pt.lightmapBakeType = LightmapBakeType.Baked; pt.shadows = LightShadows.Soft; pt.shadowRadius = 0.15f; pt.bounceIntensity = 1f;
            }
        }
        var lpg = Node("LightProbes", lights).gameObject.AddComponent<LightProbeGroup>();
        var pts = new List<Vector3>();
        Bounds pb = s.probeBounds;
        for (float x = pb.min.x; x <= pb.max.x + 0.01f; x += s.probeStep)
            for (float z = pb.min.z; z <= pb.max.z + 0.01f; z += s.probeStep)
                foreach (float y in s.probeHeights) pts.Add(V(x, y, z));
        lpg.probePositions = pts.ToArray();
        var rp = Node("ReflectionProbe", lights).gameObject.AddComponent<ReflectionProbe>();
        rp.transform.position = s.reflectPos;
        rp.mode = ReflectionProbeMode.Baked; rp.size = s.reflectSize; rp.resolution = 128; rp.hdr = true; rp.boxProjection = false; rp.importance = 1;
        rig.probe = rp;
        rig.profile = s.profile();
        // the scene's own Post Volume (a root object) takes the new profile
        Volume vol = null;
        foreach (var go in SceneManager.GetActiveScene().GetRootGameObjects()) if (go.name == "Post Volume") vol = go.GetComponent<Volume>();
        if (vol == null) { vol = Node("Post Volume").gameObject.AddComponent<Volume>(); }
        vol.isGlobal = true; vol.priority = 10f; vol.sharedProfile = rig.profile;
        rig.post = vol;

        RenderSettings.skybox = s.sky;
        RenderSettings.ambientMode = AmbientMode.Skybox; RenderSettings.ambientIntensity = s.ambient;
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox; RenderSettings.defaultReflectionResolution = 128; RenderSettings.reflectionIntensity = 1f;
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogColor = s.fog; RenderSettings.fogStartDistance = s.fogStart; RenderSettings.fogEndDistance = s.fogEnd;

        var comp = Node("Venue12").gameObject.AddComponent<Venue12Lighting>();
        comp.probe = rp; comp.sun = l; comp.materials = Sets.ToArray(); comp.shadowDistance = s.shadowDistance;
        rig.comp = comp;
        return rig;
    }

    public static LightingSettings BakeSettings(string name, float res)
    {
        string path = LightOut + "/" + name + ".lighting";
        var s = AssetDatabase.LoadAssetAtPath<LightingSettings>(path);
        if (s == null) { s = new LightingSettings { name = name }; AssetDatabase.CreateAsset(s, path); }
        s.bakedGI = true; s.realtimeGI = false;
        s.mixedBakeMode = MixedLightingMode.IndirectOnly;
        s.lightmapper = Flag("-cpuBake") ? LightingSettings.Lightmapper.ProgressiveCPU : LightingSettings.Lightmapper.ProgressiveGPU;
        s.lightmapResolution = res;
        s.lightmapPadding = 4; s.lightmapMaxSize = 512;
        s.directionalityMode = LightmapsMode.NonDirectional;
        s.lightmapCompression = LightmapCompression.NormalQuality;
        s.ao = true; s.aoMaxDistance = 2.0f; s.aoExponentIndirect = 1.8f; s.aoExponentDirect = 0f;
        s.maxBounces = 2;
        s.directSampleCount = 32; s.indirectSampleCount = int.Parse(Arg("-lmSamples") ?? "256"); s.environmentSampleCount = 256;
        s.filteringMode = LightingSettings.FilterMode.Auto;
        EditorUtility.SetDirty(s);
        return s;
    }

    public static void Bake(string settingsName, float res)
    {
        Lightmapping.lightingSettings = BakeSettings(settingsName, res);
        var t0 = DateTime.Now;
        if (!Lightmapping.Bake()) throw new Exception("bake failed");
        Debug.Log("WT_V12C bake " + (DateTime.Now - t0).TotalSeconds.ToString("0") + " s, lightmaps " + LightmapSettings.lightmaps.Length
            + " size " + (LightmapSettings.lightmaps.Length > 0 && LightmapSettings.lightmaps[0].lightmapColor != null ? LightmapSettings.lightmaps[0].lightmapColor.width : 0)
            + ", probes " + (LightmapSettings.lightProbes != null ? LightmapSettings.lightProbes.count : 0));
    }

    /// <summary>Every saved mesh of this venue becomes non-readable and compressed in the build (as the town's).</summary>
    public static void FinishMeshes()
    {
        string prefix = "v12" + Tag + "_";
        int n = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:Mesh", new[] { MeshOut }))
        {
            string p = AssetDatabase.GUIDToAssetPath(guid);
            if (!Path.GetFileName(p).StartsWith(prefix)) continue;
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(p);
            if (mesh == null) continue;
            if (s_NoTangents.Contains(mesh.name) && mesh.tangents.Length > 0) mesh.tangents = null;
            var so = new SerializedObject(mesh);
            so.FindProperty("m_IsReadable").boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();
            bool wide = mesh.bounds.size.x > 60f || mesh.bounds.size.z > 60f;
            MeshUtility.SetMeshCompression(mesh, wide ? ModelImporterMeshCompression.Low : ModelImporterMeshCompression.Medium);
            EditorUtility.SetDirty(mesh);
            n++;
        }
        AssetDatabase.SaveAssets();
        Debug.Log("WT_V12C_MESHES nonreadable=" + n);
    }

    public static void SaveScene(Scene scene, string path)
    {
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene, path)) throw new Exception("could not save " + path);
        if (File.ReadAllText(path).Contains("--- !u!115 ")) throw new Exception(path + " has an embedded MonoScript");
    }

    /// <summary>Makes a fresh copy of a live place scene and opens it (the live file is only read).</summary>
    public static Scene OpenCopy(string source, string dest)
    {
        if (File.Exists(dest)) AssetDatabase.DeleteAsset(dest);
        string lightFolder = dest.Substring(0, dest.Length - ".unity".Length);
        if (AssetDatabase.IsValidFolder(lightFolder)) AssetDatabase.DeleteAsset(lightFolder);
        if (!AssetDatabase.CopyAsset(source, dest)) throw new Exception("could not copy " + source);
        return EditorSceneManager.OpenScene(dest, OpenSceneMode.Single);
    }

    /// <summary>Shadow casters wider than 150 m are turned off (a light-space depth range that wide kills every shadow).</summary>
    public static void WideCastersOff()
    {
        int off = 0;
        foreach (var r in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (r.shadowCastingMode == ShadowCastingMode.Off) continue;
            Vector3 sz = r.bounds.size;
            if (sz.x > 150f || sz.z > 150f) { r.shadowCastingMode = ShadowCastingMode.Off; off++; }
        }
        Debug.Log("WT_V12C_SHADOWS wide_casters_off=" + off);
    }

    /// <summary>Fade bank for the Fade12_ objects: transparent twins of their materials (and of the fast twins), so the follow camera fades them smoothly.</summary>
    public static FadeBank MakeFadeBank(Scene scene, FollowCamera follow, string tag, out int fadeable)
    {
        var mats = new List<Material>();
        fadeable = 0;
        foreach (var r in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            if (r.gameObject.scene != scene || !r.name.StartsWith("Fade12_")) continue;
            fadeable++;
            foreach (Material m in r.sharedMaterials)
            {
                mats.Add(m);
                if (m != null && s_SetOf.TryGetValue(m, out var set)) { mats.Add(set.nightPretty); mats.Add(set.dayFast); mats.Add(set.nightFast); }
            }
        }
        if (fadeable == 0) return null;
        var skipped = new List<string>();
        var bank = FadeBankBuilder.BuildBank(mats, FadeOut + "/" + tag, FadeOut + "/FadeBank_" + tag + ".asset", skipped);
        Debug.Log("WT_V12C_FADE " + tag + " fadeable=" + fadeable + " twins=" + bank.twins.Length + " skipped=" + (skipped.Count > 0 ? string.Join(",", skipped) : "0"));
        return bank;
    }
}
