using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace WorldTour.World
{
    /// <summary>
    /// HEAP1: a big place bundle is read from a file instead of from the wasm heap. The page fetches it (and keeps it in the browser's Cache storage, as Unity's own bundle cache did),
    /// hands the bytes to the engine's in-memory file system, which lives outside the wasm heap, and LoadFromFile then reads it block by block. The wasm heap never holds the whole file.
    /// Web player only. Off with <c>?bundlefile=off</c> in the page address. Any failure falls back to the old download (<see cref="PlaceBundles"/>).
    /// </summary>
    public static class BundleFile
    {
        /// <summary>The places that load this way: the ones big enough to matter.</summary>
        static readonly string[] Ids = { "steam15" };
        static readonly Dictionary<string, string> _files = new Dictionary<string, string>();   // id -> file name handed to the page

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { _files.Clear(); }

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void WT_BundleFetch(string url, string name);
        [DllImport("__Internal")] static extern int WT_BundleState(string name);
        [DllImport("__Internal")] static extern double WT_BundleGot(string name);
        [DllImport("__Internal")] static extern void WT_BundleDrop(string name, int forget);
#else
        static void WT_BundleFetch(string url, string name) { }
        static int WT_BundleState(string name) { return -1; }
        static double WT_BundleGot(string name) { return 0; }
        static void WT_BundleDrop(string name, int forget) { }
#endif

        /// <summary>CR2: the last <see cref="Load"/> was given up because no bytes came.</summary>
        public static bool Stalled { get; private set; }

        public static bool Wanted(string id)
        {
            if (Application.isEditor || Application.platform != RuntimePlatform.WebGLPlayer) return false;
            if (Array.IndexOf(Ids, id) < 0) return false;
            return (Application.absoluteURL ?? "").IndexOf("bundlefile=off", StringComparison.Ordinal) < 0;
        }

        /// <summary>Fetches <paramref name="url"/> into a file and opens it. <paramref name="done"/> gets the bundle, or null when the old way should be used.</summary>
        public static IEnumerator Load(string id, string file, string url, Action<AssetBundle> done)
        {
            Drop(id);
            WT_BundleFetch(url, file);
            int state;
            Stalled = false; var watch = new StallWatch();   // CR2
            while ((state = WT_BundleState(file)) == 0)
            {
                if (watch.Stalled(WT_BundleGot(file), Time.unscaledDeltaTime)) { Stalled = true; break; }
                yield return null;
            }
            if (state != 1) { Debug.Log("WT_BUNDLE_FILE id=" + id + " fetch failed, old way"); WT_BundleDrop(file, 0); done(null); yield break; }
            var op = AssetBundle.LoadFromFileAsync("/tmp/" + file);
            yield return op;
            var b = op.assetBundle;
            if (b == null) { Debug.Log("WT_BUNDLE_FILE id=" + id + " open failed, old way"); WT_BundleDrop(file, 1); done(null); yield break; }
            _files[id] = file;
            Debug.Log("WT_BUNDLE_FILE id=" + id + " ok");
            done(b);
        }

        /// <summary>Removes the place's file from the in-memory file system. Call after its bundle is unloaded. Safe for any id and safe twice.</summary>
        public static void Drop(string id)
        {
            string f;
            if (!_files.TryGetValue(id, out f)) return;
            _files.Remove(id);
            WT_BundleDrop(f, 0);
        }
    }
}
