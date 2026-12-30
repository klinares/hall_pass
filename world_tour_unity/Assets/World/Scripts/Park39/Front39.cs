using System.Collections.Generic;
using UnityEngine;

namespace WorldTour.World.Park39
{
    /// <summary>
    /// Depth for the north row's shop fronts: painted pilasters, stall risers and fascia, a shop cornice, awning cheeks, a dressed window behind the glass,
    /// plaques without words, lamps and tubs by the door, hoods and sills upstairs, corner stones. Everything is ADDED to the building's own sub-meshes
    /// (so no new draw), in the builder's frame: the front is the plane z = RowZ and the street is toward -z. Signs, doors and windows stay where they are.
    /// </summary>
    public static class Front39
    {
        public const float RowZ = 21.5f, Kerb = 0.15f;

        public sealed class Shop
        {
            public string Name; public float X, W, Gf, Fh, DoorX, Depth, Drop; public int Floors, Across;
            public string Paint, Trim, Awning; public string[] Goods; public bool Boxes, Arched; public float[] AwningSpan; public int Icon;
        }

        /// <summary>The numbers are the town builder's (Boutique(), Furniture() ... in Town12Builder).</summary>
        public static readonly Shop[] Shops =
        {
            new Shop { Name = "Boutique", X = -33.5f, W = 9f, Gf = 4.2f, Fh = 3.1f, Floors = 2, DoorX = 2.6f, Depth = 1.7f, Drop = 0.85f, Paint = "wood_red", Trim = "trim_cream", Awning = "awn_redwhite", Goods = new[] { "pink", "yellow", "blue", "white" }, Boxes = true, AwningSpan = new[] { -4f, 4f }, Icon = 0 },
            new Shop { Name = "Furniture", X = -24f, W = 10f, Gf = 4.2f, Fh = 3f, Floors = 1, Across = 3, DoorX = -3.2f, Depth = 1.6f, Drop = 0.8f, Paint = "wood_teal", Trim = "trim_white", Awning = "awn_teal", Goods = new[] { "yellow", "teal", "plaster_tan", "lantern" }, Boxes = true, AwningSpan = new[] { -4.5f, 4.5f }, Icon = 1 },
            new Shop { Name = "Music", X = -14.75f, W = 8.5f, Gf = 4f, Fh = 3f, Floors = 2, Across = 2, DoorX = 0f, Depth = 1.3f, Drop = 0.7f, Paint = "wood_green", Trim = "trim_cream", Awning = "awn_redwhite", Goods = new[] { "red", "yellow", "blue", "purple", "orange" }, Arched = true, AwningSpan = new[] { -3.75f, -1f, 1f, 3.75f }, Icon = 2 },
            new Shop { Name = "Bakery", X = -6f, W = 9f, Gf = 4f, Fh = 3f, Floors = 2, Across = 3, DoorX = 2.8f, Depth = 1.4f, Drop = 0.8f, Paint = "wood_red", Trim = "trim_white", Awning = "awn_red", Goods = new[] { "orange", "brown", "pink", "white", "yellow" }, Boxes = true, AwningSpan = new[] { -4f, 1.8f, 2f, 4f }, Icon = 3 },
            new Shop { Name = "PetShop", X = 2.75f, W = 8.5f, Gf = 4f, Fh = 3f, Floors = 1, Across = 2, DoorX = -2.4f, Depth = 1.5f, Drop = 0.8f, Paint = "wood_teal", Trim = "trim_white", Awning = "awn_yellowwhite", Goods = new[] { "red", "teal", "yellow", "orange", "white" }, Boxes = true, AwningSpan = new[] { -3.75f, 3.75f }, Icon = 4 },
            new Shop { Name = "ScienceLab", X = 12f, W = 10f, Gf = 4.2f, Fh = 3.2f, Floors = 1, Across = 4, DoorX = 3f, Depth = 1.5f, Drop = 0.8f, Paint = "wood_teal", Trim = "plaster_mint", Awning = "awn_mintwhite", Goods = new[] { "blue", "green", "pink", "white" }, AwningSpan = new[] { -4.5f, 4.5f }, Icon = 5 },
            new Shop { Name = "Writing", X = 36.5f, W = 11f, Gf = 4.2f, Fh = 3f, Floors = 2, Across = 4, DoorX = -3.4f, Depth = 1.8f, Drop = 0.9f, Paint = "wood_red", Trim = "trim_white", Awning = "awn_redwhite", Goods = new[] { "yellow", "red", "blue", "green" }, Boxes = true, AwningSpan = new[] { -5f, 5f }, Icon = 6 },
        };

        sealed class Kit
        {
            public readonly Dictionary<string, Part39> Parts = new Dictionary<string, Part39>(); public Vector3 O; public HashSet<string> Has;
            /// <summary>The sub-mesh for the first of these materials that the building has (nothing is added that would need a new draw).</summary>
            public Part39 M(params string[] names)
            {
                string n = null; foreach (var x in names) if (Has.Contains(x)) { n = x; break; }
                if (n == null) n = "_none";
                if (!Parts.TryGetValue(n, out var p)) Parts[n] = p = new Part39("t12_" + n);
                return p;
            }
            public void Box(Part39 m, float x, float y, float z, float w, float h, float d, float chamfer = 0f) { G39.Box(m, O + G39.V(x, y, z), G39.V(w, h, d), 0f, chamfer); }
        }

        /// <summary>The extra geometry of one shop, by material ("t12_..."), given the materials its building has.</summary>
        public static Dictionary<string, Part39> Build(Shop s, HashSet<string> has)
        {
            var k = new Kit { O = G39.V(s.X, Kerb, RowZ), Has = has };
            var paint = k.M(s.Paint); var trim = k.M(s.Trim, "trim_white", "trim_cream");
            float w = s.W, gf = s.Gf, gTop = gf - 0.85f, left = -w / 2f + 0.6f, right = w / 2f - 0.6f, dl = s.DoorX - 0.73f, dr = s.DoorX + 0.73f;

            // the shopfront: pilasters with plinths and capitals
            foreach (float x in new[] { -w / 2f + 0.3f, w / 2f - 0.3f })
            {
                k.Box(paint, x, (gf - 0.8f) / 2f, -0.17f, 0.6f, gf - 0.8f, 0.34f, 0.04f);
                k.Box(trim, x, 0.25f, -0.2f, 0.74f, 0.5f, 0.42f, 0.05f);
                k.Box(trim, x, gf - 0.93f, -0.2f, 0.76f, 0.22f, 0.44f, 0.05f);
                k.Box(paint, x, gf * 0.45f, -0.36f, 0.3f, gf * 0.46f, 0.05f, 0.015f);
            }
            foreach (float x in new[] { s.DoorX - 0.86f, s.DoorX + 0.86f })
            {
                if (x < -w / 2f + 0.7f || x > w / 2f - 0.7f) continue;
                k.Box(paint, x, gTop / 2f, -0.08f, 0.22f, gTop, 0.26f, 0.03f);
                k.Box(trim, x, 0.2f, -0.12f, 0.3f, 0.4f, 0.32f, 0.03f);
            }
            k.Box(paint, s.DoorX, 2.66f, -0.04f, 1.6f, 0.22f, 0.18f, 0.03f);
            // stall risers with raised panels and a sill ledge, deep window heads, painted glazing bars, a painted backdrop and shelves of goods
            foreach (var span in new[] { new Vector2(left, dl), new Vector2(dr, right) })
            {
                float a = span.x, b = span.y, sw = b - a, cx = (a + b) / 2f;
                if (sw < 0.6f) continue;
                k.Box(paint, cx, 0.34f, -0.03f, sw, 0.66f, 0.16f, 0.02f);
                int np = Mathf.Max(1, Mathf.RoundToInt(sw / 1.5f));
                for (int i = 0; i < np; i++) k.Box(trim, a + (i + 0.5f) * sw / np, 0.34f, -0.125f, sw / np - 0.34f, 0.34f, 0.04f, 0.015f);
                k.Box(trim, cx, 0.71f, -0.08f, sw + 0.06f, 0.11f, 0.34f, 0.03f);
                k.Box(paint, cx, gTop - 0.17f, -0.01f, sw, 0.34f, 0.2f, 0.03f);
                int nm = Mathf.Max(1, Mathf.RoundToInt(sw / 1.4f));
                for (int i = 0; i <= nm; i++) k.Box(paint, a + i * sw / nm, (0.75f + gTop - 0.34f) / 2f, 0.06f, 0.13f, gTop - 1.09f, 0.12f);
                // the dressed window: a dark backdrop, two shelves, things on them
                var back = k.M(s.Paint == "wood_red" ? new[] { "wood_teal", "wood_green", "wood_dark", "navy", s.Paint } : new[] { s.Paint });
                k.Box(back, cx, 1.5f, 1.75f, sw - 0.1f, 1.7f, 0.06f);
                var shelf = k.M("wood_white", "wood", "trim_white");
                // two shelves and a plinth: fewer, larger things, grouped, each shop its own kind
                for (int row = 0; row < 2; row++)
                {
                    float y = 0.86f + row * 0.82f;
                    k.Box(shelf, cx, y, 1.5f, sw - 0.14f, 0.07f, 0.46f);
                    int n = Mathf.Max(2, Mathf.FloorToInt((sw - 0.2f) / 0.56f));
                    for (int i = 0; i < n; i++)
                    {
                        float x = a + (i + 0.5f) * sw / n, r = G39.H(s.X + x, y, 61);
                        var m = k.M(s.Goods[(i + row * 2) % s.Goods.Length], "white");
                        var other = k.M(s.Goods[(i + row * 2 + 1) % s.Goods.Length], "white");
                        Item(k, s.Icon, r, m, other, x, y + 0.035f);
                    }
                }
            }
            // the fascia: painted, under a deep shop cornice
            k.Box(paint, 0f, gf - 0.44f, -0.09f, w - 0.1f, 0.66f, 0.12f, 0.02f);
            k.Box(trim, 0f, gf - 0.1f, -0.2f, w + 0.34f, 0.16f, 0.56f, 0.05f);
            k.Box(trim, 0f, gf - 0.23f, -0.14f, w + 0.16f, 0.1f, 0.36f, 0.03f);
            foreach (float x in new[] { -w / 2f + 0.3f, w / 2f - 0.3f }) k.Box(trim, x, gf - 0.45f, -0.3f, 0.4f, 0.62f, 0.34f, 0.08f);

            // awnings: closed cheeks and a rolled front edge, so they are solid things
            var cloth = k.M(s.Awning);
            for (int i = 0; i + 1 < s.AwningSpan.Length; i += 2)
            {
                float x0 = s.AwningSpan[i], x1 = s.AwningSpan[i + 1], top = gf - 0.15f;
                foreach (float x in new[] { x0, x1 })
                {
                    Vector3 p = k.O + G39.V(x, top, -0.02f), q = k.O + G39.V(x, top - s.Drop, -s.Depth), r = k.O + G39.V(x, top - s.Drop - 0.06f, -0.02f);
                    float side = x == x0 ? -1f : 1f;
                    cloth.Flat(p, q, r, p - Vector3.right * side); cloth.Flat(p, q, r, p + Vector3.right * side);
                }
                G39.Tube(cloth, new[] { k.O + G39.V(x0, top - s.Drop, -s.Depth - 0.03f), k.O + G39.V(x1, top - s.Drop, -s.Depth - 0.03f) }, 0.09f, 0.09f, 7, new Rect(0, 0, 0.3f, x1 - x0));
            }

            // a round plaque on the left pilaster (a picture, no words) and a lantern over the door
            {
                float x = -w / 2f + 0.3f; if (Mathf.Abs(x - s.DoorX) < 1f) x = w / 2f - 0.3f;
                Vector3 c = k.O + G39.V(x, 2.35f, -0.42f);
                Disc(k.M("white", "trim_white", "trim_cream"), c, 0.42f, 0.08f);
                Ring(paint, c + G39.V(0, 0, -0.05f), 0.42f, 0.055f);
                Icon(k, s.Icon, c + G39.V(0, 0, -0.1f));
                var iron = k.M("iron", "black", s.Paint);
                Vector3 d = k.O + G39.V(s.DoorX, 3.0f, -0.14f);
                G39.Tube(iron, new[] { d + G39.V(0, 0.34f, 0.16f), d + G39.V(0, 0.34f, 0f), d + G39.V(0, 0.18f, -0.02f) }, 0.035f, 0.03f, 5, new Rect(0, 0, 0.2f, 1f));
                Ball(k.M("lantern", "yellow", "white"), d + G39.V(0, -0.02f, -0.02f), G39.V(0.15f, 0.19f, 0.15f));
                k.Box(iron, s.DoorX, 3.0f + 0.19f, -0.16f, 0.34f, 0.06f, 0.3f, 0.02f);
            }
            // tubs of greenery either side of the door
            if (has.Contains("leaf_b"))
                foreach (float x in new[] { s.DoorX - 1.2f, s.DoorX + 1.2f })
                {
                    if (Mathf.Abs(x) > w / 2f - 0.3f) continue;
                    G39.Lathe(paint, k.O + G39.V(x, 0f, -0.21f), new[] { 0.01f, 0f, 0.18f, 0f, 0.25f, 0.5f, 0.28f, 0.56f, 0.22f, 0.56f, 0.01f, 0.52f }, 10);
                    var leaf = k.M("leaf_b");
                    Plants39.Mound(leaf, k.O + G39.V(x, 0.76f, -0.21f), G39.V(0.5f, 0.5f, 0.5f), 10);
                    Plants39.Mound(leaf, k.O + G39.V(x, 1.12f, -0.21f), G39.V(0.36f, 0.42f, 0.36f), 7);
                }

            // upstairs: deep hoods, heavy sills, a shadow under each head; corner stones; a string course
            int across = s.Across > 0 ? s.Across : Mathf.Max(2, Mathf.FloorToInt((w - 0.8f) / 2.2f));
            var dark = k.M("iron", "black", "wood_dark", "navy", "wood_navy");
            for (int f = 0; f < s.Floors; f++)
            {
                for (int i = 0; i < across; i++)
                {
                    float x = ((i + 0.5f) / across - 0.5f) * (w - 1.4f), y = gf + f * s.Fh + s.Fh * 0.52f, wh = s.Fh * 0.48f, ww = 1.05f;
                    k.Box(dark, x, y + wh / 2f - 0.07f, -0.035f, ww, 0.14f, 0.02f);
                    if (s.Arched) continue;
                    k.Box(trim, x, y + wh / 2f + 0.34f, -0.19f, ww + 0.56f, 0.13f, 0.4f, 0.04f);
                    k.Box(trim, x, y + wh / 2f + 0.22f, -0.11f, ww + 0.36f, 0.12f, 0.24f, 0.03f);
                    if (s.Boxes && f == 0) continue;
                    k.Box(trim, x, y - wh / 2f - 0.19f, -0.2f, ww + 0.56f, 0.14f, 0.42f, 0.04f);
                    foreach (float e in new[] { -0.5f, 0.5f }) k.Box(trim, x + e * ww, y - wh / 2f - 0.34f, -0.11f, 0.13f, 0.18f, 0.22f, 0.03f);
                }
                if (f > 0) k.Box(trim, 0f, gf + f * s.Fh - 0.04f, -0.1f, w + 0.1f, 0.18f, 0.24f, 0.04f);
            }
            float top2 = gf + s.Floors * s.Fh;
            int q2 = 0;
            for (float y = gf + 0.36f; y < top2 - 0.3f; y += 0.44f, q2++)
                foreach (float e in new[] { -1f, 1f })
                {
                    float wide = q2 % 2 == 0 ? 0.56f : 0.36f;
                    k.Box(trim, e * (w / 2f - wide / 2f), y, -0.07f, wide, 0.38f, 0.14f, 0.035f);
                }
            // chimneys behind the parapet, so the roof line is not a ruled edge
            var brick = k.M("brick_old", "brick_red", "brick_mix", "plaster_tan", "plaster_yellow", "plaster_pale");
            foreach (var at in s.Floors == 1 ? new[] { new Vector2(-0.3f, 2.6f), new Vector2(0.34f, 3.4f) } : new[] { new Vector2(0.32f, 3f), new Vector2(-0.36f, 4.2f) })
            {
                float x = at.x * w;
                k.Box(brick, x, top2 + 0.75f, at.y, 0.72f, 1.9f, 0.6f, 0.03f);
                k.Box(trim, x, top2 + 1.76f, at.y, 0.88f, 0.14f, 0.76f, 0.04f);
                foreach (float e in new[] { -0.17f, 0.17f }) G39.Lathe(paint, k.O + G39.V(x + e, top2 + 1.82f, at.y), new[] { 0.13f, 0f, 0.1f, 0.42f, 0.01f, 0.42f }, 8);
            }
            k.Parts.Remove("_none");
            var res = new Dictionary<string, Part39>(); foreach (var p in k.Parts.Values) res[p.Material] = p;
            return res;
        }

        /// <summary>One thing in a window: hats and bags, lamps and cushions, records and horns, loaves and cakes, balls and tins, flasks, books.</summary>
        static void Item(Kit k, int kind, float r, Part39 m, Part39 other, float x, float y)
        {
            Vector3 p = k.O + G39.V(x, y, 1.42f);
            switch (kind)
            {
                case 0:
                    if (r < 0.5f) { G39.Lathe(m, p, new[] { 0.01f, 0f, 0.24f, 0.01f, 0.23f, 0.05f, 0.13f, 0.07f, 0.12f, 0.24f, 0.01f, 0.26f }, 9); G39.Lathe(other, p, new[] { 0.135f, 0.08f, 0.135f, 0.13f }, 9); }
                    else { k.Box(m, x, y + 0.17f, 1.42f, 0.34f, 0.34f, 0.16f, 0.05f); G39.Tube(other, new[] { p + G39.V(-0.1f, 0.34f, 0), p + G39.V(0, 0.48f, 0), p + G39.V(0.1f, 0.34f, 0) }, 0.025f, 0.025f, 5, new Rect(0, 0, 0.1f, 0.5f)); }
                    break;
                case 1:
                    if (r < 0.5f) { G39.Lathe(other, p, new[] { 0.01f, 0f, 0.11f, 0f, 0.04f, 0.05f, 0.035f, 0.26f }, 7); G39.Lathe(m, p, new[] { 0.21f, 0.22f, 0.12f, 0.5f, 0.01f, 0.5f }, 9); }
                    else { Ball(m, p + G39.V(0, 0.16f, 0), G39.V(0.2f, 0.17f, 0.1f)); Ball(other, p + G39.V(0.16f, 0.11f, -0.06f), G39.V(0.12f, 0.11f, 0.08f)); }
                    break;
                case 2:
                    Disc(m, p + G39.V(0, 0.22f, 0), 0.22f, 0.04f); Disc(other, p + G39.V(0, 0.22f, -0.03f), 0.08f, 0.02f);
                    break;
                case 3:
                    if (r < 0.55f) { Ball(m, p + G39.V(-0.06f, 0.1f, 0), G39.V(0.2f, 0.11f, 0.12f)); Ball(other, p + G39.V(0.14f, 0.08f, -0.08f), G39.V(0.11f, 0.09f, 0.1f)); }
                    else { G39.Lathe(m, p, new[] { 0.01f, 0f, 0.2f, 0f, 0.2f, 0.16f, 0.01f, 0.17f }, 9); G39.Lathe(other, p, new[] { 0.01f, 0.17f, 0.13f, 0.17f, 0.13f, 0.28f, 0.01f, 0.29f }, 9); Ball(m, p + G39.V(0, 0.32f, 0), G39.V(0.045f, 0.045f, 0.045f)); }
                    break;
                case 4:
                    if (r < 0.5f) Ball(m, p + G39.V(0, 0.15f, 0), G39.V(0.16f, 0.16f, 0.16f));
                    else { k.Box(m, x, y + 0.2f, 1.42f, 0.28f, 0.4f, 0.18f, 0.04f); k.Box(other, x, y + 0.2f, 1.32f, 0.2f, 0.14f, 0.02f, 0.005f); }
                    break;
                case 5:
                    if (r < 0.5f) { G39.Lathe(m, p, new[] { 0.01f, 0f, 0.19f, 0f, 0.06f, 0.26f, 0.05f, 0.38f, 0.075f, 0.4f }, 9); }
                    else { G39.Lathe(other, p, new[] { 0.01f, 0f, 0.12f, 0f, 0.04f, 0.06f, 0.035f, 0.14f }, 8); Ball(m, p + G39.V(0, 0.27f, 0), G39.V(0.15f, 0.15f, 0.15f)); }
                    break;
                default:
                    for (int i = 0; i < 4; i++)
                    {
                        var c = i % 2 == 0 ? m : other; float hh = 0.3f + 0.09f * G39.H(x + i, y, 9);
                        k.Box(c, x - 0.17f + i * 0.11f, y + hh / 2f, 1.42f, 0.09f, hh, 0.22f, 0.008f);
                    }
                    break;
            }
        }

        static void Icon(Kit k, int icon, Vector3 c)
        {
            var z = new Vector3(0, 0, -0.01f);
            switch (icon)
            {
                case 0: { var m = k.M("pink", "red"); m.Flat(c, c + G39.V(-0.26f, 0.17f, 0), c + G39.V(-0.26f, -0.17f, 0), c + Vector3.forward); m.Flat(c, c + G39.V(0.26f, 0.17f, 0), c + G39.V(0.26f, -0.17f, 0), c + Vector3.forward); Ball(m, c, G39.V(0.08f, 0.08f, 0.05f)); break; }
                case 1: { var m = k.M("yellow", "orange"); k.Box(m, c.x - k.O.x, c.y - k.O.y - 0.04f, c.z - k.O.z, 0.42f, 0.14f, 0.04f, 0.015f); k.Box(m, c.x - k.O.x, c.y - k.O.y + 0.1f, c.z - k.O.z, 0.32f, 0.16f, 0.03f, 0.01f); break; }
                case 2: { var m = k.M("purple", "black"); Ball(m, c + G39.V(-0.08f, -0.15f, 0), G39.V(0.12f, 0.09f, 0.04f)); k.Box(m, c.x - k.O.x + 0.03f, c.y - k.O.y + 0.04f, c.z - k.O.z, 0.05f, 0.4f, 0.03f); k.Box(m, c.x - k.O.x + 0.11f, c.y - k.O.y + 0.2f, c.z - k.O.z, 0.18f, 0.08f, 0.03f); break; }
                case 3: { var m = k.M("orange", "brown"); Ball(m, c, G39.V(0.27f, 0.17f, 0.07f)); for (int i = -1; i <= 1; i++) Ball(k.M("white"), c + G39.V(i * 0.11f, 0.06f, -0.07f), G39.V(0.025f, 0.08f, 0.02f)); break; }
                case 4: { var m = k.M("brown", "orange"); Ball(m, c + G39.V(0, -0.09f, 0), G39.V(0.17f, 0.13f, 0.05f)); for (int i = 0; i < 4; i++) { float a = (-50f + i * 33f) * Mathf.Deg2Rad; Ball(m, c + G39.V(Mathf.Sin(a) * 0.23f, 0.05f + Mathf.Cos(a) * 0.14f, 0), G39.V(0.07f, 0.08f, 0.04f)); } break; }
                case 6: { var m = k.M("yellow", "orange"); k.Box(m, c.x - k.O.x, c.y - k.O.y + 0.03f, c.z - k.O.z, 0.1f, 0.34f, 0.03f); m.Flat(c + G39.V(-0.05f, -0.14f, 0) + z, c + G39.V(0.05f, -0.14f, 0) + z, c + G39.V(0, -0.25f, 0) + z, c + Vector3.forward); break; }
                default: { var m = k.M("green", "blue"); m.Flat(c + G39.V(0, 0.12f, 0) + z, c + G39.V(-0.2f, -0.2f, 0) + z, c + G39.V(0.2f, -0.2f, 0) + z, c + Vector3.forward); k.Box(m, c.x - k.O.x, c.y - k.O.y + 0.15f, c.z - k.O.z, 0.09f, 0.18f, 0.03f); break; }
            }
        }

        public static void Ball(Part39 m, Vector3 c, Vector3 r)
        {
            G39.Ico(1, out var v, out var t);
            int first = m.P.Count;
            foreach (var d in v) m.Vert(c + G39.V(d.x * r.x, d.y * r.y, d.z * r.z), G39.V(d.x / r.x, d.y / r.y, d.z / r.z).normalized);
            for (int i = 0; i < t.Length; i += 3) m.Tri(first + t[i], first + t[i + 1], first + t[i + 2]);
        }

        static void Disc(Part39 m, Vector3 c, float r, float depth)
        {
            const int N = 18;
            int mid = m.Vert(c + G39.V(0, 0, -depth * 0.5f), Vector3.back), first = m.P.Count;
            for (int i = 0; i < N; i++) { float a = i * Mathf.PI * 2f / N; m.Vert(c + G39.V(Mathf.Cos(a) * r, Mathf.Sin(a) * r, -depth * 0.5f), Vector3.back); }
            for (int i = 0; i < N; i++) m.Tri(mid, first + i, first + (i + 1) % N);
        }

        static void Ring(Part39 m, Vector3 c, float r, float thick)
        {
            const int N = 18;
            var path = new Vector3[N + 1];
            for (int i = 0; i <= N; i++) { float a = i * Mathf.PI * 2f / N; path[i] = c + G39.V(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0); }
            G39.Tube(m, path, thick, thick, 5, new Rect(0, 0, 0.2f, 1f));
        }
    }
}
