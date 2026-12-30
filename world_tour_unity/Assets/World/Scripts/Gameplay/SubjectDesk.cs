using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using WorldTour.Core.Meta;
using WorldTour.Core.Subjects;
using WorldTour.Game;
using WorldTour.Game.Flow;
using WorldTour.Game.Show;

namespace WorldTour.World.Gameplay
{
    /// <summary>
    /// Phase 11B: the science lab and the library on the neighborhood hub. On every hub load it puts the lab front (prefab
    /// Resources/SubjectFronts/SubjectFront_science) on the reserved lot Lot_ScienceLab and the library front on Lot_Library, at their
    /// "&lt;lot&gt;_Spot" empties, and hides the lot's "coming soon" sign, fence and tree. Near the scientist or the librarian a tag shows
    /// ("scientist - e talk"); E, or a click on them (she walks up first), opens their card: "let's go" plays a round of 5 questions in the docked
    /// question panel (a ShowScreen with mode "science" or "social_studies", the same coins, hints and levels as math), then "again" or "bye".
    /// It also switches on the subject mix in venue shows (<see cref="SubjectPlay.MixEnabled"/>): always in the real game; under ?wt_test only
    /// with wt_subjects in the page address, so the older show suites keep their all-math shows.
    /// Made by itself (no change to WorldGame): a bootstrap adds it next to WorldGame once the world's UI exists.
    /// Log lines: WT_SUBJ_LOTS, WT_SUBJ_TALK, WT_SUBJ_ROUND, WT_SUBJ_DONE; test only: WT_SUBJ_TARGETS. Test hook: SendMessage('SubjectDesk', 'TestSubject', 'where'|'talk:science').
    /// </summary>
    public sealed class SubjectDesk : MonoBehaviour
    {
        public const float TalkRange = 2.4f;
        public const string ResourceDir = "SubjectFronts/SubjectFront_";
        static readonly string[] Lots = { "Lot_ScienceLab", "Lot_Library" };
        static readonly string[] LotSubjects = { SubjectFiles.Science, SubjectFiles.SocialStudies };
        /// <summary>The lot's 11A pieces the front replaces (the grass and the spot stay).</summary>
        static readonly string[] Replaced = { "Picket", "Rail", "SignPostL", "SignPostR", "SignBoard", "SignFace", "LotTree" };

        static SubjectDesk s_Desk;

        WorldGame _game;
        WorldUi _ui;
        readonly List<SubjectKeeper> _keepers = new List<SubjectKeeper>();
        SubjectKeeper _pending, _talking;
        float _nextTargets;
        long _coinsAtStart;
        bool _bound;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { s_Desk = null; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (s_Desk != null) return;
            if (UnityEngine.Object.FindFirstObjectByType<PlayerController>() == null) return;   // only the 3D world
            var go = new GameObject("SubjectDesk");
            DontDestroyOnLoad(go);
            s_Desk = go.AddComponent<SubjectDesk>();
        }

        void OnEnable() { SceneManager.sceneLoaded += OnScene; }
        void OnDisable() { SceneManager.sceneLoaded -= OnScene; }

        void OnScene(Scene s, LoadSceneMode m) { if (_bound) PlaceLoaded(); }

        /// <summary>Waits for WorldGame and its UI (they are made in WorldGame.Start after the boot), then hooks in once.</summary>
        bool TryBind()
        {
            if (_bound) return true;
            if (WorldGame.Instance == null) return false;
            _ui = UnityEngine.Object.FindFirstObjectByType<WorldUi>();
            if (_ui == null || _ui.Stack == null) return false;
            _game = WorldGame.Instance;
            _bound = true;
            string url = Application.absoluteURL ?? "";
            SubjectPlay.MixEnabled = !Application.isBatchMode && (!WorldGame.TestMode || url.IndexOf("wt_subjects", StringComparison.OrdinalIgnoreCase) >= 0);
            if (WorldGame.TestMode && url.IndexOf("wt_subj_kinds", StringComparison.OrdinalIgnoreCase) >= 0)
                SubjectPlay.TestKinds = new List<SubjectKind> { SubjectKind.Choice, SubjectKind.TrueFalseReason, SubjectKind.Order, SubjectKind.Match, SubjectKind.FillIn };
            var prev = WorldInput.ClickUsed;
            WorldInput.ClickUsed = p => OnClick(p) || (prev != null && prev(p));
            Debug.Log("WT_SUBJ_DESK mix=" + (SubjectPlay.MixEnabled ? "on" : "off"));
            PlaceLoaded();
            return true;
        }

        // ---------- the fronts ----------

        void PlaceLoaded()
        {
            for (int i = 0; i < _keepers.Count; i++) if (_ui != null) _ui.SetPin("subj_" + i, "", Vector2.zero, false);
            _keepers.Clear();
            _pending = null; _talking = null;
            var where = new System.Text.StringBuilder("WT_SUBJ_LOTS");
            for (int i = 0; i < Lots.Length; i++)
            {
                GameObject spot = GameObject.Find(Lots[i] + "_Spot");
                if (spot == null) continue;
                Transform lot = spot.transform.parent;
                SubjectKeeper k = lot != null ? lot.GetComponentInChildren<SubjectKeeper>(true) : null;
                if (k == null)
                {
                    var prefab = Resources.Load<GameObject>(ResourceDir + LotSubjects[i]);
                    if (prefab == null) { Debug.LogWarning("[subjects] no front prefab for " + LotSubjects[i] + " (run SubjectFrontBuilder.Build)"); continue; }
                    GameObject front = Instantiate(prefab, spot.transform.position, Quaternion.identity, lot);
                    front.name = "SubjectFront_" + LotSubjects[i];
                    k = front.GetComponent<SubjectKeeper>();
                    if (lot != null)
                        foreach (Transform c in lot)
                        {
                            if (c == front.transform || c == spot.transform) continue;
                            if (Array.IndexOf(Replaced, c.name) >= 0 || c.name.StartsWith("Text_", StringComparison.Ordinal)) c.gameObject.SetActive(false);
                        }
                }
                if (k == null) continue;
                _keepers.Add(k);
                Vector3 p = k.Where;
                where.Append(' ').Append(k.subject).Append('=').Append(F(p.x)).Append(':').Append(F(p.z))
                     .Append(':').Append(F(p.x)).Append(':').Append(F(p.z - 1.3f)).Append(':').Append(SubjectPlay.Open(k.subject) ? "open" : "closed");
            }
            if (_keepers.Count > 0) Debug.Log(where.ToString());
        }

        static string F(float v) { return v.ToString("0.0", CultureInfo.InvariantCulture); }
        static float Flat(Vector3 a, Vector3 b) { a.y = 0f; b.y = 0f; return Vector3.Distance(a, b); }

        // ---------- near a keeper ----------

        void Update()
        {
            if (!TryBind() || _keepers.Count == 0 || _game == null) return;
            Camera cam = _game.Cam;
            if (WorldGame.TestMode && cam != null && Time.unscaledTime >= _nextTargets) { _nextTargets = Time.unscaledTime + 0.4f; try { LogTargets(cam); } catch (System.Exception) { Debug.Log("WT_TARGETS_SKIP subject"); } }
            if (!_game.IsFree || _game.Player == null)
            {
                if (_talking == null) HidePins();
                return;
            }
            Vector3 p = _game.Player.transform.position;
            SubjectKeeper nearest = null; float best = float.MaxValue;
            for (int i = 0; i < _keepers.Count; i++)
            {
                SubjectKeeper k = _keepers[i];
                if (k == null) continue;
                float d = Flat(p, k.Where);
                if (d <= TalkRange && d < best) { best = d; nearest = k; }
            }
            if (nearest != null)
            {
                Vector3 a0 = cam != null ? cam.WorldToScreenPoint(nearest.Where + Vector3.up * 2.35f) : Vector3.zero;
                WorldInput.OfferE("desk", best, "talk", new Vector2(a0.x, a0.y), false);   // 12.5 part 3: the one E arbiter
            }
            for (int i = 0; i < _keepers.Count; i++)
            {
                SubjectKeeper k = _keepers[i];
                if (k == null) continue;
                float d = Flat(p, k.Where);
                bool show = false; Vector3 sp = Vector3.zero;
                string text = k == nearest ? WorldInput.EText("desk", k.displayName) : k.displayName;
                if (cam != null && d < 10f)
                {
                    sp = cam.WorldToScreenPoint(k.Where + Vector3.up * 2.35f);
                    show = sp.z > 0f && sp.x > 120f && sp.x < Screen.width - 120f && sp.y > 60f && sp.y < Screen.height - 110f;
                }
                _ui.SetPin("subj_" + i, text, sp, show);
            }
            Keyboard kb = Keyboard.current;
            if (kb != null && kb.eKey.wasPressedThisFrame && nearest != null && WorldInput.EWins("desk")) { _pending = null; Talk(nearest); return; }   // 12.5 part 3: the one E arbiter
            if (_pending != null)
            {
                float dp = Flat(p, _pending.Where);
                if (dp <= TalkRange - 0.2f) { SubjectKeeper k = _pending; _pending = null; Talk(k); }
                else if (!_game.Player.HasTarget)
                {
                    SubjectKeeper k = _pending; _pending = null;
                    if (dp <= TalkRange + 1.5f) Talk(k);
                }
            }
        }

        void HidePins() { for (int i = 0; i < _keepers.Count; i++) _ui.SetPin("subj_" + i, "", Vector2.zero, false); }

        bool OnClick(Vector2 screen)
        {
            if (_keepers.Count == 0 || _game == null || !_game.IsFree || _game.Cam == null) return false;
            Camera cam = _game.Cam;
            SubjectKeeper hit = null; float best = Screen.height * 0.07f;
            foreach (SubjectKeeper k in _keepers)
            {
                if (k == null) continue;
                Vector3 a = cam.WorldToScreenPoint(k.Where + Vector3.up * 0.9f), b = cam.WorldToScreenPoint(k.Where + Vector3.up * 1.7f);
                if (a.z <= 0f) continue;
                float d = Mathf.Min(Vector2.Distance(screen, a), Vector2.Distance(screen, b));
                if (d < best) { best = d; hit = k; }
            }
            if (hit == null || WorldInput.PersonNearer(screen, best)) return false;   // BUILD39: a townsperson nearer the tap than the keeper is theirs
            if (Flat(_game.Player.transform.position, hit.Where) <= TalkRange - 0.2f) { Talk(hit); return true; }
            _pending = hit;
            _game.Player.WalkTo(hit.Where + Vector3.back * 1.3f);
            return true;
        }

        // ---------- the card and the round ----------

        void Talk(SubjectKeeper k)
        {
            _talking = k;
            HidePins();
            _game.BeginCard();
            _game.Player.Face(k.Where);
            bool open = SubjectPlay.Open(k.subject);
            Debug.Log("WT_SUBJ_TALK subject=" + k.subject + " open=" + (open ? "true" : "false"));
            var buttons = new List<DialogButton>();
            if (open)
            {
                buttons.Add(new DialogButton { Label = "let's go", OnClick = () => StartRound(k) });
                buttons.Add(new DialogButton { Label = "not now", Ghost = true, OnClick = EndTalk, OnEscape = EndTalk });
            }
            else buttons.Add(new DialogButton { Label = "bye", OnClick = EndTalk, OnEscape = EndTalk });
            _ui.OpenDialog(k.displayName, open ? Hello(k.subject) : Closed(k.subject), open ? "5 questions. coins for right answers." : null, buttons, Head(k));
        }

        static string Hello(string subject)
        {
            string season = SeasonLines.ForSubject(subject);   // 12X.1: the season's invitation while the season is on
            if (season != null) return season;
            return subject == SubjectFiles.Science ? "want to try five science questions?" : "ready for five social studies questions?";
        }

        static string Closed(string subject)
        {
            return subject == SubjectFiles.Science ? "the lab is closed today. come back soon." : "the library is closed today. come back soon.";
        }

        Vector2? Head(SubjectKeeper k)
        {
            if (_game.Cam == null) return null;
            Vector3 s = _game.Cam.WorldToScreenPoint(k.Where + Vector3.up * 2.2f);
            return s.z > 0f ? new Vector2(s.x, s.y) : (Vector2?)null;
        }

        void EndTalk()
        {
            _talking = null;
            _game.EndCard();
        }

        void StartRound(SubjectKeeper k)
        {
            _ui.CloseDialog();
            _coinsAtStart = Boot.Store != null ? CoinRules.Coins(Boot.Store.Blob) : 0;
            Debug.Log("WT_SUBJ_ROUND subject=" + k.subject + " n=" + SubjectRules.RoundLength);
            _game.OpenHostedPanel(() => Open(k, false));
        }

        /// <summary>Opens the round's show screen (pushed, or in place of the finished one for "again") and listens for its end.</summary>
        void Open(SubjectKeeper k, bool replace)
        {
            Action<ShowScreen> started = s => { if (s != null) s.Finished += r => Finished(k, r); };
            ShowScreen.Started += started;
            try
            {
                var req = new ShowRequest { ModeId = k.subject, VenueId = HubVenue(), Length = SubjectRules.RoundLength, Gig = true, Store = Boot.Store };
                DogHosts.OpenWithDog(_ui.Stack, () => ShowScreen.Open(_ui.Stack, req, replace));
            }
            catch (Exception e)
            {
                Debug.LogWarning("[subjects] could not open the round: " + e.Message);
                _ui.Stack.PopToRoot();
            }
            finally { ShowScreen.Started -= started; }
        }

        /// <summary>The show's venue line: the hub is not a venue, so the first stop is named (the eyebrow reads "science * coffee shop"); only shown, never saved for a round.</summary>
        static string HubVenue() { return WorldTour.Core.Data.Venues.First; }

        void Finished(SubjectKeeper k, ShowResult r)
        {
            long coins = Boot.Store != null ? CoinRules.Coins(Boot.Store.Blob) - _coinsAtStart : 0;
            int first = r != null && r.Summary != null ? r.Summary.First : 0;
            int n = r != null && r.Summary != null ? r.Summary.N : 0;
            Debug.Log("WT_SUBJ_DONE subject=" + k.subject + " n=" + n + " first=" + first + " coins=" + coins);
            if (Boot.Store != null) Boot.Store.Save();
            string line = coins > 0 ? "nice work! you earned " + coins.ToString(CultureInfo.InvariantCulture) + " coins." : "good try! every question helps you learn.";
            var buttons = new List<DialogButton>
            {
                new DialogButton { Label = "again", OnClick = () => { _ui.CloseDialog(); _coinsAtStart = Boot.Store != null ? CoinRules.Coins(Boot.Store.Blob) : 0; Debug.Log("WT_SUBJ_ROUND subject=" + k.subject + " n=" + SubjectRules.RoundLength + " again=true"); Open(k, true); } },
                new DialogButton { Label = "bye", Ghost = true, OnClick = () => { _talking = null; _ui.Stack.PopToRoot(); }, OnEscape = () => { _talking = null; _ui.Stack.PopToRoot(); } },
            };
            _ui.OpenDialog(k.displayName, line, first + " of " + n + " right on the first try", buttons, null);
        }

        // ---------- tests ----------

        void LogTargets(Camera cam)
        {
            var sb = new System.Text.StringBuilder("WT_SUBJ_TARGETS");
            foreach (SubjectKeeper k in _keepers)
            {
                if (k == null) continue;
                Vector3 s = cam.WorldToScreenPoint(k.Where + Vector3.up * 1.2f);
                sb.Append(' ').Append(k.subject).Append('=').Append(Mathf.RoundToInt(s.x).ToString(CultureInfo.InvariantCulture)).Append(':')
                  .Append(Mathf.RoundToInt(Screen.height - s.y).ToString(CultureInfo.InvariantCulture)).Append(':').Append(s.z > 0f ? "on" : "off");
            }
            Debug.Log(sb.ToString());
        }

        /// <summary>Test hook (only with ?wt_test): "where" logs the lots again; "talk:science" opens that card as E beside them would.</summary>
        public void TestSubject(string cmd)
        {
            if (!WorldGame.TestMode || _game == null) return;
            if (cmd == "where") { PlaceLoaded(); return; }
            if (cmd.StartsWith("talk:", StringComparison.Ordinal) && _game.IsFree)
            {
                SubjectKeeper k = _keepers.Find(x => x != null && x.subject == cmd.Substring(5));
                if (k != null) Talk(k);
            }
        }
    }
}
