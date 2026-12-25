using UnityEngine;
using UnityEngine.SceneManagement;

namespace WorldTour.World
{
    /// <summary>
    /// POL31: the bakery's street window at Christmas. The street garland that hangs across it (the span between the lamps at x -12 and 0, part of the one merged
    /// mesh StringXmas_Street) is drawn nearly straight, so it passes above the pastries; the two little trees on the bakery's sill (parts of Xmas_Bakery and
    /// StringXmas_Bakery) are folded to nothing. Once when the Christmas scene loads; the vertices are told apart by where they are. The other shops are not
    /// touched. Off: <see cref="On"/> = false.
    /// </summary>
    public static class ShopWindowClear
    {
        public static bool On = true;
        public const float West = -12f, East = 0f, Height = 3.35f, OldSag = 0.8f, NewSag = 0.2f;
        /// <summary>Xmas12Builder's two sill trees at the bakery.</summary>
        static readonly float[] Trees = { -8.11f, -5.72f };

        /// <summary>For GarlandGuard: the sag of the north garland between these two lamps.</summary>
        public static float Sag(float west, float east, float usual) { return On && Mathf.Abs(west - West) < 0.6f && Mathf.Abs(east - East) < 0.6f ? NewSag : usual; }

        /// <summary>Raises the span's vertices; 0 when it is already raised (the mesh stays loaded between visits to the hub).</summary>
        public static int Lift(Vector3[] v)
        {
            bool low = false;
            for (int i = 0; i < v.Length && !low; i++) low = v[i].x > -7f && v[i].x < -5f && v[i].z > 16.45f && v[i].z < 17f && v[i].y < 2.75f;
            if (!low) return 0;
            int n = 0;
            for (int i = 0; i < v.Length; i++)
            {
                Vector3 p = v[i];
                if (p.x <= West || p.x >= East || p.z <= 16.45f || p.z >= 17f) continue;
                float u = (p.x - West) / (East - West), k = 4f * u * (1f - u), line = Height - OldSag * k;
                if (p.y < line - 0.45f || p.y > line + 0.3f) continue;
                p.y += (OldSag - NewSag) * k; v[i] = p; n++;
            }
            return n;
        }

        /// <summary>Folds the two sill trees (and their lights) to a point inside the sill.</summary>
        public static int DropTrees(Vector3[] v)
        {
            int n = 0;
            for (int i = 0; i < v.Length; i++)
            {
                Vector3 p = v[i];
                if (p.y < 0.97f || p.y > 1.75f || p.z < 21.28f || p.z > 21.75f) continue;
                foreach (float x in Trees)
                    if (Mathf.Abs(p.x - x) < 0.25f) { v[i] = new Vector3(x, 0.985f, 21.5f); n++; break; }
            }
            return n;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Hook() { SceneManager.sceneLoaded -= OnLoaded; SceneManager.sceneLoaded += OnLoaded; }

        static void OnLoaded(Scene scene, LoadSceneMode mode)
        {
            if (!On || scene.name != "Hub12_Xmas") return;
            int garland = 0, trees = 0;
            foreach (GameObject root in scene.GetRootGameObjects())
                foreach (MeshFilter f in root.GetComponentsInChildren<MeshFilter>(true))
                {
                    bool street = f.name == "StringXmas_Street", shop = f.name == "Xmas_Bakery" || f.name == "StringXmas_Bakery";
                    if (!street && !shop) continue;
                    Mesh m = f.sharedMesh;
                    if (m == null || !m.isReadable) continue;
                    Vector3[] v = m.vertices;
                    int n = street ? Lift(v) : DropTrees(v);
                    if (n == 0) continue;
                    if (Application.isEditor) m = f.sharedMesh = Object.Instantiate(m);   // the editor's asset stays as it is
                    m.vertices = v; m.RecalculateBounds();
                    if (street) garland += n; else trees += n;
                }
            Debug.Log("WT_POL31_WINDOW garland=" + garland + " trees=" + trees);
        }
    }
}
