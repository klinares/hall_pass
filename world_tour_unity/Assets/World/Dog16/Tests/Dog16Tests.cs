using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using WorldTour.Core.Maths.Gen;
using WorldTour.Core.Progress;
using WorldTour.Core.Subjects;

namespace WorldTour.World.Dog16.Tests
{
    /// <summary>DOG16A: the dog club's rules in edit mode: the loader (TEXT1: the real words), the level map, the draw of ten, the check of each kind, the options, the save key and the show-mix weight.</summary>
    public class Dog16Tests
    {
        static string Dir { get { return Path.Combine(Application.dataPath, "World/Dog16/Data"); } }
        static Dog16Data Load() { return Dog16Data.Parse(File.ReadAllText(Path.Combine(Dir, "dog16_scratch.json"))); }
        static SubjectQuestion First(Dog16Data d, SubjectKind k) { return d.Items.First(q => q.Kind == k); }

        [Test] public void Loader_ReadsTheFile_WithTheRealWords()
        {
            // TEXT1: the advisor accepted CONTENT_16 (99) with nine changes; the real text is in, no [bracket] placeholder is left
            Dog16Data d = Load();
            Assert.AreEqual(0, d.Problems.Count, string.Join("; ", d.Problems));
            Assert.AreEqual(212, d.Items.Count); Assert.AreEqual(7, d.Units.Count); Assert.IsTrue(d.ReproOn); Assert.AreEqual(0, d.ReproHidden);
            Assert.AreEqual(144, d.Items.Count(q => q.Kind == SubjectKind.Choice)); Assert.AreEqual(54, d.Items.Count(q => q.Kind == SubjectKind.FillIn));
            Assert.AreEqual(10, d.Items.Count(q => q.Kind == SubjectKind.Match)); Assert.AreEqual(4, d.Items.Count(q => q.Kind == SubjectKind.Order));
            Assert.AreEqual(new[] { 30, 57, 61, 64 }, new[] { 0, 1, 2, 3 }.Select(l => d.Items.Count(q => q.Level == l)).ToArray());
            foreach (SubjectUnit u in d.Units) Assert.IsFalse(u.Name.Contains("["), u.Name);
            foreach (SubjectQuestion q in d.Items)
            {
                Assert.IsFalse(q.Prompt.Contains("[") || q.Explanation.Contains("[") || q.Hints[0].Contains("[") || q.Hints[1].Contains("["), q.Id);
                StringAssert.StartsWith("Dog Resource Handbook (2024), p.", q.SourceNote, q.Id); StringAssert.DoesNotContain("csv", q.SourceNote, q.Id);
                if (q.Kind == SubjectKind.Choice) { Assert.AreEqual(3, q.Wrong.Count); foreach (SubjectWrong w in q.Wrong) Assert.IsFalse(w.Text.Contains("[") || w.Why.Contains("["), q.Id); }
            }
            // the advisor's points 1, 2, 3 and 7, word for word
            StringAssert.DoesNotContain("genus", d.Find("dog.history.006").Prompt);
            Assert.AreEqual("those are the words for a male and a female dog.", d.Find("dog.history.008").Wrong[0].Why);
            Assert.AreEqual("a paste of baking soda and water", d.Find("dog.health.027").Answer);
            StringAssert.StartsWith("the handbook says", d.Find("dog.ownership.006").Explanation); StringAssert.StartsWith("the handbook says", d.Find("dog.ownership.007").Explanation);
        }

        [Test] public void DogRepro_Off_HidesTheReproductionItems()
        {
            // TEXT1 (advisor 99, point 8): one config switch, dog_repro, on by default; off hides health.030, .037 to .040 and history.010
            string text = File.ReadAllText(Path.Combine(Dir, "dog16_scratch.json"));
            string[] repro = { "dog.health.030", "dog.health.037", "dog.health.038", "dog.health.039", "dog.health.040", "dog.history.010" };
            Dog16Data on = Dog16Data.Parse(text);
            foreach (string id in repro) Assert.IsNotNull(on.Find(id), id);
            StringAssert.Contains("\"dog_repro\": \"on\"", text);
            Dog16Data off = Dog16Data.Parse(text.Replace("\"dog_repro\": \"on\"", "\"dog_repro\": \"off\""));
            Assert.IsFalse(off.ReproOn); Assert.AreEqual(6, off.ReproHidden); Assert.AreEqual(206, off.Items.Count); Assert.AreEqual(0, off.Problems.Count);
            foreach (string id in repro) Assert.IsNull(off.Find(id), id);
            foreach (Division div in new[] { Division.Junior, Division.Intermediate }) for (int seed = 0; seed < 30; seed++)
                foreach (SubjectQuestion q in Dog16Rules.Draw(off.Items, div, Dog16Rules.Mixed, seed, null)) Assert.IsFalse(System.Array.IndexOf(repro, q.Id) >= 0, q.Id);
        }

        [Test] public void Loader_SkipsABadItem_AndSaysWhy()
        {
            string t = "{\"subject\":\"dog_bowl\",\"units\":[{\"id\":\"a\",\"name\":\"[t]\"}],\"items\":[" +
                "{\"id\":\"x.1\",\"unit\":\"a\",\"level\":0,\"kind\":\"choice\",\"prompt\":\"[q]\",\"answer\":\"[a]\",\"wrong\":[{\"text\":\"[b]\",\"why\":\"[w]\"}],\"hints\":[\"[h]\",\"[h2]\"],\"explanation\":\"[e]\",\"source_note\":\"[s]\"}," +
                "{\"id\":\"x.2\",\"unit\":\"a\",\"level\":9,\"kind\":\"fill_in\",\"prompt\":\"[q]\",\"answer\":[\"z\"],\"hints\":[\"[h]\",\"[h2]\"],\"explanation\":\"[e]\"}," +
                "{\"id\":\"x.3\",\"unit\":\"a\",\"level\":0,\"kind\":\"fill_in\",\"prompt\":\"[q]\",\"answer\":[\"z\"],\"hints\":[\"[h]\",\"[h2]\"],\"explanation\":\"[e]\"}]}";
            Dog16Data d = Dog16Data.Parse(t);
            Assert.AreEqual(1, d.Items.Count); Assert.AreEqual("x.3", d.Items[0].Id); Assert.AreEqual(2, d.Problems.Count);
            Assert.IsTrue(Dog16Data.Parse("not json").Problems.Count > 0);
        }

        [Test] public void LevelMap_JuniorIsZeroAndOne_IntermediateIsTwoAndThree_SeniorIsOff()
        {
            Assert.IsFalse(Dog16Rules.SeniorOn);
            Assert.IsTrue(Dog16Rules.InDivision(0, Division.Junior)); Assert.IsTrue(Dog16Rules.InDivision(1, Division.Junior)); Assert.IsFalse(Dog16Rules.InDivision(2, Division.Junior));
            Assert.IsTrue(Dog16Rules.InDivision(2, Division.Intermediate)); Assert.IsTrue(Dog16Rules.InDivision(3, Division.Intermediate)); Assert.IsFalse(Dog16Rules.InDivision(1, Division.Intermediate));
            Assert.AreEqual(Division.Junior, Dog16Rules.DivisionOf(1)); Assert.AreEqual(Division.Intermediate, Dog16Rules.DivisionOf(2));
            Assert.AreEqual(new[] { 2, 3 }, Dog16Rules.LevelsOf(Division.Intermediate));
            foreach (SubjectQuestion q in Load().Items) Assert.IsTrue(Dog16Rules.InDivision(q.Level, Division.Junior) ^ Dog16Rules.InDivision(q.Level, Division.Intermediate), q.Id);
        }

        [Test] public void Draw_GivesTenOfTheDivision_NoRepeats_EasyToHard_AndTheSameForTheSameSeed()
        {
            Dog16Data d = Load();
            foreach (Division div in new[] { Division.Junior, Division.Intermediate })
            {
                var r = Dog16Rules.Draw(d.Items, div, "mixed", 11, null);
                Assert.AreEqual(10, r.Count); Assert.AreEqual(10, r.Select(q => q.Id).Distinct().Count());
                foreach (SubjectQuestion q in r) Assert.IsTrue(Dog16Rules.InDivision(q.Level, div), q.Id);
                for (int i = 1; i < r.Count; i++) Assert.LessOrEqual(r[i - 1].Level, r[i].Level);
                Assert.AreEqual(string.Join(",", r.Select(q => q.Id)), string.Join(",", Dog16Rules.Draw(d.Items, div, "", 11, null).Select(q => q.Id)));
                Assert.AreNotEqual(string.Join(",", r.Select(q => q.Id)), string.Join(",", Dog16Rules.Draw(d.Items, div, "mixed", 12, null).Select(q => q.Id)));
            }
        }

        [Test] public void Draw_OneTopic_StaysInTheTopic_AndASmallTopicIsToppedUp()
        {
            Dog16Data d = Load();
            var r = Dog16Rules.Draw(d.Items, Division.Intermediate, "health", 3, null);
            Assert.AreEqual(10, r.Count); foreach (SubjectQuestion q in r) Assert.AreEqual("health", q.Unit);
            int junHist = d.Items.Count(q => q.Unit == "history" && q.Level <= 1);
            Assert.Less(junHist, 10);
            var small = Dog16Rules.Draw(d.Items, Division.Junior, "history", 3, null);
            Assert.AreEqual(10, small.Count); Assert.AreEqual(junHist, small.Count(q => q.Unit == "history")); Assert.AreEqual(10, small.Select(q => q.Id).Distinct().Count());
        }

        [Test] public void Draw_PrefersWhatSheHasNotSeen()
        {
            Dog16Data d = Load();
            var pool = d.Items.Where(q => q.Level == 2 || q.Level == 3).ToList();
            var seen = new HashSet<string>(pool.Take(pool.Count - 12).Select(q => q.Id));
            var r = Dog16Rules.Draw(d.Items, Division.Intermediate, "mixed", 5, seen);
            foreach (SubjectQuestion q in r) Assert.IsFalse(seen.Contains(q.Id), q.Id);
        }

        [Test] public void Choice_HasFourDistinctOptions_AndChecksTheRightOne()
        {
            Dog16Data d = Load(); SubjectQuestion q = First(d, SubjectKind.Choice);
            var o = Dog16Rules.Options(q, 4);
            Assert.AreEqual(4, o.Count); Assert.AreEqual(4, o.Distinct().Count()); Assert.Contains(q.Answer, o);
            Assert.IsTrue(Dog16Rules.CheckChoice(q, q.Answer)); Assert.IsFalse(Dog16Rules.CheckChoice(q, q.Wrong[0].Text));
            Assert.AreEqual(q.Wrong[1].Why, Dog16Rules.WhyNot(q, q.Wrong[1].Text)); Assert.IsNull(Dog16Rules.WhyNot(q, q.Answer));
        }

        [Test] public void FillIn_AcceptsEveryListedAnswer_IgnoringCaseSpacesAndAFinalPeriod()
        {
            Dog16Data d = Load(); SubjectQuestion q = d.Items.First(x => x.Kind == SubjectKind.FillIn && x.Accepted.Count > 1);
            foreach (string a in q.Accepted) Assert.IsTrue(Dog16Rules.CheckFill(q, a), a);
            Assert.IsTrue(Dog16Rules.CheckFill(q, "  " + q.Accepted[0].ToUpperInvariant() + ". "));
            Assert.IsFalse(Dog16Rules.CheckFill(q, "")); Assert.IsFalse(Dog16Rules.CheckFill(q, "zzz"));
        }

        [Test] public void Order_NeedsTheExactSequence()
        {
            Dog16Data d = Load(); SubjectQuestion q = First(d, SubjectKind.Order);
            Assert.IsTrue(Dog16Rules.CheckOrder(q, q.Steps));
            var rev = new List<string>(q.Steps); rev.Reverse(); Assert.IsFalse(Dog16Rules.CheckOrder(q, rev));
            Assert.IsFalse(Dog16Rules.CheckOrder(q, q.Steps.Take(q.Steps.Count - 1).ToList()));
        }

        [Test] public void Match_NeedsEveryPairRight()
        {
            Dog16Data d = Load(); SubjectQuestion q = First(d, SubjectKind.Match);
            var ok = q.Pairs.ToDictionary(p => p.Left, p => p.Right); Assert.IsTrue(Dog16Rules.CheckMatch(q, ok));
            var bad = new Dictionary<string, string>(ok); string a = q.Pairs[0].Left, b = q.Pairs[1].Left; bad[a] = ok[b]; bad[b] = ok[a];
            Assert.IsFalse(Dog16Rules.CheckMatch(q, bad)); Assert.AreEqual(q.Pairs.Count - 2, SubjectRules.MatchCount(q, bad));
        }

        static SaveBlob Reload(SaveBlob s) { return SaveJson.Load(SaveJson.ToText(s), "2030-01-01").Blob; }

        [Test] public void Save_EmptyState_LeavesAnOldSaveByteForByte()
        {
            string old = File.ReadAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "../Tests/Web/fixtures/old_save_v1.json")));
            SaveBlob s = SaveJson.Load(old, "2026-12-12").Blob; string before = SaveJson.ToText(s);
            Dog16Save.Write(s, new Dog16State());
            Assert.AreEqual(before, SaveJson.ToText(s)); Assert.IsTrue(Dog16Save.Read(s).IsEmpty); StringAssert.DoesNotContain("dog16", SaveJson.ToText(s));
        }

        [Test] public void Save_RoundTrips_KeepsOtherKeys_AndAnEmptyStateRemovesTheKey()
        {
            SaveBlob s = SaveBlob.Defaults("2026-12-12"); s.Extra = JsonValue.Obj().Set("rest20", JsonValue.Obj().Set("stars", JsonValue.Num(2))); string before = SaveJson.ToText(s);
            var st = new Dog16State { Rounds = 3, Buzzers = 1, TimerOn = true, Intermediate = true, Ribbons = 2 };
            st.Record("dog.groups.001", "groups", 0); st.Record("dog.groups.002", "groups", 1); st.Record("dog.health.003", "health", 2);
            Dog16Save.Write(s, st);
            Dog16State b = Dog16Save.Read(Reload(s));
            Assert.AreEqual(3, b.Rounds); Assert.AreEqual(1, b.Buzzers); Assert.IsTrue(b.TimerOn); Assert.IsTrue(b.Intermediate); Assert.AreEqual(2, b.Ribbons);
            Assert.AreEqual(3, b.Answers); Assert.AreEqual(1, b.FirstTry); Assert.AreEqual(1, b.Hinted); Assert.AreEqual(1, b.Missed);
            Assert.AreEqual(new[] { 2, 1 }, b.Units["groups"]); Assert.AreEqual(3, b.Seen.Count);
            StringAssert.Contains("rest20", SaveJson.ToText(Reload(s)));
            Dog16Save.Write(s, new Dog16State());
            Assert.AreEqual(before, SaveJson.ToText(s));
        }

        [Test] public void Save_GarbageKey_ReadsAsDefaults_AndSeenIsCapped()
        {
            SaveBlob s = SaveBlob.Defaults("2026-12-12");
            s.Extra = JsonValue.Obj().Set("dog16", JsonValue.Str("nonsense")); Assert.IsTrue(Dog16Save.Read(s).IsEmpty);
            s.Extra = JsonValue.Obj().Set("dog16", JsonValue.Obj().Set("rounds", JsonValue.Str("many")).Set("units", JsonValue.Obj().Set("x", JsonValue.Num(9))));
            Dog16State st = Dog16Save.Read(s); Assert.AreEqual(0, st.Rounds); Assert.AreEqual(0, st.Units.Count);
            var big = new Dog16State(); for (int i = 0; i < 300; i++) big.Record("id" + i, "u", 0);
            Assert.AreEqual(Dog16Rules.SeenCap, big.Seen.Count); Assert.AreEqual("id299", big.Seen.Last());
        }

        [Test] public void DogWeight_DefaultsToFifteen_AndReadsTheScratchConfig()
        {
            Assert.AreEqual(15, Dog16Rules.DogWeight(null)); Assert.AreEqual(15, Dog16Rules.DogWeight("{}")); Assert.AreEqual(15, Dog16Rules.DogWeight("junk"));
            Assert.AreEqual(15, Dog16Rules.DogWeight(File.ReadAllText(Path.Combine(Dir, "subjects_config_dog16_scratch.json"))));
            Assert.AreEqual(30, Dog16Rules.DogWeight("{\"SHOW_MIX\":{\"dog\":30}}")); Assert.AreEqual(50, Dog16Rules.DogWeight("{\"SHOW_MIX\":{\"dog\":99}}")); Assert.AreEqual(0, Dog16Rules.DogWeight("{\"SHOW_MIX\":{\"dog\":-4}}"));
        }
    }
}
