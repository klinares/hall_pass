using UnityEngine;

namespace WorldTour.World
{
    /// <summary>
    /// CAM37: the pure part of the one third-person camera (no scene, no input devices, no native engine calls), so edit-mode tests can pin it.
    /// The view is the place's own follow offset turned round her (yaw), raised or lowered (pitch) and pulled in or out (zoom). At (0, 0, 1) it is exactly the old view.
    /// </summary>
    public static class Cam37Math
    {
        public const float ElevMin = 4f, ElevMax = 70f;        // degrees above the ground: near ground level to a high view
        public const float NearDist = 2.6f;                    // metres at the closest zoom: over her shoulder
        public const float WideStandard = 26f, WideIpad = 20f, WideLite = 18f;   // metres at the widest zoom
        public const float PivotUp = 1.35f;                    // the point the view turns round rises to this (her shoulders) when close or low
        public const float MinLensY = 0.5f;                    // the lens is never at or under the floor
        public const float DragYawPerWidth = 360f, DragPitchPerHeight = 120f;

        public static float Elevation(Vector3 std) { return Mathf.Atan2(std.y, Mathf.Sqrt(std.x * std.x + std.z * std.z)) * Mathf.Rad2Deg; }
        /// <summary>The way a lens at this offset looks, flat, degrees from +z towards +x.</summary>
        public static float Heading(Vector3 off) { return Mathf.Atan2(-off.x, -off.z) * Mathf.Rad2Deg; }

        /// <summary>The closest and widest zoom for a place whose standard lens distance is r0.</summary>
        public static float ZoomMin(float r0) { return Mathf.Clamp(NearDist / Mathf.Max(0.1f, r0), 0.12f, 1f); }
        public static float ZoomMax(float r0, float wide) { return Mathf.Max(1f, wide / Mathf.Max(0.1f, r0)); }

        /// <summary>The same limits in every place: all the way round, from near the ground to high up, from the shoulder to wide.</summary>
        public static LookMath.Limits Limits(Vector3 std, float wide)
        {
            float el0 = Elevation(std), r0 = std.magnitude;
            return new LookMath.Limits { Yaw = 180f, PitchDown = Mathf.Max(0f, el0 - ElevMin), PitchUp = Mathf.Max(0f, ElevMax - el0), ZoomIn = ZoomMin(r0), ZoomOut = ZoomMax(r0, wide) };
        }

        /// <summary>The lens from the point it turns round. With (std, 0, 0, 1) it returns std.</summary>
        public static Vector3 Offset(Vector3 std, float yaw, float pitch, float zoom)
        {
            float r = std.magnitude;
            if (r < 0.01f) return std;
            if (yaw == 0f && pitch == 0f && zoom == 1f) return std;
            float el0 = Elevation(std);
            float el = Mathf.Clamp(el0 + pitch, Mathf.Min(ElevMin, el0), Mathf.Max(ElevMax, el0)) * Mathf.Deg2Rad;
            float az = Mathf.Atan2(std.x, std.z) + yaw * Mathf.Deg2Rad;
            float ce = Mathf.Cos(el);
            return new Vector3(Mathf.Sin(az) * ce, Mathf.Sin(el), Mathf.Cos(az) * ce) * (r * zoom);
        }

        /// <summary>How far the turning point rises above her feet: nothing in the standard view, her shoulders when close up or low down.</summary>
        public static float Pivot(Vector3 std, float pitch, float zoom)
        {
            float zmin = ZoomMin(std.magnitude), el0 = Elevation(std);
            float close = zmin < 0.999f ? Mathf.Clamp01((1f - zoom) / (1f - zmin)) : 0f;
            float low = el0 > ElevMin + 0.5f ? Mathf.Clamp01(-pitch / (el0 - ElevMin)) : 0f;
            return PivotUp * Mathf.Max(close, low);
        }

        /// <summary>Is a person at <paramref name="p"/> between the lens and her (or right against the lens)? Her own side of the line is left alone: who she talks to is never hidden.</summary>
        public static bool PersonInWay(Vector3 lens, Vector3 her, Vector3 p, bool already)
        {
            float slack = already ? 0.2f : 0f;
            float nx = p.x - lens.x, nz = p.z - lens.z;
            float hx = her.x - p.x, hz = her.z - p.z;
            if (hx * hx + hz * hz < (0.6f - slack * 0.5f) * (0.6f - slack * 0.5f)) return false;
            if (nx * nx + nz * nz < (1.1f + slack) * (1.1f + slack) && lens.y < p.y + 2.6f + slack) return true;
            float dx = her.x - lens.x, dz = her.z - lens.z, len2 = dx * dx + dz * dz;
            if (len2 < 0.04f) return false;
            float s = (nx * dx + nz * dz) / len2;
            if (s <= 0f || s >= 0.82f + slack * 0.2f) return false;
            float ox = nx - dx * s, oz = nz - dz * s;
            if (ox * ox + oz * oz > (0.55f + slack) * (0.55f + slack)) return false;
            float lineY = Mathf.Lerp(lens.y, her.y + 1.1f, s);
            return lineY < p.y + 1.9f + slack;
        }

        /// <summary>A wall, a ceiling or a floor by its size: thin one way and over 3 m the other two. Indoors the camera never fades these away (it is kept inside them instead).</summary>
        public static bool IsShellSize(Vector3 size)
        {
            float lo = Mathf.Min(size.x, Mathf.Min(size.y, size.z)), hi = Mathf.Max(size.x, Mathf.Max(size.y, size.z));
            float mid = size.x + size.y + size.z - lo - hi;
            return lo < 1f && mid > 2.4f && hi > 3f;
        }
    }

    /// <summary>
    /// CAM37: the camera eases round behind her as she walks. A view set by hand stays while she stands, and for <see cref="HoldWalkSeconds"/> of walking. No swing for a
    /// view less than <see cref="StartAngle"/> from behind her or before she has walked one way for a moment (small sidesteps). Pure.
    /// </summary>
    public sealed class Cam37Follow
    {
        public const float HoldWalkSeconds = 3f;
        public const float SteadyNear = 0.9f, SteadyFlip = 1.2f, FlipAngle = 120f;
        public const float StartAngle = 22f, StopAngle = 0.8f;
        public const float MaxRate = 80f, MinRate = 12f, Accel = 160f;   // degrees per second (and per second): gentle
        public const float HeadTol = 25f;

        public float Walked = 99f, Steady, Omega;
        public bool Swinging;
        float _ref, _side;
        bool _hasRef;

        public void Reset() { Walked = 99f; Stop(); }
        /// <summary>She turned or reset the view herself.</summary>
        public void Hand() { Walked = 0f; Stop(); }
        void Stop() { Steady = 0f; Omega = 0f; Swinging = false; _hasRef = false; _side = 0f; }

        /// <summary>
        /// The change to the wanted view turn this frame, degrees. <paramref name="heading"/>: the way she faces; <paramref name="yaw"/>: the wanted turn;
        /// <paramref name="behind"/>: the turn that puts the lens behind her. <paramref name="allowed"/> false (reduced motion, a framed view, a card): never turns.
        /// </summary>
        public float Step(float dt, bool walking, float heading, float yaw, float behind, bool allowed)
        {
            if (!allowed || !walking) { Stop(); return 0f; }
            Walked += dt;
            if (!_hasRef || Mathf.Abs(Mathf.DeltaAngle(heading, _ref)) > HeadTol) { _ref = heading; _hasRef = true; Steady = 0f; }
            else Steady += dt;
            float diff = Mathf.DeltaAngle(yaw, behind), ad = Mathf.Abs(diff);
            if (!Swinging)
            {
                float need = ad > FlipAngle ? SteadyFlip : SteadyNear;
                if (Walked >= HoldWalkSeconds && ad > StartAngle && Steady >= need) { Swinging = true; _side = Mathf.Sign(diff); }
            }
            else if (ad < StopAngle) Swinging = false;
            // walking straight at the lens "behind" is as far one way as the other: keep to the side the swing began on
            if (Swinging && ad > 150f && _side != 0f && Mathf.Sign(diff) != _side) diff += 360f * _side;
            float want = Swinging ? Mathf.Clamp(8f + Mathf.Abs(diff) * 1.2f, MinRate, MaxRate) : 0f;
            Omega = Mathf.MoveTowards(Omega, want, Accel * dt);
            float max = Omega * dt;
            return Mathf.Clamp(diff, -max, max);
        }
    }

    /// <summary>
    /// CAM37: walking keys and the joystick are relative to the camera. The camera's heading is taken when a key goes down (or the stick swings more than 30 degrees) and held
    /// while it stays down, so a view that eases round behind her never bends a straight walk into a circle; turning the view by hand while walking turns the walk with it. Pure.
    /// </summary>
    public sealed class Cam37Keys
    {
        float _ref, _hand;
        Vector2 _key;
        int _frame = -9;

        public void Reset() { _frame = -9; _hand = 0f; }
        public void HandTurned(float degrees) { _hand += degrees; }
        public bool Held(int frame) { return frame - _frame <= 1; }
        /// <summary>The heading a key held now would use (for the tests' state line).</summary>
        public float Current(float head, int frame) { return Held(frame) ? _ref + _hand : head; }

        public Vector3 Dir(Vector2 key, float head, int frame)
        {
            if (frame - _frame > 2 || Vector2.Angle(key, _key) > 30f) { _ref = head; _key = key; }
            else _ref += _hand;
            _hand = 0f; _frame = frame;
            return LookMath.Turn(key, _ref);
        }
    }
}
