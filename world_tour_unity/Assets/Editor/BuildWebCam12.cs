// Phase 12 (CAM12): the closer, lower play camera behind ONE build switch, the same way the new characters are (BuildWebChar12.cs): a world build with the word
// "on" carries Assets/World/Art12/Cam12/Cam12Live.asset (a Cam12Set) in its PRELOADED ASSETS for that build only (added in the preprocess callback, removed in
// the postprocess one). In the player the set switches WorldTour.World.Cam12 on, and FollowCamera then scales its scene's own offset (see Cam12.cs). No scene
// file changes. Word "off": nothing added, FollowCamera is exactly as before. The build log says WT_CAM12_BUILD preloaded=1|0.
// -cam12 on|off overrides BuildWeb.Cam12Default for one build.
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using WorldTour.World;

public static partial class BuildWeb
{
    /// <summary>"on" or "off" for this build (see <see cref="Cam12Default"/>).</summary>
    public static string Cam12Mode
    {
        get
        {
            string a = Arg("-cam12");
            a = string.IsNullOrEmpty(a) ? Cam12Default : a.Trim().ToLowerInvariant();
            return a == "on" ? "on" : "off";
        }
    }

    public const string Cam12SetPath = "Assets/World/Art12/Cam12/Cam12Live.asset";
}

/// <summary>Puts the <see cref="Cam12Set"/> in a world build's preloaded assets while <see cref="BuildWeb.Cam12Mode"/> is "on", and takes it out after.</summary>
public sealed class Cam12LiveBuild : IPreprocessBuildWithReport, IPostprocessBuildWithReport
{
    public int callbackOrder { get { return 1; } }
    const string WorldTemplate = "PROJECT:WorldTourWorld";

    public void OnPreprocessBuild(BuildReport report)
    {
        Remove();
        if (PlayerSettings.WebGL.template != WorldTemplate) return;   // the 2D game's build: never
        if (BuildWeb.Cam12Mode != "on") { Debug.Log("WT_CAM12_BUILD preloaded=0 (cam12 off)"); return; }
        var set = Ensure();
        var l = PlayerSettings.GetPreloadedAssets().Where(o => o != null).ToList();
        l.Add(set);
        PlayerSettings.SetPreloadedAssets(l.ToArray());
        Debug.Log("WT_CAM12_BUILD preloaded=1 set=" + BuildWeb.Cam12SetPath);
    }

    public void OnPostprocessBuild(BuildReport report) { Remove(); }

    static void Remove()
    {
        Object[] pre = PlayerSettings.GetPreloadedAssets();
        if (pre == null || !pre.Any(o => o is Cam12Set)) return;
        PlayerSettings.SetPreloadedAssets(pre.Where(o => o != null && !(o is Cam12Set)).ToArray());
    }

    /// <summary>The set asset, made when missing.</summary>
    public static Cam12Set Ensure()
    {
        var set = AssetDatabase.LoadAssetAtPath<Cam12Set>(BuildWeb.Cam12SetPath);
        if (set != null) return set;
        Directory.CreateDirectory(Path.GetDirectoryName(BuildWeb.Cam12SetPath));
        set = ScriptableObject.CreateInstance<Cam12Set>();
        AssetDatabase.CreateAsset(set, BuildWeb.Cam12SetPath);
        AssetDatabase.SaveAssets();
        return set;
    }
}
