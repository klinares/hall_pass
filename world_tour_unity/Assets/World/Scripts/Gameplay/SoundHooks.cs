using UnityEngine;
using UnityEngine.SceneManagement;
using WorldTour.Game.Audio;
using WorldTour.Game.Ui;

namespace WorldTour.World.Gameplay
{
    /// <summary>
    /// SND1: what can be heard from watching the world, so the big game files stay as they are: coins, doors, snow underfoot, the music zone and two far-off sounds.
    /// Makes itself after the first scene loads; does nothing until the world game is there. Switch: <see cref="Snd.WorldHooks"/>.
    /// </summary>
    public sealed class SoundHooks : MonoBehaviour
    {
        const float ParkZ = 9f;   // on the hub, south of this is the park

        string _scene;
        Scene _loaded;   // its name is read only when the scene changes: reading it every frame makes garbage
        string _name = "";
        bool _inside;
        float _trainAt, _sleighAt;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Make()
        {
            var go = new GameObject("[SoundHooks]");
            DontDestroyOnLoad(go);
            go.AddComponent<SoundHooks>();
        }

        void OnEnable() { CoinChip.Earned += OnCoins; }
        void OnDisable() { CoinChip.Earned -= OnCoins; }

        static void OnCoins(long coins) { if (Snd.On && Snd.WorldHooks) Snd.After("coin", 0.35f); }   // after the answer's own sound

        /// <summary>The music zone of a scene. "" = none (the boot scene and the like).</summary>
        public static string ZoneFor(string scene, float z)
        {
            if (string.IsNullOrEmpty(scene)) return "";
            if (scene.StartsWith("Rest20")) return "cafe";
            if (scene.StartsWith("Dog16")) return "dogclub";
            if (scene.StartsWith("Steam15")) return "brasswick";
            if (scene.StartsWith("Home")) return "home";
            if (scene.StartsWith("Interior")) return "shop";
            if (scene.StartsWith("Place_") || scene.StartsWith("Street125_")) return "venue";
            if (scene.StartsWith("Hub")) return z < ParkZ ? "park" : "hub";
            return "";
        }

        static bool Room(string scene) { return scene.StartsWith("Rest20") || scene.StartsWith("Dog16"); }

        void Update()
        {
            WorldGame g = WorldGame.Instance;
            if (!Snd.On || !Snd.WorldHooks || g == null || g.Player == null) return;
            Scene s = SceneManager.GetActiveScene();
            if (s != _loaded) { _loaded = s; _name = s.name; }
            string scene = _name;
            bool inside = g.InInterior;
            // the interior flag is set a few frames after the new scene is up, so a door is watched on its own, not only on the scene's change
            if (_scene != null && (inside != _inside || Room(scene) != Room(_scene))) Snd.Play("door");
            if (_scene != null && scene != _scene)
            {
                Snd.Loop("brass.propeller", false);
                Snd.DropQueued();   // PREP27: nothing from the place she left
                _trainAt = _sleighAt = 0f;
            }
            _scene = scene;
            _inside = inside;

            string zone = ZoneFor(scene, g.Player.transform.position.z);
            bool outdoors = zone == "hub" || zone == "park";
            bool snow = outdoors && Season12.Active;
            Snd.OnSnow = snow;
            SndMusic.Set(snow && Snd.HasRecording("music.christmas") ? "christmas" : zone, !g.IsFree);

            float now = Time.unscaledTime;
            if (zone == "brasswick" && g.IsFree) Far("brass.train_far", ref _trainAt, now, 90f, 180f);
            if (snow && g.IsFree) Far("season.sleigh", ref _sleighAt, now, 60f, 120f);
        }

        static void Far(string id, ref float at, float now, float min, float max)
        {
            if (at <= 0f) { at = now + Random.Range(20f, 40f); return; }
            if (now < at) return;
            at = now + Random.Range(min, max);
            Snd.Play(id);
        }
    }
}
