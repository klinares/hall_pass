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
        /// <summary>CAM360D: the card's orbit camera switch (pushed each frame by Cam360Bridge in the Gameplay assembly, which can see GameSettings; this one cannot). A test page with cam360=on does not need it.</summary>
        public static bool SettingOn;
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
            if (!Available) return false;
            if (s_Set.GridFor(scene) == null) return false;
            return s_UrlOn || SettingOn;
        }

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
        static void ResetStatics() { s_Views.Clear(); Active = false; SettingOn = false; s_ResetReq = false; }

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
            s_Scene = scene;
            Yaw = tYaw = Pitch = tPitch = 0f; Zoom = tZoom = 1f; vYaw = vPitch = vZoom = 0f; s_Idle = 0f;
            Vector3 sv;
            if (s_Views.TryGetValue(scene, out sv)) { Yaw = tYaw = sv.x; Pitch = tPitch = sv.y; Zoom = tZoom = Mathf.Max(0.2f, sv.z); }   // CAM360D: the view she left this place with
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
        public static bool TakeSnap() { bool s = s_Snap; s_Snap = false; return s; }

        /// <summary>Reads the input and eases the state. <paramref name="clickWalking"/>: she is walking to a clicked spot (no keys down); then the view eases back behind her.</summary>
        public static void Tick(float dt, bool clickWalking, float headingYaw)
        {
            if (dt <= 0f) return;
            Cam360Dress.Poll();
            bool input = false;
            if (s_ResetReq) { s_ResetReq = false; Reset(); input = true; }
            if (!WorldInput.Paused)
            {
                var m = Mouse.current; var k = Keyboard.current;
                if (m != null)
                {
                    if (m.rightButton.isPressed)
                    {
                        Vector2 d = m.delta.ReadValue();
                        if (d.sqrMagnitude > 0.01f) { tYaw += d.x * 0.22f; tPitch -= d.y * 0.16f; input = true; }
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
                        tYaw -= Mathf.Clamp(n, -3f, 3f) * 7f; input = true;   // a two-finger sideways swipe
                    }
                    if (m.middleButton.wasPressedThisFrame) { Reset(); input = true; }
                }
                if (k != null)
                {
                    float turn = 0f, z = 0f;
                    if (k.zKey.isPressed || k.commaKey.isPressed) turn += 1f;
                    if (k.cKey.isPressed || k.periodKey.isPressed) turn -= 1f;
                    if (k.equalsKey.isPressed || k.numpadPlusKey.isPressed) z -= 1f;
                    if (k.minusKey.isPressed || k.numpadMinusKey.isPressed) z += 1f;
                    if (turn != 0f) { tYaw += turn * 90f * dt; input = true; }
                    if (z != 0f) { tZoom *= Mathf.Exp(z * 1.1f * dt); input = true; }
                    if (k.rKey.wasPressedThisFrame || k.homeKey.wasPressedThisFrame) { Reset(); input = true; }
                }
            }
            tZoom = Mathf.Clamp(tZoom, ZoomMin, ZoomMax);
            tPitch = Mathf.Clamp(tPitch, -40f, 40f);
            if (Mathf.Abs(tYaw) > 360f) tYaw = Mathf.Repeat(tYaw + 180f, 360f) - 180f;
            if (s_Scene.Length > 0) s_Views[s_Scene] = new Vector3(tYaw, tPitch, tZoom);
            if (input) s_Idle = 0f; else s_Idle += dt;
            // after a few seconds of walking to a click with no camera input, ease back behind her (the keys never do: their direction follows the view)
            if (!input && clickWalking && s_Idle > 3f)
            {
                tYaw += Mathf.Clamp(Mathf.DeltaAngle(tYaw, headingYaw), -35f * dt, 35f * dt);
                tPitch = Mathf.MoveTowards(tPitch, 0f, 12f * dt);
            }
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

        /// <summary>Walking keys relative to the view: W goes away from the lens. With the camera not under this control, or at rest, the same as before.</summary>
        public static Vector3 WalkDir(Vector2 key, Transform cam)
        {
            if (!Active || cam == null) return new Vector3(key.x, 0f, key.y).normalized;
            Vector3 f = cam.forward; f.y = 0f;
            if (f.sqrMagnitude < 0.0001f) return new Vector3(key.x, 0f, key.y).normalized;
            f.Normalize();
            Vector3 r = new Vector3(f.z, 0f, -f.x);
            return (f * key.y + r * key.x).normalized;
        }

        // ---------- collision: the lens never inside a wall, a building or the ground ----------
        const float Pad = 0.3f, Step = 0.4f, MinDist = 1.3f, GroundMin = 1.2f;

        /// <summary>Is a point inside something solid (or under the ground)?</summary>
        public static bool Solid(Cam360Set.VoxelGrid g, Vector3 p) { return g != null && (p.y < GroundMin || g.Solid(p.x, p.y, p.z, Pad)); }

        /// <summary>The share (0..1) of the way from her head to the wanted lens position the lens may go: the first stretch with solid things in it ends it.</summary>
        public static float ClearTarget(Vector3 head, Vector3 lens) { return ClearTarget(s_Grid, head, lens); }

        public static float ClearTarget(Cam360Set.VoxelGrid g, Vector3 head, Vector3 lens)
        {
            if (g == null) return 1f;
            Vector3 d = lens - head;
            float len = d.magnitude;
            if (len < 0.05f) return 1f;
            float min = Mathf.Min(1f, MinDist / len);
            Vector3 dir = d / len;
            float lastClear = 0f;
            for (float t = Step; t <= len + 0.001f; t += Step)
            {
                if (Solid(g, head + dir * t) || (t + Step > len && Solid(g, lens))) return Mathf.Clamp((lastClear - 0.05f) / len, min, 1f);
                lastClear = t;
            }
            if (Solid(g, lens)) return Mathf.Clamp((lastClear - 0.05f) / len, min, 1f);
            return 1f;
        }

        /// <summary>
        /// Hemmed in (she stands against a wall and the lens would have to come in nearer than about 1.9 m): the nearest way round. Tries turning the lens round her (up to half a turn) and
        /// lifting it, the smallest move first, and returns (turn degrees, lift degrees) of the first that leaves a free stretch of 1.9 m or more; zero when nothing is needed or nothing helps.
        /// </summary>
        public static Vector2 Relocate(Vector3 head, Vector3 lens) { return Relocate(s_Grid, head, lens); }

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

        public static Vector2 Relocate(Cam360Set.VoxelGrid g, Vector3 head, Vector3 lens)
        {
            if (g == null) return Vector2.zero;
            float len = (lens - head).magnitude;
            if (len < 0.5f || ClearTarget(g, head, lens) * len >= 1.9f) return Vector2.zero;
            var cand = Cand;
            for (int n = 0; n < cand.Length; n++)
                if (ClearTarget(g, head, Move(head, lens, cand[n])) * len >= 1.9f) return cand[n];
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

        /// <summary>For the test: along the line from her head to the lens (every 10 cm), -1 when it passes through a set voxel or under the ground, 0 when it only comes within the 0.3 m pad of one, 1 when it is clear. Test only.</summary>
        public static float Clearance(Vector3 head, Vector3 lens)
        {
            if (s_Grid == null) return 1f;
            float len = (lens - head).magnitude, best = 1f;
            for (float t = 0.3f; t <= len + 0.001f; t += 0.1f)
            {
                Vector3 p = Vector3.Lerp(head, lens, Mathf.Min(1f, t / Mathf.Max(0.01f, len)));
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
            else if (cmd == "reset") Cam360.Reset();
            else if (cmd.StartsWith("set:", StringComparison.Ordinal))
            {
                string[] a = cmd.Split(':');
                float y, p, z;
                if (a.Length >= 4 && float.TryParse(a[1], NumberStyles.Float, CultureInfo.InvariantCulture, out y) && float.TryParse(a[2], NumberStyles.Float, CultureInfo.InvariantCulture, out p) && float.TryParse(a[3], NumberStyles.Float, CultureInfo.InvariantCulture, out z))
                    Cam360.SnapTo(y, p, z);
            }
            else if (cmd == "close") Cam360.SnapTo(Cam360.Yaw, Cam360.Pitch, Cam360.ZoomMin);
            else if (cmd.StartsWith("wideR:", StringComparison.Ordinal)) { float r; if (float.TryParse(cmd.Substring(6), NumberStyles.Float, CultureInfo.InvariantCulture, out r)) Cam360.WideOverride = r; }
            else if (cmd == "wide") Cam360.SnapTo(Cam360.Yaw, Cam360.Pitch, Cam360.ZoomMax);
            else if (cmd.StartsWith("pick:", StringComparison.Ordinal)) Pick(fc, cmd);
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

        static string StateLine(FollowCamera fc)
        {
            Camera c = fc.GetComponent<Camera>();
            Vector3 head = fc.target.position + Vector3.up * 1.5f;
            string frac = "0", scr = "0:0";
            if (c != null) { Vector3 a = c.WorldToScreenPoint(fc.target.position), b = c.WorldToScreenPoint(fc.target.position + Vector3.up * 1.5f); if (c.pixelHeight > 0) frac = F(Mathf.Abs(b.y - a.y) / c.pixelHeight); scr = F(a.x) + ":" + F(a.y); }
            return "WT_CAM360 state active=" + (Cam360.Active ? 1 : 0) + " yaw=" + F(Cam360.Yaw) + " pitch=" + F(Cam360.Pitch) + " zoom=" + F(Cam360.Zoom) + " zmin=" + F(Cam360.ZoomMin) + " zmax=" + F(Cam360.ZoomMax) + " scene=" + fc.gameObject.scene.name + " wide=" + F(Cam360.WideLimit)
                + " cam=" + V(fc.transform.position) + " her=" + V(fc.target.position) + " dist=" + F((fc.transform.position - head).magnitude) + " frac=" + frac + " clear=" + F(Cam360.Clearance(head, fc.transform.position))
                + " cs=" + F(fc.Guard360) + " hidden=" + fc.HiddenCount + " fwd=" + V(fc.transform.forward) + " scr=" + scr + " sw=" + Screen.width + " sh=" + Screen.height;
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
