using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.InteropServices;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using WorldTour.Core.Progress;
using WorldTour.Core.Writing;
using WorldTour.Game;
using WorldTour.Game.Data;
using WorldTour.Game.Save;
using WorldTour.Game.Show;
using WorldTour.Game.Audio;
using WorldTour.Game.Ui;

namespace WorldTour.World.Gameplay
{
    /// <summary>
    /// Phase 11C: the songwriter's notebook screen. A paper card over the world (its own canvas above the world UI) in the question panel's look:
    /// pick a prompt, plan (three questions, optional notes), write in a large text box (autosaved every few seconds, word count against the
    /// target), tick the self-check, finish (coins once per prompt per day, by <see cref="WritingRules"/>), and page through her notebook with
    /// "print or save as a page" and the parent star. Labels are lowercase; prompts and her writing are shown exactly as written.
    /// Opened and closed by <see cref="NotebookDesk"/>, which pauses the world meanwhile (WorldGame.BeginCard: the walking keys do nothing).
    /// Log lines: WT_NOTE_VIEW, WT_NOTE_AUTOSAVE, WT_NOTE_FINISH, WT_NOTE_STAR, WT_NOTE_TEAR, WT_NOTE_PRINT, WT_NOTE_FULL.
    /// </summary>
    public sealed class NotebookScreen : MonoBehaviour
    {
        public const float AutosaveSeconds = 3f;
        const float CardW = 1200f, CardH = 700f, Pad = 28f;

        public enum View { Pick, Plan, Write, Check, Done, Pages, Star, Tear }

        public View Current { get; private set; }
        public bool Open { get { return _canvas != null && _canvas.gameObject.activeSelf; } }
        public NotebookData Notebook { get { return _nb; } }
        public NotebookPiece Piece { get { return _piece; } }
        public int PageIndex { get { return _page; } }
        public WritingLoad Prompts { get { return _prompts; } }
        public FinishOutcome LastOutcome { get; private set; }
        public int SaveCount { get; private set; }
        /// <summary>Raised when she closes the notebook.</summary>
        public event Action Closed;

        StickerButton _buttonPrefab;
        Canvas _canvas;
        RectTransform _card, _body;
        TMP_Text _heading, _coins;
        RectTransform _close;
        readonly Dictionary<string, RectTransform> _controls = new Dictionary<string, RectTransform>();
        readonly List<Selectable> _tabOrder = new List<Selectable>();

        WritingLoad _prompts = new WritingLoad();
        NotebookData _nb = new NotebookData();
        NotebookPiece _piece;
        WritingPrompt _prompt;
        string _kindFilter = "";
        int _page;

        // the write view
        TMP_InputField _text;
        TMP_Text _count, _saved, _roomLine;
        string _lastText = "";
        bool _dirty;
        float _lastSave;
        int _othersStored;
        TMP_InputField[] _planInputs;
        TMP_InputField _noteInput;

        // 11D: the browser's text box over the writing box (subjects_config.json WRITING_HTML_BOX), see NotebookTextBox
        bool _html;
        int _htmlVer = -1;
        string _htmlKnown = "";
        bool _htmlFocused;
        Image _textRing;
        bool _htmlShown = true;

        /// <summary>True while the writing box is the browser's text box (spell check) instead of the game's own.</summary>
        public bool HtmlBox { get { return _html; } }

        // ---------- making it ----------

        public static NotebookScreen Create(StickerButton buttonPrefab)
        {
            var go = new GameObject("NotebookScreen");
            DontDestroyOnLoad(go);
            var s = go.AddComponent<NotebookScreen>();
            s._buttonPrefab = buttonPrefab;
            s.Build();
            return s;
        }

        void Build()
        {
            var cgo = new GameObject("NotebookCanvas", typeof(RectTransform));
            cgo.layer = LayerMask.NameToLayer("UI");
            cgo.transform.SetParent(transform, false);
            _canvas = cgo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 30;   // over the world canvas (10) and its cards
            var scaler = cgo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1366, 768);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            cgo.AddComponent<GraphicRaycaster>();
            var root = (RectTransform)cgo.transform;

            RectTransform dim = ShowUi.Rect("Dim", root);
            ShowUi.Stretch(dim);
            var dimImg = dim.gameObject.AddComponent<Image>();
            dimImg.color = new Color(0.07f, 0.06f, 0.12f, 0.45f);
            dimImg.raycastTarget = true;

            // the card: ink outline, accent shadow, paper face (the question panel's look)
            RectTransform shadow = ShowUi.Rect("Shadow", root);
            ShowUi.Place(shadow, new Vector2(.5f, .5f), new Vector2(CardW, CardH), new Vector2(Tokens.Shadow, -Tokens.Shadow));
            ShowUi.Panel(shadow, ColorRole.Accent);
            _card = ShowUi.Rect("Card", root);
            ShowUi.Place(_card, new Vector2(.5f, .5f), new Vector2(CardW, CardH), Vector2.zero);
            ShowUi.Panel(_card, ColorRole.Ink).raycastTarget = true;
            RectTransform face = ShowUi.Rect("Face", _card);
            ShowUi.Stretch(face, Tokens.BorderWidth);
            ShowUi.Panel(face, ColorRole.Paper);

            RectTransform head = Box(_card, "Heading", new Vector2(Pad, -Pad + 2f), new Vector2(760f, 52f));   // above the body (look fix: it overlapped the first line)
            _heading = ShowUi.Label(head, "Text", "", Tokens.Fs3, FontRole.Display, ColorRole.Ink, TextAlignmentOptions.MidlineLeft);
            RectTransform coins = Box(_card, "Coins", new Vector2(CardW - Pad - 160f - 220f - 12f, -Pad + 2f), new Vector2(220f, 52f));
            _coins = ShowUi.Label(coins, "Text", "", Tokens.Fs1, FontRole.BodyBold, ColorRole.Muted, TextAlignmentOptions.MidlineRight);
            Button(_card, "Close", "close", new Vector2(CardW - Pad - 160f, -Pad + 2f), new Vector2(160f, 52f), true, Close, register: false);
            _close = (RectTransform)_card.Find("Close");

            _body = ShowUi.Rect("Body", _card);
            _body.anchorMin = new Vector2(0, 0); _body.anchorMax = new Vector2(1, 1);
            _body.offsetMin = new Vector2(Pad, Pad); _body.offsetMax = new Vector2(-Pad, -Pad - 66f);
            _canvas.gameObject.SetActive(false);
        }

        // ---------- open and close ----------

        public void Show(WritingLoad prompts)
        {
            _prompts = prompts ?? new WritingLoad();
            _nb = NotebookJson.FromSave(Store != null ? Store.Blob : null);
            _canvas.gameObject.SetActive(true);
            Debug.Log("WT_NOTE_OPEN prompts=" + _prompts.Prompts.Count + " pages=" + _nb.Pieces.Count + " skipped=" + _prompts.SkippedIds.Count);
            Go(View.Pick);
        }

        public void Close()
        {
            if (!Open) return;
            HtmlBoxOff();
            SaveNow("close");
            ClearSelection();
            _canvas.gameObject.SetActive(false);
            Debug.Log("WT_NOTE_CLOSE");
            var h = Closed;
            if (h != null) h();
        }

        static SaveStore Store { get { return Boot.Store; } }
        static string Today() { return SaveStore.TodayIso(); }
        static long NowMs() { return DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(); }

        // ---------- views ----------

        public void Go(View v)
        {
            HtmlBoxOff();
            if (Current == View.Write && v != View.Write) SaveNow("leave");
            Current = v;
            for (int i = _body.childCount - 1; i >= 0; i--) Destroy(_body.GetChild(i).gameObject);
            _controls.Clear(); _tabOrder.Clear();
            _text = null; _count = null; _saved = null; _roomLine = null; _planInputs = null; _noteInput = null;
            ClearSelection();
            RefreshCoins();
            switch (v)
            {
                case View.Pick: BuildPick(); break;
                case View.Plan: BuildPlan(); break;
                case View.Write: BuildWrite(); break;
                case View.Check: BuildCheck(); break;
                case View.Done: BuildDone(); break;
                case View.Pages: BuildPages(); break;
                case View.Star: BuildStar(); break;
                case View.Tear: BuildTear(); break;
            }
            Debug.Log("WT_NOTE_VIEW view=" + v.ToString().ToLowerInvariant() + (_piece != null ? " piece=" + _piece.Id : "") + (v == View.Pages ? " page=" + (_page + 1) + "/" + _nb.Pieces.Count : ""));
        }

        void RefreshCoins()
        {
            long c = Store != null ? Store.Blob.Fans.Coins : 0;
            _coins.SetUi("you have " + c.ToString(CultureInfo.InvariantCulture) + " coins");
        }

        // pick a prompt
        void BuildPick()
        {
            _heading.SetUi("songwriter's notebook");
            int stored = NotebookJson.StoredChars(_nb);
            CapState cap = WritingRules.Cap(_nb, stored);
            string line = _prompts.Prompts.Count == 0 ? "no prompts today. you can still read your notebook."
                : "pick a prompt. reach the goal and tick every check for coins.";
            if (cap == CapState.Warn) line = "your notebook is almost full: " + WritingRules.PagesLeft(_nb, stored) + " pages left.";
            if (cap == CapState.Full) line = "your notebook is full. print it, then tear out old pages.";
            Label(_body, "Line", line, new Vector2(0, 0), new Vector2(CardW - 2 * Pad, 34f), Tokens.Fs2, FontRole.Body, cap == CapState.Ok ? ColorRole.Ink : ColorRole.Accent2);

            string[] tabs = { "", "opinion", "informative", "narrative", "short" };
            float x = 0f;
            foreach (string k in tabs)
            {
                string kind = k;
                float w = k.Length == 0 ? 100f : k == "informative" ? 190f : 160f;
                ShowButton b = Button(_body, "Tab_" + (k.Length == 0 ? "all" : k), k.Length == 0 ? "all" : k, new Vector2(x, -44f), new Vector2(w, 50f), _kindFilter != kind, () => { _kindFilter = kind; Go(View.Pick); });
                x += w + 10f;
            }

            RectTransform content = Scroll(_body, "List", new Vector2(0, -106f), new Vector2(CardW - 2 * Pad, 400f), 8f);
            string today = Today();
            foreach (WritingPrompt p in _prompts.Prompts)
            {
                if (_kindFilter.Length > 0 && p.Kind != _kindFilter) continue;
                WritingPrompt cp = p;
                NotebookPiece open = WritingRules.OpenPiece(_nb, p.Id);
                string status = WritingRules.PaidToday(_nb, p.Id, today) ? "  (coins earned today)" : open != null ? "  (started)" : "";
                string sub = p.Kind + " - " + p.Min + " to " + p.Max + " words - " + WritingRules.CoinsFor(p) + " coins" + status;
                bool enabled = open != null || cap != CapState.Full;
                Row(content, "Prompt_" + p.Id, p.Title, sub, 64f, enabled, () => PickPrompt(cp));
            }
            Button(_body, "Pages", "my notebook (" + _nb.Pieces.Count + (_nb.Pieces.Count == 1 ? " page)" : " pages)"), new Vector2(0, -522f), new Vector2(330f, 54f), false, () => { _page = Mathf.Max(0, _nb.Pieces.Count - 1); Go(View.Pages); });
        }

        void PickPrompt(WritingPrompt p)
        {
            _prompt = p;
            _piece = WritingRules.OpenPiece(_nb, p.Id);
            if (_piece == null)
            {
                _piece = WritingRules.Start(_nb, p, Today(), NowMs());
                if (_piece == null) { Debug.Log("WT_NOTE_FULL pages=" + _nb.Pieces.Count); Go(View.Pick); return; }
                SaveNow("start");
                Go(View.Plan);
            }
            else Go(View.Write);
        }

        // the planning step
        void BuildPlan()
        {
            _heading.text = "plan: " + _prompt.Title;   // titles keep proper nouns
            RectTransform pr = Box(_body, "Prompt", new Vector2(0, 0), new Vector2(CardW - 2 * Pad, 70f));
            TMP_Text pt = ShowUi.Label(pr, "Text", "", Tokens.Fs2, FontRole.Body, ColorRole.Ink, TextAlignmentOptions.TopLeft);
            pt.text = _prompt.Prompt;
            pt.textWrappingMode = TextWrappingModes.Normal;
            Label(_body, "Hint", "think first. jot a few words if you like.", new Vector2(0, -74f), new Vector2(CardW - 2 * Pad, 30f), Tokens.Fs1, FontRole.BodyBold, ColorRole.Muted);
            _planInputs = new TMP_InputField[3];
            for (int i = 0; i < 3; i++)
            {
                float y = -120f - i * 106f;
                RectTransform q = Box(_body, "Question" + (i + 1), new Vector2(0, y), new Vector2(CardW - 2 * Pad, 32f));
                TMP_Text qt = ShowUi.Label(q, "Text", "", Tokens.Fs2, FontRole.BodyBold, ColorRole.Ink, TextAlignmentOptions.MidlineLeft);
                qt.text = (i + 1) + ". " + (i < _prompt.Plan.Count ? _prompt.Plan[i] : "");
                int n = i;
                _planInputs[i] = Field(_body, "Note" + (i + 1), new Vector2(0, y - 38f), new Vector2(CardW - 2 * Pad, 56f), false, Tokens.Fs2, WritingRules.MaxPlanChars, "a few words (optional)", _piece.Plan[i]);
                _planInputs[i].onValueChanged.AddListener(s => { _piece.Plan[n] = WritingRules.Clean(s, WritingRules.MaxPlanChars).Replace('\n', ' '); _dirty = true; });
            }
            Button(_body, "Start", "start writing", new Vector2(0, -540f), new Vector2(260f, 54f), false, () => Go(View.Write));
            Button(_body, "Back", "back", new Vector2(280f, -540f), new Vector2(160f, 54f), true, () => Go(View.Pick));
        }

        // writing
        void BuildWrite()
        {
            _heading.text = _prompt != null ? _prompt.Title : _piece.Title;
            RectTransform pr = Box(_body, "Prompt", new Vector2(0, 0), new Vector2(CardW - 2 * Pad, 56f));
            TMP_Text pt = ShowUi.Label(pr, "Text", "", Tokens.Fs1 + 2f, FontRole.Body, ColorRole.Ink, TextAlignmentOptions.TopLeft);
            pt.text = _prompt != null ? _prompt.Prompt : "";
            pt.textWrappingMode = TextWrappingModes.Normal;

            int stored = NotebookJson.StoredChars(_nb);
            _othersStored = stored - NotebookJson.StoredChars(_piece);
            // 11D (advisor P1 17:50): the box always holds exactly what is saved. The prompt's max is a guide; the hard cap (MaxPieceChars, about
            // 1,700 words) is where the box stops taking characters, and an edit that cannot be saved is not taken (OnTextChanged)
            string shown = _piece.Text;
            _text = Field(_body, "Text", new Vector2(0, -64f), new Vector2(820f, 440f), true, 24f, WritingRules.MaxPieceChars, "start writing here...", shown);
            _lastText = shown;
            _text.onValueChanged.AddListener(OnTextChanged);

            float rx = 846f, rw = CardW - 2 * Pad - rx;
            _count = Label(_body, "Count", "", new Vector2(rx, -64f), new Vector2(rw, 70f), Tokens.Fs2 + 2f, FontRole.BodyBold, ColorRole.Ink);
            _count.textWrappingMode = TextWrappingModes.Normal;
            Label(_body, "Goal", "goal: " + Min() + " to " + Max() + " words", new Vector2(rx, -138f), new Vector2(rw, 30f), Tokens.Fs1, FontRole.Body, ColorRole.Muted);
            var notes = new List<string>();
            if (_prompt != null)
                for (int i = 0; i < 3 && i < _prompt.Plan.Count; i++)
                    if (!string.IsNullOrEmpty(_piece.Plan[i]) && _piece.Plan[i].Trim().Length > 0) notes.Add(_piece.Plan[i].Trim());
            if (notes.Count > 0)
            {
                TMP_Text pl = Label(_body, "PlanNotes", "", new Vector2(rx, -176f), new Vector2(rw, 200f), Tokens.Fs1, FontRole.Body, ColorRole.Ink);
                pl.text = "my plan:\n- " + string.Join("\n- ", notes);
                pl.textWrappingMode = TextWrappingModes.Normal;
                pl.alignment = TextAlignmentOptions.TopLeft;
            }
            _saved = Label(_body, "Saved", "", new Vector2(rx, -384f), new Vector2(rw, 28f), Tokens.Fs0 + 2f, FontRole.BodyBold, ColorRole.Muted);
            _roomLine = Label(_body, "Room", "", new Vector2(rx, -414f), new Vector2(rw, 60f), Tokens.Fs0 + 2f, FontRole.BodyBold, ColorRole.Accent2);
            _roomLine.textWrappingMode = TextWrappingModes.Normal;
            if (WritingRules.Cap(_nb, stored) == CapState.Warn) _roomLine.SetUi("your notebook is almost full.");

            Button(_body, "CheckWork", "check my work", new Vector2(0, -526f), new Vector2(260f, 54f), false, () => Go(View.Check));
            Button(_body, "Pages", "my notebook", new Vector2(280f, -526f), new Vector2(220f, 54f), true, () => { _page = _nb.Pieces.IndexOf(_piece); Go(View.Pages); });
            Button(_body, "Back", "other prompts", new Vector2(520f, -526f), new Vector2(230f, 54f), true, () => Go(View.Pick));
            UpdateCount();
            _saved.SetUi(_piece.Text.Length > 0 ? "saved" : "");
            StoreCheck sc = WritingRules.CanStore(_nb, _piece, shown, _othersStored + NotebookJson.StoredChars(_piece));
            if (sc != StoreCheck.Ok) ShowStore(sc, shown);
            if (HtmlBoxWanted()) HtmlBoxOn(shown);
            FocusText();
        }

        void FocusText()
        {
            if (_text == null) return;
            if (_html) { StartCoroutine(FocusHtmlLater()); return; }
            StartCoroutine(FocusLater(_text));
        }

        // ---------- 11D: the browser's text box (spell check) ----------

        /// <summary>subjects_config.json WRITING_HTML_BOX (default off); with ?wt_test, wt_htmlbox=1 or 0 in the address overrides it.</summary>
        static bool HtmlBoxWanted()
        {
            if (!NotebookTextBox.Available) return false;
            if (WorldGame.TestMode)
            {
                string url = Application.absoluteURL ?? "";
                if (url.IndexOf("wt_htmlbox=1", StringComparison.OrdinalIgnoreCase) >= 0) return true;
                if (url.IndexOf("wt_htmlbox=0", StringComparison.OrdinalIgnoreCase) >= 0) return false;
            }
            return DataLoader.Subjects != null && DataLoader.Subjects.Config != null && DataLoader.Subjects.Config.WritingHtmlBox;
        }

        /// <summary>The game's box stays as the record (and in the tab order) but is hidden and takes no input; the browser's box is laid over it.</summary>
        void HtmlBoxOn(string shown)
        {
            if (_text == null) return;
            _text.interactable = false;
            var hide = _text.textViewport.gameObject.AddComponent<CanvasGroup>();
            hide.alpha = 0f;
            hide.blocksRaycasts = false;
            _textRing = _text.transform.parent != null ? _text.transform.parent.GetComponent<Image>() : null;
            if (TouchWords.Touch) NotebookTextBox.Touch();   // IPAD4: no autocorrect, 16 px at least, kept above the keyboard
            _htmlShown = true;
            _html = NotebookTextBox.Show(shown, "start writing here...", "#" + ColorUtility.ToHtmlStringRGB(Theme.Color(ColorRole.Ink)), WritingRules.MaxPieceChars);
            if (!_html) { _text.interactable = true; hide.alpha = 1f; hide.blocksRaycasts = true; return; }
            _htmlKnown = shown;
            _htmlVer = NotebookTextBox.Version();
            _htmlFocused = false;
            PlaceHtmlBox();
            Debug.Log("WT_NOTE_HTMLBOX on piece=" + _piece.Id);
        }

        /// <summary>Takes in what she typed last, hides the browser's box and gives the keys back to the game (focus on the canvas).</summary>
        void HtmlBoxOff()
        {
            if (!_html) return;
            SyncHtmlBox();
            _html = false;
            NotebookTextBox.Hide();
            NotebookTextBox.ResetKeys();
            Debug.Log("WT_NOTE_HTMLBOX off");
        }

        System.Collections.IEnumerator FocusHtmlLater()
        {
            yield return null;
            if (_html && !TouchWords.Touch) NotebookTextBox.Focus(true);   // IPAD4: on a tablet her finger raises the keyboard
        }

        /// <summary>Text both ways: her typing into the game's box (which counts, autosaves and checks the caps as before), and any change the game makes back into hers.</summary>
        void SyncHtmlBox()
        {
            if (!_html || _text == null) return;
            int v = NotebookTextBox.Version();
            if (v != _htmlVer)
            {
                _htmlVer = v;
                string s = NotebookTextBox.Text();
                _htmlKnown = s;
                if (s != _text.text) _text.text = s;   // runs OnTextChanged
            }
            if (_text.text != _htmlKnown) { NotebookTextBox.Set(_text.text); _htmlKnown = _text.text; }
        }

        /// <summary>Lays the browser's box over the game's box face (inside the ink ring), with the game box's text insets as padding.</summary>
        void PlaceHtmlBox()
        {
            if (!_html || _text == null) return;
            var face = (RectTransform)_text.transform;
            var c = new Vector3[4];
            face.GetWorldCorners(c);   // an overlay canvas: corners are in screen pixels, from the bottom left
            float s = _canvas != null ? _canvas.scaleFactor : 1f;
            NotebookTextBox.Place(c[0].x, Screen.height - c[2].y, c[2].x - c[0].x, c[2].y - c[0].y, 14f * s, 10f * s, 24f * s);
        }

        void LateUpdate()
        {
            if (!_html) return;
            if (_text == null || !Open) { HtmlBoxOff(); return; }
            SyncHtmlBox();
            PlaceHtmlBox();
            if (TouchWords.Touch)
            {
                // IPAD4: the page's box sits above the canvas, so it hides while the turn-your-iPad card or another panel is drawn over the writing box
                bool show = !DomLine.Covered((RectTransform)_text.transform);
                if (show != _htmlShown) { _htmlShown = show; NotebookTextBox.Visible(show); }
            }
            bool f = NotebookTextBox.Focused();
            if (f != _htmlFocused)
            {
                _htmlFocused = f;
                if (_textRing != null) _textRing.color = Theme.Color(f ? ColorRole.Accent : ColorRole.Ink);
                if (f) ClearSelection();
            }
            int tab = NotebookTextBox.TakeTab();
            if (tab != 0) TabMove(tab);
        }

        System.Collections.IEnumerator FocusLater(TMP_InputField f)
        {
            yield return null;
            if (f == null || !f.isActiveAndEnabled) yield break;
            if (f.GetComponent<DomLine>() != null) yield break;   // IPAD4: the page input over it takes her finger
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(f.gameObject);
            f.ActivateInputField();
            yield return null;
            if (f != null && f.isFocused) f.MoveTextEnd(false);
        }

        int Min() { return _prompt != null ? _prompt.Min : WritingFile.ShortMin; }
        int Max() { return _prompt != null ? _prompt.Max : WritingFile.ShortMax; }

        void OnTextChanged(string s)
        {
            if (_text == null || _piece == null) return;
            string tidy = WritingRules.Tidy(s);   // never cut: only tabs and Windows line breaks are tidied
            if (tidy != s) _text.SetTextWithoutNotify(tidy);
            _lastText = tidy;
            StoreCheck c = WritingRules.CanStore(_nb, _piece, tidy, _othersStored + NotebookJson.StoredChars(_piece));
            if (c == StoreCheck.PieceTooLong || c == StoreCheck.NotebookFull)
            {
                // 11D (advisor P1 17:50): an edit that cannot be saved is not taken, so the box never holds text the save does not: it goes back
                // to the last saved text (everything she had typed before this edit), and the line says why
                string keep = _piece.Text;
                _text.SetTextWithoutNotify(keep);
                _lastText = keep;
                Debug.Log("WT_NOTE_FULL why=" + c + " length=" + tidy.Length + " kept=" + keep.Length);
                ShowStore(c, keep);
                UpdateCount();
                return;
            }
            _piece.Text = tidy;
            _piece.Updated = NowMs();
            _dirty = true;
            if (_saved != null) _saved.SetUi("not saved yet");
            ShowStore(c, tidy);
            UpdateCount();
        }

        void ShowStore(StoreCheck c, string text)
        {
            if (_roomLine == null) return;
            _roomLine.SetUi(WritingRules.StoreLine(c, text.Length));
        }

        void UpdateCount()
        {
            if (_count == null) return;
            _count.SetUi(WritingRules.CountLine(WritingRules.WordCount(_lastText), _prompt));
        }

        void Update()
        {
            if (!Open) return;
            if (_dirty && Time.unscaledTime - _lastSave >= AutosaveSeconds) SaveNow("auto");
            Keyboard k = Keyboard.current;
            if (k == null) return;
            if (k.tabKey.wasPressedThisFrame) TabMove(k.shiftKey.isPressed ? -1 : 1);
            if (k.escapeKey.wasPressedThisFrame && !AnyFieldFocused()) Back();
        }

        bool AnyFieldFocused()
        {
            GameObject sel = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            if (sel == null) return false;
            var f = sel.GetComponent<TMP_InputField>();
            return f != null && f.isFocused;
        }

        void Back()
        {
            switch (Current)
            {
                case View.Pick: Close(); break;
                case View.Plan: case View.Write: case View.Done: Go(View.Pick); break;
                case View.Check: Go(View.Write); break;
                case View.Pages: Go(View.Pick); break;
                case View.Star: case View.Tear: Go(View.Pages); break;
            }
        }

        void TabMove(int dir)
        {
            // with the browser's box on, the hidden game box keeps its place in the order and stands for it
            _tabOrder.RemoveAll(s => s == null || !s.isActiveAndEnabled || (!s.interactable && !(_html && s == _text)));
            if (_tabOrder.Count == 0) return;
            GameObject cur = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            int i = _html && NotebookTextBox.Focused() ? _tabOrder.IndexOf(_text) : _tabOrder.FindIndex(s => s.gameObject == cur);
            int next = i < 0 ? (dir > 0 ? 0 : _tabOrder.Count - 1) : (i + dir + _tabOrder.Count) % _tabOrder.Count;
            Selectable s2 = _tabOrder[next];
            if (_html)
            {
                if (s2 == _text) { ClearSelection(); NotebookTextBox.Focus(false); return; }
                NotebookTextBox.Blur();
            }
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(s2.gameObject);
            var f = s2 as TMP_InputField;
            if (f != null && f.GetComponent<DomLine>() == null) f.ActivateInputField();
        }

        /// <summary>Writes the notebook into the save and saves (logs WT_NOTE_AUTOSAVE).</summary>
        public void SaveNow(string why)
        {
            if (!_dirty && why == "auto") return;
            _dirty = false;
            _lastSave = Time.unscaledTime;
            if (Store == null) return;
            NotebookJson.ToSave(Store.Blob, _nb);
            bool kept = Store.Save();
            SaveCount++;
            // 11C tester P2 and advisor P1 (17:50): "saved" only when all of her text is in the save the browser kept
            bool all = _text == null || _piece == null || WritingRules.Tidy(_text.text) == _piece.Text;
            if (_saved != null) _saved.SetUi(!all ? "not saved yet" : kept ? "saved" : "not saved: this browser won't keep it");
            Debug.Log("WT_NOTE_AUTOSAVE why=" + why + " piece=" + (_piece != null ? _piece.Id : 0) + " words=" + (_piece != null ? WritingRules.WordCount(_piece.Text) : 0)
                + " chars=" + NotebookJson.StoredChars(_nb) + " kept=" + (kept ? "true" : "false"));
        }

        // the self-check
        void BuildCheck()
        {
            _heading.SetUi("self-check");
            Label(_body, "Line", "tick each one that is true. be honest!", new Vector2(0, 0), new Vector2(CardW - 2 * Pad, 34f), Tokens.Fs2, FontRole.Body, ColorRole.Ink);
            int n = _prompt != null ? _prompt.Check.Count : 0;
            for (int i = 0; i < n; i++)
            {
                int bit = 1 << i;
                Tick(_body, "Tick" + (i + 1), _prompt.Check[i], new Vector2(0, -50f - i * 70f), (_piece.Checks & bit) != 0, on =>
                {
                    if (on) _piece.Checks |= bit; else _piece.Checks &= ~bit;
                    _dirty = true;
                });
            }
            int words = WritingRules.WordCount(_piece.Text);
            TMP_Text c = Label(_body, "Count", WritingRules.CountLine(words, _prompt), new Vector2(0, -60f - n * 70f), new Vector2(CardW - 2 * Pad, 34f), Tokens.Fs2, FontRole.BodyBold, words >= Min() ? ColorRole.Accent2 : ColorRole.Muted);
            Button(_body, "Finish", "finish", new Vector2(0, -526f), new Vector2(200f, 54f), false, DoFinish);
            Button(_body, "KeepWriting", "keep writing", new Vector2(220f, -526f), new Vector2(230f, 54f), true, () => Go(View.Write));
        }

        void DoFinish()
        {
            if (_piece == null) return;
            FinishOutcome r = WritingRules.Finish(Store != null ? Store.Blob : null, _nb, _piece, _prompt, Today(), NowMs());
            LastOutcome = r;
            _dirty = true;
            SaveNow("finish");
            if (r == FinishOutcome.Paid) { CoinChip.Notify(_piece.Coins); Sfx.Play(SfxId.Strum); }
            Debug.Log("WT_NOTE_FINISH piece=" + _piece.Id + " task=" + _piece.Task + " outcome=" + r + " coins=" + (r == FinishOutcome.Paid ? _piece.Coins : 0)
                + " words=" + _piece.Words + " total=" + (Store != null ? Store.Blob.Fans.Coins : 0));
            Go(View.Done);
        }

        void BuildDone()
        {
            _heading.text = _piece.Title;
            int coins = LastOutcome == FinishOutcome.Paid ? _piece.Coins : 0;
            Label(_body, "Line", WritingRules.FinishLine(LastOutcome, coins, _prompt), new Vector2(0, -120f), new Vector2(CardW - 2 * Pad, 50f), Tokens.Fs3, FontRole.Display, ColorRole.Ink, TextAlignmentOptions.Center);
            Label(_body, "Sub", _piece.Words + " words. it's in your notebook now.", new Vector2(0, -190f), new Vector2(CardW - 2 * Pad, 34f), Tokens.Fs2, FontRole.Body, ColorRole.Muted, TextAlignmentOptions.Center);
            float cx = (CardW - 2 * Pad) / 2f;
            Button(_body, "Pages", "my notebook", new Vector2(cx - 250f, -300f), new Vector2(240f, 54f), false, () => { _page = _nb.Pieces.IndexOf(_piece); Go(View.Pages); });
            Button(_body, "Another", "another prompt", new Vector2(cx + 10f, -300f), new Vector2(240f, 54f), true, () => Go(View.Pick));
        }

        // the notebook pages
        void BuildPages()
        {
            _heading.SetUi("my notebook");
            if (_nb.Pieces.Count == 0)
            {
                Label(_body, "Line", "no pages yet. pick a prompt to start!", new Vector2(0, -60f), new Vector2(CardW - 2 * Pad, 40f), Tokens.Fs2, FontRole.Body, ColorRole.Ink);
                Button(_body, "Back", "back", new Vector2(0, -526f), new Vector2(160f, 54f), true, () => Go(View.Pick));
                return;
            }
            _page = Mathf.Clamp(_page, 0, _nb.Pieces.Count - 1);
            NotebookPiece p = _nb.Pieces[_page];
            _piece = p;
            _prompt = _prompts.ById(p.Task);
            Label(_body, "PageNo", "page " + (_page + 1) + " of " + _nb.Pieces.Count, new Vector2(CardW - 2 * Pad - 260f, 0), new Vector2(260f, 30f), Tokens.Fs1, FontRole.BodyBold, ColorRole.Muted, TextAlignmentOptions.MidlineRight);
            RectTransform t = Box(_body, "Title", new Vector2(0, 0), new Vector2(CardW - 2 * Pad - 280f, 36f));
            TMP_Text tt = ShowUi.Label(t, "Text", "", Tokens.Fs2 + 4f, FontRole.Display, ColorRole.Ink, TextAlignmentOptions.MidlineLeft);
            tt.text = string.IsNullOrEmpty(p.Title) ? p.Task : p.Title;
            Label(_body, "Meta", NotebookPage.MetaLine(p), new Vector2(0, -38f), new Vector2(CardW - 2 * Pad, 28f), Tokens.Fs1, FontRole.Body, ColorRole.Muted);
            TMP_Text star = Label(_body, "StarLine", "", new Vector2(0, -66f), new Vector2(CardW - 2 * Pad, 30f), Tokens.Fs1, FontRole.BodyBold, ColorRole.Accent2);
            star.textWrappingMode = TextWrappingModes.Normal;
            if (p.Read) star.text = "parent star: read" + (string.IsNullOrEmpty(p.ReadDay) ? "" : " on " + NotebookPage.DateLabel(p.ReadDay)) + (string.IsNullOrEmpty(p.Note) ? "" : ". \"" + p.Note + "\"");

            RectTransform content = Scroll(_body, "Page", new Vector2(0, -102f), new Vector2(CardW - 2 * Pad, 320f), 0f, true);
            RectTransform tb = ShowUi.Rect("Writing", content);
            var le = tb.gameObject.AddComponent<LayoutElement>();
            var txt = tb.gameObject.AddComponent<TextMeshProUGUI>();
            Theme.ApplyFont(txt, FontRole.Body);
            txt.fontSize = 22f;
            txt.color = Theme.Color(ColorRole.Ink);
            txt.richText = false;
            txt.textWrappingMode = TextWrappingModes.Normal;
            txt.alignment = TextAlignmentOptions.TopLeft;
            txt.raycastTarget = false;
            txt.text = p.Text.Length > 0 ? p.Text : "(nothing written yet)";
            le.preferredHeight = Mathf.Max(300f, txt.GetPreferredValues(txt.text, CardW - 2 * Pad - 40f, 0).y + 20f);

            float y = -440f;
            ShowButton prev = Button(_body, "Prev", "< prev", new Vector2(0, y), new Vector2(150f, 52f), true, () => { _page--; Go(View.Pages); });
            prev.Interactable = _page > 0;
            ShowButton next = Button(_body, "Next", "next >", new Vector2(160f, y), new Vector2(150f, 52f), true, () => { _page++; Go(View.Pages); });
            next.Interactable = _page < _nb.Pieces.Count - 1;
            Button(_body, "Print", "print or save as a page", new Vector2(330f, y), new Vector2(330f, 52f), false, PrintAll);
            Button(_body, "Star", p.Read ? "parent star (read)" : "parent star", new Vector2(680f, y), new Vector2(280f, 52f), true, () => Go(View.Star));
            y -= 66f;
            if (!p.Done || WritingRules.CanReopen(p))
                Button(_body, "KeepWriting", "keep writing", new Vector2(0, y), new Vector2(230f, 52f), false, () => ReopenPiece(p));
            Button(_body, "TearOut", "tear out page", new Vector2(250f, y), new Vector2(230f, 52f), true, () => Go(View.Tear));
            Button(_body, "Back", "back", new Vector2(500f, y), new Vector2(160f, 52f), true, () => Go(View.Pick));
        }

        void ReopenPiece(NotebookPiece p)
        {
            _piece = p;
            _prompt = _prompts.ById(p.Task);
            if (_prompt == null) { Debug.Log("WT_NOTE_NOPROMPT task=" + p.Task); return; }
            if (p.Done) { p.Done = false; _dirty = true; }
            Go(View.Write);
        }

        void PrintAll()
        {
            string html = NotebookPage.Html(_nb.Pieces, "songwriter's notebook");
            int r = NotebookPrint.Open(html);
            Debug.Log("WT_NOTE_PRINT pieces=" + _nb.Pieces.Count + " chars=" + html.Length + " result=" + r);
        }

        // the parent star
        void BuildStar()
        {
            NotebookPiece p = _nb.Pieces[_page];
            _heading.SetUi("parent star");
            Label(_body, "Line", "for a grown-up: mark this piece read and leave a short note.", new Vector2(0, -20f), new Vector2(CardW - 2 * Pad, 34f), Tokens.Fs2, FontRole.Body, ColorRole.Ink);
            RectTransform t = Box(_body, "Title", new Vector2(0, -64f), new Vector2(CardW - 2 * Pad, 34f));
            TMP_Text tt = ShowUi.Label(t, "Text", "", Tokens.Fs2, FontRole.BodyBold, ColorRole.Accent2, TextAlignmentOptions.MidlineLeft);
            tt.text = p.Title;
            _noteInput = Field(_body, "Note", new Vector2(0, -120f), new Vector2(CardW - 2 * Pad, 60f), false, Tokens.Fs2, WritingRules.MaxNoteChars, "a short note (optional)", p.Note);
            Button(_body, "MarkRead", "mark read", new Vector2(0, -220f), new Vector2(220f, 54f), false, () =>
            {
                WritingRules.Star(p, _noteInput != null ? _noteInput.text : "", Today());
                _dirty = true;
                SaveNow("star");
                Debug.Log("WT_NOTE_STAR piece=" + p.Id + " read=true note=" + p.Note.Length);
                Go(View.Pages);
            });
            if (p.Read)
                Button(_body, "Unstar", "take star off", new Vector2(240f, -220f), new Vector2(240f, 54f), true, () =>
                {
                    WritingRules.Unstar(p); _dirty = true; SaveNow("star");
                    Debug.Log("WT_NOTE_STAR piece=" + p.Id + " read=false");
                    Go(View.Pages);
                });
            Button(_body, "Cancel", "cancel", new Vector2(p.Read ? 500f : 240f, -220f), new Vector2(170f, 54f), true, () => Go(View.Pages));
            StartCoroutine(FocusLater(_noteInput));
        }

        void BuildTear()
        {
            NotebookPiece p = _nb.Pieces[_page];
            _heading.SetUi("tear out a page");
            RectTransform t = Box(_body, "Line", new Vector2(0, -80f), new Vector2(CardW - 2 * Pad, 44f));
            TMP_Text tt = ShowUi.Label(t, "Text", "", Tokens.Fs2 + 2f, FontRole.Body, ColorRole.Ink, TextAlignmentOptions.Center);
            tt.text = "tear out \"" + p.Title + "\"? it can't be put back.";
            float cx = (CardW - 2 * Pad) / 2f;
            Button(_body, "Keep", "keep it", new Vector2(cx - 250f, -200f), new Vector2(240f, 54f), false, () => Go(View.Pages));
            Button(_body, "TearIt", "tear it out", new Vector2(cx + 10f, -200f), new Vector2(240f, 54f), true, () =>
            {
                int id = p.Id;
                WritingRules.TearOut(_nb, id);
                if (_piece == p) _piece = null;
                _dirty = true; SaveNow("tear");
                Debug.Log("WT_NOTE_TEAR piece=" + id + " pages=" + _nb.Pieces.Count);
                _page = Mathf.Min(_page, _nb.Pieces.Count - 1);
                Go(View.Pages);
            });
        }

        // ---------- small builders ----------

        static RectTransform Box(RectTransform parent, string name, Vector2 topLeft, Vector2 size)
        {
            RectTransform rt = ShowUi.Rect(name, parent);
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0, 1);
            rt.sizeDelta = size;
            rt.anchoredPosition = topLeft;
            return rt;
        }

        TMP_Text Label(RectTransform parent, string name, string text, Vector2 topLeft, Vector2 size, float fs, FontRole font, ColorRole color, TextAlignmentOptions align = TextAlignmentOptions.MidlineLeft)
        {
            RectTransform b = Box(parent, name, topLeft, size);
            TMP_Text t = ShowUi.Label(b, "Text", text, fs, font, color, align);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.overflowMode = TextOverflowModes.Ellipsis;
            return t;
        }

        ShowButton Button(RectTransform parent, string name, string label, Vector2 topLeft, Vector2 size, bool ghost, Action onClick, bool register = true)
        {
            RectTransform b = Box(parent, name, topLeft, size);
            ShowButton sb = ShowUi.Button(_buttonPrefab, b, name + "Button", label, ghost, onClick);
            ShowUi.Stretch(sb.Rect);
            if (register) { _controls[name] = b; Selectable s = sb.Go.GetComponent<Selectable>(); if (s != null) _tabOrder.Add(s); }
            return sb;
        }

        /// <summary>A prompt row: a card with an ink border, the title as written (proper nouns kept) and a lowercase line under it.</summary>
        void Row(RectTransform content, string name, string title, string sub, float h, bool enabled, Action onClick)
        {
            RectTransform row = ShowUi.Rect(name, content);
            var le = row.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = h; le.minHeight = h;
            Image border = ShowUi.Panel(row, ColorRole.Ink);
            border.raycastTarget = true;
            RectTransform face = ShowUi.Rect("Face", row);
            ShowUi.Stretch(face, 2f);
            Image fi = ShowUi.Panel(face, ColorRole.Card);
            var btn = row.gameObject.AddComponent<Button>();
            btn.targetGraphic = fi;
            var cb = btn.colors; cb.highlightedColor = new Color(0.93f, 0.9f, 1f); cb.selectedColor = new Color(0.9f, 0.86f, 1f); cb.disabledColor = new Color(1f, 1f, 1f, 0.5f); btn.colors = cb;
            btn.interactable = enabled;
            btn.onClick.AddListener(() => { Sfx.Play(SfxId.Tap); onClick(); });
            RectTransform tb = ShowUi.Rect("Title", face);
            tb.anchorMin = new Vector2(0, .5f); tb.anchorMax = new Vector2(1, 1); tb.offsetMin = new Vector2(16, 0); tb.offsetMax = new Vector2(-16, -4);
            TMP_Text t = ShowUi.Label(tb, "Text", "", Tokens.Fs2, FontRole.BodyBold, ColorRole.Ink, TextAlignmentOptions.BottomLeft);
            t.text = title;
            RectTransform sbx = ShowUi.Rect("Sub", face);
            sbx.anchorMin = new Vector2(0, 0); sbx.anchorMax = new Vector2(1, .5f); sbx.offsetMin = new Vector2(16, 4); sbx.offsetMax = new Vector2(-16, 0);
            ShowUi.Label(sbx, "Text", sub, Tokens.Fs1, FontRole.Body, ColorRole.Muted, TextAlignmentOptions.TopLeft);
            _controls[name] = row;
            _tabOrder.Add(btn);
        }

        /// <summary>A self-check row: a box she ticks and the line beside it (a click anywhere on the row toggles it).</summary>
        void Tick(RectTransform parent, string name, string text, Vector2 topLeft, bool on, Action<bool> changed)
        {
            RectTransform row = Box(parent, name, topLeft, new Vector2(CardW - 2 * Pad, 60f));
            Image hit = row.gameObject.AddComponent<Image>();
            hit.color = new Color(1, 1, 1, 0.001f);
            hit.raycastTarget = true;
            RectTransform box = ShowUi.Rect("Box", row);
            box.anchorMin = box.anchorMax = new Vector2(0, .5f); box.pivot = new Vector2(0, .5f); box.sizeDelta = new Vector2(44, 44); box.anchoredPosition = new Vector2(4, 0);
            ShowUi.Panel(box, ColorRole.Ink);
            RectTransform face = ShowUi.Rect("Face", box);
            ShowUi.Stretch(face, 3f);
            ShowUi.Panel(face, ColorRole.Card);
            RectTransform mark = ShowUi.Rect("Mark", face);
            ShowUi.Stretch(mark, 6f);
            Image mi = ShowUi.Panel(mark, ColorRole.Accent2);
            mark.gameObject.SetActive(on);
            RectTransform lb = ShowUi.Rect("Label", row);
            lb.anchorMin = new Vector2(0, 0); lb.anchorMax = new Vector2(1, 1); lb.offsetMin = new Vector2(64, 0); lb.offsetMax = Vector2.zero;
            TMP_Text t = ShowUi.Label(lb, "Text", "", Tokens.Fs2, FontRole.Body, ColorRole.Ink, TextAlignmentOptions.MidlineLeft);
            t.text = text;
            var tg = row.gameObject.AddComponent<Toggle>();
            tg.targetGraphic = hit;
            tg.transition = Selectable.Transition.None;
            tg.isOn = on;
            tg.onValueChanged.AddListener(v => { mark.gameObject.SetActive(v); Sfx.Play(SfxId.Tap); changed(v); });
            _controls[name] = row;
            _tabOrder.Add(tg);
        }

        /// <summary>A text box in the typed-answer look (ink ring, card face). Multi-line for her writing; tabs are never typed (Tab moves on).</summary>
        TMP_InputField Field(RectTransform parent, string name, Vector2 topLeft, Vector2 size, bool multi, float fontSize, int limit, string placeholder, string value)
        {
            RectTransform root = Box(parent, name, topLeft, size);
            Image ring = ShowUi.Panel(root, ColorRole.Ink);
            RectTransform face = ShowUi.Rect("Face", root);
            ShowUi.Stretch(face, Tokens.BorderWidth);
            Image fi = ShowUi.Panel(face, ColorRole.Card);
            fi.raycastTarget = true;
            RectTransform area = ShowUi.Rect("Text Area", face);
            ShowUi.Stretch(area);
            area.offsetMin = new Vector2(14, 10); area.offsetMax = new Vector2(-14, -10);
            area.gameObject.AddComponent<RectMask2D>();
            TMP_Text ph = FieldText(area, "Placeholder", fontSize, multi);
            ph.text = placeholder;
            ph.color = new Color32(0x8a, 0x7a, 0x82, 0xff);
            TMP_Text text = FieldText(area, "Text", fontSize, multi);
            text.color = Theme.Color(ColorRole.Ink);

            face.gameObject.SetActive(false);
            var f = face.gameObject.AddComponent<TMP_InputField>();
            f.textViewport = area;
            f.textComponent = text;
            f.placeholder = ph;
            f.targetGraphic = fi;
            f.transition = Selectable.Transition.None;
            f.lineType = multi ? TMP_InputField.LineType.MultiLineNewline : TMP_InputField.LineType.SingleLine;
            f.contentType = TMP_InputField.ContentType.Standard;
            f.characterLimit = limit;
            f.richText = false;
            f.onFocusSelectAll = false;
            f.restoreOriginalTextOnEscape = false;
            f.resetOnDeActivation = false;
            f.customCaretColor = true;
            f.caretColor = Theme.Color(ColorRole.Ink);
            f.caretWidth = 2;
            f.scrollSensitivity = 30f;
            Color sel = Theme.Color(ColorRole.Accent); sel.a = .5f;
            f.selectionColor = sel;
            f.onValidateInput = (s, i, c) => c == '\t' || (!multi && (c == '\n' || c == '\r')) ? '\0' : c;
            f.SetTextWithoutNotify(value ?? "");
            face.gameObject.SetActive(true);
            f.onSelect.AddListener(_ => ring.color = Theme.Color(ColorRole.Accent));
            f.onDeselect.AddListener(_ => ring.color = Theme.Color(ColorRole.Ink));
            if (!multi)
            {
                // IPAD4: the one-line boxes (her plan notes, the grown-up's note) get a page input on a tablet; Enter / Go closes the keyboard
                DomLine d = DomLine.Attach(f, false, 400, 0f);
                if (d != null)
                {
                    d.Entered += d.Blur;
                    d.FocusChanged += on => ring.color = Theme.Color(on ? ColorRole.Accent : ColorRole.Ink);
                }
            }
            _controls[name] = root;
            _tabOrder.Add(f);
            return f;
        }

        static TMP_Text FieldText(RectTransform parent, string name, float size, bool multi)
        {
            RectTransform rt = ShowUi.Rect(name, parent);
            ShowUi.Stretch(rt);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            Theme.ApplyFont(t, FontRole.Body);
            t.fontSize = size;
            t.alignment = multi ? TextAlignmentOptions.TopLeft : TextAlignmentOptions.MidlineLeft;
            t.textWrappingMode = multi ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            t.overflowMode = TextOverflowModes.Overflow;
            t.raycastTarget = false;
            t.richText = false;
            return t;
        }

        /// <summary>A vertical scroll list; returns its content (children laid out top to bottom).</summary>
        static RectTransform Scroll(RectTransform parent, string name, Vector2 topLeft, Vector2 size, float spacing, bool paper = false)
        {
            RectTransform root = Box(parent, name, topLeft, size);
            Image bg = root.gameObject.AddComponent<Image>();
            bg.color = paper ? Theme.Color(ColorRole.Card) : new Color(1, 1, 1, 0.001f);
            bg.raycastTarget = true;
            var sr = root.gameObject.AddComponent<ScrollRect>();
            sr.horizontal = false;
            sr.movementType = ScrollRect.MovementType.Clamped;
            sr.scrollSensitivity = 40f;
            RectTransform vp = ShowUi.Rect("Viewport", root);
            ShowUi.Stretch(vp);
            vp.gameObject.AddComponent<RectMask2D>();
            RectTransform content = ShowUi.Rect("Content", vp);
            content.anchorMin = new Vector2(0, 1); content.anchorMax = new Vector2(1, 1); content.pivot = new Vector2(.5f, 1);
            content.offsetMin = Vector2.zero; content.offsetMax = Vector2.zero;
            var vl = content.gameObject.AddComponent<VerticalLayoutGroup>();
            vl.spacing = spacing;
            vl.padding = paper ? new RectOffset(20, 20, 16, 16) : new RectOffset(0, 12, 0, 0);
            vl.childControlWidth = true; vl.childControlHeight = true; vl.childForceExpandWidth = true; vl.childForceExpandHeight = false;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            sr.viewport = vp;
            sr.content = content;
            return content;
        }

        static void ClearSelection() { if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null); }

        // ---------- tests ----------

        /// <summary>Test only: where each named control of the view is, "name:x:y|..." in page pixels.</summary>
        public string ControlCentres()
        {
            Canvas.ForceUpdateCanvases();
            var parts = new List<string>();
            var c = new Vector3[4];
            var all = new List<KeyValuePair<string, RectTransform>>(_controls);
            if (_close != null) all.Add(new KeyValuePair<string, RectTransform>("Close", _close));
            foreach (KeyValuePair<string, RectTransform> kv in all)
            {
                if (kv.Value == null || !kv.Value.gameObject.activeInHierarchy) continue;
                kv.Value.GetWorldCorners(c);
                Vector3 m = (c[0] + c[2]) * .5f;
                if (m.y < 0 || m.y > Screen.height) continue;   // scrolled out of the list
                parts.Add(kv.Key + ":" + Mathf.RoundToInt(m.x) + ":" + Mathf.RoundToInt(Screen.height - m.y));
            }
            return string.Join("|", parts);
        }

        /// <summary>Test only: puts text in the box as a paste would (one change, so it is checked and saved like typing).</summary>
        public void TestSetText(string s)
        {
            if (_text == null) return;
            _text.text = s ?? "";
        }

        public void TestTickAll()
        {
            if (_prompt == null || _piece == null) return;
            _piece.Checks = (1 << _prompt.Check.Count) - 1;
            _dirty = true;
            if (Current == View.Check) Go(View.Check);
        }

        public void TestPick(string id)
        {
            WritingPrompt p = _prompts.ById(id);
            if (p != null) PickPrompt(p);
        }

        public void TestFinish() { if (Current == View.Check || Current == View.Write) DoFinish(); }
        public void TestPrint() { PrintAll(); }
        public void TestPage(int i) { _page = i; Go(View.Pages); }
    }
    /// <summary>
    /// 11D (advisor answer 32, option 2): the notebook's writing box as the browser's own &lt;textarea spellcheck&gt; over the canvas (Plugins/WebGL/writingbox.jslib),
    /// on only when subjects_config.json has "WRITING_HTML_BOX": true. While that box has focus the game stops capturing the page's keyboard
    /// (WebGLInput.captureAllKeyboardInput, switched by a callback the moment focus moves), so her keys go to the box and never walk her; when it
    /// loses focus or hides, the game captures the keyboard again and its keyboard state is reset (no key is left held down).
    /// Outside a WebGL player it is not available and the game's own box is used.
    /// </summary>
    public static class NotebookTextBox
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        public delegate void FocusCallback(int focused);
        [DllImport("__Internal")] static extern int WT_TextBoxInit(FocusCallback cb);
        [DllImport("__Internal")] static extern int WT_TextBoxShow(string text, string placeholder, string ink, int maxChars);
        [DllImport("__Internal")] static extern void WT_TextBoxPlace(float x, float y, float w, float h, float padX, float padY, float fontPx);
        [DllImport("__Internal")] static extern int WT_TextBoxVersion();
        [DllImport("__Internal")] static extern string WT_TextBoxText();
        [DllImport("__Internal")] static extern void WT_TextBoxSet(string text);
        [DllImport("__Internal")] static extern int WT_TextBoxTakeTab();
        [DllImport("__Internal")] static extern int WT_TextBoxFocused();
        [DllImport("__Internal")] static extern int WT_TextBoxFocus(int caretToEnd);
        [DllImport("__Internal")] static extern void WT_TextBoxBlur();
        [DllImport("__Internal")] static extern void WT_TextBoxHide();
        [DllImport("__Internal")] static extern void WT_TextBoxTouch();
        [DllImport("__Internal")] static extern void WT_TextBoxVisible(int on);

        static int s_Init;   // 0 not tried, 1 ready, -1 not available

        [AOT.MonoPInvokeCallback(typeof(FocusCallback))]
        static void OnFocus(int focused)
        {
            // the box has the page's focus: the game must not take the keys (it would stop them reaching the box)
            WebGLInput.captureAllKeyboardInput = focused == 0;
            ResetKeys();
            Debug.Log("WT_NOTE_HTMLBOX focus=" + (focused != 0 ? "box" : "game"));
        }

        public static bool Available
        {
            get
            {
                if (s_Init == 0)
                {
                    try { s_Init = WT_TextBoxInit(OnFocus) == 1 ? 1 : -1; }
                    catch (Exception e) { Debug.LogWarning("[notebook] text box: " + e.Message); s_Init = -1; }
                }
                return s_Init == 1;
            }
        }

        public static bool Show(string text, string placeholder, string ink, int maxChars) { return Available && WT_TextBoxShow(text ?? "", placeholder ?? "", ink ?? "", maxChars) == 1; }
        public static void Place(float x, float y, float w, float h, float padX, float padY, float fontPx) { WT_TextBoxPlace(x, y, w, h, padX, padY, fontPx); }
        public static int Version() { return WT_TextBoxVersion(); }
        public static string Text() { return WT_TextBoxText() ?? ""; }
        public static void Set(string text) { WT_TextBoxSet(text ?? ""); }
        public static int TakeTab() { return WT_TextBoxTakeTab(); }
        public static bool Focused() { return WT_TextBoxFocused() == 1; }
        public static bool Focus(bool caretToEnd) { return WT_TextBoxFocus(caretToEnd ? 1 : 0) == 1; }
        public static void Blur() { WT_TextBoxBlur(); }
        public static void Hide() { WT_TextBoxHide(); WebGLInput.captureAllKeyboardInput = true; }
        public static void Touch() { if (Available) WT_TextBoxTouch(); }
        public static void Visible(bool on) { WT_TextBoxVisible(on ? 1 : 0); }
#else
        public static bool Available { get { return false; } }
        public static bool Show(string text, string placeholder, string ink, int maxChars) { return false; }
        public static void Place(float x, float y, float w, float h, float padX, float padY, float fontPx) { }
        public static int Version() { return 0; }
        public static string Text() { return ""; }
        public static void Set(string text) { }
        public static int TakeTab() { return 0; }
        public static bool Focused() { return false; }
        public static bool Focus(bool caretToEnd) { return false; }
        public static void Blur() { }
        public static void Hide() { }
        public static void Touch() { }
        public static void Visible(bool on) { }
#endif

        /// <summary>Forgets every key the game thinks is down (a key pressed in one place and let go in the other would otherwise stay held).</summary>
        public static void ResetKeys()
        {
            Keyboard k = Keyboard.current;
            if (k != null) InputSystem.ResetDevice(k);
        }
    }
}
