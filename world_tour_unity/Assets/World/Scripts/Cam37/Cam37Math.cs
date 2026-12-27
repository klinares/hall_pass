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

        // ---------------------------------------------------------------- BUILD37 round 2: walls outdoors, and rooms

        public const float NearMin = 4f;          // metres from her head: walls never bring the lens nearer (a closer zoom she chose herself is kept)
        public const float ElevComfort = 38f;     // degrees: the most a wall raises the lens (never a steep look down)
        const float LiftStep = 4f, LiftCost = 0.12f;   // a degree of rise counts as this many metres of pulling in: a slight rise is preferred

        public struct Fit
        {
            public float Lift;     // degrees of rise
            public float Share;    // share (0..1) of the distance from her head
            public float Wall;     // metres from her head to the first solid thing on the chosen line (only when Through)
            public bool Through;   // nothing is clear at the minimum: the lens passes through (walls are not drawn from behind)
        }

        /// <summary>A room: walls on three or four sides that are drawn from inside only, so the lens keeps its distance and passes through them.</summary>
        public static bool IsRoomPlace(string place) { return LookMath.IsRoom(place) || place == "Rest20" || place == "Dog16" || place == "Bake22"; }

        /// <summary>Where the lens goes when something solid stands between her head and the wanted spot: full distance if it can, then a small rise, then nearer (never under
        /// <see cref="NearMin"/>); if even that is blocked it stays at the minimum and passes through.</summary>
        public static Fit Settle(Cam360Set.VoxelGrid g, Vector3 head, Vector3 lens)
        {
            var best = new Fit { Share = 1f };
            float len = (lens - head).magnitude;
            if (g == null || len < 0.05f) return best;
            float ct = Cam360.ClearTarget(g, head, lens);
            if (ct >= 0.999f) return best;
            float min = Mathf.Min(len, NearMin);
            float el0 = Mathf.Asin(Mathf.Clamp((lens.y - head.y) / len, -1f, 1f)) * Mathf.Rad2Deg;
            float room = Mathf.Max(0f, ElevComfort - el0);
            float score = float.MaxValue, far = -1f, farLift = 0f;
            for (float e = 0f; e <= room + 0.001f; e += LiftStep)
            {
                float d = (e == 0f ? ct : Cam360.ClearTarget(g, head, Cam360.Move(head, lens, new Vector2(0f, e)))) * len;
                if (d > far + 0.05f) { far = d; farLift = e; }
                if (d < min - 0.01f) continue;
                float c = (len - d) + e * LiftCost;
                if (c < score) { score = c; best = new Fit { Lift = e, Share = Mathf.Min(1f, d / len) }; }
            }
            if (score < float.MaxValue) return best;
            // nothing is clear this far out. Near the minimum (a post a step short of it) stop there; else pass through
            return new Fit { Lift = farLift, Share = min / len, Wall = Mathf.Max(0f, far), Through = true };
        }

        /// <summary>The pitch (degrees below level) of a pulled-in or raised lens: her middle stays where the place's own view has it, so she is framed the same, only larger.</summary>
        public static float FramePitch(Vector3 lensStd, Vector3 lookStd, Vector3 lens, Vector3 feet)
        {
            Vector3 mid = feet + Vector3.up * 0.9f;
            return Mathf.Min(50f, PitchDownTo(lens, mid) + PitchDownTo(Vector3.zero, lookStd) - PitchDownTo(lensStd, mid));
        }
        static float PitchDownTo(Vector3 from, Vector3 to)
        {
            Vector3 d = to - from;
            return Mathf.Atan2(-d.y, Mathf.Max(0.05f, Mathf.Sqrt(d.x * d.x + d.z * d.z))) * Mathf.Rad2Deg;
        }

        /// <summary>Is a face with its middle at <paramref name="c"/> and facing <paramref name="n"/> an outside face of the room's side or back walls? Pure.</summary>
        public static bool Outward(Vector3 c, Vector3 n, float xMin, float xMax, float faceZ, float farZ, float top)
        {
            if (c.y > top + 0.25f) return false;
            bool along = c.z > faceZ - 1f && c.z < farZ + 1.5f, across = c.x > xMin - 1.5f && c.x < xMax + 1.5f;
            if (along && n.x < -0.5f && c.x < xMin + 0.3f && c.x > xMin - 1.5f) return true;
            if (along && n.x > 0.5f && c.x > xMax - 0.3f && c.x < xMax + 1.5f) return true;
            return across && n.z > 0.5f && c.z > farZ - 0.3f && c.z < farZ + 1.5f;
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
