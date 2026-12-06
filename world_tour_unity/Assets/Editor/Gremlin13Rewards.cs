// Stage 13 GREMSET round 2 (GREMLOOK): the eight boss trophies (home furniture), the amp prop, and the shots 13_trophies and 13_stickers.
//   Gremlin13Rewards.Build   trophies + amp (idempotent)
//   Gremlin13Rewards.Shots   Build, then 13_trophies, 13_trophies_close
// Trophies: Assets/World/Art13/Rewards/Resources/HomeSpecial/furn_trophy_<venue>.prefab, one 0.5 m cell, floor, faces south (-z) like furn_tree_topper, under 3k vertices.
// Own geometry (the Gremlin13Concepts kit); the plaque texture is a small PNG with the boss name set in Lilita One (OFL, already in the project).
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using C = Gremlin13Concepts;
using Part = Gremlin13Concepts.Part;

public static class Gremlin13Rewards
{
    public const string Root = "Assets/World/Art13/Rewards", MatDir = Root + "/Materials", MeshDir = Root + "/Meshes", TexDir = Root + "/Textures", PrefabDir = Root + "/Resources/HomeSpecial";
    public static readonly Dictionary<string, int> Verts = new Dictionary<string, int>();
    static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }
    static Quaternion Q(float x, float y, float z) { return Quaternion.Euler(x, y, z); }
    static Vector2 V2(float a, float b) { return new Vector2(a, b); }

    public static void Build() { Gremlin13Builder.Run("RewardsBuild", () => { DoBuild(); }); }
    public static void All() { Gremlin13Builder.Run("RewardsAll", () => { Gremlin13Builder.Build(); DoBuild(); Gremlin13Shots.All(); DoShots(); }); }
    public static void Shots() { Gremlin13Builder.Run("RewardsShots", () => { DoBuild(); DoShots(); }); }

    static void DoBuild()
    {
        Verts.Clear();
        C.Folder(MatDir); C.Folder(MeshDir); C.Folder(PrefabDir);
        C.MatDir = MatDir; C.MeshDir = MeshDir; C.MatPrefix = "g13r_";
        C.SharedMats();
        StickerImport();
        foreach (var v in Gremlin13Builder.Venues) Trophy(v);
        C.MatDir = Gremlin13Builder.MatDir; C.MeshDir = Gremlin13Builder.MeshDir; C.MatPrefix = "g13_";
        Amp();
        AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
        var sb = new System.Text.StringBuilder("WT_GREM13_REWARDS");
        foreach (var kv in Verts) sb.Append(' ').Append(kv.Key).Append('=').Append(kv.Value);
        Debug.Log(sb.ToString());
    }

    // the boss stickers (made by Tools~/boss_stickers.py) take the import settings of their neighbour xmas_star (sprite, 200 px per unit, clamp, no mips)
    public const string StickerDir = "Assets/Art/Sprites/stickers";
    static void StickerImport()
    {
        var src = AssetImporter.GetAtPath(StickerDir + "/xmas_star.png") as TextureImporter;
        if (src == null) { Debug.LogWarning("GREM13 rewards: no xmas_star importer"); return; }
        var ts = new TextureImporterSettings(); src.ReadTextureSettings(ts);
        var plat = src.GetPlatformTextureSettings("WebGL");
        foreach (var v in Gremlin13Builder.Venues)
        {   // the plaque texture: no streaming mips (a still would catch the lowest mip), keep the rest
            var pi = AssetImporter.GetAtPath(TexDir + "/trophy_plaque_" + v + ".png") as TextureImporter;
            if (pi != null && (pi.streamingMipmaps || pi.textureCompression == TextureImporterCompression.Uncompressed)) { pi.streamingMipmaps = false; pi.textureCompression = TextureImporterCompression.Compressed; pi.SaveAndReimport(); }
            else if (pi != null && pi.streamingMipmaps) { pi.streamingMipmaps = false; pi.SaveAndReimport(); }
        }
        foreach (var v in Gremlin13Builder.Venues)
            foreach (var suffix in new[] { "", "_sm" })
            {
                string path = StickerDir + "/boss_" + v + suffix + ".png";
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                var imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (imp == null) { Debug.LogWarning("GREM13 rewards: missing " + path); continue; }
                imp.SetTextureSettings(ts); imp.textureType = TextureImporterType.Sprite; imp.spriteImportMode = SpriteImportMode.Single;
                imp.spritePixelsPerUnit = src.spritePixelsPerUnit; imp.spritePivot = new Vector2(0.5f, 0.5f); imp.mipmapEnabled = false;
                imp.filterMode = src.filterMode; imp.wrapMode = src.wrapMode; imp.maxTextureSize = src.maxTextureSize; imp.textureCompression = src.textureCompression; imp.alphaIsTransparency = true;
                if (plat.overridden) imp.SetPlatformTextureSettings(plat);
                imp.SaveAndReimport();
            }
    }

    // ================================================================ shared bits
    static void Face(Part p, Vector3 c, float sep, float r, Vector3? look = null)
    {
        Vector3 l = look ?? Vector3.zero;
        for (int s = -1; s <= 1; s += 2)
        {
            p.B(C.mWhite).Super(c + V(s * sep, 0, 0), V(r, r * 1.12f, r * 0.55f), 1f, 14, 10);
            p.B(C.mPupil).Super(c + V(s * sep + l.x * r, l.y * r, r * 0.42f), V(r * 0.52f, r * 0.62f, r * 0.3f), 1f, 10, 8);
        }
    }
    static void Smile(Part p, Material dark, Vector3 c, float w, float h, float z)
    {
        var pts = new Vector3[9]; for (int i = 0; i < 9; i++) { float x = Mathf.Lerp(-w, w, i / 8f); pts[i] = c + V(x, -h * (1f - (x / w) * (x / w)), z); }
        p.B(dark).Tube(pts, 0.007f, 0.007f, 5, 14);
    }
    static void Cheeks(Part p, Vector3 c, float sep, float r)
    {
        for (int s = -1; s <= 1; s += 2) p.B(C.mCheek).Super(c + V(s * sep, 0, 0), V(r, r * 0.7f, r * 0.3f), 1f, 8, 6);
    }

    // a plaque slab with the name texture on its front (+z), uvs 0..1
    static GameObject Plaque(string venue, Transform parent, Vector3 at, float rotX, Vector2 size)
    {
        string name = "furn_trophy_" + venue + "_plaque";
        float hw = size.x / 2f, hh = size.y / 2f, d = 0.012f;
        var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
        void Quad(Vector3 a, Vector3 b, Vector3 c2, Vector3 e, Vector3 nn, bool tex)
        {   // a bottom-left, b bottom-right, c2 top-right, e top-left, seen from outside
            int b0 = v.Count; v.Add(a); v.Add(b); v.Add(c2); v.Add(e); for (int i = 0; i < 4; i++) n.Add(nn);
            uv.Add(tex ? V2(1, 0) : V2(0.02f, 0.02f)); uv.Add(tex ? V2(0, 0) : V2(0.02f, 0.02f)); uv.Add(tex ? V2(0, 1) : V2(0.02f, 0.02f)); uv.Add(tex ? V2(1, 1) : V2(0.02f, 0.02f));   // seen from +z, +x is on the left
            t.Add(b0); t.Add(b0 + 1); t.Add(b0 + 2); t.Add(b0); t.Add(b0 + 2); t.Add(b0 + 3);   // clockwise seen from outside (Unity is left-handed)
        }
        Quad(V(-hw, -hh, d), V(hw, -hh, d), V(hw, hh, d), V(-hw, hh, d), V(0, 0, 1), true);
        Quad(V(hw, -hh, -d), V(-hw, -hh, -d), V(-hw, hh, -d), V(hw, hh, -d), V(0, 0, -1), false);
        Quad(V(-hw, hh, d), V(hw, hh, d), V(hw, hh, -d), V(-hw, hh, -d), V(0, 1, 0), false);
        Quad(V(-hw, -hh, -d), V(hw, -hh, -d), V(hw, -hh, d), V(-hw, -hh, d), V(0, -1, 0), false);
        Quad(V(-hw, -hh, -d), V(-hw, -hh, d), V(-hw, hh, d), V(-hw, hh, -d), V(-1, 0, 0), false);
        Quad(V(hw, -hh, d), V(hw, -hh, -d), V(hw, hh, -d), V(hw, hh, d), V(1, 0, 0), false);
        var mesh = new Mesh { name = name }; mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetUVs(0, uv); mesh.SetTriangles(t, 0); mesh.RecalculateBounds();
        string path = MeshDir + "/" + name + ".asset";
        var old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (old != null) { EditorUtility.CopySerialized(mesh, old); mesh = old; EditorUtility.SetDirty(old); } else AssetDatabase.CreateAsset(mesh, path);
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + "/trophy_plaque_" + venue + ".png");
        var m = C.NewMat("plaque_" + venue, "Universal Render Pipeline/Lit");
        m.SetColor("_BaseColor", Color.white); m.SetFloat("_Smoothness", 0.25f); m.SetFloat("_Metallic", 0f);
        if (tex != null) m.SetTexture("_BaseMap", tex); EditorUtility.SetDirty(m);
        var go = new GameObject("Plaque"); go.transform.SetParent(parent, false); go.transform.localPosition = at; go.transform.localRotation = Q(rotX, 0, 0);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        // the slab's side faces use the rim of the texture, which is the plate's gold border
        var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = m; mr.shadowCastingMode = ShadowCastingMode.On;
        Verts[name] = v.Count;
        return go;
    }

    static void Trophy(string venue)
    {
        var wood = C.Lit("wood", "#6b4630", 0.35f); var goldB = C.Lit("gold_base", "#e8b230", 0.55f, 0.35f);
        var root = new GameObject("furn_trophy_" + venue);
        var fig = new GameObject("Statue").transform; fig.SetParent(root.transform, false); fig.localRotation = Q(0, 180, 0); fig.localPosition = V(0, 0, 0.025f);   // built facing +z, shown facing south
        var basePart = new Part();
        basePart.B(wood).Super(V(0, 0.05f, 0), V(0.19f, 0.05f, 0.19f), 0.28f, 16, 8);
        basePart.B(goldB).Super(V(0, 0.108f, 0), V(0.16f, 0.014f, 0.16f), 0.3f, 16, 4);
        C.MeshDir = MeshDir;
        var bg = C.Make("furn_trophy_" + venue + "_base", basePart, fig);
        var fp = new Part();
        Figure(venue, fp);
        var fg = C.Make("furn_trophy_" + venue + "_figure", fp, fig);
        Plaque(venue, fig, V(0, 0.052f, 0.236f), -8f, V2(0.25f, 0.07f));
        int total = 0; foreach (var mf in root.GetComponentsInChildren<MeshFilter>()) total += mf.sharedMesh.vertexCount;
        Verts["furn_trophy_" + venue] = total;
        PrefabUtility.SaveAsPrefabAsset(root, PrefabDir + "/furn_trophy_" + venue + ".prefab");
        UnityEngine.Object.DestroyImmediate(root);
    }

    // ================================================================ the eight figures, each about 0.45 m tall, standing on the base (y 0.12)
    static void Figure(string venue, Part p)
    {
        p.Base = Matrix4x4.Translate(V(0, 0.12f, 0)); p.Root = p.Base;
        switch (venue)
        {
            case "coffee": Coffee(p); break; case "records": Records(p); break; case "rec": Rec(p); break; case "rooftop": Rooftop(p); break;
            case "club": Club(p); break; case "theater": Theater(p); break; case "arena": Arena(p); break; case "festival": Festival(p); break;
        }
    }
    static void Coffee(Part p)
    {
        var core = C.Lit("T_core", "#3a2a20", 0.3f); var wireM = C.Lit("T_wire", "#2f6b3a", 0.4f); var cream = C.Lit("T_cup", "#f1e6d2", 0.5f); var dk = C.Lit("T_mouth", "#6a1230", 0.4f);
        var bw = C.Lit("T_bulb_w", "#ffe9a8", 0.8f, 0, "#ffcf5a"); var bo = C.Lit("T_bulb_o", "#ffb066", 0.8f, 0, "#ff8a2a"); var bp = C.Lit("T_bulb_p", "#ff8fb0", 0.8f, 0, "#ff4f8a");
        Vector3 cc = V(0, 0.32f, 0); float R = 0.16f;
        p.B(core).Super(cc, V(R, R * 0.96f, R * 0.9f), 1f, 20, 14);
        for (int i = 0; i < 5; i++)
        {
            var rot = Q(360f * C.H01(i, 21), 360f * C.H01(i, 22), 360f * C.H01(i, 23)); var pts = new Vector3[24];
            for (int k = 0; k < 24; k++) { float a = k / 23f * Mathf.PI * 2f * 1.03f; pts[k] = cc + rot * V(Mathf.Cos(a) * R * 1.04f, 0.02f * Mathf.Sin(a * 2f + i), Mathf.Sin(a) * R * 1.04f); }
            p.B(wireM).Tube(pts, 0.007f, 0.007f, 5);
        }
        var bm = new[] { bw, bo, bp };
        for (int i = 0; i < 7; i++)
        {
            float a = i / 7f * Mathf.PI * 2f + 0.3f; Vector3 q = cc + V(Mathf.Cos(a) * R * 1.08f, Mathf.Sin(a) * R * 1.05f * 0.9f, Mathf.Sin(a * 0.5f) * 0.02f);
            if (q.z > 0.05f && Mathf.Abs(q.y - cc.y) < 0.06f) q += V(0, 0.07f, 0);
            p.B(bm[i % 3]).Super(q, V(0.026f, 0.03f, 0.026f), 1f, 9, 6); p.B(C.mGold).Super(q + (q - cc).normalized * 0.026f, V(0.011f, 0.008f, 0.011f), 0.6f, 6, 3);
        }
        for (int s = -1; s <= 1; s += 2) { p.SetRoot(V(s * 0.09f, 0.12f, 0.03f), Quaternion.identity); p.B(cream).Lathe(new[] { V2(0.04f, 0.1f), V2(0.055f, 0.1f), V2(0.05f, 0.05f), V2(0.04f, 0.0f), V2(0f, 0f) }, 12); p.ClearRoot(); }
        Face(p, cc + V(0, 0.045f, R * 0.83f), 0.06f, 0.036f);
        p.B(dk).Super(cc + V(0, -0.055f, R * 0.86f), V(0.07f, 0.04f, 0.015f), 0.8f, 14, 8);
        p.B(C.mTongue).Super(cc + V(0.012f, -0.075f, R * 0.87f), V(0.03f, 0.016f, 0.01f), 1f, 8, 6);
        Cheeks(p, cc + V(0, -0.02f, R * 0.84f), 0.12f, 0.018f);
    }
    static void Records(Part p)
    {
        var vinyl = C.Lit("S_vinyl", "#15151b", 0.55f); var groove = C.Lit("S_groove", "#383846", 0.6f); var scratch = C.Lit("S_scratch", "#f6f1de", 0.4f); var label = C.Lit("S_label", "#ff8a2a", 0.4f);
        var sneaker = C.Lit("S_shoe", "#e04a4a", 0.35f); var silver = C.Lit("S_silver", "#c9ccd6", 0.7f, 0.4f);
        Vector3 dc = V(0, 0.3f, 0);
        p.SetRoot(dc, Q(90, 0, 0));
        p.B(vinyl).Lathe(new[] { V2(0.0f, 0.012f), V2(0.19f, 0.012f), V2(0.2f, 0.008f), V2(0.2f, -0.008f), V2(0.19f, -0.012f), V2(0f, -0.012f) }, 40);
        foreach (float r in new[] { 0.12f, 0.15f, 0.175f }) p.B(groove).Tube(C.Circle(r, 36, 0.0135f), 0.003f, 0.003f, 4);
        p.B(scratch).Tube(new[] { V(0.07f, 0.0145f, 0.14f), V(0.11f, 0.0145f, 0.1f), V(0.08f, 0.0145f, 0.075f), V(0.13f, 0.0145f, 0.04f) }, 0.007f, 0.007f, 5);
        p.ClearRoot();
        p.B(label).At(dc + V(0, 0, 0.013f), Q(90, 0, 0)).Super(Vector3.zero, V(0.085f, 0.008f, 0.085f), 1f, 22, 5);
        Face(p, dc + V(0, 0.018f, 0.016f), 0.03f, 0.02f);
        Smile(p, C.mBlack, dc + V(0, -0.025f, 0.018f), 0.03f, 0.016f, 0f);
        Cheeks(p, dc + V(0, -0.01f, 0.017f), 0.055f, 0.01f);
        p.B(silver).Tube(new[] { V(0.2f, 0.1f, -0.04f), V(0.22f, 0.35f, -0.04f), V(0.19f, 0.5f, -0.03f), V(0.1f, 0.54f, 0f) }, 0.011f, 0.009f, 6, 16);
        p.B(silver).Super(V(0.21f, 0.1f, -0.04f), V(0.032f, 0.02f, 0.032f), 0.7f, 10, 6);
        for (int s = -1; s <= 1; s += 2)
        {
            p.B(C.mWhite).Tube(new[] { V(s * 0.07f, 0.12f, 0), V(s * 0.07f, 0.05f, 0.01f) }, 0.02f, 0.02f, 7, 2);
            p.B(sneaker).Super(V(s * 0.07f, 0.02f, 0.03f), V(0.045f, 0.027f, 0.07f), 0.8f, 12, 8);
        }
    }
    static void Rec(Part p)
    {
        var box = C.Lit("W_box", "#4b4b5e", 0.3f); var cone = C.Lit("W_cone", "#f4ecd8", 0.35f); var dk = C.Lit("W_mouth", "#2a1018", 0.4f);
        p.B(box).Super(V(0, 0.07f, 0), V(0.14f, 0.07f, 0.09f), 0.3f, 18, 10);     // bottom
        p.B(box).Super(V(0, 0.21f, 0), V(0.155f, 0.075f, 0.1f), 0.3f, 18, 10);      // middle, the mouth
        p.B(box).Super(V(0, 0.34f, 0), V(0.13f, 0.055f, 0.085f), 0.3f, 18, 10);     // top, the eyes
        for (int s = -1; s <= 1; s += 2)
        {
            p.SetRoot(V(s * 0.07f, 0.07f, 0.088f), Q(90, 0, 0));
            p.B(cone).Lathe(new[] { V2(0.0f, -0.012f), V2(0.045f, -0.008f), V2(0.055f, 0.0f), V2(0.05f, 0.006f) }, 16);
            p.B(C.mCheek).At(V(0, -0.012f, 0)).Super(Vector3.zero, V(0.02f, 0.012f, 0.02f), 1f, 10, 6);
            p.ClearRoot();
        }
        p.B(dk).Super(V(0, 0.21f, 0.092f), V(0.1f, 0.05f, 0.02f), 0.8f, 20, 10);
        p.B(C.mTongue).Super(V(0.015f, 0.188f, 0.108f), V(0.04f, 0.02f, 0.012f), 1f, 10, 6);
        Face(p, V(0, 0.345f, 0.082f), 0.05f, 0.03f);
        for (int s = -1; s <= 1; s += 2)
        {   // rabbit-ear antennae with a ball on the end
            p.B(C.mBlack).Tube(new[] { V(s * 0.06f, 0.39f, 0f), V(s * 0.09f, 0.45f, 0f), V(s * 0.12f, 0.5f, 0f) }, 0.005f, 0.005f, 5, 6);
            p.B(C.mWhite).Super(V(s * 0.123f, 0.508f, 0f), V(0.016f, 0.016f, 0.016f), 1f, 8, 6);
        }
        Cheeks(p, V(0, 0.225f, 0.098f), 0.13f, 0.014f);
        for (int s = -1; s <= 1; s += 2)
        {
            p.B(C.mBlack).Tube(new[] { V(s * 0.15f, 0.22f, 0.0f), V(s * 0.2f, 0.25f, 0.0f), V(s * 0.22f, 0.3f, 0.02f) }, 0.007f, 0.007f, 5, 8);
            p.B(C.mWhite).Super(V(s * 0.225f, 0.31f, 0.02f), V(0.022f, 0.022f, 0.022f), 1f, 8, 6);
        }
    }
    static void Rooftop(Part p)
    {
        var can = C.Lit("L_can", "#3a3a4c", 0.35f); var rim = C.Lit("L_rim", "#ffe34d", 0.4f, 0, "#f5c800"); var door = C.Lit("L_door", "#ff4fa8", 0.35f); var leg = C.Lit("L_leg", "#6b6b80", 0.5f, 0.3f);
        Vector3 cc = V(0, 0.33f, 0);
        p.B(leg).Tube(new[] { V(0, 0.2f, 0), V(0, 0.08f, 0) }, 0.015f, 0.015f, 7, 2);
        p.B(leg).Tube(new[] { V(-0.12f, 0.0f, 0.02f), V(0, 0.1f, 0), V(0.12f, 0.0f, 0.02f) }, 0.015f, 0.015f, 7, 8);
        p.B(leg).Tube(new[] { V(0, 0.08f, 0), V(0, 0.0f, -0.12f) }, 0.014f, 0.014f, 7, 2);
        p.B(can).Super(cc, V(0.17f, 0.17f, 0.12f), 0.4f, 22, 14);
        p.B(rim).Super(cc + V(0, 0, 0.1f), V(0.14f, 0.14f, 0.03f), 1f, 20, 10);
        p.B(C.mWhite).Super(cc + V(0, 0, 0.115f), V(0.11f, 0.11f, 0.03f), 1f, 20, 10);
        p.B(C.mPupil).Super(cc + V(0.01f, -0.005f, 0.14f), V(0.05f, 0.058f, 0.02f), 1f, 12, 8);
        p.B(C.mWhite).Super(cc + V(0.03f, 0.02f, 0.158f), V(0.014f, 0.016f, 0.008f), 1f, 6, 5);
        p.B(door).Super(cc + V(0, 0.145f, 0.075f), V(0.15f, 0.022f, 0.06f), 0.4f, 14, 8);
        p.B(door).Super(cc + V(0, -0.145f, 0.075f), V(0.15f, 0.022f, 0.06f), 0.4f, 14, 8);
        Smile(p, C.mBlack, cc + V(0, -0.185f, 0.08f) , 0.04f, 0.015f, 0.0f);
        for (int s = -1; s <= 1; s += 2) p.B(leg).Tube(new[] { V(s * 0.165f, 0.33f, 0), V(s * 0.19f, 0.33f, 0) }, 0.014f, 0.014f, 6, 2);
    }
    static void Club(Part p)
    {
        var tolex = C.Lit("F_tolex", "#2a2a35", 0.3f); var cloth = C.Static("F_cloth", C.Hex("#d9a441"), 3f, 22f, 0.3f); var cone = C.Lit("F_cone", "#f4ecd8", 0.35f); var cap = C.Lit("F_cap", "#ff8fb0", 0.4f);
        var hot = C.Lit("F_sq_pink", "#ff4fa8", 0.2f, 0, "#ff2f95"); var cyan = C.Lit("F_sq_cyan", "#4be3ff", 0.2f, 0, "#20c8ee"); var yel = C.Lit("F_sq_yel", "#ffe34d", 0.2f, 0, "#f5c800");
        p.B(tolex).Super(V(0, 0.25f, 0), V(0.17f, 0.2f, 0.11f), 0.28f, 22, 14);
        p.B(tolex).Super(V(0, 0.47f, 0), V(0.05f, 0.025f, 0.03f), 0.3f, 12, 6);
        p.B(cloth).Super(V(0, 0.17f, 0.095f), V(0.145f, 0.1f, 0.03f), 0.3f, 18, 10);
        p.B(C.mBlack).Super(V(0, 0.385f, 0.085f), V(0.15f, 0.02f, 0.03f), 0.3f, 16, 6);
        for (int i = 0; i < 5; i++) p.B(C.mGold).Super(V(-0.1f + i * 0.05f, 0.4f, 0.09f), V(0.013f, 0.01f, 0.013f), 0.5f, 8, 5);
        Face(p, V(0, 0.31f, 0.105f), 0.055f, 0.035f);
        for (int s = -1; s <= 1; s += 2)
        {
            p.SetRoot(V(s * 0.085f, 0.17f, 0.12f), Q(90, 0, 0));
            p.B(cone).Lathe(new[] { V2(0.01f, -0.02f), V2(0.04f, -0.015f), V2(0.055f, -0.005f), V2(0.065f, 0.008f) }, 18);
            p.B(cap).At(V(0, -0.02f, 0)).Super(Vector3.zero, V(0.025f, 0.014f, 0.025f), 1f, 10, 6);
            p.ClearRoot();
        }
        Smile(p, C.mBlack, V(0, 0.26f, 0.115f), 0.055f, 0.03f, 0f);
        var sq = new[] { hot, cyan, yel };
        for (int k = 0; k < 3; k++) for (int s = -1; s <= 1; s += 2)
        {
            var pts = new Vector3[14]; for (int i = 0; i < 14; i++) { float t = i / 13f; pts[i] = V(s * (0.19f + t * 0.045f), 0.3f + k * 0.07f + 0.018f * (0.2f + t) * Mathf.Sin(t * 14f + k + s), 0.02f); }
            p.B(sq[(k + (s > 0 ? 1 : 0)) % 3]).Tube(pts, 0.009f, 0.007f, 5);
        }
        for (int s = -1; s <= 1; s += 2) p.B(C.mBlack).Super(V(s * 0.1f, 0.025f, 0.03f), V(0.055f, 0.03f, 0.08f), 0.8f, 12, 8);
    }
    static void Theater(Part p)
    {
        var red = C.Lit("C_red", "#c4202e", 0.4f); var dk = C.Lit("C_dark", "#8a1420", 0.35f); var rod = C.Lit("C_rod", "#3a1018", 0.4f); var glove = C.Lit("C_glove", "#f7f1e2", 0.3f);
        p.B(red).Lathe(new[] { V2(0.0f, 0.4f), V2(0.07f, 0.395f), V2(0.1f, 0.3f), V2(0.14f, 0.15f), V2(0.18f, 0.01f), V2(0f, 0.0f) }, 22, (ph, y) => 1f + 0.06f * Mathf.Sin(ph * 6f));
        p.B(dk).Super(V(0, 0.28f, 0.075f), V(0.085f, 0.04f, 0.035f), 0.3f, 14, 8);   // the veil flap
        Face(p, V(0, 0.335f, 0.05f), 0.04f, 0.028f, V(0, 0.4f, 0));
        Smile(p, C.mCheek, V(0, 0.285f, 0.112f), 0.025f, 0.01f, 0f);
        p.B(rod).Super(V(0, 0.43f, 0), V(0.11f, 0.03f, 0.075f), 0.3f, 16, 8);          // the rod worn as a hat
        p.B(rod).Super(V(0, 0.46f, 0), V(0.06f, 0.025f, 0.05f), 0.4f, 12, 6);
        p.B(C.mGold).Super(V(0.125f, 0.435f, 0), V(0.012f, 0.012f, 0.012f), 1f, 8, 5);
        p.B(red).Tube(new[] { V(0.1f, 0.2f, 0.03f), V(0.15f, 0.26f, 0.05f), V(0.16f, 0.32f, 0.05f) }, 0.016f, 0.014f, 6, 8);
        p.B(glove).Super(V(0.165f, 0.34f, 0.05f), V(0.03f, 0.034f, 0.026f), 1f, 10, 8);
        p.B(C.mBlack).Super(V(-0.05f, 0.012f, 0.1f), V(0.045f, 0.014f, 0.05f), 0.8f, 10, 6); p.B(C.mBlack).Super(V(0.05f, 0.012f, 0.1f), V(0.045f, 0.014f, 0.05f), 0.8f, 10, 6);
    }
    static void Arena(Part p)
    {
        var bezel = C.Lit("J_bezel", "#2a2a35", 0.3f); var scr = C.Lit("J_screen", "#1b1b26", 0.2f); var foam = C.Lit("J_foam", "#ff8a2a", 0.3f); var yel = C.Lit("J_pix", "#ffe34d", 0.2f, 0, "#f5c800"); var gr = C.Lit("J_pixg", "#7cf08a", 0.2f, 0, "#3ad060");
        var bars = new[] { C.Lit("J_b1", "#ff4fa8", 0.3f), C.Lit("J_b2", "#ffe34d", 0.3f), C.Lit("J_b3", "#4be3ff", 0.3f), C.Lit("J_b4", "#7cf08a", 0.3f), C.Lit("J_b5", "#a78bfa", 0.3f), C.Lit("J_b6", "#ff8a2a", 0.3f) };
        p.B(bezel).Super(V(0, 0.32f, 0), V(0.18f, 0.13f, 0.035f), 0.25f, 18, 10);
        p.B(scr).Super(V(0, 0.31f, 0.026f), V(0.16f, 0.108f, 0.015f), 0.25f, 18, 8);
        for (int i = 0; i < 6; i++) p.B(bars[i]).Super(V(-0.133f + i * 0.0533f, 0.415f, 0.036f), V(0.026f, 0.015f, 0.006f), 0.3f, 8, 5);
        for (int s = -1; s <= 1; s += 2) { p.B(C.mWhite).Super(V(s * 0.062f, 0.35f, 0.04f), V(0.022f, 0.022f, 0.008f), 0.3f, 8, 5); p.B(C.mBlack).Super(V(s * 0.058f, 0.345f, 0.046f), V(0.01f, 0.012f, 0.005f), 0.3f, 8, 5); }
        float[] xs = { -0.085f, -0.062f, -0.04f, -0.015f, 0.015f, 0.04f, 0.062f, 0.085f }; float[] ys = { 0.3f, 0.278f, 0.264f, 0.258f, 0.258f, 0.264f, 0.278f, 0.3f };
        for (int i = 0; i < 8; i++) p.B(i % 2 == 0 ? yel : gr).Super(V(xs[i], ys[i], 0.04f), V(0.011f, 0.011f, 0.006f), 0.3f, 8, 5);
        p.B(bezel).Super(V(0, 0.15f, 0), V(0.07f, 0.05f, 0.03f), 0.3f, 14, 8);
        p.B(C.mBlack).Super(V(-0.1f, 0.03f, 0), V(0.04f, 0.03f, 0.04f), 0.5f, 10, 6); p.B(C.mBlack).Super(V(0.1f, 0.03f, 0), V(0.04f, 0.03f, 0.04f), 0.5f, 10, 6);
        p.B(foam).Super(V(0.2f, 0.22f, 0.02f), V(0.025f, 0.08f, 0.025f), 0.5f, 10, 8); p.B(foam).Super(V(0.2f, 0.32f, 0.02f), V(0.013f, 0.05f, 0.013f), 0.5f, 8, 6);
    }
    static void Festival(Part p)
    {
        var pk = C.Lit("B_pink", "#ff4fa8", 0.35f); var wh = C.Lit("B_white", "#f8f4f0", 0.35f); var base_ = C.Lit("B_base", "#3a3a4c", 0.35f);
        var bm = new[] { C.Lit("B_f1", "#ff4fa8", 0.4f), C.Lit("B_f2", "#ffe34d", 0.4f), C.Lit("B_f3", "#4be3ff", 0.4f), C.Lit("B_f4", "#7cf08a", 0.4f), C.Lit("B_f5", "#ff8a2a", 0.4f) };
        for (int i = 0; i < 6; i++) p.B(i % 2 == 0 ? pk : wh).Lathe(new[] { V2(0f, 0.02f + (i + 1) * 0.045f), V2(0.07f, 0.02f + (i + 1) * 0.045f), V2(0.07f, 0.02f + i * 0.045f), V2(0f, 0.02f + i * 0.045f) }, 18);
        p.B(base_).Super(V(0, 0.015f, 0), V(0.1f, 0.015f, 0.09f), 0.3f, 14, 6);
        p.B(pk).Lathe(new[] { V2(0f, 0.43f), V2(0.012f, 0.4f), V2(0.14f, 0.3f), V2(0.14f, 0.285f), V2(0f, 0.285f) }, 22, (ph, y) => 1f + 0.05f * Mathf.Sin(ph * 6f));
        p.B(wh).Tube(new[] { V(0, 0.44f, 0), V(0, 0.5f, 0) }, 0.004f, 0.004f, 5, 2);
        Face(p, V(0, 0.2f, 0.066f), 0.03f, 0.024f);
        Smile(p, C.mBlack, V(0, 0.155f, 0.07f), 0.026f, 0.016f, 0f);
        Cheeks(p, V(0, 0.17f, 0.068f), 0.05f, 0.011f);
        var line = new[] { V(-0.2f, 0.34f, 0.0f), V(-0.1f, 0.3f, 0.03f), V(0.0f, 0.33f, 0.06f), V(0.1f, 0.3f, 0.03f), V(0.2f, 0.34f, 0.0f) };
        p.B(C.mBlack).Tube(line, 0.003f, 0.003f, 4, 12);
        var cm = C.Catmull(line, 41);
        for (int i = 0; i < 5; i++)
        {
            Vector3 a = cm[4 + i * 8];
            p.SetRoot(a + V(0, -0.002f, 0), Q(0, 0, 0));
            p.B(bm[i]).Super(V(0, -0.025f, 0), V(0.02f, 0.03f, 0.004f), 1f, 3, 2, null, q => new Vector3(q.x * (0.3f + 0.7f * (q.y * 0.5f + 0.5f)), q.y, q.z));
            p.ClearRoot();
        }
    }

    // ================================================================ the amp prop a boss hides behind (about 1.2 m, no collider, the Fiend's amp style, no face)
    static void Amp()
    {
        var tolex = C.Lit("F_tolex", "#2a2a35", 0.3f); var cloth = C.Static("F_cloth", C.Hex("#d9a441"), 3f, 22f, 0.3f); var rib = C.Lit("F_rib", "#6b4a1c", 0.3f);
        var cone = C.Lit("F_cone", "#f4ecd8", 0.35f); var foam = C.Lit("F_foam", "#c98a3a", 0.3f); var cap = C.Lit("F_cap", "#ff8fb0", 0.4f);
        var p = new Part();
        p.B(tolex).Super(V(0, 0.6f, 0), V(0.52f, 0.56f, 0.28f), 0.28f, 24, 16);
        p.B(cloth).Super(V(0, 0.5f, 0.23f), V(0.43f, 0.42f, 0.07f), 0.3f, 22, 14);
        for (int i = 0; i < 10; i++) p.B(rib).Super(V(0, 0.16f + i * 0.075f, 0.295f), V(0.41f, 0.01f, 0.01f), 0.5f, 8, 5);
        p.B(C.mBlack).Super(V(0, 1.03f, 0.21f), V(0.46f, 0.055f, 0.09f), 0.3f, 18, 8);
        for (int i = 0; i < 5; i++) { p.B(C.mGold).Super(V(-0.3f + i * 0.15f, 1.07f, 0.24f), V(0.04f, 0.028f, 0.04f), 0.35f, 10, 6); p.B(C.mWhite).Super(V(-0.3f + i * 0.15f, 1.095f, 0.265f), V(0.006f, 0.009f, 0.015f), 0.6f, 6, 4); }
        p.B(C.mBlack).Tube(new[] { V(-0.2f, 1.15f, 0.0f), V(-0.2f, 1.3f, 0.0f), V(0.2f, 1.3f, 0.0f), V(0.2f, 1.15f, 0.0f) }, 0.03f, 0.03f, 8, 24);
        p.B(C.mGold).Super(V(0.42f, 0.35f, 0.3f), V(0.07f, 0.07f, 0.02f), 1f, 12, 6);   // a speaker-cone badge, the cheek of the Fiend
        p.SetRoot(V(-0.3f, 0.4f, 0.31f), Q(90, 0, 0));
        p.B(cone).Lathe(new[] { V2(0.01f, -0.05f), V2(0.05f, -0.04f), V2(0.09f, -0.03f), V2(0.12f, -0.015f), V2(0.14f, 0.0f), V2(0.16f, 0.01f) }, 22);
        p.B(foam).Tube(C.Circle(0.17f, 24, 0.008f), 0.02f, 0.02f, 7); p.B(cap).At(V(0, -0.04f, 0)).Super(Vector3.zero, V(0.07f, 0.04f, 0.07f), 1f, 12, 6);
        p.ClearRoot();
        for (int s = -1; s <= 1; s += 2) p.B(C.mBlack).Super(V(s * 0.34f, 0.03f, 0.05f), V(0.12f, 0.035f, 0.17f), 0.8f, 12, 8);
        var go = C.Make("grem13_amp", p);
        Directory.CreateDirectory(Gremlin13Builder.PrefabDir);
        PrefabUtility.SaveAsPrefabAsset(go, Gremlin13Builder.PrefabDir + "/grem13_amp.prefab");
        Verts["grem13_amp"] = C.s_Verts;
        UnityEngine.Object.DestroyImmediate(go);
    }

    // ================================================================ shots
    static GameObject Spawn(string path, Vector3 pos)
    {
        var pf = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        var g = (GameObject)PrefabUtility.InstantiatePrefab(pf); g.transform.position = pos; g.transform.rotation = Q(0, 180, 0); return g;   // trophies face south (-z): turned round for a camera at +z
    }
    static void DoShots()
    {
        C.SharedMats();
        C.Stage(C.Hex("#e7d9cf"), true);
        var cam = V(-0.4f, 1.05f, 6.6f); C.s_CamGo.transform.position = cam; C.s_CamGo.tag = "MainCamera";
        for (int i = 0; i < 8; i++)
        {
            Vector3 at = V(1.75f - i * 0.5f, 0, 0.6f);   // +x is the camera's left
            Spawn(PrefabDir + "/furn_trophy_" + Gremlin13Builder.Venues[i] + ".prefab", at);
        }
        C.PlaceHer(V(-2.9f, 0, 1.0f), -0.6f);
        C.Snap("13_trophies", cam, V(-0.4f, 0.9f, 0f));
        // a close view: two rows of four, no one else
        C.Stage(C.Hex("#e7d9cf"), true);
        C.s_CamGo.tag = "MainCamera";
        for (int i = 0; i < 8; i++)
            Spawn(PrefabDir + "/furn_trophy_" + Gremlin13Builder.Venues[i] + ".prefab", V(0.9f - (i % 4) * 0.6f, 0, 0.5f - (i / 4) * 0.6f));
        // the amp prop with a Fuzzball behind it and her beside it
        C.Stage(C.Hex("#bcc3d6"), true); C.s_CamGo.tag = "MainCamera";
        var ampGo = Spawn(Gremlin13Builder.PrefabDir + "/grem13_amp.prefab", V(0f, 0, 0)); ampGo.transform.rotation = Quaternion.identity;
        var fz = Spawn(Gremlin13Builder.PrefabDir + "/grem13_fuzz_m.prefab", V(0.55f, 0, -0.6f)); fz.transform.rotation = Quaternion.identity;
        var fzl = fz.GetComponent<WorldTour.World.Gremlin13Look>(); fzl.SetColorIndex(2); fzl.Idle();
        C.PlaceHer(V(-2.2f, 0, 0.3f), 1.0f);
        C.Snap("13_amp", V(0f, 1.2f, 6.2f), V(-0.4f, 0.85f, 0f));
        C.Stage(C.Hex("#e7d9cf"), true); C.s_CamGo.tag = "MainCamera";
        for (int i = 0; i < 8; i++)
            Spawn(PrefabDir + "/furn_trophy_" + Gremlin13Builder.Venues[i] + ".prefab", V(0.9f - (i % 4) * 0.6f, 0, 0.5f - (i / 4) * 0.6f));
        var cam2 = V(0f, 1.15f, 3.4f); C.Snap("13_trophies_close", cam2, V(0f, 0.2f, -0.2f));
    }
}
