using System;
using WorldTour.Core.Subjects;

namespace WorldTour.Game.Modes
{
    /// <summary>Phase 11B: the words of a science or social studies song (lower case, grade 5, riff's lines 12 words or fewer).</summary>
    public static class SubjectLines
    {
        public const string True = "true", False = "false";
        public const string Because = "because...";
        public const string PickReason = "now pick the reason.";
        public const string ReasonRightValueWrong = "that reason is right, but look at true or false again.";
        public const string TypeHere = "type it here";
        public const string Check = "check";
        public const string Undo = "undo";
        public const string TryAgain = "try again.";
        public const string Yes = "yes! ";
        public const string TheAnswer = "the answer: ";
        public const string NextTime = "now you know it for next time.";

        public static string HintLead(int n) { return n == 1 ? "hint: " : "hint 2: "; }

        public static string MatchCount(int right, int of) { return right + " of " + of + " match."; }

        /// <summary>riff, when the song opens.</summary>
        public static string Intro(SubjectKind k)
        {
            switch (k)
            {
                case SubjectKind.TrueFalseReason: return "true or false? then pick why.";
                case SubjectKind.Order: return "tap them in order, first to last.";
                case SubjectKind.Match: return "match each one to its partner.";
                case SubjectKind.FillIn: return "type the missing word.";
                default: return "pick the best answer.";
            }
        }

        public static string Oops(int tries) { return tries <= 1 ? "not quite. read the card." : "one more look."; }

        static readonly string[] Cheers = { "you got it!", "nice thinking!", "that's right!", "smart!" };
        public static string Cheer(Func<double> random)
        {
            int i = (int)Math.Floor((random != null ? random() : 0) * Cheers.Length);
            return Cheers[Math.Max(0, Math.Min(Cheers.Length - 1, i))];
        }
    }
}
