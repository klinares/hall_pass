// Phase 11A: the neighborhood hub (Assets/World/Scenes/Hub.unity), one open outdoor scene she walks round freely. Built from the CC0 KayKit pieces already in
// the project (ASSETS.md: City, Restaurant, Forest, Adventurers) plus Unity primitives; no new pack. Re-runnable: it rebuilds the scene from scratch.
//
//   Unity.exe -batchmode -nographics -projectPath world_tour_unity -executeMethod PlaceHubBuilder.CreateAll
//
// World layout (x right, z away from the camera, metres; she is clamped to +-32, a 64 x 64 m square, about five times a venue street's 27 x 27):
//   north: the shop row along z = 21.5, seven 8 m lots west to east: library lot (11B), her home, the boutique, furniture, music shop, pet shop, science lab lot (11B);
//          each door is an empty "ShopDoor_<id>" with a child "Stand" (the shop code finds them), city blocks behind for a skyline
//   the main street (road z 7 .. 13) with sidewalks, lamps and parked cars; the bus stop on the south sidewalk at the east end (the hub's ExitSpot)
//   south-west: the park with the pond (a flat water plane "Pond_Water", material hub_pond_water, for the water shader to come), trees, benches, butterflies
//   south-east: the plaza with a fountain, benches, planters and cafe tables
//   13 townspeople (crew models re-dressed in the crowd colors) walk loops on the sidewalks, round the pond and the fountain; each has one line (HubRules.Folk)
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using WorldTour.Core.Tour;
using WorldTour.World;
using static PlaceKit;

public static class PlaceHubBuilder
{
    public const string ScenePath = "Assets/World/Scenes/Hub.unity";
    public const float Bounds = 32f;
    const float FrontZ = 21.5f;   // the shop fronts
    static readonly Color Ink = new Color32(0x2b, 0x23, 0x50, 255);

    public static void CreateAll() { Entry("PlaceHubBuilder", MakeScene); }

    static void MakeScene()
    {
        var scene = NewScene();
        InitKits();
        var look = Looks.Coffee();
        look.ProfileName = "Hub";          // its own volume profile and sky (GFX's day cycle takes these over)
        look.SkyMaterial = "sky_hub";
        look.FogDensity = 0.0055f;         // a bigger place: the far side should not wash out

        var profile = MakeProfile(look);
        var world = Group("World").transform;
        var ground = Group("Ground", world).transform;
        var street = Group("Street", world).transform;
        var shops = Group("Shops", world).transform;
        var blds = Group("Buildings", world).transform;
        var park = Group("Park", world).transform;
        var plaza = Group("Plaza", world).transform;
        var bus = Group("BusStop", world).transform;
        var blocks = Group("Blockers", world).transform;
        var folk = Group("Townspeople").transform;

        MakeGround(ground);
        MakeStreet(street, blocks);
        MakeShopRow(shops, blocks);
        MakeBuildings(blds);
        MakePark(park, blocks);
        MakePlaza(plaza, blocks);
        MakeBusStop(bus, blocks);

        var contract = new Contract
        {
            PlaceId = HubRules.Id, RouteIndex = 0,
            Spawn = V(17f, 0, 0.5f),             // off the bus, on the plaza side of the bus stop
            StageSpot = V(0, 0, -200f), CrowdCenter = V(0, 0, -200f), CrowdSize = new Vector2(1f, 1f),   // removed below: the hub has no stage
            Exit = V(23f, 0, 3.4f),              // the bus stop
            Crew = new Vector3[0],
            Dog = V(15.6f, 0, -0.6f),
        };
        var cam = Populate(contract, look, profile, blocks);
        // GFX 11A (advisor 19:40 item 3): park trees between the camera and her fade sooner here than on a venue street
        cam.GetComponent<FollowCamera>().clearRadius = 2.4f;
        foreach (string n in new[] { "StageSpot", "CrowdArea" }) { var g = GameObject.Find(n); if (g != null) Object.DestroyImmediate(g); }
        var player = GameObject.Find("Player");
        player.GetComponent<PlayerController>().bounds = Bounds;
        var spawn = GameObject.Find("PlayerSpawn");
        spawn.transform.rotation = Quaternion.Euler(0, 0, 0);

        MakeTownspeople(folk);
        MakeButterflies(park);

        FinishLook(look);
        Leaves("Leaves", V(-16f, 8f, -12f), V(30f, 1f, 30f), "#ffb3cf", "#c8d86a", 60, 5f);
        Motes("SunMotes", V(0, 3f, 0f), V(60f, 5f, 50f), new Color(1.5f, 1.2f, 0.7f, 0.6f), Color.white, 60, 8f, new Vector2(0.1f, 0.22f), new Vector2(5f, 9f), 0.6f, 0f, "mote_particle");
        SaveScene(scene, ScenePath);
    }

    // ---------- helpers ----------

    /// <summary>
    /// Readable sign text: SHOP's ShopSign.Text (TextMeshPro in the bold Courier Prime SDF, a fixed size measured to fit; auto-size did not hold in the web build),
    /// centred on a world point (every parent here sits at the origin), facing -z.
    /// </summary>
    public static GameObject SignText(Transform parent, string text, Vector3 pos, Vector2 size, Color ink, float yaw = 0f)
    {
        var go = ShopSign.Text(parent, text, parent.InverseTransformPoint(pos), size, ink, yaw);
        var mr = go.GetComponent<MeshRenderer>();
        if (mr != null) { mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false; }
        return go;
    }

    static void KeepOut(Transform parent, string name, Vector3 center, float sx, float sz)
    {
        var g = Group(name, parent);
        g.transform.position = center;
        g.transform.localScale = V(sx, 1f, sz);
        g.AddComponent<KeepOutBox>();   // KeepOutZone itself cannot be saved in a scene (it shares Obstacle.cs)
    }

    static Material M(string name, string hex, float smooth = 0.15f, Color? glow = null) { return Lit("hub_" + name, C(hex), smooth, glow); }

    // ---------- ground ----------

    static void MakeGround(Transform t)
    {
        Prim(PrimitiveType.Plane, "Lawn", t, V(0, -0.03f, 0), V(12, 1, 12), M("lawn", "#7cbf68", 0.05f), null, false);
        var paving = PavingTexture("plaza_sidewalk");
        // north sidewalk in front of the shops, south sidewalk, the plaza
        PavedPlane("SidewalkN", t, "hub_sidewalk_n", paving, V(0, 0.005f, 17.25f), new Vector2(76f, 8.5f));
        PavedPlane("SidewalkS", t, "hub_sidewalk_s", paving, V(0, 0.005f, 5.25f), new Vector2(76f, 3.5f));
        PavedPlane("PlazaPaving", t, "hub_plaza", paving, V(17.5f, 0.004f, -14f), new Vector2(29f, 33f));
        // park paths: from the sidewalk down to the pond, and a ring round it
        var path = M("park_path", "#e9d6b9", 0.1f);
        Prim(PrimitiveType.Cube, "ParkPathN", t, V(-17f, 0.01f, 0.5f), V(3f, 0.02f, 6f), path, null, false);
        Prim(PrimitiveType.Cube, "ParkPathW", t, V(-28.5f, 0.01f, -14f), V(2.6f, 0.02f, 22f), path, null, false);
        Prim(PrimitiveType.Cube, "ParkPathE", t, V(-5.5f, 0.01f, -14f), V(2.6f, 0.02f, 22f), path, null, false);
        Prim(PrimitiveType.Cube, "ParkPathS", t, V(-17f, 0.01f, -26f), V(25.6f, 0.02f, 2.6f), path, null, false);
        Prim(PrimitiveType.Cube, "ParkPathMid", t, V(-17f, 0.01f, -2.5f), V(25.6f, 0.02f, 2.6f), path, null, false);
    }

    // ---------- the main street ----------

    static void MakeStreet(Transform t, Transform blocks)
    {
        Prim(PrimitiveType.Cube, "Road", t, V(0, 0.0f, 10f), V(80f, 0.02f, 6f), M("asphalt", "#5d596e", 0.05f), null, false);
        var paint = M("road_paint", "#fff8ee", 0.1f);
        for (int i = 0; i < 18; i++)
        {
            float x = -34f + i * 4f;
            if (Mathf.Abs(x - 2f) < 3f) continue;   // the crosswalk
            Prim(PrimitiveType.Cube, "Dash", t, V(x, 0.02f, 10f), V(1.8f, 0.02f, 0.18f), paint, null, false);
        }
        for (int i = 0; i < 6; i++) Prim(PrimitiveType.Cube, "Zebra", t, V(-0.25f + i * 0.9f, 0.02f, 10f), V(0.5f, 0.02f, 5.6f), paint, null, false);
        var kerb = M("kerb", "#f6e9ee", 0.1f);
        Prim(PrimitiveType.Cube, "KerbN", t, V(0, 0.07f, 13.05f), V(80f, 0.14f, 0.3f), kerb);
        Prim(PrimitiveType.Cube, "KerbS", t, V(0, 0.07f, 6.95f), V(80f, 0.14f, 0.3f), kerb);

        // lamps on both sidewalks (GFX lights them at night: every lamp is named "Streetlight")
        for (int i = 0; i < 7; i++)
        {
            float x = -30f + i * 10f;
            Fbx(City + "streetlight.fbx", t, V(x, 0, 13.6f), 180f, CityScale, cityMat, "Streetlight").AddComponent<Occluder>();
            Block(blocks, x, 13.6f, 0.3f);
            if (x > 18f) continue;   // the bus stop has its own
            Fbx(City + "streetlight.fbx", t, V(x + 5f, 0, 6.4f), 0f, CityScale, cityMat, "Streetlight").AddComponent<Occluder>();
            Block(blocks, x + 5f, 6.4f, 0.3f);
        }
        // parked cars along the north kerb, a hydrant and bins
        var cars = new[] { ("car_sedan", -26f), ("car_hatchback", -12.5f), ("car_stationwagon", 11.5f) };
        foreach (var c in cars)
        {
            Fbx(City + c.Item1 + ".fbx", t, V(c.Item2, 0, 11.9f), 90f, CityScale, cityMat, "ParkedCar");
            Block(blocks, c.Item2 - 1.3f, 11.9f, 0.9f); Block(blocks, c.Item2, 11.9f, 0.9f); Block(blocks, c.Item2 + 1.3f, 11.9f, 0.9f);
        }
        Fbx(City + "firehydrant.fbx", t, V(-4.2f, 0, 13.7f), 0f, CityScale, cityMat, "Hydrant"); Block(blocks, -4.2f, 13.7f, 0.35f);
        Fbx(City + "trash_A.fbx", t, V(4.6f, 0, 13.7f), 20f, CityScale, cityMat, "Bin"); Block(blocks, 4.6f, 13.7f, 0.35f);
        Fbx(City + "trash_B.fbx", t, V(-20.4f, 0, 6.3f), 0f, CityScale, cityMat, "Bin"); Block(blocks, -20.4f, 6.3f, 0.35f);
    }

    // ---------- the shop row ----------

    sealed class Lot
    {
        public float X; public string Id, Sign, Body, Trim, Awning; public bool Door;
        public string Sub;
        public string DoorTint = "#5ccfa8", FrontTint = "#ffffff";   // GFX 11A: each shop its own door and front color
    }

    static void MakeShopRow(Transform t, Transform blocks)
    {
        var lots = new[]
        {
            new Lot { X = -24f, Id = "Lot_Library", Sign = "library", Sub = "coming soon", Body = "#cfd8f0", Trim = "#8f9ad8" },
            new Lot { X = -16f, Id = "home", Sign = "home", Body = "#ffe6ef", Trim = "#f98bb0", Awning = "#f98bb0", Door = true, DoorTint = "#f77aa6", FrontTint = "#fff0f5" },
            new Lot { X = -8f, Id = "boutique", Sign = "boutique", Body = "#e9fbf3", Trim = "#8fe3c4", Awning = "#5ccfa8", Door = true, DoorTint = "#3fb98f", FrontTint = "#f0fff8" },
            new Lot { X = 0f, Id = "furniture", Sign = "furniture", Body = "#f7d9bb", Trim = "#c98a5a", Awning = "#d9774a", Door = true, DoorTint = "#a8683f", FrontTint = "#ffe9d2" },
            new Lot { X = 8f, Id = "music", Sign = "music shop", Body = "#d9d0ff", Trim = "#8a7cf0", Awning = "#5f4fd8", Door = true, DoorTint = "#3f338f", FrontTint = "#efeaff" },
            new Lot { X = 16f, Id = "pets", Sign = "pet shop", Body = "#ffeeb0", Trim = "#ffbf3a", Awning = "#4fb866", Door = true, DoorTint = "#ff8a5c", FrontTint = "#fff7dc" },
            new Lot { X = 24f, Id = "Lot_ScienceLab", Sign = "science lab", Sub = "coming soon", Body = "#dff5f2", Trim = "#5ccfc0" },
            new Lot { X = 31.7f, Id = "Lot_WritingStudio", Sign = "writing studio", Sub = "coming soon", Body = "#f3e6ff", Trim = "#a88be8" },   // 11C: dressed at runtime by NotebookStudio (the row is full, so the east end by the plaza)
        };
        foreach (Lot l in lots)
        {
            var g = Group(l.Door ? "Shop_" + l.Id : l.Id, t).transform;
            if (l.Door) MakeShop(g, l, blocks); else MakeLot(g, l);
        }
        // nobody walks into the row: one box from the fronts back to the edge
        KeepOut(blocks, "ShopRowKeepOut", V(0, 0, FrontZ + 6f), 80f, 12f);
    }

    static void MakeShop(Transform t, Lot l, Transform blocks)
    {
        var body = M("shop_" + l.Id, l.Body, 0.1f);
        var trim = M("shop_" + l.Id + "_trim", l.Trim, 0.2f);
        var white = M("shop_white", "#fffaf3", 0.2f);
        var glass = M("shop_glass", "#bfe3ff", 0.6f, new Color(0.35f, 0.45f, 0.6f));
        float x = l.X;
        // the body: a block 7.4 wide, 7 deep, 5 tall, with a parapet; the front face is at FrontZ
        Prim(PrimitiveType.Cube, "Body", t, V(x, 2.5f, FrontZ + 3.5f), V(7.4f, 5f, 7f), body);
        Prim(PrimitiveType.Cube, "Parapet", t, V(x, 5.3f, FrontZ + 0.1f), V(7.6f, 0.6f, 0.4f), white);
        Prim(PrimitiveType.Cube, "Stripe", t, V(x, 4.92f, FrontZ - 0.12f), V(7.6f, 0.16f, 0.08f), trim);
        // the doorway module in the middle with its door, windows either side
        // GFX 11A: the front module keeps the kit palette with the shop's light tint; the door is one solid shop color
        var front = Lit("hub_front_" + l.Id, C(l.FrontTint), 0.12f);
        front.SetTexture("_BaseMap", restoMat.GetTexture("_BaseMap"));
        Fbx(Resto + "wall_doorway.fbx", t, V(x, 0, FrontZ - 0.2f), 180f, 1f, front, "Front");
        Fbx(Resto + "door_A.fbx", t, V(x, 0, FrontZ - 0.2f), 180f, 1f, M("door_" + l.Id, l.DoorTint, 0.25f), "DoorModel");
        foreach (float side in new[] { -2.75f, 2.75f })
        {
            Prim(PrimitiveType.Cube, "WindowFrame", t, V(x + side, 1.75f, FrontZ - 0.05f), V(1.6f, 1.9f, 0.1f), white);
            Prim(PrimitiveType.Cube, "Window", t, V(x + side, 1.75f, FrontZ - 0.1f), V(1.3f, 1.6f, 0.06f), glass, null, false);
            Prim(PrimitiveType.Cube, "Sill", t, V(x + side, 0.75f, FrontZ - 0.2f), V(1.7f, 0.1f, 0.3f), trim);
        }
        // a short striped awning over the door
        var stripe = M("awning_" + l.Id, l.Awning, 0.25f);
        for (int i = 0; i < 6; i++)
            Prim(PrimitiveType.Cube, "Awning", t, V(x - 2f + 0.8f * i, 3.55f, FrontZ - 0.75f), V(0.8f, 0.07f, 1.5f), i % 2 == 0 ? stripe : white, V(-18f, 0, 0));
        // the sign: a panel above, with the name in big lower-case letters
        Prim(PrimitiveType.Cube, "SignPanel", t, V(x, 4.55f, FrontZ - 0.25f), V(5.6f, 1.1f, 0.2f), white);
        Prim(PrimitiveType.Cube, "SignEdge", t, V(x, 4.55f, FrontZ - 0.2f), V(5.8f, 1.25f, 0.12f), trim);
        SignText(t, l.Sign, V(x, 4.55f, FrontZ - 0.37f), new Vector2(5.2f, 0.95f), Ink);
        // planters by the door
        var planter = M("planter", "#fff6ea", 0.15f);
        foreach (float side in new[] { -1.55f, 1.55f })
        {
            Prim(PrimitiveType.Cube, "Planter", t, V(x + side * 2.4f, 0.3f, FrontZ - 0.55f), V(1.0f, 0.6f, 0.6f), planter);
            Fbx(Forest + "Bush_2_A_Color1.fbx", t, V(x + side * 2.4f, 0.6f, FrontZ - 0.55f), x * 17f + side * 40f, 1.1f, blossomMat, "PlanterBush");
        }
        ShopProps(t, l, blocks);
        // the empty the shop code binds: on the threshold, with the spot she stands on when she comes back out
        var door = new GameObject("ShopDoor_" + l.Id);
        door.transform.SetParent(t, false);
        door.transform.position = V(x, -0.8f, FrontZ - 1.1f);   // 0.8 m under the ground: the shop code hangs its name pin 3.3 m over this, so it sits on the awning, not over the sign
        var stand = new GameObject("Stand");
        stand.transform.SetParent(door.transform, false);
        stand.transform.position = V(x + 0.6f, 0, FrontZ - 2.9f);
    }

    /// <summary>GFX 11A (advisor 19:40 item 2): one big prop in front of each shop that says what it sells without reading.</summary>
    static void ShopProps(Transform t, Lot l, Transform blocks)
    {
        float x = l.X, z = FrontZ - 0.85f;
        switch (l.Id)
        {
            case "furniture":
            {
                // a sofa in front of the left window, a standing lamp by the right one
                Fbx(Furn + "couch.fbx", t, V(x - 2.75f, 0, z), 180f, 0.65f, furnMat, "ShopPropSofa");
                Fbx(Furn + "lamp_standing.fbx", t, V(x + 2.75f, 0, z + 0.2f), 180f, 0.7f, furnMat, "ShopPropLamp");
                Block(blocks, x - 2.75f, z, 1.0f); Block(blocks, x + 2.75f, z + 0.2f, 0.4f);
                break;
            }
            case "music":
            {
                // a giant guitar leaning on the wall left of the door, a bass drum on the right
                var g = Group("ShopPropGuitar", t).transform;
                g.position = V(x - 2.75f, 0, FrontZ - 0.45f);
                g.rotation = Quaternion.Euler(-8f, 0, 6f);
                var wood = M("guitar_body", "#f08a3c", 0.45f);
                var dark = M("guitar_dark", "#3b2a4a", 0.2f);
                Prim(PrimitiveType.Sphere, "Lower", g, V(0, 0.62f, 0), V(1.05f, 1.0f, 0.28f), wood);
                Prim(PrimitiveType.Sphere, "Upper", g, V(0, 1.22f, 0), V(0.8f, 0.78f, 0.26f), wood);
                Prim(PrimitiveType.Cylinder, "Hole", g, V(0, 1.02f, -0.12f), V(0.3f, 0.02f, 0.3f), dark, V(90f, 0, 0), false);
                Prim(PrimitiveType.Cube, "Bridge", g, V(0, 0.55f, -0.13f), V(0.4f, 0.06f, 0.05f), dark, null, false);
                Prim(PrimitiveType.Cube, "Neck", g, V(0, 2.0f, -0.02f), V(0.16f, 1.25f, 0.08f), M("guitar_neck", "#7a4a2a", 0.3f));
                Prim(PrimitiveType.Cube, "Head", g, V(0, 2.72f, -0.02f), V(0.26f, 0.34f, 0.09f), dark);
                var drum = Group("ShopPropDrum", t).transform;
                drum.position = V(x + 2.75f, 0, z);
                Prim(PrimitiveType.Cylinder, "Shell", drum, V(0, 0.55f, 0), V(1.0f, 0.3f, 1.0f), M("drum_shell", "#e2456e", 0.5f), V(90f, 0, 0));
                Prim(PrimitiveType.Cylinder, "Skin", drum, V(0, 0.55f, -0.31f), V(0.92f, 0.01f, 0.92f), M("drum_skin", "#fffaf3", 0.2f), V(90f, 0, 0), false);
                Prim(PrimitiveType.Cylinder, "Star", drum, V(0, 0.55f, -0.33f), V(0.36f, 0.01f, 0.36f), M("drum_star", "#ffd23a", 0.3f, new Color(0.3f, 0.22f, 0f)), V(90f, 0, 0), false);
                Block(blocks, x - 2.75f, FrontZ - 0.45f, 0.6f); Block(blocks, x + 2.75f, z, 0.6f);
                break;
            }
            case "pets":
            {
                // a dog house on the left, a paw sign on a post on the right
                var h = Group("ShopPropDogHouse", t).transform;
                h.position = V(x - 2.75f, 0, z);
                var wall = M("doghouse", "#ff9a6a", 0.15f);
                var roof = M("doghouse_roof", "#6b4a8a", 0.2f);
                Prim(PrimitiveType.Cube, "Box", h, V(0, 0.45f, 0), V(1.2f, 0.9f, 1.0f), wall);
                Prim(PrimitiveType.Cube, "RoofL", h, V(-0.33f, 1.08f, 0), V(0.8f, 0.08f, 1.15f), roof, V(0, 0, 38f));
                Prim(PrimitiveType.Cube, "RoofR", h, V(0.33f, 1.08f, 0), V(0.8f, 0.08f, 1.15f), roof, V(0, 0, -38f));
                Prim(PrimitiveType.Cube, "Gable", h, V(0, 1.05f, -0.49f), V(0.6f, 0.35f, 0.04f), wall, V(0, 0, 45f));
                Prim(PrimitiveType.Cube, "Door", h, V(0, 0.36f, -0.51f), V(0.46f, 0.6f, 0.02f), M("doghouse_hole", "#3b2a4a", 0.1f), null, false);
                Prim(PrimitiveType.Cube, "Bowl", h, V(0.75f, 0.06f, -0.4f), V(0.32f, 0.12f, 0.32f), M("bowl", "#5ab0ff", 0.4f));
                var sign = Group("ShopPropPawSign", t).transform;
                sign.position = V(x + 2.75f, 0, z);
                var cream = M("paw_plate", "#fffaf3", 0.2f);
                var paw = M("paw", "#6b4a8a", 0.2f);
                Prim(PrimitiveType.Cube, "Post", sign, V(0, 0.8f, 0.05f), V(0.1f, 1.6f, 0.1f), M("paw_post", "#c98a5a", 0.2f));
                Prim(PrimitiveType.Cylinder, "Plate", sign, V(0, 1.75f, 0), V(1.0f, 0.04f, 1.0f), cream, V(90f, 0, 0));
                Prim(PrimitiveType.Sphere, "Pad", sign, V(0, 1.65f, -0.05f), V(0.42f, 0.34f, 0.06f), paw, null, false);
                float[,] toes = { { -0.22f, 1.88f }, { -0.08f, 1.97f }, { 0.08f, 1.97f }, { 0.22f, 1.88f } };
                for (int i = 0; i < 4; i++) Prim(PrimitiveType.Sphere, "Toe", sign, V(toes[i, 0], toes[i, 1], -0.05f), V(0.13f, 0.16f, 0.06f), paw, null, false);
                Block(blocks, x - 2.75f, z, 0.8f); Block(blocks, x + 2.75f, z, 0.3f);
                break;
            }
        }
    }

    static void MakeLot(Transform t, Lot l)
    {
        // a lot kept for stage 11B: grass, a low fence, a sign on two posts; no door yet
        var fence = M("fence", "#fffaf3", 0.2f);
        var trim = M("lot_" + l.Id, l.Trim, 0.2f);
        float x = l.X;
        Prim(PrimitiveType.Cube, "LotGrass", t, V(x, 0.02f, FrontZ + 3.5f), V(7.4f, 0.04f, 7f), M("lot_grass", "#8fcf72", 0.05f), null, false);
        for (int i = 0; i <= 8; i++) Prim(PrimitiveType.Cube, "Picket", t, V(x - 3.6f + i * 0.9f, 0.45f, FrontZ), V(0.12f, 0.9f, 0.08f), fence);
        Prim(PrimitiveType.Cube, "Rail", t, V(x, 0.6f, FrontZ), V(7.4f, 0.1f, 0.06f), fence);
        Prim(PrimitiveType.Cube, "SignPostL", t, V(x - 1.6f, 1.1f, FrontZ + 0.6f), V(0.14f, 2.2f, 0.14f), fence);
        Prim(PrimitiveType.Cube, "SignPostR", t, V(x + 1.6f, 1.1f, FrontZ + 0.6f), V(0.14f, 2.2f, 0.14f), fence);
        Prim(PrimitiveType.Cube, "SignBoard", t, V(x, 1.9f, FrontZ + 0.55f), V(3.8f, 1.3f, 0.12f), trim);
        Prim(PrimitiveType.Cube, "SignFace", t, V(x, 1.9f, FrontZ + 0.48f), V(3.6f, 1.1f, 0.04f), fence);
        SignText(t, l.Sign, V(x, 2.15f, FrontZ + 0.44f), new Vector2(3.3f, 0.5f), Ink);
        SignText(t, l.Sub, V(x, 1.65f, FrontZ + 0.44f), new Vector2(3.0f, 0.36f), new Color32(0x6b, 0x60, 0x90, 255));
        Fbx(Forest + "Tree_3_A_Color1.fbx", t, V(x + 2.2f, 0, FrontZ + 4.5f), x * 9f, 1.0f, forestMat, "LotTree");
        var marker = new GameObject(l.Id + "_Spot");   // where 11B's door will go
        marker.transform.SetParent(t, false);
        marker.transform.position = V(x, 0, FrontZ - 1.1f);
    }

    // ---------- the skyline ----------

    static void MakeBuildings(Transform t)
    {
        string[] back = { "building_G", "building_C", "building_D", "building_H", "building_B", "building_E", "building_A", "building_F", "building_C" };
        for (int i = 0; i < back.Length; i++)
            Fbx(City + back[i] + ".fbx", t, V(-36f + i * 9f, 0, 33f), 0f, CityScale, cityMat, "Back_" + (i + 1));
        string[] west = { "building_E", "building_A", "building_F", "building_C", "building_B" };
        string[] east = { "building_D", "building_E", "building_G", "building_A", "building_H" };
        for (int i = 0; i < west.Length; i++)
        {
            Fbx(City + west[i] + ".fbx", t, V(-40f, 0, -26f + i * 11f), -90f, CityScale, cityMat, "West_" + (i + 1));
            Fbx(City + east[i] + ".fbx", t, V(40f, 0, -26f + i * 11f), 90f, CityScale, cityMat, "East_" + (i + 1));
        }
        for (int i = 0; i < 5; i++)
            Fbx(City + (i % 2 == 0 ? "building_B" : "building_F") + ".fbx", t, V(-30f + i * 15f, 0, -42f), 180f, CityScale, cityMat, "South_" + (i + 1));
    }

    // ---------- the park ----------

    static void MakePark(Transform t, Transform blocks)
    {
        // the pond: a flat water plane (GFX adds the water shader to hub_pond_water) in a pebble rim
        var water = M("pond_water", "#5fb6e6", 0.85f, new Color(0.05f, 0.12f, 0.2f));
        var rim = M("pond_rim", "#d9cbb8", 0.1f);
        Prim(PrimitiveType.Cylinder, "Pond_Rim", t, V(-17f, 0.02f, -14f), V(15f, 0.04f, 11f), rim, null, false);
        Prim(PrimitiveType.Cylinder, "Pond_Water", t, V(-17f, 0.05f, -14f), V(14f, 0.02f, 10f), water, null, false);
        KeepOut(blocks, "PondKeepOut", V(-17f, 0, -14f), 13.2f, 9.2f);
        var lily = M("lily", "#6fbf5a", 0.2f);
        var lilyFlower = M("lily_flower", "#ffd1e3", 0.2f, new Color(0.3f, 0.15f, 0.2f));
        var pads = new[] { (-20f, -12.5f), (-14.5f, -15.8f), (-18.5f, -16f), (-13f, -12f) };
        foreach (var p in pads)
        {
            Prim(PrimitiveType.Cylinder, "LilyPad", t, V(p.Item1, 0.07f, p.Item2), V(0.9f, 0.01f, 0.9f), lily, null, false);
            Prim(PrimitiveType.Sphere, "LilyFlower", t, V(p.Item1 + 0.2f, 0.12f, p.Item2), V(0.22f, 0.12f, 0.22f), lilyFlower, null, false);
        }
        var rocks = new[] { (-23.8f, -11.5f, 1.2f), (-10.4f, -16.5f, 1.0f), (-20f, -18.6f, 0.9f), (-12.2f, -10.2f, 0.8f) };
        foreach (var r in rocks) Fbx(Forest + "Rock_1_A_Color1.fbx", t, V(r.Item1, 0, r.Item2), r.Item1 * 30f, r.Item3, forestMat, "PondRock");

        // trees round the park (not on the paths or the loops the townspeople walk)
        var trees = new[]
        {
            (-30.5f, 2f, "Tree_1_A_Color1", true), (-24f, 1.5f, "Tree_2_A_Color1", false), (-10f, 1.5f, "Tree_4_A_Color1", true), (-3.5f, 2f, "Tree_1_A_Color1", false),
            (-30.5f, -7f, "Tree_2_A_Color1", false), (-30.5f, -20f, "Tree_4_A_Color1", true),
            (-3.2f, -8f, "Tree_2_A_Color1", true), (-3.2f, -21f, "Tree_1_A_Color1", false),
            // GFX 11A (advisor 19:40 item 3): no tall trees on the south edge (z -30.5): the camera stands there when she walks the south path; bushes instead
            (-25.5f, -6.5f, "Tree_3_A_Color1", false), (-8.5f, -22.5f, "Tree_3_A_Color1", true), (-25.5f, -22f, "Tree_1_A_Color1", true),
        };
        foreach (var tr in trees)
        {
            var tree = Fbx(Forest + tr.Item3 + ".fbx", t, V(tr.Item1, 0, tr.Item2), tr.Item1 * 40f + tr.Item2 * 13f, 1.15f, tr.Item4 ? blossomMat : forestMat, "Tree");
            tree.AddComponent<Occluder>();
            Block(blocks, tr.Item1, tr.Item2, 0.55f);
        }
        var bushes = new[] { (-21f, 4.8f), (-13f, 4.8f), (-27f, -2f), (-7f, -2f), (-31f, -14f), (-2.8f, -14.5f), (-17f, -29.5f), (-26.6f, -28.6f), (-30.5f, -30.5f), (-12f, -30.5f), (-22f, -30.5f) };
        int k = 0;
        foreach (var b in bushes)
        {
            string f = (k++ % 3) switch { 0 => "Bush_1_A_Color1", 1 => "Bush_2_A_Color1", _ => "Bush_4_A_Color1" };
            Fbx(Forest + f + ".fbx", t, V(b.Item1, 0, b.Item2), k * 53f, 1.5f, (k % 2 == 0) ? blossomMat : forestMat, "Bush");
            Block(blocks, b.Item1, b.Item2, 0.5f);
        }
        // grass tufts (walk-through) and flower beds
        var rng = new System.Random(11);
        for (int i = 0; i < 26; i++)
        {
            float gx = -31f + (float)rng.NextDouble() * 28f, gz = -31f + (float)rng.NextDouble() * 34f;
            if (Mathf.Abs(gx + 17f) < 9f && Mathf.Abs(gz + 14f) < 7f) continue;   // not in the pond
            Fbx(Forest + (i % 2 == 0 ? "Grass_1_A_Color1" : "Grass_2_A_Color1") + ".fbx", t, V(gx, 0, gz), i * 37f, 1.3f, forestMat, "Grass");
        }
        var petals = new[] { M("flower_pink", "#ff8fbd", 0.2f), M("flower_sun", "#ffd25a", 0.2f), M("flower_lilac", "#b3a2ff", 0.2f) };
        var beds = new[] { (-21f, -2.5f), (-13f, -2.5f) };
        foreach (var bd in beds)
        {
            Prim(PrimitiveType.Cube, "FlowerBed", t, V(bd.Item1, 0.1f, bd.Item2 + 2.2f), V(4f, 0.2f, 1.2f), M("soil", "#8a5a3c", 0.05f));
            for (int i = 0; i < 9; i++)
                Prim(PrimitiveType.Sphere, "Flower", t, V(bd.Item1 - 1.6f + i * 0.4f, 0.35f, bd.Item2 + 2.2f + ((i % 2) - 0.5f) * 0.5f), V(0.3f, 0.3f, 0.3f), petals[i % 3], null, false);
            Block(blocks, bd.Item1 - 1.2f, bd.Item2 + 2.2f, 0.7f); Block(blocks, bd.Item1 + 1.2f, bd.Item2 + 2.2f, 0.7f);
        }
        // benches facing the pond
        var benches = new[] { (-17f, -4.6f, 180f), (-17f, -23.4f, 0f) };   // outside the walkers' loop round the pond
        foreach (var b in benches)
        {
            Fbx(City + "bench.fbx", t, V(b.Item1, 0, b.Item2), b.Item3, CityScale, cityMat, "Bench");
            Block(blocks, b.Item1, b.Item2, 0.8f);
        }
        // the park sign at the path from the street
        var post = M("sign_post", "#3a3a68", 0.4f);
        Prim(PrimitiveType.Cylinder, "ParkSignPole", t, V(-19.2f, 1.1f, 3.6f), V(0.12f, 1.1f, 0.12f), post);
        Prim(PrimitiveType.Cube, "ParkSignBoard", t, V(-19.2f, 2.3f, 3.6f), V(2.6f, 0.8f, 0.1f), M("park_sign", "#7fd8c0", 0.2f));
        SignText(t, "pond park", V(-19.2f, 2.3f, 3.53f), new Vector2(2.3f, 0.55f), Ink);
        Block(blocks, -19.2f, 3.6f, 0.3f);
    }

    static void MakeButterflies(Transform park)
    {
        var g = Group("Butterflies", park).transform;
        var colors = new[] { "#ff9fd0", "#ffd25a", "#b3a2ff", "#ffffff", "#ff9a52", "#86e0b6" };
        var homes = new[] { V(-21f, 0, 0f), V(-13f, 0, 0f), V(-25f, 0, -8f), V(-9f, 0, -20f), V(-19f, 0, -24f), V(-27f, 0, -18f), V(-7f, 0, -8f), V(-14f, 0, -4f) };
        for (int i = 0; i < homes.Length; i++)
        {
            var m = DoubleSided("hub_butterfly_" + (i % colors.Length), C(colors[i % colors.Length]), 0.2f, C(colors[i % colors.Length]) * 0.25f);
            var b = Group("Butterfly", g).transform;
            b.position = homes[i] + V(0, 1.3f, 0);
            var body = Prim(PrimitiveType.Cube, "Body", b, Vector3.zero, V(0.03f, 0.03f, 0.16f), M("butterfly_body", "#2b2350", 0.2f), null, false);
            var wl = Group("WingL", b).transform; var wr = Group("WingR", b).transform;
            Prim(PrimitiveType.Quad, "Wing", wl, V(-0.1f, 0, 0), V(0.2f, 0.16f, 1f), m, V(90, 0, 0), false);
            Prim(PrimitiveType.Quad, "Wing", wr, V(0.1f, 0, 0), V(0.2f, 0.16f, 1f), m, V(90, 0, 0), false);
            var bf = b.gameObject.AddComponent<Butterfly>();
            bf.wingL = wl; bf.wingR = wr; bf.home = homes[i];
            bf.radius = 1.6f + (i % 3) * 0.6f; bf.height = 1.0f + (i % 4) * 0.25f; bf.speed = 0.28f + (i % 5) * 0.05f; bf.phase = i * 1.7f;
        }
    }

    // ---------- the plaza ----------

    static void MakePlaza(Transform t, Transform blocks)
    {
        var stone = M("fountain_stone", "#f3e6cf", 0.2f);
        var water = M("fountain_water", "#7cc8ff", 0.85f, new Color(0.1f, 0.2f, 0.3f));
        Vector3 c = V(17.5f, 0, -13f);
        Prim(PrimitiveType.Cylinder, "FountainBasin", t, c + V(0, 0.35f, 0), V(5f, 0.35f, 5f), stone);
        Prim(PrimitiveType.Cylinder, "FountainWater", t, c + V(0, 0.71f, 0), V(4.5f, 0.02f, 4.5f), water, null, false);
        Prim(PrimitiveType.Cylinder, "FountainPillar", t, c + V(0, 1.3f, 0), V(0.6f, 1.0f, 0.6f), stone);
        Prim(PrimitiveType.Cylinder, "FountainBowl", t, c + V(0, 2.35f, 0), V(1.8f, 0.12f, 1.8f), stone);
        Prim(PrimitiveType.Sphere, "FountainTop", t, c + V(0, 2.75f, 0), V(0.6f, 0.6f, 0.6f), M("fountain_top", "#ffd23a", 0.4f));
        Block(blocks, c.x, c.z, 2.6f);
        Motes("FountainSpray", c + V(0, 2.4f, 0), V(1.6f, 0.4f, 1.6f), new Color(0.9f, 0.95f, 1.2f, 0.7f), Color.white, 30, 14f, new Vector2(0.06f, 0.12f), new Vector2(0.6f, 1.0f), 0.3f, -1.2f, "hub_spray_particle");
        // benches round the fountain, planters, cafe tables at the plaza's south end
        var benches = new[] { (17.5f, -6.8f, 180f), (17.5f, -19.2f, 0f), (11.2f, -13f, 90f), (23.8f, -13f, -90f) };
        foreach (var b in benches)
        {
            Fbx(City + "bench.fbx", t, V(b.Item1, 0, b.Item2), b.Item3, CityScale, cityMat, "Bench");
            Block(blocks, b.Item1, b.Item2, 0.8f);
        }
        var planter = M("planter", "#fff6ea", 0.15f);
        var spots = new[] { (5f, -2f), (30f, -2f), (5f, -29f), (30f, -29f), (12f, -24f), (23f, -24f) };
        foreach (var p in spots)
        {
            Prim(PrimitiveType.Cube, "Planter", t, V(p.Item1, 0.35f, p.Item2), V(1.4f, 0.7f, 1.4f), planter);
            Fbx(Forest + "Tree_3_A_Color1.fbx", t, V(p.Item1, 0.7f, p.Item2), p.Item1 * 13f, 0.7f, blossomMat, "PlanterTree").AddComponent<Occluder>();
            Block(blocks, p.Item1, p.Item2, 0.9f);
        }
        for (int i = 0; i < 3; i++)
        {
            var g = Group("CafeTable", t).transform;
            g.position = V(10f + i * 7.5f, 0, -28.5f);
            Fbx(Resto + "table_round_A_small.fbx", g, Vector3.zero, 0f, 0.9f, restoMat, "Table");
            Fbx(Resto + "chair_A.fbx", g, V(-1.1f, 0, 0.15f), 90f, 0.9f, restoMat, "Chair");
            Fbx(Resto + "chair_A.fbx", g, V(1.1f, 0, -0.15f), -90f, 0.9f, restoMat, "Chair");
            Block(blocks, g.position.x, g.position.z, 0.75f);
            Block(blocks, g.position.x - 1.1f, g.position.z, 0.4f);
            Block(blocks, g.position.x + 1.1f, g.position.z, 0.4f);
        }
        foreach (var x in new[] { 6f, 29f })
            foreach (var z in new[] { -10f, -20f })
            {
                Fbx(City + "streetlight.fbx", t, V(x, 0, z), x < 15f ? 90f : -90f, CityScale, cityMat, "Streetlight").AddComponent<Occluder>();
                Block(blocks, x, z, 0.3f);
            }
        // the plaza sign
        var post = M("sign_post", "#3a3a68", 0.4f);
        Prim(PrimitiveType.Cylinder, "PlazaSignPole", t, V(8.5f, 1.1f, 3.6f), V(0.12f, 1.1f, 0.12f), post);
        Prim(PrimitiveType.Cube, "PlazaSignBoard", t, V(8.5f, 2.3f, 3.6f), V(2.6f, 0.8f, 0.1f), M("plaza_sign", "#ffb08a", 0.2f));
        SignText(t, "the plaza", V(8.5f, 2.3f, 3.53f), new Vector2(2.3f, 0.55f), Ink);
        Block(blocks, 8.5f, 3.6f, 0.3f);
    }

    // ---------- the bus stop ----------

    static void MakeBusStop(Transform t, Transform blocks)
    {
        var frame = M("bus_frame", "#3a3a68", 0.4f);
        var glass = M("bus_glass", "#bfe3ff", 0.6f, new Color(0.2f, 0.28f, 0.4f));
        var roof = M("bus_roof", "#a8a9fc", 0.3f);
        float x = 25f, z = 5.6f;
        Prim(PrimitiveType.Cube, "ShelterRoof", t, V(x, 2.6f, z), V(4.2f, 0.15f, 1.8f), roof);
        Prim(PrimitiveType.Cube, "ShelterBack", t, V(x, 1.4f, z + 0.8f), V(4f, 2.2f, 0.06f), glass, null, false);
        foreach (float dx in new[] { -2f, 2f }) Prim(PrimitiveType.Cube, "ShelterPost", t, V(x + dx, 1.3f, z + 0.8f), V(0.12f, 2.6f, 0.12f), frame);
        Prim(PrimitiveType.Cube, "ShelterBench", t, V(x, 0.45f, z + 0.45f), V(3f, 0.1f, 0.45f), M("bus_bench", "#d9a273", 0.2f));
        Prim(PrimitiveType.Cube, "ShelterSign", t, V(x, 3.05f, z - 0.2f), V(2.6f, 0.7f, 0.1f), M("bus_sign", "#ffd23a", 0.3f));
        SignText(t, "bus stop", V(x, 3.05f, z - 0.27f), new Vector2(2.3f, 0.5f), Ink);
        BlockLine(blocks, new Vector2(x - 2f, z + 0.8f), new Vector2(x + 2f, z + 0.8f), 0.35f);
        // a parked tour bus at the kerb
        var paint = M("bus_paint", "#ff8fbd", 0.3f);
        var bx = 27f; var bz = 8.6f;
        Prim(PrimitiveType.Cube, "BusBody", t, V(bx, 1.55f, bz), V(9f, 2.5f, 2.5f), paint);
        Prim(PrimitiveType.Cube, "BusRoof", t, V(bx, 2.85f, bz), V(8.8f, 0.12f, 2.4f), M("bus_white", "#fffaf3", 0.3f));
        Prim(PrimitiveType.Cube, "BusWindows", t, V(bx, 2.05f, bz - 1.26f), V(8.2f, 0.9f, 0.04f), glass, null, false);
        Prim(PrimitiveType.Cube, "BusStripe", t, V(bx, 1.2f, bz - 1.27f), V(9f, 0.25f, 0.04f), M("bus_stripe", "#7f6ff0", 0.3f), null, false);
        var tire = M("bus_tire", "#2b2350", 0.1f);
        foreach (float dx in new[] { -3f, 3f })
            Prim(PrimitiveType.Cylinder, "Wheel", t, V(bx + dx, 0.45f, bz - 1.2f), V(0.9f, 0.12f, 0.9f), tire, V(90, 0, 0));
        SignText(t, "tour bus", V(bx - 1.5f, 1.55f, bz - 1.3f), new Vector2(3.6f, 0.6f), C("#fffaf3"));
        BlockLine(blocks, new Vector2(bx - 4.3f, bz), new Vector2(bx + 4.3f, bz), 1.3f, 1.4f);
    }

    // ---------- the townspeople ----------

    static Vector3[] Loop(Vector3 c, float rx, float rz, int n, float start = 0f)
    {
        var pts = new Vector3[n];
        for (int i = 0; i < n; i++) { float a = start + i * Mathf.PI * 2f / n; pts[i] = c + V(Mathf.Cos(a) * rx, 0, Mathf.Sin(a) * rz); }
        return pts;
    }

    static Vector3[] Reverse(Vector3[] a) { var b = (Vector3[])a.Clone(); System.Array.Reverse(b); return b; }

    static void MakeTownspeople(Transform t)
    {
        // where each walks: sidewalks, round the pond and the fountain, across the plaza and the crosswalk
        Vector3[] north = { V(-28f, 0, 17.5f), V(28f, 0, 17.5f) };
        Vector3[] northB = { V(26f, 0, 16f), V(-26f, 0, 16f) };
        Vector3[] south = { V(-29f, 0, 5f), V(14f, 0, 5f) };
        Vector3[] pond = Loop(V(-17f, 0, -14f), 10.2f, 7.8f, 10);
        Vector3[] fountain = Loop(V(17.5f, 0, -13f), 4.2f, 4.2f, 8);
        Vector3[] plazaCross = { V(8f, 0, -4f), V(27f, 0, -4f), V(27f, 0, -22f), V(8f, 0, -22f) };
        Vector3[] crossing = { V(2f, 0, 5.2f), V(2f, 0, 15f) };
        Vector3[] parkOuter = { V(-28.5f, 0, -3f), V(-28.5f, 0, -26f), V(-5.5f, 0, -26f), V(-5.5f, 0, -3f) };
        Vector3[] benchPace = { V(-21f, 0, -4.4f), V(-19.4f, 0, -4.4f) };
        Vector3[] busPace = { V(20.5f, 0, 4.6f), V(17f, 0, 4.6f) };
        Vector3[] plazaEdge = { V(3.5f, 0, 2.5f), V(31f, 0, 2.5f), V(31f, 0, -30.5f), V(3.5f, 0, -30.5f) };

        // (who, path, prefab index, crowd colors or null, speed)
        var plan = new (string, Vector3[], int, string, float)[]
        {
            ("gardener", Reverse(pond), 0, "crowd_knight_coral", 1.0f),
            ("mail carrier", north, 2, null, 1.4f),
            ("jogger", parkOuter, 1, "crowd_mage_teal", 2.6f),
            ("baker", northB, 1, null, 1.2f),
            ("painter", pond, 1, "crowd_mage_pink", 0.9f),
            ("neighbor", south, 0, null, 1.2f),
            ("crossing guard", crossing, 2, "crowd_knight_sky", 1.0f),
            ("bird watcher", Rotate(parkOuter, 2), 0, "crowd_knight_lilac", 1.1f),
            ("music fan", fountain, 1, "crowd_mage_sun", 1.2f),
            ("student", plazaCross, 0, "crowd_knight_lilac", 1.3f),
            ("grandpa", benchPace, 2, "crowd_knight_coral", 0.7f),
            ("bus driver", busPace, 1, "crowd_mage_pink", 0.9f),
            ("skater", plazaEdge, 2, "crowd_knight_sky", 2.2f),
        };
        if (plan.Length != HubRules.Folk.Length) throw new System.Exception("one plan per HubRules.Folk");
        for (int i = 0; i < plan.Length; i++)
        {
            var p = plan[i];
            HubFolk f = HubRules.Folk[i];
            if (f.Name != p.Item1) throw new System.Exception("plan out of step with HubRules.Folk at " + i);
            var root = Group("Folk_" + (i + 1).ToString("00") + "_" + f.Name.Replace(' ', '_'), t).transform;
            root.position = p.Item2[0];
            if (p.Item2.Length > 1) root.rotation = Quaternion.LookRotation((p.Item2[1] - p.Item2[0]).normalized, Vector3.up);
            var fig = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(WorldArtBuilder.CrewPrefabs[p.Item3]), root);
            fig.transform.localPosition = Vector3.zero;
            fig.transform.localRotation = Quaternion.identity;
            if (p.Item4 != null) Redress(fig, p.Item4);
            var tp = root.gameObject.AddComponent<Townsperson>();
            tp.displayName = f.Name;
            tp.line = f.Line;
            tp.path = p.Item2;
            tp.speed = p.Item5;
            tp.pause = p.Item5 > 2f ? 0.3f : 1.8f;
            tp.animator = fig.GetComponentInChildren<Animator>();
        }
    }

    static Vector3[] Rotate(Vector3[] a, int n) { var b = new Vector3[a.Length]; for (int i = 0; i < a.Length; i++) b[i] = a[(i + n) % a.Length]; return b; }

    /// <summary>Puts the crowd look's top, legs and head materials (same KayKit model) on a crew figure, so the townspeople are not the venue crew.</summary>
    static void Redress(GameObject fig, string look)
    {
        var top = AssetDatabase.LoadAssetAtPath<Material>(WorldArtBuilder.MatDir + "/" + look + "_top.mat");
        var legs = AssetDatabase.LoadAssetAtPath<Material>(WorldArtBuilder.MatDir + "/" + look + "_legs.mat");
        var head = AssetDatabase.LoadAssetAtPath<Material>(WorldArtBuilder.MatDir + "/" + look + "_head.mat");
        if (top == null || legs == null || head == null) throw new System.Exception("missing crowd look " + look);
        foreach (var r in fig.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            if (r.name == "FaceDecal") continue;   // the crew's smile decal keeps its own material
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                string n = mats[i] != null ? mats[i].name : "";
                mats[i] = n.EndsWith("_legs") ? legs : n.EndsWith("_head") ? head : top;
            }
            r.sharedMaterials = mats;
        }
    }
}
