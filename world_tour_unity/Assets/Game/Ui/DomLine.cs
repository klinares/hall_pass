using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace WorldTour.Game.Ui
{
    /// <summary>The page side of <see cref="DomLine"/> (Plugins/WebGL/writingbox.jslib, the notebook's writing-box overlay). Tests put a fake here.</summary>
    public interface IDomLines
    {
        bool Available { get; }
        void Show(int id, string text, string placeholder, string ink, bool centred, int weight, float spacingEm, int maxChars);
        void Place(int id, float x, float y, float w, float h, float padX, float fontPx);
        void Visible(int id, bool on);
        int Version(int id);
        string Text(int id);
        void Set(int id, string text);
        bool TakeEnter(int id);
        bool Focused(int id);
        void Select(int id);
        void Blur(int id);
        void Remove(int id);
    }

    /// <summary>
    /// Stage 21 box 4: typed answers on a touch tablet. iPad Safari raises its keyboard only when the finger lands on a real page input, so each one-line box of the game
    /// gets a browser &lt;input&gt; laid exactly over it, there the whole time the box can be typed in (the same overlay as the notebook's writing box, same jslib).
    /// The game's TMP field stays underneath as the record: it takes the input's text (through the field's own character filter) and Enter / Go raises
    /// <see cref="Entered"/>. Only with the touch flag (<see cref="TouchWords.Touch"/>); without it <see cref="Attach"/> returns null and nothing changes.
    /// The input is taken away when the field locks or goes, and hidden while something is drawn over the field (the turn-your-iPad card, another panel).
    /// </summary>
    public sealed class DomLine : MonoBehaviour
    {
        /// <summary>The TMP text areas' left and right inset, in canvas units.</summary>
        public const float PadUnits = 14f;

        public static IDomLines Bridge = new PageDomLines();

        static int s_Next;
        static readonly List<RaycastResult> s_Hits = new List<RaycastResult>();

        TMP_InputField _field;
        CanvasGroup _area;
        int _id, _ver;
        string _known = "";
        bool _centred, _shown, _focused;
        int _weight;
        float _spacing;

        /// <summary>Enter / Go on the keyboard; the field already holds the text.</summary>
        public event Action Entered;
        /// <summary>The page input took or lost the focus.</summary>
        public event Action<bool> FocusChanged;

        /// <summary>True while a page input exists for this field.</summary>
        public bool Live { get { return _id != 0; } }
        public int Id { get { return _id; } }
        public bool Focused { get { return _id != 0 && Bridge.Focused(_id); } }

        public static bool Wanted { get { return TouchWords.Touch && Bridge != null && Bridge.Available; } }

        public static DomLine Attach(TMP_InputField field, bool centred, int weight, float spacingEm)
        {
            if (field == null || !Wanted) return null;
            var d = field.gameObject.AddComponent<DomLine>();
            d._field = field;
            d._centred = centred;
            d._weight = weight;
            d._spacing = spacingEm;
            return d;
        }

        /// <summary>The text as the game's own box would have taken it: every character through the field's filter, then the length cap.</summary>
        public static string Clean(string raw, TMP_InputField.OnValidateInput filter, int limit)
        {
            if (string.IsNullOrEmpty(raw)) return "";
            var sb = new StringBuilder(raw.Length);
            foreach (char c in raw)
            {
                char k = filter != null ? filter(sb.ToString(), sb.Length, c) : c;
                if (k == '\0' || k == '\r' || k == '\n' || k == '\t') continue;
                sb.Append(k);
                if (limit > 0 && sb.Length >= limit) break;
            }
            return sb.ToString();
        }

        /// <summary>One frame: make, sync, show or hide, take Enter, place. Public for the edit-mode tests.</summary>
        public void Tick()
        {
            if (_field == null) return;
            if (!_field.interactable) { Release(); return; }
            if (_id == 0) Make();

            int v = Bridge.Version(_id);
            if (v != _ver)
            {
                _ver = v;
                string raw = Bridge.Text(_id);
                string clean = Clean(raw, _field.onValidateInput, _field.characterLimit);
                if (clean != raw) Bridge.Set(_id, clean);
                _known = clean;
                if (_field.text != clean) _field.text = clean;
            }
            else if (_field.text != _known)
            {
                _known = _field.text;
                Bridge.Set(_id, _known);
            }

            bool want = !Covered(transform as RectTransform);
            if (want != _shown)
            {
                _shown = want;
                Bridge.Visible(_id, want);
                if (_area != null) _area.alpha = want ? 0f : 1f;
            }

            bool f = Bridge.Focused(_id);
            if (f != _focused) { _focused = f; FocusChanged?.Invoke(f); }
            if (Bridge.TakeEnter(_id)) Entered?.Invoke();
            if (_id != 0 && _shown) Place();
        }

        void Make()
        {
            _id = ++s_Next;
            RectTransform area = _field.textViewport;
            if (area != null)
            {
                _area = area.GetComponent<CanvasGroup>();
                if (_area == null) _area = area.gameObject.AddComponent<CanvasGroup>();
                _area.alpha = 0f;
            }
            var ph = _field.placeholder as TMP_Text;
            Color ink = _field.textComponent != null ? _field.textComponent.color : Color.black;
            _known = _field.text ?? "";
            Bridge.Show(_id, _known, ph != null ? ph.text : "", "#" + ColorUtility.ToHtmlStringRGB(ink), _centred, _weight, _spacing, _field.characterLimit);
            _ver = Bridge.Version(_id);
            _shown = true;
        }

        /// <summary>Takes the page input away (which closes the keyboard) and shows the game's own text again.</summary>
        public void Release()
        {
            if (_id == 0) return;
            int id = _id;
            if (_field != null && Bridge.Version(id) != _ver)
            {
                string clean = Clean(Bridge.Text(id), _field.onValidateInput, _field.characterLimit);
                _field.SetTextWithoutNotify(clean);
            }
            _id = 0;
            Bridge.Remove(id);
            if (_area != null) _area.alpha = 1f;
            _shown = false;
            if (_focused) { _focused = false; FocusChanged?.Invoke(false); }
        }

        public void SelectAll() { if (_id != 0) Bridge.Select(_id); }
        public void Blur() { if (_id != 0) Bridge.Blur(_id); }

        void Place()
        {
            var face = transform as RectTransform;
            if (face == null || face.rect.height <= 0f) return;
            var c = new Vector3[4];
            face.GetWorldCorners(c);
            Canvas canvas = GetComponentInParent<Canvas>();
            Camera cam = canvas != null && canvas.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.rootCanvas.worldCamera : null;
            Vector2 a = RectTransformUtility.WorldToScreenPoint(cam, c[0]), b = RectTransformUtility.WorldToScreenPoint(cam, c[2]);
            float perUnit = (b.y - a.y) / face.rect.height;
            float font = _field.textComponent != null ? _field.textComponent.fontSize : 24f;
            Bridge.Place(_id, a.x, Screen.height - b.y, b.x - a.x, b.y - a.y, PadUnits * perUnit, font * perUnit);
        }

        /// <summary>True when the box is faded out or something that takes taps is drawn over its middle: a page input there would sit on top of it.</summary>
        public static bool Covered(RectTransform box)
        {
            if (box == null) return false;
            for (Transform t = box; t != null; t = t.parent)
            {
                var g = t.GetComponent<CanvasGroup>();
                if (g != null && g.alpha < 0.05f) return true;
            }
            EventSystem es = EventSystem.current;
            if (es == null) return false;
            var c = new Vector3[4];
            box.GetWorldCorners(c);
            Canvas canvas = box.GetComponentInParent<Canvas>();
            Camera cam = canvas != null && canvas.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.rootCanvas.worldCamera : null;
            var data = new PointerEventData(es) { position = RectTransformUtility.WorldToScreenPoint(cam, (c[0] + c[2]) * 0.5f) };
            s_Hits.Clear();
            es.RaycastAll(data, s_Hits);
            return s_Hits.Count > 0 && s_Hits[0].gameObject != null && !s_Hits[0].gameObject.transform.IsChildOf(box);
        }

        void LateUpdate() { Tick(); }
        void OnDisable() { Release(); }
        void OnDestroy() { Release(); }
    }

    /// <summary>The real page: writingbox.jslib in a WebGL player, nothing elsewhere. While an input has the focus the game stops capturing the page's keyboard, so her keys never walk her.</summary>
    public sealed class PageDomLines : IDomLines
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        public delegate void FocusCallback(int focused);
        [DllImport("__Internal")] static extern int WT_LineInit(FocusCallback cb);
        [DllImport("__Internal")] static extern void WT_LineShow(int id, string text, string placeholder, string ink, int centred, int weight, float spacingEm, int maxChars);
        [DllImport("__Internal")] static extern void WT_LinePlace(int id, float x, float y, float w, float h, float padX, float fontPx);
        [DllImport("__Internal")] static extern void WT_LineVisible(int id, int on);
        [DllImport("__Internal")] static extern int WT_LineVersion(int id);
        [DllImport("__Internal")] static extern string WT_LineText(int id);
        [DllImport("__Internal")] static extern void WT_LineSet(int id, string text);
        [DllImport("__Internal")] static extern int WT_LineTakeEnter(int id);
        [DllImport("__Internal")] static extern int WT_LineFocused(int id);
        [DllImport("__Internal")] static extern void WT_LineSelect(int id);
        [DllImport("__Internal")] static extern void WT_LineBlur(int id);
        [DllImport("__Internal")] static extern void WT_LineRemove(int id);

        static int s_Init;

        [AOT.MonoPInvokeCallback(typeof(FocusCallback))]
        static void OnFocus(int focused)
        {
            WebGLInput.captureAllKeyboardInput = focused == 0;
            Keyboard k = Keyboard.current;
            if (k != null) InputSystem.ResetDevice(k);
            Debug.Log("WT_DOMLINE focus=" + (focused != 0 ? "box" : "game"));
        }

        public bool Available
        {
            get
            {
                if (s_Init == 0)
                {
                    try { s_Init = WT_LineInit(OnFocus) == 1 ? 1 : -1; }
                    catch (Exception e) { Debug.LogWarning("[typing] page input: " + e.Message); s_Init = -1; }
                }
                return s_Init == 1;
            }
        }

        public void Show(int id, string text, string placeholder, string ink, bool centred, int weight, float spacingEm, int maxChars) { WT_LineShow(id, text ?? "", placeholder ?? "", ink ?? "", centred ? 1 : 0, weight, spacingEm, maxChars); }
        public void Place(int id, float x, float y, float w, float h, float padX, float fontPx) { WT_LinePlace(id, x, y, w, h, padX, fontPx); }
        public void Visible(int id, bool on) { WT_LineVisible(id, on ? 1 : 0); }
        public int Version(int id) { return WT_LineVersion(id); }
        public string Text(int id) { return WT_LineText(id) ?? ""; }
        public void Set(int id, string text) { WT_LineSet(id, text ?? ""); }
        public bool TakeEnter(int id) { return WT_LineTakeEnter(id) == 1; }
        public bool Focused(int id) { return WT_LineFocused(id) == 1; }
        public void Select(int id) { WT_LineSelect(id); }
        public void Blur(int id) { WT_LineBlur(id); }
        public void Remove(int id) { WT_LineRemove(id); }
#else
        public bool Available { get { return false; } }
        public void Show(int id, string text, string placeholder, string ink, bool centred, int weight, float spacingEm, int maxChars) { }
        public void Place(int id, float x, float y, float w, float h, float padX, float fontPx) { }
        public void Visible(int id, bool on) { }
        public int Version(int id) { return 0; }
        public string Text(int id) { return ""; }
        public void Set(int id, string text) { }
        public bool TakeEnter(int id) { return false; }
        public bool Focused(int id) { return false; }
        public void Select(int id) { }
        public void Blur(int id) { }
        public void Remove(int id) { }
#endif
    }
}
