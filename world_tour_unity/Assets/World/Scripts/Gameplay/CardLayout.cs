using System.Collections.Generic;
using UnityEngine;

namespace WorldTour.World.Gameplay
{
    /// <summary>
    /// ART-A: the pure numbers behind the card and HUD layering fixes (no UI objects, so edit-mode tests cover them):
    /// equal answer widths, one shared font size, where an activity card sits, the talk bubble's ceiling under the HUD row,
    /// and the pop and shake curves of the right and wrong answer feedback.
    /// </summary>
    public static class CardLayout
    {
        /// <summary>Where an activity card sits: this far down from the usual middle (canvas units), so the chart, gear board or counter it asks about stays in view.</summary>
        public const float LowerWant = -170f;
        /// <summary>The card's bottom edge keeps at least this far above the canvas bottom.</summary>
        public const float BottomKeep = 24f;
        /// <summary>The talk bubble's top keeps this far under the canvas top (the hearts/coins and sound row).</summary>
        public const float HudBand = 72f;

        /// <summary>The width of each of n answer buttons that share a row: all the same, whatever the length of the words on them.</summary>
        public static float EqualWidth(float room, int n) { return n <= 0 ? 0f : room / n; }

        /// <summary>The one font size every answer shares: the smallest the auto-fit gave any of them (so none looks favoured). Sizes of zero or less are ignored; none valid gives <paramref name="fallback"/>.</summary>
        public static float SharedSize(IList<float> sizes, float fallback)
        {
            float best = float.MaxValue;
            if (sizes != null) for (int i = 0; i < sizes.Count; i++) if (sizes[i] > 0f && sizes[i] < best) best = sizes[i];
            return best == float.MaxValue ? fallback : best;
        }

        /// <summary>
        /// The extra y shift of an activity card (added to the usual y of <paramref name="baseY"/> for a card centred on the canvas): <see cref="LowerWant"/>, but never so far down that the card's
        /// bottom edge (cardHeight is the drawn height) gets closer than <see cref="BottomKeep"/> to the canvas bottom. A card taller than the room gets zero or the least shift that fits.
        /// </summary>
        public static float LowerOffsetY(float canvasHeight, float cardHeight, float baseY)
        {
            float lowest = -canvasHeight * 0.5f + BottomKeep + cardHeight * 0.5f;   // the centre y at which the bottom edge is exactly BottomKeep above the bottom
            float shift = Mathf.Max(LowerWant, lowest - baseY);
            return Mathf.Min(0f, shift);   // only ever down, never up
        }

        /// <summary>The y (canvas centre = 0) a talk bubble of the drawn height <paramref name="height"/> centred at <paramref name="y"/> may have so its top stays <see cref="HudBand"/> under the canvas top.</summary>
        public static float ClampBelowHud(float y, float height, float canvasHeight)
        {
            float ceiling = canvasHeight * 0.5f - HudBand - height * 0.5f;
            return y > ceiling ? ceiling : y;
        }

        /// <summary>The right answer's pop: 1 to 1.12 to 1 over <paramref name="seconds"/> (t is the time since it began; outside 0..seconds it is 1).</summary>
        public static float PopScale(float t, float seconds)
        {
            if (seconds <= 0f || t <= 0f || t >= seconds) return 1f;
            return 1f + 0.12f * Mathf.Sin(Mathf.PI * t / seconds);
        }

        /// <summary>The wrong answer's shake: a few quick sideways swings that die away (x offset in canvas units; zero outside 0..seconds).</summary>
        public static float ShakeX(float t, float seconds, float amplitude)
        {
            if (seconds <= 0f || t <= 0f || t >= seconds) return 0f;
            float k = 1f - t / seconds;
            return Mathf.Sin(t / seconds * Mathf.PI * 6f) * amplitude * k;
        }
    }
}
