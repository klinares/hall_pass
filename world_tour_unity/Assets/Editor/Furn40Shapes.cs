// FURN40: the furniture shapes her home pieces (Furn40Home), the furniture shop (Furn40Shop) and her room (Furn40Room) share: one style of rounded,
// chunky, soft forms. Every method draws into builders and materials the caller already uses, so nothing gains a material or a draw. Front is local -z.
using System.Collections.Generic;
using UnityEngine;
using WorldTour.World;
using Geo = WorldTour.World.Furn40Geo;
using RMB = Slice12Kit.RMB;

/// <summary>Where a shape goes: a mesh builder, its submesh, and the matrix of the piece.</summary>
public struct Pen40
{
    public RMB R; public int Sub; public Matrix4x4 O;
    /// <summary>The shops: fewer segments, the pieces are seen from across a room and the whole room has a triangle budget.</summary>
    public bool Low;
    public Pen40(RMB r, int sub = 0) { R = r; Sub = sub; O = Matrix4x4.identity; Low = false; }
    public Pen40(RMB r, int sub, Matrix4x4 o) { R = r; Sub = sub; O = o; Low = false; }
    public Pen40 In(Matrix4x4 o) { return new Pen40(R, Sub, o * O) { Low = Low }; }

    static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }

    public void Add(Geo.Part p, Matrix4x4 m) { R.Raw(O * m, p.P, p.N, p.T, Sub); }
    Matrix4x4 At(Vector3 c, float rx = 0f, float ry = 0f, float rz = 0f) { return Matrix4x4.TRS(c, Quaternion.Euler(rx, ry, rz), Vector3.one); }

    /// <summary>A slab with round plan corners and rounded top and bottom edges; c is its middle.</summary>
    public void Slab(Vector3 c, float w, float h, float d, float corner, float bevel, int seg = 4, float rx = 0f, float ry = 0f, float rz = 0f)
    {
        if (Low) seg = Mathf.Min(seg, 2);
        Add(Geo.Loft(i => Geo.RoundRect(w, d, corner, i, seg), Geo.Bevel(h, bevel)), At(c, rx, ry, rz) * Matrix4x4.Translate(V(0, -h * 0.5f, 0)));
    }

    /// <summary>An upright panel w wide, h high, t thick with its own top and bottom corner radii (a big top radius gives an arch); c is its middle.</summary>
    public void Panel(Vector3 c, float w, float h, float t, float top, float bottom, float bevel, int seg = 6, float rx = 0f, float ry = 0f)
    {
        if (Low) seg = Mathf.Min(seg, 4);
        // outline drawn flat (x, z) and stood up: z becomes height, the loft height becomes thickness toward -z
        var part = Geo.Loft(i => Geo.RoundRect(w, h, top, top, bottom, bottom, i, seg), Geo.Bevel(t, bevel));
        Add(part, At(c, rx, ry) * Matrix4x4.TRS(V(0, 0, t * 0.5f), Quaternion.Euler(-90f, 0f, 0f), Vector3.one));
    }

    /// <summary>A soft cushion (superellipsoid); c is its middle.</summary>
    public void Soft(Vector3 c, Vector3 size, float eh = 0.3f, float ev = 0.65f, float rx = 0f, float ry = 0f, float rz = 0f, int nu = 20, int nv = 8)
    {
        if (Low) { nu = Mathf.Max(12, nu * 7 / 10); nv = Mathf.Max(5, nv - 3); }
        Add(Geo.Soft(size, eh, ev, nu, nv), At(c, rx, ry, rz));
    }

    public void Tube(float r0, float r1, int sides, params Vector3[] pts) { if (Low) sides = Mathf.Min(sides, 6); Add(Geo.Tube(pts, r0, r1, sides), Matrix4x4.identity); }
    public void Bent(float r, int sides, int perSpan, params Vector3[] pts) { if (Low) { sides = Mathf.Min(sides, 5); perSpan = Mathf.Min(perSpan, 4); } Add(Geo.Tube(Geo.Curve(pts, perSpan), r, r, sides), Matrix4x4.identity); }

    public void Turned(Vector3 at, Vector2[] prof, int seg = 16) { if (Low) seg = Mathf.Max(3, Mathf.Min(seg, 8 + seg / 4)); R.Lathe(O * Matrix4x4.Translate(at), prof, seg, Sub); }

    public void Box(Vector3 c, Vector3 s, float rad = 0.01f, int seg = 1, float rx = 0f, float ry = 0f, float rz = 0f)
    {
        R.Box(O * At(c, rx, ry, rz), s, rad, Sub, rad <= 0.0005f ? 0 : seg);
    }

    /// <summary>A turned leg from the floor point a to the top b: a small foot, a tapered shaft.</summary>
    public void Leg(Vector3 a, Vector3 b, float foot, float top, int seg = 10)
    {
        if (Low) seg = Mathf.Min(seg, 6);
        Vector3 d = b - a;
        a.y += foot * 0.75f * Mathf.Sqrt(Mathf.Max(0f, 1f - d.y * d.y / d.sqrMagnitude));   // a leaning foot keeps its rim on the floor, not under it
        d = b - a; float h = d.magnitude;
        var prof = new[] { new Vector2(0, 0), new Vector2(foot * 0.75f, 0), new Vector2(foot, foot * 0.35f), new Vector2(foot * 1.02f, h * 0.1f), new Vector2(top, h - 0.012f), new Vector2(top * 0.7f, h), new Vector2(0, h) };
        R.Lathe(O * Matrix4x4.TRS(a, Quaternion.FromToRotation(Vector3.up, d / h), Vector3.one), prof, seg, Sub);
    }

    public void Ball(Vector3 c, Vector3 size, int seg = 12)
    {
        var p = new Vector2[7];
        for (int i = 0; i < 7; i++) { float a = -Mathf.PI / 2f + Mathf.PI * i / 6f; p[i] = new Vector2(Mathf.Cos(a) * 0.5f, Mathf.Sin(a) * 0.5f); }
        p[0].x = 0f; p[6].x = 0f;
        R.Lathe(O * Matrix4x4.TRS(c, Quaternion.identity, size), p, Low ? Mathf.Min(seg, 8) : seg, Sub);
    }
}

public static class Furn40Shapes
{
    static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }
    static Vector2 V2(float x, float y) { return new Vector2(x, y); }

    // ================================================================ seating

    /// <summary>A sofa (seats = 2) or armchair (1): a rounded base, rolled arms, an arched back, puffy seat and back cushions, splayed legs.</summary>
    public static void Sofa(Pen40 body, Pen40 cush, Pen40 legs, Pen40 scatterA, Pen40 scatterB, float w, float d, int seats)
    {
        float aw = seats > 1 ? 0.24f : 0.2f, inner = w - aw * 2f;
        body.Slab(V(0, 0.255f, 0.02f), w - 0.08f, 0.2f, d - 0.12f, 0.12f, 0.06f);
        foreach (float s in new[] { -1f, 1f })
        {
            float x = s * (w * 0.5f - aw * 0.5f);
            body.Slab(V(x, 0.37f, -0.01f), aw * 0.82f, 0.36f, d - 0.1f, 0.08f, 0.04f);
            body.Soft(V(x + s * 0.008f, 0.56f, -0.01f), V(aw + 0.01f, 0.17f, d - 0.06f), 0.3f, 0.95f);   // the rolled top
        }
        body.Panel(V(0, 0.6f, d * 0.5f - 0.135f), w - 0.14f, 0.66f, 0.17f, seats > 1 ? 0.3f : 0.34f, 0.08f, 0.07f, 7);
        float cw = inner / seats;
        for (int i = 0; i < seats; i++)
        {
            float x = -inner * 0.5f + cw * (i + 0.5f);
            cush.Soft(V(x, 0.425f, -0.085f), V(cw - 0.015f, 0.19f, d * 0.7f), 0.22f, 0.6f);
            cush.Soft(V(x, 0.7f, d * 0.5f - 0.27f), V(cw - 0.03f, 0.44f, 0.2f), 0.4f, 0.55f, 11f);
        }
        scatterA.Soft(V(-inner * 0.5f + 0.17f, 0.66f, 0.03f), V(0.32f, 0.3f, 0.13f), 0.35f, 0.9f, -12f, 26f, 9f, 16, 8);
        if (scatterB.R != null) scatterB.Soft(V(inner * 0.5f - 0.17f, 0.64f, 0.04f), V(0.29f, 0.28f, 0.12f), 0.8f, 0.9f, -10f, -22f, -7f, 16, 8);
        foreach (float sx in new[] { -1f, 1f }) foreach (float sz in new[] { -1f, 1f })
            legs.Leg(V(sx * (w * 0.5f - 0.11f), 0f, sz * (d * 0.5f - 0.12f)), V(sx * (w * 0.5f - 0.15f), 0.18f, sz * (d * 0.5f - 0.16f)), 0.026f, 0.046f);
    }

    /// <summary>A side chair: round-cornered seat with a soft cushion, splayed turned legs, a bent-wood back with an arched rail.</summary>
    public static void Chair(Pen40 wood, Pen40 cush, float seat = 0.44f)
    {
        foreach (float sx in new[] { -1f, 1f })
        {
            wood.Leg(V(sx * 0.19f, 0f, -0.19f), V(sx * 0.155f, seat, -0.155f), 0.018f, 0.031f);
            wood.Leg(V(sx * 0.19f, 0f, 0.19f), V(sx * 0.155f, seat, 0.155f), 0.018f, 0.031f);
            wood.Tube(0.012f, 0.012f, 6, V(sx * 0.174f, 0.19f, -0.17f), V(sx * 0.174f, 0.19f, 0.17f));
        }
        wood.Tube(0.012f, 0.012f, 6, V(-0.174f, 0.19f, 0.17f), V(0.174f, 0.19f, 0.17f));
        wood.Slab(V(0, seat + 0.018f, 0), 0.45f, 0.055f, 0.45f, 0.14f, 0.022f);
        cush.Soft(V(0, seat + 0.062f, -0.012f), V(0.38f, 0.075f, 0.37f), 0.6f, 0.7f, 0, 0, 0, 20, 6);
        wood.Bent(0.024f, 8, 5, V(-0.165f, seat, 0.165f), V(-0.185f, 0.74f, 0.2f), V(-0.14f, 0.93f, 0.215f), V(0f, 0.975f, 0.22f), V(0.14f, 0.93f, 0.215f), V(0.185f, 0.74f, 0.2f), V(0.165f, seat, 0.165f));
        wood.Panel(V(0, 0.81f, 0.2f), 0.33f, 0.16f, 0.035f, 0.08f, 0.04f, 0.014f, 4, 5f);
        wood.Tube(0.014f, 0.012f, 6, V(0, seat, 0.18f), V(0, 0.76f, 0.198f));
    }

    public static void Bench(Pen40 wood, Pen40 metal, Pen40 pad, Pen40 pillow, float w)
    {
        float hx = w * 0.5f - 0.07f;
        foreach (float z in new[] { -0.135f, 0.004f, 0.143f }) wood.Slab(V(0, 0.44f, z), w - 0.05f, 0.04f, 0.125f, 0.05f, 0.016f, 3);
        foreach (float sx in new[] { -1f, 1f })
        {
            float x = sx * hx;
            metal.Bent(0.022f, 8, 5, V(x, 0.02f, -0.2f), V(x, 0.3f, -0.17f), V(x, 0.43f, -0.19f), V(x, 0.6f, -0.175f), V(x, 0.64f, 0.0f), V(x, 0.62f, 0.17f), V(x, 0.6f, 0.21f));
            metal.Bent(0.022f, 8, 5, V(x, 0.02f, 0.21f), V(x, 0.34f, 0.17f), V(x, 0.62f, 0.2f), V(x, 0.82f, 0.215f));
            metal.Tube(0.017f, 0.017f, 6, V(x, 0.4f, -0.18f), V(x, 0.4f, 0.18f));
        }
        wood.Panel(V(0, 0.775f, 0.215f), w - 0.14f, 0.17f, 0.035f, 0.085f, 0.04f, 0.014f, 5, 4f);
        wood.Slab(V(0, 0.625f, 0.208f), w - 0.1f, 0.055f, 0.03f, 0.014f, 0.012f, 2);
        pad.Soft(V(0, 0.495f, -0.02f), V(w - 0.3f, 0.08f, 0.35f), 0.2f, 0.75f, 0, 0, 0, 24, 6);
        pillow.Soft(V(-w * 0.28f, 0.63f, 0.1f), V(0.3f, 0.26f, 0.12f), 0.35f, 0.9f, -14f, 10f, 5f, 16, 8);
    }

    public static void Stool(Pen40 wood, Pen40 seat)
    {
        for (int i = 0; i < 4; i++)
        {
            float a = (45f + i * 90f) * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
            wood.Leg(V(0.215f * c, 0f, 0.215f * s), V(0.13f * c, 0.47f, 0.13f * s), 0.02f, 0.03f);
        }
        wood.Turned(V(0, 0.455f, 0), new[] { V2(0, 0), V2(0.17f, 0), V2(0.2f, 0.02f), V2(0.195f, 0.05f), V2(0, 0.05f) }, 22);
        seat.Soft(V(0, 0.535f, 0), V(0.45f, 0.11f, 0.45f), 1f, 0.6f, 0, 0, 0, 24, 8);
        var ring = new Vector3[13];
        for (int i = 0; i <= 12; i++) { float a = 2f * Mathf.PI * i / 12f; ring[i] = V(Mathf.Cos(a) * 0.17f, 0.2f, Mathf.Sin(a) * 0.17f); }
        wood.Bent(0.011f, 6, 2, ring);
    }

    // ================================================================ tables

    public static void Table(Pen40 top, Pen40 apron, Pen40 legs, float w, float d, float h, float corner, float foot, float thick = 0.055f)
    {
        top.Slab(V(0, h - thick * 0.5f, 0), w, thick, d, corner, thick * 0.42f, 5);
        apron.Slab(V(0, h - thick - 0.035f, 0), w - 0.18f, 0.075f, d - 0.18f, corner * 0.6f, 0.012f, 3);
        foreach (float sx in new[] { -1f, 1f }) foreach (float sz in new[] { -1f, 1f })
            legs.Leg(V(sx * (w * 0.5f - 0.085f), 0f, sz * (d * 0.5f - 0.085f)), V(sx * (w * 0.5f - 0.15f), h - thick, sz * (d * 0.5f - 0.15f)), foot, foot * 1.75f);
    }

    /// <summary>A writing desk: rounded top, a drawer pedestal on the left with soft fronts, two turned legs on the right.</summary>
    public static void Desk(Pen40 top, Pen40 body, Pen40 front, Pen40 knob, float w, float d, float h)
    {
        top.Slab(V(0, h - 0.03f, 0), w, 0.06f, d, 0.12f, 0.024f, 5);
        float px = -w * 0.5f + 0.34f, ph = h - 0.14f;
        body.Slab(V(px, 0.08f + ph * 0.5f, 0.01f), 0.52f, ph, d - 0.1f, 0.06f, 0.03f);
        for (int i = 0; i < 3; i++)
        {
            float y = 0.215f + i * (ph - 0.03f) / 3f;
            front.Panel(V(px, y, -d * 0.5f + 0.045f), 0.44f, (ph - 0.09f) / 3f, 0.03f, 0.035f, 0.035f, 0.012f, 3);
            knob.Ball(V(px, y + 0.01f, -d * 0.5f + 0.015f), V(0.05f, 0.05f, 0.04f), 10);
        }
        foreach (float sx in new[] { -1f, 1f }) foreach (float sz in new[] { -1f, 1f })
            body.Leg(V(px + sx * 0.2f, 0f, sz * (d * 0.5f - 0.12f)), V(px + sx * 0.2f, 0.1f, sz * (d * 0.5f - 0.12f)), 0.022f, 0.034f, 8);
        foreach (float sz in new[] { -1f, 1f }) body.Leg(V(w * 0.5f - 0.08f, 0f, sz * (d * 0.5f - 0.09f)), V(w * 0.5f - 0.13f, h - 0.06f, sz * (d * 0.5f - 0.13f)), 0.024f, 0.045f);
        body.Panel(V(0.22f, h - 0.3f, d * 0.5f - 0.09f), w - 0.72f, 0.42f, 0.03f, 0.05f, 0.14f, 0.012f, 4);
    }

    // ================================================================ beds (head at +z)

    /// <summary>A bed: a rounded frame on feet, a soft mattress, a puffy duvet with a turned-down sheet, an upholstered arched headboard between round posts, pillows.</summary>
    public static void Bed(Pen40 frame, Pen40 pad, Pen40 sheet, Pen40 duvet, float W, float D, float H, bool footboard)
    {
        float w = W - 0.05f, d = D - 0.05f, hz = d * 0.5f - 0.075f;
        frame.Slab(V(0, 0.235f, -0.01f), w - 0.04f, 0.17f, d - 0.04f, 0.14f, 0.055f);
        foreach (float sx in new[] { -1f, 1f })
        {
            frame.Leg(V(sx * (w * 0.5f - 0.13f), 0f, -d * 0.5f + 0.13f), V(sx * (w * 0.5f - 0.13f), 0.17f, -d * 0.5f + 0.13f), 0.035f, 0.055f);
            // the head posts, with a round knob
            float x = sx * (w * 0.5f - 0.075f);
            frame.Turned(V(x, 0f, hz), new[] { V2(0, 0), V2(0.04f, 0), V2(0.052f, 0.03f), V2(0.055f, H - 0.08f), V2(0.07f, H - 0.06f), V2(0.07f, H - 0.04f), V2(0.045f, H - 0.02f), V2(0, H - 0.015f) }, 12);
            frame.Ball(V(x, H + 0.03f, hz), V(0.115f, 0.105f, 0.115f), 12);
        }
        float hw = w - 0.2f;
        frame.Panel(V(0, (0.14f + H + 0.07f) * 0.5f, hz + 0.01f), hw, H - 0.07f, 0.07f, Mathf.Min(0.42f, H * 0.45f), 0.03f, 0.03f, 8);
        pad.Panel(V(0, H * 0.67f + 0.04f, hz - 0.045f), hw - 0.2f, H * 0.6f, 0.07f, Mathf.Min(0.34f, H * 0.36f), 0.05f, 0.034f, 8);
        if (footboard)
        {
            float fz = -d * 0.5f + 0.06f;
            frame.Panel(V(0, 0.36f, fz), w - 0.1f, 0.36f, 0.075f, 0.17f, 0.04f, 0.03f, 6);
        }
        sheet.Soft(V(0, 0.385f, -0.05f), V(w - 0.11f, 0.22f, d - 0.19f), 0.14f, 0.45f, 0, 0, 0, 28, 8);
        float zFoot = -d * 0.5f + (footboard ? 0.1f : 0.04f), L = d * 0.63f, zc = zFoot + L * 0.5f;
        duvet.Soft(V(0, 0.45f, zc), V(w - 0.015f, 0.25f, L), 0.18f, 0.6f, 0, 0, 0, 32, 10);
        sheet.Soft(V(0, 0.54f, zFoot + L - 0.085f), V(w - 0.02f, 0.1f, 0.24f), 0.2f, 0.9f, 0, 0, 0, 28, 8);   // the turned-down edge
    }

    public static void Pillow(Pen40 p, Vector3 at, Vector3 size, float tilt, float turn)
    {
        p.Soft(at, size, 0.38f, 0.85f, tilt, turn, 0, 22, 8);
    }

    // ================================================================ rugs (flat, under 0.055 m)

    static void RugSlab(Pen40 p, float w, float d, float r, float top)
    {
        p.Add(Geo.Loft(i => Geo.RoundRect(w, d, r, i, 5), new[] { V2(0, 0), V2(0.004f, top * 0.7f), V2(0.018f, top) }, false, true), Matrix4x4.identity);
    }

    static void RugRound(Pen40 p, float rx, float rz, float top, int n, int lobes = 0, float amp = 0f)
    {
        p.Add(Geo.Loft(i => Geo.Round(rx, rz, n, lobes, amp, i), new[] { V2(0, 0), V2(0.004f, top * 0.7f), V2(0.018f, top) }, false, true), Matrix4x4.identity);
    }

    static Pen40 Moved(Pen40 p, float x, float y, float z) { return p.In(Matrix4x4.Translate(V(x, y, z))); }

    /// <summary>A rectangular rug with round corners: an outer field, a band, an inner field (and a fine line), stacked a few millimetres apart.</summary>
    public static void Rug(Pen40 edge, Pen40 band, Pen40 field, Vector3 c, float w, float d, float top = 0.03f)
    {
        float r = Mathf.Min(w, d) * 0.14f;
        float b1 = Mathf.Clamp(Mathf.Min(w, d) * 0.07f, 0.07f, 0.2f);
        RugSlab(Moved(edge, c.x, c.y, c.z), w, d, r, top);
        RugSlab(Moved(band, c.x, c.y, c.z), w - b1 * 2f, d - b1 * 2f, r - b1 * 0.5f, top + 0.003f);
        RugSlab(Moved(edge, c.x, c.y, c.z), w - b1 * 3.1f, d - b1 * 3.1f, r - b1 * 0.9f, top + 0.006f);
        RugSlab(Moved(field, c.x, c.y, c.z), w - b1 * 3.7f, d - b1 * 3.7f, r - b1, top + 0.009f);
    }

    /// <summary>A scalloped round rug with rings.</summary>
    public static void RoundRug(Pen40 a, Pen40 b, Vector3 c, float R, float top = 0.03f)
    {
        int lobes = Mathf.RoundToInt(R * 16f);
        RugRound(Moved(a, c.x, c.y, c.z), R, R, top, lobes * 6, lobes, R * 0.05f);
        float[] k = { 0.8f, 0.62f, 0.4f, 0.22f };
        for (int i = 0; i < k.Length; i++) RugRound(Moved(i % 2 == 0 ? b : a, c.x, c.y, c.z), R * k[i], R * k[i], top + 0.0035f * (i + 1), i < 2 ? 48 : 32);
    }

    /// <summary>Her round rug: a scalloped edge, one thin border line and a scatter of small flowers; no rings, so it does not read as a target.</summary>
    public static void FlowerRug(Pen40 ground, Pen40 flower, float R, float top = 0.03f)
    {
        int lobes = Mathf.RoundToInt(R * 16f);
        RugRound(ground, R, R, top, lobes * 6, lobes, R * 0.05f);
        RugRound(flower, R * 0.84f, R * 0.84f, top + 0.004f, 56);
        RugRound(ground, R * 0.79f, R * 0.79f, top + 0.008f, 56);
        for (int i = -3; i <= 3; i++)
            for (int j = -3; j <= 3; j++)
            {
                float x = (i + ((j & 1) == 0 ? 0f : 0.5f)) * R * 0.34f, z = j * R * 0.3f;
                if (x * x + z * z > R * R * 0.42f) continue;
                RugRound(Moved(flower, x, 0f, z), R * 0.065f, R * 0.065f, top + 0.012f, 15, 5, R * 0.018f);
            }
    }

    public static void RugBig(Pen40 edge, Pen40 band, Pen40 line, Pen40 centre, float W, float D)
    {
        float lx = W - 0.22f, lz = D - 0.04f;
        RugSlab(edge, lx, lz, 0.22f, 0.03f);
        RugSlab(band, lx - 0.34f, lz - 0.34f, 0.16f, 0.033f);
        RugSlab(line, lx - 0.78f, lz - 0.78f, 0.12f, 0.036f);
        RugSlab(band, lx - 0.9f, lz - 0.9f, 0.09f, 0.039f);
        RugRound(line, 0.98f, 0.66f, 0.043f, 48, 12, 0.07f);
        RugRound(edge, 0.7f, 0.46f, 0.047f, 40);
        RugRound(centre, 0.4f, 0.26f, 0.051f, 32, 8, 0.045f);
        for (int i = 0; i < 15; i++)   // tassels at both short ends
        {
            float z = -lz / 2f + 0.22f + i * (lz - 0.44f) / 14f;
            foreach (float s in new[] { -1f, 1f }) line.Tube(0.012f, 0.014f, 5, V(s * (lx * 0.5f - 0.02f), 0.013f, z), V(s * (lx * 0.5f + 0.085f), 0.013f, z));
        }
    }

    public static void RugStar(Pen40 ground, Pen40 trim, Pen40 star, float R)
    {
        int lobes = 24;
        RugRound(ground, R, R, 0.03f, lobes * 6, lobes, R * 0.045f);
        RugRound(trim, R * 0.86f, R * 0.86f, 0.034f, 56);
        RugRound(ground, R * 0.8f, R * 0.8f, 0.037f, 56);
        star.Add(Geo.Loft(i => Geo.Star(R * 0.76f, R * 0.38f, 5, 16, i), new[] { V2(0, 0), V2(0.004f, 0.034f), V2(0.016f, 0.045f) }, false, true), Matrix4x4.identity);
        trim.Add(Geo.Loft(i => Geo.Star(R * 0.42f, R * 0.21f, 5, 16, i), new[] { V2(0, 0), V2(0.004f, 0.04f), V2(0.014f, 0.049f) }, false, true), Matrix4x4.identity);
    }

    public static void Runner(Pen40 ground, Pen40 stripe, Pen40 accent, Pen40 line, float W, float D)
    {
        float lx = W - 0.2f, lz = D - 0.06f;
        RugSlab(ground, lx, lz, 0.2f, 0.028f);
        for (int i = -2; i <= 2; i++) RugSlab(Moved(stripe, i * 0.6f, 0, 0), 0.22f, lz - 0.16f, 0.1f, 0.033f);
        for (int i = -2; i < 2; i++) RugSlab(Moved(accent, i * 0.6f + 0.3f, 0, 0), 0.09f, lz - 0.2f, 0.045f, 0.032f);
        for (int i = 0; i < 9; i++)
        {
            float z = -lz / 2f + 0.14f + i * (lz - 0.28f) / 8f;
            foreach (float s in new[] { -1f, 1f }) line.Tube(0.012f, 0.014f, 5, V(s * (lx * 0.5f - 0.02f), 0.013f, z), V(s * (lx * 0.5f + 0.075f), 0.013f, z));
        }
    }

    /// <summary>A door mat or plinth mat: rim and field with round corners (c is at floor level).</summary>
    public static void Mat(Pen40 rim, Pen40 field, Vector3 c, float w, float d, float top, float border)
    {
        float r = Mathf.Min(w, d) * 0.16f;
        RugSlab(Moved(rim, c.x, c.y, c.z), w, d, r, top);
        RugSlab(Moved(field, c.x, c.y, c.z), w - border * 2f, d - border * 2f, Mathf.Max(0.02f, r - border), top + 0.006f);
    }

    // ================================================================ lamps

    /// <summary>An open bell shade with a rim bead at both edges, its bottom at y. The inside is drawn too.</summary>
    public static void Shade(Pen40 shade, Pen40 trim, Vector3 at, float bottom, float top, float h, int seg = 24)
    {
        var outer = new List<Vector2>();
        for (int i = 0; i <= 6; i++) { float t = i / 6f; outer.Add(V2(Mathf.Lerp(bottom, top, 1f - Mathf.Cos(t * Mathf.PI * 0.5f)), h * Mathf.Sin(t * Mathf.PI * 0.5f) * 0.35f + h * t * 0.65f)); }
        shade.Turned(at, outer.ToArray(), seg);
        var inner = new List<Vector2>();
        for (int i = outer.Count - 1; i >= 0; i--) inner.Add(V2(outer[i].x - 0.008f, outer[i].y - 0.004f));
        shade.Turned(at, inner.ToArray(), seg);
        if (trim.R == null) return;
        foreach (var ring in new[] { V2(bottom, 0.004f) })
        {
            var prof = new Vector2[7];
            for (int i = 0; i <= 6; i++) { float a = 2f * Mathf.PI * i / 6f - Mathf.PI; prof[i] = V2(ring.x - 0.004f + Mathf.Cos(a) * 0.012f, ring.y + Mathf.Sin(a) * 0.012f); }
            trim.Turned(at, prof, seg);
        }
        shade.Turned(at + V(0, h - 0.014f, 0), new[] { V2(top - 0.004f, 0), V2(0.015f, 0.022f), V2(0, 0.022f) }, seg);
    }

    public static void FloorLamp(Pen40 foot, Pen40 brass, Pen40 shade)
    {
        foot.Turned(V(0, 0, 0), new[] { V2(0, 0), V2(0.17f, 0), V2(0.185f, 0.018f), V2(0.17f, 0.038f), V2(0.11f, 0.06f), V2(0.05f, 0.085f), V2(0.024f, 0.13f), V2(0, 0.13f) }, 24);
        brass.Turned(V(0, 0.1f, 0), new[] { V2(0.016f, 0), V2(0.016f, 0.66f), V2(0.034f, 0.7f), V2(0.034f, 0.73f), V2(0.016f, 0.77f), V2(0.013f, 1.44f), V2(0, 1.44f) }, 12);
        brass.Ball(V(0, 1.79f, 0), V(0.045f, 0.05f, 0.045f), 10);
        brass.Tube(0.006f, 0.006f, 5, V(0, 1.52f, 0), V(0, 1.77f, 0));
        Shade(shade, brass, V(0, 1.4f, 0), 0.235f, 0.11f, 0.34f);
        shade.Ball(V(0, 1.52f, 0), V(0.14f, 0.16f, 0.14f), 10);
    }

    public static void TableLamp(Pen40 jug, Pen40 brass, Pen40 shade)
    {
        jug.Turned(V(0, 0, 0), new[] { V2(0, 0), V2(0.075f, 0), V2(0.085f, 0.018f), V2(0.07f, 0.035f), V2(0.115f, 0.075f), V2(0.14f, 0.135f), V2(0.12f, 0.2f), V2(0.065f, 0.25f), V2(0.035f, 0.285f), V2(0.04f, 0.31f), V2(0, 0.312f) }, 22);
        brass.Turned(V(0, 0.3f, 0), new[] { V2(0.012f, 0), V2(0.012f, 0.07f), V2(0, 0.07f) }, 8);
        Shade(shade, brass, V(0, 0.315f, 0), 0.215f, 0.12f, 0.235f);
        shade.Ball(V(0, 0.4f, 0), V(0.11f, 0.12f, 0.11f), 10);
        brass.Ball(V(0, 0.57f, 0), V(0.04f, 0.045f, 0.04f), 8);
    }

    // ================================================================ shelves (front -z; x centred, z from -d/2 to d/2)

    /// <summary>A bookcase frame: sides with rounded tops, a crown board with a soft arch, a plinth, a back and round-nosed shelves at the given tops.</summary>
    public static void Case(Pen40 sides, Pen40 boards, Pen40 back, float w, float h, float d, IList<float> shelfTops, bool crest = true)
    {
        float side = 0.055f, x = w * 0.5f - side * 0.5f;
        foreach (float s in new[] { -1f, 1f }) sides.Slab(V(s * x, (h - 0.03f) * 0.5f, 0), side, h - 0.03f, d - 0.015f, 0.022f, 0.02f, 2);
        boards.Slab(V(0, h - 0.035f, -0.004f), w, 0.06f, d, 0.03f, 0.024f, 2);
        sides.Slab(V(0, 0.055f, -0.008f), w - 0.05f, 0.11f, d - 0.035f, 0.02f, 0.016f, 2);
        back.Box(V(0, h * 0.5f, d * 0.5f - 0.02f), V(w - 0.07f, h - 0.08f, 0.018f), 0f, 0);
        foreach (float y in shelfTops) boards.Slab(V(0, y - 0.018f, -0.006f), w - side * 1.6f, 0.036f, d - 0.03f, 0.016f, 0.016f, 2);
        if (crest)
            foreach (float s in new[] { -1f, 1f }) boards.Ball(V(s * x, h + 0.028f, -d * 0.5f + 0.055f), V(0.075f, 0.075f, 0.075f), 10);
        float pw = (w - 0.2f) * 0.5f;
        foreach (float s in new[] { -1f, 1f }) sides.Panel(V(s * (pw * 0.5f + 0.02f), h * 0.5f, d * 0.5f - 0.012f), pw, h - 0.3f, 0.016f, 0.05f, 0.05f, 0.007f, 3);
    }
}
