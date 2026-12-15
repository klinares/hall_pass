// REST20B: THE SWITCH for the cafe (Assets/World/Rest20), in a block of its own, shaped like BuildWebSteam15.cs. "off" = today's build: the Rest20Set asset is not in the preloaded assets, no cafe code runs, no lot is built on the hub,
// no bundle is asked for and the save key is never written. "on" = a world build carries Assets/World/Rest20/Rest20Live.asset (a Rest20Set holding the one lot material) in its PRELOADED ASSETS for that build only (added in the preprocess
// callback, removed in the postprocess one). The room is a scene AssetBundle built by Rest20Builder.BuildBundle into <site>/Bundles (never into the player data). The word: -rest20 on|off on the command line, else BuildWeb.Rest20Default.
// -rest20http lets a scratch test build fetch the bundle over plain http on localhost (never in a live build). The log says WT_REST20_BUILD preloaded=1|0.
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using WorldTour.World.Rest20;

public static partial class BuildWeb
{
    /// <summary>REST20B: the switch for the cafe: "on" or "off"; -rest20 on|off overrides it for one build. On since go-live 2 (the dressed cafe, wording approved in QUESTIONS 110 to 113).</summary>
    public const string Rest20Default = "on";
    public static string Rest20Mode
    {
        get
        {
            string a = Arg("-rest20");
            a = string.IsNullOrEmpty(a) ? Rest20Default : a.Trim().ToLowerInvariant();
            return a == "on" ? "on" : "off";
        }
    }
}

/// <summary>Puts the <see cref="Rest20Set"/> in a world build's preloaded assets while <see cref="BuildWeb.Rest20Mode"/> is "on", and takes it out after.</summary>
public sealed class Rest20LiveBuild : IPreprocessBuildWithReport, IPostprocessBuildWithReport
{
    public int callbackOrder { get { return 2; } }
    const string WorldTemplate = "PROJECT:WorldTourWorld";
    const string SetPath = "Assets/World/Rest20/Rest20Live.asset", MatPath = "Assets/World/Rest20/Materials/Rest20_Lot.mat";

    public void OnPreprocessBuild(BuildReport report)
    {
        Remove();
        if (PlayerSettings.WebGL.template != WorldTemplate) return;   // the 2D game's build: never
        if (BuildWeb.Rest20Mode != "on") { Debug.Log("WT_REST20_BUILD preloaded=0 (rest20 off)"); return; }
        var set = AssetDatabase.LoadAssetAtPath<Rest20Set>(SetPath);
        if (set == null) { set = ScriptableObject.CreateInstance<Rest20Set>(); AssetDatabase.CreateAsset(set, SetPath); }
        set.lotMaterial = AssetDatabase.LoadAssetAtPath<Material>(MatPath);
        EditorUtility.SetDirty(set); AssetDatabase.SaveAssets();
        var l = PlayerSettings.GetPreloadedAssets().Where(o => o != null).ToList();
        l.Add(set);
        PlayerSettings.SetPreloadedAssets(l.ToArray());
        if (System.Environment.GetCommandLineArgs().Contains("-rest20http")) PlayerSettings.insecureHttpOption = InsecureHttpOption.AlwaysAllowed;
        Debug.Log("WT_REST20_BUILD preloaded=1");
    }

    public void OnPostprocessBuild(BuildReport report) { Remove(); }

    static void Remove()
    {
        Object[] pre = PlayerSettings.GetPreloadedAssets();
        if (pre == null || !pre.Any(o => o is Rest20Set)) return;
        PlayerSettings.SetPreloadedAssets(pre.Where(o => o != null && !(o is Rest20Set)).ToArray());
    }
}
