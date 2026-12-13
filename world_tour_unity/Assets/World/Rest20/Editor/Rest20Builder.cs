using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using WorldTour.World.Gameplay;

namespace WorldTour.World.Rest20.Editor
{
    /// <summary>
    /// REST20B: builds the cafe room (grey boxes) as the scene Assets/World/Rest20/Rest20.unity and ships it as its own LZ4 scene AssetBundle (rest20_&lt;hash8&gt;.bundle plus places.json, other places keep their line).
    /// Batch: -executeMethod WorldTour.World.Rest20.Editor.Rest20Builder.BuildAll -bundleOut &lt;site&gt;/Bundles. Always ends with EditorApplication.Exit.
    /// The room is 12 x 12 m centred on the origin (north = +z): the door in the south wall, Bellatrix's mat and water bowl beside it, six tables (seats 2 2 4 4 4 6), the kitchen counter and the ingredient shelf in the north,
    /// the till on the east side and the stage corner behind a closed curtain in the north-east corner. Nothing here is saved into the hub.
    /// </summary>
    public static class Rest20Builder
    {
        public const string Own = "Assets/World/Rest20/", ScenePath = Own + "Rest20.unity", JsonPath = Own + "Data/restaurant_scratch.json";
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

        public static void BuildAll()
        {
            try { BuildScene(); BuildBundle(); EditorApplication.Exit(0); }
            catch (Exception e) { Debug.LogError("R20B build failed: " + e); EditorApplication.Exit(1); }
        }

        public static void BuildScene()
        {
            Directory.CreateDirectory(Own + "Data");
            AssetDatabase.Refresh();
            var floor = Mat("Rest20_Floor", new Color(0.78f, 0.62f, 0.44f)); var wall = Mat("Rest20_Wall", new Color(0.97f, 0.92f, 0.82f)); var wood = Mat("Rest20_Wood", new Color(0.55f, 0.36f, 0.22f));
            var red = Mat("Rest20_Red", new Color(0.78f, 0.28f, 0.24f)); var blue = Mat("Rest20_Blue", new Color(0.30f, 0.52f, 0.80f)); var metal = Mat("Rest20_Metal", new Color(0.70f, 0.72f, 0.74f));
            var dark = Mat("Rest20_Dark", new Color(0.25f, 0.18f, 0.28f)); var green = Mat("Rest20_Green", new Color(0.40f, 0.68f, 0.40f)); var yellow = Mat("Rest20_Yellow", new Color(0.95f, 0.78f, 0.28f));
            var patron = Mat("Rest20_Patron", Color.white); Mat("Rest20_Lot", Color.white);
            var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject("Rest20").transform;
            Prim(PrimitiveType.Cube, root, "Floor", floor, new Vector3(0, -0.05f, 0), new Vector3(12.4f, 0.1f, 12.4f));
            Prim(PrimitiveType.Cube, root, "WallN", wall, new Vector3(0, 1.7f, 6.1f), new Vector3(12.4f, 3.4f, 0.2f));
            Prim(PrimitiveType.Cube, root, "WallW", wall, new Vector3(-6.1f, 0.7f, 0), new Vector3(0.2f, 1.4f, 12.4f));
            Prim(PrimitiveType.Cube, root, "WallE", wall, new Vector3(6.1f, 0.7f, 0), new Vector3(0.2f, 1.4f, 12.4f));
            Prim(PrimitiveType.Cube, root, "WallSW", wall, new Vector3(-3.6f, 0.45f, -6.1f), new Vector3(5.0f, 0.9f, 0.2f));
            Prim(PrimitiveType.Cube, root, "WallSE", wall, new Vector3(3.6f, 0.45f, -6.1f), new Vector3(5.0f, 0.9f, 0.2f));
            Prim(PrimitiveType.Cube, root, "DoorMat", red, new Vector3(0, 0.02f, -5.5f), new Vector3(1.8f, 0.04f, 1.0f));
            var doorSpot = Spot(root, "DoorOut", new Vector3(0, 0, -5.4f));
            // Bellatrix's mat and water bowl, on the customer side beside the door
            Prim(PrimitiveType.Cube, root, "DogMat", blue, new Vector3(-4.6f, 0.03f, -4.7f), new Vector3(1.5f, 0.06f, 1.1f));
            Prim(PrimitiveType.Cylinder, root, "WaterBowl", metal, new Vector3(-3.6f, 0.06f, -4.7f), new Vector3(0.45f, 0.06f, 0.45f));
            Prim(PrimitiveType.Cylinder, root, "Water", blue, new Vector3(-3.6f, 0.13f, -4.7f), new Vector3(0.36f, 0.01f, 0.36f));
            Spot(root, "DogMatSpot", new Vector3(-4.6f, 0, -4.7f));
            // six tables, seats 2 2 4 4 4 6; Stand = where she serves from (south), Seat = where the guest sits (north)
            var tables = new[] { new Vector3(-4f, 0, 0.8f), new Vector3(-1f, 0, 0.8f), new Vector3(2f, 0, 0.8f), new Vector3(-3.8f, 0, -2.2f), new Vector3(3f, 0, -2.2f), new Vector3(-0.5f, 0, -2.2f) };
            var rad = new[] { 0.7f, 0.7f, 0.9f, 0.9f, 0.9f, 1.1f };
            var stand = new Transform[6]; var seat = new Transform[6];
            for (int i = 0; i < 6; i++)
            {
                Vector3 t = tables[i];
                Prim(PrimitiveType.Cylinder, root, "Table_" + (i + 1), wood, new Vector3(t.x, 0.72f, t.z), new Vector3(rad[i] * 2f, 0.05f, rad[i] * 2f));
                Prim(PrimitiveType.Cylinder, root, "TableLeg_" + (i + 1), wood, new Vector3(t.x, 0.36f, t.z), new Vector3(0.18f, 0.36f, 0.18f));
                Block(root, t, rad[i] + 0.1f);
                stand[i] = Spot(root, "Stand_" + (i + 1), new Vector3(t.x, 0, t.z - rad[i] - 0.75f));
                seat[i] = Spot(root, "Seat_" + (i + 1), new Vector3(t.x, 0, t.z + rad[i] + 0.35f));
            }
            // kitchen counter, card board, ingredient shelf
            Prim(PrimitiveType.Cube, root, "KitchenCounter", wood, new Vector3(1f, 0.5f, 4.7f), new Vector3(4.6f, 1f, 0.8f));
            Prim(PrimitiveType.Cube, root, "CounterTop", metal, new Vector3(1f, 1.02f, 4.7f), new Vector3(4.7f, 0.05f, 0.9f));
            Prim(PrimitiveType.Cube, root, "CardBoard", yellow, new Vector3(-0.2f, 1.5f, 5.0f), new Vector3(0.9f, 0.6f, 0.05f));
            Prim(PrimitiveType.Cube, root, "Oven", dark, new Vector3(2.4f, 1.3f, 4.9f), new Vector3(0.9f, 0.5f, 0.5f));
            foreach (float bx in new[] { -0.8f, 0.5f, 1.8f, 3.0f }) Block(root, new Vector3(bx, 0, 4.7f), 0.9f);
            var cook = Spot(root, "CookSpot", new Vector3(1f, 0, 3.4f));
            Prim(PrimitiveType.Cube, root, "ShelfBack", wood, new Vector3(-3.7f, 1.0f, 5.8f), new Vector3(3.8f, 2f, 0.3f));
            for (int s = 0; s < 3; s++) for (int j = 0; j < 8; j++) Prim(PrimitiveType.Cylinder, root, "Jar", j % 3 == 0 ? green : j % 3 == 1 ? yellow : red, new Vector3(-5.4f + j * 0.47f, 0.45f + s * 0.6f, 5.55f), new Vector3(0.28f, 0.12f, 0.28f));
            foreach (float bx in new[] { -5.0f, -3.7f, -2.4f }) Block(root, new Vector3(bx, 0, 5.6f), 0.7f);
            // the till (east side) and the stage corner behind a closed curtain
            Prim(PrimitiveType.Cube, root, "TillCounter", wood, new Vector3(4.9f, 0.5f, -3.6f), new Vector3(1.4f, 1f, 0.9f));
            Prim(PrimitiveType.Cube, root, "TillBox", metal, new Vector3(4.9f, 1.15f, -3.6f), new Vector3(0.6f, 0.3f, 0.5f));
            Block(root, new Vector3(4.9f, 0, -3.6f), 0.8f);
            var till = Spot(root, "TillSpot", new Vector3(3.75f, 0, -3.6f));
            Prim(PrimitiveType.Cube, root, "StageDeck", wood, new Vector3(4.7f, 0.15f, 3.8f), new Vector3(2.4f, 0.3f, 2.6f));
            Prim(PrimitiveType.Cylinder, root, "MicStand", metal, new Vector3(4.4f, 0.9f, 3.8f), new Vector3(0.05f, 0.6f, 0.05f));
            Prim(PrimitiveType.Cube, root, "Amp", dark, new Vector3(5.5f, 0.6f, 4.6f), new Vector3(0.7f, 0.6f, 0.5f));
            Prim(PrimitiveType.Cube, root, "StageCurtain", red, new Vector3(3.7f, 1.2f, 3.8f), new Vector3(0.1f, 2.4f, 2.6f));
            Block(root, new Vector3(4.8f, 0, 3.8f), 1.5f);
            Prim(PrimitiveType.Cube, root, "OpenSign", yellow, new Vector3(-1.9f, 0.6f, -5.7f), new Vector3(0.9f, 1.2f, 0.08f));
            var open = Spot(root, "OpenSpot", new Vector3(-1.9f, 0, -4.7f));
            Block(root, new Vector3(-1.9f, 0, -5.7f), 0.5f);
            // light, spawn, place marker, the brain
            var sun = new GameObject("Sun"); sun.transform.SetParent(root, false); var l = sun.AddComponent<Light>(); l.type = LightType.Directional; l.intensity = 1.1f; l.shadows = LightShadows.None; l.color = new Color(1f, 0.96f, 0.9f); sun.transform.rotation = Quaternion.Euler(55f, -30f, 0f);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.62f, 0.60f, 0.62f); RenderSettings.sun = l; RenderSettings.fog = false;
            var spn = Spot(root, "PlayerSpawn", new Vector3(0, 0, -4.3f)); spn.rotation = Quaternion.identity;
            var wp = new GameObject("PlaceInfo").AddComponent<WorldPlace>(); wp.transform.SetParent(root, false); wp.placeId = "coffee"; wp.interior = "rest20";
            var room = new GameObject("Rest20Room").AddComponent<Rest20Room>(); room.transform.SetParent(root, false);
            room.restaurantJson = AssetDatabase.LoadAssetAtPath<TextAsset>(JsonPath); room.patronMat = patron;
            room.doorSpot = doorSpot; room.cookSpot = cook; room.tillSpot = till; room.openSpot = open; room.tableStand = stand; room.tableSeat = seat;
            if (room.restaurantJson == null) throw new Exception("no " + JsonPath);
            EditorSceneManager.SaveScene(sc, ScenePath);
            Debug.Log("R20B scene saved: objects " + root.GetComponentsInChildren<Transform>(true).Length + " renderers " + root.GetComponentsInChildren<Renderer>(true).Length);
        }

        [Serializable] sealed class Entry { public string id, file, hash, scene, needs; }
        [Serializable] sealed class Index { public Entry[] places; }

        public static void BuildBundle()
        {
            string outDir = Arg("-bundleOut") ?? "D:/repos/scratchbuild/rest20/site/Bundles";
            string id = "rest20", tmp = outDir + "_tmp"; if (Directory.Exists(tmp)) Directory.Delete(tmp, true); Directory.CreateDirectory(tmp); Directory.CreateDirectory(outDir);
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
            Debug.Log("R20B bundle " + file + " bytes " + size + " places " + list.Count);
        }
    }
}
