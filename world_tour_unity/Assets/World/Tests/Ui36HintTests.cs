using NUnit.Framework;
using UnityEngine;
using WorldTour.World.Gameplay;

namespace WorldTour.World.Tests
{
    /// <summary>UI36: when the walking hint comes back.</summary>
    public class Ui36HintTests
    {
        static bool Stand(HintRest36 r, ref float t, float seconds, Vector3 at, bool busy = false)
        {
            bool up = false;
            for (float end = t + seconds; t < end; t += 0.1f) up = r.Step(t, at, busy);
            return up;
        }

        [Test]
        public void ComesBackAfterALongStand_AndGoesWhenSheWalks()
        {
            var r = new HintRest36(); float t = 0f;
            Assert.IsFalse(Stand(r, ref t, HintRest36.StillSeconds - 1f, Vector3.zero));
            Assert.IsTrue(Stand(r, ref t, 2f, Vector3.zero));
            Assert.IsFalse(Stand(r, ref t, 0.2f, new Vector3(2f, 0f, 0f)));
        }

        [Test]
        public void ACardOrATalkStartsTheWaitAgain()
        {
            var r = new HintRest36(); float t = 0f;
            Stand(r, ref t, HintRest36.StillSeconds - 1f, Vector3.zero);
            t += 5f;   // not called while a card is open
            Assert.IsFalse(Stand(r, ref t, 3f, Vector3.zero));
        }

        [Test]
        public void NeverOverTheFirstVisitHint()
        {
            var r = new HintRest36(); float t = 0f;
            Assert.IsFalse(Stand(r, ref t, HintRest36.StillSeconds + 5f, Vector3.zero, true));
        }
    }
}
