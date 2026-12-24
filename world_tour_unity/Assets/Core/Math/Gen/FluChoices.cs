using System;
using System.Collections.Generic;
using System.Linq;

namespace WorldTour.Core.Maths.Gen
{
    /// <summary>
    /// FIX3: soundcheck's wrong choices, picked so the right answer is the smallest, second, third and largest about
    /// equally often (the web sets never made it the largest or smallest of a times fact). Every wrong value is a
    /// mistake a child can make, positive, and different from the others and from the answer. The question, the answer,
    /// its button and the hints are untouched: only the three wrong values change, from their own random stream, so a
    /// saved seed still gives the same question.
    /// </summary>
    public static class FluChoices
    {
        /// <summary>Off: the web game's choice sets (what the JS vectors record).</summary>
        public static bool On = true;

        private const long Stream = 0x5EED3L;

        private sealed class Side
        {
            private readonly Rational _ans;
            private readonly bool _below;
            private readonly List<KeyValuePair<Rational, string>>[] _tiers =
                { new List<KeyValuePair<Rational, string>>(), new List<KeyValuePair<Rational, string>>(), new List<KeyValuePair<Rational, string>>() };

            public Side(Rational ans, bool below) { _ans = ans; _below = below; }

            /// <summary>Kept only when positive, on this side of the answer, and not listed yet.</summary>
            public void Add(int tier, Rational v, string why)
            {
                if (Rational.Num(v) <= 0) return;
                double d = Rational.Num(v) - Rational.Num(_ans);
                if (_below ? d >= 0 : d <= 0) return;
                foreach (var t in _tiers) foreach (var kv in t) if (Rational.Eq(kv.Key, v)) return;
                _tiers[tier].Add(new KeyValuePair<Rational, string>(v, why));
            }

            public int Count { get { return _tiers.Sum(t => t.Count); } }

            public void Take(int n, Rng r, List<KeyValuePair<Rational, string>> into)
            {
                foreach (var t in _tiers)
                {
                    if (n <= 0) return;
                    foreach (var kv in r.Shuffle(new List<KeyValuePair<Rational, string>>(t)))
                    {
                        if (n <= 0) return;
                        into.Add(kv);
                        n--;
                    }
                }
            }
        }

        private static Rational R(long n, long d = 1) => Rational.R(n, d);

        /// <summary>
        /// How many wrong choices go under the answer (0 to 3), so that each is equally likely over all problems. A
        /// division fact's answer is 2 to <paramref name="top"/>: 2 has only one whole number under it and 3 only two,
        /// so the larger answers go under it more often to make up for them.
        /// </summary>
        private static int Under(Rng r, string kind, long ans, int top)
        {
            if (kind != "div") return r.Int(0, 3);
            if (ans == 2) return r.Int(0, 1);
            if (ans == 3) return r.Int(0, 2);
            double n = top - 1, m = n - 2;
            double x0 = (.25 * n - 5.0 / 6.0) / m, x2 = (.25 * n - 1.0 / 3.0) / m;
            double u = r.Int(0, 999999) / 1000000.0;
            return u < x0 ? 0 : u < 2 * x0 ? 1 : u < 2 * x0 + x2 ? 2 : 3;
        }

        /// <summary>
        /// The same four buttons with new wrong values. <paramref name="x"/> and <paramref name="y"/> are the question's
        /// numbers (mul: a, b; div: dividend, divisor; pow and decimal kinds: number, power of ten; powers of ten
        /// alone: exponent, 0; decimal times a power of ten: number, exponent).
        /// </summary>
        public static List<Choice> Spread(List<Choice> web, string kind, int level, long seed, Answer answer, Rational x, Rational y, bool times)
        {
            var r = new Rng(seed ^ Stream);
            Rational ans = Answers.ValueOf(answer);
            var lo = new Side(ans, true);
            var hi = new Side(ans, false);
            Action<int, Rational, string> add = (tier, v, why) => { lo.Add(tier, v, why); hi.Add(tier, v, why); };
            long whole = ans.N;   // the answer itself for the whole-number kinds
            long a = x.N, b = y.N;

            if (kind == "mul")
            {
                long p = whole;
                add(0, R(a * (b - 1)), "neighbor-fact"); add(0, R((a - 1) * b), "neighbor-fact"); add(0, R(a + b), "added");
                add(0, R(a * (b + 1)), "neighbor-fact"); add(0, R((a + 1) * b), "neighbor-fact");
                add(1, R(a * (b - 2)), "near"); add(1, R((a - 2) * b), "near"); add(1, R(a * (b + 2)), "near"); add(1, R((a + 2) * b), "near");
                add(1, R(p - 10), "near"); add(1, R(p + 10), "near");
                for (int k = 1; k <= 3; k++) { add(2, R(p - k), "near"); add(2, R(p + k), "near"); }
            }
            else if (kind == "div")
            {
                long q = whole, p = a, d = b;
                add(0, R(q - 1), "neighbor-fact"); add(0, R(q - 2), "near"); add(0, R(q + 1), "neighbor-fact"); add(0, R(q + 2), "near");
                add(0, R(p - d), "subtracted-instead"); add(0, R(d), "near");
                add(1, R(q - 3), "near"); add(1, R(q + 3), "near"); add(1, R(q + 10), "near");
                add(2, R(q - 4), "near"); add(2, R(q + 4), "near"); add(2, R(q + 5), "near");
            }
            else if (kind == "pow" && times)
            {
                long n = a, p = b, v = whole;
                add(0, R(v / 10), "zeros-off"); add(0, R(n), "near"); add(0, R(n + p), "added");
                add(0, R(v * 10), "zeros-off"); add(0, R(v * 100), "zeros-off");
                add(1, R((n - 1) * p), "near"); add(1, R((n + 1) * p), "near"); add(1, R(v - n), "near"); add(1, R(v + n), "near");
            }
            else if (kind == "pow")
            {
                long n = a, p = b, q = whole;
                add(0, R(q / 10), "zeros-off"); add(0, R(q * 10), "zeros-off"); add(0, R(n - p), "subtracted-instead"); add(0, R(n * p), "wrong-direction");
                add(1, R(q - 1), "near"); add(1, R(q - 10), "near"); add(1, R(q + 1), "near"); add(1, R(q + 10), "near"); add(1, R(q * 100), "zeros-off");
                add(2, R(q - 2), "near"); add(2, R(q - 3), "near");
            }
            else if (kind == "decpow" || kind == "decdiv")
            {
                Rational p = y, ten = R(10);
                add(0, Rational.Div(ans, ten), "zeros-off"); add(0, Rational.Mul(ans, ten), "zeros-off");
                add(0, x, "near");   // the number she started with: the point not moved
                add(0, kind == "decpow" ? Rational.Div(x, p) : Rational.Mul(x, p), "wrong-direction");
                add(1, Rational.Div(ans, R(100)), "zeros-off"); add(1, Rational.Mul(ans, R(100)), "zeros-off");
                add(2, Rational.Div(ans, R(1000)), "zeros-off"); add(2, Rational.Mul(ans, R(1000)), "zeros-off");
            }
            else if (b == 0)   // 10^k
            {
                int k = (int)a;
                long v = whole;
                add(0, R(10 * k), "multiplied-exponent"); add(0, R(v / 10), "zeros-off"); add(0, R(v * 10), "zeros-off");
                add(0, R(long.Parse("10" + k.ToString(System.Globalization.CultureInfo.InvariantCulture))), "wrote-digits");
                add(1, R(10 + k), "added"); add(1, R(v / 100), "zeros-off"); add(1, R(v * 100), "zeros-off");
                add(2, R(v + 10), "near"); add(2, R(v - 10), "near");
            }
            else               // a decimal times 10^k
            {
                int k = (int)b;
                add(0, Rational.Mul(x, R(10 * k)), "multiplied-exponent");
                add(0, Rational.Div(ans, R(10)), "zeros-off"); add(0, Rational.Mul(ans, R(10)), "zeros-off");
                add(1, Rational.Div(ans, R(100)), "zeros-off"); add(1, Rational.Mul(ans, R(100)), "zeros-off");
                add(2, Rational.Div(ans, R(1000)), "zeros-off");
                add(2, Rational.Mul(ans, R(1000)), "zeros-off");
            }

            int top = level == 0 ? 5 : level == 1 ? 10 : 12;
            int under = Under(r, kind, whole, top);
            under = Math.Max(3 - hi.Count, Math.Min(under, lo.Count));
            var wrong = new List<KeyValuePair<Rational, string>>();
            lo.Take(under, r, wrong);
            hi.Take(3 - under, r, wrong);
            if (wrong.Count != 3) return web;

            bool fractions = answer.Value.IsObject;
            wrong = r.Shuffle(wrong);
            var result = new List<Choice>(web.Count);
            int i = 0;
            foreach (Choice c in web)
            {
                if (c.Correct) { result.Add(c); continue; }
                KeyValuePair<Rational, string> w = wrong[i++];
                result.Add(new Choice(fractions ? MathValue.Frac(w.Key) : MathValue.Num(w.Key.N), false, w.Value));
            }
            return result;
        }
    }
}
