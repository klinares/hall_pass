using System;
using System.Collections.Generic;
using UnityEngine;

namespace WorldTour.World.Art12
{
    /// <summary>
    /// GFX19I "pcpu" (Standard tier, under the gfx19 switch): the hub is CPU-bound by skinning and animating about 60 figures (UpdateAllSkinnedMeshes 8-16 ms a frame in WebGL).
    /// Knobs (default <see cref="Defaults"/>, override with ?gfx19cpu=skinw:2,slow:60,freeze:0): skinw = bones per vertex while skinning (1, 2 or 4);
    /// slow = figures smaller than this many screen pixels tall animate at 10 Hz instead of every frame; freeze = smaller than this: no animation at all.
    /// </summary>
    public class Town19Cpu : MonoBehaviour
    {
        public const string Defaults = "q1:150";
        class Fig { public Animator a; public SkinnedMeshRenderer[] sm; public SkinQuality[] q0; public float acc; public bool slow, frozen, low, hidden, baked, inView = true; public Mesh[] bm; public MeshRenderer[] mr; public MaterialPropertyBlock[] pb; }
        readonly List<Fig> _figs = new List<Fig>();
        float _bakePx, _slowPx, _freezePx, _lowPx, _hidePx, _scan = -99f, _eval = -99f; Camera _cam; readonly Plane[] _planes = new Plane[6];
        bool _wasLowRate;

        public static void Run(string url, Transform host)
        {
            string cfg = Defaults; int i = url.IndexOf("gfx19cpu=", StringComparison.Ordinal);
            if (i >= 0) { cfg = url.Substring(i + 9); int e = cfg.IndexOfAny(new[] { '&', '#' }); if (e >= 0) cfg = cfg.Substring(0, e); }
            if (cfg.Length == 0) return;
            var c = host.gameObject.AddComponent<Town19Cpu>(); c.Setup(cfg);
        }

        void Setup(string cfg)
        {
            foreach (string kv in cfg.Split(','))
            {
                var p = kv.Split(':'); if (p.Length != 2) continue; float v; if (!float.TryParse(p[1], out v)) continue;
                if (p[0] == "skinw") QualitySettings.skinWeights = v <= 1 ? SkinWeights.OneBone : v <= 2 ? SkinWeights.TwoBones : SkinWeights.FourBones;
                else if (p[0] == "slow") _slowPx = v;
                else if (p[0] == "freeze") _freezePx = v;
                else if (p[0] == "q1") _lowPx = v;
                else if (p[0] == "bake") _bakePx = v;
                else if (p[0] == "hide") _hidePx = v;
            }
            UnityEngine.Debug.Log("WT_GFX19CPU " + cfg + " skinWeights=" + QualitySettings.skinWeights);
        }

        void Update()
        {
            if (_slowPx <= 0f && _freezePx <= 0f && _lowPx <= 0f && _hidePx <= 0f && _bakePx <= 0f) return;
            if (_cam == null) _cam = Camera.main; if (_cam == null) return;
            if (Time.unscaledTime - _scan > 4f) { _scan = Time.unscaledTime; Rescan(); }
            if (Time.unscaledTime - _eval > 0.3f) { _eval = Time.unscaledTime; Eval(); }
            float dt = Time.deltaTime;
            for (int i = 0; i < _figs.Count; i++)
            {
                var f = _figs[i]; if (f.a == null) continue;
                if (f.baked)
                {
                    f.acc += dt;
                    if (f.acc >= 0.1f && f.inView) { f.a.Update(f.acc); f.acc = 0f; for (int k = 0; k < f.sm.Length; k++) Bake(f, k); }
                    for (int k = 0; k < f.sm.Length; k++) Draw(f, k);
                    continue;
                }
                if (!f.slow) continue;
                f.acc += dt; if (f.acc >= 0.1f) { f.a.Update(f.acc); f.acc = 0f; }
            }
        }

        void Bake(Fig f, int k)
        {
            var r = f.sm[k]; if (r == null) return;
            if (f.bm[k] == null)
            {
                f.bm[k] = new Mesh(); f.bm[k].name = "g19_bake"; f.bm[k].MarkDynamic();
                var g = new GameObject("g19_baked"); g.transform.SetParent(r.transform, false); g.layer = r.gameObject.layer;
                g.AddComponent<MeshFilter>().sharedMesh = f.bm[k];
                var m = g.AddComponent<MeshRenderer>(); m.sharedMaterials = r.sharedMaterials; m.shadowCastingMode = r.shadowCastingMode; m.receiveShadows = r.receiveShadows;
                m.lightProbeUsage = r.lightProbeUsage; m.reflectionProbeUsage = r.reflectionProbeUsage; m.enabled = false;
                f.mr[k] = m; f.pb[k] = new MaterialPropertyBlock();
            }
            r.BakeMesh(f.bm[k], false);
            r.GetPropertyBlock(f.pb[k]); f.mr[k].SetPropertyBlock(f.pb[k]);
            f.mr[k].sharedMaterials = r.sharedMaterials;
        }

        void Draw(Fig f, int k) { }

        void Rescan()
        {
            for (int i = _figs.Count - 1; i >= 0; i--) if (_figs[i].a == null) { foreach (var m in _figs[i].bm) if (m != null) Destroy(m); _figs.RemoveAt(i); }
            var known = new HashSet<Animator>(); foreach (var f in _figs) known.Add(f.a);
            foreach (var a in FindObjectsByType<Animator>(FindObjectsSortMode.None))
            {
                if (known.Contains(a)) continue;
                var sm = a.GetComponentsInChildren<SkinnedMeshRenderer>(); if (sm.Length == 0) continue;
                var q0 = new SkinQuality[sm.Length]; for (int k = 0; k < sm.Length; k++) q0[k] = sm[k].quality;
                _figs.Add(new Fig { a = a, sm = sm, q0 = q0, bm = new Mesh[sm.Length], mr = new MeshRenderer[sm.Length], pb = new MaterialPropertyBlock[sm.Length], acc = UnityEngine.Random.value * 0.1f });
            }
        }

        void Eval()
        {
            float tanH = Mathf.Tan(_cam.fieldOfView * 0.5f * Mathf.Deg2Rad); Vector3 cp = _cam.transform.position; GeometryUtility.CalculateFrustumPlanes(_cam, _planes); float H = Screen.height;
            foreach (var f in _figs)
            {
                if (f.a == null) continue;
                Bounds b = f.sm[0].bounds; for (int k = 1; k < f.sm.Length; k++) b.Encapsulate(f.sm[k].bounds);
                float d = Mathf.Max(0.5f, (b.center - cp).magnitude);
                float px = b.size.y * H / (2f * d * tanH);
                bool froze = _freezePx > 0f && px < _freezePx, sl = !froze && _slowPx > 0f && px < _slowPx;
                bool bk = _bakePx > 0f && px < _bakePx;
                f.inView = GeometryUtility.TestPlanesAABB(_planes, new Bounds(b.center, b.size * 2f));
                if (bk != f.baked)
                {
                    f.baked = bk;
                    if (bk) { f.a.enabled = false; f.acc = 1f; for (int k = 0; k < f.sm.Length; k++) { Bake(f, k); if (f.bm[k].vertexCount > 0 && f.sm[k] != null) { f.sm[k].enabled = false; f.mr[k].enabled = true; } } }
                    else { f.a.enabled = true; for (int k = 0; k < f.sm.Length; k++) { if (f.sm[k] != null) f.sm[k].enabled = true; if (f.mr[k] != null) f.mr[k].enabled = false; } }
                }
                bool low = _lowPx > 0f && px < _lowPx, hid = _hidePx > 0f && px < _hidePx;
                if (low != f.low) { f.low = low; for (int k = 0; k < f.sm.Length; k++) if (f.sm[k] != null) f.sm[k].quality = low ? SkinQuality.Bone1 : f.q0[k]; }
                if (hid != f.hidden) { f.hidden = hid; for (int k = 0; k < f.sm.Length; k++) if (f.sm[k] != null) f.sm[k].enabled = !hid; }
                if (f.baked) continue;
                if (froze != f.frozen || sl != f.slow)
                {
                    f.frozen = froze; f.slow = sl; f.acc = 0f;
                    f.a.enabled = !(froze || sl);   // slow ones are ticked by hand in Update
                }
            }
        }

        void Restore()
        {
            foreach (var f in _figs) { if (f.a != null) f.a.enabled = true; for (int k = 0; k < f.sm.Length; k++) if (f.sm[k] != null) { f.sm[k].quality = f.q0[k]; f.sm[k].enabled = true; if (f.mr[k] != null) f.mr[k].enabled = false; } f.low = f.hidden = f.slow = f.frozen = f.baked = false; }
        }
        void OnDestroy() { Restore(); }
    }
}
