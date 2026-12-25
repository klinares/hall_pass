using System;
using UnityEngine;

namespace WorldTour.World.Bake22.Bench
{
    public enum Grip { None, Began, Held, Ended, Cancelled }

    /// <summary>One gesture at a time. It starts only on a fresh press, so a finger already down (or a second finger) never starts or restarts one.
    /// A release, a lifted finger with no release event, or a lost focus all end it.</summary>
    public sealed class Gesture
    {
        /// <summary>Most movement counted in one frame, in bench metres: a jump to a second finger adds at most this much.</summary>
        public const float MaxStep = 0.3f;
        public bool Active;
        public Vector2 Start, Last, Delta;
        public float Travel, Seconds;

        public Grip Feed(bool down, bool pressed, bool released, Vector2 pos, float dt)
        {
            Delta = Vector2.zero;
            if (!Active)
            {
                if (!pressed) return Grip.None;
                Active = true; Start = Last = pos; Travel = 0f; Seconds = 0f;
                return Grip.Began;   // a tap that presses and releases in one frame ends on the next
            }
            Seconds += dt;
            Vector2 d = pos - Last;
            float m = d.magnitude;
            if (m > MaxStep) d *= MaxStep / m;
            Delta = d; Travel += d.magnitude; Last = pos;
            if (released || !down) { Active = false; return Grip.Ended; }
            return Grip.Held;
        }

        /// <summary>Focus lost or step cancelled. True when a gesture was dropped.</summary>
        public bool Abort() { bool was = Active; Active = false; Delta = Vector2.zero; return was; }

        public bool IsTap { get { return Travel < 0.05f && Seconds < 0.6f; } }
    }

    /// <summary>A whole-number fraction.</summary>
    public struct Frac
    {
        public int Num, Den;
        public Frac(int num, int den) { if (den == 0) den = 1; if (den < 0) { num = -num; den = -den; } int g = Gcd(Math.Abs(num), den); Num = num / g; Den = den / g; }
        public static int Gcd(int a, int b) { while (b != 0) { int t = a % b; a = b; b = t; } return a == 0 ? 1 : a; }
        public static int Lcm(int a, int b) { return a / Gcd(a, b) * b; }
        public float Value { get { return (float)Num / Den; } }
        /// <summary>"0", "3/4", "1 1/4", "250".</summary>
        public string Plain()
        {
            if (Den == 1) return Num.ToString();
            int whole = Num / Den, rest = Math.Abs(Num % Den);
            return whole == 0 ? rest + "/" + Den : whole + " " + rest + "/" + Den;
        }
        /// <summary>The same with the fraction stacked (TextMeshPro rich text).</summary>
        public string Rich()
        {
            if (Den == 1) return Num.ToString();
            int whole = Num / Den, rest = Math.Abs(Num % Den);
            string f = "<sup>" + rest + "</sup>/<sub>" + Den + "</sub>";
            return whole == 0 ? f : whole + " " + f;
        }
    }

    /// <summary>Stars for each step: 1, 2 or 3. Never 0.</summary>
    public static class BenchStars
    {
        public static int Measure(int overshoots) { return overshoots <= 0 ? 3 : overshoots <= 2 ? 2 : 1; }
        public static int Cut(float worstError) { return worstError <= 0.12f ? 3 : worstError <= 0.30f ? 2 : 1; }
        /// <summary>Bake level 1 = golden.</summary>
        public static int Bake(float level) { return level >= 0.85f && level <= 1.15f ? 3 : level >= 0.6f ? 2 : 1; }
        /// <summary>Free choice always counts as good; adding something of her own is lovely.</summary>
        public static int Decorate(int toppings) { return toppings > 0 ? 3 : 2; }
    }

    public static class CutMath
    {
        /// <summary>A line counts when it goes at least this share of the way across the dough (sloppy lines are fine).</summary>
        public const float LeastAcross = 0.4f;
        /// <summary>Snap reach, as a share of one piece.</summary>
        public const float SnapShare = 0.18f;
        /// <summary>A tap this near a cut (share of a piece) takes it back.</summary>
        public const float TakeBackShare = 0.3f;

        /// <summary>Where a drag from a to b crosses the dough's middle line. Dough spans x -w/2..w/2, z -d/2..d/2. Returns 0..1 along the width, or -1 when it is not a cut.</summary>
        public static float Across(Vector2 a, Vector2 b, float w, float d)
        {
            float dz = b.y - a.y;
            if (Mathf.Abs(dz) < d * LeastAcross) return -1f;
            float lo = Mathf.Max(Mathf.Min(a.y, b.y), -d * 0.5f), hi = Mathf.Min(Mathf.Max(a.y, b.y), d * 0.5f);
            if (hi - lo < d * LeastAcross * 0.5f) return -1f;   // it went past the dough, not across it
            float zm = (lo + hi) * 0.5f;
            float x = a.x + (b.x - a.x) * ((zm - a.y) / dz);
            float u = x / w + 0.5f;
            return u > 0.03f && u < 0.97f ? u : -1f;
        }

        /// <summary>The nearest equal-share line when it is within reach, otherwise u as she drew it.</summary>
        public static float Snap(float u, int pieces)
        {
            if (pieces < 2) return u;
            float k = Mathf.Clamp(Mathf.Round(u * pieces), 1f, pieces - 1f);
            float ideal = k / pieces;
            return Mathf.Abs(u - ideal) <= SnapShare / pieces ? ideal : u;
        }

        /// <summary>Sizes of the pieces (shares of the whole) from sorted cuts. sizes must hold count+1.</summary>
        public static void Sizes(float[] sortedCuts, int count, float[] sizes)
        {
            float prev = 0f;
            for (int i = 0; i < count; i++) { sizes[i] = sortedCuts[i] - prev; prev = sortedCuts[i]; }
            sizes[count] = 1f - prev;
        }

        /// <summary>The worst piece's difference from an equal share, as a share of an equal piece.</summary>
        public static float WorstError(float[] sizes, int pieces)
        {
            float fair = 1f / Mathf.Max(1, pieces), worst = 0f;
            for (int i = 0; i < pieces; i++) worst = Mathf.Max(worst, Mathf.Abs(sizes[i] - fair) / fair);
            return worst;
        }

        public static bool LooksEqual(float size, int pieces) { return Mathf.Abs(size * pieces - 1f) <= 0.12f; }
    }

    /// <summary>Screen layout in reference units (1194 x 834, grown to fit any screen). One unit is at least one point on the iPad.</summary>
    public static class BenchLayout
    {
        public const float RefW = 1194f, RefH = 834f, Button = 92f, MinTouch = 44f;
        public static float Scale(float screenW, float screenH) { float s = Mathf.Min(screenW / RefW, screenH / RefH); return s > 0.0001f ? s : 1f; }
        /// <summary>Screen pixels to canvas units, origin at the middle of the bottom edge.</summary>
        public static Vector2 ToUnits(Vector2 screen, float screenW, float screenH)
        {
            float s = Scale(screenW, screenH);
            return new Vector2((screen.x - screenW * 0.5f) / s, screen.y / s);
        }
        /// <summary>x of button i of n in a centred row.</summary>
        public static float RowX(int i, int n, float pitch) { return (i - (n - 1) * 0.5f) * pitch; }
    }
}
