using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace WorldTour.World.Tests
{
    /// <summary>
    /// 11A (lead P1, 2026-11-29): every URP Lit material asset with a non-black _EmissionColor glows: it has the _EMISSION keyword, and an emissive GI flag
    /// (m_LightmapFlags RealtimeEmissive 1 or BakedEmissive 2, never EmissiveIsBlack 4), without which URP 17's material validation drops the keyword in the next batch run.
    /// The editor fix is EmissionGuard (run before every web build).
    /// The check reads the .mat files as text on purpose: loading every material in the Editor lets URP's validation rewrite them (it did to the fade twins), and a test must not change assets.
    /// </summary>
    public class EmissionKeywordTests
    {
        static readonly string[] LitShaders = { "Universal Render Pipeline/Lit", "Universal Render Pipeline/Simple Lit", "Universal Render Pipeline/Complex Lit" };

        /// <summary>Asset path to the reason it keeps a non-black _EmissionColor without glowing. Only intended exceptions; none today.</summary>
        static readonly Dictionary<string, string> AllowDark = new Dictionary<string, string>();

        static readonly Regex Emission = new Regex(@"_EmissionColor: \{r: ([-\d.eE+]+), g: ([-\d.eE+]+), b: ([-\d.eE+]+)");
        static readonly Regex ValidKeywords = new Regex(@"m_ValidKeywords:(?: \[\])?((?:\r?\n  - [^\r\n]+)*)");
        static readonly Regex LightmapFlags = new Regex(@"m_LightmapFlags: (\d+)");

        static HashSet<string> LitGuids()
        {
            var g = new HashSet<string>();
            foreach (string n in LitShaders)
            {
                Shader s = Shader.Find(n);
                if (s != null) g.Add(AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(s)));
            }
            return g;
        }

        /// <summary>Null when the file is not an emissive Lit material; else (has the keyword, lightmap flags).</summary>
        static (bool keyword, int flags)? Read(string path, HashSet<string> lit)
        {
            string t = File.ReadAllText(path);
            Match sh = Regex.Match(t, @"m_Shader: \{fileID: \d+, guid: (\w+)");
            if (!sh.Success || !lit.Contains(sh.Groups[1].Value)) return null;
            Match e = Emission.Match(t);
            if (!e.Success) return null;
            float max = 0f;
            for (int i = 1; i <= 3; i++) max = Mathf.Max(max, float.Parse(e.Groups[i].Value, System.Globalization.CultureInfo.InvariantCulture));
            if (max <= 0f) return null;
            Match k = ValidKeywords.Match(t);
            bool kw = k.Success && Regex.IsMatch(k.Groups[1].Value, @"  - _EMISSION\r?$", RegexOptions.Multiline);
            Match f = LightmapFlags.Match(t);
            return (kw, f.Success ? int.Parse(f.Groups[1].Value) : 4);
        }

        [Test]
        public void EveryLitMaterialWithEmission_HasTheKeywordAndAnEmissiveGiFlag()
        {
            var lit = LitGuids();
            Assert.IsNotEmpty(lit, "URP Lit is found");
            var bad = new List<string>();
            int count = 0;
            foreach (string path in Directory.GetFiles("Assets", "*.mat", SearchOption.AllDirectories))
            {
                string p = path.Replace('\\', '/');
                if (AllowDark.ContainsKey(p)) continue;
                var r = Read(p, lit);
                if (r == null) continue;
                count++;
                if (!r.Value.keyword) bad.Add(p + ": bright _EmissionColor but no _EMISSION keyword (it will not glow)");
                else if ((r.Value.flags & 3) == 0 || (r.Value.flags & 4) != 0) bad.Add(p + ": m_LightmapFlags " + r.Value.flags + " (URP's material validation will drop _EMISSION)");
            }
            Assert.Greater(count, 100, "the emissive Lit materials were found");
            Assert.IsEmpty(bad, bad.Count + " emissive materials would not glow:\n" + string.Join("\n", bad.Take(40)));
        }

        [Test]
        public void TheLeadsThirtyFourNeonBulbAndLensMaterials_Glow()
        {
            string[] names =
            {
                "cb_amp_led", "cb_awning_arcade", "cb_awning_open", "cb_bar_a", "cb_bar_b", "cb_cab_ring", "cb_glint", "cb_mirror", "cb_neon_deck", "cb_neon_fuzz", "cb_neon_pole",
                "cb_neon_strip", "cb_neon_the", "cb_spot_lens0", "cb_spot_lens1", "cb_spot_lens2", "cb_spot_lens3", "cb_spot_lens4", "cb_spot_lens5", "cb_stage_pink", "cb_string_bulb",
                "cb_tower_far", "cb_tower_near", "chalk_pink", "chalk_white", "sign_arrow", "sign_dot_here", "sign_steam", "spot_lens4", "spot_lens5", "stage_pink", "stage_star",
                "stage_star_edge", "string_bulb",
            };
            Assert.AreEqual(34, names.Length);
            var lit = LitGuids();
            foreach (string n in names)
            {
                string p = "Assets/World/Materials/Art/" + n + ".mat";
                Assert.IsTrue(File.Exists(p), p);
                var r = Read(p, lit);
                Assert.IsNotNull(r, n + ": an emissive URP Lit material");
                Assert.IsTrue(r.Value.keyword, n + ": _EMISSION");
                Assert.AreEqual(2, r.Value.flags & 3 & 2, n + ": BakedEmissive");
            }
        }
    }
}
