using System.Collections.Generic;
using UnityEngine;

namespace WorldTour.World.Dogs125
{
    /// <summary>The park's dog run as the dogs see it: an ellipse of open ground (kept clear of the fence and the gate), a ball and the dogs playing. Plain C#; the host ticks it.</summary>
    public sealed class Dogs125Run
    {
        public Vector2 Center;
        public Vector2 Radius = new Vector2(3.2f, 3.0f);
        public float GroundY;
        public readonly List<Dogs125Dog> Dogs = new List<Dogs125Dog>();
        public Transform Ball;
        Vector3 _ball, _vel;
        float _bounce;
        Dogs125Dog _holder; float _holdUntil;

        public Vector3 BallPos { get { return new Vector3(_ball.x, GroundY, _ball.z); } }
        public bool BallHeld(Dogs125Dog d) { return _holder != null && _holder != d && Time.time < _holdUntil; }

        public Vector3 RandomPoint()
        {
            Vector2 r = Random.insideUnitCircle * 0.85f;
            return new Vector3(Center.x + r.x * Radius.x, GroundY, Center.y + r.y * Radius.y);
        }

        public Vector3 Clamp(Vector3 p)
        {
            float dx = (p.x - Center.x) / Radius.x, dz = (p.z - Center.y) / Radius.y;
            float k = dx * dx + dz * dz;
            if (k > 1f) { float s = 1f / Mathf.Sqrt(k); p.x = Center.x + dx * s * Radius.x; p.z = Center.y + dz * s * Radius.y; }
            p.y = GroundY;
            return p;
        }

        public Dogs125Dog RandomOther(Dogs125Dog me)
        {
            if (Dogs.Count < 2) return null;
            for (int i = 0; i < 6; i++) { Dogs125Dog d = Dogs[Random.Range(0, Dogs.Count)]; if (d != me && d != null) return d; }
            return null;
        }

        /// <summary>A dog reached the ball: it noses it away and the others may chase it.</summary>
        public void Kick(Dogs125Dog by)
        {
            Vector3 dir = new Vector3(Random.value - 0.5f, 0f, Random.value - 0.5f);
            Vector3 from = new Vector3(_ball.x, 0f, _ball.z);
            Vector3 toCentre = new Vector3(Center.x - _ball.x, 0f, Center.y - _ball.z);
            dir = (dir.normalized + toCentre.normalized * 0.4f).normalized;
            _vel = dir * Random.Range(3.2f, 5.2f);
            _bounce = 0.0001f;
            _holder = by; _holdUntil = Time.time + 0.6f;
        }

        public Vector3 Separate(Dogs125Dog me, Vector3 np)
        {
            foreach (Dogs125Dog o in Dogs)
            {
                if (o == null || o == me) continue;
                Vector3 d = np - o.transform.position; d.y = 0f;
                float min = 0.42f + 0.4f * (me.Model.Look.H + o.Model.Look.H) * 0.5f;
                float m = d.magnitude;
                if (m < min && m > 1e-4f) np += d / m * (min - m) * 0.5f;
            }
            return Clamp(np);
        }

        public void Tick(float dt)
        {
            if (Ball == null) return;
            if (_ball == Vector3.zero) _ball = new Vector3(Center.x, 0f, Center.y);
            _ball += _vel * dt;
            _vel *= Mathf.Exp(-1.3f * dt);
            Vector3 c = Clamp(new Vector3(_ball.x, 0f, _ball.z));
            if (Mathf.Abs(c.x - _ball.x) > 1e-4f || Mathf.Abs(c.z - _ball.z) > 1e-4f) { _vel = -_vel * 0.6f; _ball.x = c.x; _ball.z = c.z; }
            _bounce += _vel.magnitude * dt * 2.2f;
            float h = _vel.magnitude > 0.5f ? Mathf.Abs(Mathf.Sin(_bounce * 2.4f)) * Mathf.Min(0.3f, _vel.magnitude * 0.07f) : 0f;
            Ball.position = new Vector3(_ball.x, GroundY + 0.07f + h, _ball.z);
            Ball.Rotate(new Vector3(_vel.z, 0f, -_vel.x) * 120f * dt, Space.World);
        }
    }
}
