using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using WorldTour.World.Graphics;

namespace WorldTour.World.Art12
{
    /// <summary>
    /// Phase 12.3 (V12B): runs the rooftop, the club and the theater in the new look (Place_Rooftop12, Place_Club12, Place_Theater12). Each has ONE time of day (its own baked set:
    /// lightmaps, probes, reflection probe), so this does only what the tiers need: pretty keeps the PBR materials and the reflection probe; fast swaps every registered material
    /// for its twin (albedo + lightmap, no normal map, no environment reflections, no specular highlights), turns the probe off and hard-edges the sun's shadow. While the scene
    /// is loaded and the level is pretty, the sun's shadow map is 2048 (the build's cap), 2 cascades, 30 m; GfxQuality's values are given back on unload.
    /// Logs WT_V12B scene=.. gfx=.. swaps=.. lightmaps=.. probes=..
    /// </summary>
    public sealed class V12bLighting : MonoBehaviour
    {
        public Slice12Lighting.MatSet[] materials = new Slice12Lighting.MatSet[0];
        public ReflectionProbe probe;
        public Light sun;
        public float shadowDistance = 30f;

        bool _fast, _started;
        readonly List<Renderer> _renderers = new List<Renderer>();
        readonly List<Material[]> _orig = new List<Material[]>();
        readonly Dictionary<Material, Slice12Lighting.MatSet> _bySource = new Dictionary<Material, Slice12Lighting.MatSet>();
        UniversalRenderPipelineAsset _urp;
        Texture _reflect;

        void Awake() { gameObject.name = "Venue12"; }

        void Start()
        {
            foreach (var s in materials) if (s != null && s.dayPretty != null && !_bySource.ContainsKey(s.dayPretty)) _bySource.Add(s.dayPretty, s);
            foreach (Renderer r in FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (r.gameObject.scene != gameObject.scene) continue;
                Material[] m = r.sharedMaterials;
                bool any = false;
                for (int i = 0; i < m.Length; i++) if (m[i] != null && _bySource.ContainsKey(m[i])) { any = true; break; }
                if (any) { _renderers.Add(r); _orig.Add(m); }
            }
            if (probe != null) _reflect = probe.bakedTexture;
            _fast = GfxQuality.Fast;
            GfxQuality.Changed += OnGfx;
            _started = true;
            Apply("start");
        }

        void OnDestroy()
        {
            GfxQuality.Changed -= OnGfx;
            if (_urp != null)
            {
                _urp.mainLightShadowmapResolution = GfxQuality.Fast ? 512 : 1024;
                _urp.shadowCascadeCount = GfxQuality.Fast ? 1 : 2;
                _urp.shadowDistance = GfxQuality.Fast ? 22f : 35f;
                _urp = null;
            }
        }

        void OnGfx()
        {
            if (_fast != GfxQuality.Fast) { _fast = GfxQuality.Fast; Apply("gfx"); }
            else Pipeline();
        }

        void Apply(string why)
        {
            if (probe != null) probe.enabled = !_fast;
            if (_reflect != null) { RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom; RenderSettings.customReflectionTexture = _reflect; }
            RenderSettings.reflectionIntensity = _fast ? 0f : 1f;
            if (sun != null) sun.shadows = _fast ? LightShadows.Hard : LightShadows.Soft;
            int swaps = 0;
            for (int k = 0; k < _renderers.Count; k++)
            {
                Renderer r = _renderers[k];
                if (r == null) continue;
                var m = (Material[])_orig[k].Clone();
                for (int i = 0; i < m.Length; i++)
                    if (m[i] != null && _bySource.TryGetValue(m[i], out var s)) { m[i] = s.Pick(false, _fast); swaps++; }
                r.sharedMaterials = m;
            }
            Pipeline();
            LightProbes lp = LightmapSettings.lightProbes;
            Debug.Log("WT_V12B scene=" + gameObject.scene.name + " gfx=" + (_fast ? "fast" : "pretty") + " why=" + why + " swaps=" + swaps + " lightmaps=" + LightmapSettings.lightmaps.Length
                + " probes=" + (lp != null ? lp.count : 0) + " reflect=" + (probe != null && probe.enabled && probe.bakedTexture != null ? probe.bakedTexture.name : "off"));
        }

        void Pipeline()
        {
            if (Application.isEditor) return;
            var urp = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urp == null) return;
            _urp = urp;
            if (_fast) return;
            urp.mainLightShadowmapResolution = 2048;
            urp.shadowCascadeCount = 2;
            urp.shadowDistance = shadowDistance;
        }
    }
}
