// PARK39: gives the saved town scenes (Hub12 and its Christmas overlay) the better shapes made by WorldTour.World.Park39.
// Run after the town is built and wired (Town12Builder, Hub12Wiring, Xmas12Builder), and again after any of them is re-run:
//   Unity.exe -batchmode -projectPath world_tour_unity -buildTarget WebGL -executeMethod Park39Dress.BuildAll
// Lightmaps are NOT baked again: pieces added to a lightmapped object read its own lightmap (Lit39.Append).
// It always starts from the builders' own mesh assets (never from its own output), so running it twice changes nothing, and a part
// whose switch in Park39 is off gets the builder's mesh and materials back.
using System;
using System.Collections.Generic;
using System.IO;
using Unity.Collections;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using WorldTour.World.Park39;

public static class Park39Dress
{
    public const string HubPath = "Assets/World/Scenes/Hub12.unity", XmasPath = "Assets/World/Season/Christmas/Hub12_Xmas.unity",
        TownMeshes = "Assets/World/Art12/Town12/Meshes", XmasMeshes = "Assets/World/Season/Christmas/Meshes", OutDir = "Assets/World/Park39/Meshes",
        TexDir = "Assets/World/Park39/Textures", MatDir = "Assets/World/Park39/Materials", TownMats = "Assets/World/Art12/Materials",
        TreeTextures = "Assets/World/Art12/Town12/Textures/t12_tree_", ShadeName = "Park39_shade";

    [MenuItem("WorldTour/PARK39 dress the town")]
    public static void BuildAll()
    {
        try { Run(); }
        catch (Exception e) { Debug.LogError("WT_PARK39_FAIL " + e); if (Application.isBatchMode) EditorApplication.Exit(1); return; }
        if (Application.isBatchMode) EditorApplication.Exit(0);
    }

    public static void Run()
    {
        Directory.CreateDirectory(OutDir); AssetDatabase.Refresh();
        Atlas();
        var used = new HashSet<string>();
        var shared = new Dictionary<string, Mesh>();
        var done = Hub(used, shared);
        if (File.Exists(XmasPath)) Xmas(done, used, shared);
        foreach (string guid in AssetDatabase.FindAssets("t:Mesh", new[] { OutDir }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!used.Contains(path)) AssetDatabase.DeleteAsset(path);
        }
        AssetDatabase.SaveAssets();
    }

    static List<MeshRenderer> Renderers(Scene scene)
    {
        var list = new List<MeshRenderer>();
        foreach (var root in scene.GetRootGameObjects()) list.AddRange(root.GetComponentsInChildren<MeshRenderer>(true));
        return list;
    }

    static bool Lightmapped(MeshRenderer r)
    {
        // a lightmapped mesh needs its second UVs: those objects keep the builder's mesh
        return r.receiveGI == ReceiveGI.Lightmaps && (GameObjectUtility.GetStaticEditorFlags(r.gameObject) & StaticEditorFlags.ContributeGI) != 0;
    }

    static Dictionary<string, Dress39.Result> Hub(HashSet<string> used, Dictionary<string, Mesh> shared)
    {
        var scene = EditorSceneManager.OpenScene(HubPath, OpenSceneMode.Single);
        var all = Renderers(scene);
        var mats = new Dictionary<string, Material>();
        foreach (var r in all) foreach (var m in r.sharedMaterials) if (m != null) mats[m.name] = m;

        var town = new List<(MeshRenderer r, Mesh original, string[] materials)>();
        var ground = new List<Part39>();
        foreach (var r in all)
        {
            var mf = r.GetComponent<MeshFilter>(); if (mf == null) continue;
            var original = AssetDatabase.LoadAssetAtPath<Mesh>(TownMeshes + "/t12_" + r.name + ".asset");
            if (original == null) continue;
            string now = mf.sharedMesh == null ? "" : AssetDatabase.GetAssetPath(mf.sharedMesh);
            if (mf.sharedMesh != original && !now.StartsWith(OutDir)) continue;   // not the builder's object (someone else has changed it)
            var names = new string[r.sharedMaterials.Length];
            for (int i = 0; i < names.Length; i++) names[i] = r.sharedMaterials[i] != null ? r.sharedMaterials[i].name : "";
            // our own paving copies stand for the town's materials
            for (int i = 0; i < names.Length; i++) names[i] = names[i] == "p39_square" ? "t12_cobble" : names[i] == "p39_road" ? "t12_road" : names[i];
            // the one material change PARK39 makes is the orange pots: the object's name says what they were
            if (names.Length == 1 && r.name.EndsWith("_orange")) names[0] = "t12_orange";
            town.Add((r, original, names));
            if (r.name.StartsWith("ParkGround_")) ground.AddRange(Read(original, names));
        }
        if (town.Count < 300 || ground.Count == 0) throw new Exception("this is not the town this was made for: " + town.Count + " builder objects, " + ground.Count + " ground parts");

        foreach (var n in new[] { "t12_cobble", "t12_road" })
            if (!mats.ContainsKey(n)) mats[n] = AssetDatabase.LoadAssetAtPath<Material>(TownMats + "/" + n + ".mat") ?? throw new Exception("no " + n);
        var shadeSpots = new Part39(Shade39.Material);
        var present = new HashSet<string>(); foreach (var t in town) present.Add(t.r.name);
        var folded = Lit39.Folded(present);
        var additions = Lit39.Additions(present);
        // what each folded object holds goes to the object that takes it
        foreach (var t in town)
            if (folded.TryGetValue(t.r.name, out var to))
            {
                var p = Read(t.original, t.materials)[0];
                if (!additions.TryGetValue(to, out var have)) additions[to] = have = new Part39(p.Material);
                have.Add(Plain(p), Vector3.zero, 0f, 1f);
            }

        var done = new Dictionary<string, Dress39.Result>();
        long before = 0, after = 0; int subBefore = 0, subAfter = 0, changed = 0;
        foreach (var (r, original, names) in town)
        {
            var parts = Read(original, names);
            foreach (var p in parts) before += p.Triangles;
            subBefore += names.Length;
            if (IsFoldCandidate(r.name)) { r.enabled = !folded.ContainsKey(r.name); EditorUtility.SetDirty(r); }
            if (Park39.Shade)
                foreach (var p in parts) { Vector3 lo = Vector3.one * 1e9f, hi = -lo; foreach (var v in p.P) { lo = Vector3.Min(lo, v); hi = Vector3.Max(hi, v); } Shade39.Under(shadeSpots, r.name, lo, hi); }

            var res = Lightmapped(r) || folded.ContainsKey(r.name) ? null : Dress39.Dress(r.name, parts, ground);
            // added pieces (same sub-meshes, so no new draws)
            var multi = Lit39.Multi(r.name, parts);
            additions.TryGetValue(r.name, out var add);
            if (!folded.ContainsKey(r.name) && (add != null || multi.Count > 0) && (res == null || res.Shared == null))
            {
                if (res == null) { res = new Dress39.Result(); res.Parts.AddRange(parts); }
                if (add != null) Lit39.Append(res.Parts[0], add);
                foreach (var e in multi) foreach (var p in res.Parts) if (p.Material == e.Material) { Lit39.Append(p, e); break; }
            }
            if (res != null)
                foreach (var p in res.Parts) if (!mats.ContainsKey(p.Material)) { Debug.LogWarning("WT_PARK39 no material " + p.Material + " for " + r.name); res = null; break; }

            string paving = Park39.Paving ? Tex39.Paving(r.name) : null;
            var ms = new Material[names.Length];
            for (int i = 0; i < ms.Length; i++) ms[i] = res != null ? mats[res.Parts[i].Material] : mats.TryGetValue(names[i], out var m) ? m : r.sharedMaterials[i];
            if (paving != null) for (int i = 0; i < ms.Length; i++) ms[i] = Paving(paving, mats[names[i]]);
            if (res == null)
            {
                Put(r, original, null);
                r.sharedMaterials = ms;
                foreach (var p in parts) after += p.Triangles;
                subAfter += names.Length;
                continue;
            }
            done[r.name] = res; changed++;
            var mesh = MeshFor(r.name, res, ms, used, shared);
            Put(r, mesh, res);
            r.sharedMaterials = ms;
            foreach (var p in res.Parts) after += p.Triangles;
            subAfter += ms.Length;
        }
        Ground(scene, shadeSpots, used);
        if (subAfter != subBefore) throw new Exception("sub-mesh count changed: " + subBefore + " -> " + subAfter);
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new Exception("could not save " + HubPath);
        Debug.Log("WT_PARK39_HUB changed=" + changed + " of=" + town.Count + " folded=" + folded.Count + " triangles=" + before + "->" + after + " submeshes=" + subAfter);
        return done;
    }

    static bool IsFoldCandidate(string name)
    {
        foreach (var s in Front39.Shops) foreach (var f in Lit39.FoldSources) if (name == s.Name + "_" + f) return true;
        return false;
    }

    /// <summary>A copy without lightmap coordinates (moved pieces get the taker's).</summary>
    static Part39 Plain(Part39 p) { var c = new Part39(p.Material); c.Add(p, Vector3.zero, 0f, 1f); c.UV2.Clear(); return c; }

    static Texture2D Png(string path, Color32[] px, int size, bool alpha, TextureWrapMode wrap)
    {
        Directory.CreateDirectory(TexDir);
        var t = new Texture2D(size, size, TextureFormat.RGBA32, false); t.SetPixels32(px);
        File.WriteAllBytes(path, t.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(t);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        var ti = (TextureImporter)AssetImporter.GetAtPath(path);
        ti.wrapMode = wrap; ti.mipmapEnabled = true; ti.maxTextureSize = size; ti.alphaIsTransparency = alpha;
        ti.textureCompression = TextureImporterCompression.Compressed; ti.crunchedCompression = !alpha; ti.compressionQuality = 60;
        ti.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static readonly Dictionary<string, Material> s_Paving = new Dictionary<string, Material>();

    static Material Paving(string name, Material from)
    {
        if (s_Paving.TryGetValue(name, out var have) && have != null) return have;
        Directory.CreateDirectory(MatDir); AssetDatabase.Refresh();
        bool square = name == "p39_square";
        var tex = Png(TexDir + "/" + name + ".png", square ? Tex39.Square(512) : Tex39.Road(512), 512, false, TextureWrapMode.Repeat);
        string path = MatDir + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(from); AssetDatabase.CreateAsset(m, path); } else m.CopyPropertiesFromMaterial(from);
        m.name = name; m.shaderKeywords = from.shaderKeywords;
        float metres = square ? Tex39.SquareMetres : Tex39.RoadMetres;
        m.SetTexture("_BaseMap", tex); m.SetTextureScale("_BaseMap", Vector2.one / metres); m.SetTextureOffset("_BaseMap", Vector2.zero); m.SetColor("_BaseColor", Color.white);
        m.SetTexture("_BumpMap", null); m.DisableKeyword("_NORMALMAP"); m.SetTexture("_MetallicGlossMap", null); m.DisableKeyword("_METALLICSPECGLOSSMAP");
        m.SetTexture("_OcclusionMap", null); m.DisableKeyword("_OCCLUSIONMAP"); m.SetFloat("_Smoothness", 0.12f); m.enableInstancing = true;
        EditorUtility.SetDirty(m);
        s_Paving[name] = m;
        return m;
    }

    /// <summary>The tree atlas's crown rows redrawn (every material that uses it follows: winter, fast and fading twins). The bark row is kept, the
    /// normal map and the occlusion of the crown rows are made flat. Switch off: take the three PNGs back from git.</summary>
    static void Atlas()
    {
        if (!Park39.Trees) return;
        Rewrite(TreeTextures + "albedo.png", (px, size) => Tex39.Crowns(px, size));
        Rewrite(TreeTextures + "normal.png", (px, size) => { for (int i = 0; i < size * (size * 3 / 4); i++) px[i] = new Color32(128, 128, 255, 255); });
        Rewrite(TreeTextures + "mask.png", (px, size) => { for (int i = 0; i < size * (size * 3 / 4); i++) px[i].g = 255; });
    }

    static void Rewrite(string path, Action<Color32[], int> draw)
    {
        if (!File.Exists(path)) throw new Exception("no " + path);
        var t = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
        if (!t.LoadImage(File.ReadAllBytes(path)) || t.width != t.height) throw new Exception("not a square picture: " + path);
        var px = t.GetPixels32(); draw(px, t.width); t.SetPixels32(px);
        File.WriteAllBytes(path, t.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(t);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
    }

    /// <summary>The ground shade: one renderer of its own at the scene's root, made again at every run.</summary>
    static void Ground(Scene scene, Part39 spots, HashSet<string> used)
    {
        foreach (var root in scene.GetRootGameObjects()) if (root.name == ShadeName) UnityEngine.Object.DestroyImmediate(root);
        if (!Park39.Shade) return;
        Shade39.Walls(spots);
        Directory.CreateDirectory(MatDir); AssetDatabase.Refresh();
        var tex = Png(TexDir + "/p39_shade.png", Shade39.Texture(64), 64, true, TextureWrapMode.Clamp);
        var shader = Shader.Find("Universal Render Pipeline/Unlit"); if (shader == null) throw new Exception("no unlit shader");
        string path = MatDir + "/p39_shade.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
        m.shader = shader; m.SetTexture("_BaseMap", tex); m.SetColor("_BaseColor", Color.white);
        m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f); m.SetFloat("_ZWrite", 0f);
        m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        m.SetOverrideTag("RenderType", "Transparent"); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.renderQueue = (int)RenderQueue.Transparent - 10;
        EditorUtility.SetDirty(m);
        var go = new GameObject(ShadeName); SceneManager.MoveGameObjectToScene(go, scene);
        var res = new Dress39.Result(); res.Parts.Add(spots);
        go.AddComponent<MeshFilter>().sharedMesh = MeshFor(ShadeName, res, new[] { m }, used, new Dictionary<string, Mesh>());
        var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = m;
        r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off;
        go.AddComponent<WorldTour.World.Graphics.Park39Shade>();
    }

    static void Xmas(Dictionary<string, Dress39.Result> done, HashSet<string> used, Dictionary<string, Mesh> shared)
    {
        var scene = EditorSceneManager.OpenScene(XmasPath, OpenSceneMode.Single);
        int n = 0;
        foreach (var r in Renderers(scene))
        {
            if (!r.name.StartsWith("Fade12_Xmas_")) continue;
            var mf = r.GetComponent<MeshFilter>(); if (mf == null) continue;
            var original = AssetDatabase.LoadAssetAtPath<Mesh>(XmasMeshes + "/xm_" + r.name + ".asset");
            if (original == null) continue;
            string now = mf.sharedMesh == null ? "" : AssetDatabase.GetAssetPath(mf.sharedMesh);
            if (mf.sharedMesh != original && !now.StartsWith(OutDir)) continue;
            string src = "Fade12_" + r.name.Substring("Fade12_Xmas_".Length);
            Dress39.Result snow = null;
            if (r.sharedMaterials.Length == 1 && done.TryGetValue(src, out var d)) snow = Dress39.Snow(src, d, r.sharedMaterials[0].name);
            if (snow == null) { Put(r, original, null); continue; }
            Put(r, MeshFor(r.name, snow, new[] { r.sharedMaterials[0] }, used, shared), snow);
            n++;
        }
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new Exception("could not save " + XmasPath);
        Debug.Log("WT_PARK39_XMAS snow remade=" + n);
    }

    static void Put(MeshRenderer r, Mesh mesh, Dress39.Result res)
    {
        r.GetComponent<MeshFilter>().sharedMesh = mesh;
        var t = r.transform;
        bool placed = res != null && res.Shared != null;
        t.localPosition = placed ? res.At : Vector3.zero;
        t.localRotation = placed ? Quaternion.Euler(0f, res.Yaw, 0f) : Quaternion.identity;
        t.localScale = placed ? Vector3.one * res.Scale : Vector3.one;
        EditorUtility.SetDirty(r);
    }

    static List<Part39> Read(Mesh mesh, string[] materials)
    {
        var list = new List<Part39>();
        using (var data = MeshUtility.AcquireReadOnlyMeshData(mesh))
        {
            var d = data[0];
            var v = new NativeArray<Vector3>(d.vertexCount, Allocator.Temp);
            var n = new NativeArray<Vector3>(d.vertexCount, Allocator.Temp);
            var uv = new NativeArray<Vector2>(d.vertexCount, Allocator.Temp);
            d.GetVertices(v); d.GetNormals(n);
            if (d.HasVertexAttribute(VertexAttribute.TexCoord0)) d.GetUVs(0, uv);
            bool second = d.HasVertexAttribute(VertexAttribute.TexCoord1);
            var uv2 = new NativeArray<Vector2>(d.vertexCount, Allocator.Temp);
            if (second) d.GetUVs(1, uv2);
            if (materials.Length != d.subMeshCount) throw new Exception(mesh.name + ": " + d.subMeshCount + " sub-meshes, " + materials.Length + " materials");
            for (int s = 0; s < d.subMeshCount; s++)
            {
                var idx = new NativeArray<int>(d.GetSubMesh(s).indexCount, Allocator.Temp);
                d.GetIndices(idx, s);
                var part = new Part39(materials[s]);
                var map = new Dictionary<int, int>();
                for (int i = 0; i < idx.Length; i++)
                {
                    int a = idx[i];
                    if (!map.TryGetValue(a, out int k)) { map[a] = k = part.Vert(v[a], n[a], uv[a]); if (second) part.UV2.Add(uv2[a]); }
                    part.T.Add(k);
                }
                list.Add(part);
                idx.Dispose();
            }
            v.Dispose(); n.Dispose(); uv.Dispose(); uv2.Dispose();
        }
        return list;
    }

    /// <summary>One asset per shared shape (every tree of a kind, every lamp ...), one per object otherwise; saved the way the town builder saves its own.</summary>
    static Mesh MeshFor(string name, Dress39.Result res, Material[] mats, HashSet<string> used, Dictionary<string, Mesh> shared)
    {
        string key = res.Shared != null ? "s_" + res.Shared : name;
        if (res.Shared != null && shared.TryGetValue(key, out var have)) return have;
        var mesh = new Mesh { name = "p39_" + key };
        var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var uv2 = new List<Vector2>(); var tris = new List<List<int>>();
        foreach (var p in res.Parts)
        {
            int k = v.Count; v.AddRange(p.P); n.AddRange(p.N); uv.AddRange(p.UV); uv2.AddRange(p.UV2);
            var t = new List<int>(p.T.Count); foreach (int i in p.T) t.Add(k + i); tris.Add(t);
        }
        if (v.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
        mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetUVs(0, uv);
        if (uv2.Count == v.Count) mesh.SetUVs(1, uv2);
        mesh.subMeshCount = tris.Count;
        for (int i = 0; i < tris.Count; i++) mesh.SetTriangles(tris[i], i);
        mesh.RecalculateBounds();
        foreach (var m in mats) if (m.IsKeywordEnabled("_NORMALMAP")) { mesh.RecalculateTangents(); break; }
        bool wide = mesh.bounds.size.x > 60f || mesh.bounds.size.z > 60f;
        MeshUtility.SetMeshCompression(mesh, wide ? ModelImporterMeshCompression.Low : ModelImporterMeshCompression.Medium);
        var so = new SerializedObject(mesh);
        so.FindProperty("m_IsReadable").boolValue = false;
        so.ApplyModifiedPropertiesWithoutUndo();
        string path = OutDir + "/p39_" + key + ".asset";
        var old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (old != null) { EditorUtility.CopySerialized(mesh, old); EditorUtility.SetDirty(old); mesh = old; }
        else AssetDatabase.CreateAsset(mesh, path);
        used.Add(path);
        if (res.Shared != null) shared[key] = mesh;
        return mesh;
    }
}
