using System;
using UnityEngine;

namespace WorldTour.Game.Meta
{
    /// <summary>
    /// Stage 12.5 (STICKERS): the one seam by which the journal finds sticker art that is not in the map art bank (the hidden stickers' sprites live in the stage 12.5 switch asset, so a build with the switch off carries none of them).
    /// <see cref="Provider"/> is set only while the switch is on; with none the journal looks only where it always did.
    /// </summary>
    public static class JournalExtraArt
    {
        /// <summary>Art id ("stk125_coffee_cup") -> sprite, or null when it is not one of these.</summary>
        public static Func<string, Sprite> Provider;

        public static Sprite Get(string artId) { Func<string, Sprite> p = Provider; return p != null && !string.IsNullOrEmpty(artId) ? p(artId) : null; }
    }
}
