using System.Collections.Generic;
using WorldTour.Core.Progress;
using WorldTour.Core.Tour;

namespace WorldTour.Core.Meta
{
    /// <summary>
    /// Stage 12X.2 (XMASHOME): the free Christmas present under the big tree. Pure rules over the save and the world state; the 3D side (Xmas12Gift in the World assemblies) only draws the present and the cards.
    /// The first time she enters the town while the season is on, the present gives her the Santa hat (<see cref="HatId"/>) and Bellatrix the red bow collar (<see cref="BowId"/>). It is given once per save:
    /// <see cref="WorldState.XmasGift"/> is saved (an older save has none, so it gets the present the first time it enters the town in the season). The season is passed in (Core cannot see it).
    /// Both ids are written to the avatar list directly, so they are hers even when the wardrobe worker's catalogue does not know them yet; a save only ever loads the ids the catalogue knows, so
    /// an id with no item is dropped on the next load and never breaks it.
    /// </summary>
    public static class XmasGiftRules
    {
        public const string HatId = "hat:santa", BowId = "dog:redbow";
        /// <summary>The log reasons of <c>WT_XMAS gift skip reason=...</c>.</summary>
        public const string SkipGiven = "given", SkipOff = "off";

        /// <summary>Why the present is not there: "off" (the season is off), "given" (this save already opened it), or null when it is there to open.</summary>
        public static string SkipReason(WorldState world, bool seasonOn)
        {
            if (!seasonOn) return SkipOff;
            if (world != null && world.XmasGift) return SkipGiven;
            return null;
        }

        /// <summary>The present is under the tree now.</summary>
        public static bool Due(WorldState world, bool seasonOn) { return SkipReason(world, seasonOn) == null; }

        /// <summary>
        /// Opens the present: marks it given and adds the two items to what she owns. False (nothing changes) when it is not due. The save is not written here (the caller flushes).
        /// </summary>
        public static bool Open(SaveBlob blob, WorldState world, bool seasonOn)
        {
            if (blob == null || world == null || !Due(world, seasonOn)) return false;
            world.XmasGift = true;
            foreach (string id in new[] { HatId, BowId }) if (!blob.Avatar.Owned.Contains(id)) blob.Avatar.Owned.Add(id);
            return true;
        }

        /// <summary>Whether the catalogue knows both items yet (they are hers either way; wearing needs the item).</summary>
        public static bool ItemsKnown { get { return AvatarCatalogue.ById(HatId) != null && AvatarCatalogue.ById(BowId) != null; } }

        /// <summary>
        /// "Wear them now": puts the Santa hat on her and the red bow on Bellatrix, keeping the rest of the look. Each only when it is hers and the catalogue knows it. Returns how many were put on (0 to 2).
        /// </summary>
        public static int WearNow(SaveBlob blob)
        {
            if (blob == null) return 0;
            AvatarLook look = AvatarRules.Look(blob);
            int n = 0;
            if (Owned(blob, HatId)) { look.Set(AvatarCatalogue.Hat, new AvatarPick(HatId, FestiveColor(HatId), 0)); n++; }
            if (Owned(blob, BowId)) { look.Set(AvatarCatalogue.Dog, new AvatarPick(BowId, FestiveColor(BowId), 0)); n++; }
            if (n > 0) AvatarRules.Wear(blob, look);
            return n;
        }

        /// <summary>The item's festive colour (red for the Santa hat and the bow), else the first colour.</summary>
        static int FestiveColor(string id) { AvatarItem it = AvatarCatalogue.ById(id); return it != null && it.DefaultColor >= 0 ? it.DefaultColor : 0; }

        static bool Owned(SaveBlob blob, string id) { return AvatarCatalogue.ById(id) != null && AvatarRules.Owns(blob, id); }

        /// <summary>Test hook "gift:reset": the present is under the tree again, and the two items it gave are taken back (what she bought stays: only the ids the present added, both ids here, are removed).</summary>
        public static void Reset(SaveBlob blob, WorldState world)
        {
            if (world != null) world.XmasGift = false;
            if (blob == null) return;
            blob.Avatar.Owned.RemoveAll(x => x == HatId || x == BowId);
            AvatarLook l = blob.Avatar.Look;
            if (l != null)
            {
                if (l.Hat != null && l.Hat.Id == HatId) l.Hat = new AvatarPick("hat:none", 0);
                if (l.Dog != null && l.Dog.Id == BowId) l.Dog = new AvatarPick("dog:none", 0);
            }
        }

        // ---------- the words (sentence case, 12 words or fewer) ----------

        public const string CardWho = "A present";
        public const string CardLine = "A little something for you and Bellatrix. Merry Christmas!";
        public const string CardOpen = "Open";
        public const string OpenedWho = "Merry Christmas!";
        public const string OpenedLine = "A Santa hat for you and a red bow for Bellatrix.";
        public const string OpenedSub = "Want to wear them now?";
        public const string WearYes = "Wear them";
        public const string WearLater = "Maybe later";
        public const string PinTag = "present (press E)";
        public const string PinFar = "present";

        /// <summary>Every sentence the present says, for the word-count test.</summary>
        public static IEnumerable<string> AllLines()
        {
            yield return CardWho; yield return CardLine; yield return CardOpen; yield return OpenedWho; yield return OpenedLine; yield return OpenedSub;
            yield return WearYes; yield return WearLater; yield return PinTag;
        }
    }
}
