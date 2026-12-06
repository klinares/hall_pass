using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using WorldTour.Core.Meta;
using WorldTour.Core.Progress;
using WorldTour.Core.Tour;
using WorldTour.World.Gremlins13.Editor;

namespace WorldTour.World.Gremlins13.Tests
{
    /// <summary>
    /// Stage 13 (BATTLE13): the plain rules (hit math by size, the bark, the daily respawn, boss phases, rewards once), the save (an old save loads clean), the data file (every spot open,
    /// reachable by the click walk and off the walk line, in the real scenes) and the off switch.
    /// </summary>
    public class Gremlins13Tests
    {
        const string Today = "2026-12-05";
        static SaveBlob Fresh() { return SaveBlob.Defaults(Today); }
        static SaveBlob Reload(SaveBlob s) { return SaveJson.Load(SaveJson.ToText(s), "2030-01-01").Blob; }
        const string DataPath = "Assets/StreamingAssets/gremlins13.json";
        static Gremlins13Data Data() { return Gremlins13Data.Parse(File.ReadAllText(DataPath)); }

        // ---------- hit math by size ----------

        [Test]
        public void Hits_BySize_AreThreeFourFive_InAnyMixOfAnswers()
        {
            Assert.AreEqual(3, Gremlins13Rules.Hits(G13Size.Small));
            Assert.AreEqual(4, Gremlins13Rules.Hits(G13Size.Medium));
            Assert.AreEqual(5, Gremlins13Rules.Hits(G13Size.Large));
            foreach (G13Size size in new[] { G13Size.Small, G13Size.Medium, G13Size.Large })
                foreach (bool first in new[] { true, false })
                {
                    int left = Gremlins13Rules.Hits(size), answers = 0;
                    while (!Gremlins13Rules.IsFinished(left)) { left = Gremlins13Rules.HitsLeft(left); answers++; Assert.Less(answers, 10); }
                    Assert.AreEqual(Gremlins13Rules.Hits(size), answers, size + " finishes after exactly that many right answers (first try or not)");
                }
            Assert.AreEqual(0, Gremlins13Rules.HitsLeft(0), "never below zero");
        }

        [Test]
        public void Hit_FirstTryHitsHardest_HintedStillHits()
        {
            Assert.AreEqual(1f, Gremlins13Rules.Strength(true), 1e-6f);
            Assert.AreEqual(0.5f, Gremlins13Rules.Strength(false), 1e-6f);
            Assert.Greater(Gremlins13Rules.Strength(false), 0.25f, "inside the art script's clamp, so it still lands");
            Assert.Greater(Gremlins13Rules.Steps(true), Gremlins13Rules.Steps(false));
        }

        [Test]
        public void Sizes_ParseAndScale()
        {
            Assert.AreEqual(G13Size.Large, Gremlins13Rules.ParseSize("Large"));
            Assert.AreEqual(G13Size.Medium, Gremlins13Rules.ParseSize(" medium "));
            Assert.AreEqual(G13Size.Small, Gremlins13Rules.ParseSize("nonsense"));
            Assert.Less(Gremlins13Rules.Scale(G13Size.Small), Gremlins13Rules.Scale(G13Size.Medium));
            Assert.Less(Gremlins13Rules.Scale(G13Size.Medium), Gremlins13Rules.Scale(G13Size.Large));
            Assert.Greater(Gremlins13Rules.BossScale, 1.8f);
            Assert.Less(Gremlins13Rules.Coins(G13Size.Small), Gremlins13Rules.Coins(G13Size.Large));
        }

        // ---------- the bark ----------

        [Test]
        public void Bark_GivesOneFreeHintPerBattle()
        {
            var a = new Bark13();
            Assert.IsFalse(a.Used);
            Assert.IsTrue(a.TryUse(), "the first bark works");
            Assert.IsTrue(a.Used);
            Assert.IsFalse(a.TryUse(), "and only once in a battle");
            Assert.IsFalse(a.TryUse());
            var b = new Bark13();
            Assert.IsTrue(b.TryUse(), "a new battle has its own bark");
        }

        // ---------- the daily respawn ----------

        [Test]
        public void Respawn_ClearedToday_BackTomorrow()
        {
            var s = new Grem13State();
            Assert.AreEqual(0, Gremlins13Rules.ClearedMask(s, "club", Today));
            Assert.AreEqual(3, Gremlins13Rules.Alive(s, "club", 3, Today).Count);
            Assert.IsTrue(Gremlins13Rules.Clear(s, "club", 1, Today));
            Assert.IsTrue(Gremlins13Rules.IsCleared(s, "club", 1, Today));
            CollectionAssert.AreEqual(new[] { 0, 2 }, Gremlins13Rules.Alive(s, "club", 3, Today), "only spot 1 is gone today");
            Assert.IsFalse(Gremlins13Rules.Clear(s, "club", 1, Today), "the same spot twice on one day changes nothing");
            Assert.AreEqual(1, s.Place("club", false).Cleared, "and counts once");
            string tomorrow = Gremlins13Rules.AddDays(Today, 1);
            Assert.AreEqual("2026-12-06", tomorrow);
            Assert.AreEqual(0, Gremlins13Rules.ClearedMask(s, "club", tomorrow), "the next day every spot is back");
            Assert.AreEqual(3, Gremlins13Rules.Alive(s, "club", 3, tomorrow).Count);
            Assert.IsTrue(Gremlins13Rules.Clear(s, "club", 1, tomorrow), "and can be cleared again");
            Assert.AreEqual(2, s.Place("club", false).Cleared, "the lifetime counter keeps going");
            Assert.AreEqual("2026-12-06", s.Place("club", false).Day);
            Assert.AreEqual(0, Gremlins13Rules.ClearedMask(s, "coffee", Today), "other places are their own");
            Assert.AreEqual("2027-01-01", Gremlins13Rules.AddDays("2026-12-31", 1), "across the year");
            Assert.AreEqual("nonsense", Gremlins13Rules.AddDays("nonsense", 1), "a bad date is left alone");
        }

        [Test]
        public void Respawn_ClockGoingBackwards_NeverTrapsASpot()
        {
            var s = new Grem13State();
            string future = "2027-06-01";
            Assert.IsTrue(Gremlins13Rules.Clear(s, "arena", 0, future));
            // the clock goes back to today (it was set forward once): the stamp is from a later day, so nothing counts as cleared and she can play
            Assert.AreEqual(0, Gremlins13Rules.ClearedMask(s, "arena", Today));
            Assert.AreEqual(3, Gremlins13Rules.Alive(s, "arena", 3, Today).Count);
            Assert.IsTrue(Gremlins13Rules.Clear(s, "arena", 0, Today), "clearing on the earlier day takes over the stamp");
            Assert.AreEqual(Today, s.Place("arena", false).Day);
            Assert.AreEqual(1, s.Place("arena", false).Mask);
            Assert.AreEqual(2, s.Place("arena", false).Cleared);
            // junk and empty days never throw
            Assert.AreEqual(0, Gremlins13Rules.ClearedMask(s, "arena", null));
            Assert.AreEqual(0, Gremlins13Rules.ClearedMask(null, "arena", Today));
            Assert.IsFalse(Gremlins13Rules.Clear(s, "arena", 0, ""));
            Assert.IsFalse(Gremlins13Rules.Clear(s, "arena", -1, Today));
            Assert.IsFalse(Gremlins13Rules.Clear(null, "arena", 0, Today));
        }

        // ---------- the bosses ----------

        [Test]
        public void Boss_PhaseShapes()
        {
            Assert.IsTrue(Gremlins13Rules.BossPhasesOk(new[] { 4, 4 }));
            Assert.IsTrue(Gremlins13Rules.BossPhasesOk(new[] { 3, 3, 4 }));
            Assert.IsTrue(Gremlins13Rules.BossPhasesOk(new[] { 3, 3, 2 }));
            Assert.IsFalse(Gremlins13Rules.BossPhasesOk(new[] { 10 }), "one phase is not a boss");
            Assert.IsFalse(Gremlins13Rules.BossPhasesOk(new[] { 3, 3, 3, 1 }), "four phases is too many");
            Assert.IsFalse(Gremlins13Rules.BossPhasesOk(new[] { 3, 3, 1 }), "7 answers is too few");
            Assert.IsFalse(Gremlins13Rules.BossPhasesOk(new[] { 4, 4, 3 }), "11 answers is too many");
            Assert.IsFalse(Gremlins13Rules.BossPhasesOk(new[] { 8, 0, 1 }), "a phase needs an answer");
            Assert.IsFalse(Gremlins13Rules.BossPhasesOk(null));
            Assert.Throws<System.ArgumentException>(() => new Boss13Run(new[] { 2, 2 }));
        }

        [Test]
        public void Boss_PhasesHideBetween_AndOneAnswerFindsIt()
        {
            var run = new Boss13Run(new[] { 3, 3, 2 });
            Assert.AreEqual(3, run.Phases); Assert.AreEqual(8, run.TotalHits); Assert.AreEqual(1, run.Phase); Assert.IsFalse(run.Hidden);
            Assert.AreEqual(Boss13Event.Hit, run.Answer()); Assert.AreEqual(Boss13Event.Hit, run.Answer());
            Assert.AreEqual(Boss13Event.PhaseDone, run.Answer(), "the third answer ends phase 1");
            Assert.IsTrue(run.Hidden, "it hides behind an amp");
            Assert.AreEqual(2, run.Phase);
            Assert.AreEqual(5, run.HitsLeftTotal, "hiding costs no hits: phases 2 and 3 are still to come");
            Assert.AreEqual(Boss13Event.Found, run.Answer(), "one right answer only finds it");
            Assert.IsFalse(run.Hidden);
            Assert.AreEqual(5, run.HitsLeftTotal, "finding it is not a hit");
            Assert.AreEqual(3, run.HitsLeftInPhase);
            run.Answer(); run.Answer();
            Assert.AreEqual(Boss13Event.PhaseDone, run.Answer());
            Assert.AreEqual(3, run.Phase); Assert.IsTrue(run.Hidden);
            Assert.AreEqual(Boss13Event.Found, run.Answer());
            Assert.AreEqual(Boss13Event.Hit, run.Answer());
            Assert.IsFalse(run.Defeated);
            Assert.AreEqual(Boss13Event.Defeated, run.Answer());
            Assert.IsTrue(run.Defeated);
            Assert.AreEqual(0, run.HitsLeftTotal);
            Assert.AreEqual(Boss13Event.Defeated, run.Answer(), "more answers after the end change nothing");
        }

        [Test]
        public void Boss_TwoPhaseBoss_AndTheTotalNeverExceedsTenHits()
        {
            var run = new Boss13Run(new[] { 5, 5 });
            int hits = 0, events = 0;
            while (!run.Defeated && events < 50)
            {
                events++;
                Boss13Event e = run.Answer();
                if (e == Boss13Event.Hit || e == Boss13Event.PhaseDone || e == Boss13Event.Defeated) hits++;
            }
            Assert.AreEqual(10, hits);
            Assert.AreEqual(11, events, "ten hits plus the one answer that found it after phase 1");
        }

        [Test]
        public void Boss_StaysUntilBeaten_NeverWithGremlinsOff()
        {
            var s = new Grem13State();
            Assert.IsTrue(Gremlins13Rules.BossAppears(s, "club", false, false));
            Assert.IsTrue(Gremlins13Rules.BossAppears(s, "club", true, false), "a venue she has already played keeps its boss until beaten");
            Assert.IsFalse(Gremlins13Rules.BossAppears(s, "club", false, true), "gremlins off: none");
            s.Bosses.Add("club");
            Assert.IsFalse(Gremlins13Rules.BossAppears(s, "club", false, false), "beaten once, gone");
            Assert.IsTrue(Gremlins13Rules.BossAppears(s, "theater", false, false), "the other venues are their own");
        }

        // ---------- rewards once ----------

        [Test]
        public void Rewards_Everyday_CoinsOncePerSpotPerDay_AndTheCounter()
        {
            SaveBlob blob = Fresh(); var w = new WorldState();
            long coins0 = blob.Fans.Coins;
            G13Reward r = Gremlins13Save.ClearSpot(blob, w, "coffee", 0, G13Size.Medium, Today);
            Assert.IsTrue(r.NewClear); Assert.AreEqual(Gremlins13Rules.Coins(G13Size.Medium), r.Coins); Assert.AreEqual(1, r.ClearedHere);
            Assert.AreEqual(coins0 + r.Coins, blob.Fans.Coins);
            G13Reward again = Gremlins13Save.ClearSpot(blob, w, "coffee", 0, G13Size.Medium, Today);
            Assert.IsFalse(again.NewClear); Assert.AreEqual(0, again.Coins); Assert.AreEqual(1, again.ClearedHere, "the counter did not move");
            Assert.AreEqual(coins0 + r.Coins, blob.Fans.Coins, "no second payout for the same spot on the same day");
            Gremlins13Save.ClearSpot(blob, w, "coffee", 1, G13Size.Small, Today);
            Assert.AreEqual(2, Gremlins13Save.ClearedHere(w, "coffee"));
            Assert.AreEqual(0, Gremlins13Save.ClearedHere(w, "club"));
            Gremlins13Save.ClearSpot(blob, w, "coffee", 0, G13Size.Medium, Gremlins13Rules.AddDays(Today, 1));
            Assert.AreEqual(3, Gremlins13Save.ClearedHere(w, "coffee"), "tomorrow it is worth coins again");
        }

        [Test]
        public void Rewards_Boss_EachGivenOnce_StickerTrophyWearCoins()
        {
            SaveBlob blob = Fresh(); var w = new WorldState();
            Gremlins13Data d = Data();
            G13Boss b = d.BossOfVenue("club");
            Assert.NotNull(b);
            long coins0 = blob.Fans.Coins;
            int trophies0 = HomeRules.Count(blob, b.TrophyId);
            G13BossReward r = Gremlins13Save.BeatBoss(blob, w, b, Today);
            Assert.IsTrue(r.Beaten); Assert.AreEqual(b.Coins, r.Coins); Assert.IsTrue(r.Sticker); Assert.IsTrue(r.Trophy); Assert.IsTrue(r.Wear);
            Assert.AreEqual(coins0 + b.Coins, blob.Fans.Coins);
            Assert.AreEqual(Today, blob.Journal.Stickers[b.StickerId]);
            Assert.AreEqual(trophies0 + 1, HomeRules.Count(blob, b.TrophyId));
            Assert.IsTrue(blob.Avatar.Owned.Contains(b.WearId));
            CollectionAssert.Contains(w.Grem13.Bosses, "club");
            G13BossReward again = Gremlins13Save.BeatBoss(blob, w, b, Today);
            Assert.IsFalse(again.Beaten); Assert.AreEqual(0, again.Coins); Assert.IsFalse(again.Sticker); Assert.IsFalse(again.Trophy); Assert.IsFalse(again.Wear);
            Assert.AreEqual(coins0 + b.Coins, blob.Fans.Coins, "the second win pays nothing");
            Assert.AreEqual(trophies0 + 1, HomeRules.Count(blob, b.TrophyId), "one trophy, ever");
            Assert.AreEqual(1, blob.Avatar.Owned.Count(x => x == b.WearId));
            // through a save and back, still once
            SaveBlob back = Reload(blob);
            WorldSave.Write(blob, w);
            back = Reload(blob);
            WorldState w2 = WorldSave.Read(back);
            G13BossReward third = Gremlins13Save.BeatBoss(back, w2, b, "2030-01-01");
            Assert.AreEqual(0, third.Coins); Assert.IsFalse(third.Sticker); Assert.IsFalse(third.Trophy); Assert.IsFalse(third.Wear);
            Assert.AreEqual(trophies0 + 1, HomeRules.Count(back, b.TrophyId));
        }

        [Test]
        public void Reset_TakesTheRewardsBack_SoATestCanEarnThemAgain()
        {
            SaveBlob blob = Fresh(); var w = new WorldState();
            Gremlins13Data d = Data();
            G13Boss b = d.BossOfVenue("theater");
            Gremlins13Save.BeatBoss(blob, w, b, Today);
            Gremlins13Save.ClearSpot(blob, w, "theater", 0, G13Size.Small, Today);
            Gremlins13Save.Reset(blob, w, d.Bosses);
            Assert.IsTrue(w.Grem13.IsEmpty);
            Assert.IsFalse(blob.Journal.Stickers.ContainsKey(b.StickerId));
            Assert.AreEqual(0, HomeRules.Count(blob, b.TrophyId));
            Assert.IsTrue(Gremlins13Save.BeatBoss(blob, w, b, Today).Trophy, "earned again");
        }

        [Test]
        public void BossSticker_ShowsInTheJournal_AndIsNotCountedAsAMilestone()
        {
            SaveBlob blob = Fresh();
            Gremlins13Data d = Data();
            G13Boss b = d.BossOfVenue("arena");
            JournalBook.BossStickers[b.StickerId] = new[] { b.StickerName, b.StickerArt };
            try
            {
                Assert.IsFalse(JournalBook.Pages(blob).SelectMany(p => p.Slots).Any(x => x.Key == b.StickerId));
                blob.Journal.Stickers[b.StickerId] = Today;
                JournalSlot slot = JournalBook.Pages(blob).SelectMany(p => p.Slots).Single(x => x.Key == b.StickerId);
                Assert.IsTrue(slot.Earned); Assert.AreEqual(b.StickerName, slot.Name); Assert.AreEqual("earned " + Today, slot.Note);
                Assert.AreEqual(20, Milestones.All.Count);
                Assert.AreEqual(1, JournalBook.BossStickerCount(blob));
            }
            finally { JournalBook.BossStickers.Clear(); }
        }

        // ---------- the save: old saves load clean ----------

        [Test]
        public void OldSave_LoadsAsNothingCleared_AndWritesNothingNew()
        {
            WorldState none = WorldSave.Read(Fresh());
            Assert.IsTrue(none.Grem13.IsEmpty);
            string old = SaveJson.ToText(Fresh()).TrimEnd();
            string text = old.Substring(0, old.Length - 1) + ",\"world\":{\"place\":\"hub\",\"position\":{\"x\":1.5,\"z\":2},\"metCrew\":[\"coffee/Crew_1\"],\"xmasOrnaments\":5}}";
            WorldState w = WorldSave.Read(SaveJson.Load(text, Today).Blob);
            Assert.IsTrue(w.Grem13.IsEmpty, "a save from before stage 13 has no battles");
            Assert.AreEqual(5, w.XmasOrnaments, "and keeps the Christmas hunt");
            SaveBlob b = Fresh();
            WorldSave.Write(b, w);
            Assert.IsFalse(SaveJson.ToText(b).Contains("grem13"), "an empty state writes no key, so an old save round-trips as it was");
        }

        [Test]
        public void Save_RoundTripsPlacesBossesAndRewards_AndBadValuesAreIgnored()
        {
            SaveBlob b = Fresh(); var w = new WorldState { Place = "hub" };
            Gremlins13Rules.Clear(w.Grem13, "hub", 2, Today);
            Gremlins13Rules.Clear(w.Grem13, "club", 0, Today);
            w.Grem13.Bosses.Add("club"); w.Grem13.Rewards.Add("coins:feedback_fiend");
            WorldSave.Write(b, w);
            WorldState back = WorldSave.Read(Reload(b));
            Assert.AreEqual(4, back.Grem13.Place("hub", false).Mask);
            Assert.AreEqual(Today, back.Grem13.Place("hub", false).Day);
            Assert.AreEqual(1, back.Grem13.Place("club", false).Cleared);
            CollectionAssert.AreEqual(new[] { "club" }, back.Grem13.Bosses);
            CollectionAssert.AreEqual(new[] { "coins:feedback_fiend" }, back.Grem13.Rewards);
            Assert.AreEqual(2, back.Grem13.TotalCleared);
            // nonsense in the key is ignored, never a crash
            string old = SaveJson.ToText(Fresh()).TrimEnd();
            string odd = old.Substring(0, old.Length - 1) + ",\"world\":{\"grem13\":{\"places\":{\"hub\":{\"day\":7,\"mask\":\"x\",\"n\":-4},\"club\":5,\"\":{}},\"bosses\":[1,\"arena\",\"arena\"],\"rewards\":\"no\"}}}";
            WorldState o = WorldSave.Read(SaveJson.Load(odd, Today).Blob);
            Assert.AreEqual(0, o.Grem13.TotalCleared);
            CollectionAssert.AreEqual(new[] { "arena" }, o.Grem13.Bosses);
            Assert.AreEqual(0, o.Grem13.Rewards.Count);
        }

        // ---------- the off switch ----------

        [Test]
        public void Switch_Off_MeansNoGremlins_AndTheSettingTurnsThemOffToo()
        {
            Assert.IsFalse(Gremlins13Switch.On, "the editor never has the build's switch asset: off by default");
            Assert.AreEqual("switch", Gremlins13Rules.OffReason(false, false));
            Assert.AreEqual("switch", Gremlins13Rules.OffReason(false, true));
            Assert.AreEqual("setting", Gremlins13Rules.OffReason(true, true));
            Assert.AreEqual("", Gremlins13Rules.OffReason(true, false));
            Assert.IsNull(Gremlins13Hunt.Instance, "no hunt object exists with the switch off");
            Assert.IsNull(WorldTour.World.Gameplay.Gremlin13Bridge.TestHook, "and no test hook");
            Assert.IsTrue(File.ReadAllText("Assets/Editor/BuildWebWorld.cs").Contains("Gremlins13Default = \"on\";"), "the build word is on since the advisor approved the look (2026-12-06)");
        }

        // ---------- the data file ----------

        [Test]
        public void Data_Parses_TwoToFourEverywhere_EightBossesWithRewards()
        {
            Assert.IsTrue(File.Exists(DataPath), "Assets/StreamingAssets/gremlins13.json");
            Gremlins13Data d = Data();
            CollectionAssert.IsEmpty(d.Problems);
            foreach (string place in Gremlins13Spots.Places)
            {
                int n = d.SpotsOf(place).Count;
                Assert.GreaterOrEqual(n, Gremlins13Rules.MinPerPlace, place + " has at least 2");
                Assert.LessOrEqual(n, Gremlins13Rules.MaxPerPlace, place + " has at most 4");
            }
            Assert.AreEqual(9, d.Places.Count, "the hub and the eight venues");
            Assert.AreEqual(8, d.Bosses.Count);
            Assert.AreEqual(8, d.Bosses.Select(b => b.Id).Distinct().Count());
            Assert.AreEqual(8, d.Bosses.Select(b => b.Venue).Distinct().Count(), "one boss per venue");
            Assert.IsNull(d.BossOfVenue("hub"), "the hub has no boss");
            Assert.AreEqual("Feedback Fiend", d.BossOfVenue("club").Name);
            Assert.AreEqual("Curtain Creep", d.BossOfVenue("theater").Name);
            foreach (G13Boss b in d.Bosses)
            {
                Assert.IsTrue(Gremlins13Rules.BossPhasesOk(b.Answers), b.Id);
                Assert.IsNotNull(HomeCatalogue.ById(b.TrophyId), b.Id + " trophy " + b.TrophyId + " is a home piece");
                Assert.IsNotNull(AvatarCatalogue.ById(b.WearId), b.Id + " wear " + b.WearId + " is in the wardrobe catalogue");
                Assert.IsTrue(JournalBook.IsBossSticker(b.StickerId), b.Id + " sticker key " + b.StickerId);
                Assert.Greater(b.Coins, 0);
                Assert.IsFalse(string.IsNullOrEmpty(b.Name));
            }
            foreach (string p in new[] { "coffee", "records", "rec", "rooftop", "club", "theater", "festival", "arena" }) Assert.IsNotNull(d.BossOfVenue(p), p);
            // sizes: every place has a mix and no two spots are on top of each other
            foreach (var kv in d.Places)
                for (int i = 0; i < kv.Value.Count; i++)
                    for (int j = i + 1; j < kv.Value.Count; j++)
                        Assert.Greater(Vector2.Distance(new Vector2(kv.Value[i].X, kv.Value[i].Z), new Vector2(kv.Value[j].X, kv.Value[j].Z)), 5f, kv.Key + " spots " + i + " and " + j + " are apart");
        }

        [Test]
        public void Data_BadFiles_GiveNoGremlinsAndAProblem_NeverAThrow()
        {
            Assert.IsNotEmpty(Gremlins13Data.Parse("not json").Problems);
            Assert.IsNotEmpty(Gremlins13Data.Parse("[1,2]").Problems);
            Gremlins13Data d = Gremlins13Data.Parse("{\"places\":{\"hub\":[{\"x\":1}],\"club\":5},\"bosses\":[{\"id\":\"a\",\"venue\":\"club\",\"answers\":[1,1]}]}");
            Assert.AreEqual(0, d.SpotsOf("hub").Count);
            Assert.AreEqual(0, d.Bosses.Count, "a boss with bad phases is dropped");
            Assert.GreaterOrEqual(d.Problems.Count, 3);
            Assert.AreEqual(0, d.SpotsOf("nowhere").Count);
        }

        // ---------- every spot is on the walk raster, reachable by the click walk, and off the walk line ----------

        [Test]
        public void Spots_AreOpenReachableAndOffTheWalkLine_InEveryPlace()
        {
            Gremlins13Data d = Data();
            var failures = new System.Collections.Generic.List<string>();
            foreach (string place in Gremlins13Spots.Places)
            {
                Gremlins13Probe pr = Gremlins13Probe.Read(place);
                var points = d.SpotsOf(place).Select((s, i) => new { name = place + ":" + (i + 1), p = new Vector3(s.X, 0f, s.Z) }).ToList();
                G13Boss boss = d.BossOfVenue(place);
                if (boss != null) points.Add(new { name = "boss:" + boss.Id, p = new Vector3(boss.X, 0f, boss.Z) });
                foreach (var pt in points)
                {
                    float clear = pr.Clearance(pt.p);
                    if (clear < 0.9f) failures.Add(pt.name + " clearance " + clear.ToString("0.00") + " < 0.9 (not on the open walk raster)");
                    if (pr.Blocked(pt.p, PlayerController.PlanMargin)) failures.Add(pt.name + " is blocked for the click walk");
                    if (!pr.Reachable(pt.p)) failures.Add(pt.name + " is not reached by the click walk from PlayerSpawn");
                    float line = pr.WalkLineDistance(pt.p);
                    if (line < 1.8f) failures.Add(pt.name + " is " + line.ToString("0.0") + " m from the walk line (< 1.8)");
                    if (Vector3.Distance(pt.p, pr.Spawn) < 4f) failures.Add(pt.name + " is on top of the spawn");
                }
            }
            Assert.IsEmpty(failures, string.Join("\n", failures));
        }

        // ---------------------------------------------------------------- the kinds and the battle words (advisor's answer to 88)

        [Test]
        public void Kinds_FuzzIsTheDefault_WireNeedsOneMoreAnswer()
        {
            foreach (G13Size s in new[] { G13Size.Small, G13Size.Medium, G13Size.Large })
            {
                Assert.AreEqual(Gremlins13Rules.Hits(s), Gremlins13Rules.Hits(s, false));
                Assert.AreEqual(Gremlins13Rules.Hits(s) + 1, Gremlins13Rules.Hits(s, true), "a Wirehead of " + s + " is one answer tougher");
            }
            var d = Gremlins13Data.Parse("{ \"places\": { \"x\": [ { \"x\": 1, \"z\": 2, \"size\": \"small\" }, { \"x\": 3, \"z\": 4, \"size\": \"large\", \"kind\": \"wire\" }, { \"x\": 5, \"z\": 6, \"kind\": \"bogus\" } ] } }");
            var l = d.SpotsOf("x");
            Assert.AreEqual(3, l.Count);
            Assert.AreEqual("fuzz", l[0].Kind); Assert.IsFalse(l[0].Wire);
            Assert.AreEqual("wire", l[1].Kind); Assert.IsTrue(l[1].Wire);
            Assert.AreEqual("fuzz", l[2].Kind, "an unknown kind is a Fuzzball");
        }

        [Test]
        public void Data_WiresAppearFromTheFourthVenueOn_AndEveryBossNamesItsVenue()
        {
            Gremlins13Data d = Data();
            foreach (string early in new[] { "hub", "coffee", "records", "rec" })
                Assert.IsFalse(d.SpotsOf(early).Any(s => s.Wire), early + " has only Fuzzballs");
            foreach (string late in new[] { "rooftop", "club", "theater", "festival", "arena" })
                Assert.IsTrue(d.SpotsOf(late).Any(s => s.Wire), late + " has a Wirehead");
            Assert.AreEqual(8, d.Bosses.Count);
            foreach (G13Boss b in d.Bosses) Assert.IsFalse(string.IsNullOrEmpty(b.Venue), b.Id + " names its venue");
        }

        [Test]
        public void BattleSkin_NoTimer_OnlyInABattle()
        {
            WorldTour.Game.Show.BattleSkin.Clear();
            Assert.IsFalse(WorldTour.Game.Show.BattleSkin.NoTimer, "a show keeps its timer");
            WorldTour.Game.Show.BattleSkin.Set("Fuzzball", "Strum!");
            try { Assert.IsTrue(WorldTour.Game.Show.BattleSkin.NoTimer, "a stage 13 battle has none"); }
            finally { WorldTour.Game.Show.BattleSkin.Clear(); }
            WorldTour.Game.Show.BattleSkin.Untimed = true;
            try
            {
                Assert.IsTrue(WorldTour.Game.Show.BattleSkin.NoTimer, "nor has the Christmas battle");
                Assert.IsFalse(WorldTour.Game.Show.BattleSkin.Active, "which keeps the show's words");
            }
            finally { WorldTour.Game.Show.BattleSkin.Clear(); }
            Assert.IsFalse(WorldTour.Game.Show.BattleSkin.NoTimer, "and it is gone when the battle ends");
        }

        [Test]
        public void BattleFrame_GremlinIsAboutHalfHerHeight_AndTheLensMovesIn()
        {
            // a small Fuzzball about 0.55 m tall is grown to half of her 1.7 m; a big one is shrunk to its share; nothing is scaled wildly
            Assert.AreEqual(0.85f / 0.55f, WorldTour.World.Gameplay.BattleFrame.Fit(0.55f, 1.7f, WorldTour.World.Gameplay.BattleFrame.Fraction(0)), 1e-4f);
            Assert.AreEqual(1.7f * 0.5f / 1.2f, WorldTour.World.Gameplay.BattleFrame.Fit(1.2f, 1.7f, WorldTour.World.Gameplay.BattleFrame.Fraction(2)), 1e-4f);
            Assert.AreEqual(3f, WorldTour.World.Gameplay.BattleFrame.Fit(0.1f, 1.7f, 0.5f), "capped at 3 times");
            Assert.AreEqual(1f, WorldTour.World.Gameplay.BattleFrame.Fit(0f, 1.7f, 0.5f), "nothing to measure: unchanged");
            Assert.AreEqual(0.5f, WorldTour.World.Gameplay.BattleFrame.Fraction(0), 1e-6f);
            Assert.Less(WorldTour.World.Gameplay.BattleFrame.CamZoom, 0.9f);
            Assert.Greater(WorldTour.World.Gameplay.BattleFrame.CamZoom, 0.4f);
            // the spot beside her is on the camera's right; blocked sides are skipped; all blocked = none
            Vector3? s = WorldTour.World.Gameplay.BattleFrame.SideSpot(new Vector3(2f, 0f, 3f), Vector3.right, v => false);
            Assert.IsTrue(s.HasValue); Assert.Greater(s.Value.x, 2.5f);
            Vector3? s2 = WorldTour.World.Gameplay.BattleFrame.SideSpot(new Vector3(2f, 0f, 3f), Vector3.right, v => v.x < 2.8f);
            Assert.IsTrue(s2.HasValue); Assert.AreEqual(2.9f, s2.Value.x, 1e-4f);
            Assert.IsFalse(WorldTour.World.Gameplay.BattleFrame.SideSpot(Vector3.zero, Vector3.right, v => true).HasValue);
        }

        [Test]
        public void BattleSkin_NamesTheGremlinAndTheButton_OnlyWhileSet()
        {
            WorldTour.Game.Show.BattleSkin.Clear();
            Assert.AreEqual("the trailer", WorldTour.Game.Show.BattleSkin.LabelOr("the trailer"));
            Assert.AreEqual("Load it", WorldTour.Game.Show.BattleSkin.ActionOr("Load it"));
            WorldTour.Game.Show.BattleSkin.Set("Fuzzball", "Strum!");
            try
            {
                Assert.IsTrue(WorldTour.Game.Show.BattleSkin.Active);
                Assert.AreEqual("Fuzzball", WorldTour.Game.Show.BattleSkin.LabelOr("the trailer"));
                Assert.AreEqual("Strum!", WorldTour.Game.Show.BattleSkin.ActionOr("Load it"));
            }
            finally { WorldTour.Game.Show.BattleSkin.Clear(); }
            Assert.IsFalse(WorldTour.Game.Show.BattleSkin.Active);
        }
    }
}
