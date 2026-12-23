using System;
using System.Collections.Generic;
using WorldTour.Core.Maths.Gen;
using WorldTour.Core.Meta;
using WorldTour.Core.Progress;
using WorldTour.Core.Shows;

namespace WorldTour.World.Rest20
{
    /// <summary>REST20B: what the cafe remembers, under ONE key of the save (<c>rest20</c> in SaveBlob.Extra, the dogs125 pattern). Empty = no key, so an old save round-trips byte for byte.</summary>
    public sealed class Rest20State
    {
        public int Stars, Shifts, DayShifts, DayCoins;
        public string Day = "", Special = "";
        public bool Calm, ChefGiven;
        public Dictionary<string, int> Best = new Dictionary<string, int>();
        public List<string> Unlocked = new List<string>();
        public bool IsEmpty { get { return Stars == 0 && Shifts == 0 && DayShifts == 0 && DayCoins == 0 && Day.Length == 0 && Special.Length == 0 && !Calm && !ChefGiven && Best.Count == 0 && Unlocked.Count == 0; } }
    }

    public static class Rest20Save
    {
        public const string SaveKey = "rest20";

        public static Rest20State Read(SaveBlob blob)
        {
            var s = new Rest20State();
            JsonValue v = blob != null && blob.Extra != null && blob.Extra.Kind == JsonKind.Object ? blob.Extra[SaveKey] : null;
            if (v == null || v.Kind != JsonKind.Object) return s;
            s.Stars = Num(v["stars"]); s.Shifts = Num(v["shifts"]); s.DayShifts = Num(v["dayShifts"]); s.DayCoins = Num(v["dayCoins"]);
            s.Day = Str(v["day"]); s.Special = Str(v["special"]);
            s.Calm = Num(v["calm"]) > 0; s.ChefGiven = Num(v["chefGiven"]) > 0;
            JsonValue b = v["best"];
            if (b != null && b.Kind == JsonKind.Object) foreach (string k in b.Keys) { int n = Num(b[k]); if (n >= 1 && n <= 3) s.Best[k] = n; }
            JsonValue u = v["unlocked"];
            if (u != null && u.Kind == JsonKind.Array) foreach (JsonValue x in u.Items) if (x != null && x.Kind == JsonKind.String && x.String.Length > 0) s.Unlocked.Add(x.String);
            return s;
        }
        static int Num(JsonValue j) { return j != null && j.Kind == JsonKind.Number ? (int)Math.Max(0, Math.Min(1000000, j.Number)) : (j != null && j.Kind == JsonKind.Bool && j.BoolValue ? 1 : 0); }
        static string Str(JsonValue j) { return j != null && j.Kind == JsonKind.String ? j.String : ""; }

        public static void Write(SaveBlob blob, Rest20State st)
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
            o.Set("v", JsonValue.Num(1)); o.Set("stars", JsonValue.Num(st.Stars)); o.Set("shifts", JsonValue.Num(st.Shifts));
            if (st.Day.Length > 0) { o.Set("day", JsonValue.Str(st.Day)); o.Set("dayShifts", JsonValue.Num(st.DayShifts)); o.Set("dayCoins", JsonValue.Num(st.DayCoins)); }
            if (st.Special.Length > 0) o.Set("special", JsonValue.Str(st.Special));
            if (st.Calm) o.Set("calm", JsonValue.Num(1));
            if (st.ChefGiven) o.Set("chefGiven", JsonValue.Num(1));
            if (st.Best.Count > 0) { JsonValue b = JsonValue.Obj(); var ks = new List<string>(st.Best.Keys); ks.Sort(StringComparer.Ordinal); foreach (string k in ks) b.Set(k, JsonValue.Num(st.Best[k])); o.Set("best", b); }
            if (st.Unlocked.Count > 0) { var items = new List<JsonValue>(); foreach (string x in st.Unlocked) items.Add(JsonValue.Str(x)); o.Set("unlocked", JsonValue.Arr(items)); }
            blob.Extra.Set(SaveKey, o);
        }
    }

    public sealed class Customer
    {
        public int Table, Guests;
        public Dish Dish; public Ing Ing; public Fr Amount;
        public Question Till, Extra;
    }

    /// <summary>REST20B: the shift, the stars, the 3-shifts-a-day cap and the coin pay, as pure functions (no Unity).</summary>
    public static class Rest20Rules
    {
        public const int CoinShiftsPerDay = 3, CustomersPerShift = 6;
        /// <summary>TEXT1 (advisor 110, decision 3): a full day of 3 paid shifts pays at most about 150 coins, a little under a venue session. An answer pays 2 coins first try, 1 with the hint, 0 after a miss
        /// (14 answers x 2 + the 15 star bonus = 43 a shift, 129 a day), and the day never pays more than <see cref="DayCoinCap"/>.</summary>
        public const int FirstTryCoins = 2, HintedCoins = 1, DayCoinCap = 150;
        public static int AnswerCoins(bool firstTry, bool hinted) { return firstTry ? FirstTryCoins : hinted ? HintedCoins : 0; }
        public static readonly string[] GreyDishes = { "fried_rice", "quesadilla", "tomato_pasta" };
        /// <summary>The table each customer sits at (index into the room's 6 tables, seats 2 2 4 4 4 6) and the guests that sit there.</summary>
        public static readonly int[] TableOf = { 3, 0, 2, 5, 4, 1 };
        public static readonly int[] GuestsOf = { 4, 2, 4, 6, 4, 2 };
        public static readonly int[] Seats = { 2, 2, 4, 4, 4, 6 };

        public static int Bonus(int stars) { return stars >= 3 ? 15 : stars == 2 ? 10 : 5; }

        /// <summary>1 star for a finished shift, 2 for most amounts right first try (60 percent), 3 for nearly all right with no hint (85 percent). Speed never changes stars.</summary>
        public static int StarsFor(int answers, int firstTry, int hinted)
        {
            if (answers <= 0) return 1;
            double r = firstTry / (double)answers;
            if (hinted == 0 && r >= 0.85) return 3;
            return r >= 0.6 ? 2 : 1;
        }

        /// <summary>True while this local day still pays: fewer than 3 coin shifts today.</summary>
        public static bool PaysToday(Rest20State st, string today) { return st.Day != today || st.DayShifts < CoinShiftsPerDay; }

        /// <summary>Ends a shift: stars and shifts always count; coins (the answer coins and the star bonus) only while the day still pays, through the purse the game already has (Fans.Coins). Returns the coins paid.</summary>
        public static int Finish(SaveBlob blob, Rest20State st, string today, int answerCoins, int stars)
        {
            if (st.Day != today) { st.Day = today; st.DayShifts = 0; st.DayCoins = 0; }
            int paid = 0;
            if (st.DayShifts < CoinShiftsPerDay)
            {
                paid = Math.Max(0, answerCoins) + Bonus(stars);
                paid = Math.Max(0, Math.Min(paid, DayCoinCap - st.DayCoins));
                st.DayShifts++; st.DayCoins += paid;
                if (blob != null) blob.Fans.Coins += paid;
            }
            st.Stars += stars; st.Shifts++;
            return paid;
        }

        /// <summary>Her level for a skill ("fm", "md", "dec", "ops") as 1 to 3; no record = 1.</summary>
        public static int LevelOf(SaveBlob blob, string skill)
        {
            SkillRecord r;
            if (blob != null && blob.Skills != null && blob.Skills.TryGetValue(skill, out r) && r != null) return Math.Max(1, Math.Min(3, r.Level));
            return 1;
        }

        /// <summary>BUILD25 switch: while the price line is off (Rest20Room.ShowTillPrices), the two bill questions that name no price cannot be answered from the screen, so they are not picked. false = as before.</summary>
        public static bool LeaveOutPricelessBills = true;
        public static bool LeftOut(Question q) { return LeaveOutPricelessBills && !Rest20Room.ShowTillPrices && (q.id == "rest.till.001" || q.id == "rest.till.003"); }

        /// <summary>A question of the kind at her level (or one below), the same one for the same seed; null when the file has none.</summary>
        public static Question Pick(Rest20Data d, string kind, int level, Random rnd)
        {
            var pool = new List<Question>();
            foreach (Question q in d.questions) if (q.kind == kind && q.level <= level && q.level >= level - 1 && !LeftOut(q)) pool.Add(q);
            if (pool.Count == 0) foreach (Question q in d.questions) if (q.kind == kind && q.level <= level && !LeftOut(q)) pool.Add(q);
            if (pool.Count == 0) return null;
            return pool[rnd.Next(pool.Count)];
        }

        /// <summary>The first ingredient from a rotating start whose scaled amount a child can measure, or null.</summary>
        public static Ing PickIng(Dish dish, int guests, int start, out Fr amount)
        {
            for (int k = 0; k < dish.ingredients.Count; k++)
            {
                Ing i = dish.ingredients[(start + k) % dish.ingredients.Count];
                Fr v = Rest20Questions.Scale(i, guests, dish.serves);
                if (Rest20Data.Measurable(v, i.unit)) { amount = v; return i; }
            }
            amount = Fr.Of(0); return null;
        }

        public static List<Customer> MakeShift(Rest20Data d, SaveBlob blob, int seed)
        {
            var rnd = new Random(seed);
            var l = new List<Customer>();
            for (int i = 0; i < CustomersPerShift; i++)
            {
                Dish dish = d.DishById(GreyDishes[i % GreyDishes.Length]);
                if (dish == null) dish = d.dishes[i % d.dishes.Count];
                var c = new Customer { Table = TableOf[i], Guests = GuestsOf[i], Dish = dish };
                c.Ing = PickIng(dish, c.Guests, i, out c.Amount);
                if (c.Ing == null) { c.Guests = 2; c.Ing = PickIng(dish, 2, i, out c.Amount); }
                c.Till = d.tillOn ? Pick(d, "till", LevelOf(blob, "dec"), rnd) : null;   // TEXT1: the till's own switch (cafe.till_questions), on by default
                if (i == 1) c.Extra = Pick(d, "measure", LevelOf(blob, "md"), rnd);
                if (i == 3) c.Extra = Pick(d, "clock", LevelOf(blob, "ops"), rnd);
                l.Add(c);
            }
            return l;
        }
    }
}
