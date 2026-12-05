using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using WorldTour.Core.Meta;
using WorldTour.Core.Progress;

namespace WorldTour.Core.Tests
{
    /// <summary>12X.2 (XMASWEAR): the Christmas wear in the catalogue, the season filter on the racks, owned seasonal items worn all year, old saves, the new slot in the save.</summary>
    public class Xmas12WearTests
    {
        const string Day = "2026-12-05";

        static readonly string[] Hers =
        {
            "hat:santa", "hat:elf", "hat:antlers", "hat:earmuffs", "top:xmas_snow", "top:xmas_tree", "top:xmas_deer", "top:wintercoat", "top:velvetdress", "shoes:snowboots",
            "extra:scarf", "extra:mittens", "extra:scarfmittens",
        };
        static readonly string[] Dogs = { "dog:redbow", "dog:antlers", "dog:sweater", "dog:jingle" };

        static ShopRack RackOf(string shopId, string source) { return ShopRules.RacksFor(ShopRules.ById(shopId), true).First(r => r.Source == source); }

        [Test]
        public void EveryNewId_IsInTheCatalogue_Priced40To150_AndSeasonal()
        {
            foreach (string id in Hers.Concat(Dogs))
            {
                AvatarItem it = AvatarCatalogue.ById(id);
                Assert.IsNotNull(it, id);
                Assert.IsTrue(it.Seasonal, id);
                Assert.AreEqual(AvatarCatalogue.Christmas, it.Season, id);
                Assert.That(it.Price, Is.InRange(40, 150), id);
                Assert.IsFalse(it.StartsOwned, id);
                Assert.AreEqual(it.Name.ToLowerInvariant(), it.Name, id);
                Assert.That(it.DefaultColor, Is.InRange(0, AvatarCatalogue.PaletteHex.Count - 1), id + " has a festive colour");
            }
            long max = Hers.Concat(Dogs).Max(i => AvatarCatalogue.ById(i).Price);
            Assert.AreEqual(150, max);
            Assert.AreEqual(150, AvatarCatalogue.ById("top:wintercoat").Price);
            Assert.AreEqual(150, AvatarCatalogue.ById("top:velvetdress").Price, "the dress and the coat are the dearest");
            Assert.AreEqual(Hers.Length + Dogs.Length, AvatarCatalogue.All.Count(i => i.Seasonal), "nothing else is seasonal");
            foreach (string id in new[] { "top:xmas_snow", "top:xmas_tree", "top:xmas_deer" }) Assert.IsFalse(AvatarCatalogue.ItemTakesPattern(id), id + " is its own pattern");
            Assert.IsTrue(AvatarCatalogue.ItemTakesPattern("top:hoodie"));
            Assert.IsTrue(AvatarCatalogue.ItemTakesPattern("top:wintercoat"));
            Assert.IsFalse(AvatarCatalogue.ItemTakesPattern("hat:santa"));
        }

        [Test]
        public void SeasonOff_RacksAreExactlyToday()
        {
            foreach (ShopInfo shop in ShopRules.All)
            {
                CollectionAssert.AreEqual(shop.Racks, ShopRules.RacksFor(shop, false), shop.Id + ": the same racks");
                foreach (ShopRack r in shop.Racks)
                {
                    List<ShopGood> off = ShopRules.Goods(r, false);
                    Assert.IsFalse(off.Any(g => g.Item != null && g.Item.Seasonal), r.Key + ": no seasonal good with the season off");
                    CollectionAssert.AreEqual(ShopRules.Goods(r).Select(g => g.Id), off.Select(g => g.Id), r.Key + ": the old call is the season-off call");
                }
                Assert.AreEqual(0, ShopRules.SeasonalCount(shop, false), shop.Id);
            }
            CollectionAssert.DoesNotContain(ShopRules.RacksFor(ShopRules.ById(ShopRules.Boutique), false).Select(r => r.Key), AvatarCatalogue.Extra);
            foreach (string slot in AvatarCatalogue.Slots) Assert.IsFalse(AvatarCatalogue.InSlot(slot, false).Any(i => i.Seasonal), slot);
        }

        [Test]
        public void SeasonOn_TheSeasonalItemsAreOnTheRacks()
        {
            var seen = new HashSet<string>();
            foreach (string shopId in new[] { ShopRules.Boutique, ShopRules.Pets })
                foreach (ShopRack r in ShopRules.RacksFor(ShopRules.ById(shopId), true))
                    foreach (ShopGood g in ShopRules.Goods(r, true)) if (g.Item != null && g.Item.Seasonal) seen.Add(g.Id);
            foreach (string id in Hers.Concat(Dogs)) Assert.IsTrue(seen.Contains(id), id + " is on a rack with the season on");
            Assert.AreEqual(Hers.Length, ShopRules.SeasonalCount(ShopRules.ById(ShopRules.Boutique), true));
            Assert.AreEqual(Dogs.Length, ShopRules.SeasonalCount(ShopRules.ById(ShopRules.Pets), true));
            Assert.AreEqual(0, ShopRules.SeasonalCount(ShopRules.ById(ShopRules.Furniture), true));
            Assert.AreEqual(ShopRules.ById(ShopRules.Boutique).Racks.Count + 1, ShopRules.RacksFor(ShopRules.ById(ShopRules.Boutique), true).Count, "the extras rack joins the boutique");
            Assert.AreEqual(ShopRules.ById(ShopRules.Pets).Racks.Count, ShopRules.RacksFor(ShopRules.ById(ShopRules.Pets), true).Count);
            // seasonal items come after the everyday ones of their rack (a rack opened on a worn item steps on as before)
            List<ShopGood> tops = ShopRules.Goods(RackOf(ShopRules.Boutique, AvatarCatalogue.Top), true);
            Assert.AreEqual("top:xmas_snow", tops[tops.Count - 5].Id);
            Assert.AreEqual("extra:none", ShopRules.Goods(RackOf(ShopRules.Boutique, AvatarCatalogue.Extra), true)[0].Id, "she can take a scarf off");
        }

        [Test]
        public void BuyingASeasonalItem_TakesCoins_AndItStaysHersForever()
        {
            SaveBlob s = SaveBlob.Defaults(Day);
            s.Fans.Coins += 500;
            long before = CoinRules.Coins(s);
            BuyResult r = ShopRules.Buy(s, "hat:santa", 4, 0);
            Assert.IsTrue(r.Ok);
            Assert.AreEqual(before - 60, CoinRules.Coins(s));
            Assert.IsTrue(AvatarRules.Owns(s, "hat:santa"));
            Assert.AreEqual("hat:santa", AvatarRules.Look(s).Hat.Id, "bought and put on");
            Assert.AreEqual(4, AvatarRules.Look(s).Hat.Color);
            Assert.AreEqual(ItemState.Wearing, BoutiqueRules.StateOf(s, AvatarCatalogue.ById("hat:santa")));
            Assert.AreEqual(BuyReason.Owned, ShopRules.Buy(s, "hat:santa").Reason, "no second charge");
            // the sweaters take no pattern even when one is asked for
            Assert.IsTrue(ShopRules.Buy(s, "top:xmas_tree", 4, 3).Ok);
            Assert.AreEqual(0, AvatarRules.Look(s).Top.Pattern);
            Assert.IsTrue(ShopRules.Buy(s, "top:velvetdress", 4, 2).Ok);
            Assert.AreEqual(2, AvatarRules.Look(s).Top.Pattern, "the dress takes a pattern like any top");
        }

        [Test]
        public void AnOwnedSeasonalItem_StaysWearable_WithTheSeasonOff()
        {
            SaveBlob s = SaveBlob.Defaults(Day);
            AvatarRules.Grant(s, "hat:antlers"); AvatarRules.Grant(s, "extra:scarf"); AvatarRules.Grant(s, "dog:sweater");
            Assert.IsTrue(BoutiqueRules.WearOwned(s, "hat:antlers", 18, 0));
            Assert.IsTrue(BoutiqueRules.WearOwned(s, "extra:scarf", 4, 0));
            AvatarLook l = AvatarRules.Look(s);
            l.Dog = new AvatarPick("dog:sweater", 10); AvatarRules.Wear(s, l);
            // the save round-trip (this is "a new year, the season is off"): the look keeps all three, nothing is cleaned away
            SaveBlob b = SaveJson.Load(SaveJson.ToText(s), Day).Blob;
            AvatarLook r = AvatarRules.Look(b);
            Assert.AreEqual("hat:antlers", r.Hat.Id);
            Assert.AreEqual("extra:scarf", r.Extra.Id);
            Assert.AreEqual(4, r.Extra.Color);
            Assert.AreEqual("dog:sweater", r.Dog.Id);
            // an item she does not own is cleaned away as before
            AvatarLook bad = AvatarRules.Look(b); bad.Hat = new AvatarPick("hat:santa", 4); bad.Extra = new AvatarPick("extra:mittens", 4);
            AvatarLook clean = AvatarRules.Clean(b, bad);
            Assert.AreEqual("hat:none", clean.Hat.Id);
            Assert.AreEqual("extra:none", clean.Extra.Id);
            // with the season off an owned item is not on a rack to buy again, but it is hers (the editor lists what she owns)
            Assert.IsFalse(ShopRules.Goods(RackOf(ShopRules.Boutique, AvatarCatalogue.Hat), false).Any(g => g.Id == "hat:antlers"));
        }

        [Test]
        public void TheNewSlot_RoundTripsInTheSave_AndIsWrittenOnlyWhenWorn()
        {
            SaveBlob s = SaveBlob.Defaults(Day);
            string plain = SaveJson.ToText(s);
            Assert.IsFalse(plain.Contains("extra"), "nothing worn in the new slot: an old save's text does not change");
            AvatarRules.Grant(s, "extra:scarfmittens");
            AvatarRules.Wear(s, BoutiqueRules.TryLook(s, AvatarCatalogue.ById("extra:scarfmittens"), 10, 0));
            string text = SaveJson.ToText(s);
            StringAssert.Contains("\"extra\":\"extra:scarfmittens|10|0\"", text);
            SaveBlob b = SaveJson.Load(text, Day).Blob;
            Assert.AreEqual(text, SaveJson.ToText(b));
            Assert.AreEqual("extra:scarfmittens", AvatarRules.Look(b).Extra.Id);
            // outfits keep it too
            AvatarRules.SaveOutfit(s, 1, "cozy", AvatarRules.Look(s));
            SaveBlob c = SaveJson.Load(SaveJson.ToText(s), Day).Blob;
            Assert.AreEqual("extra:scarfmittens", AvatarRules.OutfitLook(c, 1).Extra.Id);
        }

        [Test]
        public void OldSaves_Load_WithNoScarf_AndAnOwnedIdWithNoItemDoesNotBreakIt()
        {
            string old = "{\"v\":3,\"created\":\"2026-11-01\",\"fans\":{\"balance\":100,\"lifetime\":100},\"avatar\":{\"owned\":[\"hat:crown\",\"hat:nonexistent_xmas\"],\"look\":{\"top\":\"top:tee|0|0\"}}}";
            SaveBlob b = SaveJson.Load(old, Day).Blob;
            AvatarLook l = AvatarRules.Look(b);
            Assert.AreEqual("extra:none", l.Extra.Id);
            Assert.AreEqual("top:tee", l.Top.Id);
            foreach (string slot in AvatarCatalogue.Slots) Assert.IsNotNull(l.Get(slot), slot);
            Assert.IsNull(AvatarCatalogue.ById("hat:nonexistent_xmas"));
            Assert.IsTrue(l.Same(AvatarRules.Clean(b, l)));
            Assert.DoesNotThrow(() => SaveJson.ToText(b));
            // the default look has the new slot filled with the starter
            Assert.AreEqual("extra:none", AvatarLook.Default().Extra.Id);
            Assert.IsTrue(AvatarRules.Owns(SaveBlob.Defaults(Day), "extra:none"));
        }

        [Test]
        public void TheWordsOfTheNewRack_AreShortAndLowerCase()
        {
            foreach (string line in new[] { ShopRules.ExtrasRack.Label, ShopRules.RackLine(ShopRules.ExtrasRack), AvatarCatalogue.SlotLabels[AvatarCatalogue.Slots.ToList().IndexOf(AvatarCatalogue.Extra)] })
            {
                Assert.LessOrEqual(line.Split(' ').Length, 12, line);
                Assert.AreEqual(line.ToLowerInvariant(), line);
            }
            foreach (string id in Hers.Concat(Dogs)) Assert.AreEqual(AvatarCatalogue.ById(id).Name.ToLowerInvariant(), AvatarCatalogue.ById(id).Name);
        }
    }
}
