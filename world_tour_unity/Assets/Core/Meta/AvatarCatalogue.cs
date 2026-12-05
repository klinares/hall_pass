using System.Collections.Generic;

namespace WorldTour.Core.Meta
{
    /// <summary>
    /// Phase 10B.1: one thing she can wear or carry. Ids are "slot:key" ("top:hoodie"). Colours and patterns are not items: every item comes in all
    /// <see cref="AvatarCatalogue.PaletteHex"/> colours (and, for tops and bottoms, every pattern), free, once she owns the item itself.
    /// </summary>
    public sealed class AvatarItem
    {
        public string Id;
        public string Slot;
        public string Name;
        /// <summary>In coins (the stores take coins). 0 = a free starter.</summary>
        public long Price;
        public bool StartsOwned;
        /// <summary>12X.2 (XMASWEAR): null for everyday items; "christmas" for the season's wear, which is for sale only while that season is on (owned ones stay wearable all year).</summary>
        public string Season;
        public bool Seasonal { get { return Season != null; } }
        /// <summary>12X.2: the palette colour the shop first shows a seasonal item in (the festive one), or -1 to keep the colour she was trying.</summary>
        public int DefaultColor = -1;
    }

    /// <summary>
    /// The avatar catalogue: what the boutique sells and the wardrobe trunk lets her mix. Plain data, no engine types. The 3D parts that draw each id
    /// live in the World assembly (AvatarParts); an id with no entry there simply draws nothing extra.
    /// Price tiers: small 20 to 40, mid 60 to 120, big 200 to 350; a few starters (price 0) in every slot.
    /// </summary>
    public static class AvatarCatalogue
    {
        public const string Top = "top", Bottom = "bottom", Shoes = "shoes", Hair = "hair", Hat = "hat", Glasses = "glasses", Bag = "bag",
            Guitar = "guitar", Dog = "dog", Lights = "lights", Face = "face",
            Extra = "extra";

        /// <summary>12X.2: the season tag of the Christmas wear (<see cref="AvatarItem.Season"/>).</summary>
        public const string Christmas = "christmas";

        /// <summary>The item slots, in the order the editor lists them. Hair colour and skin tone are indices in the look, not items.</summary>
        public static readonly IReadOnlyList<string> Slots = new[] { Top, Bottom, Shoes, Hair, Hat, Glasses, Bag, Guitar, Dog, Lights, Face, Extra };

        /// <summary>The slots that can be worn as nothing ("none" is a starter).</summary>
        public static readonly IReadOnlyList<string> OptionalSlots = new[] { Hat, Glasses, Bag, Dog, Extra };

        /// <summary>The slots whose item takes a pattern (stripes, dots and so on).</summary>
        public static readonly IReadOnlyList<string> PatternSlots = new[] { Top, Bottom };

        /// <summary>The slots whose item takes a colour from the palette (not stage lights or faces, which are drawn in their own colors).</summary>
        public static bool TakesColor(string slot) { return slot != Lights && slot != Face; }

        public static bool TakesPattern(string slot) { return slot == Top || slot == Bottom; }

        /// <summary>12X.2: whether this item takes a pattern: a top or bottom does, except the Christmas sweaters, which are their own pattern.</summary>
        public static bool ItemTakesPattern(string itemId)
        {
            AvatarItem it = ById(itemId);
            if (it == null) return false;
            if (!TakesPattern(it.Slot)) return false;
            return !(it.Slot == Top && Key(it.Id).StartsWith("xmas_"));
        }

        public static readonly IReadOnlyList<string> SlotLabels = new[] { "tops", "bottoms", "shoes", "hair", "hats", "glasses", "bags", "guitar", "bellatrix", "lights", "faces", "scarves and mittens" };

        /// <summary>
        /// The 25 colours. Index 1 is peach, index 2 is navy (the tour poster pair); 18 chestnut and 23 black are the old hair colours. Phase 12.1 (CHAR12e) added
        /// 24 "espresso" (#2b1d17, a very dark brown, nearly black), the new-save hair colour, at the END, so every colour an old save stored keeps its index and
        /// its colour. Old swatches are matched against the first <see cref="LegacyPaletteCount"/> only (<see cref="NearestColor"/>), so old saves carry over as before.
        /// </summary>
        public static readonly IReadOnlyList<string> PaletteHex = new[]
        {
            "#ffc4da", "#ffbb9a", "#2c4190", "#e8648c", "#e8364f", "#8c2a44", "#ff9a52", "#ffd34e",
            "#e8c066", "#b5e05a", "#4fb870", "#8fe3c4", "#2aa6a0", "#6cc8f0", "#3f7ae0", "#b3a2ff",
            "#8a55d8", "#c040b0", "#b5651d", "#6e4528", "#fafafa", "#fff1d6", "#9a9eaa", "#1d1a28",
            "#2b1d17",
        };

        public static readonly IReadOnlyList<string> PaletteNames = new[]
        {
            "pink", "peach", "navy", "rose", "red", "wine", "orange", "yellow",
            "honey", "lime", "green", "mint", "teal", "sky", "blue", "lilac",
            "purple", "magenta", "chestnut", "brown", "white", "cream", "grey", "black",
            "espresso",
        };

        public const int Pink = 0, Peach = 1, Navy = 2, Honey = 8, Sky = 13, Lilac = 15, Purple = 16, Chestnut = 18, Brown = 19, Black = 23, Espresso = 24;

        /// <summary>How many colours the palette had before phase 12.1 (the old swatches are matched against these only).</summary>
        public const int LegacyPaletteCount = 24;

        /// <summary>
        /// Phase 12 (LIVE12): a stored colour index made safe. Below 0 is pink (0) and past the end is black (<see cref="Black"/>), as it was before the palette grew
        /// to 25: a corrupt index never turns into the new espresso.
        /// </summary>
        public static int ClampColor(int i) { return i < 0 ? 0 : (i >= PaletteHex.Count ? Black : i); }

        /// <summary>Eight skin tones, light to deep.</summary>
        public static readonly IReadOnlyList<string> SkinHex = new[]
        {
            "#fdd2b4", "#f6c6a0", "#eab088", "#d99b6c", "#bd7c4e", "#94593a", "#6f4228", "#4a2d1e",
        };

        public static readonly IReadOnlyList<string> SkinNames = new[] { "light", "fair", "warm", "tan", "bronze", "brown", "deep", "dark" };

        /// <summary>The patterns of a top or a bottom. 0 is plain.</summary>
        public static readonly IReadOnlyList<string> PatternNames = new[] { "plain", "stripes", "dots", "stars", "checks" };

        /// <summary>The words an outfit can be named from (no typing).</summary>
        public static readonly IReadOnlyList<string> OutfitWords = new[]
        {
            "sunny", "cozy", "stage", "sparkly", "comfy", "cool", "fancy", "bold", "bright", "dreamy",
            "rocker", "sporty", "zippy", "starry", "mellow", "jazzy", "fresh", "lucky", "cute", "party",
        };

        public const int OutfitSlots = 5;

        static AvatarItem I(string slot, string key, string name, long price)
        {
            return new AvatarItem { Id = slot + ":" + key, Slot = slot, Name = name, Price = price, StartsOwned = price == 0 };
        }

        /// <summary>12X.2: a seasonal item (for sale only while the season is on).</summary>
        static AvatarItem X(string slot, string key, string name, long price, int color)
        {
            AvatarItem i = I(slot, key, name, price);
            i.Season = Christmas;
            i.DefaultColor = color;
            return i;
        }

        /// <summary>12X.2: the festive colour of an item (red for the Santa hat), or -1 when it has none.</summary>
        public static int DefaultColorOf(string id) { AvatarItem it = ById(id); return it == null ? -1 : it.DefaultColor; }

        /// <summary>Every item, slot by slot.</summary>
        public static readonly IReadOnlyList<AvatarItem> All = new[]
        {
            // tops (20)
            I(Top, "tee", "tee", 0), I(Top, "sweater", "sweater", 0), I(Top, "zipjacket", "zip jacket", 0),
            I(Top, "sweatshirt", "sweatshirt", 30),   // phase 12: the new-save default (navy); after the zip jacket so a rack opened on it steps on to the tank
            I(Top, "tank", "tank", 25), I(Top, "polo", "polo", 25), I(Top, "hoodie", "hoodie", 30), I(Top, "turtleneck", "turtleneck", 35), I(Top, "cardigan", "cardigan", 40), I(Top, "vest", "vest", 30),
            I(Top, "denimjacket", "work jacket", 85), I(Top, "bomber", "bomber", 100), I(Top, "raincoat", "raincoat", 90), I(Top, "overalls", "overalls", 80), I(Top, "poncho", "poncho", 110), I(Top, "sailor", "sailor top", 75), I(Top, "puffer", "puffer", 120),
            I(Top, "rockerjacket", "rocker jacket", 220), I(Top, "varsity", "team jacket", 200), I(Top, "stagecoat", "stage coat", 300), I(Top, "sequin", "sequin top", 340),
            // bottoms (12)
            I(Bottom, "jeans", "jeans", 0), I(Bottom, "shorts", "shorts", 0), I(Bottom, "skirt", "skirt", 0),
            I(Bottom, "denimshorts", "denim shorts", 30),   // phase 12: the new-save default (light blue)
            I(Bottom, "leggings", "leggings", 25), I(Bottom, "capris", "capris", 30), I(Bottom, "joggers", "joggers", 35),
            I(Bottom, "cargo", "cargo pants", 70), I(Bottom, "pleated", "pleated skirt", 80), I(Bottom, "flares", "flares", 90), I(Bottom, "tutu", "tutu", 120),
            I(Bottom, "stagepants", "stage pants", 230), I(Bottom, "sparkleskirt", "sparkle skirt", 260),
            // shoes (8)
            I(Shoes, "boots", "boots", 0), I(Shoes, "clogs", "sparkly clogs", 40), I(Shoes, "sneakers", "sneakers", 0), I(Shoes, "flats", "flats", 0),   // phase 12: clogs are the new-save default (lilac)
            I(Shoes, "sandals", "sandals", 25), I(Shoes, "hightops", "high tops", 40), I(Shoes, "rainboots", "rain boots", 70),
            I(Shoes, "platforms", "platforms", 110), I(Shoes, "glitterboots", "glitter boots", 240),
            // hair styles (14); the colour is separate
            I(Hair, "bob", "bob", 0), I(Hair, "ponytail", "ponytail", 0), I(Hair, "pigtails", "pigtails", 0),
            I(Hair, "bun", "bun", 25), I(Hair, "braid", "braid", 30), I(Hair, "fringe", "fringe", 30), I(Hair, "spacebuns", "space buns", 40), I(Hair, "long", "long", 40), I(Hair, "straight", "long straight", 40),
            I(Hair, "wavy", "wavy", 60), I(Hair, "pompoms", "pom poms", 70), I(Hair, "curls", "curls", 80), I(Hair, "afro", "big puff", 90), I(Hair, "mohawk", "mohawk", 100), I(Hair, "spikes", "spikes", 110),
            // hats (13 and none)
            I(Hat, "none", "no hat", 0), I(Hat, "beanie", "beanie", 0), I(Hat, "cap", "cap", 0),
            I(Hat, "headband", "headband", 20), I(Hat, "bucket", "bucket hat", 30), I(Hat, "bow", "big bow", 35), I(Hat, "partyhat", "party hat", 40), I(Hat, "flowers", "flower crown", 40),
            I(Hat, "beret", "beret", 60), I(Hat, "catears", "cat ears", 60), I(Hat, "sunhat", "sun hat", 70), I(Hat, "headphones", "headphones", 90),
            I(Hat, "tophat", "top hat", 120), I(Hat, "crown", "crown", 280),
            // glasses (6 and none)
            I(Glasses, "none", "no glasses", 0), I(Glasses, "round", "round", 0),
            I(Glasses, "square", "square", 25), I(Glasses, "shades", "shades", 30), I(Glasses, "cateye", "cat eye", 60), I(Glasses, "star", "star shades", 60), I(Glasses, "goggles", "goggles", 90), I(Glasses, "visor", "visor", 120),
            // bags (7 and none)
            I(Bag, "none", "no bag", 0), I(Bag, "backpack", "backpack", 0),
            I(Bag, "tote", "tote", 30), I(Bag, "beltbag", "belt bag", 40), I(Bag, "waistbag", "waist bag", 40), I(Bag, "satchel", "satchel", 60), I(Bag, "heartbag", "heart bag", 70), I(Bag, "bigpack", "trail pack", 120), I(Bag, "starbag", "star bag", 200),
            // the guitar she plays (9)
            I(Guitar, "acoustic", "acoustic", 0), I(Guitar, "electric", "electric", 0), I(Guitar, "ukulele", "ukulele", 40), I(Guitar, "bass", "bass", 90), I(Guitar, "starguitar", "star guitar", 250),
            // phase 11A: from the music shop (shapes of our own, no real maker's)
            I(Guitar, "banjo", "banjo", 60), I(Guitar, "cloud", "cloud guitar", 90), I(Guitar, "heart", "heart guitar", 120), I(Guitar, "bolt", "bolt guitar", 200),
            // Bellatrix (the dog; ids keep "dog", phase 12 rename): collars, bandanas and more (bandana, beanie, shades, phones and collar are the old backstage ids, so what she bought there stays hers)
            I(Dog, "none", "just bellatrix", 0), I(Dog, "bowtie", "bow tie", 0), I(Dog, "buckle", "buckle collar", 25),
            I(Dog, "bandana", "bandana", 25), I(Dog, "beanie", "beanie", 30), I(Dog, "shades", "shades", 30), I(Dog, "scarf", "scarf", 40), I(Dog, "partyhat", "party hat", 35),
            I(Dog, "flowers", "flower collar", 40), I(Dog, "phones", "headphones", 60), I(Dog, "collar", "spiked collar", 60), I(Dog, "crown", "crown", 220),
            // faces (8): four free friendly starters, four to buy; drawn as a decal on her head
            I(Face, "smile", "smile", 0), I(Face, "bigsmile", "big smile", 0), I(Face, "wink", "wink", 0), I(Face, "freckles", "freckles", 0),
            I(Face, "happy", "happy eyes", 25), I(Face, "cheeky", "cheeky", 30), I(Face, "blush", "rosy cheeks", 40), I(Face, "starry", "star eyes", 60),
            // stage lights (the old ids, so old purchases carry over)
            I(Lights, "tour", "tour mix", 0), I(Lights, "pink", "hot pink", 40), I(Lights, "cyan", "ice blue", 60), I(Lights, "gold", "gold", 90), I(Lights, "violet", "violet", 110),
            // 12X.2 (XMASWEAR): scarves and mittens, a new optional slot (a look from an old save has none: it wears "no scarf")
            I(Extra, "none", "nothing extra", 0),
            X(Extra, "scarf", "knitted scarf", 40, 4), X(Extra, "mittens", "mittens", 40, 4), X(Extra, "scarfmittens", "scarf and mittens", 70, 10),
            // 12X.2: the Christmas wear, hers (seasonal: on the racks only while the season is on, hers for good once bought)
            X(Hat, "santa", "santa hat", 60, 4), X(Hat, "elf", "elf hat", 60, 10), X(Hat, "antlers", "antlers headband", 50, 18), X(Hat, "earmuffs", "earmuffs", 45, 20),
            X(Top, "xmas_snow", "snowflake sweater", 90, 14), X(Top, "xmas_tree", "tree sweater", 90, 4), X(Top, "xmas_deer", "reindeer sweater", 90, 5),
            X(Top, "wintercoat", "winter coat", 150, 2), X(Top, "velvetdress", "red velvet dress", 150, 4),
            X(Shoes, "snowboots", "snow boots", 80, 19),
            // 12X.2: Bellatrix's
            X(Dog, "redbow", "red bow collar", 40, 4), X(Dog, "antlers", "antlers", 45, 18), X(Dog, "sweater", "knitted sweater", 90, 10), X(Dog, "jingle", "jingle bell collar", 50, 4),
        };

        /// <summary>
        /// 12X.2: is this item on the racks and shelves now? Everyday items always; a seasonal one only while its season is on (the caller says; Core cannot see the season).
        /// </summary>
        public static bool OnSale(AvatarItem item, bool seasonOn) { return item != null && (item.Season == null || seasonOn); }

        /// <summary>The items of a slot that are on the racks now (catalogue order). With the season off this is exactly the everyday items.</summary>
        public static List<AvatarItem> InSlot(string slot, bool seasonOn)
        {
            var l = new List<AvatarItem>();
            foreach (AvatarItem i in All) if (i.Slot == slot && OnSale(i, seasonOn)) l.Add(i);
            return l;
        }

        /// <summary>
        /// Phase 12 (advisor 2026-11-29 20:15): what a NEW save owns from the start on top of the free starters: the default look's items
        /// (<see cref="AvatarLook.NewSave"/>). They have a price, so an old save does not get them free; a new save is given them once
        /// (<see cref="AvatarRules.StartNewSave"/>). There is no socks slot, so the white crew socks are not an item.
        /// </summary>
        public static readonly IReadOnlyList<string> NewSaveOwned = new[] { "top:sweatshirt", "bottom:denimshorts", "shoes:clogs", "hair:straight", "bag:waistbag", "dog:buckle" };

        static Dictionary<string, AvatarItem> s_ById;

        /// <summary>The item with this id, or null.</summary>
        public static AvatarItem ById(string id)
        {
            if (id == null) return null;
            if (s_ById == null)
            {
                var d = new Dictionary<string, AvatarItem>();
                foreach (AvatarItem i in All) d[i.Id] = i;
                s_ById = d;
            }
            AvatarItem it;
            return s_ById.TryGetValue(id, out it) ? it : null;
        }

        /// <summary>The items of one slot, in catalogue order.</summary>
        public static List<AvatarItem> InSlot(string slot)
        {
            var l = new List<AvatarItem>();
            foreach (AvatarItem i in All) if (i.Slot == slot) l.Add(i);
            return l;
        }

        /// <summary>The first free item of a slot (what a slot falls back to).</summary>
        public static AvatarItem Starter(string slot)
        {
            foreach (AvatarItem i in All) if (i.Slot == slot && i.StartsOwned) return i;
            return null;
        }

        /// <summary>"zipjacket" from "top:zipjacket".</summary>
        public static string Key(string id)
        {
            int c = id == null ? -1 : id.IndexOf(':');
            return c < 0 ? id : id.Substring(c + 1);
        }

        /// <summary>The palette colour nearest an old swatch (a "#rrggbb"), by plain RGB distance. Used to carry old outfits, hair and guitar skins over.</summary>
        public static int NearestColor(string hex)
        {
            int r, g, b;
            if (!Parse(hex, out r, out g, out b)) return Pink;
            int best = 0; long bd = long.MaxValue;
            for (int i = 0; i < LegacyPaletteCount; i++)   // phase 12.1: not espresso, so an old save carries over exactly as before
            {
                int pr, pg, pb;
                Parse(PaletteHex[i], out pr, out pg, out pb);
                long d = (long)(pr - r) * (pr - r) + (long)(pg - g) * (pg - g) + (long)(pb - b) * (pb - b);
                if (d < bd) { bd = d; best = i; }
            }
            return best;
        }

        static bool Parse(string hex, out int r, out int g, out int b)
        {
            r = g = b = 0;
            if (hex == null || hex.Length != 7 || hex[0] != '#') return false;
            try
            {
                r = System.Convert.ToInt32(hex.Substring(1, 2), 16);
                g = System.Convert.ToInt32(hex.Substring(3, 2), 16);
                b = System.Convert.ToInt32(hex.Substring(5, 2), 16);
                return true;
            }
            catch (System.FormatException) { return false; }
        }
    }
}
