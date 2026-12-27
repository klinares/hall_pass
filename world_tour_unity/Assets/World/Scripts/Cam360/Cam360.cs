using System;
using System.Collections;
using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;

namespace WorldTour.World
{
    /// <summary>
    /// Stage CAM360, box 1: the game-like camera. Right-drag (or Z and C, or comma and period, or a two-finger sideways swipe) turns the view round her, the wheel
    /// (or + and -) zooms from over her shoulder to a view of the whole block, R, Home or a middle click puts it back. The town only so far (a scene with a height map in
    /// the <see cref="Cam360Set"/>). Everything here is a no-op unless the build carries the set (and, in a test build, the page says ?cam360=on): see <see cref="Enabled"/>.
    /// The state is a yaw, a tilt change and a zoom factor applied to FollowCamera's own offset (<see cref="Apply"/>), so with all three at rest the view is exactly today's,
    /// and a panel that freezes the camera and hands it back gets her chosen view back with no extra code (FollowCamera.RestOffset carries it).
    /// </summary>
    public static class Cam360
    {
        // ---------- the switch ----------
        static Cam360Set s_Set;
        static bool s_Read, s_UrlOn, s_UrlOff, s_Test, s_UrlHint;
        /// <summary>CAM360E: the card's "look-around camera" choice: 0 off, 1 follow (the default), 2 free (orbit only, no auto swing). Pushed each frame by Cam360Bridge in the Gameplay assembly, which can see GameSettings; this one cannot.</summary>
        public static int SettingMode = 1;
        static bool s_UrlFree;
        /// <summary>The mode in use: a test page with cam360=free forces free; with cam360=on and the card at off it still follows.</summary>
        public static int Mode { get { Read(); return s_UrlFree ? 2 : (SettingMode == 0 ? (s_UrlOn ? 1 : 0) : SettingMode); } }
        public static void ForceMode(int m) { SettingMode = m; }
        static bool s_ResetReq;
        /// <summary>CAM360D: "reset view" in the card.</summary>
        public static void RequestReset() { s_ResetReq = true; }

        public static void Use(Cam360Set set) { if (set != null) s_Set = set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Hook()
        {
            if (s_Set == null && !Application.isEditor)
                foreach (Cam360Set x in Resources.FindObjectsOfTypeAll<Cam360Set>()) { Use(x); break; }
        }

        static void Read()
        {
            if (s_Read) return;
            s_Read = true;
            string url = Application.absoluteURL ?? "";
            s_Test = url.IndexOf("wt_test", StringComparison.OrdinalIgnoreCase) >= 0;
            if (!s_Test) return;
            s_UrlOn = url.IndexOf("cam360=on", StringComparison.OrdinalIgnoreCase) >= 0;
            s_UrlOff = url.IndexOf("cam360=off", StringComparison.OrdinalIgnoreCase) >= 0;
            s_UrlFree = url.IndexOf("cam360=free", StringComparison.OrdinalIgnoreCase) >= 0;
            if (s_UrlFree) s_UrlOn = true;
            s_UrlHint = url.IndexOf("cam360hint=on", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        /// <summary>True when this build and page carry the orbit camera at all (the card then shows its row). "test" builds need ?wt_test&amp;cam360=on; "on" builds have it unless ?wt_test&amp;cam360=off.</summary>
        public static bool Available { get { Read(); return s_Set != null && !s_UrlOff && (s_Set.mode == "on" || s_UrlOn); } }

        /// <summary>CAM360D: a test page shows the first-time hint only when it asks (cam360hint=on): it would otherwise sit in every shot.</summary>
        public static bool HintAllowed { get { Read(); return !s_Test || s_UrlHint; } }

        /// <summary>True when the camera is Available, the scene has a voxel map, and she wants it: the card's switch is on (off in a new save), or the test page said cam360=on.</summary>
        public static bool Enabled(string scene)
        {
            Read();
            if (Cam37.On) return false;   // CAM37: one camera
            if (!Available) return false;
            if (s_Set.GridFor(scene) == null && !Cam360Runtime.Wants(scene)) return false;
            return Mode != 0;
        }

        /// <summary>CAM360E: the places where the lens turns by itself behind her: the town, the streets, the shops and home, Brasswick. The eight venues keep their fixed stage framing (orbit only).</summary>
        public static bool FollowPlace(string scene) { return scene != null && !scene.StartsWith("Place_", StringComparison.Ordinal); }
        /// <summary>True while the lens turns behind her by itself (mode follow, in a walking place).</summary>
        public static bool Following { get { return Active && s_FollowPlace && Mode == 1; } }
        static bool s_FollowPlace;
        static readonly Cam360Follow.State s_Fs = new Cam360Follow.State();
        static float s_ManualYaw, s_CtlYaw;
        static bool s_Hand, s_CardSeen;   // s_Hand: the view in use is one she turned by hand (not one the follow swing made); s_CardSeen: a card was open since the last Tick
        static bool s_WalkNow;   // what Tick was told last (test line; CAM360H: also the Relocate cap)
        /// <summary>CAM360H: she walks and the lens follows her (the Relocate turn is capped then).</summary>
        public static bool WalkFollowing { get { return Following && s_WalkNow; } }
        public static string FollowDebug { get { return (s_Fs.Swinging ? 1 : 0) + ":" + s_Fs.Idle.ToString("0.0", CultureInfo.InvariantCulture) + ":" + s_Fs.Steady.ToString("0.0", CultureInfo.InvariantCulture) + ":" + (s_WalkNow ? 1 : 0); } }
        static Vector2 s_LastKey;
        static int s_LastKeyFrame = -9;
        /// <summary>CAM360H: a walking key is held this frame (PlayerController's Update asks <see cref="WalkDir"/> each frame a key is down, before the camera's LateUpdate).</summary>
        public static bool KeysHeld { get { return Time.frameCount - s_LastKeyFrame <= 1; } }

        /// <summary>The map in use (the Editor check reads it for a place whose map is made at run time).</summary>
        public static Cam360Set.VoxelGrid CurrentGrid { get { return s_Grid; } }
        /// <summary>The place the camera is in now (a camera carried over into Brasswick lives in the persistent scene).</summary>
        public static string SceneNow { get { return s_Scene; } }
        public static bool TestMode { get { Read(); return s_Test; } }

        // ---------- state ----------
        /// <summary>True while the camera is under this control (set by FollowCamera each frame).</summary>
        public static bool Active;
        static Cam360Set.VoxelGrid s_Grid;
        public static float Yaw, Pitch, Zoom = 1f;          // in use now
        static float tYaw, tPitch, tZoom = 1f;              // wanted
        static float vYaw, vPitch, vZoom;
        static float s_Idle;                                // seconds since the last camera input
        static float s_R0 = 5f, s_Fov = 45f;
        static bool s_Snap;
        static string s_Scene = "";
        static readonly System.Collections.Generic.Dictionary<string, Vector3> s_Views = new System.Collections.Generic.Dictionary<string, Vector3>();   // CAM360D: yaw, tilt, zoom she left each place at (this session)

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { s_Views.Clear(); Active = false; SettingMode = 1; s_ResetReq = false; }

        /// <summary>CAM360D: the view this place was left at, if any.</summary>
        public static bool SavedView(string scene, out Vector3 v) { return s_Views.TryGetValue(scene ?? "", out v); }

        public const float CloseFrac = 0.5f;                // her height over the screen height at the closest zoom
        public const float WideRadius = 26f;                // metres from her to the lens at the widest zoom (Standard)
        public const float LiteWideRadius = 16f;            // CAM360C: Lite stops at 16 m (software rendering: 5.9 fps at 8 m, 5.4 at 16 m, 4.3 at 26 m; notes.md)
        public static float WideOverride;                   // test only (Cam360Hook 'wideR:<m>'): 0 = off
        public static float WideNow { get { return WideOverride > 0f ? WideOverride : (LiteLevel.On ? LiteWideRadius : WideRadius); } }
        public const float MinElev = 14f, MaxElev = 58f;    // degrees: never under the ground, never straight down
        public const float ElevAtWide = 14f;                // the wide view climbs this much

        /// <summary>Called by FollowCamera when it starts in a scene: true when the new camera takes over there.</summary>
        public static bool Begin(string scene)
        {
            Active = false;
            if (!Enabled(scene)) return false;
            s_Grid = s_Set.GridFor(scene);
            if (s_Grid == null) s_Grid = Cam360Runtime.Build(scene);
            if (s_Grid == null) return false;
            s_Scene = scene;
            s_FollowPlace = FollowPlace(scene);
            s_Fs.Reset(); s_ManualYaw = 0f; s_LastKeyFrame = -9; s_Hand = false; s_CardSeen = false;
            Yaw = tYaw = Pitch = tPitch = 0f; Zoom = tZoom = 1f; vYaw = vPitch = vZoom = 0f; s_Idle = 0f;
            Vector3 sv;
            if (s_Views.TryGetValue(scene, out sv)) { Yaw = tYaw = sv.x; Pitch = tPitch = sv.y; Zoom = tZoom = Mathf.Max(0.2f, sv.z); s_Hand = true; }   // CAM360D: the view she left this place with
            Active = true;
            Cam360Dress.Begin(scene, s_Set);
            if (TestMode) Cam360Hook.Make();
            return true;
        }

        /// <summary>CAM360D: she turned the camera off in the card while in a place: the view goes back to the usual one; the saved view stays.</summary>
        public static void End() { if (Active && s_Scene.Length > 0) s_Views[s_Scene] = new Vector3(tYaw, tPitch, tZoom); Active = false; Cam360Dress.Show(false); }

        public static void SetBase(float radius, float fov) { s_R0 = Mathf.Max(0.5f, radius); s_Fov = Mathf.Clamp(fov, 10f, 100f); }
        /// <summary>The closest zoom (a share of the usual lens distance): she is about CloseFrac of the screen high (1.5 m tall: d = 1.5 / (2 frac tan(fov/2))).</summary>
        public static float ZoomMin { get { return Mathf.Clamp(1.5f / (2f * CloseFrac * Mathf.Tan(s_Fov * 0.5f * Mathf.Deg2Rad)) / s_R0, 0.25f, 1f); } }
        public static float ZoomMax { get { return Mathf.Max(1.2f, WideLimit / s_R0); } }
        /// <summary>The widest lens distance here: the tier's (Standard 26 m, Lite 16 m), and in a venue or a room the measured one for the place (Cam360Set.VoxelGrid.maxRadius).</summary>
        public static float WideLimit { get { float w = WideNow; return s_Grid != null && s_Grid.maxRadius > 0f && WideOverride <= 0f ? Mathf.Min(w, s_Grid.maxRadius) : w; } }

        public static void Reset() { tYaw = tPitch = 0f; tZoom = 1f; s_Idle = 0f; }
        public static void SnapTo(float yaw, float pitch, float zoom) { tYaw = Yaw = yaw; tPitch = Pitch = pitch; tZoom = Zoom = Mathf.Clamp(zoom, ZoomMin, ZoomMax); vYaw = vPitch = vZoom = 0f; s_Snap = true; s_Idle = 0f; }
        /// <summary>FollowCamera calls this while a card has the camera frozen (Tick is not run then).</summary>
        public static void ClearHand() { s_Hand = false; }
        public static void NoteCard() { s_CardSeen = true; }
        /// <summary>CAM360G, test only (Cam360Hook 'hand:yaw:pitch:zoom'): set the view as if she had just turned it by hand.</summary>
        public static void HandSet(float yaw, float pitch, float zoom) { SnapTo(yaw, pitch, zoom); s_Hand = true; s_Fs.Idle = 0f; s_Fs.Swinging = false; s_Fs.Omega = 0f; }
        /// <summary>
        /// CAM360G: a card has just closed. A view she set by hand is kept exactly (and holds a few seconds more before the follow takes over again); a view the follow swing made is
        /// brought round behind her again, the way she faces now (the card may have turned her toward someone).
        /// </summary>
        static void CardClosed(float headingYaw, float baseAz)
        {
            if (!Following) return;
            if (s_Hand) { s_Fs.Idle = 0f; }
            else { tYaw += Mathf.DeltaAngle(tYaw, headingYaw + 180f - baseAz); s_Fs.Idle = 99f; }
            s_Fs.Swinging = false; s_Fs.Omega = 0f; s_Fs.Steady = 0f; s_Fs.HasRef = false;
            if (Mathf.Abs(tYaw) > 360f) tYaw = Mathf.Repeat(tYaw + 180f, 360f) - 180f;
        }
        public static bool TakeSnap() { bool s = s_Snap; s_Snap = false; return s; }

        /// <summary>
        /// Reads the input and eases the state. <paramref name="walking"/>: she is walking now (keys or a click); <paramref name="headingYaw"/>: the way she faces, degrees from +z; <paramref name="baseAz"/>:
        /// the azimuth in degrees of the scene's own lens offset (180 when the lens is south of her). In follow mode the lens eases round behind her (see <see cref="Cam360Follow"/>); manual turning always wins.
        /// </summary>
        public static void Tick(float dt, bool walking, float headingYaw, float baseAz)
        {
            if (dt <= 0f) return;
            s_WalkNow = walking;
            if (WorldInput.Paused) s_CardSeen = true;
            else if (s_CardSeen) { s_CardSeen = false; CardClosed(headingYaw, baseAz); }
            Cam360Dress.Poll();
            bool input = false, orbit = false;
            float yaw0 = tYaw;
            if (s_ResetReq) { s_ResetReq = false; Reset(); input = true; orbit = true; }
            if (!WorldInput.Paused)
            {
                var m = Mouse.current; var k = Keyboard.current;
                if (m != null)
                {
                    if (m.rightButton.isPressed)
                    {
                        Vector2 d = m.delta.ReadValue();
                        if (d.sqrMagnitude > 0.01f) { tYaw += d.x * 0.22f; tPitch -= d.y * 0.16f; input = true; orbit = true; }
                    }
                    Vector2 sc = m.scroll.ReadValue();
                    if (Mathf.Abs(sc.y) > 0.01f)
                    {
                        float n = Mathf.Abs(sc.y) >= 10f ? sc.y / 120f : Mathf.Sign(sc.y);
                        tZoom *= Mathf.Exp(-0.11f * Mathf.Clamp(n, -3f, 3f)); input = true;
                    }
                    if (Mathf.Abs(sc.x) > 0.01f)
                    {
                        float n = Mathf.Abs(sc.x) >= 10f ? sc.x / 120f : Mathf.Sign(sc.x);
                        tYaw -= Mathf.Clamp(n, -3f, 3f) * 7f; input = true; orbit = true;   // a two-finger sideways swipe
                    }
                    if (m.middleButton.wasPressedThisFrame) { Reset(); input = true; orbit = true; }
                }
                if (k != null)
                {
                    float turn = 0f, z = 0f;
                    if (k.zKey.isPressed || k.commaKey.isPressed) turn += 1f;
                    if (k.cKey.isPressed || k.periodKey.isPressed) turn -= 1f;
                    if (k.equalsKey.isPressed || k.numpadPlusKey.isPressed) z -= 1f;
                    if (k.minusKey.isPressed || k.numpadMinusKey.isPressed) z += 1f;
                    if (turn != 0f) { tYaw += turn * 90f * dt; input = true; orbit = true; }
                    if (z != 0f) { tZoom *= Mathf.Exp(z * 1.1f * dt); input = true; }
                    if (k.rKey.wasPressedThisFrame || k.homeKey.wasPressedThisFrame) { Reset(); input = true; orbit = true; }
                }
            }
            s_ManualYaw += tYaw - yaw0;   // the walking keys turn with her own turning of the view
            tZoom = Mathf.Clamp(tZoom, ZoomMin, ZoomMax);
            tPitch = Mathf.Clamp(tPitch, -40f, 40f);
            if (Mathf.Abs(tYaw) > 360f) tYaw = Mathf.Repeat(tYaw + 180f, 360f) - 180f;
            if (input) s_Idle = 0f; else s_Idle += dt;
            if (orbit) s_Hand = true;
            // CAM360E: follow mode. While she walks the lens eases round behind her and a little above; turning it by hand wins and holds for a few seconds
            if (Following)
            {
                float behind = headingYaw + 180f - baseAz;
                tYaw += Cam360Follow.Step(s_Fs, dt, walking, headingYaw, tYaw, behind, orbit);
                if (s_Fs.Swinging) s_Hand = false;
                if (s_Fs.Swinging || (walking && s_Fs.Idle >= Cam360Follow.HoldSeconds)) tPitch = Mathf.MoveTowards(tPitch, 0f, 12f * dt);
                if (Mathf.Abs(tYaw) > 360f) tYaw = Mathf.Repeat(tYaw + 180f, 360f) - 180f;
            }
            else s_Fs.Reset();
            if (s_Scene.Length > 0) s_Views[s_Scene] = new Vector3(tYaw, tPitch, tZoom);
            Yaw = Mathf.SmoothDampAngle(Yaw, tYaw, ref vYaw, 0.14f, 1000f, dt);
            Pitch = Mathf.SmoothDamp(Pitch, tPitch, ref vPitch, 0.14f, 1000f, dt);
            float lz = Mathf.SmoothDamp(Mathf.Log(Zoom), Mathf.Log(tZoom), ref vZoom, 0.18f, 100f, dt);
            Zoom = Mathf.Exp(lz);
        }

        /// <summary>The scene's follow offset turned and scaled by the state. With the state at rest it returns <paramref name="off"/> unchanged.</summary>
        public static Vector3 Apply(Vector3 off)
        {
            if (!Active) return off;
            float horiz = Mathf.Sqrt(off.x * off.x + off.z * off.z), r0 = off.magnitude;
            if (r0 < 0.01f) return off;
            float el0 = Mathf.Atan2(off.y, horiz) * Mathf.Rad2Deg;
            float wide = Zoom > 1f ? Mathf.Clamp01((Zoom - 1f) / Mathf.Max(0.01f, ZoomMax - 1f)) : 0f;
            float el = el0 + Pitch + ElevAtWide * wide;
            el = Mathf.Clamp(el, Mathf.Min(MinElev, el0), Mathf.Max(MaxElev, el0));
            float az = Mathf.Atan2(off.x, off.z) + Yaw * Mathf.Deg2Rad;
            float r = r0 * Zoom;
            float ce = Mathf.Cos(el * Mathf.Deg2Rad);
            return new Vector3(Mathf.Sin(az) * r * ce, Mathf.Sin(el * Mathf.Deg2Rad) * r, Mathf.Cos(az) * r * ce);
        }

        /// <summary>How much of the tilt-back-up the lens keeps: all of it at the usual zoom, none when zoomed far out (she then sits mid-screen).</summary>
        public static float TiltScale { get { return Active ? Mathf.Clamp01(2f - Zoom) : 1f; } }

        /// <summary>
        /// Walking keys relative to the view: W goes away from the lens. The view's direction is taken when a key goes down (or the keys change) and kept while they are held, so a lens that swings round
        /// behind her never bends a straight walk into a circle; turning the view by hand while walking turns the keys with it. With the camera not under this control, as before.
        /// </summary>
        public static Vector3 WalkDir(Vector2 key, Transform cam)
        {
            if (!Active || cam == null) return new Vector3(key.x, 0f, key.y).normalized;
            Vector3 f = cam.forward; f.y = 0f;
            if (f.sqrMagnitude < 0.0001f) return new Vector3(key.x, 0f, key.y).normalized;
            f.Normalize();
            int fr = Time.frameCount;
            bool fresh = fr - s_LastKeyFrame > 2 || (key - s_LastKey).sqrMagnitude > 0.01f;
            if (fresh) { s_CtlYaw = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg; s_ManualYaw = 0f; }
            else { s_CtlYaw += s_ManualYaw; s_ManualYaw = 0f; }
            s_LastKey = key; s_LastKeyFrame = fr;
            float a = s_CtlYaw * Mathf.Deg2Rad;
            f = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
            Vector3 r = new Vector3(f.z, 0f, -f.x);
            return (f * key.y + r * key.x).normalized;
        }

        // ---------- collision: the lens never inside a wall, a building or the ground ----------
        const float RayStep = 0.1f, Pad = 0.3f, Step = 0.4f, MinDist = 1.3f, GroundMin = 1.2f;

        /// <summary>Is a point inside something solid (or under the ground)?</summary>
        public static bool Solid(Cam360Set.VoxelGrid g, Vector3 p) { return g != null && (p.y < GroundMin || g.Solid(p.x, p.y, p.z, Pad)); }

        /// <summary>The share (0..1) of the way from her head to the wanted lens position the lens may go: the first stretch with solid things in it ends it.</summary>
        public static float ClearTarget(Vector3 head, Vector3 lens) { return ClearTarget(s_Grid, head, lens); }

        /// <summary>BUILD37: set by the third-person camera (CAM37) around its own questions: a low thing (a gate pillar, a fence, a stall counter: nothing of it 3 m up or higher) between her
        /// and the lens does not pull the lens in or lift it. The lens itself still never sits inside one.</summary>
        public static bool LowPass;
        const float LowTop1 = 3.3f, LowTop2 = 4.3f;
        public static bool Low(Cam360Set.VoxelGrid g, Vector3 p)
        {
            return p.y >= GroundMin && p.y < LowTop1 && !g.Outside(p.x, p.y, p.z) && !g.Solid(p.x, LowTop1, p.z, Pad) && !g.Solid(p.x, LowTop2, p.z, Pad);
        }

        public static float ClearTarget(Cam360Set.VoxelGrid g, Vector3 head, Vector3 lens)
        {
            if (g == null) return 1f;
            Vector3 d = lens - head;
            float len = d.magnitude;
            if (len < 0.05f) return 1f;
            float min = Mathf.Min(1f, MinDist / len);
            Vector3 dir = d / len;
            float lastClear = 0f;
            bool own = OwnCell(g, head);
            // CAM360H: 0.1 m steps (was 0.4 m, Step): the box padding is only on the faces, so a line that cut the edge or corner of a cell (a gate post, a lamp head, a crown) could
            // pass between two 0.4 m samples; the lens then sat in solid (t_h5s1 town A: the lens lifting over the plaza gate, clear -1 at 3 to 8.8 m). Clearance samples every 0.1 m too.
            for (float t = RayStep; t <= len + 0.001f; t += RayStep)
            {
                Vector3 p = head + dir * t;
                if (own && t <= MinDist && p.y >= GroundMin && (SameCell(g, head, p) || !g.Solid(p.x, p.y, p.z, 0f))) { lastClear = t; continue; }
                own = false;
                if ((Solid(g, p) && !(LowPass && Low(g, p))) || (t + RayStep > len && Solid(g, lens))) return Mathf.Clamp((lastClear - 0.05f) / len, min, 1f);
                lastClear = t;
            }
            if (Solid(g, lens)) return Mathf.Clamp((lastClear - 0.05f) / len, min, 1f);
            return 1f;
        }

        /// <summary>CAM360H: her head is inside a solid cell of the map. She stands there (the walk mask let her), so that is the 1 m cell and the box padding of something beside her, not a wall
        /// between her and the lens: the ray leaves her own cell (and the padding next to it, up to the 1.3 m floor) before solid counts. Before, any such reading pinned the lens at 1.3 m
        /// looking back at her (t_h6b Brasswick A: head at 32.4,-7.2 in the cell of a low block beside the street, open air behind her).</summary>
        static bool OwnCell(Cam360Set.VoxelGrid g, Vector3 head) { return g != null && head.y >= GroundMin && g.Solid(head.x, head.y, head.z, 0f); }
        static bool SameCell(Cam360Set.VoxelGrid g, Vector3 a, Vector3 b)
        {
            return Mathf.FloorToInt((a.x - g.x0) / g.cell) == Mathf.FloorToInt((b.x - g.x0) / g.cell) && Mathf.FloorToInt((a.z - g.z0) / g.cell) == Mathf.FloorToInt((b.z - g.z0) / g.cell)
                && Mathf.FloorToInt(a.y) == Mathf.FloorToInt(b.y);
        }

        /// <summary>
        /// Hemmed in (she stands against a wall and the lens would have to come in nearer than about 1.9 m): the nearest way round. Tries turning the lens round her (up to half a turn) and
        /// lifting it, the smallest move first, and returns (turn degrees, lift degrees) of the first that leaves a free stretch of 1.9 m or more; zero when nothing is needed or nothing helps.
        /// </summary>
        public static Vector2 Relocate(Vector3 head, Vector3 lens) { return Relocate(s_Grid, head, lens); }
        /// <summary>CAM360H: while she walks with the follow on, the lens may only turn this far round her to get clear (lifting is still tried); otherwise it stays behind her, pulled in.
        /// Before, a crown or a roof over the street behind her swung it up to half a turn round to her front while she walked on (t_h4t: town A leg, 24 m in the open, lens 144 deg off).</summary>
        public const float WalkTurnMax = 25f;
        public static Vector2 Relocate(Vector3 head, Vector3 lens, float maxTurn) { return Relocate(s_Grid, head, lens, maxTurn); }

        static Vector2[] s_Cand;
        static Vector2[] Cand
        {
            get
            {
                if (s_Cand != null) return s_Cand;
                var l = new System.Collections.Generic.List<Vector2>();
                for (int y = -180; y <= 180; y += 20) for (int e = 0; e <= 56; e += 8) if (y != 0 || e != 0) l.Add(new Vector2(y, e));
                l.Sort((a, b) => (Mathf.Abs(a.x) + a.y * 0.5f).CompareTo(Mathf.Abs(b.x) + b.y * 0.5f));
                s_Cand = l.ToArray();
                return s_Cand;
            }
        }

        public static Vector2 Relocate(Cam360Set.VoxelGrid g, Vector3 head, Vector3 lens) { return Relocate(g, head, lens, 180f); }
        public static Vector2 Relocate(Cam360Set.VoxelGrid g, Vector3 head, Vector3 lens, float maxTurn)
        {
            if (g == null) return Vector2.zero;
            float len = (lens - head).magnitude;
            if (len < 0.5f || ClearTarget(g, head, lens) * len >= 1.9f) return Vector2.zero;
            var cand = Cand;
            for (int n = 0; n < cand.Length; n++)
                if (Mathf.Abs(cand[n].x) <= maxTurn && ClearTarget(g, head, Move(head, lens, cand[n])) * len >= 1.9f) return cand[n];
            return Vector2.zero;
        }

        /// <summary>The lens turned round her by <paramref name="c"/>.x degrees and lifted by c.y degrees of elevation (the same distance from her head).</summary>
        public static Vector3 Move(Vector3 head, Vector3 lens, Vector2 c)
        {
            if (c.x == 0f && c.y == 0f) return lens;
            Vector3 d = lens - head; float len = d.magnitude;
            if (len < 0.01f) return lens;
            d = Quaternion.Euler(0f, c.x, 0f) * d;
            Vector3 flat = new Vector3(d.x, 0f, d.z);
            if (flat.sqrMagnitude < 0.0001f) return lens;
            flat.Normalize();
            float el = Mathf.Min(80f, Mathf.Asin(Mathf.Clamp(d.y / len, -1f, 1f)) * Mathf.Rad2Deg + c.y);
            return head + (flat * Mathf.Cos(el * Mathf.Deg2Rad) + Vector3.up * Mathf.Sin(el * Mathf.Deg2Rad)) * len;
        }

        /// <summary>Where the lens settles for a wanted position: moved round if she is hemmed in, then shortened to the first free stretch. Used by the Editor check; FollowCamera does the same with smoothing.</summary>
        public static Vector3 Final(Cam360Set.VoxelGrid g, Vector3 head, Vector3 lens)
        {
            Vector3 c = Move(head, lens, Relocate(g, head, lens));
            return head + (c - head) * ClearTarget(g, head, c);
        }

        // ---------- CAM360I: a pulled-in lens looks level, not down at her feet ----------
        // When she stands against a wall or a shop front (often under its awning) the lens is pulled in to 1.3 m behind her head (MinDist), nearly level with it (the hub's own lens is only
        // 2.5 m up and 6 m back), and FollowCamera aims it at her feet (the aim blend runs out below a pull of 0.25): 53 degrees down. With 44 degrees of field of view the view then reaches only 24 to
        // 68 degrees below the horizon, so what is on the wall beyond her (a sticker, an E prompt pin, a townsperson ahead) is above the top edge. Under 3 m from her head the look pitch eases up to
        // StandPitch (20 degrees below the horizon; with the 7 degrees of tilt-up the view then runs from 13 degrees above to 35 below); the heading is unchanged, so she stays in the lower part of the
        // frame. The lens distance is FollowCamera's own smoothed one (pull-in), so it is smooth. Metres, not the pull-in share: the hub's lens is only 6 m out, so a full pull-in is a share of 0.21 there. The closest zoom is 3.6 m and the usual one 6 m or more, so a free lens (every open street) is returned unchanged.
        public const float StandPitch = 20f;                        // degrees below the horizon the pulled-in lens looks (was: at her feet, about 50). 20 chosen by a sweep over the hub stand points
        public const float StandMaxPitch = 65f;                     // a lens already looking steeply down (lifted over her) is left alone: she would leave the frame
        public const float StandFull = 2.0f, StandNone = 3.0f;      // lens distance from her head in metres: full effect at or under the first, none at or over the second

        /// <summary>How much of the pitch change applies for a lens this far (m) from her head (0 = none, 1 = all).</summary>
        public static float StandWeight(float dist) { return Mathf.Clamp01((StandNone - dist) / (StandNone - StandFull)); }

        /// <summary>The point the pulled-in lens aims at: the same heading as <paramref name="aim"/>, the look pitch eased from its steep value up to StandPitch by the weight for the lens's distance from <paramref name="head"/>. Unchanged for a lens StandNone or more from her head, for a look already at or under StandPitch or over StandMaxPitch, and for a lens straight over the aim.</summary>
        public static Vector3 AimPast(Vector3 aim, Vector3 lens, Vector3 head)
        {
            float k = StandWeight((lens - head).magnitude);
            if (k <= 0f) return aim;
            Vector3 d = aim - lens;
            float len = d.magnitude, hor = Mathf.Sqrt(d.x * d.x + d.z * d.z);
            if (len < 0.05f || hor < 0.05f) return aim;
            float pitch = Mathf.Atan2(-d.y, hor) * Mathf.Rad2Deg;   // degrees below the horizon
            if (pitch <= StandPitch || pitch > StandMaxPitch) return aim;
            float r = Mathf.Lerp(pitch, StandPitch, k) * Mathf.Deg2Rad;
            return lens + (new Vector3(d.x / hor, 0f, d.z / hor) * Mathf.Cos(r) - Vector3.up * Mathf.Sin(r)) * len;
        }

        /// <summary>For the test: along the line from her head to the lens (every 10 cm), -1 when it passes through a set voxel or under the ground, 0 when it only comes within the 0.3 m pad of one, 1 when it is clear. Test only.</summary>
        public static float Clearance(Vector3 head, Vector3 lens)
        {
            if (s_Grid == null) return 1f;
            float len = (lens - head).magnitude, best = 1f;
            bool own = OwnCell(s_Grid, head);
            for (float t = 0.3f; t <= len + 0.001f; t += 0.1f)
            {
                Vector3 p = Vector3.Lerp(head, lens, Mathf.Min(1f, t / Mathf.Max(0.01f, len)));
                if (own && t <= MinDist && p.y >= GroundMin && (SameCell(s_Grid, head, p) || !s_Grid.Solid(p.x, p.y, p.z, 0f))) continue;   // CAM360H: as ClearTarget
                own = false;
                if (p.y < GroundMin || s_Grid.Solid(p.x, p.y, p.z, 0f)) return -1f;
                if (s_Grid.Solid(p.x, p.y, p.z, Pad)) best = 0f;
            }
            return best;
        }
    }

    /// <summary>Test hook (only with ?wt_test, and only when the new camera is on): SendMessage('Cam360Hook','Cmd','state'|'set:yaw:pitch:zoom'|'close'|'wide'|'sweep'|'sweep:low'|'reset').</summary>
    public sealed class Cam360Hook : MonoBehaviour
    {
        public static void Make()
        {
            if (GameObject.Find("Cam360Hook") != null) return;
            var go = new GameObject("Cam360Hook");
            go.AddComponent<Cam360Hook>();
            DontDestroyOnLoad(go);
        }

        static string F(float v) { return v.ToString("0.00", CultureInfo.InvariantCulture); }
        static string V(Vector3 v) { return F(v.x) + ":" + F(v.y) + ":" + F(v.z); }

        public void Cmd(string cmd)
        {
            var fc = UnityEngine.Object.FindFirstObjectByType<FollowCamera>();
            if (fc == null) { Debug.Log("WT_CAM360 none"); return; }
            if (cmd == "state") Debug.Log(StateLine(fc));
            else if (cmd == "reset") { Cam360.Reset(); Cam360.ClearHand(); }
            else if (cmd.StartsWith("set:", StringComparison.Ordinal))
            {
                string[] a = cmd.Split(':');
                float y, p, z;
                if (a.Length >= 4 && float.TryParse(a[1], NumberStyles.Float, CultureInfo.InvariantCulture, out y) && float.TryParse(a[2], NumberStyles.Float, CultureInfo.InvariantCulture, out p) && float.TryParse(a[3], NumberStyles.Float, CultureInfo.InvariantCulture, out z))
                    Cam360.SnapTo(y, p, z);
            }
            else if (cmd.StartsWith("hand:", StringComparison.Ordinal))
            {
                string[] a = cmd.Split(':'); float y, p, z;
                if (a.Length >= 4 && float.TryParse(a[1], NumberStyles.Float, CultureInfo.InvariantCulture, out y) && float.TryParse(a[2], NumberStyles.Float, CultureInfo.InvariantCulture, out p) && float.TryParse(a[3], NumberStyles.Float, CultureInfo.InvariantCulture, out z)) Cam360.HandSet(y, p, z);
            }
            else if (cmd == "close") Cam360.SnapTo(Cam360.Yaw, Cam360.Pitch, Cam360.ZoomMin);
            else if (cmd.StartsWith("wideR:", StringComparison.Ordinal)) { float r; if (float.TryParse(cmd.Substring(6), NumberStyles.Float, CultureInfo.InvariantCulture, out r)) Cam360.WideOverride = r; }
            else if (cmd == "wide") Cam360.SnapTo(Cam360.Yaw, Cam360.Pitch, Cam360.ZoomMax);
            else if (cmd.StartsWith("pick:", StringComparison.Ordinal)) Pick(fc, cmd);
            else if (cmd == "line") Line(fc);
            else if (cmd.StartsWith("grid:", StringComparison.Ordinal)) GridDump(cmd);
            else if (cmd.StartsWith("sweep", StringComparison.Ordinal)) StartCoroutine(Sweep(fc, cmd.EndsWith(":low", StringComparison.Ordinal)));
        }

        /// <summary>Test only: "pick:x:y" (Unity screen pixels): where the ray through that pixel meets the ground (and 0.1, 0.3 and 0.6 m above it), and every small renderer near that point.</summary>
        static void Pick(FollowCamera fc, string cmd)
        {
            string[] a = cmd.Split(':'); float x, y; Camera c = fc.GetComponent<Camera>();
            if (c == null || a.Length < 3 || !float.TryParse(a[1], NumberStyles.Float, CultureInfo.InvariantCulture, out x) || !float.TryParse(a[2], NumberStyles.Float, CultureInfo.InvariantCulture, out y)) { Debug.Log("WT_CAM360_PICK bad"); return; }
            Ray r = c.ScreenPointToRay(new Vector3(x, y, 0f));
            foreach (float h in new[] { 0f, 0.1f, 0.3f, 0.6f })
            {
                float d; if (!new Plane(Vector3.up, new Vector3(0f, h, 0f)).Raycast(r, out d)) continue;
                Vector3 p = r.GetPoint(d);
                Debug.Log("WT_CAM360_PICK plane y=" + F(h) + " point=" + V(p));
                foreach (var mr in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    Bounds b = mr.bounds; b.Expand(0.5f);
                    if (!b.Contains(p) || mr.bounds.size.y > 1.2f) continue;
                    string mats = ""; foreach (var m in mr.sharedMaterials) mats += (m != null ? m.name + "/" + (m.shader != null ? m.shader.name : "?") : "null") + ",";
                    string path = mr.name; for (Transform t = mr.transform.parent; t != null; t = t.parent) path = t.name + "/" + path;
                    Debug.Log("WT_CAM360_PICK at y=" + F(h) + " " + path + " scene=" + mr.gameObject.scene.name + " active=" + (mr.gameObject.activeInHierarchy ? 1 : 0) + " enabled=" + (mr.enabled ? 1 : 0) + " ctr=" + V(mr.bounds.center) + " size=" + V(mr.bounds.size) + " mats=" + mats);
                }
            }
        }

        /// <summary>CAM360H, test only: the line from her head to the wanted lens, every 0.4 m: the first points that are solid (with the voxel and ground reasons) and what made them so.</summary>
        static void Line(FollowCamera fc)
        {
            Vector3 head = fc.target.position + Vector3.up * 1.5f, lens = fc.Want360;
            Cam360Set.VoxelGrid g = Cam360.CurrentGrid;
            float len = (lens - head).magnitude; int shown = 0; bool explained = false;
            Debug.Log("WT_CAM360_LINE head=" + V(head) + " want=" + V(lens) + " len=" + F(len) + " grid=" + (g != null ? g.scene + " x0=" + F(g.x0) + " z0=" + F(g.z0) + " cell=" + F(g.cell) + " w=" + g.w + " limit=" + (g.hasLimit ? 1 : 0) : "none"));
            for (float t = 0.4f; t <= len + 0.001f && shown < 4; t += 0.4f)
            {
                Vector3 p = head + (lens - head) * (t / Mathf.Max(0.01f, len));
                bool ground = p.y < 1.2f, vox = g != null && g.Solid(p.x, p.y, p.z, 0f), pad = g != null && g.Solid(p.x, p.y, p.z, 0.3f), outside = g != null && g.Outside(p.x, p.y, p.z);
                if (!ground && !pad) continue;
                Debug.Log("WT_CAM360_LINE hit t=" + F(t) + " p=" + V(p) + " ground=" + (ground ? 1 : 0) + " voxel=" + (vox ? 1 : 0) + " pad=" + (pad ? 1 : 0) + " outside=" + (outside ? 1 : 0));
                if (vox && !explained && Cam360Runtime.Wants(Cam360.SceneNow)) { explained = true; Cam360Runtime.Explain(Cam360.SceneNow, p); }   // the first real voxel hit
                shown++;
            }
            Debug.Log("WT_CAM360_LINE_DONE shown=" + shown);
        }

        /// <summary>CAM360H, test only: "grid:x:z:r": the map's columns round a point, one line per row, each column the set layers (y = 1 + layer) as a hex mask.</summary>
        static void GridDump(string cmd)
        {
            string[] a = cmd.Split(':'); float x, z; int r;
            Cam360Set.VoxelGrid g = Cam360.CurrentGrid;
            if (g == null || a.Length < 4 || !float.TryParse(a[1], NumberStyles.Float, CultureInfo.InvariantCulture, out x) || !float.TryParse(a[2], NumberStyles.Float, CultureInfo.InvariantCulture, out z) || !int.TryParse(a[3], out r)) { Debug.Log("WT_CAM360_GRID bad"); return; }
            int ci = Mathf.FloorToInt((x - g.x0) / g.cell), cj = Mathf.FloorToInt((z - g.z0) / g.cell);
            for (int j = cj + r; j >= cj - r; j--)
            {
                var sb = new System.Text.StringBuilder("WT_CAM360_GRID z=" + F(g.z0 + (j + 0.5f) * g.cell) + " x0=" + F(g.x0 + (ci - r + 0.5f) * g.cell) + " :");
                for (int i = ci - r; i <= ci + r; i++) { uint v = (i >= 0 && j >= 0 && i < g.w && j < g.h) ? g.occ[i + j * g.w] : 0u; sb.Append(' ').Append(v.ToString("x")); }
                Debug.Log(sb.ToString());
            }
        }

        static string StateLine(FollowCamera fc)
        {
            Camera c = fc.GetComponent<Camera>();
            Vector3 head = fc.target.position + Vector3.up * 1.5f;
            string frac = "0", scr = "0:0";
            if (c != null) { Vector3 a = c.WorldToScreenPoint(fc.target.position), b = c.WorldToScreenPoint(fc.target.position + Vector3.up * 1.5f); if (c.pixelHeight > 0) frac = F(Mathf.Abs(b.y - a.y) / c.pixelHeight); scr = F(a.x) + ":" + F(a.y); }
            return "WT_CAM360 state active=" + (Cam360.Active ? 1 : 0) + " yaw=" + F(Cam360.Yaw) + " pitch=" + F(Cam360.Pitch) + " zoom=" + F(Cam360.Zoom) + " zmin=" + F(Cam360.ZoomMin) + " zmax=" + F(Cam360.ZoomMax) + " scene=" + (Cam360.Active ? Cam360.SceneNow : fc.gameObject.scene.name) + " wide=" + F(Cam360.WideLimit)
                + " cam=" + V(fc.transform.position) + " her=" + V(fc.target.position) + " dist=" + F((fc.transform.position - head).magnitude) + " frac=" + frac + " clear=" + F(Cam360.Clearance(head, fc.transform.position))
                + " face=" + V(fc.target.forward) + " fs=" + Cam360.FollowDebug + " gait=" + fc.GaitLine + " cs=" + F(fc.Guard360) + " hidden=" + fc.HiddenCount + " fwd=" + V(fc.transform.forward) + " scr=" + scr + " sw=" + Screen.width + " sh=" + Screen.height;
        }

        /// <summary>36 angles x 3 zooms (close, middle, wide): the lens position and the clearance of the line from her head to it. ":low" also pushes the tilt to its lowest.</summary>
        IEnumerator Sweep(FollowCamera fc, bool low)
        {
            float[] zs = { Cam360.ZoomMin, Mathf.Sqrt(Cam360.ZoomMin * Cam360.ZoomMax), Cam360.ZoomMax };
            float minClear = 99f; int n = 0, inside = 0, hemmed = 0;
            for (int zi = 0; zi < 3; zi++)
                for (int a = 0; a < 36; a++)
                {
                    Cam360.SnapTo(a * 10f, low ? -40f : 0f, zs[zi]);
                    for (int f = 0; f < 4; f++) yield return null;
                    Vector3 head = fc.target.position + Vector3.up * 1.5f;
                    float c = Cam360.Clearance(head, fc.transform.position);
                    n++;
                    // CAM360D: a lens kept at the floor distance (she stands against something solid and the lens cannot come nearer than 1.3 m) is "hemmed", counted apart (the Editor check does the same)
                    if (c < 0f && (fc.transform.position - head).magnitude <= 1.45f) hemmed++;
                    else { if (c < 0f) inside++; minClear = Mathf.Min(minClear, c); }
                    Debug.Log("WT_CAM360_SWEEP yaw=" + (a * 10) + " zoom=" + F(zs[zi]) + " zi=" + zi + " low=" + (low ? 1 : 0) + " cam=" + V(fc.transform.position) + " dist=" + F((fc.transform.position - head).magnitude) + " clear=" + F(c) + " cs=" + F(fc.Guard360));
                }
            Cam360.Reset();
            Debug.Log("WT_CAM360_SWEEP_DONE low=" + (low ? 1 : 0) + " n=" + n + " inside=" + inside + " hemmed=" + hemmed + " minClear=" + F(minClear));
        }
    }
}
