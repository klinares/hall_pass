using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace WorldTour.World.Art12
{
    /// <summary>
    /// Phase 12.0 (ENV12): the only way into the look slice. With ?wt_test&amp;wt_goto=coffee12, and only when the scene Place_Coffee12 is in the
    /// build (a scratch build made with -worldScenes), it waits for the game's ready line and then loads the slice scene. The live build has no
    /// Place_Coffee12, so this does nothing there. The gameplay binds the slice as it binds any place (WorldGame.OnSceneLoaded), as coffee.
    /// Logs WT_SLICE12_GOTO.
    /// </summary>
    public static class Slice12Goto
    {
        public const string SceneName = "Place_Coffee12";
        const string ReadyLog = "WT_WORLD_GAME_READY";
        static bool s_Armed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { s_Armed = false; Application.logMessageReceived -= OnLog; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            string url = Application.absoluteURL ?? "";
            if (url.IndexOf("wt_test", StringComparison.OrdinalIgnoreCase) < 0) return;
            if (!string.Equals(Query(url, "wt_goto"), "coffee12", StringComparison.OrdinalIgnoreCase)) return;
            if (!Application.CanStreamedLevelBeLoaded(SceneName)) { Debug.Log("WT_SLICE12_GOTO built=false"); return; }
            s_Armed = true;
            Application.logMessageReceived += OnLog;
        }

        static void OnLog(string message, string stack, LogType type)
        {
            if (!s_Armed || message == null || !message.StartsWith(ReadyLog, StringComparison.Ordinal)) return;
            s_Armed = false;
            Application.logMessageReceived -= OnLog;
            Debug.Log("WT_SLICE12_GOTO built=true scene=" + SceneName);
            SceneManager.LoadSceneAsync(SceneName, LoadSceneMode.Single);
        }

        public static string Query(string url, string name)
        {
            int q = url.IndexOf('?');
            if (q < 0) return null;
            foreach (string part in url.Substring(q + 1).Split('&'))
            {
                int eq = part.IndexOf('=');
                if (eq > 0 && string.Equals(part.Substring(0, eq), name, StringComparison.OrdinalIgnoreCase)) return Uri.UnescapeDataString(part.Substring(eq + 1));
            }
            return null;
        }
    }
}
