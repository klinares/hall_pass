using System.IO;
using System.Linq;
using NUnit.Framework;
using WorldTour.World.Gameplay;

namespace WorldTour.World.Tests
{
    /// <summary>FIX3: the growing-tomatoes notice is not offered in the Christmas season.</summary>
    public class Fix3StreetTests
    {
        [Test]
        public void TomatoNotice_IsHiddenOnlyAtChristmas()
        {
            Streets125 data = Streets125.Parse(File.ReadAllText("Assets/StreamingAssets/streets125.json"));
            var spots = data.Streets.SelectMany(s => s.spots).ToList();
            Street125Spot tomato = spots.Single(s => s.line.Contains("tomatoes"));
            Assert.IsTrue(tomato.notAtChristmas);
            Assert.IsFalse(Streets125.Offered(tomato, true));
            Assert.IsTrue(Streets125.Offered(tomato, false));
            Assert.AreEqual(1, spots.Count(s => s.notAtChristmas), "no other spot is hidden");
            Assert.IsTrue(spots.Where(s => s != tomato).All(s => Streets125.Offered(s, true)));
        }
    }
}
