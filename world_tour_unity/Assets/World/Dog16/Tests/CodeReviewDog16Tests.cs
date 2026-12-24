using System.Collections.Generic;
using NUnit.Framework;
using WorldTour.Core.Subjects;

namespace WorldTour.World.Dog16.Tests
{
    /// <summary>CR1: no typed question on a touch tablet.</summary>
    public class CodeReviewDog16Tests
    {
        static SubjectQuestion Q(SubjectKind k) { return new SubjectQuestion { Kind = k }; }

        [Test]
        public void Touch_LeavesOutTypedQuestions_ADeskKeepsThem()
        {
            Dog16Askable.On = true;
            var pool = new List<SubjectQuestion> { Q(SubjectKind.Choice), Q(SubjectKind.FillIn), Q(SubjectKind.Order) };
            Assert.AreSame(pool, Dog16Askable.For(pool, false));
            IList<SubjectQuestion> touch = Dog16Askable.For(pool, true);
            Assert.AreEqual(2, touch.Count);
            foreach (SubjectQuestion q in touch) Assert.AreNotEqual(SubjectKind.FillIn, q.Kind);
            Assert.AreEqual(3, pool.Count, "the pool itself is not changed");
        }
    }
}
