// Phase 12.3 (V12C): the arena in the new look, Assets/World/Scenes/Place_Arena12.unity: the final stop of the tour, so the biggest room. Made from a COPY of
// Place_Arena.unity, so the gameplay contract (spawn, crew spots, stage spot, crowd box, exit, the deck's HeightZone, the Spot0..5 beams, the Sweep0..7 moving
// heads, every blocker, the sparks, haze and confetti) is exactly the live place's. Everything visible and old-style is rebuilt: a glossy event floor with
// light lines, real stands (concrete tiers, seat rows, aisles with rails and lights, a hospitality gallery, a steel canopy with floodlights) with about a
// thousand fans, the stage with its LED screen wall, trusses, line arrays and rig, the front-of-house tower, merch, catering, cases and cables, and the
// entrance concourse with turnstiles and a marquee. Lighting is baked (the neon bounces off the floor and the stands) with a cool real-time moon.
//
//   Unity.exe -batchmode -projectPath world_tour_unity -buildTarget WebGL -executeMethod Arena12Builder.CreateAll      (build + one bake; needs a GPU)
//   Unity.exe -batchmode -projectPath world_tour_unity -buildTarget WebGL -executeMethod Arena12Builder.CreateNoBake
//   Unity.exe -batchmode -projectPath world_tour_unity -buildTarget WebGL -executeMethod Arena12Builder.Preview -previewOut <dir>
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using WorldTour.World;
using WorldTour.World.Art12;
using WorldTour.World.Places;
using static Slice12Kit;
using static V12C;

public static partial class Arena12Builder
{
    public const string Source = "Assets/World/Scenes/Place_Arena.unity";
    public const string ScenePath = "Assets/World/Scenes/Place_Arena12.unity";

    public static void CreateAll() { Run("Arena12Builder.CreateAll", () => { Build(true); if (Flag("-thenPreview")) Shots(); }); }
    public static void CreateNoBake() { Run("Arena12Builder.CreateNoBake", () => { Build(false); if (Flag("-thenPreview")) Shots(); }); }
    public static void Preview() { Run("Arena12Builder.Preview", Shots); }
    public static void BuildBaked() { Build(true); }

    // ---------- materials ----------

    static Material mFloorB, gLine, mConcrete, mConcreteDark, mFloor, mSeat, mSeatBack, mRubber, mScreenBase, mPanelDark;
    static Material gPink, gCyan, gWhite, gGold, gLilac, gScreen, gWarm, gLed, gRed;
    static Material[] clothes, skins, hairs;

    static void Mats()
    {
        SharedMaterials();
        mConcrete = P("ar_concrete", "ashlar", "#6a70a0", 3.2f, 1f, 0.45f);
        mConcreteDark = P("ar_concrete_dark", "ashlar", "#3c4170", 3.2f, 1f, 0.45f);
        mFloor = Use(Pbr("v12c_ar_floor", "ashlar", Hex("#5560b0"), 3.0f, 0.35f, 1.0f, "asphalt_wet_mask"));
        mFloorB = Use(Pbr("v12c_ar_floor_b", "ashlar", Hex("#3c4796"), 3.0f, 0.35f, 1.0f, "asphalt_wet_mask"));
        gLine = Glow("ar_line", "#6a74c8", new Color(0.14f, 0.16f, 0.42f));   // VEN12D: the grid is toned down (dimmer, thinner lines)
        mSeat = C("ar_seat", "#2d3a8c", 0.55f); mSeatBack = C("ar_seat_back", "#1f2766", 0.55f);
        mRubber = C("ar_rubber", "#14163a", 0.35f);
        mPanelDark = C("ar_panel", "#0e0f24", 0.6f);
        gPink = Glow("ar_pink", "#ff5fa8", new Color(3.2f, 0.6f, 1.6f)); gCyan = Glow("ar_cyan", "#4ae0ff", new Color(0.5f, 2.6f, 3.4f));
        gWhite = Glow("ar_white", "#ffffff", new Color(3f, 3f, 3.4f)); gGold = Glow("ar_gold", "#ffd36a", new Color(3.2f, 2.1f, 0.5f));
        gLilac = Glow("ar_lilac", "#a8a9fc", new Color(1.6f, 1.6f, 3.6f)); gScreen = Glow("ar_screen", "#1b1650", new Color(0.25f, 0.2f, 0.9f));
        gWarm = Glow("ar_warm", "#ffd9a0", new Color(2.2f, 1.4f, 0.65f)); gLed = Glow("ar_led", "#2a2a80", new Color(0.5f, 0.45f, 1.7f));
        gRed = Glow("ar_red", "#ff4a5a", new Color(3f, 0.4f, 0.5f));
        string[] ch = { "#ff5fa8", "#4ae0ff", "#ffffff", "#ffd23a", "#a8a9fc", "#ff9a3c", "#7fe3b0", "#e0e0ff" };
        clothes = ch.Select((h, i) => C("ar_fan_c" + i, h, 0.2f)).ToArray();
        skins = new[] { "#f2c6a0", "#d89c74", "#a8704c", "#6e4630", "#f6d7c0" }.Select((h, i) => C("ar_fan_s" + i, h, 0.3f)).ToArray();
        hairs = new[] { "#1b1612", "#3a2a1c", "#7a5a30", "#c8a050" }.Select((h, i) => C("ar_fan_h" + i, h, 0.35f)).ToArray();
    }

    // ---------- the build ----------

    static Transform s_Blocks;
    static readonly List<(Vector3 p, float r)> s_Keep = new List<(Vector3, float)>();

    static bool Ok(Vector3 p, float r)
    {
        foreach (var k in s_Keep) if (new Vector2(k.p.x - p.x, k.p.z - p.z).magnitude < k.r + r) return false;
        return Free(p, r);
    }
    static void Blk(float x, float z, float r) { PlaceBKit.Block(s_Blocks, x, z, r); }

    static void Build(bool bake)
    {
        Begin("ar", 47);
        Mats();
        s_Keep.Clear();
        foreach (var k in new[] { (V(0, 0, -10.5f), 2.6f), (V(-5.0f, 0, -5.8f), 1.9f), (V(8.8f, 0, 1.4f), 1.9f), (V(-9.6f, 0, 5.4f), 1.9f), (V(0, 0, 10.5f), 2.4f), (V(11.5f, 0, -10.5f), 2.6f),
                                  (V(-5.5f, 0, -10.5f), 2.4f), (V(6.9f, 0, 7.7f), 1.3f), (V(8.1f, 0, -1.1f), 1.3f), (V(0, 0, 4.8f), 7f) }) s_Keep.Add(k);

        var scene = OpenCopy(Source, ScenePath);
        var world = FindRoot("World");
        if (world == null) throw new Exception("Place_Arena has no World group");
        var live = world.Find("Blockers");
        if (live == null) throw new Exception("Place_Arena has no Blockers");
        KeepGameplay(world);
        foreach (string n in new[] { "Floor", "Stands", "Stage", "Rig", "Props", "Stars" })
        {
            var c = world.Find(n);
            if (c != null) UnityEngine.Object.DestroyImmediate(c.gameObject);
        }
        var exit = FindRoot("ExitSpot");
        if (exit != null) Kill(exit, c => false);

        SceneRoot = Node("World12");
        s_Blocks = Node("Blockers12", SceneRoot);
        Seg = 1;
        var gp = new Group("props", Node("Props12", SceneRoot), true, 0.6f);
        Floor(SceneRoot);
        Stands(SceneRoot);
        Stage(SceneRoot);
        Rig(SceneRoot);
        Props(SceneRoot, gp);
        FloorLife(SceneRoot, gp);
        Entrance(SceneRoot, gp);
        gp.Flush();
        PeopleBuild(SceneRoot);
        SeparateFlat(SceneRoot);
        WideCastersOff();
        var rig = Lighting();
        FadeSetup(scene);
        SaveScene(scene, ScenePath);
        if (bake) { Bake("Arena12", 3f); SaveScene(scene, ScenePath); }
        FinishMeshes();
        Debug.Log("WT_ARENA12_BUILD verts=" + Verts + " renderers=" + Renderers + " materials=" + Sets.Count + " baked=" + bake);
    }

    // the gameplay objects that live inside the groups being removed: the deck's HeightZone, Spot0..5 and Sweep0..7 (with their Beam children and motion)
    static Transform s_Keep12;
    static void KeepGameplay(Transform world)
    {
        s_Keep12 = Node("RigGameplay", world);
        int moved = 0;
        foreach (string gn in new[] { "Stage", "Rig" })
        {
            var grp = world.Find(gn);
            if (grp == null) continue;
            var move = new List<Transform>();
            foreach (Transform c in grp)
                if (c.name == "HeightZone" || c.name.StartsWith("Spot") || c.name.StartsWith("Sweep")) move.Add(c);
            foreach (var c in move)
            {
                c.SetParent(s_Keep12, true); moved++;
                if (c.name != "HeightZone")
                {
                    var dead = new List<GameObject>();
                    foreach (Transform k in c) if (k.name != "Beam") dead.Add(k.gameObject);
                    foreach (var d in dead) UnityEngine.Object.DestroyImmediate(d);
                }
            }
        }
        Debug.Log("WT_ARENA12 kept gameplay objects: " + moved);
    }

    // ---------- floor ----------

    static void Floor(Transform t)
    {
        var g = new Group("floor", t, true, 0.5f) { shadows = false };
        // a glossy event floor over the whole bowl floor and the concourse; light lines every 3 m make the grid; darker apron round the edge
        g[mFloor].Box(V(0, -0.05f, 4f), V(30f, 0.1f, 50f), 0f, 0, 0);
        g[mRubber].Box(V(0, -0.07f, 8f), V(36f, 0.1f, 62f), 0f, 0, 0);
        for (int ix = 0; ix < 8; ix++)
            for (int iz = 0; iz < 10; iz++)
                if ((ix + iz) % 2 == 0) g[mFloorB].Box(V(-10.5f + ix * 3f, 0.004f, -12f + iz * 3f + 1.5f), V(2.94f, 0.008f, 2.94f), 0.01f, 0, 1);
        for (float x = -12f; x <= 12.01f; x += 3f) g[gLine].Box(V(x, 0.008f, 4f), V(0.028f, 0.012f, 30f), 0f, 0, 0);
        for (float z = -12f; z <= 18f; z += 3f) g[gLine].Box(V(0, 0.009f, z), V(24f, 0.012f, 0.028f), 0f, 0, 0);
        // runway lights up the middle, chevrons between them
        for (float z = -13f; z < 1.6f; z += 0.9f) { g[gCyan].Box(V(-2.1f, 0.03f, z), V(0.16f, 0.06f, 0.5f), 0.02f, 0, 1); g[gCyan].Box(V(2.1f, 0.03f, z), V(0.16f, 0.06f, 0.5f), 0.02f, 0, 1); }
        for (float z = -12f; z < 0f; z += 2.4f)
        {
            g[gPink].Box(V(-0.35f, 0.025f, z), V(0.9f, 0.04f, 0.18f), 0.015f, 0, 1, Quaternion.Euler(0, 35, 0));
            g[gPink].Box(V(0.35f, 0.025f, z), V(0.9f, 0.04f, 0.18f), 0.015f, 0, 1, Quaternion.Euler(0, -35, 0));
        }
        // the big ring under the stage front with a star inlay
        g[mRubber].Lathe(V(0, 0.02f, 4.8f), Disc(5.2f, 0f), 56);
        g[gLilac].Lathe(V(0, 0.022f, 4.8f), new[] { V2(5.5f, 0), V2(5.2f, 0) }, 56);
        g[gPink].Lathe(V(0, 0.023f, 4.8f), new[] { V2(4.8f, 0), V2(4.7f, 0) }, 56);
        // painted rings, spike marks, cable-free zones are in Props
        g.Flush();
        var star = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/World/Prefabs/Meshes/MarkerStar.asset");
        if (star != null)
        {
            var go = new GameObject("FloorStar12"); go.transform.SetParent(t, false);
            go.transform.position = V(0, 0.05f, 4.8f); go.transform.rotation = Quaternion.Euler(90f, 0, 0); go.transform.localScale = V(6.6f, 6.6f, 0.02f);
            go.AddComponent<MeshFilter>().sharedMesh = star;
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = gLed; r.shadowCastingMode = ShadowCastingMode.Off;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.ContributeGI | StaticEditorFlags.ReflectionProbeStatic);
        }
    }

    // ---------- the stands ----------

    const int Tiers = 7;
    const float X0 = 15f, TierD = 2.2f, Rise = 1.1f, Z0 = -14f, Z1 = 24f;

    static void Stands(Transform t)
    {
        var st = new Group("stands", t, true, 0.5f) { shadows = true };
        var glow = new Group("standsglow", t, true, 0.4f) { shadows = false };
        var fansG = new Group("fans", t, false) { shadows = false };
        var phones = new Group("phones", t, false) { shadows = false };
        float cz = (Z0 + Z1) / 2f, len = Z1 - Z0;
        foreach (float s in new[] { -1f, 1f })
        {
            for (int i = 0; i < Tiers; i++)
            {
                float h = Rise * (i + 1), x = s * (X0 + i * TierD + TierD / 2f);
                st[i % 2 == 0 ? mConcrete : mConcreteDark].Box(V(x, h / 2f, cz), V(TierD, h, len), 0.06f, 0, 1);
                // the lit lip on the stage-side edge, a seat bench and its back, dividers every 0.62 m
                glow[i % 2 == 0 ? gPink : gCyan].Box(V(s * (X0 + i * TierD) - s * 0.03f, h - 0.05f, cz), V(0.08f, 0.1f, len - 0.5f), 0.02f, 0, 1);
                float sx = s * (X0 + i * TierD + 0.95f);
                st[mSeat].Box(V(sx, h + 0.4f, cz), V(0.5f, 0.08f, len - 0.4f), 0.03f, 0, 1);
                st[mSeatBack].Box(V(sx + s * 0.28f, h + 0.7f, cz), V(0.08f, 0.5f, len - 0.4f), 0.03f, 0, 1);
                for (float z = Z0 + 0.5f; z < Z1 - 0.3f; z += 0.62f) st[mSeatBack].Box(V(sx, h + 0.22f, z), V(0.46f, 0.38f, 0.035f), 0f, 0, 0);
            }
            // the back wall of the bowl, a hospitality gallery of lit windows and an LED ribbon under it
            float wx = s * (X0 + Tiers * TierD + 0.5f);
            st[mConcreteDark].Box(V(wx, 9.5f, 5f), V(1f, 19f, len + 6f), 0.05f, 0, 1);
            float inner = wx - s * 0.52f;
            glow[gPink].Box(V(inner, 9.3f, 5f), V(0.06f, 0.5f, len + 4f), 0.02f, 0, 1);
            glow[gCyan].Box(V(inner, 8.6f, 5f), V(0.06f, 0.14f, len + 4f), 0.02f, 0, 1);
            for (float z = Z0 - 1f; z < Z1 + 2f; z += 3.6f)
            {
                st[cBlack].Box(V(inner, 12.0f, z), V(0.2f, 2.0f, 3.1f), 0.04f, 0, 1);
                glow[gWarm].Box(V(inner - s * 0.01f, 12.0f, z), V(0.05f, 1.6f, 2.8f), 0.02f, 0, 1);
                st[cBlack].Box(V(inner, 12.0f, z), V(0.22f, 1.7f, 0.05f), 0f, 0, 0);
            }
            // the canopy over the upper tiers: a dark plate, steel ribs and rows of floodlights
            for (float z = Z0; z < Z1 + 1f; z += 4f) TrussRib(st, V(wx - s * 0.4f, 14.2f, z), V(s * 23.5f, 12.2f, z));
            st[mPanelDark].Box(V(s * 27.4f, 13.2f, 5f), V(8.8f, 0.2f, len + 6f), 0.04f, 0, 1, Quaternion.Euler(0, 0, s * -13f));
            for (float z = Z0; z < Z1 + 1f; z += 2f) glow[gWhite].Ball(V(s * 24.6f, 12.1f, z), V(0.45f, 0.18f, 0.45f), 6);
            // an aisle every 12 m: step lights, rails
            foreach (float az in new[] { -2f, 10f, 22f }) Aisle(st, glow, s, az);
        }
        // fans: two rows a tier, packed along z, a few with phones lit
        var rng = new System.Random(77);
        int figs = 0;
        foreach (float s in new[] { -1f, 1f })
            for (int i = 0; i < Tiers; i++)
            {
                float h = Rise * (i + 1);
                for (int row = 0; row < 2; row++)
                {
                    float x = s * (X0 + i * TierD + 0.55f + row * 0.95f);
                    for (float z = Z0 + 0.6f + row * 0.36f; z < Z1 - 0.5f; z += 0.78f)
                    {
                        if (rng.NextDouble() < 0.06) continue;
                        if (Mathf.Abs(z - (-2f)) < 0.9f || Mathf.Abs(z - 10f) < 0.9f || Mathf.Abs(z - 22f) < 0.9f) continue;
                        Fan(fansG, phones, rng, V(x + (float)(rng.NextDouble() - 0.5) * 0.12f, h, z + (float)(rng.NextDouble() - 0.5) * 0.15f), s > 0 ? -90f : 90f, row == 0 ? 1f : 1.03f);
                        figs++;
                    }
                }
            }
        // the north end behind the screens: stepped tiers, a haze of phone lights
        for (int i = 0; i < 6; i++)
        {
            float h = 2.2f + i * 1.4f;
            st[i % 2 == 0 ? mConcreteDark : mConcrete].Box(V(0, h / 2f, 22.5f + i * 2.3f), V(66f, h, 2.3f), 0.05f, 0, 1);
        }
        for (int k = 0; k < 180; k++) phones[gWhite].Ball(V((float)(rng.NextDouble() - 0.5) * 58f, 3.2f + (float)rng.NextDouble() * 7f, 24f + (float)rng.NextDouble() * 11f), V(0.16f, 0.2f, 0.16f), 4);
        st.Flush(); glow.Flush(); fansG.Flush(); phones.Flush();
        Debug.Log("WT_ARENA12 fans=" + figs);
    }

    static void TrussRib(Group g, Vector3 a, Vector3 b)
    {
        Rod(g[mSteel], a, b, 0.12f); Rod(g[mSteel], a + V(0, -0.5f, 0), b + V(0, -0.5f, 0), 0.08f);
        int n = 4;
        for (int i = 0; i < n; i++) Rod(g[mSteel], Vector3.Lerp(a, b, i / (float)n) + V(0, -0.5f, 0), Vector3.Lerp(a, b, (i + 0.5f) / n), 0.05f);
    }

    static void Aisle(Group st, Group glow, float s, float z)
    {
        for (int i = 0; i < Tiers; i++)
        {
            float h = Rise * (i + 1), x = s * (X0 + i * TierD + 1.1f);
            glow[gCyan].Box(V(s * (X0 + i * TierD) - s * 0.04f, h + 0.01f, z), V(0.1f, 0.03f, 1.5f), 0.01f, 0, 1);
            st[mSteel].Box(V(x, h + 0.55f, z - 0.82f), V(0.04f, 0.04f, 0.04f), 0f, 0, 0);
        }
        for (int e = 0; e < 2; e++)
        {
            float zz = z + (e == 0 ? -0.82f : 0.82f);
            Rod(st[mSteel], V(s * (X0 + 0.2f), Rise + 1.0f, zz), V(s * (X0 + Tiers * TierD - 0.2f), Rise * Tiers + 1.0f, zz), 0.06f);
        }
    }

    /// <summary>A fan: legs, torso, head, hair and two arms (a third of them cheering with their hands up); about 160 vertices.</summary>
    static void Fan(Group fg, Group phones, System.Random rng, Vector3 p, float yaw, float scale)
    {
        float s = scale * (0.92f + (float)rng.NextDouble() * 0.2f);
        var q = Quaternion.Euler(0, yaw, 0);
        Material cl = clothes[rng.Next(clothes.Length)], sk = skins[rng.Next(skins.Length)], hr = hairs[rng.Next(hairs.Length)];
        fg[cNavy()].Lathe(Matrix4x4.TRS(p, q, Vector3.one * s), new[] { V2(0.13f, 0.78f), V2(0.15f, 0.4f), V2(0.11f, 0f) }, 6);
        fg[cl].Lathe(Matrix4x4.TRS(p + V(0, 0.72f * s, 0), q, Vector3.one * s), new[] { V2(0.0f, 0f), V2(0.17f, 0.02f), V2(0.19f, 0.28f), V2(0.14f, 0.5f), V2(0.08f, 0.56f), V2(0, 0.58f) }, 7);
        Vector3 head = p + q * V(0, 1.42f * s, 0);
        fg[sk].Ball(head, V(0.2f, 0.24f, 0.22f) * s, 6);
        fg[hr].Ball(head + V(0, 0.04f * s, 0.0f) + q * V(0, 0, 0.02f * s), V(0.23f, 0.22f, 0.24f) * s, 6);
        bool up = rng.NextDouble() < 0.4;
        foreach (float side in new[] { -1f, 1f })
        {
            Vector3 sh = p + q * V(side * 0.2f * s, 1.25f * s, 0);
            Vector3 dir = up ? q * V(side * 0.25f, 1f, 0.1f).normalized : q * V(side * 0.12f, -1f, 0.15f).normalized;
            fg[cl].Lathe(Matrix4x4.TRS(sh, Quaternion.FromToRotation(Vector3.up, dir), Vector3.one * s), new[] { V2(0.05f, 0f), V2(0.045f, 0.5f) }, 5);
            if (up) fg[sk].Ball(sh + dir * 0.55f * s, Vector3.one * 0.1f * s, 4);
        }
        if (rng.NextDouble() < 0.15) phones[rng.Next(2) == 0 ? gWhite : gGold].Ball(p + q * V(-0.1f, 1.7f * s, 0.14f), V(0.1f, 0.14f, 0.05f), 4);
    }

    static Material s_Navy;
    static Material cNavy() { if (s_Navy == null) s_Navy = C("ar_jeans", "#252d5a", 0.3f); return s_Navy; }

    // ---------- lighting ----------

    static Rig Lighting()
    {
        var spec = new LightSpec
        {
            sky = E("t12_sky_night"),
            sunColor = new Color(0.62f, 0.7f, 1f), sunIntensity = 0.9f, sunEuler = new Vector3(40f, -25f, 0f), shadowStrength = 0.7f,
            ambient = 1.1f, fog = new Color(0.10f, 0.07f, 0.24f), fogStart = 28f, fogEnd = 150f,
            probeBounds = new Bounds(V(0, 0, 8f), V(64f, 0, 50f)), probeStep = 5f, probeHeights = new[] { 0.9f, 3.5f, 8f },
            reflectPos = V(0, 4f, 6f), reflectSize = V(70f, 30f, 60f),
            profile = ArenaProfile,
            shadowDistance = 36f,
        };
        spec.points.Add((V(-9f, 4.5f, 7f), new Color(1f, 0.35f, 0.7f), 40f, 20f));
        spec.points.Add((V(9f, 4.5f, 7f), new Color(0.3f, 0.85f, 1f), 40f, 20f));
        spec.points.Add((V(0f, 6f, 11f), new Color(1f, 0.8f, 0.4f), 30f, 16f));
        spec.points.Add((V(0f, 5f, -4f), new Color(0.65f, 0.65f, 1f), 24f, 16f));
        spec.points.Add((V(-19f, 6f, 2f), new Color(1f, 0.4f, 0.75f), 24f, 16f));
        spec.points.Add((V(19f, 6f, 2f), new Color(0.3f, 0.85f, 1f), 24f, 16f));
        spec.points.Add((V(-19f, 6f, 16f), new Color(0.3f, 0.85f, 1f), 24f, 16f));
        spec.points.Add((V(19f, 6f, 16f), new Color(1f, 0.4f, 0.75f), 24f, 16f));
        spec.points.Add((V(0f, 4f, -18f), new Color(1f, 0.8f, 0.55f), 40f, 16f));
        spec.points.Add((V(-6f, 3f, -2f), new Color(1f, 0.45f, 0.8f), 25f, 12f));
        spec.points.Add((V(6f, 3f, -2f), new Color(0.4f, 0.85f, 1f), 25f, 12f));
        return MakeLighting(spec);
    }

    static VolumeProfile ArenaProfile()
    {
        string path = SetOut + "/Venue12_Arena.asset";
        AssetDatabase.DeleteAsset(path);
        var p = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(p, path);
        var tone = p.Add<Tonemapping>(); tone.mode.Override(TonemappingMode.ACES);
        var bloom = p.Add<Bloom>();
        bloom.threshold.Override(0.85f); bloom.intensity.Override(1.0f); bloom.scatter.Override(0.75f); bloom.tint.Override(new Color(0.95f, 0.88f, 1f)); bloom.highQualityFiltering.Override(false);
        var grade = p.Add<ColorAdjustments>();
        grade.postExposure.Override(0.45f); grade.contrast.Override(14f); grade.saturation.Override(14f);
        var wb = p.Add<WhiteBalance>(); wb.temperature.Override(-8f); wb.tint.Override(8f);
        var smh = p.Add<ShadowsMidtonesHighlights>();
        smh.shadows.Override(new Vector4(0.82f, 0.84f, 1.22f, 0f)); smh.highlights.Override(new Vector4(1.05f, 0.98f, 1.1f, 0f));
        var vig = p.Add<Vignette>(); vig.intensity.Override(0.3f); vig.smoothness.Override(0.5f);
        foreach (var c in p.components) AssetDatabase.AddObjectToAsset(c, p);
        EditorUtility.SetDirty(p);
        return p;
    }

    static void FadeSetup(Scene scene)
    {
        var follow = UnityEngine.Object.FindFirstObjectByType<FollowCamera>();
        if (follow == null) { Debug.LogWarning("no FollowCamera"); return; }
        var bank = MakeFadeBank(scene, follow, "arena", out int fadeable);
        follow.fadeOnly = new[] { "Fade12_" };
        follow.fadeMaxWidth = 15f; follow.fadeMaxHeight = 20f;
        follow.fadeWhenUnder = true;
        follow.fadeOccluders = fadeable > 0;
        follow.fadeBank = bank;
        if (fadeable > 0) { int g = EmissionGuard.Run(); Debug.Log("WT_ARENA12 emission_guard_fixed=" + g); }
        EditorUtility.SetDirty(follow);
    }

    // ---------- editor stills ----------

    static readonly (string name, Vector3 player, float fov, Vector3? pos, Vector3 euler)[] Poses =
    {
        ("spawn", V(0, 0, -10.5f), 44f, null, V(0, 0, 0)),
        ("mid", V(0, 0, -2f), 44f, null, V(0, 0, 0)),
        ("crowd", V(-3f, 0, 3f), 44f, null, V(0, 0, 0)),
        ("merch", V(7f, 0, -6f), 44f, null, V(0, 0, 0)),
        ("south", V(0, 0, -13f), 44f, null, V(0, 0, 0)),
        ("aerial", V(0, 0, 0), 55f, V(-30f, 30f, -30f), V(32f, 40f, 0f)),
        ("wide", V(0, 0, 0), 62f, V(0f, 9f, -26f), V(12f, 0f, 0f)),
    };

    static void Shots()
    {
        string outDir = Arg("-previewOut") ?? "Temp/arena12";
        Directory.CreateDirectory(outDir);
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var cam = Camera.main;
        var follow = cam.GetComponent<FollowCamera>();
        int w = int.Parse(Arg("-previewW") ?? "1280"), h = w * 9 / 16;
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 2 };
        string only = Arg("-previewShots");
        foreach (var p in Poses)
        {
            if (only != null && !only.Split(',').Any(n => p.name.StartsWith(n))) continue;
            if (p.pos.HasValue) { cam.transform.position = p.pos.Value; cam.transform.rotation = Quaternion.Euler(p.euler); }
            else { cam.transform.position = p.player + follow.offset; cam.transform.rotation = follow.FollowRotation; }
            cam.fieldOfView = p.fov; cam.targetTexture = rt; cam.Render();
            RenderTexture.active = rt;
            var t = new Texture2D(w, h, TextureFormat.RGB24, false);
            t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply();
            File.WriteAllBytes(Path.Combine(outDir, "ar12_editor_" + p.name + ".png"), t.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(t);
            RenderTexture.active = null; cam.targetTexture = null;
        }
    }
}
