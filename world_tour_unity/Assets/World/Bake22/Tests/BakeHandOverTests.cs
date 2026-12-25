using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace WorldTour.World.Bake22.Tests
{
    public class BakeHandOverTests
    {
        static readonly string[] Recipes = { "baguette", "croissant", "strawberry_tart" };

        [Test]
        public void Sizes_AreRealOnes()
        {
            Assert.AreEqual(0.17f, BakeHandOver.Size("croissant"), 1e-4f);
            Assert.AreEqual(0.60f, BakeHandOver.Size("baguette"), 1e-4f);
            Assert.AreEqual(0f, BakeHandOver.PlateRadius("baguette"));
            foreach (string r in new[] { "croissant", "strawberry_tart" })
                Assert.That(BakeHandOver.PlateRadius(r) * 2f, Is.InRange(BakeHandOver.Size(r), 0.3f), r);
        }

        [Test]
        public void EveryCustomer_HasArms_AndReaches_EveryPastry()
        {
            var set = AssetDatabase.LoadAssetAtPath<Bake22Set>("Assets/World/Bake22/Bake22Live.asset");
            Assert.IsNotNull(set);
            Assert.Greater(set.people.Length, 0);
            foreach (GameObject person in set.people)
            {
                var guest = new GameObject("guest");
                try
                {
                    Object.Instantiate(person, guest.transform);
                    BakeHandOver.Arms a = BakeHandOver.Find(guest.transform);
                    Assert.IsTrue(a.Ok, person.name);
                    float upper = Vector3.Distance(a.UpperL.position, a.LowerL.position), fore = Vector3.Distance(a.LowerL.position, a.PalmL.position);
                    Vector3 mid = (a.UpperL.position + a.UpperR.position) * 0.5f;
                    foreach (string r in Recipes)
                    {
                        BakeHandOver.Pose p = BakeHandOver.Plan(r, mid, upper, fore);
                        Assert.Less(Vector3.Distance(a.UpperL.position.x < mid.x ? a.UpperL.position : a.UpperR.position, p.Left), upper + fore, person.name + " left " + r);
                        Assert.Less(Vector3.Distance(a.UpperL.position.x < mid.x ? a.UpperR.position : a.UpperL.position, p.Right), upper + fore, person.name + " right " + r);
                        Assert.Less(p.Food.y, mid.y, "below the shoulders");
                        Assert.Greater(p.Food.y, mid.y * 0.6f, "not down at the knees");
                    }
                }
                finally { Object.DestroyImmediate(guest); }
            }
        }

        [Test]
        public void Eye_IsNearerThanBefore()
        {
            var food = new Vector3(0f, 1.1f, 0f);
            Vector3 eye = BakeHandOver.Eye(food, new Vector3(1.5f, 0f, 0f), Vector3.forward);
            Assert.That(-eye.z, Is.InRange(2.2f, 2.4f));
            Assert.Less(eye.y, food.y);
        }
    }
}
