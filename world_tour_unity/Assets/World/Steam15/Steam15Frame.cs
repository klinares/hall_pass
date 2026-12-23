using UnityEngine;
using WorldTour.Game.Prefs;
using WorldTour.World.Gameplay;

namespace WorldTour.World.Steam15
{
    /// <summary>
    /// ART-G items 1 to 3: while a Brasswick activity asks a question, the camera looks square-on at the board it asks about, so the whole board stands above the card.
    /// The view is level (north stays up, nothing is keystoned); the picture is moved up inside the lens (a vertical lens shift) to clear the card. The lens opens wider only when
    /// the board does not fit from the longest distance allowed. Pure numbers in <see cref="Solve"/> (edit-mode tests); <see cref="Steam15Framer"/> drives the camera.
    /// </summary>
    public static class Steam15Frame
    {
        /// <summary>Switches, one per activity: false = the camera stays where it was, as before.</summary>
        public static bool Gear = true, Airship = true, Dispatch = true;
        /// <summary>She and her dog are not drawn while a board is framed (they stand right in front of it); the lens can then stay near the board's own height.</summary>
        public static bool HideHer = true;

        /// <summary>A flat board: its centre, the level direction from it to the reader, half its width and height (m), and how far the lens may stand from it.</summary>
        public struct View
        {
            public Vector3 Centre, Front; public float HalfW, HalfH, MaxDist;
            public View(Vector3 centre, Vector3 front, float halfW, float halfH, float maxDist) { Centre = centre; front.y = 0f; Front = front.normalized; HalfW = halfW; HalfH = halfH; MaxDist = maxDist; }
        }

        /// <summary>Where the lens goes. Shift is the upward move of the picture as a share of the screen height.</summary>
        public struct Pose { public Vector3 Pos; public Quaternion Rot; public float Fov, Shift; }

        /// <summary>The part of the screen the board may use, as shares: the sides stay clear of the hearts, coins, sticker and sound pills.</summary>
        public const float Left = 0.18f, Right = 0.82f, Top = 0.96f, CardGap = 0.02f, MinRoom = 0.22f, MaxFov = 84f, MinDist = 3f, EyeAbove = 0.3f;

        /// <summary><paramref name="cardTop"/> is the card's top edge as a share of the screen height from the bottom.</summary>
        public static Pose Solve(View v, float aspect, float baseFov, float cardTop)
        {
            float y0 = Mathf.Clamp(cardTop + CardGap, 0f, Top - MinRoom), room = Top - y0;
            float k = Mathf.Max(v.HalfH / room, v.HalfW / ((Right - Left) * Mathf.Max(0.1f, aspect)));   // distance times tan(half fov) must be at least this
            float t = Mathf.Tan(baseFov * 0.5f * Mathf.Deg2Rad), d = k / t, fov = baseFov;
            if (d > v.MaxDist)
            {
                d = v.MaxDist; t = Mathf.Min(k / d, Mathf.Tan(MaxFov * 0.5f * Mathf.Deg2Rad));
                fov = 2f * Mathf.Atan(t) * Mathf.Rad2Deg;
            }
            else d = Mathf.Max(d, MinDist);
            float eye = v.Centre.y + EyeAbove;
            Vector3 pos = v.Centre + v.Front * d; pos.y = eye;
            float natural = 0.5f + (v.Centre.y - eye) / (2f * d * t);
            return new Pose { Pos = pos, Rot = Quaternion.LookRotation(-v.Front, Vector3.up), Fov = fov, Shift = (y0 + Top) * 0.5f - natural };
        }

        /// <summary>Puts a camera in a pose. The lens shift is written into the projection matrix.</summary>
        public static void Apply(Camera cam, Pose p)
        {
            cam.transform.SetPositionAndRotation(p.Pos, p.Rot);
            cam.fieldOfView = p.Fov;
            cam.ResetProjectionMatrix();
            if (Mathf.Abs(p.Shift) > 0.0001f) { Matrix4x4 m = cam.projectionMatrix; m.m12 = -2f * p.Shift; cam.projectionMatrix = m; }
        }

        /// <summary>A question card is up: frame this board. Call after the card is opened, for every card of a round.</summary>
        public static void Show(View v, WorldUi ui, WorldGame game) { Steam15Framer.Show(v, ui, game); }

        /// <summary>Give the camera back at once (something else is about to take it, as the airship's flight does).</summary>
        public static void Cancel() { Steam15Framer.Cancel(); }
    }

    /// <summary>Holds the follow camera while a board is framed and gives it back, easing, when the game is free again. Runs after the follow camera and the panel lens shift.</summary>
    [DefaultExecutionOrder(600)]
    public sealed class Steam15Framer : MonoBehaviour
    {
        static Steam15Framer s_I;
        const float BackSeconds = 0.35f, SnapOver = 12f;

        Steam15Frame.View _view; Steam15Frame.Pose _now, _from;
        WorldUi _ui; WorldGame _game; FollowCamera _follow; Camera _cam;
        float _baseFov, _cardTop, _back = -1f;
        bool _on;
        readonly System.Collections.Generic.List<Renderer> _hidden = new System.Collections.Generic.List<Renderer>();

        public static bool Active { get { return s_I != null && s_I._on; } }

        public static void Show(Steam15Frame.View v, WorldUi ui, WorldGame game)
        {
            if (ui == null || game == null || game.Cam == null || game.Follow == null) return;
            float top = ui.CardTopViewport();
            if (top <= 0f) return;
            if (s_I == null) s_I = new GameObject("Steam15Framer").AddComponent<Steam15Framer>();
            Steam15Framer f = s_I;
            f._view = v; f._ui = ui; f._cardTop = top; f._back = -1f;
            if (f._on) return;
            if (game.Follow.frozen) return;   // something else drives the camera now
            f._game = game; f._follow = game.Follow; f._cam = game.Cam; f._baseFov = f._cam.fieldOfView;
            f._now = new Steam15Frame.Pose { Pos = f._cam.transform.position, Rot = f._cam.transform.rotation, Fov = f._baseFov, Shift = 0f };
            f._follow.frozen = true; f._on = true;
            if (Steam15Frame.HideHer) { f.Hide(game.Player != null ? game.Player.transform : null); f.Hide(game.Dog != null ? game.Dog.transform : null); }
            if (GameSettings.ReducedMotion || Vector3.Distance(f._now.Pos, v.Centre) > SnapOver + v.MaxDist) f._now = f.Want();
            Steam15Frame.Apply(f._cam, f._now);
            Debug.Log("S15_FRAME on fov=" + f.Want().Fov.ToString("F0", System.Globalization.CultureInfo.InvariantCulture));
        }

        public static void Cancel() { if (s_I != null) s_I.End(); }

        Steam15Frame.Pose Want() { return Steam15Frame.Solve(_view, _cam.aspect, _baseFov, _cardTop); }

        void Hide(Transform who)
        {
            if (who == null) return;
            foreach (Renderer r in who.GetComponentsInChildren<Renderer>()) if (r.enabled) { r.enabled = false; _hidden.Add(r); }
        }

        void Unhide()
        {
            foreach (Renderer r in _hidden) if (r != null) r.enabled = true;
            _hidden.Clear();
        }

        void LateUpdate()
        {
            if (!_on) return;
            if (_cam == null || _follow == null || _game == null) { End(); return; }
            if (_back < 0f && _game.IsFree) { _back = 0f; _from = _now; Unhide(); }
            if (_back < 0f)
            {
                float top = _ui != null ? _ui.CardTopViewport() : 0f; if (top > 0f) _cardTop = top;
                Steam15Frame.Pose w = Want();
                float k = GameSettings.ReducedMotion ? 1f : 1f - Mathf.Exp(-7f * Time.unscaledDeltaTime);
                _now = Mix(_now, w, k);
            }
            else
            {
                _back += GameSettings.ReducedMotion ? 1f : Time.unscaledDeltaTime / BackSeconds;
                if (_back >= 1f) { End(); return; }
                var home = new Steam15Frame.Pose { Pos = _follow.FollowPosition, Rot = _follow.FollowRotation, Fov = _baseFov, Shift = 0f };
                _now = Mix(_from, home, Mathf.SmoothStep(0f, 1f, _back));
            }
            Steam15Frame.Apply(_cam, _now);
        }

        static Steam15Frame.Pose Mix(Steam15Frame.Pose a, Steam15Frame.Pose b, float k)
        {
            return new Steam15Frame.Pose { Pos = Vector3.Lerp(a.Pos, b.Pos, k), Rot = Quaternion.Slerp(a.Rot, b.Rot, k), Fov = Mathf.Lerp(a.Fov, b.Fov, k), Shift = Mathf.Lerp(a.Shift, b.Shift, k) };
        }

        void End()
        {
            if (!_on) return;
            _on = false; _back = -1f;
            Unhide();
            if (_cam != null) { _cam.ResetProjectionMatrix(); _cam.fieldOfView = _baseFov; }
            if (_follow != null) { _follow.ResetVelocity(); _follow.frozen = false; if (_cam != null) _cam.transform.SetPositionAndRotation(_follow.FollowPosition, _follow.FollowRotation); }
            Debug.Log("S15_FRAME off");
        }

        void OnDestroy() { End(); if (s_I == this) s_I = null; }
    }
}
