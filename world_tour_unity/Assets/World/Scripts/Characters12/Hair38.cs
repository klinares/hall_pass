using UnityEngine;
using WorldTour.World.Wardrobe;

namespace WorldTour.World.Characters12
{
    /// <summary>PEOPLE38: hair as locks and strands instead of one smooth cap: ridges with light and dark between them, a parting, loose ends.</summary>
    public static partial class Hair12
    {
        /// <summary>Set only while the hair itself is built (hats use the same shell).</summary>
        static bool s_Strands;
        static float s_Part38;

        /// <summary>A lighter or darker strand of the hair's colour, by a small step (the colour stays the swatch's own).</summary>
        static Color Strand38(Color c, float k)
        {
            float lum = AvatarColors.Luma(c);
            float a = 0.016f + 0.07f * lum;
            return new Color(Mathf.Clamp01(c.r + a * k * (0.5f + c.r)), Mathf.Clamp01(c.g + a * k * (0.5f + c.g)), Mathf.Clamp01(c.b + a * k * (0.5f + c.b)), c.a);
        }

        /// <summary>How the locks run round the head: -1 (the valley between two) .. 1 (the crest).</summary>
        static float Lock38(float th, float uy) { return 0.65f * Mathf.Sin(th * 15f + 2.2f * uy + Mathf.Sin(th * 4f)) + 0.35f * Mathf.Sin(th * 27f - 3f * uy + 1.3f); }

        /// <summary>One vertex of the hair's shell: its thickness and colour by the lock it is in; the parting.</summary>
        static void Shell38(float th, float phi, float sx, float uy, ref float t, ref Color32 c32)
        {
            Color c = c32;
            float k = Lock38(th, uy), way = Kit12.Smooth(0.08f, 0.45f, sx);
            if (t > 0.004f) t *= 1f + 0.16f * k * way + 0.07f * Mathf.Sin(th * 6f + 1f) * Kit12.Smooth(0.5f, 1f, sx);
            float sheen = Mathf.Exp(-(uy - 0.52f) * (uy - 0.52f) / 0.02f);
            c = Strand38(c, k * way * 0.9f + sheen * (0.5f + 0.5f * Mathf.Sin(th * 33f)));
            if (s_Part38 > 0f && phi < 0.06f && uy > 0.45f) c = Color.Lerp(c, Strand38(c, 4f), 1f - Kit12.Smooth(0.02f, 0.06f, phi));
            c32 = c;
        }

        /// <summary>A hanging curtain or lock: ridges along it and ends cut unevenly. <paramref name="from"/> onward are its vertices, rings of <paramref name="around"/> + 1.</summary>
        static void Ends38(Build12 b, int from, int around, float ragged, float ridges, int locks, int seed)
        {
            int cols = around + 1, rows = (b.Count - from) / cols;
            for (int r = 0; r < rows; r++)
            {
                float t = s_R[r].T;
                for (int j = 0; j < cols; j++)
                {
                    int i = from + r * cols + j;
                    float a = j / (float)around * Mathf.PI * 2f;
                    float crest = Mathf.Abs(Mathf.Sin((a * locks + seed + 0.9f * Mathf.Sin(t * 4f + a * 2f)) * 0.5f));
                    Vector3 p = b.P[i], c = s_R[r].C;
                    p = c + (p - c) * (1f + ridges * (crest - 0.6f) * Kit12.Smooth(0.08f, 0.35f, t));
                    if (s_R[r].Rs > 1e-4f) p.y -= ragged * Kit12.Smooth(0.6f, 1f, t) * (0.6f * Mathf.Sin(a * (locks / 2 + 1) + seed * 2.3f) + 0.4f * Mathf.Sin(a * (locks + 3) + seed)) ;
                    b.P[i] = p;
                    b.SetColor(i, Strand38(b.C[i], (crest - 0.55f) * 1.7f));
                }
            }
        }

        /// <summary>Where the long hair's shell starts in the buffers, so the fall can be laid on it.</summary>
        static int s_ShellFrom;
        const int Az38 = 40, HeadRows38 = 11, BodyRows38 = 20;
        static readonly float[] s_Rad38 = new float[Az38];
        static readonly Color32[] s_Col38 = new Color32[Az38];
        static readonly Vector3[] s_Grid38 = new Vector3[(HeadRows38 + BodyRows38 + 1) * (Az38 + 1)];
        static readonly Color32[] s_GridC38 = new Color32[(HeadRows38 + BodyRows38 + 1) * (Az38 + 1)];

        /// <summary>
        /// Long hair as one mass: it lifts out of the shell below the crown (no edge: above that it lies just under the shell's surface), follows the back of the head,
        /// and falls down her back in locks with a gentle taper; two locks each side start inside it and come forward over the shoulders.
        /// </summary>
        static void LongHair38(Build12 b, Human12.Rig rig, Mat12 mh, Color dark, Color light, int style)
        {
            bool waves = style == 2;
            Prop12 p = rig.Pr;
            float H = p.H, s = rig.HeadS;
            Vector3 hc = rig.HeadC, hr = rig.HeadR;
            float backZ = -(p.ChestD + 0.018f) * H;
            float endY = style == 0 ? Mathf.Lerp(p.WaistY, p.ChestY, 0.35f) : (style == 1 ? Mathf.Lerp(p.WaistY, p.ChestY, 0.85f) : Mathf.Lerp(p.ChestY, p.NeckBase, 0.15f));
            float wBack = (p.ShoulderW * 0.70f * H) / s, thick = (0.02f * H) / s;
            int shellEnd = b.Count;
            const int cols = Az38 + 1;

            // rows on the head: each follows the shell's own surface at that height (its furthest point in that direction) and takes its colour
            const float elTop = 80f, elLow = -18f;
            for (int r = 0; r < HeadRows38; r++)
            {
                float el = Mathf.Lerp(elTop, elLow, r / (float)(HeadRows38 - 1)) * Mathf.Deg2Rad;
                for (int j = 0; j < Az38; j++)
                {
                    float az = j / (float)Az38 * Mathf.PI * 2f - Mathf.PI;   // 0 = the back
                    var d = new Vector3(Mathf.Cos(el) * Mathf.Sin(az), Mathf.Sin(el), -Mathf.Cos(el) * Mathf.Cos(az));
                    var de = new Vector3(d.x / hr.x, d.y / hr.y, d.z / hr.z).normalized;
                    float best = -2f, rad = 0f, near = -2f; Color32 col = dark;
                    for (int i = s_ShellFrom; i < shellEnd; i++)
                    {
                        Vector3 q = b.P[i] - hc;
                        float m = q.magnitude;
                        if (m < 1e-4f) continue;
                        float dot = Vector3.Dot(q, d) / m;
                        if (dot > near) { near = dot; col = b.C[i]; }
                        if (dot > 0.985f && m > rad) { rad = m; best = dot; }
                    }
                    if (best < -1f) rad = 1f / Mathf.Max(1e-4f, new Vector3(d.x / hr.x, d.y / hr.y, d.z / hr.z).magnitude);
                    float elD = el * Mathf.Rad2Deg;
                    float back = 1f - Kit12.Smooth(1.25f, 1.75f, Mathf.Abs(az));   // only behind the ears
                    float lift = Mathf.Lerp(-0.045f, 0.03f, Kit12.Smooth(68f, 30f, elD) * back) * hr.y;
                    float rr = rad + lift;
                    if (Mathf.Abs(az) > 2.0f) rr = rad * 0.8f;   // the front of the fall stays inside the head
                    s_Rad38[j] = rr; s_Col38[j] = col;
                    s_Grid38[r * cols + j] = hc + d * rr;
                    s_GridC38[r * cols + j] = col;
                }
            }

            // rows down her back: a path from the lower back of the head past the nape to the ends
            int last = (HeadRows38 - 1) * cols;
            Vector3 a0 = hc + V(0f, -hr.y * 0.31f, -hr.z * 0.3f);
            Vector3 c1 = rig.ToHead(new Vector3(0f, p.NeckBase + 0.02f * H, backZ * 0.85f - 0.008f * H));
            Vector3 c2 = rig.ToHead(new Vector3(0f, p.ChestY + 0.02f * H, backZ - 0.006f * H));
            Vector3 c3 = rig.ToHead(new Vector3(0f, endY, backZ - 0.002f * H));
            var path = new[] { a0, c1, c2, c3 };
            float wTop = hr.x * 1.02f;
            Vector3 p0 = Kit12.Curve(path, 0f);
            for (int r = 1; r <= BodyRows38; r++)
            {
                float t = r / (float)BodyRows38;
                Vector3 c = Kit12.Curve(path, t);
                Vector3 dir = (Kit12.Curve(path, Mathf.Min(1f, t + 0.02f)) - Kit12.Curve(path, Mathf.Max(0f, t - 0.02f))).normalized;
                Vector3 bk = Vector3.Cross(Vector3.right, dir).normalized;
                if (bk.z > 0f) bk = -bk;
                float rs = Mathf.Lerp(wTop, wBack, Kit12.Smooth(0f, 0.55f, t)) * (1f - 0.05f * t) * (1f - 0.24f * Kit12.Smooth(0.7f, 1f, t));
                float ru = Mathf.Lerp(hr.z * 0.42f, thick, Kit12.Smooth(0.05f, 0.45f, t)) * (1f - 0.6f * Kit12.Smooth(0.62f, 1f, t));
                float w = Kit12.Smooth(0f, 0.38f, t);
                for (int j = 0; j < Az38; j++)
                {
                    float az = j / (float)Az38 * Mathf.PI * 2f - Mathf.PI;
                    float cs = Mathf.Sin(az), sn = Mathf.Cos(az);
                    float wave = waves ? 1f + 0.08f * Mathf.Sin(t * 22f + cs * 2f) * Kit12.Smooth(0.2f, 0.5f, t) : 1f;
                    float crest = Mathf.Abs(Mathf.Sin((az * 13f + 0.9f * Mathf.Sin(t * 4f + az * 2f)) * 0.5f));
                    float ridge = 1f + 0.13f * (crest - 0.6f) * Kit12.Smooth(0.12f, 0.4f, t);
                    float sx = Mathf.Sign(cs) * Mathf.Pow(Mathf.Abs(cs), 0.75f), sz = Mathf.Sign(sn) * Mathf.Pow(Mathf.Abs(sn), 0.75f);
                    Vector3 fall = c + (Vector3.right * (rs * sx) + bk * (ru * sz)) * (wave * ridge);
                    Vector3 from0 = s_Grid38[last + j] + (c - p0);
                    Vector3 q = Vector3.Lerp(from0, fall, w);
                    q.y -= (waves ? 0.035f : 0.06f) * Kit12.Smooth(0.6f, 1f, t) * (0.6f * Mathf.Sin(az * 8f + 2.3f) + 0.4f * Mathf.Sin(az * 17f + 1f));
                    s_Grid38[(HeadRows38 - 1 + r) * cols + j] = q;
                    Color even = Color.Lerp(dark, light, 0.62f - 0.45f * t);
                    Color shade = Color.Lerp((Color)s_Col38[j], Strand38(even, (crest - 0.55f) * 1.6f), Kit12.Smooth(0f, 0.3f, t));
                    s_GridC38[(HeadRows38 - 1 + r) * cols + j] = shade;
                }
            }
            int rows = HeadRows38 + BodyRows38;
            // the end: closed to a point inside the last row
            Vector3 mid = Vector3.zero;
            for (int j = 0; j < Az38; j++) mid += s_Grid38[(rows - 1) * cols + j];
            mid /= Az38;
            for (int j = 0; j < Az38; j++) { s_Grid38[rows * cols + j] = mid + Vector3.down * 0.01f; s_GridC38[rows * cols + j] = s_GridC38[(rows - 1) * cols + j]; }
            rows++;
            int from = b.Count;
            for (int r = 0; r < rows; r++)
                for (int j = 0; j <= Az38; j++)
                {
                    int k = r * cols + (j % Az38);
                    b.Add(s_Grid38[k], Vector3.up, mh.With(s_GridC38[k]), new Vector2(j * 0.03f, r * 0.04f));
                }
            for (int r = 0; r < rows; r++)
            {
                Vector3 axis = Vector3.zero;
                for (int j = 0; j < Az38; j++) axis += s_Grid38[r * cols + j];
                axis /= Az38;
                if (r < HeadRows38) axis = hc;
                for (int j = 0; j <= Az38; j++)
                {
                    int jj = j % Az38, jp = (jj + 1) % Az38, jm = (jj + Az38 - 1) % Az38;
                    int rp = Mathf.Min(r + 1, rows - 1), rm = Mathf.Max(r - 1, 0);
                    Vector3 n = Vector3.Cross(s_Grid38[rp * cols + jj] - s_Grid38[rm * cols + jj], s_Grid38[r * cols + jp] - s_Grid38[r * cols + jm]);
                    Vector3 o = s_Grid38[r * cols + jj] - axis;
                    if (n.sqrMagnitude < 1e-14f) n = r == rows - 1 ? Vector3.down : o;
                    else if (Vector3.Dot(n, o) < 0f) n = -n;
                    b.N[from + r * cols + j] = n.normalized;
                }
            }
            for (int r = 0; r + 1 < rows; r++)
                for (int j = 0; j < Az38; j++)
                {
                    int v00 = from + r * cols + j, v01 = v00 + 1, v10 = v00 + cols, v11 = v10 + 1;
                    Vector3 o = b.N[v00] + b.N[v11];
                    b.TriFacing(v00, v10, v11, o);
                    b.TriFacing(v00, v11, v01, o);
                }
            for (int sd = -1; sd <= 1; sd += 2)
                for (int k = 0; k < 2; k++)
                {
                    bool thin = k == 1;
                    Vector3 t0 = hc + V(sd * rig.HeadR.x * (thin ? 0.7f : 0.74f), thin ? 0.22f : 0.16f, thin ? 0.04f : -0.08f);   // inside the shell, so it grows out of it
                                        float outX = Mathf.Max(p.ShoulderW * H * 0.62f, rig.HeadR.x * s * 0.92f) * (thin ? 0.86f : 1f);
                    Vector3 t2 = rig.ToHead(Human12.OnFront(p.NeckBase - 0.012f * H, sd * outX * (thin ? 0.6f : 0.72f), (thin ? 0.04f : 0.032f) * H));
                    Vector3 t1 = Vector3.Lerp(t0, t2, 0.5f) + V(sd * rig.HeadR.x * (thin ? 0.22f : 0.2f), 0f, thin ? -0.03f : -0.09f);   // back toward the fall, so no gap opens
                    float drop = (waves ? 0.05f : (style == 0 ? 0.13f : 0.09f)) * H * (thin ? 0.75f : 1f);
                    Vector3 t3 = rig.ToHead(Human12.OnFront(p.NeckBase - drop, sd * outX * (thin ? 0.55f : 0.66f), (thin ? 0.028f : 0.021f) * H));
                    float wd = ((thin ? 0.015f : 0.027f) * H) / s, th = ((thin ? 0.007f : 0.012f) * H) / s;
                    s_R.Clear();
                    Kit12.Path(s_R, new[] { t0, t1, t2, t3 }, 13, Vector3.forward,
                        t => new Vector2(Mathf.Lerp(0.3f, 1f, Kit12.Smooth(0f, 0.22f, t)) * Mathf.Lerp(thin ? 0.035f : 0.08f, wd, Kit12.Smooth(0f, 0.5f, t)) * (1f - 0.9f * Kit12.Smooth(0.55f, 1f, t)), Mathf.Lerp(0.3f, 1f, Kit12.Smooth(0f, 0.22f, t)) * Mathf.Lerp(thin ? 0.022f : 0.06f, th, Kit12.Smooth(0f, 0.5f, t)) * (1f - 0.82f * Kit12.Smooth(0.55f, 1f, t))),
                        mh, true, true, 0.85f, null, 2);
                    int around2 = thin ? 8 : 14;
                    int f2 = Kit12.Sweep(b, s_R, around2, waves ? (ri, a, cs, sn) => 1f + 0.1f * Mathf.Sin(s_R[ri].T * 18f) * Kit12.Smooth(0.3f, 0.6f, s_R[ri].T) : (Kit12.RadiusFn)null);
                    Paint(b, f2, dark, light);
                    if (!thin) Ends38(b, f2, around2, 0f, 0.2f, 5, sd + 2);
                }
        }
    }
}
