using System;
using NUnit.Framework;
using UnityEngine;
using WorldTour.Game.Ui;

namespace WorldTour.Game.EditTests
{
    /// <summary>UI36: the numbers that need no Unity objects.</summary>
    public class Ui36PureTests
    {
        static double Lum(Rgba32 c)
        {
            Func<byte, double> ch = b => { double v = b / 255.0; return v <= 0.03928 ? v / 12.92 : Math.Pow((v + 0.055) / 1.055, 2.4); };
            return 0.2126 * ch(c.R) + 0.7152 * ch(c.G) + 0.0722 * ch(c.B);
        }

        static double Contrast(Rgba32 a, Rgba32 b) { double x = Lum(a), y = Lum(b); return (Math.Max(x, y) + 0.05) / (Math.Min(x, y) + 0.05); }

        [Test]
        public void TextOnTheNewSurfaces_IsAtLeast4_5()
        {
            Palette p = Ui12.Cream;
            Assert.GreaterOrEqual(Contrast(p[ColorRole.OnInk], p[ColorRole.Accent2]), 4.5, "main button and the math go key");
            Assert.GreaterOrEqual(Contrast(p[ColorRole.Ink], p[ColorRole.Card]), 4.5, "quiet button, counter chip");
            Assert.GreaterOrEqual(Contrast(p[ColorRole.Ink], p[ColorRole.PaperDeep]), 4.5, "the question card's label chip");
            Assert.GreaterOrEqual(Contrast(p[ColorRole.Ink], p[ColorRole.Paper]), 4.5, "a wardrobe tab, words only");
        }

        [Test]
        public void FocusRing_AndAnswerBoxEdge_StandOut()
        {
            Palette p = Ui12.Cream;
            Assert.GreaterOrEqual(Contrast(p[ColorRole.Ink], p[ColorRole.Paper]), 3.0, "the ink focus ring");
            Assert.GreaterOrEqual(Contrast(p[ColorRole.Muted], p[ColorRole.Card]), 3.0, "the edge of the box she types in");
        }

        [Test]
        public void Shadow_SpreadsOutFromTheMiddle()
        {
            Vector3 a = SoftShadow36.Spread(new Vector3(-10f, 20f), Vector2.zero, 2f);
            Assert.AreEqual(-12f, a.x, 0.001f); Assert.AreEqual(22f, a.y, 0.001f);
            Vector3 m = SoftShadow36.Spread(Vector3.zero, Vector2.zero, 2f);
            Assert.AreEqual(0f, m.x, 0.001f); Assert.AreEqual(0f, m.y, 0.001f);
        }

        [TestCase("static cleared here: 2   (3 hiding today)", "2")]
        [TestCase("static cleared here: 1,204   (0 hiding today)", "1,204")]
        [TestCase("", "")]
        [TestCase(null, "")]
        public void Counter_ShortForm_IsTheFirstNumber(string words, string want) { Assert.AreEqual(want, CounterFold36.FirstNumber(words)); }

        [Test]
        public void Grid_AndTargets()
        {
            foreach (float v in new[] { Ui36.CardRadius, Ui36.HintHeight, Ui36.HintBottom, Ui36.HintBottomTouch }) Assert.AreEqual(0f, v % 8f, 0.001f);
            // an 11 inch iPad at 1194x834 draws a canvas unit about 0.97 points high
            const float point = 0.97f;
            Assert.GreaterOrEqual((CounterFold36.Height + 2f * CounterFold36.Reach) * point, 44f, "the counter chip under a finger");
            Assert.Greater(Ui36.PromptCompact, Ui36.SongNoSize, "the question is larger than the card's heading");
            Assert.Greater(Ui36.PromptWide, 18.4f);
        }
    }
}
