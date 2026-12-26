using UnityEngine;

namespace WorldTour.World
{
    /// <summary>
    /// Phase 11A: one of the townspeople on the neighborhood hub. Walks a set loop of points on open ground (no path finding, the builder lays the loop clear of
    /// props), waits a moment at each, steps aside for nobody but stops when she is right in front, and stands still facing her while they talk
    /// (<see cref="Hold"/>). The figure is a crew model with its Animator ("Speed" drives the walk); its <see cref="LookAtPlayer"/> is switched off, since it
    /// would turn the body back to where it first stood.
    /// </summary>
    public class Townsperson : MonoBehaviour
    {
        [Tooltip("The tag over them, lower case (\"gardener\").")]
        public string displayName = "neighbor";
        /// <summary>11A look review: a townsperson's tag shows only within a few steps of her (metres).</summary>
        public const float TagRange = 4.5f;
        [Tooltip("Their one friendly line: 12 words or fewer, lower case.")]
        public string line = "hi there!";
        [Tooltip("The loop they walk, ground points in world space.")]
        public Vector3[] path = new Vector3[0];
        public float speed = 1.25f, pause = 1.6f;
        public Animator animator;

        int _next;
        float _wait, _speedNow;
        Transform _hold, _player, _await;
        float _findPlayer;

        public bool Held { get { return _hold != null; } }

        void Awake()
        {
            if (animator == null) animator = GetComponentInChildren<Animator>();
            if (animator != null) animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;   // off screen they still walk, their bones rest
            foreach (LookAtPlayer l in GetComponentsInChildren<LookAtPlayer>(true)) l.enabled = false;
            _wait = Random.Range(0f, pause);
            if (path.Length > 0)
            {
                // start at the nearest point of the loop, heading to the one after it
                float best = float.MaxValue;
                for (int i = 0; i < path.Length; i++) { float d = (path[i] - transform.position).sqrMagnitude; if (d < best) { best = d; _next = i; } }
            }
        }

        /// <summary>Stops and faces <paramref name="who"/> (null lets them walk on).</summary>
        public void Hold(Transform who)
        {
            _hold = who;
        }

        /// <summary>BUILD36: she clicked them and is on her way: they stand and face her (null lets them walk on). The talk itself is <see cref="Hold"/>.</summary>
        public void Await(Transform who)
        {
            _await = who;
        }

        public bool Waiting { get { return _await != null; } }

        void Update()
        {
            float dt = Time.deltaTime;
            if (_player == null && Time.unscaledTime >= _findPlayer)
            {
                _findPlayer = Time.unscaledTime + 1f;
                var pc = FindFirstObjectByType<PlayerController>();
                if (pc != null) _player = pc.transform;
            }
            float want = 0f;
            Vector3 p = transform.position;
            Transform stand = _hold != null ? _hold : _await;
            if (stand != null)
            {
                Face(stand.position - p, dt);
            }
            else if (path.Length > 1)
            {
                Vector3 goal = path[_next];
                Vector3 to = goal - p; to.y = 0f;
                bool inLane = WorldInput.InLane(p);   // 12.5 part 3: never rest or wait between her and a dog she faces (the Pip click)
                if (to.magnitude < 0.15f)
                {
                    _wait -= dt;
                    if (_wait <= 0f || inLane) { _next = (_next + 1) % path.Length; _wait = pause * Random.Range(0.6f, 1.4f); }
                }
                else
                {
                    bool blocked = false;
                    if (_player != null)
                    {
                        Vector3 toPlayer = _player.position - p; toPlayer.y = 0f;
                        blocked = !inLane && toPlayer.magnitude < 1.3f && Vector3.Dot(toPlayer.normalized, to.normalized) > 0.3f;   // she is right in front: wait for her
                    }
                    if (!blocked)
                    {
                        want = speed;
                        Face(to, dt);
                    }
                }
            }
            _speedNow = Mathf.MoveTowards(_speedNow, want, dt * 4f);
            if (_speedNow > 0.001f)
            {
                Vector3 fwd = transform.forward; fwd.y = 0f;
                Vector3 goal = path[_next]; goal.y = p.y;
                Vector3 step = Vector3.MoveTowards(p, goal, _speedNow * dt);
                // walk where they face once turned, so they never slide sideways
                transform.position = Vector3.Dot(fwd.normalized, (goal - p).normalized) > 0.7f ? step : p + fwd.normalized * Mathf.Min(_speedNow * dt * 0.3f, (goal - p).magnitude);
            }
            if (animator != null && animator.isActiveAndEnabled) animator.SetFloat(SpeedId, _speedNow);
        }

        static readonly int SpeedId = Animator.StringToHash("Speed");

        void Face(Vector3 dir, float dt)
        {
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.0001f) return;
            Quaternion want = Quaternion.LookRotation(dir.normalized, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, want, 1f - Mathf.Exp(-7f * dt));
        }
    }
}
