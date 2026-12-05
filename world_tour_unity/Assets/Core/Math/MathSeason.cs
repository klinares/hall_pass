using System;
using System.Collections.Generic;
using System.Globalization;
using WorldTour.Core.Data;
using WorldTour.Core.Maths.Gen;
using WorldTour.Core.Shows;
using WorldTour.Core.Subjects;

namespace WorldTour.Core.Maths
{
    /// <summary>
    /// 12X.3: one fixed seasonal math question from math_season.json, in the same shape a generator gives (a skill, a level, a prompt with the
    /// generators' [[n/d]] markup, a typed answer, three hint steps). <see cref="ToProblem"/> makes the <see cref="Problem"/> a show plays.
    /// </summary>
    public sealed class SeasonMathItem
    {
        public string Id;
        public string Skill;
        public int Level;
        public string Label;
        public string Prompt;
        public Answer Answer;
        public List<string> Steps = new List<string>();

        public Problem ToProblem(long seed)
        {
            return new Problem
            {
                Skill = Skill, Level = Level, Kind = MathSeasonFile.ProblemKind, Seed = seed,
                Params = JsonValue.Obj().Set("id", Id),
                Prompt = Prompt, Label = Label, Answer = Answer, Simplest = false, Choices = null,
                Traps = new List<Trap>(), Steps = new List<string>(Steps)
            };
        }

        public override string ToString() { return Id; }
    }

    /// <summary>What reading math_season.json gave. <see cref="Items"/> is never null (empty when the file is missing or refused).</summary>
    public sealed class MathSeasonLoad
    {
        public List<SeasonMathItem> Items = new List<SeasonMathItem>();
        public List<Finding> Findings = new List<Finding>();
        public List<string> SkippedIds = new List<string>();
    }

    /// <summary>
    /// 12X.3: the seasonal math route. The math in a show is generated in code, one skill per show (merch table: dec, beat maker: frac, ticket sales: md,
    /// stage designer: xy, pack the truck: vol, tour budget: ops, soundcheck: flu, snack table: fm), so the data-only route is a file of fixed questions
    /// that say which skill's show they belong to. While the season is on, about one in five of a math show's fresh songs is swapped for one of them
    /// (<see cref="Mix"/>, the same rule as <see cref="LearnSeason"/>), at her level for that skill or one level away. They are typed answers on the shared
    /// keypad (SeasonMathMode). A missed one is not saved to the review queue (<see cref="WorldTour.Core.Progress.Review.Record"/>), so a seasonal question
    /// never turns up after the season, and with the season off nothing here is ever dealt.
    /// </summary>
    public static class MathSeasonFile
    {
        public const string FileName = "math_season.json";
        /// <summary>The <see cref="Problem.Kind"/> of a seasonal problem.</summary>
        public const string ProblemKind = "xmas";
        public const string SeasonChristmas = "christmas";
        public const int PromptMax = 200, LabelMax = 40, StepMax = 200;
        static readonly string[] Skills = { "dec", "md", "frac", "xy", "vol", "ops", "flu", "fm" };
        static readonly string[] ItemFields = { "id", "season", "skill", "level", "label", "prompt", "answer", "steps" };
        static readonly string[] AnswerTypes = { "int", "money", "fraction", "decimal" };

        public static MathSeasonLoad Load(string text)
        {
            var load = new MathSeasonLoad();
            var f = load.Findings;
            if (text == null) { f.Add(Err(0, "the file is missing; the game asks no seasonal math")); return load; }
            JsonValue root;
            if (!StrictJson.TryParse(text, out root, out StrictJsonException perr)) { f.Add(new Finding(Severity.Error, FileName, perr.Line, perr.Column, perr.Reason)); return load; }
            if (root.Kind != JsonKind.Object) { f.Add(Err(root.Line, "the file should be a { } block holding \"items\"")); return load; }
            foreach (string k in root.Keys) if (k != "items") f.Add(Err(root.Line, "the top level: \"" + k + "\" is not a field the game knows (fields here: items)"));
            JsonValue list = root["items"];
            if (list == null || list.Kind != JsonKind.Array) { f.Add(Err(root.Line, "the top level: \"items\" should be a list in [ ]")); return load; }
            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < list.Count; i++)
            {
                int before = Errors(f);
                string id;
                SeasonMathItem it = ReadItem(f, list[i], i, seen, out id);
                if (Errors(f) > before || it == null) load.SkippedIds.Add(id ?? "#" + (i + 1));
                else load.Items.Add(it);
            }
            return load;
        }

        static SeasonMathItem ReadItem(List<Finding> f, JsonValue p, int i, HashSet<string> seen, out string id)
        {
            id = null;
            string at = "item #" + (i + 1);
            if (p.Kind != JsonKind.Object) { f.Add(Err(p.Line, at + " should be a { } block")); return null; }
            JsonValue idV = p["id"];
            if (idV != null && idV.Kind == JsonKind.String && idV.String.Length > 0) { id = idV.String; at = "item " + id; }
            foreach (string k in p.Keys) if (Array.IndexOf(ItemFields, k) < 0) f.Add(Err(p.Line, at + ": \"" + k + "\" is not a field the game knows (fields here: " + string.Join(", ", ItemFields) + ")"));
            var it = new SeasonMathItem { Id = id };
            if (id == null) f.Add(Err(p.Line, at + ": \"id\" is missing or not text"));
            else
            {
                if (!IdOk(id)) f.Add(Err(idV.Line, at + ": the id should look like math.xmas.001"));
                if (!seen.Add(id)) f.Add(Err(idV.Line, at + ": this id is already used; every item needs its own id"));
            }
            JsonValue sv = p["season"];
            if (sv == null || sv.Kind != JsonKind.String || sv.String != SeasonChristmas) f.Add(Err(p.Line, at + ": \"season\" should be \"" + SeasonChristmas + "\""));
            string skill = Str(f, p, at, "skill");
            if (skill != null && Array.IndexOf(Skills, skill) < 0) { f.Add(Err(p.Line, at + ": the skill \"" + skill + "\" is not one the game knows (skills: " + string.Join(", ", Skills) + ")")); skill = null; }
            it.Skill = skill;
            JsonValue lv = p["level"];
            if (lv == null || lv.Kind != JsonKind.Number || !lv.IsWholeNumberToken || lv.Number < 0 || lv.Number > 3) f.Add(Err(p.Line, at + ": \"level\" should be a whole number from 0 to 3"));
            else it.Level = (int)lv.Number;
            it.Prompt = Str(f, p, at, "prompt");
            if (it.Prompt != null && it.Prompt.Length > PromptMax) f.Add(Err(p.Line, at + ": the prompt is " + it.Prompt.Length + " characters; keep it to " + PromptMax));
            it.Label = Str(f, p, at, "label");
            if (it.Label != null && it.Label.Length > LabelMax) f.Add(Err(p.Line, at + ": the label is " + it.Label.Length + " characters; keep it to " + LabelMax));
            it.Answer = ReadAnswer(f, p, at);
            JsonValue st = p["steps"];
            if (st == null || st.Kind != JsonKind.Array || st.Count != 3) f.Add(Err(p.Line, at + ": \"steps\" needs exactly 3 hint steps (a nudge, a partial step, the worked solution)"));
            else
                for (int n = 0; n < 3; n++)
                {
                    if (st[n].Kind != JsonKind.String || st[n].String.Trim().Length == 0) { f.Add(Err(st[n].Line, at + ": hint step " + (n + 1) + " should be text")); continue; }
                    if (st[n].String.Length > StepMax) f.Add(Err(st[n].Line, at + ": hint step " + (n + 1) + " is " + st[n].String.Length + " characters; keep it to " + StepMax));
                    it.Steps.Add(st[n].String);
                }
            return it;
        }

        static Answer ReadAnswer(List<Finding> f, JsonValue p, string at)
        {
            JsonValue a = p["answer"];
            if (a == null || a.Kind != JsonKind.Object) { f.Add(Err(p.Line, at + ": \"answer\" should be a { } block with \"type\" and \"value\"")); return null; }
            JsonValue t = a["type"], v = a["value"];
            if (t == null || t.Kind != JsonKind.String || Array.IndexOf(AnswerTypes, t.String) < 0) { f.Add(Err(a.Line, at + ": the answer's \"type\" should be one of " + string.Join(", ", AnswerTypes))); return null; }
            if (v == null) { f.Add(Err(a.Line, at + ": the answer's \"value\" is missing")); return null; }
            if (t.String == "int" || t.String == "money")
            {
                if (v.Kind != JsonKind.Number || !v.IsWholeNumberToken || v.Number < 0 || v.Number > 999999999) { f.Add(Err(v.Line, at + ": a " + t.String + " answer's value should be a whole number" + (t.String == "money" ? " of cents" : ""))); return null; }
                return t.String == "int" ? Answer.Int((long)v.Number) : Answer.Money((long)v.Number);
            }
            Rational r;
            if (v.Kind != JsonKind.String || !TryFraction(v.String, out r)) { f.Add(Err(v.Line, at + ": a " + t.String + " answer's value should be text like \"3/2\" or \"4\"")); return null; }
            return t.String == "fraction" ? Answer.Fraction(r) : Answer.Decimal(r);
        }

        static bool TryFraction(string s, out Rational r)
        {
            r = Rational.Zero;
            if (s == null) return false;
            string[] parts = s.Split('/');
            long n, d = 1;
            if (parts.Length < 1 || parts.Length > 2) return false;
            if (!long.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out n)) return false;
            if (parts.Length == 2 && (!long.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out d) || d == 0)) return false;
            r = Rational.R(n, d);
            return true;
        }

        static bool IdOk(string id)
        {
            const string head = "math.xmas.";
            if (!id.StartsWith(head, StringComparison.Ordinal) || id.Length != head.Length + 3) return false;
            for (int i = head.Length; i < id.Length; i++) if (id[i] < '0' || id[i] > '9') return false;
            return true;
        }

        static string Str(List<Finding> f, JsonValue p, string at, string key)
        {
            JsonValue v = p[key];
            if (v == null || v.Kind != JsonKind.String || v.String.Trim().Length == 0) { f.Add(Err(p.Line, at + ": \"" + key + "\" should be text")); return null; }
            return v.String;
        }

        static int Errors(List<Finding> f) { int n = 0; foreach (Finding x in f) if (x.Severity == Severity.Error) n++; return n; }
        static Finding Err(int line, string msg) { return new Finding(Severity.Error, FileName, line, 0, msg); }

        // ---------- dealing ----------

        /// <summary>The seasonal item for this skill nearest to <paramref name="level"/> (never more than one level away; none otherwise), not in <paramref name="used"/> until all are used.</summary>
        public static SeasonMathItem Pick(IList<SeasonMathItem> items, string skill, int level, HashSet<string> used, Func<double> random)
        {
            if (items == null) return null;
            var mine = new List<SeasonMathItem>();
            foreach (SeasonMathItem i in items) if (i.Skill == skill && Math.Abs(i.Level - level) <= 1) mine.Add(i);
            if (mine.Count == 0) return null;
            var fresh = mine.FindAll(i => used == null || !used.Contains(i.Id));
            if (fresh.Count == 0) { if (used != null) foreach (SeasonMathItem i in mine) used.Remove(i.Id); fresh = mine; }
            int best = int.MaxValue;
            foreach (SeasonMathItem i in fresh) best = Math.Min(best, Math.Abs(i.Level - level));
            var pool = fresh.FindAll(i => Math.Abs(i.Level - level) == best);
            SeasonMathItem pick = pool[Math.Max(0, Math.Min(pool.Count - 1, (int)Math.Floor(random() * pool.Count)))];
            if (used != null) used.Add(pick.Id);
            return pick;
        }

        /// <summary>
        /// Swaps about one in five of a math show's fresh songs (not the first, which stays the show's own; not a saved review problem) for seasonal questions of
        /// <paramref name="skill"/> at her <paramref name="level"/>. <paramref name="force"/> (the test hook) swaps every one that can be. Returns how many were swapped.
        /// </summary>
        public static int Mix(List<ShowItem> songs, IList<SeasonMathItem> items, string skill, int level, HashSet<string> used, Func<double> random, bool force = false)
        {
            if (songs == null || items == null || items.Count == 0) return 0;
            var slots = new List<int>();
            for (int i = 1; i < songs.Count; i++)
            {
                var m = songs[i] as MathItem;
                if (m != null && m.Prob == null && !m.Level.HasValue) slots.Add(i);
            }
            if (slots.Count == 0) return 0;
            HashSet<int> chosen = force ? null : LearnSeason.Pick(slots.Count, random);
            int n = 0;
            for (int s = 0; s < slots.Count; s++)
            {
                if (!force && !chosen.Contains(s)) continue;
                var old = (MathItem)songs[slots[s]];
                SeasonMathItem pick = Pick(items, skill, level, used, random);
                if (pick == null) continue;
                songs[slots[s]] = new MathItem(skill, pick.Level, old.Seed, pick.ToProblem(old.Seed));
                n++;
            }
            return n;
        }

        /// <summary>A seasonal problem (a show item's problem of this kind).</summary>
        public static bool IsSeasonal(Problem p) { return p != null && p.Kind == ProblemKind; }
    }
}
