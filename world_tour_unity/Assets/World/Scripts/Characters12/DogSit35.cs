using UnityEngine;

namespace WorldTour.World.Characters12
{
    /// <summary>
    /// POL35: how far Bellatrix tips back to sit. With the fixed 34 degrees her rump did not reach the floor, so the whole body was also dropped: her shoulders
    /// came down with it and her straight front legs buckled into an S. Tipping far enough for the rump to reach the floor keeps her shoulders at their height.
    /// Off: <see cref="On"/> = false (read once, when she is first posed).
    /// </summary>
    public static class DogSit35
    {
        public static bool On = true;
        public const float Most = 46f;

        /// <param name="was">the fixed pitch (degrees)</param>
        /// <param name="pivot">the point she tips round (her shoulders), root space; her nose is toward -z</param>
        /// <param name="rump">the point that must reach the floor</param>
        /// <param name="rumpY">the height the rump ends at</param>
        public static float Degrees(float was, Vector3 pivot, Vector3 rump, float rumpY)
        {
            if (!On) return was;
            float dy = rump.y - pivot.y, dz = rump.z - pivot.z, r = Mathf.Sqrt(dy * dy + dz * dz);
            if (r < 1e-4f) return was;
            // after a pitch of a: y = pivot.y + dy cos a - dz sin a = pivot.y + r cos(a + phi)
            float a = (Mathf.Acos(Mathf.Clamp((rumpY - pivot.y) / r, -1f, 1f)) - Mathf.Atan2(dz, dy)) * Mathf.Rad2Deg;
            return Mathf.Clamp(a, was, Mathf.Max(was, Most));
        }
    }
}
