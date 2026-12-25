using System;
using UnityEngine;

namespace WorldTour.Game.Audio
{
    /// <summary>
    /// SND1: optional soft music, one slot per place ("music.&lt;zone&gt;_1" to "_4"); silent until files exist. A track plays once, then a long quiet; a change of place
    /// fades out; questions, cards and talk duck it. On the "music + ambience" slider. Only the track of the place she is in is loaded.
    /// </summary>
    public sealed class SndMusic : MonoBehaviour
    {
        public static readonly string[] Zones = { "hub", "park", "christmas", "home", "shop", "cafe", "dogclub", "venue", "brasswick" };
        /// <summary>Peak at the full slider (the 40 percent default gives 0.06, about -24 dBFS).</summary>
        public const float Peak = 0.15f, Duck = 0.25f, FadeSeconds = 2f, FirstMin = 6f, FirstMax = 14f, GapMin = 60f, GapMax = 150f;

        static SndMusic s_Instance;
        string _zone = "", _playing = "";
        bool _duck, _paused;
        AudioSource _src;
        float _next, _level;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { s_Instance = null; }

        /// <summary>The place and whether a card, question or talk is up. Zone "" = no music.</summary>
        public static void Set(string zone, bool duck)
        {
            if (s_Instance == null)
            {
                if (!Application.isPlaying) return;
                var go = new GameObject("[SndMusic]");
                DontDestroyOnLoad(go);
                s_Instance = go.AddComponent<SndMusic>();
            }
            s_Instance._duck = duck;
            if (s_Instance._zone == zone) return;
            s_Instance._zone = zone ?? "";
            s_Instance._next = Time.unscaledTime + UnityEngine.Random.Range(FirstMin, FirstMax);
        }

        public static float Target(bool wanted, bool duck, float slider) { return wanted ? Peak * Mathf.Clamp01(slider) * (duck ? Duck : 1f) : 0f; }

        void Awake()
        {
            _src = gameObject.AddComponent<AudioSource>();
            _src.playOnAwake = false;
            _src.spatialBlend = 0f;
            _src.volume = 0f;
        }

        void OnApplicationFocus(bool focused) { Pause(!focused); }
        void OnApplicationPause(bool paused) { Pause(paused); }

        void Pause(bool pause)
        {
            if (_src == null || pause == _paused) return;
            _paused = pause;
            if (pause) _src.Pause(); else _src.UnPause();
        }

        void Update()
        {
            if (_paused) return;
            bool allowed = Snd.On && Snd.Music && Sfx.Enabled && Sfx.Unlocked && Sfx.AmbienceVolume > 0f;
            bool wanted = allowed && _playing == _zone;
            _level = Mathf.MoveTowards(_level, Target(wanted, _duck, Sfx.AmbienceVolume), Peak / FadeSeconds * Time.unscaledDeltaTime);
            _src.volume = _level;
            _src.mute = !Sfx.Enabled;

            AudioClip c = _src.clip;
            if (c != null)
            {
                bool over = !_src.isPlaying && c.loadState == AudioDataLoadState.Loaded && _src.time <= 0f && Time.unscaledTime > _started + 1f;
                if (over || (!wanted && _level <= 0f)) Drop(over);
                return;
            }
            if (!allowed || _zone.Length == 0 || Time.unscaledTime < _next) return;
            AudioClip pick = Snd.Pick("music." + _zone);
            if (pick == null) { _next = Time.unscaledTime + 5f; return; }
            if (pick.loadState == AudioDataLoadState.Unloaded) pick.LoadAudioData();
            if (pick.loadState == AudioDataLoadState.Loading) return;
            _playing = _zone;
            _started = Time.unscaledTime;
            _src.clip = pick;
            _src.Play();
            Debug.Log("WT_AUDIO music " + pick.name);
        }

        float _started;

        void Drop(bool finished)
        {
            AudioClip c = _src.clip;
            _src.Stop();
            _src.clip = null;
            if (c != null) c.UnloadAudioData();
            _playing = "";
            if (finished) _next = Time.unscaledTime + UnityEngine.Random.Range(GapMin, GapMax);
        }
    }
}
