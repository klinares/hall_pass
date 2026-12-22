using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace WorldTour.World.Steam15.Tests
{
    /// <summary>
    /// ARTC (ARTDIR1 items 8, 9, 5): the pure parts in edit mode. The pack-material skin (roles, swatches, tiers, the run-time material), the meshes' UVs, the noticeboard's header plank and day-pass tag
    /// geometry, the card-clear box tests, and the done mark's scale (POLISH1 left its statement inside a comment). Nothing here needs a scene.
    /// </summary>
    public class Steam15ArtTests
    {
        [TearDown] public void Reset() { Steam15Skin.Enabled = true; Steam15Skin.Clear(); Steam15GearMeshes.Clear(); Steam15CardClear.Restore(); }

        // ------------------------------------------------------------------ item 8: the skin

        [Test]
        public void RoleOf_KnowsTheKitsBrassIronWoodCopperSteel_AndNothingElse()
        {
            Assert.AreEqual(Steam15Skin.Role.Brass, Steam15Skin.RoleOf(Steam15ActKit.Brass));
            Assert.AreEqual(Steam15Skin.Role.Iron, Steam15Skin.RoleOf(Steam15ActKit.Iron));
            Assert.AreEqual(Steam15Skin.Role.DarkWood, Steam15Skin.RoleOf(Steam15ActKit.DarkWood));
            Assert.AreEqual(Steam15Skin.Role.Copper, Steam15Skin.RoleOf(Steam15ActKit.Copper));
            Assert.AreEqual(Steam15Skin.Role.Steel, Steam15Skin.RoleOf(Steam15ActKit.Steel));
            foreach (Color c in new[] { Steam15ActKit.Green, Steam15ActKit.Red, Steam15ActKit.Wine, Steam15ActKit.Cream, Steam15ActKit.Gold, Steam15ActKit.White, Steam15ActKit.Sky, Steam15ActKit.Blue, Steam15ActKit.Smoke })
                Assert.AreEqual(Steam15Skin.Role.None, Steam15Skin.RoleOf(c), c.ToString());
        }

        [Test]
        public void EveryRole_HasAPackMaterialAndASwatchInsideTheAtlas()
        {
            foreach (Steam15Skin.Role r in new[] { Steam15Skin.Role.Brass, Steam15Skin.Role.Iron, Steam15Skin.Role.DarkWood, Steam15Skin.Role.Copper, Steam15Skin.Role.Steel })
            {
                Assert.IsNotEmpty(Steam15Skin.PackName(r), r.ToString());
                Rect s = Steam15Skin.Swatch(r);
                Assert.Greater(s.width, 0.02f, r.ToString()); Assert.Greater(s.height, 0.02f, r.ToString());
                Assert.GreaterOrEqual(s.xMin, 0f); Assert.GreaterOrEqual(s.yMin, 0f); Assert.LessOrEqual(s.xMax, 1f); Assert.LessOrEqual(s.yMax, 1f);
            }
            Assert.IsEmpty(Steam15Skin.PackName(Steam15Skin.Role.None));
        }

        [Test]
        public void Tiers_LiteTakesOnlyBrassIronWoodOnPartsOfAThirdOfAMetre_FullTakesEveryRole_OffNone()
        {
            Assert.IsTrue(Steam15Skin.Takes(Steam15Skin.Tier.Full, Steam15Skin.Role.Steel, 0.01f));
            Assert.IsFalse(Steam15Skin.Takes(Steam15Skin.Tier.Full, Steam15Skin.Role.None, 5f));
            Assert.IsFalse(Steam15Skin.Takes(Steam15Skin.Tier.Off, Steam15Skin.Role.Brass, 5f));
            Assert.IsTrue(Steam15Skin.Takes(Steam15Skin.Tier.Lite, Steam15Skin.Role.Brass, 0.30f));
            Assert.IsFalse(Steam15Skin.Takes(Steam15Skin.Tier.Lite, Steam15Skin.Role.Brass, 0.29f));
            Assert.IsFalse(Steam15Skin.Takes(Steam15Skin.Tier.Lite, Steam15Skin.Role.Copper, 2f));
            Assert.IsFalse(Steam15Skin.Takes(Steam15Skin.Tier.Lite, Steam15Skin.Role.Steel, 2f));
            Assert.IsTrue(Steam15Skin.Takes(Steam15Skin.Tier.Lite, Steam15Skin.Role.DarkWood, 1f));
        }

        [Test]
        public void SwitchOff_KeepsEveryPartFlat()
        {
            Steam15Skin.Enabled = false;
            Assert.AreEqual(Steam15Skin.Tier.Off, Steam15Skin.CurrentTier);
            Assert.IsNull(Steam15Skin.Pick(Steam15ActKit.Brass, 2f));
        }

        [Test]
        public void ARoleMaterialIsACopyOfTheLoadedPackMaterial_WithTheSwatchAsItsScaleAndOffset()
        {
            Shader sh = Shader.Find("Universal Render Pipeline/Lit");
            if (sh == null) Assert.Ignore("URP Lit is not available in this run");
            Steam15Skin.Clear();
            var tex = new Texture2D(4, 4); var pack = new Material(sh) { name = "Bench" }; pack.SetTexture("_BaseMap", tex);
            try
            {
                Material m = Steam15Skin.For(Steam15Skin.Role.DarkWood);
                Assert.IsNotNull(m); Assert.AreNotSame(pack, m);
                Rect sw = Steam15Skin.Swatch(Steam15Skin.Role.DarkWood);
                Assert.AreEqual(sw.width, m.GetTextureScale("_BaseMap").x, 1e-5f); Assert.AreEqual(sw.y, m.GetTextureOffset("_BaseMap").y, 1e-5f);
                Assert.IsNotNull(m.GetTexture("_BaseMap"), "it keeps the pack's atlas texture (the copy shares it: nothing new is loaded)");
                Assert.AreSame(m, Steam15Skin.For(Steam15Skin.Role.DarkWood), "cached");
                Steam15Skin.Clear(); Assert.AreEqual(0, Steam15Skin.Count);
            }
            finally { Object.DestroyImmediate(pack); Object.DestroyImmediate(tex); Steam15Skin.Clear(); }
        }

        [Test]
        public void TheKitsMeshesHaveOneUvPerVertex_InsideTheUnitSquare()
        {
            foreach (Mesh m in new[] { Steam15GearMeshes.Cube(), Steam15GearMeshes.Cylinder(), Steam15GearMeshes.Gear(12, 0.09f, 0.14f), Steam15GearMeshes.Gear(20, 0.09f, 0.14f), Steam15ActKit.Number(12) })
            {
                var uv = new List<Vector2>(); m.GetUVs(0, uv);
                Assert.AreEqual(m.vertexCount, uv.Count, m.name);
                foreach (Vector2 p in uv) { Assert.GreaterOrEqual(p.x, -0.001f, m.name); Assert.LessOrEqual(p.x, 1.001f, m.name); Assert.GreaterOrEqual(p.y, -0.001f, m.name); Assert.LessOrEqual(p.y, 1.001f, m.name); }
            }
        }

        [Test]
        public void ACubeFaceFillsTheWholeSquare_EachFaceUsesTheCornersOnce()
        {
            var uv = new List<Vector2>(); Steam15GearMeshes.Cube().GetUVs(0, uv);
            Assert.AreEqual(24, uv.Count);
            for (int f = 0; f < 6; f++)
            {
                var set = new HashSet<Vector2>(); for (int i = 0; i < 4; i++) set.Add(new Vector2(Mathf.Round(uv[f * 4 + i].x), Mathf.Round(uv[f * 4 + i].y)));
                Assert.AreEqual(4, set.Count, "face " + f);
            }
        }

        [Test]
        public void TheDoneMark_IsASmallTickNotAMetreCube()
        {
            var board = new GameObject("Noticeboard").transform;
            try
            {
                Steam15GearMeshes.BoardMark(board, 0, true, null);
                Transform mk = board.Find("DoneMark0"); Assert.IsNotNull(mk);
                Assert.AreEqual(0.2f, mk.localScale.x, 1e-5f); Assert.AreEqual(0.02f, mk.localScale.z, 1e-5f);
                UnityEngine.TestTools.LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("Destroy may not be called from edit mode"));
                Steam15GearMeshes.BoardMark(board, 0, false, null);
            }
            finally { Object.DestroyImmediate(board.gameObject); }
        }

        // ------------------------------------------------------------------ item 9: the noticeboard

        [Test]
        public void TheHeaderPlank_SitsOnTheBoardsTop_IsAsWideAsTheBoard_AndLeavesTheRowsAlone()
        {
            const float boardTop = 1.55f + 1.1f * 0.5f, boardWidth = 2.0f, row1Top = 1.85f + 0.03f;
            Vector3 c = Steam15Town.HeaderCentre, s = Steam15Town.HeaderSize;
            Assert.AreEqual(boardTop, c.y - s.y * 0.5f, 0.001f, "its lower edge is the board's top edge");
            Assert.LessOrEqual(s.x, boardWidth + 0.001f);
            Assert.Greater(c.y - s.y * 0.5f, row1Top, "above the first row");
            Assert.Less(c.z - s.z * 0.5f, -0.04f, "the face is in front of the board (the text can sit on it)");
        }

        [Test]
        public void TheDayPassTag_HangsBelowTheThirdRow_InsideTheBoardsWidth()
        {
            float row3LineBottom = 1.85f - 2 * 0.3f - 0.03f, r = 0.46f * 0.5f * Steam15Town.PassTagScale;   // the rim is the larger disc
            Vector3 at = Steam15Town.PassTagAt;
            Assert.Less(at.y + r * 1.02f, row3LineBottom, "its top edge is under the third row's line");
            Assert.LessOrEqual(at.x + r, 1.0f, "inside the board's width");
            Assert.Greater(at.y - r, 0.8f, "it does not hang down into her view of the legs");
        }

        // ------------------------------------------------------------------ item 5: the card clear

        static Bounds Box(Vector3 c, Vector3 size) { return new Bounds(c, size); }

        [Test]
        public void OnlyPropsAreCandidates_NotGroundSlabsOrWholeStreets()
        {
            Assert.IsTrue(Steam15CardClear.IsProp(Box(new Vector3(0, 2, 0), new Vector3(0.6f, 4f, 0.6f))), "a pillar");
            Assert.IsTrue(Steam15CardClear.IsProp(Box(new Vector3(0, 0.6f, 0), new Vector3(2f, 1.2f, 1f))), "a cart");
            Assert.IsFalse(Steam15CardClear.IsProp(Box(new Vector3(0, 0.05f, 0), new Vector3(6f, 0.1f, 6f))), "cobbles");
            Assert.IsFalse(Steam15CardClear.IsProp(Box(new Vector3(0, 2, 0), new Vector3(30f, 4f, 0.5f))), "a wall run");
        }

        [Test]
        public void ABoxBetweenTheLensAndTheTarget_Blocks_OneBehindOrHoldingTheTarget_DoesNot()
        {
            Vector3 lens = new Vector3(0, 1.6f, -6f), target = new Vector3(0, 1f, 0f);
            Assert.IsTrue(Steam15CardClear.Blocks(Box(new Vector3(0, 1f, -3f), new Vector3(1f, 2f, 1f)), lens, target), "in front");
            Assert.IsFalse(Steam15CardClear.Blocks(Box(new Vector3(0, 1f, 3f), new Vector3(1f, 2f, 1f)), lens, target), "behind her");
            Assert.IsFalse(Steam15CardClear.Blocks(Box(new Vector3(4f, 1f, -3f), new Vector3(1f, 2f, 1f)), lens, target), "to the side");
            Assert.IsFalse(Steam15CardClear.Blocks(Box(new Vector3(0, 1f, 0f), new Vector3(1.5f, 2f, 1.5f)), lens, target), "the thing talked to");
            Assert.IsTrue(Steam15CardClear.Blocks(Box(new Vector3(0, 1f, -6f), new Vector3(1f, 4f, 1f)), lens, target), "the lens is inside it");
            Assert.IsFalse(Steam15CardClear.Blocks(Box(new Vector3(0, 1f, -0.1f), new Vector3(0.5f, 2f, 0.1f)), lens, new Vector3(0, 1f, 0f)), "touching the target is not in the way");
        }

        [Test]
        public void InTheWay_SeesAPillarBesideTheLine_WhenItIsWithinAHandOfHerShoulder()
        {
            Vector3 lens = new Vector3(0, 1.6f, -6f), foot = Vector3.zero;
            Assert.IsTrue(Steam15CardClear.InTheWay(Box(new Vector3(0.25f, 2f, -3f), new Vector3(0.3f, 4f, 0.3f)), lens, foot), "a pillar just off the line still covers a shoulder");
            Assert.IsFalse(Steam15CardClear.InTheWay(Box(new Vector3(2f, 2f, -3f), new Vector3(0.3f, 4f, 0.3f)), lens, foot), "two metres off the line is clear");
        }

        [Test]
        public void OnlyStreetGearsAreNearClipped_NotWallGearsOrOtherProps()
        {
            var floor = new Bounds(new Vector3(0, 0.1f, 0), new Vector3(3f, 0.2f, 3f));
            Assert.IsTrue(Steam15CardClear.IsFloorGear("Gear_02_LOD0", "Gear_02", floor));
            Assert.IsTrue(Steam15CardClear.IsFloorGear("mesh", "Gear_06 (1)", floor), "the parent's name counts");
            Assert.IsFalse(Steam15CardClear.IsFloorGear("Gear_02_LOD0", "Gear_02", new Bounds(new Vector3(0, 5f, 0), new Vector3(2f, 2f, 0.3f))), "a gear on a wall");
            Assert.IsFalse(Steam15CardClear.IsFloorGear("Bench_01", "Props", floor), "not a gear");
        }

        [Test]
        public void NearHide_GoesInsideTwoAndAHalfMetres_AndStaysGoneUntilTheLensIsAWayBack()
        {
            var b = new Bounds(Vector3.zero, new Vector3(2f, 0.2f, 2f));
            Assert.IsTrue(Steam15CardClear.NearHide(b, new Vector3(0f, 1.5f, 0f), false), "1.4 m above it");
            Assert.IsFalse(Steam15CardClear.NearHide(b, new Vector3(0f, 4f, 0f), false), "3.9 m away");
            Assert.IsFalse(Steam15CardClear.NearHide(b, new Vector3(0f, 2.7f, 0f), false), "2.6 m: not yet");
            Assert.IsTrue(Steam15CardClear.NearHide(b, new Vector3(0f, 2.7f, 0f), true), "2.6 m but already gone: stays gone");
            Assert.IsFalse(Steam15CardClear.NearHide(b, new Vector3(0f, 3.5f, 0f), true), "3.4 m: back");
        }

        [Test]
        public void BeginWithNoCamera_IsSafe_AndTickGivesItBackWhenTheGameIsFree()
        {
            Steam15CardClear.Begin(null, Vector3.zero, Vector3.zero);
            Assert.IsTrue(Steam15CardClear.Active);
            Steam15CardClear.Tick(false); Assert.IsTrue(Steam15CardClear.Active, "a card is still up");
            Steam15CardClear.Tick(true); Assert.IsFalse(Steam15CardClear.Active);
        }

        [Test]
        public void ARealRendererBetweenTheLensAndHerIsHiddenWhileTheCardIsUp_AndGivenBack()
        {
            var camGo = new GameObject("ArtCCam"); var cam = camGo.AddComponent<Camera>(); camGo.transform.position = new Vector3(0, 1.6f, -6f);
            var pillar = GameObject.CreatePrimitive(PrimitiveType.Cube); pillar.transform.position = new Vector3(0, 1f, -3f); pillar.transform.localScale = new Vector3(0.6f, 2f, 0.6f);
            var far = GameObject.CreatePrimitive(PrimitiveType.Cube); far.transform.position = new Vector3(5f, 1f, 3f); far.transform.localScale = new Vector3(0.6f, 2f, 0.6f);
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube); ground.transform.position = new Vector3(0, -0.05f, -3f); ground.transform.localScale = new Vector3(20f, 0.1f, 20f);
            try
            {
                Steam15CardClear.Begin(cam, Vector3.zero, new Vector3(0.5f, 0f, 0f));
                Assert.IsFalse(pillar.GetComponent<MeshRenderer>().enabled, "the pillar in the way is hidden");
                Assert.IsTrue(far.GetComponent<MeshRenderer>().enabled, "a prop off to the side stays");
                Assert.IsTrue(ground.GetComponent<MeshRenderer>().enabled, "the ground stays");
                Assert.GreaterOrEqual(Steam15CardClear.HiddenCount, 1);
                Steam15CardClear.Tick(true);
                Assert.IsTrue(pillar.GetComponent<MeshRenderer>().enabled, "given back");
            }
            finally { Steam15CardClear.Restore(); Object.DestroyImmediate(camGo); Object.DestroyImmediate(pillar); Object.DestroyImmediate(far); Object.DestroyImmediate(ground); }
        }
    }
}
