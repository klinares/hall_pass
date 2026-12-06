using System;
using System.Collections.Generic;
using WorldTour.Core.Data;
using WorldTour.Core.Maths.Gen;

namespace WorldTour.World.Gremlins13
{
    /// <summary>One everyday gremlin's spot in a place: where it stands, which way it faces (degrees, 0 = +z, clockwise from above), its size and its color index (0..5).</summary>
    public sealed class G13Spot
    {
        public float X, Z, Yaw;
        public G13Size Size;
        public int Color;
        /// <summary>"fuzz" (the everyday Fuzzball, the default) or "wire" (the tougher Wirehead: one more answer).</summary>
        public string Kind = "fuzz";
        public bool Wire { get { return Kind == "wire"; } }
    }

    /// <summary>One venue boss (data only: the rules are in <see cref="Boss13Run"/>).</summary>
    public sealed class G13Boss
    {
        public string Id, Venue, Name;
        public int[] Answers = new int[0];
        public float X, Z, Yaw;
        public int Color;
        public int Coins;
        /// <summary>Reward ids (placeholder art, see the art requests): the journal sticker key and its name and art id, the home trophy id, the wardrobe item id.</summary>
        public string StickerId, StickerName, StickerArt, TrophyId, WearId;
    }

    /// <summary>
    /// Stage 13 (BATTLE13): <c>StreamingAssets/gremlins13.json</c> read into plain objects. Strict about shape (a bad file means "no gremlins" and a log line, never a crash).
    /// <code>{ "version": 1, "places": { "hub": [ {"x":..,"z":..,"yaw":..,"size":"small|medium|large","color":0..5}, ... ], "coffee": [...] },
    ///   "bosses": [ {"id":"feedback_fiend","venue":"club","name":"The Feedback Fiend","phases":3,"answers":[3,3,3],"x":..,"z":..,"yaw":..,"color":0,"coins":40,
    ///                "sticker":{"id":"grem13-club","name":"..","art":".."},"trophy":"furn:trophy_club","wear":"hat:crown"} ] }</code>
    /// </summary>
    public sealed class Gremlins13Data
    {
        public readonly Dictionary<string, List<G13Spot>> Places = new Dictionary<string, List<G13Spot>>();
        public readonly List<G13Boss> Bosses = new List<G13Boss>();
        public readonly List<string> Problems = new List<string>();

        public List<G13Spot> SpotsOf(string place)
        {
            List<G13Spot> l;
            return place != null && Places.TryGetValue(place, out l) ? l : new List<G13Spot>();
        }

        public G13Boss BossOfVenue(string venue)
        {
            foreach (G13Boss b in Bosses) if (b.Venue == venue) return b;
            return null;
        }

        public G13Boss BossById(string id)
        {
            foreach (G13Boss b in Bosses) if (b.Id == id) return b;
            return null;
        }

        static float F(JsonValue v, string k, float d) { JsonValue x = v[k]; return x != null && x.Kind == JsonKind.Number ? (float)x.Number : d; }
        static string S(JsonValue v, string k) { JsonValue x = v[k]; return x != null && x.Kind == JsonKind.String ? x.String : ""; }

        public static Gremlins13Data Parse(string text)
        {
            var d = new Gremlins13Data();
            JsonValue root;
            try { root = StrictJson.Parse(text ?? ""); }
            catch (Exception e) { d.Problems.Add("gremlins13.json does not parse: " + e.Message); return d; }
            if (root == null || root.Kind != JsonKind.Object) { d.Problems.Add("gremlins13.json is not an object"); return d; }
            JsonValue places = root["places"];
            if (places != null && places.Kind == JsonKind.Object)
                foreach (string id in places.Keys)
                {
                    JsonValue arr = places[id];
                    if (arr == null || arr.Kind != JsonKind.Array) { d.Problems.Add("places." + id + " is not a list"); continue; }
                    var l = new List<G13Spot>();
                    foreach (JsonValue o in arr.Items)
                    {
                        if (o == null || o.Kind != JsonKind.Object || o["x"] == null || o["z"] == null) { d.Problems.Add("a spot of " + id + " has no x and z"); continue; }
                        l.Add(new G13Spot { X = F(o, "x", 0f), Z = F(o, "z", 0f), Yaw = F(o, "yaw", 0f), Size = Gremlins13Rules.ParseSize(S(o, "size")), Color = Math.Max(0, Math.Min(5, (int)F(o, "color", l.Count))), Kind = S(o, "kind") == "wire" ? "wire" : "fuzz" });
                    }
                    d.Places[id] = l;
                }
            JsonValue bosses = root["bosses"];
            if (bosses != null && bosses.Kind == JsonKind.Array)
                foreach (JsonValue o in bosses.Items)
                {
                    if (o == null || o.Kind != JsonKind.Object) continue;
                    var b = new G13Boss { Id = S(o, "id"), Venue = S(o, "venue"), Name = S(o, "name"), X = F(o, "x", 0f), Z = F(o, "z", 0f), Yaw = F(o, "yaw", 0f), Color = Math.Max(0, Math.Min(5, (int)F(o, "color", 0f))), Coins = (int)F(o, "coins", 30) };
                    JsonValue a = o["answers"];
                    var ans = new List<int>();
                    if (a != null && a.Kind == JsonKind.Array) foreach (JsonValue x in a.Items) if (x != null && x.Kind == JsonKind.Number) ans.Add((int)x.Number);
                    b.Answers = ans.ToArray();
                    JsonValue st = o["sticker"];
                    if (st != null && st.Kind == JsonKind.Object) { b.StickerId = S(st, "id"); b.StickerName = S(st, "name"); b.StickerArt = S(st, "art"); }
                    b.TrophyId = S(o, "trophy"); b.WearId = S(o, "wear");
                    if (b.Id.Length == 0 || b.Venue.Length == 0) { d.Problems.Add("a boss has no id or venue"); continue; }
                    if (!Gremlins13Rules.BossPhasesOk(b.Answers)) { d.Problems.Add("boss " + b.Id + " has bad phases"); continue; }
                    d.Bosses.Add(b);
                }
            return d;
        }
    }
}
