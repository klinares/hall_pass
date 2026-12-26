using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace WorldTour.Game.Ui
{
    /// <summary>
    /// Phase 12 (UI12, advisor point 3): the new interface style, one switch for every screen. Off (the default and the live game): nothing here is used and the UI
    /// is exactly as it was. On: <see cref="Theme"/> hands out the rounded fonts and the cream palette, panels are rounded with a thin edge (see <see cref="Skin"/>
    /// for the ones that come from art or plain rects), labels the world builds are in sentence case, and the counters are pills with drawn icons.
    /// Switched on by the preloaded <see cref="Ui12Set"/> of a build made with BuildWeb.Ui12Default / -ui12 on (never in the Editor).
    /// </summary>
    public static class Ui12
    {
        public static bool On { get; private set; }
        public static Ui12Set Set { get; private set; }

        // no static reset: a preloaded asset may be enabled before the SubsystemRegistration callbacks run, and in the Editor Use is never called by the asset
        public static void Use(Ui12Set set)
        {
            Set = set;
            On = set != null;
            if (On) Ui12Skin.EnsureRunning();
        }

        /// <summary>The soft cream palette (tour-pink maps to this while the style is on; peach + navy, the unlockable theme, keeps its own colours).</summary>
        public static readonly Palette Cream = new Palette("tour-pink",
            paper: "#fff4df", paperDeep: "#f7dfb8", ink: "#3b2f4a", card: "#fffaf0", onInk: "#fffaf0",
            accent: "#f4a68e", accent2: "#3f6fb5", muted: "#6e5f5a");

        // the thin coloured edges: one per kind of panel, so the screen reads as one family
        public static readonly Color EdgeCoral = new Color32(0xE8, 0x80, 0x6C, 255), EdgeTeal = new Color32(0x3F, 0xA3, 0x9B, 255), EdgeGold = new Color32(0xE6, 0xA9, 0x3A, 255),
            EdgePink = new Color32(0xE4, 0x6F, 0x98, 255), EdgeBlue = new Color32(0x4F, 0x7F, 0xC4, 255);
        public static readonly Color Face = new Color32(0xFF, 0xFA, 0xF0, 255), Text = new Color32(0x3B, 0x2F, 0x4A, 255);

        // ---------------------------------------------------------------- sentence case

        /// <summary>
        /// "walk with the arrow keys" becomes "Walk with the arrow keys": the first letter of the text and of each sentence in capitals, the word "i" and the name
        /// Bellatrix too. Rich-text tags are left alone. Plain strings in, plain strings out (the source strings keep their lowercase).
        /// </summary>
        public static string Sentence(string s) { return Sentence(s, false); }

        /// <summary>
        /// Sentence case for a question prompt, hint or explanation (HUB12D): as <see cref="Sentence(string)"/>, but a lone letter that starts a sentence is a variable
        /// ("x + 3 = 8") and stays as it is unless it is the word "a" ("a bag holds ..."), HTML entities (&amp;lt;) and "e.g." do not start a sentence, and
        /// nothing is ever lowercased (proper nouns, units and answers keep their case).
        /// </summary>
        public static string Question(string s) { return Sentence(s, true); }

        static string Sentence(string s, bool question)
        {
            if (string.IsNullOrEmpty(s)) return s ?? "";
            var sb = new StringBuilder(s.Length);
            bool cap = true, inTag = false;
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (inTag) { sb.Append(c); if (c == '>') inTag = false; continue; }
                if (c == '<') { inTag = true; sb.Append(c); continue; }
                if (question && c == '&')
                {
                    int semi = s.IndexOf(';', i, System.Math.Min(8, s.Length - i));
                    if (semi > i) { sb.Append(s, i, semi - i + 1); i = semi; continue; }
                }
                bool prevLetter = i > 0 && char.IsLetter(s[i - 1]);
                if (char.IsLetter(c))
                {
                    bool up = cap;
                    if (!prevLetter && !up)
                    {
                        // the pronoun: "i", "i'm", "i'll" (a lone i, not a key name in "e - i")
                        bool lone = i + 1 >= s.Length || !char.IsLetter(s[i + 1]);
                        if (c == 'i' && lone && i + 1 < s.Length && (s[i + 1] == '\'' || s[i + 1] == '’')) up = true;
                        else if (c == 'i' && lone && (i + 1 >= s.Length || s[i + 1] == ' ') && i > 0 && s[i - 1] == ' ' && i + 2 < s.Length && char.IsLetter(s[i + 2]) && !(i >= 3 && s.Substring(i - 3, 3) == " - ")) up = true;
                        else if (c == 'b' && string.CompareOrdinal(s, i, "bellatrix", 0, 9) == 0 && (i + 9 >= s.Length || !char.IsLetter(s[i + 9]))) up = true;
                    }
                    if (question && up && !prevLetter && (i + 1 >= s.Length || !char.IsLetter(s[i + 1])))
                    {
                        // a lone letter: the word "a" (or "i'm") starts a sentence, any other is a variable
                        bool word = (c == 'a' && i + 3 < s.Length && s[i + 1] == ' ' && char.IsLetter(s[i + 2]) && char.IsLetter(s[i + 3])) || (c == 'i' && i + 1 < s.Length && (s[i + 1] == '\'' || s[i + 1] == '’'));
                        if (!word) up = false;
                    }
                    sb.Append(up ? char.ToUpperInvariant(c) : c);
                    cap = false;
                    continue;
                }
                if (char.IsDigit(c)) cap = false;
                else if (c == '\n') cap = true;
                else if ((c == '.' || c == '!' || c == '?') && (i + 1 >= s.Length || s[i + 1] == ' ' || s[i + 1] == '\n'))
                    cap = !(question && c == '.' && i >= 3 && char.IsLetter(s[i - 1]) && s[i - 2] == '.');   // "e.g. the" does not start a sentence
                sb.Append(c);
            }
            return sb.ToString();
        }

        // ---------------------------------------------------------------- drawn shapes (no outside art)

        static Sprite s_Round, s_RoundFlat, s_Coin, s_Heart;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetSprites() { s_Round = s_RoundFlat = s_Coin = s_Heart = null; }

        const int Tex = 64;
        const float CornerPx = 24f, BorderPx = 26f;

        /// <summary>A rounded rectangle, white, 9-sliced, with a thin darker rim baked into its outer 2.5 px (so whatever colour tints it, it gets an edge of the same hue).</summary>
        public static Sprite RoundRim { get { return s_Round != null ? s_Round : (s_Round = MakeRound("wt_ui12_round", true)); } }

        /// <summary>The same rounded rectangle without the rim.</summary>
        public static Sprite RoundFlat { get { return s_RoundFlat != null ? s_RoundFlat : (s_RoundFlat = MakeRound("wt_ui12_round_flat", false)); } }

        static Sprite MakeRound(string name, bool rim)
        {
            var tex = new Texture2D(Tex, Tex, TextureFormat.RGBA32, false) { name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[Tex * Tex];
            float half = Tex / 2f;
            for (int y = 0; y < Tex; y++)
                for (int x = 0; x < Tex; x++)
                {
                    float qx = Mathf.Abs(x + .5f - half) - (half - CornerPx), qy = Mathf.Abs(y + .5f - half) - (half - CornerPx);
                    float d = Mathf.Sqrt(Mathf.Max(qx, 0f) * Mathf.Max(qx, 0f) + Mathf.Max(qy, 0f) * Mathf.Max(qy, 0f)) + Mathf.Min(Mathf.Max(qx, qy), 0f) - CornerPx;   // < 0 inside
                    float a = Mathf.Clamp01(.5f - d);
                    float v = 1f;
                    if (rim) v = Mathf.Lerp(.78f, 1f, Mathf.Clamp01((-d - 1.5f) / 1.5f));   // rim of about 2.5 px, 78 percent bright
                    byte b = (byte)Mathf.RoundToInt(v * 255f);
                    px[y * Tex + x] = new Color32(b, b, b, (byte)Mathf.RoundToInt(a * 255f));
                }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, Tex, Tex), new Vector2(.5f, .5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(BorderPx, BorderPx, BorderPx, BorderPx));
            sp.name = name;
            return sp;
        }

        /// <summary>Makes an Image a rounded panel of this corner radius (canvas units): the rim sprite, sliced.</summary>
        public static void Round(UnityEngine.UI.Image img, float radius, bool rim = true)
        {
            img.sprite = rim ? RoundRim : RoundFlat;
            img.type = UnityEngine.UI.Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = CornerPx / Mathf.Max(2f, radius);
        }

        /// <summary>A little gold coin: rim, face, a ring and a glint. Drawn here, 64 px.</summary>
        public static Sprite CoinIcon
        {
            get
            {
                if (s_Coin != null) return s_Coin;
                var tex = NewIcon("wt_ui12_coin", out Color32[] px);
                for (int y = 0; y < Tex; y++)
                    for (int x = 0; x < Tex; x++)
                    {
                        float dx = x + .5f - Tex / 2f, dy = y + .5f - Tex / 2f, r = Mathf.Sqrt(dx * dx + dy * dy);
                        float a = Mathf.Clamp01(30.5f - r);
                        if (a <= 0f) continue;
                        Color c = new Color32(0xB8, 0x7A, 0x1E, 255);                                   // rim
                        if (r < 27f) c = new Color32(0xF3, 0xB9, 0x3B, 255);                            // face
                        if (r < 21.5f && r > 19.5f) c = new Color32(0xD9, 0x95, 0x22, 255);             // inner ring
                        if (r < 17f) c = new Color32(0xF8, 0xCB, 0x5A, 255);                            // centre
                        float gl = Mathf.Clamp01(1f - Mathf.Sqrt((dx + 9f) * (dx + 9f) + (dy - 11f) * (dy - 11f)) / 7f);   // glint, upper left
                        c = Color.Lerp(c, Color.white, gl * .55f);
                        c.a = a;
                        px[y * Tex + x] = c;
                    }
                return s_Coin = FinishIcon(tex, px);
            }
        }

        /// <summary>A pink heart for the fan counter. Drawn here, 64 px.</summary>
        public static Sprite FanIcon
        {
            get
            {
                if (s_Heart != null) return s_Heart;
                var tex = NewIcon("wt_ui12_fan", out Color32[] px);
                for (int y = 0; y < Tex; y++)
                    for (int x = 0; x < Tex; x++)
                    {
                        // the implicit heart curve (x2 + y2 - 1)^3 - x2 y3 = 0, scaled to the sprite; the sign gives inside and a gradient softens the edge
                        float u = (x + .5f - Tex / 2f) / 22f, v = (y + .5f - Tex / 2f + 3f) / 22f;
                        float f = Mathf.Pow(u * u + v * v - 1f, 3f) - u * u * v * v * v;
                        float a = Mathf.Clamp01(.5f - f * 14f);
                        if (a <= 0f) continue;
                        Color c = Color.Lerp(new Color32(0xE4, 0x4F, 0x7E, 255), new Color32(0xFF, 0x8F, 0xB0, 255), Mathf.Clamp01((v + .6f) / 1.6f));
                        float gl = Mathf.Clamp01(1f - Mathf.Sqrt((u + .45f) * (u + .45f) + (v - .5f) * (v - .5f)) / .28f);
                        c = Color.Lerp(c, Color.white, gl * .6f);
                        c.a = a;
                        px[y * Tex + x] = c;
                    }
                return s_Heart = FinishIcon(tex, px);
            }
        }

        static Texture2D NewIcon(string name, out Color32[] px)
        {
            px = new Color32[Tex * Tex];
            return new Texture2D(Tex, Tex, TextureFormat.RGBA32, false) { name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        }

        static Sprite FinishIcon(Texture2D tex, Color32[] px)
        {
            tex.SetPixels32(px);
            tex.Apply(false, true);
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, Tex, Tex), new Vector2(.5f, .5f), 100f);
            sp.name = tex.name;
            return sp;
        }

        // ---------------------------------------------------------------- a card in code

        /// <summary>
        /// Turns an empty rect into a card: the edge colour as a rounded rect, a cream face inside it (named "Face", returned) inset by the edge width. Corner radius in
        /// canvas units. Raycasts off.
        /// </summary>
        public static RectTransform Card(RectTransform rt, Color edge, float radius = 14f, float edgeWidth = 2f, Color? face = null)
        {
            if (Ui36.Cards) { edge = Ui36.Hairline; edgeWidth = Ui36.Edge; radius = Mathf.Max(radius, Ui36.CardRadius); }   // UI36: one card style
            var edgeImg = rt.gameObject.GetComponent<UnityEngine.UI.Image>();
            if (edgeImg == null) edgeImg = rt.gameObject.AddComponent<UnityEngine.UI.Image>();
            Round(edgeImg, radius, false);
            edgeImg.color = edge;
            edgeImg.raycastTarget = false;
            if (rt.name != "Tail") Ui36.Lift(edgeImg);   // UI36
            var go = new GameObject("Face", typeof(RectTransform));
            go.layer = rt.gameObject.layer;
            var f = (RectTransform)go.transform;
            f.SetParent(rt, false);
            f.anchorMin = Vector2.zero; f.anchorMax = Vector2.one;
            f.offsetMin = new Vector2(edgeWidth, edgeWidth); f.offsetMax = new Vector2(-edgeWidth, -edgeWidth);
            var fi = go.AddComponent<UnityEngine.UI.Image>();
            Round(fi, Mathf.Max(2f, radius - edgeWidth), false);
            fi.color = face ?? Face;
            fi.raycastTarget = false;
            return f;
        }
    }
}
