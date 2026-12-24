using NUnit.Framework;
using UnityEngine;
using WorldTour.World.Gameplay;

namespace WorldTour.World.Tests
{
    public class ArtLTests
    {
        [Test]
        public void TheLensRisesOnlyWhenTheDividerIsInTheWay()
        {
            var off = new Vector3(0f, 3f, -8f);
            Assert.AreEqual(0f, FramePolish.Lift(new Vector3(0f, 0f, -4f), off, -1f, 3f), "in the room");
            Assert.AreEqual(0f, FramePolish.Lift(new Vector3(0f, 0f, 9f), off, -1f, 3f), "far out: it already sees over");
            Assert.Greater(FramePolish.Lift(new Vector3(0f, 0f, 0.9f), off, -1f, 3f), 1f, "at the steward's spot");
            Assert.AreEqual(0f, FramePolish.Lift(new Vector3(3f, 0f, 0.9f), off, -1f, 3f), "through the doorway");
            Assert.LessOrEqual(FramePolish.Lift(new Vector3(0f, 0f, -0.99f), off, -1f, 3f), FramePolish.MaxLift);
        }

        [Test]
        public void OnlyAGearInFrontAndBelowHerGoes()
        {
            var feet = new Vector3(0.5f, 0.35f, 8f);
            Assert.IsTrue(FramePolish.InForeground(new Vector3(0.5f, 0.1f, 4f), feet, false));
            Assert.IsFalse(FramePolish.InForeground(new Vector3(0.5f, 0.5f, 12f), feet, false), "beyond her");
            Assert.IsFalse(FramePolish.InForeground(new Vector3(0.5f, 0.34f, 7.5f), feet, false), "beside her");
            Assert.IsTrue(FramePolish.IsStreetGear("Gear_02_LOD0", null, new Bounds(new Vector3(0, 0.5f, 0), new Vector3(3, 1, 3))));
            Assert.IsFalse(FramePolish.IsStreetGear("Gear_02", null, new Bounds(new Vector3(0, 6f, 0), new Vector3(3, 3, 1))), "a wall gear");
        }

        [Test]
        public void TheLotTrimIsThreeMeshesAndFacesTheStreet()
        {
            CollectionAssert.AreEqual(new[] { 13, 2, 6 }, LotTrim.Counts(2, 2));
            var lot = new GameObject("lot");
            var mat = new Material(Shader.Find("Sprites/Default"));
            LotTrim.Add(lot.transform, mat, 2.5f, 1.75f, new Vector2(1.6f, 1.7f), -0.14f, 2.5f, 1.5f, -0.21f, 3.2f, 0.6f);
            var filters = lot.GetComponentsInChildren<MeshFilter>();
            Assert.AreEqual(3, filters.Length);
            for (int i = 0; i < 3; i++) Assert.AreEqual(LotTrim.Counts(2, 2)[i] * 24, filters[i].sharedMesh.vertexCount);
            Mesh m = filters[1].sharedMesh; Vector3[] v = m.vertices, n = m.normals; int[] t = m.triangles;
            for (int k = 0; k < t.Length; k += 3)
                Assert.Greater(Vector3.Dot(Vector3.Cross(v[t[k + 1]] - v[t[k]], v[t[k + 2]] - v[t[k]]), n[t[k]]), 0f, "every face points outward");
            Object.DestroyImmediate(lot); Object.DestroyImmediate(mat);
        }

        [Test]
        public void TheHintStripFitsItsLine()
        {
            Assert.AreEqual(472f, CardPolish.HintWidth(400f));
            Assert.AreEqual(CardPolish.HintMin, CardPolish.HintWidth(50f));
            Assert.AreEqual(CardPolish.HintMax, CardPolish.HintWidth(2000f));
        }
    }
}
