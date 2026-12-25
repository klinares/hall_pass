using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace WorldTour.World.Bake22.Editor
{
    /// <summary>
    /// BAKE22: ships the dressed bakery (Assets/World/Bake22/Bake22.unity, made by Assets/Editor/Bake22Dress) as its own LZ4 scene AssetBundle, bake22_&lt;hash8&gt;.bundle,
    /// and writes its line in places.json; every other place keeps its line and its file is not touched (as Rest20Builder.BuildBundle).
    /// Batch: -executeMethod Bake22Dress.Bundle -bundleOut &lt;site&gt;/Bundles (or this class's BuildAll, which also exits).
    /// </summary>
    public static class Bake22Builder
    {
        public const string Id = "bake22", ScenePath = "Assets/World/Bake22/Bake22.unity";
        public const long MaxBytes = 5 * 1000 * 1000;

        static string Arg(string n) { var a = Environment.GetCommandLineArgs(); for (int i = 0; i < a.Length - 1; i++) if (a[i] == n) return a[i + 1]; return null; }

        [Serializable] sealed class Entry { public string id, file, hash, scene, needs; }
        [Serializable] sealed class Index { public Entry[] places; }

        public static void BuildAll()
        {
            try { BuildBundle(); EditorApplication.Exit(0); }
            catch (Exception e) { Debug.LogError("B22 bundle failed: " + e); EditorApplication.Exit(1); }
        }

        public static void BuildBundle()
        {
            if (!File.Exists(ScenePath)) throw new Exception("no " + ScenePath + ": run Bake22Dress.Run first");
            string outDir = Arg("-bundleOut") ?? "D:/repos/scratchbuild/bake22/site/Bundles";
            string tmp = outDir + "_tmp_" + Id; if (Directory.Exists(tmp)) Directory.Delete(tmp, true); Directory.CreateDirectory(tmp); Directory.CreateDirectory(outDir);
            var m = BuildPipeline.BuildAssetBundles(tmp, new[] { new AssetBundleBuild { assetBundleName = Id + ".bundle", assetNames = new[] { ScenePath } } }, BuildAssetBundleOptions.ChunkBasedCompression | BuildAssetBundleOptions.StrictMode, BuildTarget.WebGL);
            if (m == null) throw new Exception("bundle build failed");
            string h = m.GetAssetBundleHash(Id + ".bundle").ToString(), file = Id + "_" + h.Substring(0, 8) + ".bundle";
            long size = new FileInfo(tmp + "/" + Id + ".bundle").Length;
            if (size > MaxBytes) throw new Exception("bundle " + size + " bytes is over the " + MaxBytes + " limit: nothing written");
            foreach (var old in Directory.GetFiles(outDir, Id + "_*.bundle")) File.Delete(old);
            File.Copy(tmp + "/" + Id + ".bundle", outDir + "/" + file, true);
            string idxPath = outDir + "/places.json"; var list = new List<Entry>();
            if (File.Exists(idxPath)) { var old = JsonUtility.FromJson<Index>(File.ReadAllText(idxPath)); if (old != null && old.places != null) list.AddRange(old.places.Where(e => e.id != Id)); }
            list.Add(new Entry { id = Id, file = file, hash = h, scene = ScenePath, needs = "" });
            File.WriteAllText(idxPath, JsonUtility.ToJson(new Index { places = list.ToArray() }));
            Directory.Delete(tmp, true);
            Debug.Log("B22 bundle " + file + " bytes " + size + " places " + list.Count);
        }
    }
}
