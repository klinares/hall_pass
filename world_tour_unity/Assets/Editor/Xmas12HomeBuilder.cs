// Stage 12X.2 (XMASHOME): builds the Christmas present under the big tree and the three Christmas furniture pieces for her home (a small tree, a wreath, a string of lights).
// Editor only, run from the batch method  Xmas12HomeBuilder.BuildAll  (-executeMethod, no GPU needed). Everything is our own geometry made in code (rounded boxes, lathes and balls from
// Slice12Kit.RMB): no outside asset. Output, all under Assets/World/Season/Christmas/Home/:
//   Meshes/*.asset, Materials/xh_*.mat (plain URP Lit; the bulbs and the ring of the present are emissive, with the keyword on),
//   Resources/Xmas12Gift/Xmas12_Gift.prefab        the present (children Lid, Bow, Glow, which Xmas12Gift animates),
//   Resources/HomeSpecial/furn_xmas_tree.prefab, furn_xmas_wreath.prefab, furn_xmas_lights.prefab   (HomeStock.PrefabOf finds a piece it has no prefab for in Resources/HomeSpecial by its id).
// A furniture prefab has its pivot at the middle of its footprint on the floor and faces south (-z) at rotation 0; a wall piece hangs toward +z (the wall), like a poster.
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static class Xmas12HomeBuilder
{
    public const string Dir = "Assets/World/Season/Christmas/Home", MatDir = Dir + "/Materials", MeshDir = Dir + "/Meshes", ResDir = Dir + "/Resources";
    const string GiftDir = ResDir + "/Xmas12Gift", SpecialDir = ResDir + "/HomeSpecial";

    public static void BuildAll()
    {
        int code = 0;
        try
        {
            Folder(MatDir); Folder(MeshDir); Folder(GiftDir); Folder(SpecialDir);
            MakeMaterials();
            AssetDatabase.SaveAssets();
            int a = Present(), b = Tree(), c = Wreath(), d = Lights();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("WT_XMAS12_HOME_BUILD present_verts=" + a + " tree_verts=" + b + " wreath_verts=" + c + " lights_verts=" + d);
        }
        catch (Exception e) { Debug.LogError("XMAS12HOME failed: " + e); code = 1; }
        if (Application.isBatchMode) EditorApplication.Exit(code);
    }

    static void Folder(string d)
    {
        if (AssetDatabase.IsValidFolder(d)) return;
        string parent = Path.GetDirectoryName(d).Replace('\\', '/');
        Folder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(d));
    }

    static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }
    static Vector2 V2(float x, float y) { return new Vector2(x, y); }

    // ---------- materials ----------
    static Material M(string name, string hex, float smooth, float metal = 0f, Color? emission = null)
    {
        string path = MatDir + "/xh_" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
        else m.shader = Shader.Find("Universal Render Pipeline/Lit");
        m.shaderKeywords = new string[0];
        m.SetFloat("_WorkflowMode", 1f);
        m.SetColor("_BaseColor", Slice12Kit.Hex(hex)); m.SetTexture("_BaseMap", null);
        m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", metal);
        m.SetFloat("_Surface", 0f); m.SetFloat("_ZWrite", 1f); m.SetFloat("_SrcBlend", (float)BlendMode.One); m.SetFloat("_DstBlend", (float)BlendMode.Zero);
        m.renderQueue = -1; m.SetOverrideTag("RenderType", "Opaque"); m.SetShaderPassEnabled("ShadowCaster", true);
        if (emission.HasValue) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", emission.Value); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive; }
        else { m.DisableKeyword("_EMISSION"); m.SetColor("_EmissionColor", Color.black); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack; }
        m.enableInstancing = true;
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material mRed, mGold, mCream, mGlow, mGreen, mGreenD, mGreenL, mTrunk, mPot, mBlue, mWire, mWhite,
        mBulbW, mBulbR, mBulbG, mBulbB, mBerry;

    static void MakeMaterials()
    {
        mRed = M("red", "#c4232d", 0.45f);
        mGold = M("gold", "#f0bf45", 0.55f, 0.45f);
        mCream = M("cream", "#fff1d6", 0.2f);
        mGlow = M("glow", "#ffe39a", 0.3f, 0f, new Color(2.4f, 1.8f, 0.7f));
        mGreen = M("green", "#2f7d4a", 0.25f);
        mGreenD = M("green_dark", "#235f3a", 0.25f);
        mGreenL = M("green_light", "#4a9a5c", 0.25f);
        mTrunk = M("trunk", "#7a4a2b", 0.2f);
        mPot = M("pot", "#b3342f", 0.4f);
        mBlue = M("blue", "#3f78c8", 0.5f);
        mWire = M("wire", "#2b4a38", 0.2f);
        mWhite = M("white", "#fbfdff", 0.3f);
        mBulbW = M("bulb_warm", "#ffd98a", 0.4f, 0f, new Color(3.4f, 2.4f, 0.9f));
        mBulbR = M("bulb_red", "#ff6a5c", 0.4f, 0f, new Color(3.2f, 0.7f, 0.5f));
        mBulbG = M("bulb_green", "#7be08a", 0.4f, 0f, new Color(0.8f, 2.6f, 0.9f));
        mBulbB = M("bulb_blue", "#7fb8ff", 0.4f, 0f, new Color(0.8f, 1.6f, 3.4f));
        mBerry = M("berry", "#d8202c", 0.7f);
    }

    // ---------- little assembly kit ----------
    sealed class Rb
    {
        readonly Dictionary<Material, Slice12Kit.RMB> _r = new Dictionary<Material, Slice12Kit.RMB>();
        readonly List<Material> _order = new List<Material>();
        public Slice12Kit.RMB this[Material m] { get { if (!_r.TryGetValue(m, out var r)) { r = new Slice12Kit.RMB(); _r[m] = r; _order.Add(m); } return r; } }

        /// <summary>One mesh with a sub-mesh per material, one renderer, under <paramref name="parent"/>.</summary>
        public GameObject Make(string objName, Transform parent, ref int verts)
        {
            var parts = new List<Mesh>(); var mats = new List<Material>();
            foreach (var m in _order) { var r = _r[m]; if (r.VertexCount == 0) continue; parts.Add(r.Build(objName + "_" + m.name, false)); mats.Add(m); }
            var go = new GameObject(objName);
            if (parent != null) go.transform.SetParent(parent, false);
            if (parts.Count == 0) return go;
            var ci = new CombineInstance[parts.Count];
            int vc = 0;
            for (int i = 0; i < parts.Count; i++) { ci[i] = new CombineInstance { mesh = parts[i], transform = Matrix4x4.identity }; vc += parts[i].vertexCount; }
            var mesh = new Mesh { name = "xh_" + objName };
            if (vc > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.CombineMeshes(ci, false, false, false);
            foreach (var p in parts) UnityEngine.Object.DestroyImmediate(p);
            mesh.RecalculateBounds();
            var saved = Slice12Kit.SaveMeshTo(mesh, MeshDir, mesh.name);
            go.AddComponent<MeshFilter>().sharedMesh = saved;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterials = mats.ToArray();
            mr.shadowCastingMode = ShadowCastingMode.On; mr.receiveShadows = true;
            mr.lightProbeUsage = LightProbeUsage.BlendProbes;
            verts += vc;
            return go;
        }
    }

    static Transform Node(Transform parent, string name, Vector3 at)
    {
        var g = new GameObject(name); g.transform.SetParent(parent, false); g.transform.localPosition = at; return g.transform;
    }

    static string Save(GameObject root, string dir)
    {
        string path = dir + "/" + root.name + ".prefab";
        PrefabUtility.SaveAsPrefabAsset(root, path);
        UnityEngine.Object.DestroyImmediate(root);
        return path;
    }

    static void Rod(Slice12Kit.RMB r, Vector3 a, Vector3 b, float th)
    {
        Vector3 d = b - a; float len = d.magnitude; if (len < 1e-4f) return;
        r.Box(Matrix4x4.TRS((a + b) * 0.5f, Quaternion.LookRotation(d / len, Mathf.Abs(d.y / len) > 0.95f ? Vector3.forward : Vector3.up), Vector3.one), V(th, th, len), 0f, 0, 1);
    }

    // ---------- the present ----------
    // 0.9 m wide, 0.7 m to the lid, a big gold bow: about 1.05 m with the bow. Children: Box (paper and ribbon), Lid, Bow, Glow (a gold ring on the ground).
    static int Present()
    {
        int verts = 0;
        var root = new GameObject("Xmas12_Gift");
        const float W = 0.9f, H = 0.64f;
        var box = new Rb();
        box[mRed].Box(V(0, H / 2f, 0), V(W, H, W), 0.035f, 0, 3);
        box[mGold].Box(V(0, H / 2f, 0), V(W * 0.17f, H + 0.012f, W + 0.012f), 0.01f, 0, 2);
        box[mGold].Box(V(0, H / 2f, 0), V(W + 0.012f, H + 0.012f, W * 0.17f), 0.01f, 0, 2);
        // a little cream tag on the south face
        box[mCream].Box(V(0.27f, 0.34f, -W / 2f - 0.012f), V(0.2f, 0.14f, 0.012f), 0.004f, 0, 2);
        box[mGold].Box(V(0.27f, 0.34f, -W / 2f - 0.022f), V(0.215f, 0.155f, 0.006f), 0.003f, 0, 2);
        box[mCream].Box(V(0.27f, 0.34f, -W / 2f - 0.026f), V(0.19f, 0.13f, 0.006f), 0.003f, 0, 2);
        box.Make("Box", root.transform, ref verts);

        var lid = Node(root.transform, "Lid", V(0, H + 0.065f, 0)); lid.gameObject.name = "Lid";
        var lb = new Rb();
        lb[mRed].Box(V(0, 0, 0), V(W + 0.07f, 0.13f, W + 0.07f), 0.035f, 0, 3);
        lb[mGold].Box(V(0, 0, 0), V((W + 0.07f) * 0.17f, 0.142f, W + 0.082f), 0.01f, 0, 2);
        lb[mGold].Box(V(0, 0, 0), V(W + 0.082f, 0.142f, (W + 0.07f) * 0.17f), 0.01f, 0, 2);
        lb.Make("LidMesh", lid, ref verts);

        var bow = Node(root.transform, "Bow", V(0, H + 0.13f, 0));
        var bb = new Rb();
        // two big loops, a knot, two tails
        for (int i = 0; i < 2; i++)
        {
            float s = i == 0 ? -1f : 1f;
            bb[mGold].Ball(V(s * 0.17f, 0.1f, 0), V(0.3f, 0.2f, 0.12f), 14);
            bb[mRed].Ball(V(s * 0.17f, 0.1f, -0.03f), V(0.19f, 0.12f, 0.1f), 12);
        }
        bb[mGold].Ball(V(0, 0.07f, 0), V(0.14f, 0.12f, 0.14f), 12);
        bb[mGold].Box(Matrix4x4.TRS(V(-0.11f, 0.04f, -0.05f), Quaternion.Euler(0, 0, 28f), Vector3.one), V(0.07f, 0.26f, 0.025f), 0.008f, 0, 2);
        bb[mGold].Box(Matrix4x4.TRS(V(0.11f, 0.04f, -0.05f), Quaternion.Euler(0, 0, -28f), Vector3.one), V(0.07f, 0.26f, 0.025f), 0.008f, 0, 2);
        bb.Make("BowMesh", bow, ref verts);

        var glow = Node(root.transform, "Glow", V(0, 0.025f, 0));
        var gb = new Rb();
        gb[mGlow].Lathe(V(0, 0, 0), new[] { V2(0.78f, 0f), V2(0.78f, 0.012f), V2(0.92f, 0.012f), V2(0.92f, 0f) }, 40);
        gb[mGlow].Lathe(V(0, 0, 0), new[] { V2(0.78f, 0.012f), V2(0.92f, 0.012f) }, 40);
        gb.Make("GlowMesh", glow, ref verts);
        Save(root, GiftDir);
        return verts;
    }

    // ---------- the small tree: 1 m square (2 x 2 cells), 1.5 m tall ----------
    static int Tree()
    {
        int verts = 0;
        var root = new GameObject("furn_xmas_tree");
        var t = new Rb();
        t[mPot].Lathe(V(0, 0, 0), new[] { V2(0, 0), V2(0.17f, 0), V2(0.2f, 0.02f), V2(0.24f, 0.26f), V2(0.26f, 0.27f), V2(0.26f, 0.3f), V2(0.2f, 0.3f), V2(0, 0.3f) }, 24);
        t[mGold].Lathe(V(0, 0, 0), new[] { V2(0.255f, 0.255f), V2(0.265f, 0.255f), V2(0.265f, 0.285f), V2(0.255f, 0.285f) }, 24);
        t[mTrunk].Lathe(V(0, 0.28f, 0), new[] { V2(0, 0), V2(0.05f, 0), V2(0.04f, 0.2f), V2(0, 0.2f) }, 10);
        (float y0, float y1, float r)[] tiers = { (0.3f, 0.78f, 0.47f), (0.58f, 1.04f, 0.38f), (0.84f, 1.28f, 0.29f), (1.08f, 1.46f, 0.19f) };
        for (int i = 0; i < tiers.Length; i++)
        {
            var T = tiers[i]; var mat = i % 2 == 0 ? mGreen : mGreenD;
            // a scalloped skirt: the lower rim waves in and out
            var prof = new List<Vector2> { V2(0, T.y0 + 0.02f) };
            int sc = 12;
            for (int k = 0; k < 2; k++) prof.Add(V2(T.r * (0.55f + 0.45f * k), T.y0 + 0.005f + 0.0f));
            prof.Add(V2(T.r, T.y0)); prof.Add(V2(T.r * 0.96f, T.y0 + 0.05f)); prof.Add(V2(T.r * 0.35f, T.y1 - 0.14f)); prof.Add(V2(0.0f, T.y1));
            t[mat].Lathe(V(0, 0, 0), prof.ToArray(), sc * 2);
            t[mGreenL].Lathe(V(0, 0.015f, 0), new[] { V2(T.r * 0.5f, T.y0 + 0.01f), V2(T.r * 0.98f, T.y0 + 0.012f), V2(T.r * 0.9f, T.y0 + 0.07f), V2(T.r * 0.5f, T.y0 + 0.05f) }, 14);
        }
        // star: two squares, one turned 45 degrees, in the xy plane facing south
        for (int i = 0; i < 2; i++)
        {
            float s = 0.085f; var quad = new[] { V2(-s, -s), V2(s, -s), V2(s, s), V2(-s, s) };
            t[mGold].Extrude(Matrix4x4.TRS(V(0, 1.52f, 0), Quaternion.Euler(0, 0, 45f * i), Vector3.one), quad, 0.035f);
        }
        t[mGlow].Ball(V(0, 1.52f, 0), V(0.07f, 0.07f, 0.07f), 8);
        // baubles and lights, deterministic
        Material[] bm = { mRed, mGold, mBlue, mWhite };
        var rnd = new System.Random(1225);
        for (int i = 0; i < 20; i++)
        {
            int ti = i % tiers.Length; var T = tiers[ti];
            float a = (i * 137.5f) * Mathf.Deg2Rad, f = 0.28f + 0.55f * (float)rnd.NextDouble();
            float y = Mathf.Lerp(T.y0 + 0.08f, T.y1 - 0.12f, 1f - f), r = T.r * f * 0.92f + 0.02f;
            t[bm[i % bm.Length]].Ball(V(Mathf.Sin(a) * r, y, Mathf.Cos(a) * r), Vector3.one * 0.075f, 10);
        }
        Material[] bl = { mBulbW, mBulbR, mBulbG, mBulbB };
        for (int i = 0; i < 26; i++)
        {
            int ti = i % tiers.Length; var T = tiers[ti];
            float a = (i * 61f + 20f) * Mathf.Deg2Rad, f = 0.3f + 0.65f * (float)rnd.NextDouble();
            float y = Mathf.Lerp(T.y0 + 0.05f, T.y1 - 0.12f, 1f - f), r = T.r * f * 0.97f + 0.02f;
            t[bl[i % bl.Length]].Ball(V(Mathf.Sin(a) * r, y, Mathf.Cos(a) * r), Vector3.one * 0.035f, 6);
        }
        // two small presents beside the pot
        t[mBlue].Box(V(-0.32f, 0.07f, -0.22f), V(0.14f, 0.14f, 0.14f), 0.01f, 0, 2); t[mGold].Box(V(-0.32f, 0.07f, -0.22f), V(0.03f, 0.15f, 0.15f), 0.003f, 0, 2);
        t[mRed].Box(V(0.33f, 0.05f, -0.26f), V(0.11f, 0.1f, 0.11f), 0.01f, 0, 2); t[mCream].Box(V(0.33f, 0.05f, -0.26f), V(0.025f, 0.11f, 0.115f), 0.003f, 0, 2);
        t.Make("Tree", root.transform, ref verts);
        Save(root, SpecialDir);
        return verts;
    }

    // ---------- the wreath: a wall piece, 1 m wide, its middle 1.7 m up, hanging toward +z ----------
    static int Wreath()
    {
        int verts = 0;
        var root = new GameObject("furn_xmas_wreath");
        var w = new Rb();
        Vector3 c = V(0, 1.7f, 0.2f);
        var circle = new List<Vector2>();
        for (int i = 0; i <= 12; i++) { float a = i * Mathf.PI * 2f / 12f; circle.Add(V2(0.4f + 0.095f * Mathf.Cos(a), 0.095f * Mathf.Sin(a))); }
        w[mGreen].Lathe(Matrix4x4.TRS(c, Quaternion.Euler(90f, 0, 0), Vector3.one), circle.ToArray(), 36);
        var rnd = new System.Random(24);
        for (int i = 0; i < 34; i++)
        {
            float a = i * Mathf.PI * 2f / 34f + (float)rnd.NextDouble() * 0.1f, rr = 0.4f + ((float)rnd.NextDouble() - 0.5f) * 0.12f, off = ((float)rnd.NextDouble() - 0.5f) * 0.12f;
            Material m = i % 3 == 0 ? mGreenL : i % 3 == 1 ? mGreenD : mGreen;
            w[m].Ball(c + V(Mathf.Cos(a) * rr, Mathf.Sin(a) * rr, -0.02f + off), V(0.13f, 0.13f, 0.1f), 8);
        }
        for (int i = 0; i < 9; i++)
        {
            float a = (i * 41f + 8f) * Mathf.Deg2Rad, rr = 0.4f + ((float)rnd.NextDouble() - 0.5f) * 0.1f;
            w[mBerry].Ball(c + V(Mathf.Cos(a) * rr, Mathf.Sin(a) * rr, -0.08f), Vector3.one * 0.045f, 8);
        }
        // the red bow at the bottom: two loops, a knot, two tails
        Vector3 b0 = c + V(0, -0.4f, -0.1f);
        for (int i = 0; i < 2; i++)
        {
            float s = i == 0 ? -1f : 1f;
            w[mRed].Ball(b0 + V(s * 0.1f, 0.02f, 0), V(0.2f, 0.12f, 0.07f), 12);
        }
        w[mRed].Ball(b0, V(0.08f, 0.08f, 0.07f), 10);
        w[mRed].Box(Matrix4x4.TRS(b0 + V(-0.05f, -0.1f, 0), Quaternion.Euler(0, 0, 18f), Vector3.one), V(0.06f, 0.2f, 0.02f), 0.006f, 0, 2);
        w[mRed].Box(Matrix4x4.TRS(b0 + V(0.05f, -0.1f, 0), Quaternion.Euler(0, 0, -18f), Vector3.one), V(0.06f, 0.2f, 0.02f), 0.006f, 0, 2);
        // a gold hook at the top
        w[mGold].Ball(c + V(0, 0.5f, 0.05f), V(0.05f, 0.05f, 0.05f), 8);
        w.Make("Wreath", root.transform, ref verts);
        Save(root, SpecialDir);
        return verts;
    }

    // ---------- the string of lights: a wall piece, 3 m wide (6 cells), three swags between 1.95 and 1.55 m ----------
    static int Lights()
    {
        int verts = 0;
        var root = new GameObject("furn_xmas_lights");
        var l = new Rb();
        const float Z = 0.2f, Top = 1.95f, Sag = 0.4f;
        float[] xs = { -1.45f, -0.483f, 0.483f, 1.45f };
        Material[] bl = { mBulbW, mBulbR, mBulbG, mBulbB };
        int bn = 0;
        for (int s = 0; s < 3; s++)
        {
            float x0 = xs[s], x1 = xs[s + 1];
            Vector3 prev = V(x0, Top, Z);
            for (int k = 1; k <= 14; k++)
            {
                float u = k / 14f;
                Vector3 p = V(Mathf.Lerp(x0, x1, u), Top - Sag * 4f * u * (1f - u), Z - 0.01f * Mathf.Sin(u * Mathf.PI));
                Rod(l[mWire], prev, p, 0.014f);
                prev = p;
            }
            for (int k = 1; k <= 5; k++)
            {
                float u = k / 6f;
                Vector3 p = V(Mathf.Lerp(x0, x1, u), Top - Sag * 4f * u * (1f - u), Z - 0.01f * Mathf.Sin(u * Mathf.PI));
                l[mWire].Box(p + V(0, -0.035f, 0), V(0.03f, 0.04f, 0.03f), 0f, 0, 1);
                l[bl[bn++ % bl.Length]].Ball(p + V(0, -0.1f, -0.005f), V(0.085f, 0.115f, 0.085f), 10);
            }
        }
        foreach (float x in xs) l[mGold].Ball(V(x, Top + 0.01f, Z + 0.03f), Vector3.one * 0.045f, 8);
        l.Make("Lights", root.transform, ref verts);
        Save(root, SpecialDir);
        return verts;
    }
}
