using System.Collections.Generic;
using UnityEngine;
using WorldTour.World.Wardrobe;

namespace WorldTour.World.Characters12
{
    /// <summary>PEOPLE38: the new silhouette (torso, arms, hands, legs, shoes) and the cloth on it. Called from <see cref="Human12"/> by one line each.</summary>
    public static partial class Human12
    {
        // ---------------------------------------------------------------- the torso

        static readonly float[] s_TY10 = new float[10], s_TW10 = new float[10], s_TD10 = new float[10], s_TZ10 = new float[10];

        /// <summary>A sloping shoulder line (neck, trapezius, shoulder point), a clear waist and a fuller chest; ten keys instead of eight.</summary>
        static void TorsoKeys38(Prop12 p)
        {
            float H = p.H, nb = p.NeckBase, sy = p.ShoulderY;
            float[] y = { p.SeatY, p.HipY, p.WaistY, Mathf.Lerp(p.WaistY, p.ChestY, 0.55f), p.ChestY, sy - 0.004f * H, Mathf.Lerp(sy, nb, 0.45f), nb - 0.012f * H, nb - 0.002f * H, nb + 0.006f * H };
            float[] w = { p.HipW * 0.9f, p.HipW * 0.99f, p.WaistW * 1.04f, Mathf.Lerp(p.WaistW, p.ChestW, 0.65f) * 1.02f, p.ChestW * 1.01f, p.ShoulderW * 1.02f, p.ShoulderW * 0.84f, p.ShoulderW * 0.55f, p.ShoulderW * 0.4f, p.NeckR * 1.16f };
            float[] d = { p.HipD * 0.86f, p.HipD * 0.98f, p.WaistD, Mathf.Lerp(p.WaistD, p.ChestD, 0.6f) + p.Bust * 0.5f, p.ChestD + p.Bust, p.ChestD * 0.9f, p.ChestD * 0.8f, p.ChestD * 0.66f, p.ChestD * 0.52f, p.NeckR * 1.1f };
            float[] z = { -0.012f, -0.008f, 0f, 0.002f, 0.004f, 0f, -0.003f, -0.004f, -0.004f, p.HeadZ / H * 0.4f - 0.002f };
            for (int i = 0; i < 10; i++) { s_TY10[i] = y[i]; s_TW10[i] = w[i] * H; s_TD10[i] = d[i] * H; s_TZ10[i] = z[i] * H; }
            s_TY = s_TY10; s_TW = s_TW10; s_TD = s_TD10; s_TZ = s_TZ10;
        }

        /// <summary>The colour a little darker (a crease, a seam, the shadow under a hem). The swatch itself stays on every open surface.</summary>
        static Mat12 Dim38(Mat12 m, float t) { if (t > 0.004f) m.C = AvatarColors.Shade(m.C, t); return m; }

        /// <summary>A soft bump round 0 with half width 1.</summary>
        static float Bell38(float x) { x = Mathf.Abs(x); if (x >= 1f) return 0f; float k = 1f - x * x; return k * k; }

        /// <summary>Cloth folds: a few uneven slanted creases, -1..1.</summary>
        static float Fold38(float a, float v) { return 0.62f * Mathf.Sin(v + 3f * Mathf.Sin(a * 6.2831853f * 2f + 0.6f)) + 0.38f * Mathf.Sin(v * 1.9f + a * 6.2831853f * 5f + 2.1f); }

        static void Torso38(Build12 b, Rig rig, Items12.Top tp, Items12.Bottom bt, Mat12 top, Mat12 trim, Mat12 bot, Mat12 skin, Mat12 inner)
        {
            Prop12 p = rig.Pr;
            float H = rig.H;
            float y0 = p.SeatY - 0.004f * H, y1 = s_TY[s_TY.Length - 1];
            float yHem = TopHemY(p, tp), yBand = yHem + 0.022f * H;
            bool band = tp.Band, quilt = tp.Mat == Items12.Cloth.Quilted, cloth = People38.Cloth;
            s_Y.Clear();
            const int n = 34;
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
                if (y < yHem) { m = bot; grow = y < pw ? 0.004f * H : 0.002f * H; if (cloth) m = Dim38(m, 0.22f * Kit12.Smooth(yHem - 0.02f * H, yHem, y)); }   // the hem's shadow
                else if (band && y < yBand) { m = trim; grow = 0.0095f * H; }
                else
                {
                    m = top; grow = (quilt ? 0.01f : 0.006f) * H;
                    if (cloth)
                    {
                        grow += 0.0035f * H * Bell38((y - yHem - (band ? 0.04f : 0.01f) * H) / (0.035f * H));   // the cloth gathers over the hem
                        if (!band) m = Dim38(m, 0.14f * (1f - Kit12.Smooth(yHem + 0.004f * H, yHem + 0.012f * H, y)));
                    }
                }
                float tt = (y - y0) / (y1 - y0);
                s_R.Add(new Ring { C = new Vector3(0f, y, t.z), S = Vector3.right, U = Vector3.forward, Rs = t.x + grow, Ru = t.y + grow, E = TorsoE, T = tt, M = m });
            }
            Kit12.Cap(s_R, 0, true, 3);
            Kit12.Cap(s_R, s_R.Count - 1, false, 2);
            bool sleeveless = tp.Sleeve == AvatarParts.Sleeve.None;
            float shW = p.ShoulderW * H, chestY = p.ChestY, nb = p.NeckBase;
            float puffs = tp.Puffs ? 0.012f * H : 0f, waist = p.WaistY, sy = p.ShoulderY;
            bool loose = cloth && !quilt && tp.Mat != Items12.Cloth.Sequin;
            int from = Kit12.Sweep(b, s_R, 52, (ri, a, cs, sn) =>
            {
                float y = s_R[ri].C.y, rs = Mathf.Max(0.05f, s_R[ri].Rs);
                if (y <= yHem + 0.02f * H || y >= nb - 0.02f * H) return 1f;
                float k = 1f;
                if (puffs > 0f) k += puffs * Mathf.Pow(Mathf.Abs(Mathf.Sin((y - yHem) / H * 38f)), 0.6f) / rs;
                // creases at the waist and across from under the arms
                if (loose) k += 0.0028f * H * Fold38(a, y / H * 150f) * (Bell38((y - waist + 0.01f * H) / (0.07f * H)) + 0.6f * Mathf.Abs(cs) * Bell38((y - chestY) / (0.05f * H))) / rs;
                return k;
            }, (int r, float a, Vector3 q, ref Mat12 m) =>
            {
                if (q.y < yHem) return;
                bool isSkin = false;
                // sleeveless tops: the shoulders and armholes show skin
                // the armhole follows the grid's own columns, so its edge is a clean curve, not a saw-tooth
                if (sleeveless && q.y > chestY - 0.01f * H && (p.Adult ? Mathf.Abs(Mathf.Cos(a * 6.2831853f)) > (tp.Neck == Items12.Neck.Scoop ? 0.72f : 0.86f) + 0.12f * (1f - Kit12.Smooth(chestY, chestY + 0.06f * H, q.y))
                                                                  : Mathf.Abs(q.x) > shW * (tp.Neck == Items12.Neck.Scoop ? 0.5f : 0.62f))) { m = skin; isSkin = true; }
                if (q.z > 0f)
                {
                    float ax = Mathf.Abs(q.x);
                    if (tp.Neck == Items12.Neck.Scoop && q.y > nb - 0.07f * H * (1f - Mathf.Pow(ax / (shW * 0.48f), 2f))) { m = skin; isSkin = true; }
                    if (tp.Neck == Items12.Neck.Sailor && q.y > nb - 0.035f * H - Mathf.Max(0f, 0.12f * H - ax * 2f)) m = inner;
                }
                if (!cloth || isSkin) return;
                // side seams, the armpit's shade and the creases' valleys
                float side = Mathf.Abs(Mathf.Sin(a * 6.2831853f)), dim = 0.11f * (1f - Kit12.Smooth(0.03f, 0.1f, side)) * (q.y < sy - 0.02f * H ? 1f : 0f);
                dim = Mathf.Max(dim, 0.2f * Kit12.Smooth(0.25f, 0f, side) * Bell38((q.y - sy + 0.035f * H) / (0.035f * H)));
                if (loose) dim = Mathf.Max(dim, -0.09f * Fold38(a, q.y / H * 150f) * Bell38((q.y - waist + 0.01f * H) / (0.07f * H)));
                m = Dim38(m, dim);
            });
            b.Skin(from, 0.025f * H, rig.Seg(rig.Hips, rig.PHips + V(0, -0.06f * H, 0), rig.PSpine), rig.Seg(rig.Spine, rig.PSpine, rig.PChest), rig.Seg(rig.Chest, rig.PChest, V(0, p.NeckBase, 0)));
        }

        // ---------------------------------------------------------------- arms

        static void Arm38(Build12 b, Rig rig, int s, Items12.Top tp, Mat12 skin, Mat12 top, Mat12 trim)
        {
            Prop12 p = rig.Pr;
            float H = rig.H, sx = Sx(s);
            // the arm comes out of the torso's slope: narrow where it starts inside the chest, full at the shoulder point, so the top line runs on without a ball
            Vector3 sh0 = V(sx * p.ShX * H * 0.55f, p.ShoulderY - p.UpperArmR * H * 0.95f, -0.002f * H), sh1 = V(sx * p.ShX * H * 0.92f, p.ShoulderY - p.UpperArmR * H * 0.7f, 0f);
            float lenU = (rig.PLA[s] - sh1).magnitude, lenF = (rig.PWR[s] - rig.PLA[s]).magnitude, lenA = (sh1 - sh0).magnitude;
            float total = lenA + lenU + lenF;
            float tSh = lenA / total, tEl = (lenA + lenU) / total;
            AvatarParts.Sleeve sleeve = tp.Sleeve;
            float tEnd = sleeve == AvatarParts.Sleeve.Long ? 0.975f : (sleeve == AvatarParts.Sleeve.Short ? Mathf.Lerp(tSh, tEl, 0.5f) : 0f);
            bool cuff = sleeve == AvatarParts.Sleeve.Long && tp.Cuffs, cloth = People38.Cloth;
            // the path is measured by its points (a third each), the lengths are not: a grown-up's short sleeve ended at the shoulder and read as a cap. It now
            // comes half way down the upper arm (her own, a child's, stays as it is)
            if (p.Adult && sleeve == AvatarParts.Sleeve.Short) tEnd = 0.49f;
            const float tCuff = 0.915f;
            float ra = p.UpperArmR * H * 1.13f, rf = p.ForeArmR * H * 1.12f, rw = p.WristR * H * 1.04f;
            var splits = new List<float>(8);
            if (tEnd > 0f) splits.Add(tEnd);
            if (cuff) splits.Add(tCuff);
            if (tp.SleeveStripes) { splits.Add(tSh + 0.1f); splits.Add(tSh + 0.13f); splits.Add(tSh + 0.16f); splits.Add(tSh + 0.19f); }
            s_R.Clear();
            Kit12.Path(s_R, new[] { sh0, sh1, rig.PLA[s], rig.PWR[s] }, 28, Vector3.forward,
                t =>
                {
                    float r = Kit12.Key(new[] { 0f, tSh, tSh + 0.11f, tEl - 0.06f, tEl, tEl + 0.1f, 1f },
                                        new[] { ra * 0.5f, ra * 0.86f, ra * 1.02f, rf * 1.02f, rf * 0.98f, rf * 1.17f, rw * 0.98f }, t);
                    return new Vector2(r, r * 0.93f);
                },
                skin, true, true, 1f, splits.ToArray(), 3);
            Mat12 stripe = Mat12.Knitted(AvatarColors.Contrast(top.C));
            if (tp.Fur && cuff) trim = Mat12.Fur(Hex("#fbf8f2"), 0.25f);
            bool quilt = tp.Mat == Items12.Cloth.Quilted;
            for (int i = 0; i < s_R.Count; i++)
            {
                Ring g = s_R[i];
                if (g.T < tEnd)
                {
                    float grow;
                    if (sleeve == AvatarParts.Sleeve.Short) grow = (0.0042f + 0.0028f * Kit12.Smooth(tSh, tEnd, g.T)) * H;   // the sleeve stands off the arm at its hem
                    else
                    {
                        grow = (quilt ? 0.01f : 0.0068f) * H;
                        // a sleeve hangs looser than the arm: a little room round the elbow and above the cuff, where it blouses
                        if (cloth) grow += 0.0022f * H * Bell38((g.T - tEl) / 0.16f) + (cuff ? 0.005f * H * Bell38((g.T - tCuff + 0.035f) / 0.07f) : 0.003f * H * Kit12.Smooth(tEl, tEnd, g.T));
                    }
                    g.M = cuff && g.T > tCuff ? trim : top;
                    if (cuff && g.T > tCuff) grow = 0.0042f * H;
                    else if (cloth)
                    {
                        if (g.T > tEnd - 0.03f) g.M = Dim38(g.M, 0.12f);   // the hem
                        if (cuff && g.T > tCuff - 0.02f) g.M = Dim38(top, 0.2f);
                    }
                    if (tp.SleeveStripes && ((g.T > tSh + 0.1f && g.T < tSh + 0.13f) || (g.T > tSh + 0.16f && g.T < tSh + 0.19f))) g.M = stripe;
                    g.Rs += grow; g.Ru += grow;
                }
                s_R[i] = g;
            }
            float puffs = tp.Puffs ? 0.008f * H : 0f;
            bool folds = cloth && !quilt && sleeve == AvatarParts.Sleeve.Long;
            int from = Kit12.Sweep(b, s_R, 18, (ri, a, cs, sn) =>
            {
                float t = s_R[ri].T, r = Mathf.Max(0.02f, s_R[ri].Rs);
                float k = 1f;
                if (puffs > 0f && t < tEnd && t > 0.12f) k += puffs * Mathf.Abs(Mathf.Sin(t * 30f)) / r;
                if (folds && t < tCuff) k += 0.0024f * H * Fold38(a, t * 75f) * (Bell38((t - tEl) / 0.13f) + 0.7f * Bell38((t - tCuff + 0.05f) / 0.08f)) / r;
                return k;
            }, folds ? (int r, float a, Vector3 q, ref Mat12 m) =>
            {
                float t = s_R[r].T;
                if (t < tCuff - 0.02f && t < tEnd) m = Dim38(m, -0.11f * Fold38(a, t * 75f) * (Bell38((t - tEl) / 0.13f) + 0.7f * Bell38((t - tCuff + 0.05f) / 0.08f)));
            } : (Kit12.PaintFn)null);
            b.Skin(from, 0.022f * H, rig.Seg(rig.Chest, rig.PChest, V(0, p.NeckBase, 0)), rig.Seg(rig.UA[s], rig.PUA[s], rig.PLA[s]), rig.Seg(rig.LA[s], rig.PLA[s], rig.PWR[s]), rig.Seg(rig.WR[s], rig.PWR[s], rig.PHD[s]));
            // the arm's root stays with the chest: inward of the shoulder joint it would swing UP as the arm comes down and stand off the shoulder like a cap
            float reach = p.UpperArmR * H;
            for (int i = from; p.Adult && i < b.Count; i++)   // grown-ups only: her own shoulders and tee stay as accepted
            {
                float out38 = sx * (b.P[i].x - rig.PUA[s].x);
                if (out38 > 0.9f * reach) continue;
                float w = Kit12.Smooth(-0.7f * reach, 0.9f * reach, out38);
                b.SetWeights(i, rig.Chest, 1f - w, rig.UA[s], w, rig.Chest, 0f);
            }
        }

        // ---------------------------------------------------------------- hands

        /// <summary>A hand with a flat palm, four separate fingers a little curled and spread, and a thumb that stands off it (the old fingers overlapped into a mitt).</summary>
        static void Hand38(Build12 b, Rig rig, int s, Mat12 skin)
        {
            Prop12 p = rig.Pr;
            float L = p.Hand * rig.H;
            Vector3 w = rig.PWR[s];
            Vector3 dir = V(Sx(s), 0, 0), fwd = Vector3.forward, down = Vector3.down;
            int from = b.Count;
            s_R.Clear();
            Vector3 p0 = w - dir * 0.03f * L, p1 = w + dir * 0.52f * L;
            Kit12.Path(s_R, new[] { p0, Vector3.Lerp(p0, p1, 0.5f), p1 }, 7, fwd,
                t => new Vector2(Kit12.Key(new[] { 0f, 0.35f, 0.85f, 1f }, new[] { 0.145f * L, 0.19f * L, 0.215f * L, 0.19f * L }, t), Kit12.Key(new[] { 0f, 0.4f, 1f }, new[] { 0.115f * L, 0.098f * L, 0.066f * L }, t)), skin, true, true, 0.75f, null, 3);
            Kit12.Sweep(b, s_R, 14);
            float[] zs = { -0.156f, -0.052f, 0.054f, 0.158f };
            float[] len = { 0.34f, 0.45f, 0.49f, 0.43f };
            for (int f = 0; f < 4; f++)
            {
                Vector3 bs = p1 + fwd * zs[f] * L - dir * 0.05f * L;
                float l = len[f] * L;
                Vector3 spread = fwd * zs[f] * 0.16f * l / 0.16f * 0.35f;
                s_R.Clear();
                Kit12.Path(s_R, new[] { bs, bs + dir * l * 0.58f + spread * 0.6f + down * 0.035f * L, bs + dir * l * 0.98f + spread + down * 0.13f * L }, 6, fwd,
                    t => { float r = Kit12.Key(new[] { 0f, 0.5f, 1f }, new[] { 0.052f, 0.046f, 0.036f }, t) * L; return new Vector2(r, r * 0.94f); }, skin, true, true, 1f, null, 2);
                Kit12.Sweep(b, s_R, 9);
            }
            Vector3 tb = Vector3.Lerp(p0, p1, 0.3f) + fwd * 0.14f * L + down * 0.02f * L;
            s_R.Clear();
            Kit12.Path(s_R, new[] { tb, tb + dir * 0.14f * L + fwd * 0.14f * L + down * 0.035f * L, tb + dir * 0.31f * L + fwd * 0.18f * L + down * 0.09f * L }, 6, Vector3.up,
                t => { float r = Kit12.Key(new[] { 0f, 0.45f, 1f }, new[] { 0.085f, 0.06f, 0.042f }, t) * L; return new Vector2(r, r); }, skin, true, true, 1f, null, 2);
            Kit12.Sweep(b, s_R, 9);
            b.Skin(from, 0.05f * L, rig.Seg(rig.WR[s], rig.PWR[s] - dir * 0.1f * L, rig.PWR[s]), rig.Seg(rig.HD[s], rig.PHD[s] - dir * 0.1f * L, rig.PHD[s] + dir * 0.8f * L));
        }

        // ---------------------------------------------------------------- legs: what is worn hangs like cloth

        /// <summary>After the leg is dressed: trousers hang straight below the knee and break over the shoe, shorts stand off the thigh at the hem, creases behind the knee.</summary>
        static void LegRings38(Rig rig, Items12.Bottom bt, float tEnd, float tShaft, float tKnee)
        {
            if (!People38.Body && !People38.Cloth) return;
            Prop12 p = rig.Pr;
            float H = rig.H;
            bool full = bt.Length == Items12.Leg.Full, tight = bt.Fit == Items12.Fit.Tight;
            float kneeW = p.KneeR * H + 0.0085f * H, hemW = p.KneeR * H + 0.0045f * H;
            for (int i = 0; i < s_R.Count; i++)
            {
                Ring g = s_R[i];
                if (People38.Body) { g.Rs *= 1.07f; g.Ru *= 1.07f; s_R[i] = g; }   // less of a stick
                if (g.T >= tEnd || g.T > tShaft) continue;
                if (People38.Body && !tight)
                {
                    if (full && bt.Fit != Items12.Fit.Jogger && g.T > tKnee - 0.05f)
                    {
                        float want = Mathf.Lerp(kneeW, hemW, Mathf.Clamp01((g.T - tKnee) / Mathf.Max(0.05f, tEnd - tKnee)));
                        float k = Kit12.Smooth(tKnee - 0.05f, tKnee + 0.12f, g.T);
                        g.Rs = Mathf.Max(g.Rs, Mathf.Lerp(g.Rs, want, k)); g.Ru = Mathf.Max(g.Ru, Mathf.Lerp(g.Ru, want, k));
                    }
                    if (bt.Length == Items12.Leg.Shorts) { float k = 0.0035f * H * Kit12.Smooth(tEnd - 0.14f, tEnd - 0.03f, g.T); g.Rs += k; g.Ru += k; }
                }
                if (People38.Cloth)
                {
                    float w = 0f;
                    if (full && !tight) w += 0.0026f * H * Mathf.Sin((g.T - tEnd) * 150f) * Bell38((g.T - tEnd + 0.07f) / 0.09f);   // the break over the shoe
                    w += 0.0014f * H * Mathf.Sin((g.T - tKnee) * 130f) * Bell38((g.T - tKnee) / 0.09f) * (bt.Length == Items12.Leg.Shorts ? 0f : 1f);
                    g.Rs += w; g.Ru += w;
                    float dim = Mathf.Max(0f, -w / H) * 55f;
                    if (g.T > tEnd - 0.022f) dim = 0.13f;   // the hem's stitched edge
                    g.M = Dim38(g.M, dim);
                }
                s_R[i] = g;
            }
        }

        /// <summary>The inner and outer seams of trousers, as a fine darker line.</summary>
        static void LegSeam38(Build12 b, int from, float tEnd, int around)
        {
            if (!People38.Cloth) return;
            int cols = around + 1;
            for (int r = 0; r < s_R.Count; r++)
            {
                if (s_R[r].T >= tEnd - 0.03f) continue;
                for (int j = 0; j < cols; j += around / 2)
                {
                    int i = from + r * cols + j;
                    Color c = b.C[i];
                    b.SetColor(i, AvatarColors.Shade(c, 0.14f));
                }
            }
        }

        // ---------------------------------------------------------------- shoes

        /// <summary>A shoe with a real sole (a flat slab wider than the upper), a rounded toe, a padded collar at the ankle and laces that lie on it. Same length as before.</summary>
        static void Shoe38(Build12 b, Rig rig, int s, Items12.Shoe sh, Color shoeC, Color skin)
        {
            Prop12 p = rig.Pr;
            float H = rig.H;
            Vector3 f = rig.PFT[s], toe = rig.PTO[s];
            float x = f.x, L = p.Foot * H;
            bool clog = sh.Kind == Items12.ShoeKind.Clog, plat = sh.Kind == Items12.ShoeKind.Platform, flat = sh.Kind == Items12.ShoeKind.Flat, sandal = sh.Kind == Items12.ShoeKind.Sandal;
            bool sneak = sh.Kind == Items12.ShoeKind.Sneaker || sh.Kind == Items12.ShoeKind.HighTop;
            float hz = f.z - (clog ? ClogHeel + 0.045f : 0.16f) * L, tz = toe.z + (clog ? ClogToe + 0.05f : 0.12f) * L;   // BUILD38: the new clog ends square; keeps her accepted clog length
            float wd = 0.2f * L * (clog ? 1.32f : 1.08f);
            Mat12 upper;
            switch (sh.Kind)
            {
                case Items12.ShoeKind.Sneaker: case Items12.ShoeKind.HighTop: upper = Mat12.Cloth(shoeC); break;
                case Items12.ShoeKind.RainBoot: upper = Mat12.Shiny(shoeC); break;
                case Items12.ShoeKind.Clog: upper = sh.Glitter ? Mat12.Glitter(shoeC) : Mat12.Shiny(shoeC); break;
                case Items12.ShoeKind.Sandal: upper = Mat12.Skin(skin); break;
                default: upper = sh.Glitter ? Mat12.Glitter(shoeC) : Mat12.Leather(shoeC); break;
            }
            Color soleC = sh.WhiteSole ? Hex("#f4f1ea") : (clog ? AvatarColors.Tint(shoeC, 0.35f) : AvatarColors.Shade(shoeC, 0.55f));
            if (sh.Kind == Items12.ShoeKind.GlitterBoot) soleC = Hex("#ffc533");
            Mat12 mSole = sh.Kind == Items12.ShoeKind.GlitterBoot ? Mat12.Metal(soleC) : Mat12.Rubber(soleC), mSkin = Mat12.Skin(skin), mStrap = Mat12.Leather(shoeC);
            Mat12 mStripe = Mat12.Cloth(AvatarColors.Contrast(shoeC));
            float sole = (plat ? 0.13f : (clog ? 0.11f : (flat || sandal ? 0.055f : 0.095f))) * L;
            float hTop = (clog ? 0.26f : (flat || sandal ? 0.17f : 0.24f)) * L;
            int from = b.Count;

            // the sole: a slab following the foot's outline, its sides upright, a darker tread line under it
            s_R.Clear();
            float cz = (hz + tz) * 0.5f, half = (tz - hz) * 0.5f;
            for (int i = 0; i < 6; i++)
            {
                float y = i == 0 ? 0.002f * H : (i == 1 ? 0.002f * H : (i == 2 ? sole * 0.34f : (i == 3 ? sole * 0.5f : (i == 4 ? sole * 0.92f : sole))));
                float k = i == 0 ? 0f : (i == 1 ? 0.93f : (i == 5 ? 0.95f : 1.04f));
                Mat12 m = i < 3 ? Dim38(mSole, 0.3f) : (plat && i == 3 ? mStripe : mSole);
                s_R.Add(new Ring { C = V(x, y, cz), S = Vector3.right, U = Vector3.forward, Rs = wd * 1.04f * k, Ru = half * k, E = 0.78f, T = i / 5f, M = m });
            }
            s_R.Add(new Ring { C = V(x, sole + 0.001f * H, cz), S = Vector3.right, U = Vector3.forward, Rs = 0f, Ru = 0f, E = 1f, T = 1f, M = mSole });
            Kit12.Sweep(b, s_R, 22, (ri, a, cs, sn) => 1f - 0.12f * Bell38((sn + 0.1f) / 0.55f) * Mathf.Abs(cs));   // waisted under the arch

            // the upper: high over the instep, round at the toe
            s_R.Clear();
            Kit12.Path(s_R, new[] { V(x, sole, hz + 0.02f * L), V(x, sole, Mathf.Lerp(hz, tz, 0.5f)), V(x, sole, tz - 0.015f * L) }, 13, Vector3.right,
                t => new Vector2(Kit12.Key(new[] { 0f, 0.14f, 0.45f, 0.72f, 0.9f, 1f }, new[] { wd * 0.6f, wd * 0.9f, wd * 0.96f, wd * 1.02f, wd * 0.9f, wd * 0.55f }, t),
                                 Kit12.Key(new[] { 0f, 0.14f, 0.4f, 0.66f, 0.88f, 1f }, new[] { hTop * 0.8f, hTop * 1.05f, hTop * 1.0f, hTop * 0.66f, hTop * 0.56f, hTop * 0.34f }, t)),
                upper, true, true, 0.9f, null, 3);   // (the path's second axis points down here: sn > 0 is the underside)
            float toeZ = toe.z + 0.07f * L, heelZ = f.z + 0.04f * L;
            Kit12.Sweep(b, s_R, 18, (ri, a, cs, sn) => sn > 0f ? 0.3f + 0.7f * (1f - sn * sn) : 1f, (int r, float a, Vector3 q, ref Mat12 m) =>
            {
                if (sneak && q.z > toeZ && q.y < sole + 0.1f * L) m = mSole;                                   // rubber toe cap
                else if (sneak && q.z < f.z - 0.02f * L && q.y > sole + 0.04f * L && q.y < sole + 0.13f * L) m = mStripe;   // a heel patch
                else if (flat && q.y > sole + hTop * 0.5f && q.z > f.z - 0.02f * L && q.z < toe.z - 0.02f * L) m = mSkin;
                else if (sandal && q.y > sole + 0.02f * L) m = (Mathf.Abs(q.z - (f.z + 0.05f * L)) < 0.05f * L || Mathf.Abs(q.z - toe.z) < 0.045f * L) ? mStrap : mSkin;
                else if (clog && q.z < heelZ && q.y > sole + 0.015f * L) m = mSkin;                              // the open heel
                else if (q.y < sole + 0.025f * L) m = Dim38(m, 0.25f);                                           // the welt
            });
            // nothing below the floor
            for (int i = from; i < b.Count; i++) if (b.P[i].y < 0.002f * H) { Vector3 q = b.P[i]; q.y = 0.002f * H; b.P[i] = q; }
            int extra = b.Count;
            if (!clog && !sandal && !flat && sh.Shaft <= 0.2f)
                Kit12.Torus(b, s_Tmp, V(x, sole + hTop * 1.14f, f.z + 0.01f * L), V(0f, 1f, 0.28f), Vector3.right, p.AnkleR * H * 1.2f, p.AnkleR * H * 1.32f, 0.032f * L, 0.036f * L,
                    sneak ? Mat12.Cloth(AvatarColors.Tint(shoeC, 0.3f)) : mStrap, 16, 5);
            if (sh.Laces)
                for (int k = 0; k < 3; k++)
                {
                    float zz = Mathf.Lerp(f.z + 0.17f * L, f.z + 0.34f * L, k / 2f);
                    float yy = sole + Top38(hTop, (zz - hz) / (tz - hz)) - 0.004f * L;
                    s_R.Clear();
                    Kit12.Path(s_R, new[] { V(x - wd * 0.5f, yy - 0.05f * L, zz), V(x, yy + 0.022f * L, zz + 0.008f * L), V(x + wd * 0.5f, yy - 0.05f * L, zz) }, 5, Vector3.forward, t => new Vector2(0.018f * L, 0.013f * L), Mat12.Cloth(Hex("#fbfbf8")), true, true, 1f, null, 1);
                    Kit12.Sweep(b, s_R, 5);
                }
            if (sh.Bow)
            {
                s_R.Clear();
                Kit12.Ellipsoid(s_R, V(x, sole + hTop * 0.8f, toe.z - 0.03f * L), Vector3.right, Vector3.forward, 0.13f * L, 0.055f * L, 0.045f * L, Mat12.Cloth(AvatarColors.Tint(shoeC, 0.4f)), 8);
                Kit12.Sweep(b, s_R, 10);
            }
            if (clog)
            {
                for (int k = 0; k < 6; k++)
                {
                    float zz = Mathf.Lerp(tz - 0.42f * L, tz - 0.16f * L, (k % 3) / 2f), xx = x + (k < 3 ? -0.075f : 0.075f) * L;
                    float yTop = sole + Top38(hTop, (zz - hz) / (tz - hz)) * 0.95f;
                    s_R.Clear();
                    Kit12.Ellipsoid(s_R, V(xx, yTop, zz), Vector3.up, Vector3.right, 0.01f * L, 0.026f * L, 0.026f * L, Mat12.Rubber(AvatarColors.Shade(shoeC, 0.35f)), 5);
                    Kit12.Sweep(b, s_R, 8);
                }
                float W = wd * 1.04f, yS = sole + hTop * 0.55f, zA = f.z + 0.02f * L, zBack = hz - 0.12f * L;
                Mat12 strapM = Mat12.Shiny(AvatarColors.Shade(shoeC, 0.12f));
                s_R.Clear();
                Kit12.Path(s_R, new[] { V(x - W, yS, zA), V(x - W * 0.9f, yS + 0.02f * L, Mathf.Lerp(zA, zBack, 0.6f)), V(x, yS + 0.04f * L, zBack), V(x + W * 0.9f, yS + 0.02f * L, Mathf.Lerp(zA, zBack, 0.6f)), V(x + W, yS, zA) },
                    16, Vector3.up, t => new Vector2(0.032f * L, 0.011f * L), strapM, true, true, 1f, null, 2);
                Kit12.Sweep(b, s_R, 7);
                for (int sd = -1; sd <= 1; sd += 2)
                    Button(b, V(x + sd * (W + 0.012f * L), yS, zA), V(sd, 0, 0), 0.032f * L, Mat12.Metal(AvatarColors.Tint(shoeC, 0.55f)));
            }
            if (sh.Kind == Items12.ShoeKind.HighTop)
                Kit12.Torus(b, s_Tmp, V(x, sole + hTop + 0.08f * L, f.z), Vector3.up, Vector3.right, p.AnkleR * H * 1.5f, p.AnkleR * H * 1.5f, 0.032f * L, 0.032f * L, Mat12.Rubber(Hex("#f4f1ea")), 18, 6);
            b.Skin(from, 0.012f * H, rig.Seg(rig.LL[s], rig.PFT[s] + V(0, 0.04f * H, 0), rig.PFT[s] + V(0, 0.08f * H, 0)), rig.Seg(rig.FT[s], rig.PFT[s], rig.PTO[s]), rig.Seg(rig.TO[s], rig.PTO[s], rig.PTO[s] + V(0, 0, 0.3f * L)));
            if (b.Count > extra) b.Skin(extra, 0.012f * H, rig.Seg(rig.FT[s], rig.PFT[s], rig.PTO[s]), rig.Seg(rig.TO[s], rig.PTO[s], rig.PTO[s] + V(0, 0, 0.3f * L)));
        }

        /// <summary>The height of the upper over the sole, heel (0) to toe (1): what the laces and the clog's holes lie on.</summary>
        static float Top38(float hTop, float t) { return Kit12.Key(new[] { 0f, 0.14f, 0.4f, 0.66f, 0.88f, 1f }, new[] { hTop * 0.8f, hTop * 1.05f, hTop * 1.0f, hTop * 0.66f, hTop * 0.56f, hTop * 0.34f }, t); }

        /// <summary>The soft shadow under the chin on the neck (not the face: the face keeps her skin tone).</summary>
        static void NeckShade38(Build12 b, Rig rig, int from)
        {
            if (!People38.Cloth) return;
            Prop12 p = rig.Pr;
            float H = rig.H;
            for (int i = from; i < b.Count; i++)
            {
                float k = Kit12.Smooth(p.Chin - 0.03f * H, p.Chin + 0.005f * H, b.P[i].y);
                if (k > 0f) { Color c = b.C[i]; b.SetColor(i, Color.Lerp(c, AvatarColors.Shade(c, 0.16f), k)); }
            }
        }
    }
}

namespace WorldTour.World.Characters12
{
    public static partial class Human12
    {
        /// <summary>The folds of a skirt read by their shading too, and the hem has a stitched band.</summary>
        static void SkirtShade38(Build12 b, int from, float yTop, float yHem, bool pleats)
        {
            const int cols = 57;
            for (int i = from; i < b.Count; i++)
            {
                float a = ((i - from) % cols) / 56f;
                float t = Mathf.Clamp01((yTop - b.P[i].y) / Mathf.Max(1e-4f, yTop - yHem));
                float w;
                if (pleats) { float x = a * 24f; w = Mathf.Abs(x - Mathf.Floor(x) - 0.5f) * 2f - 0.5f; }
                else w = 0.6f * Mathf.Sin(a * 6.2831853f * 9f + 0.7f) + 0.4f * Mathf.Sin(a * 6.2831853f * 14f + 2.1f);
                float dim = 0.12f * Mathf.Max(0f, -w) * Kit12.Smooth(0.05f, 0.6f, t);
                if (t > 0.9f) dim = Mathf.Max(dim, 0.1f);
                if (dim > 0.005f) { Color c = b.C[i]; b.SetColor(i, AvatarColors.Shade(c, dim)); }
            }
        }
    }
}
