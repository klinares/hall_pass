using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using WorldTour.Core.Meta;

namespace WorldTour.World.Characters12.Tests
{
    /// <summary>POL34: the baker's hat and apron.</summary>
    public sealed class Pol34BakerTests
    {
        [Test] public void OnlyTheBakeryChangesTheLookAndTheSavedOneIsNeverTouched()
        {
            AvatarLook saved = AvatarLook.Default();
            saved.Hat = new AvatarPick("hat:cap", 3);
            AvatarLook baking = BakerOutfit.For(saved, BakerOutfit.Scene);
            Assert.AreNotSame(saved, baking);
            Assert.AreEqual(BakerOutfit.HatId, baking.Hat.Id);
            Assert.AreEqual("hat:cap", saved.Hat.Id);
            Assert.AreEqual(saved.Top.Id, baking.Top.Id);
            Assert.AreSame(saved, BakerOutfit.For(saved, "Hub12"));
            Assert.IsNull(BakerOutfit.For(null, BakerOutfit.Scene));
            BakerOutfit.On = false;
            try { Assert.AreSame(saved, BakerOutfit.For(saved, BakerOutfit.Scene)); }
            finally { BakerOutfit.On = true; }
        }

        [Test] public void TheHairIsTuckedAsUnderACap()
        {
            Assert.IsTrue(Hair12.CoversCrown(BakerOutfit.HatKey));
            Assert.IsTrue(Hair12.TopHat(BakerOutfit.HatKey));
            Assert.IsFalse(Hair12.CoversCrown("headband"));
        }

        [Test] public void TheApronRunsDownFromTheChestAndWidensAtTheWaist()
        {
            Prop12 p = Prop12.Of(Body12.Girl);
            var y = new float[BakerOutfit.Rows]; var hw = new float[BakerOutfit.Rows];
            BakerOutfit.Shape(p, y, hw);
            for (int r = 1; r < BakerOutfit.Rows; r++) Assert.Less(y[r], y[r - 1]);
            Assert.Less(y[0], p.NeckBase);
            Assert.Greater(y[BakerOutfit.Rows - 1], p.KneeY);
            Assert.Greater(hw[BakerOutfit.Rows - 1], hw[0]);
        }

        [Test] public void TheApronLiesInFrontOfWhatSheWearsAndHangsStraight()
        {
            var y = new float[BakerOutfit.Rows]; var hw = new float[BakerOutfit.Rows]; var floor = new float[BakerOutfit.Rows];
            for (int r = 0; r < BakerOutfit.Rows; r++) { y[r] = 1f - r * 0.03f; hw[r] = 0.1f; floor[r] = 0.01f; }
            // a thick coat at one height, nothing forward below it; a surface behind her, one far to the side and one past the count
            var v = new List<Vector3>(); var t = new List<int>();
            Speck(v, t, new Vector3(0f, y[5], 0.2f)); Speck(v, t, new Vector3(0f, y[10], -0.3f)); Speck(v, t, new Vector3(0.9f, y[10], 0.9f));
            int read = t.Count;
            Speck(v, t, new Vector3(0f, y[0], 0.5f));
            float[,] z = BakerOutfit.Front(v, t, read, y, hw, floor, 0.01f);
            int mid = BakerOutfit.Cols / 2;
            Assert.AreEqual(0.2f, z[5, mid], 1e-5f);
            Assert.AreEqual(0.19f, z[6, mid], 1e-5f);                  // the rows below fall from it, a little back each row
            Assert.AreEqual(0.15f, z[10, mid], 1e-5f);                 // behind her and far to the side count for nothing
            Assert.AreEqual(0.18f, z[5, 0], 1e-5f);                    // the row bows back gently from its foremost point
            Assert.AreEqual(0.01f, z[0, mid], 1e-5f);                  // past the count: not read
            // forward on both sides (her legs): flat between them
            v.Clear(); t.Clear();
            Speck(v, t, new Vector3(-0.08f, y[5], 0.3f)); Speck(v, t, new Vector3(0.08f, y[5], 0.3f));
            z = BakerOutfit.Front(v, t, t.Count, y, hw, floor, 0.01f);
            Assert.AreEqual(0.3f, z[5, mid], 1e-5f);
            // one big triangle with no corner near a grid point still lifts the cloth over it
            v = new List<Vector3> { new Vector3(-1f, y[5] - 0.5f, 0.4f), new Vector3(1f, y[5] - 0.5f, 0.4f), new Vector3(0f, y[5] + 0.5f, 0.4f) };
            z = BakerOutfit.Front(v, new List<int> { 0, 1, 2 }, 3, y, hw, floor, 0.01f);
            Assert.AreEqual(0.4f, z[5, mid], 1e-4f);
        }

        static void Speck(List<Vector3> v, List<int> t, Vector3 at)
        {
            for (int i = 0; i < 3; i++) { t.Add(v.Count); v.Add(at); }
        }

        [Test] public void TheApronIsBuiltWithFacesTurnedForward()
        {
            Prop12 p = Prop12.Of(Body12.Girl);
            var rig = new Human12.Rig(null);
            var b = new Build12();
            Human12.TorsoKeys(rig.Pr);
            BakerOutfit.Apron(b, rig);
            Assert.Greater(b.Count, BakerOutfit.Rows * BakerOutfit.Cols);
            Assert.Greater(b.T.Count, 0);
            int sheet = (BakerOutfit.Rows - 1) * (BakerOutfit.Cols - 1) * 6;
            for (int i = 0; i < sheet; i += 3)
            {
                Vector3 n = Vector3.Cross(b.P[b.T[i + 1]] - b.P[b.T[i]], b.P[b.T[i + 2]] - b.P[b.T[i]]);
                Assert.GreaterOrEqual(n.z, 0f);
            }
            for (int i = 0; i < BakerOutfit.Rows * BakerOutfit.Cols; i++) Assert.Greater(b.P[i].z, Human12.SurfZ(Mathf.Max(b.P[i].y, rig.Pr.SeatY), 0f) * 0.6f);
        }
    }
}
