// BAKE22: pictures of the bakery and its food, in the editor. After Bake22Dress.Run:
//   Unity.exe -batchmode -projectPath world_tour_unity -buildTarget WebGL -executeMethod Bake22Previews.Pictures -shotsOut <dir>     (NEVER -nographics)
// 1280x720 (desktop) and 1194x834 (iPad): arrival, bench (with the dough things), oven, case full; each pastry raw, golden and dark; the decorated tart; Standard and Lite.
// Nothing is saved: the scene is opened, drawn and left.
using System;
using System.IO;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using WorldTour.World.Bake22;
using static Dress1;

public static class Bake22Previews
{
    static readonly int[][] Sizes = { new[] { 1280, 720 }, new[] { 1194, 834 } };

    public static void Pictures() { Dress1.Run("WT_BAKE22_SHOTS_REMOVE", Shoot); }   // "REMOVE": no bake, so no graphics check of the kit's own; drawing still needs a device

    static string Shoot()
    {
        string dir = Arg("-shotsOut") ?? "D:/repos/hall_pass/unity_team/shots/bake22";
        Directory.CreateDirectory(dir);
        EditorSceneManager.OpenScene(Bake22Dress.ScenePath, OpenSceneMode.Single);
        var spots = UnityEngine.Object.FindFirstObjectByType<BakeRoomSpots>();
        if (spots == null || spots.place == null) throw new Exception("no BakeRoomSpots with its BakeBenchPlace in the scene");
        BakeFoodMeshes.Food = spots.place.food;
        var food = new BakeFoodMeshes();
        var cam = new GameObject("ShotCam").AddComponent<Camera>();
        cam.nearClipPlane = 0.05f; cam.farClipPlane = 60f; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Hex("#2c2630");
        int n = 0;
        var made = new System.Collections.Generic.List<GameObject>();
        foreach (bool lite in new[] { false, true })
        {
            string tag = lite ? "lite" : "std";
            spots.prettyOnly.SetActive(!lite);
            Shader.SetGlobalFloat("_WT_Lite", lite ? 1f : 0f);

            Vector3 eye = Bake22Dress.Spawn + Bake22Dress.ArrivalOffset;
            n += Snap(cam, dir, "arrival_" + tag, eye, Quaternion.LookRotation(-Bake22Dress.ArrivalOffset) * Quaternion.Euler(-Bake22Dress.ArrivalTilt, 0, 0), Bake22Dress.ArrivalFov);

            // the case, full: six kinds, plain above and decorated below
            string[] ids = BakeFoodShapes.Recipes;
            for (int i = 0; i < 12; i++)
            {
                string id = ids[i % ids.Length];
                made.Add(InCase(food, id, spots.place.caseSlots[i]));
            }
            n += Snap(cam, dir, "case_full_" + tag, spots.place.caseView.position, spots.place.caseView.rotation, spots.caseFov);
            n += Snap(cam, dir, "arrival_case_full_" + tag, eye, Quaternion.LookRotation(-Bake22Dress.ArrivalOffset) * Quaternion.Euler(-Bake22Dress.ArrivalTilt, 0, 0), Bake22Dress.ArrivalFov);
            Clear(made);

            // the bench with the dough and tools
            var b = spots.place.bench;
            made.Add(Put(food.DoughBall(), spots.place.food, b, V(-0.55f, 0, 0.1f)));
            made.Add(Put(food.DoughSheet(0.5f, 0.34f, 27), spots.place.food, b, V(0.05f, 0, 0.05f)));
            made.Add(Put(food.Triangle(), spots.place.food, b, V(0.52f, 0, 0.02f)));
            made.Add(Put(food.Tool("rolling_pin"), spots.place.food, b, V(0.0f, 0, 0.32f)));
            made.Add(Put(food.Tool("bowl"), spots.place.food, b, V(-0.6f, 0, -0.27f)));
            made.Add(Put(food.Tool("jug"), spots.place.food, b, V(0.66f, 0, 0.3f)));
            int t = 0;
            foreach (string id in BakeFoodShapes.ToppingIds) made.Add(Put(food.Topping(id), spots.place.food, b, V(-0.3f + 0.11f * t++, 0, -0.33f)));
            n += Snap(cam, dir, "bench_dough_" + tag, spots.place.benchView.position, spots.place.benchView.rotation, spots.benchFov);
            Clear(made);

            // each pastry on the bench: raw, golden, dark
            foreach (string id in ids)
            {
                float[] bake = { 0f, 1f, 1.5f };
                for (int i = 0; i < 3; i++)
                {
                    var holder = new GameObject("h"); holder.transform.position = b.position + V((i - 1) * 0.46f, 0, 0);
                    var p = food.Pastry(id, "", bake[i], holder.transform);
                    float wide = id == "baguette" ? 0.55f : 1f;
                    holder.transform.localScale = Vector3.one * wide;
                    if (id == "baguette") holder.transform.rotation = Quaternion.Euler(0, -65f, 0);
                    made.Add(holder);
                }
                n += Snap(cam, dir, "pastry_" + id + "_raw_golden_dark_" + tag, spots.place.benchView.position, spots.place.benchView.rotation, spots.benchFov * 0.8f);
                Clear(made);
            }

            // decorated ones, close
            string[] deco = { "strawberry_tart", "eclair", "macaron", "madeleine" };
            for (int i = 0; i < deco.Length; i++)
                made.Add(food.Pastry(deco[i], BakeFoodShapes.Showcase(deco[i]), 1f, At(b.position + V((i % 2) * 0.46f - 0.23f, 0, (i / 2) * 0.32f - 0.16f), made)));
            n += Snap(cam, dir, "decorated_" + tag, spots.place.benchView.position, spots.place.benchView.rotation, spots.benchFov * 0.8f);
            made.Add(food.Pastry("strawberry_tart", BakeFoodShapes.Showcase("strawberry_tart"), 1f, At(b.position + V(0, 0, -0.2f), made)));
            n += Snap(cam, dir, "tart_close_" + tag, b.position + V(0, 0.34f, -0.62f), Quaternion.LookRotation(V(0, -0.30f, 0.42f)), 40f);
            Clear(made);

            // the oven, door shut and open, with a croissant on its shelf
            var shelf = new GameObject("h"); shelf.transform.position = spots.place.ovenShelf.position; made.Add(shelf);
            food.Pastry("croissant", "", 1f, shelf.transform);
            n += Snap(cam, dir, "oven_" + tag, spots.place.ovenView.position, spots.place.ovenView.rotation, spots.ovenFov);
            var rest = spots.place.ovenDoor.localRotation;
            spots.place.ovenDoor.localRotation = rest * Quaternion.Euler(85f, 0, 0);
            n += Snap(cam, dir, "oven_open_" + tag, spots.place.ovenView.position, spots.place.ovenView.rotation, spots.ovenFov);
            spots.place.ovenDoor.localRotation = rest;
            Clear(made);
        }
        Shader.SetGlobalFloat("_WT_Lite", 0f);
        return "pictures=" + n + " dir=" + dir;
    }

    /// <summary>A pastry in the case as BakeRoom puts it there: a "Made" holder under the slot, fitted to 0.34 x 0.26 (BakeWindow.Fit).</summary>
    static GameObject InCase(IBakeMeshes food, string id, Transform slot)
    {
        var holder = new GameObject("Made").transform; holder.SetParent(slot, false);
        food.Pastry(id, BakeFoodShapes.Showcase(id), 1f, holder);
        holder.position = slot.position; holder.rotation = Quaternion.identity; holder.localScale = Vector3.one;
        Bounds b = new Bounds(); bool any = false;
        foreach (var r in holder.GetComponentsInChildren<Renderer>(true)) { if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); }
        if (any)
        {
            float s = Mathf.Min(0.34f / Mathf.Max(1e-4f, b.size.x), 0.26f / Mathf.Max(1e-4f, b.size.z));
            Vector3 foot = new Vector3(b.center.x, b.min.y, b.center.z) - slot.position;
            holder.localScale = new Vector3(s, s, s); holder.position = slot.position - foot * s;
        }
        return holder.gameObject;
    }

    static Transform At(Vector3 at, System.Collections.Generic.List<GameObject> made) { var g = new GameObject("h"); g.transform.position = at; made.Add(g); return g.transform; }

    static void Clear(System.Collections.Generic.List<GameObject> made) { foreach (var g in made) if (g != null) UnityEngine.Object.DestroyImmediate(g); made.Clear(); }

    static GameObject Put(Mesh mesh, Material m, Transform bench, Vector3 local)
    {
        var g = new GameObject("p"); g.transform.position = bench.position + local;
        g.AddComponent<MeshFilter>().sharedMesh = mesh;
        g.AddComponent<MeshRenderer>().sharedMaterial = m;
        return g;
    }

    static int Snap(Camera cam, string dir, string name, Vector3 pos, Quaternion rot, float fov)
    {
        cam.transform.SetPositionAndRotation(pos, rot); cam.fieldOfView = fov;
        foreach (var s in Sizes)
        {
            var rt = new RenderTexture(s[0], s[1], 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            cam.targetTexture = rt; cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(s[0], s[1], TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, s[0], s[1]), 0, 0); tex.Apply();
            File.WriteAllBytes(Path.Combine(dir, "bake22_" + name + "_" + s[0] + "x" + s[1] + ".png"), tex.EncodeToPNG());
            RenderTexture.active = null; cam.targetTexture = null;
            UnityEngine.Object.DestroyImmediate(tex); UnityEngine.Object.DestroyImmediate(rt);
        }
        return Sizes.Length;
    }
}
