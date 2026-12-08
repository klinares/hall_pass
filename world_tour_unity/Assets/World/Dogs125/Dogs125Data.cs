using System;
using System.Collections.Generic;
using UnityEngine;

namespace WorldTour.World.Dogs125
{
    /// <summary>One dog in <c>StreamingAssets/dogs125.json</c>: who it is, what breed type it is (the stage 16 breed book keys on <see cref="breed"/>), where it lives in town and what its owner says.</summary>
    [Serializable]
    public sealed class Dog125Entry
    {
        /// <summary>Unique, lower case ("biscuit"); the saved "petted" list holds these.</summary>
        public string id = "";
        public string name = "";
        /// <summary>The breed type, plain words ("golden retriever"). Nothing else about the breed lives here (the breed cards come in stage 16).</summary>
        public string breed = "";
        /// <summary>The look in Dogs125Looks: golden, terrier, dachshund, corgi, poodle, husky, dalmatian, mutt, puppy_a, puppy_b.</summary>
        public string look = "";
        /// <summary>Where it is: "walk" (on a lead beside a walker on the main street), "run" (off lead in the park's dog run), "bakery" (asleep outside the bakery), "basket" (in a bike basket), "window" (the pet shop window).</summary>
        public string place = "";
        /// <summary>The owner's line when she pets it: 12 words or fewer, a 5th-grade level.</summary>
        public string line = "";
    }

    /// <summary>The whole file.</summary>
    [Serializable]
    public sealed class Dogs125Data
    {
        public int version = 1;
        /// <summary>Coins for petting every dog (the sticker).</summary>
        public int coins = 5;
        /// <summary>A gift for petting every dog, an avatar or home id given through Stickers125Save.GiveGift (empty = none) and its name for the line.</summary>
        public string gift = "";
        public string giftName = "";
        public List<Dog125Entry> dogs = new List<Dog125Entry>();

        public const string FileName = "dogs125.json";
        public static readonly string[] Wheres = { "walk", "run", "bakery", "basket", "window" };

        /// <summary>Parses the file text. Null, empty or broken text gives an empty set and a problem line, never a throw.</summary>
        public static Dogs125Data Parse(string text, List<string> problems = null)
        {
            Dogs125Data d = null;
            if (!string.IsNullOrEmpty(text))
            {
                try { d = JsonUtility.FromJson<Dogs125Data>(text); }
                catch (Exception e) { if (problems != null) problems.Add("dogs125.json is not valid JSON: " + e.Message); }
            }
            else if (problems != null) problems.Add("dogs125.json is empty or missing");
            if (d == null) d = new Dogs125Data();
            if (d.dogs == null) d.dogs = new List<Dog125Entry>();
            // drop entries that cannot work (no id, a repeated id) so one bad row never breaks the rest
            var seen = new HashSet<string>();
            for (int i = d.dogs.Count - 1; i >= 0; i--)
            {
                Dog125Entry e = d.dogs[i];
                if (e == null || string.IsNullOrEmpty(e.id) || string.IsNullOrEmpty(e.name)) { d.dogs.RemoveAt(i); if (problems != null) problems.Add("a dog with no id or name was dropped"); }
            }
            foreach (Dog125Entry e in d.dogs) if (!seen.Add(e.id) && problems != null) problems.Add("repeated dog id " + e.id);
            return d;
        }

        public Dog125Entry ById(string id) { foreach (Dog125Entry e in dogs) if (e.id == id) return e; return null; }
        public int Index(string id) { for (int i = 0; i < dogs.Count; i++) if (dogs[i].id == id) return i; return -1; }

        /// <summary>The rules a data check enforces: unique ids and names, a known look and place, a breed and a line of 12 words or fewer. Returns the problems (empty = fine).</summary>
        public List<string> Check(ICollection<string> knownLooks)
        {
            var p = new List<string>();
            var ids = new HashSet<string>(); var names = new HashSet<string>();
            foreach (Dog125Entry e in dogs)
            {
                if (!ids.Add(e.id)) p.Add("repeated id " + e.id);
                if (!names.Add(e.name)) p.Add("repeated name " + e.name);
                if (string.IsNullOrWhiteSpace(e.breed)) p.Add(e.id + ": no breed");
                if (string.IsNullOrWhiteSpace(e.line)) p.Add(e.id + ": no line");
                else if (Dogs125Rules.Words(e.line) > Dogs125Rules.MaxLineWords) p.Add(e.id + ": line has more than " + Dogs125Rules.MaxLineWords + " words");
                if (knownLooks != null && !knownLooks.Contains(e.look)) p.Add(e.id + ": unknown look " + e.look);
                if (Array.IndexOf(Wheres, e.place) < 0) p.Add(e.id + ": unknown place " + e.place);
            }
            return p;
        }
    }
}
