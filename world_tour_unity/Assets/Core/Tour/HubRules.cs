using System;
using System.Collections.Generic;
using WorldTour.Core.Data;

namespace WorldTour.Core.Tour
{
    /// <summary>A shop door on the hub: the empty the hub scene names, the interior scene it opens, and its label.</summary>
    public sealed class HubShop
    {
        public string Door, Scene, Label;
        public HubShop(string door, string scene, string label) { Door = door; Scene = scene; Label = label; }
    }

    /// <summary>One of the townspeople on the hub: what the tag says over them and their one friendly line.</summary>
    public sealed class HubFolk
    {
        public string Name, Line;
        public HubFolk(string name, string line) { Name = name; Line = line; }
    }

    /// <summary>
    /// Phase 11A: the neighborhood hub. It is a place the save can name ("hub" in the world key's place), but it is not a venue: it is not on the tour route,
    /// unlocks nothing and costs nothing. An old save never names it, so it loads unchanged. A door on the hub (home, boutique, a shop) keeps her
    /// on the hub in the save (at the door), so the way back out of that interior is the hub door; the coffee street doors keep the coffee street.
    /// </summary>
    public static class HubRules
    {
        /// <summary>The place id the save uses for the hub.</summary>
        public const string Id = "hub";
        /// <summary>The hub's scene in the build (Assets/World/Scenes/Hub.unity).</summary>
        public const string Scene = "Hub";
        /// <summary>The tour map button that goes there, and the name on the travel card.</summary>
        public const string MapLabel = "neighborhood";
        public const string TravelName = "the neighborhood";
        public const string BusTitle = "bus stop";

        public static bool IsHub(string place) { return place == Id; }

        /// <summary>
        /// The place to go back to when she leaves an interior: the hub when the save says she went in from the hub (and the hub is built), else the street
        /// the interior opens off (<paramref name="streetId"/>, a venue id).
        /// </summary>
        public static string ReturnPlace(WorldState saved, string streetId, bool hubBuilt)
        {
            if (hubBuilt && saved != null && IsHub(saved.Place)) return Id;
            return string.IsNullOrEmpty(streetId) ? Venues.First : streetId;
        }

        /// <summary>
        /// Where a reload should take her once the game has opened (it always opens on the coffee street): "hub", a venue id, or null to stay.
        /// A venue or the hub without a scene in the build is never chosen (an old build, a test build with fewer scenes).
        /// </summary>
        public static string ResumePlace(WorldState saved, string openedIn, Func<string, bool> venueBuilt, bool hubBuilt)
        {
            if (saved == null || string.IsNullOrEmpty(saved.Place) || saved.Place == openedIn) return null;
            if (IsHub(saved.Place)) return hubBuilt ? Id : null;
            if (Venues.Exists(saved.Place) && (venueBuilt == null || venueBuilt(saved.Place))) return saved.Place;
            return null;
        }

        /// <summary>The bus stop's stops: every venue she has unlocked and that has a scene, in tour order. The first venue is always open.</summary>
        public static List<Venue> BusStops(Func<string, bool> unlocked, Func<string, bool> built)
        {
            var list = new List<Venue>();
            foreach (Venue v in Venues.All)
                if ((unlocked == null || unlocked(v.Id) || v.Id == Venues.First) && (built == null || built(v.Id))) list.Add(v);
            return list;
        }

        /// <summary>"bus to: record store".</summary>
        public static string BusLine(Venue v) { return v == null ? "the bus is not running." : "bus to: " + v.Short; }

        public const string BusDetail = "the bus goes to every stop you have opened.";

        /// <summary>
        /// The doors on the hub's shop row, west to east after the library lot: her home, the boutique and the three shops builder SHOP makes. Each is an empty named
        /// "ShopDoor_" + id with a child "Stand" (where she comes back out); the shop code (BoutiqueGame, HomeGame) finds them, shows the tag and the card, and does
        /// nothing for a door whose scene is not in the build (the door stays shut).
        /// </summary>
        public static readonly HubShop[] Shops =
        {
            new HubShop("ShopDoor_home", "Home", "home"),
            new HubShop("ShopDoor_boutique", "Interior_Boutique", "boutique"),
            new HubShop("ShopDoor_furniture", "Interior_Furniture", "furniture"),
            new HubShop("ShopDoor_music", "Interior_Music", "music shop"),
            new HubShop("ShopDoor_pets", "Interior_Pets", "pet shop"),
        };

        /// <summary>The two lots kept for stage 11B (no door yet).</summary>
        public static readonly string[] ReservedLots = { "Lot_ScienceLab", "Lot_Library" };

        /// <summary>
        /// The townspeople, one friendly line each (12 words or fewer, grade 5, American spelling, lower case). No real people or known characters:
        /// each is named by what they do.
        /// </summary>
        public static readonly HubFolk[] Folk =
        {
            new HubFolk("gardener", "the tulips by the pond came up this week."),
            new HubFolk("mail carrier", "i have a letter for the pet shop. so many stamps!"),
            new HubFolk("jogger", "two laps around the park. i feel great!"),
            new HubFolk("baker", "fresh bread at the coffee shop. it smells so good."),
            new HubFolk("painter", "i am painting the pond. the ducks keep moving."),
            new HubFolk("neighbor", "hi! bellatrix is the friendliest dog on the block."),
            new HubFolk("crossing guard", "look both ways, then cross. safe and smart."),
            new HubFolk("bird watcher", "i just saw a red bird by the big tree."),
            new HubFolk("music fan", "i heard you sing last night. you were amazing!"),
            new HubFolk("student", "i am reading a book about the planets. so cool."),
            new HubFolk("grandpa", "this bench is my favorite spot. nice day, isn't it?"),
            new HubFolk("bus driver", "the bus stop is by the plaza. hop on anytime!"),
            new HubFolk("skater", "the plaza is the best place to practice."),
        };

        /// <summary>Words in a line (split on spaces).</summary>
        public static int WordCount(string line)
        {
            if (string.IsNullOrWhiteSpace(line)) return 0;
            return line.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).Length;
        }
    }
}
