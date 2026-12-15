using System;
using System.Collections.Generic;
using UnityEngine;
using WorldTour.Game.Ui;

namespace WorldTour.World.Steam15
{
    /// <summary>
    /// Stage 15D box 1: THE TEXT SWITCH. Everything a child would READ that is new in Brasswick (the townspeople's lines, the Outfitters stall with its outfit names, the noticeboard, the sticker names) exists
    /// only while this is on; the words are the adviser's approved ones (CONTENT_15.md part 1, <see cref="Table"/>). Default off. It is on when the build says so (BuildWeb.Steam15TextDefault, or
    /// -steam15text on|off for one build: the Steam15Set carries it) or, for tests, when the page has wt_test and steam15text=on in its URL. With it off the townspeople walk and sit without a line,
    /// the dogs wag and dance without a card, and there is no stall and no board: nothing to read.
    /// </summary>
    public static class Steam15Text
    {
        static int s_State;   // 0 unknown, 1 off, 2 on

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { s_State = 0; }

        public static bool On
        {
            get
            {
                if (s_State == 0) s_State = Compute() ? 2 : 1;
                return s_State == 2;
            }
        }

        /// <summary>Tests (edit mode) set it by hand.</summary>
        public static void Use(bool on) { s_State = on ? 2 : 1; }

        static bool Compute()
        {
            if (Application.isEditor) return false;
            foreach (Steam15Set s in Resources.FindObjectsOfTypeAll<Steam15Set>()) if (s != null && s.text) return true;
            string u = Application.absoluteURL ?? "";
            return u.IndexOf("wt_test", StringComparison.OrdinalIgnoreCase) >= 0 && u.IndexOf("steam15text=on", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        /// <summary>The adviser's approved text (unity_team/CONTENT_15.md part 1, accepted 2026-12-14 with new T01 and S02), by id, exactly as written. T01..T14 townspeople, S01..S04 stall card,
        /// O01..O06 outfit names, SIGN the stall sign, B01..B04 noticeboard, N1..N10 sticker names.</summary>
        public static readonly IReadOnlyDictionary<string, string> Table = new Dictionary<string, string>
        {
            { "T01", "mind the wheels! this cart is full of suitcases." },
            { "T02", "every train in brasswick leaves on time. that is my promise." },
            { "T03", "tickets, please! where would you like to go today?" },
            { "T04", "good day! the square is lovely when the gears are turning." },
            { "T05", "i walk round the clock post every morning. it keeps me happy." },
            { "T06", "my golden dog loves the long walk down east street." },
            { "T07", "a long coat keeps the steam off. try one at the stall!" },
            { "T08", "my corgi has short legs, but he never gets tired." },
            { "T09", "sorry, i am late! the clock shop needs this tiny gear." },
            { "T10", "big gears turn small gears, and small ones spin faster." },
            { "T11", "that airship floats like a cloud. i watch it every day." },
            { "T12", "this puppy naps all day. you can pet him if you like." },
            { "T13", "i like to rest here and watch the gears go round." },
            { "T14", "welcome to brasswick outfitters! try something on." },
            { "S01", "welcome! everything here is made for brass and steam." },
            { "S02", "it's yours! you are wearing it now." },
            { "S03", "you are wearing it." },
            { "S04", "not enough coins yet. come back soon!" },
            { "O01", "brass goggles" },
            { "O02", "waistcoat and skirt set" },
            { "O03", "long coat" },
            { "O04", "lace-up boots" },
            { "O05", "top hat with a ribbon" },
            { "O06", "brass collar tag" },
            { "SIGN", "brasswick outfitters" },
            { "B01", "today in brasswick" },
            { "B02", "fix the machine at the gear works" },
            { "B03", "send the trains on time at the station" },
            { "B04", "fly the airship over the city" },
            { "N1", "brass gear" },
            { "N2", "two cogs" },
            { "N3", "pocket watch" },
            { "N4", "brass key" },
            { "N5", "flying goggles" },
            { "N6", "spyglass" },
            { "N7", "oil can" },
            { "N8", "wrench" },
            { "N9", "little airship" },
            { "N10", "brass compass" },
        };

        /// <summary>The line with this id, ready to show: as written, with the town's name capitalized (a proper noun; the game's sentence case does the rest, and its lowercase style lowers it again). Empty for an unknown id: nothing is ever shown in its place.</summary>
        public static string T(string id)
        {
            string s;
            return id != null && Table.TryGetValue(id, out s) ? s.Replace("brasswick", "Brasswick") : "";
        }

        /// <summary><see cref="T"/> for a sign drawn in the world (not through the dialog's own casing).</summary>
        public static string Sign(string id) { return Ui12.On ? Ui12.Sentence(T(id)) : Lower.Of(T(id)); }
    }
}
