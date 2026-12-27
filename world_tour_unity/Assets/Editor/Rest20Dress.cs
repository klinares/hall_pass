// DRESS1: dresses the cafe room "The Encore Cafe" (Assets/World/Rest20/Rest20.unity) in the Phase 12 look. Scene content only: no room code, data or test changes.
//   Unity.exe -batchmode -projectPath world_tour_unity -buildTarget WebGL -executeMethod Rest20Dress.Run [-dressBake off] [-cpuBake] [-noPeople]    (dress, bake, save; log WT_REST20_DRESS ok=1|0; always exits)
//   Unity.exe ... -executeMethod Rest20Dress.Remove   (one step: the dressing root goes, the grey boxes come back on, the old sun comes back; lightmaps are dropped)
//   Unity.exe ... -executeMethod Rest20Dress.Bundle -bundleOut <dir>   (the room's scene bundle through Rest20Builder.BuildBundle, which does NOT rebuild the scene; ends in Exit)
// Never call Rest20Builder.BuildAll after this: it rebuilds the grey scene from scratch and the dressing is gone (run Run again then).
// Kept fixed (read from the saved scene, never moved): PlayerSpawn, PlaceInfo, DoorOut, OpenSpot, CookSpot, TillSpot, Stand_1..6, Seat_1..6, DogMatSpot, every "Block" (Obstacle) and the Rest20Room brain.
using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using static Dress1;

public static class Rest20Dress
{
    const string ScenePath = "Assets/World/Rest20/Rest20.unity", RootName = "Rest20Dress", GreyRoot = "Rest20";
    const float H = 4.0f, W = 6.0f;
    static readonly Quaternion FaceEast = Quaternion.Euler(0f, -90f, 0f), FaceWest = Quaternion.Euler(0f, 90f, 0f);

    public static void Run() { Dress1.Run("WT_REST20_DRESS", Build); }
    public static void Remove() { Dress1.Run("WT_REST20_DRESS_REMOVE", RemoveStep); }
    public static void Bundle() { Dress1.RunBundle("WT_REST20_DRESS_BUNDLE", "WorldTour.World.Rest20.Editor.Rest20Builder", "BuildBundle"); }
    const string Room = "Cafe";

    static GameObject GreyRootGo(Scene sc) { return sc.GetRootGameObjects().FirstOrDefault(g => g.name == GreyRoot); }

    // DRESS2: back to the grey scene exactly (see Dog16Dress.Clear): Run always starts from this state, so no bake sees an earlier one.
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
        var off = SwitchOff(grey, n => true);
        var oldSun = grey.Find("Sun"); if (oldSun != null) oldSun.gameObject.SetActive(false);
        Prepare();
        M.daylight = Paint("d1_daylight_cafe", "#fff3df", 0.1f, 0f, new Color(0.75f, 0.66f, 0.5f));   // the cafe is small and pale: less window light into the bake than the club gets
        var k = NewKit("rest20", RootName);
        var wall = Pbr("d1_r20_wall", "plaster2", Hex(WorldTour.World.Rooms37.C("#f3dfba", WorldTour.World.Rooms37.WallCafe)), 2.5f, 0.5f, 0.5f);
        var brick = Pbr("d1_r20_brick", "brick_tan", Hex("#f2e4d4"), 2.2f, 1f, 0.8f);
        var floor = Pbr("d1_r20_floor", "wood", Hex(WorldTour.World.Rooms37.C("#c48d5c", WorldTour.World.Rooms37.FloorCafe)), 2f, 0.9f, 1f);
        var tile = Pbr("d1_r20_tile", "i12_tile", Color.white, 1.6f, 1f, 1f);
        var wain = Paint("d1_r20_wainscot", "#4f9c93", 0.4f);
        var velvet = Pbr("d1_r20_velvet", "linen", Hex("#9c2f3a"), 0.5f, 0.9f, 0.4f);
        var cloth = Pbr("d1_r20_cloth", "linen", Hex(WorldTour.World.Rooms37.C("#f4ecdc", "#f0b9a0")), 0.5f, 0.9f, 0.3f);   // DRESS2: was #e6d8bf; the cloths are now lightmapped (probe-lit they took the dark under-table probes and read khaki-grey)
        var amp = Paint("d1_r20_amp", "#2c2a2e", 0.45f);
        var trim = M.paintWhite;
        Shell(k, wall, brick, floor, tile, wain, trim);
        Tables(k, cloth);
        Kitchen(k, wain, trim);
        Shelf(k);
        Till(k, wain);
        Stage(k, velvet, amp);
        DogCorner(k);
        Front(k, wain);
        Walls(k, trim);
        Surround(k, -W - 0.3f, W + 0.3f, -W - 0.3f, W + 0.3f);
        Person(k, "Folk12_Grandpa", V(0.4f, 0, 5.65f), 180f);
        Lighting(k, V(-5.9f, 0, -5.9f), V(5.9f, 0, 5.9f), 32f, 1.5f, 1.2f, Room);   // DRESS2: ambient 1.0 -> 1.2 (the room read a little dim)
        // DRESS2: two fill lamps left (kitchen, till); the stage has its bulb string, the tables their pendants
        BakedPoint(k, V(0.5f, 2.4f, 4.0f), new Color(1f, 0.88f, 0.7f), 0.7f, 5f);
        BakedPoint(k, V(4.5f, 2.4f, -3.3f), new Color(1f, 0.85f, 0.65f), 0.8f, 4f);
        // BUILD37: the door end is seen from inside now (and on the iPad there is no grade to lift it): two warm fills by the door
        foreach (float x in new[] { -2.6f, 2.6f }) BakedPoint(k, V(x, 2.5f, -3.9f), new Color(1f, 0.86f, 0.66f), 1.1f, 5.5f);
        k.Flush();
        Rooms37Build.NearWall(new Rooms37Build.Spec   // ROOMS37
        {
            Parent = k.Dress, Prefix = "d1_rest20_nw37", MeshDir = MeshDir, FaceZ = -6.3f, XMin = -W, XMax = W, Height = H, FarZ = W,
            WindowX = new[] { -3.5f, 3.5f }, WindowWidth = 3.4f, Sill = 0.9f, Head = 3.0f, Wall = wall, Wain = wain, Trim = trim, Door = M.woodDark,
            Glass = M.daylight, Brass = M.brass, Beam = M.woodDark, Art = M.F(3), Art2 = M.F(6), Pot = M.terracotta, LeafA = M.leafA, LeafB = M.leafB, Wood = M.woodDark,
        });
        BakeAndSave(sc, ScenePath);
        int meshes = FinishMeshes();
        int rend = k.Dress.GetComponentsInChildren<Renderer>(true).Length;
        return "vertices=" + k.Vertices + " renderers=" + rend + " lamps=" + k.Lamps + " greyOff=" + off.Count + " meshes=" + meshes;
    }

    // ---------------------------------------------------------------- shell

    static void Shell(Kit k, Material wall, Material brick, Material floor, Material tile, Material wain, Material trim)
    {
        Box(k.R(floor, true), V(0, -0.06f, 0), V(13.2f, 0.12f, 13.2f), 0f);
        Box(k.R(tile, true), V(-1.3f, 0.005f, 5.1f), V(9.4f, 0.01f, 1.8f), 0f);
        Box(k.R(brick, true), V(0, H * 0.5f, W + 0.15f), V(12.6f, H, 0.3f), 0f);
        SideWall(k, wall, W, 1f, 0.3f, H, -6.3f, 6.3f, new[] { -0.2f }, 1.7f, 1.0f, 3.2f);
        SideWall(k, wall, -W, -1f, 0.3f, H, -6.3f, 6.3f, new[] { -3.4f, 0.4f, 3.4f }, 1.7f, 1.0f, 3.2f);
        foreach (float wz in new[] { -3.4f, 0.4f, 3.4f }) WindowX(k, -W, -1f, wz, 1.7f, 1.0f, 3.2f, trim);
        WindowX(k, W, 1f, -0.2f, 1.7f, 1.0f, 3.2f, trim);
        var wa = k.R(wain, true); var tr = k.R(trim, true);
        Box(wa, V(0, 0.55f, W - 0.02f), V(12f, 1.1f, 0.04f), 0f);
        Box(wa, V(W - 0.02f, 0.55f, 0), V(0.04f, 1.1f, 12f), 0f);
        Box(wa, V(-W + 0.02f, 0.55f, 0), V(0.04f, 1.1f, 12f), 0f);
        for (float x = -5.4f; x <= 5.41f; x += 1.2f) Box(wa, V(x, 0.58f, W - 0.05f), V(0.9f, 0.62f, 0.03f), 0.01f);
        for (float z = -5.4f; z <= 5.41f; z += 1.2f) { Box(wa, V(W - 0.05f, 0.58f, z), V(0.03f, 0.62f, 0.9f), 0.01f); Box(wa, V(-W + 0.05f, 0.58f, z), V(0.03f, 0.62f, 0.9f), 0.01f); }
        Box(tr, V(0, 1.13f, W - 0.05f), V(12f, 0.06f, 0.08f), 0.02f);
        Box(tr, V(W - 0.05f, 1.13f, 0), V(0.08f, 0.06f, 12f), 0.02f);
        Box(tr, V(-W + 0.05f, 1.13f, 0), V(0.08f, 0.06f, 12f), 0.02f);
        Box(tr, V(0, 0.07f, W - 0.04f), V(12f, 0.14f, 0.06f), 0.01f);
        Box(tr, V(W - 0.04f, 0.07f, 0), V(0.06f, 0.14f, 12f), 0.01f);
        Box(tr, V(-W + 0.04f, 0.07f, 0), V(0.06f, 0.14f, 12f), 0.01f);
        Box(tr, V(0, H - 0.1f, W - 0.1f), V(12f, 0.2f, 0.2f), 0.05f, null, 2);
        Box(tr, V(W - 0.1f, H - 0.1f, 0), V(0.2f, 0.2f, 12f), 0.05f, null, 2);
        Box(tr, V(-W + 0.1f, H - 0.1f, 0), V(0.2f, 0.2f, 12f), 0.05f, null, 2);
        CeilingQuad(k, H - 0.002f, -W, W, -6.2f, W);
        var so = k.R(M.shadow, false, k.Room, ShadowCastingMode.ShadowsOnly);
        Box(so, V(0, H + 0.2f, 0), V(13.8f, 0.4f, 13.8f), 0f);
        Box(so, V(0, H - 0.35f, -6.3f), V(13f, 0.7f, 0.3f), 0f);
        Box(so, V(0, H * 0.5f, -6.32f), V(13.4f, H, 0.12f), 0f);   // the open camera side is shut for the sun (a shadow-only wall: invisible, but it keeps the direct sun out)
        Box(so, V(0, 3.0f, -6.28f), V(12.8f, 0.08f, 0.08f), 0f);
        foreach (float x in new[] { -4.8f, -3.2f, -1.7f, 1.7f, 3.2f, 4.8f }) Box(so, V(x, 2.0f, -6.28f), V(0.1f, 2.0f, 0.1f), 0f);
        // corner piers
        if (!WorldTour.World.Rooms37.NoFrame) foreach (float s in new[] { -1f, 1f }) Box(k.R(trim, true), V(s * 6.15f, H * 0.5f, -6.15f), V(0.5f, H, 0.5f), 0.04f, null, 2);
        // cornice shadow of the room: pendants over the six tables
        float[] px = { -4f, -1f, 2f, -3.8f, 3f, -0.5f }, pz = { 0.8f, 0.8f, 0.8f, -2.2f, -2.2f, -2.2f };
        for (int i = 0; i < 6; i++) Pendant(k, H, px[i], pz[i], 2.3f, M.L(1), 5.0f, 1.05f);
    }

    // ---------------------------------------------------------------- tables and chairs (the old table spots, radii, stand and seat points are the contract)

    static void Tables(Kit k, Material cloth)
    {
        var tables = new[] { V(-4f, 0, 0.8f), V(-1f, 0, 0.8f), V(2f, 0, 0.8f), V(-3.8f, 0, -2.2f), V(3f, 0, -2.2f), V(-0.5f, 0, -2.2f) };
        var rad = new[] { 0.7f, 0.7f, 0.9f, 0.9f, 0.9f, 1.1f };
        var ang = new[] { new[] { 90f, 0f }, new[] { 90f, 180f }, new[] { 90f, 0f, 180f, 330f }, new[] { 90f, 0f, 180f, 330f }, new[] { 90f, 0f, 180f, 330f }, new[] { 90f, 30f, 150f, 330f, 210f } };
        for (int i = 0; i < 6; i++)
        {
            Vector3 t = tables[i]; float r = rad[i];
            Lathe(k.R(cloth, true), t, new[] { V2(r + 0.07f, 0.56f), V2(r + 0.07f, 0.56f), V2(r + 0.06f, 0.72f), V2(r, 0.752f), V2(0, 0.752f) }, 32);
            if (WorldTour.World.Rooms37.Tables) Cyl(k.R(M.wood, true), t + V(0, 0.741f, 0), r + 0.015f, 0.012f, 32);   // ROOMS37: a wooden top
            Lathe(k.R(M.woodDark, true), t, new[] { V2(0.28f, 0f), V2(0.28f, 0f), V2(0.12f, 0.05f), V2(0.06f, 0.15f), V2(0.06f, 0.7f), V2(0, 0.7f) }, 20);
            Lathe(k.R(M.ceramic), t + V(0, 0.752f, 0), new[] { V2(0.05f, 0f), V2(0.05f, 0f), V2(0.07f, 0.07f), V2(0.04f, 0.15f), V2(0.05f, 0.18f), V2(0f, 0.18f) }, 12);
            for (int j = 0; j < 3; j++) Ball(k.R(M.F(i + j * 3)), t + V((j - 1) * 0.05f, 0.98f + (j % 2) * 0.03f, 0), V(0.09f, 0.09f, 0.09f), null, 8);
            Box(k.R(M.brass), t + V(0.3f * r, 0.77f, -0.1f), V(0.04f, 0.04f, 0.04f), 0.01f);
            if (WorldTour.World.Pol36Build.TopCloth > 0f) Cyl(k.R(M.F(6), true), t + V(0, 0.751f, 0), r * WorldTour.World.Pol36Build.TopCloth, 0.004f, 32);   // POL36
            foreach (float a in ang[i])
            {
                float rr = a * Mathf.Deg2Rad;
                Chair(k, t + V(Mathf.Cos(rr), 0, Mathf.Sin(rr)) * (r + 0.3f), t, M.F(i % 2 == 0 ? 6 : 3 + (int)(a / 90f)));
            }
        }
    }

    // ---------------------------------------------------------------- kitchen counter, card rail, hood, pot rail, sign (counter x -1.3..3.3, z 4.3..5.1: blocks at x -0.8 0.5 1.8 3.0)

    static void Kitchen(Kit k, Material wain, Material trim)
    {
        Box(k.R(M.woodDark, true), V(1f, 0.5f, 4.7f), V(4.6f, 1.0f, 0.8f), 0.02f, null, 2);
        for (float x = -1.0f; x <= 3.0f; x += 0.8f) Box(k.R(wain, true), V(x + 0.1f, 0.5f, 4.29f), V(0.66f, 0.7f, 0.03f), 0.01f);
        Box(k.R(M.stone, true), V(1f, 1.04f, 4.7f), V(4.75f, 0.06f, 0.95f), 0.02f, null, 2);
        Box(k.R(M.ceramic, true), V(0.95f, 1.8f, W - 0.04f), V(5.2f, 1.5f, 0.04f), 0f);   // splashback
        // recipe cards: a rail with five upright cards facing the room (no words: colour strips and scribble lines)
        Box(k.R(M.wood), V(-0.2f, 1.1f, 5.0f), V(1.3f, 0.05f, 0.12f), 0.01f);
        for (int i = 0; i < 5; i++)
        {
            float x = -0.7f + i * 0.25f;
            Box(k.R(M.paper), V(x, 1.28f, 4.99f), V(0.2f, 0.3f, 0.012f), 0.003f, Quaternion.Euler(-8f, 0, 0));
            Box(k.R(M.F(i * 2)), V(x, 1.4f, 4.985f), V(0.2f, 0.06f, 0.014f), 0.002f, Quaternion.Euler(-8f, 0, 0));
            for (int l = 0; l < 3; l++) Box(k.R(M.iron), V(x, 1.3f - l * 0.05f, 4.982f), V(0.14f, 0.008f, 0.012f), 0f, Quaternion.Euler(-8f, 0, 0));
        }
        // the range and its hood (east end, the old oven spot)
        Box(k.R(M.steel), V(2.4f, 1.2f, 4.9f), V(0.9f, 0.3f, 0.5f), 0.03f, null, 2);
        foreach (float bx in new[] { -0.2f, 0.2f }) Cyl(k.R(M.black), V(2.4f + bx, 1.35f, 4.75f), 0.1f, 0.02f, 14);
        Lathe(k.R(M.copper), V(2.2f, 1.37f, 4.75f), new[] { V2(0, 0), V2(0.09f, 0), V2(0.1f, 0.15f), V2(0.1f, 0.16f), V2(0, 0.16f) }, 14);
        Box(k.R(M.steel), V(2.4f, 2.7f, 5.6f), V(1.3f, 0.7f, 0.7f), 0.04f, null, 2);
        Box(k.R(M.steel), V(2.4f, 3.45f, 5.85f), V(0.45f, 1.5f, 0.3f), 0.03f);
        // things on the counter: bread on a board, a mixing bowl, a measuring jug, a stack of plates
        Box(k.R(M.woodPale), V(-0.9f, 1.09f, 4.65f), V(0.5f, 0.03f, 0.3f), 0.01f);
        for (int i = 0; i < 2; i++) Ball(k.R(M.F(11)), V(-1.0f + i * 0.2f, 1.17f, 4.65f), V(0.22f, 0.12f, 0.12f), Yaw(i * 20f), 10);
        Lathe(k.R(M.ceramic), V(0.1f, 1.07f, 4.5f), new[] { V2(0, 0), V2(0.1f, 0), V2(0.17f, 0.12f), V2(0.18f, 0.14f), V2(0.16f, 0.14f), V2(0.14f, 0.1f), V2(0, 0.02f) }, 20);
        Lathe(k.R(M.glass), V(0.7f, 1.07f, 4.55f), new[] { V2(0, 0), V2(0.06f, 0), V2(0.07f, 0.16f), V2(0.06f, 0.16f), V2(0.055f, 0.01f) }, 12);
        for (int i = 0; i < 4; i++) Cyl(k.R(M.paintWhite), V(1.3f, 1.07f + i * 0.025f, 4.45f), 0.14f, 0.02f, 18);
        // measuring cups on a hook rail on the wall, and the pots over the range side
        Box(k.R(M.iron), V(0.2f, 2.35f, W - 0.1f), V(3.0f, 0.03f, 0.03f), 0f);
        for (int i = 0; i < 4; i++)
        {
            float x = -1.0f + i * 0.5f, s = 0.05f + i * 0.012f;
            Cyl(k.R(M.steel), V(x, 2.18f, W - 0.15f), s, s * 1.6f, 12);
            Box(k.R(M.steel), V(x + s + 0.02f, 2.28f, W - 0.15f), V(0.05f, 0.015f, 0.02f), 0.004f);
        }
        for (int i = 0; i < 2; i++) { Lathe(k.R(M.copper), V(1.4f + i * 0.5f, 2.15f, W - 0.2f), new[] { V2(0, 0), V2(0.12f, 0), V2(0.13f, 0.12f), V2(0, 0.12f) }, 16, Quaternion.Euler(-90f, 0, 0)); }
        // the cafe's name: a cream panel in a gold frame high on the back wall (the accepted name, nothing else)
        Box(k.R(M.paintWhite, true), V(-0.3f, 3.55f, W - 0.06f), V(3.0f, 0.6f, 0.08f), 0.03f, null, 2);
        Box(k.R(M.gold), V(-0.3f, 3.55f, W - 0.1f), V(3.15f, 0.72f, 0.05f), 0.03f, null, 2);
        var text = ShopSign.Text(k.Props, "The Encore Cafe", V(-0.3f, 3.55f, W - 0.16f), V2(2.8f, 0.46f), Hex("#3a1c18"));
        var bold = AssetDatabase.LoadAssetAtPath<Material>("Assets/World/Art12/Town12/t12_sign_bold.mat");
        if (bold != null) text.GetComponent<TMPro.TextMeshPro>().fontSharedMaterial = bold;
        Rooms37Build.Lettering(text, V2(2.8f, 0.46f));   // ROOMS37
    }

    // ---------------------------------------------------------------- ingredient shelf (west of the back wall, x -5.6..-1.8; blocks stay) and the menu board

    static void Shelf(Kit k)
    {
        Box(k.R(M.woodDark, true), V(-3.7f, 1.15f, 5.97f), V(3.9f, 2.3f, 0.06f), 0.01f);
        foreach (float x in new[] { -5.6f, -1.8f }) Box(k.R(M.woodDark, true), V(x, 1.15f, 5.8f), V(0.06f, 2.3f, 0.34f), 0.01f);
        foreach (float y in new[] { 0.3f, 0.9f, 1.5f, 2.1f }) Box(k.R(M.wood, true), V(-3.7f, y, 5.8f), V(3.8f, 0.04f, 0.34f), 0.01f);
        for (int s = 0; s < 3; s++)
            for (int j = 0; j < 8; j++)
            {
                float x = -5.4f + j * 0.47f, y = 0.32f + s * 0.6f; int kind = (j + s) % 4;
                var at = V(x, y, 5.8f);
                if (kind == 0) { Cyl(k.R(M.F(j + s)), at, 0.12f, 0.2f, 12); Cyl(k.R(M.glass), at, 0.13f, 0.24f, 12); Cyl(k.R(M.brass), at + V(0, 0.24f, 0), 0.13f, 0.03f, 12); }
                else if (kind == 1) { Cyl(k.R(M.L(j + s)), at, 0.11f, 0.26f, 12); Cyl(k.R(M.brass), at + V(0, 0.26f, 0), 0.115f, 0.02f, 12); }
                else if (kind == 2) { Box(k.R(M.F(7)), at + V(0, 0.12f, 0), V(0.26f, 0.24f, 0.2f), 0.05f, null, 2); Box(k.R(M.F(j)), at + V(0, 0.22f, -0.1f), V(0.12f, 0.03f, 0.01f), 0f); }
                else { Lathe(k.R(M.woodPale), at, new[] { V2(0, 0), V2(0.1f, 0), V2(0.15f, 0.16f), V2(0.14f, 0.16f), V2(0, 0.03f) }, 14); Ball(k.R(M.F(11)), at + V(0, 0.15f, 0), V(0.2f, 0.12f, 0.16f), null, 8); }
            }
        Plant(k, V(-1.95f, 2.14f, 5.8f), 0.7f, 4);
        // menu board: slate in a wood frame above the shelf, chalk doodles only (a cup, a leaf, a star)
        Box(k.R(M.woodDark, true), V(-3.7f, 3.0f, W - 0.07f), V(2.8f, 1.0f, 0.06f), 0.02f, null, 2);
        Box(k.R(M.slate), V(-3.7f, 3.0f, W - 0.11f), V(2.6f, 0.82f, 0.02f), 0.005f);
        Lathe(k.R(M.paper), V(-4.6f, 2.78f, W - 0.14f), new[] { V2(0.1f, 0f), V2(0.1f, 0f), V2(0.13f, 0.18f), V2(0.11f, 0.18f), V2(0.08f, 0.02f) }, 14, Quaternion.Euler(-90f, 0, 0));
        Ball(k.R(M.leafB), V(-3.7f, 3.0f, W - 0.14f), V(0.22f, 0.3f, 0.02f), Quaternion.Euler(0, 0, 30f), 8);
        Ball(k.R(M.F(3)), V(-2.8f, 3.05f, W - 0.14f), V(0.24f, 0.24f, 0.02f), Quaternion.Euler(0, 0, 15f), 8);
        Frame(k, V(-5.0f, 3.0f, W - 0.07f), Quaternion.identity, 0.5f, 0.6f, 2);
    }

    // ---------------------------------------------------------------- till (counter 4.2..5.6 x -4.05..-3.15; TillSpot 3.75,-3.6 stays free)

    static void Till(Kit k, Material wain)
    {
        Box(k.R(M.woodDark, true), V(4.9f, 0.5f, -3.6f), V(1.4f, 1.0f, 0.9f), 0.02f, null, 2);
        Box(k.R(wain, true), V(4.18f, 0.5f, -3.6f), V(0.03f, 0.7f, 0.7f), 0.01f);
        Box(k.R(M.stone, true), V(4.9f, 1.03f, -3.6f), V(1.5f, 0.05f, 1.0f), 0.02f, null, 2);
        Box(k.R(M.black), V(4.95f, 1.19f, -3.7f), V(0.5f, 0.24f, 0.45f), 0.04f, null, 2);
        Box(k.R(M.black), V(4.7f, 1.4f, -3.7f), V(0.05f, 0.22f, 0.4f), 0.02f, Quaternion.Euler(0, 0, -18f));
        Box(k.R(M.lacquer[5]), V(4.676f, 1.4f, -3.7f), V(0.01f, 0.17f, 0.32f), 0f, Quaternion.Euler(0, 0, -18f));
        for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++) Box(k.R(M.brass), V(5.03f - i * 0.06f, 1.32f, -3.85f + j * 0.08f), V(0.04f, 0.02f, 0.05f), 0.005f);
        Lathe(k.R(M.glass), V(4.45f, 1.055f, -3.35f), new[] { V2(0, 0), V2(0.07f, 0), V2(0.07f, 0.16f), V2(0.065f, 0.16f), V2(0.06f, 0.01f) }, 12);
        for (int i = 0; i < 4; i++) Ball(k.R(M.gold), V(4.45f + (i % 2) * 0.03f - 0.015f, 1.08f + i * 0.025f, -3.35f), V(0.05f, 0.012f, 0.05f), null, 8);
        Lathe(k.R(M.brass), V(5.3f, 1.055f, -3.35f), new[] { V2(0.05f, 0f), V2(0.05f, 0f), V2(0.04f, 0.04f), V2(0.01f, 0.05f), V2(0f, 0.05f) }, 12);
        Lathe(k.R(M.glass), V(5.3f, 1.055f, -3.95f), new[] { V2(0.2f, 0f), V2(0.2f, 0.02f), V2(0.18f, 0.2f), V2(0.1f, 0.3f), V2(0f, 0.32f) }, 18);
        Ball(k.R(M.F(11)), V(5.3f, 1.14f, -3.95f), V(0.18f, 0.08f, 0.14f), null, 8);
        for (int i = 0; i < 3; i++) Box(k.R(M.F(i * 4 + 1)), V(4.35f, 1.17f, -3.95f - 0.0f + i * 0.0f), V(0.28f, 0.22f - i * 0.0f, 0.12f), 0.01f, Yaw(8f * i - 8f));
        Plant(k, V(5.6f, 1.06f, -3.15f), 0.6f, 9);
        Box(k.R(M.woodDark, true), V(5.88f, 2.3f, -3.6f), V(0.2f, 0.05f, 1.8f), 0.015f);
        for (int i = 0; i < 4; i++) Lathe(k.R(M.paintWhite), V(5.88f, 2.33f, -4.2f + i * 0.4f), new[] { V2(0.07f, 0f), V2(0.07f, 0f), V2(0.05f, 0.1f), V2(0.05f, 0.1f), V2(0f, 0.1f) }, 12);
        WallClock(k, V(5.94f, 3.3f, -3.6f), -1f);
    }

    // ---------------------------------------------------------------- stage corner (deck x 3.5..5.9, z 2.5..5.1; block radius 1.5 stays)

    static void Stage(Kit k, Material velvet, Material amp)
    {
        Box(k.R(M.woodDark, true), V(4.7f, 0.15f, 3.8f), V(2.4f, 0.3f, 2.6f), 0.02f, null, 2);
        Box(k.R(M.woodPale, true), V(4.7f, 0.31f, 3.8f), V(2.36f, 0.02f, 2.56f), 0.005f);
        Box(k.R(M.brass), V(3.5f, 0.28f, 3.8f), V(0.03f, 0.03f, 2.6f), 0.01f);
        Curtain(k.R(velvet), V(3.72f, 2.45f, 2.5f), V(3.72f, 2.45f, 5.05f), 2.15f, 0.07f, 5f);
        Cyl(k.R(M.brass), V(3.72f, 2.5f, 2.4f), 0.025f, 2.8f, 8, Quaternion.Euler(90f, 0, 0));
        foreach (float z in new[] { 2.4f, 5.2f }) Ball(k.R(M.brass), V(3.72f, 2.5f, z), V(0.09f, 0.09f, 0.09f), null, 8);
        Box(k.R(velvet), V(3.72f, 2.58f, 3.8f), V(0.12f, 0.16f, 2.7f), 0.03f, null, 2);
        // mic stand and mic
        Lathe(k.R(M.iron), V(4.4f, 0.32f, 3.8f), new[] { V2(0, 0), V2(0.17f, 0), V2(0.17f, 0.02f), V2(0.03f, 0.04f), V2(0, 0.04f) }, 16);
        Cyl(k.R(M.chrome), V(4.4f, 0.36f, 3.8f), 0.012f, 1.15f, 8);
        Ball(k.R(M.black), V(4.36f, 1.55f, 3.8f), V(0.09f, 0.13f, 0.09f), Quaternion.Euler(0, 0, 25f), 10);
        // amp (the old amp spot) and a stool
        Box(k.R(amp), V(5.5f, 0.6f, 4.6f), V(0.7f, 0.6f, 0.5f), 0.03f, null, 2);
        Box(k.R(M.F(8)), V(5.14f, 0.58f, 4.6f), V(0.02f, 0.4f, 0.55f), 0.005f);
        for (int i = 0; i < 4; i++) Ball(k.R(M.brass), V(5.14f, 0.82f, 4.4f + i * 0.07f), V(0.03f, 0.03f, 0.03f), null, 6);
        Lathe(k.R(M.F(3)), V(4.9f, 0.62f, 3.0f), new[] { V2(0, 0), V2(0.17f, 0), V2(0.18f, 0.04f), V2(0.16f, 0.06f), V2(0, 0.06f) }, 16);
        foreach (float a in new[] { 45f, 135f, 225f, 315f }) { float r = a * Mathf.Deg2Rad; Box(k.R(M.wood), V(4.9f + Mathf.Cos(r) * 0.12f, 0.47f, 3.0f + Mathf.Sin(r) * 0.12f), V(0.03f, 0.3f, 0.03f), 0.008f); }
        BulbString(k, V(3.6f, 3.3f, 2.5f), V(5.9f, 3.3f, 5.0f), 9, 0.25f, 4);
        Frame(k, V(5.94f, 2.2f, 2.8f), FaceWest, 0.7f, 0.9f, 4);
    }

    // ---------------------------------------------------------------- Bellatrix's corner: rug, her bed, bowls, toys (DogMatSpot -4.6,-4.7 stays)

    static void DogCorner(Kit k)
    {
        Box(k.R(M.F(5), true), V(-4.6f, 0.015f, -4.7f), V(1.6f, 0.03f, 1.2f), 0.012f, null, 2);
        Box(k.R(M.F(7), true), V(-4.6f, 0.032f, -4.7f), V(1.3f, 0.01f, 0.9f), 0.004f);
        Paw(k, V(-4.0f, 0.042f, -4.45f), M.F(5), 0.35f);
        Prefab(k, Furn + "riff_bed.prefab", V(-4.95f, 0.03f, -4.7f), 0f, 0.85f);
        Prefab(k, Furn + "riff_bowls.prefab", V(-3.55f, 0f, -4.7f), 0f);
        Prefab(k, Furn + "riff_toys.prefab", V(-5.3f, 0f, -5.4f), 20f);
    }

    // ---------------------------------------------------------------- the front: door mat, door posts, sill ledges with window boxes, the open sign easel (OpenSpot -1.9,-4.7 stays)

    static void Front(Kit k, Material wain)
    {
        Box(k.R(M.F(8), true), V(0, 0.018f, -5.5f), V(1.9f, 0.036f, 1.1f), 0.015f);
        Box(k.R(M.F(7), true), V(0, 0.038f, -5.5f), V(1.6f, 0.01f, 0.8f), 0.004f);
        foreach (float s in WorldTour.World.Rooms37.NoFrame ? new float[0] : new[] { -1f, 1f })   // ROOMS37: sills, posts and window boxes only framed the open side
        {
            Box(k.R(M.woodDark, true), V(s * 3.7f, 0.45f, -6.15f), V(5.2f, 0.9f, 0.3f), 0.03f, null, 2);
            Box(k.R(M.woodPale, true), V(s * 3.7f, 0.93f, -6.15f), V(5.3f, 0.05f, 0.42f), 0.02f);
            Box(k.R(M.woodDark, true), V(s * 1.15f, 1.2f, -6.15f), V(0.14f, 2.4f, 0.14f), 0.02f);
            for (int i = 0; i < 3; i++)
            {
                float x = s * (2.3f + i * 1.4f);
                Box(k.R(M.wood), V(x, 1.04f, -6.1f), V(0.9f, 0.16f, 0.26f), 0.02f);
                Bush(k, V(x, 1.1f, -6.1f), WorldTour.World.Pol36Build.BushSize(i), i + (s > 0 ? 5 : 0));   // POL36
                for (int f = 0; f < 3; f++) Ball(k.R(M.F(i * 2 + f + (s > 0 ? 3 : 0))), V(x - 0.25f + f * 0.25f, WorldTour.World.Pol36Build.FlowerY(i), -6.15f), V(0.08f, 0.08f, 0.08f), null, 6);
            }
        }
        Plant(k, V(-5.6f, 0, -5.6f), 1.3f, 12, true);
        Plant(k, V(5.6f, 0, -5.6f), 1.3f, 13, true);
        // the open sign: a slate on an A-frame with a lit cup picture, no words
        V3Sign(k);
    }

    static void V3Sign(Kit k)
    {
        Vector3 c = V(-1.9f, 0, -5.7f);
        foreach (float s in new[] { -1f, 1f }) { Box(k.R(M.woodDark), c + V(s * 0.32f, 0.5f, 0.12f), V(0.05f, 1.0f, 0.05f), 0.01f, Quaternion.Euler(-9f, 0, 0)); Box(k.R(M.woodDark), c + V(s * 0.32f, 0.5f, -0.12f), V(0.05f, 1.0f, 0.05f), 0.01f, Quaternion.Euler(9f, 0, 0)); }
        Box(k.R(M.lacquer[7]), c + V(0, 0.65f, -0.1f), V(0.8f, 0.95f, 0.05f), 0.02f, null, 2);
        Box(k.R(M.slate), c + V(0, 0.65f, -0.13f), V(0.68f, 0.83f, 0.02f), 0.005f);
        Lathe(k.R(M.paper), c + V(0, 0.52f, -0.16f), new[] { V2(0.1f, 0f), V2(0.1f, 0f), V2(0.13f, 0.18f), V2(0.11f, 0.18f), V2(0.08f, 0.02f) }, 14, Quaternion.Euler(-90f, 0, 0));
        Ring(k.R(M.bulb, false, null, ShadowCastingMode.Off), c + V(0, 0.9f, -0.16f), Quaternion.Euler(90f, 0, 0), 0.16f, 0.012f, 18, 4);
        BakedPoint(k, c + V(0, 1.1f, -0.5f), new Color(1f, 0.82f, 0.55f), 0.6f, 2.5f);
    }

    // ---------------------------------------------------------------- wall pictures, sconces

    static void Walls(Kit k, Material trim)
    {
        foreach (float z in new[] { -1.5f, 1.9f }) Frame(k, V(-W + 0.03f, 2.1f, z), FaceEast, 0.8f, 1.0f, (int)(z * 3f));
        foreach (float z in new[] { -2.1f, 1.8f }) { Frame(k, V(W - 0.03f, 2.0f, z), FaceWest, 0.8f, 1.0f, (int)(z * 2f) + 5); Sconce(k, V(W - 0.06f, 3.0f, z), FaceWest); }
    }
}
