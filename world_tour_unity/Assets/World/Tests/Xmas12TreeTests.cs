using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace WorldTour.World.Tests
{
    /// <summary>Stage 12X.1 polish (XMASTREE): the big tree's ornament sections stand on the tree (not 27 m away, the old offset bug), the six sections exist and are full, the star's glow is there, and the snow banks are low and have no colliders.</summary>
    public class Xmas12TreeTests
    {
        const string ScenePath = "Assets/World/Season/Christmas/Hub12_Xmas.unity";
        static readonly Vector3 TreeC = new Vector3(27f, 0f, 1.5f);

        static Scene Open() { return EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive); }

        [Test]
        public void Tree_SixSections_StandOnTheTree_AndAreFull()
        {
            var sc = Open();
            try
            {
                var root = sc.GetRootGameObjects().First(g => g.name == "Xmas12Root").transform;
                int verts = 0;
                for (int s = 1; s <= 6; s++)
                {
                    var sec = root.Find("XmasTree/XmasTree_Section_" + s);
                    Assert.IsNotNull(sec, "XmasTree_Section_" + s);
                    var mr = sec.GetComponentInChildren<MeshRenderer>(true);
                    Assert.IsNotNull(mr, "section " + s + " has a renderer");
                    var mf = mr.GetComponent<MeshFilter>();
                    Assert.Greater(mf.sharedMesh.vertexCount, 800, "section " + s + " is full of baubles, beads and bulbs");
                    verts += mf.sharedMesh.vertexCount;
                    Vector3 c = mr.bounds.center;
                    Assert.Less(Mathf.Abs(c.x - TreeC.x), 3.2f, "section " + s + " x: " + c);
                    Assert.Less(Mathf.Abs(c.z - TreeC.z), 3.2f, "section " + s + " z: " + c);
                    Assert.Greater(c.y, 0.3f); Assert.Less(c.y, 10f);
                }
                Assert.Greater(verts, 15000, "all baubles, beads and bulbs");
            }
            finally { EditorSceneManager.CloseScene(sc, true); }
        }

        [Test]
        public void Tree_HasAStarGlow_AndTheBodyIsSmooth()
        {
            var sc = Open();
            try
            {
                var root = sc.GetRootGameObjects().First(g => g.name == "Xmas12Root").transform;
                var halo = root.Find("XmasTree/XmasTree_Halo");
                Assert.IsNotNull(halo, "the star's glow shells");
                var hr = halo.GetComponent<MeshRenderer>();
                Assert.IsTrue(hr.sharedMaterial.shader.name.Contains("Unlit"));
                Assert.Greater(halo.GetComponent<MeshFilter>().sharedMesh.bounds.size.y, 3f);
                var body = root.Find("XmasTree/Fade12_XmasTree_Body").GetComponent<MeshFilter>().sharedMesh;
                Assert.Greater(body.vertexCount, 8000, "scalloped, smooth tiers");
            }
            finally { EditorSceneManager.CloseScene(sc, true); }
        }

        [Test]
        public void SnowBanks_AreLow_AndHaveNoColliders()
        {
            var sc = Open();
            try
            {
                var root = sc.GetRootGameObjects().First(g => g.name == "Xmas12Root").transform;
                var banks = root.Find("Xmas12Banks");
                Assert.IsNotNull(banks, "banks object");
                Assert.Greater(banks.childCount, 0);
                foreach (var mr in banks.GetComponentsInChildren<MeshRenderer>(true))
                {
                    Assert.Less(mr.bounds.max.y, 0.35f, mr.name + " is a low bank");
                    Assert.IsNull(mr.GetComponent<Collider>(), mr.name + " has no collider");
                }
                Assert.AreEqual(0, banks.GetComponentsInChildren<Collider>(true).Length);
            }
            finally { EditorSceneManager.CloseScene(sc, true); }
        }
    }
}
