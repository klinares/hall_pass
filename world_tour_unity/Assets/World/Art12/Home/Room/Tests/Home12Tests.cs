using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using WorldTour.Core.Meta;
using WorldTour.World.Gameplay;

namespace WorldTour.World.Tests
{
    /// <summary>
    /// Phase 12.4 (HOMEROOM): her home in the new look. The grid of Home12 equals Home's (the same save puts the same pieces in the same spots), the furniture lookup
    /// returns the Furn12 piece with the switch on and today's prefab with it off, and a missing Furn12 piece falls back and says so.
    /// </summary>
    public class Home12Tests
    {
        const string OldPath = "Assets/World/Scenes/Home.unity", NewPath = "Assets/World/Scenes/Home12.unity";

        [TearDown] public void Reset() { Home12.SetOverride(null); }

        // ---------- the grid ----------

        sealed class Facts
        {
            public Vector3 Spawn, FloorCenter, FloorSize, CamOffset, DoorOut, Box, DoorW, DoorE, Desk, DeskSpot;
            public float BackFaceZ, WestFaceX, EastFaceX, TiltUp, Lead, Clear, Fov, Bounds;
            public int DoorWTarget = -9, DoorETarget = -9;
            public string Place, Interior;
        }

        static Facts Read(Scene scene, int room)
        {
            var f = new Facts();
            Transform space = null;
            foreach (GameObject root in scene.GetRootGameObjects())
                foreach (HomeSpace s in root.GetComponentsInChildren<HomeSpace>(true)) if (s.index == room) space = s.transform;
            Assert.IsNotNull(space, "Space_" + room);
            Vector3 origin = space.position;
            Vector3 L(Transform t) { return t == null ? Vector3.one * 9999f : t.position - origin; }
            f.DoorOut = L(space.Find("DoorOut")); f.Box = L(space.Find("PutAwayBox")); f.Desk = L(space.Find("WritingDesk")); f.DeskSpot = L(space.Find("NotebookDesk_Spot"));
            var dw = space.Find("Door_W"); var de = space.Find("Door_E");
            f.DoorW = L(dw); f.DoorE = L(de);
            if (dw != null) f.DoorWTarget = dw.GetComponent<HomeDoor>().target;
            if (de != null) f.DoorETarget = de.GetComponent<HomeDoor>().target;
            // the paintable renderers: the floor and the three walls
            var paints = space.GetComponentsInChildren<HomePaint>(true);
            var floor = paints.First(p => !p.wall); var walls = paints.First(p => p.wall);
            Bounds fb = floor.targets[0].bounds;
            f.FloorCenter = fb.center - origin; f.FloorSize = fb.size;
            f.BackFaceZ = walls.targets.Min(r => r.bounds.min.z);
            f.WestFaceX = walls.targets.Where(r => r.bounds.center.x - origin.x < -3f).Max(r => r.bounds.max.x) - origin.x;
            f.EastFaceX = walls.targets.Where(r => r.bounds.center.x - origin.x > 3f).Min(r => r.bounds.min.x) - origin.x;
            f.BackFaceZ = walls.targets.Where(r => r.bounds.center.z > 3f).Min(r => r.bounds.min.z);
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                var spawn = root.name == "PlayerSpawn" ? root.transform : root.transform.Find("PlayerSpawn");
                if (spawn != null) f.Spawn = spawn.position;
                var info = root.GetComponentInChildren<WorldPlace>(true);
                if (info != null) { f.Place = info.placeId; f.Interior = info.interior; }
                var follow = root.GetComponentInChildren<FollowCamera>(true);
                if (follow != null) { f.CamOffset = follow.offset; f.TiltUp = follow.tiltUp; f.Lead = follow.lead; f.Clear = follow.clearRadius; f.Fov = follow.GetComponent<Camera>().fieldOfView; }
                var pc = root.GetComponentInChildren<PlayerController>(true);
                if (pc != null) f.Bounds = pc.bounds;
            }
            return f;
        }

        static void Near(Vector3 a, Vector3 b, string what) { Assert.Less((a - b).magnitude, 0.011f, what + ": " + a + " vs " + b); }

        [Test]
        public void Grid_Home12EqualsHome_EveryRoom()
        {
            Assert.IsTrue(File.Exists(OldPath), OldPath); Assert.IsTrue(File.Exists(NewPath), NewPath + " (run Home12Builder.CreateAll)");
            Assert.AreEqual(24, HomeRules.Cells); Assert.AreEqual(0.5f, HomeRules.CellSize, 0f);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Scene a = EditorSceneManager.OpenScene(OldPath, OpenSceneMode.Additive), b = EditorSceneManager.OpenScene(NewPath, OpenSceneMode.Additive);
            try
            {
                for (int room = 0; room < HomeRules.RoomCount; room++)
                {
                    Facts o = Read(a, room), n = Read(b, room);
                    string r = "room " + room + " ";
                    Near(o.DoorW, n.DoorW, r + "Door_W"); Near(o.DoorE, n.DoorE, r + "Door_E");
                    Assert.AreEqual(o.DoorWTarget, n.DoorWTarget, r + "west door target"); Assert.AreEqual(o.DoorETarget, n.DoorETarget, r + "east door target");
                    Near(o.Box, n.Box, r + "PutAwayBox"); Near(o.DoorOut, n.DoorOut, r + "DoorOut");
                    Near(o.Desk, n.Desk, r + "WritingDesk"); Near(o.DeskSpot, n.DeskSpot, r + "NotebookDesk_Spot");
                    Near(o.FloorCenter, n.FloorCenter, r + "floor centre"); Near(o.FloorSize, n.FloorSize, r + "floor size");
                    Assert.AreEqual(o.BackFaceZ, n.BackFaceZ, 0.011f, r + "back wall face (the wall-placement row: cell z 23 stands against it)");
                    Assert.AreEqual(o.WestFaceX, n.WestFaceX, 0.011f, r + "west wall face"); Assert.AreEqual(o.EastFaceX, n.EastFaceX, 0.011f, r + "east wall face");
                    Assert.AreEqual(HomeRules.WorldZ(HomeRules.Cells), n.BackFaceZ, 0.011f, r + "the grid's far edge is the back wall");
                    Assert.AreEqual(HomeRules.WorldX(0f), n.WestFaceX, 0.011f, r + "the grid's west edge is the west wall");
                    Assert.AreEqual(HomeRules.WorldX(HomeRules.Cells), n.EastFaceX, 0.011f, r + "the grid's east edge is the east wall");
                }
                Facts fo = Read(a, 0), fn = Read(b, 0);
                Near(fo.Spawn, fn.Spawn, "PlayerSpawn");
                Assert.AreEqual(fo.Place, fn.Place); Assert.AreEqual("home", fn.Interior);
                Near(fo.CamOffset, fn.CamOffset, "camera offset");
                Assert.AreEqual(fo.TiltUp, fn.TiltUp, 0f); Assert.AreEqual(fo.Lead, fn.Lead, 0f); Assert.AreEqual(fo.Clear, fn.Clear, 0f); Assert.AreEqual(fo.Fov, fn.Fov, 0f); Assert.AreEqual(fo.Bounds, fn.Bounds, 0f);
            }
            finally
            {
                EditorSceneManager.CloseScene(a, true); EditorSceneManager.CloseScene(b, true);
            }
        }

        [Test]
        public void Home12_ScenePiecesAreInPlace_AndTheSwitchIsOffUntilTheLeadFlipsIt()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Scene s = EditorSceneManager.OpenScene(NewPath, OpenSceneMode.Additive);
            try
            {
                var roots = s.GetRootGameObjects();
                Assert.AreEqual(4, roots.SelectMany(r => r.GetComponentsInChildren<Home12Space>(true)).Count(), "four rooms slide to the origin");
                Assert.IsNotNull(roots.SelectMany(r => r.GetComponentsInChildren<HomeStock>(true)).FirstOrDefault(), "HomeStock");
                var stock = roots.SelectMany(r => r.GetComponentsInChildren<HomeStock>(true)).First();
                Assert.AreEqual(HomeCatalogue.All.Count, stock.pieces.Count(p => p.prefab != null), "the old pieces stay as the fall-back");
                Assert.IsNotNull(roots.SelectMany(r => r.GetComponentsInChildren<Home12Light>(true)).FirstOrDefault(), "day and night");
                foreach (var l in roots.SelectMany(r => r.GetComponentsInChildren<Light>(true)).Where(l => l.type != LightType.Directional && l.lightmapBakeType == LightmapBakeType.Realtime))
                    Assert.IsFalse(l.shadows != LightShadows.None, "real-time lamps cast no shadows");
                Assert.LessOrEqual(roots.SelectMany(r => r.GetComponentsInChildren<Light>(true)).Count(l => l.lightmapBakeType == LightmapBakeType.Realtime && l.type != LightType.Directional), 4, "one real-time lamp a room");
            }
            finally { EditorSceneManager.CloseScene(s, true); }
        }

        // ---------- the lookup ----------

        const string TempDir = "Assets/World/Art12/Home/Room/TestTemp";

        static GameObject OldPrefab(out HomeStock stock, string id)
        {
            var old = new GameObject("old_" + id);
            var go = new GameObject("stock");
            stock = go.AddComponent<HomeStock>();
            stock.pieces = new[] { new HomePrefab { id = id, prefab = old } };
            return old;
        }

        [Test]
        public void Lookup_SwitchOn_ReturnsFurn12_SwitchOff_ReturnsTodaysPrefab()
        {
            const string id = "furn:cactus_tiny";
            bool made = false;
            if (Resources.Load<GameObject>("Furn12/furn12_cactus_tiny") == null)
            {
                Directory.CreateDirectory(TempDir + "/Resources/Furn12");
                var tmp = new GameObject("furn12_cactus_tiny");
                PrefabUtility.SaveAsPrefabAsset(tmp, TempDir + "/Resources/Furn12/furn12_cactus_tiny.prefab");
                Object.DestroyImmediate(tmp);
                AssetDatabase.Refresh();
                made = true;
            }
            HomeStock stock = null; GameObject old = null;
            try
            {
                old = OldPrefab(out stock, id);
                Home12.SetOverride(true);
                GameObject on = stock.PrefabOf(id);
                Assert.IsNotNull(on); Assert.AreEqual("furn12_cactus_tiny", on.name, "the new piece");
                Assert.AreNotSame(old, on);
                Assert.AreEqual(1, stock.Furn12Hits);
                Home12.SetOverride(false);
                Assert.AreSame(old, stock.PrefabOf(id), "switch off: exactly today's map");
                Home12.SetOverride(null);
                Assert.AreSame(old, new HomeStockHolder().Of(old, id), "no Home12 scene in the editor build: the run-time rule is off too");
            }
            finally
            {
                if (made) AssetDatabase.DeleteAsset(TempDir);
                if (old != null) Object.DestroyImmediate(old);
                if (stock != null) Object.DestroyImmediate(stock.gameObject);
                AssetDatabase.Refresh();
            }
        }

        /// <summary>A fresh stock with one old prefab, asked with the run-time rule (no override).</summary>
        sealed class HomeStockHolder
        {
            public GameObject Of(GameObject old, string id)
            {
                var go = new GameObject("stock2");
                try { var s = go.AddComponent<HomeStock>(); s.pieces = new[] { new HomePrefab { id = id, prefab = old } }; return s.PrefabOf(id); }
                finally { Object.DestroyImmediate(go); }
            }
        }

        [Test]
        public void Lookup_MissingFurn12Piece_FallsBackAndLogsOnce()
        {
            HomeStock stock; var old = OldPrefab(out stock, "furn:sofa");
            try
            {
                stock.furn12Dir = "Furn12NoSuchFolder/";
                Home12.SetOverride(true);
                UnityEngine.TestTools.LogAssert.Expect(LogType.Log, "WT_FURN12 missing=sofa");
                Assert.AreSame(old, stock.PrefabOf("furn:sofa"), "falls back to today's prefab");
                Assert.AreSame(old, stock.PrefabOf("furn:sofa"), "and again (cached, no second log)");
                Assert.AreEqual(0, stock.Furn12Hits); Assert.AreEqual(1, stock.Furn12Asked);
            }
            finally { Object.DestroyImmediate(old); Object.DestroyImmediate(stock.gameObject); }
        }

        [Test]
        public void Lookup_SpecialsAndSeasonalPiecesKeepTheirOwnPrefabs()
        {
            HomeStock stock; var old = OldPrefab(out stock, "furn:sofa");
            try
            {
                stock.furn12Dir = "Furn12NoSuchFolder/";
                Home12.SetOverride(true);
                foreach (HomePiece p in HomeCatalogue.Seasonal) stock.PrefabOf(p.Id);
                Assert.AreEqual(0, stock.Furn12Asked, "none of them was looked up in Furn12 (no WT_FURN12 missing line)");
            }
            finally { Object.DestroyImmediate(old); Object.DestroyImmediate(stock.gameObject); }
        }

        [Test]
        public void Names_AndPaths()
        {
            Assert.AreEqual("Furn12/furn12_sofa", Home12.FurnPath("furn:sofa"));
            Assert.AreEqual("Furn12/furn12_lamp_star", Home12.FurnPath("furn:lamp_star"));
            Assert.AreEqual("Home", Home12.SceneOf("Home"), "no Home12 scene in the editor's build list");
            Assert.AreEqual("Interior_Boutique", Home12.SceneOf("Interior_Boutique"));
            Assert.AreEqual("home", Home12.TestGoto("home12")); Assert.AreEqual("hub", Home12.TestGoto("hub"));
        }

        // ---------- day and night ----------

        [Test]
        public void Light_NightIsDarker_AndOneRealTimeLampComesOn()
        {
            var go = new GameObject("light12");
            var sunGo = new GameObject("sun"); var sun = sunGo.AddComponent<Light>(); sun.type = LightType.Directional;
            var lampGo = new GameObject("lamp"); var lamp = lampGo.AddComponent<Light>(); lamp.type = LightType.Point; lamp.enabled = false;
            try
            {
                var h = go.AddComponent<Home12Light>(); h.sun = sun; h.lamps = new[] { lamp };
                h.Set(0f, true);
                float day = sun.intensity; Assert.IsFalse(lamp.enabled); Assert.AreEqual(0f, lamp.intensity, 0.001f);
                h.Set(1f, true);
                Assert.Less(sun.intensity, day * 0.4f, "the moon is weak"); Assert.IsTrue(lamp.enabled); Assert.Greater(lamp.intensity, 1f);
            }
            finally { Object.DestroyImmediate(go); Object.DestroyImmediate(sunGo); Object.DestroyImmediate(lampGo); }
        }
    }
}
