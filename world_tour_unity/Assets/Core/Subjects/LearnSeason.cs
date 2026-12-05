using System;
using System.Collections.Generic;

namespace WorldTour.Core.Subjects
{
    /// <summary>
    /// 12X.3: how many of a subject's songs in a show are seasonal while the season is on: one in five, the fraction rounded up by chance (5 songs: exactly 1;
    /// 1 song: a 20 percent chance). With the season off the share is zero and nothing seasonal is ever asked. The same rule serves science, social studies
    /// (<see cref="SubjectDeck.NewItem(long, bool)"/>) and math (<see cref="WorldTour.Core.Maths.MathSeasonFile"/>).
    /// </summary>
    public static class LearnSeason
    {
        /// <summary>About one question in five.</summary>
        public const double Share = 0.2;

        /// <summary>How many of <paramref name="songs"/> are seasonal.</summary>
        public static int Count(int songs, Func<double> random)
        {
            if (songs <= 0) return 0;
            double want = songs * Share;
            int n = (int)Math.Floor(want + 1e-9);
            if (random() < want - n) n++;
            return Math.Min(n, songs);
        }

        /// <summary>Which of the <paramref name="songs"/> positions (0 based) are seasonal, chosen at random.</summary>
        public static HashSet<int> Pick(int songs, Func<double> random)
        {
            var open = new List<int>();
            for (int i = 0; i < songs; i++) open.Add(i);
            var picked = new HashSet<int>();
            int count = Count(songs, random);
            for (int j = 0; j < count && open.Count > 0; j++)
            {
                int at = Math.Max(0, Math.Min(open.Count - 1, (int)Math.Floor(random() * open.Count)));
                picked.Add(open[at]);
                open.RemoveAt(at);
            }
            return picked;
        }
    }
}
