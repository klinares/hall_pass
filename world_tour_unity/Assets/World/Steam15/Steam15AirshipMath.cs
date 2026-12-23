using System;
using System.Collections.Generic;
using System.Globalization;
using WorldTour.Core.Maths;
using WorldTour.Core.Maths.Gen;

namespace WorldTour.World.Steam15
{
    /// <summary>A marker on the dock's chart board: colour (red = the clock tower, blue = the harbor, green = the park, yellow = the station) and its grid point (0 to 10; a marker may stand on a half square).</summary>
    public struct ChartMark { public string Color; public float X, Y; public ChartMark(string c, float x, float y) { Color = c; X = x; Y = y; } }

    /// <summary>
    /// STEAM15M4: every answer of the Airship Run, computed from the structured "calc" of a question (the C# twin of check15m4.py's solve(); the edit-mode tests compare the data's answers with it). Pure maths, no Unity.
    /// The chart: x counts squares across (east), y counts squares up (north), 0 to 10 both ways. Ops: dir_to and dir_back (compass direction of a straight or exactly diagonal line, or the way back), turn (a quarter or half turn from a compass point),
    /// coord_of (the grid point of a marker), at_coord (the marker at a grid point), coord_move (east then north from a point), coord_dist (squares between two points on one line), scale_mul (squares x miles per square, a half square at level 3),
    /// scale_div (miles / miles per square), route_len (squares along a route), route_miles (squares x miles per square), route_short (which of two routes with the same ends is shorter).
    /// </summary>
    public static class Steam15AirshipMath
    {
        public static readonly string[] Sequence = { "compass", "coords", "scale", "route", "coords" };
        public static readonly string[] Words = { "n", "ne", "e", "se", "s", "sw", "w", "nw", "red", "blue", "green", "yellow", "r_a", "r_b", "same" };
        static readonly string[] Dirs = { "n", "ne", "e", "se", "s", "sw", "w", "nw" };
        static readonly int[] Dx = { 0, 1, 1, 1, 0, -1, -1, -1 }, Dy = { 1, 1, 0, -1, -1, -1, 0, 1 };

        static string Sv(JsonValue c, string k) { JsonValue v = c[k]; if (v == null) throw new FormatException("calc." + k + " missing"); if (v.Kind == JsonKind.String) return v.String; if (v.Kind == JsonKind.Number) return ((long)v.Number).ToString(CultureInfo.InvariantCulture); throw new FormatException("calc." + k + " type"); }
        static int N(JsonValue c, string k) { JsonValue v = c[k]; if (v == null || v.Kind != JsonKind.Number) throw new FormatException("calc." + k + " missing"); return (int)v.Number; }
        static int Sgn(int v) { return v > 0 ? 1 : v < 0 ? -1 : 0; }
        static int P(JsonValue pt, int i) { if (pt == null || pt.Kind != JsonKind.Array || pt.Items.Count < 2) throw new FormatException("a point needs two numbers"); int v = pt[i].Int; if (v < 0 || v > 10) throw new FormatException("a point is off the 0..10 chart"); return v; }

        static int DirIndex(string d) { int i = Array.IndexOf(Dirs, d); if (i < 0) throw new FormatException("direction " + d); return i; }

        static int RouteLen(JsonValue route)
        {
            int total = 0, n = route.Items.Count; if (n < 3 || n > 5) throw new FormatException("2 to 4 legs");
            for (int i = 1; i < n; i++)
            {
                int x1 = P(route[i - 1], 0), y1 = P(route[i - 1], 1), x2 = P(route[i], 0), y2 = P(route[i], 1);
                if (x1 != x2 && y1 != y2) throw new FormatException("a leg is not straight");
                int len = Math.Abs(x2 - x1) + Math.Abs(y2 - y1); if (len == 0) throw new FormatException("a zero leg");
                total += len;
            }
            return total;
        }

        static string Cardinal(int dx, int dy)
        {
            for (int i = 0; i < 8; i++) if (Dx[i] == dx && Dy[i] == dy) return Dirs[i];
            throw new FormatException("no direction");
        }

        static string Line(JsonValue c, bool back)
        {
            int x1 = P(c["from"], 0), y1 = P(c["from"], 1), x2 = P(c["to"], 0), y2 = P(c["to"], 1), dx = x2 - x1, dy = y2 - y1;
            if ((dx == 0 && dy == 0) || !(dx == 0 || dy == 0 || Math.Abs(dx) == Math.Abs(dy))) throw new FormatException("not a straight or exactly diagonal line");
            return back ? Cardinal(-Sgn(dx), -Sgn(dy)) : Cardinal(Sgn(dx), Sgn(dy));
        }

        static void CheckMarks(JsonValue marks)
        {
            if (marks == null || marks.Kind != JsonKind.Array) throw new FormatException("no marks");
            var cols = new HashSet<string>(); var pts = new HashSet<string>();
            foreach (JsonValue m in marks.Items)
            {
                string col = m[0].String; if (col != "red" && col != "blue" && col != "green" && col != "yellow") throw new FormatException("marker colour " + col);
                if (!cols.Add(col)) throw new FormatException("two markers of one colour");
                if (!pts.Add(P(m, 1) + "," + P(m, 2))) throw new FormatException("two markers on one point");
            }
        }

        public static string Compute(ActQuestion q)
        {
            JsonValue c = q.calc; if (c == null || c.Kind != JsonKind.Object) throw new FormatException("no calc");
            string op = Sv(c, "op");
            switch (op)
            {
                case "dir_to": return Line(c, false);
                case "dir_back": return Line(c, true);
                case "turn":
                {
                    string[] ring = { "n", "e", "s", "w" }; int i = Array.IndexOf(ring, Sv(c, "facing")); if (i < 0) throw new FormatException("facing");
                    string t = Sv(c, "turn"); int step = t == "right" ? 1 : t == "left" ? 3 : t == "around" ? 2 : throw new FormatException("turn " + t);
                    return ring[(i + step) % 4];
                }
                case "coord_of":
                {
                    CheckMarks(c["marks"]); string col = Sv(c, "color");
                    foreach (JsonValue m in c["marks"].Items) if (m[0].String == col) return ActNum.FmtCoord(P(m, 1), P(m, 2));
                    throw new FormatException("colour not on the chart");
                }
                case "at_coord":
                {
                    CheckMarks(c["marks"]); int x = P(c["at"], 0), y = P(c["at"], 1);
                    foreach (JsonValue m in c["marks"].Items) if (P(m, 1) == x && P(m, 2) == y) return m[0].String;
                    throw new FormatException("nothing at the point");
                }
                case "coord_move":
                {
                    int x = P(c["start"], 0) + N(c, "east"), y = P(c["start"], 1) + N(c, "north");
                    if (N(c, "east") <= 0 || N(c, "north") <= 0) throw new FormatException("move east and north");
                    if (x > 10 || y > 10) throw new FormatException("the end is off the chart");
                    return ActNum.FmtCoord(x, y);
                }
                case "coord_dist":
                {
                    int x1 = P(c["a"], 0), y1 = P(c["a"], 1), x2 = P(c["b"], 0), y2 = P(c["b"], 1);
                    if (x1 != x2 && y1 != y2) throw new FormatException("not on one line");
                    return (Math.Abs(x2 - x1) + Math.Abs(y2 - y1)).ToString(CultureInfo.InvariantCulture);
                }
                case "scale_mul":
                {
                    Rational s = ActNum.Parse(Sv(c, "squares")); Rational v = Rational.Mul(Rational.R(N(c, "per")), s);
                    if (s.D != 1 && (q.level < 3 || s.D != 2)) throw new FormatException("a fraction of a square below level 3, or not a half");
                    if (v.D != 1) throw new FormatException("miles are not whole");
                    return ActNum.Fmt(v);
                }
                case "scale_div":
                {
                    Rational v = Rational.Div(Rational.R(N(c, "miles")), Rational.R(N(c, "per")));
                    if (v.D != 1) throw new FormatException("squares are not whole");
                    return ActNum.Fmt(v);
                }
                case "route_len": return RouteLen(c["route"]).ToString(CultureInfo.InvariantCulture);
                case "route_miles": return (RouteLen(c["route"]) * N(c, "per")).ToString(CultureInfo.InvariantCulture);
                case "route_short":
                {
                    JsonValue a = c["routes"][0], b = c["routes"][1]; int la = RouteLen(a), lb = RouteLen(b);
                    if (P(a[0], 0) != P(b[0], 0) || P(a[0], 1) != P(b[0], 1) || P(a[a.Items.Count - 1], 0) != P(b[b.Items.Count - 1], 0) || P(a[a.Items.Count - 1], 1) != P(b[b.Items.Count - 1], 1)) throw new FormatException("the routes do not share their ends");
                    if (la == lb) throw new FormatException("equal routes");
                    return la < lb ? "r_a" : "r_b";
                }
                default: throw new FormatException("unknown op " + op);
            }
        }

        /// <summary>The markers the chart board shows for a question (before it, the child sees the question's own map): derived from calc, so the board and the answer can never disagree.</summary>
        public static List<ChartMark> Marks(ActQuestion q, bool answered = false)
        {
            List<ChartMark> all = AllMarks(q);
            if (!MatchCard || all.Count < 2) return all;
            string op = Sv(q.calc, "op");
            if (op == "scale_div" && !answered) all.RemoveRange(1, all.Count - 1);   // how many squares is the question: the far marker is the answer
            if (op == "dir_to" || op == "dir_back")
            {   // the card names the two markers: from the first named to the second
                var named = new List<string>();
                foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(q.text ?? "", @"\b(red|blue|green|yellow)\b"))
                    if (!named.Contains(m.Value)) named.Add(m.Value);
                if (named.Count >= 2) for (int i = 0; i < 2; i++) all[i] = new ChartMark(named[i], all[i].X, all[i].Y);
            }
            return all;
        }

        /// <summary>ART-G switch: the chart shows the colours the card names, keeps an asked-for marker back until the answer, and draws a shared route leg in both colours. False = as before.</summary>
        public static bool MatchCard = true;

        static List<ChartMark> AllMarks(ActQuestion q)
        {
            var l = new List<ChartMark>(); JsonValue c = q != null ? q.calc : null; if (c == null || c.Kind != JsonKind.Object) return l;
            string op = Sv(c, "op");
            switch (op)
            {
                case "dir_to": case "dir_back": l.Add(new ChartMark("red", P(c["from"], 0), P(c["from"], 1))); l.Add(new ChartMark("blue", P(c["to"], 0), P(c["to"], 1))); break;
                case "coord_of": case "at_coord": foreach (JsonValue m in c["marks"].Items) l.Add(new ChartMark(m[0].String, P(m, 1), P(m, 2))); break;
                case "coord_move": l.Add(new ChartMark("red", P(c["start"], 0), P(c["start"], 1))); break;
                case "coord_dist": l.Add(new ChartMark("red", P(c["a"], 0), P(c["a"], 1))); l.Add(new ChartMark("blue", P(c["b"], 0), P(c["b"], 1))); break;
                case "scale_mul": case "scale_div":
                {
                    float d = op == "scale_mul" ? (float)ActNum.Parse(Sv(c, "squares")).N / ActNum.Parse(Sv(c, "squares")).D : (float)N(c, "miles") / N(c, "per");
                    l.Add(new ChartMark("red", 0f, 5f)); l.Add(new ChartMark("blue", d, 5f)); break;
                }
            }
            return l;
        }

        /// <summary>The routes the board draws (a list of routes, each a list of grid points as x, y pairs): route_len and route_miles have one, route_short two.</summary>
        public static List<List<int[]>> Routes(ActQuestion q)
        {
            var l = new List<List<int[]>>(); JsonValue c = q != null ? q.calc : null; if (c == null || c.Kind != JsonKind.Object) return l;
            string op = Sv(c, "op");
            if (op == "route_len" || op == "route_miles") l.Add(Pts(c["route"]));
            else if (op == "route_short") { l.Add(Pts(c["routes"][0])); l.Add(Pts(c["routes"][1])); }
            return l;
        }

        static List<int[]> Pts(JsonValue route) { var l = new List<int[]>(); foreach (JsonValue p in route.Items) l.Add(new[] { P(p, 0), P(p, 1) }); return l; }

        public static void Check(ActQuestion q)
        {
            string right = Compute(q);
            string want = Array.IndexOf(Words, right) >= 0 ? "word" : right.StartsWith("(", StringComparison.Ordinal) ? "coord" : "num";
            if (q.answerType != want) throw new FormatException("answer type " + q.answerType + ", expected " + want);
            ActNum.CheckChoices(q, right);
            if (want == "word") foreach (string ch in q.choices) if (Array.IndexOf(Words, ch) < 0) throw new FormatException("a choice that is not a word of the words block: " + ch);
            if (want == "coord") foreach (string ch in q.choices) { Rational x, y; if (!ActNum.TryCoord(ch, out x, out y)) throw new FormatException("a choice that is not a grid point: " + ch); }
            Marks(q); Routes(q);
        }

        public static ActData Parse(string text) { return ActData.Parse("airship", text, Check); }
    }
}
