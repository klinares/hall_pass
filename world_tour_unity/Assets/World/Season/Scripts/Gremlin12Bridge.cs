using System;

namespace WorldTour.World
{
    /// <summary>
    /// Stage 12X gremlins (GREMCODE): the one seam between WorldGame (WorldTour.World.Gameplay, which the gremlin assembly references) and the gremlin code
    /// (WorldTour.World.Season.Gremlins). The gremlin assembly sets <see cref="TestHook"/> when it starts; WorldGame.TestGrem calls <see cref="Test"/>. Nothing else crosses.
    /// </summary>
    public static class Gremlin12Bridge
    {
        /// <summary>Set by Gremlin12Hunt: runs one test command ("reset", "all", "spot:3", "where"). Null until the gremlin code has started.</summary>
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
