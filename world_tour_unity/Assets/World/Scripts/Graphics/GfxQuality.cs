using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using WorldTour.Game.Prefs;
using WorldTour.World;

namespace WorldTour.World.Graphics
{
    /// <summary>
    /// Stage 18 (LITECORE): a third level, Lite, for computers with no graphics card (see GfxLite for the parts that touch the scene). Fast stays as it was.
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
    public enum GfxLevel { Pretty = 0, Fast = 1, Lite = 2 }

    public static class GfxQuality
    {
        public const string Log = "WT_GFX_QUALITY";
        public const float SlowMedianMs = 20f;
        public const float WarmupSeconds = 1f, SampleSeconds = 3f;

        public const float LiteMedianInFastMs = 33f, LiteMedianFromPrettyMs = 40f;
        public const float LiteRenderScale = 0.7f, LiteParticleScale = 0.25f, LiteCrowdScale = 0.5f;

        static GfxLevel s_Level;
        static bool s_Inited, s_Measured, s_Forced;
        static int s_Stage;                 // auto measurement: 0 = measuring in Pretty, 1 = measuring again in Fast
        static string s_LiteWhy = "";
        static Volume s_Volume, s_LiteVolume;
        static VolumeProfile s_Profile, s_LiteProfile;
        static readonly List<float> s_Samples = new List<float>(256);
        static float s_SampleFrom = -1f;
        static float s_BaseScale = -1f;
        static Light s_SunSeen;
        static bool s_SunOn;
        static UpscalingFilterSelection s_BaseFilter;

        /// <summary>The level in effect.</summary>
        public static GfxLevel Level { get { return s_Level; } }

        /// <summary>True in Fast and in Lite (everything that was "reduced" before stays reduced in Lite).</summary>
        public static bool Fast { get { return s_Level != GfxLevel.Pretty; } }

        /// <summary>Stage 18: true in the Lite level only.</summary>
        public static bool Lite { get { return s_Level == GfxLevel.Lite; } }

        /// <summary>Particle counts are multiplied by this (1 pretty, 0.5 fast, 0.25 lite).</summary>
        public static float ParticleScale { get { return s_Level == GfxLevel.Lite ? LiteParticleScale : (s_Level == GfxLevel.Fast ? 0.5f : 1f); } }

        /// <summary>Stage 18: the one hook the crowd and the town read (1, or 0.5 in Lite): far crowd figures and ambient walkers are halved.</summary>
        public static float CrowdScale { get { return LiteLevel.CrowdScale; } }

        /// <summary>The main light's shadow mode for the level: soft, hard, none (Lite: blob shadows only).</summary>
        public static LightShadows SunShadows { get { return s_Level == GfxLevel.Lite ? LightShadows.None : (s_Level == GfxLevel.Fast ? LightShadows.Hard : LightShadows.Soft); } }

        /// <summary>The sun's shadow distance for the level (0 in Lite).</summary>
        public static float ShadowDistance { get { return s_Level == GfxLevel.Lite ? 0f : (s_Level == GfxLevel.Fast ? 22f : 35f); } }

        /// <summary>The main light's shadow map size for the level.</summary>
        public static int ShadowMap { get { return s_Level == GfxLevel.Pretty ? 1024 : 512; } }

        /// <summary>Raised after the level changes (particles, the sun, the settings card follow).</summary>
        public static event Action Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            s_Level = GfxLevel.Pretty; s_Inited = false; s_Measured = false; s_Forced = false; s_Stage = 0; s_LiteWhy = "";
            s_Volume = null; s_Profile = null; s_LiteVolume = null; s_LiteProfile = null; s_BaseScale = -1f; s_SunSeen = null; s_SunOn = false;
            s_Samples.Clear(); s_SampleFrom = -1f; Changed = null;
        }

        /// <summary>The level a saved choice means (Auto starts as Pretty and measures).</summary>
        public static GfxLevel LevelOf(GraphicsMode m)
        {
            return m == GraphicsMode.Lite ? GfxLevel.Lite : (m == GraphicsMode.Fast ? GfxLevel.Fast : GfxLevel.Pretty);
        }

        /// <summary>Plain rule for the auto measurement: the level a median frame time (ms) leads to, measured while in <paramref name="from"/>.</summary>
        public static GfxLevel AutoLevel(GfxLevel from, float medianMs)
        {
            if (from == GfxLevel.Pretty)
            {
                if (medianMs > LiteMedianFromPrettyMs) return GfxLevel.Lite;
                return medianMs > SlowMedianMs ? GfxLevel.Fast : GfxLevel.Pretty;
            }
            if (from == GfxLevel.Fast) return medianMs > LiteMedianInFastMs ? GfxLevel.Lite : GfxLevel.Fast;
            return GfxLevel.Lite;
        }

        /// <summary>True for a renderer string that names a software or old low-end integrated renderer (SwiftShader, llvmpipe, Microsoft Basic Render, Intel HD Graphics older than the 5xx series).</summary>
        public static bool IsLowEndRenderer(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            string n = name.ToLowerInvariant();
            if (n.Contains("swiftshader") || n.Contains("llvmpipe") || n.Contains("softpipe") || n.Contains("microsoft basic render") || n.Contains("software rasterizer")) return true;
            int at = n.IndexOf("intel(r) hd graphics", StringComparison.Ordinal);
            if (at < 0) return false;
            int i = at + "intel(r) hd graphics".Length;
            while (i < n.Length && n[i] == ' ') i++;
            int v = 0, digits = 0;
            while (i < n.Length && n[i] >= '0' && n[i] <= '9' && digits < 5) { v = v * 10 + (n[i] - '0'); i++; digits++; }
            if (digits == 0) return true;                       // plain "Intel(R) HD Graphics": the oldest generations
            return v < 510 || (v >= 2000 && v <= 5000);         // 405 and 500 (Braswell, Apollo Lake); 2000..5000 (Sandy Bridge to Haswell); 510 and up (Skylake) are fine
        }

        /// <summary>Called once at start (GfxRunner): reads the choice and the test hook, applies the level.</summary>
        public static void Init(string forced)
        {
            if (s_Inited) return;
            s_Inited = true;
            GraphicsPrefs.Changed += OnPrefsChanged;
            string why = "start";
            bool ipad = IpadProfile.On && string.IsNullOrEmpty(forced);   // Stage 21: iPad starts in Lite, the same switch ?wt_gfx=lite uses
            if (ipad) forced = "lite";
            if (forced == "fast" || forced == "pretty" || forced == "lite")
            {
                s_Forced = true; s_Measured = true;
                s_Level = forced == "lite" ? GfxLevel.Lite : (forced == "fast" ? GfxLevel.Fast : GfxLevel.Pretty);
                if (s_Level == GfxLevel.Lite) s_LiteWhy = ipad ? "ipad" : "forced";
            }
            else
            {
                GraphicsMode m = GraphicsPrefs.Choice;
                s_Level = LevelOf(m);
                s_Measured = m != GraphicsMode.Auto;
                if (m == GraphicsMode.Lite) s_LiteWhy = "choice";
                if (m == GraphicsMode.Auto)
                {
                    string r = RendererName();
                    if (IsLowEndRenderer(r)) { s_Level = GfxLevel.Lite; s_Measured = true; s_LiteWhy = "renderer=" + r; why = "renderer"; }
                    else if (RememberedLite) { s_Level = GfxLevel.Lite; s_Measured = true; s_LiteWhy = "remembered"; why = "remembered"; }
                }
            }
            Apply(why);
        }

        static string RendererName()
        {
            try { return SystemInfo.graphicsDeviceName ?? ""; } catch (Exception) { return ""; }
        }

        static void OnPrefsChanged()
        {
            if (s_Forced) return;
            GraphicsMode m = GraphicsPrefs.Choice;
            GfxLevel level = m == GraphicsMode.Auto ? s_Level : LevelOf(m);    // back to auto keeps what is in effect; a new measurement waits for the next session
            if (m == GraphicsMode.Pretty || m == GraphicsMode.Fast) RememberedLite = false;   // she chose a richer level herself: the next auto session measures again
            if (level != s_Level) { s_Level = level; s_LiteWhy = level == GfxLevel.Lite ? "choice" : ""; Apply("choice"); }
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
            s_Samples.Sort();
            float median = s_Samples.Count > 0 ? s_Samples[s_Samples.Count / 2] : 0f;
            GfxLevel from = s_Level;
            GfxLevel to = AutoLevel(from, median);
            string ms = median.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);
            Debug.Log(Log + " measured median_ms=" + ms + " frames=" + s_Samples.Count + " from=" + LevelText(from) + " -> " + LevelText(to));
            if (GraphicsPrefs.Choice != GraphicsMode.Auto) { s_Measured = true; return; }
            if (to != from)
            {
                s_Level = to;
                if (to == GfxLevel.Lite) { s_LiteWhy = "median_ms=" + ms + " from=" + LevelText(from); RememberedLite = true; }
                Apply("auto");
            }
            // Pretty went to Fast: measure once more in Fast, because 20 to 33 ms is fine for Fast but more means Lite
            if (from == GfxLevel.Pretty && to == GfxLevel.Fast) { s_Stage = 1; s_Samples.Clear(); s_SampleFrom = now + WarmupSeconds; return; }
            s_Measured = true;
        }

        /// <summary>True while the auto measurement still needs frames (GfxRunner keeps ticking).</summary>
        public static bool Measuring { get { return !s_Measured; } }

        public static string LevelText(GfxLevel l) { return l == GfxLevel.Lite ? "lite" : (l == GfxLevel.Fast ? "fast" : "pretty"); }

        static void Apply(string why)
        {
            if (Application.isPlaying) WorldTour.Game.Ui.Ui36.NoShadow = s_Level == GfxLevel.Lite;   // BUILD37: from the first card (Lite draws no soft shadows)
            Shader.SetGlobalFloat("_WT_Sway", 1f);
            Shader.SetGlobalFloat("_WT_Lite", s_Level == GfxLevel.Lite ? 1f : 0f);
            QualitySettings.globalTextureMipmapLimit = IpadProfile.On ? IpadProfile.TextureLimit : (s_Level == GfxLevel.Lite ? 1 : 0);   // Stage 21: the iPad profile caps textures one step lower than Lite
            ApplyPipeline();
            ApplyVolume();
            ApplySun();
            GraphicsPrefs.Report((int)s_Level);
            Debug.Log(Log + " level=" + LevelText(s_Level) + " mode=" + (s_Forced ? "test" : GraphicsPrefs.ToText(GraphicsPrefs.Choice)) + " why=" + why
                + (s_Level == GfxLevel.Lite && s_LiteWhy.Length > 0 ? " lite_why=" + s_LiteWhy : ""));
            Changed?.Invoke();
            ApplySun();       // the places' own lighting scripts follow Changed too; the level's sun setting is the last word
            LiteLevel.On = s_Level == GfxLevel.Lite;
            GfxLite.Apply(s_Level == GfxLevel.Lite);
        }

        // ---------- 18 (adviser, from LITELOOK): Lite cost is pixel bound, so its render scale is capped by pixel count; an auto Lite result is remembered ----------

        public const float LitePixels = 500000f, LiteMinScale = 0.45f;
        const string RememberKey = "wt.graphics.autolite";
        static Vector2Int s_ScaledFor;

        /// <summary>Lite's render scale for a canvas of w x h: at most 0.7, and no more than about half a million rendered pixels (0.7 at 1280x720, about 0.49 at 1920x1080), never under 0.45.</summary>
        public static float LiteScaleFor(int w, int h)
        {
            if (w <= 0 || h <= 0) return LiteRenderScale;
            return Mathf.Clamp(Mathf.Sqrt(LitePixels / ((float)w * h)), LiteMinScale, LiteRenderScale);
        }

        /// <summary>Set when an auto measurement ended in Lite, so the next session starts in Lite instead of spending about 6 s in Pretty and Fast first. Cleared when she picks pretty or fast.</summary>
        static bool RememberedLite
        {
            get { try { return PlayerPrefs.GetInt(RememberKey, 0) == 1; } catch (Exception) { return false; } }
            set { try { PlayerPrefs.SetInt(RememberKey, value ? 1 : 0); PlayerPrefs.Save(); } catch (Exception) { } }
        }

        /// <summary>Called every frame by GfxRunner: the canvas changed size while in Lite, so the scale follows.</summary>
        public static void CheckScreen()
        {
            if (s_Level != GfxLevel.Lite || (Screen.width == s_ScaledFor.x && Screen.height == s_ScaledFor.y)) return;
            ApplyPipeline();
        }

        static void ApplyPipeline()
        {
            if (Application.isEditor) return;
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urp == null) return;
            bool fast = s_Level != GfxLevel.Pretty;
            if (s_BaseScale < 0f) { s_BaseScale = urp.renderScale; s_BaseFilter = urp.upscalingFilter; }
            urp.shadowDistance = ShadowDistance;
            urp.mainLightShadowmapResolution = ShadowMap;
            urp.shadowCascadeCount = fast ? 1 : 2;
            urp.msaaSampleCount = fast ? 1 : LookTuning.Msaa;   // LIGHT36: 4 in Standard (thin rails and light strings)
            // Lite: render at 0.7 and upscale with the plain bilinear filter (no sharpening). The UI is a screen-space overlay, so it stays at full resolution.
            s_ScaledFor = new Vector2Int(Screen.width, Screen.height);
            urp.renderScale = s_Level == GfxLevel.Lite ? Mathf.Min(s_BaseScale, LiteScaleFor(Screen.width, Screen.height)) : s_BaseScale;
            urp.upscalingFilter = s_Level == GfxLevel.Lite ? UpscalingFilterSelection.Linear : s_BaseFilter;
            foreach (ScriptableRendererData data in urp.rendererDataList)
            {
                if (data == null) continue;
                foreach (ScriptableRendererFeature f in data.rendererFeatures)
                    if (f is ScreenSpaceAmbientOcclusion) f.SetActive(!fast);
            }
        }

        /// <summary>A global volume above every place's own: in Fast it makes bloom cheaper; in Pretty it overrides nothing. In Lite a second one, above that, turns every effect but tone mapping off.</summary>
        static void ApplyVolume()
        {
            bool fast = s_Level != GfxLevel.Pretty;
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
            s_Volume.weight = fast ? 1f : 0f;
            s_Volume.enabled = fast;
            bool lite = s_Level == GfxLevel.Lite;
            if (s_LiteVolume == null && lite)
            {
                var g = new GameObject("GfxLiteVolume");
                UnityEngine.Object.DontDestroyOnLoad(g);
                s_LiteVolume = g.AddComponent<Volume>();
                s_LiteVolume.isGlobal = true;
                s_LiteVolume.priority = 60f;
                s_LiteProfile = ScriptableObject.CreateInstance<VolumeProfile>();
                s_LiteProfile.name = "GfxLiteProfile";
                // every effect the places use, forced neutral; Tonemapping is left to the place
                var bloom = s_LiteProfile.Add<Bloom>(); bloom.intensity.Override(0f);
                var vig = s_LiteProfile.Add<Vignette>(); vig.intensity.Override(0f);
                var ca = s_LiteProfile.Add<ColorAdjustments>();
                ca.postExposure.Override(0f); ca.contrast.Override(0f); ca.saturation.Override(0f); ca.hueShift.Override(0f); ca.colorFilter.Override(Color.white);
                var wb = s_LiteProfile.Add<WhiteBalance>(); wb.temperature.Override(0f); wb.tint.Override(0f);
                var smh = s_LiteProfile.Add<ShadowsMidtonesHighlights>();
                smh.shadows.Override(new Vector4(1f, 1f, 1f, 0f)); smh.midtones.Override(new Vector4(1f, 1f, 1f, 0f)); smh.highlights.Override(new Vector4(1f, 1f, 1f, 0f));
                var dof = s_LiteProfile.Add<DepthOfField>(); dof.mode.Override(DepthOfFieldMode.Off);
                var mb = s_LiteProfile.Add<MotionBlur>(); mb.intensity.Override(0f);
                var fg = s_LiteProfile.Add<FilmGrain>(); fg.intensity.Override(0f);
                var ab = s_LiteProfile.Add<ChromaticAberration>(); ab.intensity.Override(0f);
                var ld = s_LiteProfile.Add<LensDistortion>(); ld.intensity.Override(0f);
                s_LiteVolume.sharedProfile = s_LiteProfile;
            }
            if (s_LiteVolume != null) { s_LiteVolume.weight = lite ? 1f : 0f; s_LiteVolume.enabled = lite; }
        }

        /// <summary>The scene's sun: soft shadows in Pretty, hard in Fast.</summary>
        static void ApplySun()
        {
            Light sun = RenderSettings.sun;
            if (sun == null) return;
            if (sun != s_SunSeen) { s_SunSeen = sun; s_SunOn = s_Level == GfxLevel.Lite || sun.shadows != LightShadows.None; }
            else if (s_Level != GfxLevel.Lite && sun.shadows != LightShadows.None) s_SunOn = true;
            if (!s_SunOn) return;       // a place whose sun never had shadows keeps none
            sun.shadows = SunShadows;
        }
    }
}
