using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using WorldTour.Core.Meta;
using WorldTour.Core.Progress;
using WorldTour.World.Stickers125;

namespace WorldTour.World.Steam15.Tests
{
    /// <summary>Stage 15D box 1: the text switch is off by default, the six Outfitters pieces are real catalogue pieces that cost coins once, and Brasswick's ten stickers are in the data and have art.</summary>
    public class Steam15TownTests
    {
        static SaveBlob Fresh() { return SaveBlob.Defaults("2030-01-01"); }

        [TearDown]
        public void Reset() { Steam15Text.Use(false); Steam15TownSwitch.Use(false); }

        [Test]
        public void TextSwitch_IsOffByDefault_AndTheApprovedTextIsAllThereWithNoPlaceholder()
        {
            Assert.IsFalse(Steam15Text.On);
            Steam15Text.Use(true); Assert.IsTrue(Steam15Text.On);
            var ids = Enumerable.Range(1, 14).Select(i => "T" + i.ToString("00")).Concat(Enumerable.Range(1, 4).Select(i => "S0" + i))
                .Concat(Enumerable.Range(1, 6).Select(i => "O0" + i)).Concat(new[] { "SIGN" }).Concat(Enumerable.Range(1, 4).Select(i => "B0" + i)).Concat(Enumerable.Range(1, 10).Select(i => "N" + i)).ToArray();
            CollectionAssert.AreEquivalent(ids, Steam15Text.Table.Keys);
            foreach (string id in ids) { Assert.IsNotEmpty(Steam15Text.T(id), id); StringAssert.DoesNotContain("[", Steam15Text.T(id), id); }
            Assert.AreEqual("mind the wheels! this cart is full of suitcases.", Steam15Text.T("T01"));
            Assert.AreEqual("it's yours! you are wearing it now.", Steam15Text.T("S02"));
            Assert.AreEqual("today in Brasswick", Steam15Text.T("B01"));
            Assert.AreEqual("", Steam15Text.T("porter line"));
        }

        [Test]
        public void TownSwitch_IsOffByDefault_AndTheStickersOfBrasswickCountNowhereWhileItIsOff()
        {
            Assert.IsFalse(Steam15TownSwitch.On);
            Assert.IsFalse(PlaceBundles.Steam15Town);
            Steam15TownSwitch.Use(true); Assert.IsTrue(Steam15TownSwitch.On); Assert.IsTrue(PlaceBundles.Steam15Town);
            Steam15TownSwitch.Use(false); Assert.IsFalse(PlaceBundles.Steam15Town);
        }

        [Test]
        public void Outfits_SixPieces_AllInTheCatalogue_WithAPrice()
        {
            Assert.AreEqual(6, Steam15Town.Outfits.Length);
            Assert.AreEqual(6, Steam15Town.Outfits.Select(o => o.Id).Distinct().Count());
            foreach (var o in Steam15Town.Outfits)
            {
                Assert.AreEqual(o.Items.Length, o.Colors.Length, o.Id);
                foreach (string id in o.Items) Assert.IsNotNull(AvatarCatalogue.ById(id), o.Id + " " + id);
                Assert.Greater(Steam15Town.PriceOf(Fresh(), o), 0, o.Id + " costs coins");
            }
            Assert.IsTrue(Steam15Town.Outfits.Any(o => o.Items.Any(i => i.StartsWith("dog:"))), "one is for Bellatrix");
        }

        [Test]
        public void Buy_TakesCoinsOnce_WearsIt_AndShortChangesNothing()
        {
            SaveBlob s = Fresh();
            var goggles = Steam15Town.Outfits.First(o => o.Id == "goggles");
            s.Fans.Coins = 10;
            Assert.AreEqual("short", Steam15Town.BuyAndWear(s, goggles));
            Assert.AreEqual(10, CoinRules.Coins(s));
            Assert.IsFalse(AvatarRules.Owns(s, "glasses:goggles"));
            s.Fans.Coins = 500;
            long price = Steam15Town.PriceOf(s, goggles);
            Assert.AreEqual("bought", Steam15Town.BuyAndWear(s, goggles));
            Assert.AreEqual(500 - price, CoinRules.Coins(s));
            Assert.IsTrue(AvatarRules.Owns(s, "glasses:goggles"));
            Assert.AreEqual("glasses:goggles", AvatarRules.Look(s).Glasses.Id);
            Assert.AreEqual("worn", Steam15Town.BuyAndWear(s, goggles), "owned: wearing it again is free");
            Assert.AreEqual(500 - price, CoinRules.Coins(s));
            var set = Steam15Town.Outfits.First(o => o.Id == "waistcoat");
            Assert.AreEqual("bought", Steam15Town.BuyAndWear(s, set));
            AvatarLook l = AvatarRules.Look(s);
            Assert.AreEqual("top:vest", l.Top.Id); Assert.AreEqual("bottom:pleated", l.Bottom.Id);
        }

        [Test]
        public void SaveRoundTrip_KeepsTheBoughtLook()
        {
            SaveBlob s = Fresh(); s.Fans.Coins = 500;
            Steam15Town.BuyAndWear(s, Steam15Town.Outfits.First(o => o.Id == "tag"));
            SaveBlob r = SaveJson.Load(SaveJson.ToText(s), "2030-01-01").Blob;
            Assert.IsTrue(AvatarRules.Owns(r, "dog:collar"));
            Assert.AreEqual("dog:collar", AvatarRules.Look(r).Dog.Id);
        }

        [Test]
        public void Stickers_TenOnTheGround_WithArt_AndNoNameInTheData()
        {
            Stickers125Data d = Stickers125Data.Parse(File.ReadAllText("Assets/StreamingAssets/stickers125.json"));
            Assert.AreEqual(0, d.Problems.Count, string.Join("; ", d.Problems));
            S125Area a = d.Area("steam15");
            Assert.IsNotNull(a); Assert.AreEqual(10, a.Stickers.Count);
            foreach (S125Sticker s in a.Stickers)
            {
                Assert.IsTrue(s.Floor, "floor sticker " + s.N);
                Assert.IsTrue(File.Exists("Assets/World/Stickers125/Art/" + s.Design + ".png"), s.Design);
                Assert.AreEqual("sticker", d.NameOf(s.Design), "no name in the data: the generic one shows until the text switch is on");
            }
            Assert.IsFalse(Stickers125Book.Exists(a), "no Brasswick page where the place is not in the build");
        }
        /// <summary>STEAM15N: a Lite figure is thinned to about 3,000 vertices, keeps its colours, its triangles stay valid and nothing is left that was not there.</summary>
        [Test]
        public void LiteFigure_Decimate_ThinsAPersonSizedMesh_KeepsColoursAndValidTriangles()
        {
            int nu = 160, nv = 125; var v = new Vector3[nu * nv]; var n = new Vector3[v.Length]; var c = new Color32[v.Length]; var uv = new Vector2[v.Length]; var tri = new System.Collections.Generic.List<int>();
            for (int j = 0; j < nv; j++)
                for (int i = 0; i < nu; i++)
                {
                    float a = i * Mathf.PI * 2f / nu, h = j / (float)(nv - 1), r = 0.25f * Mathf.Sin(h * Mathf.PI) + 0.02f;
                    int k = j * nu + i; v[k] = new Vector3(Mathf.Cos(a) * r, h * 1.7f, Mathf.Sin(a) * r); n[k] = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); uv[k] = new Vector2(i / (float)nu, h);
                    c[k] = h < 0.5f ? new Color32(200, 40, 40, 255) : new Color32(40, 40, 200, 255);
                    if (i < nu - 1 && j < nv - 1) { tri.Add(k); tri.Add(k + nu); tri.Add(k + 1); tri.Add(k + 1); tri.Add(k + nu); tri.Add(k + nu + 1); }
                }
            var src = new Mesh(); src.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32; src.vertices = v; src.normals = n; src.colors32 = c; src.uv = uv; src.SetTriangles(tri, 0);
            Mesh d = Steam15Town.Decimate(src, Steam15Town.LiteTargetVerts);
            Assert.IsNotNull(d);
            Assert.LessOrEqual(d.vertexCount, Steam15Town.LiteTargetVerts);
            Assert.Greater(d.vertexCount, 600, "not thinned to nothing");
            Assert.AreEqual(d.vertexCount, d.colors32.Length); Assert.AreEqual(d.vertexCount, d.uv.Length); Assert.AreEqual(d.vertexCount, d.normals.Length);
            int[] t = d.GetTriangles(0); Assert.Greater(t.Length, 0); Assert.AreEqual(0, t.Length % 3);
            foreach (int x in t) Assert.That(x, Is.InRange(0, d.vertexCount - 1));
            Color32[] dc = d.colors32; int red = 0, blue = 0; foreach (Color32 q in dc) { if (q.r == 200 && q.b == 40) red++; else if (q.b == 200 && q.r == 40) blue++; }
            Assert.AreEqual(dc.Length, red + blue, "only the original colours, none blended");
            Object.DestroyImmediate(src); Object.DestroyImmediate(d);
        }
    }
}
