// Phase 12 (UI12, advisor point 3): the new interface style. Editor side:
//   1. Fonts. Varela Round (SIL OFL 1.1, Google Fonts, Assets/Fonts/VarelaRound with its OFL.txt) is the body face; Lilita One (OFL, already in the project for the shop
//      signs) is the label, button and number face. Both become STATIC SDF assets (no .ttf in the build), with Courier Prime as the fallback for the few glyphs they lack
//      (stars, hearts, vulgar fractions). Ui12Builder.MakeFonts makes them and Assets/Art/Ui12/Ui12Set.asset (-executeMethod Ui12Builder.MakeFonts).
//   2. The switch. BuildWeb.Ui12Default ("off" until the lead's go-live) and -ui12 on|off decide whether a WORLD build carries Ui12Set in its preloaded assets, for that
//      build only (added in the preprocess callback, removed in the postprocess one), exactly as Char12Live does. In the player the set switches WorldTour.Game.Ui.Ui12 on.
//      Off: nothing added, the live UI. On also restyles the page's loading stripe (the output index.html), see Page12.
using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using WorldTour.Game.Ui;

public static partial class BuildWeb
{
    /// <summary>"on" or "off" for this build: -ui12 on|off overrides <see cref="Ui12Default"/> (declared in BuildWebWorld.cs).</summary>
    public static string Ui12Mode
    {
        get
        {
            string a = Arg("-ui12");
            a = string.IsNullOrEmpty(a) ? Ui12Default : a.Trim().ToLowerInvariant();
            return a == "on" ? "on" : "off";
        }
    }
}

public static class Ui12Builder
{
    public const string SetPath = "Assets/Art/Ui12/Ui12Set.asset";
    const string VarelaTtf = "Assets/Fonts/VarelaRound/VarelaRound-Regular.ttf", VarelaAsset = "Assets/Fonts/VarelaRound/VarelaRound-Regular SDF.asset";
    const string LilitaTtf = "Assets/World/Art12/Town12/Fonts/LilitaOne-Regular.ttf", LilitaAsset = "Assets/Fonts/VarelaRound/LilitaOne-UI SDF.asset";
    const string CourierAsset = "Assets/Fonts/CourierPrime/CourierPrime-Regular SDF.asset";

    public static void MakeFonts()
    {
        try
        {
            Directory.CreateDirectory("Assets/Art/Ui12");
            TMP_FontAsset courier = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(CourierAsset);
            TMP_FontAsset varela = Make(VarelaTtf, VarelaAsset, "VarelaRound-Regular SDF", courier);
            TMP_FontAsset lilita = Make(LilitaTtf, LilitaAsset, "LilitaOne-UI SDF", courier);
            if (varela == null || lilita == null) throw new Exception("font assets missing");
            // <b> in a line of Varela uses Lilita
            varela.fontWeightTable[7].regularTypeface = lilita;
            EditorUtility.SetDirty(varela);
            var set = AssetDatabase.LoadAssetAtPath<Ui12Set>(SetPath);
            bool made = set == null;
            if (made) set = ScriptableObject.CreateInstance<Ui12Set>();
            set.body = varela; set.bold = lilita;
            if (made) AssetDatabase.CreateAsset(set, SetPath); else EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssets();
            Debug.Log("WT_UI12_FONTS ok body=" + varela.characterTable.Count + " glyphs (atlas " + varela.atlasWidth + ") bold=" + lilita.characterTable.Count + " glyphs (atlas " + lilita.atlasWidth + ")");
            EditorApplication.Exit(0);
        }
        catch (Exception e) { Debug.LogError("WT_UI12_FONTS failed: " + e); EditorApplication.Exit(1); }
    }

    static string CharSet()
    {
        var chars = new System.Collections.Generic.List<char>();
        for (int c = 32; c <= 126; c++) chars.Add((char)c);
        foreach (int g in FontSetup.Glyphs) chars.Add((char)g);
        return new string(chars.ToArray());
    }

    static TMP_FontAsset Make(string ttf, string asset, string name, TMP_FontAsset fallback)
    {
        var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(asset);
        if (existing != null) AssetDatabase.DeleteAsset(asset);
        var font = AssetDatabase.LoadAssetAtPath<Font>(ttf);
        if (font == null) throw new Exception("missing font " + ttf);
        FontEngine.InitializeFontEngine();
        if (FontEngine.LoadFontFace(font, FontSetup.SamplingPointSize) != FontEngineError.Success) throw new Exception("cannot load " + ttf);
        string all = CharSet();
        var has = all.Where(c => FontEngine.TryGetGlyphIndex(c, out uint gi) && gi != 0).ToArray();
        string missing = string.Join(" ", all.Where(c => !has.Contains(c)).Select(c => "U+" + ((int)c).ToString("X4")));
        Debug.Log("WT_UI12_FONTS " + name + " lacks: " + (missing.Length == 0 ? "nothing" : missing) + " (the Courier Prime fallback covers them)");
        foreach (int size in new[] { 512, 1024, 2048 })
        {
            var fa = TMP_FontAsset.CreateFontAsset(font, FontSetup.SamplingPointSize, FontSetup.Padding, GlyphRenderMode.SDFAA, size, size, AtlasPopulationMode.Dynamic, false);
            fa.TryAddCharacters(new string(has), out string notAdded);
            if (!string.IsNullOrEmpty(notAdded) && size < 2048) { UnityEngine.Object.DestroyImmediate(fa, true); continue; }
            fa.name = name;
            fa.atlasPopulationMode = AtlasPopulationMode.Static;
            if (fallback != null) fa.fallbackFontAssetTable = new System.Collections.Generic.List<TMP_FontAsset> { fallback };
            AssetDatabase.CreateAsset(fa, asset);
            fa.atlasTexture.name = name + " Atlas";
            AssetDatabase.AddObjectToAsset(fa.atlasTexture, fa);
            fa.material.name = name + " Material";
            AssetDatabase.AddObjectToAsset(fa.material, fa);
            EditorUtility.SetDirty(fa);
            AssetDatabase.SaveAssets();
            return fa;
        }
        return null;
    }
}

/// <summary>Puts <see cref="Ui12Set"/> in a world build's preloaded assets while <see cref="BuildWeb.Ui12Mode"/> is "on", takes it out after, and restyles the page's loading stripe.</summary>
public sealed class Ui12LiveBuild : IPreprocessBuildWithReport, IPostprocessBuildWithReport
{
    public int callbackOrder { get { return 1; } }

    const string WorldTemplate = "PROJECT:WorldTourWorld";

    public void OnPreprocessBuild(BuildReport report)
    {
        Remove();   // never left over from an earlier build
        if (PlayerSettings.WebGL.template != WorldTemplate) return;   // the 2D game's build: never
        if (BuildWeb.Ui12Mode != "on") { Debug.Log("WT_UI12_LIVE_BUILD preloaded=0 (ui12 off)"); return; }
        var set = AssetDatabase.LoadAssetAtPath<Ui12Set>(Ui12Builder.SetPath);
        if (set == null || set.body == null || set.bold == null) { Debug.LogError("WT_UI12_LIVE_BUILD preloaded=0 faults=missing Ui12Set or its fonts (run Ui12Builder.MakeFonts)"); return; }
        var l = PlayerSettings.GetPreloadedAssets().Where(o => o != null).ToList();
        l.Add(set);
        PlayerSettings.SetPreloadedAssets(l.ToArray());
        Debug.Log("WT_UI12_LIVE_BUILD preloaded=1 body=" + set.body.name + " bold=" + set.bold.name);
    }

    public void OnPostprocessBuild(BuildReport report)
    {
        Remove();
        try
        {
            if (PlayerSettings.WebGL.template != WorldTemplate || BuildWeb.Ui12Mode != "on") return;
            string index = Path.Combine(report.summary.outputPath, "index.html");
            if (File.Exists(index)) Page12(index);
        }
        catch (Exception e) { Debug.LogError("WT_UI12_PAGE failed: " + e.Message); }
    }

    static void Remove()
    {
        UnityEngine.Object[] pre = PlayerSettings.GetPreloadedAssets();
        if (pre == null || !pre.Any(o => o is Ui12Set)) return;
        PlayerSettings.SetPreloadedAssets(pre.Where(o => o != null && !(o is Ui12Set)).ToArray());
    }

    /// <summary>The loading stripe, the page colour and the failure message in the same cream, rounded, friendly style (CSS only; every string stays as it was, the first letter is raised by CSS).</summary>
    public static void Page12(string index)
    {
        string h = File.ReadAllText(index);
        int n = 0;
        string[,] r =
        {
            { "background: #fdb1cb;\n    }\n    #unity-canvas", "background: #fff4df;\n    }\n    #unity-canvas" },
            { "outline: none;\n    }\n    #loading", "outline: none;\n    }\n    #loading" },
            { "      width: 220px;\n      height: 10px;\n      margin: -5px 0 0 -110px;\n      border: 2px solid #000;\n      border-radius: 6px;\n      background: #fff;",
              "      width: 240px;\n      height: 14px;\n      margin: -7px 0 0 -120px;\n      border: 2px solid #e8806c;\n      border-radius: 999px;\n      background: #fffaf0;" },
            { "      background: #2f2fc1;\n    }\n    #message {", "      background: #e8806c;\n      border-radius: 999px;\n    }\n    #message {" },
            { "font-family: \"Courier New\", Courier, monospace;\n      font-size: 18px;", "font-family: \"Varela Round\", ui-rounded, \"Trebuchet MS\", Verdana, sans-serif;\n      font-size: 18px;" },
            { "      color: #000;\n      text-align: center;\n      text-transform: none;\n    }", "      color: #3b2f4a;\n      text-align: center;\n      text-transform: none;\n    }\n    #message::first-letter { text-transform: uppercase; }" },
            { "font-family: \"Courier New\", Courier, monospace;\n      font-size: 28px;\n      font-weight: bold;\n      text-transform: lowercase;\n      color: #000;\n      background: #fff;\n      border: 3px solid #000;\n      border-radius: 14px;\n      box-shadow: 4px 4px 0 #000;",
              "font-family: \"Varela Round\", ui-rounded, \"Trebuchet MS\", Verdana, sans-serif;\n      font-size: 26px;\n      font-weight: bold;\n      text-transform: capitalize;\n      color: #3b2f4a;\n      background: #fffaf0;\n      border: 3px solid #e8806c;\n      border-radius: 999px;\n      box-shadow: 0 3px 0 rgba(59,47,74,.25);" },
            { "color: #2f2fc1;\n      text-transform: none;", "color: #3f6fb5;\n      text-transform: none;" },
        };
        string norm = h.Replace("\r\n", "\n");
        for (int i = 0; i < r.GetLength(0); i++)
        {
            if (r[i, 0] == r[i, 1]) continue;
            if (norm.Contains(r[i, 0])) { norm = norm.Replace(r[i, 0], r[i, 1]); n++; }
            else Debug.LogWarning("WT_UI12_PAGE snippet " + i + " not found");
        }
        File.WriteAllText(index, norm);
        Debug.Log("WT_UI12_PAGE restyled " + n + " rules in " + index);
    }
}
