using UnityEngine;

namespace WorldTour.World
{
    /// <summary>
    /// ART-K: a lamp post or pole between the lens and her, a little off the line to her, was not faded and crossed the whole picture. This says when a slender
    /// standing thing is well in front of her and fills much of the picture's height. It uses only the camera's matrices, so it holds from any direction
    /// (the mouse look, the orbit camera). Off: <see cref="On"/> = false.
    /// </summary>
    public static class PoleGuard
    {
        public static bool On = true;
        public const float MaxThick = 2.1f, MinTall = 2.0f;
        public const float Span = 0.5f, SpanBack = 0.42f;   // share of the picture height that hides it, and (hidden) that keeps it hidden
        public const float InFront = 1.5f;                   // metres nearer the lens than she is

        public static bool Slender(Bounds b) { return b.size.x < MaxThick && b.size.z < MaxThick && b.size.y > MinTall; }

        static Component s_Owner;
        static Camera s_Cam;
        static Matrix4x4 s_View;
        static bool s_Seen;

        /// <summary>PERF30: read the lens once before a run of <see cref="Hides"/> calls (its camera is looked up once, its matrices once per run).</summary>
        public static void Lens(Component owner)
        {
            if (s_Owner != owner || s_Cam == null) { s_Owner = owner; s_Cam = owner.GetComponent<Camera>(); }
            s_Seen = On && s_Cam != null;
            if (s_Seen) s_View = s_Cam.projectionMatrix * s_Cam.worldToCameraMatrix;
        }

        /// <summary><see cref="Blocks"/> with the lens last given to <see cref="Lens"/>.</summary>
        public static bool Hides(Bounds b, Vector3 who, bool hidden) { return s_Seen && Blocks(b, s_View, who, hidden); }

        /// <summary>viewProjection = projection * world-to-camera of the lens in use.</summary>
        public static bool Blocks(Bounds b, Matrix4x4 viewProjection, Vector3 who, bool hidden)
        {
            if (!On || !Slender(b)) return false;
            Vector3 c = b.center;
            Vector4 lo = viewProjection * new Vector4(c.x, b.min.y, c.z, 1f), hi = viewProjection * new Vector4(c.x, b.max.y, c.z, 1f);
            Vector4 her = viewProjection * new Vector4(who.x, who.y + 1f, who.z, 1f);
            bool loSeen = lo.w > 0.2f, hiSeen = hi.w > 0.2f;
            if (!loSeen && !hiSeen) return false;   // behind the lens
            float depth = loSeen && hiSeen ? (lo.w + hi.w) * 0.5f : (loSeen ? lo.w : hi.w);
            if (depth > her.w - InFront) return false;
            float x = loSeen && hiSeen ? Mathf.Min(Mathf.Abs(lo.x / lo.w), Mathf.Abs(hi.x / hi.w)) : Mathf.Abs(loSeen ? lo.x / lo.w : hi.x / hi.w);
            if (x > 1.1f) return false;   // beside the picture
            float y0 = loSeen ? Mathf.Clamp(lo.y / lo.w, -1f, 1f) : -1f, y1 = hiSeen ? Mathf.Clamp(hi.y / hi.w, -1f, 1f) : 1f;
            return Mathf.Abs(y1 - y0) * 0.5f >= (hidden ? SpanBack : Span);
        }
    }
}
