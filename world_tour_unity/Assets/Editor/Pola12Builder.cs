// 12.3 polish (POLA, 2026-12-02): the crowd, the wardrobe trunk and the talk bubbles of every venue in the new look. Editor only; nothing here runs in the game.
//   Unity.exe -batchmode -projectPath world_tour_unity -buildTarget WebGL -executeMethod Pola12Builder.All -quit     (or .Crowd | .Trunk | .Bubble)
//
// Crowd: the crowd figures (World/Prefabs/Crowd/Crowd_*.prefab: CrowdField's fans in every venue, the club queue, the festival's back rows) were KayKit chibis
//   baked in two poses with three recoloured atlas materials. They become new-look people: a Characters12 body (the town's adults and kids, the catalogue's
//   clothes) posed with the shared controller (idle at Speed 0, the Cheer state) and baked to a static mesh, thinned by vertex clustering (attribute-aware: a
//   cluster never mixes colours or materials, faces keep a finer grid) to a few thousand vertices, drawn with Char12.mat (one material, one draw call each).
//   Eight looks, two poses each. The six old mesh assets (Crowd_{Knight,Mage,Rogue}_{idle,cheer}.asset) are rewritten IN PLACE with looks 0..2 (so the
//   scene instances that point at them, the club's cheering queue fans, follow); looks 3..7 are new assets in Art12/Pola12/Meshes. Meshes are scaled by
//   1/0.85: CrowdField and the scene instances show them at 0.85, which gives true heights (adults 1.6 to 1.8 m, kids 1.1 to 1.3 m).
// Trunk: Art12/Pola12/Trunk12.prefab (a flight case on castors with aluminium edges, ball corners, latches and tour stickers, a rolling clothes rack with five outfits, a soft
//   gold ring and a pillow star over it), set on WardrobeAssets.trunk12; WardrobeTrunk.Build uses it with the old root, spot and blockers.
// Bubble: World/Prefabs/InteractionMarker.prefab (the crew's and keepers' talk bubble) rewritten in place: a puffed cream bubble with a navy rim and navy
//   dots, smooth shading, no additive halo.
using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using WorldTour.World;
using WorldTour.World.Characters12;
using WorldTour.World.Wardrobe;

public static class Pola12Builder
{
    const string Dir = "Assets/World/Art12/Pola12";
    const string MeshDir = Dir + "/Meshes", MatDir = Dir + "/Materials";
    const string CharPrefabs = "Assets/World/Art12/Characters/Prefabs";
    const string CharMat = "Assets/World/Art12/Characters/Materials/Char12.mat";
    const string CrowdPrefabs = "Assets/World/Prefabs/Crowd";
    const string OldMeshes = "Assets/World/Prefabs/Meshes";
    const string MarkerPrefab = "Assets/World/Prefabs/InteractionMarker.prefab";
    const string TrunkPrefab = Dir + "/Trunk12.prefab";
    const float CrowdScale = 0.85f;   // CrowdField.CharacterScale and the scene instances' scale
    static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    public static void All() { Dirs(); Crowd(); Trunk(); Bubble(); AssetDatabase.SaveAssets(); Debug.Log("WT_POLA12 done"); }
    /// <summary>Round 2 (advisor 07:40 point 7): the trunk as a flight case and the pillow MarkerStar.</summary>
    public static void Round2() { Dirs(); Trunk(); Stars(); AssetDatabase.SaveAssets(); Debug.Log("WT_POLA12 round2 done"); }
    public static void CrowdOnly() { Dirs(); Crowd(); AssetDatabase.SaveAssets(); }
    public static void TrunkOnly() { Dirs(); Trunk(); AssetDatabase.SaveAssets(); }
    public static void BubbleOnly() { Dirs(); Bubble(); AssetDatabase.SaveAssets(); }
    public static void StarsOnly() { Dirs(); Stars(); AssetDatabase.SaveAssets(); }

    /// <summary>
    /// The old flat star (World/Prefabs/Meshes/MarkerStar.asset: the stage banner stars, the stage-floor stars and the other gold stars the venue builders
    /// placed from it) rewritten IN PLACE as a pillow star of the same size (outer 0.62, inner 0.30, 0.2 deep, facing +z and -z), with smooth normals, so
    /// every scene that uses it gets the soft, rounded star without a scene rebuild. Same channels as before (positions, normals, triangles; no UVs).
    /// </summary>
    static void Stars()
    {
        Mesh m = Pillow(StarOutline(0.62f, 0.30f), 0.2f, 6, "MarkerStar");
        var old = AssetDatabase.LoadAssetAtPath<Mesh>(OldMeshes + "/MarkerStar.asset");
        bool readable = old == null || old.isReadable;   // keep it as it was (scenes may static-batch it)
        Mesh saved = Overwrite(m, OldMeshes + "/MarkerStar.asset");
        var so = new SerializedObject(saved); var rp = so.FindProperty("m_IsReadable");
        if (rp != null) { rp.boolValue = readable; so.ApplyModifiedPropertiesWithoutUndo(); }
        EditorUtility.SetDirty(saved);
        Debug.Log("WT_POLA12_STARS verts=" + saved.vertexCount + " bounds=" + saved.bounds.size);
    }

    static void Dirs()
    {
        if (!AssetDatabase.IsValidFolder(Dir)) AssetDatabase.CreateFolder("Assets/World/Art12", "Pola12");
        if (!AssetDatabase.IsValidFolder(MeshDir)) AssetDatabase.CreateFolder(Dir, "Meshes");
        if (!AssetDatabase.IsValidFolder(MatDir)) AssetDatabase.CreateFolder(Dir, "Materials");
    }

    static string F(float v) { return v.ToString("0.000", Inv); }

    // ================================================================ the crowd

    struct Fan { public string prefab; public Look12 look; public Fan(string p, Look12 l) { prefab = p; look = l; } }

    /// <summary>Eight fans: bright tops (a gig crowd), the catalogue's clothes, adults and kids of every skin tone.</summary>
    static readonly Fan[] Fans =
    {
        new Fan("Folk12_Mom", new Look12 { top = "top:tee", topColor = 3, bottom = "bottom:jeans", bottomColor = 2, shoes = "shoes:sneakers", shoesColor = 22, hair = "hair:ponytail", hairColor = 19, face = "face:bigsmile", skin = 3 }),
        new Fan("Folk12_Dad", new Look12 { top = "top:hoodie", topColor = 13, bottom = "bottom:cargo", bottomColor = 22, shoes = "shoes:hightops", shoesColor = 23, hair = "hair:fringe", hairColor = 23, face = "face:smile", skin = 6 }),
        new Fan("Folk12_Boy", new Look12 { top = "top:sweatshirt", topColor = 4, bottom = "bottom:shorts", bottomColor = 2, shoes = "shoes:sneakers", shoesColor = 14, hair = "hair:spikes", hairColor = 19, hat = "hat:cap", hatColor = 12, face = "face:bigsmile", skin = 1 }),
        new Fan("Crew12_Mint", new Look12 { top = "top:zipjacket", topColor = 15, bottom = "bottom:pleated", bottomColor = 22, shoes = "shoes:boots", shoesColor = 19, hair = "hair:bob", hairColor = 23, face = "face:happy", skin = 5 }),
        new Fan("Crew12_Orange", new Look12 { top = "top:polo", topColor = 14, bottom = "bottom:jeans", bottomColor = 22, shoes = "shoes:sneakers", shoesColor = 20, hair = "hair:curls", hairColor = 18, face = "face:smile", skin = 2 }),
        new Fan("Folk12_Kid", new Look12 { top = "top:raincoat", topColor = 7, bottom = "bottom:leggings", bottomColor = 16, shoes = "shoes:rainboots", shoesColor = 7, hair = "hair:pigtails", hairColor = 23, face = "face:freckles", skin = 4 }),
        new Fan("Folk12_Grandma", new Look12 { top = "top:cardigan", topColor = 9, bottom = "bottom:jeans", bottomColor = 2, shoes = "shoes:flats", shoesColor = 19, hair = "hair:bun", hairColor = 22, face = "face:happy", skin = 0, glasses = "glasses:round", glassesColor = 18 }),
        new Fan("Folk12_Dad", new Look12 { top = "top:vest", topColor = 12, bottom = "bottom:joggers", bottomColor = 22, shoes = "shoes:boots", shoesColor = 23, hair = "hair:curls", hairColor = 23, hat = "hat:beret", hatColor = 16, face = "face:bigsmile", skin = 7 }),
    };

    /// <summary>The old shared meshes rewritten in place with looks 0..2 (Knight -> 0, Mage -> 1, Rogue -> 2).</summary>
    static readonly string[] OldModels = { "Knight", "Mage", "Rogue" };

    static void Crowd()
    {
        var mat = AssetDatabase.LoadAssetAtPath<Material>(CharMat);
        if (mat == null) throw new Exception("no " + CharMat);
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var idle = new Mesh[Fans.Length]; var cheer = new Mesh[Fans.Length];
        for (int i = 0; i < Fans.Length; i++)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CharPrefabs + "/" + Fans[i].prefab + ".prefab");
            if (prefab == null) throw new Exception("no person prefab " + Fans[i].prefab);
            for (int pose = 0; pose < 2; pose++)
            {
                int src;
                Mesh m = Bake(prefab, Fans[i].look, pose == 1, out src);
                m = Thin(m, 4200, out float cell);
                string label = i < OldModels.Length ? OldModels[i] : "look" + i;
                m.name = i < OldModels.Length ? "Crowd_" + OldModels[i] + (pose == 1 ? "_cheer" : "_idle") : "Crowd12_look" + i + (pose == 1 ? "_cheer" : "_idle");
                Finish(m);
                Mesh saved = i < OldModels.Length ? Overwrite(m, OldMeshes + "/" + m.name + ".asset") : SaveNew(m, MeshDir + "/" + m.name + ".asset");
                if (pose == 0) idle[i] = saved; else cheer[i] = saved;
                Bounds b = saved.bounds;
                Debug.Log("WT_POLA12_CROWD look=" + i + " (" + label + ", " + Fans[i].prefab + ") pose=" + (pose == 1 ? "cheer" : "idle") + " src_verts=" + src + " verts=" + saved.vertexCount
                    + " tris=" + (saved.triangles.Length / 3) + " cell=" + F(cell) + " height=" + F(b.max.y * CrowdScale) + " min_y=" + F(b.min.y * CrowdScale));
            }
        }
        // every crowd prefab: one of the eight looks, Char12.mat, the CrowdFigure's two meshes
        string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { CrowdPrefabs });
        Array.Sort(guids, (a, b) => string.CompareOrdinal(AssetDatabase.GUIDToAssetPath(a), AssetDatabase.GUIDToAssetPath(b)));
        int k = 0;
        foreach (string g in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(g);
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var cf = root.GetComponent<CrowdFigure>();
                var mr = root.GetComponent<MeshRenderer>();
                if (cf == null || mr == null || cf.filter == null) { Debug.LogWarning("WT_POLA12_CROWD skip " + path); continue; }
                int look = k % Fans.Length;
                cf.idle = idle[look]; cf.cheer = cheer[look];
                cf.filter.sharedMesh = idle[look];
                mr.sharedMaterials = new[] { mat };
                mr.shadowCastingMode = ShadowCastingMode.On;
                mr.receiveShadows = true;
                mr.lightProbeUsage = LightProbeUsage.BlendProbes;
                PrefabUtility.SaveAsPrefabAsset(root, path);
                Debug.Log("WT_POLA12_CROWD prefab=" + System.IO.Path.GetFileNameWithoutExtension(path) + " look=" + look);
                k++;
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
    }

    /// <summary>A person prefab in a look and pose, baked to a static mesh in metres (feet at y 0, facing +z), divided by <see cref="CrowdScale"/>.</summary>
    static Mesh Bake(GameObject prefab, Look12 look, bool cheer, out int srcVerts)
    {
        var g = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        try
        {
            g.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var body = g.GetComponent<Char12Body>();
            body.look = look; body.queued = false; body.shareMesh = false; body.blink = false;
            body.EnsureShape();
            body.Rebuild();
            Animator an = g.GetComponentInChildren<Animator>(true);
            if (an != null && an.runtimeAnimatorController != null)
            {
                an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                an.applyRootMotion = false;
                an.SetFloat("Speed", 0f);
                if (cheer) an.Play("Cheer", 0, 0.32f); else an.Play("Move", 0, 0.4f);
                an.Update(0f);
                g.transform.position = Vector3.zero;
            }
            body.PostAnimate();
            SkinnedMeshRenderer smr = body.Renderer;
            srcVerts = smr.sharedMesh.vertexCount;
            var baked = new Mesh();
            smr.BakeMesh(baked, true);
            // which space BakeMesh left the vertices in: compare the crown with the head bone (with and without the renderer's scale)
            Transform head = null;
            foreach (Transform t in g.GetComponentsInChildren<Transform>(true)) if (t.name == "head") { head = t; break; }
            Vector3[] v = baked.vertices; Vector3[] n = baked.normals;
            Transform tr = smr.transform;
            float topA = -9f, topB = -9f;
            foreach (Vector3 p in v)
            {
                topA = Mathf.Max(topA, tr.TransformPoint(p).y);
                topB = Mathf.Max(topB, (tr.position + tr.rotation * p).y);
            }
            float want = head != null ? head.position.y + 0.12f : 1.6f;
            bool scaled = Mathf.Abs(topA - want) < Mathf.Abs(topB - want);
            Debug.Log("WT_POLA12_BAKE " + prefab.name + (cheer ? " cheer" : " idle") + " head=" + F(head != null ? head.position.y : -1f) + " topScaled=" + F(topA) + " topPlain=" + F(topB) + " use=" + (scaled ? "scaled" : "plain"));
            for (int i = 0; i < v.Length; i++)
            {
                Vector3 w = scaled ? tr.TransformPoint(v[i]) : tr.position + tr.rotation * v[i];
                v[i] = w / CrowdScale;
                if (n != null && i < n.Length) n[i] = (tr.rotation * n[i]).normalized;
            }
            baked.vertices = v;
            if (n != null && n.Length == v.Length) baked.normals = n;
            baked.ClearBlendShapes();
            baked.RecalculateBounds();
            return baked;
        }
        finally { UnityEngine.Object.DestroyImmediate(g); }
    }

    /// <summary>
    /// Thins a mesh by vertex clustering until it has at most <paramref name="target"/> vertices: vertices are grouped by a grid cell (finer on the head, where
    /// the face is), the axis their normal points along, their colour and their material channel, so a cluster never mixes skin with cloth, the front of a sleeve
    /// with its back, or an eye with the cheek. A cluster sits at its members' average and keeps the first member's colour and channels; triangles that collapse are dropped.
    /// All sub-meshes become one.
    /// </summary>
    static Mesh Thin(Mesh src, int target, out float cellUsed)
    {
        Vector3[] v = src.vertices; Vector3[] n = src.normals; Color32[] c = src.colors32;
        var uvs = new List<List<Vector4>>();
        var chans = new List<int>();
        for (int ch = 0; ch < 8; ch++)
            if (src.HasVertexAttribute((VertexAttribute)((int)VertexAttribute.TexCoord0 + ch)))
            {
                var l = new List<Vector4>(); src.GetUVs(ch, l); uvs.Add(l); chans.Add(ch);
            }
        var tris = new List<int>();
        for (int s = 0; s < src.subMeshCount; s++) tris.AddRange(src.GetTriangles(s));
        float minY = float.MaxValue, maxY = float.MinValue;
        foreach (Vector3 p in v) { minY = Mathf.Min(minY, p.y); maxY = Mathf.Max(maxY, p.y); }
        float headFrom = minY + (maxY - minY) * 0.8f;
        int mat1 = chans.IndexOf(1);
        Mesh best = null; cellUsed = 0f;
        for (float cell = 0.012f; cell < 0.08f; cell *= 1.15f)
        {
            var map = new Dictionary<long, int>();
            var remap = new int[v.Length];
            var sum = new List<Vector3>(); var cnt = new List<int>(); var first = new List<int>(); var nsum = new List<Vector3>();
            for (int i = 0; i < v.Length; i++)
            {
                Vector3 p = v[i];
                bool headZone = p.y > headFrom;
                float cs = headZone ? cell * 0.4f : cell;
                long ix = Mathf.FloorToInt(p.x / cs) + 4096, iy = Mathf.FloorToInt(p.y / cs) + 4096, iz = Mathf.FloorToInt(p.z / cs) + 4096;
                Vector3 nn = n != null && i < n.Length ? n[i] : Vector3.up;
                int ax = Mathf.Abs(nn.x) > Mathf.Abs(nn.y) ? (Mathf.Abs(nn.x) > Mathf.Abs(nn.z) ? 0 : 2) : (Mathf.Abs(nn.y) > Mathf.Abs(nn.z) ? 1 : 2);
                int sgn = nn[ax] >= 0f ? 1 : 0;
                int col = c != null && i < c.Length ? ((c[i].r >> 4) << 8) | ((c[i].g >> 4) << 4) | (c[i].b >> 4) : 0;
                int mk = mat1 >= 0 ? Mathf.RoundToInt(uvs[mat1][i].x * 4f) & 63 : 0;
                long key = ix | (iy << 13) | (iz << 26) | ((long)(ax * 2 + sgn) << 39) | ((long)col << 42) | ((long)mk << 54) | ((headZone ? 1L : 0L) << 61);
                int id;
                if (!map.TryGetValue(key, out id))
                {
                    id = sum.Count; map.Add(key, id);
                    sum.Add(Vector3.zero); nsum.Add(Vector3.zero); cnt.Add(0); first.Add(i);
                }
                sum[id] += p; nsum[id] += nn; cnt[id]++;
                remap[i] = id;
            }
            if (sum.Count > target && cell * 1.15f < 0.08f) continue;
            var outT = new List<int>(tris.Count);
            var seen = new HashSet<long>();
            for (int t = 0; t + 2 < tris.Count; t += 3)
            {
                int a = remap[tris[t]], b = remap[tris[t + 1]], d = remap[tris[t + 2]];
                if (a == b || b == d || a == d) continue;
                int lo = Mathf.Min(a, Mathf.Min(b, d)), hi = Mathf.Max(a, Mathf.Max(b, d)), mid = a + b + d - lo - hi;
                long tk = ((long)lo << 40) | ((long)mid << 20) | (long)hi;
                if (!seen.Add(tk)) continue;
                outT.Add(a); outT.Add(b); outT.Add(d);
            }
            var m = new Mesh { name = src.name };
            var pv = new Vector3[sum.Count]; var pn = new Vector3[sum.Count];
            for (int i = 0; i < sum.Count; i++) { pv[i] = sum[i] / cnt[i]; pn[i] = nsum[i].sqrMagnitude > 1e-12f ? nsum[i].normalized : Vector3.up; }
            m.vertices = pv; m.normals = pn;
            if (c != null && c.Length == v.Length) { var pc = new Color32[sum.Count]; for (int i = 0; i < sum.Count; i++) pc[i] = c[first[i]]; m.colors32 = pc; }
            for (int u = 0; u < chans.Count; u++)
            {
                int dim = src.GetVertexAttributeDimension((VertexAttribute)((int)VertexAttribute.TexCoord0 + chans[u]));
                if (dim == 2) { var l2 = new List<Vector2>(sum.Count); for (int i = 0; i < sum.Count; i++) l2.Add(uvs[u][first[i]]); m.SetUVs(chans[u], l2); }
                else if (dim == 3) { var l3 = new List<Vector3>(sum.Count); for (int i = 0; i < sum.Count; i++) l3.Add(uvs[u][first[i]]); m.SetUVs(chans[u], l3); }
                else { var l4 = new List<Vector4>(sum.Count); for (int i = 0; i < sum.Count; i++) l4.Add(uvs[u][first[i]]); m.SetUVs(chans[u], l4); }
            }
            m.SetTriangles(outT, 0);
            m.RecalculateBounds();
            best = m; cellUsed = cell;
            break;
        }
        return best;
    }

    static void Finish(Mesh m)
    {
        MeshUtility.SetMeshCompression(m, ModelImporterMeshCompression.Medium);
        MeshUtility.Optimize(m);
    }

    /// <summary>Writes the mesh into the existing asset at <paramref name="path"/> (same GUID and file id, so every reference follows) and makes it non-readable.</summary>
    static Mesh Overwrite(Mesh m, string path)
    {
        var old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (old == null) return SaveNew(m, path);
        string nm = old.name;
        EditorUtility.CopySerialized(m, old);
        old.name = nm;
        NotReadable(old);
        EditorUtility.SetDirty(old);
        return old;
    }

    static Mesh SaveNew(Mesh m, string path)
    {
        var old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (old != null) return Overwrite(m, path);
        AssetDatabase.CreateAsset(m, path);
        NotReadable(m);
        return m;
    }

    static void NotReadable(Mesh m)
    {
        var so = new SerializedObject(m);
        var p = so.FindProperty("m_IsReadable");
        if (p != null) { p.boolValue = false; so.ApplyModifiedPropertiesWithoutUndo(); }
    }

    // ================================================================ materials

    static Material Mat(string name, string hex, float smooth, float metal = 0f, float emit = 0f)
    {
        string path = MatDir + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
        Color c; ColorUtility.TryParseHtmlString(hex, out c);
        m.SetFloat("_WorkflowMode", 1f);
        m.SetColor("_BaseColor", c);
        m.SetTexture("_BaseMap", null);
        m.SetFloat("_Smoothness", smooth);
        m.SetFloat("_Metallic", metal);
        m.SetFloat("_Surface", 0f); m.SetFloat("_ZWrite", 1f);
        if (emit > 0f)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", c * emit);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;   // EmissionGuard: never EmissiveIsBlack with _EMISSION on
        }
        else
        {
            m.DisableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", Color.black);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
        }
        m.enableInstancing = true;
        EditorUtility.SetDirty(m);
        return m;
    }

    // ================================================================ the trunk

    static Vector2 V2(float x, float y) { return new Vector2(x, y); }
    static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }

    /// <summary>A rod along x (a lathe turned on its side): centre, length, radius.</summary>
    static void RodX(Slice12Kit.RMB b, Vector3 c, float len, float r, int sub, int seg = 12, float squashZ = 1f)
    {
        var prof = new[] { V2(0, -len / 2), V2(r, -len / 2), V2(r, -len / 2), V2(r, len / 2), V2(r, len / 2), V2(0, len / 2) };
        b.Lathe(Matrix4x4.TRS(c, Quaternion.Euler(0, 0, 90f), V(1f, 1f, squashZ)), prof, seg, sub);
    }

    static void Trunk()
    {
        // ---- materials (plain, no textures: nothing new to download or keep in memory)
        Material skin = Mat("p12_case_skin", "#2f3441", 0.38f), alu = Mat("p12_alu", "#c3c8d0", 0.62f, 0.8f), chrome = Mat("p12_chrome", "#e4e7ec", 0.82f, 0.9f);
        Material rubber = Mat("p12_rubber", "#222327", 0.2f), sun = Mat("p12_sticker_sun", "#f6c445", 0.3f), woodDark = Mat("p12_wood_dark", "#6e4831", 0.3f);
        Material brass = Mat("p12_brass", "#d8a84c", 0.68f, 0.85f), iron = Mat("p12_iron", "#3c3d46", 0.4f, 0.5f), cream = Mat("p12_cream", "#f4e8d2", 0.25f);
        Material straw = Mat("p12_straw", "#ddc07c", 0.2f), rose = Mat("p12_cloth_rose", "#e98ea2", 0.2f), mint = Mat("p12_cloth_mint", "#86cfb1", 0.2f);
        Material butter = Mat("p12_cloth_butter", "#f2cf6e", 0.2f), sky = Mat("p12_cloth_sky", "#88b6e4", 0.2f), coral = Mat("p12_cloth_coral", "#ee8064", 0.2f);
        Material ring = Mat("p12_ring", "#f3d48a", 0.3f, 0f, 0.55f), star = Mat("p12_star", "#f8c84e", 0.45f, 0f, 0.45f), ink = Mat("p12_ink", "#28336a", 0.3f, 0f, 0.15f);

        // ---- the flight case (12.3 polish, advisor 07:40 point 7): a road case on castors, charcoal skin, aluminium edge extrusions, chrome ball corners,
        //      two butterfly latches at the lid line, rubber side handles, tour stickers on the front, the top and the ends, a straw hat left on the lid.
        //      Body subs: 0 skin, 1 aluminium, 2 chrome, 3 rubber, 4 cream, 5 straw, 6 rose, 7 mint, 8 butter, 9 sky, 10 coral, 11 sun
        var tb = new Slice12Kit.RMB();
        const float W = 1.40f, D = 0.80f, Y0 = 0.10f, H = 0.86f, Lid = 0.66f;   // the case from y 0.10 (castors below) to 0.96, the lid parts at 0.66
        float yc = Y0 + H / 2f, Y1 = Y0 + H;
        tb.Box(V(0, (Y0 + Lid) / 2f, 0), V(W - 0.02f, Lid - Y0 - 0.02f, D - 0.02f), 0.02f, 0, 2);
        tb.Box(V(0, (Lid + Y1) / 2f + 0.01f, 0), V(W - 0.02f, Y1 - Lid - 0.03f, D - 0.02f), 0.02f, 0, 2);
        // the valance: two aluminium strips around the lid line
        foreach (float y in new[] { Lid - 0.02f, Lid + 0.02f })
        {
            tb.Box(V(0, y, -D / 2f), V(W, 0.03f, 0.02f), 0.008f, 1, 1); tb.Box(V(0, y, D / 2f), V(W, 0.03f, 0.02f), 0.008f, 1, 1);
            tb.Box(V(-W / 2f, y, 0), V(0.02f, 0.03f, D), 0.008f, 1, 1); tb.Box(V(W / 2f, y, 0), V(0.02f, 0.03f, D), 0.008f, 1, 1);
        }
        // aluminium angle along the twelve edges
        foreach (float sx in new[] { -1f, 1f })
            foreach (float sz in new[] { -1f, 1f })
                tb.Box(V(sx * (W / 2f - 0.01f), yc, sz * (D / 2f - 0.01f)), V(0.05f, H - 0.06f, 0.05f), 0.01f, 1, 1);
        foreach (float y in new[] { Y0 + 0.01f, Y1 - 0.01f })
            foreach (float s in new[] { -1f, 1f })
            {
                tb.Box(V(0, y, s * (D / 2f - 0.01f)), V(W - 0.06f, 0.05f, 0.05f), 0.01f, 1, 1);
                tb.Box(V(s * (W / 2f - 0.01f), y, 0), V(0.05f, 0.05f, D - 0.06f), 0.01f, 1, 1);
            }
        // chrome ball corners
        foreach (float sx in new[] { -1f, 1f })
            foreach (float y in new[] { Y0 + 0.02f, Y1 - 0.02f })
                foreach (float sz in new[] { -1f, 1f })
                    tb.Ball(V(sx * (W / 2f - 0.005f), y, sz * (D / 2f - 0.005f)), V(0.085f, 0.085f, 0.085f), 10, 2);
        // butterfly latches (front, -z) and a recessed rubber handle on each end
        foreach (float x in new[] { -0.42f, 0.42f })
        {
            tb.Box(V(x, Lid, -D / 2f - 0.018f), V(0.14f, 0.16f, 0.016f), 0.012f, 2, 1);
            tb.Ball(V(x, Lid - 0.01f, -D / 2f - 0.03f), V(0.07f, 0.07f, 0.03f), 10, 2);
        }
        foreach (float sx in new[] { -1f, 1f })
        {
            tb.Box(V(sx * (W / 2f + 0.012f), Lid - 0.16f, 0), V(0.018f, 0.14f, 0.30f), 0.012f, 2, 1);
            tb.Box(V(sx * (W / 2f + 0.035f), Lid - 0.15f, 0), V(0.035f, 0.045f, 0.22f), 0.02f, 3, 1);
        }
        // castors
        foreach (float sx in new[] { -1f, 1f })
            foreach (float sz in new[] { -1f, 1f })
            {
                tb.Box(V(sx * (W / 2f - 0.11f), Y0 - 0.015f, sz * (D / 2f - 0.11f)), V(0.10f, 0.03f, 0.10f), 0.01f, 2, 1);
                var wheel = new[] { V2(0, -0.022f), V2(0.034f, -0.022f), V2(0.042f, 0f), V2(0.034f, 0.022f), V2(0, 0.022f) };
                tb.Lathe(Matrix4x4.TRS(V(sx * (W / 2f - 0.11f), 0.042f, sz * (D / 2f - 0.11f)), Quaternion.Euler(0, 0, 90f), Vector3.one), wheel, 12, 3);
            }
        // tour stickers: rounded tags and round badges, slightly tilted, proud of the skin by a few millimetres
        void Tag(Vector3 at, Vector3 size, int sub, float tilt, Vector3 face)
        {
            Quaternion q = Quaternion.LookRotation(-face, Vector3.up) * Quaternion.Euler(0, 0, tilt);
            if (Mathf.Abs(face.y) > 0.5f) q = Quaternion.LookRotation(Vector3.down * face.y, Vector3.forward) * Quaternion.Euler(0, 0, tilt);
            tb.Box(Matrix4x4.TRS(at + face * 0.004f, q, Vector3.one), V(size.x, size.y, 0.006f), Mathf.Min(size.x, size.y) * 0.22f, sub, 2);
        }
        void Badge(Vector3 at, float r, int sub, int ringSub, Vector3 face)
        {
            Quaternion q = Quaternion.FromToRotation(Vector3.up, face);
            tb.Lathe(Matrix4x4.TRS(at + face * 0.002f, q, Vector3.one), new[] { V2(0, 0), V2(r, 0), V2(r, 0.007f), V2(0, 0.007f) }, 22, ringSub);
            tb.Lathe(Matrix4x4.TRS(at + face * 0.004f, q, Vector3.one), new[] { V2(0, 0), V2(r * 0.72f, 0), V2(r * 0.72f, 0.007f), V2(0, 0.007f) }, 22, sub);
        }
        Vector3 front = Vector3.back, top = Vector3.up, left = Vector3.left, right = Vector3.right;
        float fz = -D / 2f, ty = Y1;
        Tag(V(-0.22f, 0.43f, fz), V(0.36f, 0.13f, 0), 4, 4f, front);          // the cream WORLD TOUR band
        Tag(V(-0.22f, 0.43f, fz - 0.003f), V(0.28f, 0.035f, 0), 6, 4f, front); // its rose stripe
        Badge(V(0.30f, 0.36f, fz), 0.105f, 8, 10, front);                       // butter badge, coral ring
        Tag(V(0.48f, 0.53f, fz), V(0.16f, 0.10f, 0), 9, -9f, front);           // sky tag
        Tag(V(-0.52f, 0.24f, fz), V(0.14f, 0.14f, 0), 7, 12f, front);          // mint square
        Badge(V(0.02f, 0.21f, fz), 0.06f, 11, 4, front);                        // a sun dot
        Badge(V(-0.36f, ty, 0.10f), 0.12f, 6, 4, top);                          // lid: rose badge
        Tag(V(0.30f, ty, -0.12f), V(0.30f, 0.12f, 0), 9, 18f, top);            // lid: sky tag
        Tag(V(0.38f, ty, 0.16f), V(0.13f, 0.09f, 0), 10, -14f, top);           // lid: coral tag
        Badge(V(W / 2f, 0.32f, 0.16f), 0.08f, 7, 4, right);                     // ends
        Tag(V(W / 2f, 0.80f, -0.10f), V(0.18f, 0.08f, 0), 8, 7f, right);
        Badge(V(-W / 2f, 0.80f, 0.14f), 0.085f, 10, 4, left);
        Tag(V(-W / 2f, 0.30f, -0.12f), V(0.16f, 0.10f, 0), 11, -6f, left);
        // a straw hat on the lid, a rose band
        var hat = new[] { V2(0, 0), V2(0.25f, 0), V2(0.26f, 0.012f), V2(0.25f, 0.024f), V2(0.13f, 0.03f), V2(0.125f, 0.11f), V2(0.10f, 0.14f), V2(0, 0.145f) };
        tb.Lathe(Matrix4x4.TRS(V(-0.30f, ty + 0.012f, -0.10f), Quaternion.Euler(0, 0, -4f), Vector3.one), hat, 20, 5);
        tb.Lathe(Matrix4x4.TRS(V(-0.30f, ty + 0.012f, -0.10f), Quaternion.Euler(0, 0, -4f), Vector3.one), new[] { V2(0.131f, 0.035f), V2(0.131f, 0.07f) }, 20, 6);
        Mesh body = tb.Build("Trunk12_Body", false);

        // ---- the clothes rack: Rail (subs: 0 wood dark, 1 brass, 2 iron, 3..7 clothes, 8 cream)
        var rb = new Slice12Kit.RMB();
        const float rz = 0.72f;
        foreach (float sx in new[] { -1f, 1f })
        {
            rb.Box(V(1.1f * sx, 1.01f, rz), V(0.07f, 1.90f, 0.07f), 0.03f, 0, 2);
            rb.Box(V(1.1f * sx, 0.10f, rz), V(0.09f, 0.07f, 0.40f), 0.03f, 0, 2);
            rb.Ball(V(1.1f * sx, 2.02f, rz), V(0.10f, 0.10f, 0.10f), 12, 1);
            foreach (float dz in new[] { -0.15f, 0.15f })
            {
                var wheel = new[] { V2(0, -0.018f), V2(0.042f, -0.018f), V2(0.05f, 0f), V2(0.042f, 0.018f), V2(0, 0.018f) };
                rb.Lathe(Matrix4x4.TRS(V(1.1f * sx, 0.05f, rz + dz), Quaternion.Euler(0, 0, 90f), Vector3.one), wheel, 12, 2);
            }
        }
        rb.Box(V(0, 0.30f, rz), V(2.2f, 0.05f, 0.05f), 0.02f, 0, 2);
        RodX(rb, V(0, 1.95f, rz), 2.22f, 0.024f, 1, 12);
        int[] cloth = { 3, 4, 5, 6, 7 };
        for (int i = 0; i < 5; i++)
        {
            float x = -0.8f + i * 0.4f, yaw = i % 2 == 0 ? 10f : -8f;
            Quaternion q = Quaternion.Euler(0, yaw, 0);
            Matrix4x4 at = Matrix4x4.TRS(V(x, 0, rz), q, Vector3.one);
            rb.Box(at * Matrix4x4.Translate(V(0, 1.905f, 0)), V(0.012f, 0.07f, 0.012f), 0.005f, 2, 1);
            rb.Box(at * Matrix4x4.TRS(V(0, 1.86f, 0), Quaternion.identity, Vector3.one), V(0.34f, 0.022f, 0.022f), 0.01f, 2, 1);
            int s = cloth[i];
            if (i % 2 == 0)
            {
                rb.Box(at * Matrix4x4.Translate(V(0, 1.69f, 0)), V(0.26f, 0.32f, 0.10f), 0.045f, s, 2);
                var skirt = new[] { V2(0, 0), V2(0.24f, 0), V2(0.255f, 0.02f), V2(0.15f, 0.40f), V2(0.12f, 0.43f), V2(0, 0.43f) };
                rb.Lathe(at * Matrix4x4.TRS(V(0, 1.10f, 0), Quaternion.identity, V(1f, 1f, 0.42f)), skirt, 18, s);
                rb.Box(at * Matrix4x4.Translate(V(0, 1.535f, -0.002f)), V(0.25f, 0.035f, 0.105f), 0.015f, 8, 1);
            }
            else
            {
                rb.Box(at * Matrix4x4.Translate(V(0, 1.56f, 0)), V(0.32f, 0.56f, 0.11f), 0.05f, s, 2);
                foreach (float sx in new[] { -1f, 1f })
                    rb.Box(at * Matrix4x4.TRS(V(0.19f * sx, 1.59f, 0), Quaternion.Euler(0, 0, 4f * sx), Vector3.one), V(0.08f, 0.46f, 0.09f), 0.035f, s, 2);
                rb.Box(at * Matrix4x4.Translate(V(0, 1.81f, -0.045f)), V(0.15f, 0.06f, 0.04f), 0.018f, 8, 1);
                for (int bt = 0; bt < 3; bt++) rb.Ball(at.MultiplyPoint3x4(V(0, 1.70f - bt * 0.12f, -0.058f)), V(0.026f, 0.026f, 0.012f), 8, 1);
            }
        }
        Mesh rail = rb.Build("Trunk12_Rail", false);

        // ---- the ring on the ground (a soft gold line) and the pillow star over the trunk with a navy rim
        var gb = new Slice12Kit.RMB();
        var tube = new Vector2[13];
        for (int i = 0; i <= 12; i++) { float a = Mathf.PI * 2f * i / 12; tube[i] = V2(1.0f + Mathf.Cos(a) * 0.022f, Mathf.Sin(a) * 0.012f); }
        gb.Lathe(Matrix4x4.TRS(V(0, 0.03f, 0.13f), Quaternion.identity, V(1.72f, 1f, 1.46f)), tube, 72, 0);
        Mesh ringMesh = gb.Build("Trunk12_Ring", false);
        Mesh starMesh = Pillow(StarOutline(0.36f, 0.17f), 0.11f, 6, "Trunk12_Star");

        foreach (Mesh m in new[] { body, rail, ringMesh, starMesh }) MeshUtility.SetMeshCompression(m, ModelImporterMeshCompression.Low);
        body = SaveNew(body, MeshDir + "/Trunk12_Body.asset"); rail = SaveNew(rail, MeshDir + "/Trunk12_Rail.asset");
        ringMesh = SaveNew(ringMesh, MeshDir + "/Trunk12_Ring.asset"); starMesh = SaveNew(starMesh, MeshDir + "/Trunk12_Star.asset");

        // ---- the prefab: Body, Rail, Ring, Marker/Holder/{Star, Rim}
        var root = new GameObject("Trunk12");
        Part(root.transform, "Body", body, new[] { skin, alu, chrome, rubber, cream, straw, rose, mint, butter, sky, coral, sun }, true);
        Part(root.transform, "Rail", rail, new[] { woodDark, brass, iron, rose, mint, butter, sky, coral, cream }, true);
        Part(root.transform, "Ring", ringMesh, new[] { ring }, false);
        var marker = new GameObject("Marker");
        marker.transform.SetParent(root.transform, false);
        marker.transform.localPosition = V(0, 3.1f, 0.4f);
        var holder = new GameObject("Holder");
        holder.transform.SetParent(marker.transform, false);
        Part(holder.transform, "Star", starMesh, new[] { star }, false);
        GameObject rim = Part(holder.transform, "Rim", starMesh, new[] { ink }, false);
        rim.transform.localPosition = V(0, -0.01f, -0.05f);
        rim.transform.localScale = V(1.16f, 1.16f, 0.6f);
        var bob = marker.AddComponent<MarkerBob>();
        bob.holder = holder.transform;
        bob.amplitude = 0.12f; bob.speed = 2.2f; bob.sway = 5f; bob.pulse = 0.03f;
        PrefabUtility.SaveAsPrefabAsset(root, TrunkPrefab);
        UnityEngine.Object.DestroyImmediate(root);
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(TrunkPrefab);

        var wa = AssetDatabase.LoadAssetAtPath<WardrobeAssets>("Assets/World/Wardrobe/Resources/WardrobeAssets.asset");
        if (wa == null) throw new Exception("no WardrobeAssets");
        wa.trunk12 = prefab;
        EditorUtility.SetDirty(wa);
        Debug.Log("WT_POLA12_TRUNK body_verts=" + body.vertexCount + " rail_verts=" + rail.vertexCount + " ring_verts=" + ringMesh.vertexCount + " star_verts=" + starMesh.vertexCount
            + " bounds_body=" + body.bounds.size + " bounds_rail=" + rail.bounds.size + " rail_max_y=" + F(rail.bounds.max.y));
    }

    static GameObject Part(Transform parent, string name, Mesh mesh, Material[] mats, bool shadows)
    {
        var g = new GameObject(name);
        g.transform.SetParent(parent, false);
        g.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = g.AddComponent<MeshRenderer>();
        r.sharedMaterials = mats;
        r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
        r.receiveShadows = shadows;
        r.lightProbeUsage = LightProbeUsage.BlendProbes;
        return g;
    }

    // ================================================================ pillow shapes (the marker star and the talk bubble)

    static List<Vector2> StarOutline(float outer, float inner)
    {
        var l = new List<Vector2>();
        for (int i = 0; i < 10; i++)
        {
            float a0 = Mathf.PI / 2f + i * Mathf.PI / 5f, a1 = Mathf.PI / 2f + (i + 1) * Mathf.PI / 5f;
            Vector2 p0 = new Vector2(Mathf.Cos(a0), Mathf.Sin(a0)) * (i % 2 == 0 ? outer : inner);
            Vector2 p1 = new Vector2(Mathf.Cos(a1), Mathf.Sin(a1)) * (i % 2 == 0 ? inner : outer);
            for (int k = 0; k < 3; k++) l.Add(Vector2.Lerp(p0, p1, k / 3f));
        }
        return l;
    }

    /// <summary>The outline of the talk bubble: a rounded rectangle with a tail under its left third (the old marker's shape), counter-clockwise.</summary>
    static List<Vector2> BubbleOutline(float w, float h, float r)
    {
        float hw = w / 2f, hh = h / 2f;
        var l = new List<Vector2>();
        void Arc(float cx, float cy, float a0, float a1)
        {
            const int steps = 8;
            for (int i = 0; i <= steps; i++)
            {
                float a = Mathf.Deg2Rad * Mathf.Lerp(a0, a1, i / (float)steps);
                l.Add(new Vector2(cx + Mathf.Cos(a) * r, cy + Mathf.Sin(a) * r));
            }
        }
        void Line(Vector2 a, Vector2 b, int n) { for (int i = 1; i < n; i++) l.Add(Vector2.Lerp(a, b, i / (float)n)); }
        Arc(hw - r, -hh + r, -90f, 0f);
        Line(new Vector2(hw, -hh + r), new Vector2(hw, hh - r), 2);
        Arc(hw - r, hh - r, 0f, 90f);
        Line(new Vector2(hw - r, hh), new Vector2(-hw + r, hh), 4);
        Arc(-hw + r, hh - r, 90f, 180f);
        Line(new Vector2(-hw, hh - r), new Vector2(-hw, -hh + r), 2);
        Arc(-hw + r, -hh + r, 180f, 270f);
        // the tail under the left third (star-shaped from the centre, so the pillow's rings never cross)
        l.Add(new Vector2(-0.25f * w, -hh));
        l.Add(new Vector2(-0.30f * w, -hh - 0.20f * h));
        l.Add(new Vector2(-0.36f * w, -hh - 0.40f * h));
        l.Add(new Vector2(-0.20f * w, -hh - 0.18f * h));
        l.Add(new Vector2(-0.06f * w, -hh));
        Line(new Vector2(-0.06f * w, -hh), new Vector2(hw - r, -hh), 4);
        return l;
    }

    /// <summary>
    /// A soft, puffed shape from a star-shaped outline (seen from +z, counter-clockwise): rings shrink toward the centre and rise on a quarter-circle profile to
    /// <paramref name="puff"/>, front and back, sharing the rim, with smooth normals: it shades like a cushion instead of the old flat-faceted marker.
    /// </summary>
    static Mesh Pillow(List<Vector2> outline, float puff, int rings, string name)
    {
        var v = new List<Vector3>(); var t = new List<int>();
        int n = outline.Count;
        for (int i = 0; i < n; i++) v.Add(new Vector3(outline[i].x, outline[i].y, 0f));   // the rim, shared
        int[] ringStart = new int[2 * (rings + 1)];
        for (int side = 0; side < 2; side++)
        {
            float sz = side == 0 ? 1f : -1f;
            int prev = 0;
            for (int k = 1; k <= rings; k++)
            {
                float s = 1f - k / (float)(rings + 1);                         // outline scale
                float z = puff * Mathf.Sqrt(Mathf.Max(0f, 1f - s * s)) * sz;   // quarter circle: steep at the rim, flat on top
                int start = v.Count;
                for (int i = 0; i < n; i++) v.Add(new Vector3(outline[i].x * s, outline[i].y * s, z));
                for (int i = 0; i < n; i++)
                {
                    int i1 = (i + 1) % n;
                    int a = prev + i, b = prev + i1, c = start + i, d = start + i1;
                    if (side == 0) { t.Add(a); t.Add(c); t.Add(b); t.Add(b); t.Add(c); t.Add(d); }
                    else { t.Add(a); t.Add(b); t.Add(c); t.Add(b); t.Add(d); t.Add(c); }
                }
                prev = start;
            }
            int centre = v.Count;
            v.Add(new Vector3(0f, 0f, puff * sz));
            for (int i = 0; i < n; i++)
            {
                int i1 = (i + 1) % n;
                if (side == 0) { t.Add(prev + i); t.Add(centre); t.Add(prev + i1); }
                else { t.Add(prev + i); t.Add(prev + i1); t.Add(centre); }
            }
        }
        var m = new Mesh { name = name };
        m.SetVertices(v); m.SetTriangles(t, 0);
        m.RecalculateNormals();
        m.RecalculateBounds();
        return m;
    }

    // ================================================================ the talk bubble

    static void Bubble()
    {
        Material face = Mat("p12_bubble", "#fff6e8", 0.35f, 0f, 0.28f), rimM = Mat("p12_ink", "#28336a", 0.3f, 0f, 0.15f);
        Mesh mesh = Pillow(BubbleOutline(1.3f, 0.86f, 0.3f), 0.16f, 5, "Bubble12");
        Mesh dot = Pillow(Circle(0.5f, 24), 0.35f, 4, "Bubble12_Dot");
        mesh = SaveNew(mesh, MeshDir + "/Bubble12.asset");
        dot = SaveNew(dot, MeshDir + "/Bubble12_Dot.asset");
        GameObject root = PrefabUtility.LoadPrefabContents(MarkerPrefab);
        try
        {
            Transform holder = root.transform.Find("Holder");
            if (holder == null) throw new Exception("InteractionMarker has no Holder");
            foreach (Transform c in holder)
            {
                var mf = c.GetComponent<MeshFilter>(); var mr = c.GetComponent<MeshRenderer>();
                if (mf == null || mr == null) continue;
                if (c.name == "Bubble") { mf.sharedMesh = mesh; mr.sharedMaterial = face; }
                else if (c.name == "Outline") { mf.sharedMesh = mesh; mr.sharedMaterial = rimM; c.localScale = V(1.1f, 1.14f, 0.5f); c.localPosition = V(0, -0.01f, -0.06f); }
                else if (c.name.StartsWith("Dot")) { mf.sharedMesh = dot; mr.sharedMaterial = rimM; c.localScale = V(0.2f, 0.2f, 0.2f); c.localPosition = new Vector3(c.localPosition.x, 0.01f, 0.17f); }
            }
            Transform halo = holder.Find("Halo");
            if (halo != null) UnityEngine.Object.DestroyImmediate(halo.gameObject);   // the old additive glow is retired
            var bob = root.GetComponent<MarkerBob>();
            if (bob != null) { bob.amplitude = 0.14f; bob.speed = 2.6f; bob.sway = 4f; bob.pulse = 0.03f; }
            PrefabUtility.SaveAsPrefabAsset(root, MarkerPrefab);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        Debug.Log("WT_POLA12_BUBBLE verts=" + mesh.vertexCount + " dot_verts=" + dot.vertexCount);
    }

    static List<Vector2> Circle(float r, int n)
    {
        var l = new List<Vector2>();
        for (int i = 0; i < n; i++) { float a = Mathf.PI * 2f * i / n; l.Add(new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r)); }
        return l;
    }
}
