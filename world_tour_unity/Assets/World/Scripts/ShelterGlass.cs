using UnityEngine;
using UnityEngine.SceneManagement;

namespace WorldTour.World
{
    /// <summary>
    /// ART-J: the hub's bus shelter pane showed as a flat tan slab across the view (warm night glow on a big sheet). The pane's renderer gets a much clearer,
    /// almost unlit look through a property block (no material asset is touched). The renderer is the plaza's merged glass, so any other plaza pane changes with it.
    /// Off: <see cref="On"/> = false before the hub loads.
    /// </summary>
    public static class ShelterGlass
    {
        public static bool On = true;
        /// <summary>World centre of the shelter's glass (Town12Builder.Shelter at (26, 0, 7.6), yaw 180).</summary>
        public static readonly Vector3 PaneCentre = new Vector3(26f, 1.4f, 6.98f);
        public static readonly Color Clear = new Color(0.75f, 0.82f, 0.9f, 0.09f);
        public static readonly Color Glow = new Color(0.05f, 0.035f, 0.015f, 1f);

        public static bool Matches(string material, Bounds b) { return material != null && material.StartsWith("t12_glass_shop", System.StringComparison.Ordinal) && b.Contains(PaneCentre); }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Hook() { SceneManager.sceneLoaded -= OnLoaded; SceneManager.sceneLoaded += OnLoaded; }
        static void OnLoaded(Scene s, LoadSceneMode mode) { if (On && s.name == "Hub12") Apply(s); }

        /// <summary>
        /// A renderer with a property block on an instancing material is drawn with the instanced shader variant, which nothing else needs: the browser built it the first
        /// time the pane came into view (a 150 ms frame when the first battle opened). Without instancing it uses the variant every other glass uses. Both the day and the
        /// night glass, because the time of day swaps them.
        /// </summary>
        static void NoInstancing()
        {
            foreach (Material m in Resources.FindObjectsOfTypeAll<Material>())
                if (m != null && m.enableInstancing && m.name.StartsWith("t12_glass_shop", System.StringComparison.Ordinal)) m.enableInstancing = false;
        }

        /// <summary>Returns how many renderers were changed.</summary>
        public static int Apply(Scene s)
        {
            int n = 0;
            var block = new MaterialPropertyBlock();
            NoInstancing();
            foreach (GameObject root in s.GetRootGameObjects())
                foreach (MeshRenderer r in root.GetComponentsInChildren<MeshRenderer>(true))
                {
                    Material m = r.sharedMaterial;
                    if (m == null || !Matches(m.name, r.bounds)) continue;
                    r.GetPropertyBlock(block);
                    block.SetColor("_BaseColor", Clear);
                    block.SetColor("_EmissionColor", Glow);
                    block.SetFloat("_Smoothness", 0.6f);
                    r.SetPropertyBlock(block);
                    n++;
                }
            return n;
        }
    }
}
