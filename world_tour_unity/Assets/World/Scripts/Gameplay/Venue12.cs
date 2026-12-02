using UnityEngine;

namespace WorldTour.World.Gameplay
{
    /// <summary>
    /// Phase 12.3 (V12A): the venues in the new look (Place_Coffee12, Place_Records12, Place_Rec12, Place_Rooftop12, Place_Club12, Place_Theater12,
    /// Place_Festival12, Place_Arena12) behind ONE build switch, the same idea as the new neighborhood and the new shop interiors. The build holds the
    /// live scenes, the new ones, or both (a scratch build); see BuildWeb.Venue12Default, -venue12 on|off|both and -venue12places a,b (BuildWebWorld.cs).
    /// Every runtime lookup of a venue scene (travel, the bus card, the tour order, the exit card, shop doors, the resume after a reload, the tests' wt_goto)
    /// goes through <see cref="WorldPlace.SceneName"/>, which asks <see cref="SceneOf"/>: the new scene when it is in the build AND (the live one is not,
    /// or the test hook chose it); otherwise the live name, unchanged. With the switch off no Place_*12 scene is in the build, so every name comes back as it was.
    /// The place id never changes (a new scene carries the same WorldPlace marker; <see cref="WorldPlace.Resolve"/> also reads "Place_Records12" as records).
    /// Test hook: ?wt_test&amp;wt_goto=records12 (and rec12, rooftop12, club12, theater12, festival12, arena12) calls <see cref="Use"/>; coffee12 stays with Art12's Slice12Goto
    /// (it loads the scene directly), which also works in a build that holds both.
    /// </summary>
    public static class Venue12
    {
        public const string Suffix = "12";
        static readonly System.Collections.Generic.HashSet<string> s_Use = new System.Collections.Generic.HashSet<string>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { s_Use.Clear(); }

        /// <summary>The test hook's choice: this venue opens its new scene for the rest of the session (when it is in the build).</summary>
        public static void Use(string placeId) { if (!string.IsNullOrEmpty(placeId)) s_Use.Add(placeId); }

        /// <summary>The scene to load for a live venue scene name ("Place_Records" -> "Place_Records12" when that one is chosen; anything else as given).</summary>
        public static string SceneOf(string liveScene)
        {
            if (string.IsNullOrEmpty(liveScene) || Application.isEditor) return liveScene;   // editor tools and edit-mode tests keep the live names
            if (!liveScene.StartsWith("Place_") || liveScene.EndsWith(Suffix)) return liveScene;
            string twelve = liveScene + Suffix;
            if (!Application.CanStreamedLevelBeLoaded(twelve)) return liveScene;
            if (!Application.CanStreamedLevelBeLoaded(liveScene) || s_Use.Contains(liveScene.Substring("Place_".Length).ToLowerInvariant())) return twelve;
            return liveScene;
        }

        /// <summary>"records12" -> "records" (and <see cref="Use"/>); any other text (and coffee12, see the class note) is returned as it is.</summary>
        public static string TestGoto(string go)
        {
            if (string.IsNullOrEmpty(go) || !go.EndsWith(Suffix) || go.Length < 3 || go == "coffee12" || go == "hub12") return go;
            string id = go.Substring(0, go.Length - Suffix.Length);
            if (!WorldTour.Core.Data.Venues.Exists(id)) return go;
            Use(id);
            return id;
        }
    }
}
