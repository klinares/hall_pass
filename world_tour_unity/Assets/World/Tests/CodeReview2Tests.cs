using NUnit.Framework;
using WorldTour.World.Gameplay;

namespace WorldTour.World.Tests
{
    /// <summary>CR2: the held button and the stalled download.</summary>
    public class CodeReview2Tests
    {
        [SetUp] public void Fresh() { TapHold.Reset(); TapHold.On = true; StallWatch.On = true; }

        [Test]
        public void OnlyTheNamedButton_IsHeld_AndOnlyForAMoment()
        {
            Assert.IsFalse(TapHold.Blocks("Later", 5f));
            TapHold.Hold("Later", 5f);
            Assert.IsTrue(TapHold.Blocks("Later", 5.2f));
            Assert.IsFalse(TapHold.Blocks("Ok", 5.2f));
            Assert.IsFalse(TapHold.Blocks("Later", 5f + TapHold.Seconds + 0.01f));
            TapHold.On = false;
            Assert.IsFalse(TapHold.Blocks("Later", 5.2f));
            TapHold.On = true;
        }

        static bool Run(StallWatch w, double bytes, float seconds) { bool s = false; for (float t = 0f; t < seconds; t += 0.25f) s = w.Stalled(bytes, 0.25f); return s; }

        [Test]
        public void ADownloadThatMoves_IsNeverGivenUp_OneThatStopsIs()
        {
            var w = new StallWatch();
            for (int i = 1; i <= 20; i++) Assert.IsFalse(Run(w, i * 1000, 5f), "slow but moving");
            Assert.IsFalse(Run(w, 20000, StallWatch.Seconds - 6f));   // the last step above already stood still for almost 5 s
            Assert.IsTrue(Run(w, 20000, 7f));
        }

        [Test]
        public void NoByteAtAll_GetsLonger_AndSleepDoesNotCount()
        {
            var w = new StallWatch();
            Assert.IsFalse(Run(w, 0, StallWatch.Seconds + 5f));
            Assert.IsTrue(Run(w, 0, StallWatch.FirstSeconds));
            var w2 = new StallWatch();
            w2.Stalled(10, 0.1f);
            Assert.IsFalse(w2.Stalled(10, 3600f), "an hour asleep counts as half a second");
        }
    }
}
