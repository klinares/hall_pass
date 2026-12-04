using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using WorldTour.Core.Meta;
using WorldTour.Core.Progress;
using WorldTour.Core.Tour;

namespace WorldTour.World.Tests
{
    /// <summary>
    /// Phase 12 (advisor 2026-11-29 20:10): the dog is Bellatrix. No string the player can read says "riff" (whole word, any case, also "riffs" and
    /// "riff's"). Internal ids keep it (catalogue and furniture ids, save keys, file, prefab, object and class names), so old saves and tests keep working.
    /// Scanned: string literals in the game's run-time code (UI text, lines, tables), the StreamingAssets JSON (writing prompts, questions, words),
    /// TMP text in scenes and prefabs, and every catalogue name, shop line, townsperson line and static text table reached through the game's own API.
    /// </summary>
    public class BellatrixNameTests
    {
        /// <summary>"riff" as a word: not inside another word ("riffle", "sheriff"); "riffs", "riff's", "riff_bed" all count.</summary>
        static readonly Regex Riff = new Regex("(?<![a-z])riffs?(?![a-z])", RegexOptions.IgnoreCase);

        /// <summary>A whole literal that is an id: "furn:riff_bed", "dog:none" (slot:key), or a snake_case key ("riff_bed").</summary>
        static readonly Regex IdLiteral = new Regex("^([a-z]+:[a-z0-9_]+|[a-z0-9]+(_[a-z0-9]+)+)$");

        /// <summary>The internal names allowed in code, each with where it is and why it is never shown.</summary>
        static readonly (string file, string literal, string why)[] Allowed =
        {
            ("Core/Meta/HomeCatalogue.cs", "riff", "the furniture category id (HomeCatalogue.Riff); its shown name is CategoryNames"),
            ("World/Scripts/FollowCamera.cs", "Riff", "the dog's GameObject name (the Riff prefab)"),
            ("World/Scripts/Gameplay/Cam12CloseClear.cs", "Riff", "the dog's GameObject root name, skipped by the wardrobe close-up blocker test"),
            ("World/Scripts/Gameplay/WorldGame.cs", " riff=", "a ?wt_test log line for the browser tests"),
        };

        static readonly Regex Literal = new Regex("@\"(?:[^\"]|\"\")*\"|\\$?\"(?:\\\\.|[^\"\\\\\\n])*\"");

        static string Assets { get { return Application.dataPath; } }

        static string Rel(string path) { return path.Substring(Assets.Length + 1).Replace('\\', '/'); }

        /// <summary>Run-time code: Core, Game and World/Scripts (not tests, not the Editor, not the phase-12 art folders that hold shapes only).</summary>
        static IEnumerable<string> RuntimeSources()
        {
            foreach (string dir in new[] { "Core", "Game", "World/Scripts" })
                foreach (string f in Directory.GetFiles(Path.Combine(Assets, dir), "*.cs", SearchOption.AllDirectories))
                {
                    string r = Rel(f);
                    if (r.Contains("/Tests/") || r.Contains("/Editor/") || r.Contains("/Characters12/")) continue;
                    yield return f;
                }
        }

        [Test]
        public void NoStringInTheGamesCode_SaysRiff_OnlyInternalIds()
        {
            var bad = new List<string>();
            int literals = 0, files = 0;
            foreach (string f in RuntimeSources())
            {
                files++;
                string r = Rel(f);
                string[] lines = File.ReadAllLines(f);
                for (int n = 0; n < lines.Length; n++)
                {
                    string line = lines[n], t = line.TrimStart();
                    if (t.StartsWith("//")) continue;
                    // logs, inspector tooltips, exceptions and menu paths are never in front of her
                    if (Regex.IsMatch(line, "Debug\\.Log|LogWarning|LogError|Tooltip\\(|Exception\\(|MenuItem\\(")) continue;
                    foreach (Match m in Literal.Matches(line))
                    {
                        literals++;
                        string lit = m.Value.StartsWith("@") ? m.Value.Substring(2, m.Value.Length - 3) : m.Value.Substring(m.Value.StartsWith("$") ? 2 : 1, m.Value.Length - (m.Value.StartsWith("$") ? 3 : 2));
                        if (!Riff.IsMatch(lit)) continue;
                        if (IdLiteral.IsMatch(lit)) continue;
                        if (Allowed.Any(a => r == a.file && lit == a.literal)) continue;
                        bad.Add(r + ":" + (n + 1) + ": \"" + lit + "\"");
                    }
                }
            }
            Assert.Greater(files, 100, "the scan found the game's code");
            Assert.Greater(literals, 2000, "the scan read the string literals");
            Assert.IsEmpty(bad, "player-visible strings that still say riff:\n" + string.Join("\n", bad));
        }

        [Test]
        public void NoDataFile_SaysRiff()
        {
            var files = new List<string>(Directory.GetFiles(Path.Combine(Assets, "StreamingAssets"), "*.json"));
            string master = Path.GetFullPath(Path.Combine(Assets, "..", "..", "world", "StreamingAssets"));
            if (Directory.Exists(master)) files.AddRange(Directory.GetFiles(master, "*.json"));
            Assert.That(files.Count(f => f.EndsWith("writing.json")), Is.GreaterThanOrEqualTo(1), "writing.json is scanned");
            var bad = new List<string>();
            foreach (string f in files)
            {
                string[] lines = File.ReadAllLines(f);
                for (int n = 0; n < lines.Length; n++) if (Riff.IsMatch(lines[n])) bad.Add(Path.GetFileName(Path.GetDirectoryName(Path.GetDirectoryName(f))) + "/" + Path.GetFileName(f) + ":" + (n + 1) + ": " + lines[n].Trim());
            }
            Assert.IsEmpty(bad, string.Join("\n", bad));
            string writing = File.ReadAllText(Path.Combine(Assets, "StreamingAssets", "writing.json"));
            StringAssert.Contains("Bellatrix", writing, "the prompts about her dog name her");
        }

        [Test]
        public void NoTextInAScene_OrPrefab_SaysRiff()
        {
            var bad = new List<string>();
            int texts = 0;
            foreach (string f in Directory.GetFiles(Assets, "*.unity", SearchOption.AllDirectories).Concat(Directory.GetFiles(Assets, "*.prefab", SearchOption.AllDirectories)))
            {
                string[] lines = File.ReadAllLines(f);
                for (int n = 0; n < lines.Length; n++)
                {
                    // TMP text (m_text) and uGUI Text (m_Text); object names (m_Name) and prefab name overrides are internal
                    string t = lines[n].TrimStart();
                    if (!t.StartsWith("m_text:") && !t.StartsWith("m_Text:")) continue;
                    texts++;
                    if (Riff.IsMatch(t)) bad.Add(Rel(f) + ":" + (n + 1) + ": " + t);
                }
            }
            Assert.Greater(texts, 10, "the scan found scene and prefab text");
            Assert.IsEmpty(bad, string.Join("\n", bad));
        }

        /// <summary>Every text table and line reached through the game's own API, and every static string or string list in the run-time assemblies.</summary>
        [Test]
        public void EveryNameLineAndTable_SaysBellatrix_NotRiff()
        {
            var shown = new List<string>();
            foreach (AvatarItem i in AvatarCatalogue.All) shown.Add(i.Name);
            shown.AddRange(AvatarCatalogue.SlotLabels);
            foreach (HomePiece p in HomeCatalogue.All) shown.Add(p.Name);
            shown.AddRange(HomeCatalogue.CategoryNames);
            foreach (ShopItem i in Shop.Every) { shown.Add(i.Name); shown.Add(i.Blurb); }
            shown.AddRange(ShopRules.AllLines());
            foreach (HubFolk f in HubRules.Folk) { shown.Add(f.Name); shown.Add(f.Line); }

            var bad = shown.Where(s => s != null && Riff.IsMatch(s)).Select(s => "\"" + s + "\"").ToList();

            // every static string, string array or string list in the run-time assemblies (lines, labels, tab names, handles)
            string[] asms = { "WorldTour.Core", "WorldTour.Game", "WorldTour.World", "WorldTour.World.Gameplay", "WorldTour.World.Wardrobe" };
            int fields = 0;
            foreach (Assembly a in AppDomain.CurrentDomain.GetAssemblies().Where(x => asms.Contains(x.GetName().Name)))
                foreach (Type ty in SafeTypes(a))
                {
                    if (ty.IsGenericTypeDefinition || typeof(UnityEngine.Object).IsAssignableFrom(ty)) continue;   // plain tables only: no engine object's static constructor runs
                    foreach (FieldInfo fi in ty.GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                    {
                        if (ty == typeof(HomeCatalogue) && (fi.Name == "Riff" || fi.Name == "Categories")) continue;   // the category ids; their names are CategoryNames
                        object v;
                        try
                        {
                            if (fi.FieldType == typeof(string)) v = fi.IsLiteral ? fi.GetRawConstantValue() : fi.GetValue(null);
                            else if (typeof(IEnumerable<string>).IsAssignableFrom(fi.FieldType)) v = fi.GetValue(null);
                            else continue;
                        }
                        catch (Exception) { continue; }
                        fields++;
                        IEnumerable<string> vals = v is string s1 ? new[] { s1 } : (v as IEnumerable<string>) ?? Enumerable.Empty<string>();
                        foreach (string s in vals)
                            if (s != null && Riff.IsMatch(s) && !IdLiteral.IsMatch(s)) bad.Add(ty.FullName + "." + fi.Name + ": \"" + s + "\"");
                    }
                }
            Assert.Greater(fields, 200, "the reflection sweep found the text tables");
            Assert.IsEmpty(bad, string.Join("\n", bad));

            // and she is named where the dog was
            Assert.Contains("bellatrix", AvatarCatalogue.SlotLabels.ToList(), "the editor and boutique slot");
            Assert.AreEqual("just bellatrix", AvatarCatalogue.ById("dog:none").Name);
            Assert.AreEqual("bellatrix", HomeCatalogue.CategoryName(HomeCatalogue.Riff));
            ShopInfo pets = ShopRules.ById(ShopRules.Pets);
            StringAssert.Contains("bellatrix", pets.DoorLine);
            Assert.IsTrue(pets.Racks.All(r => r.Label.StartsWith("bellatrix")), "the pet shop's racks are hers");
            // the tabs of the wardrobe editor and the docked backstage panel (screens: read their label tables directly)
            foreach (Type screen in new[] { typeof(WorldTour.Game.Meta.AvatarEditorScreen), typeof(WorldTour.Game.Meta.BackstageScreen) })
            {
                var labels = (string[])screen.GetField("TabLabels", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
                Assert.Contains("bellatrix", labels, screen.Name);
                Assert.IsFalse(labels.Any(x => Riff.IsMatch(x)), screen.Name);
            }
        }

        static IEnumerable<Type> SafeTypes(Assembly a)
        {
            try { return a.GetTypes(); }
            catch (ReflectionTypeLoadException e) { return e.Types.Where(t => t != null); }
        }

        /// <summary>The ids stay, so old saves keep working: the dog's catalogue ids, the furniture ids and the save keys are unchanged.</summary>
        [Test]
        public void TheInternalIds_AreUnchanged()
        {
            foreach (string id in new[] { "dog:none", "dog:bowtie", "dog:bandana", "dog:beanie", "dog:shades", "dog:scarf", "dog:partyhat", "dog:flowers", "dog:phones", "dog:collar", "dog:crown" })
                Assert.IsNotNull(AvatarCatalogue.ById(id), id);
            foreach (string id in new[] { "furn:riff_bed", "furn:riff_cushion", "furn:riff_house", "furn:riff_bowls", "furn:riff_toys" })
                Assert.IsNotNull(HomeCatalogue.ById(id), id);
            Assert.AreEqual("riff", HomeCatalogue.Riff);
            Assert.AreEqual("dog", AvatarCatalogue.Dog);
            Assert.Contains("furn:riff_bed", HomeCatalogue.Starters.ToList());
            // a save that has the old ids reads them back (avatar look, owned dog look, furniture in the box)
            SaveBlob s = SaveBlob.Defaults("2026-11-29");
            AvatarRules.Grant(s, "dog:collar");
            AvatarLook l = AvatarLook.Default(); l.Dog = new AvatarPick("dog:collar", 4);
            AvatarRules.Wear(s, l);
            Assert.AreEqual("dog:collar", AvatarRules.Look(s).Dog.Id);
            Assert.AreEqual("spiked collar", AvatarCatalogue.ById("dog:collar").Name);
        }
    }
}
