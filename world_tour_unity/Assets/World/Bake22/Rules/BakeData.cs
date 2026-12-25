using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using WorldTour.Core.Maths.Gen;

namespace WorldTour.World.Bake22
{
    public sealed class BakeStepData
    {
        public StepKind Kind;
        public string Ingredient = "", Unit = "", Line = "", Hint = "";
        public int AmountNum = 1, AmountDen = 1, ToolNum = 1, ToolDen = 1, Count = 1;
        /// <summary>True: the count grows with the order (4 croissants cut, 8 cut for a double order). A measured amount always grows with the order.</summary>
        public bool Scales;
    }

    public sealed class BakeRecipe
    {
        public string Id = "", French = "", English = "", Say = "", Note = "", Button = "";
        public int Serves = 1;
        /// <summary>True: a second version pastry; not offered while <see cref="BakeRules.LaterRecipes"/> is off.</summary>
        public bool Later;
        public readonly List<int> Sizes = new List<int>();
        public readonly List<BakeStepData> Steps = new List<BakeStepData>();
    }

    public sealed class BakeCustomer { public string Id = "", Line = "", Thanks = ""; }
    public sealed class BakeWord { public string Id = "", French = "", English = "", Say = ""; }

    /// <summary>BAKE22: the one switch for words a child reads. Off (the default): every text of bakery.json shows in [brackets].</summary>
    public static class BakeText
    {
        public static bool Approved;
        public static string Show(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return Approved || s[0] == '[' ? s : "[" + s + "]";
        }
    }

    /// <summary>BAKE22: bakery.json. The parser never throws: what it cannot read goes into <see cref="Problems"/> and is left out.</summary>
    public sealed class BakeData
    {
        public string Name = "";
        public readonly List<BakeRecipe> Recipes = new List<BakeRecipe>();
        public readonly List<BakeCustomer> Customers = new List<BakeCustomer>();
        public readonly List<BakeWord> Words = new List<BakeWord>();
        public readonly Dictionary<string, string> Lines = new Dictionary<string, string>(StringComparer.Ordinal);
        public readonly List<string> Problems = new List<string>();

        public BakeRecipe RecipeById(string id) { foreach (BakeRecipe r in Recipes) if (r.Id == id) return r; return null; }
        public BakeWord WordById(string id) { foreach (BakeWord w in Words) if (w.Id == id) return w; return null; }

        /// <summary>A line by its id, bracketed while unapproved; a missing id shows as [id]. Placeholders such as {n} stay in it.</summary>
        public string Line(string id)
        {
            string s;
            if (string.IsNullOrEmpty(id)) return "";
            return Lines.TryGetValue(id, out s) && s.Length > 0 ? BakeText.Show(s) : "[" + id + "]";
        }

        public string Line(string id, string key, string value) { return Line(id).Replace("{" + key + "}", value); }

        /// <summary>The ids of the words whose French stands in the text as a whole word ("Bonjour! ..." gives bonjour).</summary>
        public List<string> WordsIn(string text)
        {
            var found = new List<string>();
            if (string.IsNullOrEmpty(text)) return found;
            foreach (BakeWord w in Words)
                if (w.French.Length > 0 && Regex.IsMatch(text, @"(?<!\w)" + Regex.Escape(w.French) + @"(?!\w)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)) found.Add(w.Id);
            return found;
        }

        public static BakeData Parse(string json)
        {
            var d = new BakeData();
            JsonValue root = null;
            try { if (!string.IsNullOrEmpty(json)) root = WorldTour.Core.Data.StrictJson.Parse(json.TrimStart('\uFEFF')); }
            catch (Exception e) { d.Problems.Add("json: " + e.Message); }
            if (root == null || root.Kind != JsonKind.Object) { if (d.Problems.Count == 0) d.Problems.Add("no data"); return d; }
            d.Name = Str(root["name"]);
            foreach (JsonValue r in Items(root["recipes"]))
            {
                var rec = new BakeRecipe { Id = Str(r["id"]), French = Str(r["french"]), English = Str(r["english"]), Say = Str(r["say"]), Serves = Math.Max(1, Int(r["serves"], 1)), Note = Str(r["note"]) };
                rec.Button = Str(r["button"]);
                rec.Later = r["later"] != null && r["later"].Kind == JsonKind.Bool && r["later"].BoolValue;
                foreach (JsonValue s in Items(r["sizes"])) { int n = Int(s, 0); if (n > 0) rec.Sizes.Add(n); }
                if (rec.Sizes.Count == 0) rec.Sizes.Add(rec.Serves);
                foreach (JsonValue s in Items(r["steps"]))
                {
                    var st = new BakeStepData { Ingredient = Str(s["ingredient"]), Unit = Str(s["unit"]), Line = Str(s["line"]), Hint = Str(s["hint"]), Count = Math.Max(0, Int(s["count"], 1)) };
                    string kind = Str(s["kind"]);
                    if (kind.Length == 0 || !Enum.TryParse(kind, true, out st.Kind) || !Enum.IsDefined(typeof(StepKind), st.Kind)) { d.Problems.Add(rec.Id + ": unknown step kind " + kind); continue; }
                    st.Scales = s["scales"] != null && s["scales"].Kind == JsonKind.Bool && s["scales"].BoolValue;
                    if (!Pair(s["amount"], out st.AmountNum, out st.AmountDen)) d.Problems.Add(rec.Id + ": bad amount");
                    if (!Pair(s["tool"], out st.ToolNum, out st.ToolDen)) d.Problems.Add(rec.Id + ": bad tool");
                    rec.Steps.Add(st);
                }
                if (rec.Id.Length == 0 || rec.Steps.Count == 0) d.Problems.Add("a recipe with no id or no steps: " + rec.Id);
                else d.Recipes.Add(rec);
            }
            foreach (JsonValue c in Items(root["customers"])) d.Customers.Add(new BakeCustomer { Id = Str(c["id"]), Line = Str(c["line"]), Thanks = Str(c["thanks"]) });
            foreach (JsonValue w in Items(root["words"])) d.Words.Add(new BakeWord { Id = Str(w["id"]), French = Str(w["french"]), English = Str(w["english"]), Say = Str(w["say"]) });
            JsonValue l = root["lines"];
            if (l != null && l.Kind == JsonKind.Object) foreach (string k in l.Keys) d.Lines[k] = Str(l[k]);
            if (d.Recipes.Count == 0) d.Problems.Add("no recipes");
            return d;
        }

        static IEnumerable<JsonValue> Items(JsonValue v)
        {
            if (v == null || v.Kind != JsonKind.Array) yield break;
            foreach (JsonValue x in v.Items) if (x != null) yield return x;
        }
        static string Str(JsonValue j) { return j != null && j.Kind == JsonKind.String ? j.String : ""; }
        static int Int(JsonValue j, int or) { return j != null && j.Kind == JsonKind.Number ? (int)Math.Max(-1000000, Math.Min(1000000, j.Number)) : or; }
        static bool Pair(JsonValue j, out int num, out int den)
        {
            num = 1; den = 1;
            if (j == null) return true;
            if (j.Kind != JsonKind.Array || j.Count != 2) return false;
            int n = Int(j[0], 0), m = Int(j[1], 0);
            if (n <= 0 || m <= 0) return false;
            num = n; den = m; return true;
        }
    }
}
