using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace WorldTour.World
{
    /// <summary>LOOK1: the pure part of the mouse look (no scene, no input devices), so edit-mode tests can pin it.</summary>
    public static class LookMath
    {
        public struct Limits
        {
            public float Yaw;                  // degrees each way; 180 = all the way round
            public float PitchDown, PitchUp;   // degrees from the standard view (up = the lens rises)
            public float ZoomIn, ZoomOut;      // share of the standard lens distance
            public bool Full { get { return Yaw >= 179.5f; } }
        }

        /// <summary>How far she may turn the view in a place. A place not listed gets the narrow arc (never show an unbuilt side).</summary>
        public static Limits LimitsFor(string place, bool lite)
        {
            var l = new Limits { Yaw = 35f, PitchDown = 10f, PitchUp = 15f, ZoomIn = 0.7f, ZoomOut = 1.1f };
            if (string.IsNullOrEmpty(place)) return l;
            bool town = place == "Hub12" || place == "Steam15";
            if (town) l = new Limits { Yaw = 180f, PitchDown = 14f, PitchUp = 22f, ZoomIn = 0.6f, ZoomOut = lite ? 1.2f : 1.35f };
            else if (place.StartsWith("Place_", System.StringComparison.Ordinal) || place.StartsWith("Street125_", System.StringComparison.Ordinal))
            {
                l = new Limits { Yaw = 180f, PitchDown = 10f, PitchUp = 18f, ZoomIn = 0.65f, ZoomOut = lite ? 1.1f : 1.25f };   // BUILD36: all the way round
            }
            else if (place == "Dog16") l.Yaw = 35f;
            return l;
        }

        /// <summary>True for a place with walls on three sides and the camera side open (shops, home, cafe): its wall map is cut to the walls, not the ceiling.</summary>
        public static bool IsRoom(string place) { return place != null && (place.StartsWith("Interior", System.StringComparison.Ordinal) || place.StartsWith("Home", System.StringComparison.Ordinal)); }

        /// <summary>The width of the last stretch of an arc in which a drag gets heavier (the soft stop).</summary>
        public const float SoftBand = 12f;

        /// <summary>Adds a drag to a turn inside +-limit. Near the limit an outward drag counts for less; a drag back counts fully. A full turn has no stop.</summary>
        public static float SoftAdd(float yaw, float delta, float limit)
        {
            if (limit >= 179.5f) return yaw + delta;
            bool outward = delta * yaw > 0f || yaw == 0f;
            if (outward)
            {
                float left = limit - Mathf.Abs(yaw);
                if (left < SoftBand) delta *= Mathf.Clamp(left / SoftBand, 0.2f, 1f);
            }
            return Mathf.Clamp(yaw + delta, -limit, limit);
        }

        /// <summary>The same angle in (-180, 180].</summary>
        public static float Wrap(float a)
        {
            a = Mathf.Repeat(a, 360f);
            return a > 180f ? a - 360f : a;
        }

        /// <summary>Keys and the joystick are "away from the camera / left / right on the screen": the key vector turned by the view's turn. At 0 it is exactly the old world-axis direction.</summary>
        public static Vector3 Turn(Vector2 key, float yaw)
        {
            Vector3 v = new Vector3(key.x, 0f, key.y).normalized;
            return About(v, yaw);
        }

        /// <summary>A flat vector turned about the up axis, degrees (what Quaternion.Euler(0, a, 0) * v does; plain maths, so it runs anywhere).</summary>
        static Vector3 About(Vector3 v, float a)
        {
            if (a == 0f) return v;
            float c = Mathf.Cos(a * Mathf.Deg2Rad), s = Mathf.Sin(a * Mathf.Deg2Rad);
            return new Vector3(v.x * c + v.z * s, v.y, v.z * c - v.x * s);
        }

        /// <summary>The camera's right vector as it would be in the standard view (battles place the gremlin beside her as seen after the view has come back).</summary>
        public static Vector3 Unturn(Vector3 right, float yaw) { return About(right, -yaw); }

        public const float MinElev = 12f, MaxElev = 58f;

        /// <summary>The lens offset from the focus for a standard offset turned by yaw, tilted by pitch and scaled by zoom. With (0, 0, 1) it returns the standard offset.</summary>
        public static Vector3 Offset(Vector3 std, float yaw, float pitch, float zoom)
        {
            float hor = Mathf.Sqrt(std.x * std.x + std.z * std.z), r = std.magnitude;
            if (r < 0.01f) return std;
            float el0 = Mathf.Atan2(std.y, hor) * Mathf.Rad2Deg;
            float el = Mathf.Clamp(el0 + pitch, Mathf.Min(MinElev, el0), Mathf.Max(MaxElev, el0));
            float az = Mathf.Atan2(std.x, std.z) + yaw * Mathf.Deg2Rad;
            float ce = Mathf.Cos(el * Mathf.Deg2Rad);
            return new Vector3(Mathf.Sin(az) * ce, Mathf.Sin(el * Mathf.Deg2Rad), Mathf.Cos(az) * ce) * (r * zoom);
        }

        /// <summary>How far the view is from standard, 0 to 1: it reaches 1 within a few degrees, so a drag feels direct.</summary>
        public static float Weight(float yaw, float pitch, float zoom)
        {
            return Mathf.Clamp01(Mathf.Max(Mathf.Abs(yaw) / 4f, Mathf.Max(Mathf.Abs(pitch) / 4f, Mathf.Abs(Mathf.Log(Mathf.Max(0.05f, zoom))) / 0.05f)));
        }

        // ---------- the wall maps (measured by Cam360Builder, written as small files by export_grids.py) ----------
        public const uint GridMagic = 0x31474C57u;   // "WLG1"

        public static Cam360Set.VoxelGrid ReadGrid(byte[] bytes)
        {
            if (bytes == null || bytes.Length < 49) return null;
            using (var r = new BinaryReader(new MemoryStream(bytes)))
            {
                if (r.ReadUInt32() != GridMagic) return null;
                var g = new Cam360Set.VoxelGrid { x0 = r.ReadSingle(), z0 = r.ReadSingle(), cell = r.ReadSingle(), w = r.ReadInt32(), h = r.ReadInt32(), maxRadius = r.ReadSingle() };
                g.hasLimit = r.ReadByte() != 0;
                g.limitXZ = new Vector4(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                g.limitY = r.ReadSingle();
                if (g.w <= 0 || g.h <= 0 || g.w > 1024 || g.h > 1024 || bytes.Length - r.BaseStream.Position < 4L * g.w * g.h) return null;
                g.occ = new uint[g.w * g.h];
                System.Buffer.BlockCopy(bytes, (int)r.BaseStream.Position, g.occ, 0, 4 * g.w * g.h);
                return g;
            }
        }

        /// <summary>
        /// A measured map as the mouse look uses it. The standard view stands south of her, so the south edge of a place's box must never pull the lens in. In a room
        /// (three walls, a ceiling) only the lowest three layers count (up to 4 m): the standard lens looks in from over the ceiling line.
        /// </summary>
        public static void Adapt(Cam360Set.VoxelGrid g, string place)
        {
            if (g == null) return;
            g.scene = place;
            g.maxRadius = 0f;
            if (g.hasLimit) g.limitXZ = new Vector4(g.limitXZ.x, g.limitXZ.y, -1000f, g.limitXZ.w);
            g.limitY = 99f;
            if (IsRoom(place)) for (int i = 0; i < g.occ.Length; i++) g.occ[i] &= 7u;
        }

        /// <summary>A place made at run time with no measured map (cafe, dog club): only its side and back walls.</summary>
        public static Cam360Set.VoxelGrid Box(string place, float halfX, float back)
        {
            return new Cam360Set.VoxelGrid { scene = place, x0 = 0f, z0 = 0f, cell = 1f, w = 0, h = 0, occ = new uint[0], hasLimit = true, limitXZ = new Vector4(-halfX, halfX, -1000f, back), limitY = 99f };
        }
    }

    /// <summary>LOOK1: the view she has chosen, and when it goes back to the standard one. Pure.</summary>
    public sealed class LookState
    {
        public float Yaw, Pitch, Zoom = 1f;             // in use now
        public float WantYaw, WantPitch, WantZoom = 1f; // where it is going
        public bool HasSaved;
        float _sYaw, _sPitch, _sZoom = 1f, _vYaw, _vPitch, _vZoom;
        bool _suspended;
        string _place;
        public string Place { get { return _place ?? ""; } }

        /// <summary>A drag or the wheel: moves the wanted view inside the place's limits.</summary>
        public void Input(float dYaw, float dPitch, float dLogZoom, LookMath.Limits l)
        {
            if (_suspended) return;
            if (dYaw != 0f) WantYaw = LookMath.SoftAdd(WantYaw, dYaw, l.Yaw);
            WantPitch = Mathf.Clamp(WantPitch + dPitch, -l.PitchDown, l.PitchUp);
            if (dLogZoom != 0f) WantZoom = Mathf.Clamp(WantZoom * Mathf.Exp(dLogZoom), l.ZoomIn, l.ZoomOut);
        }

        /// <summary>The one gesture that puts the view back (double right click, Home key, two-finger tap).</summary>
        public void Home() { Normalise(); WantYaw = WantPitch = 0f; WantZoom = 1f; HasSaved = false; }

        public void Reset()
        {
            Yaw = Pitch = WantYaw = WantPitch = 0f; Zoom = WantZoom = 1f; _vYaw = _vPitch = _vZoom = 0f;
            HasSaved = false; _suspended = false;
        }

        /// <summary>Folds a turn of many circles back, so easing home goes the short way.</summary>
        void Normalise()
        {
            float w = LookMath.Wrap(WantYaw), shift = WantYaw - w;
            WantYaw = w; Yaw -= shift;
        }

        /// <summary>
        /// One frame. A new place: the standard view, nothing remembered. <paramref name="suspended"/> (a card, a board, a panel, a battle, decorating): the view eases to standard and
        /// comes back to hers when it ends. <paramref name="cut"/> (another script has the camera): standard at once, hers still remembered.
        /// </summary>
        public void Tick(float dt, string place, bool suspended, bool cut)
        {
            if (place != _place) { Reset(); _place = place; }
            if (suspended && !_suspended)
            {
                Normalise();
                if (WantYaw != 0f || WantPitch != 0f || WantZoom != 1f) { _sYaw = WantYaw; _sPitch = WantPitch; _sZoom = WantZoom; HasSaved = true; }
                WantYaw = WantPitch = 0f; WantZoom = 1f;
            }
            else if (!suspended && _suspended && HasSaved) { WantYaw = _sYaw; WantPitch = _sPitch; WantZoom = _sZoom; HasSaved = false; }
            _suspended = suspended;
            if (cut) { Yaw = Pitch = 0f; Zoom = 1f; _vYaw = _vPitch = _vZoom = 0f; return; }
            if (dt <= 0f) return;
            if (Mathf.Abs(WantYaw) > 720f) Normalise();
            bool home = WantYaw == 0f && WantPitch == 0f && WantZoom == 1f;
            float t = home ? 0.14f : 0.045f;   // easing back is calm, a drag is followed closely
            Yaw = Mathf.SmoothDamp(Yaw, WantYaw, ref _vYaw, t, 2000f, dt);
            Pitch = Mathf.SmoothDamp(Pitch, WantPitch, ref _vPitch, t, 1000f, dt);
            Zoom = Mathf.Exp(Mathf.SmoothDamp(Mathf.Log(Zoom), Mathf.Log(WantZoom), ref _vZoom, home ? 0.14f : 0.08f, 100f, dt));
            if (home && Mathf.Abs(Yaw) < 0.05f && Mathf.Abs(Pitch) < 0.05f && Mathf.Abs(Zoom - 1f) < 0.001f) { Yaw = Pitch = 0f; Zoom = 1f; _vYaw = _vPitch = _vZoom = 0f; }
        }

        /// <summary>True when the view differs from the standard one (the camera is left exactly as before when false).</summary>
        public bool Turned { get { return Yaw != 0f || Pitch != 0f || Zoom != 1f; } }
    }

    /// <summary>LOOK1: one mouse button at a time: a press that stays within a few pixels is a click (on release), a press that moves further is a drag. Pure.</summary>
    public sealed class MouseGesture
    {
        public const float DoubleSeconds = 0.5f, DoublePixels = 40f;
        int _button = -1;        // 0 left, 1 right, -1 none
        bool _drag, _canClick;
        Vector2 _start, _last;
        float _rightTime = -10f;
        Vector2 _rightPos;

        public bool Dragging { get { return _button >= 0 && _drag; } }
        public bool Held { get { return _button >= 0; } }

        public static float Threshold(float screenHeight) { return Mathf.Max(12f, screenHeight * 0.015f); }

        /// <summary>A button went down on the world (a press on a UI control is never given to this). <paramref name="canClick"/> false: it may turn the view but its release walks nowhere.</summary>
        public void Press(int button, Vector2 pos, bool canClick)
        {
            if (_button >= 0) return;
            _button = button; _drag = false; _canClick = canClick; _start = _last = pos;
        }

        /// <summary>The pointer while the button is down: the movement to turn by (zero until the drag begins, so the view never jumps).</summary>
        public Vector2 Move(Vector2 pos, float threshold)
        {
            if (_button < 0) return Vector2.zero;
            if (!_drag)
            {
                if ((pos - _start).sqrMagnitude <= threshold * threshold) return Vector2.zero;
                _drag = true; _last = pos;
                return Vector2.zero;
            }
            Vector2 d = pos - _last; _last = pos;
            return d;
        }

        /// <summary>The button came up. <paramref name="click"/>: a left click at <paramref name="at"/> (where it went down). <paramref name="doubleRight"/>: the second quick right click.</summary>
        public void Release(int button, float time, out bool click, out Vector2 at, out bool doubleRight)
        {
            click = false; doubleRight = false; at = _start;
            if (button != _button) return;
            if (!_drag)
            {
                if (button == 0) click = _canClick;
                else
                {
                    if (time - _rightTime <= DoubleSeconds && (_start - _rightPos).magnitude <= DoublePixels) { doubleRight = true; _rightTime = -10f; }
                    else { _rightTime = time; _rightPos = _start; }
                }
            }
            _button = -1; _drag = false;
        }

        /// <summary>A card opened or the camera was taken: whatever is held now does nothing more.</summary>
        public void Cancel() { _button = -1; _drag = false; }
    }

    /// <summary>LOOK1: the fingers that started on the world (the joystick and the action button keep their own). One finger: tap or turn. Two: pinch; a quick two-finger tap puts the view back. Pure.</summary>
    public sealed class TouchGesture
    {
        struct F { public Vector2 Start, Pos, Last; public float T0; public bool Drag, Multi, OnUi; }
        readonly Dictionary<int, F> _f = new Dictionary<int, F>();
        float _pinch;          // last distance between the two fingers
        bool _twoStill;        // two fingers are down and neither has moved
        float _twoT;
        public const float TwoTapSeconds = 0.45f;

        public int Count { get { return _f.Count; } }
        public bool Has(int id) { return _f.ContainsKey(id); }

        public void Down(int id, Vector2 pos, float time, bool onUi)
        {
            _f[id] = new F { Start = pos, Pos = pos, Last = pos, T0 = time, OnUi = onUi };
            if (_f.Count >= 2)
            {
                bool still = true;
                var keys = new List<int>(_f.Keys);
                foreach (int k in keys) { F f = _f[k]; if (f.Drag) still = false; f.Multi = true; _f[k] = f; }
                _twoStill = still && _f.Count == 2; _twoT = time; _pinch = 0f;
            }
        }

        /// <summary>A finger moved. Returns the movement to turn the view by (one dragging finger only; two fingers pinch).</summary>
        public Vector2 Move(int id, Vector2 pos, float threshold)
        {
            F f; if (!_f.TryGetValue(id, out f)) return Vector2.zero;
            f.Pos = pos;
            Vector2 d = Vector2.zero;
            if (!f.Drag)
            {
                if ((pos - f.Start).magnitude > threshold) { f.Drag = true; f.Last = pos; _twoStill = false; if (KeepStart) d = pos - f.Start; }
            }
            else { d = pos - f.Last; f.Last = pos; }
            _f[id] = f;
            return _f.Count == 1 && !f.Multi && !f.OnUi ? d : Vector2.zero;
        }

        /// <summary>BUILD37 (CAM37): the step that turns a press into a drag turns the view too, not just starts it (eight short swipes fell short of a full turn).</summary>
        public bool KeepStart;

        /// <summary>The change of the log of the lens distance from the pinch this frame (fingers apart = closer). Call once after the frame's moves.</summary>
        public float Pinch()
        {
            if (_f.Count != 2) { _pinch = 0f; return 0f; }
            var e = _f.Values.GetEnumerator();
            e.MoveNext(); Vector2 a = e.Current.Pos; e.MoveNext(); Vector2 b = e.Current.Pos;
            float d = (a - b).magnitude;
            float r = _pinch > 20f && d > 20f ? Mathf.Log(_pinch / d) : 0f;
            _pinch = d;
            return r;
        }

        /// <summary>A finger lifted. <paramref name="tap"/>: it was a tap on the world at <paramref name="at"/>. <paramref name="twoTap"/>: a two-finger tap ended.</summary>
        public void Up(int id, float time, out bool tap, out Vector2 at, out bool twoTap)
        {
            tap = false; twoTap = false; at = Vector2.zero;
            F f; if (!_f.TryGetValue(id, out f)) return;
            _f.Remove(id);
            at = f.Start;
            tap = !f.Drag && !f.Multi && !f.OnUi;
            if (_f.Count == 0 && _twoStill && time - _twoT <= TwoTapSeconds && !f.Drag) { twoTap = true; }
            if (_f.Count == 0) _twoStill = false;
            _pinch = 0f;
        }

        public void Cancel() { _f.Clear(); _twoStill = false; _pinch = 0f; }
    }
}
