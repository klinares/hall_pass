using System;
using System.Collections;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Networking;
using WorldTour.Core.Writing;
using WorldTour.Game;
using WorldTour.Game.Ui;

namespace WorldTour.World.Gameplay
{
    /// <summary>
    /// Phase 11C: opens the songwriter's notebook (<see cref="NotebookScreen"/>) and keeps the world still while it is open (WorldGame.BeginCard, so
    /// the walking keys and E do nothing while she types). Made by itself (no change to WorldGame): a bootstrap adds it once the 3D world exists,
    /// as SubjectDesk does. writing.json is fetched from StreamingAssets the first time the notebook opens (editable without a rebuild).
    /// Where she opens it in the world (the desk at home, the writing studio on the hub) is wired by the lead; until then the test entry
    /// ?wt_test&amp;wt_goto=notebook opens it once the game is ready, and SendMessage('NotebookDesk', 'TestNotebook', cmd) drives it.
    /// Log lines: WT_NOTE_DESK, WT_NOTE_PROMPTS, WT_NOTE_STATE (test), WT_NOTE_BUTTONS (test).
    /// </summary>
    public sealed class NotebookDesk : MonoBehaviour
    {
        static NotebookDesk s_Desk;

        WorldGame _game;
        WorldUi _ui;
        NotebookScreen _screen;
        WritingLoad _prompts;
        bool _bound, _loading, _gotoPending, _openWhenLoaded;

        /// <summary>The desk, once the world has made it (null before).</summary>
        public static NotebookDesk Instance { get { return s_Desk; } }
        public bool IsOpen { get { return _screen != null && _screen.Open; } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { s_Desk = null; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (s_Desk != null) return;
            if (UnityEngine.Object.FindFirstObjectByType<PlayerController>() == null) return;   // only the 3D world
            var go = new GameObject("NotebookDesk");
            DontDestroyOnLoad(go);
            s_Desk = go.AddComponent<NotebookDesk>();
        }

        bool TryBind()
        {
            if (_bound) return true;
            if (WorldGame.Instance == null) return false;
            _ui = UnityEngine.Object.FindFirstObjectByType<WorldUi>();
            if (_ui == null || _ui.Stack == null) return false;
            _game = WorldGame.Instance;
            _bound = true;
            // Tab inside the notebook moves between its own boxes and buttons, never to the sound button behind it
            Func<bool> prev = FocusNavigator.Suppress;
            FocusNavigator.Suppress = () => IsOpen || (prev != null && prev());
            string url = Application.absoluteURL ?? "";
            _gotoPending = WorldGame.TestMode && url.IndexOf("wt_goto=notebook", StringComparison.OrdinalIgnoreCase) >= 0;
            Debug.Log("WT_NOTE_DESK goto=" + (_gotoPending ? "notebook" : "none"));
            return true;
        }

        void Update()
        {
            if (!TryBind()) return;
            if (_gotoPending && _game.IsFree) { _gotoPending = false; Debug.Log("WT_WORLD_GOTO place=notebook"); OpenNotebook(); }
        }

        /// <summary>Opens the notebook when she is free to (from the home desk, the hub studio, or the test entry). False when the world is busy.</summary>
        public bool OpenNotebook()
        {
            if (!TryBind() || IsOpen || !_game.IsFree) return false;
            _game.BeginCard();
            if (_screen == null)
            {
                _screen = NotebookScreen.Create(_ui.Assets != null ? _ui.Assets.buttonPrefab : null);
                _screen.Closed += () => { if (_game != null) _game.EndCard(); };
            }
            if (_prompts != null) _screen.Show(_prompts.ForSeason(WorldTour.Game.Show.SubjectPlay.SeasonOn));   // 12X.3: the season may have changed since the load
            else { _openWhenLoaded = true; if (!_loading) StartCoroutine(LoadPrompts()); }
            return true;
        }

        IEnumerator LoadPrompts()
        {
            _loading = true;
            string url = Application.streamingAssetsPath.TrimEnd('/') + "/" + WritingFile.FileName;
            if (url.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || url.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) url += "?v=" + DateTime.UtcNow.Ticks;
            else if (!url.Contains("://")) url = "file://" + url;
            string text = null;
            using (UnityWebRequest req = UnityWebRequest.Get(url))
            {
                yield return req.SendWebRequest();
                if (req.result == UnityWebRequest.Result.Success) text = req.downloadHandler.text;
            }
            WritingLoad l;
            try { l = WritingFile.Load(text); }
            catch (Exception e) { Debug.LogWarning("[notebook] " + e.Message); l = new WritingLoad(); }
            foreach (var f in l.Findings) if (f.IsError) Debug.LogWarning("[notebook] writing.json: " + f);
            _prompts = l;
            _loading = false;
            WritingLoad shown = l.ForSeason(WorldTour.Game.Show.SubjectPlay.SeasonOn);   // 12X.3: the seasonal prompts only while the season is on
            Debug.Log("WT_NOTE_PROMPTS count=" + shown.Prompts.Count + " skipped=" + l.SkippedIds.Count + " refused=" + (l.Refused ? "true" : "false") + " seasonal=" + shown.Prompts.FindAll(p => p.IsSeasonal).Count);
            if (_openWhenLoaded && _screen != null) { _openWhenLoaded = false; _screen.Show(shown); }
        }

        // ---------- tests ----------

        /// <summary>
        /// Test hook (only with ?wt_test). "open", "close", "pick:&lt;prompt id&gt;", "view:&lt;pick|plan|write|check|pages&gt;", "paste:&lt;text&gt;" (puts text in the box as a paste
        /// would), "tickall", "finish", "page:&lt;n from 1&gt;", "print", "save", "state" (logs WT_NOTE_STATE), "where" (logs WT_NOTE_BUTTONS).
        /// </summary>
        public void TestNotebook(string cmd)
        {
            if (!WorldGame.TestMode || cmd == null) return;
            if (cmd == "open") { OpenNotebook(); return; }
            if (_screen == null) { if (cmd == "state") Debug.Log("WT_NOTE_STATE open=false"); return; }
            if (cmd == "close") _screen.Close();
            else if (cmd.StartsWith("pick:", StringComparison.Ordinal)) _screen.TestPick(cmd.Substring(5));
            else if (cmd.StartsWith("view:", StringComparison.Ordinal))
            {
                NotebookScreen.View v;
                if (Enum.TryParse(cmd.Substring(5), true, out v)) _screen.Go(v);
            }
            else if (cmd.StartsWith("paste:", StringComparison.Ordinal)) _screen.TestSetText(cmd.Substring(6));
            else if (cmd == "tickall") _screen.TestTickAll();
            else if (cmd == "finish") _screen.TestFinish();
            else if (cmd.StartsWith("page:", StringComparison.Ordinal)) { int n; if (int.TryParse(cmd.Substring(5), NumberStyles.Integer, CultureInfo.InvariantCulture, out n)) _screen.TestPage(n - 1); }
            else if (cmd == "print") _screen.TestPrint();
            else if (cmd == "save") _screen.SaveNow("test");
            else if (cmd == "state") LogState();
            else if (cmd == "where") Debug.Log("WT_NOTE_BUTTONS " + _screen.ControlCentres());
        }

        void LogState()
        {
            NotebookData nb = _screen.Notebook;
            NotebookPiece p = _screen.Piece;
            var sb = new System.Text.StringBuilder("WT_NOTE_STATE open=").Append(IsOpen ? "true" : "false");
            sb.Append(" view=").Append(_screen.Current.ToString().ToLowerInvariant());
            sb.Append(" pages=").Append(nb.Pieces.Count).Append(" page=").Append(_screen.PageIndex + 1);
            sb.Append(" coins=").Append(Boot.Store != null ? Boot.Store.Blob.Fans.Coins : 0);
            sb.Append(" paused=").Append(WorldInput.Paused ? "true" : "false");
            if (p != null)
                sb.Append(" piece=").Append(p.Id).Append(" task=").Append(p.Task).Append(" words=").Append(WritingRules.WordCount(p.Text))
                  .Append(" done=").Append(p.Done ? "true" : "false").Append(" checks=").Append(p.Checks).Append(" earned=").Append(p.Coins)
                  .Append(" read=").Append(p.Read ? "true" : "false").Append(" note=").Append(p.Note.Replace(' ', '_'));
            Debug.Log(sb.ToString());
        }
    }

    /// <summary>Phase 11C: hands the print page to the browser (Plugins/WebGL/notebook.jslib). In the Editor it writes the page to a file instead.</summary>
    public static class NotebookPrint
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern int WT_NotebookPrint(string html);
#else
        static int WT_NotebookPrint(string html)
        {
            try
            {
                string path = Path.Combine(Application.temporaryCachePath, "notebook_print.html");
                File.WriteAllText(path, html);
                Debug.Log("[notebook] print page written to " + path);
                return 3;
            }
            catch (Exception) { return 0; }
        }
#endif

        /// <summary>1 = opened in a new tab, 2 = printing from a hidden frame (a new tab was blocked), 3 = written to a file (Editor), 0 = failed.</summary>
        public static int Open(string html)
        {
            try { return WT_NotebookPrint(html ?? ""); }
            catch (Exception e) { Debug.LogWarning("[notebook] print failed: " + e.Message); return 0; }
        }
    }
}
