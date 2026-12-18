using System;
using System.Runtime.InteropServices;
using UnityEngine;
using WorldTour.Core.Meta;
using WorldTour.Core.Progress;
using WorldTour.Game.Audio;
using WorldTour.Game.Motion;
using WorldTour.Game.Save;
using WorldTour.Game.Ui;

namespace WorldTour.Game.Prefs
{
    /// <summary>settings.motion: "auto" follows the device, "reduced" always reduces, "full" never does.</summary>
    public enum MotionMode { Auto, Reduce, Full }

    /// <summary>The motion setting's save strings. Plain C#.</summary>
    public static class MotionModes
    {
        public const string AutoText = "auto";
        public const string ReduceText = "reduced";
        public const string FullText = "full";

        /// <summary>"reduced" and "full" as written; anything else (including a missing or odd value) is Auto.</summary>
        public static MotionMode Parse(string s)
        {
            if (s == ReduceText) return MotionMode.Reduce;
            if (s == FullText) return MotionMode.Full;
            return MotionMode.Auto;
        }

        public static string ToSave(MotionMode m)
        {
            return m == MotionMode.Reduce ? ReduceText : (m == MotionMode.Full ? FullText : AutoText);
        }

        /// <summary>Whether motion is reduced for a mode, given what the device asks for (null = unknown, treated as no).</summary>
        public static bool IsReduced(MotionMode m, bool? devicePrefersReduced)
        {
            if (m == MotionMode.Reduce) return true;
            if (m == MotionMode.Full) return false;
            return devicePrefersReduced == true;
        }
    }

    /// <summary>Phase 11A: the graphics setting. Auto picks from the first seconds of frame time; Pretty, Fast and (stage 18) Lite are her choice.</summary>
    public enum GraphicsMode { Auto, Pretty, Fast, Lite }

    /// <summary>
    /// Phase 11A: the graphics quality choice. It belongs to the device, not to her progress (a laptop and a tablet differ), so it is
    /// kept in PlayerPrefs ("wt.graphics" = "auto" | "pretty" | "fast" | "lite"; an old save never has lite, and an unknown word reads as auto), never in the save; old saves are untouched. The graphics code
    /// (WorldTour.World.Graphics.GfxQuality) reads <see cref="Choice"/>, decides the level in effect and reports it back through
    /// <see cref="Report"/> so the settings card can show it. Storage blocked: the choice lasts for the session.
    /// </summary>
    public static class GraphicsPrefs
    {
        public const string Key = "wt.graphics";
        static GraphicsMode? s_Choice;
        static int s_Level;     // 0 pretty, 1 fast, 2 lite

        /// <summary>Raised when the choice or the level in effect changes.</summary>
        public static event Action Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { s_Choice = null; s_Level = 0; Changed = null; }

        public static GraphicsMode Parse(string s)
        {
            if (s == "pretty") return GraphicsMode.Pretty;
            if (s == "fast") return GraphicsMode.Fast;
            if (s == "lite") return GraphicsMode.Lite;
            return GraphicsMode.Auto;
        }

        public static string ToText(GraphicsMode m) { return m == GraphicsMode.Pretty ? "pretty" : (m == GraphicsMode.Fast ? "fast" : (m == GraphicsMode.Lite ? "lite" : "auto")); }

        /// <summary>What she chose (Auto until she picks).</summary>
        public static GraphicsMode Choice
        {
            get
            {
                if (s_Choice == null)
                {
                    try { s_Choice = Parse(PlayerPrefs.GetString(Key, "auto")); }
                    catch (Exception) { s_Choice = GraphicsMode.Auto; }
                }
                return s_Choice.Value;
            }
            set
            {
                s_Choice = value;
                try { PlayerPrefs.SetString(Key, ToText(value)); PlayerPrefs.Save(); }
                catch (Exception) { Debug.LogWarning("[prefs] graphics setting could not be written"); }
                Changed?.Invoke();
            }
        }

        /// <summary>The level in effect right now (true = fast or lite), as the graphics code last reported it.</summary>
        public static bool Fast { get { return s_Level >= 1; } }

        /// <summary>Stage 18: the level in effect, 0 pretty, 1 fast, 2 lite.</summary>
        public static int Level { get { return s_Level; } }

        /// <summary>The level in effect as a word (pretty, fast, lite).</summary>
        public static string LevelText { get { return s_Level == 2 ? "lite" : (s_Level == 1 ? "fast" : "pretty"); } }

        /// <summary>Called by the graphics code when the level in effect changes (0 pretty, 1 fast, 2 lite).</summary>
        public static void Report(int level)
        {
            if (s_Level == level) return;
            s_Level = level;
            Changed?.Invoke();
        }
    }

    /// <summary>
    /// Sound, reduce motion and theme, backed by the save's settings (SaveBlob.Settings) through SaveStore.
    /// Changing one writes the save at once (these are single clicks, so no throttle is needed) and applies it to
    /// <see cref="Sfx"/>, <see cref="MotionPrefs"/> and <see cref="Theme"/>. With no save (storage blocked or Main opened
    /// in the Editor without Boot), the defaults apply and changes last for the session only.
    /// The theme is the equipped backstage theme (MetaRules.GetLook, as look.js does); settings.theme is not read.
    /// </summary>
    public static class GameSettings
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern int WT_PrefersReducedMotion();
#else
        static int WT_PrefersReducedMotion() { return -1; }
#endif

        static SaveStore s_Store;
        static SettingsData s_Session = new SettingsData();

        /// <summary>Raised after any setting changes or a save is bound.</summary>
        public static event Action Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { s_Store = null; s_Session = new SettingsData(); Changed = null; }

        static SettingsData Data { get { return s_Store != null && s_Store.Blob != null ? s_Store.Blob.Settings : s_Session; } }

        /// <summary>Uses this save from now on (Boot.Store), and applies its settings. Null keeps session-only defaults.</summary>
        public static void Bind(SaveStore store)
        {
            s_Store = store;
            Apply();
        }

        /// <summary>settings.sound, the remembered mute toggle.</summary>
        public static bool Sound
        {
            get { return Data.Sound; }
            set
            {
                if (s_Store != null && s_Store.Blob != null) ProgressRules.SetSound(s_Store.Blob, value);
                else s_Session.Sound = value;
                Commit();
                // main.js: turning sound back on plays a tap so she hears it worked.
                if (value) { Sfx.Unlock(); Sfx.Play(SfxId.Tap); }
            }
        }

        /// <summary>
        /// Phase 10A: the music and ambience slider (the birds and the guitar), 0 to 1 in steps of 0.1. 0.4 until she moves it. An old save with sound off reads as 0 on both sliders until she moves one.
        /// </summary>
        public static float Ambience
        {
            get { return !Data.Sound ? 0f : (Data.Ambience ?? Mathf.RoundToInt(Sfx.DefaultAmbience * 100f)) / 100f; }
            set { SetSlider(true, value); }
        }

        /// <summary>Phase 10A: the effects slider (footsteps, taps, cues, applause), 0 to 1 in steps of 0.1. 1 until she moves it.</summary>
        public static float Effects
        {
            get { return !Data.Sound ? 0f : (Data.Effects ?? Mathf.RoundToInt(Sfx.DefaultEffects * 100f)) / 100f; }
            set { SetSlider(false, value); }
        }

        static void SetSlider(bool ambience, float value)
        {
            int percent = Mathf.Clamp(Mathf.RoundToInt(value * 10f) * 10, 0, 100);
            SettingsData d = Data;
            if (!d.Sound)
            {
                // sound was off (an old save): turn it on, but the slider she did not touch stays off, as she saw it
                d.Sound = true;
                d.Ambience = 0; d.Effects = 0;
            }
            if (s_Store != null && s_Store.Blob != null)
            {
                if (ambience) ProgressRules.SetAmbience(s_Store.Blob, percent); else ProgressRules.SetEffects(s_Store.Blob, percent);
            }
            else if (ambience) s_Session.Ambience = percent;
            else s_Session.Effects = percent;
            Commit();
        }

        /// <summary>settings.motion.</summary>
        public static MotionMode Motion
        {
            get { return MotionModes.Parse(Data.Motion); }
            set
            {
                string s = MotionModes.ToSave(value);
                if (s_Store != null && s_Store.Blob != null) ProgressRules.SetMotion(s_Store.Blob, s);
                else s_Session.Motion = s;
                Commit();
            }
        }

        /// <summary>
        /// Stage 12X gremlins: the calm-session switch (the sound and settings card). True = the ornament thieves and every later gremlin stay away and the Christmas tree is fully lit.
        /// Saved with her progress (settings.gremlinsOff, written only when true).
        /// </summary>
        public static bool GremlinsOff
        {
            get { return Data.GremlinsOff; }
            set { Data.GremlinsOff = value; Commit(); }
        }

        /// <summary>
        /// Stage CAM360D: the orbit and zoom camera switch (the sound and settings card). Off until she turns it on; saved with her progress (settings.orbitCamera, written only when true).
        /// <see cref="OrbitAvailable"/> is set by the camera code when the build carries it: the card shows the row only then, so a build without it looks exactly as before.
        /// </summary>
        public static bool OrbitCamera
        {
            get { return Data.OrbitCamera; }
            set { Data.OrbitCamera = value; Commit(); }
        }

        /// <summary>Stage CAM360E: the look-around camera: 0 off (the old fixed view), 1 follow (the default), 2 free (turn it by hand, no automatic swing). Saved as settings.lookCam ("follow" or "free"; CAM360K FALLBACK: off is the absence of the key).</summary>
        public static int LookCam
        {
            get { string s = Data.LookCam; return s == "follow" ? 1 : s == "free" ? 2 : 0; }   // CAM360K FALLBACK: the look-around camera is OPTIONAL and OFF unless she turns it on (the absence of the key is off)
            set { Data.LookCam = value == 0 ? null : value == 2 ? "free" : "follow"; Commit(); }
        }

        /// <summary>Stage CAM360D: she has seen the one-time orbit camera hint (settings.orbitHintSeen).</summary>
        public static bool OrbitHintSeen
        {
            get { return Data.OrbitHintSeen; }
            set { if (Data.OrbitHintSeen == value) return; Data.OrbitHintSeen = value; Commit(); }
        }

        /// <summary>Stage CAM360D: true when this build and page carry the orbit camera (set by Cam360). Not saved.</summary>
        public static bool OrbitAvailable;

        /// <summary>Stage CAM360D: counts the presses of "reset view" in the card; the camera compares it to the last it saw. Not saved.</summary>
        public static int ViewResets;

        /// <summary>What the browser asks for: true, false, or null when it can't tell (always null outside the web player).</summary>
        public static bool? DevicePrefersReducedMotion
        {
            get
            {
                int v;
                try { v = WT_PrefersReducedMotion(); }
                catch (Exception) { v = -1; }
                return v < 0 ? (bool?)null : v == 1;
            }
        }

        /// <summary>True when motion is reduced right now.</summary>
        public static bool ReducedMotion { get { return MotionModes.IsReduced(Motion, DevicePrefersReducedMotion); } }

        /// <summary>The equipped theme id ("tour-pink" or "peach-navy").</summary>
        public static string ThemeId
        {
            get
            {
                if (s_Store == null || s_Store.Blob == null) return Palettes.TourPinkId;
                try { return MetaRules.GetLook(s_Store.Blob).Theme; }
                catch (Exception) { return Palettes.TourPinkId; }
            }
        }

        /// <summary>
        /// Pushes the current settings into sound, motion and theme. Call after equipping a theme backstage (phase 5),
        /// and when the window regains focus if the device setting might have changed.
        /// </summary>
        public static void Apply()
        {
            Sfx.Enabled = Sound;
            Sfx.AmbienceVolume = Ambience;
            Sfx.EffectsVolume = Effects;
            MotionPrefs.Reduced = ReducedMotion;
            LookArt.Apply(s_Store != null ? s_Store.Blob : null);
            Theme.Use(ThemeId);
            Changed?.Invoke();
        }

        static void Commit()
        {
            if (s_Store != null && s_Store.Blob != null && s_Store.Persistent && !s_Store.Save())
                Debug.LogWarning("[save] settings could not be written");
            Apply();
        }
    }
}
