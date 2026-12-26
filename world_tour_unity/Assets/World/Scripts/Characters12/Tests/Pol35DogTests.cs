using NUnit.Framework;
using UnityEngine;

namespace WorldTour.World.Characters12.Tests
{
    /// <summary>POL35: sitting, the rump reaches the floor by the tip alone, so the shoulders keep their height.</summary>
    public class Pol35DogTests
    {
        [TearDown] public void TearDown() { DogSit35.On = true; }

        [Test] public void Sit_TipsUntilTheRumpReachesTheFloor()
        {
            // Dog12.JointPos at her design scale: the shoulders, the point of the buttock (Bella12Pose)
            var pivot = new Vector3(0f, 0.60f, -0.355f) * 0.66f;
            var rump = new Vector3(0f, 0.58f, 0.50f) * 0.66f;
            float a = DogSit35.Degrees(34f, pivot, rump, 0.03f);
            Assert.Greater(a, 36f); Assert.Less(a, 43f);
            float r = a * Mathf.Deg2Rad, dy = rump.y - pivot.y, dz = rump.z - pivot.z;
            Assert.AreEqual(0.03f, pivot.y + dy * Mathf.Cos(r) - dz * Mathf.Sin(r), 1e-3f, "no drop is left, so the shoulders stay up");
            DogSit35.On = false;
            Assert.AreEqual(34f, DogSit35.Degrees(34f, pivot, rump, 0.03f));
        }
    }
}
