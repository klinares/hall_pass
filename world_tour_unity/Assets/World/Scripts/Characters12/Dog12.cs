using System.Collections.Generic;
using UnityEngine;
using WorldTour.Core.Meta;
using WorldTour.World.Wardrobe;

namespace WorldTour.World.Characters12
{
    /// <summary>
    /// Phase 12.1 (CHAR12b): Bellatrix, the family's bicolor German Shepherd, as one smooth skinned mesh on the Quaternius dog armature DogFollower already drives (Bone
    /// pelvis, Bone.001 back, Bone.002 neck, Bone.003 head, Bone.004-007 tail, Bone.008-019 legs). A young, lean, long-legged shepherd: deep narrow chest, sloping back,
    /// long neck, long muzzle, very large upright ears set high, a long bushy tail. Almost all black (head, ears, muzzle, chest, back, sides, the whole tail), a warm
    /// reddish-brown tan only on the toes and the tops of all four paws, fading out by the wrist and the hock. Medium coat, a little fluffy at the neck and chest, slightly
    /// glossy, fur running head to tail and down the legs. Dark brown eyes with a highlight; mouth open in a happy pant with a pink tongue ("Pant" blend shape).
    /// Her look (the "dog" slot: the new-save purple buckle collar and the ten collars, bandanas and hats) is drawn into the same mesh in its picked colour.
    /// The mesh is designed in the 12.0 rig's units (the Riff prefab at model scale 0.24) and scaled by the rest's design scale: she stands about 0.6 m at the withers.
    /// </summary>
    public static partial class Dog12   // PEOPLE38: the sculpted dog is in Dog38.cs
    {
        static readonly List<Ring> s_R = new List<Ring>(128), s_Tmp = new List<Ring>(64);
        static Color Hex(string h) { Color c; ColorUtility.TryParseHtmlString(h, out c); return c; }

        public static readonly Color Coat = new Color(0.085f, 0.078f, 0.09f), Tan = new Color(0.47f, 0.25f, 0.13f);   // r3: a warmer, deeper reddish-brown (0.58/0.30/0.15 read orange on the paws)

        public sealed class Rig
        {
            public Rest12 Rest;
            public float K;
            public int Pelvis, Back, Neck, Head, Tail0, Tail1, Tail2, Tail3;
            public readonly int[][] Leg = new int[4][];   // FL, FR, BL, BR: three bones each
            public readonly Vector3[][] LegP = new Vector3[4][];
            public Vector3 PPelvis, PBack, PNeck, PHead, PHeadEnd, PT0, PT1, PT2, PT3, PTEnd;
            public float Cx;

            public Rig(Rest12 r)
            {
                Rest = r;
                K = r.design > 0f ? r.design : 1f;
                Pelvis = I("Bone"); Back = I("Bone.001"); Neck = I("Bone.002"); Head = I("Bone.003");
                Tail0 = I("Bone.004"); Tail1 = I("Bone.005"); Tail2 = I("Bone.006"); Tail3 = I("Bone.007");
                string[][] legs = { new[] { "Bone.017", "Bone.018", "Bone.019", "Bone.019_end" }, new[] { "Bone.014", "Bone.015", "Bone.016", "Bone.016_end" },
                                    new[] { "Bone.008", "Bone.009", "Bone.010", "Bone.010_end" }, new[] { "Bone.011", "Bone.012", "Bone.013", "Bone.013_end" } };
                for (int l = 0; l < 4; l++)
                {
                    Leg[l] = new[] { I(legs[l][0]), I(legs[l][1]), I(legs[l][2]) };
                    LegP[l] = new[] { D(legs[l][0]), D(legs[l][1]), D(legs[l][2]), D(legs[l][3]) };
                }
                PPelvis = D("Bone"); PBack = D("Bone.001"); PNeck = D("Bone.002"); PHead = D("Bone.003"); PHeadEnd = D("Bone.003_end");
                PT0 = D("Bone.004"); PT1 = D("Bone.005"); PT2 = D("Bone.006"); PT3 = D("Bone.007"); PTEnd = D("Bone.007_end");
                Cx = PPelvis.x;
            }

            int I(string n) { int i = Rest.Index(n); return i < 0 ? 0 : i; }
            /// <summary>A joint in design units (the rest over its design scale).</summary>
            Vector3 D(string n) { return Rest.At(n) / K; }
        }

        /// <summary>
        /// 12.1 r4 (CHAR12d): Bellatrix's skeleton, reshaped like the people's: where each bone of the Quaternius dog armature starts, in her design units (root space
        /// over Rest12.design; x across her from the centre line, y up from the ground, nose toward -z). The builder (Char12Builder.MakeDogRest) moves the bones there
        /// (parents first) and records them in Rest12_Riff (shapeNames/shapeLocal), so Rest12.Reshape gives any copy of her rig this shape. Withers 0.925 (0.61 m),
        /// chest to rump 1.02 (1.1 times the withers). Front leg: point of the shoulder 0.60, elbow 0.42 (just under the brisket), wrist 0.14, toes. Hind leg: hip
        /// 0.64, stifle 0.42 (forward), hock 0.17 (back), toes. The clips that came with the armature are not used any more: Bella12Pose poses her (stand, trot, sit).
        /// </summary>
        public static readonly string[] JointNames =
        {
            "Bone", "Bone.001", "Bone.002", "Bone.003", "Bone.003_end",
            "Bone.017", "Bone.018", "Bone.019", "Bone.019_end", "Bone.014", "Bone.015", "Bone.016", "Bone.016_end",
            "Bone.004", "Bone.005", "Bone.006", "Bone.007", "Bone.007_end",
            "Bone.008", "Bone.009", "Bone.010", "Bone.010_end", "Bone.011", "Bone.012", "Bone.013", "Bone.013_end",
        };

        public static readonly Vector3[] JointPos =
        {
            new Vector3(0f, 0.74f, 0.28f), new Vector3(0f, 0.79f, -0.02f), new Vector3(0f, 0.80f, -0.32f), new Vector3(0f, 1.0f, -0.53f), new Vector3(0f, 0.95f, -0.93f),
            new Vector3(0.085f, 0.60f, -0.355f), new Vector3(0.08f, 0.42f, -0.27f), new Vector3(0.075f, 0.14f, -0.29f), new Vector3(0.075f, 0.025f, -0.385f),
            new Vector3(-0.085f, 0.60f, -0.355f), new Vector3(-0.08f, 0.42f, -0.27f), new Vector3(-0.075f, 0.14f, -0.29f), new Vector3(-0.075f, 0.025f, -0.385f),
            new Vector3(0f, 0.76f, 0.46f), new Vector3(0f, 0.63f, 0.55f), new Vector3(0f, 0.48f, 0.595f), new Vector3(0f, 0.33f, 0.61f), new Vector3(0f, 0.20f, 0.635f),
            new Vector3(0.08f, 0.64f, 0.30f), new Vector3(0.085f, 0.42f, 0.20f), new Vector3(0.08f, 0.17f, 0.43f), new Vector3(0.075f, 0.025f, 0.33f),
            new Vector3(-0.08f, 0.64f, 0.30f), new Vector3(-0.085f, 0.42f, 0.20f), new Vector3(-0.08f, 0.17f, 0.43f), new Vector3(-0.075f, 0.025f, 0.33f),
        };

        static Vector3[] s_Bp; static float[] s_Bt, s_Brs, s_Bru;

        static Build12.Seg S(int b, Vector3 a, Vector3 c) { return new Build12.Seg(b, a, c); }

        /// <summary>Black with the tan only on her feet (ADVISOR 20:15 / 12.1 r3: "tan only on the paws and toes"): none above 0.11 (design units, the pastern), full on the paws.</summary>
        // 12.2 (POLISH12, advisor 07:20): the tan a little higher, so it shows at play distance: full up to 0.085 (r4: 0.06), black by 0.12, still well below the
        // wrist (0.14) and the hock (0.17)
        static Color CoatAt(float y) { return Color.Lerp(DogCoat36.Colour, Tan, Kit12.Smooth(0.12f, 0.085f, y)); }   // POL36

        /// <summary>Builds Bellatrix wearing <paramref name="look"/> (a "dog:..." id and its palette colour; null or "dog:none" wears nothing).</summary>
        public static void Build(Build12 b, Rig rig, AvatarPick look = null)
        {
            b.Clear();
            b.UvScale = 1f;
            if (People38.Dog) { Build38(b, rig, look); return; }   // PEOPLE38
            float cx = rig.Cx;
            Vector3 X(float x, float y, float z) { return new Vector3(cx + x, y, z); }
            Mat12 fur = Mat12.Fur(DogCoat36.Colour, DogCoat36.Rim);   // POL36
            fur.Smooth = 0.42f;   // slightly glossy
            Color charC = Hex("#26232b");

            // ---- body (12.1 r4): chest to rump about 1.1 times her height at the withers; a deep chest down to the elbows, tucked up to a slim waist at the loin,
            // the back sloping from the withers (0.925) to the croup (0.86); the centre line and half heights give the top line and the under line
            float[] bt = { 0f, 1f / 6f, 2f / 6f, 3f / 6f, 4f / 6f, 5f / 6f, 1f };
            // 12.2 (POLISH12, advisor 07:20 "deepen the chest"): the top line is kept; the under line of the chest comes down to the elbows (0.43 at the brisket,
            // r4 0.455; 0.44 behind it, r4 0.485) and the deeper part runs further back before the tuck at the loin, a little wider across the ribs
            float[] bru = { 0.175f, 0.2475f, 0.2375f, 0.1675f, 0.12f, 0.13f, 0.112f };
            float[] brs = { 0.1f, 0.12f, 0.122f, 0.105f, 0.092f, 0.103f, 0.092f };
            Vector3[] bp = { X(0, 0.685f, -0.40f), X(0, 0.6775f, -0.30f), X(0, 0.6775f, -0.12f), X(0, 0.7275f, 0.06f), X(0, 0.755f, 0.20f), X(0, 0.735f, 0.33f), X(0, 0.705f, 0.42f) };
            s_Bp = bp; s_Bt = bt; s_Brs = brs; s_Bru = bru;   // 12X.2: the knitted sweater follows the body's own path
            s_R.Clear();
            Kit12.Path(s_R, bp, 30, Vector3.right, t => new Vector2(Kit12.Key(bt, brs, t), Kit12.Key(bt, bru, t)), fur, true, true, 1f, null, 6);
            int from = Kit12.Sweep(b, s_R, 30, (ri, a, cs, sn) => 1f + 0.018f * Mathf.Sin(a * 6.2831853f * 11f + s_R[ri].T * 17f) * Kit12.Smooth(0.35f, 0f, s_R[ri].T));
            b.Skin(from, 0.06f, S(rig.Pelvis, rig.PPelvis, rig.PBack), S(rig.Back, rig.PBack, rig.PNeck));

            // ---- the chest ruff: a fluffy front where the neck meets the chest
            s_R.Clear();
            Kit12.Ellipsoid(s_R, X(0, 0.73f, -0.42f), new Vector3(0f, 0.5f, -1f), Vector3.right, 0.09f, 0.095f, 0.125f, fur, 12);
            from = Kit12.Sweep(b, s_R, 26, (ri, a, cs, sn) => 1f + 0.07f * Mathf.Sin(a * 6.2831853f * 13f) * Mathf.Sin(s_R[ri].T * 11f));
            b.Skin(from, 0.06f, S(rig.Pelvis, rig.PPelvis, rig.PBack), S(rig.Back, rig.PBack, rig.PNeck));

            // ---- the neck (r4): sturdy, rising from the shoulders up and forward to the back of the skull, a little fluffy
            Vector3[] np = { X(0, 0.74f, -0.25f), X(0, 0.90f, -0.42f), X(0, 1.03f, -0.60f) };   // both ends inside the body and the skull (no open ring shows)
            s_R.Clear();
            Kit12.Path(s_R, np, 12, Vector3.right, t => new Vector2(Mathf.Lerp(0.11f, 0.082f, t), Mathf.Lerp(0.17f, 0.1f, t)), fur, false, false);
            from = Kit12.Sweep(b, s_R, 24, (ri, a, cs, sn) => 1f + 0.05f * Mathf.Sin(a * 6.2831853f * 12f + s_R[ri].T * 9f) * Kit12.Smooth(0.9f, 0.2f, s_R[ri].T));
            b.Skin(from, 0.05f, S(rig.Back, rig.PBack, rig.PNeck), S(rig.Neck, rig.PNeck, rig.PHead), S(rig.Head, rig.PHead, rig.PHeadEnd));

            // ---- head: skull, long muzzle, black nose, open mouth with a pink tongue, ears, eyes
            // r4: the r3 head (the face was accepted) moved onto the new neck: 0.03 up, 0.05 back
            Vector3 Hd(float x, float y, float z) { return X(x, y + 0.03f, z + 0.05f); }
            from = b.Count;
            Vector3 skull = Hd(0, 1.0f, -0.67f);
            s_R.Clear();
            Kit12.Ellipsoid(s_R, skull, new Vector3(0f, -0.15f, -1f), Vector3.right, 0.13f, 0.108f, 0.105f, fur, 18);
            Kit12.Sweep(b, s_R, 30);
            Vector3[] mz = { Hd(0, 0.985f, -0.74f), Hd(0, 0.955f, -0.86f), Hd(0, 0.935f, -0.97f) };
            s_R.Clear();
            Kit12.Path(s_R, mz, 12, Vector3.right, t => new Vector2(Mathf.Lerp(0.078f, 0.045f, t), Mathf.Lerp(0.07f, 0.04f, t)), fur, false, true, 1f, null, 5);
            Kit12.Sweep(b, s_R, 22);
            s_R.Clear();
            Kit12.Ellipsoid(s_R, Hd(0, 0.95f, -1.0f), new Vector3(0f, -0.3f, -1f), Vector3.right, 0.022f, 0.03f, 0.022f, Mat12.Gloss(Hex("#0a090b"), 0.85f), 9);
            Kit12.Sweep(b, s_R, 14);
            // the open mouth: the lower jaw drops a little, dark inside, the tongue hangs out over the front of the jaw
            int jaw = b.Count;
            Vector3[] jp = { Hd(0, 0.905f, -0.75f), Hd(0, 0.875f, -0.85f), Hd(0, 0.855f, -0.93f) };
            s_R.Clear();
            Kit12.Path(s_R, jp, 10, Vector3.right, t => new Vector2(Mathf.Lerp(0.05f, 0.028f, t), Mathf.Lerp(0.026f, 0.017f, t)), fur, false, true, 1f, null, 4);
            Kit12.Sweep(b, s_R, 18);
            s_R.Clear();
            Kit12.Ellipsoid(s_R, Hd(0, 0.915f, -0.83f), new Vector3(0f, -0.25f, -1f), Vector3.right, 0.09f, 0.042f, 0.03f, Mat12.Gloss(Hex("#3b1a22"), 0.4f), 10);
            Kit12.Sweep(b, s_R, 18);
            int tongue = b.Count;
            Vector3[] tp = { Hd(0, 0.9f, -0.79f), Hd(0, 0.885f, -0.9f), Hd(0, 0.85f, -0.96f), Hd(0, 0.8f, -0.97f) };
            s_R.Clear();
            Kit12.Path(s_R, tp, 12, Vector3.right, t => new Vector2(Mathf.Lerp(0.028f, 0.03f, t), Mathf.Lerp(0.008f, 0.01f, t)), Mat12.Gloss(Hex("#e8798a"), 0.55f), true, true, 1f, null, 3);
            Kit12.Sweep(b, s_R, 14, null, (int r, float a, Vector3 p, ref Mat12 m) => { if (Mathf.Abs(Mathf.Cos(a * 6.2831853f)) < 0.08f && Mathf.Sin(a * 6.2831853f) < 0f) m.C = Hex("#cf5f72"); });
            // panting: the jaw and the tongue move down and back a little
            for (int i = jaw; i < b.Count; i++)
            {
                float w = i >= tongue ? 1f : Kit12.Smooth(-0.74f, -0.95f, b.P[i].z);
                b.Pant[i] = new Vector3(0f, -0.018f, 0.004f) * w;
            }
            b.HasPant = true;
            // the lips: a dark line where the mouth opens
            s_R.Clear();
            Kit12.Path(s_R, new[] { Hd(-0.05f, 0.925f, -0.76f), Hd(-0.03f, 0.915f, -0.9f), Hd(0, 0.92f, -0.965f), Hd(0.03f, 0.915f, -0.9f), Hd(0.05f, 0.925f, -0.76f) }, 16, Vector3.up, t => new Vector2(0.006f, 0.006f), Mat12.Gloss(Hex("#0d0b0e"), 0.5f), true, true);
            Kit12.Sweep(b, s_R, 6);
            for (int s = -1; s <= 1; s += 2)
            {
                // very large upright ears set high, wide at the base, the inside a little lighter
                // r4: about a third smaller than r3 and set apart (tips splayed out), so both read from the side and the front
                Vector3 e0 = X(s * 0.062f, 1.10f, -0.585f), e2 = X(s * 0.14f, 1.30f, -0.565f);
                s_R.Clear();
                Kit12.Path(s_R, new[] { e0, Vector3.Lerp(e0, e2, 0.5f) + new Vector3(s * 0.012f, 0, -0.012f), e2 }, 14, Vector3.right,
                    t => new Vector2(Mathf.Lerp(0.066f, 0.005f, t), Mathf.Lerp(0.074f, 0.008f, t)), fur, false, true, 1f, null, 3);   // r3: deep at the base and tapering evenly, so the ear reads broad from the side too
                Kit12.Sweep(b, s_R, 14, null, (int r, float a, Vector3 p, ref Mat12 m) => { if (Mathf.Sin(a * 6.2831853f) < -0.3f && s_R[r].T > 0.1f && s_R[r].T < 0.85f) m = Mat12.Fur(Hex("#3a2f35"), 0.2f); });
                DogEye(b, skull, new Vector3(0.108f, 0.105f, 0.13f), s, cx);
            }
            b.Rigid(from, rig.Head);

            // ---- legs (12.1 r4): along her reshaped joints (Dog12.JointPos), so the skin bends where the bones do. Front: the upper arm from the point of the shoulder
            // back to the elbow, a straight slender forearm, a knobbed wrist, a short sloping pastern and a compact paw. Hind: a thigh broad from the side and thin
            // from behind (no bulge), a clear stifle, a long shank back to the hock point, a near-upright metatarsus, the paw. Tan only on the feet, fading up the pastern.
            for (int l = 0; l < 4; l++)
            {
                Vector3[] lp = rig.LegP[l];
                bool front = l < 2;
                Vector3 j0 = lp[0], j1 = lp[1], j2 = lp[2], j3 = lp[3];
                Vector3 fet = new Vector3(j2.x, 0.065f, j2.z - (front ? 0.022f : 0.032f));
                Vector3 pawC = new Vector3(j2.x, 0.032f, j2.z - (front ? 0.045f : 0.05f));
                Vector3[] path = { j0, j1, j2, fet };
                s_R.Clear();
                // radii by joint (t = 0 shoulder or hip, 1/3 elbow or stifle, 2/3 wrist or hock, 1 fetlock): x along the leg's front-back, y across it
                float[] kt = { 0f, 0.155f, 0.333f, 0.45f, 0.6f, 0.667f, 0.8f, 1f };
                // 12.2 (POLISH12, advisor 07:20 "wiry, with knobbly joints"): fuller thighs and forearms, and every radius tapers steadily from the body to the
                // fetlock (r4 swelled again at the wrist and hock after a thin forearm and shank, and pinched the pastern: the knobs)
                float[] kf = front ? new[] { 0.092f, 0.08f, 0.066f, 0.056f, 0.047f, 0.042f, 0.036f, 0.033f } : new[] { 0.135f, 0.126f, 0.082f, 0.064f, 0.048f, 0.042f, 0.035f, 0.033f };
                float[] ks = front ? new[] { 0.066f, 0.057f, 0.05f, 0.045f, 0.04f, 0.037f, 0.032f, 0.031f } : new[] { 0.068f, 0.065f, 0.052f, 0.045f, 0.038f, 0.036f, 0.031f, 0.031f };
                Kit12.Path(s_R, path, 26, Vector3.forward, t => new Vector2(Kit12.Key(kt, kf, t), Kit12.Key(kt, ks, t)), fur, true, true, 1f, null, 4);
                from = Kit12.Sweep(b, s_R, 16, null, (int r, float a, Vector3 p, ref Mat12 m) => { m.C = CoatAt(p.y); });
                // the paw: an oval foot with four toes, tan on top, dark pads below
                s_R.Clear();
                Kit12.Ellipsoid(s_R, pawC, Vector3.forward, Vector3.right, 0.056f, 0.041f, 0.031f, Mat12.Fur(Tan, 0.25f), 10, 0.9f);
                Kit12.Sweep(b, s_R, 16, null, (int r, float a, Vector3 p, ref Mat12 m) => { if (p.y < 0.012f) m = Mat12.Gloss(Hex("#2a2124"), 0.3f); });
                for (int k = 0; k < 4; k++)
                {
                    float tx = (k - 1.5f) * 0.02f;
                    s_R.Clear();
                    Kit12.Ellipsoid(s_R, pawC + new Vector3(tx, 0.004f, -0.042f + Mathf.Abs(tx) * 0.4f), Vector3.forward, Vector3.right, 0.018f, 0.012f, 0.016f, Mat12.Fur(Tan, 0.25f), 7);
                    Kit12.Sweep(b, s_R, 10, null, (int r, float a, Vector3 p, ref Mat12 m) => { if (p.y < 0.01f) m = Mat12.Gloss(Hex("#2a2124"), 0.3f); });
                }
                for (int i = from; i < b.Count; i++) { Vector3 q = b.P[i]; if (q.y < 0.002f) { q.y = 0.002f; b.P[i] = q; } }
                int parent = front ? rig.Back : rig.Pelvis;
                Vector3 pp = front ? rig.PBack : rig.PPelvis;
                b.Skin(from, 0.035f, S(parent, pp, j0), S(rig.Leg[l][0], j0, j1), S(rig.Leg[l][1], j1, j2), S(rig.Leg[l][2], j2, j3));   // POLISH12: a softer blend over each joint (r4 0.025)
            }

            // ---- the tail (r4): long and bushy, black to the tip, carried low (it hangs to the hocks), fullest past the middle, the tip turned back a little
            s_R.Clear();
            Vector3[] tl = { rig.PT0, rig.PT1, rig.PT2, rig.PT3, rig.PTEnd };
            Kit12.Path(s_R, tl, 24, Vector3.right, t => { float r = Kit12.Key(new[] { 0f, 0.2f, 0.55f, 0.85f, 1f }, new[] { 0.05f, 0.074f, 0.095f, 0.085f, 0.024f }, t); return new Vector2(r, r * 1.18f); }, fur, true, true, 1f, null, 4);
            from = Kit12.Sweep(b, s_R, 18, (ri, a, cs, sn) => 1f + 0.09f * Mathf.Sin(a * 6.2831853f * 9f + s_R[ri].T * 23f) * Kit12.Smooth(0.15f, 0.5f, s_R[ri].T));
            b.Skin(from, 0.03f, S(rig.Tail0, rig.PT0, rig.PT1), S(rig.Tail1, rig.PT1, rig.PT2), S(rig.Tail2, rig.PT2, rig.PT3), S(rig.Tail3, rig.PT3, rig.PTEnd));

            // ---- her look, in its picked colour
            if (look != null && look.Id != null && look.Id != "dog:none") Look(b, rig, AvatarCatalogue.Key(look.Id), AvatarColors.Palette(look.Color), np, skull);

            // design units onto the rig
            b.Transform(0, Vector3.zero, Vector3.zero, rig.K);
        }

        // ---------------------------------------------------------------- her looks

        /// <summary>The ten looks and the new-save buckle collar: neck things hug the neck path, hats sit on the skull between the ears.</summary>
        static void Look(Build12 b, Rig rig, string key, Color c, Vector3[] np, Vector3 skull)
        {
            float cx = rig.Cx;
            Vector3 X(float x, float y, float z) { return new Vector3(cx + x, y, z); }
            const float ct = 0.45f;   // r4: mid-neck on the longer neck path
            Vector3 cc = Kit12.Curve(np, ct);
            Vector3 axis = (Kit12.Curve(np, ct + 0.02f) - Kit12.Curve(np, ct - 0.02f)).normalized;
            float nrs = Mathf.Lerp(0.11f, 0.082f, ct) * 1.04f, nru = Mathf.Lerp(0.17f, 0.1f, ct) * 1.04f;   // r4: the neck's radii there
            if (People38.Dog) Neck38(cx, ref cc, ref axis, ref nrs, ref nru);   // PEOPLE38
            Vector3 fwd = Vector3.Cross(Vector3.right, axis).normalized;   // toward her throat (down and forward)
            if (fwd.y > 0f) fwd = -fwd;
            Vector3 throat = cc + fwd * nru;
            Color dk = AvatarColors.Shade(c, 0.3f), lt = AvatarColors.Tint(c, 0.45f);
            Mat12 metal = Mat12.Metal(Hex("#dfe2ea"));
            int from = b.Count;
            bool neck = true;
            switch (key)
            {
                case "buckle":
                {
                    // the new-save collar: a purple band, a silver buckle at the side, a round silver tag at the throat
                    Kit12.Torus(b, s_Tmp, cc, axis, Vector3.right, nrs + 0.012f, nru + 0.012f, 0.012f, 0.024f, Mat12.Leather(c), 44, 8);
                    Vector3 sideP = cc + Vector3.right * (nrs + 0.026f);
                    Kit12.Torus(b, s_Tmp, sideP, Vector3.right, axis, 0.022f, 0.016f, 0.004f, 0.004f, metal, 20, 6);
                    s_R.Clear();
                    Kit12.Path(s_R, new[] { sideP - axis * 0.014f, sideP + axis * 0.014f }, 3, Vector3.forward, t => new Vector2(0.003f, 0.003f), metal, true, true);
                    Kit12.Sweep(b, s_R, 6);
                    Kit12.Torus(b, s_Tmp, throat + fwd * 0.014f, Vector3.right, axis, 0.008f, 0.008f, 0.0035f, 0.0035f, metal, 12, 6);
                    s_R.Clear();
                    Kit12.Ellipsoid(s_R, throat + fwd * 0.04f, Vector3.Cross(axis, Vector3.right).normalized, Vector3.right, 0.004f, 0.022f, 0.022f, metal, 8);
                    Kit12.Sweep(b, s_R, 16);
                    break;
                }
                case "collar":
                {
                    // spiked: a dark band with silver spikes all round
                    Kit12.Torus(b, s_Tmp, cc, axis, Vector3.right, nrs + 0.014f, nru + 0.014f, 0.014f, 0.03f, Mat12.Leather(c), 44, 8);
                    for (int i = 0; i < 10; i++)
                    {
                        float a = i / 10f * Mathf.PI * 2f;
                        Vector3 dir = (Vector3.right * Mathf.Cos(a) + fwd * Mathf.Sin(a)).normalized;
                        Vector3 pb = cc + Vector3.right * Mathf.Cos(a) * (nrs + 0.026f) + fwd * Mathf.Sin(a) * (nru + 0.026f);
                        s_R.Clear();
                        Kit12.Path(s_R, new[] { pb, pb + dir * 0.04f }, 4, axis, t => new Vector2(Mathf.Lerp(0.013f, 0.002f, t), Mathf.Lerp(0.013f, 0.002f, t)), metal, true, true, 1f, null, 2);
                        Kit12.Sweep(b, s_R, 8);
                    }
                    break;
                }
                case "bandana":
                {
                    Kit12.Torus(b, s_Tmp, cc, axis, Vector3.right, nrs + 0.012f, nru + 0.012f, 0.012f, 0.03f, Mat12.Cloth(c), 44, 8);
                    // the triangle hangs on her chest, three white dots on it
                    Vector3 top = throat + fwd * 0.01f, down = (Vector3.down + fwd * 0.3f).normalized;
                    Vector3 face = Vector3.Cross(Vector3.right, down).normalized; if (Vector3.Dot(face, fwd) < 0f) face = -face;
                    s_R.Clear();
                    for (int i = 0; i <= 8; i++)
                    {
                        float t = i / 8f;
                        s_R.Add(new Ring { C = top + down * 0.13f * t, S = Vector3.right, U = face, Rs = Mathf.Lerp(0.09f, 0.005f, t), Ru = 0.006f, E = 1f, T = t, M = Mat12.Cloth(c) });
                    }
                    Kit12.Cap(s_R, s_R.Count - 1, false, 2);
                    Kit12.Sweep(b, s_R, 12);
                    Color dot = Hex("#fff3f5");
                    Vector3[] dp = { top + down * 0.075f, top + down * 0.035f + Vector3.right * 0.035f, top + down * 0.035f - Vector3.right * 0.035f };
                    foreach (Vector3 d in dp) { s_R.Clear(); Kit12.Ellipsoid(s_R, d + face * 0.007f, face, Vector3.right, 0.002f, 0.011f, 0.011f, Mat12.Cloth(dot), 6); Kit12.Sweep(b, s_R, 10); }
                    break;
                }
                case "bowtie":
                {
                    Kit12.Torus(b, s_Tmp, cc, axis, Vector3.right, nrs + 0.008f, nru + 0.008f, 0.007f, 0.014f, Mat12.Cloth(dk), 40, 8);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        s_R.Clear();
                        Kit12.Ellipsoid(s_R, throat + fwd * 0.03f + Vector3.right * s * 0.045f, (Vector3.right * s + fwd * 0.1f).normalized, axis, 0.045f, 0.035f, 0.018f, Mat12.Cloth(c), 9);
                        Kit12.Sweep(b, s_R, 16);
                    }
                    s_R.Clear();
                    Kit12.Ellipsoid(s_R, throat + fwd * 0.04f, fwd, Vector3.right, 0.018f, 0.02f, 0.022f, Mat12.Cloth(dk), 7);
                    Kit12.Sweep(b, s_R, 12);
                    break;
                }
                case "scarf":
                {
                    Kit12.Torus(b, s_Tmp, cc, axis, Vector3.right, nrs + 0.022f, nru + 0.022f, 0.024f, 0.05f, Mat12.Knitted(c), 44, 10);
                    Kit12.Torus(b, s_Tmp, cc + axis * 0.012f, axis, Vector3.right, nrs + 0.026f, nru + 0.026f, 0.022f, 0.012f, Mat12.Knitted(AvatarColors.Contrast(c)), 44, 8);
                    s_R.Clear();
                    Vector3 st = throat + fwd * 0.03f + Vector3.right * 0.04f;
                    Kit12.Path(s_R, new[] { st, st + Vector3.down * 0.08f + fwd * 0.02f, st + Vector3.down * 0.16f + fwd * 0.01f }, 8, fwd, t => new Vector2(0.032f, 0.01f), Mat12.Knitted(c), true, true, 0.7f, null, 2);
                    Kit12.Sweep(b, s_R, 12);
                    break;
                }
                case "flowers":
                {
                    for (int i = 0; i < 9; i++)
                    {
                        float a = i / 9f * Mathf.PI * 2f;
                        Vector3 dir = (Vector3.right * Mathf.Cos(a) + fwd * Mathf.Sin(a)).normalized;
                        Vector3 pc = cc + Vector3.right * Mathf.Cos(a) * (nrs + (People38.Dog ? 0.042f : 0.02f)) + fwd * Mathf.Sin(a) * (nru + (People38.Dog ? 0.042f : 0.02f));
                        for (int k = 0; k < 5; k++)
                        {
                            float pa = k / 5f * Mathf.PI * 2f;
                            Vector3 pd = axis * Mathf.Cos(pa) + Vector3.Cross(dir, axis).normalized * Mathf.Sin(pa);
                            s_R.Clear();
                            Kit12.Ellipsoid(s_R, pc + pd * 0.018f, pd, dir, 0.018f, 0.013f, 0.006f, Mat12.Cloth(k % 2 == 0 ? c : lt), 6);
                            Kit12.Sweep(b, s_R, 8);
                        }
                        s_R.Clear();
                        Kit12.Ellipsoid(s_R, pc + dir * 0.006f, dir, axis, 0.006f, 0.01f, 0.01f, Mat12.Cloth(Hex("#ffd34e")), 6);
                        Kit12.Sweep(b, s_R, 8);
                    }
                    break;
                }
                case "redbow":
                {
                    // 12X.2: a red collar with a big bow at her throat and two ribbon tails
                    Kit12.Torus(b, s_Tmp, cc, axis, Vector3.right, nrs + 0.012f, nru + 0.012f, 0.011f, 0.022f, Mat12.Cloth(c), 44, 8);
                    Vector3 down = (Vector3.down + fwd * 0.3f).normalized;
                    for (int s = -1; s <= 1; s += 2)
                    {
                        s_R.Clear();
                        Kit12.Ellipsoid(s_R, throat + fwd * 0.035f + Vector3.right * s * 0.055f, (Vector3.right * s + fwd * 0.1f).normalized, axis, 0.058f, 0.045f, 0.02f, Mat12.Cloth(c), 9);
                        Kit12.Sweep(b, s_R, 16);
                        s_R.Clear();
                        Kit12.Path(s_R, new[] { throat + fwd * 0.04f, throat + fwd * 0.04f + down * 0.05f + Vector3.right * s * 0.02f, throat + fwd * 0.04f + down * 0.1f + Vector3.right * s * 0.035f }, 6, Vector3.right, t => new Vector2(Mathf.Lerp(0.014f, 0.022f, t), 0.006f), Mat12.Cloth(dk), true, true, 1f, null, 2);
                        Kit12.Sweep(b, s_R, 10);
                    }
                    s_R.Clear();
                    Kit12.Ellipsoid(s_R, throat + fwd * 0.05f, fwd, Vector3.right, 0.02f, 0.024f, 0.026f, Mat12.Cloth(dk), 7);
                    Kit12.Sweep(b, s_R, 12);
                    break;
                }
                case "jingle":
                {
                    // 12X.2: a collar with five little gold bells hanging at the front and a bigger one at the throat
                    Mat12 gold = Mat12.Metal(Hex("#ffc533"));
                    Kit12.Torus(b, s_Tmp, cc, axis, Vector3.right, nrs + 0.012f, nru + 0.012f, 0.011f, 0.022f, Mat12.Leather(c), 44, 8);
                    for (int i = 0; i < 5; i++)
                    {
                        float a = Mathf.Lerp(0.18f, 0.82f, i / 4f) * Mathf.PI;
                        Vector3 dir = (Vector3.right * Mathf.Cos(a) + fwd * Mathf.Sin(a)).normalized;
                        Vector3 pb = cc + Vector3.right * Mathf.Cos(a) * (nrs + 0.03f) + fwd * Mathf.Sin(a) * (nru + 0.03f) - axis * 0.012f;
                        s_R.Clear();
                        Kit12.Ellipsoid(s_R, pb, dir, axis, i == 2 ? 0.032f : 0.022f, i == 2 ? 0.032f : 0.022f, i == 2 ? 0.032f : 0.022f, gold, 9);
                        Kit12.Sweep(b, s_R, 14);
                        s_R.Clear();
                        Kit12.Ellipsoid(s_R, pb + dir * (i == 2 ? 0.026f : 0.018f) - axis * 0.004f, dir, axis, 0.003f, i == 2 ? 0.02f : 0.014f, 0.003f, Mat12.Gloss(Hex("#3a2a1a"), 0.4f), 5);
                        Kit12.Sweep(b, s_R, 8);
                    }
                    break;
                }
                case "sweater":
                {
                    // 12X.2: a knitted sweater over her chest and back (the body's own path, a little larger), a rolled collar, a ribbed hem and two stripes, in the picked colour
                    if (s_Bp == null) { neck = false; break; }
                    const float t0 = 0.05f, t1 = 0.62f;
                    var pts = new Vector3[6];
                    for (int i = 0; i < 6; i++) pts[i] = Kit12.Curve(s_Bp, Mathf.Lerp(t0, t1, i / 5f));
                    Mat12 knit = Mat12.Knitted(c), rib = Mat12.Knitted(AvatarColors.Contrast(c)), cream = Mat12.Knitted(Hex("#fbf8f2"));
                    s_R.Clear();
                    Kit12.Path(s_R, pts, 24, Vector3.right, t => { float gt = Mathf.Lerp(t0, t1, t); return new Vector2(Kit12.Key(s_Bt, s_Brs, gt) * 1.1f + 0.01f, Kit12.Key(s_Bt, s_Bru, gt) * 1.07f + 0.01f); }, knit, false, false, 1f, new[] { 0.06f, 0.16f, 0.2f, 0.94f }, 2);
                    for (int i = 0; i < s_R.Count; i++)
                    {
                        Ring g = s_R[i];
                        if (g.T < 0.06f || g.T > 0.94f) g.M = rib;
                        else if ((g.T > 0.16f && g.T < 0.2f)) g.M = cream;
                        s_R[i] = g;
                    }
                    int sf = Kit12.Sweep(b, s_R, 28);
                    b.Skin(sf, 0.06f, S(rig.Pelvis, rig.PPelvis, rig.PBack), S(rig.Back, rig.PBack, rig.PNeck));
                    return;
                }
                default:
                    neck = false;
                    break;
            }
            if (neck)
            {
                b.Skin(from, 0.05f, S(rig.Back, rig.PBack, rig.PNeck), S(rig.Neck, rig.PNeck, rig.PHead), S(rig.Head, rig.PHead, rig.PHeadEnd));
                return;
            }
            // hats and the like, on the skull between the ears
            Vector3 crown = skull + new Vector3(0f, 0.1f, 0.0f);
            switch (key)
            {
                case "beanie":
                {
                    s_R.Clear();
                    Kit12.Ellipsoid(s_R, crown + new Vector3(0f, -0.01f, 0.01f), Vector3.up, Vector3.right, 0.07f, 0.1f, 0.11f, Mat12.Knitted(c), 12);
                    int bf = Kit12.Sweep(b, s_R, 28);
                    for (int i = bf; i < b.Count; i++) if (b.P[i].y < crown.y - 0.02f) { Vector3 q = b.P[i]; q.y = crown.y - 0.02f; b.P[i] = q; }
                    Kit12.Torus(b, s_Tmp, crown + new Vector3(0f, -0.02f, 0.01f), Vector3.up, Vector3.right, 0.1f, 0.11f, 0.014f, 0.02f, Mat12.Knitted(Hex("#f98bb0")), 32, 8);
                    s_R.Clear();
                    Kit12.Ellipsoid(s_R, crown + new Vector3(0f, 0.075f, 0.01f), Vector3.up, Vector3.right, 0.034f, 0.036f, 0.036f, Mat12.Knitted(lt), 9);
                    Kit12.Sweep(b, s_R, 14, (ri, a, cs, sn) => 1f + 0.12f * Mathf.Sin(a * 6.2831853f * 7f) * Mathf.Sin(s_R[ri].T * 9f));
                    break;
                }
                case "partyhat":
                {
                    Vector3 basep = crown + new Vector3(0f, -0.005f, 0.02f), dir = new Vector3(0f, 1f, -0.25f).normalized;
                    s_R.Clear();
                    Kit12.Path(s_R, new[] { basep, basep + dir * 0.17f }, 8, Vector3.right, t => new Vector2(Mathf.Lerp(0.055f, 0.006f, t), Mathf.Lerp(0.055f, 0.006f, t)), Mat12.Cloth(c, 2), true, true, 1f, null, 3);
                    Kit12.Sweep(b, s_R, 22);
                    s_R.Clear();
                    Kit12.Ellipsoid(s_R, basep + dir * 0.18f, Vector3.up, Vector3.right, 0.02f, 0.022f, 0.022f, Mat12.Cloth(lt), 8);
                    Kit12.Sweep(b, s_R, 12, (ri, a, cs, sn) => 1f + 0.15f * Mathf.Sin(a * 6.2831853f * 6f) * Mathf.Sin(s_R[ri].T * 9f));
                    break;
                }
                case "crown":
                {
                    Mat12 gold = Mat12.Metal(c);
                    Kit12.Torus(b, s_Tmp, crown + new Vector3(0f, -0.005f, 0.03f), Vector3.up, Vector3.right, 0.075f, 0.075f, 0.006f, 0.02f, gold, 32, 6);
                    for (int i = 0; i < 6; i++)
                    {
                        float a = i / 6f * Mathf.PI * 2f;
                        Vector3 pb = crown + new Vector3(Mathf.Cos(a) * 0.075f, 0.01f, 0.03f + Mathf.Sin(a) * 0.075f);
                        s_R.Clear();
                        Kit12.Path(s_R, new[] { pb, pb + Vector3.up * 0.045f }, 4, Vector3.right, t => new Vector2(Mathf.Lerp(0.014f, 0.002f, t), Mathf.Lerp(0.008f, 0.002f, t)), gold, false, true, 1f, null, 2);
                        Kit12.Sweep(b, s_R, 8);
                    }
                    break;
                }
                case "antlers":
                {
                    // 12X.2: a little antlers headband between her ears: a thin band and two antlers (a beam and two tines each) in the picked colour
                    Kit12.Torus(b, s_Tmp, crown + new Vector3(0f, -0.045f, 0.02f), Vector3.up, Vector3.right, 0.088f, 0.1f, 0.008f, 0.012f, Mat12.Cloth(dk), 32, 6);
                    Mat12 ant = Mat12.Cloth(c, 0, 0.3f);
                    for (int sd = -1; sd <= 1; sd += 2)
                    {
                        Vector3 b0 = crown + new Vector3(sd * 0.05f, -0.03f, 0.03f);
                        Vector3 dir = new Vector3(sd * 0.4f, 1f, 0.1f).normalized;
                        s_R.Clear();
                        Kit12.Path(s_R, new[] { b0, b0 + dir * 0.14f + new Vector3(sd * 0.02f, 0f, 0f), b0 + dir * 0.27f + new Vector3(sd * 0.06f, 0f, -0.02f) }, 6, Vector3.forward, t => new Vector2(Mathf.Lerp(0.02f, 0.008f, t), Mathf.Lerp(0.02f, 0.008f, t)), ant, true, true, 1f, null, 2);
                        Kit12.Sweep(b, s_R, 8);
                        for (int k = 0; k < 2; k++)
                        {
                            Vector3 tb = b0 + dir * (k == 0 ? 0.1f : 0.18f) + new Vector3(sd * (k == 0 ? 0.012f : 0.032f), 0f, 0f);
                            Vector3 td = (dir + new Vector3(sd * 0.8f, 0.1f, k == 0 ? 0.7f : -0.5f)).normalized;
                            s_R.Clear();
                            Kit12.Path(s_R, new[] { tb, tb + td * 0.1f }, 4, Vector3.forward, t => new Vector2(Mathf.Lerp(0.013f, 0.005f, t), Mathf.Lerp(0.013f, 0.005f, t)), ant, true, true, 1f, null, 2);
                            Kit12.Sweep(b, s_R, 8);
                        }
                    }
                    break;
                }
                case "shades":
                {
                    Mat12 lens = Mat12.Gloss(Hex("#14121c"), 0.9f), frame = Mat12.Gloss(c, 0.5f);
                    Vector3[] eyes = new Vector3[2];
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Vector3 dir = new Vector3(s * 0.45f, 0.3f, -0.84f).normalized;
                        Vector3 ec = skull + Vector3.Scale(dir, new Vector3(0.095f, 0.098f, 0.125f)) + dir * 0.016f;
                        if (People38.Dog) ec = new Vector3(cx + s * DogData38.Eye.x, DogData38.Eye.y, DogData38.Eye.z) + dir * 0.03f;   // PEOPLE38
                        eyes[(s + 1) / 2] = ec;
                        s_R.Clear();
                        Kit12.Ellipsoid(s_R, ec, dir, Vector3.up, 0.006f, 0.036f, 0.03f, lens, 7);
                        Kit12.Sweep(b, s_R, 18);
                        Vector3 ear = skull + new Vector3(s * (People38.Dog ? 0.14f : 0.1f), 0.03f, 0.04f);   // PEOPLE38
                        s_R.Clear();
                        Kit12.Path(s_R, new[] { ec + new Vector3(s * 0.035f, 0f, 0.005f), ear }, 4, Vector3.up, t => new Vector2(0.004f, 0.004f), frame, true, true);
                        Kit12.Sweep(b, s_R, 6);
                    }
                    s_R.Clear();
                    Kit12.Path(s_R, new[] { eyes[0] + new Vector3(0.03f, 0.005f, 0f), (eyes[0] + eyes[1]) * 0.5f + new Vector3(0f, 0.012f, -0.012f), eyes[1] + new Vector3(-0.03f, 0.005f, 0f) }, 6, Vector3.forward, t => new Vector2(0.005f, 0.005f), frame, true, true);
                    Kit12.Sweep(b, s_R, 6);
                    break;
                }
                case "phones":
                {
                    Mat12 band = Mat12.Shiny(c), cup = Mat12.Shiny(Hex("#26274f")), pad = Mat12.Cloth(lt);
                    var pts = new Vector3[9];
                    for (int i = 0; i < 9; i++)
                    {
                        float a = Mathf.Lerp(-1f, 1f, i / 8f) * Mathf.PI * 0.5f;
                        pts[i] = skull + new Vector3(Mathf.Sin(a) * 0.115f, Mathf.Cos(a) * 0.12f - 0.01f, -0.005f);
                    }
                    s_R.Clear();
                    Kit12.Path(s_R, pts, 18, Vector3.forward, t => new Vector2(0.014f, 0.008f), band, true, true, 0.8f, null, 2);
                    Kit12.Sweep(b, s_R, 10);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Vector3 cp = skull + new Vector3(s * 0.11f, -0.02f, -0.005f);
                        s_R.Clear();
                        Kit12.Path(s_R, new[] { cp - Vector3.right * s * 0.012f, cp + Vector3.right * s * 0.02f }, 3, Vector3.forward, t => new Vector2(0.042f, 0.046f), cup, true, true, 0.8f, null, 3);
                        Kit12.Sweep(b, s_R, 20);
                        Kit12.Torus(b, s_Tmp, cp - Vector3.right * s * 0.012f, Vector3.right, Vector3.forward, 0.032f, 0.036f, 0.009f, 0.008f, pad, 20, 6);
                    }
                    break;
                }
            }
            if (People38.Dog && key != "shades") b.Transform(from, skull, skull, Head38);   // PEOPLE38
            if (b.Count > from) b.Rigid(from, rig.Head);
        }

        /// <summary>One eye on the skull ellipsoid (centre, radii): a dark brown lens with a warm lower crescent, a pupil, a catch-light up and to her right on both eyes, and a blink delta.</summary>
        static void DogEye(Build12 b, Vector3 skull, Vector3 rad, int s, float cx)
        {
            Vector3 dir = new Vector3(s * 0.45f, 0.3f, -0.84f).normalized;
            Vector3 c = skull + Vector3.Scale(dir, new Vector3(rad.x, rad.y, rad.z));
            Vector3 n = new Vector3(dir.x / (rad.x * rad.x), dir.y / (rad.y * rad.y), dir.z / (rad.z * rad.z)).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, n).normalized, up = Vector3.Cross(n, right).normalized;
            Color iris = Hex("#3d2010"), warm = Hex("#7a4422"), pupil = Hex("#090605"), rim = Hex("#120c0a");
            int from = b.Count;
            const int R = 6, Sg = 22;
            float rx = 0.026f, ry = 0.024f;
            Disc(b, c, n, right, up, rx, ry, 0.002f, 0.004f, Mat12.Gloss(iris, 0.92f), R, Sg, (f, ly) =>
            {
                Color col = Color.Lerp(iris, warm, Kit12.Smooth(-0.1f, -0.8f, ly) * 0.7f);
                col = Color.Lerp(col, pupil, 1f - Kit12.Smooth(0.34f, 0.48f, f));
                col = Color.Lerp(col, rim, Kit12.Smooth(0.86f, 1f, f) * 0.8f);
                return col;
            });
            Disc(b, c + right * 0.007f + up * 0.008f, n, right, up, 0.0075f, 0.008f, 0.0068f, 0f, Mat12.Glow(Color.white), 2, 12, null);
            Disc(b, c - right * 0.006f - up * 0.008f, n, right, up, 0.0035f, 0.0035f, 0.006f, 0f, Mat12.Glow(Color.white), 2, 8, null);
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
