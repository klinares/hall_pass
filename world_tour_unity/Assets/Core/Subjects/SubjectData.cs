using System.Collections.Generic;

namespace WorldTour.Core.Subjects
{
    /// <summary>The five kinds of science and social studies question (Tools/SUBJECTS_FORMAT.md).</summary>
    public enum SubjectKind { Choice, Order, Match, TrueFalseReason, FillIn }

    /// <summary>A wrong choice (or a wrong reason) and the one line she sees when she picks it ("why that is not it").</summary>
    public sealed class SubjectWrong
    {
        public string Text;
        public string Why;
    }

    /// <summary>One pair of a match item.</summary>
    public sealed class SubjectPair
    {
        public string Left;
        public string Right;
    }

    /// <summary>
    /// Phase 11B: one question from science.json or social_studies.json, already checked by <see cref="SubjectFiles"/>. Which answer fields are
    /// filled depends on <see cref="Kind"/>: choice = <see cref="Answer"/> and <see cref="Wrong"/>; true_false_reason = <see cref="Value"/>,
    /// <see cref="Reason"/> and <see cref="Wrong"/> (wrong reasons); order = <see cref="Steps"/> in the right order; match = <see cref="Pairs"/>;
    /// fill_in = <see cref="Accepted"/> (lowercase).
    /// </summary>
    public sealed class SubjectQuestion
    {
        public string Id;
        /// <summary>"science" or "social_studies".</summary>
        public string Subject;
        public string Unit;
        public int Level;
        public SubjectKind Kind;
        public string Prompt;
        /// <summary>choice: the right choice.</summary>
        public string Answer;
        /// <summary>true_false_reason: true or false.</summary>
        public bool Value;
        /// <summary>true_false_reason: the right reason.</summary>
        public string Reason;
        /// <summary>order: the steps in the right order.</summary>
        public List<string> Steps = new List<string>();
        /// <summary>match: the pairs.</summary>
        public List<SubjectPair> Pairs = new List<SubjectPair>();
        /// <summary>fill_in: the accepted answers, lowercase.</summary>
        public List<string> Accepted = new List<string>();
        /// <summary>choice and true_false_reason: exactly three.</summary>
        public List<SubjectWrong> Wrong = new List<SubjectWrong>();
        /// <summary>order and match (and optionally fill_in): the usual mistake, one line. Null when absent.</summary>
        public string Mistake;
        /// <summary>Exactly two hint steps, the gentler one first.</summary>
        public string[] Hints = new string[0];
        /// <summary>One sentence, shown after she answers.</summary>
        public string Explanation;
        public string SourceNote;
        /// <summary>12X.3: "christmas" for a seasonal item (dealt only while the season is on, one in five), else null.</summary>
        public string Season;

        public bool IsSeasonal { get { return Season != null; } }

        public override string ToString() { return Id; }
    }

    public sealed class SubjectUnit
    {
        public string Id;
        public string Name;
    }

    /// <summary>One subject file as the game uses it: the units and the questions that passed the checks, in file order.</summary>
    public sealed class SubjectBank
    {
        public string Subject;
        public List<SubjectUnit> Units = new List<SubjectUnit>();
        public List<SubjectQuestion> Items = new List<SubjectQuestion>();

        public SubjectUnit Unit(string id)
        {
            foreach (SubjectUnit u in Units) if (u.Id == id) return u;
            return null;
        }
    }

    /// <summary>A subject's level cap and start (subjects_config.json LEVELS.&lt;subject&gt;).</summary>
    public sealed class SubjectLevels
    {
        public int MaxLevel = SubjectsConfig.HighestLevel;
        public int StartLevel = SubjectsConfig.LowestLevel;
    }

    /// <summary>
    /// subjects_config.json. Every key is optional; a file with an error is not used at all and the game plays with <see cref="Defaults"/>
    /// (all units on, the mix 45 math, 35 words, 10 science, 10 social studies, up after 4, down after 2, levels 0 to 3 starting at 0).
    /// </summary>
    public sealed class SubjectsConfig
    {
        public const int LowestLevel = 0, HighestLevel = 3;
        public const int DefaultUpAfter = 4, DefaultDownAfter = 2;
        public static readonly string[] MixKeys = { "math", "words", "science", "social_studies" };

        /// <summary>subject to (unit to on). A unit left out is on.</summary>
        public Dictionary<string, Dictionary<string, bool>> EnabledUnits = new Dictionary<string, Dictionary<string, bool>>();
        /// <summary>SHOW_MIX weights, 0 to 100, one per key of <see cref="MixKeys"/>.</summary>
        public Dictionary<string, int> ShowMix = DefaultMix();
        public int LevelUpAfter = DefaultUpAfter;
        public int LevelDownAfter = DefaultDownAfter;
        public Dictionary<string, SubjectLevels> Levels = new Dictionary<string, SubjectLevels>();
        /// <summary>11D, WRITING_HTML_BOX: the notebook's writing box is a browser text box laid over the game, so the browser's spell check works (default off).</summary>
        public bool WritingHtmlBox;

        public static Dictionary<string, int> DefaultMix()
        {
            return new Dictionary<string, int> { { "math", 45 }, { "words", 35 }, { "science", 10 }, { "social_studies", 10 } };
        }

        public static SubjectsConfig Defaults() { return new SubjectsConfig(); }

        /// <summary>Is this unit of this subject switched on? (a unit the config does not name is on)</summary>
        public bool UnitOn(string subject, string unit)
        {
            Dictionary<string, bool> m;
            bool on;
            if (subject == null || unit == null || !EnabledUnits.TryGetValue(subject, out m) || m == null || !m.TryGetValue(unit, out on)) return true;
            return on;
        }

        public int Mix(string key)
        {
            int w;
            return key != null && ShowMix.TryGetValue(key, out w) ? w : 0;
        }

        public SubjectLevels LevelsFor(string subject)
        {
            SubjectLevels l;
            return subject != null && Levels.TryGetValue(subject, out l) && l != null ? l : new SubjectLevels();
        }
    }
}
