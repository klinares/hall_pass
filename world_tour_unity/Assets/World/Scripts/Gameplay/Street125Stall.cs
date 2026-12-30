using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace WorldTour.World.Gameplay
{
    /// <summary>
    /// Stage 12.5 (STREETB): the second store front of the club, theater, arena and festival streets. A street scene carries one <see cref="Street125StallMark"/> (the wardrobe
    /// stall: a counter and a rack on the sidewalk); walk up and press E (or click it) and the wardrobe opens as it does at the trunk (<see cref="WorldShop.Open"/>). Made by
    /// itself like NotebookDesk (no change to WorldGame or WorldShop): a bootstrap adds it once the 3D world exists, and only when the build holds a Street125_ scene (with the
    /// streets switched off nothing is made and nothing runs). Log lines: WT_STREET125 stall open venue=..; test only: WT_STREET125_STALL x= y= d= free= (the stall's screen spot).
    /// </summary>
    public sealed class Street125Stall : MonoBehaviour
    {
        public const float OpenRange = 2.3f, TagRange = 5.5f;
        static readonly string[] Scenes = { "club", "theater", "arena", "festival" };
        static Street125Stall s_Inst;
        static bool s_Hooked;

        WorldGame _game;
        WorldUi _ui;
        Street125StallMark _mark;
        int _scene = int.MinValue;
        bool _pending, _pinOn;
        float _nextTarget;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { s_Inst = null; s_Hooked = false; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (s_Inst != null) return;
            if (UnityEngine.Object.FindFirstObjectByType<PlayerController>() == null) return;   // only the 3D world
            bool any = false;
            foreach (string v in Scenes) if (PlaceBundles.Can("Street125_" + v)) { any = true; break; }
            if (!any) return;                                                                   // streets off: nothing at all
            var go = new GameObject("Street125Stall");
            DontDestroyOnLoad(go);
            s_Inst = go.AddComponent<Street125Stall>();
        }

        static float Flat(Vector3 a, Vector3 b) { a.y = 0f; b.y = 0f; return Vector3.Distance(a, b); }

        void Update()
        {
            _game = WorldGame.Instance;
            if (_game == null || _game.Player == null) return;
            Scene sc = SceneManager.GetActiveScene();
            if (sc.handle != _scene)
            {
                _scene = sc.handle; _pending = false;
                _mark = UnityEngine.Object.FindFirstObjectByType<Street125StallMark>();
                if (_ui == null) _ui = UnityEngine.Object.FindFirstObjectByType<WorldUi>();
                if (_ui != null && _pinOn) { _ui.SetPin("stall125", "", Vector2.zero, false); _pinOn = false; }
                if (!s_Hooked)
                {
                    s_Hooked = true;
                    var prev = WorldInput.ClickUsed;
                    WorldInput.ClickUsed = p => OnClick(p) || (prev != null && prev(p));
                }
            }
            if (_mark == null) return;
            if (_ui == null) _ui = UnityEngine.Object.FindFirstObjectByType<WorldUi>();
            if (_ui == null || WorldShop.Instance == null || _game.Cam == null) return;
            Vector3 spot = _mark.transform.position;
            Vector3 p0 = _game.Player.transform.position;
            float d = Flat(p0, spot);
            if (WorldGame.TestMode && Time.unscaledTime >= _nextTarget)
            {
                _nextTarget = Time.unscaledTime + 0.4f;
                Vector3 s = _game.Cam.WorldToScreenPoint(spot + Vector3.up * 0.9f);
                Debug.Log("WT_STREET125_STALL x=" + Mathf.RoundToInt(s.x).ToString(CultureInfo.InvariantCulture) + " y=" + Mathf.RoundToInt(Screen.height - s.y).ToString(CultureInfo.InvariantCulture)
                    + " d=" + d.ToString("0.0", CultureInfo.InvariantCulture) + " free=" + _game.IsFree);
            }
            if (!_game.IsFree) return;
            bool near = d <= OpenRange;
            Vector3 sp = _game.Cam.WorldToScreenPoint(spot + new Vector3(0f, 2.6f, 0f));
            bool onScreen = sp.z > 0f && sp.x > 60f && sp.x < Screen.width - 60f && sp.y > 60f && sp.y < Screen.height - 60f;
            bool show = onScreen && d <= TagRange;
            if (near) WorldInput.OfferE("stall", d, "open stall", new Vector2(sp.x, sp.y), false);   // 12.5 part 3: the one E arbiter
            _ui.SetPin("stall125", near ? WorldInput.EText("stall", _mark.label) : _mark.label, sp, show);
            _pinOn = show;
            Keyboard k = Keyboard.current;
            bool eKey = k != null && k.eKey.wasPressedThisFrame;
            if ((near && eKey && WorldInput.EWins("stall")) || (_pending && near)) { _pending = false; Open(); }
            else if (_pending && !_game.Player.HasTarget) _pending = false;
        }

        void Open()
        {
            Debug.Log("WT_STREET125 stall open venue=" + _game.PlaceId);
            if (_ui != null) { _ui.SetPin("stall125", "", Vector2.zero, false); _pinOn = false; }
            WorldShop.Instance.Open(null);
        }

        bool OnClick(Vector2 screen)
        {
            if (_mark == null || _game == null || !_game.IsFree || _game.Cam == null || WorldShop.Instance == null || WorldShop.Instance.IsOpen) return false;
            Vector3 spot = _mark.transform.position;
            Vector3 sp = _game.Cam.WorldToScreenPoint(spot + Vector3.up * 0.9f);
            if (sp.z <= 0f || Vector2.Distance(screen, sp) > Screen.height * 0.11f) return false;
            if (WorldInput.PersonNearer(screen, Vector2.Distance(screen, sp))) return false;   // BUILD39: someone walking past the stall
            if (Flat(_game.Player.transform.position, spot) <= OpenRange - 0.2f) { Open(); return true; }
            Transform stand = _mark.transform.Find("Stand");
            _pending = true;
            _game.Player.WalkTo(stand != null ? stand.position : spot + new Vector3(0f, 0f, -1.4f));
            return true;
        }
    }
}
