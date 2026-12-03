// Phase 12.3 polish (POLB): shared pieces for the venue scenes' polish round. Editor only; nothing at run time.
//
//   V12Pol.FadeAudit      a measurement: for every walkable metre of a venue, does the follow camera see her (chest and head), and if not, what hides her. Two models:
//                         "all" = the live rule the rooftop, club and theater had (every renderer under 80 m may fade, no twins), "fade12" = the town's rule (only Fade12_
//                         objects under 15 x 20 m fade, and they fade when she stands under them). Logs WT_POLB_AUDIT lines, renders stills of named spots with the
//                         model's fades applied. Opens scenes, saves nothing.
//                         Unity -batchmode -projectPath world_tour_unity -buildTarget WebGL -executeMethod V12Pol.FadeAudit -auditScenes Place_Club12,Place_Theater12
//                           [-auditModel all|fade12|both] [-auditShots "club:-10:0,theater:13.5:-6.1"] [-auditOut dir]
//   V12Pol.FadeModel      the town's fade rule for a V12B venue (FollowCamera.fadeOnly "Fade12_", caps 15 x 20 m, fade when under) with a fade bank of transparent twins
//                         of the Fade12_ objects' materials and of their fast-tier twins (Art12/Venues/Fade/<place>).
//   V12Pol.TourSign       the exit's tour-map signpost in the new look (iron post, a framed enamel board, TOUR in the town's sign lettering, the eight stops as a
//                         row of studs with this stop in gold), replacing the old pixel-lettered TourMapSign at the same spot (the "next stop" pin still hangs over it).
//                         Probe-lit: no rebake needed. V12Pol.SignPass does it in scenes that are not rebuilt (Place_Coffee12, Place_Records12, Place_Rec12).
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

public static class V12Pol
{
    public const string FadeDir = V12B.VDir + "/Fade";

    // ======================================================================== the fade rule

    /// <summary>
    /// The town's fade rule on this scene's follow camera: only Fade12_ objects (own name or parent's) no wider than 15 m and no taller than 20 m fade, they fade when she
    /// stands under them too, and each has transparent twins of its materials (and of their fast-tier twins from <paramref name="sets"/>) in a bank of its own.
    /// The Fade12_ objects should be probe-lit (not lightmapped): the camera's arrival warm-up draws the twins with probe lighting only.
    /// </summary>
    public static FadeBank FadeModel(Scene scene, string place, IList<Slice12Lighting.MatSet> sets, float maxWidth = 15f, float maxHeight = 20f)
    {
        var follow = UnityEngine.Object.FindFirstObjectByType<FollowCamera>(FindObjectsInactive.Include);
        if (follow == null) throw new Exception("no FollowCamera in " + scene.path);
        follow.fadeOnly = new[] { "Fade12_" };
        follow.fadeMaxWidth = maxWidth; follow.fadeMaxHeight = maxHeight;
        follow.fadeWhenUnder = true;
        var fastOf = new Dictionary<Material, Material>();
        if (sets != null) foreach (var s in sets) if (s.dayPretty != null && s.dayFast != null) fastOf[s.dayPretty] = s.dayFast;
        var mats = new List<Material>();
        int fadeable = 0, lightmapped = 0, overCap = 0;
        var names = new List<string>();
        foreach (var r in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            if (r.gameObject.scene != scene) continue;
            string up = r.transform.parent != null ? r.transform.parent.name : "";
            if (!r.name.StartsWith("Fade12_") && !up.StartsWith("Fade12_")) continue;
            Vector3 sz = r.bounds.size;
            if (sz.x > follow.fadeMaxWidth || sz.z > follow.fadeMaxWidth || sz.y > follow.fadeMaxHeight) { overCap++; Debug.Log("WT_POLB_FADE over_cap " + r.name + " " + sz.ToString("F1")); continue; }
            fadeable++;
            names.Add(up.StartsWith("Fade12_") ? up : r.name);
            if ((GameObjectUtility.GetStaticEditorFlags(r.gameObject) & StaticEditorFlags.ContributeGI) != 0 && r.receiveGI == ReceiveGI.Lightmaps) lightmapped++;
            foreach (var m in r.sharedMaterials)
            {
                if (m == null) continue;
                mats.Add(m);
                if (fastOf.TryGetValue(m, out var f)) mats.Add(f);
            }
        }
        if (fadeable == 0) { follow.fadeBank = null; Debug.Log("WT_POLB_FADE " + place + " fadeable=0"); return null; }
        var skipped = new List<string>();
        var bank = FadeBankBuilder.BuildBank(mats, FadeDir + "/" + place, FadeDir + "/FadeBank_" + place + ".asset", skipped);
        follow.fadeBank = bank;
        EditorUtility.SetDirty(follow);
        Debug.Log("WT_POLB_FADE " + place + " fadeable=" + fadeable + " lightmapped=" + lightmapped + " over_cap=" + overCap + " twins=" + bank.twins.Length
            + " skipped=" + (skipped.Count > 0 ? string.Join(",", skipped) : "0") + " names=" + string.Join(",", names.Distinct()));
        return bank;
    }

    // ======================================================================== the tour sign

    static Material s_Post, s_Board, s_Face, s_Trim, s_Stud, s_Here, s_Past;
    static void SignMats()
    {
        s_Post = V12B.PbrT("pol_sign_post", "metal", "#2e2c44", 1f, 0.5f, 0.8f);
        s_Trim = V12B.PbrT("pol_sign_trim", "metal", "#e0b45a", 0.6f, 0.4f, 1f);
        s_Board = V12B.PbrT("pol_sign_board", "wood", "#3a2f5c", 1.2f, 0.8f, 0.6f);
        s_Face = V12B.PbrT("pol_sign_face", "plaster", "#f7a3bf", 1.6f, 0.4f, 0.5f);
        s_Stud = V12B.Flat("pol_sign_stud", "#fff6ea", 0.5f, 0f, new Color(0.35f, 0.33f, 0.3f));
        s_Past = V12B.Flat("pol_sign_past", "#a8a9fc", 0.5f, 0f, new Color(0.2f, 0.2f, 0.45f));
        s_Here = V12B.Flat("pol_sign_here", "#ffd23a", 0.5f, 0f, new Color(1.3f, 0.95f, 0.25f));
    }

    /// <summary>
    /// Replaces ExitSpot/TourMapSign (the old primitive board with pixel lettering) with the new-look signpost at the same local spot. The route index (this stop's dot)
    /// is read from the old board (the biggest Stop dot). Returns false when the scene has no old sign (already done, or none).
    /// </summary>
    public static bool TourSign(string place)
    {
        GameObject exit = null;
        foreach (var g in SceneManager.GetActiveScene().GetRootGameObjects()) if (g.name == "ExitSpot") exit = g;
        if (exit == null) { Debug.Log("WT_POLB_SIGN " + place + " no ExitSpot"); return false; }
        int here = Array.IndexOf(new[] { "coffee", "records", "rec", "rooftop", "club", "theater", "festival", "arena" }, place);   // the tour order
        Vector3 at; Quaternion q;
        var old = exit.transform.Find("TourMapSign");
        if (old != null)
        {
            at = old.position; q = old.rotation;
            UnityEngine.Object.DestroyImmediate(old.gameObject);
        }
        else
        {
            // the theater kit's variant: a bare Pole and Board (with an arrow) straight under ExitSpot, 1.7 m east and 0.3 m north of it
            var pole = exit.transform.Find("Pole"); var board = exit.transform.Find("Board");
            if (pole == null || board == null) { Debug.Log("WT_POLB_SIGN " + place + " no old sign"); return false; }
            at = new Vector3(pole.position.x, exit.transform.position.y, pole.position.z); q = exit.transform.rotation;
            UnityEngine.Object.DestroyImmediate(pole.gameObject); UnityEngine.Object.DestroyImmediate(board.gameObject);
        }
        SignMats();
        var g2 = new V12B.Grp(place, "Fade12_TourSign", exit.transform) { Lightmapped = false, Shadows = true };
        g2.Root.SetPositionAndRotation(Vector3.zero, Quaternion.identity);   // the group's geometry is in world coordinates (the pin is placed from ExitSpot, not from this)
        Matrix4x4 X(Vector3 local) { return Matrix4x4.TRS(at + q * local, q, Vector3.one); }
        // post: a cast base, a fluted shaft, a collar under the board and a finial over it
        g2.Lathe(s_Post, at, new[] { new Vector2(0, 0), new Vector2(0.2f, 0), new Vector2(0.2f, 0.08f), new Vector2(0.13f, 0.3f), new Vector2(0.075f, 0.5f), new Vector2(0.06f, 2.1f), new Vector2(0.09f, 2.16f), new Vector2(0.09f, 2.22f), new Vector2(0, 2.22f) }, 12);
        g2.Box(s_Trim, X(new Vector3(0, 3.16f, 0)), new Vector3(0.3f, 0.06f, 0.16f), 0.02f);
        g2.Ball(s_Trim, at + q * new Vector3(0, 3.27f, 0), new Vector3(0.16f, 0.16f, 0.16f), 10);
        // the board: a dark wooden frame, a brass bead, a pink enamel face (the same place colours as before)
        g2.Box(s_Board, X(new Vector3(0, 2.65f, 0)), new Vector3(1.96f, 0.98f, 0.12f), 0.05f);
        g2.Box(s_Trim, X(new Vector3(0, 2.65f, -0.05f)), new Vector3(1.82f, 0.84f, 0.04f), 0.02f);
        g2.Box(s_Face, X(new Vector3(0, 2.65f, -0.07f)), new Vector3(1.74f, 0.76f, 0.04f), 0.02f);
        // the road: a white line with eight studs, the stops already behind in lilac, this one big and gold
        g2.Box(s_Stud, X(new Vector3(0, 2.44f, -0.1f)), new Vector3(1.58f, 0.045f, 0.02f), 0.01f);
        for (int i = 0; i < 8; i++)
        {
            float d = i == here ? 0.24f : 0.12f;
            Material m = i == here ? s_Here : (here >= 0 && i < here ? s_Past : s_Stud);
            g2.Cyl(m, at + q * new Vector3((-3.5f + i) * 0.21f, 2.44f, -0.11f), d / 2f, 0.04f, 14, 0.012f, (q * Quaternion.Euler(90, 0, 0)).eulerAngles);
        }
        g2.Flush();
        var root = exit.transform.Find("Fade12_TourSign");
        V12B.SignText(root != null ? root : exit.transform, "TOUR", at + q * new Vector3(0, 2.8f, -0.1f), q.eulerAngles.y, new Vector2(1.1f, 0.36f), Slice12Kit.Hex("#3a2f5c"));
        Debug.Log("WT_POLB_SIGN " + place + " here=" + here + " at=" + at.ToString("F2"));
        return true;
    }

    /// <summary>The new tour sign in venues that are not rebuilt this round (no lightmapped change: the sign is probe-lit). -signScenes a,b (default the three V12A venues).</summary>
    public static void SignPass()
    {
        V12B.Run("V12Pol.SignPass", () =>
        {
            V12B.ResetMaterials();
            string list = V12B.Arg("-signScenes") ?? "Place_Coffee12,Place_Records12,Place_Rec12";
            foreach (var name in list.Split(','))
            {
                string path = "Assets/World/Scenes/" + name.Trim() + ".unity";
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                string place = name.Trim().Replace("Place_", "").Replace("12", "").ToLowerInvariant();
                if (TourSign(place)) { EditorSceneManager.MarkSceneDirty(scene); V12B.SaveScene(scene, path); V12B.FinishMeshes(); }
            }
        });
    }

    /// <summary>One Editor run: the sign pass, then the audit (same arguments as each).</summary>
    public static void SignAndAudit()
    {
        V12B.Run("V12Pol.SignAndAudit", () =>
        {
            V12B.ResetMaterials();
            foreach (var name in (V12B.Arg("-signScenes") ?? "Place_Coffee12,Place_Records12,Place_Rec12").Split(','))
            {
                string path = "Assets/World/Scenes/" + name.Trim() + ".unity";
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                string place = name.Trim().Replace("Place_", "").Replace("12", "").ToLowerInvariant();
                if (TourSign(place)) { EditorSceneManager.MarkSceneDirty(scene); V12B.SaveScene(scene, path); V12B.FinishMeshes(); }
            }
            AuditAll();
        });
    }

    // ======================================================================== the KayKit street props that were left

    /// <summary>
    /// The old KayKit dumpster, bin, hydrant and crates (prefab instances the converter leaves) become rounded new-look props at the same pose and size, merged into one
    /// lightmapped group "StreetProps12" under <paramref name="hero"/>. Their blockers are separate objects and stay as they are. Returns how many were replaced.
    /// </summary>
    public static int KayProps(Transform world, Transform hero, string place)
    {
        var taken = V12B.TakeAway(world, "Dumpster", "Bin", "Hydrant", "Crate");
        if (taken.Count == 0) return 0;
        var g = new V12B.Grp(place, "StreetProps12", hero) { Lm = 0.4f };
        var metal = V12B.PbrT("pol_prop_metal", "metal", "#4a4668", 1f, 0.5f, 0.8f);
        var green = V12B.PbrT("pol_prop_dumpster", "metal", "#2f6a5e", 1.2f, 0.6f, 0.7f);
        var lid = V12B.PbrT("pol_prop_lid", "metal", "#26303a", 1.2f, 0.6f, 0.6f);
        var red = V12B.PbrT("pol_prop_hydrant", "metal", "#c8343a", 0.8f, 0.5f, 0.9f);
        var brass = V12B.PbrT("pol_prop_brass", "metal", "#e0b45a", 0.6f, 0.4f, 1f);
        var binM = V12B.PbrT("pol_prop_bin", "metal", "#3a5a78", 1f, 0.5f, 0.8f);
        var wood = V12B.PbrT("pol_prop_crate", "wood", "#b98656", 1.2f, 1f, 0.6f);
        var woodDark = V12B.PbrT("pol_prop_crate_dark", "wood", "#8a5a3c", 1.2f, 1f, 0.6f);
        var tyre = V12B.Flat("pol_prop_tyre", "#1a1820", 0.3f);
        foreach (var t in taken)
        {
            Quaternion q = Quaternion.Euler(0, t.yaw, 0);
            Vector3 c = new Vector3(t.pos.x, 0f, t.pos.z);
            Vector3 P(float x, float y, float z) { return c + q * new Vector3(x, y, z); }
            Matrix4x4 X(float x, float y, float z, float tilt = 0f) { return Matrix4x4.TRS(P(x, y, z), q * Quaternion.Euler(tilt, 0, 0), Vector3.one); }
            switch (t.name)
            {
                case "Dumpster":
                    g.Box(green, X(0, 0.72f, 0), new Vector3(1.9f, 1.1f, 1.15f), 0.08f);
                    g.Box(green, X(0, 0.2f, 0), new Vector3(1.96f, 0.12f, 1.2f), 0.04f);                          // the foot rail
                    g.Box(lid, X(0, 1.34f, 0.04f, -6f), new Vector3(1.98f, 0.08f, 1.24f), 0.04f);                // the lid, a little open
                    foreach (float sx in new[] { -0.7f, 0f, 0.7f }) g.Box(green, X(sx, 0.75f, -0.6f), new Vector3(0.08f, 0.95f, 0.06f), 0.02f);   // ribs
                    foreach (float sx in new[] { -1.02f, 1.02f }) g.Rod(metal, P(sx, 0.95f, -0.35f), P(sx, 0.95f, 0.35f), 0.035f, 6);        // the side bars
                    foreach (float sx in new[] { -0.75f, 0.75f }) foreach (float sz in new[] { -0.42f, 0.42f }) g.Cyl(tyre, P(sx, 0.09f, sz), 0.09f, 0.08f, 10, 0.02f, (q * Quaternion.Euler(0, 0, 90)).eulerAngles);
                    break;
                case "Bin":
                    g.Cyl(binM, c + Vector3.up * 0.45f, 0.27f, 0.9f, 16, 0.05f);
                    foreach (float y in new[] { 0.2f, 0.72f }) g.Cyl(metal, c + Vector3.up * y, 0.285f, 0.05f, 16, 0.01f);
                    g.Lathe(lid, c + Vector3.up * 0.9f, new[] { new Vector2(0, 0), new Vector2(0.3f, 0), new Vector2(0.3f, 0.04f), new Vector2(0.18f, 0.13f), new Vector2(0.05f, 0.16f), new Vector2(0.05f, 0.22f), new Vector2(0, 0.22f) }, 16);
                    break;
                case "Hydrant":
                    g.Lathe(red, c, new[] { new Vector2(0, 0), new Vector2(0.2f, 0), new Vector2(0.2f, 0.07f), new Vector2(0.14f, 0.1f), new Vector2(0.13f, 0.55f), new Vector2(0.17f, 0.58f), new Vector2(0.17f, 0.64f), new Vector2(0.12f, 0.66f), new Vector2(0.11f, 0.78f), new Vector2(0.04f, 0.84f), new Vector2(0.04f, 0.88f), new Vector2(0, 0.88f) }, 14);
                    foreach (float s in new[] { -1f, 1f }) g.Cyl(brass, P(s * 0.17f, 0.42f, 0), 0.055f, 0.1f, 10, 0.015f, (q * Quaternion.Euler(0, 0, 90)).eulerAngles);
                    g.Cyl(brass, P(0, 0.42f, -0.17f), 0.07f, 0.1f, 10, 0.015f, (q * Quaternion.Euler(90, 0, 0)).eulerAngles);
                    break;
                case "Crate":
                    {
                        float s = 0.75f * Mathf.Clamp(t.scale, 0.7f, 1.4f);
                        g.Box(wood, X(0, s / 2f, 0), new Vector3(s, s, s), 0.03f);
                        foreach (float sx in new[] { -1f, 1f }) foreach (float sz in new[] { -1f, 1f }) g.Box(woodDark, X(sx * (s / 2f - 0.04f), s / 2f, sz * (s / 2f - 0.04f)), new Vector3(0.1f, s + 0.02f, 0.1f), 0.02f);
                        foreach (float sz in new[] { -1f, 1f }) g.Box(woodDark, Matrix4x4.TRS(P(0, s / 2f, sz * (s / 2f + 0.01f)), q * Quaternion.Euler(0, 0, 45f), Vector3.one), new Vector3(s * 1.25f, 0.09f, 0.04f), 0.015f);
                        break;
                    }
            }
        }
        g.Flush();
        Debug.Log("WT_POLB_PROPS " + place + " replaced=" + taken.Count + " (" + string.Join(",", taken.Select(t => t.name)) + ")");
        return taken.Count;
    }

    // ======================================================================== the audit

    sealed class Spot { public Vector3 p; public string by; }

    public static void FadeAudit() { V12B.Run("V12Pol.FadeAudit", AuditAll); }

    static void AuditAll()
    {
        {
            string list = V12B.Arg("-auditScenes") ?? "Place_Rooftop12,Place_Club12,Place_Theater12";
            string model = V12B.Arg("-auditModel") ?? "both";
            string shots = V12B.Arg("-auditShots") ?? "";
            string outDir = V12B.Arg("-auditOut") ?? "D:/repos/scratchbuild/polb/shots";
            Directory.CreateDirectory(outDir);
            foreach (var name in list.Split(','))
            {
                string path = "Assets/World/Scenes/" + name.Trim() + ".unity";
                if (!File.Exists(path)) { Debug.Log("WT_POLB_AUDIT missing " + path); continue; }
                var spots = new List<Vector2>();
                string key = name.Trim().Replace("Place_", "").Replace("12", "").ToLowerInvariant();
                foreach (var s in shots.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    var a = s.Split(':');
                    if (a.Length == 3 && a[0] == key) spots.Add(new Vector2(F(a[1]), F(a[2])));
                }
                foreach (var m in model == "both" ? new[] { "all", "fade12" } : new[] { model }) Audit(path, key, m, spots, outDir);
            }
        }
    }

    static float F(string s) { return float.Parse(s, System.Globalization.CultureInfo.InvariantCulture); }

    static bool Listed(Renderer r, Bounds b, float maxW, float maxH)
    {
        if (b.size.x > maxW || b.size.z > maxW || b.size.y > maxH) return false;
        string up = r.transform.parent != null ? r.transform.parent.name : "";
        return r.name.StartsWith("Fade12_") || up.StartsWith("Fade12_");
    }

    static string Label(Renderer r)
    {
        var t = r.transform; string s = t.name;
        if (t.parent != null) s = t.parent.name + "/" + s;
        return s;
    }

    static void Audit(string path, string key, string model, List<Vector2> spots, string outDir)
    {
        var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
        var follow = UnityEngine.Object.FindFirstObjectByType<FollowCamera>(FindObjectsInactive.Include);
        var pc = UnityEngine.Object.FindFirstObjectByType<PlayerController>(FindObjectsInactive.Include);
        float bnd = pc != null ? pc.bounds : 13.5f;
        Vector3 off = follow != null ? follow.offset : new Vector3(0, 6.6f, -11.4f);
        float clear = follow != null ? follow.clearRadius : 0.9f;
        // 12 (CAM12): -cam12 on audits at the closer play camera (the place's preset, standing; -cam12move 1 = at full speed)
        if (V12B.Arg("-cam12") == "on")
        {
            var p12 = WorldTour.World.Cam12.For(scene.name);
            float mv = float.Parse(V12B.Arg("-cam12move") ?? "0", System.Globalization.CultureInfo.InvariantCulture);
            off = WorldTour.World.Cam12.Scale(off, p12, mv); clear *= p12.clear;
            Debug.Log("WT_CAM12_AUDIT scene=" + scene.name + " preset=" + p12.name + " offset=" + off.ToString("F2") + " clear=" + clear.ToString("F2"));
        }
        bool fade12 = model == "fade12";
        bool under = fade12 || (follow != null && follow.fadeWhenUnder);
        var obs = UnityEngine.Object.FindObjectsByType<Obstacle>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        var kos = UnityEngine.Object.FindObjectsByType<KeepOutZone>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        var hzs = UnityEngine.Object.FindObjectsByType<HeightZone>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);

        // every renderer gets a mesh collider for the ray tests (the scene is never saved)
        var byCol = new Dictionary<Collider, MeshRenderer>();
        var all = UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        foreach (var r in all)
        {
            if (!r.enabled || r.shadowCastingMode == ShadowCastingMode.ShadowsOnly) continue;
            string root = r.transform.root.name;
            if (root == "Player" || root == "Riff") continue;
            var mf = r.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) continue;
            if (r.GetComponent<TMPro.TextMeshPro>() != null) continue;
            var mc = r.gameObject.AddComponent<MeshCollider>();
            mc.sharedMesh = mf.sharedMesh;
            byCol[mc] = r;
        }
        Physics.SyncTransforms();
        // which renderers the camera may fade, and when (the model's rule)
        bool Fadeable(MeshRenderer r)
        {
            Bounds b = r.bounds;
            if (!FollowCamera.IsCandidate(b)) return false;
            if (r.name.StartsWith("String")) return false;
            if (fade12) return follow != null && follow.fadeOnly != null && follow.fadeOnly.Length > 0 ? Listed(r, b, follow.fadeMaxWidth, follow.fadeMaxHeight) : Listed(r, b, 15f, 20f);
            return true;
        }
        bool Hides(MeshRenderer r, Vector3 cam, Vector3 chest, Vector3 head)
        {
            if (!Fadeable(r)) return false;
            Bounds b = r.bounds;
            bool block = FollowCamera.Blocks(b, cam, chest, clear, 1.2f) || FollowCamera.Blocks(b, cam, head, clear, 1.2f);
            if (!block && under) block = FollowCamera.Covers(b, cam, chest, 0f) || FollowCamera.Covers(b, cam, head, 0f);
            return block;
        }
        float H(Vector3 p)
        {
            float h = 0f;
            foreach (var z in hzs)
            {
                Vector3 c = z.transform.position;
                if (Mathf.Abs(p.x - c.x) > z.halfSize.x || p.z > c.z + z.halfSize.y) continue;
                float front = c.z - z.halfSize.y;
                if (p.z >= front) { h = Mathf.Max(h, z.height); continue; }
                float t = (front - p.z) / Mathf.Max(0.01f, z.rampLength);
                if (t < 1f) h = Mathf.Max(h, z.height * (1f - t));
            }
            return h;
        }
        bool Walkable(Vector3 p)
        {
            foreach (var o in obs) { Vector3 c = o.transform.position; float dx = p.x - c.x, dz = p.z - c.z, m = o.radius + 0.3f; if (dx * dx + dz * dz < m * m) return false; }
            foreach (var k in kos) { Rect r = k.Area; if (p.x > r.xMin - 0.3f && p.x < r.xMax + 0.3f && p.z > r.yMin - 0.3f && p.z < r.yMax + 0.3f) return false; }
            return true;
        }
        // what hides a point of her: the first renderer on the ray that the model does not fade
        string Hidden(Vector3 cam, Vector3 target, Vector3 chest, Vector3 head)
        {
            Vector3 d = target - cam; float len = d.magnitude;
            var hits = Physics.RaycastAll(cam, d / len, len - 0.25f, ~0, QueryTriggerInteraction.Ignore);
            Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (var h in hits)
            {
                if (!byCol.TryGetValue(h.collider, out var r)) continue;
                if (Hides(r, cam, chest, head)) continue;
                return Label(r);
            }
            return null;
        }

        int n = 0, hidden = 0, partial = 0;
        var by = new Dictionary<string, List<Vector3>>();
        var vanish = new Dictionary<string, int>();
        for (float x = -bnd; x <= bnd + 0.01f; x += 1f)
            for (float z = -bnd; z <= bnd + 0.01f; z += 1f)
            {
                var p = new Vector3(x, 0, z);
                if (!Walkable(p)) continue;
                p.y = H(p);
                n++;
                Vector3 cam = p + off, chest = p + Vector3.up * 1.0f, head = p + Vector3.up * 1.6f, mid = p + Vector3.up * 1.3f;
                string a = Hidden(cam, chest, chest, head), b = Hidden(cam, head, chest, head), c = Hidden(cam, mid, chest, head);
                int k = (a != null ? 1 : 0) + (b != null ? 1 : 0) + (c != null ? 1 : 0);
                if (k == 3) hidden++; else if (k > 0) partial++;
                if (k >= 2)
                {
                    string who = b ?? c ?? a;
                    if (!by.TryGetValue(who, out var l)) by[who] = l = new List<Vector3>();
                    l.Add(p);
                }
                // big things the model would take away at this spot (a whole skyline or block vanishing)
                foreach (var r in byCol.Values)
                {
                    Vector3 sz = r.bounds.size;
                    if (Mathf.Max(sz.x, sz.z) < 18f) continue;
                    if (Hides(r, cam, chest, head)) { vanish.TryGetValue(Label(r), out int v); vanish[Label(r)] = v + 1; }
                }
            }
        Debug.Log("WT_POLB_AUDIT scene=" + key + " model=" + model + " points=" + n + " hidden=" + hidden + " partial=" + partial + " bounds=" + bnd);
        foreach (var kv in by.OrderByDescending(x => x.Value.Count))
            Debug.Log("WT_POLB_AUDIT   " + key + "/" + model + " hidden_by " + kv.Key + " n=" + kv.Value.Count + " at " + string.Join(" ", kv.Value.Take(12).Select(v => v.x.ToString("0") + ":" + v.z.ToString("0"))));
        foreach (var kv in vanish.OrderByDescending(x => x.Value))
            Debug.Log("WT_POLB_AUDIT   " + key + "/" + model + " vanishes " + kv.Key + " at " + kv.Value + " of " + n + " points");
        if (model == "all")
            foreach (var r in all)
            {
                if (r == null || !PrefabUtility.IsPartOfPrefabInstance(r.gameObject)) continue;
                var src = PrefabUtility.GetCorrespondingObjectFromOriginalSource(r.gameObject);
                Debug.Log("WT_POLB_LEFT " + key + " " + Label(r) + " pos=" + r.transform.position.ToString("F1") + " src=" + (src != null ? AssetDatabase.GetAssetPath(src) : "?"));
            }

        // stills at the named spots, with the model's fades applied
        var camObj = Camera.main;
        if (camObj == null || spots.Count == 0) return;
        var player = GameObject.Find("Player");
        var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32) { antiAliasing = 2 };
        Quaternion look = follow != null ? follow.FollowRotation : Quaternion.LookRotation(-off, Vector3.up);
        foreach (var s in spots)
        {
            var p = new Vector3(s.x, 0, s.y); p.y = H(p);
            if (player != null) player.transform.position = p;
            Vector3 cam = p + off, chest = p + Vector3.up, head = p + Vector3.up * 1.6f;
            var off2 = new List<MeshRenderer>();
            foreach (var r in byCol.Values) if (r.enabled && Hides(r, cam, chest, head)) { r.enabled = false; off2.Add(r); }
            camObj.transform.SetPositionAndRotation(cam, look);
            camObj.targetTexture = rt; camObj.Render();
            RenderTexture.active = rt;
            var t = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            t.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); t.Apply();
            string file = Path.Combine(outDir, "audit_" + key + "_" + model + "_" + s.x.ToString("0.#") + "_" + s.y.ToString("0.#") + ".png");
            File.WriteAllBytes(file, t.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(t);
            RenderTexture.active = null; camObj.targetTexture = null;
            foreach (var r in off2) r.enabled = true;
            Debug.Log("WT_POLB_AUDIT still " + file + " faded=" + string.Join(",", off2.Select(Label)));
        }
    }
}
