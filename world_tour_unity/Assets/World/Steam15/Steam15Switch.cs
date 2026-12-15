using UnityEngine;

namespace WorldTour.World.Steam15
{
    /// <summary>
    /// Stage 15B: THE SWITCH read at run time. A world build carries <see cref="Steam15Set"/> in its preloaded assets only when BuildWeb.Steam15Default (or -steam15 on) is "on"; its OnEnable turns
    /// <see cref="On"/> true. Off (the default): no asset, nothing here runs, no place bundle is asked for.
    /// </summary>
    public static class Steam15Switch
    {
        public static bool On { get; internal set; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { On = false; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Refind() { if (!Application.isEditor && Resources.FindObjectsOfTypeAll<Steam15Set>().Length > 0) { On = true; PlaceBundles.TransitionFirst = true; PlaceBundles.UnloadAfterScene = true; PlaceBundles.Steam15Town = Steam15TownSwitch.On; } }   // box 2: Steam15 loads through the transition scene and drops its bundle at once; other places are untouched
    }
}

namespace WorldTour.World.Steam15
{
    /// <summary>
    /// Stage 15D (STEAM15J): THE TOWN SWITCH, shaped like <see cref="Steam15Text"/>. The townspeople, the dogs and the ten floor stickers of Brasswick exist only while this is on: the build says so (BuildWeb.Steam15TownDefault,
    /// or -steam15town on|off for one build: the <see cref="Steam15Set"/> carries it) or, for tests, the page has wt_test and steam15town=on in its URL. Default off: the place then behaves exactly as it did before 15D.
    /// </summary>
    public static class Steam15TownSwitch
    {
        static int s_State;   // 0 unknown, 1 off, 2 on

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { s_State = 0; }

        public static bool On
        {
            get
            {
                if (s_State == 0) { s_State = Compute() ? 2 : 1; PlaceBundles.Steam15Town = s_State == 2; }
                return s_State == 2;
            }
        }

        /// <summary>Tests (edit mode) set it by hand.</summary>
        public static void Use(bool on) { s_State = on ? 2 : 1; PlaceBundles.Steam15Town = on; }

        static bool Compute()
        {
            if (Application.isEditor) return false;
            { string u0 = Application.absoluteURL ?? ""; if (u0.IndexOf("wt_test", System.StringComparison.OrdinalIgnoreCase) >= 0 && u0.IndexOf("steam15town=off", System.StringComparison.OrdinalIgnoreCase) >= 0) return false; }   // TOWN2, tests only: the same build with the town off (a fair speed comparison)
            foreach (Steam15Set s in Resources.FindObjectsOfTypeAll<Steam15Set>()) if (s != null && s.town) return true;
            string u = Application.absoluteURL ?? "";
            return u.IndexOf("wt_test", System.StringComparison.OrdinalIgnoreCase) >= 0 && u.IndexOf("steam15town=on", System.StringComparison.OrdinalIgnoreCase) >= 0;
        }
    }
}
