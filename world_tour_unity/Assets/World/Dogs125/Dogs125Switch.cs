using UnityEngine;

namespace WorldTour.World.Dogs125
{
    /// <summary>
    /// Stage 12.5 (DOGS): THE SWITCH, as the player sees it. Off unless the build put <see cref="Dogs125Set"/> in its preloaded assets (BuildWeb.Dogs125Default, -dogs125 on|off), so with the word "off"
    /// none of the dog code runs, dogs125.json is never read, and the game is exactly today's.
    /// </summary>
    public static class Dogs125Switch
    {
        public static bool On { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { On = false; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Refind() { if (!Application.isEditor && Resources.FindObjectsOfTypeAll<Dogs125Set>().Length > 0) On = true; }

        public static void Use(bool on) { On = on; }
    }
}
