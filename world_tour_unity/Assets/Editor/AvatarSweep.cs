// Phase 11A (catalogue sweep), editor half: every hair style, hat, glasses, bag, top, bottom, shoes, face and guitar on the real Star prefab, one at a time,
// in two colors and (tops and bottoms) one pattern, rendered from the front and three-quarter (bags from the back three-quarter, hair also from the back),
// plus every hair style under every hat. Each wear is judged by AvatarSweepCheck (the same checks the browser suite runs in the WebGL build). Writes one PNG
// per cell and editor.json to the output folder (default D:/repos/sweepcells/editor, or env SWEEP_OUT); the contact sheets are put together from them by
// Tests/Web/sweep_sheets.py. Nothing in the project is changed.
//
//   Unity.exe -batchmode -projectPath world_tour_unity -executeMethod AvatarSweep.Run -logFile -        (not -nographics: it renders)
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using WorldTour.Core.Meta;
using WorldTour.World.Wardrobe;

public static class AvatarSweep
{
    const string StarPath = "Assets/World/Prefabs/Star.prefab";
    const int CellW = 200, CellH = 240;

    /// <summary>The colors and patterns each item is swept in: (color, pattern).</summary>
    public static int[][] Variants(string slot)
    {
        switch (slot)
        {
            case AvatarCatalogue.Hair: return new[] { new[] { AvatarCatalogue.Chestnut, 0 }, new[] { 7, 0 }, new[] { AvatarCatalogue.Black, 0 } };
            case AvatarCatalogue.Top: case AvatarCatalogue.Bottom: return new[] { new[] { 4, 0 }, new[] { 13, 0 }, new[] { 13, 2 } };
            case AvatarCatalogue.Face: return new[] { new[] { 0, 0 } };
        }
        return new[] { new[] { 4, 0 }, new[] { 13, 0 }, new[] { AvatarCatalogue.Black, 0 } };
    }

    static string Out { get { string o = System.Environment.GetEnvironmentVariable("SWEEP_OUT"); return string.IsNullOrEmpty(o) ? "D:/repos/sweepcells/editor" : o; } }

    [MenuItem("World Tour/Avatar catalogue sweep (11A)")]
    public static void Run()
    {
        int faults = 0;
        try { faults = Sweep(); }
        catch (System.Exception e) { Debug.LogError("AvatarSweep: " + e); faults = -1; }
        if (Application.isBatchMode) EditorApplication.Exit(faults == 0 ? 0 : 3);
    }

    /// <summary>The 11B fronts (SWEEP's FaceDecal fix in SubjectFrontBuilder) and then the sweep, in one Unity run.</summary>
    public static void RunWithFronts()
    {
        try { SubjectFrontBuilder.Build(); } catch (System.Exception e) { Debug.LogError("AvatarSweep: fronts failed " + e); }
        Run();
    }

    static string Esc(string s) { return s.Replace("\\", "\\\\").Replace("\"", "\\\""); }

    static int Sweep()
    {
        string root = Out;
        Directory.CreateDirectory(root);
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var lg = new GameObject("Sun").AddComponent<Light>();
        lg.type = LightType.Directional; lg.intensity = 1.25f; lg.color = new Color(1f, 0.97f, 0.92f);
        lg.transform.rotation = Quaternion.Euler(38f, 150f, 0f);
        lg.shadows = LightShadows.None;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.62f, 0.62f, 0.68f);

        var star = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(StarPath));
        star.transform.position = Vector3.zero; star.transform.rotation = Quaternion.identity;
        StarWardrobe w = StarWardrobe.On(star);
        w.Apply(AvatarLook.Default());

        var cam = new GameObject("SweepCam").AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.86f, 0.88f, 0.92f);
        cam.allowHDR = false; cam.allowMSAA = true;
        var rt = new RenderTexture(CellW, CellH, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
        cam.targetTexture = rt;
        cam.aspect = CellW / (float)CellH;
        var read = new Texture2D(CellW, CellH, TextureFormat.RGB24, false);

        var json = new StringBuilder();
        json.Append("{\"where\":\"editor\",\"items\":[");
        int nItems = 0, nFaults = 0;
        var hairParts = new Dictionary<string, int>();
        foreach (string slot in AvatarSweepCheck.Slots)
        {
            string dir = Path.Combine(root, slot);
            Directory.CreateDirectory(dir);
            List<AvatarItem> items = AvatarCatalogue.InSlot(slot);
            for (int ii = 0; ii < items.Count; ii++)
            {
                AvatarItem it = items[ii];
                int[][] vars = Variants(slot);
                for (int vi = 0; vi < vars.Length; vi++)
                {
                    AvatarLook l = AvatarLook.Default();
                    l.Set(slot, new AvatarPick(it.Id, vars[vi][0], vars[vi][1]));
                    if (slot == AvatarCatalogue.Hair) l.HairColor = vars[vi][0];
                    w.ShowGuitar(slot == AvatarCatalogue.Guitar);
                    w.Apply(l);
                    List<string> f = AvatarSweepCheck.Check(w, slot, l);
                    int parts = AvatarSweepCheck.Renderers(w, slot).Count;
                    if (slot == AvatarCatalogue.Hair && vi == 0) hairParts[it.Id] = parts;
                    var cells = new List<string>();
                    foreach (float turn in AvatarSweepCheck.Views(slot))
                    {
                        AvatarSweepCheck.Frame(cam, w, slot, turn);
                        cam.aspect = CellW / (float)CellH;
                        string file = slot + "/" + ii.ToString("00") + "_" + AvatarCatalogue.Key(it.Id) + "_v" + vi + "_t" + turn.ToString("0", CultureInfo.InvariantCulture) + ".png";
                        Shoot(cam, rt, read, Path.Combine(root, file));
                        cells.Add(file);
                    }
                    if (nItems > 0) json.Append(',');
                    json.Append("{\"slot\":\"").Append(slot).Append("\",\"id\":\"").Append(it.Id).Append("\",\"color\":").Append(vars[vi][0]).Append(",\"pattern\":").Append(vars[vi][1])
                        .Append(",\"parts\":").Append(parts).Append(",\"faults\":[");
                    for (int k = 0; k < f.Count; k++) { if (k > 0) json.Append(','); json.Append('"').Append(Esc(f[k])).Append('"'); }
                    json.Append("],\"cells\":[");
                    for (int k = 0; k < cells.Count; k++) { if (k > 0) json.Append(','); json.Append('"').Append(cells[k]).Append('"'); }
                    json.Append("]}");
                    nItems++;
                    if (f.Count > 0) { nFaults++; Debug.Log("AvatarSweep FAULT " + it.Id + " c=" + vars[vi][0] + " p=" + vars[vi][1] + ": " + AvatarSweepCheck.Join(f)); }
                }
            }
        }
        w.ShowGuitar(false);
        json.Append("],\"combos\":[");

        // every hair style under every hat
        Directory.CreateDirectory(Path.Combine(root, "hairhat"));
        int nCombo = 0, nComboFaults = 0;
        List<AvatarItem> hairs = AvatarCatalogue.InSlot(AvatarCatalogue.Hair), hats = AvatarCatalogue.InSlot(AvatarCatalogue.Hat);
        for (int hi = 0; hi < hairs.Count; hi++)
            for (int ti = 0; ti < hats.Count; ti++)
            {
                if (hats[ti].Id == "hat:none") continue;
                AvatarLook l = AvatarLook.Default();
                l.Hair = new AvatarPick(hairs[hi].Id, AvatarCatalogue.Chestnut, 0); l.HairColor = AvatarCatalogue.Chestnut;
                l.Hat = new AvatarPick(hats[ti].Id, AvatarCatalogue.Navy, 0);
                w.Apply(l);
                int n0; hairParts.TryGetValue(hairs[hi].Id, out n0);
                List<string> f = AvatarSweepCheck.Check(w, AvatarCatalogue.Hair, l);
                f.AddRange(AvatarSweepCheck.Check(w, AvatarCatalogue.Hat, l, false));
                f.AddRange(AvatarSweepCheck.HairUnderHat(w, l, n0));
                var cells = new List<string>();
                foreach (float turn in new[] { 35f })
                {
                    AvatarSweepCheck.Frame(cam, w, AvatarCatalogue.Hat, turn);
                    cam.aspect = CellW / (float)CellH;
                    string file = "hairhat/" + hi.ToString("00") + "_" + AvatarCatalogue.Key(hairs[hi].Id) + "__" + ti.ToString("00") + "_" + AvatarCatalogue.Key(hats[ti].Id) + "_t" + turn.ToString("0", CultureInfo.InvariantCulture) + ".png";
                    Shoot(cam, rt, read, Path.Combine(root, file));
                    cells.Add(file);
                }
                if (nCombo > 0) json.Append(',');
                json.Append("{\"hair\":\"").Append(hairs[hi].Id).Append("\",\"hat\":\"").Append(hats[ti].Id).Append("\",\"hairParts\":").Append(AvatarSweepCheck.Renderers(w, AvatarCatalogue.Hair).Count)
                    .Append(",\"faults\":[");
                for (int k = 0; k < f.Count; k++) { if (k > 0) json.Append(','); json.Append('"').Append(Esc(f[k])).Append('"'); }
                json.Append("],\"cells\":[\"").Append(cells[0]).Append("\"]}");
                nCombo++;
                if (f.Count > 0) { nComboFaults++; Debug.Log("AvatarSweep FAULT " + hairs[hi].Id + " + " + hats[ti].Id + ": " + AvatarSweepCheck.Join(f)); }
            }
        json.Append("]}");
        File.WriteAllText(Path.Combine(root, "editor.json"), json.ToString());
        cam.targetTexture = null;
        Object.DestroyImmediate(rt);
        Debug.Log("AvatarSweep: " + nItems + " wears (" + nFaults + " with faults), " + nCombo + " hair+hat (" + nComboFaults + " with faults) -> " + root);
        return nFaults + nComboFaults;
    }

    static void Shoot(Camera cam, RenderTexture rt, Texture2D read, string path)
    {
        cam.Render();
        RenderTexture prev = RenderTexture.active;
        RenderTexture.active = rt;
        read.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        read.Apply(false);
        RenderTexture.active = prev;
        File.WriteAllBytes(path, read.EncodeToPNG());
    }
}
