using System;
using System.Collections;
using System.Globalization;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;

namespace WorldTour.World
{
    /// <summary>
    /// Stage 12X.1 (XMASCODE): the season layer. One switch, StreamingAssets/season.json:
    /// <c>{ "season": "auto", "autoFrom": "12-01", "autoTo": "01-06" }</c>. "season" is "auto" (the player's local clock decides, both ends inclusive, the window
    /// may wrap the new year), "christmas" or "none". A missing, broken or unknown file means none. The file is plain data next to the game, so it is edited
    /// without a rebuild.
    /// With the season off nothing here touches the game: no scene is added, nothing is spawned. With it on, when Hub12 loads the additive scene
    /// <see cref="OverlayScene"/> (Assets/World/Season/Christmas/Hub12_Xmas.unity) loads on top of it, with the falling snow and the carol; Unity unloads it with
    /// the hub (every Single load unloads the additive scenes). Logs one line per hub load: <c>WT_SEASON kind=&lt;k&gt; active=&lt;0|1&gt; overlay=&lt;0|1&gt; source=&lt;auto|file|test&gt;</c>.
    /// Test hook: SendMessage("WorldGame", "TestSeason", "christmas" | "none" | "") (only with ?wt_test) sets the season for the session; it applies on the next hub load.
    /// The decisions (parse, window, which kind, whether to load) are plain functions, so the edit-mode tests look at them without a scene.
    /// </summary>
    public static class Season12
    {
        public const string FileName = "season.json";
        public const string HubScene = "Hub12";
        public const string OverlayScene = "Hub12_Xmas";
        public const string LogTag = "WT_SEASON";
        public const string KindNone = "none", KindChristmas = "christmas";
        public const string SourceAuto = "auto", SourceFile = "file", SourceTest = "test";
        /// <summary>The default auto window (month * 100 + day): December 1 to January 6.</summary>
        public const int DefaultFrom = 1201, DefaultTo = 106;

        [Serializable]
        sealed class FileData { public string season; public string autoFrom; public string autoTo; }

        /// <summary>What season.json says. Valid = false for a missing or broken file (the season is then none).</summary>
        public sealed class Config
        {
            public bool Valid;
            /// <summary>"auto", "christmas" or "none" (anything else in the file is none).</summary>
            public string Season = KindNone;
            public int From = DefaultFrom, To = DefaultTo;
            public static readonly Config Missing = new Config();
        }

        /// <summary>Parses season.json. Null, empty, not an object, broken JSON, an unknown season word or an unreadable window all give a config whose kind is none.</summary>
        public static Config Parse(string json)
        {
            var c = new Config();
            if (string.IsNullOrWhiteSpace(json)) return c;
            string t = json.TrimStart('﻿').Trim();
            if (t.Length < 2 || t[0] != '{' || t[t.Length - 1] != '}') return c;
            FileData d;
            try { d = JsonUtility.FromJson<FileData>(t); }
            catch (Exception) { return c; }
            if (d == null || string.IsNullOrEmpty(d.season)) return c;
            string s = d.season.Trim().ToLowerInvariant();
            if (s != "auto" && s != KindChristmas && s != KindNone) return c;
            c.Season = s;
            if (s == "auto")
            {
                int from = DefaultFrom, to = DefaultTo;
                if (!string.IsNullOrWhiteSpace(d.autoFrom) && !TryMonthDay(d.autoFrom, out from)) { c.Season = KindNone; return c; }
                if (!string.IsNullOrWhiteSpace(d.autoTo) && !TryMonthDay(d.autoTo, out to)) { c.Season = KindNone; return c; }
                c.From = from; c.To = to;
            }
            c.Valid = true;
            return c;
        }

        /// <summary>"12-01" to 1201. False for anything that is not a real month and day (February 30 is not one).</summary>
        public static bool TryMonthDay(string text, out int monthDay)
        {
            monthDay = 0;
            if (text == null) return false;
            string[] p = text.Trim().Split('-');
            int m, d;
            if (p.Length != 2 || !int.TryParse(p[0], NumberStyles.None, CultureInfo.InvariantCulture, out m) || !int.TryParse(p[1], NumberStyles.None, CultureInfo.InvariantCulture, out d)) return false;
            if (m < 1 || m > 12 || d < 1 || d > DateTime.DaysInMonth(2024, m)) return false;   // 2024: a leap year, so 02-29 is allowed
            monthDay = m * 100 + d;
            return true;
        }

        /// <summary>True when the date is inside the window, both ends inclusive; from greater than to means the window wraps the new year.</summary>
        public static bool InWindow(DateTime date, int from, int to)
        {
            int md = date.Month * 100 + date.Day;
            return from <= to ? md >= from && md <= to : md >= from || md <= to;
        }

        /// <summary>The season for a config, a clock and an optional test word: "christmas" or "none", and where that came from ("test", "file" or "auto").</summary>
        public static string KindFor(Config c, DateTime now, string test, out string source)
        {
            if (test == KindChristmas || test == KindNone) { source = SourceTest; return test; }
            c = c ?? Config.Missing;
            if (c.Season == "auto") { source = SourceAuto; return InWindow(now, c.From, c.To) ? KindChristmas : KindNone; }
            source = SourceFile;
            return c.Season == KindChristmas ? KindChristmas : KindNone;
        }

        /// <summary>What a hub load does: whether the overlay scene is loaded. The none path loads nothing; so does a build without the overlay scene.</summary>
        public static bool ShouldLoadOverlay(string kind, bool overlayInBuild) { return kind == KindChristmas && overlayInBuild; }

        /// <summary>The seasonal part of one log line (no tag), for the tests: "kind=christmas active=1 overlay=1 source=test".</summary>
        public static string LogLine(string kind, bool overlay, string source)
        {
            return LogTag + " kind=" + kind + " active=" + (kind == KindChristmas ? "1" : "0") + " overlay=" + (overlay ? "1" : "0") + " source=" + source;
        }

        // ------------------------------------------------------------ the session's state

        static Config s_Config = Config.Missing;
        static string s_Test;
        static string s_Kind = KindNone, s_Source = SourceFile;
        static bool s_Resolved;
        /// <summary>The season is on for the session (the file or the clock or the test hook says christmas). Read by the hub's scripts; false until the file has been read.</summary>
        public static bool Active { get { return s_Kind == KindChristmas; } }
        /// <summary>"christmas" or "none".</summary>
        public static string Kind { get { return s_Kind; } }
        /// <summary>"auto", "file" or "test".</summary>
        public static string Source { get { return s_Source; } }
        /// <summary>The file has been read (or failed to be) and <see cref="Kind"/> is final for now.</summary>
        public static bool Resolved { get { return s_Resolved; } }
        /// <summary>The kind changed (the file was read, or the test hook set it).</summary>
        public static event Action Changed;

        /// <summary>The clock the season uses (a test can fix it).</summary>
        public static Func<DateTime> Now = () => DateTime.Now;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            s_Config = Config.Missing; s_Test = null; s_Kind = KindNone; s_Source = SourceFile; s_Resolved = false; Changed = null; Now = () => DateTime.Now;
        }

        /// <summary>Feeds the file's text (null when it could not be read) and works out the kind. Called once by the loader.</summary>
        public static void Load(string text)
        {
            s_Config = Parse(text);
            s_Resolved = true;
            Recompute();
        }

        /// <summary>The test hook: "christmas" or "none" sets the season for the session, anything else lets the file and the clock decide again.</summary>
        public static void SetTest(string kind)
        {
            string k = kind == null ? null : kind.Trim().ToLowerInvariant();
            s_Test = k == KindChristmas || k == KindNone ? k : null;
            s_Resolved = true;
            Recompute();
        }

        static void Recompute()
        {
            string src;
            string kind = KindFor(s_Config, Now(), s_Test, out src);
            bool changed = kind != s_Kind;
            s_Kind = kind; s_Source = src;
            WorldTour.Game.Show.SubjectPlay.SeasonOn = kind == KindChristmas;   // 12X.3: Core and Game cannot see the season; the seasonal questions and prompts follow this flag
            if (changed && Changed != null) Changed();
        }

        /// <summary>Edit-mode tests: back to the start (nothing read, no test word).</summary>
        public static void ResetForTests() { ResetStatics(); }
    }

    /// <summary>
    /// The runtime half of <see cref="Season12"/>: reads season.json once at start (a web request, as every StreamingAssets file in the web build), and when Hub12 loads
    /// and the season is on, loads the overlay scene on top of it and spawns the snow and the carol in it. Only made in a build that has Hub12.
    /// </summary>
    public sealed class SeasonRunner : MonoBehaviour
    {
        static SeasonRunner s_Runner;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (s_Runner != null) return;
            if (!Application.CanStreamedLevelBeLoaded(Season12.HubScene)) return;   // the 2D tour build and builds without the new neighborhood: nothing
            var go = new GameObject("Season12");
            DontDestroyOnLoad(go);
            s_Runner = go.AddComponent<SeasonRunner>();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { s_Runner = null; }

        void OnEnable() { SceneManager.sceneLoaded += OnLoaded; }
        void OnDisable() { SceneManager.sceneLoaded -= OnLoaded; }

        IEnumerator Start()
        {
            yield return LoadFile();
            Scene active = SceneManager.GetActiveScene();
            if (active.name == Season12.HubScene) StartCoroutine(OnHub(active));   // the game opened straight on the hub
        }

        IEnumerator LoadFile()
        {
            string url = Application.streamingAssetsPath.TrimEnd('/') + "/" + Season12.FileName;
            if (url.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || url.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) url += "?v=" + DateTime.UtcNow.Ticks;
            else if (!url.Contains("://")) url = "file://" + url;
            string text = null;
            using (UnityWebRequest req = UnityWebRequest.Get(url))
            {
                yield return req.SendWebRequest();
                if (req.result == UnityWebRequest.Result.Success) text = req.downloadHandler.text;
            }
            Season12.Load(text);   // a test word set before the file arrived stands (KindFor puts it first)
        }

        void OnLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Single) return;
            if (scene.name != Season12.HubScene) { if (TestMode) StartCoroutine(LogScenes(scene.name, 2)); return; }
            StartCoroutine(OnHub(scene));
        }

        static bool TestMode { get { return (Application.absoluteURL ?? "").IndexOf("wt_test", StringComparison.OrdinalIgnoreCase) >= 0; } }

        /// <summary>Test only (?wt_test): says how many scenes are loaded and whether the overlay is one of them, a few frames after a load: WT_SEASON_SCENES in=&lt;scene&gt; count=&lt;n&gt; overlay=&lt;0|1&gt;.</summary>
        static IEnumerator LogScenes(string loaded, int framesToWait)
        {
            for (int i = 0; i < framesToWait; i++) yield return null;
            Scene o = SceneManager.GetSceneByName(Season12.OverlayScene);
            Debug.Log("WT_SEASON_SCENES in=" + loaded + " count=" + SceneManager.sceneCount + " overlay=" + (o.IsValid() && o.isLoaded ? 1 : 0));
        }

        IEnumerator OnHub(Scene hub)
        {
            float waited = 0f;
            while (!Season12.Resolved && waited < 3f) { waited += Time.unscaledDeltaTime; yield return null; }
            if (!Season12.Resolved) Season12.Load(null);
            string kind = Season12.Kind;
            bool inBuild = Application.CanStreamedLevelBeLoaded(Season12.OverlayScene);
            bool overlay = false;
            if (Season12.ShouldLoadOverlay(kind, inBuild))
            {
                AsyncOperation op = SceneManager.LoadSceneAsync(Season12.OverlayScene, LoadSceneMode.Additive);
                if (op != null)
                {
                    yield return op;
                    Scene o = SceneManager.GetSceneByName(Season12.OverlayScene);
                    if (o.IsValid() && o.isLoaded && hub.IsValid() && hub.isLoaded)
                    {
                        overlay = true;
                        SeasonSnow.Create(o);
                        SeasonCarol.Create(o);
                    }
                    else if (o.IsValid() && o.isLoaded) SceneManager.UnloadSceneAsync(o);   // she already left the hub
                }
            }
            Debug.Log(Season12.LogLine(kind, overlay, Season12.Source));
            if (TestMode) yield return LogScenes(hub.name, 1);
        }
    }
}
