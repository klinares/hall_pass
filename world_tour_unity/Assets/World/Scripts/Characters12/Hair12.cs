using System.Collections.Generic;
using UnityEngine;
using WorldTour.World.Wardrobe;

namespace WorldTour.World.Characters12
{
    /// <summary>
    /// Phase 12.0: hair volumes and hats. Hair is a shell round the skull (the head's own rings, grown where there is hair and sunk under the skin where there is not, with a
    /// soft slope between, so the hairline never has a hard rim) plus volumes for the style (a ponytail, buns, locks, a big puff). Strands run root to tip (the detail map).
    /// A hat is a shell of the same kind above its own line, plus its brim or band. Styles the slice does not draw yet use the nearest family.
    /// </summary>
    public static class Hair12
    {
        static readonly List<Ring> s_R = new List<Ring>(128), s_Tmp = new List<Ring>(64);
        static Color Hex(string h) { Color c; ColorUtility.TryParseHtmlString(h, out c); return c; }

        struct Style
        {
            public float Front, Fw, Side, Back, Thick, Flare, Puff, Fringe, Bumps;
        }

        enum Kind { Bob, Ponytail, Pigtails, Bun, Spacebuns, Long, Afro, Short }

        static Kind KindOf(string key)
        {
            switch (key)
            {
                case "ponytail": case "braid": return Kind.Ponytail;
                case "pigtails": return Kind.Pigtails;
                case "bun": return Kind.Bun;
                case "spacebuns": case "pompoms": return Kind.Spacebuns;
                case "long": case "wavy": return Kind.Long;
                case "afro": case "curls": return Kind.Afro;
                case "fringe": case "mohawk": case "spikes": return Kind.Short;
            }
            return Kind.Bob;
        }

        static Style StyleOf(Kind k, string key)
        {
            switch (k)
            {
                case Kind.Bob: return new Style { Front = 0.3f, Fw = 0.19f, Side = -0.58f, Back = -0.64f, Thick = 0.075f, Flare = 0.13f, Fringe = 1f };
                case Kind.Long: return new Style { Front = 0.32f, Fw = 0.19f, Side = -0.6f, Back = -0.7f, Thick = 0.07f, Flare = 0.05f, Fringe = 0.6f };
                case Kind.Afro: return new Style { Front = 0.44f, Fw = 0.17f, Side = -0.42f, Back = -0.62f, Thick = 0.08f, Puff = key == "curls" ? 0.26f : 0.4f, Bumps = 0.05f };
                case Kind.Short: return new Style { Front = 0.3f, Fw = 0.19f, Side = -0.26f, Back = -0.52f, Thick = 0.07f, Fringe = 1f };
            }
            return new Style { Front = 0.5f, Fw = 0.2f, Side = -0.14f, Back = -0.5f, Thick = 0.055f };   // tied back: ponytail, pigtails, buns
        }

        static float Line(Style s, float phiN, float phi)
        {
            float front = s.Front - s.Fringe * 0.055f * (0.5f - 0.5f * Mathf.Cos(phi * 13f));
            if (phiN <= s.Fw) return front;
            if (phiN < s.Fw + 0.16f) return Mathf.Lerp(front, s.Side, Kit12.Smooth(s.Fw, s.Fw + 0.16f, phiN));
            if (phiN < 0.62f) return s.Side;
            return Mathf.Lerp(s.Side, s.Back, Kit12.Smooth(0.62f, 1f, phiN));
        }

        public static bool CoversCrown(string hat)
        {
            switch (hat) { case "beanie": case "cap": case "bucket": case "beret": case "sunhat": case "tophat": return true; }
            return false;
        }

        public static void Build(Build12 b, Human12.Rig rig, string key, string hat, Color hair, Color hatC)
        {
            int from = b.Count;
            Kind kind = KindOf(key);
            Style st = StyleOf(kind, key);
            bool crown = CoversCrown(hat);
            float hatLine = hat == "beanie" ? 0.02f : 0.14f;
            Mat12 mh = Mat12.Hair(hair);
            Color dark = AvatarColors.Shade(hair, 0.2f), light = AvatarColors.Tint(hair, 0.1f);
            Vector3 hc = rig.HeadC;

            // the shell: rows from the crown down to the hairline (the edge follows the line exactly), thickness rounding off to the skin at the edge
            float hatLine2 = hatLine;
            Shell(b, rig, (phiN, phi) => Line(st, phiN, phi), (sx, phiN, phi, y) =>
            {
                float edge = Edge(sx, 0.74f);
                float t = rig.HeadR.y * ((st.Thick + st.Flare * Kit12.Smooth(0.15f, -0.55f, y)) * edge
                                       + st.Puff * Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow(sx, 3.2f)))
                                       + st.Bumps * (0.6f * Mathf.Sin(phi * 11f) * Mathf.Sin(y * 13f) + 0.4f * Mathf.Sin(phi * 23f + 1f) * Mathf.Sin(y * 25f)) * edge);
                if (crown && y > hatLine2 - 0.08f) t = Mathf.Lerp(t, Mathf.Min(t, 0.012f), Kit12.Smooth(hatLine2 - 0.08f, hatLine2, y));
                return t;
            }, mh, dark, light, 30, 72);

            switch (kind)
            {
                case Kind.Ponytail:
                    Tail(b, new[] { hc + V(0, 0.15f, -0.36f), hc + V(0, 0.07f, -0.5f), hc + V(0, -0.18f, -0.56f), hc + V(0, -0.46f, -0.5f) }, 0.072f, 0.11f, mh, dark, light, true);
                    break;
                case Kind.Pigtails:
                    for (int s = -1; s <= 1; s += 2)
                        Tail(b, new[] { hc + V(s * 0.34f, 0.08f, -0.13f), hc + V(s * 0.45f, -0.08f, -0.14f), hc + V(s * 0.47f, -0.3f, -0.12f), hc + V(s * 0.43f, -0.5f, -0.08f) }, 0.06f, 0.085f, mh, dark, light, true);
                    break;
                case Kind.Bun:
                    if (!crown) Ball(b, hc + V(0, 0.36f, -0.17f), 0.135f, mh, dark, light, true);
                    break;
                case Kind.Spacebuns:
                    if (!crown) for (int s = -1; s <= 1; s += 2) Ball(b, hc + V(s * 0.25f, 0.29f, -0.05f), 0.11f, mh, dark, light, false);
                    break;
                case Kind.Long:
                {
                    // a curtain down the back and a lock in front of each shoulder
                    s_R.Clear();
                    Kit12.Path(s_R, new[] { hc + V(0, 0.02f, -0.3f), hc + V(0, -0.3f, -0.36f), hc + V(0, -0.58f, -0.3f) }, 14, Vector3.right,
                        t => new Vector2(Mathf.Lerp(0.33f, 0.26f, t), Mathf.Lerp(0.1f, 0.045f, t)), mh, false, true, 0.9f, null, 4);
                    Paint(b, Kit12.Sweep(b, s_R, 28), dark, light);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        s_R.Clear();
                        Kit12.Path(s_R, new[] { hc + V(s * 0.36f, -0.12f, 0.02f), hc + V(s * 0.37f, -0.38f, 0.06f), hc + V(s * 0.33f, -0.58f, 0.09f) }, 10, Vector3.forward,
                            t => new Vector2(Mathf.Lerp(0.085f, 0.05f, t), Mathf.Lerp(0.045f, 0.03f, t)), mh, false, true, 1f, null, 4);
                        Paint(b, Kit12.Sweep(b, s_R, 14), dark, light);
                    }
                    break;
                }
            }

            // hats
            if (hat != "none")
            {
                Mat12 mHat = hat == "beanie" ? Mat12.Knitted(hatC) : Mat12.Cloth(hatC);
                if (crown)
                {
                    float line = hatLine;
                    float lift = hat == "beanie" ? 0.13f : 0.105f;
                    Color hd = AvatarColors.Shade(hatC, 0.08f), hl = AvatarColors.Tint(hatC, 0.06f);
                    Shell(b, rig, (phiN, phi) => line - 0.06f * Kit12.Smooth(0.5f, 1f, phiN), (sx, phiN, phi, y) => rig.HeadR.y * lift * Edge(sx, 0.86f) + 0.004f, mHat, hd, hl, 22, 64);
                    float yb = hc.y + rig.HeadR.y * line;
                    Vector2 rr = RingAt(rig, line);
                    switch (hat)
                    {
                        case "cap":
                        {
                            s_R.Clear();
                            Vector3 dir = new Vector3(0f, -0.12f, 1f).normalized;
                            Kit12.Ellipsoid(s_R, new Vector3(0f, yb + 0.01f, hc.z + rr.y * 1.05f + 0.06f), Vector3.up, Vector3.right, 0.016f, 0.25f, 0.17f, mHat, 9, 0.9f);
                            Kit12.Sweep(b, s_R, 32);
                            s_R.Clear();
                            Kit12.Ellipsoid(s_R, hc + V(0, rig.HeadR.y * 1.1f, 0), Vector3.up, Vector3.right, 0.02f, 0.035f, 0.035f, Mat12.Cloth(AvatarColors.Shade(hatC, 0.2f)), 7);
                            Kit12.Sweep(b, s_R, 10);
                            break;
                        }
                        case "beanie":
                            Kit12.Torus(b, s_Tmp, new Vector3(0f, yb + 0.03f, hc.z), Vector3.up, Vector3.right, rr.x * 1.12f, rr.y * 1.12f, 0.035f, 0.05f, Mat12.Knitted(AvatarColors.Shade(hatC, 0.12f)), 40, 10);
                            Ball(b, hc + V(0, rig.HeadR.y * 1.12f + 0.05f, -0.02f), 0.075f, Mat12.Knitted(AvatarColors.Tint(hatC, 0.5f)), Color.clear, Color.clear, false);
                            break;
                        case "bucket": case "sunhat":
                        {
                            float wide = hat == "sunhat" ? 1.75f : 1.38f;
                            Kit12.Torus(b, s_Tmp, new Vector3(0f, yb - 0.01f, hc.z), Vector3.up, Vector3.right, rr.x * wide, rr.y * wide, 0.2f * (wide - 1f), 0.018f, mHat, 48, 8);
                            break;
                        }
                        case "tophat":
                        {
                            s_R.Clear();
                            Kit12.Path(s_R, new[] { hc + V(0, rig.HeadR.y * 0.75f, 0), hc + V(0, rig.HeadR.y * 1.6f, 0) }, 6, Vector3.right, t => new Vector2(0.28f, 0.26f), mHat, false, true, 1f, null, 3);
                            Kit12.Sweep(b, s_R, 32);
                            Kit12.Torus(b, s_Tmp, new Vector3(0f, yb, hc.z), Vector3.up, Vector3.right, rr.x * 1.3f, rr.y * 1.3f, 0.1f, 0.016f, mHat, 40, 8);
                            break;
                        }
                    }
                }
                else
                {
                    // headbands, flower crowns, cat ears, headphones, crowns, bows and party hats: a band over the head for the slice (12.1 draws each)
                    float line = 0.5f;
                    Vector2 rr = RingAt(rig, line);
                    Kit12.Torus(b, s_Tmp, new Vector3(0f, hc.y + rig.HeadR.y * line, hc.z - 0.02f), new Vector3(0f, 1f, -0.35f), Vector3.right, rr.x * 1.16f, rr.y * 1.16f, 0.028f, 0.028f, mHat, 40, 8);
                }
            }
            b.Rigid(from, rig.Head);
        }

        /// <summary>1 inside, rounding off (a quarter circle) to 0 at the edge: s from <paramref name="e0"/> to 1.</summary>
        static float Edge(float s, float e0) { if (s <= e0) return 1f; float u = (s - e0) / (1f - e0); return Mathf.Sqrt(Mathf.Max(0f, 1f - u * u)); }

        public delegate float LineFn(float phiN, float phi);
        public delegate float ThickFn(float s, float phiN, float phi, float uy);

        static Vector3[] s_GP = new Vector3[0];
        static Mat12[] s_GM = new Mat12[0];
        static Vector2[] s_GU = new Vector2[0];

        /// <summary>A point of the head's surface at height uy (-1..1) and angle th (0 = her right, pi/2 = front), and its normal.</summary>
        public static Vector3 HeadPoint(Human12.Rig rig, float uy, float th, out Vector3 n)
        {
            float k = Mathf.Sqrt(Mathf.Max(0f, 1f - uy * uy));
            float rx = rig.HeadR.x * Face12.JawX(uy), rz = rig.HeadR.z * Face12.JawZ(uy), ry = rig.HeadR.y;
            Vector3 d = new Vector3(rx * k * Mathf.Cos(th), ry * uy, rz * k * Mathf.Sin(th));
            n = new Vector3(d.x / (rx * rx), d.y / (ry * ry), d.z / (rz * rz)).normalized;
            return rig.HeadC + d;
        }

        /// <summary>
        /// A shell over the head from the crown down to a line (uy of the edge as a function of the angle from the front), <paramref name="thick"/> above the skin
        /// (model units, as a function of the way down 0..1); one more row tucks under the skin so the edge never shows a gap.
        /// </summary>
        static void Shell(Build12 b, Human12.Rig rig, LineFn line, ThickFn thick, Mat12 m, Color dark, Color light, int rows, int cols)
        {
            int R = rows + 1, w = cols + 1, n = R * w;
            if (s_GP.Length < n) { s_GP = new Vector3[n]; s_GM = new Mat12[n]; s_GU = new Vector2[n]; }
            for (int j = 0; j <= cols; j++)
            {
                float th = j / (float)cols * Mathf.PI * 2f;
                float cs = Mathf.Cos(th), sn = Mathf.Sin(th);
                float phi = Mathf.Atan2(Mathf.Abs(cs), sn), phiN = phi / Mathf.PI;
                float latL = Mathf.Asin(Mathf.Clamp(line(phiN, phi), -0.97f, 0.97f));
                float arc = (Mathf.PI * 0.5f - latL) * rig.HeadR.y;
                for (int r = 0; r < R; r++)
                {
                    bool tuck = r == R - 1;
                    float sx = tuck ? 1f : r / (float)(rows - 1);
                    float lat = tuck ? latL - 0.06f : Mathf.Lerp(Mathf.PI * 0.5f, latL, sx);
                    float uy = Mathf.Sin(lat);
                    Vector3 nn;
                    Vector3 p = HeadPoint(rig, uy, th, out nn);
                    float t = tuck ? -0.01f : thick(sx, phiN, phi, uy);
                    int i = r * w + j;
                    s_GP[i] = p + nn * t;
                    Mat12 mm = m;
                    mm.C = Color.Lerp(dark, light, Kit12.Smooth(-0.7f, 0.95f, uy));
                    s_GM[i] = mm;
                    s_GU[i] = new Vector2(th * rig.HeadR.x, sx * arc);
                }
            }
            Kit12.Grid(b, R, cols, s_GP, s_GM, s_GU, rig.HeadC);
        }

        static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }

        /// <summary>The head's ring radii (x, z) at a height uy (-1..1), grown by the hair.</summary>
        static Vector2 RingAt(Human12.Rig rig, float uy)
        {
            float k = Mathf.Sqrt(Mathf.Max(0f, 1f - uy * uy));
            return new Vector2(rig.HeadR.x * k * Face12.JawX(uy) * 1.08f, rig.HeadR.z * k * Face12.JawZ(uy) * 1.08f);
        }

        static void Paint(Build12 b, int from, Color dark, Color light)
        {
            float y0 = float.MaxValue, y1 = float.MinValue;
            for (int i = from; i < b.Count; i++) { y0 = Mathf.Min(y0, b.P[i].y); y1 = Mathf.Max(y1, b.P[i].y); }
            for (int i = from; i < b.Count; i++) b.SetColor(i, Color.Lerp(dark, light, Kit12.Smooth(y0, y1, b.P[i].y) * 0.8f + 0.1f));
        }

        static void Tail(Build12 b, Vector3[] pts, float r0, float rMax, Mat12 m, Color dark, Color light, bool tie)
        {
            s_R.Clear();
            Kit12.Path(s_R, pts, 18, Vector3.right, t =>
            {
                float r = Kit12.Key(new[] { 0f, 0.22f, 0.6f, 1f }, new[] { r0, rMax, rMax * 0.8f, 0.018f }, t);
                return new Vector2(r, r * 0.86f);
            }, m, true, true, 1f, null, 4);
            int from = Kit12.Sweep(b, s_R, 16);
            for (int i = from; i < b.Count; i++) b.SetColor(i, Color.Lerp(light, dark, 0.35f));
            if (tie)
            {
                Vector3 dir = (Kit12.Curve(pts, 0.06f) - pts[0]).normalized;
                Kit12.Torus(b, s_Tmp, Kit12.Curve(pts, 0.05f), dir, Vector3.right, r0 * 1.05f, r0 * 0.95f, 0.02f, 0.02f, Mat12.Cloth(Hex("#ff7fa8")), 20, 8);
            }
        }

        static void Ball(Build12 b, Vector3 c, float r, Mat12 m, Color dark, Color light, bool ring)
        {
            s_R.Clear();
            Kit12.Ellipsoid(s_R, c, Vector3.up, Vector3.right, r * 0.92f, r, r, m, 14);
            int from = Kit12.Sweep(b, s_R, 24, (int ri, float a, float cs, float sn) => 1f + 0.03f * Mathf.Sin(a * 6.283f * 5f) * Mathf.Sin(s_R[ri].T * 9f));
            if (dark.a > 0f) Paint(b, from, dark, light);
            if (ring) Kit12.Torus(b, s_Tmp, c - Vector3.up * r * 0.75f, Vector3.up, Vector3.right, r * 0.62f, r * 0.62f, 0.02f, 0.02f, Mat12.Cloth(Hex("#ff7fa8")), 20, 8);
        }
    }
}
