using UnityEngine;
using UnityEngine.SceneManagement;
using WorldTour.Game.Audio;
using WorldTour.World.Audio;

namespace WorldTour.World
{
    /// <summary>
    /// Stage 12X.1 (XMASCODE): the carolers at the gazebo sing. Made by <see cref="SeasonRunner"/> inside the overlay scene only when the season is on. It looks for the
    /// marker object <c>Xmas12Carolers</c> (placed by the art), and while she is within <see cref="Range"/> metres plays "Jingle Bells" (public domain) from our own synth
    /// (<see cref="WorldSynth.Carol"/>), fading with distance and obeying the sound settings. The clip is made the first time she comes near (12 m), a few hundred
    /// thousand samples at once: no cost until then. Logs WT_SEASON_CAROL when it starts and stops.
    /// </summary>
    public sealed class SeasonCarol : MonoBehaviour
    {
        public const string Marker = "Xmas12Carolers";
        public const float Range = 8f;
        /// <summary>The loudest the carol gets at full effects: -17 dBFS, in line with the other cues (AudioPlan).</summary>
        public const float Peak = 0.14f;

        AudioSource _src;
        Transform _marker;
        PlayerController _player;
        Scene _scene;
        float _nextLook, _quietSince = -1f;
        int _looks;
        bool _playing, _markerLogged;

        /// <summary>1 at the singers, 0 at <see cref="Range"/> and beyond, a smooth fall between.</summary>
        public static float Gain(float distance, float range = Range)
        {
            if (distance >= range) return 0f;
            float u = 1f - Mathf.Max(0f, distance) / range;
            return u * u;
        }

        public static bool Playing { get; private set; }

        public static SeasonCarol Create(Scene scene)
        {
            var g = new GameObject("Carol12");
            SceneManager.MoveGameObjectToScene(g, scene);
            var c = g.AddComponent<SeasonCarol>();
            c._scene = scene;
            return c;
        }

        void Awake()
        {
            _src = gameObject.AddComponent<AudioSource>();
            _src.playOnAwake = false;
            _src.loop = true;
            _src.spatialBlend = 0f;
            _src.volume = 0f;
        }

        void OnDestroy() { Playing = false; if (_src != null && _src.clip != null) Destroy(_src.clip); }

        void Update()
        {
            if (_marker == null)
            {
                if (Time.unscaledTime < _nextLook) return;
                _nextLook = Time.unscaledTime + (_looks < 10 ? 1f : 5f);
                _looks++;
                _marker = FindMarker();
                if (_marker == null) { if (_looks == 10 && !_markerLogged) { _markerLogged = true; Debug.Log("WT_SEASON_CAROL marker=0"); } return; }
                Debug.Log("WT_SEASON_CAROL marker=1 at=" + _marker.position.x.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + ":" + _marker.position.z.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture));
            }
            if (_player == null) { _player = FindFirstObjectByType<PlayerController>(); if (_player == null) return; }
            Vector3 a = _player.transform.position, b = _marker.position;
            a.y = 0f; b.y = 0f;
            float d = Vector3.Distance(a, b);
            if (d < Range + 4f && _src.clip == null) _src.clip = MakeClip();
            float gain = Gain(d);
            float live = Sfx.Enabled && Sfx.Unlocked ? Peak * Sfx.EffectsVolume : 0f;
            _src.volume = gain * live;
            if (gain > 0f)
            {
                _quietSince = -1f;
                if (!_playing && _src.clip != null)
                {
                    _playing = true; Playing = true;
                    _src.Play();
                    Debug.Log("WT_SEASON_CAROL play=1 d=" + d.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture));
                }
            }
            else if (_playing)
            {
                if (_quietSince < 0f) _quietSince = Time.unscaledTime;
                if (Time.unscaledTime - _quietSince > 1.5f)
                {
                    _playing = false; Playing = false;
                    _src.Stop();
                    Debug.Log("WT_SEASON_CAROL play=0");
                }
            }
        }

        Transform FindMarker()
        {
            if (!_scene.IsValid() || !_scene.isLoaded) return null;
            foreach (GameObject root in _scene.GetRootGameObjects())
            {
                if (root.name == Marker) return root.transform;
                Transform t = FindDeep(root.transform);
                if (t != null) return t;
            }
            return null;
        }

        static Transform FindDeep(Transform t)
        {
            for (int i = 0; i < t.childCount; i++)
            {
                Transform c = t.GetChild(i);
                if (c.name == Marker) return c;
                Transform r = FindDeep(c);
                if (r != null) return r;
            }
            return null;
        }

        static AudioClip MakeClip()
        {
            float[] data = WorldSynth.Carol();
            AudioClip clip = AudioClip.Create("wt_carol", data.Length, 1, WorldSynth.SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
