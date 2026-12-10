using NUnit.Framework;
using UnityEngine;

namespace WorldTour.World.Tests
{
    /// <summary>12.5 part 3 (EPROMPT): the one E arbiter. The pick, the 0.5 m rule that keeps a gremlin from winning a close call, a tie, the frame lag and the text over the winner.</summary>
    public class EArbiterTests
    {
        static void O(EArbiter a, int f, string id, float d, string verb, bool battle = false) { a.Offer(f, id, d, verb, Vector2.zero, battle); }

        [Test]
        public void NearestWins()
        {
            var a = new EArbiter();
            O(a, 10, "dog", 1.4f, "pet Waffles"); O(a, 10, "sticker", 1.0f, "take sticker"); O(a, 10, "folk", 2.0f, "talk");
            EArbiter.Entry e;
            Assert.IsTrue(a.Winner(11, out e));
            Assert.AreEqual("sticker", e.Id);
            Assert.AreEqual("E: take sticker", a.Text(11, "sticker", "sticker!"));
            Assert.AreEqual("Waffles", a.Text(11, "dog", "Waffles"), "a loser keeps its plain name");
        }

        [Test]
        public void TheWinnerIsOfTheLastCompletedFrame_NotTheOneStillBeingFilled()
        {
            var a = new EArbiter();
            O(a, 5, "dog", 2.0f, "pet Pip");
            O(a, 6, "sticker", 1.0f, "take sticker");   // frame 6: the sticker offers first, the dog has not yet: the winner asked for in frame 6 is still frame 5's
            Assert.IsTrue(a.Wins(6, "dog"));
            Assert.IsFalse(a.Wins(6, "sticker"));
            O(a, 6, "dog", 2.0f, "pet Pip");
            Assert.IsTrue(a.Wins(6, "dog"), "offers made later in the same frame do not change this frame's winner");
            Assert.IsTrue(a.Wins(7, "sticker"), "the next frame sees them");
        }

        [Test]
        public void NoOffersInTheLastFrame_NoWinner()
        {
            var a = new EArbiter();
            O(a, 5, "dog", 1.0f, "pet Pip");
            EArbiter.Entry e;
            Assert.IsFalse(a.Winner(8, out e), "an old frame does not decide");
            Assert.IsFalse(a.Wins(8, "dog"));
            Assert.AreEqual("Pip", a.Text(8, "dog", "Pip"));
        }

        [Test]
        public void ABattleLosesAnythingWithinHalfAMetre()
        {
            var a = new EArbiter();
            O(a, 1, "grem13", 2.0f, "jam battle", true); O(a, 1, "dog", 2.4f, "pet Pip");   // the dog is 0.4 m further: the dog wins
            Assert.IsTrue(a.Wins(2, "dog"));
            Assert.IsFalse(a.Wins(2, "grem13"));
            var b = new EArbiter();
            O(b, 1, "grem13", 2.0f, "jam battle", true); O(b, 1, "dog", 2.5f, "pet Pip");   // exactly 0.5 m: still the dog
            Assert.IsTrue(b.Wins(2, "dog"));
            var c = new EArbiter();
            O(c, 1, "grem13", 2.0f, "jam battle", true); O(c, 1, "dog", 2.6f, "pet Pip");   // 0.6 m further: the gremlin is clearly nearer
            Assert.IsTrue(c.Wins(2, "grem13"));
            Assert.AreEqual("E: jam battle", c.Text(2, "grem13", "gremlin"));
            Assert.AreEqual("gremlin", a.Text(2, "grem13", "gremlin"), "the gremlin's prompt waits until she steps closer");
        }

        [Test]
        public void ANearerOtherTargetStillWins_AndALoneBattleGetsE()
        {
            var a = new EArbiter();
            O(a, 1, "grem12", 1.0f, "jam battle", true); O(a, 1, "sticker", 0.9f, "take sticker");
            Assert.IsTrue(a.Wins(2, "sticker"));
            var b = new EArbiter();
            O(b, 1, "grem12", 1.0f, "jam battle", true);
            Assert.IsTrue(b.Wins(2, "grem12"), "alone, a gremlin gets E (and a click always starts it)");
        }

        [Test]
        public void ATieGoesToThePlainTargetThenTheId()
        {
            var a = new EArbiter();
            O(a, 1, "grem13", 1.0f, "jam battle", true); O(a, 1, "dog", 1.5f, "pet Pip");   // 1.0 + 0.5 == 1.5: a tie: the plain target wins
            Assert.IsTrue(a.Wins(2, "dog"));
            var c = new EArbiter();
            O(c, 1, "folk", 1.2f, "talk"); O(c, 1, "dog", 1.2f, "pet Pip");
            var d = new EArbiter();
            O(d, 1, "dog", 1.2f, "pet Pip"); O(d, 1, "folk", 1.2f, "talk");
            Assert.IsTrue(c.Wins(2, "dog"), "id order on an exact tie: dog before folk");
            Assert.IsTrue(d.Wins(2, "dog"), "the same whichever offered first");
        }

        [Test]
        public void ATwoBattleCallGoesToTheNearer()
        {
            var a = new EArbiter();
            O(a, 1, "grem13", 1.8f, "jam battle", true); O(a, 1, "grem12", 1.5f, "jam battle", true);
            Assert.IsTrue(a.Wins(2, "grem12"));
        }

        [Test]
        public void AutoStartWaitsForAnotherTargetWithinHalfAMetre()
        {
            var a = new EArbiter();
            O(a, 1, "grem13", 1.1f, "jam battle", true); O(a, 1, "dog", 1.5f, "pet Pip");
            Assert.IsTrue(a.OtherWithin(2, "grem13", 1.1f), "the dog is 0.4 m further: no automatic start");
            var b = new EArbiter();
            O(b, 1, "grem13", 1.1f, "jam battle", true); O(b, 1, "dog", 1.7f, "pet Pip");
            Assert.IsFalse(b.OtherWithin(2, "grem13", 1.1f), "0.6 m further: the gremlin may start");
            var c = new EArbiter();
            O(c, 1, "grem13", 1.1f, "jam battle", true); O(c, 1, "grem12", 1.2f, "jam battle", true);
            Assert.IsFalse(c.OtherWithin(2, "grem13", 1.1f), "another battle does not hold a battle back");
        }

        [Test]
        public void ASourceOffersOncePerFrame_TheNearerKept()
        {
            var a = new EArbiter();
            O(a, 1, "folk", 2.0f, "talk"); O(a, 1, "folk", 1.0f, "talk");
            EArbiter.Entry e;
            Assert.IsTrue(a.Winner(2, out e));
            Assert.AreEqual(1.0f, e.Dist, 1e-4f);
        }

        [Test]
        public void TheWinnerCallbackFiresOnlyOnAChange()
        {
            var a = new EArbiter();
            var log = new System.Collections.Generic.List<string>();
            a.WinnerChanged = w => log.Add(w);
            O(a, 1, "dog", 1.0f, "pet Pip");
            O(a, 2, "dog", 1.1f, "pet Pip");
            O(a, 3, "dog", 1.1f, "pet Pip");
            O(a, 4, "sticker", 0.5f, "take sticker");
            O(a, 5, "sticker", 0.5f, "take sticker");
            Assert.AreEqual(2, log.Count, string.Join(" ; ", log));
            StringAssert.StartsWith("dog|pet Pip", log[0]);
            StringAssert.StartsWith("sticker|take sticker", log[1]);
        }
    }
}
