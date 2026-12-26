using NUnit.Framework;
using UnityEngine;
using WorldTour.World.Gameplay;

namespace WorldTour.World.Tests
{
    /// <summary>A click anywhere on a townsperson's body is that townsperson's.</summary>
    public class HubClickTests
    {
        [Test]
        public void TheWholeBodyCounts()
        {
            Vector2 low = new Vector2(500f, 100f), high = new Vector2(500f, 300f);
            Assert.AreEqual(0f, HubGame.BodyDistance(new Vector2(500f, 200f), low, high), 0.01f, "the middle of the body");
            Assert.AreEqual(30f, HubGame.BodyDistance(new Vector2(530f, 150f), low, high), 0.01f, "beside the body");
            Assert.AreEqual(50f, HubGame.BodyDistance(new Vector2(500f, 350f), low, high), 0.01f, "above the head");
            Assert.AreEqual(5f, HubGame.BodyDistance(new Vector2(503f, 104f), low, low), 0.01f, "a body with no height on screen");
        }
    }
}
