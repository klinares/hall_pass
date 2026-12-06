// Stage 13 GREMSET: the look of one gremlin (a Fuzzball, a Wirehead or a venue boss). Art only: no game code, no input, no sound. All motion is code on unscaled time.
// The prefab builder (Assets/Editor/Gremlin13Builder.cs) fills the parts; a prefab may leave any part empty. Public moves as Gremlin12Look plus Stun() and Hide(bool).
using System;
using UnityEngine;

namespace WorldTour.World
{
    public enum Grem13Kind { Fuzz, Wire, Boss }
    public enum Grem13Size { S, M, L }

    /// <summary>One looping motion of a part around its rest pose. Mode: 0 always, 1 awake (not stunned, not hidden), 2 only when stunned, 3 only when hidden.</summary>
    [Serializable]
    public class Grem13Wob
    {
        public Transform t;
        public Vector3 euler;     // degrees of swing around each axis
        public Vector3 pos;       // metres of sway
        public float scale;       // fraction of scale pulse
        public float freq = 2f, phase;
        public Vector3 spinAxis = Vector3.forward; public float spin, skip;   // spin: degrees a second around the euler axes (awake only); skip: degrees the spin jumps back about every 2.6 s (a scratched record)
        [NonSerialized] public float acc;
        public int mode;
        [NonSerialized] public Vector3 p0, s0; [NonSerialized] public Quaternion r0;
    }

    /// <summary>Where a part goes when the gremlin hides (blended by Hide).</summary>
    [Serializable]
    public class Grem13HidePose
    {
        public Transform t;
        public Vector3 dPos, dEuler; public Vector3 scaleMul = Vector3.one;
        [NonSerialized] public Vector3 p0, s0; [NonSerialized] public Quaternion r0;
    }

    public sealed class Gremlin13Look : MonoBehaviour
    {
        public const int ColorCount = 6;
        public static readonly Color[] FuzzPalette =
        {
            new Color(0.15f, 0.78f, 0.80f, 1f), new Color(0.95f, 0.38f, 0.70f, 1f), new Color(0.55f, 0.85f, 0.22f, 1f),
            new Color(1.00f, 0.45f, 0.20f, 1f), new Color(0.58f, 0.40f, 0.95f, 1f), new Color(1.00f, 0.92f, 0.30f, 1f),
        };
        public static readonly Color[] WirePalette =
        {
            new Color(0.25f, 0.62f, 1.00f, 1f), new Color(0.95f, 0.30f, 0.45f, 1f), new Color(0.35f, 0.88f, 0.55f, 1f),
            new Color(1.00f, 0.72f, 0.18f, 1f), new Color(0.78f, 0.45f, 1.00f, 1f), new Color(0.20f, 0.85f, 0.85f, 1f),
        };

        [Header("What it is")]
        public Grem13Kind kind;
        public Grem13Size size = Grem13Size.M;
        public string bossId = "";
        [Header("Parts (set by the prefab builder; any may be empty)")]
        public Transform rig, eyes, pupils, tongue, armL, armR, cables;
        public GameObject[] props = new GameObject[0];
        public GameObject faceIdle, faceStatic, faceSad, screenStatic, screenClear;
        public Renderer[] tinted = new Renderer[0];
        public int[] tintMode = new int[0];        // 0 the colour, 1 lighter, 2 darker, 3 bezel (a dark mix)
        public bool[] tintStatic = new bool[0];    // true: the Gremlin12Static shader (_Tint, _Flash); false: URP Lit (_BaseColor)
        public Renderer[] glow = new Renderer[0];
        public Color[] glowColor = new Color[0];
        public float glowRate = 3f;
        public Grem13Wob[] wobs = new Grem13Wob[0];
        public Grem13HidePose[] hidePoses = new Grem13HidePose[0];
        public ParticleSystem confetti, notes, sparks;
        [Header("Feel")]
        public float hideSink = 0.15f, hideSquash = 0.45f, stepScale = 1f, shrinkFloor = 0.3f, hopHeight = 0.26f, pupilRange = 0.02f, turnLimit = 35f;
        public int colorIndex;
        public Transform lookAt;
        public bool autoBounce;
        [Tooltip("0 or more: fixes the random phase (used by the editor shots); negative: from the instance id")]
        public float seedOverride = -1f;

        public bool Done { get; private set; }
        public bool Popped { get; private set; }
        public bool Fled { get; private set; }
        public bool Stunned { get { return _stun > 0f; } }
        public bool Hidden { get { return _hideTarget > 0.5f; } }
        public event Action Finished;
        public Grem13Kind Kind { get { return kind; } }
        public Grem13Size Size { get { return size; } }
        public float Scale { get { return _sizeTarget; } }
        public int ColorIndex { get { return colorIndex; } }

        public Color Color
        {
            get { return _color; }
            set { _color = value; _colorSet = true; ApplyTint(0f); }
        }
        public void SetColorIndex(int i)
        {
            colorIndex = ((i % ColorCount) + ColorCount) % ColorCount;
            var pal = kind == Grem13Kind.Wire ? WirePalette : FuzzPalette;
            if (kind != Grem13Kind.Boss) { _color = pal[colorIndex]; _colorSet = true; }
            if (props != null && props.Length > 1) for (int k = 0; k < props.Length; k++) if (props[k] != null) props[k].SetActive(k == (colorIndex % props.Length));
            ApplyTint(0f);
        }

        Color _color = Color.white; bool _colorSet, _init;
        MaterialPropertyBlock _mpb;
        Vector3 _rigP, _rigS, _homeP; Quaternion _rigR, _homeR, _tonR, _armLR, _armRR;
        Vector3 _tonS, _pupilP, _eyeS;
        float _sizeCur = 1f, _sizeTarget = 1f, _sizeVel;
        float _hopT = -1f, _hopDur = 0.55f, _hopH;
        float _flash, _wobble, _cheeky, _stun, _hide, _hideTarget, _popT = -1f, _fleeT = -1f, _blinkT, _nextBlink = 2f, _autoT, _seed, _dizzy;
        Vector3 _fleeDir;
        bool _sad;

        void Awake() { Init(); }
        void OnEnable() { Init(); }

        void Init()
        {
            if (_init) return; _init = true;
            _seed = seedOverride >= 0f ? seedOverride : Mathf.Abs(GetInstanceID() % 97) * 0.37f;
            if (rig == null && transform.childCount > 0) rig = transform.GetChild(0);
            if (rig != null) { _rigP = rig.localPosition; _rigS = rig.localScale; _rigR = rig.localRotation; }
            _homeP = transform.position; _homeR = transform.rotation;
            if (tongue != null) { _tonS = tongue.localScale; tongue.localScale = Vector3.zero; }
            if (armL != null) _armLR = armL.localRotation;
            if (armR != null) _armRR = armR.localRotation;
            if (pupils != null) _pupilP = pupils.localPosition;
            if (eyes != null) _eyeS = eyes.localScale;
            foreach (var w in wobs) if (w != null && w.t != null) { w.p0 = w.t.localPosition; w.s0 = w.t.localScale; w.r0 = w.t.localRotation; }
            foreach (var h in hidePoses) if (h != null && h.t != null) { h.p0 = h.t.localPosition; h.s0 = h.t.localScale; h.r0 = h.t.localRotation; }
            _mpb = new MaterialPropertyBlock();
            if (!_colorSet) SetColorIndex(colorIndex); else ApplyTint(0f);
            SetFace();
        }

        // ---------- the public moves ----------
        public void Idle() { ResetLook(); }

        public void ResetLook()
        {
            Init();
            Done = false; Popped = false; Fled = false; _popT = -1f; _fleeT = -1f; _stun = 0f; _sad = false; _cheeky = 0f;
            _sizeCur = _sizeTarget = 1f; _sizeVel = 0f; _hopT = -1f; _flash = 0f; _wobble = 0f; _hide = _hideTarget = 0f;
            gameObject.SetActive(true);
            transform.position = _homeP; transform.rotation = _homeR;
            if (rig != null) { rig.gameObject.SetActive(true); rig.localScale = _rigS; rig.localPosition = _rigP; rig.localRotation = _rigR; }
            SetFace(); ApplyTint(0f);
        }

        public void Bounce() { Init(); _hopT = 0f; _hopDur = 0.55f; _hopH = hopHeight; }

        public void Hit(float strength)
        {
            Init();
            strength = Mathf.Clamp01(strength);
            _flash = 1f; _wobble = Mathf.Max(_wobble, 0.6f + 0.4f * strength);
            _sizeTarget = Mathf.Max(shrinkFloor, _sizeTarget - (0.14f + 0.08f * strength) * stepScale);
            Burst(sparks, 6 + (int)(10 * strength)); Burst(notes, 1 + (int)(3 * strength));
            _hopT = 0f; _hopDur = 0.32f; _hopH = hopHeight * 0.4f;
        }

        public void Cheeky() { Init(); _cheeky = 1.4f; _hopT = 0f; _hopDur = 0.5f; _hopH = hopHeight * 0.7f; }

        /// <summary>The bark: wire faces show static, fuzz goes dizzy, a boss sees stars. Ends by itself (default 2 s) or with Idle/Unstun.</summary>
        public void Stun() { Stun(2f); }
        public void Stun(float seconds) { Init(); _stun = Mathf.Max(0.1f, seconds); _wobble = 1f; SetFace(); }
        public void Unstun() { _stun = 0f; SetFace(); }

        /// <summary>A boss's between-phase hiding (the Creep behind its curtain, the others duck or dim); the same for the small ones.</summary>
        public void Hide(bool on) { Init(); _hideTarget = on ? 1f : 0f; }

        public void Pop()
        {
            Init();
            if (Popped) return;
            Popped = true; _popT = 0f; _sad = true; _stun = 0f; SetFace();
        }

        public void Flee()
        {
            Init();
            if (Fled || Popped) return;
            Fled = true; _fleeT = 0f; _sad = true; _stun = 0f; SetFace();
            Vector3 away = lookAt != null ? transform.position - lookAt.position : -transform.forward; away.y = 0f;
            _fleeDir = away.sqrMagnitude > 1e-4f ? away.normalized : Vector3.back;
        }

        /// <summary>Shows one face of a Wirehead (0 idle, 1 static, 2 sad) without playing a move; for previews and tests.</summary>
        public void ShowFace(int f) { Init(); _stun = f == 1 ? 3600f : 0f; _sad = f == 2; SetFace(); }

        // ---------- the faces ----------
        void SetFace()
        {
            bool st = _stun > 0f, sad = _sad && !st;
            if (faceIdle != null) faceIdle.SetActive(!st && !sad);
            if (faceStatic != null) faceStatic.SetActive(st);
            if (faceSad != null) faceSad.SetActive(sad);
            if (screenStatic != null) screenStatic.SetActive(st);
            if (screenClear != null) screenClear.SetActive(!st);
        }

        // ---------- colour and flash ----------
        static readonly int Tint = Shader.PropertyToID("_Tint"), Flash = Shader.PropertyToID("_Flash"), Base = Shader.PropertyToID("_BaseColor"), Emis = Shader.PropertyToID("_EmissionColor");
        Color Moded(int mode, Color c)
        {
            switch (mode)
            {
                case 1: return Color.Lerp(c, Color.white, 0.55f);
                case 2: return c * 0.45f;
                case 3: return Color.Lerp(c, new Color(0.15f, 0.15f, 0.19f), 0.35f);
                default: return c;
            }
        }
        void ApplyTint(float flash)
        {
            if (tinted == null || !_colorSet) return;
            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            for (int i = 0; i < tinted.Length; i++)
            {
                var r = tinted[i]; if (r == null) continue;
                r.GetPropertyBlock(_mpb);
                bool st = i < tintStatic.Length && tintStatic[i];
                Color c = Moded(i < tintMode.Length ? tintMode[i] : 0, _color); c.a = 1f;
                if (st) { _mpb.SetColor(Tint, c); _mpb.SetFloat(Flash, flash); }
                else _mpb.SetColor(Base, Color.Lerp(c, Color.white, flash * 0.65f));
                r.SetPropertyBlock(_mpb);
            }
        }

        void Burst(ParticleSystem ps, int n) { if (ps != null && n > 0) ps.Emit(n); }

        // ---------- the loop ----------
        void Update() { Step(Time.unscaledDeltaTime, Time.unscaledTime); }

        /// <summary>One frame of the loop on a clock of the caller's (the editor renders step it by hand).</summary>
        public void Step(float dt, float clock)
        {
            if (!_init) Init();
            float t = clock + _seed;
            if (rig == null) return;
            if (autoBounce && !Popped && !Fled) { _autoT -= dt; if (_autoT <= 0f) { _autoT = 2.2f + 1.5f * Mathf.Abs(Mathf.Sin(t)); Bounce(); } }
            if (_stun > 0f) { _stun -= dt; if (_stun <= 0f) { _stun = 0f; SetFace(); } }
            _cheeky = Mathf.Max(0f, _cheeky - dt);
            _flash = Mathf.Max(0f, _flash - dt * 4f); _wobble = Mathf.Max(0f, _wobble - dt * 1.4f);
            _hide = Mathf.MoveTowards(_hide, _hideTarget, dt * 3f);
            if (_flash > 0f || _lastFlash > 0f) ApplyTint(_flash);
            _lastFlash = _flash;

            _sizeCur = Mathf.SmoothDamp(_sizeCur, _sizeTarget, ref _sizeVel, 0.12f, 20f, dt);
            float k = _sizeCur;
            float breathe = Mathf.Sin(t * 2.2f) * 0.018f;
            Vector3 sc = new Vector3(1f - breathe * 0.5f, 1f + breathe, 1f - breathe * 0.5f);
            Vector3 pos = Vector3.zero; float roll = 0f, pitch = 0f;

            if (_hopT >= 0f)
            {
                _hopT += dt; float p = Mathf.Clamp01(_hopT / _hopDur);
                pos.y += _hopH * 4f * p * (1f - p);
                float st = Mathf.Sin(p * Mathf.PI); sc.y *= 1f + 0.16f * st; sc.x *= 1f - 0.08f * st; sc.z *= 1f - 0.08f * st;
                if (p > 0.88f) { float q = (p - 0.88f) / 0.12f; sc.y *= 1f - 0.12f * Mathf.Sin(q * Mathf.PI); }
                if (p >= 1f) _hopT = -1f;
            }
            if (_wobble > 0f) { roll += Mathf.Sin(t * 26f) * 7f * _wobble; sc.x *= 1f + 0.05f * _wobble * Mathf.Sin(t * 30f); }
            if (_cheeky > 0f) { roll += Mathf.Sin(t * 13f) * 9f; pos.y += Mathf.Abs(Mathf.Sin(t * 9f)) * 0.04f; }
            if (_stun > 0f) { roll += Mathf.Sin(t * 5f) * 11f; pitch += Mathf.Sin(t * 3.3f + 1f) * 6f; }
            if (_sad && !Popped && !Fled) pitch += 8f;

            // ducking and hiding
            if (_hide > 0f) { pos.y -= hideSink * _hide; sc.y *= 1f - hideSquash * _hide; sc.x *= 1f + 0.12f * _hide; sc.z *= 1f + 0.12f * _hide; }

            // look at: the body turns a little, the pupils follow
            Vector3 flat = Vector3.zero; bool haveLook = false;
            Transform lt = lookAt != null ? lookAt : (Camera.main != null ? Camera.main.transform : null);
            if (lt != null && !Popped && !Fled)
            {
                flat = lt.position - transform.position; flat.y = 0f;
                haveLook = flat.sqrMagnitude > 1e-4f;
            }
            float yaw = 0f;
            if (haveLook)
            {
                Vector3 f = transform.forward; f.y = 0f;
                yaw = Mathf.Clamp(Vector3.SignedAngle(f, flat, Vector3.up), -turnLimit, turnLimit);
            }
            _yaw = Mathf.LerpAngle(_yaw, yaw, 1f - Mathf.Exp(-5f * dt));
            if (pupils != null)
            {
                Vector3 d = Vector3.zero;
                if (_stun > 0f) d = new Vector3(Mathf.Cos(t * 9f), Mathf.Sin(t * 9f), 0f) * 0.9f;
                else if (lt != null)
                {
                    Vector3 l = rig.InverseTransformPoint(lt.position) - pupils.parent.localPosition;
                    d = new Vector3(Mathf.Clamp(l.x * 0.5f, -1f, 1f), Mathf.Clamp(l.y * 0.5f, -1f, 1f), 0f);
                }
                pupils.localPosition = _pupilP + new Vector3(d.x, d.y, 0f) * pupilRange;
            }
            if (eyes != null)
            {
                _nextBlink -= dt;
                if (_nextBlink <= 0f) { _blinkT = 0.14f; _nextBlink = 2.2f + 2.4f * Mathf.Abs(Mathf.Sin(t * 1.7f)); }
                float ey = 1f; if (_blinkT > 0f) { _blinkT -= dt; ey = Mathf.Abs(_blinkT / 0.14f - 0.5f) * 2f; ey = Mathf.Max(0.1f, ey); }
                eyes.localScale = new Vector3(_eyeS.x, _eyeS.y * ey, _eyeS.z);
            }
            if (tongue != null) { float tt = _cheeky > 0f ? Mathf.Min(1f, _cheeky * 3f) : 0f; tongue.localScale = Vector3.Lerp(tongue.localScale, _tonS * tt, 1f - Mathf.Exp(-14f * dt)); }
            if (armL != null) armL.localRotation = _armLR * Quaternion.Euler(0f, 0f, Mathf.Sin(t * 2.1f) * 4f + (_cheeky > 0f ? -75f : 0f) + (_stun > 0f ? Mathf.Sin(t * 8f) * 12f : 0f));
            if (armR != null) armR.localRotation = _armRR * Quaternion.Euler(0f, 0f, Mathf.Sin(t * 2.4f + 1f) * 4f + (_cheeky > 0f ? 75f : 0f) + (_stun > 0f ? Mathf.Sin(t * 8f + 2f) * 12f : 0f));
            if (cables != null) cables.localRotation = Quaternion.Euler(Mathf.Sin(t * 2.6f) * 3.5f + (_stun > 0f ? Mathf.Sin(t * 12f) * 9f : 0f), 0f, Mathf.Sin(t * 1.9f + 1f) * 3.5f);

            // looping motions, then the hide poses
            bool awake = _stun <= 0f && _hide < 0.5f;
            foreach (var h in hidePoses) if (h != null && h.t != null) { h.t.localPosition = h.p0; h.t.localRotation = h.r0; h.t.localScale = h.s0; }
            foreach (var w in wobs)
            {
                if (w == null || w.t == null) continue;
                float on = w.mode == 0 ? 1f : w.mode == 1 ? (awake ? 1f : 0f) : w.mode == 2 ? (_stun > 0f ? 1f : 0f) : _hide;
                float s = Mathf.Sin(t * w.freq + w.phase) * on;
                Quaternion sp = Quaternion.identity;
                if (w.spin != 0f)
                {
                    w.acc += dt * (awake ? 1f : 0.12f);
                    float cyc = w.acc / 2.6f, fr = cyc - Mathf.Floor(cyc);
                    float a = w.spin * w.acc - w.skip * (Mathf.Floor(cyc) + (fr > 0.9f ? (fr - 0.9f) / 0.1f : 0f));
                    sp = Quaternion.AngleAxis(a, w.spinAxis);
                }
                w.t.localRotation = w.r0 * Quaternion.Euler(w.euler * s) * sp;
                w.t.localPosition = w.p0 + w.pos * s;
                w.t.localScale = w.s0 * (1f + w.scale * s);
            }
            foreach (var h in hidePoses)
            {
                if (h == null || h.t == null) continue;
                h.t.localPosition += h.dPos * _hide;
                h.t.localRotation = h.t.localRotation * Quaternion.Euler(h.dEuler * _hide);
                h.t.localScale = Vector3.Scale(h.t.localScale, Vector3.Lerp(Vector3.one, h.scaleMul, _hide));
            }
            if (glow != null && glow.Length > 0)
            {
                if (_mpb == null) _mpb = new MaterialPropertyBlock();
                float dim = 1f - 0.7f * _hide - (_stun > 0f ? 0.4f : 0f);
                for (int i = 0; i < glow.Length; i++)
                {
                    if (glow[i] == null) continue;
                    float pulse = 0.65f + 0.35f * Mathf.Sin(t * glowRate + i * 1.7f);
                    glow[i].GetPropertyBlock(_mpb);
                    _mpb.SetColor(Emis, (i < glowColor.Length ? glowColor[i] : Color.white) * (pulse * dim * (1f + _flash * 2f)));
                    glow[i].SetPropertyBlock(_mpb);
                }
            }

            // flee and pop
            if (_fleeT >= 0f)
            {
                _fleeT += dt; float p = Mathf.Clamp01(_fleeT / 1.5f);
                Quaternion want = Quaternion.LookRotation(_fleeDir, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, want, 1f - Mathf.Exp(-9f * dt));
                transform.position += _fleeDir * (2.4f * dt);
                float hop = Mathf.Abs(Mathf.Sin(_fleeT * 11f)); pos.y += hop * 0.18f;
                k *= 1f - 0.8f * p * p;
                if (p >= 1f) { Done = true; rig.gameObject.SetActive(false); _fleeT = -1f; Finished?.Invoke(); gameObject.SetActive(false); return; }
            }
            if (_popT >= 0f)
            {
                _popT += dt;
                if (_popT < 0.28f) { float s = 1f + 0.35f * (_popT / 0.28f); k *= s; }
                else if (rig.gameObject.activeSelf)
                {
                    rig.gameObject.SetActive(false);
                    if (confetti != null) confetti.Emit(44);
                    Burst(notes, 9); Burst(sparks, 18);
                }
                if (_popT >= 0.9f && !Done) { Done = true; Finished?.Invoke(); }
                if (_popT >= 2.2f) { _popT = -1f; gameObject.SetActive(false); return; }
            }

            if (rig.gameObject.activeSelf)
            {
                rig.localScale = Vector3.Scale(_rigS * k, sc);
                rig.localPosition = _rigP + pos;
                rig.localRotation = _rigR * Quaternion.Euler(pitch, _yaw, roll);
            }
        }
        float _yaw, _lastFlash;

        public override string ToString() { return kind + "/" + size + (bossId.Length > 0 ? "/" + bossId : ""); }
    }
}
