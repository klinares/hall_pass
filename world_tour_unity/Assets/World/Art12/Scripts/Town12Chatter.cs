using UnityEngine;

namespace WorldTour.World.Art12
{
    /// <summary>
    /// Phase 12.2 (TOWN12d): someone standing at a stall, a bus stop or in a chat: now and then they talk (the Animator's "Talk" clip) and turn a little
    /// toward one side and back, so a standing person is never frozen. Each starts at a random moment. No allocations; reusable in the playable hub.
    /// </summary>
    public sealed class Town12Chatter : MonoBehaviour
    {
        [Tooltip("Optional; found on the children when empty.")]
        public Animator animator;
        [Tooltip("Seconds between talks (random in this range).")]
        public Vector2 every = new Vector2(3.5f, 8f);
        [Tooltip("Turn either way from where it was placed, degrees.")]
        public float look = 22f;

        static readonly int TalkId = Animator.StringToHash("Talk");
        float _next, _yaw0, _yaw, _want;

        void Start()
        {
            if (animator == null) animator = GetComponentInChildren<Animator>();
            _yaw0 = _yaw = _want = transform.eulerAngles.y;
            _next = Time.time + Random.Range(0.5f, every.y);
        }

        void Update()
        {
            if (Time.time >= _next)
            {
                _next = Time.time + Random.Range(every.x, every.y);
                if (animator != null && animator.isActiveAndEnabled && Random.value < 0.7f) animator.SetTrigger(TalkId);
                _want = _yaw0 + Random.Range(-look, look);
            }
            if (Mathf.Abs(Mathf.DeltaAngle(_yaw, _want)) > 0.2f)
            {
                _yaw = Mathf.MoveTowardsAngle(_yaw, _want, 40f * Time.deltaTime);
                transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
            }
        }
    }
}
