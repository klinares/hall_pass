using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using WorldTour.Core.Data;
using WorldTour.Core.Maths;
using WorldTour.Core.Maths.Gen;
using WorldTour.Core.Progress;
using WorldTour.Core.Shows;
using WorldTour.Core.Subjects;
using WorldTour.Core.Writing;

namespace WorldTour.Core.Tests
{
    /// <summary>Stage 12X.3 (XMASLEARN): the seasonal science, social studies, math and writing items, and that they are dealt only in season, about one in five.</summary>
    public class Xmas12LearnTests
    {
        static string Sa(string name) { return DataTestPaths.Read(Path.Combine(DataTestPaths.StreamingAssets, name)); }
        static SubjectsLoad Shipped() { return SubjectFiles.LoadAll(Sa("science.json"), Sa("social_studies.json"), Sa("subjects_config.json")); }
        static Func<double> Rng(int seed) { var r = new Random(seed); return r.NextDouble; }
        static List<SubjectQuestion> Seasonal(SubjectBank b) { return b.Items.Where(q => q.IsSeasonal).ToList(); }

        // ---------- the shipped files ----------

        [TestCase("science", "sci")]
        [TestCase("social_studies", "ss")]
        public void Subjects_TenSeasonalItems_TaggedWithRealUnitKindLevelHintsAndExplanation(string subject, string prefix)
        {
            SubjectsLoad l = Shipped();
            SubjectBank bank = l.Bank(subject);
            Assert.IsNotNull(bank);
            Assert.IsFalse(l.Findings.Any(f => f.IsError), string.Join("\n", l.Findings.Where(f => f.IsError)));
            Assert.IsFalse(l.Findings.Any(f => f.Message.Contains("xmas")), "no warning about a seasonal item");
            List<SubjectQuestion> items = Seasonal(bank);
            Assert.AreEqual(10, items.Count);
            for (int i = 0; i < 10; i++) Assert.AreEqual(prefix + ".xmas." + (i + 1).ToString("000"), items[i].Id);
            foreach (SubjectQuestion q in items)
            {
                Assert.AreEqual("christmas", q.Season, q.Id);
                Assert.IsNotNull(bank.Unit(q.Unit), q.Id + " unit");
                Assert.That(q.Level, Is.InRange(0, 3), q.Id);
                Assert.AreEqual(2, q.Hints.Length, q.Id);
                Assert.IsFalse(string.IsNullOrWhiteSpace(q.Explanation), q.Id);
                Assert.IsFalse(string.IsNullOrWhiteSpace(q.Prompt), q.Id);
                Assert.IsFalse(string.IsNullOrWhiteSpace(q.SourceNote), q.Id);
            }
            for (int lv = 0; lv <= 3; lv++) Assert.IsTrue(items.Any(q => q.Level == lv), "level " + lv + " has a seasonal item");
            Assert.GreaterOrEqual(items.Select(q => q.Kind).Distinct().Count(), 4, "the existing kinds are used");
            Assert.GreaterOrEqual(items.Select(q => q.Unit).Distinct().Count(), 2, "more than one unit");
            Assert.IsEmpty(bank.Items.Where(q => !q.IsSeasonal && q.Id.Contains(".xmas.")));
        }

        [Test]
        public void SeasonalItems_UseUsSpellingKindWordsAndNoBrands()
        {
            string[] british = { "colour", "favour", "neighbour", "centre", "metre", "litre", "theatre", "behaviour", "honour", "organise", "realise", "grey", "defence", "programme" };
            string[] brands = { "santa claus", "rudolph", "frosty", "grinch", "elsa", "disney", "coca", "barbie", "lego", "amazon", "walmart", "nintendo" };
            SubjectsLoad l = Shipped();
            var all = new List<string>();
            foreach (SubjectBank b in new[] { l.Science.Bank, l.SocialStudies.Bank })
                foreach (SubjectQuestion q in Seasonal(b))
                {
                    all.Add(q.Prompt); all.Add(q.Explanation); all.AddRange(q.Hints); all.AddRange(q.Accepted); all.AddRange(q.Steps); all.Add(q.Answer ?? ""); all.Add(q.Reason ?? ""); all.Add(q.Mistake ?? "");
                    foreach (SubjectWrong w in q.Wrong) { all.Add(w.Text); all.Add(w.Why); }
                    foreach (SubjectPair p in q.Pairs) { all.Add(p.Left); all.Add(p.Right); }
                }
            MathSeasonLoad m = MathSeasonFile.Load(Sa("math_season.json"));
            foreach (SeasonMathItem i in m.Items) { all.Add(i.Prompt); all.AddRange(i.Steps); all.Add(i.Label); }
            WritingLoad w2 = WritingFile.Load(Sa("writing.json"));
            foreach (WritingPrompt p in w2.Prompts.Where(p => p.IsSeasonal)) { all.Add(p.Title); all.Add(p.Prompt); all.AddRange(p.Plan); all.AddRange(p.Check); }
            Assert.Greater(all.Count, 100);
            foreach (string t in all.Where(t => t != null).Select(t => t.ToLowerInvariant()))
            {
                foreach (string b in british) Assert.IsFalse(System.Text.RegularExpressions.Regex.IsMatch(t, "\\b" + b), "British spelling " + b + " in: " + t);
                foreach (string b in brands) Assert.IsFalse(t.Contains(b), "brand or character " + b + " in: " + t);
            }
        }

        [Test]
        public void Writing_SixSeasonalPrompts_ListedOnlyWithTheSeasonOn()
        {
            WritingLoad l = WritingFile.Load(Sa("writing.json"));
            Assert.IsFalse(l.Findings.Any(f => f.IsError), string.Join("\n", l.Findings.Where(f => f.IsError)));
            Assert.IsEmpty(l.SkippedIds);
            List<WritingPrompt> xmas = l.Prompts.Where(p => p.IsSeasonal).ToList();
            Assert.AreEqual(6, xmas.Count);
            for (int i = 0; i < 6; i++) { Assert.AreEqual("wr.xmas." + (i + 1).ToString("000"), xmas[i].Id); Assert.AreEqual("christmas", xmas[i].Season); }
            Assert.IsTrue(xmas.Any(p => p.Size == WritingFile.Verse), "a carol verse");
            List<WritingPrompt> usual = l.Prompts.Where(p => !p.IsSeasonal).ToList();
            Assert.AreEqual(33, usual.Count, "today's prompts are all still there");

            WritingLoad off = l.ForSeason(false);
            Assert.IsFalse(off.Prompts.Any(p => p.IsSeasonal), "season off: none listed");
            CollectionAssert.AreEqual(usual.Select(p => p.Id).ToList(), off.Prompts.Select(p => p.Id).ToList(), "season off: exactly today's list, in today's order");
            Assert.IsNotNull(off.ById("wr.xmas.001"), "a page written in the season still finds its prompt after it");

            WritingLoad on = l.ForSeason(true);
            Assert.AreEqual(39, on.Prompts.Count);
            Assert.IsTrue(on.Prompts.Take(6).All(p => p.IsSeasonal), "the seasonal ones come first");
            CollectionAssert.AreEqual(usual.Select(p => p.Id).ToList(), on.Prompts.Skip(6).Select(p => p.Id).ToList());
            foreach (WritingPrompt p in xmas) { Assert.AreEqual(3, p.Plan.Count, p.Id); Assert.That(p.Check.Count, Is.InRange(4, 5), p.Id); Assert.IsNotEmpty(p.Title); }
        }

        [Test]
        public void Writing_ASeasonalPromptNeedsTheRightSeasonAndId()
        {
            string tail = ",\"title\":\"T\",\"prompt\":\"P.\",\"target\":{\"size\":\"short\",\"min\":40,\"max\":60},\"plan\":[\"a\",\"b\",\"c\"],\"check\":[\"a\",\"b\",\"c\",\"d\"]}";
            Func<string, string, WritingLoad> one = (id, extra) => WritingFile.Load("{\"prompts\":[{\"id\":\"" + id + "\",\"kind\":\"short\"" + extra + tail + "]}");
            Assert.AreEqual(1, one("wr.xmas.001", ",\"season\":\"christmas\"").Prompts.Count);
            Assert.AreEqual(0, one("wr.xmas.001", ",\"season\":\"easter\"").Prompts.Count, "the season must be christmas");
            Assert.AreEqual(0, one("wr.short.001", ",\"season\":\"christmas\"").Prompts.Count, "a seasonal prompt is numbered wr.xmas.001");
            Assert.AreEqual(0, one("wr.xmas.001", "").Prompts.Count, "an ordinary prompt cannot be numbered wr.xmas");
        }

        [Test]
        public void Math_TenSeasonalItems_InExistingSkillsAndLevels_EveryAnswerChecksOut()
        {
            MathSeasonLoad l = MathSeasonFile.Load(Sa("math_season.json"));
            Assert.IsFalse(l.Findings.Any(f => f.Severity == Severity.Error), string.Join("\n", l.Findings.Select(f => f.ToString())));
            Assert.IsEmpty(l.SkippedIds);
            Assert.AreEqual(10, l.Items.Count);
            for (int i = 0; i < 10; i++) Assert.AreEqual("math.xmas." + (i + 1).ToString("000"), l.Items[i].Id);
            string[] enabled = { "md", "vol", "ops", "fm" };   // the skills math_config.json has on today (dec, frac and xy are off)
            foreach (SeasonMathItem it in l.Items)
            {
                Assert.Contains(it.Skill, enabled, it.Id);
                Assert.That(it.Level, Is.InRange(0, 3), it.Id);
                Assert.AreEqual(3, it.Steps.Count, it.Id);
                Assert.IsFalse(string.IsNullOrWhiteSpace(it.Prompt), it.Id);
                Problem p = it.ToProblem(7);
                Assert.AreEqual(MathSeasonFile.ProblemKind, p.Kind);
                Assert.IsTrue(MathSeasonFile.IsSeasonal(p));
                string keyed = Answers.Show(it.Answer).Replace("$", "").Replace("[[", "").Replace("]]", "").Replace(",", "");
                Assert.IsTrue(Answers.Check(keyed, it.Answer, false).Ok, it.Id + " takes its own answer " + keyed);
                Assert.IsFalse(Answers.Check("99999", it.Answer, false).Ok, it.Id);
                // the problem a review would store round-trips (it is never stored, but the shape is the generators')
                Assert.IsTrue(Review.Usable(p.ToJson()), it.Id);
            }
            foreach (string s in enabled) Assert.IsTrue(l.Items.Any(i => i.Skill == s), s + " has a seasonal item");
            Assert.AreEqual(4, l.Items.Count(i => i.Skill == "fm"), "fractions with cookie recipes");
            Assert.AreEqual(2, l.Items.Count(i => i.Skill == "vol"));
            Assert.AreEqual(2, l.Items.Count(i => i.Skill == "md"));
            Assert.AreEqual(2, l.Items.Count(i => i.Skill == "ops"));
        }

        [Test]
        public void Math_TheWorkedExamplesAreRight()
        {
            MathSeasonLoad l = MathSeasonFile.Load(Sa("math_season.json"));
            var want = new Dictionary<string, string>
            {
                { "math.xmas.001", "3" }, { "math.xmas.002", "1/6" }, { "math.xmas.003", "1/2" }, { "math.xmas.004", "3/2" }, { "math.xmas.005", "12" },
                { "math.xmas.006", "60" }, { "math.xmas.007", "48" }, { "math.xmas.008", "120" }, { "math.xmas.009", "20" }, { "math.xmas.010", "24" },
            };
            foreach (SeasonMathItem it in l.Items)
            {
                Assert.IsTrue(Answers.Check(want[it.Id], it.Answer, false).Ok, it.Id);
                Assert.IsFalse(Answers.Check("0", it.Answer, false).Ok, it.Id);
            }
            Assert.IsTrue(Answers.Check("1 1/2", l.Items.First(i => i.Id == "math.xmas.004").Answer, false).Ok, "a mixed number is taken too");
            Assert.IsTrue(Answers.Check("6/12", l.Items.First(i => i.Id == "math.xmas.003").Answer, false).Ok, "an equivalent fraction is taken (snack table never asks for simplest)");
        }

        [Test]
        public void Math_ABrokenItemIsSkippedTheOthersPlay()
        {
            string good = "{\"id\":\"math.xmas.001\",\"season\":\"christmas\",\"skill\":\"md\",\"level\":0,\"label\":\"x\",\"prompt\":\"2 x 3?\",\"answer\":{\"type\":\"int\",\"value\":6},\"steps\":[\"a\",\"b\",\"c\"]}";
            Func<string, MathSeasonLoad> load = items => MathSeasonFile.Load("{\"items\":[" + items + "]}");
            Assert.AreEqual(1, load(good).Items.Count);
            Assert.AreEqual(1, load(good + "," + good.Replace("001", "002").Replace("\"christmas\"", "\"easter\"")).Items.Count, "wrong season");
            Assert.AreEqual(1, load(good + "," + good).Items.Count, "the same id twice");
            Assert.AreEqual(1, load(good + "," + good.Replace("001", "002").Replace("\"md\"", "\"zz\"")).Items.Count, "unknown skill");
            Assert.AreEqual(1, load(good + "," + good.Replace("001", "002").Replace("\"level\":0", "\"level\":9")).Items.Count, "level out of range");
            Assert.AreEqual(1, load(good + "," + good.Replace("001", "002").Replace("\"b\",", "")).Items.Count, "two steps");
            Assert.AreEqual(1, load(good + "," + good.Replace("001", "002").Replace("\"value\":6", "\"value\":\"six\"")).Items.Count, "text for an int");
            Assert.AreEqual(1, load(good + "," + good.Replace("math.xmas.001", "math.zz.002")).Items.Count, "id shape");
            Assert.AreEqual(0, MathSeasonFile.Load("not json").Items.Count);
            Assert.AreEqual(0, MathSeasonFile.Load(null).Items.Count);
        }

        // ---------- season off: nothing seasonal, ever ----------

        [Test]
        public void SeasonOff_NoSeasonalQuestionIsEverDealt()
        {
            SubjectsLoad l = Shipped();
            foreach (SubjectBank bank in new[] { l.Science.Bank, l.SocialStudies.Bank })
            {
                SaveBlob save = SaveBlob.Defaults("2026-12-05");
                var deck = new SubjectDeck(bank, l.Config, save, Rng(11));   // SeasonOn is false
                Assert.IsFalse(deck.SeasonOn);
                Assert.IsFalse(deck.SeasonalAvailable);
                Assert.IsNull(deck.DrawSeasonal());
                for (int i = 0; i < 3000; i++)
                {
                    Assert.IsFalse(deck.Draw().IsSeasonal);
                    // a slot that asks for a seasonal question still gets an ordinary one
                    SubjectItem it = deck.NewItem(i, true);
                    it.Prepare();
                    Assert.IsFalse(it.Question.IsSeasonal);
                }
            }
        }

        [Test]
        public void SeasonOn_AnOrdinaryDrawNeverDealsASeasonalQuestion_SoTodaysDecksAreUnchanged()
        {
            SubjectsLoad l = Shipped();
            var deck = new SubjectDeck(l.Science.Bank, l.Config, SaveBlob.Defaults("2026-12-05"), Rng(3)) { SeasonOn = true };
            for (int i = 0; i < 2000; i++) Assert.IsFalse(deck.Draw().IsSeasonal);
            // and the units and kinds an ordinary deck offers are the same as if the seasonal items were not in the file
            SubjectBank stripped = new SubjectBank { Subject = l.Science.Bank.Subject, Units = l.Science.Bank.Units, Items = l.Science.Bank.Items.Where(q => !q.IsSeasonal).ToList() };
            var a = new SubjectDeck(l.Science.Bank, l.Config, SaveBlob.Defaults("2026-12-05"), Rng(21));
            var b = new SubjectDeck(stripped, l.Config, SaveBlob.Defaults("2026-12-05"), Rng(21));
            for (int i = 0; i < 300; i++) Assert.AreEqual(b.Draw().Id, a.Draw().Id, "draw " + i);
        }

        // ---------- season on: about one in five ----------

        [TestCase("science")]
        [TestCase("social_studies")]
        public void SeasonOn_AboutOneQuestionInFiveIsSeasonal_InARoundOfFive(string subject)
        {
            SubjectsLoad l = Shipped();
            var rng = Rng(77);
            int seasonal = 0, total = 0;
            for (int round = 0; round < 600; round++)
            {
                var deck = new SubjectDeck(l.Bank(subject), l.Config, SaveBlob.Defaults("2026-12-05"), rng) { SeasonOn = true };
                HashSet<int> flags = deck.SeasonalAvailable ? LearnSeason.Pick(5, rng) : new HashSet<int>();
                for (int i = 0; i < 5; i++)
                {
                    SubjectItem it = deck.NewItem(i, flags.Contains(i));
                    it.Prepare();
                    total++;
                    if (it.Question.IsSeasonal) seasonal++;
                }
            }
            double share = seasonal / (double)total;
            Assert.That(share, Is.InRange(0.12, 0.28), subject + " seasonal share " + share);
        }

        [Test]
        public void SeasonOn_AboutOneInFive_WhenAShowHoldsOneSongOfASubject()
        {
            SubjectsLoad l = Shipped();
            var rng = Rng(5);
            int seasonal = 0, total = 4000;
            for (int s = 0; s < total; s++)
            {
                var deck = new SubjectDeck(l.Science.Bank, l.Config, SaveBlob.Defaults("2026-12-05"), rng) { SeasonOn = true };
                HashSet<int> flags = LearnSeason.Pick(1, rng);
                SubjectItem it = deck.NewItem(s, flags.Contains(0));
                it.Prepare();
                if (it.Question.IsSeasonal) seasonal++;
            }
            Assert.That(seasonal / (double)total, Is.InRange(0.15, 0.25));
        }

        [Test]
        public void LearnSeason_CountsAndPicks()
        {
            Assert.AreEqual(0, LearnSeason.Count(0, Rng(1)));
            for (int s = 0; s < 50; s++) Assert.AreEqual(1, LearnSeason.Count(5, Rng(s)), "five songs: exactly one");
            for (int s = 0; s < 50; s++) Assert.AreEqual(2, LearnSeason.Count(10, Rng(s)));
            int hits = 0;
            for (int s = 0; s < 1000; s++) hits += LearnSeason.Count(1, Rng(s));
            Assert.That(hits / 1000.0, Is.InRange(0.15, 0.25));
            for (int s = 0; s < 50; s++)
            {
                HashSet<int> p = LearnSeason.Pick(5, Rng(s));
                Assert.AreEqual(1, p.Count);
                Assert.IsTrue(p.All(i => i >= 0 && i < 5));
            }
        }

        [Test]
        public void SeasonalDraw_IsAtHerLevelOrOneAway_NoRepeatUntilTheyRunOut()
        {
            SubjectsLoad l = Shipped();
            SaveBlob save = SaveBlob.Defaults("2026-12-05");
            var deck = new SubjectDeck(l.Science.Bank, l.Config, save, Rng(9)) { SeasonOn = true };
            var seen = new HashSet<string>();
            int n = Seasonal(l.Science.Bank).Count(q => Math.Abs(q.Level - deck.LevelOf(q.Unit)) <= 1);
            Assert.GreaterOrEqual(n, 4);
            for (int i = 0; i < n; i++)
            {
                SubjectQuestion q = deck.DrawSeasonal();
                Assert.IsNotNull(q);
                Assert.IsTrue(q.IsSeasonal);
                Assert.LessOrEqual(Math.Abs(q.Level - deck.LevelOf(q.Unit)), 1, q.Id);
                Assert.IsTrue(seen.Add(q.Id), "repeat " + q.Id);
            }
            // with every unit at level 3 the seasonal items near it are levels 2 and 3
            var policy = SubjectRules.Policy(l.Config, "science");
            foreach (SubjectUnit u in l.Science.Bank.Units) ProgressRules.SkillForShow(save, SubjectRules.SkillKey("science", u.Id), policy).Level = 3;
            var high = new SubjectDeck(l.Science.Bank, l.Config, save, Rng(10)) { SeasonOn = true };
            for (int i = 0; i < 20; i++) Assert.GreaterOrEqual(high.DrawSeasonal().Level, 2);
        }

        [Test]
        public void SeasonalDraw_RespectsAUnitSwitchedOff()
        {
            SubjectsLoad l = Shipped();
            var cfg = SubjectsConfig.Defaults();
            cfg.EnabledUnits["social_studies"] = new Dictionary<string, bool> { { "geography", false } };
            var deck = new SubjectDeck(l.SocialStudies.Bank, cfg, SaveBlob.Defaults("2026-12-05"), Rng(2)) { SeasonOn = true };
            for (int i = 0; i < 60; i++) Assert.AreNotEqual("geography", deck.DrawSeasonal()?.Unit ?? "none");
        }

        // ---------- seasonal math in a show ----------

        static List<ShowItem> Fresh(int n) { var l = new List<ShowItem>(); for (int i = 0; i < n; i++) l.Add(new MathItem("fm", null, 100 + i)); return l; }

        [Test]
        public void MathMix_AboutOneInFive_NotTheFirstSong_NotAReviewProblem_OnlyTheShowsSkill()
        {
            MathSeasonLoad l = MathSeasonFile.Load(Sa("math_season.json"));
            var rng = Rng(31);
            var used = new HashSet<string>();
            int seasonal = 0, total = 0;
            for (int show = 0; show < 800; show++)
            {
                List<ShowItem> songs = Fresh(5);
                songs[2] = new MathItem("fm", 1, 55, l.Items[0].ToProblem(55));   // a review problem keeps its place
                Problem review = songs[2] is MathItem rm ? rm.Prob : null;
                int n = MathSeasonFile.Mix(songs, l.Items, "fm", 1, used, rng);
                Assert.IsInstanceOf<MathItem>(songs[0]);
                Assert.IsNull(((MathItem)songs[0]).Prob, "the first song stays the show's own");
                Assert.AreSame(review, ((MathItem)songs[2]).Prob, "a review problem is left alone");
                int here = songs.Count(s => s is MathItem m && MathSeasonFile.IsSeasonal(m.Prob) && m.Prob != review);
                Assert.AreEqual(n, here);
                foreach (ShowItem s in songs) { var m = (MathItem)s; if (m.Prob != null && m != songs[2] && MathSeasonFile.IsSeasonal(m.Prob)) { Assert.AreEqual("fm", m.Prob.Skill); Assert.LessOrEqual(Math.Abs(m.Prob.Level - 1), 1); Assert.AreEqual(m.Prob.Level, m.Level.Value); } }
                seasonal += n; total += 5;
            }
            Assert.That(seasonal / (double)total, Is.InRange(0.12, 0.28), "seasonal math share");
        }

        [Test]
        public void MathMix_NothingForASkillWithNoSeasonalItemNearHerLevel()
        {
            MathSeasonLoad l = MathSeasonFile.Load(Sa("math_season.json"));
            var songs = Fresh(5);
            Assert.AreEqual(0, MathSeasonFile.Mix(songs, l.Items, "md", 3, new HashSet<string>(), Rng(1), true), "md items are level 0 only: level 3 is too far");
            Assert.AreEqual(0, MathSeasonFile.Mix(songs, l.Items, "dec", 0, new HashSet<string>(), Rng(1), true), "no dec item");
            Assert.AreEqual(0, MathSeasonFile.Mix(songs, new List<SeasonMathItem>(), "fm", 0, null, Rng(1), true));
            Assert.AreEqual(0, MathSeasonFile.Mix(null, l.Items, "fm", 0, null, Rng(1)));
            Assert.IsTrue(songs.All(s => ((MathItem)s).Prob == null));
        }

        [Test]
        public void MathMix_ForceMakesEveryFreshSongSeasonal_ExceptTheFirst()
        {
            MathSeasonLoad l = MathSeasonFile.Load(Sa("math_season.json"));
            var songs = Fresh(5);
            Assert.AreEqual(4, MathSeasonFile.Mix(songs, l.Items, "fm", 1, new HashSet<string>(), Rng(4), true));
            Assert.IsNull(((MathItem)songs[0]).Prob);
            for (int i = 1; i < 5; i++) Assert.IsTrue(MathSeasonFile.IsSeasonal(((MathItem)songs[i]).Prob));
            // the three fm items within one level of hers (levels 0, 1 and 2 at level 1) are used before any repeats; the level 3 one is too far
            Assert.AreEqual(3, songs.Skip(1).Select(s => ((MathItem)s).Prob.Params["id"].String).Distinct().Count());
            Assert.IsTrue(songs.Skip(1).All(s => ((MathItem)s).Prob.Level <= 2));
        }

        [Test]
        public void SeasonalMath_IsNeverSavedForReview()
        {
            MathSeasonLoad l = MathSeasonFile.Load(Sa("math_season.json"));
            var item = new MathItem("fm", 1, 5, l.Items[1].ToProblem(5));
            List<ReviewEntry> list = Review.Record(new List<ReviewEntry>(), "fm", item, false, true);
            Assert.IsEmpty(list, "a missed seasonal question is not queued");
            var other = new MathItem("fm", 1, 6, Generators.Generate("fm", 1, 6));
            Assert.AreEqual(1, Review.Record(new List<ReviewEntry>(), "fm", other, false, true).Count, "an ordinary miss still is");
        }

        // ---------- the data sync ----------

        [Test]
        public void DataSync_MathSeasonIsOptional_CopiedWhenTheMasterHasIt()
        {
            string root = Path.Combine(Path.GetTempPath(), "xmas12learn_" + Guid.NewGuid().ToString("N"));
            string deployed = Path.Combine(root, "deployed"), project = Path.Combine(root, "project");
            try
            {
                Directory.CreateDirectory(deployed);
                foreach (string f in WorldDataSync.Files) File.Copy(Path.Combine(DataTestPaths.StreamingAssets, f), Path.Combine(deployed, f));
                List<string> log = WorldDataSync.SyncToProject(deployed, project);   // an older master without math_season.json still syncs
                Assert.IsFalse(File.Exists(Path.Combine(project, "math_season.json")));
                Assert.IsTrue(log.Any(x => x.Contains("math_season.json") && x.Contains("optional")));
                File.Copy(Path.Combine(DataTestPaths.StreamingAssets, "math_season.json"), Path.Combine(deployed, "math_season.json"));
                WorldDataSync.SyncToProject(deployed, project);
                Assert.AreEqual(File.ReadAllText(Path.Combine(deployed, "math_season.json")), File.ReadAllText(Path.Combine(project, "math_season.json")));
            }
            finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
        }

        [Test]
        public void SubjectFile_ASeasonalItemNeedsSeasonChristmasAndAnXmasId()
        {
            string unit = "{\"id\":\"matter\",\"name\":\"matter\"}";
            Func<string, string, SubjectLoad> load = (id, extra) => SubjectFiles.LoadSubject(
                "{\"subject\":\"science\",\"units\":[" + unit + "],\"items\":[{\"id\":\"" + id + "\",\"unit\":\"matter\",\"level\":0,\"kind\":\"choice\",\"prompt\":\"what?\",\"answer\":\"a\"," +
                "\"wrong\":[{\"text\":\"b\",\"why\":\"no.\"},{\"text\":\"c\",\"why\":\"no.\"},{\"text\":\"d\",\"why\":\"no.\"}],\"hints\":[\"h1\",\"h2\"],\"explanation\":\"yes.\",\"source_note\":\"n\"" + extra + "}]}", "science");
            SubjectLoad ok = load("sci.xmas.001", ",\"season\":\"christmas\"");
            Assert.AreEqual(1, ok.Bank.Items.Count);
            Assert.IsTrue(ok.Bank.Items[0].IsSeasonal);
            Assert.IsEmpty(ok.Findings.Where(f => f.Severity == Severity.Warning).ToList(), "an xmas id is the right id for a seasonal item");
            Assert.IsNull(load("sci.xmas.001", ",\"season\":\"easter\"").Bank, "the only item has a bad season, so it is skipped");
            Assert.IsTrue(load("sci.matter.001", ",\"season\":\"christmas\"").Findings.Any(f => f.Message.Contains("seasonal ids")), "a seasonal item with a unit id gets a warning");
            Assert.IsFalse(load("sci.matter.001", "").Bank.Items[0].IsSeasonal);
        }
    }
}
