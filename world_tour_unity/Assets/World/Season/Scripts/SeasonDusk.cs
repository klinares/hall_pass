using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using WorldTour.World.Graphics;

namespace WorldTour.World
{
    /// <summary>
    /// Stage 12X.1 (XMASCODE): in the season the town opens at an early winter dusk, the blue hour with every window and string lit. No new bake: the game clock is
    /// started in the middle of its night part (Town12Lighting's lit "night" set: lit windows, lamps, strings, moon) and a global post volume lifts it for the first
    /// minutes: brighter, cooler, a little more colour. The lift fades out over the end of the night part, so the clock goes on to a crisp morning, the golden
    /// afternoon and, a whole day later, a dark starry night (the volume is off by then). <see cref="Begin"/> is called once by Hub12Clock when Hub12 starts; with the
    /// season off, or a time fixed by a test (?wt_time=), it does nothing at all.
    /// </summary>
    public sealed class SeasonDusk : MonoBehaviour
    {
        /// <summary>Seconds of the season's clock the full lift lasts, then the seconds it takes to fade away.</summary>
        public const float HoldSeconds = 95f, FadeSeconds = 70f;
        static bool s_Started;
        static float s_T0;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { s_Started = false; s_T0 = 0f; }

        /// <summary>The lift (0 to 1) this long after the season's clock started.</summary>
        public static float Weight(float seconds)
        {
            if (seconds <= HoldSeconds) return 1f;
            return Mathf.Clamp01(1f - (seconds - HoldSeconds) / FadeSeconds);
        }

        /// <summary>Starts the season's clock the first time, and puts the lift on the host. Returns true when the season dusk is in use.</summary>
        public static bool Begin(GameObject host)
        {
            if (!Season12.Active || GameClock.IsFixed) return false;
            if (!s_Started)
            {
                s_Started = true;
                s_T0 = Time.unscaledTime;
                GameClock.Set("night");   // fixes the clock at 0.3 into the night part ...
                GameClock.Set("run");     // ... and lets it run from there: three more minutes of night, then morning
                Debug.Log("WT_SEASON_DUSK start=1");
            }
            if (host.GetComponent<SeasonDusk>() == null) host.AddComponent<SeasonDusk>();
            return true;
        }

        VolumeProfile _profile;
        Volume _volume;
        ColorAdjustments _grade;
        WhiteBalance _wb;
        float _last = -1f;

        void Awake()
        {
            _profile = ScriptableObject.CreateInstance<VolumeProfile>();
            _profile.name = "SeasonDuskProfile";
            _grade = _profile.Add<ColorAdjustments>();
            _wb = _profile.Add<WhiteBalance>();
            _grade.postExposure.Override(0f);
            _grade.saturation.Override(0f);
            _grade.colorFilter.Override(Color.white);
            _wb.temperature.Override(0f);
            _wb.tint.Override(0f);
            _volume = gameObject.AddComponent<Volume>();
            _volume.isGlobal = true;
            _volume.priority = 25f;       // above the day cycle's (20) and the place's own, below GfxQuality's (50)
            _volume.sharedProfile = _profile;
        }

        void OnDestroy() { if (_profile != null) Destroy(_profile); }

        void Update()
        {
            float w = GameClock.IsFixed ? 0f : Weight(Time.unscaledTime - s_T0);
            if (Mathf.Abs(w - _last) < 0.002f) return;
            _last = w;
            _grade.postExposure.value = 0.75f * w;                                  // the blue hour is bright
            _grade.saturation.value = 14f * w;
            _grade.colorFilter.value = Color.Lerp(Color.white, new Color(0.80f, 0.90f, 1.15f), w);   // cooler
            _wb.temperature.value = -14f * w;
            _wb.tint.value = 5f * w;
        }
    }
}
