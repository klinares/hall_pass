using NUnit.Framework;
using UnityEngine;

namespace WorldTour.World.Steam15.Tests
{
    public class ArtJSteam15Tests
    {
        [Test]
        public void Paving_TilesBySize_OnTheWorldGrid()
        {
            var st = Steam15Paving.Tiling(new Vector3(18f, 0.1f, 39.6f), new Vector3(22.4f, -0.2f, 41.7f));
            Assert.AreEqual(3f, st.x, 1e-4f);
            Assert.AreEqual(6.6f, st.y, 1e-4f);
            Assert.AreEqual(Mathf.Repeat(13.4f / 6f, 1f), st.z, 1e-4f);
            Assert.AreEqual(Mathf.Repeat(21.9f / 6f, 1f), st.w, 1e-4f);
        }
    }
}
