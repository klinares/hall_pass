using NUnit.Framework;
using UnityEngine;

namespace WorldTour.World.Steam15.Tests
{
    /// <summary>ART-G: the framed boards project wholly above the card at both screen shapes, not mirrored, north up; the Brasswick lens guard.</summary>
    public class Steam15FrameTests
    {
        static readonly Vector2[] Screens = { new Vector2(1280, 720), new Vector2(1194, 834) };
        static readonly float[] CardTops = { 0.46f, 0.505f, 0.56f, 0.6f };   // from the polish shots, and with a hint

        static void Check(Steam15Frame.View v)
        {
            var go = new GameObject("framecam"); var cam = go.AddComponent<Camera>();
            try
            {
                foreach (Vector2 s in Screens)
                    foreach (float top in CardTops)
                    {
                        cam.aspect = s.x / s.y;
                        Steam15Frame.Pose p = Steam15Frame.Solve(v, cam.aspect, 45f, top);
                        Steam15Frame.Apply(cam, p);
                        Vector3 right = Vector3.Cross(Vector3.up, -v.Front);   // the reader's right
                        string at = s.x + "x" + s.y + " card " + top;
                        foreach (int ix in new[] { -1, 1 })
                            foreach (int iy in new[] { -1, 1 })
                            {
                                Vector3 q = cam.WorldToViewportPoint(v.Centre + right * (ix * v.HalfW) + Vector3.up * (iy * v.HalfH));
                                Assert.Greater(q.z, 0f, at);
                                Assert.Greater(q.y, top, "above the card " + at);
                                Assert.LessOrEqual(q.y, Steam15Frame.Top + 0.005f, at);
                                Assert.GreaterOrEqual(q.x, Steam15Frame.Left - 0.005f, at);
                                Assert.LessOrEqual(q.x, Steam15Frame.Right + 0.005f, at);
                                Assert.AreEqual(ix > 0, q.x > 0.5f, "not mirrored " + at);
                                Assert.AreEqual(iy > 0, q.y > cam.WorldToViewportPoint(v.Centre).y, "up is up " + at);
                            }
                        Assert.LessOrEqual(Vector3.Dot(p.Pos - v.Centre, v.Front), v.MaxDist + 0.01f, at);
                        Assert.LessOrEqual(p.Fov, Steam15Frame.MaxFov + 0.01f, at);
                    }
            }
            finally { Object.DestroyImmediate(go); }
        }

        // the three boards, with the world's own placements
        [Test] public void GearBoardStandsAboveTheCard() { Check(new Steam15Frame.View(new Vector3(2.4f, 2.345f, 10f), Vector3.right, 3.6f, 2.09f, 6.9f)); }
        [Test] public void AirshipChartStandsAboveTheCard() { Check(new Steam15Frame.View(new Vector3(54.4f, 7f, 54f), Vector3.left, 1.46f, 1.42f, 8f)); }
        [Test] public void DispatchBoardAndClockStandAboveTheCard() { Check(new Steam15Frame.View(new Vector3(23.4f, 2.04f, 14.2f), Vector3.left, 2.15f, 1f, 7f)); }

        [Test]
        public void ChartEastIsOnTheReadersRight()
        {
            // the board stands as Steam15AirshipWorld builds it: turned 90 degrees, read from the west
            var board = Quaternion.Euler(0f, 90f, 0f); Vector3 front = board * Vector3.back;
            Vector3 gridEast = board * (Steam15AirshipWorld.GridLocal(10f, 0f, 0f) - Steam15AirshipWorld.GridLocal(0f, 0f, 0f));
            Assert.Greater(Vector3.Dot(gridEast, Vector3.Cross(Vector3.up, -front)), 1.9f);
        }

        // ---------------------------------------------------------------- the lens guard

        static readonly Vector3 Off = new Vector3(0f, 2.44f, -5.24f);

        [Test]
        public void OpenGroundBehindHerLeavesTheCameraAlone()
        {
            float a = Steam15LensGuard.Allowed((x, z) => true, Vector3.zero, 5.24f);
            Assert.AreEqual(Off, Steam15LensGuard.Offset(Off, a));
        }

        [Test]
        public void ABenchBehindHerIsIgnored()
        {
            float a = Steam15LensGuard.Allowed((x, z) => !(z <= -1f && z > -2f), Vector3.zero, 5.24f);
            Assert.GreaterOrEqual(a, 5.24f);
        }

        [Test]
        public void AWallBehindHerHoldsTheLensInFrontOfItAndRaisesIt()
        {
            float a = Steam15LensGuard.Allowed((x, z) => z > -2.1f, Vector3.zero, 5.24f);
            Vector3 o = Steam15LensGuard.Offset(Off, a);
            Assert.Less(-o.z, 2.3f); Assert.Greater(o.y, Off.y); Assert.LessOrEqual(o.y, Off.y + Steam15LensGuard.RaiseMax + 0.001f);
            Assert.GreaterOrEqual(-Steam15LensGuard.Offset(Off, 0f).z, Steam15LensGuard.MinBack - 0.001f);
        }
    }
}
