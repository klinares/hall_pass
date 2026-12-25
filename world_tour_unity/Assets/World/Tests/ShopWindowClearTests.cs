using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace WorldTour.World.Tests
{
    public class ShopWindowClearTests
    {
        static Vector3[] Verts(string name) { return AssetDatabase.LoadAssetAtPath<Mesh>("Assets/World/Season/Christmas/Meshes/xm_" + name + ".asset").vertices; }

        [Test]
        public void TheBakerySpan_IsRaised_Once()
        {
            Vector3[] was = Verts("StringXmas_Street"), v = (Vector3[])was.Clone();
            Assert.Greater(ShopWindowClear.Lift(v), 500);
            for (int i = 0; i < v.Length; i++)
            {
                if (v[i].x > -8.5f && v[i].x < -4.5f && v[i].z > 16.45f && v[i].z < 17f) Assert.Greater(v[i].y, 2.9f, "above the lens");
                if (was[i].x <= -12f || was[i].x >= 0f) Assert.AreEqual(was[i], v[i], "the other spans stay");
            }
            Assert.AreEqual(0, ShopWindowClear.Lift(v));
        }

        [Test]
        public void TheSillTrees_AreFoldedAway()
        {
            foreach (string name in new[] { "Xmas_Bakery", "StringXmas_Bakery" })
            {
                Vector3[] v = Verts(name);
                Assert.AreEqual(name == "Xmas_Bakery" ? 126 : 250, ShopWindowClear.DropTrees(v), name);
            }
        }
    }
}
