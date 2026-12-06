namespace WorldTour.Game.Show
{
    /// <summary>
    /// Stage 13 (BATTLE13): the words of a gremlin battle's panel. While <see cref="Active"/> the question card's label chip names the gremlin (instead of the show's own words,
    /// "the trailer", "order up", "Load out") and the answer button reads <see cref="Action"/> ("Strum!"). Nothing else about the show changes. Set by the battle when it
    /// opens the panel and cleared when it ends; with no battle (and with the stage 13 switch off) it is never set, so every show reads exactly as before.
    /// </summary>
    public static class BattleSkin
    {
        public static string Label;
        public static string Action;

        /// <summary>GREMFIX: set by the Christmas hunt battle, whose panel keeps the show's own words but still has no timer.</summary>
        public static bool Untimed;

        public static bool Active { get { return Label != null; } }

        /// <summary>GREMFIX: true in any jam battle (stage 13 or the Christmas hunt): the quick-fire bar and its speed bonus are off. Soundcheck and every show read as before.</summary>
        public static bool NoTimer { get { return Label != null || Untimed; } }

        public static void Set(string label, string action) { Label = label; Action = action; }
        public static void Clear() { Label = null; Action = null; Untimed = false; }

        /// <summary>The label chip's text: the gremlin's name in a battle.</summary>
        public static string LabelOr(string label) { return Label != null ? Label : label; }

        /// <summary>The answer button's text (the keypad's go key, "Load it", "Play it", "Check", "Set"): "Strum!" in a battle.</summary>
        public static string ActionOr(string text) { return Action != null ? Action : text; }
    }
}
