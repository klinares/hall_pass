using System;
using System.Collections.Generic;
using WorldTour.Core.Maths.Gen;

namespace WorldTour.Core.Tour
{
    /// <summary>What the everyday gremlins of one place remember (stage 13, BATTLE13).</summary>
    public sealed class Grem13Place
    {
        /// <summary>The day ("YYYY-MM-DD", the player's clock) the spots in <see cref="Mask"/> were cleared. Empty when none ever was.</summary>
        public string Day = "";
        /// <summary>Bit n = spot n (0 based) was cleared on <see cref="Day"/>. It only counts on that day: the next day every spot is back.</summary>
        public int Mask;
        /// <summary>The "Static cleared" counter of this place: every gremlin ever cleared here (it only goes up).</summary>
        public int Cleared;

        public bool IsEmpty { get { return Mask == 0 && Cleared == 0 && string.IsNullOrEmpty(Day); } }
    }

    /// <summary>
    /// Stage 13 (BATTLE13): the save side of the battle system, kept in the world state (<c>world.grem13</c>, see <see cref="WorldSave"/>). Written only when it is not empty,
    /// so an older save round-trips exactly as it was and loads as "nothing cleared, nothing beaten, no reward given".
    /// <see cref="Places"/>: per place id, the day stamp and cleared spots (daily respawn) and the lifetime counter. <see cref="Bosses"/>: the venues whose boss is beaten.
    /// <see cref="Rewards"/>: the reward keys already given (each is granted once, ever).
    /// </summary>
    public sealed class Grem13State
    {
        public readonly Dictionary<string, Grem13Place> Places = new Dictionary<string, Grem13Place>();
        public readonly List<string> Bosses = new List<string>();
        public readonly List<string> Rewards = new List<string>();

        public bool IsEmpty
        {
            get
            {
                if (Bosses.Count > 0 || Rewards.Count > 0) return false;
                foreach (var kv in Places) if (!kv.Value.IsEmpty) return false;
                return true;
            }
        }

        public Grem13Place Place(string id, bool create)
        {
            if (string.IsNullOrEmpty(id)) return null;
            Grem13Place p;
            if (Places.TryGetValue(id, out p)) return p;
            if (!create) return null;
            p = new Grem13Place();
            Places[id] = p;
            return p;
        }

        public int TotalCleared { get { int n = 0; foreach (var kv in Places) n += kv.Value.Cleared; return n; } }

        // ---------- json (an object under the key "grem13") ----------

        public static Grem13State Read(JsonValue v)
        {
            var s = new Grem13State();
            if (v == null || v.Kind != JsonKind.Object) return s;
            JsonValue places = v["places"];
            if (places != null && places.Kind == JsonKind.Object)
                foreach (string key in places.Keys)
                {
                    JsonValue o = places[key];
                    if (o == null || o.Kind != JsonKind.Object || string.IsNullOrEmpty(key)) continue;
                    var p = new Grem13Place();
                    JsonValue d = o["day"];
                    if (d != null && d.Kind == JsonKind.String) p.Day = d.String;
                    JsonValue m = o["mask"];
                    if (m != null && m.Kind == JsonKind.Number) p.Mask = Math.Max(0, Math.Min(1023, (int)m.Number));
                    JsonValue n = o["n"];
                    if (n != null && n.Kind == JsonKind.Number) p.Cleared = Math.Max(0, Math.Min(1000000, (int)n.Number));
                    if (!p.IsEmpty) s.Places[key] = p;
                }
            ReadList(v["bosses"], s.Bosses);
            ReadList(v["rewards"], s.Rewards);
            return s;
        }

        static void ReadList(JsonValue a, List<string> into)
        {
            if (a == null || a.Kind != JsonKind.Array) return;
            foreach (JsonValue x in a.Items) if (x != null && x.Kind == JsonKind.String && x.String.Length > 0 && !into.Contains(x.String)) into.Add(x.String);
        }

        public JsonValue ToJson()
        {
            JsonValue o = JsonValue.Obj();
            var names = new List<string>(Places.Keys);
            names.Sort(StringComparer.Ordinal);
            JsonValue places = JsonValue.Obj();
            foreach (string id in names)
            {
                Grem13Place p = Places[id];
                if (p.IsEmpty) continue;
                JsonValue po = JsonValue.Obj();
                if (!string.IsNullOrEmpty(p.Day)) po.Set("day", p.Day);
                if (p.Mask != 0) po.Set("mask", JsonValue.Num(p.Mask));
                if (p.Cleared != 0) po.Set("n", JsonValue.Num(p.Cleared));
                places.Set(id, po);
            }
            o.Set("places", places);
            if (Bosses.Count > 0) o.Set("bosses", StrArr(Bosses));
            if (Rewards.Count > 0) o.Set("rewards", StrArr(Rewards));
            return o;
        }

        static JsonValue StrArr(List<string> l)
        {
            var items = new List<JsonValue>();
            foreach (string s in l) items.Add(JsonValue.Str(s));
            return JsonValue.Arr(items);
        }
    }
}
