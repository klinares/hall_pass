// DOG16A: THE SWITCH for the dog club (Assets/World/Dog16), in a block of its own, shaped like BuildWebSteam15.cs. "off" = today's build: the Dog16Set asset is not in the preloaded assets, no dog club code runs, no lot is built on the hub,
// no bundle is asked for and the save key is never written. "on" = a world build carries Assets/World/Dog16/Dog16Live.asset (a Dog16Set holding the one lot material) in its PRELOADED ASSETS for that build only (added in the preprocess
// callback, removed in the postprocess one). The room is a scene AssetBundle built by Dog16Builder.BuildBundle into <site>/Bundles (never into the player data). The word: -dog16 on|off on the command line, else BuildWeb.Dog16Default.
// -dog16http lets a scratch test build fetch the bundle over plain http on localhost (never in a live build). The log says WT_DOG16_BUILD preloaded=1|0.
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using WorldTour.World.Dog16;

public static partial class BuildWeb
{
    /// <summary>DOG16A: the switch for the dog club: "on" or "off"; -dog16 on|off overrides it for one build. The advisor accepted the club words on 2026-12-16 (plain sign "dog club"); on for the live build.</summary>
    public const string Dog16Default = "on";
    public static string Dog16Mode
    {
        get
        {
            string a = Arg("-dog16");
            a = string.IsNullOrEmpty(a) ? Dog16Default : a.Trim().ToLowerInvariant();
            return a == "on" ? "on" : "off";
        }
    }
}

/// <summary>Puts the <see cref="Dog16Set"/> in a world build's preloaded assets while <see cref="BuildWeb.Dog16Mode"/> is "on", and takes it out after.</summary>
public sealed class Dog16LiveBuild : IPreprocessBuildWithReport, IPostprocessBuildWithReport
{
    public int callbackOrder { get { return 3; } }
    const string WorldTemplate = "PROJECT:WorldTourWorld";
    const string SetPath = "Assets/World/Dog16/Dog16Live.asset", MatPath = "Assets/World/Dog16/Materials/Dog16_Lot.mat";

    public void OnPreprocessBuild(BuildReport report)
    {
        Remove();
        if (PlayerSettings.WebGL.template != WorldTemplate) return;   // the 2D game's build: never
        if (BuildWeb.Dog16Mode != "on") { Debug.Log("WT_DOG16_BUILD preloaded=0 (dog16 off)"); return; }
        var set = AssetDatabase.LoadAssetAtPath<Dog16Set>(SetPath);
        if (set == null) { set = ScriptableObject.CreateInstance<Dog16Set>(); AssetDatabase.CreateAsset(set, SetPath); }
        set.lotMaterial = AssetDatabase.LoadAssetAtPath<Material>(MatPath);
        EditorUtility.SetDirty(set); AssetDatabase.SaveAssets();
        var l = PlayerSettings.GetPreloadedAssets().Where(o => o != null).ToList();
        l.Add(set);
        PlayerSettings.SetPreloadedAssets(l.ToArray());
        if (System.Environment.GetCommandLineArgs().Contains("-dog16http")) PlayerSettings.insecureHttpOption = InsecureHttpOption.AlwaysAllowed;
        Debug.Log("WT_DOG16_BUILD preloaded=1");
    }

    public void OnPostprocessBuild(BuildReport report) { Remove(); }

    static void Remove()
    {
        Object[] pre = PlayerSettings.GetPreloadedAssets();
        if (pre == null || !pre.Any(o => o is Dog16Set)) return;
        PlayerSettings.SetPreloadedAssets(pre.Where(o => o != null && !(o is Dog16Set)).ToArray());
    }
}
