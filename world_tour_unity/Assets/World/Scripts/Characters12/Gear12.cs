using System.Collections.Generic;
using UnityEngine;
using WorldTour.World.Wardrobe;

namespace WorldTour.World.Characters12
{
    /// <summary>
    /// Phase 12.1 (CHAR12b): what she carries and wears on her face, in the same one mesh: the 7 glasses (head frame, before the head goes onto the body), the 7 bags and
    /// the new-save crossbody waist bag (model space, from the torso's landmarks), and the 9 guitars (on her front, rigid on the chest, built only while she plays).
    /// Every id has its own shape and takes its picked colour.
    /// </summary>
    public static class Gear12
    {
        static readonly List<Ring> s_R = new List<Ring>(128);
        static Color Hex(string h) { Color c; ColorUtility.TryParseHtmlString(h, out c); return c; }
        static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }

        // ---------------------------------------------------------------- shapes

        /// <summary>A closed loop (a frame rim) round <paramref name="c"/> in the plane of <paramref name="right"/> and <paramref name="up"/>; <paramref name="e"/> below 1 squares it; <paramref name="shape"/> changes the radius by angle.</summary>
        static int Loop(Build12 b, Vector3 c, Vector3 right, Vector3 up, float rx, float ry, float e, float tube, float tubeD, Mat12 m, System.Func<float, Vector2> shape = null, int segs = 40)
        {
            s_R.Clear();
            Vector3 n = Vector3.Cross(right, up).normalized;
            for (int i = 0; i <= segs; i++)
            {
                float th = i / (float)segs * Mathf.PI * 2f;
                float cs = Mathf.Cos(th), sn = Mathf.Sin(th);
                float px = Mathf.Sign(cs) * Mathf.Pow(Mathf.Abs(cs), e), py = Mathf.Sign(sn) * Mathf.Pow(Mathf.Abs(sn), e);
                Vector2 k = shape != null ? shape(th) : Vector2.zero;
                Vector3 p = c + right * (rx * px + k.x) + up * (ry * py + k.y);
                Vector3 radial = (right * px + up * py).normalized;
                s_R.Add(new Ring { C = p, S = radial, U = n, Rs = tube, Ru = tubeD, E = 1f, T = i / (float)segs, M = m });
            }
            return Kit12.Sweep(b, s_R, 8);
        }

        /// <summary>A flat star (five points) facing <paramref name="n"/>: radius, thickness.</summary>
        public static int Star(Build12 b, Vector3 c, Vector3 n, float r, float th, Mat12 m)
        {
            s_R.Clear();
            Vector3 side = Vector3.Cross(Vector3.up, n); if (side.sqrMagnitude < 1e-6f) side = Vector3.right; side.Normalize();
            Kit12.Ellipsoid(s_R, c, n, side, th, r, r, m, 6, 0.6f);
            return Kit12.Sweep(b, s_R, 60, (ri, a, cs, sn) =>
            {
                float k = Mathf.Abs(((a + 0.25f) * 5f) % 1f - 0.5f) * 2f;   // 0 at a point (the top point straight up), 1 between
                return Mathf.Lerp(1f, 0.45f, k);
            });
        }

        static int Blob(Build12 b, Vector3 c, Vector3 axis, Vector3 side, float ra, float rs, float ru, Mat12 m, float e = 1f, int around = 20)
        {
            s_R.Clear();
            Kit12.Ellipsoid(s_R, c, axis, side, ra, rs, ru, m, 9, e);
            return Kit12.Sweep(b, s_R, around);
        }

        static void Rod(Build12 b, Vector3[] pts, float r, Mat12 m, int n = 10) { Human12.Rod(b, pts, r, m, n); }

        // ---------------------------------------------------------------- glasses (head frame)

        public static void Glasses(Build12 b, Human12.Rig rig, string key, Color pick)
        {
            if (key == null || key == "none") return;
            float kx = rig.HeadR.x / 0.41f, ky = rig.HeadR.y / 0.385f, f = kx * rig.EyeScale;
            float eyeY = rig.HeadC.y - 0.03f * ky, eyeX = 0.148f * kx + (rig.EyeScale - 1f) * 0.018f;
            Color lc = AvatarColors.Lift(pick, 0.3f);
            Mat12 frame = Mat12.Gloss(lc, 0.55f);
            Mat12 dark = Mat12.Gloss(Hex("#14121c"), 0.9f);
            float lr = 0.085f * f, tube = 0.012f * kx, lift = 0.045f * kx;
            Vector3 n;
            for (int s = -1; s <= 1; s += 2)
            {
                float ex = s * eyeX;
                Vector3 c = Face12.Surf(rig, ex, eyeY, lift, out n);
                c.z = Mathf.Max(c.z, Face12.Surf(rig, ex * 0.5f, eyeY, lift, out n).z - 0.01f * kx);
                n = Vector3.forward;
                Vector3 right = Vector3.right, up = Vector3.up;
                switch (key)
                {
                    case "round": Loop(b, c, right, up, lr, lr, 1f, tube, tube, frame); break;
                    case "square": Loop(b, c, right, up, lr * 1.05f, lr * 0.82f, 0.35f, tube * 1.2f, tube * 1.2f, frame); break;
                    case "cateye":
                        Loop(b, c, right, up, lr * 1.08f, lr * 0.8f, 0.7f, tube * 1.2f, tube * 1.2f, frame, th =>
                        {
                            float outx = Mathf.Cos(th) * s, upy = Mathf.Sin(th);
                            float w = Mathf.Max(0f, outx) * Mathf.Max(0f, upy);
                            return new Vector2(s * w * lr * 0.35f, w * lr * 0.45f);
                        });
                        break;
                    case "shades":
                        Blob(b, c + n * 0.004f * kx, n, right, 0.01f * kx, lr * 1.1f, lr * 0.82f, dark, 0.7f, 28);
                        Loop(b, c + n * 0.006f * kx, right, up, lr * 1.12f, lr * 0.84f, 0.7f, tube, tube, frame);
                        break;
                    case "star":
                        Star(b, c + n * 0.006f * kx, n, lr * 1.5f, 0.012f * kx, Mat12.Gloss(lc, 0.6f));
                        break;
                    case "goggles":
                        Blob(b, c + n * 0.006f * kx, n, right, 0.012f * kx, lr * 0.95f, lr * 0.95f, Mat12.Gloss(Hex("#9fd6ee"), 0.95f), 1f, 24);
                        Loop(b, c + n * 0.01f * kx, right, up, lr, lr, 1f, tube * 2.2f, tube * 2.6f, frame);
                        break;
                    case "visor":
                        break;
                    default:
                        Loop(b, c, right, up, lr, lr, 1f, tube, tube, frame); break;
                }
                if (key != "visor")
                {
                    // the arm back to the ear (goggles: a strap all round)
                    Vector3 outer = c + Vector3.right * s * lr * 1.05f;
                    Vector3 ear = rig.HeadC + new Vector3(s * (rig.HeadR.x * 1.02f), eyeY - rig.HeadC.y + 0.01f, -0.06f * kx);
                    if (key != "goggles") Rod(b, new[] { outer, Vector3.Lerp(outer, ear, 0.5f) + new Vector3(s * 0.01f * kx, 0f, 0f), ear }, tube * 0.9f, frame);
                }
            }
            if (key == "visor")
            {
                // a band round the head at the brow and a brim reaching forward
                Vector3 c = rig.HeadC + new Vector3(0f, eyeY - rig.HeadC.y + 0.16f * ky, 0f);
                Vector2 rr = new Vector2(rig.HeadR.x * 1.06f, rig.HeadR.z * 1.06f);
                Kit12.Torus(b, s_R, c, Vector3.up, Vector3.right, rr.x, rr.y, 0.012f * kx, 0.04f * ky, frame, 40, 8);
                Blob(b, c + new Vector3(0f, 0f, rr.y + 0.08f * kx), new Vector3(0f, 1f, -0.25f), Vector3.right, 0.01f * kx, 0.22f * kx, 0.12f * kx, Mat12.Gloss(AvatarColors.Tint(lc, 0.2f), 0.8f), 1f, 32);
            }
            else
            {
                // the bridge between the lenses
                Vector3 l = Face12.Surf(rig, -eyeX + lr * 0.95f, eyeY + 0.02f * ky, lift, out n), r = Face12.Surf(rig, eyeX - lr * 0.95f, eyeY + 0.02f * ky, lift, out n);
                Vector3 mid = Face12.Surf(rig, 0f, eyeY + 0.03f * ky, lift * 0.8f, out n);
                Rod(b, new[] { l, mid, r }, tube * (key == "goggles" ? 1.6f : 0.9f), frame);
                if (key == "goggles")
                {
                    // the strap round the back of the head
                    var pts = new Vector3[13];
                    for (int i = 0; i < 13; i++)
                    {
                        float th = Mathf.Lerp(-0.15f, Mathf.PI + 0.15f, i / 12f);
                        pts[i] = rig.HeadC + new Vector3(Mathf.Cos(th) * rig.HeadR.x * 1.08f, eyeY - rig.HeadC.y + 0.02f, -Mathf.Sin(th) * rig.HeadR.z * 1.08f);
                    }
                    Rod(b, pts, 0.02f * kx, Mat12.Cloth(AvatarColors.Shade(lc, 0.3f)), 24);
                }
            }
        }

        // ---------------------------------------------------------------- bags (model space)

        public static void Bag(Build12 b, Human12.Rig rig, string key, Color pick)
        {
            Items12.BagKind kind = Items12.BagOf(key);
            if (kind == Items12.BagKind.None) return;
            Prop12 p = rig.Pr;
            float H = rig.H, nb = p.NeckBase;
            Mat12 m = Mat12.Cloth(pick), d = Mat12.Cloth(AvatarColors.Shade(pick, 0.28f)), l = Mat12.Cloth(AvatarColors.Tint(pick, 0.4f));
            Mat12 metal = Mat12.Metal(Hex("#d9dbe8"));
            float g = 0.012f * H;
            int from = b.Count;
            switch (kind)
            {
                case Items12.BagKind.Backpack:
                case Items12.BagKind.BigPack:
                {
                    bool big = kind == Items12.BagKind.BigPack;
                    float hw = p.ChestW * H * (big ? 0.95f : 0.78f), hh = (big ? 0.15f : 0.11f) * H, dp = (big ? 0.06f : 0.042f) * H;
                    float y = p.ChestY - (big ? 0.03f : 0.04f) * H;
                    Vector3 c = Human12.OnBack(y, 0f, g + dp);
                    Human12.Patch(b, c, Vector3.back, Vector3.up, hw, hh, dp, m, 0.3f);
                    Human12.Patch(b, c + V(0, hh * 0.72f, -dp * 0.35f), V(0, 0.4f, -1f), Vector3.up, hw * 1.02f, hh * 0.32f, dp * 0.75f, d, 0.35f);
                    Human12.Patch(b, c + V(0, -hh * 0.35f, -dp * 0.95f), Vector3.back, Vector3.up, hw * 0.65f, hh * 0.38f, dp * 0.4f, d, 0.3f);
                    if (big)
                    {
                        // a bedroll on top
                        s_R.Clear();
                        Vector3 rc = c + V(0, hh + 0.03f * H, 0f);
                        Kit12.Path(s_R, new[] { rc - V(hw * 1.05f, 0, 0), rc + V(hw * 1.05f, 0, 0) }, 6, Vector3.up, t => new Vector2(0.03f * H, 0.03f * H), l, true, true, 1f, null, 3);
                        Kit12.Sweep(b, s_R, 20);
                    }
                    Straps(b, rig, d, g);
                    break;
                }
                case Items12.BagKind.HeartBag:
                {
                    float y = p.ChestY - 0.04f * H, r = 0.055f * H;
                    Vector3 c = Human12.OnBack(y, 0f, g + 0.03f * H);
                    for (int s = -1; s <= 1; s += 2) Blob(b, c + V(s * r * 0.62f, r * 0.35f, 0), Vector3.back, Vector3.right, 0.03f * H, r, r, m);
                    s_R.Clear();
                    Kit12.Ellipsoid(s_R, c + V(0, -r * 0.45f, 0), Vector3.back, Vector3.right, 0.03f * H, r * 1.05f, r * 1.05f, m, 9);
                    Kit12.Sweep(b, s_R, 24, (ri, a, cs, sn) => sn < 0f ? 1f + 0.35f * (-sn) * (1f - Mathf.Abs(cs)) : 1f);
                    Straps(b, rig, l, g);
                    break;
                }
                case Items12.BagKind.StarBag:
                {
                    Vector3 c = Human12.OnBack(p.ChestY - 0.03f * H, 0f, g + 0.025f * H);
                    Star(b, c, Vector3.back, 0.12f * H, 0.025f * H, m);
                    Straps(b, rig, d, g);
                    break;
                }
                case Items12.BagKind.Tote:
                {
                    // on her back, hanging from her right shoulder
                    float x = p.ChestW * H * 0.35f;
                    Vector3 c = Human12.OnBack(p.WaistY, x, g + 0.02f * H);
                    Human12.Patch(b, c, Vector3.back, Vector3.up, 0.075f * H, 0.07f * H, 0.016f * H, m, 0.25f);
                    Human12.Patch(b, c + V(0, 0.025f * H, -0.017f * H), Vector3.back, Vector3.up, 0.076f * H, 0.012f * H, 0.004f * H, l, 0.3f);
                    float sx = p.ShoulderW * H * 0.6f;
                    Rod(b, new[] { c + V(-0.05f * H, 0.06f * H, 0), Human12.OnBack(nb - 0.02f * H, sx * 0.8f, g), V(sx, nb + 0.01f * H, 0f), Human12.OnFront(nb - 0.04f * H, sx * 0.9f, g), Human12.OnFront(p.ChestY - 0.03f * H, sx * 1.05f, g) }, 0.005f * H, d, 16);
                    break;
                }
                case Items12.BagKind.BeltBag:
                {
                    float wy = Mathf.Lerp(p.WaistY, p.HipY, 0.4f);
                    Vector3 t = Human12.TorsoAt(wy);
                    Kit12.Torus(b, s_R, new Vector3(0f, wy, t.z), Vector3.up, Vector3.right, t.x + 0.012f * H, t.y + 0.012f * H, 0.004f * H, 0.008f * H, d, 40, 8);
                    Vector3 c = Human12.OnFront(wy, p.WaistW * H * 0.3f, 0.03f * H);
                    Human12.Patch(b, c, Human12.FrontN(wy, 0.02f * H), Vector3.up, 0.055f * H, 0.032f * H, 0.02f * H, m, 0.55f);
                    Rod(b, new[] { c + V(-0.05f * H, 0.022f * H, 0.016f * H), c + V(0.05f * H, 0.022f * H, 0.016f * H) }, 0.0025f * H, metal);
                    break;
                }
                case Items12.BagKind.Satchel:
                {
                    // across the body from her left shoulder, the bag at her right hip
                    float sx = p.ShoulderW * H * 0.55f;
                    Vector3 hip = new Vector3(p.HipW * H * 1.05f, p.HipY + 0.02f * H, -0.01f * H);
                    Rod(b, new[] { V(-sx, nb + 0.012f * H, 0f), Human12.OnFront(p.ChestY, -0.01f * H, g), Human12.OnFront(p.WaistY, p.WaistW * H * 0.75f, g), hip + V(0, 0.05f * H, 0.01f * H) }, 0.006f * H, d, 16);
                    Rod(b, new[] { V(-sx, nb + 0.012f * H, 0f), Human12.OnBack(p.ChestY, -0.01f * H, g), Human12.OnBack(p.WaistY, p.WaistW * H * 0.75f, g), hip + V(0, 0.05f * H, -0.01f * H) }, 0.006f * H, d, 16);
                    Human12.Patch(b, hip + V(0.02f * H, -0.02f * H, 0), Vector3.right, Vector3.up, 0.06f * H, 0.05f * H, 0.018f * H, m, 0.35f);
                    Human12.Patch(b, hip + V(0.04f * H, 0.005f * H, 0), V(1f, 0.3f, 0), Vector3.up, 0.062f * H, 0.03f * H, 0.006f * H, d, 0.4f);
                    Blob(b, hip + V(0.048f * H, -0.012f * H, 0), Vector3.right, Vector3.forward, 0.004f * H, 0.008f * H, 0.008f * H, metal);
                    break;
                }
                case Items12.BagKind.CrossWaist:
                {
                    // the new-save waist bag worn across the body: a strap from her right shoulder to her left hip, a small pouch on her chest
                    float sx = p.ShoulderW * H * 0.58f;
                    Vector3 shR = V(sx, nb + 0.012f * H, 0f);
                    Vector3 hipL = new Vector3(-p.WaistW * H * 1.08f, Mathf.Lerp(p.WaistY, p.HipY, 0.5f), 0f);
                    float yp = Mathf.Lerp(p.ChestY, p.WaistY, 0.25f);
                    Vector3 pouch = Human12.OnFront(yp, -0.01f * H, 0.024f * H);
                    Mat12 strap = Mat12.Cloth(AvatarColors.Shade(pick, 0.15f));
                    Rod(b, new[] { shR, Human12.OnFront(nb - 0.03f * H, sx * 0.75f, g * 0.7f), Human12.OnFront(p.ChestY + 0.01f * H, 0.035f * H, g), Human12.OnFront(Mathf.Lerp(p.ChestY, p.WaistY, 0.6f), -p.WaistW * H * 0.55f, g * 0.9f), hipL }, 0.0055f * H, strap, 18);
                    Rod(b, new[] { shR, Human12.OnBack(nb - 0.03f * H, sx * 0.75f, g * 0.7f), Human12.OnBack(p.ChestY, 0f, g), Human12.OnBack(Mathf.Lerp(p.ChestY, p.WaistY, 0.6f), -p.WaistW * H * 0.55f, g * 0.9f), hipL }, 0.0055f * H, strap, 18);
                    // the pouch lies along the strap (a soft rounded oblong), its zip along the top
                    Vector3 along = (Human12.OnFront(p.ChestY + 0.01f * H, 0.035f * H, g) - Human12.OnFront(Mathf.Lerp(p.ChestY, p.WaistY, 0.6f), -p.WaistW * H * 0.55f, g)).normalized;
                    Vector3 nrm = Human12.FrontN(yp, -0.01f * H);
                    Vector3 upOnBody = Vector3.Cross(nrm, along).normalized;
                    if (upOnBody.y < 0f) upOnBody = -upOnBody;
                    s_R.Clear();
                    Kit12.Ellipsoid(s_R, pouch, nrm, along, 0.016f * H, 0.048f * H, 0.024f * H, Mat12.Cloth(pick), 9, 0.65f);
                    Kit12.Sweep(b, s_R, 28);
                    Rod(b, new[] { pouch + upOnBody * 0.016f * H - along * 0.04f * H + nrm * 0.011f * H, pouch + upOnBody * 0.018f * H + nrm * 0.014f * H, pouch + upOnBody * 0.016f * H + along * 0.04f * H + nrm * 0.011f * H }, 0.002f * H, metal);
                    Blob(b, pouch + upOnBody * 0.016f * H + along * 0.032f * H + nrm * 0.014f * H, nrm, along, 0.002f * H, 0.005f * H, 0.008f * H, metal);
                    break;
                }
            }
            if (b.Count > from)
                b.Skin(from, 0.03f * H, rig.Seg(rig.Chest, rig.PChest, V(0, nb, 0)), rig.Seg(rig.Spine, rig.PSpine, rig.PChest), rig.Seg(rig.Hips, rig.PHips, rig.PSpine));
        }

        /// <summary>Two shoulder straps for a pack on her back: over the shoulders, down the front, under the arms and back to the pack.</summary>
        static void Straps(Build12 b, Human12.Rig rig, Mat12 m, float g)
        {
            Prop12 p = rig.Pr;
            float H = rig.H, nb = p.NeckBase;
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * p.ShoulderW * H * 0.48f;
                Rod(b, new[] { Human12.OnBack(nb - 0.03f * H, x * 0.9f, g + 0.01f * H), V(x, nb + 0.012f * H, 0f), Human12.OnFront(nb - 0.03f * H, x * 1.02f, g), Human12.OnFront(p.ChestY - 0.04f * H, x * 1.15f, g),
                                    new Vector3(s * p.ChestW * H * 1.04f, p.WaistY + 0.04f * H, 0f), Human12.OnBack(p.WaistY + 0.03f * H, x * 1.2f, g + 0.01f * H) }, 0.0075f * H, m, 20);
            }
        }

        // ---------------------------------------------------------------- guitars (model space, rigid on the chest)

        /// <summary>Her guitar slung across her front (neck up to her left), on a strap over her right shoulder: 9 bodies of our own, in the picked colour.</summary>
        public static void Guitar(Build12 b, Human12.Rig rig, string key, Color body)
        {
            Prop12 p = rig.Pr;
            float H = rig.H;
            int from = b.Count;
            float scale = key == "ukulele" ? 0.62f : (key == "bass" ? 1.1f : 1f);
            float L = 0.5f * H * scale;   // the whole instrument
            Vector3 c = Human12.OnFront(Mathf.Lerp(p.WaistY, p.HipY, 0.55f), 0.03f * H, 0.045f * H);
            float ang = 38f * Mathf.Deg2Rad;
            Vector3 up = new Vector3(-Mathf.Sin(ang), Mathf.Cos(ang), 0.12f).normalized, n = Vector3.forward, right = Vector3.Cross(up, n).normalized;
            n = Vector3.Cross(right, up).normalized;
            Mat12 mb = Mat12.Gloss(body, 0.7f), wood = Mat12.Leather(new Color(0.36f, 0.2f, 0.1f)), dark = Mat12.Gloss(new Color(0.09f, 0.08f, 0.12f), 0.5f), metal = Mat12.Metal(new Color(0.85f, 0.85f, 0.9f));
            float bw = 0.19f * L, th = 0.05f * L;
            float neckStart = 0.18f * L;
            switch (key)
            {
                case "electric":
                case "bass":
                    Blob(b, c - up * 0.04f * L, n, right, th * 0.7f, bw * 0.95f, bw * 1.05f, mb, 1f, 28);
                    Blob(b, c + up * 0.11f * L, n, right, th * 0.7f, bw * 0.7f, bw * 0.6f, mb, 1f, 24);
                    for (int s = -1; s <= 1; s += 2) Blob(b, c + up * 0.2f * L + right * s * bw * 0.45f, up + right * s * 0.3f, right, bw * 0.38f, bw * 0.16f, th * 0.6f, mb);
                    Human12.Patch(b, c + n * th * 0.75f + up * 0.03f * L, n, up, bw * 0.34f, 0.018f * L, 0.006f * L, dark, 0.4f);
                    Human12.Patch(b, c + n * th * 0.75f - up * 0.05f * L, n, up, bw * 0.34f, 0.018f * L, 0.006f * L, dark, 0.4f);
                    Human12.Patch(b, c + n * th * 0.75f - up * 0.14f * L, n, up, bw * 0.3f, 0.015f * L, 0.006f * L, metal, 0.4f);
                    neckStart = 0.2f * L;
                    break;
                case "starguitar":
                    Star(b, c, n, bw * 1.45f, th * 0.7f, mb);
                    Blob(b, c + n * th * 0.75f, n, right, 0.004f * L, 0.05f * L, 0.05f * L, dark);
                    neckStart = 0.22f * L;
                    break;
                case "banjo":
                    s_R.Clear();
                    Kit12.Path(s_R, new[] { c - n * th * 0.8f, c + n * th * 0.8f }, 4, right, t => new Vector2(bw * 1.05f, bw * 1.05f), mb, true, true, 1f, null, 2);
                    Kit12.Sweep(b, s_R, 32);
                    Blob(b, c + n * th * 0.85f, n, right, 0.004f * L, bw * 0.9f, bw * 0.9f, Mat12.Cloth(Hex("#f3ecdc")), 1f, 32);
                    neckStart = 0.18f * L;
                    break;
                case "cloud":
                    Blob(b, c - right * 0.08f * L - up * 0.02f * L, n, right, th * 0.7f, bw * 0.62f, bw * 0.58f, mb);
                    Blob(b, c + right * 0.08f * L - up * 0.02f * L, n, right, th * 0.7f, bw * 0.62f, bw * 0.58f, mb);
                    Blob(b, c + up * 0.08f * L, n, right, th * 0.7f, bw * 0.66f, bw * 0.6f, mb);
                    Blob(b, c + n * th * 0.72f, n, right, 0.004f * L, 0.04f * L, 0.04f * L, dark);
                    neckStart = 0.18f * L;
                    break;
                case "heart":
                {
                    for (int s = -1; s <= 1; s += 2) Blob(b, c + right * s * bw * 0.42f + up * 0.06f * L, n, right, th * 0.7f, bw * 0.58f, bw * 0.58f, mb);
                    s_R.Clear();
                    Kit12.Ellipsoid(s_R, c - up * 0.03f * L, n, right, th * 0.7f, bw * 0.9f, bw * 0.9f, mb, 9);
                    Kit12.Sweep(b, s_R, 28, (ri, a, cs, sn) => sn < 0f ? 1f + 0.4f * (-sn) * (1f - Mathf.Abs(cs)) : 0.85f);
                    neckStart = 0.15f * L;
                    break;
                }
                case "bolt":
                {
                    var pts = new[] { c + up * 0.16f * L - right * 0.05f * L, c + up * 0.04f * L + right * 0.08f * L, c - up * 0.02f * L - right * 0.06f * L, c - up * 0.15f * L + right * 0.04f * L };
                    s_R.Clear();
                    Kit12.Path(s_R, pts, 14, n, t => new Vector2(th * 0.7f, bw * 0.42f), mb, true, true, 0.6f, null, 3);
                    Kit12.Sweep(b, s_R, 16);
                    neckStart = 0.2f * L;
                    break;
                }
                default:
                    // acoustic and ukulele: two round bouts with a waist, a sound hole, a pick guard and a bridge
                    Blob(b, c - up * 0.04f * L, n, right, th, bw, bw * 0.92f, mb, 1f, 28);
                    Blob(b, c + up * 0.12f * L, n, right, th * 0.95f, bw * 0.72f, bw * 0.66f, mb, 1f, 24);
                    Blob(b, c + n * th * 0.98f + up * 0.05f * L, n, right, 0.004f * L, 0.045f * L, 0.045f * L, dark);
                    Human12.Patch(b, c + n * th * 0.95f + up * 0.0f * L + right * 0.05f * L, n, up, 0.03f * L, 0.025f * L, 0.004f * L, dark, 0.6f);
                    Human12.Patch(b, c + n * th * 0.98f - up * 0.1f * L, n, up, 0.05f * L, 0.01f * L, 0.006f * L, wood, 0.5f);
                    neckStart = 0.22f * L;
                    break;
            }
            // neck, fretboard, headstock and pegs
            float neckLen = 0.48f * L;
            Vector3 n0 = c + up * neckStart, n1 = n0 + up * neckLen;
            s_R.Clear();
            Kit12.Path(s_R, new[] { n0, n1 }, 6, right, t => new Vector2(0.026f * L, 0.018f * L), wood, true, true, 0.6f, null, 2);
            Kit12.Sweep(b, s_R, 12);
            Human12.Patch(b, Vector3.Lerp(n0, n1, 0.5f) + n * 0.018f * L, n, up, 0.022f * L, neckLen * 0.5f, 0.004f * L, dark, 0.3f);
            Vector3 hs = n1 + up * 0.06f * L;
            Human12.Patch(b, hs, n, up, 0.04f * L, 0.07f * L, 0.014f * L, key == "acoustic" || key == "ukulele" || key == "banjo" || key == "cloud" ? wood : mb, 0.45f);
            int pegs = key == "ukulele" || key == "bass" ? 2 : 3;
            for (int i = 0; i < pegs; i++)
                for (int s = -1; s <= 1; s += 2)
                    Blob(b, hs + right * s * 0.05f * L + up * (i - (pegs - 1) * 0.5f) * 0.04f * L, right, up, 0.012f * L, 0.012f * L, 0.012f * L, metal);
            // the strap: from the body's bottom round her back and over her right shoulder to the top of the neck
            float sx = p.ShoulderW * H * 0.55f;
            Mat12 strap = Mat12.Leather(new Color(0.2f, 0.14f, 0.12f));
            Rod(b, new[] { c - up * 0.2f * L + right * 0.05f * L, new Vector3(p.WaistW * H * 1.1f, p.WaistY, 0f), Human12.OnBack(p.ChestY, 0f, 0.012f * H), new Vector3(-sx, p.NeckBase + 0.012f * H, 0f), Human12.OnFront(p.NeckBase - 0.04f * H, -sx * 0.9f, 0.012f * H), n0 + up * 0.04f * L }, 0.006f * H, strap, 24);
            b.Skin(from, 0.03f * H, rig.Seg(rig.Chest, rig.PChest, V(0, p.NeckBase, 0)), rig.Seg(rig.Spine, rig.PSpine, rig.PChest));
        }
    }
}
