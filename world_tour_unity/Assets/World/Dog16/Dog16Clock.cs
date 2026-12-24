namespace WorldTour.World.Dog16
{
    /// <summary>
    /// CR2: the buzzer and the timed agility walk stand still while the "turn your iPad" card is up, and do not count the time the page was hidden or asleep
    /// (the game's frames stop then, so it shows up as one long gap). Off with <see cref="On"/>.
    /// </summary>
    public static class Dog16Clock
    {
        public static bool On = true;
        /// <summary>A frame longer than this was not played.</summary>
        public const float LongGap = 1f;

        /// <summary>How much of the last <paramref name="gap"/> seconds the timers must not count.</summary>
        public static float Held(float gap, bool turnCard)
        {
            if (!On) return 0f;
            return turnCard || gap > LongGap ? gap : 0f;
        }
    }
}
