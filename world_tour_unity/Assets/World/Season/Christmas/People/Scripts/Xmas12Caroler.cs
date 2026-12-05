using UnityEngine;
using WorldTour.World.Art12;
using WorldTour.World.Characters12;

namespace WorldTour.World.XmasPeople
{
    /// <summary>
    /// 12X.1 polish (XMASPEOPLE): one carol singer on the holder that carries a townsperson body, a Town12Pose (arms to the songbook) and this. At start it stands at the
    /// <c>Xmas12Carolers</c> marker plus its own offset (on the gazebo floor) facing along <see cref="yaw"/>; it sways gently and nods to the beat of the carol.
    /// </summary>
    [DefaultExecutionOrder(700)]
    public sealed class Xmas12Caroler : MonoBehaviour
    {
        public const string Marker = "Xmas12Carolers";
        public static int Count;

        [Tooltip("Where it stands, relative to the marker (metres).")]
        public Vector3 offset;
        public float yaw = 180f;
        public float swayDegrees = 4f, rollDegrees = 1.4f, nodDegrees = 3.5f, swayRate = 1.25f;
        [Tooltip("Hand holds on the songbook, in this holder's frame (set by the builder from the body's height).")]
        public Vector3 gripL, gripR;
        public float lean = 3f;

        Vector3 _base; float _phase; Transform _head; bool _placed;

        void Start()
        {
            GameObject m = GameObject.Find(Marker);
            Vector3 at = m != null ? m.transform.position : new Vector3(-39f, 0f, 1f);
            _base = at + offset;
            transform.position = _base;
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            _phase = (offset.x * 1.7f + offset.z) * 2.1f;
            var pose = GetComponent<Town12Pose>();
            if (pose != null) { pose.mode = Town12Pose.Mode.Push; pose.gripL = gripL; pose.gripR = gripR; pose.lean = lean; }
            _placed = true;
            Count++;
        }

        void OnDestroy() { if (_placed) { Count--; _placed = false; } }

        void Update()
        {
            float t = Time.time * swayRate + _phase;
            transform.rotation = Quaternion.Euler(0f, yaw + Mathf.Sin(t) * swayDegrees, Mathf.Sin(t * 0.5f + 1f) * rollDegrees);
        }

        void LateUpdate()
        {
            if (_head == null)
                foreach (Transform c in GetComponentsInChildren<Transform>(true)) if (c.name == "head") { _head = c; break; }
            if (_head == null) return;
            float beat = Mathf.Abs(Mathf.Sin(Time.time * 2.6f + _phase)) * nodDegrees;
            _head.localRotation = _head.localRotation * Quaternion.Euler(beat - nodDegrees * 0.4f, 0f, 0f);
        }
    }
}
