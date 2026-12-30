using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace WorldTour.World.Tests
{
    /// <summary>FURN40: the shapes are closed the right way round, keep their sizes and stay cheap; the switches default to on.</summary>
    public class Furn40Tests
    {
        static void Sound(Furn40Geo.Part p, Vector3 half, string what)
        {
            Assert.AreEqual(p.P.Count, p.N.Count, what);
            Assert.AreEqual(0, p.T.Count % 3, what);
            foreach (int i in p.T) Assert.That(i, Is.InRange(0, p.P.Count - 1), what);
            for (int i = 0; i < p.P.Count; i++)
            {
                Vector3 v = p.P[i];
                Assert.LessOrEqual(Mathf.Abs(v.x), half.x + 0.001f, what + " x");
                Assert.LessOrEqual(Mathf.Abs(v.y), half.y + 0.001f, what + " y");
                Assert.LessOrEqual(Mathf.Abs(v.z), half.z + 0.001f, what + " z");
                Assert.AreEqual(1f, p.N[i].magnitude, 0.01f, what + " normal");
            }
            // front faces look the way the normals do
            int wrong = 0, faces = 0;
            for (int i = 0; i < p.T.Count; i += 3)
            {
                Vector3 a = p.P[p.T[i]], b = p.P[p.T[i + 1]], c = p.P[p.T[i + 2]];
                Vector3 f = Vector3.Cross(b - a, c - a);
                if (f.sqrMagnitude < 1e-12f) continue;
                faces++;
                if (Vector3.Dot(f, p.N[p.T[i]] + p.N[p.T[i + 1]] + p.N[p.T[i + 2]]) < 0f) wrong++;
            }
            Assert.Greater(faces, 0, what);
            Assert.LessOrEqual(wrong, faces / 100, what + " faces wound inward");
        }

        [Test]
        public void ASlabKeepsItsSizeAndFacesOut()
        {
            var p = Furn40Geo.Loft(i => Furn40Geo.RoundRect(2f, 1f, 0.2f, i, 4), Furn40Geo.Bevel(0.06f, 0.025f));
            Sound(p, new Vector3(1f, 0.06f, 0.5f), "slab");
            Assert.Less(p.T.Count / 3, 400);
        }

        [Test]
        public void ACushionKeepsItsSizeAndFacesOut()
        {
            var p = Furn40Geo.Soft(new Vector3(0.8f, 0.2f, 0.6f), 0.25f, 0.6f, 20, 8);
            Sound(p, new Vector3(0.4f, 0.1f, 0.3f), "cushion");
            Assert.Less(p.T.Count / 3, 400);
        }

        [Test]
        public void ATubeAndAStarAndAScallopFaceOut()
        {
            Sound(Furn40Geo.Tube(new[] { new Vector3(0, 0, 0), new Vector3(0, 0.5f, 0.1f), new Vector3(0.3f, 0.8f, 0.1f) }, 0.02f, 0.02f, 8), new Vector3(0.33f, 0.83f, 0.13f), "tube");
            Sound(Furn40Geo.Loft(i => Furn40Geo.Star(1f, 0.5f, 5, 16, i), new[] { new Vector2(0, 0), new Vector2(0.015f, 0.04f) }, false, true), new Vector3(1f, 0.04f, 1f), "star");
            Sound(Furn40Geo.Loft(i => Furn40Geo.Round(1.5f, 1.5f, 144, 24, 0.07f, i), new[] { new Vector2(0, 0), new Vector2(0.018f, 0.03f) }, false, true), new Vector3(1.5f, 0.03f, 1.5f), "scallop");
        }

        [Test]
        public void TheBeanbagFacesOutAndSitsOnTheFloor()
        {
            var p = Furn40Geo.Beanbag(0.47f, 0.56f, 40, 16);
            Sound(p, new Vector3(0.48f, 0.66f, 0.48f), "beanbag");
            float low = 1f;
            foreach (var v in p.P) low = Mathf.Min(low, v.y);
            Assert.AreEqual(0f, low, 0.002f);
        }

        [Test]
        public void AFloorPictureIsDarkerAtTheWallsAndHoldsItsRugs()
        {
            foreach (int room in new[] { Furn40Floor.Boutique, Furn40Floor.Furniture, Furn40Floor.Music, Furn40Floor.Pets, Furn40Floor.Home })
            {
                var a = Furn40Floor.Area(room);
                Assert.IsTrue(a.xMin <= -6.4f && a.xMax >= 6.4f && a.yMin <= -6.4f && a.yMax >= 6.4f, "the picture covers the floor of room " + room);
                Color[] px = Furn40Floor.Paint(room, 64);
                Assert.AreEqual(64 * 64, px.Length);
                float wall = 0f, open = 0f;
                for (int j = 10; j < 54; j++) { wall += px[j * 64 + 1].grayscale + px[j * 64 + 62].grayscale; open += px[j * 64 + 12].grayscale + px[j * 64 + 51].grayscale; }
                Assert.Less(wall, open * 0.92f, "darker toward the walls in room " + room);
                foreach (var r in Furn40Floor.Rugs(room)) Assert.IsTrue(Mathf.Abs(r.X) + r.W * 0.5f < 6.5f && Mathf.Abs(r.Z) + r.D * 0.5f < 6.5f, "a rug reaches into a wall in room " + room);
            }
            Assert.AreEqual(0, Furn40Floor.Rugs(Furn40Floor.Home).Count, "her rooms' floors carry no rug: she places them");
            foreach (int kind in new[] { 0, 1 }) Assert.AreEqual(32 * 32, Furn40Floor.Wallpaper(kind, 32).Length);
        }

        [Test]
        public void TheSwitchesAreOnAndAllTurnsThemOff()
        {
            Assert.IsTrue(Furn40.HomePieces && Furn40.Showroom && Furn40.Counters && Furn40.Shelves && Furn40.Rugs && Furn40.Lamps && Furn40.HomeRoom && Furn40.Floors && Furn40.Walls && Furn40.Layout);
            Furn40.All(false);
            bool off = !(Furn40.HomePieces || Furn40.Showroom || Furn40.Counters || Furn40.Shelves || Furn40.Rugs || Furn40.Lamps || Furn40.HomeRoom || Furn40.Floors || Furn40.Walls || Furn40.Layout);
            Furn40.All(true);
            Assert.IsTrue(off);
        }
    }
}
