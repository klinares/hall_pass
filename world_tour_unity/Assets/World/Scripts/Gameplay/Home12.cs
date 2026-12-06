using UnityEngine;

namespace WorldTour.World.Gameplay
{
    /// <summary>
    /// Phase 12.4 (HOMEROOM): her home in the new look (Home12.unity, made by Home12Builder) and its 55 new furniture pieces (Resources/Furn12/furn12_&lt;key&gt;.prefab)
    /// behind one switch, the same shape as <see cref="Interior12"/>. The build holds the old home (Home), the new one (Home12), or both (a scratch build);
    /// see BuildWeb.Home12Default (-home12 off|on|both|hub). <see cref="SceneOf"/> maps "Home" to "Home12" when the new scene is in the build AND (the old one
    /// is not, or the test hook chose it); otherwise the name comes back unchanged. <see cref="Active"/> is the same decision for the furniture:
    /// HomeStock.PrefabOf tries Furn12 first only while it is true. With the switch off no Home12 scene is in the build, so nothing here changes anything.
    /// Test hook: ?wt_test&amp;wt_goto=home12 (WorldGame) calls <see cref="Use"/>.
    /// </summary>
    public static class Home12
    {
        public const string LiveScene = "Home", NewScene = "Home12", FurnDir = "Furn12/", FurnPrefix = "furn12_";
        static bool s_Use;
        static int s_Override;   // edit-mode tests: 0 = the run-time rule, 1 = on, -1 = off

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { s_Use = false; s_Override = 0; }

        /// <summary>The test hook's choice: the home opens its new scene and uses the new pieces for the rest of the session (when Home12 is in the build).</summary>
        public static void Use() { s_Use = true; }

        /// <summary>Edit-mode tests only: force the switch on or off (null = the run-time rule).</summary>
        public static void SetOverride(bool? on) { s_Override = on == null ? 0 : (on.Value ? 1 : -1); }

        /// <summary>True when the home is the new one: the new scene is in the build and (the old one is not, or the test hook chose it).</summary>
        public static bool Active
        {
            get
            {
                if (s_Override != 0) return s_Override > 0;
                if (!Application.CanStreamedLevelBeLoaded(NewScene)) return false;
                return s_Use || !Application.CanStreamedLevelBeLoaded(LiveScene);
            }
        }

        /// <summary>The scene to load for the home ("Home" -> "Home12" when that one is chosen; anything else as given).</summary>
        public static string SceneOf(string liveScene)
        {
            if (liveScene != LiveScene) return liveScene;
            return Active && Application.CanStreamedLevelBeLoaded(NewScene) ? NewScene : liveScene;
        }

        /// <summary>The Resources path of a piece's new prefab: "furn:sofa" -> "Furn12/furn12_sofa".</summary>
        public static string FurnPath(string id) { return FurnPath(id, FurnDir); }

        /// <summary>The same in another Resources folder (tests).</summary>
        public static string FurnPath(string id, string dir)
        {
            if (string.IsNullOrEmpty(id)) return null;
            int c = id.IndexOf(':');
            return dir + FurnPrefix + (c >= 0 ? id.Substring(c + 1) : id);
        }

        /// <summary>"home12" -> "home" (and <see cref="Use"/>); any other text is returned as it is.</summary>
        public static string TestGoto(string go)
        {
            if (go != "home12") return go;
            Use();
            return "home";
        }
    }
}
