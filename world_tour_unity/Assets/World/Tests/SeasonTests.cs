using System;
using NUnit.Framework;
using UnityEngine;
using WorldTour.Core.Meta;
using WorldTour.Core.Tour;
using WorldTour.World.Audio;

namespace WorldTour.World.Tests
{
    /// <summary>Stage 12X.1 (XMASCODE): the season switch, its decisions, the greetings, the carol and the snow budget. No scene is needed: the decisions are plain functions.</summary>
    public class SeasonTests
    {
        [SetUp] public void Reset() { Season12.ResetForTests(); }
        [TearDown] public void Clean() { Season12.ResetForTests(); }

        static DateTime D(int m, int d) { return new DateTime(2026, m, d, 12, 0, 0); }

        // ---------------- the auto window ----------------

        [Test]
        public void AutoWindow_NovThirtyOff_DecFirstOn_DecThirtyFirstOn_JanSixthOn_JanSeventhOff()
        {
            var c = Season12.Parse("{ \"season\": \"auto\", \"autoFrom\": \"12-01\", \"autoTo\": \"01-06\" }");
            string src;
            Assert.AreEqual("none", Season12.KindFor(c, D(11, 30), null, out src));
            Assert.AreEqual("christmas", Season12.KindFor(c, D(12, 1), null, out src));
            Assert.AreEqual("christmas", Season12.KindFor(c, D(12, 31), null, out src));
            Assert.AreEqual("christmas", Season12.KindFor(c, D(1, 1), null, out src));
            Assert.AreEqual("christmas", Season12.KindFor(c, D(1, 6), null, out src));
            Assert.AreEqual("none", Season12.KindFor(c, D(1, 7), null, out src));
            Assert.AreEqual("auto", src);
            Assert.AreEqual("none", Season12.KindFor(c, D(6, 15), null, out src));
        }

        [Test]
        public void AutoWindow_DefaultsApply_WhenTheFileLeavesThemOut()
        {
            var c = Season12.Parse("{ \"season\": \"auto\" }");
            Assert.IsTrue(c.Valid);
            Assert.AreEqual(1201, c.From);
            Assert.AreEqual(106, c.To);
            string src;
            Assert.AreEqual("christmas", Season12.KindFor(c, D(12, 24), null, out src));
        }

        [Test]
        public void AutoWindow_NotWrapping_IsInclusiveAtBothEnds()
        {
            Assert.IsFalse(Season12.InWindow(D(2, 28), 301, 305));
            Assert.IsTrue(Season12.InWindow(D(3, 1), 301, 305));
            Assert.IsTrue(Season12.InWindow(D(3, 5), 301, 305));
            Assert.IsFalse(Season12.InWindow(D(3, 6), 301, 305));
        }

        [Test]
        public void AutoWindow_UsesTheDayNotTheTime()
        {
            var c = Season12.Parse("{ \"season\": \"auto\" }");
            string src;
            Assert.AreEqual("christmas", Season12.KindFor(c, new DateTime(2027, 1, 6, 23, 59, 59), null, out src));
            Assert.AreEqual("none", Season12.KindFor(c, new DateTime(2026, 11, 30, 23, 59, 59), null, out src));
            Assert.AreEqual("christmas", Season12.KindFor(c, new DateTime(2026, 12, 1, 0, 0, 0), null, out src));
        }

        // ---------------- the parse ----------------

        [Test]
        public void Parse_MissingBrokenOrUnknown_MeansNone()
        {
            string src;
            foreach (string bad in new[] { null, "", "   ", "not json", "{ \"season\": \"chr", "[1, 2]", "{}", "{ \"season\": \"easter\" }", "{ \"season\": 3 }", "{ \"season\": \"\" }", "{ \"autoFrom\": \"12-01\" }" })
            {
                var c = Season12.Parse(bad);
                Assert.AreEqual("none", Season12.KindFor(c, D(12, 24), null, out src), "text: " + (bad ?? "null"));
                Assert.IsFalse(c.Valid, "text: " + (bad ?? "null"));
            }
            Assert.AreEqual("none", Season12.KindFor(null, D(12, 24), null, out src));
            Assert.AreEqual("none", Season12.KindFor(Season12.Config.Missing, D(12, 24), null, out src));
        }

        [Test]
        public void Parse_UnreadableWindow_MeansNone()
        {
            string src;
            foreach (string bad in new[] { "{ \"season\": \"auto\", \"autoFrom\": \"december\" }", "{ \"season\": \"auto\", \"autoTo\": \"13-01\" }", "{ \"season\": \"auto\", \"autoFrom\": \"02-30\" }", "{ \"season\": \"auto\", \"autoFrom\": \"12\" }" })
                Assert.AreEqual("none", Season12.KindFor(Season12.Parse(bad), D(12, 24), null, out src), bad);
        }

        [Test]
        public void Parse_ChristmasAndNone_IgnoreTheDate()
        {
            string src;
            var xmas = Season12.Parse("{ \"season\": \"christmas\" }");
            var none = Season12.Parse("{ \"season\": \"none\", \"autoFrom\": \"01-01\", \"autoTo\": \"12-31\" }");
            Assert.AreEqual("christmas", Season12.KindFor(xmas, D(7, 4), null, out src));
            Assert.AreEqual("file", src);
            Assert.AreEqual("none", Season12.KindFor(none, D(12, 24), null, out src));
            Assert.AreEqual("file", src);
        }

        [Test]
        public void Parse_IsCaseAndSpaceTolerant_AndSkipsAByteOrderMark()
        {
            string src;
            Assert.AreEqual("christmas", Season12.KindFor(Season12.Parse("﻿  { \"season\": \" Christmas \" }  "), D(7, 4), null, out src));
        }

        [Test]
        public void TryMonthDay_AcceptsRealDaysOnly()
        {
            int md;
            Assert.IsTrue(Season12.TryMonthDay("12-01", out md)); Assert.AreEqual(1201, md);
            Assert.IsTrue(Season12.TryMonthDay("1-6", out md)); Assert.AreEqual(106, md);
            Assert.IsTrue(Season12.TryMonthDay("02-29", out md));
            Assert.IsFalse(Season12.TryMonthDay("02-30", out md));
            Assert.IsFalse(Season12.TryMonthDay("00-10", out md));
            Assert.IsFalse(Season12.TryMonthDay("12-32", out md));
            Assert.IsFalse(Season12.TryMonthDay("-1-5", out md));
            Assert.IsFalse(Season12.TryMonthDay(null, out md));
        }

        // ---------------- the test hook and the none path ----------------

        [Test]
        public void TestWord_BeatsTheFileAndTheClock()
        {
            string src;
            var auto = Season12.Parse("{ \"season\": \"auto\" }");
            Assert.AreEqual("christmas", Season12.KindFor(auto, D(7, 4), "christmas", out src));
            Assert.AreEqual("test", src);
            Assert.AreEqual("none", Season12.KindFor(auto, D(12, 24), "none", out src));
            Assert.AreEqual("test", src);
            Assert.AreEqual("christmas", Season12.KindFor(auto, D(12, 24), "whatever", out src));   // not a season word: the clock decides
            Assert.AreEqual("auto", src);
        }

        [Test]
        public void Session_DefaultsToNone_UntilTheFileIsRead_AndTheTestHookSetsAndClears()
        {
            Assert.IsFalse(Season12.Active);
            Assert.IsFalse(Season12.Resolved);
            Season12.Now = () => D(7, 4);
            Season12.Load("{ \"season\": \"auto\" }");
            Assert.IsTrue(Season12.Resolved);
            Assert.IsFalse(Season12.Active);
            int changes = 0;
            Season12.Changed += () => changes++;
            Season12.SetTest("christmas");
            Assert.IsTrue(Season12.Active);
            Assert.AreEqual("test", Season12.Source);
            Assert.AreEqual(1, changes);
            Season12.SetTest("none");
            Assert.IsFalse(Season12.Active);
            Assert.AreEqual(2, changes);
            Season12.SetTest("");
            Assert.AreEqual("auto", Season12.Source);
            Assert.IsFalse(Season12.Active);
            Season12.Now = () => D(12, 24);
            Season12.Load("{ \"season\": \"auto\" }");
            Assert.IsTrue(Season12.Active);
            Assert.AreEqual("christmas", Season12.Kind);
        }

        [Test]
        public void NonePath_LoadsNothing()
        {
            Assert.IsFalse(Season12.ShouldLoadOverlay("none", true));
            Assert.IsFalse(Season12.ShouldLoadOverlay("none", false));
            Assert.IsFalse(Season12.ShouldLoadOverlay("christmas", false));   // a build without the overlay scene
            Assert.IsTrue(Season12.ShouldLoadOverlay("christmas", true));
            Season12.Load(null);
            Assert.IsFalse(Season12.Active);
            Assert.IsFalse(Season12.ShouldLoadOverlay(Season12.Kind, true));
            Assert.IsNull(SeasonLines.ForFolk("gardener"));
            Assert.IsNull(SeasonLines.ForShop("boutique"));
            Assert.IsNull(SeasonLines.ForSubject("science"));
        }

        [Test]
        public void LogLine_HasTheFourFieldsInOrder()
        {
            Assert.AreEqual("WT_SEASON kind=christmas active=1 overlay=1 source=test", Season12.LogLine("christmas", true, "test"));
            Assert.AreEqual("WT_SEASON kind=none active=0 overlay=0 source=auto", Season12.LogLine("none", false, "auto"));
            Assert.AreEqual("WT_SEASON kind=christmas active=1 overlay=0 source=file", Season12.LogLine("christmas", false, "file"));
        }

        [Test]
        public void OverlayScene_IsInTheBuildList_WhenItExists()
        {
            string path = "Assets/World/Season/Christmas/Hub12_Xmas.unity";
            Assert.IsTrue(System.IO.File.Exists(path), "the overlay scene must exist (a stub at least)");
            Assert.AreEqual("Hub12_Xmas", System.IO.Path.GetFileNameWithoutExtension(path));
            Assert.AreEqual("Hub12_Xmas", Season12.OverlayScene);
        }

        [Test]
        public void SeasonFile_InStreamingAssets_IsValidAndAuto()
        {
            string text = System.IO.File.ReadAllText("Assets/StreamingAssets/season.json");
            var c = Season12.Parse(text);
            Assert.IsTrue(c.Valid);
            Assert.AreEqual("auto", c.Season);
            Assert.AreEqual(1201, c.From);
            Assert.AreEqual(106, c.To);
        }

        // ---------------- the greetings ----------------

        static void CheckLine(string who, string line)
        {
            Assert.IsFalse(string.IsNullOrWhiteSpace(line), who + ": no line");
            Assert.LessOrEqual(SeasonLines.Words(line), 12, who + ": " + line);
            Assert.IsTrue(char.IsUpper(line[0]), who + ": starts with a capital: " + line);
            char last = line[line.Length - 1];
            Assert.IsTrue(last == '.' || last == '!' || last == '?', who + ": ends a sentence: " + line);
            Assert.AreEqual(line.Trim(), line, who);
            Assert.IsFalse(line.Contains("  "), who);
        }

        [Test]
        public void Greetings_EveryTownspersonHasOne_InTheSeasonOnly()
        {
            Assert.IsNull(SeasonLines.ForFolk("gardener"));   // off
            Season12.SetTest("christmas");
            foreach (HubFolk f in HubRules.Folk)
            {
                string line = SeasonLines.ForFolk(f.Name);
                CheckLine(f.Name, line);
                Assert.AreNotEqual(f.Line, line, f.Name + ": the normal line is a different one");
            }
            Assert.AreEqual(HubRules.Folk.Length, SeasonLines.Folk.Count, "no line for a name that is not a townsperson");
            Season12.SetTest("none");
            Assert.IsNull(SeasonLines.ForFolk("gardener"));
        }

        [Test]
        public void Greetings_EveryShopkeeperAndSubjectFrontHasOne()
        {
            Season12.SetTest("christmas");
            foreach (ShopInfo s in ShopRules.All) CheckLine("shop " + s.Id, SeasonLines.ForShop(s.Id));
            Assert.AreEqual(ShopRules.All.Count, SeasonLines.Shops.Count);
            foreach (string subject in new[] { "science", "social_studies" }) CheckLine("subject " + subject, SeasonLines.ForSubject(subject));
            Assert.IsNull(SeasonLines.ForFolk("nobody"));
            Assert.IsNull(SeasonLines.ForFolk(null));
        }

        [Test]
        public void Greetings_AreKind_NoShouting()
        {
            Season12.SetTest("christmas");
            foreach (var table in new[] { SeasonLines.Folk, SeasonLines.Shops, SeasonLines.Subjects })
                foreach (var kv in table)
                {
                    Assert.AreNotEqual(kv.Value.ToUpperInvariant(), kv.Value, kv.Key);
                    Assert.IsFalse(kv.Value.Contains("!!"), kv.Key);
                }
        }

        // ---------------- the carol ----------------

        [Test]
        public void Carol_IsJingleBellsChorus_SixteenBars()
        {
            Assert.AreEqual(WorldSynth.CarolMidi.Length, WorldSynth.CarolBeats.Length);
            float beats = 0f;
            foreach (float b in WorldSynth.CarolBeats) beats += b;
            Assert.AreEqual(64f, beats, 1e-4f);
            for (int i = 0; i < 3; i++) Assert.AreEqual(64, WorldSynth.CarolMidi[i]);   // E E E: "jingle bells"
            Assert.AreEqual(60, WorldSynth.CarolMidi[WorldSynth.CarolMidi.Length - 1]);   // home on C
            foreach (int m in WorldSynth.CarolMidi) Assert.That(m, Is.InRange(60, 67));
            Assert.AreEqual(261.63f, WorldSynth.Hz(60), 0.05f);
            Assert.AreEqual(440f, WorldSynth.Hz(69), 0.01f);
        }

        [Test]
        public void Carol_Samples_AreSoundingFiniteAndPeakAtOne()
        {
            float[] a = WorldSynth.Carol();
            float expect = (64f + WorldSynth.CarolRestBeats) * 60f / WorldSynth.CarolBpm;
            Assert.That(a.Length / (float)WorldSynth.SampleRate, Is.InRange(expect, expect + 1.5f));
            float peak = 0f; double energy = 0;
            foreach (float s in a) { Assert.IsFalse(float.IsNaN(s) || float.IsInfinity(s)); peak = Mathf.Max(peak, Mathf.Abs(s)); energy += s * s; }
            Assert.AreEqual(1f, peak, 1e-4f);
            Assert.Greater(Math.Sqrt(energy / a.Length), 0.03, "not nearly silent");
            // the first note (E, a third of a second in) sounds, and the rest at the end is quiet
            float head = 0f; for (int i = 0; i < 4000; i++) head = Mathf.Max(head, Mathf.Abs(a[i]));
            Assert.Greater(head, 0.1f);
            float tail = 0f; for (int i = a.Length - WorldSynth.SampleRate / 2; i < a.Length; i++) tail = Mathf.Max(tail, Mathf.Abs(a[i]));
            Assert.Less(tail, 0.02f, "the loop breathes before it starts again");
        }

        [Test]
        public void Carol_IsTheSameEveryTime()
        {
            float[] a = WorldSynth.Carol(), b = WorldSynth.Carol();
            Assert.AreEqual(a.Length, b.Length);
            for (int i = 0; i < a.Length; i += 97) Assert.AreEqual(a[i], b[i]);
        }

        [Test]
        public void Carol_Gain_FallsFromOneAtTheSingersToZeroAtEightMetres()
        {
            Assert.AreEqual(1f, SeasonCarol.Gain(0f), 1e-5f);
            Assert.AreEqual(0f, SeasonCarol.Gain(8f), 1e-5f);
            Assert.AreEqual(0f, SeasonCarol.Gain(20f));
            Assert.AreEqual(1f, SeasonCarol.Gain(-1f), 1e-5f);
            float prev = 2f;
            for (float d = 0f; d <= 8f; d += 0.25f) { float g = SeasonCarol.Gain(d); Assert.LessOrEqual(g, prev); Assert.GreaterOrEqual(g, 0f); prev = g; }
            Assert.Greater(SeasonCarol.Gain(4f), 0f);
            Assert.Less(SeasonCarol.Gain(4f), 0.5f);
            Assert.LessOrEqual(SeasonCarol.Peak, 0.2f, "as quiet as the other cues");
        }

        // ---------------- the snow and the dusk ----------------

        [Test]
        public void Snow_FastHasLowerDensity_AndBothAreGentle()
        {
            int fastMax, prettyMax; float fastRate, prettyRate;
            SeasonSnow.Budget(true, out fastMax, out fastRate);
            SeasonSnow.Budget(false, out prettyMax, out prettyRate);
            Assert.Less(fastRate, prettyRate);
            Assert.Less(fastMax, prettyMax);
            Assert.LessOrEqual(prettyMax, 900, "a few hundred flakes, not a blizzard");
            Assert.Greater(fastMax, 100);
            Assert.LessOrEqual(SeasonSnow.Fall, 2f, "gentle");
        }

        [Test]
        public void Dusk_LiftIsFullThenFadesToNothing()
        {
            Assert.AreEqual(1f, SeasonDusk.Weight(0f));
            Assert.AreEqual(1f, SeasonDusk.Weight(SeasonDusk.HoldSeconds));
            Assert.AreEqual(0f, SeasonDusk.Weight(SeasonDusk.HoldSeconds + SeasonDusk.FadeSeconds), 1e-5f);
            Assert.AreEqual(0f, SeasonDusk.Weight(10000f));
            float prev = 2f;
            for (float t = 0f; t < 300f; t += 5f) { float w = SeasonDusk.Weight(t); Assert.LessOrEqual(w, prev); prev = w; }
            // the lift is gone before the night part ends (172 s after the season clock starts 0.3 into it)
            Assert.AreEqual(0f, SeasonDusk.Weight(172f), 0.5f);
            Assert.LessOrEqual(SeasonDusk.HoldSeconds + SeasonDusk.FadeSeconds, 172f);
        }
    }
}
