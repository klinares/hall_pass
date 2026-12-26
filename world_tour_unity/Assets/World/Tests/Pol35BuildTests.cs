using NUnit.Framework;
using UnityEngine;

namespace WorldTour.World.Tests
{
    /// <summary>POL35: the builders' numbers. The signs are clear of the curtain and the lamp; the bollard's bands are on the bollard.</summary>
    public class Pol35BuildTests
    {
        [TearDown] public void TearDown() { Pol35Build.SignsClear = true; }

        [Test] public void MusicSign_EndsBeforeTheStageCurtain()
        {
            Assert.LessOrEqual(Pol35Build.SignX("music", 0f) + Pol35Build.SignWidth * 0.5f, Pol35Build.CurtainX);
            Assert.AreEqual(0f, Pol35Build.SignX("pets", 0f));
            Pol35Build.SignsClear = false;
            Assert.AreEqual(0f, Pol35Build.SignX("music", 0f));
        }

        // the arrival view of a shop, fitted to the BUILD32 pictures (1366 x 768, fov 44): the screen column of a point
        static float Column(float x, float y, float z)
        {
            const float camY = 2.75f, camZ = -8.26f, tilt = 16.55f * Mathf.Deg2Rad;
            return 683f + 950f * x / ((z - camZ) * Mathf.Cos(tilt) - (y - camY) * Mathf.Sin(tilt));
        }

        [Test] public void PetsLamp_HangsBesideTheSignNotInFrontOfIt()
        {
            float signRight = Column(Pol35Build.SignWidth * 0.5f + 0.08f, 3.55f, 6.4f);
            Assert.Greater(Column(Pol35Build.PetsPendantX - 0.3f, 3.25f, 2.8f), signRight);
            Pol35Build.SignsClear = false;
            Assert.Less(Column(Pol35Build.PetsPendantX - 0.3f, 3.25f, 2.8f), signRight, "where it was");
        }

        [Test] public void BollardBands_AreOnTheBollard()
        {
            Assert.Less(Pol35Build.BandLow, Pol35Build.BandHigh);
            Assert.Less(Pol35Build.BandHigh, Pol35Build.CapLow);
            Assert.Less(Pol35Build.CapHigh, 1.03f);
        }
    }
}
