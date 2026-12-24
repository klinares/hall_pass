using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace WorldTour.World
{
    /// <summary>Stage 21 (IPAD3): the plain maths of the touch controls, no engine state, so edit-mode tests can pin it.</summary>
    public static class TouchMath
    {
        /// <summary>Share of the stick's radius that does nothing (a resting thumb).</summary>
        public const float DeadZone = 0.15f;
        /// <summary>The smallest tap target in CSS points (Apple's rule).</summary>
        public const float MinTapCss = 44f;
        /// <summary>The size the hit areas are grown to: well over the minimum: a card still popping in, or a button that pulses (the hint bulb breathes by about 8 percent), never ends under 44.</summary>
        public const float PadTargetCss = 50f;
        /// <summary>A touch that lasts longer or moves farther than this is not a tap (it is a drag).</summary>
        public const float TapMaxSeconds = 0.5f, TapMaxPixels = 24f;

        /// <summary>The stick value for a thumb at <paramref name="offset"/> from the stick centre: zero inside the dead zone, then 0 to 1 along the same direction (full deflection = key speed).</summary>
        public static Vector2 Stick(Vector2 offset, float radius, float dead)
        {
            if (radius <= 0.0001f) return Vector2.zero;
            float m = offset.magnitude / radius;
            if (m <= dead) return Vector2.zero;
            float scaled = (Mathf.Min(m, 1f) - dead) / Mathf.Max(0.0001f, 1f - dead);
            return offset.normalized * Mathf.Clamp01(scaled);
        }

        /// <summary>Where the knob is drawn: the thumb's offset held inside the ring.</summary>
        public static Vector2 KnobOffset(Vector2 offset, float radius) { return offset.sqrMagnitude > radius * radius ? offset.normalized * radius : offset; }

        public static bool InCircle(Vector2 p, Vector2 centre, float radius) { return (p - centre).sqrMagnitude <= radius * radius; }

        /// <summary>The size in canvas units that makes <paramref name="cssPoints"/> CSS points, given how many CSS pixels one canvas unit covers.</summary>
        public static float UnitsFor(float cssPoints, float cssPerUnit) { return cssPerUnit <= 0.0001f ? cssPoints : cssPoints / cssPerUnit; }

        /// <summary>How far to grow each side of a rect of <paramref name="size"/> to reach <paramref name="min"/> (0 when already big enough).</summary>
        public static float GrowPerSide(float size, float min) { return size >= min ? 0f : (min - size) / 2f; }

        public static bool IsTap(float seconds, float pixels) { return seconds <= TapMaxSeconds && pixels <= TapMaxPixels; }

        /// <summary>The safe margin in canvas units: the larger of a fixed comfort margin and the page's inset (CSS px) converted to units.</summary>
        public static float Margin(float comfortUnits, float insetCss, float cssPerUnit) { return Mathf.Max(comfortUnits, UnitsFor(insetCss, cssPerUnit)); }

        public static bool IsPortrait(float width, float height) { return height > width * 1.0001f; }

        /// <summary>ART-B: a pin or tag text on a touch device. The "E: " keyboard prefix is dropped (the verb stays); any other text is returned as it is. Nothing is added.</summary>
        public static string PinText(string text)
        {
            if (text != null && text.StartsWith("E: ", StringComparison.Ordinal)) return text.Substring(3);
            return text;
        }

        /// <summary>ART-B: the "walk with the arrow keys or click the ground" strip is a keyboard hint: it is not shown on a touch device.</summary>
        public static bool WalkHintShown(bool touch) { return !touch; }

        /// <summary>ART-B: the lowest a dog bubble may sit above the canvas bottom: the usual floor, or <paramref name="keepAbove"/> when a button that must stay clear (the bark button) is up (0 = none).</summary>
        public static float BubbleFloor(float normalFloor, float keepAbove) { return keepAbove > 0f ? Mathf.Max(normalFloor, keepAbove) : normalFloor; }

        /// <summary>ART-B: the centre (anchor top-left, pivot centre) of a pill that sits under the hearts and coins row: one gutter in, below the row's height and a small gap.</summary>
        public static Vector2 PillBelowHud(float pillW, float pillH, float gutter, float hudH, float gap) { return new Vector2(gutter + pillW * .5f, -(gutter + hudH + gap + pillH * .5f)); }

        /// <summary>BUILD24: the centre (anchor top-right, pivot centre) of a pill under the "stickers n/10" pill, right-aligned with it: left of the round button's column
        /// (one gutter, the button, 6), below the sound button and the sticker button under it (48 + 10 + 48) and a gap of 4. extraRight and extraTop are what the page's safe area asks beyond the gutter.</summary>
        public static Vector2 PillUnderStickers(float pillW, float pillH, float gutter, float tap, float extraRight, float extraTop)
        {
            return new Vector2(-(extraRight + gutter + tap + 6f + pillW * .5f), -(extraTop + gutter + tap + 10f + tap + 4f + pillH * .5f));
        }
    }

    /// <summary>Stage 21 (IPAD3): is the touch layer on. Only on a touch tablet (the iPad profile) or with touch=on in the URL; touch=off forces it off.</summary>
    public static class TouchMode
    {
        public static bool On;
        public static string Why = "desktop";
        public static bool TurnCardWords;   // turncard=on: the portrait card carries a line (default off until the adviser approves the words)

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { On = false; Why = "desktop"; TurnCardWords = false; s_Inited = false; }
        static bool s_Inited;

        public static bool Decide(string urlValue, bool ipadProfile, out string why)
        {
            if (string.Equals(urlValue, "off", StringComparison.OrdinalIgnoreCase) || urlValue == "0") { why = "url off"; return false; }
            if (string.Equals(urlValue, "on", StringComparison.OrdinalIgnoreCase) || urlValue == "1") { why = "url on"; return true; }
            why = ipadProfile ? "ipad" : "desktop";
            return ipadProfile;
        }

        public static void Init(string url)
        {
            if (s_Inited) return;
            s_Inited = true;
            IpadProfile.Init(url);   // idempotent; the profile must be decided before we ask
            string why;
            On = Decide(IpadProfile.Query(url, "touch"), IpadProfile.On, out why);
            Why = why;
            TurnCardWords = string.Equals(IpadProfile.Query(url, "turncard"), "on", StringComparison.OrdinalIgnoreCase);
            Debug.Log("WT_TOUCH on=" + (On ? 1 : 0) + " why=" + why);
        }
    }

    /// <summary>
    /// Stage 21 (IPAD3): reads fingers. One poll a frame (any caller): a touch that begins on the stick or the action button belongs to it until it lifts; any other touch that
    /// begins while the world is free is a tap on the world (it walks her, or picks what a click would pick: the same ClickUsed path as the mouse). The joystick value is
    /// analog with a dead zone. The action button presses E by writing an E key press into the keyboard device, so every E consumer works unchanged.
    /// </summary>
    public static class TouchInput
    {
        public enum Zone { World, Stick, Button, Ignored }

        /// <summary>Set by the on-screen controls: which control (if any) a touch beginning here belongs to.</summary>
        public static Func<Vector2, Zone> ZoneAt;
        /// <summary>Stick centre (screen px) and radius, set by the controls each frame.</summary>
        public static Vector2 StickCentre; public static float StickRadius = 100f;
        /// <summary>The portrait card is up: no touch does anything in the world.</summary>
        public static bool Blocked;

        public static Vector2 Stick { get; private set; }
        public static bool StickHeld { get; private set; }
        public static bool Tap { get; private set; }
        public static Vector2 TapPos { get; private set; }
        public static bool ButtonPressedThisFrame { get; private set; }
        public static bool ButtonHeld { get; private set; }
        /// <summary>True while the click the world is handling came from a finger (the UI test uses a ray cast, not the mouse's pointer).</summary>
        public static bool CurrentIsTouch;
        public static int ActionPresses;

        const int Max = 10;
        static readonly Zone[] s_Owner = new Zone[Max];
        static readonly bool[] s_Down = new bool[Max];
        static int s_Frame = -1;
        static bool s_ReleaseE;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { ZoneAt = null; Blocked = false; Stick = Vector2.zero; StickHeld = false; Tap = false; ButtonPressedThisFrame = false; ButtonHeld = false; CurrentIsTouch = false; s_Frame = -1; s_ReleaseE = false; ActionPresses = 0; for (int i = 0; i < Max; i++) { s_Down[i] = false; s_Owner[i] = Zone.World; } }

        public static void Poll()
        {
            if (s_Frame == Time.frameCount) return;
            s_Frame = Time.frameCount;
            Tap = false; ButtonPressedThisFrame = false;
            if (s_ReleaseE) { s_ReleaseE = false; WriteE(false); }
            var ts = Touchscreen.current;
            Vector2 stick = Vector2.zero; bool stickHeld = false, btn = false;
            if (ts == null) { Stick = Vector2.zero; StickHeld = false; ButtonHeld = false; return; }
            var touches = ts.touches;
            for (int i = 0; i < touches.Count && i < Max; i++)
            {
                var t = touches[i];
                bool down = t.press.isPressed;
                Vector2 pos = t.position.ReadValue();
                if (!down && !s_Down[i] && t.press.wasPressedThisFrame && MouseLook.Live && !Blocked && !WorldInput.Paused && (ZoneAt == null || ZoneAt(pos) == Zone.World)) { Tap = true; TapPos = pos; }   // LOOK1: down and up inside one frame
                if (down && !s_Down[i])
                {
                    Zone z = Zone.World;
                    if (Blocked || WorldInput.Paused) z = Zone.Ignored;
                    else if (ZoneAt != null) z = ZoneAt(pos);
                    s_Owner[i] = z;
                    if (z == Zone.World) { if (MouseLook.Live) MouseLook.TouchDown(i, pos); else { Tap = true; TapPos = pos; } }   // LOOK1: with the look on, a tap counts when the finger lifts
                    else if (z == Zone.Button) { ButtonPressedThisFrame = true; }
                }
                // LOOK1: a finger that began on the world: it turns the view while it drags, and is a tap if it lifts where it began
                if (s_Owner[i] == Zone.World && MouseLook.TouchOwned(i))
                {
                    if (down) MouseLook.TouchMove(i, pos);
                    else { bool tap; Vector2 at; MouseLook.TouchUp(i, out tap, out at); if (tap) { Tap = true; TapPos = at; } }
                }
                s_Down[i] = down;
                if (!down) continue;
                if (s_Owner[i] == Zone.Stick && !WorldInput.Paused && !Blocked)
                {
                    stickHeld = true;
                    stick = TouchMath.Stick(pos - StickCentre, StickRadius, TouchMath.DeadZone);
                    StickRaw = pos - StickCentre;
                }
                else if (s_Owner[i] == Zone.Button) btn = true;
            }
            MouseLook.TouchPinch();   // LOOK1
            Stick = stick; StickHeld = stickHeld; ButtonHeld = btn;
            if (!stickHeld) StickRaw = Vector2.zero;
        }

        public static Vector2 StickRaw { get; private set; }

        /// <summary>Presses E once (down now, up on the next poll). Every consumer reads Keyboard.current.eKey.wasPressedThisFrame, so this does what the key does.</summary>
        public static void PressE()
        {
            WriteE(true);
            s_ReleaseE = true;
            ActionPresses++;
        }

        static void WriteE(bool down)
        {
            try
            {
                Keyboard kb = Keyboard.current;
                if (kb == null) kb = InputSystem.AddDevice<Keyboard>();
                using (StateEvent.From(kb, out InputEventPtr ptr))
                {
                    kb.eKey.WriteValueIntoEvent(down ? 1f : 0f, ptr);
                    InputSystem.QueueEvent(ptr);
                }
            }
            catch (Exception e) { Debug.LogWarning("[touch] E key write failed: " + e.Message); }
        }
    }
}
