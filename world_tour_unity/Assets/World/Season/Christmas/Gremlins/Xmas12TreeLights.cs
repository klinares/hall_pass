using UnityEngine;

namespace WorldTour.World
{
    /// <summary>
    /// Stage 12X gremlins (GREMART): the tree's six sections light one by one as the ornaments come back. Lives on the XmasTree object of the Christmas overlay
    /// (Hub12_Xmas), so it exists only while the season is on. GREMCODE calls it from the save state when the hub loads:
    ///
    ///   Xmas12TreeLights.Current.SetSection(n, lit)   n = 1..6 (the section of XmasTree_Section_n), lit true/false;
    ///   Xmas12TreeLights.Current.SetAll(lit);
    ///   Xmas12TreeLights.Apply(mask)                  a bitmask, bit n-1 = section n; safe to call before the overlay has loaded (it is remembered and
    ///                                                 applied when the tree appears, and again on every later load).
    ///
    /// An unlit section has its bulbs off (no emission) and its baubles, beads and bows dimmed to a dull grey-brown; a lit one is exactly the 12X.1 look
    /// (the twinkle of <see cref="Xmas12Twinkle"/> drives it again). Section 6 holds the star: while it is unlit the star is a dull gold and its halo is off.
    /// A change after the tree has been up for a second fades over 0.8 s with a little flash; before that (the load) it is instant. Done with property
    /// blocks per renderer and material slot, so the shared materials, the fade twins and the twinkle are untouched. Without any call every section is lit.
    /// </summary>
    public sealed class Xmas12TreeLights : MonoBehaviour
    {
        public const int Sections = 6;
        static readonly int Emission = Shader.PropertyToID("_EmissionColor"), BaseColor = Shader.PropertyToID("_BaseColor"), Smooth = Shader.PropertyToID("_Smoothness");

        /// <summary>The tree's component in the loaded overlay, or null (season off, or not loaded yet).</summary>
        public static Xmas12TreeLights Current { get; private set; }
        static int s_Mask = 63;
        static bool s_HaveMask;

        [Tooltip("The sections' objects, XmasTree_Section_1..6 (found by name under this object when empty).")]
        public Transform[] sections = new Transform[Sections];
        [Tooltip("The glow round the star (lit with section 6).")]
        public GameObject halo;
        public float fadeSeconds = 0.8f;

        sealed class Slot { public Renderer r; public int idx; public bool emissive; public Color baseColor, emission; public float smooth; }
        readonly System.Collections.Generic.List<Slot>[] _slots = new System.Collections.Generic.List<Slot>[Sections];
        readonly float[] _level = new float[Sections], _target = new float[Sections];
        MaterialPropertyBlock _mpb;
        float _born;
        bool _ready;

        /// <summary>Bit n-1 set when section n is lit.</summary>
        public int LitMask
        {
            get { Ensure(); int m = 0; for (int i = 0; i < Sections; i++) if (_target[i] > 0.5f) m |= 1 << i; return m; }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Current = null; s_Mask = 63; s_HaveMask = false; }

        /// <summary>Sets every section from a bitmask (bit n-1 = section n), now or when the tree is loaded.</summary>
        public static void Apply(int mask)
        {
            s_Mask = mask & 63; s_HaveMask = true;
            if (Current != null) Current.ApplyMask(s_Mask);
        }

        void Awake()
        {
            Current = this;
            Ensure();
            if (s_HaveMask) ApplyMask(s_Mask);
        }

        void Ensure()
        {
            if (_ready) return;
            _mpb = new MaterialPropertyBlock();
            _born = Time.unscaledTime;
            Collect();
            for (int i = 0; i < Sections; i++) { _level[i] = 1f; _target[i] = 1f; }
            _ready = true;
        }

        void OnDestroy() { if (Current == this) Current = null; }

        void Collect()
        {
            if (sections == null || sections.Length != Sections) sections = new Transform[Sections];
            for (int i = 0; i < Sections; i++)
            {
                if (sections[i] == null) sections[i] = FindDeep(transform, "XmasTree_Section_" + (i + 1));
                var list = new System.Collections.Generic.List<Slot>();
                if (sections[i] != null)
                    foreach (var r in sections[i].GetComponentsInChildren<Renderer>(true))
                    {
                        var mats = r.sharedMaterials;
                        for (int k = 0; k < mats.Length; k++)
                        {
                            var m = mats[k]; if (m == null) continue;
                            var s = new Slot { r = r, idx = k };
                            s.baseColor = m.HasProperty(BaseColor) ? m.GetColor(BaseColor) : Color.white;
                            s.smooth = m.HasProperty(Smooth) ? m.GetFloat(Smooth) : 0.5f;
                            if (m.HasProperty(Emission) && m.IsKeywordEnabled("_EMISSION")) { s.emission = m.GetColor(Emission); s.emissive = s.emission.maxColorComponent > 0.05f; }
                            list.Add(s);
                        }
                    }
                _slots[i] = list;
            }
            if (halo == null) { var h = FindDeep(transform, "XmasTree_Halo"); if (h != null) halo = h.gameObject; }
        }

        static Transform FindDeep(Transform t, string name)
        {
            if (t.name == name) return t;
            for (int i = 0; i < t.childCount; i++) { var f = FindDeep(t.GetChild(i), name); if (f != null) return f; }
            return null;
        }

        /// <summary>Lights or darkens section n (1..6).</summary>
        public void SetSection(int n, bool lit)
        {
            if (n < 1 || n > Sections) return;
            Ensure();
            int i = n - 1;
            bool instant = Time.unscaledTime - _born < 1f || !Application.isPlaying || !isActiveAndEnabled;
            _target[i] = lit ? 1f : 0f;
            if (instant) _level[i] = _target[i];
            else if (lit && _level[i] < 0.5f) { }
            Paint(i);
            if (i == Sections - 1 && halo != null) halo.SetActive(_target[i] > 0.5f);
        }

        /// <summary>Lights or darkens all six sections.</summary>
        public void SetAll(bool lit) { for (int n = 1; n <= Sections; n++) SetSection(n, lit); }

        /// <summary>Test hook for the browser checks: <c>SendMessage("XmasTree", "TestMask", "0" .. "63")</c> sets the lit sections from a bitmask (and logs WT_GREM12_TREE mask=).</summary>
        public void TestMask(string bits)
        {
            int m;
            if (!int.TryParse(bits, out m)) return;
            Apply(m);
            Debug.Log("WT_GREM12_TREE mask=" + (m & 63));
        }

        void ApplyMask(int mask) { for (int n = 1; n <= Sections; n++) SetSection(n, (mask & (1 << (n - 1))) != 0); }

        void Update()
        {
            if (!_ready) return;
            float step = fadeSeconds > 0.01f ? Time.unscaledDeltaTime / fadeSeconds : 1f;
            for (int i = 0; i < Sections; i++)
            {
                if (Mathf.Approximately(_level[i], _target[i])) continue;
                _level[i] = Mathf.MoveTowards(_level[i], _target[i], step);
                Paint(i);
            }
        }

        // level 0 = dark, 1 = the normal look (property block cleared so the twinkle drives it)
        void Paint(int i)
        {
            var list = _slots[i]; if (list == null) return;
            float k = _level[i];
            float flash = 1f + 0.9f * Mathf.Sin(Mathf.Clamp01(k) * Mathf.PI) * (_target[i] > 0.5f ? 1f : 0f);   // a brief glow on the way up
            for (int s = 0; s < list.Count; s++)
            {
                var sl = list[s];
                if (sl.r == null) continue;
                if (k >= 0.999f) { sl.r.SetPropertyBlock(null, sl.idx); continue; }
                sl.r.GetPropertyBlock(_mpb, sl.idx);
                _mpb.Clear();
                float dim = Mathf.Lerp(0.3f, 1f, k);
                Color b = sl.baseColor * dim; b.a = sl.baseColor.a;
                if (sl.emissive)
                {
                    b = Color.Lerp(new Color(0.22f, 0.2f, 0.18f, sl.baseColor.a), sl.baseColor, k);
                    // the bulb's own emission fades in with the level, using the material's current (twinkling) value
                    var mat = sl.r.sharedMaterials[sl.idx];
                    Color e = mat != null && mat.HasProperty(Emission) ? mat.GetColor(Emission) : sl.emission;
                    _mpb.SetColor(Emission, e * (k * k * flash));
                }
                _mpb.SetColor(BaseColor, b);
                _mpb.SetFloat(Smooth, Mathf.Lerp(0.1f, sl.smooth, k));
                sl.r.SetPropertyBlock(_mpb, sl.idx);
            }
        }
    }
}
