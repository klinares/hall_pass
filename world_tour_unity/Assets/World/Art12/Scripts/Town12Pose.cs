using UnityEngine;
using WorldTour.World.Characters12;

namespace WorldTour.World.Art12
{
    /// <summary>
    /// Phase 12.2 (TOWN12d): a pose set by code on a CHAR12 person (Crew12_* / Folk12_*), after the Animator and after Char12Body's calm walk and relaxed
    /// arms, for what the clips do not have: sitting (benches, cafe chairs, the bus stop, a swing), riding a bike (hips on the saddle, feet on turning
    /// pedals, hands on the bars, a forward lean) and pushing a stroller (hands on its handle while the walk clip moves the legs).
    /// <para>Every value is in THIS object's frame (the holder the person stands in, facing its +z): <see cref="seat"/> is where the hip joints sit,
    /// <see cref="gripL"/>/<see cref="gripR"/> where the hands hold, <see cref="pedal"/> the crank centre. The bones are found once; nothing accumulates (the
    /// Animator rewrites every bone each frame) and nothing is allocated per frame. Runs after Char12Body (order 0) and Bellatrix's pose (500).</para>
    /// </summary>
    [DefaultExecutionOrder(600)]
    public sealed class Town12Pose : MonoBehaviour
    {
        public enum Mode { Sit, Ride, Push, Swing }

        public Mode mode = Mode.Sit;
        [Tooltip("Where the hip joints go (sitting, riding): the seat's top, local to this object. A little behind the seat's middle.")]
        public Vector3 seat = new Vector3(0f, 0.485f, -0.02f);
        [Tooltip("Local height of the ground the feet rest on (sitting).")]
        public float floor;
        [Tooltip("Hand holds, local (riding: the bars; pushing: the handle; swing: the chains). Zero: hands rest on the thighs.")]
        public Vector3 gripL, gripR;
        [Tooltip("Riding: the crank centre (local) and the pedal circle's radius; turns per metre travelled.")]
        public Vector3 pedal = new Vector3(0f, 0.4f, -0.05f);
        public float pedalRadius = 0.17f, turnsPerMetre = 0.32f;
        [Tooltip("Forward lean of the upper body, degrees (riding, pushing).")]
        public float lean;
        [Tooltip("How far apart the knees are, metres either side of the middle.")]
        public float knees = 0.11f;

        Transform _hips, _spine;
        readonly Transform[] _leg = new Transform[6];   // upperleg.l, lowerleg.l, foot.l, upperleg.r, lowerleg.r, foot.r
        readonly Transform[] _arm = new Transform[6];   // upperarm.l, lowerarm.l, wrist.l, upperarm.r, lowerarm.r, wrist.r
        bool _found, _ok;
        float _crank;
        Vector3 _last;

        void FindBones()
        {
            _found = true;
            Transform[] all = GetComponentsInChildren<Transform>(true);   // once
            Transform By(string n) { for (int i = 0; i < all.Length; i++) if (all[i].name == n) return all[i]; return null; }
            _hips = By("hips"); _spine = By("spine");
            string[] legs = { "upperleg.l", "lowerleg.l", "foot.l", "upperleg.r", "lowerleg.r", "foot.r" };
            string[] arms = { "upperarm.l", "lowerarm.l", "wrist.l", "upperarm.r", "lowerarm.r", "wrist.r" };
            _ok = _hips != null;
            for (int i = 0; i < 6; i++) { _leg[i] = By(legs[i]); _arm[i] = By(arms[i]); _ok &= _leg[i] != null && _arm[i] != null; }
            _last = transform.position;
        }

        void LateUpdate()
        {
            if (!_found) FindBones();
            if (!_ok) return;
            Vector3 up = transform.up, fwd = transform.forward, right = transform.right;
            if (mode == Mode.Ride)
            {
                Vector3 dp = transform.position - _last;
                _crank = Mathf.Repeat(_crank + Vector3.Dot(dp, fwd) * turnsPerMetre * 2f * Mathf.PI, 2f * Mathf.PI);
            }
            _last = transform.position;

            if (mode != Mode.Push)
            {
                // the hips: both hip joints onto the seat, a thigh's thickness above it
                Vector3 mid = (_leg[0].position + _leg[3].position) * 0.5f;
                float thigh = (_leg[1].position - _leg[0].position).magnitude;
                Vector3 want = transform.TransformPoint(seat) + up * (0.2f * thigh);
                _hips.position += want - mid;
            }
            if (lean != 0f && _spine != null) _spine.rotation = Quaternion.AngleAxis(lean, right) * _spine.rotation;

            if (mode != Mode.Push)
                for (int s = 0; s < 2; s++)
                {
                    Transform ul = _leg[s * 3], ll = _leg[s * 3 + 1], ft = _leg[s * 3 + 2];
                    float thigh = (ll.position - ul.position).magnitude, shin = (ft.position - ll.position).magnitude;
                    float side = s == 0 ? -1f : 1f;
                    Vector3 hip = ul.position;
                    Vector3 target;
                    if (mode == Mode.Ride)
                    {
                        float a = _crank + (s == 0 ? 0f : Mathf.PI);
                        Vector3 c = transform.TransformPoint(pedal) + right * (side * 0.13f);
                        target = c + fwd * (pedalRadius * Mathf.Cos(a)) + up * (pedalRadius * Mathf.Sin(a)) + up * 0.06f;
                    }
                    else
                    {
                        // the thigh level and forward, the knees a little apart; the shin straight down to the floor, or hanging if the floor is too far
                        Vector3 knee = hip + fwd * (thigh * 0.97f) + right * (side * 0.03f) + up * (thigh * 0.12f);
                        float ankleAbove = 0.075f * thigh / 0.4f;
                        float drop = Vector3.Dot(knee - transform.TransformPoint(new Vector3(0f, floor, 0f)), up) - ankleAbove;
                        if (mode == Mode.Swing || drop >= shin) target = knee - up * shin * 0.98f + fwd * (shin * 0.15f);
                        else
                        {
                            drop = Mathf.Max(0.05f, drop);
                            target = knee - up * drop + fwd * Mathf.Sqrt(Mathf.Max(0f, shin * shin - drop * drop)) * 0.98f;
                        }
                        target += right * (side * knees * 0.3f);
                    }
                    Ik12.TwoBone(ul, ll, ft, target, hip + fwd * 0.5f + up * 0.35f + right * (side * knees), 1f);
                }

            for (int s = 0; s < 2; s++)
            {
                Transform u = _arm[s * 3], l = _arm[s * 3 + 1], w = _arm[s * 3 + 2];
                float side = s == 0 ? -1f : 1f;
                Vector3 g = s == 0 ? gripL : gripR;
                if (g != Vector3.zero)
                {
                    Vector3 hint = u.position - fwd * 0.25f - up * 0.3f + right * (side * 0.25f);
                    Ik12.TwoBone(u, l, w, transform.TransformPoint(g), hint, 1f);
                }
                else if (mode == Mode.Sit || mode == Mode.Swing)
                {
                    // hands resting on the thighs
                    float ua = (l.position - u.position).magnitude, fa = (w.position - l.position).magnitude;
                    Ik12.Aim(u, l, (-up * 0.92f + fwd * 0.3f + right * (side * 0.06f)).normalized * ua, 1f);
                    Ik12.Aim(l, w, (fwd * 0.85f - up * 0.35f - right * (side * 0.22f)).normalized * fa, 1f);
                }
            }
        }
    }
}
