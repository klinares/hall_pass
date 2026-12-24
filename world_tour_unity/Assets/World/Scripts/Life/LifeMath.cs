using UnityEngine;

namespace WorldTour.World
{
    /// <summary>LIFE1: the small sums behind the movement, kept pure for the edit-mode tests.</summary>
    public static class LifeMath
    {
        /// <summary>0 at both ends of a move, 1 through its middle (u from 0 to 1).</summary>
        public static float Envelope(float u)
        {
            if (u <= 0f || u >= 1f) return 0f;
            float k = Mathf.Clamp01(Mathf.Min(u, 1f - u) / 0.3f);
            return k * k * (3f - 2f * k);
        }

        /// <summary>The animator's speed value on its way to the real one.</summary>
        public static float Ramp(float shown, float real, float up, float down, float dt)
        {
            return Mathf.MoveTowards(shown, real, (real > shown ? up : down) * dt);
        }

        /// <summary>
        /// Radians a second for a leg swinging <paramref name="ampDeg"/> either way, so the paw on the ground goes back as fast as the dog goes forward
        /// (on the ground for half a cycle, covering 2 L sin A). Capped at <paramref name="max"/>.
        /// </summary>
        public static float GaitRate(float speed, float legLength, float ampDeg, float max)
        {
            float reach = 2f * Mathf.Max(0.02f, legLength) * Mathf.Sin(Mathf.Max(4f, ampDeg) * Mathf.Deg2Rad);
            return Mathf.Min(max, Mathf.PI * Mathf.Max(0f, speed) / reach);
        }

        /// <summary>How far the head turns (x: right is positive) and dips (y: down is positive) to look from <paramref name="eye"/> at a point; false when it is too far round.</summary>
        public static bool Look(Vector3 forward, Vector3 eye, Vector3 point, float maxTurnBody, float maxYaw, float maxPitch, out Vector2 look)
        {
            look = Vector2.zero;
            Vector3 to = point - eye;
            float flat = Mathf.Sqrt(to.x * to.x + to.z * to.z);
            if (flat < 0.15f) return false;
            float yaw = Vector3.SignedAngle(new Vector3(forward.x, 0f, forward.z), new Vector3(to.x, 0f, to.z), Vector3.up);
            if (Mathf.Abs(yaw) > maxTurnBody) return false;
            float pitch = -Mathf.Atan2(to.y, flat) * Mathf.Rad2Deg;
            look = new Vector2(Mathf.Clamp(yaw, -maxYaw, maxYaw), Mathf.Clamp(pitch, -maxPitch, maxPitch));
            return true;
        }
    }
}
