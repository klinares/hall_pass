using System.Collections.Generic;
using UnityEngine;
using WorldTour.World.Wardrobe;

namespace WorldTour.World.Characters12
{
    /// <summary>
    /// Phase 12.0/12.1: hair volumes and hats, built in the head's own (canonical) frame and then placed on the body by <see cref="Human12"/>. Hair is a shell round the
    /// skull (grown where there is hair and sunk under the skin where there is not, with a soft slope between, so the hairline never has a hard rim) plus volumes for the
    /// style. 12.1: every one of the 14 catalogue styles has its own shape (bob, ponytail, pigtails, bun, braid, fringe, space buns, long, wavy, pom poms, curls, big puff,
    /// mohawk, spikes) and the new-save "straight": long, parted near the middle, down past the shoulders to mid-back, the lower part riding on her chest
    /// bone. Every hat (13) has its own shape too. Hair that would poke through a hat is tucked the way the live wardrobe does it (AvatarParts.CrownHat / TopHat).
    /// </summary>
    public static partial class Hair12   // PEOPLE38: locks and strands are in Hair38.cs
    {
        static readonly List<Ring> s_R = new List<Ring>(128), s_Tmp = new List<Ring>(64);
        static Color Hex(string h) { Color c; ColorUtility.TryParseHtmlString(h, out c); return c; }
        static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }

        struct Style
        {
            public float Front, Fw, Side, Back, Thick, Flare, Puff, Fringe, Bumps, Part, Shave;
        }

        public enum Kind { Bob, Ponytail, Pigtails, Bun, Braid, Fringe, Spacebuns, Long, Wavy, Pompoms, Curls, Afro, Mohawk, Spikes, Straight }

        /// <summary>The shape a hair id draws. Unknown ids (a new catalogue entry) go by their name: anything long or straight is the long style, else the bob.</summary>
        public static Kind KindOf(string key)
        {
            switch (key)
            {
                case "bob": return Kind.Bob;
                case "ponytail": return Kind.Ponytail;
                case "pigtails": return Kind.Pigtails;
                case "bun": return Kind.Bun;
                case "braid": return Kind.Braid;
                case "fringe": return Kind.Fringe;
                case "spacebuns": return Kind.Spacebuns;
                case "long": return Kind.Long;
                case "wavy": return Kind.Wavy;
                case "pompoms": return Kind.Pompoms;
                case "curls": return Kind.Curls;
                case "afro": return Kind.Afro;
                case "mohawk": return Kind.Mohawk;
                case "spikes": return Kind.Spikes;
                case "straight": return Kind.Straight;
            }
            if (key != null && (key.Contains("straight") || key.Contains("sleek"))) return Kind.Straight;
            if (key != null && key.Contains("long")) return Kind.Long;
            if (key != null && key.Contains("wav")) return Kind.Wavy;
            return Kind.Bob;
        }

        static Style StyleOf(Kind k)
        {
            switch (k)
            {
                case Kind.Bob: return new Style { Front = 0.3f, Fw = 0.19f, Side = -0.58f, Back = -0.64f, Thick = 0.075f, Flare = 0.13f, Fringe = 1f };
                case Kind.Straight: return new Style { Front = 0.5f, Fw = 0.2f, Side = -0.72f, Back = -0.86f, Thick = 0.05f, Flare = 0.02f, Part = 1f };
                case Kind.Long: return new Style { Front = 0.36f, Fw = 0.2f, Side = -0.66f, Back = -0.8f, Thick = 0.06f, Flare = 0.04f, Fringe = 0.7f };
                case Kind.Wavy: return new Style { Front = 0.42f, Fw = 0.2f, Side = -0.68f, Back = -0.82f, Thick = 0.07f, Flare = 0.06f, Fringe = 0.35f, Bumps = 0.025f, Part = 0.6f };
                case Kind.Fringe: return new Style { Front = 0.2f, Fw = 0.21f, Side = -0.42f, Back = -0.58f, Thick = 0.07f, Flare = 0.05f, Fringe = 1.5f };
                case Kind.Curls: return new Style { Front = 0.42f, Fw = 0.18f, Side = -0.5f, Back = -0.66f, Thick = 0.09f, Puff = 0.1f, Bumps = 0.09f };
                case Kind.Afro: return new Style { Front = 0.44f, Fw = 0.17f, Side = -0.42f, Back = -0.62f, Thick = 0.08f, Puff = 0.4f, Bumps = 0.05f };
                case Kind.Mohawk: return new Style { Front = 0.36f, Fw = 0.19f, Side = -0.3f, Back = -0.55f, Thick = 0.012f, Shave = 1f };
                case Kind.Spikes: return new Style { Front = 0.34f, Fw = 0.19f, Side = -0.3f, Back = -0.52f, Thick = 0.055f, Fringe = 0.4f };
            }
            return new Style { Front = 0.5f, Fw = 0.2f, Side = -0.14f, Back = -0.5f, Thick = 0.055f };   // tied back: ponytail, pigtails, buns, braid, pom poms
        }

        static float Line(Style s, float phiN, float phi)
        {
            float front = s.Front - s.Fringe * 0.055f * (0.5f - 0.5f * Mathf.Cos(phi * 13f));
            if (phiN <= s.Fw) return front;
            if (phiN < s.Fw + 0.16f) return Mathf.Lerp(front, s.Side, Kit12.Smooth(s.Fw, s.Fw + 0.16f, phiN));
            if (phiN < 0.62f) return s.Side;
            return Mathf.Lerp(s.Side, s.Back, Kit12.Smooth(0.62f, 1f, phiN));
        }

        public static bool CoversCrown(string hat) { return hat == BakerOutfit.HatKey || AvatarParts.CrownHat(hat); }   // POL34
        public static bool TopHat(string hat) { return hat == BakerOutfit.HatKey || AvatarParts.TopHat(hat); }
        /// <summary>POL34: the beret's disc floated over its band with hair showing between; cloth now closes it. Off: false.</summary>
        public static bool BeretSits = true;

        /// <summary>
        /// The hair, in the head frame. The parts that fall below the head (long hair, braid) are placed by the body's landmarks through <paramref name="rig"/>
        /// (Human12 moves the whole range onto the body and skins what lies below the chin to the chest).
        /// </summary>
        public static void Build(Build12 b, Human12.Rig rig, string key, string hat, Color hair)
        {
            Kind kind = KindOf(key);
            Style st = StyleOf(kind);
            bool crown = CoversCrown(hat), top = TopHat(hat);
            float hatLine = hat == "beanie" ? 0.02f : (hat == "tophat" ? 0.4f : 0.14f);
            Mat12 mh = Mat12.Hair(hair);
            // 12.2 (POLISH12, advisor 07:20 "nearly black"): the new-save espresso keeps its strands close to its own colour. The usual 10 % tint toward white
            // took the top of the hair from #2b1d17 to about #40362f, which read medium brown under the key light; espresso lightens 3 % (every other colour as before)
            Color esp = AvatarColors.Palette(WorldTour.Core.Meta.AvatarCatalogue.Espresso);
            bool espresso = Mathf.Abs(hair.r - esp.r) + Mathf.Abs(hair.g - esp.g) + Mathf.Abs(hair.b - esp.b) < 0.01f;
            Color dark = AvatarColors.Shade(hair, 0.2f), light = AvatarColors.Tint(hair, espresso ? 0.03f : 0.1f);
            Vector3 hc = rig.HeadC;
            float R = rig.HeadR.y;   // the head's half height: hair volumes are in these units

            if (st.Shave > 0f) { mh.C = AvatarColors.Shade(hair, 0.1f); mh.Detail = 0.3f; }
            float hatLine2 = hatLine;
            s_ShellFrom = b.Count; s_Strands = People38.Hair && st.Shave <= 0f; if (s_Strands && kind == Kind.Long) { st.Fringe = 0f; st.Front = 0.46f; st.Part = 0.85f; } s_Part38 = st.Part;   // PEOPLE38
            Shell(b, rig, (phiN, phi) => Line(st, phiN, phi) - (s_Strands && st.Part > 0f ? 0.26f * st.Part * Kit12.Smooth(0.01f, st.Fw, phiN) * (1f - Kit12.Smooth(st.Fw, st.Fw + 0.14f, phiN)) : 0f), (sx, phiN, phi, y) =>
            {
                float edge = Edge(sx, 0.74f);
                float t = R * ((st.Thick + st.Flare * Kit12.Smooth(0.15f, -0.55f, y)) * edge
                               + st.Puff * Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow(sx, 3.2f)))
                               + st.Bumps * (0.6f * Mathf.Sin(phi * 11f) * Mathf.Sin(y * 13f) + 0.4f * Mathf.Sin(phi * 23f + 1f) * Mathf.Sin(y * 25f)) * edge);
                // a parting near the middle: a soft groove from the forehead to the crown
                if (st.Part > 0f && phiN < 0.5f) t *= 1f - 0.65f * st.Part * Mathf.Exp(-(phi * phi) / 0.004f) * Kit12.Smooth(0.98f, 0.55f, y);
                if (crown && y > hatLine2 - 0.08f) t = Mathf.Lerp(t, Mathf.Min(t, 0.012f), Kit12.Smooth(hatLine2 - 0.08f, hatLine2, y));
                return t;
            }, mh, dark, light, s_Strands ? 28 : 30, s_Strands ? 90 : 72);
            s_Strands = false;   // PEOPLE38

            switch (kind)
            {
                case Kind.Ponytail:
                    if (crown) Tail(b, new[] { hc + V(0, -0.15f, -0.36f), hc + V(0, -0.3f, -0.46f), hc + V(0, -0.5f, -0.46f), hc + V(0, -0.72f, -0.42f) }, 0.07f, 0.1f, mh, dark, light, true);
                    else Tail(b, new[] { hc + V(0, 0.15f, -0.36f), hc + V(0, 0.07f, -0.5f), hc + V(0, -0.18f, -0.56f), hc + V(0, -0.46f, -0.5f) }, 0.072f, 0.11f, mh, dark, light, true);
                    break;
                case Kind.Pigtails:
                    for (int s = -1; s <= 1; s += 2)
                        Tail(b, new[] { hc + V(s * 0.32f, -0.02f, -0.15f), hc + V(s * 0.4f, -0.16f, -0.16f), hc + V(s * 0.42f, -0.4f, -0.14f), hc + V(s * 0.39f, -0.66f, -0.1f) }, 0.06f, 0.085f, mh, dark, light, true);
                    break;
                case Kind.Braid:
                    Braid(b, rig, mh, dark, light);
                    break;
                case Kind.Bun:
                    if (!top) Ball(b, hc + V(0, 0.36f, -0.17f), 0.135f, mh, dark, light, true, 0.03f);
                    else Ball(b, hc + V(0, -0.2f, -0.44f), 0.13f, mh, dark, light, true, 0.03f);   // the bun slips down behind a hat
                    break;
                case Kind.Spacebuns:
                    for (int s = -1; s <= 1; s += 2)
                        if (crown || hat == "catears") Ball(b, hc + V(s * 0.37f, -0.1f, -0.16f), 0.1f, mh, dark, light, true, 0.03f);
                        else Ball(b, hc + V(s * 0.25f, 0.29f, -0.05f), 0.11f, mh, dark, light, true, 0.03f);
                    break;
                case Kind.Pompoms:
                    // fluffy round puffs at the sides, much bumpier than buns
                    for (int s = -1; s <= 1; s += 2)
                        if (crown || hat == "catears") Ball(b, hc + V(s * 0.4f, -0.22f, -0.12f), 0.13f, mh, dark, light, false, 0.14f);
                        else Ball(b, hc + V(s * 0.37f, 0.12f, -0.08f), 0.15f, mh, dark, light, true, 0.14f);
                    break;
                case Kind.Straight:
                    LongHair(b, rig, mh, dark, light, 0);
                    break;
                case Kind.Long:
                    LongHair(b, rig, mh, dark, light, 1);
                    break;
                case Kind.Wavy:
                    LongHair(b, rig, mh, dark, light, 2);
                    break;
                case Kind.Curls:
                    // a ring of curls round the lower edge of the hair and a few on the crown
                    for (int i = 0; i < 14; i++)
                    {
                        float a = i / 14f * Mathf.PI * 2f, x = Mathf.Cos(a), z = Mathf.Sin(a);
                        if (z > 0.55f) continue;   // the face
                        if ((hat == "headphones" || hat == "earmuffs") && Mathf.Abs(x) > 0.75f && z > -0.3f) continue;
                        Ball(b, hc + V(x * rig.HeadR.x * 1.02f, -0.12f - 0.05f * (i % 2), z * rig.HeadR.z - 0.02f), 0.075f, mh, dark, light, false, 0.1f);
                    }
                    if (!top && !AvatarParts.RingHat(hat))
                        for (int i = 0; i < 6; i++) { float a = i / 6f * Mathf.PI * 2f; Ball(b, hc + V(Mathf.Cos(a) * 0.17f, 0.4f + 0.03f * (i % 2), Mathf.Sin(a) * 0.17f - 0.05f), 0.08f, mh, dark, light, false, 0.1f); }
                    break;
                case Kind.Afro:
                    if (top || hat != "none")
                    {
                        // under any hat the big puff drops to the sides and back (the live rule): soft bulges there
                        if (hat != "headphones" && hat != "earmuffs") for (int s = -1; s <= 1; s += 2) Ball(b, hc + V(s * 0.34f, -0.04f, -0.08f), 0.17f, mh, dark, light, false, 0.06f);
                        Ball(b, hc + V(0, -0.02f, -0.3f), 0.24f, mh, dark, light, false, 0.06f);
                    }
                    break;
                case Kind.Mohawk:
                    if (!top)
                        for (int i = 0; i < 8; i++)
                        {
                            float a = Mathf.Lerp(0.35f, -1.8f, i / 7f);   // from over the forehead, across the crown, down the back
                            Vector3 basep = hc + new Vector3(0f, Mathf.Cos(a) * rig.HeadR.y, Mathf.Sin(a) * rig.HeadR.z);
                            Vector3 nrm = new Vector3(0f, Mathf.Cos(a) / rig.HeadR.y, Mathf.Sin(a) / rig.HeadR.z).normalized;
                            Spike(b, basep, nrm + V(0, 0, -0.35f), 0.17f + 0.04f * Mathf.Sin(i * 1.3f), 0.025f, 0.06f, mh, dark, light);
                        }
                    break;
                case Kind.Spikes:
                    if (!top)
                        for (int i = 0; i < 13; i++)
                        {
                            float th = i * 2.399f, lat = 0.35f + 0.6f * ((i * 0.618f) % 1f);   // a golden-angle scatter over the top
                            if (Mathf.Sin(th) > 0.7f && lat < 0.6f) continue;   // keep the forehead clear
                            Vector3 n;
                            Vector3 p = HeadPoint(rig, lat, th, out n);
                            Spike(b, p + n * 0.03f, n + V(0, 0.4f, -0.15f), 0.15f, 0.045f, 0.045f, mh, dark, light);
                        }
                    else
                        for (int i = 0; i < 5; i++)
                        {
                            float th = Mathf.PI * 1.5f + (i - 2) * 0.45f;   // round the back below the brim
                            Vector3 n;
                            Vector3 p = HeadPoint(rig, -0.05f, th, out n);
                            Spike(b, p + n * 0.02f, n + V(0, -0.3f, 0), 0.1f, 0.04f, 0.04f, mh, dark, light);
                        }
                    break;
            }
        }

        // ---------------------------------------------------------------- long hair

        /// <summary>
        /// Long hair (12.1: "straight" is the new-save default, parted in the middle, to mid-back; "long" has a soft fringe and ends at the shoulder blades; "wavy" is shorter and waved):
        /// a curtain from the back of the head down past the shoulders, lying on her back (placed from the body's landmarks), and two side panels
        /// that frame the face from the temples down over the front of the shoulders. Straight: smooth, cut almost straight across. Wavy: shorter, with waves along it.
        /// </summary>
        static void LongHair(Build12 b, Human12.Rig rig, Mat12 mh, Color dark, Color light, int style)
        {
            if (People38.Hair) { LongHair38(b, rig, mh, dark, light, style); return; }   // PEOPLE38
            bool waves = style == 2;
            Prop12 p = rig.Pr;
            float H = p.H, s = rig.HeadS;
            Vector3 hc = rig.HeadC;
            float backZ = -(p.ChestD + 0.016f) * H;   // model: just off her back
            // straight: mid-back; long: the shoulder blades, cut in a soft curve; wavy: just past the shoulders
            float endY = style == 0 ? Mathf.Lerp(p.WaistY, p.ChestY, 0.35f) : (style == 1 ? Mathf.Lerp(p.WaistY, p.ChestY, 0.85f) : Mathf.Lerp(p.ChestY, p.NeckBase, 0.15f));
            // the curtain: path in model space, converted to the head frame
            Vector3 c0 = hc + V(0f, -0.05f, -rig.HeadR.z * 0.72f);
            Vector3 c1 = rig.ToHead(new Vector3(0f, p.NeckBase + 0.02f * H, backZ * 0.85f - 0.01f * H));
            Vector3 c2 = rig.ToHead(new Vector3(0f, p.ChestY + 0.02f * H, backZ - 0.004f * H));
            Vector3 c3 = rig.ToHead(new Vector3(0f, endY, backZ - 0.002f * H));
            float wHead = rig.HeadR.x * 0.95f, wBack = (p.ShoulderW * 0.82f * H) / s, thick = (0.016f * H) / s;
            s_R.Clear();
            Kit12.Path(s_R, new[] { c0, c1, c2, c3 }, 22, Vector3.right,
                t => new Vector2(Mathf.Lerp(wHead, wBack, Kit12.Smooth(0f, 0.45f, t)) * (1f - 0.08f * t) * (1f - 0.3f * Kit12.Smooth(0.72f, 1f, t)),
                                 Mathf.Lerp(rig.HeadR.z * 0.32f, thick, Kit12.Smooth(0f, 0.35f, t)) * (1f - 0.7f * Kit12.Smooth(0.6f, 1f, t))),   // r4: thins and narrows to a soft end
                mh, false, true, 0.75f, null, 4);
            int from = Kit12.Sweep(b, s_R, 30, waves ? (ri, a, cs, sn) => 1f + 0.06f * Mathf.Sin(s_R[ri].T * 26f + cs * 2f) * Kit12.Smooth(0.2f, 0.5f, s_R[ri].T) : (Kit12.RadiusFn)null);
            // 12.1 r5 (CHAR12e, TESTER 12.1 P2-2): the curtain's top stood off the back of the head as a flat slab (from three-quarter views its sides stuck out past
            // the skull). Beside and behind the head it is now drawn in round the head: anything past the hair's own surface is pulled in toward the head's centre,
            // fully at the crown and ears, fading out by the nape, so the curtain grows out of the back of the hair.
            Vector3 hr = rig.HeadR;
            for (int i = from; i < b.Count; i++)
            {
                Vector3 q = b.P[i] - hc;
                float ex = q.x / hr.x, ey = q.y / hr.y, ez = q.z / hr.z, r = Mathf.Sqrt(ex * ex + ey * ey + ez * ez);
                float w = Kit12.Smooth(-0.95f, -0.45f, ey);
                const float lim = 1.1f;
                if (w <= 0f || r <= lim) continue;
                float r2 = lim + (r - lim) * 0.25f;
                b.P[i] = hc + q * Mathf.Lerp(1f, r2 / r, w);
            }
            Paint(b, from, dark, light);
            // side panels: from the temples, down beside the face, over the shoulders onto the chest
            for (int sd = -1; sd <= 1; sd += 2)
            {
                Vector3 t0 = hc + V(sd * rig.HeadR.x * 0.9f, 0.12f, -0.04f);
                Vector3 t1 = hc + V(sd * rig.HeadR.x * 1.0f, -0.45f, -0.06f);
                // r4: the locks fall in front of the shoulders, close to the neck, and taper to soft ends on the chest (r3: flat flaps out over the shoulders)
                Vector3 t2 = rig.ToHead(new Vector3(sd * (p.ShoulderW * 0.5f) * H, p.NeckBase + 0.008f * H, 0.012f * H));
                Vector3 t3 = rig.ToHead(Human12.OnFront(p.NeckBase - (waves ? 0.05f : (style == 0 ? 0.11f : 0.08f)) * H, sd * p.ShoulderW * H * 0.44f, 0.02f * H));
                float wd = (0.03f * H) / s, th = (0.011f * H) / s;
                s_R.Clear();
                Kit12.Path(s_R, new[] { t0, t1, t2, t3 }, 16, Vector3.forward,
                    // 12.1 r5 (TESTER 12.1 P2-2: the locks still ended in rolls at the shoulders): they taper almost to a point, so the end is a soft tip, not a roll
                    t => new Vector2(Mathf.Lerp(0.07f, wd, Kit12.Smooth(0f, 0.5f, t)) * (1f - 0.88f * Kit12.Smooth(0.5f, 1f, t)), Mathf.Lerp(0.05f, th, Kit12.Smooth(0f, 0.5f, t)) * (1f - 0.8f * Kit12.Smooth(0.55f, 1f, t))),
                    mh, false, true, 0.85f, null, 4);
                int f2 = Kit12.Sweep(b, s_R, 14, waves ? (ri, a, cs, sn) => 1f + 0.08f * Mathf.Sin(s_R[ri].T * 18f) * Kit12.Smooth(0.3f, 0.6f, s_R[ri].T) : (Kit12.RadiusFn)null);
                Paint(b, f2, dark, light);
            }
        }

        /// <summary>A braid down her back: tied at the nape, a chain of slanted lobes alternating left and right, a tie and a little tuft at the end.</summary>
        static void Braid(Build12 b, Human12.Rig rig, Mat12 mh, Color dark, Color light)
        {
            Prop12 p = rig.Pr;
            float H = p.H;
            Vector3 hc = rig.HeadC;
            Vector3 top = hc + V(0f, -0.12f, -rig.HeadR.z * 0.92f);
            Vector3 bottom = rig.ToHead(new Vector3(0f, Mathf.Lerp(p.WaistY, p.ChestY, 0.5f), -(p.ChestD + 0.024f) * H));
            Vector3 mid = rig.ToHead(new Vector3(0f, p.NeckBase - 0.01f * H, -(p.ChestD * 0.9f + 0.026f) * H));
            Vector3[] path = { top, mid, bottom };
            const int n = 9;
            for (int i = 0; i < n; i++)
            {
                float t = (i + 0.5f) / n;
                Vector3 c = Kit12.Curve(path, t);
                Vector3 d = (Kit12.Curve(path, Mathf.Min(1f, t + 0.02f)) - Kit12.Curve(path, Mathf.Max(0f, t - 0.02f))).normalized;
                float r = Mathf.Lerp(0.085f, 0.055f, t);
                Vector3 side = Vector3.right * ((i % 2 == 0) ? 1f : -1f) * r * 0.35f;
                s_R.Clear();
                Kit12.Ellipsoid(s_R, c + side, (d + side.normalized * 0.6f).normalized, Vector3.forward, r * 0.95f, r * 0.8f, r * 0.62f, mh, 9);
                int f = Kit12.Sweep(b, s_R, 14);
                Paint(b, f, dark, light);
            }
            Vector3 end = Kit12.Curve(path, 1f), endDir = (end - Kit12.Curve(path, 0.95f)).normalized;
            Kit12.Torus(b, s_Tmp, end, endDir, Vector3.right, 0.04f, 0.04f, 0.016f, 0.016f, Mat12.Cloth(Hex("#ff7fa8")), 18, 8);
            Ball(b, end + endDir * 0.06f, 0.05f, mh, dark, light, false, 0.08f);
            Kit12.Torus(b, s_Tmp, top + V(0, -0.02f, -0.02f), new Vector3(0f, -0.3f, -1f), Vector3.right, 0.07f, 0.06f, 0.018f, 0.018f, Mat12.Cloth(Hex("#ff7fa8")), 18, 8);
        }

        // ---------------------------------------------------------------- hats

        /// <summary>The hat, in the head frame, in its picked colour (13 shapes; "none" draws nothing).</summary>
        public static void Hat(Build12 b, Human12.Rig rig, string hat, Color hatC)
        {
            if (hat == null || hat == "none") return;
            if (hat == BakerOutfit.HatKey) { BakerOutfit.Hat(b, rig, RingAt(rig, 0.16f)); return; }   // POL34
            Vector3 hc = rig.HeadC;
            float R = rig.HeadR.y;
            Mat12 mHat = hat == "beanie" ? Mat12.Knitted(hatC) : Mat12.Cloth(hatC);
            Color hd = AvatarColors.Shade(hatC, 0.08f), hl = AvatarColors.Tint(hatC, 0.06f);
            Color dk = AvatarColors.Shade(hatC, 0.28f), lt = AvatarColors.Tint(hatC, 0.45f), pc = AvatarColors.Contrast(hatC);
            switch (hat)
            {
                case "beanie":
                {
                    Shell(b, rig, (phiN, phi) => 0.02f - 0.06f * Kit12.Smooth(0.5f, 1f, phiN), (sx, phiN, phi, y) => R * 0.13f * Edge(sx, 0.86f) + 0.004f, mHat, hd, hl, 22, 64);
                    Vector2 rr = RingAt(rig, 0.02f);
                    Kit12.Torus(b, s_Tmp, new Vector3(0f, hc.y + R * 0.02f + 0.03f, hc.z), Vector3.up, Vector3.right, rr.x * 1.12f, rr.y * 1.12f, 0.035f, 0.05f, Mat12.Knitted(AvatarColors.Shade(hatC, 0.12f)), 40, 10);
                    Ball(b, hc + V(0, R * 1.14f + 0.05f, -0.02f), 0.075f, Mat12.Knitted(lt), Color.clear, Color.clear, false, 0.12f);
                    break;
                }
                case "cap":
                {
                    Shell(b, rig, (phiN, phi) => 0.14f - 0.06f * Kit12.Smooth(0.5f, 1f, phiN), (sx, phiN, phi, y) => R * 0.1f * Edge(sx, 0.86f) + 0.004f, mHat, hd, hl, 22, 64);
                    Vector2 rr = RingAt(rig, 0.14f);
                    float yb = hc.y + R * 0.14f;
                    s_R.Clear();
                    Kit12.Ellipsoid(s_R, new Vector3(0f, yb + 0.005f, hc.z + rr.y * 1.02f + 0.07f), new Vector3(0f, 1f, -0.18f), Vector3.right, 0.016f, 0.22f, 0.16f, Mat12.Cloth(dk), 9, 0.9f);
                    Kit12.Sweep(b, s_R, 32);
                    Ball(b, hc + V(0, R * 1.12f, -0.01f), 0.032f, Mat12.Cloth(dk), Color.clear, Color.clear, false, 0f);
                    break;
                }
                case "bucket":
                case "sunhat":
                {
                    bool sun = hat == "sunhat";
                    Shell(b, rig, (phiN, phi) => 0.14f - 0.04f * Kit12.Smooth(0.5f, 1f, phiN), (sx, phiN, phi, y) => R * (sun ? 0.09f : 0.12f) * Edge(sx, 0.86f) + 0.004f, mHat, hd, hl, 22, 64);
                    Vector2 rr = RingAt(rig, 0.14f);
                    float yb = hc.y + R * 0.14f;
                    float wide = sun ? 1.85f : 1.42f;
                    // the brim: a wide ring sloping down to its edge, its top face and its underside
                    s_R.Clear();
                    for (int i = 0; i <= 6; i++)
                    {
                        float t = i / 6f, k = Mathf.Lerp(1.0f, wide, t);
                        s_R.Add(new Ring { C = new Vector3(0f, yb - 0.01f - (sun ? 0.03f : 0.07f) * t * t, hc.z), S = Vector3.right, U = Vector3.forward, Rs = rr.x * k, Ru = rr.y * k, E = 1f, T = t * 0.5f, M = mHat });
                    }
                    for (int i = 6; i >= 0; i--)
                    {
                        Ring g = s_R[i]; g.C += Vector3.up * 0.018f; g.T = 0.5f + (6 - i) / 12f; s_R.Add(g);
                    }
                    Kit12.Sweep(b, s_R, 48);
                    Kit12.Torus(b, s_Tmp, new Vector3(0f, yb + 0.035f, hc.z), Vector3.up, Vector3.right, rr.x * 1.02f, rr.y * 1.02f, 0.012f, 0.03f, Mat12.Cloth(sun ? pc : dk), 40, 8);
                    break;
                }
                case "beret":
                {
                    // a soft flat disc tipped to one side, with a little stalk
                    if (BeretSits) Shell(b, rig, (phiN, phi) => 0.45f, (sx, phiN, phi, y) => R * 0.1f * Edge(sx, 0.86f) + 0.004f, mHat, hd, hl, 14, 48);   // POL34
                    s_R.Clear();
                    Kit12.Ellipsoid(s_R, hc + V(0.05f, R * 0.88f, -0.03f), new Vector3(0.2f, 1f, 0f), Vector3.right, 0.09f, rig.HeadR.x * 1.22f, rig.HeadR.z * 1.22f, mHat, 12, 0.9f);
                    Kit12.Sweep(b, s_R, 40);
                    Vector2 rr = RingAt(rig, 0.45f);
                    Kit12.Torus(b, s_Tmp, new Vector3(0f, hc.y + R * 0.45f, hc.z), Vector3.up, Vector3.right, rr.x * 1.02f, rr.y * 1.02f, 0.014f, 0.022f, Mat12.Cloth(dk), 40, 8);
                    Ball(b, hc + V(0.1f, R * 1.15f, -0.03f), 0.028f, Mat12.Cloth(dk), Color.clear, Color.clear, false, 0f);
                    break;
                }
                case "tophat":
                {
                    Vector2 rr = RingAt(rig, 0.45f);
                    float yb = hc.y + R * 0.45f;
                    s_R.Clear();
                    Kit12.Path(s_R, new[] { new Vector3(0f, yb - 0.02f, hc.z), new Vector3(0f, yb + 0.5f, hc.z) }, 6, Vector3.right, t => new Vector2(rr.x * 1.02f * (1f + 0.05f * t), rr.y * 1.02f * (1f + 0.05f * t)), Mat12.Shiny(hatC), false, true, 0.95f, null, 3);
                    Kit12.Sweep(b, s_R, 36);
                    Kit12.Torus(b, s_Tmp, new Vector3(0f, yb, hc.z), Vector3.up, Vector3.right, rr.x * 1.42f, rr.y * 1.42f, 0.13f, 0.014f, Mat12.Shiny(hatC), 40, 8);
                    Kit12.Torus(b, s_Tmp, new Vector3(0f, yb + 0.06f, hc.z), Vector3.up, Vector3.right, rr.x * 1.04f, rr.y * 1.04f, 0.012f, 0.04f, Mat12.Cloth(pc), 40, 8);
                    break;
                }
                case "headband":
                    Band(b, rig, 0.5f, -0.4f, 0.03f, 0.028f, mHat);
                    break;
                case "catears":
                    Band(b, rig, 0.5f, -0.4f, 0.022f, 0.022f, mHat);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Vector3 n;
                        Vector3 p0 = HeadPoint(rig, 0.82f, Mathf.PI * 0.5f + s * 0.75f, out n);
                        Vector3 dir = (n + V(s * 0.25f, 0.6f, 0f)).normalized;
                        Ear(b, p0, dir, 0.2f, 0.095f, 0.026f, mHat, Mat12.Cloth(Hex("#ffb3c8")));
                    }
                    break;
                case "bow":
                {
                    // a big bow on the side of the crown: two loops and a knot, two short tails
                    Vector3 n;
                    Vector3 at = HeadPoint(rig, 0.78f, Mathf.PI * 0.5f + 0.75f, out n);
                    at += n * 0.03f;
                    Vector3 across = Vector3.Cross(n, Vector3.forward).normalized;
                    for (int s = -1; s <= 1; s += 2)
                    {
                        s_R.Clear();
                        Kit12.Ellipsoid(s_R, at + across * s * 0.11f + n * 0.01f, (across * s + n * 0.2f).normalized, Vector3.forward, 0.1f, 0.07f, 0.035f, mHat, 11);
                        Kit12.Sweep(b, s_R, 20);
                        s_R.Clear();
                        Kit12.Path(s_R, new[] { at, at + across * s * 0.05f - n * 0.05f, at + across * s * 0.08f - n * 0.13f }, 6, Vector3.forward, t => new Vector2(Mathf.Lerp(0.025f, 0.035f, t), 0.012f), mHat, true, true, 1f, null, 2);
                        Kit12.Sweep(b, s_R, 10);
                    }
                    Ball(b, at + n * 0.02f, 0.042f, Mat12.Cloth(dk), Color.clear, Color.clear, false, 0f);
                    break;
                }
                case "partyhat":
                {
                    Vector3 basep = hc + V(0f, R * 0.88f, -0.02f);
                    Vector3 dir = new Vector3(0f, 1f, 0.12f).normalized;
                    s_R.Clear();
                    Kit12.Path(s_R, new[] { basep, basep + dir * 0.42f }, 10, Vector3.right, t => new Vector2(Mathf.Lerp(0.15f, 0.012f, t), Mathf.Lerp(0.15f, 0.012f, t)), Mat12.Cloth(hatC, 2), true, true, 1f, null, 3);
                    Kit12.Sweep(b, s_R, 28);
                    Kit12.Torus(b, s_Tmp, basep, dir, Vector3.right, 0.15f, 0.15f, 0.022f, 0.022f, Mat12.Cloth(lt), 28, 8);
                    Ball(b, basep + dir * 0.45f, 0.05f, Mat12.Cloth(lt), Color.clear, Color.clear, false, 0.12f);
                    break;
                }
                case "flowers":
                {
                    Color yel = Hex("#ffd34e"), leaf = Hex("#4fb870");
                    for (int i = 0; i < 11; i++)
                    {
                        float th = i / 11f * Mathf.PI * 2f;
                        float uy = Mathf.Lerp(0.05f, 0.5f, 0.5f + 0.5f * Mathf.Sin(th));   // over the forehead, lower at the back
                        Vector3 n;
                        Vector3 p = HeadPoint(rig, uy, th, out n) + n * 0.045f;
                        Flower(b, p, n, 0.055f, mHat.With(i % 3 == 1 ? AvatarColors.Tint(hatC, 0.35f) : hatC), yel);
                        Vector3 q = HeadPoint(rig, uy - 0.02f, th + 0.28f, out n) + n * 0.03f;
                        s_R.Clear();
                        Kit12.Ellipsoid(s_R, q, (Vector3.Cross(n, Vector3.up) + n * 0.3f).normalized, n, 0.035f, 0.016f, 0.008f, Mat12.Cloth(leaf), 7);
                        Kit12.Sweep(b, s_R, 10);
                    }
                    break;
                }
                case "headphones":
                {
                    Color lc = AvatarColors.Lift(hatC, 0.34f);
                    Mat12 band = Mat12.Shiny(AvatarColors.Shade(lc, 0.2f)), cup = Mat12.Shiny(lc), pad = Mat12.Cloth(AvatarColors.Tint(lc, 0.4f));
                    var pts = new Vector3[9];
                    for (int i = 0; i < 9; i++)
                    {
                        float a = Mathf.Lerp(-1f, 1f, i / 8f) * Mathf.PI * 0.5f;   // ear, over the crown, ear
                        pts[i] = hc + new Vector3(Mathf.Sin(a) * (rig.HeadR.x + 0.06f), Mathf.Cos(a) * (R + 0.06f) - 0.02f, -0.02f);
                    }
                    s_R.Clear();
                    Kit12.Path(s_R, pts, 24, Vector3.forward, t => new Vector2(0.035f, 0.018f), band, true, true, 0.8f, null, 3);
                    Kit12.Sweep(b, s_R, 12);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Vector3 c = hc + new Vector3(s * (rig.HeadR.x + 0.05f), -0.06f, -0.02f);
                        s_R.Clear();
                        Kit12.Path(s_R, new[] { c - Vector3.right * s * 0.04f, c + Vector3.right * s * 0.04f }, 4, Vector3.forward, t => new Vector2(0.11f, 0.13f), cup, true, true, 0.8f, null, 3);
                        Kit12.Sweep(b, s_R, 24);
                        Kit12.Torus(b, s_Tmp, c - Vector3.right * s * 0.04f, Vector3.right, Vector3.forward, 0.08f, 0.1f, 0.025f, 0.02f, pad, 24, 8);
                    }
                    break;
                }
                case "crown":
                {
                    Mat12 gold = Mat12.Metal(hatC), gem = Mat12.Gloss(pc, 0.92f);
                    Vector2 rr = RingAt(rig, 0.62f);
                    float yb = hc.y + R * 0.62f;
                    s_R.Clear();
                    Kit12.Path(s_R, new[] { new Vector3(0f, yb - 0.02f, hc.z), new Vector3(0f, yb + 0.08f, hc.z) }, 4, Vector3.right, t => new Vector2(rr.x * (1.02f + 0.06f * t), rr.y * (1.02f + 0.06f * t)), gold, false, false);
                    Kit12.Sweep(b, s_R, 40);
                    for (int i = 0; i < 7; i++)
                    {
                        float th = i / 7f * Mathf.PI * 2f + Mathf.PI * 0.5f;
                        Vector3 bp = new Vector3(Mathf.Cos(th) * rr.x * 1.08f, yb + 0.07f, hc.z + Mathf.Sin(th) * rr.y * 1.08f);
                        s_R.Clear();
                        Kit12.Path(s_R, new[] { bp, bp + new Vector3(Mathf.Cos(th) * 0.02f, 0.11f, Mathf.Sin(th) * 0.02f) }, 6, Vector3.up, t => new Vector2(Mathf.Lerp(0.04f, 0.004f, t), Mathf.Lerp(0.022f, 0.004f, t)), gold, false, true, 1f, null, 2);
                        Kit12.Sweep(b, s_R, 10);
                        Ball(b, bp + new Vector3(Mathf.Cos(th), 0f, Mathf.Sin(th)) * 0.018f + Vector3.down * 0.045f, 0.024f, gem, Color.clear, Color.clear, false, 0f);
                    }
                    break;
                }
                case "santa":
                {
                    // 12X.2 (XMASWEAR): a generic red Santa hat in the picked colour: a snug crown, a fluffy white band, and a long cone that flops over the back with a white pom
                    Shell(b, rig, (phiN, phi) => 0.07f - 0.05f * Kit12.Smooth(0.5f, 1f, phiN), (sx, phiN, phi, y) => R * 0.12f * Edge(sx, 0.86f) + 0.004f, mHat, hd, hl, 22, 64);
                    Vector2 rr = RingAt(rig, 0.07f);
                    Color white = Hex("#fbf8f2");
                    Mat12 fluff = Mat12.Fur(white, 0.25f);
                    Kit12.Torus(b, s_Tmp, new Vector3(0f, hc.y + R * 0.07f + 0.02f, hc.z), Vector3.up, Vector3.right, rr.x * 1.1f, rr.y * 1.1f, 0.045f, 0.06f, fluff, 40, 10);
                    Vector3 c0 = hc + V(0f, R * 0.92f, -0.02f), c1 = hc + V(0f, R * 1.55f, -0.2f), c2 = hc + V(0.04f, R * 1.25f, -0.55f), c3 = hc + V(0.05f, R * 0.8f, -0.66f);
                    s_R.Clear();
                    Kit12.Path(s_R, new[] { c0, c1, c2, c3 }, 22, Vector3.right, t => { float r = Mathf.Lerp(rr.x * 0.74f, 0.035f, Mathf.Pow(t, 0.75f)); return new Vector2(r, r * 0.95f); }, mHat, false, true, 1f, null, 4);
                    Kit12.Sweep(b, s_R, 28);
                    Ball(b, c3 + V(0f, -0.02f, -0.01f), 0.075f, fluff, Color.clear, Color.clear, false, 0.12f);
                    break;
                }
                case "elf":
                {
                    // a pointed elf hat in the picked colour: a tall bent cone, a zig-zag-free contrast band and a little gold bell on the tip
                    Shell(b, rig, (phiN, phi) => 0.07f - 0.05f * Kit12.Smooth(0.5f, 1f, phiN), (sx, phiN, phi, y) => R * 0.1f * Edge(sx, 0.86f) + 0.004f, mHat, hd, hl, 22, 64);
                    Vector2 rr = RingAt(rig, 0.07f);
                    Kit12.Torus(b, s_Tmp, new Vector3(0f, hc.y + R * 0.07f + 0.02f, hc.z), Vector3.up, Vector3.right, rr.x * 1.1f, rr.y * 1.1f, 0.03f, 0.04f, Mat12.Cloth(pc), 40, 8);
                    Vector3 c0 = hc + V(0f, R * 0.9f, -0.02f), c1 = hc + V(0f, R * 1.55f, -0.03f), c2 = hc + V(0.03f, R * 2.15f, -0.1f), c3 = hc + V(0.1f, R * 2.55f, -0.22f);
                    s_R.Clear();
                    Kit12.Path(s_R, new[] { c0, c1, c2, c3 }, 22, Vector3.right, t => { float r = Mathf.Lerp(rr.x * 0.8f, 0.012f, Mathf.Pow(t, 0.85f)); return new Vector2(r, r * 0.95f); }, mHat, false, true, 1f, null, 3);
                    Kit12.Sweep(b, s_R, 28);
                    Ball(b, c3 + V(0.01f, -0.015f, -0.01f), 0.045f, Mat12.Metal(Hex("#ffc533")), Color.clear, Color.clear, false, 0f);
                    break;
                }
                case "antlers":
                {
                    // a reindeer antlers headband: a dark band and two antlers (a beam and two tines each) in the picked colour
                    Band(b, rig, 0.5f, -0.4f, 0.022f, 0.022f, Mat12.Cloth(AvatarColors.Shade(hatC, 0.4f)));
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Vector3 n;
                        Vector3 p0 = HeadPoint(rig, 0.8f, Mathf.PI * 0.5f + s * 0.95f, out n);
                        Vector3 dir = (n + V(s * 0.2f, 0.9f, -0.1f)).normalized;
                        Mat12 ant = Mat12.Cloth(hatC, 0, 0.3f);
                        Spike(b, p0, dir, 0.44f, 0.03f, 0.03f, ant, dk, lt);
                        for (int k = 0; k < 2; k++)
                        {
                            float f = k == 0 ? 0.42f : 0.74f;
                            Vector3 tb = p0 + dir * 0.44f * f;
                            Vector3 td = (dir + V(s * 0.75f, 0.1f, k == 0 ? 0.9f : -0.6f)).normalized;
                            Spike(b, tb, td, k == 0 ? 0.2f : 0.16f, 0.022f, 0.022f, ant, dk, lt);
                        }
                    }
                    break;
                }
                case "earmuffs":
                {
                    // fluffy earmuffs: a thin band over the crown and a round fluffy cup on each ear, in the picked colour
                    Mat12 band = Mat12.Shiny(AvatarColors.Shade(hatC, 0.45f));
                    var pts = new Vector3[9];
                    for (int i = 0; i < 9; i++)
                    {
                        float a = Mathf.Lerp(-1f, 1f, i / 8f) * Mathf.PI * 0.5f;
                        pts[i] = hc + new Vector3(Mathf.Sin(a) * (rig.HeadR.x + 0.07f), Mathf.Cos(a) * (R + 0.06f) - 0.02f, -0.02f);
                    }
                    s_R.Clear();
                    Kit12.Path(s_R, pts, 24, Vector3.forward, t => new Vector2(0.03f, 0.016f), band, true, true, 0.8f, null, 3);
                    Kit12.Sweep(b, s_R, 12);
                    for (int s = -1; s <= 1; s += 2)
                        Ball(b, hc + new Vector3(s * (rig.HeadR.x + 0.075f), -0.06f, -0.02f), 0.125f, Mat12.Fur(hatC, 0.3f), Color.clear, Color.clear, false, 0.1f);
                    break;
                }
                default:
                    Band(b, rig, 0.5f, -0.4f, 0.03f, 0.028f, mHat);
                    break;
            }
        }

        /// <summary>A band round the head: at height <paramref name="uyFront"/> over the forehead, <paramref name="uyBack"/> at the back, lifted off the hair.</summary>
        static void Band(Build12 b, Human12.Rig rig, float uyFront, float uyBack, float tube, float tubeUp, Mat12 m)
        {
            const int n = 40;
            s_Tmp.Clear();
            Vector3 cen = rig.HeadC;
            for (int i = 0; i <= n; i++)
            {
                float th = i / (float)n * Mathf.PI * 2f;
                float f = 0.5f + 0.5f * Mathf.Sin(th);   // 1 at the front (th = pi/2), 0 at the back
                Vector3 nn;
                Vector3 c = HeadPoint(rig, Mathf.Lerp(uyBack, uyFront, f), th, out nn) + nn * (rig.HeadR.y * 0.075f + tube * 0.6f);
                float th2 = th + 0.02f;
                Vector3 n2;
                Vector3 c2 = HeadPoint(rig, Mathf.Lerp(uyBack, uyFront, 0.5f + 0.5f * Mathf.Sin(th2)), th2, out n2) + n2 * (rig.HeadR.y * 0.075f + tube * 0.6f);
                Vector3 d = (c2 - c).normalized;
                Vector3 radial = nn - d * Vector3.Dot(nn, d); radial.Normalize();
                s_Tmp.Add(new Ring { C = c, S = radial, U = Vector3.Cross(d, radial).normalized, Rs = tube * 0.6f, Ru = tubeUp, E = 1f, T = i / (float)n, M = m });
            }
            Kit12.Sweep(b, s_Tmp, 8);
        }

        static void Ear(Build12 b, Vector3 basep, Vector3 dir, float len, float w, float th, Mat12 outer, Mat12 inner)
        {
            Vector3 side = Vector3.Cross(dir, Vector3.forward).normalized;
            s_R.Clear();
            Kit12.Path(s_R, new[] { basep, basep + dir * len * 0.55f, basep + dir * len }, 10, side, t => new Vector2(Mathf.Lerp(w, 0.006f, Mathf.Pow(t, 0.85f)), Mathf.Lerp(th, 0.006f, t)), outer, true, true, 1f, null, 3);
            Kit12.Sweep(b, s_R, 14, null, (int r, float a, Vector3 p, ref Mat12 m) => { if (Mathf.Sin(a * 6.2831853f) > 0.35f && s_R[r].T > 0.12f && s_R[r].T < 0.8f) m = inner; });
        }

        static void Flower(Build12 b, Vector3 c, Vector3 n, float r, Mat12 petal, Color heart)
        {
            Vector3 u = Vector3.Cross(n, Vector3.up); if (u.sqrMagnitude < 1e-4f) u = Vector3.right; u.Normalize();
            Vector3 v = Vector3.Cross(n, u);
            for (int k = 0; k < 5; k++)
            {
                float a = k / 5f * Mathf.PI * 2f;
                Vector3 d = u * Mathf.Cos(a) + v * Mathf.Sin(a);
                s_R.Clear();
                Kit12.Ellipsoid(s_R, c + d * r * 0.55f, d, n, r * 0.55f, r * 0.38f, r * 0.16f, petal, 7);
                Kit12.Sweep(b, s_R, 10);
            }
            Ball(b, c + n * r * 0.15f, r * 0.32f, Mat12.Cloth(heart), Color.clear, Color.clear, false, 0f);
        }

        static void Spike(Build12 b, Vector3 basep, Vector3 dir, float len, float r0, float r1, Mat12 m, Color dark, Color light)
        {
            dir.Normalize();
            Vector3 side = Vector3.Cross(dir, Vector3.forward); if (side.sqrMagnitude < 1e-4f) side = Vector3.right;
            s_R.Clear();
            Kit12.Path(s_R, new[] { basep - dir * 0.03f, basep + dir * len * 0.5f, basep + dir * len }, 8, side.normalized, t => new Vector2(Mathf.Lerp(r0, 0.004f, Mathf.Pow(t, 0.8f)), Mathf.Lerp(r1, 0.004f, Mathf.Pow(t, 0.8f))), m, false, true, 1f, null, 2);
            int f = Kit12.Sweep(b, s_R, 10);
            Paint(b, f, dark, light);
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
            uy = Mathf.Clamp(uy, -1f, 1f);
            float k = Mathf.Sqrt(Mathf.Max(0f, 1f - uy * uy));
            float rx = rig.HeadR.x * Face12.JawX(rig, uy), rz = rig.HeadR.z * Face12.JawZ(rig, uy), ry = rig.HeadR.y;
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
                    Mat12 mm = m;
                    mm.C = Color.Lerp(dark, light, Kit12.Smooth(-0.7f, 0.95f, uy));
                    if (s_Strands && !tuck) Shell38(th, phi, sx, uy, ref t, ref mm.C);   // PEOPLE38
                    s_GP[i] = p + nn * t;
                    s_GM[i] = mm;
                    s_GU[i] = new Vector2(th * rig.HeadR.x, sx * arc);
                }
            }
            Kit12.Grid(b, R, cols, s_GP, s_GM, s_GU, rig.HeadC);
        }

        /// <summary>The head's ring radii (x, z) at a height uy (-1..1), grown by the hair.</summary>
        static Vector2 RingAt(Human12.Rig rig, float uy)
        {
            float k = Mathf.Sqrt(Mathf.Max(0f, 1f - uy * uy));
            return new Vector2(rig.HeadR.x * k * Face12.JawX(rig, uy) * 1.08f, rig.HeadR.z * k * Face12.JawZ(rig, uy) * 1.08f);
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
            if (People38.Hair) Ends38(b, from, 16, 0.02f, 0.22f, 6, 3);   // PEOPLE38
            if (tie)
            {
                Vector3 dir = (Kit12.Curve(pts, 0.06f) - pts[0]).normalized;
                Kit12.Torus(b, s_Tmp, Kit12.Curve(pts, 0.05f), dir, Vector3.right, r0 * 1.05f, r0 * 0.95f, 0.02f, 0.02f, Mat12.Cloth(Hex("#ff7fa8")), 20, 8);
            }
        }

        /// <summary>A round volume (bun, pom pom, curl, puff); <paramref name="bumpy"/> sets how lumpy it is.</summary>
        public static void Ball(Build12 b, Vector3 c, float r, Mat12 m, Color dark, Color light, bool ring, float bumpy)
        {
            s_R.Clear();
            Kit12.Ellipsoid(s_R, c, Vector3.up, Vector3.right, r * 0.92f, r, r, m, 14);
            float bp = bumpy;
            int from = Kit12.Sweep(b, s_R, 24, bp > 0f ? (int ri, float a, float cs, float sn) => 1f + bp * Mathf.Sin(a * 6.283f * 5f) * Mathf.Sin(s_R[ri].T * 9f) + bp * 0.5f * Mathf.Sin(a * 6.283f * 9f + 1f) * Mathf.Sin(s_R[ri].T * 15f) : (Kit12.RadiusFn)null);
            if (dark.a > 0f) Paint(b, from, dark, light);
            if (ring) Kit12.Torus(b, s_Tmp, c - Vector3.up * r * 0.75f, Vector3.up, Vector3.right, r * 0.62f, r * 0.62f, 0.02f, 0.02f, Mat12.Cloth(Hex("#ff7fa8")), 20, 8);
        }
    }
}
