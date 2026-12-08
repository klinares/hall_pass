using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using WorldTour.World.Gameplay;

namespace WorldTour.World.Tests
{
    /// <summary>
    /// Phase 12.5 (STREETB): the club, theater, arena and festival streets (Assets/World/Scenes/Street125_&lt;venue&gt;.unity). Each scene exists and holds the contract (WorldPlace interior
    /// street125_&lt;venue&gt;, PlayerSpawn at the entry's arrive spot, Crew_1 and Crew_2 apart, no ExitSpot / StageSpot / CrowdArea, the stall mark with its Stand), the spawn and the way-back
    /// spot are on open floor with nothing within 2.5 m, the stall and both crew can be reached from the spawn, nothing has a missing material, and the vertex count is reported
    /// (WT_STREET125B_TEST_VERTS). The four entries live in Assets/World/Art125/Streets/B/streets125_B.json (the lead merges them into streets125.json; when the merged file has them
    /// they must be the same numbers).
    /// </summary>
    public class Street125BTests
    {
        static readonly string[] Ids = { "club", "theater", "arena", "festival" };
        const string Scenes = "Assets/World/Scenes/", MyData = "Assets/World/Art125/Streets/B/streets125_B.json", Shared = "Assets/StreamingAssets/streets125.json";

        [System.Serializable] class P { public float x, z, yaw; }
        [System.Serializable] class E { public string venue, scene, label; public P gate, back, arrive, leave; }
        [System.Serializable] class F { public int version; public E[] streets; }

        static F Load(string path) { return JsonUtility.FromJson<F>(File.ReadAllText(path)); }
        static E Mine(string id) { return Load(MyData).streets.First(s => s.venue == id); }
        static Vector3 V(P p) { return new Vector3(p.x, 0f, p.z); }

        static Scene Open(string id)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            return EditorSceneManager.OpenScene(Scenes + "Street125_" + id + ".unity", OpenSceneMode.Additive);
        }

        static Transform FindT(Scene s, string name)
        {
            foreach (GameObject r in s.GetRootGameObjects()) foreach (Transform t in r.GetComponentsInChildren<Transform>(true)) if (t.name == name) return t;
            return null;
        }

        [Test]
        public void TheFourEntries_AreWellFormed_AndMatchTheSharedFileWhenItHasThem()
        {
            F f = Load(MyData);
            Assert.AreEqual(4, f.streets.Length);
            F shared = File.Exists(Shared) ? Load(Shared) : null;
            foreach (string id in Ids)
            {
                E e = Mine(id);
                Assert.AreEqual("Street125_" + id, e.scene);
                Assert.IsTrue(!string.IsNullOrEmpty(e.label) && e.label.Length <= 24, id + ": label");
                Assert.GreaterOrEqual(Vector3.Distance(V(e.gate), V(e.back)), 2.2f, id + ": back is at least 2.2 m from the gate");
                Assert.GreaterOrEqual(Vector3.Distance(V(e.arrive), V(e.leave)), 2.5f, id + ": leave is at least 2.5 m from arrive");
                Assert.Less(Mathf.Abs(e.gate.x), 13.5f); Assert.Less(Mathf.Abs(e.gate.z), 13.5f);
                E s = shared != null && shared.streets != null ? shared.streets.FirstOrDefault(x => x.venue == id) : null;
                if (s != null)
                {
                    Assert.AreEqual(e.label, s.label, id);
                    foreach (var pair in new[] { (e.gate, s.gate), (e.back, s.back), (e.arrive, s.arrive), (e.leave, s.leave) })
                        Assert.Less(Vector3.Distance(V(pair.Item1), V(pair.Item2)), 0.01f, id + ": the merged entry has the same numbers");
                }
            }
        }

        [Test]
        public void EveryStreet_HoldsTheContract()
        {
            foreach (string id in Ids)
            {
                Scene s = Open(id);
                try
                {
                    E e = Mine(id);
                    var info = Object.FindObjectsByType<WorldPlace>(FindObjectsInactive.Include, FindObjectsSortMode.None).First(w => w.gameObject.scene == s);
                    Assert.AreEqual(id, info.placeId); Assert.AreEqual("street125_" + id, info.interior);
                    Transform spawn = FindT(s, "PlayerSpawn");
                    Assert.IsNotNull(spawn, id + ": PlayerSpawn");
                    Assert.Less(Vector3.Distance(new Vector3(spawn.position.x, 0, spawn.position.z), V(e.arrive)), 0.05f, id + ": PlayerSpawn is the entry's arrive");
                    foreach (string n in new[] { "Player", "Riff", "Main Camera", "SpikeStatus", "ClickMarker", "Crew_1", "Crew_2", "Stall125_wardrobe" }) Assert.IsNotNull(FindT(s, n), id + ": " + n);
                    foreach (string n in new[] { "ExitSpot", "StageSpot", "CrowdArea" }) Assert.IsNull(FindT(s, n), id + ": no " + n);
                    Transform stall = FindT(s, "Stall125_wardrobe");
                    Assert.IsNotNull(stall.GetComponent<Street125StallMark>(), id + ": the stall mark");
                    Assert.IsNotNull(stall.Find("Stand"), id + ": the stall's Stand");
                    Vector3 c1 = FindT(s, "Crew_1").position, c2 = FindT(s, "Crew_2").position; c1.y = c2.y = 0f;
                    Assert.GreaterOrEqual(Vector3.Distance(c1, c2), 2.5f, id + ": crew stand apart");
                    var pc = Object.FindObjectsByType<PlayerController>(FindObjectsInactive.Include, FindObjectsSortMode.None).First(p => p.gameObject.scene == s);
                    Assert.GreaterOrEqual(pc.bounds, 22f, id + ": the walk bounds hold the street");
                }
                finally { EditorSceneManager.CloseScene(s, true); }
            }
        }

        [Test]
        public void TheSpawnAndTheWayBackSpot_AreOpenFloorWithNothingWithin2_5m_AndTheStallAndCrewAreReachable()
        {
            foreach (string id in Ids)
            {
                Scene s = Open(id);
                try
                {
                    E e = Mine(id);
                    var blocked = WardrobePlacesTests.BlockedFunc(s);
                    foreach (var spot in new[] { V(e.arrive), V(e.leave) })
                    {
                        Assert.IsFalse(blocked(spot, PlayerController.PlanMargin), id + ": " + spot + " is open floor");
                        for (float a = 0; a < 360f; a += 30f)
                            Assert.IsFalse(blocked(spot + Quaternion.Euler(0, a, 0) * Vector3.forward * 2.4f, 0f), id + ": nothing within 2.4 m of " + spot + " (angle " + a + ")");
                    }
                    var targets = new List<(string, Vector3)> { ("leave", V(e.leave)), ("stall", FindT(s, "Stall125_wardrobe").Find("Stand").position) };
                    foreach (string n in new[] { "Crew_1", "Crew_2" }) { Vector3 p = FindT(s, n).position; targets.Add((n, p + new Vector3(0, 0, -1.2f))); }
                    foreach (var t in targets)
                    {
                        bool reached;
                        var path = PathGrid.Find(V(e.arrive), new Vector3(t.Item2.x, 0, t.Item2.z), 22f, p => blocked(p, PlayerController.PlanMargin), out reached);
                        Assert.IsTrue(reached, id + ": " + t.Item1 + " is reachable from the spawn");
                    }
                }
                finally { EditorSceneManager.CloseScene(s, true); }
            }
        }

        [Test]
        public void EveryStreet_HasNoMissingMaterial_AndReportsItsVertices()
        {
            foreach (string id in Ids)
            {
                Scene s = Open(id);
                try
                {
                    long verts = 0; int rend = 0, missing = 0;
                    foreach (GameObject r in s.GetRootGameObjects())
                        foreach (MeshRenderer mr in r.GetComponentsInChildren<MeshRenderer>(true))
                        {
                            rend++;
                            foreach (Material m in mr.sharedMaterials) if (m == null || m.shader == null || m.shader.name.Contains("Hidden/InternalErrorShader")) missing++;
                            var mf = mr.GetComponent<MeshFilter>();
                            if (mf != null && mf.sharedMesh != null && mr.transform.root.name != "Player" && !mr.transform.root.name.StartsWith("Crew") && mr.transform.root.name != "Riff") verts += mf.sharedMesh.vertexCount;
                        }
                    Debug.Log("WT_STREET125B_TEST_VERTS street=" + id + " vertices=" + verts + " renderers=" + rend);
                    Assert.AreEqual(0, missing, id + ": missing materials");
                    Assert.Greater(verts, 5000, id + ": has geometry");
                    Assert.Less(verts, 160000, id + ": stays inside the vertex budget");
                }
                finally { EditorSceneManager.CloseScene(s, true); }
            }
        }

        [Test]
        public void TheStreet_IsLongEnough_AndTheSouthSideStaysLow()
        {
            foreach (string id in Ids)
            {
                Scene s = Open(id);
                try
                {
                    float minX = 1e9f, maxX = -1e9f, southTall = 0f;
                    foreach (GameObject r in s.GetRootGameObjects())
                        foreach (MeshRenderer mr in r.GetComponentsInChildren<MeshRenderer>(false))
                        {
                            string root = mr.transform.root.name;
                            if (root == "Player" || root == "Riff" || root.StartsWith("Crew")) continue;
                            Bounds b = mr.bounds;
                            if (b.size.x > 60f) continue;   // the far ground, backdrop rows
                            if (b.center.z > 0f && b.min.z > 0f && b.max.y > 3f) { minX = Mathf.Min(minX, b.min.x); maxX = Mathf.Max(maxX, b.max.x); }
                            if (b.max.z < -5.4f && b.min.z > -12f && b.max.y > 2.0f && b.size.x < 30f) southTall = Mathf.Max(southTall, b.max.y);
                        }
                    Assert.GreaterOrEqual(maxX - minX, 30f, id + ": the shop row is at least 30 m long");
                    Assert.LessOrEqual(southTall, 2.0f, id + ": nothing over 2 m on the far side where the lens sits");
                }
                finally { EditorSceneManager.CloseScene(s, true); }
            }
        }
    }
}
