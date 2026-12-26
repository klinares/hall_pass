using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace WorldTour.World
{
    /// <summary>POL36: the OUT on the door mat of the walk-in shops and of her home was cut in half by the bottom edge of the screen. When such a room loads, the letters
    /// go to the far half of the mat, a little smaller. Run time, nothing per frame, no draws. On = false: as built.</summary>
    public static class DoorMat36
    {
        public static bool On = true;
        /// <summary>Metres toward the room (the mat is 1.5 m deep, its middle at z -5), and the letters' size as a share of the built size.</summary>
        public const float Shift = 0.38f, Scale = 0.62f;

        public static bool Wants(string scene) { return On && scene != null && (scene.StartsWith("Interior12_") || scene == "Home12"); }

        public static Vector3 TextPos(Vector3 built) { return On ? new Vector3(built.x, built.y, built.z + Shift) : built; }

        public static float TextScale { get { return On ? Scale : 1f; } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Hook()
        {
            SceneManager.sceneLoaded -= Loaded;
            SceneManager.sceneLoaded += Loaded;
            for (int i = 0; i < SceneManager.sceneCount; i++) Loaded(SceneManager.GetSceneAt(i), LoadSceneMode.Additive);
        }

        static void Loaded(Scene scene, LoadSceneMode mode)
        {
            if (!scene.isLoaded || !Wants(scene.name)) return;
            foreach (GameObject root in scene.GetRootGameObjects())
                foreach (TextMeshPro t in root.GetComponentsInChildren<TextMeshPro>(true))
                {
                    Transform x = t.transform;
                    if (x.name != "Text_OUT" || x.parent == null || x.parent.name != "DoorOut") continue;
                    x.localPosition = TextPos(x.localPosition);
                    x.localScale = x.localScale * TextScale;
                    Debug.Log("WT_DOORMAT36 " + scene.name);
                }
        }
    }
}
