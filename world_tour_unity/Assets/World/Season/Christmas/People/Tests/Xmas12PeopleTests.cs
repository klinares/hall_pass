using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using WorldTour.Core.Meta;
using WorldTour.World.Characters12;
using WorldTour.World.Wardrobe;
using WorldTour.World.XmasPeople;

namespace WorldTour.World.XmasPeople.Tests
{
    /// <summary>12X.1 polish (XMASPEOPLE): the winter wardrobe of the townspeople and the people prefab.</summary>
    public sealed class Xmas12PeopleTests
    {
        const string CharDir = "Assets/World/Art12/Characters/Prefabs", PeoplePrefab = "Assets/World/Season/Christmas/People/Xmas12People.prefab";
        static readonly string[] Who = { "Folk12_Mom", "Folk12_Dad", "Folk12_Grandma", "Folk12_Grandpa", "Folk12_Boy", "Folk12_Kid", "Crew12_Mint", "Crew12_Orange", "Crew12_Yellow" };

        static GameObject Load(string n) { return AssetDatabase.LoadAssetAtPath<GameObject>(CharDir + "/" + n + ".prefab"); }

        [Test]
        public void EveryTownPrefabHasASummerLookThatTheWardrobeDresses()
        {
            int summer = 0;
            foreach (string n in Who)
            {
                var g = Load(n);
                Assert.IsNotNull(g, n);
                var b = g.GetComponent<Char12Body>();
                AvatarLook src = b.look.ToAvatar();
                if (Xmas12Wardrobe.IsSummer(src)) summer++;
                WinterSpec w = Xmas12Wardrobe.Winter(src, (Body12)b.rest.body, n);
                Assert.IsFalse(Xmas12Wardrobe.IsSummer(w.Look), n + " is still in summer clothes: " + w.Look.Top + " " + w.Look.Bottom + " " + w.Look.Shoes);
                Assert.IsTrue(w.Muffs || (w.Look.Hat.Id != "hat:none" && w.Look.Hat.Id != null), n + " has neither a hat nor earmuffs");
                Assert.AreNotEqual(w.Scarf, 0 - 1, n);
                Assert.AreEqual(src.Hair.Id, w.Look.Hair.Id, n + " keeps their hair");
                Assert.AreEqual(src.Skin, w.Look.Skin, n + " keeps their skin");
            }
            Assert.Greater(summer, 0, "the check does catch summer clothes (the originals have shorts and short sleeves)");
        }

        [Test]
        public void TheWinterLooksAreLongSleevedLongLeggedAndBooted()
        {
            foreach (Body12 b in new[] { Body12.Woman, Body12.Man, Body12.ElderWoman, Body12.ElderMan, Body12.Boy, Body12.Kid, Body12.Girl })
            {
                WinterSpec w = Xmas12Wardrobe.Winter(AvatarLook.Default(), b, "nobody");
                Assert.AreEqual(AvatarParts.Sleeve.Long, AvatarParts.SleeveOf(AvatarCatalogue.Key(w.Look.Top.Id)), b + " sleeves");
                var bot = Items12.BottomOf(AvatarCatalogue.Key(w.Look.Bottom.Id));
                Assert.AreEqual(Items12.Leg.Full, bot.Length, b + " trousers");
                Assert.AreEqual(Items12.Skirt.None, bot.Skirt, b + " no skirt");
                Assert.AreEqual(Items12.ShoeKind.Boot, Items12.ShoeOf(AvatarCatalogue.Key(w.Look.Shoes.Id)).Kind, b + " boots");
                Assert.IsNotNull(AvatarCatalogue.ById(w.Look.Top.Id), "catalogue top " + w.Look.Top.Id);
                Assert.IsNotNull(AvatarCatalogue.ById(w.Look.Bottom.Id), "catalogue bottom " + w.Look.Bottom.Id);
                if (!w.Muffs) Assert.IsNotNull(AvatarCatalogue.ById(w.Look.Hat.Id), "catalogue hat " + w.Look.Hat.Id);
            }
        }

        [Test]
        public void SummerClothesAreRecognised()
        {
            var l = AvatarLook.Default();
            l.Top = new AvatarPick("top:tee", 3); l.Bottom = new AvatarPick("bottom:jeans", 2); l.Shoes = new AvatarPick("shoes:boots", 19);
            Assert.IsTrue(Xmas12Wardrobe.IsSummer(l), "short sleeves");
            l.Top = new AvatarPick("top:puffer", 3); l.Bottom = new AvatarPick("bottom:shorts", 2);
            Assert.IsTrue(Xmas12Wardrobe.IsSummer(l), "shorts");
            l.Bottom = new AvatarPick("bottom:skirt", 2);
            Assert.IsTrue(Xmas12Wardrobe.IsSummer(l), "a skirt");
            l.Bottom = new AvatarPick("bottom:jeans", 2); l.Shoes = new AvatarPick("shoes:sandals", 2);
            Assert.IsTrue(Xmas12Wardrobe.IsSummer(l), "sandals");
            l.Shoes = new AvatarPick("shoes:boots", 2);
            Assert.IsFalse(Xmas12Wardrobe.IsSummer(l), "a puffer, jeans and boots");
        }

        [Test]
        public void DressingTheTownBodiesLeavesNobodyInSummerClothes()
        {
            var made = new List<GameObject>();
            var root = new GameObject("Xmas12PeopleTest");
            try
            {
                var winter = root.AddComponent<Xmas12Winter>();
                int scarves = 0, muffs = 0;
                foreach (string n in Who)
                {
                    var inst = (GameObject)PrefabUtility.InstantiatePrefab(Load(n), root.transform);
                    made.Add(inst);
                    var body = inst.GetComponent<Char12Body>();
                    Assert.IsTrue(Xmas12Winter.IsTownsperson(body), n + " is a townsperson");
                    body.BuildNow();
                    winter.Dress(body);
                    Assert.IsTrue(body.IsBuilt, n + " built");
                    Assert.IsFalse(Xmas12Wardrobe.IsSummer(body.Applied), n + " applied look is winter");
                    var wear = inst.transform.Find("Xmas12Wear");
                    Assert.IsNotNull(wear, n + " wears a scarf");
                    var smr = wear.GetComponent<SkinnedMeshRenderer>();
                    Assert.IsNotNull(smr.sharedMesh);
                    StringAssert.StartsWith("Xmas12_Wear_", smr.sharedMesh.name);
                    Assert.Greater(smr.sharedMesh.vertexCount, 200, n + " scarf mesh");
                    Assert.AreEqual(smr.sharedMesh.vertexCount > 0 ? smr.sharedMesh.vertexCount : 1, smr.sharedMesh.vertexCount);
                    Assert.AreEqual(body.rest.bind.Length, smr.sharedMesh.bindposes.Length);
                    Assert.IsNotNull(smr.sharedMaterial);
                    scarves++;
                    if (smr.sharedMesh.name.Contains("ScarfMuffs")) muffs++;
                }
                Assert.AreEqual(Who.Length, scarves);
                Assert.Greater(muffs, 0, "some wear earmuffs");
                Assert.Less(muffs, Who.Length, "most wear a woolly hat");
                Assert.AreEqual(0, Xmas12Winter.SummerLeft(), "nobody left in summer clothes");
                Assert.LessOrEqual(Xmas12Wear.MeshCount, Who.Length);
            }
            finally
            {
                Object.DestroyImmediate(root);
                Xmas12Wear.Release();
            }
        }

        [Test]
        public void ThePlayerAndTheDogAreNotDressedByThisLayer()
        {
            var star = Load("Star12");
            if (star == null) Assert.Ignore("no Star12 prefab");
            Assert.IsFalse(Xmas12Winter.IsTownsperson(star.GetComponent<Char12Body>()), "the Star is her own wardrobe's");
            var riff = AssetDatabase.LoadAssetAtPath<GameObject>(CharDir + "/Riff12.prefab");
            if (riff != null) Assert.IsFalse(Xmas12Winter.IsTownsperson(riff.GetComponent<Char12Body>()), "Bellatrix is a dog");
        }

        [Test]
        public void ThePeoplePrefabExistsAndHasWhatItNeeds()
        {
            var p = AssetDatabase.LoadAssetAtPath<GameObject>(PeoplePrefab);
            Assert.IsNotNull(p, "run Xmas12PeopleBuilder.BuildAll");
            Assert.IsNotNull(p.GetComponent<Xmas12Winter>(), "the winter-clothes component");
            Assert.IsNotNull(p.GetComponent<Xmas12ParkFolk>(), "the skater and sledder spawner");
            var singers = p.GetComponentsInChildren<Xmas12Caroler>(true);
            Assert.GreaterOrEqual(singers.Length, 4); Assert.LessOrEqual(singers.Length, 5);
            foreach (var s in singers)
            {
                Assert.IsNotNull(s.GetComponentInChildren<Char12Body>(true), "a townsperson body");
                Assert.IsNotNull(s.transform.Find("Songbook"), "a songbook");
                Assert.AreNotEqual(Vector3.zero, s.gripL); Assert.AreNotEqual(Vector3.zero, s.gripR);
            }
        }

        [Test]
        public void OnlyTheSeasonOverlayLoadsThePeoplePrefab()
        {
            // nothing of the normal game depends on the prefab (the season off must not load it): no scene except the overlay, and no other prefab, may reference it
            var deps = new List<string>();
            foreach (string guid in AssetDatabase.FindAssets("t:Scene t:Prefab", new[] { "Assets" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (path.StartsWith("Assets/World/Season/Christmas/People/")) continue;
                foreach (string d in AssetDatabase.GetDependencies(path, false)) if (d == PeoplePrefab) deps.Add(path);
            }
            foreach (string path in deps) StringAssert.StartsWith("Assets/World/Season/Christmas/", path, "only the season's own scene may use the people prefab: " + path);
            foreach (string path in deps) Assert.AreNotEqual("Assets/World/Scenes/Hub12.unity", path);
        }
    }
}
