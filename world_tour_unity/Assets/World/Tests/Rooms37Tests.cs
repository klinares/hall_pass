using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace WorldTour.World.Tests
{
    public class Rooms37Tests
    {
        [Test]
        public void NearWall_ShowsOnlyWithTheLensInside()
        {
            Assert.IsFalse(NearWall37.Inside(new Vector3(0f, 2.7f, -8.3f), -6.6f, 4.85f), "the view from outside the open side");
            Assert.IsTrue(NearWall37.Inside(new Vector3(0f, 2.7f, -2f), -6.6f, 4.85f));
            Assert.IsFalse(NearWall37.Inside(new Vector3(0f, 6.2f, -2f), -6.6f, 4.85f), "a lens above the room (decorating)");
            Assert.IsFalse(NearWall37.Inside(new Vector3(0f, 2f, -6.6f), -6.6f, 4.85f), "in the wall's own plane");
        }

        // PLAYER-BEGIN
        [Test]
        public void NearWall_TheSwitchTurnsItsRenderersOnAndOff()
        {
            var root = new GameObject("NearWall37");
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            try
            {
                cube.transform.SetParent(root.transform);
                var r = cube.GetComponent<Renderer>(); r.enabled = false;
                var w = root.AddComponent<NearWall37>();
                w.Apply(true); Assert.IsTrue(r.enabled && w.Shown);
                w.Apply(false); Assert.IsFalse(r.enabled || w.Shown);
            }
            finally { Object.DestroyImmediate(root); }
        }

        // PLAYER-END

        [Test]
        public void WallPieces_FillTheWallAroundTheHoles()
        {
            var holes = new List<Rect> { new Rect(-0.95f, 0f, 1.9f, 2.7f), new Rect(-5.5f, 1f, 3.2f, 2.1f), new Rect(2.3f, 1f, 3.2f, 2.1f) };
            var made = Rooms37.WallPieces(-6.5f, 6.5f, 4.45f, holes);
            float area = 0f;
            foreach (var p in made)
            {
                area += p.width * p.height;
                foreach (var h in holes) Assert.IsFalse(h.Overlaps(Rect.MinMaxRect(p.xMin + 0.001f, p.yMin + 0.001f, p.xMax - 0.001f, p.yMax - 0.001f)), p + " in the hole " + h);
            }
            float holed = 0f; foreach (var h in holes) holed += h.width * h.height;
            Assert.AreEqual(13f * 4.45f - holed, area, 0.01f);
        }

        [Test]
        public void Plants_AreLeafyWithinBudget_AndStayTheirSize()
        {
            foreach (bool tall in new[] { false, true })
                for (int seed = 0; seed < 4; seed++)
                {
                    var stems = new List<Plant37.Stem>();
                    var leaves = Plant37.Layout(Vector3.zero, 1f, seed, tall, stems);
                    Assert.GreaterOrEqual(leaves.Count, 10);
                    Assert.LessOrEqual(leaves.Count, 18, "24 vertices a leaf: no more than the old ball crown (630)");
                    foreach (var l in leaves)
                        foreach (var p in l.Grid)
                        {
                            Assert.IsFalse(float.IsNaN(p.x + p.y + p.z));
                            Assert.Less(new Vector2(p.x, p.z).magnitude, 0.7f, "seed " + seed);
                            Assert.Less(p.y, tall ? 1.45f : 0.75f, "seed " + seed);
                        }
                }
        }

        [Test]
        public void Plants_NearTheOpenFrontAreLow()
        {
            float size = 1.5f; bool tall = true;
            Plant37.Front(new Vector3(4.3f, 0f, -5.1f), ref size, ref tall);
            Assert.IsFalse(tall); Assert.AreEqual(1.0f, size, 1e-4f);
            size = 1.2f; tall = true;
            Plant37.Front(new Vector3(5.5f, 0.8f, -6.25f), ref size, ref tall);
            Assert.AreEqual(0.7f, size, 1e-4f);
            size = 1.6f; tall = true;
            Plant37.Front(new Vector3(-5.4f, 0.17f, 2.5f), ref size, ref tall);
            Assert.IsTrue(tall); Assert.AreEqual(1.6f, size, 1e-4f);
        }

        [Test]
        public void Colours_FloorsStandApartFromWalls()
        {
            foreach (var p in Rooms37.Pairs)
            {
                float a = Rooms37.Luminance(p[0]), b = Rooms37.Luminance(p[1]);
                Assert.GreaterOrEqual((Mathf.Max(a, b) + 0.05f) / (Mathf.Min(a, b) + 0.05f), 1.4f, p[0] + " against " + p[1]);
            }
        }
    }
}
