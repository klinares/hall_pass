using System.Collections.Generic;
using UnityEngine;

namespace WorldTour.World
{
    /// <summary>FURN40: the floors (and two wallpapers) as pictures made in code, no download. One picture covers a whole room's floor: boards, herringbone or
    /// tiles with a little change of tone, darker toward the walls, and the shop's rugs and soft contact shadows painted on it, so none of them costs a draw.
    /// Plain arrays, row 0 at the lowest z, so the editor writes them to PNG and tests can read them.</summary>
    public static class Furn40Floor
    {
        public const int Boutique = 0, Furniture = 1, Music = 2, Pets = 3, Home = 4;

        /// <summary>The metres a room's picture covers: x from XMin over Width, z from ZMin over Depth.</summary>
        public static Rect Area(int room) { return room == Home ? new Rect(-6.4f, -6.4f, 12.8f, 12.8f) : new Rect(-6.7f, -6.7f, 13.4f, 13.6f); }

        public struct Rug
        {
            public float X, Z, W, D;          // middle and size; Round: an ellipse in that box
            public bool Round, Fringe, Paw;
            public float Corner;
            public Color Field, Border, Line;
            public int Pattern;               // 0 plain, 1 lattice of diamonds, 2 bands, 3 little dots
        }
        public struct Shadow { public float X, Z, Rx, Rz, Strength; }

        static Color Hex(int v) { return new Color(((v >> 16) & 255) / 255f, ((v >> 8) & 255) / 255f, (v & 255) / 255f, 1f); }

        static Rug R(float x, float z, float w, float d, int field, int border, int line, int pattern, bool fringe = false, bool round = false, bool paw = false)
        {
            return new Rug { X = x, Z = z, W = w, D = d, Field = Mul(Hex(field), 0.82f), Border = Mul(Hex(border), 0.82f), Line = Mul(Hex(line), 0.82f), Pattern = pattern, Fringe = fringe, Round = round, Paw = paw, Corner = 0.14f };
        }
        static Shadow S(float x, float z, float rx, float rz, float k = 0.3f) { return new Shadow { X = x, Z = z, Rx = rx, Rz = rz, Strength = k }; }

        public static List<Rug> Rugs(int room)
        {
            var l = new List<Rug>();
            switch (room)
            {
                case Boutique:
                    l.Add(R(0.1f, 0.3f, 6.6f, 4.6f, 0xe7c3c6, 0xb9798a, 0xf7e9e4, 1, true));
                    l.Add(R(0.2f, 3.4f, 1.9f, 1.3f, 0xf2e3dc, 0xc99aa6, 0xfaf2ee, 0));                  // where she tries things on
                    l.Add(R(2.4f, -1.35f, 2.2f, 2.2f, 0xd9e6dc, 0x8fae9c, 0xf2f6f2, 3, false, true));    // the display table
                    l.Add(R(-2.25f, -2.0f, 1.7f, 1.7f, 0xd9e6dc, 0x8fae9c, 0xf2f6f2, 0, false, true));
                    l.Add(R(-2.3f, 0.55f, 2.1f, 2.1f, 0xd9e6dc, 0x8fae9c, 0xf2f6f2, 0, false, true));    // the seat
                    l.Add(R(-2.7f, -4.4f, 2.2f, 2.2f, 0xf2e3dc, 0xc99aa6, 0xfaf2ee, 0, false, true));
                    break;
                case Furniture:
                    l.Add(R(-4.95f, 5.0f, 2.6f, 1.55f, 0x7f9eab, 0x3f6070, 0xe8efef, 1, true));          // living room (on the dais)
                    l.Add(R(-1.2f, 5.05f, 3.8f, 1.6f, 0xe3b9ae, 0xa96d66, 0xf6e6df, 2, true));           // bedroom
                    l.Add(R(2.4f, 5.0f, 2.0f, 1.65f, 0xb7c6a3, 0x667a56, 0xeef1e2, 3, false, true));      // dining
                    l.Add(R(4.85f, 5.05f, 2.0f, 1.5f, 0xc9a27c, 0x7d5638, 0xeedcc2, 0, true));
                    l.Add(R(0f, 1.1f, 4.0f, 4.0f, 0xe8d5b0, 0x9c6b47, 0xf7ecd6, 1, false, true));        // round the turning stand
                    l.Add(R(-2.75f, -1.6f, 2.6f, 2.4f, 0x8fa7b5, 0x4d6b7d, 0xe6edf0, 0, true));
                    l.Add(R(2.75f, -1.55f, 2.5f, 2.4f, 0xd2a27e, 0x8c5a3c, 0xf2dfcc, 0, true));
                    l.Add(R(-5.35f, 0.7f, 1.55f, 4.5f, 0xb7c6a3, 0x667a56, 0xeef1e2, 2, true));           // the two side steps
                    l.Add(R(5.33f, 1.5f, 1.25f, 3.3f, 0xe8d5b0, 0x9c6b47, 0xf7ecd6, 0));
                    break;
                case Music:
                    l.Add(R(-2.4f, 0.0f, 3.0f, 3.2f, 0x9b4a44, 0x2f3150, 0xd9b08a, 1, true));
                    l.Add(R(-4.2f, -3.6f, 2.5f, 2.3f, 0x41476a, 0x262a45, 0xc9a870, 2, true));           // the drums
                    l.Add(R(2.6f, -1.9f, 2.1f, 1.9f, 0x41476a, 0x262a45, 0xc9a870, 0, true));             // the record bins
                    break;
                case Pets:
                    l.Add(R(-1.0f, -0.6f, 3.2f, 3.2f, 0xf0d9ae, 0xcf9a62, 0xfbf0d8, 0, false, true, true));
                    l.Add(R(-3.9f, -0.4f, 2.4f, 2.4f, 0xbcd9cc, 0x6f9d8c, 0xecf5f1, 3, false, true));      // the basket corner
                    l.Add(R(2.7f, -2.0f, 2.4f, 2.2f, 0xbcd9cc, 0x6f9d8c, 0xecf5f1, 0, true));             // the treats table
                    break;
            }
            return l;
        }

        public static List<Shadow> Shadows(int room)
        {
            var l = new List<Shadow>();
            switch (room)
            {
                case Boutique:
                    l.Add(S(-2.7f, -4.4f, 0.8f, 0.8f)); l.Add(S(-2.3f, 0.55f, 0.85f, 0.85f)); l.Add(S(-2.25f, -2.0f, 0.75f, 0.75f)); l.Add(S(2.4f, -1.35f, 0.8f, 0.8f)); l.Add(S(-5.45f, -4.2f, 1.4f, 2.2f));
                    break;
                case Furniture:
                    l.Add(S(-4.8f, 5.15f, 1.2f, 0.65f)); l.Add(S(-4.8f, 4.45f, 0.55f, 0.35f)); l.Add(S(-2.4f, 5.0f, 1.25f, 0.85f)); l.Add(S(0f, 5.3f, 1.05f, 0.4f));
                    l.Add(S(2.4f, 5.0f, 1.0f, 0.65f)); l.Add(S(0f, 1.1f, 1.45f, 1.45f, 0.35f)); l.Add(S(-2.75f, -1.5f, 1.05f, 0.85f)); l.Add(S(2.7f, -1.45f, 0.95f, 0.85f));
                    break;
                case Music:
                    l.Add(S(-4.2f, -3.6f, 1.0f, 0.9f)); l.Add(S(2.6f, -1.9f, 0.85f, 0.7f)); l.Add(S(-3.15f, -0.15f, 0.45f, 0.45f)); l.Add(S(-2.1f, -0.4f, 0.45f, 0.45f)); l.Add(S(-2.58f, 0.12f, 0.55f, 0.55f)); l.Add(S(2.6f, 1.0f, 1.45f, 1.45f, 0.35f)); l.Add(S(6.0f, 0.6f, 0.6f, 1.0f));
                    break;
                case Pets:
                    l.Add(S(2.6f, 1.0f, 1.45f, 1.45f, 0.35f)); l.Add(S(-2.0f, -5.0f, 0.6f, 0.6f)); l.Add(S(-3.9f, -0.4f, 0.85f, 0.85f)); l.Add(S(2.7f, -2.0f, 0.8f, 0.8f)); l.Add(S(-4.4f, 5.75f, 1.0f, 0.5f));
                    break;
            }
            return l;
        }

        static int Hash(int a, int b) { unchecked { int h = a * 73856093 ^ b * 19349663; h ^= h >> 13; h *= 1274126177; return (h ^ (h >> 16)) & 0x7fffffff; } }
        static float Jit(int a, int b) { return (Hash(a, b) % 1000) / 999f * 2f - 1f; }
        static float Mod(float a, float m) { return a - Mathf.Floor(a / m) * m; }
        static float Sat(float v) { return Mathf.Clamp01(v); }
        static Color Mix(Color a, Color b, float t) { return new Color(a.r + (b.r - a.r) * t, a.g + (b.g - a.g) * t, a.b + (b.b - a.b) * t, 1f); }
        static Color Mul(Color a, float k) { return new Color(Sat(a.r * k), Sat(a.g * k), Sat(a.b * k), 1f); }

        /// <summary>Straight boards along x, staggered; px is a picture point's width in metres.</summary>
        static Color Planks(float x, float z, Color c, float wide, float px)
        {
            int row = Mathf.FloorToInt(z / wide);
            float len = 1.5f + 0.5f * Mathf.Abs(Jit(row, 7)), sx = x + Mathf.Abs(Jit(row, 3)) * 3f;
            int n = Mathf.FloorToInt(sx / len);
            float edge = Mathf.Min(Mathf.Min(Mod(z, wide), wide - Mod(z, wide)), Mathf.Min(Mod(sx, len), len - Mod(sx, len)));
            float grain = Mathf.Sin(z * 140f + Mathf.Sin(sx * 2.3f + row) * 2.5f) * 0.018f;
            return Mul(c, (1f + 0.11f * Jit(row, n) + grain) * (1f - 0.22f * Sat(1.5f - edge / px)));
        }

        static Color Herringbone(float x, float z, Color c, float px)
        {
            const float w = 0.16f; const int k = 4;
            float a = (x + z) * 0.70710678f, b = (z - x) * 0.70710678f;
            int u = Mathf.FloorToInt(a / w), v = Mathf.FloorToInt(b / w);
            int m = (int)Mod(u - v, 2 * k);
            float fa = a - u * w, fb = b - v * w, along, across; int i, j;
            if (m < k) { along = m * w + fa; across = fb; i = u - m; j = v; }
            else { int low = 2 * k - 1 - m; along = low * w + fb; across = fa; i = u; j = v - low + 5000; }
            float edge = Mathf.Min(Mathf.Min(across, w - across), Mathf.Min(along, k * w - along));
            return Mul(c, (1f + 0.10f * Jit(i, j)) * (1f - 0.18f * Sat(1.5f - edge / px)));
        }

        static Color Tiles(float x, float z, Color a, Color b, float side, float px)
        {
            int i = Mathf.FloorToInt(x / side), j = Mathf.FloorToInt(z / side);
            float edge = Mathf.Min(Mathf.Min(Mod(x, side), side - Mod(x, side)), Mathf.Min(Mod(z, side), side - Mod(z, side)));
            Color c = Mul(((i + j) & 1) == 0 ? a : b, 1f + 0.025f * Jit(i, j));
            return Mul(c, 1f - 0.13f * Sat(1.8f - edge / px));
        }

        static float RugDistance(Rug r, float x, float z, float inset)
        {
            float dx = x - r.X, dz = z - r.Z;
            float hw = r.W * 0.5f - inset, hd = r.D * 0.5f - inset;
            if (r.Round) { float e = Mathf.Sqrt(dx * dx / (hw * hw) + dz * dz / (hd * hd)); return (e - 1f) * Mathf.Min(hw, hd); }
            float c = Mathf.Max(0.02f, Mathf.Min(r.W, r.D) * r.Corner - inset);
            float qx = Mathf.Abs(dx) - (hw - c), qz = Mathf.Abs(dz) - (hd - c);
            float ox = Mathf.Max(qx, 0f), oz = Mathf.Max(qz, 0f);
            return Mathf.Sqrt(ox * ox + oz * oz) + Mathf.Min(Mathf.Max(qx, qz), 0f) - c;
        }

        static float Cover(float dist, float px) { return Sat(0.5f - dist / px); }

        static Color Lay(Color under, Rug r, float x, float z, float px)
        {
            float outer = RugDistance(r, x, z, 0f);
            if (r.Fringe && !r.Round)
            {
                float over = Mathf.Abs(z - r.Z) - r.D * 0.5f;
                if (over > 0f && over < 0.11f && Mathf.Abs(x - r.X) < r.W * 0.5f - 0.18f && Mod(x, 0.09f) < 0.045f) under = Mix(under, r.Line, 0.85f);
            }
            if (outer > 0.09f) return under;
            if (outer > 0f) under = Mul(under, 1f - 0.22f * (1f - outer / 0.09f));       // the rug lies on the floor
            float a = Cover(outer, px);
            if (a <= 0f) return under;
            float band = Mathf.Clamp(Mathf.Min(r.W, r.D) * 0.075f, 0.1f, 0.22f);
            Color c = r.Border;
            c = Mix(c, r.Line, Cover(RugDistance(r, x, z, band), px));
            c = Mix(c, r.Border, Cover(RugDistance(r, x, z, band + 0.04f), px));
            float inner = RugDistance(r, x, z, band + 0.1f);
            if (inner < px)
            {
                Color f = r.Field;
                float dx = x - r.X, dz = z - r.Z;
                if (r.Pattern == 1) { float p = Mathf.Abs(Mod(dx + dz + 0.3f, 0.6f) - 0.3f), q = Mathf.Abs(Mod(dx - dz + 0.3f, 0.6f) - 0.3f); f = Mix(f, r.Line, 0.45f * Sat(1f - (Mathf.Min(p, q) - 0.012f) / px)); }
                else if (r.Pattern == 2) { float t = Mod(dz, 0.46f); if (t < 0.1f) f = Mix(f, r.Border, 0.35f); else if (t > 0.17f && t < 0.2f) f = Mix(f, r.Line, 0.8f); }
                else if (r.Pattern == 3) { float row = Mathf.Floor(dz / 0.34f); float cx = Mod(dx + (((int)row & 1) == 0 ? 0f : 0.17f), 0.34f) - 0.17f, cz = Mod(dz, 0.34f) - 0.17f; f = Mix(f, r.Line, Cover(Mathf.Sqrt(cx * cx + cz * cz) - 0.035f, px)); }
                if (r.Paw)
                {
                    float s = r.W / 3.2f;
                    float pad = Ellipse(dx, dz + 0.22f * s, 0.42f * s, 0.34f * s);
                    for (int i = 0; i < 4; i++)
                    {
                        float an = (-54f + i * 36f) * Mathf.Deg2Rad;
                        pad = Mathf.Min(pad, Ellipse(dx - Mathf.Sin(an) * 0.62f * s, dz + 0.22f * s - Mathf.Cos(an) * 0.6f * s, 0.15f * s, 0.18f * s));
                    }
                    f = Mix(f, r.Border, Cover(pad, px));
                }
                c = Mix(c, f, Cover(inner, px));
            }
            c = Mul(c, 1f + 0.025f * Jit(Mathf.FloorToInt(x / 0.03f), Mathf.FloorToInt(z / 0.03f)));   // the pile
            return Mix(under, c, a);
        }

        static float Ellipse(float x, float z, float rx, float rz) { return (Mathf.Sqrt(x * x / (rx * rx) + z * z / (rz * rz)) - 1f) * Mathf.Min(rx, rz); }

        /// <summary>The colour of a room's floor at a place (metres).</summary>
        public static Color At(int room, float x, float z, float px, List<Rug> rugs, List<Shadow> shadows)
        {
            Color c;
            switch (room)
            {
                case Boutique: c = Herringbone(x, z, Hex(0xa9825f), px); break;
                case Furniture: c = Planks(x, z, Hex(0x936642), 0.24f, px); break;
                case Music: c = Planks(x, z, Hex(0x744c34), 0.2f, px); break;
                case Pets: c = Tiles(x, z, Hex(0xc6c8bd), Hex(0xacbcb1), 0.85f, px); break;
                default: c = Planks(x, z, Hex(0x9a9488), 0.26f, px); break;   // her rooms: pale and neutral, the room's (or her) colour goes over it
            }
            foreach (Rug r in rugs)
                if (Mathf.Abs(x - r.X) < r.W * 0.5f + 0.2f && Mathf.Abs(z - r.Z) < r.D * 0.5f + 0.2f) c = Lay(c, r, x, z, px);
            foreach (Shadow s in shadows)
            {
                float e = Mathf.Sqrt((x - s.X) * (x - s.X) / (s.Rx * s.Rx) + (z - s.Z) * (z - s.Z) / (s.Rz * s.Rz));
                if (e < 1.3f) c = Mul(c, 1f - s.Strength * Sat((1.3f - e) / 0.55f));
            }
            // darker toward the walls
            float wall = room == Home ? Mathf.Min(6.0f - Mathf.Abs(x), Mathf.Min(6.0f - z, z + 6.6f)) : Mathf.Min(6.5f - Mathf.Abs(x), Mathf.Min(6.5f - z, z + 6.6f));
            float t = Sat(wall / 1.1f);
            return Mul(c, 1f - 0.34f * (1f - t) * (1f - t));
        }

        public static Color[] Paint(int room, int n)
        {
            var px = new Color[n * n];
            Rect a = Area(room);
            var rugs = Rugs(room); var shadows = Shadows(room);
            float size = a.width / n;
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                    px[j * n + i] = At(room, a.x + (i + 0.5f) * a.width / n, a.y + (j + 0.5f) * a.height / n, size, rugs, shadows);
            return px;
        }

        /// <summary>A wallpaper that repeats every metre: 0 the furniture shop's two-tone stripes, 1 the pet shop's little paws.</summary>
        public static Color[] Wallpaper(int kind, int n)
        {
            var px = new Color[n * n];
            Color a = kind == 0 ? Hex(0xecdcc2) : Hex(0xcfe8da), b = kind == 0 ? Hex(0xe2cba9) : Hex(0xb6d8c7), line = kind == 0 ? Hex(0xf6ecd9) : Hex(0xe4f3ea);
            float one = 1f / n;
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                {
                    float x = (i + 0.5f) / n, y = (j + 0.5f) / n;
                    Color c;
                    if (kind == 0)
                    {
                        float t = Mod(x, 0.5f);
                        c = t < 0.25f ? a : b;
                        if (Mathf.Abs(t - 0.375f) < 0.012f) c = line;
                    }
                    else
                    {
                        c = a;
                        for (int k = 0; k < 2; k++)
                        {
                            float cx = k == 0 ? 0.25f : 0.75f, cy = k == 0 ? 0.25f : 0.75f, dx = x - cx, dy = y - cy;
                            float d = Ellipse(dx, dy + 0.02f, 0.06f, 0.05f);
                            for (int q = 0; q < 3; q++) d = Mathf.Min(d, Ellipse(dx - (q - 1) * 0.06f, dy - (q == 1 ? 0.075f : 0.055f), 0.025f, 0.03f));
                            c = Mix(c, b, Cover(d, one));
                        }
                    }
                    px[j * n + i] = c;
                }
            return px;
        }
    }
}
