// FURN40: the shops' counters, shelves, rugs, lamps and the furniture shop's displays in the new shapes. Every shape goes into a batch (material and
// lightmap flag) its room already has, so no shop gains a draw. Blockers, racks, stands and the live objects are made by Interior12Builder, unchanged.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using WorldTour.World;
using S = Furn40Shapes;
using Geo = WorldTour.World.Furn40Geo;

public static partial class Interior12Builder
{
    static Pen40 Q(Kit k, Material m, bool lm = false) { return new Pen40(k.R(m, lm)) { Low = true }; }
    static Pen40 Q(Kit k, Material m, Matrix4x4 o, bool lm = false) { return new Pen40(k.R(m, lm), 0, o) { Low = true }; }

    // ---------------------------------------------------------------- the counter

    static void Counter40(Kit k, Theme t)
    {
        const float cx = 4.9f, cz = -2.45f, w = 0.72f, d = 3.5f, big = 0.34f;
        var body = Q(k, t.Wainscot, true);
        body.Add(Geo.Loft(i => Geo.RoundRect(w, d, 0.06f, big, big, 0.06f, i, 8), Geo.Bevel(0.9f, 0.025f)), Matrix4x4.Translate(V(cx, 0.1f, cz)));
        Q(k, M.woodDark, true).Add(Geo.Loft(i => Geo.RoundRect(w - 0.1f, d - 0.1f, 0.04f, big - 0.05f, big - 0.05f, 0.04f, i, 8), Geo.Bevel(0.11f, 0.008f)), Matrix4x4.Translate(V(cx, 0f, cz)));
        // flutes all along the face and round the two ends
        var trim = Q(k, t.Trim);
        Geo.Edge[] line = Geo.RoundRect(w, d, 0.06f, big, big, 0.06f, 0f, 8);
        var path = new List<Vector2>();
        for (int i = 9; i < 27; i++) path.Add(line[i].P);   // from the back end's corner (-x +z) along the west face to the front end's (-x -z)
        float carry = 0f;
        for (int i = 0; i + 1 < path.Count; i++)
        {
            float len = Vector2.Distance(path[i], path[i + 1]);
            while (carry <= len && len > 0.0001f)
            {
                Vector2 q = Vector2.Lerp(path[i], path[i + 1], carry / len);
                trim.Tube(0.042f, 0.042f, 6, V(cx + q.x, 0.19f, cz + q.y), V(cx + q.x, 0.9f, cz + q.y));
                carry += 0.135f;
            }
            carry -= len;
        }
        foreach (float y in new[] { 0.14f, 0.955f }) trim.Add(Geo.Loft(i => Geo.RoundRect(w + 0.09f, d + 0.09f, 0.08f, big + 0.04f, big + 0.04f, 0.08f, i, 8), Geo.Bevel(0.055f, 0.022f)), Matrix4x4.Translate(V(cx, y - 0.0275f, cz)));
        Q(k, M.stone, true).Add(Geo.Loft(i => Geo.RoundRect(0.95f, 3.7f, 0.1f, 0.44f, 0.44f, 0.1f, i, 9), Geo.Bevel(0.075f, 0.03f)), Matrix4x4.Translate(V(4.85f, 0.99f, cz)));
        var brass = Q(k, M.brass);
        brass.Tube(0.026f, 0.026f, 8, V(4.43f, 0.21f, -3.85f), V(4.43f, 0.21f, -1.05f));
        foreach (float z in new[] { -3.6f, -2.45f, -1.3f }) brass.Tube(0.018f, 0.018f, 6, V(4.43f, 0.21f, z), V(4.54f, 0.21f, z));
    }

    static void CounterLamp40(Kit k, Theme t)
    {
        var brass = Q(k, M.brass);
        brass.Turned(V(5.0f, 1.064f, -0.95f), new[] { V2(0, 0), V2(0.09f, 0), V2(0.095f, 0.02f), V2(0.05f, 0.045f), V2(0.018f, 0.09f), V2(0.015f, 0.42f), V2(0, 0.42f) }, 16);
        S.Shade(Q(k, t.Shade == M.iron ? M.F(7) : t.Shade), brass, V(5.0f, 1.4f, -0.95f), 0.19f, 0.09f, 0.19f, 20);
    }

    static void Pendant40(Kit k, float x, float z, float y, Material shade)
    {
        S.Shade(Q(k, shade), Q(k, M.brass), V(x, y, z), 0.29f, 0.065f, 0.27f, 20);
        Q(k, shade).Ball(V(x, y + 0.275f, z), V(0.11f, 0.09f, 0.11f), 10);
    }

    // ---------------------------------------------------------------- wall shelves

    static void Shelf40(Kit k, Vector3 at, Quaternion face, float w, float h, float d, int shelves, Material wood, Material back)
    {
        var o = Matrix4x4.TRS(at, face, Vector3.one) * Matrix4x4.Translate(V(0, 0, d * 0.5f));
        var tops = new List<float>();
        for (int i = 0; i < shelves; i++) tops.Add(0.14f + i * (h - 0.2f) / Mathf.Max(1, shelves - 1));
        S.Case(Q(k, wood, o, true), Q(k, wood, o, true), Q(k, back ?? wood, o, true), w, h, d, tops);
    }

    // ---------------------------------------------------------------- rugs and mats

    static void Rug40(Kit k, Material edge, Material band, float x, float z, float w, float d, bool lm = true)
    {
        if (Furn40.Floors) return;   // the rug is in the floor's picture
        S.Rug(Q(k, edge, lm), Q(k, band, lm), Q(k, band, lm), V(x, 0, z), w, d, 0.02f);
    }

    static void RoundRug40(Kit k, Material a, Material b, Vector3 c, float r, float top, bool lm = false)
    {
        if (!Furn40.Floors) S.RoundRug(Q(k, a, lm), Q(k, b, lm), c, r, top);
    }

    static void Mat40(Kit k)
    {
        S.Mat(Q(k, M.F(8)), Q(k, M.coir), V(0, 0, -5.0f), 3.0f, 1.5f, 0.036f, 0.15f);
    }

    // ---------------------------------------------------------------- the furniture shop's displays

    static void Plinth40(Kit k, Vector3 at, Vector2 size, int rug)
    {
        Q(k, M.woodDark, true).Slab(at + V(0, 0.072f, 0), size.x + 0.12f, 0.144f, size.y + 0.12f, 0.24f, 0.035f, 3);
        Q(k, M.brass).Slab(at + V(0, 0.147f, 0), size.x + 0.02f, 0.014f, size.y + 0.02f, 0.2f, 0.006f, 3);
        S.Mat(Q(k, M.F(rug)), Q(k, M.F(rug)), at + V(0, 0.15f, 0), size.x - 0.12f, size.y - 0.12f, 0.014f, 0.09f);
    }

    static void Vignette40(Kit k, Material wall, float x)
    {
        Q(k, wall, true).Panel(V(x, 1.45f, 6.44f), 2.24f, 2.9f, 0.06f, 1.12f, 0.02f, 0.012f, 14);
        var arch = new List<Vector3> { V(x - 1.13f, 0.02f, 6.41f) };
        for (int i = 0; i <= 8; i++) { float a = Mathf.PI - Mathf.PI * 0.5f * i / 8f; arch.Add(V(x - 0.01f + Mathf.Cos(a) * 1.12f, 1.78f + Mathf.Sin(a) * 1.12f, 6.41f)); }
        for (int i = 0; i <= 8; i++) { float a = Mathf.PI * 0.5f - Mathf.PI * 0.5f * i / 8f; arch.Add(V(x + 0.01f + Mathf.Cos(a) * 1.12f, 1.78f + Mathf.Sin(a) * 1.12f, 6.41f)); }
        arch.Add(V(x + 1.13f, 0.02f, 6.41f));
        Q(k, M.paintWhite, true).Tube(0.045f, 0.045f, 8, arch.ToArray());
    }

    static void Sofa40(Kit k, Vector3 at, Quaternion face, Material fab, float w)
    {
        var o = Matrix4x4.TRS(at, face, Vector3.one);
        S.Sofa(Q(k, fab, o), Q(k, fab, o), Q(k, M.woodDark, o), Q(k, M.F(3), o), Q(k, M.F(7), o), w + 0.04f, 0.92f, 2);
    }

    static void Bed40(Kit k, Vector3 at)
    {
        var o = Matrix4x4.TRS(at, Yaw(-90f), Vector3.one);   // the head toward the west, as before
        S.Bed(Q(k, M.wood, o), Q(k, M.F(7), o), Q(k, M.paintWhite, o), Q(k, M.F(1), o), 1.24f, 1.98f, 0.98f, true);
        var pillow = Q(k, M.F(7), o);
        foreach (float x in new[] { -0.27f, 0.27f }) S.Pillow(pillow, V(x, 0.6f, 0.62f), V(0.5f, 0.17f, 0.36f), -18f, x * 14f);
        Q(k, M.F(4), o).Soft(V(0, 0.48f, -0.55f), V(1.23f, 0.22f, 0.42f), 0.18f, 0.6f, 0, 0, 0, 28, 8);
    }

    static void Chair40(Kit k, Vector3 at, Quaternion face, Material wood, Material seat, bool arm)
    {
        var o = Matrix4x4.TRS(at, face, Vector3.one);
        if (!arm) { S.Chair(Q(k, wood, o), Q(k, seat, o)); return; }
        o = o * Matrix4x4.Scale(Vector3.one * 0.78f);
        S.Sofa(Q(k, seat, o), Q(k, seat, o), Q(k, wood, o), Q(k, M.F(3), o), default(Pen40), 0.98f, 0.9f, 1);
    }

    static void RoundTable40(Kit k, Vector3 at)
    {
        var wood = Q(k, M.wood);
        wood.Turned(at, new[] { V2(0, 0), V2(0.24f, 0), V2(0.25f, 0.025f), V2(0.13f, 0.06f), V2(0.05f, 0.12f), V2(0.075f, 0.34f), V2(0.045f, 0.56f), V2(0.07f, 0.69f), V2(0, 0.69f) }, 20);
        wood.Turned(at + V(0, 0.69f, 0), new[] { V2(0, 0), V2(0.42f, 0), V2(0.455f, 0.012f), V2(0.468f, 0.03f), V2(0.455f, 0.05f), V2(0.43f, 0.06f), V2(0, 0.06f) }, 36);
    }

    static void Cabinet40(Kit k, Vector3 c, float w, float h, float d, int doors, bool lm = false)
    {
        float leg = 0.09f;
        var wood = Q(k, M.wood, lm);
        wood.Slab(c + V(0, leg * 0.5f, 0), w, h - leg, d, 0.08f, 0.035f, 4);
        var front = Q(k, M.woodDark); var brass = Q(k, M.brass);
        float dw = (w - 0.1f) / doors;
        for (int i = 0; i < doors; i++)
        {
            float x = -w * 0.5f + 0.05f + dw * (i + 0.5f);
            front.Panel(c + V(x, leg * 0.5f, -d * 0.5f - 0.006f), dw - 0.035f, h - leg - 0.12f, 0.03f, 0.05f, 0.05f, 0.012f, 3);
            brass.Ball(c + V(x + (i % 2 == 0 ? 1f : -1f) * (dw * 0.5f - 0.09f), leg * 0.5f, -d * 0.5f - 0.038f), V(0.045f, 0.045f, 0.04f), 10);
        }
        foreach (float sx in new[] { -1f, 1f }) foreach (float sz in new[] { -1f, 1f })
            wood.Leg(c + V(sx * (w * 0.5f - 0.07f), -h * 0.5f, sz * (d * 0.5f - 0.07f)), c + V(sx * (w * 0.5f - 0.09f), -h * 0.5f + leg + 0.02f, sz * (d * 0.5f - 0.09f)), 0.022f, 0.036f, 8);
    }

    // ---------------------------------------------------------------- display units, the wall shelf and the pouffe

    /// <summary>A white shop unit on short legs with a top that stands proud; drawers > 0 gives it that many raised fronts facing -z.</summary>
    static void Display40(Kit k, Vector3 c, float w, float h, float d, int drawers)
    {
        const float leg = 0.09f, top = 0.055f;
        var white = Q(k, M.paintWhite, true);
        white.Slab(c + V(0, (leg - top) * 0.5f, 0), w - 0.04f, h - leg - top, d - 0.03f, 0.1f, 0.03f, 4);
        white.Slab(c + V(0, (h - top) * 0.5f, 0), w + 0.04f, top, d + 0.04f, 0.13f, 0.022f, 4);
        foreach (float sx in new[] { -1f, 1f }) foreach (float sz in new[] { -1f, 1f })
            white.Leg(c + V(sx * (w * 0.5f - 0.1f), -h * 0.5f, sz * (d * 0.5f - 0.08f)), c + V(sx * (w * 0.5f - 0.12f), -h * 0.5f + leg + 0.02f, sz * (d * 0.5f - 0.09f)), 0.022f, 0.036f, 8);
        float dw = (w - 0.14f) / Mathf.Max(1, drawers);
        for (int i = 0; i < drawers; i++)
            white.Panel(c + V(-w * 0.5f + 0.07f + dw * (i + 0.5f), (leg - top) * 0.5f, -d * 0.5f + 0.012f), dw - 0.05f, h - leg - top - 0.16f, 0.03f, 0.07f, 0.07f, 0.012f, 3);
    }

    static void Pouffe40(Kit k, Vector3 c, float w, float h, float d, Material m)
    {
        var p = Q(k, m, true);
        p.Soft(c + V(0, 0.03f, 0), V(w, h - 0.06f, d), 0.22f, 0.5f, 0, 0, 0, 32, 8);
        foreach (float sx in new[] { -1f, 1f }) foreach (float sz in new[] { -1f, 1f })
            p.Leg(c + V(sx * (w * 0.5f - 0.14f), -h * 0.5f, sz * (d * 0.5f - 0.12f)), c + V(sx * (w * 0.5f - 0.16f), -h * 0.5f + 0.12f, sz * (d * 0.5f - 0.13f)), 0.025f, 0.04f, 8);
    }

    static void WallShelf40(Kit k)
    {
        var wood = Q(k, M.woodDark, true);
        wood.Slab(V(6.32f, 2.55f, -2.45f), 0.32f, 0.055f, 3.2f, 0.12f, 0.022f, 4);
        foreach (float z in new[] { -3.6f, -2.45f, -1.3f })
            wood.Bent(0.022f, 6, 5, V(6.22f, 2.53f, z), V(6.34f, 2.46f, z), V(6.41f, 2.38f, z), V(6.45f, 2.27f, z));
    }

    static void FloorLamp40(Kit k, Vector3 at, Material shade)
    {
        var o = Matrix4x4.Translate(at);
        var brass = Q(k, M.brass, o);
        brass.Turned(Vector3.zero, new[] { V2(0, 0), V2(0.165f, 0), V2(0.175f, 0.018f), V2(0.12f, 0.045f), V2(0.03f, 0.08f), V2(0.017f, 0.12f), V2(0.015f, 1.48f), V2(0, 1.48f) }, 16);
        S.Shade(Q(k, shade, o), brass, V(0, 1.4f, 0), 0.27f, 0.12f, 0.33f, 22);
        new Pen40(k.R(M.bulb, false, null, ShadowCastingMode.Off), 0, o).Ball(V(0, 1.47f, 0), V(0.12f, 0.12f, 0.12f), 10);
    }

    static void TableLamp40(Kit k, Vector3 at, Material shade)
    {
        var o = Matrix4x4.Translate(at);
        Q(k, M.ceramic, o).Turned(Vector3.zero, new[] { V2(0, 0), V2(0.06f, 0), V2(0.075f, 0.02f), V2(0.11f, 0.09f), V2(0.085f, 0.17f), V2(0.03f, 0.21f), V2(0.025f, 0.27f), V2(0, 0.27f) }, 16);
        S.Shade(Q(k, shade, o), default(Pen40), V(0, 0.23f, 0), 0.18f, 0.095f, 0.2f, 18);
        Q(k, shade, o).Turned(V(0, 0.425f, 0), new[] { V2(0.095f, 0), V2(0.02f, 0.02f), V2(0, 0.022f) }, 18);
    }
}
