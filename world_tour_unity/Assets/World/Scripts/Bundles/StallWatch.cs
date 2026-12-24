namespace WorldTour.World
{
    /// <summary>
    /// CR2: a place download that stops moving is given up, so the retry card shows instead of a loading card for ever.
    /// Feed it the bytes so far each frame. Time the page was asleep does not count (a frame counts for half a second at most). Off with <see cref="On"/>.
    /// </summary>
    public sealed class StallWatch
    {
        public static bool On = true;
        /// <summary>No new bytes for this long, after some had come.</summary>
        public static float Seconds = 30f;
        /// <summary>No byte at all for this long (longer, in case the browser reports nothing until the end).</summary>
        public static float FirstSeconds = 90f;

        double _last;
        float _idle;
        bool _moved;

        public bool Stalled(double soFar, float frameSeconds)
        {
            if (!On) return false;
            if (soFar > _last) { _last = soFar; _idle = 0f; _moved = true; return false; }
            _idle += frameSeconds > 0.5f ? 0.5f : frameSeconds;
            return _idle >= (_moved ? Seconds : FirstSeconds);
        }
    }
}
