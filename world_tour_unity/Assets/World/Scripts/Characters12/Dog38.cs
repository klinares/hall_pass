using System.Collections.Generic;
using UnityEngine;
using WorldTour.Core.Meta;
using WorldTour.World.Wardrobe;

namespace WorldTour.World.Characters12
{
    /// <summary>
    /// PEOPLE38: Bellatrix as one sculpted shepherd. Her body, head, ears, legs and tail are a single closed skin (DogData38, made offline by our own sculpt:
    /// blended volumes turned into triangles), skinned to the same Dog12 bones. Eyes, nose and tongue are separate small pieces in the same mesh, so the Blink and
    /// Pant shapes and the one draw call are as before. Her coat's colours are mixed here, so DogCoat36 still sets the black. Off: People38.Dog = false (the old dog).
    /// </summary>
    public static partial class Dog12
    {
        const float Head38 = 1.12f;   // the things worn on her head, a little larger round her larger skull
        static readonly int[] s_Slots38 = new int[20];

        static int Short38(byte[] d, int at) { return (short)(d[at] | (d[at + 1] << 8)); }

        static void Build38(Build12 b, Rig rig, AvatarPick look)
        {
            float cx = rig.Cx;
            Vector3 X(float x, float y, float z) { return new Vector3(cx + x, y, z); }
            Skin38(b, rig);

            Vector3 skull = X(0, 1.045f, -0.62f);
            int from = b.Count;
            for (int s = -1; s <= 1; s += 2) Eye38(b, s, cx);
            // the nose: a soft black button at the end of the muzzle, two nostrils
            s_R.Clear();
            Kit12.Ellipsoid(s_R, X(0, 0.999f, DogData38.NoseZ + 0.016f), new Vector3(0f, -0.1f, -1f), Vector3.right, 0.033f, 0.044f, 0.033f, Mat12.Gloss(Hex("#0c0a0d"), 0.62f), 10, 0.85f);
            Kit12.Sweep(b, s_R, 16);
            for (int s = -1; s <= 1; s += 2)
            {
                s_R.Clear();
                Kit12.Ellipsoid(s_R, X(s * 0.018f, 0.996f, DogData38.NoseZ - 0.013f), new Vector3(s * 0.4f, 0f, -1f), Vector3.right, 0.006f, 0.009f, 0.007f, Mat12.Gloss(Hex("#000000"), 0.1f), 5);
                Kit12.Sweep(b, s_R, 8);
            }
            // the tongue, out over the front of the lower jaw; it moves with her panting
            int tongue = b.Count;
            s_R.Clear();
            Kit12.Path(s_R, new[] { X(0, 0.905f, -0.79f), X(0, 0.897f, -0.872f), X(0, 0.868f, -0.902f), X(0, 0.836f, -0.898f) }, 11, Vector3.right,
                t => new Vector2(Mathf.Lerp(0.027f, 0.030f, t), Mathf.Lerp(0.007f, 0.009f, t)), Mat12.Gloss(Hex("#e8798a"), 0.45f), true, true, 1f, null, 3);
            Kit12.Sweep(b, s_R, 12, null, (int r, float a, Vector3 p, ref Mat12 m) => { if (Mathf.Abs(Mathf.Cos(a * 6.2831853f)) < 0.08f && Mathf.Sin(a * 6.2831853f) < 0f) m.C = Hex("#cf5f72"); });
            for (int i = tongue; i < b.Count; i++) b.Pant[i] = new Vector3(0f, -0.018f, 0.004f);
            b.HasPant = true;
            b.Rigid(from, rig.Head);

            // her look sits on the new shape: the sweater follows the new chest and belly, neck things the new neck, head things the new skull
            var bp = new Vector3[DogData38.Body.Length];
            var brs = new float[bp.Length]; var bru = new float[bp.Length];
            for (int i = 0; i < bp.Length; i++)
            {
                bp[i] = X(0, DogData38.Body[i].y, DogData38.Body[i].z);
                brs[i] = (DogData38.BodyW[i] + 0.016f) / 1.1f; bru[i] = (DogData38.BodyH[i] + 0.014f) / 1.07f;   // Look adds 10 % / 7 % and 0.01
            }
            s_Bp = bp; s_Bt = new[] { 0f, 1f / 6f, 2f / 6f, 3f / 6f, 4f / 6f, 5f / 6f, 1f }; s_Brs = brs; s_Bru = bru;
            Vector3 n0 = X(DogData38.NeckC.x, DogData38.NeckC.y, DogData38.NeckC.z);
            Vector3[] np = { n0 - DogData38.NeckAxis * 0.1f, n0 + DogData38.NeckAxis * 0.1f };
            if (look != null && look.Id != null && look.Id != "dog:none") Look(b, rig, AvatarCatalogue.Key(look.Id), AvatarColors.Palette(look.Color), np, skull);

            b.Transform(0, Vector3.zero, Vector3.zero, rig.K);
        }

        /// <summary>The neck things' ring on the sculpted neck: centre, direction and radii measured on the skin (ruff included).</summary>
        static void Neck38(float cx, ref Vector3 centre, ref Vector3 axis, ref float rs, ref float ru)
        {
            centre = DogData38.NeckC + new Vector3(cx, 0f, 0f); axis = DogData38.NeckAxis; rs = DogData38.NeckRs; ru = DogData38.NeckRu;
        }

        static void Skin38(Build12 b, Rig rig)
        {
            byte[] d = DogData38.Data;
            int n = DogData38.Verts, tris = DogData38.Tris;
            int pos = 0, nrm = n * 6, fac = n * 9, bones = n * 18, wts = n * 21, idx = n * 24;
            var slot = s_Slots38;
            slot[0] = rig.Pelvis; slot[1] = rig.Back; slot[2] = rig.Neck; slot[3] = rig.Head;
            slot[4] = rig.Tail0; slot[5] = rig.Tail1; slot[6] = rig.Tail2; slot[7] = rig.Tail3;
            for (int l = 0; l < 4; l++) for (int k = 0; k < 3; k++) slot[8 + l * 3 + k] = rig.Leg[l][k];
            Color black = DogCoat36.Colour;
            Mat12 fur = Mat12.Fur(black, DogCoat36.Rim);
            fur.Smooth = 0.17f;   // a soft coat
            int first = b.Count;
            float cx = rig.Cx;
            for (int i = 0; i < n; i++)
            {
                var p = new Vector3(Short38(d, pos + i * 6), Short38(d, pos + i * 6 + 2), Short38(d, pos + i * 6 + 4)) / 20000f;
                var nn = new Vector3((sbyte)d[nrm + i * 3], (sbyte)d[nrm + i * 3 + 1], (sbyte)d[nrm + i * 3 + 2]).normalized;
                int f = fac + i * 9;
                float tan = d[f] / 255f, pad = d[f + 1] / 255f, under = d[f + 2] / 255f, muzzle = d[f + 3] / 255f, ring = d[f + 4] / 255f, mouth = d[f + 5] / 255f, inner = d[f + 6] / 255f;
                float shade = (d[f + 7] - 128) / 127f, pant = d[f + 8] / 255f;
                Color c = black;
                c = Color.Lerp(c, new Color(0.17f, 0.125f, 0.105f), under * 0.8f);
                c = Color.Lerp(c, new Color(0.13f, 0.10f, 0.095f), muzzle * 0.8f);
                c = Color.Lerp(c, new Color(0.19f, 0.14f, 0.12f), ring * 0.85f);
                c = Color.Lerp(c, Tan, tan);
                float k1 = 1f + 0.55f * shade, k0 = 0.016f * shade;
                c = new Color(Mathf.Clamp01(c.r * k1 + k0), Mathf.Clamp01(c.g * k1 + k0), Mathf.Clamp01(c.b * k1 + k0), 1f);
                c = Color.Lerp(c, new Color(0.20f, 0.135f, 0.14f), inner);
                c = Color.Lerp(c, new Color(0.23f, 0.09f, 0.11f), mouth);
                c = Color.Lerp(c, new Color(0.16f, 0.12f, 0.12f), pad);
                int v = b.Add(new Vector3(cx + p.x, p.y, p.z), nn, fur.With(c), new Vector2(p.z + p.x * 0.7f, p.y + p.x * 0.7f));
                if (pant > 0f) b.Pant[v] = new Vector3(0f, -0.018f, 0.004f) * pant;
                int bo = bones + i * 3, wo = wts + i * 3;
                b.SetWeights(v, slot[d[bo]], d[wo] / 255f, slot[d[bo + 1]], d[wo + 1] / 255f, slot[d[bo + 2]], d[wo + 2] / 255f);
            }
            for (int t = 0; t < tris; t++)
            {
                int o = idx + t * 6;
                int i0 = first + (d[o] | (d[o + 1] << 8)), i1 = first + (d[o + 2] | (d[o + 3] << 8)), i2 = first + (d[o + 4] | (d[o + 5] << 8));
                b.TriFacing(i0, i1, i2, b.N[i0] + b.N[i1] + b.N[i2]);
            }
        }

        /// <summary>A friendly amber eye where the sculpt's ray from inside the skull leaves the coat: big pupil, two catch-lights, a blink.</summary>
        static void Eye38(Build12 b, int s, float cx)
        {
            Vector3 c = new Vector3(cx + s * DogData38.Eye.x, DogData38.Eye.y, DogData38.Eye.z);
            Vector3 n = new Vector3(s * DogData38.EyeN.x, DogData38.EyeN.y, DogData38.EyeN.z).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, n).normalized, up = Vector3.Cross(n, right).normalized;
            Color iris = Hex("#5c3010"), warm = Hex("#ad6b24"), pupil = Hex("#090605"), rim = Hex("#0d0807");
            int from = b.Count;
            const float rx = 0.026f, ry = 0.022f;
            Disc(b, c, n, right, up, rx, ry, 0f, 0.009f, Mat12.Gloss(iris, 0.9f), 6, 20, (f, ly) =>
            {
                Color col = Color.Lerp(iris, warm, Kit12.Smooth(-0.1f, -0.8f, ly));
                if (f < 0.5f) col = pupil;
                if (f > 0.84f) col = rim;
                return col;
            });
            Disc(b, c + right * 0.008f + up * 0.008f, n, right, up, 0.0065f, 0.0065f, 0.0105f, 0.001f, Mat12.Glow(Color.white), 2, 10, null);
            Disc(b, c - right * 0.006f - up * 0.007f, n, right, up, 0.003f, 0.003f, 0.0095f, 0f, Mat12.Glow(Color.white), 2, 8, null);
            float yc = -ry * 0.2f;
            for (int i = from; i < b.Count; i++)
            {
                float ly = Vector3.Dot(b.P[i] - c, up);
                b.Blink[i] = up * ((yc + ly * 0.08f) - ly);
            }
            b.HasBlink = true;
        }
    }
}
