using System.Collections.Generic;
using UnityEngine;
using WorldTour.Core.Meta;
using WorldTour.World.Wardrobe;

namespace WorldTour.World.Characters12
{
    /// <summary>
    /// Phase 12.0: a person in the new look (the Star and the crew), built from an <see cref="AvatarLook"/> as one smooth skinned mesh on the KayKit Rig_Medium skeleton.
    /// Everything is placed from the rig's joints (model units of the Star prefab: hips y 0.41, chest 0.97, head joint 1.24, shoulders x 0.21, hands x 0.79, feet y 0.15).
    /// The face is geometry conformed to the head (<see cref="Face12"/>); the blink is a blend shape. Each catalogue id maps to a family (sleeves, legs, feet) plus
    /// features; ids the slice does not draw yet fall back to their family, so no id draws nothing.
    /// </summary>
    public static class Human12
    {
        // ---------------------------------------------------------------- the rig

        public sealed class Rig
        {
            public Rest12 Rest;
            public int Hips, Spine, Chest, Head;
            public readonly int[] UA = new int[2], LA = new int[2], WR = new int[2], HD = new int[2], UL = new int[2], LL = new int[2], FT = new int[2], TO = new int[2];
            public Vector3 PHips, PSpine, PChest, PHead;
            public readonly Vector3[] PUA = new Vector3[2], PLA = new Vector3[2], PWR = new Vector3[2], PHD = new Vector3[2], PUL = new Vector3[2], PLL = new Vector3[2], PFT = new Vector3[2], PTO = new Vector3[2];
            public Vector3 HeadC, HeadR;

            public Rig(Rest12 r)
            {
                Rest = r;
                Hips = I("hips"); Spine = I("spine"); Chest = I("chest"); Head = I("head");
                string[] sx = { ".l", ".r" };
                for (int s = 0; s < 2; s++)
                {
                    UA[s] = I("upperarm" + sx[s]); LA[s] = I("lowerarm" + sx[s]); WR[s] = I("wrist" + sx[s]); HD[s] = I("hand" + sx[s]);
                    UL[s] = I("upperleg" + sx[s]); LL[s] = I("lowerleg" + sx[s]); FT[s] = I("foot" + sx[s]); TO[s] = I("toes" + sx[s]);
                    PUA[s] = P(UA[s]); PLA[s] = P(LA[s]); PWR[s] = P(WR[s]); PHD[s] = P(HD[s]); PUL[s] = P(UL[s]); PLL[s] = P(LL[s]); PFT[s] = P(FT[s]); PTO[s] = P(TO[s]);
                }
                PHips = P(Hips); PSpine = P(Spine); PChest = P(Chest); PHead = P(Head);
                HeadC = new Vector3(0f, PHead.y + 0.39f, 0.03f);
                HeadR = new Vector3(0.41f, 0.385f, 0.375f);
            }

            int I(string n) { int i = Rest.Index(n); return i < 0 ? 0 : i; }
            Vector3 P(int i) { return Rest.pos.Length > i ? Rest.pos[i] : Vector3.zero; }

            public Build12.Seg Seg(int bone, Vector3 a, Vector3 b) { return new Build12.Seg(bone, a, b); }
        }

        // ---------------------------------------------------------------- helpers

        static readonly List<Ring> s_R = new List<Ring>(256), s_Tmp = new List<Ring>(64);
        static Color Hex(string h) { Color c; ColorUtility.TryParseHtmlString(h, out c); return c; }
        static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }
        static float Sx(int s) { return s == 0 ? -1f : 1f; }

        // torso profile (model units): t 0 at y 0.47 (the seat), 1 at y 1.17 (the base of the neck)
        const float TorsoY0 = 0.47f, TorsoY1 = 1.17f;
        static readonly float[] TorsoT = { 0f, 0.1f, 0.3f, 0.52f, 0.74f, 0.87f, 0.95f, 1f };
        static readonly float[] TorsoS = { 0.215f, 0.255f, 0.262f, 0.243f, 0.268f, 0.25f, 0.19f, 0.105f };
        static readonly float[] TorsoU = { 0.16f, 0.185f, 0.19f, 0.178f, 0.198f, 0.18f, 0.14f, 0.088f };

        public static float TorsoT01(float y) { return Mathf.Clamp01((y - TorsoY0) / (TorsoY1 - TorsoY0)); }
        public static Vector2 TorsoAt(float y) { float t = TorsoT01(y); return new Vector2(Kit12.Key(TorsoT, TorsoS, t), Kit12.Key(TorsoT, TorsoU, t)); }

        /// <summary>The family a top falls into.</summary>
        public enum TopKind { Tee, Zip, Hoodie, Sweater, Plain }
        public enum BotKind { Jeans, Shorts, Skirt, Leggings, Cargo }
        public enum ShoeKind { Boots, Sneakers, Flats }

        public static TopKind TopOf(string key)
        {
            switch (key)
            {
                case "tee": case "polo": return TopKind.Tee;
                case "zipjacket": case "bomber": case "denimjacket": case "rockerjacket": case "varsity": case "raincoat": case "puffer": case "stagecoat": return TopKind.Zip;
                case "hoodie": return TopKind.Hoodie;
                case "sweater": case "turtleneck": case "cardigan": return TopKind.Sweater;
            }
            return TopKind.Plain;
        }

        public static BotKind BotOf(string key)
        {
            switch (key)
            {
                case "shorts": case "capris": return BotKind.Shorts;
                case "skirt": case "pleated": case "sparkleskirt": case "tutu": return BotKind.Skirt;
                case "leggings": return BotKind.Leggings;
                case "cargo": case "joggers": return BotKind.Cargo;
            }
            return BotKind.Jeans;
        }

        public static ShoeKind ShoeOf(string key)
        {
            switch (key)
            {
                case "boots": case "rainboots": case "glitterboots": case "platforms": return ShoeKind.Boots;
                case "flats": case "sandals": return ShoeKind.Flats;
            }
            return ShoeKind.Sneakers;
        }

        // ---------------------------------------------------------------- the build

        /// <summary>Builds the whole person into <paramref name="b"/> (cleared first).</summary>
        public static void Build(Build12 b, Rig rig, AvatarLook look)
        {
            b.Clear();
            Color skin = AvatarColors.Skin(look.Skin);
            Color hair = AvatarParts.HairTone(AvatarColors.Palette(look.HairColor));
            string topKey = AvatarCatalogue.Key(look.Top.Id), botKey = AvatarCatalogue.Key(look.Bottom.Id), shoeKey = AvatarCatalogue.Key(look.Shoes.Id);
            string hairKey = AvatarCatalogue.Key(look.Hair.Id), hatKey = AvatarCatalogue.Key(look.Hat != null ? look.Hat.Id : "hat:none"), faceKey = AvatarCatalogue.Key(look.Face != null ? look.Face.Id : "face:smile");
            Color topC = AvatarParts.TopBase(topKey, AvatarColors.Palette(look.Top.Color));
            Color botC = AvatarColors.Palette(look.Bottom.Color), shoeC = AvatarColors.Palette(look.Shoes.Color);
            TopKind tk = TopOf(topKey);
            BotKind bk = BotOf(botKey);
            if (AvatarParts.LegsAreSkin(botKey) && bk == BotKind.Jeans) bk = BotKind.Shorts;
            ShoeKind sk = ShoeOf(shoeKey);
            if (AvatarParts.FeetAreSkin(shoeKey)) sk = ShoeKind.Flats;
            AvatarParts.Sleeve sleeve = AvatarParts.SleeveOf(topKey);

            Mat12 mSkin = Mat12.Skin(skin);
            Mat12 mTop = tk == TopKind.Sweater ? Mat12.Knitted(topC, look.Top.Pattern) : Mat12.Cloth(topC, look.Top.Pattern);
            Mat12 mTopTrim = (tk == TopKind.Sweater ? Mat12.Knitted(AvatarColors.Shade(topC, 0.18f)) : Mat12.Cloth(AvatarColors.Shade(topC, 0.18f)));
            Mat12 mBot = bk == BotKind.Jeans ? Mat12.Denim(botC, look.Bottom.Pattern) : Mat12.Cloth(botC, look.Bottom.Pattern);
            Mat12 mBotTrim = Mat12.Cloth(AvatarColors.Shade(botC, 0.2f));

            Torso(b, rig, tk, bk, mTop, mTopTrim, mBot, mBotTrim);
            Neck(b, rig, mSkin);
            for (int s = 0; s < 2; s++)
            {
                Arm(b, rig, s, sleeve, tk, mSkin, mTop, mTopTrim);
                Hand(b, rig, s, mSkin);
                Leg(b, rig, s, bk, sk, mSkin, mBot, mBotTrim, shoeC);
                Shoe(b, rig, s, sk, shoeC, skin);
            }
            TopExtras(b, rig, tk, topKey, mTop, mTopTrim, topC);
            BottomExtras(b, rig, bk, mBot, mBotTrim, botC);
            Face12.Head(b, rig, skin, hair, faceKey);
            Hair12.Build(b, rig, hairKey, hatKey, hair, look.Hat != null ? AvatarColors.Palette(look.Hat.Color) : Color.white);
        }

        // ---------------------------------------------------------------- body

        static void Torso(Build12 b, Rig rig, TopKind tk, BotKind bk, Mat12 top, Mat12 trim, Mat12 bot, Mat12 botTrim)
        {
            float yHem = tk == TopKind.Zip ? 0.53f : (tk == TopKind.Tee ? 0.6f : 0.56f);
            float tHem = TorsoT01(yHem), tBand = TorsoT01(yHem + 0.065f);
            bool band = tk == TopKind.Zip || tk == TopKind.Hoodie || tk == TopKind.Sweater;
            s_R.Clear();
            Kit12.Path(s_R, new[] { V(0, TorsoY0, 0f), V(0, 0.82f, 0.005f), V(0, TorsoY1, 0f) }, 30, Vector3.right,
                t => new Vector2(Kit12.Key(TorsoT, TorsoS, t), Kit12.Key(TorsoT, TorsoU, t)), top, true, true, 1f, band ? new[] { tHem, tBand } : new[] { tHem }, 6);
            for (int i = 0; i < s_R.Count; i++)
            {
                Ring g = s_R[i];
                if (g.T < tHem) { g.M = bot; }
                else
                {
                    float grow = 0.014f;
                    if (band && g.T < tBand) { g.M = trim; grow = 0.02f; }
                    g.Rs += grow; g.Ru += grow;
                    if (g.T >= 0.999f && g.Rs > 0f) { }
                }
                s_R[i] = g;
            }
            int from = Kit12.Sweep(b, s_R, 40);
            b.Skin(from, 0.06f, rig.Seg(rig.Hips, rig.PHips + V(0, 0.08f, 0), rig.PSpine), rig.Seg(rig.Spine, rig.PSpine, rig.PChest), rig.Seg(rig.Chest, rig.PChest, rig.PHead));
        }

        static void Neck(Build12 b, Rig rig, Mat12 skin)
        {
            s_R.Clear();
            Kit12.Path(s_R, new[] { V(0, 1.08f, 0f), V(0, rig.PHead.y + 0.12f, 0.012f) }, 8, Vector3.right, t => new Vector2(0.078f, 0.074f), skin, false, false);
            int from = Kit12.Sweep(b, s_R, 20);
            b.Skin(from, 0.04f, rig.Seg(rig.Chest, rig.PChest, rig.PHead), rig.Seg(rig.Head, rig.PHead, rig.HeadC));
        }

        static void Arm(Build12 b, Rig rig, int s, AvatarParts.Sleeve sleeve, TopKind tk, Mat12 skin, Mat12 top, Mat12 trim)
        {
            float sx = Sx(s);
            Vector3 sh = V(sx * 0.15f, rig.PUA[s].y - 0.015f, 0f);
            float tEnd = sleeve == AvatarParts.Sleeve.Long ? 0.975f : (sleeve == AvatarParts.Sleeve.Short ? 0.36f : 0.1f);
            bool cuff = sleeve == AvatarParts.Sleeve.Long && tk != TopKind.Tee && tk != TopKind.Plain;
            float tCuff = 0.9f;
            s_R.Clear();
            Kit12.Path(s_R, new[] { sh, rig.PLA[s], rig.PWR[s] }, 22, Vector3.forward,
                t => { float r = Kit12.Key(new[] { 0f, 0.15f, 0.5f, 1f }, new[] { 0.086f, 0.08f, 0.064f, 0.05f }, t); return new Vector2(r, r * 0.96f); },
                skin, true, true, 1f, cuff ? new[] { tCuff, tEnd } : new[] { tEnd }, 5);
            for (int i = 0; i < s_R.Count; i++)
            {
                Ring g = s_R[i];
                if (g.T < tEnd)
                {
                    float grow = sleeve == AvatarParts.Sleeve.Short ? 0.016f + 0.012f * g.T / tEnd : 0.015f;
                    g.M = cuff && g.T > tCuff ? trim : top;
                    if (cuff && g.T > tCuff) grow += 0.006f;
                    g.Rs += grow; g.Ru += grow;
                }
                s_R[i] = g;
            }
            int from = Kit12.Sweep(b, s_R, 20);
            b.Skin(from, 0.03f, rig.Seg(rig.Chest, rig.PChest, rig.PChest + V(0, 0.15f, 0)), rig.Seg(rig.UA[s], rig.PUA[s], rig.PLA[s]), rig.Seg(rig.LA[s], rig.PLA[s], rig.PWR[s]), rig.Seg(rig.WR[s], rig.PWR[s], rig.PHD[s]));
        }

        /// <summary>A hand: a soft palm, four fingers and a thumb (palm down in the rest pose, thumb forward).</summary>
        static void Hand(Build12 b, Rig rig, int s, Mat12 skin)
        {
            Vector3 w = rig.PWR[s], h = rig.PHD[s];
            Vector3 dir = (h - w).normalized;
            if (dir.sqrMagnitude < 0.5f) dir = V(Sx(s), 0, 0);
            Vector3 fwd = Vector3.forward, down = Vector3.down;
            int from = b.Count;
            s_R.Clear();
            Vector3 p0 = w + dir * 0.005f, p1 = h + dir * 0.055f;
            Kit12.Path(s_R, new[] { p0, Vector3.Lerp(p0, p1, 0.5f), p1 }, 8, fwd,
                t => new Vector2(Kit12.Key(new[] { 0f, 0.5f, 1f }, new[] { 0.046f, 0.058f, 0.056f }, t), Kit12.Key(new[] { 0f, 0.5f, 1f }, new[] { 0.033f, 0.036f, 0.03f }, t)), skin, true, true, 0.8f, null, 4);
            Kit12.Sweep(b, s_R, 16);
            float[] zs = { -0.037f, -0.0125f, 0.0125f, 0.037f };
            float[] len = { 0.058f, 0.072f, 0.077f, 0.068f };
            for (int f = 0; f < 4; f++)
            {
                Vector3 bs = p1 + fwd * zs[f] - dir * 0.012f;
                s_R.Clear();
                Kit12.Path(s_R, new[] { bs, bs + dir * len[f] * 0.55f + down * 0.006f, bs + dir * len[f] + down * 0.02f }, 6, fwd,
                    t => { float r = Mathf.Lerp(0.0158f, 0.0128f, t); return new Vector2(r, r * 0.92f); }, skin, true, true, 1f, null, 3);
                Kit12.Sweep(b, s_R, 10);
            }
            Vector3 tb = Vector3.Lerp(p0, p1, 0.35f) + fwd * 0.04f + down * 0.004f;
            s_R.Clear();
            Kit12.Path(s_R, new[] { tb, tb + dir * 0.03f + fwd * 0.03f + down * 0.006f, tb + dir * 0.055f + fwd * 0.045f + down * 0.014f }, 6, Vector3.up,
                t => { float r = Mathf.Lerp(0.019f, 0.015f, t); return new Vector2(r, r); }, skin, true, true, 1f, null, 3);
            Kit12.Sweep(b, s_R, 10);
            b.Skin(from, 0.015f, rig.Seg(rig.WR[s], rig.PWR[s] - dir * 0.03f, rig.PWR[s]), rig.Seg(rig.HD[s], rig.PHD[s] - dir * 0.04f, rig.PHD[s] + dir * 0.15f));
        }

        static void Leg(Build12 b, Rig rig, int s, BotKind bk, ShoeKind sk, Mat12 skin, Mat12 bot, Mat12 trim, Color shoeC)
        {
            float sx = Sx(s);
            Vector3 top = V(sx * 0.152f, 0.6f, 0f), knee = rig.PLL[s], ankle = rig.PFT[s] + V(0, 0.005f, 0.005f);
            float tEnd = bk == BotKind.Shorts ? 0.33f : (bk == BotKind.Skirt ? 0f : 0.955f);
            float grow = bk == BotKind.Leggings ? 0.004f : (bk == BotKind.Cargo ? 0.022f : 0.016f);
            float tBoot = sk == ShoeKind.Boots ? 0.74f : 2f;
            var splits = new List<float>(3);
            if (tEnd > 0f) splits.Add(tEnd);
            if (tBoot < 1f) splits.Add(tBoot);
            s_R.Clear();
            Kit12.Path(s_R, new[] { top, knee, ankle }, 24, Vector3.right,
                t => { float r = Kit12.Key(new[] { 0f, 0.2f, 0.5f, 1f }, new[] { 0.112f, 0.104f, 0.084f, 0.066f }, t); return new Vector2(r, r * 0.97f); },
                skin, true, true, 1f, splits.ToArray(), 4);
            Mat12 boot = Mat12.Leather(shoeC);
            for (int i = 0; i < s_R.Count; i++)
            {
                Ring g = s_R[i];
                if (g.T > tBoot) { g.M = boot; float gr = 0.022f + (g.T - tBoot) * 0.02f; g.Rs += gr; g.Ru += gr; }
                else if (g.T < tEnd)
                {
                    float gr = grow;
                    if (bk == BotKind.Shorts) gr += 0.014f * g.T / tEnd;
                    if (bk == BotKind.Jeans) gr += 0.006f * Kit12.Smooth(0.6f, 0.95f, g.T);
                    g.M = bot;
                    if (bk != BotKind.Leggings && g.T > tEnd - 0.035f) { g.M = trim; gr += 0.004f; }
                    g.Rs += gr; g.Ru += gr;
                }
                s_R[i] = g;
            }
            int from = Kit12.Sweep(b, s_R, 20);
            b.Skin(from, 0.035f, rig.Seg(rig.Hips, rig.PHips, rig.PHips + V(0, 0.15f, 0)), rig.Seg(rig.UL[s], rig.PUL[s], rig.PLL[s]), rig.Seg(rig.LL[s], rig.PLL[s], rig.PFT[s]), rig.Seg(rig.FT[s], rig.PFT[s], rig.PTO[s]));
        }

        static void Shoe(Build12 b, Rig rig, int s, ShoeKind sk, Color shoeC, Color skin)
        {
            Vector3 f = rig.PFT[s], toe = rig.PTO[s];
            float x = f.x;
            float hz = f.z - 0.09f, tz = toe.z + 0.1f;
            bool low = sk == ShoeKind.Flats;
            s_R.Clear();
            Mat12 upper = sk == ShoeKind.Boots ? Mat12.Leather(shoeC) : (sk == ShoeKind.Sneakers ? Mat12.Cloth(shoeC) : Mat12.Leather(shoeC));
            Kit12.Path(s_R, new[] { V(x, 0.085f, hz), V(x, 0.075f, Mathf.Lerp(hz, tz, 0.5f)), V(x, 0.058f, tz) }, 14, Vector3.right,
                t => new Vector2(Kit12.Key(new[] { 0f, 0.45f, 0.8f, 1f }, new[] { 0.066f, 0.078f, 0.08f, 0.07f }, t), Kit12.Key(new[] { 0f, 0.4f, 0.8f, 1f }, new[] { low ? 0.07f : 0.08f, low ? 0.062f : 0.072f, 0.054f, 0.046f }, t)),
                upper, true, true, 0.82f, null, 5);
            Color sole = sk == ShoeKind.Sneakers ? Hex("#f4f1ea") : AvatarColors.Shade(shoeC, 0.55f);
            Mat12 mSole = Mat12.Rubber(sole), mSkin = Mat12.Skin(skin);
            float toeZ = toe.z + 0.035f;
            int from = Kit12.Sweep(b, s_R, 22, null, (int r, float a, Vector3 p, ref Mat12 m) =>
            {
                if (p.y < 0.028f) m = mSole;
                else if (sk == ShoeKind.Sneakers && p.z > toeZ && p.y < 0.062f) m = mSole;
                else if (low && p.y > 0.09f && p.z > f.z - 0.02f) m = mSkin;
            });
            b.Skin(from, 0.03f, rig.Seg(rig.LL[s], rig.PFT[s] + V(0, 0.12f, 0), rig.PFT[s] + V(0, 0.2f, 0)), rig.Seg(rig.FT[s], rig.PFT[s], rig.PTO[s]), rig.Seg(rig.TO[s], rig.PTO[s], rig.PTO[s] + V(0, 0, 0.12f)));
        }

        // ---------------------------------------------------------------- clothes

        static float FrontZ(float y) { return TorsoAt(y).y + 0.014f; }

        static void TopExtras(Build12 b, Rig rig, TopKind tk, string key, Mat12 top, Mat12 trim, Color c)
        {
            int from = b.Count;
            Vector2 nk = TorsoAt(1.13f);
            switch (tk)
            {
                case TopKind.Tee:
                case TopKind.Sweater:
                    Kit12.Torus(b, s_Tmp, V(0, 1.155f, 0.004f), Vector3.up, Vector3.right, 0.112f, 0.1f, 0.018f, 0.016f, trim, 28, 8);
                    if (key == "turtleneck")
                    {
                        s_R.Clear();
                        Kit12.Path(s_R, new[] { V(0, 1.1f, 0), V(0, 1.27f, 0.01f) }, 6, Vector3.right, t => new Vector2(0.1f, 0.096f), trim, false, true, 1f, null, 3);
                        Kit12.Sweep(b, s_R, 20);
                    }
                    break;
                case TopKind.Zip:
                {
                    // stand collar, zip down the front with its pull
                    s_R.Clear();
                    Kit12.Path(s_R, new[] { V(0, 1.1f, 0), V(0, 1.24f, 0.012f) }, 6, Vector3.right, t => new Vector2(0.112f - 0.008f * t, 0.104f - 0.006f * t), top, false, false);
                    Kit12.Sweep(b, s_R, 24);
                    Kit12.Torus(b, s_Tmp, V(0, 1.24f, 0.012f), Vector3.up, Vector3.right, 0.104f, 0.098f, 0.012f, 0.012f, trim, 24, 8);
                    var pts = new Vector3[6];
                    for (int i = 0; i < 6; i++) { float y = Mathf.Lerp(0.54f, 1.16f, i / 5f); pts[i] = V(0, y, FrontZ(y) + (y > 1.12f ? 0.03f : 0.004f)); }
                    s_R.Clear();
                    Kit12.Path(s_R, pts, 16, Vector3.right, t => new Vector2(0.009f, 0.006f), Mat12.Metal(AvatarColors.Tint(c, 0.55f)), true, true);
                    Kit12.Sweep(b, s_R, 6);
                    s_R.Clear();
                    Kit12.Ellipsoid(s_R, V(0.0f, 1.07f, FrontZ(1.07f) + 0.012f), Vector3.up, Vector3.right, 0.026f, 0.012f, 0.007f, Mat12.Metal(Hex("#d8d8e0")), 8);
                    Kit12.Sweep(b, s_R, 8);
                    break;
                }
                case TopKind.Hoodie:
                {
                    // the hood lies folded round the back of the neck, a front pocket and two strings
                    s_R.Clear();
                    Kit12.Path(s_R, new[] { V(-0.19f, 1.14f, -0.04f), V(-0.17f, 1.21f, -0.17f), V(0f, 1.25f, -0.24f), V(0.17f, 1.21f, -0.17f), V(0.19f, 1.14f, -0.04f) }, 24, Vector3.up,
                        t => { float k = Mathf.Sin(t * Mathf.PI); return new Vector2(0.03f + 0.05f * k, 0.03f + 0.055f * k); }, top, true, true, 1f, null, 4);
                    Kit12.Sweep(b, s_R, 14);
                    s_R.Clear();
                    Kit12.Ellipsoid(s_R, V(0, 0.68f, FrontZ(0.68f) - 0.004f), Vector3.forward, Vector3.right, 0.022f, 0.17f, 0.08f, trim, 10, 0.55f);
                    Kit12.Sweep(b, s_R, 24);
                    for (int k = 0; k < 2; k++)
                    {
                        float x = k == 0 ? -0.065f : 0.065f;
                        s_R.Clear();
                        Kit12.Path(s_R, new[] { V(x, 1.13f, FrontZ(1.13f) + 0.006f), V(x * 1.05f, 1.02f, FrontZ(1.02f) + 0.01f), V(x * 1.1f, 0.93f, FrontZ(0.93f) + 0.01f) }, 8, Vector3.right, t => new Vector2(0.0075f, 0.0075f), Mat12.Cloth(AvatarColors.Tint(c, 0.6f)), true, true);
                        Kit12.Sweep(b, s_R, 6);
                    }
                    break;
                }
            }
            if (b.Count > from)
                b.Skin(from, 0.05f, rig.Seg(rig.Spine, rig.PSpine, rig.PChest), rig.Seg(rig.Chest, rig.PChest, rig.PHead));
        }

        static void BottomExtras(Build12 b, Rig rig, BotKind bk, Mat12 bot, Mat12 trim, Color c)
        {
            int from = b.Count;
            Vector2 w = TorsoAt(0.58f);
            if (bk == BotKind.Skirt)
            {
                s_R.Clear();
                Kit12.Path(s_R, new[] { V(0, 0.61f, 0.0f), V(0, 0.48f, 0.005f), V(0, 0.35f, 0.01f) }, 20, Vector3.right,
                    t => { float k = Mathf.Pow(t, 0.8f); return new Vector2(Mathf.Lerp(w.x + 0.022f, w.x * 1.28f + 0.03f, k), Mathf.Lerp(w.y + 0.022f, w.y * 1.3f + 0.03f, k)); }, bot, false, true, 1f, null, 5);
                Kit12.Sweep(b, s_R, 48, (int r, float a, float cs, float sn) => 1f + 0.02f * Mathf.Sin(a * Mathf.PI * 2f * 12f) * Mathf.Clamp01(s_R[r].T * 1.5f - 0.2f));
            }
            // waistband (and a button on jeans)
            if (bk != BotKind.Leggings)
            {
                Kit12.Torus(b, s_Tmp, V(0, 0.575f, 0.004f), Vector3.up, Vector3.right, w.x + 0.02f, w.y + 0.02f, 0.02f, 0.026f, trim, 32, 8);
                if (bk == BotKind.Jeans || bk == BotKind.Cargo)
                {
                    s_R.Clear();
                    Kit12.Ellipsoid(s_R, V(0, 0.578f, w.y + 0.045f), Vector3.forward, Vector3.right, 0.008f, 0.014f, 0.014f, Mat12.Metal(Hex("#c9a560")), 8);
                    Kit12.Sweep(b, s_R, 10);
                }
            }
            if (bk == BotKind.Cargo)
                for (int s = 0; s < 2; s++)
                {
                    s_R.Clear();
                    Kit12.Ellipsoid(s_R, V(Sx(s) * 0.255f, 0.44f, 0.01f), Vector3.right * Sx(s), Vector3.forward, 0.02f, 0.06f, 0.07f, trim, 9, 0.6f);
                    Kit12.Sweep(b, s_R, 20);
                }
            if (b.Count > from) b.Skin(from, 0.05f, rig.Seg(rig.Hips, rig.PHips, rig.PSpine), rig.Seg(rig.UL[0], rig.PUL[0], rig.PLL[0]), rig.Seg(rig.UL[1], rig.PUL[1], rig.PLL[1]));
        }
    }
}
