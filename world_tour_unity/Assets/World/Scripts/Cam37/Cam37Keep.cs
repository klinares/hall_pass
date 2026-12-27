using UnityEngine;

namespace WorldTour.World
{
    // CAM37: Cam37Keep from commit e030bd99 (CAM360K) under a new name; only its switch differs.
    /// <summary>
    /// CAM360K: what the child needs to see while the lens is pulled in. A general fix, not one per case. The places that show an E prompt or take a click on a thing in the world (sticker, gremlin, dog, townsperson,
    /// shop gate, street notice) say where it is with <see cref="Offer"/> / <see cref="OfferBody"/> each time they look (a point offered stays for <see cref="Hold"/> seconds, so a place that only updates 20 times a second
    /// still counts); a battle offers the bodies in it with <see cref="OfferBattle"/>. FollowCamera asks <see cref="Solve"/> a few times a second: when any of the points is outside the safe part of the screen (the
    /// prompt box, minus the docked battle card's share) it finds the smallest turn, lift and widening of the lens (looking, never moving: a lens pulled in by a wall cannot go back) that puts them all inside, and eases to it.
    /// Costs: nothing when nothing is offered (a few comparisons); with points near her 14 times a second about 570 candidates of a few float operations per point, no allocation, no raycast. Camera off: Offer returns at once.
    /// </summary>
    public static class Cam37Keep
    {
        public const int Max = 12;
        public const float Hold = 0.4f;                 // seconds an offer stays
        public const float InteractRange = 4.2f;        // an interaction point further than this (flat, from her) is not kept in view
        public const float BattleRange = 9f;
        public const float MaxYaw = 45f, MaxLook = 25f, MaxFov = 24f;   // the most the lens may turn, lift (degrees) or widen (vertical field of view, degrees)
        public const float SafeLo = -0.62f, SafeHi = 0.66f;             // screen y (-1 bottom, 1 top) a kept point may use: under the pin box (60 px from the top, 110 from the bottom) with a margin
        public const float SafeX = 0.68f;                               // screen x, each side

        struct Slot { public string Key; public Vector3 Lo, Hi; public float T; public byte Kind; }   // Kind 0 point, 1 body (low and high), 2 battle body
        static readonly Slot[] s_S = new Slot[Max];
        public static readonly Vector3[] Pts = new Vector3[Max * 2 + 2];
        public static readonly float[] Wts = new float[Max * 2 + 2];

        /// <summary>One point to keep in view (an E prompt target, a click target).</summary>
        public static void Offer(string key, Vector3 p) { Put(key, p, p, 0); }
        /// <summary>A thing with a height (a person, a dog, a gate): its foot and its top both stay in view.</summary>
        public static void OfferBody(string key, Vector3 lo, Vector3 hi) { Put(key, lo, hi, 1); }
        /// <summary>The body in a battle (the gremlin, the boss, the dog): kept in view whatever the lens distance, inside the part of the screen the card leaves open.</summary>
        public static void OfferBattle(string key, Vector3 lo, Vector3 hi) { Put(key, lo, hi, 2); }
        public static void Drop(string key) { for (int i = 0; i < Max; i++) if (s_S[i].Key == key) s_S[i].Key = null; }
        public static void Clear() { for (int i = 0; i < Max; i++) s_S[i].Key = null; }

        static void Put(string key, Vector3 lo, Vector3 hi, byte kind)
        {
            if (!Cam37.Driving || key == null) return;
            float now = Time.unscaledTime;
            int at = -1, old = 0;
            for (int i = 0; i < Max; i++)
            {
                if (s_S[i].Key == key) { at = i; break; }
                if (s_S[i].Key == null || now - s_S[i].T > Hold) { if (at < 0) at = i; }
                if (s_S[i].T < s_S[old].T) old = i;
            }
            if (at < 0) at = old;
            for (int i = 0; i < Max; i++) if (s_S[i].Key == key) { at = i; break; }
            s_S[at].Key = key; s_S[at].Lo = lo; s_S[at].Hi = hi; s_S[at].T = now; s_S[at].Kind = kind;
        }

        /// <summary>The live points near her, into <see cref="Pts"/> / <see cref="Wts"/> (her own head last, weight 0.3). battle = a battle body is among them.</summary>
        public static int Gather(float now, Vector3 her, out bool battle)
        {
            int n = 0; battle = false; bool any = false;
            for (int i = 0; i < Max; i++)
            {
                if (s_S[i].Key == null || now - s_S[i].T > Hold) continue;
                float dx = s_S[i].Lo.x - her.x, dz = s_S[i].Lo.z - her.z;
                float lim = s_S[i].Kind == 2 ? BattleRange : InteractRange;
                if (dx * dx + dz * dz > lim * lim) continue;
                any = true; if (s_S[i].Kind == 2) battle = true;
                Pts[n] = s_S[i].Lo; Wts[n] = 1f; n++;
                if (s_S[i].Kind != 0) { Pts[n] = s_S[i].Hi; Wts[n] = 1f; n++; }
            }
            if (!any) return 0;
            // a battle needs the WHOLE of her in the open part of the screen (round 2: the suite counts her feet; a pulled-in lens had them under the bottom edge): feet and head, full weight; otherwise only her head, lightly
            if (battle) { Pts[n] = her + Vector3.up * 0.1f; Wts[n] = 1f; n++; Pts[n] = her + Vector3.up * 1.75f; Wts[n] = 1f; n++; }
            else { Pts[n] = her + Vector3.up * 1.65f; Wts[n] = 0.3f; n++; }
            return n;
        }

        public struct Result { public float DYaw, DLook, DFov, Cost0, Cost; }

        /// <summary>How far (screen units, summed) a point is outside the safe box for this view: 0 = inside. f, r, u are the view's forward, right and up.</summary>
        static float Out(Vector3 v, Vector3 f, Vector3 r, Vector3 u, float tx, float ty, float xlo, float xhi)
        {
            float lz = v.x * f.x + v.y * f.y + v.z * f.z;
            if (lz < 0.15f) return 4f;   // behind the lens or against it
            float nx = (v.x * r.x + v.y * r.y + v.z * r.z) / (lz * tx), ny = (v.x * u.x + v.y * u.y + v.z * u.z) / (lz * ty);
            float e = 0f;
            if (nx < xlo) e += xlo - nx; else if (nx > xhi) e += nx - xhi;
            if (ny < SafeLo) e += SafeLo - ny; else if (ny > SafeHi) e += ny - SafeHi;
            return e;
        }

        static void Basis(float yawDeg, float pitchDownDeg, out Vector3 f, out Vector3 r, out Vector3 u)
        {
            float y = yawDeg * Mathf.Deg2Rad, p = pitchDownDeg * Mathf.Deg2Rad;
            float sy = Mathf.Sin(y), cy = Mathf.Cos(y), sp = Mathf.Sin(p), cp = Mathf.Cos(p);
            f = new Vector3(sy * cp, -sp, cy * cp); r = new Vector3(cy, 0f, -sy); u = new Vector3(sy * sp, cp, cy * sp);
        }

        static float CostOf(Vector3 lens, Vector3 f, Vector3 r, Vector3 u, float tx, float ty, float xlo, float xhi, int n)
        {
            float c = 0f;
            for (int i = 0; i < n; i++) c += Wts[i] * Out(Pts[i] - lens, f, r, u, tx, ty, xlo, xhi);
            return c;
        }

        /// <summary>
        /// The turn (degrees, + = right), lift (degrees, + = look up) and widening (degrees of vertical field of view) that put the n points in <see cref="Pts"/> inside the safe box, the smallest first.
        /// The view is given by its yaw and pitch below the horizon (degrees), vertical field of view, aspect and the panel lens shift (a fraction of the screen width; the open part of the screen is
        /// narrower by four times that). All zero when the points are inside already. Pure arithmetic on Vector3 and Mathf.
        /// </summary>
        public static Result Solve(Vector3 lens, float yawDeg, float pitchDownDeg, float fovDeg, float aspect, float shift, int n)
        {
            var res = new Result();
            float xlo = -SafeX + 2f * shift, xhi = SafeX + 0.04f - 2f * shift;
            if (xhi < xlo + 0.3f) { float m = (xhi + xlo) * 0.5f; xlo = m - 0.15f; xhi = m + 0.15f; }
            Vector3 f, r, u;
            float ty0 = Mathf.Tan(fovDeg * 0.5f * Mathf.Deg2Rad);
            Basis(yawDeg, pitchDownDeg, out f, out r, out u);
            res.Cost0 = res.Cost = CostOf(lens, f, r, u, ty0 * aspect, ty0, xlo, xhi, n);
            if (res.Cost0 <= 0.0005f) return res;
            float best = float.MaxValue;
            for (int fi = 0; fi < 4; fi++)
            {
                float df = fi * 8f;
                float ty = Mathf.Tan((fovDeg + df) * 0.5f * Mathf.Deg2Rad);
                for (int yi = -6; yi <= 6; yi++)
                {
                    float dy = yi * 7.5f;
                    for (int li = -5; li <= 5; li++)
                    {
                        float dl = li * 5f;
                        Basis(yawDeg + dy, pitchDownDeg - dl, out f, out r, out u);
                        float c = CostOf(lens, f, r, u, ty * aspect, ty, xlo, xhi, n) * 10f + 0.02f * (Mathf.Abs(dy) / MaxYaw + Mathf.Abs(dl) / MaxLook + df / MaxFov);
                        if (c < best) { best = c; res.DYaw = dy; res.DLook = dl; res.DFov = df; res.Cost = c; }
                    }
                }
            }
            return res;
        }
    }

}
