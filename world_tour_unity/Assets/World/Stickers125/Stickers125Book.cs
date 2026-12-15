using System;
using System.Collections.Generic;
using WorldTour.Core.Meta;
using WorldTour.Core.Progress;

namespace WorldTour.World.Stickers125
{
    /// <summary>
    /// Stage 12.5 (STICKERS): the sticker book's "found" pages. One page per area, ten slots (five across, two down, the journal's own grid): a found sticker sits in its slot as a real sticker she can move
    /// (its place is saved under its key in <c>journal.layout</c> like any other); one not found yet is an empty dashed slot with the sticker greyed and "hidden in the coffee street". The count per area is the
    /// page's <see cref="Title"/> (and the total over all areas). Plain C# (Core.Meta types only), tested in edit mode. Nothing here writes the save: finding writes <c>stick125</c>, the journal only reads.
    /// The journal reaches it through the seam <see cref="JournalExtraPages"/> (set by <see cref="Install"/>); with the switch off nothing is installed and the journal shows exactly today's pages.
    /// </summary>
    public static class Stickers125Book
    {
        public const string KeyPrefix = "stk125:";
        static Stickers125Data s_Data;

        /// <summary>The data the pages are built from (set when the data file is read).</summary>
        public static Stickers125Data Data { get { return s_Data; } }

        /// <summary>Called when the data is read: keeps it and (data present) hands the journal its extra pages, their caption and the art lookup through the seams (<see cref="JournalExtraPages"/>, JournalExtraArt).
        /// Null or no areas removes them again. The journal itself only asks once its stage 12.5 hooks are in (see the patch).</summary>
        public static void Install(Stickers125Data data)
        {
            s_Data = data;
            bool on = data != null && data.Areas.Count > 0;
            JournalExtraPages.Provider = on ? (Func<SaveBlob, int, List<JournalPage>>)Pages : null;
            JournalExtraPages.Title = on ? (Func<SaveBlob, int, string>)TitleForPage : null;
            WorldTour.Game.Meta.JournalExtraArt.Provider = on ? (Func<string, UnityEngine.Sprite>)Stickers125Switch.Art : null;
        }

        /// <summary>The caption of the extra page with this number.</summary>
        static string TitleForPage(SaveBlob blob, int number)
        {
            if (s_Data == null || blob == null) return "";
            int i = number - FirstNumber(blob);
            List<S125Area> shown = Shown(s_Data);
            if (i < 0 || i >= shown.Count) return "";
            return Title(Stickers125Save.Read(blob), shown[i], s_Data);
        }

        /// <summary>The number of the first extra page for this save: the count of the pages without ours.</summary>
        public static int FirstNumber(SaveBlob blob)
        {
            Func<SaveBlob, int, List<JournalPage>> keep = JournalExtraPages.Provider;
            JournalExtraPages.Provider = null;
            try { return JournalBook.Pages(blob).Count; }
            finally { JournalExtraPages.Provider = keep; }
        }

        /// <summary>Whether an area is in this build: a street only when its scene can be loaded (the build's street switch decides). Stickers of an area that is not in the build count nowhere: no page, no total. Tests set it.</summary>
        public static Func<S125Area, bool> Exists = DefaultExists;

        static bool DefaultExists(S125Area a)
        {
            if (a == null) return false;
            if (a.Id == "steam15") return WorldTour.World.PlaceBundles.Has("steam15") && WorldTour.World.PlaceBundles.Steam15Town;   // 15D: Brasswick's page only where the place is in the build (the steampunk switch)
            if (!a.Id.StartsWith("st_", StringComparison.Ordinal)) return true;
            return WorldTour.World.PlaceBundles.Can("Street125_" + a.Id.Substring(3));
        }

        /// <summary>The areas shown in the book and counted in its totals, in data order.</summary>
        public static List<S125Area> Shown(Stickers125Data data)
        {
            var l = new List<S125Area>();
            if (data == null) return l;
            foreach (S125Area a in data.Areas) if (a.Stickers.Count > 0 && Exists(a)) l.Add(a);
            return l;
        }

        public static string Key(string area, int n) { return KeyPrefix + area + ":" + n; }

        /// <summary>"coffee street: 4 of 10 found     all hidden stickers: 17 of 90". The caption over a found page.</summary>
        public static string Title(Stk125State st, S125Area a, Stickers125Data data)
        {
            int total = 0, found = 0;
            foreach (S125Area x in Shown(data)) { total += x.Stickers.Count; found += st.Count(x.Id); }
            return a.Name + ": " + st.Count(a.Id) + " of " + a.Stickers.Count + " found      all hidden stickers: " + found + " of " + total;
        }

        /// <summary>The pages for the areas of the data, numbered from <paramref name="firstNumber"/>. Empty without data.</summary>
        public static List<JournalPage> Pages(SaveBlob blob, int firstNumber)
        {
            var pages = new List<JournalPage>();
            if (s_Data == null || blob == null) return pages;
            Stk125State st = Stickers125Save.Read(blob);
            foreach (S125Area a in Shown(s_Data))
            {
                var page = new JournalPage { Number = firstNumber + pages.Count, Backstage = true };
                for (int i = 0; i < Stickers125Data.PerArea; i++)
                {
                    S125Sticker s = a.ByN(i + 1);
                    if (s == null) continue;
                    bool found = st.Has(a.Id, s.N);
                    string key = Key(a.Id, s.N);
                    var slot = new JournalSlot
                    {
                        Key = key, Art = s.Design,
                        Name = found ? s_Data.NameOf(s.Design) : "hidden sticker",
                        Note = found ? "found in " + a.Name : "hidden in " + a.Name,
                        Earned = found, Fresh = false,
                        Page = page.Number, Index = i, Home = JournalBook.Home(i),
                    };
                    Spot placed;
                    slot.Spot = found && blob.Journal.Layout.TryGetValue(key, out placed) && placed != null ? placed : slot.Home;
                    page.Slots.Add(slot);
                }
                pages.Add(page);
            }
            return pages;
        }
    }
}
