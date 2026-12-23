using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using WorldTour.Core.Data;
using WorldTour.Core.Maths.Gen;

namespace WorldTour.World.Rest20
{
    /// <summary>REST20B: a small exact fraction (long numerator and denominator, always reduced, denominator above 0). Same arithmetic as Python's fractions.Fraction in check20.py.</summary>
    public struct Fr : IEquatable<Fr>
    {
        public readonly long N, D;
        public Fr(long n, long d)
        {
            if (d == 0) throw new DivideByZeroException();
            if (d < 0) { n = -n; d = -d; }
            long g = Gcd(Math.Abs(n), d); if (g > 1) { n /= g; d /= g; }
            N = n; D = d;
        }
        static long Gcd(long a, long b) { while (b != 0) { long t = a % b; a = b; b = t; } return a == 0 ? 1 : a; }
        public static Fr Of(long n) { return new Fr(n, 1); }
        public static Fr operator +(Fr a, Fr b) { return new Fr(a.N * b.D + b.N * a.D, a.D * b.D); }
        public static Fr operator -(Fr a, Fr b) { return new Fr(a.N * b.D - b.N * a.D, a.D * b.D); }
        public static Fr operator *(Fr a, Fr b) { return new Fr(a.N * b.N, a.D * b.D); }
        public static Fr operator /(Fr a, Fr b) { return new Fr(a.N * b.D, a.D * b.N); }
        public bool Equals(Fr o) { return N == o.N && D == o.D; }
        public override bool Equals(object o) { return o is Fr && Equals((Fr)o); }
        public override int GetHashCode() { return (int)(N * 31 + D); }
        public bool IsWhole { get { return D == 1; } }
        public bool Positive { get { return N > 0; } }
        /// <summary>"3/4", "1 1/2", "2": the way a recipe card writes it.</summary>
        public string Mixed()
        {
            long w = N / D, r = N - w * D;
            if (r == 0) return w.ToString(CultureInfo.InvariantCulture);
            return (w != 0 ? w.ToString(CultureInfo.InvariantCulture) + " " : "") + r.ToString(CultureInfo.InvariantCulture) + "/" + D.ToString(CultureInfo.InvariantCulture);
        }
        /// <summary>Parses "2", "1/2", "1 1/2".</summary>
        public static Fr Parse(string s)
        {
            Fr t = Of(0);
            foreach (string p in (s ?? "").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                int k = p.IndexOf('/');
                t = t + (k < 0 ? Of(long.Parse(p, CultureInfo.InvariantCulture)) : new Fr(long.Parse(p.Substring(0, k), CultureInfo.InvariantCulture), long.Parse(p.Substring(k + 1), CultureInfo.InvariantCulture)));
            }
            return t;
        }
        public override string ToString() { return Mixed(); }
    }

    public sealed class Ing { public string name = "", unit = "", amountText = ""; public Fr amount; }
    public sealed class Dish { public string id = "", name = "", order = ""; public int serves = 2; public decimal price; public List<Ing> ingredients = new List<Ing>(); }
    public sealed class Question { public string id = "", kind = "", text = "", skill = "", hint = ""; public int level; public JsonValue calc, answer; public List<string> labels = new List<string>(); }

    /// <summary>REST20B: the data of restaurant.json (here the scratch copy with placeholder words), read loudly: every problem is a line in <see cref="Problems"/> and a bad dish or question is skipped, never thrown on.
    /// The rules are the rules of check20.py: <see cref="Measurable"/> for every card amount, <see cref="Rest20Questions.Compute"/> for every answer.</summary>
    public sealed class Rest20Data
    {
        public string cafeName = "";
        /// <summary>TEXT1 (advisor 110, decision 2): the till questions have their own switch, cafe.till_questions "on" (the default) or "off"; not math_config's dec.</summary>
        public bool tillOn = true;
        public int tipPercent = 10, shiftsPerDay = 3;
        public List<Dish> dishes = new List<Dish>();
        public Dictionary<string, decimal> prices = new Dictionary<string, decimal>();
        public Dictionary<string, string> menuNames = new Dictionary<string, string>();   // ART-H: menu id -> the name on the menu (dishes and sides)
        public Dictionary<string, long> conversions = new Dictionary<string, long>();   // "from>to" -> factor
        public List<Question> questions = new List<Question>();
        public List<string> Problems = new List<string>();

        public Dish DishById(string id) { foreach (Dish d in dishes) if (d.id == id) return d; return null; }

        /// <summary>A card amount a child can measure: cups in whole, half, third or quarter steps (at least a quarter), spoons in halves, grams, millilitres and counts whole.</summary>
        public static bool Measurable(Fr v, string unit)
        {
            if (!v.Positive) return false;
            if (unit == "cup") return (v.D == 1 || v.D == 2 || v.D == 3 || v.D == 4) && !(v.N * 4 < v.D);
            if (unit == "tbsp" || unit == "tsp") return v.D == 1 || v.D == 2;
            return v.D == 1;
        }

        static string S(JsonValue v) { return v != null && v.Kind == JsonKind.String ? v.String : ""; }
        static decimal Dec(string s) { return decimal.Parse(s, NumberStyles.Number, CultureInfo.InvariantCulture); }

        public static Rest20Data Parse(string text)
        {
            var d = new Rest20Data();
            JsonValue root; StrictJsonException err;
            if (!StrictJson.TryParse(text ?? "", out root, out err) || root == null || root.Kind != JsonKind.Object) { d.Problems.Add("restaurant: unreadable " + (err != null ? err.Message : "")); return d; }
            JsonValue cafe = root["cafe"];
            if (cafe != null) { d.cafeName = S(cafe["name"]); if (cafe["till_questions"] != null) d.tillOn = S(cafe["till_questions"]).Trim().ToLowerInvariant() != "off"; if (cafe["tip_percent"] != null) d.tipPercent = cafe["tip_percent"].Int; if (cafe["shifts_per_day_for_coins"] != null) d.shiftsPerDay = cafe["shifts_per_day_for_coins"].Int; }
            JsonValue conv = root["conversions"];
            if (conv != null) foreach (JsonValue c in conv.Items) d.conversions[S(c["from"]) + ">" + S(c["to"])] = c["factor"].Long;
            JsonValue menu = root["menu"];
            if (menu == null) { d.Problems.Add("restaurant: no menu"); return d; }
            foreach (JsonValue j in menu["dishes"].Items)
            {
                var dish = new Dish { id = S(j["id"]), name = S(j["name"]), order = S(j["order"]), serves = j["serves"] != null ? j["serves"].Int : 2, price = Dec(S(j["price"])) };
                bool ok = dish.id.Length > 0 && dish.serves == 2;
                foreach (JsonValue i in j["ingredients"].Items)
                {
                    var ing = new Ing { name = S(i["name"]), unit = S(i["unit"]), amountText = S(i["amount"]) };
                    ing.amount = Fr.Parse(ing.amountText);
                    if (!Measurable(ing.amount, ing.unit)) { d.Problems.Add("card " + dish.id + "/" + ing.name + ": " + ing.amountText + " " + ing.unit + " is not measurable"); ok = false; }
                    dish.ingredients.Add(ing);
                }
                if (ok) { d.dishes.Add(dish); d.prices[dish.id] = dish.price; d.menuNames[dish.id] = dish.name; } else d.Problems.Add("dish skipped: " + dish.id);
            }
            foreach (JsonValue s in menu["sides"].Items) { d.prices[S(s["id"])] = Dec(S(s["price"])); d.menuNames[S(s["id"])] = S(s["name"]); }
            foreach (JsonValue j in root["questions"].Items)
            {
                var q = new Question { id = S(j["id"]), kind = S(j["kind"]), text = S(j["text"]), skill = S(j["skill"]), hint = S(j["hint"]), level = j["level"] != null ? j["level"].Int : 0, calc = j["calc"], answer = j["answer"] };
                if (q.answer != null && q.answer.Kind == JsonKind.Object && q.answer["labels"] != null && q.answer["labels"].Kind == JsonKind.Array) foreach (JsonValue x in q.answer["labels"].Items) q.labels.Add(S(x));
                if (q.kind == "write") continue;
                try { Rest20Questions.Compute(d, q); d.questions.Add(q); }
                catch (Exception e) { d.Problems.Add("question skipped " + q.id + ": " + e.Message); }
            }
            return d;
        }
    }

    /// <summary>REST20B: every answer, computed from the structured "calc" of a question the way check20.py computes it (the C# port; the edit-mode tests compare it with check20's table).</summary>
    public static class Rest20Questions
    {
        public static readonly string[] Tools = { "kitchen scale", "liquid measuring cup", "measuring spoon", "measuring cups" };

        static Fr F(JsonValue v) { return Fr.Parse(v.String); }

        /// <summary>The scaled amount: card amount x guests / serves.</summary>
        public static Fr Scale(Ing ing, int guests, int serves) { return ing.amount * new Fr(guests, serves); }

        public static int GuestsOf(JsonValue g)
        {
            if (g.Kind == JsonKind.Array) { int t = 0; foreach (JsonValue x in g.Items) t += x.Int; return t; }
            return g.Int;
        }

        public static int TimeMin(string s)
        {
            // "12:15 pm" -> minutes since midnight
            string[] a = s.Trim().Split(' '); string[] hm = a[0].Split(':');
            int h = int.Parse(hm[0], CultureInfo.InvariantCulture), m = int.Parse(hm[1], CultureInfo.InvariantCulture);
            bool pm = a[1].ToLowerInvariant() == "pm";
            h %= 12; if (pm) h += 12;
            return h * 60 + m;
        }

        public static string TimeText(int mins)
        {
            mins = ((mins % 1440) + 1440) % 1440;
            int h = mins / 60, m = mins % 60; bool pm = h >= 12; int h12 = h % 12; if (h12 == 0) h12 = 12;
            return h12.ToString(CultureInfo.InvariantCulture) + ":" + m.ToString("00", CultureInfo.InvariantCulture) + (pm ? " pm" : " am");
        }

        public static string Money(decimal v) { return v.ToString("0.00", CultureInfo.InvariantCulture); }

        /// <summary>ART-H: "Lemonade $2.00, Bread roll $1.50" for a bill question whose own words name no price at all (no "$"); "" for every other question. Only names and prices from the menu, never a sum.</summary>
        public static string PriceLine(Rest20Data d, Question q)
        {
            if (d == null || q == null || q.kind != "till" || q.text.IndexOf('$') >= 0 || q.calc == null) return "";
            var parts = new List<string>();
            foreach (JsonValue l in q.calc["lines"].Items)
            {
                string id = l[0].String, name; decimal price;
                if (!d.menuNames.TryGetValue(id, out name) || !d.prices.TryGetValue(id, out price)) return "";
                parts.Add(name + " $" + Money(price));
            }
            return string.Join(", ", parts.ToArray());
        }

        /// <summary>The till: lines of (menu id, count), what is asked. Same keys as check20: total, change, tip, total_tip, change_tip.</summary>
        public static decimal Till(Rest20Data d, JsonValue lines, string ask, string paid)
        {
            decimal tot = 0m;
            foreach (JsonValue l in lines.Items) tot += d.prices[l[0].String] * l[1].Int;
            decimal tip = tot * (d.tipPercent / 100m);
            decimal p = string.IsNullOrEmpty(paid) ? 0m : Dec(paid);
            switch (ask)
            {
                case "total": return tot;
                case "change": return p - tot;
                case "tip": if (Decimal.Round(tip, 2) != tip) throw new Exception("tip is not whole cents"); return tip;
                case "total_tip": return tot + tip;
                case "change_tip": return p - tot - tip;
            }
            throw new Exception("unknown ask " + ask);
        }
        static decimal Dec(string s) { return decimal.Parse(s, NumberStyles.Number, CultureInfo.InvariantCulture); }

        /// <summary>The answer text of a question ("1 1/2", "kitchen scale", "5.50", "12:25 pm", "12:10 pm|12:25 pm"). Throws on a card or result nobody could measure, or a calc it does not know.</summary>
        public static string Compute(Rest20Data d, Question q)
        {
            JsonValue c = q.calc;
            switch (q.kind)
            {
                case "scale":
                {
                    Dish dish = null; foreach (Dish x in d.dishes) if (x.id == c["dish"].String) dish = x;
                    if (dish == null) throw new Exception("no dish " + c["dish"].String);
                    Ing ing = null; foreach (Ing i in dish.ingredients) if (i.name == c["ing"].String) ing = i;
                    if (ing == null) throw new Exception("no ingredient");
                    Fr v = Scale(ing, GuestsOf(c["guests"]), dish.serves);
                    if (!Rest20Data.Measurable(v, ing.unit)) throw new Exception("result " + v.Mixed() + " " + ing.unit + " not measurable");
                    return v.Mixed();
                }
                case "measure":
                {
                    string t = c["type"].String;
                    if (t == "convert") { Fr v = F(c["value"]) * Fr.Of(d.conversions[c["from"].String + ">" + c["to"].String]); if (!Rest20Data.Measurable(v, c["to"].String)) throw new Exception("not measurable"); return v.Mixed(); }
                    if (t == "convert_up") return (F(c["value"]) / Fr.Of(d.conversions[c["to"].String + ">" + c["from"].String])).Mixed();
                    if (t == "div") { Fr v = F(c["total"]) / F(c["each"]); if (!v.IsWhole) throw new Exception("not whole"); return v.Mixed(); }
                    if (t == "scoops") { Fr v = F(c["total"]) / F(c["scoop"]); if (!v.IsWhole) throw new Exception("not whole"); return v.Mixed(); }
                    if (t == "choose")
                    {
                        string u = c["unit"].String, tool = u == "g" ? Tools[0] : u == "ml" ? Tools[1] : u == "tbsp" ? Tools[2] : Tools[3];
                        return tool;
                    }
                    throw new Exception("unknown measure type " + t);
                }
                case "till": return Money(Till(d, c["lines"], c["ask"].String, c["paid"] != null && c["paid"].Kind == JsonKind.String ? c["paid"].String : ""));
                case "clock":
                {
                    string op = c["op"].String;
                    if (op == "add") return TimeText(TimeMin(c["start"].String) + c["minutes"].Int);
                    if (op == "sub") return TimeText(TimeMin(c["end"].String) - c["minutes"].Int);
                    if (op == "elapsed") { int m = TimeMin(c["end"].String) - TimeMin(c["start"].String); return m % 60 != 0 ? (m / 60) + " hours " + (m % 60) + " minutes" : (m / 60) + " hours"; }
                    if (op == "elapsed_min") return (TimeMin(c["end"].String) - TimeMin(c["start"].String)).ToString(CultureInfo.InvariantCulture);
                    if (op == "two_starts") { var l = new List<string>(); foreach (JsonValue x in c["minutes"].Items) l.Add(TimeText(TimeMin(c["end"].String) - x.Int)); return string.Join("|", l.ToArray()); }
                    throw new Exception("unknown clock op " + op);
                }
            }
            throw new Exception("unknown kind " + q.kind);
        }

        /// <summary>The stated answer in the file in the same text form as <see cref="Compute"/>.</summary>
        public static string Stated(Question q)
        {
            JsonValue v = q.answer["value"];
            if (v.Kind == JsonKind.Array) { var l = new List<string>(); foreach (JsonValue x in v.Items) l.Add(x.String); return string.Join("|", l.ToArray()); }
            return v.String;
        }


        /// <summary>The numbers a question needs, for the log only (the child reads the file's text).</summary>
        public static string Describe(Rest20Data d, Question q)
        {
            JsonValue c = q.calc; var sb = new StringBuilder();
            switch (q.kind)
            {
                case "measure":
                    string t = c["type"].String; sb.Append("[" + t + "] ");
                    if (c["value"] != null) sb.Append(c["value"].String + " " + c["from"].String + " > " + c["to"].String + "  (" + d.conversions.GetValueOrDefault(t == "convert_up" ? c["to"].String + ">" + c["from"].String : c["from"].String + ">" + c["to"].String) + ")");
                    else if (c["total"] != null && c["each"] != null) sb.Append(c["total"].String + " / " + c["each"].String);
                    else if (c["total"] != null) sb.Append(c["total"].String + " / " + c["scoop"].String);
                    else if (c["unit"] != null) sb.Append(c["unit"].String);
                    break;
                case "till":
                    foreach (JsonValue l in c["lines"].Items) { Dish dd = d.DishById(l[0].String); sb.Append((dd != null ? dd.name : "[side]") + " x" + l[1].Int + " ($" + Money(d.prices[l[0].String]) + ")  "); }
                    sb.Append("[" + c["ask"].String + "]"); if (c["paid"] != null && c["paid"].Kind == JsonKind.String) sb.Append(" paid $" + c["paid"].String);
                    break;
                case "clock":
                    string op = c["op"].String; sb.Append("[" + op + "] ");
                    if (c["start"] != null) sb.Append(c["start"].String + " ");
                    if (c["end"] != null) sb.Append(c["end"].String + " ");
                    if (c["minutes"] != null) { if (c["minutes"].Kind == JsonKind.Array) foreach (JsonValue x in c["minutes"].Items) sb.Append(x.Int + " min "); else sb.Append(c["minutes"].Int + " min"); }
                    break;
            }
            return sb.ToString().Trim();
        }

        // ---- TEXT1 (advisor 110): equal forms are the same answer everywhere (1 1/2 = 3/2 = 1.5; $4.5 = 4.50; "12:05 PM" = "12:05 pm"); the same rule as same() in check20.py.

        /// <summary>The value of a number in any form a child might give ("1 1/2", "3/2", "1.5", "$4.5", "4.50"), or false when it is not a number. A unit word after it is ignored ("1 1/2 cups").</summary>
        public static bool TryValue(string s, out Fr v)
        {
            v = Fr.Of(0);
            if (s == null) return false;
            string t = s.Trim().TrimStart('$').Trim();
            var parts = new List<string>(); bool rest = false;
            foreach (string p in t.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                if (!rest && p.Length > 0 && (char.IsDigit(p[0]) || p[0] == '.')) { parts.Add(p); continue; }
                rest = true; foreach (char ch in p) if (char.IsDigit(ch)) return false;   // "2 hours 45 minutes" is not one number; "1 1/2 cups" is
            }
            if (parts.Count == 0 || parts.Count > 2) return false;
            try
            {
                Fr tot = Fr.Of(0);
                foreach (string p in parts)
                {
                    int k = p.IndexOf('/'), dot = p.IndexOf('.');
                    if (k > 0) { tot = tot + new Fr(long.Parse(p.Substring(0, k), CultureInfo.InvariantCulture), long.Parse(p.Substring(k + 1), CultureInfo.InvariantCulture)); continue; }
                    if (dot >= 0)
                    {
                        string w = p.Substring(0, dot), f = p.Substring(dot + 1);
                        if (f.Length == 0 || f.Length > 6) return false;
                        long den = 1; for (int i = 0; i < f.Length; i++) den *= 10;
                        tot = tot + Fr.Of(w.Length > 0 ? long.Parse(w, CultureInfo.InvariantCulture) : 0) + new Fr(long.Parse(f, CultureInfo.InvariantCulture), den); continue;
                    }
                    tot = tot + Fr.Of(long.Parse(p, CultureInfo.InvariantCulture));
                }
                if (parts.Count == 2 && (parts[0].IndexOf('/') >= 0 || parts[0].IndexOf('.') >= 0 || parts[1].IndexOf('/') < 0)) return false;   // "1 1/2" only
                v = tot; return true;
            }
            catch (Exception) { return false; }
        }

        /// <summary>True when two answers are the same: equal numbers in any form, the same clock time, or the same words (case and spaces ignored). Each "|" part of a two-box answer is compared on its own.</summary>
        public static bool Same(string a, string b)
        {
            a = a ?? ""; b = b ?? "";
            if (a.IndexOf('|') >= 0 || b.IndexOf('|') >= 0)
            {
                string[] x = a.Split('|'), y = b.Split('|'); if (x.Length != y.Length) return false;
                for (int i = 0; i < x.Length; i++) if (!Same(x[i], y[i])) return false;
                return true;
            }
            Fr va, vb;
            if (TryValue(a, out va) && TryValue(b, out vb) && a.IndexOf(':') < 0 && b.IndexOf(':') < 0) return va.Equals(vb);
            int ta, tb; if (TryTime(a, out ta) && TryTime(b, out tb)) return ta == tb;
            return string.Join(" ", a.Trim().ToLowerInvariant().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)) == string.Join(" ", b.Trim().ToLowerInvariant().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries));
        }

        static bool TryTime(string s, out int m) { m = 0; try { if (s.IndexOf(':') < 0) return false; m = TimeMin(s); return true; } catch (Exception) { return false; } }

        /// <summary>TEXT1 (advisor 110): the unit as a word with the right plural: "1 cup", "1/2 cup", "2 cups", "1 1/2 cups"; "1 egg", "2 eggs" for a counted thing (the card's name, made singular or plural).</summary>
        public static string Amount(Fr v, string unit, string name = null)
        {
            bool many = v.N > v.D;
            string n = v.Mixed();
            if (unit == "count")
            {
                string w = name ?? "";
                if (many && !w.EndsWith("s")) w += "s"; else if (!many && w.EndsWith("s") && w.Length > 1) w = w.Substring(0, w.Length - 1);
                return n + (w.Length > 0 ? " " + w : "");
            }
            string word;
            switch (unit)
            {
                case "cup": word = "cup"; break;
                case "tbsp": word = "tablespoon"; break;
                case "tsp": word = "teaspoon"; break;
                case "g": word = "gram"; break;
                case "kg": word = "kilogram"; break;
                case "ml": word = "milliliter"; break;
                case "l": word = "liter"; break;
                default: word = unit; break;
            }
            return n + " " + word + (many ? "s" : "");
        }

        /// <summary>"1 guest is half as many as 2." / "6 guests is 3 times as many as 2." (the working of the scale question, as the file's steps say it).</summary>
        public static string Times(int guests, int serves)
        {
            Fr r = new Fr(guests, serves);
            if (r.Equals(new Fr(1, 2))) return guests + " guest is half as many as " + serves + ".";
            return guests + (guests == 1 ? " guest is " : " guests is ") + r.Mixed() + " times as many as " + serves + ".";
        }

        // ---- the choices a child picks from: the right one and three that a real slip would give (a wrong step, the tip left out, the clock hour off ...). Deterministic for a seed.
        public static List<string> Options(Rest20Data d, Question q, string right, int seed)
        {
            var o = new List<string> { right };
            Action<string> add = s => { if (string.IsNullOrEmpty(s)) return; foreach (string x in o) if (Same(x, s)) return; o.Add(s); };   // TEXT1: never two buttons with the same value
            if (q.kind == "measure" && q.calc["type"].String == "choose") { foreach (string t in Tools) add(t); }
            else if (q.kind == "clock" && right.IndexOf('|') >= 0)
            {
                string[] pr = right.Split('|'); int a0 = TimeMin(pr[0]), a1 = TimeMin(pr[1]);
                add(pr[1] + "|" + pr[0]); add(TimeText(a0 + 10) + "|" + TimeText(a1 + 10)); add(TimeText(a0 - 10) + "|" + TimeText(a1 - 10)); add(TimeText(a0 + 60) + "|" + TimeText(a1 + 60));
            }
            else if (q.kind == "clock" && q.calc["op"].String == "elapsed_min") { int n = int.Parse(right, CultureInfo.InvariantCulture); add((n + 10).ToString(CultureInfo.InvariantCulture)); add((n - 5).ToString(CultureInfo.InvariantCulture)); add((n + 60).ToString(CultureInfo.InvariantCulture)); add((n + 5).ToString(CultureInfo.InvariantCulture)); }
            else if (q.kind == "clock" && q.calc["op"].String == "elapsed")
            {
                int m = TimeMin(q.calc["end"].String) - TimeMin(q.calc["start"].String);
                foreach (int x in new[] { m + 15, m - 15, m + 60, m - 30, m + 30 }) if (x > 0) add(x % 60 != 0 ? (x / 60) + " hours " + (x % 60) + " minutes" : (x / 60) + " hours");
            }
            else if (q.kind == "clock")
            {
                int m = TimeMin(right);
                add(TimeText(m + 5)); add(TimeText(m - 10)); add(TimeText(m + 60)); add(TimeText(m - 5)); add(TimeText(m + 15));
            }
            else if (q.kind == "till")
            {
                decimal v = Dec(right);
                foreach (decimal x in new[] { v + 0.10m, v - 0.10m, v + 1.00m, v - 1.00m, v + 0.50m, v * 2m })
                    if (x > 0m) add(Money(x));
            }
            else
            {
                // a number or a fraction: the slips are the amount doubled or halved, plus or minus the smallest step on the card
                Fr v = Fr.Parse(right);
                var cand = new List<Fr> { v * Fr.Of(2), v / Fr.Of(2), v + new Fr(1, 2), v - new Fr(1, 2), v + Fr.Of(1), v - Fr.Of(1), v + new Fr(1, 4), v - new Fr(1, 4), v * Fr.Of(3), v + Fr.Of(2) };
                foreach (Fr x in cand) if (x.Positive && x.D <= 4) add(x.Mixed());
            }
            while (o.Count < 4) add((o.Count + 1) + "");   // never reached with the data; keeps four buttons
            if (o.Count > 4) o.RemoveRange(4, o.Count - 4);
            // a stable shuffle by seed
            var rnd = new System.Random(seed);
            for (int i = o.Count - 1; i > 0; i--) { int j = rnd.Next(i + 1); string t = o[i]; o[i] = o[j]; o[j] = t; }
            return o;
        }
    }
}
