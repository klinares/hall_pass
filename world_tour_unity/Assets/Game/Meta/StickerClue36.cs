using UnityEngine;
using UnityEngine.UI;

namespace WorldTour.Game.Meta
{
    /// <summary>POL36: in the sticker book the picture of a hidden sticker not yet found was a ghost she could hardly see, and it is her clue for what to look for.
    /// Those pictures (the hidden stickers only) are now drawn as a soft ink print. Other unearned stickers are as before. On = false: as before.</summary>
    public static class StickerClue36
    {
        public static bool On = true;
        public static readonly Color Ink = new Color(0.42f, 0.36f, 0.52f, 0.75f);

        public static bool Wants(bool hiddenSticker) { return On && hiddenSticker; }

        /// <summary>True when it drew the picture (the caller then leaves it alone).</summary>
        public static bool Apply(Image picture, Sprite sprite, string art)
        {
            if (!Wants(sprite != null && JournalExtraArt.Get(art) == sprite)) return false;
            picture.color = Ink;
            return true;
        }
    }
}
