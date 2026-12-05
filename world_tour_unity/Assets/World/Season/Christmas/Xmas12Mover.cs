using System;
using System.Collections.Generic;
using UnityEngine;
using WorldTour.World.Art12;
using WorldTour.World.Graphics;

namespace WorldTour.World
{
    /// <summary>Skaters on a loop and kids on the sledding slope: walks a closed list of points at a speed (the slide leg of the sled kids is faster), faces the way it goes.</summary>
    public sealed class Xmas12Mover : MonoBehaviour
    {
        public Vector3[] pts = new Vector3[0];
        public float speed = 2f, phase, bob;
        public float[] legSpeed = new float[0];
        public int slideFrom = -1; public float slideSpeed = 5f;
        int _i; Vector3 _base; float _yaw;

        void Start()
        {
            if (pts == null || pts.Length < 2) { enabled = false; return; }
            _i = Mathf.FloorToInt(Mathf.Repeat(phase, 1f) * pts.Length) % pts.Length;
            transform.position = pts[_i]; _base = pts[_i];
            var d = pts[(_i + 1) % pts.Length] - pts[_i]; d.y = 0f; if (d.sqrMagnitude > 1e-6f) _yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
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
            if (d.sqrMagnitude > 1e-6f) { float want = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; _yaw = Mathf.LerpAngle(_yaw, want, 1f - Mathf.Exp(-8f * Time.deltaTime)); }
            transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
            transform.position = _base + Vector3.up * (bob > 0f ? Mathf.Abs(Mathf.Sin(Time.time * 6f + phase * 20f)) * bob : 0f);
        }
    }
}
