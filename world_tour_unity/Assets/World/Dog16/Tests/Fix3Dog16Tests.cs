using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using WorldTour.Core.Subjects;

namespace WorldTour.World.Dog16.Tests
{
    /// <summary>FIX3: the added typed forms for dog club questions fit the shipped bank.</summary>
    public class Fix3Dog16Tests
    {
        [Test]
        public void TypedForms_FitTheDogQuestions()
        {
            Dog16Data d = Dog16Data.Parse(File.ReadAllText(Path.Combine(Application.dataPath, "World/Dog16/Data", "dog16_scratch.json")));
            var entries = TypedForms.ById.Where(k => k.Key.StartsWith("dog.", StringComparison.Ordinal)).ToList();
            Assert.Greater(entries.Count, 5);
            foreach (var kv in entries)
            {
                SubjectQuestion q = d.Items.FirstOrDefault(x => x.Id == kv.Key);
                Assert.IsNotNull(q, kv.Key);
                Assert.AreEqual(kv.Value.First, q.Accepted[0], kv.Key);
                foreach (string a in kv.Value.Right.Concat(kv.Value.Slips)) Assert.IsTrue(Dog16Rules.CheckFill(q, a), kv.Key + " " + a);
            }
        }
    }
}
