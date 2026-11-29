using UnityEngine;

namespace WorldTour.World
{
    /// <summary>
    /// The dog trots after the target and stops a little behind her. Phase 11A: when she has stood still for <see cref="sitAfter"/> seconds and he has caught up,
    /// he sits (his body tips back, haunches down, front paws stay on the ground) and wags his tail; he gets up as soon as she moves.
    /// The tail is the dog model's last bone toward the back (found once), turned side to side after the Animator has posed it.
    /// </summary>
    public class DogFollower : MonoBehaviour
    {
        public Transform target;
        public Transform rig, tail, legFL, legFR, legBL, legBR;
        public float followDistance = 1.7f, speed = 5.6f;
        [Tooltip("The prefab's nose points along its own -z, so the root turns this many degrees past the way he travels (phase 8.3: he trotted tail first).")]
        public float noseYaw = 180f;
        [Tooltip("Optional. Found on the figure when empty. Gets the float parameter \"Speed\" (phase 8.1 contract).")]
        public Animator animator;
        [Tooltip("Phase 11A: seconds she stands still before he sits.")]
        public float sitAfter = 2f;
        [Tooltip("Phase 11A: how far the body tips back when he sits, degrees, and how far the rig drops (metres) so the front paws stay down.")]
        public float sitPitch = 24f, sitDrop = 0.06f;
        [Tooltip("Phase 11A builder RIFF: the shepherd carries his bushy tail low: degrees the tail's root bone is turned down after the Animator (0 = as the clip has it).")]
        public float tailDroop = 55f;
        float phase, trot;
        float _still, _sit, _wagPhase;
        Vector3 _lastTarget;
        Transform _tailBone, _tailRoot;
        bool _tailLooked;
        bool _logged;

        /// <summary>0 standing, 1 sitting (eased).</summary>
        public float Sit { get { return _sit; } }

        /// <summary>The root rotation that points his nose along <paramref name="dir"/> (flat): the root's +z turned by <paramref name="noseYaw"/>.</summary>
        public static Quaternion Facing(Vector3 dir, float noseYaw) { return Quaternion.LookRotation(dir, Vector3.up) * Quaternion.Euler(0f, noseYaw, 0f); }

        /// <summary>Phase 11A: whether he should be sitting: she has been still long enough and he is close behind her, not trotting.</summary>
        public static bool ShouldSit(float stillSeconds, float sitAfter, float gap, float followDistance, float moved)
        {
            return stillSeconds >= sitAfter && gap <= followDistance + 0.35f && moved < 0.05f;
        }

        void Awake() { if (animator == null) animator = GetComponentInChildren<Animator>(); }

        void Start()
        {
            if (_logged) return;
            _logged = true;
            // phase 11A builder RIFF: which riff this is (the browser test reads it)
            var smr = GetComponentInChildren<SkinnedMeshRenderer>();
            Debug.Log("WT_RIFF_LOOK mesh=" + (smr != null && smr.sharedMesh != null ? smr.sharedMesh.name : "none") + " mat=" + (smr != null && smr.sharedMaterial != null ? smr.sharedMaterial.name : "none")
                + " size=" + (animator != null ? animator.transform.lossyScale.x.ToString("F2", System.Globalization.CultureInfo.InvariantCulture) : "?")
                + " rim=" + RimText(smr));
        }

        void Update()
        {
            if (target == null) return;
            Vector3 p = transform.position;
            Vector3 to = target.position - p; to.y = 0;
            float d = to.magnitude;
            float moved = 0f;
            if (d > followDistance)
            {
                float step = Mathf.Min(speed * Mathf.Clamp01((d - followDistance) * 1.2f + 0.25f) * Time.deltaTime, d - followDistance);
                Vector3 np = Obstacle.PushOut(p + (to / d) * step, 0.3f);
                np.y = 0;
                moved = (np - p).magnitude / Mathf.Max(Time.deltaTime, 0.0001f);
                transform.position = np;
            }
            if (d > 0.2f && _sit < 0.5f)
            {
                Quaternion want = Facing(to / d, noseYaw);
                transform.rotation = Quaternion.Slerp(transform.rotation, want, 1f - Mathf.Exp(-9f * Time.deltaTime));
            }

            // she stands still: count; she moves: he is up at once
            Vector3 tp = target.position; tp.y = 0f;
            if ((tp - _lastTarget).sqrMagnitude > 0.0004f) _still = 0f; else _still += Time.deltaTime;
            _lastTarget = tp;
            bool sit = ShouldSit(_still, sitAfter, d, followDistance, moved);
            _sit = Mathf.MoveTowards(_sit, sit ? 1f : 0f, Time.deltaTime * (sit ? 2.5f : 6f));

            AnimSafe.Float(animator, "Speed", moved);
            trot = Mathf.MoveTowards(trot, Mathf.Clamp01(moved / 2f), Time.deltaTime * 6f);
            phase += Time.deltaTime * (9f + moved) * trot;
            float s = Mathf.Sin(phase) * 35f * trot;
            if (legFL != null) legFL.localRotation = Quaternion.Euler(s, 0, 0);
            if (legBR != null) legBR.localRotation = Quaternion.Euler(s, 0, 0);
            if (legFR != null) legFR.localRotation = Quaternion.Euler(-s, 0, 0);
            if (legBL != null) legBL.localRotation = Quaternion.Euler(-s, 0, 0);
            float e = _sit * _sit * (3f - 2f * _sit);   // smoothstep
            if (rig != null)
            {
                // the nose is the root's -z, so a positive pitch lifts the nose and puts the haunches down
                rig.localPosition = new Vector3(0, Mathf.Abs(Mathf.Sin(phase)) * 0.06f * trot + 0.01f * Mathf.Sin(Time.time * 2.6f) - sitDrop * e, 0);
                rig.localRotation = Quaternion.Euler(sitPitch * e, 0f, 0f);
            }
            if (tail != null) tail.localRotation = Quaternion.Euler(-35f, Mathf.Sin(Time.time * 14f) * 28f, 0);
        }

        void LateUpdate()
        {
            if (!_tailLooked) { _tailLooked = true; _tailBone = FindTailBone(); _tailRoot = TailRoot(_tailBone); }
            // the shepherd's tail hangs low (the clips carry it up and out)
            if (_tailRoot != null && tailDroop != 0f) _tailRoot.rotation = Quaternion.AngleAxis(tailDroop, transform.right) * _tailRoot.rotation;
            if (_sit < 0.01f || _tailBone == null) return;
            _wagPhase += Time.deltaTime * (PropMotion.Reduced ? 7f : 15f);
            float wag = Mathf.Sin(_wagPhase) * 38f * _sit;
            _tailBone.rotation = Quaternion.AngleAxis(wag, transform.up) * _tailBone.rotation;
        }

        /// <summary>His second material's shader and whether this platform runs it (a shader the web build stripped shows as missing or unsupported).</summary>
        static string RimText(SkinnedMeshRenderer smr)
        {
            if (smr == null) return "none";
            Material[] m = smr.sharedMaterials;
            if (m.Length < 2 || m[1] == null || m[1].shader == null) return "none";
            return m[1].shader.name.Replace(' ', '_') + (m[1].shader.isSupported ? ":ok" : ":unsupported");
        }

        /// <summary>Phase 11A builder RIFF: the first bone of the tail chain: up from the tail's last bone while the parent has this one as its only child bone.</summary>
        public static Transform TailRoot(Transform tail)
        {
            if (tail == null) return null;
            Transform t = tail;
            while (t.parent != null && t.parent.childCount == 1 && t.parent.parent != null) t = t.parent;
            return t;
        }

        /// <summary>
        /// The tail: of the model's bones that end a chain ("..._end"), the one farthest toward his back end (the root's +z) and above his knees; its parent is the
        /// bone that turns. Null when the model has no such bone (then he only sits).
        /// </summary>
        Transform FindTailBone()
        {
            Transform best = null; float bestZ = float.MinValue;
            Transform model = animator != null ? animator.transform : transform;
            foreach (Transform t in model.GetComponentsInChildren<Transform>(true))
            {
                if (!t.name.EndsWith("_end") || t.parent == null) continue;
                Vector3 local = transform.InverseTransformPoint(t.position);
                if (local.y < 0.25f) continue;   // feet
                if (local.z > bestZ) { bestZ = local.z; best = t.parent; }
            }
            if (best != null) Debug.Log("WT_RIFF_TAIL bone=" + best.name);
            return best;
        }
    }
}
