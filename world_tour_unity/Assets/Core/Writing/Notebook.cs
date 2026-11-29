using System;
using System.Collections.Generic;
using System.Globalization;
using WorldTour.Core.Maths.Gen;
using WorldTour.Core.Progress;

namespace WorldTour.Core.Writing
{
    /// <summary>One piece in her songwriter's notebook (phase 11C): what she planned and wrote for one prompt, her self-check, and the parent's star.</summary>
    public sealed class NotebookPiece
    {
        /// <summary>Her page number, 1 up, never reused.</summary>
        public int Id;
        /// <summary>The prompt id (wr.opinion.001).</summary>
        public string Task = "";
        /// <summary>The prompt's title and kind when she started, so the page still reads well if the prompt is later changed or removed.</summary>
        public string Title = "", Kind = "";
        /// <summary>Her optional short notes beside the three planning questions.</summary>
        public string[] Plan = { "", "", "" };
        /// <summary>What she wrote, exactly as typed (capitals kept).</summary>
        public string Text = "";
        /// <summary>The day she started it ("yyyy-mm-dd").</summary>
        public string Day = "";
        /// <summary>Milliseconds since 1970 at the last change.</summary>
        public long Updated;
        public bool Done;
        /// <summary>The self-check boxes she ticked, bit n for item n.</summary>
        public int Checks;
        /// <summary>The word count when she finished.</summary>
        public int Words;
        /// <summary>Coins this piece earned (0 when it earned none).</summary>
        public int Coins;
        /// <summary>The parent star: a grown-up read it.</summary>
        public bool Read;
        /// <summary>The parent's short note ("" for none) and the day of the star.</summary>
        public string Note = "", ReadDay = "";
    }

    /// <summary>
    /// Phase 11C: her songwriter's notebook. Kept in the save as the top-level key "notebook" (through <see cref="SaveBlob.Extra"/>, which keeps keys
    /// this save version doesn't name and writes them back), so the save classes are unchanged. An old save has no key: an empty notebook.
    /// </summary>
    public sealed class NotebookData
    {
        /// <summary>The next page number.</summary>
        public int Next = 1;
        /// <summary>Prompt id to the last day it paid coins ("yyyy-mm-dd"). Kept when a page is torn out, so a prompt never pays twice in a day.</summary>
        public Dictionary<string, string> Paid = new Dictionary<string, string>(StringComparer.Ordinal);
        public List<NotebookPiece> Pieces = new List<NotebookPiece>();
        /// <summary>Keys inside "notebook" this version doesn't know, kept (null = none).</summary>
        public JsonValue Extra;

        public bool IsEmpty { get { return Pieces.Count == 0 && Paid.Count == 0 && Extra == null; } }

        public NotebookPiece ById(int id)
        {
            foreach (NotebookPiece p in Pieces) if (p.Id == id) return p;
            return null;
        }
    }

    /// <summary>
    /// The "notebook" key. <c>{"n":4,"paid":{"wr.short.001":"2026-11-28"},"p":[{"id":1,"task":"wr.short.001","title":"...","kind":"short","plan":["a","",""],
    /// "text":"...","day":"2026-11-28","up":1764370000000,"done":1,"chk":15,"w":44,"coins":10,"star":{"note":"lovely!","day":"2026-11-29"}}]}</c>.
    /// Empty fields are left out. Reading is forgiving: a damaged piece is dropped, over-long text is cut to the caps (<see cref="WritingRules"/>).
    /// </summary>
    public static class NotebookJson
    {
        public const string Key = "notebook";
        static readonly string[] Keys = { "n", "paid", "p" };

        /// <summary>Her notebook in this save (a fresh empty one when the save has none or it can't be read).</summary>
        public static NotebookData FromSave(SaveBlob s)
        {
            return Read(s != null && s.Extra != null ? s.Extra[Key] : null);
        }

        /// <summary>Puts the notebook into the save (removes the key when it is empty, so an old save's text does not change). Call SaveStore.Save after.</summary>
        public static void ToSave(SaveBlob s, NotebookData d)
        {
            if (s == null) return;
            JsonValue v = Write(d);
            if (v != null)
            {
                if (s.Extra == null) s.Extra = JsonValue.Obj();
                s.Extra.Set(Key, v);
                return;
            }
            if (s.Extra == null || !s.Extra.Has(Key)) return;
            JsonValue rest = null;
            foreach (string k in s.Extra.Keys)
            {
                if (k == Key) continue;
                if (rest == null) rest = JsonValue.Obj();
                rest.Set(k, s.Extra[k]);
            }
            s.Extra = rest;
        }

        public static NotebookData Read(JsonValue v)
        {
            var d = new NotebookData();
            if (v == null || v.Kind != JsonKind.Object) return d;
            JsonValue paid = v["paid"];
            if (paid != null && paid.Kind == JsonKind.Object)
                foreach (string k in paid.Keys) { string day = Str(paid[k]); if (day != null && k.Length <= 40) d.Paid[k] = day; }
            JsonValue list = v["p"];
            int top = 0;
            if (list != null && list.Kind == JsonKind.Array)
                foreach (JsonValue it in list.Items)
                {
                    NotebookPiece p = ReadPiece(it);
                    if (p == null || d.ById(p.Id) != null || d.Pieces.Count >= WritingRules.MaxPieces) continue;
                    d.Pieces.Add(p);
                    if (p.Id > top) top = p.Id;
                }
            d.Next = Math.Max(top + 1, Int(v["n"], 1));
            d.Extra = Unknown(v, Keys);
            return d;
        }

        static NotebookPiece ReadPiece(JsonValue it)
        {
            if (it == null || it.Kind != JsonKind.Object) return null;
            int id = Int(it["id"], 0);
            string task = Str(it["task"]);
            if (id <= 0 || task == null) return null;
            var p = new NotebookPiece
            {
                Id = id,
                Task = Clip(task, 40),
                Title = Clip(Str(it["title"]) ?? "", 60),
                Kind = Clip(Str(it["kind"]) ?? "", 20),
                Text = Clip(Str(it["text"]) ?? "", WritingRules.MaxPieceChars),
                Day = Clip(Str(it["day"]) ?? "", 10),
                Updated = Long(it["up"]),
                Done = Int(it["done"], 0) != 0,
                Checks = Math.Max(0, Int(it["chk"], 0)) & 31,
                Words = Math.Max(0, Int(it["w"], 0)),
                Coins = Math.Max(0, Int(it["coins"], 0)),
            };
            JsonValue plan = it["plan"];
            if (plan != null && plan.Kind == JsonKind.Array)
                for (int i = 0; i < 3 && i < plan.Count; i++) p.Plan[i] = Clip(Str(plan[i]) ?? "", WritingRules.MaxPlanChars);
            JsonValue star = it["star"];
            if (star != null && star.Kind == JsonKind.Object)
            {
                p.Read = true;
                p.Note = Clip(Str(star["note"]) ?? "", WritingRules.MaxNoteChars);
                p.ReadDay = Clip(Str(star["day"]) ?? "", 10);
            }
            return p;
        }

        /// <summary>The stored object, or null when there is nothing to store.</summary>
        public static JsonValue Write(NotebookData d)
        {
            if (d == null || d.IsEmpty) return null;
            var o = JsonValue.Obj();
            o.Set("n", d.Next);
            if (d.Paid.Count > 0)
            {
                var paid = JsonValue.Obj();
                foreach (KeyValuePair<string, string> kv in d.Paid) paid.Set(kv.Key, kv.Value);
                o.Set("paid", paid);
            }
            if (d.Pieces.Count > 0)
            {
                var list = new List<JsonValue>();
                foreach (NotebookPiece p in d.Pieces) list.Add(WritePiece(p));
                o.Set("p", JsonValue.Arr(list));
            }
            if (d.Extra != null) foreach (string k in d.Extra.Keys) if (!o.Has(k)) o.Set(k, d.Extra[k]);
            return o;
        }

        static JsonValue WritePiece(NotebookPiece p)
        {
            var o = JsonValue.Obj().Set("id", p.Id).Set("task", p.Task);
            if (p.Title.Length > 0) o.Set("title", p.Title);
            if (p.Kind.Length > 0) o.Set("kind", p.Kind);
            bool plan = false;
            foreach (string s in p.Plan) if (!string.IsNullOrEmpty(s)) plan = true;
            if (plan) o.Set("plan", JsonValue.Arr(JsonValue.Str(p.Plan[0] ?? ""), JsonValue.Str(p.Plan[1] ?? ""), JsonValue.Str(p.Plan[2] ?? "")));
            if (p.Text.Length > 0) o.Set("text", p.Text);
            if (p.Day.Length > 0) o.Set("day", p.Day);
            if (p.Updated > 0) o.Set("up", p.Updated);
            if (p.Done) o.Set("done", 1);
            if (p.Checks != 0) o.Set("chk", p.Checks);
            if (p.Words > 0) o.Set("w", p.Words);
            if (p.Coins > 0) o.Set("coins", p.Coins);
            if (p.Read)
            {
                var star = JsonValue.Obj();
                if (p.Note.Length > 0) star.Set("note", p.Note);
                if (p.ReadDay.Length > 0) star.Set("day", p.ReadDay);
                o.Set("star", star);
            }
            return o;
        }

        /// <summary>How many characters the notebook takes in the stored save (canonical JSON, escapes counted).</summary>
        public static int StoredChars(NotebookData d)
        {
            JsonValue v = Write(d);
            return v == null ? 0 : v.ToCanonicalJson().Length;
        }

        /// <summary>The characters one piece takes in the stored save.</summary>
        public static int StoredChars(NotebookPiece p) { return p == null ? 0 : WritePiece(p).ToCanonicalJson().Length + 1; }

        // ---------- helpers ----------

        static string Str(JsonValue v) { return v != null && v.Kind == JsonKind.String ? v.String : null; }

        static int Int(JsonValue v, int fallback)
        {
            if (v == null || v.Kind != JsonKind.Number) return fallback;
            double n = v.Number;
            if (double.IsNaN(n) || n < int.MinValue || n > int.MaxValue) return fallback;
            return (int)Math.Floor(n);
        }

        static long Long(JsonValue v)
        {
            if (v == null || v.Kind != JsonKind.Number) return 0;
            double n = v.Number;
            if (double.IsNaN(n) || n < 0 || n > 9e15) return 0;
            return (long)n;
        }

        static string Clip(string s, int max) { return s.Length > max ? s.Substring(0, max) : s; }

        static JsonValue Unknown(JsonValue src, string[] known)
        {
            JsonValue o = null;
            foreach (string k in src.Keys)
            {
                if (Array.IndexOf(known, k) >= 0) continue;
                if (o == null) o = JsonValue.Obj();
                o.Set(k, src[k]);
            }
            return o;
        }
    }
}
