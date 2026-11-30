using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using WorldTour.World.Graphics;

namespace WorldTour.World.Art12
{
    /// <summary>
    /// Phase 12.0 (ENV12): runs the look slice (Place_Coffee12 only). Two lighting sets in one scene (morning = the scene's own bake, night =
    /// <see cref="Slice12NightData"/>), and two material tiers (pretty = PBR with normal maps and reflections, fast = albedo + lightmap twins).
    /// Night comes from ?wt_test&amp;wt_time=night or SendMessage("Slice12", "SetTime", "night"|"morning"). The tier follows GfxQuality.
    /// While the slice is loaded and the level is pretty, the sun's shadow map is 2048 (the build's cap), 2 cascades, 30 m; given back on unload.
    /// Logs WT_SLICE12 time=.. gfx=.. lightmaps=.. probes=.. swaps=..
    /// </summary>
    public sealed class Slice12Lighting : MonoBehaviour
    {
        [Serializable]
        public sealed class MatSet
        {
            public Material dayPretty, nightPretty, dayFast, nightFast;
            public Material Pick(bool night, bool fast)
            {
                Material m = night ? (fast ? nightFast : nightPretty) : (fast ? dayFast : dayPretty);
                if (m == null) m = night ? nightPretty : dayPretty;
                return m != null ? m : dayPretty;
            }
        }

        public Slice12NightData night;
        public Material skyMorning, skyNight;
        public Cubemap reflectNight;
        public ReflectionProbe probe;
        public Light sun, moon;
        public GameObject[] onlyMorning = new GameObject[0], onlyNight = new GameObject[0];
        public Volume post;
        public VolumeProfile postMorning, postNight;
        public MatSet[] materials = new MatSet[0];
        public float shadowDistance = 30f;

        bool _night, _fast, _started;
        LightmapData[] _dayMaps;
        SphericalHarmonicsL2[] _dayProbes;
        SphericalHarmonicsL2 _dayAmbient;
        Texture _dayReflect;
        readonly List<Renderer> _renderers = new List<Renderer>();
        readonly List<Material[]> _orig = new List<Material[]>();
        readonly Dictionary<Material, MatSet> _bySource = new Dictionary<Material, MatSet>();
        // the pipeline values this scene changes, given back in OnDestroy
        UniversalRenderPipelineAsset _urp;

        public bool Night { get { return _night; } }

        void Awake() { gameObject.name = "Slice12"; }

        void Start()
        {
            _dayMaps = LightmapSettings.lightmaps;
            if (LightmapSettings.lightProbes != null) _dayProbes = LightmapSettings.lightProbes.bakedProbes;
            _dayAmbient = RenderSettings.ambientProbe;
            if (probe != null) _dayReflect = probe.bakedTexture;
            foreach (MatSet s in materials) if (s != null && s.dayPretty != null && !_bySource.ContainsKey(s.dayPretty)) _bySource.Add(s.dayPretty, s);
            foreach (Renderer r in FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (r.gameObject.scene != gameObject.scene) continue;
                Material[] m = r.sharedMaterials;
                bool any = false;
                for (int i = 0; i < m.Length; i++) if (m[i] != null && _bySource.ContainsKey(m[i])) { any = true; break; }
                if (any) { _renderers.Add(r); _orig.Add(m); }
            }
            string url = Application.absoluteURL ?? "";
            bool test = url.IndexOf("wt_test", StringComparison.OrdinalIgnoreCase) >= 0;
            _night = _night || (test && string.Equals(Slice12Goto.Query(url, "wt_time"), "night", StringComparison.OrdinalIgnoreCase));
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

        void OnGfx()
        {
            if (_fast != GfxQuality.Fast) { _fast = GfxQuality.Fast; Apply("gfx"); }
            else Pipeline();
        }

        /// <summary>Test hook: SendMessage("Slice12", "SetTime", "night" | "morning").</summary>
        public void SetTime(string part)
        {
            bool n = string.Equals(part, "night", StringComparison.OrdinalIgnoreCase);
            if (!_started) { _night = n; return; }
            if (n != _night) { _night = n; Apply("test"); }
            else Debug.Log(Line("same"));
        }

        void Apply(string why)
        {
            // lightmaps, probes, ambient, reflections, sky
            if (_night && night != null && night.lightmaps.Length > 0)
            {
                var maps = new LightmapData[night.lightmaps.Length];
                for (int i = 0; i < maps.Length; i++) maps[i] = new LightmapData { lightmapColor = night.lightmaps[i] };
                LightmapSettings.lightmaps = maps;
            }
            else if (_dayMaps != null) LightmapSettings.lightmaps = _dayMaps;
            LightProbes lp = LightmapSettings.lightProbes;
            if (lp != null)
            {
                if (_night && night != null && night.probeCount == lp.count && night.probes.Length == night.probeCount * 27)
                {
                    var sh = new SphericalHarmonicsL2[night.probeCount];
                    for (int i = 0; i < sh.Length; i++) sh[i] = FromFloats(night.probes, i * 27);
                    lp.bakedProbes = sh;
                }
                else if (!_night && _dayProbes != null) lp.bakedProbes = _dayProbes;
            }
            RenderSettings.ambientProbe = _night && night != null ? FromFloats(night.ambient, 0) : _dayAmbient;
            Material sky = _night ? skyNight : skyMorning;
            if (sky != null) RenderSettings.skybox = sky;
            Texture reflect = _night && reflectNight != null ? reflectNight : _dayReflect;
            if (probe != null)
            {
                probe.bakedTexture = reflect;
                probe.enabled = !_fast;
            }
            if (reflect != null) { RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom; RenderSettings.customReflectionTexture = reflect; }
            RenderSettings.reflectionIntensity = _fast ? 0f : 1f;

            if (sun != null) sun.gameObject.SetActive(!_night);
            if (moon != null) moon.gameObject.SetActive(_night);
            Light key = _night ? moon : sun;
            if (key != null) { RenderSettings.sun = key; key.shadows = _fast ? LightShadows.Hard : LightShadows.Soft; }
            foreach (GameObject g in onlyMorning) if (g != null) g.SetActive(!_night);
            foreach (GameObject g in onlyNight) if (g != null) g.SetActive(_night);
            if (post != null) post.sharedProfile = _night && postNight != null ? postNight : postMorning;

            // materials: every slot that holds a known morning-pretty material takes its twin for this time and tier
            int swaps = 0;
            for (int k = 0; k < _renderers.Count; k++)
            {
                Renderer r = _renderers[k];
                if (r == null) continue;
                var m = (Material[])_orig[k].Clone();
                for (int i = 0; i < m.Length; i++)
                    if (m[i] != null && _bySource.TryGetValue(m[i], out MatSet s)) { m[i] = s.Pick(_night, _fast); swaps++; }
                r.sharedMaterials = m;
            }
            Pipeline();
            Debug.Log(Line(why) + " swaps=" + swaps);
        }

        string Line(string why)
        {
            LightProbes lp = LightmapSettings.lightProbes;
            return "WT_SLICE12 time=" + (_night ? "night" : "morning") + " gfx=" + (_fast ? "fast" : "pretty") + " why=" + why
                + " lightmaps=" + LightmapSettings.lightmaps.Length + " probes=" + (lp != null ? lp.count : 0)
                + " reflect=" + (probe != null && probe.enabled && probe.bakedTexture != null ? probe.bakedTexture.name : "off")
                + " sky=" + (RenderSettings.skybox != null ? RenderSettings.skybox.name : "none");
        }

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
            // GfxQuality owns these values: give back the ones for the level in effect (GfxQuality.ApplyPipeline)
            _urp.mainLightShadowmapResolution = GfxQuality.Fast ? 512 : 1024;
            _urp.shadowCascadeCount = GfxQuality.Fast ? 1 : 2;
            _urp.shadowDistance = GfxQuality.Fast ? 22f : 35f;
            _urp = null;
        }

        static SphericalHarmonicsL2 FromFloats(float[] f, int at)
        {
            var sh = new SphericalHarmonicsL2();
            if (f == null || f.Length < at + 27) return sh;
            for (int c = 0; c < 3; c++) for (int k = 0; k < 9; k++) sh[c, k] = f[at + c * 9 + k];
            return sh;
        }

        public static void ToFloats(SphericalHarmonicsL2 sh, float[] f, int at)
        {
            for (int c = 0; c < 3; c++) for (int k = 0; k < 9; k++) f[at + c * 9 + k] = sh[c, k];
        }
    }
}
