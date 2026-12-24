using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace WorldTour.World
{
    /// <summary>
    /// ART-L: three framing faults, fixed at run time with no scene change.
    /// Dog club ring: the low north divider (1.46 m) stood between the lens and her, so only her head showed; while she is just beyond it the lens rises (through FollowCamera.OffsetGuard,
    /// which also re-tilts the view onto her). Brasswick: a standing street gear filled the bottom of the picture; a pack gear that is nearer the lens than she is and drawn below her feet is
    /// switched off until it is out of that spot. And the hub's shop fronts are not shown in Brasswick. Nothing moves: no collider, obstacle or prop.
    /// </summary>
    public sealed class FramePolish : MonoBehaviour
    {
        public static bool RingLift = true, ForegroundGear = true, NoStrayFronts = true;

        // ------------------------------------------------------------------ pure

        /// <summary>The divider's top plus a little, the point of her that must show over it, and the most the lens rises, metres.</summary>
        public const float WallTop = 1.5f, SeeHeight = 0.5f, MaxLift = 3.5f, LiftSpeed = 4f, DoorHalf = 0.75f, Ramp = 0.6f;

        /// <summary>How much higher the lens must be (0 = not at all) for the line to her knees to pass over the divider at <paramref name="wallZ"/>. <paramref name="her"/> = her feet, <paramref name="off"/> = lens minus her.</summary>
        public static float Lift(Vector3 her, Vector3 off, float wallZ, float doorX)
        {
            float past = her.z - wallZ, lensZ = her.z + off.z;
            if (past <= 0f || lensZ >= wallZ || off.z >= 0f) return 0f;
            float t = (wallZ - lensZ) / (her.z - lensZ);
            float x = her.x + off.x * (1f - t);
            if (Mathf.Abs(x - doorX) < DoorHalf) return 0f;   // the doorway: nothing in the way
            float need = SeeHeight + (WallTop - SeeHeight) * (-off.z) / past;
            return Mathf.Clamp(need - off.y, 0f, MaxLift) * Mathf.Clamp01(past / Ramp);
        }

        public const float GearNearer = 1.5f, GearBelow = 0.06f, GearMaxSpan = 4.5f, GearMaxTop = 1.6f;

        public static bool IsStreetGear(string name, string parentName, Bounds b)
        {
            bool gear = (name != null && name.StartsWith("Gear_", System.StringComparison.Ordinal)) || (parentName != null && parentName.StartsWith("Gear_", System.StringComparison.Ordinal));
            return gear && b.max.y <= GearMaxTop && Mathf.Max(b.size.x, b.size.z) <= GearMaxSpan;
        }

        /// <summary>Viewport points (x, y in 0..1, z = depth) of a prop's centre and of her feet: the prop is foreground clutter when it is nearer the lens than she is and drawn below her feet.</summary>
        public static bool InForeground(Vector3 prop, Vector3 feet, bool alreadyHidden)
        {
            float k = alreadyHidden ? 0.5f : 1f;   // hysteresis: it comes back only when it is clearly out of the spot
            return prop.z > 0f && prop.z < feet.z - GearNearer * k && prop.y < feet.y - GearBelow * k && prop.x > 0.05f && prop.x < 0.95f;
        }

        // ------------------------------------------------------------------ run time

        FollowCamera _follow;
        System.Func<Vector3, Vector3, Vector3> _hook;
        float _wallZ, _doorX, _lift, _next;
        int _liftFrame = -1;
        bool _ring, _gathered;
        readonly List<Renderer> _gears = new List<Renderer>();
        readonly List<bool> _hid = new List<bool>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var g = new GameObject("FramePolish");
            DontDestroyOnLoad(g);
            g.AddComponent<FramePolish>();
        }

        void Update()
        {
            if (Time.unscaledTime < _next) return;
            _next = Time.unscaledTime + 0.25f;
            if (_follow == null) _follow = FindFirstObjectByType<FollowCamera>();
            Ring();
            Gears();
            StrayFronts();
        }

        // the hub's two run-time shop fronts (the dog club booth, the cafe) were seen standing in Brasswick (build26 shots brass_square)
        readonly List<GameObject> _strays = new List<GameObject>();
        static readonly string[] Fronts = { "Dog16_Lot", "Rest20_Lot" };

        void StrayFronts()
        {
            Scene s = SceneManager.GetSceneByName("Steam15");
            if (NoStrayFronts && s.IsValid() && s.isLoaded)
            {
                foreach (string name in Fronts)
                {
                    GameObject g = GameObject.Find(name);
                    if (g == null) continue;
                    g.SetActive(false); _strays.Add(g);
                    Debug.Log("ARTL_STRAY hid " + name + " scene=" + g.scene.name);
                }
                return;
            }
            foreach (GameObject g in _strays) if (g != null) g.SetActive(true);
            _strays.Clear();
        }

        void Ring()
        {
            Scene s = SceneManager.GetSceneByName("Dog16");
            bool on = RingLift && _follow != null && s.IsValid() && s.isLoaded;
            if (on && !_ring)
            {
                Transform spot = null;
                foreach (GameObject root in s.GetRootGameObjects())
                    foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                        if (t.name == "RingIn") { spot = t; break; }
                if (spot == null || _follow.OffsetGuard != null) return;
                _wallZ = spot.position.z - 2.4f; _doorX = spot.position.x; _lift = 0f;   // Dog16Builder: RingIn z 1.4, the divider z -1, the doorway centred on RingIn x
                if (_hook == null) _hook = Guard;
                _follow.OffsetGuard = _hook; _ring = true;
                Debug.Log("ARTL_RING wall_z=" + _wallZ.ToString("F1", System.Globalization.CultureInfo.InvariantCulture));
            }
            else if (!on && _ring)
            {
                if (_follow != null && _follow.OffsetGuard == _hook) _follow.OffsetGuard = null;
                _ring = false;
            }
        }

        Vector3 Guard(Vector3 her, Vector3 off)
        {
            if (!RingLift) return off;
            if (_liftFrame != Time.frameCount)
            {
                _liftFrame = Time.frameCount;
                _lift = Mathf.MoveTowards(_lift, Lift(her, off, _wallZ, _doorX), LiftSpeed * Time.unscaledDeltaTime);
            }
            off.y += _lift;
            return off;
        }

        void Gears()
        {
            Scene s = SceneManager.GetSceneByName("Steam15");
            if (!ForegroundGear || !s.IsValid() || !s.isLoaded || _follow == null || _follow.target == null) { GiveBack(); return; }
            Camera cam = _follow.GetComponent<Camera>();
            if (cam == null) return;
            if (!_gathered)
            {
                _gathered = true;
                foreach (MeshRenderer r in FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                    if (IsStreetGear(r.name, r.transform.parent != null ? r.transform.parent.name : null, r.bounds)) { _gears.Add(r); _hid.Add(false); }
                Debug.Log("ARTL_GEARS n=" + _gears.Count);
            }
            Vector3 feet = cam.WorldToViewportPoint(_follow.target.position);
            for (int i = 0; i < _gears.Count; i++)
            {
                Renderer r = _gears[i];
                if (r == null || (!_hid[i] && !r.enabled)) continue;   // switched off by something else: not ours
                bool hide = InForeground(cam.WorldToViewportPoint(r.bounds.center), feet, _hid[i]);
                if (hide == _hid[i]) continue;
                r.enabled = !hide; _hid[i] = hide;
                if (hide) Debug.Log("ARTL_GEARS hid " + r.name);
            }
        }

        void GiveBack()
        {
            if (!_gathered) return;
            for (int i = 0; i < _gears.Count; i++) if (_hid[i] && _gears[i] != null) _gears[i].enabled = true;
            _gears.Clear(); _hid.Clear(); _gathered = false;
        }
    }
}
