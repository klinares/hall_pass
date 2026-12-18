using System;
using System.Collections.Generic;
using WorldTour.Core.Maths.Gen;
using WorldTour.Core.Progress;
using WorldTour.Core.Shows;

namespace WorldTour.World.Steam15
{
    /// <summary>STEAM15L: what the Gear Works remembers, under ONE optional key of the save (<c>gear15</c> in SaveBlob.Extra, the cafe's <c>rest20</c> pattern). Empty = no key at all, so an old save, and a save that never played it, round-trip byte for byte.</summary>
    public sealed class GearState
    {
        public int Stars, Rounds, DayRounds, DayCoins;
        public string Day = "";
        public bool Calm;
        public bool IsEmpty { get { return Stars == 0 && Rounds == 0 && DayRounds == 0 && DayCoins == 0 && Day.Length == 0 && !Calm; } }
    }

    public static class Steam15GearSave
    {
        public const string SaveKey = "gear15";

        public static GearState Read(SaveBlob blob)
        {
            var s = new GearState();
            JsonValue v = blob != null && blob.Extra != null && blob.Extra.Kind == JsonKind.Object ? blob.Extra[SaveKey] : null;
            if (v == null || v.Kind != JsonKind.Object) return s;
            s.Stars = Num(v["stars"]); s.Rounds = Num(v["rounds"]); s.DayRounds = Num(v["dayRounds"]); s.DayCoins = Num(v["dayCoins"]);
            JsonValue d = v["day"]; s.Day = d != null && d.Kind == JsonKind.String ? d.String : "";
            s.Calm = Num(v["calm"]) > 0;
            return s;
        }

        static int Num(JsonValue j) { return j != null && j.Kind == JsonKind.Number ? (int)Math.Max(0, Math.Min(1000000, j.Number)) : (j != null && j.Kind == JsonKind.Bool && j.BoolValue ? 1 : 0); }

        public static void Write(SaveBlob blob, GearState st)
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
            o.Set("v", JsonValue.Num(1)); o.Set("stars", JsonValue.Num(st.Stars)); o.Set("rounds", JsonValue.Num(st.Rounds));
            if (st.Day.Length > 0) { o.Set("day", JsonValue.Str(st.Day)); o.Set("dayRounds", JsonValue.Num(st.DayRounds)); o.Set("dayCoins", JsonValue.Num(st.DayCoins)); }
            if (st.Calm) o.Set("calm", JsonValue.Num(1));
            blob.Extra.Set(SaveKey, o);
        }
    }

    /// <summary>STEAM15L: the round, the stars, the 3-rounds-a-day cap and the coin pay, as pure functions (no Unity), shaped like the cafe's Rest20Rules.</summary>
    public static class Steam15GearRules
    {
        public const int JobsPerRound = 6, CoinRoundsPerDay = 3;
        /// <summary>Like the cafe after the advisor's 110 answer, scaled to 6 jobs: a right answer pays 2 coins on the first try, 1 with a hint, 0 after a miss (12 a round at most), plus the star bonus 5/10/15: a round pays at most 27, a day of 3 paid rounds at most 81, and the day never pays more than <see cref="DayCoinCap"/>.</summary>
        public const int FirstTryCoins = 2, HintedCoins = 1, DayCoinCap = 50;
        /// <summary>The kinds of the six jobs, in order: a spread of direction, speed, turns and gear-picking, with the two middle kinds twice.</summary>
        public static readonly string[] Sequence = { "dir", "speed", "turns", "pick", "speed", "turns" };

        public static int AnswerCoins(bool firstTry, bool hinted) { return firstTry ? FirstTryCoins : hinted ? HintedCoins : 0; }
        public static int Bonus(int stars) { return stars >= 3 ? 15 : stars == 2 ? 10 : 5; }

        /// <summary>1 star for a finished round, 2 for most jobs right first try (60 percent), 3 for nearly all right with no hint (85 percent). Speed never changes stars.</summary>
        public static int StarsFor(int answers, int firstTry, int hinted)
        {
            if (answers <= 0) return 1;
            double r = firstTry / (double)answers;
            if (hinted == 0 && r >= 0.85) return 3;
            return r >= 0.6 ? 2 : 1;
        }

        /// <summary>True while this local day still pays: fewer than 3 coin rounds today.</summary>
        public static bool PaysToday(GearState st, string today) { return st.Day != today || (st.DayRounds < CoinRoundsPerDay && st.DayCoins < DayCoinCap); }

        /// <summary>True when a round was finished today (the noticeboard's tick).</summary>
        public static bool DoneToday(SaveBlob blob, string today) { GearState st = Steam15GearSave.Read(blob); return st.Day == today && st.DayRounds > 0; }

        /// <summary>Ends a round: stars and rounds always count; coins (the answer coins and the star bonus) only while the day still pays, through the purse the game already has (Fans.Coins). Returns the coins paid. DayRounds counts every round of the day (the tick), paid or not; DayCoins is what the day has paid.</summary>
        public static int Finish(SaveBlob blob, GearState st, string today, int answerCoins, int stars)
        {
            if (st.Day != today) { st.Day = today; st.DayRounds = 0; st.DayCoins = 0; }
            int paid = 0;
            if (st.DayRounds < CoinRoundsPerDay)
            {
                paid = Math.Max(0, answerCoins) + Bonus(stars);
                paid = Math.Max(0, Math.Min(paid, DayCoinCap - st.DayCoins));
                st.DayCoins += paid;
                if (blob != null) blob.Fans.Coins += paid;
            }
            st.DayRounds++; st.Stars += stars; st.Rounds++;
            return paid;
        }

        /// <summary>Her level for the activity's skill ("fm") as 1 to 3; no record = 1 (the cafe's rule).</summary>
        public static int LevelOf(SaveBlob blob)
        {
            SkillRecord r;
            if (blob != null && blob.Skills != null && blob.Skills.TryGetValue("fm", out r) && r != null) return Math.Max(1, Math.Min(3, r.Level));
            return 1;
        }

        /// <summary>A question of the kind at her level or one below (a child at level 1 gets level 0 and 1), not one in <paramref name="used"/>; null when the file has none left.</summary>
        public static GearQuestion Pick(Steam15GearData d, string kind, int level, Random rnd, ICollection<string> used, ICollection<string> avoid)
        {
            var pool = new List<GearQuestion>();
            foreach (GearQuestion q in d.Questions) if (q.kind == kind && q.level <= level && q.level >= level - 1 && !used.Contains(q.id) && (avoid == null || !avoid.Contains(q.id))) pool.Add(q);
            if (pool.Count == 0) foreach (GearQuestion q in d.Questions) if (q.kind == kind && q.level <= level && !used.Contains(q.id)) pool.Add(q);
            if (pool.Count == 0) foreach (GearQuestion q in d.Questions) if (q.kind == kind && !used.Contains(q.id)) pool.Add(q);
            if (pool.Count == 0) return null;
            return pool[rnd.Next(pool.Count)];
        }

        /// <summary>The six jobs of a round for the same seed and level (no question twice in a round; <paramref name="avoid"/> are last round's ids, left out when others are there).</summary>
        public static List<GearQuestion> MakeRound(Steam15GearData d, int level, int seed, ICollection<string> avoid)
        {
            var rnd = new Random(seed); var used = new HashSet<string>(); var l = new List<GearQuestion>();
            for (int i = 0; i < Math.Min(Sequence.Length, d.RoundJobs); i++)
            {
                GearQuestion q = Pick(d, Sequence[i], level, rnd, used, avoid);
                if (q == null) continue;
                used.Add(q.id); l.Add(q);
            }
            return l;
        }

        /// <summary>The choices of a question in a shuffled order that is the same for the same seed (the right one is not always first).</summary>
        public static List<string> Shuffled(GearQuestion q, int seed)
        {
            var l = new List<string>(q.choices); var rnd = new Random(seed);
            for (int i = l.Count - 1; i > 0; i--) { int j = rnd.Next(i + 1); string t = l[i]; l[i] = l[j]; l[j] = t; }
            return l;
        }
    }
}
