using System.Collections.Generic;
using WorldTour.Core.Meta;
using WorldTour.Core.Progress;
using WorldTour.Core.Tour;

namespace WorldTour.World.Gremlins13
{
    /// <summary>What one cleared everyday gremlin gave (all zero when the spot was already cleared today).</summary>
    public struct G13Reward
    {
        public bool NewClear;
        public int Coins;
        /// <summary>The "Static cleared" counter of the place after this one.</summary>
        public int ClearedHere;
    }

    /// <summary>What beating a boss gave: each flag is true only the one time the reward was handed over.</summary>
    public struct G13BossReward
    {
        public bool Beaten;
        public int Coins;
        public bool Sticker, Trophy, Wear;
    }

    /// <summary>
    /// Stage 13 (BATTLE13): the save side of the battle system. Everything lives in <c>world.grem13</c> (<see cref="Grem13State"/>) except what the rewards add to the places they already live:
    /// coins in the fans, the boss sticker as a key in <c>journal.stickers</c>, the trophy in the home box, the wardrobe item in <c>avatar.owned</c>. Every reward key is written to
    /// <c>grem13.rewards</c> the moment it is handed over, so it is granted once, ever (even after a reset of the day, a reload or a second fight).
    /// </summary>
    public static class Gremlins13Save
    {
        public static string CoinKey(string bossId) { return "coins:" + bossId; }
        public static string StickerKey(string bossId) { return "sticker:" + bossId; }
        public static string TrophyKey(string bossId) { return "trophy:" + bossId; }
        public static string WearKey(string bossId) { return "wear:" + bossId; }

        /// <summary>A cleared everyday gremlin: marks its spot cleared today, counts it for the place and gives its coins. Asking again for the same spot today gives nothing.</summary>
        public static G13Reward ClearSpot(SaveBlob blob, WorldState world, string place, int spot, G13Size size, string today)
        {
            var r = new G13Reward();
            if (blob == null || world == null) return r;
            if (!Gremlins13Rules.Clear(world.Grem13, place, spot, today)) { r.ClearedHere = ClearedHere(world, place); return r; }
            int coins = Gremlins13Rules.Coins(size);
            blob.Fans.Coins += coins;
            r.NewClear = true;
            r.Coins = coins;
            r.ClearedHere = ClearedHere(world, place);
            return r;
        }

        public static int ClearedHere(WorldState world, string place)
        {
            Grem13Place p = world != null ? world.Grem13.Place(place, false) : null;
            return p != null ? p.Cleared : 0;
        }

        /// <summary>
        /// A beaten boss: the venue is marked beaten (<c>grem13.bosses</c>) and each reward not yet given is given: coins, the sticker, the home trophy, the wardrobe item. A reward whose id is empty
        /// or unknown to the catalogues is skipped (not recorded, so it can still come when the catalogue learns it). Nothing is given twice.
        /// </summary>
        public static G13BossReward BeatBoss(SaveBlob blob, WorldState world, G13Boss boss, string today)
        {
            var r = new G13BossReward();
            if (blob == null || world == null || boss == null) return r;
            Grem13State g = world.Grem13;
            if (!g.Bosses.Contains(boss.Venue)) { g.Bosses.Add(boss.Venue); r.Beaten = true; }
            if (!g.Rewards.Contains(CoinKey(boss.Id)) && boss.Coins > 0)
            {
                g.Rewards.Add(CoinKey(boss.Id));
                blob.Fans.Coins += boss.Coins;
                r.Coins = boss.Coins;
            }
            if (!string.IsNullOrEmpty(boss.StickerId) && !g.Rewards.Contains(StickerKey(boss.Id)))
            {
                g.Rewards.Add(StickerKey(boss.Id));
                if (!blob.Journal.Stickers.ContainsKey(boss.StickerId)) blob.Journal.Stickers[boss.StickerId] = today ?? "";
                r.Sticker = true;
            }
            if (!string.IsNullOrEmpty(boss.TrophyId) && !g.Rewards.Contains(TrophyKey(boss.Id)) && HomeCatalogue.ById(boss.TrophyId) != null)
            {
                g.Rewards.Add(TrophyKey(boss.Id));
                HomeRules.Grant(blob, boss.TrophyId);
                r.Trophy = true;
            }
            if (!string.IsNullOrEmpty(boss.WearId) && !g.Rewards.Contains(WearKey(boss.Id)) && AvatarCatalogue.ById(boss.WearId) != null)
            {
                g.Rewards.Add(WearKey(boss.Id));
                if (!blob.Avatar.Owned.Contains(boss.WearId)) blob.Avatar.Owned.Add(boss.WearId);
                r.Wear = true;
            }
            return r;
        }

        /// <summary>Test hook "reset": the whole stage 13 state away again (cleared spots, counters, bosses, reward keys) and what the rewards gave taken back, so a test can earn them again.</summary>
        public static void Reset(SaveBlob blob, WorldState world, IEnumerable<G13Boss> bosses)
        {
            if (world != null) { world.Grem13.Places.Clear(); world.Grem13.Bosses.Clear(); world.Grem13.Rewards.Clear(); }
            if (blob == null || bosses == null) return;
            foreach (G13Boss b in bosses)
            {
                if (!string.IsNullOrEmpty(b.StickerId)) blob.Journal.Stickers.Remove(b.StickerId);
                if (!string.IsNullOrEmpty(b.TrophyId))
                {
                    blob.Home.Owned.RemoveAll(x => x == b.TrophyId);
                    blob.Home.Placed.RemoveAll(x => x.Id == b.TrophyId);
                }
            }
        }
    }
}
