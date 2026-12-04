// Phase 12 (CAM12FIX): the club's Shops block (the three shopfronts and the floors above) is a solid building, but nothing kept her out of its footprint: a click far to the
// north-west sent her through the front into the building (x -14..1, z 3..14), where the lens sat in front of a brick pilaster with her behind it. A keep-out box over the
// block (the same KeepOutBox the other places use) closes it; she walks round it by the side alley and the street as before. No lighting change, the scene is saved as it is.
//   Unity.exe -batchmode -nographics -projectPath world_tour_unity -buildTarget WebGL -executeMethod Club12KeepOut.Apply
using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using WorldTour.World;

public static class Club12KeepOut
{
    const string ScenePath = "Assets/World/Scenes/Place_Club12.unity";
    const string Name = "KeepOut_Shops12";

    [MenuItem("World Tour/Club12: keep-out over the shops block")]
    public static void Apply()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        foreach (var g in scene.GetRootGameObjects()) if (g.name == Name) UnityEngine.Object.DestroyImmediate(g);
        Bounds b = default; bool any = false;
        foreach (var r in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            if (r.name == "Shops_mesh") { b = r.bounds; any = true; }
        if (!any) throw new Exception("no Shops_mesh in " + ScenePath);
        float z0 = Mathf.Max(b.min.z + 1.0f, 3.0f), z1 = b.max.z;
        var go = new GameObject(Name);
        go.transform.position = new Vector3(b.center.x, 0f, (z0 + z1) * 0.5f);
        go.transform.localScale = new Vector3(b.size.x, 1f, z1 - z0);
        go.AddComponent<KeepOutBox>();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("WT_CLUB12_KEEPOUT centre=" + go.transform.position + " size=" + go.transform.localScale);
        if (Application.isBatchMode) EditorApplication.Exit(0);
    }
}
