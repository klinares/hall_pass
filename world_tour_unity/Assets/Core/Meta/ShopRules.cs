using System.Collections.Generic;
using WorldTour.Core.Progress;

namespace WorldTour.Core.Meta
{
    /// <summary>What a shop good is: something she wears or holds (an avatar item, put on when bought) or a piece for her home (it goes in the put-away box).</summary>
    public enum GoodKind { Wear, Home }

    /// <summary>One rack, shelf or display in a shop: which kind of goods, and from which avatar slot or home category.</summary>
    public sealed class ShopRack
    {
        /// <summary>The scene's empty is "Rack_" + Key.</summary>
        public string Key;
        /// <summary>The name tag and card title ("tops", "seating", "guitars").</summary>
        public string Label;
        public GoodKind Kind;
        /// <summary>The avatar slot (Wear) or the home category (Home).</summary>
        public string Source;
    }

    /// <summary>One thing on a rack, either kind.</summary>
    public sealed class ShopGood
    {
        public string Id, Name;
        public long Price;
        public GoodKind Kind;
        public AvatarItem Item;
        public HomePiece Piece;
    }

    /// <summary>A walk-in shop: its scene, its words and its racks.</summary>
    public sealed class ShopInfo
    {
        /// <summary>"boutique", "furniture", "music", "pets": the interior name the scene's WorldPlace gives, and the door id (ShopDoor_ + Id).</summary>
        public string Id;
        public string Scene;
        /// <summary>The door's name tag and card title.</summary>
        public string Name;
        /// <summary>The big letters on the sign.</summary>
        public string Sign;
        public string DoorLine, Welcome, WelcomeLooking;
        public IReadOnlyList<ShopRack> Racks;
    }

    /// <summary>
    /// Phase 11A: the shop kit's rules, for every walk-in shop (the boutique, the furniture store, the music shop and the pet shop). Pure functions over the save;
    /// the 3D shop (BoutiqueGame in the World assembly) only draws them. A good she wears goes through <see cref="BoutiqueRules.Buy"/> (coins, hers, put on); a home
    /// piece through <see cref="HomeRules.Buy"/> (coins, one more in the put-away box). Coins only: fans are never touched, nothing bought is ever taken away.
    /// </summary>
    public static class ShopRules
    {
        public const string Boutique = "boutique", Furniture = "furniture", Music = "music", Pets = "pets";

        /// <summary>The home category of the stage lights sold in the music shop.</summary>
        public const string StageCategory = HomeCatalogue.Stage;

        static ShopRack Wear(string slot, string label = null) { return new ShopRack { Key = slot, Label = label ?? BoutiqueRules.RackName(slot), Kind = GoodKind.Wear, Source = slot }; }
        static ShopRack Home(string cat, string key = null, string label = null) { return new ShopRack { Key = key ?? cat, Label = label ?? HomeCatalogue.CategoryName(cat), Kind = GoodKind.Home, Source = cat }; }

        static List<ShopInfo> s_All;

        /// <summary>Every shop, boutique first.</summary>
        public static IReadOnlyList<ShopInfo> All
        {
            get
            {
                if (s_All != null) return s_All;
                var boutique = new List<ShopRack>();
                foreach (string slot in BoutiqueRules.RackSlots) boutique.Add(Wear(slot));
                var furniture = new List<ShopRack>();
                foreach (string cat in HomeCatalogue.Categories) if (cat != StageCategory) furniture.Add(Home(cat));
                s_All = new List<ShopInfo>
                {
                    new ShopInfo { Id = Boutique, Scene = "Interior_Boutique", Name = BoutiqueRules.DoorOutside, Sign = "BOUTIQUE",
                        DoorLine = BoutiqueRules.DoorLine, Welcome = BoutiqueRules.Welcome, WelcomeLooking = BoutiqueRules.WelcomeLooking, Racks = boutique },
                    new ShopInfo { Id = Furniture, Scene = "Interior_Furniture", Name = "furniture", Sign = "FURNITURE",
                        DoorLine = "beds, sofas, lamps and more. come in!", Welcome = "hi! everything here can go in your home.",
                        WelcomeLooking = "what you buy waits in your put-away box.", Racks = furniture },
                    new ShopInfo { Id = Music, Scene = "Interior_Music", Name = "music shop", Sign = "MUSIC",
                        DoorLine = "guitars and stage lights. come in!", Welcome = "hi! try a guitar at the mirror.",
                        WelcomeLooking = "stage lights go home with you.",
                        Racks = new List<ShopRack> { Wear(AvatarCatalogue.Guitar, "guitars"), Home(StageCategory, "stage", "stage lights") } },
                    new ShopInfo { Id = Pets, Scene = "Interior_Pets", Name = "pet shop", Sign = "PETS",
                        DoorLine = "treats for bellatrix. come in!", Welcome = "hi! bellatrix can try things at the mirror.",
                        WelcomeLooking = "beds and bowls go to your home.",
                        Racks = new List<ShopRack> { Wear(AvatarCatalogue.Dog, "bellatrix's looks"), Home(HomeCatalogue.Riff, "riffhome", "bellatrix's things") } },
                };
                return s_All;
            }
        }

        /// <summary>The shop with this id (the interior name), or null.</summary>
        public static ShopInfo ById(string id)
        {
            foreach (ShopInfo s in All) if (s.Id == id) return s;
            return null;
        }

        /// <summary>The shop whose scene this is, or null.</summary>
        public static ShopInfo ByScene(string scene)
        {
            foreach (ShopInfo s in All) if (s.Scene == scene) return s;
            return null;
        }

        /// <summary>12X.2: the extras rack (scarves and mittens), a boutique rack that exists only while the season is on.</summary>
        public static readonly ShopRack ExtrasRack = new ShopRack { Key = AvatarCatalogue.Extra, Label = "scarves and mittens", Kind = GoodKind.Wear, Source = AvatarCatalogue.Extra };

        /// <summary>
        /// 12X.2: a shop's racks now. With the season off these are exactly <see cref="ShopInfo.Racks"/> (today's); with it on the boutique also has the extras rack.
        /// Core cannot see the season, so the caller passes it in (the World assembly reads Season12.Active).
        /// </summary>
        public static IReadOnlyList<ShopRack> RacksFor(ShopInfo shop, bool seasonOn)
        {
            if (shop == null) return new List<ShopRack>();
            if (!seasonOn || shop.Id != Boutique) return shop.Racks;
            var l = new List<ShopRack>(shop.Racks);
            l.Add(ExtrasRack);
            return l;
        }

        /// <summary>12X.2: how many seasonal goods a shop has on its racks now (for the WT_XMAS rack log); 0 with the season off.</summary>
        public static int SeasonalCount(ShopInfo shop, bool seasonOn)
        {
            int n = 0;
            if (shop == null || !seasonOn) return 0;
            foreach (ShopRack r in RacksFor(shop, true))
                foreach (ShopGood g in Goods(r, true)) if (g.Item != null && g.Item.Seasonal) n++;
            return n;
        }

        /// <summary>The goods on a rack, in catalogue order, with the season off (today's) (a wear rack keeps its "none" item: she can take a hat off).</summary>
        public static List<ShopGood> Goods(ShopRack rack) { return Goods(rack, false); }

        /// <summary>12X.2: the goods on a rack now; the season's wear only while <paramref name="seasonOn"/>.</summary>
        public static List<ShopGood> Goods(ShopRack rack, bool seasonOn)
        {
            var l = new List<ShopGood>();
            if (rack == null) return l;
            if (rack.Kind == GoodKind.Wear)
                foreach (AvatarItem it in AvatarCatalogue.InSlot(rack.Source, seasonOn)) l.Add(new ShopGood { Id = it.Id, Name = it.Name, Price = it.Price, Kind = GoodKind.Wear, Item = it });
            else
                foreach (HomePiece p in HomeCatalogue.InCategory(rack.Source, seasonOn)) l.Add(new ShopGood { Id = p.Id, Name = p.Name, Price = p.Price, Kind = GoodKind.Home, Piece = p });
            return l;
        }

        /// <summary>The good with this id on any rack, or null.</summary>
        public static ShopGood Good(string id)
        {
            AvatarItem it = AvatarCatalogue.ById(id);
            if (it != null) return new ShopGood { Id = it.Id, Name = it.Name, Price = it.Price, Kind = GoodKind.Wear, Item = it };
            HomePiece p = HomeCatalogue.ById(id);
            if (p != null) return new ShopGood { Id = p.Id, Name = p.Name, Price = p.Price, Kind = GoodKind.Home, Piece = p };
            return null;
        }

        /// <summary>
        /// What a good is to her: a wear good as the boutique says (yours, wearing, can buy, too much). A home piece can be bought again and again (a second chair):
        /// a free starter is Yours, anything else CanBuy or TooMuch whatever she has; <see cref="HomeCount"/> says how many she has.
        /// </summary>
        public static ItemState StateOf(SaveBlob s, ShopGood g)
        {
            if (g.Kind == GoodKind.Wear) return BoutiqueRules.StateOf(s, g.Item);
            if (g.Piece.Starter) return ItemState.Yours;
            return CoinRules.Coins(s) >= g.Price ? ItemState.CanBuy : ItemState.TooMuch;
        }

        /// <summary>How many of a home piece she has (standing anywhere or in the box).</summary>
        public static int HomeCount(SaveBlob s, ShopGood g) { return g.Kind == GoodKind.Home ? HomeRules.Count(s, g.Id) : 0; }

        /// <summary>
        /// Buys a good with coins (never fans). Wear: it is hers and on at once, in the color and pattern she tried. Home: one more of it is in her put-away box.
        /// Unknown, free or (wear) already hers, or short of coins changes nothing.
        /// </summary>
        public static BuyResult Buy(SaveBlob s, string id, int color = 0, int pattern = 0)
        {
            ShopGood g = Good(id);
            if (g == null) return new BuyResult { Reason = BuyReason.Unknown };
            if (g.Kind == GoodKind.Wear) return BoutiqueRules.Buy(s, id, color, pattern);
            if (g.Price <= 0) return new BuyResult { Reason = BuyReason.Owned };
            long need = g.Price - CoinRules.Coins(s);
            if (need > 0) return new BuyResult { Reason = BuyReason.Short, Need = need };
            return HomeRules.Buy(s, id) ? new BuyResult { Ok = true } : new BuyResult { Reason = BuyReason.Unknown };
        }

        // ---------- the words (lower case, 12 words or fewer) ----------

        public const string BoughtHome = "yours! it is in your put-away box.";
        public const string Exit = "exit";
        public const string LeaveLine = "back out to the street?";

        public static string AtHome(int n) { return n == 1 ? "1 at home" : n + " at home"; }
        public static string RackLine(ShopRack r) { return r.Kind == GoodKind.Wear ? "pick a look from " + (r.Label.Contains("'s ") ? "" : "the ") + r.Label + "." : "pick something for your home."; }

        /// <summary>Every sentence a shop says, for the word-count test.</summary>
        public static IEnumerable<string> AllLines()
        {
            yield return BoughtHome; yield return LeaveLine; yield return AtHome(1); yield return AtHome(12);
            foreach (ShopInfo s in All)
            {
                yield return s.DoorLine; yield return s.Welcome; yield return s.WelcomeLooking; yield return s.Name;
                foreach (ShopRack r in s.Racks) { yield return RackLine(r); yield return r.Label; }
            }
        }
    }
}
