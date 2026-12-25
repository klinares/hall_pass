// BAKE22 lettering: adds the French letters to the TextMesh Pro font assets the built game uses, IN PLACE (same asset, same GUID, same material, same atlas texture).
//
//   Unity.exe -batchmode -nographics -projectPath world_tour_unity -executeMethod FrenchGlyphs.DryRun -logFile <log>     writes nothing
//   Unity.exe -batchmode -nographics -projectPath world_tour_unity -executeMethod FrenchGlyphs.Apply  -logFile <log>     adds, checks, saves
//
// Apply turns an asset Dynamic for the moment of adding, then Static again (a Dynamic asset would be emptied by the next build: these have Clear Dynamic Data On Build).
// Every glyph, character and atlas pixel that was there before is compared afterwards; on any difference the asset file is put back as it was.
// Log lines WT_FRENCH_*. Exit code 0 only when every font is complete (Apply) or could be completed (DryRun).
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore;
using UnityEngine.TextCore.LowLevel;

public static class FrenchGlyphs
{
    /// <summary>French letters (as codes, so this file stays ASCII). The last one, capital OE, is what sentence case makes of a small oe.</summary>
    public static readonly int[] Codes =
    {
        0x00C0, 0x00C2, 0x00C7, 0x00C8, 0x00C9, 0x00CA, 0x00CB, 0x00CE, 0x00CF, 0x00D4, 0x00DB,
        0x00E0, 0x00E2, 0x00E7, 0x00E8, 0x00E9, 0x00EA, 0x00EB, 0x00EE, 0x00EF, 0x00F4, 0x00FB, 0x0153, 0x0152
    };

    public sealed class Target { public string Asset, Guid; }

    /// <summary>Varela Round (text) and Lilita One (buttons, labels) of the new interface, Courier Prime (their fallback and the TMP default) and its bold.</summary>
    public static readonly Target[] Targets =
    {
        new Target { Asset = "Assets/Fonts/VarelaRound/VarelaRound-Regular SDF.asset", Guid = "1d8451f1353d34e43bcd7eda37fbe455" },
        new Target { Asset = "Assets/Fonts/VarelaRound/LilitaOne-UI SDF.asset", Guid = "068b28230f392e84e97815a05e9948e7" },
        new Target { Asset = "Assets/Fonts/CourierPrime/CourierPrime-Regular SDF.asset", Guid = "df4f3e00e644d7d4e86285b5a047e006" },
        new Target { Asset = "Assets/Fonts/CourierPrime/CourierPrime-Bold SDF.asset", Guid = "79a907ff26fa11142ae0108de9b5940b" },
    };

    [MenuItem("World Tour/Fonts/French letters (dry run)")]
    public static void DryRun() { Run(false); }

    [MenuItem("World Tour/Fonts/French letters (add)")]
    public static void Apply() { Run(true); }

    static void Run(bool write)
    {
        int bad = 0;
        foreach (Target t in Targets)
        {
            try { if (!One(t, write)) bad++; }
            catch (Exception e) { bad++; Debug.LogError("WT_FRENCH_FAIL " + t.Asset + " " + e); }
        }
        Debug.Log("WT_FRENCH_" + (write ? "APPLY" : "DRYRUN") + " fonts=" + Targets.Length + " failed=" + bad);
        if (Application.isBatchMode) EditorApplication.Exit(bad == 0 ? 0 : 1);
    }

    static string Missing(TMP_FontAsset fa)
    {
        var have = new HashSet<uint>(fa.characterTable.Select(c => c.unicode));
        return new string(Codes.Where(c => !have.Contains((uint)c)).Select(c => (char)c).ToArray());
    }

    static string U(string s) { return string.Join(" ", s.Select(c => "U+" + ((int)c).ToString("X4"))); }

    static bool One(Target t, bool write)
    {
        var fa = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(t.Asset);
        if (fa == null) { Debug.LogError("WT_FRENCH_FAIL missing " + t.Asset); return false; }
        if (AssetDatabase.AssetPathToGUID(t.Asset) != t.Guid) { Debug.LogError("WT_FRENCH_FAIL guid changed " + t.Asset); return false; }
        if (fa.atlasPopulationMode != AtlasPopulationMode.Static) { Debug.LogError("WT_FRENCH_FAIL not static, look at it by hand: " + t.Asset); return false; }
        string need = Missing(fa);
        if (need.Length == 0) { Debug.Log("WT_FRENCH_OK already complete " + t.Asset); return true; }
        if (!Room(fa, t, need)) return false;
        return !write || Add(fa, t, need);
    }

    /// <summary>Reads the source font only: are the letters in it, and do their boxes fit (in rows) into the largest free rectangle of the atlas?</summary>
    static bool Room(TMP_FontAsset fa, Target t, string need)
    {
        string guid = new SerializedObject(fa).FindProperty("m_SourceFontFileGUID").stringValue;
        var ttf = AssetDatabase.LoadAssetAtPath<Font>(AssetDatabase.GUIDToAssetPath(guid));
        if (ttf == null) { Debug.LogError("WT_FRENCH_FAIL no source font for " + t.Asset); return false; }
        FontEngine.InitializeFontEngine();
        if (FontEngine.LoadFontFace(ttf, (int)fa.faceInfo.pointSize) != FontEngineError.Success) { Debug.LogError("WT_FRENCH_FAIL cannot load " + ttf.name); return false; }
        var lacks = new List<char>();
        var sizes = new List<Vector2Int>();
        foreach (char c in need)
        {
            if (!FontEngine.TryGetGlyphIndex(c, out uint gi) || gi == 0 || !FontEngine.TryGetGlyphWithUnicodeValue(c, GlyphLoadFlags.LOAD_NO_BITMAP, out Glyph g)) { lacks.Add(c); continue; }
            sizes.Add(new Vector2Int(Mathf.CeilToInt(g.metrics.width) + 2 * fa.atlasPadding + 2, Mathf.CeilToInt(g.metrics.height) + 2 * fa.atlasPadding + 2));
        }
        if (lacks.Count > 0) { Debug.LogError("WT_FRENCH_FAIL " + ttf.name + " lacks " + U(new string(lacks.ToArray()))); return false; }
        var free = new SerializedObject(fa).FindProperty("m_FreeGlyphRects");
        int bw = 0, bh = 0;
        for (int i = 0; i < free.arraySize; i++)
        {
            SerializedProperty r = free.GetArrayElementAtIndex(i);
            int w = r.FindPropertyRelative("m_Width").intValue, h = r.FindPropertyRelative("m_Height").intValue;
            if ((long)w * h > (long)bw * bh) { bw = w; bh = h; }
        }
        int x = 0, y = 0, row = 0;
        foreach (Vector2Int s in sizes.OrderByDescending(s => s.y))
        {
            if (x + s.x > bw) { x = 0; y += row; row = 0; }
            if (s.x > bw || y + s.y > bh) { Debug.LogError("WT_FRENCH_FAIL no room in " + t.Asset + " free " + bw + "x" + bh); return false; }
            x += s.x; row = Mathf.Max(row, s.y);
        }
        Debug.Log("WT_FRENCH_ROOM " + t.Asset + " add=" + need.Length + " (" + U(need) + ") largestFree=" + bw + "x" + bh + " rowsUse=" + (y + row));
        return true;
    }

    static void Readable(Texture2D tex, bool on)
    {
        var so = new SerializedObject(tex);
        so.FindProperty("m_IsReadable").boolValue = on;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static string Describe(Glyph g)
    {
        GlyphRect r = g.glyphRect; GlyphMetrics m = g.metrics;
        return string.Join(",", new float[] { r.x, r.y, r.width, r.height, m.width, m.height, m.horizontalBearingX, m.horizontalBearingY, m.horizontalAdvance, g.scale, g.atlasIndex }
            .Select(v => v.ToString("R", System.Globalization.CultureInfo.InvariantCulture)));
    }

    static bool Add(TMP_FontAsset fa, Target t, string need)
    {
        byte[] fileBefore = File.ReadAllBytes(t.Asset);
        Texture2D tex = fa.atlasTexture;
        Material material = fa.material;
        int width = tex.width, height = tex.height;
        var glyphsBefore = fa.glyphTable.ToDictionary(g => g.index, Describe);
        var charsBefore = fa.characterTable.ToDictionary(c => c.unicode, c => c.glyphIndex);
        var rects = fa.glyphTable.Select(g => g.glyphRect).ToArray();
        string fault = null;
        try
        {
            Readable(tex, true);
            byte[] pixels = tex.GetRawTextureData();
            string missing;
            fa.atlasPopulationMode = AtlasPopulationMode.Dynamic;
            try { fa.TryAddCharacters(need, out missing); }
            finally { fa.atlasPopulationMode = AtlasPopulationMode.Static; }

            byte[] after = tex.GetRawTextureData();
            if (!string.IsNullOrEmpty(missing)) fault = "not added " + U(missing);
            else if (Missing(fa).Length > 0) fault = "still missing " + U(Missing(fa));
            else if (fa.atlasTexture != tex || tex.width != width || tex.height != height || fa.atlasTextures.Length != 1) fault = "atlas changed";
            else if (fa.material != material) fault = "material changed";
            else if (after.Length != pixels.Length) fault = "atlas data length changed";
            else if (glyphsBefore.Any(p => !fa.glyphTable.Any(g => g.index == p.Key && Describe(g) == p.Value))) fault = "an old glyph moved";
            else if (charsBefore.Any(p => !fa.characterTable.Any(c => c.unicode == p.Key && c.glyphIndex == p.Value))) fault = "an old character changed";
            else
                foreach (GlyphRect r in rects)
                    for (int y = r.y; y < r.y + r.height && fault == null; y++)
                        for (int x = r.x; x < r.x + r.width; x++)
                            if (pixels[y * width + x] != after[y * width + x]) { fault = "old atlas pixels changed"; break; }
        }
        catch (Exception e) { fault = e.Message; Debug.LogException(e); }   // falls through to the put-back below, never a half-changed asset
        finally { Readable(tex, false); }

        if (fault == null)
        {
            EditorUtility.SetDirty(tex);
            EditorUtility.SetDirty(fa);
            AssetDatabase.SaveAssets();
            string text = File.ReadAllText(t.Asset);
            if (!text.Contains("m_AtlasPopulationMode: 0") || !text.Contains("m_SourceFontFile: {fileID: 0}")) fault = "saved file is not static or keeps the .ttf";
        }
        if (fault != null)
        {
            EditorUtility.ClearDirty(tex);
            EditorUtility.ClearDirty(fa);
            File.WriteAllBytes(t.Asset, fileBefore);
            AssetDatabase.ImportAsset(t.Asset, ImportAssetOptions.ForceUpdate);
            Debug.LogError("WT_FRENCH_FAIL " + t.Asset + " " + fault + " (file put back)");
            return false;
        }
        Debug.Log("WT_FRENCH_ADDED " + t.Asset + " characters=" + need.Length + " total=" + fa.characterTable.Count + " fileBytesAdded=" + (new FileInfo(t.Asset).Length - fileBefore.Length));
        return true;
    }
}
