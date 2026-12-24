using NUnit.Framework;
using UnityEngine;

namespace WorldTour.World.Tests
{
    public class ArtKTests
    {
        static Bounds B(float x, float y, float z, float sx, float sy, float sz) { return new Bounds(new Vector3(x, y, z), new Vector3(sx, sy, sz)); }

        static Matrix4x4 Lens(Vector3 at, Vector3 look)
        {
            Matrix4x4 view = Matrix4x4.TRS(at, Quaternion.LookRotation(look - at), Vector3.one).inverse;
            return Matrix4x4.Perspective(45f, 1.78f, 0.3f, 100f) * Matrix4x4.Scale(new Vector3(1f, 1f, -1f)) * view;
        }

        [Test]
        public void APoleNearTheLens_IsInTheWay_FromEverySide_AFarOneIsNot()
        {
            for (int turn = 0; turn < 360; turn += 45)
            {
                Quaternion q = Quaternion.Euler(0f, turn, 0f);
                Matrix4x4 vp = Lens(q * new Vector3(0f, 5f, -9f), new Vector3(0f, 1f, 0f));
                Vector3 near = q * new Vector3(-1.5f, 2f, -4f), far = q * new Vector3(-3f, 2f, 3f);
                Assert.IsTrue(PoleGuard.Blocks(B(near.x, near.y, near.z, 0.4f, 4f, 0.4f), vp, Vector3.zero, false), "near " + turn);
                Assert.IsFalse(PoleGuard.Blocks(B(far.x, far.y, far.z, 0.4f, 4f, 0.4f), vp, Vector3.zero, false), "far " + turn);
            }
        }

        [Test]
        public void AWideOrLowThing_IsNoPole()
        {
            Matrix4x4 vp = Lens(new Vector3(0f, 5f, -9f), new Vector3(0f, 1f, 0f));
            Assert.IsFalse(PoleGuard.Blocks(B(0, 2, -4, 6f, 4f, 0.4f), vp, Vector3.zero, false));
            Assert.IsFalse(PoleGuard.Blocks(B(0, 0.5f, -4, 0.4f, 1f, 0.4f), vp, Vector3.zero, false));
        }

        [Test]
        public void Lettering_GoesWithWhatHoldsIt_NotWithAPostBesideIt()
        {
            Bounds text = B(10.2f, 1.8f, -12.26f, 1.5f, 0.3f, 0.02f);
            Assert.IsTrue(SignFollow.Carries(B(10.2f, 1.5f, -11.9f, 3.6f, 3f, 2.1f), text));
            Assert.IsFalse(SignFollow.Carries(B(10.2f, 2f, -12.3f, 0.3f, 4f, 0.3f), text));
            Assert.IsTrue(SignFollow.Skip("Fade12_Lamp_Coffee1"));
            Assert.IsFalse(SignFollow.Skip("Fade12_Kiosk_icecream"));
        }

        [Test]
        public void TheBubble_StaysOffTheHudCorners_AndStopsGrowingNear()
        {
            Assert.IsTrue(MarkerSize.OverHud(new Rect(200, 720, 80, 60), 1366, 768));
            Assert.IsTrue(MarkerSize.OverHud(new Rect(1000, 620, 80, 60), 1366, 768));
            Assert.IsFalse(MarkerSize.OverHud(new Rect(600, 690, 80, 60), 1366, 768));
            Assert.IsFalse(MarkerSize.OverHud(new Rect(200, 400, 80, 60), 1366, 768));
            Assert.AreEqual(MarkerSize.Base, MarkerSize.Scale(30f), 1e-4f);
            Assert.AreEqual(MarkerSize.Base * 0.5f, MarkerSize.Scale(MarkerSize.Near * 0.5f), 1e-4f);
        }

        [Test]
        public void EveryShop_HasTwoOrOneWindows_AndShapesInsideItsWalls()
        {
            foreach (ShopDressing.Shop s in ShopDressing.Shops)
            {
                Assert.GreaterOrEqual(ShopDressing.Sections(s.w, s.door).Count, 1, s.name);
                ShopDressing.Shapes m = ShopDressing.Make(s);
                Assert.Greater(m.T.Count, 30, s.name);
                Assert.Less(m.V.Count, 4000, s.name);
                foreach (Vector3 v in m.V)
                {
                    Assert.LessOrEqual(Mathf.Abs(v.x - s.x), (s.w - 1.2f) / 2f + 0.05f, s.name);
                    Assert.That(v.y, Is.InRange(0.15f, 0.15f + s.gf - 0.8f), s.name);
                }
            }
        }

        [Test]
        public void TheWindowMesh_IsDestroyedWithItsOwner()
        {
            var go = new GameObject("shop");
            var mesh = ShopDressing.ToMesh(ShopDressing.Make(ShopDressing.Shops[0]), "m");
            var owner = go.AddComponent<ShopMesh>();
            owner.mesh = mesh;
            owner.Drop();
            Assert.IsTrue(mesh == null);
            Object.DestroyImmediate(go);
        }

        [Test]
        public void TheYardPatch_FadesToNothingAtItsRim()
        {
            Vector3[] v; Color[] c; int[] t;
            YardGlow.Oval(Vector3.right * 4f, Vector3.up * 2f, YardGlow.Warm, out v, out c, out t);
            Assert.AreEqual(1f, c[0].a);
            Assert.AreEqual(0f, c[c.Length - 1].a);
            Assert.AreEqual(4f, v[21].x, 1e-4f);
            foreach (int i in t) Assert.That(i, Is.InRange(0, v.Length - 1));
        }
    }
}
