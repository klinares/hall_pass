using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using WorldTour.Core.Meta;
using WorldTour.Core.Progress;
using WorldTour.World.Characters12;

namespace WorldTour.World.Dogs125.Tests
{
    /// <summary>
    /// Stage 12.5 (DOGS): the data file parses and obeys its rules (ten or more dogs, unique ids and names, every dog has a breed and a line of 12 words or fewer, known looks and places), the plain rules (pet once per
    /// visit, the all-dogs sticker once), the save round trip (an old save is untouched), the ten looks build into meshes inside the budget, and no dog is a bicolor shepherd.
    /// </summary>
    public class Dogs125Tests
    {
        const string DataPath = "Assets/StreamingAssets/dogs125.json";
        static Dogs125Data Data() { return Dogs125Data.Parse(File.ReadAllText(DataPath)); }
        static List<string> Ids(Dogs125Data d) { return d.dogs.Select(x => x.id).ToList(); }

        [Test]
        public void Data_Parses_TenOrMoreDogs_NoProblems()
        {
            var problems = new List<string>();
            Dogs125Data d = Dogs125Data.Parse(File.ReadAllText(DataPath), problems);
            CollectionAssert.IsEmpty(problems);
            Assert.GreaterOrEqual(d.dogs.Count, 10);
            CollectionAssert.IsEmpty(d.Check(Dogs125Looks.Ids));
        }

        [Test]
        public void Data_NamesAndIdsUnique_EveryDogHasBreedAndShortLine()
        {
            Dogs125Data d = Data();
            Assert.AreEqual(d.dogs.Count, d.dogs.Select(x => x.name).Distinct().Count());
            Assert.AreEqual(d.dogs.Count, d.dogs.Select(x => x.id).Distinct().Count());
            foreach (Dog125Entry e in d.dogs)
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(e.breed), e.id + " breed");
                Assert.IsFalse(string.IsNullOrWhiteSpace(e.line), e.id + " line");
                Assert.LessOrEqual(Dogs125Rules.Words(e.line), 12, e.id + ": " + e.line);
            }
        }

        [Test]
        public void Data_Places_AreKnown_AndCoverTheTown()
        {
            Dogs125Data d = Data();
            foreach (string place in Dogs125Data.Wheres) Assert.IsTrue(d.dogs.Any(x => x.place == place), "no dog at " + place);
            Assert.GreaterOrEqual(d.dogs.Count(x => x.place == "run"), 3);
            Assert.LessOrEqual(d.dogs.Count(x => x.place == "run"), 4);
            Assert.GreaterOrEqual(d.dogs.Count(x => x.place == "walk"), 2);
        }

        [Test]
        public void Data_BadText_GivesEmptySet_NoThrow()
        {
            var p = new List<string>();
            Assert.AreEqual(0, Dogs125Data.Parse(null, p).dogs.Count);
            Assert.AreEqual(0, Dogs125Data.Parse("{not json", p).dogs.Count);
            Assert.AreEqual(0, Dogs125Data.Parse("{\"dogs\":[{\"id\":\"\",\"name\":\"x\"}]}", p).dogs.Count);
            Assert.GreaterOrEqual(p.Count, 3);
        }

        [Test]
        public void Data_Gift_ExistsInTheCatalogues_WhenNamed()
        {
            Dogs125Data d = Data();
            if (!string.IsNullOrEmpty(d.gift)) Assert.IsTrue(WorldTour.World.Stickers125.Stickers125Save.GiftExists(d.gift), d.gift);
        }

        // ---------- the rules

        [Test]
        public void Pet_FirstTime_Counts_ThenAgainOnANewVisit_ThenOnlyAWag()
        {
            var st = new Dogs125State();
            IList<string> ids = Ids(Data());
            Assert.AreEqual(PetOutcome.First, Dogs125Rules.Pet(st, "biscuit", ids));
            Assert.AreEqual(PetOutcome.Already, Dogs125Rules.Pet(st, "biscuit", ids));
            Assert.AreEqual(1, Dogs125Rules.Count(st, ids));
            st.NewVisit();
            Assert.AreEqual(PetOutcome.Again, Dogs125Rules.Pet(st, "biscuit", ids));
            Assert.AreEqual(PetOutcome.Already, Dogs125Rules.Pet(st, "biscuit", ids));
            Assert.AreEqual(1, Dogs125Rules.Count(st, ids));
        }

        [Test]
        public void Pet_UnknownDog_IsUnknown()
        {
            Assert.AreEqual(PetOutcome.Unknown, Dogs125Rules.Pet(new Dogs125State(), "nobody", Ids(Data())));
            Assert.AreEqual(PetOutcome.Unknown, Dogs125Rules.Pet(null, "biscuit", Ids(Data())));
        }

        [Test]
        public void Sticker_AfterEveryDog_GivenOnce()
        {
            var st = new Dogs125State();
            IList<string> ids = Ids(Data());
            for (int i = 0; i < ids.Count - 1; i++) { Dogs125Rules.Pet(st, ids[i], ids); Assert.IsFalse(Dogs125Rules.StickerDue(st, ids), "early at " + i); }
            Dogs125Rules.Pet(st, ids[ids.Count - 1], ids);
            Assert.IsTrue(Dogs125Rules.StickerDue(st, ids));
            Assert.IsTrue(Dogs125Rules.TakeSticker(st, ids));
            Assert.IsFalse(Dogs125Rules.TakeSticker(st, ids), "twice");
            st.NewVisit();
            foreach (string id in ids) Dogs125Rules.Pet(st, id, ids);
            Assert.IsFalse(Dogs125Rules.StickerDue(st, ids), "a second visit pays nothing");
        }

        [Test]
        public void Sticker_NoDogs_IsNeverDue()
        {
            Assert.IsFalse(Dogs125Rules.StickerDue(new Dogs125State(), new List<string>()));
        }

        // ---------- the save

        static SaveBlob Fresh() { return SaveBlob.Defaults("2026-12-06"); }
        static SaveBlob Reload(SaveBlob s) { return SaveJson.Load(SaveJson.ToText(s), "2030-01-01").Blob; }

        [Test]
        public void Save_EmptyState_LeavesAnOldSaveUntouched()
        {
            SaveBlob s = Fresh();
            string before = SaveJson.ToText(s);
            Dogs125Save.Write(s, new Dogs125State());
            Assert.AreEqual(before, SaveJson.ToText(s));
            Assert.IsTrue(Dogs125Save.Read(s).IsEmpty);
        }

        [Test]
        public void Save_RoundTrips_PettedAndSticker()
        {
            SaveBlob s = Fresh();
            var st = new Dogs125State();
            st.Petted.Add("biscuit"); st.Petted.Add("pip"); st.StickerGiven = true;
            Dogs125Save.Write(s, st);
            Dogs125State back = Dogs125Save.Read(Reload(s));
            CollectionAssert.AreEquivalent(new[] { "biscuit", "pip" }, back.Petted);
            Assert.IsTrue(back.StickerGiven);
            Assert.AreEqual(0, back.ThisVisit.Count);
        }

        [Test]
        public void Save_GiveSticker_PaysCoinsOnce_ThroughTheStickerRewardCode()
        {
            SaveBlob s = Fresh();
            long c0 = s.Fans.Coins;
            var d = new Dogs125Data { coins = 5, gift = "" };
            Assert.AreEqual("", Dogs125Save.GiveSticker(s, d));
            Assert.AreEqual(c0 + 5, s.Fans.Coins);
        }

        // ---------- the looks

        [Test]
        public void Looks_TenOfThem_EightAdultsAndTwoPuppies_AllDifferent()
        {
            Assert.GreaterOrEqual(Dogs125Looks.All.Count, 10);
            CollectionAssert.AreEquivalent(Dogs125Looks.Ids, Dogs125Looks.All.Select(l => l.Id).ToList());
            foreach (string need in new[] { "golden", "terrier", "dachshund", "corgi", "poodle", "husky", "dalmatian", "mutt" }) Assert.IsNotNull(Dogs125Looks.Get(need), need);
            Assert.AreEqual(2, Dogs125Looks.All.Count(l => l.PupHead));
            Assert.AreEqual(Dogs125Looks.All.Count, Dogs125Looks.All.Select(l => (l.C1.ToString() + l.Pattern + l.Ear + l.Tail + l.H)).Distinct().Count());
        }

        [Test]
        public void Looks_NoneIsABicolorShepherd()
        {
            // Bellatrix: a black coat with tan paws. No look has a near-black base coat with a tan second colour.
            foreach (DogLook l in Dogs125Looks.All)
            {
                bool darkBase = l.C1.r + l.C1.g + l.C1.b < 0.9f;
                Assert.IsFalse(darkBase, l.Id + " has a dark base coat");
            }
        }

        [Test]
        public void Looks_BuildInsideTheMeshBudget()
        {
            var b = new Build12(7000, 36000);
            long verts = 0;
            foreach (DogLook l in Dogs125Looks.All)
            {
                Dog125Model m = Dogs125Mesh.Build(b, l);
                Assert.IsNotNull(m.Mesh, l.Id);
                Assert.Greater(m.Vertices, 800, l.Id);
                Assert.Less(m.Vertices, 12000, l.Id);
                Assert.AreEqual(m.Vertices, m.Mesh.vertexCount, l.Id);
                Assert.AreEqual(Dog125Model.BoneCount, m.Mesh.bindposes.Length, l.Id);
                verts += m.Vertices;
                Object.DestroyImmediate(m.Mesh);
            }
            Assert.Less(verts, 70000, "all ten looks together");
        }

        [Test]
        public void Looks_FeetOnTheGround_NoseForward()
        {
            var b = new Build12(7000, 36000);
            foreach (DogLook l in Dogs125Looks.All)
            {
                Dog125Model m = Dogs125Mesh.Build(b, l);
                Bounds bb = m.Mesh.bounds;
                Assert.That(bb.min.y, Is.InRange(-0.01f, 0.03f), l.Id + " feet");
                Assert.That(bb.max.z, Is.GreaterThan(m.Length * 0.5f), l.Id + " nose forward");
                Assert.That(bb.max.y, Is.InRange(l.H * 0.9f, l.H * 1.9f), l.Id + " height");
                Object.DestroyImmediate(m.Mesh);
            }
        }
    }
}
