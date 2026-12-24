using System.Collections.Generic;

namespace WorldTour.Core.Subjects
{
    /// <summary>
    /// FIX3: more fair ways to type a fill-in answer (number words, units, plurals, the whole name, another right word),
    /// on top of the list in the question file. An entry counts only while the question's id AND first answer are the
    /// ones it was written for, so an edited question never accepts a stale form. Lowercase; spaces, hyphens and a final
    /// period are already ignored. Spelling songs do not come through here: they stay exact.
    /// </summary>
    public static class TypedForms
    {
        /// <summary>Off: only the question file's own answers.</summary>
        public static bool On = true;

        public sealed class Entry
        {
            public string First;
            /// <summary>Right as written: no "spelled:" line after them.</summary>
            public string[] Right;
            /// <summary>Accepted slips: the usual "spelled: ..." line shows the right spelling.</summary>
            public string[] Slips;
        }

        private static Entry E(string first, string[] right, string[] slips = null) =>
            new Entry { First = first, Right = right, Slips = slips ?? new string[0] };
        private static string[] A(params string[] a) => a;

        public static readonly IReadOnlyDictionary<string, Entry> ById = new Dictionary<string, Entry>
        {
            // science
            { "sci.matter.001", E("gas", A("gasses")) },
            { "sci.matter.004", E("freezing", A("solidification", "solidifying", "solidify", "solidifies")) },
            { "sci.ecosystems.005", E("producer", A("autotroph", "autotrophs", "an autotroph", "a green plant", "green plants")) },
            { "sci.ecosystems.009", E("herbivores", A("a herbivore", "an herbivore", "plant eaters", "plant eater"), A("herbivor", "herbivours")) },
            { "sci.earth_systems.003", E("atmosphere", A("earth's atmosphere", "the earth's atmosphere", "earths atmosphere")) },
            { "sci.earth_systems.004", E("salt", A("salty water", "sea water", "ocean water")) },
            { "sci.space.002", E("24", A("24 hours", "twenty-four hours", "24 hrs")) },
            { "sci.space.009", E("days", A("365 days", "earth days")) },
            { "sci.gravity.002", E("gravity", A("gravitational pull", "the gravity", "earth's gravity")) },
            { "sci.xmas.001", E("solstice", A("winter solstice"), A("solstace", "solstise")) },
            { "sci.xmas.006", E("hibernation", A("hibernate", "hibernates"), A("hybernation", "hybernating")) },
            // social studies
            { "ss.constitution.004", E("rights", A("bill of rights", "the bill of rights"), A("right")) },
            { "ss.constitution.012", E("people", A("we the people")) },
            { "ss.growing_nation.002", E("clark", A("william clark")) },
            { "ss.growing_nation.008", E("tears", A("trail of tears"), A("tear")) },
            { "ss.growing_nation.021", E("13th", A("thirteen", "13th amendment", "thirteenth amendment", "the 13th", "xiii")) },
            { "ss.geography.002", E("west", A("the west")) },
            { "ss.geography.008", E("annapolis", A("annapolis md", "annapolis, md", "annapolis maryland", "city of annapolis")) },
            { "ss.economics.002", E("needs", A("necessities", "necessity", "a need", "basic needs"), A("neccessities")) },
            { "ss.economics.011", E("tax", A("a tax")) },
            { "ss.xmas.008", E("seven", A("7 days", "seven days")) },
            { "ss.xmas.010", E("moon", A("the moon")) },
            // dog club
            { "dog.groups.002", E("earth", A("land", "soil")) },
            { "dog.groups.021", E("seven", A("7 groups", "seven groups")) },
            { "dog.anatomy.001", E("42", A("42 teeth", "forty-two teeth")) },
            { "dog.anatomy.005", E("undershot", A("underbite", "an underbite")) },
            { "dog.health.001", E("lyme", A("lyme's")) },
            { "dog.health.026", E("mosquitoes", A("a mosquito")) },
            { "dog.health.043", E("95", A("95 percent", "ninety-five percent", "95 per cent")) },
            { "dog.sports.011", E("6", A("6 ft", "six ft")) },
            { "dog.sports.019", E("8", A("8 ft", "eight ft")) },
        };

        /// <summary>The entry written for this question, or null.</summary>
        public static Entry For(SubjectQuestion q)
        {
            if (!On || q == null || q.Id == null || q.Accepted.Count == 0) return null;
            Entry e;
            return ById.TryGetValue(q.Id, out e) && e.First == q.Accepted[0] ? e : null;
        }

        /// <summary><paramref name="normalized"/> (SubjectRules.Normalize) is one of the added forms.</summary>
        public static bool Accepts(SubjectQuestion q, string normalized) => IsRight(q, normalized) || In(For(q)?.Slips, normalized);

        /// <summary>One of the added forms that is right as written.</summary>
        public static bool IsRight(SubjectQuestion q, string normalized) => In(For(q)?.Right, normalized);

        private static bool In(string[] list, string normalized)
        {
            if (list == null) return false;
            foreach (string a in list) if (SubjectRules.Normalize(a) == normalized) return true;
            return false;
        }
    }
}
