// Phase 12.2 (HUB12): the gameplay layer of the new neighborhood, as a separate pass over the town. It copies the scene Town12Builder makes
// (Assets/World/Scenes/Town12_Preview.unity, TOWN12c's, never edited here) to Assets/World/Scenes/Hub12.unity and adds what the live Hub's gameplay contract
// needs (DECISIONS "## 11A builder HUB"), mapped onto the new buildings; the town's object names are kept. Re-runnable: run it again after every town rebuild
// (the copy shares the town's baked lighting data, which a rebuild replaces).
//
//   Unity.exe -batchmode -projectPath world_tour_unity -buildTarget WebGL -executeMethod Hub12Wiring.CreateAll [-maskPng <file>] [-camHeight 17 -camPitch 21 -camFov 40]
//
// What it adds:
//   - the place: PlaceInfo (WorldPlace "hub"), PlayerSpawn and ExitSpot (the bus stop: the exit to the tour map), no stage and no crowd
//   - the Player with the LIVE Star (WorldArtBuilder's Star prefab and PlayerController), the click marker, Bellatrix (the live Riff prefab, DogFollower),
//     the spike status, and the follow camera on the town's own camera (its post volume and lighting stay the town's)
//   - where she can walk (Hub12Walk, a raster measured from the town's geometry: walls, doors, railings, hedges, stalls, benches, lamp posts, tree trunks,
//     the pond, people standing still; everything not reachable from the bus stop), and the ground height (sidewalks 0.15 m)
//   - the doors ShopDoor_home/_boutique/_furniture/_music/_pets with a Stand, on the new fronts' doors
//   - the science lab, the library and the writing studio hosted by the new buildings: Lot_ScienceLab / Lot_Library each with its _Spot and a keeper
//     (SubjectKeeper on a CHAR12 person at the door, so SubjectDesk makes no old front), Lot_WritingStudio with its _Spot and a "WritingStudio" marker
//     at the studio's door (so NotebookStudio builds no booth)
//   - the 13 townspeople of HubRules.Folk on CHAR12 people (Townsperson, HubGame's line table), walking loops laid round everything by the path grid
//   - the time of day: Hub12Clock (GameClock -> the town's Town12Lighting sets); quality tiers stay GfxQuality's
// Removed from the copy: Town12Shots (the preview's postcard camera, which hides the HUD) and the preview's stand-in Star and dog.
// 12.2 (HUB12b): the follow camera fades ONLY the town's single trees and tall props near the walkways (named by the town, FadeNames, with a size cap), the
// wardrobe is a new-look prop (Hub12Wardrobe) at a spot that closes no way, and Bellatrix follows her through gates (Hub12Walk). Extra arguments:
//   [-fadeNames A,B] (overrides FadeNames; "none" turns the fade off) [-fadeMaxWidth 12 -fadeMaxHeight 16]
// 12.2 (FIX12): a lower, closer follow camera ([-camTilt 5] too), props she stands under fade (FollowCamera.fadeWhenUnder), a ring under her, smaller pins.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.Collections;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using WorldTour.Core.Tour;
using WorldTour.World;
using WorldTour.World.Art12;
using WorldTour.World.Gameplay;

public static class Hub12Wiring
{
    public const string Source = "Assets/World/Scenes/Town12_Preview.unity";   // Town12Builder.ScenePath
    public const string ScenePath = "Assets/World/Scenes/Hub12.unity";
    public const string DataDir = "Assets/World/Hub12";
    public const string MaskPath = DataDir + "/Hub12_walk.bytes";
    const string CharDir = "Assets/World/Art12/Characters/Prefabs";
    const string PipelinePath = "Assets/World/Settings/UniversalRP_3D.asset";

    /// <summary>
    /// The follow camera. 12.2 (FIX12, lead decision QUESTIONS 49: she was about 20 px tall at the spawn at 1280x720): 6.5 m up, the lens 23 degrees above her
    /// (15.3 m back), field of view 45, the view tilted 5 degrees back up so she stands below the middle and the shop row (fronts and signs) stays in frame
    /// from the spawn: she is about 70 px tall there. Before: TOWN12c's default neighborhood camera (QUESTIONS 39: 14 m up, 18.4 degrees, fov 56, 42 m back, no tilt).
    /// </summary>
    public const float CamHeight = 6.5f, CamPitch = 23f, CamFov = 45f, CamTilt = 5f;
    /// <summary>12.2 (FIX12): the townspeople's and places' pins (name tags) on this hub, as a share of their size elsewhere, so they do not cover her or the shop signs.</summary>
    public const float PinScale = 0.72f;
    /// <summary>12 (CAM12): where she starts on the hub (the plaza's park-gate corner). The wired spot is the nearest open ground to it.</summary>
    public static float SpawnWantX { get { string a = Arg("-spawnX"); return a != null ? float.Parse(a, System.Globalization.CultureInfo.InvariantCulture) : -3.0f; } }
    public static float SpawnWantZ { get { string a = Arg("-spawnZ"); return a != null ? float.Parse(a, System.Globalization.CultureInfo.InvariantCulture) : 5.5f; } }
    /// <summary>Her walking square (PlayerController.bounds): the town's walkable ground is x -58 .. 50, z -33 .. 25; the mask does the rest.</summary>
    public const float Bounds = 56f;
    /// <summary>
    /// 12.2 (HUB12b): what the follow camera may fade: renderers whose own name or parent's name starts with one of these (an entry "tag:X" = the tag X).
    /// The town (TOWN12e, round 7) makes each of these ONE GameObject with ONE MeshRenderer: Fade12_Tree_{Park,Street,Plaza,West,South}_nn (41 trees),
    /// Fade12_House_South_nn (13 south-row houses behind the foreground walk), Fade12_EastBlock_1..3, Fade12_Gazebo, Fade12_Bus. Empty = no fade.
    /// </summary>
    public static readonly string[] FadeNames = { "Fade12_" };
    /// <summary>The fade's size cap (metres): anything wider/deeper or taller never fades (whole buildings, the hill, merged groups). TOWN12e: every Fade12_ is under about 12 m wide.</summary>
    public const float FadeMaxWidth = 15f, FadeMaxHeight = 20f;
    /// <summary>Hub12's own bank of transparent twins for the Fade12_ materials (not in Resources: only builds with Hub12 carry it).</summary>
    public const string FadeBankPath = DataDir + "/Hub12FadeBank.asset", FadeTwinDir = DataDir + "/Fade";
    // the dog run (Town12Builder: a low fence round x -18.5 .. -7.5, z -22 .. -11): the wiring reports how much of it she can reach
    const float RunX0 = -18.5f, RunX1 = -7.5f, RunZ0 = -22f, RunZ1 = -11f;

    // the walk grid (metres): cells of 0.25 m over x -64 .. 56, z -40 .. 28
    const float X0 = -64f, Z0 = -40f, Cell = 0.25f;
    const int W = 480, H = 272;
    // what counts as "in her way": anything between knee and head height
    const float BodyLo = 0.3f, BodyHi = 1.8f;
    // the walkable box (beyond it nothing is hers: behind the shop row, past the town's ends, the far side of the foreground hedge)
    const float WalkX0 = -58f, WalkX1 = 50f, WalkZ0 = -33f, WalkZ1 = 24.7f;

    static string Arg(string name)
    {
        var a = Environment.GetCommandLineArgs();
        for (int i = 0; i < a.Length - 1; i++) if (a[i] == name) return a[i + 1];
        return null;
    }
    static float ArgF(string name, float d)
    {
        string s = Arg(name);
        float v;
        return s != null && float.TryParse(s, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out v) ? v : d;
    }

    public static void CreateAll() { Run("Hub12Wiring.CreateAll", Wire); }

    /// <summary>Runs a step with the 3D pipeline active, then puts QualitySettings and GraphicsSettings back byte for byte (as Town12Builder does).</summary>
    static void Run(string label, Action step)
    {
        int code = 0;
        string quality = "ProjectSettings/QualitySettings.asset", graphics = "ProjectSettings/GraphicsSettings.asset";
        byte[] qb = File.ReadAllBytes(quality), gb = File.ReadAllBytes(graphics);
        RenderPipelineAsset oldQ = QualitySettings.renderPipeline, oldG = GraphicsSettings.defaultRenderPipeline;
        int oldAA = QualitySettings.antiAliasing;
        try
        {
            var pipe = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(PipelinePath);
            if (pipe == null) throw new Exception("missing " + PipelinePath);
            QualitySettings.renderPipeline = pipe;
            GraphicsSettings.defaultRenderPipeline = pipe;
            step();
            AssetDatabase.SaveAssets();
            Debug.Log(label + ": done");
        }
        catch (Exception e)
        {
            Debug.LogError(label + " failed: " + e);
            code = 1;
        }
        finally
        {
            QualitySettings.renderPipeline = oldQ;
            QualitySettings.antiAliasing = oldAA;
            GraphicsSettings.defaultRenderPipeline = oldG;
            File.WriteAllBytes(quality, qb);
            File.WriteAllBytes(graphics, gb);
        }
        if (Application.isBatchMode) EditorApplication.Exit(code);
    }

    // ---------------------------------------------------------------- the pass

    static readonly List<string> s_Log = new List<string>();
    static bool[] s_Roam;

    static void Wire()
    {
        s_Log.Clear();
        if (!File.Exists(Source)) throw new Exception("no town scene at " + Source + " (Town12Builder.CreateAll)");
        if (!AssetDatabase.IsValidFolder(DataDir)) AssetDatabase.CreateFolder("Assets/World", "Hub12");
        if (File.Exists(ScenePath)) AssetDatabase.DeleteAsset(ScenePath);
        if (!AssetDatabase.CopyAsset(Source, ScenePath)) throw new Exception("could not copy " + Source);
        AssetDatabase.Refresh();
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        // the preview's own camera driver (it hides the HUD) and its stand-ins for her and the dog
        int removed = 0;
        foreach (string n in new[] { "Town12Shots" }) foreach (Transform t in All(scene, n)) { UnityEngine.Object.DestroyImmediate(t.gameObject); removed++; }
        Transform people = All(scene, "People").FirstOrDefault(t => t.parent != null && t.parent.name == "Town12World");
        if (people != null)
            foreach (string n in new[] { "Star", "Dog" })
            {
                Transform s = people.Find(n);
                if (s != null) { UnityEngine.Object.DestroyImmediate(s.gameObject); removed++; }
            }
        s_Log.Add("removed=" + removed);

        // ---- where she can walk
        var g = new Grid();
        Raster(scene, g);
        // people who stand still in the town (the town's own crowd, woken at run time) are in her way too
        // (TOWN12d's walkers move along their paths: no obstacle for them, or they would leave an invisible wall where they start)
        int standing = 0, walkers = 0;
        if (people != null)
            for (int i = 0; i < people.childCount; i++)
            {
                Transform holder = people.GetChild(i);
                if (holder.GetComponentInChildren<Town12Walker>(true) != null) { walkers++; continue; }
                Disc(g, holder.position, 0.32f); standing++;
            }
        s_Log.Add("standing_people=" + standing + " walkers=" + walkers);
        Limit(g);
        g.FillGround();
        float[] d1 = g.Distance(g.block);
        // 12 (CAM12, advisor point 6): she starts on the park-gate side of the plaza (its north-west corner, by the park's railing), so the first frame shows the shop
        // row with the park beside it. The old start, beside the bus stop, stays the anchor of the wardrobe's spot (spawn0). -spawn x:z overrides the new start.
        Vector3 spawn0 = FreeNear(d1, V(24f, 0, 4.6f), 0.8f, 6f);
        Vector3 spawn = FreeNear(d1, V(SpawnWantX, 0, SpawnWantZ), 0.8f, 6f);
        // 12.2 (HUB12b): the wardrobe's spot, on open paving near the old spawn; its footprint goes into the mask (so it is walked round), and a spot whose prop
        // would close a way (the reachable ground shrinks by more than the prop itself) is not used
        Vector3 wardrobe = WardrobeSpot(g, ref d1, spawn0);
        bool[] reach = Grow(g.block, Flood(d1, spawn, 0.30f), 2);   // the flood keeps 0.3 m off walls; grown back to them so passages keep their width
        var block2 = new bool[W * H];
        int free = 0, reached = 0;
        for (int k = 0; k < block2.Length; k++)
        {
            block2[k] = g.block[k] || !reach[k];
            if (!g.block[k]) free++;
            if (reach[k]) reached++;
        }
        float[] d = g.Distance(block2);
        s_Log.Add("cells=" + (W * H) + " free=" + free + " reachable=" + reached);
        {
            int runAll = 0, runIn = 0;
            for (int j = 0; j < H; j++)
                for (int i = 0; i < W; i++)
                {
                    Vector3 c = Centre(i, j);
                    if (c.x < RunX0 + 0.4f || c.x > RunX1 - 0.4f || c.z < RunZ0 + 0.4f || c.z > RunZ1 - 0.4f) continue;
                    runAll++;
                    if (!block2[i + j * W]) runIn++;
                }
            s_Log.Add("dogrun_reachable=" + runIn + "/" + runAll);
            if (runIn < runAll / 4) Debug.LogWarning("[hub12] the dog run is (mostly) shut: " + runIn + " of " + runAll + " cells reachable (no gate opening?)");
        }
        s_Roam = Flood(d, spawn, 0.5f);   // where the townspeople's loops may go: 0.5 m clear and joined to the bus stop (r5's park gates leave less than 0.6)

        // ---- the gameplay contract
        Vector3 exit = FreeNear(d, V(26f, 0, 9.6f), 0.7f, 3f);
        spawn = FreeNear(d, spawn, 0.8f, 3f);
        if (Vector3.Distance(spawn, exit) < WorldGame.ExitRadius + 0.8f) spawn = FreeNear(d, exit + V(-1.5f, 0, -3.5f), 0.8f, 3f);
        Root("PlaceInfo").AddComponent<WorldPlace>().placeId = HubRules.Id;
        var sp = Root("PlayerSpawn").transform; sp.position = spawn; sp.rotation = Quaternion.identity;
        var ex = Root("ExitSpot").transform; ex.position = exit;
        s_Log.Add("spawn=" + P(spawn) + " exit=" + P(exit));

        Camera cam = Camera.main;
        if (cam == null) throw new Exception("the town has no Main Camera");
        var player = Root("Player").transform;
        player.position = spawn;
        var star = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(WorldArtBuilder.StarPrefab), player);
        star.transform.localPosition = Vector3.zero; star.transform.localRotation = Quaternion.identity;
        var pc = player.gameObject.AddComponent<PlayerController>();
        pc.cam = cam;
        pc.animator = star.GetComponent<Animator>();
        pc.bounds = Bounds;
        var click = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        click.name = "ClickMarker";
        UnityEngine.Object.DestroyImmediate(click.GetComponent<Collider>());
        click.transform.position = V(0, 0.03f, 0); click.transform.localScale = V(0.7f, 0.02f, 0.7f);
        var cmr = click.GetComponent<MeshRenderer>();
        cmr.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(WorldArtBuilder.MatDir + "/click_marker.mat");
        cmr.shadowCastingMode = ShadowCastingMode.Off;
        click.SetActive(false);
        pc.marker = click.transform;

        var dogGo = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(WorldArtBuilder.RiffPrefab));
        dogGo.name = "Riff";
        dogGo.transform.position = FreeNear(d, spawn + V(-1.6f, 0, -1.1f), 0.5f, 3f);
        dogGo.GetComponent<DogFollower>().target = player;

        float h = ArgF("-camHeight", CamHeight), pitch = ArgF("-camPitch", CamPitch), fov = ArgF("-camFov", CamFov), tilt = ArgF("-camTilt", CamTilt);
        var follow = cam.gameObject.AddComponent<FollowCamera>();
        follow.target = player;
        follow.offset = V(0, h, -h / Mathf.Tan(pitch * Mathf.Deg2Rad));
        follow.tiltUp = tilt;
        follow.lead = 1.2f;
        follow.fadeWhenUnder = true;   // 12.2 (FIX12): the gazebo roof, an awning or a crown over her fades too
        follow.fadeShadowAway = new[] { "Fade12_Gazebo" };   // 12.3 (HILL12): ... and the gazebo's shadow goes with it (it lay over her), over 0.6 s
        follow.clearRadius = 2.4f;
        // 12.2 (HUB12b): the town's props are merged per building and per material, so a fade of everything would take a whole park or row away: only the
        // single trees and tall props the town names (FadeNames) fade, and only up to the size cap
        string[] fade = FadeList();
        follow.fadeMaxWidth = ArgF("-fadeMaxWidth", FadeMaxWidth);
        follow.fadeMaxHeight = ArgF("-fadeMaxHeight", FadeMaxHeight);
        int fadeable = 0, tooBig = 0;
        var fadeMats = new List<Material>();
        var townSets = UnityEngine.Object.FindFirstObjectByType<Town12Lighting>(FindObjectsInactive.Include);
        if (fade.Length > 0)
            foreach (var r in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (r.gameObject.scene != scene || !Named(r, fade)) continue;
                UnityEngine.Bounds rb = r.bounds;
                if (rb.size.x > follow.fadeMaxWidth || rb.size.z > follow.fadeMaxWidth || rb.size.y > follow.fadeMaxHeight) { tooBig++; s_Log.Add("fade_over_cap=" + r.name); continue; }
                if (!FollowCamera.IsCandidate(rb)) continue;
                fadeable++;
                // every material the town may put on it: the day one and its night and fast versions (Town12Lighting swaps them)
                foreach (Material m in r.sharedMaterials)
                {
                    fadeMats.Add(m);
                    if (townSets != null && m != null)
                        foreach (var set in townSets.materials)
                            if (set != null && set.dayPretty == m) { fadeMats.Add(set.nightPretty); fadeMats.Add(set.dayFast); fadeMats.Add(set.nightFast); }
                }
            }
        follow.fadeOnly = fade;
        follow.fadeOccluders = fadeable > 0;
        if (fadeable > 0)
        {
            // smooth fades need transparent twins of those materials: Hub12's own bank (FadeBankBuilder.BuildBank, additive), then the emission guard over them
            var skipped = new List<string>();
            follow.fadeBank = FadeBankBuilder.BuildBank(fadeMats, FadeTwinDir, FadeBankPath, skipped);
            int guarded = EmissionGuard.Run();
            s_Log.Add("fade_twins=" + follow.fadeBank.twins.Length + " fade_skipped=" + (skipped.Count > 0 ? string.Join(",", skipped) : "0") + " emission_guard_fixed=" + guarded);
        }
        s_Log.Add("fade=" + (fade.Length > 0 ? string.Join(",", fade) : "none") + " fadeable=" + fadeable + " over_cap=" + tooBig + " cap=" + follow.fadeMaxWidth + "x" + follow.fadeMaxHeight);
        if (fade.Length > 0 && fadeable == 0) Debug.LogWarning("[hub12] no renderer matches the fade names " + string.Join(",", fade) + ": the fade stays off");
        cam.fieldOfView = fov;
        cam.transform.position = spawn + follow.offset;
        cam.transform.rotation = follow.FollowRotation;
        s_Log.Add("camera=" + P(follow.offset) + " fov=" + fov + " tilt=" + tilt);

        var st = Root("SpikeStatus").AddComponent<SpikeStatus>();
        st.player = player; st.dog = dogGo.transform;

        // ---- doors on the new fronts (the door's x from Town12Builder: building x + its Shell door offset), threshold 1.1 m out, the Stand 1.8 m further
        var doors = Root("Hub12Doors").transform;
        foreach (var (id, x, z) in new[] { ("home", -42.2f, 20.6f), ("boutique", -30.9f, 20.4f), ("furniture", -27.2f, 20.4f), ("music", -14.75f, 20.4f), ("pets", 0.35f, 20.4f) })
        {
            Vector3 at = FreeNear(d, V(x, 0, z), 0.42f, 1.4f);
            Vector3 stand = FreeNear(d, V(x + 0.6f, 0, z - 1.8f), 0.6f, 2.5f);
            var door = new GameObject(ShopDoors.Prefix + id).transform;
            door.SetParent(doors, false);
            door.position = V(at.x, -0.8f + Ground(g, at), at.z);   // 0.8 m under the ground: the shop code hangs its pin 3.3 m over this (as on the old hub)
            var s = new GameObject("Stand").transform;
            s.SetParent(door, false);
            s.position = V(stand.x, 0, stand.z);
            s_Log.Add("door_" + id + "=" + P(at) + " stand=" + P(stand));
        }

        // ---- the science lab, the library and the writing studio in the new buildings
        var lots = Root("Hub12Lots").transform;
        Keeper(lots, g, d, "Lot_ScienceLab", "science", "scientist", "Folk12_Dad", V(15.0f, 0, 20.3f));
        Keeper(lots, g, d, "Lot_Library", "social_studies", "librarian", "Folk12_Mom", V(24.0f, 0, 18.6f));
        var studio = new GameObject(NotebookStudio.Lot).transform; studio.SetParent(lots, false);
        Vector3 wstand = FreeNear(d, V(33.1f, 0, 19.9f), 0.5f, 2f);
        var wspot = new GameObject(NotebookStudio.Lot + "_Spot").transform; wspot.SetParent(studio, false); wspot.position = wstand;
        var booth = new GameObject("WritingStudio").transform; booth.SetParent(studio, false);
        booth.position = V(33.1f, 0, 19.8f);   // NotebookStudio aims its click 2 m behind this and 1.2 m up: the studio's door
        s_Log.Add("studio=" + P(wstand));

        // ---- the townspeople (HubRules.Folk, in its order), each walking a loop the path grid lays round everything
        var folkRoot = Root("Townspeople").transform;
        var grounded = new List<Transform> { player, dogGo.transform };
        var plan = new (string who, string prefab, float speed, Vector2[] anchors)[]
        {
            ("gardener", "Folk12_Grandma", 0.9f, new[] { V2(-18f, -6f), V2(-22f, -2f), V2(-26f, -6f), V2(-22f, -10f) }),
            ("mail carrier", "Crew12_Yellow", 1.4f, new[] { V2(-36f, 18.2f), V2(28f, 18.2f) }),
            ("jogger", "Crew12_Mint", 2.6f, new[] { V2(-24f, 4f), V2(-12f, -15f), V2(-28f, -20f), V2(-40f, -4f) }),
            ("baker", "Folk12_Dad", 1.1f, new[] { V2(-8f, 18.4f), V2(-3f, 18.4f) }),
            ("painter", "Folk12_Mom", 0.8f, new[] { V2(-30f, -12f), V2(-31f, -16f) }),
            ("neighbor", "Crew12_Orange", 1.2f, new[] { V2(-44f, 7.8f), V2(-8f, 7.8f) }),
            ("crossing guard", "Crew12_Orange", 1.0f, new[] { V2(2f, 8.3f), V2(2f, 16.8f) }),
            ("bird watcher", "Folk12_Grandpa", 1.0f, new[] { V2(-44f, -10f), V2(-40f, -20f) }),
            ("music fan", "Folk12_Boy", 1.2f, new[] { V2(-18f, 18.2f), V2(-11f, 18.2f) }),
            ("student", "Folk12_Kid", 1.3f, new[] { V2(10f, -6f), V2(30f, -6f), V2(30f, -20f), V2(10f, -20f) }),
            ("grandpa", "Folk12_Grandpa", 0.7f, new[] { V2(-36f, 8.4f), V2(-32f, 8.4f) }),
            ("bus driver", "Crew12_Mint", 0.9f, new[] { V2(19f, 7.4f), V2(22.5f, 7.4f) }),
            ("skater", "Folk12_Boy", 2.2f, new[] { V2(4f, -4f), V2(36f, -4f), V2(36f, -24f), V2(8f, -24f) }),
        };
        if (plan.Length != HubRules.Folk.Length) throw new Exception("one plan per HubRules.Folk");
        for (int i = 0; i < plan.Length; i++)
        {
            var p = plan[i];
            HubFolk f = HubRules.Folk[i];
            if (f.Name != p.who) throw new Exception("plan out of step with HubRules.Folk at " + i);
            Vector3[] loop = Loop(d, p.anchors, out string note);
            var holder = new GameObject("Folk_" + (i + 1).ToString("00") + "_" + f.Name.Replace(' ', '_')).transform;
            holder.SetParent(folkRoot, false);
            holder.position = V(loop[0].x, Ground(g, loop[0]), loop[0].z);
            if (loop.Length > 1) { Vector3 dir = loop[1] - loop[0]; dir.y = 0; if (dir.sqrMagnitude > 0.01f) holder.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up); }
            var fig = Person(p.prefab, holder);
            var tp = holder.gameObject.AddComponent<Townsperson>();
            tp.displayName = f.Name;
            tp.line = f.Line;
            tp.path = loop;
            tp.speed = p.speed;
            tp.pause = p.speed > 2f ? 0.3f : 1.8f;
            tp.animator = fig != null ? fig.GetComponentInChildren<Animator>() : null;
            grounded.Add(holder);
            s_Log.Add("folk_" + f.Name.Replace(' ', '_') + "=" + loop.Length + "pts" + note);
        }

        // ---- the walk mask and the ground, and the clock
        string mask = Path.GetFullPath(MaskPath);
        File.WriteAllBytes(mask, Bytes(d, g));
        AssetDatabase.ImportAsset(MaskPath, ImportAssetOptions.ForceSynchronousImport);
        var walk = Root("Hub12Walk").AddComponent<Hub12Walk>();
        walk.data = AssetDatabase.LoadAssetAtPath<TextAsset>(MaskPath);
        walk.x0 = X0; walk.z0 = Z0; walk.cell = Cell; walk.width = W; walk.height = H;
        walk.grounded = grounded.ToArray();
        walk.player = player;
        walk.dog = dogGo.GetComponent<DogFollower>();
        // 12.2 (FIX12): a soft ring under her feet (the contact-shadow material with a ring drawn at run time) and smaller pins
        walk.ringMaterial = AssetDatabase.LoadAssetAtPath<Material>(Slice12Kit.MatDir + "/s12_contact_shadow.mat");
        if (walk.ringMaterial == null) Debug.LogWarning("[hub12] no s12_contact_shadow.mat: no ring under her");
        walk.pinScale = PinScale;

        // ---- the wardrobe (12.2 HUB12b): a new-look prop in place of WorldShop's old trunk
        WardrobeProp(wardrobe, Ground(g, wardrobe));
        if (walk.data == null) throw new Exception("the walk mask did not import: " + MaskPath);
        player.position = V(spawn.x, Ground(g, spawn), spawn.z);
        dogGo.transform.position = V(dogGo.transform.position.x, Ground(g, dogGo.transform.position), dogGo.transform.position.z);

        var lighting = UnityEngine.Object.FindFirstObjectByType<Town12Lighting>(FindObjectsInactive.Include);
        if (lighting == null) throw new Exception("the town has no Town12Lighting");
        lighting.gameObject.AddComponent<Hub12Clock>().lighting = lighting;

        string png = Arg("-maskPng");
        if (!string.IsNullOrEmpty(png)) Picture(png, d, g, block2);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        if (File.ReadAllText(ScenePath).Contains("--- !u!115 ")) throw new Exception(ScenePath + " has an embedded MonoScript: put each MonoBehaviour in a file named after its class");
        Debug.Log("WT_HUB12_WIRE " + string.Join(" ", s_Log));
    }

    // ---------------------------------------------------------------- the fade (12.2 HUB12b)

    static string[] FadeList()
    {
        string a = Arg("-fadeNames");
        if (a == null) return FadeNames;
        if (a == "none" || a.Length == 0) return new string[0];
        return a.Split(',').Select(x => x.Trim()).Where(x => x.Length > 0).ToArray();
    }

    static bool Named(Renderer r, string[] names)
    {
        string own = r.name, up = r.transform.parent != null ? r.transform.parent.name : "";
        foreach (string w in names)
        {
            if (w.StartsWith("tag:", StringComparison.Ordinal)) { if (r.gameObject.tag == w.Substring(4)) return true; continue; }
            if (own.StartsWith(w, StringComparison.Ordinal) || up.StartsWith(w, StringComparison.Ordinal)) return true;
        }
        return false;
    }

    // ---------------------------------------------------------------- the wardrobe (12.2 HUB12b)

    // the prop's footprint, in its own frame (front -z): the cart x -1.38 .. 0.38, the steamer trunk x 0.3 .. 1.25
    static readonly Rect[] WardrobeFoot = { new Rect(-1.38f, -0.36f, 1.76f, 0.72f), new Rect(0.3f, -0.32f, 0.95f, 0.64f) };

    /// <summary>
    /// The first spot near the spawn (offsets as WorldShop's) on open ground at least 2 m clear, 3 m from the spawn, 3.5 m from the bus stop, with 1 m clear where
    /// she stands to open it (1.9 m in front), whose footprint does not shrink the ground reachable from the spawn by more than the prop's own skirt.
    /// The footprint is burnt into <paramref name="g"/> and <paramref name="d1"/> is measured again.
    /// </summary>
    static Vector3 WardrobeSpot(Grid g, ref float[] d1, Vector3 spawn)
    {
        int before = Count(Flood(d1, spawn, 0.30f));
        var cands = new List<Vector3>();
        foreach (float dz in new[] { -0.8f, 0.4f, -1.6f, 1.4f, -2.4f, 2.4f, -3.4f })
            foreach (float dx in new[] { -4.2f, 4.2f, -5.6f, 5.6f, -3.2f, 3.2f, -7.0f, 7.0f })
                cands.Add(V(spawn.x + dx, 0, spawn.z + dz));
        Vector3 bus = V(26f, 0, 9.6f);
        int tried = 0;
        foreach (Vector3 c in cands)
        {
            if (Sample(d1, c) < 2.0f || Flat(c, spawn) < 3f || Flat(c, bus) < 3.5f || Sample(d1, c + V(0, 0, -1.9f)) < 1.0f) continue;
            if (++tried > 8) break;
            var trial = (bool[])g.block.Clone();
            Foot(trial, c);
            float[] dt = g.Distance(trial);
            int after = Count(Flood(dt, spawn, 0.30f));
            if (before - after > 260) { s_Log.Add("wardrobe_reject=" + P(c) + ":" + (before - after)); continue; }
            Array.Copy(trial, g.block, trial.Length);
            d1 = dt;
            s_Log.Add("wardrobe=" + P(c) + " lost_cells=" + (before - after));
            return c;
        }
        Vector3 f = FreeNear(d1, spawn + V(-4.2f, 0, -0.8f), 1.6f, 6f);
        Foot(g.block, f);
        d1 = g.Distance(g.block);
        Debug.LogWarning("[hub12] no wardrobe spot passed every test; using " + P(f));
        s_Log.Add("wardrobe=" + P(f) + " fallback");
        return f;
    }

    static float Flat(Vector3 a, Vector3 b) { a.y = 0; b.y = 0; return Vector3.Distance(a, b); }
    static int Count(bool[] a) { int n = 0; for (int k = 0; k < a.Length; k++) if (a[k]) n++; return n; }

    static void Foot(bool[] block, Vector3 c)
    {
        foreach (Rect r in WardrobeFoot)
            for (float z = r.yMin; z <= r.yMax + 1e-4f; z += Cell * 0.5f)
                for (float x = r.xMin; x <= r.xMax + 1e-4f; x += Cell * 0.5f)
                    if (CellOf(c.x + x, c.z + z, out int i, out int j)) block[i + j * W] = true;
    }

    /// <summary>
    /// The new-look wardrobe (code-built, in the town's own CC0-textured wood, brass, iron and cloth materials, so no new shader, texture or download): a wooden
    /// rolling wardrobe cart (base on four iron wheels, two posts, a brass rail with finials, a teal crest board) with five outfits on hangers and hat boxes and
    /// folded clothes on its shelf, and a navy steamer trunk with wooden slats, brass corners and a latch beside it, a straw hat on its lid. Kept as an inactive
    /// template under a Hub12Wardrobe at the spot; WorldShop sets out a copy.
    /// </summary>
    static void WardrobeProp(Vector3 spot, float y)
    {
        var root = Root("Hub12Wardrobe").transform;
        root.position = V(spot.x, y, spot.z);
        root.rotation = Quaternion.identity;   // the front faces the follow camera (-z)
        var prop = new GameObject("Prop");
        prop.transform.SetParent(root, false);
        Func<string, Material> M = n =>
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>("Assets/World/Art12/Materials/" + n + ".mat");
            if (m == null) throw new Exception("missing town material " + n);
            return m;
        };
        Material woodDark = M("t12_wood_dark"), wood = M("t12_wood"), teal = M("t12_wood_teal"), navy = M("t12_wood_navy"), brass = M("t12_brass"), iron = M("t12_iron"), steel = M("t12_steel");
        Material white = M("t12_cloth_white");
        Material[] clothes = { M("t12_pink"), M("t12_mint"), M("t12_awn_redwhite"), M("t12_yellow"), M("t12_navy") };
        Transform t = prop.transform;

        // the cart
        const float cx = -0.5f;
        Part(t, "CartBase", PrimitiveType.Cube, woodDark, V(cx, 0.24f, 0), V(1.7f, 0.1f, 0.62f));
        foreach (float sx in new[] { -1f, 1f })
        {
            Part(t, "Post", PrimitiveType.Cube, woodDark, V(cx + 0.8f * sx, 1.13f, 0), V(0.07f, 1.7f, 0.07f));
            Part(t, "Foot", PrimitiveType.Cube, woodDark, V(cx + 0.8f * sx, 0.32f, 0), V(0.09f, 0.07f, 0.62f));
            Part(t, "Finial", PrimitiveType.Sphere, brass, V(cx + 0.8f * sx, 2.04f, 0), V(0.11f, 0.11f, 0.11f));
            foreach (float sz in new[] { -1f, 1f })
                Part(t, "Wheel", PrimitiveType.Cylinder, iron, V(cx + 0.7f * sx, 0.1f, 0.22f * sz), V(0.19f, 0.025f, 0.19f), V(0, 0, 90f));
        }
        Part(t, "Rail", PrimitiveType.Cylinder, brass, V(cx, 1.95f, 0), V(0.05f, 0.82f, 0.05f), V(0, 0, 90f));
        Part(t, "Crest", PrimitiveType.Cube, teal, V(cx, 2.2f, 0), V(0.8f, 0.26f, 0.045f));
        Part(t, "CrestTrim", PrimitiveType.Cube, brass, V(cx, 2.075f, 0), V(0.86f, 0.03f, 0.055f));
        Part(t, "CrestTop", PrimitiveType.Cube, brass, V(cx, 2.33f, 0), V(0.6f, 0.025f, 0.05f));
        // five outfits on hangers: three dresses, two jackets
        for (int i = 0; i < 5; i++)
        {
            float x = cx - 0.56f + i * 0.28f, yaw = (i % 2 == 0 ? 9f : -7f);
            var hang = new GameObject("Outfit" + i).transform;
            hang.SetParent(t, false);
            hang.localPosition = V(x, 0, 0); hang.localRotation = Quaternion.Euler(0, yaw, 0);
            Part(hang, "Hook", PrimitiveType.Cube, steel, V(0, 1.9f, 0), V(0.02f, 0.08f, 0.02f));
            Part(hang, "Shoulders", PrimitiveType.Cube, clothes[i], V(0, 1.83f, 0), V(0.32f, 0.06f, 0.1f));
            if (i % 2 == 0)
            {
                Part(hang, "Bodice", PrimitiveType.Cube, clothes[i], V(0, 1.62f, 0), V(0.24f, 0.38f, 0.09f));
                Part(hang, "Skirt", PrimitiveType.Cube, clothes[i], V(0, 1.22f, 0), V(0.36f, 0.44f, 0.11f));
            }
            else
            {
                Part(hang, "Jacket", PrimitiveType.Cube, clothes[i], V(0, 1.53f, 0), V(0.3f, 0.56f, 0.12f));
                Part(hang, "Sleeves", PrimitiveType.Cube, clothes[i], V(0, 1.72f, 0), V(0.42f, 0.13f, 0.1f));
                Part(hang, "Collar", PrimitiveType.Cube, white, V(0, 1.79f, -0.04f), V(0.14f, 0.06f, 0.05f));
            }
        }
        // the shelf: hat boxes and folded clothes
        Part(t, "HatBox", PrimitiveType.Cylinder, M("t12_awn_tealwhite"), V(cx - 0.42f, 0.39f, 0), V(0.38f, 0.1f, 0.38f));
        Part(t, "HatBoxLid", PrimitiveType.Cylinder, white, V(cx - 0.42f, 0.5f, 0), V(0.41f, 0.015f, 0.41f));
        Part(t, "HatBox2", PrimitiveType.Cylinder, clothes[0], V(cx + 0.05f, 0.37f, 0.03f), V(0.3f, 0.08f, 0.3f));
        Part(t, "Folded", PrimitiveType.Cube, clothes[1], V(cx + 0.5f, 0.33f, 0), V(0.36f, 0.08f, 0.3f));
        Part(t, "Folded2", PrimitiveType.Cube, clothes[3], V(cx + 0.5f, 0.41f, 0), V(0.33f, 0.08f, 0.28f));

        // the steamer trunk
        const float tx = 0.78f;
        Part(t, "TrunkBody", PrimitiveType.Cube, navy, V(tx, 0.27f, 0), V(0.9f, 0.5f, 0.52f));
        Part(t, "TrunkLid", PrimitiveType.Cube, navy, V(tx, 0.585f, 0), V(0.92f, 0.13f, 0.54f));
        Part(t, "TrunkLidTop", PrimitiveType.Cylinder, navy, V(tx, 0.63f, 0), V(0.2f, 0.46f, 0.54f), V(0, 0, 90f));
        foreach (float sx in new[] { -0.27f, 0.27f })
            Part(t, "Slat", PrimitiveType.Cube, wood, V(tx + sx, 0.36f, 0), V(0.07f, 0.66f, 0.555f));
        Part(t, "Band", PrimitiveType.Cube, wood, V(tx, 0.5f, 0), V(0.925f, 0.05f, 0.545f));
        foreach (float sx in new[] { -1f, 1f })
            foreach (float sy in new[] { 0.06f, 0.6f })
                Part(t, "Corner", PrimitiveType.Cube, brass, V(tx + 0.43f * sx, sy, -0.25f), V(0.08f, 0.09f, 0.06f));
        Part(t, "Latch", PrimitiveType.Cube, brass, V(tx, 0.52f, -0.275f), V(0.1f, 0.1f, 0.03f));
        Part(t, "Handle", PrimitiveType.Cube, iron, V(tx + 0.465f, 0.4f, 0), V(0.03f, 0.04f, 0.18f));
        // a straw hat on the lid
        Part(t, "HatBrim", PrimitiveType.Cylinder, wood, V(tx - 0.1f, 0.775f, 0.02f), V(0.44f, 0.01f, 0.44f));
        Part(t, "HatCrown", PrimitiveType.Cylinder, wood, V(tx - 0.1f, 0.82f, 0.02f), V(0.24f, 0.05f, 0.24f));
        Part(t, "HatBand", PrimitiveType.Cylinder, clothes[2], V(tx - 0.1f, 0.8f, 0.02f), V(0.245f, 0.015f, 0.245f));

        prop.SetActive(false);
        var w = root.gameObject.AddComponent<Hub12Wardrobe>();
        w.template = prop;
    }

    static GameObject Part(Transform parent, string name, PrimitiveType shape, Material m, Vector3 pos, Vector3 scale, Vector3? euler = null)
    {
        var go = GameObject.CreatePrimitive(shape);
        go.name = name;
        UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        if (euler.HasValue) go.transform.localRotation = Quaternion.Euler(euler.Value);
        var r = go.GetComponent<MeshRenderer>();
        r.sharedMaterial = m;
        r.shadowCastingMode = ShadowCastingMode.On;
        r.receiveShadows = true;
        r.lightProbeUsage = LightProbeUsage.BlendProbes;
        return go;
    }

    // ---------------------------------------------------------------- helpers

    static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }
    static Vector2 V2(float x, float z) { return new Vector2(x, z); }
    static string P(Vector3 p) { return p.x.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + ":" + p.z.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture); }

    static GameObject Root(string name) { return new GameObject(name); }

    static IEnumerable<Transform> All(Scene scene, string name)
    {
        var list = new List<Transform>();
        foreach (var r in scene.GetRootGameObjects())
            foreach (var t in r.GetComponentsInChildren<Transform>(true))
                if (t.name == name) list.Add(t);
        return list;
    }

    static GameObject Person(string prefab, Transform holder)
    {
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(CharDir + "/" + prefab + ".prefab");
        if (src == null) { Debug.LogWarning("[hub12] no person prefab " + prefab); return null; }
        var fig = (GameObject)PrefabUtility.InstantiatePrefab(src, holder);
        fig.transform.localPosition = Vector3.zero; fig.transform.localRotation = Quaternion.identity;
        return fig;
    }

    static void Keeper(Transform lots, Grid g, float[] d, string lot, string subject, string name, string prefab, Vector3 want)
    {
        var root = new GameObject(lot).transform; root.SetParent(lots, false);
        Vector3 at = FreeNear(d, want, 0.35f, 1.5f);
        var spot = new GameObject(lot + "_Spot").transform; spot.SetParent(root, false); spot.position = V(at.x, 0, at.z);
        var holder = new GameObject("Keeper_" + name).transform; holder.SetParent(root, false);
        holder.position = V(at.x, Ground(g, at), at.z);
        holder.rotation = Quaternion.Euler(0, 180f, 0);   // facing the street
        var fig = Person(prefab, holder);
        var k = holder.gameObject.AddComponent<SubjectKeeper>();
        k.subject = subject; k.displayName = name; k.figure = holder;
        k.animator = fig != null ? fig.GetComponentInChildren<Animator>() : null;
        s_Log.Add("keeper_" + name + "=" + P(at));
    }

    /// <summary>A loop through the anchors, each leg laid by the path grid round everything (0.55 m clear); the way back closes it.</summary>
    static Vector3[] Loop(float[] d, Vector2[] anchors, out string note)
    {
        note = "";
        var pts = anchors.Select(a => FreeNear(d, V(a.x, 0, a.y), 0.6f, 6f, s_Roam)).ToList();
        Func<Vector3, bool> blocked = q => Sample(d, q) < 0.45f;
        var loop = new List<Vector3> { pts[0] };
        int n = pts.Count;
        for (int i = 0; i < n; i++)
        {
            Vector3 a = pts[i], b = pts[(i + 1) % n];
            if (n == 2 && i == 1) b = pts[0];
            bool reached;
            List<Vector3> leg = PathGrid.Find(a, b, Bounds, blocked, out reached);
            if (!reached) { note += " leg" + i + "_unreached"; }
            foreach (var q in leg) loop.Add(V(q.x, 0, q.z));
        }
        if (loop.Count > 1 && (loop[loop.Count - 1] - loop[0]).sqrMagnitude < 0.04f) loop.RemoveAt(loop.Count - 1);
        // thin out points closer than 0.6 m (they would each make the walker pause)
        var thin = new List<Vector3> { loop[0] };
        for (int i = 1; i < loop.Count; i++) if ((loop[i] - thin[thin.Count - 1]).magnitude > 0.6f) thin.Add(loop[i]);
        return thin.ToArray();
    }

    // ---------------------------------------------------------------- the raster

    sealed class Grid
    {
        public readonly bool[] block = new bool[W * H];
        public readonly float[] ground = Enumerable.Repeat(float.NaN, W * H).ToArray();
        public int meshes, tris, unreadable, boxed, water;

        public void FillGround()
        {
            // cells with no ground under them (under walls, the pond) take the nearest known height, so the walkers never drop at an edge
            var q = new Queue<int>();
            for (int k = 0; k < ground.Length; k++) if (!float.IsNaN(ground[k])) q.Enqueue(k);
            if (q.Count == 0) { for (int k = 0; k < ground.Length; k++) ground[k] = 0f; return; }
            while (q.Count > 0)
            {
                int k = q.Dequeue(); int i = k % W, j = k / W;
                foreach (var (di, dj) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                {
                    int a = i + di, b = j + dj;
                    if (a < 0 || b < 0 || a >= W || b >= H) continue;
                    int m = a + b * W;
                    if (!float.IsNaN(ground[m])) continue;
                    ground[m] = ground[k];
                    q.Enqueue(m);
                }
            }
        }

        /// <summary>Metres from each cell centre to the nearest blocked cell (its square), capped at 2.55 m; blocked cells and the grid's edge are 0.</summary>
        public float[] Distance(bool[] blocked)
        {
            var dist = Enumerable.Repeat(2.55f, W * H).ToArray();
            int R = Mathf.CeilToInt(2.6f / Cell);
            for (int j = 0; j < H; j++)
                for (int i = 0; i < W; i++)
                {
                    int k = i + j * W;
                    bool b = blocked[k] || i == 0 || j == 0 || i == W - 1 || j == H - 1;
                    if (!b) continue;
                    dist[k] = 0f;
                    // only the edge of a blocked area matters
                    bool edge = false;
                    for (int dj = -1; dj <= 1 && !edge; dj++)
                        for (int di = -1; di <= 1; di++)
                        {
                            int a = i + di, c = j + dj;
                            if (a < 0 || c < 0 || a >= W || c >= H) continue;
                            if (!blocked[a + c * W]) { edge = true; break; }
                        }
                    if (!edge) continue;
                    for (int c = Mathf.Max(0, j - R); c <= Mathf.Min(H - 1, j + R); c++)
                        for (int a = Mathf.Max(0, i - R); a <= Mathf.Min(W - 1, i + R); a++)
                        {
                            float dx = Mathf.Max(0f, Mathf.Abs(a - i) * Cell - Cell * 0.5f), dz = Mathf.Max(0f, Mathf.Abs(c - j) * Cell - Cell * 0.5f);
                            float dd = Mathf.Sqrt(dx * dx + dz * dz);
                            int m = a + c * W;
                            if (dd < dist[m]) dist[m] = dd;
                        }
                }
            for (int k = 0; k < dist.Length; k++) if (blocked[k]) dist[k] = 0f;
            return dist;
        }
    }

    static bool CellOf(float x, float z, out int i, out int j)
    {
        i = Mathf.FloorToInt((x - X0) / Cell); j = Mathf.FloorToInt((z - Z0) / Cell);
        return i >= 0 && j >= 0 && i < W && j < H;
    }
    static Vector3 Centre(int i, int j) { return V(X0 + (i + 0.5f) * Cell, 0, Z0 + (j + 0.5f) * Cell); }

    static void Raster(Scene scene, Grid g)
    {
        var area = new Bounds(V((X0 + X0 + W * Cell) / 2f, 0, (Z0 + Z0 + H * Cell) / 2f), V(W * Cell, 400f, H * Cell));
        foreach (var r in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            if (!r.enabled || r.gameObject.scene != scene) continue;
            if (r.name.StartsWith("Text_", StringComparison.Ordinal) || r.name == "ContactShadow12" || r.name == "Pool") continue;
            if (r.GetComponent("TMP_Text") != null || r.GetComponent("TextMeshPro") != null) continue;
            if (r.transform.root.name == "Lighting12") continue;
            var mf = r.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) continue;
            Bounds b = r.bounds;
            if (!b.Intersects(area)) continue;
            bool water = r.sharedMaterials.Any(m => m != null && m.name.IndexOf("water", StringComparison.OrdinalIgnoreCase) >= 0);
            if (!water && b.min.y > BodyHi) continue;
            if (water) g.water++;
            Vector3[] v; int[] t;
            if (!Read(mf.sharedMesh, out v, out t))
            {
                g.unreadable++;
                // last resort: a small thing at body height blocks its footprint
                if (b.max.y >= BodyLo && b.min.y <= BodyHi && b.size.x < 6f && b.size.z < 6f) { Rect(g, b.min.x, b.min.z, b.max.x, b.max.z); g.boxed++; }
                continue;
            }
            g.meshes++;
            Matrix4x4 m = r.localToWorldMatrix;
            for (int k = 0; k < v.Length; k++) v[k] = m.MultiplyPoint3x4(v[k]);
            for (int k = 0; k + 2 < t.Length; k += 3) { Tri(g, v[t[k]], v[t[k + 1]], v[t[k + 2]], water); g.tris++; }
        }
        s_Log.Add("meshes=" + g.meshes + " tris=" + g.tris + " unreadable=" + g.unreadable + " boxed=" + g.boxed + " water=" + g.water);
    }

    static bool Read(Mesh mesh, out Vector3[] v, out int[] t)
    {
        v = null; t = null;
        try { v = mesh.vertices; t = mesh.triangles; } catch (Exception) { v = null; }
        if (v != null && v.Length > 0 && t != null && t.Length > 0) return true;
        try
        {
            using (var arr = Mesh.AcquireReadOnlyMeshData(mesh))
            {
                var md = arr[0];
                var nv = new NativeArray<Vector3>(md.vertexCount, Allocator.Temp);
                md.GetVertices(nv);
                v = nv.ToArray(); nv.Dispose();
                var idx = new List<int>();
                for (int s = 0; s < md.subMeshCount; s++)
                {
                    var sm = md.GetSubMesh(s);
                    var ni = new NativeArray<int>(sm.indexCount, Allocator.Temp);
                    md.GetIndices(ni, s);
                    idx.AddRange(ni); ni.Dispose();
                }
                t = idx.ToArray();
            }
        }
        catch (Exception) { v = null; t = null; }
        return v != null && v.Length > 0 && t != null && t.Length > 0;
    }

    static void Tri(Grid g, Vector3 a, Vector3 b, Vector3 c, bool water)
    {
        float ymin = Mathf.Min(a.y, Mathf.Min(b.y, c.y)), ymax = Mathf.Max(a.y, Mathf.Max(b.y, c.y));
        if (water) { Fill(g, new List<Vector3> { a, b, c }, true, false); return; }
        Vector3 n = Vector3.Cross(b - a, c - a);
        float len = n.magnitude;
        if (len < 1e-8f) return;
        bool flat = Mathf.Abs(n.y) > 0.6f * len;
        if (flat && ymax <= BodyLo + 0.02f && ymin > -0.6f) GroundTri(g, a, b, c, n);
        if (ymax < BodyLo || ymin > BodyHi) return;
        // the part of the triangle between knee and head height, seen from above
        var poly = Clip(new List<Vector3> { a, b, c }, BodyLo, true);
        poly = Clip(poly, BodyHi, false);
        if (poly.Count < 2) return;
        Fill(g, poly, true, true);
    }

    static List<Vector3> Clip(List<Vector3> poly, float y, bool keepAbove)
    {
        var o = new List<Vector3>();
        for (int i = 0; i < poly.Count; i++)
        {
            Vector3 p = poly[i], q = poly[(i + 1) % poly.Count];
            bool pin = keepAbove ? p.y >= y : p.y <= y, qin = keepAbove ? q.y >= y : q.y <= y;
            if (pin) o.Add(p);
            if (pin != qin) { float u = (y - p.y) / (q.y - p.y); o.Add(Vector3.Lerp(p, q, u)); }
        }
        return o;
    }

    /// <summary>Marks the cells a polygon covers (seen from above): the cells whose centre is inside it and, with edges, every cell its outline crosses.</summary>
    static void Fill(Grid g, List<Vector3> poly, bool inside, bool edges)
    {
        float x0 = float.MaxValue, x1 = float.MinValue, z0 = float.MaxValue, z1 = float.MinValue;
        foreach (var p in poly) { x0 = Mathf.Min(x0, p.x); x1 = Mathf.Max(x1, p.x); z0 = Mathf.Min(z0, p.z); z1 = Mathf.Max(z1, p.z); }
        if (x1 < X0 || z1 < Z0 || x0 > X0 + W * Cell || z0 > Z0 + H * Cell) return;
        if (edges || (x1 - x0) < Cell || (z1 - z0) < Cell)
            for (int i = 0; i < poly.Count; i++)
            {
                Vector3 p = poly[i], q = poly[(i + 1) % poly.Count];
                float l = new Vector2(q.x - p.x, q.z - p.z).magnitude;
                int n = Mathf.Max(1, Mathf.CeilToInt(l / (Cell * 0.4f)));
                for (int k = 0; k <= n; k++)
                {
                    Vector3 s = Vector3.Lerp(p, q, k / (float)n);
                    if (CellOf(s.x, s.z, out int ci, out int cj)) g.block[ci + cj * W] = true;
                }
            }
        if (!inside || poly.Count < 3) return;
        int ia = Mathf.Max(0, Mathf.FloorToInt((x0 - X0) / Cell)), ib = Mathf.Min(W - 1, Mathf.FloorToInt((x1 - X0) / Cell));
        int ja = Mathf.Max(0, Mathf.FloorToInt((z0 - Z0) / Cell)), jb = Mathf.Min(H - 1, Mathf.FloorToInt((z1 - Z0) / Cell));
        for (int j = ja; j <= jb; j++)
            for (int i = ia; i <= ib; i++)
            {
                if (g.block[i + j * W]) continue;
                Vector3 c = Centre(i, j);
                if (Inside(poly, c.x, c.z)) g.block[i + j * W] = true;
            }
    }

    static bool Inside(List<Vector3> poly, float x, float z)
    {
        int sign = 0;
        for (int i = 0; i < poly.Count; i++)
        {
            Vector3 p = poly[i], q = poly[(i + 1) % poly.Count];
            float cr = (q.x - p.x) * (z - p.z) - (q.z - p.z) * (x - p.x);
            if (Mathf.Abs(cr) < 1e-7f) continue;
            int s = cr > 0 ? 1 : -1;
            if (sign == 0) sign = s; else if (s != sign) return false;
        }
        return sign != 0;
    }

    static void GroundTri(Grid g, Vector3 a, Vector3 b, Vector3 c, Vector3 n)
    {
        float x0 = Mathf.Min(a.x, Mathf.Min(b.x, c.x)), x1 = Mathf.Max(a.x, Mathf.Max(b.x, c.x));
        float z0 = Mathf.Min(a.z, Mathf.Min(b.z, c.z)), z1 = Mathf.Max(a.z, Mathf.Max(b.z, c.z));
        int ia = Mathf.Max(0, Mathf.FloorToInt((x0 - X0) / Cell)), ib = Mathf.Min(W - 1, Mathf.FloorToInt((x1 - X0) / Cell));
        int ja = Mathf.Max(0, Mathf.FloorToInt((z0 - Z0) / Cell)), jb = Mathf.Min(H - 1, Mathf.FloorToInt((z1 - Z0) / Cell));
        if (ia > ib || ja > jb) return;
        var poly = new List<Vector3> { a, b, c };
        for (int j = ja; j <= jb; j++)
            for (int i = ia; i <= ib; i++)
            {
                Vector3 p = Centre(i, j);
                if (!Inside(poly, p.x, p.z)) continue;
                float y = a.y - (n.x * (p.x - a.x) + n.z * (p.z - a.z)) / n.y;
                int k = i + j * W;
                if (float.IsNaN(g.ground[k]) || y > g.ground[k]) g.ground[k] = y;
            }
    }

    static void Rect(Grid g, float x0, float z0, float x1, float z1)
    {
        for (float z = z0; z <= z1 + 1e-4f; z += Cell * 0.5f)
            for (float x = x0; x <= x1 + 1e-4f; x += Cell * 0.5f)
                if (CellOf(x, z, out int i, out int j)) g.block[i + j * W] = true;
    }

    static void Disc(Grid g, Vector3 c, float r)
    {
        for (float z = c.z - r; z <= c.z + r; z += Cell * 0.5f)
            for (float x = c.x - r; x <= c.x + r; x += Cell * 0.5f)
                if ((x - c.x) * (x - c.x) + (z - c.z) * (z - c.z) <= r * r && CellOf(x, z, out int i, out int j)) g.block[i + j * W] = true;
    }

    /// <summary>Nothing outside the walkable box is hers.</summary>
    static void Limit(Grid g)
    {
        for (int j = 0; j < H; j++)
            for (int i = 0; i < W; i++)
            {
                Vector3 c = Centre(i, j);
                if (c.x < WalkX0 || c.x > WalkX1 || c.z < WalkZ0 || c.z > WalkZ1) g.block[i + j * W] = true;
            }
    }

    static bool[] Flood(float[] d, Vector3 from, float clear)
    {
        var seen = new bool[W * H];
        if (!CellOf(from.x, from.z, out int si, out int sj)) return seen;
        var q = new Queue<int>();
        int s0 = si + sj * W;
        seen[s0] = true; q.Enqueue(s0);
        while (q.Count > 0)
        {
            int k = q.Dequeue(); int i = k % W, j = k / W;
            foreach (var (di, dj) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
            {
                int a = i + di, b = j + dj;
                if (a < 0 || b < 0 || a >= W || b >= H) continue;
                int m = a + b * W;
                if (seen[m] || d[m] < clear) continue;
                seen[m] = true; q.Enqueue(m);
            }
        }
        return seen;
    }

    /// <summary>The reached cells grown by n cells into cells that are not blocked.</summary>
    static bool[] Grow(bool[] blocked, bool[] reach, int n)
    {
        var o = (bool[])reach.Clone();
        for (int step = 0; step < n; step++)
        {
            var next = (bool[])o.Clone();
            for (int j = 0; j < H; j++)
                for (int i = 0; i < W; i++)
                {
                    int k = i + j * W;
                    if (!o[k]) continue;
                    foreach (var (di, dj) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                    {
                        int a = i + di, b = j + dj;
                        if (a < 0 || b < 0 || a >= W || b >= H) continue;
                        int m = a + b * W;
                        if (!blocked[m]) next[m] = true;
                    }
                }
            o = next;
        }
        return o;
    }

    /// <summary>The distance field at a point (bilinear, as Hub12Walk reads it).</summary>
    static float Sample(float[] d, Vector3 p)
    {
        float fx = (p.x - X0) / Cell - 0.5f, fz = (p.z - Z0) / Cell - 0.5f;
        int i = Mathf.FloorToInt(fx), j = Mathf.FloorToInt(fz);
        float tx = fx - i, tz = fz - j;
        Func<int, int, float> D = (a, b) => a < 0 || b < 0 || a >= W || b >= H ? 0f : d[a + b * W];
        return Mathf.Lerp(Mathf.Lerp(D(i, j), D(i + 1, j), tx), Mathf.Lerp(D(i, j + 1), D(i + 1, j + 1), tx), tz);
    }

    static float Ground(Grid g, Vector3 p)
    {
        if (!CellOf(p.x, p.z, out int i, out int j)) return 0f;
        float y = g.ground[i + j * W];
        return float.IsNaN(y) ? 0f : Mathf.Clamp(y, -0.5f, 2.0f);
    }

    /// <summary>The nearest point to <paramref name="want"/> (within <paramref name="reach"/> metres) at least <paramref name="clear"/> metres from anything; the point itself when none is.</summary>
    static Vector3 FreeNear(float[] d, Vector3 want, float clear, float reach, bool[] only = null)
    {
        if (Sample(d, want) >= clear && (only == null || (CellOf(want.x, want.z, out int wi, out int wj) && only[wi + wj * W]))) return V(want.x, 0, want.z);
        Vector3 best = V(want.x, 0, want.z); float bestD = float.MaxValue;
        int r = Mathf.CeilToInt(reach / Cell);
        CellOf(want.x, want.z, out int ci, out int cj);
        for (int j = cj - r; j <= cj + r; j++)
            for (int i = ci - r; i <= ci + r; i++)
            {
                if (i < 0 || j < 0 || i >= W || j >= H) continue;
                Vector3 c = Centre(i, j);
                float dd = (c - V(want.x, 0, want.z)).sqrMagnitude;
                if (dd >= bestD || dd > reach * reach || Sample(d, c) < clear || (only != null && !only[i + j * W])) continue;
                bestD = dd; best = c;
            }
        if (bestD == float.MaxValue) Debug.LogWarning("[hub12] nothing clear near " + P(want));
        return best;
    }

    static byte[] Bytes(float[] d, Grid g)
    {
        var b = new byte[W * H * 2];
        for (int k = 0; k < W * H; k++)
        {
            b[k] = (byte)Mathf.Clamp(Mathf.RoundToInt(d[k] * 100f), 0, 255);
            float y = float.IsNaN(g.ground[k]) ? 0f : g.ground[k];
            b[W * H + k] = (byte)Mathf.Clamp(Mathf.RoundToInt((y + 0.5f) * 100f), 0, 255);
        }
        return b;
    }

    /// <summary>A picture of the mask for checking by eye (not an asset): blocked dark red, unreachable grey, free from dark to light green by clearance, raised ground bluer.</summary>
    static void Picture(string path, float[] d, Grid g, bool[] block2)
    {
        var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
        var px = new Color32[W * H];
        for (int k = 0; k < W * H; k++)
        {
            float y = float.IsNaN(g.ground[k]) ? 0f : g.ground[k];
            if (g.block[k]) px[k] = new Color32(120, 30, 30, 255);
            else if (block2[k]) px[k] = new Color32(90, 90, 90, 255);
            else
            {
                byte v = (byte)Mathf.Clamp(60 + d[k] * 70f, 0, 255);
                px[k] = new Color32((byte)(v / 3), v, (byte)Mathf.Clamp(v / 3 + y * 600f, 0, 255), 255);
            }
        }
        tex.SetPixels32(px);
        void Mark(Vector3 p, Color32 c) { if (CellOf(p.x, p.z, out int i, out int j)) for (int a = -2; a <= 2; a++) for (int b = -2; b <= 2; b++) { int x = i + a, z = j + b; if (x >= 0 && z >= 0 && x < W && z < H) tex.SetPixel(x, z, c); } }
        foreach (var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
        {
            if (t.name.StartsWith(ShopDoors.Prefix, StringComparison.Ordinal)) Mark(t.position, new Color32(255, 220, 0, 255));
            else if (t.name == "Stand") Mark(t.position, new Color32(255, 140, 0, 255));
            else if (t.name == "PlayerSpawn" || t.name == "ExitSpot") Mark(t.position, new Color32(255, 255, 255, 255));
            else if (t.GetComponent<Hub12Wardrobe>() != null) Mark(t.position, new Color32(255, 0, 255, 255));
            else if (t.name.EndsWith("_Spot", StringComparison.Ordinal)) Mark(t.position, new Color32(0, 200, 255, 255));
            else if (t.GetComponent<Townsperson>() != null)
                foreach (var q in t.GetComponent<Townsperson>().path) if (CellOf(q.x, q.z, out int i, out int j)) tex.SetPixel(i, j, new Color32(255, 80, 255, 255));
        }
        tex.Apply();
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
        File.WriteAllBytes(path, tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
    }
}
