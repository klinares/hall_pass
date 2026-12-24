using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using WorldTour.Core.Maths;
using WorldTour.Core.Maths.Gen;
using WorldTour.Core.Subjects;

namespace WorldTour.Core.Tests
{
    /// <summary>FIX3: soundcheck's wrong choices, the two ticket-sales hints, and the added typed forms.</summary>
    public class Fix3Tests
    {
        private static double Val(MathValue v) => v.Kind == ValueKind.Fraction ? v.N / v.D : v.Number;
        private static string Family(Problem p) => p.Kind == "exp" ? (p.Label.Contains(".") ? "exp decimal" : "exp ten") : p.Kind;

        [TestCase(0), TestCase(1), TestCase(2), TestCase(3)]
        public void Soundcheck_TheAnswersRankIsEven_AndOnlyTheChoicesChanged(int level)
        {
            const int n = 40000;
            var count = new SortedDictionary<string, int[]>(StringComparer.Ordinal);
            for (int i = 1; i <= n; i++)
            {
                long seed = i * 7919L + 13;
                Problem p = Fluency.Generate(level, seed);
                string at = "flu L" + level + " seed " + seed + " " + p.Label;
                Problem web = IntendedDifferences.WithWebChoices(() => Fluency.Generate(level, seed));
                Assert.AreEqual(web.Choices.FindIndex(c => c.Correct), p.Choices.FindIndex(c => c.Correct), at + ": the right button stays");
                Assert.AreEqual(4, p.Choices.Count, at);
                double ans = Val(p.Answer.Value);
                List<double> vals = p.Choices.Select(c => Val(c.Value)).ToList();
                Assert.AreEqual(1, p.Choices.Count(c => c.Correct), at);
                Assert.AreEqual(ans, Val(p.Choices.Single(c => c.Correct).Value), at);
                Assert.AreEqual(4, vals.Distinct().Count(), at + ": four different values " + string.Join(";", vals));
                Assert.IsTrue(vals.All(v => v > 0), at + ": positive " + string.Join(";", vals));
                if (!p.Answer.Value.IsObject) Assert.IsTrue(p.Choices.All(c => c.Value.Kind == ValueKind.Number && c.Value.Number == Math.Floor(c.Value.Number)), at);
                CollectionAssert.AreEqual(p.Choices.Where(c => !c.Correct).Select(c => c.Value + ":" + c.Why).ToList(),
                    p.Traps.Select(t => t.Value + ":" + t.Why).ToList(), at + ": the traps are the wrong choices");

                if (!count.TryGetValue(Family(p), out int[] r)) count[Family(p)] = r = new int[4];
                r[vals.Count(v => v < ans)]++;

                // nothing but the choices and their traps moved
                p.Choices = web.Choices; p.Traps = web.Traps;
                Assert.AreEqual(web.ToCanonicalJson(), p.ToCanonicalJson(), at);
            }
            foreach (var kv in count)
            {
                int total = kv.Value.Sum();
                TestContext.Out.WriteLine("L" + level + " " + kv.Key + ": smallest " + kv.Value[0] + ", second " + kv.Value[1] + ", third " + kv.Value[2] + ", largest " + kv.Value[3]);
                foreach (int c in kv.Value) Assert.That(c / (double)total, Is.InRange(0.22, 0.28), kv.Key + " rank share");
            }
        }

        [Test]
        public void TicketSales_QuotientTen_NoHintNamesTen()
        {
            int tens = 0;
            for (int level = 0; level <= 3; level++)
                for (long s = 1; s <= 20000; s++)
                {
                    Problem p = MultDiv.Generate(level, s);
                    if (p.Kind != "div" || p.Answer.Value.Number != 10) continue;
                    tens++;
                    StringAssert.DoesNotContain("multiply it by 10", p.Steps[0]);
                    StringAssert.StartsWith("how many ", p.Steps[0]);
                }
            Assert.Greater(tens, 100);
        }

        [Test]
        public void TicketSales_Rows_EitherCandidateMayComeFirst()
        {
            int first = 0, second = 0;
            for (long s = 1; s <= 20000; s++)
            {
                Problem p = MultDiv.Generate(3, s);
                if (p.Kind != "rows") continue;
                long q = (long)p.Answer.Value.Number, d = p.Params["d"].Long;
                if (p.Steps[1].StartsWith(d + " " + Glyph.Times + " " + q + " = ", StringComparison.Ordinal)) first++; else second++;
            }
            Assert.That(first / (double)(first + second), Is.InRange(0.45, 0.55), first + " / " + second);
        }

        // ---------- typed forms ----------

        private static string Sa(string name) => File.ReadAllText(Path.Combine(Application.dataPath, "StreamingAssets", name));

        private static List<SubjectQuestion> Typed()
        {
            SubjectsLoad load = SubjectFiles.LoadAll(Sa("science.json"), Sa("social_studies.json"), Sa("subjects_config.json"));
            return load.Science.Bank.Items.Concat(load.SocialStudies.Bank.Items).Where(q => q.Kind == SubjectKind.FillIn).ToList();
        }

        [Test]
        public void TypedForms_FitTheShippedQuestions_AndAreAccepted()
        {
            List<SubjectQuestion> typed = Typed();
            foreach (var kv in TypedForms.ById.Where(k => !k.Key.StartsWith("dog.", StringComparison.Ordinal)))
            {
                SubjectQuestion q = typed.FirstOrDefault(x => x.Id == kv.Key);
                Assert.IsNotNull(q, kv.Key + " is a shipped typed question");
                Assert.AreEqual(kv.Value.First, q.Accepted[0], kv.Key + ": the entry was written for this answer");
                foreach (string a in kv.Value.Right) { Assert.IsTrue(SubjectRules.FillRight(q, a.ToUpperInvariant()), kv.Key + " " + a); Assert.IsNull(SubjectRules.SpelledLine(q, a), a); }
                foreach (string a in kv.Value.Slips) { Assert.IsTrue(SubjectRules.FillRight(q, a), kv.Key + " " + a); Assert.AreEqual("spelled: " + q.Accepted[0], SubjectRules.SpelledLine(q, a)); }
            }
        }

        [TestCase("sci.matter.001", "liquid"), TestCase("sci.matter.001", "air"), TestCase("sci.matter.004", "frozen"), TestCase("sci.matter.004", "melting")]
        [TestCase("sci.ecosystems.009", "carnivores"), TestCase("sci.ecosystems.009", "omnivores"), TestCase("sci.ecosystems.005", "consumer")]
        [TestCase("sci.earth_systems.004", "fresh water"), TestCase("sci.space.002", "24 days"), TestCase("sci.space.009", "hours"), TestCase("sci.xmas.001", "equinox")]
        [TestCase("ss.constitution.004", "laws"), TestCase("ss.growing_nation.021", "14th"), TestCase("ss.growing_nation.021", "thirty"), TestCase("ss.geography.002", "east")]
        [TestCase("ss.geography.008", "baltimore, md"), TestCase("ss.economics.002", "wants"), TestCase("ss.economics.011", "fee"), TestCase("ss.xmas.008", "6 days"), TestCase("ss.xmas.010", "the sun")]
        public void TypedForms_WrongAnswersStayWrong(string id, string typed)
        {
            SubjectQuestion q = Typed().Single(x => x.Id == id);
            Assert.IsFalse(SubjectRules.FillRight(q, typed), id + " " + typed);
        }

        [Test]
        public void TypedForms_Off_OrAnEditedQuestion_AddsNothing()
        {
            SubjectQuestion q = Typed().Single(x => x.Id == "ss.economics.011");
            Assert.IsTrue(SubjectRules.FillRight(q, "a tax"));
            bool was = TypedForms.On; TypedForms.On = false;
            try { Assert.IsFalse(SubjectRules.FillRight(q, "a tax")); } finally { TypedForms.On = was; }
            var edited = new SubjectQuestion { Id = q.Id, Kind = SubjectKind.FillIn };
            edited.Accepted.Add("budget");
            Assert.IsFalse(SubjectRules.FillRight(edited, "a tax"), "another answer under the same id gets no old forms");
        }
    }
}
