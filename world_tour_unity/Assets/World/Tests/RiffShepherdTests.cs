using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using WorldTour.Core.Meta;
using WorldTour.Core.Progress;
using WorldTour.World.Wardrobe;

namespace WorldTour.World.Tests
{
    /// <summary>
    /// Phase 11A builder RIFF: riff the black shepherd (RiffArtBuilder) on the real Riff prefab: his look (coat, eyes on the head bone, tall ears, the rim), every one of
    /// his ten looks sitting where it belongs on the new head and neck (and never over his eyes, except the shades, which cover them), and old saves keeping his looks.
    /// </summary>
    public class RiffShepherdTests
    {
        const string RiffPath = "Assets/World/Prefabs/Riff.prefab";
        const string Day = "2026-11-28";
        static readonly string[] Looks = { "dog:bowtie", "dog:bandana", "dog:beanie", "dog:shades", "dog:scarf", "dog:partyhat", "dog:flowers", "dog:phones", "dog:collar", "dog:crown" };
        static readonly HashSet<string> AtNeck = new HashSet<string> { "dog:bandana", "dog:collar", "dog:bowtie", "dog:scarf", "dog:flowers" };
        readonly List<GameObject> _made = new List<GameObject>();

        [TearDown]
        public void TearDown() { foreach (var g in _made) if (g != null) Object.DestroyImmediate(g); _made.Clear(); }

        GameObject Riff()
        {
            var g = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(RiffPath));
            _made.Add(g);
            return g;
        }

        static Transform Named(GameObject root, string n) { return root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == n); }

        /// <summary>World positions of the mesh's vertices painted with one palette cell, skinned by hand at the current pose.</summary>
        static List<Vector3> Painted(GameObject riff, int cell, out List<int> bones)
        {
            var smr = riff.GetComponentInChildren<SkinnedMeshRenderer>(true);
            Mesh m = smr.sharedMesh;
            var uv = new List<Vector2>(); m.GetUVs(0, uv);
            Vector3[] v = m.vertices; BoneWeight[] w = m.boneWeights; Matrix4x4[] bp = m.bindposes; Transform[] b = smr.bones;
            var outp = new List<Vector3>(); bones = new List<int>();
            for (int i = 0; i < v.Length; i++)
            {
                if (Mathf.FloorToInt(uv[i].x * 8f) != cell) continue;
                BoneWeight x = w[i];
                Vector3 p = Vector3.zero;
                if (x.weight0 > 0f) p += (b[x.boneIndex0].localToWorldMatrix * bp[x.boneIndex0]).MultiplyPoint3x4(v[i]) * x.weight0;
                if (x.weight1 > 0f) p += (b[x.boneIndex1].localToWorldMatrix * bp[x.boneIndex1]).MultiplyPoint3x4(v[i]) * x.weight1;
                if (x.weight2 > 0f) p += (b[x.boneIndex2].localToWorldMatrix * bp[x.boneIndex2]).MultiplyPoint3x4(v[i]) * x.weight2;
                if (x.weight3 > 0f) p += (b[x.boneIndex3].localToWorldMatrix * bp[x.boneIndex3]).MultiplyPoint3x4(v[i]) * x.weight3;
                outp.Add(p);
                bones.Add(x.weight0 >= 0.999f ? x.boneIndex0 : -1);
            }
            return outp;
        }

        /// <summary>The two eye centres (iris cell 5), split by which side of riff they are on.</summary>
        static Vector3[] Eyes(GameObject riff)
        {
            List<int> bones;
            var pts = Painted(riff, 5, out bones);
            Vector3 right = riff.transform.right;
            Vector3 mid = pts.Aggregate(Vector3.zero, (a, p) => a + p) / Mathf.Max(1, pts.Count);
            var l = pts.Where(p => Vector3.Dot(p - mid, right) < 0f).ToList();
            var r = pts.Where(p => Vector3.Dot(p - mid, right) >= 0f).ToList();
            return new[] { l.Aggregate(Vector3.zero, (a, p) => a + p) / Mathf.Max(1, l.Count), r.Aggregate(Vector3.zero, (a, p) => a + p) / Mathf.Max(1, r.Count) };
        }

        [Test]
        public void Prefab_IsTheBlackShepherd_WithEyesOnTheHeadBone_TallEars_AndTheRim()
        {
            GameObject riff = Riff();
            var smr = riff.GetComponentInChildren<SkinnedMeshRenderer>(true);
            Assert.AreEqual("RiffShepherd", smr.sharedMesh.name, "the reshaped mesh");
            Assert.AreEqual(2, smr.sharedMaterials.Length, "his coat and the rim");
            Assert.AreEqual("WorldTour/RiffRim", smr.sharedMaterials[1].shader.name);
            var an = riff.GetComponentInChildren<Animator>(true);
            Assert.AreEqual(0.24f, an.transform.localScale.x, 0.001f, "bigger than the old dog (0.2)");
            Assert.AreEqual(1.2f, DogWardrobe.On(riff).Fit, 0.01f, "his looks grow with him");

            // the coat is near black, the muzzle and chest a lighter charcoal, the nose darkest
            var pal = (Texture2D)smr.sharedMaterials[0].GetTexture("_BaseMap");
            Assert.IsNotNull(pal);
            string pp = AssetDatabase.GetAssetPath(pal);
            var raw = new Texture2D(2, 2); raw.LoadImage(System.IO.File.ReadAllBytes(pp));
            Color coat = raw.GetPixel(0, 0), charcoal = raw.GetPixel(1, 0), nose = raw.GetPixel(3, 0), iris = raw.GetPixel(5, 0), light = raw.GetPixel(7, 0);
            Object.DestroyImmediate(raw);
            Assert.Less(coat.grayscale, 0.15f, "a black coat");
            Assert.Greater(charcoal.grayscale, coat.grayscale + 0.1f, "charcoal on the muzzle and chest so the shape reads");
            Assert.Less(nose.grayscale, coat.grayscale, "the nose is the darkest");
            Assert.Greater(iris.r, iris.b + 0.25f, "amber eyes");
            Assert.Greater(light.grayscale, 0.95f, "a white catch-light");
            var glow = (Texture2D)smr.sharedMaterials[1].GetTexture("_GlowMap");
            Assert.IsNotNull(glow, "the rim material carries his glow strip");
            var g = new Texture2D(2, 2); g.LoadImage(System.IO.File.ReadAllBytes(AssetDatabase.GetAssetPath(glow)));
            Assert.Greater(g.GetPixel(0, 0).grayscale, 0f, "a faint glow keeps the coat from going fully black");
            Assert.Greater(g.GetPixel(7, 0).grayscale, 0.7f, "the catch-light always shows");
            Object.DestroyImmediate(g);

            // the eyes: two of them, every vertex on the head bone alone, in front of the head anchor and above the muzzle
            List<int> bones;
            var irisPts = Painted(riff, 5, out bones);
            Assert.Greater(irisPts.Count, 50, "the eyes have geometry");
            int head = System.Array.FindIndex(smr.bones, b => b.name == "Bone.003");
            Assert.IsTrue(bones.All(b => b == head), "the eyes ride the head bone alone");
            Vector3[] eyes = Eyes(riff);
            Transform ha = WardrobeAnchors.Ensure(riff, DogWardrobe.HeadAnchor);
            float apart = Vector3.Distance(eyes[0], eyes[1]);
            Assert.That(apart, Is.InRange(0.1f, 0.25f), "two eyes, a head's width apart: " + apart);
            foreach (Vector3 e in eyes)
            {
                Vector3 l = ha.InverseTransformPoint(e);
                Assert.That(l.z, Is.InRange(0.0f, 0.12f), "the eye is on the front of the skull: " + l);
                Assert.That(l.y, Is.InRange(0.04f, 0.16f), "above the muzzle: " + l);
            }
            // the catch-lights and pupils exist too
            Assert.Greater(Painted(riff, 7, out bones).Count, 10, "catch-lights");
            Assert.Greater(Painted(riff, 6, out bones).Count, 10, "pupils");
            // the ears: the inner ears stand well above the skull top
            var inner = Painted(riff, 2, out bones);
            Assert.Greater(inner.Count, 0, "inner ears");
            float earTop = inner.Max(p => ha.InverseTransformPoint(p).y);
            Assert.Greater(earTop, 0.22f, "tall upright ears: " + earTop);
        }

        [Test]
        public void Eyes_MoveWithTheHead()
        {
            GameObject riff = Riff();
            var smr = riff.GetComponentInChildren<SkinnedMeshRenderer>(true);
            Transform head = smr.bones.First(b => b.name == "Bone.003");
            Vector3[] before = Eyes(riff);
            Vector3 pivot = head.position;
            head.RotateAround(pivot, riff.transform.right, 25f);
            Vector3[] after = Eyes(riff);
            for (int i = 0; i < 2; i++)
            {
                Vector3 want = Quaternion.AngleAxis(25f, riff.transform.right) * (before[i] - pivot) + pivot;
                Assert.Less(Vector3.Distance(after[i], want), 0.005f, "eye " + i + " turns with the head");
                Assert.Greater(Vector3.Distance(after[i], before[i]), 0.02f, "and it did move");
            }
        }

        [Test]
        public void EveryLook_SitsOnTheNewHeadOrNeck_AndOnlyTheShadesCoverTheEyes()
        {
            GameObject riff = Riff();
            DogWardrobe d = DogWardrobe.On(riff);
            Vector3[] eyes = Eyes(riff);
            Transform ha = WardrobeAnchors.Ensure(riff, DogWardrobe.HeadAnchor), na = WardrobeAnchors.Ensure(riff, DogWardrobe.NeckAnchor);
            foreach (string id in Looks)
            {
                d.Apply(id);
                Transform on = Named(riff, "Wear_" + id.Substring(4));
                Assert.IsNotNull(on, id);
                Assert.IsTrue(on.gameObject.activeSelf, id);
                bool neck = AtNeck.Contains(id);
                Assert.AreSame(neck ? na : ha, on.parent, id + " hangs on the " + (neck ? "neck" : "head"));
                Assert.AreEqual(d.Fit, on.localScale.x, 0.001f, id + " grows with him");
                var rs = on.GetComponentsInChildren<Renderer>(true);
                Assert.Greater(rs.Length, 0, id + " has parts");
                foreach (Renderer r in rs)
                {
                    Assert.IsNotNull(r.sharedMaterial, id + ": " + r.name + " has a material");
                    Assert.AreNotEqual("Hidden/InternalErrorShader", r.sharedMaterial.shader.name, id);
                }
                Bounds b = rs[0].bounds; foreach (Renderer r in rs) b.Encapsulate(r.bounds);
                Assert.That(b.size.magnitude, Is.InRange(0.05f, 0.7f), id + " is small: " + b.size);
                Transform anchor = neck ? na : ha;
                Assert.Less(Vector3.Distance(b.center, anchor.position), 0.3f, id + " is close to his " + (neck ? "neck" : "head") + ": " + (b.center - anchor.position));
                if (!neck) Assert.Greater(b.max.y, ha.position.y + 0.02f, id + " is up on the head");
                if (neck) Assert.Less(b.center.y, ha.position.y, id + " is below the head");

                // the eyes stay clear: no part's bounds holds an eye centre, except the shades, whose lenses sit right in front of them
                if (id == "dog:shades")
                {
                    var lenses = rs.Where(r => r.name == "Lens").ToArray();
                    Assert.AreEqual(2, lenses.Length);
                    foreach (Vector3 e in eyes)
                    {
                        Renderer near = lenses.OrderBy(r => Vector3.Distance(r.bounds.center, e)).First();
                        Assert.Less(Vector3.Distance(near.bounds.center, e), 0.06f, "a lens over each eye: " + (near.bounds.center - e));
                    }
                }
                else
                    foreach (Renderer r in rs)
                    {
                        // in the part's own frame, against its mesh's box (a world box of a tilted part is too loose)
                        Mesh pm = r.GetComponent<MeshFilter>().sharedMesh;
                        foreach (Vector3 e in eyes) Assert.IsFalse(pm.bounds.Contains(r.transform.InverseTransformPoint(e)), id + ": " + r.name + " covers an eye");
                    }
            }
            d.Apply("dog:none");
            Assert.AreEqual(0, riff.GetComponentsInChildren<Transform>(true).Count(t => t.name.StartsWith("Wear_") && t.gameObject.activeSelf), "just riff");
        }

        [Test]
        public void OldBackstageSave_KeepsRiffsLooks_AndHeWearsTheOneHeHad()
        {
            // a v2 save from the 2D backstage: two of riff's looks bought, the beanie on
            const string old = "{\"v\":2,\"created\":\"2026-11-01\",\"fans\":{\"balance\":40000,\"lifetime\":90000}," +
                "\"inventory\":{\"owned\":[\"theme:tour-pink\",\"guitar:classic\",\"dog:none\",\"dog:beanie\",\"dog:collar\",\"dog:shades\"]," +
                "\"equipped\":{\"theme\":\"tour-pink\",\"guitar\":\"classic\",\"dog\":\"beanie\"}}}";
            SaveBlob b = SaveJson.Load(old, Day).Blob;
            AvatarLook l = AvatarRules.Look(b);
            Assert.AreEqual("dog:beanie", l.Dog.Id, "he still has the beanie on");
            foreach (string id in new[] { "dog:beanie", "dog:collar", "dog:shades" }) Assert.IsTrue(AvatarRules.Owns(b, id), id + " is still hers");
            GameObject riff = Riff();
            DogWardrobe d = DogWardrobe.On(riff);
            d.Apply(l.Dog);
            Assert.AreEqual("dog:beanie", d.Shown);
            Transform on = Named(riff, "Wear_beanie");
            Assert.IsNotNull(on); Assert.IsTrue(on.gameObject.activeSelf);
            // and the save text is untouched by loading it
            StringAssert.Contains("\"dog\":\"beanie\"", SaveJson.ToText(b));
        }

        [Test]
        public void NewSave_WithEachLook_RoundTrips_AndShowsOnRiff()
        {
            GameObject riff = Riff();
            DogWardrobe d = DogWardrobe.On(riff);
            foreach (string id in Looks)
            {
                SaveBlob s = SaveBlob.Defaults(Day);
                s.Avatar.Owned.Add(id);
                AvatarLook look = AvatarLook.Default();
                look.Dog = new AvatarPick(id, AvatarCatalogue.Navy);
                AvatarRules.Wear(s, look);
                SaveBlob back = SaveJson.Load(SaveJson.ToText(s), Day).Blob;
                AvatarPick p = AvatarRules.Look(back).Dog;
                Assert.AreEqual(id, p.Id, id + " survives a save and load");
                d.Apply(p);
                Assert.AreEqual(id, d.Shown);
                Assert.AreEqual(1, riff.GetComponentsInChildren<Transform>(true).Count(t => t.name.StartsWith("Wear_") && t.gameObject.activeSelf), id + " alone is on");
            }
        }

        [Test]
        public void Follower_CarriesTheTailLow_FromTheTailsFirstBone()
        {
            GameObject riff = Riff();
            var f = riff.GetComponent<DogFollower>();
            Assert.Greater(f.tailDroop, 10f, "the tail hangs low");
            Assert.AreEqual(0.072f, f.sitDrop, 0.001f, "the sit drop grew with him");
            var smr = riff.GetComponentInChildren<SkinnedMeshRenderer>(true);
            Transform last = smr.bones.First(b => b.name == "Bone.007");
            Assert.AreEqual("Bone.004", DogFollower.TailRoot(last).name, "the droop turns the whole tail from its first bone");
        }
    }
}
