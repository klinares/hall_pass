using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace WorldTour.World
{
    /// <summary>
    /// Friendly third-person view (phase 8.1 look pass): a fixed rotation, about 30 degrees down, tilted a little back up so she sits in
    /// the lower half of the frame and the fronts, awnings and sky above her read. The position glides after her and leans a short way
    /// into the direction she walks.
    /// Fix round 1: she must be visible everywhere. Every frame, any renderer (tree, sign, cart, awning, wall, crowd figure) that stands
    /// between the lens and her (a capsule around the lens-to-her lines, tested against cached bounds) is drawn shadows-only until the way is clear,
    /// and when the lens itself is inside a tall thing (a wall, a tree) the camera rises and backs off a little while it is.
    /// </summary>
    public class FollowCamera : MonoBehaviour
    {
        /// <summary>The dog's GameObject root name (the Riff prefab).</summary>
        public const string DogRootName = "Riff";

        public Transform target;
        [Tooltip("From her feet to the lens. Height over distance gives the pitch (6.6 / 11.4 = 30 degrees).")]
        public Vector3 offset = new Vector3(0, 6.6f, -11.4f);
        [Tooltip("Extra tilt back up, degrees, so the view reaches the sky and she sits below the middle.")]
        public float tiltUp = 7f;
        public float smoothTime = 0.32f;
        [Tooltip("How far the camera leans ahead of her while she walks, metres. Kept short: the lead pulls her toward the bottom edge.")]
        public float lead = 1.2f;
        [Tooltip("Phase 8.1: while true another script (the stage view) drives the camera and this one leaves it alone.")]
        public bool frozen;
        /// <summary>ART-G: a place with no wall map may shorten the follow offset (her position, offset) to keep the lens out of its walls. Not used with the orbit camera.</summary>
        public System.Func<Vector3, Vector3, Vector3> OffsetGuard;
        /// <summary>ART-G switch: on arrival in the hub the view is tilted a little up until she walks, so the hearts and coins pills do not cover the shop sign.</summary>
        public static bool ArrivalLift = true;
        public const float ArrivalDegrees = 1.1f;   // BUILD25: 2.2 cut the Christmas banner in half at the top edge; 1.1 leaves it out and the music shop sign still under the pills
        float _arrive; bool _arriveEnding;
        /// <summary>ART-H: the same lift in the cafe and the dog club (the hub's camera carried indoors): more tilt and the lens a little further into the room, so the front planter walls and the street leave the bottom of the view. Eases out as she walks.</summary>
        public static bool VenueArrival = true;
        public const float VenueArrivalDegrees = 4f, VenueArrivalNear = 0.925f;
        float _arriveFull = 1f, _arriveNear = 1f;
        /// <summary>ART-H: the arrival view of a place: degrees of extra tilt and the share of the lens distance. Hub: ART-G's tilt, same distance. No orbit camera anywhere.</summary>
        public static void ArrivalFor(string place, bool orbit, bool closeCamera, out float degrees, out float near)
        {
            degrees = 0f; near = 1f;
            if (orbit || string.IsNullOrEmpty(place)) return;
            if (ArrivalLift && place.StartsWith("Hub", System.StringComparison.Ordinal)) degrees = ArrivalDegrees;
            else if (VenueArrival && closeCamera && (place == "Rest20" || place == "Dog16")) { degrees = VenueArrivalDegrees; near = VenueArrivalNear; }
        }
        void SetArrival()
        {
            float near; ArrivalFor(_scene360, _c360, _c12, out _arrive, out near);
            _arriveNear = near; _arriveFull = Mathf.Max(0.01f, _arrive); _arriveEnding = false;
        }
        /// <summary>ART-H: the follow offset with the arrival's shorter distance, fading with the tilt.</summary>
        Vector3 Arrived(Vector3 o) { if (_arriveNear < 1f && _arrive > 0f && !Cam12Full) o.z *= Mathf.Lerp(1f, _arriveNear, _arrive / _arriveFull); return o; }
        Vector3 Guarded(Vector3 off) { return OffsetGuard != null && !_c360 && target != null ? OffsetGuard(target.position, off) : off; }
        [Tooltip("Radius of the clear tube between the lens and her, metres.")]
        public float clearRadius = 0.9f;
        [Tooltip("How much the lens rises (and 0.6 of it backs off) when it is inside something tall, metres.")]
        public float liftAmount = 2.6f;
        [Tooltip("Phase 12.2 (HUB12): off in a place whose props are merged into big meshes (the new neighborhood): there a whole park or row would vanish, not one prop.")]
        public bool fadeOccluders = true;
        [Tooltip("Phase 12.2 (HUB12b): when not empty, ONLY renderers whose own name or parent's name starts with one of these words fade (an entry \"tag:X\" matches the tag X). Empty = every candidate (the live places).")]
        public string[] fadeOnly = new string[0];
        [Tooltip("Phase 12.2 (HUB12b): with fadeOnly, a renderer wider or deeper than this (metres) never fades, so a whole building, the hill or a merged group cannot vanish.")]
        public float fadeMaxWidth = 12f;
        [Tooltip("Phase 12.2 (HUB12b): with fadeOnly, a renderer taller than this (metres) never fades.")]
        public float fadeMaxHeight = 16f;
        [Tooltip("Phase 12.2 (HUB12b): this place's own bank of transparent twins (Hub12: the town's Fade12_ materials, kept out of Resources so no other build carries them). Null = the shared bank in Resources.")]
        public FadeBank fadeBank;
        [Tooltip("Phase 12.2 (FIX12): also fade a prop she stands UNDER (a gazebo roof, an awning, a tree crown over her head), which the lens-to-her test skips because its box holds her. Off = the live behaviour.")]
        public bool fadeWhenUnder;
        [Tooltip("Phase 12.3 (HILL12): renderers whose name starts with one of these lose their shadow too while they are faded away (the gazebo's roof shadow lay over her) and fade over 0.6 s. Empty = the shadows stay, as in every other place.")]
        public string[] fadeShadowAway = new string[0];

        Vector3 vel, leadVel, leadNow;
        PlayerController _pc;
        float _lift, _liftVel, _liftHold;

        /// <summary>One renderer the camera keeps clear of her. Kept between rescans (a class, found again by renderer), so a rescan never resets a fade or a hold.</summary>
        sealed class Item
        {
            public Renderer R;
            public Bounds B;
            public OccluderFade Fade;
            public bool Hidden;      // the line to her is blocked by this one
            public float Since = -999f;   // when Hidden last changed
            public int Order;        // when it was first seen: the list keeps this order between rescans, so the attached indices stay valid
            public int[] Attached;   // indices of the thin pieces (windows, posters, stripes) fixed to this one; null until first needed
            public bool Whole;       // ART-J: a piece of the Christmas tree
        }
        /// <summary>ART-J: the Christmas tree faded its body and left the ornaments hanging in the air (each piece was tested by itself). Now all pieces go together. Off: false.</summary>
        public static bool TreeFadesWhole = true;
        public static bool InTree(string name) { return name.StartsWith("Fade12_XmasTree_", System.StringComparison.Ordinal); }
        bool[] _mark = new bool[0];
        readonly Dictionary<Renderer, bool> _paneLike = new Dictionary<Renderer, bool>();   // CAM360I: renderer -> is it a shop pane or a Christmas cap (decided once; Renderer.name allocates a string on every read)
        bool PaneLike(Renderer r)
        {
            bool v;
            if (_paneLike.TryGetValue(r, out v)) return v;
            string n = r.name;
            v = n.EndsWith("_glass_shop", System.StringComparison.Ordinal) || n.StartsWith("Fade12_Xmas_", System.StringComparison.Ordinal);
            _paneLike[r] = v;
            return v;
        }
        int[] _pane = new int[0];   // CAM360C: for each item, the item of its shop-window pane (name + "_glass_shop") or -1: the pane fades with its building, so no bare tan quads are left (only with the orbit camera on)
        readonly Dictionary<string, int> _paneIdx = new Dictionary<string, int>();
        readonly List<Item> _items = new List<Item>();
        readonly Dictionary<Renderer, Item> _byRenderer = new Dictionary<Renderer, Item>();
        FadeBank _bank;
        int _nextOrder;
        // reused by every rescan, so a scan allocates only what Unity's own FindObjects hands back (less to collect, fewer stalls)
        readonly HashSet<Renderer> _seen = new HashSet<Renderer>();
        readonly List<Item> _fresh = new List<Item>();
        readonly List<Renderer> _drop = new List<Renderer>();
        float _nextScan = -1f;
        int _hiddenCount;
        bool _resnap;   // after ResetFades: the next test snaps every fade straight to its state (no fade in or out)
        /// <summary>Seconds between looks at the scene for new or moved props. A scan walks every renderer, so it is not done often; the fades never depend on it.</summary>
        const float RescanSeconds = 3f;
        /// <summary>A prop that has just hidden (or come back) stays that way at least this long, so nothing at the edge of the test can flicker.</summary>
        const float HoldSeconds = 0.6f;

        public float AlphaOf(Renderer r) { Item it; return r != null && _byRenderer.TryGetValue(r, out it) && it.Fade != null ? it.Fade.Alpha : 1f; }   // ART-K: SignFollow
        /// <summary>How many things are drawn shadows-only right now (tests and the status line).</summary>
        public int HiddenCount { get { return _hiddenCount; } }
        /// <summary>Test only: the names of up to four things that are hidden now (so a browser test can say which one toggled).</summary>
        public string HiddenNames()
        {
            var sb = new System.Text.StringBuilder();
            int n = 0;
            for (int i = 0; i < _items.Count && n < 4; i++)
                if (_items[i].Hidden && _items[i].R != null) { if (n++ > 0) sb.Append(','); sb.Append(_items[i].R.name).Append('@').Append(_items[i].R.transform.root.name); }
            return sb.ToString();
        }
        /// <summary>The extra height the lens has now.</summary>
        public float Lift { get { return _lift; } }

        // ---------- Phase 12 (CAM12): the closer play camera. Off (the default, no Cam12Set in the build) = every number below is the scene's own ----------
        bool _c12;
        Cam12.Preset _p12;
        float _move, _moveVel, _nextC12Log;
        /// <summary>True: the scene's own view even with Cam12 on (home decorating needs the whole room on screen). Eases through the follow's smoothing.</summary>
        public bool Cam12Full;
        bool C12Now { get { return _c12 && !Cam12Full; } }

        /// <summary>The offset the follow uses now: the scene's own, or (Cam12 on) that scaled for this place and for how fast she moves.</summary>
        Vector3 BaseOffset { get { return Arrived(Orb(C12Now ? Cam12.Scale(offset, _p12, _move) : offset)) * _bz; } }
        /// <summary>The offset when she stands still.</summary>
        Vector3 RestOffset { get { return Arrived(Orb(C12Now ? Cam12.Scale(offset, _p12, 0f) : offset)); } }
        float TiltNow { get { return (C12Now ? _p12.tilt : tiltUp) * (_c360 ? Cam360.TiltScale : 1f); } }
        // ---------- Stage CAM360: the orbit and zoom camera (town only, behind its own switch; off = every line of it is skipped) ----------
        bool _c360;
        string _scene360 = "";
        Vector3 _focus;
        float _cs = 1f;
        Vector2 _rel, _relV;   // the turn and lift (degrees) the lens takes to get round a wall she stands against
        Vector3 Orb(Vector3 o) { return _c360 ? Cam360.Apply(o) : o; }
        /// <summary>Test only: the share of the way from her head to the wanted lens position the collision leaves (1 = all of it).</summary>
        public float Guard360 { get { return _cs; } }
        /// <summary>CAM360H, test only: the lens position wanted this frame, before Relocate and the pull-in.</summary>
        public Vector3 Want360 { get; private set; }
        readonly Cam360Follow.Gait _gait = new Cam360Follow.Gait();   // CAM360H: her smoothed walking speed, for the follow
        /// <summary>Test only (state line): one frame's step speed, the smoothed walking speed the follow uses, steering (1 = a key held or a click walk on).</summary>
        public string GaitLine { get { return (_pc != null ? _pc.planarSpeed : 0f).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + ":" + _gait.Speed.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + ":" + ((Cam360.KeysHeld || (_pc != null && _pc.HasTarget)) ? 1 : 0); } }
        /// <summary>The scene's own offset (no orbit, no zoom): the base the orbit turns and scales.</summary>
        Vector3 RawRest { get { return C12Now ? Cam12.Scale(offset, _p12, 0f) : offset; } }
        float ClearNow { get { return C12Now ? clearRadius * _p12.clear : clearRadius; } }

        void InitCam12()
        {
            _c12 = Cam12.On;
            if (!_c12) return;
            _p12 = Cam12.For(gameObject.scene.name);
            FadeBank.Extra = Cam12.TrunkBank;
            float fov = Cam12.FovOverride;
            Camera c = GetComponent<Camera>();
            if (fov > 1f && c != null) c.fieldOfView = fov;
        }

        /// <summary>Test only: her height as a fraction of the screen height, logged every 1.5 s while the page is in test mode.</summary>
        void LogCam12()
        {
            if (!LogFades || Time.unscaledTime < _nextC12Log) return;
            _nextC12Log = Time.unscaledTime + 1.5f;
            Camera c = GetComponent<Camera>();
            if (c == null) return;
            Vector3 a = c.WorldToScreenPoint(target.position), b = c.WorldToScreenPoint(target.position + Vector3.up * 1.5f);
            if (a.z <= 0f || c.pixelHeight <= 0) return;
            Debug.Log("WT_CAM12 scene=" + gameObject.scene.name + " on=" + (_c12 ? 1 : 0) + " preset=" + (_c12 ? _p12.name : "none") + " frac=" + (Mathf.Abs(b.y - a.y) / c.pixelHeight).ToString("0.000", System.Globalization.CultureInfo.InvariantCulture)
                + " feetY=" + (a.y / c.pixelHeight).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + " dist=" + a.z.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)
                + " guard=" + _gs.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + " move=" + _move.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + " lift=" + _lift.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + " hidden=" + _hiddenCount);
        }

        /// <summary>GREMFIX round 2: more things (the gremlin, Bellatrix) the lens keeps clear, like her: a prop on the line from the lens to any of them fades too.</summary>
        public readonly List<Transform> alsoClear = new List<Transform>();
        bool BlocksExtra(Bounds b, Vector3 cam, float clr)
        {
            for (int k = 0; k < alsoClear.Count; k++)
            {
                Transform t = alsoClear[k];
                if (t == null) continue;
                Vector3 p = t.position;
                if (Blocks(b, cam, p + Vector3.up * 0.45f, clr, 1.2f) || Blocks(b, cam, p + Vector3.up * 0.9f, clr, 1.2f)) return true;
            }
            return false;
        }

        // GREMFIX (stage 13): a jam battle moves the lens in. BattleZoom is the wanted share of the usual lens distance (1 = normal); the lens eases to it. Direction and tilt do not change.
        /// <summary>The wanted share of the usual lens distance (1 = as always). Set by a gremlin battle, back to 1 when it ends.</summary>
        public float BattleZoom = 1f;
        float _bz = 1f, _bzVel;
        /// <summary>The share of the lens distance in use now.</summary>
        public float ZoomNow { get { return _bz; } }

        Vector3 CurrentOffset { get { return BaseOffset + (_c360 ? new Vector3(0f, _lift, 0f) : new Vector3(0f, _lift, -_lift * 0.6f)); } }

        // ---------- Phase 12 (CAM12FIX): the lens stays out of solid walls ----------
        // The places' walls are merged into big meshes (no physics in the web build, bounds say nothing), so the Editor measured, once, which ground cells have a wall at
        // lens height (Cam12Set.grids, made by Cam12ClearBuilder). With Cam12 on the follow position (which keeps gliding free) is shortened along the line from her
        // to the lens until the line stays out of those cells: the same direction and tilt, only closer, so she grows on screen a little instead of the lens sitting in
        // brick. The shortening comes in fast and goes out slowly (no snap, no bob).
        Cam12Set.ClearGrid _grid;
        bool _gridTried;
        Vector3 _free, _lastSet;
        bool _freeValid;
        float _gs = 1f;
        const float GuardMin = 0.3f, GuardSkip = 0.8f;
        /// <summary>How much of the way from her to the lens the guard leaves (1 = all of it).</summary>
        public float GuardScale { get { return _gs; } }

        float GuardTarget(Vector3 from, Vector3 lens)
        {
            if (!_gridTried) { _gridTried = true; _grid = Cam12.Grid(gameObject.scene.name); }
            if (_grid == null) return 1f;
            Vector3 d = lens - from; d.y = 0f;
            float len = d.magnitude;
            if (len < 0.05f) return 1f;
            Vector3 dir = d / len;
            // the lens is fine when it and the spot a little behind it are out of every wall cell (a thin pillar between her and the lens is left alone)
            if (!Wall(from, dir, len) && !Wall(from, dir, len + 0.4f)) return 1f;
            // else back off along the line to the first spot that is clear
            for (float t = len - 0.25f; t >= GuardSkip; t -= 0.25f)
                if (!Wall(from, dir, t) && !Wall(from, dir, t + 0.4f)) return Mathf.Clamp((t - 0.15f) / len, GuardMin, 1f);
            return GuardMin;
        }

        bool Wall(Vector3 from, Vector3 dir, float t) { return _grid.Solid(from.x + dir.x * t, from.z + dir.z * t); }

        /// <summary>Where this camera sits when it follows the target now (no lead: used when handing the camera back).</summary>
        void Drive37()
        {
            var shift = GetComponent<PanelLensShift>();
            // BUILD37: in a room the old step back (up and away while the lens is against something tall) stays for the place's own view: without it home room 1 opened closer
            Vector3 std = BaseOffset;
            if (Cam37Math.IsRoomPlace(_scene360)) std = Vector3.Lerp(CurrentOffset, std, Cam37.TurnedShare);
            Vector3 guarded = Guarded(std);
            float flat = _c12 && !Cam12Full ? GuardTarget(target.position, target.position + leadNow + guarded) : 1f;
            Cam37.Drive(GetComponent<Camera>(), target, _pc, leadNow, std, guarded, TiltNow + _arrive, _c12 ? _p12.smooth : smoothTime, _scene360,
                Cam12Full || BattleZoom != 1f || alsoClear.Count > 0, WorldInput.Paused || (shift != null && shift.Target != 0f), flat);
        }

        public Vector3 FollowPosition { get { Vector3 p37; Quaternion q37; if (Cam37.TryRest(target, _scene360, out p37, out q37)) return p37; return target != null ? target.position + Guarded(RestOffset) : transform.position; } }
        /// <summary>The fixed follow rotation.</summary>
        public Quaternion FollowRotation { get { Vector3 p37; Quaternion q37; if (Cam37.TryRest(target, _scene360, out p37, out q37)) return q37; return RotationFor(Guarded(RestOffset)); } }

        Quaternion RotationFor(Vector3 off) { return Quaternion.LookRotation(-off, Vector3.up) * Quaternion.Euler(-(TiltNow + _arrive), 0f, 0f); }

        void Start()
        {
            InitCam12();
            _scene360 = PlaceKey();
            _c360 = Cam360.Begin(_scene360);
            if (_c360) { Camera c3 = GetComponent<Camera>(); Cam360.SetBase(RawRest.magnitude, c3 != null ? c3.fieldOfView : 45f); }
            SetArrival();   // ART-H
            transform.rotation = FollowRotation;
            if (target != null) { transform.position = target.position + RestOffset; _pc = target.GetComponent<PlayerController>(); }
        }

        /// <summary>CAM360E: the place this camera is in: its own scene, or (a camera carried over into another place, so in the persistent scene) the active one.</summary>
        string PlaceKey()
        {
            string n = gameObject.scene.name;
            if (n == "DontDestroyOnLoad" || n.Length == 0) n = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            return n;
        }

        /// <summary>CAM360D: the card's orbit camera switch changed while she stands here: turn the new camera on or off (the usual view comes back, or her saved one).</summary>
        void Switch360()
        {
            bool on = Cam360.Enabled(_scene360);
            if (on == _c360) return;
            if (on) { _c360 = Cam360.Begin(_scene360); if (_c360) { Camera c3 = GetComponent<Camera>(); Cam360.SetBase(RawRest.magnitude, c3 != null ? c3.fieldOfView : 45f); Cam360Dress.Show(true); } }
            else { Cam360.End(); _c360 = false; }
            _freeValid = false; vel = Vector3.zero;
            if (!frozen && target != null) { transform.position = target.position + RestOffset; transform.rotation = FollowRotation; }
        }

        void LateUpdate()
        {
            if (target == null) return;
            MouseLook.Restore(transform);   // LOOK1: its own last pose back, before anything here eases from it
            string pk = PlaceKey();
            if (pk != _scene360) { if (_c360) { Cam360.End(); _c360 = false; } _scene360 = pk; _freeValid = false; _gait.Reset(); _paneLike.Clear(); SetArrival(); }   // CAM360E: a camera carried into another place (Brasswick) gets that place's map
            if (_c360 != Cam360.Enabled(_scene360)) Switch360();
            StepFades();
            if (frozen) { if (_c360) Cam360.NoteCard(); else if (Cam37.On) Cam37.Frozen(); else MouseLook.Cut(_scene360); return; }   // LOOK1
            if (_pc == null) _pc = target.GetComponent<PlayerController>();
            if (_arrive > 0f)
            {
                if (_pc != null && _pc.planarSpeed > 0.3f) _arriveEnding = true;
                if (_arriveEnding) _arrive = Mathf.MoveTowards(_arrive, 0f, Time.unscaledDeltaTime * 1.5f);   // ART-H: another place sets its own value (SetArrival)
            }
            Vector3 want = Vector3.zero;
            if (_pc != null && _pc.planarSpeed > 0.3f)
            {
                Vector3 f = target.forward; f.y = 0f;
                want = f.normalized * (lead * (_c12 ? _p12.lead : 1f) * Mathf.Clamp01(_pc.planarSpeed / 4f));
            }
            if (_c12) _move = Mathf.SmoothDamp(_move, _pc != null ? Mathf.Clamp01(_pc.planarSpeed / 4f) : 0f, ref _moveVel, 0.9f);
            if (LogFades) LogCam12();   // test page only
            leadNow = Vector3.SmoothDamp(leadNow, want, ref leadVel, 0.6f);
            _bz = Mathf.SmoothDamp(_bz, BattleZoom, ref _bzVel, 0.45f, 10f, Time.unscaledDeltaTime);   // GREMFIX
            if (Cam37.On) Drive37();   // CAM37: the one camera; the braces below are the old follow, used with it off
            else
            {
            if (_c360)
            {
                Cam360.SetBase(RawRest.magnitude, GetComponent<Camera>() != null ? GetComponent<Camera>().fieldOfView : 45f);
                // CAM360H: walking = she steers (key held or click walk) and really gets somewhere (smoothed velocity), not one frame's step: a push-out jitter while she stands is not a walk
                bool walking = _pc != null && Cam360Follow.Walking(_gait, target.position, Time.deltaTime, Cam360.KeysHeld || _pc.HasTarget);
                Vector3 fw = target.forward;
                Vector3 rr = RawRest;
                Cam360.Tick(Time.unscaledDeltaTime, walking, Mathf.Atan2(fw.x, fw.z) * Mathf.Rad2Deg, Mathf.Atan2(rr.x, rr.z) * Mathf.Rad2Deg);
            }
            Vector3 off = Guarded(CurrentOffset);
            if (_c360)
            {
                // CAM360: follow her (the focus glides, the turn is the Cam360 state's own easing), then keep the lens out of solid things by shortening the line from her head
                Vector3 want360 = target.position + leadNow;
                Vector3 head = target.position + Vector3.up * 1.5f;
                bool snap = Cam360.TakeSnap();
                if (snap || !_freeValid || (transform.position - _lastSet).sqrMagnitude > 0.0004f)
                {
                    _focus = want360; vel = Vector3.zero;
                    _rel = Cam360.Relocate(head, _focus + off); _relV = Vector2.zero;
                    _cs = Cam360.ClearTarget(head, Cam360.Move(head, _focus + off, _rel));
                }
                _focus = Vector3.SmoothDamp(_focus, want360, ref vel, _c12 ? _p12.smooth : smoothTime);
                Vector3 lens = _focus + off;
                Want360 = lens;   // CAM360H, test line only: where the lens wants to be before the walls move it
                Vector2 rt = Cam360.Relocate(head, lens, Cam360.WalkFollowing ? Cam360.WalkTurnMax : 180f);   // CAM360H: walking, the lens stays behind her (pulled in) rather than swing round to her front
                if (snap) { _rel = rt; _relV = Vector2.zero; }
                else { _rel.x = Mathf.SmoothDampAngle(_rel.x, rt.x, ref _relV.x, 0.22f, 400f, Time.unscaledDeltaTime); _rel.y = Mathf.SmoothDamp(_rel.y, rt.y, ref _relV.y, 0.22f, 200f, Time.unscaledDeltaTime); }
                lens = Cam360.Move(head, lens, _rel);
                float ct = Cam360.ClearTarget(head, lens);
                float dtc = Time.unscaledDeltaTime;
                _cs = snap ? ct : (ct < _cs ? Mathf.MoveTowards(_cs, ct, dtc * 30f) : Mathf.MoveTowards(_cs, ct, dtc * 0.9f));
                transform.position = head + (lens - head) * _cs;
                _lastSet = transform.position; _freeValid = true;
            }
            else if (_c12 && !Cam12Full)
            {
                // something else moved the lens (a snap, the stage view handing it back): follow from there
                if (!_freeValid || (transform.position - _lastSet).sqrMagnitude > 0.0004f) { _free = transform.position; _gs = 1f; }
                _free = Vector3.SmoothDamp(_free, target.position + leadNow + off, ref vel, _p12.smooth);
                float gt = GuardTarget(target.position, _free);
                float dtg = Time.unscaledDeltaTime;
                _gs = gt < _gs ? Mathf.MoveTowards(_gs, gt, dtg * (1f - GuardMin) / 0.18f) : Mathf.MoveTowards(_gs, gt, dtg * (1f - GuardMin) / 1.2f);
                transform.position = target.position + (_free - target.position) * _gs;
                _lastSet = transform.position; _freeValid = true;
            }
            else
            {
                _freeValid = false; _gs = 1f;
                transform.position = Vector3.SmoothDamp(transform.position, target.position + leadNow + off, ref vel, _c12 ? _p12.smooth : smoothTime);
            }
            // CAM360: look from where the lens really is (pulled in or raised) at her. CAM360H: the focus glides behind her as she walks (smoothing); with the lens pulled in to about 1.3 m
            // that lagging point sits under the lens and the view tipped down and swung its heading round (t_h6s town A: fwd 0.09,0.17 while she walked -0.74,0.59). The lens looks at her
            // own spot (plus the lead) the more it is pulled in; at its full distance it looks at the glide as before.
            Vector3 aim = _c360 ? Vector3.Lerp(target.position + leadNow, _focus, Mathf.Clamp01((_cs - 0.25f) / 0.5f)) : Vector3.zero;
            if (_c360) aim = Cam360.AimPast(aim, transform.position, target.position + Vector3.up * 1.5f);   // CAM360I: pulled in against a wall, the lens looks level (20 deg down) instead of at her feet, so what is on the wall beyond her stays on screen
            transform.rotation = RotationFor(_c360 ? transform.position - aim : off);
            // LOOK1: the mouse look, on top of the pose above (nothing changes while the view is standard); before the fades, so they use the real lens
            if (!_c360)
            {
                bool noInput = Cam12Full || BattleZoom != 1f;
                var shift = GetComponent<PanelLensShift>();
                MouseLook.Apply(GetComponent<Camera>(), target, leadNow, CurrentOffset, TiltNow + _arrive, _c12 ? _p12.smooth : smoothTime, _scene360, noInput || WorldInput.Paused || (shift != null && shift.Target != 0f), noInput);
            }
            }
            if (!fadeOccluders) return;

            bool first = _nextScan < 0f;   // the first look at a new place: what already stands in her way is simply not drawn, nothing fades in front of her on arrival
            if (Time.unscaledTime >= _nextScan) { Rescan(); _nextScan = Time.unscaledTime + RescanSeconds; }
            UpdateClear(transform.position, target.position);
            if (first)
                for (int i = 0; i < _items.Count; i++)
                    if (_items[i].Fade != null) _items[i].Fade.Snap(!(_items[i].Hidden || _mark[i]));
            if (first) WarmTwins();
        }

        /// <summary>
        /// Phase 12.2 (HUB12b): the place is about to put other materials on its renderers (Hub12Clock, before the new town's time of day or quality tier swaps
        /// them): every fade lets go now (its renderer gets back what it had), and the next frame's test takes the new materials and snaps each prop straight
        /// back to hidden or shown, so nothing blinks and no old material comes back later. Nothing calls it in the other places.
        /// </summary>
        public void ResetFades()
        {
            for (int i = 0; i < _items.Count; i++)
            {
                Item it = _items[i];
                if (it.Fade == null) continue;
                if (it.R != null) it.Fade.Release();
                it.Fade = null;
            }
            _resnap = true;
        }

        /// <summary>Forget the glide speed (after the camera was moved by hand) and bring every hidden prop back.</summary>
        public void ResetVelocity()
        {
            vel = Vector3.zero; leadVel = Vector3.zero; leadNow = Vector3.zero;
            _freeValid = false;
        }

        /// <summary>The stage camera took over: every prop fades back in so the stage view shows the whole street (at once with <paramref name="instant"/>: a reset, a preview).</summary>
        public void ShowAllOccluders(bool instant = false)
        {
            for (int i = 0; i < Occluder.All.Count; i++) Occluder.All[i].Show();
            for (int i = 0; i < _items.Count; i++)
            {
                Item it = _items[i];
                it.Hidden = false;
                it.Since = Time.unscaledTime;
                if (it.Fade != null) { if (instant) it.Fade.Snap(true); else it.Fade.Set(true); }
            }
            _hiddenCount = 0;
            _lift = 0f; _liftVel = 0f; _liftHold = 0f;
        }

        /// <summary>
        /// The web player builds a shader program the first time something is drawn with it, which can stall a frame. The first fade in a place would pay for that, in front of her,
        /// so one tiny quad per kind of twin material is drawn for a moment right at the start (the arrival still hides the street). Nothing is seen: they are a centimetre wide and almost clear.
        /// A lightmapped prop needs its own kind: the quad borrows its lightmap, so the lightmapped program is built too (without it: a 217 ms frame on the rooftop).
        /// </summary>
        void WarmTwins()
        {
            if (_bank == null || _bank.twins.Length == 0) return;
            var seen = new HashSet<string>();
            var warm = new List<Material>();
            var lit = new List<Renderer>();   // the prop whose lightmap that quad borrows, or null
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < _items.Count; i++)
            {
                if (_items[i].R == null) continue;
                foreach (Material m in _items[i].R.sharedMaterials)
                {
                    Material twin = _bank.TwinOf(m);
                    if (twin == null) continue;
                    sb.Clear();
                    sb.Append(twin.shader.name);
                    foreach (LocalKeyword k in twin.enabledKeywords) sb.Append(' ').Append(k.name);
                    Renderer from = _items[i].R.lightmapIndex >= 0 && _items[i].R.lightmapIndex < 0xFFFE ? _items[i].R : null;
                    if (from != null) sb.Append(" lightmap");
                    if (seen.Add(sb.ToString())) { warm.Add(twin); lit.Add(from); }
                }
            }
            if (warm.Count == 0) return;
            var mesh = new Mesh { name = "fade_warm_quad" };
            mesh.vertices = new[] { new Vector3(-.5f, -.5f, 0f), new Vector3(.5f, -.5f, 0f), new Vector3(.5f, .5f, 0f), new Vector3(-.5f, .5f, 0f) };
            mesh.uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up };
            mesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var root = new GameObject("FadeWarm");
            var block = new MaterialPropertyBlock();
            for (int i = 0; i < warm.Count; i++)
            {
                var q = new GameObject("w" + i);
                q.transform.SetParent(root.transform, false);
                q.transform.position = transform.position + transform.forward * 3f + transform.right * (i % 9 - 4) * 0.03f + transform.up * (i / 9) * 0.03f;
                q.transform.rotation = transform.rotation;
                q.transform.localScale = Vector3.one * 0.01f;
                q.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = q.AddComponent<MeshRenderer>();
                r.sharedMaterial = warm[i];
                r.shadowCastingMode = ShadowCastingMode.Off;
                if (lit[i] != null) { r.lightmapIndex = lit[i].lightmapIndex; r.lightmapScaleOffset = lit[i].lightmapScaleOffset; }
                block.Clear();
                block.SetColor("_BaseColor", new Color(1f, 1f, 1f, 0.003f));
                r.SetPropertyBlock(block);
            }
            Destroy(root, 0.3f);
            Destroy(mesh, 0.4f);
        }

        void StepFades()
        {
            float dt = Time.unscaledDeltaTime;
            int busy = 0; float lo = 1f, hi = 0f;
            for (int i = 0; i < _items.Count; i++)
            {
                OccluderFade f = _items[i].Fade;
                if (f == null || !f.Busy) continue;
                f.Step(dt);
                if (LogFades) { busy++; lo = Mathf.Min(lo, f.Alpha); hi = Mathf.Max(hi, f.Alpha); }
            }
            if (busy > 0) Debug.Log("WT_OCC_FADE frame=" + Time.frameCount + " t=" + Time.unscaledTime.ToString("0.000") + " busy=" + busy + " min=" + lo.ToString("0.000") + " max=" + hi.ToString("0.000"));
        }

        /// <summary>Test only (the page has ?wt_test): log the fade's alpha every frame it moves, so the browser test can count the steps.</summary>
        public static bool LogFades;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetLogFades() { LogFades = false; }

        /// <summary>Editor previews and tests: put the lens where it would follow now (no glide, no lead), rescan and run the clear-view test once, with no lift.</summary>
        public void SnapForPreview()
        {
            if (target == null) return;
            ShowAllOccluders(true);
            transform.rotation = FollowRotation;
            transform.position = target.position + RestOffset;
            Rescan();
            UpdateClear(transform.position, target.position);
            for (int i = 0; i < _items.Count; i++) if (_items[i].Fade != null) _items[i].Fade.Snap(!(_items[i].Hidden || _mark[i]));
            _lift = 0f;
        }

        /// <summary>Tests: what the camera does every 1.5 s while playing: rescan (which puts back and re-hides what was hidden) and test again.</summary>
        public void RefreshForTest()
        {
            if (target == null) return;
            Rescan();
            UpdateClear(transform.position, target.position);
        }

        // ---------- keeping her visible ----------

        /// <summary>
        /// True when the box stands in the tube of the given radius between the lens and the point it looks at: the lens is inside it, or the line from the lens
        /// enters it before the last <paramref name="endClear"/> metres (so things at her own feet and the ground do not count).
        /// </summary>
        public static bool Blocks(Bounds box, Vector3 cam, Vector3 to, float radius, float endClear)
        {
            box.Expand(radius * 2f);
            Vector3 d = to - cam;
            float len = d.magnitude;
            if (len < 0.01f) return false;
            if (box.Contains(cam)) return true;
            if (box.Contains(to)) return false;
            if (!box.IntersectRay(new Ray(cam, d / len), out float dist)) return false;
            return dist < len - endClear;
        }

        /// <summary>
        /// Phase 12.2 (FIX12): what <see cref="Blocks"/> leaves alone because its grown box holds her: true when the point (her chest or head) is inside the box
        /// (grown by <paramref name="margin"/>) and the box reaches at least 0.3 m above it (she stands under a gazebo roof, an awning, a tree crown), or when the
        /// bare box itself stands on the line from the lens to the point (the building right beside her whose awning hangs over the line).
        /// </summary>
        public static bool Covers(Bounds box, Vector3 cam, Vector3 p, float margin)
        {
            box.Expand(margin * 2f);
            if (box.Contains(p)) return box.max.y >= p.y + 0.3f;
            Vector3 d = p - cam;
            float len = d.magnitude;
            if (len < 0.01f) return false;
            if (box.Contains(cam)) return true;
            if (!box.IntersectRay(new Ray(cam, d / len), out float dist)) return false;
            return dist < len - 0.3f;
        }

        /// <summary>Whether a renderer with these bounds is a candidate at all: its top is above the counters and hips (a thin awning high up counts, a floor, kerb or tabletop does not) and it is not the whole map.</summary>
        public static bool IsCandidate(Bounds b)
        {
            return b.max.y >= 1.0f && b.size.x < 80f && b.size.z < 80f;
        }

        /// <summary>How long the last <see cref="Rescan"/> took, in ms (read by the test-only HitchProbe).</summary>
        public static float LastRescanMs;

        void Rescan()
        {
            float t0 = Time.realtimeSinceStartup;
            // Nothing is put back and re-hidden: the fade state stays with each renderer, and the scan only updates bounds and finds new and gone ones.
            if (_bank == null) _bank = fadeBank != null ? fadeBank : FadeBank.Load();
            bool added = false;
            var seen = _seen; seen.Clear();
            var fresh = _fresh; fresh.Clear();
            foreach (MeshRenderer r in FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                Item it;
                bool tracked = _byRenderer.TryGetValue(r, out it);
                if (!tracked && (!r.enabled || r.shadowCastingMode == ShadowCastingMode.ShadowsOnly)) continue;
                Bounds b = r.bounds;
                // a tracked prop that has not moved stays exactly as it was (its size drifting across the candidate limit must not drop it and bring it back)
                if (tracked && (b.center - it.B.center).sqrMagnitude < 0.75f * 0.75f) { seen.Add(r); fresh.Add(it); continue; }
                if (!IsCandidate(b) && !(_c12 && b.max.y >= 0.3f && b.size.x < 6f && b.size.z < 6f && InWardrobe(r)) && !(Cam360.Active && PaneLike(r))) continue;   // CAM360I: PaneLike caches the name test (r.name made a new string for every renderer every Rescan)   // 12 (CAM12FIX): the trunk's low box counts too
                if (fadeOnly != null && fadeOnly.Length > 0 && !Listed(r, b)) continue;
                string root = r.transform.root.name;
                if (root == "Player" || root == "Riff" || r.name.StartsWith("String")) continue;   // the string lights are one thin mesh spanning the street: never worth hiding
                if (!tracked)
                {
                    it = new Item { R = r, Order = _nextOrder++, Whole = TreeFadesWhole && InTree(r.name) }; added = true;   // (its fade is made the first time it has to hide) crew and their markers too: nothing may stand in front of her
                    _byRenderer[r] = it;
                }
                // a thing that sways or bobs (a marker, a crowd figure) keeps the room it has swung through, so its bounds do not creep back and forth across the edge of the test
                // (kept exactly as first seen: the test result and the attached pieces then never change while nothing really moved; a prop that moved over 0.75 m gets its new bounds)
                it.B = b; it.Attached = null;
                seen.Add(r);
                fresh.Add(it);
            }
            // gone or no longer a candidate: put it back as it was and forget it
            var drop = _drop; drop.Clear();
            foreach (var kv in _byRenderer) if (!seen.Contains(kv.Key)) drop.Add(kv.Key);
            for (int i = 0; i < drop.Count; i++)
            {
                Item it = _byRenderer[drop[i]];
                if (it.Fade != null && drop[i] != null) it.Fade.Release();
                _byRenderer.Remove(drop[i]);
            }
            fresh.Sort((a, b) => a.Order.CompareTo(b.Order));
            if (added || drop.Count > 0) foreach (Item it in fresh) it.Attached = null;   // the indices moved
            _items.Clear();
            _items.AddRange(fresh);
            if (Cam360.Active)
            {
                _paneIdx.Clear();
                for (int i = 0; i < _items.Count; i++) if (_items[i].R != null && PaneLike(_items[i].R)) _paneIdx[_items[i].R.name] = i;
                if (_pane.Length < _items.Count) _pane = new int[_items.Count];
                for (int i = 0; i < _items.Count; i++)
                {
                    int pi; string nm = _paneIdx.Count > 0 && _items[i].R != null ? _items[i].R.name : "";   // CAM360I: the name (a new string each read) only when there are panes to pair with
                    // CAM360D: a shop window pane fades with its building, and a Christmas cap (Fade12_Xmas_Planter_27) with its planter (Fade12_Planter_27): no bare white square is left on the cobbles
                    if (_paneIdx.Count == 0) pi = -1;
                    else if (!_paneIdx.TryGetValue(nm + "_glass_shop", out pi))
                    {
                        if (!(nm.StartsWith("Fade12_", System.StringComparison.Ordinal) && !nm.StartsWith("Fade12_Xmas_", System.StringComparison.Ordinal) && _paneIdx.TryGetValue("Fade12_Xmas_" + nm.Substring(7), out pi))) pi = -1;
                    }
                    _pane[i] = pi;
                }
            }
            LastRescanMs = (Time.realtimeSinceStartup - t0) * 1000f;
        }

        /// <summary>
        /// Phase 12.2 (HUB12b): with <see cref="fadeOnly"/> set, whether this renderer may fade: its own name or its parent's starts with a listed word (or it carries a
        /// listed "tag:" tag), and it is no wider or deeper than <see cref="fadeMaxWidth"/> and no taller than <see cref="fadeMaxHeight"/>.
        /// </summary>
        bool Listed(Renderer r, Bounds b)
        {
            if (b.size.x > fadeMaxWidth || b.size.z > fadeMaxWidth || b.size.y > fadeMaxHeight) return false;
            if (_c12 && InWardrobe(r)) return true;   // 12 (CAM12FIX): the wardrobe trunk and its rack fade like the town's own props, in every place that names its fades
            string own = r.name, up = r.transform.parent != null ? r.transform.parent.name : "";
            for (int i = 0; i < fadeOnly.Length; i++)
            {
                string w = fadeOnly[i];
                if (string.IsNullOrEmpty(w)) continue;
                if (w.StartsWith("tag:", System.StringComparison.Ordinal)) { if (r.gameObject.tag == w.Substring(4)) return true; continue; }
                if (own.StartsWith(w, System.StringComparison.Ordinal) || up.StartsWith(w, System.StringComparison.Ordinal)) return true;
            }
            return false;
        }

        /// <summary>12 (CAM12FIX): true for a renderer inside the wardrobe prop (the root WorldShop names "WardrobeTrunk": the trunk, the rack, the marker star).</summary>
        public static bool InWardrobe(Renderer r)
        {
            Transform t = r.transform;
            for (int i = 0; i < 5 && t != null; i++, t = t.parent) if (t.name == "WardrobeTrunk") return true;
            return false;
        }

        /// <summary>Editor (Cam12ClearBuilder): whether this renderer is one the camera may fade (so it is not a wall the lens must stay out of).</summary>
        public bool CanFade(Renderer r, Bounds b)
        {
            if (!IsCandidate(b)) return false;
            return fadeOnly == null || fadeOnly.Length == 0 || Listed(r, b);
        }

        static readonly int[] None = new int[0];

        /// <summary>
        /// The thin pieces (under 0.35 m in some direction: windows, window frames, posters, stripes, a star) that lie inside this renderer's bounds grown by 0.8 m, when it
        /// is itself a wall or pier (at least 3 m tall, under 2.5 m thick). Found once per scan.
        /// </summary>
        int[] AttachedTo(int index)
        {
            Item host = _items[index];
            if (host.Attached != null) return host.Attached;
            var found = new List<int>();
            Vector3 hs = host.B.size;
            bool wall = hs.y >= 3f && Mathf.Min(hs.x, hs.z) < 2.5f;
            if (wall)
            {
                Bounds big = host.B; big.Expand(1.6f);
                for (int j = 0; j < _items.Count; j++)
                {
                    if (j == index || _items[j].R == null) continue;
                    Bounds b = _items[j].B;
                    Vector3 sz = b.size;
                    if (Mathf.Min(sz.x, Mathf.Min(sz.y, sz.z)) > 0.35f) continue;
                    if (sz.magnitude >= hs.magnitude) continue;
                    if (big.Contains(b.min) && big.Contains(b.max)) found.Add(j);
                }
            }
            host.Attached = found.Count > 0 ? found.ToArray() : None;
            return host.Attached;
        }

        bool ShadowAway(Renderer r)
        {
            if (fadeShadowAway == null) return false;
            for (int i = 0; i < fadeShadowAway.Length; i++) if (r.name.StartsWith(fadeShadowAway[i], System.StringComparison.Ordinal)) return true;
            return false;
        }

        /// <summary>
        /// 12 (lead, 12P): on the ground plan, the box stands between the lens and her (past the first 0.2 m from the lens, and at least 0.8 m short of her, so a prop
        /// beside or behind her never counts) and no more than <paramref name="side"/> metres to either side of the line from the lens to her.
        /// </summary>
        public static bool InFrontStrip(Bounds b, Vector3 cam, Vector3 who, float side)
        {
            Vector3 a = new Vector3(cam.x, 0f, cam.z), d = new Vector3(who.x - cam.x, 0f, who.z - cam.z);
            float len = d.magnitude;
            if (len < 1.2f) return false;
            d /= len;
            Vector3 c = new Vector3(b.center.x, 0f, b.center.z) - a;
            float along = Vector3.Dot(c, d);
            if (along < 0.2f || along > len - 0.8f) return false;
            float off = (c - d * along).magnitude - Mathf.Max(b.extents.x, b.extents.z);
            return off < side;
        }

        void UpdateClear(Vector3 cam, Vector3 who)
        {
            Vector3 chest = who + Vector3.up * 1.0f, head = who + Vector3.up * 1.7f;
            float now = Time.unscaledTime;
            // where the lens would be with no lift: the lift is decided from this (never from where it is now), so raising the lens cannot change the answer and start a bob
            Vector3 flat = cam - (CurrentOffset - BaseOffset);
            float clr = ClearNow;
            bool lensInside = false;
            PoleGuard.Lens(this);   // PERF30: the lens matrices once per pass, not once per thing
            for (int i = 0; i < _items.Count; i++)
            {
                Item it = _items[i];
                if (it.R == null) continue;
                // hysteresis: a thing already hidden needs a wider clear gap, and every change holds for HoldSeconds
                // (a grown box can swallow her and so stop blocking, which a small one does not: so a hidden prop stays hidden while EITHER size blocks. Testing only the grown one made it come back, then hide, then come back, every 1.2 s)
                bool block = Blocks(it.B, cam, chest, clr, 1.2f) || Blocks(it.B, cam, head, clr, 1.2f);
                if (!block && it.Hidden) block = Blocks(it.B, cam, chest, clr + 0.35f, 1.2f) || Blocks(it.B, cam, head, clr + 0.35f, 1.2f);
                if (!block && alsoClear.Count > 0) block = BlocksExtra(it.B, cam, it.Hidden ? clr + 0.35f : clr);   // GREMFIX
                if (!block && fadeWhenUnder) block = Covers(it.B, cam, chest, it.Hidden ? 0.35f : 0f) || Covers(it.B, cam, head, it.Hidden ? 0.35f : 0f);
                // 12 (HUB12D, advisor 12-04 follow-up 1): in the new places a small standing prop (a lamp post, post, bollard, bench, bin) within a few metres of the lens fades too,
                // on the line to her or not: it would fill the edge of the picture
                if (!block && _c12 && fadeOnly != null && fadeOnly.Length > 0 && it.B.size.x < 2.1f && it.B.size.z < 2.1f && it.B.SqrDistance(cam) < (it.Hidden ? 3.9f * 3.9f : 3.4f * 3.4f)) block = true;
                // (lead, 12P) and one standing in the strip in front of her (between the lens and her, up to 2.5 m to either side of the line): the bollard or lamp along the bottom edge
                if (!block && _c12 && fadeOnly != null && fadeOnly.Length > 0 && it.B.size.x < 2.1f && it.B.size.z < 2.1f && InFrontStrip(it.B, cam, who, it.Hidden ? 2.9f : 2.5f)) block = true;
                if (!block && fadeOnly != null && fadeOnly.Length > 0 && PoleGuard.Slender(it.B)) block = PoleGuard.Hides(it.B, who, it.Hidden);   // ART-K
                if (block != it.Hidden && now - it.Since < HoldSeconds) block = it.Hidden;
                if (block != it.Hidden) { it.Hidden = block; it.Since = now; }
                if (it.B.size.y > 2.5f)
                {
                    Bounds e = it.B; e.Expand(1.6f);
                    if (e.Contains(flat) && (Blocks(it.B, flat, chest, clr, 1.2f) || Blocks(it.B, flat, head, clr, 1.2f))) lensInside = true;
                }
            }
            // a hidden wall takes its windows, posters and stripes with it (thin pieces fixed to it), so none is left floating
            if (_mark.Length < _items.Count) _mark = new bool[_items.Count];
            for (int i = 0; i < _items.Count; i++) _mark[i] = false;
            for (int i = 0; i < _items.Count; i++)
            {
                if (!_items[i].Hidden) continue;
                int[] att = AttachedTo(i);
                for (int a = 0; a < att.Length; a++) _mark[att[a]] = true;
                if (_pane.Length > i && _pane[i] >= 0 && _pane[i] < _mark.Length) _mark[_pane[i]] = true;
            }
            bool tree = false;   // ART-J
            for (int i = 0; i < _items.Count && !tree; i++) tree = _items[i].Whole && (_items[i].Hidden || _mark[i]);
            if (tree) for (int i = 0; i < _items.Count; i++) if (_items[i].Whole) _mark[i] = true;
            int hidden = 0;
            for (int i = 0; i < _items.Count; i++)
            {
                Item it = _items[i];
                if (it.R == null) continue;
                bool gone = it.Hidden || _mark[i];
                if (gone && it.Fade == null) it.Fade = new OccluderFade(it.R, _bank, ShadowAway(it.R));
                if (it.Fade != null) { if (_resnap) it.Fade.Snap(!gone); else it.Fade.Set(!gone); }
                if (gone) hidden++;
            }
            _resnap = false;
            _hiddenCount = hidden;
            // 12 (CAM12): where only named pieces fade (the new places), a prop the lens is inside fades itself: no lift, so she keeps her size on screen
            if ((_c12 && fadeOnly != null && fadeOnly.Length > 0) || (Cam37.On && !Cam37Math.IsRoomPlace(_scene360))) lensInside = false;
            // the lens is inside or hard against something tall (a wall, a tree): rise and back off a little until it has been clear for a moment
            if (lensInside) _liftHold = now + 1.2f;
            float wantLift = now < _liftHold ? liftAmount : 0f;
            _lift = Mathf.SmoothDamp(_lift, wantLift, ref _liftVel, 0.7f);
            if (Mathf.Abs(_lift) < 0.001f && wantLift == 0f) _lift = 0f;
        }
    }
}
