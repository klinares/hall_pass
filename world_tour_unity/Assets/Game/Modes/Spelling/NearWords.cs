using System;
using System.Collections.Generic;
using WorldTour.Core.Maths;

namespace WorldTour.Game.Modes
{
    /// <summary>
    /// FIX3: week words that can stand in for each other. A pair is never offered together as choices (lyric writer and
    /// fan mail), and typing the stand-in where the other word is wanted is not a miss: the dog says what the word means
    /// (then how many letters it has) and she types again. The stand-in is never accepted: spelling stays exact.
    /// A new week's near words are added to the two lists below.
    /// </summary>
    public static class NearWords
    {
        /// <summary>Off: the web game's deals and a plain miss.</summary>
        public static bool On = true;

        /// <summary>Never two of a pair on the buttons, whichever is the answer.</summary>
        public static readonly string[][] Pairs =
        {
            new[] { "irrational", "illogical" },
            new[] { "irrational", "irresponsible" },
            new[] { "illegal", "irresponsible" },      // "it's irresponsible to park ... in front of a fire hydrant"
            new[] { "empire", "civilization" },
            new[] { "pyramid", "monument" },
        };

        /// <summary>Typed: {the word wanted, a word that also fits its line or meaning}. One way only.</summary>
        public static readonly string[][] AlsoFits =
        {
            new[] { "irrational", "illogical" },
            new[] { "illogical", "irrational" },
            new[] { "irresponsible", "irrational" },
            new[] { "illegal", "irresponsible" },
            new[] { "empire", "civilization" },
            new[] { "civilization", "empire" },
            new[] { "pyramid", "monument" },
            new[] { "monument", "pyramid" },
        };

        /// <summary>True when the two must not be offered together.</summary>
        public static bool Together(string a, string b)
        {
            if (!On) return false;
            foreach (string[] p in Pairs)
                if ((Same(p[0], a) && Same(p[1], b)) || (Same(p[0], b) && Same(p[1], a))) return true;
            return false;
        }

        /// <summary>True when what she typed is a stand-in for the word wanted.</summary>
        public static bool Fits(string wanted, string typed)
        {
            if (!On) return false;
            foreach (string[] p in AlsoFits)
                if (Same(p[0], wanted) && Same(p[1], typed)) return true;
            return false;
        }

        /// <summary>
        /// The round's gentle retry: null for anything but a stand-in, else the dog's line. The first time it is the
        /// meaning, after that the letter count. Both are lines the game already says.
        /// </summary>
        public static Func<string, string> Retry(string word, string clue)
        {
            int said = 0;
            return typed =>
            {
                if (!Fits(word, Answers.JsTrim(typed ?? ""))) return null;
                return said++ == 0
                    ? Spelling3Lines.Means(Spelling3Lines.Esc((clue ?? "").ToLowerInvariant()))
                    : Spelling3Lines.HasLetters(word);
            };
        }

        private static bool Same(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
    }
}
