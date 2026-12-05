using System;
using System.Collections.Generic;
using WorldTour.Core.Progress;
using WorldTour.Core.Shows;
using WorldTour.Core.Subjects;
using WorldTour.Game.Data;

namespace WorldTour.Game.Show
{
    /// <summary>
    /// Phase 11B: science and social studies in shows. A <see cref="ShowRequest"/> whose ModeId is "science" or "social_studies" is a round of
    /// subject questions (the lab and the library: 5 by default); any other fresh show or gig has some of its songs swapped for subject questions by
    /// subjects_config.json's SHOW_MIX (<see cref="SubjectMix"/>), when <see cref="MixEnabled"/> is on. The world turns that on; it stays off in the
    /// 2D screens, the play-mode tests and under ?wt_test unless the page asks for it with wt_subjects, so the show suites that type math answers
    /// keep meeting only math.
    /// </summary>
    public static class SubjectPlay
    {
        /// <summary>Subject songs are mixed into fresh shows and gigs.</summary>
        public static bool MixEnabled;
        /// <summary>Test only (?wt_test&amp;wt_subj_kinds=1): a round asks each of the five kinds in turn, so one round shows them all.</summary>
        public static List<SubjectKind> TestKinds;

        /// <summary>12X.3: the Christmas season is on (Season12 sets it; Game cannot see the season). Off: no seasonal question, in any subject, is ever dealt.</summary>
        public static bool SeasonOn;
        /// <summary>12X.3 test hook (WorldGame.TestXmas "learn:force"): every question that can be seasonal is, while the season is on.</summary>
        public static bool ForceSeasonal;
        /// <summary>12X.3: the seasonal math questions asked so far, so the next show picks others first.</summary>
        public static readonly System.Collections.Generic.HashSet<string> MathUsed = new System.Collections.Generic.HashSet<string>();

        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { MixEnabled = false; TestKinds = null; SeasonOn = false; ForceSeasonal = false; MathUsed.Clear(); }

        /// <summary>12X.3: once per show and subject, how many of its questions were dealt as seasonal.</summary>
        public static void LogLearn(string subject, int seasonal, int of)
        {
            UnityEngine.Debug.Log("WT_XMAS learn subject=" + subject + " seasonal=" + seasonal + " of " + of);
        }

        /// <summary>12X.3: which of a subject's <paramref name="songs"/> positions ask a seasonal question: none with the season off or when the deck has none near her level.</summary>
        static System.Collections.Generic.HashSet<int> SeasonalSlots(SubjectDeck deck, int songs, Func<double> random)
        {
            var none = new System.Collections.Generic.HashSet<int>();
            if (!SeasonOn || deck == null || !deck.SeasonOn || !deck.SeasonalAvailable || songs <= 0) return none;
            if (!ForceSeasonal) return LearnSeason.Pick(songs, random);
            for (int i = 0; i < songs; i++) none.Add(i);
            return none;
        }

        /// <summary>"science" or "social_studies" for a subject round's mode id, else null.</summary>
        public static string SubjectOf(string modeId)
        {
            return modeId == SubjectFiles.Science || modeId == SubjectFiles.SocialStudies ? modeId : null;
        }

        /// <summary>A deck for the subject, or null when the subject did not load or every unit is off.</summary>
        public static SubjectDeck Deck(string subject, SaveBlob save, Func<double> random)
        {
            SubjectsLoad l = DataLoader.Subjects;
            SubjectBank bank = l != null ? l.Bank(subject) : null;
            if (bank == null) return null;
            var d = new SubjectDeck(bank, l.Config, save, random) { KindPlan = TestKinds, SeasonOn = SeasonOn };
            return d.Available ? d : null;
        }

        /// <summary>The lab or library is open: the subject loaded and has a unit on.</summary>
        public static bool Open(string subject) { return Deck(subject, null, () => 0.5) != null; }

        /// <summary>A round of <paramref name="n"/> fresh subject songs.</summary>
        public static List<ShowItem> Round(SubjectDeck deck, int n, Func<double> random)
        {
            var items = new List<ShowItem>();
            var seasonal = SeasonalSlots(deck, n, random);
            for (int i = 0; i < n; i++) items.Add(deck.NewItem(Seed(random), seasonal.Contains(i)));
            if (SeasonOn) LogLearn(deck.Subject, seasonal.Count, n);
            return items;
        }

        /// <summary>Swaps some songs of a fresh show for subject songs by the config's mix. Returns how many were swapped.</summary>
        public static int Mix(List<ShowItem> items, SaveBlob save, Func<double> random)
        {
            if (!MixEnabled || items == null || items.Count < 2) return 0;
            var decks = new Dictionary<string, SubjectDeck>();
            foreach (string s in SubjectFiles.Subjects) { SubjectDeck d = Deck(s, save, random); if (d != null) decks[s] = d; }
            if (decks.Count == 0) return 0;
            SubjectsConfig c = DataLoader.Subjects != null ? DataLoader.Subjects.Config : null;
            string[] plan = SubjectMix.Plan(items.Count, c, decks.Keys, random);
            // 12X.3: with the season on, which of each subject's songs ask a seasonal question (chosen first; with it off nothing is drawn, so the deal below is exactly as before)
            var flagged = new HashSet<int>();
            foreach (string s in SubjectFiles.Subjects)
            {
                if (!decks.ContainsKey(s)) continue;
                var at = new List<int>();
                for (int i = 0; i < plan.Length; i++) if (plan[i] == s) at.Add(i);
                if (at.Count == 0) continue;
                HashSet<int> seasonal = SeasonalSlots(decks[s], at.Count, random);
                foreach (int j in seasonal) flagged.Add(at[j]);
                if (SeasonOn) LogLearn(s, seasonal.Count, at.Count);
            }
            int n = 0;
            for (int i = 0; i < plan.Length; i++)
            {
                if (plan[i] == null) continue;
                items[i] = decks[plan[i]].NewItem(Seed(random), flagged.Contains(i));
                n++;
            }
            return n;
        }

        /// <summary>
        /// 12X.3: a math show's fresh songs, about one in five swapped for a seasonal question of the show's skill at her level (math_season.json, see MathSeasonFile)
        /// while the season is on. Returns how many were swapped. Logs "WT_XMAS learn subject=math seasonal= of ".
        /// </summary>
        public static int MixMath(List<ShowItem> items, string skill, int level, Func<double> random)
        {
            if (!SeasonOn || items == null || skill == null) return 0;
            WorldTour.Core.Maths.MathSeasonLoad l = DataLoader.MathSeason;
            if (l == null || l.Items.Count == 0) return 0;
            int songs = items.Count;
            int n = WorldTour.Core.Maths.MathSeasonFile.Mix(items, l.Items, skill, level, MathUsed, random, ForceSeasonal);
            LogLearn("math", n, songs);
            return n;
        }

        static long Seed(Func<double> random) { return (long)Math.Floor(random() * 2147483647.0); }
    }
}
