using NUnit.Framework;
using WorldTour.World.Gameplay;

namespace WorldTour.World.Tests
{
    /// <summary>CR1: the card keys and the double tap guard.</summary>
    public class CodeReviewTests
    {
        [SetUp] public void Fresh() { CardKeys.Reset(); TapGuard.Reset(); CardKeys.On = true; TapGuard.On = true; }
        [TearDown] public void Clean() { CardKeys.Reset(); TapGuard.Reset(); }

        [Test]
        public void StayOnEscape_HoldsForTheNextCardOnly()
        {
            CardKeys.Opened();
            Assert.IsFalse(CardKeys.StayOpen);
            CardKeys.StayOnEscape();
            Assert.IsFalse(CardKeys.StayOpen, "not before the card opens");
            CardKeys.Opened();
            Assert.IsTrue(CardKeys.StayOpen);
            CardKeys.Opened();
            Assert.IsFalse(CardKeys.StayOpen, "the card after it closes with Escape again");
        }

        [Test]
        public void Keys_AreHeld_OnlyWhileSheTypes()
        {
            Assert.IsFalse(CardKeys.Held);
            bool typing = true;
            CardKeys.Typing = () => typing;
            Assert.IsTrue(CardKeys.Held);
            typing = false;
            Assert.IsFalse(CardKeys.Held);
            typing = true; CardKeys.On = false;
            Assert.IsFalse(CardKeys.Held, "switched off");
            CardKeys.On = true;
        }

        [Test]
        public void ADoubleTap_BuysOnce_ALaterTapBuysAgain()
        {
            Assert.IsTrue(TapGuard.Once("buy:chair", 10f));
            Assert.IsFalse(TapGuard.Once("buy:chair", 10.3f));
            Assert.IsTrue(TapGuard.Once("buy:lamp", 10.3f), "another thing is not held back");
            Assert.IsTrue(TapGuard.Once("buy:chair", 10f + TapGuard.Window + 0.01f));
        }
    }
}
