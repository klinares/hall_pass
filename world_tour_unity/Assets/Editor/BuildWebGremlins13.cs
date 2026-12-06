// Stage 13 (BATTLE13): the gremlin battle system behind ONE build switch, the same way the closer camera is (BuildWebCam12.cs): a world build with the word "on" carries
// Assets/World/Gremlins13/Gremlins13Live.asset (a Gremlins13Set) in its PRELOADED ASSETS for that build only (added in the preprocess callback, removed in the postprocess one).
// In the player the set switches WorldTour.World.Gremlins13.Gremlins13Switch on. Word "off": nothing added and none of the stage 13 code runs. The build log says
// WT_GREM13_BUILD preloaded=1|0. -gremlins13 on|off overrides BuildWeb.Gremlins13Default for one build.
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using WorldTour.World.Gremlins13;

public static partial class BuildWeb
{
    /// <summary>"on" or "off" for this build (see <see cref="Gremlins13Default"/>).</summary>
    public static string Gremlins13Mode
    {
        get
        {
            string a = Arg("-gremlins13");
            a = string.IsNullOrEmpty(a) ? Gremlins13Default : a.Trim().ToLowerInvariant();
            return a == "on" ? "on" : "off";
        }
    }

    public const string Gremlins13SetPath = "Assets/World/Gremlins13/Gremlins13Live.asset";
}

/// <summary>Puts the <see cref="Gremlins13Set"/> in a world build's preloaded assets while <see cref="BuildWeb.Gremlins13Mode"/> is "on", and takes it out after.</summary>
public sealed class Gremlins13LiveBuild : IPreprocessBuildWithReport, IPostprocessBuildWithReport
{
    public int callbackOrder { get { return 1; } }
    const string WorldTemplate = "PROJECT:WorldTourWorld";

    public void OnPreprocessBuild(BuildReport report)
    {
        Remove();
        if (PlayerSettings.WebGL.template != WorldTemplate) return;   // the 2D game's build: never
        if (BuildWeb.Gremlins13Mode != "on") { Debug.Log("WT_GREM13_BUILD preloaded=0 (gremlins13 off)"); return; }
        var set = Ensure();
        var l = PlayerSettings.GetPreloadedAssets().Where(o => o != null).ToList();
        l.Add(set);
        PlayerSettings.SetPreloadedAssets(l.ToArray());
        Debug.Log("WT_GREM13_BUILD preloaded=1 set=" + BuildWeb.Gremlins13SetPath);
    }

    public void OnPostprocessBuild(BuildReport report) { Remove(); }

    static void Remove()
    {
        Object[] pre = PlayerSettings.GetPreloadedAssets();
        if (pre == null || !pre.Any(o => o is Gremlins13Set)) return;
        PlayerSettings.SetPreloadedAssets(pre.Where(o => o != null && !(o is Gremlins13Set)).ToArray());
    }

    /// <summary>The set asset, made when missing.</summary>
    public static Gremlins13Set Ensure()
    {
        var set = AssetDatabase.LoadAssetAtPath<Gremlins13Set>(BuildWeb.Gremlins13SetPath);
        if (set != null) return set;
        Directory.CreateDirectory(Path.GetDirectoryName(BuildWeb.Gremlins13SetPath));
        set = ScriptableObject.CreateInstance<Gremlins13Set>();
        AssetDatabase.CreateAsset(set, BuildWeb.Gremlins13SetPath);
        AssetDatabase.SaveAssets();
        return set;
    }
}
