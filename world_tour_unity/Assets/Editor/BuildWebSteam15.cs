// Stage 15B (STEAM15B): THE SWITCH for the steampunk place (Assets/World/Steam15), in a block of its own, shaped like Dogs125Default. "off" = today's build byte for byte: the Steam15Set asset is not in the
// preloaded assets, no steampunk code runs and no bundle is asked for. "on" = a world build carries Assets/World/Steam15/Steam15Live.asset (a Steam15Set) in its PRELOADED ASSETS for that build only (added in the
// preprocess callback, removed in the postprocess one). The place itself is a scene AssetBundle built by Steam15Builder.BuildBundle into <site>/Bundles (never into the player data). The word: -steam15 on|off on the
// command line, else BuildWeb.Steam15Default. -steam15http lets a scratch test build fetch the bundle over plain http on localhost (never in a live build). The log says WT_STEAM15_BUILD preloaded=1|0.
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using WorldTour.World.Steam15;

public static partial class BuildWeb
{
    /// <summary>Stage 15B: the switch for the steampunk place: "on" or "off"; -steam15 on|off overrides it for one build. Nothing from Stage 15 goes live before the adviser has seen it.</summary>
    public const string Steam15Default = "on";
    public static string Steam15Mode
    {
        get
        {
            string a = Arg("-steam15");
            a = string.IsNullOrEmpty(a) ? Steam15Default : a.Trim().ToLowerInvariant();
            return a == "on" ? "on" : "off";
        }
    }
}

/// <summary>Puts the <see cref="Steam15Set"/> in a world build's preloaded assets while <see cref="BuildWeb.Steam15Mode"/> is "on", and takes it out after.</summary>
public sealed class Steam15LiveBuild : IPreprocessBuildWithReport, IPostprocessBuildWithReport
{
    public int callbackOrder { get { return 1; } }
    const string WorldTemplate = "PROJECT:WorldTourWorld";
    const string SetPath = "Assets/World/Steam15/Steam15Live.asset";

    public void OnPreprocessBuild(BuildReport report)
    {
        Remove();
        if (PlayerSettings.WebGL.template != WorldTemplate) return;   // the 2D game's build: never
        if (System.Environment.GetCommandLineArgs().Contains("-steam15linear"))   // box 2c: SCRATCH diagnosis only, put back in the postprocess step
        { _gm = PlayerSettings.WebGL.memoryGrowthMode; _gs = PlayerSettings.WebGL.linearMemoryGrowthStep; _gsSet = true; PlayerSettings.WebGL.memoryGrowthMode = WebGLMemoryGrowthMode.Linear; PlayerSettings.WebGL.linearMemoryGrowthStep = 16; Debug.Log("WT_STEAM15_BUILD linear growth 16 MB"); }
        if (BuildWeb.Steam15Mode != "on") { Debug.Log("WT_STEAM15_BUILD preloaded=0 (steam15 off)"); return; }
        var set = AssetDatabase.LoadAssetAtPath<Steam15Set>(SetPath);
        if (set == null)
        {
            set = ScriptableObject.CreateInstance<Steam15Set>();
            AssetDatabase.CreateAsset(set, SetPath);
            AssetDatabase.SaveAssets();
        }
        var l = PlayerSettings.GetPreloadedAssets().Where(o => o != null).ToList();
        l.Add(set);
        PlayerSettings.SetPreloadedAssets(l.ToArray());
        if (System.Environment.GetCommandLineArgs().Contains("-steam15http")) PlayerSettings.insecureHttpOption = InsecureHttpOption.AlwaysAllowed;
        Debug.Log("WT_STEAM15_BUILD preloaded=1");
    }

    static WebGLMemoryGrowthMode _gm; static int _gs; static bool _gsSet;
    public void OnPostprocessBuild(BuildReport report) { Remove(); if (_gsSet) { PlayerSettings.WebGL.memoryGrowthMode = _gm; PlayerSettings.WebGL.linearMemoryGrowthStep = _gs; _gsSet = false; } }

    static void Remove()
    {
        Object[] pre = PlayerSettings.GetPreloadedAssets();
        if (pre == null || !pre.Any(o => o is Steam15Set)) return;
        PlayerSettings.SetPreloadedAssets(pre.Where(o => o != null && !(o is Steam15Set)).ToArray());
    }
}
