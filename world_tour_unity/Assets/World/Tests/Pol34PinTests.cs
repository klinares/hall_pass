using NUnit.Framework;
using WorldTour.World.Gameplay;

namespace WorldTour.World.Tests
{
    /// <summary>POL34: prompt pins on a tablet.</summary>
    public sealed class Pol34PinTests
    {
        [Test] public void OnlyATouchDeviceRaisesASmallPin()
        {
            Assert.AreEqual(0.72f, PinSizeRule.Scale(0.72f, false));
            Assert.AreEqual(PinSizeRule.TouchFloor, PinSizeRule.Scale(0.72f, true));
            Assert.AreEqual(1f, PinSizeRule.Scale(1f, true));
            PinSizeRule.On = false;
            try { Assert.AreEqual(0.72f, PinSizeRule.Scale(0.72f, true)); }
            finally { PinSizeRule.On = true; }
        }

        [Test] public void APinIsMovedOffTheHudCornersAndOnlyThere()
        {
            var half = new UnityEngine.Vector2(80, 22);
            var canvas = new UnityEngine.Vector2(683, 384);
            var free = new UnityEngine.Vector2(0, 370);
            Assert.AreEqual(free, WorldUi.OffHud(free, half, canvas));
            UnityEngine.Vector2 right = WorldUi.OffHud(new UnityEngine.Vector2(575, 280), half, canvas);
            Assert.AreEqual(575f, right.x);
            Assert.AreEqual(384f - MarkerSize.RightH - 22f, right.y);
            UnityEngine.Vector2 left = WorldUi.OffHud(new UnityEngine.Vector2(-600, 370), half, canvas);
            Assert.AreEqual(384f - MarkerSize.LeftH - 22f, left.y);
        }
    }
}
