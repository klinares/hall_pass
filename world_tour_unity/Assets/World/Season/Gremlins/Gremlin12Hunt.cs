using System;
using System.Collections;
using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using WorldTour.Core.Meta;
using WorldTour.Core.Tour;
using WorldTour.Game;
using WorldTour.Game.Audio;
using WorldTour.Game.Prefs;
using WorldTour.Game.Ui;
using WorldTour.Game.Util;
using WorldTour.World.Audio;
using WorldTour.World.Gameplay;

namespace WorldTour.World.Gremlins
{
    /// <summary>
    /// Stage 12X gremlins (GREMCODE): "the ornament thieves". While the Christmas season is on and the gremlins are not switched off, six gremlins in Santa hats hide around the town and park
    /// (at the art's markers <c>Xmas12_GremlinSpot_1..6</c>) with the ornaments of the big tree. This class makes them from the save when the overlay scene loads (the ornaments that are not back),
    /// lights the tree's sections for the ones that are (<c>Xmas12TreeLights.SetSection</c>), lets Bellatrix bark and point at the nearest hidden one within 12 m, and starts a
    /// <see cref="Gremlin12Battle"/> when she walks up to one, presses E beside it, or clicks it. Season off, gremlins off or all six back: no gremlins and the tree fully lit (the 12X.1 look).
    /// Made by itself (a bootstrap, like SubjectDesk), only in a build that has the overlay scene. Log lines (WT_GREM ...): spawn, battle start, hit, pop, done, off, bark.
    /// Test hook (only with ?wt_test): SendMessage('WorldGame','TestGrem','reset'|'all'|'spot:n'|'where').
    /// </summary>
    public sealed class Gremlin12Hunt : MonoBehaviour
    {
        public const string ObjectName = "Gremlin12Hunt";
        /// <summary>Walking this close to a gremlin starts the battle by itself.</summary>
        public const float AutoRange = 1.2f;
        /// <summary>Close enough for E (or a click that does not need a walk).</summary>
        public const float TalkRange = 2.4f;
        /// <summary>Bellatrix barks and points at the nearest hidden gremlin from this far.</summary>
        public const float BarkRange = 12f;
        public const float BarkEvery = 18f;

        public static Gremlin12Hunt Instance { get; private set; }

        WorldGame _game;
        WorldUi _ui;
        Transform _root;
        Scene _overlay;
        readonly Gremlin12Actor[] _g = new Gremlin12Actor[Gremlin12Rules.Count + 1];
        Gremlin12Battle _battle;
        Gremlin12Actor _pending;
        int _blockId;          // she walked away from this gremlin: no auto start until she has left it
        bool _bound, _setupRunning;
        float _nextBark, _nextTargets, _pointUntil;
        Vector3 _pointAt;
        bool _barkPin;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Instance = null; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (Instance != null) return;
            if (UnityEngine.Object.FindFirstObjectByType<PlayerController>() == null) return;   // only the 3D world
            if (!Application.CanStreamedLevelBeLoaded(Season12.OverlayScene)) return;           // builds without the season overlay: nothing at all
            var go = new GameObject(ObjectName);
            DontDestroyOnLoad(go);
            go.AddComponent<Gremlin12Hunt>();
        }

        void Awake()
        {
            Instance = this;
            Gremlin12Bridge.TestHook = TestCommand;
        }

        void OnEnable() { SceneManager.sceneLoaded += OnLoaded; GameSettings.Changed += OnSettings; }
        void OnDisable() { SceneManager.sceneLoaded -= OnLoaded; GameSettings.Changed -= OnSettings; }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (Gremlin12Bridge.TestHook == (Func<string, bool>)TestCommand) Gremlin12Bridge.TestHook = null;
        }

        static bool TestMode { get { return WorldGame.TestMode; } }
        static string F(float v) { return v.ToString("0.0", CultureInfo.InvariantCulture); }
        static float Flat(Vector3 a, Vector3 b) { a.y = 0f; b.y = 0f; return Vector3.Distance(a, b); }

        // ---------- the overlay comes and goes ----------

        void Start()
        {
            if (SceneManager.GetActiveScene().name == Season12.HubScene) StartCoroutine(CheckSeasonOff());   // the game opened straight on the hub
        }

        /// <summary>With the season off the overlay never loads, so nothing else would say so: a few seconds after the hub loads (the season is decided by then) WT_GREM off reason=season.</summary>
        IEnumerator CheckSeasonOff()
        {
            float waited = 0f;
            while (!Season12.Resolved && waited < 6f) { waited += Time.unscaledDeltaTime; yield return null; }
            for (float t = 0f; t < 2.5f; t += Time.unscaledDeltaTime) yield return null;
            if (!Season12.Active && SceneManager.GetActiveScene().name == Season12.HubScene) Debug.Log("WT_GREM off reason=season");
        }

        void OnLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode == LoadSceneMode.Additive && scene.name == Season12.OverlayScene)
            {
                _overlay = scene;
                if (!_setupRunning) StartCoroutine(SetupWhenReady());
                return;
            }
            if (mode == LoadSceneMode.Single && scene.name == Season12.HubScene) StartCoroutine(CheckSeasonOff());
            if (mode == LoadSceneMode.Single) Forget();   // the overlay unloads with the hub: everything of ours in it is gone
        }

        void Forget()
        {
            if (_battle != null) _battle.Abandon();
            _battle = null; _pending = null; _root = null; _blockId = 0;
            for (int i = 0; i < _g.Length; i++) _g[i] = null;
            if (_ui != null) { _ui.SetPin("grem_bark", "", Vector2.zero, false); for (int i = 1; i <= Gremlin12Rules.Count; i++) _ui.SetPin("grem_" + i, "", Vector2.zero, false); }
            _pointUntil = 0f;
        }

        IEnumerator SetupWhenReady()
        {
            _setupRunning = true;
            float waited = 0f;
            while (waited < 20f && (WorldGame.Instance == null || WorldGame.Instance.Player == null || !WorldGame.Instance.OnHub)) { waited += Time.unscaledDeltaTime; yield return null; }
            _setupRunning = false;
            if (WorldGame.Instance == null || !_overlay.IsValid() || !_overlay.isLoaded) yield break;
            yield return null;
            Apply();
        }

        void OnSettings()
        {
            if (_root != null && _overlay.IsValid() && _overlay.isLoaded && (_battle == null || !_battle.Active)) Apply();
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

        // ---------- what is on show ----------

        WorldState World { get { return _game != null ? _game.WorldData : null; } }

        /// <summary>Makes the hunt match the save and the settings: the gremlins that should hide are there, the others are not, and the tree shows the ornaments that are back.</summary>
        void Apply()
        {
            if (!TryBind() || World == null) return;
            if (_root == null)
            {
                var r = new GameObject("Gremlin12Root");
                SceneManager.MoveGameObjectToScene(r, _overlay);
                _root = r.transform;
            }
            Gremlin12Plan plan = Gremlin12Rules.PlanFor(Season12.Active, GameSettings.GremlinsOff, World.XmasOrnaments, World.XmasStar);
            int hiding = 0;
            for (int n = 1; n <= Gremlin12Rules.Count; n++)
            {
                bool want = Gremlin12Rules.Has(plan.Spawn, n);
                if (want && _g[n] == null) _g[n] = Gremlin12Actor.Spawn(n, SpotOf(n), _root);
                if (want && _g[n] != null && _game.Player != null) _g[n].LookAt(_game.Player.transform);
                else if (!want && _g[n] != null) { Destroy(_g[n].gameObject); _g[n] = null; }
                if (_g[n] != null) hiding++;
            }
            Xmas12TreeLights.Apply(plan.Lit);   // remembered by the art script until the tree is up, and applied again on every hub load
            if (plan.Off.Length > 0 && plan.Off != "done") Debug.Log("WT_GREM off reason=" + plan.Off);
            else Debug.Log("WT_GREM spawn n=" + Gremlin12Rules.Returned(World.XmasOrnaments) + " left=" + hiding
                + (_g[1] != null || hiding > 0 ? " look=" + LookStatus() : "") + (plan.Off == "done" ? " done=1" : "") + " tree=" + (Xmas12TreeLights.Current != null ? "ok" : "missing"));
        }

        string LookStatus()
        {
            for (int n = 1; n <= Gremlin12Rules.Count; n++)
                if (_g[n] != null) return _g[n].LookDrives ? "art" : _g[n].FromPrefab ? "prefab_nolook" : "standin";
            return "none";
        }

        Vector3 SpotOf(int n)
        {
            GameObject marker = GameObject.Find(Gremlin12Rules.SpotName(n));
            Vector3 p;
            if (marker != null) p = marker.transform.position;
            else { Vector2 f = Gremlin12Rules.FallbackSpots[n - 1]; p = new Vector3(f.x, 0f, f.y); }
            float y = p.y;
            p.y = 0f;
            if (Obstacle.IsBlocked(p, 0.45f))
            {
                for (float r = 0.5f; r <= 3.5f; r += 0.5f)
                    for (int k = 0; k < 12; k++)
                    {
                        float a = k * Mathf.PI / 6f;
                        Vector3 q = p + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r;
                        if (!Obstacle.IsBlocked(q, 0.45f)) { p = q; r = 99f; break; }
                    }
            }
            p.y = marker != null ? y : 0f;
            return p;
        }

        // ---------- near a gremlin ----------

        void Update()
        {
            if (_root == null || !TryBind()) return;
            if (TestMode && Time.unscaledTime >= _nextTargets) { _nextTargets = Time.unscaledTime + 0.4f; try { LogTargets(); } catch (System.Exception) { Debug.Log("WT_TARGETS_SKIP gremlin12"); } }
            if (_battle != null)
            {
                _battle.Tick();
                if (_battle.Active) return;
                _battle = null;
            }
            if (!_game.IsFree || _game.Player == null) { HidePins(); return; }
            Vector3 p = _game.Player.transform.position;
            Gremlin12Actor nearest = null; float best = float.MaxValue;
            for (int n = 1; n <= Gremlin12Rules.Count; n++)
            {
                Gremlin12Actor a = _g[n];
                if (a == null || a.Gone) continue;
                float d = Flat(p, a.Position);
                if (d < best) { best = d; nearest = a; }
                if (n == _blockId && d > 3.6f) _blockId = 0;
            }
            if (nearest == null) { HidePins(); return; }
            if (best <= TalkRange)
            {
                Vector3 a0 = _game.Cam != null ? _game.Cam.WorldToScreenPoint(nearest.Position + Vector3.up * 1.35f) : Vector3.zero;
                WorldInput.OfferE("grem12", best, "jam battle", new Vector2(a0.x, a0.y), true);   // 12.5 part 3: a battle loses a tie within 0.5 m to any other target
            }
            ShowPins(nearest, best);
            Keyboard kb = Keyboard.current;
            bool e = kb != null && kb.eKey.wasPressedThisFrame;
            if (best <= TalkRange && e && WorldInput.EWins("grem12")) { Begin(nearest); return; }
            if (best <= AutoRange && nearest.Id != _blockId && !_game.Player.HasTarget && !WorldInput.EOtherWithin("grem12", best)) { Begin(nearest); return; }
            if (_pending != null)
            {
                float dp = Flat(p, _pending.Position);
                if (_pending.Gone) _pending = null;
                else if (dp <= TalkRange - 0.2f) { Gremlin12Actor g = _pending; _pending = null; Begin(g); return; }
                else if (!_game.Player.HasTarget) { Gremlin12Actor g = _pending; _pending = null; if (dp <= TalkRange + 1.5f) Begin(g); }
            }
            if (best > TalkRange && best <= BarkRange && Time.unscaledTime >= _nextBark) Bark(nearest, best);
        }

        void HidePins()
        {
            if (_ui == null) return;
            for (int i = 1; i <= Gremlin12Rules.Count; i++) _ui.SetPin("grem_" + i, "", Vector2.zero, false);
            if (_barkPin && Time.unscaledTime >= _pointUntil) { _ui.SetPin("grem_bark", "", Vector2.zero, false); _barkPin = false; }
        }

        void ShowPins(Gremlin12Actor nearest, float d)
        {
            Camera cam = _game.Cam;
            for (int i = 1; i <= Gremlin12Rules.Count; i++)
            {
                Gremlin12Actor a = _g[i];
                if (a == null || a != nearest || cam == null || d > 10f || a.Gone) { _ui.SetPin("grem_" + i, "", Vector2.zero, false); continue; }
                Vector3 sp = cam.WorldToScreenPoint(a.Position + Vector3.up * 1.35f);
                Cam360Keep.OfferBody("grem12", a.Position + Vector3.up * 0.2f, a.Position + Vector3.up * 1.35f);   // CAM360K: the gremlin and its prompt stay on screen while the lens is pulled in
                bool show = sp.z > 0f && sp.x > 120f && sp.x < Screen.width - 120f && sp.y > 60f && sp.y < Screen.height - 110f;
                _ui.SetPin("grem_" + i, d <= TalkRange ? WorldInput.EText("grem12", "gremlin") : "gremlin", sp, show);
            }
        }

        bool OnClick(Vector2 screen)
        {
            if (_root == null || _game == null || !_game.IsFree || _game.Cam == null || (_battle != null && _battle.Active)) return false;
            Camera cam = _game.Cam;
            Gremlin12Actor hit = null; float best = Screen.height * 0.08f;
            for (int n = 1; n <= Gremlin12Rules.Count; n++)
            {
                Gremlin12Actor a = _g[n];
                if (a == null || a.Gone) continue;
                Vector3 s0 = cam.WorldToScreenPoint(a.Position + Vector3.up * 0.25f), s1 = cam.WorldToScreenPoint(a.Position + Vector3.up * 0.7f);
                if (s0.z <= 0f) continue;
                float d = Mathf.Min(Vector2.Distance(screen, s0), Vector2.Distance(screen, s1));
                if (d < best) { best = d; hit = a; }
            }
            if (hit == null) return false;
            _blockId = 0;
            if (Flat(_game.Player.transform.position, hit.Position) <= TalkRange - 0.2f) { Begin(hit); return true; }
            _pending = hit;
            Vector3 from = _game.Player.transform.position, to = hit.Position;
            Vector3 dir = from - to; dir.y = 0f; dir = dir.sqrMagnitude > 0.01f ? dir.normalized : Vector3.back;
            _game.Player.WalkTo(to + dir * 1.5f);
            return true;
        }

        // ---------- Bellatrix ----------

        void Bark(Gremlin12Actor g, float d)
        {
            _nextBark = Time.unscaledTime + BarkEvery;
            _pointUntil = Time.unscaledTime + 2.6f;
            _pointAt = g.Position;
            Sfx.Play(SfxId.Pop);
            Debug.Log("WT_GREM bark id=" + g.Id + " d=" + F(d));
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
                _ui.SetPin("grem_bark", "woof! over there!", sp, sp.z > 0f);
                _barkPin = true;
            }
        }

        // ---------- the battle ----------

        void Begin(Gremlin12Actor g)
        {
            if (g == null || g.Gone || _battle != null || !_game.IsFree || World == null) return;
            _pending = null;
            HidePins();
            _pointUntil = 0f;
            if (_ui != null) _ui.SetPin("grem_bark", "", Vector2.zero, false);
            _battle = new Gremlin12Battle(this, _game, _ui, g);
            _battle.Start();
        }

        /// <summary>The battle ended without a finish (she walked away): the gremlin stays and may be tried again once she has left it.</summary>
        internal void WalkedAway(Gremlin12Actor g) { _blockId = g != null ? g.Id : 0; }

        /// <summary>The third hit landed and the panel is gone: the gremlin pops, the ornament is back, the rewards are given once, the tree lights its section.</summary>
        internal Gremlin12Reward Finish(Gremlin12Actor g)
        {
            var none = new Gremlin12Reward();
            if (g == null || World == null || Boot.Store == null) return none;
            int id = g.Id;
            Gremlin12Reward r = Gremlin12Save.Return(Boot.Store.Blob, World, id, LocalClock.TodayIso());
            _game.FlushWorld();
            g.Pop();
            _g[id] = null;
            if (r.Coins > 0) CoinChip.Notify(r.Coins);
            Xmas12TreeLights.Apply(World.XmasOrnaments);   // its section fades on
            Debug.Log("WT_GREM pop id=" + id + " ornament=" + id + " mask=" + World.XmasOrnaments);
            Sfx.Play(SfxId.StrumBig);
            if (r.Complete || (r.Star)) Complete();
            return r;
        }

        /// <summary>All six are back: the tree lights fully, the carolers sing once, loud.</summary>
        void Complete()
        {
            Xmas12TreeLights.Apply(Gremlin12Rules.FullMask);
            Debug.Log("WT_GREM done star=" + (World != null && World.XmasStar ? 1 : 0));
            StartCoroutine(Carol());
        }

        IEnumerator Carol()
        {
            AudioSource src = gameObject.GetComponent<AudioSource>();
            if (src == null) src = gameObject.AddComponent<AudioSource>();
            src.playOnAwake = false; src.loop = false; src.spatialBlend = 0f;
            if (src.clip == null)
            {
                float[] data = WorldSynth.Carol();
                AudioClip clip = AudioClip.Create("wt_carol_finale", data.Length, 1, WorldSynth.SampleRate, false);
                clip.SetData(data, 0);
                src.clip = clip;
            }
            src.volume = Sfx.Enabled && Sfx.Unlocked ? Mathf.Min(1f, SeasonCarol.Peak * 3f * Sfx.EffectsVolume) : 0f;
            src.Play();
            Debug.Log("WT_GREM carol play=1 volume=" + src.volume.ToString("0.00", CultureInfo.InvariantCulture));
            yield return new WaitForSecondsRealtime(src.clip.length + 0.5f);
            if (src != null) { src.Stop(); Destroy(src.clip); src.clip = null; }
        }

        // ---------- tests ----------

        void LogTargets()
        {
            Camera cam = _game != null ? _game.Cam : null;
            if (cam == null) return;
            var sb = new System.Text.StringBuilder("WT_GREM_TARGETS");
            for (int n = 1; n <= Gremlin12Rules.Count; n++)
            {
                Gremlin12Actor a = _g[n];
                if (a == null) continue;
                Vector3 s = cam.WorldToScreenPoint(a.Position + Vector3.up * 0.45f);
                sb.Append(' ').Append(n).Append('=').Append(Mathf.RoundToInt(s.x).ToString(CultureInfo.InvariantCulture)).Append(':')
                  .Append(Mathf.RoundToInt(Screen.height - s.y).ToString(CultureInfo.InvariantCulture)).Append(':').Append(s.z > 0f ? "on" : "off");
            }
            Debug.Log(sb.ToString());
        }

        bool TestCommand(string cmd)
        {
            if (!TestMode || _game == null) return false;
            if (cmd == "where") { LogWhere(); return true; }
            if (cmd == "vis") { Debug.Log(_battle != null && _battle.Active ? _battle.VisLine() : "WT_GREM_VIS none"); return true; }
            if (_game.Player == null || Boot.Store == null || World == null) return false;
            if (cmd == "reset")
            {
                if (_battle != null) { _battle.Abandon(); _battle = null; }
                Gremlin12Save.Reset(Boot.Store.Blob, World);
                _game.FlushWorld();
                if (_root != null) Apply();
                Debug.Log("WT_GREM_TEST reset mask=" + World.XmasOrnaments);
                return true;
            }
            if (cmd == "all")
            {
                string today = LocalClock.TodayIso();
                for (int n = 1; n <= Gremlin12Rules.Count; n++)
                {
                    Gremlin12Reward r = Gremlin12Save.Return(Boot.Store.Blob, World, n, today);
                    if (r.NewOrnament) Debug.Log("WT_GREM pop id=" + n + " ornament=" + n + " mask=" + World.XmasOrnaments);
                    if (r.Star) Debug.Log("WT_GREM done star=1");
                }
                _game.FlushWorld();
                if (_root != null) Apply();
                Debug.Log("WT_GREM_TEST all mask=" + World.XmasOrnaments);
                return true;
            }
            if (cmd == "setting:off" || cmd == "setting:on")
            {
                GameSettings.GremlinsOff = cmd == "setting:off";   // the same call the settings card's buttons make (its change event re-applies the hunt)
                Debug.Log("WT_GREM_TEST " + cmd);
                return true;
            }
            if (cmd.StartsWith("spot:", StringComparison.Ordinal))
            {
                int n;
                if (!int.TryParse(cmd.Substring(5), NumberStyles.Integer, CultureInfo.InvariantCulture, out n) || n < 1 || n > Gremlin12Rules.Count) return false;
                Gremlin12Actor a = _g[n];
                if (a == null || !_game.IsFree) { Debug.Log("WT_GREM_SPOT n=" + n + " missing=1 free=" + (_game.IsFree ? 1 : 0)); return false; }
                _blockId = 0;
                Vector3 g = a.Position, from = _game.Player.transform.position;
                Vector3 dir = from - g; dir.y = 0f; dir = dir.sqrMagnitude > 0.01f ? dir.normalized : Vector3.back;
                Vector3 at = g;
                bool ok = false;
                for (int k = 0; k < 16 && !ok; k++)
                {
                    Vector3 d = Quaternion.Euler(0f, k * 22.5f * (k % 2 == 0 ? 1 : -1), 0f) * dir;
                    for (float dist = 3.2f; dist >= 2.6f && !ok; dist -= 0.3f)
                    {
                        Vector3 q = g + d * dist; q.y = 0f;
                        if (!Obstacle.IsBlocked(q, 0.4f)) { at = q; ok = true; }
                    }
                }
                if (!ok) at = g + dir * 2.8f;
                _game.Player.StopWalking();
                _game.Player.Place(at);
                _pending = null;
                Debug.Log("WT_GREM_SPOT n=" + n + " g=" + F(g.x) + ":" + F(g.z) + " player=" + F(at.x) + ":" + F(at.z) + " free=" + (ok ? 1 : 0));
                return true;
            }
            return false;
        }

        void LogWhere()
        {
            var sb = new System.Text.StringBuilder("WT_GREM_WHERE");
            for (int n = 1; n <= Gremlin12Rules.Count; n++) if (_g[n] != null) sb.Append(' ').Append(_g[n].ToString());
            Vector3 p = _game.Player != null ? _game.Player.transform.position : Vector3.zero;
            sb.Append(" player=").Append(F(p.x)).Append(':').Append(F(p.z));
            sb.Append(" mask=").Append(World != null ? World.XmasOrnaments : -1).Append(" star=").Append(World != null && World.XmasStar ? 1 : 0);
            sb.Append(" battle=").Append(_battle != null && _battle.Active ? 1 : 0);
            Debug.Log(sb.ToString());
        }
    }
}
