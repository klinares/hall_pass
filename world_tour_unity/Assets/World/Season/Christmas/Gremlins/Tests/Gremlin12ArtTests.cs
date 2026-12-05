using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace WorldTour.World.Tests
{
    /// <summary>Stage 12X gremlins (GREMART): the ornament thief prefab and its look, the tree hook and the hiding spots, the topper and the star sticker art.</summary>
    public class Gremlin12ArtTests
    {
        const string PrefabPath = "Assets/World/Season/Christmas/Gremlins/Gremlin12.prefab", TopperPath = "Assets/World/Season/Christmas/Gremlins/Topper/furn_tree_topper.prefab",
            ScenePath = "Assets/World/Season/Christmas/Hub12_Xmas.unity";

        static GameObject Make()
        {
            var p = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Assert.IsNotNull(p, PrefabPath);
            return (GameObject)PrefabUtility.InstantiatePrefab(p);
        }

        static Bounds BoundsOf(GameObject g)
        {
            var rs = g.GetComponentsInChildren<MeshRenderer>(true).Where(r => !(r.GetComponent<MeshFilter>().sharedMesh.name == "Gm_Shadow")).ToArray();
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b;
        }

        [Test]
        public void Prefab_HasTheLook_AllPartsSet()
        {
            var g = Make();
            try
            {
                var l = g.GetComponent<Gremlin12Look>();
                Assert.IsNotNull(l);
                Assert.IsNotNull(l.rig); Assert.IsNotNull(l.eyes); Assert.IsNotNull(l.pupilL); Assert.IsNotNull(l.pupilR); Assert.IsNotNull(l.tongue); Assert.IsNotNull(l.hat);
                Assert.IsNotNull(l.cables); Assert.IsNotNull(l.armL); Assert.IsNotNull(l.armR); Assert.IsNotNull(l.shadow);
                Assert.IsNotNull(l.confetti); Assert.IsNotNull(l.notes); Assert.IsNotNull(l.sparks);
                Assert.GreaterOrEqual(l.tinted.Length, 3);
                Assert.IsTrue(l.tinted.All(r => r != null && r.sharedMaterial != null && r.sharedMaterial.shader.name == "WorldTour/Gremlin12Static"), "the body is the TV-static shader");
                Assert.IsTrue(l.tongue.localScale.y > 0.01f, "the prefab keeps the tongue's real size (the look hides it at run time)");
            }
            finally { Object.DestroyImmediate(g); }
        }

        [Test]
        public void Prefab_IsAboutThreeQuartersOfAMetre_AndLight()
        {
            var g = Make();
            try
            {
                var b = BoundsOf(g);
                Assert.That(b.size.y, Is.InRange(0.6f, 0.9f), "height with the hat: " + b.size.y);
                Assert.That(b.size.x, Is.LessThan(1.1f), "width with the cables: " + b.size.x);
                Assert.That(b.min.y, Is.InRange(-0.02f, 0.05f), "stands on the ground");
                int verts = g.GetComponentsInChildren<MeshFilter>(true).Sum(m => m.sharedMesh.vertexCount);
                Assert.Less(verts, 9000, "six gremlins stay cheap: " + verts);
                Assert.IsNull(g.GetComponentInChildren<Collider>(true), "no collider");
            }
            finally { Object.DestroyImmediate(g); }
        }

        [Test]
        public void Colors_SixDistinct_AndSetThroughTheProperty()
        {
            Assert.AreEqual(6, Gremlin12Look.Palette.Length);
            for (int i = 0; i < 6; i++) for (int j = i + 1; j < 6; j++)
                    Assert.Greater(Vector4.Distance(Gremlin12Look.Palette[i], Gremlin12Look.Palette[j]), 0.3f, "colors " + i + " and " + j + " read apart");
            var g = Make();
            try
            {
                var l = g.GetComponent<Gremlin12Look>();
                l.SetColorIndex(3);
                Assert.AreEqual(3, l.ColorIndex);
                Assert.AreEqual(Gremlin12Look.Palette[3], l.Color);
                l.Color = Color.magenta;
                Assert.AreEqual(Color.magenta, l.Color);
                l.SetColorIndex(99);
                Assert.AreEqual(5, l.ColorIndex, "clamped");
            }
            finally { Object.DestroyImmediate(g); }
        }

        [Test]
        public void Hits_ShrinkInSteps_FirstTryMore_ThreeLeaveAThird()
        {
            var g = Make();
            try
            {
                var l = g.GetComponent<Gremlin12Look>();
                Assert.AreEqual(1f, l.Size, 1e-4f);
                l.Hit(1f); float a = l.Size; l.Hit(1f); float b = l.Size; l.Hit(1f); float c = l.Size;
                Assert.Less(a, 1f); Assert.Less(b, a); Assert.Less(c, b);
                Assert.AreEqual(0.34f, c, 0.02f, "three first-try hits");
                l.ResetLook();
                l.Hit(0.5f); float hinted = l.Size;
                l.ResetLook();
                l.Hit(1f); float first = l.Size;
                Assert.Less(hinted, 1f, "a hinted answer still hits");
                Assert.Less(first, hinted, "a first-try hit is stronger");
                l.ResetLook();
                for (int i = 0; i < 12; i++) l.Hit(1.5f);
                Assert.GreaterOrEqual(l.Size, 0.3f - 1e-4f, "never smaller than 0.3");
            }
            finally { Object.DestroyImmediate(g); }
        }

        [Test]
        public void Pop_Flee_AndIdleBringsItBack()
        {
            var g = Make();
            try
            {
                var l = g.GetComponent<Gremlin12Look>();
                l.Pop();
                Assert.IsTrue(l.Popped); Assert.IsFalse(l.Done);
                l.Hit(1f); Assert.AreEqual(1f, l.Size, 1e-4f, "a popped gremlin takes no more hits");
                l.Idle();
                Assert.IsFalse(l.Popped, "Idle revives");
                l.Flee();
                Assert.IsTrue(l.Fled);
                l.ResetLook();
                Assert.IsFalse(l.Fled); Assert.AreEqual(1f, l.Size, 1e-4f);
                l.Cheeky(); l.Bounce();   // no throw
            }
            finally { Object.DestroyImmediate(g); }
        }

        [Test]
        public void TreeLights_SetSection_SetAll_Mask()
        {
            var sc = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            try
            {
                var root = sc.GetRootGameObjects().First(g => g.name == "Xmas12Root").transform;
                var tl = root.Find("XmasTree").GetComponent<Xmas12TreeLights>();
                Assert.IsNotNull(tl, "the hook is on the tree");
                Assert.AreEqual(6, tl.sections.Length);
                Assert.IsTrue(tl.sections.All(s => s != null), "six sections found");
                Assert.AreEqual(63, tl.LitMask, "with no call every section is lit");
                tl.SetAll(false); Assert.AreEqual(0, tl.LitMask);
                tl.SetSection(2, true); tl.SetSection(5, true); Assert.AreEqual(2 | 16, tl.LitMask);
                tl.SetSection(0, true); tl.SetSection(7, true); Assert.AreEqual(2 | 16, tl.LitMask, "out of range does nothing");
                tl.SetAll(true); Assert.AreEqual(63, tl.LitMask);
                Assert.IsNotNull(tl.halo, "the star's halo is on the hook");
            }
            finally { EditorSceneManager.CloseScene(sc, true); }
        }

        [Test]
        public void GremlinSpots_SixMarkers_InTownAndPark_Apart()
        {
            var sc = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            try
            {
                var root = sc.GetRootGameObjects().First(g => g.name == "Xmas12Root").transform;
                var pts = new Vector3[6];
                for (int n = 1; n <= 6; n++)
                {
                    var t = root.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == "Xmas12_GremlinSpot_" + n);
                    Assert.IsNotNull(t, "spot " + n);
                    pts[n - 1] = t.position;
                    Assert.That(Mathf.Abs(t.position.x), Is.LessThan(60f)); Assert.That(t.position.z, Is.InRange(-30f, 14f), "off the main street (z 9 to 16) and inside the park and plaza");
                }
                for (int i = 0; i < 6; i++) for (int j = i + 1; j < 6; j++) Assert.Greater(Vector3.Distance(pts[i], pts[j]), 4f, "spots " + (i + 1) + " and " + (j + 1));
            }
            finally { EditorSceneManager.CloseScene(sc, true); }
        }

        [Test]
        public void Topper_FitsOneCell_AndTheStickerArtExists()
        {
            var p = AssetDatabase.LoadAssetAtPath<GameObject>(TopperPath);
            Assert.IsNotNull(p, TopperPath);
            var g = (GameObject)PrefabUtility.InstantiatePrefab(p);
            try
            {
                var rs = g.GetComponentsInChildren<MeshRenderer>(true);
                var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                Assert.That(b.size.x, Is.LessThanOrEqualTo(0.5f), "one 0.5 m cell wide");
                Assert.That(b.size.z, Is.LessThanOrEqualTo(0.5f), "one 0.5 m cell deep");
                Assert.That(b.size.y, Is.InRange(0.55f, 0.8f));
                Assert.That(b.min.y, Is.InRange(-0.01f, 0.01f), "stands on the floor");
                Assert.That(b.center.x, Is.InRange(-0.02f, 0.02f)); Assert.That(b.center.z, Is.InRange(-0.02f, 0.02f), "pivot at the middle of the footprint");
            }
            finally { Object.DestroyImmediate(g); }
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Sprites/stickers/xmas_star.png"), "star sticker, regular");
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Sprites/stickers/xmas_star_sm.png"), "star sticker, small");
        }
    }
}
