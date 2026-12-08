using System;
using System.Collections.Generic;

namespace WorldTour.World.Dogs125
{
    /// <summary>What a press of E (or a click) on a dog did.</summary>
    public enum PetOutcome
    {
        /// <summary>The first time she ever pets this dog: it counts toward the sticker.</summary>
        First,
        /// <summary>Petted before, but not yet on this visit: the happy dance and the owner's line again, nothing new counted.</summary>
        Again,
        /// <summary>Already petted on this visit: a quick wag only (no line, nothing counted).</summary>
        Already,
        /// <summary>No such dog.</summary>
        Unknown
    }

    /// <summary>What the dogs remember: who she has petted (saved) and who she has petted on this visit (not saved), and whether the all-dogs sticker was given (saved).</summary>
    public sealed class Dogs125State
    {
        public readonly HashSet<string> Petted = new HashSet<string>();
        public readonly HashSet<string> ThisVisit = new HashSet<string>();
        public bool StickerGiven;

        public bool IsEmpty { get { return Petted.Count == 0 && !StickerGiven; } }
        /// <summary>A new visit (she arrives in town again): each dog may be petted for its line once more.</summary>
        public void NewVisit() { ThisVisit.Clear(); }
        public void Reset() { Petted.Clear(); ThisVisit.Clear(); StickerGiven = false; }
    }

    /// <summary>The plain-C# rules of the dogs: petting once per visit, the all-dogs sticker once. No Unity types, tested in edit mode.</summary>
    public static class Dogs125Rules
    {
        public const int MaxLineWords = 12;

        public static int Words(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return 0;
            return s.Split(new[] { ' ', '\t', '\n' }, StringSplitOptions.RemoveEmptyEntries).Length;
        }

        /// <summary>Pets <paramref name="id"/> (one of <paramref name="allIds"/>). First time ever: counted. Again on a later visit: the line again. Twice in one visit: a wag only.</summary>
        public static PetOutcome Pet(Dogs125State st, string id, IList<string> allIds)
        {
            if (st == null || id == null || allIds == null || !allIds.Contains(id)) return PetOutcome.Unknown;
            if (st.ThisVisit.Contains(id)) return PetOutcome.Already;
            st.ThisVisit.Add(id);
            return st.Petted.Add(id) ? PetOutcome.First : PetOutcome.Again;
        }

        public static int Count(Dogs125State st, IList<string> allIds)
        {
            int n = 0;
            if (st != null && allIds != null) foreach (string id in allIds) if (st.Petted.Contains(id)) n++;
            return n;
        }

        /// <summary>True when every dog in town has been petted at least once (and there is at least one).</summary>
        public static bool AllPetted(Dogs125State st, IList<string> allIds) { return allIds != null && allIds.Count > 0 && Count(st, allIds) == allIds.Count; }

        /// <summary>The all-dogs sticker is due: every dog petted and it was not given before. It is given once, ever.</summary>
        public static bool StickerDue(Dogs125State st, IList<string> allIds) { return st != null && !st.StickerGiven && AllPetted(st, allIds); }

        /// <summary>Marks the sticker given; false when it was already (so a caller never pays twice).</summary>
        public static bool TakeSticker(Dogs125State st, IList<string> allIds)
        {
            if (!StickerDue(st, allIds)) return false;
            st.StickerGiven = true;
            return true;
        }

        public const string StickerKey = "dogs125-all";
    }
}
