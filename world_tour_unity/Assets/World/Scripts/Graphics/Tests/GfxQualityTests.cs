using NUnit.Framework;
using UnityEngine;
using WorldTour.Game.Prefs;

namespace WorldTour.World.Graphics.Tests
{
    /// <summary>Stage 18 (LITECORE): the plain rules of the graphics levels: the saved choice, the auto rules, the renderer names, the per-level numbers.</summary>
    public sealed class GfxQualityTests
    {
        [Test]
        public void SavedChoiceRoundTripsAndOldSavesReadAsBefore()
        {
            foreach (GraphicsMode m in new[] { GraphicsMode.Auto, GraphicsMode.Pretty, GraphicsMode.Fast, GraphicsMode.Lite })
                Assert.AreEqual(m, GraphicsPrefs.Parse(GraphicsPrefs.ToText(m)));
            Assert.AreEqual("lite", GraphicsPrefs.ToText(GraphicsMode.Lite));
            // what an old version wrote (auto, pretty, fast) reads exactly as before; nothing or nonsense is auto
            Assert.AreEqual(GraphicsMode.Auto, GraphicsPrefs.Parse("auto"));
            Assert.AreEqual(GraphicsMode.Pretty, GraphicsPrefs.Parse("pretty"));
            Assert.AreEqual(GraphicsMode.Fast, GraphicsPrefs.Parse("fast"));
            Assert.AreEqual(GraphicsMode.Auto, GraphicsPrefs.Parse(""));
            Assert.AreEqual(GraphicsMode.Auto, GraphicsPrefs.Parse(null));
            Assert.AreEqual(GraphicsMode.Auto, GraphicsPrefs.Parse("ultra"));
            // the enum values of the old choices did not move
            Assert.AreEqual(0, (int)GraphicsMode.Auto); Assert.AreEqual(1, (int)GraphicsMode.Pretty); Assert.AreEqual(2, (int)GraphicsMode.Fast);
        }

        [Test]
        public void ChoiceMapsToLevel()
        {
            Assert.AreEqual(GfxLevel.Pretty, GfxQuality.LevelOf(GraphicsMode.Pretty));
            Assert.AreEqual(GfxLevel.Pretty, GfxQuality.LevelOf(GraphicsMode.Auto));     // auto starts Pretty and measures
            Assert.AreEqual(GfxLevel.Fast, GfxQuality.LevelOf(GraphicsMode.Fast));
            Assert.AreEqual(GfxLevel.Lite, GfxQuality.LevelOf(GraphicsMode.Lite));
        }

        [Test]
        public void AutoRulesFollowTheMedianFrameTime()
        {
            // measured in Pretty: 20 ms or less stays, over 20 goes Fast, over 40 goes straight to Lite
            Assert.AreEqual(GfxLevel.Pretty, GfxQuality.AutoLevel(GfxLevel.Pretty, 16f));
            Assert.AreEqual(GfxLevel.Pretty, GfxQuality.AutoLevel(GfxLevel.Pretty, 20f));
            Assert.AreEqual(GfxLevel.Fast, GfxQuality.AutoLevel(GfxLevel.Pretty, 25f));
            Assert.AreEqual(GfxLevel.Fast, GfxQuality.AutoLevel(GfxLevel.Pretty, 40f));
            Assert.AreEqual(GfxLevel.Lite, GfxQuality.AutoLevel(GfxLevel.Pretty, 41f));
            // measured again in Fast: over 33 ms goes Lite, else stays
            Assert.AreEqual(GfxLevel.Fast, GfxQuality.AutoLevel(GfxLevel.Fast, 30f));
            Assert.AreEqual(GfxLevel.Fast, GfxQuality.AutoLevel(GfxLevel.Fast, 33f));
            Assert.AreEqual(GfxLevel.Lite, GfxQuality.AutoLevel(GfxLevel.Fast, 34f));
            // never back up by itself
            Assert.AreEqual(GfxLevel.Lite, GfxQuality.AutoLevel(GfxLevel.Lite, 5f));
        }

        [TestCase("ANGLE (Google, Vulkan 1.3.0 (SwiftShader Device (Subzero) (0x0000C0DE)), SwiftShader driver)", true)]
        [TestCase("Mesa llvmpipe (LLVM 15.0.7, 256 bits)", true)]
        [TestCase("Microsoft Basic Render Driver", true)]
        [TestCase("ANGLE (Intel, Intel(R) HD Graphics 4000 Direct3D11 vs_5_0 ps_5_0, D3D11)", true)]
        [TestCase("ANGLE (Intel, Intel(R) HD Graphics Direct3D11 vs_5_0 ps_5_0, D3D11)", true)]
        [TestCase("ANGLE (Intel, Intel(R) HD Graphics 2500 Direct3D11 vs_5_0 ps_5_0, D3D11)", true)]
        [TestCase("ANGLE (Intel, Intel(R) HD Graphics 405 Direct3D11 vs_5_0 ps_5_0, D3D11)", true)]
        [TestCase("ANGLE (Intel, Intel(R) HD Graphics 620 Direct3D11 vs_5_0 ps_5_0, D3D11)", false)]
        [TestCase("ANGLE (Intel, Intel(R) UHD Graphics 630 Direct3D11 vs_5_0 ps_5_0, D3D11)", false)]
        [TestCase("ANGLE (NVIDIA, NVIDIA GeForce RTX 4060 Laptop GPU Direct3D11 vs_5_0 ps_5_0, D3D11)", false)]
        [TestCase("ANGLE (Apple, ANGLE Metal Renderer: Apple M2, Unspecified Version)", false)]
        [TestCase("", false)]
        [TestCase(null, false)]
        public void RendererNames(string name, bool lowEnd)
        {
            Assert.AreEqual(lowEnd, GfxQuality.IsLowEndRenderer(name), name);
        }

        [Test]
        public void LiteHooksReadOneFlag()
        {
            bool was = LiteLevel.On;
            try
            {
                LiteLevel.On = false;
                Assert.AreEqual(1f, LiteLevel.CrowdScale);
                Assert.AreEqual(1f, GfxQuality.CrowdScale);
                LiteLevel.On = true;
                Assert.AreEqual(0.5f, LiteLevel.CrowdScale);
                Assert.AreEqual(0.5f, GfxQuality.CrowdScale);
            }
            finally { LiteLevel.On = was; }
        }

        [Test]
        public void LevelNumbers()
        {
            Assert.AreEqual(0.7f, GfxQuality.LiteRenderScale);
            Assert.AreEqual(0.25f, GfxQuality.LiteParticleScale);
            Assert.Less(GfxQuality.SlowMedianMs, GfxQuality.LiteMedianInFastMs);
            Assert.Less(GfxQuality.LiteMedianInFastMs, GfxQuality.LiteMedianFromPrettyMs);
        }
    
        [Test]
        public void LiteScaleIsCappedByPixelCount()
        {
            Assert.AreEqual(0.7f, GfxQuality.LiteScaleFor(1280, 720), 0.01f);       // 720p keeps 0.7
            Assert.AreEqual(0.49f, GfxQuality.LiteScaleFor(1920, 1080), 0.01f);     // 1080p renders about half a million pixels
            Assert.AreEqual(GfxQuality.LiteMinScale, GfxQuality.LiteScaleFor(3840, 2160), 0.001f);   // never below the floor
            Assert.AreEqual(0.7f, GfxQuality.LiteScaleFor(800, 600), 0.001f);       // small canvases are never scaled up past 0.7
            Assert.AreEqual(0.7f, GfxQuality.LiteScaleFor(0, 0), 0.001f);
    
        [Test]
        public void IpadProfileDecidesFromTheUrlFirstThenTheDevice()
        {
            string why;
            Assert.IsFalse(IpadProfile.Decide(null, false, out why)); Assert.AreEqual("desktop", why);   // a desktop never selects it
            Assert.IsTrue(IpadProfile.Decide(null, true, out why)); Assert.AreEqual("device", why);
            Assert.IsTrue(IpadProfile.Decide("on", false, out why)); Assert.AreEqual("url on", why);     // test override, desktop
            Assert.IsFalse(IpadProfile.Decide("off", true, out why)); Assert.AreEqual("url off", why);   // test override, an iPad
            Assert.IsTrue(IpadProfile.Decide("1", false, out why));
            Assert.IsFalse(IpadProfile.Decide("0", true, out why));
            Assert.IsFalse(IpadProfile.Decide("maybe", false, out why));    // nonsense falls back to the device
            Assert.IsTrue(IpadProfile.Decide("maybe", true, out why));
        }

        [Test]
        public void IpadProfileReadsItsUrlKeys()
        {
            Assert.AreEqual("on", IpadProfile.Query("https://x/index.html?wt_test=1&ipad=on&heapbar=on", "ipad"));
            Assert.AreEqual("off", IpadProfile.Query("https://x/?IPAD=off#top", "ipad"));
            Assert.IsNull(IpadProfile.Query("https://x/index.html", "ipad"));
            Assert.IsNull(IpadProfile.Query("", "ipad"));
            Assert.IsNull(IpadProfile.Query(null, "ipad"));
            Assert.IsFalse(IpadProfile.On, "edit-mode (desktop) is never the iPad profile");
        }
    }
}
}
