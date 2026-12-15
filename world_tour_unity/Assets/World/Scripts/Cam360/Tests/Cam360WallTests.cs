using NUnit.Framework;
using UnityEngine;

namespace WorldTour.World.CamTests
{
    /// <summary>
    /// Stage CAM360I: she stands flush against a shop front under its awning, the follow lens is pulled in to about 1.3 m behind her head (the town's lens, and the hub's lower and shorter one), and what is on the wall beyond her must still be on screen.
    /// Pure maths (a hand-made voxel map, the pose FollowCamera gives the lens, a projection matrix), no scene: the same pins rule as Stickers125Hunt / Gremlins13Hunt (x 100..W-100, y 60..H-110 from the bottom).
    /// </summary>
    public sealed class Cam360WallTests
    {
        const int W = 1280, H = 720;
        const float Fov = 44f, Tilt = 7f;
        static readonly Vector3 TownOffset = new Vector3(0f, 6.6f, -11.4f);   // the town's own follow offset (FollowCamera.offset)
        static readonly Vector3 HubOffset = new Vector3(0f, 2.5f, -6.13f);    // Hub12's (read from the go-live hub camera state: lens 2.5 m up, 6.13 m back)

        // a shop front at z 0.6 (6 voxels high), its awning (layer 1: y 2..3) from the front out to z -2.4, 8 m wide; she stands at the origin, facing +z, 0.6 m from the front
        static Cam360Set.VoxelGrid ShopFront()
        {
            var g = new Cam360Set.VoxelGrid { scene = "t", x0 = -20f, z0 = -20.4f, cell = 1f, w = 40, h = 40, occ = new uint[40 * 40] };
            for (int i = 0; i < 40; i++) g.occ[i + 21 * 40] = 0x3Fu;                                  // the front: j 21 = z 0.6..1.6, layers 0..5 (y 1..7)
            for (int i = 16; i < 24; i++) for (int j = 18; j <= 20; j++) g.occ[i + j * 40] |= 0x2u;  // the awning: x -4..4, z -2.4..0.6, layer 1 (y 2..3)
            for (int i = 13; i < 27; i++) g.occ[i + 18 * 40] |= 0x1u;                                  // a row of planters / cafe tables 1.4 to 2.4 m behind her: layer 0 (y 1..2), x -7..7 (the hub's real stand points have such a row)
            return g;
        }

        // FollowCamera's lens pose for a standing player at the origin: the relocated and pulled-in lens, the aim blend, the 7 degrees of tilt. withFix false = today's aim (her feet below a pull of 0.25).
        static void Pose(Cam360Set.VoxelGrid g, bool withFix, Vector3 offset, out Vector3 pos, out Quaternion rot, out float cs)
        {
            Vector3 head = Vector3.up * 1.5f, lens = offset;   // _focus = her feet (she stands still): lens = feet + offset
            Vector2 rel = Cam360.Relocate(g, head, lens);
            lens = Cam360.Move(head, lens, rel);
            cs = Cam360.ClearTarget(g, head, lens);
            pos = head + (lens - head) * cs;
            Vector3 aim = Vector3.zero;   // FollowCamera's aim blend: her own spot and the glide are both on her feet when she stands still
            if (withFix) aim = Cam360.AimPast(aim, pos, head);
            rot = Quaternion.LookRotation(aim - pos, Vector3.up) * Quaternion.Euler(-Tilt, 0f, 0f);
        }

        // the screen point (bottom-left origin, like Camera.WorldToScreenPoint) and whether the point is in front of the lens
        static Vector3 Project(Vector3 pos, Quaternion rot, Vector3 world)
        {
            Matrix4x4 view = Matrix4x4.Scale(new Vector3(1f, 1f, -1f)) * Matrix4x4.TRS(pos, rot, Vector3.one).inverse;
            Matrix4x4 proj = Matrix4x4.Perspective(Fov, (float)W / H, 0.3f, 400f);
            Vector4 c = proj * view * new Vector4(world.x, world.y, world.z, 1f);
            if (c.w <= 0.0001f) return new Vector3(-9999f, -9999f, -1f);
            return new Vector3((c.x / c.w * 0.5f + 0.5f) * W, (c.y / c.w * 0.5f + 0.5f) * H, c.w);
        }

        static bool PinOk(Vector3 s) { return s.z > 0f && s.x > 100f && s.x < W - 100f && s.y > 60f && s.y < H - 110f; }
        static bool ClickOk(Vector3 s) { return s.z > 0f && s.x > 40f && s.x < W - 40f && s.y > 40f && s.y < H - 40f; }

        // what she can be in range of on the wall in front of her: a sticker decal (pin 0.4 m over it), a gremlin (pin 1.35 m, click 0.45 m), a dog (pin 1.2 m)
        static readonly Vector3[] Pins = { new Vector3(0f, 1.4f, 0.6f), new Vector3(-0.8f, 1.4f, 0.6f), new Vector3(0.8f, 1.4f, 0.6f), new Vector3(0f, 1.35f, 0.4f), new Vector3(0.5f, 1.2f, 0.3f), new Vector3(0.6f, 1.0f, 0.6f) };
        static readonly Vector3[] Clicks = { new Vector3(-0.8f, 0.9f, 0.8f), new Vector3(0.8f, 0.9f, 0.8f), new Vector3(0f, 0.8f, 1.0f) };   // waist-high things 0.5 to 1 m beyond her (a floor item under 0.5 m beyond her stays below the frame: known limit)

        static readonly Vector3[] Offsets = { TownOffset, HubOffset };

        [Test]
        public void Wall_ScenarioIsReallyHemmedIn()
        {
            // the precondition: the awning and the front leave no clear way round, so the lens ends up pulled in close behind her head (the case the old aim fails)
            Cam360Set.VoxelGrid g = ShopFront();
            foreach (Vector3 off in Offsets)
            {
                Vector3 pos; Quaternion rot; float cs;
                Pose(g, false, off, out pos, out rot, out cs);
                float dist = (pos - Vector3.up * 1.5f).magnitude;
                Assert.Less(dist, Cam360.StandFull + 0.001f, "offset " + off + ": the lens is pulled in to " + dist.ToString("0.00") + " m");
            }
        }

        [Test]
        public void Wall_OldAimLosesTheTargets_NewAimKeepsThem()
        {
            Cam360Set.VoxelGrid g = ShopFront();
            foreach (Vector3 off in Offsets)
            {
                Vector3 pos; Quaternion rot; float cs; int offBefore = 0;
                Pose(g, false, off, out pos, out rot, out cs);
                foreach (Vector3 p in Pins) if (!PinOk(Project(pos, rot, p))) offBefore++;
                foreach (Vector3 p in Clicks) if (!ClickOk(Project(pos, rot, p))) offBefore++;
                Assert.Greater(offBefore, 0, "control (offset " + off + "): today's aim must lose at least one of them or this test proves nothing");

                Pose(g, true, off, out pos, out rot, out cs);
                foreach (Vector3 p in Pins) { Vector3 s = Project(pos, rot, p); Assert.IsTrue(PinOk(s), "offset " + off + " pin target " + p + " at " + s); }
                foreach (Vector3 p in Clicks) { Vector3 s = Project(pos, rot, p); Assert.IsTrue(ClickOk(s), "offset " + off + " click target " + p + " at " + s); }
            }
        }

        [Test]
        public void Wall_SheStaysOnScreen()
        {
            Cam360Set.VoxelGrid g = ShopFront();
            foreach (Vector3 off in Offsets)
            {
                Vector3 pos; Quaternion rot; float cs;
                Pose(g, true, off, out pos, out rot, out cs);
                // CAM360J: her head, not her waist. A 1.7 m person cannot fit in 44 degrees at a 1.3 m lens; the town's lens is 2 m up there, so her waist (41 degrees down) is under the frame by design, her head stays in.
                Vector3 head = Project(pos, rot, Vector3.up * 1.7f);
                Assert.IsTrue(ClickOk(head), "offset " + off + ": her head at " + head);
                Assert.Greater(head.z, 0f, "her head is in front of the lens");
            }
        }

        // a lens looking pitchDown degrees below the horizon at a point 2 m away, at distance dist from her head along -z
        static void Look(float pitchDown, float dist, out Vector3 aim, out Vector3 lens, out Vector3 head)
        {
            head = new Vector3(0f, 1.5f, 0f); lens = head + new Vector3(0f, 0f, -dist);
            float r = pitchDown * Mathf.Deg2Rad, len = 2f;
            aim = lens + new Vector3(0f, -Mathf.Sin(r), Mathf.Cos(r)) * len;
        }
        static float PitchOf(Vector3 aim, Vector3 lens) { Vector3 d = aim - lens; return Mathf.Atan2(-d.y, Mathf.Sqrt(d.x * d.x + d.z * d.z)) * Mathf.Rad2Deg; }

        [Test]
        public void Aim_FreeLensIsUntouched()
        {
            Vector3 aim, lens, head;
            foreach (float dist in new[] { 3f, 3.6f, 6f, 13f, 26f })
            {
                Look(50f, dist, out aim, out lens, out head);
                Assert.AreEqual(aim, Cam360.AimPast(aim, lens, head), "lens " + dist + " m from her head");
            }
            Assert.AreEqual(0f, Cam360.StandWeight(3f)); Assert.AreEqual(1f, Cam360.StandWeight(1.3f));
        }

        [Test]
        public void Aim_PulledInLensLooksAtStandPitch_HeadingAndDistanceKept()
        {
            Vector3 aim, lens, head;
            Look(53f, 1.3f, out aim, out lens, out head);
            Vector3 a = Cam360.AimPast(aim, lens, head);
            Assert.AreEqual(Cam360.StandPitch, PitchOf(a, lens), 0.01f);
            Assert.AreEqual((aim - lens).magnitude, (a - lens).magnitude, 1e-4f, "same distance (only the direction changes)");
            Assert.AreEqual(0f, a.x, 1e-5f, "heading unchanged"); Assert.Greater(a.z, lens.z, "still looks toward her");
        }

        [Test]
        public void Aim_IsSmoothAndNeverMovesTheLookDownward()
        {
            Vector3 aim, lens, head;
            float prev = 53f;
            for (float dist = 3.2f; dist >= 1.2f; dist -= 0.02f)
            {
                Look(53f, dist, out aim, out lens, out head);
                float p = PitchOf(Cam360.AimPast(aim, lens, head), lens);
                Assert.LessOrEqual(p, 53f + 1e-3f, "dist " + dist);
                Assert.GreaterOrEqual(p, Cam360.StandPitch - 1e-3f);
                Assert.LessOrEqual(p, prev + 1e-3f, "the pitch eases monotonically as the lens comes in (dist " + dist + ")");
                Assert.Less(prev - p, 2.2f, "no jump between steps of 2 cm (dist " + dist + ")");
                prev = p;
            }
        }

        [Test]
        public void Aim_LeavesAShallowLookAndATopDownLookAlone()
        {
            Vector3 aim, lens, head;
            Look(15f, 1.3f, out aim, out lens, out head);   // already shallower than StandPitch
            Assert.AreEqual(aim, Cam360.AimPast(aim, lens, head));
            Look(Cam360.StandMaxPitch + 5f, 1.3f, out aim, out lens, out head);   // a lens lifted over her
            Assert.AreEqual(aim, Cam360.AimPast(aim, lens, head));
            Assert.AreEqual(Vector3.zero, Cam360.AimPast(Vector3.zero, new Vector3(0f, 1.5f, 0f), new Vector3(0f, 1.5f, 0f)), "no distance, no change");
            Assert.AreEqual(Vector3.zero, Cam360.AimPast(Vector3.zero, new Vector3(0f, 1.8f, 0f), new Vector3(0f, 1.5f, 0f)), "straight over the aim: no heading, no change");
        }
    }
}
