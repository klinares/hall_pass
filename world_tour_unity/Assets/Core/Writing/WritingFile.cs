using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using WorldTour.Core.Data;
using WorldTour.Core.Maths.Gen;

namespace WorldTour.Core.Writing
{
    /// <summary>One writing task from writing.json (phase 11C): what she reads, the planning questions and the self-check list.</summary>
    public sealed class WritingPrompt
    {
        public string Id;
        /// <summary>opinion, informative, narrative or short.</summary>
        public string Kind;
        public string Title;
        public string Prompt;
        /// <summary>"short" (40 to 60 words), "verse" (a song verse, 20 to 40) or "long" (120 to 200).</summary>
        public string Size;
        /// <summary>Words that count as reaching the target (coins need at least this many).</summary>
        public int Min;
        /// <summary>The top of the target (a guide only: a longer piece is fine).</summary>
        public int Max;
        /// <summary>Exactly three guiding questions.</summary>
        public List<string> Plan = new List<string>();
        /// <summary>Four or five self-check items.</summary>
        public List<string> Check = new List<string>();
        /// <summary>"science:matter" for an informative prompt, else null.</summary>
        public string Unit;
        /// <summary>12X.3: "christmas" for a seasonal prompt (listed only while the season is on), else null.</summary>
        public string Season;

        public bool IsSeasonal { get { return Season != null; } }

        public bool IsLong { get { return Size == WritingFile.Long; } }
    }

    /// <summary>What reading writing.json gave. <see cref="Prompts"/> is never null (empty when the file is refused or missing).</summary>
    public sealed class WritingLoad
    {
        public List<WritingPrompt> Prompts = new List<WritingPrompt>();
        public List<Finding> Findings = new List<Finding>();
        /// <summary>Ids of prompts left out for an error ("#n" for one without a usable id), in file order; the parity test compares these.</summary>
        public List<string> SkippedIds = new List<string>();
        /// <summary>True when the top of the file is broken: no prompt is offered.</summary>
        public bool Refused = true;

        /// <summary>12X.3: every prompt of the file, set by <see cref="ForSeason"/>, so a page she wrote on a seasonal prompt still opens when the season is over. Null otherwise.</summary>
        List<WritingPrompt> _everything;

        public WritingPrompt ById(string id)
        {
            foreach (WritingPrompt p in Prompts) if (p.Id == id) return p;
            if (_everything != null) foreach (WritingPrompt p in _everything) if (p.Id == id) return p;
            return null;
        }

        /// <summary>
        /// 12X.3: the prompts the notebook lists. With the season on the seasonal prompts come first (the newest, on top of the list), then the usual ones in file
        /// order; with it off the seasonal ones are left out and the list is exactly today's. A new load; this one is left alone.
        /// </summary>
        public WritingLoad ForSeason(bool seasonOn)
        {
            var l = new WritingLoad { Findings = Findings, SkippedIds = SkippedIds, Refused = Refused, _everything = _everything ?? Prompts };
            if (seasonOn) foreach (WritingPrompt p in Prompts) if (p.IsSeasonal) l.Prompts.Add(p);
            foreach (WritingPrompt p in Prompts) if (!p.IsSeasonal) l.Prompts.Add(p);
            return l;
        }
    }

    /// <summary>
    /// Phase 11C: reads writing.json with the rules of Tools/validate_writing.mjs. The node tool refuses a file with any error; the game is
    /// kinder: a prompt with an error is skipped (and named in a finding), the others are offered, and a broken top level offers none (her
    /// notebook pages still open). Nothing here throws on bad input. WritingParityTests checks the same prompts are skipped as the node rules
    /// flag (validate_writing.mjs --parity-writing). Messages are kept close to the node tool's, but only the skipped set is compared.
    /// </summary>
    public static class WritingFile
    {
        public const string FileName = "writing.json";
        /// <summary>12X.3: the one value of a prompt's "season"; such a prompt is numbered wr.xmas.001.</summary>
        public const string SeasonChristmas = "christmas";
        public const string Short = "short", Long = "long", Verse = "verse";
        public static readonly string[] Kinds = { "opinion", "informative", "narrative", "short" };
        public const int ShortMin = 40, ShortMax = 60, LongMin = 120, LongMax = 200, VerseMin = 20, VerseMax = 40;
        public const int TitleMax = 40, PromptMax = 240, PlanMax = 100, CheckMax = 70, PlanCount = 3, CheckMin = 4, CheckMaxCount = 5;
        static readonly string[] PromptFields = { "id", "kind", "title", "prompt", "target", "plan", "check", "unit", "season" };
        static readonly string[] TargetFields = { "size", "min", "max" };
        static readonly string[] SubjectUnits = { "science", "social_studies" };
        static readonly Regex IdShape = new Regex("^wr\\.([a-z]+)\\.([0-9]{3})$");
        static readonly Regex UnitShape = new Regex("^([a-z_]+):([a-z][a-z_]*)$");

        public static WritingLoad Load(string text)
        {
            var load = new WritingLoad();
            var f = load.Findings;
            if (text == null) { f.Add(Err(0, "the file is missing; the notebook offers no prompts")); return load; }
            JsonValue root;
            if (!StrictJson.TryParse(text, out root, out StrictJsonException perr))
            {
                f.Add(new Finding(Severity.Error, FileName, perr.Line, perr.Column, perr.Reason));
                return load;
            }
            if (root.Kind != JsonKind.Object) { f.Add(Err(root.Line, "the file should be a { } block holding \"prompts\"")); return load; }
            int errs = Errors(f);
            Unknown(f, root, "the top level", new[] { "prompts" });
            JsonValue list = root["prompts"];
            if (list == null) { f.Add(Err(root.Line, "the top level: \"prompts\" is missing")); return load; }
            if (list.Kind != JsonKind.Array) { f.Add(Err(list.Line, "the top level: \"prompts\" should be a list in [ ]")); return load; }
            if (list.Count == 0) { f.Add(Err(list.Line, "the top level: there are no prompts")); return load; }
            if (Errors(f) > errs) return load;
            load.Refused = false;
            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < list.Count; i++)
            {
                int before = Errors(f);
                string id;
                WritingPrompt p = ReadPrompt(f, list[i], i, seen, out id);
                if (Errors(f) > before || p == null) load.SkippedIds.Add(id ?? "#" + (i + 1));
                else load.Prompts.Add(p);
            }
            return load;
        }

        static WritingPrompt ReadPrompt(List<Finding> f, JsonValue p, int i, HashSet<string> seen, out string id)
        {
            id = null;
            string at = "prompt #" + (i + 1);
            if (p.Kind != JsonKind.Object) { f.Add(Err(p.Line, at + " should be a { } block")); return null; }
            JsonValue idV = p["id"];
            if (idV != null && idV.Kind == JsonKind.String && !Blank(idV.String)) { id = idV.String; at = "prompt " + id; }
            Unknown(f, p, at, PromptFields);
            var w = new WritingPrompt();
            w.Kind = Text(f, at, "kind", p, 20);
            JsonValue seasonV = p["season"];
            if (seasonV != null)
            {
                if (seasonV.Kind != JsonKind.String || seasonV.String != SeasonChristmas) f.Add(Err(seasonV.Line, at + ": \"season\" should be \"" + SeasonChristmas + "\""));
                else w.Season = seasonV.String;
            }
            bool kindOk = w.Kind != null && Array.IndexOf(Kinds, w.Kind) >= 0;
            if (w.Kind != null && !kindOk) f.Add(Err(p["kind"].Line, at + ": \"kind\" should be one of " + string.Join(", ", Kinds) + ", but it is \"" + w.Kind + "\""));
            if (idV == null) f.Add(Err(p.Line, at + ": \"id\" is missing"));
            else if (id == null) f.Add(Err(idV.Line, at + ": \"id\" should be text"));
            else
            {
                Match m = IdShape.Match(id);
                if (!m.Success) f.Add(Err(idV.Line, at + ": the id should look like wr.opinion.001 (wr, the kind, three digits)"));
                else if (seasonV != null) { if (m.Groups[1].Value != "xmas") f.Add(Err(idV.Line, at + ": a seasonal prompt is numbered wr.xmas.001")); }
                else if (kindOk && m.Groups[1].Value != w.Kind) f.Add(Err(idV.Line, at + ": the id says \"" + m.Groups[1].Value + "\" but the kind is \"" + w.Kind + "\""));
                if (!seen.Add(id)) f.Add(Err(idV.Line, at + ": this id is already used; every prompt needs its own id"));
            }
            w.Id = id;
            w.Title = Text(f, at, "title", p, TitleMax);
            w.Prompt = Text(f, at, "prompt", p, PromptMax);

            JsonValue t = p["target"];
            if (t == null) f.Add(Err(p.Line, at + ": \"target\" is missing"));
            else if (t.Kind != JsonKind.Object) f.Add(Err(t.Line, at + ": \"target\" should be a { } block"));
            else
            {
                Unknown(f, t, at + " target", TargetFields);
                w.Size = Text(f, at + " target", "size", t, 10);
                if (w.Size != null && w.Size != Short && w.Size != Long && w.Size != Verse) { f.Add(Err(t["size"].Line, at + " target: \"size\" should be short, verse or long, but it is \"" + w.Size + "\"")); w.Size = null; }
                int? min = Whole(f, at + " target", "min", t), max = Whole(f, at + " target", "max", t);
                if (w.Size != null && min.HasValue && max.HasValue)
                {
                    int lo = w.Size == Short ? ShortMin : w.Size == Verse ? VerseMin : LongMin, hi = w.Size == Short ? ShortMax : w.Size == Verse ? VerseMax : LongMax;
                    if (min.Value < lo || max.Value > hi || min.Value >= max.Value)
                        f.Add(Err(t.Line, at + " target: a " + w.Size + " piece is " + lo + " to " + hi + " words; min and max must sit inside that, with min below max"));
                }
                w.Min = min ?? 0; w.Max = max ?? 0;
            }
            if (w.Kind == "short" && w.Size == Long) f.Add(Err(t.Line, at + ": a short prompt (postcard, verse, fan reply) needs a short or verse target"));
            if (w.Kind != null && w.Kind != "short" && w.Size == Verse) f.Add(Err(t.Line, at + ": only a short prompt (a song verse) can have a verse target"));

            JsonValue plan = p["plan"];
            if (plan == null) f.Add(Err(p.Line, at + ": \"plan\" is missing"));
            else if (plan.Kind != JsonKind.Array) f.Add(Err(plan.Line, at + ": \"plan\" should be a list in [ ]"));
            else
            {
                if (plan.Count != PlanCount) f.Add(Err(plan.Line, at + ": \"plan\" needs exactly " + PlanCount + " guiding questions"));
                for (int n = 0; n < plan.Count; n++) { string s = Line(f, at, "plan question " + (n + 1), plan[n], PlanMax); if (s != null) w.Plan.Add(s); }
            }
            JsonValue check = p["check"];
            if (check == null) f.Add(Err(p.Line, at + ": \"check\" is missing"));
            else if (check.Kind != JsonKind.Array) f.Add(Err(check.Line, at + ": \"check\" should be a list in [ ]"));
            else
            {
                if (check.Count < CheckMin || check.Count > CheckMaxCount) f.Add(Err(check.Line, at + ": \"check\" needs " + CheckMin + " or " + CheckMaxCount + " self-check items"));
                var got = new HashSet<string>(StringComparer.Ordinal);
                for (int n = 0; n < check.Count; n++)
                {
                    string s = Line(f, at, "self-check item " + (n + 1), check[n], CheckMax);
                    if (s == null) continue;
                    if (!got.Add(AsciiLower(s))) f.Add(Err(check[n].Line, at + ": self-check item " + (n + 1) + " is the same as an earlier one"));
                    w.Check.Add(s);
                }
            }
            JsonValue unit = p["unit"];
            if (unit != null)
            {
                string s = Line(f, at, "\"unit\"", unit, 60);
                if (s != null)
                {
                    Match m = UnitShape.Match(s);
                    if (!m.Success || Array.IndexOf(SubjectUnits, m.Groups[1].Value) < 0) f.Add(Err(unit.Line, at + ": \"unit\" should look like science:matter or social_studies:economics"));
                    else w.Unit = s;
                }
            }
            else if (w.Kind == "informative") f.Add(Err(p.Line, at + ": an informative prompt needs a \"unit\""));
            return w;
        }

        // ---------- helpers (mirror of validate_writing.mjs) ----------

        static string Text(List<Finding> f, string at, string key, JsonValue node, int max)
        {
            JsonValue v = node[key];
            if (v == null) { f.Add(Err(node.Line, at + ": \"" + key + "\" is missing")); return null; }
            return Line(f, at, "\"" + key + "\"", v, max);
        }

        static string Line(List<Finding> f, string at, string what, JsonValue v, int max)
        {
            if (v.Kind != JsonKind.String) { f.Add(Err(v.Line, at + ": " + what + " should be text in double quotes")); return null; }
            if (Blank(v.String)) { f.Add(Err(v.Line, at + ": " + what + " is empty")); return null; }
            if (v.String.Length > max) f.Add(Err(v.Line, at + ": " + what + " is " + v.String.Length + " characters long; keep it to " + max + " so it fits the notebook"));
            return v.String;
        }

        static int? Whole(List<Finding> f, string at, string key, JsonValue node)
        {
            JsonValue v = node[key];
            if (v == null) { f.Add(Err(node.Line, at + ": \"" + key + "\" is missing")); return null; }
            if (v.Kind != JsonKind.Number || !v.IsWholeNumberToken || (v.RawNumber != null && v.RawNumber.Length > 6) || Math.Abs(v.Number) > 999999)
            {
                f.Add(Err(v.Line, at + ": \"" + key + "\" should be a whole number of words"));
                return null;
            }
            return (int)v.Number;
        }

        static void Unknown(List<Finding> f, JsonValue obj, string at, string[] known)
        {
            foreach (string k in obj.Keys)
            {
                if (Array.IndexOf(known, k) >= 0) continue;
                int line = obj.TryGetKeyPosition(k, out int l, out int _) ? l : obj.Line;
                f.Add(Err(line, at + ": \"" + k + "\" is not a field the game knows (fields here: " + string.Join(", ", known) + ")"));
            }
        }

        static bool Blank(string s)
        {
            if (s == null) return true;
            foreach (char c in s) if (!char.IsWhiteSpace(c)) return false;
            return true;
        }

        static string AsciiLower(string s)
        {
            var c = s.ToCharArray();
            for (int i = 0; i < c.Length; i++) if (c[i] >= 'A' && c[i] <= 'Z') c[i] = (char)(c[i] + 32);
            return new string(c);
        }

        static int Errors(List<Finding> f) { int n = 0; foreach (Finding x in f) if (x.Severity == Severity.Error) n++; return n; }
        static Finding Err(int line, string msg) { return new Finding(Severity.Error, FileName, line, 0, msg); }
    }
}
