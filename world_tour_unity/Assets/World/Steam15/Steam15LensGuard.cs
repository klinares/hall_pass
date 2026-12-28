using System;
using UnityEngine;

namespace WorldTour.World.Steam15
{
    /// <summary>
    /// ART-G item 6: Brasswick has no wall map for the play camera, so with her back to a building the lens sat inside its bricks. The walk mask says where she can walk;
    /// a stretch of at least <see cref="WallRun"/> m off the mask behind her is taken for a wall, and the lens is kept in front of it, raised to keep looking over her.
    /// Shorter gaps (a bench, a post, a desk) are ignored. A few array reads a frame, nothing allocated.
    /// </summary>
    public static class Steam15LensGuard
    {
        /// <summary>Switch: false = the camera of before.</summary>
        public static bool Enabled = true;
        public const float Step = 0.25f, WallRun = 1.5f, Past = 0.1f, MinBack = 0.8f, RaiseMax = 1.8f;
        /// <summary>Metres a second the lens comes in and goes out. In is 5: at 10 the view tipped down at 199 degrees a second when she walked along a wall (BUILD37).</summary>
        public const float InSpeed = 5f, OutSpeed = 3f;

        /// <summary>How far south of <paramref name="her"/> the lens may stand (up to <paramref name="back"/>; a larger number means no wall there). Pure.</summary>
        public static float Allowed(Func<float, float, bool> open, Vector3 her, float back)
        {
            int n = Mathf.CeilToInt((back + WallRun) / Step), run = 0;
            for (int i = 1; i <= n; i++)
            {
                if (open(her.x, her.z - i * Step)) { run = 0; continue; }
                if (++run * Step >= WallRun) return (i - run) * Step + Past;
            }
            return back + WallRun;
        }

        /// <summary>The follow offset with the lens no farther back than <paramref name="allowed"/>: the same slant distance where it can, so it rises as it comes in. Pure.</summary>
        public static Vector3 Offset(Vector3 off, float allowed)
        {
            float back = -off.z;
            if (back <= 0f || allowed >= back) return off;
            float d = Mathf.Max(allowed, Mathf.Min(MinBack, back));
            float h = Mathf.Min(Mathf.Sqrt(Mathf.Max(0f, off.y * off.y + back * back - d * d)), off.y + RaiseMax);
            return new Vector3(off.x * d / back, Mathf.Max(off.y, h), -d);
        }

        static FollowCamera s_Follow;
        static Func<Vector3, Vector3, Vector3> s_Hook;

        public static void Attach(FollowCamera follow, Func<float, float, bool> open)
        {
            if (!Enabled || follow == null || follow.OffsetGuard != null) return;
            float d = -1f; Vector3 last = Vector3.zero;
            s_Hook = (her, off) =>
            {
                float back = -off.z;
                if (!Enabled || back <= 0f) return off;
                float want = Mathf.Min(Allowed(open, her, back), back);
                if (d < 0f || (her - last).sqrMagnitude > 9f) d = want;
                else d = Mathf.MoveTowards(d, want, (want < d ? InSpeed : OutSpeed) * Time.deltaTime);   // quick in, slow out: no bob at an alley mouth
                last = her;
                return Offset(off, d);
            };
            follow.OffsetGuard = s_Hook; s_Follow = follow;
        }

        public static void Detach()
        {
            if (s_Follow != null && s_Follow.OffsetGuard == s_Hook) s_Follow.OffsetGuard = null;
            s_Follow = null; s_Hook = null;
        }
    }
}
