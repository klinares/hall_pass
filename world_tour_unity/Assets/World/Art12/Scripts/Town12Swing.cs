using UnityEngine;

namespace WorldTour.World.Art12
{
    /// <summary>
    /// Phase 12.2 (TOWN12d): a playground swing in motion. Turns <see cref="pivot"/> (the chains' top, on the beam) about its local x axis back and forth
    /// like a pendulum of the chains' length; the seat, its chains and the child sitting on it (a <see cref="Town12Pose"/> in Swing mode) hang under it.
    /// No allocations; reusable in the playable hub.
    /// </summary>
    public sealed class Town12Swing : MonoBehaviour
    {
        public Transform pivot;
        [Tooltip("Chain length, metres (sets the period).")]
        public float length = 1.95f;
        [Tooltip("Swing either way, degrees.")]
        public float amplitude = 24f;
        [Tooltip("Start of the swing (0..1 of a period).")]
        public float phase;

        float _w, _t;

        void Start()
        {
            _w = Mathf.Sqrt(9.81f / Mathf.Max(0.3f, length));
            _t = phase * 2f * Mathf.PI / _w;
        }

        void Update()
        {
            if (pivot == null) return;
            _t += Time.deltaTime;
            float a = amplitude * Mathf.Sin(_w * _t);
            pivot.localRotation = Quaternion.Euler(a, 0f, 0f);
        }
    }
}
