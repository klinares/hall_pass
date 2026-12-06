// Stage 12.4 (FURNB): the home furniture of the categories plants, posters, bellatrix (riff), decor and stage in the polished animated-film look.
// Same ids, same footprint (W x D cells of 0.5 m), same height H and layer as the old pieces (HomeCatalogue, Assets/World/Prefabs/Home/furn_<key>.prefab).
// Output (all under Assets/World/Art12/Home/Furniture): Resources/Furn12/furn12_<key>.prefab (the lookup HomeStock.PrefabOf tries first when the home switch is on),
// B/Meshes, B/Materials, B/Textures. Nothing outside that folder is touched; no real-time light is added (glowing pieces are emissive, the room's bloom does the rest).
//
//   Unity.exe -batchmode -projectPath world_tour_unity -buildTarget WebGL -executeMethod Furn12BuilderB.CreateAll
//   Unity.exe -batchmode -projectPath world_tour_unity -buildTarget WebGL -executeMethod Furn12BuilderB.Preview [-previewOut <dir>]   (editor stills: sheets and close-ups)
//
// A piece's prefab has its pivot at the middle of its footprint on the floor and faces south (-z); a wall piece hangs on the wall plane z = +0.25 (the back of its
// one cell row) and faces -z. Meshes are made in code (Slice12Kit.RMB rounded boxes and lathes, plus tubes, leaves and surfaces from the Pc class below).
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using WorldTour.Core.Meta;
using RMB = Slice12Kit.RMB;

public static partial class Furn12BuilderB
{
    public const string Root = "Assets/World/Art12/Home/Furniture";
    public const string ResDir = Root + "/Resources/Furn12";
    public const string BDir = Root + "/B", MatDir = BDir + "/Materials", MeshDir = BDir + "/Meshes", TexDir = BDir + "/Textures";
    const string PipelinePath = "Assets/World/Settings/UniversalRP_3D.asset";
    public const string OldDir = "Assets/World/Prefabs/Home";

    /// <summary>The keys this worker owns, in catalogue order: plants, posters, bellatrix, decor, stage.</summary>
    public static readonly string[] Keys =
    {
        "cactus", "cactus_small", "cactus_tiny", "bush", "tree", "fern", "flowers",
        "poster_heart", "poster_star", "poster_note", "poster_hills", "poster_guitar", "poster_map",
        "riff_bed", "riff_cushion", "riff_house", "riff_bowls", "riff_toys",
        "jar_big", "jar_small", "menu", "globe", "trophy", "speaker", "keys", "drums", "tank",
        "spot_light", "light_bar", "mirror_ball", "light_tree", "neon_star",
    };

    static readonly Dictionary<string, Action<Pc>> Make = new Dictionary<string, Action<Pc>>();
    static readonly List<string> s_Report = new List<string>();

    static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }
    static Color H(string hex) { return Slice12Kit.Hex(hex); }
    static string Arg(string name)
    {
        var a = Environment.GetCommandLineArgs();
        for (int i = 0; i < a.Length - 1; i++) if (a[i] == name) return a[i + 1];
        return null;
    }

    // ================================================================ entry points

    public static void CreateAll() { Run("Furn12BuilderB.CreateAll", () => { Prepare(); BuildAll(); }); }
    public static void Preview() { Run("Furn12BuilderB.Preview", () => { Prepare(); Stills(); }); }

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

    // ================================================================ building every piece

    static bool s_Ready;

    static void Prepare()
    {
        if (s_Ready) return;
        foreach (var d in new[] { ResDir, MatDir, MeshDir, TexDir }) Folder(d);
        MakeTextures();
        MakeMaterials();
        RegisterPlants(); RegisterPosters(); RegisterRiff(); RegisterDecor(); RegisterStage();
        s_Ready = true;
    }

    static void BuildAll()
    {
        s_Report.Clear();
        int total = 0;
        foreach (string key in Keys)
        {
            if (!Make.ContainsKey(key)) { Debug.LogError("WT_FURN12B no builder for " + key); continue; }
            HomePiece hp = HomeCatalogue.ById("furn:" + key);
            var pc = new Pc(key);
            try { Make[key](pc); }
            catch (Exception e) { Debug.LogError("WT_FURN12B piece " + key + ": " + e); continue; }
            SavePiece(pc, hp);
            total += pc.B.VertexCount;
            s_Report.Add(key + "=" + pc.B.VertexCount);
        }
        Debug.Log("WT_FURN12B built=" + s_Report.Count + " verts_total=" + total + " " + string.Join(",", s_Report));
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    static void SavePiece(Pc pc, HomePiece hp)
    {
        Mesh mesh = pc.B.Build("furn12_" + pc.Key, false);
        mesh = Slice12Kit.SaveMeshTo(mesh, MeshDir, "furn12_" + pc.Key);
        var root = new GameObject("furn12_" + pc.Key);
        var body = new GameObject("Body");
        body.transform.SetParent(root.transform, false);
        body.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mr = body.AddComponent<MeshRenderer>();
        mr.sharedMaterials = pc.Mats.ToArray();
        mr.shadowCastingMode = ShadowCastingMode.On;
        mr.receiveShadows = true;
        mr.lightProbeUsage = LightProbeUsage.BlendProbes;
        // a soft contact shadow under every floor piece (the town's blob, URP Unlit, transparent): it grounds the piece in the room
        if (hp != null && hp.Layer == HomeLayer.Floor && pc.ContactSize.x > 0f)
        {
            var cs = new GameObject("Contact");
            cs.transform.SetParent(root.transform, false);
            var rb = new RMB();
            float hx = pc.ContactSize.x * 0.5f, hz = pc.ContactSize.y * 0.5f;
            var q = new Mesh { name = "furn12_" + pc.Key + "_contact" };
            q.vertices = new[] { V(-hx, 0.006f, -hz), V(hx, 0.006f, -hz), V(-hx, 0.006f, hz), V(hx, 0.006f, hz) };
            q.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
            q.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
            q.triangles = new[] { 0, 2, 1, 1, 2, 3 };
            q.RecalculateBounds();
            q = Slice12Kit.SaveMeshTo(q, MeshDir, "furn12_" + pc.Key + "_contact");
            cs.AddComponent<MeshFilter>().sharedMesh = q;
            var cr = cs.AddComponent<MeshRenderer>();
            cr.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/World/Art12/Materials/s12_contact_shadow.mat");
            cr.shadowCastingMode = ShadowCastingMode.Off; cr.receiveShadows = false;
            cr.lightProbeUsage = LightProbeUsage.Off;
        }
        string path = ResDir + "/furn12_" + pc.Key + ".prefab";
        PrefabUtility.SaveAsPrefabAsset(root, path);
        UnityEngine.Object.DestroyImmediate(root);
    }

    // ================================================================ the piece builder

    /// <summary>One piece under construction: one RMB mesh whose sub-meshes are the piece's materials (the first use of a material opens its sub-mesh).</summary>
    public sealed class Pc
    {
        public readonly string Key;
        public readonly RMB B = new RMB();
        public readonly List<Material> Mats = new List<Material>();
        public Vector2 ContactSize;   // x, z of the soft contact shadow (0 = none)
        readonly List<Vector3> _v, _n; readonly List<Vector2> _uv;
        static readonly FieldInfo FV = typeof(RMB).GetField("_v", BindingFlags.NonPublic | BindingFlags.Instance),
            FN = typeof(RMB).GetField("_n", BindingFlags.NonPublic | BindingFlags.Instance),
            FUV = typeof(RMB).GetField("_uv", BindingFlags.NonPublic | BindingFlags.Instance);
        static readonly MethodInfo MSub = typeof(RMB).GetMethod("Sub", BindingFlags.NonPublic | BindingFlags.Instance);

        public Pc(string key)
        {
            Key = key;
            _v = (List<Vector3>)FV.GetValue(B); _n = (List<Vector3>)FN.GetValue(B); _uv = (List<Vector2>)FUV.GetValue(B);
        }

        public int S(Material m)
        {
            if (m == null) throw new Exception("null material in " + Key);
            int i = Mats.IndexOf(m);
            if (i < 0) { Mats.Add(m); i = Mats.Count - 1; }
            return i;
        }
        List<int> T(int sub) { return (List<int>)MSub.Invoke(B, new object[] { sub }); }

        // ---- RMB wrappers
        public void Box(Material m, Vector3 c, Vector3 size, float r, int seg = 2, Quaternion? rot = null) { B.Box(c, size, r, S(m), seg, rot); }
        public void Box(Material m, Matrix4x4 mat, Vector3 size, float r, int seg = 2) { B.Box(mat, size, r, S(m), seg); }
        public void Lathe(Material m, Matrix4x4 mat, Vector2[] prof, int seg) { B.Lathe(mat, prof, seg, S(m)); }
        public void Lathe(Material m, Vector3 at, Vector2[] prof, int seg) { B.Lathe(Matrix4x4.Translate(at), prof, seg, S(m)); }
        public void Ball(Material m, Vector3 at, Vector3 diameters, int seg = 12) { B.Ball(at, diameters, seg, S(m)); }
        public void Ball(Material m, Vector3 at, float diameter, int seg = 12) { B.Ball(at, V(diameter, diameter, diameter), seg, S(m)); }
        public void Extrude(Material m, Matrix4x4 mat, Vector2[] poly, float depth) { B.Extrude(mat, poly, depth, S(m)); }

        /// <summary>A rotated, squashed ball (ellipsoid): diameters along the rotated axes.</summary>
        public void BallR(Material m, Vector3 at, Quaternion rot, Vector3 diameters, int seg = 12)
        {
            int rings = Mathf.Max(4, seg / 2);
            var prof = new Vector2[rings + 1];
            for (int i = 0; i <= rings; i++) { float a = -Mathf.PI / 2f + Mathf.PI * i / rings; prof[i] = new Vector2(Mathf.Cos(a) * 0.5f, Mathf.Sin(a) * 0.5f); }
            prof[0].x = 0f; prof[rings].x = 0f;
            B.Lathe(Matrix4x4.TRS(at, rot, diameters), prof, seg, S(m));
        }

        /// <summary>A round bar-ended cylinder standing on y = at.y: radius r, height h, small bevel b.</summary>
        public void Cyl(Material m, Vector3 at, float r, float h, int seg = 16, float b = 0.01f, Quaternion? rot = null)
        {
            b = Mathf.Min(b, r * 0.9f, h * 0.45f);
            var prof = new[] { V2(0, 0), V2(r - b, 0), V2(r, b), V2(r, h - b), V2(r - b, h), V2(0, h) };
            B.Lathe(Matrix4x4.TRS(at, rot ?? Quaternion.identity, Vector3.one), prof, seg, S(m));
        }

        /// <summary>A torus about the local y axis of mat: ring radius R, tube radius r.</summary>
        public void Torus(Material m, Matrix4x4 mat, float R, float r, int seg = 20, int tube = 8)
        {
            var prof = new Vector2[tube + 1];
            for (int i = 0; i <= tube; i++) { float a = -Mathf.PI / 2f + 2f * Mathf.PI * i / tube; prof[i] = V2(R + r * Mathf.Cos(a), r * Mathf.Sin(a)); }
            B.Lathe(mat, prof, seg, S(m));
        }

        public static Vector2 V2(float x, float y) { return new Vector2(x, y); }

        // ---- raw geometry
        public int Add(Vector3 p, Vector3 n, Vector2 uv) { _v.Add(p); _n.Add(n); _uv.Add(uv); return _v.Count - 1; }
        public void Tri(Material m, int a, int b, int c) { var t = T(S(m)); t.Add(a); t.Add(b); t.Add(c); }

        /// <summary>A flat quad a (bottom left), b (bottom right), c (top right), d (top left) as seen from the front (the side n points to); UV 0..1 over it.</summary>
        public void Face(Material m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n, Rect? uvr = null)
        {
            Rect r = uvr ?? new Rect(0, 0, 1, 1);
            var tl = T(S(m));
            n = n.normalized;
            int i0 = Add(a, n, new Vector2(r.xMin, r.yMin)), i1 = Add(b, n, new Vector2(r.xMax, r.yMin)), i2 = Add(c, n, new Vector2(r.xMax, r.yMax)), i3 = Add(d, n, new Vector2(r.xMin, r.yMax));
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), n) >= 0f) { tl.Add(i0); tl.Add(i1); tl.Add(i2); tl.Add(i0); tl.Add(i2); tl.Add(i3); }
            else { tl.Add(i0); tl.Add(i2); tl.Add(i1); tl.Add(i0); tl.Add(i3); tl.Add(i2); }
        }

        /// <summary>A rectangle w x h, centred at c in the local frame of mat, facing local -z, textured 0..1.</summary>
        public void FaceM(Material m, Matrix4x4 mat, Vector3 c, float w, float h, Rect? uvr = null)
        {
            Vector3 a = mat.MultiplyPoint3x4(c + V(-w / 2f, -h / 2f, 0)), b = mat.MultiplyPoint3x4(c + V(w / 2f, -h / 2f, 0));
            Vector3 cc = mat.MultiplyPoint3x4(c + V(w / 2f, h / 2f, 0)), d = mat.MultiplyPoint3x4(c + V(-w / 2f, h / 2f, 0));
            Face(m, a, b, cc, d, mat.MultiplyVector(V(0, 0, -1)), uvr);
        }

        /// <summary>
        /// A parametric surface P(u, v), u and v in 0..1 (the functions may be asked a little outside that for the normals): nu x nv points, normals from the
        /// derivatives (cross(dP/du, dP/dv), or the other way with flip), UV from <paramref name="uv"/> (default u, v).
        /// </summary>
        public float UpBias;
        public void Surf(Material m, int nu, int nv, Func<float, float, Vector3> P, bool flip = false, Func<float, float, Vector2> uv = null)
        {
            int start = _v.Count;
            const float e = 0.004f;
            for (int j = 0; j < nv; j++)
                for (int i = 0; i < nu; i++)
                {
                    float u = i / (float)(nu - 1), v = j / (float)(nv - 1);
                    Vector3 p = P(u, v);
                    Vector3 du = P(u + e, v) - P(u - e, v), dv = P(u, v + e) - P(u, v - e);
                    Vector3 n = Vector3.Cross(du, dv);
                    if (flip) n = -n;
                    if (n.sqrMagnitude < 1e-14f) n = Vector3.up;
                    n = n.normalized;
                    if (UpBias > 0f) n = (n + Vector3.up * UpBias).normalized;   // foliage: lean the shading toward the sky so no side goes black
                    _v.Add(p); _n.Add(n); _uv.Add(uv != null ? uv(u, v) : new Vector2(u, v));
                }
            var t = T(S(m));
            for (int j = 0; j < nv - 1; j++)
                for (int i = 0; i < nu - 1; i++)
                {
                    int i0 = start + j * nu + i, i1 = i0 + 1, i2 = i0 + nu, i3 = i2 + 1;
                    if (!flip) { t.Add(i0); t.Add(i1); t.Add(i2); t.Add(i1); t.Add(i3); t.Add(i2); }
                    else { t.Add(i0); t.Add(i2); t.Add(i1); t.Add(i1); t.Add(i2); t.Add(i3); }
                }
        }

        /// <summary>
        /// A leaf or petal: starts at b, runs along fwd for len, width wid, drooping by droop (fraction of len, tip down), folded along the midrib by fold
        /// (positive = edges up, a gutter), its face toward nrm. Single sided (use a two-sided material). UV: u across, v along.
        /// </summary>
        public void Leaf(Material m, Vector3 b, Vector3 fwd, Vector3 nrm, float len, float wid, float droop = 0.2f, float fold = 0.25f, int nu = 3, int nv = 4, float widthPow = 0.7f)
        {
            fwd = fwd.normalized;
            Vector3 side = Vector3.Cross(nrm, fwd);
            if (side.sqrMagnitude < 1e-6f) side = Vector3.Cross(Vector3.right, fwd);
            side.Normalize();
            Vector3 up = Vector3.Cross(fwd, side).normalized;   // the face side
            Func<float, float, Vector3> LP = (u, v) =>
            {
                float vv = Mathf.Clamp01(v);
                float s = 2f * u - 1f;
                float w = wid * 0.5f * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.PI * Mathf.Pow(vv, 0.85f))), widthPow) * (1f - 0.2f * vv);
                float lift = fold * Mathf.Abs(s) * w - droop * len * vv * vv;
                return b + fwd * (len * vv) + up * lift + side * (s * w);
            };
            float ob = UpBias; UpBias = 1.1f;
            Surf(m, nu, nv, LP, true);
            Surf(m, nu, nv, LP, false);
            UpBias = ob;
        }

        /// <summary>
        /// A smooth tube along a path (Catmull-Rom through <paramref name="ctrl"/>), radius rad(t), t = 0..1 along the path; optional lengthwise ribs; round (dome) ends.
        /// closed joins the ends (neon loops); fixedUp keeps the frame's side in a plane (closed planar loops).
        /// </summary>
        public void Tube(Material m, IList<Vector3> ctrl, Func<float, float> rad, int seg = 10, int perSpan = 6, int ribs = 0, float ribAmt = 0f, bool domeEnd = true, bool domeStart = false,
            bool closed = false, Vector3? fixedUp = null)
        {
            var P = Sample(ctrl, perSpan, closed);
            int n = P.Count;
            if (n < 2) return;
            var len = new float[n];
            for (int i = 1; i < n; i++) len[i] = len[i - 1] + (P[i] - P[i - 1]).magnitude;
            float total = Mathf.Max(1e-5f, len[n - 1]);
            var Tn = new Vector3[n]; var U = new Vector3[n]; var R = new float[n]; var dR = new float[n];
            for (int i = 0; i < n; i++)
            {
                Vector3 a = closed ? P[(i - 1 + n - 1) % (n - 1)] : P[Mathf.Max(0, i - 1)], b = closed ? P[(i + 1) % (n - 1)] : P[Mathf.Min(n - 1, i + 1)];
                Tn[i] = (b - a).normalized;
                R[i] = rad(len[i] / total);
            }
            for (int i = 0; i < n; i++)
            {
                int i0 = Mathf.Max(0, i - 1), i1 = Mathf.Min(n - 1, i + 1);
                float ds = Mathf.Max(1e-5f, len[i1] - len[i0]);
                dR[i] = (R[i1] - R[i0]) / ds;
            }
            Vector3 u0;
            if (fixedUp.HasValue) u0 = fixedUp.Value; else u0 = Mathf.Abs(Vector3.Dot(Tn[0], Vector3.up)) > 0.95f ? Vector3.right : Vector3.up;
            U[0] = (u0 - Tn[0] * Vector3.Dot(u0, Tn[0])).normalized;
            for (int i = 1; i < n; i++)
            {
                Vector3 prev = fixedUp.HasValue ? fixedUp.Value : U[i - 1];
                U[i] = (prev - Tn[i] * Vector3.Dot(prev, Tn[i])).normalized;
            }
            // rings: [dome start], samples, [dome end]
            var rc = new List<Vector3>(); var rt = new List<Vector3>(); var ru = new List<Vector3>(); var rr = new List<float>(); var rd = new List<float>(); var dome = new List<Vector3?>(); var rl = new List<float>();
            const int domeRings = 3;
            if (domeStart && !closed)
                for (int k = domeRings; k >= 1; k--)
                {
                    float ph = k * (Mathf.PI / 2f) / domeRings;
                    rc.Add(P[0] - Tn[0] * (R[0] * Mathf.Sin(ph))); rt.Add(Tn[0]); ru.Add(U[0]); rr.Add(Mathf.Max(0.0005f, R[0] * Mathf.Cos(ph))); rd.Add(0f); dome.Add(P[0]); rl.Add(-R[0] * ph * 0.9f);
                }
            for (int i = 0; i < n; i++) { rc.Add(P[i]); rt.Add(Tn[i]); ru.Add(U[i]); rr.Add(R[i]); rd.Add(dR[i]); dome.Add(null); rl.Add(len[i]); }
            if (domeEnd && !closed)
                for (int k = 1; k <= domeRings; k++)
                {
                    float ph = k * (Mathf.PI / 2f) / domeRings;
                    rc.Add(P[n - 1] + Tn[n - 1] * (R[n - 1] * Mathf.Sin(ph))); rt.Add(Tn[n - 1]); ru.Add(U[n - 1]); rr.Add(Mathf.Max(0.0005f, R[n - 1] * Mathf.Cos(ph))); rd.Add(0f); dome.Add(P[n - 1]); rl.Add(total + R[n - 1] * ph * 0.9f);
                }
            int rings = rc.Count;
            float rMax = R.Max();
            int start = _v.Count;
            for (int j = 0; j < rings; j++)
            {
                Vector3 Vv = Vector3.Cross(ru[j], rt[j]).normalized;
                for (int k = 0; k <= seg; k++)
                {
                    float th = 2f * Mathf.PI * k / seg, c = Mathf.Cos(th), s = Mathf.Sin(th);
                    float rib = ribs > 0 ? 1f + ribAmt * Mathf.Cos(ribs * th) : 1f;
                    float drib = ribs > 0 ? -ribAmt * ribs * Mathf.Sin(ribs * th) : 0f;
                    float rj = rr[j] * rib;
                    Vector3 p = rc[j] + (ru[j] * c + Vv * s) * rj;
                    Vector3 nn;
                    if (dome[j].HasValue) nn = (p - dome[j].Value).normalized;
                    else
                    {
                        float na = drib * rr[j] * s + rj * c, nb = -drib * rr[j] * c + rj * s;
                        Vector3 rad3 = (ru[j] * na + Vv * nb).normalized;
                        nn = (rad3 - rt[j] * rd[j]).normalized;
                    }
                    _v.Add(p); _n.Add(nn); _uv.Add(new Vector2(k / (float)seg * (2f * Mathf.PI * Mathf.Max(0.03f, rMax)), rl[j]));
                }
            }
            var t = T(S(m));
            int w = seg + 1;
            for (int j = 0; j < rings - 1; j++)
                for (int k = 0; k < seg; k++)
                {
                    int a0 = start + j * w + k, b0 = a0 + 1, c0 = a0 + w, d0 = c0 + 1;
                    t.Add(a0); t.Add(c0); t.Add(b0); t.Add(b0); t.Add(c0); t.Add(d0);
                }
        }

        static List<Vector3> Sample(IList<Vector3> ctrl, int perSpan, bool closed)
        {
            var o = new List<Vector3>();
            int c = ctrl.Count;
            if (c == 2 && !closed)
            {
                for (int i = 0; i <= perSpan; i++) o.Add(Vector3.Lerp(ctrl[0], ctrl[1], i / (float)perSpan));
                return o;
            }
            int spans = closed ? c : c - 1;
            for (int s = 0; s < spans; s++)
            {
                Vector3 p0 = closed ? ctrl[(s - 1 + c) % c] : ctrl[Mathf.Max(0, s - 1)], p1 = ctrl[s % c], p2 = ctrl[(s + 1) % c], p3 = closed ? ctrl[(s + 2) % c] : ctrl[Mathf.Min(c - 1, s + 2)];
                for (int i = 0; i < perSpan; i++)
                {
                    float t = i / (float)perSpan, t2 = t * t, t3 = t2 * t;
                    o.Add(0.5f * ((2f * p1) + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3));
                }
            }
            o.Add(closed ? ctrl[0] : ctrl[c - 1]);
            return o;
        }
    }

    // ================================================================ materials

    static Material NewMat(string name)
    {
        string path = MatDir + "/f12b_" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
        else m.shader = Shader.Find("Universal Render Pipeline/Lit");
        m.shaderKeywords = new string[0];
        m.name = "f12b_" + name;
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

    /// <summary>A plain material: paint, lacquer, metal, ceramic, glass (alpha &lt; 1), glowing parts (emission), optional albedo texture, optionally two-sided.</summary>
    static Material Pn(string name, string hex, float smooth, float metal = 0f, Color? emission = null, float alpha = 1f, Texture2D tex = null, float tile = 1f, bool twoSided = false)
    {
        var m = NewMat(name);
        m.SetFloat("_WorkflowMode", 1f);
        Color c = H(hex); c.a = alpha;
        m.SetColor("_BaseColor", c);
        m.SetTexture("_BaseMap", tex);
        if (tex != null) m.SetTextureScale("_BaseMap", new Vector2(1f / tile, 1f / tile));
        m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", metal);
        m.SetFloat("_Cull", twoSided ? 0f : 2f);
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

    /// <summary>A textured PBR material from the town's shared textures (albedo, normal, mask: R metallic, G AO, A smoothness); tile = metres a texture covers.</summary>
    static Material Pbr(string name, string tex, string hex, float tile, float normalScale = 1f, float smooth = 1f)
    {
        var m = NewMat(name);
        m.SetFloat("_WorkflowMode", 1f);
        m.SetTexture("_BaseMap", Slice12Kit.Tex(tex + "_albedo"));
        m.SetColor("_BaseColor", H(hex));
        m.SetTextureScale("_BaseMap", new Vector2(1f / tile, 1f / tile));
        m.SetTexture("_BumpMap", Slice12Kit.Tex(tex + "_normal")); m.SetFloat("_BumpScale", normalScale); m.EnableKeyword("_NORMALMAP");
        var mask = Slice12Kit.Tex(tex + "_mask");
        m.SetTexture("_MetallicGlossMap", mask); m.SetFloat("_SmoothnessTextureChannel", 0f); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", 0f);
        m.EnableKeyword("_METALLICSPECGLOSSMAP");
        m.SetTexture("_OcclusionMap", mask); m.SetFloat("_OcclusionStrength", 1f); m.EnableKeyword("_OCCLUSIONMAP");
        Emission(m, null);
        m.SetFloat("_Surface", 0f); m.SetFloat("_ZWrite", 1f); m.renderQueue = -1; m.SetOverrideTag("RenderType", "Opaque");
        m.enableInstancing = true;
        EditorUtility.SetDirty(m);
        return m;
    }

    static Color Glow(string hex, float k) { Color c = H(hex); return new Color(c.r * k, c.g * k, c.b * k, 1f); }

    // the shared materials of the plants, posters, riff, decor and stage pieces
    static Material mWood, mWoodDark, mWoodPale, mSiding, mShingle, mTerra, mTerraDark, mCeramicWhite, mCeramicMint, mCeramicHot, mCeramicSky, mCeramicCream, mSoil, mSand, mStone, mPebble,
        mLeafA, mLeafB, mLeafC, mLeafD, mLeafLight, mCactus, mCactusPad, mStem, mBark,
        mPetalWhite, mPetalYellow, mPetalPink, mPetalCoral, mPetalPurple, mPetalRed, mFlowerCenter, mFruit,
        mGold, mChrome, mSteel, mBlack, mRubber, mNavy, mInk, mGlass, mWater, mLacquerHot, mLacquerSun, mLacquerMint, mLacquerSky, mLacquerLilac, mWhiteLacq,
        mFabricPink, mFabricRose, mFabricCream, mFabricYellow, mFabricMint, mFabricSky, mFabricBrown, mFabricLilac, mBasket, mFelt,
        mWallPlaster, mNeonCore, mMirrorA, mMirrorB, mMirrorC, mGrille, mKeysTop, mChalk, mGlobe, mBrass, mPaperCream, mWhitePlastic, mRope;
    static Material[] mCandy, mMarble, mNeon, mLens;
    static Material[] mPoster;

    static Texture2D LoadTex(string name) { return AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + "/" + name + ".png"); }

    static void MakeMaterials()
    {
        mWood = Pbr("wood", "wood", "#d8a06c", 1.4f, 0.8f, 0.8f);
        mWoodDark = Pbr("wood_dark", "wood", "#8b5a3b", 1.4f, 0.8f, 0.8f);
        mWoodPale = Pbr("wood_pale", "wood", "#efdcc3", 1.4f, 0.7f, 0.8f);
        mSiding = Pbr("siding", "siding", "#f7ead6", 1.0f, 0.8f, 0.7f);
        mShingle = Pbr("shingle", "shingle", "#ee6f93", 1.0f, 0.8f, 0.7f);
        mTerra = Pn("terracotta", "#d4754f", 0.3f);
        mTerraDark = Pn("terracotta_dark", "#b25a3a", 0.3f);
        mCeramicWhite = Pn("ceramic_white", "#f8f4ec", 0.82f);
        mCeramicMint = Pn("ceramic_mint", "#8fdcc0", 0.82f);
        mCeramicHot = Pn("ceramic_hot", "#ea5f8a", 0.82f);
        mCeramicSky = Pn("ceramic_sky", "#86c5ee", 0.82f);
        mCeramicCream = Pn("ceramic_cream", "#f6e6c8", 0.78f);
        mSoil = Pn("soil", "#4b3727", 0.1f);
        mSand = Pn("sand", "#e9d6a4", 0.1f);
        mStone = Pn("stone", "#9a948f", 0.3f);
        mPebble = Pn("pebble", "#c9bfae", 0.45f);
        var leaf = LoadTex("f12b_leaf");
        mLeafA = Pn("leaf_a", "#4f9a4b", 0.42f, 0f, null, 1f, leaf, 1f, false);
        mLeafB = Pn("leaf_b", "#7cbd57", 0.42f, 0f, null, 1f, leaf, 1f, false);
        mLeafC = Pn("leaf_c", "#2f8052", 0.42f, 0f, null, 1f, leaf, 1f, false);
        mLeafD = Pn("leaf_d", "#a1cf63", 0.42f, 0f, null, 1f, leaf, 1f, false);
        mLeafLight = Pn("leaf_light", "#b9dd7a", 0.42f, 0f, null, 1f, leaf, 1f, false);
        mCactus = Pn("cactus", "#ffffff", 0.3f, 0f, null, 1f, LoadTex("f12b_cactus"), 0.22f);
        mCactusPad = Pn("cactus_pad", "#eaffdc", 0.3f, 0f, null, 1f, LoadTex("f12b_cactus"), 0.2f);
        mStem = Pn("stem", "#5c9a4e", 0.4f);
        mBark = Pn("bark", "#7b5a43", 0.15f);
        mPetalWhite = Pn("petal_white", "#fffdf6", 0.35f, 0f, null, 1f, null, 1f, false);
        mPetalYellow = Pn("petal_yellow", "#ffd23f", 0.35f, 0f, null, 1f, null, 1f, false);
        mPetalPink = Pn("petal_pink", "#f56f9c", 0.35f, 0f, null, 1f, null, 1f, false);
        mPetalCoral = Pn("petal_coral", "#ff8a5c", 0.35f, 0f, null, 1f, null, 1f, false);
        mPetalPurple = Pn("petal_purple", "#a98ae8", 0.35f, 0f, null, 1f, null, 1f, false);
        mPetalRed = Pn("petal_red", "#e8404f", 0.35f, 0f, null, 1f, null, 1f, false);
        mFlowerCenter = Pn("flower_center", "#c98a1e", 0.3f);
        mFruit = Pn("fruit", "#e84b3c", 0.6f);
        mGold = Pn("gold", "#f0bf4f", 0.78f, 0.75f);
        mBrass = Pn("brass", "#d4a851", 0.7f, 0.7f);
        mChrome = Pn("chrome", "#e3e7ee", 0.85f, 0.7f);
        mSteel = Pn("steel", "#9aa1ad", 0.6f, 0.6f);
        mBlack = Pn("black", "#2a2830", 0.4f);
        mRubber = Pn("rubber", "#33313a", 0.25f);
        mNavy = Pn("navy", "#2e3260", 0.6f);
        mInk = Pn("ink", "#1f1d2e", 0.4f);
        mGlass = Pn("glass", "#dcf0f6", 0.95f, 0f, null, 0.2f);
        mWater = Pn("water", "#4aaed2", 0.95f, 0f, null, 0.34f);
        mLacquerHot = Pn("lacquer_hot", "#ea5f8a", 0.8f);
        mLacquerSun = Pn("lacquer_sun", "#ffd23f", 0.8f);
        mLacquerMint = Pn("lacquer_mint", "#7fd8b8", 0.8f);
        mLacquerSky = Pn("lacquer_sky", "#7dc0ee", 0.8f);
        mLacquerLilac = Pn("lacquer_lilac", "#a8a2f5", 0.8f);
        mWhiteLacq = Pn("white_lacquer", "#faf6ee", 0.75f);
        mWhitePlastic = Pn("white_plastic", "#f4f2ee", 0.55f);
        mPaperCream = Pn("paper_cream", "#f8f0e0", 0.2f);
        mFabricPink = Pbr("fabric_pink", "linen", "#f08fb0", 0.5f, 0.9f, 0.4f);
        mFabricRose = Pbr("fabric_rose", "linen", "#f4b6c6", 0.5f, 0.9f, 0.4f);
        mFabricCream = Pbr("fabric_cream", "linen", "#f4e8d2", 0.5f, 0.9f, 0.4f);
        mFabricYellow = Pbr("fabric_yellow", "linen", "#f7cf52", 0.5f, 0.9f, 0.4f);
        mFabricMint = Pbr("fabric_mint", "linen", "#8fd8b8", 0.5f, 0.9f, 0.4f);
        mFabricSky = Pbr("fabric_sky", "linen", "#7fbcea", 0.5f, 0.9f, 0.4f);
        mFabricLilac = Pbr("fabric_lilac", "linen", "#b7a6ea", 0.5f, 0.9f, 0.4f);
        mFabricBrown = Pbr("fabric_brown", "linen", "#a8764f", 0.5f, 0.9f, 0.4f);
        mFelt = Pbr("felt", "linen", "#3b3a52", 0.3f, 1.2f, 0.2f);
        mBasket = Pn("basket", "#d9a96a", 0.25f, 0f, null, 1f, LoadTex("f12b_weave"), 0.3f);
        mRope = Pn("rope", "#f2ede2", 0.3f, 0f, null, 1f, LoadTex("f12b_weave"), 0.12f);
        mWallPlaster = Pbr("wall_plaster", "plaster", "#f2e8dc", 2f, 0.5f, 0.6f);
        mNeonCore = Pn("neon_core", "#ffffff", 0.5f, 0f, Glow("#fff1f6", 3.8f));
        mMirrorA = Pn("mirror_a", "#e8edf5", 0.96f, 0.95f);
        mMirrorB = Pn("mirror_b", "#cfe0f2", 0.96f, 0.95f);
        mMirrorC = Pn("mirror_c", "#f2dce8", 0.96f, 0.95f);
        mGrille = Pbr("grille", "linen", "#34323c", 0.2f, 1.2f, 0.25f);
        mKeysTop = Pn("keys_top", "#ffffff", 0.45f, 0f, null, 1f, LoadTex("f12b_keys"), 1f);
        mChalk = Pn("chalkboard", "#ffffff", 0.1f, 0f, null, 1f, LoadTex("f12b_chalk"), 1f);
        mGlobe = Pn("globe", "#ffffff", 0.6f, 0f, null, 1f, LoadTex("f12b_globe"), 1f);
        mCandy = new Material[6];
        string[] cc = { "#e8405a", "#ff9a3c", "#ffd23f", "#6fcf6a", "#4aa8e8", "#b36be0" };
        for (int i = 0; i < 6; i++) mCandy[i] = Pn("candy_" + i, cc[i], 0.85f);
        mMarble = new Material[5];
        string[] mc = { "#3aa6c9", "#e8638f", "#7fd8b8", "#ffd23f", "#9b7be8" };
        for (int i = 0; i < 5; i++) mMarble[i] = Pn("marble_" + i, mc[i], 0.95f, 0f, null, 0.92f);
        mNeon = new Material[6];
        string[] nc = { "#ff7ab8", "#6fd0ff", "#ffd54a", "#b69cff", "#7ff0c0", "#ff9a52" };
        for (int i = 0; i < 6; i++) mNeon[i] = Pn("glow_" + i, nc[i], 0.5f, 0f, Glow(nc[i], 2.6f));
        mLens = new Material[4];
        string[] lc = { "#ff7ab8", "#6fd0ff", "#ffd54a", "#a6f05a" };
        for (int i = 0; i < 4; i++) mLens[i] = Pn("lens_" + i, lc[i], 0.7f, 0f, Glow(lc[i], 3.0f));
        mPoster = new Material[6];
        string[] pn = { "heart", "star", "note", "hills", "guitar", "map" };
        for (int i = 0; i < 6; i++) mPoster[i] = Pn("poster_" + pn[i], "#ffffff", 0.3f, 0f, null, 1f, LoadTex("f12b_poster_" + pn[i]), 1f);
    }
}
