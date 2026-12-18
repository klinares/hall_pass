using System;
using UnityEngine;

namespace WorldTour.World.Steam15
{
    /// <summary>
    /// STEAM15M4: the airship's loop over Brasswick, as pure geometry (no scene objects; the edit-mode tests check it): nine control points (x, altitude, z) joined by a closed smooth curve that starts and ends at the dock beside the mooring mast, rises to 18 m over the roofs of the town (the tallest roofs are about 13 m)
    /// and comes back; the brass tokens along it (8, in three lanes across the path); the hit rule of a token; the steering of the autopilot the tests use. All sampled once into a table, so asking for a point is a table read.
    /// </summary>
    public static class Steam15AirshipPath
    {
        /// <summary>x, altitude, z: the dock (east of the deck, level with its far side), south along the east side, over the square and the factory yard to the west, north over the station hall, and home.</summary>
        public static readonly Vector3[] Control =
        {
            new Vector3(60f, 8.5f, 56f), new Vector3(62f, 12f, 40f), new Vector3(52f, 17f, 20f), new Vector3(36f, 18f, 6f), new Vector3(18f, 18f, -4f),
            new Vector3(2f, 18f, 8f), new Vector3(10f, 18f, 30f), new Vector3(22f, 18f, 48f), new Vector3(40f, 14f, 60f)
        };
        public const int PerSegment = 40;
        public const float LaneWidth = 2.5f, MaxLateral = 3.4f, SteerSpeed = 6f;
        public static readonly float[] TokenAt = { 0.10f, 0.18f, 0.27f, 0.38f, 0.50f, 0.62f, 0.74f, 0.86f };   // fractions of the loop
        public static readonly int[] TokenLane = { -1, 1, 0, -1, 1, 0, -1, 1 };                                   // -1 left, 0 centre, 1 right of the path

        static Vector3[] s_Pos; static float[] s_Cum; static float s_Len;

        static void Build()
        {
            if (s_Pos != null) return;
            int n = Control.Length, total = n * PerSegment; var pos = new Vector3[total + 1]; var cum = new float[total + 1];
            for (int i = 0; i < total; i++)
            {
                int seg = i / PerSegment; float t = (i % PerSegment) / (float)PerSegment;
                Vector3 p0 = Control[(seg + n - 1) % n], p1 = Control[seg], p2 = Control[(seg + 1) % n], p3 = Control[(seg + 2) % n];
                pos[i] = 0.5f * (2f * p1 + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t * t + (-p0 + 3f * p1 - 3f * p2 + p3) * t * t * t);
            }
            pos[total] = pos[0];
            for (int i = 1; i <= total; i++) cum[i] = cum[i - 1] + Vector3.Distance(pos[i - 1], pos[i]);
            s_Pos = pos; s_Cum = cum; s_Len = cum[total];
        }

        /// <summary>The loop's length in metres.</summary>
        public static float Length { get { Build(); return s_Len; } }

        /// <summary>The point at distance s along the loop (wraps) and the unit direction of travel (flat: the way she is heading over the ground).</summary>
        public static void At(float s, out Vector3 pos, out Vector3 fwd)
        {
            Build(); float L = s_Len; s = ((s % L) + L) % L;
            int lo = 0, hi = s_Cum.Length - 1;
            while (hi - lo > 1) { int mid = (lo + hi) >> 1; if (s_Cum[mid] <= s) lo = mid; else hi = mid; }
            float seg = Mathf.Max(0.0001f, s_Cum[hi] - s_Cum[lo]), u = (s - s_Cum[lo]) / seg;
            pos = Vector3.Lerp(s_Pos[lo], s_Pos[hi], u);
            Vector3 d = s_Pos[hi] - s_Pos[lo]; fwd = d.sqrMagnitude < 1e-8f ? Vector3.forward : d.normalized;
        }

        /// <summary>The unit vector to the right of the direction of travel, flat (steering moves her along it).</summary>
        public static Vector3 Right(Vector3 fwd) { var r = new Vector3(fwd.z, 0f, -fwd.x); return r.sqrMagnitude < 1e-8f ? Vector3.right : r.normalized; }

        /// <summary>The ship's position for a distance along the loop and a lateral offset to the right.</summary>
        public static Vector3 Ship(float s, float lateral, out Vector3 fwd) { Vector3 p; At(s, out p, out fwd); return p + Right(fwd) * lateral; }

        public static float TokenS(int i) { return TokenAt[i] * Length; }
        public static float TokenLat(int i) { return TokenLane[i] * LaneWidth; }

        /// <summary>The shortest distance between two places along the closed loop.</summary>
        public static float Gap(float a, float b) { float L = Length, d = Mathf.Abs(a - b) % L; return Mathf.Min(d, L - d); }

        /// <summary>A token is collected when the ship passes within the along-path reach and the sideways reach of it; calm mode is wider (the tokens are bigger).</summary>
        public static bool Hit(float s, float lat, int token, bool calm)
        {
            return Gap(s, TokenS(token)) <= (calm ? 1.7f : 1.2f) && Mathf.Abs(lat - TokenLat(token)) <= (calm ? 1.7f : 1.2f);
        }

        /// <summary>What an autopilot steers to: the lane of the next token still to collect within 24 m ahead, otherwise the middle. (The tests fly with it; a child never needs it.)</summary>
        public static float AutoTarget(float s, bool[] collected)
        {
            float best = 24f, lat = 0f;
            for (int i = 0; i < TokenAt.Length; i++)
            {
                if (collected != null && collected[i]) continue;
                float ahead = TokenS(i) - s; if (ahead < -2f) ahead += Length;
                if (ahead >= -2f && ahead < best) { best = ahead; lat = TokenLat(i); }
            }
            return lat;
        }

        /// <summary>One step of steering: the lateral offset moves towards a target at most <see cref="SteerSpeed"/> metres a second and stays within <see cref="MaxLateral"/>.</summary>
        public static float Steer(float lat, float target, float dt) { return Mathf.Clamp(Mathf.MoveTowards(lat, target, SteerSpeed * dt), -MaxLateral, MaxLateral); }

        /// <summary>The same step for a key held down: -1 left, +1 right.</summary>
        public static float SteerKey(float lat, float dir, float dt) { return Mathf.Clamp(lat + dir * SteerSpeed * dt, -MaxLateral, MaxLateral); }
    }
}
