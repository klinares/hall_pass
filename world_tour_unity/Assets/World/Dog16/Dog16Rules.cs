using System;
using System.Collections.Generic;
using System.Globalization;
using WorldTour.Core.Data;
using WorldTour.Core.Maths.Gen;
using WorldTour.Core.Progress;
using WorldTour.Core.Subjects;

namespace WorldTour.World.Dog16
{
    /// <summary>DOG16A: the age divisions of the contest. Senior is off by config (<see cref="Dog16Rules.SeniorOn"/>): no item of the files maps to it.</summary>
    public enum Division { Junior, Intermediate }

    /// <summary>DOG16A: the dog bowl file (TEXT1: the real text after the advisor's 99 review; the file keeps its scratch name), read loudly: every problem is a line in <see cref="Problems"/> and a bad item is skipped.
    /// The items are the game's own <see cref="SubjectQuestion"/> (the same model as science and social studies), so the checks are <see cref="SubjectRules"/>.</summary>
    public sealed class Dog16Data
    {
        public readonly List<SubjectUnit> Units = new List<SubjectUnit>();
        public readonly List<SubjectQuestion> Items = new List<SubjectQuestion>();
        public readonly List<string> Problems = new List<string>();
        /// <summary>TEXT1 (advisor 99, point 8): the config switch dog_repro, "on" by default. Off hides the items the file marks "repro": true (the reproduction facts: health.030, .037 to .040, history.010) from every round, ring station and study card.</summary>
        public bool ReproOn = true;
        public int ReproHidden;
        public const string ReproKey = "dog_repro";

        static string S(JsonValue j) { return j != null && j.Kind == JsonKind.String ? j.String : ""; }

        public static Dog16Data Parse(string text)
        {
            var d = new Dog16Data();
            JsonValue root; StrictJsonException err;
            if (!WorldTour.Core.Data.StrictJson.TryParse(text ?? "", out root, out err) || root == null || root.Kind != JsonKind.Object) { d.Problems.Add("dog16: unreadable " + (err != null ? err.Message : "")); return d; }
            JsonValue us = root["units"], its = root["items"];
            if (us == null || us.Kind != JsonKind.Array || its == null || its.Kind != JsonKind.Array) { d.Problems.Add("dog16: no units or items"); return d; }
            var unitIds = new HashSet<string>();
            foreach (JsonValue u in us.Items) { string id = S(u["id"]); if (id.Length == 0 || !unitIds.Add(id)) { d.Problems.Add("unit skipped: '" + id + "'"); continue; } d.Units.Add(new SubjectUnit { Id = id, Name = S(u["name"]) }); }
            var seen = new HashSet<string>();
            JsonValue rp = root[ReproKey];
            if (rp != null) d.ReproOn = rp.Kind == JsonKind.Bool ? rp.BoolValue : !(rp.Kind == JsonKind.String && rp.String.Trim().ToLowerInvariant() == "off");
            foreach (JsonValue j in its.Items)
            {
                if (!d.ReproOn && j != null && j.Kind == JsonKind.Object && j["repro"] != null && j["repro"].Kind == JsonKind.Bool && j["repro"].BoolValue) { d.ReproHidden++; continue; }
                string why;
                SubjectQuestion q = Item(j, unitIds, out why);
                if (q != null && !seen.Add(q.Id)) { why = "id used twice"; q = null; }
                if (q == null) d.Problems.Add("item skipped: " + S(j["id"]) + " (" + why + ")"); else d.Items.Add(q);
            }
            return d;
        }

        static SubjectQuestion Item(JsonValue j, HashSet<string> units, out string why)
        {
            why = "";
            if (j == null || j.Kind != JsonKind.Object) { why = "not an object"; return null; }
            var q = new SubjectQuestion { Id = S(j["id"]), Subject = "dog_bowl", Unit = S(j["unit"]), Prompt = S(j["prompt"]), Explanation = S(j["explanation"]), SourceNote = S(j["source_note"]), Mistake = S(j["mistake"]) };
            if (q.Id.Length == 0) { why = "no id"; return null; }
            if (!units.Contains(q.Unit)) { why = "unknown unit"; return null; }
            JsonValue lv = j["level"]; if (lv == null || lv.Kind != JsonKind.Number || lv.Number < 0 || lv.Number > 3) { why = "level"; return null; }
            q.Level = (int)lv.Number;
            if (q.Prompt.Length == 0 || q.Explanation.Length == 0) { why = "no prompt or explanation"; return null; }
            JsonValue h = j["hints"]; if (h == null || h.Kind != JsonKind.Array || h.Count != 2 || S(h[0]).Length == 0 || S(h[1]).Length == 0) { why = "needs two hints"; return null; }
            q.Hints = new[] { S(h[0]), S(h[1]) };
            JsonValue a = j["answer"];
            switch (S(j["kind"]))
            {
                case "choice":
                    q.Kind = SubjectKind.Choice; q.Answer = S(a);
                    JsonValue w = j["wrong"];
                    if (q.Answer.Length == 0 || w == null || w.Kind != JsonKind.Array || w.Count != 3) { why = "choice needs an answer and 3 wrong"; return null; }
                    var texts = new HashSet<string> { q.Answer };
                    foreach (JsonValue x in w.Items) { string t = S(x["text"]), y = S(x["why"]); if (t.Length == 0 || y.Length == 0 || !texts.Add(t)) { why = "wrong choice needs a text, a why-not and to differ"; return null; } q.Wrong.Add(new SubjectWrong { Text = t, Why = y }); }
                    break;
                case "fill_in":
                    q.Kind = SubjectKind.FillIn;
                    if (a == null || a.Kind != JsonKind.Array || a.Count == 0) { why = "fill_in needs accepted answers"; return null; }
                    foreach (JsonValue x in a.Items) { if (S(x).Length == 0) { why = "empty accepted answer"; return null; } q.Accepted.Add(S(x)); }
                    break;
                case "match":
                    q.Kind = SubjectKind.Match;
                    if (a == null || a.Kind != JsonKind.Array || a.Count < 2 || a.Count > 5) { why = "match needs 2 to 5 pairs"; return null; }
                    var ls = new HashSet<string>(); var rs = new HashSet<string>();
                    foreach (JsonValue x in a.Items) { string l = S(x["left"]), r = S(x["right"]); if (l.Length == 0 || r.Length == 0 || !ls.Add(l) || !rs.Add(r)) { why = "pair needs distinct left and right"; return null; } q.Pairs.Add(new SubjectPair { Left = l, Right = r }); }
                    break;
                case "order":
                    q.Kind = SubjectKind.Order;
                    if (a == null || a.Kind != JsonKind.Array || a.Count < 2 || a.Count > 6) { why = "order needs 2 to 6 steps"; return null; }
                    var ss = new HashSet<string>();
                    foreach (JsonValue x in a.Items) { if (S(x).Length == 0 || !ss.Add(S(x))) { why = "step needs to differ"; return null; } q.Steps.Add(S(x)); }
                    break;
                default: why = "unknown kind"; return null;
            }
            return q;
        }

        public SubjectQuestion Find(string id) { foreach (SubjectQuestion q in Items) if (q.Id == id) return q; return null; }
    }

    /// <summary>DOG16A: the club's rules: the level map, the draw of a round, the options, the checks (SubjectRules, one per kind), the show-mix weight.</summary>
    public static class Dog16Rules
    {
        public const int RoundSize = 10, SeenCap = 120, ForRibbon = 7, BuzzSeconds = 20;
        /// <summary>Senior has its own questions in the contest; the game leaves it off (config), so no item maps to it.</summary>
        public static bool SeniorOn = false;
        public const string Mixed = "mixed";

        /// <summary>Junior easy = level 0, Junior moderate and difficult = level 1, Intermediate = levels 2 and 3.</summary>
        public static bool InDivision(int level, Division d) { return d == Division.Junior ? level == 0 || level == 1 : level == 2 || level == 3; }
        public static Division DivisionOf(int level) { return level <= 1 ? Division.Junior : Division.Intermediate; }
        public static int[] LevelsOf(Division d) { return d == Division.Junior ? new[] { 0, 1 } : new[] { 2, 3 }; }

        static List<T> Shuffle<T>(IEnumerable<T> xs, Random r)
        {
            var a = new List<T>(xs);
            for (int i = a.Count - 1; i > 0; i--) { int k = r.Next(i + 1); T t = a[i]; a[i] = a[k]; a[k] = t; }
            return a;
        }

        /// <summary>A round: <see cref="RoundSize"/> items of the division, from one unit ("mixed" or "" = every unit), the ones she has not seen first, easy to hard; a small unit is topped up from the division's other units.</summary>
        public static List<SubjectQuestion> Draw(IList<SubjectQuestion> pool, Division div, string unit, int seed, ICollection<string> seen, int n = RoundSize)
        {
            var rnd = new Random(seed);
            bool all = string.IsNullOrEmpty(unit) || unit == Mixed;
            var mine = new List<SubjectQuestion>(); var rest = new List<SubjectQuestion>();
            foreach (SubjectQuestion q in pool) { if (!InDivision(q.Level, div)) continue; if (all || q.Unit == unit) mine.Add(q); else rest.Add(q); }
            var round = new List<SubjectQuestion>();
            foreach (var group in new[] { mine, rest })
            {
                var fresh = new List<SubjectQuestion>(); var old = new List<SubjectQuestion>();
                foreach (SubjectQuestion q in Shuffle(group, rnd)) (seen != null && seen.Contains(q.Id) ? old : fresh).Add(q);
                foreach (SubjectQuestion q in fresh) if (round.Count < n) round.Add(q);
                foreach (SubjectQuestion q in old) if (round.Count < n) round.Add(q);
            }
            var byLevel = new List<SubjectQuestion>(round); var idx = new Dictionary<SubjectQuestion, int>(); for (int i = 0; i < round.Count; i++) idx[round[i]] = i;
            byLevel.Sort((x, y) => x.Level != y.Level ? x.Level.CompareTo(y.Level) : idx[x].CompareTo(idx[y]));
            return byLevel;
        }

        /// <summary>The four choices of a choice item, in a shuffled order that does not depend on the order in the file.</summary>
        public static List<string> Options(SubjectQuestion q, int seed)
        {
            var l = new List<string> { q.Answer }; foreach (SubjectWrong w in q.Wrong) l.Add(w.Text);
            return Shuffle(l, new Random(seed));
        }

        // the checks: the game's own SubjectRules, one per kind
        public static bool CheckChoice(SubjectQuestion q, string picked) { return q != null && q.Kind == SubjectKind.Choice && picked == q.Answer; }
        public static bool CheckFill(SubjectQuestion q, string typed) { return SubjectRules.FillRight(q, typed); }
        public static bool CheckOrder(SubjectQuestion q, IList<string> order) { return SubjectRules.OrderRight(q, order); }
        public static bool CheckMatch(SubjectQuestion q, IDictionary<string, string> pairs) { return SubjectRules.MatchRight(q, pairs); }
        public static string WhyNot(SubjectQuestion q, string picked) { return SubjectRules.WhyFor(q, picked); }

        /// <summary>The weight of the dog bowl in the show mix, from a subjects_config text: SHOW_MIX.dog, default 15, 0 to 50. Not read by the live game: the live SubjectsConfig does not know the key.</summary>
        public static int DogWeight(string configText)
        {
            JsonValue root; StrictJsonException err;
            if (string.IsNullOrEmpty(configText) || !WorldTour.Core.Data.StrictJson.TryParse(configText, out root, out err) || root == null || root.Kind != JsonKind.Object) return 15;
            JsonValue mix = root["SHOW_MIX"]; JsonValue d = mix != null && mix.Kind == JsonKind.Object ? mix["dog"] : null;
            if (d == null || d.Kind != JsonKind.Number) return 15;
            return (int)Math.Max(0, Math.Min(50, d.Number));
        }

        /// <summary>For the parent: one line of progress.</summary>
        public static string ProgressLine(Dog16State s)
        {
            return "dog bowl: " + s.Rounds + " practice rounds, " + s.Buzzers + " buzzer rounds, " + s.Answers + " answers, " + s.FirstTry + " first try, " + s.Hinted + " with a hint, " + s.Missed + " missed, " + s.Ribbons + " ribbons, " + s.Met.Count + " dogs met, " + s.RingRibbons.Count + " ring ribbons";
        }
    }

    /// <summary>DOG16A: what the club remembers, under ONE key of the save (<c>dog16</c> in SaveBlob.Extra, the rest20 and dogs125 pattern). Empty = no key, so an old save round-trips byte for byte.</summary>
    public sealed class Dog16State
    {
        public int Rounds, Buzzers, Answers, FirstTry, Hinted, Missed, Ribbons;
        public bool TimerOn, Intermediate;
        /// <summary>DOG16B: the dogs she has met (ids from dogs125.json; Bellatrix is always in the book and never listed), the ring ribbons she has earned (<see cref="Dog16Ring.RibbonIds"/>), walks and runs counted, the best agility time in tenths of a second (0 = none), and whether the home rosette was given.</summary>
        public List<string> Met = new List<string>(), RingRibbons = new List<string>();
        public int RingWalks, AgilityRuns, BestAgility; public bool Rosette;
        public List<string> Seen = new List<string>();
        public Dictionary<string, int[]> Units = new Dictionary<string, int[]>();   // unit -> answers, first try
        public bool IsEmpty { get { return Rounds == 0 && Buzzers == 0 && Answers == 0 && Ribbons == 0 && !TimerOn && !Intermediate && Seen.Count == 0 && Units.Count == 0 && Met.Count == 0 && RingRibbons.Count == 0 && RingWalks == 0 && AgilityRuns == 0 && BestAgility == 0 && !Rosette; } }

        public void Record(string id, string unit, int result)   // 0 first try, 1 hinted, 2 missed
        {
            Answers++; if (result == 0) FirstTry++; else if (result == 1) Hinted++; else Missed++;
            int[] u; if (!Units.TryGetValue(unit, out u)) Units[unit] = u = new int[2];
            u[0]++; if (result == 0) u[1]++;
            Seen.Remove(id); Seen.Add(id); if (Seen.Count > Dog16Rules.SeenCap) Seen.RemoveRange(0, Seen.Count - Dog16Rules.SeenCap);
        }
    }

    public static class Dog16Save
    {
        public const string SaveKey = "dog16";
        static int Num(JsonValue j) { return j != null && j.Kind == JsonKind.Number ? (int)Math.Max(0, Math.Min(1000000, j.Number)) : 0; }

        public static Dog16State Read(SaveBlob blob)
        {
            var s = new Dog16State();
            JsonValue v = blob != null && blob.Extra != null && blob.Extra.Kind == JsonKind.Object ? blob.Extra[SaveKey] : null;
            if (v == null || v.Kind != JsonKind.Object) return s;
            s.Rounds = Num(v["rounds"]); s.Buzzers = Num(v["buzz"]); s.Answers = Num(v["ans"]); s.FirstTry = Num(v["first"]); s.Hinted = Num(v["hint"]); s.Missed = Num(v["miss"]); s.Ribbons = Num(v["ribbons"]);
            s.TimerOn = Num(v["timer"]) > 0; s.Intermediate = Num(v["inter"]) > 0;
            JsonValue sn = v["seen"]; if (sn != null && sn.Kind == JsonKind.Array) foreach (JsonValue x in sn.Items) if (x != null && x.Kind == JsonKind.String && x.String.Length > 0 && s.Seen.Count < Dog16Rules.SeenCap) s.Seen.Add(x.String);
            JsonValue mt = v["met"]; if (mt != null && mt.Kind == JsonKind.Array) foreach (JsonValue x in mt.Items) if (x != null && x.Kind == JsonKind.String && x.String.Length > 0 && !s.Met.Contains(x.String) && s.Met.Count < Dog16Breeds.MetCap) s.Met.Add(x.String);
            JsonValue rr = v["rr"]; if (rr != null && rr.Kind == JsonKind.Array) foreach (JsonValue x in rr.Items) if (x != null && x.Kind == JsonKind.String && Array.IndexOf(Dog16Ring.RibbonIds, x.String) >= 0 && !s.RingRibbons.Contains(x.String)) s.RingRibbons.Add(x.String);
            s.RingWalks = Num(v["rw"]); s.AgilityRuns = Num(v["ag"]); s.BestAgility = Num(v["agbest"]); s.Rosette = Num(v["ros"]) > 0;
            JsonValue us = v["units"]; if (us != null && us.Kind == JsonKind.Object) foreach (string k in us.Keys) { JsonValue p = us[k]; if (p != null && p.Kind == JsonKind.Array && p.Count == 2) s.Units[k] = new[] { Num(p[0]), Num(p[1]) }; }
            return s;
        }

        public static void Write(SaveBlob blob, Dog16State st)
        {
            if (blob == null || st == null) return;
            if (st.IsEmpty)
            {
                if (blob.Extra != null && blob.Extra.Kind == JsonKind.Object && blob.Extra[SaveKey] != null)
                {
                    JsonValue rest = JsonValue.Obj();
                    foreach (string k in blob.Extra.Keys) if (k != SaveKey) rest.Set(k, blob.Extra[k]);
                    blob.Extra = rest;
                }
                return;
            }
            if (blob.Extra == null || blob.Extra.Kind != JsonKind.Object) blob.Extra = JsonValue.Obj();
            JsonValue o = JsonValue.Obj();
            o.Set("v", JsonValue.Num(1)); o.Set("rounds", JsonValue.Num(st.Rounds)); o.Set("buzz", JsonValue.Num(st.Buzzers)); o.Set("ans", JsonValue.Num(st.Answers)); o.Set("first", JsonValue.Num(st.FirstTry));
            o.Set("hint", JsonValue.Num(st.Hinted)); o.Set("miss", JsonValue.Num(st.Missed)); o.Set("ribbons", JsonValue.Num(st.Ribbons));
            if (st.TimerOn) o.Set("timer", JsonValue.Num(1));
            if (st.Intermediate) o.Set("inter", JsonValue.Num(1));
            if (st.Met.Count > 0) { var ml = new List<JsonValue>(); foreach (string x in st.Met) ml.Add(JsonValue.Str(x)); o.Set("met", JsonValue.Arr(ml)); }
            if (st.RingRibbons.Count > 0) { var rl = new List<JsonValue>(); foreach (string x in st.RingRibbons) rl.Add(JsonValue.Str(x)); o.Set("rr", JsonValue.Arr(rl)); }
            if (st.RingWalks > 0) o.Set("rw", JsonValue.Num(st.RingWalks));
            if (st.AgilityRuns > 0) o.Set("ag", JsonValue.Num(st.AgilityRuns));
            if (st.BestAgility > 0) o.Set("agbest", JsonValue.Num(st.BestAgility));
            if (st.Rosette) o.Set("ros", JsonValue.Num(1));
            if (st.Seen.Count > 0) { var items = new List<JsonValue>(); foreach (string x in st.Seen) items.Add(JsonValue.Str(x)); o.Set("seen", JsonValue.Arr(items)); }
            if (st.Units.Count > 0) { JsonValue u = JsonValue.Obj(); var ks = new List<string>(st.Units.Keys); ks.Sort(StringComparer.Ordinal); foreach (string k in ks) u.Set(k, JsonValue.Arr(JsonValue.Num(st.Units[k][0]), JsonValue.Num(st.Units[k][1]))); o.Set("units", u); }
            blob.Extra.Set(SaveKey, o);
        }
    }
}
