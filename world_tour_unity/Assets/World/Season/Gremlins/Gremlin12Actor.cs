using System.Globalization;
using UnityEngine;
using WorldTour.World.Graphics;

namespace WorldTour.World.Gremlins
{
    /// <summary>
    /// Stage 12X gremlins (GREMCODE): one hiding gremlin. It owns the model (the art worker's Gremlin12.prefab, reached through Resources/Gremlin12, a prefab variant of it made by Gremlin12Setup;
    /// else a primitive stand-in) and drives it through the fixed interface of <see cref="Gremlin12Look"/>: Idle(), Bounce(), Hit(strength), Cheeky(), Pop(), Flee() and the Color property.
    /// It never edits the visuals. With the stand-in (no Gremlin12Look) a small motion of its own plays on the model root, so the hunt and the battle still read.
    /// </summary>
    public sealed class Gremlin12Actor : MonoBehaviour
    {
        public const string ResourcePath = "Gremlin12";

        /// <summary>1..6: which ornament it holds.</summary>
        public int Id;
        /// <summary>Right answers still needed (3 at the start, kept while she walks away).</summary>
        public int HitsLeft = Gremlin12Rules.Hits;
        public bool Gone { get; private set; }
        /// <summary>True when the art worker's Gremlin12Look is on the model and drives it.</summary>
        public bool LookDrives { get { return _look != null; } }
        /// <summary>The model came from the art worker's prefab (not the stand-in).</summary>
        public bool FromPrefab { get; private set; }

        Gremlin12Look _look;
        Transform _model;
        Vector3 _baseScale = Vector3.one;
        /// <summary>Scale on top of the art prefab's own (lead, 12X): about 1.1 m with the hat.</summary>
        public const float ModelScale = 1.5f;
        float _t, _bounce, _wobble, _cheeky, _flee, _pop;
        float _shrink = 1f, _shrinkTo = 1f;
        Vector3 _fleeDir;
        PlayerController _player;

        static GameObject s_Prefab;
        static bool s_PrefabTried;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { s_Prefab = null; s_PrefabTried = false; }

        /// <summary>Makes gremlin <paramref name="id"/> at <paramref name="at"/> under <paramref name="parent"/>.</summary>
        public static Gremlin12Actor Spawn(int id, Vector3 at, Transform parent)
        {
            if (!s_PrefabTried) { s_PrefabTried = true; s_Prefab = Resources.Load<GameObject>(ResourcePath); }
            var go = new GameObject("Gremlin12_" + id);
            go.transform.SetParent(parent, false);
            go.transform.position = at;
            var a = go.AddComponent<Gremlin12Actor>();
            a.Id = id;
            GameObject model;
            if (s_Prefab != null) { model = Instantiate(s_Prefab, go.transform); model.name = "Model"; model.transform.localPosition = Vector3.zero; model.transform.localRotation = Quaternion.identity; a.FromPrefab = true; }
            else { model = Gremlin12Model.Build(id); model.transform.SetParent(go.transform, false); }
            a._model = model.transform;
            a._model.localScale *= ModelScale;   // (lead, 12X) the art size read too small at the play camera (about 60 px)
            a._baseScale = a._model.localScale;
            a._look = model.GetComponentInChildren<Gremlin12Look>(true);
            if (a._look != null)
            {
                a._look.Color = Gremlin12Rules.PaletteColor(id, Gremlin12Look.Palette);
                a._look.Idle();
            }
            a._t = id * 0.7f;
            return a;
        }

        /// <summary>The Star is what the gremlin faces and its eyes follow (set once she is known).</summary>
        public void LookAt(Transform t) { if (_look != null) _look.lookAt = t; }

        public Vector3 Position { get { return transform.position; } }

        public override string ToString()
        {
            Vector3 p = transform.position;
            return "g" + Id + "=" + p.x.ToString("0.0", CultureInfo.InvariantCulture) + ":" + p.z.ToString("0.0", CultureInfo.InvariantCulture) + ":" + HitsLeft;
        }

        // ---------- the fixed interface ----------

        public void Idle() { if (!Gone && _look != null) _look.Idle(); }

        public void Bounce() { if (Gone) return; if (_look != null) _look.Bounce(); else _bounce = 0.7f; }

        /// <summary>A right answer lands: wobble and shrink a step. strength 1 is a first-try hit, 0.5 a hinted or late one.</summary>
        public void Hit(float strength)
        {
            if (Gone) return;
            if (_look != null) { _look.Hit(strength); return; }
            _wobble = 0.6f + strength * 0.6f;
            _shrinkTo = Mathf.Max(0.4f, _shrinkTo - 0.13f * (0.5f + strength));
        }

        public void Cheeky() { if (Gone) return; if (_look != null) _look.Cheeky(); else _cheeky = 0.9f; }

        /// <summary>The finish: confetti and notes, then it is hidden and removed.</summary>
        public void Pop()
        {
            if (Gone) return;
            Gone = true;
            if (_look != null) _look.Pop();
            else { _pop = 0.35f; Confetti.Burst(transform.position + Vector3.up * 0.5f, 90); }
            Destroy(gameObject, 3f);
        }

        /// <summary>It scurries off (a hop away, then hidden).</summary>
        public void Flee()
        {
            if (Gone) return;
            Gone = true;
            if (_look != null) _look.Flee();
            else
            {
                Vector3 away = Vector3.back;
                if (_player != null) { away = transform.position - _player.transform.position; away.y = 0f; away = away.sqrMagnitude > 0.01f ? away.normalized : Vector3.back; }
                _fleeDir = away; _flee = 0.9f;
            }
            Destroy(gameObject, 3f);
        }

        // ---------- built-in motion (only for the stand-in) ----------

        void Update()
        {
            _t += Time.deltaTime;
            if (_player == null) { _player = FindFirstObjectByType<PlayerController>(); if (_player != null && _look != null) _look.lookAt = _player.transform; }
            if (_look != null || _model == null) return;
            if (_player != null && !Gone)
            {
                Vector3 to = _player.transform.position - transform.position; to.y = 0f;
                if (to.sqrMagnitude > 0.04f && to.sqrMagnitude < 100f)
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to.normalized, Vector3.up), 1f - Mathf.Exp(-5f * Time.deltaTime));
            }
            float y = 0.03f * Mathf.Sin(_t * 3f), roll = 0f, yaw = 0f;
            Vector3 push = Vector3.zero;
            if (_bounce > 0f) { _bounce -= Time.deltaTime; y += Mathf.Abs(Mathf.Sin((0.7f - _bounce) * 9f)) * 0.3f * Mathf.Clamp01(_bounce * 3f); }
            if (_wobble > 0f) { _wobble -= Time.deltaTime * 1.6f; roll += Mathf.Sin(_t * 32f) * 14f * Mathf.Clamp01(_wobble); }
            if (_cheeky > 0f) { _cheeky -= Time.deltaTime; yaw += Mathf.Sin(_t * 14f) * 30f; y += Mathf.Abs(Mathf.Sin(_t * 14f)) * 0.08f; }
            if (_flee > 0f) { _flee -= Time.deltaTime; push = _fleeDir * (0.9f - _flee) * 3f; y += Mathf.Abs(Mathf.Sin((0.9f - _flee) * 14f)) * 0.25f; _shrinkTo = Mathf.Max(0.05f, _flee); }
            float popK = 1f;
            if (Gone && _flee <= 0f && _fleeDir == Vector3.zero) { _pop -= Time.deltaTime; popK = Mathf.Clamp01(_pop / 0.35f); }
            _shrink = Mathf.MoveTowards(_shrink, _shrinkTo, Time.deltaTime * 1.5f);
            _model.localPosition = new Vector3(0f, y, 0f) + transform.InverseTransformVector(push);
            _model.localRotation = Quaternion.Euler(0f, yaw, roll);
            _model.localScale = _baseScale * _shrink * popK;
        }
    }
}
