using System.Collections.Generic;
using UnityEngine;
using WorldTour.Game.Prefs;

namespace WorldTour.World
{
    /// <summary>
    /// LIFE1: one object that adds small movements on top of what the Animator and the character code pose, late in the frame (after Char12Body 0, Bellatrix 500,
    /// Town12Pose 600). Bones only: no root, collider or click target is moved. Nothing is allocated per frame.
    /// </summary>
    [DefaultExecutionOrder(700)]
    public sealed class LifeDirector : MonoBehaviour
    {
        /// <summary>A bone with our turn or shift on it. When the Animator has not rewritten it since, the old value is put back first, so nothing piles up.</summary>
        struct Slot
        {
            public Transform T;
            Quaternion _baseQ, _wroteQ; Vector3 _baseP, _wroteP; bool _rot, _pos;

            public void Rotate(Quaternion world)
            {
                if (T == null) return;
                if (_rot && Same(T.localRotation, _wroteQ)) T.localRotation = _baseQ;
                _baseQ = T.localRotation;
                T.rotation = world * T.rotation;
                _wroteQ = T.localRotation; _rot = true;
            }

            public void Shift(Vector3 world)
            {
                if (T == null) return;
                if (_pos && T.localPosition == _wroteP) T.localPosition = _baseP;
                _baseP = T.localPosition;
                T.position += world;
                _wroteP = T.localPosition; _pos = true;
            }

            public void Restore()
            {
                if (T == null) return;
                if (_rot && Same(T.localRotation, _wroteQ)) T.localRotation = _baseQ;
                if (_pos && T.localPosition == _wroteP) T.localPosition = _baseP;
                _rot = _pos = false;
            }

            static bool Same(Quaternion a, Quaternion b) { return a.x == b.x && a.y == b.y && a.z == b.z && a.w == b.w; }
        }

        sealed class Actor
        {
            public Transform Root; public bool Dog, IsPlayer, Found, Desynced, HasIk;
            public Slot Head, Spine, Hips, ArmL, ArmR, SkirtF, SkirtB, Tail0, Tail1, Rig;
            public SkinnedMeshRenderer Skin; public Animator Anim;
            public float Seed, Look, Speed; public Vector2 Aim; public Vector3 Last; public bool Seen, Posed;
        }

        static readonly int MoveState = Animator.StringToHash("Move"), SpeedId = Animator.StringToHash("Speed");
        /// <summary>How far from her others still move; halved on Lite.</summary>
        static float NearEnough { get { return LiteLevel.On ? 7f : 14f; } }

        readonly Dictionary<Transform, Actor> _actors = new Dictionary<Transform, Actor>();
        PlayerController _player;
        Transform _playerBody, _target;
        Vector3 _targetUp;
        float _nextScan, _shown, _still, _idleW, _idleT = -1f, _idleGap = 6f, _happyT = -1f, _nextTarget;
        int _idle, _happySeen;

        /// <summary>What plays now (tests and logs): -1 none, 0 look around, 1 weight shift, 2 stretch.</summary>
        public int IdleMove { get { return _idleT >= 0f ? _idle : -1; } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Make()
        {
            string url = Application.absoluteURL ?? "";
            if (url.IndexOf("life=off", System.StringComparison.OrdinalIgnoreCase) >= 0) LifeSwitch.On = false;
            if (!LifeSwitch.On) return;
            var go = new GameObject("Life1");
            DontDestroyOnLoad(go);
            go.AddComponent<LifeDirector>();
            go.AddComponent<LifeScenery>();
        }

        void Update()
        {
            if (Time.unscaledTime >= _nextScan)
            {
                _nextScan = Time.unscaledTime + 0.5f;
                LifeSwitch.Reduced = GameSettings.ReducedMotion;
                LifeRoster.Prune();
                if (_actors.Count > LifeRoster.Humans.Count + LifeRoster.Dogs.Count + 40) _actors.Clear();   // left over from places she has left
                if (_player == null) { _player = FindFirstObjectByType<PlayerController>(); _playerBody = null; _shown = 0f; }
            }
            // her animation eases in and out of the run; the walk itself is untouched
            if (_player == null || _player.animator == null) return;
            float real = _player.planarSpeed;
            if (!LifeSwitch.On || !LifeSwitch.StartStop) { _shown = real; return; }
            _shown = LifeMath.Ramp(_shown, real, 24f, 17f, Time.deltaTime);
            AnimSafe.Float(_player.animator, "Speed", _shown);
        }

        void LateUpdate()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (dt <= 0f) return;
            if (LifeRoster.HappyCount != _happySeen) { _happySeen = LifeRoster.HappyCount; _happyT = 0f; }
            if (_happyT >= 0f) { _happyT += dt; if (_happyT > 1.1f) _happyT = -1f; }
            Vector3 her = _player != null ? _player.transform.position : Vector3.zero;
            IdleClock(dt);
            for (int i = 0; i < LifeRoster.Humans.Count; i++) Human(Of(LifeRoster.Humans[i], false), her, dt);
            for (int i = 0; i < LifeRoster.Dogs.Count; i++) Hound(Of(LifeRoster.Dogs[i], true), her, dt);
        }

        Actor Of(Transform root, bool dog)
        {
            if (root == null) return null;
            Actor a;
            if (_actors.TryGetValue(root, out a)) return a;
            a = new Actor { Root = root, Dog = dog, Seed = Random.value };
            _actors[root] = a;
            return a;
        }

        static Transform Named(Transform[] all, string n) { for (int i = 0; i < all.Length; i++) if (all[i].name == n) return all[i]; return null; }

        bool Ready(Actor a)
        {
            if (a.Skin == null)
            {
                Transform body = a.Root.Find("Body12");
                if (body == null) return false;
                a.Skin = body.GetComponent<SkinnedMeshRenderer>();
                if (a.Skin == null) return false;
            }
            if (!a.Found)
            {
                a.Found = true;
                Transform[] all = a.Root.GetComponentsInChildren<Transform>(true);   // once
                a.Anim = a.Root.GetComponentInChildren<Animator>();
                a.IsPlayer = !a.Dog && a.Root.GetComponentInParent<PlayerController>() != null;
                a.HasIk = a.Root.GetComponentInChildren<LookAtPlayer>() != null && a.Root.GetComponentInChildren<LookAtPlayer>().enabled;
                if (a.Dog)
                {
                    a.Head.T = Named(all, "Bone.003"); a.Tail0.T = Named(all, "Bone.004"); a.Tail1.T = Named(all, "Bone.005");
                    var f = a.Root.GetComponentInParent<DogFollower>();
                    a.Rig.T = f != null && f.rig != null ? f.rig : Named(all, "Rig");
                }
                else
                {
                    a.Head.T = Named(all, "head"); a.Spine.T = Named(all, "spine"); a.Hips.T = Named(all, "hips");
                    a.ArmL.T = Named(all, "upperarm.l"); a.ArmR.T = Named(all, "upperarm.r");
                    a.SkirtF.T = Named(all, "Cloth12.F"); a.SkirtB.T = Named(all, "Cloth12.B");
                }
            }
            return a.Head.T != null && a.Skin.enabled && !a.Skin.forceRenderingOff && a.Root.gameObject.activeInHierarchy;
        }

        /// <summary>BUILD37: someone far off who is already at rest costs one distance test, nothing more (her speed is taken afresh when she comes near).</summary>
        bool TooFar(Actor a, Vector3 her)
        {
            if (a.IsPlayer || a.Posed || !a.Found || a.Root == null) return false;
            float near = NearEnough;
            if ((a.Root.position - her).sqrMagnitude <= near * near) return false;
            a.Seen = false; a.Speed = 0f;
            return true;
        }

        // ---------------------------------------------------------------- people

        void IdleClock(float dt)
        {
            bool quiet = _player != null && _player.planarSpeed < 0.1f && !WorldInput.Paused && LifeSwitch.Live(LifeSwitch.PlayerIdles);
            _idleW = Mathf.MoveTowards(_idleW, quiet ? 1f : 0f, dt * 5f);   // walking off or a card ends a move softly
            if (!quiet) _still = 0f; else _still += dt;
            if (_idleT >= 0f)
            {
                _idleT += dt;
                if (_idleT >= Length(_idle) || _idleW <= 0f) { _idleT = -1f; _idle = (_idle + 1) % 3; _still = 0f; _idleGap = Random.Range(5f, 9f); }
            }
            else if (quiet && _still >= _idleGap) _idleT = 0f;
        }

        static float Length(int move) { return move == 0 ? 3.2f : move == 1 ? 2.6f : 2.2f; }

        void Human(Actor a, Vector3 her, float dt)
        {
            if (a == null || TooFar(a, her) || !Ready(a)) return;
            Vector3 p = a.Root.position;
            float dist = a.IsPlayer ? 0f : Vector3.Distance(p, her);
            bool player = a.IsPlayer;
            bool on = LifeSwitch.Live(true) && (player || LifeSwitch.People) && dist < NearEnough && a.Skin.isVisible;
            float speed = a.Seen ? (p - a.Last).magnitude / dt : 0f;
            a.Last = p; a.Seen = true;
            a.Speed = Mathf.Lerp(a.Speed, speed, 1f - Mathf.Exp(-10f * dt));
            if (!on) { Rest(a); return; }
            if (!player && !a.Desynced) Desync(a);

            Transform rt = a.Root;
            Vector3 right = rt.right, fwd = rt.forward, up = Vector3.up;
            float t = Time.time + a.Seed * 17f;
            float spinePitch = 0f, spineRoll = 0f, headYaw = 0f, headPitch = 0f, headRoll = 0f, armOut = 0f, hop = 0f;
            float standing = 1f - Mathf.Clamp01(a.Speed / 0.4f);

            // the head turns to what is near
            bool looking = false; Vector2 aim = Vector2.zero;
            if (LifeSwitch.HeadLooks && !a.HasIk)
            {
                Vector3 eye = a.Head.T.position;
                if (player) { PickTarget(a); if (_target != null) looking = LifeMath.Look(fwd, eye, _target.position + _targetUp, 80f, 55f, 22f, out aim); }
                else if (_player != null && dist < 3.8f) looking = LifeMath.Look(fwd, eye, her + up * 1.35f, 105f, 60f, 16f, out aim);
            }
            a.Look = Mathf.MoveTowards(a.Look, looking ? 1f : 0f, dt * 2.5f);
            if (looking) a.Aim = Vector2.Lerp(a.Aim, aim, 1f - Mathf.Exp(-7f * dt));
            headYaw += a.Aim.x * a.Look; headPitch += a.Aim.y * a.Look;

            if (player)
            {
                if (LifeSwitch.StartStop) spinePitch += Mathf.Clamp((_player.planarSpeed - _shown) * 1.4f, -5f, 6f);   // into the start, back at the stop
                if (_idleT >= 0f)
                {
                    float u = _idleT / Length(_idle), e = LifeMath.Envelope(u) * standing * _idleW;
                    if (_idle == 0) { headYaw += Mathf.Sin(u * Mathf.PI * 2f) * 42f * e * (1f - a.Look * 0.7f); spineRoll += Mathf.Sin(u * Mathf.PI * 2f) * 1.5f * e; }
                    else if (_idle == 1) { spineRoll += Mathf.Sin(u * Mathf.PI * 2f) * 6f * e; headRoll -= Mathf.Sin(u * Mathf.PI * 2f) * 5f * e; }
                    else { armOut += 34f * e; spinePitch -= 7f * e; headPitch -= 9f * e; }
                }
                if (LifeSwitch.HappyMove && !LifeRoster.OwnClip && _happyT >= 0f && _happyT < 0.9f)
                {
                    float u = _happyT / 0.9f, e = LifeMath.Envelope(u);
                    hop = Mathf.Abs(Mathf.Sin(u * Mathf.PI * 2f)) * 0.09f;
                    armOut += 46f * e; headPitch -= 8f * e;
                }
            }
            else
            {
                // never two in step: each has its own slow sway and its own glances
                spineRoll += Mathf.Sin(t * (0.85f + a.Seed * 0.45f)) * 2.2f * standing;
                headYaw += Mathf.Sin(t * 0.37f) * Mathf.Sin(t * 0.13f + a.Seed * 6f) * 24f * (1f - a.Look) * standing;
            }

            if (a.Spine.T != null) a.Spine.Rotate(Quaternion.AngleAxis(spinePitch + headPitch * 0.12f, right) * Quaternion.AngleAxis(spineRoll, fwd) * Quaternion.AngleAxis(headYaw * 0.18f, up));
            a.Head.Rotate(Quaternion.AngleAxis(headYaw * 0.82f, up) * Quaternion.AngleAxis(headPitch * 0.88f, right) * Quaternion.AngleAxis(headRoll, fwd));
            if (armOut > 0.05f) { Arm(ref a.ArmL, rt, armOut); Arm(ref a.ArmR, rt, armOut); }
            else { a.ArmL.Restore(); a.ArmR.Restore(); }
            if (hop > 0.001f) { Vector3 d = up * hop; a.Hips.Shift(d); a.SkirtF.Shift(d); a.SkirtB.Shift(d); }
            else { a.Hips.Restore(); a.SkirtF.Restore(); a.SkirtB.Restore(); }
            a.Posed = true;
        }

        static void Arm(ref Slot arm, Transform root, float degrees)
        {
            if (arm.T == null) return;
            float side = Vector3.Dot(arm.T.position - root.position, root.right) > 0f ? 1f : -1f;
            arm.Rotate(Quaternion.AngleAxis(side * degrees, root.forward));
        }

        static void Desync(Actor a)
        {
            Animator an = a.Anim;
            if (an == null || !an.isActiveAndEnabled || an.runtimeAnimatorController == null || an.IsInTransition(0)) return;
            if (an.GetCurrentAnimatorStateInfo(0).shortNameHash != MoveState) return;
            an.Play(MoveState, 0, a.Seed);
            a.Desynced = true;
        }

        /// <summary>The nearest of: her dog or another, a person, a sticker, ahead of her or beside her. Picked four times a second.</summary>
        void PickTarget(Actor me)
        {
            if (Time.time < _nextTarget) return;
            _nextTarget = Time.time + 0.25f;
            _target = null;
            float best = float.MaxValue;
            Vector3 at = me.Root.position, fwd = me.Root.forward;
            for (int i = 0; i < LifeRoster.Dogs.Count; i++) Consider(LifeRoster.Dogs[i], Vector3.up * 0.55f, 3f, 0.8f, at, fwd, ref best);
            for (int i = 0; i < LifeRoster.Humans.Count; i++) if (LifeRoster.Humans[i] != me.Root) Consider(LifeRoster.Humans[i], Vector3.up * 1.3f, 3.5f, 1f, at, fwd, ref best);
            for (int i = 0; i < LifeRoster.Interests.Count; i++) Consider(LifeRoster.Interests[i], Vector3.zero, 3.2f, 0.9f, at, fwd, ref best);
        }

        void Consider(Transform t, Vector3 lift, float range, float weight, Vector3 at, Vector3 fwd, ref float best)
        {
            if (t == null || !t.gameObject.activeInHierarchy) return;
            Vector3 to = t.position - at; to.y = 0f;
            float d = to.magnitude;
            if (d > range || d < 0.3f || Vector3.Angle(fwd, to) > 80f) return;
            if (d * weight < best) { best = d * weight; _target = t; _targetUp = lift; }
        }

        // ---------------------------------------------------------------- her dog

        void Hound(Actor a, Vector3 her, float dt)
        {
            if (a == null || TooFar(a, her) || !Ready(a)) return;
            Vector3 p = a.Root.position;
            float speed = a.Seen ? (p - a.Last).magnitude / dt : 0f;
            a.Last = p; a.Seen = true;
            a.Speed = Mathf.Lerp(a.Speed, speed, 1f - Mathf.Exp(-8f * dt));
            float dist = Vector3.Distance(p, her);
            if (!LifeSwitch.Live(LifeSwitch.Dogs) || dist > NearEnough || !a.Skin.isVisible) { Rest(a); return; }
            var follow = a.Root.GetComponent<DogFollower>();
            float sit = follow != null ? follow.Sit : 0f;
            float standing = (1f - Mathf.Clamp01(a.Speed / 0.5f)) * (1f - Mathf.Clamp01(sit * 3f));
            float happy = _happyT >= 0f ? LifeMath.Envelope(_happyT / 1.1f) : 0f;
            a.Look = Mathf.MoveTowards(a.Look, dist < 3.5f ? 1f : 0f, dt * 1.5f);
            float t = Time.time + a.Seed * 11f;

            // standing by her: a wag (sitting, Bellatrix's own pose sweeps the tail along the ground)
            float wag = standing * Mathf.Max(a.Look, happy);
            if (wag > 0.01f)
            {
                float rate = 9f + 5f * happy, amp = (20f + 16f * happy) * wag;
                a.Tail0.Rotate(Quaternion.AngleAxis(Mathf.Sin(t * rate) * amp, Vector3.up));
                a.Tail1.Rotate(Quaternion.AngleAxis(Mathf.Sin(t * rate - 0.9f) * amp * 0.7f, Vector3.up));
            }
            else { a.Tail0.Restore(); a.Tail1.Restore(); }

            // a head tilt now and then
            float tilt = Mathf.Sin(t * 0.9f); tilt = Mathf.Clamp01((Mathf.Abs(tilt) - 0.86f) / 0.1f) * Mathf.Sign(tilt) * 13f * (1f - Mathf.Clamp01(a.Speed));
            if (Mathf.Abs(tilt) > 0.05f) a.Head.Rotate(Quaternion.AngleAxis(tilt, -a.Root.forward)); else a.Head.Restore();

            float hop = LifeSwitch.HappyMove && happy > 0f ? Mathf.Abs(Mathf.Sin(_happyT * 9f)) * 0.07f * happy * (1f - sit) : 0f;
            if (hop > 0.001f) a.Rig.Shift(Vector3.up * hop); else a.Rig.Restore();
            a.Posed = true;
        }

        static void Rest(Actor a)
        {
            if (!a.Posed) return;
            a.Posed = false; a.Look = 0f; a.Aim = Vector2.zero;
            a.Head.Restore(); a.Spine.Restore(); a.Hips.Restore(); a.ArmL.Restore(); a.ArmR.Restore(); a.SkirtF.Restore(); a.SkirtB.Restore();
            a.Tail0.Restore(); a.Tail1.Restore(); a.Rig.Restore();
        }
    }
}
