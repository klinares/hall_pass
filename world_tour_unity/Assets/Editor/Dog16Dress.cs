// DRESS1: dresses the dog club room "Dog bowl" (Assets/World/Dog16/Dog16.unity: the club and the ring behind it) in the Phase 12 look. Scene content only: no room code, data or test changes.
//   Unity.exe -batchmode -projectPath world_tour_unity -buildTarget WebGL -executeMethod Dog16Dress.Run [-dressBake off] [-cpuBake] [-noPeople]    (dress, bake, save; log WT_DOG16_DRESS ok=1|0; always exits)
//   Unity.exe ... -executeMethod Dog16Dress.Remove   (one step: the dressing root goes, the grey boxes come back on, lightmaps are dropped)
//   Unity.exe ... -executeMethod Dog16Dress.Bundle -bundleOut <dir>   (Dog16Builder.BuildBundle, which does NOT rebuild the scene; ends in Exit)
// Never call Dog16Builder.BuildAll after this: it rebuilds the grey scene and the dressing is gone (run Run again then).
// Kept fixed (read from the saved scene, never moved): PlayerSpawn, PlaceInfo, DoorOut, LeaderSpot, RibbonSpot, RibbonRoot, StudySpot, RingDoorSpot, RingBackSpot, RingIn, RoomIn, StewardSpot, every "Block" (Obstacle), the Dog16Room brain.
// The ribbon wall keeps its surface: a board whose face is at x = -6.90 (the runtime ribbons hang at x -6.85, y 0.8..3.0, z -7.5..-4.6).
using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using static Dress1;

public static class Dog16Dress
{
    const string ScenePath = "Assets/World/Dog16/Dog16.unity", RootName = "Dog16Dress", GreyRoot = "Dog16";
    const float H = 3.6f;   // club wall height; the club is x -7..7, z -11..-1, the ring x -9.2..9.2, z -1..11.2
    static readonly Quaternion FaceEast = Quaternion.Euler(0f, -90f, 0f), FaceWest = Quaternion.Euler(0f, 90f, 0f);

    public static void Run() { Dress1.Run("WT_DOG16_DRESS", Build); }
    public static void Remove() { Dress1.Run("WT_DOG16_DRESS_REMOVE", RemoveStep); }
    public static void Bundle() { Dress1.RunBundle("WT_DOG16_DRESS_BUNDLE", "WorldTour.World.Dog16.Editor.Dog16Builder", "BuildBundle"); }
    const string Room = "Club";

    static GameObject GreyRootGo(Scene sc) { return sc.GetRootGameObjects().FirstOrDefault(g => g.name == GreyRoot); }

    // DRESS2: back to the grey scene exactly: the dressing root goes, the grey boxes and the grey sun come back on, and the lighting is reset (no lightmaps,
    // no LightingData, no lighting folder, the grey RenderSettings and sun). Run starts from this same state every time, so one Run never sees the last one's bake.
    static void Clear(Scene sc)
    {
        foreach (var g in sc.GetRootGameObjects().Where(g => g.name == RootName).ToArray()) UnityEngine.Object.DestroyImmediate(g);
        var grey = GreyRootGo(sc);
        if (grey == null) throw new Exception("no root " + GreyRoot + " in " + ScenePath);
        SwitchBackOn(grey.transform);
        var sun = grey.transform.Find("Sun"); if (sun != null) { sun.gameObject.SetActive(true); RenderSettings.sun = sun.GetComponent<Light>(); }
        ResetSceneLighting(ScenePath);
    }

    static string RemoveStep()
    {
        var sc = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        Clear(sc);
        SaveScene(sc, ScenePath);
        RestoreLightingRefs(ScenePath);
        return "removed=1";
    }

    static string Build()
    {
        var sc = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        Clear(sc);
        var grey = GreyRootGo(sc).transform;
        var off = SwitchOff(grey, n => true);   // only direct children with a MeshRenderer: never a spot, a block, the ribbon root or the brain
        var oldSun = grey.Find("Sun"); if (oldSun != null) oldSun.gameObject.SetActive(false);
        Prepare();
        M.daylight = Paint("d1_daylight_club", "#fff3df", 0.1f, 0f, new Color(1.2f, 1.05f, 0.8f));   // DRESS2: the club's own window light (was the shared 1.9)
        var k = NewKit("dog16", RootName);
        var wall = Pbr("d1_d16_wall", "plaster", Hex(WorldTour.World.Rooms37.C("#dbe8cf", WorldTour.World.Rooms37.WallClub)), 2.5f, 0.5f, 0.5f);
        var floor = Pbr("d1_d16_floor", "wood", Hex(WorldTour.World.Rooms37.C("#d3a46f", WorldTour.World.Rooms37.FloorClub)), 2f, 0.9f, 1f);
        var grass = Pbr("d1_d16_grass", "grass", Hex("#9ccc72"), 3f, 0.7f, 0.3f);
        var sand = Pbr("d1_d16_sand", "sand", Hex("#e6d3a8"), 2.5f, 0.6f, 0.2f);
        var wain = Paint("d1_d16_wainscot", "#4a6fa5", 0.4f);
        var felt = Pbr("d1_d16_felt", "linen", Hex("#a9bbec"), 0.5f, 0.9f, 0.3f);   // DRESS2: was #44588f (black in the bake), then #7a90cc (still near black)
        var cork = Pbr("d1_d16_cork", "linen", Hex("#b98a5a"), 0.4f, 1.2f, 0.2f);
        var cloth = Pbr("d1_d16_cloth", "linen", Hex(WorldTour.World.Rooms37.C("#f4efe2", "#9fc4b4")), 0.5f, 0.9f, 0.3f);
        var fence = Paint("d1_d16_fence", "#f4f0e6", 0.4f);
        var trim = M.paintWhite;
        Shell(k, wall, floor, wain, trim);
        RingArea(k, grass, sand, fence);
        if (WorldTour.World.Rooms37.Backdrop) Rooms37Build.Horizon(k.R(M.leafB), k.R(M.leafA), k.R(M.woodDark), k.R(M.paintWhite));   // ROOMS37
        else if (WorldTour.World.Pol35Build.ClubTrees) Treeline35(k);   // POL35
        Ribbons(k, felt);
        Leader(k, trim);
        Study(k, cloth);
        Shelves(k);
        Boards(k, cork);
        DogCorners(k);
        Agility(k);
        Surround(k, -9.5f, 9.5f, -11.3f, 11.5f);
        Person(k, "Folk12_Mom", V(-1.5f, 0, -3.8f), 180f);
        Lighting(k, V(-9f, 0, -10.8f), V(9f, 0, 11f), 35f, 2.4f, 1.3f, Room);
        BakedPoint(k, V(-6.0f, 3.0f, -6.0f), new Color(1f, 0.85f, 0.6f), 1.4f, 4.5f);
        BakedPoint(k, V(0f, 2.8f, -9.0f), new Color(1f, 0.88f, 0.7f), 1.2f, 6f);
        BakedPoint(k, V(6.0f, 2.8f, -2.4f), new Color(1f, 0.88f, 0.7f), 1.0f, 4f);
        BulbString(k, V(-8.8f, 2.6f, 10.5f), V(8.8f, 2.6f, 10.5f), 14, 0.35f, 5);
        k.Flush();
        Rooms37Build.NearWall(new Rooms37Build.Spec   // ROOMS37: the club's south wall
        {
            Parent = k.Dress, Prefix = "d1_dog16_nw37", MeshDir = MeshDir, FaceZ = -11.0f, XMin = -7f, XMax = 7f, Height = H, FarZ = -1f,
            WindowX = new[] { -4.1f, 4.1f }, WindowWidth = 3.4f, Sill = 0.9f, Head = 2.9f, DoorHeight = 2.6f, Wall = wall, Wain = wain, Trim = trim, Door = wain,
            Glass = M.daylight, Brass = M.brass, Beam = M.woodDark, Art = M.F(5), Art2 = M.F(3), Pot = M.terracotta, LeafA = M.leafA, LeafB = M.leafB, Wood = M.woodDark,
        });
        BakeAndSave(sc, ScenePath);
        int meshes = FinishMeshes();
        int rend = k.Dress.GetComponentsInChildren<Renderer>(true).Length;
        return "vertices=" + k.Vertices + " renderers=" + rend + " lamps=" + k.Lamps + " greyOff=" + off.Count + " meshes=" + meshes;
    }

    // ---------------------------------------------------------------- the club shell

    static void Shell(Kit k, Material wall, Material floor, Material wain, Material trim)
    {
        float x0 = -7f, x1 = 7f, z0 = -11f, z1 = -1f;
        Box(k.R(floor, true), V(0, -0.06f, (z0 + z1) * 0.5f), V(14.4f, 0.12f, 10.4f), 0f);
        // west wall (the ribbon wall): one window at the south end; east wall: one window at the south end, the noticeboard and the shelves fill the rest
        SideWall(k, wall, x0, -1f, 0.3f, H, z0 - 0.3f, z1 + 0.1f, new[] { -9.8f }, 1.4f, 1.0f, 2.9f);
        SideWall(k, wall, x1, 1f, 0.3f, H, z0 - 0.3f, z1 + 0.1f, new[] { -9.8f }, 1.4f, 1.0f, 2.9f);
        WindowX(k, x0, -1f, -9.8f, 1.4f, 1.0f, 2.9f, trim);
        WindowX(k, x1, 1f, -9.8f, 1.4f, 1.0f, 2.9f, trim);
        // the north divider (z = -1) stays low so the camera sees over it into the ring: a wainscot-high wall with a wooden top rail and the doorway posts (x 2.1..3.9)
        Box(k.R(wall, true), V(-2.4f, 0.7f, -1f), V(9.2f, 1.4f, 0.2f), 0f);
        Box(k.R(wall, true), V(5.5f, 0.7f, -1f), V(3.4f, 1.4f, 0.2f), 0f);
        Box(k.R(M.woodDark, true), V(-2.4f, 1.43f, -1f), V(9.3f, 0.06f, 0.3f), 0.02f);
        Box(k.R(M.woodDark, true), V(5.5f, 1.43f, -1f), V(3.5f, 0.06f, 0.3f), 0.02f);
        foreach (float x in new[] { 2.1f, 3.9f }) Box(k.R(M.woodDark, true), V(x, 1.1f, -1f), V(0.2f, 2.2f, 0.3f), 0.03f, null, 2);
        Box(k.R(M.woodDark, true), V(3.0f, 2.3f, -1f), V(2.0f, 0.2f, 0.3f), 0.04f, null, 2);
        Box(k.R(wall, true), V(0, 0.05f, -1.15f), V(14f, 0.1f, 0.05f), 0f);
        // wainscot (blue) with raised panels on the west and east walls and on the south of the divider
        var wa = k.R(wain, true); var tr = k.R(trim, true);
        Box(wa, V(x0 + 0.02f, 0.55f, -6f), V(0.04f, 1.1f, 10f), 0f);
        Box(wa, V(x1 - 0.02f, 0.55f, -6f), V(0.04f, 1.1f, 10f), 0f);
        for (float z = -10.4f; z <= -1.4f; z += 1.2f) { Box(wa, V(x0 + 0.05f, 0.58f, z), V(0.03f, 0.62f, 0.9f), 0.01f); Box(wa, V(x1 - 0.05f, 0.58f, z), V(0.03f, 0.62f, 0.9f), 0.01f); }
        Box(tr, V(x0 + 0.05f, 1.13f, -6f), V(0.08f, 0.06f, 10f), 0.02f);
        Box(tr, V(x1 - 0.05f, 1.13f, -6f), V(0.08f, 0.06f, 10f), 0.02f);
        Box(tr, V(x0 + 0.04f, 0.07f, -6f), V(0.06f, 0.14f, 10f), 0.01f);
        Box(tr, V(x1 - 0.04f, 0.07f, -6f), V(0.06f, 0.14f, 10f), 0.01f);
        Box(tr, V(x0 + 0.1f, H - 0.1f, -6f), V(0.2f, 0.2f, 10f), 0.05f, null, 2);
        Box(tr, V(x1 - 0.1f, H - 0.1f, -6f), V(0.2f, 0.2f, 10f), 0.05f, null, 2);
        CeilingQuad(k, H - 0.002f, x0, x1, z0, z1);
        var so = k.R(M.shadow, false, k.Room, ShadowCastingMode.ShadowsOnly);
        Box(so, V(0, H + 0.2f, -6f), V(14.4f, 0.4f, 10.4f), 0f);
        Box(so, V(0, H - 0.35f, -11.15f), V(14.4f, 0.7f, 0.3f), 0f);
        Box(so, V(0, 2.4f, -11.1f), V(14f, 0.08f, 0.08f), 0f);
        foreach (float x in new[] { -5.5f, -3.5f, -1.7f, 1.7f, 3.5f, 5.5f }) Box(so, V(x, 1.7f, -11.1f), V(0.1f, 1.4f, 0.1f), 0f);
        // the south front: low sill ledges (the camera looks over them), a door gap x -1.1..1.1 (DoorOut stays), a door mat
        foreach (float s in WorldTour.World.Rooms37.NoFrame ? new float[0] : new[] { -1f, 1f })   // ROOMS37: ledges, posts and piers only framed the open side
        {
            Box(k.R(M.woodDark, true), V(s * 4.1f, 0.45f, -11.15f), V(5.8f, 0.9f, 0.3f), 0.03f, null, 2);
            Box(k.R(M.woodPale, true), V(s * 4.1f, 0.93f, -11.15f), V(5.9f, 0.05f, 0.42f), 0.02f);
            Box(k.R(M.woodDark, true), V(s * 1.15f, 1.2f, -11.15f), V(0.14f, 2.4f, 0.14f), 0.02f);
            Box(tr, V(s * 7.15f, H * 0.5f, -11.15f), V(0.5f, H, 0.5f), 0.04f, null, 2);
        }
        Box(k.R(M.F(8), true), V(0, 0.018f, -10.5f), V(1.9f, 0.036f, 1.1f), 0.015f);
        Box(k.R(M.F(7), true), V(0, 0.038f, -10.5f), V(1.6f, 0.01f, 0.8f), 0.004f);
        foreach (float x in new[] { -3.2f, 0f, 3.2f }) Pendant(k, H, x, -8.6f, 2.45f, M.L(2), 5.5f, 1.3f);
        Pendant(k, H, 4.8f, -6.2f, 2.45f, M.L(7), 5f, 1.4f);
        Pendant(k, H, -1.5f, -5.0f, 2.45f, M.L(0), 5f, 1.4f);
        Plant(k, V(-6.5f, 0, -10.4f), 1.3f, 21, true);
        Plant(k, V(6.5f, 0, -10.4f), 1.3f, 22, true);
        // benches inside the south wall, either side of the door (the camera side), and a rug in front of the leader's desk
        Prefab(k, Furn + "bench.prefab", V(-3.6f, 0f, -10.65f), 180f);
        Prefab(k, Furn + "bench.prefab", V(3.6f, 0f, -10.65f), 180f);
        Box(k.R(M.F(5), true), V(-1.5f, 0.012f, -6.9f), V(2.8f, 0.024f, 1.0f), 0.01f);
        Box(k.R(M.F(7), true), V(-1.5f, 0.026f, -6.9f), V(2.5f, 0.01f, 0.7f), 0.004f);
    }

    // ---------------------------------------------------------------- the ring: grass, a sand show ring with white fence boards (same lines as the grey ones), hedge, picket edges

    static void RingArea(Kit k, Material grass, Material sand, Material fence)
    {
        Box(k.R(grass, true), V(0, -0.06f, 5.1f), V(18.4f, 0.12f, 12.4f), 0f);
        Box(k.R(sand, true), V(-4.2f, 0.012f, 6.0f), V(7.0f, 0.02f, 7.0f), 0.005f);
        var f = k.R(fence);
        Action<float, float, float, float> rail = (x0, z0, x1, z1) =>
        {
            Vector3 a = V(x0, 0, z0), b = V(x1, 0, z1), mid = (a + b) * 0.5f; float len = Vector3.Distance(a, b);
            bool alongX = Mathf.Abs(x1 - x0) >= Mathf.Abs(z1 - z0);
            Box(f, mid + V(0, 0.42f, 0), alongX ? V(len, 0.1f, 0.05f) : V(0.05f, 0.1f, len), 0.012f);
            Box(f, mid + V(0, 0.22f, 0), alongX ? V(len, 0.08f, 0.04f) : V(0.04f, 0.08f, len), 0.01f);
            int n = Mathf.Max(2, Mathf.CeilToInt(len / 1.5f));
            for (int i = 0; i <= n; i++) { Vector3 p = Vector3.Lerp(a, b, i / (float)n); Box(f, p + V(0, 0.27f, 0), V(0.08f, 0.54f, 0.08f), 0.015f); }
        };
        rail(-7.7f, 9.5f, -0.7f, 9.5f); rail(-7.7f, 2.5f, -7.7f, 9.5f); rail(-0.7f, 2.5f, -0.7f, 9.5f); rail(-7.7f, 2.5f, -4.7f, 2.5f); rail(-3.7f, 2.5f, -0.7f, 2.5f);
        // picket edges (west, east) 0.9 high, as the grey walls
        foreach (float x in new[] { -9.1f, 9.1f })
        {
            Box(k.R(M.woodDark, true), V(x, 0.12f, 5.1f), V(0.12f, 0.24f, 12.4f), 0.01f);
            Box(f, V(x, 0.78f, 5.1f), V(0.07f, 0.07f, 12.4f), 0.01f);
            for (float z = -0.9f; z <= 11.2f; z += 0.3f) Box(f, V(x, 0.45f, z), V(0.05f, 0.62f, 0.12f), 0.01f);
        }
        // the back: a tall hedge with a brick base and two trees
        Box(k.R(M.woodDark, true), V(0, 0.25f, 11.0f), V(18.4f, 0.5f, 0.5f), 0.03f);
        Box(k.R(M.leafA, true), V(0, 1.6f, 11.0f), V(18.4f, 2.2f, 0.7f), 0.3f, null, 3);
        var hedge = k.R(M.leafB);
        if (!WorldTour.World.Rooms37.Backdrop) for (int i = 0; i < 26; i++) Ball(hedge, V(-9f + i * 0.7f, 2.4f + (i % 3) * 0.12f, 10.75f), V(0.8f, 0.6f, 0.5f), null, 8);
        Bush(k, V(-8.2f, 0, 10.0f), 1.6f, 31);
        Bush(k, V(8.2f, 0, 10.0f), 1.6f, 32);
        // the judge's table (the grey one's spot): cloth, a rosette stand and a bell
        Box(k.R(M.woodDark, true), V(-4.2f, 0.45f, 10.2f), V(2.0f, 0.9f, 0.8f), 0.03f, null, 2);
        Box(k.R(M.F(7), true), V(-4.2f, 0.92f, 10.2f), V(2.1f, 0.04f, 0.9f), 0.015f);
        for (int i = 0; i < 3; i++) { Ball(k.R(M.F(i * 3)), V(-4.7f + i * 0.45f, 1.05f, 10.1f), V(0.2f, 0.06f, 0.2f), null, 10); Box(k.R(M.F(i * 3 + 2)), V(-4.7f + i * 0.45f, 0.98f, 10.1f), V(0.07f, 0.12f, 0.01f), 0.003f); }
        Lathe(k.R(M.brass), V(-3.6f, 0.94f, 10.3f), new[] { V2(0.06f, 0f), V2(0.06f, 0f), V2(0.04f, 0.05f), V2(0.01f, 0.07f), V2(0f, 0.07f) }, 12);
    }

    // POL35: tree crowns of uneven height behind the back hedge, where there was one band of sky over one straight hedge. The hedge balls' own material and
    // settings, so no added renderer.
    static void Treeline35(Kit k)
    {
        var rnd = new System.Random(35);
        var leaf = k.R(M.leafB);
        for (int i = 0; i < 9; i++)
        {
            float x = -10f + i * 2.5f + (float)(rnd.NextDouble() - 0.5), y = 2.55f + (float)rnd.NextDouble() * 1.1f, z = 12.4f + (float)rnd.NextDouble() * 1.2f;
            for (int j = 0; j < 4; j++)
            {
                float s = 1.1f + (float)rnd.NextDouble() * 0.8f;
                Ball(leaf, V(x + (float)(rnd.NextDouble() - 0.5) * 1.6f, y + (float)(rnd.NextDouble() - 0.5) * 0.9f, z + (float)(rnd.NextDouble() - 0.5)), V(s, s * 0.85f, s), null, 8);
            }
        }
    }

    // ---------------------------------------------------------------- the ribbon wall (surface stays at x = -6.90) with a trophy shelf at its north end

    static void Ribbons(Kit k, Material felt)
    {
        Box(k.R(M.gold), V(-6.935f, 2.05f, -6f), V(0.05f, 2.8f, 4.2f), 0.02f, null, 2);
        Box(k.R(felt, true), V(-6.95f, 2.05f, -6f), V(0.1f, 2.7f, 4.0f), 0.01f);
        foreach (float z in new[] { -4.2f, -6f, -7.8f }) Ball(k.R(M.brass), V(-6.86f, 3.45f, z), V(0.06f, 0.06f, 0.06f), null, 6);
        // a trophy shelf at the north end of the west wall: two boards with four cups (the project's own prefab)
        foreach (float y in new[] { 1.25f, 2.2f }) Box(k.R(M.woodDark, true), V(-6.75f, y, -2.4f), V(0.4f, 0.05f, 2.2f), 0.015f);
        foreach (float z in new[] { -3.4f, -1.4f }) Box(k.R(M.woodDark, true), V(-6.85f, 1.7f, z), V(0.2f, 1.0f, 0.05f), 0.01f);
        Prefab(k, Furn + "trophy.prefab", V(-6.75f, 1.275f, -3.0f), 90f);
        Prefab(k, Furn + "trophy.prefab", V(-6.75f, 1.275f, -1.9f), 90f, 0.8f);
        Prefab(k, Furn + "trophy.prefab", V(-6.75f, 2.225f, -2.7f), 90f, 0.9f);
        Prefab(k, Furn + "trophy.prefab", V(-6.75f, 2.225f, -1.7f), 90f);
    }

    // ---------------------------------------------------------------- the leader's desk (desk 2.4 x 0.9 at -1.5,-5.0; LeaderSpot -1.5,-6.4 stays free)

    static void Leader(Kit k, Material trim)
    {
        Box(k.R(M.woodDark, true), V(-1.5f, 0.5f, -5.0f), V(2.4f, 1.0f, 0.9f), 0.02f, null, 2);
        for (int i = 0; i < 3; i++) Box(k.R(M.F(5), true), V(-2.2f + i * 0.7f, 0.5f, -5.46f), V(0.6f, 0.7f, 0.03f), 0.01f);
        Box(k.R(M.woodPale, true), V(-1.5f, 1.03f, -5.0f), V(2.5f, 0.06f, 1.0f), 0.02f, null, 2);
        Box(k.R(M.gold), V(-1.5f, 1.2f, -5.47f), V(0.5f, 0.1f, 0.02f), 0.005f);   // a blank brass plate
        Box(k.R(M.paper), V(-2.1f, 1.08f, -5.0f), V(0.3f, 0.03f, 0.22f), 0.005f, Yaw(8f));
        Box(k.R(M.paper), V(-2.08f, 1.105f, -5.0f), V(0.28f, 0.02f, 0.2f), 0.005f, Yaw(-6f));
        Cyl(k.R(M.lacquer[2]), V(-0.9f, 1.06f, -4.9f), 0.05f, 0.18f, 10);
        Lathe(k.R(M.brass), V(-1.1f, 1.06f, -4.75f), new[] { V2(0.08f, 0f), V2(0.08f, 0f), V2(0.02f, 0.05f), V2(0.015f, 0.35f), V2(0f, 0.35f) }, 10);
        Lathe(k.R(M.F(7)), V(-1.1f, 1.38f, -4.75f), new[] { V2(0.14f, 0f), V2(0.14f, 0f), V2(0.09f, 0.14f), V2(0f, 0.14f) }, 14);
        Ball(k.R(M.bulb, false, null, ShadowCastingMode.Off), V(-1.1f, 1.43f, -4.75f), V(0.07f, 0.08f, 0.07f), null, 8);
        BakedPoint(k, V(-1.1f, 1.7f, -4.9f), new Color(1f, 0.82f, 0.55f), 0.8f, 3.5f);
        Prefab(k, Furn + "globe.prefab", V(-2.4f, 1.06f, -4.8f), 20f, 0.8f);
        // a blank wooden plaque with a paw and a rosette on the divider wall behind her (no words)
        Box(k.R(M.woodDark, true), V(-1.5f, 1.9f, -1.12f), V(2.4f, 0.8f, 0.05f), 0.03f, null, 2);
        Box(k.R(M.F(8)), V(-1.5f, 1.9f, -1.15f), V(2.2f, 0.62f, 0.02f), 0.01f);
        Paw(k, V(-1.9f, 1.9f, -1.17f), M.gold, 0.55f);
        Ball(k.R(M.F(0)), V(-1.1f, 1.95f, -1.18f), V(0.3f, 0.3f, 0.04f), null, 12);
        Box(k.R(M.F(5)), V(-1.2f, 1.7f, -1.18f), V(0.07f, 0.22f, 0.02f), 0.005f);
        Box(k.R(M.F(5)), V(-1.0f, 1.7f, -1.18f), V(0.07f, 0.22f, 0.02f), 0.005f);
    }

    // ---------------------------------------------------------------- study corner (table at 4.8,-6.2; StudySpot 3.4,-6.2 stays free)

    static void Study(Kit k, Material cloth)
    {
        Vector3 t = V(4.8f, 0, -6.2f);
        Lathe(k.R(cloth, true), t, new[] { V2(0.97f, 0.58f), V2(0.97f, 0.58f), V2(0.96f, 0.72f), V2(0.9f, 0.752f), V2(0, 0.752f) }, 32);
        if (WorldTour.World.Rooms37.Tables) Cyl(k.R(M.wood, true), t + V(0, 0.741f, 0), 0.915f, 0.012f, 32);   // ROOMS37: a wooden top
        Lathe(k.R(M.woodDark, true), t, new[] { V2(0.3f, 0f), V2(0.3f, 0f), V2(0.12f, 0.05f), V2(0.06f, 0.15f), V2(0.06f, 0.7f), V2(0, 0.7f) }, 20);
        // flip cards fanned on the cloth
        for (int i = 0; i < 4; i++) Box(k.R(i % 2 == 0 ? M.paper : M.F(3)), V(4.45f + i * 0.2f, 0.77f + i * 0.004f, -6.3f), V(0.22f, 0.006f, 0.32f), 0.003f, Yaw(-20f + 14f * i));
        for (int i = 0; i < 2; i++) Box(k.R(M.F(5 + i)), V(4.5f + i * 0.3f, 0.78f, -6.7f), V(0.22f, 0.006f, 0.32f), 0.003f, Yaw(10f * i));
        // the breed book (the grey book's spot): cover, pages, a ribbon marker
        Box(k.R(M.F(8)), V(5.15f, 0.8f, -5.85f), V(0.55f, 0.07f, 0.4f), 0.015f, Yaw(15f), 2);
        Box(k.R(M.paper), V(5.15f, 0.8f, -5.85f), V(0.5f, 0.06f, 0.36f), 0.004f, Yaw(15f));
        Box(k.R(M.gold), V(5.0f, 0.845f, -5.85f), V(0.2f, 0.01f, 0.03f), 0.003f, Yaw(15f));
        Box(k.R(M.F(0)), V(5.3f, 0.79f, -6.07f), V(0.03f, 0.02f, 0.2f), 0.003f, Yaw(15f));
        Lathe(k.R(M.F(6)), V(4.6f, 0.752f, -6.7f), new[] { V2(0.07f, 0f), V2(0.07f, 0f), V2(0.05f, 0.14f), V2(0f, 0.14f) }, 12);
        Chair(k, V(4.8f, 0, -4.95f), t, M.F(5));
        Chair(k, V(4.8f, 0, -7.45f), t, M.F(3));
        Chair(k, V(6.0f, 0, -6.6f), t, M.F(6));
    }

    // ---------------------------------------------------------------- the breed book shelves (east wall, z -8.2..-4.2) and window-side pictures

    static void Shelves(Kit k)
    {
        Prefab(k, Furn + "shelf_books.prefab", V(6.74f, 0, -7.2f), 90f);
        Prefab(k, Furn + "shelf_books.prefab", V(6.74f, 0, -5.2f), 90f);
        Frame(k, V(6.97f, 3.0f, -6.2f), FaceWest, 1.2f, 0.5f, 3);
    }

    // ---------------------------------------------------------------- noticeboard (east wall, north end) and a pinboard of cards

    static void Boards(Kit k, Material cork)
    {
        Box(k.R(M.woodDark, true), V(6.94f, 2.0f, -2.5f), V(0.06f, 1.3f, 2.2f), 0.02f, null, 2);
        Box(k.R(cork, true), V(6.9f, 2.0f, -2.5f), V(0.04f, 1.18f, 2.08f), 0.01f);
        for (int i = 0; i < 7; i++)
        {
            float z = -3.3f + (i % 4) * 0.52f, y = 1.65f + (i / 4) * 0.62f;
            Box(k.R(i % 3 == 0 ? M.paper : M.F(i + 2)), V(6.87f, y, z), V(0.012f, 0.34f, 0.26f), 0.003f, Quaternion.Euler(((i * 7) % 11 - 5) * 1f, 0, 0));
            Ball(k.R(M.lacquer[i % 4 == 0 ? 0 : 2]), V(6.86f, y + 0.14f, z), V(0.04f, 0.04f, 0.04f), null, 6);
        }
        Sconce(k, V(6.94f, 3.0f, -2.5f), FaceWest);
    }

    // ---------------------------------------------------------------- dog corners: Bellatrix's rug, bed and bowls by the door (west), a second bed and bowls (east)

    static void DogCorners(Kit k)
    {
        // DRESS2: Bellatrix's corner moved 1.2 m north (z -9.4 -> -8.2): at -9.4 the low front ledge hid it from the follow camera in every spot
        Box(k.R(M.F(5), true), V(-5.2f, 0.015f, -8.2f), V(1.6f, 0.03f, 1.2f), 0.012f, null, 2);
        Box(k.R(M.F(7), true), V(-5.2f, 0.032f, -8.2f), V(1.3f, 0.01f, 0.9f), 0.004f);
        Paw(k, V(-4.6f, 0.042f, -8.0f), M.F(5), 0.35f);
        Prefab(k, Furn + "riff_bed.prefab", V(-5.55f, 0.03f, -8.2f), 0f, 0.85f);
        Prefab(k, Furn + "riff_bowls.prefab", V(-4.1f, 0f, -8.2f), 0f);
        Prefab(k, Furn + "riff_bed.prefab", V(5.6f, 0f, -9.9f), 0f, 0.9f);
        Prefab(k, Furn + "riff_cushion.prefab", V(4.4f, 0f, -10.0f), 0f);
        Prefab(k, Furn + "riff_bowls.prefab", V(6.2f, 0f, -8.8f), 90f);
        Prefab(k, Furn + "riff_toys.prefab", V(5.0f, 0f, -9.0f), 30f);
    }

    // ---------------------------------------------------------------- agility gear (the grey pieces' spots), painted and shaped; the steward's desk and its sign

    static void Agility(Kit k)
    {
        // tunnel: a blue tube along x from 3.8 to 6.2 at z 3.6, with yellow rings and a pale inside
        Cyl(k.R(M.F(5)), V(6.2f, 0.45f, 3.6f), 0.45f, 2.4f, 20, Quaternion.Euler(0, 0, 90f));
        foreach (float x in new[] { 3.85f, 4.6f, 5.4f, 6.15f }) Ring(k.R(M.L(7)), V(x, 0.45f, 3.6f), Quaternion.Euler(0, 0, 90f), 0.45f, 0.03f, 20, 5);
        // weave poles: striped poles at x 2.0, z 4.6 + i 0.9
        for (int i = 0; i < 6; i++) { Vector3 p = V(2.0f, 0, 4.6f + i * 0.9f); Cyl(k.R(M.paintWhite), p, 0.04f, 1.2f, 8); Cyl(k.R(M.L(2)), p + V(0, 0.2f, 0), 0.042f, 0.22f, 8); Cyl(k.R(M.L(2)), p + V(0, 0.7f, 0), 0.042f, 0.22f, 8); Cyl(k.R(M.paintWhite), p, 0.14f, 0.02f, 10); }
        // jump: two wing posts and a red and white bar
        foreach (float x in new[] { 6.2f, 7.8f }) { Box(k.R(M.paintWhite), V(x, 0.45f, 6.0f), V(0.12f, 0.9f, 0.12f), 0.02f); Box(k.R(M.L(0)), V(x, 0.92f, 6.0f), V(0.16f, 0.06f, 0.16f), 0.02f); }
        Box(k.R(M.L(0)), V(7.0f, 0.6f, 6.0f), V(1.6f, 0.08f, 0.08f), 0.02f);
        for (int i = 0; i < 4; i++) Box(k.R(M.paintWhite), V(6.4f + i * 0.4f, 0.6f, 6.0f), V(0.2f, 0.085f, 0.085f), 0.02f);
        // A-frame: two painted ramps (the grey ramps' transforms), yellow strips
        Box(k.R(M.L(2)), V(4.6f, 0.9f, 8.6f), V(1.0f, 0.1f, 2.0f), 0.02f, Quaternion.Euler(0, 0, 38f));
        Box(k.R(M.L(2)), V(6.2f, 0.9f, 8.6f), V(1.0f, 0.1f, 2.0f), 0.02f, Quaternion.Euler(0, 0, -38f));
        for (int i = 0; i < 5; i++) { float z = 7.8f + i * 0.4f; Box(k.R(M.L(7)), V(4.6f - 0.04f, 0.93f, z), V(0.9f, 0.02f, 0.06f), 0.005f, Quaternion.Euler(0, 0, 38f)); Box(k.R(M.L(7)), V(6.2f + 0.04f, 0.93f, z), V(0.9f, 0.02f, 0.06f), 0.005f, Quaternion.Euler(0, 0, -38f)); }
        Ball(k.R(M.L(7)), V(8.2f, 0.15f, 9.5f), V(0.3f, 0.3f, 0.3f), null, 10);
        // the steward's desk (0.8, 2.2) with a cloth, and the sign board in front of it (a rosette picture, no words)
        Box(k.R(M.woodDark, true), V(0.8f, 0.45f, 2.2f), V(1.6f, 0.9f, 0.7f), 0.02f, null, 2);
        Box(k.R(M.woodPale, true), V(0.8f, 0.92f, 2.2f), V(1.7f, 0.05f, 0.8f), 0.02f);
        Box(k.R(M.lacquer[7]), V(0.8f, 1.5f, 1.85f), V(0.9f, 0.5f, 0.05f), 0.02f, null, 2);
        Box(k.R(M.slate), V(0.8f, 1.5f, 1.82f), V(0.8f, 0.4f, 0.02f), 0.005f);
        Ball(k.R(M.F(0)), V(0.8f, 1.52f, 1.8f), V(0.22f, 0.22f, 0.03f), null, 12);
        Box(k.R(M.F(5)), V(0.74f, 1.34f, 1.8f), V(0.06f, 0.16f, 0.02f), 0.004f);
        Box(k.R(M.F(5)), V(0.86f, 1.34f, 1.8f), V(0.06f, 0.16f, 0.02f), 0.004f);
        foreach (float s in new[] { -1f, 1f }) Box(k.R(M.woodDark), V(0.8f + s * 0.4f, 0.75f, 1.85f), V(0.05f, 1.5f, 0.05f), 0.01f);
    }
}
