// Phase 11B: the science lab and the library fronts for the hub's reserved lots (Lot_ScienceLab, Lot_Library). Built as two prefabs in
// Assets/World/Gameplay/Resources/SubjectFronts/, which SubjectDesk places at runtime on each lot's "<lot>_Spot" empty, so Hub.unity and the hub
// builder stay as they are. Each front: a small building (body, door, two windows, an awning, a TMP sign "science lab" / "library", a flask or
// an open book on the roof), a paved path to the door, two bushes, an outdoor table (flasks / a book cart) and the keeper: an invented scientist
// or librarian, a crew model in their own colors (the scientist in a white coat). Re-runnable; materials are new subj_* files.
//
//   Unity.exe -batchmode -nographics -projectPath world_tour_unity -executeMethod SubjectFrontBuilder.Build
//
// Local layout (metres, origin = the spot on the sidewalk in front of the lot, +z into the lot, the street side is -z): the lot's fence line
// is z = 1.1 (the shop row keep-out starts there), the building's front face z = 2.3, the keeper stands at (1.5, 0, 0.55) facing the street.
using UnityEditor;
using UnityEngine;
using WorldTour.World.Gameplay;
using static PlaceKit;

public static class SubjectFrontBuilder
{
    public const string Dir = "Assets/World/Gameplay/Resources/SubjectFronts";
    static readonly Color Ink = new Color32(0x2b, 0x23, 0x50, 255);

    sealed class Spec
    {
        public string Subject, Sign, Keeper, Body, Trim, Awning, KeeperLook, CoatHex;
        public int Prefab;
    }

    [MenuItem("World Tour/Build subject fronts (11B)")]
    public static void Build()
    {
        System.IO.Directory.CreateDirectory(Dir);
        var specs = new[]
        {
            new Spec { Subject = "science", Sign = "science lab", Keeper = "scientist", Body = "#e3f1ff", Trim = "#3c8fd6", Awning = "#5aa9e6", KeeperLook = "crowd_mage_teal", CoatHex = "#f6f8fb", Prefab = 0 },
            new Spec { Subject = "social_studies", Sign = "library", Keeper = "librarian", Body = "#f4e4d2", Trim = "#9c4f2e", Awning = "#c0504d", KeeperLook = "crowd_knight_lilac", CoatHex = null, Prefab = 2 },
        };
        foreach (Spec s in specs) BuildOne(s);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("SubjectFrontBuilder: built " + specs.Length + " fronts in " + Dir);
    }

    static Material Kit(string name) { return AssetDatabase.LoadAssetAtPath<Material>(WorldArtBuilder.MatDir + "/" + name + ".mat"); }
    static Material M(string name, string hex, float smooth = 0.15f, Color? glow = null) { return Lit("subj_" + name, C(hex), smooth, glow); }

    static void BuildOne(Spec s)
    {
        var root = new GameObject("SubjectFront_" + s.Subject);
        Transform t = root.transform;
        var body = M(s.Subject + "_body", s.Body, 0.1f);
        var trim = M(s.Subject + "_trim", s.Trim, 0.2f);
        var awning = M(s.Subject + "_awning", s.Awning, 0.25f);
        var white = M("white", "#fffaf3", 0.2f);
        var glass = M("glass", "#bfe3ff", 0.6f, new Color(0.35f, 0.45f, 0.6f));
        var door = M("door", "#6b4f3a", 0.25f);
        var paving = M("paving", "#e9dfcf", 0.08f);

        // the building: 6.4 wide, 4.4 tall, 5.2 deep, front face at z 2.3
        Prim(PrimitiveType.Cube, "Body", t, V(0, 2.2f, 4.9f), V(6.4f, 4.4f, 5.2f), body);
        Prim(PrimitiveType.Cube, "Parapet", t, V(0, 4.6f, 2.4f), V(6.6f, 0.5f, 0.4f), white);
        Prim(PrimitiveType.Cube, "Stripe", t, V(0, 4.28f, 2.22f), V(6.6f, 0.14f, 0.08f), trim);
        Prim(PrimitiveType.Cube, "DoorFrame", t, V(0, 1.2f, 2.26f), V(1.6f, 2.45f, 0.1f), white);
        Prim(PrimitiveType.Cube, "Door", t, V(0, 1.12f, 2.2f), V(1.2f, 2.2f, 0.08f), door);
        Prim(PrimitiveType.Sphere, "DoorKnob", t, V(0.42f, 1.1f, 2.14f), V(0.1f, 0.1f, 0.06f), trim);
        foreach (float x in new[] { -2.2f, 2.2f })
        {
            Prim(PrimitiveType.Cube, "WindowFrame", t, V(x, 1.9f, 2.26f), V(1.5f, 1.5f, 0.1f), white);
            Prim(PrimitiveType.Cube, "Window", t, V(x, 1.9f, 2.2f), V(1.2f, 1.2f, 0.06f), glass, null, false);
            Prim(PrimitiveType.Cube, "Sill", t, V(x, 1.1f, 2.12f), V(1.6f, 0.1f, 0.28f), trim);
        }
        for (int i = 0; i < 4; i++)
            Prim(PrimitiveType.Cube, "Awning", t, V(-1.2f + 0.8f * i, 2.75f, 1.75f), V(0.8f, 0.07f, 1.2f), i % 2 == 0 ? awning : white, V(-18f, 0, 0));
        // the sign over the door, big lower-case letters (SHOP's ShopSign helper)
        Prim(PrimitiveType.Cube, "SignEdge", t, V(0, 3.6f, 2.18f), V(4.4f, 0.95f, 0.12f), trim);
        Prim(PrimitiveType.Cube, "SignPanel", t, V(0, 3.6f, 2.12f), V(4.2f, 0.8f, 0.1f), white);
        ShopSign.Text(t, s.Sign, V(0, 3.6f, 2.05f), new Vector2(3.8f, 0.62f), Ink);

        // on the roof: a big flask (science) or an open book (library)
        if (s.Subject == "science")
        {
            var flask = M("flask", "#9ff0e2", 0.7f, new Color(0.15f, 0.45f, 0.4f));
            Prim(PrimitiveType.Sphere, "RoofFlask", t, V(1.9f, 5.35f, 3.2f), V(1.2f, 1.1f, 1.2f), flask);
            Prim(PrimitiveType.Cylinder, "RoofFlaskNeck", t, V(1.9f, 6.05f, 3.2f), V(0.36f, 0.35f, 0.36f), flask);
            Prim(PrimitiveType.Cylinder, "RoofFlaskCap", t, V(1.9f, 6.42f, 3.2f), V(0.44f, 0.06f, 0.44f), trim);
        }
        else
        {
            var page = M("page", "#fffdf5", 0.2f);
            var cover = M("cover", "#c0504d", 0.2f);
            Prim(PrimitiveType.Cube, "RoofBookL", t, V(-0.55f, 5.25f, 3.2f), V(1.2f, 0.08f, 1.5f), page, V(0, 0, 18f));
            Prim(PrimitiveType.Cube, "RoofBookR", t, V(0.55f, 5.25f, 3.2f), V(1.2f, 0.08f, 1.5f), page, V(0, 0, -18f));
            Prim(PrimitiveType.Cube, "RoofBookCoverL", t, V(-0.57f, 5.19f, 3.2f), V(1.26f, 0.06f, 1.58f), cover, V(0, 0, 18f));
            Prim(PrimitiveType.Cube, "RoofBookCoverR", t, V(0.57f, 5.19f, 3.2f), V(1.26f, 0.06f, 1.58f), cover, V(0, 0, -18f));
        }

        // one big prop in the yard that says what the place is without reading: a telescope on its tripod, or a tall stack of books
        if (s.Subject == "science")
        {
            var metal = M("telescope", "#3c4a66", 0.5f);
            var brass = M("brass", "#e0b44c", 0.6f);
            foreach (float a in new[] { 0f, 120f, 240f })
                Prim(PrimitiveType.Cylinder, "TripodLeg", t, V(-2.75f + 0.35f * Mathf.Sin(a * Mathf.Deg2Rad), 0.6f, 0.75f + 0.35f * Mathf.Cos(a * Mathf.Deg2Rad)), V(0.07f, 0.65f, 0.07f), metal, V(18f * Mathf.Cos(a * Mathf.Deg2Rad), 0, -18f * Mathf.Sin(a * Mathf.Deg2Rad)));
            Prim(PrimitiveType.Cylinder, "TelescopeTube", t, V(-2.75f, 1.55f, 0.75f), V(0.32f, 0.85f, 0.32f), metal, V(-55f, 30f, 0));
            Prim(PrimitiveType.Cylinder, "TelescopeLens", t, V(-2.75f + 0.36f, 2.02f, 0.75f + 0.62f), V(0.4f, 0.05f, 0.4f), brass, V(-55f, 30f, 0));
        }
        else
        {
            string[] spines = { "#4f81bd", "#9bbb59", "#f2c14e", "#c0504d", "#8064a2", "#4bacc6" };
            for (int i = 0; i < spines.Length; i++)
                Prim(PrimitiveType.Cube, "BigBook", t, V(-2.7f + 0.04f * (i % 2), 0.17f + 0.32f * i, 0.8f), V(1.1f - 0.06f * i, 0.3f, 0.8f - 0.03f * i), M("bigbook_" + i, spines[i], 0.2f), V(0, 9f * (i % 3 - 1), 0));
        }

        // the front yard: a paved path to the door and two bushes
        Prim(PrimitiveType.Cube, "Path", t, V(0, 0.03f, 1.7f), V(1.8f, 0.04f, 1.3f), paving, null, false);
        Material bushMat = Kit("forest_kit");
        if (bushMat != null)
        {
            Fbx(Forest + "Bush_2_A_Color1.fbx", t, V(-2.0f, 0, 1.75f), 30f, 0.8f, bushMat, "Bush");
            Fbx(Forest + "Bush_1_A_Color1.fbx", t, V(2.7f, 0, 1.7f), 200f, 1.0f, bushMat, "Bush");
        }

        // the outdoor table: flasks, or a cart of books
        var wood = M("wood", "#c89b6d", 0.2f);
        Prim(PrimitiveType.Cube, "TableTop", t, V(-1.5f, 0.78f, 0.7f), V(1.3f, 0.08f, 0.7f), wood);
        foreach (float x in new[] { -2.05f, -0.95f })
            foreach (float z in new[] { 0.45f, 0.95f })
                Prim(PrimitiveType.Cube, "TableLeg", t, V(x, 0.38f, z), V(0.07f, 0.76f, 0.07f), wood);
        if (s.Subject == "science")
        {
            string[] tints = { "#7fd3ff", "#ff9fc4", "#b6f27a" };
            for (int i = 0; i < 3; i++)
            {
                var liquid = M("liquid_" + i, tints[i], 0.6f, C(tints[i]) * 0.35f);
                Prim(PrimitiveType.Sphere, "Flask", t, V(-1.95f + 0.42f * i, 0.93f, 0.7f), V(0.22f, 0.2f, 0.22f), liquid);
                Prim(PrimitiveType.Cylinder, "FlaskNeck", t, V(-1.95f + 0.42f * i, 1.07f, 0.7f), V(0.07f, 0.07f, 0.07f), glass);
            }
        }
        else
        {
            string[] covers = { "#c0504d", "#4f81bd", "#9bbb59", "#f2c14e", "#8064a2" };
            for (int i = 0; i < 5; i++)
                Prim(PrimitiveType.Cube, "Book", t, V(-2.0f + 0.24f * i, 0.97f, 0.7f), V(0.14f, 0.3f + 0.03f * (i % 3), 0.42f), M("book_" + i, covers[i], 0.2f), V(0, 0, i == 4 ? -12f : 0f));
        }

        // the keeper: a crew figure in their own colors, facing the street
        var keeperRoot = new GameObject("Keeper").transform;
        keeperRoot.SetParent(t, false);
        keeperRoot.localPosition = V(1.5f, 0, 0.55f);
        keeperRoot.localRotation = Quaternion.Euler(0, 180f, 0);
        var fig = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(WorldArtBuilder.CrewPrefabs[s.Prefab]), keeperRoot);
        fig.transform.localPosition = Vector3.zero;
        fig.transform.localRotation = Quaternion.identity;
        Redress(fig, s.KeeperLook, s.CoatHex, s.Subject);

        var k = root.AddComponent<SubjectKeeper>();
        k.subject = s.Subject;
        k.displayName = s.Keeper;
        k.figure = keeperRoot;
        k.animator = fig.GetComponentInChildren<Animator>();

        string path = Dir + "/SubjectFront_" + s.Subject + ".prefab";
        PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        Debug.Log("SubjectFrontBuilder: " + path);
    }

    /// <summary>The crowd look's top, legs and head on the crew model (as the hub's townspeople); the scientist's top is a white coat (a tinted copy).</summary>
    static void Redress(GameObject fig, string look, string coatHex, string subject)
    {
        var top = AssetDatabase.LoadAssetAtPath<Material>(WorldArtBuilder.MatDir + "/" + look + "_top.mat");
        var legs = AssetDatabase.LoadAssetAtPath<Material>(WorldArtBuilder.MatDir + "/" + look + "_legs.mat");
        var head = AssetDatabase.LoadAssetAtPath<Material>(WorldArtBuilder.MatDir + "/" + look + "_head.mat");
        if (top == null || legs == null || head == null) throw new System.Exception("missing crowd look " + look);
        if (coatHex != null)
        {
            string p = WorldArtBuilder.MatDir + "/subj_" + subject + "_coat.mat";
            var coat = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (coat == null) { coat = new Material(top); AssetDatabase.CreateAsset(coat, p); }
            else coat.CopyPropertiesFromMaterial(top);
            if (coat.HasProperty("_BaseColor")) coat.SetColor("_BaseColor", C(coatHex));
            EditorUtility.SetDirty(coat);
            top = coat;
        }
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
