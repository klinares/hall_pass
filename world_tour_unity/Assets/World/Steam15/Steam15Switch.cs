using UnityEngine;

namespace WorldTour.World.Steam15
{
    /// <summary>
    /// Stage 15B: THE SWITCH read at run time. A world build carries <see cref="Steam15Set"/> in its preloaded assets only when BuildWeb.Steam15Default (or -steam15 on) is "on"; its OnEnable turns
    /// <see cref="On"/> true. Off (the default): no asset, nothing here runs, no place bundle is asked for.
    /// </summary>
    public static class Steam15Switch
    {
        public static bool On { get; internal set; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { On = false; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Refind() { if (!Application.isEditor && Resources.FindObjectsOfTypeAll<Steam15Set>().Length > 0) { On = true; PlaceBundles.TransitionFirst = true; PlaceBundles.UnloadAfterScene = true; } }   // box 2: Steam15 loads through the transition scene and drops its bundle at once; other places are untouched
    }
}
