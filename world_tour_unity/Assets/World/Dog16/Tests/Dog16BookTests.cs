using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using WorldTour.Core.Maths.Gen;
using WorldTour.Core.Meta;
using WorldTour.Core.Progress;
using WorldTour.World.Dogs125;

namespace WorldTour.World.Dog16.Tests
{
    /// <summary>DOG16B: the breed book, the ring walk and the home rosette in edit mode: the breed file (TEXT1: the real cards), meeting a dog, the ring courses and a walk's rules, the save key (old saves), the rosette in the home catalogue.</summary>
    public class Dog16BookTests
    {
        static string Dir { get { return Path.Combine(Application.dataPath, "World/Dog16/Data"); } }
        static Dog16Breeds Load() { return Dog16Breeds.Parse(File.ReadAllText(Path.Combine(Dir, "breeds16_scratch.json"))); }
        static SaveBlob Reload(SaveBlob s) { return SaveJson.Load(SaveJson.ToText(s), "2030-01-01").Blob; }

        [Test] public void Breeds_ReadTheScratchFile_PlaceholderWordsAndRealStructure()
        {
            Dog16Breeds b = Load();
            Assert.AreEqual(0, b.Problems.Count, string.Join("; ", b.Problems)); Assert.AreEqual(11, b.Cards.Count);
            Assert.AreEqual("bellatrix", b.Cards[0].Id); Assert.AreEqual("herding", b.Cards[0].Group);
            foreach (BreedCard c in b.Cards)
            {
                Assert.IsFalse(c.Breed.Contains("[") || c.GroupText.Contains("[") || c.BredFor.Contains("[") || c.Origin.Contains("[") || c.Fact.Contains("[") || c.SourceNote.Contains("["), c.Id);   // TEXT1: the real cards
                Assert.IsTrue(System.Array.IndexOf(Dog16Breeds.Groups, c.Group) >= 0, c.Id);
            }
        }

        [Test] public void Breeds_TheAdvisorsCountries_AndTheCorgiFact()
        {
            // TEXT1 (advisor 99, points 4 and 5)
            Dog16Breeds b = Load();
            Assert.AreEqual("Scotland", b.Find("biscuit").Origin); Assert.AreEqual("Germany", b.Find("noodle").Origin); Assert.AreEqual("Wales", b.Find("waffles").Origin);
            Assert.AreEqual("Siberia in Russia", b.Find("juneau").Origin); Assert.AreEqual("named for Dalmatia, a region of Croatia; its early history is not certain", b.Find("domino").Origin);
            Assert.AreEqual("Pembroke Welsh Corgi", b.Find("waffles").Breed); StringAssert.Contains("p. 125", b.Find("waffles").SourceNote); StringAssert.Contains("herding sheep", b.Find("waffles").Fact);
        }

        [Test] public void Breeds_HaveACardForEveryTownDog_InTheirOrder_AndNoOtherCard()
        {
            string path = Path.GetFullPath(Path.Combine(Application.dataPath, "../../world/StreamingAssets/dogs125.json"));
            Dogs125Data town = Dogs125Data.Parse(File.ReadAllText(path));
            Assert.AreEqual(10, town.dogs.Count);
            Assert.AreEqual(new[] { "bellatrix" }.Concat(town.dogs.Select(d => d.id)).ToArray(), Load().Cards.Select(c => c.Id).ToArray());
            Assert.AreEqual(town.dogs.Select(d => d.name).ToArray(), Load().Cards.Skip(1).Select(c => c.Name).ToArray());
        }

        [Test] public void Breeds_BadCardsAreSkipped_AndSaidSo()
        {
            string good = "{\"id\":\"bellatrix\",\"name\":\"B\",\"group\":\"herding\",\"breed\":\"[b]\",\"group_text\":\"[g]\",\"bred_for\":\"[f]\",\"origin\":\"[o]\",\"fact\":\"[x]\",\"source_note\":\"[s]\"}";
            string t = "{\"cards\":[" + good + ",{\"id\":\"a\",\"name\":\"A\",\"group\":\"cats\",\"breed\":\"[b]\",\"group_text\":\"[g]\",\"bred_for\":\"[f]\",\"origin\":\"[o]\",\"fact\":\"[x]\",\"source_note\":\"[s]\"}," +
                "{\"id\":\"bellatrix\",\"name\":\"B2\",\"group\":\"herding\",\"breed\":\"[b]\",\"group_text\":\"[g]\",\"bred_for\":\"[f]\",\"origin\":\"[o]\",\"fact\":\"[x]\",\"source_note\":\"[s]\"}," +
                "{\"id\":\"c\",\"name\":\"C\",\"group\":\"toy\",\"breed\":\"[b]\"}]}";
            Dog16Breeds b = Dog16Breeds.Parse(t);
            Assert.AreEqual(1, b.Cards.Count); Assert.AreEqual(3, b.Problems.Count, string.Join("; ", b.Problems));
            Assert.IsTrue(Dog16Breeds.Parse("not json").Problems.Count > 0);
            Assert.IsTrue(Dog16Breeds.Parse("{\"cards\":[]}").Problems.Any(p => p.Contains("Bellatrix")));
            // Bellatrix is moved to the front even when the file lists her late
            string late = "{\"cards\":[{\"id\":\"z\",\"name\":\"Z\",\"group\":\"toy\",\"breed\":\"[b]\",\"group_text\":\"[g]\",\"bred_for\":\"[f]\",\"origin\":\"[o]\",\"fact\":\"[x]\",\"source_note\":\"[s]\"}," + good + "]}";
            Assert.AreEqual("bellatrix", Dog16Breeds.Parse(late).Cards[0].Id);
        }

        [Test] public void Meeting_AddsACardOnce_NeverBellatrix_AndIsCapped()
        {
            var st = new Dog16State(); Dog16Breeds b = Load();
            Assert.AreEqual(1, b.MetCount(st.Met)); Assert.IsTrue(Dog16Breeds.IsMet("bellatrix", st.Met)); Assert.IsFalse(Dog16Breeds.IsMet("biscuit", st.Met));
            Assert.IsTrue(Dog16Breeds.Meet(st, "biscuit")); Assert.IsFalse(Dog16Breeds.Meet(st, "biscuit")); Assert.IsFalse(Dog16Breeds.Meet(st, "bellatrix")); Assert.IsFalse(Dog16Breeds.Meet(st, ""));
            Assert.IsTrue(Dog16Breeds.Meet(st, "pickle")); Assert.AreEqual(2, st.Met.Count); Assert.AreEqual(3, b.MetCount(st.Met)); Assert.IsTrue(Dog16Breeds.IsMet("biscuit", st.Met));
            for (int i = 0; i < 100; i++) Dog16Breeds.Meet(st, "x" + i);
            Assert.AreEqual(Dog16Breeds.MetCap, st.Met.Count);
        }

        [Test] public void Save_OldSaves_ReadAndWriteBack_WithTheNewFieldsEmpty()
        {
            // a box-1 dog16 key (no met, no ring fields) reads with the new fields empty and writes back the same text
            SaveBlob s = SaveBlob.Defaults("2026-12-12");
            s.Extra = JsonValue.Obj().Set("dog16", JsonValue.Obj().Set("v", JsonValue.Num(1)).Set("rounds", JsonValue.Num(2)).Set("buzz", JsonValue.Num(1)).Set("ans", JsonValue.Num(30)).Set("first", JsonValue.Num(25)).Set("hint", JsonValue.Num(3)).Set("miss", JsonValue.Num(2)).Set("ribbons", JsonValue.Num(2)));
            string before = SaveJson.ToText(s);
            Dog16State st = Dog16Save.Read(s);
            Assert.AreEqual(0, st.Met.Count); Assert.AreEqual(0, st.RingRibbons.Count); Assert.AreEqual(0, st.RingWalks + st.AgilityRuns + st.BestAgility); Assert.IsFalse(st.Rosette); Assert.IsFalse(st.IsEmpty);
            Dog16Save.Write(s, st); Assert.AreEqual(before, SaveJson.ToText(s));
        }

        [Test] public void Save_BookAndRingFields_RoundTrip_AndOnlyMetStillMakesTheKey()
        {
            SaveBlob s = SaveBlob.Defaults("2026-12-12"); string before = SaveJson.ToText(s);
            var st = new Dog16State(); Dog16Breeds.Meet(st, "biscuit"); Dog16Save.Write(s, st);
            Assert.IsFalse(Dog16Save.Read(Reload(s)).IsEmpty); StringAssert.Contains("dog16", SaveJson.ToText(Reload(s)));
            st.RingRibbons.Add("db"); st.RingRibbons.Add("agt"); st.RingWalks = 3; st.AgilityRuns = 2; st.BestAgility = 187; st.Rosette = true; Dog16Save.Write(s, st);
            Dog16State b = Dog16Save.Read(Reload(s));
            Assert.AreEqual(new[] { "biscuit" }, b.Met.ToArray()); Assert.AreEqual(new[] { "db", "agt" }, b.RingRibbons.ToArray()); Assert.AreEqual(3, b.RingWalks); Assert.AreEqual(2, b.AgilityRuns); Assert.AreEqual(187, b.BestAgility); Assert.IsTrue(b.Rosette);
            Dog16Save.Write(s, new Dog16State()); Assert.AreEqual(before, SaveJson.ToText(s));
        }

        [Test] public void Save_GarbageBookFields_AreIgnored()
        {
            SaveBlob s = SaveBlob.Defaults("2026-12-12");
            s.Extra = JsonValue.Obj().Set("dog16", JsonValue.Obj().Set("rounds", JsonValue.Num(1)).Set("met", JsonValue.Str("x")).Set("rr", JsonValue.Arr(JsonValue.Str("db"), JsonValue.Str("zzz"), JsonValue.Str("db"), JsonValue.Num(4))).Set("agbest", JsonValue.Num(-3)));
            Dog16State st = Dog16Save.Read(s);
            Assert.AreEqual(0, st.Met.Count); Assert.AreEqual(new[] { "db" }, st.RingRibbons.ToArray()); Assert.AreEqual(0, st.BestAgility);
        }

        [Test] public void Progress_Line_SaysDogsMetAndRingRibbons()
        {
            var st = new Dog16State(); Dog16Breeds.Meet(st, "coco"); st.RingRibbons.Add("tri");
            StringAssert.Contains("1 dogs met", Dog16Rules.ProgressLine(st)); StringAssert.Contains("1 ring ribbons", Dog16Rules.ProgressLine(st));
        }

        // ---------------------------------------------------------------- the ring

        [Test] public void Ring_Courses_HaveTheRightStations_InsideTheArea_FarEnoughApart()
        {
            var counts = new Dictionary<RingKind, int> { { RingKind.DownBack, 2 }, { RingKind.Triangle, 3 }, { RingKind.AgilityCalm, 4 }, { RingKind.AgilityTimed, 4 } };
            Vector2 steward = new Vector2(0.8f, 0.9f);
            foreach (var kv in counts)
            {
                RingCourse c = Dog16Ring.Make(kv.Key);
                Assert.AreEqual(kv.Value, c.Stations.Length, c.Id); Assert.AreEqual(kv.Key, Dog16Ring.KindOf(c.Id)); Assert.AreEqual(c.Id, c.Ribbon);
                Assert.AreEqual(c.Agility, kv.Key == RingKind.AgilityCalm || kv.Key == RingKind.AgilityTimed); Assert.AreEqual(!c.Agility, c.Questions);
                Assert.Greater(Vector2.Distance(steward, c.Stations[0]), Dog16Ring.Reach + 1f, c.Id + ": the first pin is not under her feet at the steward");
                for (int i = 0; i < c.Stations.Length; i++)
                {
                    Assert.IsTrue(Dog16Ring.Area.Contains(c.Stations[i]), c.Id + " " + i);
                    for (int j = i + 1; j < c.Stations.Length; j++) Assert.Greater(Vector2.Distance(c.Stations[i], c.Stations[j]), 2f * Dog16Ring.Reach, c.Id + " " + i + "-" + j);
                }
            }
            Assert.AreEqual(0f, Dog16Ring.Make(RingKind.AgilityCalm).Limit); Assert.AreEqual(Dog16Ring.AgilityLimit, Dog16Ring.Make(RingKind.AgilityTimed).Limit);
            Assert.IsFalse(Dog16Ring.KindOf("nope").HasValue);
            CollectionAssert.AreEqual(Dog16Ring.RibbonIds, new[] { "db", "tri", "agc", "agt" });
        }

        [Test] public void Ring_Pins_StayClearOfTheObstaclesAndTheJudgeTable()
        {
            // the club scene's Obstacle circles in the ring (Dog16Builder): the tunnel, the A-frame, the judge's table, the steward's desk
            var blocks = new[] { new Vector3(5.0f, 3.6f, 1.3f), new Vector3(5.4f, 8.6f, 1.5f), new Vector3(-4.2f, 10.2f, 1.1f), new Vector3(0.8f, 2.2f, 1.0f) };
            foreach (RingKind k in System.Enum.GetValues(typeof(RingKind)))
                foreach (Vector2 st in Dog16Ring.Make(k).Stations)
                    foreach (Vector3 b in blocks) Assert.Greater(Vector2.Distance(st, new Vector2(b.x, b.y)), b.z + 0.3f + 0.2f, k + " " + st);
        }

        [Test] public void RingRun_WalksTheStationsInOrder_AndEarnsTheRibbonAtTheEnd()
        {
            var run = new RingRun(Dog16Ring.Make(RingKind.Triangle)); Vector2[] s = run.Course.Stations;
            Assert.IsFalse(run.Done); Assert.IsFalse(run.AtStation(new Vector2(0f, 0f))); Assert.IsFalse(run.AtStation(s[1])); Assert.IsTrue(run.AtStation(s[0]));
            Assert.IsTrue(run.AtStation(s[0] + new Vector2(Dog16Ring.Reach - 0.05f, 0f))); Assert.IsFalse(run.AtStation(s[0] + new Vector2(Dog16Ring.Reach + 0.05f, 0f)));
            Assert.AreEqual("", run.RibbonEarned);
            Assert.IsFalse(run.Advance(0)); Assert.IsTrue(run.AtStation(s[1])); Assert.IsFalse(run.Advance(1)); Assert.IsTrue(run.AtStation(s[2])); Assert.AreEqual("", run.RibbonEarned);
            Assert.IsTrue(run.Advance(2)); Assert.IsTrue(run.Done); Assert.AreEqual("tri", run.RibbonEarned); Assert.AreEqual(new[] { 0, 1, 2 }, run.Results.ToArray()); Assert.IsFalse(run.AtStation(s[2]));
        }

        [Test] public void RingRun_Calm_NeverTimesOut_Timed_RunsOutWithoutAFailure()
        {
            var calm = new RingRun(Dog16Ring.Make(RingKind.AgilityCalm)); calm.Tick(9999f); Assert.IsFalse(calm.TimedOut); Assert.AreEqual(0f, calm.Left);
            var t = new RingRun(Dog16Ring.Make(RingKind.AgilityTimed)); t.Tick(10f); Assert.IsFalse(t.TimedOut); Assert.AreEqual(35f, t.Left, 0.01f);
            for (int i = 0; i < 3; i++) t.Advance(); t.Tick(40f); Assert.IsTrue(t.TimedOut); Assert.IsFalse(t.AtStation(t.Target)); Assert.AreEqual("", t.RibbonEarned);
            var ok = new RingRun(Dog16Ring.Make(RingKind.AgilityTimed)); ok.Tick(30f); for (int i = 0; i < 4; i++) ok.Advance(); Assert.IsTrue(ok.Done); ok.Tick(100f); Assert.IsFalse(ok.TimedOut); Assert.AreEqual("agt", ok.RibbonEarned);
        }

        [Test] public void Ring_Questions_AreDrawnFromThePoolByDivision()
        {
            Dog16Data d = Dog16Data.Parse(File.ReadAllText(Path.Combine(Dir, "dog16_scratch.json")));
            foreach (Division div in new[] { Division.Junior, Division.Intermediate })
                foreach (int n in new[] { 2, 3 })
                {
                    var l = Dog16Rules.Draw(d.Items, div, Dog16Rules.Mixed, 7, new List<string>(), n);
                    Assert.AreEqual(n, l.Count); Assert.IsTrue(l.All(q => Dog16Rules.InDivision(q.Level, div))); Assert.AreEqual(n, l.Select(q => q.Id).Distinct().Count());
                }
        }

        // ---------------------------------------------------------------- the home rosette

        [Test] public void Rosette_IsAWallPiece_GivenNeverSold_AndKnownToTheHomeCode()
        {
            HomePiece p = HomeCatalogue.ById(HomeCatalogue.Dog16RosetteId);
            Assert.IsNotNull(p); Assert.AreEqual(HomeLayer.Wall, p.Layer); Assert.IsFalse(p.Blocks); Assert.AreEqual(0, p.Price);
            Assert.IsFalse(HomeCatalogue.All.Any(x => x.Id == p.Id)); Assert.IsTrue(HomeCatalogue.Specials.Any(x => x.Id == p.Id));
            SaveBlob s = SaveBlob.Defaults("2026-12-12");
            Assert.IsFalse(HomeRules.Owns(s, p.Id)); Assert.IsFalse(HomeRules.Buy(s, p.Id)); Assert.IsFalse(HomeRules.ForSale(s, p.Id));
            Assert.IsTrue(HomeRules.Grant(s, p.Id)); Assert.IsTrue(HomeRules.Owns(s, p.Id));
            Assert.IsTrue(HomeRules.Owns(Reload(s), p.Id));
        }
    }
}
