using NUnit.Framework;
using WorldTour.Game.Meta;

namespace WorldTour.Game.EditTests
{
    /// <summary>POL36: the clue picture of a hidden sticker.</summary>
    public class Pol36StickerTests
    {
        [TearDown] public void TearDown() { StickerClue36.On = true; }

        [Test] public void OnlyHiddenStickers_AndSeeThroughEnoughToReadAsNotFound()
        {
            Assert.IsTrue(StickerClue36.Wants(true));
            Assert.IsFalse(StickerClue36.Wants(false));
            Assert.Greater(StickerClue36.Ink.a, 0.45f);
            Assert.Less(StickerClue36.Ink.a, 1f);
            StickerClue36.On = false;
            Assert.IsFalse(StickerClue36.Wants(true));
        }
    }
}
