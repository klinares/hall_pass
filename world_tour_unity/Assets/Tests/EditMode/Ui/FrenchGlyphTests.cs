// BAKE22: every character of bakery.json (and the capital of every letter in it) resolves in each font the built game uses; the French letters sit in each asset itself.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace WorldTour.Game.EditTests
{
    public class FrenchGlyphTests
    {
        const string French = "\u00C0\u00C2\u00C7\u00C8\u00C9\u00CA\u00CB\u00CE\u00CF\u00D4\u00DB\u00E0\u00E2\u00E7\u00E8\u00E9\u00EA\u00EB\u00EE\u00EF\u00F4\u00FB\u0153\u0152";

        static readonly string[] Fonts =
        {
            "Assets/Fonts/VarelaRound/VarelaRound-Regular SDF.asset", "Assets/Fonts/VarelaRound/LilitaOne-UI SDF.asset",
            "Assets/Fonts/CourierPrime/CourierPrime-Regular SDF.asset", "Assets/Fonts/CourierPrime/CourierPrime-Bold SDF.asset"
        };

        static TMP_FontAsset Load(string path)
        {
            var fa = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            Assert.IsNotNull(fa, path);
            return fa;
        }

        static HashSet<uint> Own(TMP_FontAsset fa) { return new HashSet<uint>(fa.characterTable.Select(c => c.unicode)); }

        [Test]
        public void Every_character_of_the_bakery_words_resolves_in_each_font()
        {
            string file = Path.Combine(Application.dataPath, "World/Bake22/Data/bakery.json");
            Assert.IsTrue(File.Exists(file), "install the bakery first: " + file);
            var chars = new HashSet<char>();
            foreach (char c in File.ReadAllText(file))
                if (c >= ' ' && c != '\uFEFF') { chars.Add(c); chars.Add(char.ToUpperInvariant(c)); }
            foreach (string path in Fonts)
            {
                TMP_FontAsset fa = Load(path);
                HashSet<uint> have = Own(fa);
                if (fa.fallbackFontAssetTable != null)
                    foreach (TMP_FontAsset back in fa.fallbackFontAssetTable) if (back != null) have.UnionWith(Own(back));
                string boxes = new string(chars.Where(c => !have.Contains(c)).OrderBy(c => c).ToArray());
                Assert.AreEqual("", boxes, path);
            }
        }

        [Test]
        public void The_French_letters_are_in_each_static_asset()
        {
            foreach (string path in Fonts)
            {
                TMP_FontAsset fa = Load(path);
                HashSet<uint> have = Own(fa);
                Assert.AreEqual("", new string(French.Where(c => !have.Contains(c)).ToArray()), path);
                Assert.AreEqual(AtlasPopulationMode.Static, fa.atlasPopulationMode, path);
                Assert.IsNull(fa.sourceFontFile, path + " would ship the .ttf");
                Assert.AreEqual(1024, fa.atlasWidth, path);
                Assert.AreEqual(1024, fa.atlasHeight, path);
                Assert.AreEqual(1, fa.atlasTextures.Length, path);
            }
        }
    }
}
