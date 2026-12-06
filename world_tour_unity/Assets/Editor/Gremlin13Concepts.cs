// Stage 13 GREMLOOK: concept renders of "the Static", the everyday gremlins, and two venue bosses. Editor only, concepts only (no prefab is wired into the game,
// nothing here is in the build). Everything is our own geometry made in code: no outside asset, no AI asset, nothing from Quaternius, no known character.
//   Gremlin13Concepts.Render  (menu Render/Gremlin 13 concepts) builds the concept rigs in a temporary scene and saves the PNGs to unity_team/shots/phase13:
//     13_gremlin_concepts_1        direction A "Fuzzballs": the 12X look grown up, no hat, six colours, three sizes, a mischief prop each
//     13_gremlin_concepts_2        direction B "Wireheads": tall, lanky, a tangle-of-wire body with a static-screen face
//     13_gremlin_concepts_3        two venue bosses (Feedback Fiend, Curtain Creep) beside a normal gremlin and her
//     13_gremlin_concepts_closeup  one face of each direction
// Meshes (one per character, one submesh per material) go to Assets/World/Art13/Gremlins/Concepts/Meshes, materials to .../Materials.
// Reuses GREMART's shader WorldTour/Gremlin12Static (read only).
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static class Gremlin13Concepts
{
    const string Dir = "Assets/World/Art13/Gremlins/Concepts";
    internal static string MatDir = Dir + "/Materials", MeshDir = Dir + "/Meshes", MatPrefix = "gc_";
    const string PipelinePath = "Assets/World/Settings/UniversalRP_3D.asset";
    const string ShotDir = "../unity_team/shots/phase13";

    [MenuItem("Render/Gremlin 13 concepts")]
    public static void Render()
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
            QualitySettings.renderPipeline = pipe; GraphicsSettings.defaultRenderPipeline = pipe;
            Folder(MatDir); Folder(MeshDir);
            Go();
            AssetDatabase.SaveAssets();
            Debug.Log("GREM13 Render: done");
        }
        catch (Exception e) { Debug.LogError("GREM13 Render failed: " + e); code = 1; }
        finally
        {
            QualitySettings.renderPipeline = oldQ; QualitySettings.antiAliasing = oldAA; GraphicsSettings.defaultRenderPipeline = oldG;
            File.WriteAllBytes(quality, qb); File.WriteAllBytes(graphics, gb);
        }
        if (Application.isBatchMode) EditorApplication.Exit(code);
    }

    internal static void Folder(string d)
    {
        if (AssetDatabase.IsValidFolder(d)) return;
        string parent = Path.GetDirectoryName(d).Replace('\\', '/');
        Folder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(d));
    }

    // ================================================================ mesh kit
    internal static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }
    internal static Quaternion Q(float x, float y, float z) { return Quaternion.Euler(x, y, z); }
    internal static float SPow(float x, float e) { return Mathf.Sign(x) * Mathf.Pow(Mathf.Abs(x), e); }
    internal static float H01(int a, int b) { unchecked { uint h = (uint)(a * 374761393 + b * 668265263); h = (h ^ (h >> 13)) * 1274126177u; return ((h ^ (h >> 16)) & 0xffffff) / (float)0x1000000; } }

    internal static Vector3[] Catmull(Vector3[] c, int n)
    {
        var o = new Vector3[n];
        for (int k = 0; k < n; k++)
        {
            float f = (c.Length - 1) * (n == 1 ? 0f : (float)k / (n - 1)); int i = Mathf.Min((int)f, c.Length - 2); float t = f - i;
            Vector3 p0 = c[Mathf.Max(0, i - 1)], p1 = c[i], p2 = c[i + 1], p3 = c[Mathf.Min(c.Length - 1, i + 2)];
            o[k] = 0.5f * ((2f * p1) + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t * t + (-p0 + 3f * p1 - 3f * p2 + p3) * t * t * t);
        }
        return o;
    }

    internal class MB
    {
        public List<Vector3> v = new List<Vector3>(); public List<int> t = new List<int>();
        public Matrix4x4 M = Matrix4x4.identity, Root = Matrix4x4.identity;
        public MB At(Vector3 p, Quaternion r) { M = Root * Matrix4x4.TRS(p, r, Vector3.one); return this; }
        public MB At(Vector3 p) { return At(p, Quaternion.identity); }

        public void Grid(int su, int sw, Func<float, float, Vector3> f)
        {
            int b = v.Count;
            for (int j = 0; j <= sw; j++) for (int i = 0; i < su; i++) v.Add(M.MultiplyPoint3x4(f((float)i / su, (float)j / sw)));
            for (int j = 0; j < sw; j++)
                for (int i = 0; i < su; i++)
                {
                    int i1 = (i + 1) % su, a = b + j * su + i, bb = b + j * su + i1, c = b + (j + 1) * su + i, d = b + (j + 1) * su + i1;
                    t.Add(a); t.Add(bb); t.Add(c); t.Add(bb); t.Add(d); t.Add(c);
                }
        }

        // superellipsoid: e 1 = ellipsoid, small e = rounded box. bump multiplies the radius by direction; warp bends the unit shape first.
        public void Super(Vector3 c, Vector3 r, float e, int seg, int rings, Func<Vector3, float> bump = null, Func<Vector3, Vector3> warp = null)
        {
            Grid(seg, rings, (u, w) =>
            {
                float th = w * Mathf.PI, ph = u * 2f * Mathf.PI, sr = Mathf.Sin(th);
                var p = new Vector3(SPow(Mathf.Cos(ph), e) * SPow(sr, e), SPow(Mathf.Cos(th), e), SPow(Mathf.Sin(ph), e) * SPow(sr, e));
                if (warp != null) p = warp(p);
                if (bump != null) p *= bump(p.sqrMagnitude > 1e-6f ? p.normalized : Vector3.up);
                return c + Vector3.Scale(p, r);
            });
        }

        // lathe around Y. prof = (radius, y); the point order decides which side faces out (top to bottom: outward)
        public void Lathe(Vector2[] prof, int seg, Func<float, float, float> mult = null)
        {
            int sw = prof.Length - 1;
            Grid(seg, sw, (u, w) =>
            {
                var q = prof[Mathf.RoundToInt(w * sw)]; float ph = u * 2f * Mathf.PI; float m = mult != null ? mult(ph, q.y) : 1f;
                return new Vector3(Mathf.Cos(ph) * q.x * m, q.y, Mathf.Sin(ph) * q.x * m);
            });
        }

        public void Tube(Vector3[] pts, float r0, float r1, int sides)
        {
            int n = pts.Length; var P = new List<Vector3>(); var R = new List<float>();
            Vector3 t0 = (pts[1] - pts[0]).normalized, tn = (pts[n - 1] - pts[n - 2]).normalized;
            float ra = r0, rb = r1;
            P.Add(pts[0] - t0 * ra * 0.75f); R.Add(0f);
            P.Add(pts[0] - t0 * ra * 0.35f); R.Add(ra * 0.8f);
            for (int k = 0; k < n; k++) { P.Add(pts[k]); R.Add(Mathf.Lerp(r0, r1, (float)k / (n - 1))); }
            P.Add(pts[n - 1] + tn * rb * 0.35f); R.Add(rb * 0.8f);
            P.Add(pts[n - 1] + tn * rb * 0.75f); R.Add(0f);
            int m = P.Count; var T = new Vector3[m]; var N = new Vector3[m]; var B = new Vector3[m];
            for (int k = 0; k < m; k++) T[k] = (P[Mathf.Min(m - 1, k + 1)] - P[Mathf.Max(0, k - 1)]).normalized;
            Vector3 nn = Vector3.Cross(T[0], Mathf.Abs(T[0].y) < 0.9f ? Vector3.up : Vector3.right).normalized;
            for (int k = 0; k < m; k++)
            {
                nn = (nn - T[k] * Vector3.Dot(nn, T[k])).normalized; N[k] = nn; B[k] = Vector3.Cross(T[k], nn);
            }
            Grid(sides, m - 1, (u, w) =>
            {
                int k = Mathf.RoundToInt(w * (m - 1)); float ph = u * 2f * Mathf.PI;
                return P[k] + R[k] * (Mathf.Cos(ph) * N[k] + Mathf.Sin(ph) * B[k]);
            });
        }
        public void Tube(Vector3[] ctrl, float r0, float r1, int sides, int dense) { Tube(Catmull(ctrl, dense), r0, r1, sides); }

        public Vector3[] Normals()
        {
            var acc = new Dictionary<Vector3Int, Vector3>(); var key = new Vector3Int[v.Count];
            for (int i = 0; i < v.Count; i++) key[i] = new Vector3Int(Mathf.RoundToInt(v[i].x * 3000f), Mathf.RoundToInt(v[i].y * 3000f), Mathf.RoundToInt(v[i].z * 3000f));
            for (int i = 0; i + 2 < t.Count; i += 3)
            {
                Vector3 a = v[t[i]], b = v[t[i + 1]], c = v[t[i + 2]], n = Vector3.Cross(b - a, c - a);
                for (int k = 0; k < 3; k++) { var kk = key[t[i + k]]; acc[kk] = acc.TryGetValue(kk, out var s) ? s + n : n; }
            }
            var o = new Vector3[v.Count];
            for (int i = 0; i < v.Count; i++) { var n = acc[key[i]]; o[i] = n.sqrMagnitude > 1e-12f ? n.normalized : Vector3.up; }
            return o;
        }
    }

    // a character: one mesh, one submesh per material
    internal class Part
    {
        public List<Material> mats = new List<Material>(); public List<MB> mbs = new List<MB>(); public Matrix4x4 Root = Matrix4x4.identity, Base = Matrix4x4.identity;
        public MB B(Material m)
        {
            int i = mats.IndexOf(m); if (i < 0) { mats.Add(m); mbs.Add(new MB()); i = mats.Count - 1; }
            var b = mbs[i]; b.Root = Root; b.M = Root; return b;
        }
        public void SetRoot(Vector3 p, Quaternion r) { Root = Base * Matrix4x4.TRS(p, r, Vector3.one); }
        public void ClearRoot() { Root = Base; }
    }

    internal static int s_Verts;
    internal static GameObject Make(string name, Part p, Transform parent = null)
    {
        var verts = new List<Vector3>(); var norms = new List<Vector3>(); var subs = new List<int[]>();
        for (int s = 0; s < p.mbs.Count; s++)
        {
            int off = verts.Count; var mb = p.mbs[s];
            verts.AddRange(mb.v); norms.AddRange(mb.Normals());
            var tr = new int[mb.t.Count]; for (int i = 0; i < tr.Length; i++) tr[i] = mb.t[i] + off; subs.Add(tr);
        }
        var mesh = new Mesh { name = name };
        if (verts.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
        mesh.SetVertices(verts); mesh.SetNormals(norms); mesh.subMeshCount = subs.Count;
        for (int s = 0; s < subs.Count; s++) mesh.SetTriangles(subs[s], s);
        mesh.RecalculateBounds();
        string path = MeshDir + "/" + name + ".asset";
        var old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (old != null) { EditorUtility.CopySerialized(mesh, old); mesh = old; EditorUtility.SetDirty(old); } else AssetDatabase.CreateAsset(mesh, path);
        var go = new GameObject(name);
        if (parent != null) go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterials = p.mats.ToArray(); mr.shadowCastingMode = ShadowCastingMode.On; mr.receiveShadows = true;
        s_Verts = verts.Count;
        Debug.Log("WT_GREM13_VERTS " + name + " n=" + verts.Count);
        return go;
    }
    internal static readonly Dictionary<string, int> s_VertLog = new Dictionary<string, int>();
    internal static GameObject Make2(string name, Part p, Transform parent = null) { var g = Make(name, p, parent); s_VertLog[name] = s_Verts; return g; }

    // ================================================================ materials
    internal static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }
    internal static Material NewMat(string name, string shader)
    {
        string path = MatDir + "/" + MatPrefix + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find(shader)); AssetDatabase.CreateAsset(m, path); }
        else m.shader = Shader.Find(shader);
        return m;
    }
    internal static Material Lit(string name, string hex, float smooth = 0.35f, float metal = 0f, string emit = null)
    {
        var m = NewMat(name, "Universal Render Pipeline/Lit");
        m.SetColor("_BaseColor", Hex(hex)); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", metal);
        if (emit != null) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", Hex(emit)); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive; }
        EditorUtility.SetDirty(m); return m;
    }
    internal static Material LitC(string name, Color c, float smooth = 0.35f) { return Lit(name, "#" + ColorUtility.ToHtmlStringRGB(c), smooth); }
    internal static Material Static(string name, Color tint, float seed, float cells, float glow = 0.35f)
    {
        var m = NewMat(name, "WorldTour/Gremlin12Static");
        m.SetColor("_Tint", tint); m.SetFloat("_Seed", seed); m.SetFloat("_Cells", cells); m.SetFloat("_Rate", 12f); m.SetFloat("_Glow", glow); m.SetFloat("_Flash", 0f);
        EditorUtility.SetDirty(m); return m;
    }

    // shared small materials
    internal static Material mWhite, mPupil, mDark, mCheek, mTongue, mFeet, mCDark, mCYel, mCLight, mGold, mBlack;
    internal static void SharedMats()
    {
        mWhite = Lit("eye_white", "#fbfbff", 0.75f); mPupil = Lit("pupil", "#101018", 0.9f); mDark = Lit("face_dark", "#3a0f1c", 0.3f);
        mCheek = Lit("cheek", "#ff8fb0", 0.25f); mTongue = Lit("tongue", "#ff5c8a", 0.55f); mFeet = Lit("feet", "#3a3846", 0.35f);
        mCDark = Lit("cable_dark", "#2c2c32", 0.45f); mCYel = Lit("cable_yellow", "#f2c84b", 0.4f); mCLight = Lit("cable_light", "#e8e4d8", 0.35f);
        mGold = Lit("gold", "#e8b230", 0.6f, 0.3f); mBlack = Lit("black", "#17171c", 0.5f);
    }
    internal static Material CableMat(int i) { return (i % 3) == 0 ? mCDark : (i % 3) == 1 ? mCYel : mCLight; }

    // ================================================================ props (hand at the origin, +y up, units as at scale 1)
    internal static void Prop(Part p, string kind, Vector3 at, Quaternion rot)
    {
        p.SetRoot(at, rot);
        switch (kind)
        {
            case "pick":
                {
                    var m = Lit("p_pick", "#ffb62e", 0.65f);
                    p.B(m).At(V(0, 0.15f, 0)).Super(Vector3.zero, V(0.078f, 0.09f, 0.011f), 1f, 20, 14, null, q => new Vector3(q.x * (0.42f + 0.58f * (q.y * 0.5f + 0.5f)), q.y, q.z));
                    p.B(Lit("p_pick_dot", "#fff2c4", 0.5f)).At(V(0, 0.17f, 0.01f)).Super(Vector3.zero, V(0.018f, 0.018f, 0.005f), 1f, 8, 6);
                    break;
                }
            case "plug":
                {
                    p.B(mBlack).At(V(0, 0.06f, 0)).Super(Vector3.zero, V(0.036f, 0.052f, 0.03f), 0.45f, 14, 10);
                    p.B(mGold).At(V(-0.014f, 0.15f, 0)).Tube(new[] { V(0, 0, 0), V(0, 0.07f, 0) }, 0.007f, 0.007f, 6);
                    p.B(mGold).At(V(0.014f, 0.15f, 0)).Tube(new[] { V(0, 0, 0), V(0, 0.07f, 0) }, 0.007f, 0.007f, 6);
                    p.B(mCDark).At(Vector3.zero).Tube(new[] { V(0, 0f, 0), V(0.01f, -0.1f, 0.03f), V(0.05f, -0.27f, 0.12f), V(0.18f, -0.37f, 0.2f), V(0.36f, -0.4f, 0.12f), V(0.5f, -0.41f, -0.02f) }, 0.014f, 0.014f, 7, 28);
                    break;
                }
            case "sign":
                {
                    var pole = Lit("p_pole", "#b9bcc6", 0.5f, 0.3f); var board = Lit("p_board", "#f4c430", 0.4f); var red = Lit("p_red", "#d8342c", 0.4f);
                    p.B(pole).At(Vector3.zero).Tube(new[] { V(0, -0.14f, 0), V(0.01f, 0.1f, 0), V(0.03f, 0.3f, 0) }, 0.014f, 0.014f, 7, 8);
                    p.B(board).At(V(-0.085f, 0.4f, 0.0f), Q(0, 28, 6)).Super(Vector3.zero, V(0.085f, 0.1f, 0.013f), 0.35f, 14, 10);
                    p.B(board).At(V(0.075f, 0.395f, 0.0f), Q(0, -22, -9)).Super(Vector3.zero, V(0.085f, 0.1f, 0.013f), 0.35f, 14, 10);
                    p.B(red).At(V(-0.085f, 0.4f, 0.02f), Q(0, 28, 6)).Super(Vector3.zero, V(0.012f, 0.045f, 0.004f), 0.5f, 8, 6);
                    p.B(red).At(V(-0.085f, 0.33f, 0.02f), Q(0, 28, 6)).Super(Vector3.zero, V(0.014f, 0.014f, 0.004f), 1f, 8, 6);
                    break;
                }
            case "mic":
                {
                    var foam = Lit("p_foam", "#4c4f5c", 0.1f);
                    p.B(mBlack).At(Vector3.zero).Tube(new[] { V(0, -0.12f, 0), V(0, 0.12f, 0) }, 0.018f, 0.022f, 8, 2);
                    p.B(foam).At(V(0, 0.19f, 0)).Super(Vector3.zero, V(0.058f, 0.062f, 0.058f), 1f, 16, 12, d => 1f + 0.05f * H01((int)(d.x * 40), (int)(d.y * 40 + d.z * 17)));
                    p.B(mGold).At(V(0, 0.125f, 0)).Super(Vector3.zero, V(0.03f, 0.01f, 0.03f), 0.5f, 12, 6);
                    break;
                }
            case "stick":
                {
                    var wood = Lit("p_wood", "#f0dcb0", 0.4f);
                    p.B(wood).At(Vector3.zero).Tube(new[] { V(0, -0.16f, 0), V(0, 0.28f, 0) }, 0.015f, 0.011f, 8, 2);
                    p.B(wood).At(V(0, 0.315f, 0)).Super(Vector3.zero, V(0.027f, 0.033f, 0.027f), 1f, 12, 9);
                    break;
                }
            case "cymbal":
                {
                    p.B(mGold).At(V(0, 0.09f, 0), Q(-25, 0, 0)).Super(Vector3.zero, V(0.19f, 0.014f, 0.19f), 1f, 28, 10);
                    p.B(mGold).At(V(0, 0.105f, 0), Q(-25, 0, 0)).Super(Vector3.zero, V(0.055f, 0.03f, 0.055f), 1f, 14, 8);
                    break;
                }
        }
        p.ClearRoot();
    }

    // ================================================================ direction A: Fuzzballs (the 12X look, grown up)
    internal static readonly Vector3 BodyC = V(0f, 0.385f, 0f), BodyR = V(0.30f, 0.27f, 0.28f);
    internal static float SurfZ(float x, float y)
    {
        float k = 1f - (x * x) / (BodyR.x * BodyR.x) - ((y - BodyC.y) * (y - BodyC.y)) / (BodyR.y * BodyR.y);
        return BodyR.z * Mathf.Sqrt(Mathf.Max(0.02f, k));
    }
    internal static readonly Vector3[] Tufts = MakeTufts(16);
    internal static Vector3[] MakeTufts(int n)
    {
        var o = new Vector3[n]; float ga = Mathf.PI * (3f - Mathf.Sqrt(5f));
        for (int i = 0; i < n; i++) { float y = 1f - 2f * (i + 0.5f) / n, r = Mathf.Sqrt(1f - y * y); o[i] = new Vector3(Mathf.Cos(ga * i) * r, y, Mathf.Sin(ga * i) * r); }
        return o;
    }

    internal static GameObject BuildA(string name, Color tint, int variant, string prop, int strands, float seed, float scale)
    {
        var p = new Part();
        var stat = Static("A_" + name, tint, seed, 44f / scale);
        p.B(stat).Super(BodyC, BodyR, 1f, 34, 24, d =>
        {
            float f = 1f + 0.035f * (Mathf.PerlinNoise(d.x * 4f + 9f + seed, d.y * 4f + d.z * 3f) - 0.5f) * 2f;
            for (int i = 0; i < Tufts.Length; i++) { float c = Mathf.Max(0f, Vector3.Dot(d, Tufts[i])); f += 0.13f * Mathf.Pow(c, 36f); }
            return f;
        });
        for (int s = -1; s <= 1; s += 2)
        {
            p.B(mWhite).Super(V(s * 0.098f, 0.455f, 0.205f), V(0.085f, 0.09f, 0.08f), 1f, 18, 12);
            p.B(mPupil).Super(V(s * 0.09f, 0.45f, 0.262f), V(0.04f, 0.047f, 0.034f), 1f, 12, 9);
            p.B(mWhite).Super(V(s * 0.09f + 0.012f, 0.47f, 0.292f), V(0.012f, 0.012f, 0.008f), 1f, 8, 6);
            p.B(mDark).Tube(new[] { V(s * 0.165f, 0.585f - (variant == 2 ? 0.02f : 0f), 0.235f), V(s * 0.05f, 0.545f, 0.262f) }, 0.014f, 0.014f, 6, 2);
            p.B(mCheek).Super(V(s * 0.185f, 0.365f, 0.205f), V(0.042f, 0.028f, 0.02f), 1f, 12, 8);
            p.B(mFeet).Super(V(s * 0.13f, 0.034f, 0.07f), V(0.078f, 0.04f, 0.1f), 1f, 14, 9);
            for (int k = -1; k <= 1; k++) p.B(mFeet).Super(V(s * 0.13f + k * 0.04f, 0.026f, 0.165f), V(0.024f, 0.022f, 0.03f), 1f, 8, 6);
        }
        // mouth
        if (variant == 0)
        {
            var pts = new Vector3[7]; for (int i = 0; i < 7; i++) { float x = Mathf.Lerp(-0.095f, 0.095f, i / 6f), y = 0.325f + 0.04f * (x / 0.095f) * (x / 0.095f); pts[i] = V(x, y, SurfZ(x, y) + 0.012f); }
            p.B(mDark).Tube(pts, 0.013f, 0.013f, 6, 14);
            p.B(mTongue).Super(V(0.03f, 0.31f, SurfZ(0.03f, 0.31f) + 0.01f), V(0.03f, 0.022f, 0.012f), 1f, 10, 7);
        }
        else if (variant == 1)
        {
            var pts = new Vector3[6]; for (int i = 0; i < 6; i++) { float x = Mathf.Lerp(-0.09f, 0.1f, i / 5f), y = 0.33f + 0.055f * Mathf.Pow(Mathf.Max(0f, (x + 0.02f) / 0.12f), 2f) - 0.01f * (1f - Mathf.Abs(x) / 0.09f); pts[i] = V(x, y, SurfZ(x, y) + 0.012f); }
            p.B(mDark).Tube(pts, 0.013f, 0.013f, 6, 14);
            p.B(mWhite).Super(V(-0.045f, 0.318f, SurfZ(-0.045f, 0.318f) + 0.01f), V(0.016f, 0.02f, 0.008f), 0.5f, 8, 6);
        }
        else
        {
            p.B(mDark).Super(V(0f, 0.315f, SurfZ(0f, 0.315f) - 0.01f), V(0.085f, 0.048f, 0.034f), 1f, 18, 10);
            p.B(mTongue).Super(V(0.01f, 0.292f, SurfZ(0f, 0.3f) + 0.012f), V(0.045f, 0.022f, 0.016f), 1f, 12, 8);
            p.B(mWhite).Super(V(-0.04f, 0.352f, SurfZ(0f, 0.34f) + 0.016f), V(0.014f, 0.017f, 0.01f), 0.5f, 8, 6);
        }
        // arms: left hangs, right raised with the prop
        Vector3 hL = V(-0.385f, 0.215f, 0.12f), hR = V(0.405f, 0.46f, 0.17f);
        p.B(stat).Tube(new[] { V(-0.26f, 0.33f, 0.04f), V(-0.33f, 0.27f, 0.08f), hL }, 0.052f, 0.048f, 10, 6);
        p.B(stat).Super(hL, V(0.062f, 0.062f, 0.062f), 1f, 12, 9);
        p.B(stat).Tube(new[] { V(0.26f, 0.35f, 0.04f), V(0.34f, 0.42f, 0.1f), hR }, 0.052f, 0.048f, 10, 6);
        p.B(stat).Super(hR, V(0.064f, 0.064f, 0.064f), 1f, 12, 9);
        Prop(p, prop, hR + V(0, 0.015f, 0.01f), Q(0, 0, -8));
        // cable strands from the top of the head
        for (int i = 0; i < strands; i++)
        {
            float a = (i + 0.3f * H01(i, 3)) / strands * Mathf.PI * 2f + seed;
            Vector3 outH = V(Mathf.Cos(a), 0, Mathf.Sin(a)), start = BodyC + V(outH.x * 0.14f, 0.24f, outH.z * 0.12f), perp = V(-outH.z, 0, outH.x);
            float len = 0.8f + 0.5f * H01(i, 7);
            var pts = new Vector3[16];
            for (int k = 0; k < 16; k++) { float t = k / 15f; pts[k] = start + outH * (0.24f * t * len) + V(0, 0.34f * t - 0.30f * t * t, 0) * len + perp * (0.045f * Mathf.Sin(6f * t + i)); }
            p.B(CableMat(i)).Tube(pts, 0.013f, 0.011f, 6);
            Vector3 tg = (pts[15] - pts[14]).normalized;
            p.SetRoot(pts[15] + tg * 0.012f, Quaternion.LookRotation(tg, Vector3.up));
            p.B(mGold).Super(Vector3.zero, V(0.016f, 0.016f, 0.026f), 0.45f, 8, 6);
            p.ClearRoot();
        }
        return Make2("A_" + name, p);
    }

    // ================================================================ direction B: Wireheads (tall, a tangle of wire, a static screen for a face)
    internal static GameObject BuildB(string name, Color tint, string prop, float seed, float scale)
    {
        var p = new Part();
        Color dk = tint * 0.45f; dk.a = 1f;
        var wire = LitC("B_wire_" + name, tint, 0.5f);
        var wire2 = LitC("B_wire2_" + name, Color.Lerp(tint, Color.white, 0.55f), 0.5f);
        var core = LitC("B_core_" + name, dk, 0.3f);
        var bezel = LitC("B_bezel_" + name, Color.Lerp(tint, Hex("#262630"), 0.35f), 0.45f);
        var stat = Static("B_" + name, tint, seed, 52f / scale, 0.45f);
        Vector3 tc = V(0f, 0.47f, 0f), tr = V(0.115f, 0.19f, 0.10f);
        // body: a dark core with wire wound round it
        p.B(core).Super(tc, tr * 0.86f, 1f, 18, 12);
        for (int i = 0; i < 11; i++)
        {
            var rot = Q(30f + 110f * H01(i, 1), 360f * H01(i, 2), -50f + 100f * H01(i, 3)); float sc = 0.97f + 0.08f * H01(i, 4);
            var pts = new Vector3[30];
            for (int k = 0; k < 30; k++)
            {
                float a = k / 29f * Mathf.PI * 2f * 1.04f, rr = 1f + 0.05f * Mathf.Sin(a * 3f + i);
                Vector3 q = rot * V(Mathf.Cos(a) * rr, 0.06f * Mathf.Sin(a * 2f + i), Mathf.Sin(a) * rr);
                pts[k] = tc + Vector3.Scale(q, tr) * sc;
            }
            p.B(i % 3 == 2 ? wire2 : wire).Tube(pts, 0.0165f, 0.0165f, 6);
        }
        // neck spring
        var sp = new Vector3[44]; for (int k = 0; k < 44; k++) { float t = k / 43f, a = t * Mathf.PI * 2f * 4f; sp[k] = V(Mathf.Cos(a) * 0.036f, 0.63f + 0.13f * t, Mathf.Sin(a) * 0.036f); }
        p.B(mCDark).Tube(sp, 0.0085f, 0.0085f, 5);
        // head: a little screen
        p.B(bezel).Super(V(0f, 0.9f, 0f), V(0.2f, 0.158f, 0.115f), 0.34f, 22, 16);
        p.B(stat).Super(V(0f, 0.9f, 0.066f), V(0.165f, 0.125f, 0.066f), 0.3f, 22, 16);
        for (int s = -1; s <= 1; s += 2)
        {
            p.B(mWhite).Super(V(s * 0.064f, 0.925f, 0.122f), V(0.047f, 0.056f, 0.022f), 1f, 16, 12);
            p.B(mPupil).Super(V(s * 0.056f, 0.918f, 0.14f), V(0.022f, 0.03f, 0.012f), 1f, 10, 8);
            p.B(mWhite).Super(V(s * 0.056f + 0.008f, 0.932f, 0.15f), V(0.008f, 0.008f, 0.005f), 1f, 6, 5);
            p.B(mBlack).Tube(new[] { V(s * 0.1f, 0.995f, 0.115f), V(s * 0.03f, 0.985f - (s > 0 ? 0.02f : 0f), 0.122f) }, 0.009f, 0.009f, 5, 2);
        }
        var mp = new Vector3[8]; for (int i = 0; i < 8; i++) { float x = Mathf.Lerp(-0.075f, 0.075f, i / 7f); float z = 0.066f + 0.066f * Mathf.Sqrt(Mathf.Max(0.05f, 1f - (x / 0.165f) * (x / 0.165f) - 0.16f)); mp[i] = V(x, 0.845f + 0.02f * Mathf.Sin(i / 7f * Mathf.PI * 3f) - 0.012f, z + 0.004f); }
        p.B(mBlack).Tube(mp, 0.0095f, 0.0095f, 5, 20);
        // rabbit ears
        for (int s = -1; s <= 1; s += 2)
        {
            p.B(mCDark).Tube(new[] { V(s * 0.05f, 1.04f, 0), V(s * 0.08f, 1.14f, 0), V(s * 0.17f, 1.22f, 0.02f), V(s * 0.25f, 1.2f, 0.03f) }, 0.008f, 0.008f, 5, 14);
            p.B(wire2).Super(V(s * 0.262f, 1.195f, 0.03f), V(0.024f, 0.024f, 0.024f), 1f, 10, 8);
        }
        // legs and shoes
        for (int s = -1; s <= 1; s += 2)
        {
            p.B(wire).Tube(new[] { V(s * 0.07f, 0.32f, 0), V(s * 0.12f, 0.2f, 0.04f), V(s * 0.1f, 0.075f, 0.03f) }, 0.014f, 0.014f, 6, 10);
            p.B(mFeet).Super(V(s * 0.1f, 0.04f, 0.055f), V(0.065f, 0.042f, 0.105f), 0.8f, 14, 10);
        }
        // arms with plug hands: left hangs, right holds the prop up
        Vector3 hL = V(-0.235f, 0.3f, 0.06f), hR = V(0.34f, 0.68f, 0.15f);
        p.B(wire).Tube(new[] { V(-0.11f, 0.58f, 0), V(-0.19f, 0.46f, 0.02f), hL + V(0, 0.03f, 0) }, 0.012f, 0.012f, 6, 12);
        p.B(wire).Tube(new[] { V(0.11f, 0.58f, 0), V(0.22f, 0.54f, 0.06f), V(0.3f, 0.6f, 0.12f), hR - V(0, 0.03f, 0) }, 0.012f, 0.012f, 6, 12);
        foreach (var h in new[] { hL, hR })
        {
            p.B(mBlack).Super(h, V(0.032f, 0.036f, 0.026f), 0.5f, 10, 8);
            p.B(mGold).Tube(new[] { h + V(-0.012f, -0.03f, 0), h + V(-0.012f, -0.075f, 0) }, 0.006f, 0.006f, 5, 2);
            p.B(mGold).Tube(new[] { h + V(0.012f, -0.03f, 0), h + V(0.012f, -0.075f, 0) }, 0.006f, 0.006f, 5, 2);
        }
        Prop(p, prop, hR + V(0, 0.035f, 0.01f), Q(0, 0, -8));
        return Make2("B_" + name, p);
    }

    // ================================================================ bosses
    internal static GameObject BuildFiend()
    {
        var p = new Part();
        var tolex = Lit("F_tolex", "#2a2a35", 0.3f); var cloth = Static("F_cloth", Hex("#d9a441"), 3f, 22f, 0.3f); var rib = Lit("F_rib", "#6b4a1c", 0.3f);
        var cone = Lit("F_cone", "#f4ecd8", 0.35f); var foam = Lit("F_foam", "#c98a3a", 0.3f); var cap = Lit("F_cap", "#ff8fb0", 0.4f);
        var hot = Lit("F_sq_pink", "#ff4fa8", 0.2f, 0, "#ff2f95"); var cyan = Lit("F_sq_cyan", "#4be3ff", 0.2f, 0, "#20c8ee"); var yel = Lit("F_sq_yel", "#ffe34d", 0.2f, 0, "#f5c800");
        var glove = Lit("F_glove", "#f7f1e2", 0.3f); var leg = Lit("F_leg", "#4a4a58", 0.35f);
        p.B(tolex).Super(V(0, 1.3f, 0), V(0.7f, 0.9f, 0.5f), 0.28f, 28, 20);
        p.B(cloth).Super(V(0, 1.2f, 0.4f), V(0.58f, 0.72f, 0.14f), 0.3f, 26, 18);
        for (int i = 0; i < 12; i++) p.B(rib).Super(V(0, 0.58f + i * 0.115f, 0.535f), V(0.55f, 0.012f, 0.014f), 0.5f, 10, 6);
        // top strip, knobs, handle (a hat of sorts)
        p.B(mBlack).Super(V(0, 2.12f, 0.36f), V(0.62f, 0.08f, 0.14f), 0.3f, 22, 10);
        for (int i = 0; i < 5; i++)
        {
            p.B(mGold).Super(V(-0.4f + i * 0.2f, 2.2f, 0.4f), V(0.055f, 0.04f, 0.055f), 0.35f, 12, 6);
            p.B(mWhite).Super(V(-0.4f + i * 0.2f + 0.01f * (i - 2), 2.245f, 0.43f), V(0.008f, 0.012f, 0.02f), 0.6f, 6, 5);
        }
        p.B(mBlack).Tube(new[] { V(-0.26f, 2.18f, 0.02f), V(-0.26f, 2.4f, 0.02f), V(0.26f, 2.4f, 0.02f), V(0.26f, 2.18f, 0.02f) }, 0.04f, 0.04f, 8, 30);
        // eyes
        for (int s = -1; s <= 1; s += 2)
        {
            p.B(mWhite).Super(V(s * 0.26f, 1.78f, 0.56f), V(0.17f, 0.19f, 0.1f), 1f, 20, 14);
            p.B(mPupil).Super(V(s * 0.23f, 1.74f, 0.65f), V(0.075f, 0.09f, 0.04f), 1f, 12, 9);
            p.B(mWhite).Super(V(s * 0.23f + 0.03f, 1.8f, 0.685f), V(0.022f, 0.022f, 0.012f), 1f, 8, 6);
            p.B(mBlack).Tube(new[] { V(s * 0.46f, 2.0f - (s < 0 ? 0f : 0.02f), 0.55f), V(s * 0.1f, 2.0f + (s < 0 ? 0.06f : 0.02f), 0.55f) }, 0.03f, 0.03f, 7, 2);
            // speaker-cone cheeks (a funnel dish with a surround and a dust cap)
            Vector3 cc = V(s * 0.47f, 0.82f, 0.56f);
            p.SetRoot(cc, Q(90f, 0f, 0f));
            p.B(cone).At(Vector3.zero, Quaternion.identity).Lathe(new[] { V2(0.02f, -0.07f), V2(0.07f, -0.06f), V2(0.11f, -0.05f), V2(0.12f, -0.035f), V2(0.15f, -0.035f), V2(0.18f, -0.022f), V2(0.19f, -0.008f), V2(0.22f, -0.005f), V2(0.24f, 0.01f) }, 28);
            p.B(foam).At(Vector3.zero, Quaternion.identity).Tube(Circle(0.25f, 28, 0.012f), 0.028f, 0.028f, 8);
            p.B(cap).At(V(0, -0.05f, 0)).Super(Vector3.zero, V(0.1f, 0.06f, 0.1f), 1f, 14, 8);
            p.ClearRoot();
        }
        // mouth: a wide grin
        var sm = new Vector3[10]; for (int i = 0; i < 10; i++) { float x = Mathf.Lerp(-0.25f, 0.25f, i / 9f); sm[i] = V(x, 0.8f - 0.17f * (1f - (x / 0.25f) * (x / 0.25f)) , 0.57f); }
        p.B(mBlack).Tube(sm, 0.04f, 0.04f, 8, 24);
        for (int i = 0; i < 4; i++) { float x = -0.12f + i * 0.08f; p.B(mWhite).Super(V(x, 0.76f - 0.15f * (1f - (x / 0.25f) * (x / 0.25f)) + 0.04f, 0.585f), V(0.032f, 0.04f, 0.015f), 0.5f, 8, 6); }
        p.B(mTongue).Super(V(0.08f, 0.68f, 0.575f), V(0.07f, 0.04f, 0.02f), 1f, 12, 8);
        // stubby legs and feet
        for (int s = -1; s <= 1; s += 2)
        {
            p.B(leg).Tube(new[] { V(s * 0.32f, 0.5f, 0.0f), V(s * 0.32f, 0.2f, 0.02f) }, 0.1f, 0.095f, 10, 2);
            p.B(mBlack).Super(V(s * 0.32f, 0.07f, 0.1f), V(0.17f, 0.09f, 0.26f), 0.8f, 16, 10);
        }
        // arms: left waves up, right on hip
        p.B(leg).Tube(new[] { V(-0.68f, 1.5f, 0.05f), V(-0.95f, 1.6f, 0.12f), V(-1.12f, 1.95f, 0.2f) }, 0.07f, 0.065f, 9, 10);
        p.B(glove).Super(V(-1.14f, 2.0f, 0.2f), V(0.15f, 0.15f, 0.15f), 1f, 14, 10);
        p.B(leg).Tube(new[] { V(0.68f, 1.4f, 0.05f), V(0.98f, 1.25f, 0.1f), V(0.9f, 0.95f, 0.22f) }, 0.07f, 0.065f, 9, 10);
        p.B(glove).Super(V(0.9f, 0.92f, 0.24f), V(0.15f, 0.15f, 0.15f), 1f, 14, 10);
        // the guilty cable tail with its plug
        p.B(mCDark).Tube(new[] { V(0, 0.8f, -0.48f), V(0.1f, 0.5f, -0.75f), V(0.7f, 0.1f, -0.6f), V(1.15f, 0.06f, 0.1f), V(1.3f, 0.06f, 0.7f) }, 0.05f, 0.05f, 9, 36);
        p.SetRoot(V(1.3f, 0.07f, 0.88f), Q(90f, 0, 0));
        p.B(mBlack).Super(V(0, 0, 0), V(0.1f, 0.11f, 0.08f), 0.45f, 12, 8);
        p.B(mGold).Tube(new[] { V(-0.035f, 0.1f, 0), V(-0.035f, 0.26f, 0) }, 0.02f, 0.02f, 6, 2);
        p.B(mGold).Tube(new[] { V(0.035f, 0.1f, 0), V(0.035f, 0.26f, 0) }, 0.02f, 0.02f, 6, 2);
        p.ClearRoot();
        // feedback squiggles, a wave that grows louder as it goes
        Squiggle(p, hot, V(-0.8f, 2.35f, 0.3f), -1, 0.1f, 1.6f, 0.0f);
        Squiggle(p, cyan, V(-0.85f, 2.0f, 0.35f), -1, 0.14f, 1.4f, 1.0f);
        Squiggle(p, yel, V(0.8f, 2.35f, 0.3f), 1, 0.11f, 1.5f, 0.5f);
        Squiggle(p, hot, V(0.85f, 1.98f, 0.35f), 1, 0.14f, 1.3f, 2.0f);
        Squiggle(p, cyan, V(0.8f, 1.68f, 0.4f), 1, 0.09f, 1.1f, 1.5f);
        return Make2("Boss_FeedbackFiend", p);
    }
    internal static Vector2 V2(float a, float b) { return new Vector2(a, b); }
    internal static Vector3[] Circle(float r, int n, float z)
    {
        var o = new Vector3[n + 2]; for (int i = 0; i < n + 2; i++) { float a = (float)i / n * Mathf.PI * 2f; o[i] = V(Mathf.Cos(a) * r, z, Mathf.Sin(a) * r); }
        return o;
    }
    internal static void Squiggle(Part p, Material m, Vector3 start, int dir, float amp, float len, float ph)
    {
        int n = 56; var pts = new Vector3[n];
        for (int k = 0; k < n; k++) { float t = k / (n - 1f); float a = amp * (0.15f + t) * Mathf.Sin(t * 22f + ph); pts[k] = start + V(dir * t * len, a, 0.15f * t); }
        p.B(m).Tube(pts, 0.03f, 0.022f, 7);
    }

    internal static GameObject BuildCreep()
    {
        var p = new Part();
        var vel = Lit("C_velvet", "#a8192e", 0.08f); var vel2 = Lit("C_velvet_dark", "#7c1223", 0.08f);
        var hole = Lit("C_hole", "#240912", 0.2f); var shoe = Lit("C_shoe", "#5a3a22", 0.35f);
        var prof = Catmull(new[] { V(0.02f, 2.3f, 0), V(0.2f, 2.26f, 0), V(0.3f, 2.1f, 0), V(0.4f, 1.8f, 0), V(0.5f, 1.35f, 0), V(0.62f, 0.85f, 0), V(0.76f, 0.4f, 0), V(0.86f, 0.1f, 0), V(0.88f, 0.0f, 0) }, 36);
        var pf = new Vector2[prof.Length]; for (int i = 0; i < prof.Length; i++) pf[i] = new Vector2(prof[i].x, prof[i].y);
        p.B(vel).Lathe(pf, 56, (ph, y) => 1f + (0.045f + 0.045f * Mathf.Clamp01(1f - y / 2f)) * Mathf.Sin(10f * ph + y * 1.3f) + 0.02f * Mathf.Sin(23f * ph));
        // the dark opening and the big eyes peeking out of it, over the edge of a flap she holds up
        p.B(hole).Super(V(0.0f, 1.58f, 0.34f), V(0.3f, 0.4f, 0.16f), 1f, 24, 18);
        for (int s = -1; s <= 1; s += 2)
        {
            p.B(mWhite).Super(V(s * 0.12f, 1.68f, 0.46f), V(0.115f, 0.15f, 0.07f), 1f, 18, 12);
            p.B(mPupil).Super(V(s * 0.12f - 0.035f, 1.66f, 0.525f), V(0.055f, 0.075f, 0.03f), 1f, 12, 9);
            p.B(mWhite).Super(V(s * 0.12f - 0.015f, 1.7f, 0.55f), V(0.016f, 0.016f, 0.01f), 1f, 8, 6);
        }
        p.B(mBlack).Tube(new[] { V(-0.26f, 1.9f, 0.42f), V(-0.12f, 1.97f, 0.46f), V(-0.04f, 1.93f, 0.47f) }, 0.018f, 0.018f, 6, 8);
        p.B(mBlack).Tube(new[] { V(0.04f, 1.93f, 0.47f), V(0.12f, 1.97f, 0.46f), V(0.26f, 1.9f, 0.42f) }, 0.018f, 0.018f, 6, 8);
        p.B(vel2).At(V(0f, 1.33f, 0.5f), Q(-12, 0, 0)).Super(Vector3.zero, V(0.36f, 0.19f, 0.07f), 0.5f, 22, 12);
        p.B(mGold).At(V(0f, 1.52f, 0.52f), Q(-12, 0, 0)).Tube(new[] { V(-0.34f, 0, 0), V(0, 0.01f, 0), V(0.34f, 0, 0) }, 0.014f, 0.014f, 6, 10);
        for (int s = -1; s <= 1; s += 2)
        {
            p.B(mWhite).Super(V(s * 0.37f, 1.45f, 0.56f), V(0.1f, 0.095f, 0.085f), 1f, 14, 10);
            for (int k = 0; k < 3; k++) p.B(mWhite).Super(V(s * (0.34f - k * 0.04f), 1.53f + k * 0.012f, 0.6f), V(0.03f, 0.04f, 0.028f), 1f, 8, 6);
        }
        // tie-back folds down the sides
        p.B(vel2).Tube(new[] { V(-0.42f, 2.0f, 0.2f), V(-0.46f, 1.5f, 0.3f), V(-0.5f, 0.8f, 0.46f), V(-0.62f, 0.15f, 0.62f) }, 0.05f, 0.08f, 8, 24);
        p.B(vel2).Tube(new[] { V(0.42f, 2.0f, 0.2f), V(0.46f, 1.5f, 0.3f), V(0.5f, 0.8f, 0.46f), V(0.62f, 0.15f, 0.62f) }, 0.05f, 0.08f, 8, 24);
        // gold rope tie with a tassel, gold fringe at the hem
        p.B(mGold).Tube(Ring(0.66f, 1.0f, 40), 0.03f, 0.03f, 6);
        p.B(mGold).Tube(new[] { V(0.1f, 1.0f, 0.69f), V(0.18f, 0.8f, 0.72f), V(0.2f, 0.62f, 0.72f) }, 0.022f, 0.022f, 6, 8);
        p.B(mGold).Super(V(0.2f, 0.52f, 0.72f), V(0.05f, 0.09f, 0.05f), 1f, 10, 8);
        p.B(mGold).Tube(Ring(0.89f, 0.045f, 56), 0.03f, 0.03f, 6);
        for (int i = 0; i < 14; i++) { float a = i / 14f * Mathf.PI * 2f; p.B(mGold).Super(V(Mathf.Cos(a) * 0.9f, 0.0f, Mathf.Sin(a) * 0.9f), V(0.03f, 0.05f, 0.03f), 1f, 8, 6); }
        // curtain rod as a silly hat
        p.B(mGold).Tube(new[] { V(-0.62f, 2.32f, 0), V(0.62f, 2.32f, 0) }, 0.035f, 0.035f, 8, 2);
        for (int s = -1; s <= 1; s += 2) p.B(mGold).Super(V(s * 0.66f, 2.32f, 0), V(0.075f, 0.075f, 0.075f), 1f, 12, 9);
        for (int i = 0; i < 5; i++) p.B(mGold).Tube(RingX(-0.4f + i * 0.2f, 2.32f, 0.07f, 16), 0.012f, 0.012f, 5);
        // little shoes poking out under the hem
        for (int s = -1; s <= 1; s += 2) p.B(shoe).Super(V(s * 0.22f, 0.07f, 0.8f), V(0.14f, 0.075f, 0.2f), 0.8f, 14, 10);
        return Make2("Boss_CurtainCreep", p);
    }
    internal static Vector3[] Ring(float r, float y, int n)
    {
        var o = new Vector3[n + 1]; for (int i = 0; i <= n; i++) { float a = (float)i / n * Mathf.PI * 2f; o[i] = V(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r); }
        return o;
    }
    internal static Vector3[] RingX(float x, float y, float r, int n)
    {
        var o = new Vector3[n + 1]; for (int i = 0; i <= n; i++) { float a = (float)i / n * Mathf.PI * 2f; o[i] = V(x, y + Mathf.Cos(a) * r, Mathf.Sin(a) * r); }
        return o;
    }

    // ================================================================ the stage and the shots
    internal static Camera s_Cam; internal static GameObject s_CamGo;
    internal static void Stage(Color wall, bool wide)
    {
        UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Single);
        var sun = new GameObject("Sun"); var l = sun.AddComponent<Light>(); l.type = LightType.Directional; l.intensity = 1.2f; l.color = new Color(1f, 0.96f, 0.9f); l.shadows = LightShadows.Soft;
        sun.transform.rotation = Quaternion.Euler(40f, 158f, 0f);
        RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.66f, 0.68f, 0.76f);
        RenderSettings.skybox = null; RenderSettings.fog = false;
        var floorM = Lit("stage_floor", "#d9d4cf", 0.1f); var wallM = LitC("stage_wall_" + (wide ? "w" : "n"), wall, 0.05f);
        var ground = GameObject.CreatePrimitive(PrimitiveType.Plane); ground.transform.localScale = new Vector3(4f, 1f, 4f); ground.GetComponent<Renderer>().sharedMaterial = floorM;
        var back = GameObject.CreatePrimitive(PrimitiveType.Quad); back.transform.position = V(0, 4f, -5f); back.transform.localScale = new Vector3(30f, 12f, 1f); back.GetComponent<Renderer>().sharedMaterial = wallM; back.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        // a low round stage
        var pod = GameObject.CreatePrimitive(PrimitiveType.Cylinder); pod.transform.position = V(0, -0.02f, 0.5f); pod.transform.localScale = new Vector3(wide ? 12.5f : 9.5f, 0.03f, 5.5f); pod.GetComponent<Renderer>().sharedMaterial = Lit("stage_pod", "#c9c2d6", 0.15f);
        UnityEngine.Object.DestroyImmediate(pod.GetComponent<Collider>()); UnityEngine.Object.DestroyImmediate(ground.GetComponent<Collider>()); UnityEngine.Object.DestroyImmediate(back.GetComponent<Collider>());
        s_CamGo = new GameObject("Cam"); s_Cam = s_CamGo.AddComponent<Camera>(); s_Cam.clearFlags = CameraClearFlags.SolidColor; s_Cam.backgroundColor = wall; s_Cam.fieldOfView = 30f; s_Cam.nearClipPlane = 0.1f; s_Cam.farClipPlane = 80f;
    }
    internal static void Blob(Vector3 at, float rx, float rz)
    {
        var b = GameObject.CreatePrimitive(PrimitiveType.Cylinder); b.transform.position = V(at.x, 0.006f, at.z); b.transform.localScale = new Vector3(rx * 2f, 0.002f, rz * 2f);
        b.GetComponent<Renderer>().sharedMaterial = Lit("blob", "#a9a4b3", 0.0f); UnityEngine.Object.DestroyImmediate(b.GetComponent<Collider>());
        b.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
    }
    internal static void Snap(string name, Vector3 at, Vector3 look, int w = 1280, int h = 720)
    {
        s_CamGo.transform.position = at; s_CamGo.transform.LookAt(look);
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 }; s_Cam.targetTexture = rt; s_Cam.Render();
        RenderTexture.active = rt; var tex = new Texture2D(w, h, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
        RenderTexture.active = null; s_Cam.targetTexture = null;
        Directory.CreateDirectory(ShotDir); File.WriteAllBytes(ShotDir + "/" + name + ".png", tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex); rt.Release(); UnityEngine.Object.DestroyImmediate(rt);
        Debug.Log("WT_GREM13_SHOT " + name);
    }

    internal static readonly Color[] ColA =
    {
        new Color(0.15f, 0.78f, 0.80f), new Color(0.95f, 0.38f, 0.70f), new Color(0.55f, 0.85f, 0.22f), new Color(1.00f, 0.45f, 0.20f), new Color(0.58f, 0.40f, 0.95f), new Color(1.00f, 0.92f, 0.30f),
    };
    internal static readonly Color[] ColB =
    {
        new Color(0.25f, 0.62f, 1.00f), new Color(0.95f, 0.30f, 0.45f), new Color(0.35f, 0.88f, 0.55f), new Color(1.00f, 0.72f, 0.18f), new Color(0.78f, 0.45f, 1.00f), new Color(0.20f, 0.85f, 0.85f),
    };
    // small, small, medium, medium, large, large
    internal static readonly float[] Sizes = { 0.7f, 0.7f, 1f, 1f, 1.4f, 1.4f };
    internal static readonly string[] PropsA = { "pick", "stick", "plug", "mic", "sign", "cymbal" };
    internal static readonly string[] PropsB = { "plug", "pick", "sign", "stick", "cymbal", "mic" };
    internal static readonly string[] NamesA = { "teal_small", "pink_small", "lime_medium", "orange_medium", "violet_large", "lemon_large" };
    internal static readonly string[] NamesB = { "blue_small", "red_small", "green_medium", "amber_medium", "purple_large", "cyan_large" };

    internal static float[] Xs(float k, float gap)
    {
        float[] w = new float[6]; float tot = 0; for (int i = 0; i < 6; i++) { w[i] = k * Sizes[i] + gap; tot += w[i]; }
        var x = new float[6]; float c = -tot / 2f; for (int i = 0; i < 6; i++) { x[i] = -(c + w[i] / 2f); c += w[i]; }   // the camera looks down -z, so +x is on its left: smallest on the left of the picture
        return x;
    }

    internal static void Go()
    {
        SharedMats();
        // ---- shot 1: direction A
        Stage(Hex("#b7c4da"), false);
        var xs = Xs(0.78f, 0.1f);
        for (int i = 0; i < 6; i++)
        {
            var g = BuildA(NamesA[i], ColA[i], i % 3, PropsA[i], new[] { 3, 3, 5, 5, 7, 7 }[i], i * 1.7f + 0.5f, Sizes[i]);
            g.transform.position = V(xs[i], 0, -0.1f * (Sizes[i] - 1f)); g.transform.rotation = Q(0, -xs[i] * 6.5f, 0); g.transform.localScale = Vector3.one * Sizes[i];
            Blob(g.transform.position, 0.3f * Sizes[i], 0.22f * Sizes[i]);
        }
        Snap("13_gremlin_concepts_1", V(0f, 0.9f, 6.7f), V(0f, 0.62f, 0f));
        // ---- shot 2: direction B
        Stage(Hex("#c8bfd6"), false);
        xs = Xs(0.62f, 0.12f);
        for (int i = 0; i < 6; i++)
        {
            var g = BuildB(NamesB[i], ColB[i], PropsB[i], i * 2.3f + 0.7f, Sizes[i]);
            g.transform.position = V(xs[i], 0, -0.1f * (Sizes[i] - 1f)); g.transform.rotation = Q(0, -xs[i] * 6.5f, 0); g.transform.localScale = Vector3.one * Sizes[i];
            Blob(g.transform.position, 0.22f * Sizes[i], 0.2f * Sizes[i]);
        }
        Snap("13_gremlin_concepts_2", V(0f, 1.0f, 6.4f), V(0f, 0.9f, 0f));
        // ---- closeup: one face of each
        Stage(Hex("#c6cde0"), false);
        var ca = BuildA("closeup_A", ColA[3], 2, "pick", 5, 4.2f, 1f); ca.transform.position = V(-0.55f, 0, 0); ca.transform.rotation = Q(0, 16, 0);
        var cb = BuildB("closeup_B", ColB[0], "pick", 5.5f, 1f); cb.transform.position = V(0.6f, 0, 0); cb.transform.rotation = Q(0, -16, 0);
        Snap("13_gremlin_concepts_closeup", V(0f, 0.72f, 2.65f), V(0f, 0.66f, 0f));
        // ---- shot 3: bosses with a normal gremlin and her
        Stage(Hex("#bcc3d6"), true);
        var fiend = BuildFiend(); fiend.transform.position = V(0.1f, 0, 0.2f); fiend.transform.rotation = Q(0, -8, 0);
        var creep = BuildCreep(); creep.transform.position = V(3.0f, 0, -0.1f); creep.transform.rotation = Q(0, -16, 0);
        var gm = BuildA("boss_scale_gremlin", ColA[2], 0, "plug", 5, 2.2f, 1.0f); gm.transform.position = V(-1.2f, 0, 1.7f); gm.transform.rotation = Q(0, -8, 0);
        Blob(fiend.transform.position, 1.0f, 0.8f); Blob(creep.transform.position, 1.0f, 0.95f); Blob(gm.transform.position, 0.32f, 0.24f);
        PlaceHer(V(-3.2f, 0, 0.7f));
        Snap("13_gremlin_concepts_3", V(0.0f, 1.45f, 10.2f), V(-0.1f, 1.15f, 0f));
        var sb = new System.Text.StringBuilder("WT_GREM13_VERTS_ALL");
        foreach (var kv in s_VertLog) sb.Append(' ').Append(kv.Key).Append('=').Append(kv.Value);
        Debug.Log(sb.ToString());
    }

    // her and Bellatrix are the game's own rigs; their bodies are built at runtime, so the dresser's Make is called here (read only use of the runtime code, by reflection)
    internal static void Dress(GameObject g)
    {
        MonoBehaviour body = null;
        foreach (var mb in g.GetComponents<MonoBehaviour>()) if (mb != null && mb.GetType().Name == "Char12Body") body = mb;
        if (body == null) { Debug.Log("WT_GREM13 no Char12Body on " + g.name); return; }
        var t = body.GetType(); const System.Reflection.BindingFlags F = System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var look = t.GetField("look", F).GetValue(body);
        var avatar = look.GetType().GetMethod("ToAvatar", F).Invoke(look, null);
        t.GetMethod("EnsureShape", F).Invoke(body, null);
        t.GetMethod("Apply", F).Invoke(body, new[] { avatar });
        Debug.Log("WT_GREM13 dressed " + g.name + " built=" + t.GetProperty("IsBuilt", F).GetValue(body));
    }
    // the rig stands in a T pose in the editor: bring the upper arms down beside her
    internal static void LowerArms(GameObject g)
    {
        var names = new List<string>();
        foreach (var t in g.GetComponentsInChildren<Transform>())
        {
            string n = t.name.ToLowerInvariant();
            if (n.Contains("arm") && (n.Contains("upper") || n.StartsWith("arm"))) names.Add(t.name);
        }
        Debug.Log("WT_GREM13 arm bones: " + string.Join(",", names));
        foreach (var t in g.GetComponentsInChildren<Transform>())
        {
            string n = t.name.ToLowerInvariant();
            if (!(n.Contains("arm") && n.Contains("upper")) || n.Contains("twist") || n.Contains("control")) continue;
            float side = Mathf.Sign(Vector3.Dot(t.position - g.transform.position, g.transform.right));
            t.rotation = Quaternion.AngleAxis(-side * 68f, g.transform.forward) * t.rotation;
        }
    }
    internal static Bounds BoundsOf(GameObject g)
    {
        var b = new Bounds(g.transform.position, Vector3.zero); bool any = false;
        foreach (var r in g.GetComponentsInChildren<Renderer>()) { if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); }
        return b;
    }
    internal static void PlaceHer(Vector3 at, float dogDx = 0.7f)
    {
        var star = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/World/Art12/Characters/Prefabs/Star12.prefab");
        if (star == null) { Debug.Log("WT_GREM13 her=missing"); return; }
        var g = (GameObject)PrefabUtility.InstantiatePrefab(star); g.transform.position = at; g.transform.rotation = Q(0, 22, 0);
        try { Dress(g); } catch (Exception e) { Debug.Log("WT_GREM13 dress failed " + e.Message); }
        LowerArms(g);
        var b = BoundsOf(g);
        Debug.Log("WT_GREM13 her size=" + b.size.ToString("F2") + " min=" + b.min.ToString("F2"));
        var dog = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/World/Art12/Characters/Prefabs/Riff12.prefab");
        if (dog != null)
        {
            var d = (GameObject)PrefabUtility.InstantiatePrefab(dog); d.transform.position = at + V(dogDx, 0, 0.6f); d.transform.rotation = Q(0, 35, 0);
            try { Dress(d); } catch (Exception e) { Debug.Log("WT_GREM13 dress dog failed " + e.Message); }
            Debug.Log("WT_GREM13 dog size=" + BoundsOf(d).size.ToString("F2"));
        }
    }
}
