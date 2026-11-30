using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using WorldTour.Core.Meta;
using WorldTour.Core.Progress;
using WorldTour.Game.Save;
using WorldTour.World.Wardrobe;

namespace WorldTour.World.Tests
{
    /// <summary>
    /// Phase 12 (advisor 2026-11-29 20:15): a NEW save starts in the new default look (long straight very dark brown hair, navy sweatshirt, light blue denim
    /// shorts, lilac sparkly clogs, a lilac waist bag across the body, Bellatrix in a purple buckle collar) and owns those items. An OLD save keeps exactly
    /// what it had: its look, what it owns, and its stored text.
    /// </summary>
    public class NewSaveLookTests
    {
        const string Day = "2026-11-29";

        static string OldSaveText()
        {
            string p = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Tests", "Web", "fixtures", "old_save_v1.json"));
            Assert.IsTrue(File.Exists(p), p);
            return File.ReadAllText(p);
        }

        static void AssertNewLook(SaveBlob s)
        {
            AvatarLook l = AvatarRules.Look(s);
            Assert.AreEqual("top:sweatshirt", l.Top.Id); Assert.AreEqual(AvatarCatalogue.Navy, l.Top.Color);
            Assert.AreEqual("bottom:denimshorts", l.Bottom.Id); Assert.AreEqual("sky", AvatarCatalogue.PaletteNames[l.Bottom.Color]);
            Assert.AreEqual("shoes:clogs", l.Shoes.Id); Assert.AreEqual("lilac", AvatarCatalogue.PaletteNames[l.Shoes.Color]);
            Assert.AreEqual("hair:straight", l.Hair.Id); Assert.AreEqual("espresso", AvatarCatalogue.PaletteNames[l.HairColor]); Assert.AreEqual(l.HairColor, l.Hair.Color);   // phase 12.1: its own palette entry
            Assert.AreEqual("bag:waistbag", l.Bag.Id); Assert.AreEqual("lilac", AvatarCatalogue.PaletteNames[l.Bag.Color]);
            Assert.AreEqual("dog:buckle", l.Dog.Id); Assert.AreEqual("purple", AvatarCatalogue.PaletteNames[l.Dog.Color]);
            Assert.AreEqual("hat:none", l.Hat.Id); Assert.AreEqual("glasses:none", l.Glasses.Id);
            Assert.AreEqual(AvatarLook.Default().Face.Id, l.Face.Id, "she picks her face herself");
            Assert.AreEqual(AvatarLook.Default().Skin, l.Skin, "and her skin tone");
            foreach (string id in AvatarCatalogue.NewSaveOwned) Assert.IsTrue(AvatarRules.Owns(s, id), id + " is hers from the start");
            Assert.IsTrue(l.Same(AvatarRules.Clean(s, AvatarLook.NewSave())), "the look is complete and owned");
        }

        [Test]
        public void TheNewItems_AreInTheCatalogue_WithAPrice_SoOldSavesDoNotGetThemFree()
        {
            CollectionAssert.AreEquivalent(new[] { "top:sweatshirt", "bottom:denimshorts", "shoes:clogs", "hair:straight", "bag:waistbag", "dog:buckle" }, AvatarCatalogue.NewSaveOwned);
            foreach (string id in AvatarCatalogue.NewSaveOwned)
            {
                AvatarItem it = AvatarCatalogue.ById(id);
                Assert.IsNotNull(it, id);
                Assert.Greater(it.Price, 0, id);
                Assert.IsFalse(it.StartsOwned, id);
                Assert.IsFalse(AvatarRules.Owns(SaveBlob.Defaults(Day), id), id + ": a bare save (store.js defaults) does not own it");
            }
            Assert.IsNull(AvatarCatalogue.ById("socks:crew"), "there is no socks slot: the white crew socks are not an item");
            // the starters each slot falls back to are unchanged
            Assert.AreEqual("top:tee", AvatarCatalogue.Starter(AvatarCatalogue.Top).Id);
            Assert.AreEqual("shoes:boots", AvatarCatalogue.Starter(AvatarCatalogue.Shoes).Id);
            Assert.AreEqual("dog:none", AvatarCatalogue.Starter(AvatarCatalogue.Dog).Id);
            // a rack opened on the worn item steps on as before (the boutique tests: tops go on to the tank, shoes reach the sandals in three)
            var tops = AvatarCatalogue.InSlot(AvatarCatalogue.Top).Select(i => i.Id).ToList();
            Assert.AreEqual("top:tank", tops[tops.IndexOf("top:sweatshirt") + 1]);
            var shoes = AvatarCatalogue.InSlot(AvatarCatalogue.Shoes).Select(i => i.Id).ToList();
            Assert.AreEqual(3, shoes.IndexOf("shoes:sandals") - shoes.IndexOf("shoes:clogs"));
        }

        [Test]
        public void ANewSave_StartsInTheNewLook_AndOwnsItsItems()
        {
            var b = new MemoryBackend();
            SaveStore st = SaveStore.Open(Day, b);
            AssertNewLook(st.Blob);
            // it survives the save text and a reload
            string text = SaveJson.ToText(st.Blob);
            b.Write(SaveBlob.Key, text);
            SaveStore again = SaveStore.Open(Day, b);
            AssertNewLook(again.Blob);
            Assert.AreEqual(text, SaveJson.ToText(again.Blob), "a reload changes nothing");
        }

        [Test]
        public void AResetSave_AndAnUnreadableOne_StartInTheNewLookToo()
        {
            var b = new MemoryBackend();
            b.Write(SaveBlob.Key, OldSaveText());
            SaveStore st = SaveStore.Open(Day, b);
            st.ResetKeepingBackup(Day);
            AssertNewLook(st.Blob);

            var u = new MemoryBackend();
            u.Write(SaveBlob.Key, "{not json");
            AssertNewLook(SaveStore.Open(Day, u).Blob);
        }

        [Test]
        public void AnOldSave_KeepsExactlyWhatItHad()
        {
            // the real v1/v2 save from before the avatar editor: no avatar key, so it wears the look worked out from its old backstage items
            string old = OldSaveText();
            SaveBlob before = SaveJson.Load(old, Day).Blob;
            AvatarLook expected = AvatarRules.Look(before);
            var b = new MemoryBackend();
            b.Write(SaveBlob.Key, old);
            SaveStore st = SaveStore.Open(Day, b);
            Assert.IsTrue(st.Blob.Avatar.IsEmpty, "nothing is added to an old save's avatar data");
            Assert.IsTrue(AvatarRules.Look(st.Blob).Same(expected), "the same look: " + AvatarRules.Look(st.Blob));
            Assert.AreEqual("top:zipjacket", AvatarRules.Look(st.Blob).Top.Id, "the look it always had");
            foreach (string id in AvatarCatalogue.NewSaveOwned) Assert.IsFalse(AvatarRules.Owns(st.Blob, id), id + " is not given to an old save");

            // a save that chose its own look in the editor keeps every pick
            SaveBlob chose = SaveBlob.Defaults(Day);
            AvatarRules.Grant(chose, "top:hoodie"); AvatarRules.Grant(chose, "dog:collar");
            AvatarLook mine = AvatarLook.Default();
            mine.Top = new AvatarPick("top:hoodie", 7, 2); mine.Hair = new AvatarPick("hair:pigtails", 4); mine.HairColor = 4; mine.Dog = new AvatarPick("dog:collar", 9); mine.Skin = 5;
            AvatarRules.Wear(chose, mine);
            CoinRules.GrantFromFans(chose);   // what any load does once; so the text below is exactly what is stored
            string text = SaveJson.ToText(chose);
            var cb = new MemoryBackend();
            cb.Write(SaveBlob.Key, text);
            SaveStore cs = SaveStore.Open(Day, cb);
            Assert.IsTrue(AvatarRules.Look(cs.Blob).Same(AvatarRules.Clean(chose, mine)), AvatarRules.Look(cs.Blob).ToString());
            Assert.AreEqual(text, SaveJson.ToText(cs.Blob), "its text is unchanged");
            Assert.IsFalse(AvatarRules.Owns(cs.Blob, "top:sweatshirt"));
        }

        [Test]
        public void StartNewSave_NeverTouchesASaveThatHasAvatarData()
        {
            SaveBlob s = SaveBlob.Defaults(Day);
            AvatarRules.Grant(s, "top:hoodie");
            AvatarRules.StartNewSave(s);
            CollectionAssert.AreEqual(new[] { "top:hoodie" }, s.Avatar.Owned);
            Assert.IsNull(s.Avatar.Look);
        }

        [Test]
        public void TheNewItems_DrawInTheCurrentArt_OnHerAndOnBellatrix()
        {
            var star = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/World/Prefabs/Star.prefab"));
            var dog = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/World/Prefabs/Riff.prefab"));
            try
            {
                StarWardrobe w = StarWardrobe.On(star);
                AvatarLook l = AvatarLook.NewSave();
                w.Apply(l);
                foreach (string slot in new[] { AvatarCatalogue.Top, AvatarCatalogue.Bottom, AvatarCatalogue.Shoes, AvatarCatalogue.Hair, AvatarCatalogue.Bag })
                {
                    Assert.Greater(AvatarSweepCheck.Renderers(w, slot).Count, 0, slot + " draws parts");
                    CollectionAssert.IsEmpty(AvatarSweepCheck.Check(w, slot, l), slot);
                }
                DogWardrobe d = DogWardrobe.On(dog);
                d.Apply(l.Dog);
                Transform on = dog.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Wear_buckle");
                Assert.IsNotNull(on, "the buckle collar is built");
                Assert.IsTrue(on.gameObject.activeSelf);
                Assert.AreEqual(DogWardrobe.NeckAnchor, on.parent.name, "it is on her neck");
                Assert.GreaterOrEqual(on.GetComponentsInChildren<MeshRenderer>(true).Length, 6, "a band, a buckle and a tag");
            }
            finally
            {
                Object.DestroyImmediate(star);
                Object.DestroyImmediate(dog);
            }
        }
    }
}
