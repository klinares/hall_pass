using WorldTour.Core.Meta;
using WorldTour.World.Characters12;
using WorldTour.World.Wardrobe;

namespace WorldTour.World.XmasPeople
{
    /// <summary>What a townsperson wears in the season: the winter version of a look (a coat, long trousers, boots, and a woolly hat or earmuffs plus a scarf).</summary>
    public struct WinterSpec
    {
        public AvatarLook Look;
        /// <summary>True: earmuffs (the look carries no hat); false: the look's beanie.</summary>
        public bool Muffs;
        /// <summary>Palette colours of the scarf, its stripe, and the earmuffs.</summary>
        public int Scarf, Stripe, MuffColor;
    }

    /// <summary>
    /// 12X.1 polish (XMASPEOPLE): the winter wardrobe of the Hub12 townspeople. Pure data (no engine objects): a table by prefab name (Folk12_*, Crew12_*), then by body type, of
    /// catalogue ids and palette colours, so the clothes are the game's own items and every body of one prefab shares one mesh, as the summer looks did. Hair, skin, face,
    /// glasses and bag stay what they were (they are who the person is).
    /// </summary>
    public static class Xmas12Wardrobe
    {
        struct Row
        {
            public string Who, Top; public int TopC; public string Bottom; public int BotC; public int Boots; public string Hat; public int HatC; public int Scarf, Stripe;
            public Row(string who, string top, int topC, string bottom, int botC, int boots, string hat, int hatC, int scarf, int stripe)
            { Who = who; Top = top; TopC = topC; Bottom = bottom; BotC = botC; Boots = boots; Hat = hat; HatC = hatC; Scarf = scarf; Stripe = stripe; }
        }

        // Hat "muffs" = earmuffs (hat:none in the look). Colours: 4 red, 2 navy, 20 white, 21 cream, 22 grey, 10 green, 14 blue, 7 yellow, 15 lilac, 3 pink, 5 wine, 12 teal, 19 brown, 23 black
        static readonly Row[] Rows =
        {
            new Row("Folk12_Mom",     "top:puffer",    4,  "bottom:jeans",    2,  19, "hat:beanie", 21, 21, 4),
            new Row("Folk12_Dad",     "top:puffer",    2,  "bottom:cargo",    22, 19, "hat:beanie", 22, 4,  20),
            new Row("Folk12_Grandma", "top:raincoat",  5,  "bottom:leggings", 23, 23, "muffs",      21, 20, 4),
            new Row("Folk12_Grandpa", "top:denimjacket", 19, "bottom:jeans",  2,  23, "hat:beanie", 2,  10, 20),
            new Row("Folk12_Boy",     "top:puffer",    7,  "bottom:cargo",    2,  19, "hat:beanie", 4,  14, 20),
            new Row("Folk12_Kid",     "top:puffer",    13, "bottom:leggings", 16, 23, "muffs",      3,  20, 3),
            new Row("Crew12_Mint",    "top:puffer",    12, "bottom:jeans",    2,  19, "hat:beanie", 20, 4,  20),
            new Row("Crew12_Orange",  "top:puffer",    6,  "bottom:jeans",    23, 19, "hat:beanie", 23, 22, 6),
            new Row("Crew12_Yellow",  "top:raincoat",  16, "bottom:leggings", 23, 23, "muffs",      7,  21, 16),
        };

        // fallback by body type: Woman, Man, ElderWoman, ElderMan, Boy, Kid (and the Star's girl body)
        static Row Generic(Body12 b)
        {
            switch (b)
            {
                case Body12.Man: return new Row("", "top:puffer", 14, "bottom:jeans", 2, 19, "hat:beanie", 22, 4, 20);
                case Body12.ElderMan: return new Row("", "top:denimjacket", 19, "bottom:jeans", 2, 23, "hat:beanie", 2, 10, 20);
                case Body12.ElderWoman: return new Row("", "top:raincoat", 5, "bottom:leggings", 23, 23, "muffs", 21, 20, 4);
                case Body12.Boy: return new Row("", "top:puffer", 7, "bottom:cargo", 2, 19, "hat:beanie", 4, 14, 20);
                case Body12.Kid: return new Row("", "top:puffer", 13, "bottom:leggings", 16, 23, "muffs", 3, 20, 3);
                default: return new Row("", "top:puffer", 4, "bottom:jeans", 2, 19, "hat:beanie", 21, 21, 4);
            }
        }

        /// <summary>The prefab name without the "(Clone)" tail or spaces.</summary>
        public static string WhoOf(string objectName)
        {
            if (string.IsNullOrEmpty(objectName)) return "";
            int i = objectName.IndexOf(" (", System.StringComparison.Ordinal);
            if (i >= 0) objectName = objectName.Substring(0, i);
            return objectName.Replace("(Clone)", "").Trim();
        }

        public static WinterSpec Winter(AvatarLook src, Body12 body, string who)
        {
            Row r = Generic(body);
            for (int i = 0; i < Rows.Length; i++) if (Rows[i].Who == who) { r = Rows[i]; break; }
            AvatarLook l = src != null ? src.Clone() : AvatarLook.Default();
            l.Top = new AvatarPick(r.Top, r.TopC, 0);
            l.Bottom = new AvatarPick(r.Bottom, r.BotC, 0);
            l.Shoes = new AvatarPick("shoes:boots", r.Boots, 0);
            bool muffs = r.Hat == "muffs";
            l.Hat = muffs ? new AvatarPick("hat:none", 0, 0) : new AvatarPick(r.Hat, r.HatC, 0);
            return new WinterSpec { Look = l, Muffs = muffs, Scarf = r.Scarf, Stripe = r.Stripe, MuffColor = r.HatC };
        }

        /// <summary>Bare arms, bare shoulders, short or no trousers, a skirt or open shoes: what nobody wears in the season.</summary>
        public static bool IsSummer(AvatarLook l)
        {
            if (l == null || l.Top == null || l.Bottom == null || l.Shoes == null) return true;
            string top = AvatarCatalogue.Key(l.Top.Id), bot = AvatarCatalogue.Key(l.Bottom.Id), sh = AvatarCatalogue.Key(l.Shoes.Id);
            if (AvatarParts.SleeveOf(top) != AvatarParts.Sleeve.Long) return true;
            if (Items12.BottomOf(bot).Length != Items12.Leg.Full || Items12.BottomOf(bot).Skirt != Items12.Skirt.None) return true;
            Items12.Shoe s = Items12.ShoeOf(sh);
            if (s.BareFoot || s.Kind == Items12.ShoeKind.Sandal || s.Kind == Items12.ShoeKind.Clog) return true;
            return false;
        }

        /// <summary>A look that is dressed for the cold on its own (no summer part, and a hat on, or earmuffs and a scarf are added to it).</summary>
        public static bool IsWinter(AvatarLook l) { return !IsSummer(l); }
    }
}
