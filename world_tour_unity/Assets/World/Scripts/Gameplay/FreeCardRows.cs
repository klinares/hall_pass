using UnityEngine;

namespace WorldTour.World.Gameplay
{
    /// <summary>
    /// POL33: the bakery's free-bake card (up to eight buttons in two columns). Its buttons are tilted stickers, so rows 12 units apart touch.
    /// This card alone asks for more room between rows (WorldUi.CardRoomy), as much as the screen has. Off: <see cref="On"/> = false.
    /// </summary>
    public static class FreeCardRows
    {
        public static bool On = true;
        public const float Wide = 26f, Margin = 64f;

        /// <param name="heightNoGaps">the card's height with its rows touching (canvas units)</param>
        public static float Gap(int rows, float normal, float canvasHeight, float heightNoGaps)
        {
            if (!On || rows < 2) return normal;
            return Mathf.Clamp((canvasHeight - Margin - heightNoGaps) / (rows - 1), normal, Wide);
        }
    }
}
