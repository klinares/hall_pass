using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace WorldTour.World.Art12
{
    /// <summary>
    /// Phase 12 (TOWN12): the only way into the town preview. With ?wt_test&amp;wt_goto=town12, and only when the scene Town12_Preview is in the build
    /// (a scratch build made with -worldScenes), it waits for the game's ready line and then loads the preview scene. The live build has no
    /// Town12_Preview, so this does nothing there. The preview has no PlayerController: the game binds nothing and stays idle; the scene's own
    /// Town12Shots drives the camera. Logs WT_TOWN12_GOTO.
    /// </summary>
    public static class Town12Goto
    {
        public const string SceneName = "Town12_Preview";
        const string ReadyLog = "WT_WORLD_GAME_READY";
        static bool s_Armed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { s_Armed = false; Application.logMessageReceived -= OnLog; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            string url = Application.absoluteURL ?? "";
            if (url.IndexOf("wt_test", StringComparison.OrdinalIgnoreCase) < 0) return;
            if (!string.Equals(Slice12Goto.Query(url, "wt_goto"), "town12", StringComparison.OrdinalIgnoreCase)) return;
            if (!Application.CanStreamedLevelBeLoaded(SceneName)) { Debug.Log("WT_TOWN12_GOTO built=false"); return; }
            s_Armed = true;
            Application.logMessageReceived += OnLog;
        }

        static void OnLog(string message, string stack, LogType type)
        {
            if (!s_Armed || message == null || !message.StartsWith(ReadyLog, StringComparison.Ordinal)) return;
            s_Armed = false;
            Application.logMessageReceived -= OnLog;
            Debug.Log("WT_TOWN12_GOTO built=true scene=" + SceneName + " before: allocated=" + (UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() >> 20)
                + " MB reserved=" + (UnityEngine.Profiling.Profiler.GetTotalReservedMemoryLong() >> 20) + " MB mono=" + (UnityEngine.Profiling.Profiler.GetMonoHeapSizeLong() >> 20) + " MB");
            SceneManager.LoadSceneAsync(SceneName, LoadSceneMode.Single);
        }
    }
}
