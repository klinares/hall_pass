using UnityEngine;

namespace WorldTour.World.Characters12
{
    /// <summary>Phase 12.1 r4 (CHAR12d): the two-bone reach used by the calm walk (people's legs) and Bellatrix's trot and sit.</summary>
    public static class Ik12
    {
        /// <summary>Turns <paramref name="a"/> and <paramref name="b"/> so <paramref name="c"/> reaches <paramref name="target"/>, the middle joint bending toward
        /// <paramref name="hint"/>; blended by <paramref name="w"/> (0 = as it was).</summary>
        public static void TwoBone(Transform a, Transform b, Transform c, Vector3 target, Vector3 hint, float w)
        {
            if (w <= 0f) return;
            Vector3 pa = a.position, pb = b.position, pc = c.position;
            float lab = (pb - pa).magnitude, lbc = (pc - pb).magnitude;
            if (lab < 1e-5f || lbc < 1e-5f) return;
            Vector3 to = target - pa;
            if (to.sqrMagnitude < 1e-10f) return;
            float lat = Mathf.Clamp(to.magnitude, Mathf.Abs(lab - lbc) + 1e-4f, lab + lbc - 1e-4f);
            Vector3 dir = to.normalized;
            Vector3 bend = Vector3.ProjectOnPlane(hint - pa, dir);
            if (bend.sqrMagnitude < 1e-8f) bend = Vector3.ProjectOnPlane(pb - pa, dir);
            if (bend.sqrMagnitude < 1e-8f) return;
            bend.Normalize();
            float cosA = Mathf.Clamp((lab * lab + lat * lat - lbc * lbc) / (2f * lab * lat), -1f, 1f);
            Vector3 wantB = pa + dir * (lab * cosA) + bend * (lab * Mathf.Sqrt(1f - cosA * cosA));
            a.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(pb - pa, wantB - pa), w) * a.rotation;
            pb = b.position; pc = c.position;
            Vector3 wantC = pa + dir * lat;
            b.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(pc - pb, wantC - pb), w) * b.rotation;
        }

        /// <summary>Turns <paramref name="bone"/> so the direction to <paramref name="child"/> becomes <paramref name="dir"/> (blended by <paramref name="w"/>).</summary>
        public static void Aim(Transform bone, Transform child, Vector3 dir, float w)
        {
            if (w <= 0f || bone == null || child == null) return;
            Vector3 cur = child.position - bone.position;
            if (cur.sqrMagnitude < 1e-10f || dir.sqrMagnitude < 1e-10f) return;
            bone.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(cur, dir), w) * bone.rotation;
        }
    }
}
