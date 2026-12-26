using NUnit.Framework;
using UnityEngine;

namespace WorldTour.World.Bake22.Bench.Tests
{
    /// <summary>POL35: the stream runs only while she pours, from the tipped jug's lip into the bowl.</summary>
    public class Pol35PourTests
    {
        [Test] public void Stream_RunsOnlyWhilePouring()
        {
            var m = new MeasureModel(200, 1, 50, 1, "ml");
            Assert.IsFalse(PourStream.Flows(0f, m.Waiting, m.Amount, m.Tool, m.Capacity), "not held");
            m.Hold(true, 0f);
            Assert.IsTrue(PourStream.Flows(PourStream.Linger, m.Waiting, m.Amount, m.Tool, m.Capacity));
            for (int i = 0; i < 100 && !m.Waiting; i++) m.Hold(false, 0.1f);
            Assert.AreEqual(m.Target, m.Amount);
            Assert.IsFalse(PourStream.Flows(PourStream.Linger, m.Waiting, m.Amount, m.Tool, m.Capacity), "it stops itself at the line");
            Assert.IsFalse(PourStream.Flows(PourStream.Linger, false, m.Capacity, m.Tool, m.Capacity), "a full bowl");
        }

        [Test] public void Stream_StartsOverTheBowlAndEndsOnTheHeap()
        {
            // the measuring step: bowl at x -0.18 with radius 0.26, the jug's rest at x 0.30, its mesh 1.63 times over and 0.042 off its middle, tipped 55 degrees
            Vector3 jug = PourPose.At(true, 0.3f, false, 1f);
            float c = Mathf.Cos(55f * Mathf.Deg2Rad), s = Mathf.Sin(55f * Mathf.Deg2Rad), lx = PourStream.JugLip.x * 1.63f - 0.042f, ly = PourStream.JugLip.y * 1.63f;
            var lip = new Vector3(jug.x + lx * c - ly * s, jug.y + lx * s + ly * c, jug.z);
            Assert.Less(Mathf.Abs(lip.x - -0.18f), 0.2f, "over the bowl");
            Vector3 bottom; float len;
            PourStream.Span(lip, 0.26f, out bottom, out len);
            Assert.Greater(len, 0.02f - 1e-4f);
            Assert.AreEqual(lip.y, bottom.y + len, 1e-4f);
        }
    }
}
