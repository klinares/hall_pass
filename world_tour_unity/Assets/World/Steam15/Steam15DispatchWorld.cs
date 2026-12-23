using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Scripting;
using WorldTour.Game.Prefs;
using WorldTour.World.Gameplay;

namespace WorldTour.World.Steam15
{
    /// <summary>
    /// STEAM15M3: the dispatcher's desk on the central platform of the station hall (Brasswick), built at run time from our own meshes (no CreatePrimitive, no collider class, nothing in the scene bundle): a departures board with four platform lamps (green free, red busy) and their numbers, a desk with a brass lever, and a station clock
    /// (twelve ticks and two hands) on a post. The desk stands at the east edge of the platform (x about 22.9), its front towards the west side where she stands, so the locomotive on the east track is in view beyond it. A right answer sends a train: six smoke puffs rise from the locomotive's chimney
    /// (still puffs, no motion, on Lite and with reduced motion). The clock and the lamps show each question's own time and platforms. All static meshes except the puffs: free on Lite.
    /// </summary>
    public sealed class Steam15DispatchWorld
    {
        /// <summary>Where the desk's centre may stand on the platform (the first one whose standing place is standable on the walk mask is used).</summary>
        public static readonly Vector2[] DeskSpots = { new Vector2(23.4f, 14.2f), new Vector2(24.6f, 14.2f), new Vector2(23.4f, 13.6f), new Vector2(24.6f, 13.6f) };   // on the forecourt in front of the station hall (the walk mask reaches it; the central platform behind the hall front does not)
        public const float Reach = 1.2f;   // she stands this far west of the desk centre

        public Transform Root, Desk, HourHand, MinuteHand;
        public Vector3 DeskPos;
        public Vector3 ChimneyPos;
        public Steam15DispatchPuffs Puffs;
        readonly List<Transform> _lamps = new List<Transform>();
        Steam15ActKit _kit; Transform _lever;
        public int LampCount { get { return _lamps.Count; } }
        public int ClockMinutes { get; private set; }
        readonly bool[] _lampBusy = new bool[4];
        public bool LampBusy(int platformIndex) { return platformIndex >= 0 && platformIndex < 4 && _lampBusy[platformIndex]; }

        /// <summary>The hands' angles in degrees clockwise from twelve for a time in minutes after midnight (pure: the tests check them).</summary>
        public static void HandAngles(int minutes, out float hourDeg, out float minuteDeg)
        {
            minutes = ((minutes % 1440) + 1440) % 1440; hourDeg = (minutes % 720) * 0.5f; minuteDeg = (minutes % 60) * 6f;
        }

        public static Steam15DispatchWorld Build(Transform parent, Material plain, Steam15Place place)
        {
            var w = new Steam15DispatchWorld { _kit = new Steam15ActKit(plain) };
            var root = new GameObject("Steam15DispatchWorks").transform; root.SetParent(parent, false); w.Root = root;
            Vector2 spot = DeskSpots[0]; bool found = place == null;
            if (place != null)
                foreach (Vector2 s in DeskSpots)
                    if (place.IsStandable(new Vector3(s.x - Reach, 0f, s.y), 0.5f) && place.IsStandable(new Vector3(s.x, 0f, s.y), 0.1f)) { spot = s; found = true; break; }
            if (!found) { Object.Destroy(root.gameObject); return null; }
            Vector3 p = new Vector3(spot.x, 0f, spot.y); p.y = place != null ? place.GroundAt(p) : 0f; w.DeskPos = p;
            // the group faces west: its local -z side is the front (the reader's side), local +x runs south
            var g = new GameObject("DispatchDesk").transform; g.SetParent(root, false); g.position = p; g.rotation = Quaternion.Euler(0f, 90f, 0f); w.Desk = g;
            Steam15ActKit k = w._kit;
            // the desk
            k.Cube(g, "Foot", new Vector3(0f, 0.08f, 0f), new Vector3(1.2f, 0.16f, 0.8f), Steam15ActKit.Iron);
            k.Cube(g, "Body", new Vector3(0f, 0.55f, 0.05f), new Vector3(1.1f, 0.8f, 0.55f), Steam15ActKit.DarkWood);
            var top = k.Cube(g, "Top", new Vector3(0f, 1.0f, -0.02f), new Vector3(1.2f, 0.08f, 0.7f), Steam15ActKit.Brass); top.localRotation = Quaternion.Euler(-12f, 0f, 0f);
            w._lever = k.Rod(g, "Lever", new Vector3(0.3f, 1.2f, -0.08f), new Vector3(0.07f, 0.07f, 0.4f), Steam15ActKit.Iron); w._lever.localRotation = Quaternion.Euler(-50f, 0f, 0f);
            k.Cube(g, "Knob", new Vector3(0.3f, 1.38f, -0.2f), new Vector3(0.13f, 0.13f, 0.13f), Steam15ActKit.Wine);
            k.Cube(g, "Ticket", new Vector3(-0.3f, 1.06f, -0.12f), new Vector3(0.3f, 0.02f, 0.2f), Steam15ActKit.Cream);
            // the departures board: a tall frame to the north of the desk with four lamps and the platform numbers
            var board = new GameObject("DepartureBoard").transform; board.SetParent(g, false); board.localPosition = new Vector3(-1.5f, 0f, 0f);
            k.Cube(board, "Post", new Vector3(0f, 1.2f, 0.12f), new Vector3(0.14f, 2.4f, 0.14f), Steam15ActKit.Iron);
            k.Cube(board, "Panel", new Vector3(0f, 1.75f, 0.02f), new Vector3(1.1f, 1.4f, 0.1f), Steam15ActKit.Iron);
            k.Cube(board, "Rim", new Vector3(0f, 2.5f, 0.0f), new Vector3(1.2f, 0.1f, 0.2f), Steam15ActKit.Brass);
            for (int i = 0; i < 4; i++)
            {
                float y = 2.2f - i * 0.32f;
                var lamp = k.Rod(board, "Lamp" + (i + 1), new Vector3(0.28f, y, -0.06f), new Vector3(0.2f, 0.2f, 0.06f), Steam15ActKit.Green); w._lamps.Add(lamp);
                k.Part(board, "Num" + (i + 1), Steam15ActKit.Number(i + 1), new Vector3(-0.2f, y, -0.06f), new Vector3(0.2f, 0.24f, 1f), Steam15ActKit.White);
            }
            // the station clock on a post to the south of the desk
            var clock = new GameObject("StationClock").transform; clock.SetParent(g, false); clock.localPosition = new Vector3(1.6f, 0f, 0f);
            k.Cube(clock, "Post", new Vector3(0f, 1.3f, 0.1f), new Vector3(0.14f, 2.6f, 0.14f), Steam15ActKit.Iron);
            k.Rod(clock, "Rim", new Vector3(0f, 2.55f, 0f), new Vector3(0.95f, 0.95f, 0.1f), Steam15ActKit.Brass);
            k.Rod(clock, "Face", new Vector3(0f, 2.55f, -0.04f), new Vector3(0.82f, 0.82f, 0.06f), Steam15ActKit.Cream);
            for (int h = 0; h < 12; h++)
            {
                float a = h * 30f * Mathf.Deg2Rad; bool big = h % 3 == 0; float r = 0.33f;
                var t = k.Cube(clock, "Tick" + h, new Vector3(Mathf.Sin(a) * r, 2.55f + Mathf.Cos(a) * r, -0.08f), new Vector3(big ? 0.06f : 0.035f, big ? 0.13f : 0.08f, 0.02f), Steam15ActKit.Iron);
                t.localRotation = Quaternion.Euler(0f, 0f, -h * 30f);
            }
            w.HourHand = w.Hand(clock, "HourHand", 0.2f, 0.06f, Steam15ActKit.Iron, -0.1f); w.MinuteHand = w.Hand(clock, "MinuteHand", 0.3f, 0.04f, Steam15ActKit.Wine, -0.12f);
            // she cannot walk through the desk
            foreach (float lx in new[] { -1.5f, 0f, 1.6f }) { var o = new GameObject("Block"); o.transform.SetParent(g, false); o.transform.localPosition = new Vector3(lx, 0f, 0f); o.AddComponent<Obstacle>().radius = 0.5f; }
            // the locomotive's chimney, found by the locomotive's own bounds (a fallback over the east track when it is not found)
            w.ChimneyPos = FindChimney();
            var pgo = new GameObject("Puffs"); pgo.transform.SetParent(root, false);
            w.Puffs = pgo.AddComponent<Steam15DispatchPuffs>(); w.Puffs.Setup(k, w.ChimneyPos);
            w.SetClock(12 * 60); w.SetLamps(null, 4);
            return w;
        }

        /// <summary>A clock hand: a pivot at the clock's centre with a bar that points up (twelve o'clock) from it; turning the pivot turns the hand.</summary>
        Transform Hand(Transform clock, string name, float len, float thick, Color c, float z)
        {
            var pivot = new GameObject(name).transform; pivot.SetParent(clock, false); pivot.localPosition = new Vector3(0f, 2.55f, z);
            _kit.Cube(pivot, "Bar", new Vector3(0f, len * 0.5f, 0f), new Vector3(thick, len, 0.02f), c);
            return pivot;
        }

        static Vector3 FindChimney()
        {
            var loco = GameObject.Find("Steam_Locomotive");
            if (loco != null)
            {
                Bounds b = new Bounds(); bool any = false;
                foreach (Renderer r in loco.GetComponentsInChildren<Renderer>()) { if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); }
                if (any) return new Vector3(b.center.x, b.max.y + 0.2f, b.min.z + b.size.z * 0.8f);
            }
            return new Vector3(25.8f, 3.4f, 32.0f);
        }

        /// <summary>The hands show the time (minutes after midnight).</summary>
        public void SetClock(int minutes)
        {
            ClockMinutes = ((minutes % 1440) + 1440) % 1440;
            float h, m; HandAngles(ClockMinutes, out h, out m);
            if (HourHand != null) HourHand.localRotation = Quaternion.Euler(0f, 0f, -h);
            if (MinuteHand != null) MinuteHand.localRotation = Quaternion.Euler(0f, 0f, -m);
        }

        /// <summary>The four lamps: red for a platform in <paramref name="busy"/> (1 to 4), green for the others, dark for the platforms beyond <paramref name="platforms"/>.</summary>
        public void SetLamps(List<int> busy, int platforms)
        {
            for (int i = 0; i < _lamps.Count; i++)
            {
                bool dark = i + 1 > platforms, red = busy != null && busy.Contains(i + 1);
                _lampBusy[i] = red && !dark;
                _kit.Tint(_lamps[i], dark ? Steam15ActKit.Iron : red ? Steam15ActKit.Red : Steam15ActKit.Green);
            }
        }

        /// <summary>ART-G: the platforms in use by the question, none said to be busy or free; dark beyond them.</summary>
        public void SetWaiting(int platforms)
        {
            for (int i = 0; i < _lamps.Count; i++) { _lampBusy[i] = false; _kit.Tint(_lamps[i], i + 1 > platforms ? Steam15ActKit.Iron : Steam15ActKit.Cream); }
        }

        /// <summary>A train is sent: the lever goes down and the locomotive puffs.</summary>
        public void Depart() { if (_lever != null) _lever.localRotation = Quaternion.Euler(-50f, 0f, 0f); if (Puffs != null) Puffs.Fire(); }

        public void Destroy() { if (Root != null) Object.Destroy(Root.gameObject); Root = null; }
    }

    /// <summary>
    /// STEAM15M3: the locomotive's smoke puffs: six small spheres that rise from the chimney, grow and vanish over 2.4 seconds when a train is sent. On Lite and with reduced motion they do not move: three still puffs stand over the chimney for 1.5 seconds and go. Six transforms.
    /// </summary>
    [Preserve]
    public sealed class Steam15DispatchPuffs : MonoBehaviour
    {
        const int Count = 6; const float Life = 2.4f, StillLife = 1.5f;
        readonly Transform[] _p = new Transform[Count];
        Vector3 _from; float _t = -1f; bool _still;
        public int Fired { get; private set; }
        public bool Active { get { return _t >= 0f; } }
        public int VisibleCount { get { int n = 0; foreach (Transform t in _p) if (t != null && t.gameObject.activeSelf) n++; return n; } }

        public void Setup(Steam15ActKit kit, Vector3 from)
        {
            _from = from;
            for (int i = 0; i < Count; i++) { _p[i] = kit.Part(transform, "Puff" + i, Steam15ActKit.Sphere(), from, Vector3.one * 0.5f, Steam15ActKit.Smoke); _p[i].gameObject.SetActive(false); }
        }

        public void Fire() { Fired++; _t = 0f; _still = LiteLevel.On || GameSettings.ReducedMotion; Apply(); }

        void Apply()
        {
            for (int i = 0; i < Count; i++)
            {
                if (_p[i] == null) continue;
                if (_still)
                {
                    bool show = i < 3; _p[i].gameObject.SetActive(show);
                    if (show) { _p[i].position = _from + new Vector3(0f, 0.7f + i * 0.9f, 0f); _p[i].localScale = Vector3.one * (0.7f + i * 0.25f); }
                    continue;
                }
                float local = Mathf.Clamp01((_t - i * 0.25f) / (Life - 1.0f));
                bool on = _t >= i * 0.25f && local < 1f;
                _p[i].gameObject.SetActive(on);
                if (!on) continue;
                _p[i].position = _from + new Vector3(0.25f * local, local * 4.5f, 0f);
                _p[i].localScale = Vector3.one * (0.4f + local * 1.3f);
            }
        }

        void Update()
        {
            if (_t < 0f) return;
            _t += Time.unscaledDeltaTime;
            if (_t >= (_still ? StillLife : Life)) { _t = -1f; for (int i = 0; i < Count; i++) if (_p[i] != null) _p[i].gameObject.SetActive(false); return; }
            if (!_still) Apply();
        }
    }
}
