using NUnit.Framework;
using UnityEngine;

namespace WorldTour.World.Graphics.Tests
{
    /// <summary>Stage 21 (IPAD3): the pure maths of the touch controls.</summary>
    public sealed class TouchTests
    {
        [Test]
        public void StickIsZeroInsideTheDeadZone()
        {
            Assert.AreEqual(Vector2.zero, TouchMath.Stick(new Vector2(5f, 0f), 80f, TouchMath.DeadZone));
            Assert.AreEqual(Vector2.zero, TouchMath.Stick(new Vector2(0f, 11f), 80f, TouchMath.DeadZone));   // 11/80 = 0.1375 < 0.15
            Assert.AreEqual(Vector2.zero, TouchMath.Stick(Vector2.zero, 80f, TouchMath.DeadZone));
            Assert.AreEqual(Vector2.zero, TouchMath.Stick(new Vector2(10f, 10f), 0f, TouchMath.DeadZone), "no radius, no stick");
        }

        [Test]
        public void StickRisesFromZeroToOneAndKeepsItsDirection()
        {
            Vector2 half = TouchMath.Stick(new Vector2(0f, 46f), 80f, TouchMath.DeadZone);   // 0.575 -> (0.575-0.15)/0.85 = 0.5
            Assert.AreEqual(0.5f, half.magnitude, 0.01f);
            Assert.Greater(half.y, 0f); Assert.AreEqual(0f, half.x, 1e-4f);
            Vector2 full = TouchMath.Stick(new Vector2(-80f, 0f), 80f, TouchMath.DeadZone);
            Assert.AreEqual(1f, full.magnitude, 1e-3f); Assert.Less(full.x, 0f);
            Vector2 far = TouchMath.Stick(new Vector2(400f, 300f), 80f, TouchMath.DeadZone);   // a thumb well outside the ring is still just 1
            Assert.AreEqual(1f, far.magnitude, 1e-3f);
            Assert.AreEqual(0.8f, far.normalized.x, 1e-3f);
        }

        [Test]
        public void KnobStaysInsideTheRing()
        {
            Assert.AreEqual(new Vector2(30f, 0f), TouchMath.KnobOffset(new Vector2(30f, 0f), 78f));
            Assert.AreEqual(78f, TouchMath.KnobOffset(new Vector2(300f, 400f), 78f).magnitude, 1e-3f);
        }

        [Test]
        public void HitSizesReach44CssPoints()
        {
            Assert.AreEqual(44f, TouchMath.UnitsFor(44f, 1f), 1e-4f);
            Assert.AreEqual(45.2f, TouchMath.UnitsFor(44f, 0.974f), 0.05f);   // iPad Pro 11: one canvas unit covers about 0.974 CSS px
            Assert.AreEqual(0f, TouchMath.GrowPerSide(48f, 44f));
            Assert.AreEqual(0f, TouchMath.GrowPerSide(44f, 44f));
            Assert.AreEqual(6f, TouchMath.GrowPerSide(32f, 44f), 1e-4f);
            Assert.AreEqual(22f, TouchMath.GrowPerSide(0f, 44f), 1e-4f);
            Assert.AreEqual(TouchMath.MinTapCss, 44f);
        }

        [Test]
        public void MarginIsTheLargerOfComfortAndTheSafeInset()
        {
            Assert.AreEqual(36f, TouchMath.Margin(36f, 0f, 1f));
            Assert.AreEqual(60f, TouchMath.Margin(36f, 60f, 1f));
            Assert.AreEqual(36f, TouchMath.Margin(36f, 20f, 1f));
        }

        [Test]
        public void ATapIsShortAndStill()
        {
            Assert.IsTrue(TouchMath.IsTap(0.1f, 3f));
            Assert.IsFalse(TouchMath.IsTap(0.9f, 3f));
            Assert.IsFalse(TouchMath.IsTap(0.1f, 60f));
        }

        [Test]
        public void CircleAndOrientationTests()
        {
            Assert.IsTrue(TouchMath.InCircle(new Vector2(10, 10), new Vector2(0, 0), 15f));
            Assert.IsFalse(TouchMath.InCircle(new Vector2(20, 20), new Vector2(0, 0), 15f));
            Assert.IsTrue(TouchMath.IsPortrait(834, 1194));
            Assert.IsFalse(TouchMath.IsPortrait(1194, 834));
            Assert.IsFalse(TouchMath.IsPortrait(1000, 1000));
        }

        [Test]
        public void TouchModeFollowsTheUrlThenTheIpadProfile()
        {
            string why;
            Assert.IsFalse(TouchMode.Decide(null, false, out why)); Assert.AreEqual("desktop", why);   // desktop: no controls
            Assert.IsTrue(TouchMode.Decide(null, true, out why)); Assert.AreEqual("ipad", why);
            Assert.IsTrue(TouchMode.Decide("on", false, out why));
            Assert.IsFalse(TouchMode.Decide("off", true, out why));
            Assert.IsFalse(TouchMode.On, "edit mode is a desktop");
        }
    }
}
