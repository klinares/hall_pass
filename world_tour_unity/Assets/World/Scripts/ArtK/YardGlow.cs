using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace WorldTour.World
{
    /// <summary>
    /// ART-K: the Gear Works yard was very dark. Two soft patches multiply what is behind them (the ground round the machine, and the face of the machine):
    /// scene * (1 + colour), so brick and cobbles keep their texture. No light, no texture, two draw calls. Off: <see cref="On"/> = false.
    /// </summary>
    public sealed class YardGlow : MonoBehaviour
    {
        public static bool On = true;
        /// <summary>Strength at the middle: 0.7 red means 1.7 times as bright there.</summary>
        public static readonly Color Warm = new Color(0.75f, 0.52f, 0.30f, 1f);
        public const float GroundRadius = 5.5f, FaceHalfWidth = 4.2f, FaceHalfHeight = 2.6f, FaceOut = 0.35f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Hook() { SceneManager.sceneLoaded -= OnLoaded; SceneManager.sceneLoaded += OnLoaded; }
        static void OnLoaded(Scene s, LoadSceneMode mode)
        {
            if (!On || s.name != "Steam15") return;
            var go = new GameObject("YardGlow");
            SceneManager.MoveGameObjectToScene(go, s);
            go.AddComponent<YardGlow>();
        }

        /// <summary>A soft oval in the plane of the two half axes: full in the middle, 0.7 at 0.6 of the way, nothing at the rim.</summary>
        public static void Oval(Vector3 right, Vector3 up, Color c, out Vector3[] verts, out Color[] colors, out int[] tris)
        {
            const int n = 20;
            verts = new Vector3[1 + 2 * n]; colors = new Color[verts.Length]; tris = new int[n * 9];
            colors[0] = c;
            for (int k = 0; k < n; k++)
            {
                float a = k * 2f * Mathf.PI / n;
                Vector3 d = right * Mathf.Cos(a) + up * Mathf.Sin(a);
                verts[1 + k] = d * 0.6f; verts[1 + n + k] = d;
                colors[1 + k] = new Color(c.r, c.g, c.b, 0.7f); colors[1 + n + k] = new Color(c.r, c.g, c.b, 0f);
                int j = (k + 1) % n, t = k * 9;
                tris[t] = 0; tris[t + 1] = 1 + k; tris[t + 2] = 1 + j;
                tris[t + 3] = 1 + k; tris[t + 4] = 1 + n + k; tris[t + 5] = 1 + n + j;
                tris[t + 6] = 1 + k; tris[t + 7] = 1 + n + j; tris[t + 8] = 1 + j;
            }
        }

        Material _mat;
        readonly List<Mesh> _meshes = new List<Mesh>();
        float _nextLook;

        void Patch(string name, Vector3 at, Vector3 right, Vector3 up)
        {
            Vector3[] v; Color[] c; int[] t;
            Oval(right, up, Warm, out v, out c, out t);
            var uv = new Vector2[v.Length];
            for (int i = 0; i < uv.Length; i++) uv[i] = new Vector2(0.5f, 0.5f);
            var mesh = new Mesh { name = name, vertices = v, colors = c, uv = uv, triangles = t };
            _meshes.Add(mesh);
            var go = new GameObject(name);
            go.transform.SetParent(transform, false); go.transform.position = at;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = _mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
        }

        void Update()
        {
            if (_mat != null || Time.unscaledTime < _nextLook) return;
            _nextLook = Time.unscaledTime + 0.5f;
            GameObject frame = GameObject.Find("GearFrame");   // Steam15GearWorld makes it at run time
            if (frame == null) return;
            Material src = Resources.Load<Material>("WorldGfx/gfx_particle_chip");
            if (src == null) { enabled = false; return; }
            _mat = new Material(src) { name = "artk_glow (runtime)" };
            _mat.SetFloat("_Shape", 2f); _mat.SetFloat("_Boost", 1f);
            _mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.DstColor); _mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
            Transform f = frame.transform;
            Patch("YardGlow_ground", f.position + f.forward * 2.2f + Vector3.up * 0.06f, f.right * GroundRadius, f.forward * GroundRadius);
            Patch("YardGlow_face", f.position + Vector3.up * 2.2f + f.forward * FaceOut, f.right * FaceHalfWidth, Vector3.up * FaceHalfHeight);
        }

        void OnDestroy() { if (_mat != null) Destroy(_mat); foreach (Mesh m in _meshes) Destroy(m); }
    }
}
