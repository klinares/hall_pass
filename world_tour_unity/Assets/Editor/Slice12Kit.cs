// Phase 12.0 (ENV12): the kit the look slice is built from. Editor only, used by Slice12CoffeeBuilder. It never touches a live asset:
// every texture setting, material, mesh and profile it writes lives under Assets/World/Art12/ (Characters/ excluded, CHAR12's).
//
//   Slice12Kit.ImportTextures()        import settings for Art12/Textures and Art12/HDRI (DXT + crunch for WebGL, normal maps, linear masks, HDR cubes)
//   Slice12Kit.Pbr(name, tex, tint, tile, ...)   a URP Lit material with albedo + normal + mask (R metallic, G AO, A smoothness), world-scale tiling
//   Slice12Kit.FastTwin(m)             the fast-tier twin: albedo + tint only, no normal map, no reflections, no specular highlights
//   Slice12Kit.RMB                     a mesh builder of rounded boxes (smooth normals, world-scale UVs, optional lightmap UVs), saved under Art12/Meshes
//   Slice12Kit.Smooth(mesh)            a copy of a flat-shaded KayKit mesh with angle-weighted smooth normals (60 degrees), saved under Art12/Meshes
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static class Slice12Kit
{
    public const string Root = "Assets/World/Art12";
    public const string TexDir = Root + "/Textures", HdriDir = Root + "/HDRI", MatDir = Root + "/Materials", MeshDir = Root + "/Meshes",
        LightDir = Root + "/Lighting", SetDir = Root + "/Settings";

    public static void Dirs()
    {
        foreach (var d in new[] { TexDir, HdriDir, MatDir, MatDir + "/Fast", MeshDir, LightDir, LightDir + "/Night", SetDir })
            if (!AssetDatabase.IsValidFolder(d))
            {
                string parent = Path.GetDirectoryName(d).Replace('\\', '/');
                AssetDatabase.CreateFolder(parent, Path.GetFileName(d));
            }
    }

    // ---------- textures ----------

    public static void ImportTextures()
    {
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { TexDir }))
        {
            string p = AssetDatabase.GUIDToAssetPath(guid);
            var ti = AssetImporter.GetAtPath(p) as TextureImporter;
            if (ti == null) continue;
            string n = Path.GetFileNameWithoutExtension(p);
            bool normal = n.EndsWith("_normal"), mask = n.Contains("_mask"), blob = n.StartsWith("blob");
            var cur = ti.GetPlatformTextureSettings("WebGL");
            if (cur.overridden && ti.textureType == (normal ? TextureImporterType.NormalMap : TextureImporterType.Default) && ti.sRGBTexture == !(normal || mask)
                && cur.maxTextureSize == (blob ? 128 : 1024)) continue;   // already set (re-runs skip the slow crunch import)
            ti.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            ti.sRGBTexture = !(normal || mask);
            ti.alphaSource = mask || blob ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
            ti.alphaIsTransparency = blob;
            ti.mipmapEnabled = true;
            ti.wrapMode = blob ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
            ti.anisoLevel = blob ? 1 : 4;
            ti.maxTextureSize = blob ? 128 : 1024;
            ti.textureCompression = TextureImporterCompression.Compressed;
            ti.crunchedCompression = false;
            var web = new TextureImporterPlatformSettings
            {
                name = "WebGL", overridden = true, maxTextureSize = blob ? 128 : 1024,
                format = normal ? TextureImporterFormat.DXT5 : mask || blob ? TextureImporterFormat.DXT5Crunched : TextureImporterFormat.DXT1Crunched,
                compressionQuality = normal ? 100 : mask ? 70 : 60,
                textureCompression = TextureImporterCompression.Compressed,
            };
            if (normal) web.format = TextureImporterFormat.Automatic;   // Unity picks DXT5nm for a normal map
            ti.SetPlatformTextureSettings(web);
            ti.SaveAndReimport();
        }
        foreach (string guid in AssetDatabase.FindAssets("t:Texture", new[] { HdriDir }))
        {
            string p = AssetDatabase.GUIDToAssetPath(guid);
            var ti = AssetImporter.GetAtPath(p) as TextureImporter;
            if (ti == null) continue;
            if (ti.textureShape == TextureImporterShape.TextureCube && ti.GetPlatformTextureSettings("WebGL").maxTextureSize == 256) continue;
            var s = new TextureImporterSettings();
            ti.ReadTextureSettings(s);
            s.textureShape = TextureImporterShape.TextureCube;
            s.cubemapConvolution = TextureImporterCubemapConvolution.None;
            s.generateCubemap = TextureImporterGenerateCubemap.AutoCubemap;
            s.mipmapEnabled = true;
            ti.SetTextureSettings(s);
            ti.maxTextureSize = 256;
            ti.textureCompression = TextureImporterCompression.Compressed;
            ti.SetPlatformTextureSettings(new TextureImporterPlatformSettings
            {
                name = "WebGL", overridden = true, maxTextureSize = 256, format = TextureImporterFormat.RGB9E5,
                textureCompression = TextureImporterCompression.Uncompressed,
            });
            ti.SaveAndReimport();
        }
    }

    public static Texture2D Tex(string name)
    {
        foreach (string ext in new[] { ".png", ".jpg" })
        {
            var t = AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + "/" + name + ext);
            if (t != null) return t;
        }
        throw new System.Exception("missing texture " + TexDir + "/" + name);
    }

    // ---------- materials ----------

    static Material NewMat(string path, string shader)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find(shader)); AssetDatabase.CreateAsset(m, path); }
        else m.shader = Shader.Find(shader);
        m.shaderKeywords = new string[0];
        return m;
    }

    public static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }

    /// <summary>A PBR material: <paramref name="tex"/>_albedo, _normal and _mask (or <paramref name="maskName"/>). <paramref name="tile"/> = metres one texture covers (the meshes carry UVs in metres).</summary>
    public static Material Pbr(string name, string tex, Color tint, float tile, float normalScale = 1f, float smoothScale = 1f, string maskName = null, string albedoName = null, Color? emission = null)
    {
        var m = NewMat(MatDir + "/" + name + ".mat", "Universal Render Pipeline/Lit");
        m.SetFloat("_WorkflowMode", 1f);
        m.SetTexture("_BaseMap", Tex(albedoName ?? tex + "_albedo"));
        m.SetColor("_BaseColor", tint);
        var scale = new Vector2(1f / tile, 1f / tile);
        m.SetTextureScale("_BaseMap", scale);
        m.SetTexture("_BumpMap", Tex(tex + "_normal"));
        m.SetFloat("_BumpScale", normalScale);
        m.EnableKeyword("_NORMALMAP");
        var mask = Tex(maskName ?? tex + "_mask");
        m.SetTexture("_MetallicGlossMap", mask);
        m.SetFloat("_SmoothnessTextureChannel", 0f);
        m.SetFloat("_Smoothness", smoothScale);
        m.SetFloat("_Metallic", 0f);
        m.EnableKeyword("_METALLICSPECGLOSSMAP");
        m.SetTexture("_OcclusionMap", mask);
        m.SetFloat("_OcclusionStrength", 1f);
        m.EnableKeyword("_OCCLUSIONMAP");
        SetEmission(m, emission);
        m.enableInstancing = true;
        EditorUtility.SetDirty(m);
        return m;
    }

    /// <summary>A plain (untextured) Lit material: glass, paint, bulbs.</summary>
    public static Material Plain(string name, Color c, float smooth, float metal = 0f, Color? emission = null, bool transparent = false)
    {
        var m = NewMat(MatDir + "/" + name + ".mat", "Universal Render Pipeline/Lit");
        m.SetFloat("_WorkflowMode", 1f);
        m.SetColor("_BaseColor", c);
        m.SetTexture("_BaseMap", null);
        m.SetFloat("_Smoothness", smooth);
        m.SetFloat("_Metallic", metal);
        SetEmission(m, emission);
        if (transparent)
        {
            // glass: alpha blend with preserved specular, so the reflections stay at full strength on a see-through pane
            m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f); m.SetFloat("_BlendModePreserveSpecular", 1f);
            m.SetFloat("_SrcBlend", (float)BlendMode.One); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One); m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.EnableKeyword("_ALPHAPREMULTIPLY_ON");
            m.renderQueue = (int)RenderQueue.Transparent;
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetShaderPassEnabled("ShadowCaster", false);
        }
        else
        {
            m.SetFloat("_Surface", 0f); m.SetFloat("_ZWrite", 1f);
            m.SetFloat("_SrcBlend", (float)BlendMode.One); m.SetFloat("_DstBlend", (float)BlendMode.Zero);
            m.renderQueue = -1;
            m.SetOverrideTag("RenderType", "Opaque");
            m.SetShaderPassEnabled("ShadowCaster", true);
        }
        m.enableInstancing = true;
        EditorUtility.SetDirty(m);
        return m;
    }

    static void SetEmission(Material m, Color? emission)
    {
        if (emission.HasValue)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", emission.Value);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;   // URP drops _EMISSION without an emissive GI flag (EmissionGuard)
        }
        else
        {
            m.DisableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", Color.black);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
        }
    }

    /// <summary>The fast tier's twin of a material: the same albedo and tint, no normal map, no mask, no environment reflections, no specular highlights.</summary>
    public static Material FastTwin(Material src)
    {
        string path = MatDir + "/Fast/" + src.name + "_fast.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(src); AssetDatabase.CreateAsset(m, path); }
        else m.CopyPropertiesFromMaterial(src);
        m.name = src.name + "_fast";
        m.shaderKeywords = src.shaderKeywords;
        m.SetTexture("_BumpMap", null); m.DisableKeyword("_NORMALMAP");
        m.SetTexture("_MetallicGlossMap", null); m.DisableKeyword("_METALLICSPECGLOSSMAP");
        m.SetTexture("_OcclusionMap", null); m.DisableKeyword("_OCCLUSIONMAP");
        m.SetFloat("_Smoothness", 0.2f);
        m.SetFloat("_SpecularHighlights", 0f); m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
        m.SetFloat("_EnvironmentReflections", 0f); m.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
        m.globalIlluminationFlags = src.globalIlluminationFlags;
        m.renderQueue = src.renderQueue;
        EditorUtility.SetDirty(m);
        return m;
    }

    // ---------- meshes ----------

    /// <summary>
    /// Mesh builder. Rounded boxes: each face is a grid whose outer rows bend onto a quarter circle of radius r (the "clamp to the inner box, then push
    /// out by r" construction), so neighbouring faces meet with identical positions and normals: smooth bevels, no seams. UVs are planar in WORLD metres
    /// (the axis the normal points along picks the plane), so brick courses and paving line up across pieces; the material's tiling sets the scale.
    /// </summary>
    public sealed class RMB
    {
        readonly List<Vector3> _v = new List<Vector3>(), _n = new List<Vector3>();
        readonly List<Vector2> _uv = new List<Vector2>();
        readonly List<List<int>> _sub = new List<List<int>>();
        public Matrix4x4 World = Matrix4x4.identity;   // where the finished mesh will sit (UVs are taken in this space)

        public int VertexCount { get { return _v.Count; } }

        List<int> Sub(int i) { while (_sub.Count <= i) _sub.Add(new List<int>()); return _sub[i]; }

        public void Box(Vector3 center, Vector3 size, float r, int sub = 0, int seg = 3, Quaternion? rot = null)
        {
            Box(Matrix4x4.TRS(center, rot ?? Quaternion.identity, Vector3.one), size, r, sub, seg);
        }

        public void Box(Matrix4x4 m, Vector3 size, float r, int sub = 0, int seg = 3)
        {
            Vector3 h = size * 0.5f;
            r = Mathf.Max(0f, Mathf.Min(r, Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * 0.999f));
            if (r < 0.0005f) seg = 0;
            Vector3 inner = h - Vector3.one * r;
            var tris = Sub(sub);
            for (int a = 0; a < 3; a++)
                for (int s = -1; s <= 1; s += 2)
                {
                    int u = (a + 1) % 3, w = (a + 2) % 3;
                    float[] us = Coords(h[u], r, seg), ws = Coords(h[w], r, seg);
                    int start = _v.Count;
                    for (int j = 0; j < ws.Length; j++)
                        for (int i = 0; i < us.Length; i++)
                        {
                            Vector3 q = Vector3.zero; q[a] = s * h[a]; q[u] = us[i]; q[w] = ws[j];
                            Vector3 c = new Vector3(Mathf.Clamp(q.x, -inner.x, inner.x), Mathf.Clamp(q.y, -inner.y, inner.y), Mathf.Clamp(q.z, -inner.z, inner.z));
                            Vector3 d = q - c;
                            Vector3 nrm = d.sqrMagnitude > 1e-12f ? d.normalized : Vector3.zero;
                            if (nrm == Vector3.zero) nrm[a] = s;
                            Vector3 p = r > 0f ? c + nrm * r : q;
                            Vector3 wp = m.MultiplyPoint3x4(p), wn = m.MultiplyVector(nrm).normalized;
                            _v.Add(wp); _n.Add(wn);
                            _uv.Add(PlanarUV(World.MultiplyPoint3x4(wp), World.MultiplyVector(wn)));
                        }
                    int nu = us.Length;
                    // winding (Unity: front = cross(b - a, c - a)): (u x w) = +a, so s > 0 uses (i, i+1, i+nu)
                    for (int j = 0; j < ws.Length - 1; j++)
                        for (int i = 0; i < nu - 1; i++)
                        {
                            int i0 = start + j * nu + i, i1 = i0 + 1, i2 = i0 + nu, i3 = i2 + 1;
                            if (s > 0) { tris.Add(i0); tris.Add(i1); tris.Add(i2); tris.Add(i1); tris.Add(i3); tris.Add(i2); }
                            else { tris.Add(i0); tris.Add(i2); tris.Add(i1); tris.Add(i1); tris.Add(i2); tris.Add(i3); }
                        }
                }
        }

        static float[] Coords(float h, float r, int seg)
        {
            var l = new List<float>();
            if (seg <= 0) { l.Add(-h); l.Add(h); return l.ToArray(); }
            for (int i = 0; i <= seg; i++) l.Add(-h + r * i / seg);
            for (int i = 0; i <= seg; i++) l.Add(h - r + r * i / seg);
            if (Mathf.Abs(l[seg] - l[seg + 1]) < 1e-5f) l.RemoveAt(seg + 1);   // no flat middle (r == h)
            return l.ToArray();
        }

        static Vector2 PlanarUV(Vector3 p, Vector3 n)
        {
            float ax = Mathf.Abs(n.x), ay = Mathf.Abs(n.y), az = Mathf.Abs(n.z);
            if (ay >= ax && ay >= az) return new Vector2(p.x, p.z);
            if (ax >= az) return new Vector2(n.x > 0 ? -p.z : p.z, p.y);
            return new Vector2(n.z > 0 ? p.x : -p.x, p.y);
        }

        /// <summary>A strip surface (two-sided slab of thickness t) through rows of points: used for the awning sheet and its scalloped valance.</summary>
        public void Sheet(Vector3[,] grid, float t, int sub, float uvScaleU, float uvScaleV)
        {
            int nu = grid.GetLength(0), nv = grid.GetLength(1);
            var tris = Sub(sub);
            for (int side = 0; side < 2; side++)
            {
                int start = _v.Count;
                for (int j = 0; j < nv; j++)
                    for (int i = 0; i < nu; i++)
                    {
                        Vector3 du = grid[Mathf.Min(i + 1, nu - 1), j] - grid[Mathf.Max(i - 1, 0), j];
                        Vector3 dv = grid[i, Mathf.Min(j + 1, nv - 1)] - grid[i, Mathf.Max(j - 1, 0)];
                        Vector3 n = Vector3.Cross(du, dv).normalized;   // up for a sheet whose u runs +x and v runs toward -z
                        if (side == 1) n = -n;
                        _v.Add(grid[i, j] + n * (t * 0.5f));
                        _n.Add(n);
                        float along = 0f;
                        for (int k = 1; k <= j; k++) along += (grid[i, k] - grid[i, k - 1]).magnitude;
                        _uv.Add(new Vector2(grid[i, j].x * uvScaleU, along * uvScaleV));
                    }
                for (int j = 0; j < nv - 1; j++)
                    for (int i = 0; i < nu - 1; i++)
                    {
                        int i0 = start + j * nu + i, i1 = i0 + 1, i2 = i0 + nu, i3 = i2 + 1;
                        if (side == 0) { tris.Add(i0); tris.Add(i1); tris.Add(i2); tris.Add(i1); tris.Add(i3); tris.Add(i2); }
                        else { tris.Add(i0); tris.Add(i2); tris.Add(i1); tris.Add(i1); tris.Add(i2); tris.Add(i3); }
                    }
            }
        }

        /// <summary>A flat quad facing up (the contact shadow).</summary>
        public void Quad(Vector3 center, float size, int sub = 0)
        {
            var tris = Sub(sub);
            int s = _v.Count;
            float h = size * 0.5f;
            _v.Add(center + new Vector3(-h, 0, -h)); _v.Add(center + new Vector3(h, 0, -h)); _v.Add(center + new Vector3(-h, 0, h)); _v.Add(center + new Vector3(h, 0, h));
            for (int i = 0; i < 4; i++) _n.Add(Vector3.up);
            _uv.Add(new Vector2(0, 0)); _uv.Add(new Vector2(1, 0)); _uv.Add(new Vector2(0, 1)); _uv.Add(new Vector2(1, 1));
            tris.Add(s); tris.Add(s + 2); tris.Add(s + 1); tris.Add(s + 1); tris.Add(s + 2); tris.Add(s + 3);
        }

        public Mesh Save(string name, bool lightmapUV)
        {
            var mesh = new Mesh { name = name };
            if (_v.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(_v); mesh.SetNormals(_n); mesh.SetUVs(0, _uv);
            mesh.subMeshCount = Mathf.Max(1, _sub.Count);
            for (int i = 0; i < _sub.Count; i++) mesh.SetTriangles(_sub[i], i);
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            if (lightmapUV)
            {
                UnwrapParam.SetDefaults(out var p);
                p.hardAngle = 70f; p.packMargin = 0.01f; p.angleError = 0.08f; p.areaError = 0.15f;
                Unwrapping.GenerateSecondaryUVSet(mesh, p);
            }
            mesh.UploadMeshData(false);
            return SaveMesh(mesh, name);
        }
    }

    public static Mesh SaveMesh(Mesh mesh, string name)
    {
        string path = MeshDir + "/" + name + ".asset";
        var old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (old != null) { EditorUtility.CopySerialized(mesh, old); EditorUtility.SetDirty(old); return old; }
        AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }

    static readonly Dictionary<Mesh, Mesh> s_Smooth = new Dictionary<Mesh, Mesh>();
    public static void ResetCache() { s_Smooth.Clear(); }

    /// <summary>A copy of a flat-shaded mesh with angle-weighted smooth normals: a corner takes the area-weighted normals of every face at its position within <paramref name="angle"/> degrees of its own face.</summary>
    public static Mesh Smooth(Mesh src, float angle = 60f)
    {
        if (s_Smooth.TryGetValue(src, out var done)) return done;
        var m = Object.Instantiate(src);
        m.name = "smooth_" + src.name;
        Vector3[] v = m.vertices; int[] t = m.triangles; Vector3[] on = m.normals;
        bool hasN = on != null && on.Length == v.Length;
        var key = new Dictionary<Vector3Int, List<int>>();   // faces at each welded position
        var fn = new Vector3[t.Length / 3]; var fa = new float[fn.Length];
        Vector3Int K(Vector3 p) { return new Vector3Int(Mathf.RoundToInt(p.x * 2000f), Mathf.RoundToInt(p.y * 2000f), Mathf.RoundToInt(p.z * 2000f)); }
        for (int f = 0; f < fn.Length; f++)
        {
            Vector3 c = Vector3.Cross(v[t[f * 3 + 1]] - v[t[f * 3]], v[t[f * 3 + 2]] - v[t[f * 3]]);
            fa[f] = c.magnitude; fn[f] = fa[f] > 1e-12f ? c / fa[f] : Vector3.up;
            // the authored normals say which side is out (some KayKit pieces are wound the other way): face normals follow them
            if (hasN && Vector3.Dot(fn[f], on[t[f * 3]] + on[t[f * 3 + 1]] + on[t[f * 3 + 2]]) < 0f) fn[f] = -fn[f];
            for (int k = 0; k < 3; k++)
            {
                var kk = K(v[t[f * 3 + k]]);
                if (!key.TryGetValue(kk, out var l)) key[kk] = l = new List<int>();
                l.Add(f);
            }
        }
        // each vertex's own face normal: the faces that use this exact vertex index
        var own = new Vector3[v.Length];
        for (int f = 0; f < fn.Length; f++) for (int k = 0; k < 3; k++) own[t[f * 3 + k]] += fn[f] * fa[f];
        float cos = Mathf.Cos(angle * Mathf.Deg2Rad);
        var n = new Vector3[v.Length];
        for (int i = 0; i < v.Length; i++)
        {
            Vector3 o = hasN && on[i].sqrMagnitude > 1e-12f ? on[i].normalized : own[i].sqrMagnitude > 1e-16f ? own[i].normalized : Vector3.up;
            Vector3 sum = Vector3.zero;
            if (key.TryGetValue(K(v[i]), out var faces))
                foreach (int f in faces) if (Vector3.Dot(fn[f], o) >= cos) sum += fn[f] * fa[f];
            n[i] = sum.sqrMagnitude > 1e-16f ? sum.normalized : o;
        }
        // safety: a mesh whose new normals are not finite, or that is not on the list, keeps its own (a black piece is worse than a faceted one)
        int bad = 0;
        for (int i = 0; i < n.Length; i++)
            if (float.IsNaN(n[i].x) || float.IsNaN(n[i].y) || float.IsNaN(n[i].z)) bad++;
        // only the pieces seen to shade right when smoothed (trees, bushes); cars, hydrant, grass tufts and bins shaded black in the slice renders and stay as they are
        string sn = src.name;
        bool listed = sn.StartsWith("Tree_") || sn.StartsWith("Bush_2") || sn.StartsWith("Bush_4");
        if (!listed) bad = Mathf.Max(bad, 1);
        if (bad > 0 || !hasN)
        {
            Debug.Log("WT_SLICE12 smooth skipped " + src.name + " (" + bad + " of " + n.Length + " normals off)");
            Object.DestroyImmediate(m);
            s_Smooth[src] = src;
            return src;
        }
        m.normals = n;
        m.RecalculateTangents();
        var saved = SaveMesh(m, m.name);
        s_Smooth[src] = saved;
        return saved;
    }

    // ---------- objects ----------

    public static GameObject Object3D(string name, Transform parent, Mesh mesh, Material[] mats, bool lightmapped, bool castShadows = true, float lightmapScale = 1f)
    {
        var g = new GameObject(name);
        g.transform.SetParent(parent, false);
        g.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = g.AddComponent<MeshRenderer>();
        r.sharedMaterials = mats;
        r.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
        Static(g, lightmapped, lightmapScale);
        return g;
    }

    /// <summary>Scenery: contributes to the bake and is seen by the reflection probe; lit from lightmaps (own meshes with UV2) or from the probes.</summary>
    public static void Static(GameObject g, bool lightmapped, float lightmapScale = 1f)
    {
        GameObjectUtility.SetStaticEditorFlags(g, StaticEditorFlags.ContributeGI | StaticEditorFlags.ReflectionProbeStatic);
        var r = g.GetComponent<MeshRenderer>();
        if (r == null) return;
        r.receiveGI = lightmapped ? ReceiveGI.Lightmaps : ReceiveGI.LightProbes;
        r.lightProbeUsage = LightProbeUsage.BlendProbes;
        if (lightmapped) r.scaleInLightmap = lightmapScale;
    }
}
