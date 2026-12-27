using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;

namespace WorldTour.World
{
    /// <summary>
    /// LOOK1: the mouse (and finger) look. A layer on top of the live follow camera, not a camera of its own: while the view is the standard one nothing here touches the camera, so the
    /// view is exactly as before. A drag (either button; a left press that stays put is still a click) turns the view round her with a small tilt, the wheel zooms, and it eases back to
    /// standard for a card, a board, a battle, decorating, a panel, a new place, or a double right click (or the Home key; on a tablet a two-finger tap). After a card it returns to hers.
    /// Off: <see cref="Off"/> = true, or ?look=off in the address: every old path, including walking on the press.
    /// The lens is kept out of walls with the measured wall maps (Resources/Look, from Cam360Builder) or, in Brasswick, a map made on the first drag.
    /// </summary>
    public static class MouseLook
    {
        /// <summary>The static off switch.</summary>
        public static bool Off = false;
        /// <summary>A shorter far clip while the view is turned, metres (0 = leave it; ?lookfar=60 sets it). A saving for the web heap if a build needs one.</summary>
        public static float TurnedFar = 0f;
        /// <summary>Signs are text on a board: seen from behind they read backwards. While the look has been used in a place, world text is not drawn from behind (the front is unchanged). Off: false.</summary>
        public static bool HideBackText = true;
        static bool s_TextDone;
        static readonly Dictionary<Material, Material> s_FrontOnly = new Dictionary<Material, Material>();

        internal static void FrontTextOnly()
        {
            s_TextDone = true;
            if (!HideBackText) return;
            foreach (var r in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                Material m = r.sharedMaterial;
                if (m == null || !m.HasProperty("_FaceColor") || !m.HasProperty("_CullMode") || m.GetFloat("_CullMode") != 0f) continue;   // a TextMeshPro material, drawn on both sides
                Material front;
                if (!s_FrontOnly.TryGetValue(m, out front) || front == null) { front = new Material(m); front.SetFloat("_CullMode", 2f); s_FrontOnly[m] = front; }
                r.sharedMaterial = front;
            }
        }

        /// <summary>BUILD26: a small thing that stands in the open (the street's signpost) and would fill the picture as a blank panel when a turned lens comes up against it.
        /// It is not drawn while the lens is within <see cref="NearClear"/> metres of it; the standard view draws it as before.</summary>
        public static Renderer[] NearLens;
        public const float NearClear = 2.5f;

        internal static void HideNear(bool turned, Vector3 lens)
        {
            if (NearLens == null) return;
            bool near = false;
            if (turned) foreach (Renderer r in NearLens) if (r != null && r.bounds.SqrDistance(lens) < NearClear * NearClear) { near = true; break; }
            foreach (Renderer r in NearLens) if (r != null) r.forceRenderingOff = near;
        }

        public static readonly LookState State = new LookState();
        static readonly MouseGesture s_Mouse = new MouseGesture();
        static readonly TouchGesture s_Touch = new TouchGesture();
        static bool s_Read, s_UrlOff, s_Test;
        static int s_LiveFrame = -10;
        static float s_DragTime = -10f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            State.Reset(); s_Mouse.Cancel(); s_Touch.Cancel(); s_Read = false; s_UrlOff = s_Test = false; s_LiveFrame = -10; s_DragTime = -10f;
            s_Applied = false; s_Grids.Clear(); s_Place = ""; s_Cam = 0; s_TextDone = false; s_FrontOnly.Clear(); s_FarSaved = 0f; s_Hook = false; s_HasFocus = false; s_W = 0f; s_People = null; NearLens = null;
        }

        static void Read()
        {
            if (s_Read) return;
            s_Read = true;
            string url = Application.absoluteURL ?? "";
            s_UrlOff = string.Equals(IpadProfile.Query(url, "look"), "off", StringComparison.OrdinalIgnoreCase);
            s_Test = url.IndexOf("wt_test", StringComparison.OrdinalIgnoreCase) >= 0;
            float f;
            if (float.TryParse(IpadProfile.Query(url, "lookfar"), NumberStyles.Float, CultureInfo.InvariantCulture, out f) && f >= 20f) TurnedFar = f;
        }

        public static bool Enabled { get { Read(); return Cam37.On || (!Off && !s_UrlOff); } }
        internal static void MarkLive() { s_LiveFrame = Time.frameCount; }   // CAM37
        static void Home37() { if (Cam37.Driving) Cam37.Recentre(); else State.Home(); }

        /// <summary>True when the follow camera of the last frame is one the look works on: a drag may turn it, and clicks happen on release.</summary>
        public static bool Live { get { return Enabled && Time.frameCount - s_LiveFrame <= 1; } }

        // ---------------------------------------------------------------- input

        static float Threshold { get { return MouseGesture.Threshold(Screen.height); } }
        static void Drag(Vector2 d)
        {
            if (d.x == 0f && d.y == 0f) return;
            s_DragTime = Time.unscaledTime;
            if (Cam37.Driving) { Cam37.Orbit(d.x * Cam37Math.DragYawPerWidth / Mathf.Max(200f, Screen.width), -d.y * Cam37Math.DragPitchPerHeight / Mathf.Max(200f, Screen.height)); return; }
            // a drag across the whole width turns 270 degrees, the whole height tilts 90: the same on every screen, no acceleration
            State.Input(d.x * 270f / Mathf.Max(200f, Screen.width), -d.y * 90f / Mathf.Max(200f, Screen.height), 0f, Limits);
        }
        static LookMath.Limits Limits { get { return LookMath.LimitsFor(State.Place, LiteLevel.On); } }

        /// <summary>A card or a panel is open: whatever button or finger is held does nothing more.</summary>
        public static void Cancel() { s_Mouse.Cancel(); s_Touch.Cancel(); }

        /// <summary>
        /// Called by PlayerController each frame the world takes input. Returns false when the look is not in charge of the left button (off, or another camera): the caller keeps its own
        /// press-to-walk. Returns true when it is: then <paramref name="click"/> says a left click ended this frame, at <paramref name="at"/> (where the button went down).
        /// <paramref name="closedACard"/>: a press now is the tail of the click that closed a card (it must not walk her).
        /// </summary>
        public static bool PollMouse(Mouse m, bool closedACard, out bool click, out Vector2 at)
        {
            click = false; at = default(Vector2);
            if (!Live) { s_Mouse.Cancel(); return false; }
            var k = Keyboard.current;
            if (k != null && k.homeKey.wasPressedThisFrame) Home37();
            if (m == null) return false;
            if (TouchMode.On && s_Touch.Count > 0) { s_Mouse.Cancel(); return true; }   // a browser may send mouse events for a finger: the finger has it
            Vector2 p = m.position.ReadValue();
            bool lDown = m.leftButton.wasPressedThisFrame, rDown = m.rightButton.wasPressedThisFrame;
            float wheel = m.scroll.ReadValue().y;
            bool onUi = false;
            if (lDown || rDown || wheel != 0f)
            {
                TouchInput.CurrentIsTouch = false;
                onUi = WorldInput.ClickIsOnUi != null && WorldInput.ClickIsOnUi(p);
            }
            if (!onUi && wheel != 0f)
            {
                float n = Mathf.Clamp(Mathf.Abs(wheel) >= 10f ? wheel / 120f : wheel, -2f, 2f);
                if (Cam37.Driving) Cam37.ZoomBy(-0.12f * n); else State.Input(0f, 0f, -0.09f * n, Limits);
            }
            if (!onUi && lDown) s_Mouse.Press(0, p, !closedACard);
            else if (!onUi && rDown) s_Mouse.Press(1, p, false);
            if (s_Mouse.Held) Drag(s_Mouse.Move(p, Threshold));
            for (int b = 0; b < 2; b++)
            {
                var btn = b == 0 ? m.leftButton : m.rightButton;
                if (!s_Mouse.Held || (!btn.wasReleasedThisFrame && btn.isPressed)) continue;
                bool c, dbl; Vector2 start;
                s_Mouse.Release(b, Time.unscaledTime, out c, out start, out dbl);
                if (c) { click = true; at = start; }
                if (dbl) Home37();
            }
            return true;
        }

        // ---------- fingers (TouchInput calls these for a touch that began on the world) ----------
        public static void TouchDown(int id, Vector2 pos)
        {
            bool was = TouchInput.CurrentIsTouch;
            TouchInput.CurrentIsTouch = true;
            bool onUi = WorldInput.ClickIsOnUi != null && WorldInput.ClickIsOnUi(pos);
            TouchInput.CurrentIsTouch = was;
            s_Touch.Down(id, pos, Time.unscaledTime, onUi);
        }
        public static bool TouchOwned(int id) { return s_Touch.Has(id); }
        public static void TouchMove(int id, Vector2 pos) { s_Touch.KeepStart = Cam37.Driving; Drag(s_Touch.Move(id, pos, TouchMath.TapMaxPixels)); }
        /// <summary>Once a frame, after the moves: two fingers zoom.</summary>
        public static void TouchPinch()
        {
            float z = s_Touch.Pinch();
            if (z != 0f) { s_DragTime = Time.unscaledTime; if (Cam37.Driving) Cam37.ZoomBy(z); else State.Input(0f, 0f, z, Limits); }
        }
        public static void TouchUp(int id, out bool tap, out Vector2 at)
        {
            bool two;
            s_Touch.Up(id, Time.unscaledTime, out tap, out at, out two);
            if (two) Home37();
        }

        // ---------------------------------------------------------------- what the rest of the game asks

        static float AppliedYaw { get { return s_Applied ? State.Yaw : 0f; } }
        /// <summary>The walking direction for a key (or joystick) vector: away from the camera, left and right as seen on screen.</summary>
        public static Vector3 WalkDir(Vector2 key) { if (Cam37.Driving) return Cam37.WalkDir(key); return LookMath.Turn(key, AppliedYaw); }
        /// <summary>The camera's right vector as in the standard view.</summary>
        public static Vector3 StandardRight(Vector3 camRight) { if (Cam37.Driving) return Cam37.StandardRight(camRight); return LookMath.Unturn(camRight, AppliedYaw); }
        public static bool Turned { get { return Cam37.Driving || s_Applied; } }

        // ---------------------------------------------------------------- the camera

        static bool s_Applied, s_Hook, s_HasFocus;
        static Vector3 s_BasePos, s_SetPos, s_Focus, s_FocusVel;
        static Quaternion s_BaseRot;
        static float s_Cs = 1f, s_W, s_Lift, s_LiftVel, s_Bump, s_FarSaved, s_NextPeople, s_Radius;
        static string s_Place = "";
        static int s_Cam;
        static Animator[] s_People;
        static readonly Dictionary<string, Cam360Set.VoxelGrid> s_Grids = new Dictionary<string, Cam360Set.VoxelGrid>();

        /// <summary>FollowCamera, first thing in its frame: puts its own last position back, so its easing never sees the turned one.</summary>
        public static void Restore(Transform cam)
        {
            if (!s_Applied) return;
            if ((cam.position - s_SetPos).sqrMagnitude < 1e-6f) cam.SetPositionAndRotation(s_BasePos, s_BaseRot);   // else another script moved it: leave it there
        }

        /// <summary>FollowCamera, when another script drives the camera.</summary>
        public static void Cut(string place)
        {
            Cancel();
            State.Tick(Time.unscaledDeltaTime, place, true, true);
            if (s_Applied) { var c = Camera.main; if (c != null && s_FarSaved > 0f) c.farClipPlane = s_FarSaved; }
            s_FarSaved = 0f; s_Applied = false; s_HasFocus = false; s_W = 0f;
        }

        internal static void DropGrid(string place) { s_Grids.Remove(place); }
        internal static Cam360Set.VoxelGrid Grid(string place)
        {
            Cam360Set.VoxelGrid g;
            if (s_Grids.TryGetValue(place, out g)) return g;
            if (place == Cam360Runtime.Brasswick) g = Cam360Runtime.Build(place);
            else if (place == "Rest20") g = LookMath.Box(place, 5.8f, 6.0f);
            else if (place == "Dog16") g = LookMath.Box(place, 6.8f, 10.3f);
            else if (place == "Bake22") g = LookMath.Box(place, 5.0f, 4.5f);   // CAM37: the bakery room
            else
            {
                var t = Resources.Load<TextAsset>("Look/" + place);
                if (t != null) { g = LookMath.ReadGrid(t.bytes); LookMath.Adapt(g, place); Resources.UnloadAsset(t); }
                if (g == null) Debug.Log("WT_LOOK no wall map for " + place);
            }
            s_Grids[place] = g;
            return g;
        }

        /// <summary>
        /// FollowCamera, last thing in its frame, with its own pose already in <paramref name="cam"/>. <paramref name="her"/>: her feet; <paramref name="lead"/>: the lean ahead;
        /// <paramref name="off"/>: the standard lens offset; <paramref name="noInput"/>: decorating or a battle, where a press acts as it always did; <paramref name="tilt"/>: the tilt back up, degrees. Changes nothing while the view is standard.
        /// </summary>
        public static void Apply(Camera cam, Transform her, Vector3 lead, Vector3 off, float tilt, float smooth, string place, bool suspended, bool noInput)
        {
            if (cam == null || !Enabled) { s_Applied = false; return; }
            if (!noInput) s_LiveFrame = Time.frameCount;
            float dt = Time.unscaledDeltaTime;
            if (place != s_Place || cam.GetInstanceID() != s_Cam)
            {
                if (s_Place == Cam360Runtime.Brasswick) s_Grids.Remove(s_Place);   // its map follows the scene: made again next visit
                s_Cam = cam.GetInstanceID(); s_TextDone = false; State.Reset(); s_Applied = false; s_FarSaved = 0f;
                s_Place = place; s_HasFocus = false; s_Cs = 1f; s_W = 0f; s_Lift = 0f; s_Bump = 0f; s_People = null; Cancel();
            }
            if (suspended) Cancel();
            State.Tick(dt, place, suspended, false);
            if (s_Test && !s_Hook) { s_Hook = true; LookHook.Make(); }

            Transform tr = cam.transform;
            Vector3 want = her.position + lead;
            if (!State.Turned)
            {
                if (s_Applied && s_FarSaved > 0f) cam.farClipPlane = s_FarSaved;
                s_FarSaved = 0f; s_Applied = false; s_HasFocus = false; s_W = 0f; s_Cs = 1f; s_Lift = 0f; s_Bump = 0f;
                HideNear(false, tr.position);
                return;
            }
            if (!s_TextDone) FrontTextOnly();
            bool first = !s_HasFocus;
            if (first) { s_Focus = want; s_FocusVel = Vector3.zero; s_HasFocus = true; }
            s_Focus = Vector3.SmoothDamp(s_Focus, want, ref s_FocusVel, smooth);
            s_BasePos = tr.position; s_BaseRot = tr.rotation;

            s_W = Mathf.MoveTowards(s_W, LookMath.Weight(State.Yaw, State.Pitch, State.Zoom), dt * 8f);
            Vector3 head = her.position + Vector3.up * 1.5f;
            Vector3 lens = Vector3.Lerp(s_BasePos, s_Focus + LookMath.Offset(off, State.Yaw, State.Pitch, State.Zoom), s_W);

            Cam360Set.VoxelGrid g = Grid(place);
            float lift = g != null ? Cam360.Relocate(g, head, lens, 0f).y : 0f;   // hard against a wall: rise over it, never swing round by itself
            s_Lift = Mathf.SmoothDamp(s_Lift, lift * s_W, ref s_LiftVel, 0.22f, 200f, Mathf.Max(0.0001f, dt));
            if (s_Lift > 0.01f) lens = Cam360.Move(head, lens, new Vector2(0f, s_Lift));
            float ct = g != null ? Cam360.ClearTarget(g, head, lens) : 1f;
            ct = Mathf.Lerp(1f, ct, s_W);
            // in quickly (never in brick), out slowly (no bobbing)
            s_Cs = ct < s_Cs ? Mathf.MoveTowards(s_Cs, ct, dt * 12f) : Mathf.MoveTowards(s_Cs, ct, dt * 0.9f);
            Vector3 pos = head + (lens - head) * s_Cs;
            pos.y = Mathf.Max(pos.y, 1.2f);
            pos = OverPeople(pos, her, dt);

            Vector3 aim = Vector3.Lerp(want, s_Focus, Mathf.Clamp01((s_Cs - 0.25f) / 0.5f));
            aim = Cam360.AimPast(aim, pos, head);
            Quaternion look = Quaternion.LookRotation(aim - pos, Vector3.up) * Quaternion.Euler(-(tilt * Mathf.Clamp01(2f - State.Zoom)), 0f, 0f);
            Quaternion rot = Quaternion.Slerp(s_BaseRot, look, s_W);
            rot = KeepInView(rot, pos, her.position, cam.fieldOfView);
            tr.SetPositionAndRotation(pos, rot);
            s_SetPos = tr.position; s_Applied = true; s_Radius = (pos - head).magnitude;
            HideNear(true, pos);

            if (TurnedFar > 0f)
            {
                if (s_FarSaved <= 0f) s_FarSaved = cam.farClipPlane;
                cam.farClipPlane = Mathf.Min(s_FarSaved, TurnedFar);
            }
        }

        /// <summary>BUILD26: a lens pulled in close (against a wall or a planter) looked past her and she left the bottom of the picture. The view tips down until her middle is
        /// at least <see cref="ViewMargin"/> degrees inside the lower edge. Only while turned.</summary>
        public const float ViewMargin = 8f;
        public static Quaternion KeepInView(Quaternion rot, Vector3 lens, Vector3 feet, float fieldOfView)
        {
            Vector3 local = Quaternion.Inverse(rot) * (feet + Vector3.up * 0.9f - lens);
            float below = Mathf.Atan2(-local.y, Mathf.Max(0.05f, local.z)) * Mathf.Rad2Deg, most = fieldOfView * 0.5f - ViewMargin;
            return below > most ? rot * Quaternion.Euler(below - most, 0f, 0f) : rot;
        }

        /// <summary>A lens that has come in low (against a wall) must not sit inside a townsperson: it rises over whoever is there.</summary>
        static Vector3 OverPeople(Vector3 pos, Transform her, float dt)
        {
            float up = 0f;
            if (pos.y < 2.3f)
            {
                if (s_People == null || Time.unscaledTime >= s_NextPeople) { s_People = UnityEngine.Object.FindObjectsByType<Animator>(FindObjectsSortMode.None); s_NextPeople = Time.unscaledTime + 1f; }
                for (int i = 0; i < s_People.Length; i++)
                {
                    var a = s_People[i];
                    if (a == null || !a.isActiveAndEnabled) continue;
                    Transform t = a.transform;
                    if (t == her || t.IsChildOf(her)) continue;
                    float dx = t.position.x - pos.x, dz = t.position.z - pos.z;
                    if (dx * dx + dz * dz < 0.5f * 0.5f) { up = 2.3f - pos.y; break; }
                }
            }
            s_Bump = Mathf.MoveTowards(s_Bump, up, dt * 4f);
            pos.y += s_Bump;
            return pos;
        }

        // ---------------------------------------------------------------- the test line

        /// <summary>Test only: is the straight line from her head to the lens free of the wall map? 1 free, 0 not.</summary>
        static int ClearLine(Vector3 head, Vector3 lens)
        {
            Cam360Set.VoxelGrid g;
            if (!s_Grids.TryGetValue(s_Place, out g) || g == null) return 1;
            float len = (lens - head).magnitude;
            for (float t = 1.3f; t <= len + 0.001f; t += 0.1f)
            {
                Vector3 p = Vector3.Lerp(head, lens, Mathf.Min(1f, t / Mathf.Max(0.01f, len)));
                if (g.Solid(p.x, p.y, p.z, 0f)) return 0;
            }
            return 1;
        }

        static string F(float v) { return v.ToString("0.00", CultureInfo.InvariantCulture); }
        static string V(Vector3 v) { return F(v.x) + ":" + F(v.y) + ":" + F(v.z); }

        internal static string StateLine()
        {
            var c = Camera.main;
            var pc = UnityEngine.Object.FindFirstObjectByType<PlayerController>();
            if (c == null || pc == null) return "WT_LOOK none";
            Vector3 her = pc.transform.position, head = her + Vector3.up * 1.5f, s = c.WorldToScreenPoint(her + Vector3.up * 0.8f);
            var l = Limits;
            return "WT_LOOK state live=" + (Live ? 1 : 0) + " on=" + (Enabled ? 1 : 0) + " turned=" + (s_Applied ? 1 : 0) + " yaw=" + F(State.Yaw) + " pitch=" + F(State.Pitch) + " zoom=" + F(State.Zoom)
                + " place=" + (s_Place.Length > 0 ? s_Place : "-") + " arc=" + F(l.Yaw) + " cam=" + V(c.transform.position) + " fwd=" + V(c.transform.forward) + " her=" + V(her) + " dist=" + F((c.transform.position - head).magnitude)
                + " scr=" + F(s.x) + ":" + F(s.y) + " front=" + (s.z > 0f ? 1 : 0) + " clear=" + ClearLine(head, c.transform.position) + " saved=" + (State.HasSaved ? 1 : 0)
                + " sw=" + Screen.width + " sh=" + Screen.height;
        }

        /// <summary>Test only: turn to a view at once (inside the place's limits).</summary>
        internal static void TestSet(float yaw, float pitch, float zoom)
        {
            var l = Limits;
            State.WantYaw = State.Yaw = Mathf.Clamp(yaw, -l.Yaw, l.Yaw);
            State.WantPitch = State.Pitch = Mathf.Clamp(pitch, -l.PitchDown, l.PitchUp);
            State.WantZoom = State.Zoom = Mathf.Clamp(zoom, l.ZoomIn, l.ZoomOut);
            s_Cs = 1f; s_HasFocus = false; s_W = 1f;
        }
    }

    /// <summary>Test hook (only with ?wt_test): SendMessage('LookHook','Cmd','state' | 'set:yaw:pitch:zoom' | 'home' | 'pin:x:z').</summary>
    public sealed class LookHook : MonoBehaviour
    {
        public static void Make()
        {
            if (GameObject.Find("LookHook") != null) return;
            var go = new GameObject("LookHook");
            go.AddComponent<LookHook>();
            DontDestroyOnLoad(go);
        }

        public void Cmd(string cmd)
        {
            if (cmd == "state") { Debug.Log(MouseLook.StateLine()); return; }
            if (cmd == "home") { MouseLook.State.Home(); return; }
            string[] a = cmd.Split(':');
            var ci = CultureInfo.InvariantCulture;
            float x, y, z;
            if (a.Length == 4 && a[0] == "set" && float.TryParse(a[1], NumberStyles.Float, ci, out x) && float.TryParse(a[2], NumberStyles.Float, ci, out y) && float.TryParse(a[3], NumberStyles.Float, ci, out z)) MouseLook.TestSet(x, y, z);
            // where a ground point is on screen now (for clicking it): WT_LOOK_PIN x:y in Unity screen pixels
            else if (a.Length == 3 && a[0] == "pin" && float.TryParse(a[1], NumberStyles.Float, ci, out x) && float.TryParse(a[2], NumberStyles.Float, ci, out z) && Camera.main != null)
            {
                Vector3 s = Camera.main.WorldToScreenPoint(new Vector3(x, 0f, z));
                Debug.Log("WT_LOOK_PIN " + s.x.ToString("0.0", ci) + ":" + s.y.ToString("0.0", ci) + " front=" + (s.z > 0f ? 1 : 0));
            }
        }
    }
}
