using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace WorldTour.Game.Ui
{
    /// <summary>
    /// UI36 (PLAN 36): the streamlined look, one switch per part. Every part also needs <see cref="Ui12.On"/>, so with the new interface off (the Editor's default,
    /// and the older edit-mode tests) nothing here changes anything. One card style (straight, one hairline, one soft shadow, one radius), one button radius,
    /// one accent for the main button. Sizes are canvas units of the 1366x768 canvas.
    /// </summary>
    public static class Ui36
    {
        // the switches: false = as before UI36
        public static bool CardsOn = true, ButtonsOn = true, QuestionOn = true, WardrobeOn = true, CountersOn = true, HintOn = true;

        public static bool Cards { get { return CardsOn && Ui12.On; } }
        public static bool Buttons { get { return ButtonsOn && Ui12.On; } }
        public static bool Question { get { return QuestionOn && Ui12.On; } }
        public static bool Wardrobe { get { return WardrobeOn && Ui12.On; } }
        public static bool Counters { get { return CountersOn && Ui12.On; } }
        public static bool HintBar { get { return HintOn && Ui12.On; } }

        /// <summary>Lite: no soft shadow under cards (they cover a large area; the world sets this).</summary>
        public static bool NoShadow;

        // the 8-unit grid and the shared measures
        public const float CardRadius = 16f, ButtonRadius = 12f, Edge = 1.5f, ShadowAlpha = 0.18f, ShadowDrop = 3f, ShadowSpread = 6f;
        public const float PromptCompact = 36f, PromptMaxHeight = 250f, PromptWide = 22f, SongNoSize = 22f;
        public const float HintHeight = 40f, HintBottom = 24f, HintBottomTouch = 40f;
        /// <summary>A swatch is drawn about 40 units wide: the finger may hit this much round it (the gap between swatches is 6).</summary>
        public const float SwatchReach = 3f;

        public static readonly Color Hairline = new Color32(0xD6, 0xC3, 0xAA, 255);
        static Color Ink { get { return Theme.Color(ColorRole.Ink); } }
        static Color ShadowTint { get { Color c = Ink; c.a = ShadowAlpha; return c; } }

        /// <summary>A colour that stays: a ThemeColor on the object would repaint it on the next theme change.</summary>
        public static void Recolour(Graphic g, Color c)
        {
            if (g == null) return;
            foreach (ThemeColor t in g.GetComponents<ThemeColor>())
                if (Application.isPlaying) Object.Destroy(t); else Object.DestroyImmediate(t);
            g.color = c;
        }

        // ---------------------------------------------------------------- the soft shadow sprite (for buttons; cards use SoftShadow36)

        static Sprite s_Soft;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { s_Soft = null; NoShadow = false; }

        const int Tex = 64;
        const float SoftInset = 6f, SoftCorner = 18f, SoftBlur = 12f, SoftBorder = 30f;

        /// <summary>A white rounded rectangle whose edge fades over 12 texture pixels, 9-sliced.</summary>
        public static Sprite Soft
        {
            get
            {
                if (s_Soft != null) return s_Soft;
                var tex = new Texture2D(Tex, Tex, TextureFormat.RGBA32, false) { name = "wt_ui36_soft", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                var px = new Color32[Tex * Tex];
                float half = Tex / 2f;
                for (int y = 0; y < Tex; y++)
                    for (int x = 0; x < Tex; x++)
                    {
                        float qx = Mathf.Abs(x + .5f - half) - (half - SoftInset - SoftCorner), qy = Mathf.Abs(y + .5f - half) - (half - SoftInset - SoftCorner);
                        float d = Mathf.Sqrt(Mathf.Max(qx, 0f) * Mathf.Max(qx, 0f) + Mathf.Max(qy, 0f) * Mathf.Max(qy, 0f)) + Mathf.Min(Mathf.Max(qx, qy), 0f) - SoftCorner;
                        float a = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(.5f - d / SoftBlur));
                        px[y * Tex + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                    }
                tex.SetPixels32(px);
                tex.Apply(false, true);
                s_Soft = Sprite.Create(tex, new Rect(0, 0, Tex, Tex), new Vector2(.5f, .5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(SoftBorder, SoftBorder, SoftBorder, SoftBorder));
                s_Soft.name = "wt_ui36_soft";
                return s_Soft;
            }
        }

        // ---------------------------------------------------------------- cards

        /// <summary>The one soft shadow under a card's own image (a mesh effect: no extra object, no extra rebuild).</summary>
        public static void Lift(Graphic g)
        {
            if (!Cards || g == null || g.GetComponent<SoftShadow36>() != null) return;
            g.gameObject.AddComponent<SoftShadow36>();
        }

        /// <summary>The big panel the screens sit in: the cards' radius and shadow.</summary>
        public static void Panel(Image img)
        {
            if (!Cards || img == null) return;
            if (img.sprite != null) Ui12.Round(img, CardRadius);
            Lift(img);
        }

        /// <summary>The math screens' card (shadow, ink ring, face): one hairline and a soft shadow instead. The answer box keeps a darker edge (it is where she types).</summary>
        public static void MathCard(Image shadow, Image ring, RectTransform face, float drop, bool field)
        {
            if (!Cards) return;
            if (shadow != null)
            {
                Recolour(shadow, ShadowTint);
                shadow.rectTransform.anchoredPosition = new Vector2(0f, -Mathf.Min(drop, ShadowDrop));
            }
            Recolour(ring, field ? Theme.Color(ColorRole.Muted) : Hairline);
            if (face != null) { float e = field ? 2f : Edge; face.offsetMin = new Vector2(e, e); face.offsetMax = new Vector2(-e, -e); }
        }

        // ---------------------------------------------------------------- the sticker button

        static void Grow(RectTransform rt, float by) { if (rt != null) rt.sizeDelta = new Vector2(by, by); }

        static void Flat(Image img, float radius) { if (img != null) Ui12.Round(img, radius, false); }

        /// <summary>The button's parts, once: face = the button, a 1.5 ring round it (the one border), no white pad, a soft shadow, an ink focus ring outside all of it.
        /// The root (the hit area) is not touched.</summary>
        public static void Dress(RectTransform shadow, Image shadowImage, Image ring, Image pad, Image face, Image focusRing)
        {
            if (!Buttons) return;
            if (pad != null) pad.enabled = false;
            if (face != null) { Grow(face.rectTransform, 0f); Flat(face, ButtonRadius); }
            if (ring != null) { Grow(ring.rectTransform, 2f * Edge); Flat(ring, ButtonRadius + Edge); }
            if (focusRing != null) { Grow(focusRing.rectTransform, 2f * Edge + 8f); Flat(focusRing, ButtonRadius + Edge + 4f); }
            if (shadow != null)
            {
                Grow(shadow, 2f * (Edge + ShadowSpread));
                shadow.anchoredPosition = new Vector2(0f, -ShadowDrop);
                if (shadowImage != null) { shadowImage.sprite = Soft; shadowImage.type = Image.Type.Sliced; shadowImage.pixelsPerUnitMultiplier = 1.5f; }
            }
        }

        /// <summary>The round buttons (sound, sticker book): a hairline ring and a low soft shadow.</summary>
        public static void DressRound(RectTransform body, float tap)
        {
            if (!Buttons || body == null) return;
            var ring = body.Find("Ring"); var face = body.Find("Face"); var shadow = body.Find("Shadow");
            if (ring != null) Recolour(ring.GetComponent<Graphic>(), Hairline);
            if (face != null) ((RectTransform)face).sizeDelta = Vector2.one * (tap - 2f * Edge);
            if (shadow != null) { Recolour(shadow.GetComponent<Graphic>(), ShadowTint); ((RectTransform)shadow).anchoredPosition = new Vector2(0f, -ShadowDrop); }
        }

        // ---------------------------------------------------------------- the wardrobe

        /// <summary>A swatch's ring: ink when it is the one worn (with its dot, so not told by colour alone), else a hairline. A finger may hit a little round it.</summary>
        public static void Swatch(Image ring, bool on)
        {
            if (!Wardrobe || ring == null) return;
            ring.color = on ? Ink : Hairline;
            ring.raycastPadding = new Vector4(-SwatchReach, -SwatchReach, -SwatchReach, -SwatchReach);
        }

        // ---------------------------------------------------------------- the hint bar

        /// <summary>The hint bar steps back: lower, off her feet, and slimmer.</summary>
        public static void Hint(RectTransform bar, bool touch)
        {
            if (!HintBar || bar == null) return;
            bar.sizeDelta = new Vector2(bar.sizeDelta.x, HintHeight);
            bar.anchoredPosition = new Vector2(0f, touch ? HintBottomTouch : HintBottom);
        }
    }
}
