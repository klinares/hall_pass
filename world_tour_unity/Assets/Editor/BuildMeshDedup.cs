// LOAD1: the builders saved the same geometry once per place (town facades in the cafe, records and rec; room shells in the shops), so the player holds each
// copy. While a player is built, each listed scene's MeshFilters and MeshColliders are pointed at one of the identical assets, so the others are left out.
// Only assets whose files are identical apart from m_Name count. Nothing in the project is changed or rebuilt. Off: On = false, or -meshDedup off.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class BuildMeshDedup : IPreprocessBuildWithReport, IProcessSceneWithReport
{
    public const bool On = true;
    public int callbackOrder { get { return 100; } }

    // not the hub (its fade and camera data hold their own mesh references) and not the Christmas overlay or the bundle scenes
    public static readonly string[] Scenes = { "Assets/World/Scenes/Place_", "Assets/World/Scenes/Street125_", "Assets/World/Scenes/Interior12_", "Assets/World/Scenes/Home12.unity" };
    public static readonly string[] Folders = { "Assets/World/Art12", "Assets/World/Art125" };

    static Dictionary<string, string> s_map;

    static bool Enabled
    {
        get
        {
            string[] a = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(a, "-meshDedup");
            return On && !(i >= 0 && i + 1 < a.Length && a[i + 1].Trim().ToLowerInvariant() == "off");
        }
    }

    public static bool Covers(string scenePath) { return Scenes.Any(p => scenePath.StartsWith(p, StringComparison.Ordinal)); }

    /// <summary>path to the one asset to use instead, for every mesh file whose text (m_Name aside) equals another's. The first path in ordinal order stays.</summary>
    public static Dictionary<string, string> MapOf(IEnumerable<KeyValuePair<string, string>> pathAndText)
    {
        var first = new Dictionary<string, string>();
        var map = new Dictionary<string, string>();
        using (var sha = SHA256.Create())
            foreach (var kv in pathAndText.OrderBy(k => k.Key, StringComparer.Ordinal))
            {
                if (!kv.Value.Contains("!u!43 ")) continue;   // a binary or a non-mesh asset
                string body = new Regex(@"\r?\n  m_Name: [^\r\n]*").Replace(kv.Value, "", 1);
                string hash = Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(body)));
                string keep;
                if (first.TryGetValue(hash, out keep)) map[kv.Key] = keep;
                else first[hash] = kv.Key;
            }
        return map;
    }

    public static Dictionary<string, string> ProjectMap()
    {
        return MapOf(AssetDatabase.FindAssets("t:Mesh", Folders).Select(AssetDatabase.GUIDToAssetPath).Distinct()
            .Where(p => p.EndsWith(".asset", StringComparison.Ordinal))
            .Select(p => new KeyValuePair<string, string>(p, File.ReadAllText(p))));
    }

    public void OnPreprocessBuild(BuildReport report) { s_map = null; }

    public void OnProcessScene(Scene scene, BuildReport report)
    {
        // report is null when a scene is opened for Play mode in the Editor
        if (report == null || !Enabled || !Covers(scene.path)) return;
        if (s_map == null) s_map = ProjectMap();
        int swapped = 0;
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (MeshFilter f in root.GetComponentsInChildren<MeshFilter>(true))
            {
                Mesh m = Other(f.sharedMesh);
                if (m != null) { f.sharedMesh = m; swapped++; }
            }
            foreach (MeshCollider c in root.GetComponentsInChildren<MeshCollider>(true))
            {
                Mesh m = Other(c.sharedMesh);
                if (m != null) { c.sharedMesh = m; swapped++; }
            }
        }
        Debug.Log("WT_MESHDEDUP scene=" + scene.name + " swapped=" + swapped);
    }

    static Mesh Other(Mesh mesh)
    {
        string keep;
        if (mesh == null || !s_map.TryGetValue(AssetDatabase.GetAssetPath(mesh), out keep)) return null;
        Mesh other = AssetDatabase.LoadAssetAtPath<Mesh>(keep);
        return other != null && other.vertexCount == mesh.vertexCount && other.subMeshCount == mesh.subMeshCount ? other : null;
    }
}
