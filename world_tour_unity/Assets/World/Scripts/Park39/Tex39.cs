using UnityEngine;

namespace WorldTour.World.Park39
{
    /// <summary>
    /// The town's new textures, drawn by code (no outside images). Pixels are in Texture2D order: row 0 is v = 0.
    /// The same functions run in the editor step and in the offline renderer.
    /// </summary>
    public static class Tex39
    {
        static float Hash(int x, int y, int salt) { return G39.H(x * 0.731f + salt * 0.17f, y * 1.137f - salt * 0.29f, salt); }

        /// <summary>
        /// The crown rows of the tree atlas (v below 0.75) redrawn as one soft gradient, light at v = 0 to deep at the top, warm on the left half and
        /// cool on the right, with small leaf dabs of low contrast. The bark row is left as it was.
        /// </summary>
        public static void Crowns(Color32[] px, int size)
        {
            Color[] warm = { new Color32(128, 166, 74, 255), new Color32(100, 150, 62, 255), new Color32(70, 120, 52, 255), new Color32(46, 90, 48, 255) };
            Color[] cool = { new Color32(106, 154, 84, 255), new Color32(82, 138, 76, 255), new Color32(56, 110, 66, 255), new Color32(38, 82, 56, 255) };
            float[] at = { 0.03f, 0.28f, 0.52f, 0.74f };
            int rows = size * 3 / 4, half = size / 2;
            var work = new Color[size * rows];
            for (int y = 0; y < rows; y++)
                for (int x = 0; x < size; x++)
                {
                    float v = y / (float)size; var c = x < half ? warm : cool;
                    int i = 0; while (i < 2 && v > at[i + 1]) i++;
                    work[y * size + x] = Color.Lerp(c[i], c[i + 1], Mathf.Clamp01((v - at[i]) / (at[i + 1] - at[i])));
                }
            // leaves: a jittered grid of small ovals, each a little lighter or darker, lit on its lower (v small) side
            float cell = size / 46f;
            int n = Mathf.CeilToInt(half / cell), m = Mathf.CeilToInt(rows / cell);
            for (int side = 0; side < 2; side++)
                for (int pass = 0; pass < 2; pass++)
                    for (int j = 0; j < m; j++)
                        for (int i = 0; i < n; i++)
                        {
                            float cx = (i + Hash(i, j, 3 + pass * 7 + side)) * half / n, cy = (j + Hash(i, j, 5 + pass * 7 + side)) * cell;
                            float r = cell * (0.42f + 0.22f * Hash(i, j, 9 + pass)), turn = Hash(i, j, 11 + pass) * 3.14f;
                            float tone = Hash(i, j, 13 + pass + side) < 0.5f ? 0.9f : 1.11f;
                            float ca = Mathf.Cos(turn), sa = Mathf.Sin(turn);
                            for (int y = (int)(cy - r); y <= (int)(cy + r); y++)
                                for (int x = (int)(cx - r); x <= (int)(cx + r); x++)
                                {
                                    if (y < 0 || y >= rows) continue;
                                    float dx = x + 0.5f - cx, dy = y + 0.5f - cy, a = (dx * ca + dy * sa) / r, b = (-dx * sa + dy * ca) / (r * 0.85f), d = a * a + b * b;
                                    if (d > 1f) continue;
                                    int k = y * size + ((x % half) + half) % half + side * half;
                                    float f = Mathf.Lerp(tone, 1f, d * d) * (1f - 0.05f * dy / r);
                                    var col = work[k]; work[k] = new Color(col.r * f, col.g * f, col.b * f, 1f);
                                }
                        }
            for (int i = 0; i < work.Length; i++) px[i] = work[i];
        }

        /// <summary>The square's paving (one repeat is <see cref="SquareMetres"/> on a side) and the road's darker setts.</summary>
        public const float SquareMetres = 6f, RoadMetres = 3.6f;
        public static Color32[] Square(int size) { return Flags(size, 7, 1.45f, new Color(0.75f, 0.67f, 0.56f), new Color(0.62f, 0.55f, 0.46f), 0.065f, 71); }
        public static Color32[] Road(int size) { return Flags(size, 9, 1.6f, new Color(0.57f, 0.52f, 0.48f), new Color(0.46f, 0.42f, 0.39f), 0.06f, 83); }
        public static string Paving(string renderer) { return renderer == "Ground_cobble" ? "p39_square" : renderer == "Ground_road" ? "p39_road" : null; }

        /// <summary>
        /// Large calm flagstones: courses of uneven height, stones of uneven length with softly rounded corners, a soft change of tone from stone to
        /// stone and across the whole slab, and a narrow joint only a little darker than the stone. Tiles in both directions.
        /// </summary>
        public static Color32[] Flags(int size, int courses, float stoneLength, Color stone, Color joint, float vary, int salt)
        {
            var px = new Color32[size * size];
            var h = new float[courses]; float sum = 0; for (int i = 0; i < courses; i++) { h[i] = 0.8f + 0.45f * Hash(i, 0, salt); sum += h[i]; }
            var top = new float[courses + 1]; for (int i = 0; i < courses; i++) top[i + 1] = top[i] + h[i] / sum * size;
            var cuts = new float[courses][];
            for (int i = 0; i < courses; i++)
            {
                int n = Mathf.Max(2, Mathf.RoundToInt(size / (stoneLength * size / courses)));
                cuts[i] = new float[n];
                for (int k = 0; k < n; k++) cuts[i][k] = (k + 0.5f * (i & 1) + 0.36f * (Hash(i, k, salt + 1) - 0.5f)) * size / n;
            }
            float gap = size / 190f, round = size / 38f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    int c = 0; while (c < courses - 1 && y >= top[c + 1]) c++;
                    var cut = cuts[c]; int n = cut.Length, s = n - 1; float left = cut[n - 1] - size, right = cut[0];
                    for (int k = 0; k < n; k++)
                    {
                        float a = cut[k], b = k + 1 < n ? cut[k + 1] : cut[0] + size;
                        float xx = x + 0.5f < cut[0] ? x + 0.5f + size : x + 0.5f;
                        if (xx >= a && xx < b) { s = k; left = a; right = b; break; }
                    }
                    float px0 = x + 0.5f < cut[0] ? x + 0.5f + size : x + 0.5f;
                    float dx = Mathf.Min(px0 - left, right - px0), dy = Mathf.Min(y + 0.5f - top[c], top[c + 1] - y - 0.5f);
                    float d = Mathf.Min(dx, dy);
                    if (dx < round && dy < round) d = round - Mathf.Sqrt((round - dx) * (round - dx) + (round - dy) * (round - dy));
                    float tone = 1f + vary * (Hash(c, s, salt + 2) - 0.5f) * 2f;
                    float u = x / (float)size * Mathf.PI * 2f, v = y / (float)size * Mathf.PI * 2f;
                    tone *= 1f + 0.035f * Mathf.Sin(u + 2f * Mathf.Sin(v)) * Mathf.Sin(v * 2f + 1f) + 0.025f * (Hash(x / 3, y / 3, salt + 4) - 0.5f);
                    tone *= 1f - 0.06f * Mathf.Clamp01(1f - (d - gap) / (size / 30f));
                    Color col = new Color(stone.r * tone, stone.g * tone, stone.b * tone, 1f);
                    px[y * size + x] = Color.Lerp(joint, col, Mathf.Clamp01(d - gap + 0.5f));
                }
            return px;
        }
    }
}
