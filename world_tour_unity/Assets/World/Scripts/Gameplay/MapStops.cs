using System;

namespace WorldTour.World.Gameplay
{
    /// <summary>
    /// Stage 15G: one extra stop on the hub's tour map card that a switched feature (the steampunk place) registers at run time. Nothing is registered with the switch off,
    /// so the card is exactly as before. The Gameplay assembly does not know the feature: it only shows the button and calls <see cref="Go"/>.
    /// </summary>
    public static class MapStops
    {
        /// <summary>The button text, e.g. "go: Brasswick". Null or empty: no extra stop.</summary>
        public static string Label;
        /// <summary>Runs when she takes the stop (the feature's own door).</summary>
        public static Action Go;
        public static bool Has { get { return !string.IsNullOrEmpty(Label) && Go != null; } }

        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { Label = null; Go = null; }
    }
}
