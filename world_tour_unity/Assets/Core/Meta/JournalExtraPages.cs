using System;
using System.Collections.Generic;
using WorldTour.Core.Progress;

namespace WorldTour.Core.Meta
{
    /// <summary>
    /// Stage 12.5 (STICKERS): the one seam by which the journal gets extra pages from code outside Core (the sticker book's "found" pages, WorldTour.World.Stickers125). A provider is set only while the stage 12.5
    /// switch is on and its data is read; with no provider <see cref="JournalBook.Pages"/> returns exactly the pages it always did. <see cref="TitleOf"/> is the caption line of an extra page (empty for every other page).
    /// </summary>
    public static class JournalExtraPages
    {
        /// <summary>(save, number of the first extra page) -> the extra pages, numbered from there. Null = none.</summary>
        public static Func<SaveBlob, int, List<JournalPage>> Provider;
        /// <summary>The caption line of an extra page by its number ("the coffee shop: 4 of 10 found ..."). Null = no provider.</summary>
        public static Func<SaveBlob, int, string> Title;

        public static string TitleOf(SaveBlob s, int pageNumber) { Func<SaveBlob, int, string> t = Title; return t != null ? (t(s, pageNumber) ?? "") : ""; }
    }
}
