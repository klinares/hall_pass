using System.Collections.Generic;
using UnityEngine;

namespace WorldTour.World.Characters12
{
    /// <summary>
    /// Phase 12.0: Riff in the new look, a black shepherd made of smooth sweeps skinned to the Quaternius dog armature that DogFollower already drives (Bone pelvis,
    /// Bone.001 back, Bone.002 neck, Bone.003 head, Bone.004-007 tail, Bone.008-019 legs). Root space of the Riff prefab, metres, nose toward -z, centre line x 0.074.
    /// Fur runs from the head to the tail and down the legs (the detail map follows each sweep's path); a soft rim keeps his outline in the dark.
    /// </summary>
    public static class Dog12
    {
        static readonly List<Ring> s_R = new List<Ring>(128), s_Tmp = new List<Ring>(64);
        static Color Hex(string h) { Color c; ColorUtility.TryParseHtmlString(h, out c); return c; }

        public sealed class Rig
        {
            public Rest12 Rest;
            public int Pelvis, Back, Neck, Head, Tail0, Tail1, Tail2, Tail3;
            public readonly int[][] Leg = new int[4][];   // FL, FR, BL, BR: three bones each
            public readonly Vector3[][] LegP = new Vector3[4][];
            public Vector3 PPelvis, PBack, PNeck, PHead, PHeadEnd, PT0, PT1, PT2, PT3, PTEnd;
            public float Cx;

            public Rig(Rest12 r)
            {
                Rest = r;
                Pelvis = I("Bone"); Back = I("Bone.001"); Neck = I("Bone.002"); Head = I("Bone.003");
                Tail0 = I("Bone.004"); Tail1 = I("Bone.005"); Tail2 = I("Bone.006"); Tail3 = I("Bone.007");
                string[][] legs = { new[] { "Bone.017", "Bone.018", "Bone.019", "Bone.019_end" }, new[] { "Bone.014", "Bone.015", "Bone.016", "Bone.016_end" },
                                    new[] { "Bone.008", "Bone.009", "Bone.010", "Bone.010_end" }, new[] { "Bone.011", "Bone.012", "Bone.013", "Bone.013_end" } };
                for (int l = 0; l < 4; l++)
                {
                    Leg[l] = new[] { I(legs[l][0]), I(legs[l][1]), I(legs[l][2]) };
                    LegP[l] = new[] { r.At(legs[l][0]), r.At(legs[l][1]), r.At(legs[l][2]), r.At(legs[l][3]) };
                }
                PPelvis = r.At("Bone"); PBack = r.At("Bone.001"); PNeck = r.At("Bone.002"); PHead = r.At("Bone.003"); PHeadEnd = r.At("Bone.003_end");
                PT0 = r.At("Bone.004"); PT1 = r.At("Bone.005"); PT2 = r.At("Bone.006"); PT3 = r.At("Bone.007"); PTEnd = r.At("Bone.007_end");
                Cx = PPelvis.x;
            }

            int I(string n) { int i = Rest.Index(n); return i < 0 ? 0 : i; }
        }

        static Vector3 In(Vector3 p, float cx) { p.x = cx + (p.x - cx) * 0.6f; return p; }

        static Build12.Seg S(int b, Vector3 a, Vector3 c) { return new Build12.Seg(b, a, c); }

        public static void Build(Build12 b, Rig rig)
        {
            b.Clear();
            float cx = rig.Cx;
            Color coat = Hex("#24222b"), char_ = Hex("#4a4652"), muzzleC = Hex("#3d3a44"), innerEar = Hex("#5e4f5c");
            Mat12 fur = Mat12.Fur(coat), furLight = Mat12.Fur(char_);
            Vector3 X(float x, float y, float z) { return new Vector3(cx + x, y, z); }

            // body: chest to rump (fur runs back); deeper at the chest, a tuck at the waist, the belly lighter
            s_R.Clear();
            Kit12.Path(s_R, new[] { X(0, 0.62f, -0.47f), X(0, 0.6f, -0.25f), X(0, 0.625f, 0.08f), X(0, 0.65f, 0.33f), X(0, 0.66f, 0.48f) }, 26, Vector3.right,
                t => new Vector2(Kit12.Key(new[] { 0f, 0.25f, 0.55f, 0.8f, 1f }, new[] { 0.16f, 0.176f, 0.15f, 0.162f, 0.135f }, t),
                                 Kit12.Key(new[] { 0f, 0.25f, 0.55f, 0.8f, 1f }, new[] { 0.2f, 0.222f, 0.172f, 0.172f, 0.135f }, t)), fur, true, true, 1f, null, 6);
            int from = Kit12.Sweep(b, s_R, 30, null, (int r, float a, Vector3 p, ref Mat12 m) =>
            {
                // the ring's up axis points down here (side x, path -z.. +z): sin < 0 is his back. Lighter underneath and on the chest front.
                float under = Mathf.Sin(a * 6.2831853f);
                float t = s_R[r].T;
                float w = Kit12.Smooth(0.2f, 0.9f, under) * 0.8f + Kit12.Smooth(0.25f, 0f, t) * Kit12.Smooth(-0.2f, 0.6f, under) * 0.6f;
                if (w > 0.02f) m.C = Color.Lerp(coat, char_, Mathf.Clamp01(w));
            });
            b.Skin(from, 0.06f, S(rig.Pelvis, rig.PPelvis, rig.PBack), S(rig.Back, rig.PBack, rig.PNeck), S(rig.Neck, rig.PNeck, rig.PHead));

            // neck: chest to the back of the skull
            s_R.Clear();
            Kit12.Path(s_R, new[] { X(0, 0.64f, -0.3f), X(0, 0.77f, -0.47f), X(0, 0.875f, -0.56f) }, 12, Vector3.right,
                t => new Vector2(Mathf.Lerp(0.13f, 0.094f, t), Mathf.Lerp(0.145f, 0.1f, t)), fur, false, false);
            from = Kit12.Sweep(b, s_R, 24, null, (int r, float a, Vector3 p, ref Mat12 m) =>
            {
                // the front of the neck (toward the ground and forward) a lighter charcoal
                if (p.y < Kit12.Curve(new[] { X(0, 0.64f, -0.3f), X(0, 0.77f, -0.47f), X(0, 0.875f, -0.56f) }, s_R[r].T).y - 0.02f && p.z < -0.35f) m.C = Color.Lerp(coat, char_, 0.7f);
            });
            b.Skin(from, 0.05f, S(rig.Back, rig.PBack, rig.PNeck), S(rig.Neck, rig.PNeck, rig.PHead), S(rig.Head, rig.PHead, rig.PHeadEnd));

            // the collar (his blue one) hugging the neck, with a little gold tag at the front
            Vector3[] np = { X(0, 0.64f, -0.3f), X(0, 0.77f, -0.47f), X(0, 0.875f, -0.56f) };
            const float ct = 0.66f;
            Vector3 cc = Kit12.Curve(np, ct);
            Vector3 cAxis = (Kit12.Curve(np, ct + 0.02f) - Kit12.Curve(np, ct - 0.02f)).normalized;
            float nrs = Mathf.Lerp(0.13f, 0.094f, ct), nru = Mathf.Lerp(0.145f, 0.1f, ct);
            from = Kit12.Torus(b, s_Tmp, cc, cAxis, Vector3.right, nrs + 0.012f, nru + 0.012f, 0.014f, 0.028f, Mat12.Leather(Hex("#2f3fd0")), 40, 8);
            Vector3 cFwd = Vector3.Cross(Vector3.right, cAxis).normalized;
            s_R.Clear();
            Kit12.Ellipsoid(s_R, cc - cFwd * (nru + 0.03f) + Vector3.down * 0.03f, Vector3.forward, Vector3.right, 0.008f, 0.026f, 0.03f, Mat12.Metal(Hex("#e9c45a")), 8);
            Kit12.Sweep(b, s_R, 14);
            b.Skin(from, 0.05f, S(rig.Back, rig.PBack, rig.PNeck), S(rig.Neck, rig.PNeck, rig.PHead));

            // head: skull, muzzle, nose, ears, eyes
            from = b.Count;
            Vector3 skull = X(0, 0.915f, -0.62f);
            s_R.Clear();
            Kit12.Ellipsoid(s_R, skull, Vector3.forward, Vector3.right, 0.15f, 0.124f, 0.128f, fur, 18);
            Kit12.Sweep(b, s_R, 30);
            s_R.Clear();
            Vector3[] mz = { X(0, 0.885f, -0.68f), X(0, 0.862f, -0.8f), X(0, 0.85f, -0.885f) };
            Kit12.Path(s_R, mz, 12, Vector3.right, t => new Vector2(Mathf.Lerp(0.08f, 0.046f, t), Mathf.Lerp(0.07f, 0.04f, t)), Mat12.Fur(muzzleC, 0.3f), false, true, 1f, null, 5);
            Kit12.Sweep(b, s_R, 22);
            s_R.Clear();
            Kit12.Ellipsoid(s_R, X(0, 0.87f, -0.92f), Vector3.forward, Vector3.right, 0.024f, 0.034f, 0.025f, Mat12.Gloss(Hex("#0b0a0d"), 0.8f), 9);
            Kit12.Sweep(b, s_R, 14);
            // a soft mouth line under the muzzle
            s_R.Clear();
            Kit12.Path(s_R, new[] { X(-0.06f, 0.82f, -0.74f), X(0, 0.81f, -0.865f), X(0.06f, 0.82f, -0.74f) }, 14, Vector3.up, t => new Vector2(0.006f, 0.005f), Mat12.Gloss(Hex("#141216"), 0.4f), true, true);
            Kit12.Sweep(b, s_R, 6);
            for (int s = -1; s <= 1; s += 2)
            {
                // tall upright ears, wide at the base, the front a lighter inner ear
                s_R.Clear();
                Vector3 e0 = X(s * 0.075f, 1.0f, -0.58f), e2 = X(s * 0.125f, 1.21f, -0.565f);
                Kit12.Path(s_R, new[] { e0, Vector3.Lerp(e0, e2, 0.5f) + new Vector3(s * 0.008f, 0, -0.008f), e2 }, 12, Vector3.right,
                    t => new Vector2(Mathf.Lerp(0.062f, 0.004f, Mathf.Pow(t, 0.9f)), Mathf.Lerp(0.026f, 0.004f, t)), fur, false, true, 1f, null, 3);
                Kit12.Sweep(b, s_R, 14, null, (int r, float a, Vector3 p, ref Mat12 m) => { if (Mathf.Sin(a * 6.2831853f) < -0.3f && s_R[r].T > 0.12f && s_R[r].T < 0.85f) m = Mat12.Fur(innerEar, 0.2f); });
                // eyes: dark amber with a pupil and a catch-light (same side on both), on the front of the skull
                DogEye(b, skull, new Vector3(0.124f, 0.128f, 0.15f), s, cx);
            }
            b.Rigid(from, rig.Head);

            // legs: front legs from the chest, back legs with a full thigh; round paws
            for (int l = 0; l < 4; l++)
            {
                Vector3[] lp = rig.LegP[l];
                bool front = l < 2;
                float side = Mathf.Sign(lp[0].x - cx);
                Vector3 top = front ? X(side * 0.085f, 0.63f, lp[0].z + 0.01f) : X(side * 0.09f, 0.66f, lp[0].z + 0.03f);
                // legs stand under the body: the bones sit wide, the mesh 40 percent nearer the centre line (still nearest its own bones)
                Vector3 mid = In(lp[1], cx), low = In(lp[2], cx) + new Vector3(0, 0.035f, 0);
                Vector3 thigh = front ? Vector3.Lerp(top, mid, 0.45f) : Vector3.Lerp(top, mid, 0.45f) + new Vector3(side * 0.02f, 0, 0.03f);
                s_R.Clear();
                Kit12.Path(s_R, new[] { top, thigh, mid, low }, 18, Vector3.forward,
                    t => { float r = Kit12.Key(new[] { 0f, 0.3f, 0.66f, 1f }, front ? new[] { 0.082f, 0.066f, 0.052f, 0.046f } : new[] { 0.12f, 0.088f, 0.054f, 0.046f }, t); return new Vector2(r, r * (front ? 1f : 1.15f)); },
                    fur, true, true, 1f, null, 4);
                from = Kit12.Sweep(b, s_R, 16, null, (int r, float a, Vector3 p, ref Mat12 m) => { if (s_R[r].T > 0.45f) m.C = Color.Lerp(coat, char_, Kit12.Smooth(0.45f, 1f, s_R[r].T) * 0.6f); });
                Vector3 paw = new Vector3(low.x, 0.036f, lp[2].z + (lp[3].z - lp[2].z) * 0.35f);
                s_R.Clear();
                Kit12.Ellipsoid(s_R, paw, Vector3.forward, Vector3.right, 0.068f, 0.054f, 0.036f, Mat12.Fur(char_, 0.3f), 10, 0.9f);
                Kit12.Sweep(b, s_R, 16);
                int parent = front ? rig.Back : rig.Pelvis;
                Vector3 pp = front ? rig.PBack : rig.PPelvis;
                b.Skin(from, 0.035f, S(parent, pp, top), S(rig.Leg[l][0], lp[0], lp[1]), S(rig.Leg[l][1], lp[1], lp[2]), S(rig.Leg[l][2], lp[2], lp[3]));
            }

            // the tail: bushy, fullest in the middle (DogFollower carries it low and wags it)
            s_R.Clear();
            Vector3[] tp = { rig.PT0 + new Vector3(0, -0.01f, -0.04f), rig.PT1, rig.PT2, rig.PT3, rig.PTEnd };
            Kit12.Path(s_R, tp, 20, Vector3.right, t => { float r = Kit12.Key(new[] { 0f, 0.25f, 0.6f, 1f }, new[] { 0.045f, 0.072f, 0.065f, 0.018f }, t); return new Vector2(r, r * 1.1f); }, fur, true, true, 1f, null, 4);
            from = Kit12.Sweep(b, s_R, 16);
            b.Skin(from, 0.03f, S(rig.Tail0, rig.PT0, rig.PT1), S(rig.Tail1, rig.PT1, rig.PT2), S(rig.Tail2, rig.PT2, rig.PT3), S(rig.Tail3, rig.PT3, rig.PTEnd));
        }

        /// <summary>One eye on the skull ellipsoid (centre, radii): a dark amber lens with a pupil, a catch-light up and to his right on both eyes, and a blink delta.</summary>
        static void DogEye(Build12 b, Vector3 skull, Vector3 rad, int s, float cx)
        {
            Vector3 dir = new Vector3(s * 0.42f, 0.36f, -0.83f).normalized;
            Vector3 c = skull + Vector3.Scale(dir, new Vector3(rad.x, rad.y, rad.z));
            Vector3 n = new Vector3(dir.x / (rad.x * rad.x), dir.y / (rad.y * rad.y), dir.z / (rad.z * rad.z)).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, n).normalized, up = Vector3.Cross(n, right).normalized;
            Color iris = Hex("#5a3214"), pupil = Hex("#0b0806"), rim = Hex("#2a1a10");
            int from = b.Count;
            const int R = 6, Sg = 22;
            float rx = 0.03f, ry = 0.032f;
            Disc(b, c, n, right, up, rx, ry, 0.002f, 0.004f, Mat12.Gloss(iris, 0.9f), R, Sg, (f, ly) =>
            {
                Color col = Color.Lerp(iris, Hex("#9a6430"), Kit12.Smooth(-0.1f, -0.8f, ly) * 0.7f);
                col = Color.Lerp(col, pupil, 1f - Kit12.Smooth(0.36f, 0.5f, f));
                col = Color.Lerp(col, rim, Kit12.Smooth(0.9f, 1f, f) * 0.6f);
                return col;
            });
            Disc(b, c + right * 0.008f + up * 0.01f, n, right, up, 0.0085f, 0.009f, 0.0075f, 0f, Mat12.Glow(Color.white), 2, 12, null);
            Disc(b, c - right * 0.007f - up * 0.01f, n, right, up, 0.004f, 0.004f, 0.0068f, 0f, Mat12.Glow(Color.white), 2, 8, null);
            float yc = -ry * 0.2f;
            for (int i = from; i < b.Count; i++)
            {
                Vector3 d = b.P[i] - c;
                float ly = Vector3.Dot(d, up);
                b.Blink[i] = up * ((yc + ly * 0.08f) - ly);
            }
            b.HasBlink = true;
        }

        static void Disc(Build12 b, Vector3 c, Vector3 n, Vector3 right, Vector3 up, float rx, float ry, float lift, float dome, Mat12 m, int rings, int segs, System.Func<float, float, Color> color)
        {
            int start = b.Count, cols = segs + 1;
            for (int i = 0; i <= rings; i++)
            {
                float f = i / (float)rings;
                for (int j = 0; j <= segs; j++)
                {
                    float a = j / (float)segs * Mathf.PI * 2f;
                    float lx = Mathf.Cos(a) * f, ly = Mathf.Sin(a) * f;
                    Vector3 p = c + right * (lx * rx) + up * (ly * ry) + n * (lift + dome * (1f - f * f));
                    Mat12 mm = m;
                    if (color != null) mm.C = color(f, ly);
                    b.Add(p, (n + (right * lx + up * ly) * (dome * 12f)).normalized, mm, new Vector2(lx * rx, ly * ry));
                }
            }
            for (int i = 0; i < rings; i++)
                for (int j = 0; j < segs; j++)
                {
                    int v00 = start + i * cols + j, v01 = v00 + 1, v10 = v00 + cols, v11 = v10 + 1;
                    b.TriFacing(v00, v10, v11, n);
                    b.TriFacing(v00, v11, v01, n);
                }
        }
    }
}
