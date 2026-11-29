// Phase 11A: the walk-in shops off the neighborhood hub, each a small interior scene on the boutique's shell and shop kit (BoutiqueGame, ShopRules):
//   Interior_Furniture.unity  the furniture store: a display for each home group (seating, beds, ...), each with a sample piece, and a round stand in the middle
//                             where the piece she is looking at turns slowly (the "Preview"); everything bought goes in her put-away box at home.
//   Interior_Music.unity      the music shop: a guitar wall (tried on at the mirror, in her hands) and a stage-light corner (home pieces, on the stand).
//   Interior_Pets.unity       the pet shop: riff's looks on hooks (tried on riff at the mirror) and riff's things (home pieces, on the stand).
// Built from the CC0 KayKit pieces already imported, the home piece prefabs (InteriorHomeBuilder, run that first) and Unity primitives. No new art. Re-runnable.
//
//   Unity.exe -batchmode -nographics -projectPath world_tour_unity -executeMethod InteriorShopBuilder.CreateAll
//
// Room (as the boutique): floor 13 x 13, back wall z = 6.5, side walls x = +-6.5, open to the south; she walks inside +-5.8. The counter and the shopkeeper are at the
// right front, the way out (mat "DoorOut") at the front middle, the sign high on the back wall. The gameplay finds PlayerSpawn, DoorOut, Shopkeeper, Mirror (Stand),
// Preview (Stand) and Rack_<key> (Stand) by name; HomeStock gives the stand its pieces.
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using WorldTour.Core.Meta;
using WorldTour.World.Gameplay;
using static PlaceKit;

public static class InteriorShopBuilder
{
    public const string FurniturePath = "Assets/World/Scenes/Interior_Furniture.unity";
    public const string MusicPath = "Assets/World/Scenes/Interior_Music.unity";
    public const string PetsPath = "Assets/World/Scenes/Interior_Pets.unity";

    public static void CreateAll() { Entry("InteriorShopBuilder", () => { Furniture(); Music(); Pets(); }); }

    /// <summary>Everything builder SHOP rebuilds in 11A, in one Unity run: the home pieces and Home (new stage lights), the boutique (readable sign), the coffee street's
    /// boutique sign, the three shops, and the softer face textures.</summary>
    public static void Everything11A()
    {
        Entry("InteriorShopBuilder.Everything11A", () =>
        {
            InteriorHomeBuilder.MakeScene();
            InteriorBoutiqueBuilder.MakeScene();
            BoutiqueSignFix.SwapCoffee();
            Furniture(); Music(); Pets();
            AvatarArtBuilder.WriteFaces();
        });
    }
    public static void CreateFurniture() { Entry("InteriorShopBuilder.Furniture", Furniture); }
    public static void CreateMusic() { Entry("InteriorShopBuilder.Music", Music); }
    public static void CreatePets() { Entry("InteriorShopBuilder.Pets", Pets); }

    static GameObject Empty(string name, Transform parent, Vector3 pos) { return InteriorBoutiqueBuilder.Empty(name, parent, pos); }

    static PlaceKit.Look ShopLook(string name, Color amb, Color bg)
    {
        return new PlaceKit.Look
        {
            ProfileName = name, SkyMaterial = "sky_" + name.ToLowerInvariant(),
            SunColor = new Color(1f, 0.92f, 0.8f), SunIntensity = 1.3f, SunEuler = new Vector3(52f, -28f, 0f), SunShadowStrength = 0.55f,
            AmbSky = amb, AmbEquator = Color.Lerp(amb, Color.white, 0.3f), AmbGround = amb * 0.72f, AmbIntensity = 1.15f,
            Fog = bg, FogDensity = 0f, CameraBackground = bg,
            BloomIntensity = 0.25f, VignetteIntensity = 0.15f,
        };
    }

    sealed class Shell { public Transform World, Room, Racks, Props, Blocks; public PlaceKit.Look Look; public VolumeProfile Profile; public UnityEngine.SceneManagement.Scene Scene; }

    /// <summary>The room, the sign on the back wall, the mat, the counter with a shopkeeper, the player and riff: everything every shop has.</summary>
    static Shell Begin(string id, string sign, string wallHex, string floorHex, string trimHex, string signHex, int keeperLook, Color amb, Color bg)
    {
        var sh = new Shell();
        sh.Scene = NewScene();
        InitKits("", null, false);
        sh.Look = ShopLook(char.ToUpperInvariant(id[0]) + id.Substring(1), amb, bg);
        sh.Profile = MakeProfile(sh.Look);
        sh.World = Group("World").transform;
        sh.Room = Group("Room", sh.World).transform;
        sh.Racks = Group("Racks", sh.World).transform;
        sh.Props = Group("Props", sh.World).transform;
        sh.Blocks = Group("Blockers", sh.World).transform;
        string p = "sh_" + id + "_";
        var wall = Lit(p + "wall", C(wallHex), 0.08f);
        var floor = Lit(p + "floor", C(floorHex), 0.25f);
        var trim = Lit(p + "trim", C(trimHex), 0.2f);
        Prim(PrimitiveType.Cube, "Floor", sh.Room, V(0, -0.06f, 0.1f), V(13.6f, 0.12f, 13.4f), floor, null, false);
        Prim(PrimitiveType.Cube, "BackWall", sh.Room, V(0, 2.1f, 6.7f), V(14f, 4.2f, 0.4f), wall);
        Prim(PrimitiveType.Cube, "BackSkirt", sh.Room, V(0, 0.4f, 6.47f), V(13.1f, 0.8f, 0.06f), trim, null, false);
        Prim(PrimitiveType.Cube, "BackTrim", sh.Room, V(0, 4.12f, 6.46f), V(13.1f, 0.14f, 0.08f), trim, null, false);
        foreach (int sgn in new[] { -1, 1 })
        {
            string n = sgn < 0 ? "W" : "E";
            Prim(PrimitiveType.Cube, "SideWall" + n, sh.Room, V(6.7f * sgn, 2.1f, 0.1f), V(0.4f, 4.2f, 13.6f), wall);
            Prim(PrimitiveType.Cube, "SideSkirt" + n, sh.Room, V(6.47f * sgn, 0.4f, 0.1f), V(0.06f, 0.8f, 13.0f), trim, null, false);
            Prim(PrimitiveType.Cube, "SideTrim" + n, sh.Room, V(6.46f * sgn, 4.12f, 0.1f), V(0.08f, 0.14f, 13.0f), trim, null, false);
        }
        Prim(PrimitiveType.Cube, "FrontKerb", sh.Room, V(0, 0.07f, -6.55f), V(13.6f, 0.14f, 0.3f), trim);
        // the sign: a panel high on the back wall, big dark letters sized to fit it (ShopSign)
        var panelMat = Lit(p + "sign", C(signHex), 0.2f);
        var ink = Lit("bq_ink", C("#2b2350"), 0.2f);
        Prim(PrimitiveType.Cube, "SignPanel", sh.Racks, V(0f, 3.55f, 6.2f), V(5.0f, 0.95f, 0.18f), panelMat);
        ShopSign.Text(sh.Racks, sign, V(0f, 3.55f, 6.2f - 0.09f - 0.03f), new Vector2(4.5f, 0.68f), ink.color);
        InteriorBoutiqueBuilder.MakeDoorMat(sh.Room);
        InteriorBoutiqueBuilder.Counter(sh.Props, sh.Blocks, keeperLook);
        return sh;
    }

    static void End(Shell sh, string id, string path, List<string> stock)
    {
        InteriorBoutiqueBuilder.Populate(sh.Look, sh.Profile, sh.Blocks, sh.Props, id);
        if (stock != null)
        {
            var go = Group("HomeStock");
            var hs = go.AddComponent<HomeStock>();
            var list = new List<HomePrefab>();
            foreach (string pid in stock)
            {
                var prefab = PiecePrefab(pid);
                if (prefab != null) list.Add(new HomePrefab { id = pid, prefab = prefab });
            }
            hs.pieces = list.ToArray();
        }
        FinishLook(sh.Look);
        RenderSettings.fog = false;
        SaveScene(sh.Scene, path);
    }

    static GameObject PiecePrefab(string id)
    {
        var g = AssetDatabase.LoadAssetAtPath<GameObject>(InteriorHomeBuilder.PieceDir + "/" + id.Replace(':', '_') + ".prefab");
        if (g == null) Debug.LogWarning("InteriorShopBuilder: no prefab for " + id + " (run InteriorHomeBuilder.CreateScene first)");
        return g;
    }

    /// <summary>A home piece's prefab set out in the shop as a sample, shrunk to fit <paramref name="fit"/> metres.</summary>
    static GameObject Sample(string id, Transform parent, Vector3 pos, float yaw, float fit)
    {
        var prefab = PiecePrefab(id);
        if (prefab == null) return null;
        var g = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        g.name = "Sample_" + id.Replace("furn:", "");
        g.transform.position = pos;
        g.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        Bounds b = new Bounds(pos, Vector3.zero);
        bool first = true;
        foreach (var r in g.GetComponentsInChildren<Renderer>(true)) { if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds); }
        float big = Mathf.Max(b.size.x, b.size.z, b.size.y * 0.8f);
        if (big > fit) g.transform.localScale *= fit / big;
        return g;
    }

    /// <summary>A low platform with a rim: a display for one home group, with its Rack_ empty and the spot she stands on.</summary>
    static Transform Display(Shell sh, string key, Vector3 at, Vector3 stand, string topHex, Vector2 size)
    {
        var rack = Empty("Rack_" + key, sh.Racks, at);
        Empty("Stand", rack.transform, stand);
        Prim(PrimitiveType.Cube, "Rim", rack.transform, V(0, 0.07f, 0), V(size.x + 0.12f, 0.14f, size.y + 0.12f), Lit("sh_rim", C("#fff6ea"), 0.2f));
        Prim(PrimitiveType.Cube, "Top", rack.transform, V(0, 0.15f, 0), V(size.x, 0.04f, size.y), Lit("sh_top_" + topHex.TrimStart('#'), C(topHex), 0.15f), null, false);
        Block(sh.Blocks, at.x, at.z, Mathf.Max(size.x, size.y) * 0.5f + 0.1f);
        return rack.transform;
    }

    /// <summary>The round stand where the piece she looks at turns ("Preview" at its top, "Stand" where she waits beside it).</summary>
    static void PreviewStand(Shell sh, Vector3 at)
    {
        var root = Group("PreviewStand", sh.Props).transform;
        root.position = at;
        Prim(PrimitiveType.Cylinder, "Base", root, V(0, 0.1f, 0), V(2.4f, 0.1f, 2.4f), Lit("sh_stand", C("#fff3e2"), 0.25f));
        Prim(PrimitiveType.Cylinder, "Top", root, V(0, 0.22f, 0), V(2.2f, 0.02f, 2.2f), Lit("sh_stand_top", C("#fdb1cb"), 0.2f), null, false);
        var prev = Empty("Preview", null, at + V(0, 0.24f, 0));
        Empty("Stand", prev.transform, at + V(-2.0f, 0, -0.6f));
        Block(sh.Blocks, at.x, at.z, 1.25f);
    }

    /// <summary>A mirror on the back wall with its try-on spot (as the boutique's).</summary>
    static void Mirror(Shell sh, float x)
    {
        var gold = Lit("bq_gold", C("#e8b94a"), 0.5f);
        var glass = Lit("bq_mirror", C("#b9d8f0"), 0.9f, new Color(0.04f, 0.07f, 0.1f));
        var mirror = Empty("Mirror", sh.Racks, V(x, 0, 6.3f));
        Prim(PrimitiveType.Cube, "Frame", mirror.transform, V(0, 1.55f, 0.05f), V(2.2f, 2.9f, 0.12f), gold);
        Prim(PrimitiveType.Cube, "Glass", mirror.transform, V(0, 1.55f, -0.03f), V(1.9f, 2.6f, 0.05f), glass, null, false);
        Prim(PrimitiveType.Cube, "Shine", mirror.transform, V(-0.45f, 1.75f, -0.065f), V(0.16f, 1.6f, 0.01f), Lit("bq_white", C("#fffaf3"), 0.2f), V(0, 0, 14f), false);
        var stand = Empty("Stand", mirror.transform, V(x, 0, 3.4f));
        Prim(PrimitiveType.Cylinder, "TryOnSpot", stand.transform, V(0, 0.04f, 0), V(1.5f, 0.012f, 1.5f), Lit("bq_spot", C("#fff0a8"), 0.1f, new Color(0.9f, 0.8f, 0.3f)), null, false);
        BlockLine(sh.Blocks, new Vector2(x - 1.1f, 6.0f), new Vector2(x + 1.1f, 6.0f), 0.3f);
    }

    static List<string> PiecesIn(params string[] cats)
    {
        var l = new List<string>();
        foreach (string c in cats) foreach (HomePiece p in HomeCatalogue.InCategory(c)) l.Add(p.Id);
        return l;
    }

    // ---------- the furniture store ----------

    static void Furniture()
    {
        var sh = Begin(ShopRules.Furniture, "FURNITURE", "#fff3e2", "#d6a06c", "#8fe3c4", "#ffd34e", 0, new Color(0.96f, 0.93f, 0.88f), new Color(0.97f, 0.92f, 0.85f));
        // the back row: seating, beds, shelves, tables, lamps
        float zb = 5.0f, zs = 3.3f;
        Display(sh, HomeCatalogue.Seating, V(-4.8f, 0, zb), V(-4.8f, 0, zs), "#8ec9f0", new Vector2(2.0f, 1.3f));
        Sample("furn:sofa", sh.Props, V(-4.8f, 0.17f, zb), 0f, 1.9f);
        Display(sh, HomeCatalogue.Beds, V(-2.4f, 0, zb), V(-2.4f, 0, zs), "#fdb1cb", new Vector2(2.0f, 1.3f));
        Sample("furn:bed_day", sh.Props, V(-2.4f, 0.17f, zb), 0f, 1.6f);
        Display(sh, HomeCatalogue.Shelves, V(0f, 0, zb), V(0f, 0, zs), "#e8c066", new Vector2(2.0f, 1.3f));
        Sample("furn:shelf_books", sh.Props, V(0f, 0.17f, zb + 0.2f), 0f, 1.8f);
        Display(sh, HomeCatalogue.Tables, V(2.4f, 0, zb), V(2.4f, 0, zs), "#b5e05a", new Vector2(2.0f, 1.3f));
        Sample("furn:table_round", sh.Props, V(2.0f, 0.17f, zb), 0f, 0.9f);
        Sample("furn:chair", sh.Props, V(2.9f, 0.17f, zb), 270f, 0.7f);
        Display(sh, HomeCatalogue.Lamps, V(4.8f, 0, zb), V(4.8f, 0, zs), "#b3a2ff", new Vector2(2.0f, 1.3f));
        Sample("furn:lamp_globe", sh.Props, V(4.4f, 0.17f, zb), 0f, 1.3f);
        Sample("furn:lamp_star", sh.Props, V(5.2f, 0.17f, zb), 0f, 1.3f);
        // the left side: plants, rugs, posters (on the wall)
        float xl = -5.3f, xs = -3.6f;
        Display(sh, HomeCatalogue.Plants, V(xl, 0, 2.0f), V(xs, 0, 2.0f), "#8fe3c4", new Vector2(1.3f, 1.8f));
        Sample("furn:bush", sh.Props, V(xl, 0.17f, 2.4f), 0f, 0.9f);
        Sample("furn:flowers", sh.Props, V(xl, 0.17f, 1.5f), 0f, 0.7f);
        Display(sh, HomeCatalogue.Rugs, V(xl, 0, -0.6f), V(xs, 0, -0.6f), "#fff6ea", new Vector2(1.3f, 1.8f));
        Sample("furn:rug_star", sh.Props, V(xl, 0.18f, -0.6f), 0f, 1.2f);
        var posters = Empty("Rack_" + HomeCatalogue.Posters, sh.Racks, V(-6.3f, 0, -3.2f));
        Empty("Stand", posters.transform, V(-4.2f, 0, -3.2f));
        var pz = Sample("furn:poster_heart", sh.Props, V(-6.22f, 0f, -3.2f), -90f, 1.6f);
        if (pz != null) pz.transform.localScale = Vector3.one;
        BlockLine(sh.Blocks, new Vector2(-6.0f, -4.0f), new Vector2(-6.0f, -2.4f), 0.3f);
        // the right side, behind the counter: decor and riff's beds
        float xr = 5.3f, xrs = 3.6f;
        Display(sh, HomeCatalogue.Decor, V(xr, 0, 2.4f), V(xrs, 0, 2.4f), "#ff9a52", new Vector2(1.3f, 1.6f));
        Sample("furn:globe", sh.Props, V(xr, 0.17f, 2.8f), 0f, 0.8f);
        Sample("furn:trophy", sh.Props, V(xr, 0.17f, 2.0f), 0f, 0.6f);
        Display(sh, HomeCatalogue.Riff, V(xr, 0, 0.5f), V(xrs, 0, 0.5f), "#ffbb9a", new Vector2(1.3f, 1.4f));
        Sample("furn:riff_house", sh.Props, V(xr, 0.17f, 0.5f), 270f, 1.1f);
        PreviewStand(sh, V(0f, 0, 1.1f));
        End(sh, ShopRules.Furniture, FurniturePath, PiecesIn(HomeCatalogue.Seating, HomeCatalogue.Tables, HomeCatalogue.Beds, HomeCatalogue.Lamps, HomeCatalogue.Plants,
            HomeCatalogue.Rugs, HomeCatalogue.Posters, HomeCatalogue.Shelves, HomeCatalogue.Riff, HomeCatalogue.Decor));
    }

    // ---------- the music shop ----------

    static void Music()
    {
        var sh = Begin(ShopRules.Music, "MUSIC", "#e4e1fb", "#a8714a", "#e8648c", "#8fe3c4", 2, new Color(0.9f, 0.88f, 0.98f), new Color(0.88f, 0.85f, 0.97f));
        // the guitar wall on the left: guitars on stands along the wall, in the shop's own shapes (no maker's shapes)
        var wall = Empty("Rack_guitar", sh.Racks, V(-5.6f, 0, 2.2f));
        Empty("Stand", wall.transform, V(-3.6f, 0, 2.2f));
        Prim(PrimitiveType.Cube, "Board", wall.transform, V(-0.5f, 1.6f, 0), V(0.08f, 2.4f, 4.0f), Lit("sh_music_board", C("#3f2a5c"), 0.2f));
        var steel = Lit("bq_steel", C("#c9ccdf"), 0.6f);
        var neck = Lit("sh_neck", C("#5c3a1e"), 0.3f);
        string[] cols = { "#e8648c", "#6cc8f0", "#ffd34e", "#b5e05a", "#b3a2ff", "#ff9a52" };
        for (int i = 0; i < 6; i++)
        {
            float z = -1.6f + i * 0.64f;
            var g = Group("Guitar", wall.transform).transform;
            g.localPosition = V(0f, 0f, z);
            var body = Lit("sh_gbody" + i, C(cols[i]), 0.45f);
            Prim(PrimitiveType.Cube, "StandLeg", g, V(0.1f, 0.25f, 0), V(0.04f, 0.5f, 0.3f), steel);
            if (i % 3 == 0)
            {
                Prim(PrimitiveType.Sphere, "Lower", g, V(0, 0.75f, 0), V(0.12f, 0.5f, 0.42f), body);
                Prim(PrimitiveType.Sphere, "Upper", g, V(0, 1.05f, 0), V(0.11f, 0.34f, 0.3f), body);
            }
            else if (i % 3 == 1)
            {
                Prim(PrimitiveType.Cylinder, "Drum", g, V(0, 0.8f, 0), V(0.42f, 0.04f, 0.42f), body, V(0, 0, 90f));
            }
            else
            {
                Prim(PrimitiveType.Sphere, "LobeA", g, V(0, 0.95f, -0.1f), V(0.1f, 0.3f, 0.3f), body);
                Prim(PrimitiveType.Sphere, "LobeB", g, V(0, 0.95f, 0.1f), V(0.1f, 0.3f, 0.3f), body);
                Prim(PrimitiveType.Cube, "Point", g, V(0, 0.78f, 0), V(0.1f, 0.28f, 0.28f), body, V(45f, 0, 0));
            }
            Prim(PrimitiveType.Cube, "Neck", g, V(0, 1.55f, 0), V(0.06f, 0.8f, 0.06f), neck);
            Prim(PrimitiveType.Cube, "Head", g, V(0, 2.0f, 0), V(0.06f, 0.18f, 0.1f), neck);
        }
        BlockLine(sh.Blocks, new Vector2(-6.0f, 0.4f), new Vector2(-6.0f, 4.0f), 0.45f);
        // the mirror where she holds a guitar
        Mirror(sh, -1.8f);
        // stage lights: a small stage in the back right with the lights on it
        var stage = Empty("Rack_stage", sh.Racks, V(3.6f, 0, 4.9f));
        Empty("Stand", stage.transform, V(3.6f, 0, 3.0f));
        Prim(PrimitiveType.Cube, "Stage", stage.transform, V(0, 0.15f, 0.3f), V(4.4f, 0.3f, 2.4f), Lit("sh_stage", C("#2b2350"), 0.3f));
        Prim(PrimitiveType.Cube, "StageEdge", stage.transform, V(0, 0.31f, -0.88f), V(4.4f, 0.03f, 0.06f), Lit("sh_stage_edge", C("#ffd34e"), 0.3f, new Color(1.2f, 0.9f, 0.2f)), null, false);
        Sample("furn:light_bar", sh.Props, V(3.6f, 0.3f, 5.5f), 0f, 1.8f);
        Sample("furn:spot_light", sh.Props, V(2.0f, 0.3f, 4.6f), 20f, 1.4f);
        Sample("furn:mirror_ball", sh.Props, V(5.2f, 0.3f, 4.6f), -20f, 1.6f);
        BlockLine(sh.Blocks, new Vector2(1.4f, 4.8f), new Vector2(5.8f, 4.8f), 0.7f);
        // speakers and a drum kit for the look
        Sample("furn:speaker", sh.Props, V(-4.8f, 0f, 5.4f), 0f, 1.0f);
        Sample("furn:drums", sh.Props, V(-4.2f, 0f, -3.6f), 30f, 1.5f);
        Block(sh.Blocks, -4.8f, 5.4f, 0.5f); Block(sh.Blocks, -4.2f, -3.6f, 0.9f);
        PreviewStand(sh, V(2.6f, 0, 1.0f));
        End(sh, ShopRules.Music, MusicPath, PiecesIn(HomeCatalogue.Stage));
    }

    // ---------- the pet shop ----------

    static void Pets()
    {
        var sh = Begin(ShopRules.Pets, "PETS", "#d6f1e8", "#e2b283", "#ff9a52", "#ffbb9a", 1, new Color(0.9f, 0.97f, 0.93f), new Color(0.86f, 0.96f, 0.91f));
        // riff's looks: hooks on the left wall with collars, bandanas and hats
        var hooks = Empty("Rack_dog", sh.Racks, V(-5.7f, 0, 2.2f));
        Empty("Stand", hooks.transform, V(-3.6f, 0, 2.2f));
        Prim(PrimitiveType.Cube, "Board", hooks.transform, V(-0.4f, 1.5f, 0), V(0.08f, 1.8f, 3.6f), Lit("sh_pet_board", C("#fff6ea"), 0.2f));
        var steel = Lit("bq_steel", C("#c9ccdf"), 0.6f);
        string[] cols = { "#2f2fc1", "#e8364f", "#ffd34e", "#4fb870", "#c040b0", "#6cc8f0" };
        for (int row = 0; row < 2; row++)
            for (int i = 0; i < 5; i++)
            {
                float z = -1.4f + i * 0.7f, y = 1.95f - row * 0.8f;
                Prim(PrimitiveType.Cube, "Hook", hooks.transform, V(-0.25f, y + 0.1f, z), V(0.24f, 0.04f, 0.04f), steel);
                var m = Lit("sh_collar" + ((i + row) % 6), C(cols[(i + row * 2) % 6]), 0.3f);
                if ((i + row) % 2 == 0) Prim(PrimitiveType.Cylinder, "Collar", hooks.transform, V(-0.2f, y - 0.1f, z), V(0.36f, 0.03f, 0.36f), m, V(0, 0, 90f));
                else Prim(PrimitiveType.Cube, "Bandana", hooks.transform, V(-0.22f, y - 0.12f, z), V(0.04f, 0.3f, 0.3f), m, V(45f, 0, 0));
            }
        BlockLine(sh.Blocks, new Vector2(-6.0f, 0.6f), new Vector2(-6.0f, 3.8f), 0.4f);
        Mirror(sh, -1.8f);
        // riff's things: a display with a bed, bowls and the dog house
        Display(sh, "riffhome", V(3.6f, 0, 4.9f), V(3.6f, 0, 3.1f), "#8fe3c4", new Vector2(3.6f, 1.6f));
        Sample("furn:riff_house", sh.Props, V(4.6f, 0.17f, 5.0f), 0f, 1.3f);
        Sample("furn:riff_cushion", sh.Props, V(2.8f, 0.17f, 4.9f), 0f, 1.0f);
        Sample("furn:riff_bowls", sh.Props, V(3.6f, 0.17f, 4.4f), 0f, 0.5f);
        // a fish tank and plants for the look
        Sample("furn:tank", sh.Props, V(-4.4f, 0f, 5.6f), 0f, 1.6f);
        Block(sh.Blocks, -4.4f, 5.6f, 0.8f);
        Fbx(Furn + "cactus_medium_A.fbx", sh.Props, V(-2.0f, 0.02f, -5.0f), 20f, 1.0f, furnMat, "Cactus");
        Block(sh.Blocks, -2.0f, -5.0f, 0.4f);
        Sample("furn:rug_round", sh.Props, V(-1.0f, 0f, -0.6f), 0f, 3.0f);
        PreviewStand(sh, V(2.6f, 0, 1.0f));
        End(sh, ShopRules.Pets, PetsPath, PiecesIn(HomeCatalogue.Riff));
    }
}
