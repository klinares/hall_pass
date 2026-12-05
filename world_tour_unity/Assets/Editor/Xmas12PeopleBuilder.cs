using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using WorldTour.World.Art12;
using WorldTour.World.Characters12;
using WorldTour.World.XmasPeople;

/// <summary>
/// 12X.1 polish (XMASPEOPLE): makes <c>Assets/World/Season/Christmas/People/Xmas12People.prefab</c>, which the Christmas builder instantiates under Xmas12Root.
/// It holds the winter-clothes component, five carol singers (the town's own bodies, each with a songbook; they stand at the <c>Xmas12Carolers</c> marker at run time) and the
/// spawner that swaps the art's peg skaters and sledders for townsperson bodies. Our own meshes (Unity's cube for the books and the sled) and plain Lit materials only.
/// Run: Unity -batchmode -executeMethod Xmas12PeopleBuilder.BuildAll (or the menu World Tour / Build Xmas12 People).
/// </summary>
public static class Xmas12PeopleBuilder
{
    public const string Dir = "Assets/World/Season/Christmas/People", PrefabPath = Dir + "/Xmas12People.prefab", MatDir = Dir + "/Materials";
    const string CharDir = "Assets/World/Art12/Characters/Prefabs";

    // who sings, where (relative to the marker: x across, z toward the street), in the gazebo's opening
    static readonly string[] Singers = { "Folk12_Kid", "Folk12_Dad", "Crew12_Mint", "Folk12_Grandma", "Folk12_Boy" };
    static readonly float[] SingerX = { -1.7f, -0.85f, 0f, 0.85f, 1.7f };

    [MenuItem("World Tour/Build Xmas12 People")]
    public static void BuildAll()
    {
        Directory.CreateDirectory(MatDir);
        Material cover = Plain("xp_book_cover", "#8c1d2b", 0.3f), pages = Plain("xp_book_pages", "#f4ead2", 0.15f);
        Material sled = Plain("xp_sled", "#d63a2f", 0.45f), iron = Plain("xp_sled_iron", "#2a2a2e", 0.5f, 0.6f);

        var root = new GameObject("Xmas12People");
        var winter = root.AddComponent<Xmas12Winter>();

        // ---- the carol singers
        var group = new GameObject("Carolers"); group.transform.SetParent(root.transform, false);
        for (int i = 0; i < Singers.Length; i++)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CharDir + "/" + Singers[i] + ".prefab");
            if (prefab == null) { Debug.LogWarning("WT_XMAS12_PEOPLE_BUILD missing prefab " + Singers[i]); continue; }
            var holder = new GameObject("Xmas12Caroler_" + (i + 1) + "_" + Singers[i]); holder.transform.SetParent(group.transform, false);
            var body = (GameObject)PrefabUtility.InstantiatePrefab(prefab, holder.transform);
            body.transform.localPosition = Vector3.zero; body.transform.localRotation = Quaternion.identity;
            float W = Prop12.Of((Body12)body.GetComponent<Char12Body>().rest.body).World, f = W / 1.68f;
            holder.AddComponent<Town12Pose>();
            var c = holder.AddComponent<Xmas12Caroler>();
            float x = SingerX[i];
            c.offset = new Vector3(x, 0.5f, -0.95f - 0.22f * Mathf.Abs(x));   // on the gazebo floor, the ends a step closer to the street
            c.yaw = 180f + 7f * x;
            c.swayDegrees = 3.5f + 0.6f * (i % 3); c.swayRate = 1.05f + 0.12f * i;
            Vector3 book = new Vector3(0f, 0.66f * W, 0.19f * W);
            c.gripL = book + new Vector3(-0.10f * f, -0.005f, 0f); c.gripR = book + new Vector3(0.10f * f, -0.005f, 0f);
            // the songbook: a red cover and cream pages, tilted a little toward the street
            var bk = new GameObject("Songbook"); bk.transform.SetParent(holder.transform, false);
            bk.transform.localPosition = book + new Vector3(0f, 0.02f * f, 0.025f * f); bk.transform.localRotation = Quaternion.Euler(22f, 0f, 0f);
            Cube(bk.transform, "Cover", cover, new Vector3(0f, 0f, 0.014f * f), new Vector3(0.235f * f, 0.17f * f, 0.012f * f));
            Cube(bk.transform, "Pages", pages, new Vector3(0f, 0f, -0.002f * f), new Vector3(0.215f * f, 0.155f * f, 0.024f * f));
            Cube(bk.transform, "Back", cover, new Vector3(0f, 0f, -0.018f * f), new Vector3(0.235f * f, 0.17f * f, 0.01f * f));
        }

        // ---- skaters and sledders replace the art's pegs (same loops)
        var park = root.AddComponent<Xmas12ParkFolk>();
        park.skaterPrefabs = Load("Folk12_Mom", "Folk12_Boy", "Crew12_Orange", "Folk12_Kid", "Folk12_Dad", "Folk12_Grandpa");
        park.sledderPrefabs = Load("Folk12_Kid", "Folk12_Boy", "Folk12_Kid");
        var st = new GameObject("SledTemplate"); st.transform.SetParent(root.transform, false);
        Cube(st.transform, "Deck", sled, new Vector3(0f, 0.09f, 0.05f), new Vector3(0.5f, 0.05f, 1.1f));
        Cube(st.transform, "RunnerL", iron, new Vector3(-0.2f, 0.035f, 0.07f), new Vector3(0.035f, 0.04f, 1.2f));
        Cube(st.transform, "RunnerR", iron, new Vector3(0.2f, 0.035f, 0.07f), new Vector3(0.035f, 0.04f, 1.2f));
        Cube(st.transform, "Rope", iron, new Vector3(0f, 0.16f, 0.5f), new Vector3(0.42f, 0.02f, 0.02f));
        st.SetActive(false);
        park.sledTemplate = st;

        var saved = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        Debug.Log("WT_XMAS12_PEOPLE_BUILD ok prefab=" + PrefabPath + " singers=" + Singers.Length + " saved=" + (saved != null));
    }

    static GameObject[] Load(params string[] names)
    {
        var l = new System.Collections.Generic.List<GameObject>();
        foreach (var n in names) { var g = AssetDatabase.LoadAssetAtPath<GameObject>(CharDir + "/" + n + ".prefab"); if (g != null) l.Add(g); }
        return l.ToArray();
    }

    static void Cube(Transform parent, string name, Material m, Vector3 pos, Vector3 size)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.DestroyImmediate(g.GetComponent<Collider>());
        g.name = name; g.transform.SetParent(parent, false); g.transform.localPosition = pos; g.transform.localScale = size;
        var r = g.GetComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.On; r.lightProbeUsage = LightProbeUsage.BlendProbes;
    }

    static Material Plain(string name, string hex, float smooth, float metal = 0f)
    {
        string path = MatDir + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
        m.SetFloat("_WorkflowMode", 1f);
        m.SetColor("_BaseColor", Slice12Kit.Hex(hex)); m.SetTexture("_BaseMap", null);
        m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", metal);
        m.SetFloat("_Surface", 0f); m.SetFloat("_ZWrite", 1f); m.SetFloat("_SrcBlend", (float)BlendMode.One); m.SetFloat("_DstBlend", (float)BlendMode.Zero);
        m.renderQueue = -1; m.SetOverrideTag("RenderType", "Opaque"); m.SetShaderPassEnabled("ShadowCaster", true);
        m.enableInstancing = true;
        EditorUtility.SetDirty(m);
        return m;
    }
}
