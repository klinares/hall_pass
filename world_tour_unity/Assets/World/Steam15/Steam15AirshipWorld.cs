using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Scripting;
using WorldTour.Game.Prefs;
using WorldTour.World.Gameplay;

namespace WorldTour.World.Steam15
{
    /// <summary>
    /// STEAM15M4: the chart board and the airship of the Airship Run, built at run time from our own meshes (no CreatePrimitive, no collider class, nothing in the scene bundle) on the dock deck of Brasswick, beside the mooring mast:
    /// a standing chart board facing west (a 10 by 10 grid with the numbers 0 to 10 along both edges, a compass rose with an N, and pooled markers and route bars that show each question's own map), and the airship moored just off the east edge of the deck (an envelope, a gondola, fins, a propeller, two flags).
    /// Parts are static meshes tinted by a property block on the one plain material; on Lite the propeller does not spin and the brass tokens do not turn: the airship itself is one moving transform. <see cref="Steam15AirshipFlight"/> flies it.
    /// </summary>
    public sealed class Steam15AirshipWorld
    {
        /// <summary>Where the board's centre may stand on the deck (the first one whose standing place 1.8 m west of it is standable on the walk mask is used).</summary>
        public static readonly Vector2[] BoardSpots = { new Vector2(54.4f, 54.0f), new Vector2(54.4f, 51.5f), new Vector2(54.4f, 48.0f), new Vector2(54.0f, 45.0f) };
        public const float Reach = 1.8f, Cell = 0.2f, GridX = -1.0f, GridY = 0.95f;
        public const int MaxMarks = 6, MaxBars = 12;

        public Transform Root, Board, Ship, Propeller;
        public Vector3 BoardPos;
        public Steam15AirshipFlight Flight;
        public readonly List<Transform> Tokens = new List<Transform>();
        readonly List<Transform> _marks = new List<Transform>(), _bars = new List<Transform>();
        readonly List<Mesh> _own = new List<Mesh>();
        Steam15ActKit _kit;
        public int ShownMarks { get; private set; }
        public int ShownBars { get; private set; }

        public static Color ColorOf(string name)
        {
            switch (name) { case "red": return Steam15ActKit.Red; case "blue": return Steam15ActKit.Blue; case "green": return Steam15ActKit.Green; case "yellow": return Steam15ActKit.Gold; default: return Steam15ActKit.White; }
        }

        /// <summary>The local position of a grid point on the board (the board's own plane: x runs south = to the reader's right, y up).</summary>
        public static Vector3 GridLocal(float gx, float gy, float z) { return new Vector3(GridX + gx * Cell, GridY + gy * Cell, z); }

        public static Steam15AirshipWorld Build(Transform parent, Material plain, Steam15Place place)
        {
            var w = new Steam15AirshipWorld { _kit = new Steam15ActKit(plain) };
            var root = new GameObject("Steam15AirshipWorks").transform; root.SetParent(parent, false); w.Root = root;
            Vector2 spot = BoardSpots[0]; bool found = place == null;
            if (place != null)
                foreach (Vector2 s in BoardSpots)
                    if (place.IsStandable(new Vector3(s.x - Reach, 0f, s.y), 0.5f) && place.IsStandable(new Vector3(s.x, 0f, s.y), 0.1f)) { spot = s; found = true; break; }
            if (!found) { Object.Destroy(root.gameObject); return null; }
            Vector3 p = new Vector3(spot.x, 0f, spot.y); p.y = place != null ? place.GroundAt(p) : 5f; w.BoardPos = p;
            Steam15ActKit k = w._kit;
            // the chart board: the group faces west, its local -z side is the front (the reader's side), local +x runs south (to the reader's right)
            var g = new GameObject("ChartBoard").transform; g.SetParent(root, false); g.position = p; g.rotation = Quaternion.Euler(0f, 90f, 0f); w.Board = g;
            k.Cube(g, "PostL", new Vector3(-1.3f, 1.65f, 0.12f), new Vector3(0.14f, 3.3f, 0.14f), Steam15ActKit.Iron);
            k.Cube(g, "PostR", new Vector3(1.3f, 1.65f, 0.12f), new Vector3(0.14f, 3.3f, 0.14f), Steam15ActKit.Iron);
            k.Cube(g, "Panel", new Vector3(0f, 1.95f, 0.04f), new Vector3(2.7f, 2.65f, 0.08f), Steam15ActKit.DarkWood);
            k.Cube(g, "Paper", new Vector3(0f, 1.95f, 0.0f), new Vector3(2.5f, 2.5f, 0.02f), Steam15ActKit.Cream);
            k.Cube(g, "TopRim", new Vector3(0f, 3.35f, 0.08f), new Vector3(2.9f, 0.1f, 0.22f), Steam15ActKit.Brass);
            // the grid: eleven lines each way, one combined mesh; then the numbers 0 to 10 along the bottom and the left edge
            Mesh grid = w.GridMesh(); k.Part(g, "Grid", grid, new Vector3(GridX + 10 * Cell * 0.5f, GridY + 10 * Cell * 0.5f, -0.012f), Vector3.one, Steam15ActKit.Iron);
            for (int n = 0; n <= 10; n++)
            {
                k.Part(g, "X" + n, Steam15ActKit.Number(n), GridLocal(n, 0f, -0.02f) + new Vector3(0f, -0.15f, 0f), new Vector3(0.11f, 0.14f, 1f), Steam15ActKit.Wine);
                k.Part(g, "Y" + n, Steam15ActKit.Number(n), GridLocal(0f, n, -0.02f) + new Vector3(-0.14f, 0f, 0f), new Vector3(0.11f, 0.14f, 1f), Steam15ActKit.Wine);   // BUILD25: "10" clear of the paper edge; a little shorter so the stacked numbers stand apart
            }
            // the compass rose (top right): a north arrow and an N made of three bars
            Vector3 rose = new Vector3(1.05f, 3.0f, -0.03f);
            k.Cube(g, "RoseShaft", rose + new Vector3(0f, -0.08f, 0f), new Vector3(0.04f, 0.36f, 0.02f), Steam15ActKit.Red);
            var head = k.Cube(g, "RoseHead", rose + new Vector3(0f, 0.12f, 0f), new Vector3(0.12f, 0.12f, 0.02f), Steam15ActKit.Red); head.localRotation = Quaternion.Euler(0f, 0f, 45f);
            k.Cube(g, "NL", rose + new Vector3(-0.07f, -0.34f, 0f), new Vector3(0.03f, 0.16f, 0.02f), Steam15ActKit.Iron);
            k.Cube(g, "NR", rose + new Vector3(0.07f, -0.34f, 0f), new Vector3(0.03f, 0.16f, 0.02f), Steam15ActKit.Iron);
            k.Cube(g, "ND", rose + new Vector3(0f, -0.34f, 0f), new Vector3(0.03f, 0.2f, 0.02f), Steam15ActKit.Iron).localRotation = Quaternion.Euler(0f, 0f, 30f);
            // the pooled markers (little brass-rimmed cubes) and route bars
            for (int i = 0; i < MaxMarks; i++) { var m = k.Cube(g, "Mark" + i, Vector3.zero, new Vector3(0.16f, 0.16f, 0.05f), Steam15ActKit.Red); m.gameObject.SetActive(false); w._marks.Add(m); }
            for (int i = 0; i < MaxBars; i++) { var b = k.Cube(g, "Bar" + i, Vector3.zero, new Vector3(0.05f, 0.05f, 0.03f), Steam15ActKit.Gold); b.gameObject.SetActive(false); w._bars.Add(b); }
            foreach (float lz in new[] { -1.3f, 0f, 1.3f }) { var o = new GameObject("Block"); o.transform.SetParent(g, false); o.transform.localPosition = new Vector3(lz, 0f, 0f); o.AddComponent<Obstacle>().radius = 0.5f; }
            // the airship at its mooring (the first point of the loop)
            Vector3 f0; Vector3 p0 = Steam15AirshipPath.Ship(0f, 0f, out f0);
            var ship = new GameObject("Airship").transform; ship.SetParent(root, false); ship.position = p0; ship.rotation = Quaternion.LookRotation(f0, Vector3.up); w.Ship = ship;
            var env = k.Part(ship, "Envelope", Steam15ActKit.Sphere(), new Vector3(0f, 0f, 0f), new Vector3(2.6f, 2.2f, 6.2f), Steam15ActKit.Cream);
            k.Part(ship, "Band", Steam15ActKit.Sphere(), new Vector3(0f, 0f, 0.4f), new Vector3(2.66f, 2.26f, 1.0f), Steam15ActKit.Wine);
            k.Cube(ship, "Gondola", new Vector3(0f, -1.7f, 0.1f), new Vector3(0.9f, 0.6f, 2.0f), Steam15ActKit.DarkWood);
            k.Cube(ship, "GondolaTrim", new Vector3(0f, -1.38f, 0.1f), new Vector3(1.0f, 0.08f, 2.1f), Steam15ActKit.Brass);
            foreach (float sx in new[] { -0.4f, 0.4f }) foreach (float sz in new[] { -0.7f, 0.9f }) k.Cube(ship, "Rope", new Vector3(sx * 0.9f, -1.15f, sz), new Vector3(0.03f, 0.9f, 0.03f), Steam15ActKit.Iron);
            k.Cube(ship, "FinUp", new Vector3(0f, 0.55f, -2.7f), new Vector3(0.1f, 1.1f, 1.0f), Steam15ActKit.Wine);
            k.Cube(ship, "FinSide", new Vector3(0f, 0f, -2.7f), new Vector3(2.3f, 0.1f, 1.0f), Steam15ActKit.Wine);
            var prop = new GameObject("Propeller").transform; prop.SetParent(ship, false); prop.localPosition = new Vector3(0f, -1.7f, -1.05f); w.Propeller = prop;
            k.Cube(prop, "BladeA", Vector3.zero, new Vector3(0.9f, 0.1f, 0.03f), Steam15ActKit.Brass); k.Cube(prop, "BladeB", Vector3.zero, new Vector3(0.1f, 0.9f, 0.03f), Steam15ActKit.Brass);
            k.Cube(ship, "Flag", new Vector3(0f, 1.3f, 2.4f), new Vector3(0.04f, 0.5f, 0.7f), Steam15ActKit.Red);
            // the brass tokens along the loop: flat gold discs standing across the path; the lane (-1, 0, 1) is the offset to the right of the path
            for (int i = 0; i < Steam15AirshipPath.TokenAt.Length; i++)
            {
                Vector3 tf; Vector3 tp = Steam15AirshipPath.Ship(Steam15AirshipPath.TokenS(i), Steam15AirshipPath.TokenLat(i), out tf);
                var t = k.Rod(root, "Token" + i, tp, new Vector3(1.1f, 1.1f, 0.14f), Steam15ActKit.Gold); t.rotation = Quaternion.LookRotation(tf, Vector3.up);
                var hub = k.Rod(t, "Hub", new Vector3(0f, 0f, -0.55f), new Vector3(0.45f, 0.45f, 0.4f), Steam15ActKit.Brass);
                t.gameObject.SetActive(false); w.Tokens.Add(t);
            }
            var fgo = new GameObject("Flight"); fgo.transform.SetParent(root, false); w.Flight = fgo.AddComponent<Steam15AirshipFlight>(); w.Flight.Setup(w);
            w.ShowQuestion(null);
            return w;
        }

        /// <summary>11 vertical and 11 horizontal thin bars as one mesh centred on the origin (a 10 by 10 grid of 0.2 m squares); freed with the world.</summary>
        Mesh GridMesh()
        {
            Mesh cube = Steam15GearMeshes.Cube(); var ci = new List<CombineInstance>(); float size = 10 * Cell;
            for (int i = 0; i <= 10; i++)
            {
                float o = -size * 0.5f + i * Cell;
                ci.Add(new CombineInstance { mesh = cube, transform = Matrix4x4.TRS(new Vector3(o, 0f, 0f), Quaternion.identity, new Vector3(0.012f, size + 0.012f, 0.01f)) });
                ci.Add(new CombineInstance { mesh = cube, transform = Matrix4x4.TRS(new Vector3(0f, o, 0f), Quaternion.identity, new Vector3(size + 0.012f, 0.012f, 0.01f)) });
            }
            var m = new Mesh { name = "Steam15Airship_Grid" }; m.CombineMeshes(ci.ToArray(), true, true); m.RecalculateBounds(); _own.Add(m); return m;
        }

        public void FreeMeshes() { foreach (Mesh m in _own) if (m != null) { if (Application.isPlaying) Object.Destroy(m); else Object.DestroyImmediate(m); } _own.Clear(); }

        /// <summary>Puts the question's own map on the board: its markers (in their colours) and its routes (gold, and sky blue for a second one); null clears the board.</summary>
        public void ShowQuestion(ActQuestion q, bool answered = false)
        {
            foreach (Transform m in _marks) m.gameObject.SetActive(false); foreach (Transform b in _bars) b.gameObject.SetActive(false);
            ShownMarks = 0; ShownBars = 0; if (q == null) return;
            List<ChartMark> marks = Steam15AirshipMath.Marks(q, answered);
            foreach (ChartMark cm in marks)
            {
                if (ShownMarks >= MaxMarks) break; Transform t = _marks[ShownMarks++]; t.gameObject.SetActive(true); t.localPosition = GridLocal(cm.X, cm.Y, -0.035f); _kit.Tint(t, ColorOf(cm.Color));
            }
            List<List<int[]>> routes = Steam15AirshipMath.Routes(q);
            for (int r = 0; r < routes.Count; r++)
            {
                Color c = r == 0 ? Steam15ActKit.Gold : Steam15ActKit.Sky; float zo = -0.03f - r * 0.004f;
                for (int i = 1; i < routes[r].Count; i++)
                {
                    if (ShownBars >= MaxBars) break; int[] a = routes[r][i - 1], b = routes[r][i];
                    Transform t = _bars[ShownBars++]; t.gameObject.SetActive(true);
                    Vector3 pa = GridLocal(a[0], a[1], zo), pb = GridLocal(b[0], b[1], zo); t.localPosition = (pa + pb) * 0.5f + (r == 0 ? new Vector3(0f, 0.012f, 0f) : new Vector3(0f, -0.012f, 0f));
                    if (Steam15AirshipMath.MatchCard && routes.Count > 1) t.localPosition += new Vector3(r == 0 ? 0.026f : -0.026f, r == 0 ? 0.014f : -0.014f, 0f);   // ART-G: a leg both routes share shows both colours (BUILD25: side by side at full width)
                    t.localScale = new Vector3(Mathf.Abs(pb.x - pa.x) + 0.05f, Mathf.Abs(pb.y - pa.y) + 0.05f, 0.03f); _kit.Tint(t, c);
                }
                if (routes[r].Count > 0 && ShownMarks < MaxMarks) { }   // the route's start is simply the first bar's end: no marker needed
            }
        }

        public void Destroy() { FreeMeshes(); if (Root != null) Object.Destroy(Root.gameObject); Root = null; }
    }

    /// <summary>
    /// STEAM15M4: the flight. She does not walk: the airship leaves its mooring and flies the loop of <see cref="Steam15AirshipPath"/> (50 seconds calm, 40 timed) at a steady speed; she steers it left and right (a and d, the arrow keys, or a press on the left or right part of the screen) across three lanes to collect 8 brass tokens.
    /// The camera rides behind the airship (the game's follow camera is held, as the Boutique game does, and put back afterwards). No fail state: tokens missed are just missed; escape lands early. On Lite the propeller and the tokens stand still. One moving transform.
    /// </summary>
    [Preserve]
    public sealed class Steam15AirshipFlight : MonoBehaviour
    {
        Steam15AirshipWorld _w; System.Action<int> _done;
        public bool Flying { get; private set; }
        public float S, Lat, Speed, Warp = 1f, Steering;
        public int Tokens { get; private set; }
        public bool Auto, Calm;
        public bool[] Collected = new bool[Steam15AirshipPath.TokenAt.Length];
        float _t0, _duration; int _inject; bool _camHeld; Vector3 _camPos; Quaternion _camRot; bool _camInit;
        FollowCamera _follow; WorldUi _ui; WorldGame _game; float _prop, _spin;
        System.Func<int, int, string> _hud;
        public int Total { get { return Steam15AirshipPath.TokenAt.Length; } }
        public int Injected { get { return _inject; } }

        public void Setup(Steam15AirshipWorld w) { _w = w; }

        public void InjectSteer(int dir) { _inject = Mathf.Clamp(dir, -1, 1); }

        /// <summary>Starts a flight: <paramref name="hud"/> gives the line shown while flying (tokens so far, tokens in all); <paramref name="done"/> is called with the tokens collected when the loop is finished or she lands early.</summary>
        public void Begin(bool calm, System.Func<int, int, string> hud, System.Action<int> done)
        {
            _game = WorldGame.Instance; _ui = FindFirstObjectByType<WorldUi>(); _follow = _game != null ? _game.Follow : null;
            Calm = calm; _hud = hud; _done = done; Tokens = 0; S = 0f; Lat = 0f; Steering = 0f; Flying = true; _t0 = Time.realtimeSinceStartup; _camInit = false;
            _duration = calm ? 50f : 40f; Speed = Steam15AirshipPath.Length / _duration;
            for (int i = 0; i < Collected.Length; i++) { Collected[i] = false; _w.Tokens[i].gameObject.SetActive(true); }
            _spin = (LiteLevel.On || GameSettings.ReducedMotion) ? 0f : 90f;
            if (_follow != null) { _follow.frozen = true; _camHeld = true; }
            Debug.Log("S15A_FLIGHT_START calm=" + (calm ? 1 : 0) + " length=" + Steam15AirshipPath.Length.ToString("F0", System.Globalization.CultureInfo.InvariantCulture) + " duration=" + _duration + " tokens=" + Total);
            Place();
        }

        void Place()
        {
            Vector3 f; Vector3 p = Steam15AirshipPath.Ship(S, Lat, out f);
            Quaternion roll = Quaternion.AngleAxis(-Steering * 12f, f);
            _w.Ship.position = p; _w.Ship.rotation = roll * Quaternion.LookRotation(f, Vector3.up);
        }

        void Update()
        {
            if (!Flying) return;
            float dt = Time.unscaledDeltaTime * Warp;
            float dir = _inject;
            var kb = Keyboard.current;
            if (kb != null) { if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) dir -= 1f; if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) dir += 1f; if (kb.escapeKey.wasPressedThisFrame) { Finish(); return; } }
            var ms = Mouse.current;
            if (ms != null && ms.leftButton.isPressed) { float x = ms.position.ReadValue().x / Mathf.Max(1f, Screen.width); if (x < 0.33f) dir -= 1f; else if (x > 0.67f) dir += 1f; }
            if (WorldTour.Game.Ui.TouchPoint.FlightOn) dir += WorldTour.Game.Ui.TouchPoint.HeldSide(Screen.width);   // RK1: a held finger steers too
            dir = Mathf.Clamp(dir, -1f, 1f);
            // small steps (at most 0.04 s of flight each), so a slow frame or the test's time warp never jumps over a token
            float left = dt;
            while (left > 0f && Flying)
            {
                float h = Mathf.Min(left, 0.04f); left -= h;
                if (Auto) { float target = Steam15AirshipPath.AutoTarget(S, Collected); float old = Lat; Lat = Steam15AirshipPath.Steer(Lat, target, h); Steering = Mathf.Clamp((Lat - old) / Mathf.Max(0.0001f, h) / Steam15AirshipPath.SteerSpeed, -1f, 1f); }
                else { Lat = Steam15AirshipPath.SteerKey(Lat, dir, h); Steering = Mathf.MoveTowards(Steering, dir, 4f * h); }
                S += Speed * h;
                for (int i = 0; i < Collected.Length; i++)
                    if (!Collected[i] && Steam15AirshipPath.Hit(S, Lat, i, Calm)) { Collected[i] = true; Tokens++; WorldTour.Game.Audio.Snd.Play("brass.token"); _w.Tokens[i].gameObject.SetActive(false); Debug.Log("S15A_TOKEN n=" + Tokens + " i=" + i); }
                if (S >= Steam15AirshipPath.Length) { S = Steam15AirshipPath.Length; break; }
            }
            Place();
            if (_w.Propeller != null && _spin > 0f) { _prop += _spin * 8f * dt; _w.Propeller.localRotation = Quaternion.Euler(0f, 0f, _prop); }
            if (_spin > 0f) foreach (Transform t in _w.Tokens) if (t != null && t.gameObject.activeSelf) t.Rotate(0f, 0f, _spin * dt, Space.Self);
            if (_ui != null && _hud != null)
            {
                string line = _hud(Tokens, Total) + (S < 6f ? "\n" + _hudHint : "");
                _ui.SetPin("s15a_hud", line, new Vector2(Screen.width * 0.5f, Screen.height - 90f), true);
            }
            if (S >= Steam15AirshipPath.Length) Finish();
        }

        string _hudHint = "";
        public void SetHint(string hint) { _hudHint = hint ?? ""; }

        void LateUpdate()
        {
            if (!Flying || _game == null || _game.Cam == null) return;
            Vector3 f = _w.Ship.forward; f.y = 0f; f = f.sqrMagnitude < 1e-6f ? Vector3.forward : f.normalized;
            Vector3 target = _w.Ship.position - f * 13f + Vector3.up * 5.5f;
            Quaternion look = Quaternion.LookRotation((_w.Ship.position + f * 6f) - target, Vector3.up);
            float k = _camInit ? Mathf.Clamp01(5f * Time.unscaledDeltaTime) : 1f;
            _camPos = _camInit ? Vector3.Lerp(_camPos, target, k) : target; _camRot = _camInit ? Quaternion.Slerp(_camRot, look, k) : look; _camInit = true;
            _game.Cam.transform.SetPositionAndRotation(_camPos, _camRot);
        }

        /// <summary>The flight is over (the loop is done, or she landed early): the airship goes back to its mooring, the camera is given back and the callback runs.</summary>
        public void Finish()
        {
            if (!Flying) return;
            Flying = false; S = 0f; Lat = 0f; Steering = 0f; Place(); ReleaseCamera(); WorldTour.Game.Audio.Snd.Loop("brass.propeller", false);
            if (_ui != null) _ui.SetPin("s15a_hud", "", Vector2.zero, false);
            foreach (Transform t in _w.Tokens) if (t != null) t.gameObject.SetActive(false);
            Debug.Log("S15A_FLIGHT_END tokens=" + Tokens + " seconds=" + (Time.realtimeSinceStartup - _t0).ToString("F1", System.Globalization.CultureInfo.InvariantCulture));
            var cb = _done; _done = null; if (cb != null) cb(Tokens);
        }

        void ReleaseCamera()
        {
            if (_camHeld && _follow != null) { _follow.ResetVelocity(); _follow.frozen = false; }
            _camHeld = false;
        }

        void OnDestroy() { if (Flying) { Flying = false; ReleaseCamera(); if (_ui != null) _ui.SetPin("s15a_hud", "", Vector2.zero, false); } }
    }
}
