// Phase 12.3 (V12B): the buildings and props the rooftop, the club and the theater share. Part of V12B (Venue12BKit.cs). Rounded forms only; PBR materials from the CC0 sets in Art12/Textures.
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using RMB = Slice12Kit.RMB;

public static partial class V12B
{
    public const string TexOut = VDir + "/Textures";

    static Texture2D SaveTex(string name, Color32[] px, int w, int h, bool srgb = true)
    {
        Folder(TexOut);
        string path = TexOut + "/" + name + ".png";
        var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
        t.SetPixels32(px);
        File.WriteAllBytes(path, t.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(t);
        AssetDatabase.ImportAsset(path);
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.sRGBTexture = srgb; imp.wrapMode = TextureWrapMode.Repeat; imp.mipmapEnabled = true; imp.filterMode = FilterMode.Trilinear; imp.anisoLevel = 4;
        imp.maxTextureSize = Mathf.Max(w, h);
        imp.textureCompression = TextureImporterCompression.Compressed;
        imp.alphaSource = TextureImporterAlphaSource.None;
        imp.npotScale = TextureImporterNPOTScale.None;
        imp.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = "WebGL", overridden = true, maxTextureSize = Mathf.Max(w, h), format = TextureImporterFormat.DXT1Crunched, compressionQuality = 50, textureCompression = TextureImporterCompression.Compressed });
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    /// <summary>
    /// A tower facade material: a 12 m x 12.8 m tile (10 columns of 1.2 m, 4 storeys of 3.2 m) with framed windows, sills, slab lines and a share of lit windows (an emission map).
    /// Generated here (no outside source). <paramref name="lit"/> is the share of windows that glow; <paramref name="paneOff"/> the dark glass.
    /// </summary>
    public static Material FacadeMat(string name, string wall, string frame, string paneOff, string paneOn, float lit, int seed, float emission = 2.2f, float brickLines = 0f, float smooth = 0.25f)
    {
        const int w = 256, h = 256, cols = 10, rows = 4;
        var pa = new Color32[w * h]; var pe = new Color32[w * h];
        Color cw = Hex(wall), cf = Hex(frame), off = Hex(paneOff), on = Hex(paneOn);
        var rng = new System.Random(seed);
        float cw2 = w / (float)cols; int rh = h / rows;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float n = 0.94f + 0.06f * (float)rng.NextDouble();
                float course = brickLines > 0f && (y % 8 < 1 || ((x + (y / 8 % 2) * 8) % 16) < 1) ? 1f - brickLines : 1f;
                float slab = (y % rh) < 3 || (y % rh) > rh - 3 ? 0.88f : 1f;
                pa[y * w + x] = cw * (n * course * slab); pe[y * w + x] = Color.black;
            }
        for (int r = 0; r < rows; r++)
            for (int c = 0; c < cols; c++)
            {
                bool isLit = rng.NextDouble() < lit;
                int x0 = Mathf.RoundToInt(c * cw2 + cw2 * 0.22f), x1 = Mathf.RoundToInt(c * cw2 + cw2 * 0.78f), y0 = r * rh + rh * 20 / 100, y1 = r * rh + rh * 80 / 100;
                bool blind = rng.NextDouble() < 0.3;
                int blindTo = y1 - (int)((y1 - y0) * (0.25 + 0.5 * rng.NextDouble()));
                Color pane = isLit ? Color.Lerp(on, Color.white, 0.15f) : off * (0.75f + 0.5f * (float)rng.NextDouble());
                for (int y = y0 - 2; y <= y1 + 2; y++)
                    for (int x = x0 - 2; x <= x1 + 2; x++)
                    {
                        bool inside = x >= x0 && x <= x1 && y >= y0 && y <= y1;
                        Color col;
                        if (inside)
                        {
                            float g = 1f - 0.25f * (y - y0) / Mathf.Max(1, y1 - y0);
                            col = pane * (isLit ? 1f : g);
                            if (blind && y > blindTo) col = Color.Lerp(col, Hex("#e8d8c0") * (isLit ? 0.9f : 0.5f), 0.7f);
                            if (Mathf.Abs(x - (x0 + x1) / 2) <= 0) col = cf * 0.95f;   // mullion
                            if (isLit) pe[y * w + x] = col;
                        }
                        else col = y < y0 - 0 && y >= y0 - 2 || y > y1 ? cf * 1.05f : cf;
                        if (!inside && y > y1) col = cf * 1.1f;   // sill
                        pa[y * w + x] = col;
                    }
            }
        var alb = SaveTex("v12_" + name + "_a", pa, w, h);
        var em = SaveTex("v12_" + name + "_e", pe, w, h);
        var m = Tex("fac_" + name, alb, Color.white, 12f, smooth, em, new Color(emission, emission, emission));
        m.SetTextureScale("_BaseMap", new Vector2(1f / 12f, 1f / 12.8f));
        EditorUtility.SetDirty(m);
        return m;
    }

    public sealed class Tint { public Material wall, trim, roof, metal, glass; }

    /// <summary>
    /// A city tower: the facade box (the facade material's windows at their real size), a rounded cornice, a roof with a parapet and clutter (water tank, HVAC boxes, an antenna with a
    /// beacon) and, for taller ones, a setback. Local +z is the face the camera sees. Not lightmapped (probe/ambient lit, fog melts the far ones).
    /// </summary>
    public static void Tower(Grp walls, Grp trims, Vector3 baseCenter, float w, float h, float d, Material facade, Material trim, Material roofMat, Material metal, Material tank, Material beacon, System.Random rng, bool crown = true, float yaw = 0f, float round = 0.06f)
    {
        Quaternion q = Quaternion.Euler(0, yaw, 0);
        Matrix4x4 xf(Vector3 local) { return Matrix4x4.TRS(baseCenter + q * local, q, Vector3.one); }
        walls.Box(facade, xf(new Vector3(0, h / 2f, 0)), new Vector3(w, h, d), round);
        // cornice and parapet
        trims.Box(trim, xf(new Vector3(0, h + 0.18f, 0)), new Vector3(w + 0.5f, 0.36f, d + 0.5f), round * 1.6f);
        trims.Box(trim, xf(new Vector3(0, h + 0.55f, 0)), new Vector3(w + 0.15f, 0.4f, d + 0.15f), round * 1.3f);
        trims.Box(roofMat, xf(new Vector3(0, h + 0.4f, 0)), new Vector3(w - 0.5f, 0.2f, d - 0.5f), round * 0.6f);
        if (!crown) return;
        // roof clutter
        int n = 1 + rng.Next(3);
        for (int i = 0; i < n; i++)
        {
            float x = ((float)rng.NextDouble() - 0.5f) * (w - 3f), z = ((float)rng.NextDouble() - 0.5f) * (d - 3f);
            int kind = rng.Next(3);
            if (kind == 0)
            {   // water tank on legs
                float r = 1.0f + (float)rng.NextDouble() * 0.5f;
                for (int k = 0; k < 4; k++) trims.Rod(metal, baseCenter + q * new Vector3(x + (k % 2 - 0.5f) * r * 1.2f, h + 0.6f, z + (k / 2 - 0.5f) * r * 1.2f), baseCenter + q * new Vector3(x + (k % 2 - 0.5f) * r * 1.2f, h + 2.2f, z + (k / 2 - 0.5f) * r * 1.2f), 0.07f, 6);
                trims.Cyl(tank, baseCenter + q * new Vector3(x, h + 3.0f, z), r, 1.6f, 14, 0.05f);
                trims.Cyl(roofMat, baseCenter + q * new Vector3(x, h + 3.95f, z), r * 0.5f, 0.5f, 14, 0.04f);
            }
            else if (kind == 1)
            {   // HVAC and stair-head boxes
                trims.Box(metal, xf(new Vector3(x, h + 1.0f, z)), new Vector3(2.2f + (float)rng.NextDouble() * 1.5f, 1.2f, 1.6f + (float)rng.NextDouble()), 0.07f);
                trims.Cyl(metal, baseCenter + q * new Vector3(x + 0.4f, h + 1.75f, z), 0.4f, 0.3f, 12, 0.04f);
            }
            else
            {   // an antenna mast with a beacon
                trims.Rod(metal, baseCenter + q * new Vector3(x, h + 0.4f, z), baseCenter + q * new Vector3(x, h + 5.5f, z), 0.07f, 6);
                trims.Rod(metal, baseCenter + q * new Vector3(x - 0.7f, h + 4.6f, z), baseCenter + q * new Vector3(x + 0.7f, h + 4.6f, z), 0.04f, 6);
                trims.Ball(beacon, baseCenter + q * new Vector3(x, h + 5.6f, z), new Vector3(0.3f, 0.3f, 0.3f), 8);
            }
        }
        // a setback on the taller ones
        if (h > 22f && rng.NextDouble() < 0.7)
        {
            float sh = 3f + (float)rng.NextDouble() * 5f, sw = w * 0.62f, sd = d * 0.62f;
            walls.Box(facade, xf(new Vector3(0, h + 0.7f + sh / 2f, 0)), new Vector3(sw, sh, sd), 0.06f);
            trims.Box(trim, xf(new Vector3(0, h + 0.7f + sh + 0.2f, 0)), new Vector3(sw + 0.4f, 0.4f, sd + 0.4f), 0.1f);
        }
    }

    /// <summary>A church or town-hall landmark: nave with a gable roof, a bell tower with a pointed spire and a clock.</summary>
    public static void Church(Grp walls, Grp trims, Vector3 at, float yaw, Material wall, Material roof, Material trim, Material gold, Material glassLit)
    {
        Quaternion q = Quaternion.Euler(0, yaw, 0);
        Matrix4x4 xf(Vector3 l) { return Matrix4x4.TRS(at + q * l, q, Vector3.one); }
        Vector3 P(float x, float y, float z) { return at + q * new Vector3(x, y, z); }
        walls.Box(wall, xf(new Vector3(0, 6f, 0)), new Vector3(10f, 12f, 22f), 0.08f);                     // nave
        // gable roof along z: triangle in local XY extruded along local z
        var tri = new[] { new Vector2(-5.8f, 0f), new Vector2(5.8f, 0f), new Vector2(0f, 5.5f) };
        walls.Extrude(roof, Matrix4x4.TRS(P(0, 12f, 0), q, Vector3.one), tri, 22.6f);
        // bell tower at the front
        walls.Box(wall, xf(new Vector3(0, 11f, -13f)), new Vector3(6f, 22f, 6f), 0.08f);
        trims.Box(trim, xf(new Vector3(0, 22.2f, -13f)), new Vector3(6.8f, 0.8f, 6.8f), 0.1f);
        // pyramid spire (lathe with 4 sides)
        trims.Lathe(roof, P(0, 22.6f, -13f), new[] { new Vector2(0, 0), new Vector2(4.2f, 0), new Vector2(0.12f, 12f), new Vector2(0, 12.4f) }, 4, new Vector3(0, yaw + 45f, 0));
        trims.Rod(gold, P(0, 34.8f, -13f), P(0, 36.8f, -13f), 0.07f, 6);
        // clock faces (flat discs) on the street side
        trims.Cyl(trim, P(0, 17f, -16.05f), 1.4f, 0.2f, 20, 0.04f, new Vector3(90, yaw, 0));
        trims.Cyl(glassLit, P(0, 17f, -16.16f), 1.15f, 0.06f, 20, 0f, new Vector3(90, yaw, 0));
        // a rose window and a door arch on the front
        trims.Cyl(trim, P(0, 8.5f, -16.05f), 1.2f, 0.2f, 20, 0.04f, new Vector3(90, yaw, 0));
        trims.Cyl(glassLit, P(0, 8.5f, -16.16f), 0.95f, 0.06f, 20, 0f, new Vector3(90, yaw, 0));
        trims.Box(trim, xf(new Vector3(0, 2.2f, -16.1f)), new Vector3(2.4f, 4.4f, 0.3f), 0.1f);
        // buttresses down the nave
        for (int i = 0; i < 4; i++) foreach (float sx in new[] { -5.3f, 5.3f }) trims.Box(trim, xf(new Vector3(sx, 4f, -7f + i * 6f)), new Vector3(0.7f, 8f, 0.9f), 0.08f);
    }

    // ---------- furniture and props (rounded, PBR) ----------

    public static void Couch(Grp g, Material frame, Material cushion, Material leg, Vector3 at, float yaw, float width = 2.3f)
    {
        Quaternion q = Quaternion.Euler(0, yaw, 0);
        Matrix4x4 xf(Vector3 l) { return Matrix4x4.TRS(at + q * l, q, Vector3.one); }
        float hw = width / 2f;
        g.Box(frame, xf(new Vector3(0, 0.34f, 0)), new Vector3(width, 0.36f, 0.95f), 0.1f);                       // base
        g.Box(frame, xf(new Vector3(0, 0.78f, 0.36f)), new Vector3(width, 0.72f, 0.26f), 0.12f);                  // back
        foreach (float s in new[] { -1f, 1f }) g.Box(frame, xf(new Vector3(s * (hw - 0.12f), 0.58f, 0)), new Vector3(0.26f, 0.64f, 0.95f), 0.11f);   // arms
        int n = Mathf.Max(2, Mathf.RoundToInt((width - 0.5f) / 0.8f));
        float cw = (width - 0.56f) / n;
        for (int i = 0; i < n; i++)
        {
            float x = -hw + 0.28f + cw * (i + 0.5f);
            g.Box(cushion, xf(new Vector3(x, 0.6f, -0.04f)), new Vector3(cw - 0.03f, 0.2f, 0.72f), 0.08f);
            g.Box(cushion, xf(new Vector3(x, 0.92f, 0.2f)), new Vector3(cw - 0.03f, 0.5f, 0.2f), 0.09f);
        }
        foreach (float sx in new[] { -1f, 1f }) foreach (float sz in new[] { -1f, 1f }) g.Cyl(leg, at + q * new Vector3(sx * (hw - 0.15f), 0.08f, sz * 0.35f), 0.05f, 0.18f, 8, 0.01f);
    }

    public static void Armchair(Grp g, Material frame, Material cushion, Material leg, Vector3 at, float yaw) { Couch(g, frame, cushion, leg, at, yaw, 1.05f); }

    public static void RoundTable(Grp g, Material top, Material leg, Vector3 at, float radius, float height)
    {
        g.Cyl(top, at + Vector3.up * (height - 0.03f), radius, 0.06f, 22, 0.02f);
        g.Cyl(leg, at + Vector3.up * (height / 2f - 0.03f), 0.05f, height - 0.06f, 10, 0f);
        g.Cyl(leg, at + Vector3.up * 0.03f, radius * 0.45f, 0.06f, 16, 0.02f);
    }

    public static void Planter(Grp g, Material pot, Material soil, Vector3 at, float w, float d, float h)
    {
        g.Box(pot, at + Vector3.up * (h / 2f), new Vector3(w, h, d), 0.07f);
        g.Box(soil, at + Vector3.up * (h + 0.0f), new Vector3(w - 0.14f, 0.05f, d - 0.14f), 0.02f);
    }

    /// <summary>A street or roof lamp: base, fluted pole, bracket and a glowing globe (the globe material is emissive).</summary>
    public static void Lamp(Grp g, Material metal, Material globe, Vector3 at, float height = 4.2f, float arm = 0f, float armYaw = 0f)
    {
        g.Cyl(metal, at + Vector3.up * 0.18f, 0.2f, 0.36f, 14, 0.04f);
        g.Cyl(metal, at + Vector3.up * (height / 2f), 0.065f, height, 10, 0.01f);
        g.Cyl(metal, at + Vector3.up * 0.55f, 0.11f, 0.16f, 12, 0.03f);
        Vector3 top = at + Vector3.up * height;
        if (arm > 0f)
        {
            Vector3 end = top + Quaternion.Euler(0, armYaw, 0) * Vector3.forward * arm;
            g.Rod(metal, top, end + Vector3.up * 0.15f, 0.04f, 8);
            g.Ball(globe, end + Vector3.up * 0.05f, new Vector3(0.45f, 0.5f, 0.45f), 12);
            g.Cyl(metal, end + Vector3.up * 0.35f, 0.25f, 0.06f, 14, 0.02f);
        }
        else
        {
            g.Ball(globe, top + Vector3.up * 0.3f, new Vector3(0.5f, 0.55f, 0.5f), 12);
            g.Cyl(metal, top + Vector3.up * 0.65f, 0.28f, 0.06f, 14, 0.02f);
            g.Cyl(metal, top + Vector3.up * 0.02f, 0.14f, 0.06f, 12, 0.02f);
        }
    }

    /// <summary>A smooth car: lower body, cabin with glass, wheels with rims, lamps. Faces local +z (front) turned by yaw.</summary>
    public static void Car(Grp g, Material body, Material glass, Material tyre, Material rim, Material lamp, Material tail, Vector3 at, float yaw, float length = 4.1f, float width = 1.8f, bool taxi = false, Material roofSign = null)
    {
        Quaternion q = Quaternion.Euler(0, yaw, 0);
        Matrix4x4 xf(Vector3 l) { return Matrix4x4.TRS(at + q * l, q, Vector3.one); }
        float hl = length / 2f, hw = width / 2f;
        g.Box(body, xf(new Vector3(0, 0.62f, 0)), new Vector3(width, 0.6f, length), 0.22f);                          // lower body
        g.Box(body, xf(new Vector3(0, 0.98f, -0.12f)), new Vector3(width * 0.95f, 0.22f, length * 0.62f), 0.1f);   // shoulder
        g.Box(glass, xf(new Vector3(0, 1.2f, -0.2f)), new Vector3(width * 0.8f, 0.46f, length * 0.44f), 0.18f);     // glasshouse
        g.Box(body, xf(new Vector3(0, 1.47f, -0.2f)), new Vector3(width * 0.76f, 0.07f, length * 0.38f), 0.03f);       // roof
        foreach (float sx in new[] { -1f, 1f }) foreach (float sz in new[] { -1f, 1f })
        {
            Vector3 wp = at + q * new Vector3(sx * (hw - 0.04f), 0.36f, sz * (hl * 0.6f));
            g.Cyl(tyre, wp, 0.36f, 0.26f, 16, 0.07f, new Vector3(0, yaw, 90));
            g.Cyl(rim, wp + q * new Vector3(sx * 0.1f, 0, 0), 0.2f, 0.12f, 12, 0.02f, new Vector3(0, yaw, 90));
        }
        foreach (float sx in new[] { -1f, 1f })
        {
            g.Ball(lamp, at + q * new Vector3(sx * (hw - 0.3f), 0.72f, hl - 0.03f), new Vector3(0.3f, 0.2f, 0.12f), 8);
            g.Ball(tail, at + q * new Vector3(sx * (hw - 0.3f), 0.72f, -hl + 0.03f), new Vector3(0.3f, 0.16f, 0.1f), 8);
        }
        if (taxi && roofSign != null) g.Box(roofSign, xf(new Vector3(0, 1.66f, -0.2f)), new Vector3(0.7f, 0.2f, 0.28f), 0.07f);
    }

    public static void Bench(Grp g, Material wood, Material metal, Vector3 at, float yaw, float len = 1.8f)
    {
        Quaternion q = Quaternion.Euler(0, yaw, 0);
        Matrix4x4 xf(Vector3 l) { return Matrix4x4.TRS(at + q * l, q, Vector3.one); }
        for (int i = 0; i < 3; i++) g.Box(wood, xf(new Vector3(0, 0.46f, -0.18f + i * 0.17f)), new Vector3(len, 0.05f, 0.14f), 0.02f);
        for (int i = 0; i < 3; i++) g.Box(wood, xf(new Vector3(0, 0.7f + i * 0.14f, 0.3f)), new Vector3(len, 0.1f, 0.04f), 0.015f);
        foreach (float s in new[] { -1f, 1f }) { g.Box(metal, xf(new Vector3(s * (len / 2f - 0.1f), 0.24f, 0)), new Vector3(0.06f, 0.48f, 0.55f), 0.02f); g.Box(metal, xf(new Vector3(s * (len / 2f - 0.1f), 0.6f, 0.3f)), new Vector3(0.06f, 0.5f, 0.05f), 0.02f); }
    }

    /// <summary>A fabric awning on a slope: a sheet from the wall out and down, with a scalloped front edge. Local +z is the wall normal (outward).</summary>
    public static void Awning(Grp g, Material cloth, Material frame, Vector3 wallPoint, float yaw, float width, float depth, float drop = 0.7f)
    {
        Quaternion q = Quaternion.Euler(0, yaw, 0);
        var grid = new Vector3[7, 2];
        for (int i = 0; i < 7; i++)
        {
            float x = -width / 2f + width * i / 6f;
            grid[i, 0] = wallPoint + q * new Vector3(x, 0, 0);
            grid[i, 1] = wallPoint + q * new Vector3(x, -drop, depth);
        }
        g.Raw.SheetArc(grid, 0.03f, g.Sub(cloth), 1f, 1f);
        g.Rod(frame, wallPoint + q * new Vector3(-width / 2f, 0, 0), wallPoint + q * new Vector3(-width / 2f, -drop, depth), 0.025f, 6);
        g.Rod(frame, wallPoint + q * new Vector3(width / 2f, 0, 0), wallPoint + q * new Vector3(width / 2f, -drop, depth), 0.025f, 6);
    }

    public static void StringBulbs(Grp g, Material wire, Material bulb, Vector3 a, Vector3 b, float sag, float spacing = 0.7f, float bulbR = 0.07f, List<Vector3> lights = null)
    {
        int seg = Mathf.Max(6, Mathf.CeilToInt((b - a).magnitude / 0.5f));
        Vector3 prev = a;
        for (int i = 1; i <= seg; i++)
        {
            float s = i / (float)seg;
            Vector3 p = Vector3.Lerp(a, b, s) + Vector3.down * (sag * 4f * s * (1f - s));
            g.Rod(wire, prev, p, 0.012f, 5);
            prev = p;
        }
        int n = Mathf.Max(3, Mathf.RoundToInt((b - a).magnitude / spacing));
        for (int i = 1; i < n; i++)
        {
            float s = i / (float)n;
            Vector3 p = Vector3.Lerp(a, b, s) + Vector3.down * (sag * 4f * s * (1f - s) + 0.08f);
            g.Ball(bulb, p, new Vector3(bulbR * 1.6f, bulbR * 2.0f, bulbR * 1.6f), 8);
            if (lights != null && i % 3 == 0) lights.Add(p);
        }
    }

    /// <summary>The scene's World/ groups made empty of everything but what <paramref name="keep"/> says: used to take the old skyline out before the new one goes in.</summary>
    public static void ClearChildren(Transform t, Func<Transform, bool> keep = null)
    {
        var doomed = new List<GameObject>();
        foreach (Transform c in t) if (keep == null || !keep(c)) doomed.Add(c.gameObject);
        foreach (var g in doomed) UnityEngine.Object.DestroyImmediate(g);
    }

    /// <summary>The prefab instances in a tree by name, with their world poses; they are removed from the scene (the new look builds its own).</summary>
    public static List<(string name, Vector3 pos, float yaw, float scale)> TakeAway(Transform root, params string[] names)
    {
        var list = new List<(string, Vector3, float, float)>();
        var doomed = new List<GameObject>();
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
        {
            if (Array.IndexOf(names, t.name) < 0) continue;
            if (!PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject)) continue;
            list.Add((t.name, t.position, t.eulerAngles.y, t.lossyScale.x));
            doomed.Add(t.gameObject);
        }
        foreach (var g in doomed) UnityEngine.Object.DestroyImmediate(g);
        return list;
    }

    /// <summary>A shrub: an overlapping dome of leafy balls in a few greens (a planter bush, a hedge lump, a potted plant), optionally with a sprinkle of flowers.</summary>
    public static void Shrub(Grp g, Material[] leaves, Vector3 at, float size, System.Random rng, Material[] flowers = null)
    {
        int n = 6 + rng.Next(3);
        for (int i = 0; i < n; i++)
        {
            float a = (float)(rng.NextDouble() * Mathf.PI * 2), r = (float)rng.NextDouble() * size * 0.38f;
            float rad = size * (0.3f + 0.25f * (float)rng.NextDouble());
            float h = size * (0.35f + 0.5f * (float)rng.NextDouble() * (1f - r / (size * 0.5f)));
            g.Ball(leaves[rng.Next(leaves.Length)], at + new Vector3(Mathf.Cos(a) * r, h, Mathf.Sin(a) * r), new Vector3(rad * 2f, rad * 1.7f, rad * 2f), 10);
        }
        if (flowers != null)
            for (int i = 0; i < 7; i++)
            {
                float a = (float)(rng.NextDouble() * Mathf.PI * 2), r = size * (0.2f + 0.3f * (float)rng.NextDouble());
                g.Ball(flowers[rng.Next(flowers.Length)], at + new Vector3(Mathf.Cos(a) * r, size * (0.5f + 0.35f * (float)rng.NextDouble()), Mathf.Sin(a) * r), new Vector3(0.1f, 0.1f, 0.1f), 6);
            }
    }

    /// <summary>A round bistro table with two chairs.</summary>
    public static void Bistro(Grp g, Material top, Material metal, Material seat, Vector3 at, float yaw)
    {
        RoundTable(g, top, metal, at, 0.42f, 0.74f);
        Quaternion q = Quaternion.Euler(0, yaw, 0);
        foreach (float s in new[] { -1f, 1f })
        {
            Vector3 c = at + q * new Vector3(s * 0.62f, 0, 0);
            g.Cyl(seat, c + Vector3.up * 0.44f, 0.2f, 0.05f, 14, 0.015f);
            g.Cyl(metal, c + Vector3.up * 0.22f, 0.025f, 0.44f, 6, 0f);
            g.Box(seat, c + q * new Vector3(s * 0.19f, 0.7f, 0), new Vector3(0.04f, 0.4f, 0.36f), 0.015f, yaw);
            foreach (float sx in new[] { -1f, 1f }) g.Rod(metal, c + new Vector3(0, 0.02f, 0) + q * new Vector3(sx * 0.14f, 0, 0), c + new Vector3(0, 0.42f, 0) + q * new Vector3(sx * 0.17f, 0, 0), 0.015f, 5);
        }
    }

    /// <summary>A pergola: four posts, slatted roof beams and a fabric canopy.</summary>
    public static void Pergola(Grp g, Material post, Material beam, Material cloth, Vector3 at, float yaw, float w, float d, float h)
    {
        Quaternion q = Quaternion.Euler(0, yaw, 0);
        Vector3 P(float x, float y, float z) { return at + q * new Vector3(x, y, z); }
        foreach (float sx in new[] { -1f, 1f }) foreach (float sz in new[] { -1f, 1f })
            g.Box(post, Matrix4x4.TRS(P(sx * w / 2f, h / 2f, sz * d / 2f), q, Vector3.one), new Vector3(0.14f, h, 0.14f), 0.03f);
        foreach (float sz in new[] { -1f, 1f }) g.Box(beam, Matrix4x4.TRS(P(0, h + 0.08f, sz * d / 2f), q, Vector3.one), new Vector3(w + 0.5f, 0.16f, 0.14f), 0.03f);
        int n = Mathf.RoundToInt(w / 0.5f);
        for (int i = 0; i <= n; i++) g.Box(beam, Matrix4x4.TRS(P(-w / 2f + w * i / n, h + 0.2f, 0), q, Vector3.one), new Vector3(0.08f, 0.1f, d + 0.4f), 0.02f);
        g.Box(cloth, Matrix4x4.TRS(P(0, h + 0.28f, 0), q, Vector3.one), new Vector3(w - 0.1f, 0.03f, d + 0.1f), 0.01f);
    }
}
