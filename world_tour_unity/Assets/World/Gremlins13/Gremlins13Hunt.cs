using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;
using WorldTour.Core.Meta;
using WorldTour.Core.Progress;
using WorldTour.Core.Tour;
using WorldTour.Game;
using WorldTour.Game.Audio;
using WorldTour.Game.Prefs;
using WorldTour.Game.Show;
using WorldTour.Game.Ui;
using WorldTour.World.Gameplay;
using WorldTour.World.Gremlins;

namespace WorldTour.World.Gremlins13
{
    /// <summary>
    /// Stage 13 (BATTLE13): gremlins in the neighborhood hub and the eight venues, from <c>StreamingAssets/gremlins13.json</c>. Only made when the stage 13 switch is on
    /// (<see cref="Gremlins13Switch"/>; with it off none of this runs). When a place's scene is up it spawns that place's gremlins (2 to 4) at their data spots, minus the spots
    /// cleared TODAY (a cleared spot is back the next day: the day stamp is in the save, per place), plus the venue's boss when it is due. She starts a <see cref="Gremlins13Battle"/>
    /// by walking up (1.2 m), pressing E beside one (2.4 m) or clicking one; Bellatrix sniffs (barks and points) at the nearest one within 12 m. The "gremlins" row of the settings
    /// card turns all of it off. A small pill at the bottom left counts the "static cleared" here. Log lines: WT_GREM13 spawn / battle start / hit / bark / pop / boss phase / reward / off.
    /// The Christmas hunt (Gremlin12Hunt) is a separate system and runs as before.
    /// Test hook (only with ?wt_test): SendMessage('WorldGame','TestGrem13','reset'|'spot:place:n'|'boss:venue'|'day:+1'|'where').
    /// </summary>
    public sealed class Gremlins13Hunt : MonoBehaviour
    {
        public const string ObjectName = "Gremlins13Hunt";
        public const string DataFile = "gremlins13.json";
        public const float AutoRange = 1.2f, TalkRange = 2.4f, BarkRange = 12f, BarkEvery = 18f;

        /// <summary>One gremlin standing in the open place: an everyday one (<see cref="Spot"/> is its index in the place's list) or the venue boss.</summary>
        public sealed class Live
        {
            public G13Body A;
            public int Spot = -1;
            public G13Spot Data;
            public G13Boss Boss;
            public G13Size Size = G13Size.Small;
            public bool IsBoss { get { return Boss != null; } }
            public bool Wire { get { return Data != null && Data.Wire; } }
            /// <summary>The name on the battle card: the boss's own, "Wirehead" or "Fuzzball".</summary>
            public string Title { get { return Boss != null ? Boss.Name : Wire ? "Wirehead" : "Fuzzball"; } }
            public string Key;
            /// <summary>What it has left: answers (an everyday gremlin, -1 = not started) or the phase state (a boss). Kept while she walks away and comes back.</summary>
            public int Hp = -1;
            public Boss13Run Run;
            public Vector3 Position { get { return A != null ? A.Position : Vector3.zero; } }
        }

        public static Gremlins13Hunt Instance { get; private set; }
        public static Gremlins13Data Data { get; private set; }

        WorldGame _game;
        WorldUi _ui;
        Transform _root;
        string _place = "", _day = "";
        readonly List<Live> _live = new List<Live>();
        Gremlins13Battle _battle;
        Live _pending;
        string _blockKey = "";
        bool _bound, _setupRunning, _dataTried;
        float _nextBark, _nextTargets, _pointUntil, _nextDayCheck;
        Vector3 _pointAt;
        bool _barkPin;
        string _forceBoss = "";
        RectTransform _pill;
        TMP_Text _pillText;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Instance = null; Data = null; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (Instance != null) return;
            if (UnityEngine.Object.FindFirstObjectByType<PlayerController>() == null) return;   // only the 3D world
            if (!Gremlins13Switch.On)
            {
                // the switch is off: nothing of stage 13 runs; the one line below is for the browser tests only (?wt_test)
                if ((Application.absoluteURL ?? "").IndexOf("wt_test", StringComparison.OrdinalIgnoreCase) >= 0) Debug.Log("WT_GREM13 off reason=switch");
                return;
            }
            var go = new GameObject(ObjectName);
            DontDestroyOnLoad(go);
            go.AddComponent<Gremlins13Hunt>();
        }

        void Awake() { Instance = this; Gremlin13Bridge.TestHook = TestCommand; }

        void OnEnable() { SceneManager.sceneLoaded += OnLoaded; GameSettings.Changed += OnSettings; }
        void OnDisable() { SceneManager.sceneLoaded -= OnLoaded; GameSettings.Changed -= OnSettings; }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (Gremlin13Bridge.TestHook == (Func<string, bool>)TestCommand) Gremlin13Bridge.TestHook = null;
        }

        static bool TestMode { get { return WorldGame.TestMode; } }
        static string F(float v) { return v.ToString("0.0", CultureInfo.InvariantCulture); }
        static float Flat(Vector3 a, Vector3 b) { a.y = 0f; b.y = 0f; return Vector3.Distance(a, b); }

        // ---------- the data and the scenes ----------

        IEnumerator Start()
        {
            yield return LoadData();
            Scene active = SceneManager.GetActiveScene();
            if (active.IsValid() && active.isLoaded && !_setupRunning) StartCoroutine(SetupWhenReady(active));
        }

        IEnumerator LoadData()
        {
            if (_dataTried) yield break;
            _dataTried = true;
            string url = Application.streamingAssetsPath.TrimEnd('/') + "/" + DataFile;
            if (url.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || url.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) url += "?v=" + DateTime.UtcNow.Ticks;
            else if (!url.Contains("://")) url = "file://" + url;
            string text = null;
            using (UnityWebRequest req = UnityWebRequest.Get(url))
            {
                yield return req.SendWebRequest();
                if (req.result == UnityWebRequest.Result.Success) text = req.downloadHandler.text;
            }
            SetData(text);
        }

        /// <summary>Reads the data text (null or bad = no gremlins and a log line). Also hands the boss sticker names and art to the journal.</summary>
        public static void SetData(string text)
        {
            Gremlins13Data d = text != null ? Gremlins13Data.Parse(text) : new Gremlins13Data();
            if (text == null) d.Problems.Add(DataFile + " is missing from StreamingAssets");
            Data = d;
            JournalBook.BossStickers.Clear();
            foreach (G13Boss b in d.Bosses)
                if (!string.IsNullOrEmpty(b.StickerId))
                    JournalBook.BossStickers[b.StickerId] = new[] { string.IsNullOrEmpty(b.StickerName) ? b.Name : b.StickerName, string.IsNullOrEmpty(b.StickerArt) ? JournalBook.XmasStarArt : b.StickerArt };
            foreach (string p in d.Problems) Debug.LogWarning("[gremlins13] " + p);
            Debug.Log("WT_GREM13 data places=" + d.Places.Count + " bosses=" + d.Bosses.Count + " problems=" + d.Problems.Count);
        }

        void OnLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Single) return;
            Forget();
            if (!_setupRunning) StartCoroutine(SetupWhenReady(scene));
        }

        void Forget()
        {
            if (_battle != null) _battle.Abandon();
            _battle = null; _pending = null; _root = null; _blockKey = ""; _place = ""; _day = "";
            _live.Clear();
            if (_ui != null) { _ui.SetPin("grem13_bark", "", Vector2.zero, false); HidePins(); }
            SetPill(false, "");
            _pointUntil = 0f; _forceBoss = "";
        }

        IEnumerator SetupWhenReady(Scene scene)
        {
            _setupRunning = true;
            float waited = 0f;
            while (waited < 25f && !(Data != null && WorldGame.Instance != null && WorldGame.Instance.Player != null && WorldGame.Instance.Player.gameObject.scene == scene)) { waited += Time.unscaledDeltaTime; yield return null; }
            _setupRunning = false;
            if (Data == null || WorldGame.Instance == null || WorldGame.Instance.Player == null || !scene.IsValid() || !scene.isLoaded || SceneManager.GetActiveScene() != scene) yield break;
            yield return null;
            yield return null;
            Apply(scene);
        }

        void OnSettings()
        {
            if (_root != null && (_battle == null || !_battle.Active)) Apply(SceneManager.GetActiveScene());
        }

        bool TryBind()
        {
            if (_bound) return true;
            if (WorldGame.Instance == null) return false;
            _ui = UnityEngine.Object.FindFirstObjectByType<WorldUi>();
            if (_ui == null || _ui.Stack == null) return false;
            _game = WorldGame.Instance;
            _bound = true;
            var prev = WorldInput.ClickUsed;
            WorldInput.ClickUsed = p => OnClick(p) || (prev != null && prev(p));
            return true;
        }

        WorldState World { get { return _game != null ? _game.WorldData : null; } }

        /// <summary>True when the open scene is a place with gremlins: the hub or a venue, not a shop, the boutique or her home.</summary>
        bool IsGremlinPlace(Scene scene)
        {
            if (_game == null || _game.InInterior) return false;
            string n = scene.name ?? "";
            if (n.StartsWith("Interior", StringComparison.Ordinal) || n.StartsWith("Home", StringComparison.Ordinal)) return false;
            return Data != null && Data.Places.ContainsKey(_game.PlaceId);
        }

        // ---------- what is on show ----------

        /// <summary>Makes the open place match the save, today's date and the setting: the gremlins of the cleared spots are not there, the others are, the boss when it is due.</summary>
        void Apply(Scene scene)
        {
            if (!TryBind() || World == null || Data == null) return;
            if (_battle != null && _battle.Active) return;
            ClearLive();
            if (!IsGremlinPlace(scene)) { _place = ""; SetPill(false, ""); return; }
            _place = _game.PlaceId;
            _day = Gremlins13Clock.Today();
            if (_root == null || _root.gameObject.scene != scene)
            {
                var r = new GameObject("Gremlins13Root");
                SceneManager.MoveGameObjectToScene(r, scene);
                _root = r.transform;
            }
            if (Gremlins13Rules.OffReason(Gremlins13Switch.On, GameSettings.GremlinsOff).Length > 0)
            {
                Debug.Log("WT_GREM13 off reason=setting");
                SetPill(false, "");
                return;
            }
            List<G13Spot> spots = Data.SpotsOf(_place);
            int mask = Gremlins13Rules.ClearedMask(World.Grem13, _place, _day);
            for (int i = 0; i < spots.Count; i++)
            {
                if ((mask & (1 << i)) != 0) continue;
                _live.Add(Make(spots[i], i));
            }
            int n = _live.Count;
            G13Boss boss = Data.BossOfVenue(_place);
            bool force = _forceBoss.Length > 0 && boss != null && boss.Venue == _forceBoss;
            if (boss != null && (force || Gremlins13Rules.BossAppears(World.Grem13, _place, VenueHasShows(_place), false)))
            {
                _live.Add(MakeBoss(boss));
                Debug.Log("WT_GREM13 boss spawn id=" + boss.Id + " venue=" + boss.Venue);
            }
            Debug.Log("WT_GREM13 spawn place=" + _place + " n=" + n + " total=" + spots.Count + " day=" + _day + " boss=" + (_live.Any(l => l.IsBoss) ? 1 : 0));
            UpdatePill();
        }

        bool VenueHasShows(string venue)
        {
            if (Boot.Store == null || Boot.Store.Blob == null) return false;
            foreach (ShowRecord s in Boot.Store.Blob.Shows) if (s.Venue == venue && !s.Encore) return true;
            return false;
        }

        void ClearLive()
        {
            foreach (Live l in _live) if (l.A != null) Destroy(l.A.gameObject);
            _live.Clear();
            _pending = null;
        }

        Live Make(G13Spot s, int index)
        {
            Vector3 p = new Vector3(s.X, 0f, s.Z);
            G13Body a = G13Body.Create(false, "", s.Wire, s.Size, s.Color, p, s.Yaw, _root, Gremlins13Rules.Scale(s.Size));
            if (_game.Player != null) a.LookAt(_game.Player.transform);
            return new Live { A = a, Spot = index, Data = s, Size = s.Size, Key = _place + ":" + (index + 1) };
        }

        Live MakeBoss(G13Boss b)
        {
            Vector3 p = new Vector3(b.X, 0f, b.Z);
            G13Body a = G13Body.Create(true, b.Venue, false, G13Size.Large, b.Color, p, b.Yaw, _root, Gremlins13Rules.BossScale);
            if (_game.Player != null) a.LookAt(_game.Player.transform);
            return new Live { A = a, Boss = b, Size = G13Size.Large, Key = "boss:" + b.Id };
        }


        // ---------- near a gremlin ----------

        /// <summary>BUILD24 (touch; BUILD25 desktop too): the counter sits top right under the "stickers n/10" pill (top left it covered the shop signs).</summary>
        void PlacePillOnTouch()
        {
            ShowUi.Place(_pill, new Vector2(1f, 1f), new Vector2(360f, 40f), TouchMath.PillUnderStickers(360f, 40f, Tokens.GutterMin, Tokens.Tap, TouchControls.ExtraRight, TouchControls.ExtraTop));
        }

        /// <summary>BUILD24 (touch; BUILD25 desktop too): the counter is not drawn while a card, a panel or the sound card is open. It is scaled to zero, not switched off (SetPill owns that).</summary>
        void PillOnTouch()
        {
            if (_pill == null) return;
            PlacePillOnTouch();
            bool hide = _ui.PanelOpen || _ui.DialogOpen || (_ui.Hud != null && _ui.Hud.SoundPanelOpen);
            Vector3 want = hide ? Vector3.zero : Vector3.one;
            if (_pill.localScale != want) _pill.localScale = want;
        }

        void Update()
        {
            if (BattleSkin.Active && (_battle == null || !_battle.Active)) BattleSkin.Clear();   // the panel words never outlive a battle
            if (_root == null || !TryBind()) return;
            if (PillTopRight) PillOnTouch();
            if (TestMode && Time.unscaledTime >= _nextTargets) { _nextTargets = Time.unscaledTime + 0.4f; try { LogTargets(); } catch (System.Exception) { Debug.Log("WT_TARGETS_SKIP gremlins13"); } }
            if (_battle != null)
            {
                _battle.Tick();
                if (_battle.Active) return;
                _battle = null;
                UpdatePill();
            }
            if (!_game.IsFree || _game.Player == null) { HidePins(); return; }
            if (Time.unscaledTime >= _nextDayCheck)
            {
                _nextDayCheck = Time.unscaledTime + 2f;
                if (_place.Length > 0 && Gremlins13Clock.Today() != _day) { Apply(SceneManager.GetActiveScene()); return; }   // midnight passed: the cleared spots are back
            }
            Vector3 p = _game.Player.transform.position;
            Live nearest = null; float best = float.MaxValue;
            foreach (Live l in _live)
            {
                if (l.A == null || l.A.Gone) continue;
                float d = Flat(p, l.Position);
                if (d < best) { best = d; nearest = l; }
                if (l.Key == _blockKey && d > 3.6f + (l.IsBoss ? 1.5f : 0f)) _blockKey = "";
            }
            if (nearest == null) { HidePins(); return; }
            float reach = nearest.IsBoss ? 1.6f : 1f;
            if (best <= TalkRange * reach)
            {
                Vector3 a0 = _game.Cam != null ? _game.Cam.WorldToScreenPoint(nearest.Position + Vector3.up * 1.35f) : Vector3.zero;
                WorldInput.OfferE("grem13", best, "jam battle", new Vector2(a0.x, a0.y), true);   // 12.5 part 3: a battle loses a tie within 0.5 m to any other target
            }
            ShowPins(nearest, best);
            Keyboard kb = Keyboard.current;
            bool e = kb != null && kb.eKey.wasPressedThisFrame;
            if (best <= TalkRange * reach && e && WorldInput.EWins("grem13")) { Begin(nearest); return; }   // 12.5 part 3: the one E arbiter
            if (best <= AutoRange * reach && nearest.Key != _blockKey && !_game.Player.HasTarget && !WorldInput.EOtherWithin("grem13", best)) { Begin(nearest); return; }   // never by accident: not while another E target is within 0.5 m
            if (_pending != null)
            {
                float dp = Flat(p, _pending.Position);
                float pr = (TalkRange - 0.2f) * (_pending.IsBoss ? 1.6f : 1f);
                if (_pending.A == null || _pending.A.Gone) _pending = null;
                else if (dp <= pr) { Live g = _pending; _pending = null; Begin(g); return; }
                else if (!_game.Player.HasTarget) { Live g = _pending; _pending = null; if (dp <= pr + 1.5f) Begin(g); }
            }
            if (best > TalkRange * reach && best <= BarkRange && Time.unscaledTime >= _nextBark) Sniff(nearest, best);
        }

        void HidePins()
        {
            if (_ui == null) return;
            _ui.SetPin("grem13_near", "", Vector2.zero, false);
            if (_barkPin && Time.unscaledTime >= _pointUntil) { _ui.SetPin("grem13_bark", "", Vector2.zero, false); _barkPin = false; }
        }

        void ShowPins(Live nearest, float d)
        {
            Camera cam = _game.Cam;
            if (cam == null || d > 10f || nearest.A == null || nearest.A.Gone) { _ui.SetPin("grem13_near", "", Vector2.zero, false); return; }
            float h = nearest.IsBoss ? 3.0f : 1.35f * Gremlins13Rules.Scale(nearest.Size);
            Vector3 sp = cam.WorldToScreenPoint(nearest.Position + Vector3.up * h);
            Cam37Keep.OfferBody("grem13", nearest.Position + Vector3.up * 0.2f, nearest.Position + Vector3.up * h);   // CAM37
            bool show = sp.z > 0f && sp.x > 120f && sp.x < Screen.width - 120f && sp.y > 60f && sp.y < Screen.height - 110f;
            string name = nearest.IsBoss ? nearest.Boss.Name : "gremlin";
            _ui.SetPin("grem13_near", d <= TalkRange * (nearest.IsBoss ? 1.6f : 1f) ? WorldInput.EText("grem13", name) : name, sp, show);
        }

        bool OnClick(Vector2 screen)
        {
            if (_root == null || _game == null || !_game.IsFree || _game.Cam == null || (_battle != null && _battle.Active)) return false;
            Camera cam = _game.Cam;
            Live hit = null; float best = Screen.height * 0.05f;
            foreach (Live l in _live)
            {
                if (l.A == null || l.A.Gone) continue;
                float sc = l.IsBoss ? 2f : Gremlins13Rules.Scale(l.Size);
                Vector3 s0 = cam.WorldToScreenPoint(l.Position + Vector3.up * 0.25f * sc), s1 = cam.WorldToScreenPoint(l.Position + Vector3.up * 0.7f * sc);
                if (s0.z <= 0f) continue;
                float d = SegDist(screen, s0, s1);   // 12.5 part 3 (adviser): anywhere on the body, feet to head (two end points missed a click on a boss's middle at close range)
                if (d < best) { best = d; hit = l; }
            }
            if (hit == null || WorldInput.PersonNearer(screen, best)) return false;
            _blockKey = "";
            float reach = hit.IsBoss ? 1.6f : 1f;
            if (Flat(_game.Player.transform.position, hit.Position) <= (TalkRange - 0.2f) * reach) { Begin(hit); return true; }
            _pending = hit;
            Vector3 from = _game.Player.transform.position, to = hit.Position;
            Vector3 dir = from - to; dir.y = 0f; dir = dir.sqrMagnitude > 0.01f ? dir.normalized : Vector3.back;
            _game.Player.WalkTo(to + dir * 1.5f * reach);
            return true;
        }

        static float SegDist(Vector2 p, Vector3 a3, Vector3 b3)
        {
            Vector2 a = a3, b = b3, ab = b - a;
            float t = ab.sqrMagnitude > 1e-4f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude) : 0f;
            return Vector2.Distance(p, a + ab * t);
        }

        // ---------- Bellatrix: the sniff ----------

        void Sniff(Live l, float d)
        {
            _nextBark = Time.unscaledTime + BarkEvery;
            _pointUntil = Time.unscaledTime + 2.6f;
            _pointAt = l.Position;
            Sfx.Play(SfxId.Pop);
            Debug.Log("WT_GREM13 sniff id=" + l.Key + " d=" + F(d));
        }

        void LateUpdate()
        {
            if (_game == null || _game.Dog == null || Time.unscaledTime >= _pointUntil) return;
            DogFollower dog = _game.Dog;
            Vector3 to = _pointAt - dog.transform.position; to.y = 0f;
            if (to.sqrMagnitude > 0.04f) dog.transform.rotation = DogFollower.Facing(to.normalized, dog.noseYaw);   // the nose points at it
            if (dog.rig != null) dog.rig.localPosition += Vector3.up * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 16f)) * 0.13f;   // a bark hop
            if (_ui != null && _game.Cam != null)
            {
                Vector3 sp = _game.Cam.WorldToScreenPoint(dog.transform.position + Vector3.up * 1.2f);
                _ui.SetPin("grem13_bark", "woof! over there!", sp, sp.z > 0f);
                _barkPin = true;
            }
        }

        // ---------- the battle ----------

        void Begin(Live l)
        {
            if (l == null || l.A == null || l.A.Gone || _battle != null || !_game.IsFree || World == null) return;
            _pending = null;
            HidePins();
            _pointUntil = 0f;
            if (_ui != null) _ui.SetPin("grem13_bark", "", Vector2.zero, false);
            SetPill(false, "");
            _battle = new Gremlins13Battle(this, _game, _ui, l, _place);
            _battle.Start();
        }

        /// <summary>The battle ended without a finish (she walked away): the gremlin stays with what it has left and may be tried again once she has left it.</summary>
        internal void WalkedAway(Live l) { _blockKey = l != null ? l.Key : ""; }

        /// <summary>The last hit landed and the panel is gone: it pops, the spot is cleared for today and the rewards are given (once).</summary>
        internal void Finish(Live l, out G13Reward r, out G13BossReward br)
        {
            r = new G13Reward(); br = new G13BossReward();
            if (l == null || World == null || Boot.Store == null) return;
            string today = Gremlins13Clock.Today();
            SaveBlob blob = Boot.Store.Blob;
            if (l.IsBoss)
            {
                br = Gremlins13Save.BeatBoss(blob, World, l.Boss, today);
                if (br.Coins > 0) Debug.Log("WT_GREM13 reward id=" + l.Boss.Id + " kind=coins n=" + br.Coins);
                if (br.Sticker) Debug.Log("WT_GREM13 reward id=" + l.Boss.StickerId + " kind=sticker");
                if (br.Trophy) Debug.Log("WT_GREM13 reward id=" + l.Boss.TrophyId + " kind=trophy");
                if (br.Wear) Debug.Log("WT_GREM13 reward id=" + l.Boss.WearId + " kind=wear");
                if (br.Coins > 0) CoinChip.Notify(br.Coins);
            }
            else
            {
                r = Gremlins13Save.ClearSpot(blob, World, _place, l.Spot, l.Size, today);
                if (r.Coins > 0) { Debug.Log("WT_GREM13 reward id=" + l.Key + " kind=coins n=" + r.Coins); CoinChip.Notify(r.Coins); }
            }
            _game.FlushWorld();
            l.A.Pop();
            _live.Remove(l);
            Debug.Log("WT_GREM13 pop id=" + l.Key + " cleared=" + Gremlins13Save.ClearedHere(World, _place) + " coins=" + (l.IsBoss ? br.Coins : r.Coins));
            Sfx.Play(SfxId.StrumBig);
            UpdatePill();
        }

        // ---------- the counter pill ----------

        void UpdatePill()
        {
            if (_place.Length == 0 || World == null || GameSettings.GremlinsOff || Data == null) { SetPill(false, ""); return; }
            int n = Gremlins13Save.ClearedHere(World, _place);
            int left = _live.Count(x => !x.IsBoss && x.A != null && !x.A.Gone);
            if (Data.SpotsOf(_place).Count == 0) { SetPill(false, ""); return; }
            SetPill(true, "static cleared here: " + n + "   (" + left + " hiding today)");
        }

        /// <summary>BUILD25 switch (review item 12): on desktop the counter has the same place and hiding rule as on touch (top right under the stickers pill; under the hearts it covered the shop signs). false = bottom left as before.</summary>
        public static bool PillUnderStickersOnDesktop = true;
        static bool PillTopRight { get { return TouchMode.On || PillUnderStickersOnDesktop; } }

        void SetPill(bool show, string text)
        {
            if (_ui == null) return;
            if (_pill == null)
            {
                if (!show) return;
                RectTransform root = _ui.CanvasRect;
                _pill = ShowUi.Rect("Gremlins13Counter", root);
                ShowUi.Place(_pill, new Vector2(0f, 0f), new Vector2(360f, 40f), new Vector2(262f, 34f));
                ShowUi.Panel(_pill, ColorRole.Card, 0.92f);
                if (PillTopRight) PlacePillOnTouch();
                _pillText = ShowUi.Label(_pill, "Text", text, 19f, FontRole.BodyBold, ColorRole.Ink);
                _pillText.textWrappingMode = TextWrappingModes.NoWrap;
                _pillText.alignment = TextAlignmentOptions.Center;
                ShowUi.Stretch(_pillText.rectTransform);
            }
            if (_pill.gameObject.activeSelf != show) _pill.gameObject.SetActive(show);
            if (show && _pillText != null)
            {
                if (Ui36.Counters) CounterFold36.For(_pill, _pillText, CounterFold36.Bolt).Set(text, CounterFold36.FirstNumber(text));   // UI36: bolt and number at rest
                else _pillText.text = text;
            }
        }

        // ---------- tests ----------

        void LogTargets()
        {
            Camera cam = _game != null ? _game.Cam : null;
            if (cam == null) return;
            var sb = new System.Text.StringBuilder("WT_GREM13_TARGETS");
            foreach (Live l in _live)
            {
                if (l.A == null) continue;
                Vector3 s = cam.WorldToScreenPoint(l.Position + Vector3.up * (l.IsBoss ? 0.9f : 0.45f * Gremlins13Rules.Scale(l.Size)));
                sb.Append(' ').Append(l.Key).Append('=').Append(Mathf.RoundToInt(s.x).ToString(CultureInfo.InvariantCulture)).Append(':')
                  .Append(Mathf.RoundToInt(Screen.height - s.y).ToString(CultureInfo.InvariantCulture)).Append(':').Append(s.z > 0f ? "on" : "off");
            }
            Debug.Log(sb.ToString());
        }

        bool TestCommand(string cmd)
        {
            if (!TestMode || _game == null || Data == null) return false;
            if (cmd == "where") { LogWhere(); return true; }
            if (cmd == "vis") { Debug.Log(_battle != null && _battle.Active ? _battle.VisLine() : "WT_GREM13_VIS none"); return true; }
            if (cmd == "setting:off" || cmd == "setting:on") { GameSettings.GremlinsOff = cmd == "setting:off"; return true; }   // the same call the settings card makes (test only)
            if (_game.Player == null || Boot.Store == null || World == null) return false;
            if (cmd == "reset")
            {
                if (_battle != null) { _battle.Abandon(); _battle = null; }
                Gremlins13Save.Reset(Boot.Store.Blob, World, Data.Bosses);
                Gremlins13Clock.Offset = 0;
                _forceBoss = "";
                _game.FlushWorld();
                Apply(SceneManager.GetActiveScene());
                Debug.Log("WT_GREM13_TEST reset");
                return true;
            }
            if (cmd == "day:+1")
            {
                Gremlins13Clock.Offset++;
                Debug.Log("WT_GREM13_TEST day=" + Gremlins13Clock.Today());
                if (_battle == null || !_battle.Active) Apply(SceneManager.GetActiveScene());
                return true;
            }
            if (cmd.StartsWith("boss:", StringComparison.Ordinal))
            {
                string venue = cmd.Substring(5);
                G13Boss b = Data.BossOfVenue(venue);
                if (b == null || venue != _game.PlaceId || !_game.IsFree) { Debug.Log("WT_GREM13_TEST boss venue=" + venue + " missing=1 here=" + _game.PlaceId + " free=" + (_game.IsFree ? 1 : 0)); return false; }
                _forceBoss = venue;
                Apply(SceneManager.GetActiveScene());
                Live l = _live.FirstOrDefault(x => x.IsBoss);
                if (l == null) return false;
                _blockKey = "";
                PlaceBeside(l, 4.2f);
                Debug.Log("WT_GREM13_TEST boss id=" + b.Id);
                return true;
            }
            if (cmd.StartsWith("spot:", StringComparison.Ordinal))
            {
                string[] a = cmd.Split(':');
                int n;
                float sd = 3.0f;   // test only (EPROMPT): spot:<place>:<n>:<dist> stands her exactly that far from it when the ground is free
                if ((a.Length != 3 && a.Length != 4) || !int.TryParse(a[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out n)) return false;
                if (a.Length == 4 && !float.TryParse(a[3], NumberStyles.Float, CultureInfo.InvariantCulture, out sd)) return false;
                Live l = _live.FirstOrDefault(x => !x.IsBoss && x.Spot == n - 1);
                if (a[1] != _game.PlaceId || l == null || !_game.IsFree) { Debug.Log("WT_GREM13_TEST spot=" + a[1] + ":" + n + " missing=1 here=" + _game.PlaceId + " free=" + (_game.IsFree ? 1 : 0)); return false; }
                _blockKey = "";
                PlaceBeside(l, sd);
                return true;
            }
            return false;
        }

        /// <summary>Test only: puts her about <paramref name="dist"/> m from a gremlin on a free spot of the ground (so a walk-up or a click can start the battle).</summary>
        void PlaceBeside(Live l, float dist)
        {
            Vector3 g = l.Position, from = _game.Player.transform.position;
            Vector3 dir = from - g; dir.y = 0f; dir = dir.sqrMagnitude > 0.01f ? dir.normalized : Vector3.back;
            Vector3 at = g;
            bool ok = false;
            for (int k = 0; k < 16 && !ok; k++)
            {
                Vector3 d = Quaternion.Euler(0f, k * 22.5f * (k % 2 == 0 ? 1 : -1), 0f) * dir;
                for (float dd = dist; dd >= dist - 0.6f && !ok; dd -= 0.3f)
                {
                    Vector3 q = g + d * dd; q.y = 0f;
                    if (!Obstacle.IsBlocked(q, 0.4f)) { at = q; ok = true; }
                }
            }
            if (!ok) at = g + dir * dist;
            _game.Player.StopWalking();
            _game.Player.Place(at);
            _pending = null;
            Debug.Log("WT_GREM13_SPOT id=" + l.Key + " g=" + F(g.x) + ":" + F(g.z) + " player=" + F(at.x) + ":" + F(at.z) + " free=" + (ok ? 1 : 0));
        }

        void LogWhere()
        {
            var sb = new System.Text.StringBuilder("WT_GREM13_WHERE place=" + _game.PlaceId + " day=" + Gremlins13Clock.Today());
            foreach (Live l in _live) if (l.A != null) sb.Append(' ').Append(l.Key).Append('=').Append(F(l.Position.x)).Append(':').Append(F(l.Position.z));
            Vector3 p = _game.Player != null ? _game.Player.transform.position : Vector3.zero;
            sb.Append(" player=").Append(F(p.x)).Append(':').Append(F(p.z));
            if (World != null)
            {
                sb.Append(" cleared=").Append(Gremlins13Save.ClearedHere(World, _game.PlaceId));
                sb.Append(" total=").Append(World.Grem13.TotalCleared);
                sb.Append(" bosses=").Append(string.Join(",", World.Grem13.Bosses));
                sb.Append(" rewards=").Append(World.Grem13.Rewards.Count);
                sb.Append(" coins=").Append(Boot.Store != null ? Boot.Store.Blob.Fans.Coins : -1);
            }
            sb.Append(" battle=").Append(_battle != null && _battle.Active ? 1 : 0);
            Debug.Log(sb.ToString());
        }
    }
}
