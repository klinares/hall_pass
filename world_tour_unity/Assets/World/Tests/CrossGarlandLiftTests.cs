using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace WorldTour.World.Tests
{
    public class CrossGarlandLiftTests
    {
        [Test]
        public void TheGarlandsAcrossTheStreet_AreRaised_Once()
        {
            Vector3[] was = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/World/Season/Christmas/Meshes/xm_StringXmas_Street.asset").vertices, v = (Vector3[])was.Clone();
            Assert.Greater(CrossGarlandLift.Lift(v), 1000);
            for (int i = 0; i < v.Length; i++)
            {
                if (was[i].z > 11f && was[i].z < 14.5f) Assert.Greater(v[i].y, 3.2f, "the middle of the street is clear of the lens");
                if (was[i].z >= 16.55f || was[i].z <= 8.75f) Assert.AreEqual(was[i], v[i], "the garlands along the pavements stay");
            }
            Assert.AreEqual(0, CrossGarlandLift.Lift(v));
        }
    }
}
