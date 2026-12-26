using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using WorldTour.Core.Subjects;
using WorldTour.Game.Audio;
using WorldTour.Game.Motion;
using WorldTour.Game.Show;
using WorldTour.Game.Ui;

namespace WorldTour.Game.Modes
{
    /// <summary>
    /// Phase 11B: one science or social studies song, drawn in the same panel as a math song (the torn prompt card, the hint button with two steps,
    /// the next-song button) for the five kinds: choice (four buttons), true_false_reason (true or false, then one of four reasons; it scores only
    /// when both are right), order (tap the steps in order; undo), match (for each left side in turn, tap its right side; undo) and fill_in
    /// (a typed answer, case, spaces and hyphens ignored). A wrong pick shows its one line "why that is not it" (or the item's usual mistake);
    /// after the answer, right or shown, the one-sentence explanation stays on the card. Two wrong tries (three when typed) show the answer.
    /// Keyboard: number keys pick the nth button of the step in play (1 true, 2 false), Tab and the arrows move, Enter picks; mouse alone works too.
    /// Logs for the browser tests: "WT_SUBJ_Q", "WT_SUBJ_POS", "WT_SUBJ_PICK", "WT_SUBJ_WHY", "WT_SUBJ_RESULT", "WT_HINT mode=subject".
    /// </summary>
    public sealed class SubjectMode : MonoBehaviour, ISongMode
    {
        const float OptionFont = 21f, Gap = 10f;

        SongContext _ctx;
        SubjectQuestion _q;
        RectTransform _col, _widget, _card;
        TMP_Text _feedback;
        ShowButton _next, _undo;
        bool _over;
        float _width;

        // the buttons of the step in play, in display order (the number keys pick from these)
        readonly List<ShowButton> _active = new List<ShowButton>();
        // choice / reasons / steps / match sides as shown
        List<string> _options = new List<string>();
        readonly List<ShowButton> _optionButtons = new List<ShowButton>();
        // true_false_reason
        ShowButton _tBtn, _fBtn;
        bool? _value;
        RectTransform _reasonBox;
        readonly HashSet<int> _gone = new HashSet<int>();
        // order and match
        readonly List<string> _picked = new List<string>();
        readonly List<TMP_Text> _slotText = new List<TMP_Text>();
        List<SubjectPair> _lefts = new List<SubjectPair>();
        // fill_in
        TypedField _field;
        string _spelled;

        public SubjectQuestion Question { get { return _q; } }

        public void Render(SongContext ctx)
        {
            _ctx = ctx;
            var item = ctx.Slot.Item as SubjectItem;
            _q = item != null ? item.Question : null;
            if (_q == null)
            {
                // nothing to ask (the deck ran dry): move on without a result rather than freeze the show
                Debug.LogWarning("[subjects] no question for song " + (ctx.Index + 1));
                ctx.Next(0.1f);
                return;
            }
            _width = ShowLayout.Compact ? 640f : 720f;
            _col = ctx.Area;
            var v = _col.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = Gap; v.childAlignment = TextAnchor.UpperCenter;
            v.childControlWidth = true; v.childControlHeight = true; v.childForceExpandWidth = false; v.childForceExpandHeight = false;

            string label = SubjectRules.SubjectName(_q.Subject) + ": " + UnitName(item);
            _card = MathUi.PromptCard(_col, Clean(_q.Prompt), label);
            Width(_card, _width);
            _feedback = SpellingUi.Text(_col, "Feedback", "", 19f, FontRole.BodyBold, ColorRole.Ink, false);
            _feedback.alignment = TextAlignmentOptions.Left;
            _feedback.textWrappingMode = TextWrappingModes.Normal;
            Width((RectTransform)_feedback.transform, _width);
            _feedback.gameObject.SetActive(false);

            _widget = ShowUi.Rect("Answer", _col);
            var wv = _widget.gameObject.AddComponent<VerticalLayoutGroup>();
            wv.spacing = 8; wv.childAlignment = TextAnchor.UpperCenter;
            wv.childControlWidth = true; wv.childControlHeight = true; wv.childForceExpandWidth = false; wv.childForceExpandHeight = false;
            Width(_widget, _width);

            switch (_q.Kind)
            {
                case SubjectKind.Choice: BuildChoice(); break;
                case SubjectKind.TrueFalseReason: BuildTrueFalse(); break;
                case SubjectKind.Order: BuildOrder(); break;
                case SubjectKind.Match: BuildMatch(); break;
                case SubjectKind.FillIn: BuildFill(); break;
            }

            _feedback.transform.SetAsLastSibling();   // under the answers, so a "why" line never moves a button she is about to press
            _next = MathUi.Controls(ctx, _col, out RectTransform row);
            if (_q.Kind == SubjectKind.Order || _q.Kind == SubjectKind.Match)
            {
                _undo = SpellingUi.Control(ShowUi.Button(ctx.ButtonPrefab, row, "Undo", SubjectLines.Undo, true, Undo), 130);
                _undo.Go.transform.SetSiblingIndex(0);
                _undo.Interactable = false;
            }
            ctx.SetupHints(2, n =>
            {
                if (_over || n < 1 || n > _q.Hints.Length) return false;
                string h = _q.Hints[n - 1];
                Show(SubjectLines.HintLead(n) + h);
                ctx.Later(LogPositions, .3f);   // 12.2 (HUB12b), test log: the hint line can move the buttons
                ctx.Say(h, "think");
                if (_field != null) ctx.Later(FocusFirst, .05f);   // 12X.3 (lead): back to the answer field after a hint, as LyricMode and StudioMode do, so a keyboard player can type at once
                Debug.Log("WT_HINT mode=subject n=" + n + " counted=true");
                return true;
            });

            Debug.Log("WT_SUBJ_Q subject=" + _q.Subject + " id=" + _q.Id + " kind=" + SubjectRules.KindName(_q.Kind) + " level=" + _q.Level + " unit=" + _q.Unit + " " + AnswerKey());
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            ctx.Later(FocusFirst, TypedRound.FocusDelay);
            ctx.Later(LogPositions, .45f);
            ctx.Later(() => _ctx.Say(SubjectLines.Intro(_q.Kind), "idle"), .01f);
        }

        static string UnitName(SubjectItem item)
        {
            SubjectQuestion q = item.Question;
            var bank = WorldTour.Game.Data.DataLoader.Subjects != null ? WorldTour.Game.Data.DataLoader.Subjects.Bank(q.Subject) : null;
            SubjectUnit u = bank != null ? bank.Unit(q.Unit) : null;
            return u != null ? u.Name : q.Unit.Replace('_', ' ');
        }

        /// <summary>The item's text shown as written (proper nouns keep capitals), with TMP markup characters made harmless.</summary>
        static string Clean(string s) { return (s ?? "").Replace("<", "&lt;"); }

        static void Width(RectTransform rt, float w)
        {
            var le = rt.GetComponent<LayoutElement>();
            if (le == null) le = rt.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = w;
        }

        // ---------- the buttons ----------

        /// <summary>A full-width (or half-width) answer button whose label keeps the item's case and wraps.</summary>
        ShowButton Option(RectTransform parent, string name, string text, float width, Action onClick, int keyNo = 0)
        {
            ShowButton b = ShowUi.Button(_ctx.ButtonPrefab, parent, name, "", true, () => { if (!_over) onClick(); });
            TMP_Text t = b.Go.GetComponentsInChildren<TMP_Text>(true).FirstOrDefault();
            float h = 58f;
            if (t != null)
            {
                Theme.ApplyFont(t, FontRole.BodyBold);
                t.enableAutoSizing = false;
                t.fontSize = OptionFont;
                t.textWrappingMode = TextWrappingModes.Normal;
                t.overflowMode = TextOverflowModes.Overflow;
                t.text = KeyChip(keyNo) + Clean(text);
                float tw = Mathf.Max(80f, width - 40f);
                h = Mathf.Max(58f, t.GetPreferredValues(t.text, tw, 0f).y + 26f);
            }
            var le = b.Go.GetComponent<LayoutElement>();
            if (le == null) le = b.Go.AddComponent<LayoutElement>();
            le.preferredWidth = width; le.preferredHeight = h; le.minHeight = h;
            b.Rect.localEulerAngles = Vector3.zero;   // long labels read better level
            if (ShowLayout.Compact && Ui36.Question)   // BUILD36: taller where there is room; a row of two counts once
                b.Go.AddComponent<RoomyHeight>().Counts = parent.GetComponent<HorizontalLayoutGroup>() == null || b.Go.transform.GetSiblingIndex() == 0;
            return b;
        }

        /// <summary>The number key that picks a button, small and grey before its label (a key, not a step number: an order item's steps are shuffled).</summary>
        static string KeyChip(int n) { return TouchWords.KeyChip(n, TouchWords.Touch); }   // ART-B: no keycap on a touch device (desktop text unchanged)

        static void SetLabel(ShowButton b, string text)
        {
            TMP_Text t = b.Go.GetComponentsInChildren<TMP_Text>(true).FirstOrDefault();
            if (t != null) t.text = text;
        }

        /// <summary>A list of options, two to a row when all are short, else one to a row. Returns the buttons in display order.</summary>
        List<ShowButton> OptionList(RectTransform parent, IList<string> labels, Action<int> pick, string prefix)
        {
            var list = new List<ShowButton>();
            bool two = labels.All(l => l.Length <= 26);
            RectTransform row = null;
            for (int i = 0; i < labels.Count; i++)
            {
                RectTransform host = parent;
                if (two)
                {
                    if (i % 2 == 0)
                    {
                        row = ShowUi.Rect("Row" + (i / 2), parent);
                        var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
                        h.spacing = Gap; h.childAlignment = TextAnchor.MiddleCenter;
                        h.childControlWidth = true; h.childControlHeight = true; h.childForceExpandWidth = false; h.childForceExpandHeight = false;
                    }
                    host = row;
                }
                int k = i;
                list.Add(Option(host, prefix + i, labels[i], two ? (_width - Gap) / 2f : _width, () => pick(k), i + 1));
            }
            return list;
        }

        void SetActive(IEnumerable<ShowButton> buttons)
        {
            _active.Clear();
            _active.AddRange(buttons);
        }

        void FocusFirst()
        {
            if (_over || EventSystem.current == null) return;
            if (_field != null) { _field.Focus(); return; }
            ShowButton first = _active.FirstOrDefault(b => b != null && b.Go != null && b.Interactable && b.Go.activeInHierarchy);
            if (first != null) EventSystem.current.SetSelectedGameObject(first.Go);
        }

        void Update()
        {
            if (_over || _ctx == null || !_ctx.Open || _field != null) return;
            Keyboard k = Keyboard.current;
            if (k == null) return;
            for (int i = 0; i < 9; i++)
            {
                if (!(k[Key.Digit1 + i].wasPressedThisFrame || k[Key.Numpad1 + i].wasPressedThisFrame)) continue;
                if (i < _active.Count && _active[i] != null && _active[i].Interactable && _active[i].Go.activeInHierarchy)
                {
                    if (_active[i].Sticker != null) _active[i].Sticker.OnClick.Invoke();
                    else _active[i].Plain.onClick.Invoke();
                }
                return;
            }
        }

        // ---------- choice ----------

        void BuildChoice()
        {
            _options = SubjectRules.Shuffle(new[] { _q.Answer }.Concat(_q.Wrong.Select(w => w.Text)), _ctx.Random);
            _optionButtons.AddRange(OptionList(_widget, _options, PickChoice, "Choice "));
            SetActive(_optionButtons);
        }

        void PickChoice(int i)
        {
            if (_gone.Contains(i)) return;
            string text = _options[i];
            Debug.Log("WT_SUBJ_PICK i=" + i);
            if (SubjectRules.ChoiceRight(_q, text)) { Good(_optionButtons[i]); Right(); return; }
            Gone(i);
            Wrong(SubjectRules.WhyFor(_q, text));
        }

        void Gone(int i)
        {
            _gone.Add(i);
            ShowButton b = _optionButtons[i];
            SetLabel(b, KeyChip(i + 1) + "<s>" + Clean(_options[i]) + "</s>");
            b.Interactable = false;
            Feedback.Wobble(b.Rect);
        }

        void Good(ShowButton b)
        {
            if (b == null) return;
            if (b.Sticker != null) b.Sticker.ButtonStyle = StickerButton.Style.Ink;
            Feedback.Pop(b.Rect);
        }

        // ---------- true or false, then a reason ----------

        void BuildTrueFalse()
        {
            RectTransform row = ShowUi.Rect("Value", _widget);
            var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = Gap; h.childAlignment = TextAnchor.MiddleCenter;
            h.childControlWidth = true; h.childControlHeight = true; h.childForceExpandWidth = false; h.childForceExpandHeight = false;
            _tBtn = Option(row, "True", SubjectLines.True, (_width - Gap) / 2f, () => PickValue(true), 1);
            _fBtn = Option(row, "False", SubjectLines.False, (_width - Gap) / 2f, () => PickValue(false), 2);
            TMP_Text ask = SpellingUi.Text(_widget, "Because", SubjectLines.Because, 19f, FontRole.Display, ColorRole.Ink, true);
            ask.alignment = TextAlignmentOptions.Left;
            Width((RectTransform)ask.transform, _width);
            _reasonBox = ShowUi.Rect("Reasons", _widget);
            var rv = _reasonBox.gameObject.AddComponent<VerticalLayoutGroup>();
            rv.spacing = 8; rv.childAlignment = TextAnchor.UpperCenter;
            rv.childControlWidth = true; rv.childControlHeight = true; rv.childForceExpandWidth = false; rv.childForceExpandHeight = false;
            _options = SubjectRules.Shuffle(new[] { _q.Reason }.Concat(_q.Wrong.Select(w => w.Text)), _ctx.Random);
            _optionButtons.AddRange(OptionList(_reasonBox, _options, PickReason, "Reason "));
            foreach (ShowButton b in _optionButtons) b.Interactable = false;
            SetActive(new[] { _tBtn, _fBtn });
        }

        void PickValue(bool value)
        {
            _value = value;
            Debug.Log("WT_SUBJ_PICK value=" + (value ? "true" : "false"));
            Paint(_tBtn, value);
            Paint(_fBtn, !value);
            for (int i = 0; i < _optionButtons.Count; i++) _optionButtons[i].Interactable = !_gone.Contains(i);
            SetActive(_optionButtons);
            Show(SubjectLines.PickReason);
            _ctx.Later(FocusFirst, .05f);
            _ctx.Later(LogPositions, .3f);
        }

        static void Paint(ShowButton b, bool on)
        {
            if (b != null && b.Sticker != null) b.Sticker.ButtonStyle = on ? StickerButton.Style.Ink : StickerButton.Style.Ghost;
        }

        void PickReason(int i)
        {
            if (_value == null || _gone.Contains(i)) return;
            string reason = _options[i];
            Debug.Log("WT_SUBJ_PICK reason=" + i);
            if (SubjectRules.TrueFalseRight(_q, _value.Value, reason)) { Good(_optionButtons[i]); Right(); return; }
            string why;
            if (reason == _q.Reason) why = SubjectLines.ReasonRightValueWrong;   // the right reason with the wrong true or false
            else { why = SubjectRules.WhyFor(_q, reason); Gone(i); }
            // back to true or false for the next try
            _value = null;
            Paint(_tBtn, false); Paint(_fBtn, false);
            foreach (ShowButton b in _optionButtons) b.Interactable = false;
            SetActive(new[] { _tBtn, _fBtn });
            if (Wrong(why)) return;
            _ctx.Later(FocusFirst, .05f);
            _ctx.Later(LogPositions, .3f);
        }

        // ---------- order ----------

        void BuildOrder()
        {
            Slots(_q.Steps.Count, null);
            _options = SubjectRules.ShuffleNotSame(_q.Steps, _ctx.Random);
            _optionButtons.AddRange(OptionList(_widget, _options, PickStep, "Step "));
            SetActive(_optionButtons);
        }

        /// <summary>The numbered slots the picks fill ("1. ...", or "left = ..." for a match).</summary>
        void Slots(int n, IList<SubjectPair> lefts)
        {
            RectTransform box = ShowUi.Rect("Slots", _widget);
            ShowUi.Panel(box, ColorRole.Card, 1f, SpriteRole.PaperPanel);
            var v = box.gameObject.AddComponent<VerticalLayoutGroup>();
            v.padding = new RectOffset(20, 20, 18, 26); v.spacing = 4;   // clear of the torn paper edges
            v.childControlWidth = true; v.childControlHeight = true; v.childForceExpandWidth = true; v.childForceExpandHeight = false;
            Width(box, _width);
            for (int i = 0; i < n; i++)
            {
                TMP_Text t = SpellingUi.Text(box, "Slot" + i, "", 19f, FontRole.Body, ColorRole.Ink, false);
                t.alignment = TextAlignmentOptions.Left;
                t.textWrappingMode = TextWrappingModes.Normal;
                _slotText.Add(t);
            }
            PaintSlots();
        }

        void PaintSlots()
        {
            for (int i = 0; i < _slotText.Count; i++)
            {
                string mine = i < _picked.Count ? Clean(_picked[i]) : "<color=#8a83a0>...</color>";
                bool now = i == _picked.Count && !_over;
                string head = _q.Kind == SubjectKind.Match ? "<b>" + Clean(_lefts[i].Left) + "</b> = " : (i + 1) + ". ";
                _slotText[i].text = (now ? "<u>" : "") + head + mine + (now ? "</u>" : "");
            }
        }

        void PickStep(int i)
        {
            if (_picked.Contains(_options[i])) return;
            Debug.Log("WT_SUBJ_PICK i=" + i);
            Sfx.Play(SfxId.Tap);
            _picked.Add(_options[i]);
            _optionButtons[i].Interactable = false;
            if (_undo != null) _undo.Interactable = true;
            PaintSlots();
            if (_picked.Count < _options.Count) { _ctx.Later(FocusFirst, .05f); _ctx.Later(LogPositions, .3f); return; }   // (test log, 12.2 HUB12b: a filled answer that wraps moves the options down)
            bool right = _q.Kind == SubjectKind.Order ? SubjectRules.OrderRight(_q, _picked) : SubjectRules.MatchRight(_q, Pairs());
            if (right) { Right(); return; }
            string line = _q.Mistake;
            if (_q.Kind == SubjectKind.Match) line = SubjectLines.MatchCount(SubjectRules.MatchCount(_q, Pairs()), _q.Pairs.Count) + " " + line;
            if (Wrong(line)) return;
            ResetPicks();
        }

        Dictionary<string, string> Pairs()
        {
            var d = new Dictionary<string, string>();
            for (int i = 0; i < _picked.Count && i < _lefts.Count; i++) d[_lefts[i].Left] = _picked[i];
            return d;
        }

        void ResetPicks()
        {
            _picked.Clear();
            foreach (ShowButton b in _optionButtons) b.Interactable = true;
            if (_undo != null) _undo.Interactable = false;
            PaintSlots();
            _ctx.Later(FocusFirst, .05f);
        }

        void Undo()
        {
            if (_over || _picked.Count == 0) return;
            string last = _picked[_picked.Count - 1];
            _picked.RemoveAt(_picked.Count - 1);
            int i = _options.IndexOf(last);
            if (i >= 0) _optionButtons[i].Interactable = true;
            if (_undo != null) _undo.Interactable = _picked.Count > 0;
            Debug.Log("WT_SUBJ_UNDO left=" + _picked.Count);
            PaintSlots();
            _ctx.Later(LogPositions, .3f);
        }

        // ---------- match ----------

        void BuildMatch()
        {
            _lefts = new List<SubjectPair>(_q.Pairs);
            Slots(_lefts.Count, _lefts);
            _options = SubjectRules.ShuffleNotSame(_q.Pairs.Select(p => p.Right).ToList(), _ctx.Random);
            _optionButtons.AddRange(OptionList(_widget, _options, PickStep, "Side "));
            SetActive(_optionButtons);
        }

        // ---------- fill in ----------

        void BuildFill()
        {
            RectTransform row = ShowUi.Rect("Typed", _widget);
            var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = Gap; h.childAlignment = TextAnchor.MiddleCenter;
            h.childControlWidth = true; h.childControlHeight = true; h.childForceExpandWidth = false; h.childForceExpandHeight = false;
            _field = TypedField.Make(row, SubjectLines.TypeHere, _width - 160f - Gap);
            _field.Submitted += Submit;
            ShowButton check = SpellingUi.Control(ShowUi.Button(_ctx.ButtonPrefab, row, "Check", SubjectLines.Check, false, () => Submit(_field.Text)), 160);
            SetActive(new[] { check });
        }

        void Submit(string text)
        {
            if (_over || _field == null) return;
            if (SubjectRules.Normalize(text).Length == 0) { _field.Focus(); return; }
            Debug.Log("WT_SUBJ_PICK typed=" + SubjectRules.Normalize(text));
            if (SubjectRules.FillRight(_q, text))
            {
                // a listed misspelling still scores, and the card then shows the right spelling (the first accepted answer)
                _spelled = SubjectRules.SpelledLine(_q, text);
                _field.SetLook(TypedField.Look.Right);
                Right();
                return;
            }
            Feedback.Wobble(_field.Body);
            if (Wrong(_q.Mistake)) return;
            _field.SelectAll();
            _field.Focus();
        }

        // ---------- outcomes ----------

        void Right()
        {
            if (!_ctx.Win()) return;
            End(true);
        }

        /// <summary>A wrong try: its line on the card. Returns true when that was the last try and the answer is now shown.</summary>
        bool Wrong(string why)
        {
            int tries = _ctx.Miss();
            if (tries >= SubjectRules.TriesFor(_q.Kind))
            {
                if (_ctx.Reveal()) { _ctx.LockHints(); End(false); }
                return true;
            }
            string line = (string.IsNullOrEmpty(why) ? "" : Clean(why) + " ") + SubjectLines.TryAgain;
            Show(line);
            _ctx.Say(SubjectLines.Oops(tries), "oops");
            Debug.Log("WT_SUBJ_WHY tries=" + tries + " line=" + (why ?? "").Replace(' ', '_'));
            _ctx.Later(LogPositions, .3f);
            return false;
        }

        void End(bool right)
        {
            _over = true;
            _active.Clear();
            foreach (ShowButton b in _optionButtons) if (b != null) b.Interactable = false;
            if (_tBtn != null) { _tBtn.Interactable = false; _fBtn.Interactable = false; }
            if (_undo != null) _undo.Interactable = false;
            if (_field != null) _field.Lock();
            if (!right) MarkAnswer();
            string lead = right ? SubjectLines.Yes : SubjectLines.TheAnswer + Clean(SubjectRules.AnswerText(_q)) + ". ";
            Show(lead + Clean(_q.Explanation) + (right && _spelled != null ? "<br>" + Clean(_spelled) : ""));
            if (right && _spelled != null) Debug.Log("WT_SUBJ_SPELLED " + _spelled.Replace(' ', '_'));
            _ctx.Say(right ? SubjectLines.Cheer(_ctx.Random) : SubjectLines.NextTime, right ? "cheer" : "oops");
            Debug.Log("WT_SUBJ_RESULT id=" + _q.Id + " result=" + (right ? (_ctx.Tries > 0 ? "late" : _ctx.Hints > 0 ? "hinted" : "right") : "revealed") + " tries=" + _ctx.Tries + " hints=" + _ctx.Hints);
            MathUi.ShowNext(_ctx, _next);
        }

        /// <summary>After the answer is shown: the right buttons go ink, the slots show the right order or pairs, the field the first accepted answer.</summary>
        void MarkAnswer()
        {
            switch (_q.Kind)
            {
                case SubjectKind.Choice: Good(_optionButtons.ElementAtOrDefault(_options.IndexOf(_q.Answer))); break;
                case SubjectKind.TrueFalseReason:
                    Paint(_tBtn, _q.Value); Paint(_fBtn, !_q.Value);
                    Good(_optionButtons.ElementAtOrDefault(_options.IndexOf(_q.Reason)));
                    break;
                case SubjectKind.Order:
                    _picked.Clear(); _picked.AddRange(_q.Steps); PaintSlots(); break;
                case SubjectKind.Match:
                    _picked.Clear(); _picked.AddRange(_q.Pairs.Select(p => p.Right)); PaintSlots(); break;
                case SubjectKind.FillIn:
                    if (_q.Accepted.Count > 0) _field.Text = _q.Accepted[0];
                    _field.SetLook(TypedField.Look.Shown);
                    break;
            }
        }

        void Show(string line)
        {
            if (_feedback == null) return;
            _feedback.gameObject.SetActive(true);
            _feedback.text = WorldTour.Game.Ui.Ui12.On ? WorldTour.Game.Ui.Ui12.Question(line) : line;   // HUB12D: hints and explanations in sentence case (display only)
            LayoutRebuilder.MarkLayoutForRebuild(_col);
        }

        // ---------- test log ----------

        /// <summary>What a test needs to answer by display position: the right one, and one wrong one.</summary>
        string AnswerKey()
        {
            switch (_q.Kind)
            {
                case SubjectKind.Choice:
                    return "right=" + _options.IndexOf(_q.Answer) + " wrong=" + Wrongs(_q.Answer);
                case SubjectKind.TrueFalseReason:
                    return "value=" + (_q.Value ? "true" : "false") + " right=" + _options.IndexOf(_q.Reason) + " wrong=" + Wrongs(_q.Reason);
                case SubjectKind.Order:
                    return "seq=" + string.Join(",", _q.Steps.Select(s => _options.IndexOf(s).ToString(CultureInfo.InvariantCulture)));
                case SubjectKind.Match:
                    return "seq=" + string.Join(",", _lefts.Select(p => _options.IndexOf(p.Right).ToString(CultureInfo.InvariantCulture)));
                default:
                    return "answer=" + (_q.Accepted.Count > 0 ? _q.Accepted[0].Replace(' ', '_') : "");
            }
        }

        /// <summary>The display indexes of every option but the right one, "0,2,3".</summary>
        string Wrongs(string right)
        {
            return string.Join(",", Enumerable.Range(0, _options.Count).Where(i => _options[i] != right).Select(i => i.ToString(CultureInfo.InvariantCulture)));
        }

        void LogPositions()
        {
            if (_col == null) return;
            Canvas.ForceUpdateCanvases();
            var sb = new StringBuilder("WT_SUBJ_POS");
            for (int i = 0; i < _optionButtons.Count; i++) sb.Append(" o").Append(i).Append('=').Append(MathUi.Centre(_optionButtons[i].Rect));
            if (_tBtn != null) sb.Append(" t=").Append(MathUi.Centre(_tBtn.Rect)).Append(" f=").Append(MathUi.Centre(_fBtn.Rect));
            if (_undo != null) sb.Append(" undo=").Append(MathUi.Centre(_undo.Rect));
            if (_field != null) sb.Append(" field=").Append(MathUi.Centre((RectTransform)_field.transform));
            foreach (ShowButton b in _active) if (b != null && b.Go.name == "Check") sb.Append(" check=").Append(MathUi.Centre(b.Rect));
            Debug.Log(sb.ToString());
        }
    }
}
