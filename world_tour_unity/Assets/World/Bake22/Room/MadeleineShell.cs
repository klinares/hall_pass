using UnityEngine;

namespace WorldTour.World.Bake22
{
    /// <summary>
    /// POL33: the madeleine as a shell: a narrow hinge at -x, a wide rim with scallops at +x, and about eight ribs fanning from the hinge. The same generated
    /// grid as before, flatter and wider, so large on the bench it does not read as a small loaf. Off: <see cref="On"/> = false (the oval of BAKES31).
    /// </summary>
    public static class MadeleineShell
    {
        public static bool On = true;
        public const float HalfLength = 0.100f, Hinge = 0.112f;
        public const int Ribs = 9;

        /// <summary>The outline without its scallops, at angle <paramref name="a"/> (x, z).</summary>
        public static Vector2 Plain(float a)
        {
            float c = Mathf.Cos(a), s = Mathf.Sin(a);
            return new Vector2(c * HalfLength, s * 0.103f * (0.2f + 0.8f * Mathf.Pow(Mathf.Max(0f, 0.5f + 0.5f * c), 1.1f)));
        }

        // the angle a point makes at the hinge the ribs fan from, a little behind the narrow end
        static float Fan(Vector2 p) { return Mathf.Atan2(p.y, p.x + Hinge); }

        static float s_widest, s_turn;   // the widest fan angle of the outline, and the outline's angle where it is reached

        static void Widest()
        {
            if (s_widest > 0f) return;
            for (int i = 1; i < 720; i++)
            {
                float a = i * Mathf.PI / 720f, f = Fan(Plain(a));
                if (f > s_widest) { s_widest = f; s_turn = a; }
            }
        }

        // the outline's angle between from (fan angle 0) and the widest point where the fan angle is f (f >= 0)
        static float Meet(float from, float f)
        {
            float lo = from, hi = s_turn;
            for (int i = 0; i < 24; i++)
            {
                float mid = 0.5f * (lo + hi);
                if (Fan(Plain(mid)) < f) lo = mid; else hi = mid;
            }
            return 0.5f * (lo + hi);
        }

        static float Wave(float t) { return Mathf.Sqrt(Mathf.Abs(Mathf.Cos(t * Mathf.PI * 0.5f * Ribs))); }

        /// <summary>1 on a rib's back, 0 in a groove, for a point of the shell.</summary>
        public static float Rib(Vector2 p) { Widest(); return Wave(Fan(p) / s_widest); }

        /// <summary>A point of the shell: t -1..1 across the fan, s 0 (the flank by the hinge) to 1 (the scalloped rim).</summary>
        public static Vector2 At(float t, float s)
        {
            Widest();
            float f = Mathf.Clamp(t, -0.995f, 0.995f) * s_widest, side = f < 0f ? -1f : 1f;
            Vector2 rim = Plain(Meet(0f, Mathf.Abs(f))), flank = Plain(Meet(Mathf.PI, Mathf.Abs(f)));
            rim.y *= side; flank.y *= side;
            Vector2 hinge = new Vector2(-Hinge, 0f);
            float far = (rim - hinge).magnitude * (1f + 0.06f * (Wave(t) - 0.75f));
            float near = Mathf.Min((flank - hinge).magnitude, far);
            return hinge + new Vector2(Mathf.Cos(f), Mathf.Sin(f)) * Mathf.Lerp(near, far, s);
        }

        public static void Build(BakeFoodData d, float bake, bool low)
        {
            int nu = low ? 37 : 73, nv = low ? 9 : 14;
            float rise = Mathf.Lerp(0.8f, 1f, Mathf.Clamp01(bake));
            float gloss = Mathf.Lerp(0.18f, 0.42f, Mathf.Clamp01(bake));
            var pos = new Vector3[nu, nv]; var to = new float[nu, nv];
            for (int j = 0; j < nv; j++)
                for (int i = 0; i < nu; i++)
                {
                    float t = 2f * i / (nu - 1) - 1f, along = 1f - j / (float)(nv - 1);
                    Vector2 o = At(t, along);
                    float rib = Wave(t), m = 2f * along - 1f;
                    float dome = Mathf.Sqrt(Mathf.Max(0f, 1f - 0.9f * t * t)) * Mathf.Sqrt(Mathf.Max(0f, 1f - 0.9f * m * m));
                    float reach = Mathf.Clamp01((o.x + 0.095f) / 0.07f);
                    float y = 0.011f + 0.032f * dome * (0.55f + 0.45f * reach) * rise + 0.016f * (rib - 0.7f) * reach * Mathf.Min(1f, (1f - along) * 4f + 0.5f);
                    float edge = Mathf.Max(Mathf.Abs(t), Mathf.Abs(m));
                    pos[i, j] = new Vector3(o.x, y, o.y);
                    to[i, j] = Mathf.Clamp01(0.02f + 0.60f * Mathf.Pow(edge, 4f) + 0.6f * (1f - rib) * reach);   // the grooves browner, so the ribs read
                }
            var sheet = new BakeFoodData();
            sheet.Grid(nu, nv, (i, j) => pos[i, j], (i, j) => BakeFoodShapes.Crust(bake, to[i, j]), gloss * 0.7f, 0.4f, false);
            FaceUp(sheet);
            d.Add(sheet, Vector3.zero);
            // the flat underside, from the same edge: along the rim, then back along the flank
            int n = 2 * nu;
            var edgeAt = new Vector3[n];
            for (int i = 0; i < nu; i++) { edgeAt[i] = pos[i, 0]; edgeAt[nu + i] = pos[nu - 1 - i, nv - 1]; }
            var under = new BakeFoodData();
            under.Grid(n, 3, (i, j) => { Vector3 p = edgeAt[i]; float k = j == 0 ? 1f : j == 1 ? 0.9f : 0f; return new Vector3(p.x * k, j == 0 ? p.y : 0f, p.z * k); },
                (i, j) => BakeFoodShapes.Crust(bake, 0.85f), 0.1f, 0.2f);
            d.Add(under, Vector3.zero);
        }

        // as BakeFoodShapes.FaceUp
        static void FaceUp(BakeFoodData d)
        {
            float up = 0f; foreach (var n in d.N) up += n.y;
            if (up >= 0f) return;
            for (int k = 0; k < d.T.Count; k += 3) { int t = d.T[k + 1]; d.T[k + 1] = d.T[k + 2]; d.T[k + 2] = t; }
            for (int i = 0; i < d.N.Count; i++) d.N[i] = -d.N[i];
        }
    }
}
