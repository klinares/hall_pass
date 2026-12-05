using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using WorldTour.Core.Meta;
using WorldTour.World.Characters12.EditorTools;
using WorldTour.World.Wardrobe;

namespace WorldTour.World.Characters12.Tests
{
    /// <summary>
    /// Phase 12.1 r5 (CHAR12e; TESTER 12.1 P2-7: there were no edit-mode tests for the new characters). The catalogue on the new bodies, garbage per apply, one apply a
    /// frame, the crowd queue and shared meshes, the Star's and Bellatrix's accepted proportions, and the motion and cloth checks of the 12.1 tester's P1 list
    /// (planted feet, the run on the floor, Bellatrix's paws, no knee through a skirt, no bottoms through the raincoat), measured by Char12Measure.
    /// </summary>
    public class Char12Tests
    {
        static readonly string[] Slots = { AvatarCatalogue.Top, AvatarCatalogue.Bottom, AvatarCatalogue.Shoes, AvatarCatalogue.Hair, AvatarCatalogue.Hat,
                                           AvatarCatalogue.Glasses, AvatarCatalogue.Bag, AvatarCatalogue.Guitar, AvatarCatalogue.Face, AvatarCatalogue.Extra };
        readonly List<UnityEngine.Object> _made = new List<UnityEngine.Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (var o in _made)
            {
                if (o == null) continue;
                var go = o as GameObject;
                if (go != null && go.GetComponent<Char12Body>() != null) go.GetComponent<Char12Body>().TestDrop();
                UnityEngine.Object.DestroyImmediate(o);
            }
            _made.Clear();
            Char12Body.TestDefer = false;
            Char12Queue.TestNextFrame();
        }

        GameObject Spawn(string prefab, AvatarLook look = null)
        {
            GameObject g = Char12Measure.Spawn(prefab, look);
            Assert.IsNotNull(g, prefab);
            _made.Add(g);
            return g;
        }

        static Rest12 Human { get { return AssetDatabase.LoadAssetAtPath<Rest12>(Char12Builder.HumanRestPath); } }
        static Rest12 Dog { get { return AssetDatabase.LoadAssetAtPath<Rest12>(Char12Builder.RiffRestPath); } }

        static AvatarLook With(string slot, string id)
        {
            AvatarLook l = AvatarLook.NewSave();
            if (slot == AvatarCatalogue.Face) l.Set(slot, new AvatarPick(id, 0, 0));
            else l.Set(slot, new AvatarPick(id, 4, AvatarCatalogue.TakesPattern(slot) ? 2 : 0));
            return l;
        }

        // ---------------------------------------------------------------- the catalogue

        [Test]
        public void EveryCatalogueId_BuildsANonEmptyMesh_BoundToTheRig_WithTheChar12Material()
        {
            Rest12 human = Human, dog = Dog;
            Assert.IsNotNull(human); Assert.IsNotNull(dog);
            var mat = AssetDatabase.LoadAssetAtPath<Material>(Char12Builder.MatPath);
            Assert.IsNotNull(mat, "Char12.mat");
            Assert.IsNotNull(mat.shader);
            Assert.AreEqual("WorldTour/Char12", mat.shader.name);
            Assert.IsTrue(mat.shader.isSupported, "the Char12 shader compiles here");
            foreach (string p in new[] { "Star12", "Riff12", "Crew12_Mint", "Folk12_Kid" })
            {
                var pf = AssetDatabase.LoadAssetAtPath<GameObject>(Char12Builder.PrefabDir + "/" + p + ".prefab");
                Assert.IsNotNull(pf, p);
                Assert.AreSame(mat, pf.GetComponent<Char12Body>().material, p + " draws with Char12.mat");
            }
            var b = new Build12();
            var m = new Mesh(); _made.Add(m);
            var hr = new Human12.Rig(human);
            Matrix4x4[] bind = null;
            int bones = human.names.Length + 2, n = 0;
            foreach (string slot in Slots)
                foreach (AvatarItem it in AvatarCatalogue.InSlot(slot))
                {
                    Human12.Build(b, hr, With(slot, it.Id), slot == AvatarCatalogue.Guitar);
                    b.ToMesh(m, Char12Body.HumanBindOf(human, ref bind));
                    Check(m, bones, it.Id);
                    n++;
                }
            var dr = new Dog12.Rig(dog);
            var dogIds = new List<string>();
            foreach (AvatarItem it in AvatarCatalogue.InSlot(AvatarCatalogue.Dog)) dogIds.Add(it.Id);
            if (!dogIds.Contains("dog:buckle")) dogIds.Add("dog:buckle");
            foreach (string id in dogIds)
            {
                Dog12.Build(b, dr, new AvatarPick(id, 16));
                b.ToMesh(m, dog.bind);
                Check(m, dog.names.Length, id);
                n++;
            }
            Assert.Greater(n, 100, "every id of every slot");
        }

        static void Check(Mesh m, int bones, string id)
        {
            Assert.Greater(m.vertexCount, 1000, id + ": vertices");
            Assert.AreEqual(1, m.subMeshCount, id + ": one submesh (one draw call)");
            Assert.Greater(m.GetIndexCount(0), 1000u, id + ": triangles");
            Assert.AreEqual(bones, m.bindposes.Length, id + ": a bind pose per bone");
            Vector3 size = m.bounds.size;
            Assert.IsTrue(size.y > 0.2f && size.y < 4f && !float.IsNaN(size.x), id + ": bounds " + size);
            var per = m.GetBonesPerVertex(); var w = m.GetAllBoneWeights();
            foreach (BoneWeight1 bw in w) Assert.IsTrue(bw.boneIndex >= 0 && bw.boneIndex < bones, id + ": bone index " + bw.boneIndex);
            Assert.AreEqual(m.vertexCount, per.Length, id);
        }

        // ---------------------------------------------------------------- garbage, one apply a frame, the queue

        [Test]
        public void EveryApply_MakesUnderOneMegabyteOfGarbage()
        {
            GameObject g = Spawn("Star12", AvatarLook.NewSave());
            var body = g.GetComponent<Char12Body>();
            body.Apply(AvatarLook.NewSave());   // warm: buffers made, mesh made
            long worst = 0; string worstId = "";
            var all = new List<long>();
            foreach (string slot in Slots)
                foreach (AvatarItem it in AvatarCatalogue.InSlot(slot))
                {
                    body.Apply(With(slot, it.Id));
                    all.Add(body.LastGarbage);
                    if (body.LastGarbage > worst) { worst = body.LastGarbage; worstId = it.Id; }
                }
            all.Sort();
            Debug.Log("WT_C12E_TEST garbage applies=" + all.Count + " medianKB=" + all[all.Count / 2] / 1024 + " maxKB=" + worst / 1024 + " (" + worstId + ")");
            Assert.Less(worst, 1024L * 1024L, "the worst apply (" + worstId + ")");
        }

        [Test]
        public void ManyAppliesInOneFrame_BuildOnce_WithTheLastLook()
        {
            Char12Body.TestDefer = true;
            GameObject g = Spawn("Star12");
            var body = g.GetComponent<Char12Body>();
            Char12Queue.TestNextFrame();
            body.TestLateUpdate();
            int a0 = body.Applies;
            AvatarLook last = null;
            for (int i = 0; i < 5; i++) { last = With(AvatarCatalogue.Top, i % 2 == 0 ? "top:hoodie" : "top:tee"); last.Top.Color = i; body.Apply(last); }
            Assert.AreEqual(a0, body.Applies, "Apply only queues");
            Char12Queue.TestNextFrame();
            body.TestLateUpdate();
            Assert.AreEqual(a0 + 1, body.Applies, "five looks in a frame build once");
            Assert.IsTrue(body.Applied.Same(last), "the last look wins");
            body.TestLateUpdate();
            Assert.AreEqual(a0 + 1, body.Applies, "nothing more to build");
        }

        [Test]
        public void QueuedBodies_BuildOneAFrame_AndCountWaiting()
        {
            Char12Body.TestDefer = true;
            int w0 = Char12Queue.Waiting, b0 = Char12Queue.Built;
            var bodies = new List<Char12Body>();
            for (int i = 0; i < 3; i++)
            {
                GameObject g = Spawn("Folk12_Mom");
                var cb = g.GetComponent<Char12Body>();
                Assert.IsTrue(cb.queued, "townspeople are saved queued");
                AvatarLook l = AvatarLook.NewSave(); l.Top.Color = 3 + i;   // three different looks: no sharing
                cb.Apply(l);
                bodies.Add(cb);
            }
            Assert.AreEqual(w0 + 3, Char12Queue.Waiting);
            for (int frame = 1; frame <= 3; frame++)
            {
                Char12Queue.TestNextFrame();
                foreach (var cb in bodies) cb.TestLateUpdate();
                Assert.AreEqual(w0 + 3 - frame, Char12Queue.Waiting, "frame " + frame + ": one queued build");
                Assert.AreEqual(b0 + frame, Char12Queue.Built);
            }
            // an unqueued body (the Star) uses up its frame: a queued body waits
            GameObject star = Spawn("Star12");
            var sb = star.GetComponent<Char12Body>();
            Assert.IsFalse(sb.queued);
            AvatarLook again = AvatarLook.NewSave(); again.Top.Color = 9; bodies[0].Apply(again); sb.Apply(AvatarLook.NewSave());
            Char12Queue.TestNextFrame();
            sb.TestLateUpdate(); bodies[0].TestLateUpdate();
            Assert.IsTrue(sb.IsBuilt); Assert.IsFalse(bodies[0].IsBuilt, "waits for the next frame");
            Char12Queue.TestNextFrame();
            bodies[0].TestLateUpdate();
            Assert.IsTrue(bodies[0].IsBuilt);
        }

        [Test]
        public void BodiesWithTheSameLook_ShareOneMesh_AndTheLastUserFreesIt()
        {
            Char12Body.TestDefer = true;
            int s0 = Char12Queue.SharedMeshes, r0 = Char12Queue.Reused, b0 = Char12Queue.Built;
            AvatarLook l = AvatarLook.NewSave(); l.Top.Color = 11; l.Bottom.Color = 5;
            var bodies = new List<Char12Body>();
            for (int i = 0; i < 3; i++)
            {
                GameObject g = Spawn("Folk12_Dad");
                var cb = g.GetComponent<Char12Body>();
                Assert.IsTrue(cb.shareMesh);
                cb.Apply(l);
                bodies.Add(cb);
                Char12Queue.TestNextFrame();
                cb.TestLateUpdate();
            }
            Assert.AreEqual(b0 + 1, Char12Queue.Built, "one build");
            Assert.AreEqual(r0 + 2, Char12Queue.Reused, "two reuses");
            Assert.AreEqual(s0 + 1, Char12Queue.SharedMeshes);
            Assert.AreSame(bodies[0].Mesh, bodies[2].Mesh);
            Assert.IsTrue(bodies[1].SharesMesh);
            foreach (var cb in bodies) { _made.Remove(cb.gameObject); cb.TestDrop(); UnityEngine.Object.DestroyImmediate(cb.gameObject); }
            Assert.AreEqual(s0, Char12Queue.SharedMeshes, "the last user frees it");
        }

        // ---------------------------------------------------------------- proportions (the advisor's accepted list, 12.1 r3)

        [Test]
        public void TheStar_KeepsHerAcceptedProportions_AndClogsAreAboutASixthOfAMetreAndAHalf()
        {
            GameObject g = Spawn("Star12", AvatarLook.NewSave());
            Char12Measure.Props p = Char12Measure.Proportions(g);
            Debug.Log("WT_C12E_TEST star H=" + p.Crown + " heads=" + p.Heads + " hipJ=" + p.HipJ + " wrist=" + p.Wrist + " fingertips=" + p.Fingertips + " midThigh=" + p.MidThigh + " clog=" + p.Clog);
            Assert.AreEqual(1.5f, p.Crown, 0.06f, "height 1.50 m");
            Assert.AreEqual(5.5f, p.Heads, 0.45f, "about 5.5 heads");
            Assert.AreEqual(0.49f, p.HipJ, 0.03f, "legs about half her height");
            Assert.AreEqual(p.HipJ, p.Wrist, 0.03f, "wrist at the hip joint");
            Assert.AreEqual(p.MidThigh, p.Fingertips, 0.04f, "fingertips at mid-thigh");
            Assert.AreEqual(0.15f, p.Clog, 0.012f, "clogs about 0.15 of her height (TESTER 12.1 P2-1: 0.169)");
            Assert.AreEqual(0f, p.SoleMin, 0.01f, "standing on the floor");
        }

        [Test]
        public void Bellatrix_ChestToRump_IsAbout1Point1TimesTheWithers()
        {
            GameObject g = Spawn("Riff12");
            Vector2 d = Char12Measure.DogBody(g);
            Debug.Log("WT_C12E_TEST bellatrix withers=" + d.x + " chestToRump=" + d.y);
            Assert.AreEqual(0.61f, d.x, 0.04f, "withers about 0.61 m");
            Assert.AreEqual(1.1f, d.y / d.x, 0.08f, "chest to rump about 1.1 x the withers");
        }

        // ---------------------------------------------------------------- motion (TESTER 12.1 P1-3, P1-4, P1-5)

        [Test]
        public void TheStar_Walking_KeepsHerFeetPlanted()
        {
            GameObject g = Spawn("Star12", AvatarLook.NewSave());
            Char12Measure.Gait w = Char12Measure.Move(g, 2f, 4f);
            Debug.Log("WT_C12E_TEST walk toeP10=" + w.ToeP10L + "/" + w.ToeP10R + " soleMin=" + w.SoleMin);
            Assert.Less(Mathf.Max(w.ToeP10L, w.ToeP10R), 0.1f, "planted toe at 2 m/s (r4: 0.34-0.40 m/s)");
            Assert.Greater(w.SoleMin, -0.03f, "no deep dip under the floor");
        }

        [Test]
        public void TheStar_Running_TouchesTheFloor()
        {
            GameObject g = Spawn("Star12", AvatarLook.NewSave());
            Char12Measure.Gait r = Char12Measure.Move(g, 5f, 4f);
            Debug.Log("WT_C12E_TEST run toeP10=" + r.ToeP10L + "/" + r.ToeP10R + " soleMin=" + r.SoleMin);
            Assert.Less(r.SoleMin, 0.025f, "the lowest sole reaches the floor (r4: never below +8.6 cm)");
            Assert.Greater(r.SoleMin, -0.03f, "and does not sink through it");
        }

        [Test]
        public void Bellatrix_Trotting_KeepsHerPawsPlanted([Values(2f, 3.5f, 5.6f)] float v)
        {
            GameObject g = Spawn("Riff12");
            Char12Measure.DogRun r = Char12Measure.Trot(g, v, 3f);
            Debug.Log("WT_C12E_TEST dog v=" + v + " pawP20=" + string.Join("/", Array.ConvertAll(r.P20, x => x.ToString("0.000"))) + " minY=" + r.MinY);
            Assert.Less(r.P20Max, 0.15f, "planted paws at " + v + " m/s (r4: 0.62 / 1.85 / 3.68 m/s)");
            Assert.Greater(r.MinY, -0.035f);
        }

        [Test]
        public void Bellatrix_ForcedSit_StaysOnTheFloor()
        {
            GameObject g = Spawn("Riff12");
            string below;
            float minY = Char12Measure.Sit(g, out below);
            Debug.Log("WT_C12E_TEST sit minY=" + minY + " below=" + below);
            Assert.Greater(minY, -0.03f, "the hind paws and tail (r4: 8.9 cm under the floor): " + below);
        }

        // ---------------------------------------------------------------- cloth (TESTER 12.1 P1-1, P1-2)

        [Test]
        public void NoKneeComesThroughASkirt_MidStride([Values("bottom:skirt", "bottom:pleated", "bottom:sparkleskirt")] string id)
        {
            AvatarLook l = AvatarLook.NewSave(); l.Bottom = new AvatarPick(id, 13, 0);
            GameObject g = Spawn("Star12", l);
            var body = g.GetComponent<Char12Body>();
            Color skin = AvatarColors.Skin(l.Skin), cloth = AvatarColors.Palette(13);
            int worst = 0; float at = 0f;
            for (int k = 0; k < 16; k++)
            {
                g.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                Char12Measure.PoseMove(g, 2f, k / 16f);
                int u;
                int n = Char12Measure.Through(body, skin, cloth, cloth, 9f, false, out u);
                if (n > worst) { worst = n; at = k / 16f; }
            }
            Debug.Log("WT_C12E_TEST cloth " + id + " legThroughPx=" + worst + " at " + at);
            // r5 (CHAR12e): a knee through the front of the cloth measured 900-1300 pixels of 3 mm here before the cloth helpers. What is left (16-159 px over
            // skirt, pleated and sparkleskirt) is a sliver of upper thigh under the front hem where it swings up over the stepping knee: 200 px (18 cm2) is the line
            Assert.LessOrEqual(worst, 200, id + ": bare leg drawn in front of the skirt's near half, with cloth below it (3 mm pixels), at walk phase " + at);
        }

        [Test]
        public void TheRaincoat_HidesTheBottomsUnderIt()
        {
            AvatarLook l = AvatarLook.NewSave(); l.Top = new AvatarPick("top:raincoat", 7, 0);
            GameObject g = Spawn("Star12", l);
            var body = g.GetComponent<Char12Body>();
            Prop12 p = Prop12.Of(Body12.Girl);
            float hem = Mathf.Lerp(p.SeatY, p.KneeY, 0.9f) * Prop12.RootScale + 0.01f;
            Color skin = AvatarColors.Skin(l.Skin), coat = AvatarColors.Palette(7), shorts = AvatarColors.Palette(l.Bottom.Color);
            int worst = 0;
            for (int k = 0; k <= 16; k++)
            {
                g.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                Char12Measure.PoseMove(g, k == 16 ? 0f : 2f, k == 16 ? 0.3f : k / 16f);
                int f, s;
                Char12Measure.Through(body, skin, coat, shorts, hem, false, out f);
                Char12Measure.Through(body, skin, coat, shorts, hem, true, out s);
                worst = Mathf.Max(worst, Mathf.Max(f, s));
            }
            Debug.Log("WT_C12E_TEST raincoat shortsAboveHemPx=" + worst);
            Assert.LessOrEqual(worst, 6, "the denim shorts showing above the coat's hem (3 mm pixels, front and side, walking and standing)");
        }

        // ---------------------------------------------------------------- the new-save hair and patterns

        [Test]
        public void NewSaveHair_IsEspresso_AndBrownIsBrownAgain()
        {
            var b = new Build12();
            var hr = new Human12.Rig(Human);
            AvatarLook l = AvatarLook.NewSave();
            Assert.AreEqual(AvatarCatalogue.Espresso, l.HairColor);
            // hair vertices are shaded per strand (Hair12.Paint), so count the vertices near each colour
            int Near(Color want) { int n = 0; foreach (Color32 c in b.C) { Color k = c; if (Mathf.Abs(k.r - want.r) < 0.06f && Mathf.Abs(k.g - want.g) < 0.06f && Mathf.Abs(k.b - want.b) < 0.06f) n++; } return n; }
            Color esp = AvatarColors.Palette(AvatarCatalogue.Espresso), brown = AvatarParts.HairTone(AvatarColors.Palette(AvatarCatalogue.Brown));
            Human12.Build(b, hr, l);
            int espN = Near(esp);
            Assert.Greater(espN, 1000, "the default hair is #2b1d17");
            l.HairColor = AvatarCatalogue.Brown; l.Hair.Color = AvatarCatalogue.Brown;
            Human12.Build(b, hr, l);
            Assert.Less(Near(esp), espN / 10, "brown (19) is not drawn as espresso any more");
            Assert.Greater(Near(brown), 1000, "brown hair is the brown hair tone");
        }

        [Test]
        public void EveryTopAndBottom_TakesEveryPattern([Values(1, 2, 3, 4)] int pattern)
        {
            var b = new Build12();
            var hr = new Human12.Rig(Human);
            foreach (string slot in new[] { AvatarCatalogue.Top, AvatarCatalogue.Bottom })
                foreach (AvatarItem it in AvatarCatalogue.InSlot(slot))
                {
                    if (!AvatarCatalogue.ItemTakesPattern(it.Id)) continue;   // 12X.2: the Christmas sweaters are their own pattern
                    AvatarLook l = AvatarLook.NewSave();
                    l.Set(slot, new AvatarPick(it.Id, 4, pattern));
                    Human12.Build(b, hr, l);
                    bool has = false;
                    foreach (Vector4 u in b.U1) if (Mathf.Abs(u.w - pattern) < 0.01f) { has = true; break; }
                    Assert.IsTrue(has, it.Id + " shows pattern " + pattern + " (TESTER 12.1 P2-3)");
                }
        }
    }
}
