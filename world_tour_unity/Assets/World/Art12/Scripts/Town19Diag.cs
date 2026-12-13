using System;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using UnityEngine.LowLevel;
using UnityEngine.Rendering;

namespace WorldTour.World.Art12
{
    /// <summary>
    /// GFX19I diagnostics (test URLs only, behind ?wt_test&amp;gfx19=on): ?gfx19prof=1 times every PlayerLoop leaf system and logs WT_GFX19PROF every 5 s;
    /// ?gfx19mb=1 lists MonoBehaviour types and batching facts; ?gfx19dis=mb:Type,phys,col,ren:Prefix,anim,ps switches parts off to read their cost.
    /// Visual and gameplay code are untouched; nothing runs unless asked for.
    /// </summary>
    public class Town19Diag : MonoBehaviour
    {
        class ProfMark { }
        static readonly List<string> Names = new List<string>();
        static double[] _acc = new double[512]; static long _last; static int _frames; static readonly double Tick = 1000.0 / Stopwatch.Frequency;
        static int _first = -1;

        public static void Run(string url, Transform host)
        {
            if (url.IndexOf("gfx19dis=", StringComparison.Ordinal) >= 0) Disable(url);
            if (url.IndexOf("gfx19mb=1", StringComparison.Ordinal) >= 0) Lists();
            if (url.IndexOf("gfx19prof=1", StringComparison.Ordinal) >= 0) { Install(); host.gameObject.AddComponent<Town19Diag>(); }
        }

        static void Install()
        {
            var root = PlayerLoop.GetCurrentPlayerLoop();
            Names.Clear(); Names.Add("frameGap(outside loop)");
            var list = new List<PlayerLoopSystem>();
            list.Add(new PlayerLoopSystem { type = typeof(ProfMark), updateDelegate = () => { long n = Stopwatch.GetTimestamp(); if (_last != 0) _acc[0] += (n - _last) * Tick; _last = n; _frames++; } });
            foreach (var s in root.subSystemList) list.Add(Wrap(s, s.type.Name));
            root.subSystemList = list.ToArray();
            PlayerLoop.SetPlayerLoop(root);
        }

        static PlayerLoopSystem Wrap(PlayerLoopSystem s, string path)
        {
            if (s.subSystemList == null || s.subSystemList.Length == 0) return s;
            var l = new List<PlayerLoopSystem>();
            foreach (var c in s.subSystemList)
            {
                string nm = path + "." + c.type.Name;
                if (c.subSystemList != null && c.subSystemList.Length > 0) { l.Add(Wrap(c, nm)); continue; }
                l.Add(c);
                int idx = Names.Count; Names.Add(nm);
                if (idx >= _acc.Length) Array.Resize(ref _acc, idx * 2);
                l.Add(new PlayerLoopSystem { type = typeof(ProfMark), updateDelegate = () => { long n = Stopwatch.GetTimestamp(); _acc[idx] += (n - _last) * Tick; _last = n; } });
            }
            s.subSystemList = l.ToArray();
            return s;
        }

        float _t0;
        void Start() { _t0 = Time.realtimeSinceStartup; }
        void Update()
        {
            if (Time.realtimeSinceStartup - _t0 < 5f || _frames < 30) return;
            _t0 = Time.realtimeSinceStartup;
            double tot = 0; for (int i = 0; i < Names.Count; i++) tot += _acc[i];
            var idx = new List<int>(); for (int i = 0; i < Names.Count; i++) idx.Add(i);
            idx.Sort((a, b) => _acc[b].CompareTo(_acc[a]));
            var sb = new System.Text.StringBuilder();
            sb.Append("WT_GFX19PROF frames=").Append(_frames).Append(" msPerFrame=").Append((tot / _frames).ToString("F2")).Append(" |");
            for (int k = 0; k < 14 && k < idx.Count; k++) sb.Append(' ').Append(Names[idx[k]]).Append('=').Append((_acc[idx[k]] / _frames).ToString("F2"));
            UnityEngine.Debug.Log(sb.ToString());
            Array.Clear(_acc, 0, _acc.Length); _frames = 0;
        }

        static void Lists()
        {
            var c = new Dictionary<string, int>(); var ce = new Dictionary<string, int>();
            foreach (var m in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
            {
                if (m == null) continue; string n = m.GetType().Name; int v; c.TryGetValue(n, out v); c[n] = v + 1;
                if (m.isActiveAndEnabled) { ce.TryGetValue(n, out v); ce[n] = v + 1; }
            }
            var keys = new List<string>(c.Keys); keys.Sort((a, b) => c[b].CompareTo(c[a]));
            foreach (var k in keys) { int e; ce.TryGetValue(k, out e); UnityEngine.Debug.Log("WT_GFX19MB " + k + " n=" + c[k] + " active=" + e); }
            int anim = 0, animCull = 0, rb = 0, col = 0, mcol = 0, stat = 0, rend = 0, inst = 0, mats = 0, dyn = 0; long tris = 0, trisSkin = 0;
            var seen = new HashSet<Material>();
            foreach (var a in FindObjectsByType<Animator>(FindObjectsSortMode.None)) if (a.isActiveAndEnabled) { anim++; if (a.cullingMode == AnimatorCullingMode.AlwaysAnimate) animCull++; }
            rb = FindObjectsByType<Rigidbody>(FindObjectsSortMode.None).Length;
            foreach (var x in FindObjectsByType<Collider>(FindObjectsSortMode.None)) { col++; if (x is MeshCollider) mcol++; }
            foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (!r.enabled || !r.gameObject.activeInHierarchy) continue; rend++; if (r.isPartOfStaticBatch) stat++; if (r.gameObject.isStatic) dyn++;
                foreach (var m in r.sharedMaterials) if (m != null && seen.Add(m) && m.enableInstancing) inst++;
                var mf = r.GetComponent<MeshFilter>(); if (mf != null && mf.sharedMesh != null) tris += mf.sharedMesh.triangles.Length / 3;
                var sk = r as SkinnedMeshRenderer; if (sk != null && sk.sharedMesh != null) trisSkin += sk.sharedMesh.triangles.Length / 3;
            }
            mats = seen.Count;
            UnityEngine.Debug.Log("WT_GFX19FACTS animators=" + anim + " alwaysAnimate=" + animCull + " rigidbodies=" + rb + " colliders=" + col + " meshColliders=" + mcol + " renderers=" + rend
                + " staticBatched=" + stat + " staticFlag=" + dyn + " materials=" + mats + " instancingMats=" + inst + " tris=" + tris + " skinTris=" + trisSkin
                + " targetFps=" + Application.targetFrameRate + " vsync=" + QualitySettings.vSyncCount + " srpBatcher=" + GraphicsSettings.useScriptableRenderPipelineBatching);
        }

        static void Disable(string url)
        {
            int i = url.IndexOf("gfx19dis=", StringComparison.Ordinal) + 9; string v = url.Substring(i); int e = v.IndexOfAny(new[] { '&', '#' }); if (e >= 0) v = v.Substring(0, e);
            foreach (string t in v.Split(','))
            {
                int n = 0;
                if (t == "phys") { Physics.simulationMode = SimulationMode.Script; n = 1; }
                else if (t == "col") foreach (var x in FindObjectsByType<Collider>(FindObjectsSortMode.None)) { x.enabled = false; n++; }
                else if (t == "anim") foreach (var x in FindObjectsByType<Animator>(FindObjectsSortMode.None)) { x.enabled = false; n++; }
                else if (t == "ps") foreach (var x in FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None)) { x.gameObject.SetActive(false); n++; }
                else if (t == "light") foreach (var x in FindObjectsByType<Light>(FindObjectsSortMode.None)) if (x.type != LightType.Directional) { x.enabled = false; n++; }
                else if (t.StartsWith("mb:", StringComparison.Ordinal)) { string tn = t.Substring(3); foreach (var m in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)) if (m != null && m.GetType().Name == tn) { m.enabled = false; n++; } }
                else if (t.StartsWith("ren:", StringComparison.Ordinal)) { string p = t.Substring(4); foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None)) if (r.gameObject.name.StartsWith(p, StringComparison.Ordinal)) { r.enabled = false; n++; } }
                UnityEngine.Debug.Log("WT_GFX19DIS " + t + " n=" + n);
            }
        }
    }
}
