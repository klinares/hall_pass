using UnityEngine;
using WorldTour.Game.Prefs;

namespace WorldTour.World.Gameplay
{
    /// <summary>CAM37: the camera (WorldTour.World) cannot see the settings; this hands it "reduce motion" twice a second.</summary>
    public sealed class Cam37Bridge : MonoBehaviour
    {
        float _next;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Make()
        {
            if (GameObject.Find("Cam37Bridge") != null) return;
            var go = new GameObject("Cam37Bridge");
            DontDestroyOnLoad(go);
            go.AddComponent<Cam37Bridge>();
        }

        void Update()
        {
            if (Time.unscaledTime < _next) return;
            _next = Time.unscaledTime + 0.5f;
            Cam37.ReducedMotion = GameSettings.ReducedMotion;
        }
    }
}
