using NUnit.Framework;

namespace WorldTour.World.Tests
{
    public class SnowSoftEdgeTests
    {
        [Test]
        public void TheRimIsClearAndTheThickSnowIsSolid()
        {
            for (int k = 0; k <= 10; k++)
            {
                Assert.AreEqual(0f, SnowSoftEdge.Alpha(0f, k / 10f), 1e-5f);
                Assert.AreEqual(1f, SnowSoftEdge.Alpha(1f, k / 10f), 1e-5f);
            }
        }

        [Test]
        public void CoverageNeverFallsAsTheSnowGetsThicker()
        {
            for (int k = 0; k <= 4; k++)
            {
                float last = -1f;
                for (int i = 0; i <= 50; i++)
                {
                    float a = SnowSoftEdge.Alpha(i / 50f, k / 4f);
                    Assert.GreaterOrEqual(a, last);
                    last = a;
                }
            }
        }

        [Test]
        public void TheRimOfABankMeshIsUnderTheClearHeight()
        {
            Assert.AreEqual(0f, SnowSoftEdge.Thickness(-0.024f));
            Assert.AreEqual(1f, SnowSoftEdge.Thickness(0.2f));
        }
    }
}
