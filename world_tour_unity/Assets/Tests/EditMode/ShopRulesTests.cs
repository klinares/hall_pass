using System.Linq;
using NUnit.Framework;
using WorldTour.Core.Meta;
using WorldTour.Core.Progress;

namespace WorldTour.Core.Tests
{
    /// <summary>Phase 11A: the shop kit's rules (boutique, furniture store, music shop, pet shop): each kind of good, coins only, and what is bought survives the save.</summary>
    public class ShopRulesTests
    {
        static SaveBlob Fresh(long coins = 0)
        {
            SaveBlob s = SaveBlob.Defaults("2026-11-28");
            s.Fans.Coins = coins;
            s.Fans.Lifetime = 50000; s.Fans.Balance = 12345;
            return s;
        }

        static SaveBlob Reload(SaveBlob s) { return SaveJson.Load(SaveJson.ToText(s), "2030-01-01").Blob; }

        [Test]
        public void Shops_HaveTheirScenesRacksAndWords()
        {
            CollectionAssert.AreEqual(new[] { "boutique", "furniture", "music", "pets" }, ShopRules.All.Select(x => x.Id).ToArray());
            CollectionAssert.AreEqual(new[] { "Interior_Boutique", "Interior_Furniture", "Interior_Music", "Interior_Pets" }, ShopRules.All.Select(x => x.Scene).ToArray());
            foreach (ShopInfo shop in ShopRules.All)
            {
                Assert.Greater(shop.Racks.Count, 0, shop.Id);
                Assert.AreSame(shop, ShopRules.ById(shop.Id)); Assert.AreSame(shop, ShopRules.ByScene(shop.Scene));
                Assert.AreEqual(shop.Racks.Count, shop.Racks.Select(r => r.Key).Distinct().Count(), shop.Id + ": rack keys are unique");
                foreach (ShopRack r in shop.Racks) Assert.Greater(ShopRules.Goods(r).Count, 0, shop.Id + " " + r.Key);
                Assert.AreEqual(shop.Sign, shop.Sign.ToUpperInvariant());
            }
            foreach (string line in ShopRules.AllLines())
            {
                Assert.AreEqual(line, line.ToLowerInvariant(), line);
                Assert.LessOrEqual(line.Split(' ').Length, 12, line);
                StringAssert.DoesNotContain("colour", line);
            }
        }

        [Test]
        public void FurnitureStore_SellsEveryHomePiece_ButTheStageLights_AndTheMusicShopSellsThose()
        {
            var furniture = ShopRules.ById("furniture").Racks.SelectMany(ShopRules.Goods).Select(g => g.Id).ToList();
            foreach (HomePiece p in HomeCatalogue.All)
                if (p.Category == HomeCatalogue.Stage) CollectionAssert.DoesNotContain(furniture, p.Id);
                else CollectionAssert.Contains(furniture, p.Id);
            Assert.AreEqual(HomeCatalogue.All.Count(p => p.Category != HomeCatalogue.Stage), furniture.Count, "every piece of 10B.2 (55; REPORT said 56), each once");
            var music = ShopRules.ById("music").Racks.SelectMany(ShopRules.Goods).ToList();
            Assert.IsTrue(music.Any(g => g.Kind == GoodKind.Home && g.Piece.Category == HomeCatalogue.Stage));
            Assert.GreaterOrEqual(music.Count(g => g.Kind == GoodKind.Wear && g.Item.Slot == AvatarCatalogue.Guitar && !g.Item.StartsOwned), 6, "guitars to buy, new ones too");
            var pets = ShopRules.ById("pets").Racks.SelectMany(ShopRules.Goods).ToList();
            Assert.IsTrue(pets.Any(g => g.Kind == GoodKind.Wear && g.Item.Slot == AvatarCatalogue.Dog && g.Price > 0), "riff's collars and bandanas");
            Assert.IsTrue(pets.Any(g => g.Kind == GoodKind.Home && g.Piece.Category == HomeCatalogue.Riff && g.Price > 0), "riff's things for home");
        }

        [Test]
        public void BuyingAPieceForHome_TakesCoinsOnly_PutsItInTheBox_AndCanBeDoneTwice()
        {
            SaveBlob s = Fresh(200);
            BuyResult r = ShopRules.Buy(s, "furn:chair");
            Assert.IsTrue(r.Ok, r.ToString());
            Assert.AreEqual(175, s.Fans.Coins);
            Assert.AreEqual(50000, s.Fans.Lifetime); Assert.AreEqual(12345, s.Fans.Balance);
            Assert.AreEqual(1, HomeRules.Boxed(s, "furn:chair"), "it waits in the put-away box");
            Assert.IsTrue(ShopRules.Buy(s, "furn:chair").Ok, "a second chair");
            Assert.AreEqual(2, HomeRules.Count(s, "furn:chair"));
            Assert.AreEqual(2, ShopRules.HomeCount(s, ShopRules.Good("furn:chair")));
            Assert.AreEqual(ItemState.CanBuy, ShopRules.StateOf(s, ShopRules.Good("furn:chair")));
            SaveBlob back = Reload(s);
            Assert.AreEqual(2, HomeRules.Count(back, "furn:chair"));
            Assert.AreEqual(150, back.Fans.Coins);
        }

        [Test]
        public void BuyingAStageLight_InTheMusicShop_GoesToTheBox_AndSurvivesTheSave()
        {
            SaveBlob s = Fresh(500);
            foreach (HomePiece p in HomeCatalogue.InCategory(HomeCatalogue.Stage))
            {
                long before = s.Fans.Coins;
                Assert.IsTrue(ShopRules.Buy(s, p.Id).Ok, p.Id);
                Assert.AreEqual(before - p.Price, s.Fans.Coins, p.Id);
            }
            SaveBlob back = Reload(s);
            foreach (HomePiece p in HomeCatalogue.InCategory(HomeCatalogue.Stage)) Assert.AreEqual(1, HomeRules.Boxed(back, p.Id), p.Id);
            Assert.IsTrue(HomeRules.BoxList(back, HomeCatalogue.Stage).Count > 0, "the box in decorating lists them too");
        }

        [Test]
        public void BuyingAGuitar_MakesItHers_AndPutsItInHerHands()
        {
            SaveBlob s = Fresh(300);
            BuyResult r = ShopRules.Buy(s, "guitar:heart", AvatarCatalogue.Navy, 0);
            Assert.IsTrue(r.Ok, r.ToString());
            Assert.AreEqual(180, s.Fans.Coins);
            Assert.IsTrue(AvatarRules.Owns(s, "guitar:heart"));
            Assert.AreEqual("guitar:heart", AvatarRules.Look(s).Guitar.Id);
            Assert.AreEqual(AvatarCatalogue.Navy, AvatarRules.Look(s).Guitar.Color);
            Assert.AreEqual(ItemState.Wearing, ShopRules.StateOf(s, ShopRules.Good("guitar:heart")));
            Assert.AreEqual(BuyReason.Owned, ShopRules.Buy(s, "guitar:heart").Reason, "never bought twice");
            Assert.AreEqual(180, s.Fans.Coins);
            SaveBlob back = Reload(s);
            Assert.IsTrue(AvatarRules.Owns(back, "guitar:heart"));
            Assert.AreEqual("guitar:heart", AvatarRules.Look(back).Guitar.Id);
        }

        [Test]
        public void BuyingForRiff_PutsItOnRiff()
        {
            SaveBlob s = Fresh(100);
            Assert.IsTrue(ShopRules.Buy(s, "dog:bandana", AvatarCatalogue.Pink, 0).Ok);
            Assert.AreEqual("dog:bandana", AvatarRules.Look(s).Dog.Id);
            Assert.AreEqual(75, s.Fans.Coins);
            Assert.AreEqual("dog:bandana", AvatarRules.Look(Reload(s)).Dog.Id);
        }

        [Test]
        public void ShortOfCoins_ChangesNothing_AndSaysHowManyMore()
        {
            SaveBlob s = Fresh(30);
            string before = SaveJson.ToText(s);
            BuyResult r = ShopRules.Buy(s, "furn:tank");
            Assert.IsFalse(r.Ok);
            Assert.AreEqual(BuyReason.Short, r.Reason);
            Assert.AreEqual(190, r.Need);
            r = ShopRules.Buy(s, "guitar:bolt");
            Assert.AreEqual(BuyReason.Short, r.Reason);
            Assert.AreEqual(before, SaveJson.ToText(s), "nothing changed, fans untouched");
            Assert.AreEqual(ItemState.TooMuch, ShopRules.StateOf(s, ShopRules.Good("furn:tank")));
        }

        [Test]
        public void FreeAndUnknownThings_CannotBeBought()
        {
            SaveBlob s = Fresh(500);
            Assert.AreEqual(BuyReason.Owned, ShopRules.Buy(s, "furn:bed_single").Reason, "a free starter");
            Assert.AreEqual(BuyReason.Owned, ShopRules.Buy(s, "guitar:acoustic").Reason, "a free guitar");
            Assert.AreEqual(BuyReason.Unknown, ShopRules.Buy(s, "furn:spaceship").Reason);
            Assert.AreEqual(BuyReason.Unknown, ShopRules.Buy(s, null).Reason);
            Assert.AreEqual(500, s.Fans.Coins);
            Assert.AreEqual(ItemState.Yours, ShopRules.StateOf(s, ShopRules.Good("furn:bed_single")));
        }

        [Test]
        public void OldSave_StillLoads_WithTheNewCatalogue()
        {
            SaveBlob s = Fresh(40);
            AvatarRules.Grant(s, "guitar:ukulele");
            HomeRules.Grant(s, "furn:sofa");
            SaveBlob back = Reload(s);
            Assert.IsTrue(AvatarRules.Owns(back, "guitar:ukulele"));
            Assert.AreEqual(1, HomeRules.Count(back, "furn:sofa"));
            Assert.AreEqual(40, back.Fans.Coins);
        }

        [Test]
        public void NewGuitars_HaveFairPrices_AndOwnNames()
        {
            foreach (string key in new[] { "banjo", "cloud", "heart", "bolt" })
            {
                AvatarItem it = AvatarCatalogue.ById("guitar:" + key);
                Assert.IsNotNull(it, key);
                Assert.IsTrue((it.Price >= 20 && it.Price <= 40) || (it.Price >= 60 && it.Price <= 120) || (it.Price >= 200 && it.Price <= 350), key);
                Assert.AreEqual(it.Name, it.Name.ToLowerInvariant());
            }
        }
    }
}
