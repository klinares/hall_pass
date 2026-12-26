using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using WorldTour.Game.Flow;
using WorldTour.Game.Prefs;
using WorldTour.World.Audio;
using WorldTour.Game.Show;
using WorldTour.Game.Ui;

namespace WorldTour.World.Gameplay
{
    /// <summary>One button on a talk or offer card. The first button is the one Enter, Space and E press; Escape presses the last when there are two or more.</summary>
    public sealed class DialogButton
    {
        public string Label;
        public bool Ghost;
        public Action OnClick;
        /// <summary>False keeps the card open after the click (the stage's "change set").</summary>
        public bool Closes = true;
        /// <summary>Optional. When this is the last button, Escape closes the card and runs this instead of pressing the button (a talk card's Escape just ends the talk).</summary>
        public Action OnEscape;
    }

    /// <summary>
    /// The screen-space canvas of the world (phase 8.1): the small "talk" tag, the speech bubble with its offer buttons,
    /// centred cards (gig result, new stop, travel), a fade, and the panel that holds the 2D game's own screens (a gig, the
    /// show, the ticket) over the 3D view. It is built in code at 1366x768 like the Main scene, so the 2D screens lay out as they do there.
    /// </summary>
    public sealed class WorldUi : MonoBehaviour
    {
        const float BubbleWidth = 600f, ButtonH = 56f;
        static float Pad { get { return Ui36.Cards ? 24f : 20f; } }   // UI36: the 8-unit grid (three buttons get the same room)
        static float ButtonGap { get { return Ui36.Cards ? 8f : 12f; } }
        // type sizes on the cards: the typewriter face reads small, so these are bigger than the 2D game's 16 px body (fix round 1: nothing under 18)
        const float WhoSize = 20f, LineSize = 26f, SubSize = 22f, TagSize = 22f, PinSize = 22f, HintSize = 26f;
        const float WhoH = 30f, LineH = 94f, SubH = 36f;
        // phase 12 (UI12): the tags and pins are smaller and slimmer (the new fonts are proportional and read larger than the typewriter at the same size)
        static float TagH { get { return Ui12.On ? 34f : 46f; } }
        static float TagType { get { return Ui12.On ? 19f : TagSize; } }
        static float PinType { get { return Ui12.On ? 18f : PinSize; } }
        static float HintType { get { return Ui12.On ? 22f : HintSize; } }
        static float TagPad { get { return Ui12.On ? 26f : 36f; } }
        static float TagMin { get { return Ui12.On ? 80f : 150f; } }

        public Canvas Canvas { get; private set; }
        public ScreenStack Stack { get; private set; }
        public GameScreen RootScreen { get; private set; }
        public Hud Hud { get; private set; }
        public RectTransform PanelRoot { get; private set; }
        /// <summary>Holds riff's bubble while the panel is compact (see <see cref="DogHosts.BubbleHost"/>).</summary>
        public RectTransform BubbleHost { get; private set; }
        /// <summary>The panel is docked to the right (a gig or a show song), leaving the world visible beside it.</summary>
        public bool PanelCompact { get; private set; }
        /// <summary>The lens shift (fraction of the screen width) that centres the view in the open part beside the compact panel.</summary>
        public float OpenLensShift { get { Rect r = _canvasRt.rect; return (ShowLayout.WidthFor(r.width) + ShowLayout.PanelMargin) / (2f * Mathf.Max(1f, r.width)); } }
        public bool PanelOpen { get { return PanelRoot != null && PanelRoot.gameObject.activeSelf; } }
        /// <summary>Phase 10B.1: shifts a card that has no head to hang over (the boutique keeps the mirror view clear). Zero for every other card.</summary>
        public Vector2 CardOffset;
        /// <summary>ART-A: the next centred card (taken by the next OpenDialog, then cleared) sits in the lower part of the screen, so the chart, board or counter it asks about stays in view.</summary>
        public bool CardLow;
        public bool CardRoomy, CheerSides;   // POL33: one-shot: more room between the next card's rows; the next cheer falls beside the card
        /// <summary>ART-B: when above zero, a dog bubble keeps at least this many canvas units above the bottom edge (the bark button is up, touch only). Zero = the usual floor.</summary>
        public float BubbleKeepAbove;
        bool _low;
        Vector2 _pressLocal; int _pressFrame = -100;   // ART-A: where the pressed answer button was (canvas units), for the cheer
        static readonly List<TMP_Text> s_Words = new List<TMP_Text>();
        static readonly List<float> s_Sizes = new List<float>();
        float _fitScale = 1f;   // ROOMS2: below 1 only for a "fit" card taller than the screen
        /// <summary>Phase 10B.2: the canvas root and the shared button prefab, for the home's decorate bar (HomeGame builds its own small panels).</summary>
        public RectTransform CanvasRect { get { return _canvasRt; } }
        public WorldGameplayAssets Assets { get { return _assets; } }
        public bool DialogOpen { get { return _dialog != null && _dialog.gameObject.activeSelf; } }

        WorldGameplayAssets _assets;
        RectTransform _canvasRt, _tag, _dialog, _tail, _fade;
        Image _dim, _fadeImage;
        TMP_Text _tagText, _who, _line, _sub;
        RectTransform _buttonRow;
        readonly List<DialogButton> _buttons = new List<DialogButton>();
        int _openedFrame = -1;
        Vector2? _dialogAnchor;
        Coroutine _fadeRoutine;
        readonly List<ShowButton> _buttonViews = new List<ShowButton>();
        int _focus, _nextFocus;
        bool _selectPending;
        sealed class Pin { public RectTransform Rt; public TMP_Text Text; public float Phase; }
        readonly Dictionary<string, Pin> _pins = new Dictionary<string, Pin>();
        // POLISH1: keep-clear rects. A sign (anything with letters) registers its screen rect every frame it is in view; a prompt tag that would cover it hangs just below it instead.
        struct ClearRect { public Rect R; public int Frame; public bool Head; }
        /// <summary>ART-H switch: a prompt pin that would cover her head moves beside or above it (the shortest way that stays on screen). false = as before.</summary>
        public static bool PinsOffFace = true;
        const string HeadKey = "her_head";
        readonly Dictionary<string, ClearRect> _clear = new Dictionary<string, ClearRect>();
        RectTransform _hint;
        TMP_Text _hintText;
        CanvasGroup _hintGroup;

        public static WorldUi Create(WorldGameplayAssets assets)
        {
            var go = new GameObject("WorldCanvas", typeof(RectTransform));
            go.layer = LayerMask.NameToLayer("UI");
            DontDestroyOnLoad(go);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1366, 768);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            var ui = go.AddComponent<WorldUi>();
            ui.Build(canvas, assets);
            return ui;
        }

        void Build(Canvas canvas, WorldGameplayAssets assets)
        {
            Canvas = canvas;
            _assets = assets;
            _canvasRt = (RectTransform)canvas.transform;
            EnsureEventSystem();
            FocusNavigator.Suppress = () => DialogOpen;   // Tab on a card moves between its own buttons (see Update)
            LookSignals.CardDepth = () => LookSignals.DepthFor(DialogOpen, _low, _dialogAnchor.HasValue, CardOffset != Vector2.zero, PanelOpen, PanelCompact, WorldShop.Instance != null && WorldShop.Instance.IsOpen);   // LIGHT36

            // dim behind the panel
            RectTransform dim = ShowUi.Rect("Dim", _canvasRt);
            ShowUi.Stretch(dim);
            _dim = dim.gameObject.AddComponent<Image>();
            _dim.color = new Color(0.07f, 0.06f, 0.12f, 0.42f);
            _dim.raycastTarget = true;
            dim.gameObject.SetActive(false);

            // riff's speech bubble while a show or gig is on: drawn here, beside the 3D riff, not in the panel
            BubbleHost = ShowUi.Rect("DogBubbles", _canvasRt);
            ShowUi.Stretch(BubbleHost);
            DogHosts.BubbleHost = BubbleHost;

            // the panel that holds the 2D screens
            PanelRoot = ShowUi.Rect("Panel", _canvasRt);
            ShowUi.Stretch(PanelRoot, 20f);
            // the card behind the screens is its own child, so the docked panel can end where its content ends (PanelCardFit) while the 2D-style panel stays full size
            RectTransform card = ShowUi.Rect("Card", PanelRoot);
            ShowUi.Stretch(card);
            var bg = card.gameObject.AddComponent<Image>();
            bg.raycastTarget = true;
            bg.type = Image.Type.Sliced;
            Sprite paper = Theme.Sprite(SpriteRole.RoundedRect);
            if (paper != null) bg.sprite = paper;
            ThemeColor.Add(card.gameObject, ColorRole.Paper);
            Ui36.Panel(bg);   // UI36
            RectTransform screens = ShowUi.Rect("Screens", PanelRoot);
            PanelRoot.gameObject.AddComponent<PanelCardFit>().Init(this, card, screens);
            ShowUi.Stretch(screens);
            Stack = screens.gameObject.AddComponent<ScreenStack>();
            var template = new GameObject("Root", typeof(RectTransform), typeof(CanvasGroup));
            template.SetActive(false);
            GameScreen proto = template.AddComponent<GameScreen>();
            RootScreen = Stack.SetRoot(proto);
            Destroy(template);
            PanelRoot.gameObject.SetActive(false);

            BuildTag();
            BuildDialog();

            // the fade sits on top of everything
            _fade = ShowUi.Rect("Fade", _canvasRt);
            ShowUi.Stretch(_fade);
            _fadeImage = _fade.gameObject.AddComponent<Image>();
            _fadeImage.color = new Color(0.07f, 0.06f, 0.12f, 0f);
            _fadeImage.raycastTarget = false;
            _fade.gameObject.SetActive(false);
        }

        /// <summary>The sound toggle and "won't save" notice, once the save is open.</summary>
        public void AddHud(WorldTour.Game.Save.SaveStore store)
        {
            if (Hud != null) return;
            Hud = Hud.Create(_canvasRt, store);
            Hud.AddCounters();
            // the fade stays above the HUD
            _fade.SetAsLastSibling();
        }

        static void EnsureEventSystem()
        {
            if (EventSystem.current != null || UnityEngine.Object.FindFirstObjectByType<EventSystem>() != null) return;
            var es = new GameObject("EventSystem");
            DontDestroyOnLoad(es);
            es.AddComponent<EventSystem>();
            var module = es.AddComponent<InputSystemUIInputModule>();
            module.AssignDefaultActions();
        }

        // ---------- the talk tag ----------

        void BuildTag()
        {
            _tag = ShowUi.Rect("TalkTag", _canvasRt);
            ShowUi.Place(_tag, new Vector2(.5f, .5f), new Vector2(320, TagH), Vector2.zero);
            Box(_tag, 3f, Ui12.EdgeTeal);
            _tagText = ShowUi.Label(_tag, "Text", "", TagType, FontRole.BodyBold, ColorRole.Ink);
            _tagText.textWrappingMode = TextWrappingModes.NoWrap;
            _tag.gameObject.SetActive(false);
        }

        /// <summary>
        /// The prompt under a crew member's marker (their name, and "e  talk" once she is close enough). Pass the screen point of the spot just under the marker, in
        /// pixels; the tag hangs below that point so it never covers the marker.
        /// </summary>
        public void ShowTag(Vector2 screenPoint, string text)
        {
            _tagText.SetUi(text);
            _tag.gameObject.SetActive(true);
            float w = Mathf.Clamp(_tagText.GetPreferredValues(_tagText.text, 1000, 0).x + TagPad, TagMin, 420f);
            _tag.sizeDelta = new Vector2(w, TagH);
            _tag.anchoredPosition = ToLocal(screenPoint, new Vector2(0, -_tag.sizeDelta.y * 0.5f - 2f), _tag.sizeDelta);
        }

        public void HideTag() { if (_tag != null && _tag.gameObject.activeSelf) _tag.gameObject.SetActive(false); }

        // ---------- pins: "the stage", "next stop" ----------

        /// <summary>
        /// A label pinned over a spot in the world (a blue pill with a pointer, bobbing a little), drawn above the point given in screen pixels.
        /// Distinct from the crew's white tag: these mark places, not people. <paramref name="visible"/> false hides it.
        /// </summary>
        public void SetPin(string key, string text, Vector2 screenPoint, bool visible)
        {
            Pin p;
            if (!_pins.TryGetValue(key, out p))
            {
                if (!visible) return;
                p = MakePin(key);
                _pins[key] = p;
            }
            if (!visible) { if (p.Rt.gameObject.activeSelf) p.Rt.gameObject.SetActive(false); return; }
            p.Text.SetUi(text);
            if (!p.Rt.gameObject.activeSelf) p.Rt.gameObject.SetActive(true);
            float w = Mathf.Clamp(p.Text.GetPreferredValues(p.Text.text, 1000, 0).x + (Ui12.On ? 28f : 40f), Ui12.On ? 90f : 150f, 360f);
            p.Rt.sizeDelta = new Vector2(w, TagH);
            // 12.2 (FIX12): the new neighborhood draws its pins smaller (Hub12Walk.ActivePinScale; 1 everywhere else)
            float k = PinSizeRule.Scale(Hub12Walk.ActivePinScale, TouchMode.On);   // POL34
            if (p.Rt.localScale.x != k) p.Rt.localScale = new Vector3(k, k, 1f);
            float bob = Mathf.Sin(Time.unscaledTime * 3f + p.Phase) * 5f * k;
            Vector2 pos = ToLocal(screenPoint, new Vector2(0, (TagH * 0.5f + 16f) * k + bob), p.Rt.sizeDelta * k);
            // POLISH1: a pin never covers a registered sign: if it overlaps one (registered this frame or last) it hangs just under the sign
            if (_clear.Count > 0)
            {
                Vector2 half2 = p.Rt.sizeDelta * k * 0.5f;
                foreach (var kc in _clear)
                {
                    if (Time.frameCount - kc.Value.Frame > 1 || kc.Value.Head) continue;
                    RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRt, kc.Value.R.min, null, out Vector2 lo);
                    RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRt, kc.Value.R.max, null, out Vector2 hi);
                    if (pos.x + half2.x > lo.x && pos.x - half2.x < hi.x && pos.y + half2.y > lo.y && pos.y - half2.y - 12f * k < hi.y) pos.y = lo.y - half2.y - 14f * k;
                }
                pos.y = Mathf.Max(pos.y, -Mathf.Max(0f, _canvasRt.rect.height * 0.5f - half2.y - 16f));
                // ART-H: and never her face. Decided on the unbobbed spot, so a pin at the edge does not jump back and forth
                ClearRect head;
                if (PinsOffFace && _clear.TryGetValue(HeadKey, out head) && Time.frameCount - head.Frame <= 1)
                {
                    RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRt, head.R.min, null, out Vector2 lo);
                    RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRt, head.R.max, null, out Vector2 hi);
                    var still = new Vector2(pos.x, pos.y - bob);
                    pos += OffFace(still, half2, lo, hi, 14f * k, _canvasRt.rect.size * 0.5f) - still;
                }
            }
            // BUILD34: nor on the HUD pills
            if (PinsOffHud && Hud != null && Hud.isActiveAndEnabled) pos = OffHud(pos, p.Rt.sizeDelta * k * 0.5f, _canvasRt.rect.size * 0.5f);
            // 12 (CAM12FIX, UI12 on): a pin never sits on the hint line (boutique and home: the "Exit" pill over "Walk with the arrow keys"); it rides just above the line instead
            if (Ui12.On && _hint != null && _hint.gameObject.activeSelf)
            {
                float hy0 = -_canvasRt.rect.height * 0.5f + _hint.anchoredPosition.y, hy1 = hy0 + _hint.rect.height, hx = _hint.rect.width * 0.5f;
                Vector2 half = p.Rt.sizeDelta * k * 0.5f;
                if (Mathf.Abs(pos.x) < hx + half.x && pos.y - half.y - 14f < hy1 && pos.y + half.y > hy0) pos.y = hy1 + half.y + 14f;
            }
            p.Rt.anchoredPosition = pos;
        }

        /// <summary>BUILD34: a prompt pin that would cover the hearts, coins, sound, home, stickers or counter pills hangs just under them. false = as before.</summary>
        public static bool PinsOffHud = true;

        /// <summary>BUILD34, pure: where a pin (centre, half size; canvas units from the middle) goes so that it is clear of the two HUD corners (the sizes of
        /// <see cref="MarkerSize"/>): unchanged when it already is, else straight down.</summary>
        public static Vector2 OffHud(Vector2 pos, Vector2 half, Vector2 canvasHalf)
        {
            if (pos.y + half.y > canvasHalf.y - MarkerSize.LeftH && pos.x - half.x < -canvasHalf.x + MarkerSize.LeftW) pos.y = canvasHalf.y - MarkerSize.LeftH - half.y;
            if (pos.y + half.y > canvasHalf.y - MarkerSize.RightH && pos.x + half.x > canvasHalf.x - MarkerSize.RightW) pos.y = canvasHalf.y - MarkerSize.RightH - half.y;
            return pos;
        }

        /// <summary>12.5 part 3 (test hook): how many "E: verb" prompts are on screen now (the pins and the crew tag), their texts joined with "|" into <paramref name="texts"/>.</summary>
        public int EPrompts(System.Text.StringBuilder texts)
        {
            int n = 0;
            foreach (var kv in _pins)
                if (kv.Value.Rt != null && kv.Value.Rt.gameObject.activeSelf && kv.Value.Text.text.StartsWith("e:", StringComparison.OrdinalIgnoreCase)) { n++; if (texts != null) { if (texts.Length > 0) texts.Append('|'); texts.Append(kv.Value.Text.text.Replace(' ', '_')); } }
            if (_tag != null && _tag.gameObject.activeSelf && _tagText.text.StartsWith("e:", StringComparison.OrdinalIgnoreCase)) { n++; if (texts != null) { if (texts.Length > 0) texts.Append('|'); texts.Append(_tagText.text.Replace(' ', '_')); } }
            return n;
        }

        /// <summary>POLISH1: say where a sign's letters are on screen (pixels) this frame; call again every frame it is visible. Prompt tags (SetPin) then stay off it.</summary>
        public void KeepClear(string key, Rect screenRect) { _clear[key] = new ClearRect { R = screenRect, Frame = Time.frameCount }; }

        /// <summary>POLISH1: the same from a world-space box (the sign's renderer bounds); nothing is registered when any corner is behind the camera.</summary>
        public void KeepClear(string key, Camera cam, Bounds world)
        {
            if (cam == null) { _clear.Remove(key); return; }
            Vector3 c = world.center, e = world.extents; float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
            for (int i = 0; i < 8; i++)
            {
                Vector3 s = cam.WorldToScreenPoint(c + new Vector3((i & 1) == 0 ? -e.x : e.x, (i & 2) == 0 ? -e.y : e.y, (i & 4) == 0 ? -e.z : e.z));
                if (s.z <= 0f) { _clear.Remove(key); return; }
                x0 = Mathf.Min(x0, s.x); x1 = Mathf.Max(x1, s.x); y0 = Mathf.Min(y0, s.y); y1 = Mathf.Max(y1, s.y);
            }
            KeepClear(key, Rect.MinMaxRect(x0, y0, x1, y1));
        }

        /// <summary>ART-H: register her head for this frame (call every frame she walks freely). Pins stay off it.</summary>
        public void KeepHeadClear(Camera cam, Vector3 feet)
        {
            if (cam == null) return;
            KeepClear(HeadKey, cam, new Bounds(feet + new Vector3(0f, 1.48f, 0f), new Vector3(0.46f, 0.52f, 0.46f)));
            ClearRect c; if (_clear.TryGetValue(HeadKey, out c)) { c.Head = true; _clear[HeadKey] = c; }
        }

        /// <summary>ART-H, pure: where a pin (centre, half size; canvas units from the middle) goes so that it and its pointer leave the box lo..hi alone:
        /// unchanged when they already do, else the shortest of above, left and right that stays inside the canvas (half size <paramref name="canvasHalf"/>).</summary>
        public static Vector2 OffFace(Vector2 pos, Vector2 half, Vector2 lo, Vector2 hi, float gap, Vector2 canvasHalf)
        {
            if (!(pos.x + half.x > lo.x && pos.x - half.x < hi.x && pos.y + half.y > lo.y && pos.y - half.y - gap < hi.y)) return pos;
            Vector2[] to = { new Vector2(pos.x, hi.y + half.y + gap), new Vector2(lo.x - half.x - gap, pos.y), new Vector2(hi.x + half.x + gap, pos.y) };
            Vector2 best = pos; float far = float.MaxValue;
            foreach (Vector2 t in to)
            {
                if (Mathf.Abs(t.x) + half.x > canvasHalf.x || Mathf.Abs(t.y) + half.y > canvasHalf.y) continue;
                float d = (t - pos).sqrMagnitude;
                if (d < far) { far = d; best = t; }
            }
            return best;
        }

        public void HidePins()
        {
            foreach (var kv in _pins) if (kv.Value.Rt.gameObject.activeSelf) kv.Value.Rt.gameObject.SetActive(false);
        }

        Pin MakePin(string key)
        {
            RectTransform rt = ShowUi.Rect("Pin_" + key, _canvasRt);
            ShowUi.Place(rt, new Vector2(.5f, .5f), new Vector2(200, TagH), Vector2.zero);
            if (Ui12.On)
            {
                // UI12: a cream pill with a thin blue edge and a small pointer
                RectTransform tail12 = ShowUi.Rect("Tail", rt);
                ShowUi.Place(tail12, new Vector2(.5f, 0f), new Vector2(14, 14), new Vector2(0, -2));
                tail12.localRotation = Quaternion.Euler(0, 0, 45f);
                Box(tail12, 2f, Ui12.EdgeBlue);
                Box(rt, 2f, Ui12.EdgeBlue);
                RectTransform cover12 = ShowUi.Rect("Cover", rt);
                ShowUi.Stretch(cover12, 2f);
                Ui12.Round(cover12.gameObject.AddComponent<Image>(), 13f, false);
                cover12.GetComponent<Image>().color = Ui12.Face; cover12.GetComponent<Image>().raycastTarget = false;
                TMP_Text t12 = ShowUi.Label(rt, "Text", "", PinType, FontRole.BodyBold, ColorRole.Ink);
                t12.textWrappingMode = TextWrappingModes.NoWrap;
                rt.SetSiblingIndex(Mathf.Max(0, _canvasRt.childCount - 3));
                return new Pin { Rt = rt, Text = t12, Phase = key.Length * 1.3f };
            }
            RectTransform tail = ShowUi.Rect("Tail", rt);
            ShowUi.Place(tail, new Vector2(.5f, 0f), new Vector2(22, 22), new Vector2(0, -4));
            tail.localRotation = Quaternion.Euler(0, 0, 45f);
            ShowUi.Panel(tail, ColorRole.Ink).raycastTarget = false;
            ShowUi.Panel(rt, ColorRole.Ink).raycastTarget = false;
            RectTransform face = ShowUi.Rect("Face", rt);
            ShowUi.Stretch(face, 3f);
            ShowUi.Panel(face, ColorRole.Accent2).raycastTarget = false;
            TMP_Text t = ShowUi.Label(face, "Text", "", PinSize, FontRole.BodyBold, ColorRole.OnInk);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            rt.SetSiblingIndex(Mathf.Max(0, _canvasRt.childCount - 3));   // under the dialog and the fade
            return new Pin { Rt = rt, Text = t, Phase = key.Length * 1.3f };
        }

        // ---------- the first-visit hint ----------

        /// <summary>A strip at the bottom of the view with one line of help ("walk with the arrow keys or click the ground").</summary>
        public void ShowHint(string text, float alpha = 1f)
        {
            if (_hint == null)
            {
                _hint = ShowUi.Rect("Hint", _canvasRt);
                _hint.anchorMin = _hint.anchorMax = new Vector2(.5f, 0f);
                _hint.pivot = new Vector2(.5f, 0f);
                _hint.sizeDelta = new Vector2(760, 60);
                _hint.anchoredPosition = new Vector2(0, 84f);
                if (Ui12.On) _hint.sizeDelta = new Vector2(760, 48);
                Box(_hint, 3f, Ui12.EdgeGold);
                Ui36.Hint(_hint, TouchMode.On);   // UI36
                _hintText = ShowUi.Label(_hint, "Text", "", HintType, FontRole.BodyBold, ColorRole.Ink);
                _hintText.textWrappingMode = TextWrappingModes.NoWrap;
                _hintGroup = _hint.gameObject.AddComponent<CanvasGroup>();
                _hintGroup.blocksRaycasts = false; _hintGroup.interactable = false;
                _hint.SetSiblingIndex(Mathf.Max(0, _canvasRt.childCount - 3));
            }
            _hintText.SetUi(text);
            CardPolish.Hint(_hint, _hintText);   // ART-L
            _hintGroup.alpha = alpha;
            _hint.gameObject.SetActive(true);
        }

        public void HideHint() { if (_hint != null && _hint.gameObject.activeSelf) _hint.gameObject.SetActive(false); }

        public bool HintShown { get { return _hint != null && _hint.gameObject.activeSelf; } }

        // ---------- the bubble and cards ----------

        void BuildDialog()
        {
            _dialog = ShowUi.Rect("Dialog", _canvasRt);
            ShowUi.Place(_dialog, new Vector2(.5f, .5f), new Vector2(BubbleWidth, 200), Vector2.zero);
            _tail = ShowUi.Rect("Tail", _dialog);
            ShowUi.Place(_tail, new Vector2(.5f, 0f), new Vector2(26, 26), new Vector2(0, -2));
            _tail.localRotation = Quaternion.Euler(0, 0, 45f);
            Box(_tail, 3f);
            Box(_dialog, 3f);
            if (Ui12.On) _tail.sizeDelta = new Vector2(20, 20);
            // the tail's inner half would show a line across the bubble's edge: draw the bubble body again over it
            RectTransform cover = ShowUi.Rect("Cover", _dialog);
            ShowUi.Stretch(cover, 3f);
            ShowUi.Panel(cover, ColorRole.Card).raycastTarget = false;
            if (Ui12.On) { var ci = cover.GetComponent<Image>(); Ui12.Round(ci, 13f, false); ci.color = Ui12.Face; }

            RectTransform whoBox = ShowUi.Rect("Who", _dialog);
            whoBox.anchorMin = new Vector2(0, 1); whoBox.anchorMax = new Vector2(1, 1); whoBox.pivot = new Vector2(.5f, 1);
            whoBox.offsetMin = new Vector2(Pad, -Pad - WhoH); whoBox.offsetMax = new Vector2(-Pad, -Pad);
            _who = ShowUi.Label(whoBox, "Text", "", WhoSize, FontRole.BodyBold, ColorRole.Accent2, TextAlignmentOptions.Left);

            RectTransform lineBox = ShowUi.Rect("Line", _dialog);
            lineBox.anchorMin = new Vector2(0, 1); lineBox.anchorMax = new Vector2(1, 1); lineBox.pivot = new Vector2(.5f, 1);
            lineBox.offsetMin = new Vector2(Pad, -Pad - WhoH - LineH); lineBox.offsetMax = new Vector2(-Pad, -Pad - WhoH);
            _line = ShowUi.Label(lineBox, "Text", "", LineSize, FontRole.Body, ColorRole.Ink, TextAlignmentOptions.TopLeft);
            _line.textWrappingMode = TextWrappingModes.Normal;

            RectTransform subBox = ShowUi.Rect("Sub", _dialog);
            subBox.anchorMin = new Vector2(0, 1); subBox.anchorMax = new Vector2(1, 1); subBox.pivot = new Vector2(.5f, 1);
            subBox.offsetMin = new Vector2(Pad, -Pad - WhoH - LineH - SubH); subBox.offsetMax = new Vector2(-Pad, -Pad - WhoH - LineH);
            _sub = ShowUi.Label(subBox, "Text", "", SubSize, FontRole.BodyBold, ColorRole.Muted, TextAlignmentOptions.Left);

            _buttonRow = ShowUi.Rect("Buttons", _dialog);
            _buttonRow.anchorMin = new Vector2(0, 0); _buttonRow.anchorMax = new Vector2(1, 0); _buttonRow.pivot = new Vector2(.5f, 0);
            _buttonRow.offsetMin = new Vector2(Pad, Pad); _buttonRow.offsetMax = new Vector2(-Pad, Pad + ButtonH);
            _dialog.gameObject.SetActive(false);
        }

        /// <summary>
        /// A speech bubble with a line, an optional second line and buttons. With a screen point it hangs above that point
        /// (a crew member's head) with a tail; with none it is a card in the middle of the screen.
        /// </summary>
        public void OpenDialog(string who, string line, string sub, IList<DialogButton> buttons, Vector2? screenPoint, bool quiet = false, float width = 0f, int columns = 0, bool fit = false)
        {
            _low = CardLow; CardLow = false;
            bool roomy = CardRoomy; CardRoomy = false;   // POL33
            if (!quiet && !DialogOpen) WorldAudio.Play(Cue.CardOpen);
            if (BubbleHost != null) BubbleHost.gameObject.SetActive(false);   // a card never sits on top of riff's bubble: his lines wait until it closes
            HidePins(); HideHint();
            _who.SetUi(who ?? "");
            _line.SetUi(line ?? "");
            _sub.SetUi(sub ?? "");
            bool hasSub = !string.IsNullOrEmpty(sub);
            _sub.gameObject.SetActive(hasSub);
            _buttons.Clear(); _buttonViews.Clear();
            for (int i = _buttonRow.childCount - 1; i >= 0; i--) Destroy(_buttonRow.GetChild(i).gameObject);
            if (buttons != null) _buttons.AddRange(buttons);

            // the line box is as tall as its text (1 to 3 lines), so a short card has no hole in it
            // a card with its own line breaks (a list) may be taller than three lines of speech
            float maxLh = (line ?? "").IndexOf('\n') >= 0 ? LineH + 40f : LineH;
            float lh = Mathf.Clamp(Mathf.Ceil(_line.GetPreferredValues(_line.text, BubbleWidth - 2f * Pad, 0).y) + 8f, 40f, maxLh);
            float whoH = string.IsNullOrEmpty(who) ? 0f : WhoH;   // no name, no empty row
            var whoRt = (RectTransform)_who.transform.parent; whoRt.gameObject.SetActive(whoH > 0f);
            var lineRt = (RectTransform)_line.transform.parent;
            lineRt.offsetMin = new Vector2(Pad, -Pad - whoH - lh); lineRt.offsetMax = new Vector2(-Pad, -Pad - whoH);
            // ROOMS2: fit = no text runs under the buttons, whatever its length (the breed book's front page did). A card that already fits is laid out as before.
            float subH = SubH;
            if (fit)
            {
                float most = _canvasRt.rect.width - 32f;
                float want = width > 0f ? width : !screenPoint.HasValue && _buttons.Count >= 3 ? 700f : BubbleWidth;
                if (columns == 0 && _buttons.Count > 1)
                {
                    float letters = 0f;
                    for (int i = 0; i < _buttons.Count; i++) letters += Mathf.Max(9, _buttons[i].Label.Length);
                    if ((want - 2f * Pad - (_buttons.Count - 1) * ButtonGap) / letters < 11f) { columns = 2; want = Mathf.Max(want, 900f); }
                }
                width = Mathf.Min(want, most);
                float tw = width - 2f * Pad;
                _sub.textWrappingMode = TextWrappingModes.Normal;
                if (!string.IsNullOrEmpty(line)) lh = Mathf.Max(lh, Mathf.Ceil(_line.GetPreferredValues(_line.text, tw, 0).y) + 8f);
                if (hasSub) { float need = Mathf.Ceil(_sub.GetPreferredValues(_sub.text, tw, 0).y); if (need > SubH) subH = need + 8f; }
            }
            var subBoxRt = (RectTransform)_sub.transform.parent;
            subBoxRt.offsetMin = new Vector2(Pad, -Pad - whoH - lh - subH); subBoxRt.offsetMax = new Vector2(-Pad, -Pad - whoH - lh);
            // a grid of buttons (columns > 0): equal cells, row by row; a last button alone in its row spans it
            int rows = columns > 0 && _buttons.Count > 0 ? (_buttons.Count + columns - 1) / columns : 1;
            float gapY = roomy ? FreeCardRows.Gap(rows, ButtonGap, _canvasRt.rect.height, Pad + whoH + lh + (hasSub ? subH : 0f) + 12f + rows * ButtonH + Pad) : ButtonGap;   // POL33
            float rowsH = rows * ButtonH + (rows - 1) * gapY;
            _buttonRow.offsetMax = new Vector2(-Pad, Pad + rowsH);
            float h = Pad + whoH + lh + (hasSub ? subH : 0f) + 12f + rowsH + Pad;
            if (_buttons.Count == 0) h -= 12f + rowsH;
            // a card with three or more buttons is wider, and each button takes room by its label ("back to: the club" was clipped at 1366)
            float bw = width > 0f ? width : !screenPoint.HasValue && _buttons.Count >= 3 ? 700f : BubbleWidth;   // 10B.1: a store card may ask for its own width
            _dialog.sizeDelta = new Vector2(bw, h);
            _fitScale = fit ? Mathf.Clamp((_canvasRt.rect.height - 64f) / h, 0.3f, 1f) : 1f;
            _dialog.localScale = new Vector3(_fitScale, _fitScale, 1f);
            var subRt = (RectTransform)_sub.transform.parent;
            subRt.gameObject.SetActive(hasSub);

            // buttons: equal widths in a row
            int n = _buttons.Count;
            s_Words.Clear();
            if (n > 0)
            {
                float room = bw - 2 * Pad - (n - 1) * ButtonGap, total = 0f, x = 0f;
                for (int i = 0; i < n; i++) total += Mathf.Max(9, _buttons[i].Label.Length);
                for (int i = 0; i < n; i++)
                {
                    DialogButton b = _buttons[i];
                    float w = fit && columns == 0 ? CardLayout.EqualWidth(room, n) : room * Mathf.Max(9, b.Label.Length) / total;   // ART-A: an answer card's buttons are all one width
                    RectTransform box = ShowUi.Rect("Button " + (i + 1), _buttonRow);
                    box.anchorMin = new Vector2(0, 0); box.anchorMax = new Vector2(0, 1); box.pivot = new Vector2(0, .5f);
                    box.offsetMin = new Vector2(x, 0); box.offsetMax = new Vector2(x + w, 0);
                    x += w + ButtonGap;
                    if (columns > 0)
                    {
                        int row = i / columns, col = i % columns;
                        bool alone = col == 0 && i == n - 1;
                        float cw = (bw - 2 * Pad - (columns - 1) * ButtonGap) / columns, left = col * (cw + ButtonGap), top = row * (ButtonH + gapY);
                        box.anchorMin = box.anchorMax = new Vector2(0, 1); box.pivot = new Vector2(0, 1);
                        box.offsetMin = new Vector2(left, -top - ButtonH); box.offsetMax = new Vector2(left + (alone ? bw - 2 * Pad : cw), -top);
                    }
                    DialogButton captured = b;
                    ShowButton sb = ShowUi.Button(_assets != null ? _assets.buttonPrefab : null, box, "Offer" + (i + 1), b.Label, b.Ghost, () => Press(captured));
                    ShowUi.Stretch(sb.Rect);
                    TMP_Text words = fit ? box.GetComponentInChildren<TMP_Text>(true) : null;
                    if (words != null) { words.textWrappingMode = TextWrappingModes.Normal; words.fontSizeMax = words.fontSize; words.fontSizeMin = 12f; words.enableAutoSizing = true; s_Words.Add(words); }
                    CardPolish.Button(box, n, columns, s_Words);   // ART-L
                    _buttonViews.Add(sb);
                }
            }

            _dialogAnchor = screenPoint;
            _tail.gameObject.SetActive(screenPoint.HasValue);
            _dialog.gameObject.SetActive(true);
            if (fit || s_Words.Count > 0) ShareAnswerSize();   // ART-L: padded buttons share one size too
            _dialog.SetAsLastSibling();
            if (_fade != null) _fade.SetAsLastSibling();
            _openedFrame = Time.frameCount;
            CardKeys.Opened();   // CR1
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            _focus = _nextFocus < _buttons.Count ? _nextFocus : 0;
            _nextFocus = 0;
            _selectPending = _buttons.Count > 0 && !TouchMode.On;   // ART-B: no first-button focus on a touch device (it showed as a darker button). Selected one frame later, so the key that opened the card cannot also press its button
            PlaceDialog();
        }

        /// <summary>ART-A: every button of an answer card has the same font size: the smallest the auto-fit gave any of them ("Clockwise" no longer looks bigger than "Counterclockwise"). Runs once when the card opens.</summary>
        void ShareAnswerSize()
        {
            if (s_Words.Count < 2) { s_Words.Clear(); return; }
            s_Sizes.Clear();
            for (int i = 0; i < s_Words.Count; i++) { s_Words[i].ForceMeshUpdate(); s_Sizes.Add(s_Words[i].fontSize); }
            float shared = CardLayout.SharedSize(s_Sizes, 0f);
            if (shared > 0f) for (int i = 0; i < s_Words.Count; i++) { s_Words[i].enableAutoSizing = false; s_Words[i].fontSize = shared; }
            s_Words.Clear();
        }

        /// <summary>Test only: where each button of the open card is, "label:x:y|label:x:y" in page pixels, or null when no card is open (WorldGame logs it as WT_WORLD_BUTTONS).</summary>
        public string ButtonCentres()
        {
            if (!DialogOpen || _buttonViews.Count == 0) return null;
            Canvas.ForceUpdateCanvases();
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < _buttonViews.Count && i < _buttons.Count; i++)
            {
                if (i > 0) sb.Append('|');
                sb.Append(_buttons[i].Label.Replace(' ', '_')).Append(':').Append(WorldTour.Game.Modes.MathUi.Centre(_buttonViews[i].Rect));
            }
            return sb.ToString();
        }

        void PlaceDialog()
        {
            Vector2 size = _dialog.sizeDelta;
            if (_dialogAnchor.HasValue)
            {
                Vector2 p = ToLocal(_dialogAnchor.Value, new Vector2(0, size.y * 0.5f + 34f), size);
                p.y = CardLayout.ClampBelowHud(p.y, size.y * _dialog.localScale.y, _canvasRt.rect.height);   // ART-A: the bubble's top stays under the hearts/coins and sound row
                _dialog.anchoredPosition = p;
                // keep the tail over the head even when the bubble is clamped to the screen
                Vector2 head = ToLocal(_dialogAnchor.Value, Vector2.zero, Vector2.zero);
                float tx = Mathf.Clamp(head.x - p.x, -size.x / 2f + 40f, size.x / 2f - 40f);
                _tail.anchoredPosition = new Vector2(tx, -2f);
            }
            else
            {
                // a card: the middle of the screen, or of the part beside the docked panel
                float cx = PanelCompact ? (_canvasRt.rect.xMin + OpenRightLocal()) / 2f : 0f;
                Vector2 off = CardOffset;
                if (_low) off.y += CardLayout.LowerOffsetY(_canvasRt.rect.height, size.y * _dialog.localScale.y, 20f + CardOffset.y);   // ART-A: an activity card in the lower third
                _dialog.anchoredPosition = new Vector2(cx, 20f) + off;
            }
        }

        /// <summary>Moves the bubble with its crew member's head while it is open.</summary>
        public void MoveDialogAnchor(Vector2 screenPoint)
        {
            if (!DialogOpen || !_dialogAnchor.HasValue) return;
            _dialogAnchor = screenPoint;
            PlaceDialog();
        }

        public void CloseDialog()
        {
            if (_dialog != null && _dialog.gameObject.activeSelf)
            {
                var es = EventSystem.current;
                if (es != null && es.currentSelectedGameObject != null && es.currentSelectedGameObject.transform.IsChildOf(_dialog)) es.SetSelectedGameObject(null);
            }
            if (_dialog != null) _dialog.gameObject.SetActive(false);
            _buttons.Clear(); _buttonViews.Clear();
            if (BubbleHost != null) BubbleHost.gameObject.SetActive(true);
        }

        void Press(DialogButton b)
        {
            if (b == null) return;
            if (TapHold.Blocks(b.Label, Time.unscaledTime)) return;   // CR2: the second tap of a double tap
            int pi = _buttons.IndexOf(b);
            if (pi >= 0 && pi < _buttonViews.Count && _buttonViews[pi] != null && _canvasRt != null)
            {
                RectTransform pr = _buttonViews[pi].Rect;
                _pressLocal = _canvasRt.InverseTransformPoint(pr.TransformPoint(pr.rect.center));
                _pressFrame = Time.frameCount;
            }
            if (!b.Closes) _nextFocus = Mathf.Max(0, _buttons.IndexOf(b));   // "change set" and "another gig" keep the focus where it was
            if (b.Closes) CloseDialog();
            if (b.OnClick != null) b.OnClick();
        }

        void OnDestroy()
        {
            if (DogHosts.BubbleHost == BubbleHost) DogHosts.BubbleHost = null;
            FocusNavigator.Suppress = null;
        }

        /// <summary>Index of the dialog button that holds the EventSystem selection, or -1.</summary>
        int SelectedButton()
        {
            var es = EventSystem.current;
            if (es == null || es.currentSelectedGameObject == null) return -1;
            for (int i = 0; i < _buttonViews.Count; i++) if (_buttonViews[i].Go == es.currentSelectedGameObject) return i;
            return -1;
        }

        void SelectButton(int i)
        {
            if (EventSystem.current == null || i < 0 || i >= _buttonViews.Count) return;
            _focus = i;
            EventSystem.current.SetSelectedGameObject(_buttonViews[i].Go);
        }

        /// <summary>
        /// Keyboard on a card: Tab and Shift+Tab (or the arrow keys) move the focus between its buttons, wrapping round, with the usual ring on the focused one;
        /// Enter and Space press the focused button (the StickerButton does that itself while it is selected), E presses it too, Escape presses the last
        /// of two or more ("not now"). The first button has the focus when the card opens.
        /// </summary>
        void Update()
        {
            if (!DialogOpen || _buttons.Count == 0 || Time.frameCount <= _openedFrame) return;
            if (CardKeys.Held) { if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null); return; }   // CR1: she is typing: no button may hold the selection Space presses
            Keyboard k = Keyboard.current;
            bool justSelected = false;
            if (_selectPending) { _selectPending = false; SelectButton(_focus); justSelected = true; }
            // the focus is ours alone: the UI module also moves the selection on W, A, S, D and the arrows (held as she walked onto the spot, they repeat), which put it on
            // "stay here" or on the sound button in the corner, so Enter pressed the wrong thing. Put it back on the focused button (Tab and the arrows below change _focus).
            else if (!TouchMode.On && SelectedButton() != _focus && Time.frameCount > _openedFrame + 1) { SelectButton(_focus); justSelected = true; }
            if (k == null) return;
            _focus = Mathf.Clamp(_focus, 0, _buttons.Count - 1);

            int n = _buttons.Count;
            if (k.tabKey.wasPressedThisFrame) SelectButton((_focus + (k.shiftKey.isPressed ? -1 : 1) + n) % n);
            else if (k.leftArrowKey.wasPressedThisFrame || k.upArrowKey.wasPressedThisFrame) SelectButton((_focus - 1 + n) % n);
            else if (k.rightArrowKey.wasPressedThisFrame || k.downArrowKey.wasPressedThisFrame) SelectButton((_focus + 1) % n);
            else if (k.eKey.wasPressedThisFrame) Press(_buttons[_focus]);
            else if (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame)
            {
                // with the focused button selected the StickerButton presses itself; press here only when it could not (just selected, or the selection was lost)
                if (justSelected || SelectedButton() < 0) Press(_buttons[_focus]);
            }
            else if (k.escapeKey.wasPressedThisFrame && !CardKeys.StayOpen)   // CR1
            {
                // Escape always closes a card: it presses the last button ("not now", "stay here", or the only "ok")
                DialogButton last = _buttons[n - 1];
                WorldAudio.Play(Cue.CardClose);
                if (last.OnEscape != null) { CloseDialog(); last.OnEscape(); }
                else Press(last);
            }
        }

        // ---------- the panel ----------

        /// <summary>Shows the dim and the panel. <paramref name="scale"/> shrinks it toward its top edge when below 1 (the stage view leaves the crowd visible below).</summary>
        public void OpenPanel(float scale, bool fromTop)
        {
            PanelCompact = false;
            _dim.gameObject.SetActive(true);
            _dim.color = new Color(0.07f, 0.06f, 0.12f, fromTop ? 0.12f : 0.42f);
            PanelRoot.gameObject.SetActive(true);
            PanelRoot.anchorMin = Vector2.zero; PanelRoot.anchorMax = Vector2.one;
            PanelRoot.offsetMin = new Vector2(20f, 20f); PanelRoot.offsetMax = new Vector2(-20f, -20f);
            PanelRoot.pivot = new Vector2(.5f, fromTop ? 1f : .5f);
            PanelRoot.localScale = new Vector3(scale, scale, 1f);
            PanelRoot.SetAsLastSibling();
            if (Hud != null) { Hud.Rect.SetAsLastSibling(); Hud.SetPanelOpen(true); }   // ART-A: the sticker-book button and its pill hide while a panel is open
            _dialog.SetAsLastSibling();
            _fade.SetAsLastSibling();
        }

        /// <summary>
        /// The panel docked to the right edge (a gig or a show song): the screens inside are laid out <see cref="ShowLayout.LayoutWidth"/> wide and drawn at
        /// <see cref="ShowLayout.PanelScale"/>, so the world shows beside it and nothing dims it. Call with <see cref="ShowLayout.Compact"/> already set.
        /// </summary>
        public void OpenCompactPanel()
        {
            PanelCompact = true;
            _dim.gameObject.SetActive(false);
            PanelRoot.gameObject.SetActive(true);
            Rect c = _canvasRt.rect;
            PanelRoot.anchorMin = PanelRoot.anchorMax = new Vector2(1f, .5f);
            PanelRoot.pivot = new Vector2(1f, .5f);
            PanelRoot.sizeDelta = new Vector2(ShowLayout.LayoutWidth(c.width), ShowLayout.LayoutHeight(c.height));
            ShowLayout.PanelSize = PanelRoot.sizeDelta;   // the screens inside lay themselves out (and fit) to this
            PanelRoot.anchoredPosition = new Vector2(-ShowLayout.PanelMargin, -ShowLayout.TopInset * 0.5f);   // ART-A: inset below the sound button, which stays top right
            PanelRoot.localScale = new Vector3(ShowLayout.PanelScale, ShowLayout.PanelScale, 1f);
            PanelRoot.SetAsLastSibling();
            if (Hud != null) { Hud.Rect.SetAsLastSibling(); Hud.SetPanelOpen(true); }
            _dialog.SetAsLastSibling();
            _fade.SetAsLastSibling();
        }

        public void ClosePanel()
        {
            PanelCompact = false;
            _dim.gameObject.SetActive(false);
            PanelRoot.gameObject.SetActive(false);
            if (Hud != null) Hud.SetPanelOpen(false);
        }

        /// <summary>The world-side edge of the compact panel in screen pixels (the right edge of the open part), for placing the dog bubble.</summary>
        float OpenRightLocal()
        {
            Rect r = _canvasRt.rect;
            return PanelCompact ? r.xMax - ShowLayout.WidthFor(r.width) - ShowLayout.PanelMargin * 2f : r.xMax - 16f;
        }

        /// <summary>Hangs riff's bubble (if one is up) over a point on the screen, kept inside the open part beside the panel.</summary>
        public void PlaceDogBubble(Vector2 screenPoint, float lift = 0f)
        {
            PlaceDogBubble(screenPoint, null, null, lift);
        }

        /// <summary>
        /// Round 8.4: the bubble hangs beside riff, level with his head, on the side that keeps clear of her (feet and head screen points) so it never covers her body, and
        /// low enough that it stays off the venue sign above the stage. With no player points it hangs over riff as before.
        /// </summary>
        public void PlaceDogBubble(Vector2 screenPoint, Vector2? playerFeet, Vector2? playerHead, float lift = 0f)
        {
            if (BubbleHost == null) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRt, screenPoint, null, out Vector2 local);
            Rect r = _canvasRt.rect;
            float lowY = r.yMin + TouchMath.BubbleFloor(80f, BubbleKeepAbove);   // ART-B: 80 as before; higher while the bark button is up on touch
            Rect? her = null;
            if (playerFeet.HasValue && playerHead.HasValue)
            {
                RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRt, playerFeet.Value, null, out Vector2 f);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRt, playerHead.Value, null, out Vector2 hd);
                her = Rect.MinMaxRect(Mathf.Min(f.x, hd.x) - 70f, Mathf.Min(f.y, hd.y) - 10f, Mathf.Max(f.x, hd.x) + 70f, Mathf.Max(f.y, hd.y) + 40f);
            }
            for (int i = 0; i < BubbleHost.childCount; i++)
            {
                var rt = BubbleHost.GetChild(i) as RectTransform;
                if (rt == null || !rt.gameObject.activeSelf) continue;
                float w = rt.rect.width, h = rt.rect.height;
                float minX = r.xMin + 16f + w / 2f, maxX = Mathf.Max(minX, OpenRightLocal() - w / 2f);
                float y = Mathf.Clamp(local.y + 34f, lowY, Mathf.Max(lowY, r.yMax - 16f - h));
                float x = Mathf.Clamp(local.x, minX, maxX);
                if (her.HasValue)
                {
                    // candidates: beside riff on the left, beside him on the right, then over him; the first that does not touch her wins
                    float gap = 50f;
                    float[] xs = { local.x - gap - w / 2f, local.x + gap + w / 2f, local.x, local.x };
                    float belowY = Mathf.Min(her.Value.yMin, local.y - 10f) - h - 8f;   // under her feet and riff: the ground in front of them
                    float bestScore = float.MaxValue;
                    for (int c = 0; c < xs.Length; c++)
                    {
                        float lo = c == 3 ? Mathf.Max(minX, r.xMin + 110f + w / 2f) : minX;   // the mute button sits in the bottom-left corner
                        float cx = Mathf.Clamp(xs[c], lo, Mathf.Max(lo, maxX));
                        float cy = c < 2 ? Mathf.Clamp(local.y + 34f, lowY, Mathf.Max(lowY, r.yMax - 16f - h))
                                 : c == 2 ? Mathf.Clamp(local.y + 34f + lift, lowY, Mathf.Max(lowY, r.yMax - 16f - h))
                                 : Mathf.Max(BubbleKeepAbove > 0f ? lowY : r.yMin + 16f, belowY);
                        Rect box = new Rect(cx - w / 2f, cy, w, h);
                        float ox = Mathf.Max(0f, Mathf.Min(box.xMax, her.Value.xMax) - Mathf.Max(box.xMin, her.Value.xMin));
                        float oy = Mathf.Max(0f, Mathf.Min(box.yMax, her.Value.yMax) - Mathf.Max(box.yMin, her.Value.yMin));
                        float score = ox * oy + c * 1f;   // overlap area, with the earlier candidate winning a tie
                        if (score < bestScore) { bestScore = score; x = cx; y = cy; }
                    }
                }
                else y = Mathf.Clamp(local.y + 34f + lift, lowY, Mathf.Max(lowY, r.yMax - 16f - h));
                rt.anchoredPosition = new Vector2(x, y);
            }
        }

        // ---------- ART-G: the card's top edge, and confetti above the card ----------

        static readonly Vector3[] s_Corners = new Vector3[4];

        /// <summary>The top edge of the open card in the middle of the screen, as a share of the screen height from the bottom; 0 with no such card.</summary>
        public float CardTopViewport()
        {
            if (_dialog == null || !_dialog.gameObject.activeSelf || _dialogAnchor.HasValue || Screen.height <= 0) return 0f;
            _dialog.GetWorldCorners(s_Corners);   // an overlay canvas: these are screen pixels
            return s_Corners[1].y / Screen.height;
        }

        /// <summary>Switch: false = the confetti of before (from the pressed button, behind the next card).</summary>
        public static bool CheerAboveCard = true;

        /// <summary>A right answer: bright confetti up from the top edge of the card for under a second, drawn above it; a bit that would fall back onto the card is put away, so no word is covered.</summary>
        IEnumerator CheerTop()
        {
            yield return null;   // the next card is up by now
            const float Life = 0.85f, Gravity = 700f;
            int n = LiteLevel.On ? 20 : 36;
            RectTransform layer = ShowUi.Rect("Cheer", _canvasRt);
            ShowUi.Stretch(layer);
            CanvasGroup group = layer.gameObject.AddComponent<CanvasGroup>(); group.blocksRaycasts = false; group.interactable = false;
            float left = -300f, right = 300f, top = -40f;
            if (_dialog.gameObject.activeSelf)
            {
                _dialog.GetWorldCorners(s_Corners);
                Vector3 a = layer.InverseTransformPoint(s_Corners[1]), c = layer.InverseTransformPoint(s_Corners[2]);
                left = a.x; right = c.x; top = a.y;
            }
            layer.SetAsLastSibling();
            if (_fade != null) _fade.SetAsLastSibling();
            Color[] colours = { new Color(1f, 0.74f, 0.10f), new Color(0.95f, 0.30f, 0.28f), new Color(0.20f, 0.45f, 0.95f), new Color(0.20f, 0.72f, 0.35f), new Color(0.93f, 0.35f, 0.68f) };
            var bits = new RectTransform[n]; var vx = new float[n]; var vy = new float[n]; var spin = new float[n];
            var rng = new System.Random(31);
            for (int i = 0; i < n; i++)
            {
                RectTransform b = ShowUi.Rect("Bit", layer);
                float w = 15f + (float)rng.NextDouble() * 9f, at = (i + 0.5f) / n;
                ShowUi.Place(b, new Vector2(.5f, .5f), new Vector2(w, w * 0.6f), new Vector2(Mathf.Lerp(left, right, at), top + w));
                var img = b.gameObject.AddComponent<UnityEngine.UI.Image>(); img.color = colours[i % colours.Length]; img.raycastTarget = false;
                b.localRotation = Quaternion.Euler(0, 0, (float)rng.NextDouble() * 360f);
                bits[i] = b;
                vx[i] = (at - 0.5f) * 260f + (float)(rng.NextDouble() - 0.5) * 120f; vy[i] = 260f + (float)rng.NextDouble() * 280f; spin[i] = (float)(rng.NextDouble() - 0.5) * 700f;
            }

            float t = 0f;
            while (t < Life)
            {
                t += Time.unscaledDeltaTime;
                float dt = Time.unscaledDeltaTime;
                group.alpha = Mathf.Clamp01((Life - t) / 0.25f);
                for (int i = 0; i < n; i++)
                {
                    if (!bits[i].gameObject.activeSelf) continue;
                    vy[i] -= Gravity * dt;
                    bits[i].anchoredPosition += new Vector2(vx[i], vy[i]) * dt;
                    bits[i].Rotate(0, 0, spin[i] * dt);
                    if (vy[i] < 0f && bits[i].anchoredPosition.y < top + 12f) bits[i].gameObject.SetActive(false);
                }
                yield return null;
            }
            Destroy(layer.gameObject);
        }

        // ---------- the tour bus and the unlock confetti (phase 8.3) ----------

        RectTransform _travel, _bus, _wheelA, _wheelB;
        const float BusW = 360f, BusH = 130f, BusY = -210f;

        /// <summary>
        /// The travel moment: the card says where the bus is going, and a small tour bus drives across the screen under it (it parks in the middle under reduce motion).
        /// <see cref="TravelProgress"/> moves it; <see cref="HideTravel"/> clears it.
        /// </summary>
        public void ShowTravel(string who, string line, string sub)
        {
            if (_travel == null) BuildTravel();
            OpenDialog(who, line, sub, null, null, true);
            _travel.gameObject.SetActive(true);
            TravelProgress(0f);
            _travel.SetAsLastSibling();
            _dialog.SetAsLastSibling();   // above the fade, which dims the street behind
        }

        public void HideTravel()
        {
            if (_travel != null) _travel.gameObject.SetActive(false);
        }

        /// <summary>Puts the bus at 0 (off the left edge) to 1 (off the right edge); it keeps a little bounce on the road. Parked in the middle under reduce motion.</summary>
        public void TravelProgress(float t)
        {
            if (_bus == null) return;
            bool still = GameSettings.ReducedMotion;
            float half = _canvasRt.rect.width / 2f + BusW * 0.7f;
            float k = Mathf.Clamp01(t);
            float x = still ? 0f : Mathf.Lerp(-half, half, Mathf.SmoothStep(0f, 1f, k) * 0.5f + k * 0.5f);
            float bob = still ? 0f : Mathf.Sin(t * 60f) * 2.5f;
            _bus.anchoredPosition = new Vector2(x, BusY + bob);
            if (!still)
            {
                float spin = -t * 1600f;
                _wheelA.localRotation = Quaternion.Euler(0, 0, spin);
                _wheelB.localRotation = Quaternion.Euler(0, 0, spin);
            }
        }

        void BuildTravel()
        {
            _travel = ShowUi.Rect("Travel", _canvasRt);
            ShowUi.Stretch(_travel);
            // the road: an ink strip with white dashes
            RectTransform road = ShowUi.Rect("Road", _travel);
            ShowUi.Place(road, new Vector2(.5f, .5f), new Vector2(4000f, 22f), new Vector2(0, BusY - BusH / 2f - 8f));
            ShowUi.Panel(road, ColorRole.Ink).raycastTarget = false;
            for (int i = -20; i <= 20; i++)
            {
                RectTransform dash = ShowUi.Rect("Dash", road);
                ShowUi.Place(dash, new Vector2(.5f, .5f), new Vector2(46f, 5f), new Vector2(i * 120f, 0));
                ShowUi.Panel(dash, ColorRole.OnInk).raycastTarget = false;
            }
            // the bus: ink outline, pink body, four windows, a blue stripe with its name, two wheels
            _bus = ShowUi.Rect("Bus", _travel);
            ShowUi.Place(_bus, new Vector2(.5f, .5f), new Vector2(BusW, BusH), new Vector2(0, BusY));
            ShowUi.Panel(_bus, ColorRole.Ink).raycastTarget = false;
            RectTransform body = ShowUi.Rect("Body", _bus);
            ShowUi.Stretch(body, 4f);
            ShowUi.Panel(body, ColorRole.PaperDeep).raycastTarget = false;
            for (int i = 0; i < 4; i++)
            {
                RectTransform w = ShowUi.Rect("Window" + (i + 1), _bus);
                ShowUi.Place(w, new Vector2(0f, 1f), new Vector2(64f, 42f), new Vector2(18f + i * 80f + 32f, -14f - 21f));
                Box(w, 3f);
            }
            RectTransform stripe = ShowUi.Rect("Stripe", _bus);
            stripe.anchorMin = new Vector2(0f, 0f); stripe.anchorMax = new Vector2(1f, 0f); stripe.pivot = new Vector2(.5f, 0f);
            stripe.offsetMin = new Vector2(4f, 26f); stripe.offsetMax = new Vector2(-4f, 56f);
            ShowUi.Panel(stripe, ColorRole.Accent2).raycastTarget = false;
            TMP_Text name = ShowUi.Label(stripe, "Text", "natalia" + (char)0x2019 + "s world tour", 20f, FontRole.BodyBold, ColorRole.OnInk);
            name.textWrappingMode = TextWrappingModes.NoWrap;
            _wheelA = Wheel(-BusW / 2f + 78f);
            _wheelB = Wheel(BusW / 2f - 78f);
            _travel.gameObject.SetActive(false);
        }

        /// <summary>One wheel (an ink tire with a card hub); returns its spoke, which is what turns.</summary>
        RectTransform Wheel(float x)
        {
            RectTransform tire = ShowUi.Rect("Wheel", _bus);
            ShowUi.Place(tire, new Vector2(.5f, 0f), new Vector2(46f, 46f), new Vector2(x, 2f));
            ShowUi.Panel(tire, ColorRole.Ink).raycastTarget = false;
            RectTransform hub = ShowUi.Rect("Hub", tire);
            ShowUi.Place(hub, new Vector2(.5f, .5f), new Vector2(20f, 20f), Vector2.zero);
            ShowUi.Panel(hub, ColorRole.Card).raycastTarget = false;
            RectTransform spoke = ShowUi.Rect("Spoke", hub);
            ShowUi.Place(spoke, new Vector2(.5f, .5f), new Vector2(14f, 4f), Vector2.zero);
            ShowUi.Panel(spoke, ColorRole.Ink).raycastTarget = false;
            return spoke;
        }

        /// <summary>The unlock card gets a pop (a quick overshoot) and a shower of confetti. Under reduce motion: neither, the card just shows.</summary>
        public void Celebrate()
        {
            if (GameSettings.ReducedMotion || !DialogOpen) return;
            StartCoroutine(PopDialog());
            StartCoroutine(Confetti());
        }

        /// <summary>
        /// ART-A: feedback for an answer, called from the answer's own click (before or after the next card opens). Right: a small burst of confetti flies from the button just pressed.
        /// Wrong: the new card gives a short shake, no red. Nothing under reduce motion; a handful of rects, no per-frame allocation.
        /// </summary>
        /// <summary>BAKE22: the button that takes the focus on the card just opened (the first otherwise): the one Enter and E press.</summary>
        public void FocusButton(int i) { if (_buttons.Count > 0) _focus = Mathf.Clamp(i, 0, _buttons.Count - 1); }

        public void Cheer(bool right)
        {
            bool sides = CheerSides; CheerSides = false;   // POL33
            WorldTour.Game.Audio.Snd.Answer(right);   // SND1
            if (right) LifeRoster.Happy();   // LIFE1: a small happy move (the director checks reduce motion)
            if (GameSettings.ReducedMotion || _canvasRt == null) return;
            if (right && sides && CardSideCheer.On) { StartCoroutine(CardSideCheer.Run(_dialog, _canvasRt, _fade)); return; }   // POL33
            if (right && CheerAboveCard) { StartCoroutine(CheerTop()); return; }   // ART-G
            if (right) StartCoroutine(CheerRight(Time.frameCount - _pressFrame <= 2 ? _pressLocal : new Vector2(0f, -60f)));
            else StartCoroutine(CheerWrong());
        }

        IEnumerator CheerRight(Vector2 at)
        {
            const int N = 32; const float Life = 1.15f, Gravity = 900f;
            ColorRole[] roles = { ColorRole.PaperDeep, ColorRole.Accent, ColorRole.Accent2, ColorRole.Card, ColorRole.Ink };
            RectTransform layer = ShowUi.Rect("Cheer", _canvasRt);
            ShowUi.Stretch(layer);
            var bits = new RectTransform[N]; var vx = new float[N]; var vy = new float[N]; var spin = new float[N];
            var rng = new System.Random(31);
            for (int i = 0; i < N; i++)
            {
                RectTransform b = ShowUi.Rect("Bit", layer);
                float w = 9f + (float)rng.NextDouble() * 9f;
                ShowUi.Place(b, new Vector2(.5f, .5f), new Vector2(w, w * 0.55f), at);
                ShowUi.Panel(b, roles[i % roles.Length]).raycastTarget = false;
                b.localRotation = Quaternion.Euler(0, 0, (float)rng.NextDouble() * 360f);
                bits[i] = b;
                float ang = (0.15f + 0.7f * (float)rng.NextDouble()) * Mathf.PI, sp = 330f + (float)rng.NextDouble() * 330f;
                vx[i] = Mathf.Cos(ang) * sp * (rng.NextDouble() < 0.5 ? -1f : 1f); vy[i] = Mathf.Sin(ang) * sp; spin[i] = (float)(rng.NextDouble() - 0.5) * 700f;
            }
            layer.SetAsLastSibling();
            if (_fade != null) _fade.SetAsLastSibling();
            float t = 0f;
            while (t < Life)
            {
                t += Time.unscaledDeltaTime;
                float dt = Time.unscaledDeltaTime;
                for (int i = 0; i < N; i++)
                {
                    vy[i] -= Gravity * dt;
                    bits[i].anchoredPosition += new Vector2(vx[i], vy[i]) * dt;
                    bits[i].Rotate(0, 0, spin[i] * dt);
                }
                yield return null;
            }
            Destroy(layer.gameObject);
        }

        IEnumerator CheerWrong()
        {
            yield return null;   // the next card is up by now
            if (!DialogOpen) yield break;
            int frame = _openedFrame; Vector2 home = _dialog.anchoredPosition; float t = 0f;
            while (t < 0.22f && DialogOpen && frame == _openedFrame)
            {
                t += Time.unscaledDeltaTime;
                _dialog.anchoredPosition = home + new Vector2(CardLayout.ShakeX(t, 0.22f, 9f), 0f);
                yield return null;
            }
            if (DialogOpen && frame == _openedFrame) _dialog.anchoredPosition = home;
        }

        IEnumerator PopDialog()
        {
            float t = 0f;
            while (t < 0.35f)
            {
                t += Time.unscaledDeltaTime;
                float e = Mathf.Clamp01(t / 0.35f);
                float s = 0.82f + 0.18f * (1f + 2.2f * Mathf.Pow(e - 1f, 3f) + 1.2f * Mathf.Pow(e - 1f, 2f));
                _dialog.localScale = new Vector3(s * _fitScale, s * _fitScale, 1f);
                yield return null;
            }
            _dialog.localScale = new Vector3(_fitScale, _fitScale, 1f);
        }

        IEnumerator Confetti()
        {
            ColorRole[] roles = { ColorRole.PaperDeep, ColorRole.Accent, ColorRole.Accent2, ColorRole.Card, ColorRole.Ink };
            RectTransform layer = ShowUi.Rect("Confetti", _canvasRt);
            ShowUi.Stretch(layer);
            var bits = new List<RectTransform>();
            var vel = new List<Vector3>();
            Rect r = _canvasRt.rect;
            var rng = new System.Random(77);
            for (int i = 0; i < 46; i++)
            {
                RectTransform b = ShowUi.Rect("Bit", layer);
                float w = 10f + (float)rng.NextDouble() * 10f;
                ShowUi.Place(b, new Vector2(.5f, .5f), new Vector2(w, w * 0.55f), new Vector2(Mathf.Lerp(r.xMin + 60f, r.xMax - 60f, (float)rng.NextDouble()), r.yMax + 20f + (float)rng.NextDouble() * 120f));
                ShowUi.Panel(b, roles[i % roles.Length]).raycastTarget = false;
                b.localRotation = Quaternion.Euler(0, 0, (float)rng.NextDouble() * 360f);
                bits.Add(b);
                vel.Add(new Vector3((float)(rng.NextDouble() - 0.5) * 120f, -(380f + (float)rng.NextDouble() * 320f), (float)(rng.NextDouble() - 0.5) * 540f));
            }
            layer.SetAsLastSibling();
            _dialog.SetAsLastSibling();
            _fade.SetAsLastSibling();
            float t = 0f;
            while (t < 1.9f)
            {
                t += Time.unscaledDeltaTime;
                for (int i = 0; i < bits.Count; i++)
                {
                    Vector3 v = vel[i];
                    bits[i].anchoredPosition += new Vector2(v.x, v.y) * Time.unscaledDeltaTime;
                    bits[i].Rotate(0, 0, v.z * Time.unscaledDeltaTime);
                }
                yield return null;
            }
            Destroy(layer.gameObject);
        }

        // ---------- the fade ----------

        public void FadeTo(float alpha, float seconds)
        {
            if (_fadeRoutine != null) StopCoroutine(_fadeRoutine);
            _fadeRoutine = StartCoroutine(FadeRoutine(alpha, seconds));
        }

        IEnumerator FadeRoutine(float alpha, float seconds)
        {
            _fade.gameObject.SetActive(true);
            _fade.SetAsLastSibling();
            _fadeImage.raycastTarget = alpha > 0.01f;
            float a0 = _fadeImage.color.a, t = 0f;
            while (t < seconds)
            {
                t += Time.unscaledDeltaTime;
                Color c = _fadeImage.color; c.a = Mathf.Lerp(a0, alpha, Mathf.Clamp01(t / Mathf.Max(0.0001f, seconds))); _fadeImage.color = c;
                yield return null;
            }
            Color e = _fadeImage.color; e.a = alpha; _fadeImage.color = e;
            if (alpha <= 0.01f) { _fade.gameObject.SetActive(false); _fadeImage.raycastTarget = false; }
            _fadeRoutine = null;
        }

        // ---------- helpers ----------

        /// <summary>An ink outline with a card face: an ink rounded rect with a card one inset by the border width.</summary>
        static void Box(RectTransform rt, float border, Color? edge = null)
        {
            if (Ui12.On) { Ui12.Card(rt, edge ?? Ui12.EdgeCoral, 16f, 2f); return; }   // UI12: cream, rounded, a thin coloured edge
            ShowUi.Panel(rt, ColorRole.Ink).raycastTarget = false;
            RectTransform face = ShowUi.Rect("Face", rt);
            ShowUi.Stretch(face, border);
            ShowUi.Panel(face, ColorRole.Card).raycastTarget = false;
        }

        /// <summary>Canvas-local position for a screen point plus an offset, kept inside the canvas for a box of this size.</summary>
        Vector2 ToLocal(Vector2 screenPoint, Vector2 offset, Vector2 size)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRt, screenPoint, null, out Vector2 local);
            Vector2 p = local + offset;
            Rect r = _canvasRt.rect;
            float mx = Mathf.Max(0f, r.width / 2f - size.x / 2f - 16f), my = Mathf.Max(0f, r.height / 2f - size.y / 2f - 16f);
            p.x = Mathf.Clamp(p.x, -mx, mx);
            p.y = Mathf.Clamp(p.y, -my, my);
            return p;
        }

        /// <summary>True when the pointer is over a button or the open panel (a click there must not walk her).</summary>
        public bool PointerOverUi()
        {
            if (PanelOpen || DialogOpen) return true;
            return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        }

        static readonly List<RaycastResult> s_Hits = new List<RaycastResult>();
        /// <summary>The click-position version: a mouse click asks the event system as before; a finger tap (Stage 21) is tested by a ray cast at its own position, since the mouse pointer says nothing about it.</summary>
        public bool PointerOverUi(Vector2 screenPos)
        {
            if (!TouchInput.CurrentIsTouch) return PointerOverUi();
            if (PanelOpen || DialogOpen) return true;
            if (EventSystem.current == null) return false;
            s_Hits.Clear();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = screenPos }, s_Hits);
            return s_Hits.Count > 0;
        }
    }

    /// <summary>
    /// Phase 8.3 look fix: in the docked panel the card ends where its content ends (the old card ran to the bottom of the screen with an empty pink slab
    /// under the keypad), so more of the world shows. It measures the lowest visible graphic of the open screen and eases the card's height to it. Anywhere
    /// else (the full-size panel, the shop whose content fills the panel) the card is the whole panel, as before.
    /// </summary>
    sealed class PanelCardFit : MonoBehaviour
    {
        const float Pad = 22f, MinHeight = 340f, FullBleed = 0.9f, Rate = 12f;
        WorldUi _ui;
        RectTransform _card, _screens, _root;
        readonly List<Graphic> _graphics = new List<Graphic>();
        readonly Vector3[] _corners = new Vector3[4];
        float _height;
        int _frames;
        bool _full = true;

        public void Init(WorldUi ui, RectTransform card, RectTransform screens)
        {
            _ui = ui; _card = card; _screens = screens; _root = (RectTransform)transform;
        }

        void OnEnable() { _frames = 0; _height = -1f; }

        void LateUpdate()
        {
            if (_ui == null) return;
            if (!_ui.PanelCompact)
            {
                if (!_full) { ShowUi.Stretch(_card); _full = true; }
                return;
            }
            float full = _root.rect.height;
            float target = Measure(full);
            _frames++;
            if (_height < 0f || _frames < 3) _height = target;
            else _height = Mathf.Lerp(_height, target, 1f - Mathf.Exp(-Rate * Time.unscaledDeltaTime));
            _full = false;
            _card.anchorMin = new Vector2(0f, 1f); _card.anchorMax = new Vector2(1f, 1f);
            _card.pivot = new Vector2(.5f, 1f);
            _card.sizeDelta = new Vector2(0f, Mathf.Min(full, _height));
            _card.anchoredPosition = Vector2.zero;
        }

        /// <summary>The card height that holds everything visible in the screens, plus padding; the whole panel when something reaches its foot.</summary>
        float Measure(float full)
        {
            float low = float.MaxValue;
            _screens.GetComponentsInChildren(false, _graphics);
            for (int i = 0; i < _graphics.Count; i++)
            {
                Graphic g = _graphics[i];
                if (g == null || !g.isActiveAndEnabled || g.color.a < 0.02f || g.canvasRenderer.cull || g.canvasRenderer.GetInheritedAlpha() < 0.02f) continue;
                var tmp = g as TMP_Text;
                if (tmp != null && string.IsNullOrEmpty(tmp.text)) continue;
                g.rectTransform.GetWorldCorners(_corners);
                float y0 = float.MaxValue, y1 = float.MinValue;
                for (int c = 0; c < 4; c++)
                {
                    float y = _root.InverseTransformPoint(_corners[c]).y;
                    if (y < y0) y0 = y;
                    if (y > y1) y1 = y;
                }
                if (y1 - y0 > full * FullBleed) continue;   // a full-bleed backdrop is not content
                if (y0 < low) low = y0;
            }
            if (low == float.MaxValue) return full;
            float top = _root.rect.yMax;
            float h = top - low + Pad;
            return h > full - 30f ? full : Mathf.Max(MinHeight, h);
        }
    }
}
