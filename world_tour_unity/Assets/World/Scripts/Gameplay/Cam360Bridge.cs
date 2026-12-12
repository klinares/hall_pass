using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;
using WorldTour.Game.Prefs;

namespace WorldTour.World.Gameplay
{
    /// <summary>
    /// Stage CAM360D: the link between the orbit camera (WorldTour.World, which cannot see the settings) and the sound and settings card (WorldTour.Game). Made only when the build carries the
    /// orbit camera (Cam360.Available), so a build without it has no such object. Each frame: tells the card the camera exists (GameSettings.OrbitAvailable), hands the camera the saved switch
    /// (GameSettings.OrbitCamera) and passes on "reset view". Also the one-time hint: the first time she walks with the orbit camera on, a strip at the bottom says how to turn and zoom. The
    /// words are NOT in the code: they are read from StreamingAssets/cam360_hint.json ({ "hint": "...", "seconds": 8 }) so they can change without a build; a missing or empty file means no hint.
    /// Saved with her progress: settings.orbitHintSeen (written only when true). A ?wt_test page shows the hint only with cam360hint=on.
    /// </summary>
    public sealed class Cam360Bridge : MonoBehaviour
    {
        public const string DataFile = "cam360_hint.json";
        public const string HintLog = "WT_CAM360_HINT";

        [Serializable] public sealed class HintFile { public string hint; public float seconds; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Make()
        {
            if (!Cam360.Available || GameObject.Find("Cam360Bridge") != null) return;
            var go = new GameObject("Cam360Bridge");
            DontDestroyOnLoad(go);
            go.AddComponent<Cam360Bridge>();
        }

        int _resets;
        string _text = "";
        float _seconds = 8f, _activeFor;
        bool _loaded, _loading;

        void Start() { _resets = GameSettings.ViewResets; GameSettings.OrbitAvailable = true; }

        void Update()
        {
            GameSettings.OrbitAvailable = true;
            Cam360.SettingOn = GameSettings.OrbitCamera;
            if (GameSettings.ViewResets != _resets) { _resets = GameSettings.ViewResets; Cam360.RequestReset(); }
            if (!Cam360.Active) { _activeFor = 0f; return; }
            _activeFor += Time.unscaledDeltaTime;
            if (_activeFor < 2.5f || GameSettings.OrbitHintSeen || !Cam360.HintAllowed || _loading) return;
            WorldGame wg = WorldGame.Instance;
            if (wg == null || wg.Ui == null || wg.Player == null || !wg.IsFree || wg.Ui.HintShown) return;
            StartCoroutine(Hint(wg));
        }

        IEnumerator Hint(WorldGame wg)
        {
            _loading = true;
            if (!_loaded) yield return Load();
            if (_text.Length == 0) { _loading = false; _activeFor = -3600f; yield break; }   // no file, no hint (tried once this session)
            Debug.Log(HintLog + " shown seconds=" + _seconds.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " text=" + _text);
            float t = 0f;
            while (t < _seconds)
            {
                t += Time.unscaledDeltaTime;
                if (wg == null || wg.Ui == null) break;
                if (t > 3f) GameSettings.OrbitHintSeen = true;   // seen once it has been up for 3 s; if a card cut it short before that, it comes again
                if (t > 0.4f && (!wg.Ui.HintShown || !wg.IsFree)) break;   // something else (a card, another hint) took the strip: leave it
                wg.Ui.ShowHint(_text, Mathf.Clamp01((_seconds - t) / 0.6f));
                yield return null;
            }
            if (wg != null && wg.Ui != null && wg.Ui.HintShown) wg.Ui.HideHint();
            _loading = false;
        }

        IEnumerator Load()
        {
            _loaded = true;
            string url = Application.streamingAssetsPath.TrimEnd('/') + "/" + DataFile;
            if (url.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || url.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) url += "?v=" + DateTime.UtcNow.Ticks;
            else if (!url.Contains("://")) url = "file://" + url;
            string text = null;
            using (UnityWebRequest req = UnityWebRequest.Get(url))
            {
                yield return req.SendWebRequest();
                if (req.result == UnityWebRequest.Result.Success) text = req.downloadHandler.text;
            }
            if (string.IsNullOrEmpty(text)) { Debug.Log(HintLog + " no file"); yield break; }
            try
            {
                var f = JsonUtility.FromJson<HintFile>(text);
                if (f != null && !string.IsNullOrEmpty(f.hint) && f.hint.Length <= 120) { _text = f.hint.Trim(); if (f.seconds >= 2f && f.seconds <= 20f) _seconds = f.seconds; }
                else Debug.Log(HintLog + " bad file");
            }
            catch (Exception) { Debug.Log(HintLog + " bad file"); }
        }
    }
}
