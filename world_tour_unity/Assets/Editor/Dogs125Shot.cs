// Stage 12.5 (DOGS): editor tools run in batch mode. Sheet: builds every dog look exactly as the game does and renders a 1280x720 sheet, 4 x 3 tiles (-sheetOut <png>); Probe: opens Hub12.unity and logs the anchors
// the dogs use (bakery, pet shop window, walkers, the run) as WT_DOGS125_PROBE lines. Neither changes any asset.
//   -executeMethod Dogs125Shot.Sheet -sheetOut D:/.../125_dogs_sheet.png
//   -executeMethod Dogs125Shot.Probe
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using WorldTour.World.Art12;
using WorldTour.World.Characters12;
using WorldTour.World.Dogs125;

public static class Dogs125Shot
{
    static string Arg(string name)
    {
        string[] a = System.Environment.GetCommandLineArgs();
        for (int i = 0; i < a.Length - 1; i++) if (a[i] == name) return a[i + 1];
        return null;
    }

    static Material CharMat()
    {
        foreach (string g in AssetDatabase.FindAssets("Char12 t:Material"))
        {
            string p = AssetDatabase.GUIDToAssetPath(g);
            if (Path.GetFileName(p) == "Char12.mat") return AssetDatabase.LoadAssetAtPath<Material>(p);
        }
        return null;
    }

    public static void Sheet()
    {
        string outPath = Arg("-sheetOut") ?? "dogs_sheet.png";
        string only = Arg("-only");
        try
        {
            Material mat = CharMat();
            if (mat == null) { Debug.LogError("WT_DOGS125_SHEET no Char12.mat"); EditorApplication.Exit(2); return; }
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var lightGo = new GameObject("Sun");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional; light.intensity = 1.5f; light.color = new Color(1f, 0.96f, 0.9f); light.shadows = LightShadows.Soft;
            lightGo.transform.rotation = Quaternion.Euler(48f, -35f, 0f);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.62f, 0.64f, 0.7f);
            var camGo = new GameObject("Cam");
            Camera cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.78f, 0.87f, 0.94f);
            cam.fieldOfView = 28f; cam.nearClipPlane = 0.05f; cam.farClipPlane = 80f;
            int tw = 320, th = 240, cols = 4, rows = 3;
            var sheet = new Texture2D(tw * cols, th * rows, TextureFormat.RGB24, false);
            Color bg = new Color(0.78f, 0.87f, 0.94f);
            var fill = new Color[tw * cols * th * rows];
            for (int i = 0; i < fill.Length; i++) fill[i] = bg;
            sheet.SetPixels(fill);
            var b = new Build12(7000, 36000);
            var rt = new RenderTexture(tw * 2, th * 2, 24, RenderTextureFormat.ARGB32);   // rendered twice as large, then halved: smoother edges
            cam.targetTexture = rt;
            var tex = new Texture2D(tw * 2, th * 2, TextureFormat.RGB24, false);
            int n = 0;
            var ground = new GameObject("Ground");
            var gb = new Build12(2048, 9000);
            var ring = new List<Ring>();
            Kit12.Ellipsoid(ring, Vector3.zero, Vector3.up, Vector3.right, 0.01f, 1.4f, 1.4f, Mat12.Gloss(new Color(0.55f, 0.72f, 0.45f), 0.1f), 6);
            Kit12.Sweep(gb, ring, 32);
            var gm = new Mesh(); gb.ToStaticMesh(gm);
            ground.AddComponent<MeshFilter>().sharedMesh = gm;
            Material litMat = new Material(Shader.Find("Universal Render Pipeline/Lit")); litMat.color = new Color(0.55f, 0.72f, 0.45f);
            ground.AddComponent<MeshRenderer>().sharedMaterial = litMat;
            bool useLit = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-lit") >= 0;
            // the sheet uses the characters' editor-still shader (vertex colours, key light, rim): Char12.mat itself draws nothing in a batch-mode camera render (-char tries it)
            Shader still = Shader.Find("Hidden/WorldTour/Char12Still");
            bool useChar = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-char") >= 0;
            Material dogMat = useLit || still == null ? new Material(Shader.Find("Universal Render Pipeline/Lit")) : useChar ? mat : new Material(still);
            var all = Dogs125Looks.All;
            for (int i = 0; i < all.Count; i++)
            {
                DogLook l = all[i];
                if (!string.IsNullOrEmpty(only) && l.Id != only) continue;
                Dog125Model m = Dogs125Mesh.Build(b, l);
                var go = new GameObject("Dog_" + l.Id);
                Transform[] bones; SkinnedMeshRenderer smr;
                Dogs125Rig.Populate(go, m, dogMat, out bones, out smr);
                go.transform.position = new Vector3(0f, 0.02f, 0f);
                go.transform.rotation = Quaternion.Euler(0f, 90f + 25f, 0f);
                // the camera: three-quarter view, the dog filling the tile
                float need = Mathf.Max(l.H * 1.5f + 0.12f, (m.Length + l.H * 0.9f) / (320f / 240f) * 1.05f) * 1.22f;
                float dist = need / (2f * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad)) + m.Length * 0.4f;
                Vector3 target = new Vector3(0f, l.H * 0.46f, 0f);
                cam.transform.position = target + new Vector3(0f, l.H * 0.15f, -dist);
                cam.transform.rotation = Quaternion.LookRotation(target - cam.transform.position, Vector3.up);
                ground.transform.localScale = Vector3.one * Mathf.Max(0.5f, m.Length * 0.9f + 0.4f);
                cam.Render();
                Debug.Log("WT_DOGS125_SHEET diag " + l.Id + " smrBounds=" + smr.bounds + " groundBounds=" + ground.GetComponent<MeshRenderer>().bounds + " cam=" + cam.transform.position.ToString("0.00") + " lit=" + useLit + " mat=" + (mat != null ? mat.shader.name : "null"));
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, tw * 2, th * 2), 0, 0, false);
                tex.Apply();
                { int non = 0; Color[] px = tex.GetPixels(); for (int q = 0; q < px.Length; q += 7) if (Mathf.Abs(px[q].r - bg.r) + Mathf.Abs(px[q].g - bg.g) + Mathf.Abs(px[q].b - bg.b) > 0.05f) non++; Debug.Log("WT_DOGS125_SHEET diag nonbg=" + non); }
                RenderTexture.active = null;
                int col = n % cols, row = rows - 1 - n / cols;   // top row first
                for (int y = 0; y < th; y++)
                    for (int x = 0; x < tw; x++)
                    {
                        Color c = (tex.GetPixel(x * 2, y * 2) + tex.GetPixel(x * 2 + 1, y * 2) + tex.GetPixel(x * 2, y * 2 + 1) + tex.GetPixel(x * 2 + 1, y * 2 + 1)) * 0.25f;
                        sheet.SetPixel(col * tw + x, row * th + y, c);
                    }
                Debug.Log("WT_DOGS125_SHEET look=" + l.Id + " verts=" + m.Vertices + " meshKB=" + (m.Vertices * (12 + 12 + 4 + 8 + 16 + 16 + 12) / 1024) + " height=" + l.H);
                Object.DestroyImmediate(go);
                n++;
            }
            sheet.Apply();
            File.WriteAllBytes(outPath, sheet.EncodeToPNG());
            Debug.Log("WT_DOGS125_SHEET wrote " + outPath + " tiles=" + n);
            EditorApplication.Exit(0);
        }
        catch (System.Exception e) { Debug.LogError("WT_DOGS125_SHEET failed: " + e); EditorApplication.Exit(1); }
    }

    static string B(Bounds b) { return b.center.ToString("0.00") + " size " + b.size.ToString("0.00") + " min " + b.min.ToString("0.00") + " max " + b.max.ToString("0.00"); }

    public static void Probe()
    {
        try
        {
            EditorSceneManager.OpenScene("Assets/World/Scenes/Hub12.unity", OpenSceneMode.Single);
            foreach (string n in new[] { "Bakery", "PetShop", "PetShop_glass_window", "PetShop_glass_window_b", "Bakery_glass_window", "Bike" })
            {
                GameObject g = GameObject.Find(n);
                if (g == null) { Debug.Log("WT_DOGS125_PROBE " + n + " missing"); continue; }
                Bounds bb = new Bounds(); bool any = false;
                foreach (Renderer r in g.GetComponentsInChildren<Renderer>(true)) { if (!any) { bb = r.bounds; any = true; } else bb.Encapsulate(r.bounds); }
                Debug.Log("WT_DOGS125_PROBE " + n + " children=" + g.transform.childCount + " " + (any ? B(bb) : "no renderers"));
            }
            foreach (Town12Walker w in Object.FindObjectsByType<Town12Walker>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                float zmin = 1e9f, zmax = -1e9f, xmin = 1e9f, xmax = -1e9f;
                foreach (Vector3 p in w.path) { zmin = Mathf.Min(zmin, p.z); zmax = Mathf.Max(zmax, p.z); xmin = Mathf.Min(xmin, p.x); xmax = Mathf.Max(xmax, p.x); }
                var body = w.GetComponentInChildren<Char12Body>(true);
                Debug.Log("WT_DOGS125_PROBE walker " + w.name + " pts=" + w.path.Length + " loop=" + w.loop + " speed=" + w.speed + " x=" + xmin.ToString("0.0") + ".." + xmax.ToString("0.0") + " z=" + zmin.ToString("0.0") + ".." + zmax.ToString("0.0")
                    + " pose=" + (w.GetComponent<Town12Pose>() != null ? w.GetComponent<Town12Pose>().mode.ToString() : "-") + " body=" + (body != null ? body.kind.ToString() : "-"));
            }
            foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (t.name.StartsWith("RunDog") || t.name == "Hub12Walk") Debug.Log("WT_DOGS125_PROBE " + t.name + " at " + t.position.ToString("0.00"));
            EditorApplication.Exit(0);
        }
        catch (System.Exception e) { Debug.LogError("WT_DOGS125_PROBE failed: " + e); EditorApplication.Exit(1); }
    }
}
