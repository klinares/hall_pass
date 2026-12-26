using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WorldTour.Core.Data;
using WorldTour.Core.Maths;
using WorldTour.Core.Meta;
using WorldTour.Core.Progress;
using WorldTour.Core.Shows;
using WorldTour.Core.Subjects;
using WorldTour.Game.Audio;
using WorldTour.Game.Data;
using WorldTour.Game.Modes;
using WorldTour.Game.Mascot;
using WorldTour.Game.Meta;
using WorldTour.Game.Motion;
using WorldTour.Game.Save;
using WorldTour.Game.Ui;
using WorldTour.Game.Util;

namespace WorldTour.Game.Show
{
    /// <summary>A mode's drawing for one song (world_tour/modes/*: <c>render(ctx)</c>).</summary>
    public interface ISongMode
    {
        void Render(SongContext ctx);
    }

    /// <summary>What to play. Build one and call <see cref="ShowScreen.Open"/>.</summary>
    public sealed class ShowRequest
    {
        /// <summary>The mode id ("remix").</summary>
        public string ModeId = "remix";
        /// <summary>The venue the show is at (passed to the summary and the eyebrow).</summary>
        public string VenueId = Venues.First;
        /// <summary>The week whose words are played.</summary>
        public Week Week;
        /// <summary>Songs already chosen (the encore); null = pick from the week (show.js pickWords).</summary>
        public List<ShowItem> Items;
        public bool Encore;
        /// <summary>Phase 8.1: how many songs to pick; null = the full show (Scoring.ShowLength). A gig in the 3D world passes 3 to 5.</summary>
        public int? Length;
        /// <summary>Phase 8.1: a short gig (see ShowSetup.Gig).</summary>
        public bool Gig;
        /// <summary>Seed for every random choice in the show; null = a new one from the clock. Tests pass one.</summary>
        public long? Seed;
        /// <summary>The save; null = Boot.Store, or an unsaved fresh save if there is none (Main opened alone).</summary>
        public SaveStore Store;
        /// <summary>12X: replaces the top bar's eyebrow (mode and venue) when set, e.g. a jam battle on the hub.</summary>
        public string Eyebrow;
        /// <summary>12X: when set, the song counter reads "word n" with no "of m", e.g. "answer 2".</summary>
        public string SongWord;
    }

    /// <summary>What the ticket screen (2.6) needs when a show ends.</summary>
    public sealed class ShowResult
    {
        public ShowRequest Request;
        public ShowSummary Summary;
        /// <summary>Venues unlocked during the show, in order (show.js G.unlocks).</summary>
        public List<Venue> Unlocks = new List<Venue>();
        /// <summary>Journal stickers earned by this show (show.js:222 awardStickers).</summary>
        public List<Milestone> Stickers = new List<Milestone>();
        /// <summary>The finished engine, for <see cref="ShowScreen.OpenEncore"/>.</summary>
        public ShowEngine Engine;
        public Week Week;
    }

    /// <summary>
    /// The show: world_tour/js/show.js mountShow on Unity. It picks the week's words, runs a ShowEngine over them, saves
    /// through ProgressRules.Attach (fans, words, history, stickers, as the JS does through progress.js), draws the top
    /// bar (quit, eyebrow, song number, fans, streak) and the song pips from engine state, and mounts the mode for each
    /// song. When the show ends it raises <see cref="Finished"/> with the summary, unlocks and stickers.
    /// The dog (2.3) follows <see cref="EngineReady"/>, <see cref="Said"/> and <see cref="NudgeDue"/>, and sits in
    /// <see cref="CoachArea"/>.
    /// Log lines for the browser tests: WT_SHOW_START, WT_SONG, WT_SONG_RESULT, WT_SHOW_DONE.
    /// </summary>
    public sealed class ShowScreen : GameScreen
    {
        /// <summary>Where <see cref="Open"/> looks for the prefab (made by the ShowScreenBuilder Editor script).</summary>
        public const string PrefabResource = "Screens/Screen_Show";
        /// <summary>show.js:118 the idle hint nudge.</summary>
        public const float NudgeSeconds = 15f;

        [SerializeField] StickerButton buttonPrefab;
        [Tooltip("show.js:75: the bolt sticker on the streak chip (stickers/bolt_sm).")]
        [SerializeField] Sprite streakIcon;
        [Tooltip("studio.js:20: the vinyl sticker on the record button (stickers/vinyl).")]
        [SerializeField] Sprite recordSticker;
        [Tooltip("fx.js toast: the shout preset (white face, ink outline) for the win word. Null = plain ink text.")]
        [SerializeField] Material shout;
        [Tooltip("The map's sprite set (stickers by name): the merch table's item stickers.")]
        [SerializeField] WorldTour.Game.Map.MapArt art;

        /// <summary>The record button's art for studio session, or null (a plain disc is drawn).</summary>
        internal Sprite RecordStickerSprite { get { return recordSticker; } }

        /// <summary>The map's sprites, or null (the merch table then draws its items without stickers).</summary>
        internal WorldTour.Game.Map.MapArt ArtAsset { get { return art; } }

        /// <summary>Raised for every show screen that starts a show, so the dog can follow without a scene reference.</summary>
        public static event Action<ShowScreen> Started;

        /// <summary>The engine is built and about to start (subscribe to its Raised here).</summary>
        public event Action<ShowEngine, Func<double>> EngineReady;
        /// <summary>A mode's line for the dog's bubble (ctx.say), with a pose id or null.</summary>
        public event Action<string, string> Said;
        /// <summary>15 s without a hint while one is available (show.js armNudge): the dog suggests the bulb.</summary>
        public event Action NudgeDue;
        /// <summary>The show is over and saved.</summary>
        public event Action<ShowResult> Finished;

        public ShowEngine Engine { get; private set; }
        public ShowRequest Request { get; private set; }
        public RectTransform CoachArea { get; private set; }
        public SaveBlob Save { get; private set; }

        private SaveStore _store;
        private readonly SaveThrottle _throttle = new SaveThrottle();
        private Func<double> _random;
        private ShowResult _result;
        private SongContext _song;
        private Func<int, bool> _hintApply;
        private ShowButton _hintButton;
        private bool _hintBlocked;
        private float _nudgeAt = -1;
        private RectTransform _play, _pips;
        private CompactFit _fit;
        private ShowCrowd _crowd;
        private TMP_Text _songNo, _fans, _streak;
        private readonly List<Image> _pipImages = new List<Image>();

        private void Awake() { Hud.ShowScreenChanged(true); }
        private void OnDestroy() { Hud.ShowScreenChanged(false); }

        // ---------- opening ----------

        /// <summary>
        /// Starts a show on a new screen: pushed on top (from the venue card, so quitting goes back to it, as the web
        /// quit button does), or replacing the top screen (from the ticket: play again, encore), so screens don't pile up.
        /// </summary>
        public static ShowScreen Open(ScreenStack stack, ShowRequest request, bool replaceTop = false)
        {
            if (stack == null) throw new ArgumentNullException(nameof(stack));
            ShowScreen prefab = Resources.Load<ShowScreen>(PrefabResource);
            GameObject template = null;
            if (prefab == null)
            {
                template = new GameObject("Screen_Show", typeof(RectTransform), typeof(CanvasGroup));
                template.SetActive(false);
                prefab = template.AddComponent<ShowScreen>();
            }
            ShowScreen s = replaceTop && stack.Count > 1 ? stack.Replace(prefab) : stack.Push(prefab);
            if (template != null) Destroy(template);
            s.Run(request);
            return s;
        }

        /// <summary>
        /// The encore from a finished show (show.js:226): its missed songs, shuffled, at half fans. From the ticket, pass
        /// replaceTop so the encore takes the ticket's place.
        /// </summary>
        public static ShowScreen OpenEncore(ScreenStack stack, ShowResult finished, bool replaceTop = false)
        {
            if (finished == null || finished.Engine == null || !finished.Summary.CanEncore) throw new InvalidOperationException("no encore for this show");
            var req = new ShowRequest
            {
                ModeId = finished.Request.ModeId, VenueId = finished.Request.VenueId, Week = finished.Week, Encore = true,
                Store = finished.Request.Store, Seed = finished.Request.Seed.HasValue ? finished.Request.Seed + 1 : null,
                Items = finished.Engine.EncoreItems(NewRandom(finished.Request.Seed.HasValue ? finished.Request.Seed + 2 : null))
            };
            return Open(stack, req, replaceTop);
        }

        /// <summary>show.js onAgain: a fresh show of the same mode, venue and week (new songs picked).</summary>
        public static ShowScreen OpenAgain(ScreenStack stack, ShowResult finished, bool replaceTop = false)
        {
            if (finished == null || finished.Request == null) throw new ArgumentNullException(nameof(finished));
            var req = new ShowRequest { ModeId = finished.Request.ModeId, VenueId = finished.Request.VenueId, Week = finished.Week, Store = finished.Request.Store };
            return Open(stack, req, replaceTop);
        }

        private static Func<double> NewRandom(long? seed)
        {
            long s = seed ?? (DateTime.UtcNow.Ticks ^ Environment.TickCount);
            return new Rng(s).Next;
        }

        // ---------- running ----------

        /// <summary>Starts the show (show.js mountShow).</summary>
        public void Run(ShowRequest request)
        {
            if (Engine != null) throw new InvalidOperationException("this screen already runs a show");
            Request = request ?? throw new ArgumentNullException(nameof(request));
            _random = NewRandom(request.Seed);
            _store = request.Store ?? Boot.Store;
            request.Store = _store;
            Save = _store != null ? _store.Blob : SaveBlob.Defaults(Today());
            MathConfig config = DataLoader.Math != null ? DataLoader.Math.Config : null;

            // index.js: a math mode plays its skill's problems (show.js pickProblems), a spelling mode the week's words
            ModeInfo info = ModeList.ById(request.ModeId, null);
            bool isMath = info != null && info.Kind == ModeInfo.Math;
            string skill = isMath ? info.Skill : null;
            List<ShowItem> items = request.Items;
            bool fresh = items == null;
            // phase 11B: "science" or "social_studies" is a round of subject questions (the lab, the library)
            string subject = SubjectPlay.SubjectOf(request.ModeId);
            int songs = request.Length ?? (subject != null ? SubjectRules.RoundLength : Scoring.ShowLength);
            SubjectDeck deck = subject != null ? SubjectPlay.Deck(subject, Save, _random) : null;
            if (items == null && subject != null)
                items = deck != null ? SubjectPlay.Round(deck, songs, _random) : new List<ShowItem>();
            if (items == null && isMath)
                items = ShowPicker.PickProblems(skill, ProgressRules.ReviewItems(Save, skill), _random, songs);
            if (items == null)
            {
                // index.js poolFor: lyric writer and prefix mixer play only their own words (lyric.js:70, prefix.js:156)
                var pool = ModeRules.Pool(request.ModeId, request.Week)
                    .Where(w => w != null && !string.IsNullOrEmpty(w.w))
                    .Select(w => new WordItem(w.w, w.s, w)).ToList();
                items = ShowPicker.PickWords(pool, new HashSet<string>(ProgressRules.ReviewWords(Save)),
                    w => ProgressRules.WordAttempts(Save, w), _random, songs).Cast<ShowItem>().ToList();
            }

            // phase 11B: some songs of a fresh show or gig become science and social studies questions (subjects_config.json SHOW_MIX)
            if (fresh && subject == null)
            {
                int mixed = SubjectPlay.Mix(items, Save, _random);
                if (mixed > 0) Debug.Log("WT_SHOW_MIX subjects=" + mixed + " of " + items.Count);
            }

            // 12X.3: in season, about one in five of a math show's fresh songs is a seasonal math question of the show's skill, at her level or one away
            if (fresh && subject == null && isMath && SubjectPlay.SeasonOn)
            {
                LevelPolicy mixPolicy = ProgressRules.PolicyFor(Save, skill, config);
                SubjectPlay.MixMath(items, skill, mixPolicy.Effective(ProgressRules.SkillForShow(Save, skill, mixPolicy).Level), _random);
            }

            // phase 7.1: the level rules for this skill (math_config.json, and the office's gentle switch); a skill nobody
            // has played starts at the policy's start level
            string skillId = isMath ? skill : subject != null ? SubjectFiles.PrefixFor(subject) : "spell:" + request.ModeId;
            if (subject != null) skill = skillId;   // the round's own record: each question moves its unit's record ("sci:matter"), never this one
            LevelPolicy policy = subject != null ? SubjectRules.Policy(DataLoader.Subjects != null ? DataLoader.Subjects.Config : null, subject)
                : ProgressRules.PolicyFor(Save, skillId, config);
            Engine = new ShowEngine(new ShowSetup
            {
                IsMath = isMath, ModeId = request.ModeId, Skill = skill, VenueId = request.VenueId, Items = items, Encore = request.Encore, Gig = request.Gig,
                SkillRecord = ProgressRules.SkillForShow(Save, skillId, policy), Policy = policy
            });
            _result = new ShowResult { Request = request, Engine = Engine, Week = request.Week };
            // Attach first, so the save (and the stickers) are done before this screen reacts to ShowFinished.
            ProgressRules.Attach(Engine, Save, Today, v => _result.Unlocks.Add(v), ModeList.All(config), st => _result.Stickers = st, CoinChip.Notify);
            Engine.Raised += OnEvent;

            Build();
            Debug.Log("WT_SHOW_START mode=" + request.ModeId + " week=" + (request.Week != null ? request.Week.id : "none") + " n=" + items.Count);
            var ready = EngineReady; if (ready != null) ready(Engine, _random);
            var started = Started; if (started != null) started(this);
            Engine.Start();
        }

        private static string Today()
        {
            return LocalClock.TodayIso();
        }

        private void OnEvent(ShowEvent e)
        {
            switch (e.Kind)
            {
                case ShowEventKind.ItemStarted:
                    var w = e.Slot.Item as WordItem;
                    Debug.Log("WT_SONG i=" + (e.Index + 1) + " word=" + (w != null ? w.W : e.Slot.Item.Kid));
                    Mount(e);
                    break;
                case ShowEventKind.WrongTry:
                    Sfx.Play(SfxId.Thud);
                    if (_crowd != null) _crowd.Sag();                     // a gentle sag, never red
                    break;
                case ShowEventKind.Answered:
                    Sfx.Play(SfxId.Strum);
                    Debug.Log("WT_SONG_RESULT i=" + (e.Index + 1) + " kind=" + (e.Win == WinKind.Clean ? "clean" : e.Win == WinKind.HintOnly ? "hinted" : "wrong"));
                    _nudgeAt = -1;
                    PaintHint();                                         // show.js win(): lockHints(), the button goes off (fix round 1, P1)
                    Win(e.Win == WinKind.Clean);
                    break;
                case ShowEventKind.Revealed:
                    Debug.Log("WT_SONG_RESULT i=" + (e.Index + 1) + " kind=revealed");
                    _nudgeAt = -1;
                    PaintHint();                                         // show.js reveal(): lockHints()
                    if (_crowd != null) _crowd.Sag();
                    break;
                case ShowEventKind.FansAwarded:
                case ShowEventKind.ItemRecorded:
                case ShowEventKind.MistakeNoted:
                    _throttle.MarkDirty(Time.unscaledTime);
                    break;
                case ShowEventKind.ShowFinished:
                    OnFinished(e.Summary);
                    return;
            }
            Stats();
        }

        /// <summary>show.js win(): burst(clean ? 34 : 18) and the toast ("3 in a row!" on a clean streak of 3+, else a cheer), and the crowd cheers.</summary>
        private void Win(bool clean)
        {
            if (!ShowLayout.Compact) ConfettiLayer.Burst(Rect, clean ? 34 : 18, new Vector2(.5f, .62f), ConfettiLayer.WinSeconds);   // in the world the 3D crowd and lights carry it
            // polish 6.2D item 5: in the top bar's clear middle (between the song number and the chips), where no mode puts a tile,
            // answer, keypad or prompt; 52 px, held 0.12 s then faded in 0.24 s: 0.36 s in all
            MetaUi.FeelToast(this, Rect, DogLines.Toast(clean, Engine.Streak, _random), shout, new Vector2(.5f, 1f), 52f, 0.12f, new Vector2(0f, ShowLayout.Compact ? -34f : -48f));
            if (_crowd != null) _crowd.Cheer();
        }

        private void OnFinished(ShowSummary summary)
        {
            _song = null;
            _nudgeAt = -1;
            _throttle.MarkDirty(Time.unscaledTime);
            FlushSave();
            _result.Summary = summary;
            Debug.Log("WT_SHOW_DONE fans=" + summary.Fans + " first=" + summary.First + " sold=" + (summary.Sold ? "true" : "false"));
            Stats();
            var h = Finished;                                  // GameFlow opens the ticket (2.6), which plays the crowd
            if (h != null) h(_result);
            else Debug.LogWarning("[show] the show ended with nobody to open the ticket");
        }

        // ---------- songs ----------

        internal bool IsCurrent(SongContext c)
        {
            // Not isActiveAndEnabled: a timer that lands while the screen is briefly inactive (a stack transition, focus)
            // must still run, or the wait after a wrong try never ends (2.7 tester's freeze). A destroyed screen is out.
            return c != null && this != null && ReferenceEquals(c, _song);
        }

        private void Mount(ShowEvent e)
        {
            _hintApply = null;
            _hintButton = null;
            _hintBlocked = false;
            _nudgeAt = -1;
            for (int i = _play.childCount - 1; i >= 0; i--) Destroy(_play.GetChild(i).gameObject);
            RectTransform area = ShowUi.Rect("Song " + (e.Index + 1), _play);
            ShowUi.Stretch(area);
            _song = new SongContext(this, e.Index, Engine, e.Slot, area, _random, buttonPrefab);
            ISongMode mode = e.Slot.Item is SubjectItem ? area.gameObject.AddComponent<SubjectMode>()   // phase 11B
                : e.Slot.Item is MathItem sm && WorldTour.Core.Maths.MathSeasonFile.IsSeasonal(sm.Prob) ? area.gameObject.AddComponent<SeasonMathMode>()   // 12X.3: a seasonal math question
                : ModeFor(Request.ModeId, area.gameObject);
            mode.Render(_song);
            if (_fit != null) _fit.Restart();
        }

        private static ISongMode ModeFor(string id, GameObject host)
        {
            switch (id)
            {
                case "slots": return host.AddComponent<SlotsMode>();
                case "vowels": return host.AddComponent<VowelsMode>();
                case "remix": return host.AddComponent<RemixMode>();
                case "fanmail": return host.AddComponent<FanmailMode>();
                case "studio": return host.AddComponent<StudioMode>();
                case "lyric": return host.AddComponent<LyricMode>();
                case "prefix": return host.AddComponent<PrefixMode>();
                case "merch": return host.AddComponent<MerchMode>();
                case "beat": return host.AddComponent<BeatMode>();
                case "tickets": return host.AddComponent<TicketsMode>();
                case "stage": return host.AddComponent<StageMode>();
                case "truck": return host.AddComponent<TruckMode>();
                case "budget": return host.AddComponent<BudgetMode>();
                case "soundcheck": return host.AddComponent<SoundcheckMode>();
                case "snack": return host.AddComponent<FracMulMode>();
                default: throw new NotSupportedException("mode " + id + " isn't built yet");
            }
        }

        internal void ScheduleNext(SongContext c, float seconds)
        {
            ShowTimers.After(seconds, () =>
            {
                if (IsCurrent(c) && Engine.Index == c.Index && !Engine.Finished) Engine.Next();
            });
        }

        internal void Later(SongContext c, Action action, float seconds)
        {
            ShowTimers.After(seconds, () => { if (IsCurrent(c)) action(); });
        }

        internal void RaiseSaid(string line, string pose)
        {
            var h = Said;
            if (h != null) h(line, pose);
        }

        // ---------- hints ----------

        internal ShowButton MakeHintButton(SongContext c, RectTransform parent)
        {
            if (!IsCurrent(c)) return null;
            _hintButton = ShowUi.Button(buttonPrefab, parent, "Hint", RemixLines.HintButton(Engine.HintsLeft), true, () => OnHint(c));
            PaintHint();
            return _hintButton;
        }

        internal void SetupHints(SongContext c, int max, Func<int, bool> apply)
        {
            if (_hintApply != null) return;                    // once per song (1.4 tester)
            _hintApply = apply;
            Engine.SetupHints(max);
            ArmNudge();
            PaintHint();
        }

        internal void SetHintBlocked(bool blocked)
        {
            _hintBlocked = blocked;
            PaintHint();
        }

        private void OnHint(SongContext c)
        {
            if (!IsCurrent(c) || _hintBlocked || !Engine.CanHint || _hintApply == null) return;
            if (Engine.Hint(_hintApply)) ArmNudge();
            PaintHint();
        }

        /// <summary>
        /// Stage 13 (BATTLE13): Bellatrix's bark. Shows the current song's hint once, free: it is not counted as a hint (no hint is used up and the win stays "clean"), so a bark never
        /// makes the hit weaker. False when this song has no hint to show (nothing is open yet, or the mode holds hints).
        /// </summary>
        public bool ShowFreeHint()
        {
            if (Engine == null || _hintApply == null || _hintBlocked || !Engine.CanHint) return false;
            return _hintApply(Engine.Hints + 1);
        }

        /// <summary>show.js paintHint: "hint (n)" while hints are left, off when none are or the mode holds it.</summary>
        internal void PaintHint()
        {
            if (_hintButton == null || Engine == null) return;
            _hintButton.SetText(RemixLines.HintButton(Engine.HintsLeft));
            _hintButton.Interactable = Engine.CanHint && !_hintBlocked;
        }

        private void ArmNudge()
        {
            _nudgeAt = Time.unscaledTime + NudgeSeconds;
        }

        private void Update()
        {
            if (_throttle.Due(Time.unscaledTime)) WriteSave();
            if (_nudgeAt > 0 && Time.unscaledTime >= _nudgeAt)
            {
                _nudgeAt = -1;
                if (_song != null && _song.Open && Engine.CanHint && !_hintBlocked)
                {
                    if (_hintButton != null) Feedback.Pop(_hintButton.Rect);
                    var h = NudgeDue; if (h != null) h();
                }
            }
        }

        // ---------- saving ----------

        private void FlushSave()
        {
            if (_throttle.Flush()) WriteSave();
        }

        private void WriteSave()
        {
            if (_store != null) _store.Save();
        }

        protected internal override void OnHidden() { FlushSave(); }
        protected internal override void OnRemoved() { FlushSave(); }

        private void OnApplicationPause(bool paused) { if (paused) FlushSave(); }
        private void OnApplicationFocus(bool focused) { if (!focused) FlushSave(); }

        // ---------- drawing ----------

        private void Build()
        {
            RectTransform root = Rect;
            ShowUi.Stretch(root);
            bool compact = ShowLayout.Compact;                // the world hosts the show: slim bar, no crowd strip, no big dog
            float gut = compact ? ShowLayout.Gutter : Tokens.Gutter;

            // the top bar (show.js .showbar)
            RectTransform bar = ShowUi.Rect("ShowBar", root);
            bar.anchorMin = new Vector2(0, 1); bar.anchorMax = new Vector2(1, 1); bar.pivot = new Vector2(.5f, 1);
            bar.offsetMin = new Vector2(gut, compact ? -62 : -86); bar.offsetMax = new Vector2(-gut, compact ? -8 : -12);

            RectTransform quitBox = ShowUi.Rect("Quit", bar);
            ShowUi.Place(quitBox, new Vector2(0, .5f), new Vector2(Tokens.Tap, Tokens.Tap), new Vector2(Tokens.Tap / 2, 0));
            ShowButton quit = ShowUi.Button(buttonPrefab, quitBox, "QuitButton", "x", true, Quit);
            ShowUi.Stretch(quit.Rect);

            RectTransform where = ShowUi.Rect("Where", bar);
            where.anchorMin = new Vector2(0, 0); where.anchorMax = new Vector2(1, 1);
            where.offsetMin = new Vector2(Tokens.Tap + 20, 0); where.offsetMax = new Vector2(-260, 0);
            Venue v = Venues.ById(Request.VenueId);
            ModeInfo m = ModeList.ById(Request.ModeId, null);
            string star = " " + (char)0x2736 + " ";
            RectTransform eyebrowBox = ShowUi.Rect("Eyebrow", where);
            eyebrowBox.anchorMin = new Vector2(0, .5f); eyebrowBox.anchorMax = new Vector2(1, 1); eyebrowBox.offsetMin = eyebrowBox.offsetMax = Vector2.zero;
            string modeName = m != null ? m.Name : SubjectPlay.SubjectOf(Request.ModeId) != null ? SubjectRules.SubjectName(Request.ModeId) : Request.ModeId;
            ShowUi.Label(eyebrowBox, "Text", !string.IsNullOrEmpty(Request.Eyebrow) ? Request.Eyebrow : modeName + (Request.Encore ? star + "encore" : "") + (SubjectPlay.SubjectOf(Request.ModeId) != null ? "" : star + v.Short),   // a lab or library round is on the hub, not at a venue
                Tokens.Fs0, FontRole.BodyBold, ColorRole.Ink, TextAlignmentOptions.Left);
            RectTransform songBox = ShowUi.Rect("SongNo", where);
            songBox.anchorMin = new Vector2(0, 0); songBox.anchorMax = new Vector2(1, .55f); songBox.offsetMin = songBox.offsetMax = Vector2.zero;
            _songNo = ShowUi.Label(songBox, "Text", "", Ui36.Question ? Ui36.SongNoSize : compact ? 28f : Tokens.Fs3, FontRole.Display, ColorRole.Ink, TextAlignmentOptions.Left);

            _fans = Chip(bar, "Fans", new Vector2(-150, 0), "fans");
            _streak = Chip(bar, "Streak", new Vector2(-40, 0), null, streakIcon);

            // pips (show.js .pips)
            _pips = ShowUi.Rect("Pips", root);
            _pips.anchorMin = new Vector2(0, 1); _pips.anchorMax = new Vector2(1, 1); _pips.pivot = new Vector2(.5f, 1);
            _pips.offsetMin = new Vector2(gut, compact ? -78 : -104); _pips.offsetMax = new Vector2(-gut, compact ? -68 : -94);
            var hl = _pips.gameObject.AddComponent<HorizontalLayoutGroup>();
            hl.spacing = 5; hl.childForceExpandWidth = true; hl.childForceExpandHeight = true; hl.childControlWidth = true; hl.childControlHeight = true;

            // the stage: play area, and the coach (dog) beside it
            _play = ShowUi.Rect("Play", root);
            if (compact)
            {
                // one column across the panel under the slim bar; the coach area is a zero-size stand-in (his bubble is drawn by the world)
                _play.anchorMin = new Vector2(0, 0); _play.anchorMax = new Vector2(1, 1);
                _play.offsetMin = new Vector2(gut, 10f); _play.offsetMax = new Vector2(-gut, -90f);
                Vector2 panel = ShowLayout.PanelSize;
                if (panel.x > 1f && panel.y > 1f)
                {
                    _fit = _play.gameObject.AddComponent<CompactFit>();   // shrinks the song to fit when a long prompt or an open hint makes it too tall
                    _fit.Setup(panel.x - 2f * gut, panel.y - 100f, 90f);
                }
                CoachArea = ShowUi.Rect("Coach", root);
                CoachArea.anchorMin = CoachArea.anchorMax = new Vector2(1, 0); CoachArea.pivot = new Vector2(1, 0);
                CoachArea.sizeDelta = Vector2.zero;
                return;
            }
            // polish 6.2D item 4: the play area ends above the crowd's own strip
            _play.anchorMin = new Vector2(0, 0); _play.anchorMax = new Vector2(1, 1);
            _play.offsetMin = new Vector2(Tokens.Gutter, ShowCrowd.StripHeight + 4f); _play.offsetMax = new Vector2(-Tokens.Gutter - 300, -118);
            CoachArea = ShowUi.Rect("Coach", root);
            CoachArea.anchorMin = new Vector2(1, 0); CoachArea.anchorMax = new Vector2(1, 1); CoachArea.pivot = new Vector2(1, .5f);
            CoachArea.offsetMin = new Vector2(-Tokens.Gutter - 280, ShowCrowd.StripHeight + 4f); CoachArea.offsetMax = new Vector2(-Tokens.Gutter, -118);

            _crowd = ShowCrowd.Create(root);                 // behind everything, along the bottom edge
        }

        private TMP_Text Chip(RectTransform bar, string name, Vector2 offset, string small, Sprite icon = null)
        {
            RectTransform chip = ShowUi.Rect(name, bar);
            ShowUi.Place(chip, new Vector2(1, .5f), new Vector2(small != null ? 130 : 80, 44), offset + new Vector2(small != null ? -65 : -40, 0));
            chip.anchoredPosition = offset;
            ShowUi.Panel(chip, ColorRole.Card);
            TMP_Text label = ShowUi.Label(chip, "Text", "0", Tokens.Fs2, FontRole.BodyBold, ColorRole.Ink);
            if (icon != null)
            {
                // components.css .chip: padding 0 12px 0 6px, a 28px sticker, then the number
                var img = new GameObject("Icon", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                var irt = img.rectTransform;
                irt.SetParent(chip, false);
                irt.anchorMin = irt.anchorMax = new Vector2(0, .5f);
                irt.pivot = new Vector2(0, .5f);
                irt.sizeDelta = new Vector2(30, 30);
                irt.anchoredPosition = new Vector2(6, 0);
                img.sprite = icon;
                img.preserveAspect = true;
                img.raycastTarget = false;
                RectTransform lrt = label.rectTransform;
                lrt.offsetMin = new Vector2(lrt.offsetMin.x + 30f, lrt.offsetMin.y);
            }
            return label;
        }

        /// <summary>show.js stats(): fans, streak, "song n of m" (or the bonus line) and the pips.</summary>
        private void Stats()
        {
            if (Engine == null || _songNo == null) return;
            _fans.SetLower(Engine.Fans.ToString("#,##0", CultureInfo.InvariantCulture) + " <size=60%>fans</size>");
            _streak.SetLower(Engine.Streak.ToString(CultureInfo.InvariantCulture));
            if (_crowd != null) _crowd.SetFans(Engine.Fans);
            if (Engine.IsBonus) _songNo.SetLower("bonus song <size=60%>" + (char)0x2736 + " one more try</size>");
            else if (!string.IsNullOrEmpty(Request.SongWord)) _songNo.SetLower(Request.SongWord + " " + Engine.SongNumber);
            else _songNo.SetLower("song " + Engine.SongNumber + " <size=60%>of " + Engine.SongCount + "</size>");

            while (_pipImages.Count < Engine.Queue.Count)
            {
                RectTransform p = ShowUi.Rect("Pip", _pips);
                _pipImages.Add(ShowUi.Panel(p, ColorRole.Card));
            }
            int index = Engine.Finished ? Engine.Queue.Count : Engine.Index;
            for (int i = 0; i < _pipImages.Count; i++)
            {
                ShowSlot s = Engine.Queue[i];
                Image img = _pipImages[i];
                img.transform.SetSiblingIndex(i);
                Color c;
                if (i < index) c = Theme.Color(s.State == SlotState.Miss ? ColorRole.Muted : ColorRole.Ink);
                else if (i == index) c = Theme.Color(ColorRole.Accent);
                // color-mix(card 50%, transparent) over the paper, worked out in sRGB: a translucent fill blends in linear space here
                // and comes out too dark (8% white over black shows 31% grey)
                else c = MetaColor.Solid(Theme.Color(ColorRole.Card), s.Bonus ? .25f : .5f, Theme.Color(ColorRole.Paper));
                img.color = c;
                img.rectTransform.localScale = new Vector3(1, i == index ? 1.35f : 1, 1);
            }
        }

        private void Quit()
        {
            FlushSave();
            if (Stack != null) Stack.Pop();
        }
    }
}
