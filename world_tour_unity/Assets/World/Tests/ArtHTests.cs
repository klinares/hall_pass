using NUnit.Framework;
using UnityEngine;
using WorldTour.World.Gameplay;

namespace WorldTour.World.Tests
{
    /// <summary>ART-H: the pin that keeps off her face, the arrival view, the marker's near size and the button order seed.</summary>
    public class ArtHTests
    {
        static readonly Vector2 Canvas = new Vector2(683f, 384f), Half = new Vector2(70f, 20f);
        static readonly Vector2 Lo = new Vector2(-20f, -10f), Hi = new Vector2(20f, 40f);

        static bool Covers(Vector2 p) { return p.x + Half.x > Lo.x && p.x - Half.x < Hi.x && p.y + Half.y > Lo.y && p.y - Half.y < Hi.y; }

        [Test]
        public void A_pin_clear_of_the_face_does_not_move()
        {
            var p = new Vector2(200f, 100f);
            Assert.AreEqual(p, WorldUi.OffFace(p, Half, Lo, Hi, 14f, Canvas));
        }

        [Test]
        public void A_pin_on_the_face_leaves_it_and_stays_on_screen()
        {
            foreach (var p in new[] { new Vector2(0f, 15f), new Vector2(0f, 50f), new Vector2(60f, 0f), new Vector2(-60f, 0f) })
            {
                Vector2 q = WorldUi.OffFace(p, Half, Lo, Hi, 14f, Canvas);
                Assert.IsFalse(Covers(q), p.ToString());
                Assert.LessOrEqual(Mathf.Abs(q.x) + Half.x, Canvas.x);
                Assert.LessOrEqual(Mathf.Abs(q.y) + Half.y, Canvas.y);
            }
        }

        [Test]
        public void Arrival_view_by_place()
        {
            float deg, near;
            FollowCamera.ArrivalFor("Rest20", false, true, out deg, out near);
            Assert.AreEqual(FollowCamera.VenueArrivalDegrees, deg); Assert.AreEqual(FollowCamera.VenueArrivalNear, near);
            FollowCamera.ArrivalFor("Dog16", false, true, out deg, out near);
            Assert.AreEqual(FollowCamera.VenueArrivalDegrees, deg);
            FollowCamera.ArrivalFor("Hub12", false, true, out deg, out near);
            Assert.AreEqual(FollowCamera.ArrivalDegrees, deg); Assert.AreEqual(1f, near);
            FollowCamera.ArrivalFor("Hub12", true, true, out deg, out near);
            Assert.AreEqual(0f, deg);
            FollowCamera.ArrivalFor("Home12", false, true, out deg, out near);
            Assert.AreEqual(0f, deg); Assert.AreEqual(1f, near);
        }

        [Test]
        public void Marker_shrinks_only_near_the_lens()
        {
            Assert.AreEqual(0.5f, MarkerBob.NearScale(3.5f, 7f), 1e-4f);
            Assert.AreEqual(1f, MarkerBob.NearScale(9f, 7f));
            Assert.AreEqual(1f, MarkerBob.NearScale(1f, 0f));
        }

        [Test]
        public void The_right_button_is_spread_over_every_place()
        {
            foreach (int n in new[] { 3, 4 })
            {
                var count = new int[n];
                for (int id = 1; id <= 25; id++)
                    for (int salt = 1; salt <= 40; salt++)
                    {
                        var rnd = new System.Random(AnswerOrder.Seed("gear.dir." + id.ToString("000"), salt, 0));
                        var a = new int[n]; for (int i = 0; i < n; i++) a[i] = i;
                        for (int i = n - 1; i > 0; i--) { int j = rnd.Next(i + 1); int t = a[i]; a[i] = a[j]; a[j] = t; }
                        count[System.Array.IndexOf(a, 0)]++;
                    }
                foreach (int c in count) Assert.That(c, Is.InRange(1000 / n * 8 / 10, 1000 / n * 12 / 10));
            }
        }

        [Test]
        public void Mixed_off_gives_the_old_seed()
        {
            bool was = AnswerOrder.Mixed;
            try { AnswerOrder.Mixed = false; Assert.AreEqual(113, AnswerOrder.Seed("x", 5, 113)); }
            finally { AnswerOrder.Mixed = was; }
        }
    }
}
