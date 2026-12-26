using NUnit.Framework;
using UnityEngine;

namespace WorldTour.World.Characters12.Tests
{
    /// <summary>POL36: the dog's coat from behind.</summary>
    public class Pol36DogTests
    {
        [TearDown] public void TearDown() { DogCoat36.On = true; }

        [Test] public void Coat_IsLifted_ButStillBlack()
        {
            Color c = DogCoat36.Colour;
            Assert.Greater(c.r, 0.085f);
            Assert.Less(c.maxColorComponent, 0.17f, "still a black dog");
            Assert.Greater(DogCoat36.Rim, 0.5f);
            Assert.LessOrEqual(DogCoat36.Rim, 1f);
        }

        [Test] public void Off_IsTheOldCoat()
        {
            DogCoat36.On = false;
            Assert.AreEqual(new Color(0.085f, 0.078f, 0.09f), DogCoat36.Colour);
            Assert.AreEqual(0.5f, DogCoat36.Rim);
        }
    }
}
