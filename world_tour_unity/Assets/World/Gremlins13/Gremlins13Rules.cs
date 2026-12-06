using System;
using System.Collections.Generic;
using System.Globalization;
using WorldTour.Core.Tour;

namespace WorldTour.World.Gremlins13
{
    /// <summary>The three sizes of an everyday gremlin: size decides how many right answers finish it.</summary>
    public enum G13Size { Small = 0, Medium = 1, Large = 2 }

    /// <summary>What a boss answer did (see <see cref="Boss13Run.Answer"/>).</summary>
    public enum Boss13Event { Hit, PhaseDone, Found, Defeated }

    /// <summary>
    /// Stage 13 (BATTLE13): the plain rules of the battle system, no scene, no save and no clock in here, so they test in edit mode. Hit math by size (small 3, medium 4, large 5), the daily respawn
    /// (a cleared spot comes back the next real day; a clock that goes backwards never traps a spot), Bellatrix's once-per-battle bark, and the venue boss's phases (<see cref="Boss13Run"/>).
    /// </summary>
    public static class Gremlins13Rules
    {
        /// <summary>Right answers that finish an everyday gremlin of each size.</summary>
        public static int Hits(G13Size s) { return s == G13Size.Small ? 3 : s == G13Size.Medium ? 4 : 5; }

        /// <summary>The same for a Wirehead (kind "wire"): one more answer than a Fuzzball of its size.</summary>
        public static int Hits(G13Size s, bool wire) { return Hits(s) + (wire ? 1 : 0); }

        /// <summary>First-try hits are this many hit-steps, a hinted or late one is <see cref="LateSteps"/> (every right answer hits; the same math as the ornament thieves).</summary>
        public const int FirstSteps = 2, LateSteps = 1;
        public static int Steps(bool firstTry) { return firstTry ? FirstSteps : LateSteps; }
        /// <summary>The strength passed to the gremlin's Hit(): 1.0 for a first-try answer, 0.5 for a hinted or late one.</summary>
        public static float Strength(bool firstTry) { return Steps(firstTry) / (float)FirstSteps; }
        public static int HitsLeft(int left) { return left > 0 ? left - 1 : 0; }
        public static bool IsFinished(int hitsLeft) { return hitsLeft <= 0; }

        /// <summary>The coins one cleared gremlin drops (the "sparkle" it took comes back as a message, never as extra coins).</summary>
        public static int Coins(G13Size s) { return s == G13Size.Small ? 3 : s == G13Size.Medium ? 5 : 8; }

        /// <summary>How big each size looks on top of the art prefab's own scale.</summary>
        public static float Scale(G13Size s) { return s == G13Size.Small ? 0.8f : s == G13Size.Medium ? 1.0f : 1.3f; }
        /// <summary>The stand-in boss is the art prefab scaled up about 2x.</summary>
        public const float BossScale = 2.0f;

        public static G13Size ParseSize(string s)
        {
            string t = (s ?? "").Trim().ToLowerInvariant();
            return t == "large" ? G13Size.Large : t == "medium" ? G13Size.Medium : G13Size.Small;
        }

        // ---------- the off switch and the off setting ----------

        /// <summary>Why there are no gremlins: "switch" (the build's stage 13 word is off), "setting" (the gremlins row of the settings card), or "" when they are on.</summary>
        public static string OffReason(bool switchOn, bool settingOff) { return !switchOn ? "switch" : settingOff ? "setting" : ""; }

        // ---------- the daily respawn ----------

        /// <summary>Gremlins to a place: 2 to 4.</summary>
        public const int MinPerPlace = 2, MaxPerPlace = 4;

        /// <summary>The spots of <paramref name="place"/> cleared <paramref name="today"/> (bit n = spot n), 0 on any other day. A stamp from a LATER day than today (the clock went back) counts as another day: nothing is cleared.</summary>
        public static int ClearedMask(Grem13State s, string place, string today)
        {
            Grem13Place p = s != null ? s.Place(place, false) : null;
            if (p == null || string.IsNullOrEmpty(p.Day) || p.Day != today) return 0;
            return p.Mask;
        }

        public static bool IsCleared(Grem13State s, string place, int spot, string today)
        {
            return spot >= 0 && spot < 30 && (ClearedMask(s, place, today) & (1 << spot)) != 0;
        }

        /// <summary>Marks a spot cleared today and counts it. A stamp from another day is replaced (everything else of yesterday is back). Returns false (nothing changes) when it is already cleared today.</summary>
        public static bool Clear(Grem13State s, string place, int spot, string today)
        {
            if (s == null || string.IsNullOrEmpty(place) || spot < 0 || spot >= 30 || string.IsNullOrEmpty(today)) return false;
            Grem13Place p = s.Place(place, true);
            if (p.Day != today) { p.Day = today; p.Mask = 0; }
            int bit = 1 << spot;
            if ((p.Mask & bit) != 0) return false;
            p.Mask |= bit;
            p.Cleared++;
            return true;
        }

        /// <summary>The day <paramref name="days"/> after an ISO day ("2026-12-05"), or the same text when it is not a date.</summary>
        public static string AddDays(string iso, int days)
        {
            DateTime d;
            if (!DateTime.TryParseExact(iso ?? "", "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out d)) return iso;
            return d.AddDays(days).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        /// <summary>Spots (indices 0..count-1) that are NOT cleared today, in order.</summary>
        public static List<int> Alive(Grem13State s, string place, int count, string today)
        {
            var l = new List<int>();
            int mask = ClearedMask(s, place, today);
            for (int i = 0; i < count; i++) if ((mask & (1 << i)) == 0) l.Add(i);
            return l;
        }

        // ---------- the venue boss ----------

        /// <summary>Hits a boss takes: 8 to 10, in two or three phases.</summary>
        public const int BossMinHits = 8, BossMaxHits = 10;

        /// <summary>Whether a boss's phases make sense: two or three of them, every phase at least one answer, 8 to 10 hitting answers in all.</summary>
        public static bool BossPhasesOk(int[] answers)
        {
            if (answers == null || answers.Length < 2 || answers.Length > 3) return false;
            int sum = 0;
            foreach (int a in answers) { if (a < 1) return false; sum += a; }
            return sum >= BossMinHits && sum <= BossMaxHits;
        }

        /// <summary>
        /// Does the boss of a venue show up? It stands there until beaten, even once she has played the venue (it stays; the show does not scare it off)
        /// (the test hook forces it). With the gremlins off, none.
        /// </summary>
        public static bool BossAppears(Grem13State s, string venue, bool venueHasShows, bool gremlinsOff)
        {
            if (gremlinsOff || s == null) return false;
            if (s.Bosses.Contains(venue)) return false;
            return true;   // venueHasShows is kept in the signature for callers; the boss stays until beaten
        }
    }

    /// <summary>
    /// Bellatrix's bark, once per battle: it stuns the gremlin and shows a free hint. Plain state; the battle asks <see cref="TryUse"/> and does the show.
    /// </summary>
    public sealed class Bark13
    {
        public bool Used { get; private set; }
        /// <summary>True the first time in a battle, false after.</summary>
        public bool TryUse() { if (Used) return false; Used = true; return true; }
    }

    /// <summary>
    /// The phases of a venue boss. <c>answers</c> are the hitting answers per phase (2 or 3 phases, 8 to 10 in all). Between phases the boss hides behind an amp or prop and the next right
    /// answer only FINDS it (it does not hit, and counts as the "she answers once to find it" of the brief), then the next phase starts with the boss back at full size.
    /// </summary>
    public sealed class Boss13Run
    {
        readonly int[] _answers;
        int _phase, _left;
        bool _hidden, _defeated;

        public Boss13Run(int[] answers)
        {
            if (!Gremlins13Rules.BossPhasesOk(answers)) throw new ArgumentException("a boss has two or three phases and eight to ten hitting answers");
            _answers = (int[])answers.Clone();
            _phase = 0; _left = _answers[0];
        }

        public int Phases { get { return _answers.Length; } }
        /// <summary>The phase in play, 1 based.</summary>
        public int Phase { get { return _phase + 1; } }
        public int HitsLeftInPhase { get { return _hidden ? _answers[_phase] : _left; } }
        public bool Hidden { get { return _hidden; } }
        public bool Defeated { get { return _defeated; } }
        public int TotalHits { get { int n = 0; foreach (int a in _answers) n += a; return n; } }
        /// <summary>Hitting answers still to come in all (the unfinished phases).</summary>
        public int HitsLeftTotal { get { if (_defeated) return 0; int n = _hidden ? _answers[_phase] : _left; for (int i = _phase + 1; i < _answers.Length; i++) n += _answers[i]; return n; } }

        /// <summary>A right answer: finds the boss when it hides, else hits it. PhaseDone means that hit ended a phase (the boss now hides); Defeated the last one.</summary>
        public Boss13Event Answer()
        {
            if (_defeated) return Boss13Event.Defeated;
            if (_hidden) { _hidden = false; _left = _answers[_phase]; return Boss13Event.Found; }
            _left--;
            if (_left > 0) return Boss13Event.Hit;
            if (_phase == _answers.Length - 1) { _defeated = true; return Boss13Event.Defeated; }
            _phase++;
            _hidden = true;
            return Boss13Event.PhaseDone;
        }
    }
}
