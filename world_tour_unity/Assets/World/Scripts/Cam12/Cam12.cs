using System;
using System.Globalization;
using UnityEngine;

namespace WorldTour.World
{
    /// <summary>
    /// Phase 12 (CAM12, advisor point 2): the closer, lower play camera. One place for the numbers; <see cref="FollowCamera"/> asks <see cref="Cam12"/> for the
    /// settings of its scene when <see cref="On"/> and otherwise does exactly what it always did. The scene files are not touched: the live scene's own
    /// offset (height, distance) is scaled here (ky for the height, kz for the distance), so each place keeps its own camera numbers as the base.
    /// Test page only: ?wt_cam12=off turns it off in an "on" build (before shots), ?wt_cam12=ky:kz:tilt:clear:run:lead:fov overrides every place (tuning).
    /// </summary>
    public static class Cam12
    {
        /// <summary>The numbers for one kind of place.</summary>
        public struct Preset
        {
            public string name;
            public float ky, kz;       // scale of the scene's offset: height, distance behind her
            public float tilt;         // degrees the view is tilted back up (replaces FollowCamera.tiltUp)
            public float clear;        // scale of FollowCamera.clearRadius (the fade tube)
            public float run;          // how much farther the lens sits while she moves at full speed (1.15 = 15 % farther)
            public float lead;         // scale of FollowCamera.lead
            public float smooth;       // glide time, seconds
        }

        // she is 1.5 m; at the 44 to 45 degree lens her height over the frame is 1.5 / (2 d tan(fov / 2)): venues d 5.8 = 0.32 standing, 0.29 at full speed; wide places d 6.4; the hub d 6.6 (0.25 at full speed); rooms d 5.9.
        static readonly Preset Venue = new Preset { name = "venue", ky = 0.37f, kz = 0.46f, tilt = 11f, clear = 1f, run = 1.1f, lead = 0.8f, smooth = 0.42f };
        static readonly Preset Wide = new Preset { name = "wide", ky = 0.41f, kz = 0.51f, tilt = 10f, clear = 1f, run = 1.1f, lead = 0.8f, smooth = 0.5f };
        static readonly Preset Hub = new Preset { name = "hub", ky = 0.385f, kz = 0.40f, tilt = 9f, clear = 0.55f, run = 1.1f, lead = 0.8f, smooth = 0.5f };
        static readonly Preset Room = new Preset { name = "room", ky = 0.45f, kz = 0.55f, tilt = 11f, clear = 1f, run = 1.05f, lead = 0.8f, smooth = 0.42f };

        static Cam12Set s_Set;
        static bool s_Read;
        static bool s_TestOff;
        static bool s_HasOverride;
        static Preset s_Override;
        static float s_FovOverride;
        static bool s_NoGuard;

        /// <summary>True when this build carries the switch asset (and the test page has not turned it off).</summary>
        public static bool On { get { Read(); return s_Set != null && !s_TestOff; } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Hook()
        {
            if (s_Set == null && !Application.isEditor)   // the preloaded set, if its OnEnable came before this class was ready
                foreach (Cam12Set x in Resources.FindObjectsOfTypeAll<Cam12Set>()) { Use(x); break; }
        }

        public static void Use(Cam12Set set) { if (set != null) s_Set = set; }

        static void Read()
        {
            if (s_Read) return;
            s_Read = true;
            string url = Application.absoluteURL ?? "";
            int at = url.IndexOf("wt_cam12=", StringComparison.OrdinalIgnoreCase);
            if (url.IndexOf("wt_test", StringComparison.OrdinalIgnoreCase) >= 0 && url.IndexOf("wt_cam12guard=off", StringComparison.OrdinalIgnoreCase) >= 0) s_NoGuard = true;
            if (at < 0 || url.IndexOf("wt_test", StringComparison.OrdinalIgnoreCase) < 0) return;
            string v = url.Substring(at + 9);
            int end = v.IndexOfAny(new[] { '&', '#' });
            if (end >= 0) v = v.Substring(0, end);
            if (v == "off") { s_TestOff = true; return; }
            string[] p = v.Split(':');
            var o = Venue; o.name = "override";
            float f;
            if (p.Length > 0 && Parse(p[0], out f)) o.ky = f;
            if (p.Length > 1 && Parse(p[1], out f)) o.kz = f;
            if (p.Length > 2 && Parse(p[2], out f)) o.tilt = f;
            if (p.Length > 3 && Parse(p[3], out f)) o.clear = f;
            if (p.Length > 4 && Parse(p[4], out f)) o.run = f;
            if (p.Length > 5 && Parse(p[5], out f)) o.lead = f;
            if (p.Length > 6 && Parse(p[6], out f)) s_FovOverride = f;
            s_Override = o; s_HasOverride = true;
        }

        static bool Parse(string s, out float f) { return float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out f); }

        /// <summary>The wardrobe's fade twins (null with Cam12 off).</summary>
        public static FadeBank TrunkBank { get { Read(); return s_Set != null ? s_Set.trunkBank : null; } }

        /// <summary>The wall map of a scene (CAM12FIX), or null (not measured, or the test page turned the guard off with ?wt_cam12guard=off).</summary>
        public static Cam12Set.ClearGrid Grid(string scene)
        {
            Read();
            if (s_Set == null || s_NoGuard) return null;
            return s_Set.GridFor(scene);
        }

        /// <summary>The lens' vertical field of view the test page asked for (0 = leave the scene's).</summary>
        public static float FovOverride { get { Read(); return s_FovOverride; } }

        /// <summary>The numbers for a scene (by its name: Hub12, Place_Arena12, Interior12_Music, Home ...).</summary>
        public static Preset For(string scene)
        {
            Read();
            if (s_HasOverride) return s_Override;
            string s = scene ?? "";
            if (s.StartsWith("Hub")) return Hub;
            if (s.StartsWith("Place_Arena") || s.StartsWith("Place_Festival")) return Wide;
            if (s.StartsWith("Interior") || s.StartsWith("Home")) return Room;
            return Venue;
        }

        /// <summary>The scene's offset with the preset's scale, and the move factor (0 standing, 1 at full speed) mixing in the run pull-back.</summary>
        public static Vector3 Scale(Vector3 offset, Preset p, float move)
        {
            float k = Mathf.Lerp(1f, p.run, Mathf.Clamp01(move));
            return new Vector3(offset.x, offset.y * p.ky * k, offset.z * p.kz * k);
        }
    }
}
