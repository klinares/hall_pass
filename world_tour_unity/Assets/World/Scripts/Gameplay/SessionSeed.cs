using System;

namespace WorldTour.World.Gameplay
{
    /// <summary>BUILD26: where the activities' round counters begin after a page load. In normal play a changing value, so a first visit does not repeat the same questions and
    /// button order after every reload; on a ?wt_test page 0, as before, so the tests stay repeatable. Nothing saved depends on it.</summary>
    public static class SessionSeed
    {
        public const int Span = 100000;   // small enough that the callers' multiplications stay inside an int
        static int? s_Value;

        public static int Start
        {
            get
            {
                if (WorldGame.TestMode) return 0;
                if (s_Value == null) s_Value = From(DateTime.UtcNow.Ticks);
                return s_Value.Value;
            }
        }

        public static int From(long ticks) { return (int)((ticks / TimeSpan.TicksPerMillisecond) % Span); }
    }
}
