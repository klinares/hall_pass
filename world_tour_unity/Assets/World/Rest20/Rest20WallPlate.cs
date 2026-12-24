using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace WorldTour.World.Rest20
{
    /// <summary>
    /// ART-J: the clock by the cafe till stood at one fixed time next to questions about times, so it could mislead. Its hands are part of the room's merged
    /// mesh, so a cream plate with a coffee cup is laid over the face: the brass ring stays and there is no time to read. No words. Off: <see cref="On"/> = false.
    /// </summary>
    public static class Rest20WallPlate
    {
        public static bool On = true;
        /// <summary>The clock's centre (Rest20Dress.Till: WallClock at (5.94, 3.3, -3.6), facing -x).</summary>
        public static readonly Vector3 Centre = new Vector3(5.94f, 3.3f, -3.6f);
        public const float Radius = 0.288f;
        /// <summary>The hands' front face is at x 5.905; the plate and the cup lie in front of it.</summary>
        public const float PlateX = 5.900f, CupX = 5.896f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Hook() { SceneManager.sceneLoaded -= OnLoaded; SceneManager.sceneLoaded += OnLoaded; }
        static void OnLoaded(Scene s, LoadSceneMode mode) { if (On && s.name == "Rest20") Apply(s); }

        static Material Find(Scene s, params string[] names)
        {
            foreach (string name in names)
                foreach (GameObject root in s.GetRootGameObjects())
                    foreach (MeshRenderer r in root.GetComponentsInChildren<MeshRenderer>(true))
                        foreach (Material m in r.sharedMaterials)
                            if (m != null && m.name == name) return m;
            return null;
        }

        /// <summary>Puts the plate up; null when the room's materials are not there (then nothing changes).</summary>
        public static GameObject Apply(Scene s)
        {
            Material paper = Find(s, "d1_paper"), ink = Find(s, "d1_terracotta", "d1_black");
            if (paper == null || ink == null) return null;
            var root = new GameObject("Rest20WallPlate");
            SceneManager.MoveGameObjectToScene(root, s);
            Part(root.transform, "plate", Plate(), paper);
            Part(root.transform, "cup", Cup(), ink);
            return root;
        }

        static void Part(Transform parent, string name, Mesh mesh, Material m)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off;
        }

        // flat shapes facing -x: u is to the viewer's right (world -z), v is up; corners and fan go clockwise as seen
        static Vector3 P(float x, float u, float v) { return new Vector3(x, Centre.y + v, Centre.z - u); }

        public static Mesh Plate()
        {
            const int N = 40;
            var v = new List<Vector3> { P(PlateX, 0f, 0f) };
            var t = new List<int>();
            for (int i = 0; i < N; i++)
            {
                float a = i * Mathf.PI * 2f / N;
                v.Add(P(PlateX, Radius * Mathf.Sin(a), Radius * Mathf.Cos(a)));
                t.Add(0); t.Add(1 + i); t.Add(1 + (i + 1) % N);
            }
            return Make("rest20_plate", v, t);
        }

        public static Mesh Cup()
        {
            var v = new List<Vector3>(); var t = new List<int>();
            void Quad(float u0, float v0, float u1, float v1, float u2, float v2, float u3, float v3)
            {
                int b = v.Count;
                v.Add(P(CupX, u0, v0)); v.Add(P(CupX, u1, v1)); v.Add(P(CupX, u2, v2)); v.Add(P(CupX, u3, v3));
                t.Add(b); t.Add(b + 1); t.Add(b + 2); t.Add(b); t.Add(b + 2); t.Add(b + 3);
            }
            void Rect(float a, float b, float c, float d) { Quad(a, b, a, d, c, d, c, b); }   // left, bottom, right, top
            Quad(-0.085f, -0.10f, -0.115f, 0.035f, 0.075f, 0.035f, 0.045f, -0.10f);   // the cup
            Rect(0.085f, 0.000f, 0.140f, 0.022f); Rect(0.120f, -0.060f, 0.140f, 0.000f); Rect(0.065f, -0.060f, 0.120f, -0.040f);   // its handle
            Rect(-0.145f, -0.135f, 0.105f, -0.113f);   // the saucer
            foreach (float u in new[] { -0.065f, 0.025f })
            {
                Quad(u, 0.065f, u + 0.025f, 0.110f, u + 0.043f, 0.110f, u + 0.018f, 0.065f);   // steam
                Quad(u + 0.025f, 0.110f, u, 0.155f, u + 0.018f, 0.155f, u + 0.043f, 0.110f);
            }
            return Make("rest20_cup", v, t);
        }

        static Mesh Make(string name, List<Vector3> v, List<int> t)
        {
            var m = new Mesh { name = name };
            m.SetVertices(v); m.SetTriangles(t, 0);
            var n = new Vector3[v.Count]; var uv = new Vector2[v.Count];
            for (int i = 0; i < n.Length; i++) { n[i] = Vector3.left; uv[i] = new Vector2(-v[i].z, v[i].y); }
            m.normals = n; m.uv = uv;
            m.RecalculateBounds(); m.RecalculateTangents();
            return m;
        }
    }
}
