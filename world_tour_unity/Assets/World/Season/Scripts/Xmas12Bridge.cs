using System;

namespace WorldTour.World
{
    /// <summary>
    /// Stage 12X.2 (XMASHOME): the seam between WorldGame (WorldTour.World.Gameplay, which the gift assembly references) and the Christmas gift code (WorldTour.World.Season.Gift).
    /// The gift assembly sets <see cref="TestHook"/> when it starts; WorldGame.TestXmas calls <see cref="Test"/>. Nothing else crosses.
    /// </summary>
    public static class Xmas12Bridge
    {
        /// <summary>Set by Xmas12Gift: runs one test command ("gift:reset", "gift:where", "gift:spot", "buy:hat:santa"). Null until the gift code has started.</summary>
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
