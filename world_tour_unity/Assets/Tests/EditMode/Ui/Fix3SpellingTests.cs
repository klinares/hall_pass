using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using WorldTour.Core.Data;
using WorldTour.Core.Maths;
using WorldTour.Game.Modes;

namespace WorldTour.Game.EditTests
{
    /// <summary>FIX3: near words are never offered together, and typing one is a gentle retry, not a miss.</summary>
    public class Fix3SpellingTests
    {
        private static List<Week> Weeks() =>
            DataFiles.LoadWeeks(File.ReadAllText(Path.Combine(Application.dataPath, "StreamingAssets", "weeks.json"))).File.weeks.ToList();

        private static T Web<T>(Func<T> f)
        {
            bool was = NearWords.On; NearWords.On = false;
            try { return f(); } finally { NearWords.On = was; }
        }

        [Test]
        public void NoDealOffersANearWord_AndOtherDealsAreUnchanged()
        {
            int deals = 0, changed = 0;
            foreach (Week week in Weeks())
            {
                List<string> words = week.words.Select(v => v.w).ToList();
                foreach (string word in words)
                    for (int seed = 1; seed <= 2000; seed++)
                        foreach (bool fanmail in new[] { false, true })
                        {
                            var a = new Rng(seed); var b = new Rng(seed);
                            Func<Rng, List<string>> deal = r => fanmail ? FanmailRules.Deal(word, words, r.Next).Options.ToList() : LyricRules.Options(word, week, r.Next);
                            List<string> now = deal(a), web = Web(() => deal(b));
                            deals++;
                            Assert.AreEqual(a.Next(), b.Next(), 0.0, "same random numbers used");
                            Assert.AreEqual(web.Count, now.Count, word + " " + seed);
                            CollectionAssert.Contains(now, word);
                            Assert.IsFalse(now.Any(o => o != word && NearWords.Together(word, o)), word + ": " + string.Join(",", now));
                            if (web.Any(o => o != word && NearWords.Together(word, o))) changed++;
                            else CollectionAssert.AreEqual(web, now, word + " " + seed);
                        }
            }
            TestContext.Out.WriteLine(deals + " deals, " + changed + " had a near word on the web rule");
            Assert.Greater(changed, 0);
        }

        private sealed class Host : ITypedHost
        {
            public int Misses; public readonly List<string> Said = new List<string>(); public bool Won;
            public bool Open { get { return true; } }
            public int Tries { get { return Misses; } }
            public int Miss() { return ++Misses; }
            public bool Win() { Won = true; return true; }
            public bool Reveal() { return true; }
            public void Say(string line, string pose) { Said.Add(line); }
            public void Next(float seconds) { }
            public string Ladder(int tries) { return "ladder " + tries; }
            public void Log(string line) { }
            public void Error(Exception e) { throw e; }
        }

        private sealed class View : ITypedView
        {
            public int Selected;
            public void Focus() { } public void SelectAll() { Selected++; } public void Lock() { } public void MarkRight() { }
            public void Wobble() { } public void ShowAnswer(string word) { }
        }

        [Test]
        public void TypingAStandIn_IsNotAMiss_AndTheWordStaysStrict()
        {
            var host = new Host(); var view = new View();
            var round = new TypedRound("illogical", host, view) { Gentle = NearWords.Retry("illogical", "Not following reason") };
            Assert.AreEqual(TypedResult.Retry, round.Submit(" Irrational "));
            Assert.AreEqual(TypedResult.Retry, round.Submit("irrational"));
            Assert.AreEqual(0, host.Misses);
            Assert.AreEqual(2, view.Selected);
            StringAssert.StartsWith("the word means: <b>", host.Said[0]);
            Assert.AreEqual(Spelling3Lines.HasLetters("illogical"), host.Said[1]);
            Assert.AreEqual(TypedResult.Wrong, round.Submit("irrationel"), "a misspelled stand-in is an ordinary try");
            Assert.AreEqual(TypedResult.Wrong, round.Submit("ilogical"));
            Assert.AreEqual(2, host.Misses);
            Assert.AreEqual(TypedResult.Right, round.Submit("illogical"));
            Assert.IsTrue(host.Won);
        }

        [Test]
        public void TheStandInListIsOneWay_AndTheSwitchTurnsItOff()
        {
            Assert.IsTrue(NearWords.Fits("illegal", "irresponsible"));
            Assert.IsFalse(NearWords.Fits("irresponsible", "illegal"));
            Assert.IsNull(NearWords.Retry("intercept", "x")("intercede"));
            Assert.IsNull(Web(() => NearWords.Retry("empire", "x")("civilization")));
        }
    }
}
