using System.Collections.Generic;

namespace WorldTour.World
{
    /// <summary>
    /// Stage 12X.1 (XMASCODE): one seasonal line for every townsperson and shopkeeper, 12 words or fewer, kind, sentence case. Used only while
    /// <see cref="Season12.Active"/>; the normal lines are untouched (and are what shows when the season is off). Plain data, so the edit-mode tests look at every line.
    /// </summary>
    public static class SeasonLines
    {
        /// <summary>The hub's townspeople, by the name they carry (the names of HubRules.Folk).</summary>
        public static readonly Dictionary<string, string> Folk = new Dictionary<string, string>
        {
            { "gardener", "I wrapped the little trees in ribbons for you." },
            { "mail carrier", "So many cards this week! Happy holidays." },
            { "jogger", "Cold air, bright lights. My favorite kind of run." },
            { "baker", "Gingerbread is warm at the coffee shop. Come say hi!" },
            { "painter", "I am painting the snowy pond. It sparkles!" },
            { "neighbor", "Merry Christmas! Bellatrix looks great in the snow." },
            { "crossing guard", "Watch your step on the snow. Happy holidays!" },
            { "bird watcher", "The red birds love the snowy tree. Merry Christmas!" },
            { "music fan", "Sing with the carolers by the gazebo!" },
            { "student", "We made paper snowflakes in class. Want one?" },
            { "grandpa", "Hot cocoa and a bench in the snow. Perfect!" },
            { "bus driver", "The bus has a wreath today. Hop on anytime!" },
            { "skater", "The pond is frozen! Come skate with us." },
        };

        /// <summary>The shopkeepers, by shop id (ShopRules ids: boutique, furniture, music, pets).</summary>
        public static readonly Dictionary<string, string> Shops = new Dictionary<string, string>
        {
            { "boutique", "Merry Christmas! Cozy things are by the mirror." },
            { "furniture", "Happy holidays! Pick something for a cozy home." },
            { "music", "Merry Christmas! Try a guitar and play a carol." },
            { "pets", "Happy holidays! Bellatrix deserves a treat too." },
        };

        /// <summary>The science and social studies fronts on the hub (SubjectFiles ids), kept as an invitation to the round.</summary>
        public static readonly Dictionary<string, string> Subjects = new Dictionary<string, string>
        {
            { "science", "Happy holidays! Want to try five science questions?" },
            { "social_studies", "Happy holidays! Ready for five social studies questions?" },
        };

        /// <summary>The season's line for a townsperson, or null (season off, or a name with no line).</summary>
        public static string ForFolk(string name) { return Lookup(Folk, name); }
        /// <summary>The season's line for a shopkeeper, or null.</summary>
        public static string ForShop(string id) { return Lookup(Shops, id); }
        /// <summary>The season's invitation at a subject front, or null.</summary>
        public static string ForSubject(string subject) { return Lookup(Subjects, subject); }

        static string Lookup(Dictionary<string, string> table, string key)
        {
            string line;
            return Season12.Active && key != null && table.TryGetValue(key, out line) ? line : null;
        }

        /// <summary>Words in a line (split on spaces), for the 12-word rule.</summary>
        public static int Words(string line)
        {
            return string.IsNullOrWhiteSpace(line) ? 0 : line.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries).Length;
        }
    }
}
