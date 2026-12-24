using UnityEngine;

namespace WorldTour.World
{
    /// <summary>
    /// ART-K: the "..." talk bubbles were large and sat over the hearts, coins and counter pills. They are smaller, follow distance (nearer than <see cref="Near"/> metres
    /// they stop growing) and are not drawn where they would cover the HUD. Off: <see cref="On"/> = false (ART-H's cap alone is left).
    /// </summary>
    public static class MarkerSize
    {
        public static bool On = true;
        public const float Base = 0.72f, Near = 14f;
        public const float HalfWidth = 0.76f, HalfHeight = 0.55f;   // the bubble mesh with its outline, metres
        // the HUD corners in canvas units (1366 x 768, match 0.5): hearts and coins; sound, home, stickers and the counter pill
        public const float LeftW = 290f, LeftH = 72f, RightW = 440f, RightH = 175f;

        public static float Scale(float distance) { return Base * Mathf.Clamp01(distance / Near); }

        /// <summary>Whether a box in screen pixels (origin bottom left) touches a HUD corner.</summary>
        public static bool OverHud(Rect box, float screenW, float screenH)
        {
            float s = Mathf.Sqrt(screenW / 1366f * (screenH / 768f));
            if (box.yMax > screenH - LeftH * s && box.xMin < LeftW * s) return true;
            return box.yMax > screenH - RightH * s && box.xMax > screenW - RightW * s;
        }

        /// <summary>MarkerBob's size factor. capNear 0 (the wardrobe trunk's marker) is left alone.</summary>
        public static float Factor(Camera cam, Vector3 at, float capNear)
        {
            if (capNear <= 0f || cam == null) return 1f;
            float distance = Vector3.Distance(cam.transform.position, at);
            if (!On) return MarkerBob.NearScale(distance, capNear);
            float f = Scale(distance);
            Vector3 p = cam.WorldToScreenPoint(at);
            if (p.z <= 0.1f) return f;
            float perMetre = cam.pixelHeight * 0.5f * cam.projectionMatrix.m11 / p.z;
            var box = new Rect(p.x - HalfWidth * f * perMetre, p.y - HalfHeight * f * perMetre, 2f * HalfWidth * f * perMetre, 2f * HalfHeight * f * perMetre);
            return OverHud(box, cam.pixelWidth, cam.pixelHeight) ? 0f : f;
        }
    }
}
