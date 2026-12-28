using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace WorldTour.World
{
    /// <summary>
    /// CAM37: one third-person camera for every place. FollowCamera still owns the camera (framed views, fades, arrival tilt) and hands this its standard offset each frame;
    /// this turns, raises and zooms it round her, eases it behind her as she walks, keeps it out of walls, hides people who stand in front of the lens and keeps prompts on screen.
    /// The gestures are LOOK1's (MouseLook), the wall maps are LOOK1's, the collision steps are CAM360's. One off switch: <see cref="Off"/> = true, or ?cam37=off.
    /// </summary>
    public static class Cam37
    {
        public static bool Off = false;
        public static bool InvertX = false, InvertY = false;       // no settings screen for these yet
        public static float Speed = 1f;                            // drag and key turning
        public static bool AutoFollow = true;
        public static bool HidePeople = true;
        public static bool Keep = true;
        /// <summary>Far clip on the iPad while the view is not the standard one, metres (0 = leave it). Lower it if the iPad heap goes over its limit.</summary>
        public static float IpadFar = 70f;
        /// <summary>Set by Cam37Bridge from the settings: no turning by itself.</summary>
        public static bool ReducedMotion;

        const float KeyYawRate = 100f, KeyPitchRate = 45f, KeyZoomRate = 1.2f, FramedEase = 0.22f, DragEase = 0.045f, HomeEase = 0.16f;
        const float ShareEase = 0.22f, LiftEase = 0.3f;
        static float s_CsVel, s_NearSaved;
        static bool s_Moved;   // she has got somewhere during the key that is held now
        

        static bool s_Read, s_UrlOff, s_Test, s_Hook;
        static int s_DriveFrame = -10;
        static float s_Yaw, s_Pitch, s_Zoom = 1f, s_WantYaw, s_WantPitch, s_WantZoom = 1f, s_VYaw, s_VPitch, s_VZoom;
        static float s_SavedYaw, s_SavedPitch, s_SavedZoom = 1f, s_Head, s_Cs = 1f, s_Lift, s_LiftVel, s_FarSaved, s_FovAdd, s_BaseFov, s_PlaceTime;
        static bool s_Framed, s_Easing, s_HasRest, s_Signs, s_Signs2, s_Inside;
        static Vector3 s_Focus, s_FocusVel, s_Std, s_StdVel, s_SetPos, s_RestRel, s_LastFwd;
        static float s_MaxStep, s_MaxRate;   // the tests: the most the view turned in one frame (degrees), and per second
        static Quaternion s_RestRot = Quaternion.identity;
        static float s_R0 = 11f;
        static string s_Place = "";
        static Camera s_Cam;
        static Transform s_Her;
        static readonly Cam37Follow s_Follow = new Cam37Follow();
        static readonly Cam37Keys s_Keys = new Cam37Keys();
        static readonly Cam360Follow.Gait s_Gait = new Cam360Follow.Gait();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            s_Read = s_UrlOff = s_Test = s_Hook = false; s_DriveFrame = -10; ReducedMotion = false; s_Place = ""; s_Cam = null; s_Her = null;
            Standard(); s_FarSaved = 0f; s_FovAdd = 0f; s_People.Clear(); s_Walls.Clear(); Cam37Keep.Clear(); KeepZero();
        }

        static void Read()
        {
            if (s_Read) return;
            s_Read = true;
            string url = Application.absoluteURL ?? "";
            s_UrlOff = string.Equals(IpadProfile.Query(url, "cam37"), "off", StringComparison.OrdinalIgnoreCase);
            s_Test = url.IndexOf("wt_test", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        public static bool On { get { Read(); return !Off && !s_UrlOff; } }
        /// <summary>True when this camera placed the lens in this frame or the last.</summary>
        public static bool Driving { get { return On && Time.frameCount - s_DriveFrame <= 1; } }
        static float Wide { get { return IpadProfile.On ? Cam37Math.WideIpad : LiteLevel.On ? Cam37Math.WideLite : Cam37Math.WideStandard; } }
        static bool Turned { get { return s_Yaw != 0f || s_Pitch != 0f || s_Zoom != 1f; } }
        /// <summary>0 in the place's own view, 1 once it is really turned.</summary>
        public static float TurnedShare { get { return LookMath.Weight(s_Yaw, s_Pitch, s_Zoom); } }

        // ---------------------------------------------------------------- what she does by hand

        /// <summary>A drag or a key: degrees round and up.</summary>
        public static void Orbit(float dYaw, float dPitch)
        {
            if (s_Framed) return;
            dYaw *= InvertX ? -Speed : Speed; dPitch *= InvertY ? -Speed : Speed;
            if (dYaw == 0f && dPitch == 0f) return;
            var l = Cam37Math.Limits(s_Std, Wide);
            s_WantYaw += dYaw;
            s_WantPitch = Mathf.Clamp(s_WantPitch + dPitch, -l.PitchDown, l.PitchUp);
            s_Keys.HandTurned(dYaw); s_Follow.Hand(); s_Easing = false;
        }

        /// <summary>The wheel, a pinch or a key: a change of the logarithm of the distance.</summary>
        public static void ZoomBy(float dLog)
        {
            if (s_Framed || dLog == 0f) return;
            var l = Cam37Math.Limits(s_Std, Wide);
            s_WantZoom = Mathf.Clamp(s_WantZoom * Mathf.Exp(dLog), l.ZoomIn, l.ZoomOut);
            s_Follow.Hand(); s_Easing = false;
        }

        /// <summary>Home key, double right click, two-finger tap: the place's own view again, the short way round.</summary>
        public static void Recentre()
        {
            if (s_Framed) return;
            Unwind(); s_WantYaw = s_WantPitch = 0f; s_WantZoom = 1f; s_Easing = true; s_Follow.Hand();
        }

        /// <summary>Walking keys and joystick: away from the camera is "up".</summary>
        public static Vector3 WalkDir(Vector2 key) { return s_Keys.Dir(key, s_Head, Time.frameCount); }
        /// <summary>The camera's right vector as in the place's own view.</summary>
        public static Vector3 StandardRight(Vector3 camRight) { return LookMath.Unturn(camRight, Mathf.DeltaAngle(Cam37Math.Heading(s_Std), s_Head)); }

        static void Unwind() { float w = Mathf.DeltaAngle(0f, s_WantYaw), shift = s_WantYaw - w; s_WantYaw = w; s_Yaw -= shift; }
        static void Standard()
        {
            s_Yaw = s_Pitch = s_WantYaw = s_WantPitch = 0f; s_Zoom = s_WantZoom = 1f; s_VYaw = s_VPitch = s_VZoom = 0f;
            s_Framed = s_Easing = s_HasRest = false; s_Cs = 1f; s_CsVel = 0f; s_Moved = false; s_Lift = s_LiftVel = 0f; s_Follow.Reset(); s_Keys.Reset(); s_Gait.Reset();
        }

        // ---------------------------------------------------------------- the camera

        /// <summary>Where her view sits when the camera is handed back (only when it differs from the place's own view).</summary>
        public static bool TryRest(Transform her, string place, out Vector3 pos, out Quaternion rot)
        {
            pos = default(Vector3); rot = Quaternion.identity;
            if (!On || !s_HasRest || her == null || her != s_Her || place != s_Place) return false;
            pos = her.position + s_RestRel; rot = s_RestRot;
            return true;
        }

        /// <summary>Another script has the camera (a show, a shop, the wardrobe, a board, the bakery bench).</summary>
        public static void Frozen()
        {
            MouseLook.Cancel();
            Restore();
            KeepZero();
            ShowPeople();
        }

        /// <summary>Undoes what was borrowed from the camera: the far clip and the widened lens.</summary>
        static void Restore()
        {
            if (s_Cam == null) { s_FarSaved = 0f; s_FovAdd = 0f; s_NearSaved = 0f; return; }
            if (s_NearSaved > 0f) { s_Cam.nearClipPlane = s_NearSaved; s_NearSaved = 0f; }
            if (s_FarSaved > 0f) { s_Cam.farClipPlane = s_FarSaved; s_FarSaved = 0f; }
            if (s_FovAdd != 0f) { s_Cam.fieldOfView -= s_FovAdd; s_FovAdd = 0f; }
        }

        /// <summary>
        /// FollowCamera, once a frame. <paramref name="std"/>: the place's own lens offset from her; <paramref name="guarded"/>: the same after the place's own wall guard (used only while
        /// the view is standard); <paramref name="framed"/>: a battle or decorating (the place's own view, then hers again); <paramref name="held"/>: a card or panel (the view stands);
        /// <paramref name="flatGuard"/>: the old ground-plan wall guard, used where there is no wall map.
        /// </summary>
        public static void Drive(Camera cam, Transform her, PlayerController pc, Vector3 lead, Vector3 std, Vector3 guarded, float tilt, float smooth, string place, bool framed, bool held, float flatGuard)
        {
            if (cam == null || her == null) return;
            float dt = Time.unscaledDeltaTime;
            int frame = Time.frameCount;
            Vector3 want = her.position + lead;
            bool fresh = place != s_Place || cam != s_Cam || her != s_Her, resumed = frame - s_DriveFrame > 1;
            if (fresh)
            {
                Restore(); ShowPeople(); s_People.Clear(); s_Walls.Clear(); s_WallScans = 0;
                if (s_Place == Cam360Runtime.Brasswick && place != s_Place) MouseLook.DropGrid(s_Place);
                s_Place = place; s_Cam = cam; s_Her = her; s_BaseFov = cam.fieldOfView; Standard(); KeepZero(); Cam37Keep.Clear(); s_Signs = s_Signs2 = false; s_PlaceTime = Time.unscaledTime;
            }
            // a script that froze the camera while the lens was widened would hand the widened value back
            if (resumed && !fresh) cam.fieldOfView = s_BaseFov;
            if (fresh || resumed) { s_Std = std; s_StdVel = Vector3.zero; }
            s_Std = Vector3.SmoothDamp(s_Std, std, ref s_StdVel, smooth, 1000f, Mathf.Max(0.0001f, dt));
            s_R0 = s_Std.magnitude;
            s_DriveFrame = frame;
            if (!framed) MouseLook.MarkLive();
            if (s_Test && !s_Hook) { s_Hook = true; Cam37Hook.Make(); }

            // framed: the place's own view, and hers again afterwards
            if (framed && !s_Framed) { Unwind(); s_SavedYaw = s_WantYaw; s_SavedPitch = s_WantPitch; s_SavedZoom = s_WantZoom; s_WantYaw = s_WantPitch = 0f; s_WantZoom = 1f; s_Easing = true; }
            else if (!framed && s_Framed) { s_WantYaw = s_SavedYaw; s_WantPitch = s_SavedPitch; s_WantZoom = s_SavedZoom; s_Easing = true; }
            s_Framed = framed;
            if (held) MouseLook.Cancel();
            else if (!framed) Keys(dt);

            // follow: ease round behind her
            bool keyed = s_Keys.Held(frame), steering = pc != null && (keyed || pc.HasTarget);
            bool walking = Cam360Follow.Walking(s_Gait, her.position, Time.deltaTime, steering);
            // BUILD37: a held key that has taken her somewhere still counts while she is up against something, so the view comes round after a corner in a small room too
            if (!keyed) s_Moved = false; else if (walking) s_Moved = true;
            walking |= keyed && s_Moved;
            Vector3 f = her.forward;
            float heading = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg, behind = Mathf.DeltaAngle(Cam37Math.Heading(s_Std), heading);
            float turn = s_Follow.Step(dt, walking, heading, s_WantYaw, behind, AutoFollow && !ReducedMotion && !framed && !held && !LiteLevel.On);   // BUILD37: Lite does not swing the view (looking down a whole street cost 2.5x the draws)
            if (turn != 0f) { s_WantYaw += turn; s_Yaw += turn; }
            if (s_Follow.Swinging && s_WantPitch != 0f) { float p = Mathf.MoveTowards(s_WantPitch, 0f, 6f * dt); s_Pitch += p - s_WantPitch; s_WantPitch = p; }

            if (dt > 0f)
            {
                float ease = s_Framed || s_Easing ? (s_Framed ? FramedEase : HomeEase) : DragEase;
                s_Yaw = Mathf.SmoothDamp(s_Yaw, s_WantYaw, ref s_VYaw, ease, 2000f, dt);
                s_Pitch = Mathf.SmoothDamp(s_Pitch, s_WantPitch, ref s_VPitch, ease, 1000f, dt);
                s_Zoom = Mathf.Exp(Mathf.SmoothDamp(Mathf.Log(s_Zoom), Mathf.Log(s_WantZoom), ref s_VZoom, s_Framed || s_Easing ? ease : 0.09f, 100f, dt));
                if (Mathf.Abs(s_Yaw - s_WantYaw) < 0.05f && Mathf.Abs(s_Pitch - s_WantPitch) < 0.05f && Mathf.Abs(s_Zoom - s_WantZoom) < 0.001f)
                { s_Yaw = s_WantYaw; s_Pitch = s_WantPitch; s_Zoom = s_WantZoom; s_VYaw = s_VPitch = s_VZoom = 0f; s_Easing = false; }
                if (Mathf.Abs(s_WantYaw) > 720f) Unwind();
            }

            // the lens
            Transform tr = cam.transform;
            Vector3 off = Cam37Math.Offset(s_Std, s_Yaw, s_Pitch, s_Zoom);
            float h = Cam37Math.Pivot(s_Std, s_Pitch, s_Zoom);
            float turnedShare = LookMath.Weight(s_Yaw, s_Pitch, s_Zoom);   // 0 in the place's own view, 1 once it is really turned: no jump between the two
            off = Vector3.Lerp(guarded, off, turnedShare);
            s_Head = Cam37Math.Heading(off);
            if (fresh) { s_Focus = want; s_FocusVel = Vector3.zero; }
            else if (resumed || (tr.position - s_SetPos).sqrMagnitude > 0.0004f)
            {
                // somebody else moved the lens: glide on from where it is, unless that is nowhere near her
                Vector3 from = tr.position - off - Vector3.up * h;
                s_Focus = (from - want).sqrMagnitude < 36f ? from : want; s_FocusVel = Vector3.zero;
            }
            s_Focus = Vector3.SmoothDamp(s_Focus, want, ref s_FocusVel, smooth, Mathf.Infinity, Mathf.Max(0.0001f, Time.deltaTime));
            Vector3 up = Vector3.up * h;
            Vector3 head = her.position + Vector3.up * 1.5f;
            Vector3 lens = s_Focus + up + off;

            // the wall map is used (and in Brasswick made) only once the view is turned: the place's own view costs what it did. Rooms use none: their walls are drawn from inside only
            bool room = Cam37Math.IsRoomPlace(place);
            Cam360Set.VoxelGrid g = turnedShare > 0f && !room ? MouseLook.Grid(place) : null;
            bool hasMap = g != null && g.occ.Length > 0;
            Cam360.LowPass = true;   // BUILD37: low things do not pull or lift the lens (switched off again below)
            Cam37Math.Fit fit = Cam37Math.Settle(g, head, lens);
            Cam360.LowPass = false;
            if (fresh || resumed) { s_Lift = fit.Lift; s_LiftVel = 0f; }
            else s_Lift = Mathf.SmoothDamp(s_Lift, fit.Lift, ref s_LiftVel, LiftEase, 60f, Mathf.Max(0.0001f, dt));
            if (s_Lift > 0.01f) lens = Cam360.Move(head, lens, new Vector2(0f, s_Lift));
            float len = (lens - head).magnitude;
            float ct = room ? Mathf.Lerp(flatGuard, 1f, turnedShare) : hasMap ? Mathf.Lerp(flatGuard, fit.Share, turnedShare) : Mathf.Min(fit.Share, Mathf.Lerp(flatGuard, 1f, turnedShare));
            ct = Mathf.Max(ct, Mathf.Min(1f, Cam37Math.NearMin / Mathf.Max(0.1f, len)));   // never nearer than the minimum
            if (fresh || resumed) { s_Cs = ct; s_CsVel = 0f; }
            else s_Cs = Mathf.SmoothDamp(s_Cs, ct, ref s_CsVel, ShareEase, 2f, Mathf.Max(0.0001f, dt));
            s_Cs = Mathf.Clamp01(s_Cs);
            Vector3 pos = head + (lens - head) * s_Cs;
            pos.y = Mathf.Max(pos.y, Cam37Math.MinLensY);
            // passing through: what is behind the wall (the inside of a building) is cut away
            float near = fit.Through && turnedShare >= 1f ? Mathf.Clamp((pos - head).magnitude - fit.Wall - 0.3f, 0f, Mathf.Max(0f, (pos - head).magnitude - 1.6f)) : 0f;
            if (near > 0.3f) { if (s_NearSaved <= 0f) s_NearSaved = cam.nearClipPlane; cam.nearClipPlane = Mathf.Max(s_NearSaved, near); }
            else if (s_NearSaved > 0f) { cam.nearClipPlane = s_NearSaved; s_NearSaved = 0f; }

            // where it looks: the place's own heading; pulled in or raised, pitched so she is framed as before
            bool pulled = s_Cs < 0.999f || s_Lift > 0.01f;
            Vector3 look = -off;
            if (pulled && off.sqrMagnitude > 0.01f)
            {
                float p = Cam37Math.FramePitch(s_Focus + up + off, -off, pos, her.position) * Mathf.Deg2Rad, y = Cam37Math.Heading(off) * Mathf.Deg2Rad;
                look = new Vector3(Mathf.Sin(y) * Mathf.Cos(p), -Mathf.Sin(p), Mathf.Cos(y) * Mathf.Cos(p));
            }
            Quaternion rot = Quaternion.LookRotation(look, Vector3.up) * Quaternion.Euler(-(tilt * Mathf.Clamp01(2f - s_Zoom)), 0f, 0f);
            if (pulled || Turned) rot = MouseLook.KeepInView(rot, pos, her.position, cam.fieldOfView - s_FovAdd);

            s_HasRest = !framed && (Turned || pulled);
            if (!framed) { s_RestRel = pos - s_Focus; s_RestRot = rot; }

            tr.SetPositionAndRotation(pos, rot);
            s_SetPos = tr.position;
            if (s_WallScans == 0 || (s_WallScans == 1 && Time.unscaledTime - s_PlaceTime > 2f && s_Walls.Count == 0)) FindWalls();
            s_Inside = s_Walls.Count > 0 && InARoom(pos);
            KeepOnScreen(cam, her, held);
            if (s_Test && !fresh && !resumed && dt > 0f) { float a = Vector3.Angle(s_LastFwd, tr.forward); s_MaxStep = Mathf.Max(s_MaxStep, a); s_MaxRate = Mathf.Max(s_MaxRate, a / dt); }
            s_LastFwd = tr.forward;
            MouseLook.HideNear(Turned, pos);
            People(pos, her, framed);
            if (Turned) Signs();

            if (IpadProfile.On && IpadFar > 0f && Turned) { if (s_FarSaved <= 0f) s_FarSaved = cam.farClipPlane; cam.farClipPlane = Mathf.Min(s_FarSaved, IpadFar); }
            else if (s_FarSaved > 0f) { cam.farClipPlane = s_FarSaved; s_FarSaved = 0f; }
        }

        static void Keys(float dt)
        {
            var k = Keyboard.current;
            if (k == null) return;
            float yaw = (k.cKey.isPressed || k.periodKey.isPressed ? 1f : 0f) - (k.zKey.isPressed || k.commaKey.isPressed ? 1f : 0f);
            float pitch = (k.rKey.isPressed ? 1f : 0f) - (k.fKey.isPressed ? 1f : 0f);
            float zoom = (k.minusKey.isPressed || k.numpadMinusKey.isPressed ? 1f : 0f) - (k.equalsKey.isPressed || k.numpadPlusKey.isPressed ? 1f : 0f);
            float step = Mathf.Min(dt, 0.05f);
            if (yaw != 0f || pitch != 0f) Orbit(yaw * KeyYawRate * step, pitch * KeyPitchRate * step);
            if (zoom != 0f) ZoomBy(zoom * KeyZoomRate * step);
        }

        /// <summary>Signs are text on a board: from behind they would read backwards. Once when the view is first turned in a place, and once more for late arrivals.</summary>
        static void Signs()
        {
            if (!s_Signs) { s_Signs = true; MouseLook.FrontTextOnly(); }
            else if (!s_Signs2 && Time.unscaledTime - s_PlaceTime > 6f) { s_Signs2 = true; MouseLook.FrontTextOnly(); }
        }

        // ---------------------------------------------------------------- rooms with a near wall (ROOMS37's "NearWall37"): only the test line asks whether the lens is inside

        static readonly List<Bounds> s_Walls = new List<Bounds>();
        static int s_WallScans;

        static void FindWalls()
        {
            s_WallScans++;
            s_Walls.Clear();
            foreach (var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (t.name != "NearWall37") continue;
                bool any = false; var b = new Bounds();
                foreach (var mf in t.GetComponentsInChildren<MeshFilter>(true))
                {
                    var r = mf.GetComponent<MeshRenderer>();
                    if (r == null) continue;
                    if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
                }
                if (any) s_Walls.Add(b);
            }
        }

        static bool InARoom(Vector3 p)
        {
            for (int i = 0; i < s_Walls.Count; i++) { Bounds b = s_Walls[i]; if (p.y < b.max.y && p.z > b.min.z && p.z < b.min.z + 14f && p.x > b.min.x && p.x < b.max.x) return true; }
            return false;
        }

        // ---------------------------------------------------------------- people between the lens and her

        sealed class Person { public Transform T; public Renderer[] R; public bool[] Was; public bool Hidden; }
        static readonly List<Person> s_People = new List<Person>();
        static readonly HashSet<Animator> s_Known = new HashSet<Animator>();
        static float s_NextPeople;

        static void Scan(Transform her)
        {
            s_NextPeople = Time.unscaledTime + 2f;
            if (s_People.Count == 0) s_Known.Clear();
            foreach (var a in UnityEngine.Object.FindObjectsByType<Animator>(FindObjectsSortMode.None))
            {
                if (!s_Known.Add(a)) continue;
                Transform t = a.transform;
                string root = t.root.name;
                if (t == her || t.IsChildOf(her) || root == "Player" || root == FollowCamera.DogRootName) continue;
                var r = a.GetComponentsInChildren<Renderer>(true);
                if (r.Length == 0) continue;
                s_People.Add(new Person { T = t, R = r, Was = new bool[r.Length] });
            }
        }

        static void People(Vector3 lens, Transform her, bool framed)
        {
            if (!HidePeople || framed || (!Turned && s_Cs > 0.999f)) { ShowPeople(); return; }
            if (Time.unscaledTime >= s_NextPeople) Scan(her);
            Vector3 feet = her.position;
            for (int i = 0; i < s_People.Count; i++)
            {
                Person p = s_People[i];
                if (p.T == null) continue;
                Set(p, p.T.gameObject.activeInHierarchy && Cam37Math.PersonInWay(lens, feet, p.T.position, p.Hidden));
            }
        }

        static void Set(Person p, bool hide)
        {
            if (p.Hidden == hide) return;
            p.Hidden = hide;
            for (int i = 0; i < p.R.Length; i++)
            {
                Renderer r = p.R[i];
                if (r == null) continue;
                if (hide) { p.Was[i] = r.forceRenderingOff; r.forceRenderingOff = true; }
                else r.forceRenderingOff = p.Was[i];
            }
        }

        static void ShowPeople() { for (int i = 0; i < s_People.Count; i++) Set(s_People[i], false); }
        static int HiddenPeople { get { int n = 0; for (int i = 0; i < s_People.Count; i++) if (s_People[i].Hidden) n++; return n; } }

        // ---------------------------------------------------------------- prompts and click targets stay on screen (Cam37Keep, from CAM360K)

        static float s_KYaw, s_KLook, s_KFov, s_KYawV, s_KLookV, s_KFovV, s_TYaw, s_TLook, s_TFov, s_KeepNext;
        static int s_KeepCount;
        static PanelLensShift s_Shift;

        static void KeepZero() { s_KYaw = s_KLook = s_KFov = s_KYawV = s_KLookV = s_KFovV = s_TYaw = s_TLook = s_TFov = 0f; s_KeepCount = 0; s_KeepNext = 0f; }

        static void KeepOnScreen(Camera c, Transform her, bool held)
        {
            float now = Time.unscaledTime, dt = Time.unscaledDeltaTime;
            Transform tr = c.transform;
            if (now >= s_KeepNext)
            {
                s_KeepNext = now + 0.07f;
                bool battle;
                int n = Keep ? Cam37Keep.Gather(now, her.position, out battle) : 0;
                s_KeepCount = n; s_TYaw = s_TLook = s_TFov = 0f;
                if (n > 0 && !held)
                {
                    if (s_Shift == null) s_Shift = c.GetComponent<PanelLensShift>();
                    float shift = s_Shift != null ? Mathf.Max(s_Shift.Target, s_Shift.Current) : 0f;
                    Vector3 fw = tr.forward;
                    float yaw = Mathf.Atan2(fw.x, fw.z) * Mathf.Rad2Deg, pitch = Mathf.Asin(Mathf.Clamp(-fw.y, -1f, 1f)) * Mathf.Rad2Deg;
                    Cam37Keep.Result r = Cam37Keep.Solve(tr.position, yaw, pitch, c.fieldOfView - s_FovAdd, c.aspect > 0.1f ? c.aspect : 1.78f, shift, n);
                    // in the place's own view prompts are where they always were: it only helps once the view is turned or the lens pulled in
                    if (Turned || s_Cs < 0.999f) { s_TYaw = r.DYaw; s_TLook = r.DLook; s_TFov = r.DFov; }
                }
            }
            if (dt > 0f)
            {
                s_KYaw = Mathf.SmoothDamp(s_KYaw, s_TYaw, ref s_KYawV, 0.3f, 200f, dt);
                s_KLook = Mathf.SmoothDamp(s_KLook, s_TLook, ref s_KLookV, 0.3f, 200f, dt);
                s_KFov = Mathf.SmoothDamp(s_KFov, s_TFov, ref s_KFovV, 0.3f, 200f, dt);
            }
            if (Mathf.Abs(s_KYaw) > 0.05f || Mathf.Abs(s_KLook) > 0.05f)
            {
                Vector3 fw = tr.forward;
                float yaw = Mathf.Atan2(fw.x, fw.z) * Mathf.Rad2Deg, pitch = Mathf.Asin(Mathf.Clamp(-fw.y, -1f, 1f)) * Mathf.Rad2Deg;
                tr.rotation = Quaternion.Euler(pitch - s_KLook, yaw + s_KYaw, 0f);
            }
            float add = s_KFov < 0.05f ? 0f : s_KFov;
            if (Mathf.Abs(add - s_FovAdd) > 0.01f) { c.fieldOfView = c.fieldOfView - s_FovAdd + add; s_FovAdd = add; }
        }

        // ---------------------------------------------------------------- the test line

        static string F(float v) { return v.ToString("0.00", CultureInfo.InvariantCulture); }
        static string V(Vector3 v) { return F(v.x) + ":" + F(v.y) + ":" + F(v.z); }

        static int ClearLine(Vector3 head, Vector3 lens)
        {
            var g = s_Place.Length > 0 ? MouseLook.Grid(s_Place) : null;
            if (g == null) return 1;
            float len = (lens - head).magnitude;
            for (float t = 1.3f; t <= len + 0.001f; t += 0.1f)
            {
                Vector3 p = Vector3.Lerp(head, lens, Mathf.Min(1f, t / Mathf.Max(0.01f, len)));
                if (g.Solid(p.x, p.y, p.z, 0f) && !Cam360.Low(g, p)) return 0;   // BUILD37: a low thing may stand in the line (it no longer pulls the lens)
            }
            return 1;
        }

        internal static string StateLine()
        {
            var c = Camera.main;
            var pc = UnityEngine.Object.FindFirstObjectByType<PlayerController>();
            if (c == null || pc == null) return "WT_CAM37 none";
            Vector3 her = pc.transform.position, head = her + Vector3.up * 1.5f, s = c.WorldToScreenPoint(her + Vector3.up * 0.8f);
            string steps = " step=" + F(s_MaxStep) + " rate=" + F(s_MaxRate);
            s_MaxStep = s_MaxRate = 0f;
            return "WT_CAM37 state on=" + (On ? 1 : 0) + " active=" + (Driving ? 1 : 0) + " turned=" + (Turned ? 1 : 0) + " yaw=" + F(s_Yaw) + " pitch=" + F(s_Pitch) + " zoom=" + F(s_Zoom)
                + " place=" + (s_Place.Length > 0 ? s_Place : "-") + " cam=" + V(c.transform.position) + " fwd=" + V(c.transform.forward) + " her=" + V(her) + " dist=" + F((c.transform.position - head).magnitude)
                + " scr=" + F(s.x) + ":" + F(s.y) + " front=" + (s.z > 0f ? 1 : 0) + " clear=" + ClearLine(head, c.transform.position) + " pull=" + F(s_Cs) + " inside=" + (s_Inside ? 1 : 0) + " walls=" + s_Walls.Count
                + " keyyaw=" + F(s_Keys.Current(s_Head, Time.frameCount)) + " hidden=" + HiddenPeople + " keep=" + s_KeepCount + " framed=" + (s_Framed ? 1 : 0) + " swing=" + (s_Follow.Swinging ? 1 : 0) + " r0=" + F(s_R0) + steps + " sw=" + Screen.width + " sh=" + Screen.height;
        }

        internal static void TestSet(float yaw, float pitch, float zoom)
        {
            var l = Cam37Math.Limits(s_Std, Wide);
            s_WantYaw = s_Yaw = yaw;
            s_WantPitch = s_Pitch = Mathf.Clamp(pitch, -l.PitchDown, l.PitchUp);
            s_WantZoom = s_Zoom = Mathf.Clamp(zoom, l.ZoomIn, l.ZoomOut);
            s_VYaw = s_VPitch = s_VZoom = 0f; s_Cs = 1f; s_CsVel = 0f; s_Easing = false; s_Follow.Hand();
        }
    }

    /// <summary>Test hook (only with ?wt_test): SendMessage('Cam37Hook','Cmd','state' | 'set:yaw:pitch:zoom' | 'home' | 'pin:x:z' | 'her' | 'show:0' | 'show:1').</summary>
    public sealed class Cam37Hook : MonoBehaviour
    {
        public static void Make()
        {
            if (GameObject.Find("Cam37Hook") != null) return;
            var go = new GameObject("Cam37Hook");
            go.AddComponent<Cam37Hook>();
            DontDestroyOnLoad(go);
        }

        Renderer[] _her; ShadowCastingMode[] _was;

        /// <summary>For the "is she really seen" check: where her head and feet are on screen, and her drawing off (her shadow stays) and on again.</summary>
        void Her(string cmd)
        {
            var ci = CultureInfo.InvariantCulture;
            var pc = FindFirstObjectByType<PlayerController>();
            if (pc == null || Camera.main == null) { Debug.Log("WT_CAM37_HER none"); return; }
            if (cmd == "her")
            {
                Vector3 p = pc.transform.position, f = Camera.main.WorldToScreenPoint(p + Vector3.up * 0.05f), h = Camera.main.WorldToScreenPoint(p + Vector3.up * 1.65f);
                Debug.Log("WT_CAM37_HER head=" + h.x.ToString("0.0", ci) + ":" + h.y.ToString("0.0", ci) + " feet=" + f.x.ToString("0.0", ci) + ":" + f.y.ToString("0.0", ci)
                    + " front=" + (h.z > 0f && f.z > 0f ? 1 : 0) + " sw=" + Screen.width + " sh=" + Screen.height);
                return;
            }
            if (cmd == "show:0" && _her == null)
            {
                _her = pc.GetComponentsInChildren<Renderer>(); _was = new ShadowCastingMode[_her.Length];
                for (int i = 0; i < _her.Length; i++) { _was[i] = _her[i].shadowCastingMode; if (_was[i] == ShadowCastingMode.Off) _her[i].forceRenderingOff = true; else _her[i].shadowCastingMode = ShadowCastingMode.ShadowsOnly; }
            }
            else if (cmd == "show:1" && _her != null)
            {
                for (int i = 0; i < _her.Length; i++) if (_her[i] != null) { _her[i].shadowCastingMode = _was[i]; if (_was[i] == ShadowCastingMode.Off) _her[i].forceRenderingOff = false; }
                _her = null;
            }
        }

        public void Cmd(string cmd)
        {
            var ci = CultureInfo.InvariantCulture;
            if (cmd == "state") { Debug.Log(Cam37.StateLine()); return; }
            if (cmd == "home") { Cam37.Recentre(); return; }
            if (cmd == "her" || cmd == "show:0" || cmd == "show:1") { Her(cmd); return; }
            string[] a = cmd.Split(':');
            float x, y, z;
            if (a.Length == 4 && a[0] == "set" && float.TryParse(a[1], NumberStyles.Float, ci, out x) && float.TryParse(a[2], NumberStyles.Float, ci, out y) && float.TryParse(a[3], NumberStyles.Float, ci, out z)) Cam37.TestSet(x, y, z);
            else if (a.Length == 3 && a[0] == "pin" && float.TryParse(a[1], NumberStyles.Float, ci, out x) && float.TryParse(a[2], NumberStyles.Float, ci, out z) && Camera.main != null)
            {
                Vector3 s = Camera.main.WorldToScreenPoint(new Vector3(x, 0f, z));
                Debug.Log("WT_CAM37_PIN " + s.x.ToString("0.0", ci) + ":" + s.y.ToString("0.0", ci) + " front=" + (s.z > 0f ? 1 : 0));
            }
        }
    }
}
