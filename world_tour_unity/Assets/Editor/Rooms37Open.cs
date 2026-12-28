// BUILD37 round 2: a room's walls are drawn from inside only, so the camera can go behind a wall and look through it. The faces that point out of the room
// (side and back walls, what hangs flat against them, the day outside their windows) are removed from the room builders' own merged meshes. Vertices and
// lightmap coordinates stay, so nothing is baked again; the trimmed meshes cast shadows from both sides, as the closed walls did. Run after the room
// builders: -executeMethod Rooms37Open.Run (safe to run again).
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using WorldTour.World;

public static class Rooms37Open
{
    /// <summary>One room: its side walls' and back wall's inner faces, in the space of the object that holds its near wall.</summary>
    struct Room { public string Scene, Prefix; public float XMin, XMax, FarZ, Top; }

    static IEnumerable<Room> Rooms()
    {
        foreach (var id in new[] { "boutique", "furniture", "music", "pets" })
            yield return new Room { Scene = Interior12Builder.ScenePathOf(id), Prefix = "i12_", XMin = -6.5f, XMax = 6.5f, FarZ = 6.5f, Top = 4.45f };
        yield return new Room { Scene = Home12Builder.ScenePath, Prefix = "h12_", XMin = -6f, XMax = 6f, FarZ = 6f, Top = 4f };
        yield return new Room { Scene = "Assets/World/Rest20/Rest20.unity", Prefix = "d1_rest20", XMin = -6f, XMax = 6f, FarZ = 6f, Top = 4f };
        yield return new Room { Scene = "Assets/World/Dog16/Dog16.unity", Prefix = "d1_dog16", XMin = -7f, XMax = 7f, FarZ = -1f, Top = 4.2f };
        yield return new Room { Scene = Bake22Dress.ScenePath, Prefix = "d1_bake22", XMin = -5f, XMax = 5f, FarZ = 4.5f, Top = 3.4f };
    }

    /// <summary>The cafe's surround ground was cobbles: with the view turned it showed past the room's edge as a street. It takes the dark of the surround's walls.</summary>
    static bool DarkGround(UnityEngine.SceneManagement.Scene scene, string prefix)
    {
        var all = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<MeshRenderer>(true)).ToList();
        var ground = all.FirstOrDefault(r => r.name.StartsWith(prefix + "_Backdrop_d1_ground", StringComparison.Ordinal));
        var dark = all.FirstOrDefault(r => r.name.StartsWith(prefix + "_Backdrop_d1_backdrop", StringComparison.Ordinal));
        if (ground == null || dark == null) throw new Exception("no surround in " + scene.path);
        if (ground.sharedMaterial == dark.sharedMaterial) return false;
        ground.sharedMaterial = dark.sharedMaterial;
        EditorUtility.SetDirty(ground);
        Debug.Log("WT_ROOMS37_OPEN " + prefix + " ground=dark");
        return true;
    }

    public static void Run()
    {
        foreach (var room in Rooms())
        {
            var scene = EditorSceneManager.OpenScene(room.Scene, OpenSceneMode.Single);
            var walls = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<NearWall37>(true)).ToList();
            if (walls.Count == 0) throw new Exception("no NearWall37 in " + room.Scene);
            var done = new HashSet<Mesh>();
            int meshes = 0, removed = 0;
            foreach (var mf in scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<MeshFilter>(true)))
            {
                var mesh = mf.sharedMesh;
                var r = mf.GetComponent<MeshRenderer>();
                if (mesh == null || r == null || !mesh.name.StartsWith(room.Prefix, StringComparison.Ordinal)) continue;
                if (mf.GetComponentInParent<NearWall37>(true) != null || r.shadowCastingMode == ShadowCastingMode.ShadowsOnly) continue;
                if (mesh.name.Contains("_View") || mf.transform.parent != null && mf.transform.parent.name.StartsWith("View", StringComparison.Ordinal)) continue;   // the garden and houses outside
                // the near wall of this mesh's own room (the home has one scene with several)
                NearWall37 nw = walls.FirstOrDefault(w => mf.transform.IsChildOf(w.transform.parent)) ?? (walls.Count == 1 ? walls[0] : null);
                if (nw == null) continue;
                Transform frame = nw.transform.parent;
                if (!done.Add(mesh)) continue;
                var v = mesh.vertices.Select(p => frame.InverseTransformPoint(mf.transform.TransformPoint(p))).ToArray();
                int cut = 0;
                for (int s = 0; s < mesh.subMeshCount; s++)
                {
                    int[] t = mesh.GetTriangles(s);
                    var keep = new List<int>(t.Length);
                    for (int i = 0; i + 2 < t.Length; i += 3)
                    {
                        Vector3 a = v[t[i]], b = v[t[i + 1]], c = v[t[i + 2]];
                        if (Cam37Math.Outward((a + b + c) / 3f, Vector3.Cross(b - a, c - a).normalized, room.XMin, room.XMax, nw.faceZ, room.FarZ, room.Top)) cut++;
                        else { keep.Add(t[i]); keep.Add(t[i + 1]); keep.Add(t[i + 2]); }
                    }
                    if (keep.Count != t.Length) mesh.SetTriangles(keep, s, false);
                }
                if (cut == 0) continue;
                if (r.shadowCastingMode == ShadowCastingMode.On) { r.shadowCastingMode = ShadowCastingMode.TwoSided; EditorUtility.SetDirty(r); }
                EditorUtility.SetDirty(mesh);
                meshes++; removed += cut;
                Debug.Log("WT_ROOMS37_OPEN " + room.Prefix + " " + mesh.name + " cut=" + cut);
            }
            bool ground = room.Prefix == "d1_rest20" && DarkGround(scene, room.Prefix);
            AssetDatabase.SaveAssets();
            if (meshes > 0 || ground) { EditorSceneManager.MarkSceneDirty(scene); if (!EditorSceneManager.SaveScene(scene)) throw new Exception("could not save " + room.Scene); }
            Debug.Log("WT_ROOMS37_OPEN_BUILD " + room.Scene + " meshes=" + meshes + " triangles_removed=" + removed);
        }
    }
}
