// Stage 12.5 (STICKERS): the hidden stickers and the sticker book behind ONE build switch, the same way the gremlin battles are (BuildWebGremlins13.cs): a world build with the word "on" carries
// Assets/World/Stickers125/Stickers125Live.asset (a Stickers125Set: the switch, the 90 sticker sprites and the decal material) in its PRELOADED ASSETS for that build only (added in the preprocess callback,
// removed in the postprocess one). With the word "off" nothing is added and none of the sticker code or art is in the build. The word: -stickers125 on|off on the command line, else
// BuildWeb.Stickers125Default (a const STREETA adds with the streets' own switch; read here by name, so this file compiles with or without it; absent = "off"). The log says WT_STICK125_BUILD preloaded=1|0.
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using WorldTour.World.Stickers125;

public static partial class BuildWeb
{
    /// <summary>"on" or "off" for this build: the -stickers125 flag, else BuildWeb.Stickers125Default (by reflection), else "off".</summary>
    public static string StickersLive125Mode
    {
        get
        {
            string a = Arg("-stickers125");
            if (string.IsNullOrEmpty(a))
            {
                FieldInfo f = typeof(BuildWeb).GetField("Stickers125Default", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
                a = f != null && f.IsLiteral ? f.GetRawConstantValue() as string : "off";
            }
            a = (a ?? "off").Trim().ToLowerInvariant();
            return a == "on" ? "on" : "off";
        }
    }
}

/// <summary>Puts the <see cref="Stickers125Set"/> in a world build's preloaded assets while <see cref="BuildWeb.StickersLive125Mode"/> is "on", and takes it out after.</summary>
public sealed class Stickers125LiveBuild : IPreprocessBuildWithReport, IPostprocessBuildWithReport
{
    public int callbackOrder { get { return 1; } }
    const string WorldTemplate = "PROJECT:WorldTourWorld";
    const string SetPath = "Assets/World/Stickers125/Stickers125Live.asset";

    public void OnPreprocessBuild(BuildReport report)
    {
        Remove();
        if (PlayerSettings.WebGL.template != WorldTemplate) return;   // the 2D game's build: never
        if (BuildWeb.StickersLive125Mode != "on") { Debug.Log("WT_STICK125_BUILD preloaded=0 (stickers125 off)"); return; }
        var set = AssetDatabase.LoadAssetAtPath<Stickers125Set>(SetPath);
        if (set == null) { Debug.LogError("WT_STICK125_BUILD the set asset is missing: run Tools/Stickers125/Build set"); return; }
        var l = PlayerSettings.GetPreloadedAssets().Where(o => o != null).ToList();
        l.Add(set);
        PlayerSettings.SetPreloadedAssets(l.ToArray());
        Debug.Log("WT_STICK125_BUILD preloaded=1 sprites=" + set.sprites.Count);
    }

    public void OnPostprocessBuild(BuildReport report) { Remove(); }

    static void Remove()
    {
        Object[] pre = PlayerSettings.GetPreloadedAssets();
        if (pre == null || !pre.Any(o => o is Stickers125Set)) return;
        PlayerSettings.SetPreloadedAssets(pre.Where(o => o != null && !(o is Stickers125Set)).ToArray());
    }
}
