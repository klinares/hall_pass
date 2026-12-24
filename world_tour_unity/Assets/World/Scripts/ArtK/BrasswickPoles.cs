using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace WorldTour.World
{
    /// <summary>
    /// ART-K: Brasswick has no occluder fades (FollowCamera.fadeOccluders is off there), so its lamp posts crossed the view. A post that <see cref="PoleGuard"/>
    /// says is in the way is drawn shadows-only until it is clear, with its glow. Off: <see cref="On"/> = false.
    /// </summary>
    [DefaultExecutionOrder(10001)]
    public sealed class BrasswickPoles : MonoBehaviour
    {
        public static bool On = true;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Hook() { SceneManager.sceneLoaded -= OnLoaded; SceneManager.sceneLoaded += OnLoaded; }
        static void OnLoaded(Scene s, LoadSceneMode mode)
        {
            if (!On || s.name != "Steam15") return;
            var go = new GameObject("BrasswickPoles");
            SceneManager.MoveGameObjectToScene(go, s);
            go.AddComponent<BrasswickPoles>();
        }

        sealed class Post { public Renderer R; public Bounds B; public ShadowCastingMode Shadow; public bool Hidden; public readonly List<Renderer> Glows = new List<Renderer>(); }
        readonly List<Post> _posts = new List<Post>();
        FollowCamera _follow; Camera _cam;
        float _nextLook;

        static bool IsLamp(Transform t)
        {
            for (int i = 0; i < 4 && t != null; i++, t = t.parent) if (t.name.StartsWith("Lamppost", System.StringComparison.Ordinal)) return true;
            return false;
        }

        void Start()
        {
            var glows = new List<Renderer>();
            foreach (GameObject root in gameObject.scene.GetRootGameObjects())
                foreach (MeshRenderer r in root.GetComponentsInChildren<MeshRenderer>())
                {
                    if (r.name == "Glow") glows.Add(r);
                    else if (IsLamp(r.transform) && PoleGuard.Slender(r.bounds)) _posts.Add(new Post { R = r, B = r.bounds, Shadow = r.shadowCastingMode });
                }
            foreach (Post p in _posts)
                foreach (Renderer g in glows)
                    if (Mathf.Abs(g.bounds.center.x - p.B.center.x) < 0.6f && Mathf.Abs(g.bounds.center.z - p.B.center.z) < 0.6f) p.Glows.Add(g);
        }

        static void Set(Post p, bool hide)
        {
            if (p.Hidden == hide || p.R == null) return;
            p.Hidden = hide;
            if (p.Shadow == ShadowCastingMode.Off) p.R.forceRenderingOff = hide;
            else p.R.shadowCastingMode = hide ? ShadowCastingMode.ShadowsOnly : p.Shadow;
            foreach (Renderer g in p.Glows) if (g != null) g.forceRenderingOff = hide;
        }

        void LateUpdate()
        {
            if (_follow == null)
            {
                if (Time.unscaledTime < _nextLook) return;   // PREP27: no search every frame
                _nextLook = Time.unscaledTime + 0.5f;
                _follow = FindFirstObjectByType<FollowCamera>(); if (_follow == null) return; _cam = null;
            }
            if (_cam == null) _cam = _follow.GetComponent<Camera>();
            if (_cam == null || _follow.target == null) return;
            if (!On || _follow.frozen) { for (int i = 0; i < _posts.Count; i++) Set(_posts[i], false); return; }
            Matrix4x4 vp = _cam.projectionMatrix * _cam.worldToCameraMatrix;
            Vector3 who = _follow.target.position;
            for (int i = 0; i < _posts.Count; i++) Set(_posts[i], PoleGuard.Blocks(_posts[i].B, vp, who, _posts[i].Hidden));
        }

        void OnDisable() { for (int i = 0; i < _posts.Count; i++) Set(_posts[i], false); }
    }
}
