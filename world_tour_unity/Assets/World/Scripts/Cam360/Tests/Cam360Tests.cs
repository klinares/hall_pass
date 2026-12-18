using NUnit.Framework;
using UnityEngine;
using WorldTour.Core.Progress;
using WorldTour.Game.Prefs;

namespace WorldTour.World.CamTests
{
    /// <summary>Stage CAM360E: the follow camera's turning rule, the walking keys, and the look-around camera setting in the save.</summary>
    public sealed class Cam360Tests
    {
        const string Day = "2026-12-12";

        // runs the rule for some seconds with a fixed heading; returns the yaw reached and the biggest turn in one frame (degrees per second)
        static float Run(Cam360Follow.State s, float seconds, bool walking, float heading, float behind, ref float yaw, bool orbit0 = false, float dt = 1f / 60f)
        {
            float maxRate = 0f;
            for (float t = 0f; t < seconds; t += dt)
            {
                float d = Cam360Follow.Step(s, dt, walking, heading, yaw, behind, orbit0 && t < dt);
                yaw += d; maxRate = Mathf.Max(maxRate, Mathf.Abs(d) / dt);
            }
            return maxRate;
        }

        [Test]
        public void Follow_NoSwingForASmallSidestep()
        {
            var s = new Cam360Follow.State(); float yaw = 0f;
            Run(s, 0.3f, true, 90f, 90f, ref yaw);   // she steps sideways for under 0.4 s
            Assert.AreEqual(0f, yaw, 0.001f);
            Run(s, 2f, false, 90f, 90f, ref yaw);    // and stops
            Assert.AreEqual(0f, yaw, 0.001f);
        }

        [Test]
        public void Follow_SwingsBehindHerAtACappedRateAndStops()
        {
            var s = new Cam360Follow.State(); float yaw = 0f;
            float max = Run(s, 8f, true, 90f, 90f, ref yaw);
            Assert.AreEqual(90f, yaw, 1.5f, "the lens ends behind her");
            Assert.LessOrEqual(max, Cam360Follow.MaxRate + 0.5f, "the turn rate is capped");
            float before = yaw; Run(s, 2f, true, 90f, 90f, ref yaw);
            Assert.AreEqual(before, yaw, 0.2f, "and it stays there");
        }

        [Test]
        public void Follow_StartsGently()
        {
            var s = new Cam360Follow.State(); float yaw = 0f;
            Run(s, 0.4f, true, 90f, 90f, ref yaw);
            float first = 0f; for (int i = 0; i < 6; i++) first = Mathf.Max(first, Mathf.Abs(Cam360Follow.Step(s, 1f / 60f, true, 90f, yaw, 90f, false)));
            Assert.Less(first * 60f, Cam360Follow.MinRate + 10f, "the first frames of a swing are slow (it eases in)");
        }

        [Test]
        public void Follow_WalkingTowardTheLensWaitsAboutASecond()
        {
            var s = new Cam360Follow.State(); float yaw = 0f;
            Run(s, 0.8f, true, 0f, 180f, ref yaw);   // toward the lens: behind is 180 round
            Assert.AreEqual(0f, yaw, 0.001f, "under about a second: no swing");
            Run(s, 6f, true, 0f, 180f, ref yaw);
            Assert.AreEqual(180f, Mathf.Abs(yaw), 2f, "kept walking: it comes round");
        }

        [Test]
        public void Follow_HandTurningWinsAndHoldsAFewSeconds()
        {
            var s = new Cam360Follow.State(); float yaw = 50f;   // she turned the view by hand to 50
            Run(s, 0.1f, true, 90f, 90f, ref yaw, true);
            Run(s, Cam360Follow.HoldSeconds - 0.5f, true, 90f, 90f, ref yaw);
            Assert.AreEqual(50f, yaw, 0.001f, "held while the hold lasts");
            Run(s, 8f, true, 90f, 90f, ref yaw);
            Assert.AreEqual(90f, yaw, 1.5f, "then it eases back behind her");
        }

        [Test]
        public void Follow_NoSwingWhenSheStandsStill()
        {
            var s = new Cam360Follow.State(); float yaw = 10f;
            Run(s, 10f, false, 90f, 90f, ref yaw);
            Assert.AreEqual(10f, yaw, 0.001f);
        }

        [Test]
        public void Follow_PushOutJitterWhileSheStandsIsNotWalking()
        {
            // CAM360H: she stands in a notch and the push-out moves her 8 mm to and fro each frame (0.48 m/s in one frame's step), key held against the wall: not a walk
            var g = new Cam360Follow.Gait(); const float dt = 1f / 60f; bool any = false;
            for (int i = 0; i < 180; i++) any |= Cam360Follow.Walking(g, new Vector3(4f + ((i & 1) == 0 ? 0f : 0.008f), 0f, 2f), dt, true);
            Assert.IsFalse(any, "a to-and-fro jitter is not a walk");
            // she walks at 5 m/s with a key held: a walk within two frames
            var w = new Cam360Follow.Gait(); bool on = false; Vector3 p = Vector3.zero;
            for (int i = 0; i < 3; i++) { on = Cam360Follow.Walking(w, p, dt, true); p.z += 5f * dt; }
            Assert.IsTrue(on, "a real walk counts at once");
            // the same walk with no key held and no click walk (a push by someone): not hers
            Assert.IsFalse(Cam360Follow.Walking(w, p, dt, false), "moved but not steering");
            // put on a new spot (a door, a teleport) is not a walk
            var j = new Cam360Follow.Gait(); Cam360Follow.Walking(j, Vector3.zero, dt, true);
            Assert.IsFalse(Cam360Follow.Walking(j, new Vector3(30f, 0f, 0f), dt, true), "a jump is not a walk");
        }

        [Test]
        public void WalkDir_WithTheCameraNotInChargeIsTheWorldAxes()
        {
            Cam360.Active = false;
            Vector3 v = Cam360.WalkDir(new Vector2(0f, 1f), null);
            Assert.AreEqual(0f, v.x, 0.001f); Assert.AreEqual(1f, v.z, 0.001f);
            v = Cam360.WalkDir(new Vector2(1f, 1f), null);
            Assert.AreEqual(0.7071f, v.x, 0.001f); Assert.AreEqual(0.7071f, v.z, 0.001f);
        }

        // ---------- the setting in the save ----------

        [Test]
        public void Save_OldSavesReadAsOff()
        {
            SaveBlob b = SaveBlob.Defaults(Day);
            Assert.IsNull(b.Settings.LookCam, "a new save: the look-around camera is off (no key)");
            SaveBlob old = SaveJson.Load(SaveJson.ToText(b).Replace("\"sound\":", "\"orbitCamera\":true,\"sound\":"), Day).Blob;
            Assert.IsNull(old.Settings.LookCam, "an old save that stored orbitCamera = true reads as off (the setting is optional now)");
            Assert.IsFalse(SaveJson.ToText(b).Contains("lookCam"), "off writes no key");
        }

        [Test]
        public void Save_FollowAndFreeRoundTrip()
        {
            foreach (string v in new[] { "follow", "free" })
            {
                SaveBlob b = SaveBlob.Defaults(Day); b.Settings.LookCam = v;
                string t = SaveJson.ToText(b);
                Assert.IsTrue(t.Contains("\"lookCam\":\"" + v + "\""), t);
                Assert.AreEqual(v, SaveJson.Load(t, Day).Blob.Settings.LookCam);
            }
            SaveBlob c = SaveBlob.Defaults(Day); c.Settings.LookCam = "nonsense";
            Assert.IsFalse(SaveJson.ToText(c).Contains("lookCam"), "anything else is off");
        }

        [Test]
        public void Settings_LookCamMapsToTheMode()
        {
            int was = GameSettings.LookCam;
            try
            {
                Assert.That(was, Is.InRange(0, 2));
                GameSettings.LookCam = 0; Assert.AreEqual(0, GameSettings.LookCam);
                GameSettings.LookCam = 2; Assert.AreEqual(2, GameSettings.LookCam);
                GameSettings.LookCam = 1; Assert.AreEqual(1, GameSettings.LookCam);
            }
            finally { GameSettings.LookCam = was; }
        }
    }
}
