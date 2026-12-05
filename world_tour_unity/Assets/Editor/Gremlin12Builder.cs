// Stage 12X gremlins (GREMART): builds the ornament thief, Assets/World/Season/Christmas/Gremlins/Gremlin12.prefab, its meshes and materials, all our own geometry made
// in code (no outside assets). Editor only. Batch methods (run with a GPU, no -nographics):
//   Gremlin12Builder.BuildAll   the prefab, meshes, materials (idempotent: same paths, same GUIDs)
//   Gremlin12Builder.Lineup     BuildAll, then renders the six colours in day light to unity_team/shots/phase12x/12XG_gremlin_lineup.png (and a close-up)
// The prefab: root Gremlin12 (component Gremlin12Look) with Rig (body, arms, eyes with pupils, face, tongue, hat, cables), a Shadow blob and three particle
// systems (confetti, notes, sparks) outside the rig so the show goes on after the body is hidden.
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using WorldTour.World;

public static class Gremlin12Builder
{
    public const string Dir = "Assets/World/Season/Christmas/Gremlins", MatDir = Dir + "/Materials", MeshDir = Dir + "/Meshes", PrefabPath = Dir + "/Gremlin12.prefab";
    const string PipelinePath = "Assets/World/Settings/UniversalRP_3D.asset";

    public static void BuildAll() { Run("Gremlin12Builder.BuildAll", () => { Build(); }); }
    public static void Lineup() { Run("Gremlin12Builder.Lineup", () => { Build(); Shots(); }); }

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
            Debug.Log("GREM12 " + label + ": done");
        }
        catch (Exception e) { Debug.LogError("GREM12 " + label + " failed: " + e); code = 1; }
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

    // ---------------------------------------------------------------- mesh kit
    static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }
    static float Hash(int a, int b, int salt)
    {
        float s = Mathf.Sin(a * 12.9898f + b * 78.233f + salt * 37.719f) * 43758.5453f; return s - Mathf.Floor(s);
    }

    sealed class MB
    {
        public readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>();
        public readonly List<Vector2> uv = new List<Vector2>();
        public readonly List<int> t = new List<int>();

        public void Sphere(Vector3 c, Vector3 r, int lon, int lat, float fuzz = 0f, int salt = 0, float spikes = 0f)
        {
            int b0 = v.Count;
            for (int i = 0; i <= lat; i++)
            {
                float th = Mathf.PI * i / lat;
                for (int j = 0; j <= lon; j++)
                {
                    float ph = Mathf.PI * 2f * j / lon;
                    Vector3 d = V(Mathf.Sin(th) * Mathf.Cos(ph), Mathf.Cos(th), Mathf.Sin(th) * Mathf.Sin(ph));
                    int ii = (i == 0 || i == lat) ? 0 : i, jj = (i == 0 || i == lat) ? 0 : j % lon;
                    float f = 1f;
                    if (fuzz > 0f)
                    {
                        float h = Hash(ii, jj, salt), h2 = Hash(ii, jj, salt + 91);
                        f += fuzz * (h - 0.5f) + (h2 > 0.84f ? spikes : 0f);
                    }
                    v.Add(c + Vector3.Scale(d * f, r));
                    n.Add(new Vector3(d.x / r.x, d.y / r.y, d.z / r.z).normalized);
                    uv.Add(new Vector2((float)j / lon, (float)i / lat));
                }
            }
            int row = lon + 1;
            for (int i = 0; i < lat; i++)
                for (int j = 0; j < lon; j++)
                {
                    int a = b0 + i * row + j, b = a + 1, c2 = a + row, d2 = c2 + 1;
                    t.Add(a); t.Add(b); t.Add(c2); t.Add(b); t.Add(d2); t.Add(c2);
                }
        }

        public void Torus(Vector3 c, float R, float r, int segs, int sides)
        {
            int b0 = v.Count;
            for (int i = 0; i <= segs; i++)
            {
                float a = Mathf.PI * 2f * i / segs; Vector3 rad = V(Mathf.Cos(a), 0, Mathf.Sin(a));
                for (int j = 0; j <= sides; j++)
                {
                    float b = Mathf.PI * 2f * j / sides; Vector3 nn = rad * Mathf.Cos(b) + V(0, Mathf.Sin(b), 0);
                    v.Add(c + rad * R + nn * r); n.Add(nn); uv.Add(new Vector2((float)i / segs, (float)j / sides));
                }
            }
            int row = sides + 1;
            for (int i = 0; i < segs; i++)
                for (int j = 0; j < sides; j++)
                {
                    int a = b0 + i * row + j, b = a + 1, c2 = a + row, d2 = c2 + 1;
                    t.Add(a); t.Add(b); t.Add(c2); t.Add(b); t.Add(d2); t.Add(c2);
                }
        }

        // a tube along a polyline with a radius per point (parallel-transported frame); round caps are cones to a point
        public void Tube(Vector3[] p, float[] rad, int sides, bool capStart = true, bool capEnd = true)
        {
            int N = p.Length; if (N < 2) return;
            var tan = new Vector3[N];
            for (int i = 0; i < N; i++) tan[i] = ((i < N - 1 ? p[i + 1] : p[i]) - (i > 0 ? p[i - 1] : p[i])).normalized;
            Vector3 up = Mathf.Abs(Vector3.Dot(tan[0], Vector3.up)) > 0.9f ? Vector3.right : Vector3.up;
            Vector3 side = Vector3.Cross(tan[0], up).normalized; Vector3 nrm = Vector3.Cross(side, tan[0]).normalized;
            int b0 = v.Count;
            for (int i = 0; i < N; i++)
            {
                if (i > 0)
                {
                    Vector3 axis = Vector3.Cross(tan[i - 1], tan[i]);
                    if (axis.sqrMagnitude > 1e-8f) { float ang = Mathf.Asin(Mathf.Clamp(axis.magnitude, -1f, 1f)) * Mathf.Rad2Deg; var q = Quaternion.AngleAxis(ang, axis.normalized); nrm = q * nrm; side = q * side; }
                }
                for (int j = 0; j <= sides; j++)
                {
                    float a = Mathf.PI * 2f * j / sides;
                    Vector3 d = nrm * Mathf.Cos(a) + side * Mathf.Sin(a);
                    v.Add(p[i] + d * rad[i]); n.Add(d); uv.Add(new Vector2((float)j / sides, (float)i / (N - 1)));
                }
            }
            int row = sides + 1;
            for (int i = 0; i < N - 1; i++)
                for (int j = 0; j < sides; j++)
                {
                    int a = b0 + i * row + j, b = a + 1, c2 = a + row, d2 = c2 + 1;
                    t.Add(a); t.Add(b); t.Add(c2); t.Add(b); t.Add(d2); t.Add(c2);
                }
            if (capEnd) Cap(p[N - 1], tan[N - 1], b0 + (N - 1) * row, sides, rad[N - 1] * 0.9f, true);
            if (capStart) Cap(p[0], -tan[0], b0, sides, rad[0] * 0.9f, false);
        }

        void Cap(Vector3 c, Vector3 dir, int ringStart, int sides, float r, bool end)
        {
            int tip = v.Count; v.Add(c + dir * r); n.Add(dir); uv.Add(new Vector2(0.5f, end ? 1f : 0f));
            for (int j = 0; j < sides; j++)
            {
                int a = ringStart + j, b = a + 1;
                t.Add(a); t.Add(tip); t.Add(b); t.Add(a); t.Add(b); t.Add(tip);
            }
        }

        public void Box(Vector3 c, Vector3 size, Quaternion rot)
        {
            Vector3 h = size * 0.5f;
            Vector3[] nz = { V(0, 0, 1), V(0, 0, -1), V(1, 0, 0), V(-1, 0, 0), V(0, 1, 0), V(0, -1, 0) };
            foreach (var nn in nz)
            {
                Vector3 u = Mathf.Abs(nn.y) > 0.5f ? V(1, 0, 0) : V(0, 1, 0), w = Vector3.Cross(nn, u);
                int b0 = v.Count;
                for (int k = 0; k < 4; k++)
                {
                    float su = (k == 0 || k == 3) ? -1 : 1, sw = (k < 2) ? -1 : 1;
                    Vector3 lp = Vector3.Scale(nn + u * su + w * sw, h);
                    v.Add(c + rot * lp); n.Add(rot * nn); uv.Add(new Vector2((su + 1) / 2, (sw + 1) / 2));
                }
                t.Add(b0); t.Add(b0 + 1); t.Add(b0 + 2); t.Add(b0); t.Add(b0 + 2); t.Add(b0 + 3);
                // make faces point outward
                Vector3 e1 = v[b0 + 1] - v[b0], e2 = v[b0 + 2] - v[b0], fn = Vector3.Cross(e1, e2);
                if (Vector3.Dot(fn, rot * nn) < 0f) { int s = t.Count; int tmp = t[s - 5]; t[s - 5] = t[s - 4]; t[s - 4] = tmp; tmp = t[s - 2]; t[s - 2] = t[s - 1]; t[s - 1] = tmp; }
            }
        }
    }

    static Mesh Compile(string path, params MB[] subs)
    {
        var verts = new List<Vector3>(); var norms = new List<Vector3>(); var uvs = new List<Vector2>();
        var m = new Mesh { name = Path.GetFileNameWithoutExtension(path) };
        m.subMeshCount = subs.Length;
        var tris = new List<int[]>();
        foreach (var s in subs)
        {
            int off = verts.Count; verts.AddRange(s.v); norms.AddRange(s.n); uvs.AddRange(s.uv);
            var ti = new int[s.t.Count]; for (int i = 0; i < ti.Length; i++) ti[i] = s.t[i] + off; tris.Add(ti);
        }
        m.SetVertices(verts); m.SetNormals(norms); m.SetUVs(0, uvs);
        for (int i = 0; i < subs.Length; i++) m.SetTriangles(tris[i], i);
        m.RecalculateBounds();
        var old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (old != null) { EditorUtility.CopySerialized(m, old); EditorUtility.SetDirty(old); UnityEngine.Object.DestroyImmediate(m); return old; }
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    // ---------------------------------------------------------------- materials
    static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }

    static Material NewMat(string name, string shader)
    {
        string path = MatDir + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        var sh = Shader.Find(shader);
        if (sh == null) throw new Exception("shader not found: " + shader);
        if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); }
        else m.shader = sh;
        m.shaderKeywords = new string[0];
        return m;
    }

    static Material Lit(string name, string hex, float smooth, float metal = 0f)
    {
        var m = NewMat(name, "Universal Render Pipeline/Lit");
        m.SetFloat("_WorkflowMode", 1f);
        m.SetColor("_BaseColor", Hex(hex)); m.SetTexture("_BaseMap", null);
        m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", metal);
        m.SetFloat("_Surface", 0f); m.SetFloat("_ZWrite", 1f); m.SetFloat("_SrcBlend", (float)BlendMode.One); m.SetFloat("_DstBlend", (float)BlendMode.Zero);
        m.renderQueue = -1; m.SetOverrideTag("RenderType", "Opaque");
        m.DisableKeyword("_EMISSION"); m.SetColor("_EmissionColor", Color.black); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
        m.enableInstancing = true;
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material Fx(string name, float shape, bool additive)
    {
        var m = NewMat(name, "WorldTour/Gremlin12Fx");
        m.SetFloat("_Shape", shape); m.SetFloat("_Boost", 1f);
        m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", additive ? (float)BlendMode.One : (float)BlendMode.OneMinusSrcAlpha);
        m.renderQueue = 3000; m.enableInstancing = true;
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material mStatic, mWhite, mPupil, mDark, mCheek, mTongue, mFeet, mHatRed, mHatWhite, mCableDark, mCableYellow, mCableLight, mGold, mFxNote, mFxChip, mFxSpark, mFxBlob;

    static void MakeMaterials()
    {
        mStatic = NewMat("gm_static", "WorldTour/Gremlin12Static");
        mStatic.SetColor("_Tint", Gremlin12Look.Palette[0]); mStatic.SetFloat("_Cells", 44f); mStatic.SetFloat("_Rate", 12f); mStatic.SetFloat("_Glow", 0.35f); mStatic.SetFloat("_Flash", 0f);
        mStatic.enableInstancing = false; EditorUtility.SetDirty(mStatic);
        mWhite = Lit("gm_eye_white", "#fbfbff", 0.75f);
        mPupil = Lit("gm_pupil", "#101018", 0.9f);
        mDark = Lit("gm_face_dark", "#3a0f1c", 0.3f);
        mCheek = Lit("gm_cheek", "#ff8fb0", 0.25f);
        mTongue = Lit("gm_tongue", "#ff5c8a", 0.55f);
        mFeet = Lit("gm_feet", "#3a3846", 0.35f);
        mHatRed = Lit("gm_hat_red", "#d42f2a", 0.3f);
        mHatWhite = Lit("gm_hat_white", "#f6f8fc", 0.15f);
        mCableDark = Lit("gm_cable_dark", "#2c2c32", 0.45f);
        mCableYellow = Lit("gm_cable_yellow", "#f2c84b", 0.4f);
        mCableLight = Lit("gm_cable_light", "#e8e4d8", 0.35f);
        mGold = Lit("gm_gold", "#e0b04a", 0.5f, 0.35f);
        mFxNote = Fx("gm_fx_note", 1f, false);
        mFxChip = Fx("gm_fx_chip", 2f, false);
        mFxSpark = Fx("gm_fx_spark", 3f, true);
        mFxBlob = Fx("gm_fx_blob", 4f, false);
        AssetDatabase.SaveAssets();
    }

    // ---------------------------------------------------------------- the parts (units: metres, +z forward, pivot on the ground between the feet)
    static readonly Vector3 BodyC = new Vector3(0f, 0.385f, 0f), BodyR = new Vector3(0.30f, 0.27f, 0.28f);
    static readonly Vector3 EyeC = new Vector3(0f, 0.455f, 0.205f);

    static float SurfaceZ(float x, float y)
    {
        float k = 1f - (x * x) / (BodyR.x * BodyR.x) - ((y - BodyC.y) * (y - BodyC.y)) / (BodyR.y * BodyR.y);
        return BodyR.z * Mathf.Sqrt(Mathf.Max(0.02f, k));
    }

    static Mesh BodyMesh()
    {
        var b = new MB(); b.Sphere(BodyC, BodyR, 34, 24, 0.075f, 5, 0.1f);
        return Compile(MeshDir + "/Gm_Body.asset", b);
    }

    static Mesh ArmMesh(bool left)
    {
        var b = new MB();
        // pivot at the shoulder; the arm hangs down and a little outward
        b.Sphere(V(0f, -0.085f, 0f), V(0.052f, 0.098f, 0.052f), 14, 10, 0.1f, left ? 11 : 12, 0.06f);
        return Compile(MeshDir + "/Gm_Arm" + (left ? "L" : "R") + ".asset", b);
    }

    static Mesh EyesMesh()
    {
        var b = new MB();
        b.Sphere(V(-0.098f, 0f, 0f), V(0.085f, 0.09f, 0.08f), 18, 12);
        b.Sphere(V(0.098f, 0f, 0f), V(0.085f, 0.09f, 0.08f), 18, 12);
        return Compile(MeshDir + "/Gm_Eyes.asset", b);
    }

    static Mesh PupilMesh()
    {
        var b = new MB(); b.Sphere(Vector3.zero, V(0.047f, 0.05f, 0.03f), 14, 10);
        var hl = new MB(); hl.Sphere(V(0.016f, 0.02f, 0.024f), V(0.014f, 0.014f, 0.01f), 8, 6);
        return Compile(MeshDir + "/Gm_Pupil.asset", b, hl);
    }

    static Mesh FaceMesh()
    {
        var dark = new MB(); var cheek = new MB();
        // a smile on the body's front
        int n = 12; var pts = new Vector3[n]; var rad = new float[n];
        for (int i = 0; i < n; i++)
        {
            float u = i / (float)(n - 1) * 2f - 1f; float x = u * 0.085f; float y = 0.335f - 0.04f * (1f - u * u);
            pts[i] = V(x, y, SurfaceZ(x, y) + 0.003f); rad[i] = 0.0095f * (1f - 0.35f * Mathf.Abs(u));
        }
        dark.Tube(pts, rad, 6);
        // brows: inner ends low, a mischievous look
        foreach (float s in new[] { -1f, 1f })
        {
            var bp = new Vector3[5]; var br = new float[5];
            for (int i = 0; i < 5; i++)
            {
                float u = i / 4f; float x = s * Mathf.Lerp(0.045f, 0.155f, u); float y = Mathf.Lerp(0.566f, 0.592f, u) + 0.01f * Mathf.Sin(u * Mathf.PI);
                bp[i] = V(x, y, SurfaceZ(x, y) + 0.004f); br[i] = 0.0105f;
            }
            dark.Tube(bp, br, 6);
            float cx = s * 0.175f, cy = 0.345f; cheek.Sphere(V(cx, cy, SurfaceZ(cx, cy) - 0.005f), V(0.036f, 0.026f, 0.026f), 12, 8);
        }
        return Compile(MeshDir + "/Gm_Face.asset", dark, cheek);
    }

    static Mesh TongueMesh()
    {
        var b = new MB(); b.Sphere(V(0f, -0.05f, 0f), V(0.034f, 0.055f, 0.014f), 12, 10);
        var line = new MB(); line.Tube(new[] { V(0f, -0.012f, 0.0135f), V(0f, -0.07f, 0.0135f) }, new[] { 0.0035f, 0.0035f }, 5, false, false);
        return Compile(MeshDir + "/Gm_Tongue.asset", b, line);
    }

    static Mesh FeetMesh()
    {
        var b = new MB();
        foreach (float s in new[] { -1f, 1f })
        {
            b.Sphere(V(s * 0.115f, 0.052f, 0.065f), V(0.085f, 0.055f, 0.115f), 16, 10);
            for (int k = -1; k <= 1; k++) b.Sphere(V(s * 0.115f + k * 0.045f, 0.04f, 0.165f), V(0.024f, 0.028f, 0.03f), 8, 6);
        }
        return Compile(MeshDir + "/Gm_Feet.asset", b);
    }

    // hat: pivot at the base centre on the head, built bent over to the side
    static Mesh HatMesh()
    {
        var red = new MB(); var white = new MB();
        int N = 12; float L = 0.30f; var pts = new Vector3[N + 1]; var rad = new float[N + 1];
        Vector3 pos = Vector3.zero; pts[0] = pos; rad[0] = 0.158f;
        for (int i = 1; i <= N; i++)
        {
            float t0 = (i - 0.5f) / N; float a = t0 * t0 * 1.9f + t0 * 0.2f;   // bends over more and more towards the tip
            pos += V(Mathf.Sin(a), Mathf.Cos(a), 0f) * (L / N);
            pts[i] = pos; float t = i / (float)N; rad[i] = 0.158f * Mathf.Pow(1f - t, 0.9f) + 0.012f;
        }
        red.Tube(pts, rad, 14, false, false);
        Vector3 tip = pts[N];
        white.Sphere(tip + V(0.01f, -0.015f, 0f), V(0.056f, 0.056f, 0.056f), 12, 9, 0.2f, 3, 0.15f);
        white.Torus(V(0f, 0.012f, 0f), 0.158f, 0.034f, 28, 8);
        return Compile(MeshDir + "/Gm_Hat.asset", red, white);
    }

    // cables: tangled strands growing from the back and top, curling, with a little plug at the end
    static Mesh CableMesh()
    {
        var dark = new MB(); var yellow = new MB(); var light = new MB(); var gold = new MB();
        var dirs = new[] { V(0.50f, 0.55f, -0.66f), V(-0.55f, 0.50f, -0.66f), V(0.82f, 0.20f, -0.52f), V(-0.84f, 0.15f, -0.52f), V(0.30f, 0.95f, -0.10f), V(-0.35f, 0.92f, -0.20f), V(0.05f, 0.30f, -0.95f), V(0.68f, 0.70f, 0.12f) };
        var mats = new[] { dark, yellow, light, dark, yellow, light, dark, yellow };
        for (int s = 0; s < dirs.Length; s++)
        {
            Vector3 d = dirs[s].normalized;
            Vector3 start = BodyC + Vector3.Scale(d, BodyR) * 0.97f;
            Vector3 perpA = Vector3.Cross(d, Vector3.up).normalized; if (perpA.sqrMagnitude < 0.01f) perpA = Vector3.right; Vector3 perpB = Vector3.Cross(d, perpA);
            int N = 26; float len = (d.y > 0.85f ? 0.17f : 0.22f + 0.04f * (s % 3)); float turns = 2.0f + 0.5f * (s % 2); float phase = s * 1.3f;
            var pts = new Vector3[N]; var rad = new float[N];
            for (int i = 0; i < N; i++)
            {
                float u = i / (float)(N - 1);
                float hr = 0.04f * Mathf.Sin(u * Mathf.PI * 0.9f) + 0.01f * u;
                Vector3 p = start + d * (len * u) + (perpA * Mathf.Cos(u * turns * Mathf.PI * 2f + phase) + perpB * Mathf.Sin(u * turns * Mathf.PI * 2f + phase)) * hr;
                p.y -= 0.26f * u * u * (s % 2 == 0 ? 1f : 0.7f);   // droops
                pts[i] = p; rad[i] = 0.0135f;
            }
            mats[s].Tube(pts, rad, 6, false, true);
            Vector3 tg = (pts[N - 1] - pts[N - 2]).normalized;
            gold.Box(pts[N - 1] + tg * 0.016f, V(0.034f, 0.016f, 0.032f), Quaternion.LookRotation(tg, Vector3.up));
        }
        return Compile(MeshDir + "/Gm_Cables.asset", dark, yellow, light, gold);
    }

    static Mesh ShadowMesh()
    {
        var m = new Mesh { name = "Gm_Shadow" };
        m.SetVertices(new List<Vector3> { V(-0.5f, 0, -0.5f), V(-0.5f, 0, 0.5f), V(0.5f, 0, 0.5f), V(0.5f, 0, -0.5f) });
        m.SetNormals(new List<Vector3> { V(0, 1, 0), V(0, 1, 0), V(0, 1, 0), V(0, 1, 0) });
        m.SetUVs(0, new List<Vector2> { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) });
        m.SetColors(new List<Color> { new Color(0, 0, 0, 0.5f), new Color(0, 0, 0, 0.5f), new Color(0, 0, 0, 0.5f), new Color(0, 0, 0, 0.5f) });
        m.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0);
        string path = MeshDir + "/Gm_Shadow.asset";
        var old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (old != null) { EditorUtility.CopySerialized(m, old); UnityEngine.Object.DestroyImmediate(m); return old; }
        AssetDatabase.CreateAsset(m, path); return m;
    }

    // ---------------------------------------------------------------- the prefab
    static GameObject Part(string name, Transform parent, Mesh mesh, Vector3 pos, params Material[] mats)
    {
        var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.localPosition = pos;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = go.AddComponent<MeshRenderer>(); r.sharedMaterials = mats;
        r.shadowCastingMode = ShadowCastingMode.On; r.receiveShadows = false;
        r.lightProbeUsage = LightProbeUsage.BlendProbes;
        return go;
    }

    static ParticleSystem MakePs(string name, Transform parent, Material mat, Vector3 pos)
    {
        var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.localPosition = pos;
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main; main.playOnAwake = false; main.loop = false; main.simulationSpace = ParticleSystemSimulationSpace.World;
        var em = ps.emission; em.enabled = true; em.rateOverTime = 0f;
        var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = mat; r.renderMode = ParticleSystemRenderMode.Billboard;
        r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
        return ps;
    }

    static ParticleSystem.MinMaxGradient RandomOf(params Color[] cs)
    {
        var g = new Gradient(); var ck = new GradientColorKey[cs.Length];
        for (int i = 0; i < cs.Length; i++) ck[i] = new GradientColorKey(cs[i], cs.Length == 1 ? 0f : i / (float)(cs.Length - 1));
        g.SetKeys(ck, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
        return new ParticleSystem.MinMaxGradient(g) { mode = ParticleSystemGradientMode.RandomColor };
    }

    static void FadeOut(ParticleSystem ps, float from)
    {
        var col = ps.colorOverLifetime; col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, from), new GradientAlphaKey(0f, 1f) });
        col.color = g;
    }

    public static GameObject BuildPrefab()
    {
        Folder(MatDir); Folder(MeshDir);
        MakeMaterials();
        var body = BodyMesh(); var armL = ArmMesh(true); var armR = ArmMesh(false); var eyes = EyesMesh(); var pupil = PupilMesh(); var face = FaceMesh();
        var tongue = TongueMesh(); var feet = FeetMesh(); var hat = HatMesh(); var cables = CableMesh(); var shadow = ShadowMesh();

        var root = new GameObject("Gremlin12");
        var rig = new GameObject("Rig").transform; rig.SetParent(root.transform, false);
        var look = root.AddComponent<Gremlin12Look>();
        var tinted = new List<Renderer>();

        tinted.Add(Part("Body", rig, body, Vector3.zero, mStatic).GetComponent<Renderer>());
        var aL = Part("ArmL", rig, armL, V(-0.305f, 0.43f, 0.02f), mStatic); aL.transform.localRotation = Quaternion.Euler(0, 0, -22f); tinted.Add(aL.GetComponent<Renderer>());
        var aR = Part("ArmR", rig, armR, V(0.305f, 0.43f, 0.02f), mStatic); aR.transform.localRotation = Quaternion.Euler(0, 0, 22f); tinted.Add(aR.GetComponent<Renderer>());
        Part("Feet", rig, feet, Vector3.zero, mFeet);
        Part("Face", rig, face, Vector3.zero, mDark, mCheek);
        var eyesGo = Part("Eyes", rig, eyes, EyeC, mWhite);
        var pL = Part("PupilL", eyesGo.transform, pupil, V(-0.098f, 0f, 0.058f), mPupil, mWhite); var pR = Part("PupilR", eyesGo.transform, pupil, V(0.098f, 0f, 0.058f), mPupil, mWhite);
        var tg = Part("Tongue", rig, tongue, V(0f, 0.302f, SurfaceZ(0f, 0.302f) + 0.012f), mTongue, mDark); tg.transform.localRotation = Quaternion.Euler(-8f, 0f, 0f);
        var hatGo = Part("Hat", rig, hat, V(0.0f, 0.585f, -0.025f), mHatRed, mHatWhite); hatGo.transform.localRotation = Quaternion.Euler(-7f, 0f, -8f);
        var cabGo = Part("Cables", rig, cables, Vector3.zero, mCableDark, mCableYellow, mCableLight, mGold);

        var sh = Part("Shadow", root.transform, shadow, V(0f, 0.02f, 0f), mFxBlob); sh.transform.localScale = new Vector3(0.9f, 1f, 0.9f);
        var shR = sh.GetComponent<MeshRenderer>(); shR.shadowCastingMode = ShadowCastingMode.Off;

        // particles (outside the rig)
        var conf = MakePs("FxConfetti", root.transform, mFxChip, V(0f, 0.38f, 0f));
        {
            var m = conf.main; m.startLifetime = new ParticleSystem.MinMaxCurve(1.3f, 1.9f); m.startSpeed = new ParticleSystem.MinMaxCurve(2.2f, 4.2f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.07f, 0.12f); m.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            m.gravityModifier = 0.9f; m.maxParticles = 120; m.duration = 2.5f;
            m.startColor = RandomOf(Gremlin12Look.Palette[0], new Color(1f, 0.82f, 0.25f), new Color(0.95f, 0.25f, 0.3f), Color.white, new Color(0.3f, 0.75f, 0.95f), new Color(0.4f, 0.85f, 0.4f));
            var sp = conf.shape; sp.shapeType = ParticleSystemShapeType.Sphere; sp.radius = 0.12f;
            var rot = conf.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-6f, 6f);
            var lim = conf.limitVelocityOverLifetime; lim.enabled = true; lim.dampen = 0.08f; lim.limit = 3f;
            var sz = conf.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.75f, 1f), new Keyframe(1f, 0.2f)));
            FadeOut(conf, 0.7f);
        }
        var nts = MakePs("FxNotes", root.transform, mFxNote, V(0f, 0.45f, 0f));
        {
            var m = nts.main; m.startLifetime = new ParticleSystem.MinMaxCurve(1.4f, 2.0f); m.startSpeed = new ParticleSystem.MinMaxCurve(0.9f, 1.7f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.2f, 0.3f); m.startRotation = new ParticleSystem.MinMaxCurve(-0.35f, 0.35f);
            m.gravityModifier = -0.12f; m.maxParticles = 40; m.duration = 2.5f;
            m.startColor = RandomOf(new Color(1f, 0.9f, 0.45f), new Color(1f, 0.55f, 0.75f), new Color(0.5f, 0.9f, 1f), Color.white, new Color(0.75f, 0.6f, 1f));
            var sp = nts.shape; sp.shapeType = ParticleSystemShapeType.Cone; sp.angle = 38f; sp.radius = 0.12f; sp.rotation = new Vector3(-90f, 0f, 0f);
            var ns = nts.noise; ns.enabled = true; ns.strength = 0.45f; ns.frequency = 0.9f; ns.quality = ParticleSystemNoiseQuality.Low;
            var sz = nts.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.3f), new Keyframe(0.15f, 1f), new Keyframe(0.8f, 1f), new Keyframe(1f, 0.5f)));
            FadeOut(nts, 0.6f);
        }
        var spk = MakePs("FxSparks", root.transform, mFxSpark, V(0f, 0.4f, 0.1f));
        {
            var m = spk.main; m.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.6f); m.startSpeed = new ParticleSystem.MinMaxCurve(1.2f, 2.8f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.22f); m.startRotation = new ParticleSystem.MinMaxCurve(0f, 1.2f); m.maxParticles = 80; m.duration = 1f;
            m.startColor = RandomOf(new Color(1f, 0.9f, 0.5f), Color.white, new Color(1f, 0.7f, 0.85f), new Color(0.6f, 0.95f, 1f));
            var sp = spk.shape; sp.shapeType = ParticleSystemShapeType.Sphere; sp.radius = 0.2f;
            var sz = spk.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.4f), new Keyframe(0.2f, 1f), new Keyframe(1f, 0f)));
        }

        look.rig = rig; look.eyes = eyesGo.transform; look.pupilL = pL.transform; look.pupilR = pR.transform; look.tongue = tg.transform; look.hat = hatGo.transform;
        look.cables = cabGo.transform; look.armL = aL.transform; look.armR = aR.transform; look.shadow = sh.transform;
        look.tinted = tinted.ToArray(); look.confetti = conf; look.notes = nts; look.sparks = spk;
        look.SetColorIndex(0);

        var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        UnityEngine.Object.DestroyImmediate(root);
        int verts = 0; foreach (var mm in new[] { body, armL, armR, eyes, pupil, face, tongue, feet, hat, cables, shadow }) verts += mm.vertexCount;
        Debug.Log("WT_GREM12_BUILD prefab=" + PrefabPath + " verts=" + verts + " renderers=" + prefab.GetComponentsInChildren<Renderer>(true).Length);
        return prefab;
    }

    // ---------------------------------------------------------------- the tree topper for her home (a furniture piece: 1 x 1 cell = 0.5 m, 0.7 m tall, pivot on the floor, faces south = -z)
    public const string TopperPath = Dir + "/Topper/furn_tree_topper.prefab";

    static Mesh StarMesh(string path, Vector3 centre, float rOut, float rIn, float depth, float tilt)
    {
        // a ten-point faceted star standing in the xy plane, front facing -z; flat shaded (every triangle its own vertices)
        var m = new MB();
        Vector3[] ring = new Vector3[10];
        for (int i = 0; i < 10; i++) { float a = Mathf.PI * 2f * i / 10f; float r = i % 2 == 0 ? rOut : rIn; ring[i] = centre + V(Mathf.Sin(a) * r, Mathf.Cos(a) * r, 0f); }
        Vector3 front = centre + V(0, 0, -depth), back = centre + V(0, 0, depth);
        void Tri(Vector3 a, Vector3 b, Vector3 c)
        {
            Vector3 nn = Vector3.Cross(b - a, c - a).normalized; int b0 = m.v.Count;
            m.v.Add(a); m.v.Add(b); m.v.Add(c); m.n.Add(nn); m.n.Add(nn); m.n.Add(nn); m.uv.Add(Vector2.zero); m.uv.Add(Vector2.right); m.uv.Add(Vector2.up);
            m.t.Add(b0); m.t.Add(b0 + 1); m.t.Add(b0 + 2);
        }
        for (int i = 0; i < 10; i++)
        {
            Vector3 p0 = ring[i], p1 = ring[(i + 1) % 10];
            Tri(front, p0, p1);   // clockwise seen from the front (-z): outward normal towards -z
            Tri(back, p1, p0);
        }
        return Compile(path, m);
    }

    static GameObject BuildTopper()
    {
        Folder(Dir + "/Topper");
        var gold = Lit("gm_topper_gold", "#f4c23c", 0.55f, 0.35f);
        gold.EnableKeyword("_EMISSION"); gold.SetColor("_EmissionColor", new Color(0.9f, 0.62f, 0.12f)); gold.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
        EditorUtility.SetDirty(gold);
        var red = Lit("gm_topper_red", "#d42f2a", 0.35f);
        var white = Lit("gm_topper_white", "#f6f8fc", 0.2f);
        var star = StarMesh(MeshDir + "/Gm_TopperStar.asset", V(0f, 0.47f, 0f), 0.245f, 0.105f, 0.055f, 0f);
        var b = new MB();
        // a short stem and a round base on the floor, a red bow under the star
        b.Tube(new[] { V(0f, 0.1f, 0f), V(0f, 0.25f, 0f) }, new[] { 0.028f, 0.024f }, 10, false, false);
        var baseM = new MB();
        baseM.Sphere(V(0f, 0.07f, 0f), V(0.2f, 0.07f, 0.2f), 20, 10);
        var bow = new MB();
        bow.Sphere(V(-0.07f, 0.245f, -0.01f), V(0.075f, 0.045f, 0.035f), 12, 8);
        bow.Sphere(V(0.07f, 0.245f, -0.01f), V(0.075f, 0.045f, 0.035f), 12, 8);
        bow.Sphere(V(0f, 0.245f, -0.02f), V(0.035f, 0.035f, 0.03f), 10, 8);
        var parts = Compile(MeshDir + "/Gm_TopperParts.asset", baseM, b, bow);
        var root = new GameObject("furn_tree_topper");
        Part("Star", root.transform, star, Vector3.zero, gold);
        Part("Parts", root.transform, parts, Vector3.zero, white, gold, red);
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, TopperPath);
        UnityEngine.Object.DestroyImmediate(root);
        var bd = new Bounds(); bool first = true;
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        foreach (var r in inst.GetComponentsInChildren<Renderer>()) { if (first) { bd = r.bounds; first = false; } else bd.Encapsulate(r.bounds); }
        UnityEngine.Object.DestroyImmediate(inst);
        Debug.Log("WT_GREM12_TOPPER prefab=" + TopperPath + " size=" + bd.size.ToString("F2") + " min.y=" + bd.min.y.ToString("F2"));
        return prefab;
    }

    // ---------------------------------------------------------------- the star sticker (journal art, the web stickers' look: black outline, white border, black drop shadow)
    public const string StickerDir = "Assets/Art/Sprites/stickers";

    static float SdPoly(Vector2 p, Vector2[] v)
    {
        float d = float.MaxValue; bool inside = false;
        for (int i = 0, j = v.Length - 1; i < v.Length; j = i++)
        {
            Vector2 a = v[i], b = v[j], e = b - a, w = p - a;
            float t = Mathf.Clamp01(Vector2.Dot(w, e) / e.sqrMagnitude);
            d = Mathf.Min(d, (w - e * t).magnitude);
            if ((a.y > p.y) != (b.y > p.y) && p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y) + a.x) inside = !inside;
        }
        return inside ? -d : d;
    }

    static float SdCircle(Vector2 p, Vector2 c, float r) { return (p - c).magnitude - r; }
    static float SdBox(Vector2 p, Vector2 c, Vector2 h, float rad) { Vector2 q = new Vector2(Mathf.Abs(p.x - c.x), Mathf.Abs(p.y - c.y)) - h + Vector2.one * rad; return new Vector2(Mathf.Max(q.x, 0), Mathf.Max(q.y, 0)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - rad; }

    static void StickerPng(string name, int w, int h, float k)
    {
        // pixel space, y down. The star: five points, centre (cx, cy); a Santa hat on its upper left point.
        float cx = 0.5f * w, cy = 0.62f * h, R = 0.355f * w, r = R * 0.46f;
        var star = new Vector2[10];
        for (int i = 0; i < 10; i++) { float a = Mathf.PI * 2f * i / 10f - Mathf.PI / 2f; float rr = i % 2 == 0 ? R : r; star[i] = new Vector2(cx + Mathf.Cos(a) * rr, cy + Mathf.Sin(a) * rr); }
        Vector2 tip = star[0];   // the top point
        Vector2 dir = (tip - new Vector2(cx, cy)).normalized, perp = new Vector2(-dir.y, dir.x);
        Vector2 hb = tip - dir * (0.03f * w);   // hat base centre, a little down the point
        float hw = 0.105f * w;
        var hat = new[] { hb + perp * hw, hb - perp * hw, hb + dir * (0.24f * w) + perp * (0.13f * w) };
        Vector2 pom = hat[2] + new Vector2(0.0f, 0.02f * h);
        Vector2 trimC = hb + dir * (0.01f * w);
        var px = new Color32[w * h];
        float ol = 9f * k, bd = 17f * k; Vector2 sh = new Vector2(10f, 10f) * k;
        Color32 black = new Color32(20, 16, 28, 255), whiteC = new Color32(255, 255, 255, 255), gold = new Color32(255, 211, 78, 255), gold2 = new Color32(255, 170, 40, 255), redC = new Color32(226, 58, 54, 255);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                float dStar = SdPoly(p, star), dHat = SdPoly(p, hat), dPom = SdCircle(p, pom, 0.045f * w);
                float dTrim = SdBox(p, trimC, new Vector2(hw * 1.18f, 0.022f * w), 0.02f * w);
                // trim is a rotated box: rotate p into the hat frame
                Vector2 q = p - trimC; Vector2 lq = new Vector2(Vector2.Dot(q, perp), Vector2.Dot(q, dir)); dTrim = SdBox(lq, Vector2.zero, new Vector2(hw * 1.2f, 0.024f * w), 0.02f * w);
                float dUnion = Mathf.Min(Mathf.Min(dStar, dHat), Mathf.Min(dPom, dTrim));
                Color32 c = new Color32(0, 0, 0, 0);
                float dShadow = SdPolyUnion(p - sh, star, hat, pom, 0.045f * w);
                if (dUnion < 0f)
                {
                    // painter's order: star, hat, trim, pom, each with a black ring of 6 px * k
                    c = gold;
                    float t = Mathf.Clamp01(((p.y - (cy - R)) / (2f * R)));
                    c = Color32.Lerp(gold, gold2, t * 0.7f);
                    if (dHat < 6f * k) c = black;
                    if (dHat < 0f) c = redC;
                    if (dTrim < 6f * k && dHat < 12f * k) c = black;
                    if (dTrim < 0f) c = whiteC;
                    if (dPom < 6f * k) c = black;
                    if (dPom < 0f) c = whiteC;
                    // a little shine streak on the star
                    Vector2 s0 = new Vector2(cx - 0.02f * w, cy - 0.12f * h), s1 = new Vector2(cx + 0.06f * w, cy - 0.18f * h);
                    Vector2 e = s1 - s0, wv = p - s0; float tt = Mathf.Clamp01(Vector2.Dot(wv, e) / e.sqrMagnitude);
                    if ((wv - e * tt).magnitude < 3.2f * k && dHat > 6f * k && dStar < -10f * k) c = whiteC;
                }
                else if (dUnion < ol) c = black;
                else if (dUnion < ol + bd) c = whiteC;
                else if (dShadow < ol + bd) c = black;
                px[(h - 1 - y) * w + x] = c;
            }
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false); tex.SetPixels32(px); tex.Apply();
        string path = StickerDir + "/" + name + ".png";
        File.WriteAllBytes(path, tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path);
        SpriteImport(path, new Vector2(0.404494f, 0.582353f));
    }

    static void SpriteImport(string path, Vector2 pivot)
    {
        var imp = AssetImporter.GetAtPath(path) as TextureImporter; if (imp == null) return;
        imp.textureType = TextureImporterType.Sprite; imp.spriteImportMode = SpriteImportMode.Single; imp.spritePixelsPerUnit = 200f;
        imp.mipmapEnabled = false; imp.alphaIsTransparency = true; imp.filterMode = FilterMode.Bilinear; imp.maxTextureSize = 2048;
        var st = new TextureImporterSettings(); imp.ReadTextureSettings(st); st.spriteAlignment = (int)SpriteAlignment.Custom; st.spriteMeshType = SpriteMeshType.FullRect; st.spriteExtrude = 1; imp.SetTextureSettings(st);
        imp.spritePivot = pivot;
        imp.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = "WebGL", overridden = true, maxTextureSize = 2048, format = TextureImporterFormat.DXT5Crunched, compressionQuality = 75, crunchedCompression = true, textureCompression = TextureImporterCompression.Compressed });
        imp.SaveAndReimport();
    }

    static float SdPolyUnion(Vector2 p, Vector2[] star, Vector2[] hat, Vector2 pom, float pr)
    {
        return Mathf.Min(Mathf.Min(SdPoly(p, star), SdPoly(p, hat)), SdCircle(p, pom, pr));
    }

    static void BuildSticker()
    {
        StickerPng("xmas_star", 356, 340, 1f);
        StickerPng("xmas_star_sm", 168, 160, 0.5f);
        Debug.Log("WT_GREM12_STICKER " + StickerDir + "/xmas_star.png (356x340) and xmas_star_sm.png (168x160)");
    }

    static void Build() { BuildPrefab(); BuildTopper(); BuildSticker(); }

    // ---------------------------------------------------------------- the lineup shot (day light, flat snow)
    static void Shots()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        var scene = UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Single);
        var sun = new GameObject("Sun"); var l = sun.AddComponent<Light>(); l.type = LightType.Directional; l.intensity = 1.15f; l.color = new Color(1f, 0.96f, 0.88f); sun.transform.rotation = Quaternion.Euler(48f, -38f, 0f);
        RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.62f, 0.7f, 0.82f);
        RenderSettings.skybox = null; RenderSettings.fog = false;
        var ground = GameObject.CreatePrimitive(PrimitiveType.Plane); ground.transform.localScale = new Vector3(3f, 1f, 3f);
        var gm = new Material(Shader.Find("Universal Render Pipeline/Lit")); gm.SetColor("_BaseColor", new Color(0.92f, 0.95f, 1f)); gm.SetFloat("_Smoothness", 0.2f); ground.GetComponent<Renderer>().sharedMaterial = gm;
        var camGo = new GameObject("Cam"); var cam = camGo.AddComponent<Camera>(); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.62f, 0.78f, 0.94f); cam.fieldOfView = 30f; cam.nearClipPlane = 0.1f; cam.farClipPlane = 80f;
        var insts = new List<Gremlin12Look>();
        for (int i = 0; i < 6; i++)
        {
            var g = (GameObject)PrefabUtility.InstantiatePrefab(prefab); g.transform.position = V((i - 2.5f) * 0.95f, 0f, 0f); g.transform.rotation = Quaternion.Euler(0f, (i - 2.5f) * -9f, 0f);
            var lk = g.GetComponent<Gremlin12Look>(); lk.SetColorIndex(i); insts.Add(lk);
        }
        void Snap(string name, Vector3 at, Vector3 lookAt, int w = 1280, int h = 720)
        {
            camGo.transform.position = at; camGo.transform.LookAt(lookAt);
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 }; cam.targetTexture = rt; cam.Render();
            RenderTexture.active = rt; var tex = new Texture2D(w, h, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
            RenderTexture.active = null; cam.targetTexture = null;
            string dir = "../unity_team/shots/phase12x"; Directory.CreateDirectory(dir);
            File.WriteAllBytes(dir + "/" + name + ".png", tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex); rt.Release(); UnityEngine.Object.DestroyImmediate(rt);
        }
        Snap("12XG_gremlin_lineup", V(0f, 1.05f, 6.2f), V(0f, 0.38f, 0f));
        Snap("12XG_gremlin_closeup", V(-0.55f, 0.62f, 1.9f), V(-0.55f, 0.4f, 0f));
        Debug.Log("WT_GREM12_SHOTS lineup closeup");
    }
}
