// BAKE22: THE SWITCH for the French bakery (Assets/World/Bake22), in a block of its own, shaped like BuildWebRest20.cs. "off" = today's build: the Bake22Set asset is not in the preloaded assets, no bakery code runs,
// nothing is built on the hub, no bundle is asked for and the save key is never written. "on" = a world build carries Assets/World/Bake22/Bake22Live.asset (the data text, the townspeople who come in, one plain material)
// in its PRELOADED ASSETS for that build only (added in the preprocess callback, removed in the postprocess one). The room is a scene AssetBundle "bake22" (never in the player data). The word: -bake22 on|off on the
// command line, else BuildWeb.Bake22Default. -bake22text on shows the words as approved (default on: the owner approved them 2026-12-24; off puts each in [brackets]). -bake22http lets a scratch test build fetch the bundle over plain http on localhost.
// The log says WT_BAKE22_BUILD preloaded=1|0.
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using WorldTour.World.Bake22;

public static partial class BuildWeb
{
    /// <summary>BAKE22: the switch for the bakery: "on" or "off"; -bake22 on|off overrides it for one build.</summary>
    public const string Bake22Default = "off";
    /// <summary>The one switch for the words: "on" once every line of bakery.json is approved.</summary>
    public const string Bake22TextDefault = "on";
    public static string Bake22Mode { get { return Bake22Word("-bake22", Bake22Default); } }
    public static string Bake22TextMode { get { return Bake22Word("-bake22text", Bake22TextDefault); } }
    static string Bake22Word(string flag, string dflt)
    {
        string a = Arg(flag);
        a = string.IsNullOrEmpty(a) ? dflt : a.Trim().ToLowerInvariant();
        return a == "on" ? "on" : "off";
    }
}

/// <summary>Puts the <see cref="Bake22Set"/> in a world build's preloaded assets while <see cref="BuildWeb.Bake22Mode"/> is "on", and takes it out after.</summary>
public sealed class Bake22LiveBuild : IPreprocessBuildWithReport, IPostprocessBuildWithReport
{
    public int callbackOrder { get { return 2; } }
    const string WorldTemplate = "PROJECT:WorldTourWorld";
    const string SetPath = "Assets/World/Bake22/Bake22Live.asset", MatPath = "Assets/World/Bake22/Bake22_Plain.mat", DataPath = "Assets/World/Bake22/Data/bakery.json";
    const string People = "Assets/World/Art12/Characters/Prefabs/";
    static readonly string[] Folk = { "Folk12_Mom", "Folk12_Grandpa", "Folk12_Boy", "Folk12_Grandma", "Folk12_Dad", "Folk12_Kid" };

    public void OnPreprocessBuild(BuildReport report)
    {
        Remove();
        if (PlayerSettings.WebGL.template != WorldTemplate) return;   // the 2D game's build: never
        if (BuildWeb.Bake22Mode != "on") { Debug.Log("WT_BAKE22_BUILD preloaded=0 (bake22 off)"); return; }
        var data = AssetDatabase.LoadAssetAtPath<TextAsset>(DataPath);
        if (data == null) throw new BuildFailedException("BAKE22 is on but " + DataPath + " is missing");
        var plain = AssetDatabase.LoadAssetAtPath<Material>(MatPath);
        if (plain == null)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");   // already in the build (Simple Lit would add about 0.1 MB of shader to the data file)
            if (shader == null) throw new BuildFailedException("BAKE22: no shader for the plain material");
            plain = new Material(shader) { name = "Bake22_Plain" };
            plain.SetColor("_BaseColor", new Color(0.82f, 0.62f, 0.42f));
            AssetDatabase.CreateAsset(plain, MatPath);
        }
        var set = AssetDatabase.LoadAssetAtPath<Bake22Set>(SetPath);
        if (set == null) { set = ScriptableObject.CreateInstance<Bake22Set>(); AssetDatabase.CreateAsset(set, SetPath); }
        set.data = data; set.plain = plain; set.text = BuildWeb.Bake22TextMode == "on";
        set.people = Folk.Select(n => AssetDatabase.LoadAssetAtPath<GameObject>(People + n + ".prefab")).Where(o => o != null).ToArray();
        EditorUtility.SetDirty(set); AssetDatabase.SaveAssets();
        var l = PlayerSettings.GetPreloadedAssets().Where(o => o != null).ToList();
        l.Add(set);
        PlayerSettings.SetPreloadedAssets(l.ToArray());
        if (System.Environment.GetCommandLineArgs().Contains("-bake22http")) PlayerSettings.insecureHttpOption = InsecureHttpOption.AlwaysAllowed;
        Debug.Log("WT_BAKE22_BUILD preloaded=1 people=" + set.people.Length + " text=" + (set.text ? 1 : 0));
    }

    public void OnPostprocessBuild(BuildReport report) { Remove(); }

    static void Remove()
    {
        Object[] pre = PlayerSettings.GetPreloadedAssets();
        if (pre == null || !pre.Any(o => o is Bake22Set)) return;
        PlayerSettings.SetPreloadedAssets(pre.Where(o => o != null && !(o is Bake22Set)).ToArray());
    }
}
