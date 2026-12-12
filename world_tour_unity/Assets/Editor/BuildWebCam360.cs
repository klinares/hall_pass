// Stage CAM360: the orbit and zoom camera behind ONE build switch, the same way the closer camera is (BuildWebCam12.cs). BuildWeb.Cam360Default is "off": a world build then
// carries nothing of it (no asset, FollowCamera and PlayerController take the old paths). "test": the build carries Assets/World/Art12/Cam360/Cam360Live.asset (a Cam360Set, in
// the PRELOADED ASSETS for that build only) and the camera is new only on a ?wt_test page with cam360=on. "on": the new camera for everyone (?wt_test&cam360=off turns it off for a test).
// -cam360 off|test|on overrides the default for one build. The build log says WT_CAM360_BUILD preloaded=1|0.
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using WorldTour.World;

public static partial class BuildWeb
{
    /// <summary>Stage CAM360: "off" until the lead's go-live; -cam360 off|test|on overrides it for one build.</summary>
    public const string Cam360Default = "off";

    public static string Cam360Mode
    {
        get
        {
            string a = Arg("-cam360");
            a = string.IsNullOrEmpty(a) ? Cam360Default : a.Trim().ToLowerInvariant();
            return a == "on" ? "on" : a == "test" ? "test" : "off";
        }
    }

    public const string Cam360SetPath = "Assets/World/Art12/Cam360/Cam360Live.asset";
}

/// <summary>Puts the <see cref="Cam360Set"/> in a world build's preloaded assets while <see cref="BuildWeb.Cam360Mode"/> is "test" or "on", and takes it out after.</summary>
public sealed class Cam360LiveBuild : IPreprocessBuildWithReport, IPostprocessBuildWithReport
{
    public int callbackOrder { get { return 2; } }
    const string WorldTemplate = "PROJECT:WorldTourWorld";

    public void OnPreprocessBuild(BuildReport report)
    {
        Remove();
        if (PlayerSettings.WebGL.template != WorldTemplate) return;   // the 2D game's build: never
        string mode = BuildWeb.Cam360Mode;
        if (mode == "off") { Debug.Log("WT_CAM360_BUILD preloaded=0 (cam360 off)"); return; }
        var set = Ensure();
        if (set.mode != mode) { set.mode = mode; EditorUtility.SetDirty(set); AssetDatabase.SaveAssets(); }
        var l = PlayerSettings.GetPreloadedAssets().Where(o => o != null).ToList();
        l.Add(set);
        PlayerSettings.SetPreloadedAssets(l.ToArray());
        Debug.Log("WT_CAM360_BUILD preloaded=1 mode=" + mode + " grids=" + set.grids.Length);
    }

    public void OnPostprocessBuild(BuildReport report) { Remove(); }

    static void Remove()
    {
        Object[] pre = PlayerSettings.GetPreloadedAssets();
        if (pre == null || !pre.Any(o => o is Cam360Set)) return;
        PlayerSettings.SetPreloadedAssets(pre.Where(o => o != null && !(o is Cam360Set)).ToArray());
    }

    /// <summary>The set asset, made when missing.</summary>
    public static Cam360Set Ensure()
    {
        var set = AssetDatabase.LoadAssetAtPath<Cam360Set>(BuildWeb.Cam360SetPath);
        if (set != null) return set;
        Directory.CreateDirectory(Path.GetDirectoryName(BuildWeb.Cam360SetPath));
        set = ScriptableObject.CreateInstance<Cam360Set>();
        AssetDatabase.CreateAsset(set, BuildWeb.Cam360SetPath);
        AssetDatabase.SaveAssets();
        return set;
    }
}
