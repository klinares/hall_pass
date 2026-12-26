using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace WorldTour.World.Graphics.Tests
{
    /// <summary>LIGHT36: the rules of the look pass that can be checked without a player (the picture itself is judged by eye).</summary>
    public class LightLookTests
    {
        static string Assets
        {
            get { return Environment.GetEnvironmentVariable("LIGHT36_ASSETS") ?? EditorAssets(); }
        }
        static string EditorAssets() { return Application.dataPath; }
        static string Read(string rel) { return File.ReadAllText(Path.Combine(Assets, rel)).Replace("\r\n", "\n"); }

        static List<LookTuning.Place> Places()
        {
            var list = new List<LookTuning.Place>();
            foreach (FieldInfo f in typeof(LookTuning).GetFields(BindingFlags.Public | BindingFlags.Static))
                if (f.FieldType == typeof(LookTuning.Place)) list.Add((LookTuning.Place)f.GetValue(null));
            return list;
        }

        [TearDown] public void Reset() { LookTuning.ResetSwitches(); }

        [Test]
        public void Every_switch_starts_on_and_the_page_address_turns_one_off_only_in_a_test()
        {
            LookTuning.ResetSwitches();
            Assert.IsTrue(LookTuning.All && LookTuning.Post && LookTuning.Grade && LookTuning.Bloom && LookTuning.Vignette && LookTuning.Msaa4 && LookTuning.Hero && LookTuning.Ssao && LookTuning.Depth);
            Assert.AreEqual(4, LookTuning.Msaa);
            Assert.AreEqual(0, LookTuning.ReadUrl("https://x/?wt_grade=0"), "not a test page");
            Assert.IsTrue(LookTuning.Grade);
            Assert.AreEqual(2, LookTuning.ReadUrl("https://x/?wt_test&wt_grade=0&wt_msaa=2&wt_gfx=pretty"));
            Assert.IsFalse(LookTuning.Grade);
            Assert.AreEqual(2, LookTuning.Msaa);
            Assert.IsTrue(LookTuning.Hero && LookTuning.Depth, "the others stay on");
            foreach (string n in new[] { "look", "post", "grade", "bloom", "vig", "msaa", "hero", "ssao", "depth" }) Assert.IsTrue(LookTuning.Set(n, false), n);
            Assert.AreEqual(2, LookTuning.Msaa);
            Assert.IsFalse(LookTuning.Set("nothing", false));
        }

        [Test]
        public void Every_place_stays_inside_gentle_values()
        {
            Assert.GreaterOrEqual(Places().Count, 16);
            foreach (LookTuning.Place p in Places())
            {
                Assert.That(p.Exposure, Is.InRange(0.05f, 1.4f), p.Name);
                Assert.That(p.Contrast, Is.InRange(0f, 20f), p.Name);
                Assert.That(p.Saturation, Is.InRange(0f, 24f), p.Name);
                Assert.That(Math.Abs(p.Temperature), Is.LessThanOrEqualTo(10f), p.Name);
                Assert.That((p.ShR + p.ShG + p.ShB) / 3f, Is.GreaterThanOrEqualTo(1f), p.Name + " shadows are never darkened");
                Assert.That(Math.Min(p.ShR, Math.Min(p.ShG, p.ShB)), Is.GreaterThanOrEqualTo(0.9f), p.Name);
                Assert.That(p.ShLift, Is.InRange(0.0015f, 0.015f), p.Name);
                Assert.That(p.Vignette, Is.InRange(0f, 0.26f), p.Name);
                Assert.That(p.Bloom, Is.InRange(0f, 0.65f), p.Name);
                Assert.That(p.BloomThreshold, Is.GreaterThanOrEqualTo(0.95f), p.Name + " only real lights glow");
                Assert.That(Math.Max(p.RimR, Math.Max(p.RimG, p.RimB)), Is.InRange(0.15f, 0.75f), p.Name);
                Assert.That(p.Fill, Is.InRange(0f, 0.45f), p.Name);
                Assert.That(p.Dog, Is.InRange(0f, 1.6f), p.Name);
            }
        }

        // URP's neutral curve (core Color.hlsl) and the LDR grade's contrast (in log C), for one grey value
        static float Curve(float x) { return ((x * (0.2f * x + 0.24f * 0.29f) + 0.272f * 0.02f) / (x * (0.2f * x + 0.29f) + 0.272f * 0.3f)) - 0.02f / 0.3f; }
        static float Neutral(float x) { float w = 1f / Curve(5.3f); return Curve(x * w) * w; }
        static float Graded(float v, LookTuning.Place p)
        {
            float x = Neutral(v * (float)Math.Pow(2, p.Exposure));
            double log = 0.247190 * Math.Log10(Math.Max(5.555556 * x + 0.052272, 1e-6)) + 0.385537;
            log = (log - 0.4135884) * (1 + p.Contrast / 100.0) + 0.4135884;
            double lin = Math.Max(0, (Math.Pow(10, (log - 0.385537) / 0.247190) - 0.052272) / 5.555556);
            return (float)lin + 4f * p.ShLift;
        }

        [Test]
        public void No_place_crushes_the_blacks_or_clips_the_highlights()
        {
            foreach (LookTuning.Place p in Places())
            {
                foreach (float v in new[] { 0.003f, 0.005f, 0.012f, 0.03f }) Assert.GreaterOrEqual(Graded(v, p), v, p.Name + " at " + v);
                Assert.Less(Graded(1f, p), 0.97f, p.Name + " white rolls off");
                Assert.Greater(Graded(0.5f, p), 0.4f, p.Name + " the middle stays as bright");
            }
        }

        [Test]
        public void The_boutique_keeps_swatch_colours()
        {
            LookTuning.Place b = LookTuning.Boutique;
            Assert.AreEqual(0f, b.Temperature); Assert.AreEqual(0f, b.Tint);
            Assert.That(b.Saturation, Is.LessThanOrEqualTo(8f));
            foreach (float c in new[] { b.ShR, b.ShG, b.ShB, b.MidR, b.MidG, b.MidB, b.HiR, b.HiG, b.HiB }) Assert.That(c, Is.InRange(0.99f, 1.01f));
        }

        static string NameFor(string scene, int part) { int r; LookTuning.Place p = LookTuning.ForScene(scene, part, out r); return p == null ? null : p.Name; }

        [Test]
        public void Every_scene_the_game_shows_has_a_look()
        {
            Assert.AreEqual("hub_day", NameFor("Hub12", 0));
            Assert.AreEqual("hub_day", NameFor("Hub12", 1));
            Assert.AreEqual("hub_sunset", NameFor("Hub12", 2));
            Assert.AreEqual("hub_night", NameFor("Hub12", 3));
            Assert.AreEqual("cafe", NameFor("Rest20", 0));
            Assert.AreEqual("dogclub", NameFor("Dog16", 0));
            Assert.AreEqual("bakery", NameFor("Bake22", 0));
            Assert.AreEqual("brass", NameFor("Steam15", 0));
            Assert.AreEqual("home", NameFor("Home12", 0));
            Assert.AreEqual("music", NameFor("Interior12_Music", 0));
            Assert.AreEqual("pets", NameFor("Interior12_Pets", 0));
            Assert.AreEqual("furniture", NameFor("Interior12_Furniture", 0));
            Assert.AreEqual("boutique", NameFor("Interior12_Boutique", 0));
            Assert.AreEqual("coffee", NameFor("Street125_coffee", 0));
            Assert.AreEqual("coffee", NameFor("Place_Coffee12", 0));
            Assert.AreEqual("festival", NameFor("Street125_festival", 0));
            foreach (string s in new[] { "club", "theater", "arena", "rec", "records" }) Assert.AreEqual("show", NameFor("Street125_" + s, 0), s);
            Assert.IsNull(NameFor("WorldAudioBank", 0));
            Assert.IsNull(NameFor("Hub12_Xmas", 3));
            int town, place, room;
            LookTuning.ForScene("Hub12", 0, out town); LookTuning.ForScene("Home12", 0, out place); LookTuning.ForScene("Rest20", 0, out room);
            Assert.IsTrue(room > place && place > town);
        }

        [Test]
        public void The_town_part_changes_half_way_through_the_blend()
        {
            Assert.AreEqual(0, LookTuning.DayPart(0.3f, 0.75f));
            Assert.AreEqual(0, LookTuning.DayPart(0.86f, 0.75f));
            Assert.AreEqual(1, LookTuning.DayPart(0.9f, 0.75f));
            Assert.AreEqual(3, LookTuning.DayPart(3.3f, 0.75f));
            Assert.AreEqual(0, LookTuning.DayPart(3.9f, 0.75f));
        }

        [Test]
        public void A_card_softens_the_scene_only_when_nothing_behind_it_is_needed()
        {
            // dialog, low, overHead, offset, panel, compact, shop
            Assert.AreEqual(LookSignals.None, LookSignals.DepthFor(false, false, false, false, false, false, false));
            Assert.AreEqual(LookSignals.Centred, LookSignals.DepthFor(true, false, false, false, false, false, false));
            Assert.AreEqual(LookSignals.Speech, LookSignals.DepthFor(true, false, true, false, false, false, false));
            Assert.AreEqual(LookSignals.None, LookSignals.DepthFor(true, true, false, false, false, false, false), "a low card: the chart stays sharp");
            Assert.AreEqual(LookSignals.None, LookSignals.DepthFor(true, false, false, true, false, false, false), "the boutique's side card");
            Assert.AreEqual(LookSignals.Panel, LookSignals.DepthFor(false, false, false, false, true, false, false));
            Assert.AreEqual(LookSignals.None, LookSignals.DepthFor(false, false, false, false, true, true, false), "the gig panel");
            Assert.AreEqual(LookSignals.None, LookSignals.DepthFor(true, false, false, false, true, true, false), "a card during a gig");
            Assert.AreEqual(LookSignals.None, LookSignals.DepthFor(true, false, false, false, true, false, true), "the wardrobe");
        }

        [Test]
        public void The_renderer_has_post_process_data_without_the_film_grain()
        {
            string meta = Read("World/Settings/WorldPostProcessData.asset.meta");
            string guid = meta.Substring(meta.IndexOf("guid: ", StringComparison.Ordinal) + 6, 32);
            StringAssert.Contains("postProcessData: {fileID: 11400000, guid: " + guid + ", type: 2}", Read("World/Settings/Renderer3D.asset"));
            string data = Read("World/Settings/WorldPostProcessData.asset");
            StringAssert.Contains("filmGrainTex: []", data);
            StringAssert.Contains("uberPostPS: {fileID: 4800000", data);
            StringAssert.Contains("gaussianDepthOfFieldPS: {fileID: 4800000", data);
        }

        static int Count(string s, string part) { int n = 0, at = 0; while ((at = s.IndexOf(part, at, StringComparison.Ordinal)) >= 0) { n++; at += part.Length; } return n; }

        [Test]
        public void The_shaders_take_the_globals_without_a_new_variant()
        {
            string ch = Read("World/Art12/Characters/Shaders/Char12.shader"), dog = Read("World/Shaders/RiffRim.shader");
            foreach (string u in new[] { "_WT_HeroPos", "_WT_HeroRim", "_WT_HeroFill", "_WT_HeroRange" }) StringAssert.Contains(u, ch);
            StringAssert.Contains("_WT_HeroFill", dog);
            Assert.AreEqual(4, Count(ch, "#pragma multi_compile"));
            Assert.AreEqual(1, Count(dog, "#pragma multi_compile"));
            Assert.AreEqual(0, Count(ch + dog, "#pragma shader_feature"));
            StringAssert.Contains("LookTuning.Msaa", Read("World/Scripts/Graphics/GfxQuality.cs"));
            StringAssert.Contains("LookSignals.CardDepth = ", Read("World/Scripts/Gameplay/WorldUi.cs"));
        }
    }
}
