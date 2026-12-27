using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using WorldTour.World.Graphics;

namespace WorldTour.World.Art12
{
    /// <summary>
    /// Phase 12 (TOWN12): the town preview's times of day (Town12_Preview only). Each time is a baked set: "day" is the scene's own bake, the others
    /// (sunset, night) carry their lightmaps, probe coefficients and ambient in a <see cref="Slice12NightData"/> copied out by Town12Builder. A time also
    /// picks its sky, its key light, its post profile, its reflection cubemap, the objects only it shows, and whether the night materials (lit windows,
    /// lamps, string lights) are on. Two material tiers like the slice (pretty, fast twins), following GfxQuality.
    /// SendMessage("Town12", "SetTime", "day"|"sunset"|"night"); ?wt_test&amp;wt_time=... at start. Logs WT_TOWN12 time=.. gfx=..
    /// </summary>
    public sealed class Town12Lighting : MonoBehaviour
    {
        [Serializable]
        public sealed class TimeSet
        {
            public string name;
            public Slice12NightData data;      // null: the scene's own bake
            public Material sky;
            public Light key;
            public VolumeProfile post;
            public Cubemap reflect;
            public GameObject[] only = new GameObject[0];
            public bool lit;
            public Color fog = Color.clear;
        }

        public TimeSet[] times = new TimeSet[0];
        public ReflectionProbe probe;
        public Slice12Lighting.MatSet[] materials = new Slice12Lighting.MatSet[0];
        public Volume post;
        public float shadowDistance = 60f;

        int _time;
        bool _fast, _started;
        LightmapData[] _dayMaps;
        SphericalHarmonicsL2[] _dayProbes;
        SphericalHarmonicsL2 _dayAmbient;
        Texture _dayReflect;
        readonly List<Renderer> _renderers = new List<Renderer>();
        readonly List<Material[]> _orig = new List<Material[]>();
        readonly Dictionary<Material, Slice12Lighting.MatSet> _bySource = new Dictionary<Material, Slice12Lighting.MatSet>();
        UniversalRenderPipelineAsset _urp;

        public string TimeName { get { return times.Length > 0 ? times[_time].name : "day"; } }

        void Awake() { gameObject.name = "Town12"; }

        void Start()
        {
            _dayMaps = LightmapSettings.lightmaps;
            if (LightmapSettings.lightProbes != null) _dayProbes = LightmapSettings.lightProbes.bakedProbes;
            _dayAmbient = RenderSettings.ambientProbe;
            if (probe != null) _dayReflect = probe.bakedTexture;
            foreach (var s in materials) if (s != null && s.dayPretty != null && !_bySource.ContainsKey(s.dayPretty)) _bySource.Add(s.dayPretty, s);
            foreach (Renderer r in FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (r.gameObject.scene != gameObject.scene) continue;
                Material[] m = r.sharedMaterials;
                bool any = false;
                for (int i = 0; i < m.Length; i++) if (m[i] != null && _bySource.ContainsKey(m[i])) { any = true; break; }
                if (any) { _renderers.Add(r); _orig.Add(m); }
            }
            string url = Application.absoluteURL ?? "";
            if (url.IndexOf("wt_test", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                int t = Index(Slice12Goto.Query(url, "wt_time"));
                if (t >= 0) _time = t;
            }
            _fast = GfxQuality.Fast;
            GfxQuality.Changed += OnGfx;
            _started = true;
            Apply("start");
        }

        void OnDestroy()
        {
            GfxQuality.Changed -= OnGfx;
            RestorePipeline();
        }

        int Index(string name)
        {
            if (string.IsNullOrEmpty(name)) return -1;
            for (int i = 0; i < times.Length; i++) if (string.Equals(times[i].name, name, StringComparison.OrdinalIgnoreCase)) return i;
            if (string.Equals(name, "morning", StringComparison.OrdinalIgnoreCase)) return 0;
            if (string.Equals(name, "golden", StringComparison.OrdinalIgnoreCase)) return Index("sunset");   // 12.2 (TOWN12d): the "sunset" set is the golden hour
            return -1;
        }

        void OnGfx()
        {
            if (_fast != GfxQuality.Fast) { _fast = GfxQuality.Fast; Apply("gfx"); }
            else Pipeline();
        }

        /// <summary>Test hook: SendMessage("Town12", "SetTime", "day" | "sunset" | "night").</summary>
        public void SetTime(string name)
        {
            int t = Index(name);
            if (t < 0) { Debug.Log("WT_TOWN12 unknown time " + name); return; }
            if (!_started) { _time = t; return; }
            _time = t;
            Apply("test");
        }

        /// <summary>The shadow distance for the next frames (a wide aerial view needs a longer one than a street view).</summary>
        public void SetShadowDistance(float d)
        {
            shadowDistance = d;
            Pipeline();
        }

        void Apply(string why)
        {
            if (times.Length == 0) return;
            TimeSet ts = times[_time];
            Slice12NightData d = ts.data;
            if (d != null && d.lightmaps.Length > 0)
            {
                var maps = new LightmapData[d.lightmaps.Length];
                for (int i = 0; i < maps.Length; i++) maps[i] = new LightmapData { lightmapColor = d.lightmaps[i] };
                LightmapSettings.lightmaps = maps;
            }
            else if (_dayMaps != null) LightmapSettings.lightmaps = _dayMaps;
            LightProbes lp = LightmapSettings.lightProbes;
            if (lp != null)
            {
                if (d != null && d.probeCount == lp.count && d.probes.Length == d.probeCount * 27)
                {
                    var sh = new SphericalHarmonicsL2[d.probeCount];
                    for (int i = 0; i < sh.Length; i++) sh[i] = FromFloats(d.probes, i * 27);
                    lp.bakedProbes = sh;
                }
                else if (d == null && _dayProbes != null) lp.bakedProbes = _dayProbes;
            }
            RenderSettings.ambientProbe = d != null ? FromFloats(d.ambient, 0) : _dayAmbient;
            if (ts.sky != null) RenderSettings.skybox = ts.sky;
            if (ts.fog.a > 0f) RenderSettings.fogColor = ts.fog;
            Texture reflect = ts.reflect != null ? ts.reflect : _dayReflect;
            if (probe != null) { probe.bakedTexture = reflect; probe.enabled = !_fast; }
            if (reflect != null) { RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom; RenderSettings.customReflectionTexture = reflect; }
            RenderSettings.reflectionIntensity = _fast ? 0f : 1f;

            foreach (TimeSet o in times) if (o.key != null && o.key != ts.key) o.key.gameObject.SetActive(false);
            if (ts.key != null)
            {
                ts.key.gameObject.SetActive(true);
                RenderSettings.sun = ts.key;
                ts.key.shadows = GfxQuality.SunShadows;
                // BUILD36: by day and at sunset, in Standard, a stronger sun, so the fronts, the street and people get a light and a shaded side
                if (!_keyBase.ContainsKey(ts.key)) _keyBase.Add(ts.key, ts.key.intensity);
                ts.key.intensity = _keyBase[ts.key] * (!_fast && LookTuning.All && LookTuning.Grade && ts.name != "night" ? LookTuning.SunBoost : 1f);
                if (ts.name == "day")   // BUILD37: a warm white sun by day (the baked one was orange), in Lite too
                {
                    ts.key.color = new Color(LookTuning.SunR, LookTuning.SunG, LookTuning.SunB);
                    ts.key.intensity *= LookTuning.DaySunScale;
                }
            }
            foreach (TimeSet o in times) foreach (GameObject g in o.only) if (g != null) g.SetActive(false);
            foreach (GameObject g in ts.only) if (g != null) g.SetActive(true);
            if (post != null && ts.post != null) post.sharedProfile = ts.post;

            int swaps = 0;
            for (int k = 0; k < _renderers.Count; k++)
            {
                Renderer r = _renderers[k];
                if (r == null) continue;
                var m = (Material[])_orig[k].Clone();
                for (int i = 0; i < m.Length; i++)
                    if (m[i] != null && _bySource.TryGetValue(m[i], out Slice12Lighting.MatSet s)) { m[i] = s.Pick(ts.lit, _fast); swaps++; }
                r.sharedMaterials = m;
            }
            Pipeline();
            LightProbes lp2 = LightmapSettings.lightProbes;
            Debug.Log("WT_TOWN12 time=" + ts.name + " gfx=" + (_fast ? "fast" : "pretty") + " why=" + why + " lightmaps=" + LightmapSettings.lightmaps.Length
                + " probes=" + (lp2 != null ? lp2.count : 0) + " sky=" + (RenderSettings.skybox != null ? RenderSettings.skybox.name : "none") + " swaps=" + swaps);
        }

        readonly System.Collections.Generic.Dictionary<Light, float> _keyBase = new System.Collections.Generic.Dictionary<Light, float>();

        void Pipeline()
        {
            if (Application.isEditor) return;    // in the Editor the asset on disk would be rewritten
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urp == null) return;
            _urp = urp;
            if (_fast) return;                   // GfxQuality's fast values stand
            urp.mainLightShadowmapResolution = 2048;
            urp.shadowCascadeCount = 2;
            urp.shadowDistance = shadowDistance;
        }

        void RestorePipeline()
        {
            if (_urp == null) return;
            _urp.mainLightShadowmapResolution = GfxQuality.ShadowMap;
            _urp.shadowCascadeCount = GfxQuality.Fast ? 1 : 2;
            _urp.shadowDistance = GfxQuality.ShadowDistance;
            _urp = null;
        }

        static SphericalHarmonicsL2 FromFloats(float[] f, int at)
        {
            var sh = new SphericalHarmonicsL2();
            if (f == null || f.Length < at + 27) return sh;
            for (int c = 0; c < 3; c++) for (int k = 0; k < 9; k++) sh[c, k] = f[at + c * 9 + k];
            return sh;
        }
    }
}
