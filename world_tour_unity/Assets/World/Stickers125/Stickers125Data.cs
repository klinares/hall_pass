using System;
using System.Collections.Generic;
using WorldTour.Core.Data;
using WorldTour.Core.Maths.Gen;

namespace WorldTour.World.Stickers125
{
    /// <summary>One hidden sticker: where its decal sits (a point on a wall and the wall's outward direction), where she can stand to take it, the walk-line point it was checked from.</summary>
    public sealed class S125Sticker
    {
        /// <summary>1 to 10 within its area.</summary>
        public int N;
        /// <summary>Art id, "stk125_&lt;theme&gt;_&lt;name&gt;" (and "_b" in the streets).</summary>
        public string Design = "";
        public float X, Y, Z;
        /// <summary>The wall's outward direction on the ground plane (unit length); the decal faces along it.</summary>
        public float Nx, Nz, Ny;   // Ny 1 = a sticker lying on the ground (the hub's plaza and park have no walls), else a wall sticker facing (Nx, Nz)
        public bool Floor { get { return Ny > 0.5f; } }
        /// <summary>Where she stands to take it (on the walkable floor, reachable) and the nearest point on a walk line (where the visibility check stands).</summary>
        public float Sx, Sz, Wx, Wz;
        /// <summary>The visibility check made when the data was made (share of 5 quad points seen from <see cref="Wx"/>,<see cref="Wz"/>, 0..1).</summary>
        public float Vis = 1f;
        /// <summary>A little tilt of the decal in degrees, so the ten do not look stamped.</summary>
        public float Tilt;
    }

    /// <summary>One area's ten stickers and what a full page gives.</summary>
    public sealed class S125Area
    {
        /// <summary>"hub", a venue id ("coffee"), or a street ("st_coffee").</summary>
        public string Id = "";
        public string Name = "";
        /// <summary>The theme the ten designs belong to ("town", "coffee", ...).</summary>
        public string Theme = "";
        /// <summary>The gift for all ten: a home piece id ("furn:rug_star") or a wardrobe id, and its name for the line.</summary>
        public string Gift = "", GiftName = "";
        public readonly List<S125Sticker> Stickers = new List<S125Sticker>();
        public S125Sticker ByN(int n) { foreach (S125Sticker s in Stickers) if (s.N == n) return s; return null; }
        public bool IsStreet { get { return Id.StartsWith("st_", StringComparison.Ordinal); } }
    }

    /// <summary>
    /// Stage 12.5 (STICKERS): <c>StreamingAssets/stickers125.json</c> read into plain objects. Strict about shape: a bad file means "no stickers" and a log line, never a crash.
    /// <code>{ "version": 1, "coins": 3, "designs": { "stk125_coffee_cup": "coffee cup", ... },
    ///   "areas": [ { "id": "coffee", "name": "the coffee street", "theme": "coffee", "gift": "furn:menu", "giftName": "chalk board",
    ///                "stickers": [ { "n": 1, "design": "stk125_coffee_cup", "x":..,"y":..,"z":..,"nx":..,"nz":..,"sx":..,"sz":..,"wx":..,"wz":..,"vis":1,"tilt":4 } ] } ] }</code>
    /// </summary>
    public sealed class Stickers125Data
    {
        public const int PerArea = 10;
        /// <summary>Coins for each sticker (the data's "coins", default 3).</summary>
        public int Coins = 3;
        public readonly List<S125Area> Areas = new List<S125Area>();
        public readonly Dictionary<string, string> DesignNames = new Dictionary<string, string>();
        public readonly List<string> Problems = new List<string>();

        public S125Area Area(string id) { foreach (S125Area a in Areas) if (a.Id == id) return a; return null; }
        public int TotalStickers { get { int n = 0; foreach (S125Area a in Areas) n += a.Stickers.Count; return n; } }
        public string NameOf(string design) { string n; return design != null && DesignNames.TryGetValue(design, out n) ? n : "sticker"; }

        static float F(JsonValue v, string k, float d) { JsonValue x = v[k]; return x != null && x.Kind == JsonKind.Number ? (float)x.Number : d; }
        static string S(JsonValue v, string k) { JsonValue x = v[k]; return x != null && x.Kind == JsonKind.String ? x.String : ""; }

        public static Stickers125Data Parse(string text)
        {
            var d = new Stickers125Data();
            JsonValue root;
            try { root = StrictJson.Parse(text ?? ""); }
            catch (Exception e) { d.Problems.Add("stickers125.json does not parse: " + e.Message); return d; }
            if (root == null || root.Kind != JsonKind.Object) { d.Problems.Add("stickers125.json is not an object"); return d; }
            d.Coins = Math.Max(0, Math.Min(50, (int)F(root, "coins", 3)));
            JsonValue des = root["designs"];
            if (des != null && des.Kind == JsonKind.Object)
                foreach (string k in des.Keys) { JsonValue n = des[k]; if (n != null && n.Kind == JsonKind.String) d.DesignNames[k] = n.String; }
            JsonValue areas = root["areas"];
            if (areas == null || areas.Kind != JsonKind.Array) { d.Problems.Add("stickers125.json has no areas list"); return d; }
            foreach (JsonValue a in areas.Items)
            {
                if (a == null || a.Kind != JsonKind.Object || S(a, "id").Length == 0) { d.Problems.Add("an area has no id"); continue; }
                var area = new S125Area { Id = S(a, "id"), Name = S(a, "name"), Theme = S(a, "theme"), Gift = S(a, "gift"), GiftName = S(a, "giftName") };
                if (area.Name.Length == 0) area.Name = area.Id;
                if (d.Area(area.Id) != null) { d.Problems.Add("area " + area.Id + " is listed twice"); continue; }
                JsonValue st = a["stickers"];
                if (st != null && st.Kind == JsonKind.Array)
                    foreach (JsonValue o in st.Items)
                    {
                        if (o == null || o.Kind != JsonKind.Object || o["x"] == null || o["z"] == null) { d.Problems.Add("a sticker of " + area.Id + " has no x and z"); continue; }
                        var s = new S125Sticker
                        {
                            N = (int)F(o, "n", area.Stickers.Count + 1), Design = S(o, "design"),
                            X = F(o, "x", 0f), Y = F(o, "y", 1f), Z = F(o, "z", 0f), Nx = F(o, "nx", 0f), Nz = F(o, "nz", -1f), Ny = F(o, "ny", 0f),
                            Sx = F(o, "sx", 0f), Sz = F(o, "sz", 0f), Wx = F(o, "wx", 0f), Wz = F(o, "wz", 0f), Vis = F(o, "vis", 1f), Tilt = F(o, "tilt", 0f),
                        };
                        if (s.N < 1 || s.N > PerArea) { d.Problems.Add(area.Id + " sticker n=" + s.N + " is out of 1.." + PerArea); continue; }
                        if (area.ByN(s.N) != null) { d.Problems.Add(area.Id + " sticker n=" + s.N + " is listed twice"); continue; }
                        if (s.Ny > 0.5f) { s.Ny = 1f; s.Nx = 0f; s.Nz = 0f; } else s.Ny = 0f;
                        float len = (float)Math.Sqrt(s.Nx * s.Nx + s.Nz * s.Nz);
                        if (s.Floor) { } else if (len < 0.001f) { s.Nx = 0f; s.Nz = -1f; } else { s.Nx /= len; s.Nz /= len; }
                        area.Stickers.Add(s);
                    }
                d.Areas.Add(area);
            }
            return d;
        }
    }
}
