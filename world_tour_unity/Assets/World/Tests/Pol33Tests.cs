using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using WorldTour.Core.Meta;
using WorldTour.World.Wardrobe;

namespace WorldTour.World.Tests
{
    /// <summary>POL33: the wardrobe's material caches stay under their caps without taking anything she wears.</summary>
    public class Pol33Tests
    {
        const string StarPath = "Assets/World/Prefabs/Star.prefab";
        GameObject _star;

        [TearDown] public void TearDown() { if (_star != null) Object.DestroyImmediate(_star); AvatarCtx.Trim = true; }

        static AvatarLook Random(System.Random r)
        {
            AvatarLook l = AvatarLook.Default();
            foreach (string slot in AvatarCatalogue.Slots)
            {
                List<AvatarItem> items = AvatarCatalogue.InSlot(slot);
                AvatarItem it = items[r.Next(items.Count)];
                l.Set(slot, new AvatarPick(it.Id, AvatarCatalogue.TakesColor(slot) ? r.Next(AvatarCatalogue.PaletteHex.Count) : 0,
                    AvatarCatalogue.TakesPattern(slot) ? r.Next(AvatarCatalogue.PatternNames.Count) : 0));
            }
            l.Skin = r.Next(AvatarCatalogue.SkinHex.Count); l.HairColor = r.Next(AvatarCatalogue.PaletteHex.Count); l.Hair.Color = l.HairColor;
            return l;
        }

        static int Bare(GameObject root)
        {
            int n = 0;
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true)) foreach (Material m in r.sharedMaterials) if (m == null) n++;
            return n;
        }

        [Test] public void Caches_StayUnderTheirCaps_AndNothingWornIsDestroyed()
        {
            _star = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(StarPath));
            StarWardrobe w = StarWardrobe.On(_star);
            var rnd = new System.Random(33);
            int bare = Bare(_star), dropped = AvatarCtx.Dropped;
            for (int i = 0; i < 300; i++)
            {
                w.Apply(Random(rnd));
                Assert.LessOrEqual(AvatarCtx.MatCount, AvatarCtx.MatsCap, "materials cached at look " + i);
                Assert.LessOrEqual(AvatarCtx.FabricCount, AvatarCtx.FabricsCap, "fabrics cached at look " + i);
                Assert.LessOrEqual(Bare(_star), bare, "a worn material was destroyed at look " + i);
            }
            Assert.Greater(AvatarCtx.Dropped, dropped);
        }
    }
}
