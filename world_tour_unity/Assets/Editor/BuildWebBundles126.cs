// Stage 12.6 step 1 (SPEED126): THE SWITCH for scene bundles, shaped like Streets125Default. "off" (the default) = today's build byte for byte: no bundle is made, the street scenes stay in the player's scene list.
// "on" = the eight Street125 scenes leave the player's scene list and go into one scene AssetBundle each (LZ4), plus one "shared126" bundle for every asset two or more of them use (found with
// AssetDatabase.GetDependencies). The bundles go to <site>/Bundles/ with the content hash in the file name; the index (id, file, hash, scene, needs) is embedded in the player as
// Resources/Bundles126.txt (a generated file, removed after the build) so the game knows from its first frame which scenes are bundled (PlaceBundles.Has / Can).
// -bundles126 on|off overrides the default for one build. See DECISIONS "## 12.6 plan".
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

public static partial class BuildWeb
{
    public const string Bundles126Default = "off";
    public static string Bundles126Mode
    {
        get
        {
            string a = Arg("-bundles126");
            a = string.IsNullOrEmpty(a) ? Bundles126Default : a.Trim().ToLowerInvariant();
            return a == "on" ? "on" : "off";
        }
    }

    const string Bundles126GenFolder = "Assets/World/Bundles126Gen";   // holds Resources/Bundles126.txt during a build with the switch on; deleted after
    const string SharedName = "shared126";

    static bool IsBundled126(string scenePath) { return Path.GetFileName(scenePath).StartsWith("Street125_", StringComparison.Ordinal); }

    /// <summary>With the switch on: takes the bundled scenes out of the list and returns them.</summary>
    static string[] SplitBundleScenes126(ref string[] scenes)
    {
        if (Bundles126Mode != "on") return new string[0];
        var bundled = scenes.Where(IsBundled126).ToArray();
        scenes = scenes.Where(s => !IsBundled126(s)).ToArray();
        return bundled;
    }

    static bool KeepDependency126(string p)
    {
        if (!(p.StartsWith("Assets/", StringComparison.Ordinal) || p.StartsWith("Packages/", StringComparison.Ordinal))) return false;
        string ext = Path.GetExtension(p).ToLowerInvariant();
        switch (ext)
        {
            case ".cs": case ".dll": case ".asmdef": case ".asmref": case ".hlsl": case ".cginc": case ".glslinc": case ".unity": case ".meta": return false;
        }
        return true;
    }

    [Serializable] class Index126Entry { public string id, file, hash, scene, needs; }
    [Serializable] class Index126 { public List<Index126Entry> places = new List<Index126Entry>(); }

    /// <summary>Builds the bundles for <paramref name="scenes"/> into <paramref name="workDir"/> (cleared first), renames each file with its content hash, writes the embedded index and returns false on any problem.</summary>
    static bool BuildBundles126(string[] scenes, string workDir, Summary summary)
    {
        RemoveEmbeddedIndex126();
        if (Directory.Exists(workDir)) Directory.Delete(workDir, true);
        Directory.CreateDirectory(workDir);
        string raw = workDir + "_raw";
        if (Directory.Exists(raw)) Directory.Delete(raw, true);
        Directory.CreateDirectory(raw);

        // dependencies per scene, and which assets two or more scenes use
        var deps = new Dictionary<string, HashSet<string>>();
        var count = new Dictionary<string, int>();
        foreach (string sc in scenes)
        {
            var set = new HashSet<string>(AssetDatabase.GetDependencies(sc, true).Where(KeepDependency126));
            set.Remove(sc);
            deps[sc] = set;
            foreach (string d in set) count[d] = count.TryGetValue(d, out int n) ? n + 1 : 1;
        }
        var shared = count.Where(kv => kv.Value >= 2).Select(kv => kv.Key).OrderBy(p => p, StringComparer.Ordinal).ToList();
        long sharedBytes = shared.Sum(p => FileSize126(p));
        long ownBytes = deps.Values.Sum(set => set.Where(p => count[p] == 1).Sum(p => FileSize126(p)));
        Debug.Log("WT_BUNDLES126 scenes=" + scenes.Length + " sharedAssets=" + shared.Count + " sharedSourceBytes=" + sharedBytes + " ownSourceBytes=" + ownBytes);
        summary.warnings.Add("bundles126: " + scenes.Length + " scene bundles, " + shared.Count + " shared assets (source " + (sharedBytes >> 20) + " MB), scene-only source " + (ownBytes >> 20) + " MB");

        var builds = new List<AssetBundleBuild>();
        foreach (string sc in scenes)
            builds.Add(new AssetBundleBuild { assetBundleName = BundleName126(sc), assetNames = new[] { sc } });
        if (shared.Count > 0) builds.Add(new AssetBundleBuild { assetBundleName = SharedName, assetNames = shared.ToArray() });

        var manifest = BuildPipeline.BuildAssetBundles(raw, builds.ToArray(),
            BuildAssetBundleOptions.ChunkBasedCompression, BuildTarget.WebGL);
        if (manifest == null) { summary.errors.Add("BuildAssetBundles returned no manifest"); return false; }

        var index = new Index126();
        foreach (string name in builds.Select(b => b.assetBundleName))
        {
            string src = Path.Combine(raw, name);
            if (!File.Exists(src)) { summary.errors.Add("bundle file missing: " + name); return false; }
            string hash = manifest.GetAssetBundleHash(name).ToString();
            string file = name + "_" + hash + ".bundle";
            File.Copy(src, Path.Combine(workDir, file), true);
            long len = new FileInfo(src).Length;
            Debug.Log("WT_BUNDLES126 file=" + file + " bytes=" + len);
            bool isShared = name == SharedName;
            string scene = isShared ? "" : scenes.First(s => BundleName126(s) == name);
            string[] direct = manifest.GetAllDependencies(name);
            index.places.Add(new Index126Entry { id = isShared ? SharedName : Path.GetFileNameWithoutExtension(scene), file = file, hash = hash, scene = scene, needs = string.Join(",", direct) });
        }
        Directory.Delete(raw, true);
        WriteEmbeddedIndex126(JsonUtility.ToJson(index, true));
        return true;
    }

    static string BundleName126(string scenePath) { return Path.GetFileNameWithoutExtension(scenePath).ToLowerInvariant(); }

    static long FileSize126(string p) { try { return new FileInfo(p).Length; } catch { return 0; } }

    static void WriteEmbeddedIndex126(string json)
    {
        string res = Bundles126GenFolder + "/Resources";
        Directory.CreateDirectory(res);
        File.WriteAllText(res + "/Bundles126.txt", json, new UTF8Encoding(false));
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
    }

    /// <summary>Removes the generated folder (and its .meta files). Safe when it is not there.</summary>
    static void RemoveEmbeddedIndex126()
    {
        if (Directory.Exists(Bundles126GenFolder) || File.Exists(Bundles126GenFolder + ".meta"))
        {
            AssetDatabase.DeleteAsset(Bundles126GenFolder);
            if (Directory.Exists(Bundles126GenFolder)) Directory.Delete(Bundles126GenFolder, true);
            if (File.Exists(Bundles126GenFolder + ".meta")) File.Delete(Bundles126GenFolder + ".meta");
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        }
    }

    /// <summary>Copies the hashed bundle files into the staged player folder as Bundles/ (published with the build).</summary>
    static void CopyBundles126(string workDir, string player, Summary summary)
    {
        string dest = Path.Combine(player, "Bundles");
        Directory.CreateDirectory(dest);
        foreach (string f in Directory.GetFiles(workDir)) File.Copy(f, Path.Combine(dest, Path.GetFileName(f)), true);
    }
}
