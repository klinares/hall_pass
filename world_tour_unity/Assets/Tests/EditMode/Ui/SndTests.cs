using System;
using NUnit.Framework;
using UnityEngine;
using WorldTour.Game.Audio;

namespace WorldTour.Game.EditTests
{
    public class SndTests
    {
        [Test]
        public void Events_KeepTheCeilingAndTheSlotCount()
        {
            foreach (SndEvent e in Snd.Events)
            {
                Assert.That(e.Slots, Is.InRange(1, Snd.MaxSlots), e.Id);
                Assert.That(e.Peak, Is.LessThanOrEqualTo(e.Id == "crowd.cheer" ? 0.4f : 0.2f), e.Id);
                Assert.That(e.MinGap, Is.GreaterThan(0f), e.Id);
            }
        }

        [Test]
        public void NoCodeMadeDogVoices_AndNoNoiseByDefault()
        {
            foreach (string id in new[] { "dog.bark", "dog.pant" }) Assert.IsNull(Snd.Find(id).Code, id);
            foreach (string id in new[] { "page.turn", "cloth", "brass.puff", "dog.collar" }) Assert.IsFalse(Snd.Find(id).CodeOn, id);
        }

        [Test]
        public void CodeSounds_AreShortPeakAtOneAndEndQuiet()
        {
            foreach (SndEvent e in Snd.Events)
            {
                if (e.Code == null) continue;
                float[] d = e.Code();
                float peak = 0f;
                foreach (float x in d) peak = Math.Max(peak, Math.Abs(x));
                Assert.That(peak, Is.InRange(0.99f, 1.0001f), e.Id);
                Assert.That(d.Length, Is.LessThanOrEqualTo(SndSynth.Rate * 2), e.Id);
                Assert.That(Math.Abs(d[d.Length - 1]), Is.LessThan(0.01f), e.Id);
            }
        }

        [Test]
        public void Gate_HoldsTheGapAndTheVoices()
        {
            var g = new SndGate();
            Assert.IsTrue(g.TryStart(0f, 1f, 2, 10f));
            Assert.IsFalse(g.TryStart(0.5f, 1f, 2, 10f), "too soon");
            Assert.IsTrue(g.TryStart(2f, 1f, 2, 10f));
            Assert.IsFalse(g.TryStart(4f, 1f, 2, 10f), "two voices busy");
            Assert.IsTrue(g.TryStart(20f, 1f, 2, 10f));
        }

        [Test]
        public void SlotNames()
        {
            string id; int slot;
            Assert.IsTrue(Snd.ParseSlotName("step.snow_3", out id, out slot));
            Assert.AreEqual("step.snow", id);
            Assert.AreEqual(3, slot);
            Assert.IsTrue(Snd.ParseSlotName("brass.train_far_1", out id, out slot));
            Assert.AreEqual("brass.train_far", id);
            Assert.IsFalse(Snd.ParseSlotName("door", out id, out slot));
            Assert.IsFalse(Snd.ParseSlotName("door_5", out id, out slot));
        }

        [Test]
        public void Recordings_ArePickedAndNeverTwiceRunning()
        {
            var a = AudioClip.Create("door_1", 100, 1, 22050, false);
            var b = AudioClip.Create("door_2", 100, 1, 22050, false);
            try
            {
                Snd.ClearRecordings();
                Snd.AddRecording(a); Snd.AddRecording(b);
                AudioClip last = Snd.Pick("door");
                for (int i = 0; i < 10; i++) { AudioClip next = Snd.Pick("door"); Assert.AreNotSame(last, next); last = next; }
                Assert.IsNull(Snd.Pick("dog.bark"));
            }
            finally { Snd.ClearRecordings(); UnityEngine.Object.DestroyImmediate(a); UnityEngine.Object.DestroyImmediate(b); }
        }

        [Test]
        public void EmptySlots_StaySilentOrFallBack()
        {
            Snd.ClearRecordings();
            foreach (SndEvent e in Snd.Events)
            {
                Assert.IsNull(Snd.Pick(e.Id), e.Id);
                Assert.IsFalse(Snd.Override(e.Id), e.Id + " must leave the old sound");
                if (e.Code == null || !e.CodeOn) Assert.IsFalse(Snd.Play(e.Id), e.Id + " must be silent");
            }
            Assert.IsFalse(Snd.Step("Stone", 0.05f));
            Snd.Loop("brass.propeller", true);   // nothing to play, no error
            Assert.IsFalse(Snd.Play("brass.puff"));
            Assert.IsFalse(Snd.Play("brass.refuel"));
            Assert.IsFalse(Snd.OldHiss);
        }

        [Test]
        public void LeavingAPlace_DropsWaitingSounds_AndStepNamesAreMadeOnce()
        {
            var go = new GameObject("snd");
            var p = go.AddComponent<SndPlayer>();
            p.Queue("job.done", 1f);
            Assert.AreEqual(1, p.Queued);
            p.DropQueued();
            Assert.AreEqual(0, p.Queued);
            UnityEngine.Object.DestroyImmediate(go);
            Assert.AreEqual("step.stone", Snd.StepId("Stone"));
            Assert.AreSame(Snd.StepId("Stone"), Snd.StepId("Stone"));
        }

        [Test]
        public void Falloff_AndMusicLevel()
        {
            Assert.AreEqual(1f, Snd.Falloff(-1f, 0f));
            Assert.AreEqual(1f, Snd.Falloff(0f, 8f));
            Assert.AreEqual(0.25f, Snd.Falloff(4f, 8f), 1e-5f);
            Assert.AreEqual(0f, Snd.Falloff(9f, 8f));
            Assert.AreEqual(0f, SndMusic.Target(false, false, 1f));
            Assert.AreEqual(SndMusic.Peak * SndMusic.Duck, SndMusic.Target(true, true, 1f), 1e-5f);
        }
    }
}
