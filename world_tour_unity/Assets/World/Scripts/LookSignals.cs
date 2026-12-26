using System;

namespace WorldTour.World
{
    /// <summary>
    /// LIGHT36: what the game tells the look pass (World/Scripts/Graphics/LookRig) without the look pass knowing the game's screens.
    /// WorldUi registers <see cref="CardDepth"/> (one line in WorldUi.Build); nothing registered means "no card".
    /// </summary>
    public static class LookSignals
    {
        /// <summary>How the scene behind the open card should look: see the four constants below.</summary>
        public static Func<int> CardDepth;

        public const int None = 0;        // no card, or a card she reads the scene beside (chart, counter, mirror, wardrobe, gig panel)
        public const int Speech = 1;      // a card hung over a speaker's head: a light dim only, so the speaker stays sharp
        public const int Centred = 2;     // a card in the middle of the screen: soften and dim
        public const int Panel = 3;       // the full panel (the ticket): soften only, the panel brings its own dim

        /// <summary>The plain rule (tested): which depth a screen state asks for.</summary>
        public static int DepthFor(bool dialog, bool low, bool overHead, bool offset, bool panel, bool compact, bool shop)
        {
            if (shop) return None;                                   // the wardrobe: she compares colours
            if (panel && !compact) return Panel;
            if (!dialog) return None;
            if (low || offset) return None;                          // ART-A's low cards and the boutique's side cards keep something in view
            if (compact) return None;                                // a gig or show song: the stage stays clear
            return overHead ? Speech : Centred;
        }
    }
}
