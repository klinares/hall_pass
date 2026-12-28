using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using WorldTour.Game.Prefs;

namespace WorldTour.Game.Ui
{
    /// <summary>
    /// UI36: a HUD counter at rest is small (an icon and a number); it opens to the full words for a few seconds when they change, or when it is pointed at or
    /// tapped. The words are the caller's own, unchanged. The host rect keeps its place and size (the callers place it); the drawn chip hangs at its right end,
    /// so nothing else has to move. The chip alone takes the pointer.
    /// </summary>
    public sealed class CounterFold36 : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler, IPointerExitHandler
    {
        public const float Height = 46f, Pad = 12f, IconSize = 20f, IconGap = 6f, MinWidth = 56f, Seconds = 4f, Fade = 0.15f;
        /// <summary>BUILD36: no reach beyond the pill (a gremlin or a sticker behind it keeps its clicks); the pill itself is 46 units, over 44 points on an 11 inch iPad.</summary>
        public const float Reach = 0f;

        RectTransform _chip;
        TMP_Text _words;
        Image _icon;
        string _full = "", _rest = "";
        float _until, _shownAt;
        bool _hover, _open, _laid, _faded;

        public bool Open { get { return _open; } }
        public float Width { get { return _chip != null ? _chip.sizeDelta.x : 0f; } }
        public string Shown { get { return _words != null ? _words.text : ""; } }

        public static CounterFold36 For(RectTransform host, TMP_Text words, Sprite icon)
        {
            var have = host.GetComponentInChildren<CounterFold36>(true);
            if (have != null) return have;
            var own = host.GetComponent<Image>();
            if (own != null) own.enabled = false;
            var go = new GameObject("Chip36", typeof(RectTransform));
            go.layer = host.gameObject.layer;
            var rt = (RectTransform)go.transform;
            rt.SetParent(host, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1f, .5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(MinWidth, Height);
            Ui12.Card(rt, Ui36.Hairline, Height * .5f, Ui36.Edge);
            var hit = rt.GetComponent<Image>();
            hit.raycastTarget = true;
            hit.raycastPadding = new Vector4(-Reach, -Reach, -Reach, -Reach);
            var fold = go.AddComponent<CounterFold36>();
            fold._chip = rt;
            if (icon != null)
            {
                var ig = new GameObject("Icon", typeof(RectTransform));
                ig.layer = go.layer;
                var irt = (RectTransform)ig.transform;
                irt.SetParent(rt, false);
                irt.anchorMin = irt.anchorMax = irt.pivot = new Vector2(0f, .5f);
                irt.anchoredPosition = new Vector2(Pad, 0f);
                irt.sizeDelta = new Vector2(IconSize, IconSize);
                fold._icon = ig.AddComponent<Image>();
                fold._icon.sprite = icon; fold._icon.preserveAspect = true; fold._icon.raycastTarget = false;
            }
            fold._words = words;
            var wr = words.rectTransform;
            wr.SetParent(rt, false);
            wr.anchorMin = Vector2.zero; wr.anchorMax = Vector2.one;
            wr.offsetMin = new Vector2(Pad + (icon != null ? IconSize + IconGap : 0f), 0f); wr.offsetMax = new Vector2(-Pad, 0f);
            words.alignment = TextAlignmentOptions.Midline;
            words.raycastTarget = false;
            return fold;
        }

        /// <summary>Pure: the first number in a counter's words ("static cleared here: 2   (3 hiding today)" gives "2"), for its short form.</summary>
        public static string FirstNumber(string words)
        {
            int a = 0, n = words != null ? words.Length : 0;
            while (a < n && !char.IsDigit(words[a])) a++;
            int b = a;
            while (b < n && (char.IsDigit(words[b]) || words[b] == ',')) b++;
            return words == null ? "" : words.Substring(a, b - a);
        }

        /// <summary>The full words and the short form. A change of the full words opens the chip.</summary>
        public void Set(string full, string rest) { Set(full, rest, Time.unscaledTime); }

        public void Set(string full, string rest, float now)
        {
            full = full ?? ""; rest = rest ?? "";
            if (_laid && string.Equals(full, _full, StringComparison.Ordinal) && string.Equals(rest, _rest, StringComparison.Ordinal)) return;
            _full = full; _rest = rest;
            _until = now + Seconds;
            Lay(true, now);
        }

        /// <summary>Closes again once its time is up and nothing points at it.</summary>
        public void Step(float now)
        {
            if (_open && !_hover && now >= _until) Lay(false, now);
            // BUILD37: only while fading. ReducedMotion asks the browser each time, so a chip at rest must not read it every frame.
            if (_words == null || _faded) return;
            float a = Mathf.Clamp01(0.3f + (now - _shownAt) / Fade);
            _faded = a >= 1f;
            if (!GameSettings.ReducedMotion) _words.canvasRenderer.SetAlpha(a);
        }

        void Lay(bool open, float now)
        {
            if (open != _open || !_laid) { _shownAt = now; _faded = false; }
            _open = open; _laid = true;
            if (_words == null) return;
            _words.text = open ? _full : _rest;
            float w = Mathf.Ceil(_words.GetPreferredValues(_words.text, 2000f, 0f).x) + 2f * Pad + (_icon != null ? IconSize + IconGap : 0f) + 2f;
            _chip.sizeDelta = new Vector2(Mathf.Max(MinWidth, w), Height);
        }

        void Update() { Step(Time.unscaledTime); }

        public void OnPointerEnter(PointerEventData e) { _hover = true; Lay(true, Time.unscaledTime); }
        public void OnPointerExit(PointerEventData e) { _hover = false; }
        public void OnPointerClick(PointerEventData e) { _until = Time.unscaledTime + Seconds; _hover = false; Lay(true, Time.unscaledTime); }

        static Sprite s_Bolt;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { s_Bolt = null; }

        /// <summary>A little lightning bolt for the static counter, drawn here (a filled polygon, 4 samples a pixel).</summary>
        public static Sprite Bolt
        {
            get
            {
                if (s_Bolt != null) return s_Bolt;
                const int N = 48;
                Vector2[] p = { new Vector2(28, 47), new Vector2(9, 21), new Vector2(21, 21), new Vector2(17, 1), new Vector2(39, 29), new Vector2(26, 29), new Vector2(35, 47) };
                var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { name = "wt_ui36_bolt", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                var px = new Color32[N * N];
                for (int y = 0; y < N; y++)
                    for (int x = 0; x < N; x++)
                    {
                        int hits = 0;
                        for (int s = 0; s < 4; s++)
                        {
                            float sx = x + 0.25f + 0.5f * (s & 1), sy = y + 0.25f + 0.5f * (s >> 1);
                            bool inside = false;
                            for (int i = 0, j = p.Length - 1; i < p.Length; j = i++)
                                if ((p[i].y > sy) != (p[j].y > sy) && sx < (p[j].x - p[i].x) * (sy - p[i].y) / (p[j].y - p[i].y) + p[i].x) inside = !inside;
                            if (inside) hits++;
                        }
                        px[y * N + x] = new Color32(0x3F, 0x6F, 0xB5, (byte)(hits * 255 / 4));
                    }
                tex.SetPixels32(px);
                tex.Apply(false, true);
                s_Bolt = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(.5f, .5f), 100f);
                s_Bolt.name = "wt_ui36_bolt";
                return s_Bolt;
            }
        }
    }
}
