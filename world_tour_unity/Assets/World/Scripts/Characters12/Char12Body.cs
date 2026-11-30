using System;
using System.Diagnostics;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.Rendering;
using WorldTour.Core.Meta;

namespace WorldTour.World.Characters12
{
    /// <summary>Phase 12.0: a look that can be set in the Inspector (the prefabs' starting looks). Same ids, colors and patterns as <see cref="AvatarLook"/>.</summary>
    [Serializable]
    public sealed class Look12
    {
        public string top = "top:zipjacket"; public int topColor = AvatarCatalogue.Pink, topPattern;
        public string bottom = "bottom:jeans"; public int bottomColor = AvatarCatalogue.Navy, bottomPattern;
        public string shoes = "shoes:boots"; public int shoesColor = AvatarCatalogue.Brown;
        public string hair = "hair:bob"; public int hairColor = AvatarCatalogue.Chestnut;
        public string hat = "hat:none"; public int hatColor;
        public string face = "face:smile";
        public int skin;

        public AvatarLook ToAvatar()
        {
            AvatarLook l = AvatarLook.Default();
            l.Top = new AvatarPick(top, topColor, topPattern);
            l.Bottom = new AvatarPick(bottom, bottomColor, bottomPattern);
            l.Shoes = new AvatarPick(shoes, shoesColor);
            l.Hair = new AvatarPick(hair, hairColor);
            l.Hat = new AvatarPick(hat, hatColor);
            l.Face = new AvatarPick(face, 0);
            l.Skin = skin; l.HairColor = hairColor;
            return l;
        }
    }

    /// <summary>
    /// Phase 12.0: a character in the new look. Put on the root of a rigged character (the Star's Rogue rig, a crew rig, Riff's dog rig) with the rig's <see cref="Rest12"/>:
    /// it adds one SkinnedMeshRenderer "Body12" bound to the rig's bones and builds its mesh from the look. <see cref="Apply"/> queues a look; it is built once in the
    /// frame's late update however many came in (the 10B.1 rule: one apply per frame). Eyes blink by the "Blink" blend shape.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Char12Body : MonoBehaviour
    {
        public enum Kind { Human, Dog }

        public Kind kind = Kind.Human;
        public Rest12 rest;
        public Material material;
        public Look12 look = new Look12();
        public bool blink = true;
        [Tooltip("Model-space bounds of the body (the rig moves inside them).")]
        public Bounds bounds = new Bounds(new Vector3(0f, 1.05f, 0f), new Vector3(2.4f, 2.5f, 2.4f));

        /// <summary>Stops every blink (shots and tests).</summary>
        public static bool BlinksOff;

        SkinnedMeshRenderer _smr;
        Mesh _mesh;
        Build12 _b;
        Human12.Rig _hr;
        Dog12.Rig _dr;
        AvatarLook _pending, _applied;
        bool _dirty;
        float _nextBlink, _blinkT = -1f;
        bool _double;

        public int Vertices { get; private set; }
        public int Triangles { get; private set; }
        public float LastMs { get; private set; }
        public long LastGarbage { get; private set; }
        public int Applies { get; private set; }
        public SkinnedMeshRenderer Renderer { get { return _smr; } }
        public Mesh Mesh { get { return _mesh; } }
        public AvatarLook Applied { get { return _applied; } }

        void Awake()
        {
            if (kind == Kind.Human && _pending == null) _pending = look.ToAvatar();
            _dirty = true;
            if (rest != null) BuildNow();
            _nextBlink = Time.time + UnityEngine.Random.Range(1.5f, 4f);
        }

        /// <summary>Queues a look (humans). Built in this frame's late update.</summary>
        public void Apply(AvatarLook l)
        {
            if (l == null) return;
            _pending = l.Clone(); _dirty = true;
            if (!Application.isPlaying) BuildNow();
        }

        /// <summary>Rebuilds with what it has (after its rest pose or material was set from code).</summary>
        public void Rebuild() { _dirty = true; if (!Application.isPlaying) BuildNow(); }

        /// <summary>Builds the queued look now.</summary>
        public void BuildNow()
        {
            if (!_dirty) return;
            _dirty = false;
            if (rest == null) { UnityEngine.Debug.LogWarning("[char12] no rest pose on " + name); return; }
            Ensure();
            long m0 = Profiler.GetMonoUsedSizeLong();
            var sw = Stopwatch.StartNew();
            if (_b == null) _b = new Build12();
            if (kind == Kind.Dog)
            {
                if (_dr == null) _dr = new Dog12.Rig(rest);
                Dog12.Build(_b, _dr);
            }
            else
            {
                if (_hr == null) _hr = new Human12.Rig(rest);
                if (_pending == null) _pending = look.ToAvatar();
                Human12.Build(_b, _hr, _pending);
                _applied = _pending;
            }
            _b.ToMesh(_mesh, rest.bind);
            _smr.sharedMesh = _mesh;
            sw.Stop();
            LastMs = (float)sw.Elapsed.TotalMilliseconds;
            LastGarbage = Math.Max(0L, Profiler.GetMonoUsedSizeLong() - m0);
            Vertices = _mesh.vertexCount;
            Triangles = _b.T.Count / 3;
            Applies++;
        }

        void Ensure()
        {
            if (_smr != null) return;
            Transform t = transform.Find("Body12");
            GameObject g = t != null ? t.gameObject : new GameObject("Body12");
            g.transform.SetParent(transform, false);
            g.transform.localPosition = Vector3.zero; g.transform.localRotation = Quaternion.identity; g.transform.localScale = Vector3.one;
            _smr = g.GetComponent<SkinnedMeshRenderer>();
            if (_smr == null) _smr = g.AddComponent<SkinnedMeshRenderer>();
            _smr.bones = rest.Find(transform);
            _smr.rootBone = g.transform;
            _smr.sharedMaterial = material;
            _smr.shadowCastingMode = ShadowCastingMode.On;
            _smr.receiveShadows = true;
            _smr.updateWhenOffscreen = false;
            _smr.localBounds = bounds;
            _smr.skinnedMotionVectors = false;
            _mesh = new Mesh { name = kind == Kind.Dog ? "Riff12" : "Person12" };
            // the Animator decides culling from the renderers it found when it was enabled (the old ones, now hidden, or none): keep it animating
            Animator an = GetComponentInChildren<Animator>();
            if (an != null) an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            _mesh.MarkDynamic();
        }

        void LateUpdate()
        {
            if (_dirty) BuildNow();
            if (_smr == null || _mesh == null || _mesh.blendShapeCount == 0) return;
            if (!blink || BlinksOff) { if (_blinkT >= 0f) { _blinkT = -1f; _smr.SetBlendShapeWeight(0, 0f); } return; }
            float now = Time.time;
            if (_blinkT < 0f && now >= _nextBlink) _blinkT = 0f;
            if (_blinkT >= 0f)
            {
                _blinkT += Time.deltaTime;
                const float dur = 0.17f;
                float u = Mathf.Clamp01(_blinkT / dur);
                float w = u < 0.4f ? u / 0.4f : 1f - (u - 0.4f) / 0.6f;   // fast close, softer open
                _smr.SetBlendShapeWeight(0, 100f * Mathf.Clamp01(w));
                if (u >= 1f)
                {
                    _blinkT = -1f;
                    _smr.SetBlendShapeWeight(0, 0f);
                    if (!_double && UnityEngine.Random.value < 0.2f) { _double = true; _nextBlink = now + 0.12f; }
                    else { _double = false; _nextBlink = now + UnityEngine.Random.Range(2.5f, 6f); }
                }
            }
        }

        void OnDestroy()
        {
            if (_mesh != null) { if (Application.isPlaying) Destroy(_mesh); else DestroyImmediate(_mesh); }
        }
    }
}
