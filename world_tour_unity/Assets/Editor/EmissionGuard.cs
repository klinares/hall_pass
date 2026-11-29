using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 11A (lead P1, 2026-11-29): emissive URP Lit materials kept a bright _EmissionColor but lost the _EMISSION keyword in batch runs, so neon, spot lenses and bulbs stopped glowing.
/// Cause: URP 17's material validation (BaseShaderGUI.SetMaterialKeywords) turns _EMISSION on only when the material's globalIlluminationFlags has RealtimeEmissive or
/// BakedEmissive. Our builders set None, so whenever a batch run loaded such a material and saved, the keyword was dropped (34 materials at 11-28 21:33; 245 more since phase 8.4).
/// The builders now write BakedEmissive. This guard runs before every BuildWeb.BuildWorld (and from the menu): every URP Lit material whose _EmissionColor is not black gets
/// the keyword and BakedEmissive. It edits the .mat text and reimports only the files it changes, and never loads the others: loading every material lets URP's
/// validation rewrite them (blend modes and shadow passes of the transparent fade twins). EmissionKeywordTests checks the same rule.
/// </summary>
public static class EmissionGuard
{
    static readonly string[] LitShaders = { "Universal Render Pipeline/Lit", "Universal Render Pipeline/Simple Lit", "Universal Render Pipeline/Complex Lit" };

    /// <summary>Asset paths that keep a non-black _EmissionColor without glowing on purpose, with the reason (none today; keep EmissionKeywordTests.AllowDark the same).</summary>
    public static readonly Dictionary<string, string> AllowDark = new Dictionary<string, string>();

    static readonly Regex Emission = new Regex(@"_EmissionColor: \{r: ([-\d.eE+]+), g: ([-\d.eE+]+), b: ([-\d.eE+]+)");
    static readonly Regex ValidKeywords = new Regex(@"  m_ValidKeywords:(?: \[\])?((?:\r?\n  - [^\r\n]+)*)");
    static readonly Regex LightmapFlags = new Regex(@"  m_LightmapFlags: (\d+)");

    [MenuItem("World Tour/Guard emission keywords")]
    public static void Menu() { Run(); }

    /// <summary>Fixes every emissive Lit material under Assets that would not glow (or would lose its glow at the next validation); returns how many it changed.</summary>
    public static int Run()
    {
        var lit = new HashSet<string>();
        foreach (string n in LitShaders)
        {
            Shader s = Shader.Find(n);
            if (s != null) lit.Add(AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(s)));
        }
        int seen = 0;
        var changed = new List<string>();
        foreach (string file in Directory.GetFiles("Assets", "*.mat", SearchOption.AllDirectories))
        {
            string path = file.Replace('\\', '/');
            if (AllowDark.ContainsKey(path)) continue;
            string t = File.ReadAllText(path);
            Match sh = Regex.Match(t, @"m_Shader: \{fileID: \d+, guid: (\w+)");
            if (!sh.Success || !lit.Contains(sh.Groups[1].Value)) continue;
            Match e = Emission.Match(t);
            if (!e.Success) continue;
            float max = 0f;
            for (int i = 1; i <= 3; i++) max = Mathf.Max(max, float.Parse(e.Groups[i].Value, System.Globalization.CultureInfo.InvariantCulture));
            if (max <= 0f) continue;
            seen++;
            string nl = t.Contains("\r\n") ? "\r\n" : "\n";
            string before = t;
            Match k = ValidKeywords.Match(t);
            Match f = LightmapFlags.Match(t);
            if (!k.Success || !f.Success) { Debug.LogWarning("WT_EMISSION_GUARD cannot read " + path); continue; }
            var kws = Regex.Matches(k.Groups[1].Value, @"  - ([^\r\n]+)").Cast<Match>().Select(m => m.Groups[1].Value).ToList();
            if (!kws.Contains("_EMISSION"))
            {
                kws.Add("_EMISSION");
                kws.Sort(System.StringComparer.Ordinal);
                t = t.Substring(0, k.Index) + "  m_ValidKeywords:" + string.Concat(kws.Select(x => nl + "  - " + x)) + t.Substring(k.Index + k.Length);
            }
            f = LightmapFlags.Match(t);
            int flags = int.Parse(f.Groups[1].Value);
            if ((flags & 3) == 0 || (flags & 4) != 0)
            {
                int fixedFlags = (flags & 3) != 0 ? flags & 3 : 2;
                t = t.Substring(0, f.Index) + "  m_LightmapFlags: " + fixedFlags + t.Substring(f.Index + f.Length);
            }
            if (t == before) continue;
            File.WriteAllText(path, t);
            changed.Add(path);
            Debug.Log("WT_EMISSION_GUARD fixed " + path);
        }
        foreach (string p in changed) AssetDatabase.ImportAsset(p, ImportAssetOptions.ForceSynchronousImport);
        Debug.Log("WT_EMISSION_GUARD emissive Lit materials " + seen + ", fixed " + changed.Count);
        return changed.Count;
    }
}
