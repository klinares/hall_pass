using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace WorldTour.World.Tests
{
    public class ArtJTests
    {
        [Test]
        public void HubStart_MovesNorth_UnlessBlockedOrOff()
        {
            var spawn = new Vector3(-3.1f, 0f, 5.4f);
            Assert.AreEqual(spawn.z + HubStart.North, HubStart.Spot(spawn, p => false).z, 1e-4f);
            Assert.AreEqual(spawn, HubStart.Spot(spawn, p => true));
            bool was = HubStart.On; HubStart.On = false;
            try { Assert.AreEqual(spawn, HubStart.Spot(spawn, p => false)); }
            finally { HubStart.On = was; }
        }

        [Test]
        public void Garlands_LinesAndNearPlane()
        {
            var lamps = new List<Vector3> { new Vector3(-6f, 1.8f, 8.4f), new Vector3(2f, 1.8f, 8.4f), new Vector3(30f, 1.8f, 8.4f) };
            var swags = GarlandGuard.Swags(lamps);
            Assert.AreEqual(5, swags.Count, "one south swag (the 28 m gap has none) and four across the street");
            Assert.AreEqual(0f, GarlandGuard.Distance(new Vector3(-2f, 3.35f - 0.6f, 8.55f), swags), 0.02f, "the middle of the sag");
            Assert.Greater(GarlandGuard.Distance(new Vector3(-3f, 2.5f, 0f), swags), GarlandGuard.Reach);
            Assert.AreEqual(0.3f, GarlandGuard.Near(5f, 4.9f, 0.3f), 1e-4f, "far from a garland: unchanged");
            Assert.AreEqual(1.0f, GarlandGuard.Near(0.4f, 4.9f, 0.3f), 1e-4f);
            Assert.AreEqual(0.3f, GarlandGuard.Near(0.4f, 1.4f, 0.3f), 1e-4f, "lens close to her: never clip her");
            Assert.LessOrEqual(GarlandGuard.Near(1.9f, 9f, 0.3f), GarlandGuard.MaxNear);
        }

        [Test]
        public void StringLights_TheWireByTheCafe()
        {
            // where the lens stood when the bulbs filled the picture in front of the cafe (BUILD26)
            var lens = new Vector3(-32.9f, 2.9f, 11.83f);
            float d = GarlandGuard.Distance(lens, GarlandGuard.Strings());
            Assert.Less(d, 0.8f);
            Assert.AreEqual(d + GarlandGuard.StringPast, GarlandGuard.Near(d, 7f, 0.3f, GarlandGuard.StringPast), 1e-4f);   // past the wire, well short of her
        }

        [Test]
        public void ShelterGlass_PicksOnlyThePlazaPane()
        {
            var b = new Bounds(ShelterGlass.PaneCentre, new Vector3(3.5f, 2.2f, 0.03f));
            Assert.IsTrue(ShelterGlass.Matches("t12_glass_shop_night", b));
            Assert.IsFalse(ShelterGlass.Matches("t12_iron", b));
            Assert.IsFalse(ShelterGlass.Matches("t12_glass_shop", new Bounds(Vector3.zero, Vector3.one)));
        }

        [Test]
        public void Tree_PiecesFadeAsOne_ByName()
        {
            foreach (string n in new[] { "Fade12_XmasTree_Body", "Fade12_XmasTree_S1", "Fade12_XmasTree_S6", "Fade12_XmasTree_Presents" }) Assert.IsTrue(FollowCamera.InTree(n), n);
            Assert.IsFalse(FollowCamera.InTree("XmasTree_Halo"));
            Assert.IsFalse(FollowCamera.InTree("Fade12_Lamp_01"));
        }
    }
}
