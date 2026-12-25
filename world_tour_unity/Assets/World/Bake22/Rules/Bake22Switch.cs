using UnityEngine;

namespace WorldTour.World.Bake22
{
    /// <summary>BAKE22: THE SWITCH as the player sees it. Off unless the build put <see cref="Bake22Set"/> in its preloaded assets: then no bakery code runs, the hub is untouched, no bundle is asked for and the save key is never written.</summary>
    public static class Bake22Switch
    {
        public static bool On { get; private set; }
        public static Bake22Set Set { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { On = false; Set = null; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Refind()
        {
            if (Application.isEditor) return;
            var all = Resources.FindObjectsOfTypeAll<Bake22Set>();
            if (all.Length > 0) { Use(true, all[0]); PlaceBundles.TransitionFirst = true; PlaceBundles.UnloadAfterScene = true; }
        }

        public static void Use(bool on, Bake22Set set) { On = on; if (set != null) { Set = set; BakeText.Approved = set.text; } }
    }
}
