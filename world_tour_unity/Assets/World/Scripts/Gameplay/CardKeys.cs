using System;
using UnityEngine;

namespace WorldTour.World.Gameplay
{
    /// <summary>
    /// CR1: two things a card may ask of its keyboard keys.
    /// Typing: while it answers true the card's own keys (E, Space, Enter, arrows, Tab, Escape) do nothing, so the letters of a typed answer never press a button.
    /// StayOnEscape: said just before a question card opens; Escape then does not press that card's last button (a hint, "show answer", "later").
    /// Clicks and taps are never touched. Off with <see cref="On"/>.
    /// </summary>
    public static class CardKeys
    {
        public static bool On = true;
        public static Func<bool> Typing;
        static bool s_Next, s_Stay;

        public static bool Held { get { return On && Typing != null && Typing(); } }
        public static bool StayOpen { get { return On && s_Stay; } }
        /// <summary>The next card that opens ignores Escape.</summary>
        public static void StayOnEscape() { s_Next = true; }
        /// <summary>WorldUi: a card has opened.</summary>
        public static void Opened() { s_Stay = s_Next; s_Next = false; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Reset() { Typing = null; s_Next = false; s_Stay = false; }
    }
}
