using System;
using System.Collections.Generic;
using System.Globalization;
using WorldTour.Core.Maths;
using WorldTour.Core.Maths.Gen;

namespace WorldTour.World.Steam15
{
    /// <summary>
    /// STEAM15M3: every answer of the Station Dispatcher, computed from the structured "calc" of a question (the C# twin of check15m3.py's solve(); the edit-mode tests compare the data's answers with it). Pure maths, no Unity.
    /// Ops: add_time (a clock time plus minutes), elapsed (minutes between two times), board_next (the first departure after a time), board_count (departures between two times), dist (speed x hours), speed (miles / hours), time_for (miles / speed), platform_free (the one platform not busy at a time).
    /// </summary>
    public static class Steam15DispatchMath
    {
        public static readonly string[] Sequence = { "clock", "board", "dist", "platform", "clock", "dist" };

        static string Sv(JsonValue c, string k) { JsonValue v = c[k]; if (v == null) throw new FormatException("calc." + k + " missing"); if (v.Kind == JsonKind.String) return v.String; if (v.Kind == JsonKind.Number) return ((long)v.Number).ToString(CultureInfo.InvariantCulture); throw new FormatException("calc." + k + " type"); }
        static int N(JsonValue c, string k) { JsonValue v = c[k]; if (v == null || v.Kind != JsonKind.Number) throw new FormatException("calc." + k + " missing"); return (int)v.Number; }
        static int T(JsonValue c, string k) { int m; if (!ActNum.TryTime(Sv(c, k), out m)) throw new FormatException("calc." + k + " is not a time"); return m; }

        /// <summary>The clock time (minutes after midnight) the in-world clock shows for a question: its start, from, after or arrival time; -1 when it has none.</summary>
        public static int ShownMinutes(ActQuestion q)
        {
            if (q == null || q.calc == null || q.calc.Kind != JsonKind.Object) return -1;
            foreach (string k in new[] { "start", "from", "after", "at" }) { JsonValue v = q.calc[k]; int m; if (v != null && v.Kind == JsonKind.String && ActNum.TryTime(v.String, out m)) return m; }
            return -1;
        }

        /// <summary>For a platform question: the platforms (1 to 4) that are busy at the question's time; empty for other kinds.</summary>
        public static List<int> BusyAt(ActQuestion q)
        {
            var l = new List<int>();
            if (q == null || q.calc == null || q.calc.Kind != JsonKind.Object || Sv(q.calc, "op") != "platform_free") return l;
            int at = T(q.calc, "at");
            foreach (JsonValue b in q.calc["busy"].Items) { int s, e; if (ActNum.TryTime(b[1].String, out s) && ActNum.TryTime(b[2].String, out e) && s <= at && at < e) l.Add(b[0].Int); }
            return l;
        }

        public static string Compute(ActQuestion q)
        {
            JsonValue c = q.calc; if (c == null || c.Kind != JsonKind.Object) throw new FormatException("no calc");
            string op = Sv(c, "op");
            switch (op)
            {
                case "add_time": { int t = T(c, "start") + N(c, "minutes"); if (t >= 1440) throw new FormatException("past midnight"); return ActNum.FmtTime(t); }
                case "elapsed": { int m = T(c, "to") - T(c, "from"); if (m <= 0 || m > 360) throw new FormatException("elapsed out of range"); return m.ToString(CultureInfo.InvariantCulture); }
                case "board_next":
                {
                    int a = T(c, "after"), best = int.MaxValue, prev = int.MinValue;
                    foreach (JsonValue t in c["times"].Items) { int m; if (!ActNum.TryTime(t.String, out m)) throw new FormatException("board time"); if (m == a) throw new FormatException("arrival equals a departure"); if (m > a && m < best) best = m; if (m < a && m > prev) prev = m; }
                    if (best == int.MaxValue) throw new FormatException("no train left"); if (prev == int.MinValue) throw new FormatException("no train gone");
                    return ActNum.FmtTime(best);
                }
                case "board_count":
                {
                    int lo = T(c, "from"), hi = T(c, "to"), n = 0;
                    foreach (JsonValue t in c["times"].Items) { int m; if (!ActNum.TryTime(t.String, out m)) throw new FormatException("board time"); if (m == lo || m == hi) throw new FormatException("a train at the edge"); if (m > lo && m < hi) n++; }
                    if (n < 2) throw new FormatException("fewer than 2 trains inside");
                    return n.ToString(CultureInfo.InvariantCulture);
                }
                case "dist": return Numeric(Rational.Mul(ActNum.Parse(Sv(c, "mph")), ActNum.Parse(Sv(c, "hours"))), q, false);
                case "speed": return Numeric(Rational.Div(Rational.R(N(c, "miles")), ActNum.Parse(Sv(c, "hours"))), q, true);
                case "time_for": return Numeric(Rational.Div(Rational.R(N(c, "miles")), ActNum.Parse(Sv(c, "mph"))), q, false);
                case "platform_free":
                {
                    int at = T(c, "at"), platforms = N(c, "platforms"), free = 0, nfree = 0;
                    if (platforms < 2 || platforms > 4) throw new FormatException("platforms 2 to 4");
                    for (int p = 1; p <= platforms; p++)
                    {
                        bool busy = false;
                        foreach (JsonValue b in c["busy"].Items) { int s, e; if (!ActNum.TryTime(b[1].String, out s) || !ActNum.TryTime(b[2].String, out e) || e <= s) throw new FormatException("busy interval"); if (b[0].Int == p && s <= at && at < e) busy = true; }
                        if (!busy) { free = p; nfree++; }
                    }
                    if (nfree != 1) throw new FormatException(nfree + " free platforms");
                    return free.ToString(CultureInfo.InvariantCulture);
                }
                default: throw new FormatException("unknown op " + op);
            }
        }

        /// <summary>A number answer as a short text: whole, or a decimal of at most two places (2.5); fractions and decimals only at level 3; a speed is always whole; never zero or negative.</summary>
        static string Numeric(Rational r, ActQuestion q, bool mustBeWhole)
        {
            if (r.N <= 0) throw new FormatException("not positive");
            if (r.D == 1) return r.N.ToString(CultureInfo.InvariantCulture);
            if (mustBeWhole) throw new FormatException("a speed must be whole");
            if (q.level < 3) throw new FormatException("a decimal below level 3");
            if (100 % r.D != 0) throw new FormatException("not a short decimal");
            long hundredths = r.N * (100 / r.D);
            string s = (hundredths / 100).ToString(CultureInfo.InvariantCulture) + "." + (hundredths % 100).ToString("00", CultureInfo.InvariantCulture);
            return s.TrimEnd('0').TrimEnd('.');
        }

        /// <summary>The loud check of a question as the data has it.</summary>
        public static void Check(ActQuestion q)
        {
            string right = Compute(q);
            bool isTime = right.IndexOf(':') >= 0;
            if ((q.answerType == "time") != isTime) throw new FormatException("answer type");
            if (q.answerType != "time" && q.answerType != "num") throw new FormatException("answer type " + q.answerType);
            ActNum.CheckChoices(q, right);
            foreach (string ch in q.choices) if (ch.StartsWith("-", StringComparison.Ordinal)) throw new FormatException("negative choice");
        }

        public static ActData Parse(string text) { return ActData.Parse("dispatch", text, Check); }
    }
}
