using UnityEngine;
using UnityEngine.SceneManagement;

namespace WorldTour.World.Bake22
{
    /// <summary>
    /// POL34: every other stone of the oven's arch is painted salmon, and beside the lit oven they read as bright orange blocks. When the bakery loads they take the
    /// pale stone of the oven's lips, so the arch reads as brick and stone (the darker brick was tried: beside the lit oven it read as black holes). The arch is the
    /// only lightmapped salmon mesh in the room (Bake22Dress). Nothing in the scene or the assets changes. Off: false.
    /// </summary>
    public static class OvenArch
    {
        public static bool On = true;
        public const string Scene = "Bake22", Salmon = "d1_bake22_Room_d1_bake_coral_lm";
        static readonly string[] Bricks = { "d1_bake22_Room_d1_bake_stone_lm", "d1_bake22_Room_d1_bake_brick_lm" };   // first choice first

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Hook() { SceneManager.sceneLoaded -= Loaded; SceneManager.sceneLoaded += Loaded; }

        static void Loaded(UnityEngine.SceneManagement.Scene s, LoadSceneMode mode) { if (On && s.name == Scene) Tone(s.GetRootGameObjects()); }

        /// <summary>True when the salmon stones were given the stone's (or else the brick's) material.</summary>
        public static bool Tone(GameObject[] roots)
        {
            Renderer salmon = null, brick = null; int rank = Bricks.Length;
            foreach (GameObject root in roots)
                foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
                {
                    if (r.name == Salmon) salmon = r;
                    for (int i = 0; i < rank; i++) if (r.name == Bricks[i]) { brick = r; rank = i; break; }
                }
            if (salmon == null || brick == null || brick.sharedMaterial == null) return false;
            salmon.sharedMaterial = brick.sharedMaterial;
            return true;
        }
    }
}
