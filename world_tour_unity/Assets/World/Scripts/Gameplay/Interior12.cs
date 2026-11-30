using UnityEngine;

namespace WorldTour.World.Gameplay
{
    /// <summary>
    /// Phase 12.2 (INT12): the shop interiors in the new look (Interior12_Boutique, _Furniture, _Music, _Pets, made by Interior12Builder) behind the
    /// same switch idea as the new neighborhood. The build holds the live interiors (Interior_*), the new ones, or both (a scratch build); see
    /// BuildWeb.Interior12Default (it follows the hub switch). <see cref="SceneOf"/> maps a live interior's scene name to the scene to load:
    /// the new one when it is in the build AND (the live one is not, or the test hook chose it, or this session plays the new neighborhood Hub12);
    /// otherwise the live name, unchanged. With the switch off no Interior12_* scene is in the build, so every name comes back as it was.
    /// Test hook: ?wt_test&amp;wt_goto=boutique12|furniture12|music12|pets12 (BoutiqueGame.TestGoto) calls <see cref="Use"/>.
    /// </summary>
    public static class Interior12
    {
        public const string LivePrefix = "Interior_", NewPrefix = "Interior12_";
        static bool s_Use;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { s_Use = false; }

        /// <summary>The test hook's choice: the shops open their new interiors for the rest of the session (when they are in the build).</summary>
        public static void Use() { s_Use = true; }

        /// <summary>The scene to load for a live interior scene name ("Interior_Boutique" -> "Interior12_Boutique" when that one is chosen; anything else as given).</summary>
        public static string SceneOf(string liveScene)
        {
            if (string.IsNullOrEmpty(liveScene) || !liveScene.StartsWith(LivePrefix)) return liveScene;
            string twelve = NewPrefix + liveScene.Substring(LivePrefix.Length);
            if (!Application.CanStreamedLevelBeLoaded(twelve)) return liveScene;
            if (s_Use || !Application.CanStreamedLevelBeLoaded(liveScene) || WorldPlace.HubScene == WorldPlace.Hub12Scene) return twelve;
            return liveScene;
        }

        /// <summary>"boutique12" -> "boutique" (and <see cref="Use"/>); any other text is returned as it is.</summary>
        public static string TestGoto(string go)
        {
            if (string.IsNullOrEmpty(go) || !go.EndsWith("12") || go.Length < 3) return go;
            string id = go.Substring(0, go.Length - 2);
            if (WorldTour.Core.Meta.ShopRules.ById(id) == null) return go;
            Use();
            return id;
        }
    }
}
