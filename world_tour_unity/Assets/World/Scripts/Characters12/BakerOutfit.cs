using System.Collections.Generic;
using UnityEngine;
using WorldTour.Core.Meta;

namespace WorldTour.World.Characters12
{
    /// <summary>
    /// POL34: in the bakery she wears a white baker's hat and an apron over whatever she has on. Both are part of her one body mesh (no extra draw call, no new
    /// material). Nothing is saved and nothing is in the wardrobe: <see cref="For"/> only changes the look handed to the body of a Star standing in the bakery
    /// scene, so every other scene builds her from the saved look. The hat takes the place of a worn hat, and the hair is tucked as under a cap. Off: false.
    /// </summary>
    public static class BakerOutfit
    {
        public static bool On = true;
        /// <summary>Not a catalogue id: it exists only on a built body.</summary>
        public const string HatId = "hat:baker", HatKey = "baker";
        public const string Scene = "Bake22";

        static readonly Color White = new Color(0.97f, 0.955f, 0.92f), Band = new Color(0.86f, 0.82f, 0.74f);

        /// <summary>The look to build in <paramref name="scene"/>: the same object elsewhere (and when off), a copy with the baker's hat in the bakery.</summary>
        public static AvatarLook For(AvatarLook look, string scene)
        {
            if (!On || look == null || scene != Scene) return look;
            AvatarLook l = look.Clone();
            l.Hat = new AvatarPick(HatId, 0);
            return l;
        }

        // ---------------------------------------------------------------- the hat (head frame, after the hair)

        internal static void Hat(Build12 b, Human12.Rig rig, Vector2 ring)
        {
            Vector3 hc = rig.HeadC;
            float R = rig.HeadR.y;
            Mat12 cloth = Mat12.Cloth(White, 0, 0.1f), band = Mat12.Cloth(Band, 0, 0.1f);
            var tmp = new List<Ring>(64);
            // the band round her head, then the puffed crown above it
            var rings = new List<Ring>(32);
            float y0 = hc.y + R * 0.3f, y1 = hc.y + R * 0.66f;
            Kit12.Path(rings, new[] { new Vector3(0f, y0, hc.z), new Vector3(0f, y1, hc.z - 0.004f) }, 4, Vector3.right,
                t => new Vector2(ring.x * 1.1f, ring.y * 1.1f), band, false, false);
            Kit12.Sweep(b, rings, 48);
            Kit12.Torus(b, tmp, new Vector3(0f, y0, hc.z), Vector3.up, Vector3.right, ring.x * 1.1f, ring.y * 1.1f, 0.014f, 0.014f, band, 40, 8);
            rings.Clear();
            Kit12.Path(rings, new[] { new Vector3(0f, y1 - R * 0.04f, hc.z - 0.004f), new Vector3(0f, hc.y + R * 1.12f, hc.z - 0.01f), new Vector3(0f, hc.y + R * 1.44f, hc.z - 0.03f) }, 12, Vector3.right,
                t => { float k = Kit12.Key(new[] { 0f, 0.5f, 0.8f, 1f }, new[] { 1.1f, 1.2f, 1.15f, 0.82f }, t); return new Vector2(ring.x * k, ring.y * k); }, cloth, false, true);
            Kit12.Sweep(b, rings, 48, (ri, a, cs, sn) => 1f + 0.035f * Mathf.Sin(a * 6.2831853f * 10f));   // soft pleats
        }

        // ---------------------------------------------------------------- the apron (model space, after the clothes, before the head)

        public const int Rows = 20, Cols = 11;

        /// <summary>Row heights (top first) and half widths: a narrow bib from the chest, wider from the waist down to just above the knees.</summary>
        public static void Shape(Prop12 p, float[] y, float[] hw)
        {
            float H = p.H, top = p.ChestY + 0.012f * H, waist = p.WaistY, hem = Mathf.Lerp(p.HipY, p.KneeY, 0.72f);
            float bib = p.ChestW * H * 0.56f, skirt = p.HipW * H * 0.9f;
            for (int r = 0; r < Rows; r++)
            {
                y[r] = Mathf.Lerp(top, hem, r / (float)(Rows - 1));
                hw[r] = y[r] >= waist ? Mathf.Lerp(bib * 0.86f, bib, Mathf.InverseLerp(top, waist, y[r])) : Mathf.Lerp(bib, skirt, Kit12.Smooth(waist, p.HipY, y[r]));
            }
        }

        /// <summary>
        /// The front of what she wears, on the apron's grid: at each point the foremost surface nearby among the first <paramref name="count"/> triangle corners of
        /// <paramref name="t"/> (so it lies over any top, coat, dress or skirt, however coarse its triangles), taut across, falling straight down like cloth where
        /// the body goes back under it, and never thinner than <paramref name="floor"/>.
        /// </summary>
        public static float[,] Front(IList<Vector3> v, IList<int> t, int count, float[] y, float[] hw, float[] floor, float drape)
        {
            var z = new float[Rows, Cols];
            for (int r = 0; r < Rows; r++) for (int c = 0; c < Cols; c++) z[r, c] = floor[r];
            float step = Rows > 1 ? (y[0] - y[Rows - 1]) / (Rows - 1) : 1f;
            float widest = 0f;
            for (int r = 0; r < Rows; r++) widest = Mathf.Max(widest, hw[r]);
            float grain = Mathf.Min(step, 2f * widest / (Cols - 1)) * 0.5f;
            for (int i = 0; i + 2 < count; i += 3)
            {
                Vector3 a = v[t[i]], b = v[t[i + 1]], c = v[t[i + 2]];
                if (a.z <= 0f && b.z <= 0f && c.z <= 0f) continue;
                if (Mathf.Min(a.y, Mathf.Min(b.y, c.y)) > y[0] + step || Mathf.Max(a.y, Mathf.Max(b.y, c.y)) < y[Rows - 1] - step) continue;
                if (Mathf.Min(a.x, Mathf.Min(b.x, c.x)) > widest * 1.2f || Mathf.Max(a.x, Mathf.Max(b.x, c.x)) < -widest * 1.2f) continue;
                float edge = Mathf.Max((a - b).magnitude, Mathf.Max((b - c).magnitude, (c - a).magnitude));
                int n = Mathf.Clamp(Mathf.CeilToInt(edge / Mathf.Max(1e-4f, grain)), 1, 24);
                for (int u = 0; u <= n; u++)
                    for (int w = 0; u + w <= n; w++) Press(z, y, hw, step, a + (b - a) * (u / (float)n) + (c - a) * (w / (float)n));
            }
            // taut across like pressed cotton: each row bows gently back from its foremost point, so a button or a fold makes no ridge and her legs no groove
            for (int r = 0; r < Rows; r++)
            {
                float m = z[r, 0];
                for (int c = 1; c < Cols; c++) m = Mathf.Max(m, z[r, c]);
                for (int c = 0; c < Cols; c++) { float u = c / (float)(Cols - 1) * 2f - 1f; z[r, c] = Mathf.Max(z[r, c], m - drape * 2f * u * u); }
            }
            for (int c = 0; c < Cols; c++)
                for (int r = 1; r < Rows; r++) z[r, c] = Mathf.Max(z[r, c], z[r - 1, c] - drape);
            return z;
        }

        /// <summary>One point of her surface pushes out the grid points round it.</summary>
        static void Press(float[,] z, float[] y, float[] hw, float step, Vector3 q)
        {
            if (q.z <= 0f) return;
            float fr = (y[0] - q.y) / step;
            for (int r = Mathf.Max(0, Mathf.CeilToInt(fr - 0.75f)); r <= Mathf.Min(Rows - 1, Mathf.FloorToInt(fr + 0.75f)); r++)
            {
                float u = (q.x + hw[r]) / (2f * hw[r]) * (Cols - 1);
                for (int c = Mathf.Max(0, Mathf.CeilToInt(u - 0.75f)); c <= Mathf.Min(Cols - 1, Mathf.FloorToInt(u + 0.75f)); c++) if (q.z > z[r, c]) z[r, c] = q.z;
            }
        }

        internal static void Apron(Build12 b, Human12.Rig rig)
        {
            Prop12 p = rig.Pr;
            float H = rig.H, lift = 0.009f * H;
            var y = new float[Rows]; var hw = new float[Rows]; var floor = new float[Rows];
            Shape(p, y, hw);
            for (int r = 0; r < Rows; r++) floor[r] = Human12.SurfZ(Mathf.Max(y[r], p.SeatY), 0f) * 0.6f;
            float[,] z = Front(b.P, b.T, b.T.Count, y, hw, floor, 0.006f * H);
            // BUILD34: the shape is taken from the rest pose; standing, her legs and the fronts of short skirts came through it below the waist, so there it stands off more
            for (int r = 0; r < Rows; r++) { float off = 0.018f * H * Kit12.Smooth(p.WaistY, p.HipY, y[r]); for (int c = 0; c < Cols; c++) z[r, c] += off; }
            Mat12 white = Mat12.Cloth(White, 0, 0.1f), trim = Mat12.Cloth(Band, 0, 0.1f);

            int from = b.Count;
            Sheet(b, z, y, hw, 0, Rows - 1, 0, Cols - 1, lift, white);
            // a pocket across the lap
            int top = Rows - 1;
            while (top > 0 && y[top] < p.HipY + 0.015f * H) top--;
            Sheet(b, z, y, hw, top, Mathf.Min(Rows - 1, top + 4), 2, Cols - 3, lift + 0.004f * H, trim);
            Skin(b, rig, from);

            // the neck strap, up from the bib's corners and round behind
            var rings = new List<Ring>(32);
            float nb = p.NeckBase, nr = p.NeckR * H;
            for (int s = -1; s <= 1; s += 2)
            {
                rings.Clear();
                int col = s < 0 ? 1 : Cols - 2;
                var a = new Vector3(s * hw[0] * 0.78f, y[0] - 0.006f * H, z[0, col] + lift);
                Vector3 m = Human12.OnFront(nb - 0.012f * H, s * nr * 1.35f, 0.022f * H);
                var up = new Vector3(s * nr * 1.3f, nb + 0.016f * H, 0f);
                Vector3 back = Human12.OnBack(nb - 0.004f * H, s * nr * 0.3f, 0.016f * H);
                Kit12.Path(rings, new[] { a, m, up, back }, 16, Vector3.right, t => new Vector2(0.011f * H, 0.004f * H), trim, true, true);
                int f = Kit12.Sweep(b, rings, 8);
                b.Skin(f, 0.02f * H, rig.Seg(rig.Chest, rig.PChest, new Vector3(0f, nb, 0f)));
            }
            // the waist tie, round over whatever she wears there (her arms are out to the sides in the rest pose, well above)
            float wide = Human12.TorsoAt(p.WaistY).x, fore = 0f, aft = 0f;
            for (int i = 0; i < from; i++)
            {
                Vector3 q = b.P[i];
                if (Mathf.Abs(q.y - p.WaistY) > 0.02f * H || Mathf.Abs(q.x) > p.ShX * H) continue;
                wide = Mathf.Max(wide, Mathf.Abs(q.x)); fore = Mathf.Max(fore, q.z); aft = Mathf.Min(aft, q.z);
            }
            int tie = b.Count;
            Kit12.Torus(b, rings, new Vector3(0f, p.WaistY, (fore + aft) * 0.5f), Vector3.up, Vector3.right, wide + 0.002f * H, (fore - aft) * 0.5f + 0.002f * H, 0.004f * H, 0.011f * H, trim, 48, 8);
            b.Skin(tie, 0.025f * H, rig.Seg(rig.Hips, rig.PHips, rig.PSpine), rig.Seg(rig.Spine, rig.PSpine, rig.PChest));
        }

        static void Sheet(Build12 b, float[,] z, float[] y, float[] hw, int r0, int r1, int c0, int c1, float lift, Mat12 m)
        {
            int rows = r1 - r0 + 1, cols = c1 - c0 + 1, start = b.Count;
            for (int r = r0; r <= r1; r++)
                for (int c = c0; c <= c1; c++)
                {
                    float x = Mathf.Lerp(-hw[r], hw[r], c / (float)(Cols - 1));
                    float dzdx = (z[r, Mathf.Min(Cols - 1, c + 1)] - z[r, Mathf.Max(0, c - 1)]) / Mathf.Max(1e-4f, 4f * hw[r] / (Cols - 1));
                    float dzdy = (z[Mathf.Max(0, r - 1), c] - z[Mathf.Min(Rows - 1, r + 1), c]) / Mathf.Max(1e-4f, 2f * (y[0] - y[1]));
                    b.Add(new Vector3(x, y[r], z[r, c] + lift), new Vector3(-dzdx, -dzdy, 1f).normalized, m, new Vector2(x, y[r]));
                }
            for (int r = 0; r + 1 < rows; r++)
                for (int c = 0; c + 1 < cols; c++)
                {
                    int v00 = start + r * cols + c, v01 = v00 + 1, v10 = v00 + cols, v11 = v10 + 1;
                    b.TriFacing(v00, v10, v11, Vector3.forward);
                    b.TriFacing(v00, v11, v01, Vector3.forward);
                }
        }

        /// <summary>Above the hips it moves with the torso; below, with the front cloth bone that follows the forward thigh (as the front of a skirt does).</summary>
        static void Skin(Build12 b, Human12.Rig rig, int from)
        {
            Prop12 p = rig.Pr;
            float H = rig.H, piv = rig.PUL[0].y != 0f ? rig.PUL[0].y : p.HipY;
            b.Skin(from, 0.025f * H, rig.Seg(rig.Hips, rig.PHips + new Vector3(0f, -0.06f * H, 0f), rig.PSpine), rig.Seg(rig.Spine, rig.PSpine, rig.PChest), rig.Seg(rig.Chest, rig.PChest, new Vector3(0f, p.NeckBase, 0f)));
            for (int i = from; i < b.Count; i++)
            {
                float yy = b.P[i].y;
                if (yy > piv + 0.01f * H) continue;
                float help = Kit12.Smooth(piv + 0.01f * H, piv - 0.07f * H, yy);
                b.SetWeights(i, rig.Hips, 1f - help, rig.SkirtF, help, rig.Hips, 0f);
            }
        }
    }
}
