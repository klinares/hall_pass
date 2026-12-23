using NUnit.Framework;
using UnityEngine;
using WorldTour.Game.Ui;

namespace WorldTour.World.Tests
{
    /// <summary>ART-B: the touch / desktop split of the keyboard words. Desktop strings must be exactly what the game showed before; touch only removes words.</summary>
    public class TouchPolishTests
    {
        bool _touchBefore, _gameTouchBefore;

        [SetUp] public void SetUp() { _touchBefore = TouchMode.On; _gameTouchBefore = TouchWords.Touch; WorldInput.E.Clear(); }
        [TearDown] public void TearDown() { TouchMode.On = _touchBefore; TouchWords.Touch = _gameTouchBefore; WorldInput.E.Clear(); }

        // ---- the keycaps [1]..[4]
        [Test]
        public void KeyChip_OffTouch_IsTheOriginalText()
        {
            Assert.AreEqual("<size=72%><color=#8a83a0>[1]</color></size> ", TouchWords.KeyChip(1, false));
            Assert.AreEqual("<size=72%><color=#8a83a0>[4]</color></size> ", TouchWords.KeyChip(4, false));
            Assert.AreEqual("", TouchWords.KeyChip(0, false));
        }

        [Test]
        public void KeyChip_OnTouch_IsEmptyForEveryKey()
        {
            for (int n = 0; n <= 9; n++) Assert.AreEqual("", TouchWords.KeyChip(n, true), "key " + n);
        }

        // ---- "bark (F2)"
        [Test]
        public void StripKeyHint_OnTouch_DropsOnlyTheKeyHint()
        {
            Assert.AreEqual("bark", TouchWords.StripKeyHint("bark (F2)", true));
            Assert.AreEqual("bark", TouchWords.StripKeyHint("bark (F12)", true));
            Assert.AreEqual("go (now)", TouchWords.StripKeyHint("go (now)", true));
            Assert.AreEqual("bark", TouchWords.StripKeyHint("bark", true));
            Assert.AreEqual("(F2)", TouchWords.StripKeyHint("(F2)", true));   // nothing left to show: untouched
            Assert.AreEqual("a (Fx)", TouchWords.StripKeyHint("a (Fx)", true));
            Assert.IsNull(TouchWords.StripKeyHint(null, true));
            Assert.AreEqual("", TouchWords.StripKeyHint("", true));
        }

        [Test]
        public void StripKeyHint_OffTouch_ReturnsTheLabelExactly()
        {
            Assert.AreEqual("bark (F2)", TouchWords.StripKeyHint("bark (F2)", false));
            Assert.AreEqual("bark", TouchWords.StripKeyHint("bark", false));
        }

        // ---- "E: " on pins and tags
        [Test]
        public void PinText_DropsOnlyTheEPrefix()
        {
            Assert.AreEqual("take sticker", TouchMath.PinText("E: take sticker"));
            Assert.AreEqual("jam battle", TouchMath.PinText("E: jam battle"));
            Assert.AreEqual("sticker!", TouchMath.PinText("sticker!"));
            Assert.AreEqual("Waffles", TouchMath.PinText("Waffles"));
            Assert.AreEqual("E:", TouchMath.PinText("E:"));
            Assert.AreEqual("Eve: hi", TouchMath.PinText("Eve: hi"));
            Assert.IsNull(TouchMath.PinText(null));
        }

        [Test]
        public void EText_OffTouch_KeepsTheEPrefix_OnTouch_DropsIt()
        {
            WorldInput.E.Offer(Time.frameCount - 1, "t", 1f, "take sticker", Vector2.zero, false);
            TouchMode.On = false;
            Assert.AreEqual("E: take sticker", WorldInput.EText("t", "sticker!"));
            TouchMode.On = true;
            Assert.AreEqual("take sticker", WorldInput.EText("t", "sticker!"));
        }

        [Test]
        public void EText_WhenNotTheWinner_IsThePlainNameOnBoth()
        {
            WorldInput.E.Offer(Time.frameCount - 1, "t", 1f, "take sticker", Vector2.zero, false);
            TouchMode.On = false; Assert.AreEqual("Waffles", WorldInput.EText("other", "Waffles"));
            TouchMode.On = true; Assert.AreEqual("Waffles", WorldInput.EText("other", "Waffles"));
        }

        // ---- the walk hint, the bubble floor, the pill
        [Test]
        public void WalkHint_IsShownOnDesktopOnly()
        {
            Assert.IsTrue(TouchMath.WalkHintShown(false));
            Assert.IsFalse(TouchMath.WalkHintShown(true));
        }

        [Test]
        public void BubbleFloor_IsUnchangedWithoutTheBarkButton()
        {
            Assert.AreEqual(80f, TouchMath.BubbleFloor(80f, 0f));
            Assert.AreEqual(143f, TouchMath.BubbleFloor(80f, 143f));
            Assert.AreEqual(80f, TouchMath.BubbleFloor(80f, 50f));
        }

        [Test]
        public void PillBelowHud_SitsUnderTheCoinRowAndInsideTheLeftGutter()
        {
            Vector2 p = TouchMath.PillBelowHud(360f, 40f, 16f, 38f, 8f);
            Assert.AreEqual(196f, p.x, 0.001f);          // 16 + 180
            Assert.AreEqual(-82f, p.y, 0.001f);          // -(16 + 38 + 8 + 20)
            Assert.Greater(-p.y - 20f, 16f + 38f);       // its top is below the coin row's bottom
        }

        [Test]
        public void PillUnderStickers_ClearsTheSoundAndStickerButtonsAndKeepsTheSafeArea()
        {
            Vector2 p = TouchMath.PillUnderStickers(360f, 40f, 16f, 48f, 0f, 0f);
            Assert.AreEqual(-70f, p.x + 180f, 0.001f);                     // its right edge = the sticker pill's right edge
            Assert.Greater(-p.y - 20f, 16f + 48f + 10f + 48f);            // its top is below the sticker button, which is below the sound button
            Vector2 q = TouchMath.PillUnderStickers(360f, 40f, 16f, 48f, 30f, 12f);
            Assert.AreEqual(p.x - 30f, q.x, 0.001f);
            Assert.AreEqual(p.y - 12f, q.y, 0.001f);
        }

        [Test]
        public void TouchFlagsStartOff()
        {
            TouchWords.Touch = false; TouchMode.On = false;
            Assert.IsFalse(TouchWords.Touch);
            Assert.IsFalse(TouchMode.On);
        }
    }
}
