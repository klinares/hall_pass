// Phase 12 (CAM12FIX): measures, once per scene, where a wall stands at the height of the play camera's lens, and keeps the result in the Cam12 set (Cam12Live.asset,
// which only a build with -cam12 on carries). The places' walls are merged into big meshes and the web build has no physics, so the camera cannot test them at run
// time; FollowCamera shortens its distance to her along the line to the lens until the line stays out of the flagged cells (see FollowCamera "the lens stays out of
// solid walls"). Also makes the transparent twins of the wardrobe trunk and rack (Cam12Set.trunkBank) so they fade like the town's props.
//
//   Unity.exe -batchmode -nographics -projectPath world_tour_unity -buildTarget WebGL -executeMethod Cam12ClearBuilder.BuildAll [-clearOnly Place_Club12]
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using WorldTour.World;

public static class Cam12ClearBuilder
{
    static readonly string[] Scenes =
    {
        "Hub12", "Place_Coffee12", "Place_Records12", "Place_Rec12", "Place_Rooftop12", "Place_Club12", "Place_Theater12", "Place_Festival12", "Place_Arena12", "Street125_coffee", "Street125_records", "Street125_rec", "Street125_rooftop", "Street125_club", "Street125_theater", "Street125_festival", "Street125_arena",
        "Interior12_Boutique", "Interior12_Furniture", "Interior12_Music", "Interior12_Pets", "Home",
    };
    const string Dir = "Assets/World/Scenes/";
    const float Cell = 0.5f, SphereR = 0.2f, YLens = 2.5f;

    static string Arg(string n) { var a = Environment.GetCommandLineArgs(); for (int i = 0; i < a.Length - 1; i++) if (a[i] == n) return a[i + 1]; return null; }

    [MenuItem("World Tour/Cam12: measure lens walls and wardrobe fade twins")]
    public static void BuildAll()
    {
        string only = Arg("-clearOnly");
        var set = Cam12LiveBuild.Ensure();
        var keep = set.grids;
        var grids = new List<Cam12Set.ClearGrid>();
        var log = new StringBuilder();
        foreach (string name in Scenes)
        {
            if (!string.IsNullOrEmpty(only) && name != only && !only.Split(',').Contains(name)) { var old = keep.FirstOrDefault(x => x != null && x.scene == name); if (old != null) grids.Add(old); continue; }
            var g = Measure(name, log);
            if (g != null) grids.Add(g);
        }
        FadeBank bank = (string.IsNullOrEmpty(only) || only == "all") ? BuildTrunkBank() : null;
        set = Cam12LiveBuild.Ensure();   // the scenes opened above unloaded the first copy
        set.grids = grids.ToArray();
        if (string.IsNullOrEmpty(only) || only == "all") set.trunkBank = AssetDatabase.LoadAssetAtPath<FadeBank>("Assets/World/Art12/Cam12/TrunkFadeBank.asset");
        EditorUtility.SetDirty(set);
        AssetDatabase.SaveAssets();
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        File.WriteAllText("D:/repos/scratchbuild/cam12fix/logs/clearbuilder.txt", log.ToString());
        Debug.Log("WT_CAM12CLEAR grids=" + set.grids.Length + " trunkBank=" + (set.trunkBank != null ? set.trunkBank.twins.Length : -1));
        if (Application.isBatchMode) EditorApplication.Exit(0);
    }

    static bool Dynamic(Renderer r)
    {
        string root = r.transform.root.name;
        if (root == "Player" || root == "Riff" || root.StartsWith("Crew") || root.StartsWith("Fade") && false) return true;
        for (Transform t = r.transform; t != null; t = t.parent) if (t.name.StartsWith("Fan_crowd") || t.name == "Queue" && false) return true;
        if (r.name.StartsWith("Text_") || r.name.StartsWith("String")) return true;
        return false;
    }

    static Cam12Set.ClearGrid Measure(string name, StringBuilder log)
    {
        var scene = EditorSceneManager.OpenScene(Dir + name + ".unity", OpenSceneMode.Single);
        var follow = UnityEngine.Object.FindFirstObjectByType<FollowCamera>(FindObjectsInactive.Include);
        var player = UnityEngine.Object.FindFirstObjectByType<PlayerController>(FindObjectsInactive.Include);
        var added = new List<GameObject>();
        float minX = 1e9f, maxX = -1e9f, minZ = 1e9f, maxZ = -1e9f;
        int solidR = 0, skipped = 0;
        foreach (var r in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            if (!r.enabled || r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly) continue;
            Bounds b = r.bounds;
            if (b.max.y < 2.0f || Dynamic(r)) { skipped++; continue; }
            if (follow != null && follow.CanFade(r, b)) { skipped++; continue; }   // fades itself: never a wall for the lens
            if (r.sharedMaterials.Length > 0 && r.sharedMaterials.All(m => m != null && m.renderQueue >= 3000)) { skipped++; continue; }   // glow decals, glass
            var mf = r.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) continue;
            if (r.GetComponent<Collider>() != null) continue;
            var mc = r.gameObject.AddComponent<MeshCollider>();
            mc.sharedMesh = mf.sharedMesh;
            added.Add(r.gameObject); solidR++;
        }
        float half = player != null ? player.bounds : 30f;
        if (name == "Hub12") half = Mathf.Max(half, 120f);
        half += 10f;
        // the ground the lens can reach: the walk square plus the lens' offset (10 m)
        minX = -half; maxX = half; minZ = -half; maxZ = half;
        Physics.SyncTransforms();
        bool oldBack = Physics.queriesHitBackfaces;
        Physics.queriesHitBackfaces = true;
        int w = Mathf.CeilToInt((maxX - minX) / Cell), h = Mathf.CeilToInt((maxZ - minZ) / Cell);
        var grid = new Cam12Set.ClearGrid { scene = name, x0 = minX, z0 = minZ, cell = Cell, w = w, h = h, bits = new byte[(w * h + 7) / 8] };
        int flagged = 0;
        var rows = new StringBuilder();
        for (int j = 0; j < h; j++)
        {
            for (int i = 0; i < w; i++)
            {
                float x = minX + (i + 0.5f) * Cell, z = minZ + (j + 0.5f) * Cell;
                bool solid = Physics.CheckSphere(new Vector3(x, YLens, z), SphereR);   // anything at lens height (a wall, a pillar, an awning edge): the lens keeps about 0.4 m from it (r 0.2 plus half a cell)
                if (!solid)
                {
                    // inside a closed solid (a thick wall, a building): the closest surface in at least three of the four horizontal directions is seen from behind
                    // (an open shell, an awning or a roof sheet is not counted: its faces are seen from the front)
                    int back = 0;
                    Vector3 o = new Vector3(x, YLens, z);
                    for (int d = 0; d < 4; d++)
                    {
                        Vector3 dir = d == 0 ? Vector3.right : d == 1 ? Vector3.left : d == 2 ? Vector3.forward : Vector3.back;
                        if (Physics.Raycast(o, dir, out RaycastHit hit, 40f) && Vector3.Dot(hit.normal, dir) > 0f) back++;
                    }
                    solid = back >= 3;
                }
                if (solid) { int k = i + j * w; grid.bits[k >> 3] |= (byte)(1 << (k & 7)); flagged++; }
            }
        }
        Physics.queriesHitBackfaces = oldBack;
        // an ASCII map, 1 m per character, north up (z grows upward), for the build log
        int step = 2;
        for (int j = h - step; j >= 0; j -= step)
        {
            for (int i = 0; i < w; i += step)
            {
                bool any = false;
                for (int dj = 0; dj < step; dj++) for (int di = 0; di < step; di++) { int k = (i + di) + (j + dj) * w; if ((grid.bits[k >> 3] & (1 << (k & 7))) != 0) any = true; }
                rows.Append(any ? '#' : '.');
            }
            rows.AppendLine();
        }
        log.AppendLine("== " + name + " cells=" + w + "x" + h + " x0=" + minX + " z0=" + minZ + " flagged=" + flagged + " colliders=" + solidR + " skipped=" + skipped);
        log.Append(rows);
        foreach (var go in added) UnityEngine.Object.DestroyImmediate(go.GetComponent<MeshCollider>());
        Debug.Log("WT_CAM12CLEAR scene=" + name + " cells=" + w + "x" + h + " flagged=" + flagged + " colliders=" + solidR);
        return grid;
    }

    static FadeBank BuildTrunkBank()
    {
        var mats = new List<Material>();
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/World/Art12/Pola12/Trunk12.prefab");
        if (prefab != null) foreach (var r in prefab.GetComponentsInChildren<Renderer>(true)) mats.AddRange(r.sharedMaterials);
        // the hub trunks (Hub12Wardrobe templates, Town12 t12_ palette) fade through the hub scene's own bank: only the Pola12 trunk lives here, so the preloaded set stays small
        var skipped = new List<string>();
        var bank = FadeBankBuilder.BuildBank(mats.Where(m => m != null).Distinct(), "Assets/World/Art12/Cam12/TrunkFade", "Assets/World/Art12/Cam12/TrunkFadeBank.asset", skipped);
        Debug.Log("WT_CAM12CLEAR trunk materials=" + mats.Distinct().Count() + " twins=" + bank.twins.Length + " skipped=" + string.Join(",", skipped));
        return bank;
    }
}
