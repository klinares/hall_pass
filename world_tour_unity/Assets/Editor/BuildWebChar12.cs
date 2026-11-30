// Phase 12 (LIVE12): the new characters (12.1: the Star and Bellatrix on Char12Body) in live play, behind the same switch as the new neighborhood.
//
//   THE WORD: BuildWeb.Char12Default = "hub" follows the hub switch (BuildWebWorld.Hub12Default): on when the hub word is "on", else off. So the lead's one flip
//   of Hub12Default puts the new neighborhood, the new interiors (Interior12Default "hub") AND the new characters live together. -char12 off|on|hub overrides
//   it for one build ("both" hub builds keep the old characters unless -char12 on).
//
//   HOW: a world build (the WorldTourWorld page template) with the word on carries Assets/World/Art12/Characters/Char12Live.asset (a Char12LiveSet:
//   Rest12_Human, Rest12_Riff, Char12.mat, the 1.50 m Star's marker 0.55 m and dog follow 1.45 m) in its PRELOADED ASSETS, for that build only (added in
//   the preprocess callback, removed in the postprocess one; BuildWorld also writes ProjectSettings.asset back after every build). In the player the set
//   switches Char12Live on, which dresses the player's Star and her dog in every scene as it loads (WorldTour.World.Characters12.Char12Live). No scene file
//   changes and nothing is done to scenes at build time, so Unity's build cache can never hand an "off" build a dressed scene. Word off: nothing added, the
//   live build. The build log says WT_CHAR12_LIVE_BUILD preloaded=1|0.
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;
using WorldTour.World.Characters12;
using WorldTour.World.Characters12.EditorTools;

public static partial class BuildWeb
{
    /// <summary>
    /// Phase 12 (LIVE12): the switch for the new characters in live play. "hub" (the default) = on exactly when the hub word (<see cref="Hub12Mode"/>) is "on";
    /// "off" | "on" decide on their own; -char12 off|on|hub overrides it for one build.
    /// </summary>
    public const string Char12Default = "hub";

    /// <summary>"on" or "off" for this build (see <see cref="Char12Default"/>).</summary>
    public static string Char12Mode
    {
        get
        {
            string a = Arg("-char12");
            a = string.IsNullOrEmpty(a) ? Char12Default : a.Trim().ToLowerInvariant();
            if (a == "hub") a = Hub12Mode == "on" ? "on" : "off";
            return a == "on" ? "on" : "off";
        }
    }

    /// <summary>The asset the world build preloads when the new characters are on.</summary>
    public const string Char12LiveSetPath = "Assets/World/Art12/Characters/Char12Live.asset";

    /// <summary>The 1.50 m Star's numbers (LIVE12).</summary>
    public const float Char12MarkerSize = 0.55f, Char12DogFollow = 1.45f;
}

/// <summary>Phase 12 (LIVE12): puts the <see cref="Char12LiveSet"/> in a world build's preloaded assets while <see cref="BuildWeb.Char12Mode"/> is "on", and takes it out after.</summary>
public sealed class Char12LiveBuild : IPreprocessBuildWithReport, IPostprocessBuildWithReport
{
    public int callbackOrder { get { return 0; } }

    const string WorldTemplate = "PROJECT:WorldTourWorld";

    public void OnPreprocessBuild(BuildReport report)
    {
        Remove();   // never left over from an earlier build
        if (PlayerSettings.WebGL.template != WorldTemplate) return;   // the 2D game's build: never
        if (BuildWeb.Char12Mode != "on") { Debug.Log("WT_CHAR12_LIVE_BUILD preloaded=0 (char12 off)"); return; }
        Char12LiveSet set = Ensure();
        if (set == null) { Debug.LogError("WT_CHAR12_LIVE_BUILD preloaded=0 faults=missing_assets (Rest12_Human, Rest12_Riff or Char12.mat)"); return; }
        var l = PlayerSettings.GetPreloadedAssets().Where(o => o != null).ToList();
        l.Add(set);
        PlayerSettings.SetPreloadedAssets(l.ToArray());
        Debug.Log("WT_CHAR12_LIVE_BUILD preloaded=1 set=" + BuildWeb.Char12LiveSetPath + " human=" + set.human.name + " dog=" + set.dog.name + " mat=" + set.material.name
            + " marker=" + set.markerSize + " dogFollow=" + set.dogFollow);
    }

    public void OnPostprocessBuild(BuildReport report) { Remove(); }

    /// <summary>Takes any Char12LiveSet out of the preloaded assets.</summary>
    static void Remove()
    {
        Object[] pre = PlayerSettings.GetPreloadedAssets();
        if (pre == null || !pre.Any(o => o is Char12LiveSet)) return;
        PlayerSettings.SetPreloadedAssets(pre.Where(o => o != null && !(o is Char12LiveSet)).ToArray());
    }

    /// <summary>The set asset, made (or brought up to date) from the character assets.</summary>
    public static Char12LiveSet Ensure()
    {
        var human = AssetDatabase.LoadAssetAtPath<Rest12>(Char12Builder.HumanRestPath);
        var dog = AssetDatabase.LoadAssetAtPath<Rest12>(Char12Builder.RiffRestPath);
        var mat = AssetDatabase.LoadAssetAtPath<Material>(Char12Builder.MatPath);
        if (human == null || dog == null || mat == null) return null;
        var set = AssetDatabase.LoadAssetAtPath<Char12LiveSet>(BuildWeb.Char12LiveSetPath);
        bool made = set == null;
        if (made) set = ScriptableObject.CreateInstance<Char12LiveSet>();
        bool changed = made || set.human != human || set.dog != dog || set.material != mat || set.markerSize != BuildWeb.Char12MarkerSize || set.dogFollow != BuildWeb.Char12DogFollow;
        set.human = human; set.dog = dog; set.material = mat; set.markerSize = BuildWeb.Char12MarkerSize; set.dogFollow = BuildWeb.Char12DogFollow;
        if (made) AssetDatabase.CreateAsset(set, BuildWeb.Char12LiveSetPath);
        else if (changed) EditorUtility.SetDirty(set);
        if (changed) AssetDatabase.SaveAssets();
        return set;
    }
}

/// <summary>
/// Phase 12 (LIVE12): EMPTY on purpose. The first LIVE12 build dressed scenes here at build time, and Unity 6 caches processed scenes (a second build reused them
/// without calling back). This class stays, at a new <see cref="BuildCallbackVersionAttribute"/>, so every scene cached from that version is processed again
/// (undressed) in the next build. Dressing now happens at run time (Char12Live). Delete after go-live once a clean build has run.
/// </summary>
[BuildCallbackVersion(2)]
public sealed class Char12LiveScenes : IProcessSceneWithReport
{
    public int callbackOrder { get { return 0; } }
    public void OnProcessScene(Scene scene, BuildReport report) { }
}
