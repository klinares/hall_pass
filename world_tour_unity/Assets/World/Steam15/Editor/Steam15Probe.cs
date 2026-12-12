using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace WorldTour.World.Steam15.Editor
{
    /// <summary>15B box 1: read-only questions about the pack's Demo_Street scene (clock tower, right-edge objects). Writes only to scratchbuild and the shots folder.</summary>
    public static class Steam15Probe
    {
        const string Demo = "Assets/ThirdParty/ArtEquilibrium/Steampunk_City/Scenes/Demo_Street.unity";
        static string Path_(Transform t) { var s = t.name; while (t.parent != null) { t = t.parent; s = t.name + "/" + s; } return s; }
        static string Src(GameObject g)
        {
            var o = PrefabUtility.GetCorrespondingObjectFromOriginalSource(g); if (o == null) return "(not a prefab)";
            return AssetDatabase.GetAssetPath(o);
        }
        static GameObject TopPrefabRoot(GameObject g) { var r = PrefabUtility.GetNearestPrefabInstanceRoot(g); return r != null ? r : g; }

        public static void Run()
        {
            EditorSceneManager.OpenScene(Demo, OpenSceneMode.Single);
            var sb = new StringBuilder();
            // 1. clock tower: every renderer near the Street_Clock_02 at (4.7, 20.7, 28.6)
            var all = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var clockPos = new Vector3(4.7f, 20.7f, 28.6f);
            sb.AppendLine("== near the clock (r<14 m of the clock)");
            foreach (var r in all.Where(r => (r.bounds.center - clockPos).magnitude < 14f).OrderBy(r => r.bounds.center.y))
            {
                var mf = r.GetComponent<MeshFilter>();
                sb.AppendLine(Path_(r.transform) + " | root " + Src(TopPrefabRoot(r.gameObject)) + " | mesh " + (mf != null && mf.sharedMesh != null ? AssetDatabase.GetAssetPath(mf.sharedMesh) + "#" + mf.sharedMesh.name : "-") + " | c " + r.bounds.center.ToString("F1") + " s " + r.bounds.size.ToString("F1"));
            }
            // tall (>12 m) renderers anywhere
            sb.AppendLine("== all renderers with bounds height > 12 m");
            foreach (var r in all.Where(r => r.bounds.size.y > 12f).OrderBy(r => r.bounds.center.x))
                sb.AppendLine(Path_(r.transform) + " | root " + Src(TopPrefabRoot(r.gameObject)) + " | c " + r.bounds.center.ToString("F1") + " s " + r.bounds.size.ToString("F1"));
            // 2. right edge: rays through the stick figure and the poster group in 15A_square_overview (1600x900)
            var camGo = new GameObject("probecam"); var cam = camGo.AddComponent<Camera>();
            cam.transform.position = new Vector3(34.8f, 3.1f, -7.4f); cam.transform.rotation = Quaternion.Euler(354, 310, 0); cam.fieldOfView = 82.4f; cam.aspect = 1600f / 900f;
            sb.AppendLine("== right edge rays");
            foreach (var px in new[] { new Vector2(1582, 430), new Vector2(1580, 410), new Vector2(1585, 440), new Vector2(1410, 395), new Vector2(1405, 420), new Vector2(1415, 385), new Vector2(1500, 300), new Vector2(1560, 360), new Vector2(1585, 360) })
            {
                var ray = cam.ScreenPointToRay(new Vector3(px.x, 900 - px.y, 0));
                var hits = all.Select(r => { float d; return r.bounds.IntersectRay(ray, out d) ? (r, d) : (null, 0f); }).Where(h => h.Item1 != null).OrderBy(h => h.Item2).Take(6);
                sb.AppendLine("pixel " + px + ":");
                foreach (var h in hits)
                {
                    var r = h.Item1; var mf = r.GetComponent<MeshFilter>();
                    sb.AppendLine("   d=" + h.Item2.ToString("F1") + " " + Path_(r.transform) + " | root " + Src(TopPrefabRoot(r.gameObject)) + " | mesh " + (mf != null && mf.sharedMesh != null ? mf.sharedMesh.name : "-") + " | mat " + string.Join(",", r.sharedMaterials.Select(m => m != null ? m.name : "null")) + " | c " + r.bounds.center.ToString("F1") + " s " + r.bounds.size.ToString("F1"));
                }
            }
            Directory.CreateDirectory("D:/repos/scratchbuild/steam15b");
            File.WriteAllText("D:/repos/scratchbuild/steam15b/probe.txt", sb.ToString());
            Debug.Log("S15B probe written");
        }

        // views file lines: name px py pz tx ty tz fov ; renders from Demo_Street into outDir
        public static void Shots()
        {
            EditorSceneManager.OpenScene(Demo, OpenSceneMode.Single);
            var sb = new StringBuilder();
            var all = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var c = new Vector3(36.8f, 3.0f, 19.0f);
            sb.AppendLine("== small renderers within 9 m of the poster corner");
            foreach (var r in all.Where(r => (r.bounds.center - c).magnitude < 4.5f && r.bounds.size.magnitude < 12f).OrderBy(r => (r.bounds.center - c).magnitude))
            {
                var mf = r.GetComponent<MeshFilter>();
                sb.AppendLine(Path_(r.transform) + " | root " + Src(TopPrefabRoot(r.gameObject)) + " | mat " + string.Join(",", r.sharedMaterials.Select(m => m != null ? m.name : "null")) + " | c " + r.bounds.center.ToString("F1") + " s " + r.bounds.size.ToString("F1"));
            }
            File.WriteAllText("D:/repos/scratchbuild/steam15b/probe2.txt", sb.ToString());
            var camGo = new GameObject("probecam"); var cam = camGo.AddComponent<Camera>(); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.55f, 0.7f, 0.9f); cam.nearClipPlane = 0.1f; cam.farClipPlane = 400f;
            int w = 1600, h = 900; var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 2 };
            foreach (var line in File.ReadAllLines("D:/repos/scratchbuild/steam15b/views.txt"))
            {
                var a = line.Split(' '); if (a[0] == "shipmove") { var sh = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(tt => tt.name == "Airship"); if (sh != null) { var bb = new Bounds(sh.position, Vector3.zero); bool fi = true; foreach (var rr in sh.GetComponentsInChildren<Renderer>()) { if (fi) { bb = rr.bounds; fi = false; } else bb.Encapsulate(rr.bounds); } float yaw = float.Parse(a[4], System.Globalization.CultureInfo.InvariantCulture); sh.RotateAround(bb.center, Vector3.up, yaw); sh.position += new Vector3(float.Parse(a[1], System.Globalization.CultureInfo.InvariantCulture), float.Parse(a[2], System.Globalization.CultureInfo.InvariantCulture), float.Parse(a[3], System.Globalization.CultureInfo.InvariantCulture)); Debug.Log("S15F ship bounds " + bb.min + " " + bb.max); } continue; }
                if (a[0] == "hide") { foreach (var g in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(t => t.name == a[1] || t.name.StartsWith(a[1] + " (")).ToList()) g.gameObject.SetActive(false); continue; } if (a.Length < 8) continue;
                float F(int i) => float.Parse(a[i], System.Globalization.CultureInfo.InvariantCulture);
                cam.transform.position = new Vector3(F(1), F(2), F(3)); cam.transform.LookAt(new Vector3(F(4), F(5), F(6))); cam.fieldOfView = F(7);
                cam.targetTexture = rt; cam.Render();
                RenderTexture.active = rt; var t = new Texture2D(w, h, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply();
                File.WriteAllBytes("D:/repos/scratchbuild/steam15b/" + a[0] + ".png", t.EncodeToPNG());
                RenderTexture.active = null; cam.targetTexture = null; Object.DestroyImmediate(t);
            }
            Debug.Log("S15B shots done");
        }

        // renders views2 lines (name px py pz tx ty tz fov [post]) from our own scene (-scene) with its sky, fog and film volume
        public static void ShotsScene()
        {
            string sp = System.Environment.GetCommandLineArgs().SkipWhile(a => a != "-scene").Skip(1).FirstOrDefault() ?? "Assets/World/Steam15/Steam15.unity";
            string vf = System.Environment.GetCommandLineArgs().SkipWhile(a => a != "-views").Skip(1).FirstOrDefault() ?? "D:/repos/scratchbuild/steam15b/views2.txt";
            string outDir = System.Environment.GetCommandLineArgs().SkipWhile(a => a != "-shotsOut").Skip(1).FirstOrDefault() ?? "D:/repos/scratchbuild/steam15b/shots";
            Directory.CreateDirectory(outDir);
            EditorSceneManager.OpenScene(sp, OpenSceneMode.Single);
            var camGo = new GameObject("probecam"); var cam = camGo.AddComponent<Camera>(); cam.clearFlags = CameraClearFlags.Skybox; cam.nearClipPlane = 0.2f; cam.farClipPlane = 500f;
            var data = camGo.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>(); data.renderPostProcessing = true;
            int w = 1600, h = 900; var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 2 };
            foreach (var line in File.ReadAllLines(vf))
            {
                var a = line.Split(' '); if (a[0] == "hide") { foreach (var g in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(tt => tt.name == a[1]).ToList()) g.gameObject.SetActive(false); continue; } if (a.Length < 8) continue;
                System.Func<int, float> F = i => float.Parse(a[i], System.Globalization.CultureInfo.InvariantCulture);
                cam.transform.position = new Vector3(F(1), F(2), F(3)); cam.transform.LookAt(new Vector3(F(4), F(5), F(6))); cam.fieldOfView = F(7);
                cam.targetTexture = rt; cam.Render();
                RenderTexture.active = rt; var t = new Texture2D(w, h, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply();
                File.WriteAllBytes(outDir + "/" + a[0] + ".png", t.EncodeToPNG());
                RenderTexture.active = null; cam.targetTexture = null; Object.DestroyImmediate(t);
            }
            Debug.Log("S15B scene shots done");
        }
    }
}
