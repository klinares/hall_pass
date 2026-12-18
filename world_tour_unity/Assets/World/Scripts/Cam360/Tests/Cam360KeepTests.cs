using NUnit.Framework;
using UnityEngine;

namespace WorldTour.World.CamTests
{
    /// <summary>CAM360K: Cam360Keep.Solve, the part of "keep what the child needs on screen while the lens is pulled in" that is pure arithmetic. The check projects with its OWN code (cross products), not the solver's.</summary>
    public sealed class Cam360KeepTests
    {
        const float Asp = 1366f / 768f;

        static Vector3 Screen(Vector3 pos, float yaw, float pitch, float fov, float shift, Vector3 p)
        {
            float y = yaw * Mathf.Deg2Rad, t = pitch * Mathf.Deg2Rad;
            var f = new Vector3(Mathf.Sin(y) * Mathf.Cos(t), -Mathf.Sin(t), Mathf.Cos(y) * Mathf.Cos(t));
            Vector3 r = Vector3.Cross(Vector3.up, f).normalized, u = Vector3.Cross(f, r);
            Vector3 d = p - pos; float z = Vector3.Dot(d, f), th = Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad);
            return new Vector3(Vector3.Dot(d, r) / z / (th * Asp) - 2f * shift, Vector3.Dot(d, u) / z / th, z);
        }

        static bool Inside(Vector3 s, float shift) { return s.z > 0.15f && s.x > -0.86f && s.x < 0.90f - 4f * shift && s.y > -0.80f && s.y < 0.68f; }

        static int Load(params Vector3[] p) { for (int i = 0; i < p.Length; i++) { Cam360Keep.Pts[i] = p[i]; Cam360Keep.Wts[i] = 1f; } return p.Length; }

        static readonly Vector3 Lens = new Vector3(0, 1.7f, -1.28f);   // the hub lens pulled in against a shop front: level with her head, 1.28 m behind

        [Test]
        public void Inside_AlreadyKept_NothingMoves()
        {
            int n = Load(new Vector3(0, 1.0f, 3f), new Vector3(0.5f, 1.2f, 2.5f));
            var r = Cam360Keep.Solve(Lens, 0f, 13f, 44f, Asp, 0f, n);
            Assert.AreEqual(0f, r.DYaw); Assert.AreEqual(0f, r.DLook); Assert.AreEqual(0f, r.DFov);
        }

        [Test]
        public void PulledIn_GateAndPerson_AllInsideAfterwards()
        {
            var pts = new[] { new Vector3(0, 0.3f, 2f), new Vector3(0, 3.2f, 2f), new Vector3(0.6f, 2.35f, 1.6f), new Vector3(-1.1f, 1.35f, 0.4f) };
            int n = Load(pts);
            Assert.Greater(OutCount(pts, 0f, 13f, 44f, 0f), 0, "control: the plain pulled-in view loses at least one of them");
            var r = Cam360Keep.Solve(Lens, 0f, 13f, 44f, Asp, 0f, n);
            Assert.AreEqual(0, OutCount(pts, r.DYaw, 13f - r.DLook, 44f + r.DFov, 0f), "all kept inside after the turn, lift and widening");
        }

        [Test]
        public void BattleBody_StaysInTheOpenPartLeftByTheCard()
        {
            var pts = new[] { new Vector3(2.6f, 0.1f, 1.2f), new Vector3(2.6f, 2.9f, 1.2f) };
            int n = Load(pts);
            var r = Cam360Keep.Solve(new Vector3(0, 3.4f, -4.2f), 0f, 30f, 44f, Asp, 0.25f, n);
            foreach (Vector3 p in pts)
            {
                Vector3 s = Screen(new Vector3(0, 3.4f, -4.2f), r.DYaw, 30f - r.DLook, 44f + r.DFov, 0.25f, p);
                Assert.Less(s.x, 0.02f, "left of the card's edge (the right half is the card)");
                Assert.Greater(s.x, -0.88f);
            }
        }

        [Test]
        public void Bounded_NeverMoreThanTheLimits()
        {
            int n = Load(new Vector3(9f, 1f, 0f), new Vector3(0f, 1f, -9f));   // beyond any fix
            var r = Cam360Keep.Solve(Lens, 0f, 13f, 44f, Asp, 0f, n);
            Assert.LessOrEqual(Mathf.Abs(r.DYaw), Cam360Keep.MaxYaw + 0.01f);
            Assert.LessOrEqual(Mathf.Abs(r.DLook), Cam360Keep.MaxLook + 0.01f);
            Assert.LessOrEqual(r.DFov, Cam360Keep.MaxFov + 0.01f);
        }

        static int OutCount(Vector3[] pts, float dyaw, float pitch, float fov, float shift)
        {
            int c = 0; foreach (Vector3 p in pts) if (!Inside(Screen(Lens, dyaw, pitch, fov, shift, p), shift)) c++;
            return c;
        }
    }
}
