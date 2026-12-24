using UnityEngine;
using UnityEngine.InputSystem;

namespace WorldTour.Game.Ui
{
    /// <summary>
    /// RK1: fingers for the few places that read only Mouse.current. In this build a finger does not move or press the mouse
    /// (IPAD3: that is why tap-to-walk had to read the touchscreen), so those places did nothing on the iPad. No touchscreen: nothing changes.
    /// </summary>
    public static class TouchPoint
    {
        /// <summary>A tap picks up and drops a piece while she decorates her home.</summary>
        public static bool HomeOn = true;
        /// <summary>A finger held on the left or right third steers the airship, as a held mouse button does.</summary>
        public static bool FlightOn = true;
        /// <summary>A finger press counts as input for the "time played" timer.</summary>
        public static bool PlayTimeOn = true;
        /// <summary>A tap outside the sound panel closes it, as a click does.</summary>
        public static bool SoundOn = true;

        /// <summary>A finger went down this frame; where (screen pixels).</summary>
        public static bool Began(out Vector2 pos)
        {
            Touchscreen ts = Touchscreen.current;
            if (ts != null && ts.primaryTouch.press.wasPressedThisFrame) { pos = ts.primaryTouch.position.ReadValue(); return true; }
            pos = default(Vector2);
            return false;
        }

        /// <summary>-1 in the left third, 1 in the right third, 0 between: the airship's rule for the mouse.</summary>
        public static float Side(float x, float width)
        {
            float f = x / Mathf.Max(1f, width);
            return f < 0.33f ? -1f : f > 0.67f ? 1f : 0f;
        }

        /// <summary>The sum of the sides of every finger that is down (two thumbs on both sides cancel).</summary>
        public static float HeldSide(float width)
        {
            Touchscreen ts = Touchscreen.current;
            if (ts == null) return 0f;
            float d = 0f;
            var touches = ts.touches;
            for (int i = 0; i < touches.Count; i++)
                if (touches[i].press.isPressed) d += Side(touches[i].position.ReadValue().x, width);
            return d;
        }
    }
}
