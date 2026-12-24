using System.Collections.Generic;
using WorldTour.Core.Subjects;

namespace WorldTour.World.Dog16
{
    /// <summary>
    /// CR1: the club's typed (fill in) questions are read from a physical keyboard only. On a touch tablet no keyboard comes up, so they cannot be answered:
    /// there they are left out of rounds and ring walks (the study cards keep them). Off with <see cref="On"/>.
    /// </summary>
    public static class Dog16Askable
    {
        public static bool On = true;

        public static IList<SubjectQuestion> For(IList<SubjectQuestion> pool, bool touch)
        {
            if (!On || !touch) return pool;
            var keep = new List<SubjectQuestion>();
            foreach (SubjectQuestion q in pool) if (q.Kind != SubjectKind.FillIn) keep.Add(q);
            return keep.Count > 0 ? keep : pool;
        }
    }
}
