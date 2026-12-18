using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using WorldTour.Core.Data;
using WorldTour.Core.Maths;
using WorldTour.Core.Maths.Gen;
using WorldTour.Core.Progress;
using WorldTour.Core.Shows;

namespace WorldTour.World.Steam15
{
    /// <summary>STEAM15M3: one question of a Brasswick activity as its data file has it (the Station Dispatcher and the Airship Run share this and the classes below; the Gear Works of box 2 has its own twins and is not touched). text, hint1 and hint2 are [bracket] placeholders until the adviser has read CONTENT_15; the answer is NOT trusted from the file: the activity's own math recomputes it from calc and the question is refused when they differ.</summary>
    public sealed class ActQuestion
    {
        public string id = "", kind = "", text = "", hint1 = "", hint2 = "", skill = "fm", answerType = "num", answerValue = "";
        public int level;
        public JsonValue calc, map;
        public List<string> choices = new List<string>();
    }

    /// <summary>Numbers, clock times and grid points as the child's answers write them: whole numbers, fractions, mixed numbers and decimals ("2.5" = "2 1/2" = "5/2"), clock times ("3:45 pm" = "3:45pm" = "15:45") and grid points ("(3, 5)" = "(3,5)"). Pure, no Unity.</summary>
    public static class ActNum
    {
        static readonly Regex TimeRe = new Regex(@"^(\d{1,2}):(\d\d)\s*(am|pm)?$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        static readonly Regex CoordRe = new Regex(@"^\(\s*([0-9./ ]+?)\s*,\s*([0-9./ ]+?)\s*\)$", RegexOptions.CultureInvariant);

        public static bool TryRational(string s, out Rational v)
        {
            v = Rational.R(0);
            if (string.IsNullOrWhiteSpace(s)) return false;
            string[] parts = s.Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0 || parts.Length > 2) return false;
            Rational tot = Rational.R(0);
            for (int i = 0; i < parts.Length; i++)
            {
                string p = parts[i]; long a, b;
                int k = p.IndexOf('/'), dot = p.IndexOf('.');
                if (k > 0 && dot < 0)
                {
                    if (parts.Length == 2 && i == 0) return false;
                    if (!long.TryParse(p.Substring(0, k), NumberStyles.None, CultureInfo.InvariantCulture, out a) || !long.TryParse(p.Substring(k + 1), NumberStyles.None, CultureInfo.InvariantCulture, out b) || b == 0) return false;
                    tot = Rational.Add(tot, Rational.R(a, b));
                }
                else if (dot > 0 && k < 0)
                {
                    if (parts.Length == 2) return false;
                    string frac = p.Substring(dot + 1); if (frac.Length == 0 || frac.Length > 3) return false;
                    if (!long.TryParse(p.Substring(0, dot), NumberStyles.None, CultureInfo.InvariantCulture, out a) || !long.TryParse(frac, NumberStyles.None, CultureInfo.InvariantCulture, out b)) return false;
                    long den = 1; for (int j = 0; j < frac.Length; j++) den *= 10;
                    tot = Rational.Add(tot, Rational.Add(Rational.R(a), Rational.R(b, den)));
                }
                else if (k < 0 && dot < 0)
                {
                    if (parts.Length == 2 && i == 1) return false;
                    if (!long.TryParse(p, NumberStyles.None, CultureInfo.InvariantCulture, out a)) return false;
                    tot = Rational.Add(tot, Rational.R(a));
                }
                else return false;
            }
            v = tot; return true;
        }

        public static Rational Parse(string s) { Rational v; if (!TryRational(s, out v)) throw new FormatException("not a number: " + s); return v; }
        public static string Fmt(Rational r) { return Rational.Str(r); }

        /// <summary>A clock time as minutes after midnight: "3:45 pm", "3:45pm" or "15:45"; false for anything else (12:00 am = 0, 12:00 pm = 720).</summary>
        public static bool TryTime(string s, out int minutes)
        {
            minutes = 0; if (s == null) return false;
            Match m = TimeRe.Match(s.Trim()); if (!m.Success) return false;
            int h = int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture), mi = int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture);
            if (mi > 59) return false;
            string ap = m.Groups[3].Value.ToLowerInvariant();
            if (ap.Length > 0) { if (h < 1 || h > 12) return false; h = h % 12 + (ap == "pm" ? 12 : 0); }
            else if (h > 23) return false;
            minutes = h * 60 + mi; return true;
        }

        public static string FmtTime(int minutes)
        {
            minutes = ((minutes % 1440) + 1440) % 1440; int h = minutes / 60, m = minutes % 60; string ap = h >= 12 ? "pm" : "am"; int h12 = h % 12 == 0 ? 12 : h % 12;
            return h12.ToString(CultureInfo.InvariantCulture) + ":" + m.ToString("00", CultureInfo.InvariantCulture) + " " + ap;
        }

        public static bool TryCoord(string s, out Rational x, out Rational y)
        {
            x = Rational.R(0); y = Rational.R(0); if (s == null) return false;
            Match m = CoordRe.Match(s.Trim()); if (!m.Success) return false;
            return TryRational(m.Groups[1].Value, out x) && TryRational(m.Groups[2].Value, out y);
        }

        public static string FmtCoord(long x, long y) { return "(" + x.ToString(CultureInfo.InvariantCulture) + ", " + y.ToString(CultureInfo.InvariantCulture) + ")"; }

        /// <summary>True when two answers are the same: the same grid point, the same clock time, equal numbers in any form, or the same word.</summary>
        public static bool Same(string a, string b)
        {
            a = (a ?? "").Trim(); b = (b ?? "").Trim();
            Rational x1, y1, x2, y2;
            if (TryCoord(a, out x1, out y1) || TryCoord(b, out x2, out y2)) return TryCoord(a, out x1, out y1) && TryCoord(b, out x2, out y2) && Rational.Eq(x1, x2) && Rational.Eq(y1, y2);
            int t1, t2;
            if (a.IndexOf(':') >= 0 || b.IndexOf(':') >= 0) return TryTime(a, out t1) && TryTime(b, out t2) && t1 == t2;
            Rational r1, r2;
            if (TryRational(a, out r1) && TryRational(b, out r2)) return Rational.Eq(r1, r2);
            return string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>The common loud check of a question's choices: the stored answer is the computed one, 3 or 4 different choices, the right answer exactly once.</summary>
        public static void CheckChoices(ActQuestion q, string right)
        {
            if (!Same(q.answerValue, right)) throw new FormatException("answer " + q.answerValue + " but computed " + right);
            if (q.choices.Count < 3 || q.choices.Count > 4) throw new FormatException("needs 3 or 4 choices");
            int hits = 0;
            for (int i = 0; i < q.choices.Count; i++)
            {
                if (Same(q.choices[i], right)) hits++;
                for (int j = i + 1; j < q.choices.Count; j++) if (Same(q.choices[i], q.choices[j])) throw new FormatException("equal choices");
            }
            if (hits != 1) throw new FormatException("the right answer must be in the choices exactly once");
        }
    }

    /// <summary>The data of an activity file, read loudly: every problem is a line in <see cref="Problems"/> and a bad question is skipped, never thrown on (the cafe's rule). The activity gives the function that computes a question's answer and the one that checks it.</summary>
    public sealed class ActData
    {
        public int RoundJobs = 6, RoundsPerDay = 3, FirstTryCoins = 2, HintedCoins = 1, DayCoinCap = 50, TokenCoinMax = 0, PassCoins = 0;
        public readonly Dictionary<string, string> Ui = new Dictionary<string, string>();
        public readonly Dictionary<string, string> Words = new Dictionary<string, string>();
        public readonly List<ActQuestion> Questions = new List<ActQuestion>();
        public readonly List<string> Problems = new List<string>();

        public string U(string key) { string v; return Ui.TryGetValue(key, out v) && v.Length > 0 ? v : "[" + key.Replace('_', ' ') + "]"; }
        public string U(string key, params object[] args) { try { return string.Format(CultureInfo.InvariantCulture, U(key), args); } catch (FormatException) { return U(key); } }
        public string Word(string key) { string v; return Words.TryGetValue(key, out v) && v.Length > 0 ? v : "[" + key + "]"; }
        public string Label(ActQuestion q, string choice) { return q.answerType == "word" ? Word(choice) : choice; }

        static string S(JsonValue v) { return v != null && v.Kind == JsonKind.String ? v.String : ""; }
        static int I(JsonValue v, int d) { return v != null && v.Kind == JsonKind.Number ? (int)v.Number : d; }

        /// <param name="check">throws FormatException when a question is wrong (computes the answer itself and calls <see cref="ActNum.CheckChoices"/>)</param>
        public static ActData Parse(string tag, string text, Action<ActQuestion> check)
        {
            var d = new ActData();
            JsonValue root; StrictJsonException err;
            if (!StrictJson.TryParse(text ?? "", out root, out err) || root == null || root.Kind != JsonKind.Object) { d.Problems.Add(tag + ": unreadable " + (err != null ? err.Message : "")); return d; }
            JsonValue r = root["rules"];
            if (r != null)
            {
                d.RoundJobs = I(r["round_jobs"], 6); d.RoundsPerDay = I(r["rounds_per_day_for_coins"], 3); d.FirstTryCoins = I(r["first_try_coins"], 2); d.HintedCoins = I(r["hinted_coins"], 1);
                d.DayCoinCap = I(r["day_coin_cap"], 50); d.TokenCoinMax = I(r["token_coin_max"], 0); d.PassCoins = I(r["pass_coins"], 0);
            }
            JsonValue ui = root["ui"]; if (ui != null && ui.Kind == JsonKind.Object) foreach (string k in ui.Keys) d.Ui[k] = S(ui[k]);
            JsonValue w = root["words"]; if (w != null && w.Kind == JsonKind.Object) foreach (string k in w.Keys) d.Words[k] = S(w[k]);
            JsonValue qs = root["questions"];
            if (qs == null || qs.Kind != JsonKind.Array) { d.Problems.Add(tag + ": no questions"); return d; }
            var seen = new HashSet<string>();
            foreach (JsonValue j in qs.Items)
            {
                var q = new ActQuestion { id = S(j["id"]), kind = S(j["kind"]), text = S(j["text"]), hint1 = S(j["hint1"]), hint2 = S(j["hint2"]), skill = S(j["skill"]).Length > 0 ? S(j["skill"]) : "fm", level = I(j["level"], 0), calc = j["calc"], map = j["map"] };
                JsonValue a = j["answer"]; if (a != null) { q.answerType = S(a["type"]); q.answerValue = S(a["value"]); }
                JsonValue ch = j["choices"]; if (ch != null && ch.Kind == JsonKind.Array) foreach (JsonValue c in ch.Items) q.choices.Add(S(c));
                try
                {
                    if (q.id.Length == 0 || !seen.Add(q.id)) throw new FormatException("missing or repeated id");
                    if (q.text.Length == 0 || q.hint1.Length == 0 || q.hint2.Length == 0) throw new FormatException("text and two hints needed");
                    if (q.level < 0 || q.level > 3) throw new FormatException("level " + q.level);
                    check(q);
                    d.Questions.Add(q);
                }
                catch (Exception e) { d.Problems.Add("question skipped " + q.id + ": " + e.Message); }
            }
            return d;
        }
    }

    /// <summary>What an activity remembers, under ONE optional key of the save (the cafe's <c>rest20</c> and the Gear Works' <c>gear15</c> pattern). Empty = no key at all, so an old save, and a save that never played it, round-trip byte for byte. Pass is the day the Brasswick day pass was paid (the Airship Run keeps it; empty elsewhere).</summary>
    public sealed class ActState
    {
        public int Stars, Rounds, DayRounds, DayCoins;
        public string Day = "", Pass = "";
        public bool Calm;
        public bool IsEmpty { get { return Stars == 0 && Rounds == 0 && DayRounds == 0 && DayCoins == 0 && Day.Length == 0 && Pass.Length == 0 && !Calm; } }
    }

    public static class ActSave
    {
        public static ActState Read(SaveBlob blob, string key)
        {
            var s = new ActState();
            JsonValue v = blob != null && blob.Extra != null && blob.Extra.Kind == JsonKind.Object ? blob.Extra[key] : null;
            if (v == null || v.Kind != JsonKind.Object) return s;
            s.Stars = Num(v["stars"]); s.Rounds = Num(v["rounds"]); s.DayRounds = Num(v["dayRounds"]); s.DayCoins = Num(v["dayCoins"]);
            JsonValue d = v["day"]; s.Day = d != null && d.Kind == JsonKind.String ? d.String : "";
            JsonValue p = v["pass"]; s.Pass = p != null && p.Kind == JsonKind.String ? p.String : "";
            s.Calm = Num(v["calm"]) > 0;
            return s;
        }

        static int Num(JsonValue j) { return j != null && j.Kind == JsonKind.Number ? (int)Math.Max(0, Math.Min(1000000, j.Number)) : (j != null && j.Kind == JsonKind.Bool && j.BoolValue ? 1 : 0); }

        public static void Write(SaveBlob blob, string key, ActState st)
        {
            if (blob == null || st == null) return;
            if (st.IsEmpty)
            {
                if (blob.Extra != null && blob.Extra.Kind == JsonKind.Object && blob.Extra[key] != null)
                {
                    JsonValue rest = JsonValue.Obj();
                    foreach (string k in blob.Extra.Keys) if (k != key) rest.Set(k, blob.Extra[k]);
                    blob.Extra = rest;
                }
                return;
            }
            if (blob.Extra == null || blob.Extra.Kind != JsonKind.Object) blob.Extra = JsonValue.Obj();
            JsonValue o = JsonValue.Obj();
            o.Set("v", JsonValue.Num(1)); o.Set("stars", JsonValue.Num(st.Stars)); o.Set("rounds", JsonValue.Num(st.Rounds));
            if (st.Day.Length > 0) { o.Set("day", JsonValue.Str(st.Day)); o.Set("dayRounds", JsonValue.Num(st.DayRounds)); o.Set("dayCoins", JsonValue.Num(st.DayCoins)); }
            if (st.Pass.Length > 0) o.Set("pass", JsonValue.Str(st.Pass));
            if (st.Calm) o.Set("calm", JsonValue.Num(1));
            blob.Extra.Set(key, o);
        }
    }

    /// <summary>The round, the stars, the 3-rounds-a-day cap and the coin pay of the Station Dispatcher and the Airship Run, as pure functions (no Unity); the same numbers as the Gear Works: 2 coins first try, 1 with a hint, star bonus 5/10/15, 3 paid rounds a day, a hard cap of 50 coins a day per activity.</summary>
    public static class ActRules
    {
        public const int CoinRoundsPerDay = 3, FirstTryCoins = 2, HintedCoins = 1, DayCoinCap = 50, PassCoins = 30, DayMax = 3 * DayCoinCap + PassCoins;
        public const string GearKey = "gear15", DispatchKey = "dispatch15", AirshipKey = "airship15";

        public static int AnswerCoins(bool firstTry, bool hinted) { return firstTry ? FirstTryCoins : hinted ? HintedCoins : 0; }
        public static int Bonus(int stars) { return stars >= 3 ? 15 : stars == 2 ? 10 : 5; }

        public static int StarsFor(int answers, int firstTry, int hinted)
        {
            if (answers <= 0) return 1;
            double r = firstTry / (double)answers;
            if (hinted == 0 && r >= 0.85) return 3;
            return r >= 0.6 ? 2 : 1;
        }

        public static bool PaysToday(ActState st, string today) { return st.Day != today || (st.DayRounds < CoinRoundsPerDay && st.DayCoins < DayCoinCap); }
        public static bool DoneToday(SaveBlob blob, string key, string today) { ActState st = ActSave.Read(blob, key); return st.Day == today && st.DayRounds > 0; }

        /// <summary>Ends a round: stars and rounds always count; coins (the answer coins, the extra coins such as brass tokens, and the star bonus) only while the day still pays, never past the cap. Returns the coins paid.</summary>
        public static int Finish(SaveBlob blob, ActState st, string today, int answerCoins, int extraCoins, int stars)
        {
            if (st.Day != today) { st.Day = today; st.DayRounds = 0; st.DayCoins = 0; }
            int paid = 0;
            if (st.DayRounds < CoinRoundsPerDay)
            {
                paid = Math.Max(0, answerCoins) + Math.Max(0, extraCoins) + Bonus(stars);
                paid = Math.Max(0, Math.Min(paid, DayCoinCap - st.DayCoins));
                st.DayCoins += paid;
                if (blob != null) blob.Fans.Coins += paid;
            }
            st.DayRounds++; st.Stars += stars; st.Rounds++;
            return paid;
        }

        /// <summary>The day pass: all three Brasswick activities done today pays PassCoins once a day (outside the three caps). The day it was paid is kept in <paramref name="holder"/> (the Airship Run's state). Returns the coins paid, 0 when not due.</summary>
        public static int ClaimPass(SaveBlob blob, ActState holder, string today)
        {
            if (blob == null || holder == null || holder.Pass == today) return 0;
            if (!DoneToday(blob, GearKey, today) || !DoneToday(blob, DispatchKey, today) || !DoneToday(blob, AirshipKey, today)) return 0;
            holder.Pass = today; blob.Fans.Coins += PassCoins; return PassCoins;
        }

        public static int LevelOf(SaveBlob blob)
        {
            SkillRecord r;
            if (blob != null && blob.Skills != null && blob.Skills.TryGetValue("fm", out r) && r != null) return Math.Max(1, Math.Min(3, r.Level));
            return 1;
        }

        public static ActQuestion Pick(ActData d, string kind, int level, Random rnd, ICollection<string> used, ICollection<string> avoid)
        {
            var pool = new List<ActQuestion>();
            foreach (ActQuestion q in d.Questions) if (q.kind == kind && q.level <= level && q.level >= level - 1 && !used.Contains(q.id) && (avoid == null || !avoid.Contains(q.id))) pool.Add(q);
            if (pool.Count == 0) foreach (ActQuestion q in d.Questions) if (q.kind == kind && q.level <= level && !used.Contains(q.id)) pool.Add(q);
            if (pool.Count == 0) foreach (ActQuestion q in d.Questions) if (q.kind == kind && !used.Contains(q.id)) pool.Add(q);
            if (pool.Count == 0) return null;
            return pool[rnd.Next(pool.Count)];
        }

        public static List<ActQuestion> MakeRound(ActData d, string[] sequence, int level, int seed, ICollection<string> avoid)
        {
            var rnd = new Random(seed); var used = new HashSet<string>(); var l = new List<ActQuestion>();
            for (int i = 0; i < Math.Min(sequence.Length, d.RoundJobs); i++)
            {
                ActQuestion q = Pick(d, sequence[i], level, rnd, used, avoid);
                if (q == null) continue;
                used.Add(q.id); l.Add(q);
            }
            return l;
        }

        public static List<string> Shuffled(ActQuestion q, int seed)
        {
            var l = new List<string>(q.choices); var rnd = new Random(seed);
            for (int i = l.Count - 1; i > 0; i--) { int j = rnd.Next(i + 1); string t = l[i]; l[i] = l[j]; l[j] = t; }
            return l;
        }
    }
}
