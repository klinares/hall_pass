using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace WorldTour.World
{
    /// <summary>WASD or arrow keys, plus click to move (a ray from the camera against the y=0 plane, no Physics).</summary>
    public class PlayerController : MonoBehaviour
    {
        public Camera cam;
        public float speed = 5f;
        public float bounds = 13.5f;
        public Transform marker;
        [Tooltip("Phase 12 (LIVE12): the click marker's width in metres (it pulses about 11% round it). 0.7 for the 1.72 m chibi Star; the build sets 0.55 for the 1.50 m Star when the new characters are on (BuildWeb.Char12Default).")]
        public float markerSize = 0.7f;
        [Tooltip("Optional. Found on the figure when empty. Gets the float parameter \"Speed\" (0 idle, about 5 at a run).")]
        public Animator animator;
        public float planarSpeed { get; private set; }
        /// <summary>True while she is walking toward a clicked point.</summary>
        public bool HasTarget { get { return hasTarget; } }
        /// <summary>12.2 (FIX12): where the click walk is going (meaningful while <see cref="HasTarget"/>).</summary>
        public Vector3 WalkTarget { get { return target; } }

        /// <summary>Metres kept clear of a blocker when planning a click path (a little more than the 0.35 m the walk pushes out by).</summary>
        public const float PlanMargin = 0.4f;
        /// <summary>The margin used when she is wedged in a notch the full margin sees as solid (just under the walk's own margin).</summary>
        public const float TightMargin = 0.3595f;
        /// <summary>A step that ends closer than this to a blocker was a push-out that did not resolve (see <see cref="Obstacle.SlideStep"/>); a hair under <see cref="WalkMargin"/>.</summary>
        public const float StepMargin = 0.3595f;
        /// <summary>Metres the walk keeps from a blocker (10B: 0.36, was 0.35; the 0.01 gives the step test above and the tight plan room to tell a resolved push-out from a squeezed one).</summary>
        public const float WalkMargin = 0.36f;
        /// <summary>Where the last click path ended up: the click itself, or the nearest reachable spot when it was closed off.</summary>
        public bool LastPathReached { get; private set; } = true;

        bool hasTarget;
        int lastPausedFrame = -10;
        float blockedFor;
        int replans;
        Vector3 target;
        List<Vector3> path = new List<Vector3>();
        int pathIndex;
        static readonly Plane Ground = new Plane(Vector3.up, Vector3.zero);

        System.Func<Vector3, Vector3> pushOutFn;
        System.Func<Vector3, bool> blockedFn;

        void Awake()
        {
            pushOutFn = p => Obstacle.PushOut(Clamp(p), WalkMargin);   // made once: a closure built every frame would allocate every frame
            blockedFn = p => Obstacle.IsBlocked(p, StepMargin);
            if (animator == null) animator = GetComponentInChildren<Animator>();
        }

        /// <summary>Walks to a ground point as if it had been clicked (phase 8.1: click on a crew member, walk up to them).</summary>
        public void WalkTo(Vector3 point)
        {
            SetTarget(point);
        }

        /// <summary>Plans a path over the flat ground round every obstacle and keep-out box (A* on a grid, see <see cref="PathGrid"/>) and starts along it.</summary>
        void SetTarget(Vector3 point)
        {
            target = Obstacle.PushOut(Clamp(point), PlanMargin + 0.05f);
            replans = 0; blockedFor = 0f;
            Plan();
        }

        void Plan()
        {
            bool reached;
            path = PathGrid.FindEscaping(transform.position, target, bounds, Obstacle.IsBlocked, PlanMargin, TightMargin, out reached);
            pathIndex = 0;
            LastPathReached = reached;
            if (path.Count == 0) path.Add(target);   // boxed in where she stands: walk straight and let the push-out sort it
            if (!reached) target = path[path.Count - 1];   // closed off: walk to the nearest spot she can reach
            hasTarget = true;
        }

        public void StopWalking() { hasTarget = false; }

        /// <summary>Puts her on a ground point at once (loading a saved position, travel).</summary>
        public void Place(Vector3 point)
        {
            hasTarget = false;
            Vector3 p = Clamp(point);
            transform.position = p;
        }

        /// <summary>Turns her toward a point on the ground without walking.</summary>
        public void Face(Vector3 point)
        {
            Vector3 to = point - transform.position; to.y = 0;
            if (to.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(to.normalized, Vector3.up);
        }

        void Update()
        {
            if (WorldInput.Paused)
            {
                hasTarget = false;
                planarSpeed = 0f;
                AnimSafe.Float(animator, "Speed", 0f);
                lastPausedFrame = Time.frameCount;
                MouseLook.Cancel();   // LOOK1: a held button or finger does nothing more
                if (marker != null) marker.gameObject.SetActive(false);
                return;
            }

            Vector2 key = ReadKeys();
            Vector3 move = Vector3.zero;
            float stickScale = 1f;
            TouchInput.Poll();
            if (key.sqrMagnitude <= 0.01f && TouchInput.Stick.sqrMagnitude > 0.0001f)
            {
                key = TouchInput.Stick;   // Stage 21: the on-screen joystick (analog; full push = key speed)
                stickScale = Mathf.Clamp01(key.magnitude);
                key = key.normalized;
            }

            var mouse = Mouse.current;
            // a click, or (Stage 21) a finger tap: both go down the same pick path below
            bool pressed = false, fromTouch = false; Vector2 sp = default(Vector2);
            // LOOK1: with the mouse look on, a left press that stays put is a click when it is let go, one that moves turns the view
            bool clicked; Vector2 at;
            if (MouseLook.PollMouse(mouse, Time.frameCount - lastPausedFrame <= 1, out clicked, out at)) { if (clicked) { pressed = true; sp = at; } }
            else if (mouse != null && mouse.leftButton.wasPressedThisFrame) { pressed = true; sp = mouse.position.ReadValue(); }
            if (!pressed && TouchInput.Tap) { pressed = true; fromTouch = true; sp = TouchInput.TapPos; }
            if (pressed && cam != null)
            {
                TouchInput.CurrentIsTouch = fromTouch;
                // the click that closed a card or a panel arrives in the first frame the world is hers again (a quick click is down and up in one frame): it must not also walk her
                bool closedACard = Time.frameCount - lastPausedFrame <= 1;
                bool onUi = !closedACard && WorldInput.ClickIsOnUi != null && WorldInput.ClickIsOnUi(sp);
                bool used = !closedACard && !onUi && WorldInput.ClickUsed != null && WorldInput.ClickUsed(sp);
                if (WorldInput.TapLog) Debug.Log("WT_TAP at=" + Mathf.RoundToInt(sp.x) + ":" + Mathf.RoundToInt(Screen.height - sp.y) + " touch=" + fromTouch + " ui=" + onUi + " used=" + used + " card=" + closedACard);
                if (!onUi && !used && !closedACard)
                {
                    Ray ray = cam.ScreenPointToRay(sp);
                    if (Ground.Raycast(ray, out float t))
                    {
                        SetTarget(ray.GetPoint(t));
                    }
                }
                TouchInput.CurrentIsTouch = false;
            }

            if (key.sqrMagnitude > 0.01f)
            {
                hasTarget = false;
                move = MouseLook.Turned ? MouseLook.WalkDir(key) : Cam360.WalkDir(key, cam != null ? cam.transform : null);   // LOOK1: away from the lens, as seen on screen
            }
            else if (hasTarget)
            {
                Vector3 to = target - transform.position; to.y = 0;
                // pass the waypoints (0.25 m is near enough to turn), then the target itself (0.12 m)
                while (pathIndex < path.Count - 1 && FlatDistance(transform.position, path[pathIndex]) < 0.25f) pathIndex++;
                if (to.magnitude < 0.12f) hasTarget = false;
                else
                {
                    Vector3 aim = (pathIndex < path.Count ? path[pathIndex] : target) - transform.position; aim.y = 0;
                    move = aim.sqrMagnitude > 0.0001f ? aim.normalized : to.normalized;
                }
            }

            Vector3 before = transform.position;
            Vector3 delta = move * (speed * stickScale * Time.deltaTime);
            Vector3 pos = Obstacle.SlideStep(before, delta, pushOutFn, blockedFn);
            pos.y = 0;
            transform.position = pos;

            planarSpeed = (pos - before).magnitude / Mathf.Max(Time.deltaTime, 0.0001f);
            AnimSafe.Float(animator, "Speed", planarSpeed);
            // Held up on the way (the crowd grew, a prop moved): plan again from here, a few times, then give up on it
            if (hasTarget && move.sqrMagnitude > 0 && planarSpeed < speed * 0.15f)
            {
                blockedFor += Time.deltaTime;
                if (blockedFor > 0.4f)
                {
                    blockedFor = 0f;
                    if (replans >= 3) hasTarget = false;
                    else { replans++; Plan(); }
                }
            }
            else if (planarSpeed > speed * 0.5f) blockedFor = 0f;

            if (move.sqrMagnitude > 0.0001f)
            {
                Quaternion want = Quaternion.LookRotation(move, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, want, 1f - Mathf.Exp(-14f * Time.deltaTime));
            }

            if (marker != null)
            {
                marker.gameObject.SetActive(hasTarget);
                if (hasTarget)
                {
                    marker.position = new Vector3(target.x, 0.03f, target.z);
                    float s = markerSize + 0.08f * (markerSize / 0.7f) * Mathf.Sin(Time.time * 6f);
                    marker.localScale = new Vector3(s, 0.02f, s);
                }
            }
        }

        static float FlatDistance(Vector3 a, Vector3 b) { a.y = 0; b.y = 0; return Vector3.Distance(a, b); }

        Vector3 Clamp(Vector3 p)
        {
            p.x = Mathf.Clamp(p.x, -bounds, bounds);
            p.z = Mathf.Clamp(p.z, -bounds, bounds);
            p.y = 0;
            return p;
        }

        static Vector2 ReadKeys()
        {
            var k = Keyboard.current;
            if (k == null) return Vector2.zero;
            float x = 0, z = 0;
            if (k.aKey.isPressed || k.leftArrowKey.isPressed) x -= 1;
            if (k.dKey.isPressed || k.rightArrowKey.isPressed) x += 1;
            if (k.sKey.isPressed || k.downArrowKey.isPressed) z -= 1;
            if (k.wKey.isPressed || k.upArrowKey.isPressed) z += 1;
            return new Vector2(x, z);
        }
    }
}
