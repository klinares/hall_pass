using System;
using System.Collections.Generic;
using WorldTour.Core.Maths.Gen;
using WorldTour.Core.Progress;

namespace WorldTour.World.Bake22
{
    /// <summary>A pastry as she made it: the recipe and its Look (bench/LOOK_FORMAT.md).</summary>
    public sealed class BakeMade
    {
        public string Recipe = "", Look = "";
        public BakeMade() { }
        public BakeMade(string recipe, string look) { Recipe = recipe ?? ""; Look = look ?? ""; }
    }

    /// <summary>BAKE22: what the bakery remembers, under ONE key of the save (<c>bake22</c> in SaveBlob.Extra). Empty = no key, so an old save round-trips byte for byte.</summary>
    public sealed class BakeState
    {
        public int Stars, Bakes, DayBakes, DayCoins;
        public string Day = "";
        public bool Timer;
        public readonly List<string> Words = new List<string>();
        public readonly List<string> Unlocked = new List<string>();
        /// <summary>Newest first, at most <see cref="BakeSave.WindowMax"/>.</summary>
        public readonly List<BakeMade> Window = new List<BakeMade>();
        public bool IsEmpty { get { return Stars == 0 && Bakes == 0 && DayBakes == 0 && DayCoins == 0 && !Timer && Words.Count == 0 && Unlocked.Count == 0 && Window.Count == 0; } }
    }

    public static class BakeSave
    {
        public const string SaveKey = "bake22";
        public const int WindowMax = 6, LookMax = BakeLook.Max;

        public static BakeState Read(SaveBlob blob)
        {
            var s = new BakeState();
            JsonValue v = blob != null && blob.Extra != null && blob.Extra.Kind == JsonKind.Object ? blob.Extra[SaveKey] : null;
            if (v == null || v.Kind != JsonKind.Object) return s;
            s.Stars = Num(v["stars"]); s.Bakes = Num(v["bakes"]); s.Day = Str(v["day"]); s.DayBakes = Num(v["dayBakes"]); s.DayCoins = Num(v["dayCoins"]);
            s.Timer = Num(v["timer"]) > 0;
            Strings(v["words"], s.Words); Strings(v["unlocked"], s.Unlocked);
            JsonValue w = v["window"];
            if (w != null && w.Kind == JsonKind.Array)
                foreach (JsonValue x in w.Items)
                {
                    if (x == null || x.Kind != JsonKind.Object || s.Window.Count >= WindowMax) continue;
                    string r = Str(x["r"]), look = Str(x["look"]);
                    if (r.Length > 0 && look.Length <= LookMax) s.Window.Add(new BakeMade(r, look));
                }
            return s;
        }
        static void Strings(JsonValue a, List<string> into)
        {
            if (a == null || a.Kind != JsonKind.Array) return;
            foreach (JsonValue x in a.Items) if (x != null && x.Kind == JsonKind.String && x.String.Length > 0 && !into.Contains(x.String)) into.Add(x.String);
        }
        static int Num(JsonValue j) { return j != null && j.Kind == JsonKind.Number ? (int)Math.Max(0, Math.Min(1000000, j.Number)) : (j != null && j.Kind == JsonKind.Bool && j.BoolValue ? 1 : 0); }
        static string Str(JsonValue j) { return j != null && j.Kind == JsonKind.String ? j.String : ""; }

        /// <summary>A newly made pastry goes first; the seventh oldest drops off.</summary>
        public static void AddMade(BakeState st, string recipe, string look)
        {
            if (st == null || string.IsNullOrEmpty(recipe)) return;
            st.Window.Insert(0, new BakeMade(recipe, BakeLook.Clip(look)));
            while (st.Window.Count > WindowMax) st.Window.RemoveAt(st.Window.Count - 1);
        }

        /// <summary>Adds a learned word; true when it is new.</summary>
        public static bool Learn(BakeState st, string word)
        {
            if (st == null || string.IsNullOrEmpty(word) || st.Words.Contains(word)) return false;
            st.Words.Add(word); return true;
        }

        public static void Write(SaveBlob blob, BakeState st)
        {
            if (blob == null || st == null) return;
            if (st.IsEmpty)
            {
                if (blob.Extra != null && blob.Extra.Kind == JsonKind.Object && blob.Extra[SaveKey] != null)
                {
                    JsonValue rest = JsonValue.Obj();
                    foreach (string k in blob.Extra.Keys) if (k != SaveKey) rest.Set(k, blob.Extra[k]);
                    blob.Extra = rest;
                }
                return;
            }
            if (blob.Extra == null || blob.Extra.Kind != JsonKind.Object) blob.Extra = JsonValue.Obj();
            JsonValue o = JsonValue.Obj();
            o.Set("v", JsonValue.Num(1)); o.Set("stars", JsonValue.Num(st.Stars)); o.Set("bakes", JsonValue.Num(st.Bakes));
            if (st.Day.Length > 0) { o.Set("day", JsonValue.Str(st.Day)); o.Set("dayBakes", JsonValue.Num(st.DayBakes)); o.Set("dayCoins", JsonValue.Num(st.DayCoins)); }
            if (st.Timer) o.Set("timer", JsonValue.Num(1));
            if (st.Words.Count > 0) o.Set("words", List(st.Words));
            if (st.Unlocked.Count > 0) o.Set("unlocked", List(st.Unlocked));
            if (st.Window.Count > 0)
            {
                var items = new List<JsonValue>();
                foreach (BakeMade m in st.Window) { JsonValue x = JsonValue.Obj(); x.Set("r", JsonValue.Str(m.Recipe)); x.Set("look", JsonValue.Str(m.Look)); items.Add(x); }
                o.Set("window", JsonValue.Arr(items));
            }
            blob.Extra.Set(SaveKey, o);
        }
        static JsonValue List(List<string> l) { var items = new List<JsonValue>(); foreach (string x in l) items.Add(JsonValue.Str(x)); return JsonValue.Arr(items); }
    }
}
