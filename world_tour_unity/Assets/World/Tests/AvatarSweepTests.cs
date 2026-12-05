using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using WorldTour.Core.Meta;
using WorldTour.World.Wardrobe;

namespace WorldTour.World.Tests
{
    /// <summary>
    /// Phase 11A (catalogue sweep): every item of every slot the Star wears, one after another on the real Star prefab, in two colors and (tops and bottoms) a pattern, resolves to
    /// parts with a mesh, a renderer and a working (non-error, non-pink) material, sits on the part of her it belongs to, leaves nothing of the previous item behind,
    /// wears the hair color on every style, and every hair style sits under every hat without poking through or vanishing (<see cref="AvatarSweepCheck"/>, the checks the
    /// browser suite world_sweep.mjs runs in the WebGL build).
    /// </summary>
    public class AvatarSweepTests
    {
        const string StarPath = "Assets/World/Prefabs/Star.prefab";
        GameObject _star;

        [SetUp]
        public void SetUp() { _star = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(StarPath)); }

        [TearDown]
        public void TearDown() { if (_star != null) Object.DestroyImmediate(_star); }

        static IEnumerable<string> SweepSlots() { return AvatarSweepCheck.Slots; }

        static int[][] Variants(string slot)
        {
            if (slot == AvatarCatalogue.Face) return new[] { new[] { 0, 0 } };
            if (AvatarCatalogue.TakesPattern(slot)) return new[] { new[] { 4, 0 }, new[] { 13, 0 }, new[] { 13, 2 } };
            return new[] { new[] { 4, 0 }, new[] { AvatarCatalogue.Black, 0 } };
        }

        [TestCaseSource(nameof(SweepSlots))]
        public void EveryItem_OfTheSlot_IsDrawnWhole_OnHerAndAlone(string slot)
        {
            StarWardrobe w = StarWardrobe.On(_star);
            w.Apply(AvatarLook.Default());
            w.ShowGuitar(slot == AvatarCatalogue.Guitar);
            var bad = new List<string>();
            int items = 0;
            foreach (AvatarItem it in AvatarCatalogue.InSlot(slot, false))
                foreach (int[] v in Variants(slot))
                {
                    AvatarLook l = AvatarLook.Default();
                    l.Set(slot, new AvatarPick(it.Id, v[0], v[1]));
                    if (slot == AvatarCatalogue.Hair) l.HairColor = v[0];
                    w.Apply(l);
                    items++;
                    List<string> f = AvatarSweepCheck.Check(w, slot, l);
                    if (f.Count > 0) bad.Add(it.Id + " c" + v[0] + " p" + v[1] + ": " + AvatarSweepCheck.Join(f));
                }
            Assert.That(items, Is.GreaterThan(0));
            Assert.IsEmpty(bad, string.Join("\n", bad));
        }

        [Test]
        public void EveryHairStyle_UnderEveryHat_NeitherPokesThroughNorVanishes()
        {
            StarWardrobe w = StarWardrobe.On(_star);
            var bad = new List<string>();
            foreach (AvatarItem hair in AvatarCatalogue.InSlot(AvatarCatalogue.Hair, false))
            {
                AvatarLook bare = AvatarLook.Default();
                bare.Hair = new AvatarPick(hair.Id, AvatarCatalogue.Chestnut, 0);
                w.Apply(bare);
                int n = AvatarSweepCheck.Renderers(w, AvatarCatalogue.Hair).Count;
                foreach (AvatarItem hat in AvatarCatalogue.InSlot(AvatarCatalogue.Hat, false))
                {
                    AvatarLook l = bare.Clone();
                    l.Hat = new AvatarPick(hat.Id, AvatarCatalogue.Navy, 0);
                    w.Apply(l);
                    var f = AvatarSweepCheck.Check(w, AvatarCatalogue.Hair, l);
                    f.AddRange(AvatarSweepCheck.Check(w, AvatarCatalogue.Hat, l, false));
                    f.AddRange(AvatarSweepCheck.HairUnderHat(w, l, n));
                    if (f.Count > 0) bad.Add(hair.Id + " + " + hat.Id + ": " + AvatarSweepCheck.Join(f));
                }
            }
            Assert.IsEmpty(bad, string.Join("\n", bad));
        }

        [Test]
        public void TheStarsOwnBody_AndHerFace_HaveWorkingMaterials()
        {
            StarWardrobe w = StarWardrobe.On(_star);
            w.Apply(AvatarLook.Default());
            foreach (Renderer r in _star.GetComponentsInChildren<Renderer>(true))
            {
                if (!r.gameObject.activeInHierarchy) continue;
                foreach (Material m in r.sharedMaterials)
                {
                    Assert.IsNotNull(m, r.name + " has an empty material slot");
                    Assert.IsNotNull(m.shader, r.name);
                    Assert.IsFalse(m.shader.name.Contains("InternalErrorShader"), r.name + " draws pink");
                }
            }
        }

        [Test]
        public void TheCrewPrefabs_KeepTheirSmileDecal()
        {
            // the hub's townspeople and the 11B keepers are crew models re-dressed in crowd colors: the FaceDecal must keep its decal material (not the top's palette)
            foreach (string p in new[] { "Assets/World/Prefabs/Crew_Mint.prefab", "Assets/World/Prefabs/Crew_Orange.prefab", "Assets/World/Prefabs/Crew_Yellow.prefab",
                                         "Assets/World/Gameplay/Resources/SubjectFronts/SubjectFront_science.prefab", "Assets/World/Gameplay/Resources/SubjectFronts/SubjectFront_social_studies.prefab" })
            {
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(p);
                if (go == null) continue;
                foreach (SkinnedMeshRenderer r in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                    if (r.name == "FaceDecal")
                        Assert.That(r.sharedMaterial != null && r.sharedMaterial.name.StartsWith("face_"), p + ": the face decal wears " + (r.sharedMaterial != null ? r.sharedMaterial.name : "nothing"));
            }
        }
    }
}
