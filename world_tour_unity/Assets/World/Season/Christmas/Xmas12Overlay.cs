using System;
using System.Collections.Generic;
using UnityEngine;
using WorldTour.World.Art12;
using WorldTour.World.Graphics;

namespace WorldTour.World
{
    /// <summary>
    /// Stage 12X.1 (XMASART): the Christmas town. Root component of the additive scene Hub12_Xmas (root object Xmas12Root); the scene loads only when the season is
    /// on, so with it off nothing here exists. On Start it
    ///  - hides the Hub12 objects listed by exact name (<see cref="hideInSeason"/>: the summer flower beds and the like);
    ///  - swaps materials on Hub12 renderers for snowy ones (<see cref="swaps"/>: grass, beds, roofs, the pond, hedges ... by material, wherever it is used;
    ///    lightmap indices and UVs stay, so Hub12 is never rebaked). Town12Lighting puts a time of day's own material on every renderer when the time or the
    ///    quality tier changes, so a late update puts the snowy twin of that variant back the same frame;
    ///  - gives the follow camera the fade twins of its own materials (everything near the walk line is named Fade12_*), and takes them out again on unload;
    ///  - keeps the lights twinkling (<see cref="Xmas12Twinkle"/>) and the night amount (<see cref="Night"/>) from the town's time of day.
    /// Logs WT_XMAS12.
    /// </summary>
    public sealed class Xmas12Overlay : MonoBehaviour
    {
        [Serializable]
        public sealed class Swap
        {
            public Material from, snowPretty, snowFast;
        }

        [Tooltip("Hub12 objects hidden while the overlay is loaded, by exact name.")]
        public string[] hideInSeason = new string[0];
        [Tooltip("Materials Hub12 renderers use, and the snowy ones that replace them (pretty and fast tier).")]
        public Swap[] swaps = new Swap[0];
        [Tooltip("The fade twins of the overlay's own materials, added to the follow camera's bank while this scene is loaded.")]
        public FadeBank fadeBank;
        [Tooltip("The coat colours (hex) townspeople get, in turn; empty = leave the people as they are.")]
        public string[] coatColors = new string[0];
        public Xmas12Twinkle twinkle;

        /// <summary>0 by day .. 1 at night: what the town's time of day says (the lights glow more the later it is).</summary>
        public static float Night { get; private set; }
        /// <summary>True while an overlay is loaded.</summary>
        public static bool Loaded { get { return s_Active != null; } }
        static Xmas12Overlay s_Active;

        readonly Dictionary<Material, Material> _lookup = new Dictionary<Material, Material>();
        readonly List<Renderer> _renderers = new List<Renderer>();
        readonly List<Material> _tmp = new List<Material>();
        Renderer _sentinel;
        int _sentinelSlot;
        Town12Lighting _lighting;
        FadeBank _joined;
        bool _fastNow;
        int _hidden, _swapped;
        float _nextNight;

        void Awake() { s_Active = this; }

        void Start()
        {
            _lighting = FindFirstObjectByType<Town12Lighting>();
            _fastNow = GfxQuality.Fast;
            // 1) hide
            if (hideInSeason != null && hideInSeason.Length > 0)
            {
                var names = new HashSet<string>(hideInSeason);
                foreach (Renderer r in FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                {
                    if (r.gameObject.scene == gameObject.scene) continue;
                    if (names.Contains(r.gameObject.name)) { r.gameObject.SetActive(false); _hidden++; }
                }
            }
            // 2) swaps: every variant the town's time sets can put on a renderer maps to the snowy twin of the right tier
            var fromSet = new Dictionary<Material, Swap>();
            foreach (Swap s in swaps) if (s != null && s.from != null && s.snowPretty != null) fromSet[s.from] = s;
            foreach (var kv in fromSet) _lookup[kv.Key] = kv.Value.snowPretty;
            if (_lighting != null && _lighting.materials != null)
                foreach (var ms in _lighting.materials)
                {
                    if (ms == null || ms.dayPretty == null || !fromSet.TryGetValue(ms.dayPretty, out Swap s)) continue;
                    Material fast = s.snowFast != null ? s.snowFast : s.snowPretty;
                    if (ms.nightPretty != null) _lookup[ms.nightPretty] = s.snowPretty;
                    if (ms.dayFast != null) _lookup[ms.dayFast] = fast;
                    if (ms.nightFast != null) _lookup[ms.nightFast] = fast;
                }
            foreach (Renderer r in FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (r.gameObject.scene == gameObject.scene || r is ParticleSystemRenderer) continue;
                r.GetSharedMaterials(_tmp);
                for (int i = 0; i < _tmp.Count; i++)
                    if (_tmp[i] != null && _lookup.ContainsKey(_tmp[i]))
                    {
                        _renderers.Add(r);
                        if (_sentinel == null) { _sentinel = r; _sentinelSlot = i; }
                        break;
                    }
            }
            // 3) the follow camera's fade bank takes the twins of this overlay's materials
            var follow = Camera.main != null ? Camera.main.GetComponent<FollowCamera>() : FindFirstObjectByType<FollowCamera>();
            if (follow != null && follow.fadeBank != null && fadeBank != null) { follow.fadeBank.AddFrom(fadeBank); _joined = follow.fadeBank; }
            SnowSoftEdge.Apply(transform, fadeBank);   // SNOW28: the kerb snow thins out instead of ending in a hard line
            ApplySwaps();
            var tb = transform.Find("XmasTree/XmasTree_Block"); if (tb != null) Debug.Log("WT_XMAS_TREE x=" + tb.position.x.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " z=" + tb.position.z.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture));
            Debug.Log("WT_XMAS12 overlay hidden=" + _hidden + " swapRenderers=" + _renderers.Count + " swapMaterials=" + fromSet.Count + " bankTwins=" + (fadeBank != null ? fadeBank.twins.Length : 0)
                + " joined=" + (_joined != null ? 1 : 0) + " lighting=" + (_lighting != null ? 1 : 0));
            UpdateNight();
        }

        void OnDestroy()
        {
            if (_joined != null && fadeBank != null) _joined.RemoveFrom(fadeBank);
            if (s_Active == this) { s_Active = null; Night = 0f; }
        }

        void ApplySwaps()
        {
            Camera cam = Camera.main;
            if (cam != null) cam.SendMessage("ResetFades", SendMessageOptions.DontRequireReceiver);   // the camera lets go of its fades first (as Hub12Clock does)
            int n = 0;
            for (int k = 0; k < _renderers.Count; k++)
            {
                Renderer r = _renderers[k];
                if (r == null) continue;
                r.GetSharedMaterials(_tmp);
                bool changed = false;
                for (int i = 0; i < _tmp.Count; i++)
                    if (_tmp[i] != null && _lookup.TryGetValue(_tmp[i], out Material to)) { _tmp[i] = to; changed = true; n++; }
                if (changed) r.SetSharedMaterials(_tmp);
            }
            _swapped = n;
        }

        bool _flakesCapped;

        void LateUpdate()
        {
            if (!_flakesCapped)   // 12X.1 polish: a flake close to the lens grew into a white blob under bloom; no flake is drawn bigger than about 2.5% of the screen
            {
                var snow = FindFirstObjectByType<SeasonSnow>();
                if (snow != null) { var pr = snow.GetComponent<ParticleSystemRenderer>(); if (pr != null) { pr.maxParticleSize = 0.025f; _flakesCapped = true; } }
            }
            if (_sentinel != null)
            {
                _sentinel.GetSharedMaterials(_tmp);
                if (_sentinelSlot < _tmp.Count && _tmp[_sentinelSlot] != null && _lookup.ContainsKey(_tmp[_sentinelSlot])) ApplySwaps();   // Town12Lighting put its own back
            }
            if (Time.unscaledTime >= _nextNight) UpdateNight();
        }

        void UpdateNight()
        {
            _nextNight = Time.unscaledTime + 0.25f;
            string t = _lighting != null ? _lighting.TimeName : "day";
            float target = t == "night" ? 1f : t == "sunset" ? 0.55f : 0.1f;
            Night = Mathf.MoveTowards(Night, target, 0.5f);   // the town's sets change at once; the glow follows within a few updates
        }
    }

}
