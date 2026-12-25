using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace WorldTour.World
{
    /// <summary>
    /// ART-K: sign lettering is a TextMeshPro object of its own, so when the camera faded the thing it is fixed to (a kiosk, a building) the letters stayed in the air
    /// ("ice cream" on the festival street). Every "Text_" object is paired once with the props whose bounds hold it, and is not drawn while one of them is faded.
    /// Off: <see cref="On"/> = false before the place loads.
    /// </summary>
    [DefaultExecutionOrder(10001)]   // after FollowCamera
    public sealed class SignFollow : MonoBehaviour
    {
        public static bool On = true;
        public const float Margin = 0.25f;

        /// <summary>Whether a prop with these bounds carries lettering with those: it holds both far corners of the text (a thin post beside it does not).</summary>
        public static bool Carries(Bounds board, Bounds text)
        {
            board.Expand(Margin * 2f);
            return board.Contains(text.min) && board.Contains(text.max);
        }

        /// <summary>Things that may stand round a sign without carrying it: their fading must not blank it.</summary>
        public static bool Skip(string name)
        {
            return name.StartsWith("Text_", System.StringComparison.Ordinal) || name.StartsWith("String", System.StringComparison.Ordinal)
                || name.IndexOf("Tree", System.StringComparison.Ordinal) >= 0 || name.IndexOf("Lamp", System.StringComparison.Ordinal) >= 0 || name.IndexOf("glass", System.StringComparison.Ordinal) >= 0;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Hook() { SceneManager.sceneLoaded -= OnLoaded; SceneManager.sceneLoaded += OnLoaded; }
        static void OnLoaded(Scene s, LoadSceneMode mode)
        {
            if (!On) return;
            var go = new GameObject("SignFollow");
            SceneManager.MoveGameObjectToScene(go, s);
            go.AddComponent<SignFollow>();
        }

        readonly List<Renderer> _texts = new List<Renderer>();
        readonly List<Renderer[]> _boards = new List<Renderer[]>();
        FollowCamera _follow;
        int _wait = 2;   // TextMeshPro has its bounds after its first frame
        /// <summary>PERF30: frames between looks (a fade takes far longer). 1 = every frame, as before.</summary>
        public static int Every = 4;
        int _frame;
        float _nextLook;

        void Pair()
        {
            var all = new List<MeshRenderer>();
            foreach (GameObject root in gameObject.scene.GetRootGameObjects()) all.AddRange(root.GetComponentsInChildren<MeshRenderer>(true));
            var found = new List<Renderer>();
            foreach (MeshRenderer t in all)
            {
                if (!t.name.StartsWith("Text_", System.StringComparison.Ordinal)) continue;
                found.Clear();
                foreach (MeshRenderer r in all) if (!Skip(r.name) && Carries(r.bounds, t.bounds)) found.Add(r);
                if (found.Count == 0) continue;
                _texts.Add(t); _boards.Add(found.ToArray());
            }
            if (_texts.Count == 0) Destroy(gameObject);
        }

        void LateUpdate()
        {
            if (_wait > 0) { if (--_wait == 0) Pair(); return; }
            if (_follow == null)
            {
                if (Time.unscaledTime < _nextLook) return;
                _nextLook = Time.unscaledTime + 1f;
                _follow = FindFirstObjectByType<FollowCamera>();
                if (_follow == null) return;
            }
            if (++_frame < Every) return;
            _frame = 0;
            for (int i = 0; i < _texts.Count; i++)
            {
                Renderer t = _texts[i];
                if (t == null) continue;
                bool gone = false;
                Renderer[] b = _boards[i];
                for (int k = 0; k < b.Length && !gone; k++) gone = b[k] != null && _follow.AlphaOf(b[k]) < 0.5f;
                if (t.forceRenderingOff != gone) t.forceRenderingOff = gone;
            }
        }
    }
}
