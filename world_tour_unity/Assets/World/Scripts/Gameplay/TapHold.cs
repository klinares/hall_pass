using UnityEngine;

namespace WorldTour.World.Gameplay
{
    /// <summary>
    /// CR2: one button of a card that has just opened does not listen for a short moment, so the second tap of a double tap cannot press it.
    /// Used for "later" on Brasswick's "good!" card (it drops the round's coins). The other buttons answer at once. Off with <see cref="On"/>.
    /// </summary>
    public static class TapHold
    {
        public static bool On = true;
        public const float Seconds = 0.7f;
        static string s_Label;
        static float s_Until;

        /// <summary>Said just before the card opens; <paramref name="label"/> is the button's text as the card shows it.</summary>
        public static void Hold(string label, float now) { s_Label = label; s_Until = now + Seconds; }
        public static bool Blocks(string label, float now) { return On && s_Label != null && label == s_Label && now < s_Until; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Reset() { s_Label = null; s_Until = 0f; }
    }
}
