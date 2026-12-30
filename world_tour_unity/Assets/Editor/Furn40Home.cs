// FURN40: her home pieces in the new shapes (Furn40Shapes). Same ids, footprints, heights and materials as Furn12BuilderA's; only the form changes.
// Each piece uses no material that its old form did not, so no piece gains a submesh (a draw). The globe and star lamps, beanbag, guitar stand and crates keep their form.
using UnityEngine;
using S = Furn40Shapes;
using Geo = WorldTour.World.Furn40Geo;

public static partial class Furn12BuilderA
{
    static Pen40 Q(Material m) { return new Pen40(P.B, P.S(m)); }

    static void Sofa40() { S.Sofa(Q(M.teal), Q(M.tealLt), Q(M.oak), Q(M.mustard), Q(M.coral), 1.955f, 0.97f, 2); }
    static void Armchair40() { S.Sofa(Q(M.coral), Q(M.cream), Q(M.oak), Q(M.mustard), default(Pen40), 0.98f, 0.96f, 1); }
    static void Chair40() { S.Chair(Q(M.oak), Q(M.mustard)); }
    static void Bench40() { S.Bench(Q(M.oak), Q(M.iron), Q(M.mint), Q(M.mustard), 1.49f); }
    static void Stool40() { S.Stool(Q(M.oak), Q(M.mustard)); }

    static void TableLow40()
    {
        S.Table(Q(M.oak), Q(M.walnut), Q(M.walnut), 1.47f, 0.97f, 0.485f, 0.3f, 0.022f);
        Q(M.pale).Slab(V(0, 0.19f, 0), 1.18f, 0.03f, 0.7f, 0.16f, 0.012f);
        Q(M.book[1]).Slab(V(-0.32f, 0.228f, 0.04f), 0.28f, 0.045f, 0.21f, 0.02f, 0.008f, 2, 0, 14f);
        Q(M.book[2]).Slab(V(-0.31f, 0.27f, 0.04f), 0.23f, 0.038f, 0.17f, 0.02f, 0.008f, 2, 0, -8f);
        Q(M.ceramicCoral).Turned(V(0.38f, 0.485f, 0f), new[] { V2(0, 0), V2(0.055f, 0), V2(0.11f, 0.05f), V2(0.118f, 0.078f), V2(0.104f, 0.08f), V2(0.085f, 0.045f), V2(0, 0.022f) }, 20);
    }

    static void TableRound40()
    {
        var top = Q(M.oak); var foot = Q(M.walnut);
        top.Turned(V(0, 0.835f, 0), new[] { V2(0, 0), V2(0.44f, 0), V2(0.475f, 0.012f), V2(0.487f, 0.032f), V2(0.475f, 0.054f), V2(0.45f, 0.062f), V2(0, 0.062f) }, 40);
        foot.Turned(V(0, 0.78f, 0), new[] { V2(0, 0), V2(0.1f, 0), V2(0.22f, 0.035f), V2(0.22f, 0.06f), V2(0, 0.06f) }, 24);
        foot.Turned(V(0, 0, 0), new[] { V2(0, 0), V2(0.085f, 0.04f), V2(0.095f, 0.12f), V2(0.06f, 0.2f), V2(0.085f, 0.4f), V2(0.11f, 0.5f), V2(0.055f, 0.66f), V2(0.09f, 0.8f), V2(0, 0.8f) }, 20);
        for (int i = 0; i < 4; i++)
        {
            var o = foot.In(Matrix4x4.Rotate(Quaternion.Euler(0, 45f + i * 90f, 0)));
            o.Bent(0.03f, 8, 6, V(0.05f, 0.16f, 0), V(0.19f, 0.13f, 0), V(0.3f, 0.05f, 0), V(0.36f, 0.032f, 0));
        }
        Q(M.brass).Turned(V(0, 0.5f, 0), new[] { V2(0.1f, 0), V2(0.122f, 0.012f), V2(0.1f, 0.026f) }, 20);
    }

    static void Desk40()
    {
        S.Desk(Q(M.oak), Q(M.oak), Q(M.pale), Q(M.brass), 1.97f, 0.97f, 0.775f);
        Q(M.book[1]).Slab(V(0.45f, 0.792f, -0.1f), 0.32f, 0.03f, 0.23f, 0.02f, 0.008f, 2, 0, 12f);
        Q(M.cream).Slab(V(0.45f, 0.813f, -0.1f), 0.28f, 0.014f, 0.2f, 0.012f, 0.004f, 2, 0, 12f);
        Q(M.ceramicTeal).Turned(V(0.78f, 0.775f, 0.22f), new[] { V2(0, 0), V2(0.04f, 0), V2(0.055f, 0.03f), V2(0.05f, 0.1f), V2(0.056f, 0.115f), V2(0.044f, 0.115f), V2(0, 0.09f) }, 16);
        Q(M.book[0]).Tube(0.008f, 0.008f, 6, V(0.77f, 0.87f, 0.22f), V(0.74f, 0.99f, 0.23f));
        Q(M.book[2]).Tube(0.008f, 0.008f, 6, V(0.79f, 0.87f, 0.22f), V(0.83f, 0.985f, 0.21f));
    }

    static void TableDining40()
    {
        S.Table(Q(M.oak), Q(M.walnut), Q(M.walnut), 1.98f, 1.47f, 0.805f, 0.42f, 0.034f, 0.065f);
        Q(M.cream).Slab(V(0, 0.809f, 0), 0.4f, 0.01f, 1.42f, 0.05f, 0.004f, 3);
        Q(M.ceramicCream).Turned(V(0, 0.813f, 0.1f), new[] { V2(0, 0), V2(0.08f, 0), V2(0.11f, 0.02f), V2(0.19f, 0.07f), V2(0.2f, 0.085f), V2(0.18f, 0.085f), V2(0.1f, 0.045f), V2(0, 0.035f) }, 22);
        Q(M.coral).Ball(V(-0.055f, 0.91f, 0.08f), V(0.13f, 0.125f, 0.13f), 12);
        Q(M.mustard).Ball(V(0.06f, 0.91f, 0.14f), V(0.13f, 0.125f, 0.13f), 12);
        Q(M.sage).Ball(V(0.015f, 0.93f, 0.04f), V(0.12f, 0.13f, 0.12f), 12);
    }

    static void TableSide40()
    {
        var top = Q(M.oak); var leg = Q(M.brass);
        top.Turned(V(0, 0.515f, 0), new[] { V2(0, 0), V2(0.195f, 0), V2(0.228f, 0.012f), V2(0.236f, 0.03f), V2(0.228f, 0.048f), V2(0.205f, 0.055f), V2(0, 0.055f) }, 28);
        for (int i = 0; i < 3; i++)
        {
            float a = (90f + i * 120f) * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
            leg.Bent(0.016f, 8, 5, V(0.215f * c, 0.016f, 0.215f * s), V(0.12f * c, 0.2f, 0.12f * s), V(0.105f * c, 0.36f, 0.105f * s), V(0.14f * c, 0.515f, 0.14f * s));
        }
        top.Turned(V(0, 0.18f, 0), new[] { V2(0, 0), V2(0.135f, 0), V2(0.152f, 0.015f), V2(0.135f, 0.03f), V2(0, 0.03f) }, 24);
    }

    static void Bed40(float W, float D, float H, Material frame, Material blanket, int pillows, int style)
    {
        var f = Q(frame);
        if (style == 1)
        {
            // the day bed: a low frame, a curved back along the head end and one rolled arm, two bolsters
            S.Bed(f, Q(M.pale), Q(M.cream), Q(blanket), W, D, H, false);
            f.Panel(V(-W * 0.5f + 0.07f, 0.4f, 0f), D - 0.16f, 0.5f, 0.075f, 0.22f, 0.04f, 0.03f, 7, 0, 90f);
            Bolster40(Q(M.cream), Q(M.sky), V(0.08f, 0.66f, D * 0.5f - 0.27f), W * 0.56f, 0.11f);
            Bolster40(Q(M.sky), Q(M.cream), V(0.08f, 0.65f, -D * 0.5f + 0.24f), W * 0.53f, 0.095f);
            return;
        }
        S.Bed(f, Q(M.pale), Q(M.cream), Q(blanket), W, D, H, true);
        float py = 0.6f, pz = D / 2f - 0.34f;
        if (pillows == 1) S.Pillow(Q(M.linen), V(0, py, pz), V(0.92f, 0.19f, 0.42f), -16f, 0f);
        else
        {
            var p = Q(M.linen);
            S.Pillow(p, V(-W * 0.2f, py, pz), V(0.76f, 0.2f, 0.44f), -16f, 4f);
            S.Pillow(p, V(W * 0.2f, py, pz), V(0.76f, 0.2f, 0.44f), -16f, -4f);
            S.Pillow(Q(M.rose), V(-W * 0.2f, py + 0.08f, pz - 0.26f), V(0.42f, 0.16f, 0.32f), -26f, 10f);
            S.Pillow(Q(M.mustard), V(W * 0.2f, py + 0.08f, pz - 0.26f), V(0.36f, 0.15f, 0.3f), -26f, -12f);
        }
    }

    /// <summary>A round bolster lying along x: a full cylinder with soft ends and a button on each.</summary>
    static void Bolster40(Pen40 body, Pen40 button, Vector3 c, float len, float r)
    {
        float l = len * 0.5f;
        var lying = body.In(Matrix4x4.TRS(c, Quaternion.Euler(0f, 0f, -90f), Vector3.one));
        lying.Turned(Vector3.zero, new[] { V2(0, -l), V2(r * 0.55f, -l + 0.004f), V2(r * 0.9f, -l + 0.025f), V2(r, -l + 0.07f), V2(r * 0.96f, 0), V2(r, l - 0.07f), V2(r * 0.9f, l - 0.025f), V2(r * 0.55f, l - 0.004f), V2(0, l) }, 18);
        foreach (float s in new[] { -1f, 1f }) button.Ball(c + V(s * l, 0, 0), V(0.035f, r * 0.7f, r * 0.7f), 10);
    }

    static void Beanbag40()
    {
        Q(M.rose).Add(Geo.Beanbag(0.47f, 0.56f, 40, 16), Matrix4x4.identity);
        var pink = Q(M.pink);
        for (int i = 0; i < 6; i++)
        {
            var seam = new Vector3[9];
            for (int j = 0; j < 9; j++) seam[j] = Geo.BeanbagPoint(0.47f, 0.56f, Mathf.PI * (i / 3f + 1f / 6f), 0.14f + 0.86f * j / 8f) * 1.004f;
            pink.Tube(0.006f, 0.006f, 5, seam);
        }
        pink.Ball(Geo.BeanbagPoint(0.47f, 0.56f, 0f, 1f) + V(0, 0.008f, 0), V(0.1f, 0.04f, 0.1f), 10);
    }

    static void Bunk40(float W, float D)
    {
        var oak = Q(M.oak);
        float px = W / 2f - 0.065f, pz = D / 2f - 0.065f;
        foreach (float sx in new[] { -1f, 1f }) foreach (float sz in new[] { -1f, 1f })
        {
            oak.Turned(V(sx * px, 0, sz * pz), new[] { V2(0, 0), V2(0.045f, 0), V2(0.055f, 0.03f), V2(0.055f, 1.86f), V2(0, 1.87f) }, 14);
            oak.Ball(V(sx * px, 1.9f, sz * pz), V(0.13f, 0.11f, 0.13f), 12);
        }
        foreach (float y in new[] { 0.28f, 1.25f })
        {
            oak.Slab(V(0, y, 0), W - 0.11f, 0.13f, D - 0.11f, 0.1f, 0.04f);
            Q(M.cream).Soft(V(0, y + 0.13f, 0), V(W - 0.18f, 0.2f, D - 0.18f), 0.14f, 0.45f, 0, 0, 0, 28, 8);
            Q(y < 1f ? M.sky : M.coral).Soft(V(0, y + 0.2f, -0.3f), V(W - 0.13f, 0.2f, 1.8f), 0.18f, 0.6f, 0, 0, 0, 30, 8);
            S.Pillow(Q(M.linen), V(0, y + 0.27f, D / 2f - 0.34f), V(0.76f, 0.17f, 0.4f), -14f, 0f);
        }
        oak.Panel(V(0, 1.68f, D / 2f - 0.075f), W - 0.18f, 0.36f, 0.04f, 0.17f, 0.03f, 0.016f, 6);
        oak.Panel(V(0, 0.62f, D / 2f - 0.075f), W - 0.18f, 0.4f, 0.04f, 0.19f, 0.03f, 0.016f, 6);
        oak.Slab(V(0, 1.6f, -D / 2f + 0.065f), W - 0.62f, 0.09f, 0.045f, 0.02f, 0.02f, 2);
        foreach (float sx in new[] { -1f, 1f }) oak.Tube(0.028f, 0.028f, 8, V(sx * px, 1.6f, -pz), V(sx * px, 1.6f, pz));
        var wal = Q(M.walnut);
        foreach (float x in new[] { 0.52f, 0.84f }) wal.Tube(0.028f, 0.028f, 8, V(x, 0.03f, -D / 2f + 0.032f), V(x, 1.56f, -D / 2f + 0.032f));
        for (int i = 0; i < 5; i++) wal.Tube(0.02f, 0.02f, 8, V(0.52f, 0.25f + i * 0.25f, -D / 2f + 0.032f), V(0.84f, 0.25f + i * 0.25f, -D / 2f + 0.032f));
    }

    static void LampFloor40()
    {
        S.FloorLamp(Q(M.iron), Q(M.brass), Q(M.shade));
        MakeLight(V(0, 1.6f, -0.02f), 0.95f, 2.6f);
    }

    static void LampTable40()
    {
        S.TableLamp(Q(M.ceramicTeal), Q(M.brass), Q(M.shade));
        MakeLight(V(0, 0.44f, -0.02f), 0.7f, 1.7f);
    }

    static void RugRound40(float W) { S.FlowerRug(Q(M.rose), Q(M.cream), W / 2f - 0.02f); }
    static void RugBig40(float W, float D) { S.RugBig(Q(M.navy), Q(M.sky), Q(M.cream), Q(M.mustard), W, D); }
    static void RugStar40(float W) { S.RugStar(Q(M.lilac), Q(M.cream), Q(M.mustard), W / 2f - 0.02f); }
    static void RugRunner40(float W, float D) { S.Runner(Q(M.mint), Q(M.cream), Q(M.coral), Q(M.navy), W, D); }

    static void ShelfBooks40()
    {
        var rnd = new System.Random(7);
        S.Case(Q(M.walnut), Q(M.oak), Q(M.walnut), 1.99f, 1.99f, 0.47f, new[] { 0.6f, 1.07f, 1.53f });
        float[] bottoms = { 0.11f, 0.6f, 1.07f, 1.53f };
        float[] limit = { 0.88f, 0.3f, 0.88f, -0.35f };
        for (int row = 0; row < 4; row++)
        {
            float x = -0.89f, y0 = bottoms[row];
            int lean = row == 1 ? 12 : (row == 2 ? 16 : -1);
            for (int i = 0; i < 40 && x < limit[row]; i++)
            {
                float w = 0.04f + (float)rnd.NextDouble() * 0.04f, h = 0.26f + (float)rnd.NextDouble() * 0.12f, d = 0.23f + (float)rnd.NextDouble() * 0.06f;
                var bm = Q(M.book[rnd.Next(M.book.Length)]);
                if (i == lean)
                {
                    float ang = 16f, sa = Mathf.Sin(ang * Mathf.Deg2Rad), ca = Mathf.Cos(ang * Mathf.Deg2Rad);
                    bm.Box(V(x + h * 0.5f * sa + w * 0.5f, y0 + h * 0.5f * ca + 0.01f, 0.0f), V(w, h, d), 0f, 0, 0, 0, -ang);
                    x += h * sa + w + 0.02f;
                    continue;
                }
                bm.Box(V(x + w * 0.5f, y0 + h * 0.5f, 0.0f), V(w, h, d), 0f, 0);
                x += w + 0.004f + (rnd.NextDouble() < 0.15 ? 0.03f : 0f);
            }
            if (row == 1 || row == 3)
            {
                float at = row == 1 ? 0.55f : 0.3f;
                Q(M.book[3]).Box(V(at, y0 + 0.022f, 0f), V(0.33f, 0.045f, 0.24f), 0.008f, 1, 0, 5f);
                Q(M.book[1]).Box(V(at, y0 + 0.062f, 0f), V(0.29f, 0.035f, 0.22f), 0.008f, 1, 0, -8f);
                var pot = Q(row == 1 ? M.coral : M.ceramicTeal);
                pot.Turned(V(at + 0.3f, y0, 0f), new[] { V2(0, 0), V2(0.055f, 0), V2(0.105f, 0.06f), V2(0.095f, 0.14f), V2(0.045f, 0.19f), V2(0.055f, 0.22f), V2(0, 0.215f) }, 16);
                if (row == 3) Q(M.iron).Box(V(-0.28f, y0 + 0.1f, 0f), V(0.018f, 0.2f, 0.16f), 0.006f, 1);
            }
        }
    }

    static void ShelfCubby40()
    {
        var wood = Q(M.pale);
        foreach (float sx in new[] { -1f, 1f }) foreach (float sz in new[] { -1f, 1f })
            Q(M.oak).Leg(V(sx * 0.43f, 0f, sz * 0.18f), V(sx * 0.4f, 0.13f, sz * 0.165f), 0.018f, 0.032f, 8);
        foreach (float sx in new[] { -1f, 1f }) wood.Slab(V(sx * 0.47f, 0.655f, 0f), 0.05f, 1.07f, 0.46f, 0.022f, 0.02f, 3);
        wood.Slab(V(0, 0.65f, 0.01f), 0.032f, 1.04f, 0.42f, 0.012f, 0.012f, 2);
        foreach (float y in new[] { 0.14f, 0.515f, 0.9f }) wood.Slab(V(0, y, 0f), 0.92f, 0.032f, 0.44f, 0.012f, 0.012f, 2);
        wood.Slab(V(0, 1.19f, -0.003f), 0.995f, 0.055f, 0.475f, 0.05f, 0.024f, 3);
        Q(M.mint).Box(V(0, 0.66f, 0.21f), V(0.92f, 1.04f, 0.016f), 0f, 0);
        Q(M.coral).Soft(V(-0.24f, 0.28f, -0.02f), V(0.4f, 0.25f, 0.36f), 0.3f, 0.45f);
        Q(M.cream).Slab(V(-0.24f, 0.42f, -0.02f), 0.38f, 0.03f, 0.33f, 0.08f, 0.012f, 3);
        Q(M.rose).Ball(V(0.24f, 0.63f, 0f), V(0.21f, 0.2f, 0.21f), 14);
        Q(M.mustard).Soft(V(-0.24f, 1.03f, -0.02f), V(0.4f, 0.23f, 0.36f), 0.3f, 0.45f);
        Q(M.book[1]).Box(V(-0.24f, 0.552f, 0f), V(0.3f, 0.045f, 0.22f), 0.008f, 1, 0, 8f);
        Q(M.book[4]).Box(V(0.18f, 1.03f, 0f), V(0.045f, 0.23f, 0.22f), 0.008f, 1);
        Q(M.book[0]).Box(V(0.23f, 1.02f, 0f), V(0.045f, 0.21f, 0.2f), 0.008f, 1);
        Q(M.book[6]).Box(V(0.29f, 1.01f, 0f), V(0.045f, 0.19f, 0.2f), 0.008f, 1, 0, 0, 9f);
    }

    static void ShelfJars40()
    {
        S.Case(Q(M.oak), Q(M.oak), Q(M.pale), 1.49f, 1.585f, 0.47f, new[] { 0.578f, 1.098f });
        float[] ys = { 0.11f, 0.578f, 1.098f };
        int k = 0;
        for (int row = 0; row < 3; row++)
            for (int i = 0; i < 3; i++)
            {
                bool big = (i + row) % 2 == 0;
                float x = -0.45f + i * 0.45f + (row == 1 ? 0.04f : 0f);
                Jar(V(x, ys[row], -0.01f), big, k++);
            }
    }
}
