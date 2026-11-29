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

        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { MixEnabled = false; TestKinds = null; }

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
            var d = new SubjectDeck(bank, l.Config, save, random) { KindPlan = TestKinds };
            return d.Available ? d : null;
        }

        /// <summary>The lab or library is open: the subject loaded and has a unit on.</summary>
        public static bool Open(string subject) { return Deck(subject, null, () => 0.5) != null; }

        /// <summary>A round of <paramref name="n"/> fresh subject songs.</summary>
        public static List<ShowItem> Round(SubjectDeck deck, int n, Func<double> random)
        {
            var items = new List<ShowItem>();
            for (int i = 0; i < n; i++) items.Add(deck.NewItem(Seed(random)));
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
            int n = 0;
            for (int i = 0; i < plan.Length; i++)
            {
                if (plan[i] == null) continue;
                items[i] = decks[plan[i]].NewItem(Seed(random));
                n++;
            }
            return n;
        }

        static long Seed(Func<double> random) { return (long)Math.Floor(random() * 2147483647.0); }
    }
}
