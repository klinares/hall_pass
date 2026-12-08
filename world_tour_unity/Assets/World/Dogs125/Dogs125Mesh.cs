using System.Collections.Generic;
using UnityEngine;
using WorldTour.World.Characters12;

namespace WorldTour.World.Dogs125
{
    /// <summary>A built dog mesh (shared by every dog of the look) and where its bones sit. Metres, nose along +z, feet on y = 0.</summary>
    public sealed class Dog125Model
    {
        public const int BRoot = 0, BBody = 1, BHead = 2, BTail0 = 3, BTail1 = 4, BFL = 5, BFR = 6, BBL = 7, BBR = 8, BoneCount = 9;
        public DogLook Look;
        public Mesh Mesh;
        /// <summary>Bone pivots in model space, by bone index.</summary>
        public readonly Vector3[] Pivot = new Vector3[BoneCount];
        public float BodyY, Length, Belly, HeadY;
        public Vector3 Neck, Head, Collar;
        public Matrix4x4[] Bind;
        public int Vertices;
    }

    /// <summary>
    /// Stage 12.5 (DOGS): builds a dog look into a skinned mesh with Bellatrix's pipeline (Build12 buffers, Kit12 ring sweeps, Mat12 surfaces, skinned to a nine-bone rig by distance to bone
    /// segments, like Dog12). Body, chest ruff, neck, head with muzzle, nose, eyes and ears, four legs with paws, the tail, and the look's extras (poodle poms, beards, brows). One
    /// skinned mesh per look, built once and shared. Friendly faces: big dark eyes with a catch-light, a pink tongue.
    /// </summary>
    public static class Dogs125Mesh
    {
        static readonly List<Ring> R = new List<Ring>(96);
        static Color Hex(string h) { Color c; ColorUtility.TryParseHtmlString(h, out c); return c; }

        // ---- the coat

        const int PBody = 0, PHead = 1, PEar = 2, PLeg = 3, PTail = 4;

        sealed class Ctx
        {
            public DogLook L; public float H, Len, BD, BW, Yb; public Vector3 Hc; public float HR;
        }

        static float Hash(int x, int y, int z, int k)
        {
            unchecked { int h = x * 73856093 ^ y * 19349663 ^ z * 83492791 ^ k * 2654435; h ^= h >> 13; h *= 1274126177; h ^= h >> 16; return (h & 0xffff) / 65535f; }
        }

        static bool Spot(Vector3 p, float cell, float r)
        {
            Vector3 q = p / cell;
            int ix = Mathf.FloorToInt(q.x), iy = Mathf.FloorToInt(q.y), iz = Mathf.FloorToInt(q.z);
            for (int dx = -1; dx <= 1; dx++)
                for (int dy = -1; dy <= 1; dy++)
                    for (int dz = -1; dz <= 1; dz++)
                    {
                        int cx = ix + dx, cy = iy + dy, cz = iz + dz;
                        var c = new Vector3(cx + Hash(cx, cy, cz, 1) * 0.8f + 0.1f, cy + Hash(cx, cy, cz, 2) * 0.8f + 0.1f, cz + Hash(cx, cy, cz, 3) * 0.8f + 0.1f) * cell;
                        float rr = r * (0.55f + 0.9f * Hash(cx, cy, cz, 4));
                        if ((p - c).sqrMagnitude < rr * rr) return true;
                    }
            return false;
        }

        static Color Coat(Ctx c, Vector3 p, int part)
        {
            DogLook L = c.L;
            float H = c.H;
            Vector3 hp = p - c.Hc;
            switch (L.Pattern)
            {
                case DogLook.Coat.Golden:
                {
                    if (part == PEar) return L.EarC;
                    float under = part == PLeg ? Kit12.Smooth(c.Yb, 0.12f * H, p.y) * 0.7f : part == PHead ? Kit12.Smooth(c.Hc.z + 0.3f * c.HR, c.Hc.z + 1.5f * c.HR, p.z) * 0.55f : part == PTail ? Kit12.Smooth(c.Yb, c.Yb - 0.2f * H, p.y) * 0.6f : Kit12.Smooth(c.Yb, c.Yb - c.BD, p.y) * 0.75f;
                    return Color.Lerp(L.C1, L.C2, under);
                }
                case DogLook.Coat.Spots:
                {
                    if (part == PEar) return L.EarC;
                    if (part == PHead && hp.z > 0.55f * c.HR && hp.y < 0.05f * c.HR) return Color.Lerp(L.C1, new Color(0.85f, 0.8f, 0.78f), 0.4f);
                    float cell = (part == PLeg || part == PTail ? 0.085f : 0.13f) * H, r = (part == PHead ? 0.028f : part == PLeg || part == PTail ? 0.03f : 0.05f) * H;
                    return Spot(p, cell, r) ? L.C3 : L.C1;
                }
                case DogLook.Coat.Husky:
                {
                    if (part == PEar) return Color.Lerp(L.EarC, L.C1, 0.3f);
                    if (part == PHead)
                    {
                        bool white = (hp.z > 0.2f * c.HR && hp.y < 0.1f * c.HR) || hp.y < -0.45f * c.HR || (Mathf.Abs(hp.x) > 0.5f * c.HR && hp.y < 0.3f * c.HR && hp.z > -0.2f * c.HR && hp.y < 0.0f);
                        bool brow = Mathf.Abs(hp.x) > 0.12f * c.HR && Mathf.Abs(hp.x) < 0.42f * c.HR && hp.y > 0.28f * c.HR && hp.y < 0.52f * c.HR && hp.z > 0.3f * c.HR;
                        if (brow) return L.C2;
                        return white ? L.C2 : (hp.y > 0.2f * c.HR ? L.C3 : L.C1);
                    }
                    if (part == PLeg) return p.y < 0.55f * c.Yb ? L.C2 : L.C1;
                    if (part == PTail) return Color.Lerp(L.C1, L.C2, Kit12.Smooth(c.Yb + 0.2f * H, c.Yb - 0.1f * H, p.y) * 0.8f);
                    bool belly = p.y < c.Yb - 0.3f * c.BD, chest = p.z > 0.28f * c.Len && p.y < c.Yb + 0.35f * c.BD;
                    return belly || chest ? L.C2 : (p.y > c.Yb + 0.35f * c.BD ? L.C3 : L.C1);
                }
                case DogLook.Coat.Patches:
                {
                    if (part == PEar) return L.EarC;
                    bool white = (part == PLeg && p.y < 0.16f * H) || (part == PHead && ((hp.z > 0.45f * c.HR && hp.y < 0.0f) || (Mathf.Abs(hp.x) < 0.14f * c.HR && hp.z > 0.1f * c.HR && hp.y > -0.1f * c.HR))) || (part == PBody && p.z > 0.3f * c.Len && p.y < c.Yb + 0.1f * c.BD) || (part == PTail && p.z < -0.6f * c.Len && p.y > c.Yb + 0.2f * H);
                    if (white) return L.C2;
                    float n = Mathf.Sin(p.x * 21f / H * 0.6f + p.z * 14f / H * 0.6f) + Mathf.Sin(p.y * 17f / H * 0.6f - p.z * 9f / H * 0.6f + 1.3f);
                    return n > 0.9f ? L.C3 : L.C1;
                }
                case DogLook.Coat.Corgi:
                {
                    if (part == PEar) return L.EarC;
                    if (part == PLeg) return p.y < 0.42f * c.Yb ? L.C2 : L.C1;
                    if (part == PHead) return ((hp.z > 0.3f * c.HR && hp.y < -0.12f * c.HR) || (Mathf.Abs(hp.x) < 0.13f * c.HR && hp.z > 0.2f * c.HR && hp.y < 0.55f * c.HR) || hp.y < -0.5f * c.HR) ? L.C2 : L.C1;
                    if (part == PTail) return L.C1;
                    return (p.y < c.Yb - 0.3f * c.BD || (p.z > 0.25f * c.Len && p.y < c.Yb + 0.15f * c.BD)) ? L.C2 : L.C1;
                }
                case DogLook.Coat.Terrier:
                {
                    if (part == PEar) return L.EarC;
                    if (part == PHead) return (Mathf.Abs(hp.x) > 0.32f * c.HR && hp.y > -0.1f * c.HR && hp.z > -0.45f * c.HR && hp.z < 0.7f * c.HR && hp.y > 0.1f * c.HR - Mathf.Abs(hp.z) * 0.1f) ? L.C3 : L.C1;
                    if (part == PTail) return p.y > c.Yb + 0.3f * H ? L.C3 : L.C1;
                    if (part == PBody) { float e = (p.z * p.z) / (0.33f * c.Len * 0.33f * c.Len) + (Mathf.Max(0f, p.y - (c.Yb + 0.15f * c.BD)) * Mathf.Max(0f, p.y - (c.Yb + 0.15f * c.BD))) / (0.5f * c.BD * 0.5f * c.BD); if (p.y > c.Yb + 0.1f * c.BD && e < 1.1f) return L.C3; }
                    return L.C1;
                }
                case DogLook.Coat.Pup:
                {
                    if (part == PEar) return L.EarC;
                    if (part == PLeg) return p.y < 0.35f * c.Yb ? L.C2 : L.C1;
                    if (part == PHead) return ((hp.z > 0.5f * c.HR && hp.y < -0.05f * c.HR) || (Mathf.Abs(hp.x) < 0.14f * c.HR && hp.z > 0.15f * c.HR && hp.y > -0.2f * c.HR)) ? L.C2 : L.C1;
                    if (part == PBody) return (p.z > 0.3f * c.Len && p.y < c.Yb + 0.1f * c.BD) || p.y < c.Yb - 0.5f * c.BD ? L.C2 : L.C1;
                    return L.C1;
                }
                default:
                {
                    if (part == PEar) return L.EarC;
                    if (part == PLeg && p.y < 0.1f * H) return L.C2;
                    if (part == PHead && hp.z > 0.7f * c.HR && hp.y < -0.1f * c.HR) return L.C2;
                    return L.C1;
                }
            }
        }

        // ---- the build

        public static Dog125Model Build(Build12 b, DogLook L)
        {
            var m = new Dog125Model { Look = L };
            b.Clear();
            b.UvScale = 1f;
            float H = L.H, Len = L.Len * H, BD = L.BodyD * H, BW = L.BodyW * H, HR = L.HeadR * H;
            float yb = H - BD;
            var c = new Ctx { L = L, H = H, Len = Len, BD = BD, BW = BW, Yb = yb, HR = HR };
            Vector3 neckBase = new Vector3(0f, yb + 0.3f * BD, Len * 0.5f - 0.1f * H);
            float neckL = L.NeckL * H;
            Vector3 hc = new Vector3(0f, H + neckL * 0.5f + (L.PupHead ? -0.05f * H : 0.02f * H), Len * 0.5f + neckL * 0.8f + HR * 0.2f);
            c.Hc = hc;
            Vector3 bodyPivot = new Vector3(0f, yb, 0f);
            m.BodyY = yb; m.Length = Len; m.Neck = neckBase; m.Head = hc; m.HeadY = hc.y;
            Mat12 fur = Mat12.Fur(L.C1, 0.35f); fur.Smooth = 0.3f;
            float fl = L.Fluff, ff = L.FluffFreq;
            Kit12.RadiusFn ripple(float amp) { return (ri, a, cs, sn) => 1f + amp * Mathf.Sin(a * 6.2831853f * ff + R[Mathf.Min(ri, R.Count - 1)].T * 17f); }

            // ---- body
            int from;
            Vector3[] bp = { new Vector3(0f, yb - 0.01f * H, -Len * 0.5f), new Vector3(0f, yb, -Len * 0.17f), new Vector3(0f, yb + 0.01f * H, Len * 0.17f), new Vector3(0f, yb + 0.03f * H, Len * 0.5f) };
            float[] bt = { 0f, 0.25f, 0.55f, 0.85f, 1f };
            float[] brs = { 0.8f, 0.88f, 1f, 0.97f, 0.82f }, bru = { 0.84f, 0.8f, 1f, 1.02f, 0.86f };
            R.Clear();
            Kit12.Path(R, bp, 20, Vector3.right, t => new Vector2(BW * Kit12.Key(bt, brs, t), BD * Kit12.Key(bt, bru, t)), fur, true, true, 1f, null, 5);
            from = Kit12.Sweep(b, R, 16, ripple(fl), (int r, float a, Vector3 p, ref Mat12 mm) => { mm.C = Coat(c, p, PBody); });
            b.Rigid(from, Dog125Model.BBody);

            // ---- the chest ruff
            if (L.Ruff)
            {
                R.Clear();
                Kit12.Ellipsoid(R, neckBase + new Vector3(0f, -0.2f * BD, 0.03f * H), new Vector3(0f, 0.3f, 1f), Vector3.right, 0.17f * H, BW * 1.0f, BD * 0.85f, fur, 10);
                from = Kit12.Sweep(b, R, 16, ripple(fl * 1.7f), (int r, float a, Vector3 p, ref Mat12 mm) => { mm.C = Coat(c, p, PBody); });
                b.Skin(from, 0.06f * H, new Build12.Seg(Dog125Model.BBody, bodyPivot, neckBase), new Build12.Seg(Dog125Model.BHead, neckBase, hc));
            }

            // ---- neck
            Vector3[] np = { neckBase + new Vector3(0f, -0.05f * BD, -0.06f * H), Vector3.Lerp(neckBase, hc, 0.5f) + new Vector3(0f, 0.03f * H, 0f), hc + new Vector3(0f, -0.25f * HR, -0.5f * HR) };
            R.Clear();
            float nrb = Mathf.Max(BW * 0.9f, HR * 0.85f), nre = HR * 0.78f;
            Kit12.Path(R, np, 10, Vector3.right, t => new Vector2(Mathf.Lerp(nrb, nre, t), Mathf.Lerp(nrb * 1.15f, nre * 1.05f, t)), fur, false, false);
            from = Kit12.Sweep(b, R, 14, ripple(fl), (int r, float a, Vector3 p, ref Mat12 mm) => { mm.C = Coat(c, p, PBody); if (L.Pattern == DogLook.Coat.Husky || L.Pattern == DogLook.Coat.Corgi) mm.C = Coat(c, p, PHead); });
            b.Skin(from, 0.05f * H, new Build12.Seg(Dog125Model.BBody, bodyPivot, neckBase), new Build12.Seg(Dog125Model.BHead, neckBase, hc));

            // ---- head
            from = b.Count;
            Vector3 hdir = new Vector3(0f, -0.08f, 1f);
            R.Clear();
            Kit12.Ellipsoid(R, hc, hdir, Vector3.right, HR * 1.0f, HR * 0.92f, HR * 0.96f, fur, 14);
            Kit12.Sweep(b, R, 20, null, (int r, float a, Vector3 p, ref Mat12 mm) => { mm.C = Coat(c, p, PHead); });
            float mz = L.MuzL * H;
            Vector3 m0 = hc + new Vector3(0f, -0.12f * HR, 0.45f * HR), m1 = hc + new Vector3(0f, -0.22f * HR, 0.45f * HR + mz);
            R.Clear();
            Kit12.Path(R, new[] { m0, Vector3.Lerp(m0, m1, 0.5f), m1 }, 9, Vector3.right, t => new Vector2(Mathf.Lerp(L.MuzR * H * 1.15f, L.MuzR * H * 0.85f, t), Mathf.Lerp(L.MuzR * H * 1.0f, L.MuzR * H * 0.72f, t)), fur, false, true, 1f, null, 5);
            Kit12.Sweep(b, R, 16, null, (int r, float a, Vector3 p, ref Mat12 mm) => { mm.C = Coat(c, p, PHead); });
            // the nose
            R.Clear();
            Kit12.Ellipsoid(R, m1 + new Vector3(0f, 0.012f * H, 0.005f * H), new Vector3(0f, -0.1f, 1f), Vector3.right, 0.03f * H, 0.04f * H, 0.032f * H, Mat12.Gloss(Hex("#161214"), 0.85f), 9);
            Kit12.Sweep(b, R, 14);
            // the tongue (a happy dog)
            if (L.Tongue)
            {
                R.Clear();
                Vector3 tp = m1 + new Vector3(0f, -0.055f * H, -0.03f * H);
                Kit12.Ellipsoid(R, tp, new Vector3(0f, -0.3f, 1f), Vector3.right, 0.045f * H, 0.028f * H, 0.01f * H, Mat12.Gloss(Hex("#e8798a"), 0.55f), 8);
                Kit12.Sweep(b, R, 12);
            }
            // a smile: a dark curve at each corner of the mouth
            for (int s = -1; s <= 1; s += 2)
            {
                R.Clear();
                Vector3 a0 = m1 + new Vector3(s * 0.03f * H, -0.02f * H, -0.01f * H), a2 = hc + new Vector3(s * 0.45f * HR, -0.2f * HR, 0.45f * HR + mz * 0.2f);
                Kit12.Path(R, new[] { a0, Vector3.Lerp(a0, a2, 0.5f) + new Vector3(0f, -0.012f * H, 0f), a2 + new Vector3(0f, 0.01f * H, 0f) }, 8, Vector3.up, t => new Vector2(0.0035f * H, 0.0035f * H), Mat12.Gloss(Hex("#3a1f22"), 0.4f), true, true, 1f, null, 2);
                Kit12.Sweep(b, R, 6);
            }
            // eyes: big, dark, friendly, with a catch-light; the husky's blue
            float er = (L.PupHead ? 0.27f : 0.21f) * HR * 1.08f;
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 ec = hc + new Vector3(s * 0.52f * HR, 0.17f * HR, 0.78f * HR);
                Vector3 edir = new Vector3(s * 0.45f, 0.08f, 0.9f).normalized;
                R.Clear();
                if (L.Eye.b > 0.5f) Kit12.Ellipsoid(R, ec, edir, Vector3.up, er * 0.5f, er * 1.05f, er * 1.05f, Mat12.Gloss(L.Eye, 0.9f), 9);
                else Kit12.Ellipsoid(R, ec, edir, Vector3.up, er * 0.5f, er * 1.0f, er * 1.1f, Mat12.Gloss(Color.Lerp(L.Eye, Hex("#120b09"), 0.7f), 0.92f), 9);
                Kit12.Sweep(b, R, 14);
                if (L.Eye.b > 0.5f)
                {
                    R.Clear();
                    Kit12.Ellipsoid(R, ec + edir * er * 0.28f, edir, Vector3.up, er * 0.3f, er * 0.62f, er * 0.62f, Mat12.Gloss(Hex("#0b0809"), 0.9f), 8);
                    Kit12.Sweep(b, R, 12);
                }
                R.Clear();
                Kit12.Ellipsoid(R, ec + edir * er * 0.45f + new Vector3(-s * 0.1f * er, 0.38f * er, 0f), edir, Vector3.up, er * 0.18f, er * 0.3f, er * 0.3f, Mat12.Glow(Color.white), 7);
                Kit12.Sweep(b, R, 10);
                if (L.Brows)
                {
                    R.Clear();
                    Kit12.Ellipsoid(R, ec + new Vector3(-s * 0.02f * HR, 0.32f * HR, -0.04f * HR), new Vector3(s * 0.2f, 0.1f, 1f), Vector3.up, 0.22f * HR, 0.27f * HR, 0.1f * HR, Mat12.Fur(L.Pattern == DogLook.Coat.Terrier ? L.C3 : L.C3, 0.2f), 8);
                    Kit12.Sweep(b, R, 12, ripple(0.08f));
                }
            }
            // ears
            for (int s = -1; s <= 1; s += 2)
            {
                float el = L.EarL * H, ew = L.EarW * H;
                Vector3 e0 = hc + new Vector3(s * 0.6f * HR, 0.7f * HR, -0.1f * HR);
                Mat12 em = Mat12.Fur(L.EarC, 0.3f);
                Vector3[] ep; System.Func<float, Vector2> prof;
                Vector3 side = Vector3.forward;
                switch (L.Ear)
                {
                    case DogLook.EarKind.Prick:
                    case DogLook.EarKind.BigPrick:
                    {
                        ep = new[] { e0, e0 + new Vector3(s * 0.08f * el, el * 0.5f, 0.01f * el), e0 + new Vector3(s * 0.2f * el, el, 0.02f * el) };
                        float w0 = ew, th = ew * 0.3f;
                        prof = t => new Vector2(Mathf.Lerp(w0, w0 * 0.08f, t * t), Mathf.Lerp(th, th * 0.2f, t));
                        break;
                    }
                    case DogLook.EarKind.Rose:
                    {
                        ep = new[] { e0, e0 + new Vector3(s * 0.15f * el, el * 0.45f, 0f), e0 + new Vector3(s * 0.55f * el, el * 0.5f, 0.15f * el), e0 + new Vector3(s * 0.75f * el, el * 0.15f, 0.3f * el) };
                        float w0 = ew;
                        prof = t => new Vector2(Mathf.Lerp(w0, w0 * 0.25f, t), w0 * 0.3f * (1f - 0.5f * t));
                        break;
                    }
                    case DogLook.EarKind.Button:
                    {
                        ep = new[] { e0, e0 + new Vector3(s * 0.2f * el, el * 0.35f, 0.05f * el), e0 + new Vector3(s * 0.65f * el, el * 0.3f, 0.2f * el), e0 + new Vector3(s * 0.85f * el, -el * 0.1f, 0.25f * el) };
                        float w0 = ew;
                        prof = t => new Vector2(Mathf.Lerp(w0, w0 * 0.4f, t), w0 * 0.3f);
                        break;
                    }
                    default:   // Flop and Fluffy: hangs beside the head
                    {
                        ep = new[] { e0, e0 + new Vector3(s * 0.28f * el, -0.1f * el, -0.02f * el), e0 + new Vector3(s * 0.4f * el, -0.55f * el, -0.03f * el), e0 + new Vector3(s * 0.38f * el, -1.0f * el, -0.04f * el) };
                        float w0 = ew * (L.Ear == DogLook.EarKind.Fluffy ? 1.15f : 1f);
                        bool fluffy = L.Ear == DogLook.EarKind.Fluffy;
                        prof = t => new Vector2(Mathf.Lerp(w0, w0 * (fluffy ? 0.85f : 0.62f), t), w0 * (fluffy ? 0.5f : 0.22f));
                        break;
                    }
                }
                R.Clear();
                var pr = prof;
                Kit12.Path(R, ep, 12, side, t => pr(t), em, false, true, 1f, null, 4);
                int ef = Kit12.Sweep(b, R, 12, L.Ear == DogLook.EarKind.Fluffy ? ripple(0.09f) : null, (int r, float a, Vector3 p, ref Mat12 mm) => { mm.C = L.Pattern == DogLook.Coat.Spots || L.Pattern == DogLook.Coat.Terrier ? L.EarC : Coat(c, p, PEar); });
            }
            // beard and a poodle's topknot
            if (L.Beard)
            {
                R.Clear();
                Kit12.Ellipsoid(R, m1 + new Vector3(0f, -0.07f * H, -0.07f * H), new Vector3(0f, -0.2f, 1f), Vector3.right, 0.09f * H, 0.085f * H, 0.07f * H, Mat12.Fur(L.Pattern == DogLook.Coat.Patches ? L.C2 : L.C1, 0.3f), 9);
                Kit12.Sweep(b, R, 14, ripple(0.12f));
            }
            if (L.Poms)
            {
                R.Clear();
                Kit12.Ellipsoid(R, hc + new Vector3(0f, 0.78f * HR, -0.1f * HR), Vector3.up, Vector3.right, 0.5f * HR, 0.62f * HR, 0.7f * HR, fur, 10);
                Kit12.Sweep(b, R, 16, ripple(0.1f));
                R.Clear();   // a round muzzle puff and a fluffy cheek
                Kit12.Ellipsoid(R, m0 + new Vector3(0f, -0.1f * HR, 0.1f * HR), Vector3.forward, Vector3.right, 0.05f * H, 0.1f * H, 0.07f * H, fur, 9);
                Kit12.Sweep(b, R, 14, ripple(0.08f));
            }
            b.Rigid(from, Dog125Model.BHead);

            // ---- legs
            float hipX = BW * 0.78f * (L.LegStance / 0.7f > 1.1f ? 1.05f : 1f);
            float legTop = yb - 0.25f * BD;
            for (int l = 0; l < 4; l++)
            {
                bool front = l < 2; float sx = (l % 2 == 0) ? -1f : 1f;
                float hz = front ? Len * 0.3f : -Len * 0.3f;
                Vector3 hip = new Vector3(sx * hipX, legTop, hz), foot = new Vector3(sx * hipX * 1.03f, 0.04f * H, hz + (front ? 0.01f : -0.03f) * H);
                Vector3 mid = new Vector3(foot.x, (hip.y + foot.y) * 0.5f, hz + (front ? 0.005f : -0.02f) * H);
                float lr = L.LegR * H;
                float top = lr * (front ? 1.6f : 2.0f);
                R.Clear();
                Kit12.Path(R, new[] { hip, mid, foot }, 12, Vector3.forward, t => new Vector2(Mathf.Lerp(top * 0.9f, lr, Mathf.Sqrt(t)), Mathf.Lerp(top * (front ? 0.85f : 0.7f), lr, Mathf.Sqrt(t))), fur, false, true, 1f, null, 3);
                from = Kit12.Sweep(b, R, 10, ripple(fl * 0.6f), (int r, float a, Vector3 p, ref Mat12 mm) => { mm.C = Coat(c, p, PLeg); });
                R.Clear();
                Vector3 pc = new Vector3(foot.x, 0.026f * H + lr * 0.25f, foot.z + 0.018f * H);
                Kit12.Ellipsoid(R, pc, Vector3.forward, Vector3.right, lr * 1.55f, lr * 1.2f, lr * 0.95f, fur, 8, 0.9f);
                Kit12.Sweep(b, R, 12, null, (int r, float a, Vector3 p, ref Mat12 mm) => { mm.C = Coat(c, p, PLeg); if (p.y < 0.008f * H) mm = Mat12.Gloss(Hex("#2a2124"), 0.3f); });
                for (int i = from; i < b.Count; i++) { Vector3 q = b.P[i]; if (q.y < 0.001f) { q.y = 0.001f; b.P[i] = q; } }
                int bone = Dog125Model.BFL + l;
                b.Skin(from, 0.06f * H, new Build12.Seg(Dog125Model.BBody, new Vector3(0f, yb, hz - 0.1f * Len), new Vector3(0f, yb, hz + 0.1f * Len)), new Build12.Seg(bone, hip, foot));
                m.Pivot[bone] = hip;
                if (L.Poms)
                {
                    R.Clear();
                    Kit12.Ellipsoid(R, Vector3.Lerp(hip, foot, 0.78f) + new Vector3(0f, 0f, 0f), Vector3.up, Vector3.right, 0.1f * H, lr * 2.0f, lr * 2.0f, fur, 8);
                    int pf = Kit12.Sweep(b, R, 12, ripple(0.1f), (int r, float a, Vector3 p, ref Mat12 mm) => { mm.C = L.C1; });
                    b.Skin(pf, 0.06f * H, new Build12.Seg(Dog125Model.BBody, new Vector3(0f, yb, hz - 0.1f * Len), new Vector3(0f, yb, hz + 0.1f * Len)), new Build12.Seg(bone, hip, foot));
                }
            }

            // ---- the tail
            Vector3 tb = new Vector3(0f, yb + 0.35f * BD, -Len * 0.5f + 0.02f * H);
            float tl = L.TailL * H;
            Vector3[] tp2; float[] tk = { 0f, 0.3f, 0.7f, 1f }; float[] tr;
            switch (L.Tail)
            {
                case DogLook.TailKind.Curl:
                    tp2 = new[] { tb, tb + new Vector3(0f, 0.12f * H, -0.08f * H), tb + new Vector3(0f, 0.3f * H, -0.02f * H), tb + new Vector3(0f, 0.34f * H, 0.16f * H), tb + new Vector3(0f, 0.2f * H, 0.24f * H) };
                    tr = new[] { 0.05f, 0.075f, 0.09f, 0.04f }; break;
                case DogLook.TailKind.Saber:
                    tp2 = new[] { tb, tb + new Vector3(0f, -0.1f * H, -tl * 0.35f), tb + new Vector3(0f, 0.0f, -tl * 0.8f), tb + new Vector3(0f, 0.12f * H, -tl) };
                    tr = new[] { 0.045f, 0.04f, 0.03f, 0.01f }; break;
                case DogLook.TailKind.Pom:
                    tp2 = new[] { tb, tb + new Vector3(0f, 0.12f * H, -0.08f * H), tb + new Vector3(0f, 0.25f * H, -0.12f * H), tb + new Vector3(0f, 0.34f * H, -0.14f * H) };
                    tr = new[] { 0.025f, 0.022f, 0.02f, 0.02f }; break;
                case DogLook.TailKind.Stub:
                    tp2 = new[] { tb, tb + new Vector3(0f, 0.02f * H, -0.04f * H), tb + new Vector3(0f, 0.04f * H, -0.07f * H), tb + new Vector3(0f, 0.05f * H, -0.1f * H) };
                    tr = new[] { 0.06f, 0.07f, 0.06f, 0.03f }; break;
                case DogLook.TailKind.Whip:
                    tp2 = new[] { tb, tb + new Vector3(0f, 0f, -tl * 0.4f), tb + new Vector3(0f, 0.03f * H, -tl * 0.75f), tb + new Vector3(0f, 0.12f * H, -tl) };
                    tr = new[] { 0.04f, 0.032f, 0.025f, 0.012f }; break;
                case DogLook.TailKind.Upright:
                    tp2 = new[] { tb, tb + new Vector3(0f, 0.1f * H, -0.05f * H), tb + new Vector3(0f, 0.22f * H, -0.07f * H), tb + new Vector3(0f, 0.32f * H, -0.06f * H) };
                    tr = new[] { 0.04f, 0.04f, 0.035f, 0.02f }; break;
                case DogLook.TailKind.Bushy:
                    tp2 = new[] { tb, tb + new Vector3(0f, 0.04f * H, -tl * 0.4f), tb + new Vector3(0f, 0.2f * H, -tl * 0.8f), tb + new Vector3(0f, 0.38f * H, -tl * 0.9f) };
                    tr = new[] { 0.05f, 0.075f, 0.085f, 0.04f }; break;
                default:   // plume: low, feathered, the tip a little up
                    tp2 = new[] { tb, tb + new Vector3(0f, -0.05f * H, -tl * 0.45f), tb + new Vector3(0f, -0.1f * H, -tl * 0.85f), tb + new Vector3(0f, -0.02f * H, -tl) };
                    tr = new[] { 0.05f, 0.075f, 0.08f, 0.03f }; break;
            }
            R.Clear();
            Kit12.Path(R, tp2, 14, Vector3.right, t => { float r = Kit12.Key(tk, tr, t) * H; return new Vector2(r, r * 1.15f); }, fur, true, true, 1f, null, 4);
            from = Kit12.Sweep(b, R, 12, ripple(fl * (L.Tail == DogLook.TailKind.Plume ? 1.6f : 1f)), (int r, float a, Vector3 p, ref Mat12 mm) => { mm.C = Coat(c, p, PTail); });
            Vector3 tmid = Kit12.Curve(tp2, 0.45f), ttip = tp2[tp2.Length - 1];
            b.Skin(from, 0.04f * H, new Build12.Seg(Dog125Model.BTail0, tb, tmid), new Build12.Seg(Dog125Model.BTail1, tmid, ttip));
            if (L.Poms)
            {
                R.Clear();
                Kit12.Ellipsoid(R, ttip + new Vector3(0f, 0.03f * H, -0.02f * H), Vector3.up, Vector3.right, 0.1f * H, 0.1f * H, 0.1f * H, fur, 9);
                int pf = Kit12.Sweep(b, R, 14, ripple(0.1f), (int r, float a, Vector3 p, ref Mat12 mm) => { mm.C = L.C1; });
                b.Rigid(pf, Dog125Model.BTail1);
            }
            m.Pivot[Dog125Model.BRoot] = Vector3.zero;
            m.Pivot[Dog125Model.BBody] = bodyPivot;
            m.Pivot[Dog125Model.BHead] = neckBase;
            m.Pivot[Dog125Model.BTail0] = tb;
            m.Pivot[Dog125Model.BTail1] = tmid;
            m.Collar = neckBase + new Vector3(0f, 0.15f * H, 0.07f * H);
            m.Belly = yb - BD;
            m.Bind = new Matrix4x4[Dog125Model.BoneCount];
            for (int i = 0; i < Dog125Model.BoneCount; i++) m.Bind[i] = Matrix4x4.Translate(-m.Pivot[i]);

            var mesh = new Mesh { name = "Dog125_" + L.Id };
            b.ToMesh(mesh, m.Bind);
            mesh.UploadMeshData(true);
            m.Mesh = mesh; m.Vertices = b.Count;
            return m;
        }
    }
}
