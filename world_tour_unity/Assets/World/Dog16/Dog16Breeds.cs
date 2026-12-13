using System;
using System.Collections.Generic;
using WorldTour.Core.Data;
using WorldTour.Core.Maths.Gen;

namespace WorldTour.World.Dog16
{
    /// <summary>DOG16B: one card of the breed book. Everything a child reads (<see cref="Breed"/>, <see cref="GroupText"/>, <see cref="BredFor"/>, <see cref="Origin"/>, <see cref="Fact"/>, <see cref="SourceNote"/>) is whatever the file says: in the scratch file it is a placeholder.
    /// <see cref="Group"/> is a structural key (one of <see cref="Dog16Breeds.Groups"/> or "none"), never shown.</summary>
    public sealed class BreedCard
    {
        public string Id = "", Name = "", Group = "", Breed = "", GroupText = "", BredFor = "", Origin = "", Fact = "", SourceNote = "";
    }

    /// <summary>DOG16B: the breed book's data, read loudly (every problem is a line, a bad card is skipped). Bellatrix's card is always first and is always in the book; the town dogs follow in the file's order.</summary>
    public sealed class Dog16Breeds
    {
        public const string BellatrixId = "bellatrix";
        public static readonly string[] Groups = { "sporting", "hound", "working", "terrier", "toy", "non_sporting", "herding", "none" };
        public readonly List<BreedCard> Cards = new List<BreedCard>();
        public readonly List<string> Problems = new List<string>();

        static string S(JsonValue j) { return j != null && j.Kind == JsonKind.String ? j.String : ""; }

        public static Dog16Breeds Parse(string text)
        {
            var d = new Dog16Breeds();
            JsonValue root; StrictJsonException err;
            if (!StrictJson.TryParse(text ?? "", out root, out err) || root == null || root.Kind != JsonKind.Object) { d.Problems.Add("breeds: unreadable " + (err != null ? err.Message : "")); return d; }
            JsonValue cs = root["cards"];
            if (cs == null || cs.Kind != JsonKind.Array) { d.Problems.Add("breeds: no cards"); return d; }
            var ids = new HashSet<string>();
            foreach (JsonValue j in cs.Items)
            {
                if (j == null || j.Kind != JsonKind.Object) { d.Problems.Add("card skipped: not an object"); continue; }
                var c = new BreedCard { Id = S(j["id"]), Name = S(j["name"]), Group = S(j["group"]), Breed = S(j["breed"]), GroupText = S(j["group_text"]), BredFor = S(j["bred_for"]), Origin = S(j["origin"]), Fact = S(j["fact"]), SourceNote = S(j["source_note"]) };
                string why = "";
                if (c.Id.Length == 0) why = "no id"; else if (!ids.Add(c.Id)) why = "id used twice"; else if (c.Name.Length == 0) why = "no name";
                else if (Array.IndexOf(Groups, c.Group) < 0) why = "unknown group";
                else if (c.Breed.Length == 0 || c.GroupText.Length == 0 || c.BredFor.Length == 0 || c.Origin.Length == 0 || c.Fact.Length == 0 || c.SourceNote.Length == 0) why = "a card needs breed, group, bred for, origin, fact and source";
                if (why.Length > 0) { d.Problems.Add("card skipped: " + c.Id + " (" + why + ")"); continue; }
                d.Cards.Add(c);
            }
            if (d.Find(BellatrixId) == null) d.Problems.Add("breeds: Bellatrix has no card");
            else if (d.Cards[0].Id != BellatrixId) { BreedCard b = d.Find(BellatrixId); d.Cards.Remove(b); d.Cards.Insert(0, b); }
            return d;
        }

        public BreedCard Find(string id) { foreach (BreedCard c in Cards) if (c.Id == id) return c; return null; }

        /// <summary>Whether the book shows this card as met: Bellatrix always, the others once they are in the met list.</summary>
        public static bool IsMet(string id, ICollection<string> met) { return id == BellatrixId || (met != null && met.Contains(id)); }

        public int MetCount(ICollection<string> met) { int n = 0; foreach (BreedCard c in Cards) if (IsMet(c.Id, met)) n++; return n; }

        /// <summary>A dog she met: adds its id to the met list once (never more than <see cref="MetCap"/>; Bellatrix is always in the book, so she is never listed). True when it is new. The hub host calls this without the card file (it lives in the
        /// scene bundle); the book only shows ids it has a card for.</summary>
        public const int MetCap = 64;
        public static bool Meet(Dog16State st, string dogId)
        {
            if (st == null || string.IsNullOrEmpty(dogId) || dogId == BellatrixId || st.Met.Contains(dogId) || st.Met.Count >= MetCap) return false;
            st.Met.Add(dogId); return true;
        }
    }
}
