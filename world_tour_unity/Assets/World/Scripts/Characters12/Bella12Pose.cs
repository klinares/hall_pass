using UnityEngine;

namespace WorldTour.World.Characters12
{
    /// <summary>
    /// Phase 12.1 (CHAR12b, CHAR12c, r4 CHAR12d): poses Bellatrix every frame. In r4 her skeleton is reshaped like the people's (Dog12.JointPos) and the
    /// armature's own clips are no longer played (they would write the old bone positions back): this component poses her from her rest, after DogFollower.
    /// <list type="bullet">
    /// <item><b>Stand:</b> her rest, breathing a little, the tail hanging low.</item>
    /// <item><b>Trot</b> (when she moves, or <see cref="forceTrot"/> for shots): a dog's trot, diagonal pairs together (left front with right hind), each paw sweeping
    /// back along the ground under her and swinging forward low; the front paw folds back at the wrist in the swing, the hind paw at the hock; the body bobs
    /// twice a stride, the tail lifts a little and sways, the head nods. Stride frequency rises with speed (1.7 to 3.2 a second), the paw sweep is capped so
    /// a fast run does not over-stretch her (DogFollower moves her up to 5.6 m/s).</item>
    /// <item><b>Sit and look up at the Star, mouth open</b> (DogFollower.Sit, or <see cref="forceSit"/>): the body tips back and drops until the rump touches the
    /// ground, the front legs stand straight under the chest, the hind legs fold with the hocks on the ground and the paws forward, the long tail lies along the
    /// ground behind her with a slow sweep, the neck and head turn up to the Star's face.</item>
    /// <item>She pants all the time (the "Pant" blend shape), faster after a trot.</item>
    /// </list>
    /// Every bone is put back to its rest rotation at the start of each late update, so nothing accumulates. Needs the Bellatrix mesh (Char12Body, dog) on the same root.
    /// </summary>
    [DefaultExecutionOrder(500)]
    [DisallowMultipleComponent]
    public sealed class Bella12Pose : MonoBehaviour
    {
        [Tooltip("Height of the Star's face above her feet (world metres); she looks up there.")]
        public float lookHeight = 1.32f;
        [Tooltip("For shots and tests: sit and look up whatever DogFollower says (0 = follow DogFollower).")]
        [Range(0f, 1f)] public float forceSit;
        [Tooltip("Where to look when there is no DogFollower target (shots): a world point; zero = straight ahead and up.")]
        public Vector3 lookAt;
        [Tooltip("How far her body tips back when she sits (degrees); the drop is worked out so her rump reaches the ground.")]
        public float sitPitch = 34f;
        [Tooltip("For shots: trot in place at this speed (m/s); 0 = trot as fast as she really moves.")]
        public float forceTrot;
        [Tooltip("For shots: hold the trot at this phase of the stride (0..1); negative = let it run.")]
        public float trotPhase = -1f;

        DogFollower _f;
        SkinnedMeshRenderer _smr;
        int _pant = -1;
        Transform _rig, _pelvis, _back, _neck, _head, _headEnd;
        readonly Transform[][] _legs = new Transform[4][];
        readonly Transform[] _tail = new Transform[5];
        Transform[] _all;
        Quaternion[] _rest;
        // rest, in the root's space with the rig at rest: each leg's toe (end), its foot vector (wrist or hock to toe), its middle joint (elbow or stifle)
        readonly Vector3[] _toe = new Vector3[4], _foot = new Vector3[4], _mid = new Vector3[4];
        readonly Vector3[][] _pawLow = new Vector3[4][];
        Vector3 _rump, _pivot;
        float _sitDeg;   // POL35
        float _speed, _gait, _trotW, _panting, _phase, _sweep;
        Vector3 _lastPos;
        bool _ready, _seen;

        static readonly string[][] LegNames =
        {
            new[] { "Bone.017", "Bone.018", "Bone.019", "Bone.019_end" }, new[] { "Bone.014", "Bone.015", "Bone.016", "Bone.016_end" },
            new[] { "Bone.008", "Bone.009", "Bone.010", "Bone.010_end" }, new[] { "Bone.011", "Bone.012", "Bone.013", "Bone.013_end" },
        };
        // FL with BR, FR with BL
        static readonly float[] LegPhase = { 0f, 0.5f, 0.5f, 0f };
        /// <summary>12.1 r5: about how thick her tail is (world metres, half its depth) at each tail joint, root to tip (Dog12's tail profile x 0.66).</summary>
        static readonly float[] TailR = { 0.05f, 0.072f, 0.08f, 0.07f, 0.032f };

        /// <summary>0 standing .. 1 sitting, as she is posed this frame.</summary>
        public float SitWeight { get; private set; }
        /// <summary>0 standing .. 1 trotting, as she is posed this frame.</summary>
        public float TrotWeight { get { return _trotW; } }

        void Awake()
        {
            // r4: the armature's clips are not used (they key the old bone positions)
            foreach (var an in GetComponentsInChildren<Animator>(true)) an.runtimeAnimatorController = null;
        }

        void Start() { Find(); }

        /// <summary>Poses her once outside play mode (the editor stills), as one frame of the late update would.</summary>
        public void EditorPose()
        {
            Find();
            if (forceTrot > 0f) { _speed = forceTrot; _trotW = 1f; }
            Pose(0f);
        }

        /// <summary>12.1 r5: one frame of <paramref name="dt"/> seconds, as the late update would pose it (edit-mode tests and the editor probe move her and step).</summary>
        public void Step(float dt)
        {
            if (!_ready) Find();
            if (_ready) Pose(dt);
        }

        /// <summary>12.1 r5: the stride she trots with at <paramref name="v"/> m/s: strides a second, the share of a stride each paw is on the ground, and half the paw's
        /// sweep under her (metres). The sweep speed back under her (2 x sweep x strides / share) equals v, so a paw on the ground stands still.</summary>
        public static Vector3 Stride(float v)
        {
            v = Mathf.Max(0f, v);
            float f = Mathf.Clamp(1.6f + 0.75f * v, 1.6f, 4.6f);
            float duty = Mathf.Lerp(0.5f, 0.3f, Kit12.Smooth(2.5f, 5.5f, v));
            return new Vector3(f, duty, v * duty / (2f * f));
        }

        void Find()
        {
            _f = GetComponent<DogFollower>();
            if (_f == null) _f = GetComponentInParent<DogFollower>();
            Transform body = transform.Find("Body12");
            _smr = body != null ? body.GetComponent<SkinnedMeshRenderer>() : null;
            Transform[] all = GetComponentsInChildren<Transform>(true);
            Transform By(string n) { foreach (Transform t in all) if (t.name == n) return t; return null; }
            _rig = _f != null && _f.rig != null ? _f.rig : By("Rig");
            _pelvis = By("Bone"); _back = By("Bone.001"); _neck = By("Bone.002"); _head = By("Bone.003"); _headEnd = By("Bone.003_end");
            for (int l = 0; l < 4; l++) _legs[l] = new[] { By(LegNames[l][0]), By(LegNames[l][1]), By(LegNames[l][2]), By(LegNames[l][3]) };
            string[] tn = { "Bone.004", "Bone.005", "Bone.006", "Bone.007", "Bone.007_end" };
            for (int i = 0; i < 5; i++) _tail[i] = By(tn[i]);
            _all = new Transform[] { _pelvis, _back, _neck, _head, _tail[0], _tail[1], _tail[2], _tail[3],
                                     _legs[0][0], _legs[0][1], _legs[0][2], _legs[1][0], _legs[1][1], _legs[1][2], _legs[2][0], _legs[2][1], _legs[2][2], _legs[3][0], _legs[3][1], _legs[3][2] };
            _rest = new Quaternion[_all.Length];
            for (int i = 0; i < _all.Length; i++) if (_all[i] != null) _rest[i] = _all[i].localRotation;
            _ready = _head != null && _neck != null && _pelvis != null && _tail[0] != null && _tail[1] != null && _tail[2] != null;
            for (int l = 0; l < 4 && _ready; l++) if (_legs[l][0] == null || _legs[l][1] == null || _legs[l][2] == null || _legs[l][3] == null) _ready = false;
            if (!_ready) return;
            // the rest in root space (the rig at rest for the reading)
            Vector3 rp = Vector3.zero; Quaternion rr = Quaternion.identity;
            if (_rig != null) { rp = _rig.localPosition; rr = _rig.localRotation; _rig.localPosition = Vector3.zero; _rig.localRotation = Quaternion.identity; }
            for (int l = 0; l < 4; l++)
            {
                Transform[] g = _legs[l];
                _toe[l] = transform.InverseTransformPoint(g[3].position);
                _foot[l] = transform.InverseTransformVector(g[3].position - g[2].position);
                _mid[l] = transform.InverseTransformPoint(g[1].position);
            }
            // 12.1 r5: two points under each hind paw (its back and front pad, design units off the toe joint), in the pastern bone's rest frame
            {
                var cb0 = GetComponent<Char12Body>();
                Rest12 rr0 = cb0 != null ? cb0.rest : null;
                float kd = rr0 != null && rr0.design > 0f ? rr0.design : 0.66f;
                for (int l = 2; l < 4; l++)
                {
                    int bi = rr0 != null ? rr0.Index(LegNames[l][2]) : -1;
                    if (bi < 0 || bi >= rr0.bind.Length) { _pawLow[l] = null; continue; }
                    Vector3 toeR = rr0.At(LegNames[l][3]);
                    _pawLow[l] = new[] { rr0.bind[bi].MultiplyPoint3x4(toeR + new Vector3(0f, -0.023f * kd, 0.0f)), rr0.bind[bi].MultiplyPoint3x4(toeR + new Vector3(0f, -0.023f * kd, -0.095f * kd)),
                                         rr0.bind[bi].MultiplyPoint3x4(new Vector3(toeR.x, 0.021f * kd, toeR.z + 0.103f * kd)) };   // and the back of the foot (the probe's lowest vertex)
                }
            }
            // the point of the buttock (design 0.58 high, 0.50 back): what touches the ground when she sits
            float k = 0.66f;
            var cb = GetComponent<Char12Body>();
            if (cb != null && cb.rest != null && cb.rest.design > 0f) k = cb.rest.design;
            _rump = new Vector3(transform.InverseTransformPoint(_pelvis.position).x, 0.58f * k, 0.5f * k);
            // she sits by tipping back round her shoulders (the front legs stay straight under them), not round the middle of her body
            _pivot = (transform.InverseTransformPoint(_legs[0][0].position) + transform.InverseTransformPoint(_legs[1][0].position)) * 0.5f;
            if (_rig != null) { _rig.localPosition = rp; _rig.localRotation = rr; }
            _sitDeg = DogSit35.Degrees(sitPitch, _pivot, _rump, 0.03f * transform.lossyScale.y);   // POL35
            _lastPos = transform.position;
        }

        void LateUpdate()
        {
            if (!_ready) { if (_smr == null) Find(); return; }
            Pose(Time.deltaTime);
        }

        static float Frac(float x) { return x - Mathf.Floor(x); }

        void Pose(float dt)
        {
            if (_smr == null) { Transform body = transform.Find("Body12"); if (body != null) _smr = body.GetComponent<SkinnedMeshRenderer>(); }
            if (_smr != null && _pant < 0 && _smr.sharedMesh != null) _pant = _smr.sharedMesh.GetBlendShapeIndex("Pant");
            for (int i = 0; i < _all.Length; i++) if (_all[i] != null) _all[i].localRotation = _rest[i];

            float scale = transform.lossyScale.y;
            Vector3 up = Vector3.up, nose = -transform.forward, right = Vector3.Cross(up, nose).normalized;
            float ground = transform.position.y;

            // how fast she goes (or the shot's trot)
            if (dt > 0f)
            {
                Vector3 dp = transform.position - _lastPos; dp.y = 0f;
                float v = _seen ? dp.magnitude / dt : 0f;
                _seen = true;
                if (forceTrot > 0f) v = forceTrot;
                _speed = Mathf.Lerp(_speed, v, 1f - Mathf.Exp(-8f * dt));
                _trotW = Mathf.MoveTowards(_trotW, forceTrot > 0f ? 1f : Kit12.Smooth(0.15f, 0.8f, _speed), dt * 4f);
            }
            _lastPos = transform.position;

            float sit = forceSit > 0f ? forceSit : (_f != null ? _f.Sit : 0f);
            float e = sit * sit * (3f - 2f * sit);
            SitWeight = e;
            float tw = _trotW * (1f - e);

            // the stride. 12.1 r5 (CHAR12e, TESTER 12.1 P1-5): r4 capped the strides at 3.2 a second and the sweep at 0.15 m, so above 1.25 m/s the paws slid
            // (a third of her speed behind the Star's walk, two thirds behind her run). Now the strides rise with speed to 4.6 a second and above 2.5 m/s each paw
            // is on the ground for less of the stride (duty 0.5 down to 0.3: a flying trot), so the sweep back under her always matches her speed (Stride)
            Vector3 sd = Stride(_speed);
            float f = sd.x, duty = sd.y, amp = sd.z;
            if (trotPhase >= 0f) _gait = Frac(trotPhase); else _gait = Frac(_gait + f * dt);
            float crouch = 0.035f * Kit12.Smooth(2.5f, 5.5f, _speed) * tw;   // a little lower in the fast trot: longer reach for the legs

            // the body: tip back and drop so the rump reaches the ground (sitting); bob twice a stride (trotting); breathe (standing)
            if (_rig != null)
            {
                Quaternion pitch = Quaternion.Euler(_sitDeg * e + 1.2f * tw * Mathf.Sin(_gait * 12.566f), 0f, 0f);
                float drop = 0f;
                if (e > 0f)
                {
                    Vector3 r = _pivot + Quaternion.Euler(_sitDeg, 0f, 0f) * (_rump - _pivot);
                    drop = Mathf.Max(0f, r.y - 0.03f * scale) * e;
                }
                float bob = 0.011f * tw * Mathf.Cos(_gait * 12.566f) + 0.003f * (1f - tw) * Mathf.Sin(Time.time * 2.4f);
                _rig.localRotation = pitch;
                _rig.localPosition = _pivot - pitch * _pivot + new Vector3(0f, bob - drop - crouch, 0f);
            }

            // legs: each paw to its place (standing: its rest; trotting: along its stride; sitting: front paws a little forward, hind legs folded)
            for (int l = 0; l < 4; l++)
            {
                Transform[] g = _legs[l];
                bool front = l < 2;
                Vector3 toe = transform.TransformPoint(_toe[l]);
                Vector3 footV = transform.TransformVector(_foot[l]);
                float len = footV.magnitude;
                if (tw > 0.001f)
                {
                    float u = Frac(_gait + LegPhase[l] + (front ? 0f : 0.03f));
                    float along, lift = 0f, swing = 0f;
                    if (u < duty) along = amp * (1f - 2f * u / duty);   // on the ground: sweeps back under her as fast as she goes
                    else
                    {
                        float s = (u - duty) / (1f - duty), es = s * s * (3f - 2f * s);
                        along = amp * (-1f + 2f * es);
                        swing = Mathf.Sin(s * Mathf.PI);
                        lift = (front ? 0.075f : 0.06f) * scale * swing;
                    }
                    toe += (nose * along + up * lift) * tw;
                    // the paw folds back as it swings (front at the wrist, hind at the hock)
                    Vector3 folded = (front ? (-nose * 0.75f - up * 0.65f) : (-nose * 0.45f - up * 0.9f)).normalized * len;
                    footV = Vector3.Slerp(footV, folded, swing * tw * (front ? 0.95f : 0.6f));
                }
                Vector3 wrist = toe - footV;
                if (tw > 0.001f)
                {
                    // 12.1 r5: past the leg's reach the pastern turns toward the shoulder (or hip) and the paw stays where it is (the front leg is nearly straight at rest)
                    Vector3 top = g[0].position;
                    float reach = (g[1].position - top).magnitude + (g[2].position - g[1].position).magnitude, dd = (wrist - top).magnitude;
                    if (dd > reach * 0.96f)
                    {
                        Vector3 alt = toe + (top - toe).normalized * len;
                        wrist = Vector3.Lerp(wrist, alt, Kit12.Smooth(reach * 0.96f, reach * 1.0f, dd) * tw);
                        footV = toe - wrist;
                    }
                }
                Vector3 hint = transform.TransformPoint(_mid[l]) + (front ? -nose : nose) * 0.12f * scale;
                if (e > 0.001f)
                {
                    if (front)
                    {
                        Vector3 st = transform.TransformPoint(_toe[l]) + nose * 0.04f * scale;
                        Vector3 sv = transform.TransformVector(_foot[l]);
                        wrist = Vector3.Lerp(wrist, st - sv, e);
                        footV = Vector3.Slerp(footV, sv, e);
                    }
                    else
                    {
                        // the hock on the ground just behind the hip, the paw lying forward
                        Vector3 hip = g[0].position;
                        // 12.1 r5 (TESTER 12.1 P2-6: the hind paws 2-3 cm under the floor): the hock a little higher and the paw flatter, so the pad rests on the floor
                        Vector3 hock = new Vector3(hip.x, ground + 0.036f * scale, hip.z) - nose * 0.03f * scale;
                        hock.y = ground + 0.036f * scale;
                        Vector3 sv = (nose * 0.99f - up * 0.1f).normalized * len;
                        wrist = Vector3.Lerp(wrist, hock, e);
                        footV = Vector3.Slerp(footV, sv, e);
                        hint = Vector3.Lerp(hint, hip + nose * 0.3f * scale + up * 0.12f * scale, e);
                    }
                }
                Ik12.TwoBone(g[0], g[1], g[2], wrist, hint, 1f);
                Ik12.Aim(g[2], g[3], footV, 1f);
                if (!front && e > 0.001f && _pawLow[l] != null)
                {
                    // 12.1 r5 (TESTER 12.1 P2-6): the folded hind paw's pad must not go under the floor: two points under the paw (its back and front), carried by
                    // the pastern bone; if the lower is under the floor, the hock goes up by that much and the leg is solved again
                    Matrix4x4 m = g[2].localToWorldMatrix;
                    float low = Mathf.Min(m.MultiplyPoint3x4(_pawLow[l][0]).y, Mathf.Min(m.MultiplyPoint3x4(_pawLow[l][1]).y, m.MultiplyPoint3x4(_pawLow[l][2]).y));
                    float under = ground + 0.003f * scale - low;
                    if (under > 0f)
                    {
                        Ik12.TwoBone(g[0], g[1], g[2], wrist + up * under, hint, 1f);
                        Ik12.Aim(g[2], g[3], footV, 1f);
                    }
                }
            }

            // the tail: standing, it hangs low as it rests; trotting, a little out behind and swaying; sitting, along the ground behind her, sweeping slowly
            if (tw > 0.001f)
            {
                Vector3 c = _tail[1].position - _tail[0].position;
                Vector3 want = (-nose * 0.75f - up * 0.66f).normalized;
                Ik12.Aim(_tail[0], _tail[1], Vector3.Slerp(c.normalized, want, 0.45f) * c.magnitude, tw);
                float sway = Mathf.Sin(_gait * 6.2832f) * 9f * tw;
                _tail[1].rotation = Quaternion.AngleAxis(sway, up) * _tail[1].rotation;
                _tail[2].rotation = Quaternion.AngleAxis(sway * 0.7f, up) * _tail[2].rotation;
            }
            if (e > 0.001f)
            {
                _sweep += dt * (PropMotion.Reduced ? 1.2f : 2.4f);
                for (int i = 0; i < 4; i++)
                {
                    Transform t = _tail[i], c = _tail[i + 1];
                    if (t == null || c == null) continue;
                    Vector3 cur = c.position - t.position;
                    if (cur.sqrMagnitude < 1e-8f) continue;
                    float onGround = Mathf.Clamp01((t.position.y - ground) / (0.1f * scale));
                    Vector3 back = -nose + right * Mathf.Sin(_sweep) * 0.35f * (i / 3f);
                    Vector3 want = i == 0 ? (back * 0.5f + Vector3.down).normalized : Vector3.Lerp(back.normalized, (back * 0.4f + Vector3.down).normalized, onGround * 0.8f);
                    t.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(cur, want * cur.magnitude), e * 0.9f) * t.rotation;
                    // 12.1 r5 (TESTER 12.1 P2-6: the tail up to 8.9 cm under the floor): the next joint stays at least the tail's thickness above the ground
                    float r = TailR[i + 1] * scale, lowY = ground + r;
                    Vector3 seg = c.position - t.position;
                    if (c.position.y < lowY && seg.sqrMagnitude > 1e-8f)
                    {
                        float len2 = seg.magnitude, dy = Mathf.Clamp(lowY - t.position.y, -len2 * 0.95f, len2 * 0.95f);
                        Vector3 flat = Vector3.ProjectOnPlane(seg, Vector3.up);
                        if (flat.sqrMagnitude < 1e-8f) flat = -nose;
                        Vector3 want2 = flat.normalized * Mathf.Sqrt(len2 * len2 - dy * dy) + Vector3.up * dy;
                        t.rotation = Quaternion.FromToRotation(seg, want2) * t.rotation;
                    }
                }
            }

            // the head: a small nod in the trot; looking up at her (always a little toward her; fully while sitting)
            if (tw > 0.001f) _neck.rotation = Quaternion.AngleAxis(2.5f * tw * Mathf.Sin(_gait * 12.566f + 0.8f), right) * _neck.rotation;
            Vector3 face;
            if (_f != null && _f.target != null) face = _f.target.position + up * lookHeight;
            else if (lookAt != Vector3.zero) face = lookAt;
            else face = _head.position + nose * 1.2f + up * 0.7f;
            float lookW = Mathf.Lerp(0.25f, 1f, e) * (1f - 0.5f * tw);
            if (_headEnd != null)
            {
                Vector3 cur = (_headEnd.position - _head.position).normalized;
                Vector3 want = (face - _head.position).normalized;
                Quaternion q = Quaternion.FromToRotation(cur, want);
                float ang; Vector3 ax; q.ToAngleAxis(out ang, out ax);
                if (ang > 180f) ang -= 360f;
                ang = Mathf.Clamp(ang, -55f, 55f) * lookW;
                if (Mathf.Abs(ang) > 0.01f && ax.sqrMagnitude > 1e-6f)
                {
                    _neck.rotation = Quaternion.AngleAxis(ang * 0.45f, ax) * _neck.rotation;
                    _head.rotation = Quaternion.AngleAxis(ang * 0.55f, ax) * _head.rotation;
                }
            }

            // panting: faster after a trot, a happy steady pant when she sits
            _panting = Mathf.MoveTowards(_panting, Mathf.Max(_trotW, 0.35f), dt * 0.5f);
            _phase += dt * Mathf.Lerp(7f, 13f, _panting) * (PropMotion.Reduced ? 0.6f : 1f);
            if (_smr != null && _pant >= 0) _smr.SetBlendShapeWeight(_pant, 55f + 45f * Mathf.Sin(_phase));
        }
    }
}
