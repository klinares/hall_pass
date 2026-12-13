using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using WorldTour.World.Gameplay;

namespace WorldTour.World.Dog16.Editor
{
    /// <summary>
    /// DOG16A: builds the dog club (grey boxes) as the scene Assets/World/Dog16/Dog16.unity and ships it as its own LZ4 scene AssetBundle (dog16_&lt;hash8&gt;.bundle plus places.json, other places keep their line).
    /// Batch: -executeMethod WorldTour.World.Dog16.Editor.Dog16Builder.BuildAll -bundleOut &lt;site&gt;/Bundles. Always ends with EditorApplication.Exit.
    /// North = +z. The club is 14 x 10 m (x -7..7, z -11..-1): the door in the south wall, the leader's desk, the ribbon wall on the west wall, the study corner (flip cards) on the east side and a doorway in the north wall to a small ring and agility area
    /// (x -9..9, z -1..11). Walls are blocked with Obstacle circles except the doors. Nothing here is saved into the hub.
    /// </summary>
    public static class Dog16Builder
    {
        public const string Own = "Assets/World/Dog16/", ScenePath = Own + "Dog16.unity", JsonPath = Own + "Data/dog16_scratch.json", BreedPath = Own + "Data/breeds16_scratch.json";
        static string Arg(string n) { var a = Environment.GetCommandLineArgs(); for (int i = 0; i < a.Length - 1; i++) if (a[i] == n) return a[i + 1]; return null; }

        static Material Mat(string name, Color c)
        {
            string p = Own + "Materials/" + name + ".mat"; Directory.CreateDirectory(Own + "Materials");
            var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, p); }
            m.color = c; m.SetColor("_BaseColor", c); m.SetFloat("_Metallic", 0f); m.SetFloat("_Smoothness", 0.1f);
            EditorUtility.SetDirty(m); return m;
        }

        static GameObject Prim(PrimitiveType t, Transform parent, string name, Material m, Vector3 pos, Vector3 scale, float yaw = 0f)
        {
            var g = GameObject.CreatePrimitive(t); g.name = name; g.transform.SetParent(parent, false);
            g.transform.position = pos; g.transform.localScale = scale; g.transform.rotation = Quaternion.Euler(0, yaw, 0);
            var c = g.GetComponent<Collider>(); if (c != null) UnityEngine.Object.DestroyImmediate(c);
            g.GetComponent<Renderer>().sharedMaterial = m; return g;
        }

        static Transform Spot(Transform parent, string name, Vector3 pos) { var t = new GameObject(name).transform; t.SetParent(parent, false); t.position = pos; return t; }

        static void Block(Transform parent, Vector3 pos, float radius) { var g = new GameObject("Block"); g.transform.SetParent(parent, false); g.transform.position = pos; g.AddComponent<Obstacle>().radius = radius; }


        static void Wall(Transform root, string name, Material m, Vector3 center, Vector3 size, bool block, float step = 0.8f)
        {
            Prim(PrimitiveType.Cube, root, name, m, center, size);
            if (!block) return;
            bool alongX = size.x >= size.z; float len = alongX ? size.x : size.z; int n = Mathf.Max(1, Mathf.CeilToInt(len / step));
            for (int i = 0; i < n; i++) { float f = -len / 2f + (i + 0.5f) * len / n; Block(root, alongX ? new Vector3(center.x + f, 0, center.z) : new Vector3(center.x, 0, center.z + f), 0.5f); }
        }

        public static void BuildAll()
        {
            try { BuildScene(); BuildBundle(); EditorApplication.Exit(0); }
            catch (Exception e) { Debug.LogError("D16A build failed: " + e); EditorApplication.Exit(1); }
        }

        public static void BuildScene()
        {
            Directory.CreateDirectory(Own + "Data");
            AssetDatabase.Refresh();
            var floor = Mat("Dog16_Floor", new Color(0.80f, 0.66f, 0.48f)); var wall = Mat("Dog16_Wall", new Color(0.90f, 0.95f, 0.88f)); var wood = Mat("Dog16_Wood", new Color(0.55f, 0.36f, 0.22f));
            var red = Mat("Dog16_Red", new Color(0.78f, 0.28f, 0.24f)); var blue = Mat("Dog16_Blue", new Color(0.30f, 0.52f, 0.80f)); var metal = Mat("Dog16_Metal", new Color(0.70f, 0.72f, 0.74f));
            var dark = Mat("Dog16_Dark", new Color(0.25f, 0.28f, 0.22f)); var green = Mat("Dog16_Green", new Color(0.46f, 0.72f, 0.42f)); var yellow = Mat("Dog16_Yellow", new Color(0.95f, 0.78f, 0.28f));
            var cream = Mat("Dog16_Cream", new Color(0.97f, 0.95f, 0.88f)); var person = Mat("Dog16_Person", Color.white); var ribbon = Mat("Dog16_Ribbon", Color.white); Mat("Dog16_Lot", Color.white);
            var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject("Dog16").transform;
            // floors: the club and the ring (grass)
            Prim(PrimitiveType.Cube, root, "Floor", floor, new Vector3(0, -0.05f, -6f), new Vector3(14.4f, 0.1f, 10.4f));
            Prim(PrimitiveType.Cube, root, "RingFloor", green, new Vector3(0, -0.06f, 5.1f), new Vector3(18.4f, 0.1f, 12.4f));
            // walls: west tall (it holds the ribbon wall), south, east and the north wall (z = -1) low; the doors are gaps; Obstacle circles keep her in
            Wall(root, "WallW", wall, new Vector3(-7.1f, 1.7f, -6f), new Vector3(0.2f, 3.4f, 10.4f), true);
            Wall(root, "WallE", wall, new Vector3(7.1f, 0.7f, -6f), new Vector3(0.2f, 1.4f, 10.4f), true);
            Wall(root, "WallSW", wall, new Vector3(-4.0f, 0.45f, -11.1f), new Vector3(6.0f, 0.9f, 0.2f), true);
            Wall(root, "WallSE", wall, new Vector3(4.0f, 0.45f, -11.1f), new Vector3(6.0f, 0.9f, 0.2f), true);
            Wall(root, "WallNW", wall, new Vector3(-2.4f, 0.7f, -1f), new Vector3(9.2f, 1.4f, 0.2f), true);
            Wall(root, "WallNE", wall, new Vector3(5.5f, 0.7f, -1f), new Vector3(3.4f, 1.4f, 0.2f), true);
            Prim(PrimitiveType.Cube, root, "RingDoorLintel", wood, new Vector3(3.0f, 2.3f, -1f), new Vector3(2.0f, 0.2f, 0.3f));
            Prim(PrimitiveType.Cube, root, "RingDoorPostL", wood, new Vector3(2.1f, 1.1f, -1f), new Vector3(0.2f, 2.2f, 0.3f));
            Prim(PrimitiveType.Cube, root, "RingDoorPostR", wood, new Vector3(3.9f, 1.1f, -1f), new Vector3(0.2f, 2.2f, 0.3f));
            Prim(PrimitiveType.Cube, root, "DoorMat", red, new Vector3(0, 0.02f, -10.5f), new Vector3(1.8f, 0.04f, 1.0f));
            var doorSpot = Spot(root, "DoorOut", new Vector3(0, 0, -10.4f));
            // the ring and agility area: low fences, a back wall, the east and west edges
            Wall(root, "RingBack", wall, new Vector3(0, 1.7f, 11.3f), new Vector3(18.6f, 3.4f, 0.2f), true);
            Wall(root, "RingEdgeW", wall, new Vector3(-9.2f, 0.45f, 5.1f), new Vector3(0.2f, 0.9f, 12.4f), true);
            Wall(root, "RingEdgeE", wall, new Vector3(9.2f, 0.45f, 5.1f), new Vector3(0.2f, 0.9f, 12.4f), true);
            // the show ring: a square of low fence boards (a gate gap on the south side), a judge's table
            Prim(PrimitiveType.Cube, root, "ShowRing", cream, new Vector3(-4.2f, -0.02f, 6.0f), new Vector3(7.0f, 0.04f, 7.0f));
            Prim(PrimitiveType.Cube, root, "FenceN", wood, new Vector3(-4.2f, 0.4f, 9.5f), new Vector3(7.2f, 0.12f, 0.12f));
            Prim(PrimitiveType.Cube, root, "FenceW", wood, new Vector3(-7.7f, 0.4f, 6.0f), new Vector3(0.12f, 0.12f, 7.2f));
            Prim(PrimitiveType.Cube, root, "FenceE", wood, new Vector3(-0.7f, 0.4f, 6.0f), new Vector3(0.12f, 0.12f, 7.2f));
            Prim(PrimitiveType.Cube, root, "FenceSW", wood, new Vector3(-6.2f, 0.4f, 2.5f), new Vector3(3.0f, 0.12f, 0.12f));
            Prim(PrimitiveType.Cube, root, "FenceSE", wood, new Vector3(-2.2f, 0.4f, 2.5f), new Vector3(3.0f, 0.12f, 0.12f));
            Prim(PrimitiveType.Cube, root, "JudgeTable", wood, new Vector3(-4.2f, 0.45f, 10.2f), new Vector3(2.0f, 0.9f, 0.8f)); Block(root, new Vector3(-4.2f, 0, 10.2f), 1.1f);
            // agility: a tunnel, weave poles, a jump and an A-frame
            Prim(PrimitiveType.Cylinder, root, "Tunnel", blue, new Vector3(5.0f, 0.45f, 3.6f), new Vector3(0.9f, 1.2f, 0.9f)).transform.rotation = Quaternion.Euler(0, 0, 90f); Block(root, new Vector3(5.0f, 0, 3.6f), 1.3f);
            for (int i = 0; i < 6; i++) Prim(PrimitiveType.Cylinder, root, "Weave_" + i, yellow, new Vector3(2.0f, 0.6f, 4.6f + i * 0.9f), new Vector3(0.08f, 0.6f, 0.08f));
            Prim(PrimitiveType.Cube, root, "JumpBar", red, new Vector3(7.0f, 0.6f, 6.0f), new Vector3(1.6f, 0.08f, 0.08f)); Prim(PrimitiveType.Cube, root, "JumpPostL", wood, new Vector3(6.2f, 0.4f, 6.0f), new Vector3(0.1f, 0.8f, 0.1f)); Prim(PrimitiveType.Cube, root, "JumpPostR", wood, new Vector3(7.8f, 0.4f, 6.0f), new Vector3(0.1f, 0.8f, 0.1f));
            var af = Prim(PrimitiveType.Cube, root, "AFrameL", wood, new Vector3(4.6f, 0.9f, 8.6f), new Vector3(1.0f, 0.1f, 2.0f)); af.transform.rotation = Quaternion.Euler(0, 0, 38f);
            var ar = Prim(PrimitiveType.Cube, root, "AFrameR", wood, new Vector3(6.2f, 0.9f, 8.6f), new Vector3(1.0f, 0.1f, 2.0f)); ar.transform.rotation = Quaternion.Euler(0, 0, -38f); Block(root, new Vector3(5.4f, 0, 8.6f), 1.5f);
            Prim(PrimitiveType.Cube, root, "Ball", yellow, new Vector3(8.2f, 0.15f, 9.5f), new Vector3(0.3f, 0.3f, 0.3f));
            // the leader's desk and the leader (a block person), Bellatrix's mat
            Prim(PrimitiveType.Cube, root, "LeaderDesk", wood, new Vector3(-1.5f, 0.5f, -5.0f), new Vector3(2.4f, 1.0f, 0.9f));
            Prim(PrimitiveType.Cube, root, "DeskTop", metal, new Vector3(-1.5f, 1.02f, -5.0f), new Vector3(2.5f, 0.05f, 1.0f));
            Prim(PrimitiveType.Cube, root, "DeskBoard", yellow, new Vector3(-1.5f, 1.5f, -4.7f), new Vector3(0.9f, 0.6f, 0.05f));
            Block(root, new Vector3(-1.5f, 0, -5.0f), 1.3f);
            var leader = Prim(PrimitiveType.Cube, root, "ClubLeader", person, new Vector3(-1.5f, 0.9f, -3.8f), new Vector3(0.6f, 1.8f, 0.5f)); Tint(leader, new Color(0.30f, 0.55f, 0.40f));
            var leaderSpot = Spot(root, "LeaderSpot", new Vector3(-1.5f, 0, -6.4f));
            Prim(PrimitiveType.Cube, root, "DogMat", blue, new Vector3(-5.2f, 0.03f, -9.4f), new Vector3(1.5f, 0.06f, 1.1f));
            Prim(PrimitiveType.Cylinder, root, "WaterBowl", metal, new Vector3(-4.1f, 0.06f, -9.4f), new Vector3(0.45f, 0.06f, 0.45f));
            // the ribbon wall: a board on the west wall; the room hangs one ribbon per good round on it
            Prim(PrimitiveType.Cube, root, "RibbonBoard", dark, new Vector3(-6.95f, 1.9f, -6f), new Vector3(0.1f, 2.0f, 4.0f));
            var ribbonRoot = new GameObject("RibbonRoot").transform; ribbonRoot.SetParent(root, false); ribbonRoot.position = new Vector3(-6.85f, 2.2f, -6f);
            var ribbonSpot = Spot(root, "RibbonSpot", new Vector3(-5.4f, 0, -6f));
            // the study corner: a table with cards and a shelf of books
            Prim(PrimitiveType.Cylinder, root, "StudyTable", wood, new Vector3(4.8f, 0.72f, -6.2f), new Vector3(1.8f, 0.05f, 1.8f));
            Prim(PrimitiveType.Cylinder, root, "StudyLeg", wood, new Vector3(4.8f, 0.36f, -6.2f), new Vector3(0.2f, 0.36f, 0.2f));
            for (int i = 0; i < 3; i++) Prim(PrimitiveType.Cube, root, "FlipCard_" + i, i % 2 == 0 ? yellow : cream, new Vector3(4.5f + i * 0.3f, 0.77f + i * 0.01f, -6.2f), new Vector3(0.25f, 0.01f, 0.35f), 10f * i);
            Prim(PrimitiveType.Cube, root, "BookShelf", wood, new Vector3(6.7f, 1.0f, -6.2f), new Vector3(0.5f, 2.0f, 3.2f));
            for (int s = 0; s < 3; s++) for (int j = 0; j < 7; j++) Prim(PrimitiveType.Cube, root, "Book", j % 3 == 0 ? red : j % 3 == 1 ? blue : green, new Vector3(6.55f, 0.5f + s * 0.6f, -7.5f + j * 0.42f), new Vector3(0.3f, 0.45f, 0.25f));
            Block(root, new Vector3(4.8f, 0, -6.2f), 1.1f); Block(root, new Vector3(6.7f, 0, -6.2f), 1.0f); Block(root, new Vector3(6.7f, 0, -7.4f), 0.8f); Block(root, new Vector3(6.7f, 0, -5.0f), 0.8f);
            var studySpot = Spot(root, "StudySpot", new Vector3(3.4f, 0, -6.2f));
            // the doorway to the ring: spots on both sides and where she lands
            var ringDoor = Spot(root, "RingDoorSpot", new Vector3(3.0f, 0, -2.0f)); var ringBack = Spot(root, "RingBackSpot", new Vector3(3.0f, 0, 0.6f));
            var ringIn = Spot(root, "RingIn", new Vector3(3.0f, 0, 1.4f)); var roomIn = Spot(root, "RoomIn", new Vector3(3.0f, 0, -2.8f));
            // DOG16B: the breed book on the study table, and the ring steward (a block person at a little desk) just inside the ring
            Prim(PrimitiveType.Cube, root, "BreedBook", red, new Vector3(5.15f, 0.8f, -5.85f), new Vector3(0.55f, 0.1f, 0.4f), 15f);
            Prim(PrimitiveType.Cube, root, "BreedBookPages", cream, new Vector3(5.15f, 0.8f, -5.85f), new Vector3(0.5f, 0.12f, 0.36f), 15f);
            Prim(PrimitiveType.Cube, root, "StewardDesk", wood, new Vector3(0.8f, 0.45f, 2.2f), new Vector3(1.6f, 0.9f, 0.7f)); Block(root, new Vector3(0.8f, 0, 2.2f), 1.0f);
            var steward = Prim(PrimitiveType.Cube, root, "RingSteward", person, new Vector3(0.8f, 0.9f, 3.1f), new Vector3(0.6f, 1.8f, 0.5f)); Tint(steward, new Color(0.80f, 0.45f, 0.25f));
            Prim(PrimitiveType.Cube, root, "StewardSign", yellow, new Vector3(0.8f, 1.5f, 1.85f), new Vector3(0.9f, 0.5f, 0.05f));
            var stewardSpot = Spot(root, "StewardSpot", new Vector3(0.8f, 0, 0.9f));
            // light, spawn, place marker, the brain
            var sun = new GameObject("Sun"); sun.transform.SetParent(root, false); var l = sun.AddComponent<Light>(); l.type = LightType.Directional; l.intensity = 1.1f; l.shadows = LightShadows.None; l.color = new Color(1f, 0.96f, 0.9f); sun.transform.rotation = Quaternion.Euler(55f, -30f, 0f);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.62f, 0.60f, 0.62f); RenderSettings.sun = l; RenderSettings.fog = false;
            var spn = Spot(root, "PlayerSpawn", new Vector3(0, 0, -9.3f)); spn.rotation = Quaternion.identity;
            var wp = new GameObject("PlaceInfo").AddComponent<WorldPlace>(); wp.transform.SetParent(root, false); wp.placeId = "coffee"; wp.interior = "dog16";
            var room = new GameObject("Dog16Room").AddComponent<Dog16Room>(); room.transform.SetParent(root, false);
            room.dogJson = AssetDatabase.LoadAssetAtPath<TextAsset>(JsonPath); room.breedJson = AssetDatabase.LoadAssetAtPath<TextAsset>(BreedPath); room.stewardSpot = stewardSpot; room.ribbonMat = ribbon;
            room.doorSpot = doorSpot; room.leaderSpot = leaderSpot; room.ribbonSpot = ribbonSpot; room.studySpot = studySpot; room.ringDoorSpot = ringDoor; room.ringBackSpot = ringBack; room.ringIn = ringIn; room.roomIn = roomIn; room.ribbonRoot = ribbonRoot;
            if (room.dogJson == null) throw new Exception("no " + JsonPath);
            if (room.breedJson == null) throw new Exception("no " + BreedPath);
            EditorSceneManager.SaveScene(sc, ScenePath);
            Debug.Log("D16A scene saved: objects " + root.GetComponentsInChildren<Transform>(true).Length + " renderers " + root.GetComponentsInChildren<Renderer>(true).Length);
        }

        static void Tint(GameObject g, Color c) { var pb = new MaterialPropertyBlock(); pb.SetColor("_BaseColor", c); pb.SetColor("_Color", c); g.GetComponent<Renderer>().SetPropertyBlock(pb); }

        [Serializable] sealed class Entry { public string id, file, hash, scene, needs; }
        [Serializable] sealed class Index { public Entry[] places; }

        public static void BuildBundle()
        {
            string outDir = Arg("-bundleOut") ?? "D:/repos/scratchbuild/dog16/site/Bundles";
            string id = "dog16", tmp = outDir + "_tmp"; if (Directory.Exists(tmp)) Directory.Delete(tmp, true); Directory.CreateDirectory(tmp); Directory.CreateDirectory(outDir);
            var m = BuildPipeline.BuildAssetBundles(tmp, new[] { new AssetBundleBuild { assetBundleName = id + ".bundle", assetNames = new[] { ScenePath } } }, BuildAssetBundleOptions.ChunkBasedCompression | BuildAssetBundleOptions.StrictMode, BuildTarget.WebGL);
            if (m == null) throw new Exception("bundle build failed");
            string h = m.GetAssetBundleHash(id + ".bundle").ToString(), file = id + "_" + h.Substring(0, 8) + ".bundle";
            foreach (var old in Directory.GetFiles(outDir, id + "_*.bundle")) File.Delete(old);
            File.Copy(tmp + "/" + id + ".bundle", outDir + "/" + file, true);
            long size = new FileInfo(outDir + "/" + file).Length;
            string idxPath = outDir + "/places.json"; var list = new List<Entry>();
            if (File.Exists(idxPath)) { var old = JsonUtility.FromJson<Index>(File.ReadAllText(idxPath)); if (old != null && old.places != null) list.AddRange(old.places.Where(e => e.id != id)); }
            list.Add(new Entry { id = id, file = file, hash = h, scene = ScenePath, needs = "" });
            File.WriteAllText(idxPath, JsonUtility.ToJson(new Index { places = list.ToArray() }));
            Directory.Delete(tmp, true);
            Debug.Log("D16A bundle " + file + " bytes " + size + " places " + list.Count);
        }
    }
}
