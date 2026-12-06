using System;

namespace WorldTour.World.Gameplay
{
    /// <summary>
    /// Stage 13 (BATTLE13): the one seam between WorldGame (WorldTour.World.Gameplay, which the gremlin assembly references) and the stage 13 gremlin code
    /// (WorldTour.World.Gremlins13). The gremlin code sets <see cref="TestHook"/> when it starts; WorldGame.TestGrem13 calls <see cref="Test"/>. Nothing else crosses.
    /// </summary>
    public static class Gremlin13Bridge
    {
        /// <summary>Set by Gremlins13Hunt: runs one test command ("reset", "spot:coffee:1", "boss:club", "day:+1", "where"). Null until the gremlin code has started (and always null with the switch off).</summary>
        public static Func<string, bool> TestHook;

        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { TestHook = null; }

        public static bool Test(string cmd)
        {
            Func<string, bool> h = TestHook;
            return h != null && h(cmd ?? "");
        }
    }
}
