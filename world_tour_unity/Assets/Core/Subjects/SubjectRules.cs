using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using WorldTour.Core.Progress;
using WorldTour.Core.Shows;

namespace WorldTour.Core.Subjects
{
    /// <summary>
    /// Phase 11B: how a science or social studies answer is judged, and the level rules. Pure: the Game layer draws the panel and calls these.
    /// Scoring by kind: choice = the right choice; true_false_reason = the right value AND the right reason (one without the other is a miss);
    /// order = every step in place; match = every pair right; fill_in = one of the accepted answers, ignoring case, spaces and hyphens.
    /// Levels: one record per unit of each subject in the save's skills ("sci:matter", "ss:economics"), levels 0 to 3 (subjects_config.json LEVELS),
    /// up after LEVEL_UP_AFTER right in a row (4), down after LEVEL_DOWN_AFTER misses in a row (2), with the engine's LevelRules (as math).
    /// A save without such a key is a fresh unit at the start level, so an old save loads unchanged.
    /// </summary>
    public static class SubjectRules
    {
        /// <summary>Wrong tries before the answer is shown: a typed answer gets three (as a math answer), a picked one two (four choices, so a third try would be a guess).</summary>
        public const int PickTries = 2, TypedTries = 3;
        /// <summary>Questions in one round at the lab or the library.</summary>
        public const int RoundLength = 5;

        public static int TriesFor(SubjectKind kind) { return kind == SubjectKind.FillIn ? TypedTries : PickTries; }

        /// <summary>The save's skill key for a unit: "sci:matter", "ss:constitution".</summary>
        public static string SkillKey(string subject, string unit) { return SubjectFiles.PrefixFor(subject) + ":" + unit; }

        /// <summary>The level rules for a subject: floor 0, the config's cap and start, up and down after the config's runs.</summary>
        public static LevelPolicy Policy(SubjectsConfig c, string subject)
        {
            c = c ?? SubjectsConfig.Defaults();
            SubjectLevels l = c.LevelsFor(subject);
            return new LevelPolicy(SubjectsConfig.LowestLevel, Clamp(l.MaxLevel), Clamp(l.StartLevel), c.LevelUpAfter, c.LevelDownAfter);
        }

        static int Clamp(int level) { return Math.Max(SubjectsConfig.LowestLevel, Math.Min(SubjectsConfig.HighestLevel, level)); }

        /// <summary>The level a unit is played at now (no record = the start level), without creating a record.</summary>
        public static int LevelOf(SaveBlob s, string subject, string unit, LevelPolicy policy)
        {
            return ProgressRules.PlayedLevel(s, SkillKey(subject, unit), policy);
        }

        // ---------- judging ----------

        public static bool ChoiceRight(SubjectQuestion q, string picked)
        {
            return q != null && q.Kind == SubjectKind.Choice && picked != null && picked == q.Answer;
        }

        /// <summary>Scores only when both the value and the reason are right.</summary>
        public static bool TrueFalseRight(SubjectQuestion q, bool value, string reason)
        {
            return q != null && q.Kind == SubjectKind.TrueFalseReason && value == q.Value && reason != null && reason == q.Reason;
        }

        public static bool OrderRight(SubjectQuestion q, IList<string> order)
        {
            if (q == null || q.Kind != SubjectKind.Order || order == null || order.Count != q.Steps.Count) return false;
            for (int i = 0; i < order.Count; i++) if (order[i] != q.Steps[i]) return false;
            return true;
        }

        /// <summary>Every left side matched to its own right side.</summary>
        public static bool MatchRight(SubjectQuestion q, IDictionary<string, string> pairs)
        {
            if (q == null || q.Kind != SubjectKind.Match || pairs == null || pairs.Count != q.Pairs.Count) return false;
            foreach (SubjectPair p in q.Pairs)
            {
                string r;
                if (!pairs.TryGetValue(p.Left, out r) || r != p.Right) return false;
            }
            return true;
        }

        /// <summary>How many pairs are right (for the line after a wrong try).</summary>
        public static int MatchCount(SubjectQuestion q, IDictionary<string, string> pairs)
        {
            int n = 0;
            if (q == null || pairs == null) return 0;
            foreach (SubjectPair p in q.Pairs) { string r; if (pairs.TryGetValue(p.Left, out r) && r == p.Right) n++; }
            return n;
        }

        public static bool FillRight(SubjectQuestion q, string typed)
        {
            if (q == null || q.Kind != SubjectKind.FillIn) return false;
            string t = Normalize(typed);
            if (t.Length == 0) return false;
            foreach (string a in q.Accepted) if (Normalize(a) == t) return true;
            return TypedForms.Accepts(q, t);   // FIX3
        }

        /// <summary>
        /// After a right fill_in answer that is not the first (correct) accepted answer, a listed misspelling for example: "spelled: freezing".
        /// Null when she typed the first accepted answer (ignoring case, spaces and hyphens) or the answer is not right.
        /// </summary>
        public static string SpelledLine(SubjectQuestion q, string typed)
        {
            if (!FillRight(q, typed) || q.Accepted.Count == 0) return null;
            if (TypedForms.IsRight(q, Normalize(typed))) return null;   // FIX3: right as written, not a spelling slip
            return Normalize(typed) == Normalize(q.Accepted[0]) ? null : "spelled: " + q.Accepted[0];
        }

        /// <summary>A typed answer as it is compared: lowercase, with spaces, hyphens, curly quotes and a final period taken out ("Twenty-Four." = "twentyfour").</summary>
        public static string Normalize(string s)
        {
            if (s == null) return "";
            var sb = new StringBuilder(s.Length);
            foreach (char c0 in s)
            {
                char c = c0 == '\u2019' || c0 == '\u2018' ? '\'' : c0;
                if (char.IsWhiteSpace(c) || c == '-' || c == '\u2013' || c == '\u2014' || c == '\u00a0' || c == '\u200b') continue;
                sb.Append(char.ToLowerInvariant(c));
            }
            string t = sb.ToString();
            while (t.EndsWith(".", StringComparison.Ordinal)) t = t.Substring(0, t.Length - 1);
            return t;
        }

        /// <summary>The "why that is not it" line for a wrong choice or wrong reason (null when the text is not one of the wrong ones).</summary>
        public static string WhyFor(SubjectQuestion q, string picked)
        {
            if (q == null || picked == null) return null;
            foreach (SubjectWrong w in q.Wrong) if (w.Text == picked) return w.Why;
            return null;
        }

        /// <summary>The right answer in words, for the reveal: "gas", "true: air takes up space ...", the steps joined with arrows, the pairs.</summary>
        public static string AnswerText(SubjectQuestion q)
        {
            if (q == null) return "";
            switch (q.Kind)
            {
                case SubjectKind.Choice: return q.Answer;
                case SubjectKind.TrueFalseReason: return (q.Value ? "true" : "false") + ": " + q.Reason;
                case SubjectKind.Order: return string.Join(" > ", q.Steps);
                case SubjectKind.Match:
                    var parts = new List<string>();
                    foreach (SubjectPair p in q.Pairs) parts.Add(p.Left + " = " + p.Right);
                    return string.Join("; ", parts);
                case SubjectKind.FillIn: return q.Accepted.Count > 0 ? q.Accepted[0] : "";
                default: return "";
            }
        }

        /// <summary>The kind as written in the files ("true_false_reason").</summary>
        public static string KindName(SubjectKind k) { return SubjectFiles.Kinds[(int)k]; }

        /// <summary>"science" or "social studies".</summary>
        public static string SubjectName(string subject) { return subject == SubjectFiles.Science ? "science" : "social studies"; }

        /// <summary>A shuffle with the show's random source (Fisher-Yates from the end).</summary>
        public static List<T> Shuffle<T>(IEnumerable<T> xs, Func<double> random)
        {
            var a = new List<T>(xs);
            for (int i = a.Count - 1; i > 0; i--)
            {
                int j = (int)Math.Floor(random() * (i + 1));
                if (j > i) j = i;
                T t = a[i]; a[i] = a[j]; a[j] = t;
            }
            return a;
        }

        /// <summary>A shuffle that never leaves the list in its original order when it has 2 or more different entries (so an order item never starts solved).</summary>
        public static List<string> ShuffleNotSame(IList<string> xs, Func<double> random)
        {
            List<string> a = Shuffle(xs, random);
            if (a.Count < 2) return a;
            bool same = true;
            for (int i = 0; i < a.Count; i++) if (a[i] != xs[i]) { same = false; break; }
            if (same) { string t = a[0]; a.RemoveAt(0); a.Add(t); }
            return a;
        }

        public static string Num(int n) { return n.ToString(CultureInfo.InvariantCulture); }
    }
}
