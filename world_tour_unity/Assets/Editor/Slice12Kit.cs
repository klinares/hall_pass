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
            // 12.2 (lead, 2026-11-30): normal maps and masks at 512 crunched (DXT5nm q85, DXT5 q70), albedo 1024 crunched: the same settings as
            // Town12Builder.ImportTownTextures, so the slice and the town no longer undo each other's import
            int size = blob ? 128 : normal || mask ? 512 : 1024;
            var fmt = normal || mask || blob ? TextureImporterFormat.DXT5Crunched : TextureImporterFormat.DXT1Crunched;
            var cur = ti.GetPlatformTextureSettings("WebGL");
            if (cur.overridden && cur.maxTextureSize == size && cur.format == fmt && ti.maxTextureSize == size && ti.textureType == (normal ? TextureImporterType.NormalMap : TextureImporterType.Default)
                && ti.sRGBTexture == !(normal || mask)) continue;   // already set (re-runs skip the slow crunch import)
            ti.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            ti.sRGBTexture = !(normal || mask);
            ti.alphaSource = mask || blob ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
            ti.alphaIsTransparency = blob;
            ti.mipmapEnabled = true;
            ti.wrapMode = blob ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
            ti.anisoLevel = blob ? 1 : 4;
            ti.maxTextureSize = size;
            ti.textureCompression = TextureImporterCompression.Compressed;
            ti.crunchedCompression = false;
            var web = new TextureImporterPlatformSettings
            {
                name = "WebGL", overridden = true, maxTextureSize = size,
                format = fmt,
                compressionQuality = normal ? 85 : mask ? 70 : 60,
                textureCompression = TextureImporterCompression.Compressed,
            };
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

        /// <summary>
        /// 12.2 (TOWN12b, additive): <see cref="Sheet"/> with u running ALONG the rows (arc length from the first column, starting at the first point's
        /// position along the row), so a striped cloth keeps its stripes across the awning whichever way it faces (Sheet takes u from world x, so on an
        /// awning facing east or west every stripe ran together). v, normals, thickness and winding as in Sheet; Sheet itself is unchanged.
        /// </summary>
        public void SheetArc(Vector3[,] grid, float t, int sub, float uvScaleU, float uvScaleV)
        {
            int nu = grid.GetLength(0), nv = grid.GetLength(1);
            var uu = new float[nu, nv];
            for (int j = 0; j < nv; j++)
            {
                Vector3 dir = grid[nu - 1, j] - grid[0, j];
                dir = dir.sqrMagnitude > 1e-8f ? dir.normalized : Vector3.right;
                float acc = Vector3.Dot(grid[0, j], dir);
                for (int i = 0; i < nu; i++) { if (i > 0) acc += (grid[i, j] - grid[i - 1, j]).magnitude; uu[i, j] = acc; }
            }
            var tris = Sub(sub);
            for (int side = 0; side < 2; side++)
            {
                int start = _v.Count;
                for (int j = 0; j < nv; j++)
                    for (int i = 0; i < nu; i++)
                    {
                        Vector3 du = grid[Mathf.Min(i + 1, nu - 1), j] - grid[Mathf.Max(i - 1, 0), j];
                        Vector3 dv = grid[i, Mathf.Min(j + 1, nv - 1)] - grid[i, Mathf.Max(j - 1, 0)];
                        Vector3 n = Vector3.Cross(du, dv).normalized;
                        if (side == 1) n = -n;
                        _v.Add(grid[i, j] + n * (t * 0.5f));
                        _n.Add(n);
                        float along = 0f;
                        for (int k = 1; k <= j; k++) along += (grid[i, k] - grid[i, k - 1]).magnitude;
                        _uv.Add(new Vector2(uu[i, j] * uvScaleU, along * uvScaleV));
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

        // ---------- 12 TOWN12 additions (additive: lathe, extrude, strip, save into another folder) ----------

        /// <summary>
        /// A surface of revolution about the local y axis of <paramref name="m"/>: <paramref name="prof"/> holds (radius, height) from the bottom up round the
        /// outside (a point given twice makes a crease). Smooth normals from the profile, UVs in metres (u round the rim, v along the profile). Cones, cylinders,
        /// domes, basins, columns, posts, trunks, octagonal roofs (seg 8), tori (a circle profile).
        /// </summary>
        /// <summary>FURN40: ready vertices, normals and triangles (Furn40Geo's parts), placed by <paramref name="m"/> (no uneven scale), UVs in metres.</summary>
        public void Raw(Matrix4x4 m, IList<Vector3> v, IList<Vector3> n, IList<int> t, int sub = 0)
        {
            var tris = Sub(sub);
            int start = _v.Count;
            for (int i = 0; i < v.Count; i++)
            {
                Vector3 wp = m.MultiplyPoint3x4(v[i]), wn = m.MultiplyVector(n[i]).normalized;
                _v.Add(wp); _n.Add(wn);
                _uv.Add(PlanarUV(World.MultiplyPoint3x4(wp), World.MultiplyVector(wn)));
            }
            for (int i = 0; i < t.Count; i++) tris.Add(start + t[i]);
        }

        public void Lathe(Matrix4x4 m, Vector2[] prof, int seg, int sub = 0)
        {
            int n = prof.Length;
            if (n < 2 || seg < 3) return;
            var tris = Sub(sub);
            var nrm2 = new Vector2[n]; var arc = new float[n];
            for (int i = 0; i < n; i++)
            {
                Vector2 prev = i > 0 && (prof[i - 1] - prof[i]).sqrMagnitude > 1e-12f ? prof[i - 1] : prof[i];
                Vector2 next = i < n - 1 && (prof[i + 1] - prof[i]).sqrMagnitude > 1e-12f ? prof[i + 1] : prof[i];
                Vector2 t = next - prev;
                Vector2 q = new Vector2(t.y, -t.x);
                nrm2[i] = q.sqrMagnitude > 1e-12f ? q.normalized : Vector2.up;
                if (i > 0) arc[i] = arc[i - 1] + (prof[i] - prof[i - 1]).magnitude;
            }
            float rMax = 0f; foreach (var p in prof) rMax = Mathf.Max(rMax, p.x);
            int start = _v.Count;
            for (int j = 0; j < n; j++)
                for (int k = 0; k <= seg; k++)
                {
                    float a = 2f * Mathf.PI * k / seg, c = Mathf.Cos(a), s = Mathf.Sin(a);
                    Vector3 p = new Vector3(prof[j].x * c, prof[j].y, prof[j].x * s);
                    Vector3 nn = new Vector3(nrm2[j].x * c, nrm2[j].y, nrm2[j].x * s);
                    _v.Add(m.MultiplyPoint3x4(p)); _n.Add(m.MultiplyVector(nn).normalized);
                    _uv.Add(new Vector2(a * Mathf.Max(0.05f, rMax), arc[j]));
                }
            int w = seg + 1;
            for (int j = 0; j < n - 1; j++)
                for (int k = 0; k < seg; k++)
                {
                    int a0 = start + j * w + k, b0 = a0 + 1, c0 = a0 + w, d0 = c0 + 1;
                    tris.Add(a0); tris.Add(c0); tris.Add(b0); tris.Add(b0); tris.Add(c0); tris.Add(d0);
                }
        }

        public void Lathe(Vector3 at, Vector2[] prof, int seg, int sub = 0) { Lathe(Matrix4x4.Translate(at), prof, seg, sub); }

        /// <summary>
        /// 12.2 (TOWN12c, additive): bends the normals of the vertices from index <paramref name="from"/> on toward the direction away from
        /// <paramref name="centre"/> by <paramref name="amount"/> (0..1). Foliage: a crown of many leaf balls then shades as one round mass.
        /// </summary>
        public void BendNormals(int from, Vector3 centre, float amount)
        {
            for (int i = Mathf.Max(0, from); i < _n.Count; i++)
            {
                Vector3 d = _v[i] - centre;
                if (d.sqrMagnitude < 1e-8f) continue;
                _n[i] = Vector3.Slerp(_n[i], d.normalized, amount).normalized;
            }
        }

        /// <summary>
        /// 12.2 (TOWN12d, additive): one quad (a leaf card) centred at <paramref name="c"/>, facing <paramref name="n"/>, its up along <paramref name="up"/>,
        /// <paramref name="w"/> by <paramref name="h"/>; every corner gets the normal <paramref name="nrm"/> (foliage: bent out from the crown); UVs 0..1
        /// (one whole texture per card). Meant for a double-sided cut-out material.
        /// </summary>
        public void Card(Vector3 c, Vector3 n, Vector3 up, float w, float h, Vector3 nrm, int sub = 0)
        {
            var tris = Sub(sub);
            Vector3 r = Vector3.Cross(up, n); if (r.sqrMagnitude < 1e-8f) r = Vector3.Cross(Vector3.right, n);
            r.Normalize(); Vector3 u = Vector3.Cross(n, r).normalized;
            int s = _v.Count;
            _v.Add(c - r * (w * 0.5f) - u * (h * 0.5f)); _v.Add(c + r * (w * 0.5f) - u * (h * 0.5f));
            _v.Add(c - r * (w * 0.5f) + u * (h * 0.5f)); _v.Add(c + r * (w * 0.5f) + u * (h * 0.5f));
            Vector3 nn = nrm.sqrMagnitude > 1e-8f ? nrm.normalized : n.normalized;
            for (int i = 0; i < 4; i++) _n.Add(nn);
            _uv.Add(new Vector2(0, 0)); _uv.Add(new Vector2(1, 0)); _uv.Add(new Vector2(0, 1)); _uv.Add(new Vector2(1, 1));
            tris.Add(s); tris.Add(s + 2); tris.Add(s + 1); tris.Add(s + 1); tris.Add(s + 2); tris.Add(s + 3);
        }

        /// <summary>
        /// 12.2 (TOWN12d, additive): pushes the vertices from index <paramref name="from"/> on in or out along their normals by a smooth noise of their
        /// position (<paramref name="amount"/> metres at most, <paramref name="freq"/> waves a metre): round leaf masses become irregular, lumpy clumps.
        /// Positions that coincide move together, so lathe seams and poles stay closed. No new vertices.
        /// </summary>
        public void Lumps(int from, float amount, float freq, float seed)
        {
            for (int i = Mathf.Max(0, from); i < _v.Count; i++)
            {
                Vector3 v = _v[i];
                float k = Mathf.Sin(v.x * freq + seed) * Mathf.Sin(v.y * freq * 1.3f + seed * 0.7f) * Mathf.Sin(v.z * freq * 0.9f + seed * 1.9f)
                        + 0.5f * Mathf.Sin((v.x + v.z) * freq * 2.1f + v.y * freq * 1.7f + seed);
                _v[i] = v + _n[i] * (amount * k / 1.5f);
            }
        }

        /// <summary>
        /// 12.2 (TOWN12e, additive): fits the UVs of the vertices from index <paramref name="from"/> on into the rectangle <paramref name="r"/> (their
        /// current min..max goes to r's min..max), so one piece takes one tile of an atlas: a ball's lathe UVs (round, up) cover the tile once.
        /// </summary>
        public void FitUV(int from, Rect r)
        {
            from = Mathf.Max(0, from);
            if (from >= _uv.Count) return;
            Vector2 mn = _uv[from], mx = _uv[from];
            for (int i = from + 1; i < _uv.Count; i++) { mn = Vector2.Min(mn, _uv[i]); mx = Vector2.Max(mx, _uv[i]); }
            float sx = Mathf.Max(1e-5f, mx.x - mn.x), sy = Mathf.Max(1e-5f, mx.y - mn.y);
            for (int i = from; i < _uv.Count; i++)
            {
                Vector2 q = _uv[i];
                _uv[i] = new Vector2(r.xMin + (q.x - mn.x) / sx * r.width, r.yMin + (q.y - mn.y) / sy * r.height);
            }
        }

        /// <summary>12.2 (TOWN12e, additive): the finished mesh without saving it (callers combine several into one mesh with sub-meshes).</summary>
        public Mesh Build(string name, bool lightmapUV) { return Finish(name, lightmapUV); }

        /// <summary>A sphere (or a squashed one with <paramref name="scale"/>), smooth, as a lathe.</summary>
        public void Ball(Vector3 at, Vector3 scale, int seg = 12, int sub = 0)
        {
            int rings = Mathf.Max(4, seg / 2);
            var prof = new Vector2[rings + 1];
            for (int i = 0; i <= rings; i++) { float a = -Mathf.PI / 2f + Mathf.PI * i / rings; prof[i] = new Vector2(Mathf.Cos(a) * 0.5f, Mathf.Sin(a) * 0.5f); }
            prof[0].x = 0f; prof[rings].x = 0f;
            Lathe(Matrix4x4.TRS(at, Quaternion.identity, scale), prof, seg, sub);
        }

        /// <summary>A convex polygon (local XY, counter-clockwise seen from +z) extruded <paramref name="depth"/> along local z, centred; flat faces (gable ends, house bodies, signs).</summary>
        public void Extrude(Matrix4x4 m, Vector2[] poly, float depth, int sub = 0)
        {
            var tris = Sub(sub);
            int n = poly.Length; float h = depth * 0.5f;
            for (int side = 0; side < 2; side++)
            {
                float z = side == 0 ? h : -h;
                Vector3 nn = m.MultiplyVector(new Vector3(0, 0, side == 0 ? 1 : -1)).normalized;
                int st = _v.Count;
                for (int i = 0; i < n; i++)
                {
                    Vector3 wp = m.MultiplyPoint3x4(new Vector3(poly[i].x, poly[i].y, z));
                    _v.Add(wp); _n.Add(nn); _uv.Add(PlanarUV(World.MultiplyPoint3x4(wp), World.MultiplyVector(nn)));
                }
                for (int i = 1; i < n - 1; i++)
                {
                    if (side == 0) { tris.Add(st); tris.Add(st + i); tris.Add(st + i + 1); }
                    else { tris.Add(st); tris.Add(st + i + 1); tris.Add(st + i); }
                }
            }
            for (int i = 0; i < n; i++)
            {
                Vector2 p0 = poly[i], p1 = poly[(i + 1) % n], d = p1 - p0;
                Vector3 nn = m.MultiplyVector(new Vector3(d.y, -d.x, 0).normalized).normalized;
                int st = _v.Count;
                foreach (var q in new[] { new Vector3(p0.x, p0.y, h), new Vector3(p1.x, p1.y, h), new Vector3(p0.x, p0.y, -h), new Vector3(p1.x, p1.y, -h) })
                {
                    Vector3 wp = m.MultiplyPoint3x4(q);
                    _v.Add(wp); _n.Add(nn); _uv.Add(PlanarUV(World.MultiplyPoint3x4(wp), World.MultiplyVector(nn)));
                }
                // A = st, B = st + 1, C = st + 2, D = st + 3: (A, C, B), (B, C, D) face outward
                tris.Add(st); tris.Add(st + 2); tris.Add(st + 1); tris.Add(st + 1); tris.Add(st + 2); tris.Add(st + 3);
            }
        }

        /// <summary>
        /// A flat band along a path in the ground plane (paths, curved paving bands, kerbs): top at <paramref name="yTop"/>, width <paramref name="width"/>,
        /// and, when <paramref name="height"/> &gt; 0, two side walls going down that far. UVs planar in world metres. <paramref name="closed"/> joins the ends.
        /// </summary>
        public void Strip(IList<Vector3> pts, float width, float yTop, float height = 0f, int sub = 0, bool closed = false)
        {
            var tris = Sub(sub);
            int n = pts.Count;
            if (n < 2) return;
            var L = new Vector3[n]; var R = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                Vector3 a = closed ? pts[(i - 1 + n) % n] : pts[Mathf.Max(0, i - 1)], b = closed ? pts[(i + 1) % n] : pts[Mathf.Min(n - 1, i + 1)];
                Vector3 t = b - a; t.y = 0f; t = t.sqrMagnitude > 1e-12f ? t.normalized : Vector3.forward;
                Vector3 right = new Vector3(t.z, 0f, -t.x);
                Vector3 c = new Vector3(pts[i].x, yTop, pts[i].z);
                L[i] = c - right * (width * 0.5f); R[i] = c + right * (width * 0.5f);
            }
            int segs = closed ? n : n - 1;
            int st = _v.Count;
            for (int i = 0; i < n; i++)
            {
                _v.Add(L[i]); _n.Add(Vector3.up); _uv.Add(PlanarUV(World.MultiplyPoint3x4(L[i]), Vector3.up));
                _v.Add(R[i]); _n.Add(Vector3.up); _uv.Add(PlanarUV(World.MultiplyPoint3x4(R[i]), Vector3.up));
            }
            for (int i = 0; i < segs; i++)
            {
                int i1 = (i + 1) % n;
                int l0 = st + i * 2, r0 = l0 + 1, l1 = st + i1 * 2, r1 = l1 + 1;
                tris.Add(l0); tris.Add(l1); tris.Add(r0); tris.Add(r0); tris.Add(l1); tris.Add(r1);
            }
            if (height <= 0f) return;
            for (int side = 0; side < 2; side++)
            {
                var P = side == 0 ? R : L;
                int s0 = _v.Count;
                for (int i = 0; i < n; i++)
                {
                    Vector3 a = closed ? pts[(i - 1 + n) % n] : pts[Mathf.Max(0, i - 1)], b = closed ? pts[(i + 1) % n] : pts[Mathf.Min(n - 1, i + 1)];
                    Vector3 t = b - a; t.y = 0f; t = t.sqrMagnitude > 1e-12f ? t.normalized : Vector3.forward;
                    Vector3 nn = new Vector3(t.z, 0f, -t.x) * (side == 0 ? 1f : -1f);
                    Vector3 top = P[i], bot = P[i] - new Vector3(0, height, 0);
                    _v.Add(top); _n.Add(nn); _uv.Add(PlanarUV(World.MultiplyPoint3x4(top), nn));
                    _v.Add(bot); _n.Add(nn); _uv.Add(PlanarUV(World.MultiplyPoint3x4(bot), nn));
                }
                for (int i = 0; i < segs; i++)
                {
                    int i1 = (i + 1) % n;
                    int t0 = s0 + i * 2, b0 = t0 + 1, t1 = s0 + i1 * 2, b1 = t1 + 1;
                    if (side == 0) { tris.Add(t0); tris.Add(t1); tris.Add(b0); tris.Add(t1); tris.Add(b1); tris.Add(b0); }
                    else { tris.Add(t0); tris.Add(b0); tris.Add(t1); tris.Add(t1); tris.Add(b0); tris.Add(b1); }
                }
            }
        }

        /// <summary>Like <see cref="Save"/>, but the mesh asset goes into <paramref name="dir"/> (TOWN12 keeps its meshes out of the slice's MeshDir, which the slice builder empties).</summary>
        public Mesh SaveTo(string dir, string name, bool lightmapUV)
        {
            return SaveMeshTo(Finish(name, lightmapUV), dir, name);
        }

        public Mesh Save(string name, bool lightmapUV)
        {
            return SaveMesh(Finish(name, lightmapUV), name);
        }

        Mesh Finish(string name, bool lightmapUV)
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
            return mesh;
        }
    }

    public static Mesh SaveMesh(Mesh mesh, string name)
    {
        return SaveMeshTo(mesh, MeshDir, name);
    }

    public static Mesh SaveMeshTo(Mesh mesh, string dir, string name)
    {
        string path = dir + "/" + name + ".asset";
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
