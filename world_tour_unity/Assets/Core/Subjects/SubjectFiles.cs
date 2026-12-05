using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using WorldTour.Core.Data;
using WorldTour.Core.Maths.Gen;

namespace WorldTour.Core.Subjects
{
    /// <summary>The result of reading one subject file. <see cref="Bank"/> is null when the subject is left out (the file is missing, can't be parsed, or its top level or unit list is wrong, or no item passed).</summary>
    public sealed class SubjectLoad
    {
        public SubjectBank Bank;
        public List<Finding> Findings = new List<Finding>();
        /// <summary>Items left out because of an error ("item sci.matter.004 (line 80)"), in file order.</summary>
        public List<string> Skipped = new List<string>();
        /// <summary>The ids of the items left out (or "#n" for an item without a usable id), for the parity test.</summary>
        public List<string> SkippedIds = new List<string>();
        public bool Refused { get { return Bank == null; } }
    }

    /// <summary>The three phase 11B files together. <see cref="Config"/> is never null.</summary>
    public sealed class SubjectsLoad
    {
        public SubjectLoad Science = new SubjectLoad();
        public SubjectLoad SocialStudies = new SubjectLoad();
        public SubjectsConfig Config = SubjectsConfig.Defaults();
        public bool ConfigDefaults = true;
        public List<Finding> ConfigFindings = new List<Finding>();

        public SubjectBank Bank(string subject)
        {
            if (subject == SubjectFiles.Science) return Science.Bank;
            if (subject == SubjectFiles.SocialStudies) return SocialStudies.Bank;
            return null;
        }

        public IEnumerable<Finding> Findings
        {
            get
            {
                foreach (Finding f in Science.Findings) yield return f;
                foreach (Finding f in SocialStudies.Findings) yield return f;
                foreach (Finding f in ConfigFindings) yield return f;
            }
        }
    }

    /// <summary>
    /// Phase 11B: reads science.json, social_studies.json and subjects_config.json with the rules of Tools/validate_subjects.mjs (same limits and
    /// the same messages). The node validator refuses a whole file on any error so the owner fixes it before pushing; the game is kinder:
    /// an item with an error is skipped (a finding names it) and the other items play. A problem at the top of a subject file (it can't be
    /// parsed, the subject or the unit list is wrong) leaves that subject out; a subjects_config.json with any error is not used and the
    /// defaults play. Nothing here throws on bad input. The parity test (SubjectFilesTests) checks the same items are skipped as the node rules
    /// would flag (validate_subjects.mjs --parity).
    /// </summary>
    public static class SubjectFiles
    {
        public const string Science = "science", SocialStudies = "social_studies";
        public const string ScienceFile = "science.json", SocialStudiesFile = "social_studies.json", ConfigFile = "subjects_config.json";
        public static readonly string[] Subjects = { Science, SocialStudies };
        public static readonly string[] Kinds = { "choice", "order", "match", "true_false_reason", "fill_in" };

        /// <summary>12X.3: the one value of an item's "season".</summary>
        public const string SeasonChristmas = "christmas";

        public const int PromptMax = 170, ChoiceMax = 70, LineMax = 120, ExplanationMax = 180, AcceptedMax = 40, PromptWords = 25;
        const int OrderMin = 3, OrderMax = 6, MatchMin = 3, MatchMax = 5, HintCount = 2, WrongCount = 3, MaxAfter = 20;
        static readonly string[] ItemFields = { "id", "unit", "level", "kind", "prompt", "answer", "wrong", "mistake", "hints", "explanation", "source_note", "season" };
        static readonly string[] British = { "colour", "favour", "neighbour", "centre", "metre", "litre", "theatre", "behaviour", "labour", "honour", "organise", "realise", "recognise", "travelled", "grey", "defence", "programme", "cosy" };
        static readonly Regex UnitId = new Regex("^[a-z][a-z_]*$");
        // 11A builder MEM: every pattern is built once. The static Regex.IsMatch / Replace calls (18 spelling words a line, the static cache holds 15)
        // built tens of thousands of Regex objects in the one load frame; the web build cannot collect inside a frame, so the managed heap grew to
        // 152 MB and the wasm heap from 80 to 238 MB at every start (it never shrinks).
        static readonly Regex[] BritishRx = Array.ConvertAll(British, b => new Regex("\\b" + b));
        static readonly Regex TwoSpacesRx = new Regex("\\s{2,}"), EdgeSpaceRx = new Regex("^\\s+|\\s+$"), SpacesRx = new Regex("\\s+"), BlankRx = new Regex("___");
        static readonly Regex AbbrevRx = new Regex("\\b(?:[A-Za-z]\\.){2,}"), SentenceEndRx = new Regex("[.!?](\\s|$)");

        public static string FileFor(string subject) { return subject == Science ? ScienceFile : SocialStudiesFile; }
        public static string PrefixFor(string subject) { return subject == Science ? "sci" : "ss"; }

        // ---------------- all three ----------------

        /// <summary>Loads the three texts (null = the file could not be fetched; <paramref name="missing"/> says why per file name).</summary>
        public static SubjectsLoad LoadAll(string science, string socialStudies, string config, IDictionary<string, string> missing = null)
        {
            var all = new SubjectsLoad();
            all.Science = science != null ? LoadSubject(science, Science) : Missing(ScienceFile, missing);
            all.SocialStudies = socialStudies != null ? LoadSubject(socialStudies, SocialStudies) : Missing(SocialStudiesFile, missing);
            // an id used in both files: the social studies copy is skipped (science is read first)
            if (all.Science.Bank != null && all.SocialStudies.Bank != null)
            {
                var ids = new HashSet<string>();
                foreach (SubjectQuestion q in all.Science.Bank.Items) ids.Add(q.Id);
                for (int i = all.SocialStudies.Bank.Items.Count - 1; i >= 0; i--)
                {
                    SubjectQuestion q = all.SocialStudies.Bank.Items[i];
                    if (!ids.Contains(q.Id)) continue;
                    all.SocialStudies.Findings.Add(Err(SocialStudiesFile, 0, "item " + q.Id + ": this id is already used in " + ScienceFile + "; every item needs its own id"));
                    all.SocialStudies.Skipped.Add("item " + q.Id);
                    all.SocialStudies.SkippedIds.Add(q.Id);
                    all.SocialStudies.Bank.Items.RemoveAt(i);
                }
                if (all.SocialStudies.Bank.Items.Count == 0) all.SocialStudies.Bank = null;
            }
            var units = new Dictionary<string, SubjectBank> { { Science, all.Science.Bank }, { SocialStudies, all.SocialStudies.Bank } };
            if (config == null)
            {
                string why = null;
                if (missing != null) missing.TryGetValue(ConfigFile, out why);
                all.ConfigFindings.Add(Err(ConfigFile, 0, "the file " + (why ?? "is missing") + "; the game uses its built-in subject settings"));
            }
            else
            {
                SubjectsConfig c = LoadConfig(config, units, all.ConfigFindings);
                if (c != null) { all.Config = c; all.ConfigDefaults = false; }
            }
            return all;
        }

        static SubjectLoad Missing(string file, IDictionary<string, string> missing)
        {
            string why = null;
            if (missing != null) missing.TryGetValue(file, out why);
            var l = new SubjectLoad();
            l.Findings.Add(Err(file, 0, "the file " + (why ?? "is missing") + "; the game leaves this subject out"));
            return l;
        }

        // ---------------- one subject file ----------------

        public static SubjectLoad LoadSubject(string text, string subject)
        {
            string file = FileFor(subject);
            var load = new SubjectLoad();
            var f = load.Findings;
            JsonValue root;
            if (!StrictJson.TryParse(text, out root, out StrictJsonException perr))
            {
                f.Add(new Finding(Severity.Error, file, perr.Line, perr.Column, perr.Reason));
                return load;
            }
            if (root.Kind != JsonKind.Object) { f.Add(Err(file, root.Line, "the file should be a { } block holding \"subject\", \"units\" and \"items\"")); return load; }
            Unknown(f, file, root, "the top level", new[] { "subject", "units", "items" });
            string subj = Text(f, file, "the top level", "subject", root, 40);
            if (subj != null && subj != subject) f.Add(Err(file, root.Line, "the top level: \"subject\" should be \"" + subject + "\" in " + file + ", but it is \"" + subj + "\""));

            var bank = new SubjectBank { Subject = subject };
            var unitIds = new HashSet<string>();
            JsonValue ul = List(f, file, "the top level", "units", root);
            if (ul != null)
            {
                if (ul.Count == 0) f.Add(Err(file, ul.Line, "the top level: \"units\" is empty"));
                for (int i = 0; i < ul.Count; i++)
                {
                    JsonValue u = ul[i];
                    string at = "unit #" + (i + 1);
                    if (u.Kind != JsonKind.Object) { f.Add(Err(file, u.Line, at + " should be a { } block, but it is " + DataFiles.Describe(u))); continue; }
                    Unknown(f, file, u, at, new[] { "id", "name" });
                    string id = Text(f, file, at, "id", u, 40);
                    string name = Text(f, file, at, "name", u, 60);
                    if (id == null) continue;
                    if (!UnitId.IsMatch(id)) f.Add(Err(file, u.Line, at + ": the id \"" + id + "\" should be lowercase letters and _ only, like earth_systems"));
                    else if (unitIds.Contains(id)) f.Add(Err(file, u.Line, at + ": the unit id \"" + id + "\" is already used higher in the file"));
                    else { unitIds.Add(id); bank.Units.Add(new SubjectUnit { Id = id, Name = name ?? id }); }
                }
            }
            JsonValue il = List(f, file, "the top level", "items", root);
            if (il != null && il.Count == 0) f.Add(Err(file, il.Line, "the top level: there are no items"));
            // anything wrong so far is at the top of the file: the whole subject is left out
            if (HasErrors(f) || il == null) { f.Add(Err(file, 0, "the game leaves " + Words(subject) + " out until the top of the file is fixed")); return load; }

            var seen = new Dictionary<string, int>();
            for (int i = 0; i < il.Count; i++)
            {
                JsonValue it = il[i];
                var mine = new List<Finding>();
                SubjectQuestion q = Item(mine, file, subject, it, i, unitIds);
                string name = q != null && !string.IsNullOrEmpty(q.Id) ? q.Id : ItemId(it) ?? "#" + (i + 1);
                // as the node check: every item with an id counts, so the later of two same ids is the one skipped
                if (q != null && q.Id != null)
                {
                    if (seen.ContainsKey(q.Id)) mine.Add(Err(file, it.Line, "item " + q.Id + ": this id is already used (" + file + ", line " + seen[q.Id] + "); every item needs its own id"));
                    else seen[q.Id] = it.Line;
                }
                f.AddRange(mine);
                if (q == null || HasErrors(mine))
                {
                    load.Skipped.Add("item " + name + " (line " + it.Line + ")");
                    load.SkippedIds.Add(name);
                    continue;
                }
                bank.Items.Add(q);
            }
            if (load.Skipped.Count > 0)
                f.Add(new Finding(Severity.Warning, file, 0, 0, "the game skips " + string.Join(", ", load.Skipped) + " until fixed; the other items play"));
            if (bank.Items.Count == 0) { f.Add(Err(file, 0, "no item can be used, so the game leaves " + Words(subject) + " out")); return load; }
            load.Bank = bank;
            return load;
        }

        static string Words(string subject) { return subject.Replace('_', ' '); }

        static string ItemId(JsonValue it)
        {
            if (it.Kind != JsonKind.Object) return null;
            JsonValue v = it["id"];
            return v != null && v.Kind == JsonKind.String && !TextRules.Blank(v.String) ? v.String : null;
        }

        /// <summary>One item (validate_subjects.mjs checkItem). Returns the question; it is used only when <paramref name="f"/> has no error.</summary>
        static SubjectQuestion Item(List<Finding> f, string file, string subject, JsonValue it, int i, HashSet<string> units)
        {
            string at = "item #" + (i + 1);
            if (it.Kind != JsonKind.Object) { f.Add(Err(file, it.Line, at + " should be a { } block, but it is " + DataFiles.Describe(it))); return null; }
            string idText = ItemId(it);
            if (idText != null) at = "item " + idText;
            Unknown(f, file, it, at, ItemFields);
            var q = new SubjectQuestion { Subject = subject };

            q.Id = Text(f, file, at, "id", it, 60);
            q.Unit = Text(f, file, at, "unit", it, 40);
            if (q.Unit != null && !units.Contains(q.Unit))
                f.Add(Err(file, it.Line, at + ": the unit \"" + q.Unit + "\" is not in this file's \"units\" list (units: " + string.Join(", ", units) + ")"));
            JsonValue sv = it["season"];
            if (sv != null)
            {
                if (sv.Kind != JsonKind.String || sv.String != SeasonChristmas) f.Add(Err(file, sv.Line, at + ": \"season\" should be \"" + SeasonChristmas + "\""));
                else q.Season = sv.String;
            }
            if (q.Id != null && q.Season != null && !IdFits(q.Id, PrefixFor(subject), "xmas"))
                f.Add(Warn(file, it.Line, at + ": seasonal ids are written " + PrefixFor(subject) + ".xmas.001, " + PrefixFor(subject) + ".xmas.002 and so on"));
            else if (q.Id != null && q.Season == null && q.Unit != null && !IdFits(q.Id, PrefixFor(subject), q.Unit))
                f.Add(Warn(file, it.Line, at + ": ids are written " + PrefixFor(subject) + "." + q.Unit + ".001, " + PrefixFor(subject) + "." + q.Unit + ".002 and so on"));

            JsonValue lv = it["level"];
            if (lv == null) f.Add(Err(file, it.Line, at + ": \"level\" is missing"));
            else if (!lv.IsWholeNumberToken || lv.Number < SubjectsConfig.LowestLevel || lv.Number > SubjectsConfig.HighestLevel)
                f.Add(Err(file, lv.Line, at + ": \"level\" should be a whole number from " + SubjectsConfig.LowestLevel + " to " + SubjectsConfig.HighestLevel + ", but it is " + DataFiles.Describe(lv)));
            else q.Level = (int)lv.Number;

            string kind = Text(f, file, at, "kind", it, 40);
            int k = kind != null ? Array.IndexOf(Kinds, kind) : -1;
            if (kind != null && k < 0) f.Add(Err(file, it.Line, at + ": the kind \"" + kind + "\" is not one the game knows (kinds: " + string.Join(", ", Kinds) + ")"));
            if (k >= 0) q.Kind = (SubjectKind)k;

            JsonValue pv = it["prompt"];
            q.Prompt = Text(f, file, at, "prompt", it, PromptMax);
            if (q.Prompt != null)
            {
                int words = WordCount(q.Prompt);
                if (words > PromptWords) f.Add(Warn(file, pv.Line, at + ": the prompt has " + words + " words; aim for " + PromptWords + " or fewer"));
                int blanks = BlankRx.Matches(q.Prompt).Count;
                if (kind == "fill_in" && blanks != 1) f.Add(Err(file, pv.Line, at + ": a fill_in prompt needs exactly one ___ where the answer goes (it has " + blanks + ")"));
                if (k >= 0 && kind != "fill_in" && blanks > 0) f.Add(Err(file, pv.Line, at + ": only fill_in prompts have a ___ blank"));
            }

            string right = Answer(f, file, at, kind, it, q);

            bool wantsWrong = kind == "choice" || kind == "true_false_reason";
            JsonValue wv = it["wrong"];
            if (wantsWrong)
            {
                JsonValue wl = List(f, file, at, "wrong", it);
                if (wl != null)
                {
                    if (wl.Count != WrongCount) f.Add(Err(file, wl.Line, at + ": \"wrong\" needs exactly " + WrongCount + " wrong choices, but it has " + wl.Count));
                    var texts = new List<string>();
                    for (int j = 0; j < wl.Count; j++)
                    {
                        JsonValue w = wl[j];
                        string wat = at + ", wrong #" + (j + 1);
                        if (w.Kind != JsonKind.Object) { f.Add(Err(file, w.Line, wat + " should be a { } block with \"text\" and \"why\", but it is " + DataFiles.Describe(w))); continue; }
                        Unknown(f, file, w, wat, new[] { "text", "why" });
                        string t = Text(f, file, wat, "text", w, kind == "choice" ? ChoiceMax : LineMax);
                        string why = Text(f, file, wat, "why", w, LineMax);
                        if (t != null) { texts.Add(t); q.Wrong.Add(new SubjectWrong { Text = t, Why = why }); }
                    }
                    foreach (string d in Dupes(texts)) f.Add(Err(file, wl.Line, at + ": the wrong choice \"" + Short(d) + "\" is there twice"));
                    if (right != null && texts.Exists(t => TextRules.AsciiLower(t) == TextRules.AsciiLower(right)))
                        f.Add(Err(file, wl.Line, at + ": a wrong choice is the same as the right answer"));
                }
            }
            else if (wv != null && k >= 0) f.Add(Err(file, wv.Line, at + ": only choice and true_false_reason items have \"wrong\"; " + kind + " items use \"mistake\""));

            JsonValue mv = it["mistake"];
            if (kind == "order" || kind == "match") q.Mistake = Text(f, file, at, "mistake", it, LineMax);
            else if (kind == "fill_in") q.Mistake = Text(f, file, at, "mistake", it, LineMax, false);
            else if (mv != null && wantsWrong) f.Add(Err(file, mv.Line, at + ": " + kind + " items explain mistakes in each wrong choice's \"why\", not in \"mistake\""));

            JsonValue hl = List(f, file, at, "hints", it);
            if (hl != null)
            {
                if (hl.Count != HintCount) f.Add(Err(file, hl.Line, at + ": \"hints\" needs exactly " + HintCount + " hint steps, but it has " + hl.Count));
                List<string> hs = Strings(f, file, at, "hint", hl, LineMax);
                foreach (string d in Dupes(hs)) f.Add(Err(file, hl.Line, at + ": the hint \"" + Short(d) + "\" is there twice"));
                q.Hints = hs.ToArray();
                var giveaways = kind == "fill_in" ? q.Accepted : kind == "choice" && right != null ? new List<string> { right } : new List<string>();
                foreach (string h in hs) foreach (string g in giveaways)
                        if (HasWord(h, TextRules.AsciiLower(g))) f.Add(Warn(file, hl.Line, at + ": the hint \"" + Short(h) + "\" gives the answer away"));
            }

            JsonValue ev = it["explanation"];
            q.Explanation = Text(f, file, at, "explanation", it, ExplanationMax);
            if (q.Explanation != null && Sentences(q.Explanation) != 1) f.Add(Warn(file, ev.Line, at + ": the explanation should be one sentence ending in . ! or ?"));
            q.SourceNote = Text(f, file, at, "source_note", it, 80);
            return q;
        }

        /// <summary>The answer by kind (validate_subjects.mjs checkAnswer). Returns the right text for the wrong-choice check (choice, true_false_reason), else null.</summary>
        static string Answer(List<Finding> f, string file, string at, string kind, JsonValue it, SubjectQuestion q)
        {
            JsonValue v = it["answer"];
            if (v == null) { f.Add(Err(file, it.Line, at + ": \"answer\" is missing")); return null; }
            switch (kind)
            {
                case "choice":
                    q.Answer = Text(f, file, at, "answer", it, ChoiceMax);
                    return q.Answer;
                case "true_false_reason":
                {
                    if (!Expect(f, file, at, "answer", v, JsonKind.Object)) return null;
                    Unknown(f, file, v, at + ", answer", new[] { "value", "reason" });
                    JsonValue val = v["value"];
                    if (val == null) f.Add(Err(file, v.Line, at + ": the answer needs \"value\": true or false"));
                    else if (Expect(f, file, at + ", answer", "value", val, JsonKind.Bool)) q.Value = val.BoolValue;
                    q.Reason = Text(f, file, at + ", answer", "reason", v, LineMax);
                    return q.Reason;
                }
                case "order":
                {
                    if (!Expect(f, file, at, "answer", v, JsonKind.Array)) return null;
                    if (v.Count < OrderMin || v.Count > OrderMax)
                        f.Add(Err(file, v.Line, at + ": an order answer lists " + OrderMin + " to " + OrderMax + " steps in the right order, but it has " + v.Count));
                    q.Steps = Strings(f, file, at, "step", v, ChoiceMax);
                    foreach (string d in Dupes(q.Steps)) f.Add(Err(file, v.Line, at + ": the step \"" + Short(d) + "\" is there twice"));
                    return null;
                }
                case "match":
                {
                    if (!Expect(f, file, at, "answer", v, JsonKind.Array)) return null;
                    if (v.Count < MatchMin || v.Count > MatchMax)
                        f.Add(Err(file, v.Line, at + ": a match answer has " + MatchMin + " to " + MatchMax + " pairs, but it has " + v.Count));
                    var lefts = new List<string>();
                    var rights = new List<string>();
                    for (int j = 0; j < v.Count; j++)
                    {
                        JsonValue p = v[j];
                        string pat = at + ", pair #" + (j + 1);
                        if (p.Kind != JsonKind.Object) { f.Add(Err(file, p.Line, pat + " should be a { } block with \"left\" and \"right\", but it is " + DataFiles.Describe(p))); continue; }
                        Unknown(f, file, p, pat, new[] { "left", "right" });
                        string l = Text(f, file, pat, "left", p, ChoiceMax), r = Text(f, file, pat, "right", p, ChoiceMax);
                        if (l != null) lefts.Add(l);
                        if (r != null) rights.Add(r);
                        if (l != null && r != null) q.Pairs.Add(new SubjectPair { Left = l, Right = r });
                    }
                    var d = Dupes(lefts); d.AddRange(Dupes(rights));
                    foreach (string x in d) f.Add(Err(file, v.Line, at + ": \"" + Short(x) + "\" is in two pairs; each side must be different"));
                    return null;
                }
                case "fill_in":
                {
                    if (!Expect(f, file, at, "answer", v, JsonKind.Array)) return null;
                    if (v.Count == 0) f.Add(Err(file, v.Line, at + ": a fill_in answer lists the accepted answers, but it is empty"));
                    q.Accepted = Strings(f, file, at, "accepted answer", v, AcceptedMax, false);
                    foreach (string a in q.Accepted)
                    {
                        if (TextRules.AsciiLower(a) != a) f.Add(Err(file, v.Line, at + ": the accepted answer \"" + a + "\" must be lowercase (typed answers are lowercased before matching)"));
                        if (a != Trim(a)) f.Add(Err(file, v.Line, at + ": the accepted answer \"" + a + "\" starts or ends with a space"));
                    }
                    foreach (string d in Dupes(q.Accepted)) f.Add(Err(file, v.Line, at + ": the accepted answer \"" + d + "\" is there twice"));
                    return null;
                }
                default: return null;   // the kind was already reported
            }
        }

        // ---------------- subjects_config.json ----------------

        /// <summary>Returns the config, or null when it has an error (the game then plays the defaults). <paramref name="banks"/>: the loaded subjects (null = that subject did not load, so its unit names are not checked).</summary>
        public static SubjectsConfig LoadConfig(string text, IDictionary<string, SubjectBank> banks, List<Finding> f)
        {
            string file = ConfigFile;
            int before = f.Count;
            JsonValue root;
            if (!StrictJson.TryParse(text, out root, out StrictJsonException perr)) { f.Add(new Finding(Severity.Error, file, perr.Line, perr.Column, perr.Reason)); return Refuse(f); }
            if (root.Kind != JsonKind.Object) { f.Add(Err(file, root.Line, "the file should be a { } block holding \"ENABLED_UNITS\" and \"SHOW_MIX\"")); return Refuse(f); }
            Unknown(f, file, root, "the top level", new[] { "ENABLED_UNITS", "SHOW_MIX", "LEVEL_UP_AFTER", "LEVEL_DOWN_AFTER", "LEVELS", "WRITING_HTML_BOX" });
            var c = new SubjectsConfig();
            // 11D: the notebook's writing box as a browser text box with spell check (true) or the game's own box (false, the default)
            JsonValue hb = root["WRITING_HTML_BOX"];
            if (hb != null && Expect(f, file, "the top level", "WRITING_HTML_BOX", hb, JsonKind.Bool)) c.WritingHtmlBox = hb.BoolValue;

            JsonValue eu = root["ENABLED_UNITS"];
            if (eu != null && Expect(f, file, "the top level", "ENABLED_UNITS", eu, JsonKind.Object))
            {
                Unknown(f, file, eu, "ENABLED_UNITS", Subjects);
                foreach (string s in Subjects)
                {
                    JsonValue one = eu[s];
                    if (one == null || !Expect(f, file, "ENABLED_UNITS", s, one, JsonKind.Object)) continue;
                    var map = new Dictionary<string, bool>();
                    SubjectBank bank = null;
                    if (banks != null) banks.TryGetValue(s, out bank);
                    foreach (string key in one.Keys)
                    {
                        string at = "ENABLED_UNITS." + s;
                        JsonValue v = one[key];
                        one.TryGetKeyPosition(key, out int kl, out int _);
                        if (bank != null && bank.Unit(key) == null)
                            f.Add(Err(file, kl, at + ": \"" + key + "\" is not a unit in " + s + ".json (units: " + string.Join(", ", bank.Units.ConvertAll(u => u.Id)) + ")"));
                        if (!Expect(f, file, at, key, v, JsonKind.Bool)) continue;
                        map[key] = v.BoolValue;
                    }
                    c.EnabledUnits[s] = map;
                }
            }

            JsonValue sm = root["SHOW_MIX"];
            if (sm != null && Expect(f, file, "the top level", "SHOW_MIX", sm, JsonKind.Object))
            {
                Unknown(f, file, sm, "SHOW_MIX", SubjectsConfig.MixKeys);
                foreach (string key in SubjectsConfig.MixKeys)
                {
                    int? w = WholeIn(f, file, "SHOW_MIX", key, sm, 0, 100);
                    if (w.HasValue) c.ShowMix[key] = w.Value;
                }
            }
            int? up = WholeIn(f, file, "the top level", "LEVEL_UP_AFTER", root, 1, MaxAfter);
            int? down = WholeIn(f, file, "the top level", "LEVEL_DOWN_AFTER", root, 1, MaxAfter);
            if (up.HasValue) c.LevelUpAfter = up.Value;
            if (down.HasValue) c.LevelDownAfter = down.Value;

            JsonValue lv = root["LEVELS"];
            if (lv != null && Expect(f, file, "the top level", "LEVELS", lv, JsonKind.Object))
            {
                Unknown(f, file, lv, "LEVELS", Subjects);
                foreach (string s in Subjects)
                {
                    JsonValue one = lv[s];
                    if (one == null || !Expect(f, file, "LEVELS", s, one, JsonKind.Object)) continue;
                    Unknown(f, file, one, "LEVELS." + s, new[] { "MAX_LEVEL", "START_LEVEL" });
                    int? max = WholeIn(f, file, "LEVELS." + s, "MAX_LEVEL", one, SubjectsConfig.LowestLevel, SubjectsConfig.HighestLevel);
                    int? start = WholeIn(f, file, "LEVELS." + s, "START_LEVEL", one, SubjectsConfig.LowestLevel, SubjectsConfig.HighestLevel);
                    var l = new SubjectLevels();
                    if (max.HasValue) l.MaxLevel = max.Value;
                    if (start.HasValue) l.StartLevel = start.Value;
                    if (max.HasValue && start.HasValue && start.Value > max.Value)
                        f.Add(Warn(file, one.Line, "LEVELS." + s + ": START_LEVEL (" + start.Value + ") is above MAX_LEVEL (" + max.Value + "), so the game starts it at " + max.Value));
                    c.Levels[s] = l;
                }
            }

            if (!HasErrors(f, before))
            {
                int total = 0;
                foreach (string key in SubjectsConfig.MixKeys) total += c.Mix(key);
                if (total == 0) f.Add(Err(file, sm != null ? sm.Line : 0, "SHOW_MIX: every share is 0, so a show would have no questions"));
                else if (c.Mix(Science) + c.Mix(SocialStudies) > c.Mix("math") + c.Mix("words"))
                    f.Add(Warn(file, sm != null ? sm.Line : 0, "SHOW_MIX: science and social studies outweigh math and words; shows are meant to stay mostly math and words"));
            }
            return HasErrors(f, before) ? Refuse(f) : c;
        }

        static SubjectsConfig Refuse(List<Finding> f)
        {
            f.Add(Err(ConfigFile, 0, "until subjects_config.json is fixed, the game uses its built-in subject settings (all units on, the default mix)"));
            return null;
        }

        static int? WholeIn(List<Finding> f, string file, string at, string key, JsonValue node, int lo, int hi)
        {
            JsonValue v = node[key];
            if (v == null) return null;
            if (!v.IsWholeNumberToken || v.Number < lo || v.Number > hi)
            {
                f.Add(Err(file, v.Line, at + ": \"" + key + "\" should be a whole number from " + lo + " to " + hi + ", but it is " + DataFiles.Describe(v)));
                return null;
            }
            return (int)v.Number;
        }

        // ---------------- shared checks (validate_subjects.mjs text, checkLine, list, strings) ----------------

        static string Text(List<Finding> f, string file, string at, string key, JsonValue node, int max, bool required = true)
        {
            JsonValue v = node[key];
            if (v == null) { if (required) f.Add(Err(file, node.Line, at + ": \"" + key + "\" is missing")); return null; }
            if (!Expect(f, file, at, key, v, JsonKind.String)) return null;
            if (TextRules.Blank(v.String)) { f.Add(Err(file, v.Line, at + ": \"" + key + "\" is empty")); return null; }
            CheckLine(f, file, at, key, v, max);
            return v.String;
        }

        static void CheckLine(List<Finding> f, string file, string at, string what, JsonValue v, int max, bool edgeSpace = true)
        {
            string s = v.String;
            if (s.Length > max) f.Add(Err(file, v.Line, at + ": " + what + " is " + s.Length + " characters long; keep it to " + max + " so it fits the panel"));
            if (edgeSpace && s != Trim(s)) f.Add(Warn(file, v.Line, at + ": " + what + " starts or ends with a space"));
            if (TwoSpacesRx.IsMatch(s)) f.Add(Warn(file, v.Line, at + ": " + what + " has two spaces in a row"));
            string lw = TextRules.AsciiLower(s);
            for (int i = 0; i < British.Length; i++) if (BritishRx[i].IsMatch(lw)) f.Add(Warn(file, v.Line, at + ": " + what + " uses \"" + British[i] + "\"; use American spelling"));
        }

        static JsonValue List(List<Finding> f, string file, string at, string key, JsonValue node)
        {
            JsonValue v = node[key];
            if (v == null) { f.Add(Err(file, node.Line, at + ": \"" + key + "\" is missing")); return null; }
            return Expect(f, file, at, key, v, JsonKind.Array) ? v : null;
        }

        static List<string> Strings(List<Finding> f, string file, string at, string key, JsonValue arr, int max, bool edgeSpace = true)
        {
            var o = new List<string>();
            for (int i = 0; i < arr.Count; i++)
            {
                JsonValue v = arr[i];
                string what = key + " #" + (i + 1);
                if (v.Kind != JsonKind.String) { f.Add(Err(file, v.Line, at + ": " + what + " should be text in double quotes, but it is " + DataFiles.Describe(v))); continue; }
                if (TextRules.Blank(v.String)) { f.Add(Err(file, v.Line, at + ": " + what + " is empty")); continue; }
                CheckLine(f, file, at, what, v, max, edgeSpace);
                o.Add(v.String);
            }
            return o;
        }

        static List<string> Dupes(List<string> xs)
        {
            var seen = new HashSet<string>();
            var d = new List<string>();
            foreach (string x in xs) { string k = TextRules.AsciiLower(x); if (!seen.Add(k)) d.Add(x); }
            return d;
        }

        static bool HasWord(string hay, string needle)
        {
            // the same test as Regex "(^|[^a-z0-9])" + needle + "([^a-z0-9]|$)" on the lowered hay, without a new pattern per needle (11A builder MEM)
            string h = TextRules.AsciiLower(hay);
            for (int at = h.IndexOf(needle, StringComparison.Ordinal); at >= 0; at = at < h.Length ? h.IndexOf(needle, at + 1, StringComparison.Ordinal) : -1)
            {
                int end = at + needle.Length;
                if ((at == 0 || !AsciiAlnum(h[at - 1])) && (end == h.Length || !AsciiAlnum(h[end]))) return true;
            }
            return false;
        }

        static bool AsciiAlnum(char c) { return (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9');
        }

        /// <summary>One sentence: sentence ends after taking out abbreviations like U.S. and D.C.</summary>
        static int Sentences(string s)
        {
            string t = AbbrevRx.Replace(s, "X");
            return SentenceEndRx.Matches(t).Count;
        }

        static int WordCount(string s)
        {
            int n = 0;
            foreach (string w in SpacesRx.Split(s)) if (w.Length > 0) n++;
            return n;
        }

        static string Trim(string s) { return EdgeSpaceRx.Replace(s, ""); }

        /// <summary>The same test as Regex "^" + prefix + "\\." + Regex.Escape(unit) + "\\.[0-9]{3}$" (ASCII digits; $ also takes one final newline), without a pattern per unit (11A builder MEM).</summary>
        static bool IdFits(string id, string prefix, string unit)
        {
            string head = prefix + "." + unit + ".";
            if (!id.StartsWith(head, StringComparison.Ordinal)) return false;
            int n = id.Length - head.Length;
            if (n == 4 && id[id.Length - 1] == '\n') n = 3;
            else if (n != 3) return false;
            for (int i = 0; i < 3; i++) { char c = id[head.Length + i]; if (c < '0' || c > '9') return false; }
            return true;
        }
        static string Short(string s) { return s.Length > 40 ? s.Substring(0, 40) + "..." : s; }

        static void Unknown(List<Finding> f, string file, JsonValue obj, string at, string[] known)
        {
            foreach (string key in obj.Keys)
            {
                if (Array.IndexOf(known, key) >= 0) continue;
                string near = null;
                foreach (string k in known) if (TextRules.AsciiLower(k) == TextRules.AsciiLower(key)) near = k;
                obj.TryGetKeyPosition(key, out int line, out int _);
                f.Add(Err(file, line, at + ": \"" + key + "\" is not a field the game knows" +
                    (near != null ? " (did you mean \"" + near + "\"? names are case-sensitive)" : " (fields here: " + string.Join(", ", known) + ")")));
            }
        }

        static bool Expect(List<Finding> f, string file, string at, string key, JsonValue v, JsonKind kind)
        {
            if (v.Kind == kind) return true;
            f.Add(Err(file, v.Line, at + ": \"" + key + "\" should be " + Expected(kind) + ", but it is " + DataFiles.Describe(v)));
            return false;
        }

        static string Expected(JsonKind kind)
        {
            switch (kind)
            {
                case JsonKind.String: return "text in double quotes";
                case JsonKind.Bool: return "true or false (without quotes)";
                case JsonKind.Number: return "a number";
                case JsonKind.Array: return "a list in [ ]";
                case JsonKind.Object: return "a { } block";
                default: return "null";
            }
        }

        static bool HasErrors(List<Finding> f, int from = 0)
        {
            for (int i = from; i < f.Count; i++) if (f[i].IsError) return true;
            return false;
        }

        static Finding Err(string file, int line, string msg) { return new Finding(Severity.Error, file, line, 0, msg); }
        static Finding Warn(string file, int line, string msg) { return new Finding(Severity.Warning, file, line, 0, msg); }
    }
}
