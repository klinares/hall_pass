// Stage 13 GREMSET: builds the game-ready gremlin set from Gremlin13Concepts' mesh kit. Editor only. Batch methods (run with a GPU, no -nographics):
//   Gremlin13Builder.BuildAll   prefabs, meshes, materials (idempotent: same paths)
//   Gremlin13Builder.Shots      BuildAll, then the shots in unity_team/shots/phase13 (13_set_fuzz, 13_set_wire, 13_bosses_1, 13_bosses_2, 13_creep_curtain, 13_set_playcam)
// Prefabs: Assets/World/Art13/Gremlins/Resources/Grem13/grem13_fuzz_s|m|l, grem13_wire_s|m|l, grem13_boss_<venue>. Own geometry, no outside asset, no textures.
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using WorldTour.World;
using C = Gremlin13Concepts;
using Part = Gremlin13Concepts.Part;

public static class Gremlin13Builder
{
    public const string Root = "Assets/World/Art13/Gremlins", MatDir = Root + "/Materials", MeshDir = Root + "/Meshes", PrefabDir = Root + "/Resources/Grem13";
    const string PipelinePath = "Assets/World/Settings/UniversalRP_3D.asset";
    public static readonly string[] Venues = { "coffee", "records", "rec", "rooftop", "club", "theater", "arena", "festival" };
    public static readonly string[] BossNames = { "Twinkle Tangle", "Skippy Scratch", "Woofer Wobbler", "Spotlight Sneak", "Feedback Fiend", "Curtain Creep", "Jumbo Jitter", "Bunting Bungler" };
    public static readonly Dictionary<string, int> Verts = new Dictionary<string, int>();

    public static void BuildAll() { Run("BuildAll", () => { Build(); }); }
    public static void Shots() { Run("Shots", () => { Build(); Gremlin13Shots.All(); }); }

    internal static void Run(string label, Action step)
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
            step();
            AssetDatabase.SaveAssets();
            Debug.Log("GREM13 " + label + ": done");
        }
        catch (Exception e) { Debug.LogError("GREM13 " + label + " failed: " + e); code = 1; }
        finally
        {
            C.MatDir = Root + "/Concepts/Materials"; C.MeshDir = Root + "/Concepts/Meshes"; C.MatPrefix = "gc_";
            QualitySettings.renderPipeline = oldQ; QualitySettings.antiAliasing = oldAA; GraphicsSettings.defaultRenderPipeline = oldG;
            File.WriteAllBytes(quality, qb); File.WriteAllBytes(graphics, gb);
        }
        if (Application.isBatchMode) EditorApplication.Exit(code);
    }

    static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }
    static Quaternion Q(float x, float y, float z) { return Quaternion.Euler(x, y, z); }
    static Vector2 V2(float a, float b) { return new Vector2(a, b); }

    // ================================================================ the rigger: slots are separate meshes so the look can move them
    class Rigger
    {
        public GameObject root; public Transform rig; public string name; public int verts;
        public Dictionary<Transform, Vector3> piv = new Dictionary<Transform, Vector3>();
        public List<Renderer> tinted = new List<Renderer>(); public List<int> tmode = new List<int>(); public List<bool> tstat = new List<bool>();
        public List<Renderer> glow = new List<Renderer>(); public List<Color> glowC = new List<Color>();
        public List<Grem13Wob> wobs = new List<Grem13Wob>(); public List<Grem13HidePose> hides = new List<Grem13HidePose>();
        public Rigger(string n)
        {
            name = n; root = new GameObject(n); rig = new GameObject("Rig").transform; rig.SetParent(root.transform, false); piv[rig] = Vector3.zero;
        }
        public Transform Group(string n, Transform parent, Vector3 pivot)
        {
            var g = new GameObject(n).transform; g.SetParent(parent, false); g.localPosition = pivot - piv[parent]; piv[g] = pivot; return g;
        }
        public Transform Slot(string n, Transform parent, Vector3 pivot, Action<Part> f)
        {
            var p = new Part(); p.Base = Matrix4x4.Translate(-pivot); p.Root = p.Base;
            f(p);
            if (p.mbs.Count == 0) throw new Exception("empty slot " + n);
            var verts = new List<Vector3>(); var norms = new List<Vector3>(); var subs = new List<int[]>();
            for (int s = 0; s < p.mbs.Count; s++)
            {
                int off = verts.Count; var mb = p.mbs[s];
                verts.AddRange(mb.v); norms.AddRange(mb.Normals());
                var tr = new int[mb.t.Count]; for (int i = 0; i < tr.Length; i++) tr[i] = mb.t[i] + off; subs.Add(tr);
            }
            string mname = name + "_" + n;
            var mesh = new Mesh { name = mname };
            if (verts.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(verts); mesh.SetNormals(norms); mesh.subMeshCount = subs.Count;
            for (int s = 0; s < subs.Count; s++) mesh.SetTriangles(subs[s], s);
            mesh.RecalculateBounds();
            string path = MeshDir + "/" + mname + ".asset";
            var old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (old != null) { EditorUtility.CopySerialized(mesh, old); mesh = old; EditorUtility.SetDirty(old); } else AssetDatabase.CreateAsset(mesh, path);
            var go = new GameObject(n); go.transform.SetParent(parent, false); go.transform.localPosition = pivot - piv[parent]; piv[go.transform] = pivot;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterials = p.mats.ToArray(); mr.shadowCastingMode = ShadowCastingMode.On; mr.receiveShadows = true;
            this.verts += verts.Count;
            return go.transform;
        }
        public Transform Tint(Transform t, int mode, bool isStatic) { var r = t.GetComponent<Renderer>(); tinted.Add(r); tmode.Add(mode); tstat.Add(isStatic); return t; }
        public Transform Glow(Transform t, string hex) { glow.Add(t.GetComponent<Renderer>()); glowC.Add(C.Hex(hex)); return t; }
        public Grem13Wob Wob(Transform t, Vector3 euler, Vector3 pos, float scale, float freq, float phase = 0f, int mode = 0)
        {
            var w = new Grem13Wob { t = t, euler = euler, pos = pos, scale = scale, freq = freq, phase = phase, mode = mode }; wobs.Add(w); return w;
        }
        public void Hide(Transform t, Vector3 dPos, Vector3 dEuler, Vector3? scaleMul = null)
        {
            hides.Add(new Grem13HidePose { t = t, dPos = dPos, dEuler = dEuler, scaleMul = scaleMul ?? Vector3.one });
        }
    }

    static void Eyes(Rigger R, Transform parent, Vector3 c, float sep, Vector3 rad, Vector3 prad, out Transform eyes, out Transform pupils)
    {
        eyes = R.Slot("Eyes", parent, c, p =>
        {
            for (int s = -1; s <= 1; s += 2) p.B(C.mWhite).Super(c + V(s * sep, 0, 0), rad, 1f, 18, 12);
        });
        pupils = R.Slot("Pupils", eyes, c, p =>
        {
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 pc = c + V(s * sep * 0.9f, -rad.y * 0.04f, rad.z * 0.8f);
                p.B(C.mPupil).Super(pc, prad, 1f, 12, 9);
                p.B(C.mWhite).Super(pc + V(prad.x * 0.35f, prad.y * 0.4f, prad.z * 0.85f), prad * 0.28f, 1f, 8, 6);
            }
        });
    }

    static GameObject Finish(Rigger R, Grem13Kind kind, Grem13Size size, string boss, Transform eyes, Transform pupils, Transform tongue, Transform armL, Transform armR, Transform cables,
        GameObject[] props = null, GameObject faceIdle = null, GameObject faceStatic = null, GameObject faceSad = null, GameObject screenStatic = null, GameObject screenClear = null,
        float hideSink = 0.15f, float hideSquash = 0.45f, float stepScale = 1f, float shrinkFloor = 0.3f, float hopHeight = 0.26f, float pupilRange = 0.02f, float turnLimit = 35f)
    {
        var look = R.root.AddComponent<Gremlin13Look>();
        look.kind = kind; look.size = size; look.bossId = boss ?? "";
        look.rig = R.rig; look.eyes = eyes; look.pupils = pupils; look.tongue = tongue; look.armL = armL; look.armR = armR; look.cables = cables;
        look.props = props ?? new GameObject[0];
        look.faceIdle = faceIdle; look.faceStatic = faceStatic; look.faceSad = faceSad; look.screenStatic = screenStatic; look.screenClear = screenClear;
        look.tinted = R.tinted.ToArray(); look.tintMode = R.tmode.ToArray(); look.tintStatic = R.tstat.ToArray();
        look.glow = R.glow.ToArray(); look.glowColor = R.glowC.ToArray();
        look.wobs = R.wobs.ToArray(); look.hidePoses = R.hides.ToArray();
        look.hideSink = hideSink; look.hideSquash = hideSquash; look.stepScale = stepScale; look.shrinkFloor = shrinkFloor; look.hopHeight = hopHeight; look.pupilRange = pupilRange; look.turnLimit = turnLimit;
        Particles(R, look);
        string path = PrefabDir + "/" + R.name + ".prefab";
        var prefab = PrefabUtility.SaveAsPrefabAsset(R.root, path);
        UnityEngine.Object.DestroyImmediate(R.root);
        Verts[R.name] = R.verts;
        Debug.Log("WT_GREM13_SET " + R.name + " verts=" + R.verts);
        return prefab;
    }

    static Mesh s_Note;
    static Mesh NoteMesh()
    {
        if (s_Note != null) return s_Note;
        string path = MeshDir + "/grem13_note.asset";
        var b = new C.MB();
        b.Super(V(0, 0, 0), V(0.5f, 0.36f, 0.3f), 1f, 12, 8);
        b.Tube(new[] { V(0.42f, 0.1f, 0), V(0.42f, 1.5f, 0) }, 0.07f, 0.07f, 6);
        b.Tube(new[] { V(0.42f, 1.5f, 0), V(0.9f, 1.15f, 0), V(0.95f, 0.8f, 0) }, 0.07f, 0.06f, 6, 6);
        var mesh = new Mesh { name = "grem13_note" }; mesh.SetVertices(b.v); mesh.SetNormals(b.Normals()); mesh.SetTriangles(b.t, 0); mesh.RecalculateBounds();
        var old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (old != null) { EditorUtility.CopySerialized(mesh, old); mesh = old; } else AssetDatabase.CreateAsset(mesh, path);
        return s_Note = mesh;
    }

    static void Particles(Rigger R, Gremlin13Look look)
    {
        var mat = C.NewMat("particle", "Universal Render Pipeline/Particles/Unlit"); mat.SetColor("_BaseColor", Color.white); EditorUtility.SetDirty(mat);
        var cols = new Gradient();
        cols.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.35f, 0.55f), 0f), new GradientColorKey(new Color(1f, 0.85f, 0.2f), 0.33f), new GradientColorKey(new Color(0.3f, 0.85f, 1f), 0.66f), new GradientColorKey(new Color(0.6f, 0.95f, 0.35f), 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
        ParticleSystem Make(string n, float life, float speed, float size, float grav, Gradient g, Color single, bool mesh)
        {
            var go = new GameObject(n); go.transform.SetParent(R.root.transform, false); go.transform.localPosition = V(0, 0.45f, 0);
            var ps = go.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main; main.duration = 1f; main.loop = false; main.playOnAwake = false; main.startLifetime = life; main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.5f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size); main.gravityModifier = grav; main.simulationSpace = ParticleSystemSimulationSpace.World; main.maxParticles = 120;
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
            main.startColor = g != null ? new ParticleSystem.MinMaxGradient(g) { mode = ParticleSystemGradientMode.RandomColor } : new ParticleSystem.MinMaxGradient(single);
            var em = ps.emission; em.enabled = true; em.rateOverTime = 0f;
            var sh = ps.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.12f;
            var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.7f, 0.9f), new Keyframe(1f, 0f)));
            var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
            if (mesh) { r.renderMode = ParticleSystemRenderMode.Mesh; r.mesh = NoteMesh(); }
            return ps;
        }
        look.confetti = Make("Confetti", 1.4f, 3.2f, 0.09f, 0.6f, cols, Color.white, false);
        look.notes = Make("Notes", 1.7f, 1.8f, 0.14f, -0.05f, cols, Color.white, true);
        look.sparks = Make("Sparks", 0.5f, 2.6f, 0.07f, 0f, null, new Color(1f, 0.95f, 0.5f), false);
    }

    // ================================================================ build everything
    internal static void Build()
    {
        Verts.Clear();
        C.Folder(MatDir); C.Folder(MeshDir); C.Folder(PrefabDir);
        C.MatDir = MatDir; C.MeshDir = MeshDir; C.MatPrefix = "g13_";
        C.SharedMats();
        for (int i = 0; i < 3; i++) Fuzz((Grem13Size)i);
        for (int i = 0; i < 3; i++) Wire((Grem13Size)i);
        Fiend(); Creep(); Coffee(); Records(); Rec(); Rooftop(); Festival(); Arena();
        AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
        var sb = new System.Text.StringBuilder("WT_GREM13_SET_ALL");
        foreach (var kv in Verts) sb.Append(' ').Append(kv.Key).Append('=').Append(kv.Value);
        Debug.Log(sb.ToString());
    }

    // ================================================================ Fuzzballs
    static readonly string[] SzC = { "s", "m", "l" };
    static readonly float[] SzScale = { 0.7f, 1f, 1.4f };
    static readonly string[][] FuzzProps = { new[] { "pick", "stick" }, new[] { "plug", "mic" }, new[] { "sign", "cymbal" } };
    static readonly string[][] WireProps = { new[] { "plug", "pick" }, new[] { "sign", "stick" }, new[] { "cymbal", "mic" } };

    static void Fuzz(Grem13Size sz)
    {
        int si = (int)sz; float scale = SzScale[si]; int strands = new[] { 3, 5, 7 }[si]; int variant = si; float seed = si * 1.7f + 0.5f;
        var R = new Rigger("grem13_fuzz_" + SzC[si]);
        R.rig.localScale = Vector3.one * scale;
        var stat = C.Static("fuzz_static_" + SzC[si], Gremlin13Look.FuzzPalette[0], seed, 44f / scale);
        var body = R.Slot("Body", R.rig, V(0, 0, 0), p => p.B(stat).Super(C.BodyC, C.BodyR, 1f, 34, 24, d =>
        {
            float f = 1f + 0.035f * (Mathf.PerlinNoise(d.x * 4f + 9f + seed, d.y * 4f + d.z * 3f) - 0.5f) * 2f;
            for (int i = 0; i < C.Tufts.Length; i++) { float c = Mathf.Max(0f, Vector3.Dot(d, C.Tufts[i])); f += 0.13f * Mathf.Pow(c, 36f); }
            return f;
        }));
        R.Tint(body, 0, true);
        Transform eyes, pupils;
        Eyes(R, R.rig, V(0f, 0.455f, 0.205f), 0.098f, V(0.085f, 0.09f, 0.08f), V(0.04f, 0.047f, 0.034f), out eyes, out pupils);
        R.Slot("Face", R.rig, V(0, 0, 0), p =>
        {
            for (int s = -1; s <= 1; s += 2)
            {
                p.B(C.mDark).Tube(new[] { V(s * 0.165f, 0.585f - (variant == 2 ? 0.02f : 0f), 0.235f), V(s * 0.05f, 0.545f, 0.262f) }, 0.014f, 0.014f, 6, 2);
                p.B(C.mCheek).Super(V(s * 0.185f, 0.365f, 0.205f), V(0.042f, 0.028f, 0.02f), 1f, 12, 8);
                p.B(C.mFeet).Super(V(s * 0.13f, 0.034f, 0.07f), V(0.078f, 0.04f, 0.1f), 1f, 14, 9);
                for (int k = -1; k <= 1; k++) p.B(C.mFeet).Super(V(s * 0.13f + k * 0.04f, 0.026f, 0.165f), V(0.024f, 0.022f, 0.03f), 1f, 8, 6);
            }
            if (variant == 0)
            {
                var pts = new Vector3[7]; for (int i = 0; i < 7; i++) { float x = Mathf.Lerp(-0.095f, 0.095f, i / 6f), y = 0.325f + 0.04f * (x / 0.095f) * (x / 0.095f); pts[i] = V(x, y, C.SurfZ(x, y) + 0.012f); }
                p.B(C.mDark).Tube(pts, 0.013f, 0.013f, 6, 14);
            }
            else if (variant == 1)
            {
                var pts = new Vector3[6]; for (int i = 0; i < 6; i++) { float x = Mathf.Lerp(-0.09f, 0.1f, i / 5f), y = 0.33f + 0.055f * Mathf.Pow(Mathf.Max(0f, (x + 0.02f) / 0.12f), 2f) - 0.01f * (1f - Mathf.Abs(x) / 0.09f); pts[i] = V(x, y, C.SurfZ(x, y) + 0.012f); }
                p.B(C.mDark).Tube(pts, 0.013f, 0.013f, 6, 14);
                p.B(C.mWhite).Super(V(-0.045f, 0.318f, C.SurfZ(-0.045f, 0.318f) + 0.01f), V(0.016f, 0.02f, 0.008f), 0.5f, 8, 6);
            }
            else
            {
                p.B(C.mDark).Super(V(0f, 0.315f, C.SurfZ(0f, 0.315f) - 0.01f), V(0.085f, 0.048f, 0.034f), 1f, 18, 10);
                p.B(C.mTongue).Super(V(0.01f, 0.292f, C.SurfZ(0f, 0.3f) + 0.012f), V(0.045f, 0.022f, 0.016f), 1f, 12, 8);
                p.B(C.mWhite).Super(V(-0.04f, 0.352f, C.SurfZ(0f, 0.34f) + 0.016f), V(0.014f, 0.017f, 0.01f), 0.5f, 8, 6);
            }
        });
        Vector3 tp = V(0f, 0.285f, C.SurfZ(0f, 0.285f) + 0.01f);
        var tongue = R.Slot("Tongue", R.rig, tp, p => p.B(C.mTongue).Super(tp + V(0.0f, -0.012f, 0.004f), V(0.04f, 0.05f, 0.018f), 1f, 12, 8));
        Vector3 sL = V(-0.26f, 0.33f, 0.04f), sR = V(0.26f, 0.35f, 0.04f), hL = V(-0.385f, 0.215f, 0.12f), hR = V(0.405f, 0.46f, 0.17f);
        var armL = R.Slot("ArmL", R.rig, sL, p =>
        {
            p.B(stat).Tube(new[] { sL, V(-0.33f, 0.27f, 0.08f), hL }, 0.052f, 0.048f, 10, 6);
            p.B(stat).Super(hL, V(0.062f, 0.062f, 0.062f), 1f, 12, 9);
        });
        R.Tint(armL, 0, true);
        var armR = R.Slot("ArmR", R.rig, sR, p =>
        {
            p.B(stat).Tube(new[] { sR, V(0.34f, 0.42f, 0.1f), hR }, 0.052f, 0.048f, 10, 6);
            p.B(stat).Super(hR, V(0.064f, 0.064f, 0.064f), 1f, 12, 9);
        });
        R.Tint(armR, 0, true);
        var pa = R.Slot("Prop_a", armR, sR, p => C.Prop(p, FuzzProps[si][0], hR + V(0, 0.015f, 0.01f), Q(0, 0, -8)));
        var pb = R.Slot("Prop_b", armR, sR, p => C.Prop(p, FuzzProps[si][1], hR + V(0, 0.015f, 0.01f), Q(0, 0, -8)));
        pb.gameObject.SetActive(false);
        Vector3 cp = C.BodyC + V(0, 0.24f, 0);
        var cables = R.Slot("Cables", R.rig, cp, p =>
        {
            for (int i = 0; i < strands; i++)
            {
                float a = (i + 0.3f * C.H01(i, 3)) / strands * Mathf.PI * 2f + seed;
                Vector3 outH = V(Mathf.Cos(a), 0, Mathf.Sin(a)), start = C.BodyC + V(outH.x * 0.14f, 0.24f, outH.z * 0.12f), perp = V(-outH.z, 0, outH.x);
                float len = 0.8f + 0.5f * C.H01(i, 7);
                var pts = new Vector3[16];
                for (int k = 0; k < 16; k++) { float t = k / 15f; pts[k] = start + outH * (0.24f * t * len) + V(0, 0.34f * t - 0.30f * t * t, 0) * len + perp * (0.045f * Mathf.Sin(6f * t + i)); }
                p.B(C.CableMat(i)).Tube(pts, 0.013f, 0.011f, 6);
                Vector3 tg = (pts[15] - pts[14]).normalized;
                p.SetRoot(pts[15] + tg * 0.012f, Quaternion.LookRotation(tg, Vector3.up));
                p.B(C.mGold).Super(Vector3.zero, V(0.016f, 0.016f, 0.026f), 0.45f, 8, 6);
                p.ClearRoot();
            }
        });
        Finish(R, Grem13Kind.Fuzz, sz, null, eyes, pupils, tongue, armL, armR, cables, new[] { pa.gameObject, pb.gameObject });
    }

    // ================================================================ Wireheads (thicker limbs than the concept, faces for the three states)
    static void Wire(Grem13Size sz)
    {
        int si = (int)sz; float scale = SzScale[si]; float seed = si * 2.3f + 0.7f;
        var R = new Rigger("grem13_wire_" + SzC[si]);
        R.rig.localScale = Vector3.one * scale;
        Color tint = Gremlin13Look.WirePalette[0];
        var wire = C.LitC("wire_" + SzC[si], tint, 0.5f); var wireL = C.LitC("wire_light_" + SzC[si], Color.Lerp(tint, Color.white, 0.55f), 0.5f);
        var core = C.LitC("wire_core", tint * 0.45f, 0.3f); var bezel = C.LitC("wire_bezel", Color.Lerp(tint, C.Hex("#262630"), 0.35f), 0.45f);
        var clear = C.LitC("wire_screen_" + SzC[si], Color.Lerp(tint, Color.white, 0.55f), 0.3f);
        var stat = C.Static("wire_static_" + SzC[si], tint, seed, 52f / scale, 0.45f);
        var red = C.Lit("no_music_red", "#e0352b", 0.4f); var blue = C.Lit("tear", "#5ac8fa", 0.6f);
        Vector3 tc = V(0f, 0.47f, 0f), tr = V(0.12f, 0.19f, 0.105f), hc = V(0f, 0.9f, 0f);
        R.Tint(R.Slot("Core", R.rig, V(0, 0, 0), p => p.B(core).Super(tc, tr * 0.86f, 1f, 14, 10)), 2, false);
        var loops = new List<Vector3[]>(); var loops2 = new List<Vector3[]>();
        for (int i = 0; i < 7; i++)
        {
            var rot = Q(30f + 110f * C.H01(i, 1), 360f * C.H01(i, 2), -50f + 100f * C.H01(i, 3)); float sc = 0.97f + 0.08f * C.H01(i, 4);
            var pts = new Vector3[22];
            for (int k = 0; k < 22; k++)
            {
                float a = k / 21f * Mathf.PI * 2f * 1.04f, rr = 1f + 0.05f * Mathf.Sin(a * 3f + i);
                Vector3 q = rot * V(Mathf.Cos(a) * rr, 0.06f * Mathf.Sin(a * 2f + i), Mathf.Sin(a) * rr);
                pts[k] = tc + Vector3.Scale(q, tr) * sc;
            }
            (i % 3 == 2 ? loops2 : loops).Add(pts);
        }
        R.Tint(R.Slot("Loops", R.rig, tc, p => { foreach (var l in loops) p.B(wire).Tube(l, 0.019f, 0.019f, 5); }), 0, false);
        R.Tint(R.Slot("LoopsLight", R.rig, tc, p => { foreach (var l in loops2) p.B(wireL).Tube(l, 0.019f, 0.019f, 5); }), 1, false);
        // neck spring and the head, which bobs
        R.Slot("Neck", R.rig, V(0, 0.7f, 0), p =>
        {
            var sp = new Vector3[30]; for (int k = 0; k < 30; k++) { float t = k / 29f, a = t * Mathf.PI * 2f * 3.5f; sp[k] = V(Mathf.Cos(a) * 0.04f, 0.63f + 0.13f * t, Mathf.Sin(a) * 0.04f); }
            p.B(C.mCDark).Tube(sp, 0.012f, 0.012f, 5);
        });
        var head = R.Group("Head", R.rig, V(0, 0.76f, 0));
        R.Wob(head, V(0, 0, 3.5f), V(0, 0.006f, 0), 0f, 2.3f, seed, 1);
        R.Tint(R.Slot("Bezel", head, V(0, 0.76f, 0), p => p.B(bezel).Super(hc, V(0.2f, 0.158f, 0.115f), 0.34f, 18, 12)), 3, false);
        var screenClear = R.Tint(R.Slot("ScreenClear", head, V(0, 0.76f, 0), p => p.B(clear).Super(hc + V(0, 0, 0.066f), V(0.165f, 0.125f, 0.066f), 0.3f, 18, 12)), 1, false);
        var screenStat = R.Tint(R.Slot("ScreenStatic", head, V(0, 0.76f, 0), p => p.B(stat).Super(hc + V(0, 0, 0.07f), V(0.167f, 0.127f, 0.066f), 0.3f, 18, 12)), 0, true);
        // idle: eyes and a big, simple "no music" sign (round 2: a red ring and bar on a white disc, a bold black note) where the mouth is
        var faceIdle = R.Slot("FaceIdle", head, V(0, 0.76f, 0), p =>
        {
            for (int s = -1; s <= 1; s += 2)
            {
                p.B(C.mWhite).Super(hc + V(s * 0.064f, 0.062f, 0.123f), V(0.043f, 0.043f, 0.022f), 1f, 12, 8);
                p.B(C.mPupil).Super(hc + V(s * 0.058f, 0.056f, 0.14f), V(0.02f, 0.026f, 0.012f), 1f, 8, 6);
            }
            Vector3 sc = hc + V(0, -0.05f, 0.134f);
            p.B(C.mWhite).Super(sc, V(0.064f, 0.064f, 0.01f), 1f, 18, 6);
            var ring = new Vector3[25]; for (int i = 0; i < 25; i++) { float a = i / 24f * Mathf.PI * 2f; ring[i] = sc + V(Mathf.Cos(a) * 0.056f, Mathf.Sin(a) * 0.056f, 0.008f); }
            p.B(red).Tube(ring, 0.0085f, 0.0085f, 5);
            p.B(C.mBlack).Super(sc + V(-0.014f, -0.02f, 0.01f), V(0.016f, 0.012f, 0.006f), 1f, 8, 6);
            p.B(C.mBlack).Tube(new[] { sc + V(-0.0f, -0.018f, 0.01f), sc + V(0.0f, 0.03f, 0.01f) }, 0.005f, 0.005f, 5, 2);
            p.B(C.mBlack).Tube(new[] { sc + V(0.0f, 0.03f, 0.01f), sc + V(0.022f, 0.016f, 0.01f) }, 0.005f, 0.005f, 5, 2);
            p.B(red).Tube(new[] { sc + V(-0.04f, 0.04f, 0.014f), sc + V(0.04f, -0.04f, 0.014f) }, 0.0085f, 0.0085f, 5, 2);
        });
        // stunned: spiral eyes and a wobbly mouth over the static
        var faceStat = R.Slot("FaceStatic", head, V(0, 0.76f, 0), p =>
        {
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 ec = hc + V(s * 0.064f, 0.025f, 0.141f);
                p.B(C.mWhite).Super(ec, V(0.05f, 0.058f, 0.012f), 1f, 12, 8);
                var sp = new Vector3[22]; for (int i = 0; i < 22; i++) { float t = i / 21f, a = t * Mathf.PI * 2f * 2f; sp[i] = ec + V(Mathf.Cos(a) * 0.04f * t, Mathf.Sin(a) * 0.046f * t, 0.012f); }
                p.B(C.mBlack).Tube(sp, 0.0045f, 0.0045f, 4);
            }
            var mp = new Vector3[8]; for (int i = 0; i < 8; i++) { float x = Mathf.Lerp(-0.07f, 0.07f, i / 7f); mp[i] = hc + V(x, -0.05f + 0.016f * Mathf.Sin(i / 7f * Mathf.PI * 3f), 0.141f); }
            p.B(C.mBlack).Tube(mp, 0.0095f, 0.0095f, 5, 16);
        });
        // lost: sad eyes, brows, a frown and a tear
        var faceSad = R.Slot("FaceSad", head, V(0, 0.76f, 0), p =>
        {
            for (int s = -1; s <= 1; s += 2)
            {
                p.B(C.mWhite).Super(hc + V(s * 0.064f, 0.02f, 0.123f), V(0.047f, 0.056f, 0.022f), 1f, 12, 8);
                p.B(C.mPupil).Super(hc + V(s * 0.06f, 0.0f, 0.14f), V(0.022f, 0.03f, 0.012f), 1f, 8, 6);
                p.B(C.mBlack).Tube(new[] { hc + V(s * 0.1f, 0.085f, 0.115f), hc + V(s * 0.03f, 0.108f, 0.122f) }, 0.009f, 0.009f, 5, 2);
            }
            var mp = new Vector3[8]; for (int i = 0; i < 8; i++) { float x = Mathf.Lerp(-0.06f, 0.06f, i / 7f); mp[i] = hc + V(x, -0.075f + 0.022f * (1f - (x / 0.06f) * (x / 0.06f)), 0.134f); }
            p.B(C.mBlack).Tube(mp, 0.0095f, 0.0095f, 5, 14);
            p.B(blue).Super(hc + V(0.09f, -0.02f, 0.126f), V(0.011f, 0.018f, 0.008f), 1f, 8, 6);
        });
        var ant = R.Group("Antennas", head, V(0, 1.02f, 0));
        R.Slot("AntennaMesh", ant, V(0, 1.02f, 0), p =>
        {
            for (int s = -1; s <= 1; s += 2)
            {
                p.B(C.mCDark).Tube(new[] { V(s * 0.05f, 1.04f, 0), V(s * 0.08f, 1.14f, 0), V(s * 0.17f, 1.22f, 0.02f), V(s * 0.25f, 1.2f, 0.03f) }, 0.011f, 0.011f, 6, 14);
                p.B(wireL).Super(V(s * 0.262f, 1.195f, 0.03f), V(0.03f, 0.03f, 0.03f), 1f, 10, 8);
            }
        });
        R.Tint(ant.Find("AntennaMesh"), 1, false);   // the tips only would be nicer; the whole mesh takes the light tint
        R.Wob(ant, V(0, 0, 7), Vector3.zero, 0f, 3.4f, seed);
        // legs and shoes
        R.Tint(R.Slot("Legs", R.rig, V(0, 0.2f, 0), p =>
        {
            for (int s = -1; s <= 1; s += 2) p.B(wire).Tube(new[] { V(s * 0.07f, 0.32f, 0), V(s * 0.12f, 0.2f, 0.04f), V(s * 0.1f, 0.075f, 0.03f) }, 0.026f, 0.026f, 7, 10);
        }), 0, false);
        R.Slot("Shoes", R.rig, V(0, 0, 0), p =>
        {
            for (int s = -1; s <= 1; s += 2) p.B(C.mFeet).Super(V(s * 0.1f, 0.04f, 0.055f), V(0.07f, 0.045f, 0.11f), 0.8f, 14, 10);
        });
        // arms: wire (tinted) and plug hands
        Vector3 hL = V(-0.235f, 0.3f, 0.06f), hR = V(0.34f, 0.68f, 0.15f), shL = V(-0.11f, 0.58f, 0), shR = V(0.11f, 0.58f, 0);
        var armL = R.Group("ArmL", R.rig, shL);
        R.Tint(R.Slot("Wire", armL, shL, p => p.B(wire).Tube(new[] { shL, V(-0.19f, 0.46f, 0.02f), hL + V(0, 0.03f, 0) }, 0.022f, 0.02f, 7, 12)), 0, false);
        R.Slot("Plug", armL, shL, p => PlugHand(p, hL));
        var armR = R.Group("ArmR", R.rig, shR);
        R.Tint(R.Slot("Wire", armR, shR, p => p.B(wire).Tube(new[] { shR, V(0.22f, 0.54f, 0.06f), V(0.3f, 0.6f, 0.12f), hR - V(0, 0.03f, 0) }, 0.022f, 0.02f, 7, 12)), 0, false);
        R.Slot("Plug", armR, shR, p => PlugHand(p, hR));
        var pa = R.Slot("Prop_a", armR, shR, p => C.Prop(p, WireProps[si][0], hR + V(0, 0.035f, 0.01f), Q(0, 0, -8)));
        var pb = R.Slot("Prop_b", armR, shR, p => C.Prop(p, WireProps[si][1], hR + V(0, 0.035f, 0.01f), Q(0, 0, -8)));
        pb.gameObject.SetActive(false);
        Finish(R, Grem13Kind.Wire, sz, null, null, null, null, armL, armR, null, new[] { pa.gameObject, pb.gameObject }, faceIdle.gameObject, faceStat.gameObject, faceSad.gameObject, screenStat.gameObject, screenClear.gameObject,
            hideSink: 0.2f, hideSquash: 0.4f, stepScale: 0.85f, hopHeight: 0.3f);
    }
    static void PlugHand(Part p, Vector3 h)
    {
        p.B(C.mBlack).Super(h, V(0.04f, 0.044f, 0.032f), 0.5f, 10, 8);
        p.B(C.mGold).Tube(new[] { h + V(-0.014f, -0.035f, 0), h + V(-0.014f, -0.085f, 0) }, 0.008f, 0.008f, 5, 2);
        p.B(C.mGold).Tube(new[] { h + V(0.014f, -0.035f, 0), h + V(0.014f, -0.085f, 0) }, 0.008f, 0.008f, 5, 2);
    }

    // ================================================================ bosses
    static void BossArms(Rigger R, Transform parent, Vector3 shL, Vector3 shR, Vector3[] cL, Vector3[] cR, Material limb, Material hand, float handR, out Transform aL, out Transform aR)
    {
        aL = R.Slot("ArmL", parent, shL, p => { p.B(limb).Tube(cL, 0.07f, 0.065f, 9, 10); p.B(hand).Super(cL[cL.Length - 1] + V(0, 0.04f, 0), V(handR, handR, handR), 1f, 14, 10); });
        aR = R.Slot("ArmR", parent, shR, p => { p.B(limb).Tube(cR, 0.07f, 0.065f, 9, 10); p.B(hand).Super(cR[cR.Length - 1] + V(0, 0.02f, 0), V(handR, handR, handR), 1f, 14, 10); });
    }

    static void Fiend()
    {
        var R = new Rigger("grem13_boss_club");
        var tolex = C.Lit("F_tolex", "#2a2a35", 0.3f); var cloth = C.Static("F_cloth", C.Hex("#d9a441"), 3f, 22f, 0.3f); var rib = C.Lit("F_rib", "#6b4a1c", 0.3f);
        var cone = C.Lit("F_cone", "#f4ecd8", 0.35f); var foam = C.Lit("F_foam", "#c98a3a", 0.3f); var cap = C.Lit("F_cap", "#ff8fb0", 0.4f);
        var hot = C.Lit("F_sq_pink", "#ff4fa8", 0.2f, 0, "#ff2f95"); var cyan = C.Lit("F_sq_cyan", "#4be3ff", 0.2f, 0, "#20c8ee"); var yel = C.Lit("F_sq_yel", "#ffe34d", 0.2f, 0, "#f5c800");
        var glove = C.Lit("F_glove", "#f7f1e2", 0.3f); var leg = C.Lit("F_leg", "#4a4a58", 0.35f);
        R.Slot("Body", R.rig, V(0, 0, 0), p =>
        {
            p.B(tolex).Super(V(0, 1.3f, 0), V(0.7f, 0.9f, 0.5f), 0.28f, 28, 20);
            p.B(cloth).Super(V(0, 1.2f, 0.4f), V(0.58f, 0.72f, 0.14f), 0.3f, 26, 18);
            for (int i = 0; i < 12; i++) p.B(rib).Super(V(0, 0.58f + i * 0.115f, 0.535f), V(0.55f, 0.012f, 0.014f), 0.5f, 10, 6);
            p.B(C.mBlack).Super(V(0, 2.12f, 0.36f), V(0.62f, 0.08f, 0.14f), 0.3f, 22, 10);
            for (int i = 0; i < 5; i++)
            {
                p.B(C.mGold).Super(V(-0.4f + i * 0.2f, 2.2f, 0.4f), V(0.055f, 0.04f, 0.055f), 0.35f, 12, 6);
                p.B(C.mWhite).Super(V(-0.4f + i * 0.2f + 0.01f * (i - 2), 2.245f, 0.43f), V(0.008f, 0.012f, 0.02f), 0.6f, 6, 5);
            }
            p.B(C.mBlack).Tube(new[] { V(-0.26f, 2.18f, 0.02f), V(-0.26f, 2.4f, 0.02f), V(0.26f, 2.4f, 0.02f), V(0.26f, 2.18f, 0.02f) }, 0.04f, 0.04f, 8, 30);
            for (int s = -1; s <= 1; s += 2)
            {
                p.B(C.mBlack).Tube(new[] { V(s * 0.46f, 2.0f - (s < 0 ? 0f : 0.02f), 0.55f), V(s * 0.1f, 2.0f + (s < 0 ? 0.06f : 0.02f), 0.55f) }, 0.03f, 0.03f, 7, 2);
                Vector3 cc = V(s * 0.47f, 0.82f, 0.56f);
                p.SetRoot(cc, Q(90f, 0f, 0f));
                p.B(cone).At(Vector3.zero, Quaternion.identity).Lathe(new[] { V2(0.02f, -0.07f), V2(0.07f, -0.06f), V2(0.11f, -0.05f), V2(0.12f, -0.035f), V2(0.15f, -0.035f), V2(0.18f, -0.022f), V2(0.19f, -0.008f), V2(0.22f, -0.005f), V2(0.24f, 0.01f) }, 28);
                p.B(foam).At(Vector3.zero, Quaternion.identity).Tube(C.Circle(0.25f, 28, 0.012f), 0.028f, 0.028f, 8);
                p.B(cap).At(V(0, -0.05f, 0)).Super(Vector3.zero, V(0.1f, 0.06f, 0.1f), 1f, 14, 8);
                p.ClearRoot();
                p.B(leg).Tube(new[] { V(s * 0.32f, 0.5f, 0.0f), V(s * 0.32f, 0.2f, 0.02f) }, 0.1f, 0.095f, 10, 2);
                p.B(C.mBlack).Super(V(s * 0.32f, 0.07f, 0.1f), V(0.17f, 0.09f, 0.26f), 0.8f, 16, 10);
            }
            p.B(C.mCDark).Tube(new[] { V(0, 0.8f, -0.48f), V(0.1f, 0.5f, -0.75f), V(0.7f, 0.1f, -0.6f), V(1.15f, 0.06f, 0.1f), V(1.3f, 0.06f, 0.7f) }, 0.05f, 0.05f, 9, 36);
            p.SetRoot(V(1.3f, 0.07f, 0.88f), Q(90f, 0, 0));
            p.B(C.mBlack).Super(V(0, 0, 0), V(0.1f, 0.11f, 0.08f), 0.45f, 12, 8);
            p.B(C.mGold).Tube(new[] { V(-0.035f, 0.1f, 0), V(-0.035f, 0.26f, 0) }, 0.02f, 0.02f, 6, 2);
            p.B(C.mGold).Tube(new[] { V(0.035f, 0.1f, 0), V(0.035f, 0.26f, 0) }, 0.02f, 0.02f, 6, 2);
            p.ClearRoot();
        });
        Transform eyes, pupils;
        Eyes(R, R.rig, V(0, 1.78f, 0.56f), 0.26f, V(0.17f, 0.19f, 0.1f), V(0.075f, 0.09f, 0.04f), out eyes, out pupils);
        R.Slot("Face", R.rig, V(0, 0, 0), p =>
        {
            var sm = new Vector3[10]; for (int i = 0; i < 10; i++) { float x = Mathf.Lerp(-0.25f, 0.25f, i / 9f); sm[i] = V(x, 0.8f - 0.17f * (1f - (x / 0.25f) * (x / 0.25f)), 0.57f); }
            p.B(C.mBlack).Tube(sm, 0.04f, 0.04f, 8, 24);
            for (int i = 0; i < 4; i++) { float x = -0.12f + i * 0.08f; p.B(C.mWhite).Super(V(x, 0.76f - 0.15f * (1f - (x / 0.25f) * (x / 0.25f)) + 0.04f, 0.585f), V(0.032f, 0.04f, 0.015f), 0.5f, 8, 6); }
        });
        Vector3 tp = V(0.08f, 0.66f, 0.575f);
        var tongue = R.Slot("Tongue", R.rig, tp, p => p.B(C.mTongue).Super(tp, V(0.07f, 0.06f, 0.02f), 1f, 12, 8));
        Transform aL, aR;
        Vector3 shL = V(-0.68f, 1.5f, 0.05f), shR = V(0.68f, 1.4f, 0.05f);
        BossArms(R, R.rig, shL, shR, new[] { shL, V(-0.95f, 1.6f, 0.12f), V(-1.12f, 1.95f, 0.2f) }, new[] { shR, V(0.98f, 1.25f, 0.1f), V(0.9f, 0.95f, 0.22f) }, leg, glove, 0.15f, out aL, out aR);
        var sq = new[] { hot, cyan, yel }; var sqHex = new[] { "#ff2f95", "#20c8ee", "#f5c800" };
        var sqSpec = new[] { new object[] { V(-0.8f, 2.35f, 0.3f), -1, 0.1f, 1.6f, 0.0f, 2 }, new object[] { V(-0.85f, 2.0f, 0.35f), -1, 0.14f, 1.4f, 1.0f, 1 }, new object[] { V(0.8f, 2.35f, 0.3f), 1, 0.11f, 1.5f, 0.5f, 2 },
            new object[] { V(0.85f, 1.98f, 0.35f), 1, 0.14f, 1.3f, 2.0f, 0 }, new object[] { V(0.8f, 1.68f, 0.4f), 1, 0.09f, 1.1f, 1.5f, 1 } };
        int n = 0;
        foreach (var sp in sqSpec)
        {
            var spec = sp; int idx = (int)spec[5]; Vector3 st = (Vector3)spec[0]; int dir = (int)spec[1];
            var t = R.Slot("Squiggle" + n, R.rig, st, p => C.Squiggle(p, sq[idx], st, dir, (float)spec[2], (float)spec[3], (float)spec[4]));
            R.Glow(t, sqHex[idx]); R.Wob(t, V(0, 0, 4), V(dir * 0.06f, 0.03f, 0), 0.06f, 4.5f + n * 0.7f, n, 1); n++;
        }
        R.Wob(aL, V(0, 0, 14), Vector3.zero, 0f, 3.2f, 0f, 1);
        R.Hide(aL, V(0, 0, 0), V(0, 0, 55)); R.Hide(aR, V(0, 0, 0), V(0, 0, -40));
        Finish(R, Grem13Kind.Boss, Grem13Size.L, "club", eyes, pupils, tongue, null, null, null, hideSink: 0.55f, hideSquash: 0.3f, stepScale: 0.12f, shrinkFloor: 0.78f, hopHeight: 0.12f, pupilRange: 0.04f, turnLimit: 25f);
    }

    static void Creep()
    {
        var R = new Rigger("grem13_boss_theater");
        var vel = C.Lit("C_velvet", "#a8192e", 0.08f); var vel2 = C.Lit("C_velvet_dark", "#7c1223", 0.08f);
        var hole = C.Lit("C_hole", "#240912", 0.2f); var shoe = C.Lit("C_shoe", "#5a3a22", 0.35f);
        var prof = C.Catmull(new[] { V(0.02f, 2.3f, 0), V(0.2f, 2.26f, 0), V(0.3f, 2.1f, 0), V(0.4f, 1.8f, 0), V(0.5f, 1.35f, 0), V(0.62f, 0.85f, 0), V(0.76f, 0.4f, 0), V(0.86f, 0.1f, 0), V(0.88f, 0.0f, 0) }, 36);
        var pf = new Vector2[prof.Length]; for (int i = 0; i < prof.Length; i++) pf[i] = new Vector2(prof[i].x, prof[i].y);
        var cloak = R.Slot("Cloak", R.rig, V(0, 0, 0), p =>
        {
            p.B(vel).Lathe(pf, 56, (ph, y) => 1f + (0.045f + 0.045f * Mathf.Clamp01(1f - y / 2f)) * Mathf.Sin(10f * ph + y * 1.3f) + 0.02f * Mathf.Sin(23f * ph));
            p.B(hole).Super(V(0.0f, 1.58f, 0.34f), V(0.3f, 0.4f, 0.16f), 1f, 24, 18);
            for (int s = -1; s <= 1; s += 2) p.B(shoe).Super(V(s * 0.22f, 0.07f, 0.8f), V(0.14f, 0.075f, 0.2f), 0.8f, 14, 10);
        });
        R.Wob(cloak, V(0, 9, 0), Vector3.zero, 0.0f, 0.9f, 0f, 1);   // the peek: the whole cloak turns a little to look about
        Transform eyes, pupils;
        Eyes(R, R.rig, V(0, 1.68f, 0.46f), 0.12f, V(0.115f, 0.15f, 0.07f), V(0.055f, 0.075f, 0.03f), out eyes, out pupils);
        R.Slot("Face", R.rig, V(0, 0, 0), p =>
        {
            p.B(C.mBlack).Tube(new[] { V(-0.26f, 1.9f, 0.42f), V(-0.12f, 1.97f, 0.46f), V(-0.04f, 1.93f, 0.47f) }, 0.018f, 0.018f, 6, 8);
            p.B(C.mBlack).Tube(new[] { V(0.04f, 1.93f, 0.47f), V(0.12f, 1.97f, 0.46f), V(0.26f, 1.9f, 0.42f) }, 0.018f, 0.018f, 6, 8);
        });
        // the veil: a flap held up by two gloves; it goes up and down (peek), up over the eyes (hide)
        Vector3 vp = V(0f, 1.42f, 0.52f);
        var veil = R.Group("Veil", R.rig, vp);
        R.Slot("Flap", veil, vp, p =>
        {
            p.B(vel2).At(V(0f, 1.33f, 0.5f), Q(-12, 0, 0)).Super(Vector3.zero, V(0.36f, 0.19f, 0.07f), 0.5f, 22, 12);
            p.B(C.mGold).At(V(0f, 1.52f, 0.52f), Q(-12, 0, 0)).Tube(new[] { V(-0.34f, 0, 0), V(0, 0.01f, 0), V(0.34f, 0, 0) }, 0.014f, 0.014f, 6, 10);
            for (int s = -1; s <= 1; s += 2)
            {
                p.B(C.mWhite).Super(V(s * 0.37f, 1.45f, 0.56f), V(0.1f, 0.095f, 0.085f), 1f, 14, 10);
                for (int k = 0; k < 3; k++) p.B(C.mWhite).Super(V(s * (0.34f - k * 0.04f), 1.53f + k * 0.012f, 0.6f), V(0.03f, 0.04f, 0.028f), 1f, 8, 6);
            }
        });
        R.Wob(veil, V(8, 0, 0), V(0, 0.28f, 0), 0f, 1.2f, 0f, 1);
        R.Hide(veil, V(0, 0.3f, 0.03f), V(-6, 0, 0), V(1.12f, 2.0f, 1f));
        // the folds at the sides flap, the rod hat tilts, one glove waves
        Vector3 tl = V(-0.42f, 2.0f, 0.2f), tr = V(0.42f, 2.0f, 0.2f);
        var fl = R.Slot("TieL", R.rig, tl, p => p.B(vel2).Tube(new[] { tl, V(-0.46f, 1.5f, 0.3f), V(-0.5f, 0.8f, 0.46f), V(-0.62f, 0.15f, 0.62f) }, 0.05f, 0.08f, 8, 24));
        var fr = R.Slot("TieR", R.rig, tr, p => p.B(vel2).Tube(new[] { tr, V(0.46f, 1.5f, 0.3f), V(0.5f, 0.8f, 0.46f), V(0.62f, 0.15f, 0.62f) }, 0.05f, 0.08f, 8, 24));
        R.Wob(fl, V(0, 0, 20), V(0, 0, 0), 0f, 3.1f, 0f, 1); R.Wob(fr, V(0, 0, -20), V(0, 0, 0), 0f, 3.1f, 1.8f, 1);
        R.Hide(fl, Vector3.zero, V(0, 0, -5)); R.Hide(fr, Vector3.zero, V(0, 0, 5));
        R.Slot("Trim", R.rig, V(0, 0, 0), p =>
        {
            p.B(C.mGold).Tube(C.Ring(0.66f, 1.0f, 40), 0.03f, 0.03f, 6);
            p.B(C.mGold).Tube(new[] { V(0.1f, 1.0f, 0.69f), V(0.18f, 0.8f, 0.72f), V(0.2f, 0.62f, 0.72f) }, 0.022f, 0.022f, 6, 8);
            p.B(C.mGold).Super(V(0.2f, 0.52f, 0.72f), V(0.05f, 0.09f, 0.05f), 1f, 10, 8);
            p.B(C.mGold).Tube(C.Ring(0.89f, 0.045f, 56), 0.03f, 0.03f, 6);
            for (int i = 0; i < 14; i++) { float a = i / 14f * Mathf.PI * 2f; p.B(C.mGold).Super(V(Mathf.Cos(a) * 0.9f, 0.0f, Mathf.Sin(a) * 0.9f), V(0.03f, 0.05f, 0.03f), 1f, 8, 6); }
        });
        var rod = R.Slot("Rod", R.rig, V(0, 2.32f, 0), p =>
        {
            p.B(C.mGold).Tube(new[] { V(-0.62f, 2.32f, 0), V(0.62f, 2.32f, 0) }, 0.035f, 0.035f, 8, 2);
            for (int s = -1; s <= 1; s += 2) p.B(C.mGold).Super(V(s * 0.66f, 2.32f, 0), V(0.075f, 0.075f, 0.075f), 1f, 12, 9);
            for (int i = 0; i < 5; i++) p.B(C.mGold).Tube(C.RingX(-0.4f + i * 0.2f, 2.32f, 0.07f, 16), 0.012f, 0.012f, 5);
        });
        R.Wob(rod, V(0, 0, 7), V(0, 0.01f, 0), 0f, 2.1f, 0.5f);
        // the glove that waves (right) and the one that fidgets (left of the flap is in the veil)
        Vector3 wp = V(0.55f, 1.2f, 0.25f);
        var aR = R.Slot("ArmR", R.rig, wp, p => { p.B(vel).Tube(new[] { wp, V(0.72f, 1.18f, 0.4f), V(0.78f, 1.38f, 0.5f) }, 0.06f, 0.05f, 8, 8); p.B(C.mWhite).Super(V(0.8f, 1.45f, 0.5f), V(0.1f, 0.1f, 0.09f), 1f, 14, 10); });
        R.Wob(aR, V(0, 0, 32), Vector3.zero, 0f, 5.2f, 0f, 1);
        R.Hide(aR, V(-0.1f, -0.1f, 0f), V(0, 0, -50));
        Finish(R, Grem13Kind.Boss, Grem13Size.L, "theater", eyes, pupils, null, null, null, null, hideSink: 0.28f, hideSquash: 0.18f, stepScale: 0.12f, shrinkFloor: 0.78f, hopHeight: 0.1f, pupilRange: 0.035f, turnLimit: 25f);
    }

    // ---- coffee: a tangle of fairy lights with coffee cups for shoes
    static void Coffee()
    {
        var R = new Rigger("grem13_boss_coffee");
        R.rig.localScale = Vector3.one * 1.2f;
        var core = C.Lit("T_core", "#3a2a20", 0.3f); var wireM = C.Lit("T_wire", "#2f6b3a", 0.4f); var cream = C.Lit("T_cup", "#f1e6d2", 0.5f); var brew = C.Lit("T_brew", "#4b2a17", 0.8f);
        var bw = C.Lit("T_bulb_w", "#ffe9a8", 0.8f, 0, "#ffcf5a"); var bo = C.Lit("T_bulb_o", "#ffb066", 0.8f, 0, "#ff8a2a"); var bp = C.Lit("T_bulb_p", "#ff8fb0", 0.8f, 0, "#ff4f8a");
        var bulbMats = new[] { bw, bo, bp };
        Vector3 cc = V(0, 1.0f, 0), cr = V(0.62f, 0.6f, 0.56f);
        var lights = new List<Vector3>[3] { new List<Vector3>(), new List<Vector3>(), new List<Vector3>() };
        R.Slot("Body", R.rig, V(0, 0, 0), p =>
        {
            p.B(core).Super(cc, cr * 0.93f, 1f, 24, 16);
            for (int i = 0; i < 11; i++)
            {
                var rot = Q(360f * C.H01(i, 11), 360f * C.H01(i, 12), 360f * C.H01(i, 13)); float sc = 1.0f + 0.05f * C.H01(i, 14);
                var pts = new Vector3[30];
                for (int k = 0; k < 30; k++)
                {
                    float a = k / 29f * Mathf.PI * 2f * 1.03f, rr = 1f + 0.05f * Mathf.Sin(a * 3f + i);
                    Vector3 q = rot * V(Mathf.Cos(a) * rr, 0.08f * Mathf.Sin(a * 2f + i), Mathf.Sin(a) * rr);
                    pts[k] = cc + Vector3.Scale(q, cr) * sc;
                }
                p.B(wireM).Tube(pts, 0.026f, 0.026f, 5);
                for (int k = 4; k < 30; k += 9) lights[(i + k) % 3].Add(pts[k]);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 cup = V(s * 0.3f, 0, 0.12f);
                p.SetRoot(cup, Quaternion.identity);
                p.B(cream).Lathe(new[] { V2(0.17f, 0.3f), V2(0.205f, 0.3f), V2(0.19f, 0.15f), V2(0.15f, 0.02f), V2(0.0f, 0f) }, 18);
                p.B(brew).At(V(0, 0.285f, 0)).Super(Vector3.zero, V(0.17f, 0.012f, 0.17f), 1f, 16, 6);
                p.B(cream).Tube(new[] { V(s * 0.19f, 0.25f, 0), V(s * 0.3f, 0.26f, 0), V(s * 0.3f, 0.12f, 0), V(s * 0.17f, 0.08f, 0) }, 0.025f, 0.025f, 6, 10);
                p.ClearRoot();
            }
        });
        for (int m = 0; m < 3; m++)
        {
            int mm = m; var pts = lights[m];
            var t = R.Slot("Bulbs" + m, R.rig, cc, p => { foreach (var q in pts) { p.B(bulbMats[mm]).Super(q, V(0.07f, 0.08f, 0.07f), 1f, 9, 6); p.B(C.mGold).Super(q + (q - cc).normalized * 0.065f, V(0.026f, 0.02f, 0.026f), 0.6f, 6, 3); } });
            R.Glow(t, new[] { "#ffcf5a", "#ff8a2a", "#ff4f8a" }[m]);
        }
        Transform eyes, pupils;
        Eyes(R, R.rig, V(0, 1.18f, 0.6f), 0.22f, V(0.2f, 0.22f, 0.12f), V(0.09f, 0.105f, 0.05f), out eyes, out pupils);
        var mouthDark = C.Lit("T_mouth", "#6a1230", 0.4f);
        R.Slot("Face", R.rig, V(0, 0, 0), p =>
        {
            // an open grin sitting in front of the wire loops: dark mouth, a cream lip ring, brows
            p.B(cream).Super(V(0, 0.8f, 0.64f), V(0.3f, 0.19f, 0.045f), 0.9f, 22, 12);
            p.B(mouthDark).Super(V(0, 0.79f, 0.665f), V(0.26f, 0.15f, 0.04f), 0.9f, 22, 12);
            var sm = new Vector3[11]; for (int i = 0; i < 11; i++) { float x = Mathf.Lerp(-0.3f, 0.3f, i / 10f); sm[i] = V(x, 0.86f - 0.1f * (1f - (x / 0.3f) * (x / 0.3f)), 0.7f); }
            p.B(C.mBlack).Tube(sm, 0.022f, 0.022f, 6, 20);
            for (int s = -1; s <= 1; s += 2) p.B(C.mBlack).Tube(new[] { V(s * 0.42f, 1.55f - (s < 0 ? 0f : 0.02f), 0.55f), V(s * 0.08f, 1.57f + (s < 0 ? 0.04f : 0f), 0.62f) }, 0.028f, 0.028f, 6, 2);
        });
        Vector3 tp = V(0.06f, 0.72f, 0.7f);
        var tongue = R.Slot("Tongue", R.rig, tp, p => p.B(C.mTongue).Super(tp, V(0.09f, 0.06f, 0.02f), 1f, 12, 8));
        Transform aL, aR; Vector3 shL = V(-0.58f, 1.0f, 0.05f), shR = V(0.58f, 1.0f, 0.05f);
        BossArms(R, R.rig, shL, shR, new[] { shL, V(-0.85f, 0.85f, 0.15f), V(-0.95f, 0.55f, 0.28f) }, new[] { shR, V(0.9f, 1.25f, 0.2f), V(0.95f, 1.6f, 0.3f) }, wireM, C.mBlack, 0.1f, out aL, out aR);
        R.Wob(aR, V(0, 0, 12), Vector3.zero, 0f, 3f, 0f, 1);
        R.Hide(aL, Vector3.zero, V(0, 0, 40)); R.Hide(aR, Vector3.zero, V(0, 0, -40));
        Finish(R, Grem13Kind.Boss, Grem13Size.L, "coffee", eyes, pupils, tongue, null, null, null, hideSink: 0.35f, hideSquash: 0.35f, stepScale: 0.12f, shrinkFloor: 0.78f, hopHeight: 0.12f, pupilRange: 0.04f, turnLimit: 25f);
    }

    // ---- records: a scratched record on legs, its scratch skips
    static void Records()
    {
        var R = new Rigger("grem13_boss_records");
        var vinyl = C.Lit("S_vinyl", "#15151b", 0.55f); var groove = C.Lit("S_groove", "#383846", 0.6f); var shine = C.Lit("S_shine", "#6a6a80", 0.8f);
        var scratch = C.Lit("S_scratch", "#e9e4d0", 0.4f); var label = C.Lit("S_label", "#ff8a2a", 0.4f); var sneaker = C.Lit("S_shoe", "#e04a4a", 0.35f); var limb = C.Lit("S_limb", "#4a4a58", 0.35f);
        var silver = C.Lit("S_silver", "#c9ccd6", 0.7f, 0.4f);
        Vector3 dc = V(0, 1.15f, 0);
        var disc = R.Group("Disc", R.rig, dc);
        R.Slot("Vinyl", disc, dc, p =>
        {
            p.SetRoot(dc, Q(90, 0, 0));
            p.B(vinyl).Lathe(new[] { V2(0.0f, 0.03f), V2(0.72f, 0.03f), V2(0.77f, 0.02f), V2(0.77f, -0.02f), V2(0.72f, -0.03f), V2(0.0f, -0.03f) }, 48);
            foreach (float r in new[] { 0.42f, 0.5f, 0.58f, 0.66f }) p.B(groove).Tube(C.Circle(r, 40, 0.034f), 0.006f, 0.006f, 4);
            p.B(shine).Tube(Arc(0.54f, 0.036f, 20f, 70f), 0.011f, 0.011f, 4); p.B(shine).Tube(Arc(0.54f, 0.036f, 200f, 250f), 0.011f, 0.011f, 4);
            p.B(scratch).Tube(ZigZag(0.3f, 0.74f, 0.04f), 0.034f, 0.034f, 5);   // round 2: a bold cream scratch from the label to the rim
            p.ClearRoot();
        });
        R.Wob(disc, Vector3.zero, Vector3.zero, 0f, 0f, 0f, 0).spin = 60f;   // spins, skipping back now and then
        var dw = R.wobs[R.wobs.Count - 1]; dw.spinAxis = Vector3.forward; dw.skip = 40f;
        R.Slot("Label", R.rig, dc, p =>
        {
            p.B(label).At(dc + V(0, 0, 0.03f), Q(90, 0, 0)).Super(Vector3.zero, V(0.3f, 0.02f, 0.3f), 1f, 28, 6);
            p.B(C.mBlack).At(dc + V(0, 0, 0.05f), Q(90, 0, 0)).Super(Vector3.zero, V(0.02f, 0.012f, 0.02f), 1f, 8, 4);
        });
        Transform eyes, pupils;
        Eyes(R, R.rig, dc + V(0, 0.07f, 0.08f), 0.115f, V(0.1f, 0.12f, 0.05f), V(0.048f, 0.06f, 0.03f), out eyes, out pupils);
        R.Slot("Face", R.rig, V(0, 0, 0), p =>
        {
            var sm = new Vector3[8]; for (int i = 0; i < 8; i++) { float x = Mathf.Lerp(-0.14f, 0.14f, i / 7f); sm[i] = dc + V(x, -0.17f + 0.07f * (x / 0.14f) * (x / 0.14f), 0.075f); }
            p.B(C.mBlack).Tube(sm, 0.016f, 0.016f, 6, 14);
            for (int s = -1; s <= 1; s += 2) p.B(C.mBlack).Tube(new[] { dc + V(s * 0.2f, 0.25f - (s < 0 ? 0f : 0.015f), 0.07f), dc + V(s * 0.05f, 0.22f + (s < 0 ? 0.03f : 0f), 0.085f) }, 0.013f, 0.013f, 5, 2);
            for (int s = -1; s <= 1; s += 2)
            {
                p.B(limb).Tube(new[] { V(s * 0.24f, 0.45f, 0.0f), V(s * 0.24f, 0.2f, 0.02f) }, 0.07f, 0.065f, 8, 2);
                p.B(sneaker).Super(V(s * 0.24f, 0.07f, 0.09f), V(0.15f, 0.085f, 0.23f), 0.8f, 16, 10);
                p.B(C.mWhite).Super(V(s * 0.24f, 0.03f, 0.09f), V(0.155f, 0.03f, 0.235f), 0.6f, 12, 6);
            }
        });
        Vector3 tp = dc + V(0.04f, -0.2f, 0.08f);
        var tongue = R.Slot("Tongue", R.rig, tp, p => p.B(C.mTongue).Super(tp, V(0.05f, 0.05f, 0.02f), 1f, 12, 8));
        var arm = R.Slot("ToneArm", R.rig, V(0.75f, 0.3f, -0.12f), p =>
        {
            p.B(silver).Super(V(0.78f, 0.3f, -0.15f), V(0.12f, 0.07f, 0.12f), 0.7f, 12, 8);
            p.B(silver).Tube(new[] { V(0.78f, 0.34f, -0.15f), V(0.8f, 1.2f, -0.15f), V(0.7f, 2.0f, -0.12f), V(0.3f, 2.12f, -0.05f), V(0.12f, 1.98f, 0.0f) }, 0.04f, 0.03f, 7, 24);
            p.B(C.mBlack).Super(V(0.1f, 1.94f, 0.0f), V(0.07f, 0.035f, 0.05f), 0.5f, 10, 6);
        });
        R.Wob(arm, V(0, 0, 3), Vector3.zero, 0f, 2.2f, 0f);
        Transform aL, aR; Vector3 shL = V(-0.7f, 1.2f, 0.0f), shR = V(0.7f, 1.2f, 0.0f);
        BossArms(R, R.rig, shL, shR, new[] { shL, V(-0.9f, 1.1f, 0.12f), V(-1.0f, 0.8f, 0.2f) }, new[] { shR, V(0.98f, 1.3f, 0.12f), V(0.95f, 1.6f, 0.2f) }, limb, C.mWhite, 0.13f, out aL, out aR);
        R.Wob(aR, V(0, 0, 14), Vector3.zero, 0f, 3.1f, 0f, 1);
        R.Hide(aL, Vector3.zero, V(0, 0, 45)); R.Hide(aR, Vector3.zero, V(0, 0, -45));
        Finish(R, Grem13Kind.Boss, Grem13Size.L, "records", eyes, pupils, tongue, null, null, null, hideSink: 0.4f, hideSquash: 0.3f, stepScale: 0.12f, shrinkFloor: 0.78f, hopHeight: 0.12f, pupilRange: 0.035f, turnLimit: 25f);
    }
    static Vector3[] Arc(float r, float z, float a0, float a1)
    {
        var o = new Vector3[10]; for (int i = 0; i < 10; i++) { float a = Mathf.Lerp(a0, a1, i / 9f) * Mathf.Deg2Rad; o[i] = V(Mathf.Cos(a) * r, z, Mathf.Sin(a) * r); }
        return o;
    }
    static Vector3[] ZigZag(float r0, float r1, float z)
    {
        var o = new Vector3[11]; for (int i = 0; i < 11; i++) { float t = i / 10f; float r = Mathf.Lerp(r0, r1, t); float a = (0.7f + 0.2f * t) + (i % 2 == 0 ? 0.0f : 0.2f); o[i] = V(Mathf.Cos(a) * r, z, Mathf.Sin(a) * r); }
        return o;
    }

    // ---- rec: a stack of three speakers, the woofer is its mouth
    static void Rec()
    {
        var R = new Rigger("grem13_boss_rec");
        var cab0 = C.Lit("W_cab0", "#5b3b93", 0.3f); var cab1 = C.Lit("W_cab1", "#3b6fb0", 0.3f); var cab2 = C.Lit("W_cab2", "#e8742a", 0.3f);
        var cone = C.Lit("W_cone", "#2c2c34", 0.4f); var capM = C.Lit("W_cap", "#ff8fb0", 0.4f); var rimM = C.Lit("W_rim", "#e8e2d0", 0.5f); var sneaker = C.Lit("W_shoe", "#f2c84b", 0.35f);
        float y0 = 0.3f;
        Vector3 p0 = V(0, y0, 0), p1 = V(0, y0 + 0.9f, 0), p2 = V(0, y0 + 1.68f, 0);
        R.Slot("Seg0", R.rig, p0, p =>
        {
            p.B(cab0).Super(V(0, y0 + 0.45f, 0), V(0.55f, 0.45f, 0.42f), 0.3f, 22, 14);
            for (int i = 0; i < 4; i++) p.B(C.mBlack).Super(V(0, y0 + 0.2f + i * 0.1f, 0.4f), V(0.3f, 0.02f, 0.03f), 0.5f, 10, 5);
            p.B(C.mGold).Super(V(0, y0 + 0.82f, 0.0f), V(0.5f, 0.03f, 0.38f), 0.4f, 16, 6);
            for (int s = -1; s <= 1; s += 2)
            {
                p.B(C.mCDark).Tube(new[] { V(s * 0.3f, y0 + 0.05f, 0.05f), V(s * 0.3f, 0.12f, 0.05f), V(s * 0.3f, 0.0f, 0.05f) }, 0.09f, 0.09f, 8, 2);
                p.B(sneaker).Super(V(s * 0.3f, 0.06f, 0.14f), V(0.15f, 0.085f, 0.22f), 0.8f, 14, 8);
            }
        });
        var seg1 = R.Group("Seg1", R.rig, p1);
        R.Slot("Seg1Mesh", seg1, p1, p => { p.B(cab1).Super(p1 + V(0, 0.4f, 0), V(0.5f, 0.42f, 0.38f), 0.3f, 22, 14); p.B(C.mGold).Super(p1 + V(0, 0.82f, 0.0f), V(0.46f, 0.03f, 0.34f), 0.4f, 16, 6); });
        var seg2 = R.Group("Seg2", seg1, p2);
        R.Slot("Seg2Mesh", seg2, p2, p => p.B(cab2).Super(p2 + V(0, 0.3f, 0), V(0.42f, 0.3f, 0.34f), 0.3f, 22, 14));
        R.Wob(seg1, V(0, 0, 3), V(0.03f, 0, 0), 0f, 2.0f, 0f); R.Wob(seg2, V(0, 0, 5), V(0.02f, 0, 0), 0f, 2.3f, 1f);
        Transform eyes, pupils;
        Eyes(R, seg2, p2 + V(0, 0.34f, 0.33f), 0.15f, V(0.13f, 0.14f, 0.07f), V(0.06f, 0.07f, 0.03f), out eyes, out pupils);
        R.Slot("Face", seg2, p2, p =>
        {
            for (int s = -1; s <= 1; s += 2) p.B(C.mBlack).Tube(new[] { p2 + V(s * 0.3f, 0.64f - (s < 0 ? 0f : 0.015f), 0.26f), p2 + V(s * 0.07f, 0.6f + (s < 0 ? 0.03f : 0f), 0.33f) }, 0.022f, 0.022f, 6, 2);
            p.B(C.mGold).Tube(new[] { p2 + V(-0.1f, 0.62f, -0.05f), p2 + V(-0.1f, 0.78f, -0.05f), p2 + V(0.1f, 0.78f, -0.05f), p2 + V(0.1f, 0.62f, -0.05f) }, 0.025f, 0.025f, 6, 14);
        });
        // the woofer is the mouth, it throbs with the bass
        Vector3 wc = p1 + V(0, 0.38f, 0.36f);
        var woofer = R.Slot("Woofer", seg1, wc, p =>
        {
            p.SetRoot(wc, Q(90, 0, 0));
            p.B(cone).At(Vector3.zero, Quaternion.identity).Lathe(new[] { V2(0.02f, -0.1f), V2(0.1f, -0.09f), V2(0.18f, -0.06f), V2(0.26f, -0.02f), V2(0.32f, 0.02f) }, 28);
            p.B(rimM).At(Vector3.zero, Quaternion.identity).Tube(C.Circle(0.34f, 28, 0.02f), 0.035f, 0.035f, 8);
            p.B(capM).At(V(0, -0.1f, 0)).Super(Vector3.zero, V(0.1f, 0.07f, 0.1f), 1f, 14, 8);
            p.ClearRoot();
        });
        R.Wob(woofer, Vector3.zero, V(0, 0, 0.012f), 0.06f, 6.3f, 0f, 1);
        Vector3 tp = wc + V(0, -0.3f, 0.02f);
        var tongue = R.Slot("Tongue", seg1, tp, p => p.B(C.mTongue).Super(tp, V(0.09f, 0.08f, 0.025f), 1f, 12, 8));
        Transform aL, aR; Vector3 shL = p1 + V(-0.5f, 0.4f, 0f), shR = p1 + V(0.5f, 0.4f, 0f);
        BossArms(R, seg1, shL, shR, new[] { shL, shL + V(-0.25f, -0.1f, 0.1f), shL + V(-0.33f, -0.4f, 0.2f) }, new[] { shR, shR + V(0.3f, 0.2f, 0.1f), shR + V(0.35f, 0.55f, 0.2f) }, C.mCDark, C.mWhite, 0.13f, out aL, out aR);
        R.Wob(aR, V(0, 0, 14), Vector3.zero, 0f, 3.4f, 0f, 1);
        R.Hide(aL, Vector3.zero, V(0, 0, 45)); R.Hide(aR, Vector3.zero, V(0, 0, -45)); R.Hide(seg2, V(0, -0.15f, 0), V(0, 0, 0), V(1, 0.7f, 1));
        Finish(R, Grem13Kind.Boss, Grem13Size.L, "rec", eyes, pupils, tongue, null, null, null, hideSink: 0.3f, hideSquash: 0.2f, stepScale: 0.12f, shrinkFloor: 0.78f, hopHeight: 0.12f, pupilRange: 0.035f, turnLimit: 25f);
    }

    // ---- rooftop: a stage spotlight, one big glowing eye, barn doors for eyelids
    static void Rooftop()
    {
        var R = new Rigger("grem13_boss_rooftop");
        var metal = C.Lit("L_metal", "#c9ccd6", 0.55f, 0.3f); var dark = C.Lit("L_dark", "#3a3f4a", 0.4f); var lens = C.Lit("L_lens", "#fff6d0", 0.8f, 0, "#ffe9a0"); var door = C.Lit("L_door", "#2a2d36", 0.4f);
        var yel = C.Lit("L_yel", "#f2c230", 0.4f); var limb = C.Lit("L_limb", "#4a4a58", 0.35f);
        Vector3 lc = V(0, 1.55f, 0);
        R.Slot("Base", R.rig, V(0, 0, 0), p =>
        {
            p.B(dark).Super(V(0, 0.6f, 0), V(0.45f, 0.36f, 0.34f), 0.35f, 20, 12);
            p.B(yel).Super(V(0, 0.6f, 0.3f), V(0.3f, 0.1f, 0.06f), 0.4f, 12, 6);
            for (int s = -1; s <= 1; s += 2)
            {
                p.B(limb).Tube(new[] { V(s * 0.28f, 0.3f, 0), V(s * 0.28f, 0.1f, 0.02f) }, 0.07f, 0.065f, 8, 2);
                p.B(C.mBlack).Super(V(s * 0.28f, 0.05f, 0.1f), V(0.14f, 0.08f, 0.22f), 0.8f, 14, 8);
            }
            p.B(metal).Tube(new[] { V(-0.62f, 1.5f, 0f), V(-0.62f, 1.0f, 0f), V(-0.3f, 0.95f, 0f), V(0.3f, 0.95f, 0f), V(0.62f, 1.0f, 0f), V(0.62f, 1.5f, 0f) }, 0.05f, 0.05f, 8, 30);
        });
        var lamp = R.Group("Lamp", R.rig, lc);
        R.Slot("Can", lamp, lc, p =>
        {
            p.SetRoot(lc, Q(90, 0, 0));   // lathe axis along +z
            p.B(metal).Lathe(new[] { V2(0.02f, 0.5f), V2(0.3f, 0.5f), V2(0.5f, 0.3f), V2(0.52f, 0.0f), V2(0.5f, -0.4f), V2(0.34f, -0.62f), V2(0.0f, -0.65f) }, 28);
            p.ClearRoot();
            for (int i = -2; i <= 2; i++) p.B(dark).Super(lc + V(0, 0.54f, -0.25f + i * 0.11f), V(0.3f, 0.025f, 0.03f), 0.5f, 8, 4);
            p.B(dark).Tube(new[] { lc + V(-0.2f, 0.52f, -0.62f), lc + V(0, 0.6f, -0.72f), lc + V(0.2f, 0.52f, -0.62f) }, 0.025f, 0.025f, 6, 8);
        });
        Transform eyes, pupils;
        var eyeG = R.Slot("Eye", lamp, lc + V(0, 0, 0.52f), p => p.B(lens).Super(lc + V(0, 0, 0.5f), V(0.4f, 0.4f, 0.12f), 1f, 24, 14));
        eyes = eyeG; R.Glow(eyeG, "#ffe9a0");
        pupils = R.Slot("Pupil", eyeG, lc + V(0, 0, 0.52f), p =>
        {
            p.B(C.mPupil).Super(lc + V(0, 0, 0.6f), V(0.17f, 0.19f, 0.06f), 1f, 16, 10);
            p.B(C.mWhite).Super(lc + V(0.06f, 0.08f, 0.655f), V(0.045f, 0.045f, 0.02f), 1f, 8, 6);
        });
        Vector3[] hinge = { V(0, 0.46f, 0.55f), V(0, -0.46f, 0.55f), V(-0.46f, 0, 0.55f), V(0.46f, 0, 0.55f) };
        float[] rotx = { -1, 1, 0, 0 }; float[] roty = { 0, 0, 1, -1 };
        for (int i = 0; i < 4; i++)
        {
            int ii = i; Vector3 h = lc + hinge[i];
            var d = R.Slot("Door" + i, lamp, h, p =>
            {
                Vector3 n = i < 2 ? V(0, Mathf.Sign(hinge[ii].y), 0) : V(Mathf.Sign(hinge[ii].x), 0, 0);
                Vector3 ctr = h + n * 0.0f + V(0, 0, 0.13f);
                p.B(door).Super(ctr + (i < 2 ? V(0, n.y * 0.03f, 0) : V(n.x * 0.03f, 0, 0)), i < 2 ? V(0.34f, 0.045f, 0.16f) : V(0.045f, 0.34f, 0.16f), 0.4f, 12, 6);
            });
            R.Hide(d, Vector3.zero, V(rotx[i] * -70f, roty[i] * 70f, 0));
            R.Wob(d, V(rotx[i] * 6f, roty[i] * -6f, 0), Vector3.zero, 0f, 1.3f, i, 1);
        }
        R.Wob(lamp, V(5, 7, 0), Vector3.zero, 0f, 1.0f, 0f, 1);
        R.Hide(lamp, V(0, -0.1f, 0), V(32, 0, 0));
        Vector3 tp = V(0, 0.46f, 0.34f);
        var tongue = R.Slot("Tongue", R.rig, tp, p => p.B(C.mTongue).Super(tp + V(0, -0.04f, 0.02f), V(0.07f, 0.09f, 0.025f), 1f, 12, 8));
        Transform aL, aR; Vector3 shL = V(-0.45f, 0.7f, 0.0f), shR = V(0.45f, 0.7f, 0.0f);
        BossArms(R, R.rig, shL, shR, new[] { shL, V(-0.7f, 0.65f, 0.1f), V(-0.8f, 0.4f, 0.2f) }, new[] { shR, V(0.8f, 0.75f, 0.1f), V(0.85f, 1.0f, 0.2f) }, limb, C.mWhite, 0.12f, out aL, out aR);
        R.Wob(aR, V(0, 0, 14), Vector3.zero, 0f, 3.3f, 0f, 1);
        R.Hide(aL, Vector3.zero, V(0, 0, 40)); R.Hide(aR, Vector3.zero, V(0, 0, -40));
        Finish(R, Grem13Kind.Boss, Grem13Size.L, "rooftop", eyes, pupils, tongue, null, null, null, hideSink: 0.25f, hideSquash: 0.25f, stepScale: 0.12f, shrinkFloor: 0.78f, hopHeight: 0.12f, pupilRange: 0.06f, turnLimit: 25f);
    }

    // ---- festival: a tent pole in striped canvas, with a roof for a hat and bunting
    static void Festival()
    {
        var R = new Rigger("grem13_boss_festival");
        var red = C.Lit("B_red", "#d8342c", 0.3f); var white = C.Lit("B_white", "#f6f2e8", 0.3f); var wood = C.Lit("B_wood", "#b07a44", 0.4f); var limb = C.Lit("B_limb", "#d8342c", 0.3f);
        var fl = new[] { C.Lit("B_f1", "#ffcf3a", 0.3f), C.Lit("B_f2", "#3fb0ff", 0.3f), C.Lit("B_f3", "#ff6fa8", 0.3f), C.Lit("B_f4", "#5fd16a", 0.3f) };
        var body = R.Slot("Body", R.rig, V(0, 0, 0), p =>
        {
            int bands = 10; float h0 = 0.35f, h1 = 2.0f;
            for (int i = 0; i < bands; i++)
            {
                float ya = Mathf.Lerp(h0, h1, i / (float)bands), yb = Mathf.Lerp(h0, h1, (i + 1) / (float)bands);
                Func<float, float> rad = y => 0.46f - 0.06f * Mathf.Abs((y - 1.1f) / 0.9f) * 0.6f + 0.04f * Mathf.Sin(y * 3f);
                p.B(i % 2 == 0 ? red : white).Lathe(new[] { V2(rad(yb), yb), V2(rad(ya), ya) }, 28);
            }
            p.B(red).Lathe(new[] { V2(0.0f, 2.62f), V2(0.14f, 2.35f), V2(0.45f, 2.1f), V2(0.7f, 1.98f), V2(0.74f, 1.94f), V2(0.45f, 1.96f), V2(0.0f, 2.0f) }, 32);
            p.B(white).Tube(C.Ring(0.72f, 1.97f, 36), 0.04f, 0.04f, 6);
            p.B(C.mGold).Super(V(0, 2.66f, 0), V(0.07f, 0.07f, 0.07f), 1f, 10, 8);
            for (int s = -1; s <= 1; s += 2)
            {
                p.B(limb).Tube(new[] { V(s * 0.2f, 0.45f, 0), V(s * 0.2f, 0.2f, 0.02f) }, 0.07f, 0.065f, 8, 2);
                p.B(wood).Super(V(s * 0.2f, 0.07f, 0.1f), V(0.14f, 0.08f, 0.22f), 0.8f, 14, 8);
            }
        });
        Transform eyes, pupils;
        Eyes(R, R.rig, V(0, 1.62f, 0.4f), 0.15f, V(0.13f, 0.15f, 0.08f), V(0.06f, 0.075f, 0.035f), out eyes, out pupils);
        R.Slot("Face", R.rig, V(0, 0, 0), p =>
        {
            var sm = new Vector3[8]; for (int i = 0; i < 8; i++) { float x = Mathf.Lerp(-0.2f, 0.2f, i / 7f); sm[i] = V(x, 1.28f - 0.12f * (1f - (x / 0.2f) * (x / 0.2f)), 0.42f - 0.05f * (x / 0.2f) * (x / 0.2f)); }
            p.B(C.mBlack).Tube(sm, 0.03f, 0.03f, 7, 16);
            for (int s = -1; s <= 1; s += 2) p.B(C.mBlack).Tube(new[] { V(s * 0.3f, 1.86f - (s < 0 ? 0f : 0.015f), 0.35f), V(s * 0.06f, 1.82f + (s < 0 ? 0.03f : 0f), 0.42f) }, 0.024f, 0.024f, 6, 2);
            p.B(C.mCheek).Super(V(-0.3f, 1.42f, 0.34f), V(0.07f, 0.045f, 0.03f), 1f, 12, 8); p.B(C.mCheek).Super(V(0.3f, 1.42f, 0.34f), V(0.07f, 0.045f, 0.03f), 1f, 12, 8);
        });
        Vector3 tp = V(0.05f, 1.18f, 0.4f);
        var tongue = R.Slot("Tongue", R.rig, tp, p => p.B(C.mTongue).Super(tp, V(0.06f, 0.06f, 0.02f), 1f, 12, 8));
        // bunting from the roof edge to the sides: strings with flags that flap
        for (int side = -1; side <= 1; side += 2)
        {
            int sd = side; Vector3 start = V(sd * 0.7f, 1.96f, 0.1f), end = V(sd * 1.45f, 1.2f, 0.25f);
            var g = R.Group(sd < 0 ? "BuntingL" : "BuntingR", R.rig, start);
            R.Slot("Strings", g, start, p =>
            {
                var pts = new Vector3[16]; for (int k = 0; k < 16; k++) { float t = k / 15f; pts[k] = Vector3.Lerp(start, end, t) + V(0, -0.2f * Mathf.Sin(t * Mathf.PI), 0); }
                p.B(C.mCDark).Tube(pts, 0.014f, 0.014f, 5);
                for (int k = 1; k < 7; k++)
                {
                    float t = k / 7f; Vector3 q = Vector3.Lerp(start, end, t) + V(0, -0.2f * Mathf.Sin(t * Mathf.PI), 0);
                    p.B(fl[(k + (sd < 0 ? 0 : 2)) % 4]).At(q + V(0, -0.1f, 0), Q(0, 0, sd * 4f)).Super(Vector3.zero, V(0.1f, 0.12f, 0.012f), 0.5f, 10, 6, null, v => new Vector3(v.x * (0.15f + 0.85f * (v.y * 0.5f + 0.5f)), v.y, v.z));
                }
            });
            R.Wob(g, V(0, 0, sd * 7), V(0, 0.01f, 0), 0f, 3.3f, sd * 1.4f);
        }
        var fin = R.Slot("Flag", R.rig, V(0, 2.7f, 0), p =>
        {
            p.B(C.mGold).Tube(new[] { V(0, 2.62f, 0), V(0, 3.0f, 0) }, 0.015f, 0.012f, 5, 2);
            p.B(fl[0]).At(V(0.1f, 2.92f, 0), Q(0, 0, 0)).Super(Vector3.zero, V(0.11f, 0.07f, 0.01f), 0.5f, 10, 6, null, v => new Vector3(v.x * (1f - 0.6f * (v.x * 0.5f + 0.5f)), v.y, v.z));
        });
        R.Wob(fin, V(0, 18, 6), Vector3.zero, 0f, 4.2f, 0f);
        Transform aL, aR; Vector3 shL = V(-0.46f, 1.3f, 0.0f), shR = V(0.46f, 1.3f, 0.0f);
        BossArms(R, R.rig, shL, shR, new[] { shL, V(-0.7f, 1.2f, 0.1f), V(-0.8f, 0.95f, 0.2f) }, new[] { shR, V(0.78f, 1.5f, 0.1f), V(0.82f, 1.8f, 0.2f) }, limb, C.mWhite, 0.12f, out aL, out aR);
        R.Wob(aR, V(0, 0, 14), Vector3.zero, 0f, 3.6f, 0f, 1);
        R.Hide(aL, Vector3.zero, V(0, 0, 40)); R.Hide(aR, Vector3.zero, V(0, 0, -40));
        Finish(R, Grem13Kind.Boss, Grem13Size.L, "festival", eyes, pupils, tongue, null, null, null, hideSink: 0.4f, hideSquash: 0.3f, stepScale: 0.12f, shrinkFloor: 0.78f, hopHeight: 0.12f, pupilRange: 0.035f, turnLimit: 25f);
    }

    // ---- arena: the giant screen, a pixel smile, a foam finger
    static void Arena()
    {
        var R = new Rigger("grem13_boss_arena");
        var frame = C.Lit("J_frame", "#20222c", 0.35f); var screenT = C.Static("J_screen", C.Hex("#4aa0ff"), 5f, 30f, 0.5f); var led = C.Lit("J_led", "#fffbe0", 0.6f, 0, "#ffee99");
        var hornM = C.Lit("J_horn", "#c9ccd6", 0.5f, 0.3f); var limb = C.Lit("J_limb", "#3a3f4a", 0.4f); var foamM = C.Lit("J_foam", "#ff6b2e", 0.4f); var shoe = C.Lit("J_shoe", "#f2c84b", 0.35f);
        var bars = new[] { C.Lit("J_b1", "#ff4f4f", 0.5f, 0, "#ff2020"), C.Lit("J_b2", "#ffd24a", 0.5f, 0, "#ffc000"), C.Lit("J_b3", "#5fd16a", 0.5f, 0, "#20c040"), C.Lit("J_b4", "#4ab8ff", 0.5f, 0, "#2090ff") };
        Vector3 sc = V(0, 1.75f, 0);
        R.Slot("Frame", R.rig, V(0, 0, 0), p =>
        {
            p.B(frame).Super(sc, V(1.0f, 0.7f, 0.14f), 0.25f, 28, 16);
            for (int s = -1; s <= 1; s += 2)
            {
                p.B(limb).Tube(new[] { V(s * 0.45f, 1.1f, 0), V(s * 0.45f, 0.35f, 0.02f) }, 0.1f, 0.095f, 8, 2);
                p.B(shoe).Super(V(s * 0.45f, 0.1f, 0.1f), V(0.2f, 0.1f, 0.3f), 0.8f, 14, 8);
                p.B(hornM).Super(V(s * 0.78f, 2.5f, 0.0f), V(0.2f, 0.1f, 0.2f), 0.5f, 12, 6);
            }
            p.B(limb).Tube(new[] { V(0, 2.42f, 0), V(0.0f, 2.8f, 0), V(0.14f, 2.95f, 0) }, 0.022f, 0.02f, 6, 8);
        });
        R.Slot("Screen", R.rig, V(0, 0, 0), p => p.B(screenT).Super(sc + V(0, 0, 0.08f), V(0.9f, 0.6f, 0.09f), 0.28f, 28, 16));
        for (int i = 0; i < 4; i++) { int ii = i; var b = R.Slot("Bar" + i, R.rig, sc, p => p.B(bars[ii]).Super(sc + V(-0.6f + ii * 0.4f, 0.5f, 0.17f), V(0.14f, 0.045f, 0.03f), 0.5f, 8, 5)); R.Glow(b, new[] { "#ff2020", "#ffc000", "#20c040", "#2090ff" }[i]); }
        Transform eyes, pupils;
        Eyes(R, R.rig, sc + V(0, 0.15f, 0.17f), 0.32f, V(0.22f, 0.25f, 0.04f), V(0.1f, 0.12f, 0.025f), out eyes, out pupils);
        var mouth = R.Slot("Mouth", R.rig, sc, p =>
        {
            for (int i = 0; i < 11; i++) { float x = Mathf.Lerp(-0.4f, 0.4f, i / 10f); p.B(led).Super(sc + V(x, -0.34f + 0.2f * (x / 0.4f) * (x / 0.4f), 0.17f), V(0.04f, 0.04f, 0.03f), 1f, 8, 6); }
        });
        R.Glow(mouth, "#ffee99");
        R.Slot("Brows", R.rig, sc, p =>
        {
            for (int s = -1; s <= 1; s += 2) p.B(C.mBlack).Tube(new[] { sc + V(s * 0.58f, 0.52f - (s < 0 ? 0f : 0.03f), 0.17f), sc + V(s * 0.12f, 0.46f + (s < 0 ? 0.05f : 0f), 0.17f) }, 0.03f, 0.03f, 6, 2);
        });
        Vector3 tp = sc + V(0.1f, -0.55f, 0.15f);
        var tongue = R.Slot("Tongue", R.rig, tp, p => p.B(C.mTongue).Super(tp, V(0.12f, 0.08f, 0.03f), 1f, 12, 8));
        Transform aL, aR; Vector3 shL = V(-0.98f, 1.7f, 0.0f), shR = V(0.98f, 1.7f, 0.0f);
        aL = R.Slot("ArmL", R.rig, shL, p => { p.B(limb).Tube(new[] { shL, V(-1.2f, 1.5f, 0.1f), V(-1.3f, 1.25f, 0.2f) }, 0.07f, 0.065f, 9, 10); p.B(C.mWhite).Super(V(-1.32f, 1.2f, 0.2f), V(0.13f, 0.13f, 0.13f), 1f, 12, 8); });
        aR = R.Slot("ArmR", R.rig, shR, p =>
        {
            p.B(limb).Tube(new[] { shR, V(1.25f, 1.9f, 0.1f), V(1.35f, 2.2f, 0.2f) }, 0.07f, 0.065f, 9, 10);
            p.B(foamM).Super(V(1.38f, 2.45f, 0.2f), V(0.22f, 0.28f, 0.12f), 0.7f, 14, 10);
            p.B(foamM).Tube(new[] { V(1.34f, 2.6f, 0.2f), V(1.3f, 3.05f, 0.2f) }, 0.07f, 0.06f, 8, 6);
            p.B(foamM).Super(V(1.3f, 3.1f, 0.2f), V(0.07f, 0.07f, 0.07f), 1f, 8, 6);
        });
        R.Wob(aR, V(0, 0, 10), Vector3.zero, 0f, 3.1f, 0f, 1);
        R.Hide(aL, Vector3.zero, V(0, 0, 40)); R.Hide(aR, Vector3.zero, V(0, 0, -40));
        Finish(R, Grem13Kind.Boss, Grem13Size.L, "arena", eyes, pupils, tongue, null, null, null, hideSink: 0.45f, hideSquash: 0.3f, stepScale: 0.12f, shrinkFloor: 0.78f, hopHeight: 0.12f, pupilRange: 0.05f, turnLimit: 25f);
    }
}
