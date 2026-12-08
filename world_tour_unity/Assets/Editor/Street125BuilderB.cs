// Stage 12.5 (STREETB): the extra streets of the club, the theater, the arena and the festival, each its own small scene Assets/World/Scenes/Street125_<venue>.unity, built from an
// empty scene (nothing live is opened or copied). The venue's own palette, materials and building language (the V12B kit: rounded geometry merged per material, PBR sets from
// Art12/Textures, lit-window facades, baked lamps, one HDRI, a post profile) carried on for about 42 m of street, a second store front (a stall that opens the wardrobe),
// one or two crew who give gigs, and the gameplay contract of a shop interior (WorldPlace.interior = "street125_<venue>"; see D:/repos/scratchbuild/streeta/FORMAT.md).
// Output: Assets/World/Art125/Streets/B/{Meshes,Materials,Materials/Fast,Textures,Settings} (moved there from the kit's folders after each run), the scenes and their lightmaps
// beside them. Nothing under Art12 or any other worker's folder is changed.
//
//   Unity.exe -batchmode -projectPath world_tour_unity -buildTarget WebGL -executeMethod Street125B.CreateAll [-streetsB club,theater] [-noBake] [-thenPreview -previewOut <dir>]
//   Street125B.Preview (stills only), Street125B.Clear (the lens wall grids into Assets/World/Art125/Streets/B/Cam125B.asset)
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using WorldTour.World;
using WorldTour.World.Gameplay;
using static V12B;

public static partial class Street125B
{
    public const string Out = "Assets/World/Art125/Streets/B";
    public static readonly string[] Ids = { "club", "theater", "arena", "festival" };
    public static string ScenePathOf(string id) { return "Assets/World/Scenes/Street125_" + id + ".unity"; }
    static string Pre(string id) { return id == "club" ? "sbc" : id == "theater" ? "sbt" : id == "arena" ? "sba" : "sbf"; }
    static string PlaceOf(string id) { return "s125b_" + id; }

    // the shared frame of every street: the street runs along x, the shops are on the north side (their fronts face -z, the camera side)
    public const float XMin = -23f, XMax = 23f;
    public const float ZFront = 5.2f;                 // the plane of the shop fronts
    public const float ZWalkN = 1.6f, ZWalkS = -4.2f; // north sidewalk starts at 1.6, the road lies between, the south sidewalk begins below -4.2
    public static readonly Vector3 Arrive = new Vector3(-16.5f, 0f, -0.5f), Leave = new Vector3(-19.8f, 0f, 0.6f);

    static string Arg2(string n) { return Arg(n); }

    static IEnumerable<string> Chosen()
    {
        string only = Arg("-streetsB");
        return string.IsNullOrEmpty(only) ? Ids : Ids.Where(i => only.Split(',').Contains(i));
    }

    public static void CreateAll() { Run("Street125B.CreateAll", () => { foreach (string id in Chosen()) Build(id, !Flag("-noBake")); if (Flag("-thenPreview")) Stills(); }); }
    public static void Preview() { Run("Street125B.Preview", Stills); }
    public static void Clear() { Run("Street125B.Clear", MeasureAll); }

    // ---------------------------------------------------------------- shared state of one build

    static readonly List<(Vector3 p, Color c, float i, float r)> s_Lights = new List<(Vector3, Color, float, float)>();
    static void L(Vector3 p, Color c, float intensity, float range) { s_Lights.Add((p, c, intensity, range)); }
    static Transform s_Blocks;
    static Transform s_Hero;
    static int s_Crew;

    /// <summary>A round blocker on the ground (a lamp, a planter, a stall): the walk pushes out of it.</summary>
    static void Block(float x, float z, float r)
    {
        var g = new GameObject("Block"); g.transform.SetParent(s_Blocks, false); g.transform.position = new Vector3(x, 0f, z);
        g.AddComponent<Obstacle>().radius = r;
    }
    /// <summary>A rectangular keep-out (a wall of buildings, a row of cars): x0..x1, z0..z1.</summary>
    static void KeepOut(string name, float x0, float x1, float z0, float z1)
    {
        var g = new GameObject(name); g.transform.SetParent(s_Blocks, false);
        g.transform.position = new Vector3((x0 + x1) / 2f, 0f, (z0 + z1) / 2f);
        g.transform.localScale = new Vector3(Mathf.Abs(x1 - x0), 1f, Mathf.Abs(z1 - z0));
        g.AddComponent<KeepOutBox>();
    }
    /// <summary>A line of round blockers along a segment (a car, a market stall's counter).</summary>
    static void BlockLine(float x0, float z0, float x1, float z1, float r)
    {
        float len = Mathf.Sqrt((x1 - x0) * (x1 - x0) + (z1 - z0) * (z1 - z0));
        int n = Mathf.Max(1, Mathf.CeilToInt(len / (r * 1.4f)));
        for (int i = 0; i <= n; i++) Block(Mathf.Lerp(x0, x1, i / (float)n), Mathf.Lerp(z0, z1, i / (float)n), r);
    }

    // ---------------------------------------------------------------- one street

    static void Build(string id, bool bake)
    {
        ResetMaterials(); s_Lights.Clear(); s_Crew = 0;
        string path = ScenePathOf(id);
        if (File.Exists(path)) AssetDatabase.DeleteAsset(path);
        string lm = "Assets/World/Scenes/Street125_" + id;
        if (AssetDatabase.IsValidFolder(lm)) AssetDatabase.DeleteAsset(lm);
        var t0 = DateTime.Now;
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var world = new GameObject("World").transform;
        s_Hero = new GameObject("Street125_" + id).transform; s_Hero.SetParent(world, false);
        s_Blocks = new GameObject("Blockers").transform; s_Blocks.SetParent(world, false);

        // the walls of the walk: the street strip only (z -5.4 to 4.5 between the south sidewalk's edge and the shop fronts), out to the bounds
        KeepOut("KeepOut_South", -40f, 40f, -30f, -5.4f);
        KeepOut("KeepOut_North", -40f, 40f, 4.6f, 30f);

        Camera cam = Contract(id);
        switch (id)
        {
            case "club": BuildClub(); break;
            case "theater": BuildTheater(); break;
            case "arena": BuildArena(); break;
            default: BuildFestival(); break;
        }
        Blobs(BlobMaterial());
        var rig = Lighting12(id);
        var lg = new GameObject("BakedLamps12").transform; lg.SetParent(rig.lights, false);
        foreach (var l in s_Lights) Point(lg, l.p, l.c, l.i, l.r);

        SaveScene(scene, path);
        if (bake) Bake(rig, PlaceOf(id), scene, path);
        SaveScene(scene, path);
        FinishMine(id);
        int renderers = UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;
        Debug.Log("WT_STREET125B_BUILD street=" + id + " verts=" + Verts + " renderers=" + renderers + " materials=" + Sets.Count + " lamps=" + s_Lights.Count
            + " lightmaps=" + LightmapSettings.lightmaps.Length + " baked=" + bake + " seconds=" + (DateTime.Now - t0).TotalSeconds.ToString("0"));
    }

    // ---------------------------------------------------------------- the gameplay contract (as an interior has it, FORMAT.md section 1)

    static Camera Contract(string id)
    {
        var spawn = new GameObject("PlayerSpawn"); spawn.transform.position = Arrive; spawn.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
        var info = new GameObject("PlaceInfo").AddComponent<WorldPlace>();
        info.placeId = id; info.interior = "street125_" + id;

        var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.Skybox; cam.fieldOfView = 44f; cam.nearClipPlane = 0.5f; cam.farClipPlane = 260f;
        camGo.AddComponent<AudioListener>();
        var data = camGo.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
        if (data == null) data = camGo.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
        data.renderPostProcessing = true; data.renderShadows = true; data.antialiasing = UnityEngine.Rendering.Universal.AntialiasingMode.None;

        var player = new GameObject("Player").transform;
        player.position = Arrive; player.rotation = Quaternion.Euler(0f, 90f, 0f);
        var star = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(WorldArtBuilder.StarPrefab), player);
        star.transform.localPosition = Vector3.zero;
        var pc = player.gameObject.AddComponent<PlayerController>();
        pc.cam = cam; pc.animator = star.GetComponent<Animator>(); pc.bounds = 22f;
        var click = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        click.name = "ClickMarker";
        UnityEngine.Object.DestroyImmediate(click.GetComponent<Collider>());
        click.transform.position = new Vector3(0, 0.03f, 0); click.transform.localScale = new Vector3(0.7f, 0.02f, 0.7f);
        var cmr = click.GetComponent<MeshRenderer>();
        cmr.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(WorldArtBuilder.MatDir + "/click_marker.mat");
        cmr.shadowCastingMode = ShadowCastingMode.Off;
        click.SetActive(false);
        pc.marker = click.transform;

        var dogGo = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(WorldArtBuilder.RiffPrefab));
        dogGo.name = "Riff";
        dogGo.transform.position = new Vector3(-17.9f, 0f, -1.7f);
        dogGo.GetComponent<DogFollower>().target = player;

        var follow = camGo.AddComponent<FollowCamera>();
        follow.target = player; follow.offset = new Vector3(0f, 6.6f, -11.4f); follow.tiltUp = 9f; follow.lead = 1.2f; follow.clearRadius = 0.9f;
        follow.fadeOnly = new[] { "Fade12_" }; follow.fadeOccluders = false;   // nothing in a street fades: the south side stays low, the rest is behind or beside her
        cam.transform.position = player.position + follow.offset;
        cam.transform.rotation = Quaternion.LookRotation(-follow.offset, Vector3.up);

        var st = new GameObject("SpikeStatus").AddComponent<SpikeStatus>();
        st.player = player; st.dog = dogGo.transform;
        return cam;
    }

    /// <summary>A crew member (the live crew prefab and the talk marker, as PlaceKit.Populate makes them) at x, z, facing the camera; Char12Live dresses them at run time.</summary>
    static void Crew(float x, float z, float yaw)
    {
        s_Crew++;
        var root = new GameObject("Crew_" + s_Crew).transform;
        root.position = new Vector3(x, 0f, z);
        var crew = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(WorldArtBuilder.CrewPrefabs[(s_Crew - 1) % WorldArtBuilder.CrewPrefabs.Length]), root);
        crew.transform.localPosition = Vector3.zero; crew.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        var mk = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(WorldArtBuilder.MarkerPrefab), root);
        mk.transform.localPosition = new Vector3(0f, 3.65f, 0f);
        Block(x, z, 0.45f);
    }

    /// <summary>The second store front's door-mat spot: an empty "Stall125_wardrobe" with a "Stand" child where she stops (Street125Stall opens the wardrobe from it).</summary>
    static void StallSpot(float x, float z, string label)
    {
        var g = new GameObject("Stall125_wardrobe").transform;
        g.position = new Vector3(x, 0f, z);
        var tag = new GameObject("Label_" + label.Replace(' ', '_')).transform; tag.SetParent(g, false);
        var stand = new GameObject("Stand").transform; stand.SetParent(g, false); stand.localPosition = new Vector3(0f, 0f, -1.4f);
        g.gameObject.AddComponent<Street125StallMark>().label = label;
    }

    // ---------------------------------------------------------------- light, shared by the four

    sealed class Spec
    {
        public string sky; public float skyExp, skyRot; public Color skyTint;
        public Color sun; public float sunI; public Vector3 sunEuler; public float shadow;
        public Color fog; public float fogA, fogB;
        public string postName; public float exp, contrast, sat, wbT, wbTint; public Vector4 shadows, highs; public float bloomT, bloomI, vig; public Color filter;
        public Vector3 reflectSize = new Vector3(60f, 14f, 36f);
    }

    static Rig Lighting12(string id)
    {
        Spec s = SpecOf(id);
        var cube = HdriCube(Slice12Kit.HdriDir + "/" + s.sky);
        var sky = Sky("v12_" + Pre(id) + "_sky", cube, s.skyExp, s.skyRot, s.skyTint);
        var post = Profile(Pre(id) + "_post", s.exp, s.contrast, s.sat, s.wbT, s.wbTint, s.shadows, s.highs, s.bloomT, s.bloomI, s.vig, s.filter);
        var rig = MakeLighting(s.sun, s.sunI, s.sunEuler, s.shadow, sky, s.fog, s.fogA, s.fogB, post,
            new Bounds(new Vector3(0f, 0f, 0f), new Vector3(46f, 4f, 12f)), new Vector3(0f, 3f, 0f), s.reflectSize);
        if (rig.probe != null) rig.probe.resolution = 32;   // download trim (round 2): a small cube is enough for the street's soft reflections
        return rig;
    }

    static Spec SpecOf(string id)
    {
        switch (id)
        {
            case "club":
                return new Spec { sky = "sky_night.hdr", skyExp = 0.85f, skyRot = 40f, skyTint = new Color(0.78f, 0.72f, 1f), sun = new Color(0.6f, 0.62f, 1f), sunI = 1.5f, sunEuler = new Vector3(44f, 40f, 0f), shadow = 0.75f,
                    fog = new Color(0.16f, 0.1f, 0.28f), fogA = 40f, fogB = 240f, postName = "Club", exp = 0.3f, contrast = 14f, sat = 20f, wbT = -6f, wbTint = 10f,
                    shadows = new Vector4(0.8f, 0.78f, 1.25f, 0f), highs = new Vector4(1.1f, 0.95f, 1.1f, 0f), bloomT = 0.8f, bloomI = 0.9f, vig = 0.3f, filter = new Color(1f, 0.95f, 1f) };
            case "theater":
                return new Spec { sky = "sky_sunset.hdr", skyExp = 0.8f, skyRot = 200f, skyTint = new Color(0.95f, 0.88f, 1f), sun = new Color(1f, 0.6f, 0.36f), sunI = 1.9f, sunEuler = new Vector3(22f, 12f, 0f), shadow = 0.85f,
                    fog = new Color(0.69f, 0.41f, 0.54f), fogA = 50f, fogB = 260f, postName = "Theater", exp = -0.1f, contrast = 14f, sat = 14f, wbT = 10f, wbTint = 6f,
                    shadows = new Vector4(0.8f, 0.8f, 1.15f, 0f), highs = new Vector4(1.12f, 0.98f, 0.84f, 0f), bloomT = 0.9f, bloomI = 0.7f, vig = 0.3f, filter = new Color(1f, 0.96f, 0.98f) };
            case "arena":
                return new Spec { sky = "sky_night.hdr", skyExp = 0.7f, skyRot = 110f, skyTint = new Color(0.7f, 0.78f, 1f), sun = new Color(0.55f, 0.65f, 1f), sunI = 1.3f, sunEuler = new Vector3(48f, 30f, 0f), shadow = 0.7f,
                    fog = new Color(0.1f, 0.12f, 0.3f), fogA = 40f, fogB = 220f, postName = "Arena", exp = 0.45f, contrast = 14f, sat = 14f, wbT = -8f, wbTint = 8f,
                    shadows = new Vector4(0.82f, 0.84f, 1.22f, 0f), highs = new Vector4(1.05f, 0.98f, 1.1f, 0f), bloomT = 0.85f, bloomI = 1.0f, vig = 0.3f, filter = Color.white };
            default:
                return new Spec { sky = "sky_morning.hdr", skyExp = 1.25f, skyRot = 250f, skyTint = new Color(1f, 0.96f, 0.88f), sun = new Color(1f, 0.9f, 0.7f), sunI = 3.3f, sunEuler = new Vector3(40f, 66f, 0f), shadow = 0.75f,
                    fog = new Color(0.98f, 0.9f, 0.76f), fogA = 55f, fogB = 320f, postName = "Festival", exp = 0f, contrast = 8f, sat = 10f, wbT = 3f, wbTint = 2f,
                    shadows = new Vector4(0.92f, 0.9f, 1.08f, 0f), highs = new Vector4(1.04f, 1.0f, 0.94f, 0f), bloomT = 1.0f, bloomI = 0.4f, vig = 0.14f, filter = Color.white };
        }
    }

    // ---------------------------------------------------------------- housekeeping: move this street's assets into Art125/Streets/B, finish its meshes

    static void MkDir(string d)
    {
        if (AssetDatabase.IsValidFolder(d)) return;
        string parent = Path.GetDirectoryName(d).Replace('\\', '/');
        MkDir(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(d));
    }

    static int MoveAll(string fromDir, string toDir, params string[] prefixes)
    {
        MkDir(toDir);
        int n = 0;
        foreach (string guid in AssetDatabase.FindAssets("", new[] { fromDir }))
        {
            string p = AssetDatabase.GUIDToAssetPath(guid);
            if (AssetDatabase.IsValidFolder(p)) continue;
            if (Path.GetDirectoryName(p).Replace('\\', '/') != fromDir) continue;
            string f = Path.GetFileName(p);
            if (!prefixes.Any(x => f.StartsWith(x, StringComparison.Ordinal))) continue;
            string dest = toDir + "/" + f;
            if (File.Exists(dest)) AssetDatabase.DeleteAsset(dest);
            string err = AssetDatabase.MoveAsset(p, dest);
            if (!string.IsNullOrEmpty(err)) Debug.LogWarning("WT_STREET125B move " + p + ": " + err); else n++;
        }
        return n;
    }

    /// <summary>After the bake and the save: this street's meshes non-readable and compressed (as the kit does), then every asset it made moved under Art125/Streets/B.</summary>
    static void FinishMine(string id)
    {
        string pre = Pre(id);
        var needTangents = new HashSet<Mesh>();
        foreach (var r in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var mf = r.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) continue;
            foreach (var m in r.sharedMaterials) if (m != null && m.HasProperty("_BumpMap") && m.GetTexture("_BumpMap") != null) needTangents.Add(mf.sharedMesh);
        }
        int n = 0; long bytes = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:Mesh", new[] { MeshDir }))
        {
            string p = AssetDatabase.GUIDToAssetPath(guid);
            if (!Path.GetFileName(p).StartsWith("v12_" + PlaceOf(id) + "_", StringComparison.Ordinal)) continue;
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(p);
            if (mesh == null || !mesh.isReadable) continue;
            if (!needTangents.Contains(mesh) && mesh.tangents.Length > 0) mesh.tangents = null;
            var so = new SerializedObject(mesh);
            so.FindProperty("m_IsReadable").boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();
            bool wide = mesh.bounds.size.x > 60f || mesh.bounds.size.z > 60f;
            MeshUtility.SetMeshCompression(mesh, wide ? ModelImporterMeshCompression.Medium : ModelImporterMeshCompression.High);
            EditorUtility.SetDirty(mesh);
            bytes += UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(mesh);
            n++;
        }
        AssetDatabase.SaveAssets();
        int moved = MoveAll(MeshDir, Out + "/Meshes", "v12_" + PlaceOf(id) + "_");
        moved += MoveAll(MatDir, Out + "/Materials", "v12_" + pre + "_", "v12_fac_" + pre + "_");
        moved += MoveAll(MatDir + "/Fast", Out + "/Materials/Fast", "v12_" + pre + "_", "v12_fac_" + pre + "_");
        moved += MoveAll(V12B.TexOut, Out + "/Textures", "v12_" + pre + "_");
        moved += MoveAll(SetDir, Out + "/Settings", pre + "_");
        AssetDatabase.SaveAssets();
        Debug.Log("WT_STREET125B_MESHES street=" + id + " nonreadable=" + n + " runtime_mb=" + (bytes / 1048576f).ToString("0.0") + " moved=" + moved);
    }

    // ---------------------------------------------------------------- editor stills (framing checks; the review shots come from the WebGL build)

    static void Stills()
    {
        string outDir = Arg("-previewOut") ?? "Temp/street125b";
        foreach (string id in Chosen())
        {
            var views = new List<(string name, Vector3 target)>
            {
                ("arrive", Arrive), ("mid", new Vector3(-8f, 0f, 0f)), ("shop", new Vector3(-3f, 0f, 1.5f)), ("centre", new Vector3(3f, 0f, 0.5f)), ("east", new Vector3(14f, 0f, 0f)), ("south", new Vector3(0f, 0f, -4f)),
            };
            var free = new List<(string name, Vector3 pos, Vector3 euler, float fov)>
            {
                ("aerial", new Vector3(-6f, 22f, -26f), new Vector3(34f, 8f, 0f), 50f),
                ("wide", new Vector3(0f, 8f, -24f), new Vector3(10f, 0f, 0f), 58f),
            };
            Shots(ScenePathOf(id), "s125b_" + id, outDir, views.ToArray(), free.ToArray());
        }
    }

    // ---------------------------------------------------------------- the lens wall grids (Cam12ClearBuilder's measure, for these four scenes, into a Cam12Set of our own)

    static void MeasureAll()
    {
        const float Cell = 0.5f, SphereR = 0.2f, YLens = 2.5f;
        var grids = new List<Cam12Set.ClearGrid>();
        var log = new System.Text.StringBuilder();
        foreach (string id in Chosen())
        {
            var scene = EditorSceneManager.OpenScene(ScenePathOf(id), OpenSceneMode.Single);
            var added = new List<GameObject>();
            foreach (var r in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (!r.enabled || r.shadowCastingMode == ShadowCastingMode.ShadowsOnly) continue;
                if (r.bounds.max.y < 2.0f) continue;
                string root = r.transform.root.name;
                if (root == "Player" || root == "Riff" || root.StartsWith("Crew")) continue;
                if (r.name.StartsWith("Text_") || r.name.StartsWith("String")) continue;
                if (r.sharedMaterials.Length > 0 && r.sharedMaterials.All(m => m != null && m.renderQueue >= 3000)) continue;
                var mf = r.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null || r.GetComponent<Collider>() != null) continue;
                var mc = r.gameObject.AddComponent<MeshCollider>(); mc.sharedMesh = mf.sharedMesh; added.Add(r.gameObject);
            }
            float half = 22f + 10f;
            int w = Mathf.CeilToInt(2f * half / Cell), h = w;
            var grid = new Cam12Set.ClearGrid { scene = "Street125_" + id, x0 = -half, z0 = -half, cell = Cell, w = w, h = h, bits = new byte[(w * h + 7) / 8] };
            Physics.SyncTransforms();
            bool oldBack = Physics.queriesHitBackfaces; Physics.queriesHitBackfaces = true;
            int flagged = 0;
            for (int j = 0; j < h; j++)
                for (int i = 0; i < w; i++)
                {
                    float x = -half + (i + 0.5f) * Cell, z = -half + (j + 0.5f) * Cell;
                    bool solid = Physics.CheckSphere(new Vector3(x, YLens, z), SphereR);
                    if (!solid)
                    {
                        int back = 0; var o = new Vector3(x, YLens, z);
                        for (int d = 0; d < 4; d++)
                        {
                            Vector3 dir = d == 0 ? Vector3.right : d == 1 ? Vector3.left : d == 2 ? Vector3.forward : Vector3.back;
                            if (Physics.Raycast(o, dir, out RaycastHit hit, 40f) && Vector3.Dot(hit.normal, dir) > 0f) back++;
                        }
                        solid = back >= 3;
                    }
                    if (solid) { int k = i + j * w; grid.bits[k >> 3] |= (byte)(1 << (k & 7)); flagged++; }
                }
            Physics.queriesHitBackfaces = oldBack;
            foreach (var go in added) UnityEngine.Object.DestroyImmediate(go.GetComponent<MeshCollider>());
            log.AppendLine(id + " cells=" + w + "x" + h + " flagged=" + flagged + " colliders=" + added.Count);
            grids.Add(grid);
            Debug.Log("WT_STREET125B_CLEAR street=" + id + " flagged=" + flagged + " colliders=" + added.Count);
        }
        string path = Out + "/Cam125B.asset";
        MkDir(Out);
        var set = AssetDatabase.LoadAssetAtPath<Cam12Set>(path);
        if (set == null) { set = ScriptableObject.CreateInstance<Cam12Set>(); AssetDatabase.CreateAsset(set, path); }
        var keep = set.grids.Where(g => g != null && !grids.Any(n => n.scene == g.scene)).ToList();
        keep.AddRange(grids);
        set.grids = keep.ToArray();
        set.note = "STREETB: lens wall grids of Street125_club/theater/arena/festival (to be merged into Cam12Live.asset by the lead)";
        EditorUtility.SetDirty(set);
        AssetDatabase.SaveAssets();
        File.WriteAllText("D:/repos/scratchbuild/streetb/logs/clear.txt", log.ToString());
    }
}
