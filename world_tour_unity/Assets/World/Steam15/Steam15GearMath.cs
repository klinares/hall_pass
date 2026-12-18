using System;
using System.Collections.Generic;
using System.Globalization;
using WorldTour.Core.Data;
using WorldTour.Core.Maths;
using WorldTour.Core.Maths.Gen;

namespace WorldTour.World.Steam15
{
    /// <summary>STEAM15L: one Gear Works question as the data file has it. text, hint1 and hint2 are [bracket] placeholders until the adviser has read CONTENT_15 part 2; the answer is NOT trusted from the file: <see cref="Steam15GearMath.Compute"/> recomputes it from calc and the data is refused when they differ.</summary>
    public sealed class GearQuestion
    {
        public string id = "", kind = "", text = "", hint1 = "", hint2 = "", skill = "fm", answerType = "num", answerValue = "";
        public int level;
        public JsonValue calc;
        public List<string> choices = new List<string>();
    }

    /// <summary>STEAM15L: the data of steam15_gear.json, read loudly: every problem is a line in <see cref="Problems"/> and a bad question is skipped, never thrown on (the cafe's rule).</summary>
    public sealed class Steam15GearData
    {
        public int RoundJobs = 6, RoundsPerDay = 3, FirstTryCoins = 2, HintedCoins = 1, DayCoinCap = 50;
        public readonly Dictionary<string, string> Ui = new Dictionary<string, string>();
        public readonly Dictionary<string, string> Words = new Dictionary<string, string>();
        public readonly List<GearQuestion> Questions = new List<GearQuestion>();
        public readonly List<string> Problems = new List<string>();

        /// <summary>A screen line of the data; when the key is missing the key itself in brackets (a visible placeholder, never an empty card).</summary>
        public string U(string key) { string v; return Ui.TryGetValue(key, out v) && v.Length > 0 ? v : "[" + key.Replace('_', ' ') + "]"; }
        public string U(string key, params object[] args) { try { return string.Format(CultureInfo.InvariantCulture, U(key), args); } catch (FormatException) { return U(key); } }
        public string Word(string key) { string v; return Words.TryGetValue(key, out v) && v.Length > 0 ? v : "[" + key + "]"; }

        /// <summary>The text a choice button shows: a word for a word answer, the number as written otherwise.</summary>
        public string Label(GearQuestion q, string choice) { return q.answerType == "word" ? Word(choice) : choice; }

        static string S(JsonValue v) { return v != null && v.Kind == JsonKind.String ? v.String : ""; }
        static int I(JsonValue v, int d) { return v != null && v.Kind == JsonKind.Number ? (int)v.Number : d; }

        public static Steam15GearData Parse(string text)
        {
            var d = new Steam15GearData();
            JsonValue root; StrictJsonException err;
            if (!StrictJson.TryParse(text ?? "", out root, out err) || root == null || root.Kind != JsonKind.Object) { d.Problems.Add("gear: unreadable " + (err != null ? err.Message : "")); return d; }
            JsonValue r = root["rules"];
            if (r != null)
            {
                d.RoundJobs = I(r["round_jobs"], 6); d.RoundsPerDay = I(r["rounds_per_day_for_coins"], 3); d.FirstTryCoins = I(r["first_try_coins"], 2); d.HintedCoins = I(r["hinted_coins"], 1); d.DayCoinCap = I(r["day_coin_cap"], 90);
            }
            JsonValue ui = root["ui"]; if (ui != null && ui.Kind == JsonKind.Object) foreach (string k in ui.Keys) d.Ui[k] = S(ui[k]);
            JsonValue w = root["words"]; if (w != null && w.Kind == JsonKind.Object) foreach (string k in w.Keys) d.Words[k] = S(w[k]);
            JsonValue qs = root["questions"];
            if (qs == null || qs.Kind != JsonKind.Array) { d.Problems.Add("gear: no questions"); return d; }
            var seen = new HashSet<string>();
            foreach (JsonValue j in qs.Items)
            {
                var q = new GearQuestion { id = S(j["id"]), kind = S(j["kind"]), text = S(j["text"]), hint1 = S(j["hint1"]), hint2 = S(j["hint2"]), skill = S(j["skill"]).Length > 0 ? S(j["skill"]) : "fm", level = I(j["level"], 0), calc = j["calc"] };
                JsonValue a = j["answer"]; if (a != null) { q.answerType = S(a["type"]); q.answerValue = S(a["value"]); }
                JsonValue ch = j["choices"]; if (ch != null && ch.Kind == JsonKind.Array) foreach (JsonValue c in ch.Items) q.choices.Add(S(c));
                try
                {
                    if (q.id.Length == 0 || !seen.Add(q.id)) throw new FormatException("missing or repeated id");
                    if (q.text.Length == 0 || q.hint1.Length == 0 || q.hint2.Length == 0) throw new FormatException("text and two hints needed");
                    if (q.level < 0 || q.level > 3) throw new FormatException("level " + q.level);
                    Steam15GearMath.Check(q);
                    d.Questions.Add(q);
                }
                catch (Exception e) { d.Problems.Add("question skipped " + q.id + ": " + e.Message); }
            }
            return d;
        }
    }

    /// <summary>STEAM15L: every answer, computed from the structured "calc" of a question (the C# twin of check15l.py's solve(); the edit-mode tests compare the data's answers with it). Pure maths, no Unity.</summary>
    public static class Steam15GearMath
    {
        static int N(JsonValue c, string k) { JsonValue v = c[k]; if (v == null || v.Kind != JsonKind.Number) throw new FormatException("calc." + k + " missing"); return (int)v.Number; }
        static string Sv(JsonValue c, string k) { JsonValue v = c[k]; if (v == null) throw new FormatException("calc." + k + " missing"); if (v.Kind == JsonKind.String) return v.String; if (v.Kind == JsonKind.Number) return ((long)v.Number).ToString(CultureInfo.InvariantCulture); throw new FormatException("calc." + k + " type"); }

        /// <summary>The value of "3", "3/4" or "1 1/2" (a whole number, a fraction or a mixed number); throws FormatException for anything else.</summary>
        public static Rational Parse(string s)
        {
            if (s == null) throw new FormatException("no number");
            string[] parts = s.Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0 || parts.Length > 2) throw new FormatException("not a number: " + s);
            Rational tot = Rational.R(0);
            for (int i = 0; i < parts.Length; i++)
            {
                string p = parts[i]; int k = p.IndexOf('/');
                if (k > 0) { if (parts.Length == 2 && i == 0) throw new FormatException("not a mixed number: " + s); tot = Rational.Add(tot, Rational.R(long.Parse(p.Substring(0, k), CultureInfo.InvariantCulture), long.Parse(p.Substring(k + 1), CultureInfo.InvariantCulture))); }
                else { if (parts.Length == 2 && i == 1) throw new FormatException("not a mixed number: " + s); tot = Rational.Add(tot, Rational.R(long.Parse(p, CultureInfo.InvariantCulture))); }
            }
            return tot;
        }

        public static string Fmt(Rational r) { return Rational.Str(r); }

        /// <summary>True when the text is a number in any of the three forms.</summary>
        public static bool TryParse(string s, out Rational v) { try { v = Parse(s); return true; } catch (Exception) { v = Rational.R(0); return false; } }

        static Rational Whole(Rational r, string what) { if (r.D != 1) throw new FormatException(what + " is not a whole number"); return r; }

        /// <summary>The right answer as the data writes it: "cw", "ccw", "g1", "g2", "same", or a number ("3", "1/3", "3 3/4").</summary>
        public static string Compute(GearQuestion q)
        {
            JsonValue c = q.calc; if (c == null || c.Kind != JsonKind.Object) throw new FormatException("no calc");
            string op = Sv(c, "op");
            switch (op)
            {
                case "chain_dir":
                {
                    int flips = 0; foreach (JsonValue l in c["links"].Items) { string s = l.String; if (s == "mesh") flips++; else if (s != "axle") throw new FormatException("link " + s); }
                    string first = Sv(c, "first"); if (first != "cw" && first != "ccw") throw new FormatException("first " + first);
                    return flips % 2 == 1 ? (first == "cw" ? "ccw" : "cw") : first;
                }
                case "count_same": return ((N(c, "n") + 1) / 2).ToString(CultureInfo.InvariantCulture);
                case "faster": { int a = N(c, "drive"), b = N(c, "driven"); return a < b ? "g1" : a > b ? "g2" : "same"; }
                case "times":
                case "frac": return Fmt(Rational.R(N(c, "driven"), N(c, "drive")));
                case "compound_times":
                {
                    Rational r = Rational.R(1);
                    foreach (JsonValue st in c["stages"].Items) r = Rational.Mul(r, Rational.R(st[1].Int, st[0].Int));
                    return Fmt(r);
                }
                case "turns": return Fmt(Rational.Div(Rational.Mul(Parse(Sv(c, "turns")), Rational.R(N(c, "drive"))), Rational.R(N(c, "driven"))));
                case "turns_back": return Fmt(Rational.Div(Rational.Mul(Parse(Sv(c, "driven_turns")), Rational.R(N(c, "driven"))), Rational.R(N(c, "drive"))));
                case "compound_turns":
                {
                    Rational r = Parse(Sv(c, "turns"));
                    foreach (JsonValue st in c["stages"].Items) r = Rational.Div(Rational.Mul(r, Rational.R(st[0].Int)), Rational.R(st[1].Int));
                    return Fmt(r);
                }
                case "pick_idler":
                {
                    bool sameNow = (N(c, "n") - 1) % 2 == 0; string want = Sv(c, "want");
                    if (want != "same" && want != "opposite") throw new FormatException("want " + want);
                    return (sameNow == (want == "same") ? 0 : 1).ToString(CultureInfo.InvariantCulture);
                }
                case "pick_driven":
                {
                    string how = Sv(c, "how"); int k = N(c, "k"), t = N(c, "drive");
                    Rational r = how == "faster" ? Rational.R(t, k) : how == "slower" ? Rational.R((long)t * k) : throw new FormatException("how " + how);
                    return Fmt(Whole(r, "teeth"));
                }
                case "pick_turns": return Fmt(Whole(Rational.R((long)N(c, "drive") * N(c, "drive_turns"), N(c, "out_turns")), "teeth"));
                default: throw new FormatException("unknown op " + op);
            }
        }

        static readonly HashSet<string> Words = new HashSet<string> { "cw", "ccw", "none", "g1", "g2", "same" };

        /// <summary>The loud check of a question as the data has it: the stored answer is the computed one, 3 or 4 different choices, the right answer exactly once, a fraction only where turns or a speed fraction is asked.</summary>
        public static void Check(GearQuestion q)
        {
            string right = Compute(q);
            if (!Same(q.answerValue, right)) throw new FormatException("answer " + q.answerValue + " but computed " + right);
            bool isWord = Words.Contains(right);
            if ((q.answerType == "word") != isWord) throw new FormatException("answer type");
            if (q.choices.Count < 3 || q.choices.Count > 4) throw new FormatException("needs 3 or 4 choices");
            int hits = 0;
            for (int i = 0; i < q.choices.Count; i++)
            {
                if (Same(q.choices[i], right)) hits++;
                for (int j = i + 1; j < q.choices.Count; j++) if (Same(q.choices[i], q.choices[j])) throw new FormatException("equal choices");
            }
            if (hits != 1) throw new FormatException("the right answer must be in the choices exactly once");
            if (!isWord)
            {
                Rational v = Parse(right);
                string op = Sv(q.calc, "op");
                if (v.D != 1 && op != "turns" && op != "frac") throw new FormatException("a fractional count");
                if (v.D != 1 && op == "turns" && q.level < 2) throw new FormatException("fractional turns below level 2");
            }
        }

        /// <summary>True when two answers are the same: equal numbers in any form ("1 1/2" = "3/2"), or the same word.</summary>
        public static bool Same(string a, string b)
        {
            a = (a ?? "").Trim(); b = (b ?? "").Trim();
            Rational x, y;
            if (TryParse(a, out x) && TryParse(b, out y)) return Rational.Eq(x, y);
            return string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
        }
    }
}
