// Phase 11A builder RIFF: riff becomes a black shepherd, with eyes (advisor note 2026-11-28 19:55, item 1).
// No clean CC0 shepherd model was found (see ASSETS.md), so the Quaternius dog he already is gets reshaped and repainted here, from the FBX's own mesh:
//   - tall upright pointed ears (new geometry on the head bone; the small side flaps are taken off), a longer muzzle, a bushy tail (DogFollower carries it low),
//     a sturdier body (wider, a little higher at the shoulders, a deeper chest) and a bigger dog overall (model scale 0.24, was 0.2);
//   - a black coat with charcoal on the muzzle and chest, a near-black glossy nose, charcoal inner ears, the blue collar as before;
//   - two eyes on the head bone (amber iris, dark pupil, a white catch-light), so they move with the head;
//   - his material: URP Lit with smoothness in the palette's alpha, plus a second, additive material (WorldTour/RiffRim): a soft rim so his outline reads in dark
//     places and at night, and his glow strip (the coat never goes fully black, the eyes glow warm, the catch-light always shows).
// The mesh is rebuilt in place (RiffMesh.asset keeps its GUID) and the Riff prefab is edited in place (its scene instances keep their overrides).
//
//   Unity.exe -batchmode -nographics -projectPath world_tour_unity -executeMethod RiffArtBuilder.BuildBatch
//   Unity.exe -batchmode -projectPath world_tour_unity -executeMethod RiffArtBuilder.Shots -riffOut <dir> [-riffPlace coffee] [-riffItems a,b,..]   (needs a GPU)
//   Unity.exe -batchmode -nographics -projectPath world_tour_unity -executeMethod RiffArtBuilder.Dump -riffDump <file.json>
// WorldArtBuilder.MakeRiff calls Paint, so a full WorldArtBuilder run makes the same dog.
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using WorldTour.Core.Meta;
using WorldTour.World;
using WorldTour.World.Gameplay;
using WorldTour.World.Wardrobe;

public static class RiffArtBuilder
{
    public const string DogFbx = WorldArtBuilder.Art + "/Quaternius_Dog/Dog.fbx";
    public const string MeshPath = WorldArtBuilder.MeshDir + "/RiffMesh.asset";
    public const string PalettePath = WorldArtBuilder.TexDir + "/riff_palette.png";
    public const string GlowPath = WorldArtBuilder.TexDir + "/riff_glow.png";
    public const string FurPath = WorldArtBuilder.MatDir + "/dog_fur.mat";
    public const string RimPath = WorldArtBuilder.MatDir + "/riff_rim.mat";
    public const string RimShader = "WorldTour/RiffRim";
    /// <summary>The model's scale in the prefab (dog model units to metres). 0.2 before 11A.</summary>
    public const float ModelScale = 0.24f;
    /// <summary>The mesh's name: the browser test and DogFollower's WT_RIFF_LOOK line read it.</summary>
    public const string MeshName = "RiffShepherd";

    // ---------- the palette: one cell per paint (albedo rgb, smoothness in alpha) and its glow (emission) ----------
    public enum Cell { Coat, Charcoal, InnerEar, Nose, Collar, Iris, Pupil, Light }
    const int Cells = 8;
    static readonly string[] Albedo = { "#1a191f", "#4b4753", "#635b66", "#0a090c", "#2f2fc1", "#7a4a1c", "#120b06", "#ffffff" };
    static readonly float[] Smooth = { 0.22f, 0.2f, 0.12f, 0.78f, 0.30f, 0.82f, 0.88f, 0.40f };
    static readonly string[] Glow = { "#1c1a22", "#26232c", "#24212a", "#000000", "#0c0c3a", "#2a1606", "#000000", "#e4e4e4" };
    public static Vector2 Uv(Cell c) { return new Vector2(((int)c + 0.5f) / Cells, 0.5f); }

    // ---------- shape (dog model units: nose toward -x, tail toward +x, up +y; the centre line is z = ZC) ----------
    public const float ZC = -0.334f;
    const float StopX = -2.95f;          // where the muzzle leaves the skull
    const float MuzzleStretch = 1.6f;    // the muzzle is 60 percent longer
    const float Wider = 1.12f;           // sturdier: 12 percent wider everywhere
    /// <summary>The eye centres before the reshape (mirrored about the centre line): on the front of the skull, just above the muzzle.</summary>
    public static readonly Vector3 EyeAt = new Vector3(-2.93f, 3.97f, 0.29f);
    /// <summary>The ear bases before the reshape (mirrored): on top of the skull, a little behind the eyes.</summary>
    public static readonly Vector3 EarAt = new Vector3(-2.47f, 4.2f, 0.27f);

    static string Arg(string name)
    {
        var a = System.Environment.GetCommandLineArgs();
        for (int i = 0; i < a.Length - 1; i++) if (a[i] == name) return a[i + 1];
        return null;
    }

    static Color C(string hex) { ColorUtility.TryParseHtmlString(hex, out var c); return c; }
    static float S01(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3f - 2f * t); }

    /// <summary>The reshape as a smooth function of the rest position, so vertices that share a spot always move together (no cracks).</summary>
    public static Vector3 Reshape(Vector3 p)
    {
        float dz = p.z - ZC;
        // the little side flaps that were his ears fold flat onto the skull (the new ears stand on top); folding, not cutting, leaves no hole
        if (p.y > 3.85f && p.x > -3.1f && p.x < -2.2f && Mathf.Abs(dz) > 0.52f) dz = Mathf.Sign(dz) * 0.40f;
        // muzzle: longer, a touch narrower and lower toward the nose
        if (p.x < StopX && p.y > 3.0f)
        {
            float s = Mathf.Clamp01((StopX - p.x) / 0.75f);
            p.x = StopX + (p.x - StopX) * MuzzleStretch;
            p.y -= 0.07f * s;
            dz *= 1f - 0.12f * s;
        }
        // shoulders (withers) a little higher, the chest deeper (not the legs: only near the centre line)
        float withers = Mathf.Exp(-(p.x + 1.2f) * (p.x + 1.2f) / (2f * 0.8f * 0.8f)) * S01(2.4f, 2.9f, p.y);
        p.y += 0.16f * withers;
        float chest = Mathf.Exp(-(p.x + 1.45f) * (p.x + 1.45f) / (2f * 0.55f * 0.55f)) * S01(2.2f, 1.45f, p.y) * Mathf.Clamp01(1f - Mathf.Abs(dz) / 0.7f);
        p.y -= 0.22f * chest;
        // the tail: bushy, fullest in the middle (DogFollower carries it low at run time)
        if (p.x > 1.9f && p.y > 2.5f)
        {
            float best = float.MaxValue, along = 0f, total = 0f; Vector3 near = p;
            for (int i = 0; i + 1 < Tail.Length; i++) total += (Tail[i + 1] - Tail[i]).magnitude;
            float run = 0f;
            for (int i = 0; i + 1 < Tail.Length; i++)
            {
                Vector3 a = Tail[i], b = Tail[i + 1], ab = b - a;
                float u = Mathf.Clamp01(Vector3.Dot(p - a, ab) / ab.sqrMagnitude);
                Vector3 q = a + ab * u;
                float d = (p - q).sqrMagnitude;
                if (d < best) { best = d; near = q; along = (run + ab.magnitude * u) / total; }
                run += ab.magnitude;
            }
            float puff = 1f + 1.1f * S01(0f, 0.4f, along) - 0.45f * S01(0.7f, 1f, along);
            float blend = S01(1.9f, 2.15f, p.x);
            Vector3 off = p - near;
            p = near + off * Mathf.Lerp(1f, puff, blend);
            dz = p.z - ZC;
        }
        p.z = ZC + dz * Wider;
        return p;
    }

    /// <summary>The tail's bones at rest (Bone.004 to Bone.007 and past the tip), model units.</summary>
    static readonly Vector3[] Tail = { new Vector3(1.94f, 2.94f, -0.314f), new Vector3(2.37f, 2.79f, -0.314f), new Vector3(2.80f, 3.00f, -0.314f), new Vector3(3.10f, 3.40f, -0.314f), new Vector3(3.17f, 3.78f, -0.314f) };

    // ---------- the mesh ----------

    sealed class Built
    {
        public readonly List<Vector3> pos = new List<Vector3>();   // model space, final
        public readonly List<Vector2> uv = new List<Vector2>();
        public readonly List<BoneWeight> w = new List<BoneWeight>();
        public readonly List<Matrix4x4> skin = new List<Matrix4x4>();   // raw (bind) -> model, per vertex
        public int ears, eyes, tris;
        public void Tri(Vector3 a, Vector3 b, Vector3 c, Cell cell, BoneWeight bw, Matrix4x4 m)
        {
            foreach (var p in new[] { a, b, c }) { pos.Add(p); uv.Add(Uv(cell)); w.Add(bw); skin.Add(m); }
            tris++;
        }
    }

    static Matrix4x4 Blend(BoneWeight bw, Matrix4x4[] boneToModel)
    {
        Matrix4x4 m = new Matrix4x4();
        void Add(int i, float f) { if (f <= 0f) return; Matrix4x4 b = boneToModel[i]; for (int k = 0; k < 16; k++) m[k] += b[k] * f; }
        Add(bw.boneIndex0, bw.weight0); Add(bw.boneIndex1, bw.weight1); Add(bw.boneIndex2, bw.weight2); Add(bw.boneIndex3, bw.weight3);
        return m;
    }

    /// <summary>Builds riff's mesh, palette and materials and puts them on the Riff root (the prefab's or a fresh one). Returns a one-line report.</summary>
    public static string Paint(GameObject root)
    {
        Animator animator = root.GetComponentInChildren<Animator>(true);
        Transform model = animator != null ? animator.transform : root.transform.Find("Lift/Rig/Model");
        var smr = model.GetComponentInChildren<SkinnedMeshRenderer>(true);
        Mesh src = AssetDatabase.LoadAllAssetsAtPath(DogFbx).OfType<Mesh>().OrderByDescending(m => m.vertexCount).First();
        Transform[] bones = smr.bones;
        int head = System.Array.FindIndex(bones, b => b.name == "Bone.003");
        if (head < 0) throw new System.Exception("riff: no head bone Bone.003");

        // bone (bind) -> model space at the rest pose: model.worldToLocal * bone.localToWorld * bindpose
        Matrix4x4[] b2m = new Matrix4x4[bones.Length];
        for (int i = 0; i < bones.Length; i++) b2m[i] = model.worldToLocalMatrix * bones[i].localToWorldMatrix * src.bindposes[i];

        Vector3[] sv = src.vertices; BoneWeight[] sw = src.boneWeights; int[] st = src.triangles;
        var rest = new Vector3[sv.Length];
        var mats = new Matrix4x4[sv.Length];
        for (int i = 0; i < sv.Length; i++) { mats[i] = Blend(sw[i], b2m); rest[i] = mats[i].MultiplyPoint3x4(sv[i]); }

        var o = new Built();
        for (int t = 0; t < st.Length; t += 3)
        {
            Vector3 a = rest[st[t]], b = rest[st[t + 1]], c = rest[st[t + 2]];
            Vector3 cen = (a + b + c) / 3f;
            float dz = cen.z - ZC;
            Vector3 n = Vector3.Cross(b - a, c - a).normalized;
            Cell cell = Cell.Coat;
            if (cen.x < -3.6f && cen.y > 3.45f) cell = Cell.Nose;
            else if (IsCollar(cen)) cell = Cell.Collar;
            else if (cen.x < StopX - 0.02f) cell = Cell.Charcoal;                                           // the muzzle
            else if (cen.x > -2.35f && cen.x < -1.15f && cen.y > 1.25f && cen.y < 2.75f && n.x < -0.35f && Mathf.Abs(dz) < 0.75f) cell = Cell.Charcoal;   // the chest
            else if (cen.y < 3.45f && cen.y > 3.0f && cen.x < -2.6f && n.y < -0.3f) cell = Cell.Charcoal;  // under the jaw
            for (int k = 0; k < 3; k++)
            {
                int vi = st[t + k];
                o.pos.Add(Reshape(rest[vi])); o.uv.Add(Uv(cell)); o.w.Add(sw[vi]); o.skin.Add(mats[vi]);
            }
            o.tris++;
        }

        // ears and eyes ride the head bone alone
        var hw = new BoneWeight { boneIndex0 = head, weight0 = 1f };
        Matrix4x4 hm = b2m[head];
        foreach (float side in new[] { -1f, 1f })
        {
            Ear(o, side, hw, hm);
            Eye(o, side, hw, hm);
        }

        // back to the mesh's own (bind) space, with flat normals
        int nv = o.pos.Count;
        var verts = new Vector3[nv]; var norms = new Vector3[nv];
        for (int i = 0; i < nv; i += 3)
        {
            Vector3 n = Vector3.Cross(o.pos[i + 1] - o.pos[i], o.pos[i + 2] - o.pos[i]).normalized;
            for (int k = 0; k < 3; k++)
            {
                Matrix4x4 m = o.skin[i + k], inv = m.inverse;
                verts[i + k] = inv.MultiplyPoint3x4(o.pos[i + k]);
                norms[i + k] = m.transpose.MultiplyVector(n).normalized;   // normals go back by the transpose of the inverse's inverse
            }
        }
        var mesh = new Mesh { name = MeshName };
        mesh.indexFormat = nv > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
        mesh.SetVertices(verts); mesh.SetNormals(norms); mesh.SetUVs(0, o.uv);
        mesh.boneWeights = o.w.ToArray(); mesh.bindposes = src.bindposes;
        mesh.SetTriangles(Enumerable.Range(0, nv).ToArray(), 0);
        mesh.RecalculateBounds();
        Mesh saved = SaveMesh(mesh);

        Texture2D pal = Strip(PalettePath, Albedo, Smooth, false), glow = Strip(GlowPath, Glow, null, true);
        Material fur = FurMaterial(pal), rim = RimMaterial(glow);
        smr.sharedMesh = saved;
        smr.sharedMaterials = rim != null ? new[] { fur, rim } : new[] { fur };
        smr.shadowCastingMode = ShadowCastingMode.On;
        smr.receiveShadows = true;
        smr.updateWhenOffscreen = false;
        // the culling box (root bone space): the FBX's own, grown for the taller ears, the longer muzzle, the tail and the sit
        var fbxSmr = AssetDatabase.LoadAssetAtPath<GameObject>(DogFbx).GetComponentInChildren<SkinnedMeshRenderer>(true);
        if (fbxSmr != null) smr.localBounds = new Bounds(fbxSmr.localBounds.center, fbxSmr.localBounds.size * 1.4f);
        model.localScale = Vector3.one * ModelScale;
        var f = root.GetComponent<DogFollower>();
        if (f != null) { f.sitDrop = 0.06f * ModelScale / 0.2f; f.tailDroop = 55f; }
        string report = "WT_RIFF_BUILD tris=" + o.tris + " ears=" + o.ears + " eyes=" + o.eyes + " verts=" + nv + " scale=" + ModelScale.ToString(CultureInfo.InvariantCulture)
            + " rim=" + (rim != null) + " bounds=" + saved.bounds.size.ToString("F3");
        Debug.Log(report);
        return report;
    }

    /// <summary>The collar: a band around the neck, between 50 and 66 percent of the way from the neck bone's joint to the head's.</summary>
    static bool IsCollar(Vector3 c)
    {
        Vector3 j2 = new Vector3(-1.627f, 2.403f, ZC), j3 = new Vector3(-2.375f, 3.639f, ZC), ax = j3 - j2;
        float len = ax.magnitude; ax /= len;
        Vector3 d = c - j2;
        float u = Vector3.Dot(d, ax) / len;
        return u > 0.5f && u < 0.66f && (d - Vector3.Dot(d, ax) * ax).magnitude < 0.95f;
    }

    /// <summary>A tall pointed ear: a thin pyramid on the skull, its front face charcoal inside a black rim. <paramref name="side"/> is -1 or +1 (z).</summary>
    static void Ear(Built o, float side, BoneWeight bw, Matrix4x4 m)
    {
        Vector3 b0 = EarAt; b0.z = ZC + side * EarAt.z;
        Vector3 B = Reshape(b0);
        Vector3 U = new Vector3(0.14f, 1f, side * 0.24f).normalized;            // up, a little back and out
        Vector3 F = new Vector3(-1f, 0.12f, side * 0.38f).normalized;          // the open side faces forward and a little out
        F = (F - Vector3.Dot(F, U) * U).normalized;
        Vector3 S = Vector3.Cross(U, F).normalized; if (Vector3.Dot(S, Vector3.forward * side) < 0f) S = -S;   // across the ear, outward
        const float height = 0.96f, half = 0.36f, front = 0.05f, back = 0.14f;   // 11A review: a wider base, so from the front they read as ears, not spikes
        Vector3 T = B + U * height - F * 0.05f;
        Vector3 p1 = B - S * half + F * front, p2 = B + S * half + F * front, p3 = B + S * half - F * back, p4 = B - S * half - F * back;
        B -= U * 0.12f; p1 -= U * 0.12f; p2 -= U * 0.12f; p3 -= U * 0.12f; p4 -= U * 0.12f;   // sunk into the skull
        // the winding faces outward (Unity: clockwise seen from the front)
        Face(o, p1, T, p2, F, Cell.Coat, bw, m);
        Face(o, p2, T, p3, S, Cell.Coat, bw, m);
        Face(o, p3, T, p4, -F, Cell.Coat, bw, m);
        Face(o, p4, T, p1, -S, Cell.Coat, bw, m);
        // inner ear: a smaller triangle just in front of the open face
        Vector3 c = (p1 + p2 + T) / 3f;
        Vector3 i1 = Vector3.Lerp(p1, c, 0.32f) + F * 0.012f + U * 0.05f, i2 = Vector3.Lerp(p2, c, 0.32f) + F * 0.012f + U * 0.05f, iT = Vector3.Lerp(T, c, 0.3f) + F * 0.012f;
        Face(o, i1, iT, i2, F, Cell.InnerEar, bw, m);
        o.ears++;
    }

    /// <summary>A triangle whose winding makes its normal point along <paramref name="outward"/>.</summary>
    static void Face(Built o, Vector3 a, Vector3 b, Vector3 c, Vector3 outward, Cell cell, BoneWeight bw, Matrix4x4 m)
    {
        if (Vector3.Dot(Vector3.Cross(b - a, c - a), outward) < 0f) { var t = b; b = c; c = t; }
        o.Tri(a, b, c, cell, bw, m);
    }

    /// <summary>A friendly eye: an amber lens with a dark pupil and a white catch-light, set into the front of the skull.</summary>
    static void Eye(Built o, float side, BoneWeight bw, Matrix4x4 m)
    {
        Vector3 e0 = EyeAt; e0.z = ZC + side * EyeAt.z;
        Vector3 N = new Vector3(-1f, 0.12f, side * 0.5f).normalized;           // looks forward and a little out
        Vector3 E = Reshape(e0) + N * 0.035f;                                    // out of the slanted brow, so the whole lens shows
        Vector3 R = Vector3.Cross(Vector3.up, N).normalized, Up = Vector3.Cross(N, R).normalized;
        // a round, fairly flat lens so the pupil looks centred from any side; the pupil sits just proud of it, the one catch-light up and to the same side on both eyes
        Ellipsoid(o, E - N * 0.01f, N, R, Up, 0.03f, 0.088f, 0.088f, Cell.Iris, bw, m);
        Ellipsoid(o, E + N * 0.012f, N, R, Up, 0.012f, 0.046f, 0.046f, Cell.Pupil, bw, m);
        Vector3 same = Vector3.forward - Vector3.Dot(Vector3.forward, N) * N;   // model +z on both eyes (not mirrored)
        same = same.sqrMagnitude > 1e-6f ? same.normalized : R;
        Ellipsoid(o, E + N * 0.026f + Up * 0.03f + same * 0.022f, N, R, Up, 0.008f, 0.02f, 0.02f, Cell.Light, bw, m);
        o.eyes++;
    }

    static void Ellipsoid(Built o, Vector3 c, Vector3 n, Vector3 r, Vector3 u, float rn, float rr, float ru, Cell cell, BoneWeight bw, Matrix4x4 m)
    {
        const int lon = 10, lat = 6;
        Vector3 P(int i, int j)
        {
            float th = Mathf.PI * j / lat, ph = 2f * Mathf.PI * i / lon;
            return c + n * (Mathf.Cos(th) * rn) + (r * (Mathf.Cos(ph) * rr) + u * (Mathf.Sin(ph) * ru)) * Mathf.Sin(th);
        }
        for (int j = 0; j < lat; j++)
            for (int i = 0; i < lon; i++)
            {
                Vector3 a = P(i, j), b = P(i + 1, j), cc = P(i + 1, j + 1), d = P(i, j + 1);
                Vector3 mid = (a + b + cc + d) / 4f - c;
                if (j > 0) Face(o, a, b, cc, mid, cell, bw, m);
                if (j < lat - 1) Face(o, a, cc, d, mid, cell, bw, m);
            }
    }

    static Mesh SaveMesh(Mesh mesh)
    {
        var old = AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath);
        if (old != null) { EditorUtility.CopySerialized(mesh, old); Object.DestroyImmediate(mesh); EditorUtility.SetDirty(old); return old; }
        AssetDatabase.CreateAsset(mesh, MeshPath);
        return mesh;
    }

    /// <summary>A Cells x 1 strip, one texel per paint, point filtered (alpha = smoothness when given).</summary>
    static Texture2D Strip(string path, string[] hex, float[] alpha, bool linearGlow)
    {
        var tex = new Texture2D(Cells, 1, TextureFormat.RGBA32, false);
        for (int i = 0; i < Cells; i++) { Color c = C(hex[i]); c.a = alpha != null ? alpha[i] : 1f; tex.SetPixel(i, 0, c); }
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path);
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.textureType = TextureImporterType.Default;
        imp.filterMode = FilterMode.Point; imp.mipmapEnabled = false; imp.wrapMode = TextureWrapMode.Clamp; imp.maxTextureSize = 32;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.alphaSource = TextureImporterAlphaSource.FromInput; imp.alphaIsTransparency = false;
        imp.sRGBTexture = true;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static Material FurMaterial(Texture2D pal)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(FurPath);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, FurPath); }
        m.shader = Shader.Find("Universal Render Pipeline/Lit");
        m.SetColor("_BaseColor", Color.white);
        m.SetTexture("_BaseMap", pal);
        m.SetTexture("_MainTex", pal);
        m.SetFloat("_Metallic", 0f);
        m.SetFloat("_Smoothness", 1f);                 // times the palette's alpha
        m.SetFloat("_SmoothnessTextureChannel", 1f);   // albedo alpha
        m.EnableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A");
        // no Lit emission: his glow strip is drawn by the rim material (URP's material validation dropped _EMISSION on this material in batch runs)
        m.SetTexture("_EmissionMap", null);
        m.SetColor("_EmissionColor", Color.black);
        m.DisableKeyword("_EMISSION");
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material RimMaterial(Texture2D glow)
    {
        Shader sh = Shader.Find(RimShader);
        if (sh == null) { Debug.LogWarning("riff: shader " + RimShader + " not found, no rim"); return null; }
        var m = AssetDatabase.LoadAssetAtPath<Material>(RimPath);
        if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, RimPath); }
        m.shader = sh;
        m.SetColor("_RimColor", new Color(0.24f, 0.26f, 0.34f, 1f));
        m.SetFloat("_RimPower", 3.2f);
        m.SetTexture("_GlowMap", glow);
        EditorUtility.SetDirty(m);
        return m;
    }

    // ---------- entry points ----------

    [MenuItem("World Tour/Riff/Rebuild riff (black shepherd)")]
    public static void BuildMenu() { Build(); }

    /// <summary>Repaints and reshapes riff in the Riff prefab (edited in place).</summary>
    public static string Build()
    {
        var root = PrefabUtility.LoadPrefabContents(WorldArtBuilder.RiffPrefab);
        string report;
        try
        {
            report = Paint(root);
            PrefabUtility.SaveAsPrefabAsset(root, WorldArtBuilder.RiffPrefab);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        AssetDatabase.SaveAssets();
        return report;
    }

    public static void BuildBatch()
    {
        int code = 0;
        try { Build(); }
        catch (System.Exception e) { Debug.LogError("WT_RIFF_BUILD failed: " + e); code = 1; }
        if (Application.isBatchMode) EditorApplication.Exit(code);
    }

    /// <summary>One Editor run: rebuild riff, then the shots (needs a GPU: no -nographics).</summary>
    public static void BuildAndShots()
    {
        try { Build(); }
        catch (System.Exception e) { Debug.LogError("WT_RIFF_BUILD failed: " + e); if (Application.isBatchMode) EditorApplication.Exit(1); return; }
        Shots();
    }

    // ---------- shots (Editor render, needs a GPU) ----------

    /// <summary>
    /// Renders riff in a place scene: "closeup" (face, three-quarter), "side", and one cell per look in -riffItems (default: every riff look in the catalogue),
    /// each <c>item_&lt;id&gt;.png</c>, all in -riffOut. Project settings are put back byte for byte.
    /// </summary>
    public static void Shots()
    {
        string quality = "ProjectSettings/QualitySettings.asset", graphics = "ProjectSettings/GraphicsSettings.asset";
        byte[] qb = File.ReadAllBytes(quality), gb = File.ReadAllBytes(graphics);
        RenderPipelineAsset oldQ = QualitySettings.renderPipeline, oldG = GraphicsSettings.defaultRenderPipeline;
        int oldAA = QualitySettings.antiAliasing, code = 0;
        try
        {
            string outDir = Arg("-riffOut") ?? "Temp/riff";
            Directory.CreateDirectory(outDir);
            var pipe = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(WorldSpikeBuilder.PipelinePath);
            QualitySettings.renderPipeline = pipe;
            GraphicsSettings.defaultRenderPipeline = pipe;
            EditorSceneManager.OpenScene("Assets/World/Scenes/" + WorldPlace.SceneName(Arg("-riffPlace") ?? "coffee") + ".unity", OpenSceneMode.Single);
            var cam = Camera.main;
            var dogF = Object.FindFirstObjectByType<DogFollower>();
            var player = Object.FindFirstObjectByType<PlayerController>();
            if (cam == null || dogF == null) throw new System.Exception("no camera or no riff in the scene");
            var follow = cam.GetComponent<FollowCamera>();
            if (follow != null) follow.enabled = false;
            Animator an = dogF.GetComponentInChildren<Animator>();
            AnimationClip idle = AssetDatabase.LoadAllAssetsAtPath(DogFbx).OfType<AnimationClip>().FirstOrDefault(c => c.name == "DogArmature|Idle" && !c.name.StartsWith("__preview"));
            if (idle != null && an != null) idle.SampleAnimation(an.gameObject, 0.3f);
            Transform spawn = GameObject.Find("PlayerSpawn") != null ? GameObject.Find("PlayerSpawn").transform : null;
            Vector3 at = spawn != null ? spawn.position : Vector3.zero; at.y = 0f;
            if (player != null) player.transform.position = at + new Vector3(-3f, 0f, 4f);   // out of the way
            // nose toward the camera's side: the camera looks along +z, riff faces -z (three-quarter turned by the yaw below)
            var w = DogWardrobe.On(dogF.gameObject);
            // the tail hangs low in play (DogFollower.LateUpdate); a sampled pose in the Editor needs the same turn
            void Droop()
            {
                var smr = dogF.GetComponentInChildren<SkinnedMeshRenderer>();
                Transform last = smr != null ? smr.bones.FirstOrDefault(b => b.name == "Bone.007") : null;
                Transform tr = DogFollower.TailRoot(last);
                if (tr != null) tr.rotation = Quaternion.AngleAxis(dogF.tailDroop, dogF.transform.right) * tr.rotation;
            }
            void Pose(float yaw) { dogF.transform.SetPositionAndRotation(at, DogFollower.Facing(Quaternion.Euler(0f, yaw, 0f) * Vector3.back, w.NoseYaw)); }
            int size = int.Parse(Arg("-riffSize") ?? "720");
            var rt = new RenderTexture(size, size, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            void Shot(string name, float yaw, float dist, float height, float aimUp, float fov)
            {
                Pose(yaw);
                if (idle != null && an != null) idle.SampleAnimation(an.gameObject, 0.3f);
                Droop();
                Transform headA = WardrobeAnchors.Ensure(dogF.gameObject, DogWardrobe.HeadAnchor);
                Vector3 target = headA != null ? headA.position + Vector3.up * aimUp : at + Vector3.up * 0.8f;
                Vector3 nose = w.NoseDirection; nose.y = 0f; nose.Normalize();
                Vector3 side = Vector3.Cross(Vector3.up, nose);
                Vector3 cp = target + (nose * 0.92f + side * 0.40f).normalized * dist + Vector3.up * height;
                cam.transform.SetPositionAndRotation(cp, Quaternion.LookRotation(target - cp, Vector3.up));
                cam.fieldOfView = fov;
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                var t = new Texture2D(size, size, TextureFormat.RGB24, false);
                t.ReadPixels(new Rect(0, 0, size, size), 0, 0); t.Apply();
                File.WriteAllBytes(Path.Combine(outDir, name + ".png"), t.EncodeToPNG());
                Object.DestroyImmediate(t);
                RenderTexture.active = null; cam.targetTexture = null;
            }
            w.Apply("dog:none");
            Shot("closeup", 0f, 1.5f, 0.12f, 0.04f, 34f);
            Shot("body", 0f, 3.0f, 0.5f, -0.35f, 34f);
            // a true side view: the camera square to his flank
            {
                Pose(0f);
                if (idle != null && an != null) idle.SampleAnimation(an.gameObject, 0.3f);
                Droop();
                Vector3 nose = w.NoseDirection; nose.y = 0f; nose.Normalize();
                Vector3 mid = at + Vector3.up * 0.55f - nose * 0.25f;
                Vector3 cp = mid - Vector3.Cross(Vector3.up, nose) * 3.4f + Vector3.up * 0.3f;
                cam.transform.SetPositionAndRotation(cp, Quaternion.LookRotation(mid - cp, Vector3.up));
                cam.fieldOfView = 34f; cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
                var t = new Texture2D(size, size, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, size, size), 0, 0); t.Apply();
                File.WriteAllBytes(Path.Combine(outDir, "side.png"), t.EncodeToPNG()); Object.DestroyImmediate(t);
                RenderTexture.active = null; cam.targetTexture = null;
            }
            string items = Arg("-riffItems");
            IEnumerable<string> ids = items != null ? items.Split(',') : AvatarCatalogue.All.Where(i => i.Slot == AvatarCatalogue.Dog && i.Id != "dog:none").Select(i => i.Id);
            var log = new StringBuilder();
            foreach (string id in ids)
            {
                w.Apply(id);   // each look in its own colours
                Shot("item_" + id.Replace(':', '_'), 0f, 1.85f, 0.2f, 0.05f, 34f);
                log.Append(id).Append(' ');
            }
            w.Apply("dog:none");
            rt.Release();
            Debug.Log("WT_RIFF_SHOTS out=" + outDir + " items=" + log);
        }
        catch (System.Exception e) { Debug.LogError("WT_RIFF_SHOTS failed: " + e); code = 1; }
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

    // ---------- scratch: the FBX's rest mesh and bones as JSON (used to plan the reshape) ----------

    static string F(float f) { return f.ToString("0.#####", CultureInfo.InvariantCulture); }
    static string V(Vector3 v) { return "[" + F(v.x) + "," + F(v.y) + "," + F(v.z) + "]"; }

    public static void Dump()
    {
        string path = Arg("-riffDump") ?? "Temp/riff_dump.json";
        int code = 0;
        try
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(DogFbx);
            var model = Object.Instantiate(src);
            var smr = model.GetComponentInChildren<SkinnedMeshRenderer>();
            var mesh = smr.sharedMesh;
            var baked = new Mesh();
            smr.BakeMesh(baked, true);
            var sb = new StringBuilder();
            sb.Append("{\"smr\":\"" + smr.name + "\",\"rootBone\":\"" + (smr.rootBone != null ? smr.rootBone.name : "") + "\",");
            sb.Append("\"smrLocal\":" + V(model.transform.InverseTransformPoint(smr.transform.position)) + ",\"smrScale\":" + V(smr.transform.lossyScale) + ",");
            sb.Append("\"bones\":[");
            var bones = smr.bones;
            for (int i = 0; i < bones.Length; i++)
            {
                if (i > 0) sb.Append(",");
                sb.Append("{\"name\":\"" + bones[i].name + "\",\"parent\":\"" + (bones[i].parent != null ? bones[i].parent.name : "") + "\",\"pos\":" + V(model.transform.InverseTransformPoint(bones[i].position)) + "}");
            }
            sb.Append("],\"v\":[");
            var bv = baked.vertices;
            for (int i = 0; i < bv.Length; i++) { if (i > 0) sb.Append(","); sb.Append(V(model.transform.InverseTransformPoint(smr.transform.TransformPoint(bv[i])))); }
            sb.Append("],\"raw\":[");
            var rv = mesh.vertices;
            for (int i = 0; i < rv.Length; i++) { if (i > 0) sb.Append(","); sb.Append(V(rv[i])); }
            sb.Append("],\"w\":[");
            var bw = mesh.boneWeights;
            for (int i = 0; i < bw.Length; i++)
            {
                if (i > 0) sb.Append(",");
                var x = bw[i];
                sb.Append("[" + x.boneIndex0 + "," + F(x.weight0) + "," + x.boneIndex1 + "," + F(x.weight1) + "," + x.boneIndex2 + "," + F(x.weight2) + "," + x.boneIndex3 + "," + F(x.weight3) + "]");
            }
            sb.Append("],\"t\":[" + string.Join(",", mesh.triangles) + "]}");
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
            File.WriteAllText(path, sb.ToString());
            Object.DestroyImmediate(model);
        }
        catch (System.Exception e) { Debug.LogError("WT_RIFF dump failed: " + e); code = 1; }
        if (Application.isBatchMode) EditorApplication.Exit(code);
    }
}
