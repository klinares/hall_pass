using NUnit.Framework;
using UnityEngine;

namespace WorldTour.World.Tests
{
    public class LifeTests
    {
        [Test]
        public void EnvelopeStartsAndEndsAtRest()
        {
            Assert.AreEqual(0f, LifeMath.Envelope(0f));
            Assert.AreEqual(0f, LifeMath.Envelope(1f));
            Assert.AreEqual(1f, LifeMath.Envelope(0.5f), 1e-4f);
        }

        [Test]
        public void StartAndStopTakeAboutAQuarterSecond()
        {
            float v = 0f; int frames = 0;
            while (v < 5f && frames < 100) { v = LifeMath.Ramp(v, 5f, 24f, 17f, 1f / 60f); frames++; }
            Assert.That(frames / 60f, Is.InRange(0.18f, 0.25f));
            frames = 0;
            while (v > 0f && frames < 100) { v = LifeMath.Ramp(v, 0f, 24f, 17f, 1f / 60f); frames++; }
            Assert.That(frames / 60f, Is.InRange(0.26f, 0.32f));
        }

        [Test]
        public void PawOnTheGroundGoesAsFastAsTheDog()
        {
            float w = LifeMath.GaitRate(1.2f, 0.25f, 30f, 100f);
            float stance = Mathf.PI / w;   // half a cycle
            Assert.AreEqual(2f * 0.25f * Mathf.Sin(30f * Mathf.Deg2Rad), 1.2f * stance, 1e-4f);
            Assert.AreEqual(0f, LifeMath.GaitRate(0f, 0.25f, 30f, 100f));
            Assert.AreEqual(26f, LifeMath.GaitRate(9f, 0.1f, 20f, 26f));
        }

        [Test]
        public void HeadTurnsOnlySoFar()
        {
            Vector2 look;
            Assert.IsTrue(LifeMath.Look(Vector3.forward, Vector3.up, new Vector3(2f, 1f, 2f), 100f, 30f, 20f, out look));
            Assert.AreEqual(30f, look.x, 1e-3f);
            Assert.IsTrue(look.y > -1e-3f && look.y < 1e-3f);
            Assert.IsFalse(LifeMath.Look(Vector3.forward, Vector3.up, new Vector3(0f, 1f, -2f), 100f, 60f, 20f, out look));
        }

        [Test]
        public void AGigAnswerAddsNoSecondMoveOverTheCheeringClip()
        {
            int n = LifeRoster.HappyCount;
            LifeRoster.Happy(true);
            Assert.IsTrue(LifeRoster.OwnClip);
            LifeRoster.Happy();
            Assert.IsFalse(LifeRoster.OwnClip);
            Assert.AreEqual(n + 2, LifeRoster.HappyCount);
        }

        [Test]
        public void SwitchesStopEverything()
        {
            bool on = LifeSwitch.On, reduced = LifeSwitch.Reduced;
            LifeSwitch.On = true; LifeSwitch.Reduced = true;
            Assert.IsFalse(LifeSwitch.Live(true));
            LifeSwitch.Reduced = false; LifeSwitch.On = false;
            Assert.IsFalse(LifeSwitch.Live(true));
            LifeSwitch.On = on; LifeSwitch.Reduced = reduced;
        }
    }
}
