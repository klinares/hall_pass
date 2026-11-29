using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using WorldTour.Game.Prefs;

namespace WorldTour.World.Graphics
{
    /// <summary>
    /// Phase 11A: the two graphics levels. Pretty is the full look; Fast turns off ambient occlusion, makes bloom cheaper (quarter size,
    /// fewer passes), shrinks the sun's shadows (512 map, one cascade, 22 m, hard edges) and MSAA, and halves the particles. Sway stays
    /// (it costs a few vertex instructions).
    ///
    /// The choice is <see cref="GraphicsPrefs.Choice"/> (auto, pretty, fast; the settings card). Auto starts Pretty every session and
    /// measures: 1 s after the first place has loaded it collects 3 s of frame times; a median over 20 ms (under 50 fps) switches to Fast
    /// for the rest of the session. It never switches back by itself (no flicker between levels). Test hook (only with ?wt_test):
    /// ?wt_gfx=pretty|fast forces a level and skips the measurement. Logs "WT_GFX_QUALITY level=.. mode=.. median_ms=..".
    ///
    /// The pipeline asset is only changed in a player: in the Editor the asset on disk would be rewritten, so there only the
    /// volume, the sun and the particles follow the level.
    /// </summary>
    public static class GfxQuality
    {
        public const string Log = "WT_GFX_QUALITY";
        public const float SlowMedianMs = 20f;
        public const float WarmupSeconds = 1f, SampleSeconds = 3f;

        static bool s_Fast, s_Inited, s_Measured, s_Forced;
        static Volume s_Volume;
        static VolumeProfile s_Profile;
        static readonly List<float> s_Samples = new List<float>(256);
        static float s_SampleFrom = -1f;

        /// <summary>The level in effect: true = fast.</summary>
        public static bool Fast { get { return s_Fast; } }

        /// <summary>Particle counts are multiplied by this (1 pretty, 0.5 fast).</summary>
        public static float ParticleScale { get { return s_Fast ? 0.5f : 1f; } }

        /// <summary>Raised after the level changes (particles, the sun, the settings card follow).</summary>
        public static event Action Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            s_Fast = false; s_Inited = false; s_Measured = false; s_Forced = false; s_Volume = null; s_Profile = null;
            s_Samples.Clear(); s_SampleFrom = -1f; Changed = null;
        }

        /// <summary>Called once at start (GfxRunner): reads the choice and the test hook, applies the level.</summary>
        public static void Init(string forced)
        {
            if (s_Inited) return;
            s_Inited = true;
            GraphicsPrefs.Changed += OnPrefsChanged;
            if (forced == "fast" || forced == "pretty") { s_Forced = true; s_Measured = true; s_Fast = forced == "fast"; }
            else
            {
                GraphicsMode m = GraphicsPrefs.Choice;
                s_Fast = m == GraphicsMode.Fast;
                s_Measured = m != GraphicsMode.Auto;
            }
            Apply("start");
        }

        static void OnPrefsChanged()
        {
            if (s_Forced) return;
            GraphicsMode m = GraphicsPrefs.Choice;
            bool fast = m == GraphicsMode.Fast;
            if (m == GraphicsMode.Auto) { fast = s_Fast; }      // back to auto keeps what is in effect; a new measurement waits for the next session
            if (fast != s_Fast) { s_Fast = fast; Apply("choice"); }
        }

        /// <summary>A place finished loading: (re)start the auto measurement if it has not run yet.</summary>
        public static void OnPlaceLoaded()
        {
            if (!s_Measured && s_SampleFrom < 0f) { s_SampleFrom = Time.unscaledTime + WarmupSeconds; s_Samples.Clear(); }
            ApplySun();
        }

        /// <summary>Called every frame by GfxRunner while the auto measurement runs (stops itself after it).</summary>
        public static void Tick()
        {
            if (s_Measured || s_SampleFrom < 0f) return;
            float now = Time.unscaledTime;
            if (now < s_SampleFrom) return;
            if (!Application.isFocused) { s_SampleFrom = now + WarmupSeconds; s_Samples.Clear(); return; }   // a hidden tab's frames say nothing
            s_Samples.Add(Time.unscaledDeltaTime * 1000f);
            if (now < s_SampleFrom + SampleSeconds) return;
            s_Measured = true;
            s_Samples.Sort();
            float median = s_Samples.Count > 0 ? s_Samples[s_Samples.Count / 2] : 0f;
            bool fast = median > SlowMedianMs;
            Debug.Log(Log + " measured median_ms=" + median.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " frames=" + s_Samples.Count + " -> " + (fast ? "fast" : "pretty"));
            if (GraphicsPrefs.Choice == GraphicsMode.Auto && fast != s_Fast) { s_Fast = fast; Apply("auto"); }
        }

        /// <summary>True while the auto measurement still needs frames (GfxRunner keeps ticking).</summary>
        public static bool Measuring { get { return !s_Measured; } }

        static void Apply(string why)
        {
            Shader.SetGlobalFloat("_WT_Sway", 1f);
            ApplyPipeline();
            ApplyVolume();
            ApplySun();
            GraphicsPrefs.Report(s_Fast);
            Debug.Log(Log + " level=" + (s_Fast ? "fast" : "pretty") + " mode=" + (s_Forced ? "test" : GraphicsPrefs.ToText(GraphicsPrefs.Choice)) + " why=" + why);
            Changed?.Invoke();
        }

        static void ApplyPipeline()
        {
            if (Application.isEditor) return;
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urp == null) return;
            urp.shadowDistance = s_Fast ? 22f : 35f;
            urp.mainLightShadowmapResolution = s_Fast ? 512 : 1024;
            urp.shadowCascadeCount = s_Fast ? 1 : 2;
            urp.msaaSampleCount = s_Fast ? 1 : 2;
            foreach (ScriptableRendererData data in urp.rendererDataList)
            {
                if (data == null) continue;
                foreach (ScriptableRendererFeature f in data.rendererFeatures)
                    if (f is ScreenSpaceAmbientOcclusion) f.SetActive(!s_Fast);
            }
        }

        /// <summary>A global volume above every place's own: in Fast it makes bloom cheaper; in Pretty it overrides nothing.</summary>
        static void ApplyVolume()
        {
            if (s_Volume == null)
            {
                var g = new GameObject("GfxQualityVolume");
                UnityEngine.Object.DontDestroyOnLoad(g);
                s_Volume = g.AddComponent<Volume>();
                s_Volume.isGlobal = true;
                s_Volume.priority = 50f;
                s_Profile = ScriptableObject.CreateInstance<VolumeProfile>();
                s_Profile.name = "GfxQualityProfile";
                var b = s_Profile.Add<Bloom>();
                b.downscale.Override(BloomDownscaleMode.Quarter);
                b.maxIterations.Override(3);
                b.highQualityFiltering.Override(false);
                s_Volume.sharedProfile = s_Profile;
            }
            s_Volume.weight = s_Fast ? 1f : 0f;
            s_Volume.enabled = s_Fast;
        }

        /// <summary>The scene's sun: soft shadows in Pretty, hard in Fast.</summary>
        static void ApplySun()
        {
            Light sun = RenderSettings.sun;
            if (sun == null || sun.shadows == LightShadows.None) return;
            sun.shadows = s_Fast ? LightShadows.Hard : LightShadows.Soft;
        }
    }
}
