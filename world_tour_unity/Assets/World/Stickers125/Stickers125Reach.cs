using System.Collections.Generic;

namespace WorldTour.World.Stickers125
{
    /// <summary>
    /// Stage 12.5 part 2 (STICKFIX): the pick-up rule, plain C# so a test can hold it. E takes the sticker nearest to her (flat distance from where she REALLY stands) that is within <c>reach</c>.
    /// Root cause of the P1 (festival, sticker 1 took sticker 4): the walk code pushes her out of keep-out margins every frame, so she did not stand on the data's stand point but 0.25 m off it; that put her
    /// at the corner of the stall (z -2.40 against a decal at z -2.45 facing -z), "nearer" to a decal of the wall BEHIND her (1.10 m) than to the one she faced (1.25 m). A wall decal can only be taken from its
    /// front: she must stand on the side its normal points to (more than <see cref="FrontMin"/> m in front of its plane). A tie goes to the lower index. Returns -1 when none qualifies.
    /// </summary>
    public static class Stickers125Reach
    {
        /// <summary>Metres in front of the decal's plane she needs to be. Negative would allow standing a little behind it.</summary>
        public const float FrontMin = 0.1f;

        public static int Nearest(IList<float> xs, IList<float> zs, float px, float pz, float reach) { return Nearest(xs, zs, null, null, px, pz, reach); }

        /// <summary>nxs and nzs are each decal's outward wall direction on the ground plane; null, or (0,0), is a decal lying on the floor (taken from any side).</summary>
        public static int Nearest(IList<float> xs, IList<float> zs, IList<float> nxs, IList<float> nzs, float px, float pz, float reach)
        {
            int best = -1; float bd = float.MaxValue;
            int n = xs == null || zs == null ? 0 : System.Math.Min(xs.Count, zs.Count);
            for (int i = 0; i < n; i++)
            {
                float dx = px - xs[i], dz = pz - zs[i], d = (float)System.Math.Sqrt(dx * dx + dz * dz);
                if (d > reach || d >= bd) continue;
                if (nxs != null && nzs != null && i < nxs.Count && i < nzs.Count && (nxs[i] != 0f || nzs[i] != 0f) && dx * nxs[i] + dz * nzs[i] < FrontMin) continue;
                bd = d; best = i;
            }
            return best;
        }
    }
}
