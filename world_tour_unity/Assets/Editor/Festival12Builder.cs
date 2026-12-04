// Phase 12.3 (V12C): the summer festival in the new look, Assets/World/Scenes/Place_Festival12.unity. Made from a COPY of Place_Festival.unity, so the gameplay
// contract (spawn, crew spots, stage spot, crowd box, exit, the stage's HeightZone and Spot0..5 beams, every blocker, the back crowd of fans) is exactly the
// live place's; the live scene, the live builder, live materials and profiles are never written. Everything visible and old-style is replaced: the ground,
// the welcome arch, the stalls and tents, the food trucks, the stage and its truss, the fairy lights and bunting, hay and blankets, the trees, the big top,
// the ferris wheel, the hills; then a village, a church, fences, hedges and more trees close the edges of the field.
//
//   Unity.exe -batchmode -projectPath world_tour_unity -buildTarget WebGL -executeMethod Festival12Builder.CreateAll      (build + one bake; needs a GPU)
//   Unity.exe -batchmode -projectPath world_tour_unity -buildTarget WebGL -executeMethod Festival12Builder.CreateNoBake
//   Unity.exe -batchmode -projectPath world_tour_unity -buildTarget WebGL -executeMethod Festival12Builder.Preview -previewOut <dir>   (editor stills)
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

public static partial class Festival12Builder
{
    public const string Source = "Assets/World/Scenes/Place_Festival.unity";
    public const string ScenePath = "Assets/World/Scenes/Place_Festival12.unity";

    public static void CreateAll() { Run("Festival12Builder.CreateAll", () => { Build(true); if (Flag("-thenPreview")) Shots(); }); }
    public static void CreateNoBake() { Run("Festival12Builder.CreateNoBake", () => { Build(false); if (Flag("-thenPreview")) Shots(); }); }
    public static void Preview() { Run("Festival12Builder.Preview", Shots); }
    public static void BuildBaked() { Build(true); }

    // ---------- materials ----------

    static Material mBoards, mDeck, mWoodWarm, mHay, mHayEnd, mStageFabric, mGlowBulb, mGlowSun, mGlowRay, mLemon;
    static Material pCoral, pTeal, pCream, pYellow, pPink, pLilac, pOrange, pNavy;
    static Material kCoral, kTeal, kYellow, kPink, kLilac, kOrange, kCream, kRed, kMint;
    static Material aRedWhite, aMintWhite, aTealWhite, aYellowWhite, aBlueWhite, aPeachWhite, aRed, aTeal;
    static Material wallCream, wallPeach, wallMint, wallYellow, wallBlue, wallLilac, wallPink, brickRed, brickTan, hillGrass, hillGrass2, hillRoofA, hillRoofB, hillRoofC, hillWall;
    static Material[] bunting;

    static void Mats()
    {
        SharedMaterials();
        mBoards = P("fe_boards", "wood", "#dca36a", 1.6f, 1f, 0.5f);
        mDeck = P("fe_deck", "wood", "#c8905f", 1.5f, 1f, 0.55f);
        mWoodWarm = P("fe_wood_warm", "wood", "#c4926a", 1.5f, 1f, 0.5f);
        mHay = P("fe_hay", "sand", "#e8c25a", 1.0f, 1.2f, 0.3f);
        mHayEnd = P("fe_hay_end", "sand", "#f2d888", 1.0f, 1.0f, 0.3f);
        mStageFabric = P("fe_stage_fabric", "linen", "#1f7a85", 1.2f, 0.9f, 0.6f);
        mLemon = C("fe_lemon", "#ffe14a", 0.5f);
        mGlowBulb = Glow("fe_bulb", "#fff0c8", new Color(3.0f, 2.0f, 0.85f), 0.5f);
        mGlowSun = Glow("fe_sun", "#ffd23a", new Color(2.4f, 1.6f, 0.4f), 0.3f);
        mGlowRay = Glow("fe_ray", "#ffe9a0", new Color(1.8f, 1.35f, 0.55f), 0.3f);
        pCoral = C("fe_paint_coral", "#ff6f61", 0.55f); pTeal = C("fe_paint_teal", "#2fc4b2", 0.55f); pCream = C("fe_paint_cream", "#fff3dc", 0.5f);
        pYellow = C("fe_paint_yellow", "#ffd23a", 0.5f); pPink = C("fe_paint_pink", "#ff8fb8", 0.5f); pLilac = C("fe_paint_lilac", "#a8a9fc", 0.5f);
        pOrange = C("fe_paint_orange", "#ff9a3c", 0.5f); pNavy = C("fe_paint_navy", "#2c3c6c", 0.5f);
        // canvas colours (flags, blankets, cloth)
        kCoral = P("fe_cloth_coral", "linen", "#ff6f61", 1f, 0.8f, 0.8f); kTeal = P("fe_cloth_teal", "linen", "#2fc4b2", 1f, 0.8f, 0.8f);
        kYellow = P("fe_cloth_yellow", "linen", "#ffd23a", 1f, 0.8f, 0.8f); kPink = P("fe_cloth_pink", "linen", "#ff8fb8", 1f, 0.8f, 0.8f);
        kLilac = P("fe_cloth_lilac", "linen", "#a8a9fc", 1f, 0.8f, 0.8f); kOrange = P("fe_cloth_orange", "linen", "#ff9a3c", 1f, 0.8f, 0.8f);
        kCream = P("fe_cloth_cream", "linen", "#fff3dc", 1f, 0.8f, 0.8f); kRed = P("fe_cloth_red", "linen", "#d8343a", 1f, 0.8f, 0.8f); kMint = P("fe_cloth_mint", "linen", "#8fdcbc", 1f, 0.8f, 0.8f);
        bunting = new[] { kCoral, kYellow, kTeal, kLilac, kOrange, kPink };
        aRedWhite = E("t12_awn_redwhite"); aMintWhite = E("t12_awn_mintwhite"); aTealWhite = E("t12_awn_tealwhite"); aYellowWhite = E("t12_awn_yellowwhite");
        aBlueWhite = E("t12_awn_bluewhite"); aPeachWhite = E("t12_awn_peachwhite"); aRed = E("t12_awn_red"); aTeal = E("t12_awn_teal");
        wallCream = E("t12_plaster_pale"); wallPeach = E("t12_plaster_peach"); wallMint = E("t12_plaster_mint"); wallYellow = E("t12_plaster_yellow");
        wallBlue = E("t12_plaster_blue"); wallLilac = E("t12_plaster_lilac"); wallPink = E("t12_siding_pink"); brickRed = E("t12_brick_red"); brickTan = E("t12_brick_tan");
        hillGrass = E("t12_grass_hill"); hillGrass2 = E("t12_field_a");
        // VEN12D (brighter places): the festival's own light grass, path and sawdust (the town's shared t12_ ground stays as it is)
        mGrass = FeTint("t12_grass", "fe_grass", new Color(0.80f, 0.93f, 0.44f));
        mGrassStripe = FeTint("t12_grass_stripe", "fe_grass_stripe", new Color(0.88f, 1.0f, 0.52f));
        mPath = FeTint("t12_path", "fe_path", new Color(0.95f, 0.8f, 0.58f));
        mDirt = FeTint("t12_dirt", "fe_dirt", new Color(0.95f, 0.76f, 0.5f));
        hillRoofA = E("t12_hill_roof_red"); hillRoofB = E("t12_hill_roof_slate"); hillRoofC = E("t12_hill_roof_tan"); hillWall = E("t12_hill_wall_cream");
    }

    /// <summary>A festival-only copy of a shared ground material with a new base colour (made once, re-tinted on every build).</summary>
    static Material FeTint(string src, string name, Color c)
    {
        string path = MatDir + "/v12c_" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { AssetDatabase.CopyAsset(MatDir + "/" + src + ".mat", path); m = AssetDatabase.LoadAssetAtPath<Material>(path); }
        m.SetColor("_BaseColor", c);
        EditorUtility.SetDirty(m);
        return Use(m);
    }

    // ---------- the build ----------

    static Transform s_Blocks, s_Props;
    static readonly List<(Vector3 p, float r)> s_Keep = new List<(Vector3, float)>();   // gameplay spots that stay clear
    static readonly List<(Vector3 a, Vector3 b, float w)> s_Paths = new List<(Vector3, Vector3, float)>();
    static readonly List<(Vector3 c, Vector2 half)> s_Surfaces = new List<(Vector3, Vector2)>();   // designed ground that is not grass (paved or planked areas)

    static void Build(bool bake)
    {
        Begin("fe", 31);
        Mats();
        s_Keep.Clear(); s_Paths.Clear(); s_Surfaces.Clear();
        foreach (var k in new[] { (V(0, 0, -10f), 2.6f), (V(-4.6f, 0, -6.2f), 1.9f), (V(7.4f, 0, -5.4f), 1.9f), (V(1.8f, 0, 6.6f), 1.9f), (V(-8.6f, 0, 9.6f), 2.2f), (V(11.5f, 0, -10.5f), 2.6f),
                                  (V(3.0f, 0, -11.0f), 2.4f), (V(1.7f, 0, -3.1f), 1.3f), (V(3.3f, 0, -5.9f), 1.3f), (V(6.1f, 0, -5.9f), 1.3f), (V(-3.9f, 0, 6.9f), 1.3f), (V(-1.5f, 0, 5.7f), 1.3f) }) s_Keep.Add(k);

        var scene = OpenCopy(Source, ScenePath);
        var world = FindRoot("World");
        if (world == null) throw new Exception("Place_Festival has no World group");
        s_Blocks = world.Find("Blockers");
        if (s_Blocks == null) throw new Exception("Place_Festival has no Blockers");
        KeepStageGameplay(world);
        foreach (string n in new[] { "Ground", "Gate", "Field", "Stage", "Far", "Props", "Dressing" })
        {
            var c = world.Find(n);
            if (c != null) UnityEngine.Object.DestroyImmediate(c.gameObject);
        }
        // the exit's old-style ring, arrow and signpost go too (the ExitSpot itself stays)
        var exit = FindRoot("ExitSpot");
        if (exit != null) Kill(exit, c => false);

        SceneRoot = Node("World12");
        var blocks12 = Node("Blockers12", SceneRoot);
        s_Blocks = blocks12;   // new blockers join the live ones (the live Blockers group stays untouched)
        s_Props = Node("Props12", SceneRoot);
        Seg = 1;
        var gp = new Group("props", s_Props, true, 0.6f);      // small scenery, merged and lightmapped
        var gc = new Group("cloth", s_Props, false);           // flags, bunting, cloth: two-sided or thin, lit by probes
        Ground(SceneRoot);
        Gate(SceneRoot);
        MakeStalls(SceneRoot);
        MakeTents(SceneRoot);
        MakeTrucks(SceneRoot);
        StageBuild(SceneRoot);
        Maypole(SceneRoot);
        ExitSign(SceneRoot);
        PropsAndLights(gp, gc);
        Backdrop(SceneRoot);
        FillEmpty(gp);
        gp.Flush(); gc.Flush();
        PeopleBuild(SceneRoot);
        Particles();
        SeparateFlat(SceneRoot, "ground_fe_boards");
        WideCastersOff();
        var rig = Lighting();
        FadeSetup(scene);
        SaveScene(scene, ScenePath);
        if (bake) { Bake("Festival12", 4f); SaveScene(scene, ScenePath); }
        FinishMeshes();
        Debug.Log("WT_FESTIVAL12_BUILD verts=" + Verts + " renderers=" + Renderers + " materials=" + Sets.Count + " lamps=" + Lamps.Count + " bulbs=" + Bulbs.Count + " baked=" + bake);
    }

    // keep the stage's gameplay objects (HeightZone and the Spot0..5 beams) when the old stage group goes
    static void KeepStageGameplay(Transform world)
    {
        var stage = world.Find("Stage");
        if (stage == null) return;
        var keep = Node("StageGameplay", world);
        var move = new List<Transform>();
        foreach (Transform c in stage)
            if (c.name == "HeightZone" || (c.name.StartsWith("Spot") && c.name.Length <= 6)) move.Add(c);
        foreach (var c in move)
        {
            c.SetParent(keep, true);
            if (c.name.StartsWith("Spot"))
            {
                var dead = new List<GameObject>();
                foreach (Transform k in c) if (k.name != "Beam") dead.Add(k.gameObject);
                foreach (var d in dead) UnityEngine.Object.DestroyImmediate(d);
            }
        }
        Debug.Log("WT_FESTIVAL12 kept stage gameplay objects: " + move.Count);
    }

    // ---------- ground ----------

    static List<Vector3> Bez(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int n)
    {
        var l = new List<Vector3>();
        for (int i = 0; i <= n; i++)
        {
            float u = i / (float)n, v = 1f - u;
            l.Add(v * v * v * a + 3f * v * v * u * b + 3f * v * u * u * c + u * u * u * d);
        }
        return l;
    }

    static List<Vector3> Offs(List<Vector3> pts, float d)
    {
        var r = new List<Vector3>();
        for (int i = 0; i < pts.Count; i++)
        {
            Vector3 a = pts[Mathf.Max(0, i - 1)], b = pts[Mathf.Min(pts.Count - 1, i + 1)];
            Vector3 t = b - a; t.y = 0; t = t.sqrMagnitude > 1e-9f ? t.normalized : Vector3.forward;
            r.Add(pts[i] + new Vector3(t.z, 0, -t.x) * d);
        }
        return r;
    }

    static void PathStrip(Group g, Material mat, List<Vector3> pts, float width, float y, bool edge = true)
    {
        g[mat].Strip(pts, width, y, 0.06f);
        if (edge)
        {
            g[mCurb].Strip(Offs(pts, width / 2f + 0.07f), 0.14f, y + 0.035f, 0.1f);
            g[mCurb].Strip(Offs(pts, -width / 2f - 0.07f), 0.14f, y + 0.035f, 0.1f);
        }
        for (int i = 0; i + 1 < pts.Count; i++) s_Paths.Add((pts[i], pts[i + 1], width));
    }

    static bool OnDesigned(Vector3 p)
    {
        foreach (var s in s_Surfaces) if (Mathf.Abs(p.x - s.c.x) < s.half.x && Mathf.Abs(p.z - s.c.z) < s.half.y) return true;
        foreach (var q in s_Paths)
        {
            Vector2 a = new Vector2(q.a.x, q.a.z), b = new Vector2(q.b.x, q.b.z), c = new Vector2(p.x, p.z);
            Vector2 ab = b - a; float t = ab.sqrMagnitude > 1e-6f ? Mathf.Clamp01(Vector2.Dot(c - a, ab) / ab.sqrMagnitude) : 0f;
            if ((c - (a + ab * t)).magnitude < q.w / 2f + 0.3f) return true;
        }
        return false;
    }

    static void Ground(Transform t)
    {
        var g = new Group("ground", t, true, 0.35f) { shadows = false };
        // the field: grass with mown bands
        g[mGrass].Box(V(0, -0.075f, 20f), V(180f, 0.1f, 170f), 0f, 0, 0);
        for (int i = 0; i < 28; i++)
        {
            float z = -17f + i * 3f;
            if (i % 2 == 0) g[mGrassStripe].Box(V(0, -0.0185f, z + 1.5f), V(64f, 0.013f, 3f), 0f, 0, 0);
        }
        // the boardwalk: real planks across, a dark stringer under and a rail-beam each side
        g[mWoodDark].Box(V(0, 0.015f, -5.5f), V(3.2f, 0.03f, 17f), 0f, 0, 0);
        for (int i = 0; i < 44; i++)
        {
            float z = -13.9f + i * 0.4f;
            g[mBoards].Box(V(0, 0.04f, z + 0.19f), V(3.0f, 0.06f, 0.37f), 0.012f, 0, 1);
        }
        foreach (float x in new[] { -1.62f, 1.62f }) g[mWoodDark].Box(V(x, 0.07f, -5.4f), V(0.16f, 0.14f, 17.2f), 0.05f, 0, 1);
        s_Surfaces.Add((V(0, 0, -5.5f), new Vector2(1.7f, 8.6f)));
        // the festival square: a gravel disc with a stone kerb and a cobbled ring, round the maypole
        Vector3 sq = V(0, 0, 7.2f);
        const float R = 5.4f;
        g[mPath].Lathe(sq + V(0, 0.03f, 0), Disc(R, 0f), 56);
        g[mCobble].Lathe(sq + V(0, 0.032f, 0), new[] { V2(4.4f, 0), V2(4.0f, 0) }, 56);
        g[mCobble].Lathe(sq + V(0, 0.032f, 0), new[] { V2(2.0f, 0), V2(1.7f, 0) }, 56);
        g[mCurb].Lathe(sq, new[] { V2(R + 0.28f, 0), V2(R + 0.28f, 0.1f), V2(R, 0.1f), V2(R, 0.0f) }, 56);
        g[mCurb].Lathe(sq, new[] { V2(R + 0.28f, 0), V2(R + 0.28f, -0.12f), V2(R + 0.28f, 0) }, 3);
        s_Surfaces.Add((sq, new Vector2(R * 0.78f, R * 0.78f)));
        // the food court: cobbles with a stone kerb and a drain channel
        Rect(g, mCobble, V(8.2f, 0.025f, -2.6f), 11.6f, 8.6f, 0.05f);
        g[mCurb].Box(V(8.2f, 0.05f, -6.95f), V(11.9f, 0.1f, 0.22f), 0.04f, 0, 1);
        g[mCurb].Box(V(8.2f, 0.05f, 1.75f), V(11.9f, 0.1f, 0.22f), 0.04f, 0, 1);
        g[mCurb].Box(V(2.35f, 0.05f, -2.6f), V(0.22f, 0.1f, 8.9f), 0.04f, 0, 1);
        s_Surfaces.Add((V(8.2f, 0, -2.6f), new Vector2(5.8f, 4.3f)));
        // the crowd's ground in front of the stage: trodden earth and straw, with a plank apron at the stage
        g[mDirt].Box(V(-8.6f, 0.01f, 3.6f), V(11.6f, 0.04f, 9.4f), 0.015f, 0, 1);
        g[mHay].Box(V(-8.6f, 0.032f, 3.6f), V(10.4f, 0.01f, 8.2f), 0f, 0, 0);
        g[mDirt].Box(V(-8.6f, 0.034f, 3.6f), V(8.6f, 0.01f, 6.2f), 0f, 0, 0);
        s_Surfaces.Add((V(-8.6f, 0, 3.6f), new Vector2(5.8f, 4.7f)));
        for (int i = 0; i < 20; i++) g[mWoodDark].Box(V(-8.6f, 0.04f, 7.0f + i * 0.045f), V(9.4f, 0.03f, 0.04f), 0f, 0, 0);
        // gravel paths with stone edging: boardwalk to the tents and stalls, the square to the stage and the east tents
        PathStrip(g, mPath, Bez(V(-1.7f, 0, -8.6f), V(-4f, 0, -9.4f), V(-6.4f, 0, -9.8f), V(-8.0f, 0, -10.0f), 12), 1.6f, 0.025f);
        PathStrip(g, mPath, Bez(V(-1.7f, 0, -5.0f), V(-4f, 0, -4.4f), V(-6.5f, 0, -4.6f), V(-8.4f, 0, -5.4f), 12), 1.7f, 0.025f);
        PathStrip(g, mPath, Bez(V(1.7f, 0, -9.6f), V(5f, 0, -10.3f), V(8.5f, 0, -10.6f), V(11.5f, 0, -10.5f), 14), 1.8f, 0.025f);
        PathStrip(g, mPath, Bez(V(-3.6f, 0, 8.5f), V(-4.6f, 0, 8.0f), V(-5.2f, 0, 7.7f), V(-8.6f, 0, 7.4f), 10), 2.0f, 0.025f);
        PathStrip(g, mPath, Bez(V(4.9f, 0, 8.0f), V(7f, 0, 8.4f), V(7.4f, 0, 4.8f), V(9.6f, 0, 5.0f), 12), 1.8f, 0.025f);
        PathStrip(g, mPath, Bez(V(5.2f, 0, 10.5f), V(7f, 0, 12f), V(10f, 0, 12.4f), V(13.4f, 0, 11.6f), 12), 1.6f, 0.025f);
        PathStrip(g, mPath, Bez(V(-5.2f, 0, 4.6f), V(-3f, 0, 2.6f), V(-1.8f, 0, 1.8f), V(-1.6f, 0, -0.6f), 10), 1.6f, 0.025f);
        // plank pads under the stalls
        foreach (var p in new[] { V(-6.6f, 0, -6.4f), V(4.2f, 0, -7.2f) }) Rect(g, mBoards, p + V(0, 0.03f, -0.3f), 3.8f, 3.2f, 0.06f);
        g.Flush();
    }

    static void Rect(Group g, Material m, Vector3 c, float w, float d, float h)
    {
        g[m].Box(V(c.x, c.y, c.z), V(w, h, d), 0.02f, 0, 1);
    }

    // ---------- fixed gameplay-safe placement helpers ----------

    static bool Ok(Vector3 p, float r)
    {
        foreach (var k in s_Keep) if (new Vector2(k.p.x - p.x, k.p.z - p.z).magnitude < k.r + r) return false;
        if (Mathf.Abs(p.x) < 2.4f + r && p.z < 4f && p.z > -14f) return false;    // the boardwalk
        return Free(p, r);
    }

    static void Blk(float x, float z, float r) { PlaceBKit.Block(s_Blocks, x, z, r); }

    // ---------- the exit sign ----------

    static void ExitSign(Transform t)
    {
        var g = new Group("exit", t, true, 0.5f);
        Vector3 e = V(11.5f, 0, -10.5f);
        // a ring of golden paving with a chevron: where the shuttle stops
        g[pYellow].Lathe(e + V(0, 0.03f, 0), new[] { V2(1.22f, 0), V2(1.0f, 0) }, 40);
        g[mGlowSun].Lathe(e + V(0, 0.035f, 0), new[] { V2(1.2f, 0), V2(1.0f, 0) }, 40);
        g[pTeal].Lathe(e + V(0, 0.028f, 0), new[] { V2(1.0f, 0), V2(0, 0) }, 40);
        var m = TR(e);
        foreach (float s in new[] { -1f, 1f })
            Bx(g[cWhite], m, V(0.18f + 0.0f, 0.06f, s * 0.2f), V(0.8f, 0.03f, 0.2f), 0.012f, 1);
        Bx(g[cWhite], m, V(-0.35f, 0.06f, 0f), V(0.7f, 0.03f, 0.22f), 0.012f, 1);
        // the signpost: an iron post, a teal enamel board with a white arrow and a brass trim; its pin hangs over (1.7, 3.5, 0.3)
        Vector3 sp = e + V(1.7f, 0, 0.3f);
        g[mWoodDark].Lathe(sp, new[] { V2(0, 0), V2(0.2f, 0), V2(0.2f, 0), V2(0.1f, 0.4f), V2(0.07f, 0.6f), V2(0.07f, 2.4f), V2(0.1f, 2.5f), V2(0, 2.5f) }, 10);
        var bm = TR(sp + V(0, 2.65f, 0), 0f);
        Bx(g[mBrass], bm, V(0, 0, 0.0f), V(1.64f, 0.94f, 0.12f), 0.05f, 2);
        Bx(g[pTeal], bm, V(0, 0, -0.04f), V(1.5f, 0.8f, 0.06f), 0.04f, 2);
        Bx(g[cWhite], bm, V(-0.08f, 0, -0.085f), V(0.7f, 0.12f, 0.02f), 0.01f, 1);
        BxR(g[cWhite], bm, V(0.34f, 0.12f, -0.085f), V(0, 0, -40f), V(0.38f, 0.1f, 0.02f), 0.01f, 1);
        BxR(g[cWhite], bm, V(0.34f, -0.12f, -0.085f), V(0, 0, 40f), V(0.38f, 0.1f, 0.02f), 0.01f, 1);
        g[mBrass].Ball(sp + V(0, 2.62f + 0.62f, 0), V(0.16f, 0.16f, 0.16f), 8);
        Mark(e, 2.4f); Mark(sp, 0.5f);
        g.Flush();
    }

    // ---------- particles (confetti and motes stay; fireflies are new) ----------

    static void Particles()
    {
        var dot = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/World/Textures/soft_dot.png");
        string path = MatDir + "/v12c_fe_fireflies.mat";
        var fly = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (fly == null) { fly = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")); AssetDatabase.CreateAsset(fly, path); }
        fly.SetFloat("_Surface", 1f); fly.SetFloat("_Blend", 2f);
        fly.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); fly.SetFloat("_DstBlend", (float)BlendMode.One);
        fly.SetFloat("_ZWrite", 0f); fly.SetFloat("_Cull", 0f);
        fly.SetOverrideTag("RenderType", "Transparent"); fly.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        fly.renderQueue = (int)RenderQueue.Transparent;
        fly.SetTexture("_BaseMap", dot); fly.SetColor("_BaseColor", new Color(2.2f, 1.9f, 0.7f, 0.9f));
        EditorUtility.SetDirty(fly);
        PlaceBKit.Drift("Fireflies12", V(0f, 1.6f, 4f), V(34f, 2.4f, 30f), fly, 14, 2f, new Vector2(5f, 9f), new Vector2(0.07f, 0.13f), Color.white, Color.white,
            new Vector3(-0.1f, -0.02f, -0.1f), new Vector3(0.1f, 0.05f, 0.1f), 0f, 0.9f);
    }

    // ---------- lighting ----------

    static Rig s_Rig;
    static Rig Lighting()
    {
        var spec = new LightSpec
        {
            // VEN12D: a bright late afternoon: a high warm sun, the morning HDRI's blue sky with clouds (warmed), light haze, a sunny grade
            sky = Sky("v12c_fe_sky_day", "Assets/World/Art12/HDRI/sky_morning.hdr", 1.25f, 250f, new Color(1f, 0.96f, 0.88f)),
            sunColor = new Color(1f, 0.9f, 0.7f), sunIntensity = 3.3f, sunEuler = new Vector3(40f, 66f, 0f), shadowStrength = 0.75f,
            ambient = 1.15f, fog = new Color(0.98f, 0.9f, 0.76f), fogStart = 55f, fogEnd = 320f,
            probeBounds = new Bounds(V(0, 0, 4f), V(34f, 0, 34f)), probeStep = 3.4f, probeHeights = new[] { 0.7f, 2.5f },
            reflectPos = V(0, 3f, 4f), reflectSize = V(70f, 24f, 70f),
            profile = FestivalProfile,
            shadowDistance = 42f,
        };
        foreach (var p in Lamps) spec.points.Add((p, new Color(1f, 0.78f, 0.5f), 4f, 6f));
        for (int i = 0; i < Bulbs.Count; i += 9) spec.points.Add((Bulbs[i], new Color(1f, 0.82f, 0.55f), 1.5f, 4.5f));
        s_Rig = MakeLighting(spec);
        return s_Rig;
    }

    static VolumeProfile FestivalProfile()
    {
        string path = SetOut + "/Venue12_Festival.asset";
        AssetDatabase.DeleteAsset(path);
        var p = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(p, path);
        var tone = p.Add<Tonemapping>(); tone.mode.Override(TonemappingMode.ACES);
        var bloom = p.Add<Bloom>();
        bloom.threshold.Override(1.0f); bloom.intensity.Override(0.4f); bloom.scatter.Override(0.7f); bloom.tint.Override(new Color(1f, 0.93f, 0.8f)); bloom.highQualityFiltering.Override(false);
        var grade = p.Add<ColorAdjustments>();
        grade.postExposure.Override(0.15f); grade.contrast.Override(8f); grade.saturation.Override(22f);
        var wb = p.Add<WhiteBalance>(); wb.temperature.Override(10f); wb.tint.Override(2f);
        var smh = p.Add<ShadowsMidtonesHighlights>();
        smh.shadows.Override(new Vector4(0.92f, 0.9f, 1.08f, 0f)); smh.highlights.Override(new Vector4(1.04f, 1.0f, 0.94f, 0f));
        var vig = p.Add<Vignette>(); vig.intensity.Override(0.14f); vig.smoothness.Override(0.5f);
        foreach (var c in p.components) AssetDatabase.AddObjectToAsset(c, p);
        EditorUtility.SetDirty(p);
        return p;
    }

    static void FadeSetup(Scene scene)
    {
        var follow = UnityEngine.Object.FindFirstObjectByType<FollowCamera>();
        if (follow == null) { Debug.LogWarning("no FollowCamera"); return; }
        var bank = MakeFadeBank(scene, follow, "festival", out int fadeable);
        follow.fadeOnly = new[] { "Fade12_" };
        follow.fadeMaxWidth = 15f; follow.fadeMaxHeight = 20f;
        follow.fadeWhenUnder = true;
        follow.fadeOccluders = fadeable > 0;
        follow.fadeBank = bank;
        if (fadeable > 0) { int g = EmissionGuard.Run(); Debug.Log("WT_FESTIVAL12 emission_guard_fixed=" + g); }
        EditorUtility.SetDirty(follow);
    }

    // ---------- editor stills ----------

    static readonly (string name, Vector3 player, float fov, Vector3? pos, Vector3 euler)[] Poses =
    {
        ("spawn", V(0, 0, -10f), 44f, null, V(0, 0, 0)),
        ("gate", V(0, 0, -2f), 44f, null, V(0, 0, 0)),
        ("stage", V(-6f, 0, 3f), 44f, null, V(0, 0, 0)),
        ("trucks", V(7f, 0, -8f), 44f, null, V(0, 0, 0)),
        ("square", V(2f, 0, 6f), 44f, null, V(0, 0, 0)),
        ("aerial", V(0, 0, 0), 48f, V(-22f, 26f, -34f), V(30f, 32f, 0f)),
        ("wide", V(0, 0, 0), 60f, V(0f, 9f, -26f), V(14f, 0f, 0f)),
    };

    static void Shots()
    {
        string outDir = Arg("-previewOut") ?? "Temp/festival12";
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
            File.WriteAllBytes(Path.Combine(outDir, "fe12_editor_" + p.name + ".png"), t.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(t);
            RenderTexture.active = null; cam.targetTexture = null;
        }
    }
}
