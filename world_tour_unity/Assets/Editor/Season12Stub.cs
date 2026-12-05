using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Stage 12X.1 (XMASCODE): makes the stub overlay scene Assets/World/Season/Christmas/Hub12_Xmas.unity with only the root Xmas12Root, when the file does not exist yet.
/// The art worker's Xmas12Builder replaces its content (same name, same path). Run once: Unity.exe -batchmode -executeMethod Season12Stub.Create
/// </summary>
public static class Season12Stub
{
    public const string Path = "Assets/World/Season/Christmas/Hub12_Xmas.unity";

    public static void Create()
    {
        if (File.Exists(Path)) { Debug.Log("Season12Stub: " + Path + " exists, left alone"); EditorApplication.Exit(0); return; }
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Path));
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        new GameObject("Xmas12Root");
        bool ok = EditorSceneManager.SaveScene(scene, Path);
        AssetDatabase.SaveAssets();
        Debug.Log("Season12Stub: saved " + Path + " ok=" + ok);
        EditorApplication.Exit(ok ? 0 : 1);
    }
}
