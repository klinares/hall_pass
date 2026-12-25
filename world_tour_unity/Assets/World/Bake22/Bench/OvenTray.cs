using System.Collections.Generic;
using UnityEngine;

namespace WorldTour.World.Bake22.Bench
{
    /// <summary>
    /// POL33: the oven shows as many pieces as the tray really holds (at most <see cref="Max"/>; a macaron piece is its two shells). The count is what the
    /// steps before cut or shaped, as BakeRules.Pieces reads it. Every piece shares the one cached mesh. Off: <see cref="On"/> = false (one, as before).
    /// </summary>
    public static class OvenTray
    {
        public static bool On = true;
        public const int Max = 8, MaxRows = 3;
        public const float Wide = 0.55f, Deep = 0.37f, Fill = 0.92f, Height = 0.02f;

        static string s_id = "";
        static int s_shaped, s_cut;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Reset() { s_id = ""; s_shaped = 0; s_cut = 0; }

        /// <summary>Every step that begins is noted (BakeSession.Enter). Measuring starts a new bake.</summary>
        public static void Note(StepSpec spec)
        {
            if (spec.RecipeId != s_id || spec.Kind == StepKind.Measure) { Reset(); s_id = spec.RecipeId; }
            if (spec.Kind == StepKind.Shape) s_shaped = spec.Count;
            else if (spec.Kind == StepKind.Cut) s_cut = spec.Count;
        }

        public static int Count(string recipe)
        {
            if (recipe != s_id) return 1;
            int n = s_shaped > 0 ? s_shaped : s_cut;
            if (recipe == "macaron") n /= 2;
            return Mathf.Clamp(n, 1, Max);
        }

        /// <summary>The columns, rows and piece scale that show <paramref name="n"/> pieces of <paramref name="w"/> by <paramref name="d"/> largest on the tray.</summary>
        public static float Grid(int n, float w, float d, out int cols, out int rows)
        {
            float best = 0f; cols = n; rows = 1;
            for (int r = 1; r <= Mathf.Min(n, MaxRows); r++)
            {
                int c = (n + r - 1) / r;
                float s = Fill * Mathf.Min(Wide / c / Mathf.Max(1e-4f, w), Deep / r / Mathf.Max(1e-4f, d));
                if (s > best) { best = s; cols = c; rows = r; }
            }
            return best;
        }

        /// <summary>The middle of cell <paramref name="i"/>; a short last row is centred.</summary>
        public static Vector3 Cell(int i, int n, int cols, int rows)
        {
            int row = i / cols, inRow = Mathf.Min(cols, n - row * cols);
            return new Vector3((i % cols - (inRow - 1) * 0.5f) * (Wide / cols), Height, ((rows - 1) * 0.5f - row) * (Deep / rows));
        }

        /// <summary>Puts the other pieces beside the first one (already on the tray). The answer is every pastry, the first included.</summary>
        public static List<GameObject> Lay(BenchRig rig, string recipe, string mesh, string look, Transform shelf, Transform first, GameObject pastry)
        {
            var all = new List<GameObject> { pastry };
            int n = On ? Count(recipe) : 1;
            if (n < 2) return all;
            var holders = new List<Transform> { first };
            for (int i = 1; i < n; i++)
            {
                GameObject one;
                holders.Add(rig.Pastry(mesh, look, 0f, shelf, out one));
                all.Add(one);
            }
            first.localScale = Vector3.one; first.localRotation = Quaternion.identity; first.localPosition = Vector3.zero;
            Bounds b = BenchRig.LocalBounds(first, first);
            int cols, rows;
            float s = Grid(n, b.size.x, b.size.z, out cols, out rows);
            for (int i = 0; i < n; i++)
            {
                holders[i].localScale = Vector3.one * s;
                holders[i].localRotation = Quaternion.identity;
                holders[i].localPosition = Cell(i, n, cols, rows) - new Vector3(b.center.x, b.center.y - b.extents.y, b.center.z) * s;
            }
            return all;
        }

        public static void SetBake(IBakeMeshes meshes, List<GameObject> pastries, float bake)
        {
            if (meshes == null || pastries == null) return;
            foreach (GameObject p in pastries) meshes.SetBake(p, bake);
        }
    }
}
