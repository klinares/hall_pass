using UnityEngine;

namespace WorldTour.Game.Ui
{
    /// <summary>
    /// ART-B: keyboard words on a touch device. <see cref="Touch"/> is a copy of the world's touch flag (TouchMode.On, set once by WorldGame after TouchMode.Init; the Game assembly cannot see TouchMode).
    /// Every helper only REMOVES keyboard words (the "[1]" keycap, a "(F2)" key hint); none adds or rewords a word. With touch false each helper returns exactly what the game showed before.
    /// </summary>
    public static class TouchWords
    {
        /// <summary>True while the touch layer is on (a touch tablet, or touch=on in the URL).</summary>
        public static bool Touch;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { Touch = false; }

        /// <summary>The number key that picks an answer button, small and grey before its label. Empty on touch (and for n of 0 or less).</summary>
        public static string KeyChip(int n, bool touch)
        {
            if (touch) return "";
            return n > 0 ? "<size=72%><color=#8a83a0>[" + n + "]</color></size> " : "";
        }

        /// <summary>On touch, a trailing key hint such as " (F2)" is dropped from a label ("bark (F2)" becomes "bark"); any other label, and every label off touch, is returned as it is.</summary>
        public static string StripKeyHint(string label, bool touch)
        {
            if (!touch || string.IsNullOrEmpty(label) || label[label.Length - 1] != ')') return label;
            int open = label.LastIndexOf(" (", System.StringComparison.Ordinal);
            if (open <= 0) return label;
            string inner = label.Substring(open + 2, label.Length - open - 3);
            if (inner.Length < 2 || inner.Length > 3 || inner[0] != 'F') return label;
            for (int i = 1; i < inner.Length; i++) if (inner[i] < '0' || inner[i] > '9') return label;
            return label.Substring(0, open);
        }
    }
}
