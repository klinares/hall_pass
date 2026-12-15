// Stage CAM360: measures, once per scene, how high solid things stand (a height map, 1 m cells, quarter-metre bytes) and keeps it in Cam360Live.asset, which only a build with
// -cam360 test|on carries. The web build has no colliders, so FollowCamera cannot raycast: it keeps the lens out of walls, buildings and the ground with this map (Cam360.ClearTarget).
// Things that fade for the lens (FollowCamera.CanFade), crowds, glass and glow decals are left out, as in Cam12ClearBuilder.
//
//   Unity.exe -batchmode -nographics -projectPath world_tour_unity -buildTarget WebGL -executeMethod Cam360Builder.BuildAll
//   Unity.exe ... -executeMethod Cam360Builder.Verify     (a real raycast from her head to the lens, 36 yaws x 3 zooms x 2 tilts at many standing spots)
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using WorldTour.World;

public static class Cam360Builder
{
    // CAM360D: the town, the eight venues, the four shop interiors and the home
    static readonly string[] Scenes = { "Hub12", "Place_Coffee12", "Place_Records12", "Place_Rec12", "Place_Rooftop12", "Place_Club12", "Place_Theater12", "Place_Festival12", "Place_Arena12", "Interior12_Boutique", "Interior12_Furniture", "Interior12_Music", "Interior12_Pets", "Home12",
        "Street125_coffee", "Street125_records", "Street125_rec", "Street125_rooftop", "Street125_club", "Street125_theater", "Street125_festival", "Street125_arena" };   // CAM360E: the eight venue streets
    /// <summary>CAM360E: -cam360only a,b limits a run to those scenes (and BuildAll then only replaces their maps); Steam15 (Brasswick) is only ever checked here, its map is made at run time.</summary>
    static string[] Only() { var ca = Environment.GetCommandLineArgs(); string a = null; for (int i = 0; i < ca.Length - 1; i++) if (ca[i] == "-cam360only") a = ca[i + 1]; return string.IsNullOrEmpty(a) ? null : a.Split(','); }
    static IEnumerable<string> Pick(IEnumerable<string> all) { var o = Only(); return o == null ? all : all.Where(n => o.Contains(n)); }
    static bool IsHub(string n) { return n == "Hub12"; }
    static bool IsRoom(string n) { return n.StartsWith("Interior") || n.StartsWith("Home"); }
    /// <summary>The widest the lens may stand from her in a place (metres). The town keeps the tier's own (26 m Standard, 16 m Lite); a venue is smaller and a room much smaller.</summary>
    static float MaxRadiusFor(string n)
    {
        if (IsHub(n)) return 0f;
        if (IsRoom(n)) return 8.5f;
        switch (n) { case "Place_Theater12": return 14f; case "Place_Rooftop12": return 16f; case "Place_Club12": return 18f; default: return 22f; }
    }
    static QueryTriggerInteraction Qt = QueryTriggerInteraction.UseGlobal;   // the town counts trigger colliders as before; the other places ignore them (stage and door zones)
    const string Dir = "Assets/World/Scenes/";
    const float Cell = 1f;
    const string LogDir = "D:/repos/scratchbuild/cam360/logs/";

    static bool Dynamic(Renderer r)
    {
        string root = r.transform.root.name;
        if (root == "Player" || root == "Riff" || root.StartsWith("Crew")) return true;
        for (Transform t = r.transform; t != null; t = t.parent) if (t.name.StartsWith("Fan_crowd")) return true;
        if (r.name.StartsWith("Text_") || r.name.StartsWith("String")) return true;
        return false;
    }

    /// <summary>Opens the scene and puts a mesh collider on every renderer that counts as solid for the lens. Returns the colliders' owners (to clean up) and the follow and player.</summary>
    static List<GameObject> Solidify(string name, out FollowCamera follow, out PlayerController player, out int skipped)
    {
        EditorSceneManager.OpenScene(Dir + name + ".unity", OpenSceneMode.Single);
        follow = UnityEngine.Object.FindFirstObjectByType<FollowCamera>(FindObjectsInactive.Include);
        player = UnityEngine.Object.FindFirstObjectByType<PlayerController>(FindObjectsInactive.Include);
        var added = new List<GameObject>();
        skipped = 0;
        Qt = IsHub(name) ? QueryTriggerInteraction.UseGlobal : QueryTriggerInteraction.Ignore;
        if (!IsHub(name))
            foreach (var c in UnityEngine.Object.FindObjectsByType<Collider>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (c.isTrigger || c.transform.root.name == "Player" || c.transform.root.name == "Riff" || c.transform.root.name.StartsWith("Crew")) c.enabled = false;   // she, the crew and the zones are not walls
        foreach (var r in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            if (!r.enabled || r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly) continue;
            if (Dynamic(r)) { skipped++; continue; }
            if (follow != null && follow.CanFade(r, r.bounds)) { skipped++; continue; }
            if (r.sharedMaterials.Length > 0 && r.sharedMaterials.All(m => m != null && m.renderQueue >= 3000)) { skipped++; continue; }
            var mf = r.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) continue;
            if (r.GetComponent<Collider>() != null) continue;
            var mc = r.gameObject.AddComponent<MeshCollider>();
            mc.sharedMesh = mf.sharedMesh;
            added.Add(r.gameObject);
        }
        Physics.SyncTransforms();
        return added;
    }

    /// <summary>CAM360B: where the dressing goes (Cam360Dress). Chimneys on the south row's houses that have none (nothing sticks up out of the roof), lantern heads on the string-light posts.</summary>
    static Cam360Set.Dress MeasureDress(string name, StringBuilder log)
    {
        if (name != "Hub12") return null;
        EditorSceneManager.OpenScene(Dir + name + ".unity", OpenSceneMode.Single);
        var d = new Cam360Set.Dress { scene = name };
        var ch = new List<Vector4>(); var hd = new List<Vector3>(); int n = 0, has = 0;
        foreach (var r in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var mf = r.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null) continue;
            if (r.name.StartsWith("Fade12_Post_"))
            {
                Bounds b = r.bounds; hd.Add(new Vector3(b.center.x, b.max.y, b.center.z));
            }
            else if (r.name.StartsWith("Fade12_House_South_"))
            {
                Bounds b = r.bounds; var vs = mf.sharedMesh.vertices; var m = mf.transform.localToWorldMatrix; Bounds top = new Bounds(); bool any = false;
                foreach (var v0 in vs) { Vector3 w = m.MultiplyPoint3x4(v0); if (w.y > b.max.y - 0.4f) { if (!any) { top = new Bounds(w, Vector3.zero); any = true; } else top.Encapsulate(w); } }
                n++;
                if (any && top.size.x < b.size.x * 0.35f && top.size.z < b.size.z * 0.35f) { has++; log.AppendLine("DRESS house " + r.name + " has a chimney already (top " + top.size.ToString("0.0") + ")"); continue; }
                float sign = (n % 2 == 0) ? 1f : -1f;
                ch.Add(new Vector4(b.center.x + sign * b.size.x * 0.22f, b.max.y - 1.7f, b.center.z, 0f));
                log.AppendLine("DRESS chimney on " + r.name + " at " + ch[ch.Count - 1]);
            }
        }
        d.chimneys = ch.ToArray(); d.heads = hd.ToArray();
        log.AppendLine("DRESS houses=" + n + " withChimney=" + has + " new chimneys=" + ch.Count + " heads=" + hd.Count);
        return d;
    }

    [MenuItem("World Tour/Cam360: measure the height maps")]
    public static void BuildAll() { try { BuildAllInner(); } catch (Exception e) { Debug.LogError("WT_CAM360BUILD failed: " + e); } finally { EditorApplication.Exit(0); } }
    static void BuildAllInner()
    {
        Directory.CreateDirectory(LogDir);
        var log = new StringBuilder();
        var grids = new List<Cam360Set.VoxelGrid>();
        foreach (string name in Pick(Scenes))
        {
            var g = Measure(name, log);
            if (g != null) grids.Add(g);
        }
        var dress = new List<Cam360Set.Dress>();
        foreach (string name in Pick(Scenes)) { var d = MeasureDress(name, log); if (d != null) dress.Add(d); }
        var set = Cam360LiveBuild.Ensure();   // after the last scene change (it unloads unused assets)
        if (Only() == null) { set.grids = grids.ToArray(); set.dress = dress.ToArray(); }
        else
        {
            var keep = set.grids.Where(x => x != null && !grids.Any(y => y.scene == x.scene)).ToList(); keep.AddRange(grids); set.grids = keep.ToArray();
            var keepD = set.dress.Where(x => x != null && !dress.Any(y => y.scene == x.scene)).ToList(); keepD.AddRange(dress); set.dress = keepD.ToArray();
        }
        EditorUtility.SetDirty(set);
        AssetDatabase.SaveAssets();
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        File.WriteAllText(LogDir + "heightmap.txt", log.ToString());
        Debug.Log("WT_CAM360BUILD grids=" + set.grids.Length);
        if (Application.isBatchMode) EditorApplication.Exit(0);
    }

    /// <summary>CAM360D: the box the lens stays in (a place with walls or an edge): what is drawn near her, pulled in 0.6 m; in a room also a ceiling. Big ground planes and distant backdrops are left out.</summary>
    static void Limit(string name, Cam360Set.VoxelGrid grid, PlayerController player, float maxR, float half, StringBuilder log)
    {
        float reach = (player != null ? player.bounds : 30f) + maxR + 8f;
        Bounds all = new Bounds(); bool first = true; int n = 0;
        foreach (var r in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            if (!r.enabled || Dynamic(r)) continue;
            Bounds b = r.bounds;
            if (b.size.x > 60f || b.size.z > 60f) continue;
            if (Mathf.Abs(b.center.x) > reach || Mathf.Abs(b.center.z) > reach) continue;
            if (first) { all = b; first = false; } else all.Encapsulate(b);
            n++;
        }
        if (first) { log.AppendLine("LIMIT " + name + " none (nothing drawn near her)"); return; }
        float g0x = grid.x0, g1x = grid.x0 + grid.w * grid.cell, g0z = grid.z0, g1z = grid.z0 + grid.h * grid.cell;
        grid.hasLimit = true;
        grid.limitXZ = new Vector4(Mathf.Max(all.min.x + 0.6f, g0x + 0.5f), Mathf.Min(all.max.x - 0.6f, g1x - 0.5f), Mathf.Max(all.min.z + 0.6f, g0z + 0.5f), Mathf.Min(all.max.z - 0.6f, g1z - 0.5f));
        grid.limitY = IsRoom(name) ? all.max.y - 0.4f : 99f;
        log.AppendLine("LIMIT " + name + " renderers=" + n + " drawn=" + all.min.ToString("0.0") + ".." + all.max.ToString("0.0") + " -> x " + grid.limitXZ.x.ToString("0.0") + ".." + grid.limitXZ.y.ToString("0.0") + " z " + grid.limitXZ.z.ToString("0.0") + ".." + grid.limitXZ.w.ToString("0.0") + " y<" + grid.limitY.ToString("0.0") + " maxRadius=" + maxR);
    }

    static int PopCount(uint v) { int n = 0; while (v != 0) { n += (int)(v & 1u); v >>= 1; } return n; }

    static Cam360Set.VoxelGrid Measure(string name, StringBuilder log)
    {
        var added = Solidify(name, out var follow, out var player, out int skipped);
        float half = player != null ? player.bounds : 30f;
        float maxR = MaxRadiusFor(name);
        if (IsHub(name)) half = Mathf.Max(half, 120f) + 36f;   // the lens can stand 32 m out
        else half += maxR + 4f;
        int w = Mathf.CeilToInt(2f * half / Cell), h = w;
        float x0 = -half, z0 = -half;
        var grid = new Cam360Set.VoxelGrid { scene = name, x0 = x0, z0 = z0, cell = Cell, w = w, h = h, occ = new uint[w * h], maxRadius = maxR };
        if (!IsHub(name)) Limit(name, grid, player, maxR, half, log);
        int cols = 0, high = 0;
        var half3 = new Vector3(0.5f * Cell, 0.48f, 0.5f * Cell);
        for (int j = 0; j < h; j++)
            for (int i = 0; i < w; i++)
            {
                float cx = x0 + (i + 0.5f) * Cell, cz = z0 + (j + 0.5f) * Cell;
                // a quick look at the whole column first: open street is most of the map
                if (!Physics.CheckBox(new Vector3(cx, Cam360Set.VoxelGrid.Base + Cam360Set.VoxelGrid.Layers * 0.5f, cz), new Vector3(0.5f * Cell, Cam360Set.VoxelGrid.Layers * 0.5f + 0.05f, 0.5f * Cell), Quaternion.identity, ~0, Qt)) continue;
                uint bits = 0;
                for (int k = 0; k < Cam360Set.VoxelGrid.Layers; k++)
                    if (Physics.CheckBox(new Vector3(cx, Cam360Set.VoxelGrid.Base + k + 0.5f, cz), half3, Quaternion.identity, ~0, Qt)) bits |= 1u << k;
                grid.occ[i + j * w] = bits;
                if (bits != 0) cols++;
                if ((bits & ~3u) != 0) high++;
            }
        // thin props (a lamp post, a trunk, a bollard) are merged into the same big meshes as the buildings and do not fade, but they are not walls: a voxel stays only when a
        // voxel beside it in the same layer is set too (a wall, a building, a crown, a fence is a row; a post is one voxel)
        var src = (uint[])grid.occ.Clone();
        long thinVox = 0, keptVox = 0;
        for (int j = 0; j < h; j++)
            for (int i = 0; i < w; i++)
            {
                uint m = src[i + j * w];
                if (m == 0) continue;
                uint nb = 0;
                for (int dj = -1; dj <= 1; dj++) for (int di = -1; di <= 1; di++)
                {
                    if (di == 0 && dj == 0) continue;
                    int ii = i + di, jj = j + dj;
                    if (ii >= 0 && jj >= 0 && ii < w && jj < h) nb |= src[ii + jj * w];
                }
                uint keep = m & (nb | (nb >> 1) | (nb << 1));   // CAM360C: also kept when a voxel beside it in the layer above or below is set (the lip of a crown), a post stays thin
                grid.occ[i + j * w] = keep;
                thinVox += PopCount(m & ~keep); keptVox += PopCount(keep);
            }
        cols = 0; high = 0;
        for (int q = 0; q < grid.occ.Length; q++) { if (grid.occ[q] != 0) cols++; if ((grid.occ[q] & ~3u) != 0) high++; }
        // an ASCII map, 4 m per character, north up: '#' = something solid above 3 m, '+' = solid only between 1 and 3 m, '.' = nothing
        int step = 4;
        var rows = new StringBuilder();
        for (int j = h - step; j >= 0; j -= step)
        {
            for (int i = 0; i < w; i += step)
            {
                uint m = 0;
                for (int dj = 0; dj < step; dj++) for (int di = 0; di < step; di++) if (i + di < w && j + dj < h) m |= grid.occ[(i + di) + (j + dj) * w];
                rows.Append((m & ~3u) != 0 ? '#' : m != 0 ? '+' : '.');
            }
            rows.AppendLine();
        }
        log.AppendLine("thin voxels removed=" + thinVox + " kept=" + keptVox);
        log.AppendLine("== " + name + " cells=" + w + "x" + h + " x0=" + x0 + " z0=" + z0 + " columns=" + cols + " tall=" + high + " colliders=" + added.Count + " skipped=" + skipped);
        log.Append(rows);
        foreach (var go in added) UnityEngine.Object.DestroyImmediate(go.GetComponent<MeshCollider>());
        Debug.Log("WT_CAM360BUILD scene=" + name + " cells=" + w + "x" + h + " columns=" + cols + " tall=" + high + " colliders=" + added.Count);
        return grid;
    }

    /// <summary>A real check of the lens: at many standing spots (some right against walls), for 36 yaws x 3 zooms x 2 tilts, the lens position FollowCamera would settle on (Cam360.Apply, then ClearTarget) must have a free line from her head and no collider within 0.25 m.</summary>
    public static void Verify() { try { VerifyInner(); } catch (Exception e) { Debug.LogError("WT_CAM360VERIFY failed: " + e); } finally { EditorApplication.Exit(0); } }
    static void VerifyInner()
    {
        Directory.CreateDirectory(LogDir);
        var log = new StringBuilder();
        var set = AssetDatabase.LoadAssetAtPath<Cam360Set>(BuildWeb.Cam360SetPath);
        if (set == null || set.grids.Length == 0) { Debug.Log("WT_CAM360VERIFY no set"); if (Application.isBatchMode) EditorApplication.Exit(1); return; }
        int bad = 0, n = 0, spots = 0, hemmed = 0;
        var hemBy = new int[9];
        float worstSphere = 99f;
        foreach (string name in Pick(Scenes.Concat(new[] { Cam360Runtime.Brasswick })))
        {
            var added = Solidify(name, out var follow, out var player, out int skipped);
            var grid = set.GridFor(name);
            var tmp = ScriptableObject.CreateInstance<Cam360Set>();   // after the scene opened: opening it unloads unsaved objects
            tmp.hideFlags = HideFlags.HideAndDontSave; tmp.mode = "on"; tmp.grids = set.grids;
            Cam360.Use(tmp);
            Cam360.SettingMode = 1;   // the card's switch counts as on for this check
            if (!Cam360.Begin(name)) { Debug.Log("WT_CAM360VERIFY begin failed " + name); continue; }
            if (grid == null) grid = Cam360.CurrentGrid;   // Brasswick: the map the game makes when she walks in
            var p12 = Cam12.For(name);
            Vector3 raw = Cam12.Scale(follow.offset, p12, 0f);   // the live build runs Cam12 on
            var cam = follow.GetComponent<Camera>();
            float fov = Cam12.FovOverride > 1f ? Cam12.FovOverride : (cam != null ? cam.fieldOfView : 45f);
            Cam360.SetBase(raw.magnitude, fov);
            float half = (player != null ? player.bounds : 30f);
            var rnd = new System.Random(360);
            var spotsList = new List<Vector3>();
            if (player != null) spotsList.Add(new Vector3(player.transform.position.x, 0f, player.transform.position.z));
            int wantSpots = IsHub(name) ? 90 : 30;
            for (int tries = 0; tries < 4000 && spotsList.Count < wantSpots; tries++)
            {
                float x = (float)(rnd.NextDouble() * 2 - 1) * half, z = (float)(rnd.NextDouble() * 2 - 1) * half;
                // free standing spot: no solid thing taller than 0.5 m on her cell or within 0.4 m; every other spot close to a wall (the worst case)
                bool nearWall = Physics.CheckSphere(new Vector3(x, 1.0f, z), 0.4f, ~0, Qt) || grid.Outside(x, 1.0f, z);
                if (nearWall) continue;
                bool wantWall = spotsList.Count % 2 == 1;
                bool wall2 = Physics.CheckSphere(new Vector3(x, 1.0f, z), 2.2f, ~0, Qt);
                if (wantWall && !wall2) continue;
                if (Physics.Raycast(new Vector3(x, 5f, z), Vector3.down, out RaycastHit gh, 10f, ~0, Qt) && gh.point.y > 0.6f) continue;   // on top of something
                spotsList.Add(new Vector3(x, 0f, z));
            }
            float[] zs = { Cam360.ZoomMin, Mathf.Sqrt(Cam360.ZoomMin * Cam360.ZoomMax), Cam360.ZoomMax };
            int bad0 = bad, hem0 = hemmed, n0 = n;
            log.AppendLine("== " + name + " spots=" + spotsList.Count + " zoom " + zs[0].ToString("0.00") + ".." + zs[2].ToString("0.00") + " raw=" + raw);
            bool oldBack = Physics.queriesHitBackfaces;
            Physics.queriesHitBackfaces = true;
            foreach (var spot in spotsList)
            {
                spots++;
                Vector3 head = spot + Vector3.up * 1.5f;
                int pi = 0;
                foreach (float pitch in new[] { 0f, -40f, 40f })
                {
                    int zi = 0;
                    foreach (float z in zs)
                    {
                        for (int a = 0; a < 36; a++)
                        {
                            Cam360.SnapTo(a * 10f, pitch, z);
                            Vector3 lens = spot + Cam360.Apply(raw);
                            Vector3 fin = Cam360.Final(grid, head, lens);
                            float ct = (fin - head).magnitude / Mathf.Max(0.01f, (lens - head).magnitude);
                            n++;
                            Vector3 d = fin - head; float len = d.magnitude;
                            // a thin prop (nothing set within a voxel of the hit point) is not a wall: the lens may pass a lamp post
                            RaycastHit h2 = default; bool hit = len > 0.05f && Physics.Raycast(head, d / len, out h2, len, ~0, Qt) && grid.Near(h2.point);
                            bool sph = false;
                            foreach (var oc in Physics.OverlapSphere(fin, 0.25f, ~0, Qt)) { if (grid.Near(oc.ClosestPoint(fin))) { sph = true; break; } }
                            bool floor = (fin - head).magnitude < 1.45f;   // hemmed in: nothing but the floor distance left
                            if (floor) { hemmed++; hemBy[pi * 3 + zi]++; }
                            bool outside = grid.Outside(fin.x, fin.y, fin.z);
                            if ((hit || sph || outside || fin.y < 0.3f) && !floor)
                            {
                                bad++;
                                if (bad <= 60) log.AppendLine("BAD spot=" + spot + " yaw=" + (a * 10) + " pitch=" + pitch + " zoom=" + z.ToString("0.00") + " lens=" + fin + " ct=" + ct.ToString("0.00") + " rayhit=" + hit + (hit ? " at " + h2.point + " " + h2.collider.name : "") + " sphere=" + sph + " outside=" + outside);
                            }
                        }
                        zi++;
                    }
                    pi++;
                }
            }
            Physics.queriesHitBackfaces = oldBack;
            log.AppendLine("SCENE " + name + " spots=" + spotsList.Count + " combos=" + (n - n0) + " bad=" + (bad - bad0) + " hemmed=" + (hemmed - hem0));
            foreach (var go in added) UnityEngine.Object.DestroyImmediate(go.GetComponent<MeshCollider>());
        }
        log.AppendLine("TOTAL spots=" + spots + " combos=" + n + " bad=" + bad + " hemmed(floor distance)=" + hemmed + " by [pitch0,-40,+40]x[close,mid,wide]=" + string.Join(",", hemBy));
        File.WriteAllText(LogDir + "verify.txt", log.ToString());
        Debug.Log("WT_CAM360VERIFY spots=" + spots + " combos=" + n + " bad=" + bad + " hemmed=" + hemmed);
        if (Application.isBatchMode) EditorApplication.Exit(0);
    }
}
