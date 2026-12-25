using UnityEngine;
using UnityEngine.SceneManagement;

namespace WorldTour.World
{
    /// <summary>
    /// POL31: the four garlands across the street sagged to the height of the lens (2.7 to 2.9 m), so one beside her showed as a cut-off green end with a huge
    /// bulb (by the music shop, by the furniture shop). They are drawn nearly straight between their posts (lowest 3.5 m). Part of the merged mesh
    /// StringXmas_Street; once when the Christmas scene loads. Off: <see cref="On"/> = false.
    /// </summary>
    public static class CrossGarlandLift
    {
        public static bool On = true;
        public const float Height = 3.6f, OldSag = 0.9f, NewSag = 0.1f;
        const float North = 16.7f, South = 8.6f;
        static readonly float[] NorthX = { -48f, -36f, -24f, -12f }, SouthX = { -46f, -38f, -22f, -14f };

        /// <summary>For GarlandGuard: the sag of a garland across the street.</summary>
        public static float Sag(float usual) { return On ? NewSag : usual; }

        static bool On4(Vector3 p, out float k)
        {
            k = 0f;
            if (p.z <= 8.75f || p.z >= 16.55f) return false;
            float t = (North - p.z) / (North - South);
            float line = Height - OldSag * 4f * t * (1f - t);
            float u = Mathf.InverseLerp(0.05f, 0.95f, t);   // no lift at the very ends, where the bows are: they stay whole
            k = 4f * u * (1f - u);
            if (p.y < line - 0.45f || p.y > line + 0.35f) return false;
            for (int s = 0; s < NorthX.Length; s++)
                if (Mathf.Abs(p.x - Mathf.Lerp(NorthX[s], SouthX[s], t)) < 0.4f) return true;
            return false;
        }

        /// <summary>Raises the four spans' vertices; 0 when already raised.</summary>
        public static int Lift(Vector3[] v)
        {
            bool low = false;
            for (int i = 0; i < v.Length && !low; i++) low = v[i].z > 12f && v[i].z < 13.3f && v[i].y < 3f && On4(v[i], out _);
            if (!low) return 0;
            int n = 0;
            for (int i = 0; i < v.Length; i++)
                if (On4(v[i], out float k)) { v[i].y += (OldSag - NewSag) * k; n++; }
            return n;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Hook() { SceneManager.sceneLoaded -= OnLoaded; SceneManager.sceneLoaded += OnLoaded; }

        static void OnLoaded(Scene scene, LoadSceneMode mode)
        {
            if (!On || scene.name != "Hub12_Xmas") return;
            foreach (GameObject root in scene.GetRootGameObjects())
                foreach (MeshFilter f in root.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (f.name != "StringXmas_Street" || f.sharedMesh == null || !f.sharedMesh.isReadable) continue;
                    Mesh m = f.sharedMesh;
                    Vector3[] v = m.vertices;
                    int n = Lift(v);
                    if (n > 0)
                    {
                        if (Application.isEditor) m = f.sharedMesh = Object.Instantiate(m);
                        m.vertices = v; m.RecalculateBounds();
                    }
                    Debug.Log("WT_POL31_CROSS verts=" + n);
                }
        }
    }
}
