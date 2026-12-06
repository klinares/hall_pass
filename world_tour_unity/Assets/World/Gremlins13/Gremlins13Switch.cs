using UnityEngine;

namespace WorldTour.World.Gremlins13
{
    /// <summary>
    /// Stage 13 (BATTLE13): THE SWITCH, as the player sees it. Off unless the build put <see cref="Gremlins13Set"/> in its preloaded assets (BuildWeb.Gremlins13Default, -gremlins13 on|off),
    /// so with the word "off" none of the stage 13 code ever runs and the game is exactly today's, the Christmas hunt included.
    /// </summary>
    public static class Gremlins13Switch
    {
        public static bool On { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { On = false; }

        /// <summary>The set asset's OnEnable can run before the registration reset above, so once more before the first scene: a set found in memory means on (player only).</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Refind() { if (!Application.isEditor && Resources.FindObjectsOfTypeAll<Gremlins13Set>().Length > 0) On = true; }

        /// <summary>The set asset's OnEnable (player builds only) and the edit-mode tests.</summary>
        public static void Use(bool on) { On = on; }
    }
}
