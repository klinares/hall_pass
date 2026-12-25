using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;
using WorldTour.Core.Meta;
using WorldTour.Core.Progress;
using WorldTour.Core.Subjects;
using WorldTour.Game;
using WorldTour.Game.Speech;
using WorldTour.Game.Ui;
using WorldTour.Game.Util;
using WorldTour.World.Gameplay;

namespace WorldTour.World.Dog16
{
    /// <summary>
    /// DOG16A: the dog club's room (grey boxes). The club leader runs "dog bowl practice": pick practice or the buzzer round, Junior or Intermediate, a topic or mixed; ten items from the scratch file by level; our four kinds (fill in by typing, choice with
    /// three wrong answers and a "why not", match, order), two hint steps and an explanation. The buzzer round reads the question through the voice hook (ReadAloud) and has an optional gentle timer (off by default). The study corner flips cards.
    /// The ribbon wall shows one ribbon per good round. A door in the back wall leads to a small ring and agility area (grey boxes). TEXT1: the questions and the breed cards carry the real text (the advisor's 99 review), lowercase in the data
    /// and shown in sentence case with proper nouns kept (<see cref="T"/>, Ui12.Question); the club's own words are plain game words (ROOMS2, for the advisor's look); the sign reads plain "dog club".
    /// Progress is saved under the one key dog16. Log lines D16_*; test hook through Dog16Host.RoomHook (only with ?wt_test).
    /// </summary>
    public sealed class Dog16Room : MonoBehaviour
    {
        public TextAsset dogJson, breedJson;
        public Material ribbonMat;
        public Transform doorSpot, leaderSpot, ribbonSpot, studySpot, ringDoorSpot, ringBackSpot, ringIn, roomIn, ribbonRoot, stewardSpot;
        Dog16Breeds _breeds;

        Dog16Data _data; WorldGame _game; WorldUi _ui; bool _bound, _opened;
        static int s_Seed;
        /// <summary>ART-E item 17 switch: the ring is outdoors, so the camera's empty space reads as a sky (a pale blue) instead of a brown void while the club is up. false = exactly as before.</summary>
        public static bool RingSky = true;
        Camera _skyCam; CameraClearFlags _skyFlags; Color _skyColor;
        static SaveBlob Blob { get { return WorldTour.Game.Boot.Store != null ? WorldTour.Game.Boot.Store.Blob : null; } }
        static bool Test { get { return WorldGame.TestMode; } }

        struct Btn { public string Label; public Action Act; public bool Ghost; public Btn(string l, Action a, bool g = false) { Label = l; Act = a; Ghost = g; } }
        readonly List<KeyValuePair<string, Action>> _clicks = new List<KeyValuePair<string, Action>>();

        // the round
        enum Mode { None, Practice, Buzzer }
        Mode _mode; Division _div; string _unit = Dog16Rules.Mixed;
        List<SubjectQuestion> _round; int _ri; int _first, _hinted, _missed;
        SubjectQuestion _cur; bool _fast; string _dayNote = "";
        // typing
        bool _typing; string _typed = ""; Action _submit;
        // timer
        float _timerEnd; bool _timerRun;
        string _state = "idle";

        void Awake()
        {
            _data = Dog16Data.Parse(dogJson != null ? dogJson.text : "");
            foreach (string p in _data.Problems) Debug.Log("D16_DATA_PROBLEM " + p);
            Debug.Log("D16_DATA items=" + _data.Items.Count + " units=" + _data.Units.Count + " problems=" + _data.Problems.Count);
            _breeds = Dog16Breeds.Parse(breedJson != null ? breedJson.text : "");
            foreach (string p in _breeds.Problems) Debug.Log("D16_BREEDS_PROBLEM " + p);
            Debug.Log("D16_BREEDS cards=" + _breeds.Cards.Count + " problems=" + _breeds.Problems.Count);
            Dog16Host.RoomHook = Hook;
        }

        void OnDestroy()
        {
            StopTyping(); ClearRun();
            RingSkyOff();
            if (Dog16Host.RoomHook == (Func<string, bool>)Hook) Dog16Host.RoomHook = null;
            if (_ui != null) { _ui.SetPin("d16_e", "", Vector2.zero, false); _ui.SetPin("d16_typed", "", Vector2.zero, false); _ui.SetPin("d16_timer", "", Vector2.zero, false); _ui.SetPin("d16_st", "", Vector2.zero, false); }
        }

        bool TryBind()
        {
            if (_bound) return true;
            if (WorldGame.Instance == null) return false;
            _ui = FindFirstObjectByType<WorldUi>();
            if (_ui == null || _ui.Stack == null || WorldGame.Instance.Player == null) return false;
            _game = WorldGame.Instance; _bound = true;
            _game.Player.bounds = 11.5f;
            var f = _game.Follow; if (f != null) f.fadeOccluders = false;
            RingSkyOn();
            if (OpenSky && _skyCam != null) Dog16Sky.HideBackdrop(UnityEngine.SceneManagement.SceneManager.GetSceneByName("Dog16"));   // ART-J
            RebuildRibbons();
            Debug.Log("D16_ROOM ready items=" + _data.Items.Count);
            return true;
        }

        // ---------------------------------------------------------------- ART-E item 17: sky over the ring

        /// <summary>ART-J: no dark backdrop wall above the hedge; the pale sky shows. Off: false (RingSky off keeps the wall too).</summary>
        public static bool OpenSky = true;

        void RingSkyOn()
        {
            if (!RingSky || _skyCam != null || _game == null || _game.Cam == null) return;
            Camera c = _game.Cam;
            _skyCam = c; _skyFlags = c.clearFlags; _skyColor = c.backgroundColor;
            c.clearFlags = CameraClearFlags.SolidColor;
            c.backgroundColor = new Color(0.66f, 0.82f, 0.97f);   // the same pale sky the home rooms use
        }

        void RingSkyOff()
        {
            if (_skyCam == null) return;
            _skyCam.clearFlags = _skyFlags; _skyCam.backgroundColor = _skyColor; _skyCam = null;
        }

        // ---------------------------------------------------------------- cards

        void Card(string who, string line, string sub, List<Btn> bs) { Card(who, line, sub, bs, 0f); }

        /// <summary>TEXT1 round 2: a card may ask for its own width (the breed book has five buttons).</summary>
        void Card(string who, string line, string sub, List<Btn> bs, float width)
        {
            _game.BeginCard();
            var l = new List<DialogButton>(); _clicks.Clear();
            foreach (Btn b in bs)
            {
                Btn cap = b;
                Action click = () => { _opened = false; if (cap.Act != null) cap.Act(); if (!_opened) { StopTyping(); _game.EndCard(); } };
                _clicks.Add(new KeyValuePair<string, Action>(cap.Label, click));
                l.Add(new DialogButton { Label = cap.Label.StartsWith("[") ? cap.Label : Ui12.Sentence(cap.Label), Ghost = cap.Ghost, OnClick = click });   // TEXT1: data words in sentence case
            }
            _opened = true;
            _ui.OpenDialog(who, line, sub, l, null, false, width > 0f ? width : bs.Count >= 4 ? 780f : 0f, 0, true);
            Dog16Answer.Fit(_ui, _typing, text => { _typed = text; if (_submit != null) _submit(); });   // CR2: the page's answer box on touch
            if (Test) Debug.Log("WT_WORLD_BUTTONS " + _ui.ButtonCentres());
        }

        bool Press(string label)
        {
            Action found = null;
            foreach (var kv in _clicks) if (kv.Key == label) { found = kv.Value; break; }
            if (found == null) return false;
            found(); return true;
        }

        string UnitName(string id) { foreach (SubjectUnit u in _data.Units) if (u.Id == id) return T(u.Name); return "Topic"; }

        /// <summary>TEXT1 (advisor 99, point 9): the file's text is lowercase; it is shown in sentence case with proper nouns kept, as for the other subjects.</summary>
        static string T(string s) { return Ui12.Question(s ?? ""); }

        // ---------------------------------------------------------------- the leader: pick what to play

        void StartCard()
        {
            _state = "menu";
            var st = Dog16Save.Read(Blob);
            Card("Club leader", "Dog bowl practice", "Rounds: " + st.Rounds + "   Ribbons: " + st.Ribbons + "   Timer: " + (st.TimerOn ? "on" : "off"),
                new List<Btn> { new Btn("Practice", () => PickDivision(Mode.Practice)), new Btn("Buzzer", () => PickDivision(Mode.Buzzer)), new Btn(st.TimerOn ? "Timer off" : "Timer on", () => { st.TimerOn = !st.TimerOn; Dog16Save.Write(Blob, st); Save(); StartCard(); }, true), new Btn("Not now", () => _state = "idle", true) });
        }

        void PickDivision(Mode m)
        {
            Card("Club leader", "Pick a division", "", new List<Btn> { new Btn("Junior", () => PickTopic(m, Division.Junior)), new Btn("Intermediate", () => PickTopic(m, Division.Intermediate)), new Btn("Back", StartCard, true) });
        }

        void PickTopic(Mode m, Division d)
        {
            var st = Dog16Save.Read(Blob); st.Intermediate = d == Division.Intermediate; Dog16Save.Write(Blob, st); Save();
            Card("Club leader", "Pick a topic", "", new List<Btn> { new Btn("Mixed", () => BeginRound(m, d, Dog16Rules.Mixed)), new Btn("One topic", () => TopicList(m, d)), new Btn("Back", () => PickDivision(m), true) });
        }

        void TopicList(Mode m, Division d)
        {
            var bs = new List<Btn>();
            foreach (SubjectUnit u in _data.Units) { string id = u.Id; bs.Add(new Btn(u.Name, () => BeginRound(m, d, id))); }
            bs.Add(new Btn("Back", () => PickTopic(m, d), true));
            Card("Club leader", "Pick a topic", "", bs);
        }

        // ---------------------------------------------------------------- a round of ten

        void BeginRound(Mode m, Division d, string unit)
        {
            var st = Dog16Save.Read(Blob);
            _mode = m; _div = d; _unit = unit;
            if (s_Seed == 0) s_Seed = SessionSeed.Start;
            _round = Dog16Rules.Draw(Dog16Askable.For(_data.Items, Dog16Answer.LeaveOut(TouchMode.On)), d, unit, ++s_Seed * 7919 + st.Answers * 31 + st.Rounds, st.Seen);
            _ri = -1; _first = _hinted = _missed = 0;
            var kinds = new Dictionary<string, int>(); foreach (SubjectQuestion q in _round) { string k = SubjectRules.KindName(q.Kind); kinds[k] = kinds.ContainsKey(k) ? kinds[k] + 1 : 1; }
            var ks = new List<string>(); foreach (var kv in kinds) ks.Add(kv.Key + "=" + kv.Value); ks.Sort(StringComparer.Ordinal);
            Debug.Log("D16_ROUND_START mode=" + m + " div=" + d + " unit=" + unit + " n=" + _round.Count + " kinds=" + string.Join(",", ks) + " levels=" + LevelList());
            NextItem();
        }

        string LevelList() { var l = new List<string>(); foreach (SubjectQuestion q in _round) l.Add(q.Level.ToString(CultureInfo.InvariantCulture)); return string.Join("", l); }

        void NextItem()
        {
            _ri++;
            if (_ri >= _round.Count) { EndRound(); return; }
            _cur = _round[_ri];
            Debug.Log("D16_ITEM i=" + _ri + " id=" + _cur.Id + " kind=" + SubjectRules.KindName(_cur.Kind) + " level=" + _cur.Level + " unit=" + _cur.Unit);
            Ask(_cur, _ri, _round.Count, _mode == Mode.Buzzer, Finished);
        }

        void Finished(int result)
        {
            if (result == 0) _first++; else if (result == 1) _hinted++; else _missed++;
            var st = Dog16Save.Read(Blob); st.Record(_cur.Id, _cur.Unit, result); Dog16Save.Write(Blob, st); Save();
            Debug.Log("D16_ANSWER id=" + _cur.Id + " result=" + result + " answers=" + st.Answers);
            NextItem();
        }

        void EndRound()
        {
            _state = "done"; _timerRun = false;
            var st = Dog16Save.Read(Blob);
            if (_mode == Mode.Buzzer) st.Buzzers++; else st.Rounds++;
            int right = _first + _hinted; bool ribbon = right >= Dog16Rules.ForRibbon && _round.Count >= Dog16Rules.RoundSize;
            if (ribbon) st.Ribbons++;
            Dog16Save.Write(Blob, st); Save(); RebuildRibbons();
            WorldTour.Game.Audio.Snd.After("job.done", 0.7f);
            Debug.Log("D16_ROUND_DONE mode=" + _mode + " right=" + right + " first=" + _first + " hinted=" + _hinted + " missed=" + _missed + " ribbon=" + (ribbon ? 1 : 0) + " rounds=" + st.Rounds + " buzzers=" + st.Buzzers + " ribbons=" + st.Ribbons);
            Debug.Log("D16_PROGRESS " + Dog16Rules.ProgressLine(st));
            Mode m = _mode; Division d = _div; string u = _unit;
            Card("Round done", "Right: " + right + " of " + _round.Count + ". First try: " + _first + ".", ribbon ? "You earned a ribbon!" : "Keep practicing!",
                new List<Btn> { new Btn("Again", () => BeginRound(m, d, u)), new Btn("Done", () => _state = "idle", true) });
            _mode = Mode.None;
        }

        void Save() { if (WorldTour.Game.Boot.Store != null) WorldTour.Game.Boot.Store.Save(); }

        // ---------------------------------------------------------------- one item, any kind

        void Ask(SubjectQuestion q, int idx, int total, bool buzzer, Action<int> done, string whoOverride = null)
        {
            _state = "item";
            bool wrong = false, revealed = false; int hints = 0; string sub = "", hintText = "";
            var removed = new HashSet<string>();
            var opts = q.Kind == SubjectKind.Choice ? Dog16Rules.Options(q, AnswerOrder.Seed(q.Id, s_Seed + idx * 31 + Dog16Save.Read(Blob).Answers * 131, 17 + idx * 13 + s_Seed)) : null;   // ART-H
            var picks = new List<string>(); var pairs = new Dictionary<string, string>(); var order = new List<string>(); int matchAt = 0;
            List<string> steps = null, rights = null;
            if (q.Kind == SubjectKind.Order) steps = SubjectRules.ShuffleNotSame(q.Steps, new System.Random(5 + idx + s_Seed).NextDouble);
            if (q.Kind == SubjectKind.Match) { var r = new List<string>(); foreach (SubjectPair p in q.Pairs) r.Add(p.Right); var rr = new System.Random(AnswerOrder.Seed(q.Id, s_Seed + idx * 31 + Dog16Save.Read(Blob).Answers * 131, 9 + idx + s_Seed)); rights = AnswerOrder.Mixed ? SubjectRules.ShuffleNotSame(r, rr.NextDouble) : SubjectRules.Shuffle(r, rr.NextDouble); }   // ART-H: never "tap them in order"
            string who = whoOverride ?? ((buzzer ? "Buzzer round" : "Club leader") + ": question " + (idx + 1) + " of " + total);
            bool timed = buzzer && Dog16Save.Read(Blob).TimerOn;
            bool ended = false;
            Action show = null;
            Action<bool> finish = null;
            finish = ok =>
            {
                if (ended) return; ended = true; StopTyping(); _timerRun = false;
                WorldTour.Game.Audio.Snd.Answer(ok);
                int result = revealed || wrong ? 2 : hints > 0 ? 1 : 0;
                string line = ok ? T(q.Explanation) : T(SubjectRules.AnswerText(q));
                Card(ok ? "Right!" : "The answer", line, ok ? q.SourceNote : T(q.Explanation) + "\n" + q.SourceNote, new List<Btn> { new Btn("Next", () => done(result)) });
                if (ok) LifeRoster.Happy();   // LIFE1
                if (Test) Debug.Log("D16_EXPLAIN id=" + q.Id + " ok=" + (ok ? 1 : 0));
            };
            Action reveal = () => { revealed = true; finish(false); };
            Action<bool> judged = ok =>
            {
                if (ok) { finish(true); return; }
                WorldTour.Game.Audio.Snd.Answer(false); wrong = true; sub = q.Kind == SubjectKind.Match ? SubjectRules.MatchCount(q, pairs) + " of " + q.Pairs.Count + " are right. " + T(q.Mistake) : q.Kind == SubjectKind.Order ? T(q.Mistake) : "Not quite. Try again.";
            };
            show = () =>
            {
                if (ended) return;
                var bs = new List<Btn>();
                string line = T(q.Prompt);
                switch (q.Kind)
                {
                    case SubjectKind.Choice:
                        foreach (string o in opts)
                        {
                            if (removed.Contains(o)) continue;
                            string cap = o;
                            bs.Add(new Btn(cap, () =>
                            {
                                if (Dog16Rules.CheckChoice(q, cap)) { Debug.Log("D16_CHECK kind=choice ok=1"); finish(true); return; }
                                WorldTour.Game.Audio.Snd.Answer(false); wrong = true; removed.Add(cap); sub = Dog16Rules.WhyNot(q, cap) != null ? T(Dog16Rules.WhyNot(q, cap)) : "Not that one. Try again."; Debug.Log("D16_CHECK kind=choice ok=0"); show();
                            }));
                        }
                        break;
                    case SubjectKind.FillIn:
                        StartTyping(() =>
                        {
                            bool ok = Dog16Rules.CheckFill(q, _typed); Debug.Log("D16_CHECK kind=fill_in ok=" + (ok ? 1 : 0));
                            if (ok) { finish(true); return; }
                            wrong = true; sub = "Not quite. Try again."; _typed = ""; show();
                        });
                        bs.Add(new Btn("Check", () => { _typed = Dog16Answer.Read(_typed); if (_submit != null) _submit(); }));
                        sub = (sub.Length > 0 ? sub + "\n" : "") + "Type your answer, then press Enter.";   // TEXT1: the scratch aid that printed the answer is gone
                        break;
                    case SubjectKind.Match:
                        line = T(q.Prompt) + "\n" + T(q.Pairs[matchAt].Left);
                        foreach (string r in rights)
                        {
                            if (pairs.ContainsValue(r)) continue;
                            string cap = r; string left = q.Pairs[matchAt].Left;
                            bs.Add(new Btn(cap, () =>
                            {
                                pairs[left] = cap; matchAt++;
                                if (matchAt >= q.Pairs.Count)
                                {
                                    bool ok = Dog16Rules.CheckMatch(q, pairs); Debug.Log("D16_CHECK kind=match ok=" + (ok ? 1 : 0));
                                    judged(ok); if (!ok) { pairs.Clear(); matchAt = 0; show(); }
                                }
                                else show();
                            }));
                        }
                        break;
                    case SubjectKind.Order:
                        foreach (string s0 in steps)
                        {
                            if (order.Contains(s0)) continue;
                            string cap = s0;
                            bs.Add(new Btn(cap, () =>
                            {
                                order.Add(cap);
                                if (order.Count >= q.Steps.Count)
                                {
                                    bool ok = Dog16Rules.CheckOrder(q, order); Debug.Log("D16_CHECK kind=order ok=" + (ok ? 1 : 0));
                                    judged(ok); if (!ok) { order.Clear(); steps = SubjectRules.ShuffleNotSame(q.Steps, new System.Random(31 + idx + order.Count + s_Seed++).NextDouble); show(); }
                                }
                                else show();
                            }));
                        }
                        if (order.Count > 0 && order.Count < q.Steps.Count) sub = "So far: " + string.Join(" > ", order);
                        break;
                }
                if (hints < 2) bs.Add(new Btn("Hint " + (hints + 1), () => { hintText = (hints == 0 ? "" : hintText + "\n") + T(q.Hints[hints]); sub = hintText; hints++; Debug.Log("D16_HINT n=" + hints); show(); }, true));
                if (wrong) bs.Add(new Btn("Show answer", reveal, true));
                if (buzzer) bs.Add(new Btn("Read again", () => { ReadAloud.Say(q.Prompt); show(); }, true));
                CardKeys.StayOnEscape();   // CR1
                Card(who, line, sub, bs);
            };
            if (buzzer) { ReadAloud.Say(q.Prompt); Debug.Log("D16_READ id=" + q.Id + " text=" + q.Prompt.Replace(' ', '_')); }
            if (timed) { _timerEnd = Time.realtimeSinceStartup + Dog16Rules.BuzzSeconds; _timerRun = true; _onTimeout = () => { if (!ended) { Debug.Log("D16_TIMEOUT id=" + q.Id); revealed = true; finish(false); } }; }
            else { _timerRun = false; _onTimeout = null; }
            show();
        }
        Action _onTimeout;

        // ---------------------------------------------------------------- typing (a fill-in answer)

        void StartTyping(Action submit)
        {
            CardKeys.Typing = () => this != null && _typing && !TouchMode.On;   // CR1
            _submit = submit; _typed = "";
            Dog16Answer.Clear();   // CR2
            if (!_typing) { _typing = true; var k = Dog16Answer.Box ? null : Keyboard.current; if (k != null) k.onTextInput += OnText; }
        }

        void StopTyping()
        {
            if (_typing) { var k = Keyboard.current; if (k != null) k.onTextInput -= OnText; }
            _typing = false; _submit = null; _typed = "";
            Dog16Answer.Close();   // CR2
            if (_ui != null) _ui.SetPin("d16_typed", "", Vector2.zero, false);
        }

        void OnText(char c)
        {
            if (!_typing) return;
            if (c == '\b') { if (_typed.Length > 0) _typed = _typed.Substring(0, _typed.Length - 1); }
            else if (c == '\n' || c == '\r') { if (_submit != null) _submit(); }
            else if (!char.IsControl(c) && _typed.Length < 60) _typed += c;
        }

        // ---------------------------------------------------------------- the study corner: flip cards

        void StudyTopics()
        {
            _state = "study";
            var bs = new List<Btn> { new Btn("Breed book", () => BookCard(0)), new Btn("All topics", () => StudyCards(Dog16Rules.Mixed)) };
            foreach (SubjectUnit u in _data.Units) { string id = u.Id; bs.Add(new Btn(u.Name, () => StudyCards(id))); }
            bs.Add(new Btn("Not now", () => _state = "idle", true));
            Card("Study corner", "Pick a topic", "", bs);
        }

        void StudyCards(string unit)
        {
            var list = new List<SubjectQuestion>();
            foreach (SubjectQuestion q in _data.Items) if (unit == Dog16Rules.Mixed || q.Unit == unit) list.Add(q);
            if (s_Seed == 0) s_Seed = SessionSeed.Start;
            list = SubjectRules.Shuffle(list, new System.Random(++s_Seed).NextDouble);
            if (list.Count > 40) list.RemoveRange(40, list.Count - 40);
            Debug.Log("D16_STUDY unit=" + unit + " cards=" + list.Count);
            StudyCard(list, 0, false);
        }

        void StudyCard(List<SubjectQuestion> l, int i, bool back)
        {
            if (i >= l.Count) { _state = "idle"; return; }
            SubjectQuestion q = l[i];
            var bs = new List<Btn>();
            if (!back) bs.Add(new Btn("Flip", () => StudyCard(l, i, true)));
            else bs.Add(new Btn("Flip back", () => StudyCard(l, i, false)));
            bs.Add(new Btn("Next card", () => StudyCard(l, i + 1, false)));
            if (i > 0) bs.Add(new Btn("Previous", () => StudyCard(l, i - 1, false), true));
            bs.Add(new Btn("Done", () => _state = "idle", true));
            WorldTour.Game.Audio.Snd.Play("page.turn");
            Card("Card " + (i + 1) + " of " + l.Count, back ? T(SubjectRules.AnswerText(q)) : T(q.Prompt), back ? T(q.Explanation) + "\n" + q.SourceNote : UnitName(q.Unit), bs);
            if (Test) Debug.Log("D16_CARD i=" + i + " back=" + (back ? 1 : 0) + " id=" + q.Id);
        }

        // ---------------------------------------------------------------- the ribbon wall

        void RibbonCard()
        {
            var st = Dog16Save.Read(Blob);
            Card("Ribbon wall", "Ribbons: " + st.Ribbons, "Rounds: " + st.Rounds + "   Buzzer rounds: " + st.Buzzers + "   Ring ribbons: " + st.RingRibbons.Count + " of " + Dog16Ring.RibbonIds.Length, new List<Btn> { new Btn("OK", null) });
        }

        // ---------------------------------------------------------------- DOG16B: the breed book

        /// <summary>One page of the breed book: Bellatrix first, then the town dogs in the file's order. A dog she has not met is a locked page.</summary>
        /// TEXT1 round 2: a page has two sides, like the study cards, so the words fit the card: the front is what the dog was bred for and where it comes from, the back ([flip]) is the fact and the book page.
        void BookCard(int i) { BookCard(i, false); }

        void BookCard(int i, bool back)
        {
            _state = "book";
            var cards = _breeds.Cards;
            if (cards.Count == 0) { Card("Breed book", "No cards yet.", "", new List<Btn> { new Btn("Done", () => _state = "idle", true) }); return; }
            i = Mathf.Clamp(i, 0, cards.Count - 1);
            BreedCard c = cards[i]; var st = Dog16Save.Read(Blob);
            bool met = Dog16Breeds.IsMet(c.Id, st.Met);
            var bs = new List<Btn>();
            if (met) bs.Add(back ? new Btn("Flip back", () => BookCard(i, false), true) : new Btn("Flip", () => BookCard(i, true), true));
            if (i < cards.Count - 1) bs.Add(new Btn("Next card", () => BookCard(i + 1)));
            if (i > 0) bs.Add(new Btn("Previous", () => BookCard(i - 1), true));
            bs.Add(new Btn("Study corner", StudyTopics, true));
            bs.Add(new Btn("Done", () => _state = "idle", true));
            string who = "Breed book, page " + (i + 1) + " of " + cards.Count + ". Dogs met: " + _breeds.MetCount(st.Met) + " of " + cards.Count;
            float w = bs.Count >= 5 ? 1000f : 0f;
            if (met && !back) Card(who, c.Name + ": " + T(c.Breed) + ", " + T(c.GroupText), T("bred for: " + c.BredFor + ".\nwhere it comes from: " + c.Origin + "."), bs, w);   // TEXT1: the real card, front
            else if (met) Card(who, c.Name + ": " + T(c.Breed) + ", " + T(c.GroupText), T(c.Fact) + "\n" + c.SourceNote, bs, w);   // back: the fact and the book page
            else Card(who, "Not met yet", "Find this dog in town to open the page.", bs, w);
            Debug.Log("D16_BOOK i=" + i + " id=" + c.Id + " met=" + (met ? 1 : 0) + " group=" + c.Group + " of=" + cards.Count + " metcount=" + _breeds.MetCount(st.Met) + " side=" + (back ? "back" : "front"));
        }

        void RebuildRibbons()
        {
            if (ribbonRoot == null) return;
            for (int i = ribbonRoot.childCount - 1; i >= 0; i--) Destroy(ribbonRoot.GetChild(i).gameObject);
            int n = Mathf.Min(Dog16Save.Read(Blob).Ribbons, 16);
            Color[] cols = { new Color(0.30f, 0.52f, 0.80f), new Color(0.78f, 0.28f, 0.24f), new Color(0.95f, 0.78f, 0.28f), new Color(0.40f, 0.68f, 0.40f) };
            for (int i = 0; i < n; i++)
            {
                var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = "Ribbon_" + i;
                var c = g.GetComponent<Collider>(); if (c != null) Destroy(c);
                g.transform.SetParent(ribbonRoot, false); g.transform.localPosition = new Vector3(0, 0.55f - (i / 8) * 0.7f, -1.5f + (i % 8) * 0.42f); g.transform.localScale = new Vector3(0.06f, 0.5f, 0.2f);
                var r = g.GetComponent<Renderer>(); if (ribbonMat != null) r.sharedMaterial = ribbonMat;
                var pb = new MaterialPropertyBlock(); pb.SetColor("_BaseColor", cols[i % 4]); pb.SetColor("_Color", cols[i % 4]); r.SetPropertyBlock(pb);
            }
            // DOG16B: the ring ribbons, a rosette each on the bottom row (a disc and two tails)
            var rr = Dog16Save.Read(Blob).RingRibbons;
            for (int i = 0; i < rr.Count; i++)
            {
                int k = Array.IndexOf(Dog16Ring.RibbonIds, rr[i]); Color col = cols[(k < 0 ? i : k) % 4];
                var disc = Dog16Disc.Make("RingRibbon_" + rr[i], ribbonRoot);
                 disc.transform.localPosition = new Vector3(0, -1.0f, -1.2f + i * 0.8f); disc.transform.localRotation = Quaternion.Euler(0, 0, 90f); disc.transform.localScale = new Vector3(0.4f, 0.03f, 0.4f);
                Tint(disc, col);
                for (int t = 0; t < 2; t++)
                {
                    var tail = GameObject.CreatePrimitive(PrimitiveType.Cube); tail.name = "RingRibbonTail_" + rr[i];
                    var tc = tail.GetComponent<Collider>(); if (tc != null) Destroy(tc);
                    tail.transform.SetParent(ribbonRoot, false); tail.transform.localPosition = new Vector3(0, -1.35f, -1.2f + i * 0.8f + (t == 0 ? -0.08f : 0.08f)); tail.transform.localScale = new Vector3(0.04f, 0.3f, 0.1f); tail.transform.localRotation = Quaternion.Euler(t == 0 ? 8f : -8f, 0, 0);
                    Tint(tail, col);
                }
            }
        }

        void Tint(GameObject g, Color c)
        {
            var r = g.GetComponent<Renderer>(); if (r == null) return;
            if (ribbonMat != null) r.sharedMaterial = ribbonMat;
            var pb = new MaterialPropertyBlock(); pb.SetColor("_BaseColor", c); pb.SetColor("_Color", c); r.SetPropertyBlock(pb);
        }

        // ---------------------------------------------------------------- DOG16B: the ring walk and the agility run

        RingRun _run; Transform _markRoot; readonly List<Transform> _discs = new List<Transform>(), _poles = new List<Transform>();
        List<SubjectQuestion> _ringItems; bool _timeUpShown;

        void RingCard()
        {
            _state = "ringmenu";
            var st = Dog16Save.Read(Blob);
            var bs = new List<Btn>();
            if (_run != null) bs.Add(new Btn("Stop the walk", () => StopRun("stopped"), true));
            foreach (RingKind k in new[] { RingKind.DownBack, RingKind.Triangle, RingKind.AgilityCalm, RingKind.AgilityTimed }) { RingKind kk = k; bs.Add(new Btn(Dog16Ring.Make(k).Name, () => StartRun(kk))); }
            bs.Add(new Btn("Not now", () => _state = "idle", true));
            Card("Ring steward", "Ring walk", "Ring ribbons: " + st.RingRibbons.Count + " of " + Dog16Ring.RibbonIds.Length + "   Agility runs: " + st.AgilityRuns + "   Ring walks: " + st.RingWalks, bs);
        }

        void StartRun(RingKind k)
        {
            ClearRun();
            RingCourse c = Dog16Ring.Make(k);
            _run = new RingRun(c); _timeUpShown = false; _ringItems = null;
            if (c.Questions)
            {
                var st = Dog16Save.Read(Blob);
                if (s_Seed == 0) s_Seed = SessionSeed.Start;
                _ringItems = Dog16Rules.Draw(Dog16Askable.For(_data.Items, Dog16Answer.LeaveOut(TouchMode.On)), st.Intermediate ? Division.Intermediate : Division.Junior, Dog16Rules.Mixed, ++s_Seed * 6151 + st.Answers * 17 + st.RingWalks, st.Seen, c.Stations.Length);
            }
            BuildMarkers(); UpdateMarkers(); _state = "ring";
            Debug.Log("D16_RING_START kind=" + k + " id=" + c.Id + " stations=" + c.Stations.Length + " questions=" + (c.Questions ? _ringItems.Count : 0) + " limit=" + c.Limit.ToString("F0", CultureInfo.InvariantCulture));
        }

        void ClearRun()
        {
            _run = null; _ringItems = null;
            if (_markRoot != null) Destroy(_markRoot.gameObject);
            _markRoot = null; _discs.Clear(); _poles.Clear();
            if (_ui != null) { _ui.SetPin("d16_st", "", Vector2.zero, false); _ui.SetPin("d16_timer", "", Vector2.zero, false); }
        }

        void StopRun(string why) { if (_run == null) return; Debug.Log("D16_RING_STOP why=" + why + " at=" + _run.Next + "/" + _run.Course.Stations.Length); ClearRun(); _state = "idle"; }

        void BuildMarkers()
        {
            _markRoot = new GameObject("RingMarkers").transform;
            foreach (Vector2 v in _run.Course.Stations)
            {
                var disc = Dog16Disc.Make("StationPin", _markRoot);
                 disc.transform.position = new Vector3(v.x, 0.03f, v.y); _discs.Add(disc.transform);
                var pole = GameObject.CreatePrimitive(PrimitiveType.Cube); pole.name = "StationPole";
                var pc = pole.GetComponent<Collider>(); if (pc != null) Destroy(pc);
                pole.transform.SetParent(_markRoot, false); pole.transform.position = new Vector3(v.x, 0.6f, v.y); pole.transform.localScale = new Vector3(0.1f, 1.2f, 0.1f); _poles.Add(pole.transform);
            }
        }

        void UpdateMarkers()
        {
            if (_run == null) return;
            for (int i = 0; i < _discs.Count; i++)
            {
                bool done = i < _run.Next, next = i == _run.Next;
                Color col = done ? new Color(0.40f, 0.68f, 0.40f) : next ? new Color(0.95f, 0.78f, 0.28f) : new Color(0.65f, 0.67f, 0.70f);
                float r = next ? 1.3f : 0.9f;
                _discs[i].localScale = new Vector3(r, 0.03f, r); _poles[i].localScale = new Vector3(0.1f, next ? 1.8f : done ? 0.5f : 1.0f, 0.1f); _poles[i].position = new Vector3(_poles[i].position.x, (next ? 1.8f : done ? 0.5f : 1.0f) * 0.5f, _poles[i].position.z);
                Tint(_discs[i].gameObject, col); Tint(_poles[i].gameObject, col);
            }
        }

        float _clockAt, _held;   // CR2

        void RunUpdate(Vector3 p)
        {
            if (_run == null) return;
            if (_run.Course.Limit > 0f && _game.IsFree && _held <= 0f) _run.Tick(Time.unscaledDeltaTime);   // CR2
            Camera cam = _game.Cam;
            if (_run.Done) return;
            if (cam != null)
            {
                Vector2 t = _run.Target; Vector3 sp = cam.WorldToScreenPoint(new Vector3(t.x, 2.1f, t.y));
                _ui.SetPin("d16_st", (_run.Next + 1) + "/" + _run.Course.Stations.Length, sp, sp.z > 0f && _game.IsFree);
            }
            if (_run.Course.Limit > 0f && _game.IsFree) _ui.SetPin("d16_timer", Mathf.CeilToInt(_run.Left).ToString(), new Vector2(Screen.width * 0.5f, Screen.height - 70f), true);
            if (!_game.IsFree) return;
            if (_run.TimedOut) { if (!_timeUpShown) { _timeUpShown = true; TimeUp(); } return; }
            if (_run.AtStation(new Vector2(p.x, p.z))) Reached();
        }

        void Reached()
        {
            int i = _run.Next;
            Debug.Log("D16_RING_STATION kind=" + _run.Course.Id + " i=" + i + " of=" + _run.Course.Stations.Length);
            WorldTour.Game.Audio.Snd.Play("dog.station");
            if (!_run.Course.Questions) { if (_run.Advance()) Complete(); else UpdateMarkers(); return; }
            SubjectQuestion q = _ringItems != null && i < _ringItems.Count ? _ringItems[i] : null;
            if (q == null) { if (_run.Advance(0)) Complete(); else UpdateMarkers(); return; }
            _cur = q;
            Debug.Log("D16_RING_ITEM i=" + i + " id=" + q.Id + " kind=" + SubjectRules.KindName(q.Kind) + " level=" + q.Level);
            Ask(q, i, _run.Course.Stations.Length, false, result =>
            {
                var st = Dog16Save.Read(Blob); st.Record(q.Id, q.Unit, result); Dog16Save.Write(Blob, st); Save();
                Debug.Log("D16_ANSWER id=" + q.Id + " result=" + result + " answers=" + st.Answers + " ring=1");
                if (_run != null && _run.Advance(result)) Complete(); else UpdateMarkers();
            }, "Ring steward: station " + (i + 1) + " of " + _run.Course.Stations.Length);
        }

        void TimeUp()
        {
            Debug.Log("D16_RING_TIMEUP kind=" + _run.Course.Id + " at=" + _run.Next);
            ClearRun(); _state = "idle";
            Card("Time is up", "No ribbon this time.", "Try the calm run, or try again.", new List<Btn> { new Btn("Again", () => StartRun(RingKind.AgilityTimed)), new Btn("Calm run", () => StartRun(RingKind.AgilityCalm)), new Btn("Done", () => _state = "idle", true) });
        }

        void Complete()
        {
            RingRun run = _run; RingCourse c = run.Course;
            var st = Dog16Save.Read(Blob);
            string rid = run.RibbonEarned; bool isNew = false, rosette = false;
            if (c.Agility) { st.AgilityRuns++; int tenths = Mathf.Max(1, Mathf.RoundToInt(run.Elapsed * 10f)); if (st.BestAgility == 0 || tenths < st.BestAgility) st.BestAgility = tenths; } else st.RingWalks++;
            if (rid.Length > 0 && !st.RingRibbons.Contains(rid)) { st.RingRibbons.Add(rid); isNew = true; }
            if (rid.Length > 0 && !st.Rosette && Blob != null && HomeRules.Grant(Blob, HomeCatalogue.Dog16RosetteId)) { st.Rosette = true; rosette = true; }
            Dog16Save.Write(Blob, st); Save(); RebuildRibbons();
            Debug.Log("D16_RING_DONE kind=" + c.Id + " secs=" + run.Elapsed.ToString("F1", CultureInfo.InvariantCulture) + " ribbon=" + (rid.Length > 0 ? 1 : 0) + " new=" + (isNew ? 1 : 0) + " rosette=" + (rosette ? 1 : 0) + " ringribbons=" + st.RingRibbons.Count + " walks=" + st.RingWalks + " runs=" + st.AgilityRuns);
            Debug.Log("D16_PROGRESS " + Dog16Rules.ProgressLine(st));
            RingKind k = c.Kind; ClearRun(); _state = "idle";
            Card("Walk done", c.Name + " done." + (c.Agility ? " Time: " + (run.Elapsed).ToString("F0", CultureInfo.InvariantCulture) + " seconds." : ""), isNew ? "A new ribbon is on the wall!" + (rosette ? " A rosette for your home, too!" : "") : "That ribbon is already on the wall.",
                new List<Btn> { new Btn("Again", () => StartRun(k)), new Btn("Done", () => _state = "idle", true) });
        }

        // ---------------------------------------------------------------- the ring door

        IEnumerator Through(bool toRing)
        {
            _state = "door"; ClearRun();
            _game.BeginCard();
            if (_ui != null) _ui.FadeTo(0.9f, 0.15f);
            yield return new WaitForSecondsRealtime(0.25f);
            Transform t = toRing ? ringIn : roomIn;
            _game.Player.Place(new Vector3(t.position.x, 0, t.position.z));
            if (_game.Dog != null) _game.Dog.transform.position = new Vector3(t.position.x + 0.8f, 0, t.position.z);
            yield return new WaitForSecondsRealtime(0.15f);
            if (_ui != null) _ui.FadeTo(0f, 0.2f);
            _game.EndCard(); _state = "idle";
            Debug.Log("D16_DOOR to=" + (toRing ? "ring" : "club"));
        }

        // ---------------------------------------------------------------- every frame

        void Update()
        {
            if (!TryBind() || _game.Player == null) return;
            float now = Time.realtimeSinceStartup;   // CR2: nothing counts under the turn card or while the page slept
            _held = Dog16Clock.Held(now - _clockAt, TouchControls.Instance != null && TouchControls.Instance.Portrait); _clockAt = now;
            if (_timerRun) _timerEnd += _held;
            if (_timerRun && _ui.DialogOpen)
            {
                float left = _timerEnd - Time.realtimeSinceStartup;
                _ui.SetPin("d16_timer", Mathf.Max(0, Mathf.CeilToInt(left)).ToString(), new Vector2(Screen.width * 0.5f, Screen.height - 70f), true);
                if (left <= 0f && _onTimeout != null) { _timerRun = false; var a = _onTimeout; _onTimeout = null; a(); }
            }
            else if (_run == null || _run.Course.Limit <= 0f) _ui.SetPin("d16_timer", "", Vector2.zero, false);
            if (_typing && _ui.DialogOpen && !Dog16Answer.Showing) _ui.SetPin("d16_typed", _typed.Length > 0 ? _typed : "...", new Vector2(Screen.width * 0.5f, Screen.height * 0.22f), true);
            else _ui.SetPin("d16_typed", "", Vector2.zero, false);
            if (_typing && Keyboard.current != null && Keyboard.current.enterKey.wasPressedThisFrame && _submit != null) _submit();
            Camera cam = _game.Cam; if (cam == null) return;
            if (!_game.IsFree) { _ui.SetPin("d16_e", "", Vector2.zero, false); return; }
            Vector3 p = _game.Player.transform.position;
            RunUpdate(p);
            Transform best = null; string bverb = ""; Action bact = null; float bd = 99f;
            Consider(p, leaderSpot, "practice", StartCard, ref best, ref bverb, ref bact, ref bd);
            Consider(p, studySpot, "study", StudyTopics, ref best, ref bverb, ref bact, ref bd);
            Consider(p, ribbonSpot, "ribbons", RibbonCard, ref best, ref bverb, ref bact, ref bd);
            Consider(p, stewardSpot, "ring walk", RingCard, ref best, ref bverb, ref bact, ref bd);
            Consider(p, ringDoorSpot, "ring", () => StartCoroutine(Through(true)), ref best, ref bverb, ref bact, ref bd);
            Consider(p, ringBackSpot, "inside", () => StartCoroutine(Through(false)), ref best, ref bverb, ref bact, ref bd);
            Consider(p, doorSpot, "leave", () => { _ui.SetPin("d16_e", "", Vector2.zero, false); _game.LeaveInterior(); }, ref best, ref bverb, ref bact, ref bd);
            if (best == null || bd > 2.4f) { _ui.SetPin("d16_e", "", Vector2.zero, false); return; }
            Vector3 sp2 = cam.WorldToScreenPoint(best.position + Vector3.up * 1.8f);
            WorldInput.OfferE("d16", bd, bverb, new Vector2(sp2.x, sp2.y), false);
            _ui.SetPin("d16_e", WorldInput.EText("d16", bverb), sp2, sp2.z > 0f);
            Keyboard k = Keyboard.current;
            if (k != null && k.eKey.wasPressedThisFrame && WorldInput.EWins("d16")) { _ui.SetPin("d16_e", "", Vector2.zero, false); bact(); }
        }

        static void Consider(Vector3 p, Transform t, string verb, Action act, ref Transform best, ref string bverb, ref Action bact, ref float bd)
        {
            if (t == null) return;
            float d = Flat(p, t.position);
            if (d < bd) { best = t; bverb = verb; bact = act; bd = d; }
        }

        static float Flat(Vector3 a, Vector3 b) { a.y = 0; b.y = 0; return Vector3.Distance(a, b); }

        // ---------------------------------------------------------------- test hook (only with ?wt_test)

        bool Hook(string cmd)
        {
            if (!Test) return false;
            if (cmd == "state") { Debug.Log("D16_STATE s=" + _state + " ri=" + _ri + " dialog=" + (_ui != null && _ui.DialogOpen ? 1 : 0) + " typing=" + (_typing ? 1 : 0) + " timer=" + (_timerRun ? 1 : 0) + " items=" + _data.Items.Count); return true; }
            if (cmd == "fast") { _fast = true; return true; }
            if (cmd.StartsWith("press:")) { Debug.Log("D16_PRESS " + cmd.Substring(6) + " " + (Press(cmd.Substring(6)) ? "ok" : "none")); return true; }
            if (cmd.StartsWith("type:")) { _typed = cmd.Substring(5); return true; }
            if (cmd == "buttons") { var l = new List<string>(); foreach (var kv in _clicks) l.Add(kv.Key.Replace(' ', '_')); Debug.Log("D16_BUTTONS " + string.Join(" ", l)); return true; }
            if (cmd == "auto") { Debug.Log("D16_AUTO " + Auto()); return true; }
            if (cmd == "wrongone") { Debug.Log("D16_WRONGONE " + WrongOne()); return true; }
            if (cmd == "cur") { if (_cur != null) Debug.Log("D16_CUR id=" + _cur.Id + " kind=" + SubjectRules.KindName(_cur.Kind) + " answer=" + AnswerOf(_cur).Replace(' ', '_')); return true; }
            if (cmd == "save") { var st = Dog16Save.Read(Blob); Debug.Log("D16_SAVE rounds=" + st.Rounds + " buzz=" + st.Buzzers + " ans=" + st.Answers + " first=" + st.FirstTry + " hint=" + st.Hinted + " miss=" + st.Missed + " ribbons=" + st.Ribbons + " met=" + st.Met.Count + " rr=" + st.RingRibbons.Count + " rw=" + st.RingWalks + " ag=" + st.AgilityRuns + " ros=" + (st.Rosette ? 1 : 0) + " home=" + (Blob != null && HomeRules.Count(Blob, HomeCatalogue.Dog16RosetteId) > 0 ? 1 : 0) + " timer=" + (st.TimerOn ? 1 : 0) + " seen=" + st.Seen.Count + " key=" + (Blob != null && Blob.Extra != null && Blob.Extra["dog16"] != null ? 1 : 0)); return true; }
            if (cmd.StartsWith("ringstart:")) { RingKind? k = Dog16Ring.KindOf(cmd.Substring(10)); if (k.HasValue) StartRun(k.Value); Debug.Log("D16_RINGSTART " + (k.HasValue ? "ok" : "none")); return true; }
            if (cmd == "ringnext") { if (_run == null || _run.Done) { Debug.Log("D16_RINGNEXT none"); return true; } Vector2 t = _run.Target; _game.Player.Place(new Vector3(t.x, 0, t.y)); if (_game.Dog != null) _game.Dog.transform.position = new Vector3(t.x + 0.8f, 0, t.y); Debug.Log("D16_RINGNEXT " + _run.Next); return true; }
            if (cmd.StartsWith("ringtime:")) { if (_run != null) _run.Tick(float.Parse(cmd.Substring(9), CultureInfo.InvariantCulture)); return true; }
            if (cmd == "ringstate") { Debug.Log("D16_RINGSTATE active=" + (_run != null ? 1 : 0) + " kind=" + (_run != null ? _run.Course.Id : "") + " next=" + (_run != null ? _run.Next : -1) + " of=" + (_run != null ? _run.Course.Stations.Length : 0) + " timedout=" + (_run != null && _run.TimedOut ? 1 : 0) + " left=" + (_run != null ? _run.Left.ToString("F0", CultureInfo.InvariantCulture) : "0") + " state=" + _state); return true; }
            if (cmd == "ringstop") { StopRun("hook"); return true; }
            if (cmd == "book") { Debug.Log("D16_BOOKSTATE cards=" + _breeds.Cards.Count + " met=" + _breeds.MetCount(Dog16Save.Read(Blob).Met)); return true; }
            if (cmd == "spots") { Debug.Log("D16_SPOTS steward=" + V(stewardSpot) + " leader=" + V(leaderSpot) + " study=" + V(studySpot) + " ribbon=" + V(ribbonSpot) + " ringdoor=" + V(ringDoorSpot) + " ringback=" + V(ringBackSpot) + " door=" + V(doorSpot)); return true; }
            return false;
        }

        static string AnswerOf(SubjectQuestion q) { return q.Kind == SubjectKind.FillIn ? q.Accepted[0] : SubjectRules.AnswerText(q); }

        // the right move for the item on screen, taken through the same buttons a click uses
        string Auto()
        {
            if (_cur == null || _state != "item") return "no item";
            SubjectQuestion q = _cur; int guard = 0;
            while (_state == "item" && _cur == q && guard++ < 12)
            {
                switch (q.Kind)
                {
                    case SubjectKind.Choice: Press(q.Answer); break;
                    case SubjectKind.FillIn: _typed = q.Accepted[0]; Press("Check"); break;
                    case SubjectKind.Match: foreach (SubjectPair pr in q.Pairs) Press(pr.Right); break;
                    case SubjectKind.Order: foreach (string s in q.Steps) Press(s); break;
                }
                break;
            }
            return "kind=" + SubjectRules.KindName(q.Kind);
        }

        string WrongOne()
        {
            if (_cur == null) return "no item";
            SubjectQuestion q = _cur;
            switch (q.Kind)
            {
                case SubjectKind.Choice: return Press(q.Wrong[0].Text) ? "ok" : "none";
                case SubjectKind.FillIn: _typed = "zzz"; return Press("Check") ? "ok" : "none";
                case SubjectKind.Match: for (int i = 0; i < q.Pairs.Count; i++) Press(q.Pairs[(i + 1) % q.Pairs.Count].Right); return "ok";
                case SubjectKind.Order: { var s = new List<string>(q.Steps); s.Reverse(); foreach (string x in s) Press(x); return "ok"; }
            }
            return "none";
        }

        static string V(Transform t) { return t == null ? "null" : t.position.x.ToString("F2", CultureInfo.InvariantCulture) + ":" + t.position.z.ToString("F2", CultureInfo.InvariantCulture); }
    }
}
