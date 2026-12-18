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
    /// <summary>Stage 15D: the TEXT switch for Brasswick (townspeople's lines, the Outfitters stall, the noticeboard, sticker names): "off" by default until the adviser has read CONTENT_15.md; -steam15text on|off overrides it for one build.</summary>
    public const string Steam15TextDefault = "off";
    /// <summary>Stage 15D (STEAM15J): the TOWN switch for Brasswick (townspeople, dogs, the ten floor stickers): "off" by default until the adviser has approved box 1; -steam15town on|off overrides it for one build.</summary>
    public const string Steam15TownDefault = "off";
    /// <summary>Stage 15D box 2 (STEAM15L): the GEAR WORKS switch (the activity in the factory yard): "off" by default until the adviser has read CONTENT_15 part 2; -steam15gear on|off overrides it for one build.</summary>
    public const string Steam15GearDefault = "off";
    public static string Steam15GearMode
    {
        get
        {
            string a = Arg("-steam15gear");
            a = string.IsNullOrEmpty(a) ? Steam15GearDefault : a.Trim().ToLowerInvariant();
            return a == "on" ? "on" : "off";
        }
    }
    /// <summary>Stage 15D box 3 (STEAM15M3): the STATION DISPATCHER switch (the activity on the station platform): "off" by default until the adviser has read CONTENT_15 part 3; -steam15dispatch on|off overrides it for one build.</summary>
    public const string Steam15DispatchDefault = "off";
    public static string Steam15DispatchMode
    {
        get
        {
            string a = Arg("-steam15dispatch");
            a = string.IsNullOrEmpty(a) ? Steam15DispatchDefault : a.Trim().ToLowerInvariant();
            return a == "on" ? "on" : "off";
        }
    }
    /// <summary>Stage 15D box 4 (STEAM15M4): the AIRSHIP RUN switch (the activity on the dock): "off" by default until the adviser has read CONTENT_15 part 4; -steam15airship on|off overrides it for one build.</summary>
    public const string Steam15AirshipDefault = "off";
    public static string Steam15AirshipMode
    {
        get
        {
            string a = Arg("-steam15airship");
            a = string.IsNullOrEmpty(a) ? Steam15AirshipDefault : a.Trim().ToLowerInvariant();
            return a == "on" ? "on" : "off";
        }
    }
    public static string Steam15TownMode
    {
        get
        {
            string a = Arg("-steam15town");
            a = string.IsNullOrEmpty(a) ? Steam15TownDefault : a.Trim().ToLowerInvariant();
            return a == "on" ? "on" : "off";
        }
    }
    public static string Steam15TextMode
    {
        get
        {
            string a = Arg("-steam15text");
            a = string.IsNullOrEmpty(a) ? Steam15TextDefault : a.Trim().ToLowerInvariant();
            return a == "on" ? "on" : "off";
        }
    }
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
        // 15D: what the runtime-built town needs from the main build (the scene bundle is at its size limit): the town's own character prefabs, one plain material, the text switch
        var people = new System.Collections.Generic.List<GameObject>();
        foreach (string n in new[] { "Folk12_Mom", "Folk12_Dad", "Folk12_Grandma", "Folk12_Grandpa", "Folk12_Boy", "Folk12_Kid", "Crew12_Mint", "Crew12_Orange", "Crew12_Yellow" })
        {
            var g = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/World/Art12/Characters/Prefabs/" + n + ".prefab");
            if (g != null) people.Add(g);
        }
        set.people = people.ToArray();
        set.plain = PlainMaterial();
        set.text = BuildWeb.Steam15TextMode == "on";
        set.town = BuildWeb.Steam15TownMode == "on";
        set.airship = BuildWeb.Steam15AirshipMode == "on";   // 15D box 4: the switch; the questions file always rides along (a few KB of [placeholders], read only with the switch on, or with wt_test and steam15airship=on in the URL)
        set.airshipData = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/World/Steam15/Data/steam15_airship.json");
        set.dispatch = BuildWeb.Steam15DispatchMode == "on";   // 15D box 3: the switch; the questions file always rides along (a few KB of [placeholders], read only with the switch on, or with wt_test and steam15dispatch=on in the URL)
        set.dispatchData = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/World/Steam15/Data/steam15_dispatch.json");
        set.gear = BuildWeb.Steam15GearMode == "on";   // 15D box 2: the switch; the questions file always rides along (a few KB of [placeholders], read only with the switch on, or with wt_test and steam15gear=on in the URL)
        set.gearData = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/World/Steam15/Data/steam15_gear.json");
        EditorUtility.SetDirty(set); AssetDatabase.SaveAssets();
        Debug.Log("WT_STEAM15_BUILD people=" + people.Count + " plain=" + (set.plain != null ? 1 : 0) + " text=" + (set.text ? 1 : 0) + " town=" + (set.town ? 1 : 0));
        var l = PlayerSettings.GetPreloadedAssets().Where(o => o != null).ToList();
        l.Add(set);
        PlayerSettings.SetPreloadedAssets(l.ToArray());
        if (System.Environment.GetCommandLineArgs().Contains("-steam15http")) PlayerSettings.insecureHttpOption = InsecureHttpOption.AlwaysAllowed;
        Debug.Log("WT_STEAM15_BUILD preloaded=1");
    }

    static WebGLMemoryGrowthMode _gm; static int _gs; static bool _gsSet;
    static Material PlainMaterial()
    {
        const string mp = "Assets/World/Steam15/Materials/Steam15_Town.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(mp);
        if (m != null) return m;
        var sh = Shader.Find("Universal Render Pipeline/Lit"); if (sh == null) return null;
        m = new Material(sh) { name = "Steam15_Town" };
        m.SetColor("_BaseColor", Color.white); m.SetFloat("_Smoothness", 0.15f); m.SetFloat("_Metallic", 0f);
        AssetDatabase.CreateAsset(m, mp); AssetDatabase.SaveAssets();
        return m;
    }

    public void OnPostprocessBuild(BuildReport report)
    {
        var s15 = AssetDatabase.LoadAssetAtPath<Steam15Set>(SetPath);
        if (s15 != null && (s15.text || s15.town || s15.gear || s15.gearData != null || s15.dispatch || s15.dispatchData != null || s15.airship || s15.airshipData != null)) { s15.text = false; s15.town = false; s15.gear = false; s15.gearData = null; s15.dispatch = false; s15.dispatchData = null; s15.airship = false; s15.airshipData = null; EditorUtility.SetDirty(s15); AssetDatabase.SaveAssets(); }   // the file on disk stays text-off
        Remove(); if (_gsSet) { PlayerSettings.WebGL.memoryGrowthMode = _gm; PlayerSettings.WebGL.linearMemoryGrowthStep = _gs; _gsSet = false; } }

    static void Remove()
    {
        Object[] pre = PlayerSettings.GetPreloadedAssets();
        if (pre == null || !pre.Any(o => o is Steam15Set)) return;
        PlayerSettings.SetPreloadedAssets(pre.Where(o => o != null && !(o is Steam15Set)).ToArray());
    }
}
