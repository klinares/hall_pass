using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using WorldTour.Core.Data;
using WorldTour.Core.Progress;
using WorldTour.Core.Shows;
using WorldTour.Core.Subjects;

namespace WorldTour.Core.Tests
{
    /// <summary>Phase 11B: the science and social studies loader, scoring per kind, the unit levels, the show mix and the save.</summary>
    public class SubjectTests
    {
        static string Sa(string name) { return DataTestPaths.Read(Path.Combine(DataTestPaths.StreamingAssets, name)); }
        static SubjectsLoad Shipped() { return SubjectFiles.LoadAll(Sa("science.json"), Sa("social_studies.json"), Sa("subjects_config.json")); }

        static Func<double> Rng(int seed) { var r = new Random(seed); return r.NextDouble; }

        // ---------- the shipped files ----------

        [Test]
        public void ShippedFiles_LoadWithNoErrorAndNothingSkipped()
        {
            SubjectsLoad l = Shipped();
            Assert.IsFalse(l.Findings.Any(f => f.IsError), string.Join("\n", l.Findings.Where(f => f.IsError)));
            Assert.IsNotNull(l.Science.Bank);
            Assert.IsNotNull(l.SocialStudies.Bank);
            Assert.GreaterOrEqual(l.Science.Bank.Items.Count, 60);
            Assert.GreaterOrEqual(l.SocialStudies.Bank.Items.Count, 60);
            Assert.IsEmpty(l.Science.Skipped);
            Assert.IsEmpty(l.SocialStudies.Skipped);
            Assert.IsFalse(l.ConfigDefaults, "subjects_config.json is used");
        }

        [Test]
        public void ShippedFiles_EveryItemHasAnAnswerTwoHintsAnExplanation_IdsUnique()
        {
            SubjectsLoad l = Shipped();
            var all = l.Science.Bank.Items.Concat(l.SocialStudies.Bank.Items).ToList();
            Assert.AreEqual(all.Count, all.Select(q => q.Id).Distinct().Count(), "duplicate ids");
            foreach (SubjectQuestion q in all)
            {
                Assert.AreEqual(2, q.Hints.Length, q.Id + " hints");
                Assert.IsFalse(string.IsNullOrWhiteSpace(q.Explanation), q.Id + " explanation");
                Assert.IsFalse(string.IsNullOrWhiteSpace(q.Prompt), q.Id + " prompt");
                Assert.IsFalse(string.IsNullOrWhiteSpace(SubjectRules.AnswerText(q)), q.Id + " answer");
                Assert.That(q.Level, Is.InRange(0, 3), q.Id);
                switch (q.Kind)
                {
                    case SubjectKind.Choice:
                        Assert.AreEqual(3, q.Wrong.Count, q.Id);
                        Assert.IsTrue(q.Wrong.All(w => !string.IsNullOrWhiteSpace(w.Why)), q.Id + " why");
                        Assert.IsTrue(SubjectRules.ChoiceRight(q, q.Answer));
                        break;
                    case SubjectKind.TrueFalseReason:
                        Assert.AreEqual(3, q.Wrong.Count, q.Id);
                        Assert.IsTrue(SubjectRules.TrueFalseRight(q, q.Value, q.Reason));
                        break;
                    case SubjectKind.Order: Assert.That(q.Steps.Count, Is.InRange(3, 6), q.Id); Assert.IsNotNull(q.Mistake, q.Id); break;
                    case SubjectKind.Match: Assert.That(q.Pairs.Count, Is.InRange(3, 5), q.Id); Assert.IsNotNull(q.Mistake, q.Id); break;
                    case SubjectKind.FillIn:
                        Assert.IsNotEmpty(q.Accepted, q.Id);
                        foreach (string a in q.Accepted) Assert.IsTrue(SubjectRules.FillRight(q, a), q.Id + " accepts " + a);
                        break;
                }
            }
            foreach (SubjectKind k in Enum.GetValues(typeof(SubjectKind))) Assert.IsTrue(all.Any(q => q.Kind == k), "no " + k + " item");
        }

        [Test]
        public void ProjectCopies_MatchTheDeployedMasters()
        {
            string world = Path.Combine(DataTestPaths.Assets, "..", "..", "world", "StreamingAssets");
            if (!Directory.Exists(world)) Assert.Ignore("no world/StreamingAssets here");
            foreach (string n in new[] { "science.json", "social_studies.json", "subjects_config.json" })
                Assert.AreEqual(File.ReadAllText(Path.Combine(world, n)), Sa(n), n + " differs from world/StreamingAssets (the build syncs it)");
        }

        // ---------- bad input: skipped, never a crash ----------

        const string GoodItem = "{\"id\":\"sci.matter.001\",\"unit\":\"matter\",\"level\":0,\"kind\":\"choice\",\"prompt\":\"what is ice?\",\"answer\":\"a solid\","
            + "\"wrong\":[{\"text\":\"a gas\",\"why\":\"a gas spreads out.\"},{\"text\":\"a liquid\",\"why\":\"a liquid flows.\"},{\"text\":\"light\",\"why\":\"light is energy.\"}],"
            + "\"hints\":[\"it keeps its shape.\",\"think of a cube from the freezer.\"],\"explanation\":\"ice is water as a solid.\",\"source_note\":\"5-PS1\"}";

        static string File1(params string[] items)
        {
            return "{\"subject\":\"science\",\"units\":[{\"id\":\"matter\",\"name\":\"matter\"}],\"items\":[" + string.Join(",", items) + "]}";
        }

        [Test]
        public void BadItem_IsSkippedWithAFinding_TheOthersLoad()
        {
            string noHints = GoodItem.Replace("sci.matter.001", "sci.matter.002").Replace("\"hints\":[\"it keeps its shape.\",\"think of a cube from the freezer.\"],", "");
            string badLevel = GoodItem.Replace("sci.matter.001", "sci.matter.003").Replace("\"level\":0", "\"level\":7");
            string twoWrong = GoodItem.Replace("sci.matter.001", "sci.matter.004").Replace(",{\"text\":\"light\",\"why\":\"light is energy.\"}", "");
            SubjectLoad l = SubjectFiles.LoadSubject(File1(GoodItem, noHints, badLevel, twoWrong, "42"), SubjectFiles.Science);
            Assert.IsNotNull(l.Bank);
            CollectionAssert.AreEqual(new[] { "sci.matter.001" }, l.Bank.Items.Select(q => q.Id).ToArray());
            CollectionAssert.AreEqual(new[] { "sci.matter.002", "sci.matter.003", "sci.matter.004", "#5" }, l.SkippedIds.ToArray());
            Assert.IsTrue(l.Findings.Any(f => f.IsError && f.Message.Contains("\"hints\" is missing")));
            Assert.IsTrue(l.Findings.Any(f => f.Message.Contains("the game skips")));
        }

        [Test]
        public void DuplicateId_TheLaterOneIsSkipped()
        {
            SubjectLoad l = SubjectFiles.LoadSubject(File1(GoodItem, GoodItem), SubjectFiles.Science);
            Assert.AreEqual(1, l.Bank.Items.Count);
            Assert.AreEqual(1, l.SkippedIds.Count);
            Assert.IsTrue(l.Findings.Any(f => f.Message.Contains("already used")));
        }

        [Test]
        public void BrokenFiles_LeaveTheSubjectOut_NeverThrow()
        {
            foreach (string text in new[] { "", "{", "[]", "{\"subject\":\"science\"}", "{\"subject\":\"maths\",\"units\":[],\"items\":[]}", File1(), File1("\"x\"") })
            {
                SubjectLoad l = null;
                Assert.DoesNotThrow(() => l = SubjectFiles.LoadSubject(text, SubjectFiles.Science), text);
                Assert.IsTrue(l.Refused, text);
                Assert.IsTrue(l.Findings.Any(f => f.IsError), text);
            }
            SubjectsLoad all = SubjectFiles.LoadAll(null, null, null);
            Assert.IsNull(all.Science.Bank);
            Assert.IsTrue(all.ConfigDefaults);
        }

        [Test]
        public void Config_ErrorsFallBackToDefaults_UnitsSwitchOff()
        {
            var banks = new Dictionary<string, SubjectBank> { { "science", SubjectFiles.LoadSubject(File1(GoodItem), "science").Bank } };
            var f = new List<Finding>();
            Assert.IsNull(SubjectFiles.LoadConfig("{\"SHOW_MIX\":{\"math\":\"lots\"}}", banks, f));
            Assert.IsNull(SubjectFiles.LoadConfig("{\"ENABLED_UNITS\":{\"science\":{\"magic\":true}}}", banks, f));
            Assert.IsNull(SubjectFiles.LoadConfig("{\"SHOW_MIX\":{\"math\":0,\"words\":0,\"science\":0,\"social_studies\":0}}", banks, f));
            SubjectsConfig c = SubjectFiles.LoadConfig("{\"ENABLED_UNITS\":{\"science\":{\"matter\":false}},\"LEVEL_UP_AFTER\":3}", banks, f = new List<Finding>());
            Assert.IsNotNull(c);
            Assert.IsFalse(c.UnitOn("science", "matter"));
            Assert.IsTrue(c.UnitOn("science", "gravity"), "a unit left out is on");
            Assert.AreEqual(3, c.LevelUpAfter);
            Assert.AreEqual(10, c.Mix("science"), "a mix key left out keeps the default");
            Assert.IsFalse(new SubjectDeck(banks["science"], c, null, Rng(1)).Available, "every unit off: nothing to play");
        }

        [Test]
        public void Config_WritingHtmlBox_IsABoolAndOffByDefault()
        {
            var banks = new Dictionary<string, SubjectBank> { { "science", SubjectFiles.LoadSubject(File1(GoodItem), "science").Bank } };
            var f = new List<Finding>();
            Assert.IsFalse(SubjectsConfig.Defaults().WritingHtmlBox, "off by default");
            Assert.IsFalse(SubjectFiles.LoadConfig("{\"LEVEL_UP_AFTER\":3}", banks, f).WritingHtmlBox, "left out: off");
            Assert.IsTrue(SubjectFiles.LoadConfig("{\"WRITING_HTML_BOX\":true}", banks, f = new List<Finding>()).WritingHtmlBox);
            Assert.IsEmpty(f.Where(x => x.IsError));
            Assert.IsFalse(SubjectFiles.LoadConfig("{\"WRITING_HTML_BOX\":false}", banks, f).WritingHtmlBox);
            Assert.IsNull(SubjectFiles.LoadConfig("{\"WRITING_HTML_BOX\":\"yes\"}", banks, f = new List<Finding>()), "not a bool: an error, the defaults play");
            Assert.IsTrue(f.Any(x => x.IsError && x.ToString().Contains("WRITING_HTML_BOX")));
        }

        // ---------- scoring per kind ----------

        static SubjectQuestion Q(SubjectKind k)
        {
            var q = new SubjectQuestion { Id = "t." + k, Subject = "science", Unit = "matter", Kind = k, Prompt = "p", Explanation = "e.", Hints = new[] { "a", "b" } };
            q.Answer = "a solid"; q.Value = true; q.Reason = "it has mass.";
            q.Wrong = new List<SubjectWrong> { new SubjectWrong { Text = "a gas", Why = "a gas spreads out." }, new SubjectWrong { Text = "x", Why = "y" }, new SubjectWrong { Text = "z", Why = "w" } };
            q.Steps = new List<string> { "one", "two", "three" };
            q.Pairs = new List<SubjectPair> { new SubjectPair { Left = "sun", Right = "star" }, new SubjectPair { Left = "moon", Right = "satellite" }, new SubjectPair { Left = "earth", Right = "planet" } };
            q.Accepted = new List<string> { "evaporation", "evaporate", "twenty-four", "annapolis, maryland" };
            return q;
        }

        [Test]
        public void Choice_OnlyTheRightText()
        {
            SubjectQuestion q = Q(SubjectKind.Choice);
            Assert.IsTrue(SubjectRules.ChoiceRight(q, "a solid"));
            Assert.IsFalse(SubjectRules.ChoiceRight(q, "a gas"));
            Assert.AreEqual("a gas spreads out.", SubjectRules.WhyFor(q, "a gas"));
        }

        [Test]
        public void TrueFalseReason_ScoresOnlyWhenBothAreRight()
        {
            SubjectQuestion q = Q(SubjectKind.TrueFalseReason);
            Assert.IsTrue(SubjectRules.TrueFalseRight(q, true, "it has mass."));
            Assert.IsFalse(SubjectRules.TrueFalseRight(q, false, "it has mass."), "right reason, wrong value");
            Assert.IsFalse(SubjectRules.TrueFalseRight(q, true, "a gas"), "right value, wrong reason");
            Assert.IsFalse(SubjectRules.TrueFalseRight(q, false, "a gas"));
        }

        [Test]
        public void Order_EveryStepInPlace()
        {
            SubjectQuestion q = Q(SubjectKind.Order);
            Assert.IsTrue(SubjectRules.OrderRight(q, new[] { "one", "two", "three" }));
            Assert.IsFalse(SubjectRules.OrderRight(q, new[] { "two", "one", "three" }));
            Assert.IsFalse(SubjectRules.OrderRight(q, new[] { "one", "two" }));
            for (int s = 0; s < 30; s++) CollectionAssert.AreNotEqual(q.Steps, SubjectRules.ShuffleNotSame(q.Steps, Rng(s)), "a shuffle never starts solved");
        }

        [Test]
        public void Match_EveryPairRight()
        {
            SubjectQuestion q = Q(SubjectKind.Match);
            var right = new Dictionary<string, string> { { "sun", "star" }, { "moon", "satellite" }, { "earth", "planet" } };
            Assert.IsTrue(SubjectRules.MatchRight(q, right));
            var wrong = new Dictionary<string, string> { { "sun", "star" }, { "moon", "planet" }, { "earth", "satellite" } };
            Assert.IsFalse(SubjectRules.MatchRight(q, wrong));
            Assert.AreEqual(1, SubjectRules.MatchCount(q, wrong));
        }

        [Test]
        public void FillIn_IgnoresCaseSpacesAndHyphens()
        {
            SubjectQuestion q = Q(SubjectKind.FillIn);
            foreach (string t in new[] { "evaporation", " Evaporation ", "EVAPORATE.", "twenty four", "Twenty-Four", "annapolis,maryland", "Annapolis, Maryland" })
                Assert.IsTrue(SubjectRules.FillRight(q, t), t);
            foreach (string t in new[] { "", "   ", "condensation", "evap" }) Assert.IsFalse(SubjectRules.FillRight(q, t), t);
            Assert.IsNull(SubjectRules.SpelledLine(q, " Evaporation"), "the first accepted answer: no extra line");
            Assert.AreEqual("spelled: evaporation", SubjectRules.SpelledLine(q, "evaporate"), "another accepted answer shows the right spelling");
            Assert.IsNull(SubjectRules.SpelledLine(q, "condensation"), "a wrong answer: no line");
        }

        // ---------- levels and the show ----------

        static ShowEngine Engine(List<ShowItem> items, SkillRecord showRecord = null)
        {
            return new ShowEngine(new ShowSetup { IsMath = false, ModeId = "science", Skill = "sci", Items = items, Gig = true, SkillRecord = showRecord ?? new SkillRecord(), Policy = LevelPolicy.Legacy, ClockMs = () => 0 });
        }

        [Test]
        public void UnitLevel_UpAfterFourRight_DownAfterTwoMisses_ShowSkillUntouched()
        {
            var policy = SubjectRules.Policy(SubjectsConfig.Defaults(), "science");
            Assert.AreEqual(0, policy.Floor); Assert.AreEqual(3, policy.Cap); Assert.AreEqual(0, policy.Start);
            var rec = new SkillRecord { Level = 0 };
            var show = new SkillRecord();
            var items = Enumerable.Range(0, 6).Select(i => (ShowItem)new SubjectItem(Q(SubjectKind.Choice), rec, policy)).ToList();
            ShowEngine e = Engine(items, show);
            e.Start();
            for (int i = 0; i < 4; i++) { e.Win(); e.Next(); }
            Assert.AreEqual(1, rec.Level, "up after 4 right in a row");
            // two misses in a row (each shown after its tries): down again
            e.Miss(); e.Reveal(); e.Next();
            e.Miss(); e.Reveal();
            Assert.AreEqual(0, rec.Level, "down after 2 misses in a row");
            Assert.AreEqual(0, show.A, "the show's own skill never moves for a subject question");
        }

        [Test]
        public void Engine_PreparesAFreshItemAtTheUnitLevel()
        {
            SubjectsLoad l = Shipped();
            SaveBlob save = SaveBlob.Defaults("2026-11-28");
            var deck = new SubjectDeck(l.Science.Bank, l.Config, save, Rng(3));
            ShowEngine e = Engine(SubjectPlayItems(deck, 3));
            e.Start();
            var it = (SubjectItem)e.Current.Item;
            Assert.IsNotNull(it.Question, "drawn when the song starts");
            Assert.AreEqual(0, it.Question.Level, "a fresh unit starts at level 0");
            Assert.AreSame(save.Skills[SubjectRules.SkillKey("science", it.Question.Unit)], it.Record, "the record is the save's");
            Assert.AreEqual(it.Question.Id, it.Kid);
        }

        static List<ShowItem> SubjectPlayItems(SubjectDeck d, int n) { return Enumerable.Range(0, n).Select(i => (ShowItem)d.NewItem(i)).ToList(); }

        [Test]
        public void Deck_FollowsTheUnitLevel_NoRepeatsInARound_SkipsUnitsSwitchedOff()
        {
            SubjectsLoad l = Shipped();
            SaveBlob save = SaveBlob.Defaults("2026-11-28");
            var policy = SubjectRules.Policy(l.Config, "science");
            foreach (SubjectUnit u in l.Science.Bank.Units) ProgressRules.SkillForShow(save, SubjectRules.SkillKey("science", u.Id), policy).Level = 2;
            var deck = new SubjectDeck(l.Science.Bank, l.Config, save, Rng(5));
            var seen = new HashSet<string>();
            for (int i = 0; i < 10; i++)
            {
                SubjectQuestion q = deck.Draw();
                Assert.IsTrue(seen.Add(q.Id), "repeat " + q.Id);
                Assert.AreEqual(2, q.Level, q.Id);
            }
            var off = SubjectsConfig.Defaults();
            off.EnabledUnits["science"] = new Dictionary<string, bool> { { "matter", false } };
            var d2 = new SubjectDeck(l.Science.Bank, off, save, Rng(6));
            for (int i = 0; i < 20; i++) Assert.AreNotEqual("matter", d2.Draw().Unit);
        }

        [Test]
        public void ShowMix_DefaultIsOneOfEachInTenSongs_FirstSongStaysTheShows()
        {
            var both = new[] { "science", "social_studies" };
            for (int s = 0; s < 50; s++)
            {
                string[] plan = SubjectMix.Plan(10, SubjectsConfig.Defaults(), both, Rng(s));
                Assert.AreEqual(1, plan.Count(x => x == "science"));
                Assert.AreEqual(1, plan.Count(x => x == "social_studies"));
                Assert.IsNull(plan[0]);
            }
            Assert.IsTrue(SubjectMix.Plan(10, SubjectsConfig.Defaults(), new string[0], Rng(1)).All(x => x == null), "no subject loaded: none");
            Assert.IsTrue(SubjectMix.Plan(1, SubjectsConfig.Defaults(), both, Rng(1)).All(x => x == null));
            var zero = SubjectsConfig.Defaults(); zero.ShowMix["science"] = 0; zero.ShowMix["social_studies"] = 0;
            Assert.IsTrue(SubjectMix.Plan(10, zero, both, Rng(1)).All(x => x == null), "0 keeps a subject out of shows");
            int gigs = 0;
            for (int s = 0; s < 400; s++) gigs += SubjectMix.Plan(4, SubjectsConfig.Defaults(), both, Rng(s)).Count(x => x != null);
            Assert.That(gigs / 400.0, Is.InRange(0.6, 1.0), "a 4-song gig averages 0.8 subject songs");
        }

        // ---------- the save ----------

        [Test]
        public void Save_UnitRecordsRoundTrip()
        {
            SaveBlob s = SaveBlob.Defaults("2026-11-28");
            var policy = SubjectRules.Policy(null, "science");
            SkillRecord r = ProgressRules.SkillForShow(s, "sci:matter", policy);
            for (int i = 0; i < 4; i++) LevelRules.Record(r, true, false, null, policy);
            Assert.AreEqual(1, r.Level);
            SaveBlob back = SaveJson.Load(SaveJson.ToText(s), "2026-11-28").Blob;
            Assert.AreEqual(1, SubjectRules.LevelOf(back, "science", "matter", policy));
            Assert.AreEqual(4, back.Skills["sci:matter"].C);
            Assert.AreEqual(0, SubjectRules.LevelOf(back, "social_studies", "economics", SubjectRules.Policy(null, "social_studies")), "an unplayed unit is at the start");
        }

        [Test]
        public void Save_OldSaveLoadsUnchanged_SubjectsAreFresh()
        {
            string fixture = Path.Combine(DataTestPaths.Assets, "..", "Tests", "Web", "fixtures", "old_save_v1.json");
            if (!File.Exists(fixture)) Assert.Ignore("no old save fixture here");
            string text = File.ReadAllText(fixture);
            SaveBlob s = SaveJson.Load(text, "2026-11-28").Blob;
            Assert.IsFalse(s.Skills.Keys.Any(k => k.StartsWith("sci:") || k.StartsWith("ss:")));
            var policy = SubjectRules.Policy(null, "science");
            Assert.AreEqual(0, SubjectRules.LevelOf(s, "science", "gravity", policy));
            Assert.IsFalse(s.Skills.ContainsKey("sci:gravity"), "looking up a level writes nothing");
            Assert.IsFalse(SaveJson.ToText(s).Contains("\"sci:"), "nothing subject-related is written into an old save until she plays");
        }
    }
}

namespace WorldTour.Core.Tests
{
    /// <summary>Phase 11B: the C# loader skips exactly the items the node rules flag (SubjectSamples/subj_*.json, kept apart from DataSamples whose every file DataFilesTests reads; expected list by validate_subjects.mjs --parity-subjects).</summary>
    public class SubjectParityTests
    {
        static string Sample(string name) { return DataTestPaths.Read(System.IO.Path.Combine(DataTestPaths.EditMode, "SubjectSamples", name)); }

        [Test]
        public void EverySample_SkipsTheSameItemsAsNode()
        {
            var expected = WorldTour.Core.Data.StrictJson.Parse(Sample("subjects_expected.json"))["samples"];
            Assert.GreaterOrEqual(expected.Count, 5);
            foreach (string name in expected.Keys)
            {
                var e = expected[name];
                string subject = name.Contains("social") ? SubjectFiles.SocialStudies : SubjectFiles.Science;
                SubjectLoad l = SubjectFiles.LoadSubject(Sample(name), subject);
                Assert.AreEqual(e["refused"].BoolValue, l.Refused, name + " refused");
                CollectionAssert.AreEqual(e["skipped"].Items.Select(x => x.String).ToArray(), l.SkippedIds.ToArray(), name + " skipped");
            }
        }
    }
}
