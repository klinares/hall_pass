using NUnit.Framework;
using UnityEngine;
using WorldTour.World.Gameplay;

namespace WorldTour.World.Tests
{
    /// <summary>POL33: the free-bake card's rows and the hand-over confetti.</summary>
    public class Pol33CardTests
    {
        [Test] public void FreeCardRows_TakeTheRoomThereIs_AndNoMore()
        {
            Assert.AreEqual(FreeCardRows.Wide, FreeCardRows.Gap(4, 12f, 768f, 540f));
            Assert.AreEqual(12f, FreeCardRows.Gap(4, 12f, 700f, 640f));
            Assert.AreEqual(12f, FreeCardRows.Gap(1, 12f, 768f, 300f));
            Assert.AreEqual(16f, FreeCardRows.Gap(4, 12f, 768f, 656f), 1e-3f);
            bool was = FreeCardRows.On;
            try { FreeCardRows.On = false; Assert.AreEqual(12f, FreeCardRows.Gap(4, 12f, 768f, 540f)); }
            finally { FreeCardRows.On = was; }
            // 11-inch iPad, 1194 by 834 points, on the 1366 by 768 canvas: a 56-unit button stays over 44 points
            float scale = Mathf.Pow(2f, (Mathf.Log(1194f / 1366f, 2f) + Mathf.Log(834f / 768f, 2f)) * 0.5f);
            Assert.GreaterOrEqual(56f * scale, 44f);
        }

        [Test] public void SideConfetti_NeverOverTheCard_NorAboveItsTop()
        {
            const float left = -300f, right = 300f, top = -60f, height = 220f;
            var rnd = new System.Random(1);
            for (int i = 0; i < 400; i++)
            {
                float size = 15f + (float)rnd.NextDouble() * 9f;
                Vector2 at, v;
                CardSideCheer.Plan(i, left, right, top, height, size, (float)rnd.NextDouble(), (float)rnd.NextDouble(), (float)rnd.NextDouble(), out at, out v);
                for (float t = 0f; t < CardSideCheer.Life; t += 1f / 60f)
                {
                    v.y -= CardSideCheer.Gravity / 60f;
                    at += v / 60f;
                    Assert.LessOrEqual(at.y + size * 0.6f, top, "above the card's top edge");
                    Assert.IsTrue(at.x + size * 0.6f < left || at.x - size * 0.6f > right, "over the card");
                }
            }
        }
    }
}
