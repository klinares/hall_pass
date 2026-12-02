using UnityEngine;

namespace WorldTour.World
{
    /// <summary>
    /// Phase 12.3 (HILL12): while the wardrobe's close-up camera is up (WorldShop), anyone walking through its view in front of her and Bellatrix is held (stopped and
    /// not drawn) until the close-up ends: TEST12 found a passing townsperson standing in front of Bellatrix. <see cref="Town12Walker"/>-style movers ask
    /// <see cref="Holds"/> each frame. Nothing here outside the hub's walkers: every other place has no mover that asks.
    /// </summary>
    public static class CloseUpHold
    {
        /// <summary>True while a close-up camera is up.</summary>
        public static bool On { get; private set; }
        static Vector3 _cam;
        static Vector2 _fwd;
        static float _reach;
        const float CosHalfAngle = 0.82f;   // about 35 degrees either side of the lens direction (the close-up's horizontal field is about 62 degrees wide)

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { On = false; }

        /// <summary>The close-up camera is at <paramref name="cam"/> looking along <paramref name="forward"/>; things nearer than <paramref name="reach"/> metres (flat) in that view are held.</summary>
        public static void Set(Vector3 cam, Vector3 forward, float reach)
        {
            _cam = cam; _fwd = new Vector2(forward.x, forward.z);
            if (_fwd.sqrMagnitude < 1e-6f) { On = false; return; }
            _fwd.Normalize(); _reach = reach; On = true;
        }

        public static void Clear() { On = false; }

        /// <summary>True when a mover standing at <paramref name="p"/> would be in the close-up's view between the lens and her.</summary>
        public static bool Holds(Vector3 p)
        {
            if (!On) return false;
            Vector2 v = new Vector2(p.x - _cam.x, p.z - _cam.z);
            float d = v.magnitude;
            if (d > _reach) return false;
            if (d < 0.6f) return true;
            return Vector2.Dot(v / d, _fwd) > CosHalfAngle;
        }
    }
}
