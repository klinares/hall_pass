// Stage 12.5 (DOGS): THE SWITCH for the dogs in town (Assets/World/Dogs125), in a block of its own, shaped like Streets125Default and Stickers125Default. "off" = today's build: the Dogs125Set asset is not in
// the preloaded assets, so none of the dog code runs, dogs125.json is never read and no dog is made. "on" = a world build carries Assets/World/Dogs125/Dogs125Live.asset (a Dogs125Set) in its PRELOADED ASSETS for
// that build only (added in the preprocess callback, removed in the postprocess one). The dogs need no scene and no art asset: they are built in code with the characters' own material (so the switch needs the new
// characters on, which the hub word already gives). The word: -dogs125 on|off on the command line, else BuildWeb.Dogs125Default. The log says WT_DOGS125_BUILD preloaded=1|0.
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using WorldTour.World.Dogs125;

public static partial class BuildWeb
{
    /// <summary>
    /// Stage 12.5 (DOGS): the switch for the dogs in town: "on" or "off"; -dogs125 on|off overrides it for one build.
    /// </summary>
    public const string Dogs125Default = "on";   // 12.5 part 2 go-live 2026-12-09
    public static string Dogs125Mode
    {
        get
        {
            string a = Arg("-dogs125");
            a = string.IsNullOrEmpty(a) ? Dogs125Default : a.Trim().ToLowerInvariant();
            return a == "on" ? "on" : "off";
        }
    }
}

/// <summary>Puts the <see cref="Dogs125Set"/> in a world build's preloaded assets while <see cref="BuildWeb.Dogs125Mode"/> is "on", and takes it out after.</summary>
public sealed class Dogs125LiveBuild : IPreprocessBuildWithReport, IPostprocessBuildWithReport
{
    public int callbackOrder { get { return 1; } }
    const string WorldTemplate = "PROJECT:WorldTourWorld";
    const string SetPath = "Assets/World/Dogs125/Dogs125Live.asset";

    public void OnPreprocessBuild(BuildReport report)
    {
        Remove();
        if (PlayerSettings.WebGL.template != WorldTemplate) return;   // the 2D game's build: never
        if (BuildWeb.Dogs125Mode != "on") { Debug.Log("WT_DOGS125_BUILD preloaded=0 (dogs125 off)"); return; }
        var set = AssetDatabase.LoadAssetAtPath<Dogs125Set>(SetPath);
        if (set == null)
        {
            set = ScriptableObject.CreateInstance<Dogs125Set>();
            AssetDatabase.CreateAsset(set, SetPath);
            AssetDatabase.SaveAssets();
        }
        var l = PlayerSettings.GetPreloadedAssets().Where(o => o != null).ToList();
        l.Add(set);
        PlayerSettings.SetPreloadedAssets(l.ToArray());
        Debug.Log("WT_DOGS125_BUILD preloaded=1");
    }

    public void OnPostprocessBuild(BuildReport report) { Remove(); }

    static void Remove()
    {
        Object[] pre = PlayerSettings.GetPreloadedAssets();
        if (pre == null || !pre.Any(o => o is Dogs125Set)) return;
        PlayerSettings.SetPreloadedAssets(pre.Where(o => o != null && !(o is Dogs125Set)).ToArray());
    }
}
