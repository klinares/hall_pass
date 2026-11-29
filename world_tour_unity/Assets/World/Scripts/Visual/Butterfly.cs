using UnityEngine;

namespace WorldTour.World
{
    /// <summary>
    /// Phase 11A: a butterfly in the hub's park. Two flat wings (children made by the builder) flap; the body drifts along a slow figure of eight round
    /// <see cref="home"/>, bobbing up and down. No physics, no particles, no allocation: a dozen of them cost a few draw calls.
    /// Under reduced motion they flap slowly and drift less.
    /// </summary>
    public class Butterfly : MonoBehaviour
    {
        public Transform wingL, wingR;
        public Vector3 home;
        public float radius = 2.5f, height = 1.4f, speed = 0.35f, phase;

        void Start() { if (home == Vector3.zero) home = transform.position; }

        void Update()
        {
            float calm = PropMotion.Reduced ? 0.35f : 1f;
            float t = Time.time * speed * calm + phase;
            Vector3 p = home + new Vector3(Mathf.Sin(t) * radius, height + Mathf.Sin(t * 2.7f) * 0.35f, Mathf.Sin(t * 2f) * radius * 0.5f);
            Vector3 v = p - transform.position;
            transform.position = p;
            v.y = 0f;
            if (v.sqrMagnitude > 1e-6f) transform.rotation = Quaternion.LookRotation(v.normalized, Vector3.up);
            float flap = Mathf.Sin(Time.time * 18f * calm + phase * 3f) * 55f;
            if (wingL != null) wingL.localRotation = Quaternion.Euler(0f, 0f, 10f + flap);
            if (wingR != null) wingR.localRotation = Quaternion.Euler(0f, 0f, -10f - flap);
        }
    }
}
