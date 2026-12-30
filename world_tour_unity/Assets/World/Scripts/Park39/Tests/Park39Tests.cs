using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace WorldTour.World.Park39.Tests
{
    public class Park39Tests
    {
        [SetUp] public void AllOn() { Set(true); }
        [TearDown] public void Restore() { Set(true); }
        static void Set(bool on) { Park39.Trees = Park39.Shrubs = Park39.Beds = Park39.Water = Park39.Furniture = Park39.Stonework = Park39.Paving = Park39.Tufts = Park39.Snow = Park39.Fronts = Park39.Shade = Park39.Horizon = on; }

        static void Span(Part39 p, out Vector3 lo, out Vector3 hi)
        {
            lo = Vector3.one * 1e9f; hi = -lo;
            foreach (var v in p.P) { lo = Vector3.Min(lo, v); hi = Vector3.Max(hi, v); }
        }

        static void Sound(Part39 p)
        {
            Assert.AreEqual(p.P.Count, p.N.Count); Assert.AreEqual(p.P.Count, p.UV.Count); Assert.AreEqual(0, p.T.Count % 3);
            foreach (int t in p.T) Assert.IsTrue(t >= 0 && t < p.P.Count);
            foreach (var v in p.P) Assert.IsFalse(float.IsNaN(v.x + v.y + v.z) || float.IsInfinity(v.x + v.y + v.z));
            foreach (var n in p.N) Assert.AreEqual(1f, n.magnitude, 0.02f);
        }

        static Part39 Box(string mat, Vector3 c, Vector3 s)
        {
            var p = new Part39(mat); G39.Box(p, c, s, 0f); return p;
        }

        static Part39 OldTree(Vector3 foot, float radius, int tris)
        {
            var p = new Part39(Tree39.Material);
            for (int i = 0; i < 8; i++) p.Vert(foot + G39.Yaw(G39.V(radius, 0, 0), i * 45f), Vector3.right);
            p.Vert(foot + Vector3.up * 5f, Vector3.up);
            for (int i = 0; i < tris; i++) p.T.AddRange(new[] { i % 8, (i + 1) % 8, 8 });
            return p;
        }

        [Test] public void EverySwitchStartsOn()
        {
            Assert.IsTrue(Park39.Trees && Park39.Shrubs && Park39.Beds && Park39.Water && Park39.Furniture && Park39.Stonework && Park39.Paving && Park39.Tufts && Park39.Snow && Park39.Fronts && Park39.Shade && Park39.Horizon);
        }

        [Test] public void TreesStayInTheirRoomAndBudget()
        {
            for (int kind = 0; kind < 3; kind++)
                for (int cool = 0; cool < 2; cool++)
                {
                    var t = Tree39.Build(kind, cool); Sound(t); Span(t, out var lo, out var hi);
                    Assert.Less(Mathf.Max(hi.x, hi.z, -lo.x, -lo.z), Tree39.MaxRadius + 0.6f);
                    Assert.Less(hi.y, Tree39.MaxHeight); Assert.Less(hi.y * Tree39.Fit, 9.4f); Assert.Greater(lo.y, -0.1f);
                    Assert.Less(t.Triangles, 8000);
                    var snow = Tree39.Snow(kind, "xm_snow"); Sound(snow); Assert.Greater(snow.Triangles, 0);
                }
            Assert.Less(Plants39.FarTree(0).Triangles, 700);
        }

        [Test] public void ATreeIsASharedShapeStoodOnTheOldFoot()
        {
            var foot = G39.V(4f, 0.15f, 17f);
            var r = Dress39.Dress("Fade12_Tree_Street_1", new List<Part39> { OldTree(foot, 0.5f, 2000) });
            Assert.IsNotNull(r); StringAssert.StartsWith("tree", r.Shared);
            Assert.AreEqual(foot.x, r.At.x, 0.01f); Assert.AreEqual(foot.z, r.At.z, 0.01f); Assert.AreEqual(Tree39.Fit, r.Scale, 0.01f);
            var far = Dress39.Dress("Fade12_Tree_South_1", new List<Part39> { OldTree(foot, 0.42f, 800) });
            StringAssert.StartsWith("treefar", far.Shared);
            Park39.Trees = false;
            Assert.IsNull(Dress39.Dress("Fade12_Tree_Street_1", new List<Part39> { OldTree(foot, 0.5f, 2000) }));
        }

        [Test] public void TheHillsAndBackRowsAreLeftAlone()
        {
            foreach (var n in new[] { "Hill_leaf_a", "BackRows_brown", "OutskirtsFar_leaf_b", "OuterFillers_hedge" })
                Assert.IsNull(Dress39.Dress(n, new List<Part39> { Box("t12_leaf_b", Vector3.zero, Vector3.one) }), n);
        }

        [Test] public void AHedgeKeepsItsFootprint()
        {
            var old = new Part39("t12_hedge");
            for (int i = 0; i < 600; i++) old.Vert(G39.V(-3f + 6f * (i % 100) / 99f, 0.9f * ((i / 100) % 2), (i / 200) * 0.4f - 0.4f), Vector3.up);
            for (int i = 0; i + 3 < 600; i++) old.T.AddRange(new[] { i, i + 1, i + 2 });
            var h = Plants39.Greenery(old); Sound(h); Span(h, out var lo, out var hi);
            Assert.Greater(lo.x, -3.3f); Assert.Less(hi.x, 3.3f); Assert.Greater(lo.z, -0.6f); Assert.Less(hi.z, 0.6f); Assert.Less(hi.y, 1.3f);
        }

        [Test] public void OnlyPotsBecomeStone()
        {
            Assert.IsNull(Plants39.Pots(Box("t12_orange", Vector3.zero, G39.V(4f, 1f, 4f))));
        }

        [Test] public void WaterRipplesWhereItWas()
        {
            var old = new Part39("t12_water");
            for (int i = 0; i < 16; i++) old.Vert(G39.V(-32.5f, 0.07f, -15f) + G39.Yaw(G39.V(5f, 0, 0), i * 22.5f), Vector3.up);
            old.Vert(G39.V(-32.5f, 0.07f, -15f), Vector3.up);
            for (int i = 0; i < 16; i++) old.Tri(16, i, (i + 1) % 16);
            var w = Water39.Surface(old); Sound(w); Span(w, out var lo, out var hi);
            Assert.AreEqual(0.07f, lo.y, 0.001f); Assert.AreEqual(0.07f, hi.y, 0.001f); Assert.AreEqual(-37.5f, lo.x, 0.05f); Assert.AreEqual(-27.5f, hi.x, 0.05f);
            Assert.IsTrue(Plants39.InWater(-32.5f, -15f)); Assert.IsTrue(Plants39.InWater(-22f, -6f)); Assert.IsFalse(Plants39.InWater(-10f, 0f));
        }

        [Test] public void ALampAndABollardStandWhereTheyStood()
        {
            var at = G39.V(2f, 0.15f, 8f);
            var lamp = Props39.Lamp(new List<Part39> { Box("t12_iron", at + Vector3.up * 2f, G39.V(0.4f, 4f, 0.4f)), Box("t12_lantern", at + Vector3.up * 3.75f, G39.V(0.3f, 0.45f, 0.3f)) });
            Assert.AreEqual("lamp", lamp.Shared); Assert.AreEqual(2f, lamp.At.x, 0.01f); Assert.AreEqual(8f, lamp.At.z, 0.01f); Assert.AreEqual(0.15f, lamp.At.y, 0.01f);
            foreach (var p in lamp.Parts) Sound(p);
            var b = Props39.Bollard(new List<Part39> { Box("t12_iron", at + Vector3.up * 0.5f, G39.V(0.28f, 1f, 0.28f)) });
            Span(b.Parts[0], out var lo, out var hi); Assert.AreEqual(1.02f, hi.y - lo.y, 0.05f); Assert.Less(hi.x, 0.2f);
            Assert.IsNull(Props39.Bollard(new List<Part39> { Box("t12_iron", at, Vector3.one), Box("t12_white", at, Vector3.one) }));
        }

        [Test] public void TheKerbsAndTheBorderKeepTheCrossingsAndTheSquareFlat()
        {
            var k = new Part39("t12_curb"); Ground39.Kerbs(k); Sound(k); Span(k, out var lo, out var hi);
            Assert.Less(hi.y, 0.2f);
            foreach (var v in k.P) Assert.IsFalse(v.x > -0.1f && v.x < 4.1f, "a kerb stone in the crossing");
            var m = new Part39("t12_brickpave"); Ground39.Border(m); Sound(m); Span(m, out lo, out hi);
            Assert.Greater(lo.y, 0.004f); Assert.Less(hi.y, 0.02f);
            for (int i = 0; i < m.T.Count; i += 3) Assert.Greater(Vector3.Cross(m.P[m.T[i + 1]] - m.P[m.T[i]], m.P[m.T[i + 2]] - m.P[m.T[i]]).y, 0f);
        }

        [Test] public void AShopFrontAddsNoMaterialAndStaysOnItsBuilding()
        {
            foreach (var shop in Front39.Shops)
            {
                var has = new HashSet<string> { shop.Paint, "trim_white", "iron", "white", "yellow", "leaf_b" };
                var parts = Front39.Build(shop, has);
                Assert.Greater(parts.Count, 3, shop.Name);
                foreach (var p in parts.Values)
                {
                    Assert.IsTrue(has.Contains(p.Material.Substring(4)), shop.Name + " asks for " + p.Material);
                    Sound(p); Span(p, out var lo, out var hi);
                    Assert.Greater(lo.x, shop.X - shop.W / 2f - 0.5f, shop.Name); Assert.Less(hi.x, shop.X + shop.W / 2f + 0.5f, shop.Name);
                    Assert.Greater(lo.z, Front39.RowZ - 2.2f, shop.Name); Assert.Greater(lo.y, 0f, shop.Name);
                }
                var paint = parts["t12_" + shop.Paint];
                // nothing solid in front of the door below head height
                for (int i = 0; i < paint.P.Count; i++)
                {
                    var v = paint.P[i];
                    Assert.IsFalse(Mathf.Abs(v.x - shop.X - shop.DoorX) < 0.6f && v.y > 0.3f && v.y < 2.4f && v.z < Front39.RowZ + 0.4f && v.z > Front39.RowZ - 0.3f, shop.Name + " door " + v);
                }
            }
        }

        [Test] public void OnlySmallObjectsAreFoldedIntoTheirOwnBuilding()
        {
            var names = new HashSet<string> { "Bakery_brass", "Bakery_yellow", "Bakery_stone", "Bakery_trim_white", "PetShop_brass" };
            var f = Lit39.Folded(names);
            Assert.AreEqual("Bakery_yellow", f["Bakery_brass"]); Assert.AreEqual("Bakery_trim_white", f["Bakery_stone"]); Assert.IsFalse(f.ContainsKey("PetShop_brass"));
            Park39.Fronts = false;
            Assert.AreEqual(0, Lit39.Folded(names).Count);
        }

        [Test] public void AddedPiecesReadOnePointOfTheLightmapEach()
        {
            var t = Box("t12_stone", Vector3.zero, Vector3.one * 2f);
            for (int i = 0; i < t.P.Count; i++) t.UV2.Add(new Vector2(i / 100f, 0.5f));
            var add = Box("t12_stone", G39.V(0, 0, -1.2f), Vector3.one * 0.3f);
            G39.Box(add, G39.V(3f, 0, 0), Vector3.one * 0.3f, 0f);
            int before = t.P.Count;
            Lit39.Append(t, add);
            Assert.AreEqual(t.P.Count, t.UV2.Count); Assert.AreEqual(before + add.P.Count, t.P.Count); Sound(t);
            var seen = new HashSet<Vector2>(); for (int i = before; i < t.P.Count; i++) seen.Add(t.UV2[i]);
            Assert.LessOrEqual(seen.Count, 2);
            var probe = Box("t12_stone", Vector3.zero, Vector3.one); Lit39.Append(probe, add); Assert.AreEqual(0, probe.UV2.Count);
        }

        [Test] public void TheSouthHousesGetWindowsInTheirOwnMaterials()
        {
            var parts = new List<Part39> { Box("t12_brick_red", G39.V(0, 2f, -45f), G39.V(8f, 8f, 7f)), Box("t12_trim_white", G39.V(0, 1f, -41.6f), Vector3.one),
                Box("t12_glass_window", G39.V(0, 1.5f, -41.6f), Vector3.one), Box("t12_roof_flat", G39.V(0, 6.1f, -45f), G39.V(8f, 0.1f, 7f)) };
            var add = Lit39.Multi("Fade12_House_South_03", parts);
            Assert.AreEqual(3, add.Count);
            foreach (var p in add) { Sound(p); Assert.IsTrue(parts.Exists(q => q.Material == p.Material)); Span(p, out var lo, out var hi); Assert.Greater(lo.x, -4.4f); Assert.Less(hi.x, 4.4f); }
            Assert.AreEqual(0, Lit39.Multi("Fade12_Bench_1", parts).Count);
        }

        [Test] public void TheTreeBeltStandsBehindTheSouthHouses()
        {
            for (int i = 0; i < 4; i++) { var b = Horizon39.Belt(i); Sound(b); Span(b, out var lo, out var hi); Assert.Less(hi.z, -50f); Assert.Greater(b.Triangles, 0); }
            var r = Horizon39.Ridges(); Sound(r); Span(r, out var a, out var c); Assert.Less(c.z, -55f); Assert.Less(c.y, 20f);
        }

        [Test] public void ShadeLiesUnderThingsThatStandOnTheGround()
        {
            var m = new Part39(Shade39.Material);
            Shade39.Under(m, "Fade12_Bollard_2", G39.V(-1f, 0f, 3f), G39.V(-0.7f, 1f, 3.3f)); Assert.AreEqual(2, m.Triangles);
            Shade39.Under(m, "Bakery_trim_white", Vector3.zero, Vector3.one); Shade39.Under(m, "Fade12_Lamp_1", G39.V(0, 3f, 0), Vector3.one * 4f); Assert.AreEqual(2, m.Triangles);
            Shade39.Walls(m); Sound(m);
            var px = Shade39.Texture(16); Assert.AreEqual(0, px[0].a); Assert.Greater(px[8 * 16 + 8].a, 80);
        }

        [Test] public void TheNewTexturesAreCalm()
        {
            var sq = Tex39.Square(128); var road = Tex39.Road(128);
            float Mean(Color32[] p) { float s = 0; foreach (var c in p) s += c.r + c.g + c.b; return s / (p.Length * 3f); }
            Assert.Greater(Mean(sq), Mean(road) + 20f);   // the square is clearly lighter than the road
            var crowns = new Color32[64 * 64]; for (int i = 0; i < crowns.Length; i++) crowns[i] = new Color32(9, 9, 9, 255);
            Tex39.Crowns(crowns, 64);
            Assert.Greater(crowns[0].g, crowns[64 * 40].g);   // light at v = 0, deeper further up
            Assert.AreEqual(9, crowns[64 * 60].g);            // the bark row is left
        }

        [Test] public void ClumpsKeepToOpenGrass()
        {
            var path = new Part39("t12_path");
            int a = path.Vert(G39.V(-48, 0, -24), Vector3.up), b = path.Vert(G39.V(-27, 0, -24), Vector3.up), c = path.Vert(G39.V(-27, 0, 7), Vector3.up), d = path.Vert(G39.V(-48, 0, 7), Vector3.up);
            path.Quad(a, b, c, d);
            var ground = new List<Part39> { path };
            var spots = Ground39.Drifts(ground, 41, 0.55f);
            Assert.Greater(spots.Count, 5);
            foreach (var s in spots) { Assert.Greater(s.x, -27f); Assert.IsFalse(Plants39.InWater(s.x, s.z)); }
        }

        [Test] public void SnowIsRemadeOnlyWhenWanted()
        {
            var r = Dress39.Dress("Fade12_Tree_Street_1", new List<Part39> { OldTree(Vector3.zero, 0.5f, 2000) });
            var s = Dress39.Snow("Fade12_Tree_Street_1", r, "xm_snow");
            Assert.IsNotNull(s); Assert.AreEqual(r.At, s.At); Assert.AreEqual(r.Yaw, s.Yaw);
            Park39.Snow = false;
            Assert.IsNull(Dress39.Snow("Fade12_Tree_Street_1", r, "xm_snow"));
        }
    }
}
