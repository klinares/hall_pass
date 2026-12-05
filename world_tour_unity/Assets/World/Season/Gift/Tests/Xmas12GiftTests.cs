using System.Linq;
using NUnit.Framework;
using UnityEngine;
using WorldTour.Core.Meta;
using WorldTour.Core.Progress;
using WorldTour.Core.Tour;

namespace WorldTour.World.Gift.Tests
{
    /// <summary>
    /// Stage 12X.2 (XMASHOME): the free Christmas present (given once, an old save gets it, season off gives nothing, an owned id with no item never breaks the save) and her home's three Christmas
    /// pieces (they fit the grid, are on the shelf in season only, and are kept for good once bought).
    /// </summary>
    public class Xmas12GiftTests
    {
        const string Today = "2026-12-05";
        static SaveBlob Fresh() { return SaveBlob.Defaults(Today); }
        static SaveBlob Reload(SaveBlob s) { return SaveJson.Load(SaveJson.ToText(s), "2030-01-01").Blob; }

        [TearDown] public void Restore() { HomeCatalogue.SeasonOn = false; }

        // ---------- the present ----------

        [Test]
        public void Gift_IsGivenOnce_HatAndBow_AndFlagged()
        {
            SaveBlob s = Fresh(); var w = new WorldState();
            Assert.IsNull(XmasGiftRules.SkipReason(w, true));
            Assert.IsTrue(XmasGiftRules.Open(s, w, true));
            Assert.IsTrue(w.XmasGift);
            Assert.Contains(XmasGiftRules.HatId, s.Avatar.Owned);
            Assert.Contains(XmasGiftRules.BowId, s.Avatar.Owned);
            int owned = s.Avatar.Owned.Count;
            Assert.IsFalse(XmasGiftRules.Open(s, w, true), "the second time gives nothing");
            Assert.AreEqual(owned, s.Avatar.Owned.Count, "and adds nothing");
            Assert.AreEqual(XmasGiftRules.SkipGiven, XmasGiftRules.SkipReason(w, true));
            Assert.AreEqual("hat:santa", XmasGiftRules.HatId);
            Assert.AreEqual("dog:redbow", XmasGiftRules.BowId);
        }

        [Test]
        public void Gift_StaysGiven_AfterSaveAndReload()
        {
            SaveBlob s = Fresh(); var w = new WorldState();
            XmasGiftRules.Open(s, w, true);
            WorldSave.Write(s, w);
            SaveBlob back = Reload(s);
            WorldState w2 = WorldSave.Read(back);
            Assert.IsTrue(w2.XmasGift);
            Assert.AreEqual(XmasGiftRules.SkipGiven, XmasGiftRules.SkipReason(w2, true));
            Assert.IsFalse(XmasGiftRules.Open(back, w2, true), "a reload does not give it again");
        }

        [Test]
        public void OldSave_WithNoField_GetsTheGift_TheFirstTimeInTheSeason()
        {
            string old = SaveJson.ToText(Fresh()).TrimEnd();
            string text = old.Substring(0, old.Length - 1) + ",\"world\":{\"place\":\"hub\",\"position\":{\"x\":1.5,\"z\":2},\"metCrew\":[\"coffee/Crew_1\"],\"xmasOrnaments\":3}}";
            LoadResult lr = SaveJson.Load(text, Today);
            Assert.IsFalse(lr.Unreadable);
            WorldState w = WorldSave.Read(lr.Blob);
            Assert.IsFalse(w.XmasGift, "an old save loads as not given");
            Assert.AreEqual(3, w.XmasOrnaments, "and keeps what it had");
            Assert.IsTrue(XmasGiftRules.Due(w, true), "it is due the first time it enters the town in the season");
            Assert.IsTrue(XmasGiftRules.Open(lr.Blob, w, true));
            Assert.IsFalse(XmasGiftRules.Due(w, true));
            // a silly value counts as not given
            string odd = old.Substring(0, old.Length - 1) + ",\"world\":{\"xmasGift\":\"yes\"}}";
            Assert.IsFalse(WorldSave.Read(SaveJson.Load(odd, Today).Blob).XmasGift, "only a real true counts");
        }

        [Test]
        public void SeasonOff_GivesNoGift_AndNoPresent()
        {
            SaveBlob s = Fresh(); var w = new WorldState();
            Assert.AreEqual(XmasGiftRules.SkipOff, XmasGiftRules.SkipReason(w, false));
            Assert.IsFalse(XmasGiftRules.Due(w, false), "no present is stood with the season off");
            string before = SaveJson.ToText(s);
            Assert.IsFalse(XmasGiftRules.Open(s, w, false));
            Assert.IsFalse(w.XmasGift);
            Assert.IsFalse(s.Avatar.Owned.Contains(XmasGiftRules.HatId));
            Assert.AreEqual(before, SaveJson.ToText(s), "the save is not touched");
            // an old save with the season off stays not given, and still gets it later in the season
            Assert.IsTrue(XmasGiftRules.Due(w, true));
        }

        [Test]
        public void Field_IsWrittenOnlyWhenTrue_SoOldSavesRoundTripAsTheyWere()
        {
            SaveBlob plain = Fresh();
            WorldSave.Write(plain, new WorldState { Place = "hub" });
            StringAssert.DoesNotContain("xmasGift", SaveJson.ToText(plain));
            var w = new WorldState { Place = "hub", XmasGift = true };
            WorldSave.Write(plain, w);
            StringAssert.Contains("\"xmasGift\":true", SaveJson.ToText(plain).Replace(" ", ""));
            Assert.IsTrue(WorldSave.Read(Reload(plain)).XmasGift);
        }

        [Test]
        public void OwnedIdWithNoItem_DoesNotBreakTheSave()
        {
            SaveBlob s = Fresh(); var w = new WorldState();
            XmasGiftRules.Open(s, w, true);
            s.Avatar.Owned.Add("hat:not_made_yet");   // an id the catalogue does not know
            WorldSave.Write(s, w);
            LoadResult lr = null;
            Assert.DoesNotThrow(() => lr = SaveJson.Load(SaveJson.ToText(s), "2030-01-01"));
            Assert.IsFalse(lr.Unreadable);
            Assert.IsTrue(WorldSave.Read(lr.Blob).XmasGift);
            Assert.IsFalse(lr.Blob.Avatar.Owned.Contains("hat:not_made_yet"), "an unknown id is dropped on load");
            Assert.AreEqual(XmasGiftRules.ItemsKnown, lr.Blob.Avatar.Owned.Contains(XmasGiftRules.HatId), "the gift ids stay exactly when the catalogue knows the items");
            // wearing: only what the catalogue knows; never throws, never puts on an unknown id
            int n = -1;
            Assert.DoesNotThrow(() => n = XmasGiftRules.WearNow(s));
            AvatarLook look = AvatarRules.Look(s);
            Assert.AreEqual(XmasGiftRules.ItemsKnown ? 2 : 0, n);
            Assert.AreEqual(XmasGiftRules.ItemsKnown ? "hat:santa" : "hat:none", look.Hat.Id);
            Assert.AreEqual(XmasGiftRules.ItemsKnown ? "dog:redbow" : "dog:none", look.Dog.Id);
            Assert.IsFalse(AvatarRules.Owns(s, "hat:not_made_yet"));
        }

        [Test]
        public void Reset_TakesTheGiftBack_ForTests()
        {
            SaveBlob s = Fresh(); var w = new WorldState();
            XmasGiftRules.Open(s, w, true);
            XmasGiftRules.WearNow(s);
            XmasGiftRules.Reset(s, w);
            Assert.IsFalse(w.XmasGift);
            Assert.IsFalse(s.Avatar.Owned.Contains(XmasGiftRules.HatId));
            Assert.AreNotEqual(XmasGiftRules.HatId, AvatarRules.Look(s).Hat.Id);
            Assert.IsTrue(XmasGiftRules.Open(s, w, true), "and it can be given again");
        }

        [Test]
        public void TheWords_AreShort_AndNotEmpty()
        {
            foreach (string line in XmasGiftRules.AllLines())
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(line));
                Assert.LessOrEqual(line.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries).Length, 12, line);
                Assert.IsTrue(char.IsUpper(line[0]) || line == XmasGiftRules.PinTag, "sentence case: " + line);
            }
        }

        // ---------- her home ----------

        static readonly string[] Ids = { HomeCatalogue.XmasTreeId, HomeCatalogue.XmasWreathId, HomeCatalogue.XmasLightsId };

        [Test]
        public void Furniture_ThreePieces_AreInTheCatalogue_AndSeasonal_AndPricedInTheMoneyRule()
        {
            Assert.AreEqual(3, HomeCatalogue.Seasonal.Count);
            foreach (string id in Ids)
            {
                HomePiece p = HomeCatalogue.ById(id);
                Assert.IsNotNull(p, id);
                Assert.IsTrue(p.Seasonal, id + " is seasonal");
                Assert.AreEqual(HomeCatalogue.SeasonChristmas, p.Season);
                Assert.IsTrue(p.Price >= 20 && p.Price <= 120, id + " price " + p.Price);
                Assert.IsFalse(HomeCatalogue.All.Contains(p), id + " is not in the everyday list");
                Assert.IsTrue(HomeCatalogue.Every.Contains(p), id + " is saved");
            }
            Assert.AreEqual(HomeLayer.Floor, HomeCatalogue.ById(HomeCatalogue.XmasTreeId).Layer);
            Assert.AreEqual(HomeLayer.Wall, HomeCatalogue.ById(HomeCatalogue.XmasWreathId).Layer);
            Assert.AreEqual(HomeLayer.Wall, HomeCatalogue.ById(HomeCatalogue.XmasLightsId).Layer);
            foreach (HomePiece p in HomeCatalogue.All) Assert.IsFalse(p.Seasonal, p.Id + " everyday pieces are not seasonal");
        }

        [Test]
        public void Furniture_FitsTheGrid()
        {
            SaveBlob s = Fresh();
            foreach (string id in Ids) HomeRules.Grant(s, id);
            HomePiece tree = HomeCatalogue.ById(HomeCatalogue.XmasTreeId), wreath = HomeCatalogue.ById(HomeCatalogue.XmasWreathId), lights = HomeCatalogue.ById(HomeCatalogue.XmasLightsId);
            Assert.IsTrue(tree.W * HomeRules.CellSize >= 0.5f && tree.W <= 3 && tree.D <= 3, "a small tree");
            Assert.AreEqual(PlaceCheck.Ok, HomeRules.Check(s, tree.Id, 8, 8, 0, 0, -1));
            Assert.AreEqual(PlaceCheck.Ok, HomeRules.Check(s, tree.Id, 8, 8, 1, 0, -1), "turned");
            Assert.AreEqual(PlaceCheck.OutOfRoom, HomeRules.Check(s, tree.Id, HomeRules.Cells - 1, 8, 0, 0, -1), "it is 2 cells wide");
            Assert.AreEqual(PlaceCheck.Ok, HomeRules.Check(s, tree.Id, HomeRules.Cells - 2, 8, 0, 0, -1), "and fits flush against the east edge");
            Assert.AreEqual(PlaceCheck.Reserved, HomeRules.Check(s, tree.Id, 19, 0, 0, 0, -1), "not on the put-away box");
            Assert.AreEqual(PlaceCheck.Ok, HomeRules.Check(s, wreath.Id, 4, 0, 0, 0, -1));
            Assert.AreEqual(PlaceCheck.Ok, HomeRules.Check(s, lights.Id, 0, 0, 0, 0, -1));
            Assert.AreEqual(PlaceCheck.Ok, HomeRules.Check(s, lights.Id, HomeRules.Cells - lights.W, 0, 0, 0, -1), "6 cells (3 m) of wall");
            Assert.AreEqual(PlaceCheck.OutOfRoom, HomeRules.Check(s, lights.Id, HomeRules.Cells - lights.W + 1, 0, 0, 0, -1));
            // place all three in one room: the tree on the floor, the wreath and the lights apart on the wall
            Assert.AreEqual(PlaceCheck.Ok, HomeRules.Place(s, tree.Id, 8, 8, 0, 0));
            Assert.AreEqual(PlaceCheck.Ok, HomeRules.Place(s, lights.Id, 2, 0, 0, 0));
            Assert.AreEqual(PlaceCheck.Ok, HomeRules.Place(s, wreath.Id, 12, 0, 0, 0));
            Assert.AreEqual(3, s.Home.Placed.Count);
            Assert.AreEqual(PlaceCheck.Overlap, HomeRules.Check(s, wreath.Id, 3, 0, 0, 0, -1), "the wreath cannot hang over the string of lights");
            // the piece sizes in metres sit inside what the prefab builder makes: tree 1 m square, 1.5 m tall
            Assert.AreEqual(1.0f, tree.W * HomeRules.CellSize, 1e-4f); Assert.AreEqual(1.0f, tree.D * HomeRules.CellSize, 1e-4f);
        }

        [Test]
        public void Furniture_IsOnTheShelfInSeasonOnly_AndKeptForever()
        {
            SaveBlob s = Fresh(); s.Fans.Coins = 1000;
            HomeCatalogue.SeasonOn = false;
            var off = HomeCatalogue.InCategory(HomeCatalogue.Decor);
            foreach (string id in Ids) Assert.IsFalse(off.Any(p => p.Id == id), id + " is not on the shelf with the season off");
            Assert.AreEqual(HomeCatalogue.All.Count(p => p.Category == HomeCatalogue.Decor), off.Count, "the shelf is exactly today's");
            foreach (string id in Ids) { Assert.IsFalse(HomeRules.ForSale(s, id)); Assert.IsFalse(HomeRules.Buy(s, id), id + " cannot be bought"); }
            Assert.AreEqual(1000, s.Fans.Coins, "nothing was spent");
            Assert.IsFalse(HomeRules.BoxList(s, HomeCatalogue.Decor).Any(p => p.Seasonal), "nor listed in the box");

            HomeCatalogue.SeasonOn = true;
            var on = HomeCatalogue.InCategory(HomeCatalogue.Decor);
            foreach (string id in Ids) Assert.IsTrue(on.Any(p => p.Id == id), id + " is on the shelf in season");
            Assert.AreEqual(off.Count + 3, on.Count);
            foreach (string id in Ids) Assert.IsTrue(HomeRules.ForSale(s, id));
            Assert.IsTrue(HomeRules.Buy(s, HomeCatalogue.XmasTreeId));
            Assert.AreEqual(1000 - HomeCatalogue.ById(HomeCatalogue.XmasTreeId).Price, s.Fans.Coins);
            Assert.AreEqual(PlaceCheck.Ok, HomeRules.Place(s, HomeCatalogue.XmasTreeId, 6, 6, 0, 0));

            // the season ends: what she bought is still hers, placed and in the box, and can still be placed and moved
            HomeCatalogue.SeasonOn = false;
            Assert.IsTrue(HomeRules.Owns(s, HomeCatalogue.XmasTreeId));
            Assert.AreEqual(PlaceCheck.Ok, HomeRules.Move(s, 0, 10, 10, 1, 0));
            HomeRules.PutAway(s, 0);
            Assert.IsTrue(HomeRules.BoxList(s, HomeCatalogue.Decor).Any(p => p.Id == HomeCatalogue.XmasTreeId), "an owned piece is in the box all year");
            Assert.IsFalse(HomeRules.ForSale(s, HomeCatalogue.XmasTreeId));
            Assert.AreEqual(PlaceCheck.Ok, HomeRules.Place(s, HomeCatalogue.XmasTreeId, 4, 4, 0, 0));
            SaveBlob back = Reload(s);
            Assert.IsTrue(HomeRules.Owns(back, HomeCatalogue.XmasTreeId), "kept in the save");
            Assert.AreEqual(1, HomeRules.PlacedCount(back, HomeCatalogue.XmasTreeId));
        }

        [Test]
        public void Furniture_PrefabsExist_WhereTheHomeLooksForThem()
        {
            foreach (string key in new[] { "xmas_tree", "xmas_wreath", "xmas_lights" })
            {
                string path = "Assets/World/Season/Christmas/Home/Resources/HomeSpecial/furn_" + key + ".prefab";
                Assert.IsNotNull(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path), path);
            }
            Assert.IsNotNull(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/World/Season/Christmas/Home/Resources/Xmas12Gift/Xmas12_Gift.prefab"), "the present");
        }

        [Test]
        public void Present_HasItsPartsAndIsSmall()
        {
            var g = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/World/Season/Christmas/Home/Resources/Xmas12Gift/Xmas12_Gift.prefab");
            Assert.IsNotNull(g);
            foreach (string n in new[] { "Box", "Lid", "Bow", "Glow" }) Assert.IsNotNull(g.transform.Find(n), n);
            int verts = 0; foreach (var mf in g.GetComponentsInChildren<MeshFilter>(true)) verts += mf.sharedMesh.vertexCount;
            Assert.Less(verts, 6000, "a few thousand vertices at most");
            Assert.IsNull(g.GetComponentInChildren<Collider>(true), "no collider: she walks up to it");
        }
    }
}
