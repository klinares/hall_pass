// Phase 12.5 (STREETA): the extra streets at the coffee street, the record store, the rec center and the rooftop, each its own small scene
// Assets/World/Scenes/Street125_<venue>.unity. A PARTIAL of Town12Builder (like the 12.3 venue kit, Town12Builder.Venue.cs), so it reuses the town's kit
// (materials, Group, Shell, Awning, SignBoard, lamps, benches, stalls, string lights, the lighting rig and its three baked times of day).
//
//   Unity.exe -batchmode -projectPath world_tour_unity -buildTarget WebGL -executeMethod Town12Builder.Street125A_All [-streets coffee,rec] [-noBake]
//   ... -executeMethod Town12Builder.Street125A_Coffee | _Records | _Rec | _Rooftop      (one street)
//   ... -executeMethod Town12Builder.Street125A_Shots -venueId coffee,rec -previewOut <dir> [-previewExtra "name:x:z;..."]
//   ... -executeMethod Town12Builder.Street125A_Probe     (prints the open floor at the venue gates in streets125.json: clearance and reach)
//
// Method: the new scene is a COPY of the live (old) Place_<X>.unity, which already holds the gameplay objects the game needs (Player with the Star and her
// PlayerController, Riff, Main Camera with FollowCamera, SpikeStatus, WorldPlace, ClickMarker); everything else is deleted and the street is built from
// nothing in the venue's palette. The contract (see unity_team notes, scratchbuild/streeta/FORMAT.md): WorldPlace.placeId = the venue, interior =
// "street125_<venue>"; PlayerSpawn = the arrive spot; Crew_1 and Crew_2 (the live crew prefab + talk marker; Char12Live dresses them at run time);
// no ExitSpot, StageSpot or CrowdArea; a hidden Gate125Kit (a copy of the exit ring) that Streets125Host clones for the way back.
// Walkable: the square of PlayerController.bounds 21, with keep-out boxes over |x| > 7.2, so the street is a 14.4 m wide lane from z -21 to z 21.
// Meshes: Art125/Streets/A/Meshes/<id>; lighting sets: Art125/Streets/A/Lighting/<id>; the scene's own bake is in Scenes/Street125_<venue>/.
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
using WorldTour.World.Art12;
using WorldPlace = WorldTour.World.Gameplay.WorldPlace;
using static Slice12Kit;

public static partial class Town12Builder
{
    const string A125 = "Assets/World/Art125/Streets/A", A125Meshes = A125 + "/Meshes", A125Light = A125 + "/Lighting", A125Fade = A125 + "/Fade";
    const string S125Scenes = "Assets/World/Scenes/";
    static readonly string[] S125Ids = { "coffee", "records", "rec", "rooftop" };
    /// <summary>Where she arrives and where the way back stands, the same in all four streets (streets125.json says it too).</summary>
    public static readonly Vector3 S125Arrive = new Vector3(0f, 0f, -15.5f), S125Leave = new Vector3(0f, 0f, -19.0f);

    public static void Street125A_All() { Run("Street125A.All", () => { string only = Arg("-streets"); foreach (string id in S125Ids) if (string.IsNullOrEmpty(only) || only.Split(',').Contains(id)) S125Build(id); }); }
    public static void Street125A_Coffee() { Run("Street125A.Coffee", () => S125Build("coffee")); }
    public static void Street125A_Records() { Run("Street125A.Records", () => S125Build("records")); }
    public static void Street125A_Rec() { Run("Street125A.Rec", () => S125Build("rec")); }
    public static void Street125A_Rooftop() { Run("Street125A.Rooftop", () => S125Build("rooftop")); }
    public static void Street125A_Shots() { Run("Street125A.Shots", () => { foreach (string one in (Arg("-venueId") ?? "coffee").Split(',')) S125Shots(one.Trim()); }); }

    sealed class S125Theme
    {
        public string id, label;
        public Material road, walk;
        public Material[] walls, roofs, awns, frames;
        public string[] west, east;
        public string storeSign;
        public Color ink = new Color(0.17f, 0.23f, 0.21f);
        public Material board;
        public Vector3 sunEuler = new Vector3(40f, 48f, 0f);
        public float sunIntensity = 3.0f;
        public Color sunColor = new Color(1f, 0.8f, 0.56f);
        public int seed;
        public bool roof;   // the rooftop: deck, huts and a parapet instead of shop fronts
    }

    static Transform s_Blk125;
    static void Blk(float x, float z, float r)
    {
        var go = new GameObject("Block"); go.transform.SetParent(s_Blk125, false); go.transform.position = V(x, 0, z);
        go.AddComponent<Obstacle>().radius = r;
    }

    // ---------------------------------------------------------------- the driver

    static VSpec S125SpecOf(string id, S125Theme t)
    {
        string name = char.ToUpperInvariant(id[0]) + id.Substring(1);
        return new VSpec
        {
            id = id, live = S125Scenes + "Place_" + name + ".unity", path = S125Scenes + "Street125_" + id + ".unity", mesh = A125Meshes + "/" + id, light = A125Light + "/" + id,
            sunEuler = t.sunEuler, sunIntensity = t.sunIntensity, sunColor = t.sunColor, seed = t.seed,
        };
    }

    static S125Theme S125ThemeOf(string id)
    {
        switch (id)
        {
            case "coffee":
                return new S125Theme
                {
                    id = id, label = "Lantern Lane", seed = 125, road = mRoad, walk = mSidewalk,
                    walls = new[] { mPlasterPeach, mBrickTan, mPlasterMint, mPlasterYellow, mPlasterLilac, mBrickMix },
                    roofs = new[] { mShingleRed, mShingleBrown, mShingleGrey, mShingleGreen },
                    awns = new[] { aPeachWhite, aMintWhite, aYellowWhite, aRedWhite, aTealWhite },
                    frames = new[] { mWoodWhite, mWoodTeal, mWoodRed, mWoodGreen },
                    west = new[] { "tea house", "sweets", "pie shop", "garden", "jam jars", "candles" }, east = new[] { "umbrellas", "kites", "bakery", "cheese", "buttons", "soap" },
                    storeSign = "bakery", sunEuler = new Vector3(40f, 24f, 0f), sunIntensity = 3.1f, sunColor = new Color(1f, 0.78f, 0.52f),
                };
            case "records":
                return new S125Theme
                {
                    id = id, label = "Vinyl Lane", seed = 126, road = mRoad, walk = mSidewalk,
                    walls = new[] { mBrickRed, mBrickOld, mBrickMix, mBrickTan, mBrickRed, mBrickOld },
                    roofs = new[] { mShingleGrey, mShingleBrown, mShingleRed, mShingleGrey },
                    awns = new[] { aTealWhite, aRed, aTeal, aBlueWhite, aRedWhite },
                    frames = new[] { mWoodTeal, mWoodNavy, mWoodWhite, mWoodRed },
                    west = new[] { "tape deck", "posters", "radio fix", "pick shop", "wax and wick", "music box" }, east = new[] { "cd corner", "drum shop", "vinyl swap", "mic repair", "songbooks", "headphones" },
                    storeSign = "vinyl swap", sunEuler = new Vector3(40f, 48f, 0f), sunIntensity = 2.9f, sunColor = new Color(1f, 0.86f, 0.68f),
                };
            case "rec":
                return new S125Theme
                {
                    id = id, label = "Court Corner", seed = 127, road = mRoad, walk = mSidewalk,
                    walls = new[] { mPlasterBlue, mPlasterPale, mBrickMix, mPlasterYellow, mPlasterBlue, mPlasterMint },
                    roofs = new[] { mShingleGrey, mShingleRed, mShingleGreen, mShingleBrown },
                    awns = new[] { aBlueWhite, aRedWhite, aYellowWhite, aTealWhite, aMintWhite },
                    frames = new[] { mWoodNavy, mWoodWhite, mWoodRed, mWoodTeal },
                    west = new[] { "juice bar", "gym", "skate shop", "trophies", "bike shop", "pool hall" }, east = new[] { "swim shop", "ball shop", "sports", "snack stand", "yoga", "dance" },
                    storeSign = "sports", sunEuler = new Vector3(30f, 64f, 0f), sunIntensity = 3.2f, sunColor = new Color(1f, 0.74f, 0.46f),
                };
            default:
                return new S125Theme
                {
                    id = "rooftop", label = "Sky Garden", seed = 128, road = mWood, walk = mWoodDark, roof = true,
                    walls = new[] { mPlasterTan, mBrickTan, mPlasterPale, mBrickMix, mPlasterPeach, mBrickOld },
                    roofs = new[] { mShingleBrown, mShingleGrey, mShingleTan, mShingleRed },
                    awns = new[] { aTealWhite, aPeachWhite, aMintWhite, aYellowWhite, aRedWhite },
                    frames = new[] { mWoodWhite, mWoodGreen, mWoodTeal, mWoodNavy },
                    west = new[] { "stair hut", "kite loft", "tea roof", "telescope", "bee house", "pigeon loft" }, east = new[] { "tool shed", "swing hut", "plant shop", "lemonade", "sun room", "bird house" },
                    storeSign = "plant shop", sunEuler = new Vector3(22f, 232f, 0f), sunIntensity = 3.2f, sunColor = new Color(1f, 0.72f, 0.44f),
                };
        }
    }

    static void S125Build(string id)
    {
        // the theme needs the materials, which VenueBegin makes: build once to get them, theme after
        S125Theme th = null;
        S125Begin(id, ref th);
        S125Contract(id);
        s_Seg = 0;   // sharp boxes in the street's furniture and props (no bevel rings): the download budget is small
        s_Blk125 = Node("Blockers125", s_Root);
        S125Ground(th);
        S125Fronts(th);
        S125Caps(th);
        switch (id)
        {
            case "coffee": S125Coffee(th); break;
            case "records": S125Records(th); break;
            case "rec": S125Rec(th); break;
            default: S125Rooftop(th); break;
        }
        S125Keepouts();
        S125Crew(id);
        S125GateKit();
        Rig rig = VLighting(-9f, 9f, -22f, -1f);
        WideCastersOff();
        S125Density(id);
        VSave();
        if (!Flag("-noBake")) { S125Bake(rig, S125NightOf(id) ? 2 : 0); VSave(); }
        S125Fade();
        VSave();
        VFinishMeshes();
        s_Seg = 1;
        S125VertReport(id);
        Debug.Log("WT_STREET125A_BUILD " + id + " verts=" + s_Verts + " renderers=" + s_Renderers + " lamps=" + s_Lamps.Count + " signs=" + s_Signs + " bulbs=" + s_Bulbs.Count);
    }

    /// <summary>Statics, materials, the copy of the live scene, everything but the gameplay objects removed (see the file note).</summary>
    static void S125Begin(string id, ref S125Theme theme)
    {
        // materials first (the themes name them): the same sequence VenueBegin runs
        Dirs();
        foreach (var d in new[] { T12, V12, V12Meshes, V12Light, V12Fade, SetOut, A125, A125Meshes, A125Light, A125Fade }) Folder(d);
        AssetDatabase.Refresh();
        ImportTownTextures();
        s_MeshNames.Clear(); s_NoTangents.Clear(); s_Verts = 0; s_Renderers = 0; s_Signs = 0; s_Far = false; s_Marks.Clear(); s_Lamps.Clear(); s_Windows.Clear(); s_Bulbs.Clear();
        s_LeafAlb = null; s_LeafNrm = null; s_SoloTrees = 0; s_SoloHouses = 0; s_HillLeaves = false; s_Benches.Clear(); s_Chairs.Clear(); s_Stalls.Clear(); s_SignFont = null; s_HedgeSeg = 0;
        if (AssetDatabase.LoadAssetAtPath<Texture>(GoldenHdr) == null) throw new Exception("missing " + GoldenHdr);
        s_Rng = new System.Random(125); s_Look = new System.Random(1325);
        MakeMaterials();
        VMaterials();
        VMaterials2();
        theme = S125ThemeOf(id);
        var s = S125SpecOf(id, theme);
        s_V = s;
        s_Rng = new System.Random(s.seed); s_Look = new System.Random(s.seed + 1200);
        if (AssetDatabase.IsValidFolder(s.mesh)) AssetDatabase.DeleteAsset(s.mesh);
        if (AssetDatabase.IsValidFolder(s.light)) AssetDatabase.DeleteAsset(s.light);
        Folder(s.mesh); Folder(s.light);
        AssetDatabase.SaveAssets();
        if (!File.Exists(s.live)) throw new Exception("missing the live scene " + s.live);
        if (File.Exists(s.path)) AssetDatabase.DeleteAsset(s.path);
        string lightFolder = s.path.Substring(0, s.path.Length - ".unity".Length);
        if (AssetDatabase.IsValidFolder(lightFolder)) AssetDatabase.DeleteAsset(lightFolder);
        if (!AssetDatabase.CopyAsset(s.live, s.path)) throw new Exception("could not copy " + s.live);
        s_VScene = EditorSceneManager.OpenScene(s.path, OpenSceneMode.Single);
        var removed = new List<string>();
        foreach (var r in s_VScene.GetRootGameObjects())
        {
            bool keep = r.GetComponent<PlayerController>() != null || r.GetComponent<DogFollower>() != null || r.GetComponent<Camera>() != null || r.GetComponent<SpikeStatus>() != null
                || r.GetComponent<WorldPlace>() != null || r.name == "PlayerSpawn" || r.name == "ClickMarker";
            if (!keep) { removed.Add(r.name); UnityEngine.Object.DestroyImmediate(r); }
        }
        Debug.Log("WT_STREET125A_PRUNE " + id + " removed roots=[" + string.Join(", ", removed) + "]");
        s_Root = Node("Street125World");
    }

    static GameObject S125Root(string name)
    {
        foreach (var r in s_VScene.GetRootGameObjects()) if (r.name == name) return r;
        return null;
    }

    static void S125Contract(string id)
    {
        var spawn = S125Root("PlayerSpawn") ?? new GameObject("PlayerSpawn");
        spawn.transform.SetPositionAndRotation(S125Arrive, Quaternion.identity);
        var player = S125Root("Player");
        var pc = player.GetComponent<PlayerController>();
        player.transform.SetPositionAndRotation(S125Arrive, Quaternion.identity);
        pc.bounds = 21f;
        var riff = S125Root("Riff");
        if (riff != null) riff.transform.position = S125Arrive + V(-1.4f, 0, -1.2f);
        var info = UnityEngine.Object.FindFirstObjectByType<WorldPlace>();
        info.placeId = id; info.interior = "street125_" + id;
        var follow = UnityEngine.Object.FindFirstObjectByType<FollowCamera>();
        var cam = Camera.main;
        if (follow != null && cam != null)
        {
            follow.fadeOccluders = false;
            cam.transform.SetPositionAndRotation(player.transform.position + follow.offset, follow.FollowRotation);
        }
    }

    static void S125Keepouts()
    {
        var k = Node("KeepOuts125", s_Root);
        foreach (float s in new[] { -1f, 1f })
        {
            var b = new GameObject(s < 0 ? "KeepWest" : "KeepEast"); b.transform.SetParent(k, false);
            b.transform.position = V(s * 14.2f, 0, 0); b.transform.localScale = V(14f, 1f, 50f);
            b.AddComponent<KeepOutBox>();
        }
        var nb = new GameObject("KeepNorth"); nb.transform.SetParent(k, false);   // the short lane ends at its hedge (z -3)
        nb.transform.position = V(0f, 0, 10.6f); nb.transform.localScale = V(60f, 1f, 28f);
        nb.AddComponent<KeepOutBox>();
    }

    // ---------------------------------------------------------------- the ground, the fronts, the caps

    static void S125Ground(S125Theme t)
    {
        var gr = VG("Ground", true, 0.7f, false);
        gr[mSidewalk].Box(V(0, -0.07f, 0), V(140f, 0.1f, 140f), 0f, 0, 0);                   // under everything
        gr[t.road].Box(V(0, -0.05f, -11.5f), V(9.4f, 0.1f, 24f), 0f, 0, 0);                        // the lane (x -4.7 .. 4.7, z -23 .. 25)
        foreach (float s in new[] { -1f, 1f }) gr[t.walk].Box(V(s * 6.75f, -0.05f, -11.5f), V(4.1f, 0.1f, 24f), 0f, 0, 0);   // the two walks (x 4.7 .. 8.8)
        foreach (float s in new[] { -1f, 1f })
        {
            VBand(gr, mCurb, V(s * 4.7f, 0, -22f), V(s * 4.7f, 0, -2f), 0.24f, 0.02f, 0.04f);
            if (!t.roof) VBand(gr, mBrickPave, V(s * 4.15f, 0, -22f), V(s * 4.15f, 0, -2f), 0.7f);
        }
        if (!t.roof)
            for (float z = -20f; z < -2f; z += 4f) foreach (float s in new[] { -1f, 1f }) VBand(gr, mBrickPave, V(s * 4.9f, 0, z), V(s * 8.6f, 0, z), 0.14f);
        else
            for (float z = -20f; z < -2f; z += 3f) VBand(gr, mWoodDark, V(-4.6f, 0, z), V(4.6f, 0, z), 0.05f);   // deck board joints
        MarkRect(-8f, -22f, 8f, -2f);
        gr.Flush();
    }

    static void S125Fronts(S125Theme t)
    {
        float[] zs = { -17f, -9f };
        for (int i = 0; i < zs.Length; i++)
        {
            bool store = i == 1;
            int fw = t.roof ? 1 : (i % 3 == 2 ? 2 : 1 + (i % 2));
            if (t.roof)
            {
                // the rooftop: small huts and sheds along both sides, with parapet between
                S125Hut("West" + i, V(-8.0f, 0, zs[i]), -90f, t, i, false);
                S125Hut("East" + i, V(8.0f, 0, zs[i]), 90f, t, i, store);
                continue;
            }
            S125Front("West" + i, V(-8.0f, 0, zs[i]), -90f, t, i, t.west[i], 1 + (i % 2) + (i == 4 ? 1 : 0), false);
S125Front("East" + i, V(8.0f, 0, zs[i]), 90f, t, i, store ? t.storeSign : t.east[i], store ? 2 : 1 + (i + 1) % 2, true, store);
        }
    }

    /// <summary>A rooftop hut or shed: a low shell with a flat roof, a door, a small awning; the store is a glass greenhouse.</summary>
    static void S125Hut(string name, Vector3 p, float yaw, S125Theme t, int i, bool store)
    {
        var g = new Group("Fx_" + name, Node("Fx_" + name, s_Root), true, 0.45f) { meshOut = s_V.mesh };
        var bm = TR(p, yaw);
        if (store)
        {
            // the greenhouse: a white frame, glass walls and a pitched glass roof, plants inside, a door and a sign
            float w = 7.0f, d = 5.0f;
            Bx(g[mWoodWhite], bm, V(0, 0.45f, d / 2f), V(w, 0.9f, d), 0.04f);
            foreach (float x in new[] { -w / 2f, -w / 6f, w / 6f, w / 2f }) Bx(g[mWoodWhite], bm, V(x, 1.9f, 0.1f), V(0.12f, 2.0f, 0.12f), 0.02f);
            Bx(g[mGlassWinB], bm, V(0, 1.9f, 0.05f), V(w - 0.1f, 2.0f, 0.04f), 0.01f);
            Bx(g[mGlassWinB], bm, V(-w / 2f + 0.02f, 1.9f, d / 2f), V(0.04f, 2.0f, d), 0.01f);
            Bx(g[mGlassWinB], bm, V(w / 2f - 0.02f, 1.9f, d / 2f), V(0.04f, 2.0f, d), 0.01f);
            foreach (float s in new[] { -1f, 1f }) BxR(g[mGlassWinB], bm, V(s * w / 4f, 3.15f, d / 2f), V(0, 0, -s * 24f), V(w / 2f + 0.3f, 0.05f, d), 0.01f);
            Bx(g[mWoodWhite], bm, V(0, 3.62f, d / 2f), V(0.14f, 0.14f, d), 0.03f);
            foreach (float z in new[] { 0.1f, d / 2f, d }) foreach (float s in new[] { -1f, 1f }) BxR(g[mWoodWhite], bm, V(s * w / 4f, 3.15f, z), V(0, 0, -s * 24f), V(w / 2f + 0.3f, 0.06f, 0.08f), 0.01f);
            Bx(g[mWoodRed], bm, V(0.6f, 1.0f, 0.02f), V(1.3f, 2.0f, 0.1f), 0.03f);   // the door
            for (int k = 0; k < 7; k++) { Cluster(g, mFlowers[RndI(0, mFlowers.Length)], bm.MultiplyPoint3x4(V(-2.6f + k * 0.85f, 1.05f, 1.2f)), Vector3.one * 0.3f, 6); g[mLeaf2].Ball(bm.MultiplyPoint3x4(V(-2.6f + k * 0.85f, 0.75f, 1.2f)), Vector3.one * 0.6f, 8); }
            SignBoard(g, g.parent, bm, 0f, 2.9f, 3.4f, 0.5f, t.board ?? cWhite, mTrimCream, t.storeSign, t.ink, 0.15f);
            Awning(g, bm, -w / 2f + 0.4f, w / 2f - 0.4f, 2.45f, 1.1f, 0.6f, t.awns[0]);
        }
        else
        {
            g.Flush(); S125Front(name, p, yaw, t, i, yaw < 0 ? t.west[i] : t.east[i], 1, yaw > 0);
            return;
        }
        g.Flush();
    }

    /// <summary>Both ends: the south gate (posts and railing, the street opens onto houses across the road) and the north end (a bed, trees and a row of buildings).</summary>
    static void S125Caps(S125Theme t)
    {
        var fx = VG("Caps", false);
        // south: gate posts either side of the way back, railing to the buildings, beds, trees
        StonePost(fx, V(-2.4f, 0, -21.6f), 2.3f, true); StonePost(fx, V(2.4f, 0, -21.6f), 2.3f, true);
        Railing(fx, V(-8.4f, 0, -22.1f), V(-2.6f, 0, -22.1f)); Railing(fx, V(2.6f, 0, -22.1f), V(8.4f, 0, -22.1f));
        foreach (float sx in new[] { -5.2f, 5.2f }) Bed(fx, V(sx, 0, -20.6f), 3.4f, 1.3f, 1.2f);
        // north: a low bed with a hedge and two trees across the end, planters at the corners
        Hedge(fx, V(-8.2f, 0, -3.0f), V(8.2f, 0, -3.0f), 1.0f, 0.9f);
        foreach (float sx in new[] { -3.2f, 3.2f }) { TreePit(fx, V(sx, 0, -4.4f)); Tree(fx, V(sx, 0, -4.4f), 0.7f, false, 12, SoloTree("S125" + t.id)); }
        foreach (float sx in new[] { -2.6f, 2.6f }) Blk(sx * 1.23f, -4.4f, 0.6f);
        fx.Flush();
        // the second row beyond: south houses across the road, a north row, the far ends of the lane
        float x = -26f; int k = 0;
        while (x < 26f)
        {
            float w = Rnd(6.5f, 9f);
            S125Block("South" + k, V(x + w / 2f, 0, -27f), 180f, w, t.roof ? RndI(4, 8) : RndI(1, 3), t.walls[(k * 5 + 2) % t.walls.Length], t.roofs[(k + 2) % t.roofs.Length], 8f);
            x += w + Rnd(1f, 2.5f); k++;
        }
        x = -22f; k = 0;
        while (x < 22f)
        {
            float w = Rnd(8f, 11f);
            S125Block("North" + k, V(x + w / 2f, 0, 3f), 0f, w, t.roof ? RndI(4, 8) : RndI(2, 4), t.walls[(k * 3 + 1) % t.walls.Length], t.roofs[(k + 1) % t.roofs.Length], 9f);
            x += w + Rnd(0.5f, 1.5f); k++;
        }
        for (int i = 0; i < 1; i++)
        {
            S125Block("FarW" + i, V(-21f - (i % 2) * 6f, 0, -12f + i * 16f), -90f, 12f, t.roof ? RndI(5, 9) : 1 + i % 3, t.walls[(i * 2 + 1) % t.walls.Length], t.roofs[i % t.roofs.Length], 8f);
            S125Block("FarE" + i, V(21f + (i % 2) * 6f, 0, -12f + i * 16f), 90f, 12f, t.roof ? RndI(5, 9) : 1 + (i + 1) % 3, t.walls[(i * 2 + 5) % t.walls.Length], t.roofs[(i + 2) % t.roofs.Length], 8f);
        }
    }

    // ---------------------------------------------------------------- the people: Crew_1 and Crew_2

    static void S125Crew(string id)
    {
        Vector3[] at = S125CrewAt(id);
        float[] yaw = { 150f, 200f };
        var marker = AssetDatabase.LoadAssetAtPath<GameObject>(WorldArtBuilder.MarkerPrefab);
        for (int i = 0; i < 2; i++)
        {
            var root = new GameObject("Crew_" + (i + 1)).transform;
            root.position = at[i];
            var crew = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(WorldArtBuilder.CrewPrefabs[(i + 1) % WorldArtBuilder.CrewPrefabs.Length]), root);
            crew.transform.localPosition = Vector3.zero; crew.transform.localRotation = Quaternion.Euler(0, yaw[i], 0);
            var mk = (GameObject)PrefabUtility.InstantiatePrefab(marker, root);
            mk.transform.localPosition = V(0, 3.65f, 0);
            S125Blob(root, 1.15f);
            Blk(at[i].x, at[i].z, 0.45f);
        }
    }

    /// <summary>Crew_1 (a busker by the lane) and Crew_2 (in front of the store). Streets125.json does not need these; the tests read them from the scene.</summary>
    public static Vector3[] S125CrewAt(string id)
    {
        switch (id)
        {
            case "coffee": return new[] { V(-3.2f, 0, -11.0f), V(4.4f, 0, -9.0f) };
            case "records": return new[] { V(-3.2f, 0, -11.5f), V(4.0f, 0, -8.0f) };
            case "rec": return new[] { V(-3.2f, 0, -11.0f), V(3.0f, 0, -6.0f) };
            default: return new[] { V(-3.2f, 0, -11.0f), V(4.0f, 0, -7.0f) };
        }
    }

    static Mesh s_Blob125;
    static void S125Blob(Transform parent, float size)
    {
        if (s_Blob125 == null) { var q = new RMB(); q.Quad(Vector3.zero, 1f); s_Blob125 = q.SaveTo(s_V.mesh, "s125_blob_quad", false); }
        var mat = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/s12_contact_shadow.mat");
        if (mat == null) return;
        var g = new GameObject("ContactShadow12"); g.transform.SetParent(parent, false);
        g.transform.localPosition = V(0, 0.012f, 0); g.transform.localScale = V(size, 1f, size);
        g.AddComponent<MeshFilter>().sharedMesh = s_Blob125;
        var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat;
        r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off;
    }

    /// <summary>The hidden exit ring Streets125Host copies for the way back (ring, hole, arrow, signpost): the same pieces the venues' ExitSpot has.</summary>
    static void S125GateKit()
    {
        var kit = new GameObject("Gate125Kit").transform;
        PlaceKit.MakeExit(kit, 0, 0f);
        kit.gameObject.SetActive(false);
    }

    static void S125Density(string id)
    {
        int cells = 0, empty = 0; var list = new List<string>();
        for (float x = -8f; x < 8f; x += 4f)
            for (float z = -20f; z < -3f; z += 4f) { cells++; if (Empty(x, z)) { empty++; list.Add("(" + x + "," + z + ")"); } }
        Debug.Log("WT_STREET125A_DENSITY " + id + " cells=" + cells + " empty=" + empty + (empty > 0 ? " at " + string.Join(" ", list) : ""));
    }

    // ---------------------------------------------------------------- the four themes

    // Round 3 (advisor, 2026-12-06): each street is a SHORT SIDE LANE, z -22 .. -2 (about 18 m), with the store front and the crew, so all four together stay under +4 MB.

    /// <summary>Lamps, trees in pits and string lights every street shares (two pairs of lamps, two trees); the theme passes what differs.</summary>
    static void S125Common(Group fx, S125Theme t, bool strings = true, bool trees = true)
    {
        int lk = 0;
        foreach (float z in new[] { -14f, -7f })
            foreach (float sx in new[] { -6.3f, 6.3f }) { SoloLamp(fx, V(sx, 0, z), "S125" + t.id, ++lk); Blk(sx, z, 0.3f); }
        if (strings)
        {
            StringLights(fx, V(-6.3f, 3.5f, -7f), V(6.3f, 3.5f, -7f), 0.7f);
            StringLights(fx, V(-6.3f, 3.5f, -14f), V(-6.3f, 3.5f, -7f), 0.35f); StringLights(fx, V(6.3f, 3.5f, -14f), V(6.3f, 3.5f, -7f), 0.35f);
        }
        if (trees)
            foreach (var q in new[] { V(-6.2f, 0, -11f), V(6.2f, 0, -11f) })
            { TreePit(fx, q); Tree(fx, q, 0.62f, false, 12, SoloTree("S125" + t.id)); Blk(q.x, q.z, 0.6f); }
    }

    static void S125Coffee(S125Theme t)
    {
        var fx = VG("Furniture", false);
        S125Common(fx, t);
        Bench(fx, V(-5.9f, 0, -9.0f), 90f); Blk(-5.9f, -9.0f, 0.8f);
        CafeTable(fx, V(-5.1f, 0, -13.0f), true); Blk(-5.1f, -13.0f, 0.8f);
        Planter(fx, V(4.9f, 0, -5.0f), 1.4f, 0.8f); Blk(4.9f, -5.0f, 0.8f);
        Mailbox(fx, V(5.7f, 0, -11.5f), 270f);
        S125Poster(fx, V(-5.5f, 0, -6.5f));
        S125PhotoPad(fx, V(0f, 0, -6.0f), mBrickPave);
        VCar("CarRed", V(3.8f, 0, -14.6f), 0f, vCarRed, false); foreach (float dz in new[] { -1.35f, 0f, 1.35f }) Blk(3.8f, -14.6f + dz, 0.95f);
        fx.Flush();
    }

    static void S125Records(S125Theme t)
    {
        var fx = VG("Furniture", false);
        S125Common(fx, t);
        VSaleTable(fx, V(-5.0f, 0, -9.5f)); Blk(-5.0f, -9.5f, 1.2f);
        VAmp(fx, V(5.4f, 0, -10.5f), -90f, 1.0f); Blk(5.4f, -10.5f, 0.8f);
        VBassCaseAndCat(fx, V(-4.6f, 0, -5.2f), 90f); Blk(-4.6f, -5.2f, 0.9f);
        S125Poster(fx, V(5.5f, 0, -6.5f));
        S125PhotoPad(fx, V(0f, 0, -6.0f), mStone);
        fx.Flush();
        VVinylObject("Vinyl_W", s_Root, V(-7.9f, 4.6f, -7.0f), 2.2f, vCream, true, 18f);
        VCar("CarBlue", V(-3.8f, 0, -14.6f), 0f, vCarBlue, false); foreach (float dz in new[] { -1.35f, 0f, 1.35f }) Blk(-3.8f, -14.6f + dz, 0.95f);
    }

    static void S125Rec(S125Theme t)
    {
        var fx = VG("Furniture", false);
        S125Common(fx, t);
        // a half court painted on the lane (west half): blue with an orange key and white lines, a hoop at its end
        var cg = VG("Court", true, 0.7f, false);
        cg[vCourt != null ? vCourt : cBlue].Box(V(-2.1f, 0.008f, -10.0f), V(4.4f, 0.016f, 11f), 0f, 0, 0);
        cg[cOrange].Box(V(-2.1f, 0.02f, -6.0f), V(2.4f, 0.012f, 3.0f), 0f, 0, 0);
        VBand(cg, cWhite, V(-4.3f, 0, -15.5f), V(-4.3f, 0, -4.5f), 0.1f, 0.03f, 0.012f); VBand(cg, cWhite, V(0.1f, 0, -15.5f), V(0.1f, 0, -4.5f), 0.1f, 0.03f, 0.012f);
        VBand(cg, cWhite, V(-4.3f, 0, -4.5f), V(0.1f, 0, -4.5f), 0.1f, 0.03f, 0.012f);
        cg.Flush();
        { var m = TR(V(-2.1f, 0, -3.7f), 0f);
          Bx(fx[mSteel], m, V(0, 1.6f, 0), V(0.14f, 3.2f, 0.14f), 0.05f); Bx(fx[cWhite], m, V(0, 3.1f, -0.25f), V(1.8f, 1.1f, 0.06f), 0.03f);
          fx[cOrange].Lathe(At(m, V(0, 3.0f, -0.62f)), Torus(0.23f, 0.02f, 6), 16);
          Blk(-2.1f, -3.7f, 0.5f); }
        Bench(fx, V(-5.9f, 0, -8.0f), 90f); Blk(-5.9f, -8.0f, 0.8f);
        Stall(fx, V(5.2f, 0, -8.0f), -90f, aBlueWhite, new[] { cOrange, cWhite, cYellow }); Blk(5.2f, -8.0f, 1.4f);
        BikeRack(fx, V(5.8f, 0, -4.8f), -90f, 3); Blk(5.8f, -4.8f, 0.9f);
        S125Poster(fx, V(-5.5f, 0, -6.5f));
        S125PhotoPad(fx, V(0f, 0, -6.0f), mStone);
        fx.Flush();
    }

    static void S125Rooftop(S125Theme t)
    {
        var fx = VG("Furniture", false);
        S125Common(fx, t, true, false);
        Planter(fx, V(-6.0f, 0, -8.5f), 1.8f, 0.9f); Blk(-6.0f, -8.5f, 0.9f);
        Planter(fx, V(6.0f, 0, -8.0f), 1.8f, 0.9f); Blk(6.0f, -8.0f, 0.9f);
        foreach (var q in new[] { V(5.7f, 0, -12.5f), V(-5.6f, 0, -5.0f) }) { Pot(fx, q, 1.6f); Blk(q.x, q.z, 0.5f); }
        Bench(fx, V(5.9f, 0, -4.8f), -90f); Blk(5.9f, -4.8f, 0.8f);
        Stall(fx, V(-5.0f, 0, -13.0f), 90f, aTealWhite, new[] { cYellow, cOrange, cWhite }); Blk(-5.0f, -13.0f, 1.4f);
        S125Poster(fx, V(-5.5f, 0, -6.5f));
        S125PhotoPad(fx, V(0f, 0, -6.0f), mWoodDark);
        for (float z = -20.5f; z < -3f; z += 8f) { Bx(fx[mBrickTan], Matrix4x4.identity, V(-7.6f, 0.55f, z + 4f), V(0.5f, 1.1f, 0.5f), 0.04f); Bx(fx[mBrickTan], Matrix4x4.identity, V(7.6f, 0.55f, z + 4f), V(0.5f, 1.1f, 0.5f), 0.04f); }
        fx.Flush();
    }

    /// <summary>A notice board on a stand (PosterColumn) at p; the spot "poster" in streets125.json stands here.</summary>
    static void S125Poster(Group g, Vector3 p) { PosterColumn(g, p); Blk(p.x, p.z, 0.7f); }

    /// <summary>A small round pad with a standing picture frame (the photo spot): two posts and a bar.</summary>
    static void S125PhotoPad(Group g, Vector3 p, Material pad)
    {
        VDisc(g, pad, p, 1.5f); VRing(g, cYellow, p, 1.6f, 0.12f);
        var m = TR(p + V(0, 0, 1.3f), 0f);
        Bx(g[mWoodWhite], m, V(-1.0f, 1.0f, 0), V(0.12f, 2.0f, 0.12f), 0.03f); Bx(g[mWoodWhite], m, V(1.0f, 1.0f, 0), V(0.12f, 2.0f, 0.12f), 0.03f);
        Bx(g[mWoodWhite], m, V(0, 2.0f, 0), V(2.12f, 0.14f, 0.12f), 0.03f); Bx(g[cPink], m, V(0, 2.25f, 0), V(1.4f, 0.28f, 0.1f), 0.04f);
        for (int i = 0; i < 4; i++) g[i % 2 == 0 ? cYellow : cOrange].Ball(m.MultiplyPoint3x4(V(-0.5f + i * 0.34f, 2.25f, -0.07f)), Vector3.one * 0.12f, 6);
    }

    // ---------------------------------------------------------------- editor stills from the game camera's pose

    static void S125Shots(string id)
    {
        string outDir = Arg("-previewOut") ?? "Temp/street125";
        Directory.CreateDirectory(outDir);
        EditorSceneManager.OpenScene(S125Scenes + "Street125_" + id + ".unity", OpenSceneMode.Single);
        var cam = Camera.main;
        var follow = UnityEngine.Object.FindFirstObjectByType<FollowCamera>();
        var spawn = GameObject.Find("PlayerSpawn");
        int w = int.Parse(Arg("-previewW") ?? "1280"), h = w * 9 / 16;
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 2 };
        var poses = new List<(string name, Vector3 pos, Quaternion rot)>();
        poses.Add(("spawn", spawn.transform.position + follow.offset, follow.FollowRotation));
        string extra = Arg("-previewExtra");
        if (!string.IsNullOrEmpty(extra))
            foreach (string e in extra.Split(';'))
            {
                var f = e.Split(':'); if (f.Length < 3) continue;
                var at = V(float.Parse(f[1], System.Globalization.CultureInfo.InvariantCulture), 0, float.Parse(f[2], System.Globalization.CultureInfo.InvariantCulture));
                poses.Add((f[0], at + follow.offset, follow.FollowRotation));
            }
        foreach (var p in poses)
        {
            cam.transform.SetPositionAndRotation(p.pos, p.rot);
            cam.fieldOfView = 44f; cam.targetTexture = rt; cam.Render();
            RenderTexture.active = rt;
            var t = new Texture2D(w, h, TextureFormat.RGB24, false);
            t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply();
            File.WriteAllBytes(Path.Combine(outDir, "s125_editor_" + id + "_" + p.name + ".png"), t.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(t);
            RenderTexture.active = null; cam.targetTexture = null;
        }
        Debug.Log("WT_STREET125A_SHOTS " + id + " n=" + poses.Count);
    }

    // ---------------------------------------------------------------- where a gate can stand in a venue (open floor at the edge, reachable by the click walk)

    public static void Street125A_Probe() { Run("Street125A.Probe", () => { foreach (string one in (Arg("-venueId") ?? "coffee,records,rec,rooftop,club,theater,festival,arena").Split(',')) S125ProbeVenue(one.Trim()); }); }

    static void S125ProbeVenue(string id)
    {
        string name = char.ToUpperInvariant(id[0]) + id.Substring(1);
        var scene = EditorSceneManager.OpenScene(S125Scenes + "Place_" + name + "12.unity", OpenSceneMode.Single);
        var circles = new List<Vector3>(); var boxes = new List<Rect>(); Vector3 spawn = Vector3.zero; float bounds = 13.5f;
        foreach (var o in UnityEngine.Object.FindObjectsByType<Obstacle>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) if (o.enabled) circles.Add(new Vector3(o.transform.position.x, o.transform.position.z, o.radius));
        foreach (var k in UnityEngine.Object.FindObjectsByType<KeepOutBox>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) { var sc = k.transform.lossyScale; var c = k.transform.position; boxes.Add(new Rect(c.x - Mathf.Abs(sc.x) / 2f, c.z - Mathf.Abs(sc.z) / 2f, Mathf.Abs(sc.x), Mathf.Abs(sc.z))); }
        foreach (var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            if (t.name == "CrowdArea") { var sc = t.lossyScale; var c = t.position; boxes.Add(new Rect(c.x - Mathf.Abs(sc.x) / 2f, c.z - Mathf.Abs(sc.z) / 2f, Mathf.Abs(sc.x), Mathf.Abs(sc.z))); }
            if (t.name == "PlayerSpawn") spawn = t.position;
        }
        var pc = UnityEngine.Object.FindFirstObjectByType<PlayerController>(); if (pc != null) bounds = pc.bounds;
        float Clear(Vector3 p)
        {
            float best = 99f;
            foreach (var c in circles) best = Mathf.Min(best, Mathf.Max(0f, Mathf.Sqrt((p.x - c.x) * (p.x - c.x) + (p.z - c.y) * (p.z - c.y)) - c.z));
            foreach (var r in boxes) { float dx = Mathf.Max(r.xMin - p.x, 0f, p.x - r.xMax), dz = Mathf.Max(r.yMin - p.z, 0f, p.z - r.yMax); best = Mathf.Min(best, Mathf.Sqrt(dx * dx + dz * dz)); }
            return best;
        }
        bool Blocked(Vector3 p, float m) { return Clear(p) < m; }
        bool Reach(Vector3 goal) { bool ok; PathGrid.FindEscaping(spawn, goal, bounds, Blocked, PlayerController.PlanMargin, PlayerController.TightMargin, out ok); return ok; }
        var lines = new List<string>();
        var cands = new List<(float c, float x, float z)>();
        for (float x = -bounds + 0.5f; x <= bounds - 0.49f; x += 0.5f)
            for (float z = -bounds + 0.5f; z <= bounds - 0.49f; z += 0.5f)
            {
                if (Mathf.Abs(x) < bounds - 3f && Mathf.Abs(z) < bounds - 3f) continue;   // the outer 3 m only
                var p = V(x, 0, z); float c = Clear(p);
                if (c >= 1.3f) cands.Add((c, x, z));
            }
        // the best few on each of the four sides that the walk reaches
        foreach (string side in new[] { "W", "E", "N", "S" })
        {
            var ofSide = cands.Where(q => side == "W" ? q.x < -bounds + 3f : side == "E" ? q.x > bounds - 3f : side == "N" ? q.z > bounds - 3f : q.z < -bounds + 3f).OrderByDescending(q => q.c).ToList();
            int n = 0;
            foreach (var q in ofSide) { if (!Reach(V(q.x, 0, q.z))) continue; lines.Add("  " + side + " x=" + q.x.ToString("0.0") + " z=" + q.z.ToString("0.0") + " clear=" + q.c.ToString("0.0")); if (++n >= 6) break; }
        }
        // the candidates in the data file, when there is one
        string json = "Assets/StreamingAssets/streets125.json";
        if (File.Exists(json))
        {
            var d = WorldTour.World.Gameplay.Streets125.Parse(File.ReadAllText(json));
            var e = d.Find(id);
            if (e != null)
            {
                var g = e.gate.Position; var b = e.back.Position;
                lines.Add("  FILE gate " + g.x.ToString("0.0") + "," + g.z.ToString("0.0") + " clear=" + Clear(g).ToString("0.00") + " reach=" + Reach(g) + " blockedAtWalkMargin=" + Blocked(g, 0.5f));
                lines.Add("  FILE back " + b.x.ToString("0.0") + "," + b.z.ToString("0.0") + " clear=" + Clear(b).ToString("0.00") + " reach=" + Reach(b) + " blockedAtWalkMargin=" + Blocked(b, 0.5f));
            }
        }
        string text = "WT_STREET125A_PROBE " + id + " bounds=" + bounds + " spawn=" + spawn.x.ToString("0.0") + "," + spawn.z.ToString("0.0") + "\n" + string.Join("\n", lines);
        Debug.Log(text);
        File.AppendAllText("D:/repos/scratchbuild/streeta/logs/probe.txt", text + "\n");
    }

    /// <summary>VFade with the bank kept under Art125/Streets/A/Fade (VFade writes Venue12/Fade/&lt;id&gt;, which is a LIVE venue's folder: a street must never touch it).</summary>
    static void S125Fade()
    {
        var follow = UnityEngine.Object.FindFirstObjectByType<FollowCamera>();
        if (follow == null) { Debug.Log("WT_STREET125A_FADE no FollowCamera"); return; }
        follow.fadeWhenUnder = true;
        follow.fadeOnly = new[] { "Fade12_" };
        follow.fadeMaxWidth = 15f; follow.fadeMaxHeight = 20f;
        var fadeMats = new List<Material>(); int fadeable = 0;
        var townSets = UnityEngine.Object.FindFirstObjectByType<Town12Lighting>(FindObjectsInactive.Include);
        foreach (var r in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            if (r.gameObject.scene != s_VScene || !r.name.StartsWith("Fade12_", StringComparison.Ordinal)) continue;
            if (!FollowCamera.IsCandidate(r.bounds)) continue;
            fadeable++;
            foreach (Material m in r.sharedMaterials)
            {
                fadeMats.Add(m);
                if (townSets != null && m != null)
                    foreach (var set in townSets.materials)
                        if (set != null && set.dayPretty == m) { fadeMats.Add(set.nightPretty); fadeMats.Add(set.dayFast); fadeMats.Add(set.nightFast); }
            }
        }
        follow.fadeOccluders = fadeable > 0;
        if (fadeable > 0)
        {
            var skipped = new List<string>();
            Folder(A125Fade + "/" + s_V.id);
            follow.fadeBank = FadeBankBuilder.BuildBank(fadeMats, A125Fade + "/" + s_V.id, A125Fade + "/" + s_V.id + "_FadeBank.asset", skipped);
            Debug.Log("WT_STREET125A_FADE " + s_V.id + " fadeable=" + fadeable + " twins=" + follow.fadeBank.twins.Length + " skipped=" + (skipped.Count > 0 ? string.Join(",", skipped) : "0"));
        }
        else Debug.Log("WT_STREET125A_FADE " + s_V.id + " fadeable=0");
    }

    /// <summary>Vertices by group (the mesh name without its number and material) in the street scene: WT_STREET125A_VERTS <id> group=verts ...</summary>
    static void S125VertReport(string id)
    {
        var by = new Dictionary<string, int>();
        foreach (var mf in UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (mf.gameObject.scene != s_VScene || mf.sharedMesh == null) continue;
            string n = mf.sharedMesh.name; if (n.StartsWith("t12_", StringComparison.Ordinal)) n = n.Substring(4);
            var parts = n.Split('_'); string k = parts[0] + (parts.Length > 1 ? "_" + parts[1] : "");
            k = System.Text.RegularExpressions.Regex.Replace(k, @"\d+", "");
            int c; by.TryGetValue(k, out c); by[k] = c + mf.sharedMesh.vertexCount;
        }
        Debug.Log("WT_STREET125A_VERTS " + id + " " + string.Join(" ", by.OrderByDescending(kv => kv.Value).Take(14).Select(kv => kv.Key + "=" + kv.Value).ToArray()));
    }

    /// <summary>The time each street plays in (ONE baked look per street, to keep the download small): records and rooftop at night, coffee and rec by day.</summary>
    static bool S125NightOf(string id) { return id == "records" || id == "rooftop"; }

    /// <summary>One bake, at time k (0 day, 2 night): the lightmaps stay the scene's own (no extra sets, no extra reflection cubemaps), and the Town12Lighting keeps only that time.</summary>
    static void S125Bake(Rig rig, int k)
    {
        Lightmapping.lightingSettings = S125Settings();
        var t0 = DateTime.Now;
        if (rig.probe != null) { rig.comp.probe = null; UnityEngine.Object.DestroyImmediate(rig.probe.gameObject); rig.probe = null; }   // no reflection probe: a street is lit by its lightmap and the sky
        SetTime(rig, k);
        if (!Lightmapping.Bake()) throw new Exception("bake failed");
        if (k == 2)
        {
            // the lights stay as at night, but the renderers go back to their DAY materials: Town12Lighting puts the time's own material (and the fast twin on a low quality tier) on at run time
            foreach (var r in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var m = r.sharedMaterials; bool changed = false;
                for (int i = 0; i < m.Length; i++)
                {
                    if (m[i] == null) continue;
                    foreach (var set in s_Sets) if (set.nightPretty != null && m[i] == set.nightPretty) { m[i] = set.dayPretty; changed = true; break; }
                }
                if (changed) r.sharedMaterials = m;
            }
        }
        var ts = rig.comp.times[k];
        ts.data = null; ts.reflect = null;
        rig.comp.times = new[] { ts };
        EditorUtility.SetDirty(rig.comp);
        AssetDatabase.SaveAssets();
        Debug.Log("WT_STREET125A_BAKE " + s_V.id + " time=" + ts.name + " " + (DateTime.Now - t0).TotalSeconds.ToString("0") + " s, lightmaps " + LightmapSettings.lightmaps.Length);
    }

    /// <summary>A cheap backdrop building: a plain box, a roof slab and one dark window band per floor (about 150 vertices; VFiller is 4000 to 10000).</summary>
    static void S125Block(string name, Vector3 p, float yaw, float w, int floors, Material wall, Material roof, float d)
    {
        var g = new Group("Fx_" + name, Node("Fx_" + name, s_Root), true, 0.35f) { meshOut = s_V.mesh };
        var m = TR(p, yaw);
        float h = 3.4f + Mathf.Max(1, floors) * 2.9f;
        Bx(g[wall], m, V(0, h / 2f, d / 2f), V(w, h, d), 0f, 0);
        Bx(g[roof], m, V(0, h + 0.2f, d / 2f), V(w + 0.5f, 0.4f, d + 0.5f), 0f, 0);
        for (int f = 0; f < Mathf.Max(1, floors); f++) Bx(g[mGlassWinB], m, V(0, 3.4f + f * 2.9f + 0.4f, -0.02f), V(w - 1.4f, 1.3f, 0.05f), 0f, 0);
        g.Flush();
    }

    /// <summary>A cheap street front (a box with window bands, a shop window, a door, an awning and a sign, about 1500 vertices; VFront is about 15000). The store keeps the full VFront.</summary>
    static void S125Front(string name, Vector3 p, float yaw, S125Theme t, int i, string text, int floors, bool east, bool store = false)
    {
        var g = new Group("Fx_" + name, Node("Fx_" + name, s_Root), true, 0.45f) { meshOut = s_V.mesh };
        var m = TR(p, yaw);
        float w = 7.6f, d = 6f, gf = 3.3f, fh = 2.9f, top = gf + floors * fh;
        Material wall = t.walls[(i * 2 + (east ? 3 : 0)) % t.walls.Length], roof = t.roofs[(i + (east ? 1 : 0)) % t.roofs.Length], frame = t.frames[(i + (east ? 1 : 0)) % t.frames.Length], door = store ? mWoodRed : t.frames[(i + (east ? 3 : 2)) % t.frames.Length];
        Bx(g[wall], m, V(0, top / 2f, d / 2f), V(w, top, d), 0f, 0);
        Bx(g[roof], m, V(0, top + 0.2f, d / 2f), V(w + 0.5f, 0.4f, d + 0.5f), 0f, 0);
        Bx(g[mTrimWhite], m, V(-1.0f, 1.5f, -0.03f), V(4.2f, 2.2f, 0.08f), 0f, 0);
        Bx(g[mGlassWinB], m, V(-1.0f, 1.5f, -0.08f), V(3.9f, 1.9f, 0.04f), 0f, 0);
        Bx(g[door], m, V(2.5f, 1.1f, -0.05f), V(1.3f, 2.2f, 0.1f), 0f, 0);
        for (int f = 0; f < floors; f++)
            foreach (float x in new[] { -2.4f, 0f, 2.4f })
            {
                Bx(g[frame], m, V(x, gf + fh * f + fh / 2f, -0.03f), V(1.4f, 1.6f, 0.08f), 0f, 0);
                Bx(g[mGlassWinB], m, V(x, gf + fh * f + fh / 2f, -0.08f), V(1.1f, 1.3f, 0.04f), 0f, 0);
            }
        Awning(g, m, -3.1f, 1.0f, 3.1f, 1.2f, 0.7f, store ? t.awns[0] : t.awns[(i + (east ? 2 : 0)) % t.awns.Length]);
        if (!string.IsNullOrEmpty(text)) SignBoard(g, g.parent, m, 0f, top + 0.45f, 3.0f, 0.5f, t.board ?? cWhite, mTrimCream, text, t.ink, 0.15f);
        g.Flush();
    }

    /// <summary>The street's own lighting settings (a copy of the town's, small lightmap): Town12.lighting itself stays as the venues have it.</summary>
    static LightingSettings S125Settings()
    {
        var shared = Settings();
        string path = A125Light + "/street125.lighting";
        Folder(A125Light);
        var s = AssetDatabase.LoadAssetAtPath<LightingSettings>(path);
        if (s == null) { s = UnityEngine.Object.Instantiate(shared); s.name = "street125"; AssetDatabase.CreateAsset(s, path); }
        s.lightmapResolution = 3f; s.lightmapMaxSize = 256; s.lightmapPadding = 2;
        EditorUtility.SetDirty(s);
        return s;
    }
}
