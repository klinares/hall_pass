using System.Linq;
using NUnit.Framework;
using WorldTour.Core.Meta;
using WorldTour.Core.Progress;
using WorldTour.Core.Tour;

namespace WorldTour.World.Gremlins.Tests
{
    /// <summary>Stage 12X gremlins (GREMCODE): the hit math, the save bitmask (old saves load as 0), the rewards given once, and off hiding the gremlins and lighting the tree.</summary>
    public class Gremlin12Tests
    {
        const string Today = "2026-12-05";
        static SaveBlob Fresh() { return SaveBlob.Defaults(Today); }
        static SaveBlob Reload(SaveBlob s) { return SaveJson.Load(SaveJson.ToText(s), "2030-01-01").Blob; }

        // ---------- the hit math ----------

        [Test]
        public void Hit_FirstTryIsOneStepStronger_HintedStillHits()
        {
            Assert.AreEqual(Gremlin12Rules.LateSteps + 1, Gremlin12Rules.Steps(true), "first try is exactly one hit-step stronger");
            Assert.AreEqual(1, Gremlin12Rules.Steps(false), "a hinted or late answer still hits");
            Assert.Greater(Gremlin12Rules.Strength(true), Gremlin12Rules.Strength(false));
            Assert.AreEqual(1f, Gremlin12Rules.Strength(true), 1e-6f);
            Assert.AreEqual(0.5f, Gremlin12Rules.Strength(false), 1e-6f);
            Assert.Greater(Gremlin12Rules.Strength(false), 0.25f, "inside the art script's clamp (0.25 to 1.5), so it is not flattened");
        }

        [Test]
        public void ThreeHits_FinishAGremlin_InAnyMixOfAnswers()
        {
            foreach (bool[] mix in new[] { new[] { true, true, true }, new[] { false, false, false }, new[] { true, false, true } })
            {
                int left = Gremlin12Rules.Hits;
                for (int i = 0; i < mix.Length; i++)
                {
                    Assert.IsFalse(Gremlin12Rules.IsFinished(left), "not finished before hit " + (i + 1));
                    left = Gremlin12Rules.HitsLeft(left);
                }
                Assert.IsTrue(Gremlin12Rules.IsFinished(left), "three right answers finish it");
            }
            Assert.AreEqual(0, Gremlin12Rules.HitsLeft(0), "never below zero");
            Assert.AreEqual(3, Gremlin12Rules.Hits);
        }

        // ---------- the mask ----------

        [Test]
        public void Mask_BitsAndCounts()
        {
            Assert.AreEqual(63, Gremlin12Rules.FullMask);
            int m = 0;
            for (int n = 1; n <= 6; n++) { Assert.IsFalse(Gremlin12Rules.Has(m, n)); m = Gremlin12Rules.With(m, n); Assert.IsTrue(Gremlin12Rules.Has(m, n)); Assert.AreEqual(n, Gremlin12Rules.Returned(m)); }
            Assert.IsTrue(Gremlin12Rules.IsComplete(m));
            Assert.AreEqual(m, Gremlin12Rules.With(m, 3), "setting a bit twice changes nothing");
            Assert.AreEqual(5, Gremlin12Rules.With(0, 1) | Gremlin12Rules.With(0, 3));
            Assert.AreEqual(0, Gremlin12Rules.With(0, 0) | Gremlin12Rules.With(0, 7), "bad numbers are ignored");
            Assert.AreEqual(3, Gremlin12Rules.NextHidden(Gremlin12Rules.With(Gremlin12Rules.With(0, 1), 2), 1));
            Assert.AreEqual(0, Gremlin12Rules.NextHidden(63, 1));
        }

        [Test]
        public void Save_Bitmask_RoundTrips_AndWritesNothingWhenEmpty()
        {
            SaveBlob s = Fresh();
            var w = new WorldState { XmasOrnaments = 0b101101, XmasStar = false };
            WorldSave.Write(s, w);
            SaveBlob back = Reload(s);
            WorldState r = WorldSave.Read(back);
            Assert.AreEqual(45, r.XmasOrnaments);
            Assert.IsFalse(r.XmasStar);
            w.XmasOrnaments = 63; w.XmasStar = true;
            WorldSave.Write(s, w);
            r = WorldSave.Read(Reload(s));
            Assert.AreEqual(63, r.XmasOrnaments);
            Assert.IsTrue(r.XmasStar);
            // zero and false write no key at all, so a save that never met a gremlin reads and writes exactly as before
            SaveBlob plain = Fresh();
            WorldSave.Write(plain, new WorldState { Place = "hub" });
            string text = SaveJson.ToText(plain);
            StringAssert.DoesNotContain("xmasOrnaments", text);
            StringAssert.DoesNotContain("xmasStar", text);
        }

        [Test]
        public void OldSave_LoadsAsNoOrnamentsAndNoStar_AndOutOfRangeIsClamped()
        {
            WorldState none = WorldSave.Read(Fresh());
            Assert.AreEqual(0, none.XmasOrnaments);
            Assert.IsFalse(none.XmasStar);
            // a "world" key from before this stage (place, position, crew) and nothing else
            string old = SaveJson.ToText(Fresh()).TrimEnd();
            Assert.IsTrue(old.EndsWith("}"));
            string text = old.Substring(0, old.Length - 1) + ",\"world\":{\"place\":\"hub\",\"position\":{\"x\":1.5,\"z\":2},\"metCrew\":[\"coffee/Crew_1\"]}}";
            LoadResult lr = SaveJson.Load(text, Today);
            Assert.IsFalse(lr.Unreadable);
            WorldState w = WorldSave.Read(lr.Blob);
            Assert.AreEqual("hub", w.Place);
            Assert.AreEqual(0, w.XmasOrnaments);
            Assert.IsFalse(w.XmasStar);
            // and a save with a silly value is clamped into 0..63
            string odd = old.Substring(0, old.Length - 1) + ",\"world\":{\"xmasOrnaments\":999,\"xmasStar\":\"yes\"}}";
            WorldState o = WorldSave.Read(SaveJson.Load(odd, Today).Blob);
            Assert.AreEqual(63, o.XmasOrnaments);
            Assert.IsFalse(o.XmasStar, "only a real true counts");
        }

        [Test]
        public void Setting_GremlinsOff_IsSavedOnlyWhenOn_AndOldSavesHaveItOff()
        {
            SaveBlob s = Fresh();
            Assert.IsFalse(s.Settings.GremlinsOff);
            StringAssert.DoesNotContain("gremlinsOff", SaveJson.ToText(s));
            s.Settings.GremlinsOff = true;
            string text = SaveJson.ToText(s);
            StringAssert.Contains("\"gremlinsOff\":true", text);
            Assert.IsTrue(Reload(s).Settings.GremlinsOff);
            Assert.IsNull(Reload(s).Settings.Extra, "it is a known key, not kept as an unknown one");
        }

        // ---------- the rewards, once ----------

        [Test]
        public void Rewards_AreGivenOnce_PerOrnament()
        {
            SaveBlob s = Fresh();
            var w = new WorldState();
            long coins0 = s.Fans.Coins;
            Gremlin12Reward r = Gremlin12Save.Return(s, w, 2, Today);
            Assert.IsTrue(r.NewOrnament);
            Assert.AreEqual(Gremlin12Rules.DropCoins, r.Coins);
            Assert.AreEqual(coins0 + Gremlin12Rules.DropCoins, s.Fans.Coins);
            Assert.AreEqual(2, w.XmasOrnaments);
            Gremlin12Reward again = Gremlin12Save.Return(s, w, 2, Today);
            Assert.IsFalse(again.NewOrnament);
            Assert.AreEqual(0, again.Coins);
            Assert.AreEqual(coins0 + Gremlin12Rules.DropCoins, s.Fans.Coins, "the coins are not paid twice");
            Assert.IsFalse(Gremlin12Save.Return(s, w, 0, Today).NewOrnament);
            Assert.IsFalse(Gremlin12Save.Return(s, w, 7, Today).NewOrnament);
        }

        [Test]
        public void TheSixth_GivesTheStarStickerAndTheTopper_Once()
        {
            SaveBlob s = Fresh();
            var w = new WorldState();
            for (int n = 1; n <= 5; n++)
            {
                Gremlin12Reward r = Gremlin12Save.Return(s, w, n, Today);
                Assert.IsFalse(r.Complete); Assert.IsFalse(r.Star); Assert.IsFalse(r.Topper);
            }
            Assert.IsFalse(w.XmasStar);
            Assert.IsFalse(MetaRules.HasSticker(s, JournalBook.XmasStarKey));
            Assert.IsFalse(HomeRules.Owns(s, HomeCatalogue.TreeTopperId));
            Gremlin12Reward last = Gremlin12Save.Return(s, w, 6, Today);
            Assert.IsTrue(last.Complete); Assert.IsTrue(last.Star); Assert.IsTrue(last.Topper);
            Assert.IsTrue(w.XmasStar);
            Assert.AreEqual(63, w.XmasOrnaments);
            Assert.IsTrue(MetaRules.HasSticker(s, JournalBook.XmasStarKey));
            Assert.AreEqual(1, HomeRules.Count(s, HomeCatalogue.TreeTopperId));
            long coins = s.Fans.Coins;
            Assert.AreEqual(6 * Gremlin12Rules.DropCoins, coins);
            // every later call changes nothing
            for (int n = 1; n <= 6; n++)
            {
                Gremlin12Reward r = Gremlin12Save.Return(s, w, n, "2026-12-09");
                Assert.IsFalse(r.NewOrnament); Assert.IsFalse(r.Star); Assert.IsFalse(r.Topper); Assert.IsFalse(r.Complete);
            }
            Assert.AreEqual(coins, s.Fans.Coins);
            Assert.AreEqual(1, HomeRules.Count(s, HomeCatalogue.TreeTopperId));
            Assert.AreEqual(Today, s.Journal.Stickers[JournalBook.XmasStarKey], "the day she earned it is kept");
        }

        [Test]
        public void TheRewards_SurviveSaveAndReload_AndAreNotGivenAgain()
        {
            SaveBlob s = Fresh();
            var w = new WorldState();
            for (int n = 1; n <= 6; n++) Gremlin12Save.Return(s, w, n, Today);
            WorldSave.Write(s, w);
            SaveBlob back = Reload(s);
            WorldState w2 = WorldSave.Read(back);
            Assert.AreEqual(63, w2.XmasOrnaments);
            Assert.IsTrue(w2.XmasStar);
            Assert.IsTrue(MetaRules.HasSticker(back, JournalBook.XmasStarKey));
            Assert.AreEqual(1, HomeRules.Count(back, HomeCatalogue.TreeTopperId), "the topper is in the saved home box");
            long coins = back.Fans.Coins;
            for (int n = 1; n <= 6; n++) Gremlin12Save.Return(back, w2, n, Today);
            Assert.AreEqual(coins, back.Fans.Coins);
            Assert.AreEqual(1, HomeRules.Count(back, HomeCatalogue.TreeTopperId));
        }

        [Test]
        public void Reset_TakesTheTestRewardsBack_SoTheyCanBeEarnedAgain()
        {
            SaveBlob s = Fresh();
            var w = new WorldState();
            for (int n = 1; n <= 6; n++) Gremlin12Save.Return(s, w, n, Today);
            Gremlin12Save.Reset(s, w);
            Assert.AreEqual(0, w.XmasOrnaments); Assert.IsFalse(w.XmasStar);
            Assert.IsFalse(MetaRules.HasSticker(s, JournalBook.XmasStarKey));
            Assert.AreEqual(0, HomeRules.Count(s, HomeCatalogue.TreeTopperId));
            Gremlin12Reward r = Gremlin12Save.Return(s, w, 1, Today);
            Assert.IsTrue(r.NewOrnament);
        }

        // ---------- the tree topper and the star sticker in the existing catalogues ----------

        [Test]
        public void TreeTopper_IsAHomePiece_ButNeverForSale_AndNotInTheShopLists()
        {
            HomePiece p = HomeCatalogue.ById(HomeCatalogue.TreeTopperId);
            Assert.IsNotNull(p);
            Assert.AreEqual("furn:tree_topper", p.Id);
            Assert.AreEqual(HomeCatalogue.Decor, p.Category);
            Assert.IsFalse(HomeCatalogue.All.Contains(p), "not in the catalogue the stores sell from");
            Assert.IsFalse(HomeRules.ForSale(Fresh(), p.Id) && HomeCatalogue.InCategory(p.Category).Contains(p));
            Assert.IsFalse(ShopRules.ById("furniture").Racks.SelectMany(ShopRules.Goods).Any(g => g.Id == p.Id), "the furniture store does not sell it");
            Assert.LessOrEqual(p.W, 8); Assert.LessOrEqual(p.D, 8);
            Assert.AreEqual(p.Name.ToLowerInvariant(), p.Name);
        }

        [Test]
        public void TreeTopper_ShowsInTheBox_PlacesInARoom_AndSurvivesTheSave()
        {
            SaveBlob s = Fresh();
            Assert.IsTrue(HomeRules.Grant(s, HomeCatalogue.TreeTopperId));
            var box = HomeRules.BoxList(s, HomeCatalogue.Decor);
            Assert.AreEqual(HomeCatalogue.TreeTopperId, box[0].Id, "a piece she was given leads the decor box");
            Assert.AreEqual(1, box.Count(x => x.Id == HomeCatalogue.TreeTopperId));
            Assert.AreEqual(1, HomeRules.Boxed(s, HomeCatalogue.TreeTopperId));
            Assert.AreEqual(PlaceCheck.Ok, HomeRules.Place(s, HomeCatalogue.TreeTopperId, 10, 10, 0, 0));
            SaveBlob back = Reload(s);
            Assert.AreEqual(1, HomeRules.Count(back, HomeCatalogue.TreeTopperId));
            Assert.AreEqual(1, HomeRules.PlacedCount(back, HomeCatalogue.TreeTopperId));
        }

        [Test]
        public void StarSticker_IsOnTheJournalsLastPage_OnceEarned()
        {
            SaveBlob s = Fresh();
            int pages = JournalBook.Pages(s).Count;
            Assert.IsFalse(JournalBook.Pages(s).SelectMany(p => p.Slots).Any(x => x.Key == JournalBook.XmasStarKey), "not before");
            s.Journal.Stickers[JournalBook.XmasStarKey] = Today;
            var all = JournalBook.Pages(s);
            JournalSlot slot = all.SelectMany(p => p.Slots).Single(x => x.Key == JournalBook.XmasStarKey);
            Assert.IsTrue(slot.Earned);
            Assert.AreEqual("earned " + Today, slot.Note);
            Assert.AreEqual(pages + 1, all.Count, "it opens the page for special stickers");
            Assert.AreEqual(20, Milestones.All.Count, "the twenty journal milestones are unchanged");
        }

        // ---------- off ----------

        [Test]
        public void Plan_OnShowsOneGremlinPerMissingOrnament_AndLightsTheOthers()
        {
            Gremlin12Plan p = Gremlin12Rules.PlanFor(true, false, 0, false);
            Assert.AreEqual(63, p.Spawn); Assert.AreEqual(0, p.Lit); Assert.AreEqual("", p.Off);
            p = Gremlin12Rules.PlanFor(true, false, 0b000101, false);
            Assert.AreEqual(0b111010, p.Spawn); Assert.AreEqual(0b000101, p.Lit);
            Assert.AreEqual(63, p.Spawn | p.Lit); Assert.AreEqual(0, p.Spawn & p.Lit);
        }

        [Test]
        public void Plan_SeasonOff_SettingOff_OrAllBack_HidesTheGremlinsAndLightsTheTree()
        {
            Gremlin12Plan a = Gremlin12Rules.PlanFor(false, false, 3, false);
            Assert.AreEqual(0, a.Spawn); Assert.AreEqual(63, a.Lit); Assert.AreEqual("season", a.Off);
            Gremlin12Plan b = Gremlin12Rules.PlanFor(true, true, 3, false);
            Assert.AreEqual(0, b.Spawn); Assert.AreEqual(63, b.Lit); Assert.AreEqual("setting", b.Off);
            Gremlin12Plan c = Gremlin12Rules.PlanFor(true, false, 63, true);
            Assert.AreEqual(0, c.Spawn); Assert.AreEqual(63, c.Lit); Assert.AreEqual("done", c.Off);
            Gremlin12Plan d = Gremlin12Rules.PlanFor(true, false, 63, false);
            Assert.AreEqual(0, d.Spawn, "all six back means none are left to hide");
            Gremlin12Plan e = Gremlin12Rules.PlanFor(false, true, 0, false);
            Assert.AreEqual("season", e.Off, "the season wins as the reason");
        }

        [Test]
        public void Spots_AndColors_SixEach()
        {
            Assert.AreEqual(6, Gremlin12Rules.FallbackSpots.Length);
            Assert.AreEqual(6, Gremlin12Rules.Colors.Distinct().Count());
            Assert.AreEqual("Xmas12_GremlinSpot_4", Gremlin12Rules.SpotName(4));
        }
    }
}
