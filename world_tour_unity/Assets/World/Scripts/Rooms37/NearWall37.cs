using System.Collections.Generic;
using UnityEngine;

namespace WorldTour.World
{
    /// <summary>ROOMS37: a room's near wall (and ceiling beams), on the object "NearWall37". Its renderers are saved off, so the view from outside the open side
    /// draws exactly what it drew before; they are on while the lens is inside the room. CAM37 may force them with <see cref="Mode"/>.</summary>
    [DefaultExecutionOrder(500)]   // after the camera has moved
    [UnityEngine.Scripting.Preserve]
    public sealed class NearWall37 : MonoBehaviour
    {
        public enum Show { Auto, Always, Never }
        /// <summary>Auto: shown while the lens is inside. Always / Never: as named.</summary>
        public static Show Mode = Show.Auto;
        public static readonly List<NearWall37> All = new List<NearWall37>();

        /// <summary>The wall's inner face (local z; the room lies at larger z) and the height above which the lens is over the room.</summary>
        public float faceZ, top;

        Renderer[] _r;
        bool _on;

        /// <summary>Is a lens at <paramref name="local"/> (in the wall's own space) inside the room? The small margin keeps the wall off until the lens is past it.</summary>
        public static bool Inside(Vector3 local, float faceZ, float top) { return local.z > faceZ + 0.05f && local.y < top; }

        public bool Shown { get { return _on; } }

        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }

        void LateUpdate()
        {
            Camera c = Camera.main;
            Apply(Mode == Show.Always || (Mode == Show.Auto && c != null && Inside(transform.InverseTransformPoint(c.transform.position), faceZ, top)));
        }

        public void Apply(bool on)
        {
            if (_r == null) _r = GetComponentsInChildren<Renderer>(true);
            _on = on;
            for (int i = 0; i < _r.Length; i++) if (_r[i] != null && _r[i].enabled != on) _r[i].enabled = on;
        }
    }
}
