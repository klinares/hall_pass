using NUnit.Framework;
using UnityEngine;

namespace WorldTour.World.Tests
{
    /// <summary>POL36: the door mat's letters and the cafe builder's numbers.</summary>
    public class Pol36BuildTests
    {
        [TearDown] public void TearDown() { DoorMat36.On = true; Pol36Build.CafeFront = true; }

        [Test] public void DoorMatLetters_StayOnTheFarHalfOfTheMat()
        {
            // built: centred on the mat at z -5; the letters are about 0.40 m tall; the screen ends near z -4.9, the coir starts at z -4.4
            Vector3 p = DoorMat36.TextPos(new Vector3(0f, 0.06f, 0f));
            float half = 0.5f * 0.40f * DoorMat36.TextScale, z = -5f + p.z;
            Assert.Greater(z - half, -4.9f);
            Assert.Less(z + half, -4.4f);
            Assert.AreEqual(0.06f, p.y);
        }

        [Test] public void DoorMat_OnlyInShopsAndHome_AndOffIsAsBuilt()
        {
            Assert.IsTrue(DoorMat36.Wants("Interior12_Pets"));
            Assert.IsTrue(DoorMat36.Wants("Home12"));
            Assert.IsFalse(DoorMat36.Wants("Hub12"));
            DoorMat36.On = false;
            Assert.IsFalse(DoorMat36.Wants("Home12"));
            Assert.AreEqual(Vector3.zero, DoorMat36.TextPos(Vector3.zero));
            Assert.AreEqual(1f, DoorMat36.TextScale);
        }

        [Test] public void CafeFrontBushes_AreLower_OnlyWhereTheyStandInFrontOfTheRoom()
        {
            Assert.Less(Pol36Build.BushSize(0), 0.32f);
            Assert.Less(Pol36Build.BushSize(1), 0.32f);
            Assert.AreEqual(0.32f, Pol36Build.BushSize(2));
            Assert.Greater(Pol36Build.TopCloth, 0f);
            Assert.Less(Pol36Build.TopCloth, 1f);
            Pol36Build.CafeFront = false;
            Assert.AreEqual(0.32f, Pol36Build.BushSize(0));
            Assert.AreEqual(1.32f, Pol36Build.FlowerY(0));
            Assert.AreEqual(0f, Pol36Build.TopCloth);
        }
    }
}
