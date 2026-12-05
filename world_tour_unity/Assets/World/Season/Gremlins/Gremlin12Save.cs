using WorldTour.Core.Meta;
using WorldTour.Core.Progress;
using WorldTour.Core.Tour;

namespace WorldTour.World.Gremlins
{
    /// <summary>What returning one ornament gave (all zero or false when it was already back).</summary>
    public struct Gremlin12Reward
    {
        /// <summary>The ornament was not back before: its bit is set now.</summary>
        public bool NewOrnament;
        public long Coins;
        /// <summary>This was the sixth: every ornament is back.</summary>
        public bool Complete;
        /// <summary>The star sticker was given by this call (once ever).</summary>
        public bool Star;
        /// <summary>The tree topper was given by this call (once ever).</summary>
        public bool Topper;
    }

    /// <summary>
    /// Stage 12X gremlins (GREMCODE): the save side of the ornament thieves. The bitmask <c>xmasOrnaments</c> (0..63) and <c>xmasStar</c> live in the world state (the "world" key of the save,
    /// see <see cref="WorldSave"/>; an older save has neither and loads as 0 and false); the setting is <c>settings.gremlinsOff</c>. Every reward is granted once: the coins and the
    /// ornament with the bit, the star sticker (a key in journal.stickers) and the tree topper (a furniture piece in the home box) with <c>xmasStar</c>.
    /// </summary>
    public static class Gremlin12Save
    {
        /// <summary>Returns ornament <paramref name="n"/> (1..6) to the tree: sets its bit and gives the coins, and on the sixth the star sticker and the tree topper. Asking again changes nothing.</summary>
        public static Gremlin12Reward Return(SaveBlob blob, WorldState world, int n, string today)
        {
            var r = new Gremlin12Reward();
            if (blob == null || world == null || n < 1 || n > Gremlin12Rules.Count) return r;
            if (!Gremlin12Rules.Has(world.XmasOrnaments, n))
            {
                world.XmasOrnaments = Gremlin12Rules.With(world.XmasOrnaments, n);
                blob.Fans.Coins += Gremlin12Rules.DropCoins;
                r.NewOrnament = true;
                r.Coins = Gremlin12Rules.DropCoins;
            }
            if (Gremlin12Rules.IsComplete(world.XmasOrnaments))
            {
                r.Complete = r.NewOrnament;
                if (!world.XmasStar)
                {
                    world.XmasStar = true;
                    r.Star = true;
                    if (!blob.Journal.Stickers.ContainsKey(JournalBook.XmasStarKey)) blob.Journal.Stickers[JournalBook.XmasStarKey] = today ?? "";
                    if (!HomeRules.Owns(blob, HomeCatalogue.TreeTopperId)) { HomeRules.Grant(blob, HomeCatalogue.TreeTopperId); r.Topper = true; }
                }
            }
            return r;
        }

        /// <summary>Test hook "reset": every ornament away again, the star and the topper's sticker taken back so a test can earn them again. The tree topper is taken out of the home box and rooms too.</summary>
        public static void Reset(SaveBlob blob, WorldState world)
        {
            if (world != null) { world.XmasOrnaments = 0; world.XmasStar = false; }
            if (blob != null)
            {
                blob.Journal.Stickers.Remove(JournalBook.XmasStarKey);
                blob.Home.Owned.RemoveAll(x => x == HomeCatalogue.TreeTopperId);
                blob.Home.Placed.RemoveAll(x => x.Id == HomeCatalogue.TreeTopperId);
            }
        }
    }
}
