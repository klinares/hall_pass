using NUnit.Framework;

namespace WorldTour.World.Bake22.Tests
{
    /// <summary>POL36: larger pastries in the street window, inside the same stretch of glass.</summary>
    public class Pol36WindowTests
    {
        [TearDown] public void TearDown() { BakeWindow36.Big = true; }

        [Test] public void NewestFour_NewestAtTheDoor_NoOverlap()
        {
            Assert.AreEqual(1, BakeWindow36.Count(1));
            Assert.AreEqual(4, BakeWindow36.Count(6));
            for (int i = 1; i < 4; i++) Assert.GreaterOrEqual(BakeWindow36.X(i - 1) - BakeWindow36.X(i), BakeWindow36.Width, "slot " + i);
            Assert.Greater(BakeWindow36.Width, BakeWindow.Width * 1.3f);
            Assert.Greater(BakeWindow36.Depth, BakeWindow.Depth * 1.15f);
        }

        [Test] public void StaysInTheSameStretchOfWindow()
        {
            float left = BakeWindow36.X(3) - BakeWindow36.Width * 0.5f, right = BakeWindow36.X(0) + BakeWindow36.Width * 0.5f;
            BakeWindow36.Big = false;
            float oldLeft = BakeWindow36.X(5) - BakeWindow36.Width * 0.5f, oldRight = BakeWindow36.X(0) + BakeWindow36.Width * 0.5f;
            Assert.GreaterOrEqual(left, oldLeft - 0.02f);
            Assert.LessOrEqual(right, oldRight + 0.02f);
        }

        [Test] public void Off_IsAsBefore()
        {
            BakeWindow36.Big = false;
            Assert.AreEqual(6, BakeWindow36.Count(6));
            Assert.AreEqual(BakeWindow.FirstX + 5 * BakeWindow.Slot, BakeWindow36.X(0), 1e-5f);
            Assert.AreEqual(BakeWindow.FirstX + 5 * BakeWindow.Slot * 0.5f, BakeWindow36.ShelfMid, 1e-5f);
            Assert.AreEqual(6 * BakeWindow.Slot, BakeWindow36.ShelfLength, 1e-5f);
            Assert.AreEqual(BakeWindow.Depth, BakeWindow36.Depth);
        }
    }
}
