using System.Collections.Generic;
using UnityEngine;
using WorldTour.Core.Meta;
using WorldTour.World.Wardrobe;

namespace WorldTour.World.Characters12
{
    /// <summary>
    /// Phase 12.0/12.1: a person in the new look (the Star, the crew, townspeople), built from an <see cref="AvatarLook"/> as one smooth skinned mesh on the KayKit
    /// Rig_Medium skeleton, reshaped to the body's proportions (<see cref="Prop12"/>: the Star is an 11-year-old about six heads tall, adults seven and more).
    /// Everything is placed from the body's landmarks (model units). The head, face, hair, hats and glasses are built in the head's own frame (the 12.0 face, a
    /// 0.4-unit head) and then scaled onto the body; hair below the chin rides on the chest bone. Every catalogue id has its own shape (<see cref="Items12"/>,
    /// <see cref="Hair12"/>, <see cref="Gear12"/>); colours and patterns stay per vertex, the save never changes.
    /// </summary>
    public static partial class Human12   // PEOPLE38: the new shapes are in Human38.cs
    {
        // ---------------------------------------------------------------- the rig

        public sealed class Rig
        {
            public Rest12 Rest;
            public Prop12 Pr;
            public float H;
            public int Hips, Spine, Chest, Head;
            /// <summary>12.1 r5 (CHAR12e): the two cloth helper bones Char12Body adds after the rig's own (front and back middle of skirts and coat skirts).</summary>
            public int SkirtF, SkirtB;
            public readonly int[] UA = new int[2], LA = new int[2], WR = new int[2], HD = new int[2], UL = new int[2], LL = new int[2], FT = new int[2], TO = new int[2];
            public Vector3 PHips, PSpine, PChest, PHead;
            public readonly Vector3[] PUA = new Vector3[2], PLA = new Vector3[2], PWR = new Vector3[2], PHD = new Vector3[2], PUL = new Vector3[2], PLL = new Vector3[2], PFT = new Vector3[2], PTO = new Vector3[2];
            /// <summary>The canonical head the face, hair and hats are built on (centre at the origin), its jaw, the eye size, and who it is.</summary>
            public Vector3 HeadC = Vector3.zero, HeadR;
            public float Jaw, EyeScale;
            public bool Adult, Male;
            /// <summary>Where the canonical head goes on the body, and its scale.</summary>
            public Vector3 HeadPos;
            public float HeadS;

            public Rig(Rest12 r)
            {
                Rest = r;
                Pr = Prop12.Of(r != null && r.body >= 0 ? (Body12)r.body : Body12.Girl);
                H = Pr.H;
                Hips = I("hips"); Spine = I("spine"); Chest = I("chest"); Head = I("head");
                SkirtF = r != null ? r.names.Length : 0; SkirtB = SkirtF + 1;
                string[] sx = { ".l", ".r" };
                for (int s = 0; s < 2; s++)
                {
                    UA[s] = I("upperarm" + sx[s]); LA[s] = I("lowerarm" + sx[s]); WR[s] = I("wrist" + sx[s]); HD[s] = I("hand" + sx[s]);
                    UL[s] = I("upperleg" + sx[s]); LL[s] = I("lowerleg" + sx[s]); FT[s] = I("foot" + sx[s]); TO[s] = I("toes" + sx[s]);
                    PUA[s] = P(UA[s]); PLA[s] = P(LA[s]); PWR[s] = P(WR[s]); PHD[s] = P(HD[s]); PUL[s] = P(UL[s]); PLL[s] = P(LL[s]); PFT[s] = P(FT[s]); PTO[s] = P(TO[s]);
                }
                PHips = P(Hips); PSpine = P(Spine); PChest = P(Chest); PHead = P(Head);
                HeadR = Pr.HeadR; Jaw = Pr.Jaw; EyeScale = Pr.EyeScale; Adult = Pr.Adult; Male = Pr.Male;
                HeadS = Pr.HeadH / (2f * HeadR.y);
                HeadPos = new Vector3(0f, Pr.Chin + HeadR.y * HeadS, Pr.HeadZ + 0.008f * H);
            }

            int I(string n) { int i = Rest == null ? -1 : Rest.Index(n); return i < 0 ? 0 : i; }
            Vector3 P(int i) { return Rest != null && Rest.pos.Length > i ? Rest.pos[i] : Vector3.zero; }

            public Build12.Seg Seg(int bone, Vector3 a, Vector3 b) { return new Build12.Seg(bone, a, b); }

            /// <summary>A model-space point in the head frame.</summary>
            public Vector3 ToHead(Vector3 model) { return HeadC + (model - HeadPos) / HeadS; }
        }

        // ---------------------------------------------------------------- helpers

        static readonly List<Ring> s_R = new List<Ring>(256), s_Tmp = new List<Ring>(64);
        static readonly List<float> s_Y = new List<float>(64);
        static Color Hex(string h) { Color c; ColorUtility.TryParseHtmlString(h, out c); return c; }
        static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }
        static float Sx(int s) { return s == 0 ? -1f : 1f; }

        // the torso's profile, keyed by height (filled per build from the body's landmarks)
        static readonly float[] s_TY8 = new float[8], s_TW8 = new float[8], s_TD8 = new float[8], s_TZ8 = new float[8];
        static float[] s_TY = s_TY8, s_TW = s_TW8, s_TD = s_TD8, s_TZ = s_TZ8;   // PEOPLE38: eight keys, or ten
        const float TorsoE = 0.88f;

        public static void TorsoKeys(Prop12 p)
        {
            if (People38.Body) { TorsoKeys38(p); return; }   // PEOPLE38
            s_TY = s_TY8; s_TW = s_TW8; s_TD = s_TD8; s_TZ = s_TZ8;
            float H = p.H;
            // the top key sits just above the base of the neck, narrower than the neck, so the torso's rounded cap hides inside the neck (12.1 first run: it rose round the neck like a collar)
            float[] y = { p.SeatY, p.HipY, p.WaistY, Mathf.Lerp(p.WaistY, p.ChestY, 0.55f), p.ChestY, Mathf.Lerp(p.ChestY, p.NeckBase, 0.6f), p.NeckBase - 0.014f * H, p.NeckBase + 0.004f * H };
            float[] w = { p.HipW * 0.9f, p.HipW, p.WaistW, Mathf.Lerp(p.WaistW, p.ChestW, 0.6f), p.ChestW, p.ShoulderW * 0.97f, p.ShoulderW * 0.78f, p.NeckR * 1.0f };
            float[] d = { p.HipD * 0.86f, p.HipD, p.WaistD, Mathf.Lerp(p.WaistD, p.ChestD, 0.6f) + p.Bust * 0.5f, p.ChestD + p.Bust, p.ChestD * 0.92f, p.ChestD * 0.72f, p.NeckR * 0.95f };
            float[] z = { -0.012f, -0.008f, 0f, 0.002f, 0.004f, 0f, -0.004f, p.HeadZ / H * 0.4f - 0.002f };
            for (int i = 0; i < 8; i++) { s_TY[i] = y[i]; s_TW[i] = w[i] * H; s_TD[i] = d[i] * H; s_TZ[i] = z[i] * H; }
        }

        /// <summary>The torso at height y: half width, half depth, centre z (model units; after <see cref="TorsoKeys"/>).</summary>
        public static Vector3 TorsoAt(float y) { return new Vector3(Kit12.Key(s_TY, s_TW, y), Kit12.Key(s_TY, s_TD, y), Kit12.Key(s_TY, s_TZ, y)); }

        /// <summary>The front (or back, <paramref name="back"/>) of the torso at height y and across-position x.</summary>
        public static float SurfZ(float y, float x, bool back = false)
        {
            Vector3 t = TorsoAt(y);
            float u = Mathf.Clamp01(Mathf.Abs(x) / Mathf.Max(1e-4f, t.x));
            float k = Mathf.Pow(Mathf.Max(0f, 1f - Mathf.Pow(u, 2f / TorsoE)), TorsoE * 0.5f);
            return t.z + (back ? -1f : 1f) * t.y * k;
        }

        public static Vector3 OnFront(float y, float x, float lift) { return new Vector3(x, y, SurfZ(y, x) + lift); }
        public static Vector3 OnBack(float y, float x, float lift) { return new Vector3(x, y, SurfZ(y, x, true) - lift); }
        public static Vector3 FrontN(float y, float x) { Vector3 t = TorsoAt(y); return new Vector3(x / Mathf.Max(0.01f, t.x) * 0.5f, 0f, 1f).normalized; }

        // ---------------------------------------------------------------- the build

        /// <summary>Builds the whole person into <paramref name="b"/> (cleared first); with <paramref name="guitar"/> her guitar hangs on her (stage shows).</summary>
        public static void Build(Build12 b, Rig rig, AvatarLook look, bool guitar = false)
        {
            b.Clear();
            b.UvScale = 1.35f;
            Prop12 p = rig.Pr;
            TorsoKeys(p);
            Color skin = AvatarColors.Skin(look.Skin);
            // 12.1 r5 (CHAR12e): the new-save default hair is the palette's own "espresso" (#2b1d17, very dark brown, nearly black; advisor 01:30), drawn as it is
            // (it is already a hair tone); every other colour through the hair tone as before, so "brown" (19) is brown again (r4 drew 19 as #2b1d17 as a stopgap)
            Color hair = look.HairColor == AvatarCatalogue.Espresso ? AvatarColors.Palette(AvatarCatalogue.Espresso) : AvatarParts.HairTone(AvatarColors.Palette(look.HairColor));
            string topKey = AvatarCatalogue.Key(look.Top.Id), botKey = AvatarCatalogue.Key(look.Bottom.Id), shoeKey = AvatarCatalogue.Key(look.Shoes.Id);
            string hairKey = AvatarCatalogue.Key(look.Hair.Id), hatKey = AvatarCatalogue.Key(look.Hat != null ? look.Hat.Id : "hat:none"), faceKey = AvatarCatalogue.Key(look.Face != null ? look.Face.Id : "face:smile");
            Items12.Top tp = Items12.TopOf(topKey);
            Items12.Bottom bt = Items12.BottomOf(botKey);
            if (tp.Dress) bt = new Items12.Bottom { Length = Items12.Leg.None, Fit = Items12.Fit.Regular, Skirt = Items12.Skirt.None, Mat = Items12.Cloth.Cloth };   // 12X.2: a dress hides the bottom while it is worn
            Items12.Shoe sh = Items12.ShoeOf(shoeKey);
            string extraKey = AvatarCatalogue.Key(look.Extra != null ? look.Extra.Id : "extra:none");
            Color extraC = look.Extra != null ? AvatarColors.Palette(look.Extra.Color) : Color.white;
            Color topPick = AvatarColors.Palette(look.Top.Color);
            Color topC = tp.Bib ? AvatarColors.Tint(topPick, 0.7f) : topPick;   // overalls: a light shirt under the bib
            Color botC = AvatarColors.Palette(look.Bottom.Color), shoeC = AvatarColors.Palette(look.Shoes.Color);

            Mat12 mSkin = Mat12.Skin(skin);
            int topPattern = tp.Bib || tp.Motif > 0 ? 0 : look.Top.Pattern;   // 12X.2: the Christmas sweaters are their own pattern
            Mat12 mTop = ClothMat(tp.Mat, topC, topPattern);
            Color trimC = tp.ContrastTrim ? AvatarColors.Contrast(topPick) : (tp.Gold ? Hex("#ffc533") : AvatarColors.Shade(topC, 0.18f));
            Mat12 mTrim = tp.Gold ? Mat12.Metal(trimC) : (tp.Mat == Items12.Cloth.Knit || tp.Mat == Items12.Cloth.Fleece || tp.Band ? Mat12.Knitted(trimC) : ClothMat(tp.Mat, trimC, 0));
            Mat12 mBot = tp.Dress ? mTop : ClothMat(bt.Mat, botC, look.Bottom.Pattern);
            Mat12 mBotTrim = bt.Mat == Items12.Cloth.Denim ? Mat12.Denim(AvatarColors.Tint(botC, 0.12f)) : Mat12.Cloth(AvatarColors.Shade(botC, 0.2f));
            Mat12 mInner = tp.Inner ? Mat12.Cloth(Hex("#f6f2ea")) : mSkin;

            Torso(b, rig, tp, bt, mTop, mTrim, mBot, mSkin, mInner);
            Neck(b, rig, mSkin);
            for (int s = 0; s < 2; s++)
            {
                Arm(b, rig, s, tp, mSkin, mTop, mTrim);
                Hand(b, rig, s, mSkin);
                if (Extras12.Mittens(extraKey)) Mitten(b, rig, s, extraC);
                Leg(b, rig, s, bt, sh, mSkin, mBot, mBotTrim, shoeC, tp, mTop);
                Shoe(b, rig, s, sh, shoeC, skin);
            }
            TopExtras(b, rig, tp, topKey, mTop, mTrim, topPick, mInner, tp.Motif > 0 ? 0 : look.Top.Pattern);
            BottomExtras(b, rig, bt, mBot, mBotTrim, botC, tp);
            if (hatKey == BakerOutfit.HatKey) BakerOutfit.Apron(b, rig);   // POL34: over the clothes, before the head

            // the head, face, hair, hat and glasses in the head frame, then onto the body
            int from = b.Count;
            Face12.Head(b, rig, skin, hair, faceKey);
            Hair12.Build(b, rig, hairKey, hatKey, hair);
            Hair12.Hat(b, rig, hatKey, look.Hat != null ? AvatarColors.Palette(look.Hat.Color) : Color.white);
            if (look.Glasses != null) Gear12.Glasses(b, rig, AvatarCatalogue.Key(look.Glasses.Id), AvatarColors.Palette(look.Glasses.Color));
            b.Transform(from, rig.HeadC, rig.HeadPos, rig.HeadS);
            float chin = p.Chin + 0.01f * rig.H, low = p.NeckBase - 0.05f * rig.H;
            b.Blend(from, rig.Head, rig.Chest, q => Kit12.Smooth(chin, low, q.y));

            if (Extras12.Scarf(extraKey)) Scarf(b, rig, tp, extraC);
            if (look.Bag != null) Gear12.Bag(b, rig, AvatarCatalogue.Key(look.Bag.Id), AvatarColors.Palette(look.Bag.Color));
            if (guitar && look.Guitar != null) Gear12.Guitar(b, rig, AvatarCatalogue.Key(look.Guitar.Id), AvatarColors.Palette(look.Guitar.Color));
        }

        public static Mat12 ClothMat(Items12.Cloth k, Color c, int pattern)
        {
            switch (k)
            {
                case Items12.Cloth.Knit: return Mat12.Knitted(c, pattern);
                case Items12.Cloth.Denim: return Mat12.Denim(c, pattern);
                case Items12.Cloth.Leather: return Mat12.Leather(c, pattern);
                case Items12.Cloth.Quilted: return Mat12.Quilted(c, pattern);
                case Items12.Cloth.Sequin: return Mat12.Glitter(c, pattern);
                case Items12.Cloth.Rain: return Mat12.Shiny(c, pattern);
                case Items12.Cloth.Satin: { Mat12 m = Mat12.Cloth(c, pattern, 0.5f); m.Detail = 0.15f; return m; }
                case Items12.Cloth.Fleece: { Mat12 m = Mat12.Cloth(c, pattern, 0.12f); m.Detail = 0.3f; m.Scale = 8f; return m; }
            }
            return Mat12.Cloth(c, pattern);
        }

        // ---------------------------------------------------------------- body

        static float TopHemY(Prop12 p, Items12.Top tp) { return Mathf.Lerp(p.WaistY, p.SeatY, Mathf.Min(tp.Hem, 1.05f)); }
        static float PantsWaistY(Prop12 p) { return Mathf.Lerp(p.WaistY, p.HipY, 0.45f); }

        static void Torso(Build12 b, Rig rig, Items12.Top tp, Items12.Bottom bt, Mat12 top, Mat12 trim, Mat12 bot, Mat12 skin, Mat12 inner)
        {
            if (People38.Body) { Torso38(b, rig, tp, bt, top, trim, bot, skin, inner); return; }   // PEOPLE38
            Prop12 p = rig.Pr;
            float H = rig.H;
            float y0 = p.SeatY - 0.004f * H, y1 = s_TY[7];
            float yHem = TopHemY(p, tp), yBand = yHem + 0.022f * H;
            bool band = tp.Band;
            s_Y.Clear();
            const int n = 44;
            for (int i = 0; i <= n; i++) s_Y.Add(Mathf.Lerp(y0, y1, i / (float)n));
            s_Y.Add(yHem - 0.0004f); s_Y.Add(yHem + 0.0004f);
            if (band) { s_Y.Add(yBand - 0.0004f); s_Y.Add(yBand + 0.0004f); }
            s_Y.Sort();
            s_R.Clear();
            float pw = PantsWaistY(p);
            for (int i = 0; i < s_Y.Count; i++)
            {
                float y = s_Y[i];
                Vector3 t = TorsoAt(y);
                Mat12 m; float grow;
                if (y < yHem) { m = bot; grow = y < pw ? 0.004f * H : 0.002f * H; }
                else if (band && y < yBand) { m = trim; grow = 0.009f * H; }
                else { m = top; grow = (tp.Mat == Items12.Cloth.Quilted ? 0.01f : 0.006f) * H; }
                float tt = (y - y0) / (y1 - y0);
                s_R.Add(new Ring { C = new Vector3(0f, y, t.z), S = Vector3.right, U = Vector3.forward, Rs = t.x + grow, Ru = t.y + grow, E = TorsoE, T = tt, M = m });
            }
            Kit12.Cap(s_R, 0, true, 6);
            Kit12.Cap(s_R, s_R.Count - 1, false, 4);
            bool sleeveless = tp.Sleeve == AvatarParts.Sleeve.None;
            float shW = p.ShoulderW * H, chestY = p.ChestY, nb = p.NeckBase, yl = Mathf.Lerp(p.WaistY, nb, 0.45f);
            float puffs = tp.Puffs ? 0.012f * H : 0f;
            int from = Kit12.Sweep(b, s_R, 60, puffs > 0f ?   // r3: 60 round (44 drew stair-stepped necklines)
                (ri, a, cs, sn) =>
            {
                float y = s_R[ri].C.y;
                return y > yHem + 0.02f * H && y < nb - 0.02f * H ? 1f + puffs * Mathf.Pow(Mathf.Abs(Mathf.Sin((y - yHem) / H * 38f)), 0.6f) / Mathf.Max(0.05f, s_R[ri].Rs) : 1f;
            } : (Kit12.RadiusFn)null, (int r, float a, Vector3 q, ref Mat12 m) =>
            {
                if (q.y < yHem) return;
                // sleeveless tops: the shoulders and armholes show skin
                if (sleeveless && q.y > chestY - 0.01f * H && Mathf.Abs(q.x) > shW * (tp.Neck == Items12.Neck.Scoop ? 0.5f : 0.62f)) m = skin;
                // necklines that open the front
                if (q.z > 0f)
                {
                    float ax = Mathf.Abs(q.x);
                    if (tp.Neck == Items12.Neck.Scoop && q.y > nb - 0.07f * H * (1f - Mathf.Pow(ax / (shW * 0.48f), 2f))) m = skin;
                    // 12.1 r4: V-necks and lapels are no longer painted here (vertex by vertex they drew a staircase): a clean panel is laid in (VPanel)
                    if (tp.Neck == Items12.Neck.Sailor && q.y > nb - 0.035f * H - Mathf.Max(0f, 0.12f * H - ax * 2f)) m = inner;
                }
            });
            b.Skin(from, 0.025f * H, rig.Seg(rig.Hips, rig.PHips + V(0, -0.06f * H, 0), rig.PSpine), rig.Seg(rig.Spine, rig.PSpine, rig.PChest), rig.Seg(rig.Chest, rig.PChest, V(0, p.NeckBase, 0)));
        }

        static void Neck(Build12 b, Rig rig, Mat12 skin)
        {
            Prop12 p = rig.Pr;
            float H = rig.H;
            s_R.Clear();
            Vector3 a = V(0, p.NeckBase - 0.03f * H, -0.004f * H), c = V(0, p.Chin + 0.25f * p.HeadH, p.HeadZ - 0.004f * H);
            Kit12.Path(s_R, new[] { a, Vector3.Lerp(a, c, 0.5f) + V(0, 0, 0.002f * H), c }, 10, Vector3.right,
                t => { float r = Mathf.Lerp(p.NeckR * 1.12f, p.NeckR * 0.95f, t) * H * (People38.Body ? 1.07f : 1f); return new Vector2(r, r * 0.95f); }, skin, false, false);
            int from = Kit12.Sweep(b, s_R, 20);
            NeckShade38(b, rig, from);   // PEOPLE38
            b.Skin(from, 0.012f * H, rig.Seg(rig.Chest, rig.PChest, V(0, p.NeckBase - 0.01f * H, 0)), rig.Seg(rig.Head, rig.PHead, rig.PHead + V(0, 0.4f * p.HeadH, 0)));
        }

        static void Arm(Build12 b, Rig rig, int s, Items12.Top tp, Mat12 skin, Mat12 top, Mat12 trim)
        {
            if (People38.Body) { Arm38(b, rig, s, tp, skin, top, trim); return; }   // PEOPLE38
            Prop12 p = rig.Pr;
            float H = rig.H, sx = Sx(s);
            // 12.1 (CHAR12c): the arm starts under the torso's shoulder slope (it began higher and its thick start stood above the shoulder line: square shoulders)
            Vector3 sh0 = V(sx * p.ShX * H * 0.52f, p.ShoulderY + 0.002f * H, 0f), sh1 = V(sx * p.ShX * H, p.ShoulderY, 0f);
            float lenU = (rig.PLA[s] - sh1).magnitude, lenF = (rig.PWR[s] - rig.PLA[s]).magnitude, lenA = (sh1 - sh0).magnitude;
            float total = lenA + lenU + lenF;
            float tSh = lenA / total, tEl = (lenA + lenU) / total;
            AvatarParts.Sleeve sleeve = tp.Sleeve;
            float tEnd = sleeve == AvatarParts.Sleeve.Long ? 0.985f : (sleeve == AvatarParts.Sleeve.Short ? Mathf.Lerp(tSh, tEl, 0.4f) : 0f);
            bool cuff = sleeve == AvatarParts.Sleeve.Long && tp.Cuffs;
            const float tCuff = 0.93f;
            float ra = p.UpperArmR * H, rf = p.ForeArmR * H, rw = p.WristR * H;
            var splits = new List<float>(6);
            if (tEnd > 0f) splits.Add(tEnd);
            if (cuff) splits.Add(tCuff);
            if (tp.SleeveStripes) { splits.Add(tSh + 0.1f); splits.Add(tSh + 0.13f); splits.Add(tSh + 0.16f); splits.Add(tSh + 0.19f); }
            s_R.Clear();
            Kit12.Path(s_R, new[] { sh0, sh1, rig.PLA[s], rig.PWR[s] }, 30, Vector3.forward,
                t =>
                {
                    float r = Kit12.Key(new[] { 0f, tSh, tSh + 0.08f, tEl - 0.03f, tEl, tEl + 0.12f, 1f }, new[] { ra * 1.1f, ra * 1.16f, ra * 1.04f, rf * 1.05f, rf, rf * 1.06f, rw }, t);
                    return new Vector2(r, r * 0.92f);
                },
                skin, true, true, 1f, splits.ToArray(), 5);
            Mat12 stripe = Mat12.Knitted(AvatarColors.Contrast(top.C));
            if (tp.Fur && cuff) trim = Mat12.Fur(Hex("#fbf8f2"), 0.25f);   // 12X.2: the winter coat's fluffy cuffs
            for (int i = 0; i < s_R.Count; i++)
            {
                Ring g = s_R[i];
                if (g.T < tEnd)
                {
                    float grow = sleeve == AvatarParts.Sleeve.Short ? (0.006f + 0.006f * g.T / tEnd) * H : (tp.Mat == Items12.Cloth.Quilted ? 0.01f : 0.0055f) * H;
                    g.M = cuff && g.T > tCuff ? trim : top;
                    if (cuff && g.T > tCuff) grow += 0.002f * H;
                    if (tp.SleeveStripes && ((g.T > tSh + 0.1f && g.T < tSh + 0.13f) || (g.T > tSh + 0.16f && g.T < tSh + 0.19f))) g.M = stripe;
                    g.Rs += grow; g.Ru += grow;
                }
                s_R[i] = g;
            }
            float puffs = tp.Puffs ? 0.008f * H : 0f;
            int from = Kit12.Sweep(b, s_R, 20, puffs > 0f ? (ri, a, cs, sn) => s_R[ri].T < tEnd && s_R[ri].T > 0.12f ? 1f + puffs * Mathf.Abs(Mathf.Sin(s_R[ri].T * 30f)) / Mathf.Max(0.02f, s_R[ri].Rs) : 1f : (Kit12.RadiusFn)null);
            b.Skin(from, 0.012f * H, rig.Seg(rig.Chest, rig.PChest, V(0, p.NeckBase, 0)), rig.Seg(rig.UA[s], rig.PUA[s], rig.PLA[s]), rig.Seg(rig.LA[s], rig.PLA[s], rig.PWR[s]), rig.Seg(rig.WR[s], rig.PWR[s], rig.PHD[s]));
        }

        /// <summary>A hand: a soft palm, four fingers and a thumb (palm down in the rest pose, thumb forward), sized from the body's hand length.</summary>
        static void Hand(Build12 b, Rig rig, int s, Mat12 skin)
        {
            if (People38.Body) { Hand38(b, rig, s, skin); return; }   // PEOPLE38
            Prop12 p = rig.Pr;
            float L = p.Hand * rig.H;
            Vector3 w = rig.PWR[s];
            Vector3 dir = V(Sx(s), 0, 0);
            Vector3 fwd = Vector3.forward, down = Vector3.down;
            int from = b.Count;
            s_R.Clear();
            Vector3 p0 = w + dir * 0.02f * L, p1 = w + dir * 0.55f * L;
            Kit12.Path(s_R, new[] { p0, Vector3.Lerp(p0, p1, 0.5f), p1 }, 8, fwd,
                t => new Vector2(Kit12.Key(new[] { 0f, 0.5f, 1f }, new[] { 0.16f * L, 0.21f * L, 0.205f * L }, t), Kit12.Key(new[] { 0f, 0.5f, 1f }, new[] { 0.12f * L, 0.12f * L, 0.1f * L }, t)), skin, true, true, 0.8f, null, 4);
            Kit12.Sweep(b, s_R, 16);
            float[] zs = { -0.135f, -0.045f, 0.045f, 0.135f };
            float[] len = { 0.36f, 0.45f, 0.48f, 0.42f };
            for (int f = 0; f < 4; f++)
            {
                Vector3 bs = p1 + fwd * zs[f] * L - dir * 0.04f * L;
                float l = len[f] * L;
                s_R.Clear();
                Kit12.Path(s_R, new[] { bs, bs + dir * l * 0.55f + down * 0.02f * L, bs + dir * l + down * 0.07f * L }, 6, fwd,
                    t => { float r = Mathf.Lerp(0.058f, 0.046f, t) * L; return new Vector2(r, r * 0.92f); }, skin, true, true, 1f, null, 3);
                Kit12.Sweep(b, s_R, 10);
            }
            Vector3 tb = Vector3.Lerp(p0, p1, 0.35f) + fwd * 0.15f * L + down * 0.015f * L;
            s_R.Clear();
            Kit12.Path(s_R, new[] { tb, tb + dir * 0.11f * L + fwd * 0.11f * L + down * 0.02f * L, tb + dir * 0.2f * L + fwd * 0.17f * L + down * 0.05f * L }, 6, Vector3.up,
                t => { float r = Mathf.Lerp(0.07f, 0.055f, t) * L; return new Vector2(r, r); }, skin, true, true, 1f, null, 3);
            Kit12.Sweep(b, s_R, 10);
            b.Skin(from, 0.05f * L, rig.Seg(rig.WR[s], rig.PWR[s] - dir * 0.1f * L, rig.PWR[s]), rig.Seg(rig.HD[s], rig.PHD[s] - dir * 0.1f * L, rig.PHD[s] + dir * 0.8f * L));
        }


        // ---------------------------------------------------------------- 12X.2 (XMASWEAR): the season's wear

        static readonly Color XmasWhite = new Color(0.98f, 0.97f, 0.95f), XmasGreen = new Color(0.17f, 0.55f, 0.29f), XmasGold = new Color(1f, 0.78f, 0.2f), XmasRed = new Color(0.86f, 0.16f, 0.2f), XmasBrown = new Color(0.55f, 0.35f, 0.2f);

        static void Flake(Build12 b, Vector3 c, float x, float y, float r, float lift, Mat12 m, float tube)
        {
            for (int k = 0; k < 3; k++)
            {
                float a = k * Mathf.PI / 3f + 0.2f;
                float dx = Mathf.Cos(a) * r, dy = Mathf.Sin(a) * r;
                Rod(b, new[] { OnFront(y - dy, x - dx, lift), OnFront(y + dy, x + dx, lift) }, tube, m, 4);
            }
            Button(b, OnFront(y, x, lift + tube * 0.5f), V(0, 0, 1), tube * 2.2f, m);
        }

        /// <summary>The Christmas sweaters' motif on the chest: 1 snowflakes, 2 a tree with ornaments, 3 a reindeer face. Flat shapes on the knit, in their own colours.</summary>
        static void XmasMotif(Build12 b, Rig rig, int motif, float g)
        {
            Prop12 p = rig.Pr;
            float H = rig.H, cw = p.ChestW * H;
            float yc = Mathf.Lerp(p.ChestY, p.WaistY, 0.42f), lift = g + 0.004f * H;
            Mat12 white = Mat12.Knitted(XmasWhite), gold = Mat12.Metal(XmasGold), red = Mat12.Gloss(XmasRed, 0.6f), green = Mat12.Knitted(XmasGreen), brown = Mat12.Knitted(XmasBrown);
            switch (motif)
            {
                case 1:
                {
                    float[] fx = { 0f, -0.55f, 0.55f, -0.3f, 0.3f }, fy = { 0.0f, 0.45f, 0.45f, -0.5f, -0.5f }, fr = { 0.2f, 0.1f, 0.1f, 0.09f, 0.09f };
                    for (int i = 0; i < 5; i++) Flake(b, V(0, 0, 0), fx[i] * cw, yc + fy[i] * (p.ChestY - p.WaistY) * 0.5f, fr[i] * cw, lift, white, 0.0035f * H);
                    break;
                }
                case 2:
                {
                    float hh = (p.ChestY - p.WaistY) * 0.2f;
                    for (int i = 0; i < 3; i++)
                    {
                        float y = yc + (0.55f - i * 0.5f) * hh * 1.6f, w = cw * (0.28f + 0.2f * i);
                        Patch(b, OnFront(y, 0f, lift + 0.001f * H * i), FrontN(y, 0f), Vector3.up, w, hh * 0.85f, 0.004f * H, green, 0.5f);
                    }
                    Patch(b, OnFront(yc - 1.35f * hh * 1.6f * 0.5f - hh * 0.3f, 0f, lift), FrontN(yc, 0f), Vector3.up, cw * 0.07f, hh * 0.35f, 0.004f * H, brown, 0.6f);
                    Gear12.Star(b, OnFront(yc + 0.55f * hh * 1.6f + hh * 0.95f, 0f, lift + 0.003f * H), FrontN(yc, 0f), 0.02f * H, 0.004f * H, gold);
                    float[] ox = { -0.25f, 0.25f, 0.0f, -0.4f, 0.42f }, oy = { 0.45f, 0.45f, -0.05f, -0.55f, -0.55f };
                    for (int i = 0; i < 5; i++) Button(b, OnFront(yc + oy[i] * hh * 1.6f, ox[i] * cw, lift + 0.006f * H), V(0, 0, 1), 0.0075f * H, i % 2 == 0 ? red : gold);
                    break;
                }
                case 3:
                {
                    float r = cw * 0.34f;
                    Patch(b, OnFront(yc - 0.01f * H, 0f, lift), FrontN(yc, 0f), Vector3.up, r, r * 1.1f, 0.006f * H, Mat12.Knitted(new Color(0.76f, 0.55f, 0.36f)), 0.8f);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Vector3 b0 = OnFront(yc + r * 0.95f, s * r * 0.45f, lift + 0.004f * H);
                        Rod(b, new[] { b0, b0 + V(s * 0.015f * H, 0.045f * H, 0.002f * H), b0 + V(s * 0.04f * H, 0.085f * H, 0.002f * H) }, 0.004f * H, brown, 6);
                        Rod(b, new[] { b0 + V(s * 0.012f * H, 0.035f * H, 0.002f * H), b0 + V(s * 0.04f * H, 0.05f * H, 0.002f * H) }, 0.003f * H, brown, 4);
                        Button(b, OnFront(yc + r * 0.25f, s * r * 0.42f, lift + 0.007f * H), V(0, 0, 1), 0.006f * H, Mat12.Gloss(new Color(0.1f, 0.08f, 0.08f), 0.7f));
                    }
                    Button(b, OnFront(yc - r * 0.25f, 0f, lift + 0.01f * H), V(0, 0, 1), 0.0105f * H, red);
                    break;
                }
            }
        }

        /// <summary>12X.2: mittens over the hand: a soft knitted mitt with a thumb and a contrast cuff at the wrist, in the picked colour.</summary>
        static void Mitten(Build12 b, Rig rig, int s, Color c)
        {
            Prop12 p = rig.Pr;
            float H = rig.H, L = p.Hand * H;
            Vector3 w = rig.PWR[s], dir = V(Sx(s), 0, 0), fwd = Vector3.forward;
            Mat12 knit = Mat12.Knitted(c), cuffM = Mat12.Knitted(AvatarColors.Contrast(c));
            int from = b.Count;
            s_R.Clear();
            Kit12.Ellipsoid(s_R, w + dir * 0.56f * L + Vector3.down * 0.02f * L, dir, fwd, 0.62f * L, 0.3f * L, 0.2f * L, knit, 10);
            Kit12.Sweep(b, s_R, 20);
            Vector3 tb = Vector3.Lerp(w + dir * 0.02f * L, w + dir * 0.55f * L, 0.35f) + fwd * 0.15f * L + Vector3.down * 0.015f * L;
            Vector3 td = (dir * 0.5f + fwd * 0.5f).normalized;
            s_R.Clear();
            Kit12.Ellipsoid(s_R, tb + td * 0.13f * L, td, Vector3.up, 0.2f * L, 0.1f * L, 0.1f * L, knit, 8);
            Kit12.Sweep(b, s_R, 14);
            Kit12.Torus(b, s_Tmp, w + dir * 0.04f * L, dir, fwd, p.WristR * H * 1.5f, p.WristR * H * 1.5f, 0.03f * L, 0.08f * L, cuffM, 24, 8);
            b.Skin(from, 0.05f * L, rig.Seg(rig.WR[s], rig.PWR[s] - dir * 0.1f * L, rig.PWR[s]), rig.Seg(rig.HD[s], rig.PHD[s] - dir * 0.1f * L, rig.PHD[s] + dir * 0.8f * L));
        }

        /// <summary>12X.2: a knitted scarf in the picked colour: two wraps with a contrast stripe round the neck and a striped tail down the front.</summary>
        static void Scarf(Build12 b, Rig rig, Items12.Top tp, Color c)
        {
            Prop12 p = rig.Pr;
            float H = rig.H, nb = p.NeckBase, nr = p.NeckR * H;
            Mat12 knit = Mat12.Knitted(c), stripe = Mat12.Knitted(AvatarColors.Contrast(c));
            float k = tp.Neck == Items12.Neck.Stand ? 1.95f : (tp.Neck == Items12.Neck.Turtle ? 1.75f : (tp.Neck == Items12.Neck.Hood ? 1.55f : 1.4f));
            int from = b.Count;
            Vector3 t0 = TorsoAt(nb);
            for (int i = 0; i < 3; i++)
                Kit12.Torus(b, s_Tmp, V(0, nb + (0.006f + 0.012f * i) * H, t0.z), Vector3.up, Vector3.right, nr * k, nr * k * 0.96f, 0.0095f * H, 0.0095f * H, i == 1 ? stripe : knit, 32, 8);
            float x0 = nr * 0.95f;
            s_R.Clear();
            Kit12.Path(s_R, new[] { OnFront(nb + 0.012f * H, x0, 0.018f * H), OnFront(nb - 0.07f * H, x0 * 1.1f, 0.018f * H), OnFront(nb - 0.15f * H, x0 * 1.15f, 0.015f * H), OnFront(nb - 0.23f * H, x0 * 1.15f, 0.013f * H) },
                14, Vector3.right, t => new Vector2(0.03f * H, 0.0075f * H), knit, true, true, 0.6f, new[] { 0.7f, 0.77f, 0.86f, 0.93f }, 2);
            for (int i = 0; i < s_R.Count; i++)
            {
                Ring g = s_R[i];
                if ((g.T > 0.7f && g.T < 0.77f) || (g.T > 0.86f && g.T < 0.93f)) g.M = stripe;
                s_R[i] = g;
            }
            Kit12.Sweep(b, s_R, 12);
            b.Skin(from, 0.02f * H, rig.Seg(rig.Spine, rig.PSpine, rig.PChest), rig.Seg(rig.Chest, rig.PChest, V(0, nb, 0)), rig.Seg(rig.Head, rig.PHead, rig.PHead + V(0, 0.4f * p.HeadH, 0)));
        }

        /// <summary>12.1 r5 (CHAR12e): where a long coat's skirt ends (raincoat), or a very low value when the top has none.</summary>
        static float CoatHemY(Prop12 p, Items12.Top tp) { return tp.Hem > 1.05f ? Mathf.Lerp(p.SeatY, p.KneeY, Mathf.Min(1f, tp.Hem - 1f)) : -1e6f; }

        static void Leg(Build12 b, Rig rig, int s, Items12.Bottom bt, Items12.Shoe sh, Mat12 skin, Mat12 bot, Mat12 trim, Color shoeC, Items12.Top tp, Mat12 coat)
        {
            Prop12 p = rig.Pr;
            float H = rig.H, sx = Sx(s);
            Vector3 top = V(sx * p.HipX * H * 0.85f, p.HipY + 0.006f * H, -0.004f * H), knee = rig.PLL[s], ankle = rig.PFT[s] + V(0, 0.004f * H, 0.004f * H);
            float yTop = top.y, yAnk = ankle.y;
            float tKnee = Mathf.Clamp01((yTop - knee.y) / (yTop - yAnk));
            float tEnd = 0f;
            switch (bt.Length)
            {
                case Items12.Leg.Full: tEnd = bt.Fit == Items12.Fit.Jogger ? 0.965f : 0.985f; break;
                case Items12.Leg.Capri: tEnd = Mathf.Clamp01((yTop - Mathf.Lerp(knee.y, yAnk, 0.5f)) / (yTop - yAnk)); break;
                case Items12.Leg.Shorts: tEnd = Mathf.Clamp01((yTop - Mathf.Lerp(p.HipY, knee.y, bt.Rolled ? 0.52f : 0.56f)) / (yTop - yAnk)); break;
            }
            float tShaft = sh.Shaft > 0f ? Mathf.Clamp01((yTop - Mathf.Lerp(yAnk, knee.y, sh.Shaft)) / (yTop - yAnk)) : 2f;
            float tSock = sh.Socks ? Mathf.Clamp01((yTop - Mathf.Lerp(yAnk, knee.y, 0.3f)) / (yTop - yAnk)) : 2f;
            var splits = new List<float>(4);
            if (tEnd > 0f) splits.Add(tEnd);
            if (tShaft < 1f) splits.Add(tShaft);
            if (tSock < 1f) splits.Add(tSock);
            float tFur = sh.Fur && tShaft < 1f ? Mathf.Max(0f, tShaft - 0.085f) : 2f;   // 12X.2: snow boots' fluffy cuff, the top of the shaft
            if (tFur < 1f) splits.Add(tFur);
            if (bt.Rolled && tEnd > 0f) splits.Add(tEnd - 0.04f);
            float rt = p.Thigh * H, rk = p.KneeR * H, rc = p.Calf * H, ran = p.AnkleR * H;
            float coatHem = tp.Hem > 1.05f ? CoatHemY(p, tp) - 0.012f * H : float.MaxValue;   // no long coat: nothing is over the legs; the lining runs 1.2% of her height under the hem
            s_R.Clear();
            Kit12.Path(s_R, new[] { top, Vector3.Lerp(top, knee, 0.5f), knee, Vector3.Lerp(knee, ankle, 0.4f), ankle }, 34, Vector3.right,
                t =>
                {
                    float r = Kit12.Key(new[] { 0f, 0.12f, tKnee - 0.1f, tKnee, tKnee + 0.12f, 0.88f, 1f }, new[] { rt * 0.98f, rt, rk * 1.2f, rk, rc, ran * 1.15f, ran }, t);
                    return new Vector2(r, r * 0.97f);
                },
                skin, true, true, 1f, splits.ToArray(), 4);
            Mat12 boot = sh.Kind == Items12.ShoeKind.RainBoot ? Mat12.Shiny(shoeC) : (sh.Glitter ? Mat12.Glitter(shoeC) : Mat12.Leather(shoeC));
            Mat12 sock = Mat12.Knitted(Hex("#f7f6f2"));
            for (int i = 0; i < s_R.Count; i++)
            {
                Ring g = s_R[i];
                if (g.C.y > coatHem && g.T <= tShaft)
                {
                    // 12.1 r5 (CHAR12e, TESTER 12.1 P1-2): under a long coat the leg is dressed tight in the coat's own cloth (its lining) up from the coat's hem:
                    // no shorts or trousers show through or beside the coat, and the thigh mid-stride reads as the coat parting, not a hole
                    g.M = coat; float gc = 0.0015f * H + (g.T < tEnd ? 0.002f * H : 0f); g.Rs += gc; g.Ru += gc; s_R[i] = g; continue;
                }
                if (g.T > tFur && g.T <= tShaft) { g.M = Mat12.Fur(Hex("#fbf8f2"), 0.25f); g.Rs += 0.02f * H; g.Ru += 0.02f * H; s_R[i] = g; continue; }
                if (g.T > tShaft) { g.M = boot; float gr = (0.009f + (g.T - tShaft) * 0.004f) * H + (sh.Kind == Items12.ShoeKind.RainBoot ? (1f - g.T) * 0.012f * H : 0f); g.Rs += gr; g.Ru += gr; }
                else if (g.T < tEnd)
                {
                    float gr = 0.006f * H;
                    switch (bt.Fit)
                    {
                        case Items12.Fit.Tight: gr = 0.0015f * H; break;
                        case Items12.Fit.Loose: gr = 0.012f * H; break;
                        case Items12.Fit.Jogger: gr = 0.01f * H * (1f - 0.6f * Kit12.Smooth(0.85f, tEnd, g.T)); break;
                        case Items12.Fit.Flared: gr = 0.003f * H + 0.03f * H * Kit12.Smooth(tKnee, 1f, g.T); break;
                    }
                    if (bt.Length == Items12.Leg.Shorts) gr += 0.004f * H * g.T / Mathf.Max(0.05f, tEnd);   // r3: a slim hem (0.008 read as a bag round the thigh)
                    if (bt.Mat == Items12.Cloth.Denim && bt.Fit == Items12.Fit.Regular && bt.Length == Items12.Leg.Full) gr += 0.003f * H * Kit12.Smooth(0.6f, 0.95f, g.T);
                    g.M = bot;
                    if (bt.Rolled && g.T > tEnd - 0.04f) { g.M = trim; gr += 0.0035f * H; }
                    else if (bt.Fit == Items12.Fit.Jogger && g.T > tEnd - 0.035f) { g.M = Mat12.Knitted(trim.C); gr += 0.001f * H; }
                    else if (bt.Fit != Items12.Fit.Tight && bt.Length != Items12.Leg.Full && g.T > tEnd - 0.025f) { g.M = trim; gr += 0.0015f * H; }
                    g.Rs += gr; g.Ru += gr;
                }
                else if (g.T > tSock) { g.M = sock; g.Rs += 0.002f * H; g.Ru += 0.002f * H; }
                s_R[i] = g;
            }
            // side stripes on joggers and stage pants (the outer side of the leg)
            bool stripe = bt.Stripe || bt.GoldStripe;
            Mat12 stripeM = bt.GoldStripe ? Mat12.Metal(Hex("#ffc533")) : Mat12.Cloth(AvatarColors.Contrast(bot.C));
            float stripeEnd = tEnd;
            LegRings38(rig, bt, tEnd, tShaft, tKnee);   // PEOPLE38
            int from = Kit12.Sweep(b, s_R, 22, null, stripe ? (int r, float a, Vector3 q, ref Mat12 m) =>
            {
                if (s_R[r].T < stripeEnd - 0.04f && s_R[r].T > 0.06f && Mathf.Abs(Mathf.Cos(a * 6.2831853f) - sx) < 0.06f) m = stripeM;
            } : (Kit12.PaintFn)null);
            if (bt.Length == Items12.Leg.Full && bt.Fit != Items12.Fit.Tight) LegSeam38(b, from, Mathf.Min(tEnd, tShaft), 22);   // PEOPLE38
            b.Skin(from, 0.014f * H, rig.Seg(rig.Hips, rig.PHips, rig.PHips + V(0, 0.08f * H, 0)), rig.Seg(rig.UL[s], rig.PUL[s], rig.PLL[s]), rig.Seg(rig.LL[s], rig.PLL[s], rig.PFT[s]), rig.Seg(rig.FT[s], rig.PFT[s], rig.PTO[s]));
        }

        /// <summary>12.1 r5: where a clog ends behind the ankle and past the toe joint, in foot lengths (r4: 0.1 and 0.02).</summary>
        public static float ClogHeel = 0.035f, ClogToe = -0.02f;

        static void Shoe(Build12 b, Rig rig, int s, Items12.Shoe sh, Color shoeC, Color skin)
        {
            if (People38.Body) { Shoe38(b, rig, s, sh, shoeC, skin); return; }   // PEOPLE38
            Prop12 p = rig.Pr;
            float H = rig.H;
            Vector3 f = rig.PFT[s], toe = rig.PTO[s];
            float x = f.x;
            float L = p.Foot * H;
            bool clogK = sh.Kind == Items12.ShoeKind.Clog;
            // 12.1 r4: shorter (the clogs were clown length). 12.1 r5 (TESTER 12.1 P2-1: still 0.169 of her height): the clog ends a little behind the toe joint and its
            // heel sits closer under the ankle, about 0.15 of her height toe to heel
            float hz = f.z - (clogK ? ClogHeel : 0.16f) * L, tz = toe.z + (clogK ? ClogToe : 0.12f) * L;
            float wd = 0.2f * L;
            Mat12 upper;
            switch (sh.Kind)
            {
                case Items12.ShoeKind.Sneaker: case Items12.ShoeKind.HighTop: upper = Mat12.Cloth(shoeC); break;
                case Items12.ShoeKind.RainBoot: upper = Mat12.Shiny(shoeC); break;
                case Items12.ShoeKind.Clog: upper = sh.Glitter ? Mat12.Glitter(shoeC) : Mat12.Shiny(shoeC); break;
                case Items12.ShoeKind.Sandal: upper = Mat12.Skin(skin); break;
                default: upper = sh.Glitter ? Mat12.Glitter(shoeC) : Mat12.Leather(shoeC); break;
            }
            bool clog = sh.Kind == Items12.ShoeKind.Clog, plat = sh.Kind == Items12.ShoeKind.Platform, low = sh.Kind == Items12.ShoeKind.Flat || sh.Kind == Items12.ShoeKind.Sandal;
            float sole = (plat ? 0.08f : (clog ? 0.06f : 0.035f)) * L;
            float hTop = (clog ? 0.3f : (low ? 0.22f : 0.28f)) * L;
            float wMul = clog ? 1.18f : 1f;
            s_R.Clear();
            float yb = sole * 0.4f;
            Kit12.Path(s_R, new[] { V(x, yb + hTop * 0.55f, hz), V(x, yb + hTop * 0.5f, Mathf.Lerp(hz, tz, 0.5f)), V(x, yb + hTop * 0.38f, tz) }, 16, Vector3.right,
                t => new Vector2(Kit12.Key(new[] { 0f, 0.45f, 0.8f, 1f }, new[] { wd * 0.85f, wd * 1.05f, wd * 1.1f, wd * 0.9f }, t) * wMul,
                                 Kit12.Key(new[] { 0f, 0.4f, 0.8f, 1f }, new[] { hTop * 0.55f, hTop * 0.5f, hTop * 0.4f, hTop * 0.34f }, t)),
                upper, true, true, clog ? 0.9f : 0.82f, null, 5);
            Color soleC = sh.WhiteSole ? Hex("#f4f1ea") : (clog ? AvatarColors.Tint(shoeC, 0.35f) : AvatarColors.Shade(shoeC, 0.55f));
            if (sh.Kind == Items12.ShoeKind.GlitterBoot) soleC = Hex("#ffc533");
            Mat12 mSole = sh.Kind == Items12.ShoeKind.GlitterBoot ? Mat12.Metal(soleC) : Mat12.Rubber(soleC), mSkin = Mat12.Skin(skin), mStrap = Mat12.Leather(shoeC);
            Mat12 mStripe = Mat12.Cloth(AvatarColors.Contrast(shoeC));
            float toeZ = toe.z + 0.08f * L;
            float heelZ = f.z + 0.04f * L;
            int from = Kit12.Sweep(b, s_R, 24, null, (int r, float a, Vector3 q, ref Mat12 m) =>
            {
                if (q.y < sole) m = mSole;
                else if ((sh.Kind == Items12.ShoeKind.Sneaker || sh.Kind == Items12.ShoeKind.HighTop) && q.z > toeZ && q.y < sole + 0.12f * L) m = mSole;
                else if (sh.Kind == Items12.ShoeKind.Flat && q.y > yb + hTop * 0.55f && q.z > f.z - 0.05f * L) m = mSkin;
                else if (sh.Kind == Items12.ShoeKind.Sandal && q.y > sole + 0.02f * L) m = (Mathf.Abs(q.z - (f.z + 0.05f * L)) < 0.05f * L || Mathf.Abs(q.z - toe.z) < 0.04f * L) ? mStrap : mSkin;
                else if (clog && q.z < heelZ && q.y > sole + 0.015f * L) m = mSkin;   // the open heel: her bare heel shows
                else if (plat && q.y < sole + 0.03f * L) m = mStripe;
            });
            // flatten the sole: nothing goes below the ground
            for (int i = from; i < b.Count; i++) if (b.P[i].y < 0.002f * H) { Vector3 q = b.P[i]; q.y = 0.002f * H; b.P[i] = q; }
            int extra = b.Count;
            if (sh.Laces)
                for (int k = 0; k < 3; k++)
                {
                    float zz = Mathf.Lerp(f.z + 0.12f * L, f.z + 0.32f * L, k / 2f);
                    float yy = yb + hTop * (0.98f - 0.12f * k);
                    s_R.Clear();
                    Kit12.Path(s_R, new[] { V(x - wd * 0.45f, yy, zz), V(x, yy + 0.015f * L, zz + 0.01f * L), V(x + wd * 0.45f, yy, zz) }, 6, Vector3.forward, t => new Vector2(0.018f * L, 0.012f * L), Mat12.Cloth(Hex("#fbfbf8")), true, true, 1f, null, 2);
                    Kit12.Sweep(b, s_R, 6);
                }
            if (sh.Bow)
            {
                s_R.Clear();
                Kit12.Ellipsoid(s_R, V(x, yb + hTop * 0.82f, toe.z + 0.02f * L), Vector3.right, Vector3.forward, 0.12f * L, 0.05f * L, 0.04f * L, Mat12.Cloth(AvatarColors.Tint(shoeC, 0.4f)), 8);
                Kit12.Sweep(b, s_R, 10);
            }
            if (clog)
            {
                // the clog's little vent holes on top of the toe box. 12.1 r5: on the toe box's own surface (r4 kept r3's places past the shortened toe, so they
                // floated in front of it)
                for (int k = 0; k < 6; k++)
                {
                    float zz = Mathf.Lerp(tz - 0.45f * L, tz - 0.14f * L, (k % 3) / 2f), xx = x + (k < 3 ? -0.07f : 0.07f) * L;
                    float tt = Mathf.Clamp01((zz - hz) / Mathf.Max(1e-4f, tz - hz));
                    float yTop = yb + hTop * (Kit12.Key(new[] { 0f, 0.5f, 1f }, new[] { 0.55f, 0.5f, 0.38f }, tt) + Kit12.Key(new[] { 0f, 0.4f, 0.8f, 1f }, new[] { 0.55f, 0.5f, 0.4f, 0.34f }, tt) * 0.97f);
                    s_R.Clear();
                    Kit12.Ellipsoid(s_R, V(xx, yTop - 0.004f * L, zz), Vector3.up, Vector3.right, 0.008f * L, 0.022f * L, 0.022f * L, Mat12.Rubber(AvatarColors.Shade(shoeC, 0.35f)), 6);
                    Kit12.Sweep(b, s_R, 8);
                }
                // 12.1 r5: the heel strap round the back of her bare heel, fixed to the clog's sides by a stud each side (TESTER 12.1 P2-1: studs on the heel)
                float W = wd * wMul * 1.1f, yS = yb + hTop * 0.78f, zA = f.z + 0.02f * L, zBack = hz - 0.19f * L;
                Mat12 strapM = Mat12.Shiny(AvatarColors.Shade(shoeC, 0.12f));
                s_R.Clear();
                Kit12.Path(s_R, new[] { V(x - W, yS, zA), V(x - W * 0.9f, yS + 0.03f * L, Mathf.Lerp(zA, zBack, 0.6f)), V(x, yS + 0.06f * L, zBack), V(x + W * 0.9f, yS + 0.03f * L, Mathf.Lerp(zA, zBack, 0.6f)), V(x + W, yS, zA) },
                    18, Vector3.up, t => new Vector2(0.032f * L, 0.011f * L), strapM, true, true, 1f, null, 2);
                Kit12.Sweep(b, s_R, 8);
                for (int sd = -1; sd <= 1; sd += 2)
                    Button(b, V(x + sd * (W + 0.012f * L), yS, zA), V(sd, 0, 0), 0.03f * L, Mat12.Metal(AvatarColors.Tint(shoeC, 0.55f)));
            }
            if (sh.Kind == Items12.ShoeKind.HighTop)
                Kit12.Torus(b, s_Tmp, V(x, yb + hTop + 0.05f * L, f.z), Vector3.up, Vector3.right, p.AnkleR * H * 1.5f, p.AnkleR * H * 1.5f, 0.03f * L, 0.03f * L, Mat12.Rubber(Hex("#f4f1ea")), 20, 6);
            b.Skin(from, 0.012f * H, rig.Seg(rig.LL[s], rig.PFT[s] + V(0, 0.04f * H, 0), rig.PFT[s] + V(0, 0.08f * H, 0)), rig.Seg(rig.FT[s], rig.PFT[s], rig.PTO[s]), rig.Seg(rig.TO[s], rig.PTO[s], rig.PTO[s] + V(0, 0, 0.3f * L)));
            if (b.Count > extra) b.Skin(extra, 0.012f * H, rig.Seg(rig.FT[s], rig.PFT[s], rig.PTO[s]), rig.Seg(rig.TO[s], rig.PTO[s], rig.PTO[s] + V(0, 0, 0.3f * L)));
        }

        // ---------------------------------------------------------------- clothes

        /// <summary>A flattened rounded patch (pockets, bibs, flaps, collars): centre, its normal, its up direction on the surface, half sizes, thickness.</summary>
        public static int Patch(Build12 b, Vector3 c, Vector3 n, Vector3 up, float hw, float hh, float th, Mat12 m, float e = 0.45f)
        {
            s_R.Clear();
            n.Normalize();
            Vector3 side = Vector3.Cross(up, n);
            if (side.sqrMagnitude < 1e-6f) side = Vector3.right;
            side.Normalize();
            Kit12.Ellipsoid(s_R, c, n, side, th, hw, hh, m, 7, e);
            return Kit12.Sweep(b, s_R, 24);
        }

        /// <summary>
        /// 12.1 r4 (CHAR12d): what shows inside a V-neck or between lapels, as its own panel lying on the torso front: a V from its tip at <paramref name="yTip"/>
        /// (on the centre line) widening in straight lines to <paramref name="wTop"/> each side at <paramref name="yTop"/>, <paramref name="lift"/> off the body.
        /// Skinned like the torso. Replaces the r3 per-vertex paint, whose edge followed the torso's rings and drew a staircase.
        /// </summary>
        static void VPanel(Build12 b, Rig rig, float yTip, float yTop, float wTop, float lift, Mat12 m)
        {
            const int rows = 12, cols = 10;
            int from = b.Count;
            for (int r = 0; r <= rows; r++)
            {
                float t = r / (float)rows, y = Mathf.Lerp(yTip, yTop, t), w = Mathf.Max(0.0005f * rig.H, wTop * t);
                for (int c = 0; c <= cols; c++)
                {
                    float x = Mathf.Lerp(-w, w, c / (float)cols);
                    b.Add(OnFront(y, x, lift), FrontN(y, x), m, new Vector2(x, y));
                }
            }
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < cols; c++)
                {
                    int v00 = from + r * (cols + 1) + c, v01 = v00 + 1, v10 = v00 + cols + 1, v11 = v10 + 1;
                    Vector3 o = b.N[v00] + b.N[v11];
                    b.TriFacing(v00, v10, v11, o);
                    b.TriFacing(v00, v11, v01, o);
                }
            b.Skin(from, 0.025f * rig.H, rig.Seg(rig.Spine, rig.PSpine, rig.PChest), rig.Seg(rig.Chest, rig.PChest, V(0, rig.Pr.NeckBase, 0)));
        }

        public static void Rod(Build12 b, Vector3[] pts, float r, Mat12 m, int n = 10)
        {
            s_R.Clear();
            Kit12.Path(s_R, pts, n, Vector3.right, t => new Vector2(r, r), m, true, true, 1f, null, 2);
            Kit12.Sweep(b, s_R, 6);
        }

        public static void Button(Build12 b, Vector3 c, Vector3 n, float r, Mat12 m)
        {
            s_R.Clear();
            Kit12.Ellipsoid(s_R, c, n, Vector3.right, r * 0.4f, r, r, m, 6);
            Kit12.Sweep(b, s_R, 10);
        }

        static void TorsoRing(Build12 b, float y, float grow, float tube, float tubeUp, Mat12 m)
        {
            Vector3 t = TorsoAt(y);
            Kit12.Torus(b, s_Tmp, new Vector3(0f, y, t.z), Vector3.up, Vector3.right, t.x + grow, t.y + grow, tube, tubeUp, m, 40, 8);
        }

        static void TopExtras(Build12 b, Rig rig, Items12.Top tp, string key, Mat12 top, Mat12 trim, Color pick, Mat12 inner, int pattern)
        {
            Prop12 p = rig.Pr;
            float H = rig.H;
            int from = b.Count;
            float nb = p.NeckBase, yHem = TopHemY(p, tp);
            float g = (tp.Mat == Items12.Cloth.Quilted ? 0.01f : 0.006f) * H;   // how far the top stands off the body
            Mat12 metal = Mat12.Metal(tp.Gold ? Hex("#ffc533") : AvatarColors.Tint(pick, 0.55f));
            float nr = p.NeckR * H;
            switch (tp.Neck)
            {
                case Items12.Neck.Crew:
                    TorsoRing(b, nb + 0.004f * H, g * 0.6f - 0.004f * H, 0.006f * H, 0.006f * H, trim);
                    break;
                case Items12.Neck.Stand:
                {
                    s_R.Clear();
                    Kit12.Path(s_R, new[] { V(0, nb - 0.01f * H, -0.002f * H), V(0, nb + 0.045f * H, 0.002f * H) }, 6, Vector3.right, t => new Vector2(nr * (1.6f - 0.15f * t), nr * (1.5f - 0.12f * t)), tp.ContrastTrim ? trim : top, false, false);
                    Kit12.Sweep(b, s_R, 24);
                    Kit12.Torus(b, s_Tmp, V(0, nb + 0.045f * H, 0.002f * H), Vector3.up, Vector3.right, nr * 1.45f, nr * 1.38f, 0.004f * H, 0.004f * H, trim, 24, 6);
                    break;
                }
                case Items12.Neck.Turtle:
                {
                    s_R.Clear();
                    Kit12.Path(s_R, new[] { V(0, nb - 0.01f * H, -0.002f * H), V(0, p.Chin - 0.012f * H, p.HeadZ * 0.6f) }, 8, Vector3.right, t => new Vector2(nr * 1.32f, nr * 1.28f), top, false, false);
                    Kit12.Sweep(b, s_R, 24);
                    Kit12.Torus(b, s_Tmp, V(0, nb + 0.025f * H, 0f), Vector3.up, Vector3.right, nr * 1.4f, nr * 1.36f, 0.012f * H, 0.016f * H, trim, 28, 8);
                    break;
                }
                case Items12.Neck.Polo:
                case Items12.Neck.Shirt:
                    for (int s = -1; s <= 1; s += 2)
                    {
                        float y = nb - 0.012f * H, x = s * nr * 1.05f;
                        Patch(b, OnFront(y, x, 0.006f * H), FrontN(y, x) + V(0, 0.6f, 0), V(-s * 0.5f, -1f, 0f).normalized, 0.022f * H, 0.03f * H, 0.003f * H, tp.Neck == Items12.Neck.Polo ? trim : top, 0.6f);
                    }
                    TorsoRing(b, nb + 0.004f * H, g * 0.5f - 0.003f * H, 0.007f * H, 0.009f * H, tp.Neck == Items12.Neck.Polo ? trim : top);
                    break;
                case Items12.Neck.VNeck:
                    // 12.1 r4: the shirt (or skin) inside the V as one clean panel, its edges straight lines under the trim
                    VPanel(b, rig, nb - 0.1f * H, nb + 0.002f * H, nr * 1.1f, g + 0.0015f * H, inner);
                    for (int s = -1; s <= 1; s += 2)
                        Rod(b, new[] { OnFront(nb, s * nr * 1.1f, g), OnFront(nb - 0.1f * H, s * 0.004f * H, g + 0.002f * H) }, 0.005f * H, trim);
                    break;
                case Items12.Neck.Lapel:
                    VPanel(b, rig, Mathf.Lerp(p.WaistY, nb, 0.45f), nb + 0.004f * H, nr * 1.3f, g + 0.0015f * H, inner);   // 12.1 r4: clean, under the lapels
                    for (int s = -1; s <= 1; s += 2)
                    {
                        float yl = Mathf.Lerp(p.WaistY, nb, 0.45f);
                        Vector3 a = OnFront(nb + 0.005f * H, s * nr * 1.3f, g + 0.002f * H), c = OnFront(yl, s * 0.006f * H, g + 0.003f * H);
                        Vector3 mid = OnFront(Mathf.Lerp(nb, yl, 0.4f), s * p.ChestW * H * 0.5f, g + 0.003f * H);
                        s_R.Clear();
                        Kit12.Path(s_R, new[] { a, mid, c }, 12, Vector3.forward, t => new Vector2(Mathf.Lerp(0.02f, 0.03f, Mathf.Sin(t * Mathf.PI)) * H, 0.003f * H), tp.Gold || tp.Mat == Items12.Cloth.Leather ? top : trim, true, true, 0.6f, null, 2);
                        Kit12.Sweep(b, s_R, 10);
                    }
                    break;
                case Items12.Neck.Hood:
                {
                    // the hood lies folded round the back of the neck
                    float y = nb + 0.01f * H;
                    Vector3 t = TorsoAt(y);
                    var pts = new[] { V(-nr * 1.7f, y, 0.004f * H), V(-nr * 1.9f, y + 0.02f * H, -t.y * 0.9f), V(0f, y + 0.035f * H, -t.y * 1.6f), V(nr * 1.9f, y + 0.02f * H, -t.y * 0.9f), V(nr * 1.7f, y, 0.004f * H) };
                    s_R.Clear();
                    Kit12.Path(s_R, pts, 24, Vector3.up, tt => { float k = Mathf.Sin(tt * Mathf.PI); return new Vector2((0.012f + 0.022f * k) * H, (0.012f + 0.026f * k) * H); }, top, true, true, 1f, null, 4);
                    Kit12.Sweep(b, s_R, 14);
                    if (key == "hoodie")
                        for (int s = -1; s <= 1; s += 2)
                        {
                            float x = s * nr * 0.8f;
                            Rod(b, new[] { OnFront(nb - 0.005f * H, x, g + 0.002f * H), OnFront(nb - 0.05f * H, x * 1.1f, g + 0.003f * H), OnFront(nb - 0.09f * H, x * 1.2f, g + 0.003f * H) }, 0.0035f * H, Mat12.Cloth(AvatarColors.Tint(pick, 0.6f)));
                        }
                    break;
                }
                case Items12.Neck.Sailor:
                {
                    // the square sailor collar on the back, its two ends meeting in a knot at the front
                    float y = nb - 0.035f * H;
                    Patch(b, OnBack(y, 0f, g + 0.002f * H), V(0, 0.25f, -1f), Vector3.up, p.ShoulderW * H * 0.7f, 0.04f * H, 0.003f * H, trim, 0.35f);
                    for (int s = -1; s <= 1; s += 2)
                        Rod(b, new[] { OnFront(nb + 0.004f * H, s * nr * 1.3f, g + 0.002f * H), OnFront(nb - 0.05f * H, s * 0.035f * H, g + 0.003f * H), OnFront(nb - 0.1f * H, s * 0.004f * H, g + 0.004f * H) }, 0.008f * H, trim);
                    Patch(b, OnFront(nb - 0.105f * H, 0f, g + 0.008f * H), V(0, 0, 1), Vector3.up, 0.016f * H, 0.014f * H, 0.006f * H, Mat12.Cloth(AvatarColors.Shade(trim.C, 0.25f)), 0.8f);
                    break;
                }
            }

            // the front: zips, buttons, placket, toggles
            float yTopF = tp.Neck == Items12.Neck.Stand ? nb + 0.04f * H : nb - 0.01f * H;
            switch (tp.Front)
            {
                case Items12.Front.Zip:
                {
                    var pts = new Vector3[6];
                    for (int i = 0; i < 6; i++) { float y = Mathf.Lerp(yHem + 0.004f * H, yTopF, i / 5f); pts[i] = y > nb ? V(0, y, TorsoAt(nb).z + nr * 1.55f) : OnFront(y, 0f, g + 0.0015f * H); }
                    Rod(b, pts, 0.003f * H, metal, 16);
                    Button(b, OnFront(nb - 0.03f * H, 0f, g + 0.004f * H), V(0, 0, 1), 0.005f * H, Mat12.Metal(Hex("#d8d8e0")));
                    break;
                }
                case Items12.Front.OffZip:
                    Rod(b, new[] { OnFront(yHem + 0.004f * H, 0.03f * H, g + 0.002f * H), OnFront(p.ChestY, 0.005f * H, g + 0.002f * H), OnFront(nb - 0.005f * H, -0.03f * H, g + 0.002f * H) }, 0.0035f * H, Mat12.Metal(Hex("#d9dbe8")), 12);
                    break;
                case Items12.Front.Buttons:
                {
                    int n = key == "cardigan" ? 4 : 5;
                    float yb = yHem + 0.03f * H, yt = tp.Neck == Items12.Neck.VNeck || tp.Neck == Items12.Neck.Lapel ? Mathf.Lerp(p.WaistY, nb, 0.4f) : nb - 0.02f * H;
                    Mat12 bm = tp.Gold ? Mat12.Metal(Hex("#ffc533")) : Mat12.Gloss(AvatarColors.Contrast(pick), 0.6f);
                    for (int i = 0; i < n; i++) { float y = Mathf.Lerp(yb, yt, i / (float)(n - 1)); Button(b, OnFront(y, 0f, g + 0.003f * H), FrontN(y, 0f), 0.0055f * H, bm); }
                    Rod(b, new[] { OnFront(yHem + 0.003f * H, 0f, g + 0.0005f * H), OnFront(yt, 0f, g + 0.0005f * H) }, 0.002f * H, trim);
                    break;
                }
                case Items12.Front.Placket:
                    Patch(b, OnFront(nb - 0.035f * H, 0f, g + 0.001f * H), V(0, 0, 1), Vector3.up, 0.008f * H, 0.035f * H, 0.002f * H, trim, 0.5f);
                    for (int i = 0; i < 2; i++) Button(b, OnFront(nb - 0.022f * H - i * 0.03f * H, 0f, g + 0.003f * H), V(0, 0, 1), 0.004f * H, Mat12.Gloss(Hex("#f2f0ea"), 0.6f));
                    break;
                case Items12.Front.Toggles:
                    for (int i = 0; i < 4; i++)
                    {
                        float y = Mathf.Lerp(p.WaistY - 0.02f * H, nb - 0.03f * H, i / 3f);
                        Patch(b, OnFront(y, 0f, g + 0.005f * H), FrontN(y, 0f), Vector3.right, 0.016f * H, 0.005f * H, 0.004f * H, Mat12.Gloss(AvatarColors.Contrast(pick), 0.6f), 0.7f);
                    }
                    break;
            }

            // pockets
            switch (tp.Pockets)
            {
                case Items12.Pock.Kangaroo:
                {
                    float y = Mathf.Lerp(yHem, p.WaistY, 0.15f) + 0.03f * H;
                    Patch(b, OnFront(y, 0f, g + 0.003f * H), FrontN(y, 0f), Vector3.up, p.WaistW * H * 0.72f, 0.035f * H, 0.004f * H, top.With(AvatarColors.Shade(top.C, 0.06f)), 0.5f);
                    break;
                }
                case Items12.Pock.Chest2:
                    for (int s = -1; s <= 1; s += 2)
                    {
                        float y = Mathf.Lerp(p.ChestY, nb, 0.15f), x = s * p.ChestW * H * 0.45f;
                        Patch(b, OnFront(y, x, g + 0.002f * H), FrontN(y, x), Vector3.up, 0.022f * H, 0.024f * H, 0.003f * H, top.With(AvatarColors.Shade(top.C, 0.05f)), 0.45f);
                        Patch(b, OnFront(y + 0.022f * H, x, g + 0.005f * H), FrontN(y, x), Vector3.up, 0.024f * H, 0.008f * H, 0.003f * H, trim, 0.6f);
                    }
                    break;
                case Items12.Pock.Hip2:
                    for (int s = -1; s <= 1; s += 2)
                    {
                        float y = Mathf.Lerp(p.WaistY, yHem, 0.6f) + 0.01f * H, x = s * p.WaistW * H * 0.58f;
                        Patch(b, OnFront(y, x, g + 0.002f * H), FrontN(y, x), Vector3.up, 0.024f * H, 0.022f * H, 0.003f * H, top.With(AvatarColors.Shade(top.C, 0.06f)), 0.45f);
                    }
                    break;
            }

            if (tp.Bib)
            {
                // overalls: the bib in the picked colour over a light shirt, straps over the shoulders, two buttons
                Mat12 bib = Mat12.Denim(pick, pattern);   // 12.1 r5: the look's pattern on the bib and straps (the shirt under it stays plain)
                float y = Mathf.Lerp(p.WaistY, p.ChestY, 0.55f);
                Patch(b, OnFront(y, 0f, g + 0.004f * H), FrontN(y, 0f), Vector3.up, p.ChestW * H * 0.62f, (p.ChestY - p.WaistY) * 0.62f, 0.004f * H, bib, 0.3f);
                for (int s = -1; s <= 1; s += 2)
                {
                    float x = s * p.ChestW * H * 0.5f;
                    Rod(b, new[] { OnFront(p.ChestY + 0.01f * H, x, g + 0.004f * H), OnFront(nb - 0.005f * H, x * 1.05f, g + 0.006f * H), V(x * 1.05f, nb + 0.01f * H, 0f), OnBack(nb - 0.01f * H, x * 1.05f, g + 0.006f * H), OnBack(p.WaistY, x * 0.4f, g + 0.006f * H) }, 0.007f * H, bib, 16);
                    Button(b, OnFront(p.ChestY + 0.012f * H, x, g + 0.008f * H), V(0, 0, 1), 0.006f * H, Mat12.Metal(Hex("#d9dbe8")));
                }
                Patch(b, OnFront(y, 0f, g + 0.008f * H), FrontN(y, 0f), Vector3.up, 0.025f * H, 0.02f * H, 0.003f * H, Mat12.Denim(AvatarColors.Shade(pick, 0.15f)), 0.4f);
            }
            if (tp.Gold)
                for (int s = -1; s <= 1; s += 2)
                    Patch(b, V(s * p.ShoulderW * H * 0.78f, p.NeckBase - 0.004f * H, 0f), Vector3.up, Vector3.forward, 0.026f * H, 0.022f * H, 0.005f * H, Mat12.Metal(Hex("#ffc533")), 0.6f);
            if (tp.Studs)
                for (int s = -1; s <= 1; s += 2)
                    for (int k = 0; k < 4; k++)
                        Button(b, V(s * p.ShoulderW * H * (0.55f + 0.12f * k), p.NeckBase - 0.012f * H - 0.004f * H * k, (k - 1.5f) * 0.008f * H), Vector3.up, 0.004f * H, Mat12.Metal(Hex("#eef0f6")));
            if (tp.Patch)
            {
                float y = Mathf.Lerp(p.ChestY, nb, 0.1f), x = p.ChestW * H * 0.45f;
                Gear12.Star(b, OnFront(y, x, g + 0.003f * H), FrontN(y, x), 0.024f * H, 0.004f * H, Mat12.Knitted(AvatarColors.Contrast(pick)));
            }
            if (tp.Motif > 0) XmasMotif(b, rig, tp.Motif, g);
            if (tp.Fur && !tp.Dress)
            {
                // 12X.2: the winter coat's fur collar (over the stand collar) and a fur edge down the front
                Mat12 fur = Mat12.Fur(Hex("#fbf8f2"), 0.25f);
                Vector3 tn = TorsoAt(nb);
                Kit12.Torus(b, s_Tmp, V(0, nb + 0.03f * H, tn.z), Vector3.up, Vector3.right, nr * 1.75f, nr * 1.7f, 0.017f * H, 0.02f * H, fur, 32, 8);
                for (int s = -1; s <= 1; s += 2)
                    Rod(b, new[] { OnFront(nb + 0.02f * H, s * nr * 1.7f, g + 0.01f * H), OnFront(nb - 0.08f * H, s * 0.012f * H, g + 0.012f * H), OnFront(yHem + 0.02f * H, s * 0.008f * H, g + 0.012f * H) }, 0.0075f * H, fur, 18);
            }
            if (tp.Dress)
            {
                // 12X.2: the velvet dress: a white fluffy band across the chest and a dark belt with a gold buckle at the waist
                Mat12 fur = Mat12.Fur(Hex("#fbf8f2"), 0.25f);
                TorsoRing(b, Mathf.Lerp(p.ChestY, nb, 0.28f), g + 0.002f * H, 0.012f * H, 0.016f * H, fur);
                TorsoRing(b, p.WaistY, g + 0.003f * H, 0.01f * H, 0.014f * H, Mat12.Gloss(AvatarColors.Shade(pick, 0.55f), 0.7f));
                Patch(b, OnFront(p.WaistY, 0f, g + 0.012f * H), V(0, 0, 1), Vector3.up, 0.02f * H, 0.016f * H, 0.004f * H, Mat12.Metal(Hex("#ffc533")), 0.6f);
            }
            if (b.Count > from)
                b.Skin(from, 0.025f * H, rig.Seg(rig.Spine, rig.PSpine, rig.PChest), rig.Seg(rig.Chest, rig.PChest, V(0, p.NeckBase, 0)), rig.Seg(rig.Hips, rig.PHips, rig.PSpine));

            if (tp.Cape)
            {
                // the poncho: a wide cape from the neck over the shoulders, a contrast trim along its edge, two-sided
                s_R.Clear();
                float y0 = nb + 0.01f * H, y1 = Mathf.Lerp(p.WaistY, p.HipY, 0.6f);
                Mat12 edge = top.With(AvatarColors.Contrast(pick));
                for (int i = 0; i <= 12; i++)
                {
                    float t = i / 12f, y = Mathf.Lerp(y0, y1, t);
                    Vector3 tt = TorsoAt(Mathf.Max(y, p.ChestY));
                    float wx = Mathf.Lerp(nr * 1.6f, p.ShoulderW * H * 1.5f, Mathf.Sqrt(t)), wz = Mathf.Lerp(nr * 1.5f, tt.y * 1.55f, Mathf.Sqrt(t));
                    s_R.Add(new Ring { C = new Vector3(0f, y, 0f), S = Vector3.right, U = Vector3.forward, Rs = wx, Ru = wz, E = 1f, T = t, M = i > 10 ? edge : top });
                }
                Ring last = s_R[s_R.Count - 1]; last.C += Vector3.up * 0.004f * H; last.Rs -= 0.004f * H; last.Ru -= 0.004f * H; last.In = true; last.T = 1.02f; s_R.Add(last);
                Ring inn = s_R[0]; inn.In = true; inn.Rs -= 0.004f * H; inn.Ru -= 0.004f * H; inn.T = 1.1f; s_R.Add(inn);
                int cf = Kit12.Sweep(b, s_R, 40, (ri, a, cs, sn) => 1f + 0.02f * Mathf.Sin(a * 6.2831853f * 9f) * Kit12.Smooth(0.3f, 1f, Mathf.Min(1f, s_R[ri].T)));
                b.Skin(cf, 0.03f * H, rig.Seg(rig.Chest, rig.PChest, V(0, nb, 0)), rig.Seg(rig.UA[0], rig.PUA[0], rig.PLA[0]), rig.Seg(rig.UA[1], rig.PUA[1], rig.PLA[1]), rig.Seg(rig.Spine, rig.PSpine, rig.PChest));
            }
            if (tp.Hem > 1.05f)
                // a coat skirt (the raincoat) round both legs, open at the hem, two-sided
                CoatSkirt(b, rig, Mathf.Lerp(p.WaistY, p.HipY, 0.6f), CoatHemY(p, tp), top, 0.012f * H, 0f, false);   // 12.1 r5: from over the hips (r4: from the seat, narrower than the legs there)
            if (tp.Tails)
            {
                // the stage coat's tails at the back, down to the knees
                for (int s = 0; s < 2; s++)
                {
                    float x = Sx(s) * p.HipW * H * 0.42f;
                    Vector3 a = OnBack(yHem + 0.02f * H, x, g + 0.002f * H), c = V(x * 1.1f, p.KneeY + 0.02f * H, a.z - 0.025f * H);
                    s_R.Clear();
                    Kit12.Path(s_R, new[] { a, Vector3.Lerp(a, c, 0.5f) + V(0, 0, -0.012f * H), c }, 12, Vector3.right, t => new Vector2(Mathf.Lerp(p.HipW * H * 0.45f, p.HipW * H * 0.3f, t), 0.004f * H), top, false, true, 0.55f, null, 3);
                    int tf = Kit12.Sweep(b, s_R, 14);
                    b.Skin(tf, 0.05f * H, rig.Seg(rig.Hips, rig.PHips, rig.PSpine), rig.Seg(rig.UL[s], rig.PUL[s], rig.PLL[s]));
                }
            }
        }

        static void BottomExtras(Build12 b, Rig rig, Items12.Bottom bt, Mat12 bot, Mat12 trim, Color c, Items12.Top tp)
        {
            Prop12 p = rig.Pr;
            float H = rig.H;
            // 12.1 r5: a skirt that ends above a long coat's hem is under the coat all the way: it is not drawn (it showed through the coat)
            bool underCoat = tp.Hem > 1.05f && Mathf.Lerp(p.HipY, rig.PLL[0].y, bt.SkirtLen) > CoatHemY(p, tp) - 0.01f * H;
            if (bt.Skirt != Items12.Skirt.None && !underCoat) Skirt(b, rig, bt, bot);
            int from = b.Count;
            float wy = PantsWaistY(p);
            bool covered = TopHemY(p, tp) < wy - 0.02f * H || tp.Hem > 1.05f;   // the top hangs over the waistband
            if (bt.Waistband && !covered)
            {
                TorsoRing(b, wy, 0.004f * H, 0.005f * H, 0.008f * H, trim);
                if (bt.Button) Button(b, OnFront(wy, 0f, 0.012f * H), V(0, 0, 1), 0.0055f * H, Mat12.Metal(Hex("#c9a560")));
                if (bt.Belt)
                {
                    TorsoRing(b, wy - 0.002f * H, 0.006f * H, 0.004f * H, 0.009f * H, bt.GoldStripe ? Mat12.Metal(Hex("#ffc533")) : Mat12.Leather(Hex("#3a2a20")));
                    Patch(b, OnFront(wy - 0.002f * H, 0f, 0.016f * H), V(0, 0, 1), Vector3.up, 0.012f * H, 0.01f * H, 0.003f * H, Mat12.Metal(Hex("#d9c27a")), 0.5f);
                }
                if (bt.Drawstring)
                    for (int s = -1; s <= 1; s += 2)
                        Rod(b, new[] { OnFront(wy, s * 0.008f * H, 0.012f * H), OnFront(wy - 0.03f * H, s * 0.012f * H, 0.013f * H) }, 0.0025f * H, Mat12.Cloth(AvatarColors.Tint(c, 0.6f)));
            }
            if (b.Count > from) b.Skin(from, 0.03f * H, rig.Seg(rig.Hips, rig.PHips, rig.PSpine), rig.Seg(rig.UL[0], rig.PUL[0], rig.PLL[0]), rig.Seg(rig.UL[1], rig.PUL[1], rig.PLL[1]));
            if (bt.CargoPockets)
                for (int s = 0; s < 2; s++)
                {
                    float y = Mathf.Lerp(p.HipY, rig.PLL[s].y, 0.45f);
                    Vector3 at = V(Sx(s) * (p.HipX * H + p.Thigh * H * 0.95f + 0.012f * H), y, 0.004f * H);
                    int pf = Patch(b, at, V(Sx(s), 0, 0), Vector3.up, 0.028f * H, 0.035f * H, 0.006f * H, trim, 0.45f);
                    Patch(b, at + V(Sx(s) * 0.004f * H, 0.03f * H, 0), V(Sx(s), 0, 0), Vector3.up, 0.03f * H, 0.009f * H, 0.004f * H, bot, 0.6f);
                    b.Skin(pf, 0.02f * H, rig.Seg(rig.UL[s], rig.PUL[s], rig.PLL[s]));
                }
        }

        static void Skirt(Build12 b, Rig rig, Items12.Bottom bt, Mat12 bot)
        {
            Prop12 p = rig.Pr;
            float H = rig.H;
            float top = PantsWaistY(p) + 0.006f * H;
            float hem = Mathf.Lerp(p.HipY, rig.PLL[0].y, bt.SkirtLen);
            switch (bt.Skirt)
            {
                case Items12.Skirt.ALine:
                    CoatSkirt(b, rig, top, hem, bot, 0.03f * H, 0.05f, false);
                    break;
                case Items12.Skirt.Pleated:
                    CoatSkirt(b, rig, top, hem, bot, 0.035f * H, 0.04f, true);
                    break;
                case Items12.Skirt.Tutu:
                    CoatSkirt(b, rig, top, hem, bot, 0.05f * H, 0.07f, false, 0.9f);
                    CoatSkirt(b, rig, top, Mathf.Lerp(top, hem, 0.75f), bot.With(AvatarColors.Tint(bot.C, 0.35f)), 0.07f * H, 0.07f, false, 0.9f);
                    break;
            }
        }

        /// <summary>
        /// A skirt (or a coat's skirt) that hangs like cloth: from <paramref name="yTop"/> round the hips down to <paramref name="yHem"/> around both legs, a little wider at
        /// the hem by <paramref name="flare"/>, soft folds that deepen toward the hem (sharp pleats when <paramref name="pleats"/>), open at the bottom with an inside
        /// layer so it never shows through. Skinned to the hips and both thighs, so it swings with her walk.
        /// </summary>
        static void CoatSkirt(Build12 b, Rig rig, float yTop, float yHem, Mat12 m, float flare, float folds, bool pleats, float puff = 0f)
        {
            Prop12 p = rig.Pr;
            float H = rig.H;
            float legOut = p.HipX * H + p.Thigh * H * 1.25f + 0.012f * H;   // round both legs with room for the stance and the walk
            // 12.1 r5 (CHAR12e): never narrower than the legs and what they wear, from the seat down (the thighs at 0.85 of the hip joints' spread, their radius,
            // 1.8 cm of clothes and room; r4's raincoat began at the seat narrower than the legs, so the shorts showed beside it)
            float envX = (p.HipX * 0.85f + p.Thigh) * H + 0.018f * H, envZ = p.Thigh * H * 1.12f + 0.014f * H;
            s_R.Clear();
            const int n = 14;
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n, y = Mathf.Lerp(yTop, yHem, t);
                Vector3 tr = TorsoAt(Mathf.Max(y, p.SeatY));
                float wx = Mathf.Max(tr.x + 0.006f * H, Mathf.Lerp(tr.x + 0.006f * H, legOut, Kit12.Smooth(0f, 0.35f, t)) + 0.01f * H * t), wz = Mathf.Max(tr.y + 0.006f * H, Mathf.Lerp(tr.y + 0.006f * H, p.Thigh * H * 1.45f, Kit12.Smooth(0f, 0.35f, t)) + 0.01f * H * t);
                wx += flare * Kit12.Smooth(0f, 1f, t) + puff * flare * Mathf.Sin(t * Mathf.PI) * 0.6f;
                wz += flare * 0.85f * Kit12.Smooth(0f, 1f, t) + puff * flare * Mathf.Sin(t * Mathf.PI) * 0.5f + 0.018f * H * Kit12.Smooth(0.2f, 1f, t);   // r4: room in front and behind for the step
                float env = Kit12.Smooth(p.HipY + 0.01f * H, p.SeatY, y);
                wx = Mathf.Max(wx, envX * env); wz = Mathf.Max(wz, envZ * env);
                // and round the tops of the thighs, front and back, room for a thigh swung 30-50 degrees (r5 probe: the upper thigh came through just under the hips)
                wz += 0.03f * H * Kit12.Smooth(p.HipY + 0.045f * H, p.HipY - 0.01f * H, y) * Kit12.Smooth(p.HipY - 0.2f * H, p.HipY - 0.08f * H, y);
                s_R.Add(new Ring { C = new Vector3(0f, y, tr.z - 0.004f * H), S = Vector3.right, U = Vector3.forward, Rs = wx, Ru = wz, E = 1f, T = t, M = m });
            }
            // turn up inside at the hem, and back up to the waist on the inside
            Ring h0 = s_R[n]; h0.C += Vector3.up * 0.004f * H; h0.Rs -= 0.003f * H; h0.Ru -= 0.003f * H; h0.In = true; h0.T = 1.01f; s_R.Add(h0);
            Ring h1 = s_R[n / 2]; h1.Rs -= 0.003f * H; h1.Ru -= 0.003f * H; h1.In = true; h1.T = 1.3f; s_R.Add(h1);
            Ring h2 = s_R[0]; h2.Rs -= 0.003f * H; h2.Ru -= 0.003f * H; h2.In = true; h2.T = 1.6f; s_R.Add(h2);
            float fd = folds;
            int from = Kit12.Sweep(b, s_R, 56, (ri, a, cs, sn) =>
            {
                float t = Mathf.Clamp01((yTop - s_R[ri].C.y) / Mathf.Max(1e-4f, yTop - yHem));   // by height, so the inside layer folds with the outside
                float depth = Kit12.Smooth(0.05f, 1f, t);
                float w;
                if (pleats) { float x = a * 24f; w = Mathf.Abs(x - Mathf.Floor(x) - 0.5f) * 2f - 0.5f; }   // sharp pleats
                else w = 0.6f * Mathf.Sin(a * 6.2831853f * 9f + 0.7f) + 0.4f * Mathf.Sin(a * 6.2831853f * 14f + 2.1f);   // soft, uneven folds
                float k = 1f + fd * depth * w;
                if (puff > 0f) k += 0.04f * Mathf.Sin(a * 6.2831853f * 26f) * depth;
                return k;
            });
            if (People38.Cloth) SkirtShade38(b, from, yTop, yHem, pleats);   // PEOPLE38
            // 12.1 r4 (CHAR12d): r3 skinned the cloth by distance to the hips and both thighs, so the front between the legs followed both thighs half way and a
            // knee stepping forward came through it. Now the waist follows the hips and, down the skirt, each side follows its own thigh (the left half the left
            // thigh, blended across the middle), so the cloth over a knee always moves with that knee; the hem is wider in front and behind for the step.
            // 12.1 r5 (CHAR12e, TESTER 12.1 P1-1): r4's halves still let a knee through the middle front mid-stride (each half followed its own thigh and the middle
            // blended both, so it stayed put while the forward knee went through). Now the middle front follows the helper bone Cloth12.F, which Char12Body
            // swings about the hip joint with whichever thigh is further forward, and the middle back follows Cloth12.B (the further back thigh): the cloth in
            // front of a knee keeps its rest room (thigh radius plus the hem's room, well over 1 cm) along the knee's whole path.
            float x0 = rig.PUL[0].x, x1 = rig.PUL[1].x, span = Mathf.Abs(x0 - x1) > 1e-4f ? x0 - x1 : 1f, xm = (x0 + x1) * 0.5f, hx = Mathf.Max(1e-4f, Mathf.Abs(x0 - x1) * 0.5f);
            float pivY = rig.PUL[0].y;
            for (int i = from; i < b.Count; i++)
            {
                Vector3 q = b.P[i];
                float t = Mathf.Clamp01((yTop - q.y) / Mathf.Max(1e-4f, yTop - yHem));
                float legs = 0.72f * Kit12.Smooth(0.12f, 0.85f, t);
                float side0 = Kit12.Smooth(-0.6f, 0.6f, (q.x - xm) / span);
                float fz = (q.z - (TorsoAt(Mathf.Max(q.y, p.SeatY)).z - 0.004f * H)) / (0.06f * H);
                float front = Kit12.Smooth(0f, 0.5f, fz), back = Kit12.Smooth(0f, -0.5f, fz);
                float cen = 1f - Kit12.Smooth(0.6f, 1.7f, Mathf.Abs(q.x - xm) / hx);   // r5c: the helpers reach out over the knees (r5b: the middle only)
                float lf = Kit12.Smooth(pivY + 0.01f * H, pivY - 0.07f * H, q.y);
                float wHelp = cen * (front + back) * lf, rem = 1f - cen * (front + back), wLegs = legs * rem;
                b.SetWeights(i, rig.Hips, Mathf.Max(0f, 1f - wHelp - wLegs), rig.UL[0], wLegs * side0, rig.UL[1], wLegs * (1f - side0), fz >= 0f ? rig.SkirtF : rig.SkirtB, wHelp);
            }
        }
    }
}
