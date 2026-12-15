using UnityEngine;

namespace WorldTour.World
{
    /// <summary>
    /// Stage CAM360E: when the lens turns round behind her by itself (follow mode). A pure rule so the edit-mode tests can run it with no scene: <see cref="Step"/> returns how many degrees the wanted
    /// view yaw moves this frame. The turn starts only after she has walked the same way for a moment (0.4 s; 1 s when she walks toward the lens, so a step back never swings the view round),
    /// never while she has just turned the view by hand (it holds <see cref="HoldSeconds"/>), speeds up gently to a capped rate, and slows to a stop on the spot behind her.
    /// </summary>
    public static class Cam360Follow
    {
        public const float HoldSeconds = 4f;      // after turning the view by hand, how long it stays as she left it
        public const float SteadyNear = 0.9f;     // seconds walking the same way before a swing starts
        public const float SteadyFlip = 1.2f;     // the same when she walks toward the lens (more than FlipAngle round)
        public const float FlipAngle = 120f;
        public const float StartAngle = 22f;      // no swing for a view less than this far from behind her (small sidesteps)
        public const float StopAngle = 0.8f;
        public const float MaxRate = 100f;        // degrees per second, the cap
        public const float MinRate = 14f;
        public const float Accel = 220f;          // degrees per second per second: the turn eases in
        public const float HeadTol = 25f;         // heading changes under this still count as walking the same way

        public sealed class State
        {
            public float RefHeading, Steady, Idle = 99f, Omega;
            public bool Swinging, HasRef;
            public void Reset() { RefHeading = 0f; Steady = 0f; Idle = 99f; Omega = 0f; Swinging = false; HasRef = false; }
        }

        // ---------- CAM360H: is she walking, for the follow? ----------
        // The old test was one frame's step (PlayerController.planarSpeed > 0.3 m/s). A push-out that does not settle (she stands in a notch, at a kerb or a prop) moves her a few
        // millimetres to and fro every frame: 5 mm a frame at 60 fps already reads 0.3 m/s, so the follow counted her as walking while she stood and swung the view round
        // (world_cam360 traces: yaw 0 -> 117 in the 1.6 s before a walk, 0 -> 53 before the sidestep). Now: she is steering (a walking key held or a click walk on) and her
        // flat velocity, smoothed over about 0.15 s, is over 0.3 m/s. A to-and-fro jitter averages out; a real walk (about 5 m/s) counts within a frame or two.
        public const float WalkSpeed = 0.3f;      // m/s
        public const float GaitTau = 0.15f;       // seconds, the smoothing of her velocity
        public const float JumpSpeed = 25f;       // faster than this between two frames: she was put on a new spot, not walked

        public sealed class Gait
        {
            public Vector3 Prev, Vel;
            public bool Has;
            public void Reset() { Has = false; Vel = Vector3.zero; }
            public float Speed { get { return Vel.magnitude; } }
        }

        /// <summary>True while she walks by her own steering. <paramref name="pos"/>: where she is now; <paramref name="steering"/>: a walking key is held or a click walk is on.</summary>
        public static bool Walking(Gait g, Vector3 pos, float dt, bool steering)
        {
            pos.y = 0f;
            if (!g.Has) { g.Prev = pos; g.Vel = Vector3.zero; g.Has = true; return false; }
            if (dt > 0f)
            {
                Vector3 v = (pos - g.Prev) / dt;
                g.Prev = pos;
                if (v.magnitude > JumpSpeed) g.Vel = Vector3.zero;
                else g.Vel = Vector3.Lerp(g.Vel, v, 1f - Mathf.Exp(-dt / GaitTau));
            }
            return steering && g.Vel.magnitude > WalkSpeed;
        }

        /// <summary>The change to the wanted yaw this frame, in degrees. <paramref name="behind"/> is the yaw that puts the lens right behind her; <paramref name="orbitInput"/>: she turned the view by hand this frame.</summary>
        public static float Step(State s, float dt, bool walking, float heading, float yaw, float behind, bool orbitInput)
        {
            if (orbitInput) { s.Idle = 0f; s.Swinging = false; s.Omega = 0f; } else s.Idle += dt;
            if (!walking)
            {
                s.Steady = 0f; s.HasRef = false; s.Swinging = false; s.Omega = Mathf.MoveTowards(s.Omega, 0f, Accel * dt);
                return 0f;
            }
            if (!s.HasRef || Mathf.Abs(Mathf.DeltaAngle(heading, s.RefHeading)) > HeadTol) { s.RefHeading = heading; s.HasRef = true; s.Steady = 0f; }
            else s.Steady += dt;
            float diff = Mathf.DeltaAngle(yaw, behind), ad = Mathf.Abs(diff);
            if (!s.Swinging)
            {
                float need = ad > FlipAngle ? SteadyFlip : SteadyNear;
                if (s.Idle >= HoldSeconds && ad > StartAngle && s.Steady >= need) s.Swinging = true;
            }
            else if (ad < StopAngle) s.Swinging = false;
            float want = s.Swinging ? Mathf.Clamp(8f + ad * 1.4f, MinRate, MaxRate) : 0f;
            s.Omega = Mathf.MoveTowards(s.Omega, want, Accel * dt);
            float max = s.Omega * dt;
            return Mathf.Clamp(diff, -max, max);
        }
    }
}
