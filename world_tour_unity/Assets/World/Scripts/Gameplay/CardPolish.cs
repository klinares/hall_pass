using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace WorldTour.World.Gameplay
{
    /// <summary>ART-L: two small card faults. The bottom hint strip was 760 wide round a line half that long, and a long button label ("Neighborhood") touched both edges of its button.</summary>
    public static class CardPolish
    {
        public static bool FitHint = true, PadButtons = false;
        public const float HintSide = 36f, HintMin = 320f, HintMax = 760f, ButtonSide = 14f, ButtonMinSize = 14f;
        public const int MaxShared = 5;

        /// <summary>Pure: the strip's width round a line of text this wide.</summary>
        public static float HintWidth(float text) { return Mathf.Clamp(text + 2f * HintSide, HintMin, HintMax); }

        static string s_Line;
        static RectTransform s_Strip;

        /// <summary>Call after the hint's text is set. Measures only when the line or the strip changed (the walk hint is set every frame).</summary>
        public static void Hint(RectTransform strip, TMP_Text words)
        {
            if (!FitHint || strip == null || words == null) return;
            if (strip == s_Strip && string.Equals(s_Line, words.text, System.StringComparison.Ordinal)) return;
            s_Strip = strip; s_Line = words.text;
            float w = words.GetPreferredValues(words.text, 2000f, 0f).x;
            if (w > 1f) strip.sizeDelta = new Vector2(HintWidth(w), strip.sizeDelta.y); else s_Line = null;
        }

        /// <summary>One button of a card with up to <see cref="MaxShared"/> buttons in one row: space either side of the label, which shrinks if it must. Labels already set to auto-size (answer cards) only get the space.
        /// The label is added to <paramref name="shared"/> so the card ends with one size.</summary>
        public static void Button(RectTransform box, int count, int columns, List<TMP_Text> shared)
        {
            if (!PadButtons || box == null || columns > 0 || count > MaxShared) return;
            TMP_Text words = box.GetComponentInChildren<TMP_Text>(true);
            if (words == null) return;
            words.margin = new Vector4(ButtonSide, 0f, ButtonSide, 0f);
            if (shared.Contains(words)) return;
            words.fontSizeMax = words.fontSize; words.fontSizeMin = ButtonMinSize; words.enableAutoSizing = true;
            shared.Add(words);
        }
    }
}
