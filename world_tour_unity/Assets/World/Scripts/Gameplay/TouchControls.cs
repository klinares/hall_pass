using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using WorldTour.Game.Ui;

namespace WorldTour.World.Gameplay
{
    /// <summary>
    /// Stage 21 (IPAD3): the touch layer, built only when <see cref="TouchMode.On"/> (a touch tablet, or touch=on in the URL). A joystick bottom-left walks her (analog, dead zone,
    /// full push = key speed); one big round action button bottom-right does what E does and shows the same verb the "E: ..." prompt shows (dimmed, no words, when nothing is in reach);
    /// both hide while a card, dialog or question is open. In portrait a card with a tilting-tablet picture covers the game (no words unless turncard=on). Every tap target is
    /// widened to 44 CSS points. Drawn with generated shapes only. The joystick and the button are read straight from the fingers (TouchInput), so they work while another finger taps the world.
    /// </summary>
    public sealed class TouchControls : MonoBehaviour
    {
        public static TouchControls Instance { get; private set; }

        /// <summary>The proposed line for the portrait card (see unity_team/CONTENT_21.md, option A). Shown ONLY with turncard=on, and that stays off until the adviser has read it.</summary>
        public const string TurnLine = "turn your iPad sideways";

        const float StickR = 78f, KnobR = 34f, ButtonD = 124f;
        const float ComfortSide = 36f, ComfortBottom = 56f;

        WorldUi _ui;
        Canvas _canvas, _cardCanvas;
        CanvasScaler _scaler;
        RectTransform _root, _stickRt, _knobRt, _btnRt, _labelRt, _card, _tablet;
        Image _btnImg, _btnGlyph1, _btnGlyph2, _btnRing;   // ART-B: _btnRing
        CanvasGroup _btnGroup, _stickGroup;
        TMP_Text _label;
        float _cssPerPx = 1f, _cssPerUnit = 1f;
        /// <summary>BUILD35: CSS points in one screen pixel (1 until the controls are laid out).</summary>
        public static float CssPerPx { get; private set; } = 1f;
        /// <summary>BUILD24: how far beyond the usual gutter the page's safe area reaches in from the top and the right, in canvas units (0 on most screens).</summary>
        public static float ExtraTop { get; private set; }
        public static float ExtraRight { get; private set; }
        /// <summary>BUILD37: the stick's centre from the left and its top from the bottom, canvas units (0 until laid out): what else sits bottom left keeps clear of it.</summary>
        public static Vector2 StickTop { get; private set; }
        int _lastW = -1, _lastH = -1;
        bool _portrait, _hidden;
        string _verb = "";
        float _nextPad;
        readonly Selectable[] _sel = new Selectable[160];
        CanvasGroup _bookGroup;
        public int PadSeen, PadGrown;
        public bool Portrait { get { return _portrait; } }
        public bool ControlsHidden { get { return _hidden; } }
        public string Verb { get { return _verb; } }

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern int WT_ViewInfo(int what);
        static int View(int what) { try { return WT_ViewInfo(what); } catch (Exception) { return 0; } }
#else
        static int View(int what) { return 0; }
#endif

        public static TouchControls Create(WorldUi ui)
        {
            if (Instance != null) return Instance;
            var go = new GameObject("TouchControls");
            DontDestroyOnLoad(go);
            var tc = go.AddComponent<TouchControls>();
            tc.Build(ui);
            return tc;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { Instance = null; }

        // ---------- shapes ----------

        static Sprite s_Disc, s_Ring, s_Round, s_Tri;
        static Sprite MakeSprite(int n, Func<float, float, float> alphaAt, Vector4 border)
        {
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "touch_shape" };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { byte a = (byte)(Mathf.Clamp01(alphaAt((x + .5f) / n, (y + .5f) / n)) * 255f); px[y * n + x] = new Color32(255, 255, 255, a); }
            tex.SetPixels32(px); tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(.5f, .5f), 100f, 0, SpriteMeshType.FullRect, border);
        }
        static float Edge(float d, float soft) { return Mathf.Clamp01(.5f - d / soft); }
        static Sprite Disc() { return s_Disc ?? (s_Disc = MakeSprite(128, (u, v) => Edge(Vector2.Distance(new Vector2(u, v), new Vector2(.5f, .5f)) * 128f - 63f, 1.5f), Vector4.zero)); }
        static Sprite Ring() { return s_Ring ?? (s_Ring = MakeSprite(128, (u, v) => { float r = Vector2.Distance(new Vector2(u, v), new Vector2(.5f, .5f)) * 128f; return Edge(r - 63f, 1.5f) * Edge(54f - r, 1.5f); }, Vector4.zero)); }
        static Sprite Round() { return s_Round ?? (s_Round = MakeSprite(64, (u, v) => { Vector2 p = new Vector2(Mathf.Abs(u - .5f) * 64f, Mathf.Abs(v - .5f) * 64f); Vector2 q = p - new Vector2(32f - 20f, 32f - 20f); float d = new Vector2(Mathf.Max(q.x, 0), Mathf.Max(q.y, 0)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0) - 20f; return Edge(d, 1.5f); }, new Vector4(20, 20, 20, 20))); }
        static Sprite Tri() { return s_Tri ?? (s_Tri = MakeSprite(64, (u, v) => { float half = (1f - v) * .5f; return Edge(Mathf.Abs(u - .5f) - half, .04f) * (v > .02f ? 1f : 0f); }, Vector4.zero)); }

        static Image Shape(string name, RectTransform parent, Sprite s, Color c, Vector2 size, Image.Type type = Image.Type.Simple)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.layer = LayerMask.NameToLayer("UI");
            var rt = (RectTransform)go.transform; rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(.5f, .5f); rt.sizeDelta = size; rt.anchoredPosition = Vector2.zero;
            var im = go.GetComponent<Image>(); im.sprite = s; im.color = c; im.type = type; im.raycastTarget = false;
            return im;
        }

        static readonly Color Ink = new Color(.16f, .14f, .30f, 1f), Cream = new Color(1f, .97f, .92f, 1f), Coral = new Color(.97f, .45f, .38f, 1f);

        // ---------- build ----------

        void Build(WorldUi ui)
        {
            Instance = this;
            _ui = ui;
            _canvas = MakeCanvas("TouchCanvas", 5, false);   // under the world canvas (order 10): any card, dialog or panel covers it
            _root = (RectTransform)_canvas.transform;

            // joystick: a pale disc with an ink ring and a solid knob
            var stick = Shape("Stick", _root, Disc(), new Color(1f, 1f, 1f, .30f), new Vector2(StickR * 2f, StickR * 2f));
            _stickRt = stick.rectTransform; _stickGroup = stick.gameObject.AddComponent<CanvasGroup>(); _stickGroup.blocksRaycasts = false; _stickGroup.interactable = false;
            Shape("Ring", _stickRt, Ring(), new Color(Ink.r, Ink.g, Ink.b, .75f), _stickRt.sizeDelta);
            Shape("Halo", _stickRt, Ring(), new Color(Ink.r, Ink.g, Ink.b, .25f), _stickRt.sizeDelta + new Vector2(12f, 12f));   // ART-B: a soft dark ring 6 px outside the disc, so the stick reads on pale cobbles
            _knobRt = Shape("Knob", _stickRt, Disc(), new Color(Cream.r, Cream.g, Cream.b, .95f), new Vector2(KnobR * 2f, KnobR * 2f)).rectTransform;
            Shape("KnobRing", _knobRt, Ring(), Ink, _knobRt.sizeDelta);

            // action button: a big coral disc, cream ring, a small hand-like glyph (two discs), the verb on a pill above it
            var btn = Shape("Action", _root, Disc(), Coral, new Vector2(ButtonD, ButtonD));
            _btnRt = btn.rectTransform; _btnImg = btn; _btnGroup = btn.gameObject.AddComponent<CanvasGroup>(); _btnGroup.blocksRaycasts = false; _btnGroup.interactable = false;
            _btnRing = Shape("Ring", _btnRt, Ring(), Cream, _btnRt.sizeDelta);
            _btnGlyph1 = Shape("Glyph1", _btnRt, Disc(), Cream, new Vector2(46f, 46f));
            _btnGlyph2 = Shape("Glyph2", _btnRt, Ring(), Coral, new Vector2(24f, 24f));
            var pill = Shape("Label", _btnRt, Round(), new Color(Cream.r, Cream.g, Cream.b, .96f), new Vector2(220f, 40f), Image.Type.Sliced);
            _labelRt = pill.rectTransform; _labelRt.anchorMin = _labelRt.anchorMax = new Vector2(.5f, 1f); _labelRt.pivot = new Vector2(.5f, 0f); _labelRt.anchoredPosition = new Vector2(0f, 10f);
            var tg = new GameObject("Verb", typeof(RectTransform)); tg.layer = LayerMask.NameToLayer("UI");
            var trt = (RectTransform)tg.transform; trt.SetParent(_labelRt, false); trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one; trt.offsetMin = new Vector2(8f, 2f); trt.offsetMax = new Vector2(-8f, -2f);
            var t = tg.AddComponent<TextMeshProUGUI>();
            Theme.ApplyFont(t, FontRole.BodyBold);
            t.fontSize = 24f; t.alignment = TextAlignmentOptions.Midline; t.textWrappingMode = TextWrappingModes.NoWrap; t.raycastTarget = false; t.color = Ink;
            _label = t;
            _labelRt.gameObject.SetActive(false);

            PaintButton(false);
            BuildCard();
            TouchInput.ZoneAt = ZoneAt;
            Relayout(true);
            Debug.Log("WT_TOUCH controls built css_per_unit=" + _cssPerUnit.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture));
        }

        Canvas MakeCanvas(string name, int order, bool raycast)
        {
            var go = new GameObject(name, typeof(RectTransform)); go.layer = LayerMask.NameToLayer("UI"); go.transform.SetParent(transform, false);
            var c = go.AddComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = order;
            var sc = go.AddComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1366, 768);
            sc.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight; sc.matchWidthOrHeight = .5f;
            if (_scaler == null) _scaler = sc;
            if (raycast) go.AddComponent<GraphicRaycaster>();
            return c;
        }

        void BuildCard()
        {
            _cardCanvas = MakeCanvas("TurnCanvas", 600, true);
            var cardRt = (RectTransform)_cardCanvas.transform;
            var bg = Shape("Card", cardRt, null, new Color(.99f, .90f, .93f, 1f), Vector2.zero);
            _card = bg.rectTransform; _card.anchorMin = Vector2.zero; _card.anchorMax = Vector2.one; _card.offsetMin = _card.offsetMax = Vector2.zero;
            bg.raycastTarget = true;
            // the picture: a tablet standing upright that tips onto its side, with a dotted arc and an arrow head
            var pic = new GameObject("Picture", typeof(RectTransform)); pic.layer = LayerMask.NameToLayer("UI");
            var prt = (RectTransform)pic.transform; prt.SetParent(_card, false); prt.anchorMin = prt.anchorMax = prt.pivot = new Vector2(.5f, .55f); prt.anchoredPosition = Vector2.zero; prt.sizeDelta = new Vector2(10, 10);
            var body = Shape("Tablet", prt, Round(), Ink, new Vector2(170f, 236f), Image.Type.Sliced); _tablet = body.rectTransform;
            Shape("Screen", _tablet, Round(), new Color(.62f, .83f, .97f, 1f), new Vector2(142f, 200f), Image.Type.Sliced);
            Shape("Sun", _tablet, Disc(), new Color(1f, .86f, .35f, 1f), new Vector2(44f, 44f)).rectTransform.anchoredPosition = new Vector2(24f, 50f);
            Shape("Hill", _tablet, Disc(), new Color(.45f, .78f, .52f, 1f), new Vector2(64f, 64f)).rectTransform.anchoredPosition = new Vector2(-30f, -66f);   // POLISH1: the hill stays inside the 142 x 200 screen
            Shape("Button", _tablet, Disc(), new Color(.7f, .7f, .8f, 1f), new Vector2(14f, 14f)).rectTransform.anchoredPosition = new Vector2(0f, -110f);
            // arc of dots from 15 to 75 degrees at radius 190, an arrow head at the end
            for (int i = 0; i < 8; i++)
            {
                float a = Mathf.Deg2Rad * Mathf.Lerp(15f, 70f, i / 7f);
                Shape("Dot" + i, prt, Disc(), Coral, new Vector2(14f, 14f)).rectTransform.anchoredPosition = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 190f;
            }
            float ae = Mathf.Deg2Rad * 80f;
            var head = Shape("Head", prt, Tri(), Coral, new Vector2(42f, 42f)); head.rectTransform.anchoredPosition = new Vector2(Mathf.Cos(ae), Mathf.Sin(ae)) * 190f; head.rectTransform.localRotation = Quaternion.Euler(0, 0, 80f);
            if (TouchMode.TurnCardWords)
            {
                var tg = new GameObject("Line", typeof(RectTransform)); tg.layer = LayerMask.NameToLayer("UI");
                var trt = (RectTransform)tg.transform; trt.SetParent(_card, false); trt.anchorMin = new Vector2(.1f, .08f); trt.anchorMax = new Vector2(.9f, .22f); trt.offsetMin = trt.offsetMax = Vector2.zero;
                var tt = tg.AddComponent<TextMeshProUGUI>(); Theme.ApplyFont(tt, FontRole.BodyBold); tt.fontSize = 44f; tt.alignment = TextAlignmentOptions.Midline; tt.color = Ink; tt.raycastTarget = false; tt.SetLower(TurnLine);
            }
            _card.gameObject.SetActive(false);
        }

        // ---------- per frame ----------

        void Update()
        {
            TouchInput.Poll();
            if (Screen.width != _lastW || Screen.height != _lastH) Relayout(false);
            _portrait = TouchMath.IsPortrait(Screen.width, Screen.height);
            if (_card.gameObject.activeSelf != _portrait) _card.gameObject.SetActive(_portrait);
            TouchInput.Blocked = _portrait;
            if (_portrait) { float c = Mathf.Repeat(Time.unscaledTime, 3.2f); float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((c - .6f) / 1.4f)); _tablet.localRotation = Quaternion.Euler(0, 0, 90f * k); }   // POLISH1: +90 = counter-clockwise, the way the dotted arc and arrow go

            _hidden = _portrait || WorldInput.Paused;
            if (_root.gameObject.activeSelf == _hidden) _root.gameObject.SetActive(!_hidden);   // the canvas children hide with it
            if (_hidden) { HideBook(true); PadPass(); return; }
            HideBook(false);

            // the verb: what E would do now
            EArbiter.Entry e; bool has = WorldInput.E.Winner(Time.frameCount, out e);
            string verb = has ? e.Verb : "";
            if (verb != _verb)
            {
                _verb = verb;
                _label.SetLower(verb);
                _labelRt.gameObject.SetActive(verb.Length > 0);
                if (verb.Length > 0) { Vector2 pref = _label.GetPreferredValues(_label.text); _labelRt.sizeDelta = new Vector2(Mathf.Max(120f, pref.x + 36f), 40f); }
                PaintButton(verb.Length > 0);
            }
            _btnGroup.alpha = verb.Length > 0 ? 1f : .55f;   // ART-B: .55 (was .32); the idle disc is cream, not coral
            float pulse = verb.Length > 0 ? 1f + .05f * Mathf.Sin(Time.unscaledTime * 5f) : 1f;
            _btnRt.localScale = new Vector3(pulse, pulse, 1f) * (TouchInput.ButtonHeld ? .92f : 1f);
            if (TouchInput.ButtonPressedThisFrame && verb.Length > 0)
            {
                TouchInput.PressE();
                if (WorldGame.TestMode) Debug.Log("WT_TOUCH action verb=" + verb.Replace(' ', '_'));
            }
            // the knob follows the thumb
            Vector2 off = TouchInput.StickHeld ? TouchMath.KnobOffset(TouchInput.StickRaw / (_stickRt.lossyScale.x > 0 ? _stickRt.lossyScale.x : 1f), StickR) : Vector2.zero;
            _knobRt.anchoredPosition = off;
            _stickGroup.alpha = TouchInput.StickHeld ? 1f : .8f;
            // zones in screen pixels
            TouchInput.StickCentre = _stickRt.TransformPoint(_stickRt.rect.center);
            TouchInput.StickRadius = StickR * _stickRt.lossyScale.x;
            PadPass();
        }

        /// <summary>ART-B: idle = a cream disc with an ink ring and no glyph (it no longer reads as a muddy coral stain); a verb in reach = the coral disc, cream ring and glyph as before.</summary>
        void PaintButton(bool active)
        {
            _btnImg.color = active ? Coral : Cream;
            if (_btnRing != null) _btnRing.color = active ? Cream : Ink;
            if (_btnGlyph1 != null) _btnGlyph1.enabled = active;
            if (_btnGlyph2 != null) _btnGlyph2.enabled = active;
        }

        TouchInput.Zone ZoneAt(Vector2 p)
        {
            Vector2 sc = _stickRt.TransformPoint(_stickRt.rect.center);
            if (TouchMath.InCircle(p, sc, StickR * 1.35f * _stickRt.lossyScale.x)) return TouchInput.Zone.Stick;
            Vector2 bc = _btnRt.TransformPoint(_btnRt.rect.center);
            if (TouchMath.InCircle(p, bc, ButtonD * .5f * 1.15f * _btnRt.lossyScale.x)) return TouchInput.Zone.Button;
            return TouchInput.Zone.World;
        }

        void Relayout(bool first)
        {
            _lastW = Screen.width; _lastH = Screen.height;
            float cssW = View(0); if (cssW < 1f) cssW = Screen.width;
            _cssPerPx = cssW / Mathf.Max(1f, Screen.width);
            CssPerPx = _cssPerPx;
            float sf = _scaler != null ? Mathf.Max(0.01f, ScaleFor(Screen.width, Screen.height)) : 1f;
            _cssPerUnit = _cssPerPx * sf;
            float top = View(2), right = View(3), bottom = View(4), left = View(5);
            float mL = TouchMath.Margin(ComfortSide, left, _cssPerUnit), mR = TouchMath.Margin(ComfortSide + 8f, right, _cssPerUnit), mB = TouchMath.Margin(ComfortBottom, bottom + 12f, _cssPerUnit);
            ExtraTop = TouchMath.Margin(Tokens.GutterMin, top, _cssPerUnit) - Tokens.GutterMin;
            ExtraRight = TouchMath.Margin(Tokens.GutterMin, right, _cssPerUnit) - Tokens.GutterMin;
            Hud.SafeRight = ExtraRight; Hud.SafeTop = ExtraTop;   // BUILD25: the sound and sticker buttons keep inside the safe area too
            _stickRt.anchorMin = _stickRt.anchorMax = Vector2.zero; _stickRt.pivot = new Vector2(.5f, .5f);
            _stickRt.anchoredPosition = new Vector2(mL + StickR, mB + StickR + 8f);
            StickTop = new Vector2(mL + StickR, mB + StickR * 2f + 8f);
            _btnRt.anchorMin = _btnRt.anchorMax = new Vector2(1f, 0f); _btnRt.pivot = new Vector2(.5f, .5f);
            _btnRt.anchoredPosition = new Vector2(-(mR + ButtonD * .5f), mB + ButtonD * .5f + 8f);
        }

        /// <summary>The canvas scale factor for a screen size (the same maths as CanvasScaler: match 0.5 on 1366 x 768), so it is right before the first canvas pass too.</summary>
        static float ScaleFor(float w, float h) { return Mathf.Pow(2f, .5f * Mathf.Log(w / 1366f, 2f) + .5f * Mathf.Log(h / 768f, 2f)); }

        // ---------- the sticker-book button must not sit on a card ----------

        void HideBook(bool hide)
        {
            if (_bookGroup == null)
            {
                if (_ui == null || _ui.Hud == null) return;
                Transform b = _ui.Hud.transform.Find("Stk125Book");
                if (b == null) return;
                _bookGroup = b.GetComponent<CanvasGroup>() ?? b.gameObject.AddComponent<CanvasGroup>();
            }
            _bookGroup.alpha = hide ? 0f : 1f; _bookGroup.blocksRaycasts = !hide;
        }

        // ---------- every tap target at least 44 CSS points ----------

        void PadPass()
        {
            if (Time.unscaledTime < _nextPad) return;
            _nextPad = Time.unscaledTime + .15f;
            int n = Selectable.AllSelectablesNoAlloc(_sel);
            float need = TouchMath.UnitsFor(TouchMath.PadTargetCss, _cssPerPx);   // in screen pixels
            int grown = 0;
            for (int i = 0; i < n; i++)
            {
                Selectable s = _sel[i];
                if (s == null || !s.isActiveAndEnabled || s.targetGraphic == null) continue;
                Graphic g = s.targetGraphic;
                var rt = g.rectTransform; Vector3 ls = rt.lossyScale;
                if (ls.x <= 0.0001f || ls.y <= 0.0001f) continue;
                if (g.canvas != null && (g.canvas == _canvas || g.canvas == _cardCanvas)) continue;
                float wPx = rt.rect.width * ls.x, hPx = rt.rect.height * ls.y;
                float gx = TouchMath.GrowPerSide(wPx, need) / ls.x, gy = TouchMath.GrowPerSide(hPx, need) / ls.y;
                g.raycastPadding = new Vector4(-gx, -gy, -gx, -gy);   // left, bottom, right, top: negative grows the hit area
                if (gx > 0f || gy > 0f) grown++;
            }
            PadSeen = n; PadGrown = grown;
        }

        // ---------- test hooks (only with ?wt_test) ----------

        /// <summary>One line the web tests read: layout of the controls in CSS pixels from the top-left of the page.</summary>
        public string StateLine()
        {
            var sb = new StringBuilder("WT_TOUCH state on=1 portrait=" + (_portrait ? 1 : 0) + " hidden=" + (_hidden ? 1 : 0) + " verb=" + _verb.Replace(' ', '_') + " card=" + (_card.gameObject.activeSelf ? 1 : 0)
                + " words=" + (TouchMode.TurnCardWords ? 1 : 0) + " stick=" + TouchInput.Stick.x.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + "," + TouchInput.Stick.y.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)
                + " presses=" + TouchInput.ActionPresses + " vw=" + Screen.width + " vh=" + Screen.height + " css=" + _cssPerPx.ToString("0.0000", System.Globalization.CultureInfo.InvariantCulture)
                + " alpha=" + _btnGroup.alpha.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + " padseen=" + PadSeen + " padgrown=" + PadGrown);
            sb.Append(" stickRect=").Append(CssRect(_stickRt, 1f)).Append(" btnRect=").Append(CssRect(_btnRt, 1f));
            return sb.ToString();
        }

        string CssRect(RectTransform rt, float unused)
        {
            var c = new Vector3[4]; rt.GetWorldCorners(c);
            float x0 = c[0].x, y0 = c[0].y, x1 = c[2].x, y1 = c[2].y;
            return Fmt(x0 * _cssPerPx) + "," + Fmt((Screen.height - y1) * _cssPerPx) + "," + Fmt((x1 - x0) * _cssPerPx) + "," + Fmt((y1 - y0) * _cssPerPx);
        }
        static string Fmt(float f) { return f.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture); }

        /// <summary>One line per tappable control now on screen: name x,y,w,h in CSS pixels, the hit area (padding included).</summary>
        public void LogRects()
        {
            int n = Selectable.AllSelectablesNoAlloc(_sel);
            var sb = new StringBuilder("WT_TOUCH rects");
            for (int i = 0; i < n; i++)
            {
                Selectable s = _sel[i];
                if (s == null || !s.isActiveAndEnabled || !s.interactable || s.targetGraphic == null) continue;
                CanvasGroup cg = s.GetComponentInParent<CanvasGroup>();
                if (cg != null && cg.alpha < 0.01f) continue;
                Graphic g = s.targetGraphic; var c = new Vector3[4]; g.rectTransform.GetWorldCorners(c);
                Vector4 p = g.raycastPadding; Vector3 ls = g.rectTransform.lossyScale;
                float x0 = c[0].x + p.x * ls.x, y0 = c[0].y + p.y * ls.y, x1 = c[2].x - p.z * ls.x, y1 = c[2].y - p.w * ls.y;
                sb.Append(" | ").Append(s.name.Replace(' ', '_')).Append("[").Append(g.GetType().Name).Append(Fmt(p.x)).Append("]").Append(' ').Append(Fmt(x0 * _cssPerPx)).Append(',').Append(Fmt((Screen.height - y1) * _cssPerPx)).Append(',').Append(Fmt((x1 - x0) * _cssPerPx)).Append(',').Append(Fmt((y1 - y0) * _cssPerPx));
            }
            Debug.Log(sb.ToString());
        }
    }
}
