using WorldTour.Game.Util;

namespace WorldTour.World.Gremlins13
{
    /// <summary>
    /// Stage 13 (BATTLE13): today on the player's clock, as the daily respawn sees it. The test hook "day:+1" moves it forward a day at a time (<see cref="Offset"/>), so a browser test can
    /// bring a cleared spot back without waiting for midnight. Never moved in the game itself.
    /// </summary>
    public static class Gremlins13Clock
    {
        public static int Offset;
        /// <summary>Tests: a fixed day instead of the clock (null = the clock).</summary>
        public static string Fixed;

        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Offset = 0; Fixed = null; }

        public static string Today()
        {
            string t = Fixed ?? LocalClock.TodayIso();
            return Offset == 0 ? t : Gremlins13Rules.AddDays(t, Offset);
        }
    }
}
