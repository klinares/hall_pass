using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace WorldTour.Game.Ui
{
    /// <summary>
    /// Phase 12 (UI12): the part of the new style that needs no change in the screens. While <see cref="Ui12.On"/>, every few frames and for a few frames after a
    /// screen opens it walks the root canvases once and (1) gives the plain rectangles the screens draw as borders, faces and chips their rounded shape (only boxes
    /// of 14 canvas units or more on both sides, never the full-screen dim or fade, bars, sliders or filled images), softening hard shadows, and (2) moves any label still
    /// in one of the three old fonts (typewriter, brush script) to the new ones. Each Image is restyled once. Costs nothing when the style is off (never created).
    /// </summary>
    public sealed class Ui12Skin : MonoBehaviour
    {
        static Ui12Skin s_Instance;
        readonly HashSet<int> _images = new HashSet<int>();
        readonly List<Image> _imgList = new List<Image>(512);
        readonly List<TMP_Text> _txtList = new List<TMP_Text>(256);
        readonly Dictionary<TMP_FontAsset, TMP_FontAsset> _fonts = new Dictionary<TMP_FontAsset, TMP_FontAsset>();
        float _next;

        /// <summary>Images and labels changed by the last sweep (tests).</summary>
        public int LastRounded { get; private set; }
        public int LastFonts { get; private set; }

        public static Ui12Skin Instance { get { return s_Instance; } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() { if (Ui12.On) EnsureRunning(); }

        public static void EnsureRunning()
        {
            if (s_Instance != null || !Application.isPlaying) return;
            var go = new GameObject("Ui12Skin");
            Object.DontDestroyOnLoad(go);
            s_Instance = go.AddComponent<Ui12Skin>();
        }

        void Awake() { BuildFontMap(); }

        void BuildFontMap()
        {
            _fonts.Clear();
            ThemeAsset a = Theme.Asset;
            Ui12Set s = Ui12.Set;
            if (a == null || s == null) return;
            if (a.display != null) _fonts[a.display] = s.bold;
            if (a.body != null) _fonts[a.body] = s.body;
            if (a.bodyBold != null) _fonts[a.bodyBold] = s.bold;
        }

        void LateUpdate()
        {
            if (!Ui12.On || Time.unscaledTime < _next) return;
            _next = Time.unscaledTime + 0.25f;
            Sweep();
        }

        public void Sweep()
        {
            LastRounded = 0; LastFonts = 0;
            if (_fonts.Count == 0) BuildFontMap();
            foreach (Canvas c in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                if (!c.isRootCanvas || c.renderMode == RenderMode.WorldSpace) continue;
                var crt = (RectTransform)c.transform;
                c.GetComponentsInChildren(true, _imgList);
                foreach (Image img in _imgList)
                {
                    if (img == null || !_images.Add(img.GetInstanceID())) continue;
                    if (Restyle(img, crt)) LastRounded++;
                }
                _imgList.Clear();
                c.GetComponentsInChildren(true, _txtList);
                foreach (TMP_Text t in _txtList)
                {
                    if (t == null) continue;
                    TMP_FontAsset to;
                    if (t.font != null && _fonts.TryGetValue(t.font, out to) && to != null && to != t.font)
                    {
                        t.font = to;
                        if ((t.fontStyle & FontStyles.LowerCase) != 0) t.fontStyle &= ~FontStyles.LowerCase;
                        LastFonts++;
                    }
                }
                _txtList.Clear();
            }
        }

        /// <summary>True when the image got the rounded shape.</summary>
        static bool Restyle(Image img, RectTransform canvas)
        {
            if (img.sprite != null || img.type != Image.Type.Simple || img.GetComponent<Mask>() != null) return false;
            Rect r = img.rectTransform.rect;
            float w = r.width, h = r.height, min = Mathf.Min(w, h);
            if (min < 14f) return false;                                   // lines, bars, tick marks, slider tracks
            Rect cr = canvas.rect;
            if (w >= cr.width * 0.9f && h >= cr.height * 0.9f) return false;   // the dim and the fade
            string n = img.gameObject.name;
            bool shadow = n.IndexOf("Shadow", System.StringComparison.OrdinalIgnoreCase) >= 0;
            bool inner = n == "Face" || n == "Cover" || n == "Pad" || shadow;
            Ui12.Round(img, Mathf.Clamp(min * 0.5f, 5f, 13f), !inner);
            if (shadow) { Color c = img.color; c.a *= 0.28f; img.color = c; }
            return true;
        }
    }
}
