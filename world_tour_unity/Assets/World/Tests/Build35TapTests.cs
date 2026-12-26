using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using WorldTour.World.Gameplay;

namespace WorldTour.World.Tests
{
    /// <summary>BUILD35: a small piece's touch area in home decorating is at least 44 points; a hit on a piece's own box always wins; the nearer margin wins.</summary>
    public class Build35TapTests
    {
        [TearDown] public void TearDown() { HomeTap.On = true; Pol35Build.SignsClear = true; }

        static HomeTap.Piece At(int i, float x, float y, float size, bool own = false, float dist = 10f, bool rug = false)
        {
            return new HomeTap.Piece { Index = i, Own = own, Rug = rug, Distance = dist, Screen = new Rect(x - size * 0.5f, y - size * 0.5f, size, size) };
        }

        static int Pick(Vector2 tap, float min, params HomeTap.Piece[] p) { return HomeTap.Pick(new List<HomeTap.Piece>(p), tap, min); }

        [Test] public void MusicLamp_StandsAsideOfTheMovedSign()
        {
            Assert.AreEqual(-4.3f, Pol35Build.MusicLampX);
            Pol35Build.SignsClear = false;
            Assert.AreEqual(-3.2f, Pol35Build.MusicLampX);
        }

        [Test] public void AFingerGetsFortyFourPoints_TheMouseNone()
        {
            Assert.AreEqual(88f, HomeTap.MinPixels(true, 0.5f), 1e-3f);
            Assert.AreEqual(0f, HomeTap.MinPixels(false, 0.5f));
            HomeTap.On = false;
            Assert.AreEqual(0f, HomeTap.MinPixels(true, 0.5f));
        }

        [Test] public void ASmallPiece_AnswersBesideItsBox()
        {
            var lamp = At(3, 100f, 100f, 26f);
            Assert.AreEqual(3, Pick(new Vector2(121f, 100f), 44f, lamp));
            Assert.AreEqual(-1, Pick(new Vector2(123f, 100f), 44f, lamp), "past 22 points from the middle");
            Assert.AreEqual(-1, Pick(new Vector2(121f, 100f), 0f, lamp), "the mouse: its own box only");
        }

        [Test] public void ABigPiece_IsNotGrown()
        {
            Assert.AreEqual(-1, Pick(new Vector2(141f, 100f), 44f, At(1, 100f, 100f, 80f)));
        }

        [Test] public void OwnBox_AlwaysWins_ThenTheNearerMargin()
        {
            var lamp = At(1, 100f, 100f, 26f);
            var sofa = At(2, 160f, 100f, 90f, own: true, dist: 20f);
            Assert.AreEqual(2, Pick(new Vector2(118f, 100f), 44f, lamp, sofa));
            var other = At(4, 130f, 100f, 26f);
            Assert.AreEqual(4, Pick(new Vector2(117f, 100f), 44f, lamp, other));
            Assert.AreEqual(1, Pick(new Vector2(113f, 100f), 44f, lamp, other));
        }

        [Test] public void ASmallPieceOnARug_IsStillReached_AndTheRugElsewhere()
        {
            var lamp = At(1, 100f, 100f, 26f);
            var rug = At(2, 100f, 100f, 200f, own: true, rug: true);
            Assert.AreEqual(1, Pick(new Vector2(118f, 100f), 44f, lamp, rug));
            Assert.AreEqual(2, Pick(new Vector2(150f, 100f), 44f, lamp, rug));
        }
    }
}
