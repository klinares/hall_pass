using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using WorldTour.World.Graphics;

namespace WorldTour.World.Art12
{
    /// <summary>
    /// Phase 12.3 (V12C): runs a new-look venue scene (Place_Festival12, Place_Arena12). The light is one baked set (lightmaps, probes and the reflection probe are the
    /// scene's own), so all this does is the quality tier: pretty = PBR materials with normal maps and reflections, fast = their albedo + lightmap twins, no
    /// reflections, hard shadows (GfxQuality). While the venue is loaded and the level is pretty, the sun's shadow map is 2048, 2 cascades (the build's cap) over
    /// <see cref="shadowDistance"/>; GfxQuality's values are given back when it unloads. Logs WT_VENUE12 gfx=.. swaps=..
    /// </summary>
    public sealed class Venue12Lighting : MonoBehaviour
    {
        public Slice12Lighting.MatSet[] materials = new Slice12Lighting.MatSet[0];
        public ReflectionProbe probe;
        public Light sun;
        public float shadowDistance = 38f;

        bool _fast, _started;
        readonly List<Renderer> _renderers = new List<Renderer>();
        readonly List<Material[]> _orig = new List<Material[]>();
        readonly Dictionary<Material, Slice12Lighting.MatSet> _bySource = new Dictionary<Material, Slice12Lighting.MatSet>();
        UniversalRenderPipelineAsset _urp;

        void Start()
        {
            foreach (Slice12Lighting.MatSet s in materials) if (s != null && s.dayPretty != null && !_bySource.ContainsKey(s.dayPretty)) _bySource.Add(s.dayPretty, s);
            foreach (Renderer r in FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (r.gameObject.scene != gameObject.scene) continue;
                Material[] m = r.sharedMaterials;
                bool any = false;
                for (int i = 0; i < m.Length; i++) if (m[i] != null && _bySource.ContainsKey(m[i])) { any = true; break; }
                if (any) { _renderers.Add(r); _orig.Add(m); }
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

        void OnGfx()
        {
            if (!_started) return;
            if (_fast != GfxQuality.Fast) { _fast = GfxQuality.Fast; Apply("gfx"); }
            else Pipeline();
        }

        void Apply(string why)
        {
            if (probe != null) probe.enabled = !_fast;
            RenderSettings.reflectionIntensity = _fast ? 0f : 1f;
            if (sun != null) sun.shadows = _fast ? LightShadows.Hard : LightShadows.Soft;
            int swaps = 0;
            for (int k = 0; k < _renderers.Count; k++)
            {
                Renderer r = _renderers[k];
                if (r == null) continue;
                var m = (Material[])_orig[k].Clone();
                for (int i = 0; i < m.Length; i++)
                    if (m[i] != null && _bySource.TryGetValue(m[i], out Slice12Lighting.MatSet s)) { m[i] = s.Pick(false, _fast); swaps++; }
                r.sharedMaterials = m;
            }
            Pipeline();
            Debug.Log("WT_VENUE12 scene=" + gameObject.scene.name + " gfx=" + (_fast ? "fast" : "pretty") + " why=" + why + " swaps=" + swaps
                + " lightmaps=" + LightmapSettings.lightmaps.Length);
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
            _urp.mainLightShadowmapResolution = GfxQuality.Fast ? 512 : 1024;
            _urp.shadowCascadeCount = GfxQuality.Fast ? 1 : 2;
            _urp.shadowDistance = GfxQuality.Fast ? 22f : 35f;
            _urp = null;
        }
    }
}
