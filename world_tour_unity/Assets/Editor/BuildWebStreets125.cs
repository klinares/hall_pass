// Stage 12.5 (STREETA): THE SWITCH for the extra venue streets (Street125_<venue>.unity, built by Street125BuilderA.cs and STREETB's builder), in a block of its own, shaped like
// Home12Default. "off" = today's build byte for byte: no street scene is in the scene list, so Streets125Host never starts and no gate is made. "on" = every Street125_<venue>.unity
// that exists is added to the scene list after the Home12 block (a missing one is skipped, so a half-done set never breaks a build). -streets125 on|off overrides it for one build.
// The scene list code in BuildWebWorld.cs calls Streets125Scenes(list) once (after the Home12 block). Streets125_PrintScenes writes the default list plus the streets to
// a text file (-listOut <file>, ";"-separated) for scratch builds that pass -worldScenes.
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public static partial class BuildWeb
{
    /// <summary>
    /// Stage 12.5 (STREETA/STREETB): the switch for the extra street at each venue: "off", "b" (STREETB's four only) or "on" (all eight); -streets125 on|off overrides it for one build.
    /// </summary>
    public const string Streets125Default = "on";   // 12.5 part 2 go-live 2026-12-09: all eight streets
    /// <summary>Stage 12.5 (STICKERS): the hidden stickers switch, read by name in BuildWebStickers125.cs. "on" since the 12.5 part 2 go-live (venue stickers only; the streets have none yet).</summary>
    public const string Stickers125Default = "on";
    public static string Streets125Mode
    {
        get
        {
            string a = Arg("-streets125");
            a = string.IsNullOrEmpty(a) ? Streets125Default : a.Trim().ToLowerInvariant();
            return a == "on" || a == "b" ? a : "off";
        }
    }

    /// <summary>Adds each existing Street125_&lt;venue&gt;.unity to the list while the switch is "on".</summary>
    static void Streets125Scenes(List<string> list)
    {
        if (Streets125Mode == "off") return;
        // lead 2026-12-06 (advisor 09:20): "b" = STREETB's four only (club, theater, festival, arena); STREETA's four stay out of the build until they fit +4 MB.
        // Streets125.SceneOf checks CanStreamedLevelBeLoaded, so a street not in the list gets no gate at run time.
        string[] ids = Streets125Mode == "b" ? new[] { "club", "theater", "festival", "arena" } : new[] { "coffee", "records", "rec", "rooftop", "club", "theater", "festival", "arena" };
        foreach (string id in ids)
        {
            string path = "Assets/World/Scenes/Street125_" + id + ".unity";
            if (File.Exists(path) && !list.Contains(path)) list.Add(path);
        }
        Debug.Log("WT_STREET125 build scenes added=" + list.FindAll(p => p.Contains("Street125_")).Count);
    }

    /// <summary>Scratch builds before the one-line call is in BuildWebWorld.cs: prints the default list plus the streets (when "on") to -listOut.</summary>
    public static void Streets125_PrintScenes()
    {
        var list = new List<string>(DefaultWorldScenes);
        Streets125Scenes(list);
        string o = Arg("-listOut");
        if (!string.IsNullOrEmpty(o)) File.WriteAllText(o, string.Join(";", list));
        EditorApplication.Exit(0);
    }
}
