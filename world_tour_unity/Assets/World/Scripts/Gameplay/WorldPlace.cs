using UnityEngine;
using WorldTour.Core.Data;
using WorldTour.Core.Tour;

namespace WorldTour.World.Gameplay
{
    /// <summary>
    /// Phase 11A: the neighborhood hub's marker names placeId "hub" (HubRules.Id); it is a place in the save but not a venue (Resolve gives "hub", SceneName("hub") is "Hub").
    /// Optional marker for a place scene: which venue it is (the id from venues.js: coffee, records, rec, rooftop, club,
    /// theater, festival, arena). Without it the gameplay reads the scene name ("Place_Coffee" is coffee, anything else is coffee).
    /// Nothing else is needed in a place scene: the gameplay binds the empties PlayerSpawn, Crew_1 to Crew_3, StageSpot,
    /// CrowdArea and ExitSpot by name.
    /// </summary>
    public sealed class WorldPlace : MonoBehaviour
    {
        public string placeId = Venues.First;
        /// <summary>Phase 10B.1: empty for a street or a venue. A small interior (the boutique) names itself here; placeId is then the venue it opens off (coffee).</summary>
        public string interior = "";

        /// <summary>The interior's name for the open scene ("boutique"), or "" when it is a street or a venue.</summary>
        public static string InteriorOf()
        {
            var marker = Object.FindFirstObjectByType<WorldPlace>();
            return marker != null && !string.IsNullOrEmpty(marker.interior) ? marker.interior : "";
        }

        /// <summary>
        /// Phase 12.2 (HUB12): the new neighborhood's scene (Assets/World/Scenes/Hub12.unity, the town in the new look, made by Hub12Wiring). A build holds the
        /// old "Hub", the new "Hub12", or both (a scratch build). The hub place ("hub" in the save) opens Hub12 when it is the only one in the build, or when
        /// the test hook ?wt_test&amp;wt_goto=hub12 asked for it (<see cref="UseHub12"/>); otherwise the old Hub, exactly as before.
        /// </summary>
        public const string Hub12Scene = "Hub12";
        static bool s_Hub12;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { s_Hub12 = false; }

        /// <summary>The test hook's choice: the hub place opens Hub12 for the rest of the session (when it is in the build).</summary>
        public static void UseHub12() { s_Hub12 = true; }

        /// <summary>The scene the hub place opens: "Hub", or "Hub12" (see <see cref="Hub12Scene"/>).</summary>
        public static string HubScene
        {
            get
            {
                if (Application.CanStreamedLevelBeLoaded(Hub12Scene) && (s_Hub12 || !Application.CanStreamedLevelBeLoaded(HubRules.Scene))) return Hub12Scene;
                return HubRules.Scene;
            }
        }

        /// <summary>The place id for the open scene: the WorldPlace in it, else the scene name, else the first venue.</summary>
        public static string Resolve(string sceneName)
        {
            var marker = Object.FindFirstObjectByType<WorldPlace>();
            if (marker != null && (Venues.Exists(marker.placeId) || HubRules.IsHub(marker.placeId))) return marker.placeId;
            string n = (sceneName ?? "").ToLowerInvariant();
            if (n == HubRules.Scene.ToLowerInvariant() || n == Hub12Scene.ToLowerInvariant()) return HubRules.Id;   // phase 11A: the neighborhood hub (not a venue); 12.2: Hub12 too
            if (n.StartsWith("place_")) n = n.Substring("place_".Length);
            if (!Venues.Exists(n) && n.EndsWith(Venue12.Suffix)) n = n.Substring(0, n.Length - Venue12.Suffix.Length);   // phase 12.3: "Place_Records12" is records
            return Venues.Exists(n) ? n : Venues.First;
        }

        /// <summary>The scene name a place's scene has in the build ("Place_Coffee"; 12.3: "Place_Coffee12" when the build holds the new venue, see <see cref="Venue12"/>).</summary>
        public static string SceneName(string placeId)
        {
            if (string.IsNullOrEmpty(placeId)) return Venue12.SceneOf("Place_Coffee");
            if (HubRules.IsHub(placeId)) return HubScene;   // phase 11A: "Hub"; 12.2: "Hub12" when the build has only that one (or the test hook chose it)
            return Venue12.SceneOf(LiveSceneName(placeId));
        }

        /// <summary>The live scene's name for a venue ("Place_Coffee"), whatever the build holds (editor tools and the builders use this one).</summary>
        public static string LiveSceneName(string placeId)
        {
            if (string.IsNullOrEmpty(placeId)) return "Place_Coffee";
            return "Place_" + char.ToUpperInvariant(placeId[0]) + placeId.Substring(1);
        }
    }
}
