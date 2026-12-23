using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace WorldTour.World.Rest20.Tests
{
    /// <summary>ART-H: the price line under a bill question that names no price.</summary>
    public class ArtHRest20Tests
    {
        static Rest20Data Load() { return Rest20Data.Parse(File.ReadAllText(Path.Combine(Application.dataPath, "World/Rest20/Data/restaurant_scratch.json"))); }

        [Test]
        public void Only_bill_questions_with_no_price_get_the_menu_line()
        {
            Rest20Data d = Load(); int n = 0;
            foreach (Question q in d.questions)
            {
                string line = Rest20Questions.PriceLine(d, q);
                if (line.Length == 0) { Assert.IsFalse(q.kind == "till" && q.text.IndexOf('$') < 0, q.id); continue; }
                n++; Assert.AreEqual("till", q.kind, q.id);
                StringAssert.DoesNotContain(Rest20Questions.Compute(d, q), line, q.id);
            }
            Assert.AreEqual(2, n);
        }

        [Test]
        public void Bills_with_no_price_are_left_out_and_every_table_still_gets_a_bill()
        {
            Rest20Data d = Load(); bool was = Rest20Room.ShowTillPrices; var seen = new System.Collections.Generic.HashSet<string>();
            try
            {
                Rest20Room.ShowTillPrices = false;
                for (int level = 1; level <= 3; level++)
                    for (int seed = 0; seed < 300; seed++)
                    {
                        Question q = Rest20Rules.Pick(d, "till", level, new System.Random(seed));
                        Assert.IsNotNull(q, "level " + level); Assert.AreNotEqual("rest.till.001", q.id); Assert.AreNotEqual("rest.till.003", q.id); seen.Add(q.id);
                    }
                Assert.AreEqual(7, seen.Count);   // the other seven all still come up
            }
            finally { Rest20Room.ShowTillPrices = was; }
        }
    }
}
