// Phase 12.3 (V12A): the venue kit and the coffee street, records and rec center in the new look. A PARTIAL of Town12Builder, so it reuses the town's kit
// (materials, Group, Shell, Window, Awning, SignBoard, roofs, trees, lamps, benches, stalls, string lights, the lighting rig and its bakes).
//
//   Unity.exe -batchmode -projectPath world_tour_unity -buildTarget WebGL -executeMethod Town12Builder.Coffee12      [-noBake]
//   Unity.exe ... -executeMethod Town12Builder.Records12   |   Town12Builder.Rec12   |   Town12Builder.Venue12Shots -venueId coffee -previewOut <dir>
//
// Method (brief 12.3): the new scene Place_<X>12.unity is a COPY of the live Place_<X>.unity; every visible old thing under "World" is deleted except what the
// gameplay needs (Obstacle blockers, HeightZone, stage Spot lights ...), then the street is rebuilt in the town's look; the contract (PlayerSpawn, StageSpot,
// CrowdArea, ExitSpot, Crew_n, doors, Player, Riff, camera, WorldPlace) stays exactly as the live scene has it.
// Meshes: Art12/Venue12/Meshes/<id>; lighting sets: Art12/Venue12/Lighting/<id>; the scene's own bake is in Scenes/Place_<X>12/.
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
using static Slice12Kit;

public static partial class Town12Builder
{
    const string V12 = Root + "/Venue12", V12Meshes = V12 + "/Meshes", V12Light = V12 + "/Lighting", V12Fade = V12 + "/Fade";

    public static void Coffee12() { Run("Town12Builder.Coffee12", () => BuildVenue("coffee")); }
    public static void Records12() { Run("Town12Builder.Records12", () => BuildVenue("records")); }
    public static void Rec12() { Run("Town12Builder.Rec12", () => BuildVenue("rec")); }
    public static void Venue12Shots() { Run("Town12Builder.Venue12Shots", () => { foreach (string one in (Arg("-venueId") ?? "coffee").Split(',')) VenueShots(one.Trim()); }); }
    /// <summary>All three venues in one Editor run (each: copy of the live scene, rebuild, three bakes, fade bank, meshes made non-readable).</summary>
    public static void All12() { Run("Town12Builder.All12", () => { foreach (string id in new[] { "coffee", "records", "rec" }) BuildVenue(id); }); }

    sealed class VSpec
    {
        public string id, live, path, mesh, light;
        public Vector3 sunEuler = new Vector3(24f, 68f, 0f);
        public float sunIntensity = 3.2f;
        public Color sunColor = new Color(1f, 0.7f, 0.42f);
        public int seed = 12;
    }
    static VSpec s_V;
    static Scene s_VScene;

    static VSpec VSpecOf(string id)
    {
        string name = char.ToUpperInvariant(id[0]) + id.Substring(1);
        var s = new VSpec { id = id, live = "Assets/World/Scenes/Place_" + name + ".unity", path = "Assets/World/Scenes/Place_" + name + "12.unity", mesh = V12Meshes + "/" + id, light = V12Light + "/" + id };
        switch (id)
        {
            case "coffee": s.sunEuler = new Vector3(40f, 24f, 0f);   // from the south: the west column no longer shades the crew at x -9 (world_sweep decal_dark)
                 s.sunIntensity = 3.1f; s.sunColor = new Color(1f, 0.78f, 0.52f); s.seed = 31; break;
            case "records": s.sunEuler = new Vector3(40f, 48f, 0f); s.sunIntensity = 2.9f; s.sunColor = new Color(1f, 0.86f, 0.68f); s.seed = 32; break;
            case "rec": s.sunEuler = new Vector3(30f, 64f, 0f); s.sunIntensity = 3.2f; s.sunColor = new Color(1f, 0.74f, 0.46f); s.seed = 33; break;
        }
        return s;
    }

    static Group VG(string name, bool lm = true, float lmScale = 0.6f, bool shadows = true)
    {
        return new Group(name, Node(name, s_Root), lm, lmScale) { meshOut = s_V.mesh, shadows = shadows };
    }

    // ---------- materials of the venues (registered like the town's, so the night and fast twins follow) ----------

    static Material vRose, vMint, vPinkStripe, vCream, vCarRed, vCarBlue, vCarYellow, vCarTeal, vChalk;

    static void VMaterials()
    {
        vRose = Reg(Pbr("t12_wood_rose", "wood", Hex("#f58fb2"), 2f, 0.8f));
        vMint = Reg(Pbr("t12_wood_mint", "wood", Hex("#7fd1b3"), 2f, 0.8f));
        vPinkStripe = Reg(Pbr("t12_awn_pinkcream", "linen", Color.white, 1f, 0.8f, 0.8f, null, "awning_stripes_albedo"));
        vCream = Reg(Pbr("t12_plaster_cream", "plaster2", Hex("#f7e6cf"), 3f, 0.8f));
        vCarRed = C("car_red", "#d9484d", 0.8f, 0.15f);
        vCarBlue = C("car_blue", "#3f78d8", 0.8f, 0.15f);
        vCarYellow = C("car_yellow", "#ffc928", 0.8f, 0.15f);
        vCarTeal = C("car_teal", "#2f9c97", 0.8f, 0.15f);
        vChalk = C("chalk", "#2b3a36", 0.2f);
    }

    // ---------- begin: statics, materials, the copy of the live scene, the old art removed ----------

    static void VenueBegin(VSpec s)
    {
        s_V = s;
        Dirs();
        foreach (var d in new[] { T12, V12, V12Meshes, V12Light, V12Fade, SetOut }) Folder(d);
        AssetDatabase.Refresh();
        ImportTownTextures();
        s_MeshNames.Clear(); s_NoTangents.Clear(); s_Verts = 0; s_Renderers = 0; s_Signs = 0; s_Far = false; s_Marks.Clear(); s_Lamps.Clear(); s_Windows.Clear(); s_Bulbs.Clear();
        s_Rng = new System.Random(s.seed); s_Look = new System.Random(s.seed + 1200);
        s_LeafAlb = null; s_LeafNrm = null; s_SoloTrees = 0; s_SoloHouses = 0; s_HillLeaves = false; s_Benches.Clear(); s_Chairs.Clear(); s_Stalls.Clear(); s_SignFont = null; s_HedgeSeg = 0;
        if (AssetDatabase.LoadAssetAtPath<Texture>(GoldenHdr) == null) throw new Exception("missing " + GoldenHdr);
        if (AssetDatabase.IsValidFolder(s.mesh)) AssetDatabase.DeleteAsset(s.mesh);
        if (AssetDatabase.IsValidFolder(s.light)) AssetDatabase.DeleteAsset(s.light);
        Folder(s.mesh); Folder(s.light);
        MakeMaterials();
        VMaterials();
        AssetDatabase.SaveAssets();

        if (!File.Exists(s.live)) throw new Exception("missing the live scene " + s.live);
        if (File.Exists(s.path)) AssetDatabase.DeleteAsset(s.path);
        string lightFolder = s.path.Substring(0, s.path.Length - ".unity".Length);
        if (AssetDatabase.IsValidFolder(lightFolder)) AssetDatabase.DeleteAsset(lightFolder);
        if (!AssetDatabase.CopyAsset(s.live, s.path)) throw new Exception("could not copy " + s.live);
        s_VScene = EditorSceneManager.OpenScene(s.path, OpenSceneMode.Single);
        VPrune();
        s_Root = Node("Venue12World");
    }

    /// <summary>Removes every old-style visual under "World" (and the old sun and post volume). Kept: anything with an Obstacle, KeepOutZone or HeightZone, the stage spot lights, and their parents.</summary>
    static void VPrune()
    {
        var kept = new List<string>(); int removed = 0;
        Transform world = null;
        foreach (var r in s_VScene.GetRootGameObjects()) if (r.name == "World") world = r.transform;
        if (world == null) throw new Exception("no World root in " + s_V.live);
        bool Keeper(Transform t)
        {
            if (t.GetComponent<Obstacle>() != null || t.GetComponent<KeepOutZone>() != null || t.GetComponent<HeightZone>() != null) return true;
            if (t.name.StartsWith("Spot") && t.childCount > 0) return true;
            if (t.GetComponent<Animator>() != null) return true;   // posed people (the judges, fans) stay
            return false;
        }
        bool Walk(Transform t, int depth)
        {
            bool any = Keeper(t);
            var kids = new List<Transform>(); foreach (Transform c in t) kids.Add(c);
            foreach (var c in kids)
            {
                if (Walk(c, depth + 1)) any = true;
                else { removed++; UnityEngine.Object.DestroyImmediate(c.gameObject); }
            }
            if (any && depth <= 2) kept.Add(new string(' ', depth * 2) + t.name);
            return any;
        }
        var top = new List<Transform>(); foreach (Transform c in world) top.Add(c);
        foreach (var c in top) if (!Walk(c, 1)) { removed++; UnityEngine.Object.DestroyImmediate(c.gameObject); }
        // the old sun, volume and sky stay out: the venue's own rig replaces them
        foreach (var r in s_VScene.GetRootGameObjects())
        {
            var l = r.GetComponent<Light>();
            if (r.name == "Sun" || (l != null && l.type == LightType.Directional)) UnityEngine.Object.DestroyImmediate(r);
            else if (r.name == "Post Volume") UnityEngine.Object.DestroyImmediate(r);
        }
        Debug.Log("WT_VENUE12_PRUNE " + s_V.id + " removed=" + removed + " kept=[" + string.Join(" | ", kept) + "]");
    }

    // ---------- ground helpers ----------

    static void VBand(Group g, Material m, Vector3 a, Vector3 b, float w, float y = 0.008f, float h = 0.016f)
    {
        Vector3 d = b - a; float len = d.magnitude; if (len < 0.05f) return;
        g[m].Box(Matrix4x4.TRS((a + b) / 2f + V(0, y, 0), Quaternion.LookRotation(d / len), Vector3.one), V(w, h, len), 0.003f, 0, 1);
    }

    static void VDisc(Group g, Material m, Vector3 c, float r, float y = 0.004f) { g[m].Lathe(c + V(0, y, 0), new[] { V2(0, 0), V2(r, 0), V2(r, 0.012f), V2(0, 0.012f) }, 28); }

    static void VRing(Group g, Material m, Vector3 c, float r, float w, float y = 0.028f)
    {
        g[m].Lathe(c + V(0, y, 0), new[] { V2(r - w / 2f, 0), V2(r + w / 2f, 0), V2(r + w / 2f, 0.012f), V2(r - w / 2f, 0.012f) }, 40);
    }

    static void VKerb(Group g, float z, float x0, float x1, float gap0, float gap1)
    {
        g[mCurb].Box(V((x0 + gap0) / 2f, 0.075f, z), V(gap0 - x0, 0.15f, 0.3f), 0.04f, 0, 2);
        g[mCurb].Box(V((gap1 + x1) / 2f, 0.075f, z), V(x1 - gap1, 0.15f, 0.3f), 0.04f, 0, 2);
        g[mCurb].Box(V((gap0 + gap1) / 2f, 0.02f, z), V(gap1 - gap0, 0.05f, 0.3f), 0.02f, 0, 1);
    }

    static void VManhole(Group g, Vector3 p)
    {
        g[cGrey].Lathe(p + V(0, 0.016f, 0), new[] { V2(0.42f, 0), V2(0, 0) }, 18);
        g[mIron].Lathe(p + V(0, 0.018f, 0), Torus(0.38f, 0.02f, 4), 18);
        Mark(p, 1.2f);
    }

    // ---------- buildings ----------

    /// <summary>A shop-front building on the street: Shell (bay, door, upper windows), cornice, roof, chimney, awning and a sign board. Front frame at <paramref name="p"/>, front facing -z turned by yaw.</summary>
    static void VFront(string name, Vector3 p, float yaw, float w, int floors, Material wall, Material roof, Material frame, Material door, Material awning, string sign, Color ink, Material board, bool gable = true, float d = 9f, float doorX = 0f)
    {
        var g = new Group("Fx_" + name, Node("Fx_" + name, s_Root), true, 0.45f) { meshOut = s_V.mesh };
        var bm = TR(p, yaw);
        float gf = 4.0f, fh = 3.0f;
        float top = Shell(g, bm, w, d, gf, floors, fh, wall, mTrimWhite, frame, door, doorX, null, null, true, 0, false);
        if (gable) { Cornice(g, bm, w, top + 0.1f, d, mTrimWhite); GableX(g, bm, -w / 2f, w / 2f, 0.2f, d - 0.2f, top + 0.3f, 32f, 0.35f, roof, wall); Chimney(g, bm, w * 0.3f, d * 0.55f, top + 1.2f, 2.0f, wall); }
        else { FillerTop(g, bm, p, w, d, top, wall); }
        if (awning != null) Awning(g, bm, -w / 2f + 0.5f, w / 2f - 0.5f, gf - 0.15f, 1.5f, 0.8f, awning);
        if (!string.IsNullOrEmpty(sign)) SignBoard(g, g.parent, bm, doorX, gf + 0.55f, Mathf.Min(w - 2f, 4f), 0.6f, board ?? cWhite, mTrimCream, sign, ink);
        g.Flush();
    }

    /// <summary>A plain town building behind or beside (no sign): body, windows, a roof.</summary>
    static void VFiller(string name, Vector3 p, float yaw, float w, int floors, Material wall, Material roof, bool shop = true, float d = 9f)
    {
        var g = new Group("Fx_" + name, Node("Fx_" + name, s_Root), true, 0.35f) { meshOut = s_V.mesh };
        Filler(g, p, yaw, w, floors, wall, roof, shop, d);
        g.Flush();
    }

    // ---------- a car: rounded body, glass, wheels, lamps ----------

    static void VCar(string name, Vector3 p, float yaw, Material body, bool taxi)
    {
        var g = new Group("Fade12_" + name, Node("Fade12_" + name, s_Root), false) { meshOut = s_V.mesh };
        var m = TR(p, yaw);
        Bx(g[body], m, V(0, 0.62f, 0), V(1.8f, 0.64f, 4.3f), 0.26f, 3);
        Bx(g[body], m, V(0, 1.2f, -0.2f), V(1.58f, 0.62f, 2.3f), 0.3f, 3);
        Bx(g[mGlassWinB], m, V(0.8f, 1.22f, -0.2f), V(0.04f, 0.4f, 2.0f), 0.02f);
        Bx(g[mGlassWinB], m, V(-0.8f, 1.22f, -0.2f), V(0.04f, 0.4f, 2.0f), 0.02f);
        BxR(g[mGlassWinB], m, V(0, 1.2f, 0.99f), V(-24f, 0, 0), V(1.3f, 0.5f, 0.05f), 0.02f);
        BxR(g[mGlassWinB], m, V(0, 1.2f, -1.39f), V(24f, 0, 0), V(1.3f, 0.46f, 0.05f), 0.02f);
        Bx(g[mSteel], m, V(0, 0.32f, 2.1f), V(1.7f, 0.2f, 0.18f), 0.07f);
        Bx(g[mSteel], m, V(0, 0.32f, -2.1f), V(1.7f, 0.2f, 0.18f), 0.07f);
        foreach (float s in new[] { -0.62f, 0.62f }) { g[mLantern].Ball(m.MultiplyPoint3x4(V(s, 0.74f, 2.16f)), V(0.24f, 0.18f, 0.1f), 8); g[cRed].Ball(m.MultiplyPoint3x4(V(s, 0.78f, -2.16f)), V(0.22f, 0.14f, 0.08f), 8); }
        foreach (float z in new[] { -1.35f, 1.35f })
            foreach (float s in new[] { -0.9f, 0.9f })
            {
                g[cTyre].Lathe(At(m, V(s, 0.34f, z), V(0, 0, 90)), Torus(0.22f, 0.12f, 8), 16);
                g[mSteel].Lathe(At(m, V(s, 0.34f, z), V(0, 0, 90)), Cyl(0.15f, 0.2f, -0.1f), 10);
            }
        if (taxi)
        {
            Bx(g[cWhite], m, V(0, 1.66f, -0.2f), V(0.7f, 0.2f, 0.34f), 0.06f);
            for (int i = 0; i < 8; i++) Bx(g[i % 2 == 0 ? cBlack : cWhite], m, V(0, 0.9f, -1.7f + i * 0.5f), V(1.84f, 0.1f, 0.25f), 0.01f, 0);
        }
        Mark(p, 2.4f);
        g.FlushAs("Fade12_" + name);
    }

    // ---------- the lighting rig (the town's), probes and reflection for the venue's own size ----------

    static Rig VLighting(float x0, float x1, float z0, float z1, float ymax = 3.4f)
    {
        var rig = MakeLighting();
        rig.sun.transform.rotation = Quaternion.Euler(s_V.sunEuler); rig.sun.color = s_V.sunColor; rig.sun.intensity = s_V.sunIntensity;
        var lpg = UnityEngine.Object.FindFirstObjectByType<LightProbeGroup>();
        var pts = new List<Vector3>();
        for (float x = x0; x <= x1 + 0.01f; x += 3f)
            for (float z = z0; z <= z1 + 0.01f; z += 3f)
                foreach (float y in new[] { 0.6f, 2.4f }) pts.Add(V(x, y, z));
        lpg.probePositions = pts.ToArray();
        rig.probe.transform.position = V((x0 + x1) / 2f, 3f, (z0 + z1) / 2f);
        rig.probe.size = V(x1 - x0 + 60f, 40f, z1 - z0 + 60f);
        // the venue's own look keeps its fog (linear, like the town) but starts nearer the lens
        RenderSettings.fogStartDistance = 40f; RenderSettings.fogEndDistance = 260f;
        var cam = Camera.main;
        if (cam != null) { cam.clearFlags = CameraClearFlags.Skybox; cam.farClipPlane = 400f; var d = cam.GetUniversalAdditionalCameraData(); d.renderPostProcessing = true; }
        return rig;
    }

    static void VBake(Rig rig)
    {
        string name = s_V.id;
        Lightmapping.lightingSettings = Settings();
        foreach (int k in new[] { 2, 1 })
        {
            string label = k == 2 ? "night" : "sunset";
            var t0 = DateTime.Now;
            SetTime(rig, k);
            if (!Lightmapping.Bake()) throw new Exception(label + " bake failed");
            string nd = s_V.light + "/" + label;
            Folder(nd);
            var data = ScriptableObject.CreateInstance<Slice12NightData>();
            var maps = new List<Texture2D>();
            for (int i = 0; i < LightmapSettings.lightmaps.Length; i++)
            {
                string src = AssetDatabase.GetAssetPath(LightmapSettings.lightmaps[i].lightmapColor);
                string dst = nd + "/" + label + "_lightmap_" + i + Path.GetExtension(src);
                if (!AssetDatabase.CopyAsset(src, dst)) throw new Exception("copy " + src);
                maps.Add(AssetDatabase.LoadAssetAtPath<Texture2D>(dst));
            }
            data.lightmaps = maps.ToArray();
            var lp = LightmapSettings.lightProbes;
            if (lp != null)
            {
                var sh = lp.bakedProbes;
                data.probeCount = sh.Length; data.probes = new float[sh.Length * 27];
                for (int i = 0; i < sh.Length; i++) Slice12Lighting.ToFloats(sh[i], data.probes, i * 27);
            }
            data.ambient = new float[27];
            Slice12Lighting.ToFloats(RenderSettings.ambientProbe, data.ambient, 0);
            string rsrc = rig.probe.bakedTexture != null ? AssetDatabase.GetAssetPath(rig.probe.bakedTexture) : null;
            Cubemap reflect = null;
            if (!string.IsNullOrEmpty(rsrc)) { string rdst = nd + "/" + label + "_reflection" + Path.GetExtension(rsrc); if (AssetDatabase.CopyAsset(rsrc, rdst)) reflect = AssetDatabase.LoadAssetAtPath<Cubemap>(rdst); }
            AssetDatabase.CreateAsset(data, nd + "/V12_" + name + "_" + label + ".asset");
            rig.comp.times[k].data = data; rig.comp.times[k].reflect = reflect;
            Debug.Log("WT_VENUE12 " + name + " " + label + " bake " + (DateTime.Now - t0).TotalSeconds.ToString("0") + " s, lightmaps " + LightmapSettings.lightmaps.Length + ", probes " + data.probeCount);
        }
        var t1 = DateTime.Now;
        SetTime(rig, 0);
        if (!Lightmapping.Bake()) throw new Exception("day bake failed");
        Debug.Log("WT_VENUE12 " + name + " day bake " + (DateTime.Now - t1).TotalSeconds.ToString("0") + " s, lightmaps " + LightmapSettings.lightmaps.Length);
        EditorUtility.SetDirty(rig.comp);
        AssetDatabase.SaveAssets();
    }

    static void VFinishMeshes()
    {
        int n = 0, plain = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:Mesh", new[] { s_V.mesh }))
        {
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(AssetDatabase.GUIDToAssetPath(guid));
            if (mesh == null) continue;
            if (s_NoTangents.Contains(mesh.name) && mesh.tangents.Length > 0) { mesh.tangents = null; plain++; }
            var so = new SerializedObject(mesh);
            so.FindProperty("m_IsReadable").boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();
            MeshUtility.SetMeshCompression(mesh, mesh.bounds.size.x > 60f || mesh.bounds.size.z > 60f ? ModelImporterMeshCompression.Low : ModelImporterMeshCompression.Medium);
            EditorUtility.SetDirty(mesh);
            n++;
        }
        AssetDatabase.SaveAssets();
        Debug.Log("WT_VENUE12_MESHES " + s_V.id + " nonreadable=" + n + " tangents_dropped=" + plain);
    }

    static void VSave()
    {
        EditorSceneManager.MarkSceneDirty(s_VScene);
        if (!EditorSceneManager.SaveScene(s_VScene, s_V.path)) throw new Exception("could not save " + s_V.path);
        if (File.ReadAllText(s_V.path).Contains("--- !u!115 ")) throw new Exception(s_V.path + " has an embedded MonoScript");
    }

    /// <summary>lead (12P): one lamp post as an object of its own, Fade12_Lamp_&lt;where&gt;_NN, beside the group <paramref name="fx"/> (VEN12D's rec pattern).</summary>
    static void SoloLamp(Group fx, Vector3 p, string where, int n)
    {
        var lg = new Group("lamp", fx.parent, false) { meshOut = fx.meshOut };
        Lamp(lg, p);
        lg.FlushAs("Fade12_Lamp_" + where + "_" + n.ToString("00"));
    }

    /// <summary>Fade wiring like Hub12Wiring: the follow camera fades only the Fade12_ objects (trees, cars, kiosks), each with a transparent twin of its materials.</summary>
    static void VFade()
    {
        var follow = UnityEngine.Object.FindFirstObjectByType<FollowCamera>();
        if (follow == null) { Debug.Log("WT_VENUE12_FADE no FollowCamera"); return; }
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
            Folder(V12Fade + "/" + s_V.id);
            follow.fadeBank = FadeBankBuilder.BuildBank(fadeMats, V12Fade + "/" + s_V.id, V12Fade + "/" + s_V.id + "_FadeBank.asset", skipped);
            Debug.Log("WT_VENUE12_FADE " + s_V.id + " fadeable=" + fadeable + " twins=" + follow.fadeBank.twins.Length + " skipped=" + (skipped.Count > 0 ? string.Join(",", skipped) : "0"));
        }
        else Debug.Log("WT_VENUE12_FADE " + s_V.id + " fadeable=0");
    }

    // ---------- the build driver ----------

    static void BuildVenue(string id)
    {
        var s = VSpecOf(id);
        VenueBegin(s);
        Rig rig;
        switch (id)
        {
            case "coffee": VCoffee(); rig = VLighting(-16f, 16f, -15f, 15f); break;
            case "records": VRecords(); rig = VLighting(-16f, 16f, -15f, 15f); break;
            case "rec": VRec(); rig = VLighting(-16f, 16f, -15f, 15f); break;
            default: throw new Exception("unknown venue " + id);
        }
        WideCastersOff();
        VDensity();
        VSave();
        if (!Flag("-noBake")) { VBake(rig); VSave(); }
        VFade();
        VSave();
        VFinishMeshes();
        Debug.Log("WT_VENUE12_BUILD " + id + " verts=" + s_Verts + " renderers=" + s_Renderers + " lamps=" + s_Lamps.Count + " signs=" + s_Signs + " bulbs=" + s_Bulbs.Count);
    }

    /// <summary>The empty-square count (brief section A): 4 m squares of the walkable ground and the camera frame with nothing on them.</summary>
    static void VDensity()
    {
        int cells = 0, empty = 0; var list = new List<string>();
        for (float x = -16f; x < 16f; x += 4f)
            for (float z = -16f; z < 16f; z += 4f)
            {
                cells++;
                if (Empty(x, z)) { empty++; list.Add("(" + x + "," + z + ")"); }
            }
        Debug.Log("WT_VENUE12_DENSITY " + s_V.id + " cells=" + cells + " empty=" + empty + (empty > 0 ? " at " + string.Join(" ", list) : ""));
    }

    // ---------- editor stills from the game camera's pose (framing checks) ----------

    static void VenueShots(string id)
    {
        var s = VSpecOf(id);
        string outDir = Arg("-previewOut") ?? "Temp/venue12";
        Directory.CreateDirectory(outDir);
        EditorSceneManager.OpenScene(s.path, OpenSceneMode.Single);
        var cam = Camera.main;
        var follow = UnityEngine.Object.FindFirstObjectByType<FollowCamera>();
        var spawn = GameObject.Find("PlayerSpawn");
        int w = int.Parse(Arg("-previewW") ?? "1280"), h = w * 9 / 16;
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 2 };
        var poses = new List<(string name, Vector3 pos, Quaternion rot)>();
        Vector3 sp = spawn.transform.position;
        poses.Add(("spawn", sp + follow.offset, follow.FollowRotation));
        string extra = Arg("-previewExtra");   // "name:px:pz" = the game camera over a player standing at x z
        if (!string.IsNullOrEmpty(extra))
            foreach (string e in extra.Split(';'))
            {
                var f = e.Split(':'); if (f.Length < 3) continue;
                var at = V(float.Parse(f[1], System.Globalization.CultureInfo.InvariantCulture), 0, float.Parse(f[2], System.Globalization.CultureInfo.InvariantCulture));
                poses.Add((f[0], at + follow.offset, follow.FollowRotation));
            }
        void Snap(string name, Vector3 pos, Quaternion rot)
        {
            cam.transform.SetPositionAndRotation(pos, rot);
            cam.fieldOfView = 44f; cam.targetTexture = rt; cam.Render();
            RenderTexture.active = rt;
            var t = new Texture2D(w, h, TextureFormat.RGB24, false);
            t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply();
            File.WriteAllBytes(Path.Combine(outDir, "v12_editor_" + id + "_" + name + ".png"), t.EncodeToPNG());
            var px = t.GetPixels(); double r = 0, gg = 0, bb = 0; foreach (var c in px) { r += c.r; gg += c.g; bb += c.b; }
            Debug.Log("WT_VENUE12_SHOT " + name + " mean rgb " + (r / px.Length).ToString("0.00") + " " + (gg / px.Length).ToString("0.00") + " " + (bb / px.Length).ToString("0.00"));
            UnityEngine.Object.DestroyImmediate(t);
            RenderTexture.active = null; cam.targetTexture = null;
        }
        foreach (var p in poses) Snap(p.name, p.pos, p.rot);
        if (Flag("-diag"))
        {
            var vol = UnityEngine.Object.FindFirstObjectByType<Volume>();
            Debug.Log("WT_VENUE12_DIAG volumeProfile=" + (vol != null && vol.sharedProfile != null ? vol.sharedProfile.name + " comps=" + vol.sharedProfile.components.Count : "none") + " lightmaps=" + LightmapSettings.lightmaps.Length
                + " probes=" + (LightmapSettings.lightProbes != null ? LightmapSettings.lightProbes.count : 0) + " ambient=" + RenderSettings.ambientMode + " intensity=" + RenderSettings.ambientIntensity + " sun=" + (RenderSettings.sun != null ? RenderSettings.sun.name + " " + RenderSettings.sun.intensity : "none")
                + " fog=" + RenderSettings.fog + " " + RenderSettings.fogColor + " skybox=" + (RenderSettings.skybox != null ? RenderSettings.skybox.name : "none"));
            foreach (var l in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) if (l.type == LightType.Directional) Debug.Log("WT_VENUE12_DIAG activeDirectional " + l.name + " " + l.intensity + " " + l.color);
            if (vol != null) vol.enabled = false; Snap("d1_nopost", poses[0].pos, poses[0].rot); if (vol != null) vol.enabled = true;
            var maps = LightmapSettings.lightmaps; LightmapSettings.lightmaps = new LightmapData[0]; Snap("d2_nolightmaps", poses[0].pos, poses[0].rot); LightmapSettings.lightmaps = maps;
            var lpk = LightmapSettings.lightProbes; LightmapSettings.lightProbes = null; Snap("d3_noprobes", poses[0].pos, poses[0].rot); LightmapSettings.lightProbes = lpk;
            RenderSettings.fog = false; Snap("d4_nofog", poses[0].pos, poses[0].rot);
            RenderSettings.ambientIntensity = 0f; Snap("d5_noambient", poses[0].pos, poses[0].rot);
        }
    }

    // =====================================================================================================================================================
    // THE COFFEE STREET: Place_Coffee12. The shop row at z 8.2 (home door -11, window -7, coffee door -3, boutique door 1), the stage at x 9 z 10, the street at
    // z -4 and the park path south. Walkable square +-13.5. Everything the camera sees is converted; every blocker of the live scene stays where it is.
    // =====================================================================================================================================================

    static void VCoffee()
    {
        // ---- ground ----
        var gr = VG("Ground", true, 0.7f, false);
        gr[mSidewalk].Box(V(0, -0.07f, 4f), V(140f, 0.1f, 140f), 0f, 0, 0);                                // under everything: the town never ends on a void
        gr[mRoad].Box(V(0, -0.05f, -4.0f), V(140f, 0.1f, 5.2f), 0f, 0, 0);                               // the street
        gr[mSidewalk].Box(V(0, -0.05f, 3.3f), V(36f, 0.1f, 9.4f), 0f, 0, 0);                             // the plaza walk (z -1.4 .. 8)
        gr[mSidewalk].Box(V(0, -0.05f, -10.3f), V(36f, 0.1f, 7.4f), 0f, 0, 0);                           // the south walk (z -14 .. -6.6)
        // brick gutters and the crossing
        foreach (float z in new[] { -1.85f, -6.15f }) { VBand(gr, mBrickPave, V(-14.4f, 0, z), V(-2.4f, 0, z), 0.8f); VBand(gr, mBrickPave, V(2.4f, 0, z), V(14.4f, 0, z), 0.8f); }
        for (int i = 0; i < 5; i++) VBand(gr, mTrimWhite, V(-1.8f + i * 0.9f, 0, -2.35f), V(-1.8f + i * 0.9f, 0, -5.65f), 0.5f);
        for (float x = -18f; x < 18f; x += 3.6f) if (Mathf.Abs(x) > 3f && Mathf.Abs(x) < 14.5f) VBand(gr, mTrimWhite, V(x - 0.8f, 0, -4f), V(x + 0.8f, 0, -4f), 0.16f);
        VKerb(gr, -1.4f, -60f, 60f, -2.2f, 2.2f); VKerb(gr, -6.6f, -60f, 60f, -2.2f, 2.2f);
        VManhole(gr, V(-5.5f, 0, -3.4f)); VManhole(gr, V(6.5f, 0, -4.6f));
        MarkRect(-14f, -6.8f, 14f, -1.2f);
        // the plaza: brick courses in 4 m slabs, the medallion, a brick border along the kerb and the shop front
        VBand(gr, mBrickPave, V(-14.5f, 0, -0.85f), V(14.5f, 0, -0.85f), 0.5f); VBand(gr, mBrickPave, V(-14.5f, 0, 7.0f), V(14.5f, 0, 7.0f), 0.4f);
        for (float x = -12f; x <= 12.1f; x += 4f) VBand(gr, mBrickPave, V(x, 0, -0.6f), V(x, 0, 6.8f), 0.16f);
        for (float z = 1.6f; z < 6.5f; z += 2.6f) VBand(gr, mBrickPave, V(-14.5f, 0, z), V(14.5f, 0, z), 0.14f);
        VDisc(gr, mBrickPave, V(-4f, 0, 3.6f), 2.3f); VRing(gr, mStone, V(-4f, 0, 3.6f), 2.5f, 0.2f); VRing(gr, mStone, V(-4f, 0, 3.6f), 1.5f, 0.12f);
        VDisc(gr, mStone, V(-4f, 0, 3.6f), 0.5f, 0.03f);
        MarkRect(-14f, -1.2f, 14f, 7.4f);
        // the south walk: the brick path with a stone edge, the gate, kerb lines
        VBand(gr, mBrickPave, V(0, 0, -6.8f), V(0, 0, -14f), 3.2f, 0.004f, 0.012f);
        VBand(gr, mCurb, V(-1.7f, 0, -6.8f), V(-1.7f, 0, -14f), 0.14f, 0.01f, 0.03f); VBand(gr, mCurb, V(1.7f, 0, -6.8f), V(1.7f, 0, -14f), 0.14f, 0.01f, 0.03f);
        for (float z = -8f; z > -14f; z -= 1.5f) VBand(gr, mStone, V(-1.5f, 0, z), V(1.5f, 0, z), 0.1f, 0.028f);
        VBand(gr, mBrickPave, V(-14.5f, 0, -7.4f), V(-1.9f, 0, -7.4f), 0.5f); VBand(gr, mBrickPave, V(1.9f, 0, -7.4f), V(14.5f, 0, -7.4f), 0.5f);
        VDisc(gr, mBrickPave, V(7.4f, 0, -9.6f), 1.8f); VRing(gr, mStone, V(7.4f, 0, -9.6f), 2.0f, 0.16f);   // under the exit ring's neighbourhood, a paved round
        VDisc(gr, mBrickPave, V(-7.2f, 0, -10.0f), 1.8f); VRing(gr, mStone, V(-7.2f, 0, -10.0f), 2.0f, 0.16f);
        MarkRect(-14f, -14f, 14f, -6.9f);
        gr.Flush();

        var fx = VG("Furniture", false);
        // ---- the shop row ----
        VCoffeeShop();
        // ---- trees in pits, the three live spots ----
        foreach (var q in new[] { V(-13.2f, 0, -7.8f), V(13.4f, 0, -7.0f), V(-13.2f, 0, 1.2f) }) { TreePit(fx, q); Tree(fx, q, 0.66f, false, 12, SoloTree("Coffee")); }
        // ---- lamps, hydrant, bin, benches, planters, pots at the live blockers ----
        // lead (12P, advisor 12-04 follow-up 1): each lamp post is its own Fade12_ object (as VEN12D did for rec), so it fades near the lens
        { int lk = 0; foreach (float x in new[] { -12.3f, -4.2f, 4.3f, 12.3f }) SoloLamp(fx, V(x, 0, -0.8f), "Coffee", ++lk); }
        VHydrant(fx, V(-2.4f, 0, -0.8f)); Bin(fx, V(5.9f, 0, -0.8f));
        Bench(fx, V(-10.5f, 0, 1.2f), 180f);
        Bench(fx, V(-3.6f, 0, -9.8f), 90f); Bench(fx, V(3.6f, 0, -9.8f), -90f);
        foreach (var q in new[] { V(-2.4f, 0, -7.9f), V(2.4f, 0, -7.9f) }) Planter(fx, q, 1.5f, 0.9f);
        foreach (var q in new[] { V(-13f, 0, -2.4f), V(13f, 0, -2.4f) }) Pot(fx, q, 1.1f);
        foreach (float sx in new[] { -9.2f, 9.2f }) { SoloLamp(fx, V(sx, 0, -9.4f), "CoffeeBack", sx < 0 ? 1 : 2); Planter(fx, V(sx + (sx < 0 ? 0.8f : -0.8f), 0, -9.4f), 0.9f, 1.2f); }
        BikeRack(fx, V(-11.8f, 0, -2.9f), 0f, 3);
        Planter(fx, V(-0.9f, 0, 7.3f), 1.6f, 0.7f); Planter(fx, V(-5.1f, 0, 7.3f), 1.6f, 0.7f);
        SandwichBoard(fx, V(1.9f, 0, 6.3f)); SandwichBoard(fx, V(-5.2f, 0, 6.6f));
        CafeTable(fx, V(-12.0f, 0, 3.8f), false); CafeTable(fx, V(-0.4f, 0, 4.6f), true);
        Mailbox(fx, V(13.2f, 0, 0.2f), 270f);
        // ---- the south beds, the railing and the gate ----
        foreach (float sx in new[] { -6.8f, 6.8f }) Bed(fx, V(sx, 0, -12.2f), 3.8f, 1.6f, 1.3f);
        Hedge(fx, V(-14.6f, 0, -14.1f), V(-2.4f, 0, -14.1f), 0.9f, 0.8f);
        Hedge(fx, V(2.4f, 0, -14.1f), V(14.6f, 0, -14.1f), 0.9f, 0.8f);
        Railing(fx, V(-14.6f, 0, -14.5f), V(-2.0f, 0, -14.5f)); Railing(fx, V(2.0f, 0, -14.5f), V(14.6f, 0, -14.5f));
        Gate(fx, V(-1.9f, 0, -14.5f), 1.9f, 90f); Gate(fx, V(1.9f, 0, -14.5f), 1.9f, 90f);
        StonePost(fx, V(-2.0f, 0, -14.5f), 2.1f, true); StonePost(fx, V(2.0f, 0, -14.5f), 2.1f, true);
        // ---- the two kiosks (flowers, ice cream): the live ones' places and blockers ----
        VKiosk(fx, V(-10.2f, 0, -11.2f), aPeachWhite, new[] { cPink, cWhite, cYellow }, "flowers");
        VKiosk(fx, V(10.2f, 0, -11.6f), aTealWhite, new[] { cWhite, cPink, cOrange }, "ice cream");
        // ---- string lights: lamp to lamp along the walk, lamps to the shop front, the stage truss to the lamps ----
        for (int i = 0; i < 3; i++) StringLights(fx, V(-12.3f + i * 8.25f, 3.5f, -0.8f), V(-4.2f + i * 8.25f, 3.5f, -0.8f), 0.45f);
        StringLights(fx, V(-12.3f, 3.5f, -0.8f), V(-12.9f, 3.3f, 7.7f), 0.8f);
        StringLights(fx, V(-4.2f, 3.5f, -0.8f), V(-4.8f, 3.3f, 7.7f), 0.8f);
        StringLights(fx, V(4.3f, 3.5f, -0.8f), V(3.4f, 3.3f, 7.7f), 0.8f);
        StringLights(fx, V(4.3f, 3.5f, -0.8f), V(4.7f, 6.2f, 7.5f), 0.5f);
        StringLights(fx, V(12.3f, 3.5f, -0.8f), V(13.3f, 6.2f, 7.5f), 0.5f);
        // ---- the cars on the street ----
        VCar("CarRed", V(-9.2f, 0, -4.9f), 90f, vCarRed, false);
        VCar("Taxi", V(10.0f, 0, -4.9f), 90f, vCarYellow, true);
        fx.Flush();

        VStage(new StageP { deck = mWood, trim = cPink, wall = cNavy });
        VCoffeeBuildings();
    }

    static void VHydrant(Group g, Vector3 p)
    {
        g[cRed].Lathe(p, new[] { V2(0, 0), V2(0.2f, 0), V2(0.2f, 0), V2(0.14f, 0.22f), V2(0.13f, 0.62f), V2(0.17f, 0.68f), V2(0.14f, 0.76f), V2(0, 0.8f) }, 12);
        g[cRed].Lathe(At(TR(p), V(0, 0.45f, 0), V(0, 0, 90)), Cyl(0.07f, 0.5f, -0.25f), 8);
        g[mBrass].Ball(p + V(0, 0.82f, 0), V(0.1f, 0.06f, 0.1f), 8);
        Mark(p, 0.6f);
    }

    /// <summary>A small striped-canopy kiosk with a counter, its goods and a sign (the live kiosk's footprint: 3.6 x 1.4 m).</summary>
    static void VKiosk(Group g, Vector3 p, Material canopy, Material[] goods, string sign)
    {
        var gg = new Group("Fade12_Kiosk_" + sign.Replace(" ", ""), g.parent, false) { meshOut = s_V.mesh };
        var m = TR(p);
        foreach (var (x, z) in new[] { (-1.5f, -0.55f), (1.5f, -0.55f), (-1.5f, 0.55f), (1.5f, 0.55f) }) Rod(gg[mWood], V3(m, x, 0, z), V3(m, x, 2.5f, z), 0.1f);
        Bx(gg[mWood], m, V(0, 0.55f, -0.35f), V(3.2f, 1.1f, 0.8f), 0.04f);
        Bx(gg[mWoodWhite], m, V(0, 1.12f, -0.38f), V(3.35f, 0.08f, 0.95f), 0.03f);
        Bx(gg[mWoodDark], m, V(0, 1.6f, 0.58f), V(3.2f, 1.2f, 0.07f), 0.02f);
        for (int i = 0; i < 5; i++)
        {
            Vector3 c = V(-1.2f + i * 0.6f, 1.22f, -0.38f);
            gg[mWoodWhite].Lathe(m.MultiplyPoint3x4(c), Cyl(0.2f, 0.22f), 10);
            for (int k = 0; k < 6; k++) gg[goods[(i + k) % goods.Length]].Ball(m.MultiplyPoint3x4(c + V(Rnd(-0.12f, 0.12f), 0.28f + Rnd(0, 0.12f), Rnd(-0.12f, 0.12f))), Vector3.one * 0.16f, 6);
        }
        var grid = new Vector3[8, 6];
        for (int i = 0; i < 8; i++) for (int j = 0; j < 6; j++) { float u = i / 7f, v = j / 5f; grid[i, j] = V3(m, Mathf.Lerp(-1.8f, 1.8f, u), 3.0f - 0.55f * v, Mathf.Lerp(0.85f, -1.2f, v)); }
        gg[canopy].SheetArc(grid, 0.03f, 0, 1f / 3.2f, 1f / 3.2f);
        var val = new Vector3[16, 2];
        for (int i = 0; i < 16; i++) { float x = Mathf.Lerp(-1.8f, 1.8f, i / 15f); val[i, 0] = V3(m, x, 2.45f, -1.2f); val[i, 1] = V3(m, x, 2.15f - 0.08f * (1f - Mathf.Abs(Mathf.Sin(Mathf.PI * (x + 1.8f) / 0.8f))), -1.22f); }
        gg[canopy].SheetArc(val, 0.025f, 0, 1f / 3.2f, 1f / 3.2f);
        Bx(gg[cWhite], m, V(0, 1.8f, -0.62f), V(1.7f, 0.34f, 0.05f), 0.02f);
        gg.FlushAs(gg.name);
        SignText(s_Root, sign, m.MultiplyPoint3x4(V(0, 1.8f, -0.66f)), 0f, new Vector2(1.5f, 0.28f), Hex("#c8343a"));
        foreach (float s in new[] { -1f, 1f }) Bucket(g, p + V(s * 2.2f, 0, -0.1f));
        s_Stalls.Add((p, 0f));
        Mark(p, 2.2f);
    }

    static void Bucket(Group g, Vector3 p)
    {
        g[mWoodWhite].Lathe(p, new[] { V2(0, 0), V2(0.22f, 0), V2(0.26f, 0.4f), V2(0.26f, 0.4f), V2(0, 0.4f) }, 10);
        for (int i = 0; i < 6; i++) g[mFlowers[(i + 2) % mFlowers.Length]].Ball(p + V(Rnd(-0.14f, 0.14f), 0.46f + Rnd(0, 0.2f), Rnd(-0.14f, 0.14f)), Vector3.one * 0.17f, 6);
        g[mLeaf2].Ball(p + V(0, 0.4f, 0), V(0.5f, 0.3f, 0.5f), 6);
    }

    // ---- the shop row ----

    static void VCoffeeShop()
    {
        var g = new Group("Fx_CoffeeShop", Node("Fx_CoffeeShop", s_Root), true, 0.45f) { meshOut = s_V.mesh };
        var bm = TR(V(-5f, 0, 8.0f));          // front plane z = 8.0, the body runs north (local +z); local x = world x + 5
        const float W = 16.8f, D = 7.4f, gf = 4.3f, fh = 3.1f;
        float top = gf + fh;
        // walls: back, sides, the upper floor, piers and the fascia band over the four bays
        Bx(g[vCream], bm, V(0, top / 2f, D - 0.2f), V(W, top, 0.4f), 0.06f);
        foreach (float s in new[] { -1f, 1f }) Bx(g[vCream], bm, V(s * (W / 2f - 0.2f), top / 2f, D / 2f), V(0.4f, top, D), 0.06f);
        Bx(g[vCream], bm, V(0, gf + fh / 2f, D / 2f), V(W, fh, D), 0.1f, 3);
        foreach (float x in new[] { -8.3f, -4.0f, 0f, 4.0f, 8.3f }) Bx(g[vCream], bm, V(x, gf / 2f, 0.25f), V(0.6f, gf, 0.5f), 0.06f);
        Bx(g[mTrimWhite], bm, V(0, gf - 0.4f, 0.12f), V(W - 0.1f, 0.8f, 0.3f), 0.05f);
        Bx(g[mTrimWhite], bm, V(0, gf + 0.08f, -0.06f), V(W + 0.1f, 0.16f, 0.2f), 0.05f);
        Bx(g[mTrimWhite], bm, V(0, 0.18f, 0f), V(W + 0.06f, 0.36f, 0.14f), 0.04f);
        // inside: the wood floor, the lit back panel, a counter, the espresso machine, jars on the shelf, pendants, stools
        Bx(g[mWood], bm, V(0, 0.03f, D / 2f), V(W - 1.0f, 0.06f, D - 0.6f), 0.01f, 1);
        Bx(g[mInterior], bm, V(0, gf / 2f, D - 0.45f), V(W - 1.0f, gf, 0.06f), 0f, 0);
        s_Windows.Add(bm.MultiplyPoint3x4(V(-6f, 2.0f, 2.4f))); s_Windows.Add(bm.MultiplyPoint3x4(V(-2f, 2.0f, 2.4f))); s_Windows.Add(bm.MultiplyPoint3x4(V(2f, 2.0f, 2.4f))); s_Windows.Add(bm.MultiplyPoint3x4(V(6f, 2.0f, 2.4f)));
        Bx(g[mWood], bm, V(0f, 0.55f, 3.2f), V(7.4f, 1.1f, 0.9f), 0.05f);
        Bx(g[mWoodWhite], bm, V(0f, 1.13f, 3.2f), V(7.6f, 0.06f, 1.05f), 0.03f);
        Bx(g[mSteel], bm, V(-1.4f, 1.45f, 3.3f), V(1.1f, 0.6f, 0.6f), 0.08f);
        g[vRose].Lathe(bm.MultiplyPoint3x4(V(-1.4f, 1.76f, 3.3f)), Cyl(0.2f, 0.12f), 10);
        Bx(g[mWood], bm, V(-1.5f, 3.0f, D - 0.7f), V(5.4f, 0.1f, 0.5f), 0.02f);
        for (int i = 0; i < 6; i++) g[new[] { cPink, cWhite, cYellow, cMint, cOrange, cBlue }[i]].Ball(bm.MultiplyPoint3x4(V(-3.6f + i * 0.9f, 3.28f, D - 0.7f)), V(0.3f, 0.36f, 0.3f), 8);
        for (int i = 0; i < 3; i++) { Rod(g[mIron], bm.MultiplyPoint3x4(V(-6f + i * 4f, gf - 0.9f, 2.6f)), bm.MultiplyPoint3x4(V(-6f + i * 4f, 3.75f, 2.6f)), 0.03f); g[mLantern].Ball(bm.MultiplyPoint3x4(V(-6f + i * 4f, 3.1f, 2.6f)), Vector3.one * 0.5f, 10); }
        for (int i = 0; i < 4; i++) { g[mWoodDark].Lathe(bm.MultiplyPoint3x4(V(-5.4f + i * 1.7f, 0.06f, 2.0f)), new[] { V2(0, 0.55f), V2(0.2f, 0.55f), V2(0.2f, 0.62f), V2(0, 0.62f) }, 10); Rod(g[mIron], bm.MultiplyPoint3x4(V(-5.4f + i * 1.7f, 0.06f, 2.0f)), bm.MultiplyPoint3x4(V(-5.4f + i * 1.7f, 0.58f, 2.0f)), 0.04f); }
        // the four bays: x -6 home door (rose), -2 window (teal), 2 the coffee door (teal), 6 the boutique door (mint)
        VBay(g, bm, -6f, vRose, true); VBay(g, bm, -2f, mWoodTeal, false); VBay(g, bm, 2f, mWoodTeal, true); VBay(g, bm, 6f, vMint, true);
        // the upper floor: seven windows, flower boxes under those clear of the sign boards
        for (int i = 0; i < 7; i++)
        {
            float x = -7.2f + i * 2.4f;
            bool under = Mathf.Abs(x + 6f) < 2.1f || Mathf.Abs(x - 2f) < 2.1f || Mathf.Abs(x - 6f) < 2.1f;
            Window(g, bm, x, gf + 2.0f, 1.05f, 1.25f, mTrimWhite, i % 3 == 1 ? mGlassWinB : mGlassWin, i % 2 == 0 ? vMint : null, !under);
        }
        Cornice(g, bm, W, top + 0.1f, D, mTrimWhite);
        GableX(g, bm, -W / 2f, W / 2f, 0.2f, D - 0.2f, top + 0.35f, 30f, 0.4f, mShingleBrown, vCream);
        Chimney(g, bm, -6f, D - 1.8f, top + 1.6f, 1.9f, mBrickOld); Chimney(g, bm, 5.5f, D - 1.8f, top + 1.6f, 1.9f, mBrickOld);
        // the awning over all four bays (pink and cream stripes), and the sign boards over the three doors
        Awning(g, bm, -8.2f, 8.2f, gf - 0.15f, 1.5f, 0.8f, vPinkStripe);   // 1.5 m deep: the crew at z 5.9 stand out of its shade (world_sweep decal_dark at 2.1 m)
        SignBoard(g, g.parent, bm, -6f, gf + 0.5f, 2.8f, 0.5f, vRose, mTrimCream, "home", Color.white);
        SignBoard(g, g.parent, bm, 2f, gf + 0.5f, 3.2f, 0.5f, mWoodTeal, mTrimCream, "coffee", Color.white);
        SignBoard(g, g.parent, bm, 6f, gf + 0.5f, 3.0f, 0.5f, vMint, mTrimCream, "boutique", Hex("#2b3a36"));
        // a cup on the coffee sign's pole bracket: a big steaming cup over the door
        var cup = TR(V(-3f, 0, 8.0f));
        g[cWhite].Lathe(At(cup, V(0, gf + 2.9f, -0.8f)), new[] { V2(0, 0), V2(0.34f, 0), V2(0.46f, 0.55f), V2(0.46f, 0.55f), V2(0, 0.55f) }, 14);
        Rod(g[cWhite], V3(cup, 0.55f, gf + 3.25f, -0.8f), V3(cup, 0.8f, gf + 3.1f, -0.8f), 0.08f);
        g.Flush();
        MarkRect(-13.2f, 5.5f, 3.4f, 8.0f);
    }

    /// <summary>One 3.4 m opening between piers: a painted stall riser, frames, glass, and a door in the middle when <paramref name="door"/>. Local frame: front plane z = 0.</summary>
    static void VBay(Group g, Matrix4x4 bm, float cx, Material paint, bool door)
    {
        const float w = 3.4f, z = 0.25f, riser = 0.62f;
        const float gf = 4.3f; float top = gf - 0.85f;
        float left = cx - w / 2f, right = cx + w / 2f;
        var f = g[paint];
        Bx(f, bm, V(cx, top - 0.05f, z), V(w, 0.1f, 0.3f), 0.03f);
        if (!door)
        {
            Bx(f, bm, V(cx, riser / 2f, z), V(w, riser, 0.34f), 0.04f);
            Bx(f, bm, V(cx, riser + 0.04f, z - 0.05f), V(w, 0.08f, 0.42f), 0.03f);
            foreach (float x in new[] { left + 0.05f, cx, right - 0.05f }) Bx(f, bm, V(x, (riser + top) / 2f, z), V(0.1f, top - riser, 0.24f), 0.03f);
            Bx(f, bm, V(cx, 2.55f, z), V(w, 0.07f, 0.2f), 0.025f);
            g[mGlassShop].Box(At(bm, V(cx, (riser + top) / 2f, z + 0.02f)), V(w - 0.1f, top - riser, 0.02f), 0f, 0, 0);
            return;
        }
        const float dw = 1.3f, dh = 2.55f;
        float dl = cx - dw / 2f, dr = cx + dw / 2f;
        foreach (var (a, b) in new[] { (left, dl - 0.06f), (dr + 0.06f, right) })
        {
            float sx = (a + b) / 2f, sw = b - a;
            Bx(f, bm, V(sx, riser / 2f, z), V(sw, riser, 0.34f), 0.04f);
            Bx(f, bm, V(sx, riser + 0.04f, z - 0.05f), V(sw, 0.08f, 0.42f), 0.03f);
            g[mGlassShop].Box(At(bm, V(sx, (riser + top) / 2f, z + 0.02f)), V(sw, top - riser, 0.02f), 0f, 0, 0);
        }
        foreach (float x in new[] { left + 0.05f, dl - 0.06f, dr + 0.06f, right - 0.05f }) Bx(f, bm, V(x, top / 2f, z), V(0.12f, top, 0.26f), 0.03f);
        Bx(f, bm, V(cx, dh + 0.05f, z), V(dw + 0.24f, 0.1f, 0.26f), 0.03f);
        g[mGlassShop].Box(At(bm, V(cx, (dh + top) / 2f + 0.05f, z + 0.02f)), V(dw, top - dh - 0.1f, 0.02f), 0f, 0, 0);
        float lz = z - 0.03f;
        foreach (float x in new[] { dl + 0.09f, dr - 0.09f }) Bx(f, bm, V(x, dh / 2f, lz), V(0.18f, dh, 0.07f), 0.025f);
        Bx(f, bm, V(cx, 0.3f, lz), V(dw, 0.6f, 0.07f), 0.025f);
        Bx(f, bm, V(cx, dh - 0.09f, lz), V(dw, 0.18f, 0.07f), 0.025f);
        Bx(f, bm, V(cx, 1.1f, lz - 0.01f), V(dw - 0.3f, 0.06f, 0.07f), 0.02f);
        g[mGlassWinB].Box(At(bm, V(cx, (0.6f + dh - 0.18f) / 2f, lz)), V(dw - 0.3f, dh - 0.78f, 0.015f), 0f, 0, 0);
        g[mBrass].Ball(V3(bm, dr - 0.26f, 1.05f, lz - 0.06f), Vector3.one * 0.09f, 8);
        Bx(g[mStone], bm, V(cx, -0.01f, -0.3f), V(dw + 0.6f, 0.12f, 0.6f), 0.03f);
    }

    // ---- the stage ----

    sealed class StageP
    {
        public float cx = 9f, cz = 10f, W = 9f, D = 6f, h = 0.5f, rampLen = 0.8f, wallH = 6.6f, trussH = 6.4f, speakerOff = 3.5f;
        public Material deck, trim, wall;
        public bool speakers = true, stars = true;
    }

    static void VStage(StageP p)
    {
        var g = new Group("Fx_Stage", Node("Fx_Stage", s_Root), true, 0.5f) { meshOut = s_V.mesh };
        float cx = p.cx, cz = p.cz, h = p.h, W = p.W, D = p.D, front = cz - D / 2f, back = cz + D / 2f, I = 0f;
        var id = Matrix4x4.identity;
        Bx(g[p.deck], id, V(cx, h / 2f, cz), V(W, h, D), 0.04f);
        Bx(g[p.trim], id, V(cx, h - 0.05f, front - 0.04f), V(W + 0.1f, 0.14f, 0.14f), 0.05f);
        Bx(g[mWoodDark], id, V(cx, h + 0.012f, cz), V(W - 0.4f, 0.025f, D - 0.4f), 0.01f, 1);
        float ang = Mathf.Atan2(h, p.rampLen) * Mathf.Rad2Deg, rl = Mathf.Sqrt(p.rampLen * p.rampLen + h * h);
        BxR(g[p.deck], id, V(cx, h / 2f, front - p.rampLen / 2f), V(-ang, 0, 0), V(W, 0.1f, rl), 0.03f);
        foreach (float s in new[] { -1f, 1f }) Bx(g[mBrass], id, V(cx + s * (W / 2f - 0.05f), h / 2f + 0.03f, front - p.rampLen / 2f), V(0.1f, 0.1f, rl), 0.03f);
        // the back wall (panels in a frame, wings at the sides)
        float wc = h + p.wallH / 2f;
        Bx(g[p.wall], id, V(cx, wc, back + 0.2f), V(W + 0.4f, p.wallH, 0.4f), 0.06f);
        Bx(g[p.trim], id, V(cx, h + p.wallH + 0.05f, back), V(W + 0.7f, 0.4f, 0.8f), 0.08f);
        foreach (float s in new[] { -1f, 1f }) { Bx(g[p.trim], id, V(cx + s * (W / 2f + 0.15f), wc, back + 0.1f), V(0.3f, p.wallH, 0.65f), 0.06f); Bx(g[mBrass], id, V(cx + s * (W / 2f - 0.2f), wc - 0.2f, back - 0.02f), V(0.08f, p.wallH - 0.8f, 0.06f), 0.02f); }
        // truss: ladder beams in steel tubes, at the height the live spot lights hang from
        float ty = p.trussH, fz = front + 0.5f, x0 = cx - W / 2f + 0.2f, x1 = cx + W / 2f - 0.2f;
        void Beam(Vector3 a, Vector3 b, Vector3 up, float wd)
        {
            Vector3 t = up * wd / 2f, bt = -up * wd / 2f;
            Rod(g[mSteel], a + t, b + t, 0.07f); Rod(g[mSteel], a + bt, b + bt, 0.07f);
            int n = Mathf.Max(2, Mathf.RoundToInt((b - a).magnitude / wd));
            for (int i = 0; i < n; i++)
            {
                Vector3 p0 = Vector3.Lerp(a, b, i / (float)n), p1 = Vector3.Lerp(a, b, (i + 1f) / n);
                if (i % 2 == 0) Rod(g[mSteel], p0 + bt, p1 + t, 0.04f); else Rod(g[mSteel], p0 + t, p1 + bt, 0.04f);
            }
        }
        Beam(V(x0, ty, fz), V(x1, ty, fz), Vector3.up, 0.6f);
        Beam(V(x0, h, fz), V(x0, ty, fz), Vector3.forward, 0.5f); Beam(V(x1, h, fz), V(x1, ty, fz), Vector3.forward, 0.5f);
        Beam(V(x0, ty, fz), V(x0, ty, back - 0.3f), Vector3.up, 0.5f); Beam(V(x1, ty, fz), V(x1, ty, back - 0.3f), Vector3.up, 0.5f);
        foreach (float sx in new[] { x0, x1 }) Bx(g[mSteel], id, V(sx, h + 0.05f, fz), V(0.8f, 0.1f, 0.8f), 0.04f);
        if (p.speakers)
            foreach (float sx in new[] { cx - p.speakerOff, cx + p.speakerOff })
            {
                Bx(g[cNavy], id, V(sx, h + 0.95f, front + 1.3f), V(1.1f, 1.9f, 0.9f), 0.1f);
                Bx(g[cBlack], id, V(sx, h + 0.95f, front + 0.83f), V(0.95f, 1.75f, 0.04f), 0.03f);
                foreach (float wy in new[] { 0.55f, 1.35f })
                {
                    var wm = At(id, V(sx, h + wy, front + 0.8f), V(90, 0, 0));
                    g[cBlack].Lathe(wm, Cyl(0.3f, 0.04f), 16); g[mSteel].Lathe(wm, Torus(0.31f, 0.03f, 6), 18);
                }
            }
        g[cBlack].Lathe(V(cx + 0.7f, h, cz - 1.1f), new[] { V2(0, 0), V2(0.22f, 0), V2(0.2f, 0.03f), V2(0.03f, 0.05f), V2(0.025f, 1.45f), V2(0, 1.45f) }, 10);
        g[mSteel].Ball(V(cx + 0.7f, h + 1.55f, cz - 1.15f), Vector3.one * 0.17f, 10);
        int nb = Mathf.RoundToInt(W);
        for (int i = 0; i < nb; i++) { float bx = cx - W / 2f + (i + 0.5f) * W / nb; g[mBulb].Ball(V(bx, h + 0.02f, front - 0.14f), V(0.14f, 0.12f, 0.14f), 6); s_Bulbs.Add(V(bx, h + 0.1f, front - 0.2f)); }
        g.Flush();
        // the performing star on the deck (the live stage's marker, in its own material), and the banner stars on the back wall of the street stage
        var sn = Node("StageStars", s_Root);
        if (p.stars)
        {
            var edge = PlaceKit.Lit("v12_star_pink", PlaceKit.C("#fdb1cb"), 0.3f, new Color(0.7f, 0.2f, 0.4f));
            var gold = PlaceKit.Lit("v12_star_gold", PlaceKit.C("#ffd23a"), 0.3f, new Color(1.5f, 1.0f, 0.25f));
            PlaceKit.StarSign("BannerStar", sn, V(cx, 4.3f, back - 0.1f), 3.4f, edge);
            PlaceKit.StarSign("BannerStar", sn, V(cx, 4.3f, back - 0.3f), 2.7f, gold);
            PlaceKit.StarSign("BannerStar", sn, V(cx - 3.2f, 3.3f, back - 0.1f), 1.1f, gold);
            PlaceKit.StarSign("BannerStar", sn, V(cx + 3.2f, 3.3f, back - 0.1f), 1.1f, gold);
        }
        var deckStar = new GameObject("DeckStar");
        deckStar.transform.SetParent(sn, false);
        deckStar.transform.localPosition = V(cx, h + 0.03f, cz - 0.8f);
        deckStar.transform.localRotation = Quaternion.Euler(90f, 0, 0);
        deckStar.transform.localScale = V(1.9f, 1.9f, 0.02f);
        deckStar.AddComponent<MeshFilter>().sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(WorldArtBuilder.MeshDir + "/MarkerStar.asset");
        deckStar.AddComponent<MeshRenderer>().sharedMaterial = PlaceKit.Lit("v12_star_deck", PlaceKit.C("#f98bb0"), 0.3f, new Color(0.55f, 0.12f, 0.3f));
        Mark(V(cx, 0, cz), Mathf.Max(W, D) * 0.5f);
    }

    // ---- the buildings around: the shop row's neighbours, the west and east columns, the south edge ----

    static void VCoffeeBuildings()
    {
        // west column facing east (front plane x -14.7), east column facing west (x 14.7)
        Material[] walls = { mBrickRed, mPlasterBlue, mBrickTan, mPlasterPeach, mBrickMix, mPlasterLilac, mPlasterMint, mPlasterYellow };
        Material[] roofs = { mShingleGrey, mShingleRed, mShingleBrown, mShingleGreen };
        Material[] awns = { aRedWhite, aTealWhite, aBlueWhite, aPeachWhite, aMintWhite, aYellowWhite };
        Material[] frames = { mWoodWhite, mWoodTeal, mWoodGreen, mWoodNavy, mWoodRed };
        string[] west = { "bakery", "florist", "books", "toys", "cafe" }, east = { "tickets", "records", "shoes", "candy", "hats" };
        float[] zs = { -10f, -2f, 6f, 14f, 22f };
        for (int i = 0; i < 5; i++)
        {
            VFront("West" + i, V(-14.7f, 0, zs[i]), -90f, 7.6f, i == 2 ? 2 : 1 + i % 2, walls[(i * 3) % walls.Length], roofs[i % roofs.Length], frames[i % frames.Length], frames[(i + 2) % frames.Length], awns[i % awns.Length], west[i], Hex("#2b3a36"), null, true, 9f, 0.6f);
            VFront("East" + i, V(14.7f, 0, zs[i]), 90f, 7.6f, i == 3 ? 3 : 1 + (i + 1) % 2, walls[(i * 3 + 4) % walls.Length], roofs[(i + 1) % roofs.Length], frames[(i + 1) % frames.Length], frames[(i + 3) % frames.Length], awns[(i + 2) % awns.Length], east[i], Hex("#2b3a36"), null, true, 9f, -0.6f);
        }
        // behind the stage and the shop: the second row, and the west and east ends of the north walk
        VFiller("NorthA", V(7f, 0, 13.8f), 0f, 9.6f, 3, mBrickOld, mShingleGrey, false, 9f);
        VFiller("NorthB", V(-4f, 0, 15.6f), 0f, 10.5f, 3, mPlasterPale, mShingleBrown, false, 9f);
        VFiller("NorthC", V(-16f, 0, 18.0f), 0f, 9f, 2, mBrickTan, mShingleRed, false, 9f);
        VFiller("NorthD", V(18f, 0, 18.0f), 0f, 9f, 2, mBrickMix, mShingleGreen, false, 9f);
        // the south edge: houses with front gardens across the street the gate opens onto, and trees
        float x = -28f;
        int k = 0;
        while (x < 28f)
        {
            float w = Rnd(6.5f, 9f);
            VFiller("South" + k, V(x + w / 2f, 0, -26f), 180f, w, RndI(1, 3), walls[(k * 5 + 2) % walls.Length], roofs[(k + 2) % roofs.Length], false, 8f);
            x += w + Rnd(1f, 2.5f); k++;
        }
        // the far ends of the street (west and east beyond the columns), so no view ends on bare ground
        for (int i = 0; i < 4; i++)
        {
            VFiller("FarW" + i, V(-26f - (i % 2) * 7f, 0, -14f + i * 12f), -90f, 8.4f, 1 + i % 3, walls[(i * 2 + 1) % walls.Length], roofs[i % roofs.Length], i % 2 == 0, 8f);
            VFiller("FarE" + i, V(26f + (i % 2) * 7f, 0, -14f + i * 12f), 90f, 8.4f, 1 + (i + 1) % 3, walls[(i * 2 + 5) % walls.Length], roofs[(i + 2) % roofs.Length], i % 2 == 1, 8f);
        }
        // trees behind the south houses and between the columns' ends
        var tg = VG("FarTrees", false, 0.3f, false);
        s_Far = true;
        for (int i = 0; i < 14; i++) Tree(tg, V(-30f + i * 4.6f + Rnd(-1f, 1f), 0, -33f + Rnd(-2f, 2f)), Rnd(0.8f, 1.2f), false, 6);
        s_Far = false;
        tg.Flush();
    }

    // =====================================================================================================================================================
    // shared pieces of the indoor venues: crates and sleeves, amps, a drum kit, a spinning vinyl, a ring of buildings
    // =====================================================================================================================================================

    static Material vDark, vBlue, vCellar, vCourt, vKey;

    static void VMaterials2()
    {
        vDark = C("wall_plum", "#2b2438", 0.25f);
        vBlue = C("wall_blue", "#2a4f9a", 0.3f);
        vCellar = Reg(Pbr("t12_cellar_floor", "cobble", Hex("#8a7a8c"), 2.2f, 1f, 0.6f));
        vCourt = C("court_blue", "#3f64a8", 0.35f);
        vKey = C("court_key", "#e8803a", 0.35f);
    }

    static Material[] Sleeves() { return new[] { cOrange, cTeal, cPink, cYellow, cPurple, cWhite, cRed, cBlue }; }

    static void VBox(Group g, Material m, Vector3 c, Vector3 size, float r = 0.03f, float yaw = 0f)
    {
        g[m].Box(Matrix4x4.TRS(c, Quaternion.Euler(0, yaw, 0), Vector3.one), size, r, 0, r > 0.0005f ? 1 : 0);
    }

    /// <summary>A row of record sleeves standing in a bin (or on a shelf), faces to -z.</summary>
    static void VSleeves(Group g, float x0, float x1, float y, float z, float h, float tilt, int off)
    {
        var mats = Sleeves();
        int n = Mathf.Max(3, Mathf.RoundToInt((x1 - x0) / 0.14f));
        for (int i = 0; i < n; i++)
        {
            float x = Mathf.Lerp(x0 + 0.08f, x1 - 0.08f, i / (n - 1f));
            g[mats[(i + off) % mats.Length]].Box(Matrix4x4.TRS(V(x, y + h / 2f, z + Rnd(0, 0.1f)), Quaternion.Euler(-tilt + Rnd(-4f, 4f), 0, 0), Vector3.one), V(0.1f, h, 0.62f), 0.01f, 0, 1);
        }
    }

    static void VAmp(Group g, Vector3 p, float yaw, float s)
    {
        var m = Matrix4x4.TRS(p, Quaternion.Euler(0, yaw, 0), Vector3.one * s);
        Bx(g[cBlack], m, V(0, 0.5f, 0), V(1.0f, 1.0f, 0.55f), 0.05f); Bx(g[cBlack], m, V(0, 1.4f, 0), V(1.0f, 0.8f, 0.5f), 0.05f);
        foreach (float y in new[] { 0.5f, 1.4f })
        {
            Bx(g[mBrass], m, V(0, y, -0.285f), V(0.9f, y < 1f ? 0.9f : 0.7f, 0.02f), 0.01f, 0);
            foreach (float x in new[] { -0.22f, 0.22f })
            {
                var cm = At(m, V(x, y, -0.3f), V(90, 0, 0));
                g[cBlack].Lathe(cm, Cyl(0.19f, 0.03f), 14); g[mSteel].Lathe(cm, Torus(0.2f, 0.015f, 5), 14);
            }
        }
        for (int i = 0; i < 4; i++) g[cRed].Ball(m.MultiplyPoint3x4(V(-0.3f + i * 0.2f, 1.72f, -0.26f)), Vector3.one * 0.05f, 6);
        Mark(p, 1.1f * s);
    }

    static void VDrumKit(Group g, Vector3 p, float yaw, Material shell)
    {
        var m = Matrix4x4.TRS(p, Quaternion.Euler(0, yaw, 0), Vector3.one);
        // kick drum facing the camera (-z), toms, floor tom, a snare, cymbals on stands, a stool
        g[shell].Lathe(At(m, V(0, 0.4f, 0.1f), V(90, 0, 0)), Cyl(0.36f, 0.4f, -0.2f), 18);
        g[cWhite].Lathe(At(m, V(0, 0.4f, -0.11f), V(90, 0, 0)), new[] { V2(0, 0), V2(0.34f, 0) }, 18);
        g[mSteel].Lathe(At(m, V(0, 0.4f, -0.11f), V(90, 0, 0)), Torus(0.35f, 0.02f, 5), 18);
        foreach (var (x, y, r) in new[] { (-0.28f, 0.98f, 0.18f), (0.28f, 0.98f, 0.18f), (0.62f, 0.6f, 0.26f), (-0.7f, 0.66f, 0.2f) })
        {
            g[shell].Lathe(At(m, V(x, y, 0.1f)), Cyl(r, r * 0.9f, -r * 0.45f), 14);
            g[cWhite].Lathe(At(m, V(x, y + r * 0.45f, 0.1f)), new[] { V2(r, 0), V2(0, 0) }, 14);
            Rod(g[mSteel], V3(m, x, y - r * 0.45f, 0.1f), V3(m, x, 0.0f, 0.1f), 0.03f);
        }
        foreach (var (x, y, z, r) in new[] { (-0.85f, 1.25f, 0.2f, 0.24f), (0.95f, 1.45f, 0.2f, 0.3f), (-0.75f, 0.95f, -0.2f, 0.19f) })
        {
            Rod(g[mSteel], V3(m, x, 0f, z), V3(m, x, y, z), 0.025f);
            g[mBrass].Lathe(At(m, V(x, y, z), V(6, 0, 0)), new[] { V2(0, 0.03f), V2(r, 0), V2(r, 0.01f), V2(0, 0.04f) }, 16);
        }
        g[mWoodDark].Lathe(V3(m, 0, 0.1f, -0.9f), new[] { V2(0, 0.45f), V2(0.18f, 0.45f), V2(0.18f, 0.5f), V2(0, 0.5f) }, 10);
        Rod(g[mSteel], V3(m, 0, 0.05f, -0.9f), V3(m, 0, 0.46f, -0.9f), 0.04f);
        Mark(p, 1.6f);
    }

    /// <summary>A vinyl record as its own object (a black disc with grooves, a coloured label) that PropSpin can turn; faces -z.</summary>
    static GameObject VVinylObject(string name, Transform parent, Vector3 centre, float dia, Material label, bool spin, float dps)
    {
        var b = new RMB(); float r = dia / 2f;
        b.Lathe(Matrix4x4.identity, new[] { V2(0, 0), V2(r, 0), V2(r, 0.05f), V2(r * 0.4f, 0.05f), V2(r * 0.4f, 0.056f), V2(0, 0.056f) }, 40, 0);
        b.Lathe(Matrix4x4.identity, new[] { V2(0, 0.057f), V2(r * 0.38f, 0.057f), V2(r * 0.38f, 0.062f), V2(0, 0.062f) }, 28, 1);
        b.Lathe(Matrix4x4.identity, new[] { V2(r * 0.46f, 0.056f), V2(r * 0.9f, 0.056f), V2(r * 0.9f, 0.058f), V2(r * 0.46f, 0.058f) }, 40, 0);
        s_Verts += b.VertexCount;
        var mesh = b.SaveTo(s_V.mesh, "t12_vinyl_" + name, false);
        var go = Object3D(name, parent, mesh, new[] { cBlack, label }, false, true, 1f);
        go.transform.position = centre; go.transform.rotation = Quaternion.Euler(-90f, 0, 0);
        if (spin) { var sp = go.AddComponent<PropSpin>(); sp.axis = Vector3.up; sp.degreesPerSecond = dps; }
        return go;
    }

    /// <summary>
    /// The ring of buildings round a venue's walkable square: the west and east columns (fronts at x -14.7 and 14.7, z -10 .. 22), the second row behind (its
    /// front at <paramref name="northFront"/>), the far ends and the south edge.
    /// </summary>
    static void VEdges(int variant, float northFront, string[] westNames, string[] eastNames)
    {
        Material[] walls = { mBrickRed, mPlasterBlue, mBrickTan, mPlasterPeach, mBrickMix, mPlasterLilac, mPlasterMint, mPlasterYellow };
        Material[] roofs = { mShingleGrey, mShingleRed, mShingleBrown, mShingleGreen };
        Material[] awns = { aRedWhite, aTealWhite, aBlueWhite, aPeachWhite, aMintWhite, aYellowWhite };
        Material[] frames = { mWoodWhite, mWoodTeal, mWoodGreen, mWoodNavy, mWoodRed };
        float[] zs = { -10f, -2f, 6f, 14f, 22f };
        for (int i = 0; i < 5; i++)
        {
            int a = i + variant * 2;
            VFront("West" + i, V(-14.7f, 0, zs[i]), -90f, 7.6f, 1 + (i + variant) % 2 + (i == 2 ? 1 : 0), walls[(a * 3) % walls.Length], roofs[a % roofs.Length], frames[a % frames.Length], frames[(a + 2) % frames.Length], awns[a % awns.Length], westNames[i], Hex("#2b3a36"), null, true, 9f, 0.6f);
            VFront("East" + i, V(14.7f, 0, zs[i]), 90f, 7.6f, 1 + (i + variant + 1) % 2 + (i == 3 ? 1 : 0), walls[(a * 3 + 4) % walls.Length], roofs[(a + 1) % roofs.Length], frames[(a + 1) % frames.Length], frames[(a + 3) % frames.Length], awns[(a + 2) % awns.Length], eastNames[i], Hex("#2b3a36"), null, true, 9f, -0.6f);
        }
        for (int i = 0; i < 6; i++)
            VFiller("North" + i, V(-20f + i * 8f + Rnd(-0.5f, 0.5f), 0, northFront + Rnd(0, 1.5f)), 0f, Rnd(7.4f, 9f), RndI(2, 4), walls[(i * 2 + variant) % walls.Length], roofs[(i + variant) % roofs.Length], false, 9f);
        float x = -28f; int k = 0;
        while (x < 28f)
        {
            float w = Rnd(6.5f, 9f);
            VFiller("South" + k, V(x + w / 2f, 0, -26f), 180f, w, RndI(1, 3), walls[(k * 5 + 2 + variant) % walls.Length], roofs[(k + 2) % roofs.Length], false, 8f);
            x += w + Rnd(1f, 2.5f); k++;
        }
        for (int i = 0; i < 4; i++)
        {
            VFiller("FarW" + i, V(-26f - (i % 2) * 7f, 0, -14f + i * 12f), -90f, 8.4f, 1 + i % 3, walls[(i * 2 + 1 + variant) % walls.Length], roofs[i % roofs.Length], i % 2 == 0, 8f);
            VFiller("FarE" + i, V(26f + (i % 2) * 7f, 0, -14f + i * 12f), 90f, 8.4f, 1 + (i + 1) % 3, walls[(i * 2 + 5 + variant) % walls.Length], roofs[(i + 2) % roofs.Length], i % 2 == 1, 8f);
        }
        var tg = VG("FarTrees", false, 0.3f, false);
        s_Far = true;
        for (int i = 0; i < 14; i++) Tree(tg, V(-30f + i * 4.6f + Rnd(-1f, 1f), 0, -33f + Rnd(-2f, 2f)), Rnd(0.8f, 1.2f), false, 6);
        s_Far = false;
        tg.Flush();
    }

    static void VDumpster(Group g, Vector3 p, float yaw)
    {
        var m = TR(p, yaw);
        Bx(g[cGreen], m, V(0, 0.65f, 0), V(1.9f, 1.1f, 1.0f), 0.08f, 2);
        Bx(g[mIron], m, V(0, 1.24f, 0), V(2.0f, 0.1f, 1.1f), 0.04f);
        foreach (float s in new[] { -0.8f, 0.8f }) g[cTyre].Lathe(At(m, V(s, 0.12f, -0.4f), V(0, 0, 90)), Torus(0.08f, 0.04f, 5), 10);
        Mark(p, 1.4f);
    }

    // =====================================================================================================================================================
    // RECORDS: Place_Records12. The shop front at z 4.4 (x -13.9 .. -1.5), the basement cutaway east of it (x -1.5 .. 14, z 4.4 .. 14.2) with the stage at its
    // north end, the street (z -2 .. -6.8) and the south walk. Walkable square +-13.5; every blocker of the live scene stays.
    // =====================================================================================================================================================

    static void VRecords()
    {
        VMaterials2();
        var gr = VG("Ground", true, 0.7f, false);
        gr[mSidewalk].Box(V(0, -0.07f, 4f), V(140f, 0.1f, 140f), 0f, 0, 0);
        gr[mRoad].Box(V(0, -0.05f, -4.4f), V(140f, 0.1f, 4.8f), 0f, 0, 0);                         // the street z -6.8 .. -2.0
        gr[mSidewalk].Box(V(0, -0.05f, 1.2f), V(36f, 0.1f, 6.4f), 0f, 0, 0);                       // the north walk z -2 .. 4.4
        gr[mSidewalk].Box(V(0, -0.05f, -10.4f), V(36f, 0.1f, 7.2f), 0f, 0, 0);                     // the south walk z -14 .. -6.8
        foreach (float z in new[] { -2.45f, -6.35f }) { VBand(gr, mBrickPave, V(-14.4f, 0, z), V(-2.4f, 0, z), 0.8f); VBand(gr, mBrickPave, V(2.4f, 0, z), V(14.4f, 0, z), 0.8f); }
        for (int i = 0; i < 5; i++) VBand(gr, mTrimWhite, V(-1.8f + i * 0.9f, 0, -2.95f), V(-1.8f + i * 0.9f, 0, -5.85f), 0.5f);
        for (float x = -18f; x < 18f; x += 3.6f) if (Mathf.Abs(x) > 3f && Mathf.Abs(x) < 14.5f) { VBand(gr, cYellow, V(x - 0.8f, 0, -4.15f), V(x + 0.8f, 0, -4.15f), 0.12f); VBand(gr, cYellow, V(x - 0.8f, 0, -4.65f), V(x + 0.8f, 0, -4.65f), 0.12f); }
        VKerb(gr, -2.0f, -60f, 60f, -2.2f, 2.2f); VKerb(gr, -6.8f, -60f, 60f, -2.2f, 2.2f);
        VManhole(gr, V(5.5f, 0, -3.3f)); VManhole(gr, V(-6.5f, 0, -5.6f));
        MarkRect(-14f, -7f, 14f, -1.8f);
        // the north walk in front of the shop: brick border, courses, a medallion; the cellar floor; the south walk's path and rounds
        VBand(gr, mBrickPave, V(-14.5f, 0, -1.55f), V(14.5f, 0, -1.55f), 0.5f); VBand(gr, mBrickPave, V(-14.5f, 0, 4.1f), V(-1.5f, 0, 4.1f), 0.4f);
        for (float x = -12f; x <= -1.9f; x += 3f) VBand(gr, mBrickPave, V(x, 0, -1.3f), V(x, 0, 3.8f), 0.14f);
        VBand(gr, mBrickPave, V(-14.5f, 0, 1.2f), V(-1.5f, 0, 1.2f), 0.14f);
        VDisc(gr, mBrickPave, V(-5.5f, 0, 1.4f), 1.7f); VRing(gr, mStone, V(-5.5f, 0, 1.4f), 1.9f, 0.16f);
        VBand(gr, mBrickPave, V(1.5f, 0, -1.3f), V(1.5f, 0, 3.9f), 3.0f, 0.004f, 0.012f);
        for (float x = 3f; x <= 13f; x += 3.3f) VBand(gr, mBrickPave, V(x, 0, -1.3f), V(x, 0, 4.1f), 0.14f);
        MarkRect(-14f, -1.8f, 14f, 4.2f);
        gr[vCellar].Box(V(6.25f, -0.045f, 9.3f), V(15.5f, 0.1f, 9.8f), 0f, 0, 0);
        for (float x = 0f; x < 14f; x += 2.2f) VBand(gr, mStone, V(x, 0, 4.7f), V(x, 0, 14f), 0.05f, 0.02f);
        for (float z = 5.4f; z < 14f; z += 2.2f) VBand(gr, mStone, V(-1.4f, 0, z), V(14f, 0, z), 0.05f, 0.02f);
        VBand(gr, mBrickPave, V(0, 0, -7.4f), V(0, 0, -14f), 3.0f, 0.004f, 0.012f);
        VBand(gr, mBrickPave, V(-14.5f, 0, -7.35f), V(14.5f, 0, -7.35f), 0.5f);
        VDisc(gr, mBrickPave, V(-8f, 0, -10.6f), 1.8f); VRing(gr, mStone, V(-8f, 0, -10.6f), 2.0f, 0.16f);
        VDisc(gr, mBrickPave, V(8f, 0, -10.6f), 1.8f); VRing(gr, mStone, V(8f, 0, -10.6f), 2.0f, 0.16f);
        MarkRect(-14f, 4.4f, 14f, 14.2f); MarkRect(-14f, -14f, 14f, -7f);
        gr.Flush();

        var fx = VG("Furniture", false);
        VRecordShop();
        VCellar();
        VStage(new StageP { cx = 8f, cz = 11.2f, W = 8f, D = 4.4f, h = 0.35f, rampLen = 0.6f, wallH = 3.8f, trussH = 3.55f, deck = mWoodDark, trim = cOrange, wall = vDark, speakers = false, stars = false });
        // the three vinyls on the stage wall, amps and the drums
        var vg = VG("Fx_StageGear", true, 0.4f);
        foreach (var (x, y, d, c) in new[] { (5.6f, 2.35f, 1.5f, cTeal), (8.0f, 2.6f, 2.1f, cOrange), (10.5f, 2.3f, 1.4f, cPink) })
        {
            var vm = At(Matrix4x4.identity, V(x, y, 13.35f), V(-90, 0, 0));
            vg[cBlack].Lathe(vm, new[] { V2(0, 0), V2(d / 2f, 0), V2(d / 2f, 0.05f), V2(0, 0.05f) }, 30);
            vg[c].Lathe(vm, new[] { V2(0, 0.051f), V2(d * 0.19f, 0.051f), V2(d * 0.19f, 0.056f), V2(0, 0.056f) }, 20);
        }
        VAmp(vg, V(4.7f, 0.35f, 12.2f), 20f, 1.1f); VAmp(vg, V(11.3f, 0.35f, 12.2f), -20f, 1.1f);
        VDrumKit(vg, V(8f, 0.35f, 11.9f), 0f, cRed);
        BxR(vg[cBlack], Matrix4x4.identity, V(7.0f, 0.55f, 9.7f), V(-25, 0, 0), V(0.8f, 0.35f, 0.45f), 0.05f);
        vg.Flush();
        VBassCaseAndCat(fx, V(2.5f, 0, 9.3f), 12f);
        // the street: lamps, hydrant, dumpster, bin, benches, trees in planters, a bike rack, the sale table, cars
        // lead (12P, advisor 12-04 follow-up 1): each lamp post is its own Fade12_ object (as VEN12D did for rec), so it fades near the lens
        { int lk = 0; foreach (float x in new[] { -12.3f, -4.2f, 4.3f, 12.3f }) SoloLamp(fx, V(x, 0, -1.55f), "Records", ++lk); }
        VHydrant(fx, V(-1.9f, 0, -1.6f)); VDumpster(fx, V(13.0f, 0, 1.6f), -90f); Bin(fx, V(0.9f, 0, -1.6f));
        foreach (var q in new[] { V(-4.2f, 0, -9.6f), V(4.2f, 0, -9.6f), V(10.5f, 0, -12.2f) }) Bench(fx, q, 0f);
        foreach (var q in new[] { V(-11.8f, 0, -9.2f), V(11.8f, 0, -9.6f), V(-13f, 0, -12.8f), V(13f, 0, -12.4f) }) { Planter(fx, q, 1.6f, 1.6f); Tree(fx, q + V(0, 0.55f, 0), 0.55f, false, 12, SoloTree("Records")); }
        BikeRack(fx, V(7.5f, 0, -12.4f), 0f, 3);
        VSaleTable(fx, V(-9.4f, 0, 2.3f));
        foreach (var q in new[] { V(-13.3f, 0, 0.8f), V(13.4f, 0, 3.6f) }) Pot(fx, q, 1.0f);
        SandwichBoard(fx, V(-3.0f, 0, 1.8f));
        VCar("Wagon", V(9.0f, 0, -5.3f), 90f, vCarTeal, false);
        VCar("Hatch", V(-8.4f, 0, -3.5f), -90f, vCarRed, false);
        for (int i = 0; i < 3; i++) StringLights(fx, V(-12.3f + i * 8.25f, 3.5f, -1.55f), V(-4.2f + i * 8.25f, 3.5f, -1.55f), 0.45f);
        StringLights(fx, V(-4.2f, 3.5f, -1.55f), V(-4.6f, 3.4f, 3.4f), 0.7f); StringLights(fx, V(4.3f, 3.5f, -1.55f), V(4.5f, 3.4f, 4.3f), 0.7f);
        fx.Flush();
        VEdges(1, 14.8f, new[] { "pizza", "laundry", "comics", "tailor", "diner" }, new[] { "bikes", "bakery", "radio", "vintage", "cafe" });
    }

    static void VSaleTable(Group g, Vector3 p)
    {
        Bx(g[mWood], Matrix4x4.identity, p + V(0, 0.85f, 0), V(2.6f, 0.08f, 0.9f), 0.03f);
        foreach (float lx in new[] { -1.15f, 1.15f }) Bx(g[mIron], Matrix4x4.identity, p + V(lx, 0.42f, 0), V(0.08f, 0.85f, 0.7f), 0.03f);
        for (int c = 0; c < 2; c++)
        {
            Bx(g[mWoodDark], Matrix4x4.identity, p + V(-0.6f + c * 1.2f, 1.02f, 0f), V(1.0f, 0.28f, 0.6f), 0.03f);
            VSleeves(g, p.x - 1.05f + c * 1.2f, p.x - 0.15f + c * 1.2f, 1.14f, p.z - 0.05f, 0.5f, 8f, c * 2);
        }
        Mark(p, 1.8f);
    }

    static void VBassCaseAndCat(Group g, Vector3 p, float yaw)
    {
        var m = Matrix4x4.TRS(p, Quaternion.Euler(0, yaw, 0), Vector3.one);
        Bx(g[cBlack], m, V(0, 0.2f, 0), V(1.7f, 0.4f, 0.62f), 0.08f, 2);
        Bx(g[cGrey], m, V(0, 0.43f, 0), V(1.62f, 0.06f, 0.55f), 0.03f);
        foreach (float lx in new[] { -0.55f, 0.55f }) Bx(g[mSteel], m, V(lx, 0.32f, -0.32f), V(0.18f, 0.1f, 0.03f), 0.01f);
        Bx(g[mSteel], m, V(0, 0.28f, -0.32f), V(0.34f, 0.05f, 0.03f), 0.01f);
        foreach (float cx in new[] { -0.8f, 0.8f }) Bx(g[mSteel], m, V(cx, 0.2f, 0), V(0.08f, 0.42f, 0.64f), 0.02f);
        // the cat: a ginger loaf on the lid, its own object so it can breathe
        var cat = new GameObject("Cat"); cat.transform.SetParent(s_Root, false); cat.transform.position = m.MultiplyPoint3x4(V(0.1f, 0.47f, 0)); cat.transform.rotation = Quaternion.Euler(0, yaw, 0);
        var b = new RMB();
        b.Ball(V(0, 0.2f, 0), V(0.85f, 0.42f, 0.5f), 14, 0);                       // body
        b.Ball(V(-0.05f, 0.1f, -0.16f), V(0.55f, 0.2f, 0.3f), 10, 1);              // belly
        b.Ball(V(0.42f, 0.26f, -0.08f), V(0.38f, 0.32f, 0.34f), 12, 0);            // head
        foreach (float ez in new[] { -0.2f, 0.04f }) b.Ball(V(0.5f, 0.46f, ez), V(0.1f, 0.12f, 0.08f), 8, 0);   // ears
        foreach (float ez in new[] { -0.19f, 0.03f }) b.Ball(V(0.6f, 0.3f, ez - 0.03f), V(0.02f, 0.03f, 0.1f), 6, 4);   // closed eyes
        b.Ball(V(0.61f, 0.23f, -0.08f), V(0.05f, 0.04f, 0.05f), 6, 3);             // nose
        for (int i = 0; i < 6; i++) { float a = i / 5f * 2.2f; b.Ball(V(-0.35f - Mathf.Sin(a) * 0.28f, 0.1f, -0.2f - (1f - Mathf.Cos(a)) * 0.3f), V(0.14f, 0.14f, 0.14f), 8, i % 2 == 0 ? 0 : 2); }
        b.Ball(V(0.45f, 0.06f, -0.3f), V(0.14f, 0.1f, 0.14f), 8, 1);               // a paw
        s_Verts += b.VertexCount;
        var mesh = b.SaveTo(s_V.mesh, "t12_cat", false);
        cat.AddComponent<MeshFilter>().sharedMesh = mesh;
        cat.AddComponent<MeshRenderer>().sharedMaterials = new[] { cOrange, cWhite, cBrown, cPink, cBlack };
        cat.AddComponent<PropBreathe>();
        Mark(p, 1.0f);
    }

    // ---- the record shop ----

    static void VRecordShop()
    {
        var g = new Group("Fx_RecordShop", Node("Fx_RecordShop", s_Root), true, 0.45f) { meshOut = s_V.mesh };
        var bm = TR(V(-7.7f, 0, 4.4f));            // local x = world x + 7.7; front plane z = 4.4, the body runs north
        const float W = 12.4f, D = 9.8f, H = 6.2f;
        Bx(g[mBrickRed], bm, V(0, H / 2f, D - 0.2f), V(W, H, 0.4f), 0.06f);
        foreach (float s in new[] { -1f, 1f }) Bx(g[mBrickRed], bm, V(s * (W / 2f - 0.2f), H / 2f, D / 2f), V(0.4f, H, D), 0.06f);
        // the front: piers, a band over the openings, sills under the windows
        foreach (var (x0, x1) in new[] { (-13.9f, -12.0f), (-8.0f, -7.0f), (-5.0f, -4.0f), (-2.0f, -1.5f) })
            Bx(g[mBrickRed], bm, V((x0 + x1) / 2f + 7.7f, H / 2f, 0.2f), V(x1 - x0, H, 0.4f), 0.05f);
        Bx(g[mBrickRed], bm, V(0, (3.4f + H) / 2f, 0.2f), V(W, H - 3.4f, 0.4f), 0.05f);
        foreach (var (cx, w) in new[] { (-10.0f, 4.0f), (-3.0f, 2.0f) })
        {
            float lx = cx + 7.7f;
            Bx(g[mBrickRed], bm, V(lx, 0.45f, 0.2f), V(w, 0.9f, 0.4f), 0.04f);
            g[mGlassShop].Box(At(bm, V(lx, (0.9f + 3.4f) / 2f, 0.22f)), V(w - 0.1f, 2.5f, 0.02f), 0f, 0, 0);
            Bx(g[mIron], bm, V(lx, 3.38f, 0.1f), V(w + 0.1f, 0.12f, 0.16f), 0.03f); Bx(g[mIron], bm, V(lx, 0.94f, 0.08f), V(w + 0.2f, 0.08f, 0.3f), 0.03f);
            foreach (float s in new[] { -1f, 1f }) Bx(g[mIron], bm, V(lx + s * w / 2f, 2.15f, 0.1f), V(0.1f, 2.5f, 0.16f), 0.03f);
            Bx(g[mIron], bm, V(lx, 2.15f, 0.12f), V(0.06f, 2.5f, 0.1f), 0.02f);
            Bx(g[mWoodDark], bm, V(lx, 1.05f, 0.95f), V(w - 0.4f, 0.3f, 0.7f), 0.03f);
            Bx(g[mWoodDark], bm, V(lx, 2.45f, 1.6f), V(w - 0.4f, 0.08f, 0.5f), 0.02f);
            s_Windows.Add(bm.MultiplyPoint3x4(V(lx, 2.2f, 1.8f)));
        }
        VSleeves(g, -11.7f, -8.3f, 1.2f, 4.4f + 0.7f, 0.62f, 8f, 0); VSleeves(g, -11.7f, -8.3f, 2.5f, 4.4f + 1.35f, 0.7f, 0f, 3);
        VSleeves(g, -3.7f, -2.3f, 1.2f, 4.4f + 0.7f, 0.62f, 8f, 5); VSleeves(g, -3.7f, -2.3f, 2.5f, 4.4f + 1.35f, 0.7f, 0f, 1);
        // the door: leaf, frame, glass, a knob, an OPEN sign, the boombox on the counter inside
        float dx = -6f + 7.7f;
        Bx(g[mIron], bm, V(dx, 3.0f, 0.1f), V(2.2f, 0.12f, 0.2f), 0.03f);
        foreach (float s in new[] { -1f, 1f }) Bx(g[mIron], bm, V(dx + s * 1.05f, 1.5f, 0.1f), V(0.12f, 3.0f, 0.2f), 0.03f);
        Bx(g[mWoodNavy], bm, V(dx, 1.4f, 0.28f), V(1.8f, 2.8f, 0.07f), 0.03f);
        g[mGlassWinB].Box(At(bm, V(dx, 1.9f, 0.23f)), V(1.2f, 1.6f, 0.02f), 0f, 0, 0);
        g[mBrass].Ball(V3(bm, dx + 0.7f, 1.1f, 0.18f), Vector3.one * 0.09f, 8);
        Bx(g[mStone], bm, V(dx, -0.01f, -0.3f), V(2.4f, 0.12f, 0.6f), 0.03f);
        Bx(g[cOrange], bm, V(dx, 2.35f, 0.18f), V(0.8f, 0.3f, 0.04f), 0.02f);
        SignText(s_Root, "OPEN", bm.MultiplyPoint3x4(V(dx, 2.35f, 0.15f)), 0f, new Vector2(0.7f, 0.22f), Color.white);
        Bx(g[mWood], bm, V(dx, 0.5f, 2.2f), V(2.2f, 1.0f, 0.7f), 0.04f);
        Bx(g[cNavy], bm, V(dx, 1.25f, 2.2f), V(1.0f, 0.55f, 0.4f), 0.08f);
        foreach (float sx in new[] { -0.28f, 0.28f }) g[cWhite].Lathe(At(bm, V(dx + sx, 1.25f, 2.0f), V(90, 0, 0)), Cyl(0.15f, 0.02f), 12);
        // the inside: floor and a lit back panel
        Bx(g[mWood], bm, V(0, 0.03f, D / 2f), V(W - 0.8f, 0.06f, D - 0.6f), 0.01f, 1);
        Bx(g[mInterior], bm, V(0, 1.8f, 4.4f), V(W - 0.8f, 3.2f, 0.06f), 0f, 0);
        // the awning (teal and cream), the sign board, the big vinyl's bracket, the roof
        Awning(g, bm, -W / 2f + 0.4f, W / 2f - 0.4f, 3.4f, 1.9f, 0.95f, aTealWhite);
        SignBoard(g, g.parent, bm, 0.5f, 4.4f, 4.4f, 0.5f, cBlack, mTrimCream, "records", Hex("#fff1dc"));
        Bx(g[mTrimCream], bm, V(0, H + 0.2f, 0.3f), V(W + 0.6f, 0.22f, 0.8f), 0.05f);
        Bx(g[mRoofFlat], bm, V(0, H + 0.1f, D / 2f), V(W - 0.4f, 0.1f, D - 0.4f), 0f, 0);
        Bx(g[mSteel], bm, V(2.2f, H + 0.55f, 4.6f), V(1.6f, 0.9f, 1.2f), 0.06f); g[cBlack].Lathe(bm.MultiplyPoint3x4(V(2.2f, H + 1.02f, 4.6f)), Cyl(0.45f, 0.03f), 14);
        Bx(g[mSteel], bm, V(-3.8f, H + 0.55f, 6.6f), V(0.9f, 0.9f, 0.9f), 0.06f);
        Bx(g[mIron], bm, V(-4.2f, 4.95f, -0.1f), V(0.5f, 0.5f, 0.2f), 0.03f);
        g.Flush();
        VVinylObject("BigVinyl", s_Root, V(-11.9f, 4.95f, 4.4f - 0.55f), 3.0f, cOrange, true, -14f);
        Mark(V(-8f, 0, 4.4f), 3.2f);
    }

    // ---- the cellar (basement room) ----

    static void VCellar()
    {
        var g = new Group("Fx_Cellar", Node("Fx_Cellar", s_Root), true, 0.45f) { meshOut = s_V.mesh };
        const float xa = -1.5f, xb = 14.0f, z0 = 4.4f, z1 = 14.2f;
        var id = Matrix4x4.identity;
        Bx(g[mBrickOld], id, V(xb + 0.1f, 3.25f, (z0 + z1) / 2f), V(0.4f, 6.5f, z1 - z0), 0.05f);
        Bx(g[mBrickOld], id, V((xa + xb) / 2f, 3.25f, z1 - 0.1f), V(xb - xa + 0.4f, 6.5f, 0.4f), 0.05f);
        Bx(g[mBrickOld], id, V((xa + xb) / 2f, 0.15f, z0 + 0.1f), V(xb - xa, 0.3f, 0.3f), 0.05f);
        Bx(g[mStone], id, V((xa + xb) / 2f, 0.33f, z0 + 0.1f), V(xb - xa + 0.1f, 0.06f, 0.4f), 0.02f);
        foreach (float bx in new[] { 0.7f, 12.9f }) Bx(g[mWoodDark], id, V(bx, 3.1f, 6.9f), V(0.3f, 0.3f, 5.0f), 0.04f);
        Rod(g[mSteel], V(1.7f, 2.85f, 4.4f), V(1.7f, 2.85f, 9.4f), 0.16f); Rod(g[mBrass], V(12.0f, 2.8f, 4.4f), V(12.0f, 2.8f, 9.4f), 0.1f);
        foreach (var (a, b) in new[] { (V(2.6f, 3.0f, 4.6f), V(2.6f, 3.0f, 9.0f)), (V(11.6f, 3.0f, 4.6f), V(11.6f, 3.0f, 9.0f)), (V(2.6f, 3.0f, 9.0f), V(11.6f, 3.0f, 9.0f)) }) StringLights(g, a, b, 0.5f, 0.7f);
        foreach (float px in new[] { 0.7f, 12.9f }) { Rod(g[cBlack], V(px, 3.0f, 5.6f), V(px, 2.8f, 5.6f), 0.03f); g[mLantern].Ball(V(px, 2.55f, 5.6f), Vector3.one * 0.42f, 10); s_Bulbs.Add(V(px, 2.55f, 5.6f)); }
        // the blade sign BASEMENT on a pole at the shop's corner
        Rod(g[cBlack], V(-0.6f, 0f, 3.0f), V(-0.6f, 5.5f, 3.0f), 0.12f);
        Bx(g[cBlack], id, V(1.75f, 4.85f, 3.0f), V(4.7f, 1.0f, 0.16f), 0.05f);
        Bx(g[mIron], id, V(1.75f, 4.85f, 3.07f), V(4.84f, 1.14f, 0.05f), 0.03f);
        SignText(s_Root, "BASEMENT >", V(1.75f, 4.85f, 2.9f), 0f, new Vector2(4.3f, 0.7f), Hex("#ffb02e"));
        // the stair from the shop: eleven steps along the back wall, a rail, a warm door at the top
        const int steps = 11;
        for (int i = 0; i < steps; i++)
        {
            float x = 3.2f - i * 0.4f, top = 0.3f * (i + 1);
            Bx(g[mBrickOld], id, V(x, top / 2f, 13.2f), V(0.4f, top, 1.3f), 0.01f, 0);
            Bx(g[mWoodDark], id, V(x, top + 0.02f, 13.2f), V(0.42f, 0.05f, 1.34f), 0.01f, 0);
        }
        for (int i = 0; i < steps; i += 2) Rod(g[cBlack], V(3.2f - i * 0.4f, 0.3f * (i + 1), 12.55f), V(3.2f - i * 0.4f, 0.3f * (i + 1) + 0.9f, 12.55f), 0.05f);
        Rod(g[cBlack], V(3.2f, 1.2f, 12.55f), V(3.2f - (steps - 1) * 0.4f, 0.3f * steps + 0.9f, 12.55f), 0.06f);
        Bx(g[mInterior], id, V(-1.08f, 3.6f, 13.2f), V(0.08f, 1.5f, 1.05f), 0f, 0);
        foreach (float z in new[] { 12.6f, 13.8f }) Bx(g[cBlack], id, V(-1.06f, 3.6f, z), V(0.14f, 1.7f, 0.12f), 0.02f);
        Bx(g[cBlack], id, V(-1.06f, 4.45f, 13.2f), V(0.14f, 0.12f, 1.3f), 0.02f);
        s_Windows.Add(V(-0.7f, 3.4f, 13.2f));
        // posters on the shop's east wall (the cellar's west wall)
        Material[] pc = { cOrange, cTeal, cPink, cYellow, cPurple };
        for (int i = 0; i < 5; i++)
        {
            float pz = 5.6f + i * 1.9f; if (pz > 11f) break;
            Bx(g[pc[i]], id, V(-1.07f, 2.0f + (i % 2) * 0.45f, pz), V(0.04f, 1.1f, 0.85f), 0.01f, 0);
            Bx(g[cWhite], id, V(-1.045f, 2.0f + (i % 2) * 0.45f, pz), V(0.02f, 0.4f, 0.4f), 0f, 0);
        }
        g.Flush();
    }

    // =====================================================================================================================================================
    // REC: Place_Rec12. The yard (spawn, the half court on the west, the exit on the east), the gym as a cutaway behind a low front wall at z 2.6 with a wide
    // doorway, the stage at the north (x -4.5 .. 4.5, z 9 .. 13.4), chairs west, bleachers and the judges east. Every blocker of the live scene stays.
    // =====================================================================================================================================================

    static void VRec()
    {
        VMaterials2();
        const float GymZ = 2.6f;
        var gr = VG("Ground", true, 0.7f, false);
        gr[mSidewalk].Box(V(0, -0.07f, 4f), V(140f, 0.1f, 140f), 0f, 0, 0);
        gr[mSidewalk].Box(V(0, -0.05f, -5.7f), V(29f, 0.1f, 16.6f), 0f, 0, 0);                 // the yard z -14 .. 2.6
        gr[mWood].Box(V(0, -0.045f, 8.5f), V(28.2f, 0.1f, 11.8f), 0f, 0, 0);                   // the gym floor z 2.6 .. 14.4
        // the half court (west of the yard), its key and lines, the arc in short bars
        gr[vCourt].Box(V(-7.8f, 0.01f, -6.6f), V(8.2f, 0.02f, 9.4f), 0f, 0, 0);
        VBand(gr, vKey, V(-7.8f, 0, -5.4f), V(-7.8f, 0, -2.0f), 2.8f, 0.034f, 0.004f);
        foreach (var (a, b) in new[] { (V(-11.7f, 0, -11.2f), V(-3.9f, 0, -11.2f)), (V(-11.7f, 0, -2.0f), V(-3.9f, 0, -2.0f)), (V(-11.8f, 0, -11.2f), V(-11.8f, 0, -2.0f)), (V(-3.8f, 0, -11.2f), V(-3.8f, 0, -2.0f)),
                                       (V(-9.2f, 0, -5.4f), V(-9.2f, 0, -2.0f)), (V(-6.4f, 0, -5.4f), V(-6.4f, 0, -2.0f)), (V(-9.25f, 0, -5.4f), V(-6.35f, 0, -5.4f)) })
            VBand(gr, cWhite, a, b, 0.1f, 0.07f, 0.004f);
        for (int i = 0; i < 17; i++)
        {
            float a0 = Mathf.Lerp(-80f, 80f, i / 17f) * Mathf.Deg2Rad, a1 = Mathf.Lerp(-80f, 80f, (i + 0.8f) / 17f) * Mathf.Deg2Rad;
            VBand(gr, cWhite, V(-7.8f + Mathf.Sin(a0) * 3.5f, 0, -5.4f - Mathf.Cos(a0) * 3.5f), V(-7.8f + Mathf.Sin(a1) * 3.5f, 0, -5.4f - Mathf.Cos(a1) * 3.5f), 0.1f, 0.07f, 0.004f);
        }
        MarkRect(-12f, -11.4f, -3.6f, -1.8f);
        // the yard: brick border and courses, the path through the doorway, a red carpet, the gym floor's lines
        VBand(gr, mBrickPave, V(-14.5f, 0, 2.2f), V(14.5f, 0, 2.2f), 0.5f); VBand(gr, mBrickPave, V(-14.5f, 0, -13.6f), V(14.5f, 0, -13.6f), 0.5f);
        for (float x = -2f; x <= 14f; x += 4f) VBand(gr, mBrickPave, V(x, 0, -13.3f), V(x, 0, 1.9f), 0.14f);
        for (float z = -10f; z < 1.9f; z += 3.9f) VBand(gr, mBrickPave, V(-3.4f, 0, z), V(14.5f, 0, z), 0.14f);
        VBand(gr, mBrickPave, V(0, 0, -13.3f), V(0, 0, 2.2f), 3.2f, 0.004f, 0.012f);
        VBand(gr, cRed, V(0, 0, -1.5f), V(0, 0, 4.1f), 3.2f, 0.04f, 0.016f);
        VDisc(gr, mBrickPave, V(7.4f, 0, -9.6f), 1.8f); VRing(gr, mStone, V(7.4f, 0, -9.6f), 2.0f, 0.16f);
        VManhole(gr, V(5.5f, 0, -3.0f)); VManhole(gr, V(-1.5f, 0, -8.8f));
                MarkRect(-3.4f, -13.8f, 14f, 2.4f);
        VBand(gr, cWhite, V(-12f, 0, 3.3f), V(12f, 0, 3.3f), 0.12f, 0.07f, 0.004f);
        VBand(gr, cWhite, V(-12f, 0, 3.3f), V(-12f, 0, 13.9f), 0.12f, 0.07f, 0.004f); VBand(gr, cWhite, V(12f, 0, 3.3f), V(12f, 0, 13.9f), 0.12f, 0.07f, 0.004f); VBand(gr, cWhite, V(0, 0, 3.3f), V(0, 0, 13.9f), 0.12f, 0.07f, 0.004f);
        VRing(gr, cWhite, V(0, 0, 6.8f), 2.6f, 0.12f, 0.06f);
        MarkRect(-14f, 2.6f, 14f, 14.2f);
        gr.Flush();

        var fx = VG("Furniture", false);
        VRecYard(fx);
        VRecGym();
        VStage(new StageP { cx = 0f, cz = 11.2f, W = 9f, D = 4.4f, h = 0.45f, rampLen = 0.7f, wallH = 4.6f, trussH = 5.0f, speakerOff = 3.9f, deck = mWood, trim = cRed, wall = vBlue, speakers = true, stars = false });
        // the banner on the stage wall and the gear
        var bg = VG("Fx_StageGear", true, 0.4f);
        Bx(bg[cRed], Matrix4x4.identity, V(0f, 3.0f, 13.34f), V(7.2f, 1.9f, 0.1f), 0.04f);
        Bx(bg[cWhite], Matrix4x4.identity, V(0f, 3.0f, 13.39f), V(7.4f, 2.1f, 0.05f), 0.03f);
        VDrumKit(bg, V(0f, 0.45f, 12.0f), 0f, cRed);
        VAmp(bg, V(-3.4f, 0.45f, 12.4f), 16f, 1.05f); VAmp(bg, V(3.4f, 0.45f, 12.4f), -16f, 1.05f);
        bg.Flush();
        SignText(s_Root, "BATTLE OF", V(0f, 3.4f, 13.27f), 0f, new Vector2(6.2f, 0.7f), Color.white);
        SignText(s_Root, "THE BANDS", V(0f, 2.55f, 13.27f), 0f, new Vector2(6.2f, 0.7f), Hex("#ffd23a"));
        VRecSeating(fx);
        VEdges(2, 14.8f, new[] { "gym shop", "library", "diner", "school", "pharmacy" }, new[] { "bikes", "bakery", "florist", "arcade", "deli" });
        fx.Flush();
    }

    static void VRecYard(Group fx)
    {
        const float GymZ = 2.6f;
        var g = new Group("Fx_RecYard", Node("Fx_RecYard", s_Root), true, 0.45f) { meshOut = s_V.mesh };
        var id = Matrix4x4.identity;
        // the front wall of the gym: low walls either side of a wide doorway, a navy stripe, a white cap, posts with red balls
        foreach (float sx in new[] { -1f, 1f })
        {
            float cx = sx * 11.4f;
            Bx(g[mPlasterPale], id, V(cx, 0.6f, GymZ), V(5.6f, 1.2f, 0.5f), 0.05f);
            Bx(g[vBlue], id, V(cx, 0.8f, GymZ - 0.27f), V(5.6f, 0.22f, 0.06f), 0.02f);
            Bx(g[mTrimWhite], id, V(cx, 1.25f, GymZ), V(5.8f, 0.14f, 0.7f), 0.04f);
            Bx(g[vBlue], id, V(sx * 8.4f, 1.5f, GymZ), V(0.5f, 3.0f, 0.5f), 0.08f);
            g[cRed].Ball(V(sx * 8.4f, 3.15f, GymZ), Vector3.one * 0.5f, 12);
        }
        // the sign wall REC CENTER
        Bx(g[vBlue], id, V(8.6f, 0.65f, -0.9f), V(8.6f, 1.3f, 0.5f), 0.05f);
        Bx(g[mTrimWhite], id, V(8.6f, 1.35f, -0.9f), V(8.8f, 0.14f, 0.7f), 0.04f);
        Bx(g[cRed], id, V(8.6f, 1.2f, -1.17f), V(8.6f, 0.07f, 0.04f), 0.01f);
        SignText(s_Root, "REC CENTER", V(8.6f, 0.68f, -1.2f), 0f, new Vector2(7.4f, 0.8f), Color.white);
        // flags beside the doorway, the hoop at the end of the court
        Color[] fc = { Hex("#e8503a"), Hex("#ffd23a"), Hex("#3f64a8") };
        Material[] fm = { cRed, cYellow, cBlue };
        for (int i = 0; i < 3; i++)
        {
            float x = -6.4f + i * 0.9f;
            Rod(g[mSteel], V(x, 0, -0.2f), V(x, 4.4f, -0.2f), 0.07f);
            BxR(g[fm[i]], id, V(x + 0.45f, 3.85f - i * 0.12f, -0.2f), V(0, 0, (i - 1) * 4f), V(0.8f, 0.5f, 0.03f), 0.01f, 0);
        }
        Rod(g[mSteel], V(-7.8f, 0, -1.3f), V(-7.8f, 3.4f, -1.3f), 0.14f); Rod(g[mSteel], V(-7.8f, 3.2f, -1.3f), V(-7.8f, 3.2f, -2.1f), 0.1f);
        Bx(g[mTrimWhite], id, V(-7.8f, 3.55f, -2.2f), V(1.8f, 1.15f, 0.06f), 0.02f);
        Bx(g[cRed], id, V(-7.8f, 3.4f, -2.25f), V(0.6f, 0.45f, 0.02f), 0.01f, 0);
        g[cOrange].Lathe(V(-7.8f, 3.1f, -2.65f), Torus(0.42f, 0.03f, 6), 18);
        g[cOrange].Ball(V(-6.2f, 0.19f, -4.6f), Vector3.one * 0.38f, 12);
        g.Flush();
        // benches facing the path, a bike rack, lamps, trees in pits, planters where the bushes were
        Bench(fx, V(-2.8f, 0, -4.0f), 90f); Bench(fx, V(2.8f, 0, -4.0f), -90f); Bench(fx, V(-3.4f, 0, -11.8f), 90f);
        BikeRack(fx, V(7.9f, 0, -5.2f), 0f, 3);
        // VEN12D (close-camera clutter): each lamp post is an object of its own (Fade12_, probe-lit) so it fades when it stands between the lens and her
        { int lk = 0; foreach (float x in new[] { -2.9f, 2.9f }) { var lg = new Group("lamp", fx.parent, false) { meshOut = fx.meshOut }; Lamp(lg, V(x, 0, -1.2f)); lg.FlushAs("Fade12_Lamp_Rec_" + (++lk).ToString("00")); } }
        foreach (var q in new[] { V(12.4f, 0, -3.2f), V(11.8f, 0, -13f), V(-13f, 0, -13.2f), V(13f, 0, 0.2f), V(3.8f, 0, -12.8f) }) { TreePit(fx, q); Tree(fx, q, 0.7f, false, 12, SoloTree("Rec")); }
        foreach (var q in new[] { V(5.2f, 0, -6.8f), V(9.4f, 0, -12.8f), V(-13f, 0, -5.0f), V(13f, 0, -7f) }) Planter(fx, q, 1.2f, 1.2f);
        for (int i = 0; i < 3; i++) StringLights(fx, V(-8.7f + i * 8.7f, 3.4f, -1.2f), V(-2.9f + i * 8.7f, 3.4f, -1.2f), 0.4f);
        Bin(fx, V(6.2f, 0, -1.5f)); Mailbox(fx, V(13.2f, 0, -9.6f), 270f);
        SandwichBoard(fx, V(-5.3f, 0, 1.2f));
    }

    static void VRecGym()
    {
        const float zA = 2.6f, zB = 14.0f;
        var g = new Group("Fx_Gym", Node("Fx_Gym", s_Root), true, 0.45f) { meshOut = s_V.mesh };
        var id = Matrix4x4.identity;
        foreach (float sx in new[] { -1f, 1f })
        {
            float x = sx * 14.1f, zc = (zA + zB) / 2f, len = zB - zA;
            Bx(g[mPlasterPale], id, V(x, 4.0f, zc), V(0.4f, 8f, len), 0.04f);
            Bx(g[vBlue], id, V(x - sx * 0.12f, 1.3f, zc), V(0.2f, 2.6f, len - 0.2f), 0.03f);
            Bx(g[cRed], id, V(x - sx * 0.12f, 2.72f, zc), V(0.22f, 0.16f, len), 0.02f);
            for (int i = 0; i < 5; i++) Bx(g[mInterior], id, V(x - sx * 0.12f, 5.6f, zA + 1.6f + i * 2.4f), V(0.1f, 1.3f, 1.7f), 0.02f, 0);
            for (float z = zA + 1.2f; z < zB - 0.5f; z += 1.6f) Bx(g[cNavy], id, V(x - sx * 0.23f, 1.3f, z), V(0.03f, 2.55f, 0.07f), 0f, 0);
            // a hoop on each side wall
            Bx(g[mTrimWhite], id, V(sx * 13.8f, 4.1f, 8.6f), V(0.08f, 1.15f, 1.8f), 0.02f);
            Bx(g[cRed], id, V(sx * 13.76f, 3.95f, 8.6f), V(0.02f, 0.45f, 0.6f), 0.01f, 0);
            g[cOrange].Lathe(V(sx * 13.25f, 3.65f, 8.6f), Torus(0.42f, 0.03f, 6), 18);
        }
        Bx(g[mPlasterPale], id, V(0, 4.8f, zB + 0.2f), V(28.8f, 9.6f, 0.4f), 0.04f);
        Bx(g[vBlue], id, V(0, 1.3f, zB - 0.02f), V(27.6f, 2.6f, 0.2f), 0.03f);
        Bx(g[cRed], id, V(0, 2.72f, zB - 0.02f), V(27.6f, 0.16f, 0.22f), 0.02f);
        // the scoreboard high on the back wall
        Bx(g[cBlack], id, V(0, 7.5f, zB - 0.35f), V(7.4f, 2.7f, 0.5f), 0.06f);
        Bx(g[cRed], id, V(0, 9.0f, zB - 0.4f), V(7.6f, 0.2f, 0.6f), 0.04f);
        // bunting along both side walls and the back wall: little flags on a sagging line
        Material[] fm = { cRed, cYellow, cBlue, cWhite };
        void Bunting(Vector3 a, Vector3 b)
        {
            int n = Mathf.RoundToInt((b - a).magnitude / 0.55f);
            Vector3 prev = a, dir = (b - a).normalized;
            for (int i = 1; i <= n; i++)
            {
                float s = i / (float)n;
                Vector3 p = Vector3.Lerp(a, b, s) + Vector3.down * (0.45f * 4f * s * (1f - s));
                Rod(g[cBlack], prev, p, 0.012f, 1); prev = p;
                if (i < n) Bx(g[fm[i % 4]], Matrix4x4.TRS(p + V(0, -0.14f, 0), Quaternion.LookRotation(dir), Vector3.one), V(0, 0, 0), V(0.012f, 0.26f, 0.22f), 0f, 0);
            }
        }
        Bunting(V(-13.7f, 5.0f, 3.2f), V(-13.7f, 5.0f, 13.6f)); Bunting(V(13.7f, 5.0f, 3.2f), V(13.7f, 5.0f, 13.6f)); Bunting(V(-13.6f, 6.2f, 13.7f), V(13.6f, 6.2f, 13.7f));
        g.Flush();
        Color red = Hex("#ff5a4a"), amber = Hex("#ffb02e");
        SignText(s_Root, "HOME", V(-2.1f, 8.4f, zB - 0.62f), 0f, new Vector2(1.7f, 0.55f), red);
        SignText(s_Root, "GUEST", V(2.1f, 8.4f, zB - 0.62f), 0f, new Vector2(1.9f, 0.55f), red);
        SignText(s_Root, "12", V(-2.1f, 7.3f, zB - 0.62f), 0f, new Vector2(1.5f, 1.1f), amber);
        SignText(s_Root, "07", V(2.1f, 7.3f, zB - 0.62f), 0f, new Vector2(1.5f, 1.1f), amber);
        SignText(s_Root, "3", V(0f, 7.3f, zB - 0.62f), 0f, new Vector2(0.8f, 1.1f), amber);
    }

    static void VRecSeating(Group fx)
    {
        var g = new Group("Fx_Seating", Node("Fx_Seating", s_Root), true, 0.4f) { meshOut = s_V.mesh };
        var id = Matrix4x4.identity;
        // folding chairs in a fan facing the stage (the live blockers are on this grid)
        for (int row = 0; row < 5; row++)
            for (int i = 0; i < 6; i++)
            {
                Vector3 p = V(-12.2f + i * 0.78f + row * 0.15f, 0f, 4.4f + row * 1.15f);
                Vector3 to = V(0f, 0f, 10.4f) - p;
                float yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
                var m = Matrix4x4.TRS(p, Quaternion.Euler(0, yaw, 0), Vector3.one);
                Bx(g[vBlue], m, V(0, 0.46f, 0), V(0.42f, 0.05f, 0.4f), 0.02f, 0);
                Bx(g[vBlue], m, V(0, 0.78f, -0.2f), V(0.42f, 0.3f, 0.04f), 0.02f, 0);
                foreach (float lx in new[] { -0.19f, 0.19f }) { Rod(g[mSteel], V3(m, lx, 0f, 0.18f), V3(m, lx, 0.44f, 0.18f), 0.03f, 1); Rod(g[mSteel], V3(m, lx, 0f, -0.18f), V3(m, lx, 0.6f, -0.2f), 0.03f, 1); }
                Mark(p, 0.5f);
            }
        // bleachers on the east wall, three tiers
        Material[] tier = { vBlue, cRed, cYellow };
        for (int i = 0; i < 3; i++)
        {
            Bx(g[tier[i]], id, V(13.15f, 0.3f + i * 0.55f, 9.0f), V(1.7f - i * 0.5f, 0.6f + i * 0.55f, 9.0f), 0.03f);
            Bx(g[mWood], id, V(13.15f, 0.62f + i * 0.55f + 0.02f, 9.0f), V(1.7f - i * 0.5f + 0.04f, 0.05f, 9.04f), 0.02f);
        }
        Mark(V(13.15f, 0, 9f), 5f);
        // the judges' table: a cloth with a red hem, three score cards, mugs
        var m0 = TR(V(9.2f, 0f, 5.9f));
        Bx(g[cWhite], m0, V(0, 0.45f, 0), V(4.8f, 0.9f, 1.0f), 0.04f);
        Bx(g[cRed], m0, V(0, 0.12f, 0), V(4.86f, 0.24f, 1.06f), 0.03f);
        Bx(g[mWood], m0, V(0, 0.93f, 0), V(4.9f, 0.06f, 1.1f), 0.02f);
        for (int i = 0; i < 3; i++)
        {
            float x = -1.5f + i * 1.5f;
            Bx(g[cWhite], m0, V(x, 1.28f, -0.3f), V(0.7f, 0.62f, 0.05f), 0.02f);
            Bx(g[cWhite], m0, V(x, 1.0f, -0.3f), V(0.3f, 0.06f, 0.2f), 0.02f);
            g[cRed].Lathe(m0.MultiplyPoint3x4(V(x + 0.45f, 0.96f, 0.1f)), Cyl(0.09f, 0.1f), 10);
        }
        Mark(V(9.2f, 0, 5.9f), 2.8f);
        // a water cooler and a trophy on its stand at the front of the gym
        g[mSteel].Lathe(V(-3.0f, 0f, 3.4f), Cyl(0.22f, 0.9f), 12);
        g[cBlue].Ball(V(-3.0f, 1.3f, 3.4f), V(0.38f, 0.42f, 0.38f), 12);
        Bx(g[mWoodDark], id, V(3.1f, 0.5f, 3.5f), V(0.6f, 1.0f, 0.6f), 0.04f);
        g[mBrass].Lathe(V(3.1f, 1.0f, 3.5f), new[] { V2(0, 0), V2(0.2f, 0), V2(0.05f, 0.12f), V2(0.05f, 0.2f), V2(0.2f, 0.32f), V2(0.24f, 0.46f), V2(0.02f, 0.46f) }, 14);
        Mark(V(-3f, 0, 3.4f), 0.8f); Mark(V(3.1f, 0, 3.5f), 0.8f);
        g.Flush();
    }
}
