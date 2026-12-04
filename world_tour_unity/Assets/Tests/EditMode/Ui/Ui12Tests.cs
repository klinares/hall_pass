using System;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using WorldTour.Game.Save;
using WorldTour.Game.Ui;

namespace WorldTour.Game.EditTests
{
    /// <summary>Phase 12 (UI12): the new interface style. Off is today's UI; on is cream, rounded, sentence case, with the new fonts and the counter pills.</summary>
    public class Ui12Tests
    {
        Ui12Set _set;
        GameObject _canvas;

        [SetUp]
        public void SetUp() { _set = AssetDatabase.LoadAssetAtPath<Ui12Set>("Assets/Art/Ui12/Ui12Set.asset"); }

        [TearDown]
        public void TearDown()
        {
            Ui12.Use(null);
            if (_canvas != null) UnityEngine.Object.DestroyImmediate(_canvas);
        }

        static double Lum(Rgba32 c)
        {
            Func<byte, double> ch = b => { double v = b / 255.0; return v <= 0.03928 ? v / 12.92 : Math.Pow((v + 0.055) / 1.055, 2.4); };
            return 0.2126 * ch(c.R) + 0.7152 * ch(c.G) + 0.0722 * ch(c.B);
        }

        static double Contrast(Rgba32 a, Rgba32 b) { double x = Lum(a), y = Lum(b); return (Math.Max(x, y) + 0.05) / (Math.Min(x, y) + 0.05); }

        [Test]
        public void Off_IsToday()
        {
            Assert.IsFalse(Ui12.On);
            Assert.AreSame(Palettes.TourPink, Theme.Effective);
            Assert.AreEqual("walk with the arrow keys", Lower.Of("Walk With The Arrow Keys"));
            var go = new GameObject("t", typeof(RectTransform), typeof(TextMeshProUGUI));
            go.GetComponent<TextMeshProUGUI>().SetUi("Walk On");
            Assert.AreEqual("walk on", go.GetComponent<TextMeshProUGUI>().text);
            UnityEngine.Object.DestroyImmediate(go);
        }

        [TestCase("walk with the arrow keys or click the ground", "Walk with the arrow keys or click the ground")]
        [TestCase("wardrobe (press E)", "Wardrobe (press E)")]
        [TestCase("hi! i'm bellatrix. let's go", "Hi! I'm Bellatrix. Let's go")]
        [TestCase("<b>ok</b> then", "<b>Ok</b> then")]
        [TestCase("12 coins", "12 coins")]
        [TestCase("first line\nsecond line", "First line\nSecond line")]
        [TestCase("", "")]
        public void Sentence_Cases(string input, string expected)
        {
            Assert.AreEqual(expected, Ui12.Sentence(input));
        }

        // HUB12D: question prompts, hints and explanations at display time (the source JSON keeps its case)
        [TestCase("5 fans fit in each row ... how many seats is that?", "5 fans fit in each row ... How many seats is that?")]
        [TestCase("a bag holds 12 pens. how many in 3 bags?", "A bag holds 12 pens. How many in 3 bags?")]
        [TestCase("x + 3 = 8. what is x?", "x + 3 = 8. What is x?")]
        [TestCase("which planet is closest to the Sun? Earth or Mars", "Which planet is closest to the Sun? Earth or Mars")]
        [TestCase("use e.g. a ruler. then measure 5 cm", "Use e.g. a ruler. Then measure 5 cm")]
        [TestCase("&lt;b&gt; is a tag. ok", "&lt;b&gt; is a tag. Ok")]
        [TestCase("the answer is 10 kg. bellatrix agrees", "The answer is 10 kg. Bellatrix agrees")]
        [TestCase("[[1/2]] of 8 is 4. true or false?", "[[1/2]] of 8 is 4. True or false?")]
        public void Question_Cases(string input, string expected)
        {
            Assert.AreEqual(expected, Ui12.Question(input));
        }

        [Test]
        public void On_CreamPalette_ReadsAtAA()
        {
            Assert.NotNull(_set, "Ui12Set asset (run Ui12Builder.MakeFonts)");
            Ui12.Use(_set);
            Assert.IsTrue(Ui12.On);
            Palette p = Theme.Effective;
            Assert.AreSame(Ui12.Cream, p);
            ColorRole[][] pairs =
            {
                new[] { ColorRole.Ink, ColorRole.Paper }, new[] { ColorRole.Ink, ColorRole.Card }, new[] { ColorRole.OnInk, ColorRole.Ink },
                new[] { ColorRole.OnInk, ColorRole.Accent2 }, new[] { ColorRole.Accent2, ColorRole.Card }, new[] { ColorRole.Accent2, ColorRole.Paper },
                new[] { ColorRole.Ink, ColorRole.Accent }, new[] { ColorRole.Ink, ColorRole.PaperDeep }, new[] { ColorRole.Muted, ColorRole.Card },
            };
            foreach (ColorRole[] pr in pairs)
                Assert.GreaterOrEqual(Contrast(p[pr[0]], p[pr[1]]), 4.5, pr[0] + " on " + pr[1]);
            // the peach + navy theme keeps its own colours
            Theme.Use(Palettes.PeachNavyId);
            Assert.AreSame(Palettes.PeachNavy, Theme.Effective);
            Theme.Use(Palettes.TourPinkId);
        }

        [Test]
        public void On_FontsAreTheNewOnes_AndCoverTheGameText()
        {
            Assert.NotNull(_set);
            Ui12.Use(_set);
            Assert.AreSame(_set.body, Theme.Font(FontRole.Body));
            Assert.AreSame(_set.bold, Theme.Font(FontRole.BodyBold));
            Assert.AreSame(_set.bold, Theme.Font(FontRole.Display));
            // every ASCII letter, digit and punctuation mark the game prints, in both faces (or in the Courier Prime fallback)
            foreach (TMP_FontAsset f in new[] { _set.body, _set.bold })
            {
                string miss = "";
                for (int c = 33; c <= 126; c++) if (!f.HasCharacter((char)c, true)) miss += (char)c;
                Assert.AreEqual("", miss, f.name + " lacks");
                var old = Theme.Asset.body;   // what the old face could show, the new ones must too
                foreach (int g in new[] { 0x2019, 0x2026, 0x2014, 0x00D7, 0x00BD, 0x2605, 0x2665, 0x2192, 0x25B6 })
                    if (old.HasCharacter((char)g, true)) Assert.IsTrue(f.HasCharacter((char)g, true), f.name + " lacks U+" + g.ToString("X4"));
            }
        }

        [Test]
        public void On_CoinChip_PillsNeverTouch([Values(0L, 99999L, 2023600L, 123456789L)] long fans)
        {
            Assert.NotNull(_set);
            Ui12.Use(_set);
            _canvas = new GameObject("TestCanvas", typeof(RectTransform), typeof(Canvas));
            SaveStore store = SaveStore.Open(new MemoryBackend());
            store.Blob.Fans.Lifetime = fans;
            store.Blob.Fans.Coins = 500;
            CoinChip chip = CoinChip.Create(_canvas.transform, store);
            var fp = (RectTransform)chip.transform.Find("FansPill");
            var cp = (RectTransform)chip.transform.Find("CoinsPill");
            Assert.NotNull(fp); Assert.NotNull(cp);
            Assert.AreEqual(fans.ToString("#,##0", System.Globalization.CultureInfo.InvariantCulture), chip.FansText);
            Assert.GreaterOrEqual(cp.anchoredPosition.x - (fp.anchoredPosition.x + fp.sizeDelta.x), 6f, "gap between the pills");
            Assert.LessOrEqual(cp.anchoredPosition.x + cp.sizeDelta.x, ((RectTransform)chip.transform).sizeDelta.x + 0.01f, "coins pill inside the chip");
            Assert.NotNull(chip.transform.Find("FansPill/Face/Icon"));
        }

        [Test]
        public void DrawnShapes_Exist()
        {
            Assert.NotNull(Ui12.RoundRim); Assert.NotNull(Ui12.RoundFlat); Assert.NotNull(Ui12.CoinIcon); Assert.NotNull(Ui12.FanIcon);
            Assert.Greater(Ui12.RoundRim.border.x, 0f);
        }

        [Test]
        public void Skin_RoundsPlainBoxes_NotBarsOrTheDim()
        {
            Assert.NotNull(_set);
            Ui12.Use(_set);
            _canvas = new GameObject("TestCanvas", typeof(RectTransform), typeof(Canvas));
            _canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var crt = (RectTransform)_canvas.transform; crt.sizeDelta = new Vector2(1366, 768);
            Image Box(string n, Vector2 size)
            {
                var g = new GameObject(n, typeof(RectTransform), typeof(Image));
                var r = (RectTransform)g.transform; r.SetParent(crt, false); r.sizeDelta = size;
                return g.GetComponent<Image>();
            }
            Image panel = Box("Panel", new Vector2(300, 120)), bar = Box("Bar", new Vector2(300, 6)), dim = Box("Dim", new Vector2(1366, 768)), shadow = Box("Shadow", new Vector2(300, 120));
            var skin = new GameObject("skin", typeof(Ui12Skin)).GetComponent<Ui12Skin>();
            skin.Sweep();
            Assert.AreSame(Ui12.RoundRim, panel.sprite);
            Assert.IsNull(bar.sprite, "a thin bar stays a bar");
            Assert.IsNull(dim.sprite, "the dim stays full screen");
            Assert.AreSame(Ui12.RoundFlat, shadow.sprite);
            Assert.Less(shadow.color.a, 0.5f);
            UnityEngine.Object.DestroyImmediate(skin.gameObject);
        }
    }
}
