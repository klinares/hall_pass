// BAKE22: builds the French bakery (Assets/World/Bake22/Bake22.unity) in the Phase 12 look, with the kit the cafe uses (Dress1Kit).
//   Unity.exe -batchmode -projectPath world_tour_unity -buildTarget WebGL -executeMethod Bake22Dress.Run [-dressBake off] [-cpuBake]   (builds the scene from nothing, bakes, saves; log WT_BAKE22_DRESS ok=1|0; always exits; NEVER -nographics)
//   Unity.exe ... -executeMethod Bake22Dress.Bundle -bundleOut <dir>        (the scene bundle "bake22" through Bake22Builder.BuildBundle; other places keep their lines)
//   Unity.exe ... -executeMethod Bake22Previews.Pictures -shotsOut <dir>    (pictures; after Run)
// Every run rebuilds the whole scene, so there is no Remove: delete Assets/World/Bake22/Bake22.unity (and its folder) to take the room out.
//
// The room is 10 x 9 m (x -5..5, z -4.5..4.5, north = +z), open to the south where the camera is: nothing there is taller than 0.14 m.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using WorldTour.World;
using WorldTour.World.Bake22;
using WorldTour.World.Gameplay;
using static Dress1;
using RMB = Slice12Kit.RMB;

public static class Bake22Dress
{
    public const string ScenePath = "Assets/World/Bake22/Bake22.unity", RootName = "Bake22", DressName = "Bake22Dress";
    const float H = 3.4f, W = 5.0f, D = 4.5f;

    // the places everything else is measured from (also read by Bake22Previews)
    public static readonly Vector3 Spawn = new Vector3(0f, 0f, -3.0f);
    public static readonly Vector3 ArrivalOffset = new Vector3(0f, 2.50f, -6.13f) * BakeRoom.CameraCloser;   // the carried hub camera: Hub12's offset (0, 6.5, -15.31) under the CAM12 hub preset (0.385, 0.40), a little nearer
    public const float ArrivalTilt = 9f, ArrivalFov = 45f;
    public static readonly Vector3 BenchTop = new Vector3(0f, 0.92f, 1.8f);
    public static readonly Vector3 BenchCam = new Vector3(0f, 2.22f, 0.70f), BenchLook = new Vector3(0f, 0.92f, 1.76f);
    public static readonly Vector3 OvenCam = new Vector3(3.2f, 1.62f, 2.35f), OvenLook = new Vector3(3.2f, 1.08f, 3.85f);
    public static readonly Vector3 CaseCam = new Vector3(2.7f, 1.98f, -2.45f), CaseLook = new Vector3(2.7f, 0.45f, -0.55f);
    public static readonly Vector3 Customer = new Vector3(-1.6f, 0f, -1.6f);   // beside the order card, not behind it (BUILD29)
    public static Vector3 SlotAt(int i) { bool back = i >= 6; return new Vector3(1.70f + (i % 6) * 0.40f, back ? 0.942f : 0.742f, back ? -0.36f : -0.75f); }

    public static void Run() { Dress1.Run("WT_BAKE22_DRESS", Build); }
    public static void Bundle() { Dress1.RunBundle("WT_BAKE22_BUNDLE", "WorldTour.World.Bake22.Editor.Bake22Builder", "BuildBundle"); }

    sealed class Pal
    {
        public Material brickDark, flame, mint, mintDeep, plaster, tileW, tileB, wood, woodDark, brick, marble, brass, copper, iron, steel, glass, china, paper, cream, slate, sack, flour, glow, soot, sky, stone, coral, butter, rose, leafA, leafB, bulb, road;
        public Material dough, crust, butterFood, glaze, chocolate, creamFood, fruit, leaf, metal, woodFood, paperFood, flourFood, food;
    }

    static Pal P;

    static void Materials()
    {
        P = new Pal();
        P.mint = Paint("d1_bake_mint", "#d3eee7", 0.3f);
        P.mintDeep = Paint("d1_bake_mint_deep", "#a9d6cd", 0.4f);
        P.plaster = Pbr("d1_bake_plaster", "plaster2", Hex("#fff3de"), 2.5f, 0.45f, 0.5f);
        P.tileW = Paint("d1_bake_tile_w", "#ece6da", 0.68f);
        P.tileB = Paint("d1_bake_tile_b", "#57505c", 0.68f);
        P.wood = Pbr("d1_bake_wood", "wood", Hex("#d3a877"), 2f, 0.8f, 0.9f);
        P.woodDark = Pbr("d1_bake_wood_dark", "wood", Hex("#85583a"), 2f, 0.8f, 0.9f);
        P.brick = Pbr("d1_bake_brick", "brick_red", Hex("#f0c3a2"), 1.3f, 0.9f, 0.6f);
        // white marble with soft grey veins, cooler and lighter than any dough: a little light of its own holds off the warm lamps
        P.marble = Paint("d1_bake_marble", "#e4eefc", 0.6f, 0f, new Color(0.035f, 0.07f, 0.14f));
        P.marble.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
        P.marble.SetTexture("_BaseMap", Veins()); P.marble.SetTextureScale("_BaseMap", new Vector2(0.53f, 0.53f));
        EditorUtility.SetDirty(P.marble);
        P.brickDark = Pbr("d1_bake_brick_dark", "brick_red", Hex("#5c382c"), 0.9f, 0.9f, 0.3f);
        P.brass = Paint("d1_bake_brass", "#d2a955", 0.74f, 0.9f);
        P.copper = Paint("d1_bake_copper", "#c97a4c", 0.72f, 0.9f);
        P.iron = Paint("d1_bake_iron", "#33302f", 0.45f, 0.6f);
        P.steel = Paint("d1_bake_steel", "#c3c9d0", 0.65f, 0.85f);
        P.glass = Paint("d1_bake_glass", "#dbeff4", 0.95f, 0f, null, 0.14f);
        P.china = Paint("d1_bake_china", "#f4eee4", 0.75f);
        P.paper = Paint("d1_bake_paper", "#f8f2e6", 0.2f);
        P.cream = Paint("d1_bake_cream_paint", "#f6e8c8", 0.35f);
        P.slate = Paint("d1_bake_slate", "#2f3d39", 0.2f);
        P.sack = Paint("d1_bake_sack", "#d8c096", 0.08f);
        P.flour = Paint("d1_bake_flour_white", "#fbf6ea", 0.05f);
        P.glow = Paint("d1_bake_glow", "#ff7a1e", 0.2f, 0f, new Color(1.25f, 0.36f, 0.04f));
        P.flame = Paint("d1_bake_flame_core", "#ffc43a", 0.2f, 0f, new Color(1.6f, 0.95f, 0.22f));
        P.soot = Paint("d1_bake_soot", "#3a2018", 0.1f);
        P.sky = Paint("d1_bake_sky", "#cfe6f7", 0.1f, 0f, new Color(1.05f, 1.22f, 1.42f));
        P.stone = Paint("d1_bake_stone", "#c9bfae", 0.2f);
        P.road = Paint("d1_bake_road", "#776a63", 0.15f);
        P.coral = Paint("d1_bake_coral", "#e88a70", 0.3f);
        P.butter = Paint("d1_bake_butter_paint", "#f2cf7a", 0.3f);
        P.rose = Paint("d1_bake_rose", "#e9a9b4", 0.3f);
        P.leafA = Paint("d1_bake_leaf_a", "#5c9a49", 0.35f);
        P.leafB = Paint("d1_bake_leaf_b", "#8cbd5c", 0.35f);
        P.bulb = Paint("d1_bake_bulb", "#fff1d2", 0.5f, 0f, new Color(2.4f, 1.9f, 1.25f));
        P.bulb.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        // what the bench draws with (BakeBenchPlace)
        P.dough = Paint("d1_bake_f_dough", "#f2dcab", 0.2f);
        P.crust = Paint("d1_bake_f_crust", "#d8913a", 0.35f);
        P.butterFood = Paint("d1_bake_f_butter", "#ffe27a", 0.5f);
        P.glaze = Paint("d1_bake_f_glaze", "#f59bb8", 0.86f);
        P.chocolate = Paint("d1_bake_f_chocolate", "#4a2414", 0.82f);
        P.creamFood = Paint("d1_bake_f_cream", "#fff4d8", 0.42f);
        P.fruit = Paint("d1_bake_f_fruit", "#e0283a", 0.84f);
        P.leaf = Paint("d1_bake_f_leaf", "#55a640", 0.35f);
        P.metal = Paint("d1_bake_f_metal", "#c9cfd6", 0.7f, 0.85f);
        P.woodFood = Pbr("d1_bake_f_wood", "wood", Hex("#e0b886"), 1f, 0.8f, 0.9f);
        P.paperFood = Paint("d1_bake_f_paper", "#f7f1e6", 0.3f);
        P.flourFood = Paint("d1_bake_f_flour", "#fffaf0", 0.05f);
        // the food itself: the characters' vertex-colour shader (no new shader)
        const string food = Dress1.MatDir + "/d1_bake_food.mat";
        var sh = Shader.Find("WorldTour/Char12");
        if (sh == null) throw new Exception("no shader WorldTour/Char12");
        P.food = AssetDatabase.LoadAssetAtPath<Material>(food);
        if (P.food == null) { P.food = new Material(sh); AssetDatabase.CreateAsset(P.food, food); }
        P.food.shader = sh; EditorUtility.SetDirty(P.food);
        // what Dress1's ceiling and surround take
        M = new Dress1.Mats { brass = P.brass, bulb = P.bulb, ceiling = P.plaster, backdrop = Paint("d1_bake_backdrop", "#4a3f48", 0.05f), ground = P.road };
    }

    public const string VeinsPath = "Assets/World/Bake22/bake22_marble_veins.png";

    /// <summary>The marble's veins, made here (128 px, tiling): near white with a few soft grey lines.</summary>
    static Texture2D Veins()
    {
        const int n = 128;
        var tex = new Texture2D(n, n, TextureFormat.RGB24, false);
        var px = new Color32[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = x / (float)n * Mathf.PI * 2f, v = y / (float)n * Mathf.PI * 2f;
                // whole numbers of waves both ways, so the edges meet
                float bend = Mathf.Sin(u + 2f * v) * 1.3f + Mathf.Sin(3f * u - v + 1.7f) * 0.6f + Mathf.Sin(5f * u + 4f * v + 0.4f) * 0.22f;
                float a = Mathf.Abs(Mathf.Sin((2f * u + v + bend) * 0.5f));
                float b = Mathf.Abs(Mathf.Sin((u - 3f * v + bend * 1.4f + 2f) * 0.5f));
                float vein = Mathf.Pow(Mathf.Clamp01(1f - a / 0.22f), 1.6f) * (0.65f + 0.35f * Mathf.Sin(3f * v + u)) + Mathf.Pow(Mathf.Clamp01(1f - b / 0.10f), 1.6f) * 0.4f;
                float cloud = 0.5f + 0.5f * Mathf.Sin(2f * u - 3f * v + bend);
                float g = 0.965f - 0.022f * cloud - 0.23f * Mathf.Clamp01(vein);
                px[y * n + x] = new Color32((byte)(g * 252f), (byte)(g * 253f), (byte)(Mathf.Min(1f, g * 1.012f) * 255f), 255);
            }
        tex.SetPixels32(px); tex.Apply();
        System.IO.File.WriteAllBytes(VeinsPath, tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(VeinsPath);
        var ti = (TextureImporter)AssetImporter.GetAtPath(VeinsPath);
        ti.textureType = TextureImporterType.Default; ti.maxTextureSize = 128; ti.mipmapEnabled = true; ti.wrapMode = TextureWrapMode.Repeat;
        ti.textureCompression = TextureImporterCompression.Compressed; ti.isReadable = false;
        ti.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(VeinsPath);
    }

    static Transform Spot(Transform parent, string name, Vector3 pos, Vector3? lookAt = null)
    {
        var t = new GameObject(name).transform; t.SetParent(parent, false); t.position = pos;
        if (lookAt.HasValue) t.rotation = Quaternion.LookRotation(lookAt.Value - pos, Vector3.up);
        return t;
    }

    static void Block(Transform parent, float x, float z, float radius) { var g = new GameObject("Block"); g.transform.SetParent(parent, false); g.transform.position = V(x, 0, z); g.AddComponent<Obstacle>().radius = radius; }

    static string Build()
    {
        Dirs();
        if (!AssetDatabase.IsValidFolder("Assets/World/Bake22")) throw new Exception("Assets/World/Bake22 is not there: install the package first");
        var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        ResetSceneLighting(ScenePath);
        Materials();
        var root = new GameObject(RootName).transform;
        var k = NewKit("bake22", DressName);
        var pretty = Child("PrettyOnly", k.Dress);
        var spots = Spots(root);
        spots.prettyOnly = pretty.gameObject;

        Shell(k);
        Windows(k, pretty);
        Street(k, pretty);
        Bench(k);
        Oven(k, spots, root);
        Case(k);
        Till(k);
        Shelves(k, pretty);
        Pans(k);
        Sacks(k, pretty);
        Basket(k);
        Decor(k, pretty);
        DogCorner(k);
        Surround(k, -10.8f, W + 0.3f, -D - 0.3f, D + 0.3f);
        Lighting(k, V(-4.8f, 0, -4.3f), V(4.8f, 0, 4.3f), 68f, 1.25f, 1.4f, "bakery");
        foreach (var at in new[] { V(2.0f, 2.62f, -0.55f), V(3.5f, 2.62f, -0.55f), V(0f, 2.72f, 1.7f), V(-2.7f, 2.72f, 0f) }) Lamp(k, at);
        BakedPoint(k, V(3.2f, 1.25f, 3.85f), new Color(1f, 0.55f, 0.2f), 1.6f, 2.2f);
        BakedPoint(k, V(3.2f, 1.2f, 3.3f), new Color(1f, 0.62f, 0.28f), 0.9f, 2.6f);
        BakedPoint(k, V(-4.2f, 2.0f, -0.2f), new Color(0.85f, 0.92f, 1f), 0.6f, 4.5f);
        // warm fill (BUILD29: the first pictures were dim next to the cafe): over the bench, the left floor and the case
        BakedPoint(k, V(0f, 2.4f, 0.4f), new Color(1f, 0.92f, 0.80f), 0.2f, 4.5f);
        BakedPoint(k, V(-2.6f, 2.6f, 2.4f), new Color(1f, 0.90f, 0.76f), 0.4f, 4.5f);
        BakedPoint(k, V(2.6f, 2.5f, -2.2f), new Color(1f, 0.90f, 0.76f), 0.3f, 4.5f);
        k.Flush();
        BakeAndSave(sc, ScenePath);
        var sight = Sightlines(k.Dress);
        Rooms37Build.NearWall(new Rooms37Build.Spec   // ROOMS37: the bakery's fourth wall and beams (after the sightlines: it is off unless the lens is inside)
        {
            Parent = k.Dress, Prefix = "d1_bake22_nw37", MeshDir = MeshDir, FaceZ = -D, XMin = -W, XMax = W, Height = H, FarZ = D,
            DoorWidth = 1.7f, DoorHeight = 2.5f, WindowX = new[] { -3.0f, 3.0f }, WindowWidth = 2.6f, Sill = 0.9f, Head = 2.6f, Wall = P.plaster, Wain = P.mint, Trim = P.cream, Door = P.wood,
            Glass = P.sky, Brass = P.brass, Beam = P.woodDark, Art = P.rose, Art2 = P.coral, Pot = P.coral, LeafA = P.leafA, LeafB = P.leafB, Wood = P.woodDark,
        });
        int meshes = Finish();
        SaveScene(sc, ScenePath);
        long tris = k.Dress.GetComponentsInChildren<MeshFilter>(true).Where(f => f.sharedMesh != null).Sum(f => (long)f.sharedMesh.GetIndexCount(0) / 3);
        return "vertices=" + k.Vertices + " tris=" + tris + " lamps=" + k.Lamps + " meshes=" + meshes + " " + sight;
    }

    // ---------------------------------------------------------------- spots and the contract's values

    static BakeRoomSpots Spots(Transform root)
    {
        var spn = Spot(root, "PlayerSpawn", Spawn);
        var wp = new GameObject("PlaceInfo").AddComponent<WorldPlace>(); wp.transform.SetParent(root, false); wp.placeId = "coffee"; wp.interior = "bake22";
        var s = new GameObject("BakeRoomSpots").AddComponent<BakeRoomSpots>(); s.transform.SetParent(root, false);
        s.spawn = spn;
        s.doorSpot = Spot(root, "DoorOut", V(0f, 0f, -4.1f));
        s.customerSpot = Spot(root, "CounterSpot", Customer, Customer + V(1f, 0, 1.2f));   // where her customer stands (BakeRoom looks for this name)
        Spot(root, "CustomerIn", V(0.5f, 0f, -4.2f));
        s.serveSpot = Spot(root, "ServeSpot", V(0.3f, 0f, -0.8f), Customer);
        s.benchSpot = Spot(root, "BenchSpot", V(0f, 0f, 0.8f), V(0f, 0f, 2f));
        s.ovenSpot = Spot(root, "OvenSpot", V(3.2f, 0f, 2.6f), V(3.2f, 0f, 4f));
        s.caseSpot = Spot(root, "CaseSpot", V(2.7f, 0f, -1.7f), V(2.7f, 0f, 0f));
        s.tillSpot = Spot(root, "TillSpot", V(4.5f, 0f, -1.6f), V(4.5f, 0f, 0f));
        s.dogMatSpot = Spot(root, "DogMatSpot", V(-2.4f, 0f, -3.6f));
        s.signSpot = Spot(root, "SignSpot", V(0f, 3.02f, D - 0.09f));
        s.boardSpot = Spot(root, "BoardSpot", V(W - 0.1f, 1.95f, 1.2f), V(W - 2f, 1.95f, 1.2f));
        // the contract's component, saved in the scene on the same object
        var b = s.gameObject.AddComponent<BakeBenchPlace>(); s.place = b;
        b.bench = Spot(root, "Bench", BenchTop);
        b.benchView = Spot(root, "BenchView", BenchCam, BenchLook);
        b.ovenView = Spot(root, "OvenView", OvenCam, OvenLook);
        b.caseView = Spot(root, "CaseView", CaseCam, CaseLook);
        b.ovenShelf = Spot(root, "OvenShelf", V(3.2f, 0.935f, 3.95f));
        var slots = Child("CaseSlots", root);
        for (int i = 0; i < 12; i++) b.caseSlots[i] = Spot(slots, "CaseSlot_" + i, SlotAt(i));
        b.dough = P.dough; b.crust = P.crust; b.butter = P.butterFood; b.glaze = P.glaze; b.chocolate = P.chocolate; b.cream = P.creamFood; b.fruit = P.fruit; b.leaf = P.leaf;
        b.metal = P.metal; b.wood = P.woodFood; b.paper = P.paperFood; b.flour = P.flourFood; b.food = P.food;
        BakeFoodMeshes.Food = P.food;
        return s;
    }

    // ---------------------------------------------------------------- floor, walls, panelling, brass

    static void Shell(Kit k)
    {
        Box(k.R(P.tileB, true), V(0, -0.06f, 0), V(W * 2 + 0.4f, 0.12f, D * 2 + 0.3f), 0f);
        var white = k.R(P.tileW, true);
        for (int i = 0; i < 20; i++)
            for (int j = 0; j < 18; j++)
                if (((i + j) & 1) == 0) Box(white, V(-W + 0.25f + i * 0.5f, 0.003f, -D + 0.25f + j * 0.5f), V(0.494f, 0.006f, 0.494f), 0f);
        // and on past the open front (nothing walks there): the camera looks a little below the room
        Box(k.R(P.tileB, true), V(0, -0.062f, -D - 1.25f), V(W * 2 + 0.4f, 0.12f, 2.2f), 0f);
        for (int i = 0; i < 20; i++)
            for (int j = -5; j < 0; j++)
                if (((i + j) & 1) == 0) Box(white, V(-W + 0.25f + i * 0.5f, 0.001f, -D + 0.25f + j * 0.5f), V(0.494f, 0.006f, 0.494f), 0f);
        Box(k.R(P.plaster, true), V(0, H * 0.5f, D + 0.15f), V(W * 2 + 0.6f, H, 0.3f), 0f);
        Box(k.R(P.plaster, true), V(W + 0.15f, H * 0.5f, 0), V(0.3f, H, D * 2), 0f);
        SideWall(k, P.plaster, -W, -1f, 0.3f, H, -D, D, new[] { -0.2f }, 4.0f, 0.55f, 2.9f);
        // panelling: back, east, and under and beside the window on the west
        Wainscot(k, V(-W, 0, D), V(W, 0, D), V(0, 0, -1));
        Wainscot(k, V(W, 0, D), V(W, 0, -D), V(-1, 0, 0));
        Wainscot(k, V(-W, 0, 1.85f), V(-W, 0, D), V(1, 0, 0));
        Wainscot(k, V(-W, 0, -D), V(-W, 0, -2.25f), V(1, 0, 0));
        Box(k.R(P.mint, true), V(-W + 0.02f, 0.26f, -0.2f), V(0.04f, 0.52f, 4.0f), 0f);
        Box(k.R(P.cream, true), V(0, H - 0.08f, D - 0.07f), V(W * 2, 0.16f, 0.14f), 0.04f, null, 2);
        foreach (float s in new[] { -1f, 1f }) Box(k.R(P.cream, true), V(s * (W - 0.07f), H - 0.08f, 0), V(0.14f, 0.16f, D * 2), 0.04f, null, 2);
        CeilingQuad(k, H - 0.002f, -W, W, -D, D);
        // the open south side: a low stone step, and a wall only the sun sees
        foreach (float s in new[] { -1f, 1f }) Box(k.R(P.stone, true), V(s * 3.05f, 0.05f, -D - 0.08f), V(3.9f, 0.12f, 0.16f), 0.02f);
        var so = k.R(P.iron, false, k.Room, ShadowCastingMode.ShadowsOnly);
        Box(so, V(0, H + 0.2f, 0), V(W * 2 + 1f, 0.4f, D * 2 + 1f), 0f);
        Box(so, V(0, H * 0.5f, -D - 0.32f), V(W * 2 + 1f, H, 0.12f), 0f);
    }

    /// <summary>Pale blue-green panels from a to b (floor points on the wall's inner face), <paramref name="into"/> = into the room, with a brass rail on top.</summary>
    static void Wainscot(Kit k, Vector3 a, Vector3 b, Vector3 into)
    {
        Vector3 along = b - a; float len = along.magnitude; along /= len;
        var rot = Quaternion.LookRotation(into, Vector3.up);   // local x runs along the wall
        Vector3 mid = (a + b) * 0.5f;
        Box(k.R(P.mint, true), mid + into * 0.02f + V(0, 0.62f, 0), V(len, 1.24f, 0.04f), 0f, rot);
        int n = Mathf.Max(1, Mathf.RoundToInt(len / 1.0f));
        float w = len / n;
        for (int i = 0; i < n; i++)
        {
            Vector3 c = a + along * (w * (i + 0.5f)) + into * 0.045f;
            Box(k.R(P.mintDeep, true), c + V(0, 0.64f, 0), V(w - 0.22f, 0.80f, 0.014f), 0.006f, rot);
            Box(k.R(P.mint, true), c + into * 0.008f + V(0, 0.64f, 0), V(w - 0.32f, 0.70f, 0.014f), 0.006f, rot);
        }
        Box(k.R(P.mintDeep, true), mid + into * 0.05f + V(0, 0.07f, 0), V(len, 0.14f, 0.03f), 0.008f, rot);
        Box(k.R(P.brass), mid + into * 0.065f + V(0, 1.27f, 0), V(len - 0.1f, 0.035f, 0.035f), 0.014f, rot, 2);
    }

    // ---------------------------------------------------------------- the tall shop window (west) and the street behind it

    static void Windows(Kit k, Transform pretty)
    {
        const float z0 = -2.2f, z1 = 1.8f, sill = 0.55f, head = 2.9f, x = -W;
        var fr = k.R(P.cream);
        Box(fr, V(x + 0.05f, sill - 0.01f, -0.2f), V(0.36f, 0.07f, 4.15f), 0.02f);
        Box(fr, V(x, head + 0.02f, -0.2f), V(0.16f, 0.12f, 4.15f), 0.02f);
        for (int i = 0; i <= 3; i++) Box(fr, V(x - 0.05f, (sill + head) * 0.5f, z0 + (z1 - z0) * i / 3f), V(0.10f, head - sill, i == 0 || i == 3 ? 0.12f : 0.07f), 0.015f);
        Box(fr, V(x - 0.05f, 2.35f, -0.2f), V(0.08f, 0.06f, 4f), 0.012f);
        Box(k.R(P.glass), V(x - 0.12f, (sill + head) * 0.5f, -0.2f), V(0.008f, head - sill, 4f), 0f);
        // a brass rail for the little curtain across the bottom, and the loaves on the sill
        Box(k.R(P.brass), V(x + 0.02f, 1.05f, -0.2f), V(0.025f, 0.025f, 3.95f), 0.01f);
        for (int i = 0; i < 3; i++)
        {
            float z = -1.45f + i * 1.25f;
            Lathe(k.R(P.china, false, pretty), V(x + 0.1f, sill + 0.025f, z), new[] { V2(0, 0), V2(0.11f, 0), V2(0.03f, 0.04f), V2(0.025f, 0.12f), V2(0.19f, 0.14f), V2(0.19f, 0.155f), V2(0, 0.155f) }, 20);
            Food(pretty, "window_" + i, i == 1 ? "strawberry_tart" : i == 0 ? "croissant" : "macaron", V(x + 0.1f, sill + 0.18f, z), 90f + i * 25f, i == 0 ? 0.9f : 1f, i == 1);
        }
    }

    static void Street(Kit k, Transform pretty)
    {
        const float x = -8.9f;
        Box(k.R(P.road, false, k.Backdrop, ShadowCastingMode.Off), V(-7.2f, -0.07f, 1.5f), V(3.8f, 0.1f, 15f), 0f);
        Box(k.R(P.stone, false, k.Room, ShadowCastingMode.Off), V(-5.85f, -0.02f, 1.5f), V(1.1f, 0.06f, 15f), 0.01f);
        var walls = new[] { P.coral, P.butter, P.rose, P.mintDeep };
        for (int i = 0; i < 4; i++)
        {
            float z = -3.6f + i * 3.4f, h = i % 2 == 0 ? 3.3f : 3.9f;
            Box(k.R(walls[i], false, k.Room, ShadowCastingMode.Off), V(x, h * 0.5f, z), V(0.3f, h, 3.3f), 0.03f);
            Box(k.R(P.slate, false, k.Room, ShadowCastingMode.Off), V(x + 0.05f, h + 0.14f, z), V(0.55f, 0.28f, 3.4f), 0.06f);
            for (int w = -1; w <= 1; w += 2)
                foreach (float y in new[] { 1.25f, 2.55f })
                {
                    Vector3 c = V(x + 0.17f, y, z + w * 0.75f);
                    Box(k.R(P.cream, false, k.Room, ShadowCastingMode.Off), c, V(0.05f, 0.85f, 0.66f), 0.01f);
                    Box(k.R(P.slate, false, k.Room, ShadowCastingMode.Off), c + V(0.03f, 0, 0), V(0.02f, 0.72f, 0.52f), 0f);
                    Box(k.R(P.cream, false, k.Room, ShadowCastingMode.Off), c + V(0.045f, 0, 0), V(0.015f, 0.72f, 0.04f), 0f);
                    foreach (float s in new[] { -0.45f, 0.45f }) Box(k.R(P.mintDeep, false, pretty, ShadowCastingMode.Off), c + V(0.02f, 0, s), V(0.05f, 0.8f, 0.2f), 0.01f);
                    if (y < 2f) Box(k.R(P.woodDark, false, pretty, ShadowCastingMode.Off), c + V(0.1f, -0.5f, 0), V(0.18f, 0.14f, 0.7f), 0.03f);
                    if (y < 2f) for (int f = 0; f < 4; f++) Ball(k.R(f % 2 == 0 ? P.rose : P.leafA, false, pretty, ShadowCastingMode.Off), c + V(0.12f, -0.38f, -0.24f + f * 0.16f), V(0.15f, 0.14f, 0.16f), null, 8);
                }
        }
        // a street lamp and a tub with a bush
        Cyl(k.R(P.iron, false, pretty), V(-6.4f, 0, 1.05f), 0.035f, 2.5f, 10);
        Ball(k.R(P.bulb, false, pretty, ShadowCastingMode.Off), V(-6.4f, 2.62f, 1.05f), V(0.22f, 0.28f, 0.22f), null, 12);
        Lathe(k.R(P.iron, false, pretty), V(-6.4f, 2.76f, 1.05f), new[] { V2(0.18f, 0), V2(0.18f, 0), V2(0.02f, 0.12f), V2(0, 0.12f) }, 12);
        Lathe(k.R(P.coral, false, pretty), V(-6.0f, 0, -1.1f), new[] { V2(0, 0), V2(0.18f, 0), V2(0.25f, 0.34f), V2(0, 0.34f) }, 16);
        for (int i = 0; i < 5; i++) Ball(k.R(i % 2 == 0 ? P.leafA : P.leafB, false, pretty), V(-6.0f + Mathf.Cos(i * 1.3f) * 0.13f, 0.52f + (i % 3) * 0.08f, -1.1f + Mathf.Sin(i * 1.3f) * 0.13f), V(0.3f, 0.3f, 0.3f), null, 10);
        Box(k.R(P.sky, false, k.Room, ShadowCastingMode.Off), V(-10.5f, 3.5f, 1.5f), V(0.05f, 8f, 17f), 0f);
    }

    // ---------------------------------------------------------------- the marble bench (top face at y 0.92; work area 1.6 x 0.9 kept empty)

    static void Bench(Kit k)
    {
        float z = BenchTop.z;
        Box(k.R(P.marble, true), V(0, BenchTop.y - 0.03f, z), V(1.86f, 0.06f, 1.02f), 0.018f, null, 2);
        Box(k.R(P.woodDark, true), V(0, 0.43f, z + 0.02f), V(1.68f, 0.84f, 0.88f), 0.02f);
        for (int i = -1; i <= 1; i++)
        {
            Box(k.R(P.mint, true), V(i * 0.54f, 0.43f, z - 0.43f), V(0.46f, 0.62f, 0.02f), 0.008f);
            Ball(k.R(P.brass), V(i * 0.54f, 0.62f, z - 0.455f), V(0.035f, 0.035f, 0.035f), null, 8);
        }
        Box(k.R(P.brass), V(0, 0.80f, z - 0.52f), V(1.7f, 0.025f, 0.025f), 0.01f);
        foreach (float s in new[] { -0.8f, 0.8f }) Box(k.R(P.brass), V(s, 0.81f, z - 0.48f), V(0.02f, 0.02f, 0.1f), 0.006f);
    }

    // ---------------------------------------------------------------- the brick oven with its glowing window; the door is a thing of its own

    static void Oven(Kit k, BakeRoomSpots s, Transform root)
    {
        const float cx = 3.2f, front = 3.58f;
        float depth = D - front, zc = front + depth * 0.5f;
        var br = k.R(P.brick, true);
        Box(br, V(cx, 0.425f, zc), V(2.1f, 0.85f, depth), 0.02f);
        foreach (float sd in new[] { -1f, 1f }) Box(br, V(cx + sd * 0.76f, 1.18f, zc), V(0.58f, 0.66f, depth), 0.02f);
        Box(br, V(cx, 1.88f, zc), V(2.1f, 0.74f, depth), 0.02f);
        Box(br, V(cx, 2.36f, zc + 0.08f), V(1.5f, 0.24f, depth - 0.16f), 0.08f, null, 2);
        Box(br, V(cx, 2.92f, D - 0.22f), V(0.55f, 0.95f, 0.4f), 0.02f);
        // arch of darker bricks and the stone lips
        for (int i = 0; i <= 10; i++)
        {
            float a = Mathf.PI * i / 10f;
            Box(k.R(i % 2 == 0 ? P.brick : P.coral, true), V(cx + Mathf.Cos(a) * 0.55f, 1.46f + Mathf.Sin(a) * 0.30f, front - 0.02f), V(0.16f, 0.13f, 0.07f), 0.015f, Quaternion.Euler(0, 0, a * Mathf.Rad2Deg - 90f));
        }
        Box(k.R(P.stone, true), V(cx, 0.875f, front - 0.01f), V(1.06f, 0.07f, 0.14f), 0.015f);
        Box(k.R(P.stone, true), V(cx, 2.27f, front + 0.02f), V(2.2f, 0.07f, 0.14f), 0.015f);
        Box(k.R(P.wood, true), V(cx, 2.33f, front + 0.02f), V(2.24f, 0.05f, 0.2f), 0.015f);
        // inside: dark walls, the baking stone, the glow at the back and embers
        Box(k.R(P.brickDark, true), V(cx, 1.20f, D - 0.078f), V(0.94f, 0.66f, 0.012f), 0f);
        foreach (float sd in new[] { -1f, 1f }) Box(k.R(P.soot), V(cx + sd * 0.462f, 1.20f, zc + 0.05f), V(0.015f, 0.66f, depth - 0.1f), 0f);
        Box(k.R(P.soot), V(cx, 1.512f, zc + 0.05f), V(0.94f, 0.015f, depth - 0.1f), 0f);
        Box(k.R(P.stone), V(cx, 0.895f, zc + 0.05f), V(0.93f, 0.05f, depth - 0.1f), 0.01f);
        var glow = k.R(P.glow, false, k.Room, ShadowCastingMode.Off);
        for (int i = 0; i < 9; i++)
        {
            float x = cx - 0.38f + i * 0.095f, h = 0.10f + 0.09f * Mathf.Abs(Mathf.Sin(i * 2.3f));
            Lathe(glow, V(x, 0.93f, D - 0.11f), new[] { V2(0, 0), V2(0.035f, 0.02f), V2(0.045f, h * 0.45f), V2(0.012f, h * 0.85f), V2(0, h) }, 8, null, V(1f, 1f, 0.5f));
            // a yellow heart in front of each, so the fire reads as fire and not as cut paper
            Lathe(k.R(P.flame, false, k.Room, ShadowCastingMode.Off), V(x + 0.008f, 0.93f, D - 0.135f), new[] { V2(0, 0), V2(0.020f, 0.012f), V2(0.026f, h * 0.24f), V2(0.008f, h * 0.45f), V2(0, h * 0.56f) }, 8, null, V(1f, 1f, 0.5f));
        }
        for (int i = 0; i < 12; i++) Ball(glow, V(cx - 0.40f + i * 0.072f, 0.925f, D - 0.15f - (i % 3) * 0.03f), V(0.07f, 0.035f, 0.06f), null, 8);
        // a wooden peel leaning at the side, a basket of logs under
        Box(k.R(P.wood), V(4.42f, 0.9f, front - 0.05f), V(0.04f, 1.7f, 0.04f), 0.012f, Quaternion.Euler(0, 0, 6f));
        Box(k.R(P.wood), V(4.34f, 1.82f, front - 0.05f), V(0.26f, 0.32f, 0.025f), 0.02f, Quaternion.Euler(0, 0, 6f));
        for (int i = 0; i < 5; i++) Cyl(k.R(P.woodDark), V(2.45f + (i % 3) * 0.17f + (i > 2 ? 0.085f : 0f), 0.09f + (i > 2 ? 0.14f : 0f), front - 0.28f), 0.075f, 0.3f, 10, Quaternion.Euler(90f, 0, 0));

        // the door: hinge along its bottom edge. Turned 180 degrees so that a positive turn about its own x brings the top toward her (BenchStepsBake turns it by +85).
        var r = new RMB();
        Vector3 size = V(0.98f, 0.66f, 0.045f);
        r.Box(V(0, 0.04f, 0), V(size.x, 0.08f, size.z), 0.012f, 0, 1);
        r.Box(V(0, 0.62f, 0), V(size.x, 0.08f, size.z), 0.012f, 0, 1);
        foreach (float sd in new[] { -1f, 1f }) r.Box(V(sd * 0.45f, 0.33f, 0), V(0.08f, 0.52f, size.z), 0.012f, 0, 1);
        r.Box(V(0, 0.33f, 0), V(0.022f, 0.52f, 0.02f), 0.006f, 0, 1);
        r.Box(V(0, 0.33f, -0.005f), V(0.84f, 0.52f, 0.006f), 0f, 1, 0);
        r.Box(V(0, 0.615f, 0.065f), V(0.6f, 0.032f, 0.032f), 0.014f, 2, 2);
        foreach (float sd in new[] { -1f, 1f }) r.Box(V(sd * 0.27f, 0.615f, 0.035f), V(0.025f, 0.025f, 0.06f), 0.006f, 2, 1);
        var mesh = r.SaveTo(MeshDir, "d1_bake22_ovendoor", false);
        var holder = Spot(root, "OvenDoor", V(cx, 0.91f, front - 0.085f));
        holder.rotation = Quaternion.Euler(0, 180f, 0);
        var g = Slice12Kit.Object3D("OvenDoorMesh", holder, mesh, new[] { P.iron, P.glass, P.brass }, false, false);
        GameObjectUtility.SetStaticEditorFlags(g, 0);
        g.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        s.place.ovenDoor = holder;
    }

    // ---------------------------------------------------------------- the glass case (12 places), the till

    static void Case(Kit k)
    {
        const float cx = 2.7f, z = -0.55f;
        Box(k.R(P.woodDark, true), V(cx, 0.335f, z), V(2.6f, 0.67f, 0.8f), 0.02f);
        for (int i = 0; i < 4; i++)
        {
            float x = 1.72f + i * 0.65f;
            Box(k.R(P.mint, true), V(x, 0.35f, z - 0.41f), V(0.54f, 0.46f, 0.02f), 0.008f);
            Box(k.R(P.mintDeep, true), V(x, 0.35f, z - 0.422f), V(0.42f, 0.34f, 0.012f), 0.005f);
        }
        Box(k.R(P.brass), V(cx, 0.09f, z - 0.45f), V(2.62f, 0.035f, 0.035f), 0.014f, null, 2);
        Box(k.R(P.marble, true), V(cx, 0.69f, z), V(2.66f, 0.04f, 0.86f), 0.012f);
        Box(k.R(P.china, true), V(cx, 0.725f, z - 0.20f), V(2.5f, 0.032f, 0.36f), 0.008f);
        Box(k.R(P.china, true), V(cx, 0.825f, z + 0.19f), V(2.5f, 0.232f, 0.38f), 0.012f);
        for (int i = 0; i < 12; i++) Cyl(k.R(P.paper), SlotAt(i) - V(0, 0.002f, 0), 0.165f, 0.003f, 20);
        var br = k.R(P.brass);
        foreach (float x in new[] { 1.41f, 3.99f })
        {
            Box(br, V(x, 1.035f, z - 0.41f), V(0.026f, 0.66f, 0.026f), 0.01f);
            Box(br, V(x, 0.99f, z + 0.41f), V(0.026f, 0.57f, 0.026f), 0.01f);
            Box(br, V(x, 1.32f, z), V(0.022f, 0.022f, 0.84f), 0.008f, Quaternion.Euler(-7.2f, 0, 0));
            Box(k.R(P.glass), V(x, 1.0f, z), V(0.006f, 0.56f, 0.8f), 0f);
        }
        Box(br, V(cx, 1.37f, z - 0.41f), V(2.6f, 0.026f, 0.026f), 0.01f, null, 2);
        Box(br, V(cx, 1.27f, z + 0.41f), V(2.6f, 0.022f, 0.022f), 0.008f);
        Box(br, V(cx, 0.72f, z - 0.42f), V(2.6f, 0.018f, 0.022f), 0.006f);
        Box(k.R(P.glass), V(cx, 1.045f, z - 0.415f), V(2.56f, 0.63f, 0.006f), 0f);
        Box(k.R(P.glass), V(cx, 1.323f, z), V(2.56f, 0.006f, 0.82f), 0f, Quaternion.Euler(-7.0f, 0, 0));
    }

    static void Till(Kit k)
    {
        const float x = 4.52f, z = -0.55f;
        Box(k.R(P.woodDark, true), V(x, 0.46f, z), V(0.86f, 0.92f, 0.8f), 0.02f);
        Box(k.R(P.mint, true), V(x, 0.46f, z - 0.41f), V(0.66f, 0.66f, 0.02f), 0.008f);
        Box(k.R(P.marble, true), V(x, 0.945f, z), V(0.94f, 0.05f, 0.88f), 0.016f);
        Box(k.R(P.brass), V(x + 0.05f, 1.07f, z), V(0.42f, 0.2f, 0.34f), 0.05f, null, 3);
        Box(k.R(P.brass), V(x + 0.05f, 1.20f, z + 0.06f), V(0.36f, 0.09f, 0.18f), 0.035f, null, 2);
        Box(k.R(P.cream), V(x + 0.05f, 1.29f, z + 0.08f), V(0.22f, 0.09f, 0.04f), 0.01f);
        for (int i = 0; i < 4; i++) for (int j = 0; j < 3; j++) Cyl(k.R(P.china), V(x - 0.07f + i * 0.08f, 1.165f, z - 0.12f + j * 0.06f), 0.022f, 0.02f, 10);
        Lathe(k.R(P.brass), V(x - 0.3f, 0.97f, z - 0.2f), new[] { V2(0, 0), V2(0.07f, 0), V2(0.065f, 0.03f), V2(0.02f, 0.06f), V2(0.012f, 0.08f), V2(0, 0.08f) }, 16);
    }

    // ---------------------------------------------------------------- jar shelves (back left), copper pans, flour sacks, baguettes

    static void Shelves(Kit k, Transform pretty)
    {
        float z = D - 0.19f;
        foreach (float y in new[] { 0.5f, 1.45f, 1.95f, 2.45f })
        {
            Box(k.R(P.wood, true), V(-3.25f, y, z), V(2.7f, 0.04f, 0.36f), 0.012f);
            foreach (float x in new[] { -4.4f, -2.1f }) Box(k.R(P.brass), V(x, y - 0.08f, z + 0.08f), V(0.03f, 0.12f, 0.16f), 0.01f);
        }
        var fill = new[] { P.flour, P.coral, P.butter, P.woodDark, P.rose, P.sack, P.leafB };
        int n = 0;
        foreach (float y in new[] { 1.47f, 1.97f, 2.47f, 0.52f })
            for (int j = 0; j < 7; j++, n++)
            {
                Transform parent = j % 2 == 1 && y > 2f ? pretty : null;
                float x = -4.38f + j * 0.38f, h = 0.2f + 0.07f * ((n * 5) % 3);
                Lathe(k.R(fill[n % fill.Length], false, parent), V(x, y, z), new[] { V2(0, 0), V2(0.10f, 0), V2(0.108f, 0.02f), V2(0.108f, h * 0.72f), V2(0, h * 0.74f) }, 14);
                Lathe(k.R(P.glass, false, parent), V(x, y, z), new[] { V2(0.115f, 0.005f), V2(0.118f, h * 0.82f), V2(0.085f, h * 0.96f), V2(0.085f, h) }, 14);
                Lathe(k.R(n % 3 == 0 ? P.coral : P.brass, false, parent), V(x, y + h, z), new[] { V2(0.095f, 0), V2(0.095f, 0), V2(0.095f, 0.028f), V2(0.07f, 0.042f), V2(0, 0.042f) }, 14);
            }
        // a sign panel over the bench with a golden paw (the shop's name waits for approval: no words here)
        Box(k.R(P.brass, true), V(0, 3.02f, D - 0.04f), V(1.9f, 0.52f, 0.05f), 0.02f);
        Box(k.R(P.cream, true), V(0, 3.02f, D - 0.075f), V(1.76f, 0.40f, 0.03f), 0.012f);
        Ball(k.R(P.brass), V(0, 2.975f, D - 0.095f), V(0.17f, 0.14f, 0.03f), null, 14);
        for (int i = 0; i < 4; i++) { float a = (-55f + i * 36.7f) * Mathf.Deg2Rad; Ball(k.R(P.brass), V(Mathf.Sin(a) * 0.135f, 3.0f + Mathf.Cos(a) * 0.12f, D - 0.095f), V(0.062f, 0.072f, 0.03f), null, 10); }
    }

    static void Pans(Kit k)
    {
        float z = D - 0.1f;
        Box(k.R(P.brass), V(0, 2.55f, z - 0.03f), V(2.5f, 0.03f, 0.03f), 0.012f, null, 2);
        var face = Quaternion.Euler(-90f, 0, 0);
        float[] r = { 0.13f, 0.17f, 0.21f, 0.18f, 0.15f, 0.11f };
        float x = -1.12f;
        foreach (float rr in r)
        {
            x += rr * 0.5f;
            float y = 2.55f - 0.2f - rr;
            Lathe(k.R(P.copper), V(x, y, z + 0.04f), new[] { V2(0, 0), V2(rr * 0.82f, 0), V2(rr, 0.07f), V2(rr * 1.04f, 0.075f), V2(rr * 0.93f, 0.075f), V2(rr * 0.78f, 0.015f), V2(0, 0.015f) }, 22, face);
            Box(k.R(P.copper), V(x, y + rr + 0.085f, z - 0.015f), V(0.032f, 0.19f, 0.016f), 0.007f);
            x += rr * 1.5f + 0.06f;
        }
    }

    static void Sacks(Kit k, Transform pretty)
    {
        Sack(k, V(-1.55f, 0, 4.12f), 1f, 10f, null);
        Sack(k, V(-1.05f, 0, 4.18f), 0.9f, -15f, null);
        Sack(k, V(-1.32f, 0.5f, 4.18f), 0.72f, 35f, pretty);
        Sack(k, V(1.45f, 0, 4.12f), 1.05f, -8f, null);
    }

    static void Sack(Kit k, Vector3 at, float s, float yaw, Transform parent)
    {
        var r = k.R(P.sack, false, parent);
        var rot = Quaternion.Euler(0, yaw, 0);
        Lathe(r, at, new[] { V2(0, 0), V2(0.2f, 0), V2(0.27f, 0.08f), V2(0.28f, 0.25f), V2(0.23f, 0.42f), V2(0.13f, 0.52f), V2(0.08f, 0.55f), V2(0.11f, 0.62f), V2(0.13f, 0.65f), V2(0, 0.63f) }, 18, rot, V(s, s, s * 0.85f));
        Ring(k.R(P.woodDark, false, parent), at + V(0, 0.55f * s, 0), Quaternion.identity, 0.085f * s, 0.014f * s, 16, 6);
        Ball(k.R(P.flour, false, parent), at + rot * V(0, 0.3f, -0.235f) * s, V(0.16f, 0.16f, 0.02f) * s, rot, 12);
    }

    static void Basket(Kit k)
    {
        Vector3 c = V(4.5f, 0, 0.75f);
        Lathe(k.R(P.wood), c, new[] { V2(0, 0), V2(0.25f, 0), V2(0.31f, 0.2f), V2(0.34f, 0.55f), V2(0.36f, 0.58f), V2(0.30f, 0.58f), V2(0.27f, 0.2f), V2(0, 0.05f) }, 24);
        for (float y = 0.1f; y < 0.55f; y += 0.11f) Ring(k.R(P.woodDark), c + V(0, y, 0), Quaternion.identity, 0.265f + 0.14f * y + 0.006f, 0.013f, 24, 6);
        var mesh = FoodMesh("baguette", "", false);
        for (int i = 0; i < 7; i++)
        {
            float a = i * 2.4f, rr = i == 0 ? 0f : 0.15f;
            var g = Slice12Kit.Object3D("Baguette_" + i, k.Props, mesh, new[] { P.food }, false, false);
            g.transform.position = c + V(Mathf.Cos(a) * rr, 0.62f + (i % 3) * 0.04f, Mathf.Sin(a) * rr);
            g.transform.rotation = Quaternion.FromToRotation(Vector3.right, V(Mathf.Cos(a) * 0.22f, 1f, Mathf.Sin(a) * 0.22f).normalized);
            g.transform.localScale = Vector3.one * (1.05f + 0.04f * (i % 3));
        }
    }

    // ---------------------------------------------------------------- chalk board, pictures, sconces, mats

    static void Decor(Kit k, Transform pretty)
    {
        // chalk board on the east wall: drawings only
        float x = W - 0.07f;
        Box(k.R(P.woodDark, true), V(x, 1.98f, 1.2f), V(0.06f, 1.06f, 1.6f), 0.02f);
        Box(k.R(P.slate, true), V(x - 0.035f, 1.98f, 1.2f), V(0.012f, 0.9f, 1.44f), 0.003f);
        float fx = x - 0.05f;
        for (int i = 0; i <= 8; i++)
        {
            float a = Mathf.PI * (0.1f + 0.8f * i / 8f), t = 0.035f + 0.05f * Mathf.Sin(Mathf.PI * i / 8f);
            Ball(k.R(P.butter), V(fx, 2.03f + Mathf.Sin(a) * 0.17f, 1.55f + Mathf.Cos(a) * 0.27f), V(0.014f, t * 1.7f, t), Quaternion.Euler((a - Mathf.PI * 0.5f) * Mathf.Rad2Deg, 0, 0), 10);
        }
        foreach (var at in new[] { V2(2.22f, 0.72f), V2(1.92f, 0.72f), V2(1.62f, 0.72f) })
        {
            for (int j = 0; j < 5; j++) Box(k.R(P.paper), V(fx, at.x, at.y + 0.18f - j * 0.09f), V(0.008f, 0.014f, 0.055f - (j % 2) * 0.012f), 0f);
            Ball(k.R(at.x > 2f ? P.rose : at.x > 1.8f ? P.butter : P.leafB), V(fx, at.x, at.y - 0.3f), V(0.012f, 0.07f, 0.07f), null, 10);
        }
        foreach (float z in new[] { -2.5f, 3.0f })
        {
            Box(k.R(P.woodDark, false, pretty), V(x, 2.05f, z), V(0.05f, 0.72f, 0.56f), 0.012f);
            Box(k.R(P.paper, false, pretty), V(x - 0.03f, 2.05f, z), V(0.012f, 0.62f, 0.46f), 0f);
            Ball(k.R(z < 0 ? P.coral : P.mintDeep, false, pretty), V(x - 0.04f, 2.0f, z), V(0.012f, 0.3f, 0.3f), null, 14);
            Ball(k.R(P.butter, false, pretty), V(x - 0.045f, 2.16f, z + 0.03f), V(0.012f, 0.14f, 0.2f), null, 12);
        }
        foreach (float z in new[] { -1.4f, 3.6f }) Sconce(k, V(x - 0.02f, 2.45f, z), Quaternion.Euler(0f, 90f, 0f), P.cream);
        // a little round table with a cake stand by the window, for the eye
        Vector3 c = V(-4.3f, 0, 2.75f);
        Cyl(k.R(P.iron), c, 0.03f, 0.74f, 10);
        Cyl(k.R(P.iron), c, 0.24f, 0.025f, 20);
        Cyl(k.R(P.marble), c + V(0, 0.74f, 0), 0.42f, 0.035f, 28);
        Lathe(k.R(P.china, false, pretty), c + V(0, 0.775f, 0), new[] { V2(0, 0), V2(0.1f, 0), V2(0.025f, 0.04f), V2(0.025f, 0.11f), V2(0.22f, 0.13f), V2(0.22f, 0.145f), V2(0, 0.145f) }, 24);
        Food(pretty, "stand_tart", "strawberry_tart", c + V(0, 0.922f, 0), 20f, 1f, true);
    }

    static void DogCorner(Kit k)
    {
        Vector3 c = V(-2.4f, 0, -3.6f);
        Box(k.R(P.coral), c + V(0, 0.018f, 0), V(1.25f, 0.024f, 0.9f), 0.01f);
        Box(k.R(P.cream), c + V(0, 0.032f, 0), V(1.02f, 0.008f, 0.68f), 0f);
        Lathe(k.R(P.mintDeep), c + V(0.85f, 0.006f, 0.05f), new[] { V2(0, 0), V2(0.17f, 0), V2(0.13f, 0.09f), V2(0.11f, 0.09f), V2(0.095f, 0.035f), V2(0, 0.035f) }, 20);
        Box(k.R(P.coral), V(0, 0.015f, -4.1f), V(1.3f, 0.022f, 0.6f), 0.008f);
        Box(k.R(P.woodDark), V(0, 0.028f, -4.1f), V(1.1f, 0.008f, 0.44f), 0f);
        var food = FoodMesh("dog_biscuit", "", true);
        var g = Slice12Kit.Object3D("MatBiscuit", k.Props, food, new[] { P.food }, false, false);
        g.transform.position = c + V(-0.25f, 0.038f, 0.05f); g.transform.rotation = Yaw(35f); g.transform.localScale = Vector3.one * 0.8f;
    }

    static void Lamp(Kit k, Vector3 at)
    {
        Box(k.R(P.iron), V(at.x, (H + at.y + 0.24f) * 0.5f, at.z), V(0.012f, H - at.y - 0.24f, 0.012f), 0f);
        Lathe(k.R(P.copper), at, new[] { V2(0.23f, 0f), V2(0.23f, 0f), V2(0.20f, 0.07f), V2(0.11f, 0.17f), V2(0.04f, 0.21f), V2(0.04f, 0.25f), V2(0f, 0.25f) }, 20);
        Ball(k.R(P.bulb, false, null, ShadowCastingMode.Off), at + V(0, 0.03f, 0), V(0.11f, 0.12f, 0.11f), null, 10);
        BakedPoint(k, at + V(0, -0.12f, 0), new Color(1f, 0.89f, 0.74f), 1.0f, 4.6f);
    }

    // ---------------------------------------------------------------- the food that stands about the room

    static readonly Dictionary<string, Mesh> s_Food = new Dictionary<string, Mesh>();

    static Mesh FoodMesh(string id, string look, bool low)
    {
        string name = "d1_bake22_food_" + id + (look.Length > 0 ? "_deco" : "") + (low ? "_low" : "");
        var parsed = BakeFoodLookData.Parse(look);
        var d = BakeFoodShapes.Pastry(id, 1f, parsed.Slashes, low);
        var top = BakeFoodShapes.Toppings(id, 1f, d, parsed, low);
        if (top != null) d.Add(top, Vector3.zero);
        return Slice12Kit.SaveMeshTo(BakeFoodMeshes.ToMesh(d, name), MeshDir, name);
    }

    static void Food(Transform parent, string name, string id, Vector3 at, float yaw, float scale, bool decorated)
    {
        var g = Slice12Kit.Object3D(name, parent, FoodMesh(id, decorated ? BakeFoodShapes.Showcase(id) : "", true), new[] { P.food }, false, false);
        g.transform.position = at; g.transform.rotation = Yaw(yaw); g.transform.localScale = Vector3.one * scale;
    }

    // ---------------------------------------------------------------- the floor she walks on

    static void Obstacles(Transform root)
    {
        foreach (float x in new[] { -0.6f, 0f, 0.6f }) Block(root, x, BenchTop.z + 0.05f, 0.5f);
        foreach (float x in new[] { 1.85f, 2.4f, 3.0f, 3.55f }) Block(root, x, -0.55f, 0.45f);
        Block(root, 4.5f, -0.55f, 0.5f);
        Block(root, 4.5f, 0.75f, 0.38f);
        foreach (float x in new[] { 2.65f, 3.2f, 3.75f }) Block(root, x, 3.95f, 0.6f);
        foreach (float x in new[] { -4.15f, -3.3f, -2.45f }) Block(root, x, 4.25f, 0.45f);
        Block(root, -1.3f, 4.15f, 0.45f); Block(root, 1.45f, 4.15f, 0.35f);
        Block(root, -4.3f, 2.75f, 0.45f);
    }

    /// <summary>The non-lightmap work after the bake: the obstacles, and this room's own meshes made small (never another room's).</summary>
    static int Finish()
    {
        Obstacles(GameObject.Find(RootName).transform);
        int n = 0;
        foreach (string guid in AssetDatabase.FindAssets("d1_bake22 t:Mesh", new[] { MeshDir }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!System.IO.Path.GetFileName(path).StartsWith("d1_bake22", StringComparison.Ordinal)) continue;
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null) continue;
            var so = new SerializedObject(mesh);
            so.FindProperty("m_IsReadable").boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();
            MeshUtility.SetMeshCompression(mesh, ModelImporterMeshCompression.Medium);
            EditorUtility.SetDirty(mesh);
            n++;
        }
        AssetDatabase.SaveAssets();
        return n;
    }

    // ---------------------------------------------------------------- nothing may stand in the way: lines from the cameras to what matters, against every solid triangle

    static string Sightlines(Transform dress)
    {
        var tris = new List<(Vector3 a, Vector3 b, Vector3 c, string name)>();
        foreach (var f in dress.GetComponentsInChildren<MeshFilter>(true))
        {
            var mr = f.GetComponent<MeshRenderer>();
            if (mr == null || f.sharedMesh == null || mr.shadowCastingMode == ShadowCastingMode.ShadowsOnly) continue;
            var mesh = f.sharedMesh; var v = mesh.vertices; var m = f.transform.localToWorldMatrix;
            for (int sub = 0; sub < mesh.subMeshCount; sub++)
            {
                var mat = mr.sharedMaterials.Length > sub ? mr.sharedMaterials[sub] : null;
                if (mat == null || mat.renderQueue >= (int)RenderQueue.Transparent) continue;   // glass is seen through
                var t = mesh.GetTriangles(sub);
                for (int i = 0; i < t.Length; i += 3) tris.Add((m.MultiplyPoint3x4(v[t[i]]), m.MultiplyPoint3x4(v[t[i + 1]]), m.MultiplyPoint3x4(v[t[i + 2]]), f.name));
            }
        }
        string Count(string label, Vector3 from, IEnumerable<Vector3> to)
        {
            int total = 0, hit = 0; var names = new HashSet<string>();
            foreach (var p in to)
            {
                total++;
                Vector3 dir = p - from; float len = dir.magnitude; dir /= len;
                foreach (var t in tris)
                {
                    Vector3 e1 = t.b - t.a, e2 = t.c - t.a, q = Vector3.Cross(dir, e2); float det = Vector3.Dot(e1, q);
                    if (Mathf.Abs(det) < 1e-9f) continue;
                    Vector3 s = from - t.a; float u = Vector3.Dot(s, q) / det; if (u < 0 || u > 1) continue;
                    Vector3 r = Vector3.Cross(s, e1); float w = Vector3.Dot(dir, r) / det; if (w < 0 || u + w > 1) continue;
                    float d = Vector3.Dot(e2, r) / det;
                    if (d > 0.05f && d < len - 0.03f) { hit++; names.Add(t.name); break; }
                }
            }
            return label + "=" + hit + "/" + total + (hit > 0 ? "[" + string.Join(",", names.Take(4)) + "]" : "");
        }
        var bench = new List<Vector3>(); foreach (float x in new[] { -0.8f, -0.4f, 0f, 0.4f, 0.8f }) foreach (float z in new[] { -0.45f, 0f, 0.45f }) bench.Add(BenchTop + V(x, 0.012f, z));
        var slots = Enumerable.Range(0, 12).Select(i => SlotAt(i) + V(0, 0.06f, 0)).ToList();
        var cust = new[] { Customer + V(0, 0.9f, 0), Customer + V(0, 1.3f, 0) };
        Vector3 cam = Spawn + ArrivalOffset;
        return "blocked: " + Count("arrival.bench", cam, bench) + " " + Count("arrival.case", cam, slots) + " " + Count("arrival.customer", cam, cust) + " " + Count("arrival.oven", cam, new[] { V(3.2f, 1.2f, 3.5f) })
            + " " + Count("bench.bench", BenchCam, bench) + " " + Count("case.slots", CaseCam, slots) + " " + Count("oven.tray", OvenCam, new[] { V(3.0f, 0.97f, 3.9f), V(3.2f, 0.97f, 3.95f), V(3.4f, 0.97f, 3.9f) });
    }
}
