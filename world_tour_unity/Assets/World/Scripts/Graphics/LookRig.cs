using System;
using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using WorldTour.Game.Prefs;
using WorldTour.World;

namespace WorldTour.World.Graphics
{
    /// <summary>
    /// LIGHT36: applies <see cref="LookTuning"/> at run time. A hidden object "WorldLook" (no scene is edited):
    ///   - one global volume above the places' own (tone curve, grade, bloom, vignette, and the soften/dim behind a card);
    ///   - camera post-processing on in Standard only (Fast and Lite: off, so they draw as they did before the renderer had post-process data);
    ///   - the ambient occlusion values;
    ///   - the shader globals for the rim and fill on her, Bellatrix and the people near her (Char12 and RiffRim read them).
    /// Test hooks (only with ?wt_test): ?wt_look|post|grade|bloom|vig|msaa|hero|ssao|depth=0, and SendMessage("WorldLook","Test","grade=0").
    /// Logs WT_LOOK when the place or the level changes.
    /// </summary>
    public sealed class LookRig : MonoBehaviour
    {
        public const string ObjectName = "WorldLook";
        public const string Log = "WT_LOOK";
        const float VolumePriority = 45f;        // above the places (0, 10) and the day cycle (20), below GfxQuality's Fast (50) and Lite (60)

        static readonly int HeroPos = Shader.PropertyToID("_WT_HeroPos"), HeroRim = Shader.PropertyToID("_WT_HeroRim"),
            HeroFill = Shader.PropertyToID("_WT_HeroFill"), HeroRange = Shader.PropertyToID("_WT_HeroRange");

        static LookRig s_Instance;
        bool _test;
        Volume _volume;
        VolumeProfile _profile;
        Tonemapping _tone;
        ColorAdjustments _color;
        WhiteBalance _white;
        ShadowsMidtonesHighlights _smh;
        Bloom _bloom;
        Vignette _vig;
        DepthOfField _dof;
        Camera[] _cams = new Camera[8];
        Transform _her;
        float _nextFind, _depth;       // 0..1 how far the softening has faded in
        int _depthKind;
        LookTuning.Place _shown;
        GfxLevel _shownLevel;
        LookTuning.Place _place = LookTuning.Default;
        bool _ssaoDirty = true;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { s_Instance = null; LookSignals.CardDepth = null; LookTuning.ResetSwitches(); }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            if (s_Instance != null) return;
            LookTuning.ReadUrl(Application.absoluteURL ?? "");     // before GfxQuality sets the MSAA count
            var g = new GameObject(ObjectName);
            DontDestroyOnLoad(g);
            s_Instance = g.AddComponent<LookRig>();
        }

        void Awake()
        {
            string url = Application.absoluteURL ?? "";
            _test = url.IndexOf("wt_test", StringComparison.OrdinalIgnoreCase) >= 0;
            SceneManager.sceneLoaded += OnLoaded;
            SceneManager.sceneUnloaded += OnUnloaded;
            GfxQuality.Changed += OnLevel;
            MakeVolume();
        }

        void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnLoaded;
            SceneManager.sceneUnloaded -= OnUnloaded;
            GfxQuality.Changed -= OnLevel;
        }

        void OnLoaded(Scene s, LoadSceneMode m) { _her = null; _nextFind = 0f; _ssaoDirty = true; }
        void OnUnloaded(Scene s) { _her = null; _nextFind = 0f; }
        void OnLevel() { _shown = null; _ssaoDirty = true; _nextFind = 0f; }

        static bool Standard { get { return GfxQuality.Level == GfxLevel.Pretty; } }

        void MakeVolume()
        {
            _volume = gameObject.AddComponent<Volume>();
            _volume.isGlobal = true;
            _volume.priority = VolumePriority;
            _profile = ScriptableObject.CreateInstance<VolumeProfile>();
            _profile.name = "LookProfile";
            // Add(true) overrides every parameter with its neutral default: whatever a place's profile asks of these is cancelled
            _profile.Add<ColorCurves>(true);
            _profile.Add<SplitToning>(true);
            _profile.Add<LiftGammaGain>(true);
            _profile.Add<ChannelMixer>(true);
            _profile.Add<FilmGrain>(true);
            _profile.Add<ChromaticAberration>(true);
            _profile.Add<LensDistortion>(true);
            _profile.Add<MotionBlur>(true);
            _profile.Add<PaniniProjection>(true);
            _tone = _profile.Add<Tonemapping>(true);
            _color = _profile.Add<ColorAdjustments>(true);
            _white = _profile.Add<WhiteBalance>(true);
            _smh = _profile.Add<ShadowsMidtonesHighlights>(true);
            _bloom = _profile.Add<Bloom>(true);
            _bloom.highQualityFiltering.value = false;
            _bloom.downscale.value = BloomDownscaleMode.Quarter;
            _vig = _profile.Add<Vignette>(true);
            _vig.color.value = new Color(0.03f, 0.02f, 0.08f);
            _vig.smoothness.value = 0.4f;
            _dof = _profile.Add<DepthOfField>(true);
            _dof.mode.value = DepthOfFieldMode.Off;
            _dof.gaussianStart.value = 0f;
            _dof.gaussianEnd.value = 0.1f;
            _dof.highQualitySampling.value = false;
            _volume.sharedProfile = _profile;
        }

        void LateUpdate()
        {
            bool standard = Standard;
            bool post = standard && LookTuning.All && LookTuning.Post;
            bool tick = Time.unscaledTime >= _nextFind;
            // BUILD37: outside Standard there is nothing to follow from frame to frame (no post, no rim), so look twice a second only
            if (standard || tick) { Cameras(post); _volume.enabled = post; }
            if (tick)
            {
                _nextFind = Time.unscaledTime + 0.5f;
                if (_her == null) { var pc = FindFirstObjectByType<PlayerController>(); _her = pc != null ? pc.transform : null; }
                Pick();
            }
            if (_ssaoDirty) { _ssaoDirty = false; ApplySsao(); }
            if (standard || tick) Hero(standard);
            if (post) Grade();
            else _depth = 0f;
        }

        /// <summary>Post-processing on the game's own screen cameras in Standard; off everywhere else (preview cameras into textures never had it).</summary>
        void Cameras(bool post)
        {
            int count = Camera.allCamerasCount;
            if (count > _cams.Length) _cams = new Camera[count + 4];
            count = Camera.GetAllCameras(_cams);
            for (int i = 0; i < count; i++)
            {
                Camera c = _cams[i];
                if (c == null) continue;
                UniversalAdditionalCameraData d;
                if (!c.TryGetComponent(out d)) continue;       // a camera without the data has post off already
                bool want = post && c.cameraType == CameraType.Game && c.targetTexture == null && d.renderType == CameraRenderType.Base;
                if (d.renderPostProcessing != want) d.renderPostProcessing = want;
                if (d.stopNaN != want) d.stopNaN = want;   // BUILD37: one NaN or infinite pixel must not be spread into a glare ball by the bloom (Standard only)
                _cams[i] = null;
            }
        }

        void Pick()
        {
            int part = LookTuning.DayPart(GameClock.Parts, GameClock.Hold);
            LookTuning.Place best = null;
            int bestRank = 0;
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene s = SceneManager.GetSceneAt(i);
                if (!s.isLoaded) continue;
                int rank;
                LookTuning.Place p = LookTuning.ForScene(s.name, part, out rank);
                if (p != null && rank >= bestRank) { best = p; bestRank = rank; }    // the later loaded wins a tie
            }
            _place = best ?? LookTuning.Default;
            if (_place == _shown && GfxQuality.Level == _shownLevel) return;
            _shown = _place; _shownLevel = GfxQuality.Level;
            Debug.Log(Log + " place=" + _place.Name + " level=" + GfxQuality.LevelText(GfxQuality.Level) + " post=" + (Standard && LookTuning.All && LookTuning.Post ? 1 : 0) + " msaa=" + LookTuning.Msaa + " hero=" + (LookTuning.Hero ? 1 : 0) + " depth=" + (LookTuning.Depth ? 1 : 0));
        }

        void Hero(bool standard)
        {
            if (!standard || !LookTuning.All || !LookTuning.Hero || _her == null)
            {
                Shader.SetGlobalVector(HeroRim, Vector4.zero);
                Shader.SetGlobalVector(HeroFill, Vector4.zero);
                return;
            }
            LookTuning.Place p = _place;
            Vector3 at = _her.position;
            Shader.SetGlobalVector(HeroPos, new Vector4(at.x, at.y, at.z, 1f));
            Shader.SetGlobalVector(HeroRim, new Vector4(p.RimR * LookTuning.RimScale, p.RimG * LookTuning.RimScale, p.RimB * LookTuning.RimScale, 1f));
            // the fill takes the rim's hue half way, so it follows the place's light without recolouring her clothes
            float m = Mathf.Max(0.01f, Mathf.Max(p.RimR, Mathf.Max(p.RimG, p.RimB)));
            float fill = p.Fill * LookTuning.FillScale;
            Shader.SetGlobalVector(HeroFill, new Vector4(fill * Mathf.Lerp(1f, p.RimR / m, 0.5f), fill * Mathf.Lerp(1f, p.RimG / m, 0.5f), fill * Mathf.Lerp(1f, p.RimB / m, 0.5f), p.Dog * LookTuning.DogScale));
            Shader.SetGlobalVector(HeroRange, new Vector4(LookTuning.HeroInner, Mathf.Max(LookTuning.HeroInner + 0.1f, LookTuning.HeroOuter), LookTuning.HeroOthers, 0f));
        }

        void Grade()
        {
            LookTuning.Place p = _place;
            bool grade = LookTuning.Grade;
            int kind = LookTuning.Depth && LookSignals.CardDepth != null ? LookSignals.CardDepth() : LookSignals.None;
            float target = kind == LookSignals.None ? 0f : 1f;
            if (kind != LookSignals.None) _depthKind = kind;      // kept while it fades out
            if (_depth != target)
            {
                bool still = GameSettings.ReducedMotion || LookTuning.DepthFade <= 0f;
                _depth = still ? target : Mathf.MoveTowards(_depth, target, Time.unscaledDeltaTime / LookTuning.DepthFade);
            }
            float dim = 0f, grey = 0f;
            bool blur = false;
            if (_depth > 0f)
            {
                if (_depthKind == LookSignals.Speech) dim = LookTuning.SpeechDim;
                else if (_depthKind == LookSignals.Centred) { dim = LookTuning.CardDim; grey = LookTuning.CardGrey; blur = true; }
                else blur = true;
                dim *= _depth; grey *= _depth;
            }

            _tone.mode.value = grade ? TonemappingMode.Neutral : TonemappingMode.None;
            _color.postExposure.value = (grade ? p.Exposure : 0f) - dim;
            _color.contrast.value = grade ? p.Contrast : 0f;
            _color.saturation.value = (grade ? p.Saturation : 0f) - grey;
            _color.colorFilter.value = Color.white;
            _color.hueShift.value = 0f;
            _white.temperature.value = grade ? p.Temperature : 0f;
            _white.tint.value = grade ? p.Tint : 0f;
            _smh.shadows.value = grade ? new Vector4(p.ShR, p.ShG, p.ShB, p.ShLift) : new Vector4(1f, 1f, 1f, 0f);
            _smh.midtones.value = grade ? new Vector4(p.MidR, p.MidG, p.MidB, 0f) : new Vector4(1f, 1f, 1f, 0f);
            _smh.highlights.value = grade ? new Vector4(p.HiR, p.HiG, p.HiB, 0f) : new Vector4(1f, 1f, 1f, 0f);
            _bloom.intensity.value = LookTuning.Bloom ? p.Bloom : 0f;
            _bloom.threshold.value = p.BloomThreshold;
            _bloom.scatter.value = LookTuning.BloomScatter;
            _bloom.maxIterations.value = LookTuning.BloomSteps;
            _vig.intensity.value = LookTuning.Vignette ? p.Vignette : 0f;
            _dof.mode.value = blur ? DepthOfFieldMode.Gaussian : DepthOfFieldMode.Off;
            _dof.gaussianMaxRadius.value = Mathf.Lerp(0.5f, LookTuning.BlurRadius, _depth);
        }

        /// <summary>The ambient occlusion values go on the renderer feature (its settings are internal to URP, so by reflection). Players only: in the Editor the asset would change.</summary>
        void ApplySsao()
        {
            if (Application.isEditor) return;
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urp == null) return;
            bool on = LookTuning.All && LookTuning.Ssao;
            int set = 0;
            foreach (ScriptableRendererData data in urp.rendererDataList)
            {
                if (data == null) continue;
                foreach (ScriptableRendererFeature f in data.rendererFeatures)
                {
                    if (!(f is ScreenSpaceAmbientOcclusion)) continue;
                    FieldInfo field = typeof(ScreenSpaceAmbientOcclusion).GetField("m_Settings", BindingFlags.Instance | BindingFlags.NonPublic);
                    object s = field != null ? field.GetValue(f) : null;
                    if (s == null) continue;
                    if (Put(s, "Intensity", on ? LookTuning.AoIntensity : LookTuning.AoIntensityOld)) set++;
                    if (Put(s, "Radius", on ? LookTuning.AoRadius : LookTuning.AoRadiusOld)) set++;
                    if (Put(s, "DirectLightingStrength", on ? LookTuning.AoDirect : LookTuning.AoDirectOld)) set++;
                    if (Put(s, "Falloff", on ? LookTuning.AoFalloff : LookTuning.AoFalloffOld)) set++;
                    Debug.Log(Log + " ssao active=" + (f.isActive ? 1 : 0) + " values_set=" + set + " new=" + (on ? 1 : 0));
                }
            }
            if (set == 0) Debug.Log(Log + " ssao not found: values not set");
        }

        static bool Put(object s, string name, float v)
        {
            FieldInfo f = s.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (f == null || f.FieldType != typeof(float)) return false;
            f.SetValue(s, v);
            return true;
        }

        /// <summary>SendMessage("WorldLook","Test","grade=0"): flips a switch on the running page.</summary>
        public void Test(string arg)
        {
            if (!_test || string.IsNullOrEmpty(arg)) return;
            int eq = arg.IndexOf('=');
            if (eq <= 0) return;
            string name = arg.Substring(0, eq), value = arg.Substring(eq + 1);
            bool ok;
            float v;
            if (name.StartsWith("set:", StringComparison.Ordinal))        // "set:Exposure=0.3": a value of the place on screen
                ok = float.TryParse(value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out v) && LookTuning.Tune(_place, name.Substring(4), v);
            else ok = LookTuning.Set(name, value != "0");
            _ssaoDirty = true;
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (!Application.isEditor && urp != null && Standard) urp.msaaSampleCount = LookTuning.Msaa;
            _shown = null;
            _nextFind = 0f;
            Debug.Log(Log + " test " + arg + (ok ? "" : " unknown"));
        }
    }
}
