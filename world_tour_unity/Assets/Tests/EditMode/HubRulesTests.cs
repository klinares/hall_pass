using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using WorldTour.Core.Data;
using WorldTour.Core.Progress;
using WorldTour.Core.Tour;

namespace WorldTour.Core.Tests
{
    /// <summary>Phase 11A: the neighborhood hub as a place in the save, the way back out of an interior, the bus stop and the townspeople's lines.</summary>
    public class HubRulesTests
    {
        const string Today = "2026-11-28";

        static SaveBlob PlayedSave()
        {
            var s = SaveBlob.Defaults(Today);
            ProgressRules.AddFans(s, 24500);   // unlocks the record store
            return s;
        }

        // ---------- the save ----------

        [Test]
        public void HubPlace_RoundTripsThroughTheSaveText()
        {
            var s = PlayedSave();
            WorldSave.Write(s, new WorldState { Place = HubRules.Id, HasPosition = true, X = -16f, Z = 18.6f, MetCrew = { "coffee/Crew_1" } });
            string text = SaveJson.ToText(s);
            StringAssert.Contains("\"place\":\"hub\"", text);
            WorldState r = WorldSave.Read(SaveJson.Load(text, Today).Blob);
            Assert.AreEqual("hub", r.Place);
            Assert.IsTrue(r.HasPosition);
            Assert.AreEqual(-16f, r.X, 0.001f);
            Assert.AreEqual(18.6f, r.Z, 0.001f);
            CollectionAssert.AreEqual(new[] { "coffee/Crew_1" }, r.MetCrew);
        }

        [Test]
        public void OldSave_LoadsUnchanged_AndNeverNamesTheHub()
        {
            // a save from before the hub: no world key at all, and one on a venue
            var s = PlayedSave();
            string before = SaveJson.ToCanonical(s);
            SaveBlob back = SaveJson.Load(SaveJson.ToText(s), Today).Blob;
            Assert.AreEqual(before, SaveJson.ToCanonical(back), "nothing moves on a load");
            Assert.IsNull(WorldSave.Read(back).Place);
            Assert.IsNull(HubRules.ResumePlace(WorldSave.Read(back), "coffee", id => true, true), "no place saved: stay where the game opened");

            WorldSave.Write(s, new WorldState { Place = "records", HasPosition = true, X = 1f, Z = 2f });
            string withWorld = SaveJson.ToCanonical(s);
            SaveBlob again = SaveJson.Load(SaveJson.ToText(s), Today).Blob;
            Assert.AreEqual(withWorld, SaveJson.ToCanonical(again));
            WorldState w = WorldSave.Read(again);
            Assert.AreEqual("records", HubRules.ResumePlace(w, "coffee", id => true, true), "a venue save still resumes at that venue");
            Assert.AreEqual("coffee", HubRules.ReturnPlace(w, "coffee", true), "an old save leaves an interior to the coffee street");
        }

        // ---------- where a reload goes ----------

        [Test]
        public void Resume_GoesToTheHubOnlyWhenItIsBuilt()
        {
            var hub = new WorldState { Place = "hub", HasPosition = true, X = 3f, Z = 4f };
            Assert.AreEqual("hub", HubRules.ResumePlace(hub, "coffee", id => true, true));
            Assert.IsNull(HubRules.ResumePlace(hub, "coffee", id => true, false), "a build without the hub stays on the coffee street");
            Assert.IsNull(HubRules.ResumePlace(new WorldState { Place = "coffee" }, "coffee", id => true, true), "already there");
            Assert.IsNull(HubRules.ResumePlace(new WorldState { Place = "moon" }, "coffee", id => true, true), "an unknown place stays");
            Assert.IsNull(HubRules.ResumePlace(new WorldState { Place = "arena" }, "coffee", id => id != "arena", true), "a venue with no scene stays");
            Assert.IsNull(HubRules.ResumePlace(null, "coffee", id => true, true));
        }

        // ---------- leaving an interior ----------

        [Test]
        public void LeavingAnInterior_ReturnsToTheHubDoorOnlyWhenSheCameFromTheHub()
        {
            var fromHub = new WorldState { Place = "hub", HasPosition = true, X = -16f, Z = 18.6f };
            Assert.AreEqual("hub", HubRules.ReturnPlace(fromHub, "coffee", true));
            Assert.AreEqual("coffee", HubRules.ReturnPlace(fromHub, "coffee", false), "no hub in the build: the street");
            var fromStreet = new WorldState { Place = "coffee", HasPosition = true, X = 1.5f, Z = 5.5f };
            Assert.AreEqual("coffee", HubRules.ReturnPlace(fromStreet, "coffee", true), "the coffee street door still returns to the coffee street");
            Assert.AreEqual("coffee", HubRules.ReturnPlace(new WorldState(), "coffee", true));
            Assert.AreEqual("coffee", HubRules.ReturnPlace(null, null, true), "nothing known: the first venue");
        }

        // ---------- the bus stop ----------

        [Test]
        public void BusStops_AreTheUnlockedBuiltVenuesInTourOrder()
        {
            var s = PlayedSave();
            var stops = HubRules.BusStops(id => ProgressRules.Unlocked(s, id), id => true);
            CollectionAssert.AreEqual(new[] { "coffee", "records" }, stops.Select(v => v.Id).ToArray());
            stops = HubRules.BusStops(id => true, id => id != "rec");
            Assert.AreEqual(7, stops.Count);
            Assert.IsFalse(stops.Any(v => v.Id == "rec"), "a venue with no scene is not offered");
            stops = HubRules.BusStops(id => false, id => true);
            CollectionAssert.AreEqual(new[] { "coffee" }, stops.Select(v => v.Id).ToArray(), "the first stop is always open");
            Assert.AreEqual("bus to: record store", HubRules.BusLine(Venues.ById("records")));
        }

        // ---------- names and lines ----------

        [Test]
        public void ShopDoors_AndLots_HaveDistinctNames()
        {
            var doors = HubRules.Shops.Select(x => x.Door).Concat(HubRules.ReservedLots).Concat(new[] { "HomeDoor", "BoutiqueDoor" }).ToList();   // the coffee street's doors keep their own names
            Assert.AreEqual(doors.Count, doors.Distinct().Count());
            CollectionAssert.AreEqual(new[] { "Home", "Interior_Boutique", "Interior_Furniture", "Interior_Music", "Interior_Pets" }, HubRules.Shops.Select(x => x.Scene).ToArray());
            CollectionAssert.AreEqual(new[] { "ShopDoor_home", "ShopDoor_boutique", "ShopDoor_furniture", "ShopDoor_music", "ShopDoor_pets" }, HubRules.Shops.Select(x => x.Door).ToArray());
            foreach (HubShop x in HubRules.Shops) Assert.AreEqual(x.Label, x.Label.ToLowerInvariant());
        }

        static readonly string[] British = { "colour", "favour", "neighbour", "centre", "theatre", "realise", "organise", "grey", "mum", "cosy", "travelling" };

        [Test]
        public void Townspeople_AreTenToFifteen_EachWithOneShortLowerCaseLine()
        {
            Assert.That(HubRules.Folk.Length, Is.InRange(10, 15));
            Assert.AreEqual(HubRules.Folk.Length, HubRules.Folk.Select(f => f.Name).Distinct().Count(), "every name is different");
            foreach (HubFolk f in HubRules.Folk)
            {
                Assert.That(HubRules.WordCount(f.Line), Is.InRange(3, 12), f.Line);
                Assert.AreEqual(f.Line.ToLowerInvariant(), f.Line, "lower case: " + f.Line);
                Assert.AreEqual(f.Name.ToLowerInvariant(), f.Name);
                foreach (string w in British) Assert.IsFalse(Regex.IsMatch(f.Line + " " + f.Name, "\\b" + w), "american spelling: " + f.Line);
                // grade 5: short words (no word over 11 letters)
                foreach (string word in f.Line.Split(' ')) Assert.LessOrEqual(word.Trim('.', ',', '!', '?').Length, 11, word);
            }
            Assert.AreEqual(0, HubRules.WordCount(" "));
            Assert.AreEqual(3, HubRules.WordCount("one  two three"));
        }
    }
}
