using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using WorldTour.Core.Data;
using WorldTour.Core.Maths.Gen;
using WorldTour.Core.Meta;
using WorldTour.Core.Progress;
using WorldTour.World.Stickers125.Editor;
using WorldTour.World.Gremlins13;

namespace WorldTour.World.Stickers125.Tests
{
    /// <summary>
    /// Stage 12.5 (STICKERS): the data file (parses, ten per area, ids unique, designs and gifts exist), the plain rules (found once, coins once, the gift once per area), the save (an old save loads clean, the
    /// key is written only when not empty), the book's pages, and the fair-view rule for every sticker against the real scenes (the same rule the data maker used: nothing solid between the lens and the quad).
    /// </summary>
    public class Stickers125Tests
    {
        const string Today = "2026-12-06";
        const string DataPath = "Assets/StreamingAssets/stickers125.json";
        static SaveBlob Fresh() { return SaveBlob.Defaults(Today); }
        static SaveBlob Reload(SaveBlob s) { return SaveJson.Load(SaveJson.ToText(s), "2030-01-01").Blob; }
        static Stickers125Data Data() { return Stickers125Data.Parse(File.ReadAllText(DataPath)); }

        /// <summary>The book's seams are static: no test leaves them set (the journal tests in the same session must see today's pages).</summary>
        [TearDown]
        public void NothingStaysInstalled() { Stickers125Book.Install(null); Stickers125Switch.Use(false); }

        // ---------- the pick-up rule (12.5 part 2, STICKFIX) ----------

        [Test]
        public void Reach_E_TakesTheNearestInReach_TieGoesToLowerIndex()
        {
            var xs = new List<float> { 14.75f, 12.39f, 10.58f };
            var zs = new List<float> { -2.26f, -2.45f, -2.54f };
            Assert.AreEqual(0, Stickers125Reach.Nearest(xs, zs, 13.75f, -2.26f, 2.4f), "1.0 m beats 1.4 m");
            Assert.AreEqual(1, Stickers125Reach.Nearest(xs, zs, 13.3f, -2.26f, 2.4f), "she really stands nearer the second");
            Assert.AreEqual(-1, Stickers125Reach.Nearest(xs, zs, 0f, 0f, 2.4f), "none in reach");
            Assert.AreEqual(-1, Stickers125Reach.Nearest(null, null, 0f, 0f, 2.4f));
            // the P1: pushed 0.25 m off her stand point she is behind the wall decal of the stall beside her; E must still take the one she faces
            var nx = new List<float> { -1f, 0f, 0f }; var nz = new List<float> { 0f, -1f, -1f };
            Assert.AreEqual(0, Stickers125Reach.Nearest(xs, zs, nx, nz, 13.5f, -2.4f, 2.4f), "sticker 4 is behind her, sticker 1 in front");
            Assert.AreEqual(1, Stickers125Reach.Nearest(xs, zs, nx, nz, 12.39f, -3.45f, 2.4f), "in front of sticker 4's own wall it is taken");
            Assert.AreEqual(0, Stickers125Reach.Nearest(new List<float> { 1f, -1f }, new List<float> { 0f, 0f }, 0f, 0f, 2.4f), "a tie goes to the first");
        }

        [Test]
        public void Reach_FromItsOwnStandPoint_TheNearestIsItself_AlsoWhenPushedBack()
        {
            Stickers125Data d = Data();
            var bad = new List<string>();
            foreach (S125Area a in d.Areas)
            {
                var xs = a.Stickers.Select(s => s.X).ToList(); var zs = a.Stickers.Select(s => s.Z).ToList();
                var nxs = a.Stickers.Select(s => s.Floor ? 0f : s.Nx).ToList(); var nzs = a.Stickers.Select(s => s.Floor ? 0f : s.Nz).ToList();
                for (int i = 0; i < a.Stickers.Count; i++)
                {
                    S125Sticker s = a.Stickers[i];
                    int got = Stickers125Reach.Nearest(xs, zs, nxs, nzs, s.Sx, s.Sz, float.MaxValue);
                    if (got != i) bad.Add(a.Id + ":" + s.N + " takes " + (got < 0 ? "nothing" : a.Stickers[got].N.ToString()));
                    // and pushed 0.3 m back from the wall (the walk code does that to a stand point inside a keep-out margin)
                    if (!s.Floor)
                    {
                        got = Stickers125Reach.Nearest(xs, zs, nxs, nzs, s.Sx + s.Nx * 0.3f, s.Sz + s.Nz * 0.3f, float.MaxValue);
                        if (got < 0 || (got != i && (a.Stickers[got].Nx != s.Nx || a.Stickers[got].Nz != s.Nz))) bad.Add(a.Id + ":" + s.N + " pushed back takes " + (got < 0 ? "nothing" : a.Stickers[got].N.ToString()));
                    }
                }
            }
            Assert.AreEqual(0, bad.Count, "E at a stand point must take that sticker: " + string.Join(", ", bad));
        }

        // ---------- the counter (12.5 part 3, STICK3) ----------

        [Test]
        public void Counter_HiddenInAnAreaWithNoStickers_AndInNoArea_ShownWithThem()
        {
            const string row = "{ \"n\": 1, \"design\": \"d_full\", \"x\": 1, \"y\": 1, \"z\": 1, \"nx\": 0, \"nz\": -1, \"sx\": 1, \"sz\": 0, \"wx\": 1, \"wz\": -2, \"vis\": 1 }";
            Stickers125Data d = Stickers125Data.Parse("{ \"version\": 1, \"coins\": 3, \"designs\": {}, \"areas\": [ "
                + "{ \"id\": \"st_empty\", \"name\": \"e\", \"theme\": \"e\", \"gift\": \"\", \"giftName\": \"\", \"stickers\": [ ] }, "
                + "{ \"id\": \"st_full\", \"name\": \"f\", \"theme\": \"f\", \"gift\": \"\", \"giftName\": \"\", \"stickers\": [ " + row + " ] } ] }");
            Assert.IsFalse(Stickers125Hunt.HasCounter(null), "no area (switch off, or somewhere without stickers): no counter");
            Assert.IsFalse(Stickers125Hunt.HasCounter(d.Area("st_empty")), "an area with no stickers: no counter");
            Assert.AreEqual("", Stickers125Hunt.CounterText(d.Area("st_empty"), 0), "never 'stickers 0/0'");
            Assert.AreEqual("", Stickers125Hunt.CounterText(null, 0));
            Assert.IsTrue(Stickers125Hunt.HasCounter(d.Area("st_full")));
            Assert.AreEqual("stickers 0/1", Stickers125Hunt.CounterText(d.Area("st_full"), 0));
            Assert.AreEqual("stickers 1/1", Stickers125Hunt.CounterText(d.Area("st_full"), 1));
            foreach (S125Area a in Data().Areas) Assert.IsTrue(Stickers125Hunt.HasCounter(a), a.Id + " ships with stickers, so it has its counter");
        }

        // ---------- the data ----------

        static readonly string[] Unfinished = new string[0];   // 12.5 part 2 go-live: every street ships empty (venue stickers only); street stickers come in a later round
        /// <summary>Club and rooftop have few fair wall sites (12.5 part 2): an area ships with fewer than ten, never fewer than this. PROOF125 dropped the stands inside a gremlin's E range (club 5 and 6, rooftop 7), so the club ships with 5.</summary>
        const int MinPerVenue = 8, MinPerStreet = 6;   // 12.5 part 3 (STICK3): club and rooftop won back to 8; every street holds at least 6
        static bool Done(S125Area a) { return System.Array.IndexOf(Unfinished, a.Id) < 0; }

        [Test]
        public void Data_Parses_TenPerArea_IdsUnique()
        {
            Assert.IsTrue(File.Exists(DataPath), DataPath);
            Stickers125Data d = Data();
            Assert.AreEqual(0, d.Problems.Count, string.Join("; ", d.Problems));
            string[] want = { "hub", "coffee", "records", "rec", "rooftop", "club", "theater", "festival", "arena" };
            foreach (string id in want) Assert.IsNotNull(d.Area(id), "area " + id);
            var designs = new HashSet<string>();
            foreach (S125Area a in d.Areas)
            {
                if (!Done(a)) { }   // STREETA's four streets are not in the build and still have their round-4 counts; they get their own re-site before they go in
                else if (a.Id.StartsWith("st_", System.StringComparison.Ordinal)) { Assert.GreaterOrEqual(a.Stickers.Count, MinPerStreet, a.Id + " has at least " + MinPerStreet); Assert.LessOrEqual(a.Stickers.Count, 10); } else Assert.IsTrue(a.Stickers.Count >= MinPerVenue && a.Stickers.Count <= Stickers125Data.PerArea, a.Id + " has " + a.Stickers.Count + ": between " + MinPerVenue + " and ten");
                var ns = new HashSet<int>();
                for (int k = 0; k < a.Stickers.Count; k++) Assert.AreEqual(k + 1, a.Stickers[k].N, a.Id + ": the numbers run 1..count with no gap (the book slot is n-1)");
                foreach (S125Sticker s in a.Stickers)
                {
                    Assert.IsTrue(ns.Add(s.N), a.Id + " n=" + s.N + " is unique");
                    Assert.IsTrue(designs.Add(s.Design), a.Id + " " + s.Design + ": a design id is used once in the whole file");
                    Assert.IsFalse(float.IsNaN(s.X + s.Y + s.Z + s.Sx + s.Sz + s.Wx + s.Wz), "numbers");
                    Assert.AreEqual(1f, Mathf.Sqrt(s.Nx * s.Nx + s.Nz * s.Nz + s.Ny * s.Ny), 0.01f, "the sticker's direction is a unit vector (a wall's, or up for one on the ground)");
                    if (s.Floor) Assert.Less(Mathf.Abs(s.Y), 0.4f, "a floor sticker lies on the ground"); else { Assert.Greater(s.Y, 0.4f); Assert.Less(s.Y, 1.7f, "on the wall between knee and head height"); }
                }
            }
            Assert.GreaterOrEqual(d.TotalStickers, 135);   // 12.5 part 3: the venues plus every street
        }

        [Test]
        public void Data_EveryDesign_HasNameArtAndGift()
        {
            Stickers125Data d = Data();
            foreach (S125Area a in d.Areas)
            {
                Assert.IsTrue(Stickers125Save.GiftExists(a.Gift), a.Id + " gift " + a.Gift + " exists in the catalogues");
                Assert.IsNotEmpty(a.GiftName);
                foreach (S125Sticker s in a.Stickers)
                {
                    Assert.IsTrue(File.Exists(Stickers125Setup.ArtDir + s.Design + ".png"), s.Design + ".png is in the art folder");
                    if (a.Id != "steam15") Assert.AreNotEqual("sticker", d.NameOf(s.Design), s.Design + " has a name in the data");   // 15D: Brasswick's ten have no name until the text switch is on (they show the generic "sticker")
                }
            }
        }

        [Test]
        public void Designs_TableMatchesNames_TenEach()
        {
            Assert.AreEqual(9, Stickers125Designs.Themes.Length);
            for (int k = 0; k < Stickers125Designs.Themes.Length; k++)
            {
                Assert.AreEqual(11, Stickers125Designs.Themes[k].Length, Stickers125Designs.Themes[k][0] + ": theme and ten designs");
                Assert.AreEqual(10, Stickers125Designs.Names[k].Length, Stickers125Designs.Themes[k][0] + ": ten display names");
                foreach (string id in Stickers125Designs.Ids(Stickers125Designs.Themes[k][0], false))
                    Assert.IsTrue(File.Exists(Stickers125Setup.ArtDir + id + ".png"), id);
            }
            Assert.AreEqual(17, Stickers125Designs.Areas.Length);
        }

        [Test]
        public void Data_BadFile_MeansNoStickers_NeverACrash()
        {
            Assert.AreEqual(0, Stickers125Data.Parse("{ nope").Areas.Count);
            Assert.AreEqual(0, Stickers125Data.Parse("[]").Areas.Count);
            Assert.Greater(Stickers125Data.Parse("{}").Problems.Count, 0);
            Stickers125Data d = Stickers125Data.Parse("{\"areas\":[{\"id\":\"x\",\"stickers\":[{\"n\":3,\"x\":1,\"z\":2},{\"n\":3,\"x\":1,\"z\":2},{\"n\":11,\"x\":1,\"z\":2},{\"x\":1}]}]}");
            Assert.AreEqual(1, d.Area("x").Stickers.Count, "a repeated n, an n out of range and a sticker without z are dropped");
            Assert.Greater(d.Problems.Count, 0);
        }

        // ---------- found, once ----------

        static Stickers125Data Tiny()
        {
            var d = new Stickers125Data();
            var a = new S125Area { Id = "coffee", Name = "the coffee shop", Gift = "furn:menu", GiftName = "chalk board" };
            for (int i = 1; i <= 10; i++) a.Stickers.Add(new S125Sticker { N = i, Design = "stk125_coffee_cup" });
            d.Areas.Add(a);
            return d;
        }

        [Test]
        public void Find_IsNewOnce_CoinsOnce()
        {
            var st = new Stk125State(); Stickers125Data d = Tiny();
            S125Found r = st.Find(d, "coffee", 4);
            Assert.IsTrue(r.New); Assert.AreEqual(3, r.Coins); Assert.AreEqual(1, r.InArea);
            S125Found again = st.Find(d, "coffee", 4);
            Assert.IsFalse(again.New); Assert.AreEqual(0, again.Coins); Assert.IsFalse(again.GiftNow);
            Assert.AreEqual(1, st.Count("coffee")); Assert.IsTrue(st.Has("coffee", 4)); Assert.IsFalse(st.Has("coffee", 5));
            Assert.IsFalse(st.Find(d, "coffee", 11).New, "no such sticker"); Assert.IsFalse(st.Find(d, "nowhere", 1).New);
        }

        [Test]
        public void Find_TenthGivesTheGiftOnce_AndNeverAgain()
        {
            var st = new Stk125State(); Stickers125Data d = Tiny();
            for (int i = 1; i <= 9; i++) { S125Found r = st.Find(d, "coffee", i); Assert.IsFalse(r.AreaComplete, "not before ten"); Assert.IsFalse(r.GiftNow); }
            S125Found last = st.Find(d, "coffee", 10);
            Assert.IsTrue(last.AreaComplete); Assert.IsTrue(last.GiftNow); Assert.AreEqual(10, last.InArea);
            Assert.IsFalse(st.Find(d, "coffee", 10).GiftNow, "asking again gives no second gift");
            st.Found["coffee"] = 0; st.Find(d, "coffee", 1);   // even if she somehow lost some and found them again, the gift flag stays
            for (int i = 2; i <= 10; i++) Assert.IsFalse(st.Find(d, "coffee", i).GiftNow);
            Assert.AreEqual(10, st.Total);
        }

        [Test]
        public void Take_AddsCoinsAndTheGiftToTheSave_Once()
        {
            SaveBlob blob = Fresh(); var st = new Stk125State(); Stickers125Data d = Tiny();
            long coins0 = blob.Fans.Coins; int owned0 = blob.Home.Owned.Count(x => x == "furn:menu");
            string gift;
            for (int i = 1; i <= 9; i++) { Stickers125Save.Take(blob, st, d, "coffee", i, out gift); Assert.AreEqual("", gift); }
            Stickers125Save.Take(blob, st, d, "coffee", 10, out gift);
            Assert.AreEqual("furn:menu", gift);
            Assert.AreEqual(coins0 + 30, blob.Fans.Coins);
            Assert.AreEqual(owned0 + 1, blob.Home.Owned.Count(x => x == "furn:menu"), "the chalk board is in the box");
            Stickers125Save.Take(blob, st, d, "coffee", 10, out gift);
            Assert.AreEqual("", gift); Assert.AreEqual(coins0 + 30, blob.Fans.Coins); Assert.AreEqual(owned0 + 1, blob.Home.Owned.Count(x => x == "furn:menu"), "nothing twice");
        }

        [Test]
        public void Take_WardrobeGift_AndUnknownGift()
        {
            SaveBlob blob = Fresh();
            Assert.IsFalse(Stickers125Save.GiveGift(blob, "furn:no_such_thing"));
            Assert.IsFalse(Stickers125Save.GiveGift(blob, "hat:no_such_hat"));
            Assert.IsFalse(Stickers125Save.GiveGift(blob, ""));
            Assert.IsTrue(Stickers125Save.GiveGift(blob, "hat:crown")); Assert.IsTrue(blob.Avatar.Owned.Contains("hat:crown"));
            Assert.IsTrue(Stickers125Save.GiveGift(blob, "hat:crown"), "owning it already is fine"); Assert.AreEqual(1, blob.Avatar.Owned.Count(x => x == "hat:crown"));
        }

        // ---------- the save ----------

        [Test]
        public void Save_OldSaveLoadsClean_NothingWrittenWhenEmpty()
        {
            SaveBlob blob = Fresh();
            Assert.IsTrue(Stickers125Save.Read(blob).IsEmpty, "an old save has nothing found");
            blob.Extra = JsonValue.Obj().Set("world", JsonValue.Obj().Set("place", "hub"));
            string before = SaveJson.ToText(blob);
            Stickers125Save.Write(blob, new Stk125State());
            Assert.AreEqual(before, SaveJson.ToText(blob), "an empty state writes nothing: the save is exactly as it was");
            Assert.IsNull(blob.Extra["stick125"]);
            Assert.IsTrue(Stickers125Save.Read(Reload(blob)).IsEmpty);
            Assert.IsNotNull(Reload(blob).Extra["world"], "the world key is untouched");
        }

        [Test]
        public void Save_RoundTrip_KeepsFoundAndGifts_AndOtherKeys()
        {
            SaveBlob blob = Fresh();
            blob.Extra = JsonValue.Obj().Set("world", JsonValue.Obj().Set("place", "hub"));
            var st = new Stk125State(); Stickers125Data d = Tiny();
            st.Find(d, "coffee", 2); st.Find(d, "coffee", 9);
            Stickers125Save.Write(blob, st);
            SaveBlob back = Reload(blob);
            Stk125State got = Stickers125Save.Read(back);
            Assert.IsTrue(got.Has("coffee", 2)); Assert.IsTrue(got.Has("coffee", 9)); Assert.IsFalse(got.Has("coffee", 3)); Assert.AreEqual(2, got.Count("coffee"));
            Assert.IsNotNull(back.Extra["world"], "the world key is still there");
            for (int i = 1; i <= 10; i++) st.Find(d, "coffee", i);
            Stickers125Save.Write(blob, st);
            Assert.IsTrue(Stickers125Save.Read(Reload(blob)).Gifts.Contains("coffee"));
            Stickers125Save.Reset(blob, st);
            Assert.IsNull(blob.Extra["stick125"], "reset removes the key again"); Assert.IsNotNull(blob.Extra["world"]);
        }

        [Test]
        public void Save_BadValues_AreIgnored()
        {
            Stk125State s = Stk125State.Read(StrictJson.Parse("{\"found\":{\"coffee\":99999,\"hub\":\"x\",\"\":3,\"rec\":5},\"gifts\":[1,\"hub\",\"\"]}"));
            Assert.AreEqual(10, s.Count("coffee"), "a mask is held to ten bits");
            Assert.AreEqual(2, s.Count("rec")); Assert.AreEqual(0, s.Count("hub"));
            Assert.IsTrue(s.Gifts.Contains("hub")); Assert.AreEqual(1, s.Gifts.Count);
            Assert.IsTrue(Stk125State.Read(null).IsEmpty);
        }

        // ---------- the book ----------

        [Test]
        public void Book_OnePagePerArea_TenSlots_GreyUntilFound_WithCounts()
        {
            Stickers125Data d = Data();
            var keepExists = Stickers125Book.Exists; Stickers125Book.Exists = ar => Done(ar);   // the editor build has no street scenes: this test is about the page layout
            try {
            Stickers125Book.Install(d);
            SaveBlob blob = Fresh();
            List<JournalPage> pages = Stickers125Book.Pages(blob, 3);
            int shownAreas = d.Areas.Count(Done); Assert.AreEqual(shownAreas, pages.Count); Assert.AreEqual(3, pages[0].Number); Assert.AreEqual(3 + shownAreas - 1, pages.Last().Number);
            foreach (JournalPage p in pages) { Assert.GreaterOrEqual(p.Slots.Count, MinPerStreet); Assert.LessOrEqual(p.Slots.Count, 10); foreach (JournalSlot sl in p.Slots) { Assert.IsFalse(sl.Earned, "greyed until found"); Assert.AreEqual("hidden sticker", sl.Name); StringAssert.StartsWith("hidden in ", sl.Note); Assert.IsFalse(sl.Fresh); } }
            var st = new Stk125State(); st.Find(d, "coffee", 3); st.Find(d, "coffee", 7); st.Find(d, "hub", 1);
            Stickers125Save.Write(blob, st);
            pages = Stickers125Book.Pages(blob, 0);
            JournalPage coffee = pages[d.Areas.FindIndex(a => a.Id == "coffee")];
            Assert.AreEqual(2, coffee.Slots.Count(s => s.Earned)); Assert.IsTrue(coffee.Slots[2].Earned); Assert.IsTrue(coffee.Slots[6].Earned);
            StringAssert.StartsWith("found in ", coffee.Slots[2].Note); Assert.AreNotEqual("hidden sticker", coffee.Slots[2].Name);
            Assert.AreEqual(d.Area("coffee").ByN(3).Design, coffee.Slots[2].Art);
            string title = Stickers125Book.Title(Stickers125Save.Read(blob), d.Area("coffee"), d);
            StringAssert.Contains("2 of " + d.Area("coffee").Stickers.Count + " found", title); StringAssert.Contains("3 of " + d.Areas.Where(Done).Sum(a => a.Stickers.Count), title);
            var keys = pages.SelectMany(p => p.Slots).Select(s => s.Key).ToList();
            Assert.AreEqual(keys.Count, keys.Distinct().Count(), "every slot key is unique");
            } finally { Stickers125Book.Exists = keepExists; }
        }

        [Test]
        public void Book_HidesAreasNotInTheBuild_AndTotalsCountOnlyThoseThatExist()
        {
            // 12.5 part 2 go-live: the shipped streets have no stickers yet, so this rule is checked on a small data set of its own (two venues, three streets)
            const string row = "{{ \"n\": {0}, \"design\": \"{1}\", \"x\": 1, \"y\": 1, \"z\": 1, \"nx\": 0, \"nz\": -1, \"sx\": 1, \"sz\": 0, \"wx\": 1, \"wz\": -2, \"vis\": 1 }}";
            System.Func<string, string> area = id => "{ \"id\": \"" + id + "\", \"name\": \"" + id + "\", \"theme\": \"" + id + "\", \"gift\": \"\", \"giftName\": \"\", \"stickers\": [ "
                + string.Format(row, 1, "t_" + id + "_a") + ", " + string.Format(row, 2, "t_" + id + "_b") + " ] }";
            Stickers125Data d = Stickers125Data.Parse("{ \"version\": 1, \"coins\": 3, \"designs\": {}, \"areas\": [ " + area("hub") + ", " + area("coffee") + ", " + area("st_club") + ", " + area("st_arena") + ", " + area("st_coffee") + " ] }");
            Assert.AreEqual(0, d.Problems.Count, string.Join("; ", d.Problems));
            var keep = Stickers125Book.Exists;
            try
            {
                Stickers125Book.Install(d);
                Stickers125Book.Exists = a => !a.Id.StartsWith("st_", System.StringComparison.Ordinal) || a.Id == "st_club" || a.Id == "st_arena";   // only two of the eight streets are in this build
                SaveBlob blob = Fresh();
                List<JournalPage> pages = Stickers125Book.Pages(blob, 0);
                int want = d.Areas.Count(a => !a.Id.StartsWith("st_", System.StringComparison.Ordinal)) + 2;
                Assert.AreEqual(want, pages.Count, "one page per area that exists");
                Assert.IsFalse(pages.SelectMany(p => p.Slots).Any(s => s.Key.StartsWith("stk125:st_coffee:")), "no slot of a street that is not in the build");
                Assert.IsTrue(pages.SelectMany(p => p.Slots).Any(s => s.Key.StartsWith("stk125:st_club:")));
                int total = d.Areas.Where(a => Stickers125Book.Exists(a)).Sum(a => a.Stickers.Count);
                string title = Stickers125Book.Title(new Stk125State(), d.Area("hub"), d);
                StringAssert.Contains("of " + total, title, "the total counts only the areas that exist");
                Assert.Less(total, d.Areas.Sum(a => a.Stickers.Count));
                // a sticker found in a street that is not in the build (an old save, or a later build) is not counted
                var st = new Stk125State(); st.Find(d, "st_coffee", 1); st.Find(d, "hub", 1);
                Stickers125Save.Write(blob, st);
                StringAssert.Contains("all hidden stickers: 1 of " + total, Stickers125Book.Title(Stickers125Save.Read(blob), d.Area("hub"), d));
            }
            finally { Stickers125Book.Exists = keep; Stickers125Book.Install(null); }
        }

        [Test]
        public void Book_WithoutData_AddsNoPages()
        {
            Stickers125Book.Install(null);
            Assert.AreEqual(0, Stickers125Book.Pages(Fresh(), 0).Count);
            Assert.IsNull(JournalExtraPages.Provider, "no data, no seam");
        }

        // ---------- the switch ----------

        [Test]
        public void Switch_IsOffByDefault_AndHasNoArtWithoutASet()
        {
            Stickers125Switch.Use(false);
            Assert.IsFalse(Stickers125Switch.On); Assert.IsNull(Stickers125Switch.Art("stk125_coffee_cup"));
        }

        [Test]
        public void SetAsset_HoldsEverySprite_AndTheDecalMaterial()
        {
            var set = UnityEditor.AssetDatabase.LoadAssetAtPath<Stickers125Set>(Stickers125Setup.SetPath);
            Assert.IsNotNull(set, "Stickers125Live.asset (run Tools/Stickers125/Build set)");
            Assert.IsNotNull(set.decal); Assert.GreaterOrEqual(set.sprites.Count, 90);
            Stickers125Data d = Data();
            var names = new HashSet<string>(set.sprites.Where(s => s != null).Select(s => s.name));
            foreach (S125Area a in d.Areas) foreach (S125Sticker s in a.Stickers) Assert.IsTrue(names.Contains(s.Design), s.Design + " is in the set");
        }
    }

    /// <summary>The fair-view rule for every sticker in the real scenes (opens each scene once, no change saved). Logs one WT_STICK125_VIS line per sticker.</summary>
    public class Stickers125VisTests
    {
        [Test]
        public void EverySticker_IsSeenFromItsWalkLinePoint_AndOffTheCrewAndGremlins()
        {
            Stickers125Data d = Stickers125Data.Parse(File.ReadAllText("Assets/StreamingAssets/stickers125.json"));
            int total = 0, ok = 0;
            var bad = new List<string>();
            foreach (S125Area a in d.Areas)
            {
                Stickers125Designs.Area ar = Stickers125Designs.Areas.FirstOrDefault(x => x.Id == a.Id);
                if (ar == null) continue;   // 15D: Brasswick (steam15) lives in a place bundle, not a scene of the editor build; its stickers are checked by the web test
                if (!File.Exists(Stickers125Spots.ScenesDir + ar.Scene + ".unity")) continue;
                Stickers125Spots.Load(ar, w =>
                {
                    foreach (S125Sticker s in a.Stickers)
                    {
                        total++;
                        Vector3 q = new Vector3(s.X, s.Y, s.Z), n = s.Floor ? Vector3.up : new Vector3(s.Nx, 0f, s.Nz), walk = new Vector3(s.Wx, 0f, s.Wz);
                        float seenStand = Stickers125Spots.Seen(w, walk, q, n, false, Stickers125Spots.Runtime), seenRun = Stickers125Spots.Seen(w, walk, q, n, true, Stickers125Spots.Runtime);   // the data maker used strict rules where it could and these (the lowest bar: standing at the nearest walk point, as the brief says) where an area was tight
                        bool standOpen = w.Probe.Clearance(new Vector3(s.Sx, 0f, s.Sz)) >= 0.3f, reach = w.Probe.Reachable(new Vector3(s.Sx, 0f, s.Sz));
                        float dc = float.MaxValue;
                        foreach (Vector3 c in w.Probe.Crew) dc = Mathf.Min(dc, Vector3.Distance(new Vector3(q.x, 0f, q.z), new Vector3(c.x, 0f, c.z)));
                        float dd = float.MaxValue;
                        foreach (Vector3 dr in w.Doors) dd = Mathf.Min(dd, Vector3.Distance(new Vector3(q.x, 0f, q.z), dr));   // E must never take a door instead of the sticker
                        bool good = seenStand >= 0.999f && standOpen && reach && dc >= 2.0f && dd >= 2.4f;
                        if (good) ok++; else bad.Add(a.Id + ":" + s.N + " stand=" + seenStand + " run=" + seenRun + " open=" + standOpen + " reach=" + reach + " crew=" + dc + " door=" + dd);
                        Debug.Log("WT_STICK125_VIS area=" + a.Id + " n=" + s.N + " stand=" + seenStand.ToString("0.00") + " run=" + seenRun.ToString("0.00") + " open=" + (standOpen ? 1 : 0) + " reach=" + (reach ? 1 : 0) + " ok=" + (good ? 1 : 0));
                    }
                });
            }
            Debug.Log("WT_STICK125_VIS_ALL total=" + total + " ok=" + ok + " pct=" + (total == 0 ? 0 : 100 * ok / total));
            Assert.AreEqual(total, ok, "stickers not fair: " + string.Join(" | ", bad));
            Assert.GreaterOrEqual(total, 135);   // 12.5 part 3: venues plus streets
        }
    }
}
