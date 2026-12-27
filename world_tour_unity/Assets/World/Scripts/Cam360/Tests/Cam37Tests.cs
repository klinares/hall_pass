using NUnit.Framework;
using UnityEngine;

namespace WorldTour.World.CamTests
{
    public class Cam37Tests
    {
        static readonly Vector3 Town = new Vector3(0f, 6.6f, -11.4f);
        static readonly Vector3 Room = new Vector3(0f, 6.0f, -9.6f);

        static void Near(Vector3 a, Vector3 b, float tol = 0.001f) { Assert.That((a - b).magnitude, Is.LessThan(tol), a + " against " + b); }

        [Test]
        public void TheStandardViewIsThePlacesOwnOffset()
        {
            foreach (var std in new[] { Town, Room, new Vector3(0f, 6.2f, -9.8f) })
            {
                Near(Cam37Math.Offset(std, 0f, 0f, 1f), std);
                Assert.AreEqual(0f, Cam37Math.Pivot(std, 0f, 1f));
                Assert.AreEqual(0f, Cam37Math.Heading(std), 0.001f);
            }
        }

        [Test]
        public void ItTurnsAllTheWayRoundWithNoCap()
        {
            for (float yaw = -720f; yaw <= 720f; yaw += 15f)
            {
                Vector3 o = Cam37Math.Offset(Town, yaw, 0f, 1f);
                Assert.AreEqual(Town.magnitude, o.magnitude, 0.001f);
                Assert.AreEqual(Town.y, o.y, 0.001f);
                Assert.AreEqual(0f, Mathf.DeltaAngle(Cam37Math.Heading(o), yaw), 0.01f);
            }
        }

        [Test]
        public void TiltAndZoomHaveTheSameRangeEverywhereAndNeverGoUnderTheFloor()
        {
            foreach (var std in new[] { Town, Room })
            {
                var l = Cam37Math.Limits(std, Cam37Math.WideStandard);
                Assert.AreEqual(180f, l.Yaw);
                foreach (float pitch in new[] { -l.PitchDown, 0f, l.PitchUp })
                    foreach (float zoom in new[] { l.ZoomIn, 1f, l.ZoomOut })
                    {
                        Vector3 o = Cam37Math.Offset(std, 33f, pitch, zoom);
                        float y = Cam37Math.Pivot(std, pitch, zoom) + o.y;
                        Assert.That(y, Is.GreaterThan(1.2f), "lens height at pitch " + pitch + " zoom " + zoom);
                    }
                Assert.AreEqual(Cam37Math.NearDist, Cam37Math.Offset(std, 0f, 0f, l.ZoomIn).magnitude, 0.01f);
                Assert.AreEqual(Cam37Math.WideStandard, Cam37Math.Offset(std, 0f, 0f, l.ZoomOut).magnitude, 0.01f);
                Assert.AreEqual(Cam37Math.ElevMax, Cam37Math.Elevation(Cam37Math.Offset(std, 0f, l.PitchUp, 1f)), 0.01f);
                Assert.AreEqual(Cam37Math.ElevMin, Cam37Math.Elevation(Cam37Math.Offset(std, 0f, -l.PitchDown, 1f)), 0.01f);
                Assert.AreEqual(Cam37Math.PivotUp, Cam37Math.Pivot(std, 0f, l.ZoomIn), 0.001f);
            }
        }

        [Test]
        public void TheLensStaysOnHerSideOfEveryWallOfABox()
        {
            var g = LookMath.Box("test", 6f, 6f);
            var l = Cam37Math.Limits(Room, Cam37Math.WideStandard);
            foreach (var her in new[] { new Vector3(0f, 0f, 0f), new Vector3(5f, 0f, 5f), new Vector3(-5f, 0f, 2f) })
                for (float yaw = 0f; yaw < 360f; yaw += 10f)
                    foreach (float zoom in new[] { l.ZoomIn, 1f, l.ZoomOut })
                    {
                        Vector3 head = her + Vector3.up * 1.5f;
                        Vector3 lens = her + Cam37Math.Offset(Room, yaw, 0f, zoom) + Vector3.up * Cam37Math.Pivot(Room, 0f, zoom);
                        float t = Cam360.ClearTarget(g, head, lens);
                        Vector3 p = head + (lens - head) * t;
                        if ((p - head).magnitude > 1.35f) Assert.IsFalse(g.Solid(p.x, p.y, p.z, 0f), "lens in a wall: her " + her + " yaw " + yaw + " zoom " + zoom + " at " + p);
                    }
        }

        // ---------- follow ----------

        static float Walk(Cam37Follow f, float seconds, float heading, ref float yaw, bool allowed = true, bool walking = true)
        {
            float most = 0f;
            for (float t = 0f; t < seconds; t += 0.02f)
            {
                float d = f.Step(0.02f, walking, heading, yaw, heading, allowed);
                yaw += d; most = Mathf.Max(most, Mathf.Abs(d));
            }
            return most;
        }

        [Test]
        public void AsSheWalksTheViewComesBehindHerGently()
        {
            var f = new Cam37Follow(); float yaw = 0f;
            float most = Walk(f, 8f, 90f, ref yaw);
            Assert.AreEqual(90f, yaw, 1.5f);
            Assert.That(most, Is.LessThanOrEqualTo(Cam37Follow.MaxRate * 0.02f + 0.001f));
        }

        [Test]
        public void WalkingTowardsTheCameraItGoesRoundOneWayOnly()
        {
            var f = new Cam37Follow(); float yaw = 0f, last = 0f; int back = 0;
            for (int i = 0; i < 600; i++) { yaw += f.Step(0.02f, true, 178f, yaw, 178f, true); if (i > 80 && Mathf.Abs(Mathf.DeltaAngle(last, yaw)) > 0f && Mathf.DeltaAngle(last, yaw) < 0f && Mathf.Abs(Mathf.DeltaAngle(yaw, 178f)) > 5f) back++; last = yaw; }
            Assert.AreEqual(0f, Mathf.DeltaAngle(yaw, 178f), 1.5f);
            Assert.AreEqual(0, back);
        }

        [Test]
        public void SmallSidestepsAndAStandingViewNeverSwing()
        {
            var f = new Cam37Follow(); float yaw = 0f;
            for (int i = 0; i < 20; i++) Walk(f, 0.4f, i % 2 == 0 ? 90f : -90f, ref yaw);
            Assert.AreEqual(0f, yaw);
            Walk(f, 1f, 15f, ref yaw); Walk(f, 3f, 15f, ref yaw);
            Assert.AreEqual(0f, yaw, "15 degrees off is close enough");
            Walk(f, 6f, 90f, ref yaw, true, false);
            Assert.AreEqual(0f, yaw, "standing");
        }

        [Test]
        public void AViewSetByHandStaysWhileSheStandsAndForSomeSecondsOfWalking()
        {
            var f = new Cam37Follow(); float yaw = 0f;
            f.Hand();
            Walk(f, 30f, 90f, ref yaw, true, false);
            Walk(f, Cam37Follow.HoldWalkSeconds - 0.2f, 90f, ref yaw);
            Assert.AreEqual(0f, yaw);
            Walk(f, 6f, 90f, ref yaw);
            Assert.AreEqual(90f, yaw, 1.5f);
        }

        [Test]
        public void ReducedMotionNeverTurnsByItself()
        {
            var f = new Cam37Follow(); float yaw = 0f;
            Walk(f, 10f, 120f, ref yaw, false);
            Assert.AreEqual(0f, yaw);
        }

        // ---------- keys ----------

        [Test]
        public void KeysAreRelativeToTheCameraAndAHeldKeyDoesNotBendWithTheFollow()
        {
            var k = new Cam37Keys();
            Near(k.Dir(Vector2.up, 90f, 1), new Vector3(1f, 0f, 0f), 0.01f);
            Near(k.Dir(Vector2.up, 130f, 2), new Vector3(1f, 0f, 0f), 0.01f);   // the camera came round by itself
            k.HandTurned(90f);
            Near(k.Dir(Vector2.up, 130f, 3), new Vector3(0f, 0f, -1f), 0.01f);  // turned by hand: the walk turns with it
            Near(k.Dir(Vector2.up, 0f, 20), Vector3.forward, 0.01f);            // pressed again: the camera as it is now
        }

        [Test]
        public void PeopleInTheWayOfTheLensAreFoundAndTheOneSheTalksToIsNot()
        {
            Vector3 her = Vector3.zero, lens = new Vector3(0f, 2.5f, -6f);
            Assert.IsTrue(Cam37Math.PersonInWay(lens, her, new Vector3(0.2f, 0f, -3f), false));
            Assert.IsFalse(Cam37Math.PersonInWay(lens, her, new Vector3(0f, 0f, -0.4f), false), "right beside her");
            Assert.IsFalse(Cam37Math.PersonInWay(lens, her, new Vector3(0f, 0f, 2f), false), "beyond her");
            Assert.IsFalse(Cam37Math.PersonInWay(lens, her, new Vector3(2f, 0f, -3f), false), "off the line");
            Assert.IsFalse(Cam37Math.PersonInWay(new Vector3(0f, 8f, -14f), her, new Vector3(0f, 0f, -9f), false), "the lens looks over them");
        }

        // ---------- BUILD37 round 2: walls outdoors, rooms ----------

        /// <summary>A wall across z = -2.5 (everything from 1 m up to 1 + layers) 40 m wide, behind her.</summary>
        static Cam360Set.VoxelGrid Wall(int layers, int j = 17)
        {
            var g = new Cam360Set.VoxelGrid { scene = "t", x0 = -20f, z0 = -20f, cell = 1f, w = 40, h = 40, occ = new uint[1600] };
            uint bits = layers >= 32 ? 0xFFFFFFFFu : (1u << layers) - 1u;
            for (int i = 0; i < 40; i++) g.occ[i + j * 40] = bits;
            return g;
        }
        static readonly Vector3 Head = new Vector3(0f, 1.5f, 0f), Lens = new Vector3(0f, 2.5f, -6f);

        [Test]
        public void WithNothingInTheWayTheLensIsNotMoved()
        {
            var f = Cam37Math.Settle(Wall(32, 2), Head, Lens);
            Assert.AreEqual(0f, f.Lift); Assert.AreEqual(1f, f.Share); Assert.IsFalse(f.Through);
            Assert.AreEqual(1f, Cam37Math.Settle(null, Head, Lens).Share);
        }

        [Test]
        public void ALowWallIsLookedOverByASmallRiseNotByComingIn()
        {
            var g = Wall(2, 16);   // z -4..-3, up to 3 m
            var f = Cam37Math.Settle(g, Head, Lens);
            Assert.IsFalse(f.Through);
            Assert.That((Lens - Head).magnitude * f.Share, Is.GreaterThanOrEqualTo(Cam37Math.NearMin - 0.01f));
            Assert.That(Cam37Math.Elevation(Cam360.Move(Head, Lens, new Vector2(0f, f.Lift)) - Head), Is.LessThanOrEqualTo(Cam37Math.ElevComfort + 0.01f));
        }

        [Test]
        public void AHighWallNeverBringsTheLensUnderTheMinimumOrLookingSteeplyDown()
        {
            for (int j = 10; j <= 19; j++)
            {
                var f = Cam37Math.Settle(Wall(32, j), Head, Lens);
                float d = (Lens - Head).magnitude * f.Share;
                Assert.That(d, Is.GreaterThanOrEqualTo(Cam37Math.NearMin - 0.01f), "wall row " + j);
                Assert.That(Cam37Math.Elevation(Cam360.Move(Head, Lens, new Vector2(0f, f.Lift)) - Head), Is.LessThanOrEqualTo(Cam37Math.ElevComfort + 0.01f));
                if (f.Through) Assert.That(f.Wall, Is.LessThan(Cam37Math.NearMin));
            }
            Assert.IsTrue(Cam37Math.Settle(Wall(32, 18), Head, Lens).Through, "her back to a house: the lens passes through it");
        }

        [Test]
        public void AZoomSheChoseCloserThanTheMinimumIsKept()
        {
            Vector3 near = Head + (Lens - Head).normalized * 2.6f;
            var f = Cam37Math.Settle(Wall(32, 19), Head, near);
            Assert.AreEqual(1f, f.Share, 0.001f);
        }

        [Test]
        public void APulledInLensFramesHerWholeAndNeverStepsAtTheChange()
        {
            Vector3 lensStd = new Vector3(0f, 2.5f, -6f), feet = Vector3.zero;
            float same = Cam37Math.FramePitch(lensStd, -lensStd, lensStd, feet);
            Assert.AreEqual(Mathf.Atan2(2.5f, 6f) * Mathf.Rad2Deg, same, 0.01f);
            foreach (float share in new[] { 0.95f, 0.8f, 0.66f })
            {
                Vector3 pos = Head + (lensStd - Head) * share;
                float p = Cam37Math.FramePitch(lensStd, -lensStd, pos, feet), flat = Mathf.Abs(pos.z);
                float toFeet = Mathf.Atan2(pos.y, flat) * Mathf.Rad2Deg, toHead = Mathf.Atan2(pos.y - 1.75f, flat) * Mathf.Rad2Deg;
                Assert.That(p, Is.LessThan(30f), "not looking down at " + share);
                Assert.That(toFeet - p, Is.LessThan(22f), "feet in a 44 degree view at " + share);
                Assert.That(p - toHead, Is.LessThan(22f), "head in view at " + share);
            }
        }

        [Test]
        public void RoomsAreTheOnesWhoseWallsAreDrawnFromInside()
        {
            foreach (var p in new[] { "Interior12_Boutique", "Home12", "Rest20", "Dog16", "Bake22" }) Assert.IsTrue(Cam37Math.IsRoomPlace(p), p);
            foreach (var p in new[] { "Hub12", "Street125_coffee", "Place_Rec12", "Steam15", null }) Assert.IsFalse(Cam37Math.IsRoomPlace(p), p);
        }

        [Test]
        public void OnlyOutsideFacesOfSideAndBackWallsAreCut()
        {
            System.Func<Vector3, Vector3, bool> cut = (c, n) => Cam37Math.Outward(c, n, -6f, 6f, -6.3f, 6f, 4f);
            Assert.IsTrue(cut(new Vector3(-6.3f, 2f, 0f), Vector3.left));
            Assert.IsTrue(cut(new Vector3(6.3f, 2f, 0f), Vector3.right));
            Assert.IsTrue(cut(new Vector3(0f, 2f, 6.3f), Vector3.forward));
            Assert.IsFalse(cut(new Vector3(-6f, 2f, 0f), Vector3.right), "the face the room sees");
            Assert.IsFalse(cut(new Vector3(0f, 2f, 6f), Vector3.back));
            Assert.IsFalse(cut(new Vector3(-2f, 1f, 0f), Vector3.left), "furniture out in the room");
            Assert.IsFalse(cut(new Vector3(-9f, 2f, 0f), Vector3.left), "far outside");
            Assert.IsFalse(cut(new Vector3(-6.3f, 5f, 0f), Vector3.left), "above the room");
        }
    }
}
