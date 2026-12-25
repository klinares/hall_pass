using System;
using System.Collections.Generic;
using WorldTour.Core.Progress;
using WorldTour.Core.Shows;

namespace WorldTour.World.Bake22
{
    /// <summary>BAKE22: recipes to steps, stars, coins and unlocks, as pure functions (no scene).</summary>
    public static class BakeRules
    {
        public const int PaidBakesPerDay = 3, DayCoinCap = 60;
        /// <summary>The second version pastries (bakery.json "later"): off until the bench and the meshes have them.</summary>
        public static bool LaterRecipes = false;
        /// <summary>The order pastries are opened in, and the stars each needs. A recipe not listed is open.</summary>
        public static readonly KeyValuePair<string, int>[] UnlockAt =
        {
            Kv("baguette", 0), Kv("croissant", 0), Kv("strawberry_tart", 4),
            Kv("eclair", 10), Kv("madeleine", 16), Kv("macaron", 22), Kv("dog_biscuit", 28)
        };
        static KeyValuePair<string, int> Kv(string k, int v) { return new KeyValuePair<string, int>(k, v); }

        static readonly int[] CupDens = { 4, 3, 2, 1 };

        public static int LevelOf(SaveBlob blob, string skill)
        {
            SkillRecord r;
            if (blob != null && blob.Skills != null && blob.Skills.TryGetValue(skill, out r) && r != null) return Math.Max(1, Math.Min(3, r.Level));
            return 1;
        }

        /// <summary>The skill a measured unit practises: cups are fractions, grams and milliliters are measuring.</summary>
        public static string SkillFor(BakeRecipe r)
        {
            foreach (BakeStepData s in r.Steps) if (s.Kind == StepKind.Measure) return s.Unit == "cup" ? "fm" : "md";
            return "fm";
        }

        public static int StarsNeeded(string recipeId) { foreach (var kv in UnlockAt) if (kv.Key == recipeId) return kv.Value; return 0; }
        public static bool Offered(BakeRecipe r) { return r != null && (!r.Later || LaterRecipes || BakeLater.On(r.Id)); }
        public static bool Open(BakeRecipe r, int stars) { return Offered(r) && stars >= StarsNeeded(r.Id); }
        public static List<BakeRecipe> OpenRecipes(BakeData d, int stars) { var l = new List<BakeRecipe>(); foreach (BakeRecipe r in d.Recipes) if (Open(r, stars)) l.Add(r); return l; }

        /// <summary>The pastries the stars have newly opened between two totals, in unlock order.</summary>
        public static List<BakeRecipe> Unlocks(BakeData d, int before, int after)
        {
            var l = new List<BakeRecipe>();
            foreach (var kv in UnlockAt) { BakeRecipe r = d.RecipeById(kv.Key); if (r != null && !Open(r, before) && Open(r, after)) l.Add(r); }
            return l;
        }

        static int Gcd(int a, int b) { while (b != 0) { int t = a % b; a = b; b = t; } return a == 0 ? 1 : a; }
        static void Reduce(ref int n, ref int d) { int g = Gcd(n, d); n /= g; d /= g; }

        /// <summary>True when the tool makes the target in a whole number of goes, 1 to 40; grams and milliliters go in tens, cups in 1/4, 1/3, 1/2 or whole.</summary>
        public static bool Makeable(string unit, int num, int den, int toolNum, int toolDen)
        {
            if (num <= 0 || den <= 0 || toolNum <= 0 || toolDen <= 0) return false;
            if (unit == "cup") { if (toolNum != 1 || Array.IndexOf(CupDens, toolDen) < 0) return false; }
            else if (unit == "g" || unit == "ml") { if (toolNum != 10 || toolDen != 1) return false; }
            long a = (long)num * toolDen, b = (long)den * toolNum;
            return a % b == 0 && a / b >= 1 && a / b <= 40;
        }

        /// <summary>The recipe's amount times size/serves, exact and reduced, with a tool that can make it. False when no tool can.</summary>
        public static bool Measure(BakeStepData s, int size, int serves, out int num, out int den, out int toolNum, out int toolDen)
        {
            num = s.AmountNum * size; den = s.AmountDen * serves; Reduce(ref num, ref den);
            toolNum = s.ToolNum; toolDen = s.ToolDen; Reduce(ref toolNum, ref toolDen);
            if (Makeable(s.Unit, num, den, toolNum, toolDen)) return true;
            if (s.Unit == "cup") foreach (int d in CupDens) if (Makeable(s.Unit, num, den, 1, d)) { toolNum = 1; toolDen = d; return true; }
            return false;
        }

        static int ScaledCount(BakeStepData s, int size, int serves)
        {
            if (!s.Scales || s.Count <= 0) return s.Count;
            return Math.Max(1, (s.Count * size + serves / 2) / serves);
        }

        /// <summary>True when every measured step of the recipe can be made at this order size.</summary>
        public static bool CanMake(BakeRecipe r, int size)
        {
            int a, b, c, d;
            foreach (BakeStepData s in r.Steps) if (s.Kind == StepKind.Measure && !Measure(s, size, r.Serves, out a, out b, out c, out d)) return false;
            return size > 0;
        }

        /// <summary>A recipe pressed into one tin: the bench shapes exactly one, so it is only ordered in the serving size (BakeRulesTests checks this against the bench).</summary>
        public static bool OneTin(BakeRecipe r) { return r != null && r.Id.IndexOf("tart", StringComparison.OrdinalIgnoreCase) >= 0; }

        /// <summary>How many finished pastries the steps of one bake make, so how many go into the case: what the last shaping (else cutting) step makes; two piped rounds make one macaron.</summary>
        public static int Pieces(IList<StepSpec> steps)
        {
            int cut = 0, shaped = 0; string id = "";
            foreach (StepSpec s in steps)
            {
                id = s.RecipeId;
                if (s.Kind == StepKind.Shape) shaped = s.Count;
                else if (s.Kind == StepKind.Cut) cut = s.Count;
            }
            int n = shaped > 0 ? shaped : cut;
            if (id == "macaron") n /= 2;
            return Math.Max(1, n);
        }

        /// <summary>The order sizes her level asks for: level 1 the plain recipe; level 2 any listed size; level 3 the biggest.</summary>
        public static int OrderSize(BakeRecipe r, int level, int pick)
        {
            var ok = new List<int>();
            foreach (int s in r.Sizes) if (CanMake(r, s)) ok.Add(s);
            if (ok.Count == 0 || level <= 1 || OneTin(r)) return r.Serves;
            ok.Sort();
            return level >= 3 ? ok[ok.Count - 1] : ok[Math.Abs(pick % ok.Count)];
        }

        /// <summary>The steps of one bake. A size that cannot be measured falls back to the plain recipe.</summary>
        public static List<StepSpec> Steps(BakeRecipe r, int size, int level, bool timer)
        {
            var list = new List<StepSpec>();
            if (r == null) return list;
            if (!CanMake(r, size)) size = r.Serves;
            foreach (BakeStepData s in r.Steps)
            {
                var spec = new StepSpec
                {
                    Kind = s.Kind, RecipeId = r.Id, Ingredient = s.Ingredient, Unit = s.Unit, LineId = s.Line, HintId = s.Hint,
                    Count = ScaledCount(s, size, r.Serves), Calm = !timer, BakeSeconds = 12f, GoldenSeconds = level <= 1 ? 8f : 6f
                };
                if (s.Kind == StepKind.Measure)
                {
                    int n, d, tn, td;
                    if (!Measure(s, size, r.Serves, out n, out d, out tn, out td)) continue;   // a bad file: the step is left out, never an amount she cannot make
                    spec.TargetNum = n; spec.TargetDen = d; spec.ToolNum = tn; spec.ToolDen = td;
                }
                list.Add(spec);
            }
            return list;
        }

        /// <summary>1 to 3, never 0: lovely all round with no hint is 3; mostly good is 2.</summary>
        public static int StarsFor(IList<StepResult> results)
        {
            if (results == null || results.Count == 0) return 1;
            float sum = 0f; bool hinted = false;
            foreach (StepResult r in results) { sum += Math.Max(1, Math.Min(3, r.Quality)); hinted |= r.Hinted; }
            float avg = sum / results.Count;
            if (avg >= 2.5f && !hinted) return 3;
            return avg >= 1.75f ? 2 : 1;
        }

        public static int CoinsFor(int stars) { return 8 + 4 * Math.Max(1, Math.Min(3, stars)); }

        public static bool PaysToday(BakeState st, string today) { return string.CompareOrdinal(today, st.Day) > 0 || (st.DayBakes < PaidBakesPerDay && st.DayCoins < DayCoinCap); }

        /// <summary>Ends a bake: stars and bakes always count; coins only for an order, at most 3 paid bakes and 60 coins a day, through the purse the game already has. Returns the coins paid.</summary>
        public static int Finish(SaveBlob blob, BakeState st, string today, int stars, bool order)
        {
            stars = Math.Max(1, Math.Min(3, stars));
            int paid = 0;
            if (order)
            {
                // a clock set back must not refill the day: only a later day starts afresh
                if (string.CompareOrdinal(today, st.Day) > 0) { st.Day = today; st.DayBakes = 0; st.DayCoins = 0; }
                if (st.DayBakes < PaidBakesPerDay)
                {
                    paid = Math.Max(0, Math.Min(CoinsFor(stars), DayCoinCap - st.DayCoins));
                    st.DayBakes++; st.DayCoins += paid;
                    if (blob != null) blob.Fans.Coins += paid;
                }
            }
            st.Stars += stars; st.Bakes++;
            return paid;
        }
    }
}
