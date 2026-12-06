using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace WorldTour.World.Tests
{
    /// <summary>Stage 13 GREMSET: the fourteen game-ready gremlin prefabs (six Fuzzballs and Wireheads, eight bosses): they exist, carry one look, have no collider, stay inside the size and vertex budgets, and every move runs.</summary>
    public class Gremlin13ArtTests
    {
        const string Dir = "Assets/World/Art13/Gremlins/Resources/Grem13/";
        static readonly string[] Venues = { "coffee", "records", "rec", "rooftop", "club", "theater", "arena", "festival" };
        static IEnumerable<string> All()
        {
            foreach (var k in new[] { "fuzz", "wire" }) foreach (var s in new[] { "s", "m", "l" }) yield return "grem13_" + k + "_" + s;
            foreach (var v in Venues) yield return "grem13_boss_" + v;
        }
        static GameObject Make(string n)
        {
            var p = AssetDatabase.LoadAssetAtPath<GameObject>(Dir + n + ".prefab");
            Assert.IsNotNull(p, n);
            return (GameObject)PrefabUtility.InstantiatePrefab(p);
        }
        static int Verts(GameObject g) { return g.GetComponentsInChildren<MeshFilter>(true).Sum(f => f.sharedMesh != null ? f.sharedMesh.vertexCount : 0); }
        static Bounds BoundsOf(GameObject g)
        {
            var rs = g.GetComponentsInChildren<MeshRenderer>(true);
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b;
        }

        [Test]
        public void EveryPrefab_ExistsWithOneLookAndNoCollider()
        {
            foreach (var n in All())
            {
                var g = Make(n);
                try
                {
                    Assert.AreEqual(1, g.GetComponentsInChildren<Gremlin13Look>(true).Length, n);
                    Assert.IsNotNull(g.GetComponent<Gremlin13Look>(), n);
                    Assert.AreEqual(0, g.GetComponentsInChildren<Collider>(true).Length, n + " has a collider");
                    Assert.AreEqual(0, g.GetComponentsInChildren<Collider2D>(true).Length, n);
                    Assert.IsNotNull(g.GetComponent<Gremlin13Look>().rig, n);
                    Assert.IsNotNull(g.GetComponent<Gremlin13Look>().confetti, n); Assert.IsNotNull(g.GetComponent<Gremlin13Look>().notes, n); Assert.IsNotNull(g.GetComponent<Gremlin13Look>().sparks, n);
                    Assert.AreEqual(Vector3.zero, g.transform.position, n);
                }
                finally { Object.DestroyImmediate(g); }
            }
        }

        [Test]
        public void KindSizeAndBossId_AreRight()
        {
            foreach (var n in All())
            {
                var g = Make(n);
                try
                {
                    var l = g.GetComponent<Gremlin13Look>();
                    if (n.Contains("_boss_")) { Assert.AreEqual(Grem13Kind.Boss, l.Kind, n); Assert.IsTrue(n.EndsWith(l.bossId), n); }
                    else
                    {
                        Assert.AreEqual(n.Contains("_fuzz_") ? Grem13Kind.Fuzz : Grem13Kind.Wire, l.Kind, n);
                        Assert.AreEqual(n.EndsWith("_s") ? Grem13Size.S : n.EndsWith("_m") ? Grem13Size.M : Grem13Size.L, l.Size, n);
                    }
                }
                finally { Object.DestroyImmediate(g); }
            }
        }

        [Test]
        public void VertexBudgets_FuzzAndWireUnder6500_BossesUnder10000()
        {
            var sb = new System.Text.StringBuilder();
            foreach (var n in All())
            {
                var g = Make(n);
                try
                {
                    int v = Verts(g); sb.Append(n).Append('=').Append(v).Append(' ');
                    Assert.Less(v, n.Contains("_boss_") ? 10000 : 6500, n + " has " + v + " vertices");
                    Assert.Greater(v, 1500, n);
                }
                finally { Object.DestroyImmediate(g); }
            }
            Debug.Log("WT_GREM13_ART_VERTS " + sb);
        }

        [Test]
        public void Sizes_AreInRange()
        {
            foreach (var n in All())
            {
                var g = Make(n);
                try
                {
                    var b = BoundsOf(g);
                    if (n.Contains("_fuzz_")) { Assert.Greater(b.size.y, 0.4f, n); Assert.Less(b.size.y, 1.6f, n); Assert.Less(b.size.x, 1.8f, n); }
                    else if (n.Contains("_wire_")) { Assert.Greater(b.size.y, 0.7f, n); Assert.Less(b.size.y, 2.3f, n); Assert.Less(b.size.x, 1.8f, n); }
                    else { Assert.Greater(b.size.y, 1.7f, n); Assert.Less(b.size.y, 3.4f, n); Assert.Less(b.size.x, 5.2f, n); }
                    Assert.Greater(b.min.y, -0.1f, n + " sinks below the floor");
                    Assert.Less(b.min.y, 0.1f, n + " floats");
                }
                finally { Object.DestroyImmediate(g); }
            }
        }

        [Test]
        public void Colours_SixDistinctForTheSmallKinds_FixedForBosses()
        {
            foreach (var n in All().Where(x => !x.Contains("_boss_")))
            {
                var g = Make(n);
                try
                {
                    var l = g.GetComponent<Gremlin13Look>(); var seen = new HashSet<string>();
                    for (int i = 0; i < Gremlin13Look.ColorCount; i++) { l.SetColorIndex(i); seen.Add(l.Color.ToString()); }
                    Assert.AreEqual(6, seen.Count, n);
                    Assert.IsTrue(l.tinted.Length >= 2, n);
                    l.SetColorIndex(-1); Assert.AreEqual(5, l.ColorIndex, n);
                }
                finally { Object.DestroyImmediate(g); }
            }
        }

        [Test]
        public void EveryMove_RunsWithoutThrowing_AndPopFinishes()
        {
            foreach (var n in All())
            {
                var g = Make(n);
                try
                {
                    var l = g.GetComponent<Gremlin13Look>(); l.seedOverride = 1f; l.Idle();
                    float t = 0f; void Run(int frames) { for (int i = 0; i < frames; i++) { t += 1f / 30f; l.Step(1f / 30f, t); } }
                    Run(5);
                    l.Bounce(); Run(10); l.Hit(1f); Run(10); l.Hit(0.3f); Run(10); l.Cheeky(); Run(20);
                    l.Stun(); Assert.IsTrue(l.Stunned, n); Run(10); l.Unstun(); Assert.IsFalse(l.Stunned, n);
                    l.Hide(true); Run(20); Assert.IsTrue(l.Hidden, n); l.Hide(false); Run(20); Assert.IsFalse(l.Hidden, n);
                    Assert.Less(l.Scale, 1f, n + " did not shrink");
                    Assert.GreaterOrEqual(l.Scale, 0.3f - 1e-3f, n);
                    if (l.Kind == Grem13Kind.Boss) Assert.GreaterOrEqual(l.Scale, 0.78f - 1e-3f, n + " a boss shrinks only a little");
                    l.Idle(); Assert.AreEqual(1f, l.Scale, 1e-4f, n);
                    bool fin = false; l.Finished += () => fin = true;
                    l.Pop(); Run(90); Assert.IsTrue(l.Popped && l.Done && fin, n);
                    Run(60); Assert.IsFalse(g.activeSelf, n + " still active after the pop");
                    l.Idle(); Assert.IsTrue(g.activeSelf, n); Assert.IsFalse(l.Done, n);
                    l.Flee(); Run(60); Assert.IsTrue(l.Fled && l.Done, n);
                    l.Idle(); Run(3);
                }
                finally { Object.DestroyImmediate(g); }
            }
        }

        [Test]
        public void Hits_FuzzNeedsAboutFiveFirstTryHits_BossNeedsMany()
        {
            var g = Make("grem13_fuzz_m"); var b = Make("grem13_boss_club");
            try
            {
                var f = g.GetComponent<Gremlin13Look>(); var bo = b.GetComponent<Gremlin13Look>();
                f.Idle(); bo.Idle();
                for (int i = 0; i < 3; i++) { f.Hit(1f); bo.Hit(1f); }
                Assert.AreEqual(1f - 3f * 0.22f, f.Scale, 1e-3f);
                Assert.Greater(bo.Scale, 0.9f);
            }
            finally { Object.DestroyImmediate(g); Object.DestroyImmediate(b); }
        }

        [Test]
        public void WireFaces_IdleStaticSad()
        {
            foreach (var s in new[] { "s", "m", "l" })
            {
                var g = Make("grem13_wire_" + s);
                try
                {
                    var l = g.GetComponent<Gremlin13Look>(); l.Idle();
                    Assert.IsNotNull(l.faceIdle); Assert.IsNotNull(l.faceStatic); Assert.IsNotNull(l.faceSad); Assert.IsNotNull(l.screenStatic); Assert.IsNotNull(l.screenClear);
                    l.ShowFace(0); Assert.IsTrue(l.faceIdle.activeSelf && !l.faceStatic.activeSelf && !l.faceSad.activeSelf && !l.screenStatic.activeSelf && l.screenClear.activeSelf);
                    l.Stun(); Assert.IsTrue(!l.faceIdle.activeSelf && l.faceStatic.activeSelf && !l.faceSad.activeSelf && l.screenStatic.activeSelf && !l.screenClear.activeSelf);
                    l.Idle(); l.Flee(); Assert.IsTrue(l.faceSad.activeSelf && !l.faceIdle.activeSelf);
                }
                finally { Object.DestroyImmediate(g); }
            }
        }

        [Test]
        public void SmallKinds_CarryTwoPropsOnePerColourParity()
        {
            foreach (var n in All().Where(x => !x.Contains("_boss_")))
            {
                var g = Make(n);
                try
                {
                    var l = g.GetComponent<Gremlin13Look>(); l.Idle();
                    Assert.AreEqual(2, l.props.Length, n);
                    l.SetColorIndex(0); Assert.IsTrue(l.props[0].activeSelf && !l.props[1].activeSelf, n);
                    l.SetColorIndex(1); Assert.IsTrue(!l.props[0].activeSelf && l.props[1].activeSelf, n);
                }
                finally { Object.DestroyImmediate(g); }
            }
        }

        // ---------------------------------------------------------------- round 2: the reward art
        const string TrophyDir = "Assets/World/Art13/Rewards/Resources/HomeSpecial/", StickerDir = "Assets/Art/Sprites/stickers/";

        [Test]
        public void Trophies_FitOneCell_StandOnTheFloor_AndStayUnder3kVertices()
        {
            var log = new System.Text.StringBuilder("WT_GREM13_TROPHY_VERTS");
            foreach (var v in Venues)
            {
                var p = AssetDatabase.LoadAssetAtPath<GameObject>(TrophyDir + "furn_trophy_" + v + ".prefab");
                Assert.IsNotNull(p, v);
                Assert.IsNotNull(Resources.Load<GameObject>("HomeSpecial/furn_trophy_" + v), "HomeStock finds it by Resources.Load: " + v);
                var g = (GameObject)PrefabUtility.InstantiatePrefab(p);
                try
                {
                    var b = BoundsOf(g);
                    Assert.That(b.size.x, Is.LessThanOrEqualTo(0.5f), v + " one 0.5 m cell wide"); Assert.That(b.size.z, Is.LessThanOrEqualTo(0.5f), v + " one cell deep");
                    Assert.That(b.size.y, Is.InRange(0.55f, 0.8f), v + " height"); Assert.That(b.min.y, Is.InRange(-0.01f, 0.01f), v + " on the floor");
                    Assert.That(b.center.x, Is.InRange(-0.03f, 0.03f), v); Assert.That(b.center.z, Is.InRange(-0.03f, 0.03f), v + " pivot at the middle of the footprint");
                    Assert.AreEqual(0, g.GetComponentsInChildren<Collider>(true).Length, v + " no collider");
                    int n = Verts(g); Assert.That(n, Is.LessThan(3000), v + " vertices"); log.Append(' ').Append(v).Append('=').Append(n);
                    foreach (var r in g.GetComponentsInChildren<MeshRenderer>(true)) foreach (var m in r.sharedMaterials) Assert.IsNotNull(m, v + " material");
                }
                finally { Object.DestroyImmediate(g); }
            }
            Debug.Log(log.ToString());
        }

        [Test]
        public void BossStickers_Import_InBothSizes_AndAreInTheManifest()
        {
            string manifest = System.IO.File.ReadAllText("Assets/Art/Sprites/manifest.json");
            foreach (var v in Venues)
            {
                var a = AssetDatabase.LoadAssetAtPath<Sprite>(StickerDir + "boss_" + v + ".png"); var s = AssetDatabase.LoadAssetAtPath<Sprite>(StickerDir + "boss_" + v + "_sm.png");
                Assert.IsNotNull(a, v); Assert.IsNotNull(s, v + " small");
                Assert.AreEqual(356, Mathf.RoundToInt(a.rect.width), v); Assert.AreEqual(340, Mathf.RoundToInt(a.rect.height), v);
                Assert.AreEqual(168, Mathf.RoundToInt(s.rect.width), v); Assert.AreEqual(160, Mathf.RoundToInt(s.rect.height), v);
                Assert.AreEqual(200f, a.pixelsPerUnit, v);
                Assert.IsTrue(manifest.Contains("\"name\": \"boss_" + v + "\"") && manifest.Contains("\"name\": \"boss_" + v + "_sm\""), v + " in manifest.json");
            }
        }

        [Test]
        public void AmpProp_Exists_AboutOnePointTwoMetres_NoCollider()
        {
            var g = Make("grem13_amp");
            try
            {
                var b = BoundsOf(g);
                Assert.That(b.size.y, Is.InRange(1.0f, 1.4f)); Assert.That(b.size.x, Is.InRange(0.6f, 1.4f)); Assert.That(b.min.y, Is.InRange(-0.01f, 0.01f), "on the floor");
                Assert.AreEqual(0, g.GetComponentsInChildren<Collider>(true).Length);
                Assert.That(Verts(g), Is.LessThan(4000));
                Assert.AreEqual(0, g.GetComponentsInChildren<Gremlin13Look>(true).Length, "a prop, not a gremlin");
            }
            finally { Object.DestroyImmediate(g); }
        }
    }
}
