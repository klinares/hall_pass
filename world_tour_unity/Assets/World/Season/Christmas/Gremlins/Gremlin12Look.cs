using System;
using UnityEngine;

namespace WorldTour.World
{
    /// <summary>
    /// Stage 12X gremlins (GREMART): the look and every animation of one ornament thief (prefab Gremlin12.prefab). Visual only: GREMCODE decides where the
    /// gremlin stands, when it is hit and what it drops, and calls these methods. Nothing here reads the save, the questions or the world.
    ///
    /// The gremlin is about 0.75 m tall with its hat: a round fuzzy body that reads as TV static (shader WorldTour/Gremlin12Static, tinted by <see cref="Color"/>),
    /// tangled cable strands, big eyes, little feet, a small Santa hat. All animation is code (no clips): bounce, wobble and shrink, tongue out, pop with confetti
    /// and music notes, flee hop. Pivot is on the ground between the feet; the gremlin faces <see cref="lookAt"/> (default: the main camera) by turning about y.
    ///
    ///   Idle()          standing, breathing, blinking, eyes following. Also brings a popped or fled gremlin back (visible, same size).
    ///   Bounce()        one happy hop with squash and stretch (the battle: call it now and then, or set <see cref="autoBounce"/>).
    ///   Hit(strength)   a power chord lands: a flash, sparks and notes, a wobble, and the gremlin shrinks one step. strength 1 = a first-try answer,
    ///                   about 0.5 = a hinted answer (a smaller wobble and step); it is clamped to 0.25..1.5. Three Hit(1) calls leave it at 0.34 of its size.
    ///   Cheeky()        tongue out and a little dance (a miss).
    ///   Pop()           swells, bursts into confetti and notes and is hidden; <see cref="Done"/> is true when the show is over (the object is then inactive).
    ///   Flee()          turns and hops away from <see cref="lookAt"/>, shrinking, then is hidden; <see cref="Done"/> is true at the end.
    ///   ResetLook()     back to full size, idle, visible.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Gremlin12Look : MonoBehaviour
    {
        public const int ColorCount = 6;
        /// <summary>The six gremlin colours: teal, pink, lime, orange, violet, lemon (the Santa hats are all red).</summary>
        public static readonly Color[] Palette =
        {
            new Color(0.15f, 0.78f, 0.80f, 1f), new Color(0.95f, 0.38f, 0.70f, 1f), new Color(0.55f, 0.85f, 0.22f, 1f),
            new Color(1.00f, 0.45f, 0.20f, 1f), new Color(0.58f, 0.40f, 0.95f, 1f), new Color(1.00f, 0.92f, 0.30f, 1f),
        };

        [Header("Parts (set by the prefab builder)")]
        public Transform rig;
        public Transform eyes, pupilL, pupilR, tongue, hat, cables, armL, armR, feetL, feetR, shadow;
        public Renderer[] tinted = new Renderer[0];
        public ParticleSystem confetti, notes, sparks;

        [Header("Behaviour")]
        [Tooltip("What the eyes follow and the body faces; null = the main camera. GREMCODE may set it to the Star.")]
        public Transform lookAt;
        [Tooltip("Hop now and then on its own while idle.")]
        public bool autoBounce;
        [SerializeField] int colorIndex;

        /// <summary>True when Pop() or Flee() has finished and the object has been hidden.</summary>
        public bool Done { get; private set; }
        /// <summary>True from the moment Pop() starts.</summary>
        public bool Popped { get; private set; }
        /// <summary>True from the moment Flee() starts.</summary>
        public bool Fled { get; private set; }
        /// <summary>Raised once when Pop() or Flee() finishes.</summary>
        public event Action Finished;
        /// <summary>The size now as a share of the full size (1 = untouched).</summary>
        public float Size { get { return _sizeTarget; } }
        /// <summary>The colour index 0..5 last set by SetColorIndex (or the prefab's).</summary>
        public int ColorIndex { get { return colorIndex; } }

        static readonly int TintId = Shader.PropertyToID("_Tint"), FlashId = Shader.PropertyToID("_Flash"), SeedId = Shader.PropertyToID("_Seed");

        enum Mode { Idle, Cheeky, Pop, Flee }
        Mode _mode = Mode.Idle;
        float _modeT;
        Color _color = Palette[0];
        MaterialPropertyBlock _mpb;
        bool _init, _colorSet;
        // pose at rest, read in Awake
        Vector3 _pupilLRest, _pupilRRest, _tongueRest, _hatRest, _eyesRest, _armLRest, _armRRest;
        Quaternion _hatRot, _armLRot, _armRRot, _cablesRot;
        // state
        float _sizeCur = 1f, _sizeTarget = 1f, _sizeVel;
        float _hopT = -1f, _hopDur = 0.55f, _hopH = 0.26f;
        float _wob, _wobT, _flash, _tongueK, _blinkT = -1f, _nextBlink = 2f, _nextHop = 1f, _yaw, _squint;
        float _fleeYaw;
        Vector3 _fleeDir, _fleePos;
        Camera _cam;
        float _camCheck;
        System.Random _rnd;

        void Awake() { Init(); }

        void Init()
        {
            if (_init) return;
            _init = true;
            _mpb = new MaterialPropertyBlock();
            _rnd = new System.Random(GetInstanceID());
            if (pupilL != null) _pupilLRest = pupilL.localPosition;
            if (pupilR != null) _pupilRRest = pupilR.localPosition;
            if (tongue != null) _tongueRest = tongue.localScale;
            if (hat != null) { _hatRest = hat.localPosition; _hatRot = hat.localRotation; }
            if (eyes != null) _eyesRest = eyes.localScale;
            if (armL != null) { _armLRest = armL.localPosition; _armLRot = armL.localRotation; }
            if (armR != null) { _armRRest = armR.localPosition; _armRRot = armR.localRotation; }
            if (cables != null) _cablesRot = cables.localRotation;
            _nextBlink = 1.5f + (float)_rnd.NextDouble() * 2.5f;
            _nextHop = 0.6f + (float)_rnd.NextDouble();
            if (tongue != null) tongue.localScale = new Vector3(_tongueRest.x, 0.001f, _tongueRest.z);
            ApplyColor(_colorSet ? _color : Palette[Mathf.Clamp(colorIndex, 0, ColorCount - 1)]);
            if (rig != null) rig.localScale = Vector3.one;
        }

        /// <summary>The body colour (the static tint). Any colour works; the six of <see cref="Palette"/> are the gremlins'.</summary>
        public Color Color
        {
            get { return _color; }
            set { _colorSet = true; ApplyColor(value); }
        }

        /// <summary>Sets one of the six colours, 0..5 (clamped).</summary>
        public void SetColorIndex(int i)
        {
            _colorSet = true;
            colorIndex = Mathf.Clamp(i, 0, ColorCount - 1);
            ApplyColor(Palette[colorIndex]);
        }

        void ApplyColor(Color c)
        {
            _color = c;
            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            float seed = (colorIndex * 3.7f + 1.3f);
            for (int i = 0; i < tinted.Length; i++)
            {
                var r = tinted[i];
                if (r == null) continue;
                r.GetPropertyBlock(_mpb);
                _mpb.SetColor(TintId, c);
                _mpb.SetFloat(SeedId, seed + i * 0.37f);
                _mpb.SetFloat(FlashId, _flash);
                r.SetPropertyBlock(_mpb);
            }
            if (confetti != null)
            {
                var main = confetti.main;
                var g = new Gradient();
                g.SetKeys(new[] { new GradientColorKey(c, 0f), new GradientColorKey(new Color(1f, 0.82f, 0.25f), 0.2f), new GradientColorKey(new Color(0.95f, 0.25f, 0.3f), 0.4f), new GradientColorKey(Color.white, 0.6f), new GradientColorKey(new Color(0.3f, 0.75f, 0.95f), 0.8f), new GradientColorKey(new Color(0.4f, 0.85f, 0.4f), 1f) },
                    new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
                main.startColor = new ParticleSystem.MinMaxGradient(g) { mode = ParticleSystemGradientMode.RandomColor };
            }
        }

        void SetFlash(float f)
        {
            _flash = f;
            for (int i = 0; i < tinted.Length; i++)
            {
                var r = tinted[i];
                if (r == null) continue;
                r.GetPropertyBlock(_mpb);
                _mpb.SetFloat(FlashId, f);
                r.SetPropertyBlock(_mpb);
            }
        }

        // ---------- the public moves ----------

        /// <summary>Standing and breathing; also brings the gremlin back after a Pop or a Flee.</summary>
        public void Idle()
        {
            Init();
            if (Popped || Fled || Done) Revive();
            _mode = Mode.Idle; _modeT = 0f;
        }

        /// <summary>Back to full size, visible, idle.</summary>
        public void ResetLook()
        {
            Init();
            Revive();
            _sizeTarget = 1f; _sizeCur = 1f; _sizeVel = 0f; _wob = 0f; _hopT = -1f; _tongueK = 0f;
            SetFlash(0f);
            _mode = Mode.Idle; _modeT = 0f;
        }

        void Revive()
        {
            Popped = false; Fled = false; Done = false;
            if (!gameObject.activeSelf) gameObject.SetActive(true);
            if (rig != null) { rig.gameObject.SetActive(true); rig.localPosition = Vector3.zero; rig.localScale = Vector3.one * _sizeCur; }
            if (shadow != null) shadow.gameObject.SetActive(true);
        }

        /// <summary>One happy hop with squash and stretch.</summary>
        public void Bounce()
        {
            Init();
            if (Popped || Fled) return;
            _hopT = 0f; _hopDur = 0.55f; _hopH = 0.26f;
        }

        /// <summary>A power chord lands: flash, sparks and notes, a wobble, and one step smaller. strength 1 = first try, about 0.5 = hinted.</summary>
        public void Hit(float strength)
        {
            Init();
            if (Popped || Fled) return;
            strength = Mathf.Clamp(strength, 0.25f, 1.5f);
            _wob = 0.55f + 0.5f * strength; _wobT = 0f;
            _sizeTarget = Mathf.Max(0.3f, _sizeTarget - (0.14f + 0.08f * strength));
            _squint = 0.45f;
            SetFlash(1f);
            if (_hopT < 0f) { _hopT = 0f; _hopDur = 0.38f; _hopH = 0.12f * strength; }
            if (sparks != null) sparks.Emit(Mathf.RoundToInt(8 + 8 * strength));
            if (notes != null) notes.Emit(strength > 0.75f ? 3 : 1);
            if (_mode == Mode.Cheeky) { _mode = Mode.Idle; _modeT = 0f; }
        }

        /// <summary>Tongue out and a little dance (a miss costs nothing).</summary>
        public void Cheeky()
        {
            Init();
            if (Popped || Fled) return;
            _mode = Mode.Cheeky; _modeT = 0f;
        }

        /// <summary>Swells, bursts into confetti and music notes, and is hidden.</summary>
        public void Pop()
        {
            Init();
            if (Popped || Fled) return;
            Popped = true; Done = false;
            _mode = Mode.Pop; _modeT = 0f; _hopT = -1f;
        }

        /// <summary>Turns and hops away from <see cref="lookAt"/> (or the camera), shrinking, then is hidden.</summary>
        public void Flee()
        {
            Init();
            if (Popped || Fled) return;
            Fled = true; Done = false;
            _mode = Mode.Flee; _modeT = 0f; _hopT = -1f;
            Vector3 from = FocusPoint();
            Vector3 d = transform.position - from; d.y = 0f;
            if (d.sqrMagnitude < 0.0001f) d = -transform.forward;
            d.Normalize();
            _fleeDir = transform.InverseTransformDirection(d);
            _fleePos = Vector3.zero;
            _fleeYaw = Mathf.Atan2(_fleeDir.x, _fleeDir.z) * Mathf.Rad2Deg;
        }

        // ---------- the clock ----------

        Vector3 FocusPoint()
        {
            if (lookAt != null) return lookAt.position;
            if (_cam == null || Time.unscaledTime > _camCheck) { _cam = Camera.main; _camCheck = Time.unscaledTime + 1f; }
            return _cam != null ? _cam.transform.position : transform.position + transform.forward * 5f;
        }

        void Finish()
        {
            Done = true;
            if (rig != null) rig.gameObject.SetActive(false);
            if (shadow != null) shadow.gameObject.SetActive(false);
            var f = Finished;
            if (f != null) f();
        }

        void Update()
        {
            if (!_init) Init();
            if (rig == null) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            _modeT += dt;
            float time = Time.unscaledTime;

            // popped: swell, burst, hide; the object stays active until the particles are over
            if (_mode == Mode.Pop)
            {
                const float swell = 0.16f, over = 2.2f;
                if (_modeT < swell)
                {
                    float u = _modeT / swell;
                    rig.localScale = Vector3.one * (_sizeCur * (1f + 0.45f * u * u));
                    SetFlash(u);
                }
                else if (rig.gameObject.activeSelf && !Done)
                {
                    rig.gameObject.SetActive(false);
                    if (shadow != null) shadow.gameObject.SetActive(false);
                    SetFlash(0f);
                    if (confetti != null) confetti.Emit(44);
                    if (notes != null) notes.Emit(9);
                    if (sparks != null) sparks.Emit(18);
                }
                if (_modeT >= over && !Done) { Done = true; var f = Finished; if (f != null) f(); gameObject.SetActive(false); }
                return;
            }

            // facing
            Vector3 focus = FocusPoint();
            Vector3 toF = focus - transform.position; toF.y = 0f;
            float targetYaw = _yaw;
            if (toF.sqrMagnitude > 0.01f) targetYaw = Mathf.Atan2(transform.InverseTransformDirection(toF).x, transform.InverseTransformDirection(toF).z) * Mathf.Rad2Deg;
            float wantYaw = _mode == Mode.Flee ? Mathf.Min(1f, _modeT * 7f) * Mathf.DeltaAngle(targetYaw, _fleeYaw) + targetYaw : targetYaw;
            _yaw = Mathf.MoveTowardsAngle(_yaw, wantYaw, 540f * dt);

            // size spring and the flash
            _sizeCur = Mathf.SmoothDamp(_sizeCur, _sizeTarget, ref _sizeVel, 0.16f, 10f, dt);
            if (_flash > 0f) SetFlash(Mathf.Max(0f, _flash - dt * 4.5f));

            // hops
            float hopY = 0f, sy = 1f, hopDirY = 0f;
            if (_hopT >= 0f)
            {
                _hopT += dt;
                float u = Mathf.Clamp01(_hopT / _hopDur);
                if (u < 0.12f) sy = 1f - 0.2f * (u / 0.12f);
                else if (u < 0.9f)
                {
                    float a = (u - 0.12f) / 0.78f;
                    hopY = 4f * _hopH * a * (1f - a);
                    sy = 1f + 0.12f * Mathf.Cos(Mathf.PI * a);
                    hopDirY = 1f - 2f * a;
                }
                else sy = 1f - 0.18f * Mathf.Sin((u - 0.9f) / 0.1f * Mathf.PI);
                if (_hopT >= _hopDur) _hopT = -1f;
            }
            else if (autoBounce && _mode == Mode.Idle)
            {
                _nextHop -= dt;
                if (_nextHop <= 0f) { Bounce(); _nextHop = 0.9f + (float)_rnd.NextDouble() * 0.9f; }
            }

            // wobble
            float roll = 0f, wobScale = 0f;
            if (_wob > 0.001f)
            {
                _wobT += dt;
                float amp = _wob * Mathf.Exp(-5.2f * _wobT);
                roll = amp * 16f * Mathf.Sin(_wobT * 24f);
                wobScale = amp * 0.08f * Mathf.Sin(_wobT * 30f + 1f);
                if (amp < 0.01f) _wob = 0f;
            }
            _squint = Mathf.MoveTowards(_squint, 0f, dt * 1.6f);

            // idle breathing
            float breath = 0.025f * Mathf.Sin(time * 3.1f + GetInstanceID() * 0.1f);
            float dance = 0f, danceX = 0f, tongueTarget = 0f, armUp = 0f;
            if (_mode == Mode.Cheeky)
            {
                float u = _modeT / 1.4f;
                dance = Mathf.Sin(_modeT * 13f) * 24f * (1f - u * 0.4f);
                danceX = Mathf.Sin(_modeT * 6.5f) * 0.05f;
                tongueTarget = u < 0.9f ? 1f : 0f;
                armUp = 1f;
                breath += 0.03f * Mathf.Sin(_modeT * 26f);
                if (_hopT < 0f && _modeT > 0.2f && (_modeT % 0.7f) < dt) { _hopT = 0f; _hopDur = 0.4f; _hopH = 0.08f; }
                if (_modeT >= 1.4f) { _mode = Mode.Idle; _modeT = 0f; }
            }

            // flee: hop along the away direction, smaller and smaller
            Vector3 fleeOff = Vector3.zero; float fleeScale = 1f;
            if (_mode == Mode.Flee)
            {
                const float total = 1.5f;
                float u = Mathf.Clamp01(_modeT / total);
                float travel = 2.6f * u;
                fleeOff = _fleeDir * travel;
                float cyc = (u * 5f) % 1f;
                hopY = 0.2f * 4f * cyc * (1f - cyc);
                sy = 1f + 0.12f * (cyc < 0.5f ? 1f : -0.6f) * Mathf.Sin(cyc * Mathf.PI);
                hopDirY = 1f - 2f * cyc;
                fleeScale = Mathf.Lerp(1f, 0.15f, Mathf.Clamp01((u - 0.45f) / 0.55f));
                armUp = 1f;
                if (_modeT >= total) { Finish(); return; }
            }

            // apply to the rig
            float size = _sizeCur * (1f + wobScale) * fleeScale;
            float sxz = 1f / Mathf.Sqrt(Mathf.Max(0.5f, sy + breath));
            rig.localPosition = new Vector3(danceX, 0f, 0f) + fleeOff + Vector3.up * hopY;
            rig.localRotation = Quaternion.Euler(0f, _yaw + dance, roll);
            rig.localScale = new Vector3(size * sxz, size * (sy + breath), size * sxz);
            if (shadow != null)
            {
                shadow.position = new Vector3(rig.position.x, transform.position.y + 0.02f, rig.position.z);
                float sh = size * (1.05f - 0.35f * Mathf.Clamp01(hopY / 0.3f));
                shadow.localScale = new Vector3(sh * 0.9f, 1f, sh * 0.9f);
            }

            // eyes follow, blink, squint on a hit
            if (pupilL != null && pupilR != null)
            {
                Vector3 local = rig.InverseTransformPoint(focus);
                Vector2 dir = new Vector2(local.x, local.y - 0.45f);
                dir = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector2.zero;
                Vector3 off = new Vector3(dir.x * 0.02f, dir.y * 0.014f, 0f) + (_mode == Mode.Cheeky ? new Vector3(0f, 0.012f, 0f) : Vector3.zero);
                pupilL.localPosition = _pupilLRest + off; pupilR.localPosition = _pupilRRest + off;
            }
            if (eyes != null)
            {
                _nextBlink -= dt;
                if (_nextBlink <= 0f) { _blinkT = 0f; _nextBlink = 2f + (float)_rnd.NextDouble() * 3f; }
                float ey = 1f;
                if (_blinkT >= 0f) { _blinkT += dt; ey = 1f - 0.9f * Mathf.Sin(Mathf.Clamp01(_blinkT / 0.14f) * Mathf.PI); if (_blinkT > 0.14f) _blinkT = -1f; }
                ey = Mathf.Min(ey, 1f - _squint);
                eyes.localScale = new Vector3(_eyesRest.x, _eyesRest.y * Mathf.Max(0.08f, ey), _eyesRest.z);
            }

            // tongue
            if (tongue != null)
            {
                _tongueK = Mathf.MoveTowards(_tongueK, tongueTarget, dt * 7f);
                float wig = _tongueK > 0.5f ? 1f + 0.12f * Mathf.Sin(_modeT * 22f) : 1f;
                tongue.localScale = new Vector3(_tongueRest.x, Mathf.Max(0.001f, _tongueRest.y * _tongueK * wig), _tongueRest.z);
                tongue.localRotation = Quaternion.Euler(0f, 0f, _tongueK > 0.5f ? 6f * Mathf.Sin(_modeT * 11f) : 0f);
            }

            // hat, cables and arms lag behind the body
            float lag = Mathf.Clamp(hopDirY * -8f, -10f, 10f);
            if (hat != null) hat.localRotation = _hatRot * Quaternion.Euler(lag, 0f, -roll * 0.6f + 2.5f * Mathf.Sin(time * 2.3f + 1f));
            if (cables != null) cables.localRotation = _cablesRot * Quaternion.Euler(4f * Mathf.Sin(time * 2.7f) + lag * 0.6f, 0f, 5f * Mathf.Sin(time * 2.1f + 0.5f) - roll * 0.4f);
            if (armL != null) armL.localRotation = _armLRot * Quaternion.Euler(0f, 0f, -armUp * (28f + 18f * Mathf.Sin(time * 14f)) + 3f * Mathf.Sin(time * 2f));
            if (armR != null) armR.localRotation = _armRRot * Quaternion.Euler(0f, 0f, armUp * (28f + 18f * Mathf.Sin(time * 14f + 1.7f)) - 3f * Mathf.Sin(time * 2f + 1f));
        }

        void OnDestroy() { Finished = null; }
    }
}
