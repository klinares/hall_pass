using NUnit.Framework;

namespace WorldTour.World.Rest20.Tests
{
    /// <summary>POL34: the cafe guest's pick of body and look.</summary>
    public sealed class Pol34CafeTests
    {
        [Test] public void GuestsOneAfterTheOtherDiffer()
        {
            for (int i = 0; i < 12; i++)
            {
                Assert.That(CafeGuest.Pick(i, 10, 3), Is.InRange(0, 9));
                Assert.AreNotEqual(CafeGuest.Pick(i, 10, 3), CafeGuest.Pick(i + 1, 10, 3));
                Assert.AreNotEqual(CafeGuest.Pick(i, 4, 1), CafeGuest.Pick(i + 1, 4, 1));
            }
            Assert.AreEqual(0, CafeGuest.Pick(5, 0, 3));
        }
    }
}
