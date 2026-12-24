using NUnit.Framework;

namespace WorldTour.World.Dog16.Tests
{
    /// <summary>CR2: the club's timers and the typed questions on touch.</summary>
    public class CodeReview2Dog16Tests
    {
        [Test]
        public void Timers_StandUnderTheTurnCard_AndOverASleep()
        {
            Dog16Clock.On = true;
            Assert.AreEqual(0f, Dog16Clock.Held(0.02f, false));
            Assert.AreEqual(0.02f, Dog16Clock.Held(0.02f, true));
            Assert.AreEqual(40f, Dog16Clock.Held(40f, false));
            Dog16Clock.On = false;
            Assert.AreEqual(0f, Dog16Clock.Held(40f, true));
            Dog16Clock.On = true;
        }

        [Test]
        public void SwitchedOff_TouchLeavesTypedQuestionsOut_ADeskNever()
        {
            bool was = Dog16Answer.On;
            Dog16Answer.On = false;
            Assert.IsTrue(Dog16Answer.LeaveOut(true));
            Assert.IsFalse(Dog16Answer.LeaveOut(false));
            Assert.AreEqual("abc", Dog16Answer.Read("abc"), "no box: the typed text stands");
            Dog16Answer.On = was;
        }
    }
}
