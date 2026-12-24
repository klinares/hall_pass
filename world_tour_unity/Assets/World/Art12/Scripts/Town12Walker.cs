using UnityEngine;

namespace WorldTour.World.Art12
{
    /// <summary>
    /// Phase 12.2 (TOWN12d): moves its object (a person's or a dog's holder, a cyclist with the bike, someone pushing a stroller) along a fixed path, round a
    /// loop or back and forth, at a steady walking speed. People get the Animator's "Speed" (2 = the walk) while they move and 0 while they pause; the
    /// walk clip's playback rate follows the speed so the steps roughly match the ground. Dogs (Char12Body dogs, posed by Bella12Pose) trot from the movement
    /// itself, so they only need <see cref="noseYaw"/> = 180 (the dog prefab's nose points along its own -z). Cheap: the path's lengths are measured once,
    /// each frame walks one segment pointer forward, no per-frame allocations. Reusable in the playable hub (HUB12): give it a path in world metres.
    /// </summary>
    public sealed class Town12Walker : MonoBehaviour
    {
        [Tooltip("World points (y included) the object walks through in order.")]
        public Vector3[] path = new Vector3[0];
        [Tooltip("True: round the loop (the last point joins the first). False: to the end and back.")]
        public bool loop = true;
        [Tooltip("Metres a second.")]
        public float speed = 1.2f;
        [Tooltip("Seconds of rest at the path's ends (back-and-forth) or at its first point (loop).")]
        public float pause;
        [Tooltip("Where on the path it starts (metres from the first point).")]
        public float startAt;
        [Tooltip("Sideways offset from the path, metres to the right (a dog beside its owner).")]
        public float lateral;
        [Tooltip("Extra turn of the body after facing the way it goes (the dog prefab: 180).")]
        public float noseYaw;
        [Tooltip("Optional; found on the children when empty. Gets the float \"Speed\" (2 walking, 0 resting); none for dogs or riders.")]
        public Animator animator;
        [Tooltip("The Animator's \"Speed\" while moving (2 = the walk, 0 = keep the idle: riders, a jogger can use 4).")]
        public float animSpeed = 2f;
        [Tooltip("Metres a second at which the walk clip plays at its own rate.")]
        public float clipSpeed = 1.45f;

        float[] _cum;
        WorldTour.World.Characters12.Char12Body _body;   // phase 12 (LIVE12): the person's new body, for its walk cadence
        float _len, _s, _rest;
        int _seg, _dir = 1;
        bool _ready, _moving, _animated;
        static readonly int SpeedId = Animator.StringToHash("Speed");

        /// <summary>Metres along the path (back-and-forth: along the way it is going now).</summary>
        public float Distance { get { return _s; } }
        /// <summary>True while it moves (not resting).</summary>
        public bool Moving { get { return _moving; } }

        void Awake() { Measure(); WorldTour.World.LiteLevel.Walkers.Add(gameObject); }

        void Start()
        {
            if (animator == null && animSpeed > 0f) animator = GetComponentInChildren<Animator>();
            if (animator != null) _body = animator.GetComponentInParent<WorldTour.World.Characters12.Char12Body>();
            if (_body == null) _body = GetComponentInChildren<WorldTour.World.Characters12.Char12Body>();
            if (_ready) { _s = Mathf.Repeat(startAt, loop ? _len : 2f * _len); if (!loop && _s > _len) { _s = 2f * _len - _s; _dir = -1; } Place(0f, true); }
        }

        /// <summary>Measures the path again (after <see cref="path"/> is changed by code).</summary>
        public void Measure()
        {
            _ready = path != null && path.Length >= 2;
            if (!_ready) return;
            int n = loop ? path.Length + 1 : path.Length;
            _cum = new float[n];
            for (int i = 1; i < n; i++) _cum[i] = _cum[i - 1] + Vector3.Distance(path[(i - 1) % path.Length], path[i % path.Length]);
            _len = _cum[n - 1];
            _ready = _len > 0.01f;
            _seg = 0;
        }

        Renderer[] _drawn;
        bool _held;

        /// <summary>
        /// 12.3 (HILL12): the wardrobe's close-up camera is up and this one would stand in its view in front of her: stop and hide until it closes
        /// (<see cref="WorldTour.World.CloseUpHold"/>).
        /// </summary>
        bool Held()
        {
            bool h = WorldTour.World.CloseUpHold.On && WorldTour.World.CloseUpHold.Holds(transform.position);
            if (h == _held) return h;
            _held = h;
            if (_drawn == null) _drawn = GetComponentsInChildren<Renderer>(true);
            foreach (var r in _drawn) if (r != null) r.forceRenderingOff = h;
            if (h && _moving) Animate(false);
            return h;
        }

        void Update()
        {
            if (!_ready) return;
            if (Held()) return;
            float dt = Time.deltaTime;
            bool moving = true;
            if (_rest > 0f && WorldTour.World.WorldInput.InLane(transform.position)) _rest = 0f;   // 12.5 part 3: nobody rests between her and a dog she faces (the Pip click)
            if (_rest > 0f) { _rest -= dt; moving = false; }
            else
            {
                float s = _s + _dir * speed * dt;
                if (loop)
                {
                    if (s >= _len) { s -= _len; _seg = 0; if (pause > 0f) _rest = pause; }
                    _s = s;
                }
                else if (s >= _len) { _s = _len; _dir = -1; if (pause > 0f) _rest = pause; }
                else if (s <= 0f) { _s = 0f; _dir = 1; _seg = 0; if (pause > 0f) _rest = pause; }
                else _s = s;
            }
            if (moving != _moving || !_animated) Animate(moving);
            // LIFE1: the pose eases between walking and resting instead of snapping
            if (Ease && _animated && animator != null && animator.isActiveAndEnabled) animator.SetFloat(SpeedId, _moving ? animSpeed : 0f, 0.12f, dt);
            Place(dt, false);
        }

        static bool Ease { get { return WorldTour.World.LifeSwitch.On && WorldTour.World.LifeSwitch.People; } }

        void Animate(bool moving)
        {
            _moving = moving;
            if (animator == null || !animator.isActiveAndEnabled) return;
            if (!_animated || !Ease) animator.SetFloat(SpeedId, moving ? animSpeed : 0f);   // LIFE1
            _animated = true;
            // phase 12 (LIVE12): times the new body's cadence (1.4 at a walk: the calm walk's shorter stride needs more steps a second), which Char12Body leaves
            // to a mover that sets its own rate
            animator.speed = moving && animSpeed > 0f ? Mathf.Clamp(speed / Mathf.Max(0.1f, clipSpeed), 0.6f, 1.5f) * (_body != null && _body.kind == WorldTour.World.Characters12.Char12Body.Kind.Human ? _body.CadenceAt(animSpeed) : 1f) : 1f;
        }

        void Place(float dt, bool snap)
        {
            int last = _cum.Length - 1;
            while (_seg < last - 1 && _s > _cum[_seg + 1]) _seg++;
            while (_seg > 0 && _s < _cum[_seg]) _seg--;
            Vector3 a = path[_seg % path.Length], b = path[(_seg + 1) % path.Length];
            float l = _cum[_seg + 1] - _cum[_seg];
            float u = l > 1e-4f ? (_s - _cum[_seg]) / l : 0f;
            Vector3 p = Vector3.LerpUnclamped(a, b, u);
            Vector3 d = (b - a) * _dir; d.y = 0f;
            if (d.sqrMagnitude < 1e-8f) { transform.position = p; return; }
            d.Normalize();
            if (lateral != 0f) p += new Vector3(d.z, 0f, -d.x) * lateral;
            transform.position = p;
            Quaternion want = Quaternion.LookRotation(d, Vector3.up) * Quaternion.Euler(0f, noseYaw, 0f);
            transform.rotation = snap ? want : Quaternion.Slerp(transform.rotation, want, 1f - Mathf.Exp(-7f * dt));
        }
    }
}
