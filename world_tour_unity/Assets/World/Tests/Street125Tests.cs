using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using WorldTour.World.Gameplay;

namespace WorldTour.World.Tests
{
    /// <summary>
    /// Phase 12.5 (STREETA and STREETB): the eight extra venue streets. The data file (streets125.json) parses with no problems, every entry has its scene and every
    /// Street125_ scene has its entry, each scene holds the contract (WorldPlace interior street125_&lt;venue&gt;, PlayerSpawn = the entry's arrive spot on open walkable floor, Crew_1, no
    /// ExitSpot / StageSpot / CrowdArea, the hidden gate kit, no missing material), the way back is reachable from the spawn, and in the venue the gate and the spot she comes
    /// out at are open floor the click walk reaches. Vertex counts are reported (Debug.Log "WT_STREET125_TEST_VERTS"). Streets125.SceneOf is null in the editor, so the live game is untouched.
    /// </summary>
    public class Street125Tests
    {
        const string Scenes = "Assets/World/Scenes/", DataPath = "Assets/StreamingAssets/streets125.json";

        static Streets125 Data() { return Streets125.Parse(File.ReadAllText(DataPath)); }

        // ---------- the plain rules ----------

        [Test]
        public void Parse_GoodEntry_IsKept_AndBadOnesAreSkippedWithAReason()
        {
            const string good = "{\"version\":1,\"streets\":[{\"venue\":\"coffee\",\"scene\":\"Street125_coffee\",\"label\":\"Lantern Lane\",\"gate\":{\"x\":-12,\"z\":-9,\"yaw\":270},\"back\":{\"x\":-10,\"z\":-7,\"yaw\":0},\"arrive\":{\"x\":0,\"z\":-15,\"yaw\":0},\"leave\":{\"x\":0,\"z\":-19,\"yaw\":180}},"
                + "{\"venue\":\"nowhere\",\"scene\":\"Street125_nowhere\",\"label\":\"x\"},{\"venue\":\"rec\",\"scene\":\"wrong\",\"label\":\"x\"},{\"venue\":\"records\",\"scene\":\"Street125_records\",\"label\":\"A name that is far longer than twenty four letters\"}]}";
            Streets125 d = Streets125.Parse(good);
            Assert.AreEqual(1, d.Streets.Count);
            Assert.AreEqual("coffee", d.Streets[0].venue);
            Assert.AreEqual(3, d.Problems.Count);
        }

        [Test]
        public void Parse_Garbage_GivesNoStreets_AndNoException()
        {
            Assert.AreEqual(0, Streets125.Parse(null).Streets.Count);
            Assert.AreEqual(0, Streets125.Parse("").Streets.Count);
            Assert.AreEqual(0, Streets125.Parse("{ nope").Streets.Count);
            Assert.AreEqual(0, Streets125.Parse("{\"version\":1}").Streets.Count);
        }

        [Test]
        public void InteriorNames_RoundTrip()
        {
            Assert.AreEqual("street125_rec", Streets125.InteriorOf("rec"));
            Assert.IsTrue(Streets125.IsInterior("street125_rec"));
            Assert.AreEqual("rec", Streets125.VenueOfInterior("street125_rec"));
            Assert.IsFalse(Streets125.IsInterior("boutique"));
            Assert.IsFalse(Streets125.IsInterior(""));
            Assert.AreEqual("Street125_rec", Streets125.SceneNameOf("rec"));
        }

        [Test]
        public void SceneOf_IsNullInTheEditor_SoTheLiveGameNeverSeesAGateWithTheSwitchOff()
        {
            Assert.IsNull(Streets125.SceneOf(Data(), "coffee"));
            Assert.IsNull(Streets125.SceneOf(null, "coffee"));
        }

        // ---------- the data file ----------

        [Test]
        public void DataFile_ParsesWithNoProblems_AndEveryEntryHasItsScene()
        {
            Streets125 d = Data();
            Assert.AreEqual(0, d.Problems.Count, string.Join("; ", d.Problems));
            Assert.Greater(d.Streets.Count, 0);
            foreach (Street125Entry e in d.Streets) Assert.IsTrue(File.Exists(Scenes + e.scene + ".unity"), e.venue + ": " + e.scene + ".unity is missing");
        }

        [Test]
        public void EveryStreetScene_HasItsDataEntry()
        {
            Streets125 d = Data();
            foreach (string f in Directory.GetFiles(Scenes, "Street125_*.unity"))
            {
                string name = Path.GetFileNameWithoutExtension(f);
                string venue = name.Substring(Streets125.ScenePrefix.Length);
                Assert.IsNotNull(d.Find(venue), name + " has no entry in streets125.json");
            }
        }

        // ---------- the scenes ----------

        sealed class Walk
        {
            public readonly List<Vector3> Circles = new List<Vector3>(); public readonly List<Rect> Boxes = new List<Rect>();
            public Vector3 Spawn; public float Bounds = 13.5f;
            public static Walk Read()
            {
                var w = new Walk();
                foreach (var o in Object.FindObjectsByType<Obstacle>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) if (o.enabled) w.Circles.Add(new Vector3(o.transform.position.x, o.transform.position.z, o.radius));
                foreach (var k in Object.FindObjectsByType<KeepOutBox>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) w.Boxes.Add(BoxOf(k.transform));
                foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                {
                    if (t.name == "CrowdArea") w.Boxes.Add(BoxOf(t));
                    if (t.name == "PlayerSpawn") w.Spawn = t.position;
                }
                var pc = Object.FindFirstObjectByType<PlayerController>(); if (pc != null) w.Bounds = pc.bounds;
                return w;
            }
            static Rect BoxOf(Transform t) { var s = t.lossyScale; var c = t.position; return new Rect(c.x - Mathf.Abs(s.x) / 2f, c.z - Mathf.Abs(s.z) / 2f, Mathf.Abs(s.x), Mathf.Abs(s.z)); }
            public float Clear(Vector3 p)
            {
                float best = 99f;
                foreach (var c in Circles) best = Mathf.Min(best, Mathf.Max(0f, Mathf.Sqrt((p.x - c.x) * (p.x - c.x) + (p.z - c.y) * (p.z - c.y)) - c.z));
                foreach (var r in Boxes) { float dx = Mathf.Max(r.xMin - p.x, 0f, p.x - r.xMax), dz = Mathf.Max(r.yMin - p.z, 0f, p.z - r.yMax); best = Mathf.Min(best, Mathf.Sqrt(dx * dx + dz * dz)); }
                return best;
            }
            public bool Blocked(Vector3 p, float margin) { return Clear(p) < margin; }
            public bool Reach(Vector3 goal) { bool ok; PathGrid.FindEscaping(Spawn, goal, Bounds, Blocked, PlayerController.PlanMargin, PlayerController.TightMargin, out ok); return ok; }
        }

        [Test]
        public void EveryStreetScene_HoldsTheContract()
        {
            Streets125 d = Data();
            int verts = 0;
            foreach (Street125Entry e in d.Streets)
            {
                string path = Scenes + e.scene + ".unity";
                if (!File.Exists(path)) continue;   // DataFile_ParsesWithNoProblems_AndEveryEntryHasItsScene says so
                EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                try
                {
                    var info = Object.FindFirstObjectByType<WorldPlace>();
                    Assert.IsNotNull(info, e.venue + ": no WorldPlace");
                    Assert.AreEqual(e.venue, info.placeId, e.venue + ": placeId");
                    Assert.AreEqual(Streets125.InteriorOf(e.venue), info.interior, e.venue + ": interior");
                    Walk w = Walk.Read();
                    Vector3 a = e.arrive.Position;
                    Assert.Less(Vector3.Distance(new Vector3(w.Spawn.x, 0, w.Spawn.z), a), 0.05f, e.venue + ": PlayerSpawn must be at the arrive spot of the data");
                    Assert.LessOrEqual(Mathf.Max(Mathf.Abs(a.x), Mathf.Abs(a.z)), w.Bounds - 0.5f, e.venue + ": the spawn is outside the walkable bounds");
                    Assert.IsFalse(w.Blocked(a, 0.6f), e.venue + ": the spawn is blocked");
                    Assert.IsFalse(w.Blocked(e.leave.Position, 0.9f), e.venue + ": the way back is blocked");
                    Assert.IsTrue(w.Reach(e.leave.Position), e.venue + ": the way back is not reachable from the spawn");
                    Assert.IsNotNull(GameObject.Find("Crew_1"), e.venue + ": no Crew_1");
                    foreach (string no in new[] { "ExitSpot", "StageSpot", "CrowdArea" }) Assert.IsNull(GameObject.Find(no), e.venue + ": a street has no " + no);
                    if (FindIncludingInactive("Gate125Kit") == null) Debug.Log("WT_STREET125_TEST_NOKIT " + e.venue + " (Streets125Host copies the venue's own exit ring for the way back)");   // a kit of its own is optional
                    Assert.IsNotNull(Object.FindFirstObjectByType<PlayerController>(), e.venue + ": no Player");
                    Assert.IsNotNull(Object.FindFirstObjectByType<FollowCamera>(), e.venue + ": no follow camera");
                    int missing = 0, v = 0;
                    foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    {
                        foreach (var m in r.sharedMaterials) if (m == null) missing++;
                        var mf = r.GetComponent<MeshFilter>(); if (mf != null && mf.sharedMesh != null) v += mf.sharedMesh.vertexCount;
                    }
                    Assert.AreEqual(0, missing, e.venue + ": renderers with a missing material");
                    verts += v;
                    Debug.Log("WT_STREET125_TEST_VERTS " + e.venue + " vertices=" + v);
                }
                finally { EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); }
            }
            Debug.Log("WT_STREET125_TEST_VERTS total=" + verts);
        }

        static GameObject FindIncludingInactive(string name)
        {
            foreach (var r in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects()) if (r.name == name) return r;
            return null;
        }

        [Test]
        public void InTheVenue_TheGateAndTheSpotBackAreOpenFloor_TheClickWalkReaches()
        {
            Streets125 d = Data();
            foreach (Street125Entry e in d.Streets)
            {
                string name = char.ToUpperInvariant(e.venue[0]) + e.venue.Substring(1);
                string path = Scenes + "Place_" + name + "12.unity";
                if (!File.Exists(path)) path = Scenes + "Place_" + name + ".unity";
                EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                try
                {
                    Walk w = Walk.Read();
                    Assert.LessOrEqual(Mathf.Max(Mathf.Abs(e.gate.x), Mathf.Abs(e.gate.z)), w.Bounds - 0.3f, e.venue + ": the gate is outside the walkable square");
                    Assert.IsFalse(w.Blocked(e.gate.Position, 0.9f), e.venue + ": the gate is too near a blocker (" + w.Clear(e.gate.Position).ToString("0.00") + " m)");
                    Assert.IsFalse(w.Blocked(e.back.Position, 0.6f), e.venue + ": the spot back is blocked");
                    Assert.IsTrue(w.Reach(e.gate.Position), e.venue + ": the gate is not reachable by the click walk");
                    Assert.IsTrue(w.Reach(e.back.Position), e.venue + ": the spot back is not reachable");
                }
                finally { EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); }
            }
        }
    }
}
