using UnityEngine;

namespace WorldTour.World
{
    /// <summary>The floating interaction marker: always faces the camera, bobs, sways and pulses a little. Move <see cref="holder"/> children, not the root.</summary>
    public class MarkerBob : MonoBehaviour
    {
        public Transform holder;
        public float amplitude = 0.16f, speed = 2.6f, sway = 7f, pulse = 0.06f;
        /// <summary>ART-H (review item 16), 0 = off (the trunk's marker): nearer than capNear metres to the lens the marker shrinks, so it is never bigger on screen than at capNear.</summary>
        public float capNear;
        public static float NearScale(float distance, float capNear) { return capNear > 0f ? Mathf.Clamp01(distance / capNear) : 1f; }
        Camera cam;
        float phase;
        Vector3 holderScale = Vector3.one;

        void OnEnable()
        {
            phase = transform.position.x * 1.7f + transform.position.z * 0.9f;
            if (holder != null) holderScale = holder.localScale;
        }

        void LateUpdate()
        {
            if (cam == null || !cam.isActiveAndEnabled) cam = Camera.main;
            if (cam != null) transform.rotation = cam.transform.rotation * Quaternion.Euler(0f, 180f, 0f);
            if (holder == null) return;
            float t = Time.time * speed + phase;
            holder.localPosition = new Vector3(0f, Mathf.Sin(t) * amplitude, 0f);
            holder.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 0.5f) * sway);
            float size = capNear > 0f && cam != null ? NearScale(Vector3.Distance(cam.transform.position, transform.position), capNear) : 1f;
            holder.localScale = holderScale * ((1f + Mathf.Sin(t * 2f) * pulse) * size);
        }
    }
}
