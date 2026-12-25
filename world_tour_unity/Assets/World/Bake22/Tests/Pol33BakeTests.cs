using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace WorldTour.World.Bake22.Tests
{
    /// <summary>POL33: the card's order by stars, and the shell-shaped madeleine.</summary>
    public class Pol33BakeTests
    {
        static BakeData Load() { return BakeData.Parse(File.ReadAllText(Path.Combine(Application.dataPath, "World/Bake22/Data/bakery.json"))); }

        [Test] public void TheCardListsByStarsNeeded()
        {
            var d = Load();
            CollectionAssert.AreEqual(new[] { "baguette", "croissant", "strawberry_tart", "eclair", "madeleine", "macaron", "dog_biscuit" },
                BakeOrder.ByStars(d.Recipes).ConvertAll(r => r.Id));
            Assert.AreEqual(d.Recipes.Count, BakeOrder.ByStars(d.Recipes).Count);
        }

        [Test] public void TheMadeleineIsAShell()
        {
            float wide = 0f, nearHinge = 0f;
            for (int i = 0; i <= 200; i++)
                foreach (float along in new[] { 0f, 1f })
                {
                    Vector2 p = MadeleineShell.At(i / 100f - 1f, along);
                    wide = Mathf.Max(wide, Mathf.Abs(p.y));
                    if (p.x < -0.08f) nearHinge = Mathf.Max(nearHinge, Mathf.Abs(p.y));
                }
            Assert.That(2f * wide, Is.InRange(0.125f, 0.165f), "width of a shell 0.2 long");
            Assert.Less(nearHinge, 0.4f * wide, "the hinge end is narrow");
            // ribs counted as grooves along the wide end of the rim
            int grooves = 0;
            float a = -100f * Mathf.Deg2Rad, step = 0.25f * Mathf.Deg2Rad, one = MadeleineShell.Rib(MadeleineShell.Plain(a)), two = MadeleineShell.Rib(MadeleineShell.Plain(a + step));
            for (float x = a + 2f * step; x < 100f * Mathf.Deg2Rad; x += step)
            {
                float three = MadeleineShell.Rib(MadeleineShell.Plain(x));
                if (two < one && two <= three) grooves++;
                one = two; two = three;
            }
            Assert.That(grooves, Is.InRange(5, 11));
            foreach (bool low in new[] { false, true })
            {
                BakeFoodData m = BakeFoodShapes.Pastry("madeleine", 1f, null, low);
                Assert.Less(m.Triangles, low ? BakeFoodShapes.CaseBudget : BakeFoodShapes.BenchBudget);
                Vector3 mn, mx; m.Bounds(out mn, out mx);
                Assert.That(mx.x - mn.x, Is.InRange(0.19f, 0.22f));
                Assert.Less(mx.y - mn.y, 0.07f);
                foreach (Vector3 v in m.N) Assert.IsFalse(float.IsNaN(v.x + v.y + v.z));
                Assert.GreaterOrEqual(mn.y, -1e-4f);
            }
        }
    }
}
