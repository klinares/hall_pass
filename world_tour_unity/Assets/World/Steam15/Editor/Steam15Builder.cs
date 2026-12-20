using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.SceneManagement;

namespace WorldTour.World.Steam15.Editor
{
    /// <summary>
    /// Stage 15B box 1: builds our own scene Assets/World/Steam15/Steam15.unity from the accepted subset of the Steampunk City pack (referenced in place, never copied) and the scene AssetBundle for it in the
    /// 12.6 shape (one bundle, LZ4, hash in the file name, places.json index). The rough layout follows unity_team/shots/phase15/15B_topview.png. The pack's Demo_Street scene is read only: its objects of the accepted
    /// kinds, in the windows the sketch uses, are placed again in our scene (the road and sidewalk tiles of the two new streets and the houses on them are new). Run in batch mode: -executeMethod ...Steam15Builder.BuildScene.
    /// </summary>
    public static partial class Steam15Builder
    {
        public const string ScenePath = "Assets/World/Steam15/Steam15.unity";
        const string Pack = "Assets/ThirdParty/ArtEquilibrium/Steampunk_City/";
        const string Demo = Pack + "Scenes/Demo_Street.unity";

        struct Item { public string src, name, group; public Vector3 pos, scale; public Quaternion rot; }

        static string Arg(string n) { var a = Environment.GetCommandLineArgs(); for (int i = 0; i < a.Length - 1; i++) if (a[i] == n) return a[i + 1]; return null; }
        static bool InRect(Vector3 p, float x0, float x1, float z0, float z1) { return p.x >= x0 && p.x <= x1 && p.z >= z0 && p.z <= z1; }
        // the stone building beside the station (modules of House and Additions): the template of every house on the two streets
        static readonly Vector4 Tpl = new Vector4(30f, 44.5f, 19f, 29.5f);   // x0 x1 z0 z1
        static readonly Vector3 TplC = new Vector3(37f, 0f, 24f);

        static GameObject Prefab(string path) { return AssetDatabase.LoadAssetAtPath<GameObject>(path); }
        static string Find(string name, string folder) { var g = AssetDatabase.FindAssets(name + " t:Prefab", new[] { Pack + folder }).Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault(p => Path.GetFileNameWithoutExtension(p) == name); return g; }

        static List<Item> ReadDemo()
        {
            var items = new List<Item>();
            EditorSceneManager.OpenScene(Demo, OpenSceneMode.Single);
            foreach (var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var g = t.gameObject; string src = null;
                if (PrefabUtility.IsOutermostPrefabInstanceRoot(g))
                {
                    var o = PrefabUtility.GetCorrespondingObjectFromOriginalSource(g); if (o != null) src = AssetDatabase.GetAssetPath(o);
                }
                else if (t.parent != null && t.parent.name == "Background" && t.name.StartsWith("Factory_Chimney_"))
                {
                    string baseName = t.name.Substring(0, "Factory_Chimney_01".Length); src = Find(baseName, "Prefabs/Factory");
                }
                if (string.IsNullOrEmpty(src)) continue;
                items.Add(new Item { src = src, name = t.name, group = t.root.name, pos = t.position, rot = t.rotation, scale = t.lossyScale });
            }
            return items;
        }

        static bool Accept(Item it)
        {
            string s = it.src; var p = it.pos;
            if (s.Contains("Conditioner_01")) return false;   // adviser: leave out the "OSIARIA" box
            if (s.Contains("/Palace/") || s.Contains("Collected_Buildings/Palace") || s.Contains("Steampunk_Car") || s.Contains("Construction_Crane_01")) return false;
            if (s.Contains("Collected_Buildings/")) return s.Contains("Factory_01");
            if (s.Contains("/Transport/")) return s.Contains("Steam_Locomotive") || s.Contains("Railcar") || s.Contains("Construction_Crane_02");   // the airship is placed by hand
            if (s.Contains("/Railway_Station/") || it.group == "Railway_Station") return p.z > 18f && p.z < 62f && p.x > 8f && p.x < 34f;
            if (s.Contains("/Factory/")) return true;
            if (InRect(p, Tpl.x, Tpl.y, Tpl.z, Tpl.w) && (s.Contains("/House/") || s.Contains("/Additions_to_Homes/") || s.Contains("/Props/"))) return true;
            if (s.Contains("/Street/Road/")) return p.x > -4f && p.x < 36.5f && p.z > -9f && p.z < 20.5f;   // the square and the forecourt; the new streets have their own tiles
            if (s.Contains("/Street/"))
            {
                if (p.y > 8f) return false;
                if (it.name.StartsWith("Poster_")) return false;   // posters sat on the ready-made houses we left out
                return p.x > -6f && p.x < 38f && p.z > -9f && p.z < 62f;
            }
            if (s.Contains("/Props/")) return p.y < 2f && p.x > -6f && p.x < 38f && p.z > -9f && p.z < 62f;
            return false;   // House and Additions elsewhere belonged to the ready-made houses
        }

        static GameObject Place(string path, Vector3 pos, Quaternion rot, Vector3 scale, Transform parent, string name = null)
        {
            var pf = Prefab(path); if (pf == null) { Debug.LogWarning("S15B missing prefab " + path); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, parent);
            go.transform.SetPositionAndRotation(pos, rot); go.transform.localScale = scale;
            if (name != null) go.name = name;
            string fn = Path.GetFileNameWithoutExtension(path);
            if (path.Contains("/Street/Road/") && (fn.StartsWith("Road_6x6") || fn.StartsWith("Sidewalk"))) s_RoadTiles.Add(go);
            return go;
        }

        static Transform Group(Transform root, string n) { var t = root.Find(n); if (t != null) return t; var g = new GameObject(n); g.transform.SetParent(root, false); return g.transform; }

        // a copy of the template building: its facade (-z) turned to face (dx, dz), centred on c
        static void CloneTemplate(List<Item> tpl, Vector3 c, Vector2 facing, Transform parent, string label)
        {
            float th = Mathf.Atan2(-facing.x, -facing.y) * Mathf.Rad2Deg; var q = Quaternion.Euler(0, th, 0);
            var holder = new GameObject(label).transform; holder.SetParent(parent, false);
            foreach (var it in tpl) Place(it.src, c + q * (it.pos - TplC), q * it.rot, it.scale, holder, it.name);
            s_Houses.Add(new HouseRef { holder = holder, c = c, th = th });
        }

        public static void BuildScene()
        {
            var items = ReadDemo();
            var tpl = items.Where(i => !i.src.Contains("Conditioner_01") && InRect(i.pos, Tpl.x, Tpl.y, Tpl.z, Tpl.w) && (i.src.Contains("/House/") || i.src.Contains("/Additions_to_Homes/") || i.src.Contains("/Props/"))).ToList();
            var keep = items.Where(Accept).ToList();
            Debug.Log("S15B demo items " + items.Count + " kept " + keep.Count + " template " + tpl.Count);

            var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            s_Houses.Clear(); s_RoadTiles.Clear();
            var root = new GameObject("Steam15").transform;
            foreach (var it in keep)
            {
                string grp = it.src.Contains("/Railway_Station/") || it.src.Contains("Locomotive") || it.src.Contains("Railcar") ? "Station" : it.src.Contains("/Factory/") || it.src.Contains("Factory_01") || it.src.Contains("Crane") ? "Factory" :
                             it.src.Contains("/Street/Road/") ? "Roads" : InRect(it.pos, Tpl.x, Tpl.y, Tpl.z, Tpl.w) ? "StationEastHouse" : "Square";
                Place(it.src, it.pos, it.rot, it.scale, Group(root, grp), it.name);
            }
            var streets = Group(root, "Streets");
            string road = Find("Road_6x6_m", "Prefabs/Street/Road"), walk = Find("Sidewalk_6x2_m_01", "Prefabs/Street/Road");
            string lamp = Find("Lamppost_01", "Prefabs/Street"), hyd = Find("Hydrant_01", "Prefabs/Street"), bench = Find("Bench_01", "Prefabs/Props"), barrel = Find("Barrel_01", "Prefabs/Props"), box = Find("Box_01", "Prefabs/Props");
            // east street: road along z=10 from x=39 to x=75, houses both sides, a house closing the far end
            for (float x = 39; x <= 75; x += 6) { Place(road, new Vector3(x, 0, 10), Quaternion.identity, Vector3.one, streets, "Road_E"); Place(walk, new Vector3(x, 0.1f, 6), Quaternion.identity, Vector3.one, streets, "Walk_E"); Place(walk, new Vector3(x, 0.1f, 14), Quaternion.identity, Vector3.one, streets, "Walk_E"); }
            for (float x = 44; x <= 68; x += 12) { CloneTemplate(tpl, new Vector3(x, 0, 1f), new Vector2(0, 1), streets, "House_ES"); }
            for (float x = 63; x <= 75; x += 12) { CloneTemplate(tpl, new Vector3(x, 0, 19f), new Vector2(0, -1), streets, "House_EN"); }
            CloneTemplate(tpl, new Vector3(83, 0, 10), new Vector2(-1, 0), streets, "House_Eend");
            // south street: road along x=24 from z=-12 to z=-42, houses both sides, a house closing the end
            for (float z = -12; z >= -42; z -= 6) { Place(road, new Vector3(24, 0, z), Quaternion.identity, Vector3.one, streets, "Road_S"); Place(walk, new Vector3(20, 0.1f, z), Quaternion.Euler(0, 90, 0), Vector3.one, streets, "Walk_S"); Place(walk, new Vector3(28, 0.1f, z), Quaternion.Euler(0, 90, 0), Vector3.one, streets, "Walk_S"); }
            for (float z = -16; z >= -40; z -= 12) { CloneTemplate(tpl, new Vector3(15f, 0, z), new Vector2(1, 0), streets, "House_SW"); CloneTemplate(tpl, new Vector3(33f, 0, z), new Vector2(-1, 0), streets, "House_SE"); }
            CloneTemplate(tpl, new Vector3(24, 0, -50), new Vector2(0, 1), streets, "House_Send");
            // street props
            var props = Group(root, "StreetProps");
            for (float x = 42; x <= 72; x += 12) { Place(lamp, new Vector3(x, 0.1f, 7f), Quaternion.identity, Vector3.one, props); Place(bench, new Vector3(x + 5, 0.1f, 13.2f), Quaternion.Euler(0, 180, 0), Vector3.one, props); }
            for (float z = -14; z >= -40; z -= 12) { Place(lamp, new Vector3(21f, 0.1f, z), Quaternion.identity, Vector3.one, props); Place(hyd, new Vector3(27f, 0.1f, z - 4), Quaternion.identity, Vector3.one, props); Place(barrel, new Vector3(27.5f, 0.1f, z + 3), Quaternion.identity, Vector3.one, props); Place(box, new Vector3(20.5f, 0.1f, z - 3), Quaternion.identity, Vector3.one, props); }
            // the airship dock: raised deck beside the station, a ramp up from the forecourt, the airship moored on the far side
            var dock = Group(root, "Dock");
            for (int ix = 0; ix < 2; ix++) for (int iz = 0; iz < 4; iz++) Place(road, new Vector3(48 + ix * 6, 5f, 43 + iz * 6), Quaternion.identity, Vector3.one, dock, "Deck");
            float rise = 5f, run = 18f; float ang = Mathf.Atan2(rise, run) * Mathf.Rad2Deg;
            for (int i = 0; i < 3; i++) { float zc = 25 + i * 6; Place(road, new Vector3(48f, 0.1f + rise * (zc - 22) / run, zc), Quaternion.Euler(-ang, 0, 0), Vector3.one, dock, "Ramp"); }
            string colH = Find("Column_01", "Prefabs/Street");
            foreach (var cx in new[] { 46f, 56f }) foreach (var cz in new[] { 41f, 65f }) Place(colH, new Vector3(cx, 2.5f, cz), Quaternion.identity, new Vector3(1, 5.5f, 1), dock, "Support");
            string ship = Pack + "Prefabs/Transport/Airship.prefab"; Place(ship, new Vector3(66f, 5.2f, 54f), Quaternion.Euler(0, 90, 0), Vector3.one, dock, "Airship");
            Box2(root, tpl, items);
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);
            ReplaceMeshColliders(root);
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(sc, ScenePath);
            if (Stage() >= 3) BakeLighting(sc, root);
            var rs = root.GetComponentsInChildren<Renderer>(true);
            Debug.Log("S15B scene saved: objects " + root.GetComponentsInChildren<Transform>(true).Length + " renderers " + rs.Length + " lodgroups " + root.GetComponentsInChildren<LODGroup>(true).Length + " colliders " + root.GetComponentsInChildren<Collider>(true).Length);
        }

        /// <summary>Box 1b: MeshCollider is stripped from the main build (class 64), so the scene must hold none. Scene overrides only (no pack prefab is edited): a MeshCollider whose
        /// world bounds start above 2.2 m (roofs, trusses, anything overhead) is removed; every other one becomes a BoxCollider of its mesh bounds. Box 2 hand-places the real walk boundaries.</summary>
        static void ReplaceMeshColliders(Transform root)
        {
            int boxed = 0, removed = 0;
            foreach (var mc in root.GetComponentsInChildren<MeshCollider>(true).ToList())
            {
                var go = mc.gameObject; var mesh = mc.sharedMesh; bool overhead = false; Bounds wb = default;
                if (mesh != null) { var r = go.GetComponent<Renderer>(); if (r != null) { wb = r.bounds; overhead = wb.min.y > 2.2f; } }
                UnityEngine.Object.DestroyImmediate(mc);
                if (mesh == null || overhead) { removed++; continue; }
                var bc = go.AddComponent<BoxCollider>(); bc.center = mesh.bounds.center; bc.size = mesh.bounds.size; boxed++;
            }
            // class 136 (CapsuleCollider) is stripped as well: the few in the pack become boxes of their bounds
            int caps = 0;
            foreach (var cc in root.GetComponentsInChildren<CapsuleCollider>(true).ToList())
            {
                var go = cc.gameObject; Vector3 c = cc.center, sz = cc.direction == 0 ? new Vector3(cc.height, cc.radius * 2, cc.radius * 2) : cc.direction == 1 ? new Vector3(cc.radius * 2, cc.height, cc.radius * 2) : new Vector3(cc.radius * 2, cc.radius * 2, cc.height);
                UnityEngine.Object.DestroyImmediate(cc); var bc = go.AddComponent<BoxCollider>(); bc.center = c; bc.size = sz; caps++;
            }
            Debug.Log("S15B capsule colliders boxed " + caps);
            Debug.Log("S15B mesh colliders: boxed " + boxed + " removed(overhead or no mesh) " + removed + " left " + root.GetComponentsInChildren<MeshCollider>(true).Length);
        }

        /// <summary>Builds the place bundle into -bundleOut (default scratch site Bundles folder) as steam15_&lt;hash8&gt;.bundle plus places.json; -scene overrides the scene asset (the clock tower variant).</summary>
        public static void BuildBundle()
        {
            string outDir = Arg("-bundleOut") ?? "D:/repos/scratchbuild/steam15/site1/Bundles";
            string scene = Arg("-scene") ?? ScenePath;
            string id = Arg("-placeId") ?? "steam15";
            // Stage 21 (IPAD2): -webglTex astc|etc2|dxt|generic picks the WebGL texture compression the bundle's textures are built for (same flag as BuildWeb.BuildWorld; kept in Library/, not in ProjectSettings)
            string tex = Arg("-webglTex");
            if (!string.IsNullOrEmpty(tex))
            {
                switch (tex.ToLowerInvariant())
                {
                    case "astc": EditorUserBuildSettings.webGLBuildSubtarget = WebGLTextureSubtarget.ASTC; break;
                    case "etc2": EditorUserBuildSettings.webGLBuildSubtarget = WebGLTextureSubtarget.ETC2; break;
                    case "dxt": EditorUserBuildSettings.webGLBuildSubtarget = WebGLTextureSubtarget.DXT; break;
                    case "generic": EditorUserBuildSettings.webGLBuildSubtarget = WebGLTextureSubtarget.Generic; break;
                    default: Debug.LogError("S15B -webglTex must be astc, etc2, dxt or generic"); EditorApplication.Exit(1); return;
                }
            }
            Debug.Log("S15B texture subtarget " + EditorUserBuildSettings.webGLBuildSubtarget);
            string tmp = outDir + "_tmp"; if (Directory.Exists(tmp)) Directory.Delete(tmp, true); Directory.CreateDirectory(tmp); Directory.CreateDirectory(outDir);
            var m = BuildPipeline.BuildAssetBundles(tmp, new[] { new AssetBundleBuild { assetBundleName = id + ".bundle", assetNames = new[] { scene } } }, (Arg("-uncompressed") == "1" ? BuildAssetBundleOptions.UncompressedAssetBundle : BuildAssetBundleOptions.ChunkBasedCompression) | BuildAssetBundleOptions.StrictMode, BuildTarget.WebGL);
            if (m == null) { Debug.LogError("S15B bundle build failed"); EditorApplication.Exit(1); return; }
            var h = m.GetAssetBundleHash(id + ".bundle").ToString();
            string file = id + (Arg("-fileTag") ?? "") + "_" + h.Substring(0, 8) + ".bundle";
            foreach (var old in Directory.GetFiles(outDir, id + "_*.bundle")) File.Delete(old);
            File.Copy(tmp + "/" + id + ".bundle", outDir + "/" + file, true);
            long size = new FileInfo(outDir + "/" + file).Length;
            // merge the index (other places keep their line)
            string idxPath = outDir + "/" + (Arg("-indexName") ?? "places.json"); var lines = new List<string>();
            lines.Add("{\"id\":\"" + id + "\",\"file\":\"" + file + "\",\"hash\":\"" + h + "\",\"scene\":\"" + scene + "\"}");
            File.WriteAllText(idxPath, "{\"places\":[" + string.Join(",", lines) + "]}");
            Directory.Delete(tmp, true);
            Debug.Log("S15B bundle " + file + " bytes " + size + " scene " + scene);
        }

        /// <summary>Per-group runtime sizes of the scene's meshes and textures (cut candidates) and the clock tower on its own. Writes -reportOut.</summary>
        public static void Report()
        {
            string o = Arg("-reportOut") ?? "D:/repos/scratchbuild/steam15b/report_sizes.txt";
            var sb = new StringBuilder();
            Func<string, HashSet<string>> deps = p => new HashSet<string>(AssetDatabase.GetDependencies(p, true));
            var sceneDeps = deps(ScenePath);
            Func<IEnumerable<string>, string, long> sum = null;
            Func<string, long> sizeOf = path =>
            {
                long s = 0;
                if (path.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase)) foreach (var m in AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>()) s += Profiler.GetRuntimeMemorySizeLong(m);
                else { var t = AssetDatabase.LoadAssetAtPath<Texture>(path); if (t != null) s += Profiler.GetRuntimeMemorySizeLong(t); }
                return s;
            };
            Action<string, IEnumerable<string>> dump = (title, set) =>
            {
                var rows = set.Where(p => p.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase) || p.EndsWith(".tga", StringComparison.OrdinalIgnoreCase) || p.EndsWith(".png", StringComparison.OrdinalIgnoreCase) || p.EndsWith(".psd", StringComparison.OrdinalIgnoreCase)).Select(p => (p, sizeOf(p))).OrderByDescending(x => x.Item2).ToList();
                long mesh = rows.Where(r => r.p.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase)).Sum(r => r.Item2), tex = rows.Where(r => !r.p.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase)).Sum(r => r.Item2);
                sb.AppendLine("== " + title + ": meshes " + (mesh / 1048576.0).ToString("F1") + " MB (" + rows.Count(r => r.p.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase)) + " files), textures " + (tex / 1048576.0).ToString("F1") + " MB (" + rows.Count(r => !r.p.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase)) + " files) at runtime");
                foreach (var r in rows.Take(45)) sb.AppendLine("  " + (r.Item2 / 1048576.0).ToString("F2") + " MB  " + r.p.Replace(Pack, ""));
            };
            dump("Steam15.unity (everything it uses)", sceneDeps);
            var byFolder = sceneDeps.Where(p => p.StartsWith(Pack + "Models/")).GroupBy(p => p.Substring((Pack + "Models/").Length).Split('/')[0]).Select(g => (g.Key, g.Sum(sizeOf))).OrderByDescending(x => x.Item2);
            sb.AppendLine("== meshes by folder"); foreach (var g in byFolder) sb.AppendLine("  " + g.Key + " " + (g.Item2 / 1048576.0).ToString("F2") + " MB");
            var byTex = sceneDeps.Where(p => p.StartsWith(Pack + "Textures/")).GroupBy(p => p.Substring((Pack + "Textures/").Length).Split('/')[0]).Select(g => (g.Key, g.Sum(sizeOf))).OrderByDescending(x => x.Item2);
            sb.AppendLine("== textures by folder"); foreach (var g in byTex) sb.AppendLine("  " + g.Key + " " + (g.Item2 / 1048576.0).ToString("F2") + " MB");
            var tower = deps(Pack + "Prefabs/Collected_Buildings/Palace_01.prefab");
            dump("Palace_01 (clock tower) alone", tower);
            var extra = tower.Where(p => !sceneDeps.Contains(p)).ToList();
            dump("Palace_01 beyond what Steam15.unity already uses", extra);
            sb.AppendLine("Palace_01 prefab files: " + tower.Count + ", new beyond scene: " + extra.Count);
            File.WriteAllText(o, sb.ToString());
            Debug.Log("S15B report written");
        }

        /// <summary>Makes a throw-away scene = Steam15 plus the clock tower (Palace_01 at its demo spot) for the size comparison.</summary>
        public static void BuildClockVariantScene()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(Prefab(Pack + "Prefabs/Collected_Buildings/Palace_01.prefab"));
            go.transform.position = new Vector3(1.1f, 0, 32f);
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), "Assets/World/Steam15/Temp_Steam15_clock.unity");
            Debug.Log("S15B clock variant saved");
        }
    }
}
