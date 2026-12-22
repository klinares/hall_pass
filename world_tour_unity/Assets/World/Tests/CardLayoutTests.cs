using NUnit.Framework;
using WorldTour.Game.Show;
using WorldTour.World.Gameplay;

namespace WorldTour.World.Tests
{
    /// <summary>ART-A: the pure numbers behind the card and HUD layering (equal answer widths, one shared font size, the lower-third card, the talk bubble under the HUD row, pop and shake, the docked panel's inset).</summary>
    public class CardLayoutTests
    {
        [Test]
        public void EqualWidth_IsTheSameForEveryButton_WhateverTheLabel()
        {
            Assert.AreEqual(200f, CardLayout.EqualWidth(600f, 3), 0.001f);
            Assert.AreEqual(150f, CardLayout.EqualWidth(600f, 4), 0.001f);
            Assert.AreEqual(0f, CardLayout.EqualWidth(600f, 0));
        }

        [Test]
        public void SharedSize_IsTheSmallestFittedSize()
        {
            Assert.AreEqual(21f, CardLayout.SharedSize(new float[] { 30f, 21f, 26f }, 0f));
            Assert.AreEqual(26f, CardLayout.SharedSize(new float[] { 26f, 26f }, 0f));
        }

        [Test]
        public void SharedSize_IgnoresZerosAndFallsBackWhenNoneIsValid()
        {
            Assert.AreEqual(18f, CardLayout.SharedSize(new float[] { 0f, 18f, -3f }, 99f));
            Assert.AreEqual(99f, CardLayout.SharedSize(new float[] { 0f }, 99f));
            Assert.AreEqual(99f, CardLayout.SharedSize(null, 99f));
        }

        [Test]
        public void LowerOffset_WantsTheLowerThird_WhenThereIsRoom()
        {
            // 768 tall canvas, a 300 tall card: lowest centre is -384 + 24 + 150 = -210; from the usual y of 20 that allows -230, so the wanted -170 holds
            Assert.AreEqual(CardLayout.LowerWant, CardLayout.LowerOffsetY(768f, 300f, 20f), 0.001f);
        }

        [Test]
        public void LowerOffset_NeverLetsTheBottomEdgeGetCloserThan24()
        {
            float cardH = 480f, canvasH = 768f, baseY = 20f;
            float off = CardLayout.LowerOffsetY(canvasH, cardH, baseY);
            float bottom = baseY + off - cardH * 0.5f;
            Assert.GreaterOrEqual(bottom, -canvasH * 0.5f + CardLayout.BottomKeep - 0.001f);
            Assert.Less(off, 0f);
            Assert.Greater(off, CardLayout.LowerWant, "a tall card is not pushed as far as a short one");
        }

        [Test]
        public void LowerOffset_NeverMovesTheCardUp()
        {
            Assert.AreEqual(0f, CardLayout.LowerOffsetY(768f, 760f, 20f), 0.001f);   // taller than the room: stays put
            Assert.LessOrEqual(CardLayout.LowerOffsetY(600f, 200f, 20f), 0f);
        }

        [Test]
        public void ClampBelowHud_KeepsTheBubbleTopUnderTheHudRow()
        {
            // canvas 768: top edge at +384; a 200 tall bubble may have its centre at most 384 - 72 - 100 = 212
            Assert.AreEqual(212f, CardLayout.ClampBelowHud(300f, 200f, 768f), 0.001f);
            Assert.AreEqual(100f, CardLayout.ClampBelowHud(100f, 200f, 768f), 0.001f);   // already low enough: untouched
            Assert.AreEqual(-50f, CardLayout.ClampBelowHud(-50f, 200f, 768f), 0.001f);
        }

        [Test]
        public void PopScale_GoesUpTo112AndBackToOne()
        {
            Assert.AreEqual(1f, CardLayout.PopScale(0f, 0.24f));
            Assert.AreEqual(1.12f, CardLayout.PopScale(0.12f, 0.24f), 0.001f);
            Assert.AreEqual(1f, CardLayout.PopScale(0.24f, 0.24f));
            Assert.AreEqual(1f, CardLayout.PopScale(1f, 0.24f));
            Assert.AreEqual(1f, CardLayout.PopScale(0.1f, 0f));
        }

        [Test]
        public void ShakeX_DiesAwayAndIsZeroOutsideItsTime()
        {
            Assert.AreEqual(0f, CardLayout.ShakeX(0f, 0.22f, 9f));
            Assert.AreEqual(0f, CardLayout.ShakeX(0.22f, 0.22f, 9f));
            Assert.AreEqual(0f, CardLayout.ShakeX(0.5f, 0.22f, 9f));
            float peak = 0f;
            for (float t = 0.001f; t < 0.22f; t += 0.002f) { float x = UnityEngine.Mathf.Abs(CardLayout.ShakeX(t, 0.22f, 9f)); if (x > peak) peak = x; Assert.LessOrEqual(x, 9f + 0.001f); }
            Assert.Greater(peak, 3f);
        }

        [Test]
        public void DockedPanel_IsInsetBelowTheSoundButton_AndStillFitsTheCanvas()
        {
            Assert.AreEqual(64f, ShowLayout.TopInset);
            foreach (float h in new float[] { 768f, 1024f, 1194f })
            {
                float drawn = ShowLayout.LayoutHeight(h) * ShowLayout.PanelScale;
                float centreY = -ShowLayout.TopInset * 0.5f;
                float top = centreY + drawn * 0.5f, bottom = centreY - drawn * 0.5f;
                Assert.AreEqual(h * 0.5f - ShowLayout.TopInset - ShowLayout.PanelMargin, top, 0.01f, "top at " + h);
                Assert.AreEqual(-h * 0.5f + ShowLayout.PanelMargin, bottom, 0.01f, "bottom at " + h);
            }
        }
    }
}
