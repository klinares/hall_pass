using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace WorldTour.World.Graphics
{
    /// <summary>One of the four looks of the day. Morning is the coffee street's approved look.</summary>
    [Serializable]
    public struct DayLook
    {
        public Vector3 SunEuler;
        public Color SunColor;
        public float SunIntensity, ShadowStrength;
        public Color SkyTop, SkyMid, SkyHorizon, SkyBottom, SkyGlow, Clouds;
        public float Cloudiness;
        public Color AmbSky, AmbEquator, AmbGround;
        public float AmbIntensity;
        public Color Fog;
        public float FogDensity;
        public float Exposure, Temperature, Tint, BloomIntensity, BloomThreshold;
        public Color ColorFilter;
        /// <summary>0 day .. 1 night: stars, the moon, lit windows and lamps (on above 0.5), fireflies.</summary>
        public float Night;

        public static DayLook Lerp(DayLook a, DayLook b, float t)
        {
            return new DayLook
            {
                SunEuler = new Vector3(Mathf.Lerp(a.SunEuler.x, b.SunEuler.x, t), Mathf.LerpAngle(a.SunEuler.y, b.SunEuler.y, t), 0f),
                SunColor = Color.Lerp(a.SunColor, b.SunColor, t),
                SunIntensity = Mathf.Lerp(a.SunIntensity, b.SunIntensity, t),
                ShadowStrength = Mathf.Lerp(a.ShadowStrength, b.ShadowStrength, t),
                SkyTop = Color.Lerp(a.SkyTop, b.SkyTop, t), SkyMid = Color.Lerp(a.SkyMid, b.SkyMid, t),
                SkyHorizon = Color.Lerp(a.SkyHorizon, b.SkyHorizon, t), SkyBottom = Color.Lerp(a.SkyBottom, b.SkyBottom, t),
                SkyGlow = Color.Lerp(a.SkyGlow, b.SkyGlow, t), Clouds = Color.Lerp(a.Clouds, b.Clouds, t),
                Cloudiness = Mathf.Lerp(a.Cloudiness, b.Cloudiness, t),
                AmbSky = Color.Lerp(a.AmbSky, b.AmbSky, t), AmbEquator = Color.Lerp(a.AmbEquator, b.AmbEquator, t), AmbGround = Color.Lerp(a.AmbGround, b.AmbGround, t),
                AmbIntensity = Mathf.Lerp(a.AmbIntensity, b.AmbIntensity, t),
                Fog = Color.Lerp(a.Fog, b.Fog, t), FogDensity = Mathf.Lerp(a.FogDensity, b.FogDensity, t),
                Exposure = Mathf.Lerp(a.Exposure, b.Exposure, t), Temperature = Mathf.Lerp(a.Temperature, b.Temperature, t),
                Tint = Mathf.Lerp(a.Tint, b.Tint, t), BloomIntensity = Mathf.Lerp(a.BloomIntensity, b.BloomIntensity, t), BloomThreshold = Mathf.Lerp(a.BloomThreshold, b.BloomThreshold, t),
                ColorFilter = Color.Lerp(a.ColorFilter, b.ColorFilter, t),
                Night = Mathf.Lerp(a.Night, b.Night, t),
            };
        }

        static Color C(float r, float g, float b) { return new Color(r, g, b, 1f); }

        /// <summary>Morning: the coffee street (PlaceKit.Looks.Coffee), a soft warm sun from behind her left shoulder.</summary>
        public static DayLook Morning()
        {
            return new DayLook
            {
                SunEuler = new Vector3(26f, 40f, 0f), SunColor = C(1f, 0.83f, 0.62f), SunIntensity = 2.1f, ShadowStrength = 0.9f,
                SkyTop = C(0.33f, 0.52f, 0.95f), SkyMid = C(0.6f, 0.76f, 1f), SkyHorizon = C(1f, 0.89f, 0.84f), SkyBottom = C(0.93f, 0.84f, 0.82f),
                SkyGlow = C(1f, 0.8f, 0.55f), Clouds = C(1f, 0.97f, 0.96f), Cloudiness = 0.42f,
                AmbSky = C(0.55f, 0.68f, 0.98f), AmbEquator = C(0.95f, 0.8f, 0.76f), AmbGround = C(0.46f, 0.42f, 0.48f), AmbIntensity = 0.9f,
                Fog = C(0.93f, 0.89f, 0.9f), FogDensity = 0.0055f,
                Exposure = 0f, Temperature = 6f, Tint = 3f, BloomIntensity = 0.38f, BloomThreshold = 0.9f, ColorFilter = C(1f, 0.985f, 0.96f), Night = 0f,
            };
        }

        /// <summary>Afternoon: high, clear and a little gold (the rec center's look), the sun more overhead.</summary>
        public static DayLook Afternoon()
        {
            return new DayLook
            {
                SunEuler = new Vector3(38f, 68f, 0f), SunColor = C(1f, 0.87f, 0.66f), SunIntensity = 2.25f, ShadowStrength = 0.88f,
                SkyTop = C(0.28f, 0.5f, 0.94f), SkyMid = C(0.56f, 0.76f, 0.99f), SkyHorizon = C(0.96f, 0.93f, 0.86f), SkyBottom = C(0.88f, 0.85f, 0.8f),
                SkyGlow = C(1f, 0.88f, 0.62f), Clouds = C(1f, 1f, 1f), Cloudiness = 0.5f,
                AmbSky = C(0.56f, 0.7f, 0.98f), AmbEquator = C(0.95f, 0.88f, 0.78f), AmbGround = C(0.5f, 0.46f, 0.42f), AmbIntensity = 0.95f,
                Fog = C(0.92f, 0.91f, 0.9f), FogDensity = 0.005f,
                Exposure = 0.05f, Temperature = 4f, Tint = 2f, BloomIntensity = 0.34f, BloomThreshold = 0.9f, ColorFilter = C(1f, 0.99f, 0.97f), Night = 0f,
            };
        }

        /// <summary>Sunset: a low orange sun, an orange-pink sky (the rooftop's look).</summary>
        public static DayLook Sunset()
        {
            return new DayLook
            {
                SunEuler = new Vector3(16f, 95f, 0f), SunColor = C(1f, 0.74f, 0.52f), SunIntensity = 1.9f, ShadowStrength = 0.75f,
                SkyTop = C(0.34f, 0.3f, 0.7f), SkyMid = C(0.86f, 0.48f, 0.6f), SkyHorizon = C(1f, 0.68f, 0.4f), SkyBottom = C(0.62f, 0.36f, 0.42f),
                SkyGlow = C(1f, 0.55f, 0.3f), Clouds = C(1f, 0.72f, 0.66f), Cloudiness = 0.45f,
                AmbSky = C(0.6f, 0.56f, 0.86f), AmbEquator = C(0.94f, 0.76f, 0.7f), AmbGround = C(0.42f, 0.34f, 0.4f), AmbIntensity = 0.9f,
                Fog = C(1f, 0.7f, 0.56f), FogDensity = 0.0075f,
                Exposure = 0f, Temperature = 5f, Tint = 2f, BloomIntensity = 0.5f, BloomThreshold = 0.9f, ColorFilter = C(1f, 0.97f, 0.95f), Night = 0.2f,
            };
        }

        /// <summary>Night: a friendly blue night, never black: moonlight from high up, bright ambient, lamps and windows do the rest.</summary>
        public static DayLook NightLook()
        {
            return new DayLook
            {
                // a moonlit cool key from behind her shoulder (shaded tree crowns, readable faces), deep blue all round, warm lamps and windows do the rest
                SunEuler = new Vector3(38f, 25f, 0f), SunColor = C(0.6f, 0.72f, 1f), SunIntensity = 1.05f, ShadowStrength = 0.7f,
                SkyTop = C(0.02f, 0.04f, 0.17f), SkyMid = C(0.05f, 0.1f, 0.33f), SkyHorizon = C(0.16f, 0.2f, 0.46f), SkyBottom = C(0.05f, 0.07f, 0.16f),
                SkyGlow = C(0.35f, 0.45f, 0.85f), Clouds = C(0.12f, 0.16f, 0.34f), Cloudiness = 0.25f,
                AmbSky = C(0.22f, 0.34f, 0.8f), AmbEquator = C(0.2f, 0.26f, 0.56f), AmbGround = C(0.05f, 0.06f, 0.14f), AmbIntensity = 1.0f,
                Fog = C(0.05f, 0.08f, 0.22f), FogDensity = 0.007f,
                Exposure = 0f, Temperature = -14f, Tint = 0f, BloomIntensity = 1.1f, BloomThreshold = 0.8f, ColorFilter = C(0.9f, 0.96f, 1.1f), Night = 1f,
            };
        }

        public static DayLook ByIndex(int i)
        {
            switch (((i % 4) + 4) % 4) { case 0: return Morning(); case 1: return Afternoon(); case 2: return Sunset(); default: return NightLook(); }
        }

        public static readonly string[] Names = { "morning", "afternoon", "sunset", "night" };
    }

    /// <summary>
    /// Phase 11A: the game clock. One day is <see cref="DaySeconds"/> (20 minutes) of play: four parts (morning, afternoon, sunset,
    /// night), each held for 3/4 of its 5 minutes and blended into the next over the last quarter. The clock is shared by every
    /// scene (time keeps moving in a venue; the hub shows where it got to) and starts a little into the morning. A fixed time
    /// (the test hook ?wt_time=, or a shot) stops it.
    /// </summary>
    public static class GameClock
    {
        public const float DaySeconds = 1200f;
        public const float Hold = 0.75f;
        static float s_Offset = 0.15f;   // in parts: a little into the morning
        static int s_Fixed = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { s_Offset = 0.15f; s_Fixed = -1; }

        /// <summary>0 .. 4: the part of the day (integer part) and how far into it.</summary>
        public static float Parts
        {
            get
            {
                if (s_Fixed >= 0) return s_Fixed + 0.3f;
                return Mathf.Repeat(s_Offset + Time.unscaledTime / (DaySeconds / 4f), 4f);
            }
        }

        /// <summary>The look for now: a held part or a blend between two.</summary>
        public static DayLook Now(out int part, out float blend)
        {
            float p = Parts;
            part = Mathf.FloorToInt(p) % 4;
            float f = p - Mathf.Floor(p);
            blend = f <= Hold ? 0f : Mathf.SmoothStep(0f, 1f, (f - Hold) / (1f - Hold));
            return blend <= 0f ? DayLook.ByIndex(part) : DayLook.Lerp(DayLook.ByIndex(part), DayLook.ByIndex(part + 1), blend);
        }

        /// <summary>Fixes the time at a part ("morning", "afternoon", "sunset", "night"); null or "" lets it run again from there.</summary>
        public static bool Set(string name)
        {
            if (string.IsNullOrEmpty(name) || name == "run")
            {
                if (s_Fixed >= 0) s_Offset = Mathf.Repeat(s_Fixed + 0.3f - Time.unscaledTime / (DaySeconds / 4f), 4f);
                s_Fixed = -1;
                return true;
            }
            int i = Array.IndexOf(DayLook.Names, name.ToLowerInvariant());
            if (i < 0) return false;
            s_Fixed = i;
            return true;
        }

        public static bool IsFixed { get { return s_Fixed >= 0; } }
    }

    /// <summary>
    /// Phase 11A: drives a scene through the day (the hub; venues keep their own fixed light). Every frame it lerps the sun (angle, color,
    /// intensity, shadow strength), the sky (a runtime copy of gfx_sky, WorldTour/SkyCycle), the ambient trilight, the fog and a small
    /// post override (exposure, white balance, color filter, bloom) on a global volume above the scene's own; it switches the lamps and
    /// windows (<see cref="NightLights"/>) and the night-only particles. Values change only while a blend runs or the part changes, so
    /// a held part costs a few comparisons a frame. Logs "WT_GFX_TIME part=night blend=0.00" when the part changes.
    /// </summary>
    public sealed class DayCycle : MonoBehaviour
    {
        public const string Log = "WT_GFX_TIME";
        public Light sun;
        public NightLights lights;
        public readonly List<AmbientParticles> nightOnly = new List<AmbientParticles>();
        /// <summary>Particle systems that belong to the day (the hub's SunMotes): they stop emitting at night.</summary>
        public readonly List<ParticleSystem> dayOnly = new List<ParticleSystem>();

        Material _sky;
        Volume _volume;
        VolumeProfile _profile;
        ColorAdjustments _grade;
        WhiteBalance _wb;
        Bloom _bloom;
        int _lastPart = -1;
        float _lastBlend = -1f;

        public static DayCycle Current { get; private set; }

        /// <summary>Where the moon hangs: ahead of the usual view and low, so it shows above the shop row and in the pond.</summary>
        static readonly Vector3 MoonDir = new Vector3(-0.22f, 0.3f, 0.93f).normalized;

        void OnEnable() { Current = this; }
        void OnDisable()
        {
            if (Current == this) Current = null;
            Shader.SetGlobalColor("_WT_SkyReflect", Color.clear);    // other places: the water uses its own tint
            Shader.SetGlobalFloat("_WT_Night", 0f);
        }

        void Start()
        {
            if (sun == null) sun = RenderSettings.sun;
            Material tpl = GfxAssets.Mat(GfxAssets.Sky);
            if (tpl != null)
            {
                _sky = new Material(tpl) { name = "gfx_sky (day cycle)" };
                RenderSettings.skybox = _sky;
            }
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            _profile = ScriptableObject.CreateInstance<VolumeProfile>();
            _profile.name = "DayCycleProfile";
            _grade = _profile.Add<ColorAdjustments>();
            _wb = _profile.Add<WhiteBalance>();
            _bloom = _profile.Add<Bloom>();
            _volume = gameObject.AddComponent<Volume>();
            _volume.isGlobal = true;
            _volume.priority = 20f;      // above the place's own post volume (0), below GfxQuality's (50)
            _volume.sharedProfile = _profile;
            Refresh(true);
        }

        void OnDestroy()
        {
            if (_sky != null) Destroy(_sky);
            if (_profile != null) Destroy(_profile);
        }

        void Update() { Refresh(false); }

        /// <summary>Applies the clock's look now (also called by the test hook after it fixes the time).</summary>
        public void Refresh(bool force)
        {
            int part; float blend;
            DayLook l = GameClock.Now(out part, out blend);
            if (!force && part == _lastPart && Mathf.Abs(blend - _lastBlend) < 0.0005f) return;
            if (part != _lastPart) Debug.Log(Log + " part=" + DayLook.Names[part] + " blend=" + blend.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + (GameClock.IsFixed ? " fixed" : ""));
            _lastPart = part; _lastBlend = blend;
            Apply(l);
        }

        void Apply(DayLook l)
        {
            if (sun != null)
            {
                sun.transform.rotation = Quaternion.Euler(l.SunEuler);
                sun.color = l.SunColor;
                sun.intensity = l.SunIntensity;
                sun.shadowStrength = l.ShadowStrength;
            }
            Vector3 toSun = -(Quaternion.Euler(l.SunEuler) * Vector3.forward);
            if (_sky != null)
            {
                _sky.SetColor("_Top", l.SkyTop); _sky.SetColor("_Mid", l.SkyMid);
                _sky.SetColor("_Horizon", l.SkyHorizon); _sky.SetColor("_Bottom", l.SkyBottom);
                _sky.SetColor("_SunColor", l.SkyGlow * (1f - l.Night * 0.8f));
                _sky.SetVector("_SunDir", toSun);
                _sky.SetVector("_MoonDir", MoonDir);
                _sky.SetColor("_CloudColor", l.Clouds);
                _sky.SetFloat("_Cloudiness", l.Cloudiness);
                _sky.SetFloat("_Night", Mathf.Clamp01((l.Night - 0.3f) / 0.7f));
            }
            // the pond reflects this sky and, at night, the moon (WorldTour/PondWater reads these globals)
            Shader.SetGlobalColor("_WT_SkyReflect", Color.Lerp(l.SkyMid, l.SkyHorizon, 0.5f));
            Shader.SetGlobalVector("_WT_MoonDir", MoonDir);
            Shader.SetGlobalFloat("_WT_Night", Mathf.Clamp01((l.Night - 0.3f) / 0.7f));
            RenderSettings.ambientSkyColor = l.AmbSky;
            RenderSettings.ambientEquatorColor = l.AmbEquator;
            RenderSettings.ambientGroundColor = l.AmbGround;
            RenderSettings.ambientIntensity = l.AmbIntensity;
            RenderSettings.fogColor = l.Fog;
            RenderSettings.fogDensity = l.FogDensity;
            if (_grade != null)
            {
                _grade.postExposure.Override(l.Exposure);
                _grade.colorFilter.Override(l.ColorFilter);
                _wb.temperature.Override(l.Temperature);
                _wb.tint.Override(l.Tint);
                _bloom.intensity.Override(l.BloomIntensity);
                _bloom.threshold.Override(l.BloomThreshold);
                // night: deeper and richer (the place profile has contrast and saturation 16; night lifts both so it is not a grey wash)
                _grade.contrast.Override(16f + 16f * l.Night);
                _grade.saturation.Override(16f + 22f * l.Night);
            }
            bool night = l.Night >= 0.5f;      // both calls are no-ops when nothing changes
            if (lights != null) lights.SetNight(night);
            foreach (var p in nightOnly) if (p != null) p.SetOn(night);
            foreach (var ps in dayOnly)
            {
                if (ps == null) continue;
                if (night && ps.isEmitting) ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                else if (!night && !ps.isPlaying) ps.Play(true);
            }
        }
    }
}
