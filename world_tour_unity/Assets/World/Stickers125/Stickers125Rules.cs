using System;
using System.Collections.Generic;
using WorldTour.Core.Maths.Gen;

namespace WorldTour.World.Stickers125
{
    /// <summary>What one pick-up gave. All false and zero when the sticker was already found (or does not exist).</summary>
    public struct S125Found
    {
        public bool New;
        public int Coins;
        /// <summary>How many of this area's ten she has now.</summary>
        public int InArea;
        public bool AreaComplete;
        /// <summary>True only the one time the area's gift is handed over (its flag is written to the save at once).</summary>
        public bool GiftNow;
        public string Area, Design;
        public int N;
    }

    /// <summary>
    /// Stage 12.5 (STICKERS): what she has found. Per area a bit mask (bit n-1 = sticker n) and the set of areas whose full-page gift was given. Plain C#, no Unity.
    /// Saved as one top-level key <c>stick125</c> beside <c>world</c>, written only when not empty, so an old save loads as nothing found.
    /// </summary>
    public sealed class Stk125State
    {
        public const string SaveKey = "stick125";
        public readonly Dictionary<string, int> Found = new Dictionary<string, int>();
        public readonly HashSet<string> Gifts = new HashSet<string>();

        public bool IsEmpty { get { foreach (var kv in Found) if (kv.Value != 0) return false; return Gifts.Count == 0; } }

        public bool Has(string area, int n)
        {
            int m;
            return n >= 1 && n <= Stickers125Data.PerArea && area != null && Found.TryGetValue(area, out m) && (m & (1 << (n - 1))) != 0;
        }

        public int Count(string area)
        {
            int m, c = 0;
            if (area == null || !Found.TryGetValue(area, out m)) return 0;
            for (int i = 0; i < Stickers125Data.PerArea; i++) if ((m & (1 << i)) != 0) c++;
            return c;
        }

        public int Total { get { int c = 0; foreach (string a in Found.Keys) c += Count(a); return c; } }

        /// <summary>The save key of one sticker ("coffee:3").</summary>
        public static string Key(string area, int n) { return area + ":" + n; }

        /// <summary>Marks a sticker found. Asking again gives <see cref="S125Found.New"/> false and nothing else: coins and the gift are granted once, ever.</summary>
        public S125Found Find(Stickers125Data data, string area, int n)
        {
            var r = new S125Found { Area = area, N = n };
            S125Area a = data != null ? data.Area(area) : null;
            S125Sticker s = a != null ? a.ByN(n) : null;
            if (s == null) return r;
            r.Design = s.Design;
            r.InArea = Count(area);
            if (Has(area, n)) return r;
            int m; Found.TryGetValue(area, out m);
            Found[area] = m | (1 << (n - 1));
            r.New = true;
            r.Coins = data.Coins;
            r.InArea = Count(area);
            r.AreaComplete = r.InArea >= Math.Min(Stickers125Data.PerArea, a.Stickers.Count) && a.Stickers.Count > 0;
            if (r.AreaComplete && !Gifts.Contains(area)) { Gifts.Add(area); r.GiftNow = true; }
            return r;
        }

        public void Reset() { Found.Clear(); Gifts.Clear(); }

        public static Stk125State Read(JsonValue v)
        {
            var s = new Stk125State();
            if (v == null || v.Kind != JsonKind.Object) return s;
            JsonValue f = v["found"];
            if (f != null && f.Kind == JsonKind.Object)
                foreach (string k in f.Keys)
                {
                    JsonValue m = f[k];
                    if (k.Length == 0 || m == null || m.Kind != JsonKind.Number) continue;
                    int mask = Math.Max(0, Math.Min((1 << Stickers125Data.PerArea) - 1, (int)m.Number));
                    if (mask != 0) s.Found[k] = mask;
                }
            JsonValue g = v["gifts"];
            if (g != null && g.Kind == JsonKind.Array) foreach (JsonValue x in g.Items) if (x != null && x.Kind == JsonKind.String && x.String.Length > 0) s.Gifts.Add(x.String);
            return s;
        }

        public JsonValue ToJson()
        {
            JsonValue o = JsonValue.Obj();
            var names = new List<string>(Found.Keys);
            names.Sort(StringComparer.Ordinal);
            JsonValue f = JsonValue.Obj();
            foreach (string k in names) if (Found[k] != 0) f.Set(k, JsonValue.Num(Found[k]));
            o.Set("found", f);
            if (Gifts.Count > 0)
            {
                var gl = new List<string>(Gifts); gl.Sort(StringComparer.Ordinal);
                var items = new List<JsonValue>();
                foreach (string g in gl) items.Add(JsonValue.Str(g));
                o.Set("gifts", JsonValue.Arr(items));
            }
            return o;
        }
    }
}
