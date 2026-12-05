using UnityEngine;

namespace WorldTour.World.XmasPeople
{
    /// <summary>The path walker of the skaters and sledders (same rules as the art's Xmas12Mover: a closed list of points, a speed, a faster slide leg), for townsperson bodies.</summary>
    public sealed class Xmas12PersonMover : MonoBehaviour
    {
        public Vector3[] pts = new Vector3[0];
        public float speed = 2f, phase, bob;
        public int slideFrom = -1;
        public float slideSpeed = 5f;
        [Tooltip("Degrees the holder rolls into its turns (skaters).")]
        public float bankDegrees;
        int _i; Vector3 _base; float _yaw, _bank;

        void Start()
        {
            if (pts == null || pts.Length < 2) { enabled = false; return; }
            _i = Mathf.FloorToInt(Mathf.Repeat(phase, 1f) * pts.Length) % pts.Length;
            transform.position = pts[_i]; _base = pts[_i];
            var d = pts[(_i + 1) % pts.Length] - pts[_i]; d.y = 0f;
            if (d.sqrMagnitude > 1e-6f) _yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
        }

        void Update()
        {
            int n = pts.Length; if (n < 2) return;
            Vector3 target = pts[(_i + 1) % n];
            float v = (slideFrom >= 0 && _i >= slideFrom) ? slideSpeed : speed;
            _base = Vector3.MoveTowards(_base, target, v * Time.deltaTime);
            if ((_base - target).sqrMagnitude < 1e-6f) _i = (_i + 1) % n;
            var d = target - _base; d.y = 0f;
            float turn = 0f;
            if (d.sqrMagnitude > 1e-6f)
            {
                float want = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
                float prev = _yaw;
                _yaw = Mathf.LerpAngle(_yaw, want, 1f - Mathf.Exp(-8f * Time.deltaTime));
                turn = Mathf.DeltaAngle(prev, _yaw) / Mathf.Max(0.001f, Time.deltaTime);
            }
            _bank = Mathf.Lerp(_bank, Mathf.Clamp(-turn * 0.12f, -1f, 1f) * bankDegrees, 1f - Mathf.Exp(-5f * Time.deltaTime));
            transform.rotation = Quaternion.Euler(0f, _yaw, _bank);
            transform.position = _base + Vector3.up * (bob > 0f ? Mathf.Abs(Mathf.Sin(Time.time * 6f + phase * 20f)) * bob : 0f);
        }
    }
}
