using WorldTour.World.Wardrobe;

namespace WorldTour.World.Characters12
{
    /// <summary>
    /// Phase 12.1 (CHAR12b): what each catalogue id looks like on the new bodies, as a handful of features per id (sleeves from AvatarParts.SleeveOf, then neck, front,
    /// pockets, length, cloth and extras). Every one of the 20 tops, 12 bottoms and 8 shoes has its own entry. The new-save default look (builder RENAME adds the ids:
    /// a navy sweatshirt, light denim shorts, lilac sparkly clogs) is matched by name, so the shape is there whatever exact id is chosen; the
    /// lead passed the final ids (top:sweatshirt, bottom:denimshorts, shoes:clogs, bag:waistbag; hair:straight in Hair12; dog:buckle in Dog12).
    /// </summary>
    public static class Items12
    {
        public enum Neck { Crew, Scoop, VNeck, Stand, Polo, Turtle, Hood, Sailor, Lapel, Shirt }
        public enum Front { None, Zip, Buttons, Placket, Toggles, OffZip }
        public enum Pock { None, Kangaroo, Chest2, Hip2 }
        public enum Cloth { Cloth, Knit, Denim, Leather, Quilted, Sequin, Rain, Satin, Fleece }

        public struct Top
        {
            public AvatarParts.Sleeve Sleeve;
            /// <summary>Hem: 0 at the waist, 1 at the seat; above 1 a coat skirt hangs below (raincoat, poncho).</summary>
            public float Hem;
            public bool Band, Cuffs, Studs, Bib, Cape, Tails, Puffs, Gold, Patch, SleeveStripes, Inner;
            public Neck Neck;
            public Front Front;
            public Pock Pockets;
            public Cloth Mat;
            /// <summary>Band and trim in the contrast colour (team jacket, sailor top) instead of a shade.</summary>
            public bool ContrastTrim;
            /// <summary>12X.2: a dress (hides the bottom while worn), fur trim at neck and cuffs, and which Christmas motif a sweater has on its chest (0 none).</summary>
            public bool Dress, Fur;
            public int Motif;
        }

        public enum Leg { Full, Capri, Shorts, None }
        public enum Fit { Regular, Tight, Loose, Flared, Jogger }
        public enum Skirt { None, ALine, Pleated, Tutu }

        public struct Bottom
        {
            public Leg Length;
            public Fit Fit;
            public Skirt Skirt;
            public Cloth Mat;
            public bool Waistband, Button, Belt, Stripe, CargoPockets, Drawstring, Rolled, GoldStripe;
            /// <summary>The skirt's hem as a fraction of the way from the hip joint to the knee (above 1: below the knee).</summary>
            public float SkirtLen;
        }

        public enum ShoeKind { Sneaker, HighTop, Boot, RainBoot, GlitterBoot, Flat, Sandal, Platform, Clog }

        public struct Shoe
        {
            public ShoeKind Kind;
            /// <summary>How far up the leg the shaft goes (fraction of the ankle-to-knee height; 0 = a low shoe).</summary>
            public float Shaft;
            public bool Socks, Glitter, Laces, WhiteSole, Bow, BareFoot;
            /// <summary>12X.2: a fluffy white cuff at the top of the shaft (snow boots).</summary>
            public bool Fur;
        }

        static bool Has(string key, string part) { return key != null && key.Contains(part); }

        public static Top TopOf(string key)
        {
            var t = new Top { Sleeve = AvatarParts.SleeveOf(key), Hem = 0.62f, Neck = Neck.Crew, Mat = Cloth.Cloth };
            switch (key)
            {
                case "tee": break;
                case "sweater": t.Hem = 0.56f; t.Band = true; t.Cuffs = true; t.Mat = Cloth.Knit; break;
                case "zipjacket": t.Hem = 0.52f; t.Band = true; t.Cuffs = true; t.Neck = Neck.Stand; t.Front = Front.Zip; break;
                case "tank": t.Neck = Neck.Scoop; break;
                case "polo": t.Neck = Neck.Polo; t.Front = Front.Placket; break;
                case "hoodie": t.Hem = 0.52f; t.Band = true; t.Cuffs = true; t.Neck = Neck.Hood; t.Pockets = Pock.Kangaroo; t.Mat = Cloth.Fleece; break;
                case "turtleneck": t.Hem = 0.6f; t.Neck = Neck.Turtle; t.Mat = Cloth.Knit; break;
                case "cardigan": t.Hem = 0.75f; t.Band = true; t.Cuffs = true; t.Neck = Neck.VNeck; t.Front = Front.Buttons; t.Mat = Cloth.Knit; t.Inner = true; break;
                case "vest": t.Hem = 0.62f; t.Neck = Neck.VNeck; t.Front = Front.Buttons; t.Pockets = Pock.Hip2; t.Inner = true; break;
                case "denimjacket": t.Hem = 0.52f; t.Band = true; t.Cuffs = true; t.Neck = Neck.Shirt; t.Front = Front.Buttons; t.Pockets = Pock.Chest2; t.Mat = Cloth.Denim; break;
                case "bomber": t.Hem = 0.42f; t.Band = true; t.Cuffs = true; t.Neck = Neck.Stand; t.Front = Front.Zip; t.Mat = Cloth.Satin; break;
                case "raincoat": t.Hem = 1.9f; t.Neck = Neck.Hood; t.Front = Front.Toggles; t.Pockets = Pock.Hip2; t.Mat = Cloth.Rain; break;
                case "overalls": t.Bib = true; break;
                case "poncho": t.Cape = true; t.Hem = 0.6f; t.Mat = Cloth.Knit; break;
                case "sailor": t.Hem = 0.58f; t.Neck = Neck.Sailor; t.Cuffs = true; t.ContrastTrim = true; break;
                case "puffer": t.Hem = 0.55f; t.Band = true; t.Cuffs = true; t.Neck = Neck.Stand; t.Front = Front.Zip; t.Puffs = true; t.Mat = Cloth.Quilted; break;
                case "rockerjacket": t.Hem = 0.45f; t.Cuffs = true; t.Neck = Neck.Lapel; t.Front = Front.OffZip; t.Studs = true; t.Mat = Cloth.Leather; break;
                case "varsity": t.Hem = 0.5f; t.Band = true; t.Cuffs = true; t.Neck = Neck.Stand; t.Front = Front.Buttons; t.Patch = true; t.SleeveStripes = true; t.ContrastTrim = true; break;
                case "stagecoat": t.Hem = 0.6f; t.Cuffs = true; t.Neck = Neck.Lapel; t.Front = Front.Buttons; t.Tails = true; t.Gold = true; t.Mat = Cloth.Satin; break;
                case "sequin": t.Neck = Neck.Scoop; t.Mat = Cloth.Sequin; break;
                // 12X.2 (XMASWEAR): the Christmas tops. Sweaters are knits with their own motif (the pattern picker does not apply); the coat is a long wool coat with a fur collar
                // and cuffs; the dress is velvet, short-sleeved, and its skirt (the coat-skirt kit) hides the bottom while worn.
                case "xmas_snow": t.Hem = 0.56f; t.Band = true; t.Cuffs = true; t.Mat = Cloth.Knit; t.Motif = 1; break;
                case "xmas_tree": t.Hem = 0.56f; t.Band = true; t.Cuffs = true; t.Mat = Cloth.Knit; t.Motif = 2; break;
                case "xmas_deer": t.Hem = 0.56f; t.Band = true; t.Cuffs = true; t.Mat = Cloth.Knit; t.Motif = 3; break;
                case "wintercoat": t.Hem = 1.4f; t.Cuffs = true; t.Neck = Neck.Stand; t.Front = Front.Buttons; t.Pockets = Pock.Hip2; t.Fur = true; break;
                case "velvetdress": t.Sleeve = AvatarParts.Sleeve.Short; t.Hem = 1.3f; t.Neck = Neck.Scoop; t.Mat = Cloth.Satin; t.Dress = true; t.Fur = true; break;
                case "sweatshirt": t.Sleeve = AvatarParts.Sleeve.Long; t.Hem = 0.56f; t.Band = true; t.Cuffs = true; t.Mat = Cloth.Fleece; break;
                default:
                    // a new default-look top (RENAME): a sweatshirt is a crew-neck fleece with a ribbed hem and cuffs
                    if (Has(key, "sweat") || Has(key, "crew") || Has(key, "jumper")) { t.Sleeve = AvatarParts.Sleeve.Long; t.Hem = 0.56f; t.Band = true; t.Cuffs = true; t.Mat = Cloth.Fleece; }
                    break;
            }
            return t;
        }

        public static Bottom BottomOf(string key)
        {
            var b = new Bottom { Length = Leg.Full, Fit = Fit.Regular, Mat = Cloth.Cloth, Waistband = true };
            switch (key)
            {
                case "jeans": b.Mat = Cloth.Denim; b.Button = true; b.Stripe = false; break;
                case "shorts": b.Length = Leg.Shorts; b.Rolled = false; break;
                case "skirt": b.Length = Leg.None; b.Skirt = Skirt.ALine; b.SkirtLen = 0.82f; break;
                case "leggings": b.Fit = Fit.Tight; b.Waistband = false; b.Mat = Cloth.Knit; break;
                case "capris": b.Length = Leg.Capri; b.Fit = Fit.Regular; break;
                case "joggers": b.Fit = Fit.Jogger; b.Stripe = true; b.Drawstring = true; b.Mat = Cloth.Fleece; break;
                case "cargo": b.Fit = Fit.Loose; b.CargoPockets = true; b.Belt = true; break;
                case "pleated": b.Length = Leg.None; b.Skirt = Skirt.Pleated; b.SkirtLen = 0.72f; break;
                case "flares": b.Fit = Fit.Flared; b.Mat = Cloth.Denim; b.Button = true; break;
                case "tutu": b.Length = Leg.None; b.Skirt = Skirt.Tutu; b.SkirtLen = 0.5f; break;
                case "stagepants": b.Fit = Fit.Tight; b.GoldStripe = true; b.Belt = true; b.Mat = Cloth.Satin; break;
                case "sparkleskirt": b.Length = Leg.None; b.Skirt = Skirt.ALine; b.SkirtLen = 0.75f; b.Mat = Cloth.Sequin; break;
                case "denimshorts": b.Length = Leg.Shorts; b.Mat = Cloth.Denim; b.Button = true; b.Rolled = true; break;
                default:
                    // a new default-look bottom (RENAME): light denim shorts with a rolled hem and a button
                    if (Has(key, "short")) { b.Length = Leg.Shorts; b.Mat = Has(key, "denim") || Has(key, "jean") ? Cloth.Denim : Cloth.Cloth; b.Button = true; b.Rolled = true; }
                    else if (Has(key, "skirt")) { b.Length = Leg.None; b.Skirt = Skirt.ALine; b.SkirtLen = 0.8f; }
                    else if (Has(key, "denim") || Has(key, "jean")) { b.Mat = Cloth.Denim; b.Button = true; }
                    break;
            }
            return b;
        }

        public static Shoe ShoeOf(string key)
        {
            var s = new Shoe { Kind = ShoeKind.Sneaker, Laces = true, WhiteSole = true };
            switch (key)
            {
                case "boots": s = new Shoe { Kind = ShoeKind.Boot, Shaft = 0.32f }; break;
                case "sneakers": break;
                case "flats": s = new Shoe { Kind = ShoeKind.Flat, Bow = true }; break;
                case "sandals": s = new Shoe { Kind = ShoeKind.Sandal, BareFoot = true }; break;
                case "hightops": s = new Shoe { Kind = ShoeKind.HighTop, Shaft = 0.16f, Laces = true, WhiteSole = true }; break;
                case "rainboots": s = new Shoe { Kind = ShoeKind.RainBoot, Shaft = 0.78f }; break;
                case "platforms": s = new Shoe { Kind = ShoeKind.Platform }; break;
                case "glitterboots": s = new Shoe { Kind = ShoeKind.GlitterBoot, Shaft = 0.5f, Glitter = true }; break;
                case "snowboots": s = new Shoe { Kind = ShoeKind.Boot, Shaft = 0.5f, WhiteSole = true, Fur = true }; break;   // 12X.2
                case "clogs": s = new Shoe { Kind = ShoeKind.Clog, Glitter = true }; break;   // the new-save sparkly clogs: open heel, bare feet (there is no socks slot)
                default:
                    if (Has(key, "clog")) s = new Shoe { Kind = ShoeKind.Clog, Glitter = true };
                    break;
            }
            return s;
        }

        /// <summary>Bags (7 and the new crossbody waist bag): how each is carried.</summary>
        public enum BagKind { None, Backpack, Tote, BeltBag, Satchel, HeartBag, BigPack, StarBag, CrossWaist }

        public static BagKind BagOf(string key)
        {
            switch (key)
            {
                case "none": return BagKind.None;
                case "backpack": return BagKind.Backpack;
                case "tote": return BagKind.Tote;
                case "beltbag": return BagKind.BeltBag;
                case "satchel": return BagKind.Satchel;
                case "heartbag": return BagKind.HeartBag;
                case "bigpack": return BagKind.BigPack;
                case "starbag": return BagKind.StarBag;
                case "waistbag": return BagKind.CrossWaist;
            }
            if (Has(key, "waist") || Has(key, "cross") || Has(key, "fanny") || Has(key, "sling")) return BagKind.CrossWaist;
            return key == null ? BagKind.None : BagKind.Backpack;
        }
    }
}

namespace WorldTour.World.Characters12
{
    /// <summary>12X.2 (XMASWEAR): the scarf and mittens slot ("extra:scarf", "extra:mittens", "extra:scarfmittens"; "none" wears nothing).</summary>
    public static class Extras12
    {
        public static bool Scarf(string key) { return key == "scarf" || key == "scarfmittens"; }
        public static bool Mittens(string key) { return key == "mittens" || key == "scarfmittens"; }
    }
}
