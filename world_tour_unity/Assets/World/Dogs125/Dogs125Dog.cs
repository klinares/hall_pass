using UnityEngine;
using WorldTour.World;
using WorldTour.World.Art12;

namespace WorldTour.World.Dogs125
{
    /// <summary>
    /// Stage 12.5 (DOGS): one dog in town. A procedural pose over the nine-bone rig (no clips): trot, wag, look up at her, sit, sleep, play bow, the happy dance when she pets it. Its
    /// behaviour is picked by <see cref="Role"/>: on a lead beside a walker, off lead in the dog run (chasing the ball and each other), asleep outside the bakery, a rider in a bike
    /// basket, or a puppy in the pet shop window. Never sad, never scary: the face is the same smiling face in every pose.
    /// </summary>
    public sealed class Dogs125Dog : MonoBehaviour
    {
        public enum Role { Lead, Run, Sleep, Basket, Window }

        public Dog125Entry Entry;
        public Dog125Model Model;
        public Role Kind;
        public Transform Owner;            // Lead: the walker's holder
        public Town12Walker OwnerWalker;
        public Dogs125Run Park;            // Run: the shared run
        public Vector3 Home;               // Sleep/Window: where it stays
        public float HomeYaw;
        public bool Hidden { get { return _smr != null && !_smr.enabled; } }
        public Vector3 Collar { get { return _bones != null ? _bones[Dog125Model.BBody].TransformPoint(Model.Collar - Model.Pivot[Dog125Model.BBody]) : transform.position; } }

        Transform[] _bones;
        SkinnedMeshRenderer _smr;
        float _phase, _speed, _wag, _wagAmp = 0.35f, _wagRate = 5f, _happy, _sit, _sleep, _bow, _greetUntil, _nextSniff, _t0, _petUntil = -100f;
        Vector3 _vel, _lastPos;
        float _lookYaw, _lookPitch, _near;
        float _runTimer; Vector3 _runGoal;
        int _runMode;   // 0 ball, 1 another dog, 2 pause
        Dogs125Dog _runOther;
        float _sniff;

        public bool IsHappy { get { return _happy > 0.05f; } }
        public float Near01 { get { return _near; } }

        public void Setup(Dog125Entry e, Dog125Model m, Material mat, Role kind)
        {
            Entry = e; Model = m; Kind = kind;
            Dogs125Rig.Populate(gameObject, m, mat, out _bones, out _smr);
            _t0 = Random.value * 10f;
            _lastPos = transform.position;
            if (kind == Role.Sleep) _sleep = 1f;
            if (kind == Role.Basket || kind == Role.Window) _sit = 1f;
        }

        public void SetVisible(bool v) { if (_smr != null) _smr.enabled = v; }

        /// <summary>The happy dance: she is petting it.</summary>
        public void Pet(float seconds = 2.4f) { _petUntil = Time.time + seconds; _happy = 1f; _sniff = 0f; }

        /// <summary>Bellatrix is here: a play bow and a wag for a few seconds.</summary>
        public void Greet(float seconds) { _greetUntil = Time.time + seconds; }
        public bool Greeting { get { return Time.time < _greetUntil; } }

        public Vector3 Forward { get { return transform.forward; } }

        // ---------------------------------------------------------------- behaviour

        void Update()
        {
            if (Model == null) return;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            Vector3 p = transform.position;
            Vector3 want = Vector3.zero; float maxSpeed = 0f;
            bool petting = Time.time < _petUntil;
            switch (Kind)
            {
                case Role.Lead: LeadStep(dt, petting, out want, out maxSpeed); break;
                case Role.Run: RunStep(dt, petting, out want, out maxSpeed); break;
                case Role.Sleep:
                    transform.position = Vector3.Lerp(transform.position, Home, 1f - Mathf.Exp(-4f * dt));
                    break;
                case Role.Window:
                case Role.Basket:
                    break;
            }
            // look at her when she is near
            Transform pl = Dogs125Host.PlayerT;
            _near = 0f;
            if (pl != null)
            {
                Vector3 to = pl.position - transform.position; to.y = 0f;
                float d = to.magnitude;
                _near = Mathf.Clamp01((6f - d) / 3f);
                if (_near > 0.01f)
                {
                    float yaw = Vector3.SignedAngle(transform.forward, to, Vector3.up);
                    _lookYaw = Mathf.Lerp(_lookYaw, Mathf.Clamp(yaw, -55f, 55f) * _near, 1f - Mathf.Exp(-6f * dt));
                    _lookPitch = Mathf.Lerp(_lookPitch, -18f * _near, 1f - Mathf.Exp(-6f * dt));
                    if ((Kind == Role.Window || Kind == Role.Basket || Kind == Role.Sleep && !petting) && d < 5f && Mathf.Abs(yaw) > 40f && Kind == Role.Window)
                        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to.normalized, Vector3.up), 1f - Mathf.Exp(-2f * dt));
                }
                else { _lookYaw = Mathf.Lerp(_lookYaw, 0f, 1f - Mathf.Exp(-4f * dt)); _lookPitch = Mathf.Lerp(_lookPitch, 0f, 1f - Mathf.Exp(-4f * dt)); }
            }
            // speed from movement
            Vector3 v = (transform.position - _lastPos) / Mathf.Max(dt, 1e-4f); v.y = 0f;
            _lastPos = transform.position;
            _speed = Mathf.Lerp(_speed, v.magnitude, 1f - Mathf.Exp(-10f * dt));
            // LIFE1: as many steps as the ground it covers needs (before: about a quarter of that at a walk, so it slid)
            if (Steps) _phase += dt * LifeMath.GaitRate(_speed, Model.Pivot[Dog125Model.BFL].y, Swing(_speed), 26f);
            else _phase += dt * Mathf.Lerp(0f, 13f, Mathf.Clamp01(_speed / 4f)) * (0.6f + 0.4f / Mathf.Max(0.3f, Model.Look.H * 1.6f));
            // states
            float wantSit = (Kind == Role.Basket || Kind == Role.Window) ? 1f : (Kind == Role.Lead && !petting && _stoppedAt >= 0f && Time.time - _stoppedAt > 2f ? 1f : 0f);
            float wantSleep = Kind == Role.Sleep && !(petting || Time.time < _petUntil + 5f) ? 1f : 0f;
            _sit = Mathf.MoveTowards(_sit, wantSit, dt * 2.2f);
            _sleep = Mathf.MoveTowards(_sleep, wantSleep, dt * 1.0f);
            bool greet = Time.time < _greetUntil;
            _bow = Mathf.MoveTowards(_bow, greet && ((_greetUntil - Time.time) % 2.4f) > 0.8f ? 1f : 0f, dt * 3f);
            _happy = Mathf.MoveTowards(_happy, petting ? 1f : 0f, dt * 1.5f);
            if (_speed < 0.1f) { if (_stoppedAt < 0f) _stoppedAt = Time.time; } else _stoppedAt = -1f;
            // the tail: slow and lazy asleep, faster when she is near, a blur when petted
            float wantRate = _sleep > 0.5f ? 1.2f : Mathf.Lerp(4.5f, 9f, Mathf.Max(_near, _happy)) + (greet ? 3f : 0f);
            _wagRate = Mathf.Lerp(_wagRate, wantRate, 1f - Mathf.Exp(-5f * dt));
            _wag += dt * _wagRate;
            float wantAmp = _sleep > 0.5f ? 0.08f : Mathf.Lerp(0.3f, 1f, Mathf.Max(_near, _happy)) * (greet ? 1.1f : 1f);
            _wagAmp = Mathf.Lerp(_wagAmp, wantAmp, 1f - Mathf.Exp(-4f * dt));
        }

        float _stoppedAt = -1f;
        static bool Steps { get { return LifeSwitch.On && LifeSwitch.DogSteps; } }
        /// <summary>LIFE1: how far the legs swing either way at this speed, degrees (with the switch on, a slow walk already has a full trot swing).</summary>
        static float Swing(float speed) { return Mathf.Lerp(26f, 40f, Mathf.Clamp01((speed - 2f) / 2.5f)) * Mathf.Clamp01(speed / (Steps ? 0.6f : 2.5f)); }

        void LeadStep(float dt, bool petting, out Vector3 want, out float maxSpeed)
        {
            want = Vector3.zero; maxSpeed = 0f;
            if (Owner == null) return;
            Vector3 op = Owner.position;
            Vector3 right = Owner.right; right.y = 0f; right.Normalize();
            Vector3 fwd = Owner.forward; fwd.y = 0f; fwd.Normalize();
            Vector3 goal = op + right * 0.85f + fwd * 0.2f;
            if (Obstacle.IsBlocked(goal, 0.15f)) goal = op - right * 0.85f + fwd * 0.2f;
            if (Obstacle.IsBlocked(goal, 0.15f)) goal = op - fwd * 0.9f;
            goal.y = op.y;
            Vector3 p = transform.position;
            Vector3 to = goal - p; to.y = 0f;
            float d = to.magnitude;
            if (d > 3.5f) { transform.position = new Vector3(goal.x, goal.y, goal.z); return; }
            float sp = petting ? 0f : Mathf.Min(2.4f, d * 3.2f);
            if (d > 0.05f && sp > 0.02f)
            {
                Vector3 np = p + to / d * Mathf.Min(sp * dt, d);
                np.y = Mathf.Lerp(p.y, goal.y, 1f - Mathf.Exp(-8f * dt));
                transform.position = np;
                Face(to / d, dt, 9f);
            }
            else
            {
                Vector3 pp = transform.position; pp.y = Mathf.Lerp(pp.y, goal.y, 1f - Mathf.Exp(-8f * dt)); transform.position = pp;
                if (_near > 0.3f) FaceToward(Dogs125Host.PlayerT, dt);
            }
        }

        void RunStep(float dt, bool petting, out Vector3 want, out float maxSpeed)
        {
            want = Vector3.zero; maxSpeed = 0f;
            if (Park == null) return;
            if (petting) { FaceToward(Dogs125Host.PlayerT, dt); return; }
            _runTimer -= dt;
            Vector3 p = transform.position;
            if (_runTimer <= 0f || (_runMode == 0 && Park.BallHeld(this)))
            {
                float r = Random.value;
                _runMode = r < 0.55f ? 0 : r < 0.85f ? 1 : 2;
                _runOther = Park.RandomOther(this);
                if (_runOther == null && _runMode == 1) _runMode = 0;
                _runTimer = _runMode == 2 ? Random.Range(1.2f, 2.4f) : Random.Range(2.5f, 5f);
                if (_runMode == 2) _runGoal = Park.RandomPoint();
            }
            Vector3 goal = _runMode == 0 ? Park.BallPos : _runMode == 1 && _runOther != null ? _runOther.transform.position : _runGoal;
            Vector3 to = goal - p; to.y = 0f;
            float d = to.magnitude;
            float sp = _runMode == 2 ? 1.1f : Mathf.Lerp(2.2f, Model.Look.H > 0.45f ? 4.6f : 3.6f, Mathf.Clamp01(d / 3f));
            if (_runMode == 0) { if (d < 0.45f) { Park.Kick(this); sp = 0f; _sniff = 0.4f; } }
            else if (_runMode == 1) { if (d < 0.7f) { sp = 0.5f; _bow = Mathf.Max(_bow, 0.6f); } }
            else if (d < 0.3f) sp = 0f;
            if (d > 0.05f && sp > 0.05f)
            {
                Vector3 np = Park.Clamp(p + to / d * Mathf.Min(sp * dt, d));
                // keep a little apart from the others (no dog walks through another)
                np = Park.Separate(this, np);
                transform.position = np;
                Face(to / d, dt, 12f);
            }
        }

        void Face(Vector3 dir, float dt, float rate)
        {
            dir.y = 0f;
            if (dir.sqrMagnitude < 1e-6f) return;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir.normalized, Vector3.up), 1f - Mathf.Exp(-rate * dt));
        }

        void FaceToward(Transform t, float dt) { if (t != null) Face(t.position - transform.position, dt, 5f); }

        // ---------------------------------------------------------------- pose

        void LateUpdate()
        {
            if (_bones == null || Model == null) return;
            float H = Model.Look.H, t = Time.time + _t0;
            float moving = Mathf.Clamp01(_speed / 2.5f), run01 = Mathf.Clamp01((_speed - 2f) / 2.5f);
            float sit = _sit * (1f - _sleep), sleep = _sleep, bow = _bow * (1f - sleep);
            float happy = _happy * (1f - sleep);
            // body: bob, breathing, sit and bow pitch, the happy hop
            float bob = Mathf.Abs(Mathf.Sin(_phase)) * 0.018f * H * (0.4f + run01) * moving;
            float hop = happy > 0.05f ? Mathf.Abs(Mathf.Sin(t * 7f)) * 0.07f * H * happy : 0f;
            float drop = sit * 0.14f * H + sleep * (H - 2f * Model.Look.BodyD * H) * 0.97f + bow * 0.03f * H;
            float breathe = Mathf.Sin(t * (sleep > 0.5f ? 1.5f : 2.6f)) * (sleep > 0.5f ? 0.012f : 0.004f);
            Transform body = _bones[Dog125Model.BBody];
            body.localPosition = Model.Pivot[Dog125Model.BBody] + new Vector3(0f, bob + hop - drop, 0f);
            float pitch = -sit * 24f + bow * 17f + (run01 * 4f) + Mathf.Sin(_phase * 2f) * 1.5f * moving;
            float roll = Mathf.Sin(_phase) * 2f * moving + (happy > 0.05f ? Mathf.Sin(t * 5f) * 5f * happy : 0f);
            body.localRotation = Quaternion.Euler(pitch, 0f, roll);
            body.localScale = new Vector3(1f + breathe * 0.5f, 1f + breathe, 1f);
            // legs: a trot (diagonal pairs), folded for a sit, laid out for a sleep
            float swing = Swing(_speed);   // LIFE1
            for (int l = 0; l < 4; l++)
            {
                bool front = l < 2;
                float off = (l == 0 || l == 3) ? 0f : Mathf.PI;
                float a = Mathf.Sin(_phase + off) * swing * (front ? 1f : 0.85f);
                float sitA = front ? 0f : -62f;
                float sleepA = front ? -84f : 70f;
                float bowA = front ? -22f : 0f;
                a = a * (1f - sit - sleep) + sitA * sit + sleepA * sleep + bowA * bow;
                if (happy > 0.05f && front) a += Mathf.Sin(t * 7f + (l == 0 ? 0f : 1.6f)) * 10f * happy;
                _bones[Dog125Model.BFL + l].localRotation = Quaternion.Euler(a, 0f, 0f);
            }
            // head: look at her, up when she comes near, down for a sniff and for sleep
            float sniff = _sniff > 0f ? Mathf.Sin(Mathf.Clamp01(_sniff / 0.4f) * Mathf.PI) : 0f;
            if (_sniff > 0f) _sniff -= Time.deltaTime;
            float headPitch = _lookPitch * (1f - sleep) + sleep * 38f + sniff * 30f + Mathf.Sin(t * 1.3f) * 2f + (happy > 0.05f ? -14f * happy : 0f) + bow * -14f - sit * -10f;
            float headYaw = _lookYaw * (1f - sleep * 0.8f) + (sleep > 0.5f ? 30f * sleep : 0f);
            // LIFE1: a head tilt now and then while it looks at her
            float tilt = 0f;
            if (LifeSwitch.Live(LifeSwitch.Dogs) && !LiteLevel.On && _near > 0.3f) { float w01 = Mathf.Sin(t * 0.8f); tilt = Mathf.Clamp01((Mathf.Abs(w01) - 0.86f) / 0.1f) * Mathf.Sign(w01) * 15f * (1f - sleep) * (1f - moving); }
            _bones[Dog125Model.BHead].localRotation = Quaternion.Euler(headPitch, headYaw, (happy > 0.05f ? Mathf.Sin(t * 3f) * 7f * happy : 0f) + tilt);
            // tail: wag from the root, the tip a beat behind
            float up = sleep > 0.5f ? 25f : (Mathf.Max(_near, happy) > 0.3f ? -12f : 0f);
            float w = Mathf.Sin(_wag) * _wagAmp;
            _bones[Dog125Model.BTail0].localRotation = Quaternion.Euler(up * 0.6f, w * 38f, 0f);
            _bones[Dog125Model.BTail1].localRotation = Quaternion.Euler(up * 0.4f, Mathf.Sin(_wag - 0.9f) * _wagAmp * 28f, 0f);
        }
    }
}
