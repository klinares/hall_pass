using UnityEngine;

namespace WorldTour.World.Bake22
{
    /// <summary>
    /// BAKES31: the extra shapes of the later bakes' steps (batter, spoon, moulds, piped rounds, macaron halves, sugar shaker). Pure geometry, vertex colours,
    /// as <see cref="BakeFoodShapes"/>; the meshes are built once and kept by BakeFoodMeshes.
    /// </summary>
    public static class BakeLaterShapes
    {
        static Color Rgb(int hex) { return new Color(((hex >> 16) & 255) / 255f, ((hex >> 8) & 255) / 255f, (hex & 255) / 255f, 1f); }
        static float Ang(int i, int nu) { return 2f * Mathf.PI * i / nu; }

        /// <summary>The dog biscuit's colour: soft pumpkin orange dough, warm golden brown at 1, deeper beyond. <paramref name="toast"/> 0..1 as for the crust.</summary>
        public static Color Pumpkin(float bake, float toast)
        {
            float e = Mathf.Max(0f, bake) * (0.8f + 0.25f * Mathf.Clamp01(toast));
            Color raw = Rgb(0xF4AC5E), golden = Rgb(0xBE7428), dark = Rgb(0x6E3A17);
            return e <= 1f ? Color.Lerp(raw, golden, e) : Color.Lerp(golden, dark, (e - 1f) * 2f);
        }

        /// <summary>A dough shape in the pumpkin colour.</summary>
        static BakeFoodData Dyed(BakeFoodData d)
        {
            for (int i = 0; i < d.C.Count; i++) d.C[i] = Pumpkin(0f, 0f);
            d.Glow = 0.2f;
            return d;
        }

        static readonly float[] ShellR = { 0f, 0.064f, 0.073f, 0.080f, 0.074f, 0.076f, 0.068f, 0.052f, 0.030f, 0f };
        static readonly float[] ShellY = { 0f, 0f, 0.002f, 0.008f, 0.013f, 0.019f, 0.028f, 0.035f, 0.038f, 0.039f };

        static Color MacaronColour(float bake)
        {
            return bake <= 1f ? Color.Lerp(Rgb(0xFBD7DC), Rgb(0xF08CA6), Mathf.Clamp01(bake)) : Color.Lerp(Rgb(0xF08CA6), Rgb(0x9A5238), Mathf.Clamp01((bake - 1f) * 2f));
        }

        /// <summary>One domed shell with its ruffled foot, the flat side down (the same profile as the whole macaron's).</summary>
        static void Shell(BakeFoodData d, float bake, bool low, Vector3 at)
        {
            int nu = low ? 24 : 48;
            Color shell = MacaronColour(bake);
            float rise = Mathf.Lerp(0.8f, 1f, Mathf.Clamp01(bake));
            d.Grid(nu, ShellR.Length, (i, j) =>
            {
                float a = Ang(i, nu), k = 1f;
                if (j >= 2 && j <= 4) k += 0.035f * Mathf.Sin(a * 19f + j * 2.1f) + 0.02f * Mathf.Sin(a * 37f);
                return at + new Vector3(Mathf.Cos(a) * ShellR[j] * k, ShellY[j] * rise, Mathf.Sin(a) * ShellR[j] * k);
            }, (i, j) => j >= 2 && j <= 4 ? Color.Lerp(shell, Color.white, 0.12f) : shell, 0.35f, 0.4f);
        }

        /// <summary>Pastry ids used only on the bench: two shells side by side (in the oven), one shell to fill, one to put on top. False = not one of these.</summary>
        public static bool Pastry(BakeFoodData d, string id, float bake, bool low)
        {
            switch (id)
            {
                case "macaron_shells": Shell(d, bake, low, new Vector3(-0.092f, 0f, 0f)); Shell(d, bake, low, new Vector3(0.092f, 0f, 0f)); return true;
                case "macaron_bottom":
                case "macaron_top": Shell(d, bake, low, Vector3.zero); return true;
                default: return false;
            }
        }

        /// <summary>A round disc with a soft top and a paler swirl (the swirl turns as she stirs).</summary>
        static void Disc(BakeFoodData d, int nu, float radius, float height, Color c, Color swirl, float smooth)
        {
            float[] r = { 0f, 1f, 0.99f, 0.93f, 0.8f, 0.66f, 0.52f, 0.38f, 0.24f, 0.1f, 0f };
            float[] y = { 0f, 0f, 0.45f, 0.75f, 0.9f, 0.95f, 0.97f, 0.98f, 0.99f, 1f, 1f };
            d.Grid(nu, r.Length, (i, j) => { float a = Ang(i, nu); return new Vector3(Mathf.Cos(a) * r[j] * radius, y[j] * height, Mathf.Sin(a) * r[j] * radius); },
                (i, j) => j < 3 ? c : Color.Lerp(c, swirl, Mathf.Clamp01(Mathf.Sin(Ang(i, nu) * 2f + j * 0.9f) * 1.3f)), smooth, 0.55f);
        }

        /// <summary>A scalloped shell dish with ribs, the hinge at -x (the madeleine's own outline, a little bigger).</summary>
        static void Mould(BakeFoodData d)
        {
            bool fan = MadeleineShell.On;   // POL33: the floor's grooves run out from the hinge, as the cake's ribs do (not round the middle)
            int nu = fan ? 72 : 48;
            var hinge = new Vector2(-0.09f, 0f);
            Color steel = Rgb(0xB9C0C8), deep = Rgb(0x8C949E);
            float[] k = { 0f, 1.04f, 1.26f, 1.2f, 1.06f, 0.55f, 0f };
            float[] y = { 0f, 0f, 0.022f, 0.026f, 0.016f, 0.008f, 0.007f };
            d.Grid(nu, k.Length, (i, j) =>
            {
                float a = Ang(i, nu), c = Mathf.Cos(a), s = Mathf.Sin(a), rib = 1f + 0.035f * Mathf.Abs(Mathf.Cos(a * 9f));
                Vector2 m = MadeleineShell.On ? MadeleineShell.Plain(a) : new Vector2(c * 0.100f, s * 0.066f * (0.78f + 0.22f * c));   // POL33
                if (fan && j >= 5)
                {
                    Vector2 f = Vector2.Lerp(hinge, m * (k[4] * rib), j == 5 ? 0.52f : 0f);
                    return new Vector3(f.x, y[j], f.y);
                }
                return new Vector3(m.x * k[j] * rib, y[j], m.y * k[j] * rib);
            }, (i, j) => j >= 4 ? Color.Lerp(deep, steel, fan ? MadeleineShell.Rib(MadeleineShell.Plain(Ang(i, nu))) : Mathf.Abs(Mathf.Cos(Ang(i, nu) * 9f))) : steel, 0.65f, 0f);
        }

        static void Ellipsoid(BakeFoodData d, int nu, int nv, Vector3 r, Vector3 at, Color c, float smooth, float wrap)
        {
            d.Grid(nu, nv, (i, j) =>
            {
                float a = Ang(i, nu), b = -Mathf.PI / 2f + Mathf.PI * j / (nv - 1);
                return at + new Vector3(Mathf.Cos(a) * Mathf.Cos(b) * r.x, Mathf.Sin(b) * r.y, Mathf.Sin(a) * Mathf.Cos(b) * r.z);
            }, (i, j) => c, smooth, wrap);
        }

        public static BakeFoodData Tool(string id)
        {
            var d = new BakeFoodData();
            switch (id)
            {
                case "pumpkin_ball": return Dyed(BakeFoodShapes.DoughBall());
                case "pumpkin_sheet": return Dyed(BakeFoodShapes.DoughSheet(1.3f, 0.45f, 0));
                case "pumpkin_piece": return Dyed(BakeFoodShapes.DoughSheet(0.1625f, 0.45f, 0));
                case "egg":
                    // a brown egg lying on its side
                    d.Grid(20, 13, (i, j) =>
                    {
                        float a = Ang(i, 20), b = -Mathf.PI / 2f + Mathf.PI * j / 12f, x = Mathf.Sin(b), r = Mathf.Cos(b) * 0.04f * (1f - 0.12f * x);
                        return new Vector3(x * 0.055f, Mathf.Cos(a) * r, Mathf.Sin(a) * r);
                    }, (i, j) => Rgb(0xD9A77A), 0.45f, 0.4f);
                    break;
                case "batter_eclair": Disc(d, 40, 0.27f, 0.045f, Rgb(0xF2D279), Rgb(0xFBE9AE), 0.6f); d.Glow = 0.2f; break;
                case "batter_macaron": Disc(d, 40, 0.27f, 0.045f, Rgb(0xF29BB2), Rgb(0xFCD3DD), 0.65f); d.Glow = 0.2f; break;
                case "batter_madeleine": Disc(d, 40, 0.27f, 0.045f, Rgb(0xF5D05C), Rgb(0xFCEAA0), 0.65f); d.Glow = 0.2f; break;
                case "water": Disc(d, 32, 0.15f, 0.03f, Rgb(0x8CC4E6), Rgb(0xD4ECF8), 0.95f); d.Glow = 0.25f; break;
                case "lump": Ellipsoid(d, 12, 7, new Vector3(0.04f, 0.02f, 0.035f), Vector3.zero, Rgb(0xFFF8E6), 0.05f, 0.8f); d.Glow = 0.25f; break;
                case "spoon":
                {
                    // a wooden spoon: the bowl at the left, the handle rising to the right
                    Color wood = Rgb(0xC08A52);
                    Ellipsoid(d, 20, 11, new Vector3(0.068f, 0.022f, 0.052f), Vector3.zero, wood, 0.45f, 0.2f);
                    d.Grid(10, 5, (i, j) =>
                    {
                        float t = j / 4f, rad = j == 4 ? 0f : j == 3 ? 0.021f : 0.015f, a = Ang(i, 10);
                        // the last ring closes just past the thick end, so the handle ends round, not in a point
                        return new Vector3(j == 4 ? 0.303f : Mathf.Lerp(0.05f, 0.29f, j / 3f), j == 4 ? 0.14f : Mathf.Lerp(0.006f, 0.133f, j / 3f) + Mathf.Cos(a) * rad, Mathf.Sin(a) * rad);
                    }, (i, j) => wood, 0.45f, 0.2f);
                    break;
                }
                case "mould": Mould(d); break;
                case "piping_ring":
                {
                    // the pencil ring on the baking paper where a round goes
                    float[] r = { 0.072f, 0.078f, 0.084f };
                    d.Grid(36, 3, (i, j) => { float a = Ang(i, 36); return new Vector3(Mathf.Cos(a) * r[j], j == 1 ? 0.002f : 0f, Mathf.Sin(a) * r[j]); }, (i, j) => Rgb(0xC9A98F), 0.05f, 0.3f);
                    break;
                }
                case "round_macaron":
                {
                    // a freshly piped round: smooth, low, with the little peak gone soft
                    float[] r = { 0f, 0.075f, 0.076f, 0.068f, 0.05f, 0.025f, 0f }, y = { 0f, 0f, 0.008f, 0.019f, 0.025f, 0.028f, 0.029f };
                    d.Grid(32, r.Length, (i, j) => { float a = Ang(i, 32); return new Vector3(Mathf.Cos(a) * r[j], y[j], Mathf.Sin(a) * r[j]); }, (i, j) => Color.Lerp(MacaronColour(0.15f), Color.white, j > 3 ? 0.12f : 0f), 0.75f, 0.45f);
                    d.Glow = 0.2f;
                    break;
                }
                case "filling_dot":
                {
                    float[] r = { 0f, 0.046f, 0.048f, 0.036f, 0.018f, 0f }, y = { 0f, 0f, 0.008f, 0.017f, 0.019f, 0.022f };
                    d.Grid(28, r.Length, (i, j) => { float a = Ang(i, 28), w = 1f + 0.08f * Mathf.Sin(a * 5f); return new Vector3(Mathf.Cos(a) * r[j] * w, y[j], Mathf.Sin(a) * r[j] * w); }, (i, j) => Rgb(0xFFF0D0), 0.5f, 0.5f);
                    break;
                }
                case "shaker":
                {
                    Color glass = Rgb(0xEAF3F7), cap = Rgb(0xC9CFD6);
                    float[] r = { 0f, 0.05f, 0.056f, 0.054f, 0.044f, 0.048f, 0.044f, 0.03f, 0f }, y = { 0f, 0f, 0.02f, 0.11f, 0.13f, 0.14f, 0.165f, 0.18f, 0.182f };
                    d.Grid(24, r.Length, (i, j) => { float a = Ang(i, 24); return new Vector3(Mathf.Cos(a) * r[j], y[j], Mathf.Sin(a) * r[j]); }, (i, j) => j >= 4 ? cap : glass, 0.8f, 0.2f);
                    d.Glow = 0.15f;
                    break;
                }
                default: return null;
            }
            d.Seat();
            return d;
        }
    }
}
